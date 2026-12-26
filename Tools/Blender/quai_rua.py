"""Bộ xương và động tác của Hồ Quy (model dựng trong quai_loai.ho_quy), dùng bởi quai_dong.py.

Mai và thân là một khối; cổ hai khúc co giãn được, mỏ dưới há ra; bốn chân trụ; đuôi rắn là một dãy khúc chạy dọc đường cong
(lớp Duong của quai_ran.py). Trong một dáng:
  TL, TR, SL, SR = (ra, dy, dz, ban)   bàn chân trước, sau: ra ngoài, về phía đuôi, nhấc lên, mũi chân chúc xuống (độ)
  vuon, cao, sang                      đầu vươn ra trước, lên cao, lệch sang bên (mét); dau, ngang, ha: đầu gật, quay, há mỏ (độ)
  duoi                                 đường cong của đuôi từ gốc tới đầu rắn (mặc định như bản vẽ, ve: đưa sang bên)
  rut                                  1 là đầu, chân, đuôi thụt hết vào mai; rut_dau riêng cho đầu
"""
import math

import numpy as np

from quai_kit import ap, col, dich, gan_nhat, gian, mix, phong_to, rot, smooth, xoay
from quai_ran import Duong, sua_mau

DUOI = [(0, 0.85, 0.45), (0.05, 1.08, 0.36), (0.16, 1.28, 0.24), (0.2, 1.5, 0.28), (0.08, 1.62, 0.5), (0.0, 1.56, 0.74), (0.0, 1.62, 0.9), (0, 1.72, 0.94)]
KHUC = 16
RAN = Duong(DUOI, KHUC, [0.13, 0.105, 0.085, 0.074, 0.064, 0.054, 0.047, 0.04])
XUONG = ["than", "sen", "co0", "co1", "dau", "mom", "matL", "matR", "dauran", "matrL", "matrR"] + [k + c + s for k in ("dui", "ban") for c in "TS" for s in "LR"] + [f"d{i}" for i in range(KHUC)]
X = {n: i for i, n in enumerate(XUONG)}
N0, N1, N2, HAM = np.array([0, -0.60, 0.52]), np.array([0, -0.98, 0.63]), np.array([0, -1.15, 0.765]), np.array([0, -1.26, 0.755])
MAT, GAY_RAN, MAT_RAN = np.array([0.078, -1.272, 0.832]), np.array([0, 1.72, 0.94]), np.array([0.038, 1.798, 0.958])
HANG = {"T": np.array([0.42, -0.47, 0.5]), "S": np.array([0.42, 0.53, 0.5])}
CO_CHAN = {"T": np.array([0.66, -0.67, 0.14]), "S": np.array([0.66, 0.74, 0.14])}
BO = [([(0, -0.55, 0.47), (0, 0.65, 0.47)], [0.36, 0.36]),
      ([(0, -0.62, 0.52), (0, -0.85, 0.55), (0, -1.0, 0.645)], [0.18, 0.165, 0.137]),
      ([(0, -1.02, 0.66), (0, -1.16, 0.77)], [0.133, 0.12]),
      ([(0.50, -0.50, 0.45), (0.62, -0.55, 0.36), (0.655, -0.645, 0.17)], [0.16, 0.165, 0.135]),
      ([(0.665, -0.67, 0.09), (0.665, -0.70, 0.02)], [0.135, 0.15]),
      ([(0.50, 0.56, 0.45), (0.62, 0.62, 0.36), (0.655, 0.715, 0.17)], [0.16, 0.165, 0.135]),
      ([(0.665, 0.74, 0.09), (0.665, 0.71, 0.02)], [0.135, 0.15])]
TRONG_MAI = [(0, 0.60, 0.56), (0.22, 0.45, 0.56), (0.24, 0.18, 0.56), (0.0, 0.08, 0.56), (-0.24, 0.2, 0.56), (-0.2, 0.42, 0.56), (-0.05, 0.5, 0.56)]


