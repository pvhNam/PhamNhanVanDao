"""Bộ xương và động tác của Linh Thố (model dựng trong quai_loai.linh_tho), dùng bởi quai_dong.py.

Thân hai khúc (hong, nguc), đầu, hai tai, đuôi, mầm linh thảo trên lưng (cay) và bốn chân. Chân thỏ ngắn nên mỗi chân chỉ có
một xương co giãn được từ vai (hông) tới cổ chân, cùng bàn chân. Trong một dáng:
  TL=(dy, dz, ban)   bàn chân trước bên trái, lệch chừng ấy so với chỗ đứng gốc (dy về phía đuôi), ban: bàn chân gập (độ)
  SL=(dy, dz, ban)   mũi bàn chân sau; ban 0 là cả bàn chân chạm đất, 90 là dựng đứng trên mũi, 150 là đạp duỗi ra sau
"""
import math

import numpy as np

from quai_kit import ap, col, dich, mix, phong_to, rot, smooth, xoay

XUONG = ["hong", "nguc", "dau", "sung", "taiL", "taiR", "duoi", "cay"] + [k + s for k in ("T0", "T1", "S0", "S1") for s in "LR"]
X = {n: i for i, n in enumerate(XUONG)}
LUNG, CO, TAI = (0, 0.04, 0.18), (0, -0.115, 0.215), (0.018, -0.168, 0.325)
VAI, COTAY = np.array([0.036, -0.105, 0.135]), np.array([0.036, -0.118, 0.032])
HONG, GOT, MUI = np.array([0.066, 0.095, 0.15]), np.array([0.074, 0.160, 0.034]), np.array([0.073, -0.005, 0.012])


def trong_so(P, name):
    P = np.asarray(P, float)
    x, y, z = P.T
    ax = np.abs(x)
    trai = x >= 0
    W = np.zeros((len(P), len(XUONG)))
    con = np.ones(len(P))

    def lay(w, *b):
        nonlocal con
        w = np.clip(w, 0, 1) * con
        for n, k in b:
            W[:, X[n]] += w * k
        con = con - w

    def hai(w, ten, k=1.0):
        lay(w * trai, (ten + "L", k))
        lay(w * ~trai, (ten + "R", k))

    if name in ("La", "Hoa"):
        W[:, X["cay"]] = 1
        return W
    if name == "Sung":
        W[:, X["sung"]] = 1
        return W
    if name in ("Mat", "Mui", "Rau"):
        W[:, X["dau"]] = 1
        return W
    if name == "Vuot":
        truoc = y < -0.08
        hai(truoc * 1.0, "T1")
        hai(np.ones(len(P)), "S1")
        return W
    v = np.array([0, -0.065, 0.065])
    t = (P - [0, -0.1, 0.21]) @ v / (v @ v)
    dau = np.ones(len(P)) if name == "Dau" else smooth(0.35, 0.95, t)
    tai = smooth(0.325, 0.350, z) * smooth(0.008, 0.016, ax) * dau
    hai(tai, "tai")
    lay(dau, ("dau", 1.0))
    # chân trước
    d = np.hypot(ax - 0.036, (y + 0.115) * 0.8)
    w = smooth(0.052, 0.030, d) * smooth(0.135, 0.085, z)
    ban = smooth(0.046, 0.028, z)
    for s, m in (("L", trai), ("R", ~trai)):
        lay(w * m, ("T0" + s, 1 - ban), ("T1" + s, ban))
    # chân sau: bàn chân dài nằm sát đất, đùi là khối trứng
    ban = smooth(0.056, 0.036, z) * smooth(0.035, 0.052, ax)
    hai(ban, "S1")
    e = np.sqrt(((ax - 0.066) / 0.045) ** 2 + ((y - 0.1) / 0.098) ** 2 + ((z - 0.12) / 0.095) ** 2)
    hai(smooth(1.25, 0.8, e) * smooth(0.035, 0.075, ax) * 0.9, "S0")
    lay(smooth(0.195, 0.215, y) * smooth(0.045, 0.03, ax) * smooth(0.125, 0.145, z), ("duoi", 1.0))
    ng = smooth(0.11, -0.05, y)
    lay(np.ones(len(P)), ("nguc", ng), ("hong", 1 - ng))
    return W


