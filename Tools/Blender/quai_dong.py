"""Động tác của quái trong game: dựng model mẫu (quai_loai.py), gắn xương, tạo dáng từng khung rồi render tám hướng
theo camera và nắng của cảnh, đổi màu như ô nền (phong_cach.py) và xếp vào một tấm ảnh.

    blender -b --factory-startup --python Tools/Blender/quai_dong.py -- <thư mục ra> [--only=thanh_lang]
        [--dong=chay,can] [--huong=0,2] [--nhap] [--pixel]

Ra: <Tên>.png (tấm ảnh nền trong, 96 px mỗi mét) và <Tên>.json (từng khung: chỗ trong ảnh, tâm xoay ở mặt đất giữa
các chân). --nhap: ít mẫu. --dong, --huong: chỉ vài động tác, vài hướng, ghi ra ảnh xem thử _xem_<Tên>.png chứ không
ghi tấm ảnh dùng trong game. Bộ xương, động tác của sói nằm ở đây, của nhện ở quai_nhen.py, của Thụ Yêu ở quai_cay.py, của Linh
Thố ở quai_tho.py, của Độc Phong ở quai_ong.py, của Nấm Yêu ở quai_nam.py, của Dược Xà ở quai_ran.py, của Hồ Quy ở quai_rua.py.
--pixel: bản tranh pixel. Chỉ render khung thô vào <thư mục ra>/<mã>_khung (màu, độ sâu, hướng mặt), rồi chạy
pixel.py quai_dong <thư mục ra>/<mã>_khung <thư mục ra> để vẽ và xếp tấm ảnh. Đầu, bàn chân, đuôi to hơn cho rõ dáng.
Kèm --dong thì chỉ render lại các động tác đó, khung cũ của động tác khác vẫn dùng được (cùng một cỡ khung).

Hướng: 0 nam (nhìn về camera), 1 đông nam, 2 đông, 3 đông bắc, 4 bắc, 5 tây bắc, 6 tây, 7 tây nam.
"""
import json
import math
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import phong_cach  # noqa: E402
import pixel as pixel_ve  # noqa: E402
import quai_cay as Y  # noqa: E402
import quai_kit as Q  # noqa: E402
import quai_loai as L  # noqa: E402
import quai_nam as M  # noqa: E402
import quai_nhen as N  # noqa: E402
import quai_ong as O  # noqa: E402
import quai_ran as R  # noqa: E402
import quai_rua as U  # noqa: E402
import quai_tho as T  # noqa: E402
import sect_kit as S  # noqa: E402
from diem_hai import troi  # noqa: E402
from quai_kit import ap, dich, phong_to, smooth, xoay  # noqa: E402

PPU = 96
PPU_THO, THO = 192, 4       # bản pixel: cỡ render khung thô, số điểm render mỗi điểm vẽ (48 điểm vẽ mỗi mét)
HUONG = 8
LE = 3                      # viền trong suốt quanh mỗi khung (px)


# ------------------------------------------------------------------ chân sói

def doan(a, b, a2, b2):
    """Xương a→b (tư thế gốc) chuyển sang a2→b2, chỉ xoay trong mặt phẳng dọc thân."""
    t = math.degrees(math.atan2(b2[2] - a2[2], b2[1] - a2[1]) - math.atan2(b[2] - a[2], b[1] - a[1]))
    m = np.eye(4)
    m[:3, :3] = Q.rot(t)
    return dich(np.asarray(a2, float)) @ m @ dich(-np.asarray(a, float))


def khop(s, t, l1, l2, sau):
    """Khớp giữa của chân hai đốt từ s tới t; sau=True: khớp gập về phía đuôi. Với không tới thì duỗi thẳng."""
    d = np.array([t[1] - s[1], t[2] - s[2]])
    n = float(np.hypot(*d))
    r = min(max(n, abs(l1 - l2) + 1e-3), (l1 + l2) * 0.998)
    if n > r:
        t = np.array([t[0], s[1] + d[0] * r / n, s[2] + d[1] * r / n])
    a = math.acos(max(-1, min(1, (l1 * l1 + r * r - l2 * l2) / (2 * l1 * r))))
    g = math.atan2(d[1], d[0])
    e = [np.array([s[0], s[1] + l1 * math.cos(g + k * a), s[2] + l1 * math.sin(g + k * a)]) for k in (1, -1)]
    return max(e, key=lambda v: v[1] if sau else -v[1]), t


# ------------------------------------------------------------------ xương sói (thân dựng bằng quai_loai.khung_soi)

TRUOC = dict(a=(0.088, -0.29, 0.655), b=(0.092, -0.25, 0.45), c=(0.088, -0.272, 0.2), f=(0.09, -0.29, 0.055))
SAU = dict(a=(0.08, 0.40, 0.60), b=(0.09, 0.29, 0.41), c=(0.087, 0.49, 0.264), f=(0.089, 0.455, 0.055))
CO, DAU, HAM = (0, -0.32, 0.68), (0, -0.60, 0.87), (0, -0.665, 0.846)
DUOI = [(0, 0.5, 0.67), (0, 0.61, 0.61), (0, 0.69, 0.47)]
XUONG = ["hong", "nguc", "co", "dau", "ham", "tai", "duoi0", "duoi1", "duoi2"] + \
        [k + str(i) + s for k in ("T", "S") for s in "LR" for i in range(4)]
X = {n: i for i, n in enumerate(XUONG)}


