"""Đổi ảnh render nền trong (quái, vật phẩm, điểm hái) sang tranh pixel cùng kiểu với cảnh tông môn dạng pixel:
mảng màu phẳng, ít màu, viền sẫm ngả xanh, mép trên hắt sáng, bóng ngả lạnh.

Dùng như thư viện (quai_dong.py --pixel lấy doc_net), hoặc chạy thẳng trên ảnh đã render:

  <python của Blender> Tools/Blender/pixel.py vat_pham <thư mục render vat_pham> <thư mục ra> [--only=da_soi,...]
  <python của Blender> Tools/Blender/pixel.py quai     <thư mục render quái>     <thư mục ra> [--only=thanh_lang,...]
  <python của Blender> Tools/Blender/pixel.py quai_dong <khung thô của quai_dong.py --pixel> <thư mục ra>
  <python của Blender> Tools/Blender/pixel.py diem_hai <thư mục render của diem_hai.py> <thư mục ra>
  <python của Blender> Tools/Blender/pixel.py sect3d   <thư mục render của diem_hai.py --tong-mon> <thư mục ra>

Không chạy trên ảnh trong Assets/Art: từ 23/12/2026 ảnh ở đó đã là tranh pixel, chạy lại là vẽ chồng hai lần.

Ảnh ra phóng to nguyên lần (mỗi điểm vẽ thành một ô vuông), nên giữ được cỡ ảnh, tâm xoay và cách nhập ảnh cũ trong Unity.
Chỉ cần numpy và OpenImageIO, không cần mở Blender.
"""
import json
import os
import sys
from functools import lru_cache

import numpy as np
import OpenImageIO as oiio

SIEU = 6                                # số điểm lấy mẫu mỗi cạnh của một điểm vẽ
# bộ phận tô màu riêng của quái cử động: (màu, phủ bao nhiêu phần điểm vẽ thì tô, giữ bao nhiêu phần sáng tối bên dưới).
# Mắt nhỏ hơn một điểm vẽ; mặt quỷ trên lưng Độc Chu bóng nên bạc trắng dưới trời. Không tô riêng thì không nhận ra.
# Lá Thụ Yêu lấy màu đo từ tán cây tím khổng lồ cạnh chỗ nó đứng, cho nó lẫn vào
MAT = dict(ThanhLang=dict(Mat=((0.62, 1.0, 0.95), 0.18, 0)),
           DocChu=dict(Mat=((1.0, 0.24, 0.20), 0.18, 0), Quy=((0.60, 0.90, 0.18), 0.34, 0.55), Nanh=((0.74, 0.94, 0.36), 0.4, 0.6)),
           ThuYeu=dict(Mat=((1.0, 0.74, 0.22), 0.18, 0), Rang=((0.90, 0.80, 0.52), 0.34, 0.5),
                       La=((0.40, 0.21, 0.345), 0.5, 1.0)),
           LinhTho=dict(Mat=((0.72, 0.10, 0.16), 0.2, 0.2), Sung=((0.36, 0.82, 0.60), 0.4, 0.8)),
           DocPhong=dict(MatKep=((0.42, 0.11, 0.10), 0.45, 0.8), Noc=((0.60, 0.34, 0.98), 0.4, 0.6)),
           NamYeu=dict(Mat=((0.66, 1.0, 0.30), 0.18, 0)),
           DuocXa=dict(Mat=((1.0, 0.80, 0.16), 0.18, 0)),
           HoQuy=dict(Mat=((1.0, 0.58, 0.12), 0.2, 0)))
# bộ phận trong suốt (màng cánh): chỗ chỉ có nó, không có thân phía sau, thì điểm vẽ mờ chừng này
TRONG = dict(DocPhong=(("Canh", "Gan"), 0.66))
PPM_QUAI = 24                           # điểm vẽ mỗi mét của quái: bằng cảnh và nhân vật (trước 31/12/2026 là 48)
TAY = PPM_QUAI / 48                     # các hình vẽ tay ở dưới khai báo cỡ theo 48 điểm mỗi mét
VIEN = np.array([0.035, 0.075, 0.115])  # màu viền gốc (sRGB)


# ------------------------------------------------------------------ màu

def _tuyen(c):
    return np.where(c <= 0.04045, c / 12.92, ((np.maximum(c, 0) + 0.055) / 1.055) ** 2.4)


def _srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


_M1 = np.array([[0.4122214708, 0.5363325363, 0.0514459929], [0.2119034982, 0.6806995451, 0.1073969566], [0.0883024619, 0.2817188376, 0.6299787005]])
_M2 = np.array([[0.2104542553, 0.7936177850, -0.0040720468], [1.9779984951, -2.4285922050, 0.4505937099], [0.0259040371, 0.7827717662, -0.8086757660]])


def lab(c):
    """sRGB sang OKLab."""
    return np.cbrt(_tuyen(np.asarray(c, float)) @ _M1.T) @ _M2.T


def rgb(l):
    """OKLab về sRGB; màu quá rực thì bớt đậm cho vừa, không để lệch sắc."""
    l = np.asarray(l, float).copy()
    for _ in range(12):
        t = (l @ np.linalg.inv(_M2).T) ** 3 @ np.linalg.inv(_M1).T
        qua = ((t < -1e-3) | (t > 1.001)).any(-1)
        if not qua.any():
            break
        l[qua, 1:] *= 0.92
    return _srgb(t)


def muc_sang(L):
    """Ba mức sáng (tối, giữa, sáng) của một bộ ảnh, để mọi khung chỉnh màu như nhau."""
    return tuple(float(v) for v in np.percentile(L, (4, 50, 96)))


def to_mau(l, muc, dam=1.30):
    """Kéo tương phản sáng tối, đậm màu, bóng ngả lạnh và chỗ sáng ngả ấm như tranh vẽ tay."""
    l = l.copy()
    toi, g, sang = muc
    tuong = np.clip(0.60 / max(sang - toi, 0.05), 1.05, 1.75)
    L = np.clip(np.clip(g, 0.44, 0.80) + (l[:, 0] - g) * tuong, 0.17, 0.985)
    l[:, 0] = L
    l[:, 1:] *= dam
    c = np.hypot(l[:, 1], l[:, 2])
    toi, sang = np.clip((0.55 - L) / 0.3, 0, 1), np.clip((L - 0.72) / 0.25, 0, 1)
    l[:, 1] += toi * 0.004 - sang * 0.002
    l[:, 2] += -toi * (0.024 + 0.10 * c) + sang * 0.012
    return l


