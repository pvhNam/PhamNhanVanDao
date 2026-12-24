"""Các loài quái của thế giới mở: hình dáng (build) và ghi chú cho bản vẽ. Xem quai_kit.py về quy ước toạ độ."""
import math

import numpy as np

import quai_kit as K
from quai_kit import Hard, Soft, col, eye, fbm, fur, mix, noise, rot, smooth, spline, unit

LIST = []
TTC, VYL, BDS, LTK, HTS, HTN, YVD = ("Thần Thảo Cốc", "Vạn Yêu Lâm", "Bách Dược Sơn", "Linh Thạch Khoáng Động",
                                     "Huyền Tinh Sơn Mạch", "Huyết Thú Nguyên", "Yêu Vương Điện")


class Quai:
    def __init__(self, id, name, scale=1.0, head=None, **info):
        self.id, self.name, self.scale, self.head, self.info = id, name, scale, head, info


def quai(id, name, **o):
    def deco(f):
        q = Quai(id, name, **o)
        q.build = f
        LIST.append(q)
        return f
    return deco


def band(v, c, w):
    """Vệt mềm quanh v = c, rộng w."""
    return np.exp(-((v - c) / w) ** 2)


def claws(h, paw, toes, color, tip, length=0.03, r=0.006, down=0.5):
    """Vuốt cong ở đầu ngón. toes: danh sách gốc vuốt."""
    for t in toes:
        t = np.asarray(t, float)
        h.tube([t, t + [0, -length * 0.55, length * 0.12], t + [0, -length, -length * down]], [r, r * 0.8, r * 0.1],
               color, tip, seg=10, n=8)


def ngon_chan(b, x, y, z, color, w=0.026, n=4, r=0.0115, long=0.024, k=0.006):
    """Bốn ngón của bàn chân thú ăn thịt; trả về gốc các vuốt."""
    out = []
    for i in range(n):
        u = (i - (n - 1) / 2) / ((n - 1) / 2)
        dx, dy = u * w, 0.35 * long * abs(u) ** 2
        b.ball((x + dx, y + dy, z), (r, long, r * 1.6), color, k=k, sym=True)
        out.append((x + dx, y + dy - long * 0.8, z + r * 0.3))
    return out


def khung_soi(b, mid, leg, low):
    """Thân và chân của sói (dùng chung cho các loài họ sói). Trả về gốc vuốt."""
    b.ball((0, -0.22, 0.575), (0.12, 0.27, 0.19), mid)
    b.ball((0, -0.4, 0.57), (0.075, 0.1, 0.12), low)
    b.ball((0, -0.4, 0.655), (0.07, 0.085, 0.1), low)
    b.ball((0, 0.1, 0.6), (0.1, 0.27, 0.125), mid)
    b.ball((0, 0.2, 0.655), (0.085, 0.27, 0.085), mid)
    b.ball((0, 0.4, 0.635), (0.095, 0.15, 0.125), mid)
    b.ball((0, -0.22, 0.735), (0.06, 0.2, 0.07), mid)
    b.tube([(0, -0.3, 0.68), (0, -0.46, 0.77), (0, -0.6, 0.86)], [0.135, 0.112, 0.085], mid, flat=((1, 0, 0), 0.85))
    b.ball((0.08, -0.29, 0.61), (0.04, 0.095, 0.15), mid, R=rot(-18), sym=True)
    b.tube([(0.088, -0.35, 0.53), (0.092, -0.25, 0.44)], [0.055, 0.046], mid, sym=True)
    b.tube([(0.092, -0.25, 0.45), (0.09, -0.262, 0.32), (0.088, -0.272, 0.2)], [0.046, 0.031, 0.022], leg, k=0.03, sym=True)
    b.ball((0.088, -0.273, 0.195), (0.023, 0.025, 0.028), leg, k=0.015, sym=True)
    b.tube([(0.088, -0.272, 0.2), (0.09, -0.29, 0.06)], [0.021, 0.0185], leg, k=0.012, sym=True)
    b.ball((0.09, -0.312, 0.036), (0.031, 0.045, 0.026), leg, k=0.018, sym=True)
    b.ball((0.078, 0.38, 0.55), (0.048, 0.12, 0.16), mid, R=rot(14), sym=True)
    b.tube([(0.088, 0.33, 0.48), (0.09, 0.29, 0.4)], [0.07, 0.05], mid, sym=True)
    b.tube([(0.09, 0.29, 0.41), (0.089, 0.385, 0.33), (0.087, 0.475, 0.265)], [0.05, 0.034, 0.018], leg, k=0.03, sym=True)
    b.tube([(0.087, 0.44, 0.33), (0.087, 0.497, 0.262)], [0.012, 0.018], leg, k=0.02, sym=True)
    b.tube([(0.087, 0.488, 0.262), (0.089, 0.455, 0.06)], [0.021, 0.018], leg, k=0.012, sym=True)
    b.ball((0.09, 0.432, 0.036), (0.03, 0.042, 0.025), leg, k=0.018, sym=True)
    t = ngon_chan(b, 0.09, -0.352, 0.022, leg, 0.024) + ngon_chan(b, 0.09, 0.394, 0.022, leg, 0.023)
    b.tube([(0, 0.5, 0.67), (0, 0.61, 0.61), (0, 0.69, 0.47), (0, 0.71, 0.33)], [0.032, 0.04, 0.04, 0.012], mid)
    return t


def dau_soi(h, mid, top, low, iris, glow=0.4, dark="#141012"):
    """Đầu sói nhe nanh, lưới mịn riêng."""
    h.ball((0, -0.665, 0.905), (0.074, 0.095, 0.072), mid)
    h.ball((0, -0.6, 0.875), (0.085, 0.08, 0.085), mid)
    h.ball((0.048, -0.685, 0.882), (0.04, 0.062, 0.045), low, k=0.03, sym=True)
    h.tube([(0, -0.72, 0.9), (0, -0.8, 0.88), (0, -0.862, 0.872)], [0.056, 0.044, 0.035], mid, k=0.03)
    h.ball((0, -0.86, 0.878), (0.026, 0.034, 0.024), mid, k=0.015)
    h.ball((0.018, -0.84, 0.862), (0.021, 0.04, 0.02), low, k=0.012, sym=True)
    h.tube([(0, -0.65, 0.835), (0, -0.76, 0.822), (0, -0.838, 0.824)], [0.045, 0.034, 0.02], low, k=0.012)
    h.ball((0.036, -0.728, 0.932), (0.03, 0.036, 0.013), top, k=0.014, R=rot(14, 22, 0), sym=True)
    h.tube([(0.05, -0.625, 0.945), (0.068, -0.613, 1.01), (0.078, -0.606, 1.06)], [0.042, 0.029, 0.005], top, k=0.02,
           flat=((0.35, 1, 0), 0.4), sym=True)
    h.tube([(0.056, -0.652, 0.96), (0.07, -0.634, 1.008), (0.077, -0.62, 1.038)], [0.023, 0.016, 0.003], "#4a3a38", k=0.008,
           flat=((0.35, 1, 0), 0.5), sym=True, op="sub", stain=0.006)
    h.tube([(0.044, -0.735, 0.848), (0.036, -0.79, 0.847), (0.024, -0.85, 0.846), (0.0, -0.9, 0.848)],
           [0.004, 0.0065, 0.007, 0.007], dark, k=0.005, sym=True, op="sub", stain=0.005)
    h.eye((0.0405, -0.7445, 0.9075), 0.0135, (0.66, -1, 0.06), iris, mid, open=0.5, tilt=16, pupil=0.32, glow=glow,
          sclera="#1c1410", iris_size=1.05)
    n = Hard()
    n.ball((0, -0.893, 0.888), (0.0165, 0.012, 0.0125), "#0b0a0b")
    n.ball((0.0085, -0.891, 0.8825), (0.0105, 0.011, 0.0095), "#0b0a0b")
    n.ball((-0.0085, -0.891, 0.8825), (0.0105, 0.011, 0.0095), "#0b0a0b")
    n.mesh("wet", "Mui")
    t = Hard()
    t.tube([(0.02, -0.856, 0.858), (0.0225, -0.863, 0.838), (0.021, -0.858, 0.816)], [0.0062, 0.0048, 0.0006], "#efe6cf", seg=10, n=8)
    t.tube([(0.017, -0.838, 0.834), (0.0195, -0.846, 0.85), (0.019, -0.845, 0.864)], [0.005, 0.0038, 0.0006], "#e8dcc0", seg=10, n=8)
    for i in range(6):
        y = -0.834 + i * 0.0155
        t.tube([(0.0265 + i * 0.0026, y, 0.855), (0.0275 + i * 0.0026, y, 0.8415 - 0.002 * (i == 4))], [0.0042, 0.0006],
               "#e4d9bd", seg=8, n=4)
    for i in range(3):
        t.tube([(0.004 + i * 0.006, -0.88 + i * 0.004, 0.856), (0.004 + i * 0.006, -0.881 + i * 0.004, 0.845)], [0.003, 0.0008],
               "#efe6cf", seg=8, n=4)
    t.mirror().mesh("horn", "Rang")


def quanh_mat(P, c, r):
    """1 ở trong mắt (hai bên), 0 ở ngoài."""
    return smooth(r * 1.15, r * 0.95, np.linalg.norm(np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1) - np.asarray(c), axis=1))


def long_soi(P):
    """Hướng nằm của lông trên thân, chân, đầu sói."""
    x, y, z = P.T
    f = np.stack([0.25 * np.sign(x) * smooth(0.02, 0.1, np.abs(x)), np.full(len(P), 1.0), np.full(len(P), -0.45)], 1)
    legs = smooth(0.48, 0.36, z)[:, None]
    f = f * (1 - legs) + np.array([0, 0.25, -1.0]) * legs
    hd = smooth(-0.6, -0.68, y)[:, None]
    f = f * (1 - hd) + np.stack([np.sign(x) * 0.6, np.full(len(P), 1.0), 0.5 * np.sign(z - 0.885)], 1) * hd
    ear = smooth(0.945, 0.965, z)[:, None]
    f = f * (1 - ear) + np.array([0, 0.3, 1.0]) * ear
    tl = smooth(0.54, 0.62, y)[:, None]
    return f * (1 - tl) + np.array([0, 0.3, -1.0]) * tl


# ================================================================ Vạn Yêu Lâm
@quai("thanh_lang", "Thanh Lang", head=((0, -0.7, 0.9), 0.24), vung=VYL, hang="Thường", canh_gioi="Luyện Khí 2–5",
      goc="Dựa theo Cát Thư trong Sơn Hải Kinh, Đông Sơn Kinh: thú dáng sói, ăn thịt người",
      moc=[(0.77, "vai"), (0.905, "mắt")],
      mau=[("#22363d", "lưng"), ("#64828a", "hông"), ("#dcdcd0", "bụng"), ("#4fb9b4", "bờm gió"), ("#ffb01e", "mắt")],
      chu_y=["Ngực sâu và hẹp, bụng thót, khuỷu chân trước ngang mức bụng.",
             "Khớp cổ chân sau gập ngược, bàn chân đi bằng ngón, 4 vuốt.",
             "Bờm gió là một dải lông riêng dọc gáy, tách mảnh để làm động tác.",
             "Hàm dưới tách rời để há miệng khi cắn."],
      hanh_vi="Đi theo bầy 3–5 con, vòng ra sau lưng rồi lao cắn.", roi="Da sói, nanh sói, yêu đan hạ phẩm")
def thanh_lang():
    top, mid, low, leg = "#22363d", "#64828a", "#dcdcd0", "#9db0ae"
    b = Soft(0.0072, 0.05)
    toes = khung_soi(b, mid, leg, low)
    h = Soft(0.0034, 0.035)
    dau_soi(h, mid, top, low, "#ffb01e")

    def paint(P, N, C):
        x, y, z = P.T
        n = fbm(P, 14, 3)
        bk = np.where(y > -0.56, smooth(0.64, 0.76, z + 0.1 * (n - 0.5)), smooth(0.9, 0.945, z + 0.03 * (n - 0.5)))
        C = mix(C, col(top), np.clip(bk, 0, 1) * 0.9)
        belly = smooth(0.52, 0.43, z) * (np.abs(x) < 0.09) * (z > 0.36) + smooth(-0.2, -0.75, N[:, 2]) * (z > 0.42)
        C = mix(C, col(low), np.clip(belly, 0, 1) * 0.85)
        w = np.sin((y + 0.9 * (z - 0.6) + 0.16 * fbm(P, 5, 3, 4)) * 32)
        st = smooth(0.5, 0.95, w) * smooth(0.47, 0.58, z) * smooth(0.8, 0.7, z) * (y > -0.42) * smooth(0.2, 0.5, np.abs(N[:, 0]))
        C = mix(C, col("#1c4650"), st * 0.7)
        mz = smooth(-0.76, -0.84, y)
        C = mix(C, col("#dfe0d6"), mz * smooth(0.876, 0.86, z) * 0.8)
        C = mix(C, col("#2b3a3f"), mz * smooth(0.885, 0.9, z) * 0.6)
        # vệt tối từ mắt ra sau
        ey = band(z - 0.905 - 0.25 * (y + 0.744), 0, 0.008) * band(y, -0.71, 0.04)
        C = mix(C, col("#141b1f"), np.clip(ey, 0, 1) * 0.8 * (np.abs(x) > 0.03))
        return mix(C, col("#1a2327"), smooth(0.05, 0.02, z) * 0.6)

    body, head = b.mesh("under", paint, name="Than"), h.mesh("under", paint, name="Dau")
    e0 = (0.0445, -0.753, 0.908)

    def length(P, N):
        x, y, z = P.T
        L = np.full(len(P), 0.034)
        L = L + 0.05 * band(y, -0.47, 0.13) * smooth(0.56, 0.66, z) + 0.03 * band(y, -0.42, 0.1) * smooth(0.7, 0.55, z)
        L = L + 0.03 * smooth(0.7, 0.76, z) * (y < 0.4) * (y > -0.58)
        L = np.where(z < 0.46, 0.0095 + 0.024 * smooth(0.3, 0.46, z), L)
        L = np.where((z < 0.46) & (z > 0.24) & (N[:, 1] > 0.5), L + 0.012, L)
        L = np.where(z < 0.07, 0.007, L)
        L = np.where(y > 0.53, 0.085, L)
        face = smooth(-0.63, -0.74, y)
        L = L * (1 - face) + 0.0065 * face
        L = L + 0.04 * band(y, -0.61, 0.045) * smooth(0.93, 0.88, z) * (np.abs(x) > 0.03)
        L = L + 0.035 * smooth(-0.72, -0.64, y) * smooth(0.86, 0.82, z) * (z > 0.7) * (y < -0.5)
        L = np.where(z > 0.952, 0.0085, L)
        L = np.where((z > 0.95) & (N[:, 1] < -0.4), 0.024, L)
        L = np.where(y < -0.86, 0.0028, L)
        return L * (1 - quanh_mat(P, e0, 0.0155))

    o = dict(lift=0.22, radius=0.0009, clump=0.02, clumping=0.5, tip=1.5, root=0.45)
    fur(body, 230000, lambda P, N: length(P, N) * (P[:, 1] > -0.7), long_soi, **o)
    fur(head, 90000, lambda P, N: length(P, N) * (P[:, 1] < -0.53), long_soi, seed=5, **o)

    # bờm gió dựng dọc gáy, ngọn ánh ngọc
    m = Soft(0.01, 0.03)
    m.tube([(0, -0.57, 0.93), (0, -0.44, 0.855), (0, -0.24, 0.785), (0, 0.05, 0.725)], [0.02, 0.036, 0.034, 0.012], top)
    mm = m.mesh("under", lambda P, N, C: mix(col("#20404a"), col("#4fb9b4"), smooth(-0.05, -0.5, P[:, 1])
                                             * smooth(0.02, 0.0, np.abs(P[:, 0]))), name="Bom")
    fur(mm, 26000, lambda P, N: 0.115 * (N[:, 2] > 0.0) * (0.4 + 0.6 * band(P[:, 1], -0.42, 0.25)),
        lambda P: np.stack([P[:, 0] * 6, P[:, 0] * 0 + 1, P[:, 0] * 0 + 0.35], 1), lift=0.5, radius=0.0011, clump=0.028,
        clumping=0.7, droop=0.05, tip=1.8, root=0.4, jitter=0.18)
    c = Hard()
    claws(c, None, toes, "#3a3834", "#141312", 0.034, 0.0062)
    c.mirror().mesh("horn", "Vuot")
    r = Hard()                                  # ấn phong trên trán
    for s in (1, -1):
        r.tube([(s * 0.004, -0.765, 0.9335), (s * 0.013, -0.742, 0.952), (s * 0.007, -0.712, 0.973), (s * 0.018, -0.688, 0.983)],
               [0.0008, 0.0026, 0.0024, 0.0006], "#7df5e6", seg=8, n=16, glow=1.2)
    r.mesh("glow", "AnPhong")


# ================================================================ Thần Thảo Cốc
@quai("linh_tho", "Linh Thố", head=((0, -0.2, 0.31), 0.15), vung=TTC, hang="Thường", canh_gioi="Luyện Khí 1–3",
      goc="Gợi từ thỏ ngọc trên cung trăng; sừng ngọc và mầm linh thảo là phần thêm cho game",
      moc=[(0.295, "mắt")],
      mau=[("#efece2", "lông"), ("#b9b09c", "lưng"), ("#58b98a", "sừng, lá"), ("#e2a79a", "lòng tai"), ("#8e1f2a", "mắt")],
      chu_y=["Thân cong như quả trứng, đùi sau to che gần hết bụng.",
             "Bàn chân sau dài gấp ba bàn chân trước, chạm đất cả gót.",
             "Sừng ngọc một chiếc, xoắn nhẹ, hơi ngả sau.",
             "Lá trên lưng là mảnh riêng, bị hái thì ẩn đi."],
      hanh_vi="Hiền. Thấy người lại gần thì bỏ chạy, chạy thoát là mất linh thảo.", roi="Linh thảo, lông thỏ")
def linh_tho():
    w, bk, pk = "#efece2", "#b9b09c", "#e2a79a"
    b = Soft(0.0042, 0.04)
    b.ball((0, 0.1, 0.165), (0.088, 0.125, 0.115), w)
    b.ball((0, -0.02, 0.17), (0.075, 0.12, 0.095), w)
    b.ball((0, -0.1, 0.165), (0.062, 0.075, 0.08), w)
    b.tube([(0, -0.1, 0.21), (0, -0.165, 0.275)], [0.058, 0.044], w)
    b.ball((0.066, 0.1, 0.12), (0.036, 0.088, 0.085), w, sym=True, R=rot(12), k=0.025)
    b.tube([(0.074, 0.165, 0.05), (0.074, 0.1, 0.022), (0.073, 0.0, 0.016)], [0.022, 0.018, 0.015], w, k=0.018, sym=True)
    b.tube([(0.036, -0.115, 0.13), (0.036, -0.105, 0.075), (0.036, -0.125, 0.022)], [0.026, 0.017, 0.012], w, k=0.02, sym=True)
    b.ball((0.036, -0.138, 0.014), (0.014, 0.024, 0.012), w, k=0.01, sym=True)
    b.ball((0, 0.225, 0.17), (0.03, 0.03, 0.034), w, k=0.02)
    h = Soft(0.0024, 0.022)
    h.ball((0, -0.19, 0.292), (0.04, 0.054, 0.042), w)
    h.tube([(0, -0.2, 0.285), (0, -0.25, 0.27)], [0.036, 0.022], w)
    h.ball((0.014, -0.253, 0.264), (0.015, 0.018, 0.014), w, k=0.008, sym=True)
    h.ball((0.026, -0.21, 0.27), (0.022, 0.032, 0.024), w, k=0.015, sym=True)
    h.tube([(0, -0.268, 0.266), (0, -0.271, 0.257)], [0.002, 0.002], "#7a4a42", k=0.002, op="sub", stain=0.002)
    h.tube([(0.002, -0.271, 0.256), (0.012, -0.262, 0.2495)], [0.0016, 0.0016], "#7a4a42", k=0.002, op="sub", stain=0.002, sym=True)
    h.tube([(0.016, -0.165, 0.325), (0.032, -0.135, 0.4), (0.038, -0.105, 0.475), (0.036, -0.09, 0.51)],
           [0.016, 0.0245, 0.02, 0.004], w, k=0.012, flat=((0.45, -1, 0.35), 0.36), sym=True)
    h.tube([(0.02, -0.172, 0.345), (0.036, -0.145, 0.405), (0.0415, -0.115, 0.468), (0.038, -0.099, 0.495)],
           [0.007, 0.0155, 0.012, 0.002], pk, k=0.006, flat=((0.45, -1, 0.35), 0.4), sym=True, op="sub", stain=0.006)
    h.eye((0.0315, -0.212, 0.2975), 0.0118, (1, -0.42, 0.08), "#8e1f2a", w, open=0.8, tilt=8, pupil=0.55, glow=0.12,
          sclera="#3a1216", iris_size=1.25, rim="#4a3230")

    def paint(P, N, C):
        x, y, z = P.T
        n = fbm(P, 22, 3)
        C = mix(C, col(bk), smooth(0.2, 0.75, N[:, 2]) * smooth(-0.24, -0.14, y) * (0.35 + 0.65 * n) * (z < 0.36))
        C = mix(C, col("#7fc3a0"), smooth(0.45, 0.505, z) * 0.9)
        return mix(C, col("#8d7f6c"), smooth(0.475, 0.51, z) * 0.35)

    body, head = b.mesh("under", paint, name="Than"), h.mesh("under", paint, name="Dau")

    def flow(P):
        x, y, z = P.T
        f = np.stack([0.2 * np.sign(x), np.ones(len(P)), np.full(len(P), -0.35)], 1)
        leg = smooth(0.09, 0.05, z)[:, None]
        f = f * (1 - leg) + np.array([0, -0.6, -0.7]) * leg
        ear = smooth(0.325, 0.345, z)[:, None]
        return f * (1 - ear) + np.array([0, 0.3, 1.0]) * ear

    def length(P, N):
        x, y, z = P.T
        L = 0.021 + 0.012 * band(y, -0.11, 0.05) * smooth(0.26, 0.18, z)
        L = np.where(y > 0.195, 0.036, L)
        L = np.where(z < 0.05, 0.009, L)
        f = smooth(-0.16, -0.225, y)
        L = L * (1 - f) + 0.006 * f
        L = np.where(z > 0.335, 0.0045, L)
        L = np.where(y < -0.262, 0.0015, L)
        return L * (1 - quanh_mat(P, (0.034, -0.215, 0.298), 0.0135))

    o = dict(radius=0.00048, clump=0.011, clumping=0.4, tip=1.2, root=0.72, droop=0.1)
    fur(body, 190000, lambda P, N: length(P, N) * (P[:, 1] > -0.235), flow, lift=0.32, **o)
    fur(head, 80000, length, flow, lift=0.22, seed=5, **o)
    n = Hard()
    n.ball((0, -0.2705, 0.2705), (0.0062, 0.004, 0.004), "#c98a80")
    n.mesh("wet", "Mui")
    r = Hard()                                  # râu mép
    for s in (1, -1):
        for i in range(6):
            a = math.radians(-20 + i * 9)
            r.tube([(s * 0.018, -0.258, 0.264 + i * 0.0012), (s * 0.05, -0.262 + i * 0.003, 0.264 + 0.03 * math.sin(a)),
                    (s * 0.082, -0.245 + i * 0.004, 0.255 + 0.07 * math.sin(a))], [0.0005, 0.0004, 0.0001], "#fbf8f0", seg=5, n=8)
    r.mesh("skin", "Rau")
    s = Hard()                                  # sừng ngọc xoắn
    s.tube([(0, -0.2, 0.328), (0, -0.2, 0.362), (0, -0.186, 0.402)], [0.0105, 0.0075, 0.0004], "#2f8f66", "#c9f5dd", seg=20, n=40,
           ridge=0.22, ridges=9, twist=5, glow=0.05, glow2=0.5)
    s.mesh("crystal", "Sung", trans=0.45)
    l = Hard()                                  # mầm linh thảo trên lưng
    g = np.random.default_rng(4)
    for i in range(9):
        a = i * 2.4
        d = np.array([math.cos(a) * 0.75, math.sin(a) * 0.75 + 0.25, 0.75 + 0.5 * (i % 3 == 0)])
        l.blade((math.cos(a) * 0.008, 0.045 + math.sin(a) * 0.008, 0.258), d, (0, 0, 1), 0.085 + 0.03 * g.random(), 0.026, "#1f7a4d",
                "#7fd49a", bend=0.45, camber=0.3, nu=13, nv=7, shape="leaf")
    l.tube([(0, 0.045, 0.25), (0.004, 0.05, 0.31), (0, 0.058, 0.345)], [0.0028, 0.0022, 0.0016], "#2c8a58", seg=8)
    l.mesh("leaf", "La")
    f = Hard()
    for i in range(6):
        a = i * math.tau / 6
        f.blade((0, 0.058, 0.345), (math.cos(a), math.sin(a) + 0.15, 0.65), (0, 0, 1), 0.03, 0.02, "#ffe9f2", "#f5a9c8", bend=0.5, camber=0.4,
                nu=9, nv=7, shape="petal")
    f.ball((0, 0.06, 0.35), 0.0045, "#ffd24a", glow=0.6)
    f.mesh("leaf", "Hoa")
    c = Hard()
    for x, y in ((0.073, -0.012), (0.036, -0.156)):
        claws(c, None, [(x + d, y, 0.012) for d in (-0.009, -0.003, 0.003, 0.009)], "#6b5d52", "#3a322c", 0.012, 0.002)
    c.mirror().mesh("horn", "Vuot")


def canh_mong(h, v, root, d, nrm, L, W, tint, vein, gan=7):
    """Cánh màng côn trùng: màng trong + gân nổi."""
    d = unit(d)
    nrm = unit(np.asarray(nrm, float) - d * (np.asarray(nrm, float) @ d))
    s = np.cross(d, nrm)
    u, t = np.linspace(0, 1, 40), np.linspace(0, 1, 15)
    fr = -0.10 * np.sin(math.pi * u) * W * 2 - 0.02 * W
    bk = W * (np.sin(math.pi * np.clip(u, 0, 1) ** 1.5) ** 0.7) + 0.03 * W

    def pt(uu, tt):
        a, b = np.interp(uu, u, fr), np.interp(uu, u, bk)
        q = a + (b - a) * tt
        return np.asarray(root) + d * (np.asarray(uu) * L)[..., None] + s * q[..., None] \
            + nrm * (0.02 * L * np.sin(9 * tt + 4 * uu) * tt - 0.10 * L * uu ** 2)[..., None]

    X = pt(np.repeat(u[:, None], 15, 1), np.repeat(t[None], 40, 0))
    C = mix(col(tint), col("#ffffff"), np.repeat(t, 40) * 0.25).reshape(15, 40, 3).transpose(1, 0, 2)
    h.grid(X, C)
    v.tube(pt(np.linspace(0, 0.98, 14), np.zeros(14)), [0.0034 * L / 0.4] * 13 + [0.0008], vein, seg=8, n=30)
    for i in range(gan):
        e = 0.95 - i * 0.12
        uu = np.linspace(0.02, e, 10)
        tt = np.linspace(0.02, 1, 10) ** (0.7 + 0.25 * (gan - i) / 2)
        v.tube(pt(uu, tt * (0.99 if i else 0.6)), [0.0017 * L / 0.4] * 9 + [0.0004], vein, seg=6, n=22)
    for i in range(5):
        a = 0.3 + 0.12 * i
        v.tube(pt(np.array([a, a + 0.05, a + 0.02]), np.array([0.05, 0.3, 0.62])), [0.0011 * L / 0.4] * 3, vein, seg=6, n=10)


@quai("doc_phong", "Độc Phong", bay=True, head=((0, -0.17, 0.52), 0.13), vung=TTC, hang="Thường", canh_gioi="Luyện Khí 1–3",
      goc="Dựa theo Khâm Nguyên trong Sơn Hải Kinh, Tây Sơn Kinh: dáng ong, to bằng uyên ương, chích chết chim thú, héo cây",
      moc=[(0.52, "mắt"), (0.33, "nọc")],
      mau=[("#e0941c", "vằn vàng"), ("#1b1210", "vỏ đen"), ("#6a3f14", "lông ngực"), ("#8a3df0", "nọc"), ("#e8dcc0", "cánh")],
      chu_y=["Ba khối rời: đầu, ngực, bụng; eo thắt nhỏ như ong bắp cày.",
             "Bụng 6 đốt lồng nhau, cong xuống khi chích.",
             "Sáu chân đều mọc từ ngực, mỗi chân 5 đoạn.",
             "Hai cặp cánh là mặt phẳng trong suốt, gân vẽ bằng texture."],
      hanh_vi="Bay theo đàn, bay giật cục rồi lao tới chích, trúng thì nhiễm độc.", roi="Nọc ong, mật linh hoa")
def doc_phong():
    ye, bl, br = "#e0941c", "#1b1210", "#6a3f14"
    b = Soft(0.0032, 0.012)
    b.ball((0, -0.055, 0.51), (0.06, 0.075, 0.062), bl)
    b.ball((0, -0.005, 0.505), (0.046, 0.05, 0.048), bl)
    b.tube([(0, 0.035, 0.495), (0, 0.062, 0.488)], [0.013, 0.011], bl, k=0.01)
    b.mesh("chitin", name="Nguc")
    th = K.PARTS[-1]

    def flow(P):
        return np.stack([P[:, 0] * 3, P[:, 0] * 0 + 1.0, P[:, 0] * 0 - 0.1], 1)

    fur(th, 34000, lambda P, N: 0.024 * (P[:, 1] < 0.03) * (0.5 + 0.5 * (N[:, 2] > -0.3)), flow, lift=0.62, radius=0.0005, clump=0.009, clumping=0.35,
        tip=1.5, root=0.4, color=lambda P, N, C: mix(col(br), col("#d89a3a"), band(P[:, 1], -0.09, 0.03)))
    # bụng: đốt lồng nhau
    ax = spline([(0, 0.055, 0.488), (0, 0.13, 0.485), (0, 0.215, 0.45), (0, 0.275, 0.385)], 60)
    a = Hard()
    T = unit(np.gradient(ax, axis=0))
    u = np.linspace(0, 1, 61)
    r = 0.066 * np.sin(math.pi * np.clip(u * 0.97 + 0.03, 0, 1) ** 0.72) ** 0.75 + 0.002
    seg = (u * 6) % 1
    r = r * (1 + 0.09 * smooth(0.0, 0.9, seg) - 0.1 * smooth(0.9, 1.0, seg))
    ph = np.linspace(0, math.tau, 56, endpoint=False)
    A = np.array([1.0, 0, 0])
    B = np.cross(T, A)
    X = ax[:, None] + (np.cos(ph)[None, :, None] * A + np.sin(ph)[None, :, None] * B[:, None] * 0.92) * r[:, None, None]
    wav = seg[:, None] + 0.10 * np.cos(ph * 2)[None] + 0.05 * np.abs(np.sin(ph * 3))[None]
    m = smooth(0.42, 0.5, wav)
    C = col(bl) * (1 - m[..., None]) + col(ye) * m[..., None]
    a.grid(X, C, 0, wrap=True, cap=True)
    a.mesh("chitin", "Bung")
    fur(add_long(X, C), 9000, lambda P, N: np.full(len(P), 0.007), flow, lift=0.4, radius=0.0003, clump=0.005, clumping=0.2)
    # đầu
    h = Soft(0.0022, 0.01)
    h.ball((0, -0.158, 0.515), (0.052, 0.034, 0.047), ye)
    h.ball((0, -0.18, 0.492), (0.026, 0.02, 0.022), ye)
    h.tube([(0, -0.12, 0.51), (0, -0.14, 0.512)], [0.02, 0.022], bl, k=0.008)
    h.mesh("chitin", lambda P, N, C: mix(C, col(bl), smooth(0.525, 0.545, P[:, 2] + 0.5 * np.abs(P[:, 0]) * 0)), name="Dau")
    e = Hard()                                  # mắt kép
    e.ball((0.0415, -0.165, 0.522), (0.018, 0.026, 0.034), "#3a120c", R=rot(0, 14, -22), seg=40, rings=26)
    e.mirror().mesh("eye", "MatKep")
    e = Hard()
    for x, z in ((0, 0.5635), (0.009, 0.556), (-0.009, 0.556)):
        e.ball((x, -0.172, z), 0.0045, "#c0502a", glow=0.4)
    e.mesh("eye", "MatDon")
    j = Hard()                                  # hàm, râu
    j.tube([(0.021, -0.188, 0.48), (0.027, -0.206, 0.462), (0.012, -0.217, 0.448), (0.001, -0.214, 0.446)], [0.0085, 0.0085, 0.006, 0.0008], "#8a4a12",
           bl, seg=12, n=18, flat=((0, 1, 0.5), 0.6))
    P = spline([(0.014, -0.186, 0.535), (0.028, -0.215, 0.572), (0.05, -0.262, 0.578), (0.066, -0.3, 0.55)], 12)
    for i in range(12):
        j.tube([P[i], P[i + 1]], [0.0042 - 0.00012 * i, 0.0036 - 0.00012 * i], "#2a1710" if i > 1 else ye, seg=10, n=4)
    j.mirror().mesh("chitin", "Ham")
    # chân
    lg = Hard()
    for y0, pts in ((-0.09, [(0.036, -0.09, 0.465), (0.085, -0.13, 0.44), (0.1, -0.165, 0.375), (0.092, -0.19, 0.33), (0.1, -0.21, 0.315)]),
                    (-0.05, [(0.042, -0.05, 0.46), (0.11, -0.055, 0.445), (0.135, -0.05, 0.365), (0.128, -0.045, 0.3), (0.14, -0.06, 0.28)]),
                    (-0.01, [(0.036, -0.01, 0.462), (0.1, 0.045, 0.455), (0.125, 0.11, 0.37), (0.118, 0.13, 0.285), (0.126, 0.125, 0.258)])):
        rr = [0.0105, 0.0085, 0.0065, 0.0042, 0.0028]
        cs = [bl, br, ye, ye, bl]
        for i in range(4):
            p, q = np.array(pts[i]), np.array(pts[i + 1])
            m = (p + q) / 2
            lg.tube([p, p * 0.7 + q * 0.3, m, q], [rr[i] * 0.62, rr[i] * 1.05, rr[i] * 0.95, rr[i + 1] * 0.7], cs[i], cs[i + 1], seg=12, n=10)
            lg.ball(q, rr[i + 1] * 0.95, cs[i + 1], seg=12, rings=8)
        for s in (-1, 1):
            q = np.array(pts[-1])
            lg.tube([q, q + [0.004 + s * 0.004, -0.008, -0.004], q + [0.004 + s * 0.007, -0.012, -0.012]], [0.0022, 0.0015, 0.0002], bl, seg=8, n=6)
    lg.mirror().mesh("chitin", "Chan")
    # nọc
    n = Hard()
    n.tube([(0, 0.27, 0.39), (0, 0.292, 0.352), (0, 0.295, 0.3), (0, 0.282, 0.262)], [0.0105, 0.0075, 0.0042, 0.0003], "#3a1a5e", "#b06cff", seg=14, n=24, glow=0.1,
           glow2=2.4)
    n.mesh("crystal", "Noc", trans=0.2)
    w, v = Hard(), Hard()
    canh_mong(w, v, (0.026, -0.065, 0.562), (1, 0.12, 0.42), (0, -0.25, 1), 0.36, 0.105, "#e8dcc0", "#5a3413")
    canh_mong(w, v, (0.028, -0.02, 0.556), (1, 0.55, 0.3), (0, -0.25, 1), 0.25, 0.085, "#e8dcc0", "#5a3413", 5)
    w.mirror().mesh("membrane", "Canh", alpha=0.42)
    v.mirror().mesh("chitin", "Gan")