def _gian(a, b, a2, b2, beo=1.0):
    """Khúc a→b chuyển sang a2→b2 trong mặt phẳng dọc thân, dài ra hay co lại cho vừa (có mức), to nhỏ bù lại."""
    a, b, a2, b2 = (np.asarray(v, float) for v in (a, b, a2, b2))
    u, v = (b - a)[1:], (b2 - a2)[1:]
    l, l2 = np.hypot(*u), max(np.hypot(*v), 1e-4)
    k = min(max(l2 / l, 0.55), 1.9)
    g = math.degrees(math.atan2(u[1], u[0]))
    g2 = math.degrees(math.atan2(v[1], v[0]))
    m = np.eye(4)
    ngang = beo / math.sqrt(k)
    m[:3, :3] = rot(g2) @ np.diag([ngang, k, ngang]) @ rot(-g)
    return dich(a2) @ m @ dich(-a)


def xuong_tho(p):
    """Ma trận từng xương cho dáng p."""
    g = lambda k: p.get(k, 0.0)                             # noqa: E731
    px = bool(p.get("pixel"))
    goc = dich((g("dx"), g("dy"), g("dz"))) @ xoay((0, 0.05, g("tam") or 0.14), g("chuc"), g("lan"), g("quay"))
    B = {"hong": goc @ xoay(LUNG, -g("gap")), "nguc": goc @ xoay(LUNG, g("gap"), 0, g("uon"))}
    B["dau"] = B["nguc"] @ xoay(CO, g("co"), g("nghieng"), g("ngang"))
    if px:
        B["dau"] = B["dau"] @ phong_to((0, -0.165, 0.27), 1.22)
    B["sung"] = B["dau"] @ phong_to((0, -0.2, 0.33), 1.6 if px else 1)
    for s, m in (("L", 1), ("R", -1)):
        t = np.array(TAI) * [m, 1, 1]
        B["tai" + s] = B["dau"] @ xoay(t, -g("tai") - g("tai" + s), m * g("xoe"), 0)
        if px:
            B["tai" + s] = B["tai" + s] @ phong_to(t, 1.10)
    B["duoi"] = B["hong"] @ xoay((0, 0.205, 0.17), g("duoi")) @ phong_to((0, 0.205, 0.17), 1.25 if px else 1)
    B["cay"] = (B["hong"] + B["nguc"]) / 2 @ xoay((0, 0.045, 0.25), g("cay"), g("cay_nghieng")) @ phong_to((0, 0.045, 0.25), 1.35 if px else 1)
    tha = bool(p.get("tha"))                                # chân thả theo thân, không bám đất
    for s, m in (("L", 1), ("R", -1)):
        f = np.array([m, 1, 1])
        for ten, than, a, b, mui in (("T", "nguc", VAI, COTAY, COTAY), ("S", "hong", HONG, GOT, MUI)):
            dy, dz, ban = p.get(ten + s, (0, 0, 0))
            a, b, mui = a * f, b * f, mui * f
            a2 = ap(B[than], a)
            R = rot(ban)
            mui2 = mui + [0, dy, dz]
            b2 = mui2 + R @ (b - mui)
            if tha:
                mui2, b2 = ap(goc, mui2), ap(goc, b2)
                R = goc[:3, :3] @ R
                M0 = goc @ _gian(a, b, ap(np.linalg.inv(goc), a2), ap(np.linalg.inv(goc), b2), 1.15 if px else 1)
            else:
                M0 = _gian(a, b, a2, b2, 1.15 if px else 1)
                M0[0, 3] += a2[0] - a[0]
                mui2 = mui2 + [a2[0] - a[0], 0, 0]
            B[ten + "0" + s] = M0
            M = np.eye(4)
            M[:3, :3] = R
            B[ten + "1" + s] = dich(mui2) @ M @ dich(-mui) @ (phong_to((mui[0], mui[1], 0), 1.25) if px else np.eye(4))
    return np.stack([B[n] for n in XUONG])


# ------------------------------------------------------------------ động tác

def dung(i, n):
    """Đứng ngóng: thở nhanh, hai tai xoay qua lại nghe ngóng, mũi hít hít."""
    a = math.tau * i / n
    hit = (0, 3, 0, 4, 0, 0, 3, 0)[i % 8]
    return dict(dz=0.003 * math.sin(2 * a), gap=1.5 * math.sin(2 * a), co=-4 + hit, ngang=7 * math.sin(a), tai=4,
                taiL=(0, 0, 14, 18, 6, 0, 0, 0)[i % 8], taiR=(0, 0, 0, 0, 0, 12, 18, 6)[i % 8], xoe=3, cay=4 * math.sin(a), cay_nghieng=5 * math.cos(a),
                duoi=(0, 0, 0, 14, 0, 12, 0, 0)[i % 8])


