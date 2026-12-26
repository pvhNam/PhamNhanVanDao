"""Bộ xương và động tác của Độc Phong (model dựng trong quai_loai.doc_phong), dùng bởi quai_dong.py.

Ngực, đầu, hai râu, bụng ba khúc (khúc cuối mang ngòi), hai cặp cánh, sáu chân hai khớp. Ong luôn bay nên cánh phải vỗ suốt:
  - dung, chay: vòng vỗ cánh nằm sẵn trong các khung;
  - can, trung: mỗi dáng có hai khung liền nhau, một cánh giơ, một cánh hạ (VO), game lật qua lật lại hai khung đó.
Tâm hình ở mặt đất ngay dưới thân; bay cao thấp thêm bao nhiêu do game đặt (EnemyDefinition.hover).
"""
import math

import numpy as np

from quai_kit import ap, col, dich, mix, phong_to, rot, smooth, unit, xoay

# gốc, khuỷu, cổ chân của ba chân bên trái: chép từ quai_loai.doc_phong
CHAN = [[(0.036, -0.09, 0.465), (0.085, -0.13, 0.44), (0.1, -0.165, 0.375), (0.092, -0.19, 0.33), (0.1, -0.21, 0.315)],
        [(0.042, -0.05, 0.46), (0.11, -0.055, 0.445), (0.135, -0.05, 0.365), (0.128, -0.045, 0.3), (0.14, -0.06, 0.28)],
        [(0.036, -0.01, 0.462), (0.1, 0.045, 0.455), (0.125, 0.11, 0.37), (0.118, 0.13, 0.285), (0.126, 0.125, 0.258)]]
CHAN = [np.array(c) for c in CHAN]
# gốc, hướng, dài của cánh trước và cánh sau
CANH = [(np.array([0.026, -0.065, 0.562]), unit((1, 0.12, 0.42)), 0.36), (np.array([0.028, -0.02, 0.556]), unit((1, 0.55, 0.3)), 0.25)]
BUNG = [(0, 0.05, 0.489), (0, 0.13, 0.482), (0, 0.205, 0.452)]
CO, RAU = (0, -0.125, 0.51), (0.014, -0.186, 0.535)
XUONG = ["than", "dau", "rauL", "rauR", "bung0", "bung1", "bung2", "canh0L", "canh0R", "canh1L", "canh1R"] + \
        [f"c{i}{k}{s}" for i in range(3) for k in "dc" for s in "LR"]
X = {n: i for i, n in enumerate(XUONG)}


def _doan(P, a, b):
    ab = b - a
    t = np.clip((P - a) @ ab / (ab @ ab), 0, 1)
    return np.linalg.norm(P - a - t[:, None] * ab, axis=1)


def trong_so(P, name):
    P = np.asarray(P, float)
    W = np.zeros((len(P), len(XUONG)))
    trai = P[:, 0] >= 0
    M = np.column_stack([np.abs(P[:, 0]), P[:, 1:]])

    def cho(ten, w):
        for s, m in (("L", trai), ("R", ~trai)):
            W[:, X[ten + s]] += w * m

    if name in ("Canh", "Gan"):                             # cánh trước hay cánh sau: gần mặt cánh nào hơn
        d = []
        for g, h, dai in CANH:
            n = np.array([0, -0.25, 1.0])
            n = unit(n - h * (n @ h))
            u = (M - g) @ h / dai
            d.append(np.abs((M - g) @ n + 0.10 * dai * u ** 2) + 0.3 * np.maximum(u - 1.02, 0))
        sau = d[1] < d[0]
        cho("canh0", ~sau * 1.0)
        cho("canh1", sau * 1.0)
        return W
    if name in ("Dau", "MatKep", "MatDon"):
        W[:, X["dau"]] = 1
        return W
    if name == "Ham":
        r = (M[:, 1] < -0.183) & (M[:, 2] > 0.53)
        cho("rau", r * 1.0)
        W[:, X["dau"]] += ~r
        return W
    if name == "Chan":
        i = np.argmin([np.min([_doan(M, c[j], c[j + 1]) for j in range(4)], 0) for c in CHAN], 0)
        for k, c in enumerate(CHAN):
            tren = np.minimum(_doan(M, c[0], c[1]), _doan(M, c[1], c[2])) < np.minimum(_doan(M, c[2], c[3]), _doan(M, c[3], c[4]))
            cho(f"c{k}d", (i == k) & tren)
            cho(f"c{k}c", (i == k) & ~tren)
        return W
    if name == "Noc":
        W[:, X["bung2"]] = 1
        return W
    y = P[:, 1]
    b0 = smooth(0.036, 0.06, y)                             # ngực, eo, bụng, và lông của chúng
    b1, b2 = smooth(0.10, 0.155, y), smooth(0.18, 0.225, y)
    W[:, X["than"]] = 1 - b0
    W[:, X["bung0"]] = b0 * (1 - b1)
    W[:, X["bung1"]] = b0 * b1 * (1 - b2)
    W[:, X["bung2"]] = b0 * b1 * b2
    return W