def add_long(X, C):
    """Lưới (nu, nv) khép vòng thành nền mọc lông (không tạo object)."""
    nu, nv = X.shape[:2]
    i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv), indexing="ij")
    a, b = i * nv + j, i * nv + (j + 1) % nv
    return dict(V=X.reshape(-1, 3), F=np.stack([a, b, b + nv, a + nv], -1).reshape(-1, 4), C=C.reshape(-1, 3))


# ================================================================ Vạn Yêu Lâm (tiếp)
@quai("doc_chu", "Độc Chu", head=((0, -0.24, 0.4), 0.24), vung=VYL, hang="Thường", canh_gioi="Luyện Khí 2–5",
      goc="Dựng theo nhện săn mồi thật (nhện sói, tarantula); mặt quỷ trên lưng là phần thêm cho game",
      moc=[(0.67, "gối"), (0.43, "mắt")],
      mau=[("#1d1624", "vỏ"), ("#55356e", "khoang chân"), ("#a6e22e", "độc, mặt quỷ"), ("#7a6a58", "lông tơ"), ("#d02828", "mắt")],
      chu_y=["Hai khối thân: đầu ngực dẹt và bụng tròn, nối bằng cuống nhỏ.",
             "8 chân mọc từ đầu ngực, mỗi chân 6 đoạn, gối cao hơn lưng.",
             "8 mắt: 2 mắt lớn phía trước, 6 mắt nhỏ xếp vòng.",
             "Nanh gập xuống dưới, tách xương riêng để làm đòn cắn."],
      hanh_vi="Nấp trên tán cây, thả tơ rơi xuống khi người chơi đi qua, phun độc.", roi="Tơ độc, túi độc, yêu đan hạ phẩm")
def doc_chu():
    dk, pu, gr = "#1d1624", "#55356e", "#a6e22e"
    b = Soft(0.006, 0.03)
    b.ball((0, -0.1, 0.4), (0.125, 0.15, 0.075), dk)
    b.ball((0, -0.23, 0.415), (0.085, 0.085, 0.07), dk)
    b.ball((0, 0.05, 0.415), (0.03, 0.05, 0.03), dk)
    b.ball((0, 0.27, 0.47), (0.195, 0.24, 0.185), dk)
    b.ball((0, 0.41, 0.45), (0.12, 0.13, 0.11), dk)
    b.tube([(0.02, 0.5, 0.41), (0.035, 0.57, 0.42)], [0.022, 0.009], pu, k=0.015, sym=True)
    b.tube([(0.034, -0.27, 0.41), (0.038, -0.33, 0.385), (0.036, -0.35, 0.32)], [0.034, 0.038, 0.028], dk, k=0.012, sym=True)
    # chân: góc, tầm với, cao gối
    legs = [(-0.19, 62, 0.80, 0.68), (-0.12, 22, 0.70, 0.64), (-0.05, -16, 0.70, 0.63), (0.02, -54, 0.84, 0.69)]
    tips, joints = [], []
    for y, a, R, kn in legs:
        d = np.array([math.cos(math.radians(a)), -math.sin(math.radians(a)), 0])
        o = np.array([0.075, y, 0.385])
        q = [o, o + d * 0.09 + [0, 0, 0.005], o + d * R * 0.42 + [0, 0, kn - 0.385], o + d * R * 0.55 + [0, 0, kn - 0.40],
             o + d * R * 0.82 + [0, 0, -0.05], o + d * R * 1.02 + [0, 0, -0.35], o + d * R * 1.08 + [0, 0, -0.38]]
        rr = [0.03, 0.03, 0.0295, 0.026, 0.021, 0.012, 0.009]
        for i in range(6):
            m = q[i] * 0.45 + q[i + 1] * 0.55
            b.tube([q[i], m, q[i + 1]], [rr[i] * 0.85, rr[i] * 1.12, rr[i + 1] * 0.85], dk if i % 2 else pu, k=0.007, n=4, sym=True)
        tips.append((q[-1], d))
        joints.append(q)
    b.tube([(0.07, -0.26, 0.4), (0.105, -0.36, 0.43), (0.1, -0.43, 0.36), (0.085, -0.45, 0.28)], [0.02, 0.021, 0.018, 0.012], pu, k=0.01, sym=True)

    def quy(P):
        """Mặt quỷ trên lưng bụng, 0..1."""
        u, v = P[:, 0] / 0.195, (P[:, 1] - 0.25) / 0.25
        au = np.abs(u)
        e = ((au - 0.36 - 0.1 * v) / 0.2) ** 2 + ((v + 0.18 + 0.35 * (au - 0.36)) / 0.15) ** 2
        no = ((au - 0.06) / 0.045) ** 2 + ((v - 0.12) / 0.09) ** 2
        mo = np.abs(v - 0.44 + 0.55 * au ** 2) / (0.085 * smooth(0.56, 0.35, au) + 1e-3)
        te = np.abs(np.sin(u * 17)) * 0.6
        f = np.maximum(np.maximum(smooth(1.15, 0.8, e), smooth(1.2, 0.7, no)), smooth(1.0, 0.75, mo + te) * (au < 0.56))
        rim = band(np.sqrt((u / 0.72) ** 2 + ((v - 0.08) / 0.78) ** 2), 1.0, 0.045) * 0.85
        return np.maximum(f, rim) * (P[:, 1] > 0.07) * smooth(0.44, 0.52, P[:, 2])

    def paint(P, N, C):
        n = fbm(P, 16, 3)
        C = mix(C, col("#3b2a48"), smooth(0.45, 0.75, n) * 0.6)
        r = np.hypot(P[:, 0], P[:, 1] + 0.1)
        car = (P[:, 1] < 0.06) & (r < 0.17) & (P[:, 2] > 0.4)
        C = mix(C, col("#6d5a86"), car * smooth(0.75, 0.98, np.sin(np.arctan2(P[:, 0], P[:, 1] + 0.1) * 8)) * 0.5)
        m = quy(P)
        return mix(C, col(gr), m), m * 0.55

    body = b.mesh("chitin", paint, name="Than", rough=0.42)

    def flow(P):
        r = P * np.array([1, 1, 0.0]) - np.array([0, -0.1, 0])
        out = unit(r)
        lg = smooth(0.16, 0.24, np.hypot(P[:, 0], P[:, 1] + 0.1))[:, None] * (P[:, 1:2] < 0.06)
        return out * lg + np.array([0, 1.0, -0.2]) * (1 - lg) + np.array([0, 0, -0.3])

    lv = lambda P, N: np.where(quy(P) > 0.3, 0.004, 0.02)
    cl = lambda P, N, C: mix(np.maximum(C, col("#40304c")), col("#7a6a58"), 0.35)
    fur(body, 62000, lv, flow, lift=0.5, radius=0.0007, clump=0.012, clumping=0.15, tip=1.5, root=0.5, color=cl)
    fur(body, 3200, lambda P, N: np.where(quy(P) > 0.2, 0, 0.052), flow, lift=0.72, radius=0.0009, clump=0.01, clumping=0, tip=1.8, root=0.4,
        color=cl, seed=9)
    for c, r, g in (((0.0235, -0.306, 0.437), 0.0175, (0.25, -1, 0.1)), ((0.0585, -0.289, 0.437), 0.0125, (0.75, -1, 0.1)),
                    ((0.024, -0.283, 0.469), 0.0115, (0.3, -0.8, 0.8)), ((0.055, -0.252, 0.466), 0.0105, (0.9, -0.5, 0.7))):
        h = Hard()
        h.ball(c, r, "#8c0f14", glow=0.35, seg=28, rings=18)
        h.ball(np.array(c) + unit(g) * r * 0.45, r * 0.68, "#180305", seg=24, rings=14)
        h.mirror().mesh("eye", "Mat")
    f = Hard()
    f.tube([(0.036, -0.352, 0.325), (0.034, -0.378, 0.275), (0.024, -0.37, 0.225), (0.016, -0.346, 0.195)], [0.0165, 0.0135, 0.0075, 0.0005], "#120b10", gr,
           seg=16, n=26, glow=0, glow2=1.6)
    for p, d in tips:
        for s in (-0.3, 0.3):
            e = np.array([d[0] - s * d[1], d[1] + s * d[0], 0])
            f.tube([p, p + e * 0.014 + [0, 0, 0.002], p + e * 0.024 + [0, 0, -0.008]], [0.005, 0.0035, 0.0004], "#1a1216", seg=8, n=8)
    f.mirror().mesh("horn", "Nanh", rough=0.2)


def tan_la(h, c, R, n, L, W, c1, c2, g, squash=0.7):
    """Chùm lá quanh điểm c, bán kính R."""
    for _ in range(n):
        d = unit(g.normal(size=3))
        p = np.asarray(c) + d * R * g.random() ** 0.4 * np.array([1, 1, squash])
        e = unit(d + g.normal(size=3) * 0.6 + [0, 0, -0.35])
        k = g.uniform(0.72, 1.25)
        l = L * g.uniform(0.7, 1.2)
        h.blade(p, e, d + [0, 0, 0.7], l, W * l / L, np.clip(col(c1) * k, 0, 1), np.clip(col(c2) * k, 0, 1), bend=0.25, camber=0.2, nu=5, nv=3, shape="leaf")


@quai("thu_yeu", "Thụ Yêu", head=((0, -0.35, 1.62), 0.62), vung=VYL, hang="Tinh anh", canh_gioi="Luyện Khí 5",
      goc="Cây cổ thụ thành tinh; tán tím trùng với cây tím đã dựng ở bãi của nó trong Vạn Yêu Lâm",
      moc=[(1.69, "mắt"), (1.36, "miệng")],
      mau=[("#4a3a2c", "vỏ cây"), ("#6e7f3a", "rêu"), ("#5a2866", "lá tối"), ("#b264b4", "lá sáng"), ("#ffb13d", "mắt")],
      chu_y=["Thân là nhiều dải gỗ xoắn quanh nhau, không phải trụ tròn.",
             "9 rễ xoè làm chân, bò chậm, rễ sau dài hơn rễ trước.",
             "Tay là cành lớn, 4 ngón cành nhọn, dài chạm gối.",
             "Tán lá: các chùm mặt phẳng lá, tách khỏi thân để rung riêng."],
      hanh_vi="Đứng im như cây thật. Lại gần thì đập tay, trồi rễ dưới đất theo vòng báo trước.", roi="Linh mộc, lõi thụ yêu, yêu đan trung phẩm")
def thu_yeu():
    g = np.random.default_rng(21)
    bk = "#4a3a2c"
    b = Soft(0.0135, 0.09)
    b.tube([(0, 0.03, 0.35), (0, 0.03, 0.8), (0, 0.05, 1.3), (0, 0.02, 1.75), (0, 0.06, 2.15)], [0.36, 0.27, 0.27, 0.33, 0.2], bk)
    for i in range(9):                          # dải gỗ xoắn
        a = i * math.tau / 9 + 0.2
        p = []
        for t in np.linspace(0, 1, 6):
            r = np.interp(t, [0, 0.3, 0.55, 0.8, 1], [0.40, 0.27, 0.27, 0.32, 0.17])
            w = a + t * 1.5
            p.append((r * math.cos(w), 0.04 + r * math.sin(w), 0.3 + 1.9 * t))
        b.tube(p, [0.09, 0.075, 0.06, 0.065, 0.07, 0.05], bk, k=0.05)
    for i in range(9):                          # rễ
        a = i * math.tau / 9 + 0.35
        d = np.array([math.cos(a), math.sin(a), 0])
        s = np.array([-d[1], d[0], 0]) * g.uniform(-0.25, 0.25)
        L = 0.95 if d[1] < 0.2 else 1.15
        b.tube([d * 0.22 + [0, 0.03, 0.62], d * 0.46 + [0, 0, 0.32], d * L * 0.72 + s * 0.6 + [0, 0, 0.09], d * L + s + [0, 0, 0.03]],
               [0.13, 0.125, 0.08, 0.022], bk, k=0.09)
        b.tube([d * L * 0.62 + s * 0.4 + [0, 0, 0.13], d * L * 0.85 - s * 0.8 + [0, 0, 0.04]], [0.05, 0.015], bk, k=0.04)
    # tay
    b.tube([(0.24, 0.03, 1.78), (0.58, -0.02, 1.86), (0.84, -0.12, 1.55), (0.88, -0.34, 1.14), (0.84, -0.46, 0.92)], [0.17, 0.135, 0.105, 0.09, 0.095], bk, sym=True)
    b.ball((0.8, -0.05, 1.67), (0.09, 0.09, 0.1), bk, k=0.06, sym=True)
    for dx, dy, l in ((-0.13, -0.05, 0.36), (-0.04, -0.15, 0.44), (0.07, -0.13, 0.42), (0.13, 0.0, 0.33)):
        o = np.array([0.84 + dx * 0.4, -0.46 + dy * 0.4, 0.88])
        b.tube([o, o + [dx * 0.9, dy * 0.7, -l * 0.42], o + [dx * 0.7, dy * 1.0, -l * 0.75], o + [dx * 0.1, dy * 0.6, -l]], [0.042, 0.032, 0.02, 0.005], bk, k=0.03, sym=True)
    # mặt
    b.tube([(0.03, -0.35, 1.80), (0.14, -0.37, 1.80), (0.28, -0.24, 1.90)], [0.05, 0.062, 0.03], bk, k=0.04, sym=True)
    b.tube([(0, -0.3, 1.78), (0, -0.41, 1.64), (0, -0.40, 1.55)], [0.05, 0.055, 0.066], bk, k=0.04)
    b.tube([(0.2, -0.27, 1.62), (0.2, -0.3, 1.48), (0.12, -0.33, 1.25)], [0.055, 0.05, 0.05], bk, k=0.04, sym=True)
    b.ball((0, -0.3, 1.2), (0.17, 0.1, 0.09), bk, k=0.06)
    b.ball((0.125, -0.36, 1.695), (0.082, 0.1, 0.045), "#0c0705", k=0.025, R=rot(0, 20, 0), sym=True, op="sub", stain=0.02)
    b.tube([(-0.17, -0.36, 1.43), (-0.08, -0.4, 1.385), (0, -0.41, 1.40), (0.09, -0.4, 1.375), (0.17, -0.36, 1.43)], [0.026, 0.05, 0.058, 0.052, 0.026], "#0c0705", k=0.02,
           op="sub", stain=0.02)

    def paint(P, N, C):
        n = fbm(P, 3.2, 4)
        C = mix(C, col("#7a6248"), smooth(0.45, 0.75, n) * 0.55)
        C = mix(C, col("#241a14"), smooth(0.5, 0.25, n) * 0.6)
        mo = smooth(0.35, 0.8, N[:, 2] + 0.9 * (fbm(P, 5, 4, 7) - 0.5)) * (P[:, 2] > 0.06)
        return mix(C, col("#6e7f3a") * (0.6 + 0.8 * fbm(P, 24, 2))[:, None], mo * 0.9)

    def disp(P, N):
        q = P * np.array([1, 1, 0.22])
        w = np.abs(2 * fbm(q, 11, 4, 3) - 1)
        return 0.03 * (smooth(0.0, 0.35, w) - 0.7) + 0.02 * (fbm(P, 6, 3) - 0.5)

    b.mesh("bark", paint, disp, name="Than", scale=14)
    e = Hard()
    e.ball((0.125, -0.315, 1.69), 0.034, "#ffb13d", glow=6)
    e.mirror().mesh("glow", "Mat")
    t = Hard()                                  # răng dằm gỗ
    for i in range(9):
        x = -0.145 + i * 0.036
        z = 1.435 - 0.045 * math.cos(x * 9) * 0.6
        y = -0.385 + 0.6 * x * x
        t.tube([(x, y, z + 0.035), (x + 0.004, y - 0.012, z - 0.028 - 0.02 * (i % 2))], [0.014, 0.001], "#9a8058", "#d8c08c", seg=7, n=5)
        if i % 2:
            t.tube([(x + 0.012, y, z - 0.1), (x + 0.01, y - 0.01, z - 0.045)], [0.013, 0.001], "#9a8058", "#d8c08c", seg=7, n=5)
    t.mesh("bark", "Rang")
    # cành và lá
    br, la = Hard(), Hard()
    ends = []
    for i in range(13):
        a = i * 2.4 + 0.5
        d = np.array([math.cos(a), math.sin(a), 0])
        up = 0.55 + 0.5 * g.random()
        o = d * 0.1 + [0, 0.06, 2.05 + 0.1 * g.random()]
        l = 0.62 + 0.3 * g.random()
        p = [o, o + d * l * 0.45 + [0, 0, up * 0.35], o + d * l * 0.8 + [0, 0, up * 0.75], o + d * l * 1.02 + [0, 0, up]]
        br.tube(p, [0.075, 0.05, 0.03, 0.01], "#3e3026", "#5b4836", seg=12, n=16)
        ends.append(p[-1])
        for _ in range(3):
            q = p[1] * 0.4 + p[2] * 0.6
            e = q + (d * 0.25 + g.normal(size=3) * 0.24 + [0, 0, 0.2])
            br.tube([q, (q + e) / 2 + g.normal(size=3) * 0.03, e], [0.024, 0.014, 0.005], "#3e3026", "#5b4836", seg=8, n=8)
            ends.append(e)
    ends += [np.array([0, 0.05, 2.75]), np.array([0.2, 0.1, 2.65]), np.array([-0.2, -0.05, 2.65])]
    br.tube([(0, 0.05, 2.1), (0.03, 0.05, 2.45), (0, 0.05, 2.78)], [0.09, 0.055, 0.015], "#3e3026", seg=12, n=14)
    for e in ends:
        tan_la(la, e, 0.24, 115, 0.1, 0.05, "#5a2866", "#b264b4", g)
    for s in (1, -1):                           # lá nách tay
        for p in ((0.62, 0.0, 1.98), (0.86, -0.1, 1.72)):
            tan_la(la, (s * p[0], p[1], p[2]), 0.1, 40, 0.09, 0.045, "#5a2866", "#b264b4", g)
    br.mesh("bark", "Canh")
    la.mesh("leaf", "La")
    v = Hard()                                  # dây leo rủ
    for i in range(12):
        a = g.random() * math.tau
        o = np.array([math.cos(a) * 0.62, math.sin(a) * 0.62, 2.55])
        L = 0.5 + 0.5 * g.random()
        v.tube([o, o + [0.02, 0, -L * 0.5], o + [0, 0.03, -L]], [0.007, 0.006, 0.003], "#56692c", seg=6, n=12)
        for j in range(9):
            q = o + [0, 0, -L * (j + 1) / 9.5]
            v.blade(q, g.normal(size=3) + [0, 0, -0.4], (0, 0, 1), 0.055, 0.032, "#4d6a28", "#92b04a", bend=0.3, nu=5, nv=3, shape="leaf")
    v.mesh("leaf", "DayLeo")
    n = Hard()                                  # nấm giá phát sáng
    for a, z, r in ((-0.5, 1.02, 0.11), (-0.75, 0.9, 0.085), (-0.35, 0.86, 0.07), (2.4, 1.3, 0.12), (2.65, 1.17, 0.09), (0.4, 1.12, 0.09)):
        c = np.array([math.cos(a) * 0.32, 0.04 + math.sin(a) * 0.32, z])
        n.lathe([(0.002, 0.03), (0.6 * r, 0.027), (r, 0.006), (r * 0.97, -0.004), (0.4 * r, -0.012), (0.002, -0.014)], ["#d98b3a", "#d98b3a", "#ffe2a8", "#fff0c0", "#ffd98a", "#ffd98a"],
                c=c, seg=30, glow=0.35)
    n.mesh("skin", "Nam")


# ================================================================ Bách Dược Sơn
@quai("nam_yeu", "Nấm Yêu", head=((0, -0.08, 0.5), 0.3), vung=BDS, hang="Thường", canh_gioi="Luyện Khí 4–7",
      goc="Dựng theo nấm tán bay (Amanita): mũ đỏ, vảy trắng, vòng cuống, bọc gốc",
      moc=[(0.44, "mắt")],
      mau=[("#7e1a1c", "mũ"), ("#d9cba8", "vảy, cuống"), ("#d9c7a0", "phiến nấm"), ("#a8f06a", "bào tử"), ("#6a5138", "rễ")],
      chu_y=["Mũ ngả ra sau, để góc nhìn trong game vẫn thấy mặt.",
             "Mặt dưới mũ là phiến nấm toả tròn, bào tử rơi từ đây.",
             "Vòng cuống mỏng, rách mép, rủ xuống như váy.",
             "Chân tay là rễ nấm, không có xương ngón rõ."],
      hanh_vi="Lạch bạch tới gần rồi phồng mũ, nổ bào tử gây mất máu theo thời gian.", roi="Bào tử nấm, linh chi non")
def nam_yeu():
    g = np.random.default_rng(8)
    st = "#d9cba8"
    b = Soft(0.0045, 0.035)
    b.tube([(0, 0.0, 0.16), (0, 0.015, 0.3), (0, 0.005, 0.46), (0, 0.01, 0.7)], [0.125, 0.105, 0.1, 0.075], st)
    b.ball((0, 0, 0.17), (0.145, 0.14, 0.075), st)
    for x, y in ((0.085, -0.03),):
        b.tube([(x, y, 0.14), (x + 0.01, y - 0.01, 0.07), (x + 0.01, y - 0.03, 0.035)], [0.062, 0.05, 0.045], "#cdb890", sym=True)
    for i, a in enumerate((-150, -115, -85, -55, -20, 40, 100)):
        d = np.array([math.cos(math.radians(a)), math.sin(math.radians(a)), 0])
        b.tube([(0.095, -0.05, 0.04), np.array([0.095, -0.05, 0.026]) + d * 0.06, np.array([0.095, -0.05, 0.008]) + d * 0.11], [0.03, 0.017, 0.004], "#8a7050", k=0.015, sym=True)
    b.tube([(0.07, 0.0, 0.365), (0.16, -0.01, 0.37), (0.225, -0.05, 0.29), (0.245, -0.13, 0.2)], [0.03, 0.025, 0.018, 0.02], "#b89f72", k=0.03, sym=True)
    b.tube([(0.08, 0.02, 0.31), (0.16, 0.0, 0.335), (0.225, -0.045, 0.275)], [0.017, 0.013, 0.008], "#a88c62", k=0.02, sym=True)
    for dx, dy, l in ((-0.036, -0.035, 0.13), (-0.01, -0.055, 0.155), (0.024, -0.045, 0.15), (0.045, -0.008, 0.12), (0.0, 0.03, 0.08)):
        o = np.array([0.245, -0.13, 0.195])
        b.tube([o, o + [dx, dy, -l * 0.3], o + [dx * 1.5, dy * 1.05, -l * 0.62], o + [dx * 1.1, dy * 1.6, -l]], [0.0125, 0.0098, 0.008, 0.0036], "#7d6342", k=0.007, sym=True)
    # mặt trên cuống
    b.tube([(0.012, -0.108, 0.452), (0.045, -0.108, 0.474), (0.085, -0.066, 0.482)], [0.013, 0.021, 0.01], st, k=0.016, sym=True)
    b.tube([(0.07, -0.085, 0.42), (0.052, -0.104, 0.395), (0.03, -0.108, 0.385)], [0.01, 0.014, 0.007], st, k=0.012, sym=True)
    b.tube([(0, -0.1, 0.45), (0, -0.114, 0.405)], [0.01, 0.0155], st, k=0.014)
    b.ball((0.0425, -0.112, 0.4365), (0.0245, 0.04, 0.0165), "#120a08", k=0.008, R=rot(0, 16, 0), sym=True, op="sub", stain=0.008)
    mx, mz = [-0.07, -0.045, -0.015, 0.02, 0.05, 0.072], [0.322, 0.34, 0.33, 0.338, 0.328, 0.314]
    my = lambda x: 0.012 - np.sqrt(0.105 ** 2 - np.square(x))                      # mặt trước của cuống ở mức miệng
    b.tube([(x, my(x) - 0.004, z) for x, z in zip(mx, mz)], [0.005, 0.018, 0.024, 0.022, 0.017, 0.005], "#1a0a0a", k=0.006,
           op="sub", stain=0.007)

    def paint(P, N, C):
        z = P[:, 2]
        th = np.arctan2(P[:, 1], P[:, 0])
        f = fbm(np.stack([th * 9, z * 5, z * 0], 1), 1.0, 3)
        C = mix(C, col("#6e5434"), smooth(0.38, 0.66, f) * 0.85)
        C = mix(C, col("#7b6a3c"), smooth(0.45, 0.68, fbm(P, 9, 4, 5)) * 0.7)
        return mix(C, col("#4a3826"), smooth(0.17, 0.02, z) * 0.85)

    def disp(P, N):
        th = np.arctan2(P[:, 1], P[:, 0])
        return 0.0055 * np.sin(th * 30 + 9 * fbm(P * [1, 1, 0.35], 9, 3)) * smooth(0.1, 0.2, P[:, 2]) * (np.hypot(P[:, 0], P[:, 1]) < 0.18) \
            * smooth(-0.46, -0.28, P[:, 1] * 5) + 0.011 * (fbm(P, 20, 3) - 0.5)

    b.mesh("skin", paint, disp, name="Cuong", rough=0.7)
    h = Hard()
    ph = np.linspace(0, math.tau, 140, endpoint=False)
    Q = np.stack([np.cos(ph), np.sin(ph), ph * 0], 1)
    for i in range(4):                          # bọc gốc: các vành màng rách, mép loe ra
        z, r = 0.244 - i * 0.03, (0.112, 0.126, 0.139, 0.15)[i]
        mep = noise(Q * 7 + i * 5, 1.0) + 0.6 * noise(Q * 23 + i * 5, 1.0)
        t = np.linspace(0, 1, 9)[:, None]
        rr = r - 0.008 + (0.012 + 0.012 * mep) * t ** 0.7 + 0.004 * np.sin(t * math.pi)
        X = np.stack([rr * np.cos(ph), rr * np.sin(ph) * 0.97 + (0.012 if i < 2 else 0.004), z - 0.022 + (0.02 + 0.024 * mep) * t], -1)
        C = mix(col("#8d7750"), col("#e0d2ac"), np.repeat(t[:, 0], 140)).reshape(9, 140, 3) * (0.65 + 0.6 * noise(Q * 14, 1.0))[None, :, None]
        X, C = (np.concatenate([v, v[:, :1]], 1)[:, ::-1] for v in (X, C))
        h.slab(X, 0.0045, C)
    h.mesh("skin", "BocGoc", rough=0.85)
    # vòng cuống
    u = np.linspace(0, 1, 12)
    rim = 1 + 0.35 * (np.array([noise(np.array([math.cos(a) * 5, math.sin(a) * 5, 0]), 1.0) for a in ph]) - 0.5)
    X = np.empty((12, 140, 3))
    for i, t in enumerate(u):
        r = 0.083 + 0.062 * t * rim + 0.007 * t * np.sin(ph * 17)
        X[i] = np.stack([r * np.cos(ph), r * np.sin(ph) + 0.008, 0.585 - 0.066 * t ** 1.8 * rim ** 2 - 0.05 * t ** 3 * smooth(0.62, 0.8, noise(Q * 9, 1.0)) * (np.sin(ph) > -0.4)], 1)
    w = Hard()
    w.grid(X, mix(col("#cdbd98"), col("#8d7750"), np.repeat(u ** 3, 140)).reshape(12, 140, 3), wrap=True)
    w.mesh("leaf", "VongCuong")
    # mũ
    cap = [(0.002, 0.925), (0.08, 0.918), (0.17, 0.892), (0.26, 0.843), (0.34, 0.772), (0.395, 0.69), (0.413, 0.632), (0.408, 0.604), (0.39, 0.6), (0.3, 0.648), (0.18, 0.67), (0.08, 0.672)]
    pr = spline(cap, 110)
    X = np.stack([pr[:, :1] * np.cos(ph), pr[:, :1] * np.sin(ph), np.repeat(pr[:, 1:], 140, 1)], -1)
    n = unit(np.cross(np.gradient(X, axis=1), np.gradient(X, axis=0)))
    top = (np.arange(111) / 110 < 0.66)[:, None]
    X = X + n * (0.045 * (fbm(X, 5, 3) - 0.5) + 0.003 * np.sin(ph * 60)[None] * smooth(0.5, 0.62, np.arange(111) / 110)[:, None] * top)[..., None]
    q = fbm(X, 9, 4)
    C = col("#7e1a1c") * (0.2 + 1.3 * q)[..., None]
    C = C + (col("#8a3a1c") - C) * (smooth(0.4, 0.62, np.arange(111) / 110)[:, None] * 0.5)[..., None]
    C = C + (col("#3a1410") - C) * (smooth(0.5, 0.68, fbm(X, 5, 4, 3)) * 0.75)[..., None]
    C = np.where(top[..., None], C, col("#cbb98e"))
    m = Hard()
    m.grid(X, C, wrap=True)
    nga = lambda V: (V - [0, 0, 0.62]) * [0.84, 0.84, 0.9] @ rot(-17).T + [0, 0.02, 0.655]     # mũ ngả ra sau
    m.bien(nga).mesh("skin", "Mu", rough=0.55, scale=26)
    v = Hard()                                  # vảy trắng
    for i in range(230):
        t = 0.03 + 0.55 * ((i + 0.5) / 230) ** 0.62
        a = i * 2.39996 + g.normal() * 0.25
        k = int(t * 110)
        j = int((a % math.tau) / math.tau * 140) % 140
        nn = n[k, j]
        r = (0.004 + 0.024 * g.random() ** 1.8) * (1.25 - t)
        A = unit(np.cross(nn, [0.3, 0.2, 1]))
        v.rock(X[k, j] + nn * r * 0.15, (r, r * g.uniform(0.5, 1), r * 0.55), "#cdbd95", R=np.stack([A, np.cross(nn, A), nn], 1), seed=i, cut=16, rough=0.6)
    v.bien(nga).mesh("skin", "Vay", rough=0.85)
    ph2 = Hard()                                # phiến nấm
    for i in range(120):
        a = i * math.tau / 120
        r = np.linspace(0.095 if i % 2 == 0 else 0.2, 0.395, 12)
        zt = np.interp(r, pr[::-1][:45, 0], pr[::-1][:45, 1])
        dep = 0.038 * np.sin(math.pi * np.clip((r - r[0]) / (r[-1] - r[0]) * 0.9 + 0.08, 0, 1)) ** 0.6
        d = np.array([math.cos(a), math.sin(a), 0])
        X2 = np.stack([d * r[:, None] + np.array([0, 0, 1.0]) * (zt + 0.002)[:, None], d * r[:, None] + np.array([0, 0, 1.0]) * (zt - dep)[:, None]], 1)
        ph2.grid(X2, np.stack([np.repeat(col("#d9c7a0")[None], 12, 0), np.repeat(col("#eef2b8")[None], 12, 0)], 1), np.stack([np.zeros(12), np.full(12, 0.14)], 1))
    ph2.bien(nga).mesh("leaf", "Phien")
    e = Hard()
    e.ball((0.0415, -0.086, 0.4345), 0.0095, "#a8f03a", glow=2.6)
    e.mirror().mesh("glow", "Mat")
    t = Hard()
    for i in range(12):
        x = -0.052 + i * 0.0095
        y = my(x) + 0.004
        zc = np.interp(x, mx, mz)
        L = g.uniform(0.011, 0.024)
        s = 1 if i % 2 else -1
        t.tube([(x, y, zc + s * 0.019), (x + g.normal() * 0.002, y - 0.003, zc + s * (0.017 - L))], [0.0042, 0.0004], "#6a5636", "#e2d6b0", seg=8, n=6)
    t.mesh("horn", "Rang")
    s = Hard()                                  # bào tử bay, nấm con
    for i in range(46):
        a, r = g.random() * math.tau, g.uniform(0.2, 0.47)
        s.ball((math.cos(a) * r, math.sin(a) * r, g.uniform(0.18, 0.58)), g.uniform(0.0022, 0.005), "#a8f06a", seg=8, rings=6, glow=2.5)
    s.mesh("glow", "BaoTu")
    c = Hard()
    for x, y, z, r in ((0.15, 0.09, 0.2, 0.045), (0.11, 0.14, 0.19, 0.032), (-0.16, 0.06, 0.2, 0.038), (-0.05, 0.17, 0.2, 0.05)):
        o = np.array([x, y, z])
        d = unit([x, y, 0.13])
        e = o + d * r * 2.0
        c.tube([o - d * 0.02, (o + e) / 2, e], [r * 0.3, r * 0.24, r * 0.26], "#efe2c2", seg=12, n=8)
        c.lathe([(0.001, r * 0.72), (r * 0.45, r * 0.62), (r * 0.85, r * 0.3), (r, 0), (r * 0.9, -r * 0.06), (r * 0.3, r * 0.06)], ["#5a1414", "#7e1a1c", "#8a2a1c", "#9a4a24", "#e8d9b4", "#e8d9b4"], c=e, seg=24)
    c.mesh("wet", "NamCon", rough=0.35)


