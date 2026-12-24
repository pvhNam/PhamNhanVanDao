"""Hình điểm hái ngoài thế giới mở: gốc linh mộc, linh chi, tuyết liên, huyền tinh, thú cốt, hoả tinh. Mỗi loại hai hình:
lúc hái được và lúc đã hái (đuôi _Can). Hình khối, chất liệu cùng kiểu với vật phẩm (vat_pham.py, quai_kit.py); camera và
nắng như vật lẻ của tông môn (sect_kit.py), rồi đổi màu như ô nền (phong_cach.py) để đứng vào cảnh không lệch màu.

    blender -b --factory-startup --python Tools/Blender/diem_hai.py -- <thư mục ra> [--only=LinhMoc,LinhChi_Can] [--nhap]

Ra: <Tên>.png (128 px mỗi mét, nền trong) và diem_hai.json (tâm xoay ở gốc, cỡ ảnh). --nhap: ít mẫu, xem nhanh.
Linh thảo, linh thạch dùng lại model của tông môn (sect_assets.py: LinhThao, LinhThach, LinhThachCan). Render cho bản pixel:

    blender -b --factory-startup --python Tools/Blender/diem_hai.py -- <thư mục ra> --tong-mon

ra <tên>/<tên>_Color.png cỡ gấp ba (384 px mỗi mét), <tên>_net.exr (độ sâu, số hiệu bộ phận) và <tên>.json, rồi pixel.py sect3d vẽ lại.
"""
import json
import math
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from bpy_extras.object_utils import world_to_camera_view  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import phong_cach  # noqa: E402
import quai_kit as Q  # noqa: E402
import sect_kit as S  # noqa: E402
import vat_pham as V  # noqa: E402
from quai_kit import Hard, Soft, col, fbm, mix, noise, rot, smooth, unit  # noqa: E402

PPU = 128
HINH = {}


def hinh(name, dat):
    """dat: màu mặt đất của vùng, hắt sáng ngược lên vật (không hiện trong ảnh)."""
    def reg(f):
        HINH[name] = (f, False, dat)
        HINH[name + "_Can"] = (f, True, dat)
        return f
    return reg


# ------------------------------------------------------------------ hàm chung

def dat(f, s, at=(0, 0, 0), rz=0.0, sang=1.0, sau=None):
    """Dựng một món của vat_pham.py rồi thu phóng, xoay, dời vào chỗ. sang: nhân độ phát sáng (nắng ngoài trời gắt hơn
    đèn chụp biểu tượng, để nguyên thì tinh thể bệt màu). sau: (z thấp, z cao, k) làm chân tinh thể tối còn k."""
    n = len(Q.PARTS)
    f()
    m = Matrix.Translation(at) @ Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Scale(s, 4)
    for p in Q.PARTS[n:]:
        p["ob"].matrix_world = m @ p["ob"].matrix_world
        a = p["ob"].data.attributes["Glow"].data
        v = np.empty(len(a), np.float32)
        a.foreach_get("value", v)
        a.foreach_set("value", v * sang)
        if sau and p["kind"] == "crystal":
            t = sau[2] + (1 - sau[2]) * smooth(sau[0], sau[1], np.asarray(p["V"])[:, 2])
            a.foreach_set("value", v * sang * t)
            c = np.hstack([p["C"] * t[:, None], np.ones((len(t), 1))])
            p["ob"].data.color_attributes["Col"].data.foreach_set("color", c.astype(np.float32).ravel())