def trong_so(P, name):
    P = np.asarray(P, float)
    x, y, z = P.T
    W = np.zeros((len(P), len(XUONG)))
    trai = x >= 0

    def hai(ten, m):
        W[m & trai, X[ten + "L"]] = 1
        W[m & ~trai, X[ten + "R"]] = 1

    if name == "Mat":
        hai("mat", y < 0)
        hai("matr", y > 0)
    elif name == "Dau":
        k = smooth(-1.08, -1.16, y)
        W[:, X["dau"]], W[:, X["co1"]] = k, 1 - k
    elif name == "Mo":
        k = smooth(0.762, 0.748, z) * smooth(-1.25, -1.30, y)
        W[:, X["mom"]], W[:, X["dau"]] = k, 1 - k
    elif name == "Duoi":
        W[:, X["d0"]:] = RAN.nang(P)
    elif name == "DauRan":
        W[:, X["dauran"]] = 1
    elif name == "Mong":
        hai("banT", y < 0)
        hai("banS", y > 0)
    elif name in ("LaSen", "HoaSen"):
        k = smooth(1.05, 1.3, z)
        W[:, X["sen"]], W[:, X["than"]] = k, 1 - k
    elif name == "Than":
        G = gan_nhat(P * np.where(trai, 1, -1)[:, None] ** np.array([1, 0, 0]), BO, 0.03)
        W[:, X["than"]], W[:, X["co0"]], W[:, X["co1"]] = G[:, 0], G[:, 1], G[:, 2]
        for s, m in (("L", trai), ("R", ~trai)):
            for j, k in enumerate(("duiT", "banT", "duiS", "banS")):
                W[m, X[k + s]] = G[m, j + 3]
    else:                                                   # mai, đá, cỏ
        W[:, X["than"]] = 1
    return W


def xuong_rua(p):
    """Ma trận từng xương cho dáng p."""
    g = lambda k, m=0.0: p.get(k, m)                        # noqa: E731
    px, rut = bool(p.get("pixel")), g("rut")
    rd = g("rut_dau", rut)
    quay = xoay((0, 0, 0), 0, 0, g("quay"))
    goc = quay @ dich((g("dx"), g("dy"), g("dz"))) @ xoay((0, g("tam_y"), g("tam_z", 0.45)), g("chuc"), g("lan"))
    B = {"than": goc, "sen": goc @ xoay((0, 0.22, 1.0), g("sen"), g("sen_ngang")) @ phong_to((0, 0.22, 1.05), 1.12 if px else 1)}
    # đầu trong hệ thân
    lech = np.array([g("sang"), -g("vuon"), g("cao")])
    n1, n2 = N1 + lech * 0.45, N2 + lech
    n1, n2 = n1 * (1 - rd) + np.array([0, -0.50, 0.56]) * rd, n2 * (1 - rd) + np.array([0, -0.56, 0.56]) * rd
    B["co0"] = goc @ gian(N0, N1, N0, n1, 1.08 if px else 1)
    B["co1"] = goc @ gian(N1, N2, n1, n2, 1.08 if px else 1)
    B["dau"] = goc @ dich(n2) @ xoay((0, 0, 0), g("dau"), g("nghieng"), g("ngang")) @ dich(-N2) @ phong_to(N2, (1.28 if px else 1) * (1 - 0.35 * rd))
    B["mom"] = B["dau"] @ xoay(HAM, g("ha"))
    tha = bool(p.get("tha"))
    for c in "TS":
        for s, m in (("L", 1), ("R", -1)):
            f = np.array([m, 1, 1])
            ra, dy, dz, ban = p.get(c + s, (0, 0, 0, 0))
            h, b = HANG[c] * f, CO_CHAN[c] * f
            M = np.eye(4)
            M[:3, :3] = rot(ban)
            chan = (goc if tha else quay) @ dich(b + [ra * m, dy, dz]) @ M @ dich(-b)
            if rut:
                chan = chan * (1 - rut) + (goc @ dich((0.30 * m, 0.42 if c == "S" else -0.36, 0.56)) @ phong_to((0, 0, 0), 0.42) @ dich(-b)) * rut
            B["dui" + c + s] = gian(h, b, ap(goc, h), ap(chan, b), 1 - 0.55 * rut)
            B["ban" + c + s] = chan
    # đuôi rắn
    D = np.array(g("duoi", DUOI), float)
    u = np.linspace(0, 1, len(D))[:, None]
    D = D + np.array([g("ve"), 0, 0]) * u ** 1.5 + np.array([0, 0, g("duoi_len")]) * u ** 1.2
    if rut:
        T = np.array([np.interp(np.linspace(0, 1, len(D)), np.linspace(0, 1, len(TRONG_MAI)), np.array(TRONG_MAI)[:, k]) for k in range(3)]).T
        D = D * (1 - rut) + T * rut
    K = RAN.xuong(RAN.keo(D))
    K = goc @ K
    r = K[-1].copy()
    r[:3, :3] = r[:3, :3] / np.linalg.norm(r[:3, :3], axis=0)
    r[:3, 3] += ap(K[-1], GAY_RAN) - ap(r, GAY_RAN)
    B["dauran"] = r @ xoay(GAY_RAN, g("dau_ran"), 0, g("ran_ngang")) @ phong_to(GAY_RAN, (1.5 if px else 1) * (1 - 0.4 * rut))
    for s, m in (("L", 1), ("R", -1)):
        B["mat" + s] = B["dau"] @ phong_to(MAT * [m, 1, 1], 1.35 if px else 1)
        B["matr" + s] = B["dauran"] @ phong_to(MAT_RAN * [m, 1, 1], 1.5 if px else 1)
    return np.concatenate([np.stack([B[n] for n in XUONG[:-KHUC]]), K])


