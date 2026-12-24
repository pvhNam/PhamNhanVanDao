"""Vật phẩm của thế giới mở: hình dáng (build) và ghi chú cho bản vẽ, cùng kiểu dựng với quái (quai_kit.py).

Mỗi món dựng trong khung khoảng 1 đơn vị cho dễ làm chi tiết; cỡ thật (cm) khai báo ở `cm` (cạnh dài nhất).
Hình chính nằm trong mặt phẳng XZ (nhìn từ trước, hướng -Y). Render: quai_vat.py --bo=vat_pham. Ghép: vat_pham_ban_ve.py.
"""
import math

import numpy as np

import quai_kit as K
from quai_kit import Hard, Soft, col, fbm, fur, mix, noise, rot, smooth, soi, spline, unit
from quai_loai import (BDS, HTN, HTS, LTK, TTC, VYL, YVD, Quai, cum_tinh_the, giap_vay, linh_chi, lua, mang, mat_thu)

LIST = []
CHUNG = "Đan dược và yêu đan"
NHOM = (CHUNG, TTC, VYL, BDS, LTK, HTS, HTN, YVD)


def vat(id, name, vung, cm, nguon, mo, mau, chu_y=(), loai="Nguyên liệu", co=False, nhin=(-30, 24)):
    """id: mã đề xuất cho ItemDefinition. co: đã có trong game. mo: lời mô tả trong túi. nhin: góc xoay, góc chúc của biểu tượng."""
    def deco(f):
        q = Quai(id, name, vung=vung, cm=cm, nguon=nguon, mo=mo, mau=mau, chu_y=list(chu_y), loai=loai, co=co, nhin=nhin)
        q.build = f
        LIST.append(q)
        return f
    return deco


# ---------------------------------------------------------------- hàm dựng dùng chung
def huong(nu, nv):
    """Hướng trên mặt cầu (nu, nv, 3) cùng góc th (từ cực trên) và ph."""
    th, ph = np.linspace(0.012, math.pi - 0.012, nu), np.linspace(0, math.tau, nv, endpoint=False)
    D = np.stack([np.sin(th)[:, None] * np.cos(ph), np.sin(th)[:, None] * np.sin(ph), np.repeat(np.cos(th)[:, None], nv, 1)], -1)
    return D, th[:, None], ph[None]


def cau(h, c, r, C, X=None, glow=0.0, R=None, nu=120, nv=200):
    """Khối cầu mịn. X(D, th, ph): hệ số bán kính; C(D, th, ph): màu."""
    D, th, ph = huong(nu, nv)
    k = 1.0 if X is None else X(D, th, ph)[..., None]
    c1 = C(D, th, ph) if callable(C) else col(C)
    g = glow(D, th, ph) if callable(glow) else glow
    P = D * k * np.asarray(r, float)
    if R is not None:
        P = P @ np.asarray(R).T
    c1 = np.broadcast_to(c1, P.shape)
    h.grid((P + np.asarray(c, float))[:, ::-1], c1[:, ::-1], np.broadcast_to(g, P.shape[:2])[:, ::-1] if not np.isscalar(g) else g, wrap=True, cap=True)


def van_xoay(D, th, ph, n=2, xoan=3.0, seed=0, w=0.16):
    """Đan văn: rãnh xoáy từ cực trên xuống cực dưới, lượn nhẹ."""
    f = np.abs(np.sin(n * ph / 2 * 1.0 + xoan * th + 1.3 * (fbm(D, 2.5, 2, seed) - 0.5)))
    return smooth(w, w * 0.3, f) * smooth(0.12, 0.45, th) * smooth(math.pi - 0.12, math.pi - 0.45, th)


def vien_dan(c, r, c1, c2, vanc, seed=0, n=2, xoan=3.0, glow=0.5, power=0.12, R=None):
    """Viên đan có đan văn khắc chìm phát sáng nhẹ."""
    h = Hard()
    m = lambda D, th, ph: van_xoay(D, th, ph, n, xoan, seed)
    cau(h, c, r, lambda D, th, ph: col(c1) + (col(vanc) - col(c1)) * m(D, th, ph)[..., None],
        lambda D, th, ph: 1 - 0.035 * m(D, th, ph) + 0.02 * (fbm(D, 4, 3, seed) - 0.5), lambda D, th, ph: m(D, th, ph) * glow, R=R)
    return h.mesh("ngoc", "Dan", c2=c2, scale=1.4 / r, power=power, sss=0.25, rough=0.2)


def tien(h, prof, C, c=(0, 0, 0), n=90, seg=96, R=None, song=None):
    """Tiện tròn mịn: prof [(r, z)...] nối bằng đường cong; C: màu hoặc hàm (r, z, ph); song(z, ph): hệ số bán kính."""
    p = spline(np.asarray(prof, float), n)
    ph = np.linspace(0, math.tau, seg, endpoint=False)[None]
    r, z = np.maximum(p[:, :1], 0.0005), p[:, 1:]
    k = 1.0 if song is None else song(z, ph)
    X = np.stack([r * k * np.cos(ph), r * k * np.sin(ph), z + 0 * ph], -1)
    cc = C(r + 0 * ph, z + 0 * ph, ph + 0 * z) if callable(C) else np.broadcast_to(col(C), X.shape)
    if R is not None:
        X = X @ np.asarray(R).T
    h.grid(X + np.asarray(c, float), cc, wrap=True, cap=True)


def thung(h, pts, r, c, vong=26, soi_=3, n=160, kin=False):
    """Dây thừng: ba sợi xoắn quanh đường đi qua các điểm."""
    pts = [np.asarray(p, float) for p in pts]
    P = spline(pts + [pts[0]] if kin else pts, n)
    T = unit(np.gradient(P, axis=0))
    a = unit(np.cross(T, [0.13, 0.31, 0.94]))
    b = np.cross(T, a)
    t = np.linspace(0, math.tau * vong, len(P))
    for k in range(soi_):
        f = t + k * math.tau / soi_
        h.tube(P + (np.cos(f)[:, None] * a + np.sin(f)[:, None] * b) * r * 0.55, np.full(len(P), r * 0.62), c, seg=7, n=len(P) - 1)


def quan(h, c, r, day, mau, n=3, R=None, k=1.0, lech=0.0):
    """Dây quấn n vòng quanh trục z tại c. r: bán kính (hoặc hai bán trục)."""
    rx, ry = (r, r) if np.isscalar(r) else r
    a = np.linspace(0, math.tau * n, 40 * n + 1)
    X = np.stack([rx * np.cos(a), ry * np.sin(a), (a / math.tau - n / 2) * day * 1.9 * k], 1)
    X[:, :2] *= (1 + lech * np.sin(a * 0.7 + 1))[:, None]
    if R is not None:
        X = X @ np.asarray(R).T
    thung(h, X + np.asarray(c, float), day, mau, vong=9 * n, n=60 * n)


def no(h, c, s, day, mau, R=None, dai=1.0):
    """Nơ buộc: hai vòng, hai đuôi, một nút."""
    R = np.eye(3) if R is None else np.asarray(R)
    W = lambda *p: np.asarray(c, float) + R @ (np.asarray(p, float) * s)
    for q in (1, -1):
        h.tube([W(0, 0, 0), W(q * 0.5, -0.15, 0.32), W(q * 0.95, -0.1, 0.1), W(q * 0.6, -0.12, -0.18), W(0, 0, 0)], [day] * 5, mau, seg=10, n=40)
        h.tube([W(0, 0, 0), W(q * 0.25, -0.2, -0.45 * dai), W(q * 0.42, -0.1, -1.0 * dai)], [day, day, day * 0.8], mau, seg=10, n=20)
    h.ball(W(0, -0.05, 0), day * 1.9, mau, seg=16, rings=10)


def nut_vai(h, c, r, cao, mau, seed=0):
    """Nắp bình bọc vải có nếp."""
    pr = [(r * 0.98, 0), (r * 1.02, cao * 0.25), (r * 1.25, cao * 0.42), (r * 1.2, cao * 0.7), (r * 0.8, cao * 0.95), (0.001, cao)]
    tien(h, pr, lambda R_, z, ph: col(mau) * (0.75 + 0.35 * np.cos(ph * 13 + 3 * z / cao))[..., None], c, n=40, seg=130,
         song=lambda z, ph: 1 + 0.045 * np.cos(ph * 13 + 3 * z / cao) * smooth(0.1, 0.5, z / cao))


def giot(h, c, r, C, dai=1.7, glow=0.0, R=None):
    """Giọt nước: tròn dưới, nhọn trên."""
    cau(h, c, r, C, lambda D, th, ph: 1 + (dai - 1) * np.clip(np.cos(th), 0, 1) ** 5 + 0 * ph, glow, R=R, nu=60, nv=60)


def la_vien(h, v, root, d, nrm, L, W, c1, c2, bend=0.3, camber=0.16, sang="#7ff0d0", glow=0.9, nu=26, nv=9, rang=0.0, gan=None):
    """Lá thon có gân giữa lõm, mép phát sáng (h: lá, v: viền sáng)."""
    d = unit(d)
    nrm = unit(np.asarray(nrm, float) - d * (np.asarray(nrm, float) @ d))
    s = np.cross(d, nrm)
    u, t = np.linspace(0, 1, nu), np.linspace(-1, 1, nv)
    w = np.sin(math.pi * np.clip(u * 0.97 + 0.03, 0, 1) ** 0.8) ** 0.85 * W / 2
    if rang:
        w = w * (1 + rang * np.sin(u * 60))
    P = np.asarray(root, float) + d * (u * L * (1 - 0.18 * bend * u))[:, None] - nrm * (bend * L * u ** 2)[:, None]
    X = P[:, None] + s * (w[:, None] * t)[..., None] + nrm * ((np.abs(t) - 0.4) * camber * w[:, None] * 2.0)[..., None]
    C = mix(col(c1), col(c2), u)[:, None] * (0.72 + 0.4 * np.abs(t))[None, :, None]
    if gan is not None:
        C = C + (col(gan) - C) * (np.abs(t) < 0.13)[None, :, None] * 0.7
    C = C * (0.9 + 0.2 * np.cos(u[:, None] * 70 - np.abs(t) * 9))[..., None]
    h.grid(X, C)
    if v is not None:
        for e in (0, -1):
            v.tube(X[1:, e], np.full(nu - 1, W * 0.012), sang, seg=6, n=nu * 2, glow=glow)
    return P


def bui_long(n, L, r0, rt, zt, flare, C, seed=0, pts=11, day=0.0016, cong=(0, 0, 0), loan=0.35, chum=40, mu=1.0, sang=0.0, tum=0.0):
    """Túm lông buộc: gốc bán kính r0 tại z = 0, thắt rt tại zt, xoè thành flare ở ngọn. C(u, k): màu theo dọc sợi."""
    g = np.random.default_rng(seed)
    a, q = g.random(n) * math.tau, np.sqrt(g.random(n))
    e = np.stack([np.cos(a), np.sin(a), 0 * a], 1) * q[:, None]
    l = L * g.uniform(0.62, 1.05, n) * (1 - 0.22 * q ** 2)
    u = np.linspace(0, 1, pts)
    z = u[None] * l[:, None]
    f = np.where(z < zt, r0 + (rt - r0) * smooth(0, zt, z), rt + (flare - rt) * np.clip((z - zt) / (L - zt), 0, 1) ** mu)
    X = e[:, None] * f[..., None] + np.stack([0 * z, 0 * z, z], -1)
    m = g.integers(0, chum, n)                  # ngọn lông chụm thành lọn
    if tum:                                     # lọn theo chỗ mọc, ngọn kéo về giữa lọn
        tam = np.sqrt(g.random(chum))[:, None] * unit(np.concatenate([g.normal(size=(chum, 2)), np.zeros((chum, 1))], 1))
        m = np.linalg.norm(e[:, None] - tam[None], axis=-1).argmin(1)
        z *= g.uniform(0.62, 1.05, chum)[m][:, None] / 0.9
        X = X + ((tam[m] - e)[:, None] * f[..., None]) * (tum * np.clip(u, 0.2, 1) ** 1.3)[None, :, None]
    lon = g.normal(size=(chum, 3)) * [1, 1, 0.45] * flare * 0.42
    X = X + (lon[m] + g.normal(size=(n, 3)) * flare * loan * 0.35)[:, None] * (np.clip(u, 0.4, 1) - 0.4)[None, :, None] ** 1.5 * 1.9
    X = X + np.asarray(cong, float) * ((z / L) ** 2)[..., None]      # cong theo độ cao, để cả lọn cùng một đường cong
    k = g.uniform(0.82, 1.14, n) * g.uniform(0.9, 1.1, chum)[m]
    cc = C(np.broadcast_to(u, (n, pts)), k)
    return soi(X, day * (1 - 0.8 * u ** 2), cc, glow=sang * u, name="TumLong")


def xg(b, p, q, r, c, e1=1.7, e2=1.7, ben=None):
    """Xương dài: thân thắt giữa, mỗi đầu hai lồi cầu."""
    p, q = np.asarray(p, float), np.asarray(q, float)
    t = unit(q - p)
    s = unit(np.cross(t, [0.05, 1, 0]) if ben is None else ben)
    b.tube([p, p * 0.85 + q * 0.15, (p + q) / 2, p * 0.15 + q * 0.85, q], [r * 1.35, r * 1.08, r * 0.86, r * 1.05, r * 1.35], c)
    for o, e, w in ((p, e1, -1), (q, e2, 1)):
        if e:
            for i in (1, -1):
                b.ball(o + s * i * r * e * 0.62 + t * w * r * 0.3, r * e * (0.92 if i > 0 else 0.8), c)


def phang(p):
    """Tô phẳng từng mặt (cạnh sắc)."""
    me = p["ob"].data
    me.polygons.foreach_set("use_smooth", np.zeros(len(me.polygons), bool))
    return p


def hop(h, c, half, color, R=None, vat_=0.0):
    """Khối hộp cạnh sắc."""
    R = np.eye(3) if R is None else np.asarray(R)
    for i in range(3):
        for s in (1, -1):
            a, b = (i + 1) % 3, (i + 2) % 3
            q = []
            for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                w = np.zeros(3)
                w[i], w[a], w[b] = s, u, v
                q.append(np.asarray(c, float) + R @ (w * np.asarray(half, float)))
            h.raw(q, [(0, 1, 2, 3) if s > 0 else (3, 2, 1, 0)], col(color))


def khoi(h, lop, color, n=9, R=None, c=(0, 0, 0), tam=None):
    """Khối đúc bo cạnh: lop = [(nửa x, nửa y, z, bo góc)...] từ dưới lên."""
    X = []
    for hx, hy, z, r in lop:
        r = min(r, hx, hy)
        L = []
        for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            a = np.linspace(k * math.pi / 2, (k + 1) * math.pi / 2, n)
            L.append(np.stack([sx * (hx - r) + r * np.cos(a), sy * (hy - r) + r * np.sin(a), np.full(n, z)], 1))
        X.append(np.vstack(L))
    X = np.stack(X)
    if tam is not None:
        X = tam(X)
    if R is not None:
        X = X @ np.asarray(R).T
    h.grid(X + np.asarray(c, float), color(X) if callable(color) else col(color), wrap=True, cap=True)


# ================================================================ Đan dược và yêu đan
def binh(prof, C, mau_nut, c, cao, r_co, day="#7a1c18"):
    """Bình sứ đựng đan: thân tráng men, nắp bọc vải, dây buộc cổ có nơ."""
    h = Hard()
    tien(h, prof, C, c, n=300, seg=420)
    h.mesh("su", "Binh")
    v = Hard()
    nut_vai(v, np.asarray(c) + [0, 0, cao], r_co, r_co * 1.7, mau_nut)
    v.mesh("cloth", "Nap")
    d = Hard()
    quan(d, np.asarray(c) + [0, 0, cao + r_co * 0.5], r_co * 1.12, 0.0085, day, n=2)
    no(d, np.asarray(c) + [0, -r_co * 1.2, cao + r_co * 0.5], r_co * 1.25, 0.0085, day)
    d.mesh("cloth", "Day")


def may_ve(r, z, ph, nen, but, z0, z1, n=5, seed=2):
    """Hoa văn mây vẽ tay trên men, giữa hai đường chỉ."""
    X = np.stack([np.cos(ph) * 1.0, np.sin(ph) * 1.0, z * 3], -1)
    f = np.abs(np.sin(6 * fbm(X, 1.7, 2, seed) * math.pi + 2 * np.sin(n * ph)))
    m = smooth(0.42, 0.2, f) * smooth(z0 + 0.02, z0 + 0.05, z) * smooth(z1 - 0.02, z1 - 0.05, z)
    for q in (z0, z0 - 0.014, z1, z1 + 0.014):
        m = np.maximum(m, smooth(0.0052, 0.003, np.abs(z - q)))
    return col(nen) + (col(but) - col(nen)) * (m * (0.65 + 0.35 * fbm(X, 9, 2)))[..., None]


@vat("khinh_than_dan", "Khinh Thân Đan", CHUNG, 9, "Dược Các tông môn, thưởng nhiệm vụ", loai="Đan dược", co=True,
     mo="Tăng 25% tốc độ đi, chạy và bay trong 60 giây. Hiệu lực kết thúc khi rời cảnh.",
     mau=[("#cfe6d6", "men bình"), ("#3f8a6a", "nét vẽ"), ("#7fd0a4", "đan"), ("#8c1f1a", "nắp, dây")],
     chu_y=["Bình cao cổ thon, dáng nhẹ, để nhận ra ngay khi thu nhỏ.", "Viên đan 1,6 cm, đan văn một luồng xoáy như gió."])
def khinh_than_dan():
    binh([(0.001, 0.0), (0.09, 0.0), (0.105, 0.012), (0.12, 0.08), (0.165, 0.24), (0.17, 0.36), (0.13, 0.47), (0.066, 0.56), (0.052, 0.64), (0.054, 0.69), (0.075, 0.715), (0.07, 0.722)],
         lambda r, z, ph: may_ve(r, z, ph, "#cfe6d6", "#3f8a6a", 0.16, 0.44), "#8c1f1a", (-0.13, 0.06, 0), 0.715, 0.066)
    vien_dan((0.17, -0.12, 0.112), 0.112, "#2f9a68", "#9fe0bd", "#e8fff0", 1, n=2, xoan=1.6, R=rot(25, 0, 0))
    vien_dan((-0.03, -0.25, 0.112), 0.112, "#2f9a68", "#9fe0bd", "#e8fff0", 4, n=2, xoan=1.6, R=rot(50, 30, 0))


@vat("hoi_khi_dan", "Hồi Khí Đan", CHUNG, 7, "Dược Các tông môn, thưởng nhiệm vụ", loai="Đan dược", co=True,
     mo="Viên đan màu lam nhạt, tan trên đầu lưỡi thành một luồng mát lạnh chảy xuống đan điền. Hồi 40 linh lực.",
     mau=[("#eef2f2", "sứ trắng"), ("#23509a", "nét chàm"), ("#8cc4ee", "đan"), ("#27406e", "nắp, dây")],
     chu_y=["Hũ tròn bụng, sứ trắng vẽ chàm.", "Đan màu lam nhạt, đúng lời mô tả đang có trong game."])
def hoi_khi_dan():
    binh([(0.001, 0.0), (0.12, 0.0), (0.135, 0.012), (0.15, 0.05), (0.235, 0.16), (0.25, 0.26), (0.215, 0.36), (0.13, 0.425), (0.098, 0.45), (0.1, 0.475), (0.118, 0.49), (0.112, 0.497)],
         lambda r, z, ph: may_ve(r, z, ph, "#eef2f2", "#23509a", 0.1, 0.38, n=4, seed=5), "#27406e", (-0.1, 0.08, 0), 0.49, 0.108, day="#c9a24a")
    vien_dan((0.24, -0.14, 0.115), 0.115, "#6fb2e6", "#e2f3ff", "#ffffff", 2, n=4, xoan=1.2, R=rot(30, 0, 0))
    vien_dan((0.02, -0.29, 0.115), 0.115, "#6fb2e6", "#e2f3ff", "#ffffff", 7, n=4, xoan=1.2, R=rot(60, 20, 0))


@vat("hoi_huyet_dan", "Hồi Huyết Đan", CHUNG, 10, "Đề xuất: Bách Dược Sơn, Tiên Phong Doanh bán", loai="Đan dược",
     mo="Đan sắc đỏ thẫm luyện từ linh chi và huyết châu, vào bụng ấm như lửa than. Hồi khí huyết.",
     mau=[("#8a4a1c", "vỏ hồ lô"), ("#c98a3a", "vân sáng"), ("#c22a22", "đan"), ("#b0201c", "tua dây")],
     chu_y=["Đựng trong hồ lô để khác hẳn hai loại đan kia.", "Code đã có công dụng Heal nhưng chưa có món nào dùng."])
def hoi_huyet_dan():
    h = Hard()
    c = np.array([-0.12, 0.08, 0])

    def vo(r, z, ph):
        X = np.stack([np.cos(ph) * r, np.sin(ph) * r, z * 0.35], -1)
        m = fbm(X, 13, 4, 3)
        return (col("#7a3c14") + (col("#d29a48") - col("#7a3c14")) * smooth(0.35, 0.75, m)[..., None]) * (0.8 + 0.4 * noise(X, 50))[..., None]

    tien(h, [(0.001, 0.0), (0.1, 0.004), (0.2, 0.08), (0.225, 0.19), (0.17, 0.31), (0.078, 0.385), (0.082, 0.42), (0.135, 0.49), (0.14, 0.56), (0.09, 0.64), (0.042, 0.69), (0.036, 0.73)], vo, c, n=140, seg=110)
    h.mesh("horn", "HoLo", rough=0.24)
    n = Hard()
    n.tube([c + [0, 0, 0.72], c + [0, 0, 0.76], c + [0.012, 0, 0.82], c + [0.035, 0, 0.86]], [0.036, 0.034, 0.018, 0.006], "#4a2c14", seg=20, n=20)
    n.mesh("bark", "Nut")
    d = Hard()
    quan(d, c + [0, 0, 0.395], 0.086, 0.011, "#b0201c", n=3)
    no(d, c + [0.05, -0.095, 0.395], 0.1, 0.009, "#b0201c", R=rot(0, 0, 25), dai=1.5)
    d.mesh("cloth", "Day")
    g = np.random.default_rng(3)
    for q in (-0.042, 0.042):                   # tua
        o = c + rot(0, 0, 25) @ np.array([q, -0.01, -0.15]) + [0.05, -0.095, 0.395]
        a = g.random((160, 1)) * math.tau
        u = np.linspace(0, 1, 6)
        X = o + np.stack([np.cos(a) * 0.022 * u ** 0.5, np.sin(a) * 0.022 * u ** 0.5 - 0.02 * u, -0.13 * u + 0 * a], -1)
        soi(X, 0.0018, "#b0201c", name="Tua")
    vien_dan((0.2, -0.12, 0.115), 0.115, "#a8140e", "#e8543a", "#ffc27a", 3, n=3, xoan=2.2, R=rot(30, 0, 0))
    vien_dan((0.0, -0.28, 0.115), 0.115, "#a8140e", "#e8543a", "#ffc27a", 6, n=3, xoan=2.2, R=rot(65, 0, 20))


