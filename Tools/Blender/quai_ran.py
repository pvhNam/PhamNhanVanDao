"""Bộ xương và động tác của Dược Xà (model dựng trong quai_loai.duoc_xa), dùng bởi quai_dong.py.

Thân rắn không có khớp cố định: xương là một dãy khúc ngắn chạy dọc đường tim thân (lớp Duong). Mỗi dáng chỉ khai báo một đường
cong mới từ đầu về đuôi, mọi khúc trượt theo đường đó. Đuôi rắn của Hồ Quy (quai_rua.py) cũng dùng lớp này.

Khoá của một dáng: duong (các điểm từ đầu về đuôi, thừa thì cắt bớt ở đuôi), lat (thân lật bụng lên bao nhiêu độ, ở đầu), dau,
ngang, nghieng (đầu gật, quay, nghiêng), canh (cánh lá xếp 0, xoè 1), luoi (thè lưỡi hay không), dai (thân co ngắn lại).
"""
import math

import numpy as np

from quai_kit import ap, col, dich, mix, phong_to, rot, smooth, spline, unit, xoay


def _quay_quanh(U, T, goc):
    """Xoay từng véc-tơ U quanh T tương ứng một góc (độ)."""
    a = np.radians(goc)[:, None]
    return U * np.cos(a) + np.cross(T, U) * np.sin(a)


class Duong:
    """Dãy khúc xương chạy dọc một đường cong, từ đuôi (hay gốc) tới đầu."""

    def __init__(self, goc, n, ban_kinh, ngua=True):
        self.n, self.ngua = n, ngua
        P = spline(goc, 1200)
        s = self._dai(P)
        self.L = s[-1]
        self.s = np.linspace(0, self.L, n)
        self.r = np.maximum(spline(ban_kinh, 1200)[:, 0], 0.001)
        self.r_khuc = np.interp(self.s, s, self.r)
        self.tim, self.s_tim = P[::4], s[::4]
        self.r_tim = self.r[::4]
        self.nguoc = np.linalg.inv(self._khung(self._chia(P, s, self.s)))

    @staticmethod
    def _dai(P):
        return np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])

    @staticmethod
    def _chia(P, s, o):
        return np.stack([np.interp(o, s, P[:, k]) for k in range(3)], 1)

    def _khung(self, P, lat=0.0):
        """Hệ trục ở từng khúc: lưng giữ liền mạch từ đuôi lên, rồi xoay dần cho đầu nằm ngang (lưng hướng lên)."""
        T = unit(np.gradient(P, axis=0))
        U = np.empty_like(T)
        U[0] = unit(np.array([0, 0, 1.0]) - T[0] * T[0][2])
        for i in range(1, len(P)):
            U[i] = unit(U[i - 1] - T[i] * (U[i - 1] @ T[i]))
        u = np.linspace(0, 1, len(P))
        if self.ngua:
            e = unit(np.array([0, 0.0, 1.0]) - T[-1] * T[-1][2])
            g = math.degrees(math.atan2(np.cross(U[-1], e) @ T[-1], U[-1] @ e))
            U = _quay_quanh(U, T, g * smooth(0.5, 1.0, u))
        U = _quay_quanh(U, T, lat * u)
        M = np.tile(np.eye(4), (len(P), 1, 1))
        M[:, :3, 0], M[:, :3, 1], M[:, :3, 2], M[:, :3, 3] = np.cross(T, U), T, U, P
        return M

    def cat_dau(self, tu_dau, dai=1.0):
        """Đường mới khai báo từ đầu về đuôi: lấy đúng chiều dài thân tính từ đầu. Khúc nằm trên đất thì hạ cho bụng chạm đất."""
        P = spline(tu_dau, 1200)
        s = self._dai(P)
        L = self.L * dai
        if s[-1] < L:
            P = np.vstack([P, P[-1] + unit(P[-1] - P[-4]) * (L - s[-1])])
            s = self._dai(P)
        X = self._chia(P, s, (L - self.s * dai)[::-1])[::-1].copy()
        thap = X[:, 2] < 0.095
        X[thap, 2] = np.minimum(X[thap, 2], self.r_khuc[thap] + 0.004)
        return X

    def keo(self, tu_goc):
        """Đường mới khai báo từ gốc tới đầu: chia đều, dài ngắn khác đi thì khúc xương giãn hay co theo."""
        P = spline(tu_goc, 1200)
        s = self._dai(P)
        return self._chia(P, s, self.s / self.L * s[-1])

    def xuong(self, X, lat=0.0):
        """Ma trận từng khúc cho đường X (n điểm). Khúc giãn ra hay co lại thì kéo hình theo dọc thân."""
        M = self._khung(X, lat)
        g = np.linalg.norm(np.gradient(X, axis=0), axis=1) / (self.L / (self.n - 1))
        M = M.copy()
        M[:, :3, 1] *= g[:, None]
        return M @ self.nguoc

    def nang(self, P):
        """Trọng số từng điểm theo chỗ gần nhất trên đường tim (tính theo bề dày thân, để hai khúc nằm sát nhau không dính)."""
        P = np.asarray(P, float)
        o = np.empty(len(P))
        for a in range(0, len(P), 20000):
            q = P[a:a + 20000]
            d = np.linalg.norm(q[:, None] - self.tim[None], axis=-1) - self.r_tim[None]
            o[a:a + 20000] = self.s_tim[np.argmin(d, 1)]
        return self.nang_o(o)

    def nang_o(self, o):
        t = np.clip(o / self.L * (self.n - 1), 0, self.n - 1 - 1e-6)
        i = t.astype(int)
        W = np.zeros((len(t), self.n))
        k = np.arange(len(t))
        W[k, i], W[k, i + 1] = 1 - (t - i), t - i
        return W