# ------------------------------------------------------------------ động tác

THU = dict(rut=1, dz=-0.375)                                # thụt hết vào mai, mai úp sát đất
CONG = [(0, 0.85, 0.47), (0.10, 1.10, 0.52), (0.20, 1.26, 0.70), (0.10, 1.28, 0.95), (-0.05, 1.12, 1.12), (-0.02, 1.02, 1.30), (0.0, 1.12, 1.42), (0, 1.24, 1.43)]
VUT = [(0, 0.85, 0.46), (0.0, 1.12, 0.50), (0.0, 1.40, 0.56), (0.0, 1.68, 0.55), (0.0, 1.95, 0.48), (0.0, 2.20, 0.40), (0.0, 2.42, 0.34), (0, 2.58, 0.32)]
RU = [(0, 0.85, 0.44), (0.08, 1.05, 0.40), (0.22, 1.25, 0.40), (0.42, 1.42, 0.40), (0.62, 1.46, 0.40), (0.80, 1.38, 0.40), (0.92, 1.24, 0.40), (1.0, 1.10, 0.40)]


def _tron(a, b, t):
    return [tuple(np.array(u) * (1 - t) + np.array(v) * t) for u, v in zip(a, b)]


def cay(i, n):
    """Giả làm tảng đá rêu có sen mọc bên hồ; khung cuối mỏ ló ra nhìn một thoáng."""
    return dict(THU, sen=(0, 2.5, 0)[i], sen_ngang=(0, 3, -2)[i], rut_dau=(1, 1, 0.42)[i], dz=(-0.375, -0.375, -0.355)[i], cao=-0.05)


THUC = [
    dict(THU, lan=2.5, sen_ngang=6),
    dict(THU, lan=-2.5, sen_ngang=-7, dz=-0.36),
    dict(rut=0.72, rut_dau=0.6, dz=-0.24, chuc=-2, sen=5),
    dict(rut=0.30, rut_dau=0.3, dz=-0.10, chuc=3, sen=-6),
    dict(dz=0.01, chuc=-1, vuon=0.02, sen=4, duoi_len=0.05),
    dict(dz=0.0, chuc=-5, tam_y=0.7, vuon=0.05, cao=0.22, dau=-20, ha=30, sen=-5, duoi_len=0.16, dau_ran=-8),
]


def dung(i, n):
    """Đứng thở nặng, đầu đưa nhẹ, đuôi rắn lắc lư canh phía sau."""
    a = math.tau * i / n
    return dict(dz=0.008 * math.sin(a), vuon=0.02 * math.sin(a), cao=0.02 * math.sin(a - 0.7), ngang=5 * math.sin(a), ve=0.13 * math.sin(a + 0.5), duoi_len=0.05 * math.cos(a),
                ran_ngang=-14 * math.cos(a), sen_ngang=2.5 * math.sin(a), sen=2 * math.cos(a))


def di(i, n):
    """Bước nặng nề: lần lượt từng chân, ba chân kia đỡ mai; mai lắc theo."""
    t = i / n
    a = math.tau * t
    p = dict(dz=-0.012 + 0.012 * math.cos(2 * a), lan=2.6 * math.sin(a), chuc=1.2 * math.sin(2 * a + 0.8), vuon=0.05 * math.sin(2 * a), cao=0.03 * math.cos(2 * a), dau=4 * math.sin(2 * a),
             ngang=4 * math.sin(a), ve=0.16 * math.sin(a), ran_ngang=-10 * math.sin(a), sen_ngang=-4 * math.sin(a), sen=3 * math.sin(2 * a))
    for k, o in (("SL", 0.0), ("TL", 0.25), ("SR", 0.5), ("TR", 0.75)):
        q, duty, dai = (t - o) % 1, 0.70, 0.35
        if q < duty:
            p[k] = (0, dai * (q / duty - 0.5), 0, 0)
        else:
            e = (q - duty) / (1 - duty)
            p[k] = (0.02, dai * (0.5 - e * e * (3 - 2 * e)), 0.10 * math.sin(math.pi * e), 22 * (1 - e) - 6 * e)
    return p