def yeu_khi(h, r0, r1, c1, c2, vong, pha, dai=0.026, nghieng=0, glow=(1.4, 0.3)):
    """Luồng yêu khí quấn quanh viên đan: dải dẹt thuôn hai đầu."""
    u = np.linspace(0, 1, 70)
    a = pha + u * math.tau * vong
    r = r0 + (r1 - r0) * u
    X = np.stack([r * np.cos(a), r * np.sin(a), 0.09 * np.sin(a * 0.5 + pha) + 0.16 * (u - 0.4)], 1) @ rot(nghieng, nghieng * 0.6, 0).T
    w = dai * np.sin(math.pi * np.clip(u, 0.01, 0.99)) ** 0.8 + 0.0006
    T = unit(np.gradient(X, axis=0))
    N = unit(X)
    S = np.cross(T, N)
    th = np.linspace(0, math.tau, 12, endpoint=False)
    G = X[:, None] + (np.cos(th)[None, :, None] * S[:, None] + 0.3 * np.sin(th)[None, :, None] * N[:, None]) * w[:, None, None]
    h.grid(G, mix(col(c1), col(c2), u), glow[0] + (glow[1] - glow[0]) * u, wrap=True, cap=True)


@vat("yeu_dan_ha", "Yêu Đan Hạ Phẩm", CHUNG, 2, "Thanh Lang, Độc Chu", nhin=(-25, 18),
     mo="Yêu khí của thú vật mới khai linh trí kết lại, còn đục và sần. Dùng luyện đan bậc thấp.",
     mau=[("#5a6a4c", "vỏ đục"), ("#a4b070", "vân"), ("#2e3428", "vết rỗ")],
     chu_y=["Không tròn đều, mặt rỗ, gần như không phát sáng.", "Bốn bậc yêu đan phân biệt bằng dáng, không chỉ bằng màu."])
def yeu_dan_ha():
    h = Hard()
    ro = lambda D: smooth(0.40, 0.28, fbm(D, 6.5, 3, 2))
    cau(h, (0, 0, 0), 0.34, lambda D, th, ph: (col("#45543a") + (col("#93a05e") - col("#45543a")) * smooth(0.48, 0.62, fbm(D + 0.25 * noise(D, 3)[..., None], 3.4, 4, 8))[..., None]) * (1 - 0.75 * ro(D))[..., None],
        lambda D, th, ph: 1 + 0.16 * (fbm(D, 1.6, 3, 4) - 0.5) - 0.07 * ro(D), nu=180, nv=300)
    h.mesh("ngoc", "Dan", c2="#8a9a62", scale=5, power=0.03, rough=0.4, coat=0.3, sss=0.1)


@vat("yeu_dan_trung", "Yêu Đan Trung Phẩm", CHUNG, 3, "Thụ Yêu, Hồ Quy, Tuyết Viên, Phong Ưng", nhin=(-25, 18),
     mo="Yêu đan đã tròn, bên trong có một luồng yêu khí chảy không ngừng. Nguyên liệu của đan phá cảnh.",
     mau=[("#24508e", "lam sâu"), ("#5fd0e0", "vân sáng"), ("#9fe8f0", "yêu khí")],
     chu_y=["Tròn đều, trong, có một dải yêu khí quấn quanh.", "Dải yêu khí là mảnh riêng, có thể cho xoay."])
def yeu_dan_trung():
    h = Hard()
    m = lambda D, th, ph: van_xoay(D, th, ph, 2, 2.4, 3, 0.2)
    cau(h, (0, 0, 0), 0.31, lambda D, th, ph: col("#0e2a5e") + (col("#58d2ea") - col("#0e2a5e")) * m(D, th, ph)[..., None],
        lambda D, th, ph: 1 - 0.02 * m(D, th, ph), lambda D, th, ph: 0.5 * m(D, th, ph), R=rot(20, 25, 0))
    h.mesh("ngoc", "Dan", c2="#1f6aa8", scale=5, power=0.16)
    k = Hard()
    for i, (r0, r1, v, p, w, t) in enumerate(((0.36, 0.45, 0.95, -2.6, 0.03, 14), (0.37, 0.42, 0.6, -1.9, 0.016, 20), (0.4, 0.5, 0.5, 1.2, 0.014, 9), (0.385, 0.43, 0.42, 3.0, 0.02, 17))):
        yeu_khi(k, r0, r1, "#5ae0f0", "#0c4a94", v, p, w, t, glow=(1.3, 0.35))
    k.mesh("flame", "YeuKhi", alpha=0.85)


@vat("yeu_dan_thuong", "Yêu Đan Thượng Phẩm", CHUNG, 4.5, "Huyết Thú", nhin=(-25, 18),
     mo="Đan của yêu thú sắp hoá hình, nóng như có tim đập bên trong. Tu sĩ Trúc Cơ cũng phải động lòng.",
     mau=[("#8e1420", "đỏ thẫm"), ("#ffb040", "đan văn vàng"), ("#ff7038", "yêu khí")],
     chu_y=["Ba vòng đan văn vàng khép kín chạy quanh.", "Ba luồng yêu khí bốc lên như vương miện."])
def yeu_dan_thuong():
    h = Hard()

    def m(D, th, ph):
        r = 0
        for i, n in enumerate(((0.25, 0.1, 0.96), (0.85, -0.25, 0.45), (-0.8, -0.2, 0.55))):
            n = unit(n)
            r = np.maximum(r, smooth(0.075, 0.03, np.abs(D @ n - 0.12 * i + 0.05 + 0.03 * np.sin(6 * np.arctan2(D @ np.cross(n, [0, 1, 0]), D[..., 1])))))
        return r

    cau(h, (0, 0, 0), 0.31, lambda D, th, ph: col("#8a0e1a") + (col("#ffb848") - col("#8a0e1a")) * m(D, th, ph)[..., None],
        lambda D, th, ph: 1 + 0.025 * m(D, th, ph), lambda D, th, ph: 0.75 * m(D, th, ph), nu=180, nv=280)
    h.mesh("ngoc", "Dan", c2="#c02418", scale=5, power=0.22)
    k = Hard()
    for i in range(3):
        a = i * math.tau / 3 + 0.5
        P = [np.array([math.cos(a + s * 1.9) * r, math.sin(a + s * 1.9) * r, z]) for s, r, z in ((0, 0.36, -0.2), (0.4, 0.4, 0.0), (0.75, 0.36, 0.2), (1.0, 0.24, 0.4), (1.1, 0.15, 0.6))]
        k.tube(P, [0.002, 0.026, 0.03, 0.018, 0.0008], "#ff7a18", "#9a0c06", seg=14, n=60, glow=1.7, glow2=0.7, flat=((math.cos(a + 1), math.sin(a + 1), 0), 0.45))
    lua(k, (0, 0, 0.2), 0.42, 0.2, 26, np.random.default_rng(9), c=("#ff9a20", "#e8380c", "#8a0a06"), glow=(1.5, 0.7), w=0.2)
    k.mesh("flame", "YeuKhi", alpha=0.85)


@vat("yeu_dan_vuong", "Yêu Đan Yêu Vương", CHUNG, 9, "Yêu Vương (trùm)", nhin=(-20, 16),
     mo="Nội đan của Yêu Vương, đồng tử bên trong vẫn mở. Nhìn lâu sẽ nghe thấy tiếng núi lửa.",
     mau=[("#120c10", "vỏ đen"), ("#ff5a14", "kẽ nứt"), ("#ffc040", "đồng tử"), ("#b8892e", "vuốt vàng")],
     chu_y=["Đồng tử dọc hiện ở cả mặt trước và mặt sau.", "Bốn vuốt ma long giữ viên đan, đứng được một mình."], loai="Nguyên liệu, vật nhiệm vụ")
def yeu_dan_vuong():
    h = Hard()
    c = (0, 0, 0.42)

    def mat(D, th, ph):
        x, z = D[..., 0], D[..., 2]
        e = np.hypot(x / 0.52, z / 0.72)
        s = np.hypot(x / (0.10 * np.clip(1 - (z / 0.62) ** 2, 0.02, 1) + 0.004), z / 0.62)
        return e, s

    def C(D, th, ph):
        e, s = mat(D, th, ph)
        t = np.arctan2(D[..., 0], D[..., 2])
        ir = mix(col("#ffcf50"), col("#c42806"), np.clip(e, 0, 1).ravel()).reshape(e.shape + (3,)) * (0.65 + 0.6 * noise(np.stack([np.cos(t) * 9, np.sin(t) * 9, e], -1), 1.6))[..., None]
        k = col("#140c10") * (0.6 + 0.9 * fbm(D, 8, 3))[..., None]
        w = smooth(1.0, 0.93, e)[..., None]
        k = k * (1 - w) + ir * w
        return k * (1 - 0.985 * smooth(1.0, 0.85, s))[..., None]

    nut = lambda D: smooth(0.045, 0.012, np.abs(fbm(D, 3.2, 3, 9) - 0.5)) * smooth(0.42, 0.6, fbm(D, 2.1, 2, 4))
    cau(h, c, 0.31, lambda D, th, ph: C(D, th, ph) * (1 - nut(D) * (mat(D, th, ph)[0] > 1))[..., None] + col("#ff5210") * (nut(D) * (mat(D, th, ph)[0] > 1))[..., None],
        lambda D, th, ph: 1 + 0.03 * smooth(0.98, 1.12, mat(D, th, ph)[0]), lambda D, th, ph: 0.75 * smooth(1.0, 0.9, mat(D, th, ph)[0]) * (1 - smooth(1.0, 0.85, mat(D, th, ph)[1])) + 1.6 * nut(D) * (mat(D, th, ph)[0] > 1), nu=220, nv=340)
    h.mesh("chitin", "Dan", rough=0.12, coat=1.0)
    v = Hard()
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        P = lambda r, z: np.array([math.cos(a) * r, math.sin(a) * r, z])
        v.tube([P(0.04, 0.05), P(0.2, 0.02), P(0.35, 0.12), P(0.4, 0.34), P(0.34, 0.54), P(0.235, 0.655)], [0.05, 0.05, 0.046, 0.036, 0.022, 0.001], "#6a4a18", "#e0b04a", seg=22, n=110, ridge=0.045, ridges=34, flat=((-math.sin(a), math.cos(a), 0), 0.8))
    v.mesh("metal", "Vuot", rough=0.26)
    f = Hard()
    lua(f, (0, 0, 0.7), 0.34, 0.13, 16, np.random.default_rng(6), glow=(1.6, 0.7), w=0.3)
    f.mesh("flame", "Lua", alpha=0.85)


# ================================================================ Thần Thảo Cốc
@vat("linh_thao", "Linh Thảo", TTC, 22, "Điểm hái ở Thần Thảo Cốc và tông môn, Linh Thố", co=True, nhin=(-15, 20),
     mo="Cỏ thuốc mọc nơi linh khí tụ lại, mép lá hơi phát sáng khi trời tối. Nguyên liệu cơ bản để luyện đan.",
     mau=[("#17594e", "lá"), ("#2f8a72", "ngọn lá"), ("#c4eede", "nụ"), ("#7ff0d0", "mép sáng"), ("#8a6a48", "rễ")],
     chu_y=["Lá xanh ngọc đậm, nụ nhạt: khớp bụi linh thảo đang có trong game.", "Nhổ cả rễ, còn dính chút đất."])
def linh_thao():
    g = np.random.default_rng(4)
    h, v, e = Hard(), Hard(), Hard()
    for i in range(15):
        a = i * 2.4 + g.normal() * 0.15
        el = 0.35 + 0.75 * (i / 14)
        d = np.array([math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el)])
        n = np.array([-math.cos(a) * math.sin(el), -math.sin(a) * math.sin(el), math.cos(el)])
        L = 0.42 - 0.008 * i
        la_vien(h, v, np.array([math.cos(a), math.sin(a), 0]) * 0.02 + [0, 0, 0.27 + 0.004 * i], d, n, L * g.uniform(0.9, 1.1), 0.1, "#0f4a42", "#33917a", bend=0.42, gan="#7fc4a8")
    h.mesh("leaf", "La")
    s, b = Hard(), Hard()
    for x, y, z, L in ((0.02, 0.0, 0.86, 0.075), (-0.13, -0.05, 0.72, 0.066), (0.15, 0.05, 0.75, 0.068), (0.05, -0.1, 0.62, 0.056)):
        s.tube([(x * 0.1, y * 0.1, 0.26), (x * 0.5, y * 0.6, 0.27 + (z - 0.27) * 0.55), (x, y, z)], [0.012, 0.0095, 0.008], "#2f6e58", "#7fbf9c", seg=12, n=24)
        for k in range(6):
            a = k * math.tau / 6 + z * 9
            q = np.array([math.cos(a), math.sin(a), 0])
            b.blade(np.array([x, y, z - 0.012]) + q * 0.012, q * 0.42 + [0, 0, 1], q, L * (1.75 if k % 2 else 1.6), L * 1.15, "#8fd0b4", "#e6fbf2", bend=-0.0 - 0.18 * -1, camber=0.3, nu=14, nv=9, shape="petal", glow=0.12)
        e.ball((x, y, z + L * 0.55), L * 0.32, "#c8ffe8", glow=1.4, seg=14, rings=10)
    s.mesh("skin", "Cuong", rough=0.4)
    b.mesh("leaf", "Nu")
    e.mesh("glow", "Nhuy")
    v.mesh("glow", "MepLa")
    r = Hard()
    r.tube([(0, 0, 0.3), (0.0, 0.0, 0.22), (0.01, 0, 0.1), (0.03, 0, 0.0)], [0.03, 0.045, 0.026, 0.003], "#9a7a56", "#6a4c30", seg=16, n=30, ridge=0.25, ridges=9)
    for i in range(16):
        a, z = g.random() * math.tau, g.uniform(0.08, 0.24)
        q = np.array([math.cos(a), math.sin(a), 0])
        r.tube([q * 0.02 + [0, 0, z], q * 0.09 + [0, 0, z - 0.03], q * g.uniform(0.12, 0.2) + [0, 0, z - g.uniform(0.07, 0.14)]], [0.009, 0.005, 0.0006], "#8a6a48", "#b89a72", seg=8, n=14)
    r.mesh("bark", "Re", scale=40)
    k = Hard()
    for i in range(9):
        a = g.random() * math.tau
        k.rock(np.array([math.cos(a), math.sin(a), 0]) * g.uniform(0.02, 0.06) + [0, 0, g.uniform(0.1, 0.24)], g.uniform(0.01, 0.02), "#3a281a", seed=i, cut=10, rough=0.6, res=0.5)
    k.mesh("stone", "Dat")


@vat("long_tho", "Lông Thỏ", TTC, 8, "Linh Thố", nhin=(-20, 15),
     mo="Túm lông linh thố trắng mịn, nhẹ như khói. Thợ may trong tông dùng lót áo, thợ bút dùng làm đầu bút.",
     mau=[("#f4f1e8", "lông"), ("#c4b49a", "gốc lông"), ("#b0201c", "chỉ buộc")],
     chu_y=["Ngắn, tròn, xù mịn: khác túm lông dài của Tuyết Viên."])
def long_tho():
    C = lambda u, k: (col("#a8957a") + (col("#fbf8f0") - col("#a8957a")) * smooth(0.12, 0.45, u)[..., None]) * k[:, None, None]
    bui_long(60000, 0.66, 0.1, 0.055, 0.2, 0.25, C, seed=2, day=0.0017, chum=220, loan=0.42, mu=0.75, sang=0.16)
    s = Hard()
    s.ball((0, 0, 0.42), (0.1, 0.1, 0.16), "#e8e0d0")
    s.mesh("under", "Loi")
    d = Hard()
    quan(d, (0, 0, 0.195), 0.074, 0.0105, "#b0201c", n=4)
    no(d, (0, -0.09, 0.195), 0.13, 0.0095, "#b0201c", dai=1.1)
    d.mesh("cloth", "Chi")


@vat("noc_ong", "Nọc Ong", TTC, 6, "Độc Phong", nhin=(-20, 14),
     mo="Ngòi Độc Phong còn nguyên túi nọc tím. Một giọt đủ làm tê cánh tay, nửa giọt lại là thuốc giảm đau.",
     mau=[("#e0941c", "vằn vàng"), ("#1b1210", "vỏ đen"), ("#8a3df0", "nọc"), ("#c79bff", "giọt nọc")],
     chu_y=["Ba đốt bụng cuối, túi nọc trong mờ thấy chất lỏng bên trong.", "Ngòi có ngạnh ngược, đầu treo một giọt nọc."])
def noc_ong():
    A = rot(0, 38, 0)
    f = lambda v: v @ A.T
    h = Hard()
    for i, (z, r, L) in enumerate(((0.86, 0.205, 0.17), (0.74, 0.185, 0.17), (0.62, 0.15, 0.16))):
        tien(h, [(r * 0.86, z + L * 0.55), (r * 1.0, z + L * 0.3), (r * 1.04, z), (r * 0.93, z - L * 0.32), (r * 0.8, z - L * 0.4), (r * 0.76, z - L * 0.2)],
             lambda R_, zz, ph, z=z, L=L: col("#1b1210") + (col("#e0941c") - col("#1b1210")) * (smooth(z - L * 0.05, z + L * 0.08, zz + 0.012 * np.sin(ph * 5)))[..., None], n=40, seg=90)
    h.bien(f).mesh("chitin", "Dot", rough=0.3)
    fu = Hard()
    cau(fu, (0, 0, 0.92), 0.175, lambda D, th, ph: col("#3a1c10") * (0.6 + 0.8 * fbm(D, 6, 3))[..., None], lambda D, th, ph: 1 + 0.25 * (fbm(D, 5, 3) - 0.5) - 0.55 * np.clip(np.cos(th), 0, 1) ** 2 + 0 * ph)
    fu.bien(f).mesh("wet", "VetDut", rough=0.4)
    n = Hard()
    cau(n, (0, 0, 0.47), (0.115, 0.115, 0.17), lambda D, th, ph: mix(col("#2a0670"), col("#6a22d0"), smooth(-0.6, 0.7, D[..., 2]).ravel()).reshape(D.shape), lambda D, th, ph: 1 + 0.05 * (fbm(D, 3, 2) - 0.5))
    n.bien(f).mesh("ngoc", "TuiNoc", c2="#8a3df0", scale=7, power=0.22, trans=0.15)
    t = Hard()
    t.tube([(0, 0, 0.34), (0, 0, 0.25), (0.0, 0, 0.12), (0, 0, -0.06)], [0.05, 0.03, 0.019, 0.001], "#1b1210", "#5a3420", seg=18, n=40)
    for i in range(5):
        for s in (1, -1):
            z = 0.2 - i * 0.042
            t.tube([(s * 0.018, 0, z), (s * (0.036 - i * 0.002), 0, z + 0.022)], [0.0085, 0.0008], "#2a1a12", "#7a4a2a", seg=8, n=5)
    t.bien(f).mesh("chitin", "Ngoi", rough=0.2)
    d = Hard()
    o = A @ np.array([0, 0, -0.06])
    giot(d, o + [0, 0, -0.062], 0.046, "#5a18c0", dai=1.6, glow=0.15)
    giot(d, o + [0.012, 0.0, -0.2], 0.03, "#5a18c0", dai=1.8, glow=0.15)
    d.mesh("ngoc", "Giot", c2="#a25cff", scale=14, power=0.3)


@vat("mat_linh_hoa", "Mật Linh Hoa", TTC, 12, "Độc Phong, tổ ong ở Thần Thảo Cốc", nhin=(-25, 16),
     mo="Mật của bầy Độc Phong hút từ hoa linh thảo. Ngọt, thơm, và phải trả giá bằng vài vết đốt.",
     mau=[("#c98524", "sáp"), ("#ffb224", "mật"), ("#f2d9ec", "cánh hoa"), ("#d060a0", "lòng hoa")],
     chu_y=["Mảnh tổ hai mặt có lỗ, một phần lỗ đầy mật.", "Mật chảy thành giọt dưới mép, có một bông hoa dính trên góc."])
def mat_linh_hoa():
    g = np.random.default_rng(8)
    h, m = Hard(), Hard()
    r, F = 0.078, rot(90, 0, 0)
    ap = r * math.sqrt(3) / 2
    lo = []
    for j in range(-5, 6):
        for i in range(-5, 6):
            x, z = (i + 0.5 * (j % 2)) * 2 * ap, j * 1.5 * r
            if (x / 0.44) ** 2 + (z / 0.36) ** 2 + 0.28 * (noise(np.array([[x, 0, z]]), 6, 3)[0] - 0.5) < 0.9:
                lo.append((x, z))
    for x, z in lo:
        t = 0.105 * (1 - 0.35 * ((x / 0.44) ** 2 + (z / 0.36) ** 2)) + g.uniform(-0.006, 0.006)
        ph = np.arange(6) * math.tau / 6 + math.pi / 6
        X = np.stack([np.stack([x + q * np.cos(ph), np.full(6, y), z + q * np.sin(ph)], 1) for q, y in ((r * 0.8, 0.0), (r * 0.8, -t), (r * 0.86, -t - 0.006), (r * 1.0, -t), (r * 1.0, t), (r * 0.86, t + 0.006), (r * 0.8, t), (r * 0.8, 0.0))])
        k = g.uniform(0.85, 1.12)
        h.grid(X, np.stack([col(c) * k for c in ("#6a3a0c", "#b87420", "#e8b050", "#d0902e", "#d0902e", "#e8b050", "#b87420", "#6a3a0c")]), wrap=True)
        day = fbm(np.array([[x, 0, z]]), 3.2, 2, 5)[0]
        for s in (1, -1):
            f = t * (0.86 if day > 0.5 else 0.25)
            q = np.linspace(0.01, 0.82, 6)
            Y = np.stack([np.stack([x + r * v * np.cos(ph), np.full(6, s * (f + (0.012 if day > 0.5 else 0) * (1 - v ** 2))), z + r * v * np.sin(ph)], 1) for v in q])
            (m if day > 0.5 else h).grid(Y if s > 0 else Y[:, ::-1], col("#c86a02") if day > 0.5 else col("#5a300a"), wrap=True, cap=False)
    phang(h.mesh("horn", "Sap", rough=0.62))
    m.mesh("ngoc", "MatTrongLo", c2="#e89a12", scale=8, power=0.14)
    b = Soft(0.0055, 0.03)
    for x, z0, z1, w in ((-0.16, -0.12, -0.5, 0.036), (0.02, -0.2, -0.42, 0.026), (0.17, -0.06, -0.58, 0.04), (0.27, -0.1, -0.36, 0.022)):
        b.tube([(x, -0.1, z0), (x + 0.01, -0.112, (z0 + z1) * 0.5), (x, -0.095, z1 + 0.05), (x, -0.09, z1)], [w * 0.8, w * 0.62, w * 0.5, w * 1.15], "#b85c02")
    b.ball((0.06, -0.1, -0.12), (0.24, 0.02, 0.07), "#b85c02")
    b.ball((0.05, -0.09, -0.31), (0.2, 0.05, 0.03), "#b85c02")
    b.mesh("ngoc", c2="#f0a51c", scale=6, power=0.1, trans=0.35, name="MatChay")
    p = Hard()
    o, n = np.array([-0.24, -0.13, 0.26]), unit([-0.35, -1, 0.45])
    a1 = unit(np.cross(n, [0, 0, 1.0]))
    a2 = np.cross(a1, n)
    for lop, (k, L, e) in enumerate(((5, 0.17, 0.25), (5, 0.13, 0.7))):
        for i in range(k):
            a = i * math.tau / k + lop * 0.6
            q = math.cos(a) * a1 + math.sin(a) * a2
            d = q * math.cos(e) + n * math.sin(e)
            p.blade(o + q * 0.015, d, q * math.sin(e) - n * math.cos(e), L, L * 0.8, "#c8509a", "#f8e6f4", bend=0.15, camber=0.12, nu=14, nv=9, shape="petal")
    p.mesh("leaf", "Hoa")
    y = Hard()
    for i in range(16):
        q = n + g.normal(size=3) * 0.4
        y.tube([o, o + q * 0.05], [0.003, 0.003], "#f2d060", seg=6, n=3)
        y.ball(o + q * 0.053, 0.0075, "#ffe070", seg=8, rings=6, glow=0.5)
    y.mesh("skin", "Nhuy")


