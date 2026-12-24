"""Bộ xương và động tác của Độc Chu (model dựng trong quai_loai.doc_chu), dùng bởi quai_dong.py.

Mười hai bộ phận: đầu ngực, bụng, hai kìm, hai nanh, hai xúc tu, và tám chân. Mỗi chân cử động ở ba khớp (đùi, cẳng, bàn), luôn
nằm trong một mặt phẳng đứng qua gốc chân. Chân thứ i của bên trái là L0..L3 (trước ra sau), bên phải R0..R3. Trong một dáng:
  L0=(dx, dy, dz)         bàn chân bám đất, lệch chừng ấy so với chỗ đứng gốc (dx ra ngoài, dy về phía đuôi)
  L0=(az, dui, cang, ban) thả theo thân: xoay cả chân quanh trục đứng, rồi gập từng khớp (độ); âm là co vào bụng
"""
import math

import numpy as np

from quai_kit import add_object, ap, col, dich, mix, phong_to, rot, smooth, unit, xoay

# góc, tầm với, cao gối: chép từ quai_loai.doc_chu
CHAN = [(-0.19, 62, 0.80, 0.68), (-0.12, 22, 0.70, 0.64), (-0.05, -16, 0.70, 0.63), (0.02, -54, 0.84, 0.69)]
XUONG = ["than", "bung", "kimL", "kimR", "nanhL", "nanhR", "xucL", "xucR"] + \
        [f"{s}{i}{k}" for s in "LR" for i in range(4) for k in "dcb"]
X = {n: i for i, n in enumerate(XUONG)}
CUONG, KIM, NANH, XUC = (0, 0.06, 0.415), (0, -0.28, 0.43), (0, -0.352, 0.325), (0.07, -0.26, 0.40)


def _chan(i):
    """Bảy điểm của một chân trái ở tư thế gốc, bán kính từng điểm, hướng chân trên mặt bằng."""
    y, a, R, kn = CHAN[i]
    d = np.array([math.cos(math.radians(a)), -math.sin(math.radians(a)), 0])
    o = np.array([0.075, y, 0.385])
    q = [o, o + d * 0.09 + [0, 0, 0.005], o + d * R * 0.42 + [0, 0, kn - 0.385], o + d * R * 0.55 + [0, 0, kn - 0.40],
         o + d * R * 0.82 + [0, 0, -0.05], o + d * R * 1.02 + [0, 0, -0.35], o + d * R * 1.08 + [0, 0, -0.38]]
    return np.array(q), np.array([0.03, 0.03, 0.0295, 0.026, 0.021, 0.012, 0.009]), d


GOC = [_chan(i) for i in range(4)]


def _ong(P, q, r):
    """Khoảng cách tới mặt ống gấp khúc, đoạn gần nhất và tham số trên đoạn đó."""
    tot, doan, u = np.full(len(P), 1e9), np.zeros(len(P), int), np.zeros(len(P))
    for j in range(len(q) - 1):
        ab = q[j + 1] - q[j]
        t = np.clip(((P - q[j]) @ ab) / (ab @ ab), 0, 1)
        d = np.linalg.norm(P - q[j] - t[:, None] * ab, axis=1) - r[j] * (1 - t) - r[j + 1] * t
        w = d < tot
        tot, doan, u = np.where(w, d, tot), np.where(w, j, doan), np.where(w, t, u)
    return tot, doan, u