# ------------------------------------------------------------------ bảng màu

def bang_mau(X, n, hat=7, buoc=24):
    """k-means trong OKLab. Hạt giống lấy xa nhau để màu nhấn nhỏ (mắt, ngọc) cũng có chỗ."""
    r = np.random.default_rng(hat)
    X = X[r.choice(len(X), min(len(X), 9000), replace=False)]
    W = np.array([0.85, 1.5, 1.5])
    Y = X * W
    C = [Y.mean(0)]
    d = ((Y - C[0]) ** 2).sum(1)
    for _ in range(n - 1):
        C.append(Y[r.choice(len(Y), p=d ** 1.15 / (d ** 1.15).sum())] if d.sum() > 0 else Y[0])
        d = np.minimum(d, ((Y - C[-1]) ** 2).sum(1))
    C = np.array(C)
    for _ in range(buoc):
        k = gan(Y, C)
        for i in range(n):
            if (k == i).any():
                C[i] = Y[k == i].mean(0)
    C = C[np.bincount(gan(Y, C), minlength=n) > 0]
    # gộp màu gần như trùng nhau
    giu = []
    for c in C[np.argsort(C[:, 0])]:
        if all(((c - o) ** 2).sum() > 0.035 ** 2 for o in giu):
            giu.append(c)
    return np.array(giu) / W


def gan(X, C):
    k = np.empty(len(X), np.int32)
    for i in range(0, len(X), 200000):
        x = X[i:i + 200000]
        k[i:i + 200000] = ((x[:, None] - C[None]) ** 2).sum(-1).argmin(1)
    return k


# ------------------------------------------------------------------ ảnh

def doc(path):
    """Ảnh RGBA, màu chưa nhân alpha."""
    a = oiio.ImageBuf(path).get_pixels(oiio.FLOAT)
    if a.shape[2] == 3:
        a = np.dstack([a, np.ones(a.shape[:2], np.float32)])
    a = a.astype(np.float64)
    a[..., :3] = np.where(a[..., 3:] > 1e-4, a[..., :3] / np.maximum(a[..., 3:], 1e-4), 0)
    return np.clip(a, 0, 1)


def ghi(a, path):
    s = oiio.ImageSpec(a.shape[1], a.shape[0], 4, oiio.UINT8)
    s.alpha_channel = 3
    b = oiio.ImageBuf(s)
    b.set_pixels(oiio.ROI(), np.ascontiguousarray(a.astype(np.float32)))
    b.write(path)


def co_gian(a, w, h):
    """Đổi cỡ ảnh (màu nhân alpha trước để mép không lẫn nền)."""
    p = a.astype(np.float32).copy()
    p[..., :3] *= p[..., 3:]
    b = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], 4, oiio.FLOAT))
    b.set_pixels(oiio.ROI(), np.ascontiguousarray(p))
    r = oiio.ImageBufAlgo.resize(b, filtername="triangle", roi=oiio.ROI(0, w, 0, h, 0, 1, 0, 4)).get_pixels(oiio.FLOAT).astype(float)
    r[..., :3] = np.where(r[..., 3:] > 1e-4, r[..., :3] / np.maximum(r[..., 3:], 1e-4), 0)
    return np.clip(r, 0, 1)


def _lan(v, dx, dy, o):
    """Dời mảng 2 chiều, chỗ hở điền o."""
    r = np.full_like(v, o)
    H, W = v.shape
    r[max(dy, 0):H + min(dy, 0), max(dx, 0):W + min(dx, 0)] = v[max(-dy, 0):H + min(-dy, 0), max(-dx, 0):W + min(-dx, 0)]
    return r


def min_mang(l, a, r):
    """Lọc Kuwahara: xoá vân nhỏ, giữ mép. l: OKLab (H,W,3), a: độ đặc."""
    def tich(v):
        return np.pad(v.cumsum(0).cumsum(1), ((1, 0), (1, 0)))

    H, W = a.shape
    a = np.maximum(a, 1e-3)
    T = [tich(v) for v in (a, *(a * l[..., i] for i in range(3)), a * l[..., 0] ** 2)]
    y, x = np.arange(H), np.arange(W)
    tot, kq = np.full((H, W), 1e9), l.copy()
    for ya, yb in ((-r, 0), (0, r)):
        for xa, xb in ((-r, 0), (0, r)):
            y0, y1 = np.clip(y + ya, 0, H - 1), np.clip(y + yb, 0, H - 1) + 1
            x0, x1 = np.clip(x + xa, 0, W - 1), np.clip(x + xb, 0, W - 1) + 1
            S = [t[np.ix_(y1, x1)] - t[np.ix_(y0, x1)] - t[np.ix_(y1, x0)] + t[np.ix_(y0, x0)] for t in T]
            m = [s / S[0] for s in S[1:]]
            v = m[3] - m[0] ** 2 + 4e-3 * (S[0].max() - S[0]) / S[0].max()
            c = v < tot
            tot = np.where(c, v, tot)
            for i in range(3):
                kq[..., i] = np.where(c, m[i], kq[..., i])
    return kq


# ------------------------------------------------------------------ vẽ

def luoi(a, C, w, h, phu=0.42):
    """Mỗi điểm vẽ lấy màu chiếm nhiều chỗ nhất trong ô của nó. Trả chỉ số màu, -1 là trống."""
    n = len(C)
    W = np.array([0.85, 1.5, 1.5])
    k = np.full(a["dac"].shape, -1, np.int32)
    co = a["dac"] > 0
    k[co] = gan(a["lab"][co] * W, C * W)
    dem = np.zeros((h, w, n))
    for i in range(n):
        dem[..., i] = ((k == i) * a["dac"]).reshape(h, SIEU, w, SIEU).sum((1, 3))
    r = dem.argmax(-1)
    r[a["dac"].reshape(h, SIEU, w, SIEU).mean((1, 3)) < phu] = -1
    return r


