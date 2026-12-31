"""Lớp ánh sáng của cảnh pixel (bước 4, làm sau pixel_canh.py): để Unity tự chiếu nắng, đổ bóng theo giờ trong ngày.

    <Blender>/5.3/python/bin/python.exe Tools/Blender/pixel_sang.py <thư mục lớp thô> <thư mục cây> <thư mục ra>
        --vung=bach_duoc [--sang=bach_duoc] [--only=-1_7,0_8] [--luong=6] [--soat]

Chạy the_gioi_lop.py -- <thư mục lớp thô> --day=<vùng> trước (độ dày công trình, day_<vùng>.npz).
--sang là mọi vùng đã có lớp này (mặc định chỉ --vung). Thêm một vùng thì xuất lại N_ của các vùng giáp nó với danh sách mới.

Ra <vùng>/Tiles/ hai ảnh cho mỗi ô, cùng lưới 768 x 768 với A_:
    G_<ô>.png   màu gốc: cùng nét vẽ với A_ nhưng không có bóng nắng vẽ sẵn, mọi chỗ như đang ở ngoài nắng
    N_<ô>.png   R, G: hướng mặt trong khung màn hình (phải, lên), 63 nấc x 4, giữa là 31; mặt nào cũng quay về camera nên
                thành phần thứ ba tự suy ra. Hai bit cuối của R rồi G: nấc độ dày 0..15 của vật về phía sau (DAY), để cột đổ
                bóng mảnh, nón nấm đổ bóng tròn. B: vật liệu x 64 (0 đất, 1 tán lá, 2 cỏ hoa thấp, 3 vật cứng) cộng phần ánh
                sáng mới 0..63: 63 trong lòng vùng, về 0 ở mép ô giáp vùng chưa có lớp này để hai bên nối liền

Vẽ bằng chính hàm của pixel_canh.py từ cùng lớp thô nên khớp A_ từng điểm; --soat vẽ lại cả A_ rồi so với ảnh trong
Assets/Art/TheGioi để chắc lớp thô còn đúng với cảnh đang dùng.
"""
import json
import os
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pixel_canh as pc  # noqa: E402
from pixel_canh import C30, G, GOC, N, O, S30  # noqa: E402

TAN = ("green", "maple", "cherry", "pine", "yeu", "forest", "forest_b", "forest_c", "dai_co_thu", "dai_hoa")     # có tán lá
THAP = ("reu", "co", "hoa", "duong_xi", "lau")                                          # cây cỏ thấp
DAY = .35 * 45 ** (np.arange(16) / 15)      # mét của từng nấc độ dày, .35 tới 15,75 (SunLight.hlsl, SunDepth)
HO = .9              # khe hở trong vật tới chừng này mét vẫn tính là liền (mái chìa ra trước vách)
MEP = 5.0            # ánh sáng mới chuyển dần sang cách cũ trong chừng này mét màn hình tính từ ô của vùng chưa có


def huong_hinh(a, la):
    """Hướng mặt của một hình cây, đá vẽ sẵn: phồng theo hình bao, thêm nổi theo sáng tối đã vẽ."""
    m = a[..., 3] > .5
    e, p = np.zeros(m.shape), np.pad(m, 1)
    for _ in range(26 if la else 14):
        e += p[1:-1, 1:-1]
        p = p & np.roll(p, 1, 0) & np.roll(p, -1, 0) & np.roll(p, 1, 1) & np.roll(p, -1, 1)
    r = e.max() + 1
    h = np.sqrt(np.clip(1 - (1 - e / r) ** 2, 0, 1)) * r

    def mo(x, n):
        for _ in range(n):
            x = (x + np.roll(x, 1, 0) + np.roll(x, -1, 0) + np.roll(x, 1, 1) + np.roll(x, -1, 1)) / 5
        return x
    sang = (a[..., :3] * [.3, .59, .11]).sum(-1) * m
    h = mo(h, 2) + (14 if la else 9) * mo(sang, 3) / (mo(m.astype(float), 3) + 1e-3)
    gy, gx = np.gradient(h)
    n = np.stack([-gx, gy, np.full(h.shape, .85 if la else .7)], -1)                    # phải, lên, về camera
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def dam(vat, sau):
    """Vật dày bao nhiêu mét về phía sau chỗ camera thấy. Ảnh chỉ có mặt trước, nên coi vật tròn: sâu bằng dây cung ngang ở
    hàng điểm đó, và không quá hai lần bề cao (xà ngang dài mà mảnh). Hết vật hay độ sâu nhảy bậc là hết một dây cung."""
    def chay(truc):
        n = vat.shape[truc]
        i = np.arange(n).reshape((-1, 1) if truc == 0 else (1, -1))
        cat = np.ones(vat.shape, bool)
        k = (slice(1, None), slice(None)) if truc == 0 else (slice(None), slice(1, None))
        cat[k] = (np.diff(vat, axis=truc) != 0) | (np.abs(np.diff(sau, axis=truc)) > .35)
        dau = np.maximum.accumulate(np.where(cat, i, 0), truc)
        het = np.ones(vat.shape, bool)
        het[(slice(None, -1), slice(None)) if truc == 0 else (slice(None), slice(None, -1))] = cat[k]
        cuoi = np.flip(np.minimum.accumulate(np.flip(np.where(het, i, n), truc), truc), truc)
        return i - dau + .5, cuoi - i + .5
    a, b = chay(1)
    c, d = chay(0)
    return np.minimum(2 * np.sqrt(a * b) / G / C30, (c + d) / G / S30)