def goc_cay(R, cao, vo, reu, seed, re=7, re_dai=0.42, nghieng=14.0, sang=None, go=("#d8aa66", "#8a5426")):
    """Gốc cây đã đốn: thân có bạnh rễ bò ra đất, vỏ nứt, rêu bám; mặt cắt nghiêng về phía camera cho thấy vòng năm."""
    g = np.random.default_rng(seed)
    b = Soft(0.0085, 0.07)
    b.tube([(0, 0, -0.06), (0, 0, cao * 0.5), (0, 0, cao + 0.12)], [R * 1.12, R * 1.0, R * 0.96], vo)
    for i in range(re):
        a = i * math.tau / re + g.normal() * 0.18 - 0.4
        q = np.array([math.cos(a), math.sin(a), 0])
        s = np.array([-q[1], q[0], 0]) * g.uniform(-0.12, 0.12)
        L = re_dai * g.uniform(0.75, 1.25)
        b.tube([q * R * 0.55 + [0, 0, min(cao, 0.34) * 0.75], q * R * 1.05 + [0, 0, 0.11], q * (R + L * 0.55) + s + [0, 0, 0.035],
                q * (R + L) + s * 2.2 + [0, 0, -0.03]], [R * 0.42, R * 0.34, R * 0.2, R * 0.07], vo, n=26)
    n = rot(nghieng) @ np.array([0, 0, 1.0])
    b.box(n * (cao + 0.5), (1.2, 1.2, 0.5), 0.0, "#6b4a2c", k=0.004, R=rot(nghieng), op="sub")

    def son(P, N, C):
        f = fbm(P * [1, 1, 0.35], 13, 4, seed)
        nut = smooth(0.07, 0.0, np.abs(f - 0.5))
        c = col(vo) * ((0.5 + 1.0 * f) * (1 - 0.6 * nut))[:, None]
        m = smooth(0.46, 0.6, fbm(P, 4.5, 4, seed + 3)) * smooth(-0.1, 0.65, N[:, 2] + 0.35 * smooth(0.2, 0.0, P[:, 2]))
        return mix(c, col(reu) * (0.55 + 0.9 * noise(P, 55))[:, None], m * 0.92)

    b.mesh("bark", son, lambda P, N: 0.028 * (fbm(P * [1, 1, 0.3], 14, 3, seed) - 0.5) * smooth(cao, cao - 0.05, P @ n), name="Goc", scale=26)
    h = Hard()
    V.mat_cat(h, 0.0, 1, lambda ph: R * 0.955 * (1 + 0.02 * np.sin(3 * ph + seed)), (0, 0, 0), R, sang or go[1],
              go1=go[0], go2=go[1], glow=1.0 if sang else 0.0, n=9)
    A = rot(nghieng)
    h.bien(lambda v: v[:, [1, 2, 0]] @ A.T + n * (cao + 0.002))
    h.mesh("skin", "MatCat", rough=0.7)
    return n


def da_cuoi(n, r0, r1, color, seed, rx=0.5, ry=0.38, size=(0.05, 0.12), kind="stone"):
    """Đá nhỏ rải quanh chân."""
    g = np.random.default_rng(seed)
    k = Hard()
    for i in range(n):
        a = i * 2.4 + g.random()
        q = g.uniform(r0, r1)
        s = g.uniform(*size)
        k.rock((math.cos(a) * rx * q, math.sin(a) * ry * q, s * 0.25), (s * g.uniform(0.9, 1.4), s, s * g.uniform(0.6, 0.9)), color,
               seed=seed * 20 + i, cut=14, rough=0.4, res=0.8)
    k.mesh(kind, "DaCuoi", scale=16) if kind == "stone" else k.mesh(kind, "DaCuoi", rough=0.2, coat=0.6)


def co(n, rx, ry, c1, c2, seed, cao=(0.1, 0.22), trong=0.75):
    """Cỏ mọc quanh chân vật, mỏng dần ra ngoài."""
    g = np.random.default_rng(seed)
    h = Hard()
    for i in range(n):
        a, q = g.random() * math.tau, g.uniform(trong, 1.15)
        o = np.array([math.cos(a) * rx * q, math.sin(a) * ry * q, -0.01])
        d = unit([math.cos(a) * 0.5 + g.normal() * 0.35, math.sin(a) * 0.5 + g.normal() * 0.35, 1.0])
        L = g.uniform(*cao)
        h.blade(o, d, unit([-d[0], -d[1] - 0.6, 0.5]), L, L * 0.09 + 0.006, c1, c2, bend=g.uniform(0.2, 0.5), nu=7, nv=3, shape="feather")
    h.mesh("leaf", "Co")


def mo_mep(ob, z0, z1):
    """Chất liệu trong dần khi xuống thấp (z1 → z0) để mép ụ đất tan vào mặt đất, không thành đường cắt."""
    m = ob.data.materials[0].copy()
    ob.data.materials[0] = m
    N, L = m.node_tree.nodes, m.node_tree.links
    out = next(n for n in N if n.type == "OUTPUT_MATERIAL")
    ra = out.inputs["Surface"].links[0].from_socket
    co_, xyz, nz, cong, mr = (N.new("ShaderNode" + k) for k in ("TexCoord", "SeparateXYZ", "TexNoise", "Math", "MapRange"))
    trong, tron = N.new("ShaderNodeBsdfTransparent"), N.new("ShaderNodeMixShader")
    L.new(co_.outputs["Object"], xyz.inputs[0])
    L.new(co_.outputs["Object"], nz.inputs["Vector"])
    nz.inputs["Scale"].default_value = 14
    cong.operation = "MULTIPLY_ADD"
    L.new(nz.outputs[0], cong.inputs[0])
    cong.inputs[1].default_value = (z1 - z0) * 1.2
    L.new(xyz.outputs["Z"], cong.inputs[2])
    mr.interpolation_type = "SMOOTHSTEP"
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = z0 + (z1 - z0) * 0.6, z1 + (z1 - z0) * 0.6
    L.new(cong.outputs[0], mr.inputs["Value"])
    L.new(mr.outputs[0], tron.inputs[0])
    L.new(trong.outputs[0], tron.inputs[1])
    L.new(ra, tron.inputs[2])
    L.new(tron.outputs[0], out.inputs["Surface"])