# ------------------------------------------------------------------ Dược Xà

GOC = [(0.62, 0.62, 0.012), (0.36, 0.72, 0.022), (0.02, 0.6, 0.04), (-0.12, 0.42, 0.055), (0.05, 0.28, 0.065), (0.32, 0.24, 0.07), (0.44, 0.05, 0.072), (0.26, -0.12, 0.074),
       (-0.05, -0.1, 0.074), (-0.32, -0.02, 0.074), (-0.4, 0.16, 0.074), (-0.22, 0.27, 0.105), (-0.02, 0.16, 0.21), (0.03, 0.02, 0.36), (0.0, -0.06, 0.52), (0, -0.12, 0.66), (0, -0.22, 0.755), (0, -0.31, 0.77)]
BAN_KINH = [0.004, 0.018, 0.034, 0.047, 0.056, 0.063, 0.067, 0.069, 0.07, 0.07, 0.069, 0.067, 0.064, 0.06, 0.056, 0.05, 0.043, 0.037]
KHUC = 56
THAN = Duong(GOC, KHUC, BAN_KINH)
RIENG = ["dau", "luoi", "matL", "matR", "canh0L", "canh0R", "canh1L", "canh1R"]
XUONG = [f"k{i}" for i in range(KHUC)] + RIENG
X = {n: i for i, n in enumerate(XUONG)}
GAY = np.array([0, -0.31, 0.77])                    # chỗ đầu nối cổ
MAT = np.array([0.0375, -0.4055, 0.7865])
CANH = (np.array([0.045, -0.075, 0.60]), np.array([0.045, -0.035, 0.49]))
NAM, MAM = (0.3, 0.36, 0.45, 0.52, 0.545, 0.62, 0.69), (0.25, 0.33, 0.41, 0.49, 0.57, 0.65)     # chỗ mọc nấm, mầm (theo quai_loai)


def _s_cua(k):
    """Chỗ thứ k (0 tới 1, theo số điểm khai báo) cách đuôi bao nhiêu mét."""
    P = spline(GOC, 1499)
    return Duong._dai(P)[int(k * 1500)], P[int(k * 1500)]


S_CANH = [float(np.interp(np.argmin(np.linalg.norm(spline(GOC, 1200) - c * [0, 1, 1], axis=1)), np.arange(1201), Duong._dai(spline(GOC, 1200)))) for c in CANH]