def an(i, n):
    """Cúi gặm cỏ."""
    a = math.tau * i / n
    nhai = 4 * math.cos(3 * a)
    return dict(dz=-0.012, chuc=9, gap=7, co=30 + nhai, ngang=4 * math.sin(a), tai=42 + 3 * math.sin(3 * a), taiL=4 * math.sin(a), xoe=8,
                cay=6 + 3 * math.sin(a), cay_nghieng=4 * math.cos(a), TL=(-0.02, 0, 0), TR=(-0.005, 0, 0), duoi=6 * math.sin(3 * a))


# giật mình: chồm lên ngồi thẳng, hai chân trước co trước ngực
NGONG = [
    dict(dy=0.03, dz=0.025, chuc=-26, co=16, tai=-6, xoe=8, cay=-4, TL=(0.0, 0.075, 30), TR=(0.01, 0.065, 30), SL=(0.02, 0, 0), SR=(0.02, 0, 0)),
    dict(dy=0.05, dz=0.045, chuc=-46, co=36, tai=-10, xoe=12, cay=-8, TL=(0.02, 0.135, 60), TR=(0.03, 0.125, 60), SL=(0.02, 0, 0), SR=(0.02, 0, 0)),
]


def _nhay(i, k):
    """Một cú nhảy tám khung: 0–1 đạp, 2–4 bay, 5 hai chân trước chạm đất, 6–7 hai chân sau vượt lên trước. k: mạnh yếu (1 là phi)."""
    v = lambda a, b=0.0: b + (a - b) * k                    # noqa: E731
    khung = [
        dict(dz=v(-0.012), chuc=v(-6), gap=v(11), co=v(2), TL=(v(0.05), v(0.03), v(30)), TR=(v(0.03), v(0.025), v(26)),
             SL=(v(-0.09), 0, 0), SR=(v(-0.075), 0, 0), tai=v(22, 6), cay=v(8), duoi=0),
        dict(dz=v(0.030), chuc=v(-17), gap=v(0), co=v(10), TL=(v(0.0), v(0.085), v(55)), TR=(v(0.02), v(0.075), v(55)),
             SL=(v(0.10), 0, v(48)), SR=(v(0.115), 0, v(52)), tai=v(38, 8), cay=v(18), duoi=v(10)),
        dict(dz=v(0.100), chuc=v(-13), gap=v(-9), co=v(8), TL=(v(-0.12), v(0.125), v(30)), TR=(v(-0.10), v(0.115), v(34)),
             SL=(v(0.24), v(0.05), v(112)), SR=(v(0.26), v(0.06), v(116)), tai=v(50, 10), cay=v(26), duoi=v(18)),
        dict(dz=v(0.135), chuc=v(-1), gap=v(-10), co=v(0), TL=(v(-0.15), v(0.125), v(12)), TR=(v(-0.13), v(0.115), v(16)),
             SL=(v(0.27), v(0.16), v(138)), SR=(v(0.285), v(0.17), v(142)), tai=v(46, 8), cay=v(14), duoi=v(14)),
        dict(dz=v(0.090), chuc=v(9), gap=v(-3), co=v(-8), TL=(v(-0.13), v(0.05), v(-6)), TR=(v(-0.11), v(0.035), v(-4)),
             SL=(v(0.21), v(0.15), v(104)), SR=(v(0.23), v(0.16), v(108)), tai=v(34, 5), cay=v(-6), duoi=v(4)),
        dict(dz=v(0.022), chuc=v(13), gap=v(8), co=v(-14), TL=(v(-0.055), 0, 0), TR=(v(-0.03), 0, 0),
             SL=(v(0.10), v(0.115), v(56)), SR=(v(0.12), v(0.12), v(60)), tai=v(22, 3), cay=v(-14), duoi=0),
        dict(dz=v(0.008), chuc=v(12), gap=v(17), co=v(-16), TL=(v(0.03), 0, v(10)), TR=(v(0.05), 0, v(14)),
             SL=(v(-0.07), v(0.075), v(6)), SR=(v(-0.05), v(0.08), v(10)), tai=v(16, 3), cay=v(-8), duoi=0),
        dict(dz=v(-0.004), chuc=v(4), gap=v(17), co=v(-8), TL=(v(0.085), v(0.012), v(34)), TR=(v(0.075), v(0.02), v(34)),
             SL=(v(-0.13), v(0.012), v(-8)), SR=(v(-0.115), v(0.02), v(-6)), tai=v(16, 4), cay=v(0), duoi=0),
    ]
    return khung[i % 8]


def di(i, n):
    return _nhay(i, 0.42)


def chay(i, n):
    return _nhay(i, 1.0)


