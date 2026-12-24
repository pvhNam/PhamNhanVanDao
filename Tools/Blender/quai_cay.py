"""Bộ xương và động tác của Thụ Yêu (model dựng trong quai_loai.thu_yeu), dùng bởi quai_dong.py.

Thân cây gập ở hai khúc (than quanh gốc, dau quanh ngực), hai tay ba khớp (vai, khuỷu, bàn), hàm dưới, tán lá chia bốn chùm
rung lệch nhau, dây leo đung đưa, chín rễ làm chân. Trong một dáng:
  chuc, lan, quay          thân: chúc tới trước, nghiêng, xoay (độ); dau, dau_lan: khúc trên thêm chừng ấy
  L=(rx, ry, khuyu, ban)   tay trái: rx âm là đưa tay ra trước rồi lên cao, ry âm là dang ra ngoài, khuỷu và bàn âm là gập tới
  re={i: (dx, dy, dz)}     đầu rễ thứ i dời đi chừng ấy mét, gốc rễ dính thân
  ham 0..1                 há miệng;  mat 0..1.x: cỡ mắt (0 là nhắm);  la: cỡ tán lá;  rang=0: giấu răng
Bộ phận thêm: "Gai" và "Dat", chùm rễ nhọn đâm lên khỏi đất ở chỗ người chơi đứng. Chỉ hiện ở động tác `re`, lúc đó cả cây ẩn.
"""
import math

import numpy as np

from quai_kit import Hard, dich, phong_to, smooth, xoay
from quai_nhen import _ong

RE = 9
GOC_RE = [i * math.tau / RE + 0.35 for i in range(RE)]      # hướng từng rễ, chép từ quai_loai.thu_yeu
DAI_RE = [0.95 if math.sin(a) < 0.2 else 1.15 for a in GOC_RE]
R0 = 0.30                                                   # rễ bắt đầu cử động từ bán kính này
SO_GAI = 7
XUONG = ["goc", "than", "dau", "ham", "rang", "rang_duoi", "matL", "matR", "tan", "chum0", "chum1", "chum2", "chum3", "day"] + \
        [f"{k}{s}" for k in ("vai", "khuyu", "ban") for s in "LR"] + [f"re{i}" for i in range(RE)] + [f"gai{i}" for i in range(SO_GAI)] + ["dat"]
X = {n: i for i, n in enumerate(XUONG)}
EO, NGUC, CO = (0, 0.03, 0.50), (0, 0.03, 1.12), (0, 0.05, 2.10)
VAI, KHUYU, BAN = (0.33, 0.03, 1.82), (0.84, -0.12, 1.55), (0.84, -0.46, 0.92)
TAY = np.array([(0.24, 0.03, 1.78), (0.58, -0.02, 1.86), (0.84, -0.12, 1.55), (0.88, -0.34, 1.14), (0.84, -0.46, 0.92), (0.85, -0.54, 0.50)])
BE_TAY = np.array([0.17, 0.135, 0.105, 0.09, 0.095, 0.09])


def _gai(g):
    """Từng gai: chỗ mọc, cao, ngả về đâu."""
    r = [((0.0, 0.03), 1.45, (0.05, -0.12))]
    for i in range(SO_GAI - 1):
        a = i * math.tau / (SO_GAI - 1) + 0.4 + g.uniform(-0.2, 0.2)
        q = g.uniform(0.40, 0.56)
        r.append(((q * math.cos(a), q * math.sin(a)), g.uniform(0.72, 1.12), (0.42 * math.cos(a) + g.uniform(-0.1, 0.1), 0.42 * math.sin(a))))
    return r


GAI = _gai(np.random.default_rng(12))