def u_dat(color, r, cao, seed, kind="skin", c2=None, **mat):
    """Ụ tuyết, cát thấp quanh chân, mép tan dần vào mặt đất."""
    b = Soft(0.0095, 0.1)
    g = np.random.default_rng(seed)
    b.ball((0, 0, -0.02), (r[0], r[1], cao), color)
    for i in range(6):
        a = i * 1.05 + g.random()
        b.ball((math.cos(a) * r[0] * 0.62, math.sin(a) * r[1] * 0.62, -0.02), (r[0] * g.uniform(0.3, 0.5), r[1] * g.uniform(0.3, 0.5), cao * g.uniform(0.6, 1.0)), color)
    b.box((0, 0, -0.5), (2, 2, 0.5), 0.0, color, k=0.004, op="sub")
    p = b.mesh(kind, (lambda P, N, C: mix(C, col(c2), smooth(0.4, 0.65, fbm(P, 7, 3, seed)) * 0.7)) if c2 else None,
           lambda P, N: 0.022 * (fbm(P, 9, 4, seed) - 0.5), name="Dat", **mat)
    mo_mep(p["ob"], 0.0, cao * 0.55)


# ------------------------------------------------------------------ sáu loại

@hinh("LinhMoc", (0.10, 0.13, 0.05))
def linh_moc(het):
    """Gốc cổ thụ ngấm linh khí: mặt cắt có vòng sáng, chồi non mọc từ vỏ. Đã đốn: gốc thấp, vòng gỗ tắt."""
    cao = 0.17 if het else 0.5
    goc_cay(0.27, cao, "#59442f", "#4f5e34", 5, sang=None if het else "#28c468")
    co(90, 0.62, 0.46, "#2f3b1e", "#76855a", 3)
    if het:
        g = np.random.default_rng(4)
        k = Hard()                              # dăm gỗ quanh gốc
        for i in range(16):
            a, q = g.random() * math.tau, g.uniform(0.42, 0.68)
            d = unit([math.cos(a * 3), math.sin(a * 3), 0.15])
            k.blade((math.cos(a) * q, math.sin(a) * q * 0.75 - 0.05, 0.03), d, (0, 0, 1), g.uniform(0.06, 0.13), 0.035, "#c99a5c", "#e4c08a", nu=4, nv=3, camber=0.1)
        k.mesh("skin", "DamGo", rough=0.8)
        return
    c, l, v = Hard(), Hard(), Hard()
    for o, cs, n_la, lech in (((-0.16, 0.05, 0.42), 0.42, 9, 0.0), ((0.21, -0.08, 0.36), 0.32, 7, 1.7), ((0.02, 0.2, 0.44), 0.36, 7, 3.1)):
        o = np.array(o)
        q = unit([o[0], o[1], 0]) * 0.1
        c.tube([o - [0, 0, 0.05], o + q * 0.8 + [0, 0, cs * 0.3], o + q * 1.1 + [0, 0, cs * 0.7], o + q * 0.8 + [0, 0, cs]], [0.026, 0.018, 0.012, 0.004], "#6a5a34", "#7fae4c", seg=12, n=30)
        for i in range(n_la):
            a, t = i * 2.4 + lech, 0.35 + 0.65 * i / (n_la - 1)
            d = np.array([math.cos(a), math.sin(a), 0.6])
            V.la_vien(l, v, o + q * (0.8 + 0.3 * t) + [0, 0, cs * t], d, [-math.cos(a) * 0.5, -math.sin(a) * 0.5, 1], 0.24 - 0.012 * i, 0.1,
                      "#3c5e2c", "#8aa860", bend=0.3, sang="#a8e0a0", glow=0.22, gan="#b8c88a")
    c.mesh("bark", "Chanh", scale=40)
    l.mesh("leaf", "La")
    v.mesh("glow", "Mep")