def _cau(P, c, r):
    p = (P - c) / r
    k0, k1 = np.linalg.norm(p, axis=1), np.linalg.norm(p / r, axis=1)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def trong_so(P, name):
    P = np.asarray(P, float)
    W = np.zeros((len(P), len(XUONG)))
    trai = P[:, 0] >= 0
    M = np.column_stack([np.abs(P[:, 0]), P[:, 1:]])

    def cho(ten, w):
        for s, m in (("L", trai), ("R", ~trai)):
            W[:, X[ten.replace("?", s)]] += w * m

    if name == "Mat":
        W[:, X["than"]] = 1
        return W
    if name == "Nanh":                                      # nanh và vuốt chân dựng chung một lưới
        nanh = (M[:, 1] < -0.33) & (M[:, 0] < 0.06) & (M[:, 2] > 0.15)
        cho("nanh?", nanh * 1.0)
        gan = np.argmin([np.linalg.norm(M - q[-1], axis=1) for q, *_ in GOC], 0)
        for i in range(4):
            cho(f"?{i}b", ~nanh & (gan == i))
        return W
    D = [np.minimum(_cau(M, np.array([0, -0.1, 0.4]), np.array([0.125, 0.15, 0.075])), _cau(M, np.array([0, -0.23, 0.415]), np.array([0.085, 0.085, 0.07]))),
         np.minimum(_cau(M, np.array([0, 0.27, 0.47]), np.array([0.195, 0.24, 0.185])), _cau(M, np.array([0, 0.43, 0.45]), np.array([0.11, 0.17, 0.10]))),
         _ong(M, np.array([(0.034, -0.29, 0.40), (0.038, -0.33, 0.385), (0.036, -0.35, 0.32)]), np.array([0.034, 0.038, 0.028]))[0],
         _ong(M, np.array([(0.07, -0.26, 0.4), (0.105, -0.36, 0.43), (0.1, -0.43, 0.36), (0.085, -0.45, 0.28)]), np.array([0.02, 0.021, 0.018, 0.012]))[0]]
    chan = [_ong(M, q, r) for q, r, _ in GOC]
    D += [c[0] for c in chan]
    D = np.array(D)
    w = np.exp(-(D - D.min(0)) / 0.005)
    w /= w.sum(0)
    cho("than", w[0])
    b = w[1] * smooth(0.035, 0.085, M[:, 1])                # cuống nối hai khối thân
    cho("bung", b)
    cho("than", w[1] - b)
    cho("kim?", w[2])
    x = w[3] * smooth(-0.255, -0.30, M[:, 1])
    cho("xuc?", x)
    cho("than", w[3] - x)
    for i, (_, j, u) in enumerate(chan):
        v = j + u                                           # chỗ dọc chân: khớp gốc 1, gối 2, cổ chân 4
        dui, cang, ban = smooth(0.7, 1.25, v), smooth(1.93, 2.25, v), smooth(3.88, 4.14, v)
        k = w[4 + i]
        cho("than", k * (1 - dui))
        cho(f"?{i}d", k * dui * (1 - cang))
        cho(f"?{i}c", k * cang * (1 - ban))
        cho(f"?{i}b", k * ban)
    return W


def _khung(a, b, n):
    x = unit(b - a)
    return np.column_stack([x, n, np.cross(x, n)])


def _xuong(a, b, n, a2, b2, n2, beo):
    """Xương a→b trong mặt phẳng chân có pháp tuyến n, chuyển sang a2→b2; beo: to bề ngang ra chừng ấy lần."""
    A, B = _khung(a, b, n), _khung(a2, b2, n2)
    m = np.eye(4)
    m[:3, :3] = B @ np.diag([1, beo, beo]) @ A.T
    return dich(a2) @ m @ dich(-a)


def _quay2(v, t):
    c, s = math.cos(t), math.sin(t)
    return np.array([c * v[0] - s * v[1], s * v[0] + c * v[1]])