def trong_so(P, name):
    P = np.asarray(P, float)
    n = len(P)
    W = np.zeros((n, len(XUONG)))
    x, y, z = P.T
    trai = x >= 0
    M = np.column_stack([np.abs(x), y, z])

    def cho(ten, w):
        for s, m in (("L", trai), ("R", ~trai)):
            W[:, X[ten + s]] += w * m

    if name == "Mat":
        cho("mat", np.ones(n))
        return W
    if name == "Rang":                                      # mỗi chiếc răng đi trọn theo hàm trên hoặc hàm dưới
        duoi = z < 1.372
        W[:, X["rang"]], W[:, X["rang_duoi"]] = ~duoi, duoi
        return W
    if name == "Gai":
        d = np.stack([np.hypot(x - c[0] - v[0] * z / h * 0.9, y - c[1] - v[1] * z / h * 0.9) for c, h, v in GAI])
        W[np.arange(n), X["gai0"] + d.argmin(0)] = 1
        return W
    if name == "Dat":
        W[:, X["dat"]] = 1
        return W
    if name == "DayLeo":
        W[:, X["day"]] = 1
        return W
    tan = np.zeros(n)
    if name in ("Canh", "La"):
        nach = (name == "La") & (z < 2.2) & (np.minimum(np.linalg.norm(M - (0.62, 0, 1.98), axis=1), np.linalg.norm(M - (0.86, -0.1, 1.72), axis=1)) < 0.27)
        gan = nach & (np.linalg.norm(M - (0.86, -0.1, 1.72), axis=1) < np.linalg.norm(M - (0.62, 0, 1.98), axis=1)) & (M[:, 0] > 0.84)
        cho("vai", nach & ~gan)
        cho("khuyu", nach & gan)
        a = np.arctan2(y - 0.05, x)
        xa = smooth(0.15, 0.55, np.hypot(x, y - 0.05)) * ~nach
        W[:, X["tan"]] = (1 - xa) * ~nach
        k = np.stack([np.maximum(np.cos(a - i * math.pi / 2 - 0.6), 0) ** 2 for i in range(4)])
        W[:, X["chum0"]:X["chum0"] + 4] = (k / k.sum(0) * xa).T
        return W
    # vỏ cây và nấm
    dt, doan, u = _ong(M, TAY, BE_TAY)
    v = doan + u
    r = np.hypot(x, y - 0.03)
    tay = np.where(z > 0.95, smooth(0.34, 0.50, M[:, 0]), smooth(0.47, 0.58, M[:, 0]) * smooth(0.36, 0.44, z)) * (dt < 0.16)
    if name == "Nam":
        tay = tay * 0
    khuyu, ban = smooth(1.55, 2.35, v), smooth(3.6, 4.2, v)
    cho("vai", tay * (1 - khuyu))
    cho("khuyu", tay * khuyu * (1 - ban))
    cho("ban", tay * ban)
    con = 1 - tay
    re = con * smooth(0.24, 0.52, r) * smooth(0.60, 0.36, z)
    d = np.stack([np.abs(np.angle(np.exp(1j * (np.arctan2(y, x) - a)))) * np.maximum(r, 0.2) for a in GOC_RE])
    k = np.exp(-(d - d.min(0)) / 0.035)
    W[:, X["re0"]:X["re0"] + RE] = (k / k.sum(0) * re).T
    con = con - re
    than, dau = smooth(0.30, 0.78, z), smooth(0.92, 1.28, z)
    ham = smooth(1.425, 1.375, z) * smooth(1.04, 1.20, z) * smooth(-0.24, -0.31, y) * smooth(0.25, 0.17, M[:, 0]) * dau
    W[:, X["goc"]] = con * (1 - than)
    W[:, X["than"]] = con * than * (1 - dau)
    W[:, X["dau"]] = con * (dau - ham)
    W[:, X["ham"]] = con * ham
    return W


def _truot(huong, goc, dai, v):
    """Dời điểm theo v, tăng dần dọc theo hướng: bằng 0 ở chỗ goc, đủ v sau dai mét."""
    m = np.eye(4)
    m[:3, :3] += np.outer(v, np.asarray(huong, float) / dai)
    m[:3, 3] = -np.asarray(v, float) * goc / dai
    return m