def than_ran(h, path, rad, C_top, C_side, C_belly, nu=900, nv=84, hang=26, dai=0.02, sau=0.0045, van=None, up=(0, 0, 1)):
    """Thân rắn có vảy thật: vảy hình thoi so le trên lưng, tấm ngang dưới bụng. Trả về (P, T, U, r) dọc thân."""
    P = spline(path, nu - 1)
    r = np.maximum(spline(rad, nu - 1)[:, 0], 0.001)
    T = unit(np.gradient(P, axis=0))
    U = unit(np.asarray(up, float) - T * (T @ np.asarray(up, float))[:, None])
    for i in range(1, nu):                      # giữ hướng lưng liền mạch khi thân dựng đứng
        a = unit(U[i - 1] - T[i] * (U[i - 1] @ T[i]))
        w = smooth(0.35, 0.8, abs(T[i][2]))
        U[i] = unit(U[i] * (1 - w) + a * w)
    S = np.cross(T, U)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    th = np.linspace(-math.pi, math.pi, nv, endpoint=False)      # 0 = lưng, ±pi = bụng
    q = s[:, None] / dai + 0 * th
    p = th[None] / math.tau * hang + 0 * s[:, None]
    H = np.zeros((nu, nv))
    for o in (0, 0.5):
        a, b = (p + o) % 1 - 0.5, (q * 0.5 + o) % 1 - 0.5
        H = np.maximum(H, 1 - (np.abs(a) / 0.5) ** 1.7 - (np.abs(b) / 0.5) ** 1.7 + 0.15 * b)
    H = np.clip(H, 0, 1) ** 0.6
    bl = smooth(2.3, 2.5, np.abs(th))[None]
    bb = (q * 0.62) % 1
    HB = np.clip(np.minimum(bb * 6, (1 - bb) * 1.6 + 0.2), 0, 1)
    H = H * (1 - bl) + HB * bl
    fl = 1 - 0.16 * smooth(2.2, 3.1, np.abs(th))
    R = r[:, None] * fl[None] + sau * (H - 0.6) * np.clip(r[:, None] / 0.05, 0.15, 1)
    X = P[:, None] + (np.cos(th)[None, :, None] * U[:, None] + np.sin(th)[None, :, None] * S[:, None]) * R[..., None]
    t = np.abs(th)[None]
    C = col(C_top) + (col(C_side) - col(C_top)) * smooth(0.9, 2.0, t)[..., None]
    if van is not None:
        c2, m = van(s[:, None] / s[-1], s[:, None], np.abs(th)[None])
        C = C + (col(c2) - C) * np.clip(m, 0, 1)[..., None]
    C = C * (1 - bl[..., None]) + col(C_belly) * bl[..., None]
    C = C * (0.32 + 0.78 * H)[..., None] * (0.6 + 0.8 * fbm(X, 13, 4))[..., None]
    h.grid(X, C, wrap=True, cap=True)
    return P, T, U, S, r


def linh_chi(h, o, d, r, g):
    """Tai linh chi: phiến quạt có vân đồng tâm, bám theo hướng d."""
    d = unit(np.asarray(d, float) * [1, 1, 0.25])
    s = unit(np.cross([0, 0, 1.0], d))
    n = np.cross(d, s)
    u, a = np.linspace(0.02, 1, 22), np.linspace(-1.9, 1.9, 34)
    k = 1 + 0.035 * np.sin(a * 3 + g.random() * 6)
    X = np.asarray(o, float) + (u[:, None] * np.cos(a) * r * k + r * 0.45)[..., None] * d + (u[:, None] * np.sin(a) * r * 1.05 * k)[..., None] * s \
        + ((0.12 * r * np.sin(u * 3) + 0.018 * r * np.sin(u * 30) + 0.05 * r)[:, None] * np.ones(34))[..., None] * n
    c = mix(col("#5c130c"), col("#c8501c"), 0.5 + 0.5 * np.sin(u * 24))
    c = mix(c, col("#f5dfa8"), smooth(0.88, 0.97, u))
    h.slab(X[:, ::-1], r * 0.13, np.repeat(c[:, None], 34, 1))
    h.tube([np.asarray(o, float) - d * r * 0.2, np.asarray(o, float) + d * r * 0.5], [r * 0.24, r * 0.2], "#4a1009", seg=12, n=6)


@quai("duoc_xa", "Dược Xà", head=((0, -0.36, 0.76), 0.24), vung=BDS, hang="Thường", canh_gioi="Luyện Khí 4–7",
      goc="Dựa theo Phì Di trong Sơn Hải Kinh, Tây Sơn Kinh: rắn sáu chân bốn cánh; ở đây giữ bốn cánh, bỏ chân, thêm linh chi trên lưng",
      moc=[(0.79, "mắt"), (0.52, "cánh")],
      mau=[("#2c6b3f", "lưng"), ("#8cb04a", "hông"), ("#ece0b0", "bụng"), ("#a8321a", "linh chi"), ("#f2b81c", "mắt")],
      chu_y=["Đầu hình tam giác, má phồng vì tuyến độc, cổ thắt.",
             "Vảy thoi so le trên lưng, dưới bụng là tấm ngang to.",
             "Hai cặp cánh nhỏ như lá non, mọc hai bên cổ, xoè ra khi doạ.",
             "Linh chi mọc rải trên lưng, tách riêng để hái được."],
      hanh_vi="Cuộn trong luống thuốc, ngóc đầu doạ rồi phóng cắn, trúng thì choáng độc.", roi="Mật rắn, da rắn, linh chi")
def duoc_xa():
    g = np.random.default_rng(5)
    path = [(0.62, 0.62, 0.012), (0.36, 0.72, 0.022), (0.02, 0.6, 0.04), (-0.12, 0.42, 0.055), (0.05, 0.28, 0.065), (0.32, 0.24, 0.07), (0.44, 0.05, 0.072), (0.26, -0.12, 0.074),
            (-0.05, -0.1, 0.074), (-0.32, -0.02, 0.074), (-0.4, 0.16, 0.074), (-0.22, 0.27, 0.105), (-0.02, 0.16, 0.21), (0.03, 0.02, 0.36), (0.0, -0.06, 0.52), (0, -0.12, 0.66), (0, -0.22, 0.755), (0, -0.31, 0.77)]
    rad = [0.004, 0.018, 0.034, 0.047, 0.056, 0.063, 0.067, 0.069, 0.07, 0.07, 0.069, 0.067, 0.064, 0.06, 0.056, 0.05, 0.043, 0.037]
    h = Hard()

    def van(u, s, t):
        z = np.abs(((s * 5.2) % 1) - 0.5) * 2
        return "#143a24", smooth(0.2, 0.0, np.abs(z - 0.2 - t * 0.45) - 0.1) * smooth(1.9, 1.6, t) * 0.9

    P, T, U, S, r = than_ran(h, path, rad, "#2c6b3f", "#8cb04a", "#ece0b0", nu=1500, nv=96, hang=30, dai=0.0165, van=van)
    h.mesh("skin", "Than", rough=0.34, scale=90)
    gn, sd, cr = "#2c6b3f", "#8cb04a", "#ece0b0"
    b = Soft(0.0029, 0.022)
    b.tube([(0, -0.27, 0.768), (0, -0.33, 0.775)], [0.038, 0.04], gn)
    b.ball((0, -0.36, 0.782), (0.05, 0.055, 0.032), gn)
    b.ball((0.04, -0.342, 0.77), (0.03, 0.045, 0.027), sd, sym=True)
    b.tube([(0, -0.38, 0.782), (0, -0.445, 0.772), (0, -0.475, 0.765)], [0.036, 0.029, 0.02], gn, flat=((0, 0, 1), 0.75))
    b.tube([(0, -0.33, 0.742), (0, -0.4, 0.738), (0, -0.462, 0.742)], [0.034, 0.029, 0.017], cr, k=0.008, flat=((0, 0, 1), 0.65))
    b.tube([(0.034, -0.385, 0.805), (0.027, -0.43, 0.797)], [0.0095, 0.006], gn, k=0.01, sym=True)
    b.tube([(0.056, -0.345, 0.752), (0.044, -0.4, 0.754), (0.03, -0.45, 0.754), (0, -0.49, 0.753)], [0.0025, 0.004, 0.004, 0.004], "#2a0c0c", k=0.004, sym=True, op="sub", stain=0.004)
    b.ball((0.0125, -0.478, 0.772), 0.0032, "#10100c", k=0.003, sym=True, op="sub", stain=0.002)
    b.eye((0.0375, -0.4055, 0.7865), 0.0118, (1, -0.62, 0.16), "#f2b81c", gn, open=0.72, tilt=10, pupil=0.95, slit=True, glow=0.45, sclera="#d99a10", iris_size=1.5)
    cen = np.random.default_rng(2)

    def paint(P, N, C):
        e = band(P[:, 2] - 0.775 - 0.18 * (P[:, 1] + 0.4), 0, 0.007) * (np.abs(P[:, 0]) > 0.025) * smooth(-0.4, -0.38, P[:, 1])
        C = mix(C, col("#12301f"), e * 0.9)
        C = mix(C, col("#b23a1e"), band(np.hypot(P[:, 0] / 0.012, (P[:, 1] + 0.37) / 0.022), 0.8, 0.35) * (N[:, 2] > 0.5) * 0.8)
        return C

    b.mesh("scale", paint, name="Dau", scale=95, rough=0.32)
    f = Hard()
    f.tube([(0.016, -0.452, 0.757), (0.017, -0.46, 0.744), (0.016, -0.455, 0.73)], [0.0036, 0.0028, 0.0003], "#fdf6e2", seg=10, n=10)
    f.mirror().mesh("horn", "Nanh")
    t = Hard()
    t.tube([(0, -0.48, 0.75), (0, -0.53, 0.745), (0, -0.56, 0.752)], [0.0042, 0.0032, 0.0028], "#b01a2c", seg=8, n=10, flat=((0, 0, 1), 0.5))
    for s in (1, -1):
        t.tube([(0, -0.558, 0.7515), (s * 0.008, -0.58, 0.758), (s * 0.02, -0.6, 0.756)], [0.0026, 0.0018, 0.0003], "#b01a2c", seg=8, n=10)
    t.mesh("wet", "Luoi")
    # bốn cánh lá hai bên cổ
    w, v = Hard(), Hard()
    for z, y, L, W, up in ((0.60, -0.075, 0.30, 0.13, 0.55), (0.49, -0.035, 0.24, 0.105, 0.2)):
        for i in range(5):
            a = (i - 1) * 0.3
            d = unit([1, 0.28 + 0.1 * i, up - a])
            w.blade((0.045, y + 0.004 * i, z), d, (-0.2, -1, 0.35), L * (1 - 0.11 * abs(i - 1)), W * 0.56, "#2f7d46", "#cfe07a", bend=-0.12, camber=0.16, nu=17, nv=9, shape="petal")
            v.tube([(0.04, y + 0.004 * i, z), np.array([0.045, y + 0.004 * i, z]) + d * L * 0.5 + [0, 0.012 * 0, 0], np.array([0.045, y + 0.004 * i, z]) + d * L * 0.86 + unit([-0.2, -1, 0.35]) * L * 0.09],
                   [0.0065, 0.0038, 0.0006], "#1d5c33", "#8fb653", seg=8, n=14)
    w.mirror().mesh("leaf", "Canh")
    v.mirror().mesh("skin", "GanCanh")
    c = Hard()
    for i, (k, rr) in enumerate(((0.3, 0.05), (0.36, 0.07), (0.45, 0.055), (0.52, 0.08), (0.545, 0.055), (0.62, 0.06), (0.69, 0.05))):
        j = int(k * len(P))
        s = 1 if i % 2 else -1
        n = unit(U[j] + S[j] * s * 0.55)
        linh_chi(c, P[j] + n * r[j] * 0.95, n * 0.6 + S[j] * s, rr, g)
    c.mesh("wet", "LinhChi", rough=0.3)
    m = Hard()
    for k in (0.25, 0.33, 0.41, 0.49, 0.57, 0.65):
        j = int(k * len(P))
        for q in range(4):
            d = unit(U[j] + T[j] * g.normal() * 0.7 + S[j] * g.normal() * 0.7)
            m.blade(P[j] + U[j] * r[j] * 0.95 + T[j] * g.normal() * 0.01, d, T[j], 0.075 * g.uniform(0.7, 1.2), 0.022, "#1f6a35", "#a6d86a", bend=0.3, camber=0.25, nu=9, nv=5, shape="leaf")
    m.mesh("leaf", "Mam")


@quai("ho_quy", "Hồ Quy", head=((0, -1.3, 0.78), 0.4), vung=BDS, hang="Tinh anh", canh_gioi="Luyện Khí 7",
      goc="Dựa theo Toàn Quy trong Sơn Hải Kinh, Nam Sơn Kinh: dáng rùa, đầu chim, đuôi rắn độc",
      moc=[(1.16, "đỉnh mai"), (0.84, "mắt"), (0.42, "mép mai")],
      mau=[("#4a4a34", "mai"), ("#6f8a3c", "rêu"), ("#7d8a64", "da"), ("#d9a33a", "mỏ"), ("#f0a8c0", "sen")],
      chu_y=["Mai có 5 tấm giữa, 4 cặp tấm sườn, mỗi tấm nhô thành chóp.",
             "Đầu chim săn mồi: mỏ quặp, gờ mày cao; cổ da rùa nhăn.",
             "Đuôi rắn dài bằng nửa mai, đầu đuôi là đầu rắn.",
             "Chân trụ như chân voi, 5 móng, thụt được vào mai."],
      hanh_vi="Nửa chìm trong hồ. Thụt vào mai xoay tròn, dậm chân tạo sóng, đuôi rắn cắn phía sau.", roi="Mai linh quy, liên tử, yêu đan trung phẩm")
def ho_quy():
    g = np.random.default_rng(12)
    sk, sk2 = "#7d8a64", "#c2bd8c"
    b = Soft(0.0115, 0.08)
    b.ball((0, 0.05, 0.47), (0.66, 0.85, 0.2), sk2)
    b.tube([(0, -0.6, 0.52), (0, -0.85, 0.55), (0, -1.02, 0.66), (0, -1.16, 0.77)], [0.2, 0.165, 0.135, 0.12], sk)
    for y, a in ((-0.55, -0.12), (0.62, 0.12)):
        b.tube([(0.42, y * 0.85, 0.5), (0.62, y, 0.36), (0.66, y + a, 0.14), (0.665, y + a, 0.05)], [0.17, 0.165, 0.13, 0.135], sk, sym=True)
        b.ball((0.665, y + a - 0.03, 0.035), (0.14, 0.15, 0.05), sk, k=0.05, sym=True)

    def paint(P, N, C):
        n = fbm(P, 7, 4)
        C = mix(C, col("#4c5a40"), smooth(0.45, 0.7, n) * 0.7)
        return mix(C, col("#3a3a2a"), smooth(0.12, 0.0, P[:, 2]) * 0.6)

    def nhan(P, N):
        w = np.sin(P[:, 1] * 95 + 6 * fbm(P, 6, 3)) * (P[:, 1] < -0.62) * (P[:, 1] > -1.1)
        lg = np.sin(P[:, 2] * 85 + 5 * fbm(P, 7, 3, 3)) * (np.abs(P[:, 0]) > 0.45) * smooth(0.05, 0.12, P[:, 2])
        return 0.0075 * w + 0.005 * lg + 0.012 * (fbm(P, 9, 3) - 0.5)

    b.mesh("scale", paint, nhan, name="Than", scale=44, rough=0.75)
    # mai: mỗi tấm sừng một chóp, rãnh giữa các tấm
    ctr = [(0, y) for y in (-0.74, -0.36, 0.04, 0.44, 0.8)] + [(s * x, y) for s in (1, -1) for x, y in ((0.4, -0.56), (0.46, -0.17), (0.46, 0.25), (0.38, 0.63))]
    nm = 26
    mar = [(0.745 * math.sin(a), 0.03 + 0.97 * math.cos(a)) for a in (np.arange(nm) + 0.5) * math.tau / nm]
    ctr = np.array(ctr + mar)
    nu, nv = 170, 300
    u = np.linspace(0.004, 1, nu)
    ph = np.linspace(0, math.tau, nv, endpoint=False)
    rx, ry = 0.78, 1.02
    XY = np.stack([rx * u[:, None] * np.sin(ph), 0.03 + ry * u[:, None] * np.cos(ph)], -1)
    d = np.linalg.norm(XY[:, :, None] - ctr[None, None], axis=-1)
    o = np.sort(d, -1)
    k = np.argmin(d, -1)
    e = (o[..., 1] - o[..., 0])
    big = k < 13
    pk = np.where(big, 0.11, 0.05) * np.clip(1 - o[..., 0] / np.where(big, 0.24, 0.13), 0, 1) ** 1.25
    ring = 0.0035 * np.sin(o[..., 0] * 150) * smooth(0.02, 0.06, e)
    W3 = np.concatenate([XY, np.zeros((nu, nv, 1))], -1)
    gr = 0.022 * (smooth(0.0, 0.035, e) - 1)
    Z = 0.40 + 0.63 * (1 - u[:, None] ** 2.5) ** 0.75 + pk + ring + gr + 0.012 * (fbm(W3, 8, 4) - 0.5)
    fl = smooth(0.9, 1.0, u)[:, None]
    X = np.concatenate([XY * (1 + 0.05 * fl[..., None] * (1 + 0.5 * np.cos(ph * nm)[None, :, None])), Z[..., None]], -1)
    tone = np.random.default_rng(3).uniform(0.75, 1.25, len(ctr))[k]
    C = col("#4a4a34") * tone[..., None]
    C = C + (col("#8f7a44") - C) * (np.clip(pk / 0.11, 0, 1) * 0.65)[..., None]
    C = C * (0.35 + 0.65 * smooth(0.0, 0.04, e))[..., None] * (0.82 + 0.22 * np.sin(o[..., 0] * 150))[..., None]
    mo = smooth(0.5, 0.68, fbm(W3 + [0, 0, 5], 3.2, 4)) * smooth(1.0, 0.6, u)[:, None]
    C = C + (col("#6f8a3c") * (0.5 + fbm(W3, 40, 2))[..., None] - C) * mo[..., None] * 0.9
    m = Hard()
    m.grid(X[:, ::-1], C[:, ::-1], wrap=True)
    r2 = np.linspace(1.0, 0.72, 8)
    Y = np.stack([np.stack([rx * 1.05 * q * np.sin(ph), 0.03 + ry * 1.05 * q * np.cos(ph), np.full(nv, 0.40 - 0.05 * math.sin((1 - q) * 9))], -1) for q in r2])
    m.grid(Y[:, ::-1], col("#8a7d50"), wrap=True)
    m.mesh("stone", "Mai", scale=20)
    # đầu chim
    h = Soft(0.0048, 0.045)
    h.ball((0, -1.2, 0.8), (0.105, 0.135, 0.1), sk)
    h.ball((0.05, -1.22, 0.79), (0.065, 0.09, 0.07), sk, sym=True)
    h.tube([(0.035, -1.3, 0.873), (0.08, -1.235, 0.892), (0.1, -1.14, 0.885)], [0.022, 0.03, 0.012], "#5d6848", k=0.02, sym=True)
    h.tube([(0, -1.27, 0.8), (0, -1.33, 0.79)], [0.085, 0.066], sk)
    h.eye((0.078, -1.272, 0.832), 0.0245, (0.85, -0.8, 0.05), "#ff9a1e", sk, open=0.62, tilt=14, pupil=0.4, glow=0.5, sclera="#2a1a10", iris_size=1.15)
    h.mesh("scale", paint, lambda P, N: 0.004 * (fbm(P, 24, 3) - 0.5), name="Dau", scale=60, rough=0.7)
    q = Soft(0.0042, 0.02)                      # mỏ
    q.tube([(0, -1.29, 0.812), (0, -1.39, 0.812), (0, -1.47, 0.775), (0, -1.49, 0.70)], [0.074, 0.058, 0.036, 0.004], "#d9a33a", flat=((1, 0, 0), 0.82))
    q.tube([(0, -1.27, 0.742), (0, -1.37, 0.728), (0, -1.435, 0.735)], [0.062, 0.043, 0.014], "#b9822a", k=0.004, flat=((1, 0, 0), 0.9))
    q.tube([(0.075, -1.27, 0.768), (0.052, -1.36, 0.764), (0.03, -1.43, 0.75)], [0.005, 0.006, 0.005], "#2a140c", k=0.005, sym=True, op="sub", stain=0.006)
    q.ball((0.036, -1.37, 0.828), (0.008, 0.013, 0.006), "#1a100a", k=0.004, sym=True, op="sub", stain=0.004)
    q.mesh("horn", lambda P, N, C: mix(C, col("#3a2a1c"), smooth(-1.42, -1.485, P[:, 1]) * 0.9), name="Mo", rough=0.32)
    # đuôi rắn
    t = Hard()

    def van(u, s, t):
        return "#33402a", smooth(0.25, 0.45, np.abs(((s * 9) % 1) - 0.5) * 2 * 0 + np.sin(s * 40) * 0.5 + 0.2) * smooth(2.0, 1.5, t) * 0.85

    path = [(0, 0.85, 0.45), (0.05, 1.08, 0.36), (0.16, 1.28, 0.24), (0.2, 1.5, 0.28), (0.08, 1.62, 0.5), (0.0, 1.56, 0.74), (0.0, 1.62, 0.9), (0, 1.72, 0.94)]
    than_ran(t, path, [0.13, 0.105, 0.085, 0.074, 0.064, 0.054, 0.047, 0.04], sk, "#9aa070", sk2, nu=700, nv=84, hang=26, dai=0.026, sau=0.007, van=van, up=(0, -0.3, 1))
    t.mesh("skin", "Duoi", rough=0.4, scale=60)
    r = Soft(0.0042, 0.03)
    r.ball((0, 1.75, 0.945), (0.056, 0.07, 0.038), sk)
    r.ball((0.038, 1.735, 0.935), (0.035, 0.05, 0.03), sk, sym=True)
    r.tube([(0, 1.79, 0.94), (0, 1.86, 0.925)], [0.04, 0.022], sk, flat=((0, 0, 1), 0.75))
    r.tube([(0, 1.75, 0.905), (0, 1.85, 0.9)], [0.036, 0.016], sk2, k=0.006, flat=((0, 0, 1), 0.6))
    r.tube([(0.05, 1.77, 0.913), (0.028, 1.83, 0.911), (0, 1.88, 0.91)], [0.004, 0.005, 0.005], "#2a0c0c", k=0.004, sym=True, op="sub", stain=0.005)
    r.eye((0.038, 1.798, 0.958), 0.0125, (1, 0.7, 0.2), "#ff5a2a", sk, open=0.7, tilt=-10, pupil=0.95, slit=True, glow=0.6, sclera="#b03010", iris_size=1.5)
    r.mesh("scale", None, name="DauRan", scale=70, rough=0.4)
    c = Hard()                                  # móng
    for y, a in ((-0.55, -0.12), (0.62, 0.12)):
        for i in range(5):
            w = math.radians(-90 + (i - 2) * 33 + 12)
            o = np.array([0.665 + 0.125 * math.cos(w), y + a - 0.03 + 0.135 * math.sin(w), 0.04])
            dd = np.array([math.cos(w), math.sin(w), 0])
            c.tube([o - dd * 0.02, o + dd * 0.035 + [0, 0, 0.004], o + dd * 0.07 + [0, 0, -0.03]], [0.029, 0.025, 0.003], "#8f7d58", "#3a3022", seg=14, n=12)
    c.mirror().mesh("horn", "Mong")
    # sen, đá, cỏ trên mai
    l = Hard()
    for (x, y, rr) in ((0.12, 0.3, 0.17), (-0.2, 0.42, 0.13), (-0.32, 0.12, 0.11), (0.33, 0.52, 0.12)):
        z = 0.40 + 0.63 * (1 - math.hypot(x / rx, (y - 0.03) / ry) ** 2.5) ** 0.75 + 0.13 + 0.05 * g.random()
        a = np.linspace(0.12, math.tau - 0.12, 40)
        uu = np.linspace(0.02, 1, 8)
        XX = np.stack([x + rr * uu[:, None] * np.cos(a), y + rr * uu[:, None] * np.sin(a), z + 0.02 * uu[:, None] ** 2 + 0.008 * np.cos(a * 9) * uu[:, None]], -1)
        l.grid(XX, mix(col("#8fbf5a"), col("#2f6e38"), np.repeat(uu, 40)).reshape(8, 40, 3) * (0.85 + 0.15 * np.abs(np.cos(a * 9)))[None, :, None])
        l.tube([(x, y, z - 0.2), (x, y, z)], [0.008, 0.007], "#3a6a34", seg=8, n=5)
    l.mesh("leaf", "LaSen")
    s = Hard()
    for (x, y, z, rr) in ((-0.06, 0.2, 1.36, 0.1), (0.24, 0.12, 1.22, 0.065)):
        s.tube([(x, y, 1.0), (x + 0.02, y, (1 + z) / 2), (x, y, z)], [0.01, 0.009, 0.009], "#3f7038", seg=8, n=8)
        for j, (n, op, q0) in enumerate(((8, 0.95, 1.0), (8, 0.6, 0.95), (6, 0.28, 0.8))):
            for i in range(n):
                a = (i + 0.5 * (j % 2)) * math.tau / n
                s.blade((x, y, z), (math.cos(a) * op, math.sin(a) * op, 1.05 - op * 0.6), (-math.cos(a), -math.sin(a), 0.6), rr * 1.25 * q0, rr * 0.68, "#fdeef2", "#e77fa4", bend=-0.3, camber=-0.35, nu=11, nv=7, shape="petal")
        s.lathe([(0.001, 0.02), (rr * 0.2, 0.022), (rr * 0.22, 0.03), (rr * 0.1, -0.005)], ["#c9b23a", "#c9b23a", "#e8d060", "#8a9a3a"], c=(x, y, z + 0.01), seg=18, glow=0.1)
    s.mesh("leaf", "HoaSen")
    st = Hard()
    for i in range(16):
        a, q = g.random() * math.tau, g.uniform(0.3, 0.85)
        x, y = rx * q * math.sin(a), 0.03 + ry * q * math.cos(a)
        z = 0.40 + 0.63 * (1 - q ** 2.5) ** 0.75
        st.rock((x, y, z + 0.02), g.uniform(0.03, 0.065, 3), "#77786a", R=rot(*g.uniform(0, 360, 3)), seed=i)
    st.mesh("stone", "Da")
    k = Hard()
    for i in range(130):
        a, q = g.random() * math.tau, g.uniform(0.35, 0.92)
        x, y = rx * q * math.sin(a), 0.03 + ry * q * math.cos(a)
        z = 0.40 + 0.63 * (1 - q ** 2.5) ** 0.75
        k.blade((x, y, z), (g.normal() * 0.5 + math.sin(a) * 0.5, g.normal() * 0.5 + math.cos(a) * 0.5, 1), g.normal(size=3), g.uniform(0.06, 0.15), 0.012, "#4c6a2a", "#9ab552", bend=0.35, nu=6, nv=3, shape="spike")
    k.mesh("leaf", "Co")


# ================================================================ Linh Thạch Khoáng Động
XANH, XANH2 = "#0f4f92", "#4db4ea"


def cum_tinh_the(h, o, d, n, L, r, g, c1=XANH, c2=XANH2, spread=0.55, glow=0.1, glow2=0.7):
    d = unit(d)
    for i in range(n):
        e = unit(d + g.normal(size=3) * spread * (0.25 if i == 0 else 1))
        k = 1.0 if i == 0 else g.uniform(0.35, 0.8)
        h.crystal(np.asarray(o, float) + g.normal(size=3) * r * (0.2 if i == 0 else 0.9) - e * L * 0.12, e, L * k, r * (0.6 + 0.4 * k), c1, c2, glow=glow, glow2=glow2)


@quai("thach_khoi", "Thạch Khôi", head=((0, -0.28, 1.58), 0.42), vung=LTK, hang="Thường", canh_gioi="Luyện Khí 5–8",
      goc="Khôi lỗi đá canh mỏ: đá mỏ xám ghép quanh lõi linh thạch, tỉ lệ vai và tay theo khỉ đột",
      moc=[(1.6, "mắt"), (1.4, "vai"), (0.78, "hông")],
      mau=[("#6c6a66", "đá"), ("#46433f", "đá tối"), ("#2a78b8", "tinh thạch"), ("#7fe4ff", "lõi sáng"), ("#7a4a2a", "quặng sắt")],
      chu_y=["Mỗi khối đá là một mảnh cứng, gắn thẳng vào xương, không co giãn da.",
             "Khớp là lõi phát sáng xanh, lộ ra khi cử động.",
             "Tay dài quá gối, nắm đấm to bằng ngực người chơi.",
             "Tinh thạch trên lưng là điểm yếu, vỡ được khi đánh từ sau."],
      hanh_vi="Chậm, giáp dày. Giơ hai tay đập đất tạo vòng chấn động, ném đá khi ở xa.", roi="Linh thạch, lõi khôi lỗi, quặng sắt")