def xuong_nhen(p):
    """Ma trận từng xương cho dáng p."""
    g = lambda k: p.get(k, 0.0)                             # noqa: E731
    px = bool(p.get("pixel"))
    goc = dich((g("dx"), g("dy"), g("dz"))) @ xoay((0, g("truc") or -0.05, 0.40), g("chuc"), g("lan"), g("quay"))
    B = {"than": goc}
    B["bung"] = goc @ xoay(CUONG, g("bung"), 0, g("bung_ngang")) @ phong_to(CUONG, 1 + g("phong"))
    for s, m in (("L", 1), ("R", -1)):
        f = np.array([m, 1, 1])
        B["kim" + s] = goc @ xoay(KIM, g("kim"), 0, m * g("kim_ngang"))
        B["nanh" + s] = B["kim" + s] @ xoay(NANH * f, g("nanh"), 0, 0)
        if px:
            B["nanh" + s] = B["nanh" + s] @ phong_to(NANH * f, 1.5)
        B["xuc" + s] = goc @ xoay(XUC * f, g("xuc") + m * g("xuc_lech"), 0, 0)
        for i, (q, _, d) in enumerate(GOC):
            q = q * f
            d = d * f
            n = np.cross([0, 0, 1.0], d)
            o = p.get(f"{s}{i}", (0, 0, 0))
            r0 = (q - q[1]) @ d                             # chân gốc trong mặt phẳng của nó: ra ngoài, lên cao
            Q = np.column_stack([r0, q[:, 2] - q[1, 2]])
            a = ap(goc, q[1])
            tren = goc[:3, 2]
            if len(o) == 3:
                co = math.radians(p.get("co_ban", 0))
                q6 = Q[4] + _quay2(Q[6] - Q[4], co)
                v = q[6] + [m * o[0], o[1], o[2]] - a
                h = v @ tren
                e = unit(v - h * tren)
                t = np.array([v @ e, h])
                l1, l2 = np.linalg.norm(Q[2]), np.linalg.norm(q6 - Q[2])
                L = float(np.hypot(*t))
                if L > (l1 + l2) * 0.995:                   # với không tới: duỗi thẳng, bàn chân nhấc khỏi chỗ
                    t *= (l1 + l2) * 0.995 / L
                    L = (l1 + l2) * 0.995
                k = math.acos(max(-1, min(1, (l1 * l1 + L * L - l2 * l2) / (2 * l1 * L))))
                K = l1 * np.array([math.cos(math.atan2(t[1], t[0]) + k), math.sin(math.atan2(t[1], t[0]) + k)])
                xoay_ = math.atan2(*(t - K)[::-1]) - math.atan2(*(q6 - Q[2])[::-1])
                C4 = K + _quay2(Q[4] - Q[2], xoay_)
                C6 = t
            else:
                az, dui, cang, ban = (math.radians(x) for x in o)
                e = goc[:3, :3] @ rot(0, 0, m * math.degrees(az)) @ d
                K = _quay2(Q[2], dui)
                C4 = K + _quay2(Q[4] - Q[2], dui + cang)
                C6 = C4 + _quay2(Q[6] - Q[4], dui + cang + ban)
            n2 = np.cross(tren, e)
            ba = lambda c: a + c[0] * e + c[1] * tren       # noqa: E731
            K, C4, C6 = ba(K), ba(C4), ba(C6)
            B[f"{s}{i}d"] = _xuong(q[1], q[2], n, a, K, n2, 1.12 if px else 1)
            B[f"{s}{i}c"] = _xuong(q[2], q[4], n, K, C4, n2, 1.18 if px else 1)
            B[f"{s}{i}b"] = _xuong(q[4], q[6], n, C4, C6, n2, 1.5 if px else 1)
    if px:                                                  # bụng và mặt quỷ to hơn một chút cho rõ dáng
        B["bung"] = B["bung"] @ phong_to(CUONG, 1.1)
    return np.stack([B[n] for n in XUONG])


# ------------------------------------------------------------------ động tác

NHOM = dict(L0=0.0, R1=0.03, L2=0.06, R3=0.09, R0=0.5, L1=0.53, L3=0.59, R2=0.56)      # hai nhóm bốn chân thay nhau bước


def _buoc(t, duty, dai, cao):
    t %= 1.0
    if t < duty:
        return dai * (t / duty - 0.5), 0.0
    q = (t - duty) / (1 - duty)
    return dai * (0.5 - q * q * (3 - 2 * q)), cao * math.sin(math.pi * q) ** 0.8


def _di(i, n, duty, dai, cao, **o):
    t = i / n
    a = math.tau * t
    p = dict(dz=o["dz"] + 0.010 * math.cos(2 * a), lan=o["lac"] * math.sin(a), quay=o["lac"] * math.cos(a), bung=o["bung"] + 1.5 * math.sin(2 * a),
             bung_ngang=-1.6 * o["lac"] * math.cos(a), chuc=o["chuc"], xuc=6 * math.sin(2 * a), xuc_lech=9 * math.sin(a), nanh=o.get("nanh", 0))
    giua = (0.10, 0.03, -0.03, -0.10)                       # chân trước thu lại, chân sau vươn lên, để sải không bị duỗi hết
    for k, lech in NHOM.items():
        j = int(k[1])
        dy, dz = _buoc(t - lech, duty, dai * (1.0, 0.95, 0.95, 1.0)[j], cao)
        p[k] = (-0.04 * abs(dy) / max(dai, 1e-6) + 0.02 * (dz > 0), giua[j] + dy, dz)
    return p


def di(i, n):
    return _di(i, n, 0.62, 0.24, 0.09, dz=-0.01, lac=1.6, bung=0, chuc=0)


def chay(i, n):
    return _di(i, n, 0.45, 0.46, 0.13, dz=-0.05, lac=2.6, bung=-5, chuc=-2, nanh=-14)