def trong_so(P, name):
    P = np.asarray(P, float)
    W = np.zeros((len(P), len(XUONG)))
    trai = P[:, 0] >= 0
    if name in ("Dau", "Nanh", "Luoi"):
        W[:, X["luoi" if name == "Luoi" else "dau"]] = 1
        if name == "Dau":                           # gáy nối liền với cổ
            w = smooth(-0.27, -0.33, P[:, 1])
            W *= w[:, None]
            W[:, X[f"k{KHUC - 1}"]] = 1 - w
    elif name == "Mat":
        W[trai, X["matL"]] = 1
        W[~trai, X["matR"]] = 1
    elif name in ("Canh", "GanCanh"):
        # hai cặp cánh gốc cao thấp khác nhau, lá cao nhất của cặp dưới vẫn thấp hơn tia nối hai gốc
        goc = [np.linalg.norm(np.abs(P) * [1, 0, 1] + P * [0, 1, 0] - c, axis=1) for c in CANH]
        doc = P[:, 2] - (0.545 + 0.42 * (np.abs(P[:, 0]) - 0.045))
        tren = np.where(np.minimum(*goc) < 0.05, goc[0] < goc[1], doc > 0)
        for j in (0, 1):
            for s, m in (("L", trai), ("R", ~trai)):
                W[(tren if j == 0 else ~tren) & m, X[f"canh{j}{s}"]] = 1
    elif name in ("LinhChi", "Mam"):                # cứng theo chỗ mọc
        cho = [_s_cua(k) for k in (NAM if name == "LinhChi" else MAM)]
        o = np.array([c[0] for c in cho])[np.argmin(np.stack([np.linalg.norm(P - c[1], axis=1) for c in cho]), 0)]
        W[:, :KHUC] = THAN.nang_o(o)
    else:
        W[:, :KHUC] = THAN.nang(P)
    return W


def xuong_ran(p):
    """Ma trận từng xương cho dáng p."""
    g = lambda k, m=0.0: p.get(k, m)                        # noqa: E731
    px = bool(p.get("pixel"))
    K = THAN.xuong(THAN.cat_dau(p["duong"], g("dai", 1.0)), g("lat"))
    B = {}
    dau = K[-1].copy()
    dau[:3, :3] = dau[:3, :3] / np.linalg.norm(dau[:3, :3], axis=0)
    dau[:3, 3] += ap(K[-1], GAY) - ap(dau, GAY)
    B["dau"] = dau @ xoay(GAY, g("dau"), g("nghieng"), g("ngang")) @ phong_to(GAY, 1.42 if px else 1)
    B["luoi"] = B["dau"] @ phong_to((0, -0.47, 0.75), (1.5 if px else 1) if g("luoi") else 0.001)
    xoe = g("canh")
    for s, m in (("L", 1), ("R", -1)):
        B["mat" + s] = B["dau"] @ phong_to(MAT * [m, 1, 1], 1.7 if px else 1)
        for j in (0, 1):
            c = CANH[j] * [m, 1, 1]
            t = S_CANH[j] / THAN.L * (KHUC - 1)
            i = int(t)
            M = K[i] * (1 - t + i) + K[i + 1] * (t - i)
            B[f"canh{j}{s}"] = M @ xoay(c, 0, m * (82 - 82 * xoe) * (1 if j == 0 else 0.9), 0) @ phong_to(c, (0.72 + 0.4 * min(xoe, 1)) * (1.12 if px else 1))
    return np.concatenate([K, np.stack([B[n] for n in RIENG])])


# ------------------------------------------------------------------ động tác

COI = [tuple(v) for v in GOC[:11]][::-1]            # phần cuộn trên đất, từ cổ về đuôi


def _ngoc(cao=1.0, sang=0.0, lui=0.0, chum=0.0):
    """Cuộn mình, ngóc đầu: cao là phần chiều cao so với bản vẽ, sang là đầu lệch ngang, lui là đầu rút về sau, chum là cổ cong chữ S."""
    r = []
    for i, (x, y, z) in enumerate(GOC[:10:-1]):             # từ đầu xuống chỗ rời mặt đất
        k = (z - 0.105) / 0.665
        r.append((x + sang * k ** 1.4, y + lui * k - chum * math.sin(math.pi * min(k * 1.05, 1)), 0.105 + (z - 0.105) * cao))
    return r + COI


