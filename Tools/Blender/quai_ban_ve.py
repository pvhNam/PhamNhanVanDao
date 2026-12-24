"""Ghép bản vẽ mẫu quái từ ảnh render của quai_vat.py: bốn hướng cùng tỉ lệ trên lưới 10 cm, thước cao, ghi chú.

  blender -b --factory-startup --python Tools/Blender/quai_ban_ve.py -- <thư mục render> [--only=mã,...]

Ghi <thư mục render>/<thứ tự>_<Tên>.png và TongHop.jpg (mọi con, cùng tỉ lệ) khi có từ hai con trở lên.
"""
import json
import os
import re
import sys
import unicodedata

import blf
import imbuf
import numpy as np
import OpenImageIO as oiio

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import quai_loai  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.abspath(argv[0])
OPTS = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else True) for a in argv if a.startswith("--")}
FONT = {k: blf.load("C:/Windows/Fonts/" + f) for k, f in
        dict(tieu_de="palab.ttf", dam="segoeuib.ttf", thuong="segoeui.ttf", nghieng="segoeuii.ttf").items()}
INK, DIM, LINE = (0.13, 0.12, 0.11), (0.40, 0.37, 0.33), (0.72, 0.68, 0.60)
RED = (0.62, 0.13, 0.09)
W = 3600


def load(path):
    a = oiio.ImageBuf(path).get_pixels(oiio.FLOAT)
    return a if a.shape[2] == 4 else np.dstack([a, np.ones(a.shape[:2], np.float32)])


def resize(a, w, h):
    b = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], a.shape[2], oiio.FLOAT))
    b.set_pixels(oiio.ROI(), a.astype(np.float32))
    return oiio.ImageBufAlgo.resize(b, filtername="lanczos3" if w < a.shape[1] else "cubic",
                                    roi=oiio.ROI(0, w, 0, h, 0, 1, 0, a.shape[2])).get_pixels(oiio.FLOAT)


class Sheet:
    def __init__(self, h):
        y = np.linspace(0, 1, h)[:, None, None]
        self.a = np.broadcast_to(np.array([0.945, 0.925, 0.878]) * (1 - 0.05 * y), (h, W, 3)).astype(np.float32).copy()
        self.h, self.t = h, []

    def rect(self, x, y, w, h, c, o=1.0):
        x, y, w, h = (int(round(v)) for v in (x, y, w, h))
        s = self.a[max(y, 0):y + h, max(x, 0):x + w]
        s[:] = s * (1 - o) + np.array(c, np.float32) * o

    def paste(self, im, x, y):
        x, y = int(round(x)), int(round(y))
        x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + im.shape[1], W), min(y + im.shape[0], self.h)
        i = np.clip(im[y0 - y:y1 - y, x0 - x:x1 - x], 0, 1)
        s = self.a[y0:y1, x0:x1]
        s[:] = s * (1 - i[..., 3:]) + i[..., :3]

    def text(self, x, y, s, size=30, font="thuong", c=INK, align="l"):
        """y: chân chữ."""
        self.t.append((x, y, s, size, font, c, align))

    def para(self, x, y, s, width, size=30, font="thuong", c=INK, lead=1.42):
        f = FONT[font]
        blf.size(f, size)
        line = ""
        for w in s.split():
            if blf.dimensions(f, line + " " + w)[0] > width and line:
                self.text(x, y, line, size, font, c)
                y += size * lead
                line = w
            else:
                line = (line + " " + w).strip()
        self.text(x, y, line, size, font, c)
        return y + size * lead

    def save(self, path):
        tmp = path + ".tmp.png"
        b = oiio.ImageBuf(oiio.ImageSpec(W, self.h, 3, oiio.UINT8))
        b.set_pixels(oiio.ROI(), np.ascontiguousarray(np.clip(self.a, 0, 1)))
        b.write(tmp)
        im = imbuf.load(tmp)
        for x, y, s, size, font, c, al in self.t:
            f = FONT[font]
            blf.size(f, size)
            w = blf.dimensions(f, s)[0]
            x = x - w if al == "r" else x - w / 2 if al == "c" else x
            blf.position(f, x, self.h - y, 0)
            blf.color(f, *[((v + 0.055) / 1.055) ** 2.4 if BLF_LINEAR else v for v in c], 1)
            with blf.bind_imbuf(f, im):
                blf.draw_buffer(f, s)
        imbuf.write(im, filepath=tmp)
        os.replace(tmp, path)