def dung(i, n):
    a = math.tau * i / n
    go = (0, 0, 1, 0.35, 1, 0)[i % 6]                        # một chân trước gõ gõ dò rung động
    return dict(dz=-0.03 + 0.010 * math.sin(a), bung=1.5 * math.sin(a), phong=0.022 * math.sin(a - 0.5), xuc=8 * math.sin(a), xuc_lech=12 * math.cos(a),
                nanh=-6 - 6 * math.sin(a), L0=(0.02, 0.05 - 0.03 * go, 0.09 * go), R0=(0, 0.04, 0))


CAN = [
    # giơ hai chân trước, há nanh
    dict(dy=0.05, dz=-0.05, chuc=-8, bung=6, nanh=-22, xuc=-14, L0=(0.02, 0.02, 0.22), R0=(0.02, 0.0, 0.18)),
    dict(dy=0.10, dz=-0.03, chuc=-20, bung=16, nanh=-42, kim_ngang=5, xuc=-30, L0=(12, 40, 34, 6), R0=(8, 36, 34, 6), L1=(0.03, -0.03, 0), R1=(0.03, -0.03, 0)),
    dict(dy=0.13, dz=-0.02, chuc=-27, bung=22, nanh=-55, kim_ngang=8, xuc=-42, L0=(8, 52, 42, 10), R0=(4, 48, 42, 10), L1=(0.04, -0.05, 0), R1=(0.04, -0.05, 0)),
    # bổ tới
    dict(dy=-0.08, dz=0.02, chuc=-14, bung=6, nanh=-55, kim_ngang=8, xuc=-30, L0=(2, 28, 34, 6), R0=(-2, 24, 34, 6),
         L1=(0, -0.12, 0.05), R1=(0, -0.10, 0.03), L2=(0, 0.02, 0), R2=(0, 0.02, 0), L3=(-0.04, 0.0, 0.02), R3=(-0.04, 0.02, 0)),
    dict(dy=-0.24, dz=0.01, chuc=4, bung=-10, nanh=-48, kim_ngang=6, xuc=-16, L0=(-0.10, -0.24, 0.16), R0=(-0.10, -0.22, 0.12),
         L1=(-0.02, -0.26, 0.08), R1=(-0.02, -0.24, 0.05), L2=(0, -0.04, 0), R2=(0, -0.04, 0), L3=(-0.06, -0.06, 0.02), R3=(-0.06, -0.04, 0.02)),
    # cắm nanh
    dict(dy=-0.28, dz=-0.09, chuc=15, bung=-16, nanh=12, xuc=12, L0=(-0.16, -0.20, 0.0), R0=(-0.16, -0.20, 0.0),
         L1=(0, -0.24, 0), R1=(0, -0.24, 0), L2=(0, -0.10, 0), R2=(0, -0.10, 0), L3=(-0.06, -0.12, 0), R3=(-0.06, -0.12, 0)),
    dict(dy=-0.27, dz=-0.10, chuc=13, quay=6, lan=5, bung=-20, phong=0.05, nanh=16, xuc=16, L0=(-0.15, -0.20, 0.0), R0=(-0.15, -0.20, 0.0),
         L1=(0, -0.22, 0), R1=(0, -0.22, 0), L2=(0, -0.12, 0), R2=(0, -0.12, 0), L3=(-0.05, -0.12, 0), R3=(-0.05, -0.12, 0)),
    dict(dy=-0.25, dz=-0.08, chuc=11, quay=-6, lan=-5, bung=-14, phong=0.02, nanh=8, xuc=8, L0=(-0.13, -0.18, 0.0), R0=(-0.13, -0.18, 0.0),
         L1=(0, -0.20, 0), R1=(0, -0.20, 0), L2=(0, -0.12, 0), R2=(0, -0.12, 0), L3=(-0.05, -0.12, 0), R3=(-0.05, -0.12, 0)),
    # lùi về
    dict(dy=-0.14, dz=-0.04, chuc=3, bung=-4, nanh=-6, L0=(-0.06, -0.10, 0.06), R0=(-0.06, -0.12, 0), L1=(0, -0.12, 0), R1=(0, -0.10, 0.05),
         L2=(0, -0.06, 0.04), R2=(0, -0.08, 0), L3=(0, -0.08, 0), R3=(0, -0.04, 0.04)),
    dict(dy=-0.05, dz=-0.03, chuc=0, nanh=-6, L0=(0, 0, 0), R0=(0, -0.02, 0.05), L1=(0, -0.05, 0.04), R1=(0, 0, 0), L2=(0, 0, 0), R2=(0, -0.03, 0.04),
         L3=(0, -0.03, 0.04), R3=(0, 0, 0)),
]
# phun nọc: thu mình, bụng phồng lên, rồi rướn tới phun
PHUN = [
    dict(dy=0.06, dz=-0.08, chuc=2, bung=8, phong=0.05, nanh=-20, kim_ngang=3, xuc=-12, L0=(0, 0.05, 0), R0=(0, 0.05, 0)),
    dict(dy=0.12, dz=-0.11, chuc=-9, bung=22, phong=0.12, nanh=-40, kim_ngang=6, xuc=-26, L0=(0.03, 0.05, 0), R0=(0.03, 0.05, 0), L1=(0.03, 0, 0), R1=(0.03, 0, 0)),
    dict(dy=0.15, dz=-0.11, chuc=-15, bung=32, phong=0.17, nanh=-54, kim_ngang=9, xuc=-38, L0=(0.04, 0.05, 0), R0=(0.04, 0.05, 0), L1=(0.04, 0, 0), R1=(0.04, 0, 0)),
    dict(dy=-0.12, dz=-0.01, chuc=-13, bung=2, phong=-0.05, nanh=-66, kim_ngang=12, xuc=-40, L0=(0.02, -0.02, 0), R0=(0.02, -0.02, 0), L1=(0, -0.02, 0), R1=(0, -0.02, 0)),
    dict(dy=-0.08, dz=-0.03, chuc=-7, bung=0, phong=-0.06, nanh=-46, kim_ngang=7, xuc=-20, L0=(0, 0, 0), R0=(0, 0, 0)),
    dict(dy=-0.02, dz=-0.03, chuc=-1, bung=2, phong=-0.02, nanh=-14, xuc=-4, L0=(0, 0.03, 0), R0=(0, 0.03, 0.05)),
]
TRUNG = [
    dict(dy=0.14, dz=-0.02, chuc=-16, lan=9, bung=14, nanh=-46, kim_ngang=8, xuc=-40, L0=(10, 30, 10, 0), R0=(0.0, 0.10, 0.10), L1=(0.0, 0.08, 0.08), R1=(0.02, 0.06, 0)),
    dict(dy=0.18, dz=-0.13, chuc=-4, lan=5, bung=8, nanh=-30, xuc=-24, L0=(-0.04, 0.16, 0.05), R0=(-0.02, 0.14, 0), L1=(0, 0.10, 0), R1=(0, 0.08, 0),
         L2=(0.03, 0.04, 0), R2=(0.03, 0.04, 0), L3=(0.03, 0.02, 0), R3=(0.03, 0.02, 0)),
    dict(dy=0.08, dz=-0.07, chuc=0, lan=1, bung=3, nanh=-12, xuc=-8, L0=(0, 0.08, 0), R0=(0, 0.08, 0), L1=(0, 0.05, 0.03), R1=(0, 0.03, 0), L3=(0, 0.02, 0)),
]


