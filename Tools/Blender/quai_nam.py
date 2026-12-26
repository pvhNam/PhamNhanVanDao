"""Bộ xương và động tác của Nấm Yêu (model dựng trong quai_loai.nam_yeu), dùng bởi quai_dong.py.

Thân hai khúc (hong: bọc gốc; than: cuống có mặt), mũ nấm phình ra hay xẹp xuống được, hai tay rễ hai khúc và hai chân ngắn.
Trong một dáng:
  L, R = (dy, dz, ban)            bàn chân lệch so với chỗ đứng gốc (dy về phía sau lưng), ban: mũi chân chúc xuống (độ)
  tL, tR = (nang, truoc, khuyu)   tay giơ sang bên, đưa ra trước, gập khuỷu (độ)
  phinh, det                      mũ to ra theo bề ngang, theo bề cao (1 là như bản vẽ); mu, mul: mũ gật, mũ nghiêng (độ)
  rut                             1 là chân tay thu hết vào cuống (lúc giả làm nấm), 0 là duỗi ra
"""
import math

import numpy as np

from quai_kit import ap, col, dich, gan_nhat, gian, mix, phong_to, rot, smooth, xoay
from quai_ran import sua_mau

XUONG = ["hong", "than", "mu", "matL", "matR", "bao"] + [k + s for k in ("dui", "ban", "tay", "cang") for s in "LR"]
X = {n: i for i, n in enumerate(XUONG)}
THAT, TAM_MU, NGA_MU = np.array([0, 0, 0.24]), np.array([0, 0.02, 0.655]), -17
HANG, CO_CHAN = np.array([0.082, -0.03, 0.135]), np.array([0.095, -0.055, 0.05])
VAI, KHUYU, CO_TAY = np.array([0.085, 0.0, 0.365]), np.array([0.225, -0.05, 0.29]), np.array([0.245, -0.13, 0.2])
MAT = np.array([0.0415, -0.086, 0.4345])
# đường tim từng bộ phận của khối cuống (bên trái), để chia điểm: cuống, đùi, bàn chân, cánh tay, bàn tay
BO = [([(0, 0, 0.09), (0, 0, 0.17), (0, 0.015, 0.3), (0, 0.005, 0.46), (0, 0.01, 0.7)], [0.09, 0.14, 0.105, 0.1, 0.075]),
      ([(0.085, -0.03, 0.12), (0.095, -0.045, 0.07)], [0.058, 0.048]),
      ([(0.095, -0.06, 0.03), (0.095, -0.075, 0.004)], [0.05, 0.085]),
      ([(0.12, -0.005, 0.368), (0.16, -0.01, 0.37), (0.225, -0.05, 0.29)], [0.028, 0.025, 0.018]),
      ([(0.225, -0.05, 0.29), (0.245, -0.13, 0.2), (0.247, -0.19, 0.12), (0.247, -0.20, 0.05)], [0.018, 0.02, 0.055, 0.06])]


def trong_so(P, name):
    P = np.asarray(P, float)
    W = np.zeros((len(P), len(XUONG)))
    trai = P[:, 0] >= 0
    if name in ("Mu", "Vay", "Phien"):
        W[:, X["mu"]] = 1
    elif name == "Mat":
        W[trai, X["matL"]] = 1
        W[~trai, X["matR"]] = 1
    elif name in ("BocGoc", "NamCon"):
        W[:, X["hong"]] = 1
    elif name == "BaoTu":
        W[:, X["bao"]] = 1
    elif name in ("Rang", "VongCuong"):
        W[:, X["than"]] = 1
    else:
        G = gan_nhat(P * [1, 1, 1] * np.where(trai, 1, -1)[:, None] ** np.array([1, 0, 0]), BO)
        t = smooth(0.19, 0.31, P[:, 2])
        W[:, X["hong"]], W[:, X["than"]] = G[:, 0] * (1 - t), G[:, 0] * t
        for s, m in (("L", trai), ("R", ~trai)):
            for j, k in enumerate(("dui", "ban", "tay", "cang")):
                W[m, X[k + s]] = G[m, j + 1]
    return W