def _beo(a, b, k):
    """Làm khúc a→b to bề ngang ra k lần, giữ nguyên chiều dài."""
    u = unit(b - a)
    m = np.eye(4)
    m[:3, :3] = k * np.eye(3) + (1 - k) * np.outer(u, u)
    return dich(a) @ m @ dich(-a)


def xuong_ong(p):
    """Ma trận từng xương cho dáng p. bung: cong bụng xuống, gập về phía trước (độ); canh: cánh giơ lên (độ)."""
    g = lambda k: p.get(k, 0.0)                             # noqa: E731
    px = bool(p.get("pixel"))
    goc = dich((g("dx"), g("dy"), g("dz"))) @ xoay((0, 0.0, 0.50), g("chuc"), g("lan"), g("quay"))
    B = {"than": goc @ (phong_to((0, -0.03, 0.505), 1.08) if px else np.eye(4))}
    B["dau"] = goc @ xoay(CO, g("dau"), 0, g("dau_ngang"))
    if px:
        B["dau"] = B["dau"] @ phong_to(CO, 1.28)
    m = goc
    for i, q in enumerate(BUNG):
        m = m @ xoay(q, -g("bung") * (0.40, 0.34, 0.26)[i], 0, g("bung_ngang") / 3)
        B[f"bung{i}"] = m @ phong_to(q, 1.12 if px and i == 0 else 1)
        if px:
            m = B[f"bung{i}"]
    for s, k in (("L", 1), ("R", -1)):
        f = np.array([k, 1, 1])
        r = np.array(RAU) * f
        B["rau" + s] = B["dau"] @ xoay(r, g("rau") + k * g("rau_lech"))
        for i, (q, h, _) in enumerate(CANH):
            q, h = q * f, h * f
            v = g("canh") - (10 if i else 0) * np.sign(g("canh"))
            B[f"canh{i}{s}"] = goc @ xoay(q, 0, -k * v, k * g("canh_sau"))
        for i, c in enumerate(CHAN):
            c = c * f
            dui, cang = p.get(f"{s}{i}", (g("dui"), g("cang")))
            huong = unit(np.array([c[2][0] - c[0][0], c[2][1] - c[0][1], 0]))
            truc = np.array([-huong[1], huong[0], 0])       # trục ngang vuông góc với chân: dui dương là nâng chân lên
            a = _truc(c[0], truc, -dui)
            b = a @ _truc(c[2], truc, cang)                 # cang dương là co cẳng vào bụng
            B[f"c{i}d{s}"] = goc @ a @ _beo(c[0], c[2], 1.55 if px else 1)
            B[f"c{i}c{s}"] = goc @ b @ _beo(c[2], c[4], 2.1 if px else 1)
    return np.stack([B[n] for n in XUONG])


def _truc(p, n, do):
    """Xoay quanh trục n đi qua p."""
    a = math.radians(do)
    K = np.array([[0, -n[2], n[1]], [n[2], 0, -n[0]], [-n[1], n[0], 0]])
    m = np.eye(4)
    m[:3, :3] = np.eye(3) + math.sin(a) * K + (1 - math.cos(a)) * K @ K
    return dich(p) @ m @ dich(-np.asarray(p, float))


# ------------------------------------------------------------------ động tác

VO = (30, -34)                  # cánh giơ, cánh hạ của các dáng có hai khung
VONG = (34, 2, -36, -8, 30, -34)


def dung(i, n):
    """Bay tại chỗ: chân buông, bụng nhún nhẹ."""
    a = math.tau * i / n
    return dict(canh=VONG[i % 6], chuc=-4 + 1.5 * math.sin(a), bung=8 + 4 * math.sin(a), rau=5 * math.sin(a), rau_lech=6 * math.cos(a),
                dui=-6 + 3 * math.sin(a), cang=10 + 5 * math.sin(a + 1))


def chay(i, n):
    """Lao đi: chúi đầu, bụng duỗi ra sau, chân khép."""
    a = math.tau * i / n
    return dict(canh=VONG[i % 6], canh_sau=10, chuc=17 + 1.5 * math.sin(a), dau=-12, bung=-10 + 3 * math.sin(a), rau=-18, dui=-22, cang=44 + 4 * math.sin(a),
                L2=(-8, -6), R2=(-8, -6))


def _hai(ds):
    """Mỗi dáng thành hai khung: cánh giơ, cánh hạ."""
    return [dict(d, canh=c) for d in ds for c in VO]


