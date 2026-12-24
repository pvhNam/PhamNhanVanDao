"""Ghép bản vẽ mẫu vật phẩm và biểu tượng túi đồ từ ảnh render của quai_vat.py --bo=vat_pham.

  blender -b --factory-startup --python Tools/Blender/vat_pham_ban_ve.py -- <thư mục render> <thư mục ra> [--nhom=1,3] [--tonghop]

Ghi vào <thư mục ra>:
  <thứ tự>_<Nhóm>.png      mỗi vùng một tờ, mỗi món một hàng: bốn hướng và từ trên xuống cùng tỉ lệ, cỡ thật, màu, ghi chú
  BieuTuong/<mã>.png       biểu tượng 512 x 512 nền trong, gắn được vào trường icon của ItemDefinition
  TongHop.jpg              mọi món theo vùng (khi không chọn nhóm, hoặc có --tonghop)
"""
import json
import os
import sys

import blf
import numpy as np
import OpenImageIO as oiio

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import quai_ban_ve as B  # noqa: E402
import vat_pham  # noqa: E402
from quai_ban_ve import DIM, FONT, INK, LINE, RED, Sheet, load, resize, slug  # noqa: E402

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT = (os.path.abspath(a) for a in argv[:2])
OPTS = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else True) for a in argv if a.startswith("--")}
W = B.W
O_TUI = (0.09, 0.10, 0.12)                       # nền ô túi đồ trong game, để thử biểu tượng ở cỡ nhỏ
GREEN = (0.16, 0.42, 0.27)


def bieu_tuong(q, n=512, le=22):
    """Cắt sát ảnh góc xoay, đặt giữa khung vuông nền trong."""
    a = cat(load(os.path.join(SRC, q.id, "goc_game.png")))[0]
    f = (n - 2 * le) / max(a.shape[:2])
    a = np.clip(resize(a, max(int(a.shape[1] * f), 1), max(int(a.shape[0] * f), 1)), 0, 1)
    a[..., 3] = np.maximum(a[..., 3], a[..., :3].max(-1))      # chỗ phát sáng không bị xỉn trên nền tối
    r = np.zeros((n, n, 4), np.float32)
    y0, x0 = (n - a.shape[0]) // 2, (n - a.shape[1]) // 2
    r[y0:y0 + a.shape[0], x0:x0 + a.shape[1]] = a
    # món tối màu: nâng sáng và thêm quầng mỏng, không thì chìm vào ô túi đồ nền tối
    lum = r[..., :3] @ [0.21, 0.72, 0.07]
    dac = r[..., 3] > 0.5
    sang = float(lum.sum() / r[..., 3].sum())
    toi = max(np.clip((0.30 - sang) / 0.16, 0, 1), np.clip(((lum[dac] < 0.16).mean() - 0.2) / 0.2, 0, 1))
    if toi > 0:
        m = np.maximum(r[..., 3:], 1e-4)
        r[..., :3] = np.clip(r[..., :3] / m, 0, 1) ** (1 - 0.3 * toi) * r[..., 3:]
        q = r[..., 3]
        for _ in range(3):
            for ax in (0, 1):
                c = np.cumsum(np.pad(q, [(10, 9) if i == ax else (0, 0) for i in (0, 1)]), axis=ax)
                c = np.concatenate([np.zeros_like(np.take(c, [0], ax)), c], ax)
                q = (np.take(c, range(19, n + 19), ax) - np.take(c, range(0, n), ax)) / 19
        q = np.clip(q * 1.5, 0, 1)[..., None] * 0.5 * toi
        r = r + np.concatenate([q * [0.86, 0.80, 0.68], q], -1) * (1 - r[..., 3:])
    return r.astype(np.float32)


def cat(a):
    """Cắt sát phần có hình. Trả ảnh và hàng đầu tiên trong ảnh gốc."""
    m = a[..., 3] > 0.03
    y, x = np.where(m.any(1))[0], np.where(m.any(0))[0]
    return a[y[0]:y[-1] + 1, x[0]:x[-1] + 1], y[0]


