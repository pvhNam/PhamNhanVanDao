"""Model mẫu các loài quái của thế giới mở, dựng 3D và render đủ hướng để vẽ model (bản vẽ xoay vòng).

Chạy headless:
  blender -b --factory-startup --python Tools/Blender/quai_vat.py -- <thư mục ra> [preview|final] [--only=thanh_lang,...]
  ... quai_vat.py -- <thư mục ra> final --bo=vat_pham --px=700      (vật phẩm: vat_pham.py)

  ... quai_vat.py -- <thư mục ra> net [--bo=vat_pham] --px=<như lần render ảnh>
      chỉ ghi goc_game_net.exr (độ sâu, hướng mặt, số hiệu bộ phận) cạnh goc_game.png, để pixel.py vẽ nét bên trong

Mỗi con ghi vào <thư mục ra>/<mã>/:
  truoc, sau, trai, phai, tren (.png)  hình chiếu thẳng góc, nền trong suốt, cùng tỉ lệ, chân cùng một mức
  goc_game.png                         góc nhìn trong game (chúc 30°)
  can_canh.png                         cận cảnh đầu
  thong_tin.json                       kích thước, số pixel mỗi mét, mức mặt đất trong ảnh
Bản vẽ ghép có thước đo: quai_ban_ve.py.
"""
import importlib
import json
import math
import os
import sys
import time

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import quai_kit as K  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0] if argv else "quai_ra")
FINAL = "final" in argv[1:]
NET = "net" in argv[1:]
OPTS = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else True) for a in argv if a.startswith("--")}
BO = OPTS.get("bo", "quai_loai")                         # bộ mẫu: quai_loai (quái) hoặc vat_pham (vật phẩm)
VAT = BO == "vat_pham"
LIST = importlib.import_module(BO).LIST
SIZE = int(OPTS.get("px", 1500 if FINAL else 620))      # cạnh dài nhất của con quái, tính bằng pixel
SAMPLES = int(OPTS.get("mau", 80 if FINAL else 40))
VIEWS = {"truoc": 0, "phai": 90, "sau": 180, "trai": -90}


def setup():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    K._MATS.clear()
    sc = bpy.context.scene
    r = sc.render
    r.engine = "CYCLES"
    try:
        p = bpy.context.preferences.addons["cycles"].preferences
        p.compute_device_type = "OPTIX"
        p.get_devices()
        for d in p.devices:
            d.use = d.type == "OPTIX"
        sc.cycles.device = "GPU"
    except Exception as e:
        print("không dùng được GPU:", e)
    c = sc.cycles
    c.samples = 1 if NET else SAMPLES
    c.use_denoising = not NET
    c.denoiser = "OPENIMAGEDENOISE"
    c.max_bounces = 7
    c.transparent_max_bounces = 16
    c.sample_clamp_indirect = 4
    sc.cycles_curves.shape = "RIBBONS"
    r.film_transparent = True
    r.use_persistent_data = True
    r.image_settings.file_format = "PNG"
    r.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "AgX"
    for look in ("AgX - Medium High Contrast", "Medium High Contrast"):
        try:
            sc.view_settings.look = look
            break
        except TypeError:
            pass
    sc.view_settings.exposure = 0.15
    w = bpy.data.worlds.new("Troi")
    sc.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.72, 0.82, 1.0, 1)
    bg.inputs[1].default_value = 0.55
    if VAT:                                     # vật nhỏ, bóng: trời có dải sáng tối để men, ngọc, kim loại có gì mà phản chiếu
        nt = w.node_tree
        tc, sx, rp = nt.nodes.new("ShaderNodeTexCoord"), nt.nodes.new("ShaderNodeSeparateXYZ"), nt.nodes.new("ShaderNodeValToRGB")
        nt.links.new(tc.outputs["Generated"], sx.inputs[0])
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = -1
        nt.links.new(sx.outputs["Z"], mr.inputs["Value"])
        nt.links.new(mr.outputs[0], rp.inputs[0])
        e = rp.color_ramp.elements
        e[0].color, e[1].color = (0.30, 0.25, 0.21, 1), (0.75, 0.85, 1.0, 1)
        for p, c in ((0.46, (0.34, 0.31, 0.29, 1)), (0.54, (0.62, 0.68, 0.76, 1)), (0.70, (1.5, 1.5, 1.45, 1)), (0.82, (1.5, 1.5, 1.45, 1)), (0.88, (0.55, 0.66, 0.85, 1))):
            e.new(p).color = c
        nt.links.new(rp.outputs[0], bg.inputs[0])
        bg.inputs[1].default_value = 0.6
        sc.cycles.film_transparent_glass = True
    cam = bpy.data.objects.new("May", bpy.data.cameras.new("May"))
    cam.data.type = "ORTHO"
    cam.data.clip_end = 200
    sc.collection.objects.link(cam)
    sc.camera = cam
    for name, d, e, color, ang in (("Chinh", (0.62, 0.85, -0.95), 3.4, (1, 0.95, 0.87), 12),
                                   ("Bu", (-0.9, 0.7, -0.25), 0.9, (0.8, 0.9, 1), 40),
                                   ("Vien", (-0.35, -1, -0.5), 1.8, (0.9, 0.95, 1), 20)):
        l = bpy.data.lights.new(name, "SUN")
        l.energy, l.color, l.angle = e, color, math.radians(ang)
        o = bpy.data.objects.new(name, l)
        o.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler()
        sc.collection.objects.link(o)
    return sc, cam