def xuong_nam(p):
    """Ma trận từng xương cho dáng p."""
    g = lambda k, m=0.0: p.get(k, m)                        # noqa: E731
    px, rut = bool(p.get("pixel")), g("rut")
    goc = dich((g("dx"), g("dy"), g("dz"))) @ xoay((0, 0, g("tam", 0.1)), g("chuc"), g("lan"), g("quay"))
    B = {"hong": goc @ xoay((0, 0, 0.12), -0.4 * g("gap"))}
    B["than"] = goc @ xoay(THAT, g("gap"), g("nghieng"), g("ngang"))
    if px:                                                  # cuống to ra cho mặt đủ chỗ thấy mắt, miệng
        B["than"] = B["than"] @ dich((0, 0, 0)) @ np.diag([1.22, 1.16, 1.0, 1.0])
    R = np.eye(4)
    R[:3, :3] = rot(NGA_MU)
    phinh, det = g("phinh", 1.0), g("det", 1.0)
    co = goc @ xoay(THAT, g("gap"), g("nghieng"), g("ngang"))
    B["mu"] = co @ dich((0, 0, g("mu_len"))) @ xoay(TAM_MU, g("mu"), g("mul")) @ dich(TAM_MU) @ R @ np.diag([phinh, phinh, det, 1.0]) @ np.linalg.inv(R) @ dich(-TAM_MU)
    B["bao"] = co @ phong_to(TAM_MU, 0.001)
    tha = bool(p.get("tha"))                                # chân thả theo thân, không bám đất
    for s, m in (("L", 1), ("R", -1)):
        f = np.array([m, 1, 1])
        B["mat" + s] = B["than"] @ phong_to(MAT * f, 1.9 if px else 1)
        dy, dz, ban = p.get(s, (0, 0, 0))
        b = CO_CHAN * f
        M = np.eye(4)
        M[:3, :3] = rot(ban)
        chan = dich(b + [0, dy, dz]) @ M @ dich(-b)         # bàn chân trong hệ mặt đất
        if tha:
            chan = goc @ chan
        else:                                               # đứng trên đất nhưng xoay, xê dịch theo thân
            chan = dich((g("dx"), g("dy"), 0)) @ xoay((0, 0, 0), 0, 0, g("quay")) @ chan
        if rut:
            trong = goc @ phong_to((0.03 * m, 0, 0.17), 0.05)
            chan = chan * (1 - rut) + trong * rut
        to = phong_to((b[0], b[1], 0), 1.15) if px else np.eye(4)
        B["dui" + s] = gian(HANG * f, b, ap(B["hong"], HANG * f), ap(chan, b), 1.12 * (1 - 0.9 * rut))
        B["ban" + s] = chan @ to
        nang, truoc, khuyu = p.get("t" + s, (0, 0, 0))
        v, e = VAI * f, KHUYU * f
        T = co @ dich((0.02 * m if px else 0, 0, 0)) @ xoay(v, -truoc) @ xoay(v, 0, -m * nang)
        if rut:
            T = T @ phong_to(v - [0.06 * m, 0, 0.02], 1 - 0.95 * rut)
        B["tay" + s] = T @ (gian(v, e, v, e, 1.5) if px else np.eye(4))
        C = T @ xoay(e, -khuyu, 0, 0)
        B["cang" + s] = C @ (phong_to(e, 1.18) if px else np.eye(4))
    return np.stack([B[n] for n in XUONG])


# ------------------------------------------------------------------ động tác

def cay(i, n):
    """Giả làm nấm: chân tay thu hết, quay lưng lại nên không thấy mặt; khung cuối mũ khẽ nhấc lên."""
    return dict(quay=180, dz=-0.150, rut=1, mu=9 + (0, 1.5, -3)[i], mul=(0, 1.8, -2.5)[i], mu_len=(0, 0, 0.022)[i], gap=0)


THUC = [
    dict(quay=180, dz=-0.150, rut=1, mu=9, mul=7, lan=3),
    dict(quay=175, dz=-0.165, rut=1, mu=9, mul=-8, lan=-3, det=0.86, phinh=1.05),
    dict(quay=130, dz=-0.05, rut=0.55, mu=2, det=1.12, phinh=0.95, L=(0, 0.05, 20), R=(0, 0.05, 20), tL=(20, 0, 0), tR=(20, 0, 0)),
    dict(quay=60, dz=0.055, rut=0.1, mu=-4, det=1.10, phinh=0.97, L=(0.0, 0.09, 30), R=(0.0, 0.09, 30), tL=(55, 0, -30), tR=(55, 0, -30)),
    dict(quay=14, dz=-0.035, mu=6, det=0.90, phinh=1.06, gap=6, tL=(10, 10, 10), tR=(10, 10, 10)),
    dict(quay=0, dz=0.005, mu=-7, mu_len=0.012, gap=-7, tL=(62, 25, 30), tR=(62, 25, 30)),
]


