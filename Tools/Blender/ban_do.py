"""Ảnh quy hoạch thế giới nhìn thẳng từ trên xuống, để duyệt từng vùng trước khi làm map thật.

    blender -b --factory-startup -P Tools/Blender/ban_do.py -- all <thư mục ra> [samples]
    blender -b --factory-startup -P Tools/Blender/ban_do.py -- tong <thư mục ra> [samples]       (chỉ ảnh toàn cảnh)
    blender -b --factory-startup -P Tools/Blender/ban_do.py -- vung <mã vùng> <thư mục ra> [samples]

Dựng cảnh thô từ quy_hoach.py (địa hình, màu nền, sông, đường, cầu, công trình dạng khối, rừng), rồi viết tên vùng,
địa danh, bãi quái, điểm hái, truyền tống trận, bia trấn vực lên ảnh. Ra TheGioi_ToanCanh.png và <mã vùng>.png.
In ước tính số ô nền của mỗi vùng theo phép chiếu của game (v = 0.5·y + 0.866·z, ô 32 × 32).
Đây là ảnh duyệt bố cục, không xuất gì cho Unity.
"""
import math
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402

import quy_hoach as Q  # noqa: E402
import sect_kit as K  # noqa: E402
import tong_mon as TM  # noqa: E402   (chỉ dùng write_png)

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SECT_MAP = os.path.join(ROOT, "Assets", "Art", "TongMon", "TongMon_Map.jpg")
TERRAIN = (Q.X0 - 20, Q.Y0 - 22, Q.X1 + 20, Q.Y1 + 22)    # mặt đất dựng rộng hơn thế giới để thấy núi bao
TEX = 0.25                                               # m mỗi điểm ảnh màu nền
OVERVIEW = (Q.X0 - 16, Q.Y0 - 22, Q.X1 + 16, Q.Y1 + 6)
BAND_PX = 156                                            # dải tiêu đề phía trên ảnh

T0 = time.time()


def log(msg):
    print(f"[ban_do {time.time() - T0:6.1f}s] {msg}", flush=True)


def lin(c):
    c = np.asarray(c, float)
    return tuple(np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4))


# ================================================================== vật liệu

MATS = {}


def diffuse(name, rgb, rough=0.85):
    if name not in MATS:
        m, nt, nodes, links = K.new_mat(name)
        b = nodes.get("Principled BSDF")
        b.inputs["Base Color"].default_value = lin(rgb) + (1,)
        b.inputs["Roughness"].default_value = rough
        MATS[name] = m
    return name


def emit(name, rgb, strength=1.0, alpha=1.0):
    if name not in MATS:
        m, nt, nodes, links = K.new_mat(name)
        for n in list(nodes):
            if n.type != "OUTPUT_MATERIAL":
                nodes.remove(n)
        out = nodes.get("Material Output")
        e = nodes.new("ShaderNodeEmission")
        e.inputs["Color"].default_value = lin(rgb) + (1,)
        e.inputs["Strength"].default_value = strength
        if alpha < 1.0:
            tr = nodes.new("ShaderNodeBsdfTransparent")
            mix = nodes.new("ShaderNodeMixShader")
            mix.inputs[0].default_value = alpha
            links.new(tr.outputs[0], mix.inputs[1])
            links.new(e.outputs[0], mix.inputs[2])
            links.new(mix.outputs[0], out.inputs["Surface"])
        else:
            links.new(e.outputs[0], out.inputs["Surface"])
        MATS[name] = m
    return name


def glass(name, rgb, alpha):
    """Mờ đục: sương, bào tử."""
    if name not in MATS:
        m, nt, nodes, links = K.new_mat(name)
        b = nodes.get("Principled BSDF")
        b.inputs["Base Color"].default_value = lin(rgb) + (1,)
        b.inputs["Roughness"].default_value = 1.0
        b.inputs["Alpha"].default_value = alpha
        MATS[name] = m
    return name


# ================================================================== lưới tam giác gộp

def mesh_from(name, V, F, smooth=False):
    V = np.asarray(V, np.float32)
    F = np.asarray(F, np.int64)
    k = F.shape[1]
    me = bpy.data.meshes.new(name)
    me.vertices.add(len(V))
    me.vertices.foreach_set("co", V.ravel())
    n = len(F)
    me.loops.add(n * k)
    me.loops.foreach_set("vertex_index", F.ravel().astype(np.int32))
    me.polygons.add(n)
    me.polygons.foreach_set("loop_start", np.arange(0, n * k, k, dtype=np.int32))
    me.polygons.foreach_set("loop_total", np.full(n, k, np.int32))
    me.update(calc_edges=True)
    if smooth:
        me.shade_smooth()
    return me


def link(ob, coll=None):
    (coll or K.scene.collection).objects.link(ob)
    return ob


def flat(ob):
    """Chữ, ký hiệu, sương: không đổ bóng, không rọi sáng cảnh."""
    ob.visible_shadow = False
    ob.visible_diffuse = False
    ob.visible_glossy = False
    ob.visible_transmission = False
    return ob


class Batch:
    """Gom hình theo vật liệu rồi dựng mỗi vật liệu một lưới."""

    def __init__(self):
        self.parts = {}

    def add(self, mat, V, F):
        p = self.parts.setdefault(mat, [[], [], 0])
        V = np.asarray(V, np.float32).reshape(-1, 3)
        p[0].append(V)
        p[1].append(np.asarray(F, np.int64).reshape(-1, 3) + p[2])
        p[2] += len(V)

    def build(self, name, coll=None, smooth=False):
        obs = []
        for mat, (vs, fs, _) in self.parts.items():
            me = mesh_from(f"{name}_{mat}", np.concatenate(vs), np.concatenate(fs), smooth)
            me.materials.append(MATS[mat])
            obs.append(link(bpy.data.objects.new(f"{name}_{mat}", me), coll))
        self.parts = {}
        return obs


def rot2(xy, a):
    c, s = math.cos(a), math.sin(a)
    return np.stack([xy[..., 0] * c - xy[..., 1] * s, xy[..., 0] * s + xy[..., 1] * c], -1)


BOX_F = [[0, 2, 1], [0, 3, 2], [4, 5, 6], [4, 6, 7], [0, 1, 5], [0, 5, 4], [1, 2, 6], [1, 6, 5], [2, 3, 7], [2, 7, 6],
         [3, 0, 4], [3, 4, 7]]


def box(b, mat, cx, cy, z0, w, d, h, rot=0.0):
    c = rot2(np.array([[-w / 2, -d / 2], [w / 2, -d / 2], [w / 2, d / 2], [-w / 2, d / 2]]), rot) + [cx, cy]
    V = [(x, y, z0) for x, y in c] + [(x, y, z0 + h) for x, y in c]
    b.add(mat, V, BOX_F)