def ghi_png(a, path):
    s = oiio.ImageSpec(a.shape[1], a.shape[0], 4, oiio.UINT8)
    s.alpha_channel = 3
    b = oiio.ImageBuf(s)
    b.set_pixels(oiio.ROI(), np.ascontiguousarray(a))
    b.write(path)


def cm(v):
    return (f"{v:.0f}" if v >= 10 else f"{v:.1f}").replace(".", ",")


def rong(s, size, font):
    blf.size(FONT[font], size)
    return blf.dimensions(FONT[font], s)[0]


ROW, TOP = 700, 250


def to(k, nhom):
    """Một tờ: mọi món của một nhóm."""
    qs = [q for q in vat_pham.LIST if q.info["vung"] == nhom]
    S = Sheet(TOP + ROW * len(qs) + 40)
    S.rect(0, 0, W, 14, RED)
    S.text(90, 142, nhom, 100, "tieu_de")
    S.text(W - 90, 92, f"Bản vẽ mẫu vật phẩm {k:02d}  ·  {len(qs)} món", 36, "dam", DIM, "r")
    S.text(W - 90, 142, "Chiếu thẳng góc, năm hướng của một món cùng tỉ lệ. Kích thước là cỡ thật.", 28, "thuong", DIM, "r")
    cot = 415
    for i, q in enumerate(qs):
        y = TOP + ROW * i
        I = q.info
        m = json.load(open(os.path.join(SRC, q.id, "thong_tin.json")))
        S.rect(90, y - 34, W - 180, 3, LINE)
        # tên, mã
        S.text(90, y + 34, q.name, 58, "tieu_de")
        x = 90 + rong(q.name, 58, "tieu_de") + 34
        t = f"{I['loai']}  ·  mã {q.id}"
        S.text(x, y + 30, t, 28, "thuong", DIM)
        S.text(x + rong(t, 28, "thuong") + 26, y + 30, "đang có trong game" if I["co"] else "món mới", 28, "dam", GREEN if I["co"] else RED)
        # biểu tượng và cỡ nhỏ
        ic = bieu_tuong(q)
        ghi_png(ic, os.path.join(OUT, "BieuTuong", q.id + ".png"))
        S.paste(resize(ic, 500, 500), 80, y + 70)
        for px, xx in ((64, 100), (32, 190)):
            S.rect(xx, y + 578, px + 12, px + 12, O_TUI)
            S.paste(np.clip(resize(ic, px, px), 0, 1), xx + 6, y + 584)
        S.text(262, y + 600, "cỡ trong túi đồ: 64 và 32 px", 22, "nghieng", DIM)
        # năm hướng, cùng tỉ lệ
        im = {v: cat(load(os.path.join(SRC, q.id, v + ".png"))) for v in ("truoc", "trai", "sau", "phai", "tren")}
        ww, hh = max(a.shape[1] for a, _ in im.values()), max(a.shape[0] for a, _ in im.values())
        s = min((cot - 24) / ww, 500 / hh)
        px_cm = m["ppu"] * s * max(m["size"]) / I["cm"]
        buoc = next((b for b in (0.2, 0.5, 1, 2, 5, 10, 20, 50) if b * px_cm >= 24), 50)
        day = y + 600
        n = 0
        while n * buoc * px_cm <= 505:
            yy = day - n * buoc * px_cm
            S.rect(620, yy - 1, cot * 4 + 10, 3 if n == 0 else 1, LINE, 0.95 if n == 0 else 0.42)
            n += 1
        for j, (v, nhan) in enumerate((("truoc", "TRƯỚC"), ("trai", "TRÁI"), ("sau", "SAU"), ("phai", "PHẢI"), ("tren", "TỪ TRÊN XUỐNG"))):
            a, y0 = im[v]
            cx = 625 + cot * j + cot / 2 + (25 if j == 4 else 0)
            w_, h_ = int(a.shape[1] * s), int(a.shape[0] * s)
            b = np.clip(resize(a, w_, h_), 0, 1)
            if j < 4:
                yy = day - (m["z1"] * m["ppu"] - y0) * s
            else:
                yy = day - 250 - h_ / 2
            S.paste(b, cx - w_ / 2, yy)
            S.text(cx, y + 640, nhan, 24, "dam", INK, "c")
        S.text(626, y + 640, f"lưới {buoc:.0f} cm" if buoc >= 1 else f"lưới {buoc * 10:.0f} mm", 22, "nghieng", DIM)
        # chữ
        nx = 625 + cot * 5 + 70
        nw = W - 90 - nx
        c = I["cm"] / max(m["size"])
        yy = y + 92
        S.text(nx, yy, f"Cao {cm(m['size'][2] * c)}  ·  Rộng {cm(m['size'][0] * c)}  ·  Dày {cm(m['size'][1] * c)} cm", 30, "dam")
        yy = S.para(nx, yy + 42, "Có từ: " + I["nguon"], nw, 25, "thuong", INK, 1.32) + 8
        yy = S.para(nx, yy, I["mo"], nw, 25, "nghieng", DIM, 1.32) + 2
        cw = nw / len(I["mau"])
        for j, (h, nhan) in enumerate(I["mau"]):
            S.rect(nx + j * cw, yy, cw - 12, 44, [int(h[t:t + 2], 16) / 255 for t in (1, 3, 5)])
            S.text(nx + j * cw, yy + 70, nhan, 20)
            S.text(nx + j * cw, yy + 94, h.upper(), 18, "thuong", DIM)
        yy += 132
        for t in I["chu_y"]:
            S.rect(nx, yy - 13, 9, 9, RED)
            yy = S.para(nx + 24, yy, t, nw - 24, 25, "thuong", INK, 1.32) + 5
        if yy > y + ROW - 45:
            print("BANVE chữ dài quá:", q.id, int(yy - y))
    p = os.path.join(OUT, f"{k:02d}_{slug(nhom.title())}.png")
    S.save(p)
    print("BANVE", p, W, S.h)