def dung(i, n):
    """Đứng lắc lư, mũ nhún theo nhịp thở, hai tay buông đu đưa."""
    a = math.tau * i / n
    return dict(dz=0.004 * math.sin(2 * a), gap=2 * math.sin(2 * a), nghieng=3 * math.sin(a), mul=-4 * math.sin(a - 0.7), mu=-8 + 2 * math.sin(2 * a - 0.8), mu_len=0.018,
                det=1 + 0.025 * math.sin(2 * a), phinh=1 - 0.012 * math.sin(2 * a), tL=(6 * math.sin(a), 8 * math.sin(a), 6), tR=(-6 * math.sin(a), -8 * math.sin(a), 6))


def di(i, n):
    """Lạch bạch: ngả sang chân này thì nhấc chân kia."""
    a = math.tau * i / n
    s, c = math.sin(a), math.cos(a)
    nhac = lambda v: 0.045 * max(0.0, v) ** 0.7             # noqa: E731
    return dict(dx=-0.018 * s, dz=0.004 - 0.008 * math.cos(2 * a), lan=8 * s, quay=-9 * c, mul=-7 * math.sin(a - 0.6), gap=1, mu=-8, mu_len=0.018,
                L=(-0.07 * c, nhac(s), 10 * max(0, s)), R=(0.07 * c, nhac(-s), 10 * max(0, -s)),
                tL=(18 - 8 * s, 26 * c, 14), tR=(18 + 8 * s, -26 * c, 14))


def chay(i, n):
    """Chạy lon ton: bước dài hơn, cả người nảy lên giữa hai bước, tay vung."""
    a = math.tau * i / n
    s, c = math.sin(a), math.cos(a)
    nay = abs(math.sin(a)) ** 0.8
    return dict(dx=-0.02 * s, dz=-0.012 + 0.045 * nay, lan=7 * s, quay=-13 * c, gap=9, mul=-8 * math.sin(a - 0.6), mu=-13 + 5 * math.cos(2 * a), mu_len=0.018, det=1 + 0.05 * math.cos(2 * a + 0.6),
                L=(-0.115 * c, 0.075 * max(0.0, s) ** 0.7, 30 * max(0, s) + 8 * max(0, -c)), R=(0.115 * c, 0.075 * max(0.0, -s) ** 0.7, 30 * max(0, -s) + 8 * max(0, c)),
                tL=(34, 50 * c, 24), tR=(34, -50 * c, 24))