BLF_LINEAR = False


def nguoi(h):
    """Bóng người đứng, cao h pixel: chỉ để so cỡ."""
    w = int(h * 0.46)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    z, x = 1 - y / h, (x - w / 2) / h
    ax = np.abs(x)

    def seg(a, b, ra, rb):
        a, b = np.array(a), np.array(b)
        d = b - a
        t = np.clip(((ax - a[0]) * d[0] + (z - a[1]) * d[1]) / (d @ d), 0, 1)
        return np.hypot(ax - a[0] - t * d[0], z - a[1] - t * d[1]) - (ra + (rb - ra) * t)

    d = np.min([np.hypot(x / 0.85, z - 0.93) - 0.066, seg((0, 0.87), (0, 0.8), 0.03, 0.034),
                seg((0.03, 0.79), (0.09, 0.775), 0.03, 0.036), seg((0.0, 0.76), (0.0, 0.52), 0.1, 0.082),
                seg((0.05, 0.74), (0.04, 0.55), 0.06, 0.045), seg((0.118, 0.765), (0.145, 0.6), 0.032, 0.024),
                seg((0.145, 0.6), (0.155, 0.45), 0.024, 0.017), seg((0.155, 0.44), (0.153, 0.4), 0.019, 0.013),
                seg((0.045, 0.5), (0.06, 0.27), 0.052, 0.036), seg((0.06, 0.27), (0.063, 0.04), 0.036, 0.022),
                seg((0.063, 0.02), (0.08, 0.012), 0.018, 0.013)], 0)
    al = np.clip(0.5 - d * h, 0, 1) * 0.62
    return np.dstack([np.full_like(al, 0.30) * al, np.full_like(al, 0.31) * al, np.full_like(al, 0.34) * al, al])


def so(v):
    return f"{v:.2f}".replace(".", ",")


def slug(s):
    s = unicodedata.normalize("NFD", s.replace("đ", "d").replace("Đ", "D"))
    return re.sub(r"[^A-Za-z0-9]", "", "".join(c for c in s if not unicodedata.combining(c)))