def xuong_cay(p):
    """Ma trận từng xương cho dáng p."""
    g = lambda k, d=0.0: p.get(k, d)                        # noqa: E731
    px = bool(p.get("pixel"))
    mot_diem = phong_to((0, 0, 0.4), 1e-4)
    B = {}
    if "gai" in p:
        for n in XUONG:
            B[n] = mot_diem
        for i, (c, h, _) in enumerate(GAI):
            t = p["gai"][i]
            B[f"gai{i}"] = dich((*c, 0)) @ np.diag([0.35 + 0.65 * min(t, 1), 0.35 + 0.65 * min(t, 1), max(t, 1e-3), 1.0]) @ dich((-c[0], -c[1], 0))
        k = p["dat"]
        B["dat"] = np.diag([0.55 + 0.45 * min(k, 1), 0.55 + 0.45 * min(k, 1), max(k, 1e-3), 1.0])
        return np.stack([B[n] for n in XUONG])
    for i in range(SO_GAI):
        B[f"gai{i}"] = mot_diem
    B["dat"] = mot_diem
    goc = dich((g("dx"), g("dy"), 0))
    B["goc"] = goc
    for i, a in enumerate(GOC_RE):
        d = (math.cos(a), math.sin(a), 0)
        v = np.array(p.get("re", {}).get(i, (0, 0, 0)), float)
        B[f"re{i}"] = goc @ _truot(d, R0, DAI_RE[i] - R0, v)
    B["than"] = goc @ dich((0, 0, g("dz"))) @ xoay(EO, g("chuc"), g("lan"), g("quay"))
    D = B["dau"] = B["than"] @ xoay(NGUC, g("dau"), g("dau_lan"), g("dau_quay"))
    h = g("ham")
    B["ham"] = D @ dich((0, 0.01 * h, -0.10 * h)) @ xoay((0, -0.2, 1.35), -10 * h)
    ra = g("rang", 1)
    B["rang"] = D @ (np.eye(4) if ra else phong_to((0, -0.2, 1.42), 1e-4))
    B["rang_duoi"] = B["ham"] @ (np.eye(4) if ra else phong_to((0, -0.2, 1.34), 1e-4))
    for s, m in (("L", 1), ("R", -1)):
        B["mat" + s] = D @ phong_to((0.125 * m, -0.315 - (0.02 if px else 0), 1.69), max(g("mat", 1) * (1.45 if px else 1), 1e-4))
        rx, ry, kh, bn = p.get(s, (0, 0, 0, 0))
        f = np.array([m, 1, 1])
        V = D @ xoay(VAI * f, rx, m * ry, m * g("tay_xoay"))
        K = V @ xoay(KHUYU * f, kh)
        B["vai" + s], B["khuyu" + s] = V, K
        B["ban" + s] = K @ xoay(BAN * f, bn) @ phong_to(BAN * f, 1.25 if px else 1)
    # bản pixel: nâng tán lên, lùi ra sau một chút để còn thấy mặt dưới góc nhìn chúc 30°
    T = B["tan"] = D @ dich((0, 0.10, 0.10) if px else (0, 0, 0)) @ xoay(CO, g("tan"), g("tan_lan"), g("tan_quay")) @ phong_to((0, 0.05, 2.2), g("la", 1))
    for i in range(4):
        q = g("rung") * math.sin(g("nhip") + i * 1.9)
        a = i * math.pi / 2 + 0.6
        B[f"chum{i}"] = T @ xoay((0, 0.05, 2.2), -q * math.sin(a), q * math.cos(a)) @ dich((0, 0, -g("ru")))
    B["day"] = T @ _truot((0, 0, -1), -2.55, 1.0, (g("day_x"), g("day_y"), 0))
    return np.stack([B[n] for n in XUONG])


# ------------------------------------------------------------------ động tác

def dung(i, n):
    a = math.tau * i / n
    s, c = math.sin(a), math.cos(a)
    return dict(dz=0.012 * s, lan=1.4 * c, dau=2 * s, dau_lan=1.2 * c, tan=1.5 * c, tan_lan=2.2 * s, rung=2.2, nhip=a, day_x=0.06 * s, ham=0.16 + 0.12 * s,
                L=(-6 + 5 * s, -6 + 3 * c, -10 + 5 * c, -6), R=(-6 - 5 * s, -6 - 3 * c, -10 - 5 * c, -6))


def _rao(t, duty, dai, cao):
    t %= 1.0
    if t < duty:
        return dai * (t / duty - 0.5), 0.0
    q = (t - duty) / (1 - duty)
    return dai * (0.5 - q * q * (3 - 2 * q)), cao * math.sin(math.pi * q)