CAN = [
    # hít vào, mũ phồng dần
    dict(dz=-0.012, gap=8, mu=5, phinh=1.05, det=1.08, tL=(14, 20, 20), tR=(14, 20, 20)),
    dict(dz=-0.030, gap=11, mu=6, phinh=1.14, det=1.20, tL=(26, 30, 34), tR=(26, 30, 34)),
    dict(dz=-0.042, gap=12, mu=5, mul=3, phinh=1.23, det=1.33, tL=(34, 36, 44), tR=(34, 36, 44)),
    # căng hết cỡ, run bần bật
    dict(dz=-0.045, gap=12, lan=3, mu=4, mul=-5, phinh=1.29, det=1.42, tL=(40, 40, 50), tR=(40, 40, 50)),
    dict(dz=-0.045, gap=12, lan=-3, mu=4, mul=5, phinh=1.32, det=1.46, tL=(42, 40, 50), tR=(42, 40, 50)),
    # nổ: mũ xẹp phẳng, tay bung ra
    dict(dz=0.035, gap=-12, mu=-8, phinh=1.24, det=0.52, mu_len=0.02, tL=(70, -10, -10), tR=(70, -10, -10), L=(0, 0.02, 14), R=(0, 0.02, 14)),
    dict(dz=-0.030, gap=6, mu=8, phinh=1.12, det=0.66, tL=(48, 0, 0), tR=(48, 0, 0)),
    # thở dốc, mũ rủ rồi căng lại
    dict(dz=-0.030, gap=15, mu=12, phinh=1.0, det=0.76, tL=(-4, 24, 0), tR=(-4, 24, 0)),
    dict(dz=-0.024, gap=13, mu=10, mul=3, phinh=0.96, det=0.84, tL=(-6, 22, 0), tR=(-6, 22, 0)),
    dict(dz=-0.010, gap=6, mu=4, phinh=0.98, det=0.94, tL=(0, 10, 4), tR=(0, 10, 4)),
]
TRUNG = [
    dict(dy=0.05, dz=0.012, chuc=-13, gap=-9, lan=7, mu=-13, mul=10, det=0.9, phinh=1.05, tL=(50, 30, -20), tR=(34, 40, -10), L=(-0.03, 0.03, -16)),
    dict(dy=0.08, dz=-0.018, chuc=-3, gap=8, lan=4, mu=12, mul=-8, det=0.92, tL=(20, 10, 10), tR=(14, 20, 10)),
    dict(dy=0.04, dz=-0.008, gap=5, mu=5, mul=3, tL=(8, 6, 6), tR=(6, 8, 6)),
]
# chết: ngã ngửa ra, mũ úp sang bên, tay chân rũ
CHET = [
    dict(dy=0.05, dz=0.02, chuc=-16, gap=-8, lan=10, mu=-12, mul=12, det=0.86, phinh=1.06, tL=(60, 30, -20), tR=(48, 30, -10), L=(-0.03, 0.04, -14)),
    dict(dx=0.03, dy=0.04, dz=0.03, chuc=-14, lan=38, gap=-4, mu=-6, mul=10, det=0.8, tha=1, tL=(44, 40, 10), tR=(60, 10, -10), L=(-0.02, 0.02, 10), R=(0.02, 0.02, 20)),
    dict(dx=0.09, dy=0.02, dz=0.005, chuc=-10, lan=70, mu=4, mul=14, det=0.74, tha=1, tL=(20, 40, 20), tR=(40, 20, 0), L=(-0.02, 0.0, 20), R=(0.02, 0.01, 30)),
    dict(dx=0.12, dy=0.02, dz=0.018, chuc=-8, lan=84, mu=8, mul=10, det=0.60, phinh=1.05, tha=1, tL=(0, 30, 20), tR=(10, 30, 10), L=(-0.01, 0.0, 24), R=(0.03, 0.0, 34)),
    dict(dx=0.12, dy=0.02, dz=0.022, chuc=-8, lan=80, mu=8, mul=6, det=0.66, phinh=1.02, tha=1, tL=(4, 30, 20), tR=(16, 30, 10), L=(-0.01, 0.0, 24), R=(0.03, 0.0, 34)),
    dict(dx=0.12, dy=0.02, dz=0.016, chuc=-8, lan=85, mu=10, mul=10, det=0.56, phinh=1.04, tha=1, tL=(-4, 34, 16), tR=(6, 34, 10), L=(-0.01, 0.0, 26), R=(0.03, 0.0, 36)),
]
DONG = dict(cay=(cay, 3), thuc=(THUC, len(THUC)), dung=(dung, 8), di=(di, 8), chay=(chay, 8), can=(CAN, len(CAN)), trung=(TRUNG, len(TRUNG)), chet=(CHET, len(CHET)))
MOT = ("cay", "thuc")                               # chỉ có hướng 0


def mau(parts, pixel):
    """Mũ đỏ tươi, vảy trắng sáng rõ trên mũ, cuống sáng lên cho mắt và miệng nổi bật."""
    if not pixel:
        return
    for p in parts:
        ob, ten = p["ob"], p["ob"].name.split(".")[0]
        if ten == "Mu":
            sua_mau(ob, lambda c: np.clip(c * np.array([1.55, 0.9, 0.9], np.float32), 0, 1), 0.06)
        elif ten == "Vay":
            sua_mau(ob, lambda c: mix(c, col("#fff3d8"), np.full(len(c), 0.6)), 0.18)
        elif ten in ("Cuong", "BocGoc", "VongCuong"):
            sua_mau(ob, lambda c: np.clip(c * 1.35, 0, 1), 0.10)