@hinh("LinhChi", (0.11, 0.13, 0.05))
def linh_chi(het):
    """Linh chi mọc trên gốc cây mục phủ rêu. Đã hái: còn chân nấm cụt và một tai non."""
    goc_cay(0.26, 0.2, "#46382a", "#4a5a30", 12, re=6, re_dai=0.36, nghieng=8.0, go=("#6e5c46", "#3c3024"))
    co(110, 0.6, 0.44, "#2f3b1e", "#76855a", 8)
    g = np.random.default_rng(3)
    if het:
        s = Hard()
        for x, y, r in ((0.0, -0.03, 0.04), (-0.12, 0.05, 0.03), (0.12, 0.04, 0.027), (0.03, 0.12, 0.024)):
            s.tube([(x, y, 0.2), (x * 1.05, y - 0.01, 0.27)], [r * 1.1, r], "#4a1009", "#b87a4a", seg=20, n=8)
            s.ball((x * 1.05, y - 0.01, 0.27), (r, r, r * 0.35), "#d9b078", seg=20, rings=8)
        s.mesh("chitin", "ChanNam", rough=0.5)
        h = Hard()
        V.linh_chi(h, (0.2, -0.17, 0.12), (0.5, -1, 0.2), 0.06, g)
        h.mesh("chitin", "TaiNon", rough=0.24, coat=0.6)
        return
    V.cum_linh_chi((((0.0, 0.0, 0.5), (0.08, -1, 0.3), 0.21, ((0.0, 0.04, 0.16), (0.02, 0.05, 0.3), (0.0, 0.05, 0.42))),
                    ((-0.13, 0.1, 0.62), (-0.7, -1, 0.3), 0.15, ((-0.08, 0.1, 0.16), (-0.1, 0.12, 0.4), (-0.11, 0.13, 0.55))),
                    ((0.17, 0.09, 0.55), (0.8, -1, 0.3), 0.16, ((0.1, 0.1, 0.16), (0.11, 0.12, 0.36), (0.15, 0.12, 0.48))),
                    ((-0.13, -0.04, 0.33), (-0.8, -1, 0.25), 0.12, ((-0.09, 0.0, 0.18), (-0.11, -0.01, 0.27))),
                    ((0.13, -0.07, 0.3), (0.5, -1, 0.25), 0.1, ((0.1, -0.03, 0.17), (0.12, -0.04, 0.25)))), g)
    h = Hard()
    for o, d, r in (((-0.22, -0.14, 0.12), (-0.7, -1, 0.2), 0.12), ((0.23, -0.12, 0.09), (0.7, -1, 0.2), 0.105), ((-0.03, -0.26, 0.07), (-0.1, -1, 0.2), 0.08)):
        V.linh_chi(h, o, d, r, g)
    h.mesh("chitin", "TaiThap", rough=0.24, coat=0.6)


@hinh("TuyetLien", (0.75, 0.8, 0.86))
def tuyet_lien(het):
    """Hoa sen tuyết nở trên ụ tuyết kẹp đá. Đã hái: còn vành lá phủ sương."""
    u_dat("#e8f0f8", (0.56, 0.44), 0.13, 5, rough=0.75, scale=120)
    da_cuoi(7, 0.75, 1.05, "#4a5160", 9, rx=0.5, ry=0.4, size=(0.06, 0.12))
    if not het:
        dat(V.tuyet_lien, 0.8, (0.0, 0.02, 0.07))
        n = Hard()                              # nụ chưa nở bên cạnh
        o = np.array([0.36, -0.16, 0.05])
        n.tube([o, o + [0.02, -0.01, 0.12]], [0.02, 0.016], "#6a8a70", seg=14, n=8)
        n.mesh("skin", "CuongNu")
        h = Hard()
        for i in range(8):
            a = i * 2.4
            q = np.array([math.cos(a), math.sin(a), 0])
            d = q * 0.25 + np.array([0, 0, 1.0])
            h.blade(o + [0.02, -0.01, 0.11] + q * 0.018, d, -q + np.array([0, 0, 0.25]), 0.19, 0.105, "#a4cbe0", "#fbfdff", bend=-0.1, camber=0.3, nu=14, nv=9, shape="petal", glow=0.12)
        h.mesh("leaf", "Nu")
        return
    l, v = Hard(), Hard()
    for i in range(10):
        a = i * math.tau / 10 + 0.2
        q = np.array([math.cos(a), math.sin(a), 0])
        V.la_vien(l, v, q * 0.03 + [0, 0, 0.11], q + [0, 0, 0.45 if i % 2 else 0.12], [0, 0, 1.0], 0.3 if i % 2 else 0.36, 0.13, "#4a7a68", "#a8c8bc", bend=0.45, camber=0.15,
                  sang="#eaf6fc", glow=0.05, rang=0.05, gan="#dcecec")
    l.mesh("leaf", "La")
    v.mesh("skin", "Suong", rough=0.4)
    c = Hard()
    c.tube([(0, 0, 0.08), (0.0, 0, 0.17)], [0.03, 0.026], "#6a8a70", "#a8c08a", seg=16, n=8)
    c.mesh("skin", "Cuong")