# ================================================================ Vạn Yêu Lâm
@vat("da_soi", "Da Sói", VYL, 60, "Thanh Lang", nhin=(-32, 24),
     mo="Bộ da Thanh Lang cuộn tròn, sống lưng còn một dải bờm ngả màu gió. Ấm và dai, may giáp nhẹ rất tốt.",
     mau=[("#22363d", "lông lưng"), ("#64828a", "lông hông"), ("#4fb9b4", "bờm gió"), ("#b08a62", "mặt trong da"), ("#5a3a22", "dây da")],
     chu_y=["Cuộn da: lông ở ngoài, hai đầu cuộn thấy mặt trong xoắn ốc.", "Dải bờm xanh gió chạy dọc sống lưng: dấu để nhận ra Thanh Lang."])
def da_soi():
    R0, Lx = 0.185, 0.43
    b = Soft(0.007, 0.03)
    b.tube([(-Lx, 0, R0), (-0.2, 0, R0 * 1.02), (0, 0, R0 * 0.98), (0.2, 0, R0 * 1.03), (Lx, 0, R0)], [R0 * 0.9, R0, R0 * 0.97, R0, R0 * 0.9], "#64828a")
    b.tube([(-Lx * 0.92, -0.1, 0.09), (0, -0.13, 0.055), (Lx * 0.92, -0.1, 0.09)], [0.075, 0.075, 0.075], "#64828a")
    for s in (1, -1):
        b.box((s * (Lx + 0.33), 0, R0), (0.3, 0.4, 0.4), 0.01, "#64828a", k=0.02, op="sub")
    ang = lambda P: np.arctan2(P[:, 1], P[:, 2] - R0)

    def paint(P, N, C):
        a = np.abs(ang(P) + 0.15 + 0.25 * (noise(P, 5) - 0.5))
        c = mix(col("#1c2f36"), col("#6b8a92"), smooth(0.35, 1.5, a))
        c = mix(c, col("#d2d2c4"), smooth(2.0, 2.7, a) * 0.8)
        c = c * (0.8 + 0.4 * fbm(P, 9, 3))[:, None]
        return mix(c, col("#2f8f8c"), smooth(0.24, 0.1, a) * 0.85)

    p = b.mesh("under", paint, name="Cuon")
    buoc = lambda x: np.minimum(np.abs(x - 0.23), np.abs(x + 0.23))

    def dai(P, N):
        a = np.abs(ang(P) + 0.15)
        return (0.062 + 0.05 * smooth(0.35, 0.08, a)) * smooth(0.012, 0.06, buoc(P[:, 0])) * (np.abs(N[:, 0]) < 0.6)

    fur(p, 150000, dai, lambda P: np.stack([0.35 * np.sign(P[:, 0]) + 0.2, P[:, 2] * 0 - np.cos(ang(P)), np.sin(ang(P)) - 0.25], 1), lift=0.32, radius=0.0014, clump=0.022, clumping=0.6, root=0.5, tip=1.35)
    d = Hard()
    for s in (1, -1):                           # đầu cuộn: xoắn ốc da và lông
        r, ph = np.linspace(0.002, R0 * 0.99, 60)[:, None], np.linspace(0, math.tau, 140, endpoint=False)[None]
        f = (r / 0.047 - ph / math.tau) % 1
        z = 0.018 * smooth(0.0, 0.12, f) * smooth(1.0, 0.75, f)
        X = np.stack([s * (Lx + 0.036 + z), r * np.cos(ph), R0 + r * np.sin(ph)], -1)
        C = col("#b98f66") * (0.7 + 0.5 * noise(X, 30))[..., None]
        C = C + (col("#2a3a3e") - C) * smooth(0.28, 0.12, np.minimum(f, 1 - f))[..., None]
        d.grid(X if s < 0 else X[:, ::-1], C if s < 0 else C[:, ::-1], wrap=True)
    d.mesh("cloth", "MatTrong")
    t = Hard()
    for x in (0.23, -0.23):
        for k in (-0.016, 0.016):
            a = np.linspace(0, math.tau, 41)[:-1]
            t.tube(np.stack([np.full(41, x + k), (R0 + 0.012) * np.cos(np.append(a, 0)) - 0.02, R0 - 0.01 + (R0 + 0.022) * np.sin(np.append(a, 0))], 1), np.full(41, 0.014), "#5a3a22", seg=10, n=80)
        no(t, (x, -R0 - 0.045, R0 + 0.03), 0.11, 0.011, "#6a4628", dai=1.2)
    t.mesh("cloth", "DayDa")


@vat("nanh_soi", "Nanh Sói", VYL, 7, "Thanh Lang", nhin=(-20, 12),
     mo="Cặp nanh Thanh Lang, chân răng còn vết gãy. Mài làm mũi tên hay xỏ dây đeo cổ đều được.",
     mau=[("#efe4c6", "men răng"), ("#a8844e", "chân răng"), ("#5a3a22", "dây da"), ("#4fb9b4", "hạt ngọc")],
     chu_y=["Hai nanh bắt chéo, mũi hướng xuống.", "Chân răng to, sần, có lỗ tuỷ."])
def nanh_soi():
    for s, y, k in ((1, -0.045, 1.0), (-1, 0.045, 0.94)):
        h = Hard()
        P = np.array([(0.30, 0, 0.92), (0.23, 0, 0.78), (0.1, 0, 0.56), (-0.07, 0, 0.32), (-0.27, 0, 0.12), (-0.40, 0, 0.05)]) * [s * k, 1, k] + [0, y, 0]
        S, r = spline(P, 90), spline([0.062, 0.088, 0.1, 0.086, 0.046, 0.002], 90)[:, 0] * k
        T = unit(np.gradient(S, axis=0))
        A, B = np.broadcast_to([0, 1.0, 0], S.shape), None
        B = np.cross(T, A)
        th = np.linspace(0, math.tau, 48, endpoint=False)
        u = np.linspace(0, 1, 91)
        go = 1 - 0.07 * smooth(0.75, 0.95, np.abs(np.sin(th - 0.5)))[None] * smooth(0.95, 0.5, u)[:, None]
        X = S[:, None] + (np.cos(th)[None, :, None] * A[:, None] * 0.82 + np.sin(th)[None, :, None] * B[:, None]) * (r[:, None] * go)[..., None]
        X = X + (B[:, None] * ((fbm(X, 14, 3) - 0.5) * 0.02 * smooth(0.36, 0.1, u)[:, None])[..., None])
        m = smooth(0.40, 0.33, u[:, None] + 0.05 * np.cos(th * 2) + 0.05 * (fbm(X, 9, 3) - 0.5))
        C = col("#f3ead0") * (0.92 + 0.14 * fbm(X * [1, 1, 0.3], 30, 3))[..., None]
        C = C + (col("#d8b26a") - C) * (smooth(0.75, 0.38, u)[:, None] * 0.6 * np.ones_like(m))[..., None]
        C = C + (col("#8a6234") * (0.6 + 0.8 * fbm(X, 26, 3))[..., None] - C) * m[..., None]
        ran = smooth(0.03, 0.0, np.abs(fbm(X * [1, 1, 0.25], 20, 2, 3) - 0.5)) * 0.35
        C = C * (1 - ran)[..., None]
        h.grid(X, C, wrap=True, cap=True)
        h.mesh("horn", "Nanh", rough=0.24)
        o = Hard()
        o.ball(S[0] + T[0] * 0.008, (r[0] * 0.5, r[0] * 0.5, 0.02), "#1e0c08", R=np.stack([A[0], B[0], T[0]], 1))
        o.mesh("wet", "Tuy")
    d = Hard()
    for t in (22, -22):
        quan(d, (0, 0, 0.445), (0.105, 0.155), 0.0125, "#5a3a22", n=3, R=rot(0, t, 0))
    d.tube([(0.02, -0.17, 0.44), (0.05, -0.2, 0.34), (0.03, -0.18, 0.24)], [0.0105] * 3, "#5a3a22", seg=10, n=20)
    d.mesh("cloth", "Day")
    n = Hard()
    n.ball((0.028, -0.185, 0.21), 0.034, "#2f9a94", seg=26, rings=18)
    n.mesh("ngoc", "Hat", c2="#8fe4dc", scale=12, power=0.1)


@vat("to_doc", "Tơ Độc", VYL, 12, "Độc Chu", nhin=(-24, 20),
     mo="Tơ Độc Chu quấn quanh khúc xương, dai hơn dây cung và dính nọc. Đừng cầm tay trần.",
     mau=[("#d8d0e0", "tơ"), ("#8a78a4", "tơ trong bóng"), ("#a6e22e", "giọt độc"), ("#cbbd9c", "lõi xương")],
     chu_y=["Sợi quấn chéo nhiều lớp, có sợi tuột và giọt nọc xanh bám."])
def to_doc():
    g = np.random.default_rng(3)
    A = rot(0, 26, 0)
    b = Soft(0.007, 0.02)
    xg(b, A @ np.array([0, 0, -0.44]), A @ np.array([0, 0, 0.44]), 0.052, "#cbbd9c", ben=A @ np.array([1.0, 0, 0]))
    b.mesh("bone", lambda P, N, C: C * (0.75 + 0.45 * fbm(P, 11, 3))[:, None], name="Loi")
    rr = lambda z: 0.215 * np.clip(1 - np.abs(z / 0.315) ** 3.2, 0, 1) ** 0.5 + 0.045
    h = Hard()
    tien(h, [(rr(z) * 0.95, z) for z in np.linspace(-0.312, 0.312, 17)], "#8f82a6", n=60, seg=60, R=A)
    h.mesh("cloth", "Nen")
    n, pts = 900, 44
    a0, sp, w = g.random(n) * math.tau, g.choice([-1, 1], n), g.uniform(0.6, 1.25, n) * math.tau
    z0, dz = g.uniform(-0.29, 0.29, n), g.uniform(0.12, 0.42, n)
    u = np.linspace(-0.5, 0.5, pts)
    z = np.clip(z0[:, None] + dz[:, None] * u[None], -0.31, 0.31)
    a = a0[:, None] + (sp * w)[:, None] * u[None]
    r = rr(z) + g.uniform(0, 0.02, n)[:, None]
    X = np.stack([r * np.cos(a), r * np.sin(a), z], -1) @ A.T
    k = g.uniform(0.62, 1.05, (n, 1))
    soi(X, g.uniform(0.0016, 0.0042, n)[:, None] * np.ones(pts), (col("#a898bc") + (col("#f2ecf4") - col("#a898bc")) * g.random((n, 1))) * k, name="To")
    L = []
    for i in range(16):                         # sợi tuột
        a = g.uniform(-2.6, -0.4)
        z = g.uniform(-0.25, 0.2)
        p = np.array([rr(z) * math.cos(a), rr(z) * math.sin(a), z]) @ A.T
        o = np.array([math.cos(a), math.sin(a), 0]) * g.uniform(0.04, 0.14)
        L.append(spline([p, p + o * 0.8 + [0, 0, -0.06], p + o * 1.2 + [g.normal() * 0.05, 0, -0.2], [p[0] + o[0] + g.normal() * 0.09, p[1] + o[1] - 0.03, max(p[2] - 0.38, -0.44)]], 25))
    soi(np.array(L), 0.0028, "#e8e0ee", name="SoiTuot")
    d = Hard()
    for i in range(26):
        z, a = g.uniform(-0.27, 0.27), g.uniform(0, math.tau)
        q = np.array([(rr(z) + 0.018) * math.cos(a), (rr(z) + 0.018) * math.sin(a), z]) @ A.T
        giot(d, q, g.uniform(0.01, 0.024), "#6ab010", dai=1.4, glow=0.35)
    for x in L[::2]:
        giot(d, x[-1], 0.017, "#6ab010", dai=1.6, glow=0.35)
    d.mesh("ngoc", "Doc", c2="#b8f040", scale=18, power=0.4)


@vat("tui_doc", "Túi Độc", VYL, 8, "Độc Chu", nhin=(-20, 14),
     mo="Tuyến độc của Độc Chu, căng phồng, rung nhẹ khi lắc. Vỡ trong túi đồ thì hỏng cả túi.",
     mau=[("#55356e", "màng"), ("#1d1624", "phần vỏ còn dính"), ("#a6e22e", "chất độc"), ("#8a4a6a", "mạch")],
     chu_y=["Hai thuỳ lệch nhau, mạch nổi, chất độc xanh sáng qua màng.", "Miệng túi thắt chỉ, còn dính một mảnh vỏ có gai."])
def tui_doc():
    b = Soft(0.0055, 0.09)
    b.ball((0.07, 0, 0.29), (0.25, 0.22, 0.28), "#55356e")
    b.ball((-0.19, 0.02, 0.24), (0.18, 0.17, 0.21), "#55356e")
    b.tube([(0.05, 0, 0.5), (0.03, 0, 0.64), (0.02, 0, 0.71)], [0.12, 0.055, 0.05], "#55356e")
    b.ball((0.012, 0, 0.78), (0.085, 0.07, 0.06), "#3a2048", k=0.03)

    def van(P):
        q = P + 0.07 * np.stack([noise(P, 7, i) - 0.5 for i in range(3)], 1)
        return np.maximum(smooth(0.035, 0.0, np.abs(fbm(q, 4.2, 2, 6) - 0.5)), 0.7 * smooth(0.03, 0.0, np.abs(fbm(q, 9, 2, 2) - 0.5)))

    def paint(P, N, C):
        v = van(P)
        s = smooth(0.52, 0.2, P[:, 2]) * smooth(0.3, 0.62, fbm(P, 3.4, 3, 5))
        C = mix(C * (0.7 + 0.6 * fbm(P, 12, 3))[:, None], col("#86c414"), s * 0.85)
        C = mix(C, col("#38102e"), v * 0.8)
        return C, s * (1 - v) * 0.55

    b.mesh("wet", paint, lambda P, N: 0.011 * van(P) + 0.01 * (fbm(P, 6, 2) - 0.5), name="Tui", rough=0.14)
    d = Hard()
    quan(d, (0.022, 0, 0.685), 0.062, 0.0105, "#cfc6b0", n=3)
    d.tube([(0.03, -0.07, 0.685), (0.08, -0.1, 0.6), (0.1, -0.12, 0.5)], [0.008] * 3, "#cfc6b0", seg=8, n=16)
    d.mesh("cloth", "Chi")
    c = Soft(0.006, 0.03)                       # mảnh vỏ
    c.ball((0.0, 0.02, 0.86), (0.17, 0.12, 0.05), "#1d1624", R=rot(8, 18, 0))
    for x, y, s in ((-0.1, 0.0, -0.4), (0.02, -0.04, 0.1), (0.11, 0.03, 0.5)):
        c.tube([(x, y, 0.88 - x * 0.3), (x + s * 0.06, y - 0.01, 0.98 - x * 0.3)], [0.024, 0.002], "#2c2036", k=0.02)
    c.mesh("chitin", lambda P, N, C: C * (0.7 + 0.7 * fbm(P, 14, 3))[:, None], lambda P, N: 0.01 * (fbm(P, 16, 3) - 0.5), name="Vo", rough=0.3)
    g = Hard()
    giot(g, (-0.2, -0.13, 0.05), 0.032, "#5c9a0c", dai=1.5, glow=0.3)
    g.ball((-0.23, -0.2, 0.012), (0.06, 0.045, 0.012), "#5c9a0c", glow=0.3)
    g.mesh("ngoc", "Giot", c2="#b0ea38", scale=14, power=0.4)


def than_go(R0, L, mau_vo, seed=1, vox=0.0065, go=0.03):
    """Khúc gỗ còn vỏ nằm ngang theo x; trả về hàm mép r(phi) để vẽ mặt cắt."""
    def r(ph, x=0):
        q = np.stack([np.cos(ph), np.sin(ph), 0 * ph + seed], -1)
        return R0 * (1 + 0.16 * (fbm(q, 1.6, 2, seed) - 0.5))
    return r


def mat_cat(h, x, s, r, c, R0, sang, tim="#7a4a22", go1="#d8aa66", go2="#8a5426", glow=0.7, n=11):
    """Mặt cắt khúc gỗ: vòng năm, vài vòng phát linh quang, vết nứt toả từ tim."""
    q, ph = np.linspace(0.004, 1, 90)[:, None], np.linspace(0, math.tau, 180, endpoint=False)[None]
    rr = r(ph[0])[None]
    X = np.stack([np.full((90, 180), x) + s * 0.012 * (1 - q ** 4), q * rr * np.cos(ph), q * rr * np.sin(ph)], -1)
    d = q + 0.05 * (fbm(X, 5, 3) - 0.5)
    f = np.abs(np.sin(d * n * math.pi))
    C = col(go1) + (col(go2) - col(go1)) * (f ** 3)[..., None]
    C = C + (col(tim) - C) * smooth(0.4, 0.05, d)[..., None] * 0.7
    nu = smooth(0.05, 0.0, np.abs(np.sin(ph * 2.5 + 2 * (fbm(X, 4, 2, 3) - 0.5)))) * smooth(0.75, 0.2, q + 0.4 * noise(np.stack([np.cos(ph), np.sin(ph), 0 * ph], -1), 2)) * smooth(0.0, 0.1, q)
    C = C * (1 - 0.85 * nu)[..., None]
    m = np.maximum(smooth(0.022, 0.006, np.abs(d - 0.36)), smooth(0.02, 0.005, np.abs(d - 0.66)))
    m = m * smooth(0.3, 0.55, noise(X, 7, 4))
    C = C + (col(sang) - C) * m[..., None]
    C = C * (0.85 + 0.3 * noise(X, 40))[..., None]
    h.grid((X if s < 0 else X[:, ::-1]) + np.asarray(c, float), C if s < 0 else C[:, ::-1], (m if s < 0 else m[:, ::-1]) * glow, wrap=True)


@vat("linh_moc", "Linh Mộc", VYL, 45, "Điểm hái ở Vạn Yêu Lâm, Thụ Yêu", nhin=(-52, 24),
     mo="Gỗ cổ thụ ngấm linh khí trăm năm, vòng gỗ hơi sáng, chặt rồi vẫn đâm chồi. Dùng làm thân pháp khí.",
     mau=[("#4a3626", "vỏ"), ("#d8aa66", "thớ gỗ"), ("#7fe0a0", "vòng linh khí"), ("#5c9a3c", "chồi, rêu")],
     chu_y=["Hai vòng năm phát sáng xanh, không phải cả mặt cắt.", "Một chồi non mọc từ vỏ: gỗ vẫn còn sống."])
def linh_moc():
    g = np.random.default_rng(5)
    R0, Lx, zc = 0.2, 0.42, 0.21
    r = than_go(R0, Lx, "#4a3626", 2)
    nu, nv = 200, 260
    x, ph = np.linspace(-Lx, Lx, nu)[:, None], np.linspace(0, math.tau, nv, endpoint=False)[None]
    q = np.stack([x * 0.22 + 0 * ph, np.cos(ph) * 0.5 + 0 * x, np.sin(ph) * 0.5 + 0 * x], -1)
    f = fbm(q, 11, 4, 3)
    nut = smooth(0.09, 0.0, np.abs(f - 0.5))
    rr = r(ph[0])[None] * (1.03 + 0.10 * (f - 0.5) - 0.09 * nut + 0.05 * np.exp(-((x - 0.1) / 0.07) ** 2 - ((ph - 1.3) / 0.35) ** 2))
    X = np.stack([x + 0 * ph, rr * np.cos(ph), zc + rr * np.sin(ph)], -1)
    C = col("#5a4431") * (0.55 + 0.9 * f)[..., None] * (1 - 0.6 * nut)[..., None]
    re = smooth(0.5, 0.62, fbm(X, 5, 4, 8)) * smooth(0.1, 0.8, np.sin(ph))
    C = C + (col("#5f7f34") * (0.6 + 0.8 * noise(X, 60))[..., None] - C) * re[..., None] * 0.9
    h = Hard()
    h.grid(X[:, ::-1], C[:, ::-1], wrap=True)
    h.mesh("bark", "Vo", scale=30)
    k = Hard()
    for s in (1, -1):
        mat_cat(k, s * Lx, s, r, (0, 0, zc), R0, "#7fe8a8")
    k.mesh("skin", "MatCat", rough=0.6)
    o = np.array([0.1, 0.05, zc + 0.21])
    c, l, v = Hard(), Hard(), Hard()
    c.tube([o - [0, 0, 0.05], o + [0.01, 0, 0.08], o + [-0.015, -0.01, 0.2], o + [0.01, 0, 0.3]], [0.02, 0.014, 0.01, 0.004], "#6a5a34", "#7fae4c", seg=12, n=30)
    for i in range(7):
        a, z = i * 2.4 + 0.5, 0.1 + 0.03 * i
        d = np.array([math.cos(a), math.sin(a), 0.55])
        la_vien(l, v, o + [0, 0, z], d, [-math.cos(a) * 0.5, -math.sin(a) * 0.5, 1], 0.2 - 0.012 * i, 0.085, "#3f7a2a", "#9ccc58", bend=0.3, sang="#b8f0a0", glow=0.4, gan="#cfe89a")
    c.mesh("bark", "Chanh", scale=40)
    l.mesh("leaf", "La")
    v.mesh("glow", "Mep")
    y = Hard()                                  # cành cụt
    d = np.array([0.35, -0.8, 0.5])
    y.tube([(-0.17, -0.13, zc + 0.08), np.array([-0.17, -0.13, zc + 0.08]) + d * 0.13, np.array([-0.17, -0.13, zc + 0.08]) + d * 0.19], [0.06, 0.042, 0.038], "#5a4431", "#6a5038", seg=18, n=16)
    y.mesh("bark", "CanhCut", scale=30)


@vat("loi_thu_yeu", "Lõi Thụ Yêu", VYL, 18, "Thụ Yêu (tinh anh)", nhin=(-22, 14),
     mo="Trái tim gỗ của Thụ Yêu, rễ vẫn siết quanh hổ phách. Đặt xuống đất ẩm một đêm là bén rễ.",
     mau=[("#3e2c1e", "rễ"), ("#ffb13d", "hổ phách"), ("#c24a10", "đáy hổ phách"), ("#6f8a3c", "rêu")],
     chu_y=["Hổ phách cùng màu mắt Thụ Yêu, nhìn thấy qua kẽ rễ.", "Rễ bện hai chiều, đuôi rễ thò xuống dưới."])