def day_that(D, x, d, v):
    """Đo trên model (day_<vùng>.npz của the_gioi_lop.py --day): từ điểm thấy được (x, độ sâu d, cao v trên màn hình) đi tiếp
    theo tia nhìn được bao nhiêu mét thì ra khỏi đất, khỏi nhà kín. Nhà ráp từ hàng chục mảnh mỏng, đo từng mảnh thì hụt."""
    goc_x, goc_y, o = D["luoi"]
    H = D["dat"]
    het, mo = np.zeros(x.shape), np.ones(x.shape, bool)
    d = np.minimum(d, 500)
    khoi = []
    for i, X, Y, Z, goc, s in D["vat"]:
        lo, c = D[f"goc{int(i)}"][:3], D[f"goc{int(i)}"][3]
        dac = D[f"dac{int(i)}"]
        b = float(np.linalg.norm(np.maximum(np.abs(lo), np.abs(lo + np.array(dac.shape) * c)))) * s
        # đi theo tia nhìn thì x, v giữ nguyên: mỗi công trình chỉ dính một khung điểm ảnh
        cot, hang = np.nonzero(np.abs(x[0] - X) < b)[0], np.nonzero(np.abs(v[:, 0] - (S30 * Y + C30 * Z)) < b)[0]
        if len(cot) and len(hang):
            khung = slice(hang[0], hang[-1] + 1), slice(cot[0], cot[-1] + 1)
            khoi.append((khung, X, Y, Z, np.cos(goc), np.sin(goc), s, lo, c, dac, b))
    for t in np.arange(.15, DAY[-1], .3):
        y, z = S30 * v + C30 * (d + t), C30 * v - S30 * (d + t)
        fx, fy = (x - goc_x) / o - .5, (y - goc_y) / o - .5
        i, j = np.clip(fx.astype(int), 0, H.shape[1] - 2), np.clip(fy.astype(int), 0, H.shape[0] - 2)
        a, b = np.clip(fx - i, 0, 1), np.clip(fy - j, 0, 1)
        cao = (H[j, i] * (1 - a) + H[j, i + 1] * a) * (1 - b) + (H[j + 1, i] * (1 - a) + H[j + 1, i + 1] * a) * b
        trong = z < cao - .03
        for khung, X, Y, Z, co, si, s, lo, c, dac, b in khoi:
            q = np.nonzero(mo[khung] & ~trong[khung] & (np.abs(y[khung] - Y) < b) & (np.abs(z[khung] - Z) < b))
            if not len(q[0]):
                continue
            q = q[0] + khung[0].start, q[1] + khung[1].start
            dx, dy = x[q] - X, y[q] - Y
            k = np.floor((np.stack([co * dx + si * dy, co * dy - si * dx, z[q] - Z], -1) / s - lo) / c).astype(int)
            ok = ((k >= 0) & (k < dac.shape)).all(-1)
            k = np.where(ok[:, None], k, 0)
            trong[q] = ok & dac[k[:, 0], k[:, 1], k[:, 2]]
        mo &= t - het < HO
        het = np.where(mo & trong, t + .15, het)
        if not mo.any():
            break
    return het


def mem_huong(n, vat, lan=3):
    """Vân nổi làm hướng mặt của tường, mái lấm tấm: trộn với điểm bên cạnh cùng vật, cùng chiều."""
    for _ in range(lan):
        t = n.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            q = np.roll(n, (dy, dx), (0, 1))
            t += q * ((np.roll(vat, (dy, dx), (0, 1)) == vat) & ((q * n).sum(-1) > .8))[..., None]
        n = t / np.maximum(np.linalg.norm(t, axis=-1, keepdims=True), 1e-6)
    return n