def _luon(i, n, A, lam, cao, y0):
    """Trườn: thân đứng yên trên một vệt hình sin của mặt đất, cả con tiến dọc vệt đó (nên mỗi vòng tiến đúng một bước sóng)."""
    d = lam * i / n
    y = np.linspace(y0, y0 + 4.2, 90)
    bien = A * (0.35 + 0.65 * smooth(y0, y0 + 0.5, y)) * (1 - 0.35 * smooth(y0 + 1.2, y0 + 2.4, y))
    x = bien * np.sin(math.tau * (y - d) / lam)
    z = 0.074 + cao * smooth(y0 + 0.42, y0 + 0.02, y)
    return [tuple(v) for v in np.stack([x, y, z], 1)]


def cuon(i, n):
    """Cuộn tròn ngủ trong luống thuốc: thân xoáy hai vòng, đầu gối lên trên."""
    a = math.tau * i / n
    tho = 0.004 * math.sin(a)
    r = [(0.03, -0.27, 0.225 + tho), (0.05, -0.17, 0.22 + tho), (0.06, -0.04, 0.17), (0.0, 0.08, 0.10)]
    for k in range(26):
        t = k / 25
        g = math.radians(118 + 690 * t)
        q = 0.135 + 0.27 * t ** 0.8
        r.append((q * math.cos(g), 0.02 + q * 0.94 * math.sin(g), 0.074))
    return dict(duong=r, dau=8, ngang=6, canh=0.0, luoi=i == n - 1)


def dung(i, n):
    """Sẵn sàng đánh: đầu ngóc vừa, đung đưa."""
    a = math.tau * i / n
    return dict(duong=_ngoc(0.80 + 0.02 * math.sin(2 * a), 0.085 * math.sin(a), 0.03, 0.03), ngang=-10 * math.sin(a), canh=0.55 + 0.06 * math.sin(2 * a), luoi=i % 4 in (1, 2))


def ngong(i, n):
    """Doạ: ngóc thật cao, bốn cánh lá xoè hết, rung bần bật."""
    a = math.tau * i / n
    return dict(duong=_ngoc(1.06 + 0.02 * math.sin(a), 0.05 * math.sin(a), 0.05, 0.02), dau=6, ngang=-6 * math.sin(a), canh=(1.0, 1.14)[i % 2], luoi=i % 3 != 0)


def di(i, n):
    return dict(duong=_luon(i, n, 0.235, 0.80, 0.15, -0.95), dai=0.80, canh=0.12, luoi=i % 4 == 1, ngang=0)


def chay(i, n):
    return dict(duong=_luon(i, n, 0.20, 0.96, 0.20, -1.05), dai=0.80, canh=0.3, luoi=False, ngang=0)


def _phong(dau_y, dau_z, sang=0.0):
    """Phóng tới: cổ duỗi thẳng ra trước, phần cuộn bị kéo theo."""
    k = (-dau_y - 0.30) / 0.75
    return [(sang, dau_y, dau_z), (sang * 0.8, dau_y + 0.13, dau_z + 0.02), (sang * 0.5, dau_y * 0.55, dau_z * 0.72 + 0.10), (0.01, dau_y * 0.25, 0.30 - 0.02 * k),
            (0.0, -0.02, 0.23), (-0.07, 0.15, 0.165), (-0.22, 0.27, 0.105)] + COI


CAN = [
    # rút cổ về, cong chữ S
    dict(duong=_ngoc(0.86, 0.0, 0.12, 0.05), dau=6, canh=0.8),
    dict(duong=_ngoc(0.80, 0.02, 0.24, 0.10), dau=10, canh=1.0),
    dict(duong=_ngoc(0.76, 0.03, 0.32, 0.14), dau=14, canh=1.14),
    # phóng
    dict(duong=_phong(-0.66, 0.50), dau=-10, canh=0.5),
    dict(duong=_phong(-1.02, 0.42), dau=-6, canh=0.2),
    # ngoạm, giằng
    dict(duong=_phong(-1.08, 0.30), dau=20, canh=0.3),
    dict(duong=_phong(-1.02, 0.27, 0.07), dau=20, ngang=-22, nghieng=14, canh=0.4),
    dict(duong=_phong(-0.96, 0.29, -0.07), dau=16, ngang=22, nghieng=-14, canh=0.4),
    # thu về
    dict(duong=_phong(-0.66, 0.42), dau=6, canh=0.4),
    dict(duong=_ngoc(0.72, 0.02, -0.04, 0.0), dau=4, canh=0.5),
]
TRUNG = [
    dict(duong=_ngoc(0.92, 0.20, 0.30, 0.02), dau=-22, ngang=24, nghieng=-22, canh=1.1),
    dict(duong=_ngoc(0.70, 0.24, 0.30, 0.08), dau=-6, ngang=16, nghieng=-14, canh=0.7),
    dict(duong=_ngoc(0.74, 0.10, 0.12, 0.04), dau=4, ngang=6, canh=0.5),
]