def _co(dui, cang, ban, az=(0, 0, 0, 0), lech=0.0, rung=0.0):
    """Cả tám chân co theo cùng mức; lech, rung: cho các chân khác nhau một chút."""
    r = {}
    for s, m in (("L", 1), ("R", -1)):
        for i in range(4):
            k = 1 + lech * ((i * 7 + (s == "R") * 3) % 5 - 2) / 2
            r[f"{s}{i}"] = (az[i], dui * k + rung * (-1) ** i * m, cang * k, ban * k)
    return r


CUM = (-6, 6, -6, 4)
# chết: chồm lên, lật ngửa, tám chân co quắp vào bụng
CHET = [
    dict(dy=0.10, dz=0.02, chuc=-18, lan=14, bung=12, nanh=-50, kim_ngang=9, xuc=-40, L0=(8, 34, 14, 0), R0=(4, 26, 6, 0), L1=(0, 0.04, 0.14), R1=(0.03, 0.04, 0)),
    dict(dx=0.03, dy=0.10, dz=0.05, chuc=-14, lan=62, bung=8, nanh=-40, xuc=-30, **_co(20, -6, -4, CUM, 0.3, 6)),
    dict(dx=0.08, dy=0.08, dz=-0.04, chuc=-8, lan=128, bung=4, nanh=-30, xuc=-20, **_co(-14, 0, -8, CUM, 0.4, 8)),
    dict(dx=0.10, dy=0.06, dz=-0.13, chuc=-4, lan=172, bung=0, nanh=-22, xuc=-10, **_co(-46, 2, -16, CUM, 0.25, 6)),
    dict(dx=0.10, dy=0.05, dz=-0.105, chuc=-2, lan=184, bung=2, nanh=-14, xuc=2, **_co(-68, 0, -30, CUM, 0.12, 6)),
    dict(dx=0.10, dy=0.05, dz=-0.13, chuc=-2, lan=180, bung=0, nanh=-8, xuc=8, **_co(-82, 4, -44, CUM, 0.10, 4)),
    dict(dx=0.10, dy=0.05, dz=-0.13, chuc=-2, lan=180, bung=0, nanh=-6, xuc=10, **_co(-88, 2, -52, CUM, 0.10, 3)),
]
# treo tơ: 0–1 đầu chúc xuống, chân khép; 2 dang chân sắp chạm đất; 3 vừa chạm đất, thân nhún
ROI = [
    dict(truc=0.25, chuc=66, bung=-6, nanh=-10, xuc=-10, **_co(24, -36, -16, (-14, -8, 8, 14), 0.2, 3)),
    dict(truc=0.25, chuc=70, bung=-2, nanh=-16, xuc=2, **_co(28, -28, -12, (-14, -8, 8, 14), 0.3, -5)),
    dict(truc=0.25, chuc=22, bung=-4, nanh=-40, kim_ngang=6, xuc=-30, **_co(16, 14, 4, (0, 0, 0, 0), 0.3, 4)),
    dict(dz=-0.16, chuc=2, bung=-8, nanh=-46, kim_ngang=6, xuc=-26, L0=(0.05, 0.02, 0), R0=(0.05, 0.02, 0), L1=(0.07, 0, 0), R1=(0.07, 0, 0),
         L2=(0.07, 0, 0), R2=(0.07, 0, 0), L3=(0.05, -0.02, 0), R3=(0.05, -0.02, 0)),
]
DONG = dict(dung=(dung, 6), di=(di, 8), chay=(chay, 8), can=(CAN, len(CAN)), phun=(PHUN, len(PHUN)), trung=(TRUNG, len(TRUNG)),
            chet=(CHET, len(CHET)), roi=(ROI, len(ROI)))