@hinh("HuyenTinh", (0.72, 0.76, 0.86))
def huyen_tinh(het):
    """Chùm huyền tinh tím mọc trên đá đen phủ tuyết. Đã đào: chỉ còn chân tinh thể gãy, không sáng."""
    da_cuoi(9, 0.72, 1.05, "#3a3e4c", 31, rx=0.56, ry=0.42, size=(0.08, 0.17))
    if not het:
        dat(V.huyen_tinh, 1.08, (0, 0.02, 0.0), sang=0.35, sau=(0.1, 0.75, 0.28))
        h = Hard()
        for o, d, L, r in (((-0.42, -0.12, 0.04), (-0.35, -0.25, 1), 0.3, 0.05), ((-0.36, -0.2, 0.03), (0.1, -0.5, 1), 0.2, 0.036),
                           ((0.42, -0.1, 0.04), (0.45, -0.2, 1), 0.34, 0.052), ((0.36, -0.2, 0.03), (0.0, -0.5, 1), 0.19, 0.036)):
            h.crystal(o, d, L, r, V.TIM, V.TIM2, sides=6, glow=0.01, glow2=0.09)
        h.mesh("crystal", "TinhNho", trans=0.4, rough=0.25, coat=0.1)
        return
    g = np.random.default_rng(21)
    k, h = Hard(), Hard()
    for i in range(13):
        a = i * 2.4 + 1
        q = 0.09 + 0.26 * (i / 12) ** 0.6
        k.rock((math.cos(a) * q, math.sin(a) * q * 0.8, 0.05), (g.uniform(0.09, 0.14), g.uniform(0.09, 0.13), g.uniform(0.06, 0.11)), "#3a3e4c", seed=40 + i, cut=16, rough=0.5)
    k.mesh("stone", "Da", scale=16)
    for i in range(15):                         # chân gãy: lăng trụ ngắn, đầu vát lệch
        a = i * 2.4
        q = (i / 14) ** 0.6
        d = np.array([math.cos(a) * q * 0.7, math.sin(a) * q * 0.5, 1.0])
        h.crystal((math.cos(a) * q * 0.19, math.sin(a) * q * 0.14, 0.08), d, g.uniform(0.09, 0.17), (0.085 - 0.03 * q), "#2a1a4e", "#5a4a86", sides=6)
    h.mesh("crystal", "Chan", trans=0.15, rough=0.4, coat=0.1)
    b = Soft(0.0075, 0.05)
    for i in range(8):
        a = i * 2.4 + 0.4
        q = 0.2 + 0.14 * (i / 7)
        b.ball((math.cos(a) * q, math.sin(a) * q * 0.8, 0.1 - 0.12 * q), (g.uniform(0.06, 0.1), g.uniform(0.05, 0.09), 0.03), "#e8f0f8")
    b.mesh("skin", None, lambda P, N: 0.012 * (fbm(P, 18, 3) - 0.5), name="Tuyet", rough=0.75, scale=120)


def _xuong(P, N, C):
    """Màu xương phơi nắng: ố nâu loang lổ, vài đường nứt."""
    c = mix(col("#c4b18a"), col("#6e5636"), smooth(0.42, 0.68, fbm(P, 5, 4)) * 0.8)
    n = smooth(0.012, 0.0, np.abs(fbm(P * [1, 1, 0.6], 7, 2, 5) - 0.5)) * smooth(0.3, 0.5, noise(P, 4, 2))
    c = mix(c * (0.78 + 0.45 * fbm(P, 24, 3))[:, None], col("#2a1c12"), n * 0.8)
    return mix(c, col("#8a4a2c"), smooth(0.13, 0.02, P[:, 2]) * 0.75)       # chân bám cát đỏ