CAN = [
    # rụt cổ, há mỏ
    dict(dy=0.03, dz=-0.02, vuon=-0.16, cao=0.03, ha=10, dau=2, duoi_len=0.04),
    dict(dy=0.06, dz=-0.035, chuc=-1.5, vuon=-0.25, cao=0.05, ha=22, dau=4, duoi_len=0.06),
    dict(dy=0.07, dz=-0.04, chuc=-2, vuon=-0.28, cao=0.05, ha=30, dau=5, duoi_len=0.07),
    # vươn ra mổ
    dict(dy=-0.04, dz=-0.02, chuc=2, vuon=0.22, cao=-0.05, ha=34, dau=6),
    dict(dy=-0.10, dz=-0.03, chuc=4, vuon=0.48, cao=-0.20, ha=30, dau=14),
    dict(dy=-0.11, dz=-0.04, chuc=5, vuon=0.52, cao=-0.30, ha=0, dau=22),
    dict(dy=-0.08, dz=-0.03, chuc=3, vuon=0.40, cao=-0.24, ha=2, dau=16, ngang=14, nghieng=10),
    dict(dy=-0.02, dz=-0.01, chuc=1, vuon=0.14, cao=-0.06, ha=4, dau=6),
]
PHUN = [
    # chồm hai chân trước lên
    dict(chuc=-7, tam_y=0.72, tam_z=0.3, dz=-0.02, vuon=-0.05, cao=0.05, ha=8, TL=(0, 0.02, 0.10, 14), TR=(0, 0.02, 0.10, 14), duoi_len=-0.04),
    dict(chuc=-17, tam_y=0.72, tam_z=0.3, dz=-0.03, vuon=-0.08, cao=0.10, ha=20, dau=10, TL=(0.02, 0.0, 0.42, 26), TR=(0.02, 0.0, 0.42, 26), SL=(0, 0.02, 0, 0), SR=(0, 0.02, 0, 0), duoi_len=-0.10, sen=8),
    dict(chuc=-24, tam_y=0.72, tam_z=0.3, dz=-0.03, vuon=-0.08, cao=0.12, ha=32, dau=14, TL=(0.03, -0.02, 0.62, 34), TR=(0.03, -0.02, 0.62, 34), SL=(0, 0.02, 0, 0), SR=(0, 0.02, 0, 0), duoi_len=-0.14, sen=10),
    # giậm xuống
    dict(chuc=5, dz=-0.10, vuon=0.06, cao=-0.10, ha=8, dau=10, TL=(0.06, -0.04, 0, 0), TR=(0.06, -0.04, 0, 0), duoi_len=0.22, sen=-14),
    dict(chuc=2.5, dz=-0.06, vuon=0.04, cao=-0.05, ha=4, dau=6, TL=(0.05, -0.04, 0, 0), TR=(0.05, -0.04, 0, 0), duoi_len=0.10, sen=5),
]
QUAT = [
    # đuôi cuộn lên quá mai rồi quật thẳng ra sau
    dict(duoi=_tron(DUOI, CONG, 0.6), dy=-0.02, ngang=16, dau_ran=6),
    dict(duoi=CONG, dy=-0.04, chuc=-1, ngang=22, dau_ran=10),
    dict(duoi=_tron(CONG, VUT, 0.62), dy=0.02, chuc=-2, ngang=18, dau_ran=-10),
    dict(duoi=VUT, dy=0.06, chuc=-3, ngang=14, dau_ran=6),
    dict(duoi=_tron(VUT, DUOI, 0.55), dy=0.02, ngang=8),
]
THUT = [
    dict(rut=0.25, rut_dau=0.35, dz=-0.08, chuc=1, sen=3),
    dict(rut=0.65, rut_dau=0.75, dz=-0.22, sen=-4),
    dict(THU, dz=-0.36, sen=2),
]