def don(k, C, lan=2):
    """Bỏ điểm lẻ loi: không có bạn cùng màu quanh nó thì theo màu đông nhất bên cạnh, trừ điểm nhấn rất sáng."""
    for _ in range(lan):
        o = np.stack([_lan(k, dx, dy, -1) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy])
        le = (k >= 0) & ((o == k).sum(0) == 0) & ((o >= 0).sum(0) >= 3)
        moi = k.copy()
        for y, x in zip(*np.nonzero(le)):
            q = o[:, y, x]
            v, c = np.unique(q[q >= 0], return_counts=True)
            m = v[c.argmax()]
            if np.linalg.norm((C[k[y, x]] - C[m]) * [1, 1.6, 1.6]) < 0.22:
                moi[y, x] = m
        k = moi
    roi = (k >= 0) & (np.stack([_lan(k, dx, dy, -1) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]) >= 0).sum(0).__eq__(0)
    k = k.copy()
    k[roi] = -1
    return k


def net_trong(net, co):
    """Nét bên trong từ độ sâu (tính bằng điểm vẽ) và số hiệu bộ phận. Trả độ sậm từng điểm, 0..1."""
    d, so = net["sau"], net["so"]
    m = np.zeros(co.shape)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        dn, dn2, dp = _lan(d, dx, dy, np.nan), _lan(d, 2 * dx, 2 * dy, np.nan), _lan(d, -dx, -dy, np.nan)
        nhay = d - dn                                       # điểm này lùi sau điểm bên cạnh bao nhiêu
        doc = np.fmax(np.abs(dn - dn2), np.abs(dp - d))
        doc = np.where(np.isnan(doc), 0, doc)
        with np.errstate(invalid="ignore"):
            m = np.maximum(m, np.where((nhay > 2.2) & (nhay > 2.4 * doc), np.clip(0.45 + nhay / 14, 0, 1), 0))
            sn = _lan(so, dx, dy, 0)
            m = np.maximum(m, np.where((so > 0) & (sn > 0) & (so != sn) & (nhay > 0.0) & (nhay <= 2.2), 0.32, 0))
    return np.where(co, m, 0)


def to(k, C, net=None, mau_mat=None):
    """Tô màu từ chỉ số, thêm nét trong, hắt sáng mép trên, sậm mép dưới, viền ngoài. Ảnh ra rộng hơn một điểm mỗi bên."""
    goc = lab(VIEN)
    k = np.pad(k, 2, constant_values=-1)
    co = k >= 0
    L = C[np.maximum(k, 0)].copy()
    tren, duoi = _lan(co, 0, 1, False), _lan(co, 0, -1, False)
    trai, phai = _lan(co, 1, 0, False), _lan(co, -1, 0, False)
    day = tren.astype(int) + duoi + trai + phai              # nét mảnh thì để nguyên
    s = co & ~tren & duoi & (day >= 2)
    t = co & tren & ~duoi & (day >= 2)
    mat = None
    if net is not None:
        m = net_trong({n: np.pad(net[n], 2, constant_values=o) for n, o in (("sau", np.nan), ("so", 0))}, co)
        if "mat" in net:
            mat = np.where(co, np.pad(net["mat"], 2), 0)
        sau_net = _lan(m, 0, 1, 0.0) > 0.4                   # điểm ngay dưới nét: mép trên của mảng phía trước
        s |= co & (_lan(m, 0, 1, 0.0) > 0.4) & (m < 0.2) & duoi & sau_net
        m = m[..., None] * 0.80
        dam = np.stack([np.minimum(L[..., 0], goc[0] + 0.30 * L[..., 0]), goc[1] * 0.4 + L[..., 1] * 0.7, goc[2] * 0.4 + L[..., 2] * 0.7], -1)
        L = np.where(co[..., None], L * (1 - m) + dam * m, L)
    L[s, 0] += 0.085
    L[s, 1:] *= 0.96
    L[t, 0] -= 0.075
    L[t, 2] -= 0.012
    if mat is not None:
        for i, (c, _, giu) in enumerate(mau_mat, 1):
            m = mat == i
            if m.any():
                sang = L[m, 0] - np.median(L[m, 0])
                L[m] = lab(np.array(c))
                L[m, 0] += giu * sang
    # viền: sẫm, ngả theo màu bên cạnh
    v = ~co & (tren | duoi | trai | phai)
    can, dem = np.zeros(L.shape), np.zeros(k.shape)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        m = _lan(co, dx, dy, False)
        for i in range(3):
            can[..., i] += np.where(m, _lan(L[..., i], dx, dy, 0.0), 0)
        dem += m
    can /= np.maximum(dem, 1)[..., None]
    if net is not None and "noi" in net:                     # viền sẫm quanh các bộ phận nổi (tinh thể, nụ hoa), vẽ lên vật phía sau
        bac = np.where(co, np.pad(net["noi"], 2), 0)
        v |= co & np.any([_lan(bac, dx, dy, 0) > bac for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))], 0)
    vien = np.empty(L.shape)
    vien[..., 0] = goc[0] + 0.10 * np.clip(can[..., 0] - 0.35, 0, 0.5)
    vien[..., 1:] = goc[1:] * 0.55 + can[..., 1:] * 0.38
    L = np.where(v[..., None], vien, L)
    r = np.zeros((*k.shape, 4))
    m = co | v
    r[m, :3] = rgb(L[m])
    r[m, 3] = 1
    return r[1:-1, 1:-1]


HUONG_SANG = np.array([-0.45, -0.55, 0.70])                 # nắng từ trên, bên trái, phía trước


def doc_net(path, ppm, cat=None):
    """Đọc goc_game_net.exr: độ sâu tính bằng điểm vẽ (ppm điểm mỗi mét), số hiệu bộ phận, độ hứng sáng."""
    lop = {}
    for i in range(oiio.ImageBuf(path).nsubimages):
        b = oiio.ImageBuf(path, i, 0)
        lop[b.spec().channelnames[0].split(".")[1]] = b.get_pixels(oiio.FLOAT)
    z = lop["Depth"][..., 0].astype(float)
    r = dict(sau=np.where(z > 1e4, np.nan, z * ppm), so=np.rint(lop["Object Index"][..., 0]).astype(np.int32),
             nang=lop["Normal"].astype(float) @ (HUONG_SANG / np.linalg.norm(HUONG_SANG)))
    return {k: v[cat] for k, v in r.items()} if cat else r