def loi_thu_yeu():
    g = np.random.default_rng(12)
    h = Hard()
    c = np.array([0, 0, 0.5])
    cau(h, c, (0.235, 0.235, 0.29), lambda D, th, ph: mix(col("#6a1604"), col("#d86a08"), smooth(-0.7, 0.6, D[..., 2] + 0.5 * (fbm(D, 3, 3) - 0.5)).ravel()).reshape(D.shape),
        lambda D, th, ph: 1 + 0.08 * (fbm(D, 2.2, 3, 3) - 0.5), lambda D, th, ph: 0.12 * smooth(-0.6, 0.6, D[..., 2]))
    h.mesh("ngoc", "HoPhach", c2="#f09a14", scale=5, power=0.22)
    b = Soft(0.0062, 0.02)
    for i in range(13):
        s = 1 if i % 2 else -1
        a0, tw = i * math.tau / 13 + g.normal() * 0.12, s * g.uniform(0.9, 1.7)
        P, R = [], []
        for t in np.linspace(0, 1, 9):
            e = -1.45 + 2.95 * t
            a = a0 + tw * t
            k = 1.06 + 0.06 * g.random()
            P.append(c + np.array([math.cos(e) * math.cos(a) * 0.25 * k, math.cos(e) * math.sin(a) * 0.25 * k, math.sin(e) * 0.31 * k]))
            R.append((0.032 if i % 3 else 0.021) * (0.8 + 0.5 * abs(math.sin(e))) * g.uniform(0.85, 1.15))
        b.tube(P, R, "#3e2c1e", n=44)
    for i in range(12):                         # rễ đuôi
        a = i * 2.4
        q = np.array([math.cos(a), math.sin(a), 0])
        b.tube([c + q * 0.05 + [0, 0, -0.29], c + q * 0.1 + [0, 0, -0.37], c + q * g.uniform(0.08, 0.22) + [0, 0, -g.uniform(0.42, 0.5)]], [0.028, 0.017, 0.003], "#4a3626", n=18)
    for q in ((0.04, 0.02, 0.24), (-0.07, 0.0, 0.2), (0.02, -0.06, 0.18)):
        b.tube([c + [0, 0, 0.27], c + [q[0], q[1], 0.35], c + [q[0] * 1.8, q[1] * 1.8, 0.3 + q[2] * 0.6]], [0.05, 0.036, 0.016], "#3e2c1e", n=16)
    b.mesh("bark", lambda P, N, C: mix(C * (0.6 + 0.9 * fbm(P, 14, 3))[:, None], col("#6f8a3c") * (0.6 + 0.8 * noise(P, 60))[:, None], smooth(0.52, 0.66, fbm(P, 6, 3, 4)) * smooth(0.1, 0.7, N[:, 2])),
           lambda P, N: 0.012 * (fbm(P * [1, 1, 0.4], 22, 3) - 0.5), name="Re", scale=34)


# ================================================================ Bách Dược Sơn
def cum_linh_chi(ds, g):
    """Cụm linh chi có cuống: ds = (tâm tai, hướng tai, bán kính, đường cuống)..."""
    h, s = Hard(), Hard()
    for o, d, r, P in ds:
        q = Hard()
        linh_chi(q, o, d, r, g)
        m = len(q.V.pop())                      # bỏ mẩu cuống có sẵn, thay bằng cuống bám dưới mặt tai
        q.C.pop(), q.G.pop()
        q.n -= m
        q.F = [f for f in q.F if max(f) < q.n]
        e = unit(np.asarray(d) * [1, 1, 0])
        s_ = np.cross([0, 0, 1.0], e)
        f = math.radians(24)                    # nghiêng tai về phía trước để thấy mặt trên
        kx = np.array([[0, -s_[2], s_[1]], [s_[2], 0, -s_[0]], [-s_[1], s_[0], 0]])
        Q = np.eye(3) + math.sin(f) * kx + (1 - math.cos(f)) * kx @ kx
        o = np.array(o)
        h.join(q.bien(lambda v, Q=Q, o=o: (v - o) @ Q.T + o))
        t = o + Q @ (e * r * 0.5 + np.array([0, 0, r * 0.02]))
        k = o + Q @ (e * r * 0.44 - np.array([0, 0, r * 0.42]))
        R = [r * 0.2] * len(P) + [r * 0.17, r * 0.24]
        R[0] = max(R[0], 0.036) if len(P) < 4 else 0.055
        s.tube(list(P) + [k, t], R, "#4a1009", "#7a2410", seg=24, n=60, ridge=0.05, ridges=6)
    h.mesh("chitin", "Tai", rough=0.24, coat=0.6)
    s.mesh("chitin", "Cuong", rough=0.3, coat=0.5)


@vat("linh_chi", "Linh Chi", BDS, 20, "Điểm hái ở Bách Dược Sơn, Dược Xà. Linh chi non (Nấm Yêu): thu nhỏ còn một nửa, một tai", nhin=(-18, 26),
     mo="Nấm thuốc trăm năm mới dày một tấc, mặt bóng như sơn. Vị thuốc chính của Hồi Huyết Đan.",
     mau=[("#5c130c", "vân tối"), ("#c8501c", "vân sáng"), ("#f5dfa8", "mép non"), ("#4a1009", "cuống")],
     chu_y=["Tai quạt có vân đồng tâm, mép vàng nhạt, mặt trên bóng.", "Cùng hình linh chi mọc trên lưng Dược Xà."])
def linh_chi_():
    g = np.random.default_rng(7)
    goc = ((0.02, 0, 0.0), (-0.03, 0.02, 0.18), (0.035, 0.01, 0.36))
    cum_linh_chi((((0.0, -0.02, 0.66), (0.1, -1, 0.3), 0.21, goc + ((0.02, 0.03, 0.56),)), ((-0.18, 0.02, 0.48), (-1, -0.45, 0.2), 0.155, (goc[1], (-0.09, 0.03, 0.3))),
                       ((0.19, 0.0, 0.53), (1, -0.35, 0.2), 0.14, (goc[2], (0.11, 0.02, 0.42))), ((0.05, 0.1, 0.86), (0.3, 1, 0.3), 0.115, ((0.02, 0.03, 0.54), (0.03, 0.09, 0.7))),
                       ((-0.05, -0.06, 0.3), (-0.35, -1, 0.2), 0.095, (goc[1], (-0.04, -0.03, 0.22)))), g)
    k = Hard()
    for i in range(10):
        a = i * 0.63
        k.rock((math.cos(a) * 0.06, math.sin(a) * 0.06, 0.02), g.uniform(0.025, 0.045), "#4a3626", seed=i, cut=14, rough=0.6, res=0.6)
    k.mesh("bark", "Goc", scale=40)


@vat("bao_tu_nam", "Bào Tử Nấm", BDS, 7, "Nấm Yêu", nhin=(-22, 28),
     mo="Túi bào tử của Nấm Yêu, bóp nhẹ là phụt khói xanh. Nín thở khi mở nắp hộp.",
     mau=[("#7e1a1c", "cánh ngoài"), ("#d9cba8", "túi, vảy"), ("#a8f06a", "bào tử")],
     chu_y=["Dáng nấm sao đất: sáu cánh dày xoè ra, túi tròn có lỗ ở đỉnh.", "Màu cánh và vảy lấy từ mũ Nấm Yêu."])
def bao_tu_nam():
    g = np.random.default_rng(3)
    h = Hard()
    for i in range(6):
        a = i * math.tau / 6 + 0.26
        q, s = np.array([math.cos(a), math.sin(a), 0]), np.array([-math.sin(a), math.cos(a), 0])
        u, v = np.linspace(0, 1, 40), np.linspace(-1, 1, 21)
        P = spline([q * 0.08 + [0, 0, 0.1], q * 0.24 + [0, 0, 0.13], q * 0.4 + [0, 0, 0.09], q * 0.5 + [0, 0, 0.0], q * 0.46 + [0, 0, -0.06]], 39)
        w = 0.155 * np.clip(1 - u ** 1.7, 0, 1) ** 0.65 + 0.003
        X = P[:, None] + s * (w[:, None] * v)[..., None] + np.array([0, 0, 1.0]) * (0.035 * v ** 2 * (1 - u)[:, None])[..., None]
        X = X + np.array([0, 0, 1.0]) * ((fbm(X, 13, 3, i) - 0.5) * 0.022)[..., None]
        C = col("#6a1416") * (0.6 + 0.8 * fbm(X, 10, 3))[..., None]
        ve = smooth(0.61, 0.67, fbm(X, 19, 2, 7))
        C = C + (col("#d9cba8") - C) * ve[..., None] * 0.8
        nt = smooth(0.012, 0.0, np.abs(fbm(X, 8, 2, 5) - 0.5))
        h.slab(X[:, ::-1] if True else X, 0.03, (C * (1 - 0.6 * nt)[..., None])[:, ::-1])
    h.mesh("skin", "Canh", rough=0.6)
    b = Hard()
    lo = lambda D: smooth(0.93, 0.985, D[..., 2] + 0.012 * np.sin(np.arctan2(D[..., 1], D[..., 0]) * 9))
    cau(b, (0, 0, 0.29), (0.215, 0.215, 0.2), lambda D, th, ph: (col("#b8a272") * (0.55 + 0.7 * fbm(D, 8, 4))[..., None] * (1 - 0.35 * smooth(0.1, 0.0, np.abs(fbm(D * [1, 1, 0.4], 6, 2, 2) - 0.5)))[..., None]) * (1 - lo(D))[..., None] + col("#4a8a1c") * lo(D)[..., None],
        lambda D, th, ph: 1 + 0.05 * (fbm(D, 7, 3) - 0.5) + 0.16 * np.exp(-((D[..., 2] - 0.93) / 0.045) ** 2) - 0.22 * lo(D), lambda D, th, ph: 0.8 * lo(D), nu=200, nv=220)
    b.mesh("skin", "Tui", rough=0.65)
    s = Hard()
    for i in range(170):
        z = g.random() ** 1.3
        r = 0.03 + 0.17 * z
        a = g.random() * math.tau
        s.ball((math.cos(a) * r * g.random() ** 0.5 + 0.05 * math.sin(z * 5), math.sin(a) * r * g.random() ** 0.5, 0.5 + 0.42 * z), g.uniform(0.004, 0.0125) * (1.15 - 0.5 * z), "#8ee048", seg=10, rings=7, glow=1.1)
    for i in range(40):
        a, r = g.random() * math.tau, g.uniform(0.2, 0.42)
        s.ball((math.cos(a) * r, math.sin(a) * r, 0.15), g.uniform(0.004, 0.009), "#8ee048", seg=8, rings=6, glow=0.8)
    s.mesh("glow", "BaoTu")


@vat("mat_ran", "Mật Rắn", BDS, 6, "Dược Xà", nhin=(-22, 12),
     mo="Mật Dược Xà xanh như ngọc, đắng tới tận óc. Sáng mắt, giải độc, uống với rượu.",
     mau=[("#0f4a34", "mật"), ("#4fae6c", "chỗ sáng"), ("#c9b48a", "ống mật"), ("#8c1f1a", "chỉ")],
     chu_y=["Một giọt dài, trong, treo trên sợi chỉ: khác túi độc hai thuỳ."])
def mat_ran():
    b = Soft(0.005, 0.05)
    b.ball((0, 0, 0.24), (0.17, 0.165, 0.22), "#0c4630")
    b.tube([(0, 0, 0.36), (0.012, 0, 0.52), (0.0, 0, 0.64)], [0.125, 0.056, 0.03], "#0c4630")
    b.mesh("ngoc", lambda P, N, C: mix(mix(col("#06301f"), col("#1a7a50"), smooth(0.0, 0.5, P[:, 2] + 0.15 * (fbm(P, 5, 3) - 0.5))), col("#9fae74"), smooth(0.44, 0.62, P[:, 2])),
           lambda P, N: 0.006 * (fbm(P, 7, 3) - 0.5), name="Mat", c2="#3a9a64", scale=5, power=0.12, trans=0.15)
    v = Hard()                                  # mạch máu
    g = np.random.default_rng(6)
    for i in range(9):
        a, P = i * 0.75, []
        for t in np.linspace(0, 1, 9):
            z = 0.56 - 0.42 * t
            a += g.normal() * 0.17
            r = np.interp(z, [0.02, 0.1, 0.24, 0.36, 0.5, 0.64], [0.03, 0.137, 0.177, 0.15, 0.074, 0.038])
            P.append([math.cos(a) * r, math.sin(a) * r, z])
        v.tube(P, [0.0055] + [0.004] * 7 + [0.0008], "#5a1a14", "#2a4a24", seg=8, n=50)
    v.mesh("wet", "Mach")
    o = Hard()
    o.tube([(0, 0, 0.62), (0.0, 0, 0.7), (0.035, 0.0, 0.78), (0.1, 0, 0.8)], [0.03, 0.024, 0.021, 0.024], "#c9b48a", "#a8845c", seg=16, n=30, ridge=0.12, ridges=12)
    o.mesh("wet", "Ong", rough=0.3)
    d = Hard()
    quan(d, (0, 0, 0.675), 0.031, 0.0085, "#8c1f1a", n=3)
    a = np.linspace(-0.35, math.tau - 0.35 - 0.6, 24)
    thung(d, [(0, -0.03, 0.68), (-0.05, -0.03, 0.78), (-0.09, 0, 0.92), (0.0, 0, 1.0), (0.075, 0, 0.9), (0.02, -0.02, 0.76), (0, -0.03, 0.69)], 0.0085, "#8c1f1a", vong=30)
    d.mesh("cloth", "Chi")


@vat("da_ran", "Da Rắn", BDS, 60, "Dược Xà", nhin=(-24, 16),
     mo="Tấm da Dược Xà lột nguyên, vảy còn thơm mùi thuốc. Bọc chuôi kiếm không trơn tay.",
     mau=[("#2c6b3f", "lưng"), ("#143a24", "vằn"), ("#8cb04a", "hông"), ("#ece0b0", "mặt trong")],
     chu_y=["Vảy hình thoi so le như thân Dược Xà, vằn thoi giữa lưng.", "Vắt qua thanh gỗ để phơi, mép dưới cong lên thấy mặt trong."])
