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

--day=<vùng>[,<vùng>…]: chỉ xuất khối đặc của công trình và độ cao đất trong vùng (day_<vùng>.npz) cho pixel_sang.py đo mỗi điểm dày bao
nhiêu về phía sau: ảnh nền chỉ có mặt trước của nhà, thiếu số này thì nắng chui lọt qua trong nhà. Khoảng 4 phút, gần hết là dựng cảnh.
"""
import json
import os
import sys
import time
from types import SimpleNamespace

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
import OpenImageIO as oiio  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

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
THAY = ("Cổ thụ", "Cây green", "Cây maple", "Thông", "Anh đào", "Bụi ", "Đá 0", "Đá 1", "Đá 2", "Đá rêu", "Thụ Yêu", "Vạn hoa thụ",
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


def khoi_dac(tam_giac, o):
    """Lưới ô vuông cạnh o của một mẫu: ô nào nằm trong vật đặc hoặc trong nhà kín. Kín: phía trên có mái và ít nhất 6 trong 8
    hướng ngang gặp vách; đình trống cột, hiên trước cửa thì không, để nắng còn lọt."""
    dinh = np.array([v for t in tam_giac for v in t]).reshape(-1, 3)
    lo, hi = dinh.min(0), dinh.max(0)
    cay = BVHTree.FromPolygons([Vector(v) for v in dinh], [(i, i + 1, i + 2) for i in range(0, len(dinh), 3)])
    co = np.maximum(np.ceil((hi - lo) / o).astype(int), 1)
    dac = np.zeros(co, bool)
    xa = float(np.linalg.norm(hi - lo)) + 1
    len_, ngang = Vector((0, 0, 1)), [Vector((np.cos(a), np.sin(a), 0)) for a in np.arange(8) * np.pi / 4 + .03]
    for i, j, k in np.ndindex(*co):
        p = Vector(lo + (np.array([i, j, k]) + .5) * o)
        if cay.ray_cast(p, len_, xa)[0] is None:
            continue
        ho = 0
        for h in ngang:
            ho += cay.ray_cast(p, h, xa)[0] is None
            if ho > 2:
                break
        dac[i, j, k] = ho <= 2
    return lo, dac


def do_day(out, vung, ds_vat):
    """Khối đặc của mọi công trình trong vùng (xem --day), lưới 0,25 m: công trình đặt theo mẫu, và tường thành, tường đổ, bệ,
    bậc dựng thẳng theo toạ độ thế giới. Cây đá trong THAY đã có hình riêng."""
    o_vung = [W.tile(n) for n in TG.region_tiles(next(r for r in W.built() if r["id"] == vung))]
    can = [(t["u"] - 20, t["u"] + t["w"] + 20, t["v"] - 20, t["v"] + t["h"] + 20) for t in o_vung]
    nhom = {}
    for ob in ds_vat:
        x, y, z = ob.matrix_world.translation
        v = .5 * y + .8660254 * z
        if not khoa(ob).startswith(THAY) and not ob.get("soft") and any(a < x < b and c < v < d for a, b, c, d in can):
            nhom.setdefault(khoa(ob), []).append(ob)
    chon = {obs[0].name: k for k, obs in nhom.items()}
    tam_giac = {k: [] for k in nhom}
    dg = bpy.context.evaluated_depsgraph_get()
    for q in dg.object_instances:
        k = chon.get(q.parent.original.name) if q.is_instance and q.parent else None
        if k is None or q.object.type != "MESH":
            continue
        me = q.object.to_mesh()
        me.calc_loop_triangles()
        m = q.parent.matrix_world.inverted() @ q.matrix_world
        dinh = [tuple(m @ v.co) for v in me.vertices]
        tam_giac[k] += [tuple(dinh[i] for i in t.vertices) for t in me.loop_triangles]
        q.object.to_mesh_clear()
    # dựng thẳng (the_gioi_dat.direct): cả nhóm chung một số hiệu, mặt lưới đã ở toạ độ thế giới
    thang = {}
    for ob in TM.OCCLUDERS:
        if ob.type == "MESH" and not ob.get("soft") and not ob.name.startswith(("dây bùa", "cờ phướn")):
            thang.setdefault(int(ob["oid"]), []).append(ob)
    for oid, obs in thang.items():
        tg = []
        for ob in obs:
            q = ob.evaluated_get(dg)
            me = q.to_mesh()
            me.calc_loop_triangles()
            dinh = [tuple(ob.matrix_world @ v.co) for v in me.vertices]
            tg += [tuple(dinh[i] for i in t.vertices) for t in me.loop_triangles]
            q.to_mesh_clear()
        if not tg:
            continue
        d = np.array(tg).reshape(-1, 3)
        x, y, z = (d.min(0) + d.max(0)) / 2
        if any(a < x < b and c < .5 * y + .8660254 * z < e for a, b, c, e in can):
            k = f"thẳng {oid} {obs[0].name}"
            goc = Matrix.Translation((x, y, z))
            nhom[k] = [SimpleNamespace(matrix_world=goc)]
            tam_giac[k] = [tuple(tuple(np.subtract(v, (x, y, z))) for v in t) for t in tg]
    ra = dict(ten=[], vat=[])
    for k, obs in sorted(nhom.items()):
        if not tam_giac[k]:
            continue
        t0, o = time.time(), .25 / max(ob.matrix_world.to_scale().x for ob in obs)
        lo, dac = khoi_dac(tam_giac[k], o)
        if not dac.any():
            continue
        i = len(ra["ten"])
        ra["ten"].append(k)
        ra[f"dac{i}"], ra[f"goc{i}"] = dac, np.array([*lo, o])
        ra["vat"] += [[i, *ob.matrix_world.translation, ob.matrix_world.to_euler().z, ob.matrix_world.to_scale().x] for ob in obs]
        print(f"[lop] {k}: {len(obs)} chỗ, lưới {dac.shape}, đặc {dac.mean():.0%}, {time.time() - t0:.1f} s", flush=True)
    g = D.G["land"]
    np.savez_compressed(os.path.join(out, f"day_{vung}.npz"), dat=D.G["H"].astype(np.float32), luoi=np.array([g.x0, g.y0, g.cell]), **ra)


def danh_so(ds, cu):
    """Đánh pass_index cho các chất liệu hoặc vật trong ds theo danh sách tên cũ. Trả về danh sách tên (số trừ 1)."""
    ten = list(cu)
    so = {t: i for i, t in enumerate(ten)}
    for q in ds:
        if q.name not in so:
            so[q.name] = len(ten)
            ten.append(q.name)
        q.pass_index = (so[q.name] + 1) % 32767
    return ten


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
    day = next((a[6:] for a in args if a.startswith("--day=")), None)
    if day:
        for vung in day.split(","):
            do_day(out, vung, ds_vat)
            print(f"[lop] độ dày {vung} XONG {time.time() - t0:.0f} s", flush=True)
        return
    canh = []
    for ob in ds_vat:
        k = khoa(ob)
        loc, rot, sc = ob.matrix_world.decompose()
        canh.append([k, round(loc.x, 3), round(loc.y, 3), round(loc.z, 3), round(rot.to_euler().z, 3), round(sc.x, 3),
                     int(ob.get("oid", 0)), int(bool(ob.get("ghost"))), int(bool(ob.get("soft"))),
                     dat_o(loc.x, loc.y)])
        if k.startswith(THAY):
            ob.visible_camera = False
    # render lại vài ô vào thư mục đã có lớp thô: giữ số cũ của chất liệu và vật, thứ mới nối vào cuối, để các ô kia và
    # chat.json vẫn khớp
    cu = {}
    if (only or "--ban-do" in args) and os.path.exists(os.path.join(out, "canh.json")):
        with open(os.path.join(out, "canh.json"), encoding="utf-8") as fh:
            cu = json.load(fh)
    chat = danh_so(bpy.data.materials, cu.get("chat", []))
    vat = danh_so(bpy.data.objects, cu.get("mau", []))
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
        # thap: số hiệu các vật thấp đứng lên hoặc đi sát được (the_gioi_dat.GHOST), pixel_canh.py ghi độ sâu thật cho chúng
        thap = sorted({int(ob["oid"]) for ob in TM.OCCLUDERS if ob.get("ghost")})
        json.dump(dict(vat=canh, chat=chat, mau=vat, o=ten_o, den=den, nha=nha, le=LE, thap=thap), fh, ensure_ascii=False)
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