def mai(i, n):
    """Xoay tròn trong mai: nửa ô hướng mỗi khung, game đổi hướng liên tục là thấy quay."""
    return dict(THU, dz=-0.35 + 0.012 * (i % 2), quay=22.5 * i, sen=-7, lan=(1.5, -1.5)[i % 2])


TRUNG = [
    dict(dy=0.05, dz=-0.03, chuc=-3, lan=2.5, vuon=-0.22, cao=0.08, sang=0.10, ha=26, dau=-14, ngang=24, nghieng=-14, ve=-0.22, duoi_len=0.12, sen=9),
    dict(dy=0.06, dz=-0.05, chuc=1, lan=1.5, vuon=-0.16, cao=0.0, sang=0.08, ha=14, dau=4, ngang=16, nghieng=-8, ve=-0.12, sen=-6),
    dict(dy=0.03, dz=-0.02, lan=0.5, vuon=-0.06, sang=0.03, ha=5, dau=3, ngang=6, sen=3),
]
CHET = [
    dict(dy=0.04, dz=-0.04, chuc=-5, lan=-3, tam_y=0.7, vuon=-0.05, cao=0.24, ha=36, dau=-26, ngang=-12, duoi_len=0.2, ve=0.2, sen=9),
    dict(dz=-0.16, chuc=5, lan=5, vuon=0.04, cao=0.05, ha=26, dau=0, ngang=-16, TL=(0.10, -0.08, 0, 0), TR=(0.05, -0.02, 0, 0), SL=(0.05, 0.04, 0, 0), SR=(0.03, 0.02, 0, 0), duoi=_tron(DUOI, RU, 0.3), sen=-10),
    dict(dz=-0.335, chuc=2, lan=3, vuon=0.12, cao=-0.10, sang=-0.12, ha=18, dau=14, ngang=-22, TL=(0.20, -0.16, 0, 0), TR=(0.14, -0.10, 0, 0), SL=(0.15, 0.10, 0, 0), SR=(0.12, 0.08, 0, 0), duoi=_tron(DUOI, RU, 0.7), sen=12),
    dict(dz=-0.355, chuc=1, lan=1, vuon=0.18, cao=-0.27, sang=-0.20, ha=14, dau=20, ngang=-26, nghieng=-24, TL=(0.23, -0.18, 0, 0), TR=(0.17, -0.12, 0, 0), SL=(0.18, 0.12, 0, 0), SR=(0.15, 0.10, 0, 0),
         duoi=RU, sen=-5),
    dict(dz=-0.365, chuc=1, lan=1, vuon=0.18, cao=-0.30, sang=-0.21, ha=11, dau=22, ngang=-26, nghieng=-30, TL=(0.24, -0.18, 0, 0), TR=(0.18, -0.12, 0, 0), SL=(0.19, 0.12, 0, 0), SR=(0.16, 0.10, 0, 0),
         duoi=RU, sen=2),
]
DONG = dict(cay=(cay, 3), thuc=(THUC, len(THUC)), dung=(dung, 6), di=(di, 8), can=(CAN, len(CAN)), phun=(PHUN, len(PHUN)), quat=(QUAT, len(QUAT)), thut=(THUT, len(THUT)), mai=(mai, 2),
            trung=(TRUNG, len(TRUNG)), chet=(CHET, len(CHET)))
MOT = ("cay", "thuc")                               # chỉ có hướng 0


def mau(parts, pixel):
    """Mai nâu đậm viền vân rõ, rêu xanh tươi, sen hồng nổi hẳn lên; da và mỏ sáng hơn mai để thấy đầu, chân."""
    if not pixel:
        return
    for p in parts:
        ob, ten = p["ob"], p["ob"].name.split(".")[0]
        if ten == "Mai":
            sua_mau(ob, lambda c: np.clip(c * np.array([1.3, 1.25, 1.0], np.float32), 0, 1), 0.03)
        elif ten in ("Than", "Dau", "Duoi", "DauRan"):
            sua_mau(ob, lambda c: np.clip(c * np.array([1.05, 1.35, 1.15], np.float32) * 1.15, 0, 1), 0.06)
        elif ten == "HoaSen":
            sua_mau(ob, lambda c: mix(c, col("#ff9cc4"), np.full(len(c), 0.5)), 0.35)
        elif ten == "LaSen":
            sua_mau(ob, lambda c: mix(c, col("#5fc04a"), np.full(len(c), 0.4)), 0.12)
        elif ten == "Mo":
            sua_mau(ob, lambda c: np.clip(c * 1.3, 0, 1), 0.10)