def di(i, n):
    """Bò bằng rễ: chín rễ nhấc so le, thân lắc lư, hai tay đánh ngược nhịp."""
    a = math.tau * i / n
    s, c = math.sin(a), math.cos(a)
    re = {}
    for k in range(RE):
        dy, dz = _rao(i / n - (k * 4 % RE) / RE, 0.62, 0.40, 0.16)
        re[k] = (0, dy, dz)
    return dict(re=re, dz=0.02 * math.sin(2 * a), chuc=5, lan=4.5 * s, quay=4 * c, dau=-2, dau_lan=-2.5 * s, tan=2 * math.sin(2 * a), tan_lan=-3.5 * c,
                rung=3, nhip=a, day_x=-0.09 * c, day_y=0.06, ham=0.2, L=(-14 + 20 * s, -8, -16, -8), R=(-14 - 20 * s, -8, -16, -8))


def _hai(rx, ry, kh, bn, lech=0):
    return dict(L=(rx + lech, ry, kh, bn), R=(rx - lech, ry, kh, bn))


_BAM = {k: (0.05 * math.cos(a), 0.05 * math.sin(a), 0) for k, a in enumerate(GOC_RE)}
CAN = [
    # giơ hai tay lên quá đầu, ngả ra sau
    dict(chuc=-6, dau=-2, tan=-3, ham=0.3, rung=3, nhip=0.5, day_y=-0.05, **_hai(-62, -14, -30, -10, 6)),
    dict(chuc=-13, dau=-6, tan=-7, ham=0.7, rung=4, nhip=2, day_y=-0.10, **_hai(-122, -10, -26, -14, 5)),
    dict(chuc=-17, dau=-9, tan=-9, ham=1, mat=1.15, rung=5, nhip=3.5, day_y=-0.14, **_hai(-152, -6, -20, -18, 3)),
    # giáng xuống: thân gập tới còn tán ngả ngược lại, không thì tán che mất mặt và hai tay
    dict(dy=-0.06, chuc=6, dau=0, tan=-14, ham=1, mat=1.15, rung=7, nhip=1, day_y=0.22, **_hai(-118, -3, -6, 6)),
    dict(dy=-0.12, chuc=18, dau=3, tan=-24, ham=1, mat=1.15, rung=8, nhip=2, day_y=0.24, **_hai(-88, 0, 2, 10)),
    # chạm đất
    dict(dy=-0.16, dz=-0.07, chuc=27, dau=4, tan=-30, ham=0.7, mat=1.1, rung=10, nhip=4, ru=0.05, day_y=-0.22, re=_BAM, **_hai(-73, 3, 6, 14)),
    dict(dy=-0.15, dz=-0.05, chuc=25, dau=5, tan=-26, ham=0.5, rung=6, nhip=5.5, day_y=0.10, re=_BAM, **_hai(-69, 3, 6, 10)),
    dict(dy=-0.07, dz=-0.02, chuc=12, dau=1, tan=-10, ham=0.3, rung=3, nhip=0.6, day_y=0.05, **_hai(-42, -4, -14, -6)),
]
# gọi rễ: vươn hai tay rồi cắm xuống đất ngay trước gốc
PHUN = [
    dict(chuc=-5, dau=-3, tan=-2, ham=0.3, rung=3, nhip=1, **_hai(-34, -42, -34, -10)),
    dict(chuc=-10, dau=-6, tan=-5, ham=0.8, mat=1.1, rung=5, nhip=2.4, **_hai(-74, -46, -40, -14)),
    dict(chuc=-13, dau=-9, tan=-7, ham=1, mat=1.25, rung=7, nhip=4, **_hai(-104, -40, -40, -18)),
    dict(dy=-0.10, dz=-0.10, chuc=26, dau=5, tan=-20, ham=0.8, mat=1.3, rung=8, nhip=5, day_y=-0.16, re=_BAM, **_hai(-52, -4, 6, 8)),
    dict(dy=-0.10, dz=-0.12, chuc=28, dau=4, tan=-25, ham=1, mat=1.45, rung=5, nhip=0.6, day_y=0.04, re=_BAM, **_hai(-53, -2, 6, 10)),
]
TRUNG = [
    dict(dy=0.05, chuc=-13, lan=7, dau=-8, dau_lan=6, tan=10, tan_lan=8, ham=0.8, mat=0.7, rung=10, nhip=1, day_y=-0.20, day_x=-0.1, L=(-34, -34, -20, -10), R=(-8, -30, -30, -10)),
    dict(dy=0.02, chuc=-5, lan=3, dau=-3, dau_lan=2, tan=-4, tan_lan=-4, ham=0.4, rung=6, nhip=3, day_y=0.10, L=(-18, -18, -16, -8), R=(-8, -16, -20, -8)),
]
GIA = dict(mat=0, rang=0, ham=0, L=(-10, -128, -10, 0), R=(8, -122, -8, 0))       # tay giơ lẫn vào tán lá, mắt nhắm
CAY = [
    dict(GIA),
    dict(GIA, tan_lan=1.6, rung=3, nhip=1, day_x=0.05),
    dict(GIA, mat=0.55, tan_lan=-1.2, rung=2, nhip=3, day_x=-0.04),                # hé mắt nhìn
]
THUC = [
    dict(GIA, lan=3, dau_lan=2, tan_lan=7, rung=8, nhip=0.5, day_x=0.14),
    dict(mat=0.8, rang=1, ham=0.1, lan=-4, dau_lan=-3, tan_lan=-8, rung=9, nhip=2.5, day_x=-0.18, L=(-18, -104, -16, -6), R=(-2, -98, -16, -6)),
    dict(mat=1.1, ham=0.3, chuc=8, dau=6, tan=-6, tan_lan=4, rung=7, nhip=4, day_y=0.12, L=(-34, -60, -40, -16), R=(-30, -58, -44, -16)),
    dict(mat=1.2, ham=0.6, chuc=-12, dau=-8, tan=-6, rung=6, nhip=5, day_y=-0.10, **_hai(-46, -62, -46, -18)),
    dict(mat=1.35, ham=1, dy=-0.04, chuc=14, dau=-12, tan=-8, rung=10, nhip=1.2, day_y=0.20, **_hai(16, -50, -34, -14)),
]