def man(n):
    """Hướng thế giới (đông, bắc, lên trời) sang khung màn hình (phải, lên, về camera)."""
    return np.stack([n[..., 0], S30 * n[..., 1] + C30 * n[..., 2], S30 * n[..., 2] - C30 * n[..., 1]], -1)


def dan_huong(huong, vat, day, mem, ds, cay, u0, v0):
    """Dán hướng mặt, vật liệu, độ dày của cây đá đúng chỗ pixel_canh.dan đã dán hình."""
    for k, x, y, z, _, s, oid, ghost, soft, *dat in sorted(ds, key=lambda q: -(C30 * q[2] - S30 * q[3])):
        r = pc.tim_hinh(k, s, dat[0] if dat else 0)
        if r is None:
            continue
        hat = zlib.crc32(f"{x:.2f} {y:.2f}".encode())
        a, ax, ay = cay.hinh(*r, hat) if soft else pc.hinh_vua(cay, r, hat, x, y, z)
        px, py = int(np.floor((x - u0) * G)) - ax, int(np.floor((v0 + O - (S30 * y + C30 * z)) * G)) - ay
        h, w = a.shape[:2]
        x0, y0, x1, y1 = max(px, 0), max(py, 0), min(px + w, N), min(py + h, N)
        if x0 >= x1 or y0 >= y1:
            continue
        tan, nho = r[0] in TAN, r[0] in THAP
        bui = r[0].startswith("bui")
        n = np.broadcast_to(man(np.array([0, -.35, .94])), a.shape[:2] + (3,)) if nho else huong_hinh(a, tan or bui)
        la = (a[..., 3] > .5).astype(int)
        t = dam(la, np.zeros(la.shape))
        tron = pc.tan_tron(r[0], a, ax, ay)
        if tron is not None:
            t = tron[1]
        cat = slice(y0 - py, y1 - py), slice(x0 - px, x1 - px)
        a, n, t = a[cat], n[cat], t[cat]
        dv = (ay - np.arange(y0 - py, y1 - py) - .5) / G
        d = pc.do_sau_hinh(dv, y, z, r[0].startswith("dai_")) - (.25 if nho or r[0] == "cuoi" or soft else 0)
        d = np.broadcast_to(d[:, None], a.shape[:2])
        q = slice(y0, y1), slice(x0, x1)
        m = (a[..., 3] > .5) & (d < mem[q])
        mem[q][m], huong[q][m], day[q][m] = d[m], n[m], t[m]
        c = a[..., :3]
        go = (c[..., 0] > c[..., 1]) & (c[..., 1] > c[..., 2]) & (r[0] != "maple") if tron is None else tron[2][cat]
        vat[q][m] = np.where(go[m], 3, 1) if tan or bui else 2 if nho else 3


def phan_sang(n, cu):
    """Phần ánh sáng mới của từng điểm trong ô n: 0 ở mép giáp các ô `cu` (vùng chưa có lớp này), 1 khi cách MEP mét."""
    r, c = map(int, n.split("_"))
    j, i = (np.mgrid[:N, :N] + .5) / G
    x, y, xa = i, O - j, np.full((N, N), 1e9)                          # mét màn hình tính từ góc dưới trái ô
    for m in cu:
        rm, cm = map(int, m.split("_"))
        if max(abs(rm - r), abs(cm - c)) > 1:
            continue
        x0, y0 = (cm - c) * O, (rm - r) * O
        dx, dy = np.maximum(np.maximum(x0 - x, x - x0 - O), 0), np.maximum(np.maximum(y0 - y, y - y0 - O), 0)
        xa = np.minimum(xa, np.hypot(dx, dy))
    t = np.clip(xa / MEP, 0, 1)
    return t * t * (3 - 2 * t)