def sheet(q, num):
    d = os.path.join(OUT, q.id)
    m = json.load(open(os.path.join(d, "thong_tin.json")))
    I = q.info
    im = {v: load(os.path.join(d, v + ".png")) for v in m["views"]}
    order = [("truoc", "TRƯỚC"), ("trai", "TRÁI"), ("sau", "SAU"), ("phai", "PHẢI")]
    x0, gap = 190, 70
    total = sum(im[v].shape[1] for v, _ in order)
    s = min((W - x0 - 230 - 3 * gap) / total, 1240 / im["truoc"].shape[0], 1.0 if total > 2200 else 1.35)
    ppu = m["ppu"] * s
    vh = int(im["truoc"].shape[0] * s)
    top = 330
    ground = top + m["z1"] * ppu
    r2 = top + vh + 150
    H = r2 + 1010
    S = Sheet(H)
    # đầu trang
    S.rect(0, 0, W, 14, RED)
    S.text(90, 142, q.name, 104, "tieu_de")
    blf.size(FONT["tieu_de"], 104)
    nx = 90 + blf.dimensions(FONT["tieu_de"], q.name)[0] + 46
    S.text(nx, 92, f"{I['vung']}  ·  {I['hang']}  ·  {I['canh_gioi']}", 38, "dam", RED)
    S.text(nx, 142, I["goc"], 32, "nghieng", DIM)
    S.text(W - 90, 92, f"Bản vẽ mẫu {num:02d}", 34, "dam", DIM, "r")
    S.text(W - 90, 142, "Lưới 10 cm, chiếu thẳng góc, bốn hướng cùng tỉ lệ", 28, "thuong", DIM, "r")
    S.rect(90, 186, W - 180, 3, LINE)
    # lưới và thước
    step = 0.1 if ppu > 220 else 0.5
    k = 0
    while k * step <= m["z1"] + 1e-6:
        y = ground - k * step * ppu
        big = k % 5 == 0
        S.rect(x0 - 24, y - 1, W - x0 - 60, 3 if k == 0 else 2 if big else 1, LINE, 0.9 if k == 0 else 0.5 if big else 0.28)
        if big or step >= 0.5:
            S.text(x0 - 36, y + 9, so(k * step), 26, "thuong", DIM, "r")
        k += 1
    S.text(x0 - 36, ground + 48, "mét", 24, "nghieng", DIM, "r")
    room = W - x0 - 230 - sum(im[v].shape[1] * s for v, _ in order)
    gap, x = room / 4, x0 + room / 8
    pos = {}
    for v, label in order:
        w = int(im[v].shape[1] * s)
        cx = x + w / 2
        n = int(w / 2 / (step * ppu))
        for i in range(-n, n + 1):
            S.rect(cx + i * step * ppu, top, 1, ground - top, LINE, 0.55 if i == 0 else 0.25)
        S.paste(resize(im[v], w, vh), x, top)
        S.text(cx, top - 34, label, 36, "dam", INK, "c")
        pos[v] = (x, w)
        x += w + gap
    for z, label in I.get("moc", []):           # mốc cao cần khớp giữa các hướng
        y = ground - (z * q.scale + m["dz"]) * ppu
        for i in range(int(x0), W - 90, 22):
            S.rect(i, y - 1, 11, 2, RED, 0.65)
        S.text(W - 88, y - 10, f"{label} {so(z * q.scale + m["dz"])}", 25, "dam", RED, "r")
    # hàng dưới
    cy = r2 + 60
    bh = 860
    S.rect(90, r2 - 24, W - 180, 3, LINE)

    def fit(v, x, w, label):
        a = im[v]
        if v == "can_canh":                     # làm nhạt dần ở mép khung cắt
            n = a.shape[0]
            e = np.minimum(np.arange(n), np.arange(n)[::-1]) / (0.09 * n)
            e = np.clip(e, 0, 1) ** 1.5
            a = a * (e[:, None] * e[None, :a.shape[1]] if a.shape[1] == n else 1)[..., None]
        f = min(w / a.shape[1], (bh - 20) / a.shape[0])
        ww, hh = int(a.shape[1] * f), int(a.shape[0] * f)
        S.paste(resize(a, ww, hh), x + (w - ww) / 2, cy + 10 + (bh - hh) / 2)
        S.text(x + w / 2, r2 + 32, label, 32, "dam", INK, "c")

    fit("goc_game", 90, 880, "GÓC NHÌN TRONG GAME (CHÚC 30°)")
    fit("can_canh", 1010, 640, "CẬN CẢNH")
    # nhìn từ trên và so cỡ người, cùng một tỉ lệ
    a = im["tren"]
    f = min(560 / a.shape[1], 470 / a.shape[0])
    ww, hh = int(a.shape[1] * f), int(a.shape[0] * f)
    bx = 1700
    S.text(bx + 300, r2 + 32, "TỪ TRÊN XUỐNG", 32, "dam", INK, "c")
    S.paste(resize(a, ww, hh), bx + 300 - ww / 2, cy + 10 + (480 - hh) / 2)
    S.text(bx + 300, cy + 540, "SO VỚI NGƯỜI CHƠI (0,95 m)", 28, "dam", INK, "c")
    tall = max(0.95, m["z1"])
    v = "trai"
    f2 = min(290 / (tall * m["ppu"]), 400 / im[v].shape[1])
    b = resize(im[v], int(im[v].shape[1] * f2), int(im[v].shape[0] * f2))
    g = nguoi(int(0.95 * m["ppu"] * f2))
    tw = b.shape[1] + 30 + g.shape[1]
    base = cy + 865
    S.paste(g, bx + 300 - tw / 2, base - g.shape[0])
    S.paste(b, bx + 300 - tw / 2 + 30 + g.shape[1], base - m["z1"] * m["ppu"] * f2)
    S.rect(bx + 300 - tw / 2 - 30, base, tw + 60, 3, DIM)
    # ghi chú
    nx, nw = 2370, W - 90 - 2370
    y = r2 + 32
    S.text(nx, y, "KÍCH THƯỚC", 32, "dam")
    sz = m["size"]
    y += 50
    bay = f"    Bay cách đất {so(m['lo'][2])} m" if I.get("bay") else ""
    S.text(nx, y, f"Cao {so(sz[2])} m    Dài {so(sz[1])} m    Rộng {so(sz[0])} m{bay}", 31)
    y += 62
    S.text(nx, y, "MÀU", 32, "dam")
    y += 22
    n = len(I["mau"])
    cw = nw / n
    for i, (c, label) in enumerate(I["mau"]):
        rgb = [int(c[j:j + 2], 16) / 255 for j in (1, 3, 5)]
        S.rect(nx + i * cw, y, cw - 14, 74, rgb)
        S.text(nx + i * cw, y + 104, label, 24)
        S.text(nx + i * cw, y + 134, c.upper(), 21, "thuong", DIM)
    y += 196
    S.text(nx, y, "CHÚ Ý KHI DỰNG MODEL", 32, "dam")
    y += 48
    for t in I["chu_y"]:
        S.rect(nx, y - 15, 10, 10, RED)
        y = S.para(nx + 28, y, t, nw - 28, 28) + 7
    y += 20
    S.text(nx, y, "HÀNH VI", 32, "dam")
    y = S.para(nx, y + 44, I["hanh_vi"], nw, 28) + 20
    S.text(nx, y, "ĐỒ RƠI (GỢI Ý)", 32, "dam")
    S.para(nx, y + 44, I["roi"], nw, 28)
    path = os.path.join(OUT, f"{num:02d}_{slug(q.name)}.png")
    S.save(path)
    print("BANVE", path, W, H)