def bat_net(sc):
    """Chuyển sang xuất độ sâu, hướng mặt, số hiệu bộ phận; lông ẩn đi để nét theo khối bên dưới."""
    v = sc.view_layers[0]
    v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = True
    s = sc.render.image_settings
    s.media_type = "MULTI_LAYER_IMAGE"
    s.file_format, s.color_depth = "OPEN_EXR_MULTILAYER", "32"
    sc.cycles.filter_width = 0.01
    sc.cycles.max_bounces = 0
    for i, p in enumerate(K.PARTS):
        p["ob"].pass_index = i + 1
        p["ob"].hide_render = p["kind"] == "hair"


def shoot(sc, cam, root, path, yaw, target, half, ppu, elev=0.0):
    """half: nửa bề rộng, nửa bề cao khung (m)."""
    root.rotation_euler = (0, 0, math.radians(yaw))
    e = math.radians(elev)
    d = Vector((0, math.cos(e), -math.sin(e)))
    cam.rotation_euler = Matrix(((1, 0, 0), (0, math.sin(e), -math.cos(e)), (0, math.cos(e), math.sin(e)))) \
        .to_euler() if elev < 89.9 else (0, 0, 0)
    cam.location = Vector(target) - d * 60
    w, h = int(math.ceil(half[0] * 2 * ppu / 2) * 2), int(math.ceil(half[1] * 2 * ppu / 2) * 2)
    sc.render.resolution_x, sc.render.resolution_y = w, h
    cam.data.ortho_scale = max(w, h) / ppu
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return w, h