def ve_o(viec):
    n, ra, soat, cu = viec
    K = pc.KHO
    canh = K["canh"]
    r, c = map(int, n.split("_"))
    u0, v0, le = c * O - 80, r * O - 40, canh.get("le", 0)
    p = os.path.join(K["lop"], f"{n}_A")
    L = dict(np.load(p + ".npz"))
    so = np.load(p + "_so.npy") if os.path.exists(p + "_so.npy") else np.zeros(L["chat"].shape, int)
    q = slice(le, le + N)
    hinh = {}
    for ten in ("G", "A") if soat else ("G",):
        T = dict(L)
        if ten == "G":
            T["nang"] = np.full_like(L["nang"], pc.NANG)
        mau, sau, sh, them = pc.ve(T, so, u0, v0, K["D"], canh["chat"], K["tb"], le, canh.get("nha", ()), canh["mau"])
        ds = [e for e in canh["vat"] if pc.gan_o(e, u0, v0)]
        ds += pc.bo_nuoc(them["kieu"], sau, le, u0, v0)
        sau_le = sau
        mau, sau, sh = mau[q, q].copy(), sau[q, q].copy(), sh[q, q].copy()
        mem = sau.copy()
        pc.dan(mau, sau, sh, ds, K["C"], u0, v0, mem, np.zeros((N, N)))
        hinh[ten] = mau
        if ten == "G":
            kieu, mem_g, sau_g, vat_ds, rong = them["kieu"], mem, sau, ds, sau_le
            huong_g = them["huong"].astype(float)
    # mặt đất lấy hướng sườn dốc thật, không phải mặt phẳng
    P = pc.chon(L, so)
    doc = np.stack([pc.trung_vi(P["huong"][..., k].astype(float)) for k in range(3)], -1)
    vat = kieu == "vat"
    so_vat = np.where(vat, P["vat"] + 1, 0)
    huong = man(np.where((kieu == "dat")[..., None], doc, np.where(vat[..., None], mem_huong(huong_g, so_vat), huong_g)))[q, q]
    day = dam(so_vat, rong)[q, q]
    if "day" not in K:
        vung = next(v for v, ns in canh["o"].items() if n in ns)
        K["day"] = dict(np.load(os.path.join(K["lop"], f"day_{vung}.npz")))
    a, b = np.meshgrid((np.arange(N) + .5) / G, (np.arange(N) + .5) / G)
    that = day_that(K["day"], u0 + a, sau_g, v0 + O - b)
    day = np.where(vat[q, q], np.maximum(day, that), that)
    vat, mem = np.where(vat, 3, 0)[q, q], sau_g.copy()
    dan_huong(huong, vat, day, mem, vat_ds, K["C"], u0, v0)
    assert np.array_equal(mem, mem_g), f"ô {n}: hướng mặt lệch với hình"
    huong[..., 2] = np.maximum(huong[..., 2], 0)                       # mặt thấy được thì quay về camera
    huong /= np.maximum(np.linalg.norm(huong, axis=-1, keepdims=True), 1e-6)
    nac = np.abs(np.log(np.maximum(day, .01))[..., None] - np.log(DAY)).argmin(-1)
    lop = np.dstack([np.round(huong[..., 0] * 31 + 31) * 4 + nac // 4, np.round(huong[..., 1] * 31 + 31) * 4 + nac % 4, vat * 64 + np.round(phan_sang(n, cu) * 63)])
    lop = lop / 255
    mo = np.ones((N, N))
    pc.ghi(np.dstack([hinh["G"], mo]), os.path.join(ra, f"G_{n}.png"))
    pc.ghi(np.dstack([lop, mo]), os.path.join(ra, f"N_{n}.png"))
    lech = None
    if soat:
        cu = pc.anh(os.path.join(soat, f"A_{n}.png"))[..., :3]
        lech = float((np.abs(cu - np.clip(hinh["A"], 0, 1)).max(-1) > .01).mean())
    return n, lech


def main():
    lop, cay, ra = sys.argv[1:4]
    lay = lambda ten, md: next((a[len(ten) + 3:] for a in sys.argv if a.startswith(f"--{ten}=")), md)
    vung, goc = lay("vung", ""), os.path.join(GOC, "Assets/Art/TheGioi")
    with open(os.path.join(lop, "canh.json"), encoding="utf-8") as fh:
        moi_o = json.load(fh)["o"]
    ds, sang = moi_o[vung], lay("sang", vung).split(",")
    cu = [n for v, ns in moi_o.items() if v not in sang for n in ns]
    if lay("only", ""):
        ds = [n for n in ds if n in lay("only", "").split(",")]
    with open(os.path.join(lop, "chat.json"), encoding="utf-8") as fh:      # màu trung bình đã đo, không đo lại
        tb = {int(k): (np.array(v[0]), v[1], v[2]) for k, v in json.load(fh).items() if k != "da_do"}
    thu = os.path.join(ra, vung, "Tiles")
    os.makedirs(thu, exist_ok=True)
    soat = os.path.join(goc, vung, "Tiles") if "--soat" in sys.argv else None
    with ProcessPoolExecutor(int(lay("luong", "6")), initializer=pc.mo_kho,
                             initargs=(lop, cay, dict(pc.DUONG), tb, pc.cho_giu(goc), pc.nap_bac(goc))) as ex:
        for n, lech in ex.map(ve_o, [(n, thu, soat, cu) for n in ds]):
            print(f"[pixel_sang] {vung} {n} xong" + ("" if lech is None else f", khác A_ trong game {100 * lech:.2f}%"), flush=True)


if __name__ == "__main__":
    main()