def tong_hop():
    """Mọi con một tỉ lệ, góc nhìn trong game, xếp theo vùng; bóng người chơi đứng cạnh."""
    global W
    qs = [(i + 1, q) for i, q in enumerate(quai_loai.LIST) if os.path.exists(os.path.join(OUT, q.id, "goc_game.png"))]
    if len(qs) < 2:
        return
    old, W = W, 4200
    ppu, it = 330, []
    for n, q in qs:
        m = json.load(open(os.path.join(OUT, q.id, "thong_tin.json")))
        a = load(os.path.join(OUT, q.id, "goc_game.png"))
        k = ppu / (m["ppu"] * goc_ti_le(m, a))
        it.append((n, q, m, resize(a, max(int(a.shape[1] * k), 1), max(int(a.shape[0] * k), 1))))
    rows, row, w = [], [], 0
    for t in it:
        ww = max(t[3].shape[1], 300) + 70
        if w + ww > W - 330 and row:
            rows.append(row)
            row, w = [], 0
        row.append((ww, t))
        w += ww
    rows.append(row)
    hs = [max(max(t[3].shape[0] for _, t in r), int(0.95 * ppu)) + 190 for r in rows]
    S = Sheet(230 + sum(hs) + 60)
    S.rect(0, 0, W, 14, RED)
    S.text(90, 142, "Quái vùng ngoài tông môn", 96, "tieu_de")
    S.text(W - 90, 92, f"{len(it)} loài, cùng một tỉ lệ, góc nhìn trong game", 38, "dam", DIM, "r")
    S.text(W - 90, 142, "Bóng xám là người chơi cao 0,95 m", 30, "thuong", DIM, "r")
    y = 230
    g = nguoi(int(0.95 * ppu * 0.866))
    for r, h in zip(rows, hs):
        S.rect(90, y - 12, W - 180, 2, LINE)
        base = y + h - 130
        S.paste(g, 110, base - g.shape[0])
        x = 330
        sp = (W - 90 - x - sum(ww for ww, _ in r)) / len(r)
        for ww, (n, q, m, a) in r:
            cx = x + (ww + sp) / 2
            S.paste(a, cx - a.shape[1] / 2, base - a.shape[0])
            S.text(cx, base + 48, f"{n:02d}  {q.name}", 38, "dam", INK, "c")
            S.text(cx, base + 86, q.info["vung"], 26, "thuong", DIM, "c")
            x += ww + sp
        y += h
    p = os.path.join(OUT, "TongHop.png")
    S.save(p)
    b = oiio.ImageBuf(p)
    b.specmod().attribute("Compression", "jpeg:90")
    b.write(p[:-4] + ".jpg")
    os.remove(p)
    print("BANVE", p[:-4] + ".jpg", W, S.h)
    W = old


def goc_ti_le(m, a):
    """Tỉ lệ của ảnh goc_game so với ảnh chiếu thẳng (quai_vat.py cho cạnh dài nhất của mỗi ảnh cùng số pixel)."""
    return m["ppu_goc"] / m["ppu"]


if __name__ == "__main__":
    only = OPTS.get("only")
    for i, q in enumerate(quai_loai.LIST):
        if (not only or q.id in only.split(",")) and os.path.exists(os.path.join(OUT, q.id, "thong_tin.json")):
            if "tonghop" not in OPTS:
                sheet(q, i + 1)
    if not only or "tonghop" in OPTS:
        tong_hop()