def thach_khoi():
    g = np.random.default_rng(31)
    b = Soft(0.011, 0.05)                       # lõi khớp phát sáng
    b.tube([(0, 0, 0.72), (0, 0, 1.0), (0, 0, 1.35), (0, -0.16, 1.55)], [0.16, 0.17, 0.24, 0.1], "#1c1f24")
    b.tube([(0.3, 0, 1.38), (0.6, 0, 1.38), (0.72, 0, 1.1), (0.78, -0.05, 0.8), (0.8, -0.1, 0.5)], [0.16, 0.14, 0.1, 0.12, 0.13], "#1c1f24", sym=True)
    b.tube([(0.16, 0, 0.76), (0.23, 0, 0.58), (0.25, 0, 0.32), (0.26, -0.03, 0.1)], [0.13, 0.12, 0.11, 0.1], "#1c1f24", sym=True)
    b.mesh("lava", name="Loi", c1="#06224a", c15="#1478d8", c2="#7fdcff", scale=9, power=1.7, width=0.05, nguoi=6)
    h = Hard()
    st, dk = "#6c6a66", "#55524d"

    def da(c, r, color=st, seed=0, rx=0, ry=0, rz=0, res=2.4, cut=11):
        h.rock(c, r, color, R=rot(rx, ry, rz), seed=seed, cut=cut, rough=0.2, res=res)

    # hai bên khác nhau một chút cho giống đá thật
    for s in (1, -1):
        q = 0 if s > 0 else 50
        da((s * 0.27, -0.06, 0.085), (0.17, 0.235, 0.095), dk, 1 + q)
        for i in range(3):
            da((s * (0.17 + i * 0.1), -0.27, 0.055), (0.05, 0.075, 0.05), dk, 60 + i + q, res=1.4)
        da((s * 0.255, 0.0, 0.31), (0.15, 0.16, 0.17), st, 2 + q, rz=s * 14)
        da((s * 0.25, -0.13, 0.42), (0.1, 0.07, 0.1), dk, 3 + q, rx=-12, res=1.6)
        da((s * 0.225, 0.0, 0.6), (0.165, 0.18, 0.145), st, 4 + q, ry=s * 12)
        da((s * 0.61, 0.0, 1.44), (0.25, 0.27, 0.21), st, 5 + q, ry=s * 18)
        da((s * 0.66, -0.02, 1.62), (0.16, 0.2, 0.09), dk, 6 + q, ry=s * 26)
        da((s * 0.725, 0.0, 1.13), (0.135, 0.15, 0.145), dk, 7 + q, ry=-s * 8)
        da((s * 0.785, -0.05, 0.8), (0.195, 0.205, 0.2), st, 8 + q, ry=-s * 5)
        da((s * 0.9, -0.05, 0.86), (0.09, 0.14, 0.17), dk, 9 + q, ry=-s * 6, res=1.8)
        da((s * 0.8, -0.1, 0.47), (0.17, 0.18, 0.13), st, 10 + q)
        for i in range(4):
            da((s * (0.69 + i * 0.075), -0.25 + 0.02 * abs(i - 1.5), 0.44), (0.042, 0.07, 0.06), dk, 70 + i + q, res=1.4)
            da((s * (0.69 + i * 0.075), -0.265 + 0.02 * abs(i - 1.5), 0.345), (0.038, 0.055, 0.055), st, 80 + i + q, res=1.4)
        da((s * 0.61, -0.2, 0.42), (0.05, 0.075, 0.06), dk, 11 + q, rz=s * 30, res=1.4)
        da((s * 0.215, -0.26, 1.33), (0.2, 0.12, 0.19), st, 12 + q, rz=-s * 14, rx=6)
        da((s * 0.24, -0.16, 1.1), (0.15, 0.13, 0.1), dk, 13 + q, rz=-s * 10, res=1.8)
        da((s * 0.36, 0.05, 1.2), (0.13, 0.22, 0.18), dk, 14 + q)
        da((s * 0.2, 0.0, 0.8), (0.14, 0.2, 0.1), st, 15 + q, ry=s * 14, res=1.8)
    da((0, 0.14, 1.36), (0.42, 0.2, 0.28), st, 20)
    da((0, 0.17, 1.6), (0.3, 0.18, 0.13), dk, 21)
    da((0, 0.1, 1.02), (0.26, 0.16, 0.13), st, 22)
    da((0, -0.13, 0.95), (0.13, 0.1, 0.1), st, 23, res=1.8)
    da((0, -0.16, 0.76), (0.12, 0.09, 0.1), dk, 24, res=1.8)
    da((0, -0.22, 1.665), (0.17, 0.18, 0.09), st, 25)
    da((0, -0.385, 1.655), (0.155, 0.055, 0.045), dk, 26, rx=-10)
    da((0, -0.29, 1.505), (0.13, 0.13, 0.06), dk, 27)
    da((0, -0.41, 1.565), (0.035, 0.035, 0.06), st, 28, res=1.4)
    for s in (1, -1):
        da((s * 0.115, -0.32, 1.565), (0.05, 0.09, 0.075), st, 29 + s, res=1.4)

    def paint(V, C):
        n = fbm(V, 6, 4)
        C = mix(C, col("#7a4a2a"), smooth(0.58, 0.72, fbm(V, 3.5, 4, 8)) * 0.6)
        C = mix(C, col("#9a9890"), smooth(0.55, 0.8, n) * 0.5)
        v = np.abs(2 * fbm(V * [1, 1, 2.2], 5, 3, 4) - 1)      # mạch tinh thạch chạy trong đá
        return mix(C, col("#3f9cc8"), smooth(0.022, 0.008, v) * smooth(0.52, 0.6, fbm(V, 2.2, 2, 2)) * 0.8)

    h.mesh("stone", "Da", paint=paint, scale=12)
    e = Hard()
    e.ball((0.062, -0.375, 1.605), (0.036, 0.02, 0.013), "#8ff0ff", R=rot(0, 14, 0), glow=7)
    e.mirror().mesh("glow", "Mat")
    c = Hard()
    cum_tinh_the(c, (0, -0.33, 1.28), (0, -1, 0.1), 7, 0.13, 0.04, g, glow=0.8, glow2=2.0, spread=0.7)
    cum_tinh_the(c, (0.62, 0.08, 1.62), (0.35, 0.25, 1), 8, 0.42, 0.06, g)
    cum_tinh_the(c, (-0.66, 0.1, 1.6), (-0.5, 0.35, 1), 5, 0.26, 0.045, g)
    cum_tinh_the(c, (0.12, 0.27, 1.6), (0.1, 0.75, 1), 9, 0.5, 0.07, g)
    cum_tinh_the(c, (-0.22, 0.28, 1.4), (-0.3, 1, 0.55), 7, 0.36, 0.055, g)
    cum_tinh_the(c, (0.95, 0.0, 0.86), (1, 0.1, 0.4), 5, 0.2, 0.035, g)
    cum_tinh_the(c, (-0.3, -0.1, 0.47), (-0.6, -1, 0.4), 4, 0.12, 0.025, g)
    c.mesh("crystal", "TinhThach")


@quai("tinh_thu", "Tinh Thử", head=((0, -0.24, 0.15), 0.13), vung=LTK, hang="Thường", canh_gioi="Luyện Khí 5–8",
      goc="Dựng theo chuột cống và chuột má túi thật; Sơn Hải Kinh, Bắc Sơn Kinh có Phi Thử, Nhĩ Thử cùng họ chuột",
      moc=[(0.165, "mắt")],
      mau=[("#6b5a4c", "lông"), ("#b8a48c", "bụng"), ("#c98f84", "tai, đuôi"), ("#2a78b8", "tinh thể"), ("#e0a030", "răng cửa")],
      chu_y=["Túi má phồng to, linh thạch bên trong hắt sáng qua da.",
             "Gai tinh thể mọc thành ba hàng dọc lưng, to dần về vai.",
             "Đuôi trụi lông, có vòng vảy, dài gần bằng thân.",
             "Chi trước có ngón rời để cầm đồ cướp được."],
      hanh_vi="Lao tới giật một viên linh thạch rồi chạy về hang. Đuổi kịp thì lấy lại được.", roi="Linh thạch, răng chuột")
def tinh_thu():
    g = np.random.default_rng(17)
    gr, be, pk = "#6b5a4c", "#b8a48c", "#c98f84"
    b = Soft(0.0036, 0.035)
    b.ball((0, 0.1, 0.125), (0.082, 0.12, 0.095), gr)
    b.ball((0, -0.03, 0.12), (0.066, 0.12, 0.08), gr)
    b.tube([(0, -0.1, 0.13), (0, -0.19, 0.145)], [0.062, 0.046], gr)
    b.ball((0.062, 0.12, 0.085), (0.035, 0.068, 0.062), gr, sym=True, k=0.025)
    b.tube([(0.07, 0.17, 0.05), (0.075, 0.15, 0.018), (0.078, 0.08, 0.011)], [0.02, 0.012, 0.0095], pk, k=0.012, sym=True)
    b.tube([(0.05, -0.1, 0.09), (0.058, -0.085, 0.05), (0.056, -0.11, 0.016)], [0.026, 0.015, 0.009], gr, k=0.018, sym=True, c2=pk)
    h = Soft(0.0021, 0.022)
    h.ball((0, -0.21, 0.152), (0.04, 0.052, 0.038), gr)
    h.tube([(0, -0.23, 0.148), (0, -0.29, 0.134), (0, -0.325, 0.127)], [0.034, 0.02, 0.0125], gr)
    h.ball((0.037, -0.218, 0.122), (0.032, 0.045, 0.034), be, k=0.015, sym=True)
    h.ball((0.009, -0.315, 0.124), (0.0105, 0.015, 0.0095), be, k=0.006, sym=True)
    h.tube([(0, -0.24, 0.115), (0, -0.3, 0.112)], [0.02, 0.0085], be, k=0.006)
    h.tube([(0.028, -0.18, 0.18), (0.047, -0.168, 0.208), (0.056, -0.162, 0.224)], [0.017, 0.0245, 0.016], pk, k=0.008, flat=((0.5, -1, 0.1), 0.2), sym=True)
    h.tube([(0.034, -0.186, 0.19), (0.05, -0.176, 0.208), (0.058, -0.17, 0.222)], [0.009, 0.017, 0.01], "#a8665c", k=0.005, flat=((0.5, -1, 0.1), 0.25), sym=True, op="sub", stain=0.004)
    h.eye((0.0265, -0.2555, 0.165), 0.0098, (0.9, -0.75, 0.25), "#3a1408", gr, open=0.88, tilt=8, pupil=0.7, glow=0.0, sclera="#1a0a06", iris_size=1.5, rim="#1c1210")

    def paint(P, N, C):
        n = fbm(P, 24, 3)
        C = mix(C, C * 0.5, smooth(0.13, 0.2, P[:, 2]) * (P[:, 1] > -0.3) * (0.4 + 0.6 * n) * (P[:, 2] < 0.215))
        return mix(C, col(be), smooth(0.075, 0.045, P[:, 2]) * (np.abs(P[:, 0]) < 0.05) * 0.8)

    body, head = b.mesh("under", paint, name="Than"), h.mesh("skin", paint, name="Dau", scale=90)

    def flow(P):
        f = np.stack([0.25 * np.sign(P[:, 0]), np.ones(len(P)), np.full(len(P), -0.45)], 1)
        l = smooth(0.06, 0.035, P[:, 2])[:, None]
        return f * (1 - l) + np.array([0, -0.3, -1.0]) * l

    def length(P, N):
        x, y, z = P.T
        L = np.where(z < 0.03, 0.0, 0.017)
        L = np.where((z < 0.055) & (np.abs(x) > 0.04), 0.006, L)
        f = smooth(-0.17, -0.25, y)
        L = L * (1 - f) + 0.0052 * f
        L = np.where((z > 0.192) & (y < -0.13) & (np.abs(x) > 0.03), 0.0014, L)
        L = np.where(y < -0.322, 0.0, L)
        tui = np.exp(-(((np.abs(x) - 0.06) / 0.018) ** 2 + ((y + 0.22) / 0.03) ** 2 + ((z - 0.12) / 0.025) ** 2))
        return (L * (1 - 0.8 * tui)) * (1 - quanh_mat(P, (0.0285, -0.258, 0.166), 0.0112))

    o = dict(radius=0.00042, clump=0.010, clumping=0.55, tip=1.55, root=0.45, droop=0.1)
    fur(body, 150000, lambda P, N: length(P, N) * (P[:, 1] > -0.21), flow, lift=0.3, **o)
    fur(head, 70000, length, flow, lift=0.2, seed=5, **o)
    t = Hard()                                  # đuôi vòng vảy
    P = spline([(0, 0.2, 0.1), (0.03, 0.3, 0.05), (0.09, 0.4, 0.018), (0.07, 0.52, 0.012), (-0.02, 0.6, 0.012), (-0.08, 0.68, 0.03)], 260)
    r = np.linspace(0.017, 0.0022, 261) * (1 + 0.09 * np.sign(np.sin(np.arange(261) * 0.9)))
    t.tube(P, r, pk, "#9a6a60", seg=20, n=520)
    t.mesh("skin", "Duoi", scale=120)
    m = Hard()
    for x, y, L in ((0.078, 0.075, 0.034), (0.056, -0.115, 0.024)):
        for i in range(5):
            a = math.radians((i - 2) * 22 + 6)
            d = np.array([math.sin(a), -math.cos(a), 0])
            o0 = np.array([x, y, 0.011])
            m.tube([o0, o0 + d * L * 0.55 + [0, 0, 0.006], o0 + d * L + [0, 0, -0.006]], [0.0052, 0.0042, 0.0034], pk, seg=10, n=8)
            q = o0 + d * L + [0, 0, -0.005]
            m.crystal(q - d * 0.003, d + [0, 0, -0.45], 0.013, 0.0026, XANH, XANH2, sides=5, glow=0.1)
    m.mirror().mesh("skin", "Ngon", scale=100)
    n = Hard()
    n.ball((0, -0.338, 0.1315), (0.0068, 0.006, 0.0055), "#b5685e")
    n.mesh("wet", "Mui")
    n = Hard()
    n.tube([(0.0034, -0.318, 0.119), (0.0036, -0.327, 0.107), (0.0034, -0.322, 0.094)], [0.0034, 0.0033, 0.0022], "#e0a030", "#f0d080", seg=10, n=10)
    n.tube([(0.0028, -0.3, 0.108), (0.003, -0.311, 0.109), (0.003, -0.315, 0.1155)], [0.0028, 0.0026, 0.0016], "#e0a030", "#f0d080", seg=10, n=8)
    n.mirror().mesh("horn", "Rang")
    w = Hard()
    for s in (1, -1):
        for i in range(8):
            a = math.radians(-28 + i * 9)
            w.tube([(s * 0.011, -0.318, 0.125 + 0.0008 * i), (s * 0.045, -0.325 + 0.004 * i, 0.125 + 0.035 * math.sin(a)), (s * 0.075, -0.3 + 0.006 * i, 0.115 + 0.075 * math.sin(a))],
                   [0.0004, 0.0003, 0.0001], "#e8e0d4", seg=5, n=8)
    w.mesh("skin", "Rau")
    c = Hard()                                  # gai tinh thể
    for i in range(11):
        y = -0.15 + i * 0.032
        z = 0.2 + 0.012 * math.sin((y + 0.1) * 9)
        k = 0.55 + 0.45 * math.sin(math.pi * (i + 1.2) / 12)
        c.crystal((g.normal() * 0.004, y, z - 0.012), (g.normal() * 0.1, 0.45, 1), 0.085 * k * g.uniform(0.6, 1.25), 0.0125 * k, XANH, XANH2, glow=0.12, glow2=0.8)
        for s in (1, -1):
            c.crystal((s * 0.036, y + 0.014, z - 0.022), (s * (0.65 + g.normal() * 0.12), 0.5, 0.9), 0.06 * k * g.uniform(0.4, 1.35), 0.0085 * k, XANH, XANH2, glow=0.12, glow2=0.8)
    for s in (1, -1):                           # linh thạch trong túi má
        c.crystal((s * 0.058, -0.222, 0.108), (s * 0.5, -0.2, 1), 0.03, 0.0095, XANH, XANH2, glow=1.0, glow2=1.6)
    c.mesh("crystal", "TinhThe")


def mang(h, A, B, sag=0.16, bulge=0.03, nrm=(0, 1, 0), c1="#2c0a0c", c2="#6a1d1a", nu=70, nv=44, end=1.0):
    """Màng cánh căng giữa hai đường A và B, mép ngoài lõm."""
    A, B = spline(A, 60), spline(B, 60)
    u, t = np.linspace(0, end, nu)[:, None], np.linspace(0, 1, nv)[None]
    k = np.clip(u * (1 - sag * 4 * t * (1 - t) * u), 0, 1) * 60
    i = np.minimum(k.astype(int), 59)
    f = (k - i)[..., None]
    X = (A[i] * (1 - f) + A[i + 1] * f) * (1 - t)[..., None] + (B[i] * (1 - f) + B[i + 1] * f) * t[..., None]
    X = X + (np.sin(math.pi * t) * u)[..., None] * bulge * np.asarray(nrm, float)
    v = np.minimum(np.abs(2 * fbm(X, 8, 2, 5) - 1) * 1.6, np.abs(2 * fbm(X, 19, 2, 9) - 1) * 2.2)
    C = col(c1) + (col(c2) - col(c1)) * (0.25 + 0.75 * fbm(X, 7, 3))[..., None]
    C = C * (0.3 + 0.7 * smooth(0.0, 0.13, v))[..., None] * (0.5 + 0.5 * np.sin(math.pi * np.clip(t, 0.03, 0.97)) ** 0.5)[..., None]
    h.grid(X, C)


@quai("huyet_buc", "Huyết Bức", bay=True, head=((0, -0.08, 1.02), 0.2), vung=LTK, hang="Thường", canh_gioi="Luyện Khí 5–8",
      goc="Dựng theo dơi quỷ hút máu thật: lá mũi, tai nhọn, cánh là bàn tay có màng",
      moc=[(1.03, "mắt"), (0.95, "vai")],
      mau=[("#3a1518", "lông"), ("#7d1c1e", "bờm cổ"), ("#8c2022", "màng cánh"), ("#2a1414", "xương ngón"), ("#ff3b2e", "mắt")],
      chu_y=["Cánh gồm vai, khuỷu, cổ tay và 4 ngón dài; màng căng giữa các ngón.",
             "Ngón cái ngắn có vuốt móc ở cổ tay, dùng để bám trần hang.",
             "Màng là lưới phẳng hai mặt, gân máu vẽ bằng texture trong suốt.",
             "Chân nhỏ, vuốt cong ra sau, màng đuôi nối hai chân."],
      hanh_vi="Treo ngược trên trần hang, bay chập chờn rồi bám vào hút linh lực.", roi="Cánh dơi, huyết châu")
def huyet_buc():
    fu, ru = "#3a1518", "#7d1c1e"
    b = Soft(0.0042, 0.035)
    b.ball((0, 0, 0.88), (0.08, 0.07, 0.11), fu)
    b.ball((0, 0.005, 0.77), (0.055, 0.052, 0.09), fu)
    b.ball((0.055, 0, 0.935), (0.04, 0.045, 0.045), fu, sym=True)
    b.tube([(0, -0.01, 0.95), (0, -0.04, 1.0)], [0.055, 0.05], ru)
    b.tube([(0.03, 0.01, 0.7), (0.06, 0.0, 0.63), (0.075, 0.03, 0.56)], [0.026, 0.015, 0.0095], fu, k=0.015, sym=True)
    h = Soft(0.0023, 0.02)
    h.ball((0, -0.06, 1.025), (0.052, 0.056, 0.05), fu)
    h.ball((0, -0.105, 1.008), (0.03, 0.03, 0.025), "#6b3a36", k=0.018)
    h.ball((0.015, -0.12, 1.0), (0.016, 0.016, 0.013), "#6b3a36", k=0.008, sym=True)
    h.tube([(0, -0.07, 0.975), (0, -0.118, 0.976)], [0.026, 0.013], "#5a2e2c", k=0.006)
    h.ball((0.0, -0.126, 0.99), (0.017, 0.018, 0.0065), "#1a0606", k=0.004, op="sub", stain=0.004)
    h.tube([(0, -0.128, 1.012), (0, -0.126, 1.032), (0, -0.112, 1.056)], [0.0135, 0.0125, 0.002], "#8a4a44", k=0.005, flat=((0, -1, 0.3), 0.3))
    h.ball((0.006, -0.139, 1.012), (0.0032, 0.005, 0.004), "#160606", k=0.002, sym=True, op="sub", stain=0.003)
    h.tube([(0.034, -0.05, 1.058), (0.058, -0.04, 1.12), (0.078, -0.03, 1.185)], [0.027, 0.028, 0.002], fu, k=0.012, flat=((0.35, -1, 0), 0.28), sym=True)
    h.tube([(0.038, -0.066, 1.07), (0.06, -0.052, 1.12), (0.076, -0.038, 1.168)], [0.016, 0.0205, 0.002], "#8a3a36", k=0.006, flat=((0.35, -1, 0), 0.35), sym=True, op="sub", stain=0.005)
    h.eye((0.0275, -0.1035, 1.033), 0.0092, (0.55, -1, 0.1), "#ff3b2e", "#4a201e", open=0.52, tilt=22, pupil=0.3, glow=1.2, sclera="#7a1010", iris_size=1.4)
    body, head = b.mesh("under", name="Than"), h.mesh("skin", name="Dau", scale=90)

    def flow(P):
        return np.stack([0.4 * np.sign(P[:, 0]), np.full(len(P), 0.4), np.full(len(P), -1.0)], 1)

    def length(P, N):
        x, y, z = P.T
        L = np.where(z > 0.93, 0.036, 0.02)
        L = np.where(z < 0.67, 0.005, L)
        return L

    def lh(P, N):
        x, y, z = P.T
        L = 0.014 * smooth(-0.1, -0.06, y) + 0.003
        L = np.where(z > 1.075, 0.002, L)
        L = np.where(y < -0.108, 0.0014, L)
        return L * (1 - quanh_mat(P, (0.0295, -0.107, 1.034), 0.0105))

    cl = lambda P, N, C: mix(C, col(ru), smooth(0.9, 0.96, P[:, 2]) * smooth(1.03, 0.98, P[:, 2]) * 0.9)
    fur(body, 90000, length, flow, lift=0.35, radius=0.0006, clump=0.013, clumping=0.55, tip=1.7, root=0.45, color=cl)
    fur(head, 45000, lh, lambda P: np.stack([0.4 * np.sign(P[:, 0]), np.ones(len(P)), np.where(P[:, 2] > 1.06, 1.0, 0.1)], 1), lift=0.3, radius=0.00045, clump=0.009, clumping=0.4,
        tip=1.7, root=0.5, seed=8)
    sh, el, wr = (0.06, 0.0, 0.945), (0.27, 0.04, 1.03), (0.47, -0.02, 1.22)
    f2 = [wr, (0.66, -0.01, 1.32), (0.86, 0.02, 1.35)]
    f3 = [wr, (0.74, 0.0, 1.25), (0.95, 0.03, 1.12), (1.03, 0.06, 0.93)]
    f4 = [wr, (0.62, 0.02, 1.07), (0.73, 0.05, 0.86), (0.75, 0.08, 0.68)]
    f5 = [wr, (0.47, 0.05, 1.0), (0.47, 0.08, 0.78), (0.45, 0.1, 0.62)]
    m = Hard()
    mang(m, f2, f3, 0.05, 0.02, end=0.99)
    mang(m, f3, f4, 0.2, 0.045)
    mang(m, f4, f5, 0.22, 0.045)
    mang(m, [el, wr, *f5[1:]][1:], [el, (0.2, 0.05, 0.86), (0.13, 0.05, 0.7), (0.08, 0.035, 0.57)], 0.24, 0.05)
    mang(m, [el, (0.2, 0.05, 0.86), (0.13, 0.05, 0.7), (0.08, 0.035, 0.57)], [sh, (0.05, 0.035, 0.84), (0.045, 0.035, 0.7), (0.07, 0.032, 0.57)], 0.0, 0.015)
    mang(m, [sh, (0.22, -0.01, 1.07), wr], [sh, el, wr], 0.0, -0.015, end=0.999)
    mang(m, [(0, 0.04, 0.68), (0.04, 0.03, 0.62), (0.075, 0.03, 0.56)], [(0, 0.045, 0.68), (0, 0.06, 0.6), (0, 0.07, 0.54)], 0.12, 0.0)
    m.mirror().mesh("membrane", "Mang")
    x = Hard()
    x.tube([sh, (0.16, 0.025, 0.985), el], [0.026, 0.018, 0.013], fu, seg=14, n=16)
    x.ball(el, 0.0155, "#2a1414")
    x.tube([el, (0.37, 0.012, 1.125), wr], [0.0135, 0.0115, 0.0125], "#2a1414", "#3a1c1a", seg=14, n=16)
    x.ball(wr, 0.0155, "#2a1414")
    for f, k in ((f2, 0.75), (f3, 1), (f4, 0.95), (f5, 0.95)):
        x.tube(f, [0.0095 * k] + [0.0072 * k] * (len(f) - 2) + [0.002], "#2a1414", "#5a2a26", seg=10, n=36)
        for p in f[1:-1]:
            x.ball(p, 0.0088 * k, "#321816", seg=12, rings=8)
    x.tube([wr, (0.485, -0.05, 1.265)], [0.0095, 0.0068], "#2a1414", seg=10, n=6)
    x.mirror().mesh("skin", "Xuong", scale=70)
    v = Hard()
    v.tube([(0.485, -0.05, 1.262), (0.49, -0.075, 1.29), (0.487, -0.105, 1.278), (0.486, -0.112, 1.255)], [0.0072, 0.0062, 0.004, 0.0004], "#1a1012", seg=10, n=14)
    for i in range(4):
        dx = (i - 1.5) * 0.008
        o0 = np.array([0.075 + dx * 0.6, 0.03, 0.562])
        v.tube([o0, o0 + [dx, 0.004, -0.024], o0 + [dx * 1.5, 0.024, -0.036], o0 + [dx * 1.6, 0.036, -0.026]], [0.0042, 0.0036, 0.0028, 0.0003], "#1a1012", seg=8, n=12)
    v.mirror().mesh("horn", "Vuot")
    t = Hard()
    t.tube([(0.0095, -0.127, 0.996), (0.0105, -0.131, 0.982), (0.0095, -0.128, 0.965)], [0.0036, 0.0028, 0.0003], "#f3ead2", seg=9, n=9)
    t.tube([(0.0075, -0.122, 0.982), (0.008, -0.127, 0.99), (0.008, -0.126, 0.999)], [0.0028, 0.002, 0.0003], "#f3ead2", seg=8, n=6)
    t.tube([(0.003, -0.133, 0.996), (0.003, -0.134, 0.989)], [0.0017, 0.0005], "#f3ead2", seg=7, n=4)
    t.mirror().mesh("horn", "Rang")


# ================================================================ Huyền Tinh Sơn Mạch
def long_vu(h, part, n, L, W, flow, c1, c2, lift=0.14, mask=None, seed=3, camber=0.25, shape="feather", bend=0.05, tone=0.25):
    """Phủ lông vũ nhỏ lên một lưới Soft. L, W, c1, c2: số/màu hoặc hàm theo vị trí."""
    P, N, _ = K.rai(part, n, seed)
    if mask is not None:
        m = mask(P, N)
        P, N = P[m], N[m]
    f = lambda v: v(P) if callable(v) else np.broadcast_to(v, (len(P),))
    g = np.random.default_rng(seed)
    D = np.asarray(flow(P), float)
    D = unit(D - N * (D * N).sum(1, keepdims=True) + 1e-6)
    d = unit(D + g.normal(size=P.shape) * 0.08 + N * lift)
    l, w = f(L) * g.uniform(0.85, 1.15, len(P)), f(W)
    a = c1(P) if callable(c1) else np.repeat(col(c1)[None], len(P), 0)
    b = c2(P) if callable(c2) else np.repeat(col(c2)[None], len(P), 0)
    k = g.uniform(1 - tone, 1 + tone, len(P))
    for i in range(len(P)):
        h.blade(P[i] - D[i] * l[i] * 0.25, d[i], N[i], l[i], w[i], np.clip(a[i] * k[i], 0, 1), np.clip(b[i] * k[i], 0, 1), bend=bend, camber=camber, nu=6, nv=5, shape=shape)


@quai("tuyet_vien", "Tuyết Viên", head=((0, -0.2, 1.42), 0.32), vung=HTS, hang="Thường", canh_gioi="Luyện Khí 7–9",
      goc="Dựa theo Chu Yếm trong Sơn Hải Kinh, Tây Sơn Kinh: dáng vượn, đầu trắng, chân đỏ, thấy nó thì có binh đao",
      moc=[(1.46, "mắt"), (1.27, "vai"), (0.7, "háng")],
      mau=[("#eef0ee", "lông"), ("#a9b8c4", "lông tối"), ("#7a2a20", "tay, chân đỏ"), ("#3e4350", "da mặt"), ("#f0c040", "mắt")],
      chu_y=["Tỉ lệ khỉ đột: tay dài quá gối, lưng gù, vai rộng gấp đôi hông.",
             "Da bàn tay, bàn chân màu đỏ, không lông, ranh giới rõ.",
             "Lông dài nhất ở vai, cẳng tay và lưng; mặt, ngực gần như trụi.",
             "Bàn chân có ngón cái tách như bàn tay để leo vách."],
      hanh_vi="Đứng trên cao ném tảng băng, lại gần thì đấm liên tiếp và gầm làm chậm.", roi="Lông tuyết viên, huyền tinh, yêu đan trung phẩm")