@hinh("ThuCot", (0.36, 0.17, 0.09))
def thu_cot(het):
    """Hài cốt thú cổ vùi nửa trong cát đỏ: đầu lâu có sừng, sườn cong, xương ống gãy lộ tuỷ sáng. Đã nhặt: mảnh vụn."""
    u_dat("#a87a54", (0.72, 0.5), 0.1, 6, kind="stone", c2="#c09468", scale=30)
    da_cuoi(5, 0.8, 1.05, "#8a5c42", 14, rx=0.6, ry=0.42, size=(0.03, 0.06))
    g = np.random.default_rng(8)
    b = Soft(0.0065, 0.03)
    if het:
        for x, y, a, c in ((-0.3, 0.08, 0.2, 0.2), (-0.14, 0.13, 0.12, 0.15), (0.34, 0.05, -0.25, 0.17)):
            b.tube([(x, y, 0.0), (x + a * 0.3, y, c * 0.6), (x + a * 0.7, y - 0.02, c)], [0.03, 0.026, 0.02], "#c4b18a", n=14)
        V.xg(b, (0.02, -0.16, 0.075), (0.24, -0.1, 0.08), 0.026, "#c4b18a", 1.5, 0)
        for i in range(9):
            a, q = g.random() * math.tau, g.uniform(0.15, 0.5)
            b.box((math.cos(a) * q, math.sin(a) * q * 0.7, 0.07), (0.035, 0.018, 0.01), 0.004, "#c4b18a", k=0.004, R=rot(*g.uniform(-30, 30, 2), g.uniform(0, 180)))
        b.mesh("bone", _xuong, lambda P, N: 0.006 * (fbm(P, 20, 3) - 0.5), name="ManhXuong")
        return
    # sọ: hộp sọ, mõm, gò má, hàm; hốc mắt và hốc mũi khoét sâu
    s = Soft(0.0065, 0.05)
    T, R = np.array([-0.24, -0.1, 0.2]), rot(12, 0, -14)
    p = lambda *q: T + R @ np.array(q, float)
    s.ball(p(0, 0.05, 0.04), (0.16, 0.17, 0.135), "#c4b18a", R=R)
    s.tube([p(0, -0.06, 0.0), p(0, -0.2, -0.05), p(0, -0.31, -0.085)], [0.115, 0.085, 0.062], "#c4b18a")
    for k in (1, -1):
        s.tube([p(k * 0.13, 0.06, 0.0), p(k * 0.165, -0.04, -0.03), p(k * 0.11, -0.14, -0.05)], [0.035, 0.034, 0.028], "#c4b18a")
        s.tube([p(k * 0.05, -0.05, 0.13), p(k * 0.125, -0.04, 0.09)], [0.032, 0.026], "#c4b18a")
        s.ball(p(k * 0.098, -0.088, 0.035), (0.05, 0.06, 0.046), "#1c0f0a", k=0.012, R=R, op="sub", stain=0.02)
        s.ball(p(k * 0.022, -0.335, -0.052), (0.016, 0.04, 0.03), "#1c0f0a", k=0.006, R=R, op="sub", stain=0.01)
    s.mesh("bone", _xuong, lambda P, N: 0.007 * (fbm(P, 18, 3) - 0.5), name="So")
    r = Hard()
    for k in (1, -1):                           # răng nanh, sừng có ngấn
        for i in range(4):
            o = p(k * (0.058 + 0.008 * i), -0.3 + 0.045 * i, -0.105 + 0.01 * i)
            r.tube([o + [0, 0, 0.03], o - [0, 0, 0.055 if i == 0 else 0.026]], [0.014, 0.002], "#d8c8a0", seg=10, n=8)
        r.tube([p(k * 0.1, 0.06, 0.12), p(k * 0.24, 0.1, 0.2), p(k * 0.36, 0.06, 0.34), p(k * 0.37, -0.04, 0.47), p(k * 0.31, -0.13, 0.55)],
               [0.056, 0.05, 0.037, 0.022, 0.004], "#4a3526", "#a08a68", seg=22, n=70, ridge=0.07, ridges=0)
    r.mesh("horn", "Sung")
    for i in range(5):                          # lồng ngực nằm ngửa: từng đôi sườn cong lên, xếp lùi dần về sau
        y, k = 0.36 - 0.1 * i, (0.72, 0.9, 1.0, 0.94, 0.74)[i]
        for e in (1, -1):
            x = 0.27 + e * g.uniform(-0.01, 0.01)
            m = 0.62 if (i, e) in ((4, -1), (1, 1)) else 1.0        # sườn gãy ngắn
            c = [(x + e * 0.05 * k, y, 0.02), (x + e * 0.24 * k, y - 0.01, 0.16 * k), (x + e * 0.27 * k, y - 0.03, 0.36 * k), (x + e * 0.14 * k, y - 0.05, 0.52 * k)]
            b.tube(c if m == 1.0 else c[:3], [0.03, 0.026, 0.021, 0.009][:len(c) if m == 1.0 else 3], "#c4b18a", n=26)
    b.tube([(0.27, 0.44, 0.03), (0.28, 0.15, 0.06), (0.25, -0.1, 0.03)], [0.035, 0.05, 0.035], "#c4b18a", n=24)
    b.mesh("bone", _xuong, lambda P, N: 0.006 * (fbm(P, 20, 3) - 0.5), name="Suon")
    dat(V.thu_cot, 0.36, (0.3, -0.3, 0.03), 14)