def da_ran():
    W2, zt = 0.235, 0.93
    P = [(0.055, zt - 0.34 + 0.03 * t) for t in range(0, 11)]                     # (y, z): vạt sau, vắt qua thanh gỗ, thả xuống trước
    P += [(0.036 * math.cos(a), zt + 0.036 * math.sin(a)) for a in np.linspace(0, math.pi, 14)]
    P += [(-0.04 - 0.02 * math.sin(t * 3.1), zt - 0.02 - 0.76 * t) for t in np.linspace(0, 1, 30)]
    P += [(-0.04 - 0.075 * (1 - math.cos(a)), 0.15 - 0.075 * math.sin(a)) for a in np.linspace(0.1, 4.0, 26)]
    P = np.array(P)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    nu, nv = 640, 220
    t = np.linspace(0, s[-1], nu)
    y, z = np.interp(t, s, P[:, 0]), np.interp(t, s, P[:, 1])
    for _ in range(25):
        y[1:-1], z[1:-1] = (y[:-2] + 2 * y[1:-1] + y[2:]) / 4, (z[:-2] + 2 * z[1:-1] + z[2:]) / 4
    T = unit(np.stack([0 * y, np.gradient(y), np.gradient(z)], 1))
    N = np.cross([1.0, 0, 0], T)
    N = N * np.sign(N[nu // 2] @ [0, -1.0, 0])                                     # vảy quay ra trước
    v = np.linspace(-1, 1, nv)
    k1 = np.stack([t * 6, 0 * t, 0 * t], 1)
    m0, m1 = (W2 * (1 + 0.045 * np.sin(t * 17 + q) + 0.09 * (fbm(k1 + q, 1.6, 3) - 0.5)) for q in (0, 3))
    x = np.where(v[None] < 0, v[None] * m0[:, None], v[None] * m1[:, None])
    p, q = x / 0.036, t[:, None] / 0.031
    H = np.zeros((nu, nv))
    for o in (0, 0.5):
        a, b = (p + o) % 1 - 0.5, (q * 0.5 + o) % 1 - 0.5
        H = np.maximum(H, 1 - (np.abs(a) / 0.5) ** 1.7 - (np.abs(b) / 0.5) ** 1.7 + 0.15 * b)
    H = np.clip(H, 0, 1) ** 0.6
    X = np.stack([x, y[:, None] + 0 * x, z[:, None] + 0 * x], -1) + N[:, None] * (0.009 * H + 0.022 * np.sin(x * 11 + 1.2) * smooth(zt, zt - 0.3, z)[:, None])[..., None]
    av = np.abs(v)[None]
    C = col("#2f7646") + (col("#96b850") - col("#2f7646")) * smooth(0.35, 0.85, av)[..., None]
    zz = np.abs(((t[:, None] * 4.2) % 1) - 0.5) * 2
    m = smooth(0.2, 0.0, np.abs(zz - 0.2 - av * 0.9) - 0.1) * smooth(0.8, 0.6, av)
    C = C + (col("#123420") - C) * (m * 0.92)[..., None]
    C = C + (col("#ece0b0") - C) * smooth(0.88, 0.97, av)[..., None]
    C = C * (0.34 + 0.76 * H)[..., None] * (0.65 + 0.7 * fbm(X, 13, 3))[..., None]
    lat = np.cross(X[nu // 2 + 1, nv // 2] - X[nu // 2, nv // 2], X[nu // 2, nv // 2 + 1] - X[nu // 2, nv // 2]) @ N[nu // 2] < 0
    h, k = Hard(), Hard()
    Y = X - N[:, None] * 0.009
    CY = col("#ddcfa0") * (0.75 + 0.4 * fbm(Y, 9, 3))[..., None]
    h.grid(X[:, ::-1] if lat else X, C[:, ::-1] if lat else C)
    k.grid(Y if lat else Y[:, ::-1], CY if lat else CY[:, ::-1])
    h.mesh("skin", "Vay", rough=0.32, scale=90)
    k.mesh("skin", "MatTrong", rough=0.7)
    g = Hard()
    g.tube([(-0.36, 0, zt), (0, 0.003, zt + 0.004), (0.36, 0, zt - 0.003)], [0.024, 0.021, 0.024], "#5a4431", "#5a4431", seg=18, n=40)
    g.mesh("bark", "ThanhGo", scale=40)
    d = Hard()
    for s_ in (1, -1):
        quan(d, (s_ * 0.31, 0, zt), 0.028, 0.008, "#8c1f1a", n=3, R=rot(0, 90, 0))
        thung(d, [(s_ * 0.31, 0, zt + 0.025), (s_ * 0.16, 0, zt + 0.13), (0, 0, zt + 0.21)], 0.0085, "#8c1f1a", vong=14)
    d.ball((0, 0, zt + 0.21), 0.018, "#8c1f1a")
    d.mesh("cloth", "Day")


@vat("mai_linh_quy", "Mai Linh Quy", BDS, 55, "Hồ Quy (tinh anh)", nhin=(-35, 38),
     mo="Mảnh mai trên lưng Hồ Quy, vân sừng đếm được mấy trăm vòng. Làm khiên hay làm trận bàn đều quý.",
     mau=[("#4a4a34", "mai"), ("#8f7a44", "đỉnh tấm sừng"), ("#6f8a3c", "rêu"), ("#8a7d50", "mặt dưới")],
     chu_y=["Mỗi tấm sừng một chóp, vân tròn quanh chóp, rãnh sâu giữa các tấm.", "Cùng cách chia tấm với mai Hồ Quy, thu nhỏ."])
def mai_linh_quy():
    ctr = [(0, y) for y in (-0.74, -0.36, 0.04, 0.44, 0.8)] + [(s * x, y) for s in (1, -1) for x, y in ((0.4, -0.56), (0.46, -0.17), (0.46, 0.25), (0.38, 0.63))]
    nm = 26
    ctr = np.array(ctr + [(0.745 * math.sin(a), 0.03 + 0.97 * math.cos(a)) for a in (np.arange(nm) + 0.5) * math.tau / nm])
    nu, nv = 190, 340
    u, ph = np.linspace(0.004, 1, nu), np.linspace(0, math.tau, nv, endpoint=False)
    XY = np.stack([0.78 * u[:, None] * np.sin(ph), 0.03 + 1.02 * u[:, None] * np.cos(ph)], -1)
    d = np.linalg.norm(XY[:, :, None] - ctr[None, None], axis=-1)
    o, k = np.sort(d, -1), np.argmin(d, -1)
    e, big = o[..., 1] - o[..., 0], k < 13
    pk = np.where(big, 0.13, 0.05) * np.clip(1 - o[..., 0] / np.where(big, 0.24, 0.13), 0, 1) ** 1.25
    W3 = np.concatenate([XY, np.zeros((nu, nv, 1))], -1)
    ring = 0.005 * np.sin(o[..., 0] * 130) * smooth(0.02, 0.06, e)
    Z = 0.6 * (1 - u[:, None] ** 2.5) ** 0.75 + pk + ring + 0.03 * (smooth(0.0, 0.035, e) - 1) + 0.012 * (fbm(W3, 8, 4) - 0.5)
    fl = smooth(0.9, 1.0, u)[:, None]
    X = np.concatenate([XY * (1 + 0.05 * fl[..., None] * (1 + 0.5 * np.cos(ph * nm)[None, :, None])), Z[..., None] + 0.05], -1)
    C = col("#4a4a34") * np.random.default_rng(3).uniform(0.75, 1.25, len(ctr))[k][..., None]
    C = C + (col("#a08a4c") - C) * (np.clip(pk / 0.13, 0, 1) * 0.7)[..., None]
    C = C * (0.35 + 0.65 * smooth(0.0, 0.04, e))[..., None] * (0.82 + 0.22 * np.sin(o[..., 0] * 130))[..., None]
    mo = smooth(0.54, 0.7, fbm(W3 + [0, 0, 5], 3.2, 4)) * smooth(1.0, 0.6, u)[:, None]
    C = C + (col("#6f8a3c") * (0.5 + fbm(W3, 40, 2))[..., None] - C) * mo[..., None] * 0.9
    f = lambda v: v * 0.5
    m = Hard()
    m.grid(X[:, ::-1], C[:, ::-1], wrap=True)
    m.bien(f).mesh("stone", "Mai", scale=40)
    n = Hard()                                  # mặt dưới: lòng mai có sống
    r2 = np.linspace(1.0, 0.01, 40)[:, None]
    zz = 0.05 - 0.05 * np.sin(np.clip((1 - r2) * 9, 0, math.pi / 2)) + smooth(0.93, 0.8, r2) * 0.42 * (1 - r2 ** 2) ** 0.7
    Y = np.stack([0.78 * 1.05 * r2 * np.sin(ph), 0.03 + 1.02 * 1.05 * r2 * np.cos(ph), zz + 0 * ph - 0.02 * np.exp(-(0.78 * r2 * np.sin(ph) / 0.05) ** 2)], -1)
    w = smooth(0.9, 1.0, r2)[..., None]
    Y = Y * (1 - w) + X[-1][None] * w           # khớp mép răng cưa của mai
    n.grid(Y[:, ::-1], col("#8a7d50") * (0.6 + 0.7 * fbm(Y, 7, 3))[..., None][:, ::-1], wrap=True)
    n.bien(f).mesh("bone", "LongMai")


@vat("lien_tu", "Liên Tử", BDS, 14, "Hồ Quy, Hồ Linh Dược", nhin=(-20, 24),
     mo="Đài sen Hồ Linh Dược, hạt chắc và thanh. An thần, ổn định tâm cảnh trước khi phá cảnh.",
     mau=[("#7f9a4a", "đài sen"), ("#4e6a2c", "hạt"), ("#f0a8c0", "cánh sen"), ("#d8c070", "nhuỵ")],
     chu_y=["Đài ngửa về phía trước để thấy hạt.", "Hai hạt rời và một cánh sen nằm dưới chân."])
def lien_tu():
    g = np.random.default_rng(2)
    A = rot(38, 0, 0)
    c = np.array([0, 0.06, 0.60])
    f = lambda v: v @ A.T + c
    lo = [(0, 0)] + [(0.105 * math.cos(a), 0.105 * math.sin(a)) for a in np.arange(5) * math.tau / 5 + 0.3] + [(0.2 * math.cos(a), 0.2 * math.sin(a)) for a in np.arange(10) * math.tau / 10]
    lo = np.array(lo)
    h = Hard()
    nv = 260
    ph = np.linspace(0, math.tau, nv, endpoint=False)
    r = np.linspace(0.002, 0.262, 110)
    XY = np.stack([r[:, None] * np.cos(ph), r[:, None] * np.sin(ph)], -1)
    d = np.linalg.norm(XY[:, :, None] - lo, axis=-1).min(-1)
    z = 0.025 * (1 - (r[:, None] / 0.262) ** 2) - 0.045 * smooth(0.037, 0.03, d) + 0.007 * np.exp(-((d - 0.042) / 0.007) ** 2)
    X = np.concatenate([XY, z[..., None]], -1)
    C = col("#93ab58") * (0.7 + 0.5 * fbm(X, 16, 3))[..., None] * (1 - 0.7 * smooth(0.037, 0.03, d))[..., None]
    h.grid(X, C, wrap=True)
    pr = spline([(0.262, 0.0), (0.274, -0.018), (0.268, -0.045), (0.225, -0.13), (0.14, -0.24), (0.062, -0.31), (0.036, -0.34)], 60)
    k = 1 + 0.03 * np.cos(ph * 22)[None] * smooth(-0.0, -0.06, pr[:, 1])[:, None]
    X = np.stack([pr[:, :1] * k * np.cos(ph), pr[:, :1] * k * np.sin(ph), pr[:, 1:] + 0 * ph], -1)
    h.grid(X[:, ::-1], (mix(col("#8ba24e"), col("#5f7a34"), smooth(0, -0.3, pr[:, 1]))[:, None] * (0.7 + 0.5 * fbm(X, 11, 3))[..., None])[:, ::-1], wrap=True)
    h.tube([(0, 0, -0.33), (0, 0.0, -0.42), (0.0, -0.1, -0.56), (0.0, -0.18, -0.62)], [0.036, 0.03, 0.028, 0.029], "#6a8438", "#8ba24e", seg=20, n=30)
    h.bien(f).mesh("skin", "Dai", rough=0.55, scale=60)
    s = Hard()
    for x, y in lo:
        s.ball((x, y, 0.0), (0.027, 0.027, 0.034), "#5f7f34", seg=20, rings=14)
        s.ball((x, y, 0.034), 0.0065, "#2e2414", seg=10, rings=7)
    s.bien(f)
    for p in ((0.16, -0.27, 0.034), (0.25, -0.2, 0.034)):
        s.ball(p, (0.05, 0.036, 0.034), "#5f7f34", R=rot(0, 0, g.uniform(0, 180)), seg=26, rings=18)
        s.ball(np.array(p) + [-0.045, 0.01, 0.0], 0.008, "#2e2414", seg=10, rings=7)
    s.mesh("chitin", "Hat", rough=0.3)
    p = Hard()
    for a, L in ((2.6, 0.33), (4.0, 0.3), (0.3, 0.3), (1.5, 0.28)):        # cánh còn dính
        q = np.array([math.cos(a), math.sin(a), 0])
        p.blade(q * 0.05 + [0, 0, -0.31], q * 0.95 + [0, 0, 0.42], -(np.array([0, 0, 1.0]) - q * 0.4), L, 0.19, "#fbe4ec", "#ee8fb2", bend=0.3, camber=0.22, nu=18, nv=11, shape="petal")
    p.bien(f)
    p.blade((0.02, -0.32, 0.03), (-1, 0.12, 0.12), (0, 0, -1), 0.32, 0.18, "#fbe4ec", "#ee8fb2", bend=0.25, camber=0.22, nu=18, nv=11, shape="petal")
    p.mesh("leaf", "Canh")
    n = Hard()
    for i in range(46):
        a = i * 2.4
        q = np.array([math.cos(a), math.sin(a), 0])
        o = q * 0.065 + [0, 0, -0.3]
        n.tube([o, o + q * 0.1 + [0, 0, 0.03], o + q * 0.17 + [0, 0, 0.1]], [0.003] * 3, "#e8d8a0", seg=6, n=8)
        n.ball(o + q * 0.173 + [0, 0, 0.108], (0.006, 0.006, 0.012), "#e0b840", seg=8, rings=6)
    n.bien(f).mesh("skin", "Nhuy")


# ================================================================ Linh Thạch Khoáng Động
NGOC, NGOC2 = "#0a6a5c", "#4fe0c0"               # linh thạch: xanh ngọc như mạch linh thạch đang có trong game


@vat("linh_thach", "Linh Thạch Hạ Phẩm", LTK, 6, "Mạch linh thạch, Thạch Khôi, Tinh Thử", co=True, nhin=(-24, 20),
     mo="Đá chứa linh khí loãng. Tu sĩ dùng để trao đổi với nhau và bày trận.",
     mau=[("#0a6a5c", "lõi sâu"), ("#4fe0c0", "ngọn sáng"), ("#5a5a52", "đá mẹ")],
     chu_y=["Xanh ngọc như mạch linh thạch đang có trong game.", "Đơn vị tiền tệ: dáng đơn giản nhất, nhận ra được ở cỡ nhỏ nhất."])
def linh_thach():
    g = np.random.default_rng(4)
    h = Hard()
    for o, d, L, r in (((0, 0, 0.08), (0.12, -0.05, 1), 0.86, 0.17), ((-0.15, -0.03, 0.06), (-0.55, -0.25, 1), 0.5, 0.105), ((0.16, 0.0, 0.06), (0.62, -0.1, 1), 0.44, 0.095), ((0.05, -0.12, 0.05), (0.2, -0.8, 1), 0.33, 0.075), ((0.0, 0.12, 0.05), (-0.1, 0.8, 1), 0.38, 0.08)):
        h.crystal(o, d, L, r, NGOC, NGOC2, glow=0.05, glow2=0.35, spin=0.4 + r * 9)
    h.mesh("crystal", "Tinh", trans=0.35, rough=0.25, coat=0.1)
    k = Hard()
    for i in range(11):
        a = i * 2.4
        q = 0.05 + 0.17 * (i / 10) ** 0.7
        k.rock((math.cos(a) * q, math.sin(a) * q * 0.85, 0.045), (g.uniform(0.07, 0.12), g.uniform(0.07, 0.11), g.uniform(0.05, 0.085)), "#5f5f56", seed=i, cut=16, rough=0.5, res=1.0)
    k.mesh("stone", "DaMe", scale=16)


@vat("loi_khoi_loi", "Lõi Khôi Lỗi", LTK, 16, "Thạch Khôi", nhin=(-28, 18),
     mo="Trái tim đá của khôi lỗi canh mỏ, vòng đồng khắc trận văn vẫn quay chậm. Người thời cổ làm ra nó, nay không ai chế lại được.",
     mau=[("#6c6a66", "vỏ đá"), ("#7fe4ff", "lõi sáng"), ("#1478d8", "kẽ sáng"), ("#8a6a34", "vòng đồng")],
     chu_y=["Lõi cùng màu ánh sáng ở khớp Thạch Khôi.", "Hai vòng đồng lồng nhau là mảnh riêng, xoay được."])
def loi_khoi_loi():
    c = np.array([0, 0, 0.5])
    b = Soft(0.0065, 0.03)
    b.ball(c, 0.235, "#0a2a50")
    b.mesh("lava", name="Loi", c1="#06224a", c15="#1478d8", c2="#7fdcff", scale=13, power=1.7, width=0.07)
    k = Hard()
    D = unit(np.array([(1, 1, 1), (1, 1, -1), (1, -1, 1), (1, -1, -1), (-1, 1, 1), (-1, 1, -1), (-1, -1, 1), (-1, -1, -1), (0, 0, 1.5), (0, 0, -1.5)], float))
    for i, d in enumerate(D):                   # tám mảnh vỏ đá, chừa khe hở
        s = unit(np.cross(d, [0.1, 0.2, 1.0]))
        k.rock(c + d * 0.232, (0.145, 0.135, 0.06), "#77746c", R=np.stack([s, np.cross(d, s), d], 1), seed=20 + i, cut=16, rough=0.5, res=1.6)
    k.mesh("stone", "Vo", scale=14)
    for R0, T, seed in ((0.405, rot(72, 0, 14), 1), (0.475, rot(18, 24, 0), 2)):
        v, y = Hard(), Hard()
        n = 200
        ph = np.linspace(0, math.tau, n, endpoint=False)
        pr = np.array([(-0.012, -0.036), (-0.018, -0.03), (-0.018, 0.03), (-0.012, 0.036), (0.012, 0.036), (0.018, 0.03), (0.014, 0.024), (0.014, -0.024), (0.018, -0.03), (0.012, -0.036)])
        X = np.stack([np.stack([(R0 + a) * np.cos(ph), (R0 + a) * np.sin(ph), np.full(n, z)], -1) for a, z in np.vstack([pr, pr[:1]])])
        cc = np.repeat(np.array([col("#8a6a34") * (0.55 if 6 <= i <= 7 else 1.0) for i in range(11)])[:, None], n, 1)
        v.grid(X[::-1] @ T.T + c, cc[::-1], wrap=True)
        g = np.random.default_rng(seed)
        for i in range(22):                     # trận văn
            a0 = i * math.tau / 22
            q = lambda a, z: np.array([(R0 + 0.0155) * math.cos(a0 + a), (R0 + 0.0155) * math.sin(a0 + a), z]) @ T.T + c
            for s in ([((-0.05, -0.014), (0.05, -0.014)), ((0, -0.014), (0, 0.016))], [((-0.05, 0.014), (0.04, 0.014)), ((0.04, 0.014), (0.04, -0.016))], [((-0.045, 0.0), (0.045, 0.0)), ((-0.045, 0.016), (-0.045, -0.016))], [((-0.05, 0.014), (0.05, -0.014))])[g.integers(4)]:
                y.tube([q(*s[0]), q(*s[1])], [0.0032, 0.0032], "#5ad0ff", seg=6, n=4, glow=1.6)
        for i in range(4):
            a = i * math.pi / 2 + 0.4
            v.ball(np.array([R0 * math.cos(a), R0 * math.sin(a), 0]) @ T.T + c, (0.032, 0.032, 0.042), "#a07a3a", R=T, seg=20, rings=14)
        v.mesh("metal", "Vong", rough=0.3)
        y.mesh("glow", "TranVan")


@vat("quang_sat", "Quặng Sắt", LTK, 14, "Thạch Khôi, Bãi Khai Thác", nhin=(-28, 24),
     mo="Quặng sắt nâu lẫn tinh thể ánh kim. Nặng tay, nung bảy lần mới ra được một thỏi.",
     mau=[("#8a4818", "gỉ sắt"), ("#4a4440", "đá"), ("#a8a49c", "tinh thể ánh kim")],
     chu_y=["Tinh thể lập phương cạnh sắc, ánh kim, mọc thành ổ trong đá gỉ."])
def quang_sat():
    g = np.random.default_rng(11)
    b = Soft(0.007, 0.05)
    for p, r in (((0, 0, 0.3), (0.34, 0.27, 0.27)), ((-0.22, 0.02, 0.2), (0.22, 0.2, 0.19)), ((0.24, -0.02, 0.18), (0.2, 0.2, 0.17)), ((0.06, -0.1, 0.44), (0.18, 0.15, 0.14))):
        b.ball(p, r, "#6a4630")
    o1, o2 = np.array([-0.06, -0.27, 0.31]), np.array([0.2, -0.06, 0.5])
    b.ball(o1, (0.17, 0.09, 0.14), "#2a2220", k=0.04, op="sub", stain=0.05)

    def mat(P, N):                              # mặt vỡ phẳng của đá
        q = P * 6.5 + 0.4 * noise(P, 5)[:, None]
        r = 0
        for i in range(3):
            d = unit(np.random.default_rng(i + 3).normal(size=3))
            f = (q @ d) % 1
            r = r + 0.013 * np.minimum(f * 1.25, (1 - f) * 5)
        return r + 0.03 * (fbm(P, 9, 4) - 0.5) - 0.02

    def son(P, N, C):
        a = fbm(P, 5, 4, 2)
        c = mix(col("#3c3734"), col("#5e3018"), smooth(0.38, 0.62, a))
        c = mix(c, col("#8a4818"), smooth(0.58, 0.75, fbm(P, 9, 3, 6)) * 0.8)
        d = np.minimum(np.linalg.norm(P - o1, axis=1), np.linalg.norm(P - o2, axis=1))
        return mix(c, col("#241c1a"), smooth(0.17, 0.08, d) * 0.8)

    b.mesh("stone", son, mat, name="Da", scale=12)
    h = Hard()
    for o, n, m, r in ((o1 + [0, 0.06, 0], (0, -1, 0.15), 17, 0.12), (o2, (0.5, -0.35, 1), 12, 0.09)):
        n = unit(n)
        for i in range(m):
            q = g.normal(size=3) * r * 0.55
            q = q - n * (q @ n)
            s = g.uniform(0.026, 0.06) * (1.25 - 0.8 * np.linalg.norm(q) / r * 0.6)
            hop(h, o + q + n * s * 0.4, (s, s, s), "#b4aea2", R=rot(*(g.uniform(0, 90, 3))))
    phang(h.mesh("metal", "TinhThe", rough=0.2, metal=1.0, scale=40))
    v = Hard()                                  # mạch ánh kim trên mặt đá
    for i in range(26):
        d = unit(g.normal(size=3) * [1, 1, 0.7] + [0, -0.3, 0.3])
        hop(v, np.array([0, 0, 0.29]) + d * [0.322, 0.25, 0.25], (g.uniform(0.01, 0.02),) * 3, "#a8a49c", R=rot(*(g.uniform(0, 90, 3))))
    phang(v.mesh("metal", "HatKim", rough=0.2, metal=1.0, scale=40))


@vat("rang_chuot", "Răng Chuột", LTK, 5, "Tinh Thử", nhin=(-26, 12),
     mo="Răng cửa Tinh Thử, gặm linh thạch lâu năm nên men răng kết tinh. Mài thành mũi khắc trận văn thì không gì bằng.",
     mau=[("#c9781e", "men cam"), ("#f0dcae", "ngà răng"), ("#2a78b8", "tinh thể bám"), ("#a05a4a", "lợi khô")],
     chu_y=["Hai răng cong dài, đầu vát như lưỡi đục.", "Mặt trước men cam, mặt sau ngà trắng, đúng như răng chuột thật."])
def rang_chuot():
    g = np.random.default_rng(5)
    h = Hard()
    for s in (1, -1):
        a = np.linspace(0, 1, 90)
        t = -0.25 + a * 1.62                    # cung tròn trong mặt YZ, mở ra sau
        R = 0.52
        S = np.stack([np.full(90, s * 0.098) + s * 0.012 * np.sin(a * 3), 0.42 - R * np.cos(t - 0.42), 0.36 - R * np.sin(t - 0.42) + 0.12], 1)
        T = unit(np.gradient(S, axis=0))
        A = np.broadcast_to([1.0, 0, 0], S.shape)
        B = np.cross(T, A)                      # ra trước hoặc sau
        B = B * np.sign(B[40] @ [0, -1.0, 0])
        th = np.linspace(0, math.tau, 56, endpoint=False)
        cs, sn = np.cos(th), np.sin(th)
        sq = lambda v, p: np.sign(v) * np.abs(v) ** p
        w, d = 0.084, 0.098
        vat_ = smooth(0.80, 1.0, a)[:, None]    # vát mặt sau thành lưỡi đục
        off = sq(sn, 0.7)[None] * d
        off = np.maximum(off, -d + vat_ * 1.93 * d)
        X = S[:, None] + A[:, None] * (sq(cs, 0.7)[None] * w * (0.94 + 0.06 * a[:, None]))[..., None] + B[:, None] * off[..., None]
        X = X + B[:, None] * (0.004 * np.sin(cs * 9) * (sn > 0.3))[None, :, None]
        men = smooth(0.0, 0.35, sn)[None] * np.ones((90, 1))
        C = col("#e6d2a4") + (col("#c06a14") - col("#e6d2a4")) * men[..., None]
        C = C * (0.75 + 0.45 * fbm(X * [1, 1, 0.4], 16, 3))[..., None]
        C = C * (1 - 0.55 * smooth(0.05, 0.0, np.abs(fbm(X * [1.4, 1, 0.3], 13, 2, 4) - 0.5))[..., None] * 0.5)
        C = C + (col("#7a4a22") - C) * (smooth(0.22, 0.02, a)[:, None, None] * 0.75)
        lat = (np.cross(X[1, 0] - X[0, 0], X[0, 1] - X[0, 0]) @ (X[0, 0] - S[0])) < 0
        h.grid(X[:, ::-1] if lat else X, C[:, ::-1] if lat else C, wrap=True, cap=True)
    h.mesh("horn", "Rang", rough=0.2)
    top = h.V[0].reshape(-1, 3)[:56].mean(0) * [0, 1, 1]
    b = Soft(0.0058, 0.035)
    b.ball(top + [0, 0.0, -0.01], (0.2, 0.125, 0.085), "#8a4438")
    b.ball(top + [0.12, 0.02, 0.03], (0.075, 0.08, 0.06), "#8a4438", sym=True)
    b.mesh("wet", lambda P, N, C: C * (0.55 + 0.9 * fbm(P, 13, 4))[:, None], lambda P, N: 0.035 * (fbm(P, 13, 4) - 0.5), name="Loi", rough=0.5)
    c = Hard()
    cum_tinh_the(c, top + [0.1, -0.09, 0.06], (0.4, -0.7, 0.8), 8, 0.19, 0.032, g, glow=0.05, glow2=0.35)
    cum_tinh_the(c, top + [-0.13, -0.05, 0.05], (-0.8, -0.4, 0.8), 5, 0.13, 0.024, g, glow=0.05, glow2=0.35)
    c.mesh("crystal", "Tinh", trans=0.35, rough=0.25, coat=0.1)


@vat("canh_doi", "Cánh Dơi", LTK, 40, "Huyết Bức", nhin=(-16, 12),
     mo="Màng cánh Huyết Bức mỏng mà không rách, soi lên thấy mạch máu. Vẽ phù trên đó thì phù bay.",
     mau=[("#8c2022", "màng cánh"), ("#2a1414", "xương ngón"), ("#3a1518", "lông ở gốc"), ("#d8c8a8", "vuốt")],
     chu_y=["Một cánh xoè: ngón cái có vuốt, bốn ngón đỡ màng.", "Mép màng lõm giữa các ngón, vài chỗ rách nhỏ."])
def canh_doi():
    vai, khuyu, co = np.array([-0.42, 0, 0.42]), np.array([-0.2, 0.02, 0.62]), np.array([0.02, 0, 0.88])
    ngon = [[co, (0.24, 0.01, 0.93), (0.46, 0.02, 0.86), (0.6, 0.03, 0.7)], [co, (0.2, 0.02, 0.76), (0.36, 0.03, 0.56), (0.42, 0.035, 0.32)],
            [co, (0.09, 0.02, 0.62), (0.14, 0.03, 0.38), (0.12, 0.035, 0.12)], [co, (-0.05, 0.02, 0.58), (-0.1, 0.03, 0.34), (-0.17, 0.03, 0.1)]]
    h = Hard()
    for P, R in (([vai - [0.07, 0, 0.05], vai, (vai + khuyu) / 2 + [0, 0, 0.02], khuyu], [0.03, 0.036, 0.026, 0.032]), ([khuyu, (khuyu + co) / 2 + [-0.012, 0, 0.012], co], [0.03, 0.02, 0.026])):
        h.tube(P, R, "#2a1414", seg=16, n=30)
    for f in ngon:
        h.tube(f, [0.021, 0.015, 0.0115, 0.002], "#2a1414", "#4a1e1a", seg=12, n=50)
        for p in f[1:3]:
            h.ball(p, 0.0185, "#2a1414", seg=14, rings=10)
    h.ball(co, 0.034, "#2a1414")
    h.ball(khuyu, 0.036, "#2a1414")
    h.mesh("skin", "Xuong", rough=0.5)
    t = Hard()
    t.tube([co + [0, 0, 0.01], co + [-0.02, -0.02, 0.08], co + [0.02, -0.05, 0.13]], [0.02, 0.016, 0.013], "#2a1414", seg=12, n=14)
    t.tube([co + [0.02, -0.05, 0.125], co + [0.07, -0.08, 0.14], co + [0.1, -0.1, 0.09]], [0.016, 0.011, 0.0006], "#8a7458", "#e8dcc0", seg=12, n=20)
    t.mesh("horn", "Vuot", rough=0.25)
    m = Hard()
    k = dict(c1="#3a0c0e", c2="#a02624", nu=110, nv=70, nrm=(0, 1, 0))
    mang(m, ngon[0], ngon[1], 0.14, 0.035, **k)
    mang(m, ngon[1], ngon[2], 0.17, 0.035, **k)
    mang(m, ngon[2], ngon[3], 0.18, 0.035, **k)
    mang(m, [khuyu, khuyu + [0.08, 0, 0.09], co - [0.02, 0, 0.02], (-0.05, 0.02, 0.58), (-0.17, 0.03, 0.1)][2:], [co - [0.03, 0, 0.03], khuyu, (-0.27, 0.02, 0.36), (-0.36, 0.02, 0.16)], 0.13, 0.03, **k)
    mang(m, [khuyu, (-0.27, 0.02, 0.36), (-0.36, 0.02, 0.16)], [khuyu, vai, (-0.46, 0.01, 0.32), (-0.49, 0.01, 0.2)], 0.08, 0.015, **k)
    m.mesh("membrane", "Mang")
    b = Soft(0.0065, 0.03)
    b.ball(vai - [0.075, 0, 0.06], (0.075, 0.042, 0.05), "#3a1518", R=rot(0, -40, 0))
    b.tube([vai - [0.05, 0, 0.04], vai + [0.05, 0.005, 0.05]], [0.045, 0.03], "#3a1518")
    p = b.mesh("under", name="Goc")
    fur(p, 14000, lambda P, N: 0.036, lambda P: np.array([0.7, 0, 0.5]), lift=0.5, radius=0.0014, clump=0.018, color=None)


@vat("huyet_chau", "Huyết Châu", LTK, 4, "Huyết Bức", nhin=(-20, 14),
     mo="Máu tinh đọng thành châu trong dạ Huyết Bức, không đông, không khô. Pha vào đan thì đan đỏ lên.",
     mau=[("#5a0410", "lòng châu"), ("#d01c28", "ánh đỏ"), ("#ff6a5a", "chỗ sáng")],
     chu_y=["Hình giọt máu, có bốn giọt nhỏ lơ lửng quanh: khác yêu đan và huyết tinh.", "Bề mặt ướt, trong một phần."])
def huyet_chau():
    o = dict(c2="#a80c18", power=0.07, rough=0.05, coat=1.0, sss=0.12)
    h = Hard()
    tien(h, [(0.001, 0.0), (0.13, 0.03), (0.25, 0.13), (0.295, 0.27), (0.265, 0.42), (0.175, 0.57), (0.085, 0.7), (0.03, 0.82), (0.001, 0.92)],
         lambda r, z, ph: mix(col("#2c0106"), col("#8e0713"), smooth(0.0, 0.75, z + 0.5 * (fbm(np.stack([r * np.cos(ph), r * np.sin(ph), z], -1), 5, 3) - 0.5)).ravel()).reshape(r.shape + (3,)), n=130, seg=130)
    h.mesh("ngoc", "Chau", scale=5, **o)
    k = Hard()
    for p, r, d in (((0.36, -0.12, 0.52), 0.07, 1.8), ((-0.33, -0.16, 0.66), 0.052, 1.7), ((-0.37, 0.06, 0.28), 0.036, 1.5), ((0.31, 0.1, 0.2), 0.03, 1.5)):
        giot(k, p, r, "#5a040c", dai=d)
    k.mesh("ngoc", "Giot", scale=12, **o)


# ================================================================ Huyền Tinh Sơn Mạch
TIM, TIM2 = "#34108a", "#9a68f0"


@vat("huyen_tinh", "Huyền Tinh", HTS, 12, "Điểm hái ở Huyền Tinh Sơn Mạch, Tuyết Viên, Băng Linh", nhin=(-26, 20),
     mo="Tinh thạch tím lớn lên trong lòng băng, chạm vào thấy lạnh thấu xương. Nguyên liệu của pháp khí hàn hệ.",
     mau=[("#34108a", "gốc"), ("#9a68f0", "ngọn"), ("#3a3e4c", "đá đen"), ("#eef4fa", "tuyết")],
     chu_y=["Cụm nhiều ngọn toả quạt, to nhỏ không đều, chân phủ tuyết.", "Khác linh thạch: tím, nhọn và nhiều ngọn hơn."])
def huyen_tinh():
    g = np.random.default_rng(21)
    h = Hard()
    for i in range(19):
        a = i * 2.4
        q = (i / 18) ** 0.6
        d = np.array([math.cos(a) * q * 0.95, math.sin(a) * q * 0.7, 1.0])
        h.crystal((math.cos(a) * q * 0.17, math.sin(a) * q * 0.13, 0.08), d, (0.88 - 0.5 * q) * g.uniform(0.82, 1.1), (0.088 - 0.035 * q) * g.uniform(0.85, 1.15), TIM, TIM2, sides=6, glow=0.04, glow2=0.3)
    h.mesh("crystal", "Tinh", trans=0.4, rough=0.25, coat=0.1)
    k = Hard()
    for i in range(13):
        a = i * 2.4 + 1
        q = 0.08 + 0.24 * (i / 12) ** 0.6
        k.rock((math.cos(a) * q, math.sin(a) * q * 0.8, 0.05), (g.uniform(0.08, 0.13), g.uniform(0.08, 0.12), g.uniform(0.055, 0.1)), "#3a3e4c", seed=40 + i, cut=16, rough=0.5, res=1.0)
    k.mesh("stone", "Da", scale=16)
    b = Soft(0.0075, 0.05)
    for i in range(11):
        a = i * 2.4 + 0.4
        q = 0.12 + 0.17 * (i / 10)
        b.ball((math.cos(a) * q, math.sin(a) * q * 0.8, 0.115 - 0.12 * q), (g.uniform(0.05, 0.1), g.uniform(0.05, 0.09), 0.03), "#e8f0f8")
    b.mesh("skin", None, lambda P, N: 0.012 * (fbm(P, 18, 3) - 0.5), name="Tuyet", rough=0.75, scale=120)


@vat("tuyet_lien", "Tuyết Liên", HTS, 18, "Điểm hái trên đỉnh Huyền Tinh Sơn Mạch", nhin=(-18, 34),
     mo="Hoa sen mọc trong tuyết, trăm năm nở một lần, nở ba ngày rồi tàn. Người hái thường không về.",
     mau=[("#f4f8fb", "cánh hoa"), ("#b8d8ea", "chân cánh"), ("#e8c860", "nhuỵ"), ("#5f8a78", "lá phủ sương")],
     chu_y=["Ba lớp cánh khum, lớp ngoài mở rộng, lớp trong ôm nhuỵ.", "Lá dày phủ sương ở dưới, có giọt băng đọng."])
def tuyet_lien():
    g = np.random.default_rng(9)
    h = Hard()
    for lop, (n, L, W, e, z, r) in enumerate(((9, 0.46, 0.25, 0.32, 0.2, 0.05), (9, 0.42, 0.235, 0.72, 0.215, 0.045), (8, 0.35, 0.2, 1.05, 0.23, 0.04), (6, 0.27, 0.15, 1.3, 0.24, 0.03))):
        for i in range(n):
            a = i * math.tau / n + lop * 0.35 + g.normal() * 0.04
            q = np.array([math.cos(a), math.sin(a), 0])
            ee = e + g.normal() * 0.05
            d = q * math.cos(ee) + np.array([0, 0, math.sin(ee)])
            trong = -q * math.sin(ee) + np.array([0, 0, math.cos(ee)])
            c = g.uniform(0.94, 1.0)
            h.blade(q * r + [0, 0, z], d, -trong, L * g.uniform(0.93, 1.06), W, col("#a4cbe0") * c, col("#fbfdff") * c, bend=0.24, camber=0.24, nu=22, nv=13, shape="petal", glow=0.14)
    h.mesh("leaf", "Canh")
    s = Hard()
    for i in range(70):
        a = i * 2.4
        q = (i / 69) ** 0.5
        o = np.array([math.cos(a) * q * 0.055, math.sin(a) * q * 0.055, 0.24])
        t = o + np.array([math.cos(a) * q * 0.07, math.sin(a) * q * 0.07, 0.15 - 0.04 * q])
        s.tube([o, t], [0.0028, 0.0028], "#e0d490", seg=6, n=4)
        s.ball(t, (0.0072, 0.0072, 0.011), "#e8b830", seg=8, rings=6, glow=0.15)
    s.mesh("skin", "Nhuy")
    l, v = Hard(), Hard()
    for i in range(9):
        a = i * math.tau / 9 + 0.2
        q = np.array([math.cos(a), math.sin(a), 0])
        la_vien(l, v, q * 0.04 + [0, 0, 0.17], q + [0, 0, 0.12 if i % 2 else -0.1], [0, 0, 1.0], 0.5 if i % 2 else 0.44, 0.17, "#4a7a68", "#a8c8bc", bend=0.25, camber=0.15, sang="#eaf6fc", glow=0.05, rang=0.05, gan="#dcecec")
    l.mesh("leaf", "La")
    v.mesh("skin", "Suong", rough=0.4)
    c = Hard()
    c.tube([(0, 0, 0.21), (0.01, 0, 0.1), (0.0, 0.0, 0.0)], [0.055, 0.032, 0.026], "#6a8a70", "#8a7a5a", seg=18, n=20)
    c.mesh("skin", "Cuong")
    d = Hard()
    for i in range(22):
        a, r = g.random() * math.tau, g.uniform(0.18, 0.42)
        d.ball((math.cos(a) * r, math.sin(a) * r, 0.24 + 0.32 * r + g.uniform(0, 0.02)), g.uniform(0.006, 0.013), "#d8f0ff", seg=14, rings=10)
    d.mesh("crystal", "Bang", trans=0.5, rough=0.25, coat=0.1)


@vat("long_tuyet_vien", "Lông Tuyết Viên", HTS, 28, "Tuyết Viên", nhin=(-24, 12),
     mo="Lọn lông Tuyết Viên dày và dài, tuyết bám không tan. Áo lót thứ này thì ngủ trên băng cũng ấm.",
     mau=[("#eef0ee", "lông"), ("#a9b8c4", "gốc lông"), ("#7a5a3a", "dây da"), ("#a8d8f4", "băng bám")],
     chu_y=["Dài gấp ba lông thỏ, uốn cong, ngọn chụm thành lọn.", "Vài mảnh băng dính ở ngọn."])
def long_tuyet_vien():
    def C(u, k):
        return (col("#7f93a4") + (col("#f6f8f7") - col("#7f93a4")) * smooth(0.05, 0.6, u)[..., None]) * k[:, None, None]
    bui_long(34000, 1.18, 0.085, 0.052, 0.16, 0.15, C, seed=5, day=0.0027, cong=(0.42, -0.06, -0.18), chum=22, loan=0.08, mu=0.5, sang=0.1, pts=18, tum=0.8)
    d = Hard()
    quan(d, (0, 0, 0.16), 0.066, 0.0125, "#7a5a3a", n=5)
    d.tube([(0.03, -0.07, 0.17), (0.09, -0.11, 0.1), (0.1, -0.13, 0.01)], [0.011] * 3, "#7a5a3a", seg=10, n=16)
    d.tube([(-0.01, -0.075, 0.15), (-0.03, -0.12, 0.07), (0.0, -0.13, 0.0)], [0.011] * 3, "#7a5a3a", seg=10, n=16)
    d.mesh("cloth", "Day")
    g = np.random.default_rng(3)
    c = Hard()
    for p in ((0.24, -0.13, 0.7), (0.14, -0.14, 0.6), (0.36, -0.1, 0.8), (0.03, -0.12, 0.45)):
        for _ in range(4):
            c.crystal(np.array(p) + g.normal(size=3) * 0.018, g.normal(size=3) + [0.3, -0.6, 0.2], g.uniform(0.04, 0.09), g.uniform(0.009, 0.017), "#7fb8e0", "#e4f6ff", glow=0.02, glow2=0.12)
    c.mesh("crystal", "Bang", trans=0.5, rough=0.25, coat=0.1)


@vat("phong_vu", "Phong Vũ", HTS, 45, "Phong Ưng", nhin=(-14, 10),
     mo="Lông cánh Phong Ưng, buông tay là tự bay ngược gió. Khắc trận Khinh Thân lên đó thì người cũng nhẹ theo.",
     mau=[("#2c2a30", "phiến lông"), ("#d9c9a8", "vằn, tơ gốc"), ("#5fc4c0", "ngọn gió"), ("#e8dcc0", "ống lông")],
     chu_y=["Hai bên phiến lông rộng hẹp khác nhau, có vài chỗ tách.", "Ngọn xanh gió hơi sáng, như lông cánh Phong Ưng."])
def phong_vu():
    g = np.random.default_rng(14)
    S = spline([(-0.2, 0, 0.0), (-0.12, 0, 0.2), (-0.03, 0.0, 0.5), (0.1, 0, 0.82), (0.3, 0, 1.12)], 200)
    T = unit(np.gradient(S, axis=0))
    A = np.stack([T[:, 2], 0 * T[:, 0], -T[:, 0]], 1)
    t = np.linspace(0, 1, 201)
    h = Hard()
    h.tube(S[::8], np.interp(t[::8], [0, 0.12, 0.6, 1], [0.0135, 0.016, 0.009, 0.0008]), "#efe4c8", "#6a6260", seg=14, n=90, flat=((0, 1, 0), 0.75))
    h.mesh("horn", "Ong", rough=0.3)

    def rong(u, s):
        w = (0.075 if s > 0 else 0.15) * smooth(0.13, 0.3, u) * np.clip((1.02 - u) / 0.3, 0, 1) ** 0.55
        return w * (1.0 - 0.25 * smooth(0.55, 0.62, u) * (s > 0))

    X, C, G = [], [], []
    for s in (1, -1):
        n = 2600
        u = np.linspace(0.13, 0.995, n)
        i = np.clip((u * 200).astype(int), 0, 200)
        nh = np.floor(u * 46 + 0.6 * np.sin(u * 31)).astype(int)          # nhóm sợi dính nhau, giữa các nhóm hở nhẹ
        lech = g.normal(size=80)[nh] * 0.022 + (np.abs(((u * 46 + 0.6 * np.sin(u * 31)) % 1) - 0.5) - 0.25) * 0.02
        for tach in ((0.42, 0.035) if s < 0 else (0.63, 0.03), (0.74, 0.03) if s < 0 else (0.35, 0.02)):
            lech = lech + 0.16 * np.sign(u - tach[0]) * np.exp(-np.abs(u - tach[0]) / tach[1])
        ang = 0.95 - 0.5 * u + lech                                     # góc sợi so với ống lông
        d = T[i] * np.cos(ang)[:, None] + A[i] * s * np.sin(ang)[:, None]
        w = rong(u, s) / np.maximum(np.sin(ang), 0.3) * g.uniform(0.96, 1.02, n)
        q = np.linspace(0, 1, 8)
        x = S[i][:, None] + d[:, None] * (w[:, None] * q)[..., None] + T[i][:, None] * (0.22 * w[:, None] * q ** 2)[..., None] + np.array([0, 1.0, 0]) * (0.2 * w[:, None] * q ** 1.6 + g.normal(size=(n, 1)) * 0.0008)[..., None]
        van = smooth(0.35, 0.65, np.sin(u[:, None] * 62 - q * 2.5) * 0.5 + 0.5) * smooth(0.72, 0.5, u)[:, None] * (0.8 if s < 0 else 0.35)
        c = col("#26242b") + (col("#c9b48c") - col("#26242b")) * (van * 0.75)[..., None]
        ng = np.clip(smooth(0.62, 0.95, u)[:, None] + 0.35 * q * smooth(0.5, 0.9, u)[:, None], 0, 1)
        c = c + (col("#3fb0ac") - c) * ng[..., None]
        X.append(x)
        C.append(c * g.uniform(0.82, 1.15, (n, 1, 1)))
        G.append(ng * 0.22)
    soi(np.vstack(X), 0.0017 * np.linspace(1, 0.55, 8), np.vstack(C), np.vstack(G), name="Phien")
    n = 900                                     # tơ mịn ở gốc
    u = g.uniform(0.08, 0.24, n)
    i = (u * 200).astype(int)
    q = np.linspace(0, 1, 9)
    d = unit(A[i] * g.choice([-1, 1], n)[:, None] + T[i] * 0.3 + g.normal(size=(n, 3)) * 0.35)
    x = S[i][:, None] + d[:, None] * (0.11 * g.uniform(0.5, 1.1, n)[:, None] * q)[..., None] + (np.sin(q[None] * 9 + g.random((n, 1)) * 6) * 0.012 * q)[..., None] * g.normal(size=(n, 1, 3))
    soi(x, 0.0009, "#e6dcc4", name="ToMin")


@vat("vuot_ung", "Vuốt Ưng", HTS, 11, "Phong Ưng", nhin=(-14, 14),
     mo="Vuốt sau của Phong Ưng, to nhất và cong nhất, kẹp gãy được xương trâu. Còn dính nguyên khớp ngón.",
     mau=[("#1c1a1e", "vuốt"), ("#c89a3c", "vảy ngón"), ("#4a3010", "kẽ vảy"), ("#d9c9a8", "lông tơ")],
     chu_y=["Vuốt đen bóng, cong gần nửa vòng tròn, mặt dưới có rãnh.", "Khớp ngón có vảy ngang phía trên, đệm sần phía dưới."])
def vuot_ung():
    b = Soft(0.0056, 0.04)
    P = [(0.27, 0, 0.70), (0.16, 0, 0.735), (0.04, 0, 0.735), (-0.09, 0, 0.67)]
    b.tube(P, [0.082, 0.09, 0.095, 0.1], "#d09a24", n=30)
    b.ball((-0.13, 0, 0.66), (0.1, 0.115, 0.115), "#d09a24")
    S = spline(P, 60)
    s = np.linspace(0, 0.4, 61)

    def vay(Q):
        k = np.linalg.norm(Q[:, None, [0, 2]] - S[None][:, :, [0, 2]], axis=-1).argmin(1)
        t = s[k]
        tren = Q[:, 2] - S[k, 2]
        f = (t / 0.052) % 1
        v = np.minimum(f * 8, (1 - f) * 2.2)
        return np.clip(v, 0, 1), smooth(-0.02, 0.03, tren), fbm(Q, 34, 2)

    def son(Q, N, C):
        v, tr, n = vay(Q)
        c = mix(col("#2e1e0a"), col("#b08a34"), 0.05 + 0.95 * v)
        c2 = mix(col("#7a6230"), col("#a08444"), smooth(0.4, 0.6, n))
        c = c * tr[:, None] + c2 * (1 - tr)[:, None]
        return mix(c, col("#4a1410"), smooth(0.25, 0.32, Q[:, 0]) * 0.9)

    b.mesh("skin", son, lambda Q, N: (lambda v, tr, n: 0.008 * v * tr + 0.007 * (n - 0.5) * (1 - tr))(*vay(Q)), name="Ngon", rough=0.38, scale=80)
    h = Hard()
    P = spline([(-0.12, 0, 0.67), (-0.27, 0, 0.66), (-0.42, 0, 0.54), (-0.47, 0, 0.34), (-0.4, 0, 0.14), (-0.26, 0, 0.02)], 110)
    r = spline([0.098, 0.098, 0.08, 0.056, 0.03, 0.0008], 110)[:, 0]
    T = unit(np.gradient(P, axis=0))
    B = np.stack([T[:, 2], 0 * T[:, 0], -T[:, 0]], 1)
    th = np.linspace(0, math.tau, 44, endpoint=False)
    trong = np.sign(B[60] @ (np.array([-0.2, 0, 0.35]) - P[60]))
    k = 1 - 0.3 * np.exp(-((np.cos(th) - 1) / 0.25) ** 2)                  # rãnh mặt trong
    X = P[:, None] + (np.cos(th)[None, :, None] * B[:, None] * trong * k[None, :, None] + 0.72 * np.sin(th)[None, :, None] * np.array([0, 1.0, 0])) * r[:, None, None]
    u = np.linspace(0, 1, 111)
    C = mix(col("#3a3230"), col("#100e12"), smooth(0, 0.3, u))[:, None] * (0.8 + 0.4 * fbm(X * [1, 1, 1], 20, 3))[..., None]
    lat = np.cross(X[1, 0] - X[0, 0], X[0, 1] - X[0, 0]) @ (X[0, 0] - P[0]) < 0
    h.grid(X[:, ::-1] if lat else X, C[:, ::-1] if lat else C, wrap=True, cap=True)
    h.mesh("horn", "Vuot", rough=0.16)
    x = Hard()
    x.ball((0.335, 0, 0.675), (0.05, 0.052, 0.052), "#d8cdb4", seg=26, rings=18)
    x.mesh("bone", "XuongKhop")
    g = np.random.default_rng(4)
    n = 5200
    a = g.random(n) * math.tau
    o = np.stack([g.uniform(0.17, 0.29, n), 0 * a, 0 * a], 1)
    o = o + np.stack([0 * a, np.cos(a) * 0.086, 0.73 - (o[:, 0] - 0.17) * 0.32 + np.sin(a) * 0.086], 1)
    e = np.stack([-0.75 + 0 * a, np.cos(a) * 0.55, np.sin(a) * 0.55 + 0.1], 1) + g.normal(size=(n, 3)) * 0.22
    q = np.linspace(0, 1, 7)
    X = o[:, None] + unit(e)[:, None] * (g.uniform(0.07, 0.17, n)[:, None] * q)[..., None] + np.array([0, 0, -1.0]) * (0.03 * q ** 2)[None, :, None]
    soi(X, 0.0014 * (1 - 0.7 * q), (col("#a08a62") + (col("#ece0c4") - col("#a08a62")) * q[:, None])[None] * g.uniform(0.75, 1.1, (n, 1, 1)), name="LongTo")


@vat("bang_phach", "Băng Phách", HTS, 10, "Băng Linh", nhin=(-24, 16),
     mo="Hồn băng của Băng Linh, lõi tím đập chậm như ngủ. Để trong tay áo cả năm cũng không tan.",
     mau=[("#7fb8e0", "băng"), ("#d6eefc", "băng sáng"), ("#8f5ae0", "lõi huyền tinh"), ("#33598f", "băng sâu")],
     chu_y=["Khối băng hai đầu nhọn, thấy lõi tím bên trong.", "Sáu mảnh băng lơ lửng quanh hông, xoay chậm được."])
def bang_phach():
    c = np.array([0, 0, 0.55])
    l = Hard()
    l.crystal(c - [0, 0, 0.01], (0, 0, 1), 0.2, 0.05, "#7a30e0", "#c49aff", glow=1.1, glow2=1.5, spin=0.3)
    l.crystal(c + [0, 0, 0.01], (0, 0, -1), 0.17, 0.05, "#7a30e0", "#c49aff", glow=1.1, glow2=1.5, spin=0.3)
    l.mesh("crystal", "Loi", trans=0.1, rough=0.25, coat=0.1)
    h = Hard()
    lop = [(0.0, 0.5, 0), (0.115, 0.27, 0.0), (0.185, 0.07, 0.52), (0.17, -0.12, 0.0), (0.08, -0.33, 0.52), (0.0, -0.52, 0)]
    V = []
    n = 6
    for r, z, s in lop:
        V.append([c + [r * math.cos(s + k * math.tau / n), r * 0.92 * math.sin(s + k * math.tau / n), z] for k in range(n)])
    g = np.random.default_rng(2)
    for i in range(5):
        for k in range(n):
            a, b, d, e = V[i][k], V[i][(k + 1) % n], V[i + 1][k], V[i + 1][(k + 1) % n]
            for f in ([a, b, d], [b, e, d]) if i % 2 else ([a, b, e], [a, e, d]):
                f = np.array(f)
                if np.linalg.norm(np.cross(f[1] - f[0], f[2] - f[0])) < 1e-6:
                    continue
                if np.cross(f[1] - f[0], f[2] - f[0]) @ (f.mean(0) - c) < 0:
                    f = f[::-1]
                h.raw(f, [(0, 1, 2)], np.clip(mix(col("#5f9fd4"), col("#d6eefc"), np.array([g.random()]))[0], 0, 1), 0.03)
    h.mesh("crystal", "Bang", trans=0.86)
    m = Hard()
    for i in range(6):
        a = i * math.tau / 6 + 0.3
        p = c + [math.cos(a) * 0.36, math.sin(a) * 0.36, 0.07 * math.sin(i * 2.1)]
        d = np.array([-math.sin(a) * 0.4, math.cos(a) * 0.4, 1.0])
        for s in (1, -1):
            m.crystal(p - d * s * 0.03, d * s, 0.13 + 0.03 * (i % 2), 0.03, "#4f8fc8", "#e4f6ff", sides=5, glow=0.03, glow2=0.15, spin=i)
    m.mesh("crystal", "ManhBang", trans=0.4, rough=0.25, coat=0.1)
    s = Hard()
    for i in range(46):
        a, r = g.random() * math.tau, g.uniform(0.22, 0.46)
        s.ball(c + [math.cos(a) * r, math.sin(a) * r, g.normal() * 0.13], g.uniform(0.0025, 0.007), "#cfeaff", seg=8, rings=6, glow=0.5)
    s.mesh("glow", "BuiBang")


# ================================================================ Huyết Thú Nguyên
HUYET, HUYET2 = "#4a0612", "#d83a48"


def da_do(k, g, n, r, seed, mau="#7a3a24", dep=0.8, cao=0.08):
    """Chân đá sa thạch đỏ dưới cụm tinh thể."""
    for i in range(n):
        a = i * 2.4 + 1
        q = r * (0.25 + 0.75 * (i / max(n - 1, 1)) ** 0.6)
        k.rock((math.cos(a) * q, math.sin(a) * q * dep, 0.05), (g.uniform(0.09, 0.14), g.uniform(0.08, 0.12), g.uniform(0.6, 1.1) * cao), mau, seed=seed + i, cut=17, rough=0.5, res=1.0)


@vat("huyet_tinh", "Huyết Tinh", HTN, 7, "Sa Hạt, Cốt Lang", nhin=(-26, 20),
     mo="Máu thú thấm vào cát ngàn năm kết thành tinh thể. Cầm lâu thấy tim đập nhanh hơn.",
     mau=[("#4a0612", "gốc"), ("#d83a48", "ngọn"), ("#7a3a24", "sa thạch đỏ")],
     chu_y=["Cụm thấp, nhiều gai nhọn ngả về một phía như bị gió thổi."])
def huyet_tinh():
    g = np.random.default_rng(31)
    h = Hard()
    for i in range(15):
        a = i * 2.4
        q = (i / 14) ** 0.6
        d = np.array([math.cos(a) * q * 0.9 + 0.35, math.sin(a) * q * 0.6 - 0.1, 0.8])
        h.crystal((math.cos(a) * q * 0.24 - 0.05, math.sin(a) * q * 0.15, 0.07), d, (0.62 - 0.32 * q) * g.uniform(0.8, 1.15), (0.082 - 0.03 * q) * g.uniform(0.85, 1.15), HUYET, HUYET2, sides=5, glow=0.03, glow2=0.22)
    h.mesh("crystal", "Tinh", trans=0.3, rough=0.25, coat=0.1)
    k = Hard()
    da_do(k, g, 12, 0.3, 50)
    k.mesh("stone", "Da", scale=16)


@vat("huyet_tinh_lon", "Huyết Tinh Lớn", HTN, 18, "Huyết Thú (tinh anh)", nhin=(-26, 18),
     mo="Khối huyết tinh nguyên vẹn, trong lòng có một vệt sáng chảy như mạch máu. Trúc Cơ dùng để tôi thân thể.",
     mau=[("#4a0612", "gốc"), ("#d83a48", "thân"), ("#ff8a4a", "mạch sáng"), ("#6a3a28", "sa thạch")],
     chu_y=["Một ngọn chính to đùng, mạch sáng chạy dọc bên trong.", "To gấp hơn hai lần huyết tinh thường."])
def huyet_tinh_lon():
    g = np.random.default_rng(33)
    h = Hard()
    h.crystal((0, 0, 0.05), (0.1, -0.03, 1), 1.0, 0.2, HUYET, HUYET2, sides=7, glow=0.03, glow2=0.2, spin=0.5)
    for i in range(12):
        a = i * 2.4
        q = 0.45 + 0.55 * (i / 11)
        h.crystal((math.cos(a) * 0.19 * q, math.sin(a) * 0.16 * q, 0.07), (math.cos(a) * q, math.sin(a) * q * 0.8, 1), (0.64 - 0.3 * q) * g.uniform(0.85, 1.2), 0.095 - 0.045 * q, HUYET, HUYET2, sides=6, glow=0.03, glow2=0.22)
    h.mesh("crystal", "Tinh", trans=0.3, rough=0.25, coat=0.1)
    v = Hard()                                  # mạch sáng nổi trên mặt ngọn chính
    for k in range(5):
        a = k * math.tau / 5 + 0.3
        P = []
        for t in np.linspace(0, 1, 9):
            a += g.normal() * 0.13
            r = 0.2 * np.interp(t, [0, 0.16, 0.7, 1], [0.9, 1.0, 0.86, 0.1]) * 0.955
            P.append(np.array([0.1 * t + math.cos(a) * r, -0.03 * t + math.sin(a) * r, 0.12 + 0.86 * t]))
        v.tube(P, [0.002] + [0.0075] * 6 + [0.004, 0.0006], "#ff5a2a", "#ff9a4a", seg=8, n=50, glow=0.9)
    v.mesh("glow", "Mach")
    k = Hard()
    da_do(k, g, 13, 0.31, 80, mau="#6a3a28")
    k.mesh("stone", "Da", scale=16)


@vat("thu_cot", "Thú Cốt", HTN, 40, "Điểm hái ở Huyết Thú Nguyên, Cốt Lang", nhin=(-18, 14),
     mo="Xương thú cổ phơi giữa sa nguyên, gõ nghe như ngọc. Nghiền thành bột hoặc đẽo làm chuôi binh khí.",
     mau=[("#cbbd9c", "xương"), ("#7a6546", "xương cũ"), ("#d8101c", "tuỷ còn sáng"), ("#4a2a20", "gân khô")],
     chu_y=["Hai xương ống bắt chéo, một chiếc gãy lộ tuỷ còn ánh huyết hoả.", "Có vết răng và vết nứt dọc."])
def thu_cot():
    g = np.random.default_rng(6)

    def son(P, N, C):
        c = mix(col("#b8a47a"), col("#5e4828"), smooth(0.4, 0.66, fbm(P, 5, 4)) * 0.85)
        n = smooth(0.012, 0.0, np.abs(fbm(P * [1, 1, 0.6], 8, 2, 5) - 0.5)) * smooth(0.3, 0.5, noise(P, 4, 2))
        return mix(c * (0.75 + 0.45 * fbm(P, 24, 3))[:, None], col("#2a1c12"), n * 0.8)

    a = Soft(0.0062, 0.05)
    xg(a, (-0.36, -0.08, 0.1), (0.34, -0.06, 0.9), 0.058, "#cbbd9c", 1.6, 1.55, ben=(0.75, 0, -0.66))
    for i in range(4):                          # vết răng
        a.ball(np.array([-0.05, -0.145, 0.44]) + np.array([0.66, 0, 0.75]) * 0.055 * i, (0.013, 0.016, 0.02), "#4a3422", k=0.006, op="sub", stain=0.008)
    a.mesh("bone", son, lambda P, N: 0.006 * (fbm(P, 20, 3) - 0.5), name="XuongNguyen")
    b = Soft(0.0062, 0.05)
    p, q = np.array([0.38, 0.075, 0.1]), np.array([-0.22, 0.075, 0.8])
    xg(b, p, q, 0.06, "#cbbd9c", 1.6, 0, ben=(0.7, 0, 0.7))
    t = unit(q - p)
    for i in range(9):                          # đầu gãy lởm chởm
        s = unit(np.cross(t, g.normal(size=3)))
        b.box(q + s * 0.055 + t * g.uniform(0.05, 0.11), (0.04, 0.04, 0.075), 0.004, "#cbbd9c", k=0.004, R=rot(*(g.uniform(0, 180, 3))), op="sub")
    b.tube([q - t * 0.09, q + t * 0.12], [0.034, 0.036], "#3a0a0c", k=0.004, op="sub", stain=0.012)
    b.mesh("bone", son, lambda P, N: 0.006 * (fbm(P, 20, 3) - 0.5), name="XuongGay")
    m = Soft(0.006, 0.02)
    m.tube([q - t * 0.16, q - t * 0.005], [0.036, 0.033], "#d8101c")
    m.mesh("lava", lambda P, N, C: C * 0.25, lambda P, N: 0.014 * (fbm(P, 24, 3) - 0.5), name="Tuy", c1="#5a0206", c15="#d8101c", c2="#ff5a1e", scale=24, power=1.4, width=0.12)
    d = Hard()
    quan(d, (0.0, 0.0, 0.5), (0.115, 0.17), 0.0135, "#4a2a20", n=4, R=rot(0, 4, 0), lech=0.06)
    d.tube([(0.05, -0.17, 0.5), (0.09, -0.2, 0.4), (0.07, -0.19, 0.3), (0.1, -0.18, 0.22)], [0.012, 0.01, 0.008, 0.002], "#4a2a20", seg=10, n=30)
    d.mesh("cloth", "Gan")


@vat("vo_hat", "Vỏ Hạt", HTN, 30, "Sa Hạt", nhin=(-26, 34),
     mo="Mảnh giáp lưng Sa Hạt, cát mài bao năm vẫn không mòn. Ghép làm miếng hộ tâm thì đao thường chém không vào.",
     mau=[("#a8743a", "giáp"), ("#6d3f1c", "gờ, mép"), ("#d9b070", "chỗ mòn"), ("#3a1f12", "gai")],
     chu_y=["Ba đốt giáp lưng chồng mép lên nhau, có hàng hạt nổi.", "Cùng màu và cách chia đốt với lưng Sa Hạt."])
def vo_hat():
    h = Hard()
    e = Hard()
    for i in range(3):
        nu, nv = 60, 150
        u, v = np.linspace(0, 1, nu)[:, None], np.linspace(-1, 1, nv)[None]
        W = (0.4, 0.44, 0.40)[i]
        y0 = 0.33 - i * 0.215
        a = v * 1.12
        x = W * np.sin(a) / math.sin(1.12)
        z0 = 0.30 * (np.cos(a) - math.cos(1.12)) / (1 - math.cos(1.12))
        y = y0 - u * 0.275 - 0.05 * (1 - v ** 2) * (1 if i else 0.4)
        z = z0 + 0.03 * np.sin(u * math.pi * 0.85) + 0.022 * u + 0.012
        X = np.stack([x + 0 * u, y + 0 * x, z], -1)
        hat = 0
        for q, w in ((0.0, 0.0), (0.24, 0.1), (0.47, 0.2), (0.7, 0.3)):                 # sống giữa và các hàng hạt dọc
            f = np.abs(np.abs(v) - q)
            hat = np.maximum(hat, np.exp(-(f / (0.035 if q else 0.05)) ** 2) * (0.35 + 0.65 * np.abs(np.sin(u * math.pi * 4.5 + w * 9)) ** 2))
        gom = np.exp(-((u - 0.93) / 0.045) ** 2)
        n3 = fbm(X, 26, 4)
        X[..., 2] += (0.022 * hat + 0.016 * gom + 0.014 * (n3 - 0.5)) * smooth(1.0, 0.86, np.abs(v))
        C = col("#7a4a1c") * (0.45 + 0.9 * fbm(X, 8, 4))[..., None]
        C = C + (col("#b8863e") - C) * (np.clip(hat, 0, 1) * 0.55)[..., None]
        C = C + (col("#5a3014") - C) * (np.maximum(gom * 0.75, smooth(0.14, 0.0, u) * 0.8) + 0 * v)[..., None]
        C = C + (col("#4a2812") - C) * (smooth(0.86, 1.0, np.abs(v)) * 0.8 + 0 * u)[..., None]
        S = X[:, ::-1]
        N = np.cross(np.gradient(S, axis=0), np.gradient(S, axis=1))
        if N[30, 75, 2] < 0:
            S, C = X, C[:, ::-1]
        h.slab(S, 0.02, C[:, ::-1] if S is not X else C[:, ::-1])
        for s in (1, -1):                       # gai mép
            for t in (0.35, 0.8):
                j = int(t * (nu - 1))
                p = X[j, 0 if s < 0 else -1]
                e.tube([p - [s * 0.02, 0, -0.01], p + [s * 0.035, -0.015, 0.012], p + [s * 0.085, -0.05, 0.035]], [0.026, 0.019, 0.001], "#6d3f1c", "#24120a", seg=12, n=12)
    h.mesh("chitin", "Giap", rough=0.5, coat=0.12, grain=0.4, scale=60)
    e.mesh("horn", "Gai", rough=0.3)


@vat("ngoi_doc", "Ngòi Độc", HTN, 16, "Sa Hạt", nhin=(-14, 14),
     mo="Đốt đuôi cuối của Sa Hạt cùng bầu độc còn đầy. Mũi ngòi đỏ lên là độc còn tươi.",
     mau=[("#a8743a", "bầu độc"), ("#6d3f1c", "gờ"), ("#5a1420", "gốc ngòi"), ("#b01226", "mũi ngòi")],
     chu_y=["Bầu tròn có gờ dọc, ngòi cong như móc câu.", "Dính một đốt đuôi phía sau để cầm."])
def ngoi_doc():
    b = Soft(0.006, 0.035)
    b.ball((0.05, 0, 0.62), (0.235, 0.19, 0.2), "#a06a30", R=rot(0, 20, 0))
    b.tube([(0.2, 0, 0.58), (0.3, 0, 0.5)], [0.1, 0.075], "#a06a30")
    b.tube([(0.31, 0, 0.5), (0.36, 0, 0.4), (0.42, 0, 0.2)], [0.095, 0.115, 0.1], "#96602a", k=0.012)
    b.ball((0.43, 0, 0.17), (0.12, 0.115, 0.06), "#96602a", R=rot(0, 16, 0), k=0.02)
    b.tube([(-0.13, 0, 0.7), (-0.22, 0, 0.72)], [0.12, 0.075], "#8a4a24")

    def go(P):
        a = np.arctan2(P[:, 1], P[:, 2] - np.interp(P[:, 0], [-0.2, 0.05, 0.25, 0.31, 0.42], [0.71, 0.62, 0.53, 0.45, 0.25]))
        return np.exp(-((((a / math.tau * 8) % 1) - 0.5) / 0.11) ** 2)

    def son(P, N, C):
        k = go(P)
        c = C * (0.6 + 0.8 * fbm(P, 9, 4))[:, None]
        c = mix(c, col("#5a3014"), k * 0.65)
        c = mix(c, col("#5a1420"), smooth(-0.06, -0.2, P[:, 0]) * 0.85)
        return mix(c, col("#d9b070"), smooth(0.6, 0.72, fbm(P, 16, 3, 3)) * 0.4)

    b.mesh("chitin", son, lambda P, N: 0.013 * go(P) + 0.014 * (fbm(P, 24, 4) - 0.5), name="Bau", rough=0.42, coat=0.25, grain=0.35)
    t = Hard()
    t.tube([(-0.17, 0, 0.715), (-0.3, 0, 0.7), (-0.42, 0, 0.58), (-0.455, 0, 0.4), (-0.4, 0, 0.2)], [0.085, 0.062, 0.043, 0.024, 0.0007], "#2a080e", "#b01226", seg=26, n=90, glow2=0.35, ridge=0.04, ridges=12)
    t.mesh("horn", "Ngoi", rough=0.18)
    o = Hard()
    o.ball((0.45, 0, 0.115), (0.075, 0.07, 0.025), "#3a100c", R=rot(0, 16, 0))
    o.mesh("wet", "VetDut")
    d = Hard()
    giot(d, (-0.385, 0, 0.13), 0.034, "#7a0a20", dai=1.7, glow=0.1)
    d.mesh("ngoc", "Giot", c2="#e02848", scale=14, power=0.2)
    l = Hard()                                  # lông cứng
    g = np.random.default_rng(3)
    for i in range(26):
        a = g.random() * math.tau
        x = g.uniform(-0.1, 0.24)
        r = 0.185 * math.sqrt(max(1 - ((x - 0.05) / 0.25) ** 2, 0.1))
        q = np.array([0, math.sin(a), math.cos(a)])
        p = np.array([x, 0, 0.63 - 0.36 * (x - 0.05)]) + q * r
        l.tube([p, p + q * 0.04 + [-0.012, 0, 0], p + q * 0.075 + [-0.035, 0, 0]], [0.0035, 0.0025, 0.0005], "#3a1f12", "#8a6030", seg=6, n=6)
    l.mesh("horn", "LongCung")


@vat("sung_huyet_thu", "Sừng Huyết Thú", HTN, 55, "Huyết Thú (tinh anh)", nhin=(-12, 14),
     mo="Một chiếc trong bốn sừng Huyết Thú, húc thủng được tường thành. Dấu vết từng trận đánh còn khắc trên từng vòng gờ.",
     mau=[("#4a3c2c", "gốc sừng"), ("#e6d8b6", "ngọn sừng"), ("#4a1a16", "da, lông gốc"), ("#8a1c22", "gai lông")],
     chu_y=["Đúng đường cong và gờ của cặp sừng trên của Huyết Thú.", "Gốc còn dính da và lông đỏ sẫm, mặt cắt thấy lõi xương."])
def sung_huyet_thu():
    s = Hard()
    P = [(0.36, 0, 0.16), (0.2, 0, 0.3), (-0.02, -0.03, 0.36), (-0.27, -0.06, 0.48), (-0.40, -0.05, 0.72), (-0.36, -0.02, 0.98)]
    s.tube(P, [0.15, 0.142, 0.122, 0.09, 0.05, 0.001], "#40321f", "#ece0c0", seg=48, n=260, ridge=0.1, ridges=30, twist=0.7)
    s.bien(lambda v: v + 0.008 * (fbm(v, 11, 3)[..., None] - 0.5))
    S, rr = spline(P, 260), spline([0.15, 0.142, 0.122, 0.09, 0.05, 0.001], 260)[:, 0]

    def mau(V, C):
        d = np.linalg.norm(V[:, None] - S[None], axis=-1)
        i = d.argmin(1)
        u = i / 260 + 0.12 * (fbm(V, 6, 3) - 0.5)
        c = mix(mix(col("#2a1e12"), col("#7a6240"), smooth(0.15, 0.6, u)), col("#e2d2a8"), smooth(0.55, 0.98, u))
        ranh = smooth(0.965, 1.03, d.min(1) / np.maximum(rr[i], 0.01))       # rãnh giữa các gờ tối hơn
        return c * (0.35 + 0.65 * ranh)[:, None] * (0.6 + 0.8 * fbm(V, 12, 4))[:, None]

    s.mesh("horn", "Sung", rough=0.42, paint=mau)
    b = Soft(0.007, 0.05)
    T = unit(np.array(P[1]) - np.array(P[0]))
    o = np.array(P[0])
    b.tube([o - T * 0.06, o + T * 0.07], [0.165, 0.158], "#4a1a16")
    b.box(o - T * 0.21, (0.3, 0.3, 0.13), 0.01, "#6a1a14", k=0.02, R=np.stack([unit(np.cross(T, [0, 1.0, 0])), [0, 1.0, 0], T], 1) if True else None, op="sub")
    p = b.mesh("under", lambda P_, N, C: C * (0.7 + 0.6 * fbm(P_, 12, 3))[:, None], name="Da")
    fur(p, 26000, lambda P_, N: 0.085 * smooth(0.75, 0.3, np.abs(N @ T)), lambda P_: T + [0, 0, -0.25], lift=0.42, radius=0.0019, clump=0.03, clumping=0.7, root=0.5, tip=1.3)
    m = Hard()
    e1 = np.array([0, 1.0, 0])
    e2 = np.cross(T, e1)
    q, ph = np.linspace(0.02, 1, 40)[:, None], np.linspace(0, math.tau, 90, endpoint=False)[None]
    X = o - T * 0.083 + (q * 0.148)[..., None] * (np.cos(ph)[..., None] * e1 + np.sin(ph)[..., None] * e2)
    X = X + T * (0.02 * (fbm(X, 20, 3) - 0.5))[..., None]
    C = mix(col("#d8c49a"), col("#6a1a14"), smooth(0.62, 0.78, (q + 0.06 * np.sin(ph * 5) + 0 * ph)).ravel()).reshape(X.shape) * (0.55 + 0.9 * noise(X, 46))[..., None]
    k = (np.cross(X[1, 0] - X[0, 0], X[0, 1] - X[0, 0]) @ T) > 0
    m.grid(X[:, ::-1] if k else X, C[:, ::-1] if k else C, wrap=True)
    m.mesh("bone", "LoiXuong")
    f = Hard()                                  # gai lông cứng
    g = np.random.default_rng(8)
    for i in range(34):
        a = g.random() * math.tau
        d = math.cos(a) * e1 + math.sin(a) * e2
        r = o + T * g.uniform(-0.04, 0.06) + d * 0.155
        f.tube([r, r + d * 0.05 + T * 0.05, r + d * 0.07 + T * 0.13], [0.0085, 0.006, 0.0006], "#3a0c0e", "#b02a2e", seg=8, n=10)
    f.mesh("horn", "GaiLong", rough=0.35)


# ================================================================ Yêu Vương Điện
HOA, HOA2 = "#5a0a02", "#ee5208"


@vat("hoa_tinh", "Hoả Tinh", YVD, 8, "Điểm hái ở Yêu Vương Điện, Hoả Yêu, Ma Binh", nhin=(-26, 20),
     mo="Tinh thể sinh trong dung nham, để cạnh giấy là giấy cháy. Lò luyện khí cỡ lớn đều mồi bằng thứ này.",
     mau=[("#5a0a02", "gốc"), ("#ee5208", "ngọn"), ("#1a1618", "hắc diệu thạch")],
     chu_y=["Ngọn thẳng, mập, mọc từ vỏ hắc diệu thạch nứt.", "Sáng ở ngọn, tối ở gốc: ngược với lửa thường."])
def hoa_tinh():
    g = np.random.default_rng(41)
    h = Hard()
    for o, d, L, r in (((0, 0, 0.1), (-0.08, -0.05, 1), 0.72, 0.13), ((0.16, -0.03, 0.09), (0.45, -0.2, 1), 0.52, 0.1), ((-0.17, 0.0, 0.09), (-0.6, 0, 1), 0.47, 0.095), ((0.02, -0.14, 0.08), (0.1, -0.7, 1), 0.36, 0.08), ((0.05, 0.14, 0.08), (0.2, 0.7, 1), 0.42, 0.085), ((-0.09, -0.12, 0.08), (-0.4, -0.7, 1), 0.27, 0.06), ((0.24, 0.08, 0.07), (0.9, 0.3, 0.8), 0.27, 0.055)):
        h.crystal(o, d, L, r, HOA, HOA2, sides=6, glow=0.06, glow2=0.42)
    h.mesh("crystal", "Tinh", trans=0.2, rough=0.25, coat=0.1)
    da_hac_dieu(g, 12, 0.29, 100)


def da_hac_dieu(g, n, r, seed, nham=0.16):
    """Đế hắc diệu thạch, kẽ giữa có dung nham."""
    k = Hard()
    for i in range(n):
        a = i * 2.4 + 0.7
        q = r * (0.3 + 0.7 * (i / (n - 1)) ** 0.6)
        k.crystal((math.cos(a) * q, math.sin(a) * q * 0.85, -0.02), (math.cos(a) * 0.9, math.sin(a) * 0.75, 0.75), g.uniform(0.12, 0.2), g.uniform(0.06, 0.09), "#141012", "#2c2628", sides=5)
    k.mesh("chitin", "HacDieu", rough=nham, coat=0.7 if nham < 0.3 else 0.0)
    b = Soft(0.008, 0.05)
    b.ball((0, 0, 0.03), (r * 0.95, r * 0.8, 0.075), "#241a18")
    b.mesh("lava", None, lambda P, N: 0.03 * (fbm(P, 12, 3) - 0.5), name="De", c1="#8a0e02", c15="#ff4a08", c2="#ffa82e", scale=13, power=1.6, width=0.06)


@vat("hoa_tinh_lon", "Hoả Tinh Lớn", YVD, 22, "Yêu Vương (trùm)", nhin=(-26, 18),
     mo="Hoả tinh cháy thành lửa thật, trăm năm không tắt. Một khối đủ giữ ấm cả một đỉnh núi.",
     mau=[("#5a0a02", "gốc"), ("#ee5208", "ngọn"), ("#ffb428", "lửa"), ("#1a1618", "hắc diệu thạch")],
     chu_y=["Ngọn chính lớn, lửa bốc quanh chân: khác hoả tinh thường.", "Lửa là mảnh riêng để làm hoạt ảnh."])
def hoa_tinh_lon():
    g = np.random.default_rng(43)
    h = Hard()
    h.crystal((0, 0, 0.08), (0.05, -0.02, 1), 0.98, 0.185, HOA, HOA2, sides=7, glow=0.06, glow2=0.42, spin=0.2)
    for i in range(11):
        a = i * 2.4 + 0.3
        q = 0.5 + 0.5 * (i / 10)
        h.crystal((math.cos(a) * 0.2 * q, math.sin(a) * 0.17 * q, 0.08), (math.cos(a) * q * 0.9, math.sin(a) * q * 0.75, 1), (0.68 - 0.3 * q) * g.uniform(0.85, 1.2), 0.1 - 0.045 * q, HOA, HOA2, sides=6, glow=0.06, glow2=0.42)
    h.mesh("crystal", "Tinh", trans=0.2, rough=0.25, coat=0.1)
    da_hac_dieu(g, 15, 0.34, 130)
    f = Hard()
    for i in range(9):
        a = i * math.tau / 9
        lua(f, (math.cos(a) * 0.26, math.sin(a) * 0.22, 0.07), 0.38, 0.05, 4, g, d=(math.cos(a) * 0.15, math.sin(a) * 0.15, 1), glow=(1.6, 0.7), w=0.26)
    f.mesh("flame", "Lua", alpha=0.8)


@vat("loi_dung_nham", "Lõi Dung Nham", YVD, 12, "Hoả Yêu", nhin=(-24, 18),
     mo="Tim đá của Hoả Yêu, vỏ đã nguội mà lòng vẫn sôi. Nghe kỹ thấy tiếng ùng ục.",
     mau=[("#1e1614", "vỏ đá nguội"), ("#a01808", "kẽ tối"), ("#ff6a10", "dung nham"), ("#ffb52e", "lòng lõi")],
     chu_y=["Một bên vỏ vỡ, thấy lòng dung nham và một giọt đang chảy.", "Cùng màu kẽ nứt trên thân Hoả Yêu."])
def loi_dung_nham():
    c = np.array([0, 0, 0.42])
    b = Soft(0.0065, 0.04)
    b.ball(c, (0.37, 0.34, 0.37), "#2a1f1c")
    n = unit([-0.35, -1, 0.35])
    b.ball(c + n * 0.36, 0.23, "#5a1206", k=0.03, op="sub", stain=0.05)
    b.ball(c + unit([0.8, 0.5, 0.7]) * 0.37, 0.09, "#5a1206", k=0.03, op="sub", stain=0.04)

    def mieng(P, N):
        q = P * 5.0 + 0.5 * np.stack([noise(P, 5, i) for i in range(3)], 1)
        r = 0
        for i in range(3):
            f = (q @ unit(np.random.default_rng(i + 7).normal(size=3))) % 1
            r = r + 0.013 * np.minimum(f * 1.2, (1 - f) * 6)
        return r + 0.035 * (fbm(P, 9, 4) - 0.5) - 0.02

    b.mesh("lava", lambda P, N, C: C * (0.6 + 0.8 * fbm(P, 11, 4))[:, None], mieng, name="Vo", c1="#7a0a02", c15="#e83a06", c2="#ffa01e", scale=6.5, power=1.7, width=0.045, nguoi=5)
    h = Hard()
    cau(h, c - n * 0.03, 0.27, lambda D, th, ph: mix(col("#ff5a08"), col("#ffb02a"), smooth(0.35, 0.65, fbm(D, 3.2, 3)).ravel()).reshape(D.shape), lambda D, th, ph: 1 + 0.12 * (fbm(D, 4, 3) - 0.5), lambda D, th, ph: 0.75 + 0.5 * smooth(0.35, 0.65, fbm(D, 3.2, 3)))
    h.mesh("flame", "Long")
    d = Soft(0.0055, 0.03)
    o = c + n * 0.27
    d.tube([o + [0.0, 0.03, -0.02], (-0.09, -0.32, 0.36), (-0.085, -0.352, 0.25), (-0.09, -0.345, 0.12), (-0.09, -0.35, 0.03)], [0.08, 0.05, 0.034, 0.028, 0.05], "#ff6a0c")
    d.ball((-0.09, -0.37, 0.015), (0.13, 0.09, 0.022), "#ff6a0c")
    d.mesh("flame", lambda P, N, C: (mix(col("#ff8a18"), col("#e03a04"), smooth(0.35, 0.65, fbm(P, 9, 3))), 0.95), name="Chay")
    k = Hard()
    g = np.random.default_rng(4)
    for i in range(8):
        a = g.uniform(-2.6, -0.5)
        k.rock((math.cos(a) * g.uniform(0.3, 0.44), math.sin(a) * g.uniform(0.3, 0.44), 0.02), g.uniform(0.018, 0.04), "#2a201e", seed=i, cut=14, rough=0.5, res=0.7)
    k.mesh("stone", "Vun")


@vat("ma_thiet", "Ma Thiết", YVD, 20, "Ma Binh", nhin=(-32, 26),
     mo="Thỏi sắt đen rèn trong lửa ma, ma văn vẫn cháy âm ỉ. Người tâm chí yếu cầm lâu sẽ nghe tiếng thì thầm.",
     mau=[("#26262c", "sắt đen"), ("#5a5a64", "cạnh mòn"), ("#ff5a1e", "ma văn")],
     chu_y=["Hai thỏi xếp chéo, mặt búa rèn lồi lõm, cạnh vát.", "Ma văn khắc chìm, sáng đỏ cam như mắt Ma Binh."])
def ma_thiet():
    g = np.random.default_rng(3)

    def thoi(R, c, seed):
        h = Hard()
        lx, ly, lz = 0.42, 0.155, 0.17
        lop = [(lx - 0.02, ly - 0.02, 0, 0.02), (lx, ly, 0.018, 0.03), (lx - 0.012, ly - 0.012, 0.04, 0.03)]
        for t in np.linspace(0.1, 0.9, 14):
            lop.append((lx - 0.012 - 0.075 * t, ly - 0.012 - 0.055 * t, 0.03 + (lz - 0.045) * t, 0.03))
        lop += [(lx - 0.1, ly - 0.08, lz - 0.004, 0.03), (lx - 0.115, ly - 0.095, lz, 0.025), (lx - 0.16, ly - 0.125, lz - 0.012, 0.01)]
        n = 34

        def bien(X):
            return X + 0.011 * (fbm(X + seed, 9, 3)[..., None] - 0.5) * [1, 1, 0.7]

        khoi(h, lop, lambda X: col("#4c4c56") * (0.4 + 1.1 * fbm(X, 10, 4))[..., None], n=n, R=R, c=c, tam=bien)
        h.mesh("metal", "Thoi", rough=0.42, metal=0.9, scale=18)
        y = Hard()
        f = lambda x, yy, z: R @ np.array([x, yy, z]) + c
        for s in (1, -1):                       # ma văn hai mặt bên
            z = lambda t: 0.05 + 0.085 * t
            yb = lambda t: s * (ly - 0.0065 - 0.055 * t)
            for i in range(6):
                x0 = -0.27 + i * 0.108
                pat = [[(0, 0), (0, 1), (0.06, 0.55)], [(0, 1), (0.05, 0.5), (0, 0)], [(0, 0.5), (0.05, 1), (0.05, 0)], [(0.0, 0), (0.05, 0.35), (0.0, 0.7), (0.05, 1)]][g.integers(4)]
                y.tube([f(x0 + a, yb(t), z(t)) for a, t in pat], [0.0055] * len(pat), "#ff5a14", seg=6, n=(len(pat) - 1) * 6, glow=1.5)
        y.tube([f(x, 0.012 * math.sin(x * 40), lz - 0.007) for x in np.linspace(-0.27, 0.27, 30)], [0.001] + [0.0075] * 28 + [0.001], "#ff5a14", seg=8, n=90, glow=1.5)
        for x in (-0.18, -0.06, 0.06, 0.18):
            y.tube([f(x, -0.026, lz - 0.007), f(x + 0.012, 0.0, lz - 0.006), f(x, 0.026, lz - 0.007)], [0.001, 0.006, 0.001], "#ff5a14", seg=6, n=10, glow=1.5)
        y.mesh("glow", "MaVan")

    thoi(rot(0, 0, 14), np.array([0, 0.02, 0.0]), 1.0)
    thoi(rot(0, 0, -32), np.array([0.01, -0.0, 0.172]), 5.0)


@vat("manh_giap", "Mảnh Giáp", YVD, 35, "Ma Binh", nhin=(-24, 16),
     mo="Mảnh giáp ngực Ma Binh, phiến sắt buộc dây đỏ, giữa là mặt thú đồng. Gỡ từng phiến ra vẫn dùng lại được.",
     mau=[("#33343a", "phiến sắt"), ("#8a6a34", "đồng"), ("#6e1216", "dây, vải"), ("#ff4a1e", "mắt thú")],
     chu_y=["Phiến giáp chồng từ trên xuống, mỗi phiến hai mối dây.", "Mép dưới rách, thiếu phiến, lộ lớp vải lót."])
def manh_giap():
    g = np.random.default_rng(12)
    h, day = Hard(), Hard()

    def S0(u, v):
        a = (v - 0.5) * 1.55
        r = 0.46 + 0.03 * math.sin(u * 3)
        return np.array([r * math.sin(a) * 1.02, 0.3 - r * math.cos(a), 0.86 - 0.7 * u])

    hang = [(0.02, 0.98), (0.0, 1.0), (0.0, 1.0), (0.02, 0.96), (0.1, 0.94), (0.16, 0.72), (0.3, 0.6)]
    for i, (a, b) in enumerate(hang):
        n = max(int(round((b - a) * 9)), 1)
        u0 = 0.09 + i * 0.125
        giap_vay(h, day, lambda u, v, a=a, b=b, u0=u0: S0(u0 + u, a + (b - a) * v), 1, n, 0.098, 0.165, "#33343a", cord="#8c1a14", t=0.0062, khep=False, g=g)
    h.mesh("metal", "Phien", rough=0.32, scale=30)
    day.mesh("cloth", "Day")
    l = Hard()                                  # vải lót rách
    nu, nv = 70, 110
    X, C = np.zeros((nu, nv, 3)), np.zeros((nu, nv, 3))
    for j, v in enumerate(np.linspace(0.02, 0.98, nv)):
        dai = 0.99 + 0.1 * math.sin(v * 23) + 0.12 * (noise(np.array([[v * 22, 0, 0]]), 1.0)[0] - 0.5)
        for i, u in enumerate(np.linspace(0, 1, nu)):
            p = S0(u * dai, v)
            X[i, j] = p + np.array([0, 0.03 + 0.012 * math.sin(v * 40 + u * 3) * u, 0])
    C[:] = col("#5a0e12")
    C = C * (0.55 + 0.8 * fbm(X, 12, 3))[..., None]
    l.slab(X[:, ::-1], 0.007, C[:, ::-1])
    l.mesh("cloth", "Lot")
    v = Hard()                                  # viền đồng trên
    v.tube([S0(0.035, t) + [0, -0.004, 0] for t in np.linspace(-0.01, 1.01, 30)], [0.021] * 30, "#8a6a34", seg=14, n=120, flat=((0, 0, 1), 1.0))
    v.tube([S0(0.085, t) + [0, -0.008, 0] for t in np.linspace(-0.0, 1.0, 30)], [0.0095] * 30, "#8a6a34", seg=10, n=120)
    for t in np.linspace(0.06, 0.94, 9):
        v.ball(S0(0.036, t) + [0, -0.02, 0], 0.0125, "#c09a4a", seg=14, rings=10)
    v.mesh("metal", "Vien", rough=0.28)
    b, m, r = Soft(0.0048, 0.012), Hard(), Hard()
    mat_thu(b, m, r, S0(0.36, 0.5) + [0, -0.045, 0], np.array([[1.0, 0, 0], [0, 0, -1.0], [0, 1.0, 0]]), 0.135, "#8a6a34", mat="#ff4a1e")
    b.mesh("metal", name="MatThu", rough=0.3)
    m.mesh("glow", "Mat")
    r.mesh("horn", "Rang", rough=0.35)


@vat("sung_ma_long", "Sừng Ma Long", YVD, 70, "Yêu Vương (trùm)", loai="Nguyên liệu, vật nhiệm vụ", nhin=(-14, 14),
     mo="Sừng rồng trên đầu Yêu Vương, ba nhánh, gãy ở gốc. Đặt trước cổng tông, yêu thú trong trăm dặm không dám tới gần.",
     mau=[("#17121a", "sừng"), ("#5a2016", "ngọn"), ("#ff5a1e", "ma hoả ở gốc"), ("#b8892e", "đai vàng")],
     chu_y=["Đúng dáng sừng trái của Yêu Vương: nhánh chính cong ngược, hai nhánh phụ.", "Chỗ gãy còn ma hoả, một đai vàng của mão dính theo."])
def sung_ma_long():
    k = 1.28
    f = lambda *p: np.array([-(p[0] - 0.2) * k, p[1] * k, (p[2] - 0.1) * k])
    G = Hard()
    G.tube([f(0.06, -0.01, 0.1), f(0.17, 0.05, 0.2), f(0.27, 0.08, 0.36), f(0.25, 0.0, 0.56), f(0.17, -0.09, 0.8)], np.array([0.05, 0.045, 0.036, 0.024, 0.0008]) * k * 1.12, "#17121a", "#6a2818", seg=40, n=240, ridge=0.13, ridges=30, twist=0.8, glow2=0.03)
    G.tube([f(0.255, 0.08, 0.32), f(0.35, 0.1, 0.4), f(0.41, 0.06, 0.56)], np.array([0.032, 0.023, 0.0008]) * k * 1.12, "#1c151c", "#6a2818", seg=30, n=110, ridge=0.12, ridges=13, glow2=0.03)
    G.tube([f(0.15, 0.04, 0.19), f(0.22, -0.05, 0.22), f(0.25, -0.13, 0.32)], np.array([0.026, 0.018, 0.0008]) * k * 1.12, "#1c151c", "#6a2818", seg=26, n=80, ridge=0.12, ridges=10, glow2=0.03)
    G.mesh("horn", "Sung", rough=0.24, paint=lambda V, C: C * (0.6 + 0.8 * fbm(V, 14, 4))[:, None])
    T = unit(f(0.17, 0.05, 0.2) - f(0.06, -0.01, 0.1))
    o = f(0.06, -0.01, 0.1)
    d = Hard()
    d.dai(o + T * 0.095, T, 0.0735, 0.05, "#b8892e", t=0.0075, seg=60)
    e1 = unit(np.cross(T, [0, 1.0, 0]))
    e2 = np.cross(T, e1)
    for i in range(7):
        a = i * math.tau / 7
        d.ball(o + T * 0.095 + (math.cos(a) * e1 + math.sin(a) * e2) * 0.08, 0.012, "#c2201a" if i % 2 else "#e8c060", seg=16, rings=11)
    d.mesh("metal", "Dai", rough=0.24)
    b = Soft(0.0055, 0.02)                      # gốc gãy
    b.ball(o + T * 0.0, 0.066, "#1c1416")
    g = np.random.default_rng(5)
    for i in range(12):
        a = i * math.tau / 12
        p = o + (math.cos(a) * e1 + math.sin(a) * e2) * 0.05
        b.tube([p, p - T * g.uniform(0.03, 0.095)], [0.022, 0.003], "#241a1e", k=0.012)
    b.mesh("lava", lambda P, N, C: C * (0.6 + 0.8 * fbm(P, 16, 3))[:, None], lambda P, N: 0.016 * (fbm(P, 20, 3) - 0.5), name="Goc", c1="#8a0e02", c15="#ff4a08", c2="#ffa82e", scale=22, power=1.8, width=0.09)
    q = Hard()
    lua(q, o - T * 0.03, 0.17, 0.045, 12, g, d=-T * 0.5 + np.array([0, 0, 0.75]), glow=(1.6, 0.7), w=0.3)
    q.mesh("flame", "Lua", alpha=0.8)


@vat("manh_truong_dao", "Mảnh Trường Đao", YVD, 80, "Yêu Vương (trùm)", loai="Nguyên liệu, vật nhiệm vụ", nhin=(-16, 14),
     mo="Nửa lưỡi trường đao của Yêu Vương, ma văn vẫn đỏ. Gom đủ mảnh, lò rèn tông môn có thể nối lại.",
     mau=[("#26222a", "sống đao"), ("#c2c4cc", "lưỡi"), ("#ff6a1e", "ma văn"), ("#b8892e", "đồng vàng")],
     chu_y=["Nửa trên lưỡi đao 2,8 m của Yêu Vương, gãy chéo.", "Hai mảnh vụn nhỏ nằm cạnh, sống đen lưỡi sáng như lưỡi đao."])
def manh_truong_dao():
    A = rot(0, -17, 0)
    f = lambda v: v @ A.T + [0.1, 0, 0.0]
    D = Hard()
    nu, nq = 150, 26
    u = np.linspace(0, 1, nu)
    L = 1.05
    ba = 0.085 + 0.045 * np.sin(u * 3.0) - 0.27 * np.clip((u - 0.58) / 0.42, 0, 1) ** 1.9      # sống
    fr = -0.075 - 0.13 * np.sin(np.clip(u, 0, 1) ** 0.8 * 2.7) - 0.03 * u                       # lưỡi
    fr = np.minimum(fr, ba - 0.002)
    q = np.linspace(0, 1, nq)
    th = np.interp(q, [0, 0.03, 0.32, 0.36, 0.62, 0.72, 1.0], [0.012, 0.02, 0.02, 0.0165, 0.0165, 0.0135, 0.0004])
    x = ba[:, None] + (fr - ba)[:, None] * q
    gay = 0.10 * np.interp(q, np.linspace(0, 1, 9), [0.2, 0.75, 0.5, 1.15, 0.85, 1.6, 1.1, 1.9, 1.5])       # mép gãy lởm chởm
    z = gay[None] * (1 - u[:, None]) ** 3 + L * u[:, None]
    me = 1 - 0.035 * np.clip(np.sin(z * 47) * np.sin(z * 19 + 1), 0.55, 1) * (q[None] > 0.95)              # mẻ lưỡi
    xx = x * me
    W = np.stack([xx, 0 * xx, z], -1)
    son = np.where(q[None, :, None] > 0.68, col("#c2c4cc"), col("#26222a")) * (0.7 + 0.5 * fbm(W * [1, 1, 0.5], 16, 4))[..., None]
    son = son + (col("#8a8a94") - son) * (np.abs(q - 0.68) < 0.03)[None, :, None] * 0.5
    son = son + (col("#7a2a10") - son) * (smooth(0.2, 0.02, z) * smooth(0.35, 0.6, fbm(W, 11, 3)))[..., None] * 0.7
    for s in (1, -1):
        X = np.stack([xx, s * th[None] * (1 - 0.6 * u[:, None]), z], -1)
        lat = (np.cross(X[1, 5] - X[0, 5], X[0, 6] - X[0, 5])[1] * s) > 0
        D.grid(X if lat else X[:, ::-1], son if lat else son[:, ::-1])
    E = np.stack([np.stack([xx[0], s * th, z[0]], -1) for s in (1, 0, -1)])
    D.grid(E, col("#8a8a92") * 0.8)
    D.grid(E[::-1], col("#8a8a92") * 0.8)
    D.bien(f).mesh("metal", "Luoi", rough=0.2, scale=30)
    y = Hard()
    for s in (1, -1):
        P = [(0.03 + 0.03 * math.sin(k * 1.7), s * 0.0185 * (1 - 0.5 * k / 15), 0.2 + k * 0.047) for k in range(14)]
        y.tube(P, [0.001] + [0.0065] * 12 + [0.0008], "#ff5a14", seg=8, n=100, glow=1.7)
        for k in range(1, 12, 2):
            p = np.array(P[k])
            y.tube([p, p + [0.03 * (1 if k % 4 == 1 else -1), 0, 0.02], p + [0.035 * (1 if k % 4 == 1 else -1), 0, 0.05]], [0.0055, 0.004, 0.0006], "#ff5a14", seg=6, n=12, glow=1.7)
    y.bien(f).mesh("glow", "MaVan")
    v = Hard()                                  # nẹp đồng ở sống
    i = slice(8, 70)
    for s in (1, -1):
        v.tube(np.stack([ba[i] - 0.004, np.full(62, s * 0.017), z[i, 0]], 1)[::6], [0.004, 0.009] + [0.0115] * 7 + [0.009, 0.004], "#b8892e", seg=10, n=60)
    v.tube(np.stack([ba[i] + 0.006, np.zeros(62), z[i, 0]], 1)[::6], [0.005, 0.012] + [0.016] * 7 + [0.012, 0.005], "#b8892e", seg=12, n=60)
    v.bien(f).mesh("metal", "Nep", rough=0.24)
    m = Hard()
    for c, L1, w, r in (((-0.2, -0.12, 0.018), 0.17, 0.055, (80, 0, 58)), ((0.22, -0.16, 0.018), 0.12, 0.05, (81, 0, -35))):
        R = rot(*r)
        for s in (1, -1):
            t = np.linspace(0, 1, 8)[:, None]
            k = np.array([0, 0.5, 1.0])
            le = np.array([0, 0.012, -0.01, 0.008, -0.006, 0.01, 0, 0])[:, None] * (k < 0.4)     # mép gãy
            X = np.stack([w * (1 - 0.92 * t ** 1.4) * (k - 0.5) * 2 + le, s * np.array([0.011, 0.011, 0.0006])[None] * (1 - 0.6 * t), L1 * t + 0.05 * (k - 0.5) * (1 - t)], -1) @ R.T + c
            m.grid(X if s > 0 else X[:, ::-1], np.where(k[None, :, None] > 0.7, col("#c2c4cc"), col("#26222a")) * np.ones((8, 1, 1)))
    m.mesh("metal", "ManhVun", rough=0.2)


LIST.sort(key=lambda q: NHOM.index(q.info["vung"]))     # thứ tự nhóm, rồi thứ tự viết