def tuyet_vien():
    fu, sk, rd = "#eef0ee", "#3e4350", "#7a2a20"
    b = Soft(0.0092, 0.075)
    b.ball((0, 0.09, 0.74), (0.18, 0.16, 0.14), fu)
    b.ball((0, 0.02, 0.92), (0.2, 0.18, 0.18), fu)
    b.ball((0, 0.0, 1.15), (0.27, 0.19, 0.21), fu)
    b.ball((0.115, -0.13, 1.17), (0.115, 0.06, 0.085), sk, k=0.04, sym=True)
    b.ball((0, 0.12, 1.24), (0.24, 0.16, 0.17), fu)
    b.ball((0.3, 0.03, 1.25), (0.125, 0.13, 0.13), fu, sym=True)
    b.tube([(0.34, 0.03, 1.22), (0.45, 0.05, 1.02), (0.49, 0.03, 0.9)], [0.11, 0.105, 0.08], fu, sym=True)
    b.tube([(0.49, 0.03, 0.9), (0.545, -0.05, 0.7), (0.56, -0.09, 0.52)], [0.085, 0.092, 0.052], fu, sym=True)
    b.tube([(0, -0.02, 1.32), (0, -0.12, 1.4)], [0.14, 0.11], fu)
    b.tube([(0.12, 0.06, 0.7), (0.19, -0.05, 0.42)], [0.13, 0.095], fu, sym=True)
    b.tube([(0.19, -0.05, 0.42), (0.2, 0.03, 0.24), (0.2, 0.045, 0.1)], [0.09, 0.075, 0.05], fu, sym=True)
    body = b.mesh("under", lambda P, N, C: C, name="Than")
    # tay chân đỏ
    s = Soft(0.0055, 0.022)
    s.ball((0.565, -0.115, 0.46), (0.038, 0.056, 0.062), rd, sym=True)
    s.tube([(0.56, -0.09, 0.54), (0.563, -0.105, 0.48)], [0.046, 0.044], rd, sym=True)
    for i in range(4):
        y = -0.165 + i * 0.034
        l = (0.13, 0.145, 0.14, 0.115)[i]
        s.tube([(0.572, y + 0.005, 0.425), (0.588, y - 0.004, 0.425 - l * 0.45), (0.572, y - 0.002, 0.425 - l * 0.8), (0.55, y, 0.425 - l * 0.95)], [0.0185, 0.018, 0.0155, 0.011], rd, k=0.009, sym=True)
    s.tube([(0.552, -0.155, 0.475), (0.545, -0.205, 0.43), (0.54, -0.215, 0.385)], [0.02, 0.018, 0.012], rd, k=0.014, sym=True)
    s.tube([(0.2, 0.09, 0.045), (0.205, 0.0, 0.052), (0.215, -0.1, 0.034)], [0.042, 0.048, 0.043], rd, sym=True)
    s.tube([(0.2, 0.045, 0.13), (0.2, 0.04, 0.06)], [0.045, 0.045], rd, sym=True)
    for i in range(4):
        s.tube([(0.19 + i * 0.021, -0.115 + i * 0.008, 0.03), (0.193 + i * 0.026, -0.16 + i * 0.013, 0.027), (0.195 + i * 0.028, -0.19 + i * 0.016, 0.016)], [0.0165, 0.0155, 0.011], rd, k=0.008, sym=True)
    s.tube([(0.175, -0.04, 0.035), (0.14, -0.1, 0.027), (0.135, -0.135, 0.018)], [0.022, 0.0175, 0.012], rd, k=0.012, sym=True)
    s.mesh("skin", lambda P, N, C: mix(C, col("#4c100c"), smooth(0.4, 0.7, fbm(P, 26, 4)) * 0.75), lambda P, N: 0.0035 * (fbm(P, 45, 3) - 0.5), name="BanTay", scale=85, rough=0.6)
    n = Hard()
    for i in range(4):
        y, l = -0.165 + i * 0.034, (0.13, 0.145, 0.14, 0.115)[i]
        n.tube([(0.557, y, 0.425 - l * 0.92), (0.54, y, 0.425 - l * 1.05), (0.524, y, 0.425 - l * 1.06)], [0.0095, 0.007, 0.001], "#2a2422", seg=10, n=8)
        n.tube([(0.195 + i * 0.028, -0.187 + i * 0.016, 0.02), (0.196 + i * 0.029, -0.205 + i * 0.017, 0.018), (0.197 + i * 0.03, -0.222 + i * 0.018, 0.006)], [0.009, 0.0065, 0.001], "#2a2422", seg=10, n=8)
    n.mirror().mesh("horn", "Mong")
    # đầu
    h = Soft(0.0043, 0.04)
    h.ball((0, -0.17, 1.47), (0.098, 0.115, 0.105), fu)
    h.ball((0, -0.12, 1.55), (0.05, 0.1, 0.05), fu)
    h.tube([(0, -0.265, 1.505), (0.05, -0.262, 1.508), (0.095, -0.22, 1.49)], [0.021, 0.0245, 0.014], sk, k=0.018, sym=True)
    h.ball((0, -0.255, 1.44), (0.07, 0.05, 0.075), sk, k=0.02)
    h.tube([(0, -0.27, 1.42), (0, -0.315, 1.385)], [0.056, 0.052], sk, k=0.025, flat=((0, 0, 1), 0.85))
    h.ball((0.02, -0.318, 1.437), (0.021, 0.02, 0.0155), sk, k=0.01, sym=True)
    h.ball((0.0155, -0.337, 1.4345), (0.0075, 0.009, 0.006), "#0c0a0c", k=0.004, sym=True, op="sub", stain=0.004)
    h.tube([(0, -0.24, 1.35), (0, -0.305, 1.335)], [0.055, 0.041], sk, k=0.01, flat=((0, 0, 1), 0.7))
    h.tube([(-0.055, -0.312, 1.365), (-0.03, -0.35, 1.362), (0, -0.362, 1.361), (0.03, -0.35, 1.362), (0.055, -0.312, 1.365)], [0.004, 0.0105, 0.012, 0.0105, 0.004], "#2a0a0c", k=0.006, op="sub", stain=0.006)
    h.ball((0.062, -0.235, 1.425), (0.03, 0.035, 0.04), sk, k=0.02, sym=True)
    h.ball((0.102, -0.15, 1.455), (0.012, 0.022, 0.03), sk, k=0.01, sym=True)
    h.eye((0.036, -0.272, 1.4755), 0.0145, (0.28, -1, 0.0), "#f0c040", sk, open=0.55, tilt=14, pupil=0.38, glow=0.35, sclera="#2a1c10", iris_size=1.1)

    def nhan(P, N):
        f = smooth(-0.24, -0.27, P[:, 1])
        w = np.sin((P[:, 2] * 1.0 + np.abs(P[:, 0]) * 0.8) * 230 + 4 * fbm(P, 20, 2))
        return f * 0.0014 * w * (np.abs(P[:, 0]) > 0.02) + 0.003 * (fbm(P, 40, 3) - 0.5) * f

    head = h.mesh("skin", lambda P, N, C: mix(C, col("#6a2420"), smooth(0.03, 0.0, np.abs(P[:, 0])) * (P[:, 2] > 1.42) * (P[:, 2] < 1.49) * (P[:, 1] < -0.27) * 0.75), nhan, name="Dau", scale=80, rough=0.5)

    def flow(P):
        x, y, z = P.T
        f = np.stack([0.5 * np.sign(x) * smooth(0, 0.1, np.abs(x)), np.full(len(P), 0.25), np.full(len(P), -1.0)], 1)
        f[:, 1] += smooth(-0.15, -0.22, y) * (z > 1.33) * 1.2
        return f

    def length(P, N):
        x, y, z = P.T
        ax = np.abs(x)
        L = np.full(len(P), 0.07)
        L = L + 0.05 * smooth(1.1, 1.25, z) * (y > -0.05) + 0.035 * (ax > 0.42) * smooth(0.95, 0.7, z)
        ch = np.exp(-((ax - 0.1) / 0.13) ** 2 - ((z - 1.14) / 0.12) ** 2) * (N[:, 1] < -0.3)
        L = L * smooth(0.62, 0.3, ch + 0.25 * (noise(P, 60) - 0.5))
        return np.where((z < 0.13) & (ax < 0.35), 0.03, L)

    def lh(P, N):
        x, y, z = P.T
        m = smooth(0.0, 1.0, np.clip(((np.abs(x) / 0.082) ** 2 + ((z - 1.42) / 0.088) ** 2) * 1.0 - 0.55, 0, 1))
        m = np.maximum(m, smooth(-0.255, -0.2, y))
        L = (0.055 * smooth(-0.24, -0.12, y) + 0.018) * m
        L = np.where((z < 1.35) & (y > -0.31), 0.06, L)
        return np.where((np.abs(x) > 0.1) & (y < -0.14) & (z < 1.49) & (z > 1.42), 0.004, L) * (L > 0.004)

    cl = lambda P, N, C: mix(col(fu), col("#a9b8c4"), np.clip(smooth(0.42, 0.7, fbm(P, 6, 3)) * 0.8 + 0.4 * smooth(0.5, 0.2, P[:, 2]), 0, 1))
    o = dict(radius=0.0014, clump=0.035, clumping=0.7, tip=1.15, root=0.5, droop=0.35, color=cl)
    fur(body, 170000, length, flow, lift=0.3, **o)
    fur(head, 42000, lh, flow, lift=0.35, seed=5, **o)
    t = Hard()
    t.tube([(0.032, -0.337, 1.372), (0.034, -0.35, 1.35), (0.032, -0.345, 1.322)], [0.0085, 0.0068, 0.0006], "#efe4c8", seg=12, n=10)
    t.tube([(0.0265, -0.335, 1.35), (0.028, -0.35, 1.366), (0.027, -0.35, 1.383)], [0.0075, 0.0055, 0.0006], "#e6d9ba", seg=12, n=10)
    for i in range(3):
        t.tube([(0.0045 + i * 0.0085, -0.352 + i * 0.002, 1.374), (0.0045 + i * 0.0085, -0.355 + i * 0.002, 1.358)], [0.0048, 0.0035], "#e6d9ba", seg=8, n=4)
        t.tube([(0.004 + i * 0.0075, -0.349 + i * 0.002, 1.347), (0.004 + i * 0.0075, -0.352 + i * 0.002, 1.3595)], [0.0042, 0.003], "#dccfae", seg=8, n=4)
    t.mirror().mesh("horn", "Rang")
    g = np.random.default_rng(6)                # băng đóng trên vai, lưng
    c = Hard()
    for o0, d, k in (((0.33, 0.1, 1.36), (0.5, 0.5, 1), 5), ((-0.33, 0.1, 1.36), (-0.5, 0.5, 1), 5), ((0.1, 0.27, 1.32), (0.2, 1, 0.8), 5), ((-0.12, 0.27, 1.26), (-0.2, 1, 0.7), 5)):
        cum_tinh_the(c, o0, d, k, 0.17, 0.024, g, "#7fb4dc", "#d6eefc", glow=0.02, glow2=0.1)
    c.mesh("crystal", "Bang", trans=0.55)


@quai("phong_ung", "Phong Ưng", head=((0, -0.2, 0.98), 0.24), vung=HTS, hang="Thường", canh_gioi="Luyện Khí 7–9",
      goc="Dựa theo Cổ Điêu trong Sơn Hải Kinh, Nam Sơn Kinh: dáng chim điêu mà có sừng, tiếng như trẻ khóc, ăn thịt người",
      moc=[(0.98, "mắt"), (0.78, "vai cánh")],
      mau=[("#4b4038", "lông lưng"), ("#d9c9a8", "đầu, ngực"), ("#2c2a30", "lông cánh dài"), ("#5fc4c0", "ngọn lông gió"), ("#e3a422", "mỏ, chân")],
      chu_y=["Cánh vẽ ở tư thế dang: 10 lông cánh sơ cấp xoè như ngón tay, 12 lông thứ cấp.",
             "Hai lớp lông phủ xếp ngói đè lên gốc lông cánh, cả mặt trên lẫn mặt dưới.",
             "Sừng một chiếc cong ra sau trên đỉnh đầu.",
             "Ba ngón trước, một ngón sau, vuốt sau to nhất."],
      hanh_vi="Lượn trên cao, bóng đổ dưới đất báo trước, rồi lao thẳng xuống quắp.", roi="Phong vũ, vuốt ưng, yêu đan trung phẩm")
def phong_ung():
    bk, hd, dk, tl, ye = "#4b4038", "#d9c9a8", "#2c2a30", "#5fc4c0", "#e3a422"
    b = Soft(0.0068, 0.05)
    b.ball((0, 0.05, 0.62), (0.115, 0.2, 0.15), bk, R=rot(-28))
    b.ball((0, -0.06, 0.68), (0.105, 0.1, 0.135), hd)
    b.tube([(0, -0.06, 0.76), (0, -0.11, 0.86), (0, -0.14, 0.94)], [0.095, 0.07, 0.06], hd)
    b.ball((0.075, 0.04, 0.47), (0.055, 0.075, 0.105), hd, sym=True)
    b.tube([(0, 0.17, 0.54), (0, 0.29, 0.47)], [0.075, 0.035], bk)
    sh, el, wr, tp = np.array([0.085, 0.01, 0.76]), np.array([0.34, 0.09, 0.87]), np.array([0.68, -0.03, 1.0]), np.array([0.9, 0.0, 1.06])
    b.tube([sh, (0.2, 0.06, 0.82), el], [0.06, 0.048, 0.036], bk, sym=True, k=0.04)
    b.tube([el, (0.52, 0.03, 0.945), wr], [0.036, 0.03, 0.026], bk, sym=True, k=0.03)
    b.tube([wr, tp], [0.026, 0.012], bk, sym=True, k=0.02)
    body = b.mesh("feather", name="Than")
    h = Soft(0.0032, 0.025)
    h.ball((0, -0.165, 0.975), (0.05, 0.068, 0.05), hd)
    h.tube([(0, -0.13, 0.95), (0, -0.1, 0.9)], [0.052, 0.06], hd)
    h.tube([(0.016, -0.228, 0.999), (0.042, -0.2, 1.003), (0.05, -0.165, 0.995)], [0.0085, 0.012, 0.006], "#8a7a5c", k=0.01, sym=True)
    h.tube([(0, -0.215, 0.972), (0, -0.242, 0.968)], [0.031, 0.025], ye, k=0.01)
    h.eye((0.0345, -0.2085, 0.9825), 0.0132, (0.8, -1, 0.0), "#ffb020", hd, open=0.72, tilt=12, pupil=0.45, glow=0.45, sclera="#3a2610", iris_size=1.35)
    head = h.mesh("skin", name="Dau", scale=90)
    q = Soft(0.0024, 0.012)
    q.tube([(0, -0.235, 0.975), (0, -0.27, 0.973), (0, -0.298, 0.953), (0, -0.3, 0.922)], [0.0245, 0.0205, 0.012, 0.0012], ye, flat=((1, 0, 0), 0.72))
    q.tube([(0, -0.225, 0.95), (0, -0.262, 0.945), (0, -0.284, 0.943)], [0.019, 0.0145, 0.005], "#b57a18", k=0.002, flat=((1, 0, 0), 0.8))
    q.tube([(0.024, -0.215, 0.958), (0.016, -0.258, 0.956), (0.006, -0.288, 0.945)], [0.0018, 0.0022, 0.002], "#2a140c", k=0.002, sym=True, op="sub", stain=0.0025)
    q.ball((0.0135, -0.252, 0.98), (0.004, 0.006, 0.0032), "#1a100a", k=0.002, sym=True, op="sub", stain=0.002)
    q.mesh("horn", lambda P, N, C: mix(C, col("#241c1a"), smooth(-0.262, -0.296, P[:, 1])), name="Mo", rough=0.28)

    fl = lambda P: np.stack([0.3 * np.sign(P[:, 0]) * smooth(0, 0.05, np.abs(P[:, 0])), 0.35 + 0.9 * smooth(-0.02, 0.1, P[:, 1]), np.full(len(P), -1.0)], 1)
    fw = lambda P: np.where((np.abs(P[:, 0]) > 0.14)[:, None], np.array([0.25, 0.72, -0.72]) * np.stack([np.sign(P[:, 0]), P[:, 0] * 0 + 1, P[:, 0] * 0 + 1], 1), fl(P))
    t0 = lambda P: smooth(0.0, 0.09, P[:, 1] + 0.35 * (P[:, 2] - 0.7) + 0.1 * (fbm(P, 9, 2) - 0.5)) * smooth(0.94, 0.86, P[:, 2]) * (P[:, 2] > 0.5) + (np.abs(P[:, 0]) > 0.15)
    ca = lambda P: mix(col(hd) * 0.75, col("#2e2620"), np.clip(t0(P), 0, 1))
    cb = lambda P: mix(col(hd), col("#80705e"), np.clip(t0(P), 0, 1))
    v = Hard()
    long_vu(v, body, 5200, lambda P: 0.05 + 0.022 * smooth(-0.05, 0.2, P[:, 1]), lambda P: 0.021 + 0.007 * smooth(-0.05, 0.2, P[:, 1]), fw, ca, cb, lift=0.16)
    long_vu(v, head, 1500, 0.026, 0.0088, lambda P: np.stack([P[:, 0] * 2, P[:, 0] * 0 + 1, -0.3 - 6 * np.maximum(0.95 - P[:, 2], 0)], 1), "#b8a478", hd, lift=0.2, seed=8,
            mask=lambda P, N: (P[:, 1] > -0.21) & (np.linalg.norm(np.abs(P) - [0.0375, 0.214, 0.982], axis=1) > 0.0155))
    v.mesh("feather", "LongThan")
    # cánh
    w = Hard()
    up = unit(np.array([-0.24, 0.73, 0.68]))
    for i in range(10):                         # sơ cấp
        t = i / 9
        o = wr + (tp - wr) * (0.05 + 0.95 * t)
        d = unit(np.array([0.32, 0.62, -0.72]) * (1 - t) ** 1.15 + np.array([1.0, 0.14, 0.32]) * t ** 0.85)
        L = 0.46 + 0.17 * math.sin(math.pi * (0.25 + 0.6 * t))
        w.blade(o + up * 0.002 * i, d, up, L, 0.062 - 0.012 * t, "#3a3438", dk, bend=-0.10, camber=0.16, nu=26, nv=9, edge=None)
        w.blade(o + d * L * 0.72 + up * 0.003 * (i + 1), d + up * 0.13, up, L * 0.275, 0.044 - 0.008 * t, dk, tl, bend=-0.05, camber=0.14, nu=12, nv=7)
        w.tube([o, o + d * L * 0.5 + up * 0.10 * L * 0.25, o + d * L * 0.93 + up * 0.10 * L * 0.86], [0.0032, 0.0022, 0.0006], "#cfc4a8", seg=6, n=14)
    for i in range(13):                         # thứ cấp
        t = i / 12
        o = el + (wr - el) * t
        d = unit([0.1 + 0.2 * t, 0.68, -0.76])
        L = 0.34 + 0.06 * t
        w.blade(o - up * 0.002 * i, d, up, L, 0.064, "#40383a", "#6d5f52", bend=-0.08, camber=0.18, nu=18, nv=7)
        w.tube([o, o + d * L * 0.9 + up * 0.08 * L * 0.8], [0.003, 0.0008], "#b8ab90", seg=6, n=8)
    for i in range(6):
        t = i / 5
        o = sh + (el - sh) * (0.25 + 0.75 * t)
        w.blade(o - up * 0.004 * i, unit([0.12 * t, 0.72, -0.7]), up, 0.27 + 0.05 * t, 0.068, "#40383a", "#6d5f52", bend=-0.08, camber=0.18, nu=16, nv=7)
    path = [sh + (el - sh) * 0.15, sh + (el - sh) * 0.6, el, (el + wr) / 2 + [0, 0.0, 0.01], wr, tp]
    for side in (1, -1):                        # lông phủ hai mặt
        for r, (L, W, n, off, c1, c2) in enumerate(((0.19, 0.048, 34, 0.055, "#463c36", "#7a6a58"), (0.135, 0.04, 42, 0.028, "#5a4c40", "#927f68"), (0.085, 0.03, 54, 0.0, "#6b5b4a", "#ab9778"))):
            if side < 0:
                c1, c2 = "#8a7a62", hd
            C = spline(path, n)
            for i in range(n + 1):
                t = i / n
                d = unit(np.array([0.12, 0.68, -0.74]) * (1 - smooth(0.62, 1.0, t)) + np.array([0.75, 0.45, -0.25]) * smooth(0.62, 1.0, t))
                w.blade(C[i] + d * off + up * side * (0.012 + 0.007 * r), d + up * side * 0.05, up * side, L * (0.9 + 0.2 * noise(np.array([i * 1.7, r * 3.0, 0]))), W, c1, c2,
                        bend=0.06, camber=0.2, nu=9, nv=5)
    w.mirror().mesh("feather", "Canh")
    t = Hard()                                  # đuôi
    for i in range(12):
        a = (i - 5.5) / 5.5
        d = unit([a * 0.42, 0.82, -0.52])
        L = 0.42 - 0.04 * abs(a)
        o = np.array([a * 0.035, 0.25, 0.49 - 0.004 * abs(a)])
        n0 = np.array([0, 0.52, 0.82])
        t.blade(o + n0 * 0.003 * (6 - abs(i - 5.5)), d, n0, L, 0.062, "#4a4038", "#2c2a30", bend=0.04, camber=0.14, nu=22, nv=7)
        t.blade(o + d * L * 0.84 + n0 * (0.003 * (6 - abs(i - 5.5)) + 0.003 - 0.04 * L * 0.72), d, n0, L * 0.17, 0.05, dk, tl, bend=0.03, camber=0.12, nu=10, nv=7)
    t.mesh("feather", "DuoiVu")
    c = Soft(0.0036, 0.012)                     # chân vảy
    toe = [(-0.5, -1.0, 0.085), (0.08, -1.0, 0.1), (0.62, -0.85, 0.085), (0.0, 1.0, 0.055)]
    c.tube([(0.08, 0.03, 0.42), (0.084, 0.035, 0.32), (0.086, 0.01, 0.215)], [0.032, 0.02, 0.0185], ye, sym=True)
    n = Hard()
    for x, y, L in toe:
        d = unit([x, y, 0])
        o = np.array([0.086, 0.008, 0.19])
        c.tube([o, o + d * L * 0.5 + [0, 0, 0.008], o + d * L + [0, 0, -0.012]], [0.0175, 0.0145, 0.0125], ye, k=0.01, sym=True)
        e = o + d * L + [0, 0, -0.008]
        k = 1.35 if y > 0 else 1
        n.tube([e - d * 0.004, e + d * 0.028 * k + [0, 0, 0.011], e + d * 0.05 * k + [0, 0, -0.004], e + d * 0.054 * k + [0, 0, -0.022]], [0.0105, 0.0092, 0.005, 0.0004], "#2a2424", "#0e0c0c", seg=12, n=16)
    c.mesh("scale", lambda P, N, C: mix(C, col("#8a5a14"), smooth(0.4, 0.7, fbm(P, 30, 3)) * 0.6), name="Chan", scale=130, rough=0.5)
    n.mirror().mesh("horn", "Vuot", rough=0.22)
    s = Hard()
    s.tube([(0, -0.185, 1.012), (0, -0.175, 1.07), (0, -0.12, 1.125), (0, -0.05, 1.145)], [0.0165, 0.013, 0.0075, 0.0005], "#3a302c", "#8fe0da", seg=20, n=46, ridge=0.2, ridges=10, glow2=0.5)
    s.mesh("horn", "Sung")


@quai("bang_linh", "Băng Linh", bay=True, head=((0, -0.08, 1.2), 0.3), vung=HTS, hang="Thường", canh_gioi="Luyện Khí 7–9",
      goc="Tinh linh tụ từ băng ngàn năm và huyền tinh; mảnh băng ghép quanh một lõi tím, không có chân",
      moc=[(1.22, "mắt"), (0.93, "lõi"), (0.09, "mũi nhọn")],
      mau=[("#7fb8e0", "băng"), ("#d6eefc", "băng sáng"), ("#33598f", "băng sâu"), ("#8f5ae0", "huyền tinh"), ("#c9a8ff", "mắt, lõi")],
      chu_y=["Lơ lửng cách đất khoảng 10 cm, thân dưới thu thành một mũi băng.",
             "Cẳng tay và bàn tay rời khỏi thân, gắn theo xương ẩn.",
             "Chín mảnh huyền tinh xếp vòng sau lưng, quay chậm.",
             "Mặt là mặt nạ băng nhẵn, chỉ có hai khe mắt phát sáng."],
      hanh_vi="Giữ khoảng cách, bắn mảnh băng theo hình quạt, trúng thì chậm. Vỡ thành nhiều mảnh khi chết.", roi="Huyền tinh, băng phách")
def bang_linh():
    g = np.random.default_rng(44)
    ic, li, de, pu, pl = "#7fb8e0", "#d6eefc", "#33598f", "#5a2aa8", "#b48cff"
    b = Soft(0.0062, 0.028)
    b.tube([(0, 0.0, 1.05), (0, 0.0, 0.94), (0, 0.01, 0.8), (0, 0.02, 0.66)], [0.085, 0.13, 0.095, 0.075], ic, flat=((0, 1, 0), 0.72))
    b.tube([(0.03, 0, 1.03), (0.12, 0, 1.045), (0.2, 0.0, 1.02)], [0.05, 0.05, 0.045], ic, sym=True)
    b.tube([(0.2, 0, 1.02), (0.255, 0.01, 0.9), (0.27, -0.01, 0.82)], [0.045, 0.034, 0.012], ic, sym=True)
    b.tube([(0, 0.0, 1.03), (0, -0.01, 1.13)], [0.045, 0.036], ic)
    b.tube([(0, 0.02, 0.68), (0, 0.03, 0.5), (0, 0.02, 0.2)], [0.09, 0.065, 0.004], de)
    b.ball((0, -0.095, 0.93), (0.055, 0.06, 0.07), de, k=0.02, op="sub")
    b.mesh("crystal", lambda P, N, C: mix(C, col(li), smooth(0.45, 0.75, fbm(P, 9, 4)) * 0.8),
           lambda P, N: 0.016 * (np.floor(fbm(P, 9, 2) * 9) / 9 - 0.5) + 0.006 * (fbm(P, 28, 3) - 0.5), name="Than", trans=0.3)
    # mặt nạ
    h = Soft(0.0032, 0.02)
    h.ball((0, -0.04, 1.215), (0.07, 0.08, 0.085), li)
    h.tube([(0, -0.09, 1.18), (0, -0.092, 1.1)], [0.052, 0.008], li, k=0.02)
    h.tube([(0, -0.118, 1.24), (0, -0.128, 1.185)], [0.008, 0.013], li, k=0.014)
    h.tube([(0.012, -0.122, 1.252), (0.045, -0.108, 1.262), (0.075, -0.065, 1.285)], [0.007, 0.0095, 0.003], li, k=0.008, sym=True)
    h.tube([(0.013, -0.128, 1.225), (0.036, -0.12, 1.232), (0.058, -0.095, 1.246)], [0.003, 0.0085, 0.002], "#1a1030", k=0.004, sym=True, op="sub", stain=0.004)
    h.tube([(0, -0.14, 1.145), (0.012, -0.135, 1.143)], [0.0025, 0.001], "#33598f", k=0.003, sym=True, op="sub", stain=0.003)
    h.mesh("crystal", lambda P, N, C: mix(C, col(ic), smooth(0.45, 0.7, fbm(P, 16, 3)) * 0.6), name="MatNa", trans=0.12)
    e = Hard()
    e.tube([(0.015, -0.112, 1.225), (0.036, -0.106, 1.2325), (0.055, -0.086, 1.2455)], [0.003, 0.0075, 0.002], pl, seg=10, n=12, glow=6)
    e.mirror().mesh("glow", "Mat")
    c = Hard()
    c.crystal((0, -0.07, 0.86), (0, 0, 1), 0.145, 0.036, pu, pl, glow=1.8, glow2=2.6, spin=0.3)
    c.crystal((0, -0.07, 0.885), (0, 0, -1), 0.075, 0.032, pu, pl, glow=1.8, glow2=2.0, spin=0.3)
    c.mesh("crystal", "Loi", trans=0.2)
    s = Hard()
    for i in range(17):                         # vương miện
        a = math.radians(-20 + i * 220 / 16) + 0.0
        x, y = math.cos(a), math.sin(a)
        k = 0.5 + 0.5 * math.sin(math.radians(i * 180 / 16))
        s.crystal((x * 0.06, -0.03 + y * 0.065, 1.25), (x * 0.5, 0.15 + y * 0.65, 1.0), 0.13 + 0.13 * k * g.uniform(0.75, 1.15), 0.015 + 0.004 * k, de, li, glow=0.02, glow2=0.12)
    for sg in (1, -1):                          # giáp vai
        for i in range(8):
            s.crystal((sg * (0.17 + 0.012 * i), 0.02 + 0.03 * math.sin(i * 2), 1.03), (sg * (0.9 - 0.08 * i), 0.35 * math.sin(i * 2.2), 0.35 + 0.13 * i), 0.2 - 0.014 * i, 0.026, de, li, glow=0.02, glow2=0.1)
    for i in range(54):                         # tà băng
        a = i * 2.39996
        r = 0.075 + 0.02 * (i % 3)
        z = 0.76 - 0.0075 * i + 0.02 * g.normal()
        L = g.uniform(0.2, 0.36) * (1.1 - 0.35 * i / 54)
        s.crystal((math.cos(a) * r, 0.02 + math.sin(a) * r * 0.85, z), (math.cos(a) * 0.42, math.sin(a) * 0.42, -1), L, 0.024, ic, li if i % 4 else "#a890e8", glow=0.0, glow2=0.08)
    # tay rời
    H = Hard()
    for i, (dx, dy) in enumerate(((0, 0), (0.028, 0.01), (-0.026, 0.012), (0.004, -0.028), (0.006, 0.032))):
        H.crystal((0.3 + dx, -0.06 + dy, 0.8), (0.12 + dx * 2, -0.3, -1), 0.24 - 0.03 * (i > 0), 0.034 - 0.006 * (i > 0), de, li, glow=0.0, glow2=0.08)
        H.crystal((0.3 + dx, -0.05 + dy, 0.76), (0.1 + dx * 3, 0.45, 1), 0.12 - 0.02 * (i > 0), 0.026, ic, li, glow2=0.08)
    H.rock((0.337, -0.15, 0.53), (0.032, 0.04, 0.045), "#8fc4e8", seed=3, cut=8)
    for i in range(4):
        y = -0.19 + i * 0.026
        H.crystal((0.342, y, 0.51), (0.12, (i - 1.5) * 0.12 - 0.12, -1), 0.075, 0.0115, ic, li, glow2=0.1)
        H.crystal((0.351, y - 0.012 + (i - 1.5) * 0.008, 0.442), (-0.12, (i - 1.5) * 0.1 - 0.25, -1), 0.1, 0.009, ic, pl, glow2=0.5)
    H.crystal((0.32, -0.19, 0.535), (-0.35, -0.7, -0.75), 0.105, 0.0115, ic, pl, glow2=0.5)
    s.join(H.mirror())
    s.mesh("crystal", "Bang", trans=0.3)
    r = Hard()                                  # vòng huyền tinh sau lưng
    for i in range(9):
        a = math.radians(-30 + i * 30)
        o = np.array([math.cos(a) * 0.40, 0.2, 1.02 + math.sin(a) * 0.40])
        d = np.array([math.cos(a), 0, math.sin(a)])
        L = 0.24 if i in (3, 4, 5) else 0.19
        r.crystal(o, d, L, 0.027, pu, pl, glow=0.3, glow2=1.1)
        r.crystal(o + d * 0.035, -d, 0.1, 0.0255, pu, pl, glow=0.3, glow2=0.6)
    r.mesh("crystal", "Vong", trans=0.25)


# ================================================================ Huyết Thú Nguyên
@quai("sa_hat", "Sa Hạt", head=((0, -0.42, 0.2), 0.42), vung=HTN, hang="Thường", canh_gioi="Luyện Khí 8 – Trúc Cơ 1",
      goc="Dựng theo bọ cạp sa mạc thật (Androctonus đuôi dày); kìm và đuôi phóng to cho rõ đòn đánh",
      moc=[(0.95, "đỉnh đuôi"), (0.27, "lưng")],
      mau=[("#a8743a", "giáp"), ("#6d3f1c", "gờ giáp"), ("#d9b070", "chân"), ("#3a1f12", "đầu kìm"), ("#c22a4a", "ngòi độc")],
      chu_y=["Thân gồm một tấm đầu ngực và 7 đốt lưng xếp ngói.",
             "Đuôi 5 đốt có gờ, cong qua lưng, đốt cuối là bầu độc và ngòi.",
             "4 cặp chân, cặp trước là kìm lớn có hai ngón, ngón ngoài cử động.",
             "Bụng dẹt sát đất để làm động tác chui xuống cát."],
      hanh_vi="Chui dưới cát chỉ lộ sống lưng, trồi lên kẹp giữ rồi chích đuôi.", roi="Vỏ hạt, ngòi độc, huyết tinh")