@hinh("HoaTinh", (0.10, 0.05, 0.035))
def hoa_tinh(het):
    """Hoả tinh mọc từ vỏ hắc diệu thạch nứt lộ dung nham. Đã đào: chân tinh thể cụt, kẽ đá còn âm ỉ."""
    da_cuoi(11, 0.75, 1.05, "#1e191a", 23, rx=0.56, ry=0.43, size=(0.07, 0.16))
    if not het:
        dat(V.hoa_tinh, 1.16, sang=0.6, sau=(0.1, 0.7, 0.22))
        h = Hard()
        for o, d, L, r in (((-0.42, -0.1, 0.03), (-0.5, -0.2, 1), 0.27, 0.05), ((0.43, -0.12, 0.03), (0.4, -0.3, 1), 0.25, 0.048), ((0.36, -0.22, 0.02), (0.0, -0.5, 1), 0.16, 0.036)):
            h.crystal(o, d, L, r, V.HOA, V.HOA2, sides=6, glow=0.03, glow2=0.23)
        h.mesh("crystal", "TinhNho", trans=0.2, rough=0.25, coat=0.1)
        return
    g = np.random.default_rng(41)
    h = Hard()
    for i in range(9):
        a = i * 2.4
        q = (i / 8) ** 0.6
        h.crystal((math.cos(a) * q * 0.18, math.sin(a) * q * 0.15, 0.09), (math.cos(a) * q * 0.6, math.sin(a) * q * 0.5, 1), g.uniform(0.1, 0.16), 0.1 - 0.03 * q, "#2a0a06", "#6a2410", sides=6, glow=0.02, glow2=0.05)
    h.mesh("crystal", "Chan", trans=0.1, rough=0.4, coat=0.1)
    V.da_hac_dieu(g, 12, 0.32, 100, nham=0.45)


# ------------------------------------------------------------------ render

def troi(sc):
    """Trời có dải sáng tối (sáng trung bình như sect_kit) để tinh thể, men nấm có gì mà phản chiếu."""
    nt = sc.world.node_tree
    bg = nt.nodes["Background"]
    tc, sx, mr, rp = (nt.nodes.new("ShaderNode" + k) for k in ("TexCoord", "SeparateXYZ", "MapRange", "ValToRGB"))
    nt.links.new(tc.outputs["Generated"], sx.inputs[0])
    mr.inputs["From Min"].default_value = -1
    nt.links.new(sx.outputs["Z"], mr.inputs["Value"])
    nt.links.new(mr.outputs[0], rp.inputs[0])
    e = rp.color_ramp.elements
    e[0].color, e[1].color = (0.12, 0.12, 0.12, 1), (0.42, 0.56, 0.8, 1)
    for x, c in ((0.47, (0.14, 0.15, 0.16, 1)), (0.55, (0.3, 0.38, 0.5, 1)), (0.7, (1.1, 1.15, 1.2, 1)), (0.8, (1.1, 1.15, 1.2, 1)), (0.87, (0.4, 0.54, 0.78, 1))):
        e.new(x).color = c
    nt.links.new(rp.outputs[0], bg.inputs[0])