def _do(sau):
    """Chết: khựng, mắt tắt dần, bật rễ rồi đổ cả cây. sau=True: đổ ngửa, dùng cho các hướng mặt quay về camera; False: đổ sấp,
    cho các hướng quay lưng. Cả hai đều đổ ra xa camera nên không bị tán lá che."""
    k = -1 if sau else 1
    def bat(cao):                                           # rễ phía bên kia chỗ đổ bật khỏi đất
        return {i: (0, 0.10 * k * cao, cao * max(0.0, k * math.sin(a))) for i, a in enumerate(GOC_RE)}
    nam = dict(L=(20, -86, -6, 0), R=(26, -80, -8, 0)) if sau else dict(L=(-6, -100, 6, 0), R=(4, -92, 4, 0))   # tay buông trên đất
    return [
        dict(dy=0.05, chuc=-15, dau=-8, tan=-4, ham=1, mat=1.35, rung=11, nhip=1, day_y=-0.20, **_hai(-70, -52, -30, -16, 12)),
        dict(chuc=4 * k, lan=7, dau=2 * k, dau_lan=5, tan=4, tan_lan=8, ham=0.9, mat=0.9, la=0.96, rung=9, nhip=3, day_x=0.18,
             L=(-46, -40, -30, -10), R=(-24, -34, -40, -10)),
        dict(chuc=24 * k, lan=5, dau=4 * k, tan=-8 * k, ham=0.8, mat=0.6, la=0.92, rung=8, nhip=4, re=bat(0.16), day_y=-0.2 * k,
             L=(-40 - 20 * k, -40, -20, 0), R=(-30 - 20 * k, -36, -24, 0)),
        dict(chuc=56 * k, lan=3, dau=5 * k, tan=-12 * k, ham=0.7, mat=0.35, la=0.86, rung=9, nhip=5, re=bat(0.42), day_y=-0.3 * k,
             L=(-40 - 34 * k, -58, -10, 0), R=(-34 - 34 * k, -52, -14, 0)),
        dict(dz=-0.26, chuc=84 * k, lan=2, dau=4 * k, tan=8 * k, ham=0.6, mat=0, la=0.78, rung=11, nhip=0.5, re=bat(0.60), **nam),
        dict(dz=-0.26, chuc=81 * k, lan=2, dau=3 * k, tan=2 * k, ham=0.5, mat=0, la=0.72, rung=4, nhip=2, ru=0.06, re=bat(0.55), **nam),
    ]