def _cach(P, a, b):
    """Khoảng cách tới đoạn a-b và tham số dọc đoạn."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    ab = b - a
    t = ((P - a) @ ab) / (ab @ ab)
    return np.linalg.norm(P - a - np.clip(t, 0, 1)[:, None] * ab, axis=1), t


def trong_so(P, name):
    """Trọng số từng điểm theo xương, tính từ chỗ của điểm ở tư thế gốc."""
    P = np.asarray(P, float)
    x, y, z = P.T
    ax = np.abs(x)
    M = np.stack([ax, y, z], 1)
    W = np.zeros((len(P), len(XUONG)))
    con = np.ones(len(P))                       # phần trọng số chưa chia

    def lay(w, *b):
        nonlocal con
        w = np.clip(w, 0, 1) * con
        for n, k in b:
            W[:, X[n]] += w * k
        con = con - w

    trai = x >= 0
    for ten, c in (("T", TRUOC), ("S", SAU)):
        d1, t1 = _cach(M, c["b"], c["c"])
        d2, _ = _cach(M, c["c"], c["f"])
        d3, _ = _cach(M, c["f"], (c["f"][0], c["f"][1] - 0.08, 0.02))
        d = np.minimum(np.minimum(d1, d2), d3)
        gan = (y < -0.1) if ten == "T" else (y > 0.1) & (y < 0.56 + 0.1 * (z < 0.2))
        if ten == "T":
            chan = np.maximum(smooth(0.066, 0.044, d) * smooth(0.52, 0.42, z), smooth(0.39, 0.36, z)) * gan
            tay = 0.8 * smooth(0.045, 0.085, ax) * smooth(0.655, 0.53, z) * smooth(-0.13, -0.19, y) * smooth(-0.43, -0.37, y)
        else:
            chan = np.maximum(smooth(0.075, 0.05, d) * smooth(0.47, 0.40, z), smooth(0.37, 0.33, z)) * gan
            dh, _ = _cach(M, c["a"], c["b"])
            tay = 0.92 * smooth(0.03, 0.07, ax) * smooth(0.67, 0.55, z) * smooth(0.19, 0.11, dh)
        tay = np.maximum(tay * gan, chan)
        ban = smooth(0.082, 0.05, z)            # bàn chân
        co_ = smooth(0.235, 0.17, z) if ten == "T" else smooth(0.29, 0.235, z) * smooth(0.36, 0.42, y)
        cang = smooth(0.475, 0.42, z) if ten == "T" else smooth(-0.12, 0.2, t1)
        cang = cang * chan
        k = [1 - cang, cang * (1 - co_), cang * co_ * (1 - ban), cang * co_ * ban]
        for s, m in (("L", trai), ("R", ~trai)):
            lay(tay * m, *[(f"{ten}{i}{s}", k[i]) for i in range(4)])
    # đuôi
    dg = np.where(z > 0.5, smooth(0.47, 0.56, y), smooth(0.56, 0.6, y)) * smooth(0.11, 0.09, ax)
    d1, d2 = smooth(0.645, 0.57, z), smooth(0.51, 0.42, z)
    lay(dg, ("duoi0", 1 - d1), ("duoi1", d1 * (1 - d2)), ("duoi2", d1 * d2))
    # cổ, đầu
    v = np.subtract(DAU, CO)
    t = (P - CO) @ v / (v @ v)
    dau = smooth(0.72, 1.02, t) if name not in ("Dau", "Mat", "Mui", "Rang", "AnPhong") else np.ones(len(P))
    ham = smooth(0.8515, 0.8455, z) * smooth(-0.655, -0.71, y)
    if name == "Rang":
        ham = np.zeros(len(P))
    tai = smooth(0.945, 0.975, z) * smooth(-0.69, -0.66, y) * smooth(-0.55, -0.58, y) * smooth(0.03, 0.045, ax)
    lay(dau, ("dau", (1 - ham) * (1 - tai)), ("ham", ham * (1 - tai)), ("tai", tai))
    lay(smooth(-0.05, 0.42, t) * (y < -0.2), ("co", 1.0))
    ng = smooth(0.27, -0.09, y)
    lay(np.ones(len(P)), ("nguc", ng), ("hong", 1 - ng))
    return W


def xuong_soi(p):
    """Ma trận từng xương cho dáng p (dict, thiếu thì 0). Dài tính theo cỡ gốc của model."""
    g = lambda k: p.get(k, 0.0)                 # noqa: E731
    goc = dich((g("dx"), g("dy"), g("dz"))) @ xoay((0, 0.1, g("tam") or 0.6), g("chuc"), g("lan"), g("quay"))
    nguoc = np.linalg.inv(goc)
    B = {}
    B["hong"] = xoay((0, 0.15, 0.66), -g("gap")) @ xoay((0, 0.15, 0.66), 0, 0, g("uon"))
    B["nguc"] = xoay((0, 0.05, 0.66), g("gap")) @ xoay((0, 0.05, 0.66), 0, 0, -g("uon"))
    B["co"] = B["nguc"] @ xoay(CO, g("co"), 0, g("co_ngang"))
    B["dau"] = B["co"] @ xoay(DAU, g("dau"), g("dau_nghieng"), g("dau_ngang"))
    if p.get("pixel"):
        B["dau"] = B["dau"] @ phong_to((0, -0.52, 0.84), 1.24)
    B["ham"] = B["dau"] @ xoay(HAM, g("ham"))
    B["tai"] = B["dau"] @ xoay((0, -0.62, 0.95), g("tai"))
    B["duoi0"] = B["hong"] @ xoay(DUOI[0], g("duoi"), 0, g("ve"))
    B["duoi1"] = B["duoi0"] @ xoay(DUOI[1], 0.7 * g("duoi") + g("duoi2"), 0, 0.8 * g("ve"))
    B["duoi2"] = B["duoi1"] @ xoay(DUOI[2], 0.5 * g("duoi") + g("duoi2"), 0, 0.8 * g("ve2"))
    if p.get("pixel"):
        B["duoi1"], B["duoi2"] = B["duoi1"] @ phong_to(DUOI[1], 1.15), B["duoi2"] @ phong_to(DUOI[2], 1.3)
    for ten, c, than in (("T", TRUOC, "nguc"), ("S", SAU, "hong")):
        for s, m in (("L", 1), ("R", -1)):
            a, b, k, f = (np.array(c[i], float) * [m, 1, 1] for i in "abcf")
            dy, dz, co_, ban = p.get(ten + s, (0, 0, 0, 0))
            a2 = ap(B[than], a) + [0, (0.22 if ten == "T" else 0.06) * dy, 0]
            if p.get("tha"):                    # chân thả lỏng theo thân, không bám đất
                f2, nghieng = f + [0, dy, dz], 0.0
            else:
                f2, nghieng = ap(nguoc, f + [g("dx"), dy, dz]), g("chuc")
                f2[0] = f[0]
            huong = Q.rot(co_) @ (f - k)
            k2 = f2 - huong
            l1, l2 = np.linalg.norm((b - a)[1:]), np.linalg.norm((k - b)[1:])
            b2, k3 = khop(a2, k2, l1, l2, ten == "T")
            f3 = k3 + huong
            R = [doan(a, b, a2, b2), doan(b, k, b2, k3), doan(k, f, k3, f3)]
            bx = np.eye(4)
            bx[:3, :3] = Q.rot(ban - nghieng)
            R.append(dich(f3) @ bx @ dich(-f))
            if p.get("pixel"):
                R[2], R[3] = R[2] @ phong_to(f, 1.22), R[3] @ phong_to((f[0], f[1], 0), 1.32)
            for i in range(4):
                B[f"{ten}{i}{s}"] = R[i]
    return np.stack([goc @ B[n] for n in XUONG])


# ------------------------------------------------------------------ động tác của sói

def _buoc(t, duty, dai, cao, gap, truoc):
    """Một chân ở pha t (0..1): đặt trước, kéo ra sau rồi nhấc, gập, vươn tới. Trả về (dy, dz, góc cổ chân, góc bàn chân)."""
    t %= 1.0
    if t < duty:
        q = t / duty
        dy = dai * (q - 0.5)
        co_ = 60 * dy + (22 if truoc else 14) * smooth(0.65, 1.0, q)
        return dy, 0.02 * smooth(0.8, 1.0, q), co_, 26 * smooth(0.75, 1.0, q)
    q = (t - duty) / (1 - duty)
    e = q * q * (3 - 2 * q)
    dy = dai * (0.5 - e)
    dau = 30 * dai + (22 if truoc else 14)
    cuoi = -30 * dai
    co_ = dau * (1 - e) + cuoi * e + gap * math.sin(math.pi * min(1, q * 1.12)) ** 1.3
    return dy, 0.02 * (1 - q) + cao * math.sin(math.pi * q) ** 0.9, co_, 26 * (1 - q) + 0.55 * gap * math.sin(math.pi * q)


def soi_dung(i, n):
    a = math.tau * i / n
    nghe = 1.0 if i == n // 2 else 0.0
    return dict(TL=(-0.05, 0, -3, 0), TR=(0.055, 0, 4, 0), SL=(0.075, 0, 4, 0), SR=(-0.055, 0, -3, 0),
                dz=-0.022 + 0.006 * math.sin(a), gap=0.8 * math.sin(a), co=7 + 2.0 * math.sin(a - 0.6), dau=-5 - 1.5 * math.sin(a),
                dau_ngang=5 * math.sin(a), tai=8 * nghe, duoi=-3 + 2 * math.sin(a), ve=9 * math.sin(a), ve2=12 * math.sin(a - 0.8),
                ham=1.5 + 1.5 * math.sin(a))


def soi_di(i, n):
    t = i / n
    a = math.tau * t
    p = dict(dz=-0.045 + 0.008 * math.cos(2 * a), co=17 + 2.5 * math.sin(2 * a), dau=-9 - 2 * math.sin(2 * a), uon=3.2 * math.sin(a),
             duoi=-2, ve=8 * math.sin(a), ve2=10 * math.sin(a - 0.9), gap=1.2 * math.sin(2 * a), ham=2)
    for k, o in (("SL", 0.0), ("TL", 0.25), ("SR", 0.5), ("TR", 0.75)):
        p[k] = _buoc(t - o, 0.62, 0.40 if k[0] == "T" else 0.38, 0.055, 52 if k[0] == "T" else 26, k[0] == "T")
    return p


def soi_chay(i, n):
    """Phi nước đại: hai chân sau đạp, thân duỗi bay, hai chân trước chống, thân co lại."""
    t = i / n
    a = math.tau * (t - 0.10)
    p = dict(dz=-0.045 + 0.035 * math.sin(2 * a + 0.5), chuc=-5.5 * math.sin(a + 0.2), gap=-11 * math.sin(a - 0.35), co=20 + 9 * math.sin(a), dau=-17 - 6 * math.sin(a),
             tai=16, duoi=44 + 9 * math.sin(a + 0.8), duoi2=-4, ve=4 * math.sin(a), ham=9)
    for k, o in (("SL", 0.0), ("SR", 0.09), ("TL", 0.47), ("TR", 0.57)):
        d = _buoc(t - o, 0.27, 0.56 if k[0] == "T" else 0.60, 0.14 if k[0] == "T" else 0.07, 74 if k[0] == "T" else 14, k[0] == "T")
        p[k] = (d[0] + (0.03 if k[0] == "T" else -0.04), *d[1:])
    return p


def _noi(khung, i):
    """Dáng thứ i của một danh sách dáng (dict); khoá thiếu là 0."""
    return khung[i]


CAN = [
    # thu người
    dict(dy=0.05, dz=-0.05, chuc=2, co=14, dau=-8, ham=5, tai=14, duoi=8),
    dict(dy=0.11, dz=-0.12, chuc=4, gap=3, co=20, dau=-14, ham=9, tai=24, duoi=16),
    dict(dy=0.14, dz=-0.15, chuc=5, gap=5, co=22, dau=-18, ham=13, tai=30, duoi=20),
    # lao
    dict(dy=-0.06, dz=-0.05, chuc=-11, gap=-5, co=8, dau=-12, ham=34, tai=30, duoi=40,
         TL=(-0.16, 0.10, 40, 25), TR=(-0.10, 0.07, 30, 20), SL=(0.05, 0.0, 18, 14), SR=(0.03, 0, 16, 12)),
    dict(dy=-0.24, dz=0.02, chuc=-13, gap=-8, co=14, dau=-10, ham=40, tai=32, duoi=52,
         TL=(-0.42, 0.20, 18, 20), TR=(-0.36, 0.16, 26, 24), SL=(0.02, 0.03, 34, 32), SR=(0.0, 0.02, 32, 30)),
    # ngoạm
    dict(dy=-0.30, dz=-0.02, chuc=-5, gap=-6, co=24, dau=-2, ham=6, tai=30, duoi=46,
         TL=(-0.46, 0.08, 2, 6), TR=(-0.42, 0.05, 8, 10), SL=(-0.06, 0.02, 30, 28), SR=(-0.1, 0.03, 34, 30)),
    dict(dy=-0.29, dz=-0.08, chuc=3, gap=2, co=28, co_ngang=10, dau=2, dau_nghieng=14, dau_ngang=12, ham=2, tai=28, duoi=34,
         TL=(-0.42, 0, -6, 0), TR=(-0.38, 0, -4, 0), SL=(-0.16, 0.02, 12, 12), SR=(-0.22, 0.03, 16, 14)),
    dict(dy=-0.24, dz=-0.08, chuc=2, gap=3, co=24, co_ngang=-10, dau=-2, dau_nghieng=-14, dau_ngang=-12, ham=4, tai=24, duoi=24,
         TL=(-0.34, 0, -4, 0), TR=(-0.30, 0, -4, 0), SL=(-0.22, 0, 2, 0), SR=(-0.22, 0, 2, 0)),
    # lùi về
    dict(dy=-0.14, dz=-0.05, chuc=1, gap=2, co=16, dau=-8, ham=5, tai=16, duoi=12,
         TL=(-0.16, 0.05, 22, 10), TR=(-0.20, 0, 0, 0), SL=(-0.14, 0, 0, 0), SR=(-0.10, 0.03, 12, 8)),
    dict(dy=-0.05, dz=-0.03, co=11, dau=-6, ham=3, tai=8, duoi=4,
         TL=(-0.03, 0, 0, 0), TR=(-0.07, 0.03, 14, 8), SL=(-0.05, 0.02, 10, 6), SR=(-0.02, 0, 0, 0)),
]
TRUNG = [
    dict(dy=0.08, dz=-0.05, chuc=-5, gap=4, co=-10, co_ngang=22, dau=-14, dau_ngang=20, dau_nghieng=-18, ham=26, tai=36, duoi=-14, uon=7,
         TL=(0.02, 0.05, 24, 18), TR=(0.0, 0, 0, 0)),
    dict(dy=0.13, dz=-0.10, chuc=2, gap=7, co=8, co_ngang=16, dau=-6, dau_ngang=14, dau_nghieng=-10, ham=16, tai=34, duoi=-16, uon=5,
         TL=(0.08, 0, 4, 0), TR=(0.0, 0, -2, 0), SL=(0.06, 0.02, 10, 6)),
    dict(dy=0.06, dz=-0.06, chuc=2, gap=4, co=13, co_ngang=6, dau=-8, dau_ngang=5, ham=7, tai=20, duoi=-6, uon=2,
         TL=(0.04, 0, 2, 0), SL=(0.05, 0, 2, 0)),
]
# ngã nghiêng: tam là độ cao trục lăn, hạ dần xuống bằng nửa bề dày thân
CHET = [
    dict(dy=0.05, dz=-0.08, chuc=-6, gap=5, co=-12, co_ngang=18, dau=-18, dau_nghieng=-20, ham=32, tai=34, duoi=-10, uon=6,
         TL=(0.02, 0.05, 30, 20), TR=(-0.05, 0, 0, 0)),
    dict(dy=0.05, dz=-0.20, chuc=11, gap=6, lan=8, co=14, co_ngang=12, dau=6, dau_nghieng=-14, ham=20, tai=30, duoi=-12,
         TL=(0.10, 0.03, 62, 40), TR=(0.02, 0.02, 48, 34), SL=(-0.05, 0, 0, 0), SR=(0.02, 0, 4, 0)),
    dict(dx=-0.10, dy=0.02, dz=-0.31, chuc=8, gap=4, lan=30, co=16, dau=12, ham=14, tai=24, duoi=-8, tha=1,
         TL=(0.02, 0.22, 60, 40), TR=(0.05, 0.24, 70, 50), SL=(-0.10, 0.20, 10, 10), SR=(-0.06, 0.18, 10, 10)),
    dict(dx=-0.20, dy=0, dz=-0.40, chuc=3, gap=2, lan=62, co=10, dau=10, ham=12, tai=18, duoi=6, tha=1,
         TL=(-0.06, 0.13, 40, 26), TR=(0.02, 0.16, 50, 34), SL=(-0.05, 0.10, 6, 8), SR=(0.03, 0.10, 8, 8)),
    dict(dx=-0.25, dy=0, dz=-0.455, lan=88, co=-4, dau=4, ham=12, tai=14, duoi=22, tha=1,
         TL=(-0.12, 0.06, 26, 20), TR=(-0.02, 0.08, 34, 24), SL=(0.02, 0.05, 8, 10), SR=(0.10, 0.05, 12, 12)),
    dict(dx=-0.25, dy=0, dz=-0.435, lan=80, co=-9, dau=-6, ham=10, tai=12, duoi=30, tha=1,
         TL=(-0.13, 0.08, 24, 22), TR=(-0.03, 0.10, 32, 26), SL=(0.04, 0.06, 10, 12), SR=(0.12, 0.05, 14, 14)),
    dict(dx=-0.25, dy=0, dz=-0.462, lan=90, co=2, dau=6, ham=9, tai=10, duoi=20, tha=1,
         TL=(-0.09, 0.05, 28, 24), TR=(0.01, 0.07, 36, 28), SL=(0.03, 0.04, 10, 12), SR=(0.11, 0.04, 14, 14)),
]
# động tác: (hàm dáng hoặc danh sách dáng, số khung)
SOI = dict(dung=(soi_dung, 8), di=(soi_di, 8), chay=(soi_chay, 8), can=(CAN, len(CAN)), trung=(TRUNG, len(TRUNG)),
           chet=(CHET, len(CHET)))


def mau_soi(parts, pixel):
    """Nắng ngoài trời cùng bước đổi màu làm lông rực hơn bản vẽ, nên bớt bão hoà, bớt sáng (bom: riêng dải bờm)."""
    o = dict(bao_hoa=1.35, sang=1.0, bom=1.5) if pixel else dict(bao_hoa=0.72, sang=0.85, bom=0.5)
    bom = [p["ob"] for p in parts if p["ob"].name.startswith("Bom")]
    for i, p in enumerate(parts):
        ob = p["ob"]
        if p["kind"] not in ("hair", "under"):
            continue
        at = ob.data.attributes["Col"].data
        c = np.empty(len(at) * 4, np.float32)
        at.foreach_get("color", c)
        c = c.reshape(-1, 4)
        xam = c[:, :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)
        la_bom = ob in bom or i and parts[i - 1]["ob"] in bom
        c[:, :3] = (xam[:, None] + (c[:, :3] - xam[:, None]) * o["bao_hoa"]) * (o["bom"] if la_bom else o["sang"])
        if ob.name.startswith("Dau"):           # lòng miệng đỏ sẫm, chỉ thấy khi há
            V = np.asarray(p["V"])
            m = (xam < 0.012) & (V[:, 1] < -0.70) & (np.abs(V[:, 2] - 0.848) < 0.008)
            c[m, :3] = Q.col("#5a1518")
        at.foreach_set("color", c.ravel())


def rang_soi(ob, V, W):
    """Mỗi chiếc răng cứng theo một hàm: răng dưới (chân răng ở dưới) đi theo hàm dưới."""
    n = len(V)
    cha = np.arange(n)
    e = np.empty(len(ob.data.edges) * 2, np.int32)
    ob.data.edges.foreach_get("vertices", e)
    e = e.reshape(-1, 2)
    for _ in range(200):
        m = np.minimum(cha[e[:, 0]], cha[e[:, 1]])
        moi = cha.copy()
        np.minimum.at(moi, e[:, 0], m)
        np.minimum.at(moi, e[:, 1], m)
        if (moi == cha).all():
            break
        cha = moi
    for g in np.unique(cha):
        i = cha == g
        if V[i, 2].max() > 0.8605 and V[i, 2].min() > 0.826:
            W[i] = 0
            W[i, X["ham"]] = 1
    return W


# loài: tên tệp, cỡ so với model mẫu, bộ xương (xuong), trọng số từng điểm (nang), sửa trọng số riêng của răng (rang), động
# tác, chỉnh màu trước khi render (mau), giữ bao nhiêu phần lông (sợi còn lại to lên cho kín)
QUAI = dict(thanh_lang=dict(ten="ThanhLang", co=1.2, xuong=xuong_soi, nang=trong_so, rang=rang_soi, dong=SOI, mau=mau_soi, long=0.4),
            doc_chu=dict(ten="DocChu", co=1.0, xuong=N.xuong_nhen, nang=N.trong_so, dong=N.DONG, mau=N.mau, long=0.4),
            thu_yeu=dict(ten="ThuYeu", co=1.0, xuong=Y.xuong_cay, nang=Y.trong_so, dong=Y.DONG, mau=Y.mau, long=1.0, mot=Y.MOT),
            linh_tho=dict(ten="LinhTho", co=1.3, xuong=T.xuong_tho, nang=T.trong_so, dong=T.DONG, mau=T.mau, long=0.3),
            doc_phong=dict(ten="DocPhong", co=1.2, xuong=O.xuong_ong, nang=O.trong_so, dong=O.DONG, mau=O.mau, long=0.5),
            nam_yeu=dict(ten="NamYeu", co=1.15, xuong=M.xuong_nam, nang=M.trong_so, dong=M.DONG, mau=M.mau, long=1.0, mot=M.MOT),
            duoc_xa=dict(ten="DuocXa", co=1.1, xuong=R.xuong_ran, nang=R.trong_so, dong=R.DONG, mau=R.mau, long=1.0),
            ho_quy=dict(ten="HoQuy", co=1.0, xuong=U.xuong_rua, nang=U.trong_so, dong=U.DONG, mau=U.mau, long=1.0, mot=U.MOT))


# ------------------------------------------------------------------ dựng và tạo dáng

class Con:
    """Một con quái đã dựng: giữ chỗ gốc của mọi điểm và sợi lông, mỗi khung ghi chỗ mới vào lưới."""

    def __init__(self, ma, pixel=False):
        self.o = QUAI[ma]
        self.pixel = pixel
        goc, giu = L.fur, self.o["long"]

        def thua(part, count, length, flow, **k):
            k["radius"] = k.get("radius", 0.0011) / giu ** 0.55
            return goc(part, int(count * giu), length, flow, **k)

        L.fur = thua
        try:
            next(q for q in L.LIST if q.id == ma).build()
        finally:
            L.fur = goc
        self.o["mau"](Q.PARTS, pixel)
        self.phan = []
        for p in Q.PARTS:
            ob = p["ob"]
            V = np.asarray(p["V"], float)
            if p["kind"] == "hair":
                W = self.o["nang"](V.reshape(-1, 5, 3)[:, 0], ob.name.split(".")[0])
            else:
                W = self.o["nang"](V, ob.name.split(".")[0])
                if ob.name.startswith("Rang") and "rang" in self.o:
                    W = self.o["rang"](ob, V, W)
            ob.pass_index = len(self.phan) + 1
            self.phan.append((ob, V, W.astype(np.float32), p["kind"] == "hair"))

    def dang(self, p):
        """Đặt dáng, trả về mọi điểm (đã nhân cỡ) để đo khung."""
        B = self.o["xuong"](dict(p, pixel=self.pixel))[:, :3, :].reshape(-1, 12).astype(np.float32)
        diem = []
        for ob, V, W, long in self.phan:
            M = (W @ B).reshape(-1, 3, 4)
            if long:
                P = V.reshape(-1, 5, 3)
                P = np.einsum("nij,nkj->nki", M[:, :, :3], P) + M[:, None, :, 3]
                P = P.reshape(-1, 3).astype(np.float32)
                ob.data.position_data.foreach_set("vector", P.ravel())
            else:
                P = (np.einsum("nij,nj->ni", M[:, :, :3], V) + M[:, :, 3]).astype(np.float32)
                ob.data.vertices.foreach_set("co", P.ravel())
                ob.data.update()
            ob.data.update_tag()
            diem.append(P[::7] if long else P[::3])
        return np.vstack(diem) * self.o["co"]


def nhom_huong(o, d, p, huong):
    """Dáng này render cho những hướng nào: thường là mọi hướng cùng một dáng. Động tác trong `mot` chỉ có hướng 0; dáng có
    `quay_lung` thì ba hướng quay lưng về camera dùng dáng đó."""
    if d in o.get("mot", ()):
        return [(p, [k for k in huong if k == 0])]
    if "quay_lung" in p:
        lung = [k for k in huong if k in (3, 4, 5)]
        return [v for v in ((p, [k for k in huong if k not in lung]), (p["quay_lung"], lung)) if v[1]]
    return [(p, list(huong))]


def chieu(P, k):
    """Điểm của con quái quay mặt hướng k, trên màn hình (m)."""
    a = math.radians(45 * k)
    x = P[:, 0] * math.cos(a) - P[:, 1] * math.sin(a)
    y = P[:, 0] * math.sin(a) + P[:, 1] * math.cos(a)
    return x, y * S.SIN_E + P[:, 2] * S.COS_E


def xep(cao_rong, rong):
    """Xếp các khung (w, h) thành từng hàng trên tấm ảnh rộng cho trước. Trả về chỗ từng khung và chiều cao tấm."""
    o, x, y, cao = [None] * len(cao_rong), 0, 0, 0
    for i in sorted(range(len(cao_rong)), key=lambda i: -cao_rong[i][1]):
        w, h = cao_rong[i]
        if x + w > rong:
            x, y, cao = 0, y + cao, 0
        o[i] = (x, y)
        x, cao = x + w, max(cao, h)
    return o, y + cao


def lop_net(sc, long_, path):
    """Render thêm một lượt không lông, một mẫu: độ sâu, số hiệu bộ phận, độ hứng sáng, cho nét bên trong của tranh pixel."""
    r, v, s = sc.render, sc.view_layers[0], sc.render.image_settings
    cu = r.filepath, sc.cycles.samples, sc.cycles.filter_width, sc.cycles.max_bounces
    khu = sc.cycles.use_denoising
    v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = True
    s.media_type, r.filepath = "MULTI_LAYER_IMAGE", path
    s.file_format, s.color_depth = "OPEN_EXR_MULTILAYER", "32"
    sc.cycles.samples, sc.cycles.filter_width, sc.cycles.max_bounces, sc.cycles.use_denoising = 1, 0.01, 0, False
    for o in long_:
        o.hide_render = True
    bpy.ops.render.render(write_still=True)
    for o in long_:
        o.hide_render = False
    r.filepath, sc.cycles.samples, sc.cycles.filter_width, sc.cycles.max_bounces = cu
    sc.cycles.use_denoising = khu
    v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = False
    s.media_type = "IMAGE"
    s.file_format, s.color_mode, s.color_depth = "PNG", "RGBA", "8"
    n = pixel_ve.doc_net(path, 1.0)
    return dict(sau=n["sau"].astype(np.float32), so=n["so"].astype(np.uint8), nang=n["nang"].astype(np.float16))


def chup(ma, out, dong, huong, nhap, pixel=False):
    t0 = time.time()
    ppu = PPU_THO if pixel else PPU
    o = QUAI[ma]
    S.begin(True)
    Q._MATS.clear()
    Q.reset()
    con = Con(ma, pixel)
    sc = bpy.context.scene
    sc.cycles.samples = 24 if pixel else 20 if nhap else 72
    # một điểm vẽ gộp 16 điểm render nên không cần khử nhiễu (với quái to, khử nhiễu chiếm gần hết thời gian)
    sc.cycles.use_denoising = not pixel
    sc.cycles.sample_clamp_indirect = 4
    sc.cycles_curves.shape = "RIBBONS"
    sc.render.use_persistent_data = False
    S._setup_world_and_sun()
    troi(sc)
    # mỗi hướng một bản dùng chung lưới, xếp cạnh nhau trên ảnh; lùi dần theo hướng nhìn để không đổ bóng lên nhau
    goc, long_, cua = [], [], []
    for j, k in enumerate(huong):
        e = bpy.data.objects.new(f"Huong{k}", None)
        sc.collection.objects.link(e)
        e.rotation_euler = (0, 0, math.radians(45 * k))
        e.scale = (o["co"],) * 3
        goc.append(e)
        cua.append([])
        for ob, *_ in con.phan:
            b = ob if j == 0 else bpy.data.objects.new(ob.name, ob.data)
            b.pass_index = ob.pass_index
            if j:
                sc.collection.objects.link(b)
            b.parent = e
            cua[j].append(b)
            if _[-1]:
                long_.append(b)
    moi = []
    for d, (f, n) in o["dong"].items():
        moi += [(d, i, f(i, n) if callable(f) else f[i]) for i in range(n)]
    dang = [v for v in moi if v[0] in dong]
    # khung chung đủ chứa mọi dáng, mọi hướng; bản pixel tính cả động tác không render lần này để cỡ khung không đổi
    lo, hi = np.full(2, 1e9), np.full(2, -1e9)
    for q, ks in (v for d, _, p in (moi if pixel else dang) for v in nhom_huong(o, d, p, huong)):
        P = con.dang(q)
        for k in ks:
            u = np.stack(chieu(P, k), 1)
            lo, hi = np.minimum(lo, u.min(0)), np.maximum(hi, u.max(0))
    x0, y0 = np.floor(lo * ppu).astype(int) - LE - 2
    x1, y1 = np.ceil(hi * ppu).astype(int) + LE + 2
    if pixel:                                   # khung khớp lưới điểm vẽ
        x0, y0, x1, y1 = x0 // THO * THO, y0 // THO * THO, -(-x1 // THO) * THO, -(-y1 // THO) * THO
    cw, ch = int(x1 - x0), int(y1 - y0)
    W, H = cw * len(huong), ch
    nhin = Vector((0, S.COS_E, -S.SIN_E))
    for j, e in enumerate(goc):
        e.location = Vector(((j * cw - x0) / ppu, 0, 0)) + nhin * (j * 9.0)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type, cam.data.clip_end = "ORTHO", 600
    cam.data.sensor_fit, cam.data.ortho_scale = "HORIZONTAL", W / ppu
    sc.collection.objects.link(cam)
    sc.camera = cam
    cy = (y0 + H / 2) / ppu
    cam.location = Vector((W / ppu / 2, cy / S.SIN_E, 0)) - nhin * 150
    cam.rotation_euler = (math.pi / 2 - S.CAM_ELEVATION, 0, 0)
    r = sc.render
    r.resolution_x, r.resolution_y, r.resolution_percentage = W, H, 100
    r.image_settings.file_format, r.image_settings.color_mode, r.image_settings.color_depth = "PNG", "RGBA", "8"
    tam = os.path.join(out, "_tam.png")
    r.filepath = tam
    print(f"DUNG {ma}: khung {cw}x{ch}, {len(dang)} dáng x {len(huong)} hướng, {time.time() - t0:.0f} s", flush=True)
    anh = []
    for d, i, p in dang:
        t1 = time.time()
        a, net = np.zeros((H, W, 4), np.float32), None
        nhom = nhom_huong(o, d, p, huong)
        for q, ks in nhom:
            con.dang(q)
            for j, k in enumerate(huong if len(nhom) > 1 or len(ks) < len(huong) else ()):
                for b in cua[j]:
                    b.hide_render = k not in ks
            bpy.context.view_layer.update()
            bpy.ops.render.render(write_still=True)
            im = bpy.data.images.load(tam, check_existing=False)
            b = np.empty(W * H * 4, np.float32)
            im.pixels.foreach_get(b)
            bpy.data.images.remove(im)
            b = b.reshape(H, W, 4)
            n = lop_net(sc, [v for v in long_ if not v.hide_render], os.path.join(out, "_tam_net.exr")) if pixel else None
            if len(ks) == len(huong):
                a, net = b, n
                continue
            for j, k in enumerate(huong):               # chép ô của những hướng vừa render
                if k in ks:
                    c = slice(None), slice(j * cw, (j + 1) * cw)
                    a[c] = b[c]
                    if pixel:
                        net = net or {t: np.zeros_like(v) for t, v in n.items()}
                        for t in n:
                            net[t][c] = n[t][c]
        for b in (b for v in cua for b in v):
            b.hide_render = False
        if pixel:
            np.savez_compressed(os.path.join(out, f"{ma}_khung", f"{d}_{i}.npz"), mau=np.rint(a[::-1] * 255).astype(np.uint8), **net)
            print(f"XONG {d} {i} {time.time() - t1:.1f} s", flush=True)
            continue
        a[..., :3] = phong_cach.fresh(a[..., :3], sharpen=False)
        anh.append(a[::-1].copy())
        print(f"XONG {d} {i} {time.time() - t1:.1f} s", flush=True)
    for f in (tam, os.path.join(out, "_tam_net.exr")):
        if os.path.exists(f):
            os.remove(f)
    return dang, anh, cw, ch, -x0, H + y0, [ob.name.split(".")[0] for ob, *_ in con.phan]


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    out = os.path.abspath(args[0])
    opt = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else True) for a in args if a.startswith("--")}
    os.makedirs(out, exist_ok=True)
    for ma in (opt["only"].split(",") if "only" in opt else QUAI):
        o = QUAI[ma]
        dong = opt["dong"].split(",") if "dong" in opt else list(o["dong"])
        huong = [int(k) for k in opt["huong"].split(",")] if "huong" in opt else list(range(HUONG))
        if "pixel" in opt:
            kh = os.path.join(out, f"{ma}_khung")
            os.makedirs(kh, exist_ok=True)
            _, _, cw, ch, px, py, phan = chup(ma, out, dong, huong, True, True)
            with open(os.path.join(kh, "_khung.json"), "w", encoding="utf-8", newline="\n") as fh:
                json.dump(dict(ten=o["ten"], ppu=PPU_THO, tho=THO, cw=cw, ch=ch, px=int(px), py=int(py), huong=huong, phan=phan,
                               dong={d: n for d, (_, n) in o["dong"].items()}, mot=list(o.get("mot", ()))), fh)
            continue
        dang, anh, cw, ch, px, py, _ = chup(ma, out, dong, huong, "nhap" in opt)
        if "dong" in opt or "huong" in opt:
            nen = np.array([0.30, 0.36, 0.22], np.float32)
            a = np.concatenate(anh, 0)
            a = np.dstack([a[..., :3] * a[..., 3:] + nen * (1 - a[..., 3:]), np.ones(a.shape[:2], np.float32)])
            S.write_png(os.path.join(out, f"_xem_{o['ten']}.png"), a)
            continue
        khung, o_ = [], []
        for (d, i, _), a in zip(dang, anh):
            for j, k in enumerate(huong):
                if d in o.get("mot", ()) and k:
                    continue
                c = a[:, j * cw:(j + 1) * cw]
                ys, xs = np.nonzero(c[..., 3] > 0.01)
                a0, a1 = max(xs.min() - LE, 0), min(xs.max() + 1 + LE, cw)
                b0, b1 = max(ys.min() - LE, 0), min(ys.max() + 1 + LE, ch)
                khung.append(c[b0:b1, a0:a1])
                o_.append(dict(dong=d, khung=i, huong=k, px=int(px - a0), py=int(b1 - py)))
        co = [(c.shape[1], c.shape[0]) for c in khung]
        # tấm nhỏ nhất, cạnh chia hết cho 4 để nén được
        rong, cho, cao = min(((w, *xep(co, w)) for w in range(1024, 4097, 256)),
                             key=lambda v: (v[2] > 4096, v[0] * v[2], abs(v[0] - v[2])))
        cao = (cao + 3) // 4 * 4
        tam = np.zeros((cao, rong, 4), np.float32)
        for c, (x, y), m in zip(khung, cho, o_):
            h, w = c.shape[:2]
            tam[y:y + h, x:x + w] = c
            m.update(x=x, y=cao - y - h, w=w, h=h)          # gốc ảnh ở dưới trái như Unity
        S.write_png(os.path.join(out, o["ten"] + ".png"), tam)
        with open(os.path.join(out, o["ten"] + ".json"), "w", encoding="utf-8", newline="\n") as fh:
            json.dump(dict(ppu=PPU, width=rong, height=cao, frames=[
                dict(clip=m["dong"], index=m["khung"], facing=m["huong"], x=m["x"], y=m["y"], w=m["w"], h=m["h"],
                     px=m["px"], py=m["py"]) for m in o_]), fh, separators=(",", ":"))
        print(f"TAM {o['ten']} {rong}x{cao}, {len(khung)} khung", flush=True)


if __name__ == "__main__":
    main()