def seg_box(b, mat, a, c, z0, thick, h):
    ax, ay = a
    bx, by = c
    box(b, mat, (ax + bx) / 2, (ay + by) / 2, z0, math.hypot(bx - ax, by - ay) + thick, thick, h,
        math.atan2(by - ay, bx - ax))


def cyl(b, mat, cx, cy, z0, r, h, n=8, r2=None, rot=0.0):
    r2 = r if r2 is None else r2
    a = np.arange(n) * 2 * math.pi / n + rot
    bot = [(cx + r * math.cos(t), cy + r * math.sin(t), z0) for t in a]
    F = []
    if r2 > 0:
        top = [(cx + r2 * math.cos(t), cy + r2 * math.sin(t), z0 + h) for t in a]
        V = bot + top + [(cx, cy, z0 + h)]
        for i in range(n):
            j = (i + 1) % n
            F += [[i, j, n + j], [i, n + j, n + i], [n + i, n + j, 2 * n]]
    else:
        V = bot + [(cx, cy, z0 + h)]
        F = [[i, (i + 1) % n, n] for i in range(n)]
    b.add(mat, V, F)


def roof(b, mat, cx, cy, z0, w, d, h, rot=0.0, over=0.8):
    W, D = w / 2 + over, d / 2 + over
    base = np.array([[-W, -D], [W, -D], [W, D], [-W, D]])
    if W >= D:
        r = W - D
        ridge = np.array([[-r, 0], [r, 0]])
        F = [[0, 1, 5], [0, 5, 4], [2, 3, 4], [2, 4, 5], [1, 2, 5], [3, 0, 4]]
    else:
        r = D - W
        ridge = np.array([[0, -r], [0, r]])
        F = [[1, 2, 5], [1, 5, 4], [3, 0, 4], [3, 4, 5], [0, 1, 4], [2, 3, 5]]
    p = rot2(np.concatenate([base, ridge]), rot) + [cx, cy]
    V = [(x, y, z0) for x, y in p[:4]] + [(x, y, z0 + h) for x, y in p[4:]]
    b.add(mat, V, F)


def _ico():
    t = (1 + 5 ** 0.5) / 2
    V = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
         (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6),
         (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10),
         (8, 6, 7), (9, 8, 1)]
    V = [np.array(v, float) / np.linalg.norm(v) for v in V]
    mid = {}

    def m(a, c):
        key = (min(a, c), max(a, c))
        if key not in mid:
            p = V[a] + V[c]
            V.append(p / np.linalg.norm(p))
            mid[key] = len(V) - 1
        return mid[key]

    F2 = []
    for a, c, e in F:
        ab, bc, ca = m(a, c), m(c, e), m(e, a)
        F2 += [(a, ab, ca), (c, bc, ab), (e, ca, bc), (ab, bc, ca)]
    return np.array(V), np.array(F2)


ICO_V, ICO_F = _ico()


def instances(b, mat, TV, TF, pos, scale, rot=None):
    """Nhiều bản của một khuôn: pos (k,3), scale (k,3), rot (k,) quanh trục z."""
    k = len(pos)
    if k == 0:
        return
    V = TV[None, :, :] * scale[:, None, :]
    if rot is not None:
        c, s = np.cos(rot)[:, None], np.sin(rot)[:, None]
        x, y = V[..., 0].copy(), V[..., 1].copy()
        V[..., 0], V[..., 1] = x * c - y * s, x * s + y * c
    V = V + pos[:, None, :]
    F = TF[None, :, :] + (np.arange(k) * len(TV))[:, None, None]
    b.add(mat, V.reshape(-1, 3), F.reshape(-1, 3))


def ico(b, mat, cx, cy, z, rx, ry, rz, rot=0.0):
    instances(b, mat, ICO_V, ICO_F, np.array([[cx, cy, z]]), np.array([[rx, ry, rz]]), np.array([rot]))


CONE_V = np.array([[math.cos(t), math.sin(t), 0] for t in np.arange(7) * 2 * math.pi / 7] + [[0, 0, 1]], float)
CONE_F = np.array([[i, (i + 1) % 7, 7] for i in range(7)])
CYL_V = np.array([[math.cos(t), math.sin(t), z] for z in (0, 1) for t in np.arange(6) * 2 * math.pi / 6], float)
CYL_F = np.array(sum([[[i, (i + 1) % 6, 6 + (i + 1) % 6], [i, 6 + (i + 1) % 6, 6 + i]] for i in range(6)], []))


# ================================================================== địa hình

class Ground:
    def __init__(self):
        x0, y0, x1, y1 = TERRAIN
        self.g = Q.Grid(x0, y0, x1, y1, TEX)
        log(f"lưới {self.g.nx}×{self.g.ny}, tính độ cao")
        self.H = Q.height(self.g)
        log("tô màu nền")
        self.col, self.masks = Q.paint(self.g, self.H)

    def z(self, x, y):
        g = self.g
        x, y = np.asarray(x, float), np.asarray(y, float)
        fx = np.clip((x - g.x0) / g.cell - 0.5, 0, g.nx - 1.001)
        fy = np.clip((y - g.y0) / g.cell - 0.5, 0, g.ny - 1.001)
        i, j = np.floor(fx).astype(int), np.floor(fy).astype(int)
        tx, ty = fx - i, fy - j
        H = self.H
        return ((H[j, i] * (1 - tx) + H[j, i + 1] * tx) * (1 - ty) + (H[j + 1, i] * (1 - tx) + H[j + 1, i + 1] * tx) * ty)

    def zmax(self, x, y, r):
        a = np.linspace(-r, r, 5)
        X, Y = np.meshgrid(x + a, y + a)
        return float(np.max(self.z(X, Y)))

    def build(self, out_dir):
        g = self.g
        cpath = os.path.join(out_dir, "_nen_mau.png")
        mpath = os.path.join(out_dir, "_nen_matna.png")
        TM.write_png(cpath, np.flipud(np.round(self.col * 255)).astype(np.uint8))
        mk = np.stack([self.masks["water"], self.masks["lava"], self.masks["foam"]], -1)
        TM.write_png(mpath, np.flipud(np.round(np.clip(mk, 0, 1) * 255)).astype(np.uint8))
        Hs = self.H[1::2, 1::2]
        xs, ys = g.cx[1::2], g.cy[1::2]
        X, Y = np.meshgrid(xs, ys)
        ny, nx = Hs.shape
        V = np.stack([X.ravel(), Y.ravel(), Hs.ravel()], 1)
        idx = np.arange(nx * ny).reshape(ny, nx)
        F = np.stack([idx[:-1, :-1].ravel(), idx[:-1, 1:].ravel(), idx[1:, 1:].ravel(), idx[1:, :-1].ravel()], 1)
        me = mesh_from("dat", V, F, smooth=True)
        uv = me.uv_layers.new(name="UV")
        vi = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", vi)
        u = (V[vi, 0] - g.x0) / (g.x1 - g.x0)
        v = (V[vi, 1] - g.y0) / (g.y1 - g.y0)
        uv.data.foreach_set("uv", np.stack([u, v], 1).astype(np.float32).ravel())
        m, nt, nodes, links = K.new_mat("Dat")
        b = nodes.get("Principled BSDF")
        tc = nodes.new("ShaderNodeTexImage")
        tc.image = bpy.data.images.load(cpath)
        tc.interpolation = "Cubic"
        tm = nodes.new("ShaderNodeTexImage")
        tm.image = bpy.data.images.load(mpath)
        tm.image.colorspace_settings.name = "Non-Color"
        sep = nodes.new("ShaderNodeSeparateColor")
        links.new(tc.outputs["Color"], b.inputs["Base Color"])
        links.new(tm.outputs["Color"], sep.inputs[0])
        rough = nodes.new("ShaderNodeMapRange")
        rough.inputs["To Min"].default_value = 0.9
        rough.inputs["To Max"].default_value = 0.15
        links.new(sep.outputs[0], rough.inputs["Value"])
        links.new(rough.outputs[0], b.inputs["Roughness"])
        links.new(tc.outputs["Color"], b.inputs["Emission Color"])
        lava = nodes.new("ShaderNodeMath")
        lava.operation = "MULTIPLY"
        lava.inputs[1].default_value = 2.2
        links.new(sep.outputs[1], lava.inputs[0])
        links.new(lava.outputs[0], b.inputs["Emission Strength"])
        me.materials.append(m)
        link(bpy.data.objects.new("dat", me))