def sa_hat():
    sh, dk, lg = "#a8743a", "#6d3f1c", "#d9b070"
    b = Soft(0.0062, 0.018)
    b.ball((0, -0.32, 0.19), (0.155, 0.17, 0.075), sh)
    b.ball((0, -0.44, 0.185), (0.11, 0.07, 0.06), sh)
    for i in range(7):                          # đốt lưng xếp ngói
        y = -0.17 + i * 0.075
        w = (0.17, 0.182, 0.188, 0.186, 0.176, 0.155, 0.122)[i]
        b.ball((0, y, 0.182), (w, 0.062, 0.088 - 0.003 * i), sh, k=0.004, R=rot(-22))
    b.ball((0, 0.04, 0.13), (0.15, 0.32, 0.05), lg, k=0.02)
    tail = spline([(0, 0.36, 0.2), (0, 0.55, 0.3), (0, 0.69, 0.48), (0, 0.68, 0.7), (0, 0.53, 0.86), (0, 0.33, 0.9)], 50)
    for i in range(5):
        p, q = tail[i * 10], tail[i * 10 + 10]
        r = (0.062, 0.064, 0.067, 0.069, 0.066)[i]
        b.tube([p * 0.93 + q * 0.07, p * 0.7 + q * 0.3, p * 0.35 + q * 0.65, p * 0.06 + q * 0.94], [r * 0.7, r * 1.04, r * 1.06, r * 0.72], sh, k=0.006, flat=((1, 0, 0), 0.92))
        T = unit(q - p)
        U = np.cross([1.0, 0, 0], T) * -1
        for s in (1, -1):                       # gờ dọc đốt đuôi
            b.tube([p * 0.8 + q * 0.2 + U * -r * 0.82 + [s * r * 0.55, 0, 0], p * 0.1 + q * 0.9 + U * -r * 0.92 + [s * r * 0.6, 0, 0]], [0.009, 0.013], dk, k=0.012)
    b.ball((0, 0.235, 0.875), (0.058, 0.085, 0.062), sh, k=0.01, R=rot(12))
    # kìm
    for i, (p, q, ra, rb) in enumerate((((0.1, -0.44, 0.17), (0.24, -0.5, 0.2), 0.036, 0.042), ((0.24, -0.5, 0.2), (0.37, -0.64, 0.25), 0.042, 0.052), ((0.37, -0.64, 0.25), (0.38, -0.78, 0.235), 0.048, 0.062))):
        b.tube([p, np.array(p) * 0.4 + np.array(q) * 0.6, q], [ra * 0.75, max(ra, rb) * 1.05, rb * 0.72], sh, k=0.008, sym=True)
    b.ball((0.375, -0.875, 0.235), (0.082, 0.125, 0.072), sh, k=0.012, sym=True)
    b.tube([(0.335, -0.94, 0.235), (0.285, -1.05, 0.232), (0.3, -1.17, 0.225), (0.335, -1.23, 0.22)], [0.05, 0.036, 0.024, 0.005], sh, k=0.02, sym=True, c2="#3a1f12")
    b.tube([(0.425, -0.93, 0.24), (0.455, -1.05, 0.238), (0.415, -1.17, 0.228), (0.355, -1.225, 0.222)], [0.042, 0.034, 0.023, 0.005], sh, k=0.007, sym=True, c2="#3a1f12")
    b.tube([(0.02, -0.49, 0.17), (0.027, -0.545, 0.165)], [0.026, 0.021], dk, k=0.008, sym=True)

    def disp(P, N):
        x, y, z = P.T
        gr = smooth(0.62, 0.85, noise(P, 62)) * 0.0052 * (N[:, 2] > -0.4)
        kl = band(np.abs(x), 0.05, 0.007) * (y > -0.2) * (y < 0.33) * (z > 0.2) * (np.abs(x) < 0.2) * 0.005
        return gr + kl + 0.003 * (fbm(P, 25, 3) - 0.5)

    def paint(P, N, C):
        n = fbm(P, 12, 4)
        C = mix(C, col(dk), smooth(0.4, 0.65, n) * 0.85)
        C = mix(C, col("#5a3014"), smooth(0.24, 0.3, P[:, 2]) * (P[:, 1] < 0.4) * (P[:, 1] > -0.52) * 0.45)
        C = mix(C, col("#4a2812"), smooth(0.62, 0.85, noise(P, 62)) * 0.7)
        seg = (P[:, 1] > -0.2) & (P[:, 1] < 0.33) & (P[:, 2] > 0.17) & (np.abs(P[:, 0]) < 0.2)
        return mix(C, col("#e0bb7c"), seg * smooth(0.55, 1.0, np.sin((P[:, 1] + 0.17) / 0.075 * math.tau - 1.2)) * 0.5)

    b.mesh("chitin", paint, disp, name="Than", scale=60, rough=0.62, coat=0.08, grain=0.5)
    l = Hard()
    for y, a, R in ((-0.36, 38, 0.44), (-0.28, 8, 0.48), (-0.2, -20, 0.54), (-0.12, -44, 0.62)):
        d = np.array([math.cos(math.radians(a)), -math.sin(math.radians(a)), 0])
        o = np.array([0.12, y, 0.15])
        q = [o, o + d * R * 0.28 + [0, 0, 0.045], o + d * R * 0.62 + [0, 0, 0.1], o + d * R * 0.86 + [0, 0, -0.02], o + d * R * 0.98 + [0, 0, -0.115], o + d * R * 1.1 + [0, 0, -0.145]]
        rr = [0.03, 0.032, 0.026, 0.02, 0.0135, 0.0075]
        for i in range(5):
            m1, m2 = q[i] * 0.72 + q[i + 1] * 0.28, q[i] * 0.25 + q[i + 1] * 0.75
            l.tube([q[i], m1, m2, q[i + 1]], [rr[i] * 0.7, rr[i], rr[i] * 0.92, rr[i + 1] * 0.75], dk if i == 0 else lg, "#a8743a" if i < 4 else "#3a1f12", seg=16, n=12, flat=(np.array([-d[1], d[0], 0]), 0.72))
        for s in (-1, 1):
            e = q[-1]
            v = np.array([d[0] - 0.35 * s * d[1], d[1] + 0.35 * s * d[0], 0])
            l.tube([e, e + v * 0.018, e + v * 0.03 + [0, 0, -0.008]], [0.0055, 0.004, 0.0005], "#2a1610", seg=8, n=8)
        for i in range(1, 5):                   # lông cảm giác
            for j in range(5):
                p = q[i] * (1 - j / 5) + q[i - 1] * (j / 5)
                v = unit([d[1] * (1 if j % 2 else -1), -d[0] * (1 if j % 2 else -1), 0.5])
                l.tube([p + v * rr[i] * 0.6, p + v * (rr[i] + 0.028)], [0.0014, 0.0003], "#7a5a34", seg=5, n=3)
    l.mirror().mesh("chitin", "Chan", rough=0.6, coat=0.08, grain=0.4)
    t = Hard()                                  # ngòi, răng kìm, mắt
    t.tube([(0, 0.16, 0.868), (0, 0.095, 0.862), (0, 0.045, 0.82), (0, 0.032, 0.745)], [0.032, 0.023, 0.0125, 0.0006], "#5a1420", "#ff5570", seg=18, n=30, glow2=1.2)
    t.mesh("horn", "Ngoi", rough=0.18)
    t = Hard()
    for i in range(8):
        k = i / 7
        y = -1.0 - 0.18 * k
        t.ball((0.302 + 0.008 * math.sin(k * 3) + 0.018, y, 0.232), (0.009, 0.0095, 0.008), "#2a1610", seg=10, rings=7)
        t.ball((0.43 - 0.05 * k ** 2 - 0.02, y, 0.236), (0.009, 0.0095, 0.008), "#2a1610", seg=10, rings=7)
    t.mirror().mesh("horn", "RangKim")
    e = Hard()
    e.ball((0.021, -0.36, 0.262), 0.0145, "#160606", glow=0.0)
    for i in range(3):
        e.ball((0.085 + i * 0.013, -0.47 + i * 0.018, 0.208), 0.0085, "#160606")
    e.mirror().mesh("eye", "Mat")
    g = np.random.default_rng(9)
    s = Hard()                                  # huyết tinh mọc trên lưng
    for x, y in ((0.07, 0.02), (-0.08, 0.1), (0.06, 0.2), (-0.05, -0.12)):
        cum_tinh_the(s, (x, y, 0.262), (x * 3, 0.5, 1), 5, 0.095, 0.0135, g, "#6a0e1c", "#e04a58", glow=0.05, glow2=0.4)
    s.mesh("crystal", "HuyetTinh")


def xuong(b, p, q, r, c, e1=1.7, e2=1.7, **o):
    """Xương dài: thân mảnh, hai đầu khớp phình."""
    p, q = np.asarray(p, float), np.asarray(q, float)
    b.tube([p, p * 0.85 + q * 0.15, (p + q) / 2, p * 0.15 + q * 0.85, q], [r * e1, r * 1.08, r * 0.9, r * 1.08, r * e2], c, sym=True, **o)


def lua(h, o, H, r, n, g, d=(0, 0, 1), c=("#ffb428", "#ff5206", "#a80c02"), glow=(2.2, 1.1), sway=0.3, w=0.32):
    """Chùm lưỡi lửa: phiến lượn sóng, sáng ở gốc, nhạt dần về ngọn."""
    o, d = np.asarray(o, float), unit(d)
    for i in range(n):
        s = unit(np.cross(d, g.normal(size=3)))
        p = o + s * r * g.random() ** 0.5
        L = H * g.uniform(0.5, 1.1)
        ph = g.random() * 6
        k = g.uniform(0.7, 1.25) * L * sway
        t = np.cross(d, s)
        P = [p + d * L * u + (s * math.sin(ph + u * 5) + t * math.cos(ph * 1.7 + u * 4)) * k * u * 0.55 for u in np.linspace(0, 1, 7)]
        R = w * L * np.array([0.07, 0.2, 0.23, 0.18, 0.115, 0.055, 0.002])
        S, rr = spline(P, 24), np.maximum(spline(R, 24)[:, 0], 0.0005)
        th = np.linspace(0, math.tau, 10, endpoint=False)
        X = S[:, None] + (np.cos(th)[:, None] * s + 0.35 * np.sin(th)[:, None] * t)[None] * rr[:, None, None]
        u = np.linspace(0, 1, 25)
        C = mix(mix(col(c[0]), col(c[1]), smooth(0.0, 0.45, u)), col(c[2]), smooth(0.4, 1, u))
        h.grid(X, C, glow[0] + (glow[1] - glow[0]) * u, wrap=True, cap=True)


@quai("cot_lang", "Cốt Lang", head=((0, -0.72, 0.88), 0.26), vung=HTN, hang="Thường", canh_gioi="Luyện Khí 8 – Trúc Cơ 1",
      goc="Bộ xương sói thật được huyết hoả nhập vào; cùng khung với Thanh Lang nên dùng chung động tác",
      moc=[(0.8, "vai"), (0.9, "hốc mắt")],
      mau=[("#cbbd9c", "xương"), ("#7a6546", "xương cũ"), ("#d8101c", "huyết hoả"), ("#ff5a1e", "lõi lửa"), ("#4a2a20", "gân khô")],
      chu_y=["Dùng lại khung xương của Thanh Lang: cùng chiều dài đùi, cẳng, sống lưng.",
             "12 đôi sườn thu nhỏ dần (sói thật có 13), hai đôi cuối không nối xương ức.",
             "Mỗi khúc xương là một mảnh cứng, khi chết thì rã ra từng mảnh.",
             "Lửa trong lồng ngực và hốc mắt là hạt, không phải lưới."],
      hanh_vi="Đi đêm theo bầy, ngã rồi tự ráp lại một lần nếu không bị dập lửa.", roi="Thú cốt, huyết tinh")
def cot_lang():
    bo = "#cbbd9c"
    b = Soft(0.0042, 0.006)
    sp = spline([(0, 0.44, 0.7), (0, 0.25, 0.71), (0, 0.0, 0.7), (0, -0.2, 0.7), (0, -0.33, 0.7), (0, -0.46, 0.76), (0, -0.6, 0.86)], 27)
    T = unit(np.gradient(sp, axis=0))
    for i, (p, t) in enumerate(zip(sp, T)):     # đốt sống
        u = np.array([0, -t[2], t[1]]) * np.sign(t[1] or 1)
        u = u if u[2] > 0 else -u
        k = 0.85 if i > 20 else 1.0
        b.ball(p, (0.0165 * k, 0.0155, 0.016 * k), bo)
        h = 0.05 + 0.055 * math.exp(-((i - 14.5) / 3.0) ** 2) if i < 20 else 0.032
        b.tube([p + u * 0.01, p + u * h + t * 0.018 * (1 if i < 12 else 1.5)], [0.0085, 0.0055], bo, k=0.008, flat=((1, 0, 0), 0.6))
        b.tube([p, p + np.array([0.033 * k, 0, 0.004]) + t * 0.008], [0.0085, 0.005], bo, k=0.008, sym=True)
    for i in range(12):                         # sườn
        p = sp[6 + i]
        a = i / 11
        dep = 0.205 + 0.05 * math.sin(a * math.pi * 0.85) - 0.06 * (1 - a) ** 2
        w = 0.068 + 0.045 * math.sin(math.pi * (0.2 + 0.62 * (1 - a)))
        y = p[1]
        back = 0.075 * (1 - a) + 0.015
        pts = [p + [0.012, 0, 0.0], p + [w * 0.75, 0.02, -0.02], [w, y + 0.03 + back * 0.2, p[2] - dep * 0.45], [w * 0.8, y - 0.005 + back * 0.1, p[2] - dep * 0.82], [0.018 if i > 2 else w * 0.5, y - 0.05, p[2] - dep]]
        b.tube(pts, [0.0085, 0.0088, 0.0078, 0.0072, 0.006], bo, k=0.006, sym=True, flat=((0, 1, 0), 0.9))
    b.tube([(0, -0.36, 0.52), (0, -0.2, 0.468), (0, -0.02, 0.462)], [0.0135, 0.0125, 0.008], bo, k=0.01)
    # bả vai, chậu
    b.tube([(0.05, -0.19, 0.735), (0.078, -0.29, 0.62), (0.088, -0.345, 0.53)], [0.05, 0.035, 0.018], bo, flat=((1, 0.1, 0.25), 0.18), sym=True, k=0.01)
    b.tube([(0.064, -0.2, 0.73), (0.09, -0.3, 0.6)], [0.005, 0.008], bo, k=0.008, sym=True)
    b.tube([(0.052, 0.27, 0.735), (0.05, 0.36, 0.68), (0.066, 0.42, 0.625), (0.04, 0.5, 0.6)], [0.008, 0.021, 0.02, 0.011], bo, k=0.012, sym=True, flat=((1, 0, 0), 0.5))
    b.tube([(0.04, 0.45, 0.59), (0, 0.44, 0.575)], [0.011, 0.012], bo, k=0.01, sym=True)
    # chân
    xuong(b, (0.09, -0.35, 0.53), (0.092, -0.235, 0.44), 0.0145, bo)
    xuong(b, (0.09, -0.245, 0.44), (0.088, -0.27, 0.2), 0.0112, bo, 1.4, 1.6)
    b.tube([(0.094, -0.195, 0.465), (0.093, -0.225, 0.4), (0.091, -0.258, 0.22)], [0.011, 0.0075, 0.0065], bo, sym=True)
    xuong(b, (0.075, 0.415, 0.62), (0.09, 0.29, 0.41), 0.0155, bo, 1.55, 1.7)
    xuong(b, (0.09, 0.295, 0.4), (0.087, 0.475, 0.265), 0.0118, bo, 1.8, 1.4)
    b.tube([(0.1, 0.32, 0.4), (0.098, 0.4, 0.33), (0.096, 0.475, 0.275)], [0.007, 0.0045, 0.006], bo, sym=True)
    b.ball((0.09, 0.268, 0.415), (0.012, 0.01, 0.017), bo, sym=True)
    b.tube([(0.087, 0.52, 0.285), (0.087, 0.485, 0.262)], [0.011, 0.0135], bo, sym=True, k=0.01)
    toes = []
    for y0, y1, z1, y2 in ((-0.272, -0.29, 0.19, -0.345), (0.485, 0.455, 0.25, 0.4)):
        for i in range(4):
            dx = (i - 1.5) * 0.0145
            a = np.array([0.0885 + dx * 0.55, y0, z1])
            c = np.array([0.09 + dx, y1, 0.062])
            e = np.array([0.09 + dx * 1.35, y1 - 0.035 + 0.006 * abs(i - 1.5), 0.03])
            f = np.array([0.09 + dx * 1.55, y2 - 0.02 + 0.01 * abs(i - 1.5), 0.016])
            b.tube([a, (a + c) / 2, c], [0.0072, 0.0052, 0.0075], bo, k=0.004, sym=True)
            b.tube([c, (c + e) / 2, e], [0.0072, 0.0052, 0.0068], bo, k=0.003, sym=True)
            b.tube([e, (e + f) / 2, f], [0.0066, 0.005, 0.0058], bo, k=0.003, sym=True)
            toes.append(f)
        b.ball((0.0885, y0, z1 + 0.012), (0.018, 0.014, 0.013), bo, k=0.008, sym=True)
    tl = spline([(0, 0.47, 0.69), (0, 0.6, 0.64), (0, 0.7, 0.5), (0, 0.74, 0.34)], 15)
    for i, p in enumerate(tl):
        k = 1 - i / 26
        b.ball(p, 0.0125 * k, bo)
        if i:
            b.tube([tl[i - 1], p], [0.0075 * k, 0.0095 * k], bo, k=0.003)

    def paint(P, N, C):
        n = fbm(P, 16, 4)
        C = mix(C, col("#6a5232"), smooth(0.38, 0.62, n) * 0.95)
        C = mix(C, col("#e6dcc2"), smooth(0.5, 0.3, n) * 0.5)
        cr = np.abs(2 * fbm(P * [1, 1, 0.6], 20, 3, 6) - 1)
        C = mix(C, col("#3a2a1c"), smooth(0.05, 0.015, cr) * 0.7)
        return mix(C, col("#6a1a18"), smooth(0.2, 0.0, np.linalg.norm((P - [0, -0.1, 0.6]) / [0.16, 0.3, 0.16], axis=1) - 0.75) * 0.35)

    b.mesh("bone", paint, lambda P, N: 0.0024 * (fbm(P, 60, 3) - 0.5), name="Xuong")
    # sọ sói
    h = Soft(0.0029, 0.016)
    h.ball((0, -0.645, 0.915), (0.05, 0.07, 0.046), bo)
    h.tube([(0, -0.58, 0.945), (0, -0.66, 0.962), (0, -0.71, 0.945)], [0.0085, 0.0095, 0.006], bo, k=0.014)
    h.tube([(0, -0.7, 0.918), (0, -0.79, 0.895), (0, -0.88, 0.878)], [0.037, 0.0285, 0.0225], bo, flat=((0, 0, 1), 0.85))
    h.tube([(0.028, -0.72, 0.882), (0.027, -0.8, 0.868), (0.014, -0.885, 0.863)], [0.013, 0.012, 0.011], bo, sym=True)
    h.tube([(0.04, -0.745, 0.878), (0.066, -0.71, 0.878), (0.072, -0.665, 0.885), (0.05, -0.615, 0.897)], [0.0095, 0.0085, 0.008, 0.0095], bo, k=0.01, sym=True, flat=((1, 0, 0), 0.6))
    h.tube([(0.03, -0.735, 0.93), (0.048, -0.705, 0.94), (0.05, -0.69, 0.93)], [0.0085, 0.0085, 0.005], bo, k=0.01, sym=True)
    h.ball((0, -0.575, 0.89), (0.022, 0.018, 0.022), bo, k=0.012)
    h.ball((0.046, -0.722, 0.908), (0.0235, 0.026, 0.0195), "#1a0a08", k=0.007, sym=True, op="sub", stain=0.005)
    h.ball((0.045, -0.665, 0.9), (0.016, 0.03, 0.022), "#1a0a08", k=0.01, sym=True, op="sub", stain=0.003)
    h.ball((0, -0.893, 0.886), (0.0125, 0.022, 0.0125), "#1a0a08", k=0.005, op="sub", stain=0.004)
    h.mesh("bone", paint, lambda P, N: 0.0016 * (fbm(P, 70, 3) - 0.5), name="So")
    j = Soft(0.0029, 0.01)                      # hàm dưới
    j.tube([(0.052, -0.625, 0.872), (0.046, -0.655, 0.83), (0.036, -0.72, 0.814), (0.022, -0.8, 0.812), (0.0065, -0.865, 0.82)], [0.0105, 0.0155, 0.0135, 0.011, 0.0095], bo, sym=True, flat=((1, 0, 0), 0.6))
    j.tube([(0.05, -0.655, 0.835), (0.054, -0.665, 0.875), (0.053, -0.655, 0.9)], [0.0125, 0.0105, 0.005], bo, sym=True, flat=((1, 0, 0), 0.4))
    j.mesh("bone", paint, name="Ham")
    t = Hard()
    t.tube([(0.019, -0.872, 0.862), (0.022, -0.882, 0.84), (0.0205, -0.875, 0.815)], [0.0068, 0.0052, 0.0006], "#e9dfc4", seg=10, n=10)
    t.tube([(0.0135, -0.852, 0.825), (0.017, -0.866, 0.845), (0.017, -0.863, 0.862)], [0.0058, 0.0044, 0.0006], "#e9dfc4", seg=10, n=10)
    for i in range(7):
        y = -0.848 + i * 0.0195
        x = 0.0215 + i * 0.0026
        k = 1.5 if i == 5 else 1
        t.tube([(x, y, 0.862), (x, y, 0.8455 - 0.004 * k)], [0.0062 * k, 0.0012], "#ddd0ae", seg=8, n=4, flat=((1, 0, 0), 0.6))
        t.tube([(x - 0.003, y + 0.009, 0.82), (x - 0.002, y + 0.009, 0.838 + 0.003 * k)], [0.0058 * k, 0.0012], "#ddd0ae", seg=8, n=4, flat=((1, 0, 0), 0.6))
    for i in range(3):
        t.tube([(0.003 + i * 0.0055, -0.899 + i * 0.004, 0.862), (0.003 + i * 0.0055, -0.901 + i * 0.004, 0.85)], [0.003, 0.001], "#e9dfc4", seg=8, n=4)
        t.tube([(0.0025 + i * 0.004, -0.872 + i * 0.003, 0.826), (0.0025 + i * 0.004, -0.875 + i * 0.003, 0.837)], [0.0025, 0.001], "#e9dfc4", seg=8, n=4)
    claws(t, None, toes, "#4a3a2c", "#1a1410", 0.036, 0.0062)
    t.mirror().mesh("horn", "Rang")
    g = np.random.default_rng(3)
    f = Hard()                                  # huyết hoả
    R = ("#ff5a1e", "#d8101c", "#5a0412")
    for y, z, H, r, n in ((-0.24, 0.56, 0.17, 0.05, 15), (-0.1, 0.56, 0.17, 0.05, 15), (0.03, 0.59, 0.12, 0.035, 9)):
        lua(f, (0, y, z), H, r, n, g, (0, 0.35, 1), R, (1.5, 0.9), 0.35, 0.34)
    for s in (1, -1):
        lua(f, (s * 0.04, -0.715, 0.903), 0.085, 0.006, 6, g, (s * 0.25, 0.75, 0.6), R, (1.8, 1.0), 0.3, 0.3)
        f.ball((s * 0.037, -0.718, 0.907), 0.0095, "#ff6a2a", glow=3)
    for i in (17, 20, 23):
        lua(f, sp[i] + [0, 0, 0.02], 0.1, 0.012, 4, g, (0, 0.8, 0.8), R, (1.3, 0.8), 0.4, 0.26)
    f.mesh("flame", "Lua", alpha=0.82)
    k = Hard()                                  # gân khô vắt trên xương
    for i in range(26):
        p = sp[g.integers(3, 24)] + [0, 0, 0.0]
        s = g.choice((1, -1))
        a = p + [s * 0.015, 0, -0.005]
        e = p + [s * g.uniform(0.05, 0.1), g.normal() * 0.05, -g.uniform(0.05, 0.2)]
        k.tube([a, (a + e) / 2 + [s * 0.02, 0, 0.0], e], [0.0036, 0.0024, 0.0008], "#4a2a20", "#7a3a2c", seg=6, n=12)
    k.mesh("skin", "Gan")


@quai("huyet_thu", "Huyết Thú", head=((0, -1.15, 1.0), 0.62), vung=HTN, hang="Tinh anh", canh_gioi="Trúc Cơ 1",
      goc="Ghép Cùng Kỳ (trâu lông nhím) với Chư Hoài (trâu bốn sừng) trong Sơn Hải Kinh, Tây Sơn Kinh và Bắc Sơn Kinh",
      moc=[(1.52, "u vai"), (1.08, "mắt"), (0.62, "bụng")],
      mau=[("#4a1a16", "da, lông"), ("#241010", "bờm, lưng"), ("#c9b690", "sừng"), ("#8a1c22", "gai lông"), ("#ff4a2a", "mắt")],
      chu_y=["Trọng tâm dồn về trước: u vai cao hơn hông 30 cm, cổ ngắn và to.",
             "Bốn sừng: cặp trên cong ra trước để húc, cặp dưới quặp xuống má.",
             "Gai như lông nhím mọc từ gáy tới hông, dựng lên khi nổi giận.",
             "Móng chẻ đôi, cẳng chân ngắn so với thân."],
      hanh_vi="Cào đất lấy đà rồi lao húc theo đường thẳng, húc trúng đá thì choáng. Dưới nửa máu thì dựng gai, bắn gai.",
      roi="Sừng huyết thú, huyết tinh lớn, yêu đan thượng phẩm")
def huyet_thu():
    sk, dk, bn = "#4a1a16", "#241010", "#c9b690"
    b = Soft(0.0125, 0.1)
    b.ball((0, -0.38, 0.98), (0.33, 0.46, 0.4), sk)
    b.ball((0, -0.3, 1.27), (0.2, 0.38, 0.22), sk)
    b.ball((0, 0.12, 0.92), (0.31, 0.5, 0.31), sk)
    b.ball((0, 0.6, 0.95), (0.27, 0.32, 0.29), sk)
    b.tube([(0, -0.62, 1.12), (0, -0.85, 1.1), (0, -1.0, 1.07)], [0.29, 0.235, 0.19], sk)
    b.tube([(0, -0.7, 0.8), (0, -0.92, 0.84)], [0.13, 0.08], sk)
    b.ball((0.23, -0.46, 0.93), (0.12, 0.2, 0.27), sk, R=rot(-14), sym=True)
    b.tube([(0.24, -0.55, 0.78), (0.25, -0.44, 0.6), (0.25, -0.46, 0.36)], [0.14, 0.115, 0.075], sk, k=0.07, sym=True)
    b.ball((0.25, -0.475, 0.355), (0.074, 0.08, 0.075), sk, k=0.04, sym=True)
    b.tube([(0.25, -0.47, 0.35), (0.252, -0.48, 0.15)], [0.062, 0.058], dk, k=0.03, sym=True)
    b.ball((0.2, 0.62, 0.86), (0.125, 0.24, 0.29), sk, R=rot(12), sym=True)
    b.tube([(0.21, 0.52, 0.72), (0.225, 0.5, 0.56), (0.22, 0.7, 0.4)], [0.155, 0.115, 0.07], sk, k=0.07, sym=True)
    b.tube([(0.22, 0.71, 0.4), (0.225, 0.66, 0.15)], [0.062, 0.056], dk, k=0.03, sym=True)
    b.ball((0.225, -0.49, 0.125), (0.07, 0.075, 0.05), dk, k=0.03, sym=True)
    b.ball((0.225, 0.65, 0.125), (0.068, 0.072, 0.05), dk, k=0.03, sym=True)
    b.tube([(0, 0.9, 1.05), (0, 1.02, 0.92), (0, 1.04, 0.68), (0, 1.0, 0.5)], [0.055, 0.038, 0.028, 0.024], sk)

    def paint(P, N, C):
        x, y, z = P.T
        n = fbm(P, 5, 4)
        C = mix(C, col(dk), np.clip(smooth(1.0, 1.35, z + 0.2 * (n - 0.5)) + smooth(0.45, 0.2, z), 0, 1) * 0.9)
        C = mix(C, col("#7a2c22"), smooth(0.5, 0.75, n) * smooth(1.2, 0.9, z) * 0.6)
        return C

    def co(P, N):                               # thớ cơ, nếp da cổ
        x, y, z = P.T
        c = np.sin(y * 60 + 14 * fbm(P, 3, 2)) * band(y, -0.85, 0.17) * 0.009
        return c + 0.022 * (fbm(P, 5, 3) - 0.5) + 0.005 * (fbm(P, 24, 3) - 0.5)

    body = b.mesh("skin", paint, co, name="Than", scale=44, rough=0.6)
    h = Soft(0.0072, 0.06)
    h.ball((0, -1.06, 1.08), (0.165, 0.17, 0.165), sk)
    h.tube([(0, -1.12, 1.04), (0, -1.28, 0.93), (0, -1.38, 0.86)], [0.14, 0.108, 0.1], sk, flat=((0, 1, 0.8), 0.95))
    h.ball((0, -1.41, 0.85), (0.1, 0.055, 0.075), dk, k=0.03)
    h.ball((0.1, -1.1, 0.98), (0.065, 0.11, 0.09), sk, sym=True)
    h.tube([(0, -1.08, 0.88), (0, -1.24, 0.79), (0, -1.34, 0.765)], [0.1, 0.073, 0.056], sk, k=0.025)
    h.tube([(0.05, -1.19, 1.135), (0.11, -1.16, 1.14), (0.155, -1.08, 1.12)], [0.03, 0.041, 0.024], dk, k=0.035, sym=True)
    h.ball((0.044, -1.452, 0.862), (0.018, 0.02, 0.0135), "#120606", k=0.012, R=rot(0, 24, 0), sym=True, op="sub", stain=0.01)
    h.tube([(0.105, -1.16, 0.852), (0.09, -1.28, 0.812), (0.06, -1.38, 0.79), (0, -1.43, 0.785)], [0.007, 0.0135, 0.0135, 0.0125], "#1a0606", k=0.01, sym=True, op="sub", stain=0.01)
    h.tube([(0.16, -1.0, 1.07), (0.27, -0.96, 1.05), (0.33, -0.95, 0.99)], [0.034, 0.05, 0.008], sk, k=0.03, flat=((0.3, -1, 0.5), 0.35), sym=True)
    h.eye((0.108, -1.19, 1.085), 0.0265, (0.85, -1, 0.0), "#ff4a2a", sk, open=0.55, tilt=20, pupil=0.3, glow=1.3, sclera="#3a0a08", iris_size=1.15)

    def nhd(P, N):
        x, y, z = P.T
        w = np.sin((z * 0.8 - y * 0.55) * 150 + 8 * np.abs(x) + 5 * fbm(P, 9, 2)) * smooth(-1.18, -1.28, y) * smooth(-1.42, -1.38, y) * (z > 0.86)
        return 0.0035 * w + 0.007 * (fbm(P, 16, 3) - 0.5)

    head = h.mesh("skin", lambda P, N, C: mix(C, col(dk), smooth(0.45, 0.7, fbm(P, 9, 4)) * 0.6), nhd, name="Dau", scale=60, rough=0.5)
    s = Hard()                                  # bốn sừng
    s.tube([(0.1, -1.03, 1.2), (0.26, -0.98, 1.27), (0.42, -1.06, 1.34), (0.46, -1.26, 1.43), (0.4, -1.42, 1.53)], [0.068, 0.062, 0.05, 0.032, 0.0008], "#4a3c2c", "#e6d8b6", seg=26, n=90, ridge=0.13, ridges=26, twist=0.6)
    s.tube([(0.145, -1.05, 1.09), (0.27, -1.0, 1.04), (0.33, -1.06, 0.88), (0.29, -1.24, 0.74), (0.22, -1.36, 0.72)], [0.05, 0.046, 0.038, 0.024, 0.0008], "#4a3c2c", "#e6d8b6", seg=24, n=80, ridge=0.13, ridges=22, twist=-0.5)
    s.tube([(0.062, -1.345, 0.8), (0.085, -1.4, 0.82), (0.095, -1.42, 0.88), (0.088, -1.415, 0.93)], [0.0165, 0.0145, 0.0095, 0.0006], "#c9b690", "#f3ead0", seg=14, n=20)
    for i in range(5):
        s.tube([(0.082 - i * 0.004 + 0.012, -1.2 - i * 0.03, 0.845 - i * 0.008), (0.082 - i * 0.004 + 0.012, -1.202 - i * 0.03, 0.818 - i * 0.008)], [0.009, 0.0015], "#c9b690", seg=8, n=4)
    s.mirror().mesh("horn", "Sung", rough=0.45)
    m = Hard()                                  # móng chẻ
    for y in (-0.49, 0.65):
        for dx in (-0.038, 0.038):
            m.lathe([(0.001, 0.115), (0.036, 0.115), (0.043, 0.07), (0.05, 0.02), (0.051, 0.0), (0.001, 0.0)], ["#1c1412", "#2c201a", "#3a2c24", "#2c201a", "#1c1412", "#1c1412"], c=(0.226 + dx * 1.05, y - 0.025, 0),
                    R=rot(8, 0, -dx * 160), seg=26, squash=(0.82, 1.5))
        m.tube([(0.19, y + 0.075, 0.15), (0.188, y + 0.1, 0.12)], [0.0185, 0.006], "#1c1412", seg=10, n=6)
        m.tube([(0.262, y + 0.075, 0.15), (0.265, y + 0.1, 0.12)], [0.0185, 0.006], "#1c1412", seg=10, n=6)
    m.mirror().mesh("horn", "Mong", rough=0.5)

    def flow(P):
        x, y, z = P.T
        f = np.stack([0.4 * np.sign(x) * smooth(0, 0.1, np.abs(x)), np.ones(len(P)), np.full(len(P), -0.75)], 1)
        l = smooth(0.55, 0.4, z)[:, None]
        return f * (1 - l) + np.array([0, 0.1, -1.0]) * l

    def length(P, N):
        x, y, z = P.T
        L = 0.011 + 0.075 * smooth(1.05, 1.3, z) * smooth(0.5, 0.0, y) + 0.12 * band(y, -0.78, 0.2) * smooth(0.95, 0.8, z)
        L = np.where((z < 0.24) & (z > 0.12), 0.06, L)
        return np.where((y > 0.93) & (z < 0.62), 0.17, L)

    fur(body, 150000, length, flow, lift=0.25, radius=0.0019, clump=0.035, clumping=0.6, tip=1.6, root=0.5, droop=0.3)
    fur(head, 26000, lambda P, N: np.where(P[:, 1] > -1.13, 0.05 * smooth(-1.17, -1.05, P[:, 1]) + 0.008, 0.005) * (P[:, 1] > -1.33) * (np.linalg.norm(np.abs(P) - [0.115, 1.2, 1.087], axis=1) > 0.034),
        lambda P: np.stack([P[:, 0] * 2, np.ones(len(P)), np.full(len(P), 0.2)], 1), lift=0.3, radius=0.0016, clump=0.026, clumping=0.55, tip=1.6, root=0.5, seed=8)
    q = Hard()                                  # gai lông nhím
    P, N, _ = K.rai(body, 5200, 4)
    g = np.random.default_rng(2)
    for p, n in zip(P, N):
        y, z = p[1], p[2]
        if n[2] < 0.28 or y < -0.78 or y > 0.72 or z < 0.95:
            continue
        k = math.exp(-((y + 0.3) / 0.5) ** 2) * smooth(0.28, 0.75, n[2])
        if g.random() > 0.35 + 0.5 * k:
            continue
        L = 0.13 + 0.27 * k * g.uniform(0.75, 1.15)
        d = unit(n * 0.75 + np.array([0, 0.95, 0.25]) + g.normal(size=3) * 0.1)
        q.tube([p - n * 0.01, p + d * L * 0.5, p + d * L + [0, 0.02, -0.02 * L]], [0.0078, 0.0066, 0.0005], "#1c0c0c", "#c2333a" if g.random() < 0.7 else "#e6d2b0", seg=7, n=7)
    q.mesh("horn", "Gai", rough=0.35)