CAN = _hai([
    # lùi lại, dựng người lên, bụng gập dần về trước chìa ngòi
    dict(dy=0.03, dz=0.02, chuc=-14, dau=8, bung=22, rau=-8, dui=2, cang=6),
    dict(dy=0.07, dz=0.05, chuc=-28, dau=18, bung=48, rau=-14, dui=14, cang=0),
    dict(dy=0.09, dz=0.06, chuc=-36, dau=24, bung=66, rau=-20, dui=20, cang=-4),
    # lao tới, ngòi đi trước
    dict(dy=-0.10, dz=0.02, chuc=-34, dau=20, bung=78, rau=-28, dui=24, cang=-6, canh_sau=12),
    dict(dy=-0.20, dz=-0.05, chuc=-46, dau=26, bung=88, rau=-30, dui=30, cang=-10, canh_sau=16),
    # chích, ghì ngòi
    dict(dy=-0.24, dz=-0.13, chuc=-54, dau=30, bung=84, rau=-22, dui=26, cang=4),
    dict(dy=-0.23, dz=-0.15, chuc=-50, dau=26, bung=96, rau=-16, dui=20, cang=16),
    # rút ngòi, lùi lên
    dict(dy=-0.10, dz=-0.02, chuc=-26, dau=14, bung=40, rau=-6, dui=6, cang=12),
    dict(dy=-0.02, dz=0.01, chuc=-10, dau=4, bung=16, rau=0, dui=-2, cang=12),
])
TRUNG = _hai([
    dict(dy=0.08, dz=0.03, chuc=-30, lan=18, dau=-14, bung=30, rau=-40, dui=26, cang=-10),
    dict(dy=0.13, dz=-0.03, chuc=-14, lan=-14, dau=-6, bung=18, rau=-26, dui=10, cang=20),
    dict(dy=0.06, dz=-0.02, chuc=-6, lan=-6, dau=0, bung=10, rau=-10, dui=0, cang=14),
])
# chết: cánh khựng lại, lộn ngửa rơi xuống, sáu chân co quắp
CHET = [
    dict(dy=0.06, dz=0.03, chuc=-26, lan=24, dau=-16, bung=34, rau=-40, canh=44, dui=24, cang=-8),
    dict(dy=0.08, dz=-0.06, chuc=-20, lan=74, dau=-10, bung=40, rau=-24, canh=20, canh_sau=20, dui=16, cang=30),
    dict(dy=0.08, dz=-0.22, chuc=-10, lan=132, dau=4, bung=50, rau=-6, canh=-6, canh_sau=26, dui=10, cang=60),
    dict(dy=0.07, dz=-0.40, chuc=0, lan=176, dau=12, bung=58, rau=10, canh=-22, canh_sau=18, dui=6, cang=84),
    dict(dy=0.07, dz=-0.36, chuc=2, lan=186, dau=6, bung=44, rau=0, canh=-10, canh_sau=20, dui=12, cang=66),
    dict(dy=0.07, dz=-0.415, chuc=0, lan=180, dau=14, bung=62, rau=14, canh=-24, canh_sau=20, dui=4, cang=92),
    dict(dy=0.07, dz=-0.415, chuc=0, lan=180, dau=14, bung=56, rau=14, canh=-24, canh_sau=22, dui=2, cang=98),
]
DONG = dict(dung=(dung, 6), chay=(chay, 6), can=(CAN, len(CAN)), trung=(TRUNG, len(TRUNG)), chet=(CHET, len(CHET)))


def mau(parts, pixel):
    """Vằn vàng rực hơn, ngòi tím rõ; vỏ đen nâng lên một chút cho khỏi thành mảng đặc. Râu, gân cánh mảnh hơn một điểm vẽ
    nên làm mập ra, không thì đứt thành từng chấm."""
    if not pixel:
        return
    for p in parts:
        ob, ten = p["ob"], p["ob"].name.split(".")[0]
        if ten in ("Ham", "Noc"):
            V = np.asarray(p["V"], float)
            m = (V[:, 1] < -0.183) & (V[:, 2] > 0.53) if ten == "Ham" else np.ones(len(V), bool)
            N = np.empty(len(V) * 3, np.float32)
            ob.data.vertex_normals.foreach_get("vector", N)
            p["V"] = V + N.reshape(-1, 3) * (m * (0.0075 if ten == "Ham" else 0.004))[:, None]
        at = ob.data.attributes["Col"].data
        c = np.empty(len(at) * 4, np.float32)
        at.foreach_get("color", c)
        c = c.reshape(-1, 4)
        if ten == "Noc":
            c[:, :3] = mix(c[:, :3], col("#a24dff"), np.full(len(c), 0.6))
            g = ob.data.attributes["Glow"].data
            v = np.empty(len(g), np.float32)
            g.foreach_get("value", v)
            g.foreach_set("value", v * 0.12)
        elif ten == "Gan":
            c[:, :3] = mix(c[:, :3], col("#8a6236"), np.full(len(c), 0.5))
        elif ten in ("Bung", "Dau", "Nguc", "Long", "Chan"):
            v = c[:, :3].max(1)
            c[:, :3] = np.where((v > 0.12)[:, None], c[:, :3] * [1.15, 1.2, 0.7], c[:, :3] * 1.3 + 0.004)
        c[:, :3] = np.clip(c[:, :3], 0, 1)
        at.foreach_set("color", c.ravel())