# ================================================================== cây và công trình

TREE_LOOK = {   # vật liệu, tâm tán trên mặt đất, dẹt theo z
    "co_thu": (["la_dam1", "la_dam2", "la_dam3"], ((0.16, 0.32, 0.13), (0.12, 0.27, 0.11), (0.20, 0.36, 0.15))),
    "cay": (["la1", "la2", "la3"], ((0.28, 0.48, 0.18), (0.22, 0.42, 0.16), (0.34, 0.52, 0.20))),
    "thong": (["thong1", "thong2"], ((0.12, 0.28, 0.17), (0.16, 0.32, 0.20))),
    "anh_dao": (["anhdao1", "anhdao2"], ((0.92, 0.62, 0.72), (0.86, 0.52, 0.64))),
    "cay_kho": (["kho"], ((0.36, 0.27, 0.20),)),
    "nam": (["nam_do", "nam_cam"], ((0.80, 0.22, 0.15), (0.86, 0.44, 0.16))),
}


def build_trees(G, b):
    dens = Q.tree_density(G.g, G.H, G.masks)
    rng = np.random.default_rng(7)
    x0, y0, x1, y1 = TERRAIN
    total = {}
    for kind, (spacing, (rmin, rmax)) in Q.TREE_KINDS.items():
        gx = np.arange(x0 + spacing / 2, x1, spacing)
        gy = np.arange(y0 + spacing / 2, y1, spacing)
        X, Y = np.meshgrid(gx, gy)
        X = X.ravel() + rng.uniform(-0.45, 0.45, X.size) * spacing
        Y = Y.ravel() + rng.uniform(-0.45, 0.45, Y.size) * spacing
        i = np.clip(((X - G.g.x0) / TEX).astype(int), 0, G.g.nx - 1)
        j = np.clip(((Y - G.g.y0) / TEX).astype(int), 0, G.g.ny - 1)
        keep = rng.random(X.size) < dens[kind][j, i]
        X, Y = X[keep], Y[keep]
        k = len(X)
        total[kind] = k
        if k == 0:
            continue
        r = rng.uniform(rmin, rmax, k)
        z = G.z(X, Y)
        names, cols = TREE_LOOK[kind]
        pick = rng.integers(0, len(names), k)
        for n, (name, c) in enumerate(zip(names, cols)):
            diffuse(name, c, 0.9)
            s = pick == n
            rs, xs, ys, zs = r[s], X[s], Y[s], z[s]
            if kind == "thong":
                pos = np.stack([xs, ys, zs + 0.6], 1)
                instances(b, name, CONE_V, CONE_F, pos, np.stack([rs, rs, rs * 2.8 + 1.5], 1),
                          rng.uniform(0, 6.3, len(xs)))
            elif kind == "nam":
                diffuse("chan_nam", (0.90, 0.86, 0.76))
                stem = rs * 0.9 + 1.0
                instances(b, "chan_nam", CYL_V, CYL_F, np.stack([xs, ys, zs], 1),
                          np.stack([rs * 0.3, rs * 0.3, stem], 1))
                instances(b, name, ICO_V, ICO_F, np.stack([xs, ys, zs + stem], 1), np.stack([rs, rs, rs * 0.45], 1))
            else:
                lift = {"co_thu": 4.5, "cay": 2.2, "anh_dao": 2.0, "cay_kho": 0.8}[kind]
                instances(b, name, ICO_V, ICO_F, np.stack([xs, ys, zs + lift + rs * 0.5], 1),
                          np.stack([rs, rs * rng.uniform(0.85, 1.15, len(xs)), rs * 0.75], 1),
                          rng.uniform(0, 6.3, len(xs)))
    log(f"cây: {total}")


ROOF = {"xanh": (0.22, 0.30, 0.40), "do": (0.52, 0.14, 0.10), "nau": (0.40, 0.28, 0.18), "rom": (0.66, 0.56, 0.32),
        "do_den": (0.30, 0.07, 0.06)}
CRYSTAL = {"xanh_bang": (0.35, 0.92, 0.96), "tim": (0.72, 0.42, 1.0)}