def tong_hop():
    """Mỗi vùng một hàng biểu tượng, kèm tên món."""
    h = 400
    S = Sheet(230 + h * len(vat_pham.NHOM) + 30)
    S.rect(0, 0, W, 14, RED)
    S.text(90, 142, "Vật phẩm vùng ngoài tông môn", 96, "tieu_de")
    S.text(W - 90, 92, f"{len(vat_pham.LIST)} món, xếp theo vùng", 38, "dam", DIM, "r")
    S.text(W - 90, 142, "Không cùng tỉ lệ: số cm là cạnh dài nhất. Chữ xanh: đang có trong game", 30, "thuong", DIM, "r")
    for i, nhom in enumerate(vat_pham.NHOM):
        y = 230 + h * i
        S.rect(90, y - 14, W - 180, 2, LINE)
        qs = [q for q in vat_pham.LIST if q.info["vung"] == nhom]
        S.para(90, y + 160, nhom, 380, 42, "tieu_de", INK, 1.2)
        cot = (W - 90 - 500) / 7
        for j, q in enumerate(qs):
            cx = 500 + cot * (j + 0.5)
            S.paste(np.clip(resize(bieu_tuong(q), 280, 280), 0, 1), cx - 140, y + 4)
            S.text(cx, y + 318, q.name, 32, "dam", GREEN if q.info["co"] else INK, "c")
            S.text(cx, y + 354, f"{cm(q.info['cm'])} cm", 25, "thuong", DIM, "c")
    p = os.path.join(OUT, "TongHop.png")
    S.save(p)
    b = oiio.ImageBuf(p)
    b.specmod().attribute("Compression", "jpeg:92")
    b.write(p[:-4] + ".jpg")
    os.remove(p)
    print("BANVE", p[:-4] + ".jpg", W, S.h)


if __name__ == "__main__":
    os.makedirs(os.path.join(OUT, "BieuTuong"), exist_ok=True)
    chon = [int(v) for v in OPTS["nhom"].split(",")] if "nhom" in OPTS else range(1, len(vat_pham.NHOM) + 1)
    if "tonghop" not in OPTS:
        for k in chon:
            to(k, vat_pham.NHOM[k - 1])
    if "nhom" not in OPTS:
        tong_hop()