def _nga(dau, co, giua):
    """Đang đổ xuống: đầu, giữa cổ, chỗ cổ rời đất."""
    return [dau, tuple((np.array(dau) * 0.72 + np.array(co) * 0.28) + [0, 0, 0.015]), co, giua, (-0.10, 0.20, 0.11), (-0.26, 0.26, 0.08)] + COI


CHET = [
    dict(duong=_ngoc(1.08, 0.12, 0.24, 0.0), dau=-34, ngang=14, nghieng=-16, canh=1.1),
    dict(duong=_nga((0.40, -0.30, 0.52), (0.26, -0.10, 0.46), (0.06, 0.08, 0.27)), dau=-20, nghieng=20, canh=0.6, lat=30),
    dict(duong=_nga((0.62, -0.44, 0.20), (0.40, -0.26, 0.25), (0.12, 0.02, 0.18)), dau=10, nghieng=40, canh=0.3, lat=70),
    dict(duong=_nga((0.70, -0.46, 0.055), (0.46, -0.36, 0.085), (0.16, -0.06, 0.16)), dau=0, nghieng=40, canh=0.1, lat=110),
    dict(duong=_nga((0.70, -0.45, 0.085), (0.46, -0.36, 0.09), (0.16, -0.06, 0.155)), dau=-10, nghieng=42, canh=0.25, lat=120),
    dict(duong=_nga((0.70, -0.45, 0.050), (0.46, -0.36, 0.075), (0.16, -0.06, 0.15)), dau=0, nghieng=44, canh=0.05, lat=125, luoi=1),
]
DONG = dict(dung=(dung, 8), cuon=(cuon, 4), ngong=(ngong, 6), di=(di, 8), chay=(chay, 8), can=(CAN, len(CAN)), trung=(TRUNG, len(TRUNG)), chet=(CHET, len(CHET)))


def sua_mau(ob, f, sang=None):
    """Đổi màu từng điểm của một lưới: f(màu tuyến tính n x 3) trả về màu mới. sang: tự sáng bao nhiêu, cho mảng tối khỏi đen kịt."""
    at = ob.data.attributes["Col"].data
    c = np.empty(len(at) * 4, np.float32)
    at.foreach_get("color", c)
    c = c.reshape(-1, 4)
    c[:, :3] = f(c[:, :3])
    at.foreach_set("color", c.ravel())
    if sang is not None:
        g = ob.data.attributes["Glow"].data
        g.foreach_set("value", np.full(len(g), sang, np.float32))


def mau(parts, pixel):
    """Lưng xanh đậm, hông xanh non tươi lên cho khác màu cỏ quanh luống thuốc; cánh lá, linh chi rõ màu."""
    if not pixel:
        return
    for p in parts:
        ob, ten = p["ob"], p["ob"].name.split(".")[0]
        if ten == "Than":
            sua_mau(ob, lambda c: np.clip(c * np.array([1.0, 1.25, 1.1], np.float32) * 1.35, 0, 1), 0.05)
        elif ten == "Dau":
            sua_mau(ob, lambda c: np.clip(c * np.array([1.0, 1.25, 1.1], np.float32) * 1.3, 0, 1), 0.06)
        elif ten == "Canh":
            sua_mau(ob, lambda c: mix(c, col("#c9e86a"), np.full(len(c), 0.45)), 0.25)
        elif ten == "LinhChi":
            sua_mau(ob, lambda c: mix(c, col("#d8431f"), np.full(len(c), 0.45)), 0.15)