def build_structures(G, b):
    rng = np.random.default_rng(11)
    diffuse("go", (0.44, 0.30, 0.18))
    diffuse("go_sang", (0.62, 0.48, 0.30))
    diffuse("da", (0.60, 0.59, 0.55))
    diffuse("da_toi", (0.42, 0.41, 0.39))
    diffuse("den", (0.20, 0.16, 0.16))
    diffuse("tuong", (0.86, 0.82, 0.72))
    diffuse("vai", (0.88, 0.82, 0.66))
    diffuse("xuong", (0.90, 0.87, 0.78))
    diffuse("hang", (0.05, 0.04, 0.04))
    diffuse("do_cot", (0.55, 0.16, 0.12))
    for k, c in ROOF.items():
        diffuse("mai_" + k, c, 0.7)
    for k, c in CRYSTAL.items():
        emit("tinh_" + k, c, 1.6)
    emit("lua", (1.0, 0.55, 0.15), 4.0)
    emit("ket_gioi", (1.0, 0.22, 0.30), 2.5)
    emit("hang_tim", (0.6, 0.3, 0.9), 1.5)
    tops = []          # (x0, y0, x1, y1, z) mặt nền đã dựng

    def base_z(x, y, r):
        for a, c, e, f, z in tops:
            if a <= x <= e and c <= y <= f:
                return z
        return G.zmax(x, y, r)

    for s in Q.STRUCTURES:
        k = s["kind"]
        if k == "wall":
            for a, c in zip(s["pts"][:-1], s["pts"][1:]):
                n = max(1, int(math.hypot(c[0] - a[0], c[1] - a[1]) / 4))
                for t in range(n):
                    p = (a[0] + (c[0] - a[0]) * t / n, a[1] + (c[1] - a[1]) * t / n)
                    q = (a[0] + (c[0] - a[0]) * (t + 1) / n, a[1] + (c[1] - a[1]) * (t + 1) / n)
                    z = min(G.z(*p), G.z(*q)) - 0.5
                    seg_box(b, s["mat"], p, q, float(z), s["thick"], s["h"] + 0.5)
        elif k == "tower":
            z = base_z(s["x"], s["y"], s["w"] / 2)
            box(b, "go" if s["roof"] != "do_den" else "den", s["x"], s["y"], z - 0.5, s["w"], s["w"], s["h"] + 0.5)
            roof(b, "mai_" + s["roof"], s["x"], s["y"], z + s["h"], s["w"], s["w"], s["w"] * 0.55, over=0.9)
        elif k == "platform":
            z = G.zmax(s["x"], s["y"], 2)
            box(b, "da", s["x"], s["y"], z - 1.0, s["w"], s["d"], s["h"] + 1.0)
            tops.append((s["x"] - s["w"] / 2, s["y"] - s["d"] / 2, s["x"] + s["w"] / 2, s["y"] + s["d"] / 2,
                         z + s["h"]))
        elif k in ("hall", "house"):
            z = base_z(s["x"], s["y"], 2)
            tiers = s.get("tiers", 1)
            w, d, h = s["w"], s["d"], s["h"]
            wall = "den" if s["roof"] == "do_den" else "tuong"
            for t in range(tiers):
                f = 1 - 0.24 * t
                hh = h * (0.6 if tiers > 1 else 1.0) * (0.8 if t else 1.0)
                box(b, wall, s["x"], s["y"], z - 0.4, w * f, d * f, hh + 0.4)
                roof(b, "mai_" + s["roof"], s["x"], s["y"], z + hh, w * f, d * f, min(w, d) * f * 0.42,
                     over=1.0 + 0.3 * (tiers - t))
                z += hh + min(w, d) * f * 0.12
        elif k == "tent":
            z = G.z(s["x"], s["y"])
            cyl(b, "vai", s["x"], s["y"], float(z) - 0.2, s["r"], s["r"] * 1.3, n=8, r2=0)
        elif k == "fire":
            z = G.z(s["x"], s["y"])
            ico(b, "lua", s["x"], s["y"], float(z) + 0.4, 0.9, 0.9, 0.6)
        elif k == "crystal":
            z = base_z(s["x"], s["y"], s["r"])
            mat = "tinh_" + s["color"]
            for i in range(5):
                a = rng.uniform(0, 6.3)
                rr = s["r"] * (0.0 if i == 0 else rng.uniform(0.5, 1.0))
                r = s["r"] * (0.55 if i == 0 else rng.uniform(0.25, 0.4))
                h = s["h"] * (1.0 if i == 0 else rng.uniform(0.35, 0.65))
                x, y = s["x"] + rr * math.cos(a), s["y"] + rr * math.sin(a)
                cyl(b, mat, x, y, z - 0.3, r, h * 0.75, n=6, rot=a)
                cyl(b, mat, x, y, z - 0.3 + h * 0.75, r, h * 0.25, n=6, r2=0, rot=a)
        elif k == "pavilion":
            z = base_z(s["x"], s["y"], s["w"] / 2)
            w = s["w"]
            box(b, "da", s["x"], s["y"], z - 0.6, w + 1, w + 1, 0.9)
            for dx in (-1, 1):
                for dy in (-1, 1):
                    box(b, "do_cot", s["x"] + dx * w * 0.4, s["y"] + dy * w * 0.4, z, 0.5, 0.5, s["h"])
            roof(b, "mai_" + s["roof"], s["x"], s["y"], z + s["h"], w, w, w * 0.45, over=1.0)
        elif k == "ruin_wall":
            for a, c in zip(s["pts"][:-1], s["pts"][1:]):
                n = max(1, int(math.hypot(c[0] - a[0], c[1] - a[1]) / 2))
                for t in range(n):
                    if rng.random() < 0.2:
                        continue
                    p = (a[0] + (c[0] - a[0]) * t / n, a[1] + (c[1] - a[1]) * t / n)
                    q = (a[0] + (c[0] - a[0]) * (t + 1) / n, a[1] + (c[1] - a[1]) * (t + 1) / n)
                    z = base_z((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 1)
                    seg_box(b, "da", p, q, z - 0.5, 1.1, s["h"] * rng.uniform(0.4, 1.0) + 0.5)
        elif k == "column":
            z = base_z(s["x"], s["y"], 0.8)
            cyl(b, "da", s["x"], s["y"], z - 0.3, 0.75, s["h"] * rng.uniform(0.5, 1.0) + 0.3, n=8)
        elif k == "cave":
            z = G.z(s["x"], s["y"])
            rot = math.radians(s["rot"])
            box(b, "hang", s["x"], s["y"], float(z) - 0.5, s["w"], 3.0, 6.0, rot)
            for side in (-1, 1):
                p = rot2(np.array([side * s["w"] / 2, -1.6]), rot) + [s["x"], s["y"]]
                box(b, "go", p[0], p[1], float(z) - 0.3, 0.8, 0.8, 5.5, rot)
            p = rot2(np.array([0, -1.6]), rot) + [s["x"], s["y"]]
            box(b, "go", p[0], p[1], float(z) + 5.0, s["w"] + 1.4, 0.9, 0.9, rot)
            if s.get("glow"):
                q = rot2(np.array([0, -2.4]), rot) + [s["x"], s["y"]]
                ico(b, "hang_tim", q[0], q[1], float(z) + 0.2, s["w"] * 0.4, 1.4, 0.2, rot)
        elif k == "crate":
            z = G.z(s["x"], s["y"])
            box(b, "go_sang", s["x"], s["y"], float(z) - 0.2, 1.6, 1.6, 1.4, rng.uniform(0, 1))
        elif k == "skeleton":
            pts = np.array(s["pts"], float)
            size = s["size"]
            seglen = np.hypot(*(pts[1:] - pts[:-1]).T)
            total = seglen.sum()
            n = int(total / (size * 0.22))
            for i in range(n + 1):
                t = i / n * total
                j = min(np.searchsorted(np.cumsum(seglen), t), len(seglen) - 1)
                t0 = np.concatenate([[0], np.cumsum(seglen)])[j]
                f = (t - t0) / seglen[j]
                p = pts[j] + (pts[j + 1] - pts[j]) * f
                ang = math.atan2(*(pts[j + 1] - pts[j])[::-1])
                z = float(G.z(*p))
                taper = math.sin(math.pi * (0.15 + 0.7 * i / n))
                box(b, "xuong", p[0], p[1], z + 0.4, size * 0.16, 0.5, 0.5, ang)
                if 0 < i < n:
                    box(b, "xuong", p[0], p[1], z + 0.2, 0.32, size * 1.1 * taper, size * 0.35 * taper, ang)
            head = pts[-1] + (pts[-1] - pts[-2]) / np.linalg.norm(pts[-1] - pts[-2]) * size * 0.35
            ang = math.atan2(*(pts[-1] - pts[-2])[::-1])
            ico(b, "xuong", head[0], head[1], float(G.z(*head)) + size * 0.15, size * 0.38, size * 0.22, size * 0.2,
                ang)
        elif k == "statue":
            z = base_z(s["x"], s["y"], 1.5)
            box(b, "da_toi", s["x"], s["y"], z, 3, 3, 1.5)
            ico(b, "den", s["x"], s["y"], z + 3.6, 1.3, 1.1, 2.4)
        elif k == "barrier":
            z = G.z(s["x"], s["y"])
            box(b, "ket_gioi", s["x"], s["y"], float(z), s["w"], 0.8, 5.0)
    # cầu và chỗ lội
    for br in Q.BRIDGES:
        a, c = np.array(br["a"], float), np.array(br["b"], float)
        za, zc = float(G.z(*a)), float(G.z(*c))
        z = max(za, zc, Q.WATER + 0.8) + 0.2
        ang = math.atan2(*(c - a)[::-1])
        L = float(np.linalg.norm(c - a))
        m = (a + c) / 2
        deck, rail = ("go_sang", "go") if br["kind"] == "go" else ("da", "da_toi")
        box(b, deck, m[0], m[1], z - 0.5, L, br["w"], 0.5, ang)
        for side in (-1, 1):
            o = rot2(np.array([0, side * br["w"] / 2]), ang)
            box(b, rail, m[0] + o[0], m[1] + o[1], z, L, 0.35, 1.0, ang)
    for fd in Q.FORDS:
        a, c = np.array(fd["a"], float), np.array(fd["b"], float)
        n = int(np.linalg.norm(c - a) / 1.7)
        for i in range(n + 1):
            p = a + (c - a) * i / n + rng.uniform(-0.4, 0.4, 2)
            ico(b, "da", p[0], p[1], Q.WATER + 0.1, 0.8, 0.7, 0.35, rng.uniform(0, 3))


def build_mist(G, b):
    glass("suong", (0.94, 0.95, 0.96), 0.22)
    glass("bao_tu", (0.82, 0.88, 0.52), 0.09)
    rng = np.random.default_rng(5)
    for cx, cy, r in Q.FOG:
        for _ in range(4):
            x, y = cx + rng.uniform(-0.4, 0.4) * r, cy + rng.uniform(-0.4, 0.4) * r
            ico(b, "suong", x, y, float(G.z(x, y)) + 15 + rng.uniform(0, 2), r * 0.8, r * 0.7, 1.2, rng.uniform(0, 3))
    for cx, cy, r in Q.MUSHROOM_GROVES:
        for _ in range(3):
            x, y = cx + rng.uniform(-0.3, 0.3) * r, cy + rng.uniform(-0.3, 0.3) * r
            ico(b, "bao_tu", x, y, float(G.z(x, y)) + 9, r * 0.7, r * 0.6, 1.0, rng.uniform(0, 3))


def build_sect():
    """Ảnh mặt bằng tông môn đã có, đặt đúng chỗ, nổi trên địa hình (máy ảnh nhìn thẳng xuống nên không lệch)."""
    x0, y0, x1, y1 = Q.SECT
    z = 70.0
    me = mesh_from("tong_mon", [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [[0, 1, 2, 3]])
    uv = me.uv_layers.new(name="UV")
    uv.data.foreach_set("uv", np.array([0, 0, 1, 0, 1, 1, 0, 1], np.float32))
    m, nt, nodes, links = K.new_mat("TongMon")
    for n in list(nodes):
        if n.type != "OUTPUT_MATERIAL":
            nodes.remove(n)
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(SECT_MAP)
    e = nodes.new("ShaderNodeEmission")
    links.new(tex.outputs["Color"], e.inputs["Color"])
    links.new(e.outputs[0], nodes.get("Material Output").inputs["Surface"])
    me.materials.append(m)
    flat(link(bpy.data.objects.new("tong_mon", me)))
    emit("nen_ngoai", (0.15, 0.17, 0.16))
    b = Batch()
    box(b, "nen_ngoai", 200, 0, -40, 1400, 1000, 1)
    for ob in b.build("nen"):
        flat(ob)


def setup_scene(samples):
    K.begin(False)
    sc = K.scene
    sc.cycles.samples = samples
    sc.view_settings.view_transform = "Standard"
    try:
        sc.view_settings.look = "None"
    except TypeError:
        pass
    sc.view_settings.exposure = 0.0
    sc.render.film_transparent = False
    world = bpy.data.worlds.new("troi")
    sc.world = world
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.62, 0.70, 0.80, 1)
    bg.inputs["Strength"].default_value = 0.42
    sun = bpy.data.lights.new("nang", "SUN")
    sun.energy = 3.0
    sun.angle = math.radians(3)
    ob = link(bpy.data.objects.new("nang", sun))
    el = math.radians(40)
    d = np.array([math.cos(el) * 0.62, -math.cos(el) * 0.78, -math.sin(el)])
    from mathutils import Vector
    ob.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler()
    cam = bpy.data.cameras.new("cam")
    cam.type = "ORTHO"
    cam.sensor_fit = "HORIZONTAL"
    cam.clip_start = 1.0
    cam.clip_end = 1000
    sc.camera = link(bpy.data.objects.new("cam", cam))


# ================================================================== chữ và ký hiệu trên ảnh

FONTS = {}
INK = (0.24, 0.15, 0.07)
PAPER = (0.94, 0.88, 0.72)
GATHER_COLOR = {"linh_thao": (0.40, 0.95, 0.35), "linh_thach": (0.35, 0.92, 0.96), "huyen_tinh": (0.78, 0.48, 1.0),
                "tuyet_lien": (0.92, 0.97, 1.0), "linh_moc": (0.60, 0.80, 0.30), "linh_chi": (1.0, 0.62, 0.30),
                "thu_cot": (0.96, 0.92, 0.82), "hoa_tinh": (1.0, 0.36, 0.12)}
LEGEND = [("ring", (0.30, 0.95, 1.0), "Truyền tống trận"), ("square", (1.0, 0.82, 0.30), "Bia trấn vực"),
          ("monster", (1.0, 0.30, 0.25), "Bãi quái"), ("dash", (1.0, 0.93, 0.62), "Ranh giới vùng"),
          ("diamond", GATHER_COLOR["linh_thao"], "Linh thảo"), ("diamond", GATHER_COLOR["linh_thach"], "Linh thạch"),
          ("diamond", GATHER_COLOR["huyen_tinh"], "Huyền tinh"), ("diamond", GATHER_COLOR["tuyet_lien"], "Tuyết liên"),
          ("diamond", GATHER_COLOR["linh_moc"], "Linh mộc"), ("diamond", GATHER_COLOR["linh_chi"], "Linh chi, nấm"),
          ("diamond", GATHER_COLOR["thu_cot"], "Thú cốt"), ("diamond", GATHER_COLOR["hoa_tinh"], "Hoả tinh")]


def font(bold):
    key = "b" if bold else "r"
    if key not in FONTS:
        FONTS[key] = bpy.data.fonts.load("C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf")
    return FONTS[key]


class Overlay:
    """Chữ, ký hiệu, khung tiêu đề cho một khung nhìn; kích thước tính theo điểm ảnh."""

    def __init__(self, rect, ppm, map_top):
        self.x0, self.y0, self.x1, self.y1 = rect
        self.map_top = map_top          # mép trên phần bản đồ (dưới dải tiêu đề)
        self.px = 1.0 / ppm
        self.coll = bpy.data.collections.new("overlay")
        K.scene.collection.children.link(self.coll)
        self.b = Batch()
        self.pills = []
        self.z = 200.0

    def P(self, n):
        return n * self.px

    def inside(self, x, y, pad=0):
        return self.x0 + pad <= x <= self.x1 - pad and self.y0 + pad <= y <= self.map_top - pad

    def text(self, body, x, y, size_px, rgb, bold=False, align="CENTER", pill=False, z=None):
        z = self.z + 6 if z is None else z
        cu = bpy.data.curves.new("chu", "FONT")
        cu.body = body
        cu.font = font(bold)
        cu.size = self.P(size_px)
        cu.align_x = align
        cu.align_y = "CENTER"
        mat = emit("chu_%.3f_%.3f_%.3f" % rgb, rgb)
        cu.materials.append(MATS[mat])
        ob = link(bpy.data.objects.new("chu", cu), self.coll)
        ob.location = (x, y, z)
        if pill:
            self.pills.append((ob, size_px, z))
        return ob

    def finish_pills(self):
        """Nền tối mờ sau chữ địa danh (cần cỡ chữ thật nên làm sau khi cập nhật cảnh)."""
        bpy.context.view_layer.update()
        mat = emit("nen_chu", (0.06, 0.05, 0.04), 1.0, 0.62)
        for ob, size_px, z in self.pills:
            w = ob.dimensions.x / 2 + self.P(7)
            h = self.P(size_px * 0.72)
            x, y = ob.location.x, ob.location.y
            self.quad(mat, x - w, y - h, x + w, y + h, z - 0.4)
        self.pills = []

    def quad(self, mat, x0, y0, x1, y1, z):
        self.b.add(mat, [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [[0, 1, 2], [0, 2, 3]])

    def frame(self, x0, y0, x1, y1, z, fill, edge, w_px=2.0):
        w = self.P(w_px)
        self.quad(edge, x0 - w, y0 - w, x1 + w, y1 + w, z)
        self.quad(fill, x0, y0, x1, y1, z + 0.1)

    def ribbon(self, mat, pts, w_px, z, dash_px=None, gap_px=None):
        pts = np.asarray(pts, float)
        w = self.P(w_px) / 2
        segs = []
        if dash_px:
            dash, gap = self.P(dash_px), self.P(gap_px)
            lens = np.hypot(*(pts[1:] - pts[:-1]).T)
            cum = np.concatenate([[0], np.cumsum(lens)])
            t = 0.0
            while t < cum[-1]:
                segs.append((t, min(t + dash, cum[-1])))
                t += dash + gap

            def at(s):
                i = min(np.searchsorted(cum, s, side="right") - 1, len(lens) - 1)
                return pts[i] + (pts[i + 1] - pts[i]) * (s - cum[i]) / max(lens[i], 1e-9)
            lines = [(at(a), at(c)) for a, c in segs]
        else:
            lines = list(zip(pts[:-1], pts[1:]))
        for a, c in lines:
            d = c - a
            n = np.array([-d[1], d[0]]) / max(np.linalg.norm(d), 1e-9) * w
            e = d / max(np.linalg.norm(d), 1e-9) * w * (0 if dash_px else 1)
            V = [(*(a - n - e), z), (*(c - n + e), z), (*(c + n + e), z), (*(a + n - e), z)]
            self.b.add(mat, V, [[0, 1, 2], [0, 2, 3]])

    def disc(self, mat, x, y, r_px, z, n=24, rot=0.0, r_in_px=0.0):
        r, ri = self.P(r_px), self.P(r_in_px)
        a = np.arange(n) * 2 * math.pi / n + rot
        if ri > 0:
            V = [(x + r * math.cos(t), y + r * math.sin(t), z) for t in a] + \
                [(x + ri * math.cos(t), y + ri * math.sin(t), z) for t in a]
            F = sum([[[i, (i + 1) % n, n + (i + 1) % n], [i, n + (i + 1) % n, n + i]] for i in range(n)], [])
        else:
            V = [(x, y, z)] + [(x + r * math.cos(t), y + r * math.sin(t), z) for t in a]
            F = [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)]
        self.b.add(mat, V, F)

    def symbol(self, kind, rgb, x, y, z):
        dark = emit("vien_ky_hieu", (0.08, 0.06, 0.05))
        m = emit("ky_%.2f_%.2f_%.2f" % rgb, rgb, 1.2)
        if kind == "ring":
            self.disc(dark, x, y, 9, z, 32, r_in_px=3.5)
            self.disc(m, x, y, 7.5, z + 0.1, 32, r_in_px=4.8)
            self.disc(m, x, y, 2.2, z + 0.1, 12)
        elif kind == "square":
            self.disc(dark, x, y, 7.5, z, 4, math.pi / 4)
            self.disc(m, x, y, 5.5, z + 0.1, 4, math.pi / 4)
        elif kind == "diamond":
            self.disc(dark, x, y, 7.0, z, 4)
            self.disc(m, x, y, 5.0, z + 0.1, 4)
        elif kind == "monster":
            self.disc(m, x, y, 8, z, 32, r_in_px=6)
        elif kind == "gate":
            self.disc(dark, x, y, 9, z, 4, math.pi / 4)
            self.disc(m, x, y, 7, z + 0.1, 4, math.pi / 4)
            self.disc(dark, x, y, 3, z + 0.2, 4, math.pi / 4)
        elif kind == "dash":
            self.ribbon(m, [(x - self.P(10), y), (x + self.P(10), y)], 2.5, z, 6, 4)

    def build(self):
        self.b.build("overlay", self.coll)
        for ob in self.coll.objects:
            flat(ob)

    def clear(self):
        for ob in list(self.coll.objects):
            data = ob.data
            bpy.data.objects.remove(ob)
            if isinstance(data, bpy.types.Curve):
                bpy.data.curves.remove(data)
            elif isinstance(data, bpy.types.Mesh):
                bpy.data.meshes.remove(data)
        bpy.data.collections.remove(self.coll)


def text_size(ob):
    return ob.dimensions.x, ob.dimensions.y


def draw_map_marks(ov, focus=None):
    """Ranh giới, tên vùng, địa danh, bãi quái, điểm hái, truyền tống, bia."""
    z = ov.z
    detail = focus is not None
    # ranh giới vùng (bỏ cạnh nằm trên biên thế giới, mỗi cạnh chung vẽ một lần)
    seen = set()
    border = emit("ranh_gioi", (1.0, 0.93, 0.62))
    dark = emit("ranh_gioi_toi", (0.12, 0.09, 0.06))
    for r in Q.REGIONS:
        P = r["poly"]
        for a, c in zip(P, P[1:] + P[:1]):
            key = tuple(sorted([tuple(a), tuple(c)]))
            on_edge = (a[0] == c[0] and a[0] in (Q.X0, Q.X1)) or (a[1] == c[1] and a[1] in (Q.Y0, Q.Y1))
            if key in seen or on_edge:
                continue
            seen.add(key)
            ov.ribbon(dark, [a, c], 4.5, z, 13, 7)
            ov.ribbon(border, [a, c], 2.2, z + 0.1, 13, 7)
    # bãi quái
    red = emit("quai", (1.0, 0.30, 0.25))
    fill = emit("quai_nen", (1.0, 0.25, 0.2), 1.0, 0.08)
    for mo in Q.MONSTERS:
        if not ov.inside(mo["x"], mo["y"]):
            continue
        n = 40
        a = np.arange(n + 1) * 2 * math.pi / n
        pts = [(mo["x"] + mo["r"] * math.cos(t), mo["y"] + mo["r"] * math.sin(t)) for t in a]
        if detail:
            ov.disc(fill, mo["x"], mo["y"], mo["r"] / ov.px, z - 0.5, 40)
        ov.ribbon(red, pts, 2.4 if detail else 1.6, z + 0.2, 8, 5)
        if detail:
            name = mo["name"] + (" (tinh anh)" if mo.get("elite") else "")
            ov.text(name, mo["x"], mo["y"] - mo["r"] * 0.55, 18, (1.0, 0.66, 0.58), True, pill=True)
    for kind, x, y in Q.GATHER:
        if ov.inside(x, y):
            ov.symbol("diamond", GATHER_COLOR[kind], x, y, z + 1)
    for x, y in Q.TELEPORTS:
        if ov.inside(x, y):
            ov.symbol("ring", (0.30, 0.95, 1.0), x, y, z + 1.5)
    for x, y in Q.STELES:
        if ov.inside(x, y):
            ov.symbol("square", (1.0, 0.82, 0.30), x, y, z + 1.5)
    # địa danh
    for body, x, y, level in Q.LABELS:
        if (level == 1 or detail) and ov.inside(x, y, 4):
            ov.text(body, x, y, 20 if detail else 17, (0.99, 0.97, 0.90), False, pill=True)
    # cửa ra của tông môn
    for ex in Q.SECT_EXITS:
        if not ov.inside(ex["x"], ex["y"]):
            continue
        ov.symbol("gate", (1.0, 1.0, 1.0) if ex["new"] else (1.0, 0.82, 0.30), ex["x"], ex["y"], z + 2)
        lx, ly = ex["label"]
        ov.text(ex["name"] + (" (làm thêm)" if ex["new"] else " (đã có)"), lx, ly, 20 if detail else 17,
                (1.0, 0.95, 0.70), True, pill=True)
    # tên vùng trên bảng giấy
    plates = []
    x0, y0, x1, y1 = Q.SECT
    if not detail:
        x, y = (x0 + x1) / 2, (y0 + y1) / 2 + 6
        t1 = ov.text("THANH HUYỀN TÔNG", x, y + ov.P(9), 22, INK, True, z=z + 8)
        t2 = ov.text("Tông môn, đã có (20 ô nền)", x, y - ov.P(15), 15, INK, False, z=z + 8)
        plates.append((t1, t2, x, y))
    for r in Q.REGIONS:
        if detail and r["id"] == focus:
            continue
        x, y = r["label"]
        if not ov.inside(x, y, 6):
            continue
        t1 = ov.text(r["name"].upper(), x, y + ov.P(9), 22, INK, True, z=z + 8)
        t2 = ov.text(r["role"], x, y - ov.P(15), 15, INK, False, z=z + 8)
        plates.append((t1, t2, x, y))
    ov.finish_pills()
    paper = emit("giay", PAPER)
    edge = emit("vien_giay", (0.45, 0.32, 0.16))
    for t1, t2, x, y in plates:
        w = max(t1.dimensions.x, t2.dimensions.x) + ov.P(26)
        h = ov.P(58)
        ov.frame(x - w / 2, y - h / 2, x + w / 2, y + h / 2, z + 6, paper, edge, 2.0)


def draw_band(ov, title, lines):
    """Dải tiêu đề phía trên và chú giải."""
    z = ov.z + 20
    band0 = ov.y1 - ov.P(BAND_PX)
    ov.frame(ov.x0, band0, ov.x1, ov.y1 + ov.P(4), z, emit("giay", PAPER), emit("vien_giay", (0.45, 0.32, 0.16)), 3)
    x = ov.x0 + ov.P(24)
    ov.text(title, x, ov.y1 - ov.P(30), 30, INK, True, "LEFT", z=z + 1)
    for i, line in enumerate(lines):
        ov.text(line, x, ov.y1 - ov.P(66 + 24 * i), 18, INK, False, "LEFT", z=z + 1)
    cols = 3
    rows = math.ceil(len(LEGEND) / cols)
    cw = 200
    lx0 = ov.x1 - ov.P(cw * cols + 16)
    for i, (kind, rgb, body) in enumerate(LEGEND):
        cx = lx0 + ov.P((i // rows) * cw + 12)
        cy = ov.y1 - ov.P(28 + (i % rows) * 33)
        ov.symbol(kind, rgb, cx, cy, z + 1)
        ov.text(body, cx + ov.P(17), cy, 17, INK, False, "LEFT", z=z + 1)
    # thước tỉ lệ
    meters = 100 if (ov.x1 - ov.x0) > 300 else 50
    sx, sy = ov.x0 + ov.P(24), ov.y0 + ov.P(26)
    ov.frame(sx - ov.P(10), sy - ov.P(18), sx + meters + ov.P(80), sy + ov.P(18), z, emit("giay", PAPER),
             emit("vien_giay", (0.45, 0.32, 0.16)), 2)
    ov.quad(emit("muc", INK), sx, sy - ov.P(3), sx + meters, sy + ov.P(3), z + 1)
    ov.text(f"{meters} m", sx + meters + ov.P(10), sy, 18, INK, True, "LEFT", z=z + 2)


# ================================================================== ước tính ô nền

def tile_estimate(G):
    """Số ô nền 32×32 mỗi vùng theo phép chiếu của game (v = 0.5·y + 0.866·z).

    Chỉ cần ô nào camera thấy được từ chỗ đi được: mỗi điểm đi được (trong thế giới, ngoài tông môn, không dốc, không
    nước, không dung nham) kéo theo khung nhìn ±15 × ±9 đơn vị quanh nó. Ô thuộc vùng có nhiều điểm thấy nó nhất.
    Không tính 20 ô đã có của tông môn (hàng 0–3, cột 0–4), dù đất ngay sau núi tông môn chiếu vào đó."""
    g = G.g
    step = 8
    sl = (slice(step // 2, None, step), slice(step // 2, None, step))
    X, Y, H = g.X[sl], g.Y[sl], G.H[sl]
    mk = G.masks
    e = np.minimum.reduce([X - Q.X0, Q.X1 - X, Y - Q.Y0, Q.Y1 - Y])
    walk = (e > 12) & (mk["slope"][sl] < 0.7) & (mk["water"][sl] < 0.3) & (mk["lava"][sl] < 0.1) \
        & (Q.sect_dist(X, Y) > 0)
    sd = np.stack([g.region_sdf(r["id"])[sl] for r in Q.REGIONS])
    owner = np.argmax(sd, 0)[walk]
    u, v = X[walk], 0.5 * Y[walk] + 0.866 * H[walk]
    keys, owners = [], []
    for du in (-15, 15):
        for dv in (-9, 9):
            row = np.floor((v + dv + 40) / 32).astype(np.int64)
            col = np.floor((u + du + 80) / 32).astype(np.int64)
            keys.append(row * 1000 + col)
            owners.append(owner)
    keys, owners = np.concatenate(keys), np.concatenate(owners)
    pair, counts = np.unique(keys * 16 + owners, return_counts=True)
    best = {}
    for p, c in zip(pair, counts):
        k, o = int(p // 16), int(p % 16)
        if 0 <= k // 1000 <= 3 and 0 <= k % 1000 <= 4:      # 20 ô của tông môn (hàng 0–3, cột 0–4)
            continue
        if c > best.get(k, (0, -1))[0]:
            best[k] = (c, o)
    count = np.zeros(len(Q.REGIONS), int)
    for c, o in best.values():
        count[o] += 1
    out = {r["id"]: int(n) for r, n in zip(Q.REGIONS, count)}
    out["_tong"] = len(best)
    return out


# ================================================================== khung nhìn

def view_rect(r, margin=16.0):
    P = np.array(r["poly"], float)
    x0, y0 = P.min(0) - margin
    x1, y1 = P.max(0) + margin
    return float(x0), float(y0), float(x1), float(y1)


def render_view(rect, ppm, path, samples, title, lines, focus=None):
    x0, y0, x1, y1 = rect
    map_top = y1
    y1 += BAND_PX / ppm
    sc = K.scene
    cam = sc.camera
    cam.data.ortho_scale = x1 - x0
    cam.location = ((x0 + x1) / 2, (y0 + y1) / 2, 400.0)
    cam.rotation_euler = (0, 0, 0)
    sc.render.resolution_x = int(round((x1 - x0) * ppm))
    sc.render.resolution_y = int(round((y1 - y0) * ppm))
    sc.render.resolution_percentage = 100
    ov = Overlay((x0, y0, x1, y1), ppm, map_top)
    draw_map_marks(ov, focus)
    draw_band(ov, title, lines)
    ov.build()
    TM.render_still(path, samples)
    ov.clear()
    log(f"đã render {os.path.basename(path)} ({sc.render.resolution_x}×{sc.render.resolution_y})")


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not args or args[0] not in ("all", "tong", "vung"):
        raise SystemExit(__doc__)
    mode = args[0]
    only = args[1] if mode == "vung" else None
    out = os.path.abspath(args[2] if mode == "vung" else args[1])
    rest = args[3:] if mode == "vung" else args[2:]
    samples = int(rest[0]) if rest else 24
    os.makedirs(out, exist_ok=True)
    setup_scene(samples)
    G = Ground()
    G.build(out)
    est = tile_estimate(G)
    log(f"ước tính ô nền: {est}")
    b = Batch()
    build_trees(G, b)
    b.build("cay", smooth=True)
    build_structures(G, b)
    b.build("cong_trinh")
    build_mist(G, b)
    for ob in b.build("suong"):
        flat(ob)
    build_sect()
    log(f"dựng xong: {len(bpy.data.objects)} vật")
    total = est["_tong"]
    if mode in ("all", "tong"):
        render_view(OVERVIEW, 3.0, os.path.join(out, "TheGioi_ToanCanh.png"), samples,
                    "THẾ GIỚI MỞ – QUY HOẠCH THÔ ĐỂ DUYỆT",
                    ["Bắc ở trên. Thanh Huyền Tông ở giữa, tám vùng bao quanh. Bốn cửa ra: nam, tây, đông, hậu sơn.",
                     "Ranh giới vùng theo sông, sườn núi và mép tông môn. Cửa nối: cầu, đèo, bậc đá. Núi bao quanh mép.",
                     f"Thế giới khoảng {int(Q.X1 - Q.X0)} × {int(Q.Y1 - Q.Y0)} m, ước tính {total} ô nền cho tám "
                     f"vùng (tông môn có sẵn 20 ô).",
                     "Bản thô: cây, nhà là khối giản lược, chưa phải ảnh nền thật."])
    for r in Q.REGIONS:
        if mode == "tong" or (only and r["id"] != only):
            continue
        rect = view_rect(r)
        ppm = float(np.clip(1500.0 / (rect[2] - rect[0]), 4.0, 9.0))
        render_view(rect, ppm, os.path.join(out, r["id"] + ".png"), samples,
                    f"{r['name'].upper()} – {r['role']}",
                    r["info"][:2] + [r["info"][2] + f". Ước tính {est[r['id']]} ô nền."], focus=r["id"])


if __name__ == "__main__":
    main()