def chup(name, out, nhap):
    f, het, dat_mau = HINH[name]
    t0 = time.time()
    S.begin(True)
    Q._MATS.clear()
    Q.reset()
    f(het)
    sc = bpy.context.scene
    sc.cycles.samples = 24 if nhap else 160
    sc.cycles.transparent_max_bounces = 16
    sc.cycles.sample_clamp_indirect = 4
    sc.cycles.film_transparent_glass = True
    S._setup_world_and_sun()
    troi(sc)
    ground = S._ground()
    b = next(n for n in ground.data.materials[0].node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*dat_mau, 1)
    ground.visible_camera = False
    bpy.context.view_layer.update()
    pts = []
    for p in Q.PARTS:
        m = np.array(p["ob"].matrix_world)
        co_ = np.empty(len(p["ob"].data.vertices) * 3, np.float32)
        p["ob"].data.vertices.foreach_get("co", co_)
        w = co_.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
        pts.append(w[w[:, 2] > -0.012])         # phần chìm dưới đất cắt bỏ khỏi khung
    P = np.concatenate(pts)
    u, v = P[:, 0], P[:, 1] * S.SIN_E + P[:, 2] * S.COS_E
    le = 6 / PPU
    x0, x1, y0, y1 = u.min() - le, u.max() + le, v.min() - le, v.max() + le
    W, H = math.ceil((x1 - x0) * PPU), math.ceil((y1 - y0) * PPU)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type, cam.data.clip_end = "ORTHO", 400
    cam.data.sensor_fit, cam.data.ortho_scale = "HORIZONTAL", W / PPU
    sc.collection.objects.link(cam)
    sc.camera = cam
    cx, cy = x0 + W / PPU / 2, y0 + H / PPU / 2
    cam.location = Vector((cx, cy / S.SIN_E, 0)) - Vector((0, S.COS_E, -S.SIN_E)) * 150
    cam.rotation_euler = (math.pi / 2 - S.CAM_ELEVATION, 0, 0)
    # cắt phần chìm dưới đất: mặt đất làm mặt nạ che (holdout), vẫn hắt sáng lên vật
    ground.is_holdout, ground.visible_camera = True, True
    ground.location.z = -0.012
    r = sc.render
    r.resolution_x, r.resolution_y, r.resolution_percentage = W, H, 100
    r.image_settings.file_format, r.image_settings.color_mode, r.image_settings.color_depth = "PNG", "RGBA", "8"
    path = os.path.join(out, name + ".png")
    r.filepath = path
    bpy.context.view_layer.update()
    goc = world_to_camera_view(sc, cam, Vector((0, 0, 0)))
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path)
    a = np.empty(W * H * 4, np.float32)
    im.pixels.foreach_get(a)
    a = a.reshape(H, W, 4)
    a[..., :3] = phong_cach.fresh(a[..., :3], sharpen=False)
    S.write_png(path, a[::-1])
    print("XONG", name, W, H, f"{time.time() - t0:.0f} s", flush=True)
    return dict(w=W, h=H, pivot=[goc.x, goc.y])


def tong_mon(out):
    """Render linh thảo, linh thạch của tông môn cho pixel.py sect3d: ảnh màu cỡ lớn và lớp nét."""
    import sect_assets as A

    def co_thua(name, center, radius, count, height, mat, **o):
        """Khóm cỏ thưa hơn, lá to hơn: cỏ dày của tông môn vẽ thành điểm pixel thì vón cục."""
        ob = S.grass(name, (0, 0, 0), radius * 0.8, max(count // 3, 9), height / 1.5, mat, **o)
        ob.location, ob.scale = center, (1.5, 1.5, 1.5)
        return ob

    A.grass = co_thua
    for ten in ("LinhThao", "LinhThach", "LinhThachCan"):
        d = os.path.join(out, ten)
        S.begin(True)
        S.S.ppu = PPU * 3
        A.ASSETS[ten][0]()
        for m in bpy.data.materials:                    # phát sáng mạnh thì tinh thể, nụ hoa bệt một màu
            if m.name in ("LinhThachCrystal", "SpiritBud"):
                b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
                b.inputs["Emission Strength"].default_value *= 0.3
        # tinh thể, nụ hoa mọc sát vật phía sau nên độ sâu gần bằng nhau: ghi số hiệu và thứ tự trước sau để pixel.py viền riêng
        noi = {i + 1: 1 + int(o.name.split()[-1]) for i, o in enumerate(S.S.objs) if o.name.split()[0] in ("crystal", "stub", "bud")}
        S.finish(ten, d, dict(noi=noi))
        for f in os.listdir(d):                         # bản pixel không dùng bóng, pháp tuyến, phát sáng
            if f.endswith(("_Shadow.png", "_Normal.png", "_Glow.png")):
                os.remove(os.path.join(d, f))
        # khung cắt, camera còn nguyên sau finish; cỏ ẩn đi để nét theo khối bên dưới
        sc = bpy.context.scene
        v, s = sc.view_layers[0], sc.render.image_settings
        v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = True
        s.media_type = "MULTI_LAYER_IMAGE"
        s.file_format, s.color_depth = "OPEN_EXR_MULTILAYER", "32"
        sc.cycles.samples, sc.cycles.filter_width, sc.cycles.max_bounces, sc.cycles.use_denoising = 1, 0.01, 0, False
        for i, o in enumerate(S.S.objs):
            o.pass_index = i + 1
            o.hide_render = o.name.startswith("tuft")
        sc.render.filepath = os.path.join(d, ten + "_net.exr")
        bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    out = os.path.abspath(args[0])
    if "--tong-mon" in args:
        return tong_mon(out)
    only = next((a[7:].split(",") for a in args if a.startswith("--only=")), list(HINH))
    os.makedirs(out, exist_ok=True)
    path = os.path.join(out, "diem_hai.json")
    meta = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {}
    for name in only:
        meta[name] = chup(name, out, "--nhap" in args)
        with open(path, "w", encoding="utf-8") as fh:
            json.dump(meta, fh, indent=1)


if __name__ == "__main__":
    main()