def thu_net(net, w, h, mau_mat=None):
    """Đưa lớp nét về lưới điểm vẽ: lấy điểm giữa ô (độ sâu lấy trung vị của năm điểm trong ô)."""
    H, W = net["sau"].shape
    def lay(v, ox, oy):
        y = np.clip(((np.arange(h) + oy) * H / h).astype(int), 0, H - 1)
        x = np.clip(((np.arange(w) + ox) * W / w).astype(int), 0, W - 1)
        return v[np.ix_(y, x)]
    d = np.stack([lay(net["sau"], ox, oy) for ox, oy in ((0.5, 0.5), (0.25, 0.25), (0.75, 0.25), (0.25, 0.75), (0.75, 0.75))])
    co = (~np.isnan(d)).sum(0)
    d = np.sort(d, 0)
    r = {}
    if "mat" in net:
        q = np.stack([lay(net["mat"], (i + 0.5) / 8, (j + 0.5) / 8) for i in range(8) for j in range(8)])
        r["mat"] = np.zeros((h, w), np.int32)
        for i, (_, phu, _) in enumerate(mau_mat, 1):
            r["mat"][(q == i).mean(0) >= (phu * TAY if phu <= 0.2 else phu)] = i     # mắt nhỏ hơn một điểm vẽ vẫn phải thấy
    if "noi" in net:
        r["noi"] = lay(net["noi"], 0.5, 0.5)
    return dict(r, sau=np.where(co > 0, np.take_along_axis(d, np.maximum(co - 1, 0)[None] // 2, 0)[0], np.nan), so=lay(net["so"], 0.5, 0.5))


def chuan(a, w, h, muc, min_=0.36, khoi=0.0, nang=None, **mau):
    """Chuẩn bị một ảnh cho lưới w x h: lấy mẫu dày, chỉnh màu, đậm khối theo hướng sáng, xoá vân nhỏ."""
    s = co_gian(a, w * SIEU, h * SIEU)
    dac = (s[..., 3] > 0.5).astype(float)
    l = to_mau(lab(s[..., :3]).reshape(-1, 3), muc, **mau).reshape(s.shape[0], s.shape[1], 3)
    if khoi and nang is not None:
        H, W = nang.shape
        n = nang[np.ix_(np.arange(h * SIEU) * H // (h * SIEU), np.arange(w * SIEU) * W // (w * SIEU))]
        l[..., 0] = np.clip(l[..., 0] + khoi * np.where(n == 0, 0, np.clip(n, -0.2, 1) - 0.42), 0.17, 0.985)
    return dict(lab=min_mang(l, s[..., 3], max(int(round(SIEU * min_)), 1)), dac=dac)


def sang_cua(a):
    return lab(a[a[..., 3] > 0.6][::7, :3])[:, 0]


def ve(a, w, h, n=18, C=None, muc=None, net=None, khoi=0.10, mau_mat=None, **o):
    """Vẽ một ảnh thành (h+2) x (w+2) điểm."""
    b = chuan(a, w, h, muc or muc_sang(sang_cua(a)), khoi=khoi, nang=net and net["nang"], **o)
    if C is None:
        C = bang_mau(b["lab"][b["dac"] > 0], n)
    return to(don(luoi(b, C, w, h), C), C, net and thu_net(net, w, h, mau_mat), mau_mat)


def phong(a, k):
    return a.repeat(k, 0).repeat(k, 1)


def sat(a):
    """Khung sát phần có hình."""
    m = a[..., 3] > 0.35
    y, x = np.nonzero(m.any(1))[0], np.nonzero(m.any(0))[0]
    return slice(y[0], y[-1] + 1), slice(x[0], x[-1] + 1)


def bieu_tuong(a, net=None, ppu=1.0, n=64, k=4, mau=20):
    """Biểu tượng túi đồ: n x n điểm vẽ, phóng to k lần (256 px, đúng Max Size lúc Unity nhập nên không bị co lại). ppu: điểm ảnh render mỗi mét."""
    c = sat(a)
    a = a[c]
    f = (n - 4) / max(a.shape[:2])
    net = net and doc_net(net, ppu * f, c)
    v = ve(a, max(int(round(a.shape[1] * f)), 1), max(int(round(a.shape[0] * f)), 1), mau, net=net)
    r = np.zeros((n, n, 4))
    y, x = (n - v.shape[0]) // 2, (n - v.shape[1]) // 2
    r[y:y + v.shape[0], x:x + v.shape[1]] = v
    return phong(r, k)


def mot_vat(a, ppu, pivot, mau=18, net=None):
    """Một vật đứng yên (điểm hái) vẽ ở PPM_QUAI điểm mỗi mét, một điểm ảnh một điểm vẽ. pivot: tâm xoay theo phần của ảnh render.
    Trả ảnh cắt sát hình và tâm xoay (điểm vẽ từ góc dưới trái), luôn rơi đúng góc một điểm để vật khớp với lưới điểm của nền."""
    t = round(ppu / PPM_QUAI * 3)                           # ba điểm vẽ ăn đúng chừng này điểm render
    H, W = a.shape[:2]
    px, py = pivot[0] * W, pivot[1] * H
    def le(truoc, sau):                                     # chừa lề: tâm xoay vào đúng góc ô, tổng là bội của t
        x = int(np.ceil(truoc / t) + 1) * t
        return round(x - truoc), int(np.ceil((sau + x) / t) + 1) * t
    trai, rong = le(px, W - px)
    duoi, cao = le(py, H - py)
    pad = ((cao - duoi - H, duoi), (trai, rong - trai - W))
    if net is not None:
        net = {n: np.pad(v, pad, constant_values=np.nan if n == "sau" else 0) for n, v in net.items()}
    w, h = rong // t * 3, cao // t * 3
    r = ve(np.pad(a, (*pad, (0, 0))), w, h, mau, net=net)[1:-1, 1:-1]
    ys, xs = np.nonzero(r[..., 3])
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    x, y = round((px + trai) / t * 3), round((py + duoi) / t * 3)
    return np.pad(r[y0:y1, x0:x1], ((1, 1), (1, 1), (0, 0))), x - int(x0) + 1, y - (h - int(y1)) + 1


def nhap(path, a, px, py):
    """Ghi ảnh, rồi sửa tâm xoay, số điểm mỗi mét, kiểu lọc trong tệp .meta nằm cạnh nó (nếu có)."""
    import re
    ghi(a, path)
    h, w = a.shape[:2]
    print(f"{os.path.basename(path)} {w}x{h}, tâm xoay x {px / w:.8f} y {py / h:.8f}")
    if os.path.exists(path + ".meta"):
        with open(path + ".meta", encoding="utf-8", newline="") as f:
            m = f.read()
        for mau, moi in ((r"spritePivot: \{.*?\}", f"spritePivot: {{x: {px / w:.8f}, y: {py / h:.8f}}}"), (r"spritePixelsToUnits: \S+", f"spritePixelsToUnits: {PPM_QUAI}"),
                         (r"filterMode: \d", "filterMode: 0"), (r"spriteMeshType: \d", "spriteMeshType: 0")):
            m, n = re.subn(mau, moi, m, count=1)
            assert n == 1, mau
        with open(path + ".meta", "w", encoding="utf-8", newline="") as f:
            f.write(m)


def diem_hai(src, out, only=None):
    """Sáu loại điểm hái của thế giới mở: ảnh render 128 điểm mỗi mét, tâm xoay trong diem_hai.json."""
    kho = json.load(open(os.path.join(src, "diem_hai.json"), encoding="utf-8"))
    for f in sorted(os.listdir(src)):
        if f.endswith(".png") and (not only or f[:-4] in only):
            nhap(os.path.join(out, f), *mot_vat(doc(os.path.join(src, f)), 128, tam_cua(kho, f[:-4])))


def tam_cua(kho, ten):
    k = kho[ten] if ten in kho else kho["sprites"][ten]
    return k["pivot"] if isinstance(k, dict) else k


def sect3d(src, out, only, mau=24):
    """Linh thảo, linh thạch của tông môn, render bằng diem_hai.py --tong-mon (<tên>/<tên>_Color.png, _net.exr, .json)."""
    for ten in only:
        d = os.path.join(src, ten)
        kho = json.load(open(os.path.join(d, ten + ".json"), encoding="utf-8"))
        a, net = doc(os.path.join(d, ten + "_Color.png")), doc_net(os.path.join(d, ten + "_net.exr"), PPM_QUAI)
        assert net["so"].shape == a.shape[:2]
        net["noi"] = np.zeros(a.shape[:2], np.int32)
        for so, bac in kho["noi"].items():
            net["noi"][net["so"] == int(so)] = bac
        r, px, py = mot_vat(a, kho["ppu"], kho["sprites"]["Color"]["pivot"], mau, net)
        h, w = r.shape[:2]
        os.makedirs(os.path.join(out, ten), exist_ok=True)
        nhap(os.path.join(out, ten, ten + "_Color.png"), r, px, py)
        kho = dict(ppu=PPM_QUAI, cameraElevationDeg=kho["cameraElevationDeg"], sprites=dict(Color=dict(pivot=[px / w, py / h], size=[w, h])),
                   spriteWidth=round(w / PPM_QUAI, 4), footprint=kho["footprint"], lights=kho["lights"])
        with open(os.path.join(out, ten, ten + ".json"), "w", encoding="utf-8", newline="\n") as f:
            json.dump(kho, f, indent=1, ensure_ascii=False)


# ------------------------------------------------------------------ tấm hình quái cử động

@lru_cache(maxsize=1)
def _dang(f):
    """Một dáng đủ mọi hướng, đã giải nén; các hướng của một dáng vẽ liền nhau nên chỉ đọc tệp một lần."""
    with np.load(f) as z:
        return {k: z[k] for k in z.files}


def _o(kh, m, dong, i, j):
    """Một ô (một dáng, một hướng) của khung thô: ảnh và lớp nét."""
    f = _dang(os.path.join(kh, f"{dong}_{i}.npz"))
    c = slice(None), slice(j * m["cw"], (j + 1) * m["cw"])
    k = 1.0 * m["ppu"] / m["tho"]
    them = {}
    if m["ten"] in MAT and "phan" in m:
        so = np.array([0] + [list(MAT[m["ten"]]).index(n) + 1 if n in MAT[m["ten"]] else 0 for n in m["phan"]])
        them["mat"] = so[f["so"][c]]
    a = f["mau"][c] / 255.0
    if m["ten"] in TRONG:
        mong = np.array([False] + [n in TRONG[m["ten"]][0] for n in m["phan"]])[f["so"][c]] & (a[..., 3] > 0.12) & (a[..., 3] < 0.97)
        a[mong, 3] = 1
        them["mong"] = mong
    return a, dict(them, sau=f["sau"][c].astype(float) * k, so=f["so"][c].astype(np.int32), nang=f["nang"][c].astype(float))


def _gon(a, net, tho):
    """Cắt ô sát hình, theo lưới điểm vẽ, chừa hai điểm vẽ mỗi bên. Trả thêm cỡ và chỗ của phần cắt, tính bằng điểm vẽ."""
    y, x = sat(a)
    H, W = a.shape[0] // tho, a.shape[1] // tho
    y0, x0 = max(y.start // tho - 2, 0), max(x.start // tho - 2, 0)
    y1, x1 = min(-(-y.stop // tho) + 2, H), min(-(-x.stop // tho) + 2, W)
    c = slice(y0 * tho, y1 * tho), slice(x0 * tho, x1 * tho)
    return a[c], {k: v[c] for k, v in net.items()}, x1 - x0, y1 - y0, x0, y0


def _mau_o(viec):
    a, _ = _o(*viec)
    return sang_cua(a)[::3]


def _chuan_o(viec):
    (kh, m, d, i, j), muc, o = viec
    a, net, w, h, *_ = _gon(*_o(kh, m, d, i, j), m["tho"])
    b = chuan(a, w, h, muc, nang=net["nang"], **o)
    x = b["lab"][b["dac"] > 0]
    return x[np.random.default_rng(i * 8 + j).choice(len(x), min(len(x), 600), replace=False)]


def _ve_o(viec):
    (kh, m, d, i, j), muc, C, o = viec
    a, net, w, h, x, y = _gon(*_o(kh, m, d, i, j), m["tho"])
    v = ve(a, w, h, C=C, muc=muc, net=net, mau_mat=list(MAT.get(m["ten"], {}).values()), **o)
    if "mong" in net:
        t = m["tho"]
        v[1:-1, 1:-1, 3][net["mong"].reshape(h, t, w, t).mean((1, 3)) > 0.4] *= TRONG[m["ten"]][1]
    r = np.zeros((m["ch"] // m["tho"] + 2, m["cw"] // m["tho"] + 2, 4))
    r[y:y + h + 2, x:x + w + 2] = v
    return r


NOC, BUI, BAO, NUOC = ([np.array([int(c[i:i + 2], 16) for i in (0, 2, 4)]) / 255 for c in b] for b in (
    ("12260f", "2f6a14", "5aa01c", "93d42a", "d6f56a", "f6ffd0"), ("2e231c", "5a4632", "7d6446", "a58a63", "c9b189", "e6d5b0"),
    ("33290c", "6f6018", "a39327", "d2c13c", "eee47c", "fffbd6"), ("0d2b3c", "1c5a78", "2f8fa6", "62c3cc", "b2ecea", "f6ffff")))


def _tam_noc(w, h, *hinh, mau=NOC):
    """Vẽ các đốm nọc, đốm bụi (x, y, rx, ry, bậc sáng cao nhất), y đi lên từ mép dưới: mỗi đốm có viền sẫm, sáng dần về trên trái.
    Số đo tính theo 48 điểm mỗi mét, ảnh ra theo PPM_QUAI."""
    w, h = int(np.ceil(w * TAY)), int(np.ceil(h * TAY))
    hinh = [(cx * TAY, cy * TAY, max(rx * TAY, 0.75), max(ry * TAY, 0.75), cao) for cx, cy, rx, ry, cao in hinh]
    y, x = np.mgrid[:h, :w]
    y = h - 1 - y
    bac = np.full((h, w), -1)
    for cx, cy, rx, ry, cao in hinh:
        f = np.hypot((x - cx) / rx, (y - cy) / ry)
        g = np.hypot((x - cx + 0.32 * rx) / rx, (y - cy - 0.35 * ry) / ry)
        m = f <= 1
        bac[m] = np.maximum(bac, np.clip(np.where(g < 0.22, 5, np.where(g < 0.5, 4, np.where(g < 0.85, 3, 2))), 1, cao))[m]
    co = bac >= 0
    vien = ~co & np.any([_lan(co, dx, dy, False) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))], 0)
    bac[co & ~_lan(co, 0, -1, False)] = 1                   # mép dưới sậm
    a = np.zeros((h, w, 4))
    for i, c in enumerate(mau):
        a[bac == i] = (*c, 1)
    a[vien] = (*mau[0], 1)
    return a


def noc_doc():
    """Giọt nọc đang bay (noc, bốn khung, tâm ở giữa) và vũng nọc toé ra trên đất (vung, sáu khung, nhìn chúc 30° nên bẹt một
    nửa, tâm ở giữa vũng). Trả về danh sách (động tác, khung, ảnh, tâm x, tâm y tính từ mép dưới), đơn vị điểm vẽ."""
    r = []
    for i, (rx, ry, dx, dy) in enumerate(((4.2, 4.2, 0, 0), (4.8, 3.6, 1, 0), (4.0, 4.4, 0, 1), (3.6, 4.8, -1, 0))):
        r.append(("noc", i, _tam_noc(19, 19, (9 + dx * 5.5, 9 - 5 + dy, 1.5, 1.5, 3), (9 - 5.2, 9 + 4 - dy, 1.2, 1.2, 3), (9, 9, rx, ry, 5)), 9.5 * TAY, 9.5 * TAY))
    g = np.random.default_rng(5)
    goc = np.sort(g.uniform(0, 2 * np.pi, 9)) + np.linspace(0, 0.4, 9)
    xa, to, len_ = g.uniform(0.75, 1.0, 9), g.uniform(0.7, 1.3, 9), g.uniform(0.6, 1.0, 9)
    W, H, cx, cy = 79, 60, 39, 18
    for i, (R, cao, day, giot) in enumerate(((9, 0.30, 1.0, 2.6), (19, 0.85, 0.75, 2.4), (27, 1.0, 0.55, 2.1), (31, 0.62, 0.42, 1.8), (32, 0.12, 0.34, 1.4), (32, 0, 0.30, 0))):
        # vũng: vài đốm bẹt chồng nhau; càng loang càng mỏng, sẫm lại
        hinh = [(cx + R * 0.62 * xa[k] * np.cos(goc[k]), cy + R * 0.31 * xa[k] * np.sin(goc[k]), R * 0.36 * to[k] + 1.5, (R * 0.36 * to[k] + 1.5) / 2, 3 if i < 3 else 2)
                for k in range(9)] + [(cx, cy, R * 0.72, R * 0.36, 4 if i < 3 else 3)]
        # giọt văng lên quanh miệng vũng
        if giot:
            hinh += [(cx + R * 1.08 * xa[k] * np.cos(goc[k]), cy + R * 0.54 * xa[k] * np.sin(goc[k]) + 24 * cao * len_[k], giot * to[k], giot * to[k], 5) for k in range(9)]
        if i >= 3:                                          # bọt sủi
            hinh += [(cx + x, cy + y, q, q * 0.8, 5) for x, y, q in ((-9, 2, 2.2), (6, -3, 2.6), (13, 3, 1.7), (-2, 5, 1.6), (-15, -2, 1.5))[i - 3:]]
        r.append(("vung", i, _tam_noc(W, H, *hinh), (cx + 0.5) * TAY, (cy + 0.5) * TAY))
    return r


def bui_dat(c=1.0, n=15):
    """Bụi đất toé thành vòng dưới tay Thụ Yêu (bui, sáu khung, nhìn chúc 30° nên bẹt một nửa, tâm ở giữa vòng): cuộn lên rồi lan
    ra, nhỏ dần; vài hòn đất văng cao hơn. c: cỡ so với bụi của Thụ Yêu."""
    g = np.random.default_rng(9)
    goc = np.arange(n) * 2 * np.pi / n + g.uniform(-0.15, 0.15, n)
    xa, to, cao = g.uniform(0.86, 1.08, n), g.uniform(0.75, 1.25, n), g.uniform(0.5, 1.0, n)
    W, H, cx, cy = int(156 * c) | 1, int(96 * c), int(78 * c), int(40 * c)
    r = []
    for i, (R, q, nang, dat) in enumerate(((22, 9.5, 2, 7), (38, 10.5, 5, 22), (50, 9.0, 8, 31), (58, 7.0, 10, 28), (64, 4.6, 12, 14), (68, 2.4, 13, -1))):
        hinh = []
        R, q, nang, dat = R * c, q * (0.35 + 0.65 * c), nang * c, dat * c
        for k in sorted(range(n), key=lambda k: -np.sin(goc[k])):        # xa vẽ trước
            x, y = cx + R * xa[k] * np.cos(goc[k]), cy + R * 0.5 * xa[k] * np.sin(goc[k]) + nang * cao[k]
            hinh.append((x, y, q * to[k], q * to[k] * 0.78, 4))
            if dat > 0 and k % 2 == 0:
                hinh.append((x * 0.8 + cx * 0.2, y + dat * cao[k], 1.7 * to[k], 1.7 * to[k], 2))
        r.append(("bui", i, _tam_noc(W, H, *hinh, mau=BUI), (cx + 0.5) * TAY, (cy + 0.5) * TAY))
    return r


def may_bao_tu(R=77, n=15):
    """Đám mây bào tử Nấm Yêu nổ ra (bán kính 1,6 m, tâm ở giữa): khung 0–2 bung ra, 3–6 lởn vởn (lặp), 7–9 tan. Hai lớp: bao là
    màn bụi mỏng cùng các cụm phía xa, vẽ dưới mọi người; baot là các cụm phía gần và hạt bào tử bay, vẽ trước mọi người."""
    g = np.random.default_rng(12)
    goc = np.arange(n) * 2 * np.pi / n + g.uniform(-0.12, 0.12, n)
    xa, to, pha = g.uniform(0.84, 1.0, n), g.uniform(0.8, 1.25, n), g.uniform(0, 2 * np.pi, n)
    hat = np.stack([g.uniform(-0.85, 0.85, 34), g.uniform(-0.8, 0.8, 34), g.uniform(0, 1, 34)], 1)
    hat = hat[np.hypot(hat[:, 0], hat[:, 1]) < 0.9]
    W, H, cx, cy = 2 * R + 37, R + 73, R + 18, R // 2 + 16
    cao, rong = int(np.ceil(H * TAY)), int(np.ceil(W * TAY))
    y, x = np.mgrid[:cao, :rong]
    o4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]])[(cao - 1 - y) % 4, x % 4] / 16.0
    x, y = (x + 0.5) / TAY - 0.5, (cao - 0.5 - y) / TAY - 0.5
    r = []
    for i, (q, cum, day) in enumerate(((0.36, 13, 0.62), (0.70, 14, 0.52), (0.94, 12, 0.44)) + ((1.0, 10.5, 0.40),) * 4 + ((1.02, 7.5, 0.30), (1.04, 5, 0.20), (1.05, 2.6, 0.10))):
        t = 2 * np.pi * (i - 3) / 4
        lop = {}
        for ten, gan in (("bao", False), ("baot", True)):
            hinh = []
            for k in sorted(range(n), key=lambda k: -np.sin(goc[k])):
                s = np.sin(goc[k])
                if (s < -0.12) != gan:
                    continue
                a = goc[k] + 0.05 * np.sin(t + pha[k])
                c = max(cum * to[k] * (1 + 0.10 * np.cos(t + pha[k])), 1.6)
                px, py = cx + R * q * xa[k] * np.cos(a), cy + R * 0.5 * q * xa[k] * np.sin(a) + 3 + 2 * np.sin(t + pha[k]) + max(i - 6, 0) * 3
                hinh += [(px, py, c, c * 0.72, 4), (px + c * 0.75, py - c * 0.12, c * 0.6, c * 0.44, 4), (px - c * 0.7, py - c * 0.16, c * 0.55, c * 0.4, 3)]
            a = _tam_noc(W, H, *hinh, mau=BAO)
            a[..., 3] *= 0.86 if i < 7 else (0.75, 0.6, 0.5)[i - 7]
            if not gan:                                     # màn bụi: phẳng màu, mép tan bằng chấm xen kẽ
                f = np.hypot((x - cx) / (R * q), (y - cy) / (R * 0.5 * q))
                m = (a[..., 3] == 0) & (f < 1) & (o4 < 2.6 * (1 - f) + 0.12)
                a[m] = (*BAO[2], day * 0.8)
                m &= np.sin(x * 0.11 + 2.2 * np.sin(y * 0.16 + t) + pha[0]) + np.sin(y * 0.33 - t + x * 0.05) > 0.75
                a[m] = (*BAO[3], day)
            else:                                           # hạt bào tử: hai điểm vẽ, bay lên rồi lặp lại
                for u, v, h in hat:
                    h = (h + i / 4.0) % 1
                    if i > 6 and h > 0.75 - 0.2 * (i - 6):
                        continue
                    px, py = int((cx + u * R * q) * TAY), int((cy + v * R * 0.5 * q + 4 + 30 * h) * TAY)
                    a[cao - 1 - py, px] = (*BAO[5 if h < 0.6 else 4], 1)
            lop[ten] = a
        r += [(k, i, v, (cx + 0.5) * TAY, (cy + 0.5) * TAY) for k, v in lop.items()]
    return r


def song_nuoc():
    """Một ngọn sóng của Hồ Quy (song): khung 0–3 cuộn (lặp), 4–6 vỡ ra thành bọt. Game xếp nhiều ngọn thành vòng lan ra."""
    r = []
    for i in range(7):
        t = 2 * np.pi * i / 4
        if i < 4:
            c = 1 + 0.10 * np.sin(t)
            hinh = [(20, 6, 15, 5.5, 2), (11, 9, 7, 6 * c, 3), (29, 9, 7, 6 * (2 - c), 3), (20, 13, 9.5, 9.5 * c, 4)]
            bot = [(20 + 4 * np.sin(t), 22 * c, 4.6, 3, 5), (13 - 2 * np.cos(t), 16, 3.2, 2.2, 5), (28 + 2 * np.sin(t + 1), 16, 3.4, 2.3, 5)]
        else:
            k = i - 3
            hinh = [(20, 5, 16 + k, 5 - k, 3), (20, 8, 11 - 2.5 * k, 7.5 - 2 * k, 4)]
            bot = [(20 + q * (7 + 3.5 * k), 9 + h - k * 2, 2.6 - 0.6 * k, 2.2 - 0.5 * k, 5) for q, h in ((-1.5, 2), (-0.6, 9), (0.3, 12), (1.0, 7), (1.7, 1))]
        r.append(("song", i, _tam_noc(41, 36, *hinh, *bot, mau=NUOC), 20.5 * TAY, 5.5 * TAY))
    return r


THEM = dict(DocChu=noc_doc, ThuYeu=bui_dat, LinhTho=lambda: bui_dat(0.36, 9), NamYeu=may_bao_tu,
            HoQuy=lambda: bui_dat(0.9) + song_nuoc())       # hình vẽ tay xếp chung vào tấm ảnh của loài


def quai_dong(kh, out, n=22, phong_=1, **o):
    """Vẽ mọi khung thô do quai_dong.py --pixel để lại, một bảng màu chung, xếp thành <Tên>.png và <Tên>.json."""
    from multiprocessing import Pool
    m = json.load(open(os.path.join(kh, "_khung.json"), encoding="utf-8"))
    m["tho"] = m["ppu"] // PPM_QUAI                         # mỗi điểm vẽ gộp chừng này điểm render mỗi cạnh
    o = dict(dict(khoi=0.12, dam=1.25), **o)
    viec = [(kh, m, d, i, j) for d, so in m["dong"].items() for i in range(so) for j in range(len(m["huong"]))
            if os.path.exists(os.path.join(kh, f"{d}_{i}.npz")) and (d not in m.get("mot", ()) or m["huong"][j] == 0)]
    with Pool(min(4, os.cpu_count() or 1)) as p:
        muc = muc_sang(np.concatenate(p.map(_mau_o, viec[::5], chunksize=4)))
        C = bang_mau(np.concatenate(p.map(_chuan_o, [(v, muc, o) for v in viec[::3]], chunksize=3)), n)
        anh = p.map(_ve_o, [(v, muc, C, o) for v in viec], chunksize=8)
    khung = []
    for (_, _, d, i, j), a in zip(viec, anh):
        ys, xs = np.nonzero(a[..., 3])
        y0, y1, x0, x1 = ys.min() - 1, ys.max() + 2, xs.min() - 1, xs.max() + 2
        a = np.pad(a, ((1, 1), (1, 1), (0, 0)))[y0 + 1:y1 + 1, x0 + 1:x1 + 1]
        # tâm xoay: ảnh vẽ rộng hơn ô một điểm mỗi bên
        khung.append((d, i, m["huong"][j], phong(a, phong_), float(m["px"] / m["tho"] + 1 - x0) * phong_, float(y1 - m["py"] / m["tho"] - 1) * phong_))
    for d, i, a, px, py in THEM[m["ten"]]() if m["ten"] in THEM else ():
        khung.append((d, i, 0, phong(a, phong_), px * phong_, py * phong_))
    co = [k[3].shape[:2] for k in khung]

    def xep(rong):
        cho, x, y, cao = [None] * len(co), 0, 0, 0
        for i in sorted(range(len(co)), key=lambda i: -co[i][0]):
            h, w = co[i]
            if x + w > rong:
                x, y, cao = 0, y + cao, 0
            cho[i] = (x, y)
            x, cao = x + w, max(cao, h)
        return cho, -(-(y + cao) // 4) * 4

    rong, (cho, cao) = min(((w, xep(w)) for w in range(1024, 8193, 256)), key=lambda v: (max(v[0], v[1][1]) > 4096, max(v[0], v[1][1]) > 8192, v[0] * v[1][1], abs(v[0] - v[1][1])))
    tam, ds = np.zeros((cao, rong, 4)), []
    for (d, i, k, a, px, py), (x, y) in zip(khung, cho):
        h, w = a.shape[:2]
        tam[y:y + h, x:x + w] = a
        ds.append(dict(clip=d, index=i, facing=k, x=x, y=cao - y - h, w=w, h=h, px=px, py=py))
    ghi(tam, os.path.join(out, m["ten"] + ".png"))
    with open(os.path.join(out, m["ten"] + ".json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(dict(ppu=m["ppu"] // m["tho"] * phong_, width=rong, height=cao, frames=ds), f, separators=(",", ":"))
    print(f"TAM {m['ten']} {rong}x{cao}, {len(ds)} khung, {len(C)} màu")


def main():
    viec, src, out = sys.argv[1], *map(os.path.abspath, sys.argv[2:4])
    opt = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[4:] if a.startswith("--")}
    only = opt["only"].split(",") if "only" in opt else None
    os.makedirs(out, exist_ok=True)
    if viec in ("vat_pham", "quai"):
        nets = os.path.abspath(opt.get("net", src))
        for ma in sorted(os.listdir(src)):
            f, g = os.path.join(src, ma, "goc_game.png"), os.path.join(nets, ma, "goc_game_net.exr")
            if not os.path.exists(f) or only and ma not in only:
                continue
            g = g if os.path.exists(g) else None
            ppu = json.load(open(os.path.join(src, ma, "thong_tin.json")))["ppu_goc"]
            a = doc(f)
            if viec == "vat_pham":
                r = bieu_tuong(a, g, ppu)
            else:
                c = sat(a)
                a, s = a[c], PPM_QUAI / ppu
                r = ve(a, round(a.shape[1] * s), round(a.shape[0] * s), 24, net=g and doc_net(g, PPM_QUAI, c))
            ghi(r, os.path.join(out, ma + ".png"))
    elif viec == "diem_hai":
        diem_hai(src, out, only)
    elif viec == "sect3d":
        sect3d(src, out, only or ["LinhThao", "LinhThach", "LinhThachCan"])
    elif viec == "quai_dong":
        quai_dong(src, out)
    else:
        raise SystemExit("việc: vat_pham, quai, quai_dong, diem_hai, sect3d")


if __name__ == "__main__":
    main()
