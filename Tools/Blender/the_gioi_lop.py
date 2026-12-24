"""Xuất các lớp thô của thế giới mở để vẽ lại thành tranh pixel (bước sau: pixel_canh.py).

    blender -b --factory-startup -P Tools/Blender/the_gioi_lop.py -- <thư mục ra> [--only=0_-2,-1_-3] [--tiep]

Cảnh dựng đúng như the_gioi.py (cùng chỗ đặt, cùng số hiệu vật che), trừ thảm cỏ rải: nền cỏ do pixel_canh.py vẽ. Mỗi ô nền
ra hai tệp <ô>_A.npz (đủ cảnh) và <ô>_B.npz (đã bỏ vật che) ở SS điểm mỗi điểm vẽ, hàng 0 ở trên cùng:

    mau   màu gốc của chất liệu, chưa có nắng (tuyến tính, float16)
    nang  độ rọi (nắng, trời) trên mặt trắng
    huong hướng mặt (pháp tuyến thế giới)
    cao, sau   độ cao z và độ sâu d của điểm thấy được
    chat, mau_vat  số thứ tự chất liệu, vật mẫu (tên trong canh.json)
    dat   (nền đất) mặt nạ đất nện, đá, lá mục, tuyết và đất riêng của vùng
    so    số hiệu vật che (O_)

Cây, bụi, đá, cỏ, hoa nằm trong THAY không vẽ vào lớp thô (vẫn đổ bóng): pixel_canh.py dán hình vẽ sẵn vào đúng chỗ. Danh
sách mọi vật đặt theo mẫu (khoá, chỗ, góc, cỡ, số hiệu, đứng trên đất gì) và đèn đêm ở canh.json. Cả thế giới khoảng 50 phút,
11 GB; thêm --tiep để chạy tiếp phần còn thiếu, --chi-canh để chỉ ghi lại canh.json.

--ban-do: chỉ xuất lớp thô nhìn thẳng từ trên xuống cho bản đồ phím M (ban_do_pixel.py): ban_do_nen.npz, không có vật đặt
theo mẫu (nhà, cây, đá… vẽ bằng biểu tượng theo canh.json), khung như mục map của TheGioi.json, khoảng 2 phút.
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
import OpenImageIO as oiio  # noqa: E402

import sect_kit as K  # noqa: E402
import the_gioi as TG  # noqa: E402
import the_gioi_dat as D  # noqa: E402
import the_gioi_layout as W  # noqa: E402
import tong_mon as TM  # noqa: E402

MAT_DO = 24          # điểm vẽ mỗi mét, như tông môn (Tools/SectNature.mjs, SectTerrain.mjs)
SS = 2               # điểm render mỗi điểm vẽ
MAU = 12             # mẫu mỗi điểm render
BAN_DO = 5           # điểm render mỗi mét của bản đồ M (ban_do_pixel.py gộp 2 x 2 điểm thành một điểm vẽ)
LE = 16              # lề quanh mỗi ô (điểm vẽ): viền và bờ nước nhìn sang được ô bên cạnh
# vật vẽ sẵn thay cho model (đầu tên mẫu)
THAY = ("Cổ thụ", "Cây green", "Cây maple", "Thông", "Anh đào", "Bụi ", "Đá 0", "Đá 1", "Đá 2", "Đá rêu", "Thụ Yêu",
        "Cỏ ", "Búi cỏ", "Dương xỉ", "Khóm hoa", "Rêu lát", "Nấm 0", "Nấm 1", "Nấm 2", "Nấm 3")


def khoa(ob):
    return ob.instance_collection.name[len("Mẫu "):]


def dat_theo_mau():
    return [ob for ob in bpy.data.objects if ob.instance_type == "COLLECTION" and ob.instance_collection
            and ob.instance_collection.name.startswith("Mẫu ")]


def lop_dat():
    """Vật liệu phụ: ghi thuộc tính đỉnh của nền đất (tint, mask, biome) ra hai lớp AOV."""
    m = D.ground_material()
    nodes, links = m.node_tree.nodes, m.node_tree.links
    for name, attr in (("dat1", "mask"), ("dat2", "biome"), ("dat3", "tint")):
        a = nodes.new("ShaderNodeAttribute")
        a.attribute_name = attr
        o = nodes.new("ShaderNodeOutputAOV")
        o.aov_name = name
        links.new(a.outputs["Color"], o.inputs["Color"])
        o2 = nodes.new("ShaderNodeOutputAOV")
        o2.aov_name = name + "a"
        links.new(a.outputs["Alpha"], o2.inputs["Value"])


def lop_so():
    """Ghi số hiệu vật che ra lớp AOV "so" ngay trong lượt render chính (thuộc tính "oid" như TM.id_material)."""
    for m in bpy.data.materials:
        if m.node_tree is None:
            m.use_nodes = True
        nodes, links = m.node_tree.nodes, m.node_tree.links
        a = nodes.new("ShaderNodeAttribute")
        a.attribute_type, a.attribute_name = "INSTANCER", "oid"
        o = nodes.new("ShaderNodeOutputAOV")
        o.aov_name = "so"
        links.new(a.outputs["Fac"], o.inputs["Value"])


def bo_trong_suot():
    """Màn kết giới trong suốt làm số chất liệu, số vật bị trộn với cảnh phía sau: vẽ đặc, pixel_canh.py tự vẽ dải sáng."""
    for m in bpy.data.materials:
        if m.name.startswith("BarrierGlow"):
            for n in m.node_tree.nodes:
                if "Alpha" in n.inputs:
                    n.inputs["Alpha"].default_value = 1.0


def dat_o(x, y):
    """Loại đất dưới một vật: 0 thường, 1 tuyết, 2 đất đỏ hay cát, 3 tro."""
    g, bio = D.G["land"], D.G["biome"]
    if float(D.sample(g, D.G["tint"][..., 3], x, y)) > .45:
        return 1
    if float(D.sample(g, bio[..., 0], x, y)) > .5:
        return 2
    return 3 if float(D.sample(g, bio[..., 1], x, y)) > .5 else 0


def bat_lop():
    vl = K.scene.view_layers[0]
    for p in ("position", "normal", "diffuse_color", "diffuse_direct", "diffuse_indirect", "glossy_color", "emit",
              "material_index", "object_index"):
        setattr(vl, "use_pass_" + p, True)
    a = vl.aovs.add()
    a.name, a.type = "so", "VALUE"
    for name in ("dat1", "dat2", "dat3"):
        vl.aovs.add().name = name
        a = vl.aovs.add()
        a.name, a.type = name + "a", "VALUE"


def render(path):
    s = K.scene.render.image_settings
    if hasattr(s, "media_type"):
        s.media_type = "MULTI_LAYER_IMAGE"
    s.file_format, s.color_depth, s.exr_codec = "OPEN_EXR_MULTILAYER", "32", "ZIP"
    K.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    if hasattr(s, "media_type"):
        s.media_type = "IMAGE"
    f = oiio.ImageInput.open(path)
    lop = {}
    k = 0
    while f.seek_subimage(k, 0):
        sp = f.spec()
        px = np.asarray(f.read_image(k, 0, 0, sp.nchannels, oiio.FLOAT)).reshape(sp.height, sp.width, sp.nchannels)
        for i, c in enumerate(sp.channelnames):
            lop[".".join(c.split(".")[-2:])] = px[..., i]
        k += 1
    f.close()
    os.remove(path)
    return lop


def ghep(lop, ten, kenh):
    return np.stack([lop[f"{ten}.{c}"] for c in kenh], -1)


def huong_camera(t):
    m = LE / MAT_DO
    TM.aim_camera(t["u"] - m, t["u"] + t["w"] + m, t["v"] - m, t["v"] + t["h"] + m, MAT_DO * SS)


def mot_o(t, out, ban, da_in=[False]):
    huong_camera(t)
    L = render(os.path.join(out, f"_{t['name']}_{ban}.exr"))
    if not da_in[0]:
        print("[lop] kênh:", " ".join(sorted(L)), flush=True)
        da_in[0] = True
    np.save(os.path.join(out, f"{t['name']}_{ban}_so.npy"), np.clip(np.round(L["so.X"]), 0, 65535).astype(np.uint16))
    ghi(L, os.path.join(out, f"{t['name']}_{ban}.npz"))


def ghi(L, tep):
    P = ghep(L, "Position", "XYZ")
    f16, u16 = np.float16, np.uint16
    fw = np.array(TM.FORWARD)
    dif, glo = ghep(L, "Diffuse Color", "RGB"), ghep(L, "Glossy Color", "RGB")
    trong = np.abs(P).sum(-1) < 1e-6
    so = (P * fw).sum(-1)
    np.savez_compressed(
        tep,
        mau=(dif + np.maximum(glo - 0.08, 0)).astype(f16), sang=ghep(L, "Emission", "RGB").astype(f16),
        nang=(ghep(L, "Diffuse Direct", "RGB") + ghep(L, "Diffuse Indirect", "RGB")).astype(f16),
        huong=ghep(L, "Normal", "XYZ").astype(f16), cao=P[..., 2].astype(np.float32),
        sau=np.where(trong, 1e4, so).astype(np.float32), chat=np.round(L["Material Index.X"]).astype(u16),
        vat=np.round(L["Object Index.X"]).astype(u16),
        dat=np.concatenate([ghep(L, "dat1", "RGB"), ghep(L, "dat2", "RGB"), L["dat2a.X"][..., None],
                            L["dat3a.X"][..., None], ghep(L, "dat3", "RGB")], -1).astype(f16))


def ban_do(out, ds_vat):
    """Lớp thô nhìn thẳng từ trên xuống của cả thế giới, cùng khung với ảnh bản đồ (the_gioi.export_map)."""
    g = D.G["data"]
    TM.aim_camera(g.x0, g.x0 + g.nx * g.cell, g.y0, g.y0 + g.ny * g.cell, BAN_DO, top_down=True)
    for ob in ds_vat:
        ob.visible_camera = False
    t1 = time.time()
    ghi(render(os.path.join(out, "_ban_do.exr")), os.path.join(out, "ban_do_nen.npz"))
    print(f"[lop] bản đồ XONG {time.time() - t1:.1f} s", flush=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    out = os.path.abspath(args[0])
    os.makedirs(out, exist_ok=True)
    only = next((a[7:].split(",") for a in args if a.startswith("--only=")), None)
    tiep = "--tiep" in args
    t0 = time.time()
    TG.build(with_grass=False)
    lop_dat()
    lop_so()
    bo_trong_suot()
    print(f"[lop] dựng cảnh {time.time() - t0:.0f} s", flush=True)
    ds_vat = dat_theo_mau()
    canh = []
    for ob in ds_vat:
        k = khoa(ob)
        loc, rot, sc = ob.matrix_world.decompose()
        canh.append([k, round(loc.x, 3), round(loc.y, 3), round(loc.z, 3), round(rot.to_euler().z, 3), round(sc.x, 3),
                     int(ob.get("oid", 0)), int(bool(ob.get("ghost"))), int(bool(ob.get("soft"))),
                     dat_o(loc.x, loc.y)])
        if k.startswith(THAY):
            ob.visible_camera = False
    chat = [m.name for m in bpy.data.materials]
    for i, m in enumerate(bpy.data.materials):
        m.pass_index = i + 1
    vat = [ob.name for ob in bpy.data.objects]
    for i, ob in enumerate(bpy.data.objects):
        ob.pass_index = (i + 1) % 32767
    ten_o = {r["id"]: TG.region_tiles(r) for r in W.built()}
    nha = []                       # nhà tranh (TMP.hut): [tên, x, y, chân vách z, rộng, sâu, góc]; pixel_canh.py vẽ mặt tiền
    for ob in bpy.data.objects:
        ten = ob.name.split(" vách")[0]
        if " vách" in ob.name and bpy.data.objects.get(ten + " bó nóc"):
            v = np.array([q.co[:] for q in ob.data.vertices]) * np.array(ob.scale)
            w, d, _ = v.max(0) - v.min(0)
            chan = ob.location.z + v[:, 2].min()
            mau_cua = [c.name[len("Mẫu "):] for c in ob.users_collection]
            nha += [[ten, q[1], q[2], round(float(q[3] + chan), 3), round(float(w), 3), round(float(d), 3), q[4]]
                    for q in canh if q[0] in mau_cua]
    with open(os.path.join(out, "canh.json"), "w", encoding="utf-8") as fh:
        den = [[*[round(float(v), 3) for v in li["pos"]], *[round(float(v), 3) for v in li["color"][:3]], li["intensity"], li["radius"]]
               for li in TM.WORLD_LIGHTS]
        json.dump(dict(vat=canh, chat=chat, mau=vat, o=ten_o, den=den, nha=nha, le=LE), fh, ensure_ascii=False)
    if "--chi-canh" in args:
        print(f"[lop] {len(nha)} nhà tranh, chỉ ghi canh.json", flush=True)
        return
    o = [n for ns in ten_o.values() for n in ns if not only or n in only]
    bat_lop()
    scene = K.scene
    scene.render.use_persistent_data = True
    scene.cycles.samples = MAU
    scene.cycles.use_denoising = False
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.filter_width = 0.01
    scene.cycles.max_bounces = 3
    if "--ban-do" in args:
        ban_do(out, ds_vat)
        return
    occ = [ob for ob in TM.occluder_objects() if not ob.get("ghost")]
    for ban in "AB":
        ds = [W.tile(n) for n in o if not (tiep and os.path.exists(os.path.join(out, f"{n}_{ban}.npz")))]
        if ban == "B":
            TM.set_camera_visible(occ, False)
            for ob in occ:
                ob.visible_shadow = False
        for t in ds:
            t1 = time.time()
            mot_o(t, out, ban)
            print(f"[lop] {t['name']} {ban} XONG {time.time() - t1:.1f} s", flush=True)


if __name__ == "__main__":
    main()