# rễ nhọn: đất nứt, đâm lên quá đà, đứng, rút xuống
_so = (1.0, 0.9, 1.0, 0.8, 0.95, 0.85, 1.0)
GAI_LEN = [
    dict(gai=[0.10 * k for k in _so], dat=0.55),
    dict(gai=[0.72, 0.42, 0.60, 0.36, 0.66, 0.44, 0.52], dat=1.05),
    dict(gai=[1.14 * k for k in _so], dat=1.1),
    dict(gai=[1.0 * k for k in _so], dat=1.0),
    dict(gai=[0.58, 0.44, 0.50, 0.30, 0.52, 0.40, 0.46], dat=0.85),
    dict(gai=[0.16 * k for k in _so], dat=0.6),
]
MOT = ("cay", "thuc", "re")                                 # động tác chỉ có hướng 0: lúc giả làm cây luôn quay mặt về camera
DONG = dict(cay=(CAY, len(CAY)), thuc=(THUC, len(THUC)), dung=(dung, 4), di=(di, 6), can=(CAN, len(CAN)), phun=(PHUN, len(PHUN)),
            trung=(TRUNG, len(TRUNG)), chet=([dict(a, quay_lung=b) for a, b in zip(_do(True), _do(False))], 6), re=(GAI_LEN, len(GAI_LEN)))


def them_gai():
    """Dựng chùm rễ nhọn và vành đất bị đội lên."""
    g = np.random.default_rng(4)
    h = Hard()
    for c, cao, v in GAI:
        c, v = np.array([*c, 0.0]), np.array([*v, 0.0])
        cong = np.array([-v[1], v[0], 0]) * g.uniform(-0.6, 0.6)
        q = [c - v * 0.05, c + v * 0.30 + cong * 0.5 + [0, 0, cao * 0.34], c + v * 0.72 + cong * 0.4 + [0, 0, cao * 0.70], c + v * 0.80 + [0, 0, cao]]
        r = 0.105 + 0.03 * (cao > 1.2)
        h.tube(q, [r * 1.25, r, r * 0.62, 0.004], "#46352a", "#7d6544", seg=14, n=22, ridge=0.16, ridges=5, twist=2.2)
        for t in (0.38, 0.6):                               # gai con
            o = q[1] * (1 - t) + q[2] * t
            e = np.array([math.cos(g.random() * 6.28), math.sin(g.random() * 6.28), 0.5])
            h.tube([o, o + e * 0.10, o + e * 0.10 + [0, 0, 0.10]], [0.035, 0.022, 0.002], "#4a3626", "#8a7048", seg=8, n=8)
    h.mesh("bark", "Gai", rough=0.8)
    d = Hard()
    for i in range(22):
        a = i * math.tau / 22 + g.uniform(-0.1, 0.1)
        q = g.uniform(0.46, 0.74)
        k = g.uniform(0.07, 0.13)
        d.rock((q * math.cos(a), q * math.sin(a), 0.02), (k, k, k * 0.8), ("#3b2a1b", "#4a3522", "#2e2016")[i % 3], seed=i, cut=6, rough=0.2, res=0.5)
    d.mesh("bark", "Dat", rough=0.95)


def mau(parts, pixel):
    """Lá ngả đỏ hơn bản vẽ cho giống cây tím lớn cạnh bãi, vỏ sáng hơn một chút cho khỏi thành mảng đen."""
    them_gai()
    for p in parts:
        ob = p["ob"]
        ten = ob.name.split(".")[0]
        he = dict(Than=1.25, Canh=1.3).get(ten, 1.0)
        if ten == "La":
            he = np.array([1.12, 0.98, 0.80])
        elif he == 1.0:
            continue
        at = ob.data.attributes["Col"].data
        c = np.empty(len(at) * 4, np.float32)
        at.foreach_get("color", c)
        c = c.reshape(-1, 4)
        c[:, :3] = np.clip(c[:, :3] * he, 0, 1)
        at.foreach_set("color", c.ravel())