TRUNG = [
    dict(dy=0.05, dz=0.03, chuc=-20, lan=10, co=-14, ngang=18, tai=50, xoe=14, cay=-24, TL=(-0.03, 0.09, 40), TR=(0.0, 0.05, 30), SL=(0.02, 0, 0), SR=(0.03, 0, 0)),
    dict(dy=0.09, dz=-0.022, chuc=2, lan=5, gap=8, co=4, ngang=12, tai=62, xoe=8, cay=20, TL=(0.02, 0, 0), TR=(0.05, 0, 0), SL=(0.05, 0, 0), SR=(0.06, 0, 0)),
    dict(dy=0.05, dz=-0.012, chuc=1, gap=5, co=2, ngang=5, tai=34, xoe=4, cay=-8, TL=(0.02, 0, 0), TR=(0.03, 0, 0), SL=(0.03, 0, 0), SR=(0.03, 0, 0)),
]
# chết: bật lên, ngã nghiêng, duỗi chân, tai rũ
CHET = [
    dict(dy=0.04, dz=0.05, chuc=-20, lan=12, co=-18, tai=44, xoe=12, cay=-20, TL=(-0.05, 0.12, 50), TR=(0, 0.08, 40), SL=(0.04, 0.01, 20), SR=(0.05, 0.01, 20)),
    dict(dx=-0.03, dy=0.04, dz=0.06, chuc=-8, lan=42, co=-10, tai=56, cay=10, tha=1, TL=(-0.06, 0.03, 30), TR=(-0.02, 0.05, 40), SL=(0.04, 0.02, 40), SR=(0.08, 0.02, 40)),
    dict(dx=-0.07, dy=0.03, dz=-0.015, chuc=0, lan=80, co=-4, tai=48, cay=18, tha=1, TL=(-0.08, 0.02, 10), TR=(-0.03, 0.03, 20), SL=(0.10, 0.01, 70), SR=(0.14, 0.02, 76)),
    dict(dx=-0.08, dy=0.03, dz=-0.052, chuc=0, lan=96, co=6, tai=40, cay=-12, tha=1, TL=(-0.09, 0.0, 0), TR=(-0.04, 0.01, 10), SL=(0.14, 0.0, 88), SR=(0.17, 0.01, 92)),
    dict(dx=-0.08, dy=0.03, dz=-0.045, chuc=0, lan=88, co=2, tai=50, cay=4, tha=1, TL=(-0.08, 0.01, 8), TR=(-0.03, 0.02, 14), SL=(0.12, 0.0, 84), SR=(0.15, 0.01, 88)),
    dict(dx=-0.08, dy=0.03, dz=-0.050, chuc=0, lan=91, co=5, tai=54, cay=0, tha=1, TL=(-0.08, 0.0, 4), TR=(-0.035, 0.01, 10), SL=(0.13, 0.0, 86), SR=(0.155, 0.01, 90)),
]
DONG = dict(dung=(dung, 8), an=(an, 6), ngong=(NGONG, len(NGONG)), di=(di, 8), chay=(chay, 8), trung=(TRUNG, len(TRUNG)), chet=(CHET, len(CHET)))


def _sua(ob, f):
    """Đổi màu từng điểm của một lưới hay chùm lông: f(màu tuyến tính n x 3) trả về màu mới."""
    at = ob.data.attributes["Col"].data
    c = np.empty(len(at) * 4, np.float32)
    at.foreach_get("color", c)
    c = c.reshape(-1, 4)
    c[:, :3] = f(c[:, :3])
    at.foreach_set("color", c.ravel())


def mau(parts, pixel):
    """Lông trắng ngả ấm, tự sáng một chút cho lưng tai và bụng khỏi tối đen; sừng, lá, hoa đậm màu lên cho rõ."""
    k = 1.25 if pixel else 0.9
    for p in parts:
        ob, ten, sang = p["ob"], p["ob"].name.split(".")[0], 0.0
        if p["kind"] in ("hair", "under"):
            _sua(ob, lambda c: np.clip(c * np.array([1.0, 0.965, 0.90], np.float32) * k, 0, 1))
            sang = 0.22
        elif pixel and ten == "La":
            _sua(ob, lambda c: mix(c, col("#3fc06a"), np.full(len(c), 0.5)))
            sang = 0.3
        elif pixel and ten == "Hoa":
            _sua(ob, lambda c: mix(c, col("#f58ab8"), np.full(len(c), 0.45)))
            sang = 0.35
        elif pixel and ten == "Sung":
            _sua(ob, lambda c: mix(c, col("#3fc48c"), np.full(len(c), 0.5)))
        if pixel and sang:
            g = ob.data.attributes["Glow"].data
            g.foreach_set("value", np.full(len(g), sang, np.float32))