def tach_quy(parts):
    """Chép mặt quỷ trên lưng thành một lưới riêng nằm sát trên vỏ, để pixel.py nhận ra mà tô màu."""
    p = next(p for p in parts if p["ob"].name.startswith("Than"))
    me = p["ob"].data
    v = np.empty(len(me.vertices), np.float32)
    me.attributes["Glow"].data.foreach_get("value", v)
    F = p["F"][(v[p["F"]] > 0.25).all(1)]
    so, F2 = np.unique(F, return_inverse=True)
    N = np.empty(len(me.vertices) * 3, np.float32)
    me.vertex_normals.foreach_get("vector", N)
    add_object("Quy", np.asarray(p["V"])[so] + 0.002 * N.reshape(-1, 3)[so], F2.reshape(F.shape), np.asarray(p["C"])[so], 0.0, "chitin", rough=0.8)


def mau(parts, pixel):
    """Vỏ sáng hơn bản vẽ một chút cho khỏi thành mảng đen, lông ngả tím; mặt quỷ và nanh giữ xanh độc, không bạc trắng
    dưới nắng (con này tối, nên bước chỉnh màu của bản pixel đẩy chỗ sáng lên rất nhiều)."""
    if pixel:
        tach_quy(parts)
    xanh, g_quy, g_nanh = (col("#4c9a10"), 0.05, 0.10) if pixel else (col("#7ed321"), 0.3, 0.35)
    for p in parts:
        ob = p["ob"]
        at = ob.data.attributes["Col"].data
        c = np.empty(len(at) * 4, np.float32)
        at.foreach_get("color", c)
        c = c.reshape(-1, 4)
        g = ob.data.attributes["Glow"].data
        v = np.empty(len(g), np.float32)
        g.foreach_get("value", v)
        if ob.name.startswith("Than"):
            m = np.clip(v / 0.55, 0, 1)
            c[:, :3] = mix(c[:, :3] * 1.15, xanh, m)
            v = m * g_quy
        elif ob.name.startswith("Nanh"):
            if pixel:
                c[:, :3] = mix(c[:, :3], xanh, np.clip(v / 1.6, 0, 1))
            v *= g_nanh
        elif ob.name.startswith("Mat"):
            v *= 0.7
        elif p["kind"] == "hair" and pixel:
            c[:, :3] = mix(c[:, :3], col("#4b3266"), np.full(len(c), 0.6))
        at.foreach_set("color", c.ravel())
        g.foreach_set("value", v)