def run(q):
    t0 = time.time()
    sc, cam = setup()
    K.reset()
    q.build()
    root = bpy.data.objects.new("Goc", None)
    sc.collection.objects.link(root)
    P = np.vstack([p["V"] for p in K.PARTS])
    s = q.scale
    for p in K.PARTS:
        p["ob"].parent = root
    root.scale = (s, s, s)
    P = P * s
    dz = 0.0 if q.info.get("bay") else -float(P[:, 2].min())      # đặt chân đúng mặt đất, trừ con đang bay
    P[:, 2] += dz
    root.location = (0, 0, dz)
    lo, hi = np.percentile(P, 0.002, 0), np.percentile(P, 99.998, 0)
    lo, hi = np.minimum(lo, P[::50].min(0)), np.maximum(hi, P[::50].max(0))
    size = hi - lo
    ppu = float(SIZE / max(size))
    d = os.path.join(OUT, q.id)
    os.makedirs(d, exist_ok=True)
    if NET:
        bat_net(sc)
    for f in [] if NET else os.listdir(d):      # bỏ ảnh của lần chạy trước để không lẫn
        if f.endswith(".png"):
            os.remove(os.path.join(d, f))
    pad = float(0.03 * max(size))
    z0, z1 = min(lo[2], 0) - pad, hi[2] + pad
    zc, hz = (z0 + z1) / 2, (z1 - z0) / 2
    hx_, hy_ = max(-lo[0], hi[0]) + pad, max(-lo[1], hi[1]) + pad
    P = P.astype(float)
    info = dict(id=q.id, ppu=ppu, size=[float(v) for v in size], lo=[float(v) for v in lo], hi=[float(v) for v in hi],
                dz=dz, z0=float(z0), z1=float(z1), views={})
    t1 = time.time()
    only = "goc_game" if NET else OPTS.get("goc")
    for v, yaw in VIEWS.items():
        if only and v not in only.split(","):
            continue
        hw = hx_ if v in ("truoc", "sau") else hy_
        info["views"][v] = shoot(sc, cam, root, os.path.join(d, v + ".png"), yaw, (0, 0, zc), (hw, hz), ppu)
    if not only or "tren" in only:
        info["views"]["tren"] = shoot(sc, cam, root, os.path.join(d, "tren.png"), 0, (0, 0, 0), (hx_, hy_), ppu, 90)
    # góc trong game
    def fit(yaw, elev, box_lo=None, box_hi=None):
        a, e = math.radians(yaw), math.radians(elev)
        A = P if box_lo is None else P[((P > box_lo) & (P < box_hi)).all(1)]
        x = A[:, 0] * math.cos(a) - A[:, 1] * math.sin(a)
        y = A[:, 0] * math.sin(a) + A[:, 1] * math.cos(a)
        v = y * math.sin(e) + A[:, 2] * math.cos(e)
        cx, cv = (x.min() + x.max()) / 2, (v.min() + v.max()) / 2
        return (cx, cv * math.sin(e), cv * math.cos(e)), ((np.ptp(x)) / 2, (np.ptp(v)) / 2)

    if not only or "goc_game" in only:
        yaw, elev = q.info.get("nhin", (-30, 24)) if VAT else (-38, 30)
        c, h = fit(yaw, elev)
        info["ppu_goc"] = float(SIZE / (2 * max(h)))
        info["views"]["goc_game"] = shoot(sc, cam, root, os.path.join(d, "goc_game_net.exr" if NET else "goc_game.png"), yaw, c,
                                          (h[0] + pad, h[1] + pad), info["ppu_goc"], elev)
    if q.head and (not only or "can_canh" in only):
        hc, hr = np.array(q.head[0]) * s + [0, 0, dz], q.head[1] * s
        a = math.radians(-32)
        c = (hc[0] * math.cos(a) - hc[1] * math.sin(a), hc[0] * math.sin(a) + hc[1] * math.cos(a), hc[2])
        info["views"]["can_canh"] = shoot(sc, cam, root, os.path.join(d, "can_canh.png"), -32, c, (hr, hr),
                                          SIZE * 0.7 / (2 * hr), 10)
    if NET:
        print(f"NET {q.id}: {time.time() - t0:.0f}s", flush=True)
        return
    json.dump(info, open(os.path.join(d, "thong_tin.json"), "w"), indent=1)
    print(f"QUAI {q.id}: cỡ {size.round(2)} m, dựng {t1 - t0:.0f}s, render {time.time() - t1:.0f}s")
    contact(d, q.id)


def contact(d, name):
    """Ảnh xem nhanh: mọi hướng trên một dải."""
    import OpenImageIO as oiio
    ims = []
    for v in ("truoc", "phai", "sau", "trai", "goc_game", "can_canh"):
        f = os.path.join(d, v + ".png")
        if os.path.exists(f):
            a = oiio.ImageBuf(f).get_pixels(oiio.FLOAT)
            ims.append(a[..., :3] + (1 - a[..., 3:]) * np.array([0.80, 0.79, 0.76], np.float32))
    h = max(i.shape[0] for i in ims)
    ims = [np.pad(i, ((h - i.shape[0], 0), (6, 6), (0, 0)), constant_values=0.78) for i in ims]
    a = np.concatenate(ims, 1).astype(np.float32)
    b = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], 3, oiio.UINT8))
    b.set_pixels(oiio.ROI(), a)
    b.write(os.path.join(OUT, f"_xem_{name}.png"))


if __name__ == "__main__":
    only = OPTS.get("only")
    for q in LIST:
        if not only or q.id in only.split(","):
            run(q)