# ================================================================ Yêu Vương Điện
def than_nguoi(b, H, c, m=1.0, arm=0.0):
    """Thân người cơ bắp cao H (chưa có đầu, bàn tay). m: độ vạm vỡ. arm: dang tay thêm. Trả về các khớp bên trái (+x)."""
    def B(p, r, k=0.03, **o):
        b.ball(np.array(p) * H, np.array(r) * H * np.array([m, m, 1]), c, k=k * H, sym=p[0] != 0, **o)

    def T(p, r, k=0.025, **o):
        b.tube(np.array(p) * H, np.array(r) * H * m, c, k=k * H, sym=p[0][0] != 0 or p[-1][0] != 0, **o)

    J = dict(vai=np.array([0.128 * m, 0.0, 0.79]), khuyu=np.array([0.165 * m + arm * 0.6, 0.008, 0.625]), co_tay=np.array([0.19 * m + arm, -0.035, 0.485]),
             hang=np.array([0.055 * m, 0.0, 0.5]), goi=np.array([0.075 * m, -0.012, 0.285]), co_chan=np.array([0.085 * m, 0.018, 0.055]))
    B((0, 0.004, 0.525), (0.083, 0.058, 0.055))
    B((0, 0.0, 0.605), (0.07, 0.05, 0.07))
    B((0, 0.0, 0.705), (0.092, 0.066, 0.09))
    B((0.045 * m, -0.045, 0.738), (0.05, 0.027, 0.036), 0.012)
    B((0.07 * m, 0.02, 0.69), (0.034, 0.04, 0.072), 0.02)
    for z in (0.575, 0.612, 0.648):
        B((0.021 * m, -0.05, z), (0.019, 0.011, 0.0165), 0.008)
    T([(0, 0.012, 0.8), (0, -0.002, 0.88)], [0.043, 0.032])
    T([(0.025, 0.016, 0.85), (0.1 * m, 0.01, 0.808)], [0.026, 0.026])
    B(tuple(J["vai"]), (0.038, 0.041, 0.044), 0.018)
    s, e, w = J["vai"], J["khuyu"], J["co_tay"]
    T([s, s * 0.5 + e * 0.5 + [0, -0.004, 0], e], [0.031, 0.034, 0.024], 0.018)
    T([e, e * 0.68 + w * 0.32, w], [0.025, 0.03, 0.017], 0.014)
    h, g, a = J["hang"], J["goi"], J["co_chan"]
    B((0.042 * m, 0.034, 0.505), (0.045, 0.042, 0.048), 0.02)
    T([h, h * 0.55 + g * 0.45 + [0.004, -0.008, 0], g], [0.052, 0.049, 0.033], 0.02)
    B((g[0], g[1] - 0.014, g[2]), (0.026, 0.024, 0.028), 0.014)
    T([g, g * 0.62 + a * 0.38 + [0, 0.012, 0], a], [0.032, 0.036, 0.018], 0.016)
    return {k: v * H for k, v in J.items()}


def ban_tay(b, w, H, c, m=1.0, long=1.0, vuot=None, mau="#1a1412"):
    """Bàn tay buông, ngón hơi co. vuot: Hard để thêm vuốt."""
    s = H * m
    p = np.asarray(w, float) + np.array([0.006, -0.012, -0.04]) * H
    b.ball(p, np.array([0.0135, 0.025, 0.03]) * s, c, k=0.012 * H, sym=True)
    for i in range(4):
        o = p + np.array([0.0, -0.021 + i * 0.0135, -0.024]) * s
        l = (0.043, 0.049, 0.046, 0.036)[i] * s * long
        q = [o, o + [0.006 * s, -0.003 * s, -l * 0.5], o + [0.0, -0.006 * s, -l * 0.95]]
        b.tube(q, np.array([0.0076, 0.0068, 0.0052]) * s, c, k=0.004 * H, sym=True)
        if vuot is not None:
            e = q[-1]
            vuot.tube([e + [0, 0, 0.003 * s], e + [-0.002 * s, -0.003 * s, -0.014 * s * long], e + [-0.009 * s, -0.005 * s, -0.028 * s * long]], np.array([0.0052, 0.004, 0.0003]) * s, mau, seg=10, n=10)
    o = p + np.array([-0.004, -0.024, 0.008]) * s
    q = [o, o + np.array([-0.006, -0.016, -0.018]) * s, o + np.array([-0.008, -0.02, -0.036]) * s]
    b.tube(q, np.array([0.0088, 0.0076, 0.0055]) * s, c, k=0.008 * H, sym=True)
    if vuot is not None:
        vuot.tube([q[-1], q[-1] + np.array([-0.002, -0.004, -0.012]) * s, q[-1] + np.array([-0.006, -0.003, -0.024]) * s], np.array([0.0054, 0.004, 0.0003]) * s, mau, seg=10, n=10)


def nam_tay(b, w, H, c, truc, m=1.0, sym=True):
    """Bàn tay nắm quanh một cán chạy theo hướng truc. Trả về tâm cán."""
    s = H * m
    t = unit(truc)
    p = np.asarray(w, float) + np.array([0.004, -0.02, -0.036]) * H
    f = unit(np.cross(t, [1.0, 0, 0]))
    f = f if f[1] < 0 else -f
    g = p + f * 0.012 * s
    b.ball(p + [0.008 * s, 0, 0], np.array([0.017, 0.024, 0.029]) * s, c, k=0.012 * H, sym=sym)
    for i in range(4):
        o = g + t * (0.021 - i * 0.0142) * s
        a = np.cross(t, f)
        a = a if a[0] > 0 else -a
        q = [o + a * 0.014 * s, o + (a * 0.012 + f * 0.017) * s, o + (-a * 0.007 + f * 0.021) * s, o + (-a * 0.017 + f * 0.007) * s]
        b.tube(q, np.array([0.0084, 0.0082, 0.0075, 0.0062]) * s, c, k=0.003 * H, sym=sym)
    return g


def giap_vay(h, day, S, nu, nv, w, l, c, cord="#8c1a14", t=0.004, tone=0.18, khep=True, g=None):
    """Giáp phiến: S(u, v) là mặt cong (u đi xuống, v đi vòng). Mỗi phiến một miếng dày, buộc dây."""
    g = g or np.random.default_rng(1)
    e = 1e-3
    for i in range(nu):
        for j in range(nv):
            v = (j + 0.5 * (i % 2 if khep else 0) + (0 if khep else 0.5)) / nv
            u = i / max(nu - 1, 1)
            p = S(u, v)
            d = unit(S(u + e, v) - S(u - e, v))
            s = unit(S(u, v + e) - S(u, v - e))
            n = unit(np.cross(d, s))
            r = unit(np.cross(n, d))
            a, b = np.linspace(0, 1, 6)[:, None, None], np.linspace(-1, 1, 5)[None, :, None]
            wb = (w / 2) * (1 - 0.35 * np.clip((a - 0.72) / 0.28, 0, 1) ** 2)
            X = p + d * (a - 0.12) * l + r * b * wb + n * (t * (1.6 + 1.6 * a) - 0.14 * w * b ** 2)
            h.slab(X, t, np.clip(col(c) * g.uniform(1 - tone, 1 + tone), 0, 1))
            if day is not None:
                for k in (-0.22, 0.22):
                    q = p + d * 0.42 * l + r * k * w + n * t * 2.6
                    day.tube([q - d * 0.12 * l, q + n * t * 0.5, q + d * 0.12 * l], [t * 0.55] * 3, cord, seg=6, n=4)


def vong(prof, y0=0.0, a0=0.0, a1=math.tau):
    """Mặt trụ elip theo bảng (z, rx, ry[, dịch y]): u từ trên xuống, v vòng từ phía trước."""
    z, rx, ry = (np.array([p[i] for p in prof]) for i in range(3))
    dy = np.array([p[3] if len(p) > 3 else 0 for p in prof])
    q = np.linspace(0, 1, len(prof))

    def S(u, v):
        a = a0 + (a1 - a0) * v
        return np.array([np.interp(u, q, rx) * math.sin(a), y0 + np.interp(u, q, dy) - np.interp(u, q, ry) * math.cos(a), np.interp(u, q, z)])
    return S


def vay_vai(c, r, dai, s=1):
    """Mặt giáp vai: chỏm ôm vai rồi buông xuống cánh tay."""
    def S(u, v):
        f = (v - 0.5) * math.radians(190)
        th = math.radians(18) + min(u / 0.55, 1) * math.radians(72)
        z = r * math.cos(th) - max(u - 0.55, 0) / 0.45 * dai
        k = r * math.sin(th) * (1 + 0.12 * max(u - 0.55, 0))
        return np.asarray(c) + np.array([k * math.cos(f), k * math.sin(f), z])
    return S


def vai_ao(h, prof, c1, c2, y0=0, nep=11, sau=0.02, nu=30, nv=200, a0=0.0, a1=math.tau, seed=0, rach=0.0):
    """Vạt vải có nếp gấp, sâu dần về dưới."""
    S = vong(prof, y0, a0, a1)
    u, v = np.linspace(0, 1, nu), np.linspace(0, 1, nv)
    X = np.array([[S(a, b) for b in v] for a in u])
    C0 = np.array([0, y0, 0])
    R = unit((X - C0) * [1, 1, 0])
    w = np.sin(v * nep * math.tau + 2.2 * np.sin(v * 9 + seed)) + 0.4 * np.sin(v * nep * 2.7 * math.tau + seed)
    X = X + R * (w[None] * sau * (0.15 + 0.85 * u[:, None]))[..., None]
    if rach:
        X[-6:, :, 2] += (np.linspace(0, 1, 6)[:, None] ** 2 * rach * (noise(np.stack([v * 60, v * 0, v * 0 + seed], 1)) - 0.2)[None])
    C = mix(col(c1), col(c2), np.repeat(u ** 2, nv)).reshape(nu, nv, 3) * (0.72 + 0.28 * w[None, :, None])
    h.grid(X, np.clip(C, 0, 1))


def ung(a, s, vien=None):
    """Ủng mũi hếch: da may, đế dày. a: khớp cổ chân trái, s: tỉ lệ (1 = người 1,5 m)."""
    b = Soft(0.0048 * s ** 0.6, 0.02 * s)
    W = lambda x, y, z: np.array([a[0] + x * s, a[1] + y * s, z * s])
    L = "#2a201d"
    b.tube([W(0, 0.0, 0.17), W(0, 0.003, 0.09)], np.array([0.046, 0.041]) * s, L, sym=True)
    b.ball(W(0, 0.018, 0.05), np.array([0.039, 0.045, 0.043]) * s, L, sym=True)
    b.tube([W(0, -0.01, 0.075), W(0.006, -0.065, 0.047), W(0.011, -0.115, 0.034), W(0.012, -0.15, 0.036)], np.array([0.04, 0.037, 0.033, 0.021]) * s, L, sym=True)
    b.tube([W(0.012, -0.155, 0.036), W(0.012, -0.18, 0.05), W(0.012, -0.182, 0.072)], np.array([0.018, 0.012, 0.006]) * s, L, sym=True, k=0.012 * s)
    b.box(W(0.006, -0.05, -0.02), np.array([0.2, 0.3, 0.02]) * s, 0.002, L, k=0.002 * s, sym=True, op="sub")
    b.mesh("skin", lambda P, N, C: C * (0.75 + 0.6 * fbm(P, 22 / s, 3))[:, None], lambda P, N: 0.004 * s * np.sin(P[:, 2] / s * 95 + 5 * fbm(P, 9 / s, 2)) * band(P[:, 2] / s, 0.105, 0.03), name="Ung", rough=0.55)
    h = Hard()                                  # đế
    t = np.linspace(0, math.tau, 48, endpoint=False)
    c, k = np.cos(t), np.sin(t)
    x = 0.006 + (0.036 + 0.005 * (-c)) * k * np.abs(np.sin(t)) ** 0.0
    y = -0.05 - 0.102 * c
    pr = [(0.6, 0.0), (0.97, 0.0), (1.0, 0.004), (1.0, 0.014), (0.96, 0.018), (0.6, 0.018)]
    X = np.stack([np.stack([(a[0] / s + 0.006 + (x - 0.006) * q), a[1] / s - 0.05 + (y + 0.05) * q, z + 0.42 * np.maximum(-y - 0.105, 0)], 1) for q, z in pr]) * s
    h.grid(X, col(vien or "#5a4a3a"), wrap=True)
    h.mirror().mesh("skin" if vien is None else "metal", "De", rough=0.6)


def mat_thu(b, h, r, c, R, s, color, mat="#ff5a1e", sung="#cdbb92"):
    """Mặt thú trang trí trên giáp: b (kim loại), h (mắt), r (răng, sừng). R: cột = phải, lên, ra ngoài."""
    R = np.asarray(R, float)
    W = lambda p: np.asarray(c, float) + R @ (np.asarray(p, float) * s)
    k = 0.16 * s
    b.ball(W((0, 0, 0)), np.array([0.82, 0.8, 0.34]) * s, color, k=k, R=R)
    for q in (1, -1):
        b.tube([W((q * 0.1, 0.3, 0.42)), W((q * 0.42, 0.42, 0.42)), W((q * 0.82, 0.72, 0.18))], np.array([0.11, 0.15, 0.05]) * s, color, k=k)
        b.ball(W((q * 0.42, -0.12, 0.32)), np.array([0.25, 0.2, 0.18]) * s, color, k=k, R=R)
        b.ball(W((q * 0.13, -0.08, 0.56)), np.array([0.12, 0.1, 0.1]) * s, color, k=k * 0.5, R=R)
        b.ball(W((q * 0.33, 0.17, 0.44)), np.array([0.17, 0.1, 0.16]) * s, "#0a0606", k=k * 0.4, R=R, op="sub", stain=0.04 * s)
        h.ball(W((q * 0.33, 0.17, 0.33)), 0.115 * s, mat, glow=2.5, seg=16, rings=10)
        r.tube([W((q * 0.3, -0.32, 0.42)), W((q * 0.33, -0.52, 0.5)), W((q * 0.3, -0.76, 0.46))], np.array([0.09, 0.07, 0.006]) * s, "#e6d9b8", seg=10, n=8)
        r.tube([W((q * 0.52, 0.6, 0.15)), W((q * 0.85, 0.85, 0.22)), W((q * 0.95, 1.25, 0.32))], np.array([0.13, 0.1, 0.006]) * s, "#5a4a34", sung, seg=14, n=20, ridge=0.15, ridges=8)
        for i in range(2):
            r.tube([W((q * (0.07 + 0.11 * i), -0.34, 0.5)), W((q * (0.07 + 0.11 * i), -0.5, 0.5))], np.array([0.05, 0.01]) * s, "#e6d9b8", seg=8, n=4)
    b.tube([W((0, 0.32, 0.4)), W((0, 0.08, 0.6))], np.array([0.08, 0.12]) * s, color, k=k)
    b.tube([W((-0.5, -0.3, 0.3)), W((0, -0.38, 0.45)), W((0.5, -0.3, 0.3))], np.array([0.05, 0.12, 0.05]) * s, "#0a0606", k=k * 0.5, op="sub", stain=0.04 * s)


@quai("hoa_yeu", "Hoả Yêu", head=((0, -0.12, 1.24), 0.36), vung=YVD, hang="Thường", canh_gioi="Trúc Cơ",
      goc="Yêu quái sinh từ dung nham núi lửa Ma Thần: vỏ đá nguội bên ngoài, dung nham chảy trong kẽ nứt",
      moc=[(1.25, "mắt"), (1.07, "vai"), (0.68, "háng")],
      mau=[("#1e1614", "vỏ đá nguội"), ("#a01808", "kẽ nứt tối"), ("#ffb52e", "dung nham"), ("#ff7a1c", "lửa"), ("#0e0c10", "sừng hắc diệu")],
      chu_y=["Dáng người gù, tay dài, vuốt dài bằng bàn tay.",
             "Kẽ nứt dung nham là texture phát sáng, đập theo nhịp khi sắp ra đòn.",
             "Lửa ở đầu, lưng và cẳng tay là hạt, không dựng thành lưới trong game.",
             "Sừng và các mảnh quanh hông là hắc diệu thạch, cạnh sắc như kính vỡ."],
      hanh_vi="Phun lửa hình quạt, để lại vũng dung nham dưới chân, chết thì nổ.", roi="Hoả tinh, lõi dung nham")
def hoa_yeu():
    H, c = 1.36, "#1e1614"
    g = np.random.default_rng(13)
    b = Soft(0.0072, 0.04)
    v = Hard()
    J = than_nguoi(b, H, c, 1.22, 0.05)
    ban_tay(b, J["co_tay"], H, c, 1.35, 1.25, v, "#0e0c10")
    b.ball((0, 0.075, 1.06), (0.17, 0.09, 0.11), c)
    a = J["co_chan"]
    b.tube([a + [0, 0.02, 0.0], a + [0.005, -0.02, -0.035], a + [0.014, -0.11, -0.05]], [0.034, 0.036, 0.034], c, sym=True, k=0.03)
    for i in range(3):
        o = a + [-0.014 + i * 0.027, -0.125 + 0.008 * abs(i - 1), -0.052]
        b.tube([o, o + [(i - 1) * 0.008, -0.04, -0.004]], [0.0185, 0.015], c, k=0.012, sym=True)
        v.tube([o + [(i - 1) * 0.008, -0.045, 0], o + [(i - 1) * 0.012, -0.075, 0.004], o + [(i - 1) * 0.014, -0.102, -0.014]], [0.014, 0.0105, 0.001], "#0e0c10", seg=10, n=10)
    b.tube([(0, 0.06, 0.74), (0, 0.17, 0.69), (0, 0.3, 0.67), (0, 0.41, 0.76), (0, 0.43, 0.9), (0, 0.5, 1.0)], [0.055, 0.042, 0.033, 0.026, 0.02, 0.012], c)
    lv = dict(scale=8.5, power=2.4, width=0.05, nguoi=5, c1="#7a0a02", c15="#ff3a04", c2="#ff9a1e")
    b.mesh("lava", lambda P, N, C: mix(C, col("#3a2a26"), smooth(0.45, 0.7, fbm(P, 12, 4))), lambda P, N: 0.03 * (fbm(P, 13, 4) - 0.5), name="Than", **lv)
    h = Soft(0.0046, 0.03)
    h.ball((0, -0.095, 1.265), (0.078, 0.092, 0.085), c)
    h.tube([(0, -0.02, 1.13), (0, -0.07, 1.22)], [0.068, 0.062], c)
    h.tube([(0.012, -0.175, 1.292), (0.05, -0.168, 1.302), (0.085, -0.12, 1.322)], [0.0165, 0.021, 0.008], c, k=0.018, sym=True)
    h.ball((0.052, -0.145, 1.228), (0.028, 0.03, 0.024), c, k=0.018, sym=True)
    h.tube([(0, -0.175, 1.27), (0, -0.197, 1.235)], [0.011, 0.018], c, k=0.014)
    h.tube([(0.058, -0.075, 1.2), (0.045, -0.125, 1.162), (0, -0.182, 1.146)], [0.024, 0.023, 0.026], c, k=0.018, sym=True)
    h.ball((0, -0.11, 1.17), (0.045, 0.06, 0.028), c, k=0.015)
    h.tube([(0.018, -0.18, 1.14), (0.024, -0.195, 1.11)], [0.013, 0.003], c, k=0.01, sym=True)
    h.tube([(-0.066, -0.13, 1.205), (-0.035, -0.175, 1.187), (0, -0.19, 1.182), (0.035, -0.175, 1.187), (0.066, -0.13, 1.205)], [0.006, 0.0155, 0.019, 0.0155, 0.006], "#ffb52e", k=0.008, op="sub", stain=0.006)
    h.ball((0.034, -0.176, 1.262), (0.0205, 0.024, 0.0115), "#ffb52e", k=0.006, R=rot(0, 20, 0), sym=True, op="sub", stain=0.004)
    h.tube([(0.07, -0.08, 1.27), (0.115, -0.05, 1.3), (0.15, -0.03, 1.345)], [0.02, 0.018, 0.002], c, k=0.014, flat=((0.3, -1, 0), 0.35), sym=True)
    h.mesh("lava", lambda P, N, C: C, lambda P, N: 0.006 * (fbm(P, 26, 4) - 0.5), name="Dau", scale=11, power=2.2, width=0.035, nguoi=9, c1="#7a0a02", c15="#ff3a04", c2="#ff9a1e")
    e = Hard()
    e.ball((0.033, -0.158, 1.262), (0.0175, 0.013, 0.0095), "#ffa81e", R=rot(0, 20, 0), glow=3.5)
    e.mirror()
    e.ball((0, -0.14, 1.185), (0.045, 0.028, 0.013), "#ff6a0e", glow=2.5)
    e.mesh("glow", "Mat")
    t = Hard()
    for i in range(5):
        x = 0.006 + i * 0.0105
        y = -0.192 + 9 * x * x
        L = 0.03 if i == 2 else 0.018
        t.tube([(x, y, 1.203 + 1.5 * x * x), (x, y - 0.004, 1.203 - L + 1.5 * x * x)], [0.0062, 0.0006], "#0e0c10", "#3a2620", seg=8, n=5)
        t.tube([(x + 0.004, y, 1.168 + 2 * x * x), (x + 0.004, y - 0.003, 1.168 + 0.7 * L + 2 * x * x)], [0.0058, 0.0006], "#0e0c10", "#3a2620", seg=8, n=5)
    t.tube([(0.05, -0.105, 1.33), (0.105, -0.09, 1.4), (0.13, -0.13, 1.49), (0.105, -0.22, 1.55)], [0.029, 0.026, 0.017, 0.0006], "#0e0c10", "#2c2430", seg=8, n=34, ridge=0.16, ridges=9, twist=1.2)
    t.join(v)
    t.mirror().mesh("horn", "Sung", rough=0.16)
    r = Hard()                                  # mảng đá nguội dày ở vai, lưng, cẳng tay
    P, N, _ = K.rai(K.PARTS[0], 900, 5)
    for i, (p, n) in enumerate(zip(P, N)):
        z = p[2]
        if not ((z > 0.98 and abs(p[0]) > 0.1) or (p[1] > 0.06 and 0.75 < z < 1.15) or (abs(p[0]) > 0.24 and z < 0.86) or (0.2 < z < 0.45 and n[1] < -0.2)):
            continue
        if g.random() > 0.62:
            continue
        A = unit(np.cross(n, [0.2, 0.1, 1]))
        q = g.uniform(0.016, 0.052) * (0.75 if z < 0.5 else 1)
        A = unit(A + np.cross(n, A) * g.normal() * 0.8)
        r.rock(p - n * q * 0.12, (q, q * g.uniform(0.55, 1.0), q * 0.48), "#2a201d", R=np.stack([A, np.cross(n, A), n], 1), seed=i, cut=20, rough=0.55)
    r.mesh("stone", "Vo", scale=30)
    vv = Hard()                                 # mảnh hắc diệu mọc lởm chởm quanh hông
    W = vong([(0.77, 0.135, 0.1, 0.012), (0.71, 0.168, 0.13, 0.02), (0.62, 0.178, 0.142, 0.022)])
    for i, (n, L) in enumerate(((17, 0.12), (19, 0.15), (17, 0.17))):
        for k in range(n):
            v0 = (k + 0.5 * (i % 2) + g.uniform(-0.2, 0.2)) / n
            o = W(i / 2, v0)
            a = v0 * math.tau
            ra = np.array([math.sin(a), -math.cos(a), 0])
            truoc = 1 + 0.35 * max(math.cos(a), 0) ** 4 + 0.35 * max(-math.cos(a), 0) ** 4        # dài hơn ở trước, sau
            vv.crystal(o - ra * 0.02 + [0, 0, 0.02], ra * g.uniform(0.12, 0.42) + [g.normal() * 0.1, 0, -1], L * g.uniform(0.65, 1.2) * truoc, g.uniform(0.02, 0.032), "#0e0c10", "#2e2026", sides=5)
    vv.mesh("horn", "HacDieu", rough=0.2)
    f = Hard()
    lua(f, (0, -0.045, 1.33), 0.34, 0.06, 26, g, (0, 0.45, 1), sway=0.32, w=0.3)
    lua(f, (0, 0.09, 1.2), 0.26, 0.055, 12, g, (0, 0.75, 1), sway=0.32, w=0.3)
    for z in (1.08, 0.98, 0.88):
        lua(f, (0, 0.13, z), 0.2, 0.05, 8, g, (0, 0.8, 1), sway=0.32, w=0.3)
    for s in (1, -1):
        w, k = J["co_tay"] * [s, 1, 1], J["khuyu"] * [s, 1, 1]
        lua(f, w * 0.45 + k * 0.55 + [s * 0.02, 0.03, 0], 0.2, 0.03, 9, g, (s * 0.35, 0.55, 1), sway=0.3, w=0.3)
        lua(f, J["vai"] * [s, 1, 1] + [s * 0.02, 0.02, 0.05], 0.18, 0.045, 8, g, (s * 0.3, 0.4, 1), sway=0.3, w=0.3)
    lua(f, (0, 0.495, 0.985), 0.24, 0.018, 11, g, (0, 0.45, 1), sway=0.32, w=0.32)
    f.mesh("flame", "Lua", alpha=0.85)


@quai("ma_binh", "Ma Binh", head=((0, -0.05, 1.4), 0.33), vung=YVD, hang="Thường", canh_gioi="Trúc Cơ",
      goc="Tử sĩ canh thành quỷ: xác khô mặc giáp phiến kiểu minh quang khải, mặt nạ sắt, khiên mặt thú, đại đao",
      moc=[(1.4, "mắt"), (1.21, "vai"), (0.8, "đai")],
      mau=[("#33343a", "giáp sắt"), ("#8a6a34", "đồng"), ("#6e1216", "vải, dây"), ("#5a544c", "da khô"), ("#ff4a1e", "mắt")],
      chu_y=["Giáp ngực, giáp váy là các hàng phiến sắt chồng lên nhau, buộc dây đỏ.",
             "Tay trái đeo khiên tròn mặt thú, tay phải cầm đại đao lưỡi cong.",
             "Khiên, đao, mũ là mảnh riêng để đổi trang bị ra biến thể.",
             "Mặt nạ sắt che kín, sau khe mắt chỉ có ánh lửa."],
      hanh_vi="Đi hàng ngang, giơ khiên đỡ đòn chính diện, phải đánh vòng ra sau.", roi="Ma thiết, mảnh giáp, hoả tinh")
