"""Đèn đêm và linh quang của cảnh pixel (bước 5, làm sau pixel_sang.py): để Unity tự chiếu đèn lên đất, người, quái.

    <Blender>/5.3/python/bin/python.exe Tools/Blender/pixel_den.py <thư mục lớp thô> <thư mục cây> <thư mục ra>
        --vung=bach_duoc [--den=bach_duoc] [--only=-1_7,0_8] [--luong=6] [--bang]

--den là mọi vùng đã có đèn kiểu này (mặc định chỉ --vung): đèn của vùng chưa có mà rọi sang ô của --vung thì ghi kèm vào
đây, đèn của vùng đã có thì vùng đó tự giữ. Thêm một vùng thì chạy lại các vùng giáp nó với danh sách mới. --bang: chỉ viết
lại danh sách đèn, không vẽ ảnh (cần cua_so_<vùng>.json ghi ở lần vẽ đủ trước đó).

Ra hai thứ cho mỗi vùng:
    <vùng>/Tiles/L_<ô>.png  chỉ còn màu của những chỗ tự sáng (cửa sổ, ngọn lửa, tinh thể, phù văn, nấm linh quang). Trước đó
                            L_ có cả vệt đèn vẽ sẵn trên đất, nên người đi qua không sáng lên, tường không chắn được đèn
    <vùng>/<vùng>_Lamps.json  danh sách nguồn sáng: đèn của cảnh (canh.json, mục den) và đèn hắt ra từ cửa sổ. Mỗi đèn SO số:
                            x, y, z; r, g, b; độ mạnh; cỡ (m); quanh đèn chừng này mét không vật nào chắn (vỏ đèn, mũ nấm);
                            loại (LOAI: cách lung linh); hướng rọi x, y, z (0 0 0 là mọi phía)
Có tệp danh sách thì menu Dựng thế giới mở gắn đèn vào nền của vùng (TongMonBackdrop.Lamps.cs, WorldSun.Lamps.cs).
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

SO = 13                                                                 # số của mỗi đèn trong danh sách
DEU, LUA, LONG_DEN, LINH_QUANG, DUNG_NHAM = range(5)                    # loại đèn (WorldSun.Lamps.cs, LampKind)
XA, GAN_NHAT, XA_NHAT = 2.6, 3.5, 13.0                                  # đèn rọi xa chừng này lần cỡ của nó, trong khoảng đó (mét):
                                                                        # ReachPerSize, Nearest, Farthest trong WorldSun.Lamps.cs
KHONG_CHAN, XA_KHONG_CHAN = 99.0, 24.0                                  # đèn không dò vật chắn: rọi xa hơn (Unblocked, FarthestUnblocked)
NAM = .5, .45                                                           # độ mạnh của đèn dưới mũ nấm khổng lồ, cụm linh cô
CUA = np.array([1.0, .62, .25])                                         # màu cửa sổ sáng đèn


# màu nào trong hình vẽ sẵn của cây khổng lồ (WorldNature.mjs) là chỗ tự sáng, sáng mấy phần
TU_SANG = {
    "Cổ thụ vạn niên": ((0xffdf80, 1.0), (0xe67b55, .8), (0xfff0b0, 1.0), (0xffc45c, 1.0), (0xd9772f, .8), (0x7a3a22, .5), (0xf8e2a0, .25),
                        (0x35bfe0, .8), (0xc8fdff, 1.0), (0x15507a, .5)),
    "Vạn hoa thụ": ((0xfff0d4, .5), (0xffd0c4, .22), (0xffd479, .4)),
}


def loai_den(r, g, b, manh):
    """Loại, độ mạnh thêm và khoảng không chắn của một đèn trong canh.json, đoán theo màu và độ mạnh đã đặt."""
    if r < .9:
        return LINH_QUANG
    if g < .42 and manh >= 1.5:
        return DUNG_NHAM
    return LUA if manh >= 1.4 else LONG_DEN


def nam_sang(canh):
    """Các cây nấm có đèn dưới mũ: {thứ tự trong canh['vat']: màu đèn}."""
    vat, ra = canh["vat"], {}
    nam = [i for i, q in enumerate(vat) if q[0].startswith("Nấm")]
    if not nam:
        return ra
    P = np.array([vat[i][1:4] for i in nam])
    for x, y, z, r, g, b, manh, tam in canh["den"]:
        if r > .9 or manh not in NAM:
            continue
        xa = np.hypot(P[:, 0] - x, P[:, 1] - y)
        k = int(xa.argmin())
        if xa[k] < .8:
            ra[nam[k]] = (r, g, b)
    return ra


def hinh_truoc(ds, cay, sau, u0, v0):
    """Điểm nào thấy cây đá thứ mấy của `ds`, và cao bao nhiêu phần thân (0 gốc, 1 ngọn): cùng cách dán với pixel_canh.dan."""
    ai, cao, mem = np.full((N, N), -1), np.zeros((N, N)), sau.copy()
    for t in sorted(range(len(ds)), key=lambda t: -(C30 * ds[t][2] - S30 * ds[t][3])):
        k, x, y, z, _, s, oid, ghost, soft, *dat = ds[t]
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
        a = a[y0 - py:y1 - py, x0 - px:x1 - px]
        dv = (ay - np.arange(y0 - py, y1 - py) - .5) / G
        d = pc.do_sau_hinh(dv, y, z, r[0].startswith("dai_"))
        if r[0] in ("reu", "co", "hoa", "duong_xi", "cuoi", "lau") or soft:
            d = d - .25
        d = np.broadcast_to(d[:, None], a.shape[:2])
        q = slice(y0, y1), slice(x0, x1)
        m = (a[..., 3] > .5) & (d < mem[q])
        mem[q][m], ai[q][m] = d[m], t
        cao[q][m] = np.broadcast_to((dv * G / ay)[:, None], a.shape[:2])[m]
    return ai, cao, mem


def tuyen(c):
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def cua_so(phat, sau, huong, u0, v0, khung):
    """Gom các ô cửa sáng đèn thành từng đèn rọi ra ngoài: tâm, hướng tường, bề rộng. `khung`: điểm thuộc vật tên là cửa sổ."""
    # kính của mặt tiền vẽ sẵn mang đúng màu CUA; cửa sổ dựng bằng model thì nhận theo tên, trừ cửa sổ đỏ của tháp quỷ (tháp
    # đã có đèn riêng). Không nhận theo sắc vàng: dung nham, ngọn lửa cũng vàng
    m = (np.abs(phat - CUA).max(-1) < .02) | khung & (phat[..., 1] > .5 * phat[..., 0]) & (phat[..., 0] > .5)
    j, i = np.nonzero(m)
    ra = []
    if not len(j):
        return ra
    # nan cửa chia ô kính thành từng mẩu: gom theo ô lưới 1 m, rồi nhập các ô kề nhau cùng độ sâu
    x, v, d = u0 + (i + .5) / G, v0 + O - (j + .5) / G, sau[j, i]
    con = np.ones(len(j), bool)
    while con.any():
        k = np.flatnonzero(con)[0]
        gan = con & (np.abs(d - d[k]) < .8)
        lay = np.zeros(len(j), bool)
        lay[k] = True
        for _ in range(8):                                  # lớn dần từ một mẩu, dừng ở khung 2,4 x 2,4 m
            a, b, c, e = x[lay].min(), x[lay].max(), v[lay].min(), v[lay].max()
            q = gan & (x > a - .4) & (x < b + .4) & (v > c - .4) & (v < e + .4) & (x < x[k] + 2.4) & (x > x[k] - 1.2) & (v > v[k] - 2.4)
            if (q == lay).all():
                break
            lay = q
        con &= ~lay
        if lay.sum() < 40:                                  # vài điểm lẻ: ngọn đèn, không phải cửa
            continue
        n = huong[j[lay], i[lay]].mean(0)
        n = n / max(np.linalg.norm(n), 1e-6)
        X, V, D = x[lay].mean(), v[lay].mean(), np.median(d[lay])
        y, z = S30 * V + C30 * D, C30 * V - S30 * D
        rong = float(np.sqrt(lay.sum()) / G)                # cạnh của phần kính (m)
        p = np.array([X, y, z]) + n * .30
        ra.append([*p, 1.0, .60, .26, 1.4 + .8 * min(rong, 1.6), 2.1 + .9 * min(rong, 1.6), .12, DEU, *n])
    return ra


def ve_o(viec):
    n, ra = viec
    K = pc.KHO
    canh = K["canh"]
    r, c = map(int, n.split("_"))
    u0, v0, le = c * O - 80, r * O - 40, canh.get("le", 0)
    p = os.path.join(K["lop"], f"{n}_A")
    L = dict(np.load(p + ".npz"))
    so = np.load(p + "_so.npy") if os.path.exists(p + "_so.npy") else np.zeros(L["chat"].shape, int)
    hinh, sau, sh, them = pc.ve(L, so, u0, v0, K["D"], canh["chat"], K["tb"], le, canh.get("nha", ()), canh["mau"])
    q = slice(le, le + N)
    bo = pc.bo_nuoc(them["kieu"], sau, le, u0, v0)
    chon = [t for t, e in enumerate(canh["vat"]) if pc.gan_o(e, u0, v0)]
    ds = [canh["vat"][t] for t in chon] + bo
    hinh, sau, sh = hinh[q, q].copy(), sau[q, q].copy(), sh[q, q].copy()
    phat, huong = np.clip(them["phat"][q, q], 0, 1.5), them["huong"][q, q].astype(float)
    mem = sau.copy()
    pc.dan(hinh, sau, sh, ds, K["C"], u0, v0, mem, np.zeros((N, N)))
    ai, cao, mem_2 = hinh_truoc(ds, K["C"], sau, u0, v0)
    assert np.array_equal(mem, mem_2), f"ô {n}: hình dán lệch với pixel_canh"
    phat[ai >= 0] = 0
    mau = tuyen(np.clip(hinh, 0, 1))
    sang = np.clip(phat, 0, 1) * (.25 + .75 * mau)
    # nấm khổng lồ (model): đốm trên mũ, phiến dưới mũ sáng lên, cả mũ ửng nhẹ vì đèn ở ngay dưới tán
    ten = [""] + canh["mau"]
    co = np.unique(them["vat"][q, q])
    la = lambda dau: np.isin(them["vat"][q, q], [k for k in co if ten[k].startswith(dau)]) & (ai < 0)
    ngoc = np.array([.45, 1.0, .8])
    # đèn ở dưới tán: vành mũ mỏng ửng nhiều, đỉnh mũ dày ửng ít
    vanh = np.clip(1.05 - huong[..., 2:], 0, 1) ** 1.4
    sang[la("vòm nấm")] = (mau * (.04 + .30 * vanh) + ngoc * .02 * vanh)[la("vòm nấm")]
    for dau, k in (("đốm nấm", .55), ("phiến nấm", .35)):
        sang[la(dau)] = ngoc * k + mau[la(dau)] * .2
    # linh cô nhỏ dưới rừng (hình vẽ sẵn): đốm trên mũ sáng, mũ ửng nhẹ
    for t, den in nam_sang(canh).items():
        if t not in chon:
            continue
        m = ai == chon.index(t)
        nhat = hinh.min(-1) > .55 * hinh.max(-1)                        # đốm và thân nhạt màu, mũ thì đậm
        dom = m & nhat & (cao > .55)
        sang[m & (cao > .45)] = (mau * .22)[m & (cao > .45)]
        sang[dom] = np.array(den) * .42 + mau[dom] * .25
    # hai cây khổng lồ (hình vẽ sẵn): đèn lồng, hốc cây, nấm quanh rễ, cánh hoa sáng nhất tự phát sáng
    for i, t in enumerate(chon):
        for mau_sang, k in TU_SANG.get(canh["vat"][t][0], ()):
            m = (ai == i) & (np.abs(hinh - np.array([mau_sang >> 16, mau_sang >> 8 & 255, mau_sang & 255]) / 255).max(-1) < .003)
            sang[m] = mau[m] * k
    pc.ghi(np.dstack([np.clip(pc.srgb(sang), 0, 1), np.ones((N, N))]), os.path.join(ra, f"L_{n}.png"))
    khung = np.isin(them["vat"][q, q], [k for k in co if "cửa sổ" in ten[k] or "window" in ten[k]]) & (ai < 0)
    return n, [[round(float(e), 3) for e in w] for w in cua_so(phat, sau, huong, u0, v0, khung)]


def sau_tai(vung, u, v):
    """Độ sâu của cảnh ở chỗ (u, v) trên màn hình, đọc ảnh D_ đang dùng trong game."""
    n = f"{int((v + 40) // O)}_{int((u + 80) // O)}"
    d = pc.oiio.ImageBuf(os.path.join(GOC, "Assets/Art/TheGioi", vung, "Tiles", f"D_{n}.png")).get_pixels(pc.oiio.UINT16)[::-1, :, 0]
    return float(d[int((v + 40) % O * G), int((u + 80) % O * G)]) / 65535 * 2 * pc.DO_SAU - pc.DO_SAU


def bang_den(canh, vung, co_den, cua):
    """Danh sách đèn của một vùng, cỡ và độ mạnh đã chỉnh cho cách chiếu mới."""
    o_cua = {n: v for v, ns in canh["o"].items() for n in ns}
    tam_o = {n: (int(n.split("_")[1]) * O - 80 + O / 2, int(n.split("_")[0]) * O - 40 + O / 2) for n in o_cua}

    def xa_o(n, u, v):
        x, y = tam_o[n]
        return float(np.hypot(max(abs(u - x) - O / 2, 0), max(abs(v - y) - O / 2, 0)))
    ra = []
    for x, y, z, r, g, b, manh, tam in canh["den"]:
        u, v = x, S30 * y + C30 * z
        gan = min(o_cua, key=lambda n: xa_o(n, u, v))                   # đèn ngoài mọi ô thì về vùng gần nhất
        chu = o_cua[gan]
        if chu != vung and chu in co_den or min(xa_o(n, u, v) for n in canh["o"][vung]) > XA_KHONG_CHAN + 1:
            continue
        loai = loai_den(r, g, b, manh)
        khoang, huong, phu = .6 if tam < 3 else .9, [0, 0, 0], None
        if (r, g, b) == (1.0, .6, .3):                                  # cửa sổ nhà tranh: rọi ra trước, không thì mái rơm sáng như cháy
            # đèn phụ: ánh sáng tràn ra tường quanh cửa sổ, đặt thấp cho khỏi cháy mái
            phu = [x, y - .8, z - .25, r, g, b, 2.0, 2.0, .3, DEU, 0, 1, 0]
            y, manh, tam, khoang, loai, huong = y - .2, 2.6, 3.0, .12, DEU, [0, -1, 0]
        elif manh in NAM and loai == LINH_QUANG:                          # dưới mũ nấm: mũ, thân nấm không chắn đèn của chính nó
            if manh == .5:
                manh, tam, khoang = 3.4, tam * 1.1, .75 * tam
                r, z = r * .6, z - .8                                   # hạ xuống giữa thân thì vệt sáng trên đất rõ hơn
            else:                                                       # cụm linh cô thấp dưới rừng
                manh, tam, khoang, z = 2.2, tam * .95, 1.0, z + .25
        elif manh == .7 and loai == LINH_QUANG:                         # hàng cột trấn giới: chỉ hắt nhẹ quanh chân cột
            manh = 1.1
        elif abs(tam - 2.99) < .01:                                     # đài truyền tống trận
            manh, tam, khoang, z = 2.4, 4.6, 1.9, z + .6
        elif (r, g, b) == (.35, 1.0, .85):                              # dạ minh châu treo dưới hiên: ở sau mặt tường, kéo ra trước
            v = v - .3
            d = min(C30 * y - S30 * z, sau_tai(chu, u, v - .5) - .5)
            y, z, manh, khoang = S30 * v + C30 * d, C30 * v - S30 * d, 1.3, 1.4
        elif (r, g, b) == (1.0, .72, .36):                              # đài sen khổng lồ giữa hồ: cánh hoa không chắn đèn trong lòng nó
            manh, khoang, loai = 3.4, 6.5, LINH_QUANG
        elif (r, g, b) == (1.0, .8, .4):                                # chữ vàng trên bia trấn vực
            manh, tam, khoang, loai, y = 1.2, 2.4, .5, LINH_QUANG, y - .3
        elif (r, g, b) == (1.0, .2, .08):                               # tháp quỷ: bốn cửa sổ đỏ, rọi ra trước, thêm một đèn ửng cả mặt tường
            phu = [x, y - 1.5, z, r, g + .08, b, 3.4, tam, .5, LINH_QUANG, 0, 1, 0]
            manh, khoang, loai, huong = 3.0, .3, LINH_QUANG, [0, -1, 0]
        elif r >= .9 and g <= .15:                                      # điện, màn kết giới cổng thành, mắt tượng: đỏ thẫm, sáng tối chậm
            manh, khoang, loai = manh * (2.2 if manh == 1.2 else 1.6 if manh < 1 else 1.0), .3 * tam, LINH_QUANG
        elif loai == DUNG_NHAM and tam >= 9:                            # vực, hồ dung nham: hắt đỏ lên vách, tường thành ở xa
            manh, tam, khoang = (1.8, 13.0, KHONG_CHAN) if tam < 14 else (2.6, 14.0, KHONG_CHAN)
        elif loai == DUNG_NHAM:                                         # dòng dung nham nhỏ
            z, manh, tam = z + .3, manh * 2.2, tam * 1.1
        elif loai == LINH_QUANG and tam >= 3.5:                         # chùm tinh thể, linh thạch trụ: đá không chắn đèn của chính nó
            manh, khoang = manh * 1.35, 3.0 if (r, g, b) == (.35, .9, 1.0) else .6 * (tam - 2) + .3
        elif loai == LONG_DEN:
            manh, tam, khoang = manh * 2.3, tam * 1.2, 1.1              # bệ, mũ đèn đá không chắn chính đèn của nó
        elif tam >= 4 and loai != DUNG_NHAM:                            # lửa trại: ấm và đậm màu hơn đuốc
            manh, g, b, khoang = manh * 1.5, g * .92, b * .8, 1.1
        if min(xa_o(n, u, v) for n in canh["o"][vung]) < min(max(XA * tam, GAN_NHAT), XA_NHAT if khoang < 30 else XA_KHONG_CHAN) + 1:
            ra.append([x, y, z, r, g, b, manh, tam, khoang, loai, *huong])
            if phu:
                ra.append(phu)
    # ngọn lửa, miệng lò cũng cùng màu với cửa sổ: chỗ nào đã có đèn của cảnh thì thôi
    co = np.array([q[:3] for q in canh["den"]])
    cua = [w for w in cua if np.linalg.norm(co - w[:3], axis=1).min() > 1.1]
    return [[round(float(e), 3) for e in w] for w in ra + cua]


def main():
    lop, cay, ra = sys.argv[1:4]
    lay = lambda ten, md: next((a[len(ten) + 3:] for a in sys.argv if a.startswith(f"--{ten}=")), md)
    vung, goc = lay("vung", ""), os.path.join(GOC, "Assets/Art/TheGioi")
    with open(os.path.join(lop, "canh.json"), encoding="utf-8") as fh:
        canh = json.load(fh)
    nho = os.path.join(lop, f"cua_so_{vung}.json")                      # cửa sổ tìm thấy ở từng ô, để viết lại danh sách cho nhanh
    cua = {}
    if os.path.exists(nho):
        with open(nho, encoding="utf-8") as fh:
            cua = json.load(fh)
    thu = os.path.join(ra, vung, "Tiles")
    os.makedirs(thu, exist_ok=True)
    if "--bang" not in sys.argv:
        ds = [n for n in canh["o"][vung] if not lay("only", "") or n in lay("only", "").split(",")]
        with open(os.path.join(lop, "chat.json"), encoding="utf-8") as fh:
            tb = {int(k): (np.array(v[0]), v[1], v[2]) for k, v in json.load(fh).items() if k != "da_do"}
        with ProcessPoolExecutor(min(int(lay("luong", "6")), len(ds)), initializer=pc.mo_kho,
                                 initargs=(lop, cay, dict(pc.DUONG), tb, pc.cho_giu(goc), pc.nap_bac(goc))) as ex:
            for n, w in ex.map(ve_o, [(n, thu) for n in ds]):
                cua[n] = w
                print(f"[pixel_den] {vung} {n} xong, {len(w)} cửa sổ", flush=True)
        with open(nho, "w", encoding="utf-8") as fh:
            json.dump(cua, fh)
    thieu = [n for n in canh["o"][vung] if n not in cua]
    if thieu:
        sys.exit(f"[pixel_den] {vung}: chưa vẽ ô {', '.join(thieu)} lần nào, chưa viết được danh sách đèn")
    den = bang_den(canh, vung, lay("den", vung).split(","), [w for n in canh["o"][vung] for w in cua[n]])
    with open(os.path.join(ra, vung, f"{vung}_Lamps.json"), "w", encoding="utf-8", newline="\r\n") as fh:
        fh.write('{"stride": %d, "lamps": [\n' % SO + ",\n".join(", ".join(f"{e:g}" for e in w) for w in den) + "\n]}\n")
    print(f"[pixel_den] {vung}: {len(den)} đèn", flush=True)


if __name__ == "__main__":
    main()