def ma_binh():
    H, sk, ir, br, cl = 1.5, "#5a544c", "#33343a", "#8a6a34", "#6e1216"
    b = Soft(0.0085, 0.03)
    J = than_nguoi(b, H, "#241c1c", 1.08, 0.055)
    b.mesh("cloth", name="AoLot")
    tr = unit([-0.16, -0.62, -0.62])            # hướng lưỡi đao, bên phải của nó (-x)
    f = Soft(0.0042, 0.015)
    cn = nam_tay(f, J["co_tay"] * [-1, 1, 1] * np.array([1, 1, 1]), H, sk, tr, 1.15, sym=False)
    nam_tay(f, J["co_tay"], H, sk, (0.3, 0.2, 1), 1.15, sym=False)
    f.mesh("skin", name="Tay", scale=90)
    d1, d2 = Hard(), Hard()
    g = np.random.default_rng(2)
    giap_vay(d1, d2, vong([(1.235, 0.088, 0.078, 0.012), (1.2, 0.135, 0.104, 0.004), (1.13, 0.172, 0.13), (1.02, 0.164, 0.127), (0.92, 0.137, 0.11), (0.84, 0.142, 0.114)]), 11, 26, 0.043, 0.062, ir, cl, g=g)
    for a0, a1, n in ((-0.15, 1.35, 7), (1.75, 3.0, 6), (3.28, 4.53, 6), (4.93, 6.43, 7)):
        giap_vay(d1, d2, vong([(0.8, 0.148, 0.12), (0.66, 0.2, 0.165), (0.5, 0.235, 0.2)], 0, a0, a1), 7, n, 0.041, 0.064, ir, cl, khep=False, g=g)
    s1, s2 = Hard(), Hard()
    giap_vay(s1, s2, vay_vai(J["vai"] + [0.0, 0, 0.005], 0.093, 0.11), 7, 9, 0.041, 0.056, ir, cl, khep=False, g=g)
    d1.join(s1.mirror())
    d2.join(s2.mirror())
    d1.mesh("metal", "GiapPhien", rough=0.42)
    d2.mesh("cloth", "Day")
    # giáp tấm: hộ tâm, vòng cổ, ống tay, ống chân, giày
    p = Soft(0.0055, 0.01)
    e, w, kn, an = J["khuyu"], J["co_tay"], J["goi"], J["co_chan"]
    p.tube([e * 0.8 + w * 0.2, e * 0.5 + w * 0.5, w], [0.052, 0.05, 0.037], ir, sym=True)
    p.ball(e + [0.005, 0.02, 0], (0.044, 0.044, 0.05), br, sym=True)
    p.tube([kn * 0.86 + an * 0.14 + [0, -0.006, 0], kn * 0.5 + an * 0.5, an + [0, 0, 0.02]], [0.058, 0.06, 0.042], ir, sym=True)
    p.ball(kn + [0, -0.03, 0.0], (0.05, 0.038, 0.058), br, sym=True)
    p.tube([kn * 0.8 + an * 0.2 + [0, -0.062, 0], an + [0, -0.045, 0.03]], [0.01, 0.008], br, sym=True)
    p.mesh("metal", lambda P, N, C: mix(C, col("#4a2a1a"), smooth(0.52, 0.72, fbm(P, 12, 4)) * 0.7), name="GiapTam", rough=0.4)
    ung(an, 1.0)
    o = Hard()
    for q, rr in ((0.24, 0.054), (0.93, 0.039)):
        o.dai(e * (1 - q) + w * q, w - e, rr, 0.026, br, 0.0035)
    for q, rr in ((0.2, 0.06), (0.8, 0.0475)):
        o.dai(kn * (1 - q) + an * q, an - kn, rr, 0.026, br, 0.0035)
    o.mirror()
    o.lathe([(0.001, 0.034), (0.014, 0.032), (0.018, 0.024), (0.045, 0.02), (0.064, 0.011), (0.068, 0.006), (0.073, 0.014), (0.084, 0.011), (0.089, -0.012)], [br, br, br, ir, ir, br, br, br, br], c=(0, -0.138, 1.06), R=rot(90), seg=56)
    for i in range(12):
        a = i * math.tau / 12
        o.ball((0.0785 * math.cos(a), -0.151, 1.06 + 0.0785 * math.sin(a)), 0.0052, br, seg=10, rings=7)
    a = np.linspace(0, math.tau, 61)
    o.tube(np.stack([0.171 * np.sin(a), -0.133 * np.cos(a), np.full(61, 1.06)], 1), np.full(61, 0.0085), "#4a1414", seg=8, n=120)
    o.tube([(0, -0.138, 1.2), (0, -0.147, 1.08), (0, -0.13, 0.94), (0, -0.132, 0.84)], [0.0085, 0.0085, 0.0085, 0.0085], "#4a1414", seg=10, n=24, flat=((0, -1, 0), 0.5))
    o.lathe([(0.078, -0.03), (0.082, -0.028), (0.093, 0.02), (0.105, 0.058), (0.111, 0.062), (0.112, 0.054), (0.1, 0.01), (0.092, -0.032)], [ir, ir, ir, br, br, br, ir, ir], c=(0, 0.012, 1.245), seg=64, squash=(1, 0.95))
    for z, rr, t in ((0.815, 0.0, 0.021), (0.845, -0.004, 0.012), (0.785, 0.004, 0.012)):
        a = np.linspace(0, math.tau, 61)
        o.tube(np.stack([(0.15 + rr) * np.sin(a), -(0.123 + rr) * np.cos(a), np.full(61, z)], 1), np.full(61, t), "#2a1a14" if t > 0.02 else br, seg=10, n=120)
    o.mesh("metal", "Dai", rough=0.35)
    b2, m, r = Soft(0.0032, 0.01), Hard(), Hard()
    mat_thu(b2, m, r, (0, -0.135, 0.815), np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float), 0.052, br)
    for s in (1, -1):                           # thú nuốt vai
        n = unit([s * 0.8, -0.5, 0.36])
        A = unit(np.cross([0, 0, 1.0], n))
        mat_thu(b2, m, r, J["vai"] * [s, 1, 1] + n * 0.093, np.stack([A, np.cross(n, A), n], 1), 0.062, br)
    # khiên
    n = unit([0.5, -0.86, 0.05])
    A = unit(np.cross([0, 0, 1.0], n))
    U = np.cross(n, A)
    Rk = np.stack([A, U, n], 1)
    kc = w + np.array([0.045, -0.085, 0.02])
    mat_thu(b2, m, r, kc + n * 0.035, Rk, 0.13, br)
    b2.mesh("metal", lambda P, N, C: mix(C, col("#2c1c10"), smooth(0.45, 0.65, fbm(P, 30, 3)) * 0.75), name="MatThu", rough=0.36)
    k = Hard()
    k.lathe([(0.001, 0.045), (0.1, 0.042), (0.18, 0.027), (0.235, 0.008), (0.24, 0.015), (0.262, 0.013), (0.27, 0.0), (0.262, -0.012), (0.235, -0.006), (0.001, 0.02)],
            [ir, ir, ir, ir, br, br, br, br, "#3a2618", "#3a2618"], c=kc, R=Rk, seg=80)
    for i in range(16):
        a = i * math.tau / 16
        k.ball(kc + Rk @ np.array([0.251 * math.cos(a), 0.251 * math.sin(a), 0.016]), 0.0105, br, seg=12, rings=8)
    for i in range(8):
        a = (i + 0.5) * math.tau / 8
        k.tube([kc + Rk @ np.array([q * math.cos(a), q * math.sin(a), z]) for q, z in ((0.14, 0.036), (0.19, 0.026), (0.235, 0.012))], [0.008, 0.007, 0.005], br, seg=8, n=8)
    k.mesh("metal", "Khien", rough=0.4)
    # đại đao
    x = Hard()
    x.tube([cn - tr * 0.17, cn + tr * 0.1], [0.0145, 0.0145], "#3a1012", seg=14, n=30, ridge=0.18, ridges=16)
    x.tube([cn - tr * 0.205, cn - tr * 0.165], [0.021, 0.018], br, seg=16, n=6)
    x.mesh("cloth", "Can")
    x = Hard()
    sd = unit(np.cross(tr, [1.0, 0.1, 0]))       # bề rộng lưỡi
    nm = np.cross(tr, sd)
    x.tube([cn + tr * 0.1 - sd * 0.055, cn + tr * 0.105, cn + tr * 0.1 + sd * 0.055], [0.012, 0.024, 0.012], br, seg=14, n=14)
    u = np.linspace(0, 1, 40)
    L = 0.66
    lo_ = -0.024 - 0.004 * u + 0.05 * np.clip((u - 0.78) / 0.22, 0, 1) ** 1.6
    hi_ = 0.022 + 0.03 * u + 0.012 * np.sin(u * 3) - 0.03 * np.clip((u - 0.9) / 0.1, 0, 1) ** 2
    cv = -0.09 * u ** 2
    q = np.array([-0.0, 0.35, 0.8, 1.0])
    th = np.array([0.0048, 0.0048, 0.0038, 0.0002])
    base = cn + tr * 0.115
    for s in (1, -1):
        X = base + tr * (u * L)[:, None, None] + sd * ((lo_ + cv)[:, None] + (hi_ - lo_)[:, None] * q)[..., None] + nm * (s * th * (1 - 0.6 * u[:, None]))[..., None]
        C = np.where(q[None, :, None] > 0.7, col("#aeb2ba"), col("#3c3e46")) * np.ones((40, 1, 1))
        x.grid(X if s > 0 else X[:, ::-1], C if s > 0 else C[:, ::-1])
    for i in range(3):
        t0 = 0.45 + i * 0.13
        a = np.linspace(0, math.tau, 17)
        c0 = base + tr * t0 * L + sd * (np.interp(t0, u, lo_ + cv) - 0.004)
        x.tube(c0 + 0.017 * (np.cos(a)[:, None] * sd + np.sin(a)[:, None] * nm), np.full(17, 0.0032), br, seg=8, n=32)
    x.mesh("metal", "Dao", rough=0.28)
    # vải
    v = Hard()
    vai_ao(v, [(0.82, 0.125, 0.1), (0.6, 0.185, 0.15), (0.36, 0.215, 0.185)], "#3a0a0e", cl, nep=13, sau=0.014, rach=0.07)
    v.mesh("cloth", "VayVai")
    # mũ, mặt nạ
    h = Soft(0.0036, 0.014)
    ho = np.array([0, -0.01, 1.392])
    h.ball(ho + [0, 0.012, 0.0], (0.083, 0.1, 0.1), "#17130f")
    h.ball(ho + [0, -0.045, -0.02], (0.072, 0.062, 0.088), ir)
    h.tube([ho + [0.012, -0.098, 0.028], ho + [0.04, -0.094, 0.036], ho + [0.072, -0.058, 0.055]], [0.0095, 0.013, 0.006], ir, k=0.012, sym=True)
    h.tube([ho + [0, -0.103, 0.022], ho + [0, -0.117, -0.018]], [0.008, 0.0135], ir, k=0.012)
    h.ball(ho + [0.042, -0.08, -0.018], (0.022, 0.024, 0.018), ir, k=0.014, sym=True)
    h.tube([ho + [0, -0.085, -0.088], ho + [0, -0.1, -0.112]], [0.028, 0.015], ir, k=0.014)
    h.ball(ho + [0.033, -0.104, 0.008], (0.0195, 0.028, 0.0078), "#050303", k=0.005, R=rot(0, 16, 0), sym=True, op="sub", stain=0.004)
    h.tube([ho + [-0.042, -0.092, -0.052], ho + [0, -0.112, -0.06], ho + [0.042, -0.092, -0.052]], [0.004, 0.0125, 0.004], "#050303", k=0.005, op="sub", stain=0.004)
    h.mesh("metal", lambda P, N, C: mix(C, col("#4a2a1a"), smooth(0.5, 0.7, fbm(P, 22, 4)) * 0.65), name="MatNa", rough=0.42)
    m.ball(ho + [0.032, -0.08, 0.008], (0.016, 0.01, 0.0075), "#ff4a1e", glow=8)
    m.ball(ho + [-0.032, -0.08, 0.008], (0.016, 0.01, 0.0075), "#ff4a1e", glow=8)
    m.mesh("glow", "Mat")
    for i in range(7):
        x0 = (i - 3) * 0.0105
        r.tube([ho + [x0, -0.104 + 4 * x0 * x0, -0.047], ho + [x0, -0.107 + 4 * x0 * x0, -0.068]], [0.0048, 0.001], "#cdbb92", seg=8, n=4)
    r.mesh("horn", "Rang")
    M = Hard()
    M.lathe([(0.104, -0.012), (0.109, 0.0), (0.107, 0.018), (0.1, 0.045), (0.085, 0.078), (0.06, 0.103), (0.03, 0.118), (0.022, 0.13), (0.026, 0.138), (0.014, 0.15), (0.008, 0.185), (0.001, 0.2)],
            [br, br, br, ir, ir, ir, ir, br, br, br, br, br], c=ho + [0, 0.01, 0.045], seg=56, squash=(0.92, 1.08))
    for i in range(8):
        a = i * math.tau / 8
        M.tube([ho + [0.09 * math.sin(a) * z0, 0.01 - 0.106 * math.cos(a) * z0, 0.045 + z1] for z0, z1 in ((1.06, 0.02), (0.98, 0.05), (0.78, 0.085), (0.4, 0.116))], [0.007, 0.006, 0.0055, 0.004], br, seg=8, n=12)
    for x0, L, q in ((0, 0.085, 0), (0.024, 0.062, 0.35), (-0.024, 0.062, -0.35), (0.045, 0.04, 0.7), (-0.045, 0.04, -0.7)):   # hoa lửa trước trán
        M.blade(ho + [x0, -0.112 + 6 * x0 * x0, 0.058], (q, -0.12, 1), (q * 0.3, -1, 0), L, 0.03, br, "#d8b060", bend=0.1, camber=0.2, nu=9, nv=5, shape="leaf", thick=0.004)
    M.tube([ho + [0, 0.01, 0.2], ho + [0, 0.01, 0.262]], [0.008, 0.007], br, seg=12, n=6)
    M.mesh("metal", "Mu", rough=0.38)
    c1, c2 = Hard(), Hard()
    giap_vay(c1, c2, vong([(1.43, 0.098, 0.115), (1.34, 0.118, 0.13), (1.25, 0.15, 0.155)], 0, 0.95, math.tau - 0.95), 6, 15, 0.041, 0.06, ir, cl, khep=False, g=g)
    c1.mesh("metal", "CheGay", rough=0.42)
    c2.mesh("cloth", "DayGay")
    t = Soft(0.006, 0.01)                       # chùm tua đỏ trên chóp
    t.ball(ho + [0, 0.01, 0.268], (0.012, 0.012, 0.014), cl)
    tt = t.mesh("under", name="GocTua")
    fur(tt, 3600, lambda P, N: np.full(len(P), 0.15), lambda P: np.stack([(P[:, 0]) * 40, 0.5 + (P[:, 1] - 0.0) * 40, P[:, 0] * 0 + 0.4], 1), lift=0.6, radius=0.0011, clump=0.012, clumping=0.5, droop=1.7, tip=1.5, root=0.6)


@quai("yeu_vuong", "Yêu Vương", head=((0, -0.12, 2.42), 0.62), vung=YVD, hang="Trùm", canh_gioi="Trúc Cơ",
      goc="Chúa thành quỷ dưới núi lửa Ma Thần: thân người sừng rồng, giáp đen viền vàng, mặt thú trên vai và đai theo giáp cổ",
      moc=[(2.4, "mắt"), (2.05, "vai"), (1.34, "đai"), (0.73, "gối")],
      mau=[("#8a7f8e", "da"), ("#1c1a20", "giáp đen"), ("#b8892e", "vàng"), ("#7a1016", "áo choàng"), ("#ff5a1e", "ma hoả")],
      chu_y=["Cao hơn 3 lần người chơi, vai giáp rộng gấp rưỡi hông.",
             "Sừng rồng hai nhánh, mọc từ thái dương, là phần cao nhất.",
             "Áo choàng và tà giáp cần xương phụ để bay khi chuyển pha.",
             "Pha 2: vết nứt dung nham lan từ ngực ra tay, mắt thứ ba mở.",
             "Trường đao dài 2,8 m là mảnh riêng, chuôi chạm đất khi đứng."],
      hanh_vi="Pha 1 quét đao tầm rộng, pha 2 gọi cột lửa và Ma Binh, pha 3 lao liên tục, sân thu hẹp dần.",
      roi="Yêu đan Yêu Vương, sừng ma long, mảnh trường đao, hoả tinh lớn")
def yeu_vuong():
    H, sk, bk, go, re = 2.56, "#8a7f8e", "#1c1a20", "#b8892e", "#7a1016"
    g = np.random.default_rng(77)
    b = Soft(0.0125, 0.05)
    v = Hard()
    J = than_nguoi(b, H, sk, 1.2, 0.06)
    lot = lambda P, N, C: np.where(((np.abs(P[:, 0]) < 0.37 - 0.02 * (P[:, 2] > 1.7)) & (P[:, 2] < 1.97) | (P[:, 2] < 1.0))[:, None], col("#160a0e"), C)
    b.mesh("lava", lot, lambda P, N: 0.01 * (fbm(P, 9, 4) - 0.5), name="Than", scale=4.2, power=2.2, width=0.022, nguoi=3, c1="#7a0a02", c15="#ff3a04", c2="#ff9a1e")
    sh, e, w, kn, an = (J[k] for k in ("vai", "khuyu", "co_tay", "goi", "co_chan"))
    f = Soft(0.0062, 0.02)
    ban_tay(f, w, H, sk, 1.2, 1.15, v, "#120e10")
    f.p = [q for q in f.p if (q["c"][0] if q["t"] == "ball" else q["pts"][0][0]) > 0]       # tay trái buông
    cn = nam_tay(f, w * [-1, 1, 1], H, sk, (0, 0, 1), 1.2, sym=False)
    f.mesh("skin", name="Tay", scale=50)
    v.mesh("horn", "Vuot", rough=0.2)
    # giáp phiến
    d1, d2 = Hard(), Hard()
    o = dict(cord="#a8342a", t=0.0062, g=g)
    giap_vay(d1, d2, vong([(2.07, 0.24, 0.2), (1.95, 0.315, 0.245), (1.75, 0.3, 0.235), (1.55, 0.25, 0.2), (1.38, 0.255, 0.205)]), 10, 30, 0.071, 0.1, bk, **o)
    for a0, a1, n in ((0.32, 1.5, 7), (1.75, 2.95, 7), (3.33, 4.53, 7), (4.78, 5.96, 7)):
        giap_vay(d1, d2, vong([(1.335, 0.29, 0.24), (1.2, 0.375, 0.31), (1.06, 0.405, 0.335), (0.8, 0.47, 0.4)], 0, a0, a1), 8, n, 0.074, 0.1, bk, khep=False, **o)
    s1, s2 = Hard(), Hard()
    giap_vay(s1, s2, vay_vai(sh + [0.03, 0, 0.0], 0.2, 0.27), 8, 11, 0.072, 0.095, bk, khep=False, **o)
    d1.join(s1.mirror())
    d2.join(s2.mirror())
    d1.mesh("metal", "GiapPhien", rough=0.34)
    d2.mesh("cloth", "Day")
    # giáp tấm viền vàng
    p = Soft(0.0085, 0.014)
    p.tube([e * 0.82 + w * 0.18, e * 0.5 + w * 0.5, w * 0.98 + e * 0.02], [0.105, 0.1, 0.066], bk, sym=True)
    p.tube([kn * 0.88 + an * 0.12, kn * 0.5 + an * 0.5, an + [0, 0, 0.04]], [0.115, 0.118, 0.075], bk, sym=True)
    p.mesh("metal", name="GiapTam", rough=0.3)
    ung(an, 1.75, go)
    d = Hard()
    for q, rr in ((0.2, 0.108), (0.55, 0.101), (0.95, 0.07)):
        d.dai(e * (1 - q) + w * q, w - e, rr, 0.05, go, 0.0065)
    for q, rr in ((0.2, 0.12), (0.8, 0.093)):
        d.dai(kn * (1 - q) + an * q, an - kn, rr, 0.05, go, 0.0065)
    for i in range(3):                          # gai cẳng tay
        c0 = e * (0.7 - 0.2 * i) + w * (0.3 + 0.2 * i)
        d.tube([c0 + [0.055, 0.06, 0], c0 + [0.105, 0.115, 0.012], c0 + [0.15, 0.15, 0.06]], [0.027, 0.018, 0.001], go, "#f0cf70", seg=14, n=14)
    d.mirror().mesh("metal", "Dai", rough=0.3)
    # mặt thú: vai, đai, gối
    b2, m, r = Soft(0.0062, 0.014), Hard(), Hard()
    F = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)
    mat_thu(b2, m, r, (0, -0.235, 1.345), F, 0.12, go)
    for s in (1, -1):
        n = unit([s * 0.72, -0.55, 0.42])
        A = unit(np.cross([0, 0, 1.0], n))
        mat_thu(b2, m, r, sh * [s, 1, 1] + [s * 0.03, 0, 0] + n * 0.2, np.stack([A, np.cross(n, A), n], 1), 0.155, go)
        mat_thu(b2, m, r, kn * [s, 1, 1] + [0, -0.095, 0], F, 0.075, go)
    b2.mesh("metal", lambda P, N, C: mix(C, col("#3a2208"), smooth(0.42, 0.62, fbm(P, 16, 3)) * 0.75), name="MatThu", rough=0.3)
    q = Hard()
    a = np.linspace(0, math.tau, 73)
    for z, rr, t, c in ((1.345, 0.0, 0.034, "#2a1214"), (1.39, -0.006, 0.016, go), (1.3, 0.008, 0.016, go)):
        q.tube(np.stack([(0.275 + rr) * np.sin(a), -(0.225 + rr) * np.cos(a), np.full(73, z)], 1), np.full(73, t), c, seg=12, n=144)
    q.lathe([(0.001, 0.05), (0.06, 0.044), (0.085, 0.028), (0.095, 0.012), (0.105, 0.022), (0.118, 0.016), (0.124, -0.006)], [("#ff7a2e"), "#c23a12", go, bk, go, go, go], c=(0, -0.265, 1.83), R=rot(90), seg=48)
    for i in range(8):
        t = i * math.tau / 8
        q.tube([(0.115 * math.cos(t), -0.275, 1.83 + 0.115 * math.sin(t)), (0.165 * math.cos(t), -0.262, 1.83 + 0.165 * math.sin(t))], [0.016, 0.002], go, seg=8, n=6)
    q.mesh("metal", "DaiHoTam", rough=0.28)
    # tà trước, váy, áo choàng
    c = Hard()
    vai_ao(c, [(1.36, 0.27, 0.22), (1.22, 0.352, 0.288), (0.95, 0.375, 0.31), (0.36, 0.42, 0.36)], "#1a0a10", "#3a0a10", nep=15, sau=0.02, rach=0.12, nv=300)
    x, z = np.linspace(-1, 1, 25), np.linspace(0, 1, 40)
    X = np.stack([x[None] * (0.105 + 0.035 * z[:, None]), -0.262 - 0.165 * z[:, None] ** 0.6 + 0.012 * np.sin(x * 7)[None] * z[:, None] + 0.015 * np.sin(z * 7)[:, None], 1.3 - 0.9 * z[:, None] - 0.07 * (1 - np.abs(x))[None] * z[:, None]], -1)
    C = np.empty((40, 25, 3))
    C[:] = col(re)
    vien = (np.abs(x)[None] > 0.82) | (z[:, None] > 0.94)
    C[np.broadcast_to(vien, (40, 25))] = col(go)
    hoa = np.abs(np.sin(z[:, None] * 22) * 0.5 - x[None]) < 0.1
    C[hoa & ~np.broadcast_to(vien, (40, 25))] = col("#c08a2e") * 0.8
    c.slab(X[:, ::-1], 0.006, C[:, ::-1])
    nu, nv = 60, 160                            # áo choàng
    u, t = np.linspace(0, 1, nu)[:, None], np.linspace(-1, 1, nv)[None]
    W0 = 0.36 + 0.32 * u ** 0.8
    fold = np.sin(t * 15 + 0.8 * np.sin(t * 5)) + 0.35 * np.sin(t * 37)
    X = np.stack([t * W0, 0.21 + 0.40 * u ** 1.25 - 0.17 * t ** 2 * (1 - 0.4 * u) + fold * 0.034 * (0.2 + u), 2.09 - 2.0 * u + 0.05 * np.cos(t * 2) - 0.05 * np.abs(noise(np.stack([t[0] * 22, t[0] * 0, t[0] * 0], 1)))[None] * u ** 6 * 2.4], -1)
    C = mix(col("#8c1218"), col("#2a0609"), np.repeat(u[:, 0] ** 1.5, nv)).reshape(nu, nv, 3) * (0.7 + 0.3 * fold[..., None])
    C = np.where((np.abs(t) > 0.955)[..., None], col(go), C)
    C = np.where(((u > 0.955) * (np.abs(t) <= 2))[..., None], col("#ff6a1e") * 0.9, C)
    G = np.where(u > 0.955, 0.8, 0.0) * np.ones((1, nv))
    c.grid(X, np.clip(C, 0, 1), G)
    c.grid((X - [0, 0.008, 0])[:, ::-1], np.clip(C, 0, 1)[:, ::-1] * 0.55)
    c.mesh("cloth", "Vai")
    # cổ lông
    l = Soft(0.0105, 0.03)
    l.tube([(0, 0.17, 2.17), (0.17, 0.13, 2.17), (0.29, 0.03, 2.15), (0.21, -0.12, 2.07)], [0.06, 0.066, 0.062, 0.03], "#1c1416", sym=True)
    ll = l.mesh("under", name="CoLong")
    fur(ll, 42000, lambda P, N: np.full(len(P), 0.12), lambda P: np.stack([P[:, 0] * 3, 0.3 + P[:, 1] * 3, P[:, 0] * 0 - 0.5], 1), lift=0.42, radius=0.0017, clump=0.035, clumping=0.65, tip=2.4, root=0.6, droop=0.35)
    # đầu
    h = Soft(0.0052, 0.03)
    O = np.array([0, -0.035, 2.4])
    P_ = lambda x, y, z: O + np.array([x, y, z])
    h.ball(P_(0, 0.02, 0.055), (0.102, 0.125, 0.115), sk)
    h.ball(P_(0, -0.045, -0.015), (0.084, 0.082, 0.105), sk)
    h.tube([P_(0, 0.04, -0.2), P_(0, 0.02, -0.08)], [0.09, 0.08], sk)
    h.tube([P_(0.014, -0.122, 0.033), P_(0.05, -0.118, 0.041), P_(0.09, -0.075, 0.068)], [0.012, 0.0165, 0.008], sk, k=0.02, sym=True)
    h.tube([P_(0, -0.122, 0.03), P_(0, -0.145, -0.008), P_(0, -0.158, -0.036)], [0.0125, 0.0125, 0.0165], sk, k=0.016)
    h.ball(P_(0.0165, -0.138, -0.038), (0.0125, 0.0155, 0.0095), sk, k=0.01, sym=True)
    h.ball(P_(0.0105, -0.15, -0.0465), (0.0052, 0.008, 0.004), "#1a0c0e", k=0.003, sym=True, op="sub", stain=0.003)
    h.ball(P_(0.059, -0.092, -0.02), (0.029, 0.03, 0.02), sk, k=0.02, sym=True)
    h.tube([P_(0.075, 0.0, -0.05), P_(0.06, -0.06, -0.108), P_(0, -0.112, -0.132)], [0.022, 0.0215, 0.0265], sk, k=0.026, sym=True)
    h.tube([P_(-0.036, -0.122, -0.078), P_(0, -0.14, -0.07), P_(0.036, -0.122, -0.078)], [0.007, 0.0115, 0.007], "#5a3a42", k=0.01)
    h.tube([P_(-0.032, -0.12, -0.098), P_(0, -0.135, -0.096), P_(0.032, -0.12, -0.098)], [0.0065, 0.0115, 0.0065], "#5a3a42", k=0.008)
    h.tube([P_(-0.046, -0.12, -0.084), P_(0, -0.153, -0.0835), P_(0.046, -0.12, -0.084)], [0.0025, 0.0036, 0.0025], "#1a0608", k=0.003, op="sub", stain=0.003)
    h.tube([P_(0.095, 0.01, 0.0), P_(0.13, 0.03, 0.03), P_(0.175, 0.065, 0.065)], [0.024, 0.021, 0.002], sk, k=0.012, flat=((0.5, -1, 0), 0.35), sym=True)
    h.eye(P_(0.0435, -0.098, 0.0075), 0.0205, (0.2, -1, 0.0), "#ff5a1e", sk, open=0.46, tilt=15, pupil=0.95, slit=True, glow=3.0, sclera="#2a0a08", iris_size=0.95, rimw=0.007)
    h.ball(P_(0, -0.127, 0.085), (0.0085, 0.02, 0.0225), "#2a0a08", k=0.006, op="sub", stain=0.006)

    def son(P, N, C):
        q = P - O
        ax = np.abs(q[:, 0])
        van = np.exp(-((ax - 0.062 - 0.25 * (q[:, 2] + 0.03)) / 0.006) ** 2) * (q[:, 1] < -0.04) * (q[:, 2] < 0.0) * (q[:, 2] > -0.1)
        C = mix(C, col("#7a1016"), van * 0.9)
        C = mix(C, col("#4a3a48"), smooth(0.03, 0.0, np.linalg.norm(np.stack([ax, q[:, 1], q[:, 2]], 1) - [0.045, -0.115, 0.006], axis=1) - 0.018) * 0.55)
        return mix(C, C * 0.72, smooth(0.45, 0.7, fbm(P, 20, 4)) * 0.7)

    hd = h.mesh("skin", son, lambda P, N: 0.0022 * (fbm(P, 45, 4) - 0.5), name="Dau", scale=70, rough=0.48)
    m.ball(P_(0, -0.116, 0.085), (0.0065, 0.014, 0.0185), "#ffb52e", glow=5)
    m.mesh("glow", "Mat")
    for s in (1, -1):
        r.tube([P_(s * 0.024, -0.137, -0.088), P_(s * 0.0265, -0.151, -0.106), P_(s * 0.025, -0.149, -0.128)], [0.006, 0.0048, 0.0004], "#efe6cf", seg=10, n=10)
    r.mesh("horn", "RangSung")
    # tóc, râu
    S = Soft(0.0075, 0.02)
    S.ball(P_(0, 0.045, 0.082), (0.1, 0.118, 0.1), "#1a1216")
    S.ball(P_(0, 0.09, 0.0), (0.088, 0.07, 0.1), "#1a1216")
    toc = S.mesh("under", name="GocToc")
    fur(toc, 46000, lambda P, N: 0.62 * smooth(-0.045, 0.02, P[:, 1] - O[1]) + 0.12 * (P[:, 2] > O[2] + 0.12), lambda P: np.stack([P[:, 0] * 5, 0.9 + (P[:, 1]) * 2, -0.9 + 0 * P[:, 0]], 1),
        lift=0.24, radius=0.0014, clump=0.03, clumping=0.75, tip=1.7, root=0.9, droop=0.6, jitter=0.12, pts=8, color=lambda P, N, C: mix(col("#1a1216"), col("#5a1218"), (noise(P, 30) > 0.62) * 0.8))
    fur(hd, 60000, lambda P, N: 0.10 * np.exp(-((P[:, 0]) / 0.017) ** 2) * (np.abs(P[:, 2] - O[2] + 0.135) < 0.018) * (P[:, 1] - O[1] < -0.09)
        + 0.03 * band(P[:, 2] - O[2] - 0.048 - 0.35 * (np.abs(P[:, 0]) - 0.045), 0, 0.0065) * (P[:, 1] - O[1] < -0.07) * (np.abs(P[:, 0]) > 0.016) * (np.abs(P[:, 0]) < 0.09),
        lambda P: np.where((P[:, 2] < O[2])[:, None], [0, -0.35, -1.0], np.stack([np.sign(P[:, 0]), P[:, 0] * 0, P[:, 0] * 0 + 0.5], 1)), lift=0.3, radius=0.0011, clump=0.016, clumping=0.7, tip=1.3, root=0.8,
        droop=0.1, color=lambda P, N, C: np.repeat(col("#1a1216")[None], len(P), 0), seed=6)
    # sừng rồng, mão vàng
    G = Hard()
    G.tube([P_(0.072, -0.01, 0.12), P_(0.17, 0.05, 0.2), P_(0.27, 0.08, 0.36), P_(0.25, 0.0, 0.56), P_(0.17, -0.09, 0.7)], [0.046, 0.043, 0.034, 0.022, 0.0008], "#17121a", "#5a2016", seg=24, n=100, ridge=0.16, ridges=24, twist=0.8, glow2=0.06)
    G.tube([P_(0.255, 0.08, 0.32), P_(0.35, 0.1, 0.4), P_(0.4, 0.06, 0.52)], [0.029, 0.021, 0.0008], "#1c151c", "#5a2016", seg=18, n=40, ridge=0.14, ridges=10, glow2=0.06)
    G.tube([P_(0.15, 0.04, 0.19), P_(0.22, -0.05, 0.22), P_(0.24, -0.12, 0.3)], [0.022, 0.016, 0.0008], "#1c151c", "#5a2016", seg=16, n=30, ridge=0.14, ridges=8, glow2=0.06)
    G.mirror().mesh("horn", "Sung", rough=0.3)
    cr = Hard()
    aa = np.linspace(-2.0, 2.0, 41)
    cr.tube(np.stack([0.108 * np.sin(aa), O[1] + 0.02 - 0.134 * np.cos(aa), O[2] + 0.118 + 0.012 * np.cos(aa * 1.5)], 1), np.full(41, 0.0095), go, seg=10, n=100)
    for i, (a1, L) in enumerate(((0, 0.16), (0.32, 0.11), (-0.32, 0.11), (0.62, 0.075), (-0.62, 0.075))):
        p0 = np.array([0.108 * math.sin(a1), O[1] + 0.02 - 0.136 * math.cos(a1), O[2] + 0.12])
        n0 = np.array([math.sin(a1), -math.cos(a1), 0])
        cr.blade(p0, (n0[0] * 0.25, n0[1] * 0.12, 1), n0, L, 0.055, go, "#f0cf70", bend=-0.1, camber=0.2, nu=11, nv=7, shape="leaf", thick=0.005)
        cr.ball(p0 + n0 * 0.01 + [0, 0, 0.032], 0.0095, "#c2201a", glow=0.6, seg=14, rings=9)
    cr.mesh("metal", "Mao", rough=0.22)
    # trường đao
    D = Hard()
    x0, y0 = cn[0], cn[1]
    D.tube([(x0, y0, 0.03), (x0, y0, 1.98)], [0.0225, 0.0225], "#2a1012", seg=16, n=60)
    D.mesh("cloth", "Can")
    D = Hard()
    for z, rr in ((0.02, 0.034), (0.1, 0.029), (0.95, 0.028), (1.42, 0.028), (1.9, 0.034), (1.98, 0.044)):
        D.lathe([(0.001, -0.022), (rr * 0.85, -0.02), (rr, -0.01), (rr, 0.01), (rr * 0.85, 0.02), (0.001, 0.022)], go, c=(x0, y0, z), seg=22)
    D.tube([(x0, y0, 0.03), (x0, y0, -0.0)], [0.02, 0.002], go, seg=12, n=6)
    u = np.linspace(0, 1, 60)
    L = 0.78
    ba = 0.045 + 0.03 * np.sin(u * 3.0) - 0.172 * np.clip((u - 0.62) / 0.38, 0, 1) ** 1.9       # sống
    fr = -0.05 - 0.12 * np.sin(u ** 0.8 * 2.7) - 0.02 * u                                            # lưỡi, quay ra trước
    fr = np.minimum(fr, ba - 0.002)
    q = np.array([0.0, 0.3, 0.72, 1.0])
    th = np.array([0.0125, 0.0125, 0.009, 0.0004])
    for s in (1, -1):
        X = np.stack([x0 + s * th[None] * (1 - 0.65 * u[:, None]), y0 + ba[:, None] + (fr - ba)[:, None] * q, np.repeat((2.0 + L * u)[:, None], 4, 1)], -1)
        C = np.where(q[None, :, None] > 0.6, col("#c2c4cc"), col("#26222a")) * np.ones((60, 1, 1))
        D.grid(X if s < 0 else X[:, ::-1], C if s < 0 else C[:, ::-1])
    D.mesh("metal", "LuoiDao", rough=0.2)
    y = Hard()                                  # ma văn, ma hoả trên lưỡi
    for s in (1, -1):
        y.tube([(x0 + s * 0.0125, y0 - 0.015 + 0.022 * math.sin(k * 1.7), 2.05 + k * 0.045) for k in range(12)], [0.004] * 11 + [0.0006], "#ff6a1e", seg=6, n=60, glow=3.5)
    y.mesh("glow", "MaVan")
    b3, m3, r3 = Soft(0.0045, 0.01), Hard(), Hard()
    mat_thu(b3, m3, r3, (x0, y0 - 0.045, 1.985), F, 0.062, go)
    b3.mesh("metal", name="MatThuDao", rough=0.3)
    m3.mesh("glow", "MatDao")
    r3.mesh("horn", "RangDao")


LIST.sort(key=lambda q: (TTC, VYL, BDS, LTK, HTS, HTN, YVD).index(q.info["vung"]))     # thứ tự vùng, rồi thứ tự viết
