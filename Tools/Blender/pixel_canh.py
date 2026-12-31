"""Vẽ ô nền pixel của thế giới mở từ các lớp thô (the_gioi_lop.py) và bộ cây đá vẽ sẵn (Tools/WorldNature.mjs).

    <Blender>/5.3/python/bin/python.exe Tools/Blender/pixel_canh.py <thư mục lớp thô> <thư mục cây> <thư mục ra>
        [--only=0_-2,1_-3] [--lop=A] [--luong=6] [--tiep]
    …/python.exe Tools/Blender/pixel_canh.py che <thư mục ra> Assets/Art/TheGioi        (bản đồ che, sau khi đủ mọi ô)

Ra <vùng>/Tiles/<lớp>_<hàng>_<cột>.png như Assets/Art/TheGioi: A_ cảnh, B_ cảnh khi vật che ẩn đi, D_ độ sâu, O_ số hiệu vật
che (16 bit), L_ đèn đêm, M_ mặt nạ chuyển động. Ô nào có vật thấp hay đá nằm sau vật che thì có thêm E_: độ sâu của chúng (16 bit).

Lưới vẽ 24 điểm mỗi mét, thẳng hàng với tông môn (nền cỏ, vách núi lấy từ SectTerrain.png, VachNuiPixel.png). Mỗi ô 768 điểm.
Cách vẽ:
    đất    mỗi loại đất (cỏ, lá mục, đất nện, đá, tuyết, đất đỏ, cát, tro, sỏi) một mảng hoa văn lặp, dán theo màn hình nên
           điểm vẽ không méo trên sườn dốc; bóng nắng chia vài nấc; mép hai loại đất răng cưa, có gờ tối
    vật    mỗi chất liệu một dải tám màu (sẫm ngả lam, sáng ngả vàng); nấc màu theo vân chất liệu, hướng mặt và bóng nắng;
           mép khối sáng, khe tối, viền xanh đen ngoài hình
    nước   mảng màu theo nhiễu, viền bờ sáng (trong Unity shader vẽ lại phần động)
    cây đá dán hình vẽ sẵn, đứng thẳng ở gốc
"""
import glob
import gzip
import json
import os
import re
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor

import numpy as np
import OpenImageIO as oiio

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixel import ghi, lab, rgb  # noqa: E402

G, SS, O = 24, 2, 32
N = G * O
S30, C30 = 0.5, 3 ** 0.5 / 2
GOC = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."))


def mau(s):
    return np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in s.split()], float) / 255


def anh(path):
    b = oiio.ImageBuf(path)
    return np.asarray(b.get_pixels(oiio.FLOAT))


def lan(v, dy, dx, bien=None):
    """Dời mảng: phần tử ra ở (y, x) là v[y - dy, x - dx]; mép lặp lại hoặc lấy giá trị bien."""
    r = np.roll(v, (dy, dx), (0, 1)).copy()
    for truc, d in ((0, dy), (1, dx)):
        if d:
            q = [slice(None)] * r.ndim
            q[truc] = slice(0, d) if d > 0 else slice(d, None)
            if bien is None:
                k = [slice(None)] * r.ndim
                k[truc] = slice(0, 1) if d > 0 else slice(-1, None)
                r[tuple(q)] = v[tuple(k)]
            else:
                r[tuple(q)] = bien
    return r


def bam(x, y, hat):
    k = (x.astype(np.int64) * 1836311903 + y.astype(np.int64) * 1013904223 + hat * 7919) & 0xffffffff
    k = ((k ^ (k >> 16)) * 0x7feb352d) & 0xffffffff
    k = ((k ^ (k >> 15)) * 0x846ca68b) & 0xffffffff
    return (k ^ (k >> 16)) / 4294967296.0


def nhieu(x, y, n, hat, vong=None):
    """Nhiễu giá trị, ô n điểm; vong: chu kỳ lặp tính bằng điểm."""
    a, b = np.floor(x / n), np.floor(y / n)
    r, t = x / n - a, y / n - b
    u, v = r * r * (3 - 2 * r), t * t * (3 - 2 * t)

    def tai(i, j):
        p, q = a + i, b + j
        if vong:
            p, q = p % (vong // n), q % (vong // n)
        return bam(p, q, hat)
    return ((1 - u) * tai(0, 0) + u * tai(1, 0)) * (1 - v) + ((1 - u) * tai(0, 1) + u * tai(1, 1)) * v


# ------------------------------------------------------------------ nền đất

V = 512
CO = mau("284e49 315d4d 3a6a50 457853 518657 5c9259 699f59 7eae5d 97bd61 b7ce70 d3dc85")
BANG = dict(
    co=CO,
    co_rung=mau("1c3540 224440 2a5243 336248 3f724c 4c814f 5d9153 76a457 93b65d b2c96c cfd982"),
    la=mau("2a2a35 38323a 483c3d 594741 6a5344 7b6147 8d724b a48750 bd9f5b d6bb70 ead68d"),
    dat=mau("5d4139 73503f 8b6348 a07650 b1875a c09866 cca873 d8b883 e4ca98 eedcb1 f6eccb"),
    tuyet=mau("7d94ba 93abca a9bfd7 bcd0e2 cddeea dce9f1 e8f2f6 f2f8f9 fafdfc ffffff ffffff"),
    do=mau("562a2b 6c342d 844031 9b4d36 af5b3d c06a46 ce7b51 da8e60 e5a477 efbd94 f7d7b6"),
    cat=mau("a07450 b2855b c39768 d1a876 dcb785 e5c495 ecd0a5 f2dcb6 f7e7c8 fbf0da fef8ea"),
    tro=mau("17161f 201d28 2a2630 353039 403a42 4d464c 5b5458 6b6365 7d7574 928a86 a8a099"),
    soi=mau("4a4850 5a5759 6a6663 7a756d 8a8478 9a9485 aaa494 bab4a3 c9c3b2 d7d2c3 e5e0d4"),
)


class Dat:
    """Mảng hoa văn lặp 512 x 512 của từng loại đất (chỉ số màu 0..10, kèm màu riêng của hoa)."""

    def __init__(self):
        self.y, self.x = np.mgrid[:V, :V].astype(float)
        self.hinh = {}
        t = anh(os.path.join(DUONG["nen"], "SectTerrain.png"))[..., :3]
        co = t[512:1024, :512]
        d = ((co[:, :, None] - CO[None, None]) ** 2).sum(-1)
        self.hinh["co"] = (d.argmin(-1), np.where(d.min(-1)[..., None] > 0.004, co, np.nan))
        self.hinh["co_rung"] = self.hinh["co"]
        f = self.nen((64, .42, 3), (16, .3, 5), (4, .18, 9), (2, .10, 11))
        self.hinh["la"] = (self.la_muc(f), None)
        self.hinh["dat"] = (self.dat_nen(f), None)
        self.hinh["tuyet"] = (self.tuyet(), None)
        self.hinh["do"] = (self.nut(self.nen((64, .4, 23), (16, .35, 25), (4, .25, 29)), 31), None)
        self.hinh["cat"] = (self.cat(), None)
        self.hinh["tro"] = (self.tro(), None)
        self.hinh["soi"] = (self.soi(), None)
        w = anh(os.path.join(DUONG["thht"], "VachNuiPixel.png"))[..., :3]
        self.vach = w
        lw = lab(w.reshape(-1, 3)).reshape(w.shape)
        xanh = lw[..., 1] < -0.028           # rêu bám trên vách
        self.vach_l, self.vach_reu = lw[..., 0], xanh
        self.vach_xanh = (lw[..., 1] < -.045) & (lw[..., 2] > .02)     # cỏ, dây leo xanh tươi bám trên vách

    def nen(self, *tang):
        return sum(k * nhieu(self.x, self.y, n, h, V) for n, k, h in tang)

    def rai(self, n, hat):
        r = np.random.default_rng(hat)
        return r, r.integers(0, V, (n, 2))

    def cham(self, a, x, y, v):
        a[int(y) % V, int(x) % V] = v

    def la_muc(self, f):
        a = np.clip(np.floor(f * 8 + 1.0), 2, 6).astype(int)
        r, p = self.rai(5200, 5)
        for x, y in p:                       # lá rụng: hai ba điểm, bóng dưới
            k, d = r.integers(6, 10), r.integers(0, 3)
            for i in range(r.integers(1, 4)):
                self.cham(a, x + i, y + (i if d == 1 else -i if d == 2 else 0), k)
                self.cham(a, x + i, y + 1 + (i if d == 1 else -i if d == 2 else 0), 1)
        r, p = self.rai(130, 6)
        for x, y in p:                       # cành khô
            t = r.uniform(-.6, .6)
            for i in range(r.integers(6, 15)):
                self.cham(a, x + i, y + i * t, 7)
                self.cham(a, x + i, y + i * t + 1, 1)
        return a

    def dat_nen(self, f):
        a = np.clip(np.floor(f * 3.4 + 3.6), 4, 6).astype(int)
        r, p = self.rai(900, 7)
        for x, y in p:
            n, k = r.integers(1, 5), r.choice((3, 4, 7))
            for i in range(n):
                self.cham(a, x + i, y, k)
        r, p = self.rai(240, 8)
        for x, y in p:                       # sỏi
            w = r.integers(1, 3)
            for i in range(-w, w + 1):
                self.cham(a, x + i, y + 1, 2)
                self.cham(a, x + i, y, 8 if i < 1 else 6)
                if abs(i) < w:
                    self.cham(a, x + i, y - 1, 9)
        return a

    def tuyet(self):
        f = self.nen((128, .5, 13), (32, .35, 15), (8, .15, 17))
        a = np.clip(np.floor(f * 7 + 2.4), 4, 7).astype(int)
        s = np.sin((self.y + 9 * nhieu(self.x, self.y, 64, 19, V)) * np.pi * 2 * 12 / V + 4 * nhieu(self.x, self.y, 128, 21, V))
        a[(s > .93) & (nhieu(self.x, self.y, 32, 22, V) > .55)] -= 1
        r, p = self.rai(420, 9)
        for x, y in p:
            self.cham(a, x, y, 9)
        return a

    def nut(self, f, hat):
        """Đất khô nứt: mảng sáng tối, vết nứt theo biên các ô."""
        a = np.clip(np.floor(f * 7 + 1.8), 3, 7).astype(int)
        r, p = self.rai(150, hat)
        X, Y = self.x + 7 * (nhieu(self.x, self.y, 16, hat + 1, V) - .5), self.y + 5 * (nhieu(self.x, self.y, 16, hat + 2, V) - .5)
        d = np.full((2, V, V), 1e9)
        c = np.zeros((2, 2, V, V))                             # vectơ tới hai tâm gần nhất
        for x, y in p:
            v = np.stack([(X - x + V / 2) % V - V / 2, 1.7 * ((Y - y + V / 2) % V - V / 2)])
            q = (v * v).sum(0)
            m0, m1 = q < d[0], (q >= d[0]) & (q < d[1])
            c[1] = np.where(m0, c[0], np.where(m1, v, c[1]))
            d[1] = np.where(m0, d[0], np.where(m1, q, d[1]))
            c[0], d[0] = np.where(m0, v, c[0]), np.where(m0, q, d[0])
        e = (d[1] - d[0]) / (2 * np.sqrt(((c[0] - c[1]) ** 2).sum(0)) + 1e-6)      # khoảng cách tới đường biên
        nut = (e < .75) & (nhieu(self.x, self.y, 32, hat + 3, V) > .38)
        a[lan(nut, 1, 0)] = np.minimum(a[lan(nut, 1, 0)] + 1, 8)
        a[nut] = 1
        r, p = self.rai(500, hat + 4)
        for x, y in p:
            self.cham(a, x, y, r.choice((2, 8)))
        return a

    def cat(self):
        f = self.nen((128, .45, 33), (32, .35, 35), (4, .2, 37))
        a = np.clip(np.floor(f * 5 + 2.9), 4, 6).astype(int)
        s = np.sin(np.pi * 2 * (self.y * 30 / V + 2.6 * nhieu(self.x, self.y, 128, 39, V) + .8 * nhieu(self.x, self.y, 32, 40, V)))
        m = nhieu(self.x, self.y, 64, 41, V) * .7 + nhieu(self.x, self.y, 16, 44, V) * .3       # gợn cát từng vạt, uốn theo gió
        a[(s > .80) & (m > .52)] += 1
        a[(s < -.86) & (m > .56)] -= 1
        r, p = self.rai(420, 42)
        for x, y in p:
            self.cham(a, x, y, r.choice((2, 8)))
        return a

    def tro(self):
        a = self.nut(self.nen((64, .4, 43), (16, .35, 45), (4, .25, 47)), 49)
        a = np.where(a == 1, 0, a)
        r, p = self.rai(260, 52)
        for x, y in p:
            self.cham(a, x, y, 9)
        return a

    def soi(self):
        f = self.nen((64, .4, 53), (16, .35, 55), (4, .25, 57))
        a = np.clip(np.floor(f * 6 + 2.0), 3, 6).astype(int)
        r, p = self.rai(1100, 58)
        for x, y in p:
            w = r.integers(1, 4)
            h = max(1, w - 1)
            for j in range(-h, h + 1):
                for i in range(-w, w + 1):
                    if (i / (w + .3)) ** 2 + (j / (h + .3)) ** 2 <= 1:
                        self.cham(a, x + i, y + j, 8 if j < 0 and i < 1 else 5 if j > 0 else 7)
            for i in range(-w, w + 1):
                self.cham(a, x + i, y + h + 1, 2)
        return a

    def lay(self, loai, gx, gy):
        k, rieng = self.hinh[loai]
        i, j = gx % V, gy % V
        c = BANG[loai][k[j, i]]
        if rieng is not None:
            r = rieng[j, i]
            c = np.where(np.isnan(r), c, r)
        return c

    def da(self, gx, gy, bang=None):
        """Vách đá theo màn hình. bang: đổi sang dải màu khác (đá đỏ, bazan)."""
        g = gy + np.floor(4 * np.sin(gx * .031) + 11 * np.sin(gx * .008) + 7 * np.sin(gx * .0173)).astype(int)
        lop_ = g // 100                                        # mỗi dải đá lệch ngang một đoạn riêng, nhìn không lặp
        x = (gx + (bam(lop_, lop_ * 0, 121) * 1024).astype(int)) % 1024
        # tấm vách nối với chính nó bằng một đường cắt thẳng: quanh đó lấy chỗ khác của tấm, mép so le theo từng phiến
        rang = 14 + 34 * bam(g // 13, lop_, 122)
        x = np.where((x < rang) | (x > 1023 - 34 * bam(g // 13, lop_, 123) - 14), (x + 512) % 1024, x)
        y = 14 + g % 100
        if bang is None:
            return self.vach[y, x]
        t = np.clip((self.vach_l[y, x] - .25) / .6, 0, .999)
        return bang[(t * (len(bang) - 1)).astype(int)]


DA_DO = mau("3c1c25 552629 70322d 8b4032 a54f39 ba6143 cc7650 dc8f64 eaad82 f4cba6")
DA_BAZAN = mau("100f17 1a1822 25222d 312d38 3d3843 4a444e 58515a 686168 7b7377 90888a")


# ------------------------------------------------------------------ vật

def dai(c, cham=1.0):
    """Dải tám màu của một chất liệu từ màu gốc (sRGB): nấc 4 là màu gốc, sẫm ngả lam tím, sáng ngả vàng."""
    L, a, b = lab(np.asarray(c, float))
    L = float(np.clip(L * 1.06 + .07, .30, .90))
    a, b = a * 1.35 * cham, b * 1.35 * cham
    d = np.array([-.36, -.265, -.175, -.085, 0, .07, .135, .20])
    LL = np.clip(L + d * (.55 + .6 * L), .13, .985)
    k = np.array([.5, .7, .85, .95, 1, 1, .9, .7])
    A = a * k + np.array([.012, .012, .008, .004, 0, 0, 0, 0])
    B = b * k + np.array([-.035, -.030, -.020, -.010, 0, .010, .018, .022])
    return np.clip(rgb(np.stack([LL, A, B], -1)), 0, 1)


# chất liệu vẽ bằng dải màu riêng, lấy từ bộ nhà cửa của tông môn: (đầu tên, dải màu)
NGOI = mau("0b2030 0e3140 114655 14606a 1b7f80 2fa090 63c4a5 a9e4c0")
RIENG = [
    ("RidgeTile", mau("0b1f2c 0f2f3b 13424c 185a62 22787c 38988f d9a24a ffdf80")),
    ("RidgeTeal", mau("0b1f2c 0f2f3b 13424c 185a62 22787c 38988f d9a24a ffdf80")),
    ("RoofTiles", NGOI),
    ("RedLacquer", mau("2a1424 451a29 65212c 8a2c30 ae3b35 cf5440 e67b55 f5a878")),
    ("Thatch", mau("4a2c22 6d421f 935e24 b97c2c d79a38 ecb94c f8d672 fff0a8")),
    ("Straw", mau("4a2c22 6d421f 935e24 b97c2c d79a38 ecb94c f8d672 fff0a8")),
    ("Hay", mau("4a2c22 6d421f 935e24 b97c2c d79a38 ecb94c f8d672 fff0a8")),
    ("Lacquer", mau("2a1424 451a29 65212c 8a2c30 ae3b35 cf5440 e67b55 f5a878")),
    ("Gold", mau("472638 864026 bc6529 e69737 f8be56 ffdf80 fff5bb fffff0")),
    ("Bronze", mau("241a2a 442a33 6b4033 955b38 bd7f45 dba65c f0cb84 fff0bd")),
    ("Jade", mau("102437 15384a 155569 127a84 16a5a0 3bd8b4 93f5cf edffe1")),
    ("Log", mau("231c25 40262a 5b3230 7d4633 a0603f bb804d d99e60 edbc7a")),
    ("Plank", mau("231c25 40262a 673932 8b4e34 ab6741 bb804d d99e60 edbc7a")),
    ("Timber", mau("231c25 3a242a 533031 704033 8e5538 a96e45 c68b57 e0ad77")),
    ("Wood", mau("231c25 3a242a 533031 704033 8e5538 a96e45 c68b57 e0ad77")),
    ("AgedBlocks", mau("1a2432 2b3946 40505b 586a70 728486 8d9c97 aab4a6 cbd0b8")),
    ("Ruin", mau("1a2432 2b3946 40505b 586a70 728486 8d9c97 aab4a6 cbd0b8")),
    ("StoneBlocks", mau("1a2034 33354d 4b536c 65718a 8493a5 a5b3be c7d0d2 e6e6d8")),
    ("Stone", mau("1a2034 33354d 4b536c 65718a 8493a5 a5b3be c7d0d2 e6e6d8")),
    ("Flagstones", mau("3a4350 525d67 6b767c 848e90 9ba3a1 b0b6af c4c8bc d8dacb")),
    ("Paving", mau("3a4350 525d67 6b767c 848e90 9ba3a1 b0b6af c4c8bc d8dacb")),
    ("Canvas", mau("4b3a46 6e5650 937a62 b69c78 d3bd92 e7d7ae f5ebca fffbe8")),
    ("CanvasDark", mau("33283a 4d3b40 6b5347 8a6e53 a88b65 c2a77c d9c49a eedfbd")),
]
# cảnh đỉnh (canh_dinh.py)
RIENG += [
    ("DinhThep", mau("0f1c2c 1b3144 2a4a5e 3c667a 568796 7eaab4 b0cfd2 e4f3f0")),
    ("DinhLuoi", mau("1c2b3c 36505f 56757f 7c9aa0 a2bcbe c8dbd8 e8f3ee ffffff")),
    ("DinhDong", mau("241a2a 4a2b30 74442f a0652f c98c3e e9b555 fbd980 fff3bd")),
    ("DinhXich", mau("12101c 221d2c 352e3c 4c434e 675b62 867a7a a99d96 cdc3b4")),
    ("DinhPhu", mau("0d3a52 14607c 1f8fb0 35bfe0 6fe3f2 a8f6fb d8ffff ffffff")),
    ("DinhMaTroi", mau("0d3a52 14607c 1f8fb0 35bfe0 6fe3f2 a8f6fb d8ffff ffffff")),
    ("DinhVaiDo", mau("2a0f20 521628 7f1f2c ad2d30 d3442f ee6a3f fb9a62 ffd0a0")),
    ("DinhCotMa", mau("1d1722 382c34 574446 78605a 98806f b8a188 d6c3a3 f0e4c6")),
    ("DinhSungMa", mau("0c0a14 1a1420 2b202c 40303a 58444a 75605e 968078 bca898")),
    ("DinhCotLong", mau("33283a 57463f 7d664f a18a66 c0aa80 d9c79c eee1bc fffbe6")),
    ("DinhGacLong", mau("241a28 43302f 664936 88653f a7834f c2a269 dbc18b f2e2b8")),
    ("DinhSen0", mau("7a4a6c a86a86 cf8fa2 e8b2b8 f6cfcd fde4da fff4ea ffffff")),
    ("DinhSen1", mau("5a2350 8a3465 b84a76 da6a8a f08ea0 fbb3b6 ffd6cc fff1e4")),
    ("DinhSen2", mau("3c1440 681f52 962d61 c13f6c de5a7a f27f8e ffaaa6 ffd8c6")),
    ("DinhLaSen", mau("0c2430 123c38 17543f 206f46 35904c 5cb055 92cc65 cfe88a")),
    ("DinhGanSen", mau("123c38 1f6846 2f8a4c 4fa654 7cc062 a8d671 cfe88a eef6b8")),
    ("DinhNhuy", mau("6b3b1f a0622a d0892f f0b13f ffd05c ffe588 fff5bc ffffff")),
]
TINH_THE = ("SpiritCrystal", "IceCrystal", "VioletCrystal")


def chat_lieu(ten):
    """(kiểu, dải màu) của một chất liệu theo tên."""
    t = ten.split(".")[0]
    if t in ("FallsWater", "BrookFalls"):
        return "thac", None
    if t == "Foam":
        return "bot", None
    if t == "BarrierGlow":
        return "man", None
    if t in ("Flame", "Fire", "LanternFire"):
        return "dom", None
    if "Water" in t and not t.startswith(("Paddy", "Well")):
        return "nuoc", None
    if t in ("WorldGround",):
        return "dat", None
    if t == "LavaFlow":
        return "lua", None
    khop = [r for r in RIENG if t.lower().startswith(r[0].lower())]
    return ("vat", max(khop, key=lambda r: len(r[0]))[1]) if khop else ("vat", None)


def srgb(c):
    c = np.clip(c, 0, None)
    return np.where(c <= .0031308, 12.92 * c, 1.055 * np.power(np.maximum(c, 1e-9), 1 / 2.4) - .055)


def chon(L, so):
    """Mỗi điểm vẽ lấy một điểm render đại diện: vật chiếm nhiều nhất, trong đó điểm gần camera nhất."""
    vat = L["vat"].astype(int) * 1024 + L["chat"]
    h, w = vat.shape[0] // SS, vat.shape[1] // SS
    kh = lambda a: a.reshape(h, SS, w, SS, *a.shape[2:]).swapaxes(1, 2).reshape(h, w, SS * SS, *a.shape[2:])
    v, s = kh(vat), kh(L["sau"])
    dem = (v[..., None] == v[..., None, :]).sum(-1)
    k = (dem * 1e5 - s).argmax(-1)
    lay = lambda a: np.take_along_axis(kh(a), k.reshape(h, w, 1, *[1] * (a.ndim - 2)), 2)[:, :, 0]
    r = {n: lay(L[n]).astype(float) if L[n].dtype.kind == "f" else lay(L[n]).astype(int) for n in L if n not in ("mau", "nang", "sang")}
    cung = (v == np.take_along_axis(v, k[..., None], 2))[..., None]
    for n in ("mau", "nang", "sang"):
        r[n] = (kh(L[n]).astype(float) * cung).sum(2) / cung.sum(2)
    q = lay(so).astype(int)
    le = np.ones((h, w), bool)                             # số hiệu lẻ một điểm (trộn ở mép hai vật): lấy theo điểm bên cạnh
    for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        le &= lan(q, a, b) != q
    r["so"] = np.where(le & (np.bincount(q.ravel())[q] < 40), lan(q, 0, 1), q)
    return r


def loi_mon(P, x, y):
    """Vẽ lối mòn cát (quy_hoach.TRAILS) lên lớp loại đất của các điểm đại diện, x, y là chỗ của điểm trên mặt bằng."""
    from quy_hoach import trail_cover
    c = trail_cover(x, y)
    if c.any():
        d = P["dat"] = P["dat"].copy()
        d[..., 6] = np.maximum(d[..., 6], c)                # cát
        d[..., 1] = np.minimum(d[..., 1], 1 - c)            # không còn đá lộ


def nap_bac(the_gioi):
    """Lưới bờ bậc của các vùng có <vùng>_Bank.bytes (the_gioi.step_banks): {gốc, cỡ ô, phủ, trên, dưới, gần}. phủ: 1 ở
    sườn bậc (đã làm mịn mép ô lưới), trên/dưới: độ cao mặt bậc phía trên, phía dưới sườn, gần: cách chỗ đi được
    không quá BAC_GAN mét."""
    ra = []
    for f in sorted(glob.glob(os.path.join(the_gioi, "*", "*_Bank.bytes"))):
        v = os.path.basename(f)[:-len("_Bank.bytes")]
        p = os.path.join(the_gioi, v, v)
        with open(p + ".json", encoding="utf-8") as fh:
            g = json.load(fh)["grid"]
        co = (g["ny"], g["nx"])
        b, h = np.fromfile(f, np.uint8).reshape(co), np.fromfile(p + "_Height.bytes", "<i2").reshape(co) * .01
        gy, gx = np.gradient(h, g["cell"])
        s = ((b & 1 > 0) & (np.hypot(gx, gy) > BAC_DOC)).astype(float)
        s = np.where(sum(lan(s, j, i, 0) for j in (-1, 0, 1) for i in (-1, 0, 1)) >= 3, s, 0)      # ô lẻ thì bỏ
        mo = sum(k * lan(s, j, i, 0) for j, i, k in ((0, 0, .36), (1, 0, .12), (-1, 0, .12), (0, 1, .12), (0, -1, .12),
                                                     (1, 1, .04), (1, -1, .04), (-1, 1, .04), (-1, -1, .04)))
        tren, duoi = np.where(s > 0, h, -1e3), np.where(s > 0, h, 1e3)
        for _ in range(5):                                 # lan 1,25 m: qua hết bề ngang sườn, chưa sang bậc khác
            tren = np.max([lan(np.maximum(tren, np.where(mo > 0, h, -1e3)), j, i, -1e3) for j in (-1, 0, 1) for i in (-1, 0, 1)], 0)
            duoi = np.min([lan(np.minimum(duoi, np.where(mo > 0, h, 1e3)), j, i, 1e3) for j in (-1, 0, 1) for i in (-1, 0, 1)], 0)
        # có ô đi được trong ô vuông BAC_GAN mét quanh nó không: đếm bằng bảng tổng dồn
        n = round(BAC_GAN / g["cell"])
        c = np.pad((b == 0).astype(np.int32).cumsum(0).cumsum(1), ((1, 0), (1, 0)))
        j0, j1 = (np.clip(np.arange(co[0]) + k, 0, co[0])[:, None] for k in (-n, n + 1))
        i0, i1 = (np.clip(np.arange(co[1]) + k, 0, co[1])[None] for k in (-n, n + 1))
        gan = c[j1, i1] - c[j0, i1] - c[j1, i0] + c[j0, i0] > 0
        ra.append(dict(x0=g["x0"], y0=g["y0"], cell=g["cell"], phu=mo, tren=tren, duoi=duoi, gan=gan))
    return ra


BAC_DOC = .75        # sườn dốc hơn chừng này (m/m) mới vẽ vách đá; ngưỡng chặn đi bộ là the_gioi_dat.SLOPE_WALK
CO_LOAI, DA_LOAI = ("co", "co_rung", "la"), ("da", "da_do", "bazan")
VACH_CUA = dict(do="da_do", cat="da_do", da_do="da_do", tro="bazan", bazan="bazan")      # đất nào thì vách đá ấy, còn lại đá xám
BAC_GAN = 6.0        # chỉ đổi tuyết thành vách ở sườn cách chỗ đi được không quá chừng này (m), núi tuyết xa giữ nguyên
BAC_CAO = 4.2        # sườn cao hơn chừng này (m) là vách núi: chỉ có đá, không vẽ mép cỏ và chân vách


def bo_bac(bac, x, y):
    """(phủ 0..1, chiều cao sườn, có gần chỗ đi được không) của bờ bậc ở các điểm mặt bằng."""
    phu, cao, gan = np.zeros(x.shape), np.zeros(x.shape), np.zeros(x.shape, bool)
    for b in bac:
        fx, fy = (x - b["x0"]) / b["cell"] - .5, (y - b["y0"]) / b["cell"] - .5
        h, w = b["phu"].shape
        m = (fx >= 0) & (fy >= 0) & (fx < w - 1) & (fy < h - 1)
        if not m.any():
            continue
        i, j = np.floor(fx[m]).astype(int), np.floor(fy[m]).astype(int)
        tx, ty = fx[m] - i, fy[m] - j
        lay = lambda a: (a[j, i] * (1 - tx) + a[j, i + 1] * tx) * (1 - ty) + (a[j + 1, i] * (1 - tx) + a[j + 1, i + 1] * tx) * ty
        phu[m] = np.maximum(phu[m], lay(b["phu"]))
        q = b["tren"][j, i] - b["duoi"][j, i]
        cao[m] = np.maximum(cao[m], np.where(np.abs(q) < 50, q, 0))
        gan[m] |= b["gan"][j, i]
    return phu, cao, gan


def chuoi_doc(m):
    """Với mỗi điểm của mặt nạ m: cách đầu trên, cách đầu dưới của đoạn dọc liền nhau chứa nó (điểm)."""
    h, w = m.shape
    tren, duoi = np.zeros((h, w), int), np.zeros((h, w), int)
    dem = np.zeros(w, int)
    for j in range(h):
        dem = np.where(m[j], dem + 1, 0)
        tren[j] = dem - 1
    dem = np.zeros(w, int)
    for j in range(h - 1, -1, -1):
        dem = np.where(m[j], dem + 1, 0)
        duoi[j] = dem - 1
    return tren, duoi


def trung_vi(a):
    return np.median(np.stack([lan(a, j, i) for j in (-1, 0, 1) for i in (-1, 0, 1)]), 0)


NANG = 1.18         # độ rọi của mặt đất phẳng ngoài nắng (đo trên lớp thô)


def bong(c, t):
    """Tối màu theo nấc nắng t (0 bóng .. 1 nắng): bóng ngả lam."""
    k = np.array([.40, .47, .60]) * (1 - t[..., None]) + t[..., None]
    return c * k


def nac(t, muc):
    m = np.asarray(muc)
    return m[np.abs(t[..., None] - m).argmin(-1)]


def ve(L, so, u0, v0, D, chat, tb, le=0, nha=(), ten_vat=()):
    """Vẽ một ô, kể cả lề `le` điểm mỗi bên (viền, bờ nước nhìn sang được ô bên cạnh nên chỗ nối không lộ)."""
    P = chon(L, so)
    h, w = P["chat"].shape
    j, i = np.mgrid[:h, :w]
    gx, gy = i - le + round(u0 * G) + 24 * 4096, j - le - round((v0 + O) * G) + 24 * 4096
    sau, chat_i, huong = P["sau"], P["chat"], P["huong"]
    ten = [""] + chat
    kieu = np.array([chat_lieu(t)[0] if t else "troi" for t in ten])[chat_i]
    kieu = np.where(sau > 5e3, "troi", kieu)
    t = trung_vi(P["nang"].mean(-1)) / NANG
    ra = np.zeros((h, w, 3))
    # ---- đất
    la_dat = kieu == "dat"
    v = v0 + O - (j - le + .5) / G
    loi_mon(P, u0 + (i - le + .5) / G, S30 * v + C30 * np.where(sau > 5e3, 0, sau))
    d = P["dat"]
    n1 = nhieu(gx, gy, 18, 71) * .6 + nhieu(gx, gy, 6, 72) * .4 - .5
    rang = n1 * .42 + (bam(gx, gy, 73) - .5) * .06
    dirt, rock, litter, red, tro, soi, cat, tuyet = (d[..., k] + rang for k in range(8))
    kt = [("co", np.ones((h, w), bool)), ("co_rung", litter > .16), ("la", litter > .5), ("dat", dirt > .45), ("da", rock > .5),
          ("soi", (soi > .45) & (rock <= .5) & (dirt <= .45)), ("do", (red > .5) & (cat <= .5) & (dirt <= .45) & (rock <= .5)),
          ("cat", (red > .5) & ((cat > .5) | (dirt > .45)) & (rock <= .5)), ("da_do", (red > .5) & (rock > .5)),
          ("tro", (tro > .5) & (rock <= .5)), ("bazan", (tro > .5) & (rock > .5)), ("tuyet", tuyet > .45)]
    loai = np.zeros((h, w), int)
    for k, (_, m) in enumerate(kt):
        loai[m] = k
    # sườn bậc thang (bờ bậc phải nhảy qua): vách đá, mép cỏ rủ vẽ sau khi tô bóng
    u_, d_ = u0 + (i - le + .5) / G, np.where(sau > 5e3, 0, sau)
    y_ = S30 * v + C30 * d_
    phu, cao_bac, gan_bac = bo_bac(KHO.get("bac", ()), u_ + n1 * .6, y_ + n1 * .3)      # mép lượn theo nhiễu, không thẳng đuột
    bac = la_dat & (phu + (bam(gx // 2, gy // 2, 141) - .5) * .10 > .5) & (cao_bac > .7)
    ten_dat = [n for n, _ in kt]
    bac &= (loai != ten_dat.index("tuyet")) | gan_bac      # tuyết trên núi xa thì để nguyên
    loai = np.where(bac, np.array([ten_dat.index(VACH_CUA.get(n, "da")) for n in ten_dat])[loai], loai)
    for k, (n, _) in enumerate(kt):
        m = la_dat & (loai == k)
        if not m.any():
            continue
        if n in ("da", "da_do", "bazan"):
            ra[m] = D.da(gx[m], gy[m], {"da": None, "da_do": DA_DO, "bazan": DA_BAZAN}[n])
        else:
            ra[m] = D.lay(n, gx[m], gy[m])
    # sườn: sáng tối theo hướng mặt, nấc rõ hơn trên đá
    da = la_dat & np.isin(loai, [k for k, (n, _) in enumerate(kt) if n in ("da", "da_do", "bazan")])
    # núi đá: sườn đón nắng sáng hẳn lên, sườn khuất tối, để từ xa vẫn thấy sống núi
    doc_ = np.clip(1 - trung_vi(huong[..., 2]), 0, 1)
    tay = trung_vi(huong[..., 0])
    td = .28 + .92 * np.clip(t, 0, 1.25) - (.55 * tay) * (doc_ > .03) + .06
    tn = np.where(da, nac(np.clip(td, .3, 1.7), (.34, .48, .62, .78, .95, 1.12, 1.30, 1.48)), nac(np.clip(t, .22, 1), (.25, .5, .75, 1.0)))
    ra = np.where(la_dat[..., None], bong(ra, tn), ra)
    # gờ giữa hai loại đất: điểm nằm ngay dưới loại cao hơn (cỏ, tuyết) tối đi
    cao_hon = np.array([dict(co=5, co_rung=5, la=4, tuyet=6, da=3, da_do=3, bazan=3).get(n, 1) for n, _ in kt])[loai]
    tren = lan(cao_hon, 1, 0)
    go = la_dat & lan(la_dat, 1, 0) & (tren > cao_hon) & (tren >= 5)
    ra[go] *= np.array([.62, .64, .72])
    go2 = la_dat & lan(go, 1, 0) & (bam(gx, gy, 74) > .45)
    ra[go2] *= np.array([.82, .84, .88])
    if bac.any():
        ve_bo_bac(ra, D, bac & (cao_bac < BAC_CAO), la_dat & ~(bac & (cao_bac >= BAC_CAO)), sau, gx, gy, np.where(da, tn, np.clip(tn, .5, 1)),
                  np.array(ten_dat)[loai])
    # ---- vật
    vat = kieu == "vat"
    if vat.any():
        ks = P["mau"]
        nz, ny, nx = huong[..., 2], huong[..., 1], huong[..., 0]
        L0 = lab(np.clip(srgb(ks), 0, 1).reshape(-1, 3)).reshape(h, w, 3)
        muc = np.full((h, w), 4.0)
        for c in np.unique(chat_i[vat]):
            m = vat & (chat_i == c)
            tm, lech = tb[c][:2]
            muc[m] = 4 + np.clip((L0[m][:, 0] - tm[0]) / max(lech, .02), -1.6, 1.6) * min(1.0, lech / .05) * .95
        chieu = np.where(nz > .72, .75, np.where(ny < -.35, -.35, np.where(nx < -.4, .15, -1.0)))
        chieu = np.where((nz > .3) & (nz <= .72), .2 - .5 * (nx > .35), chieu)
        muc += chieu - np.where(t < .13, 2.0, np.where(t < .27, 1.1, np.where(t < .5, .4, np.where(t > .97, -.25, 0))))
        # mép khối: mặt trên giáp mặt đứng thì sáng, khe và chỗ khuất thì tối
        khoa = P["vat"]
        muc[np.isin(chat_i, [k for k, n in enumerate(ten) if n.startswith("RoofTiles")])] -= .85
        duoi_ny, duoi_nz, duoi_s, duoi_k = lan(ny, -1, 0), lan(nz, -1, 0), lan(sau, -1, 0), lan(khoa, -1, 0)
        mep = vat & (nz > .5) & (duoi_nz < .35) & (duoi_ny < -.4) & (np.abs(duoi_s - sau) < .4)
        muc[mep] += 1.6
        tren_s = lan(sau, 1, 0)
        rom = np.isin(chat_i, [k for k, n in enumerate(ten) if n.startswith(("Thatch", "Hay"))])
        if rom.any():                                  # mái tranh: từng lớp rơm so le, mép dưới mỗi lớp tối
            ngang_ = np.where(np.abs(nx) > np.abs(ny) * 1.2, (S30 * (gy * 0) + (P["sau"] * C30 + .5 * (-gy / G))) * G, gx)
            cao_ = P["cao"] / .235 + .12 * np.sin(ngang_ * .21) + .10 * nhieu(ngang_, gy * 0, 9, 61)
            hang = np.floor(cao_)
            f = cao_ - hang
            cot = np.floor((ngang_ + 5 * bam(hang, hang * 0, 62)) / 6)
            s1, s2 = bam(cot, hang, 63), bam(np.floor(ngang_ / 2), hang, 64)
            muc = np.where(rom, 3.3 + 1.7 * s1 + 1.1 * (f > .72) - 2.6 * (f < .17 + .13 * s1) - .9 * (s2 > .82) + .6 * chieu, muc)
        khe = np.zeros((h, w), bool)
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = lan(sau, a, b)
            khe |= vat & (sau - q > .16) & (sau - q < 60) & np.isin(lan(kieu, a, b), ("vat",))
        muc[khe] -= 1.7
        bang = np.zeros((len(ten), 8, 3))
        rieng = np.zeros(len(ten), bool)
        for c in np.unique(chat_i[vat]):
            b = chat_lieu(ten[c])[1]
            if ten[c].startswith(("RoofTiles", "RidgeTile")) and tb[c][0][1] > .012:      # mái đỏ sẫm của thành quỷ
                b = None
            bang[c] = b if b is not None else dai(rgb(tb[c][0]))
            rieng[c] = b is None and tb[c][2] > .035          # chất liệu nhiều màu (cửa sổ chạm, thảm): giữ sắc từng điểm
        k = np.clip(np.floor(muc + .5), 0, 7).astype(int)
        cv = bang[chat_i, k]
        m = vat & rieng[chat_i]
        if m.any():
            q = L0[m].copy()
            q[:, 0] = np.clip(np.round((q[:, 0] * 1.06 + .05 + (muc[m] - 4) * .055) / .06) * .06, .14, .97)
            q[:, 1:] = np.round(q[:, 1:] * 1.3 / .025) * .025
            cv[m] = np.clip(rgb(q), 0, 1)
        ra[vat] = cv[vat]
        e = P["sang"].max(-1)
        tt = vat & np.isin(chat_i, [k for k, n in enumerate(ten) if n.startswith(TINH_THE)])
        if tt.any():                                   # tinh thể: mặt sáng, mặt khuất, cạnh trắng
            b = np.zeros((len(ten), 8, 3))
            for c in np.unique(chat_i[tt]):
                L1, a1, b1 = tb[c][0]
                f = np.hypot(a1, b1) + 1e-6
                b[c] = np.clip(rgb(np.stack([np.array([.36, .48, .60, .71, .80, .88, .95, .99]),
                                             a1 / f * np.array([.075, .10, .115, .11, .09, .065, .035, .008]),
                                             b1 / f * np.array([.075, .10, .115, .11, .09, .065, .035, .008])], -1)), 0, 1)
            k = np.where(nx < -.25, 5, np.where(nx < .2, 4, np.where(nx < .6, 2, 1))) + (nz > .5)
            canh_ = np.zeros((h, w), bool)
            for a, c in ((0, 1), (0, -1)):
                canh_ |= tt & lan(tt, a, c) & (np.abs(nx - lan(nx, a, c)) > .35) & (nx < lan(nx, a, c))
            soc = tt & ((gx * 2 + gy) % 23 < 2) & (nx < .2)
            k = np.where(canh_, 7, np.where(soc, k + 1, k))
            ra[tt] = b[chat_i, np.clip(k, 0, 7)][tt]
        m = vat & (e > .25) & ~tt
        if m.any():
            q = srgb(P["sang"][m] / np.maximum(P["sang"][m].max(-1, keepdims=True), 1e-6))
            ra[m] = np.clip(.14 + .86 * np.round(q * 6) / 6, 0, 1) * (.68 + .32 * (np.clip(muc[m], 2, 6)[:, None] - 2) / 4)
    phat = np.where((vat | (kieu == "lua") | (kieu == "dom") | (kieu == "man"))[..., None], np.clip(P["sang"], 0, 1.5), 0)
    mat_tien(ra, phat, P, nha, ten_vat, u0, v0, le)
    # ---- nước, dung nham
    dom = kieu == "dom"
    if dom.any():                                      # lửa: lõi trắng vàng, mép đỏ cam
        lop, s_ = np.zeros((h, w), int), dom.copy()
        for _ in range(5):
            s_ = s_ & lan(s_, 1, 0, False) & lan(s_, -1, 0, False) & lan(s_, 0, 1, False) & lan(s_, 0, -1, False)
            lop += s_
        ra[dom] = mau("d8402a f47a2c ffae3c ffd95e fff3a8 fffbe0")[lop[dom]]
    man = kieu == "man"
    if man.any():                                      # màn kết giới: dải sáng dọc trên màu của nó
        for c in np.unique(chat_i[man]):
            m = man & (chat_i == c)
            e = P["sang"][m].astype(float) + P["mau"][m] * .3
            e = e.mean(0) / max(e.mean(0).max(), 1e-6)
            L1, a1, b1 = lab(np.clip(srgb(e), 0, 1))
            b = np.clip(rgb(np.stack([np.array([.42, .52, .62, .74, .88]), np.array([.9, 1, 1, .8, .4]) * a1, np.array([.9, 1, 1, .8, .4]) * b1], -1)), 0, 1)
            v = .55 * nhieu(gx * 1.0, gy * .10, 7, 131) + .30 * nhieu(gx * 1.0, gy * .3, 3, 132) + .15 * nhieu(gx, gy, 12, 133)
            ra[m] = b[np.digitize(v, (.3, .44, .58, .72))][m]
    thac = kieu == "thac"
    if thac.any():
        ra[thac] = ve_thac(gx, gy)[thac]
    bot = kieu == "bot"
    if bot.any():
        q = nhieu(gx, gy, 5, 87) * .6 + nhieu(gx, gy, 2, 88) * .4
        ra[bot] = mau("4fa6b4 8fd3cf c9f0e4 f4fffb")[np.digitize(q, (.3, .45, .6))][bot]
    nuoc = kieu == "nuoc"
    ma = np.zeros((h, w), int)                         # lớp M: loại chuyển động (MA), độ sáng, hướng nước chảy
    toi = np.ones((h, w))
    if nuoc.any():
        c, toi, mep_nuoc = ve_nuoc(gx, gy, nuoc, kieu, t)
        ra[nuoc] = c[nuoc]
        ma[nuoc] = MA["nuoc"] + mep_nuoc[nuoc]
    lua = kieu == "lua"
    if lua.any():
        ra[lua] = ve_lua(gx, gy)[lua]
    troi = kieu == "troi"
    if troi.any():
        ra[troi] = ve_troi(gx, gy)[troi]
    # ---- viền ngoài: điểm phía sau sát mép vật
    so_ra = P["so"].copy()
    sau_ra = sau.copy()
    vien = np.zeros((h, w), bool)
    gan = np.full((h, w), 1e9)
    mv = np.zeros((h, w, 3))
    for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        q, qv, qs = lan(sau, a, b), lan(vat, a, b), lan(P["so"], a, b)
        m = qv & (sau - q > .30) & (P["vat"] != lan(P["vat"], a, b)) & (q < gan)
        vien |= m
        gan = np.where(m, q, gan)
        so_ra = np.where(m, qs, so_ra)
        mv = np.where(m[..., None], lan(ra, a, b), mv)
    ra = np.where(vien[..., None], mv * .16 + np.array([.062, .085, .135]), ra)
    # mép sườn đất che thứ ở xa phía sau (nhà, đất khác): một nét tối, không thì nhìn như hình bị cắt ngang; đồi thoải che
    # đất cùng loại thì nét nhạt, sườn càng cao nét càng rõ
    suon, ms, dam = np.zeros((h, w), bool), np.zeros((h, w, 3)), np.zeros((h, w))
    for a, b in ((-1, 0), (0, 1), (0, -1), (1, 0)):
        m = ~vien & ~suon & (kieu != "troi") & lan(la_dat, a, b, False) & (sau - lan(sau, a, b) > .55)
        suon |= m
        ms = np.where(m[..., None], lan(ra, a, b), ms)
        cung = la_dat & (lan(loai, a, b) == loai)
        dam = np.where(m, np.where(cung, np.clip((sau - lan(sau, a, b) - .55) / 6, 0, .7), 1), dam)
    dam = dam[..., None]
    ra = np.where(suon[..., None], ms * (.80 - .46 * dam) + np.array([.045, .062, .10]) * dam, ra)
    if KHO.get("bac"):                                 # bờ bậc quay lưng về camera: sườn khuất, chỉ thấy mép
        phu, cao_bac, _ = bo_bac(KHO["bac"], u_, y_ + .6)
        ve_mep_khuat(ra, D, la_dat & ~vien & ~bac & ((phu > .3) & (cao_bac > .7)), la_dat & ~vien, sau, np.array(ten_dat)[loai], gx, np.clip(tn, .5, 1))
    sau_ra = np.where(vien, gan, sau_ra)
    # chân vật chạm đất: một vệt tối
    cham = la_dat & ~vien & lan(vat, 1, 0)
    ra[cham] *= np.array([.60, .62, .70])
    phat[vien] = 0
    for m, k in ((thac, "thac"), (bot, "bot"), (lua, "lua"), (dom, "dom"), (man, "man")):
        ma[m] = MA[k]
    ma[vien | suon] = 0
    chay = np.where(nuoc & (ma > 0), huong_chay(u0 + (i - le + .5) / G, v0 + O - (j - le + .5) / G, sau), 0)
    dong = np.stack([ma * 28 / 255, toi, chay], -1)
    return np.clip(ra, 0, 1), sau_ra, so_ra, dict(vat=P["vat"], kieu=kieu, phat=phat, dong=dong, huong=np.where(((kieu == "dat") | nuoc)[..., None], [0, 0, 1.0], huong))


def ve_bo_bac(ra, D, bac, la_dat, sau, gx, gy, t, loai):
    """Mép bờ bậc. Bậc trên là cỏ: cỏ rủ, dây leo (lấy từ tấm vách của tông môn); tuyết: lớp tuyết dày trùm mép; đất, cát,
    tro: mép đất lở nhô ra. Chân vách có vệt tối, giáp cỏ thì thêm bụi cỏ. loai: tên loại đất từng điểm."""
    a = D.vach                                             # tấm vách đủ 128 hàng: mép cỏ ở trên, chân vách ở dưới
    tren, duoi = chuoi_doc(bac)
    j0 = np.maximum(tren, 0)
    noi = lan(bac, 1, 0, False)
    dat_tren = la_dat & ~bac
    # đầu trên của đoạn dọc có giáp đất (không phải bị vật hay sườn khác che ngang) thì mới có mép cỏ
    dau = bac & ~noi & lan(dat_tren, 1, 0, False) & (np.abs(lan(sau, 1, 0) - sau) < .5)
    h, w = bac.shape
    la_co, la_da = np.isin(loai, CO_LOAI), np.isin(loai, DA_LOAI)
    tren_co, tren_da = lan(la_co, 1, 0, False), lan(la_da, 1, 0, False)

    def xuoi(d0):                                          # loang từ đầu vách xuống hết đoạn dọc
        ra_, dem = np.zeros((h, w), bool), np.zeros(w, bool)
        for j in range(h):
            dem = np.where(bac[j], np.where(dau[j], d0[j], dem & noi[j]), False)
            ra_[j] = dem
        return ra_

    co_mep, dat_mep = xuoi(dau & tren_co), xuoi(dau & ~tren_co & ~tren_da)
    if dat_mep.any():
        tuyet_mep = xuoi(dau & (lan(loai, 1, 0, "") == "tuyet"))
        dai_ = np.where(tuyet_mep, 4 + 7 * bam(gx // 4, gx * 0, 143) + 2 * bam(gx // 2, gx * 0, 144), 2 + 3 * bam(gx // 3, gx * 0, 145) + 1.5 * bam(gx, gx * 0, 146))
        j_, i_ = np.mgrid[:h, :w]
        soi_ = np.clip(j_ - 2 * j0 - 1, 0, h - 1)          # chất của mép: soi gương mặt đất ngay phía trên
        goc = ra.copy()
        c = np.where((dat_tren[soi_, i_] & ~la_da[soi_, i_])[..., None], goc[soi_, i_], goc[np.clip(j_ - j0 - 1, 0, h - 1), i_])
        k = dat_mep & (j0 < dai_)
        sang = np.where(j0 < 1, 1.10, np.where(j0 + 1.5 > dai_, .74, .94))
        ra[k] = np.clip(c * sang[..., None], 0, 1)[k]
        k = dat_mep & (j0 >= dai_) & (j0 < dai_ + 2)
        ra[k] *= np.array([.50, .52, .60])
    x = gx % a.shape[1]
    m = co_mep & (j0 < 46)
    c = a[np.minimum(j0, 45), x]
    k = m & ((j0 < 9) | (D.vach_xanh[np.minimum(j0, 45), x] & (j0 < 40)))
    ra[k] = (c * (.30 + .70 * np.clip(t, 0, 1))[..., None])[k]
    # chân vách: cụm cỏ của tấm vách, ngay dưới là vệt tối trên bãi cỏ
    can = bac & ~lan(bac, -1, 0, False) & lan(dat_tren, -1, 0, False)
    chan_co = lan(la_co, -1, 0, False)
    co_chan = np.zeros((h, w), bool)
    dem = np.zeros(w, bool)
    for j in range(h - 1, -1, -1):
        dem = np.where(bac[j], np.where(can[j], chan_co[j], dem), False)
        co_chan[j] = dem
    d = np.clip(duoi, 0, 13)
    k = co_chan & (duoi < 13) & D.vach_xanh[127 - d, x] & ~(co_mep & (j0 < 12))
    ra[k] = (a[127 - d, x] * (.30 + .70 * np.clip(t, 0, 1))[..., None])[k]
    bong_ = np.zeros((h, w))
    for n, s in ((1, .52), (2, .60), (3, .70), (4, .80), (5, .88), (6, .94)):
        q = dat_tren & (bong_ == 0) & lan(can, n, 0, False)
        bong_[q] = s
    q = bong_ > 0
    ra[q] *= bong_[q][:, None] * np.array([.94, .97, 1.06])
    # mép cỏ sáng ngay trên đầu vách, để bậc trên nổi lên
    for n, s in ((1, 1.26), (2, 1.13)):
        q = dat_tren & lan(dau, -n, 0, False)
        ra[q] = np.clip(ra[q] * np.array([s, s, s * .94]), 0, 1)


def ve_mep_khuat(ra, D, mep, la_dat, sau, loai, gx, t):
    """Mép bờ bậc mà sườn nằm khuất phía sau: viền cỏ rủ ở mép (đất, tuyết: một nét sáng), nét tối và bóng đổ xuống bậc
    dưới (phía trên màn hình)."""
    gom = lambda m, js, is_: np.any([lan(m, j, i, False) for j in js for i in is_], 0)
    xa = np.maximum(np.where(lan(sau, 1, 0) < 5e3, lan(sau, 1, 0), 0), np.where(lan(sau, 2, 0) < 5e3, lan(sau, 2, 0), 0))
    # điểm ngay trên đã là bậc dưới, xa hơn hẳn; bậc dưới khác loại đất (cát, đất đỏ vùng bên) thì nét viền sẵn có đủ rõ
    dau = la_dat & (xa - sau > .35) & gom(mep, (-3, 0, 3), (-3, 0, 3)) & (lan(loai, 3, 0) == loai)
    dau &= ~np.isin(loai, DA_LOAI)                         # sườn đá che sườn đá: hình phiến đá đã đủ rõ
    for _ in range(3):                                     # nối các cột bị hụt trên mép chéo
        dau |= la_dat & gom(dau, range(-3, 4), (1,)) & gom(dau, range(-3, 4), (-1,)) & ~gom(dau, range(-3, 4), (0,))
    dau &= sum(lan(dau, 0, i, False).astype(int) + lan(dau, 1, i, False) + lan(dau, -1, i, False) for i in range(-6, 7)) > 7
    if not dau.any():
        return
    x = gx % D.vach.shape[1]
    # bậc dưới: bóng tối dần về phía mép; mép gần như dựng đứng thì bóng đổ dọc nhìn thành sọc, bỏ
    ngang = dau & gom(dau, range(-2, 3), (1, 2)) & gom(dau, range(-2, 3), (-1, -2))
    nhe = np.isin(loai, ("tuyet", "cat"))                  # nền sáng: bóng nhẹ hơn
    xong = np.zeros(sau.shape, bool)
    for n in range(1, 13):
        q = lan(ngang, -n, 0, False) & la_dat & ~xong & (sau - lan(sau, -n, 0) > .3)
        xong |= q
        s = np.where(nhe, .58 if n < 3 else .70 + .024 * n, .34 if n < 3 else .50 + .04 * n)
        ra[q] *= (np.array([.94, .97, 1.05]) * s[..., None])[q]
    # viền cỏ của tấm vách, ngọn cỏ nhô qua mép hai điểm
    co_ = dau & np.isin(loai, CO_LOAI)
    dat_ = dau & ~np.isin(loai, CO_LOAI + DA_LOAI)
    for n, s in ((0, 1.24), (1, 1.12)):
        q = lan(dat_, n, 0, False) & la_dat & ~lan(dat_, n - 1, 0, False) if n else dat_
        ra[q] = np.clip(ra[q] * np.array([s, s, s * .96]), 0, 1)
    xong[:] = False
    dau = co_
    for n in range(12):
        q = lan(dau, n - 2, 0, False) & la_dat & ~xong & D.vach_xanh[n, x]
        xong |= lan(dau, n - 2, 0, False)
        ra[q] = (D.vach[n, x] * (.30 + .70 * t)[..., None])[q]


def tam_tien(rong, hat):
    """Mặt tiền nhà tranh rộng `rong` điểm, ghép từ các đoạn của ThanNhaPixel.png (cột treo bầu, cửa gỗ, vách, cửa sổ)."""
    a = MAT_TIEN["anh"][705 + 64 * (hat % 2):741 + 64 * (hat % 2), 112:272]
    vach, so_, cuoi = a[:, 78:88], a[:, 89:142] if hat % 2 else a[:, 95:136], a[:, 147:156]
    con = max(rong - 69 - 9, 0)
    giua = np.concatenate([vach] * (con // 10 + 1), 1)[:, :con].copy()
    n = min(2, con // (so_.shape[1] + 12)) if con > 130 else int(con >= so_.shape[1])
    for k in range(n):
        x = round(con * (k + .5) / n - so_.shape[1] / 2)
        giua[:, x:x + so_.shape[1]] = so_
    if n == 2:
        giua[:, con // 2 - 3:con // 2 + 2] = a[:, 72:77]
    return np.concatenate([a[:, 8:77], giua, cuoi], 1)[:, :max(rong, 1)]


MAT_TIEN = {}


def mat_tien(ra, phat, P, nha, ten_vat, u0, v0, le):
    """Dán mặt tiền lên vách trước của nhà tranh: điểm nào thấy vách, cột, cửa, cửa sổ thì lấy điểm tương ứng của tấm hình."""
    h, w = P["chat"].shape
    j, i = np.mgrid[:h, :w]
    u, v = u0 + (i - le + .5) / G, v0 + O - (j - le + .5) / G
    for k, (ten, x, y, z, rong, sau_, yaw) in enumerate(nha):
        if not (u0 - 9 < x < u0 + O + 9 and v0 - 9 < S30 * y + C30 * z < v0 + O + 9):
            continue
        so_ = [n + 1 for n, t in enumerate(ten_vat) if t.startswith((ten + " vách", ten + " cột", ten + " cửa", ten + " xà"))]
        c, s = np.cos(yaw), np.sin(yaw)
        m = np.isin(P["vat"], so_) & ((P["huong"][..., 0] * s - P["huong"][..., 1] * c) > .7)
        if not m.any():
            continue
        px = (u[m] - x - sau_ / 2 * s) / c
        len_ = np.floor((v[m] - S30 * (y + px * s - sau_ / 2 * c) - C30 * z) * G).astype(int)
        trong = (np.abs(px) < rong / 2 + .3) & (len_ > -4) & (len_ < 42)        # nhà khác cùng tên trong ô thì bỏ qua
        m[m] = trong
        px, len_ = px[trong], len_[trong]
        a = tam_tien(round(rong * G), zlib.crc32(f"{x:.1f} {y:.1f}".encode()))
        q = a[np.clip(29 - len_, 0, 35), np.clip(np.floor((px + rong / 2) * G).astype(int), 0, a.shape[1] - 1)]
        kinh = (q[:, 3] < .99)                                  # ô kính trong suốt trong tấm gốc: vàng ấm
        mau_ = np.where(kinh[:, None], np.array([.99, .85, .52]) * (.82 + .18 * (q[:, 1:2] > .6)), q[:, :3])
        t = P["nang"][m].mean(-1) / NANG
        ra[m] = bong(mau_, nac(np.clip(t * 1.6 + .45, 0, 1), (.7, .88, 1.0)))
        phat[m] = np.where(kinh[:, None], np.array([1.0, .62, .25]), 0)


# Lớp M, kênh R = mã x 28: shader TheGioiPixel vẽ lại nước, thác, bọt; làm nhịp dung nham, lửa, màn kết giới.
# Nước có ba mã liền nhau: lòng nước, dải sát bờ, mép bờ. Kênh G: độ sáng (bóng cầu, bóng cây trên mặt nước). Kênh B:
# trên nước là hướng chảy trên màn hình (0 là nước đứng, 1..255 là góc), trên cây là độ lay của tán lá.
MA = dict(nuoc=1, thac=4, bot=5, lua=6, dom=7, man=8)


def huong_chay(u, v, sau):
    """Hướng nước chảy trên màn hình theo các sông trong quy_hoach.py, đổi dần ở khúc quanh; hồ và chỗ xa sông thì đứng."""
    import quy_hoach as Q
    x, y = u, S30 * v + C30 * np.where(sau > 5e3, 0, sau)
    gan, ra = np.full(x.shape, 1e9), np.zeros(x.shape)
    for s in Q.RIVERS:
        p = np.array(s["pts"], float)
        d = np.diff(p, axis=0)
        dai_ = np.hypot(*d.T)
        t_ = d / dai_[:, None]
        nut = np.vstack([t_[:1], t_[:-1] + t_[1:], t_[-1:]])          # hướng ở mỗi nút: trung bình hai đoạn
        nut /= np.hypot(*nut.T)[:, None]
        for k in range(len(d)):
            q = np.clip(((x - p[k, 0]) * t_[k, 0] + (y - p[k, 1]) * t_[k, 1]) / dai_[k], 0, 1)
            c = np.hypot(x - p[k, 0] - q * d[k, 0], y - p[k, 1] - q * d[k, 1])
            m = (c < gan) & (c < s["half"] + 5)
            hx, hy = nut[k, 0] * (1 - q) + nut[k + 1, 0] * q, nut[k, 1] * (1 - q) + nut[k + 1, 1] * q
            g = np.arctan2(.5 * hy, hx) / (2 * np.pi) % 1
            ra, gan = np.where(m, 1 + g * 253, ra), np.where(m, c, gan)
    for h in Q.LAKES:
        ra = np.where(np.hypot(x - h["x"], y - h["y"]) < h["r"] + 1, 0, ra)
    return ra / 255


def ve_nuoc(gx, gy, nuoc, kieu, t):
    x, y = gx.astype(float), gy.astype(float)
    may = nhieu(x * .021 * 16, y * .058 * 16, 16, 81)
    gon = nhieu(x * .089 * 16 + may * 10, y * .32 * 16, 16, 82)
    dinh = nhieu(x * .17 * 16, y * .44 * 16, 16, 83)
    v = .60 * may + .27 * gon + .13 * dinh
    bac = np.array([[.011, .144, .208], [.017, .206, .254], [.024, .257, .296], [.037, .30, .331], [.064, .358, .374]])
    c = bac[np.digitize(v, (.32, .45, .56, .67))]
    # bờ: chỉ chỗ giáp đất
    dat = kieu == "dat"
    r1, r2 = dat.copy(), dat.copy()
    for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        r1 |= lan(dat, a, b)
        r2 |= lan(dat, 3 * a, 3 * b) | lan(dat, 2 * a, 2 * b)
    c[r2] = c[r2] * .38 + np.array([.087, .452, .39]) * .62
    c[r1] = np.where(gon[r1][..., None] > .37, np.array([.34, .78, .62]), np.array([.023, .135, .147]))
    o = (np.floor(x / 25), np.floor(y / 11))
    s = bam(*o, 84)
    qx, qy = np.abs(x % 25 - np.floor(7 + 11 * s)), np.abs(y % 11 - np.floor(2 + 7 * (s * 37 % 1)))
    dai_ = np.floor(5.5 * np.sin(s * 39) + 1)
    c[(qy == 0) & (qx <= dai_)] += .29 * np.array([.73, .98, .84])
    k = .55 + .45 * nac(np.clip(t, 0, 1), (0, .5, 1))
    return np.clip(srgb(c * k[..., None]), 0, 1), k, np.where(r1, 2, np.where(r2, 1, 0))


def ve_thac(gx, gy):
    """Thác đứng yên (shader làm chảy): các sợi nước dọc sáng tối."""
    x, y = gx.astype(float), gy.astype(float)
    v = .4 * nhieu(x * .22 * 16, y * 0, 16, 85) + .6 * nhieu(x * .18 * 16, y * .05 * 16, 16, 86)
    b = srgb(np.array([[.016, .212, .312], [.048, .373, .492], [.146, .568, .69], [.351, .793, .818], [.651, .921, .907], [.925, 1, .977]]))
    return np.clip(b[np.digitize(v, (.27, .39, .52, .64, .745))], 0, 1)


def ve_lua(gx, gy):
    x, y = gx.astype(float), gy.astype(float)
    b = mau("3a1420 7a1f1c c23a1a ee6a1c ffa42c ffd756 fff3a6")
    X, Y = x + 9 * nhieu(x, y, 12, 91), y + 7 * nhieu(x, y, 12, 92)
    d = np.full((2, *x.shape), 1e9)
    for a in (-1, 0, 1):
        for c in (-1, 0, 1):
            i, j = np.floor(X / 17) + a, np.floor(Y / 10) + c
            px, py = (i + .2 + .6 * bam(i, j, 93)) * 17, (j + .2 + .6 * bam(i, j, 94)) * 10
            q = (X - px) ** 2 + (1.7 * (Y - py)) ** 2
            d[1] = np.where(q < d[0], d[0], np.minimum(d[1], q))
            d[0] = np.minimum(d[0], q)
    e = np.sqrt(d[1]) - np.sqrt(d[0])
    k = np.digitize(e, (1.2, 2.6, 4.2, 6.5))
    vo = nhieu(x, y, 28, 95) > .47
    return np.where(vo[..., None], b[np.array([5, 4, 2, 1, 0])[k]], b[np.array([6, 5, 4, 4, 3])[k]])


def ve_troi(gx, gy):
    x, y = gx.astype(float), gy.astype(float)
    f = .6 * nhieu(x * .4, y, 40, 97) + .3 * nhieu(x * .5, y, 14, 98) + .1 * nhieu(x, y, 4, 99)
    b = mau("a9cfd6 bcdce0 cfe8e8 e2f2ef f3faf6")
    return b[np.digitize(f, (.32, .45, .57, .7))]


# ------------------------------------------------------------------ cây đá vẽ sẵn

def bo_nuoc(kieu, sau, le, u0, v0):
    """Đá cuội, cỏ nước rải dọc mép nước: mỗi ô lưới 26 x 16 điểm một món, chọn theo toạ độ thế giới nên hai ô nền cạnh nhau
    rải giống nhau. Trả về danh sách như canh.json (vật thấp, không che)."""
    h, w = kieu.shape
    dat, nuoc = kieu == "dat", (kieu == "nuoc")
    mep = np.zeros((h, w), bool)
    for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        mep |= dat & lan(nuoc, a, b, False)
    ys, xs = np.nonzero(mep)
    if not len(ys):
        return []
    gx, gy = xs - le + round(u0 * G) + 24 * 4096, ys - le - round((v0 + O) * G) + 24 * 4096
    ra, da_co = [], {}
    o = (gx // 26).astype(np.int64) * 1000003 + gy // 16
    diem = bam(gx, gy, 111)
    thu = np.lexsort((diem, o))
    dau = np.r_[True, o[thu][1:] != o[thu][:-1]]
    for t in thu[dau]:
        q = float(bam(np.array([gx[t] // 26]), np.array([gy[t] // 16]), 112)[0])
        if q > .74:
            continue
        x, v = u0 + (xs[t] - le + .5) / G, v0 + O - (ys[t] - le + .5) / G
        d = sau[ys[t], xs[t]]
        k = "Cuội" if q < .5 else "Lau"
        ra.append([k, float(x), float(S30 * v + C30 * d), float(C30 * v - S30 * d), 0, .55 + .9 * float(diem[t] * 50 % 1), 0, 0, 1, 0])
    return ra


def tim_hinh(k, s, dat=0):
    """(dải hình, cỡ khung mong muốn) của một mẫu cây đá. dat: 1 trên tuyết, 2 đất đỏ, cát, 3 tro."""
    d = k.split()
    if k == "Cổ thụ vạn niên":                                              # hai cây khổng lồ của canh_dinh.py: một dáng, một cỡ
        return "dai_co_thu", 602
    if k == "Vạn hoa thụ":
        return "dai_hoa", 461
    if k.startswith("Cổ thụ"):
        return {"0": "forest", "1": "forest_b", "2": "forest_c"}.get(d[-1], "forest_c"), 62 * s
    if k.startswith("Thụ Yêu"):
        return "yeu", 62 * s
    if k.startswith("Cây green"):
        return "green", 62 * s
    if k.startswith("Cây maple"):
        return "maple", 62 * s
    if k.startswith("Anh đào"):
        return "cherry", 62 * s
    if k.startswith("Thông"):
        return "pine", 59 * s
    if k == "Cuội":
        return "cuoi", 7 * s * 4 + 12
    if k == "Lau":
        return "lau", 52
    if k.startswith(("Bụi khô", "Nấm khổng", "Đá đỏ", "Đá bazan")):
        return None
    if k.startswith("Bụi "):
        return "bui_" + d[1], 11.5 * s * 4 + 12
    if k.startswith("Đá rêu"):
        return ("da_reu", "da_tuyet", "da_red", "da_basalt")[dat], 14 * s * 4 + 12
    if k.startswith("Đá "):
        return ("da", "da_tuyet", "da_red", "da_basalt")[dat], 13 * s * 4 + 12
    if k.startswith("Dương xỉ"):
        return "duong_xi", 10 * s * 4 + 10
    if k.startswith("Khóm hoa"):
        return "hoa", 56
    if k.startswith("Nấm"):
        return ("nam_sang" if "sáng" in k else ("nam_do", "nam_nau")[int(d[1]) % 2]), 40
    if k.startswith("Rêu lát"):
        return "reu", 40
    if k.startswith(("Cỏ", "Búi cỏ")):
        return "co", 30
    return None


class Cay:
    def __init__(self, thu_muc):
        self.d = thu_muc
        with open(os.path.join(thu_muc, "cay.json"), encoding="utf-8") as fh:
            self.so = json.load(fh)
        self.nho = {}

    def hinh(self, ten, co, hat):
        ung = [k for k in self.so if k == ten or (k.rsplit("_", 1)[0] == ten and k.rsplit("_", 1)[1].isdigit())]
        k = min(ung, key=lambda n: abs(self.so[n]["cell"] - co))
        if k not in self.nho:
            self.nho[k] = anh(os.path.join(self.d, k + ".png"))
        s = self.so[k]
        v = hat % s["dang"]
        a = self.nho[k][:, v * s["cell"]:(v + 1) * s["cell"]]
        gx, gy = s["goc"]
        if (hat // 7) % 2 and not k.startswith("dai_"):                       # cây khổng lồ có đèn ở chỗ cố định: không lật
            a, gx = a[:, ::-1], s["cell"] - gx
        return a, round(gx), round(gy)


def gan_o(q, u0, v0):
    """Hình của vật q (canh.json, mục vat) có thể thò vào ô góc (u0, v0) không."""
    ngang, cao = (14, 21) if q[0] in ("Cổ thụ vạn niên", "Vạn hoa thụ") else (9, 14)
    return u0 - ngang < q[1] < u0 + O + ngang and v0 - cao < S30 * q[2] + C30 * q[3] < v0 + O + 3


def cho_giu(the_gioi):
    """Chỗ người chơi cần thấy: điểm hái, ổ quái, truyền tống trận, chỗ tới của trận môn. Trả về [[x, y, z]]."""
    with open(os.path.join(the_gioi, "TheGioi.json"), encoding="utf-8") as fh:
        t = json.load(fh)
    vung = {}
    for r in t["regions"]:
        p = os.path.join(the_gioi, r["id"], r["id"])
        with open(p + ".json", encoding="utf-8") as fh:
            m = json.load(fh)
        g = m["grid"]
        vung[r["id"]] = np.array(m["core"]).reshape(-1, 2), g, np.fromfile(p + "_Height.bytes", "<i2").reshape(g["ny"], g["nx"]) * .01
    diem = [(q["x"], q["y"]) for q in t["teleports"]] + [tuple(q["arrive"]) for q in t["portals"]]
    for loai in ("DiemHai", "Quai"):
        for f in sorted(glob.glob(os.path.join(GOC, "Assets/Data/Resources", loai, "*.asset"))):
            with open(f, encoding="utf-8") as fh:
                s = fh.read()
            if loai == "Quai" or "scene: Vung_" in s:
                diem += [(float(a), float(b)) for a, b in re.findall(r"(?:point:|-) \{x: ([-\d.]+), y: ([-\d.]+)\}", s[s.index("spots:"):])]
    ra = []
    for x, y in diem:
        for p, g, h in vung.values():
            q = np.roll(p, -1, 0)
            m = (p[:, 1] > y) != (q[:, 1] > y)
            if (x < (q[m, 0] - p[m, 0]) * (y - p[m, 1]) / (q[m, 1] - p[m, 1]) + p[m, 0]).sum() % 2:
                ra.append([x, y, float(h[int((y - g["y0"]) / g["cell"]), int((x - g["x0"]) / g["cell"])])])
                break
    return ra


def do_sau_hinh(dv, y, z, to=False):
    """Độ sâu của điểm cách gốc dv mét màn hình: phần trên gốc đứng thẳng, phần dưới nằm trên mặt đất. to: cây khổng lồ,
    gốc rộng cả chục mét nên hai phần nối nhau dần trong 0,35 m, không thì thành một vạch sáng ngang gốc."""
    truoc = -.12 - .38 * np.clip(-dv / .35, 0, 1) if to else -.5
    return np.where(dv >= 0, C30 * y - S30 * (z + dv / C30) - .12, C30 * (y + 2 * dv) - S30 * z + truoc)


# tán của hai cây khổng lồ, mét trên màn hình: chỗ phình nhất cao hơn gốc, nửa bề ngang, từ đó lên ngọn, xuống mép dưới;
# số cuối là nửa bề dày theo tia nhìn
TAN_TO = dict(dai_co_thu=(8.8, 12.2, 8.2, 2.4, 6.5), dai_hoa=(7.1, 9.2, 6.4, 2.2, 5.2))
# màu vỏ cây trong Tools/WorldNature.mjs (bark, darkbark)
VO_CAY = "171922 30202a 472d30 684136 895637 b77d4a dbab64 14151f 231d2b 35292f 4d3a37 6a4f43 8d6c55 b39272".split()


def tan_tron(ten, a, ax, ay):
    """Tán cây khổng lồ là một khối vòm, không phải tấm phẳng dựng ở gốc: coi là tấm phẳng thì bóng nắng của nó thành hình
    bình hành. Trả về (độ sâu cộng thêm vào mặt phẳng của do_sau_hinh, dày bao nhiêu mét về phía sau, điểm nào là vỏ cây)."""
    if ten not in TAN_TO:
        return None
    giua, rx, len_, xuong, sau_ = TAN_TO[ten]
    j, i = np.mgrid[:a.shape[0], :a.shape[1]]
    x, b = (i + .5 - ax) / G, (ay - j - .5) / G - giua
    c = np.round(a[..., :3] * 255).astype(int)
    vo = np.isin(c[..., 0] << 16 | c[..., 1] << 8 | c[..., 2], [int(q, 16) for q in VO_CAY])
    tan = (b > -1.05 * xuong) & ~vo

    def lan(p, n, dau):
        for _ in range(n):
            p = p | np.roll(p, dau, 1)
        return p
    # thân, chạc: mảng vỏ rộng từ 6 điểm, đặc cả chỗ có rêu và hốc cây. Còn lại là dây leo, dây treo đèn, nấm: mỏng
    than = lan(lan(~lan(lan(~vo, 3, 1), 3, -1), 3, 1), 3, -1)
    than = (than | lan(than & (np.abs(x) < 4), 26, 1) & lan(than & (np.abs(x) < 4), 26, -1)) & ~tan
    # nửa dây cung của tia nhìn trong khối vòm; mép tán xù ra ngoài khối thì mỏng dần
    can = np.maximum(sau_ * np.sqrt(np.maximum(1 - (x / rx) ** 2 - (b / np.where(b > 0, len_, xuong)) ** 2, 0)), .6)
    rong = than.sum(1, keepdims=True) / G
    return np.where(tan, S30 / C30 * b - can + .12, 0), np.where(tan, 2 * can, np.where(than, np.minimum(rong, 4), .35)), vo


def hinh_vua(cay, r, hat, x, y, z):
    """Hình của một cây đá; nếu nó che chỗ người chơi cần thấy (cho_giu) thì thử dáng khác, cỡ nhỏ dần tới khi hết che;
    cây ngay trước mặt chỗ đó thì đành thay bằng cây non, bụi cùng loại."""
    gan = [p for p in KHO.get("giu", ()) if abs(p[0] - x) < 5 and 0 < p[1] - y + .3 < 12]
    if not gan:
        return cay.hinh(*r, hat)
    dv, du = np.meshgrid(np.arange(.06, 1.7 * C30, .05), np.arange(-.35, .36, .07), indexing="ij")
    tot = None
    thu = [(r[0], r[1] * co) for co in (1, .85, .7, .55, .42)]
    if r[0].startswith("forest"):
        thu += [("green", 134), ("green", 115), ("bui_forest", 92), ("bui_forest", 60)]
    elif r[0] in ("green", "maple"):
        thu += [("bui_" + r[0], 92), ("bui_" + r[0], 60)]
    for k, co in thu:
        if k != r[0] and tot[0] < .2:
            break
        for them in range(9):
            a, ax, ay = cay.hinh(k, co, hat + them)
            che_ = 0
            for px, py, pz in gan:
                i = np.floor((px + du - x) * G).astype(int) + ax
                j = np.floor((S30 * (y - py) + C30 * (z - pz) - dv) * G).astype(int) + ay
                m = (i >= 0) & (j >= 0) & (i < a.shape[1]) & (j < a.shape[0])
                m[m] = a[j[m], i[m], 3] > .5
                truoc = do_sau_hinh((ay - j - .5) / G, y, z) < C30 * py - S30 * pz - .18 - dv * .57735 - .05
                che_ = max(che_, (m & truoc).mean())
            if tot is None or che_ < tot[0] - .02:
                tot = che_, (a, ax, ay)
            if che_ < .06:
                return a, ax, ay
    return tot[1]


def dan(ra, sau, so, ds, cay, u0, v0, mem, la):
    """Dán cây đá từ xa tới gần. Trả về độ sâu, số hiệu để ghi vào D_, O_ (cây cỏ thấp không ghi)."""
    D_, O_ = sau.copy(), so.copy()
    for k, x, y, z, _, s, oid, ghost, soft, *dat in sorted(ds, key=lambda q: -(C30 * q[2] - S30 * q[3])):
        r = tim_hinh(k, s, dat[0] if dat else 0)
        if r is None:
            continue
        hat = zlib.crc32(f"{x:.2f} {y:.2f}".encode())
        a, ax, ay = cay.hinh(*r, hat) if soft else hinh_vua(cay, r, hat, x, y, z)
        px = int(np.floor((x - u0) * G)) - ax
        py = int(np.floor((v0 + O - (S30 * y + C30 * z)) * G)) - ay
        h, w = a.shape[:2]
        x0, y0, x1, y1 = max(px, 0), max(py, 0), min(px + w, N), min(py + h, N)
        if x0 >= x1 or y0 >= y1:
            continue
        tron = tan_tron(r[0], a, ax, ay)
        a = a[y0 - py:y1 - py, x0 - px:x1 - px]
        dv = (ay - np.arange(y0 - py, y1 - py) - .5) / G                       # trên gốc bao nhiêu mét màn hình
        d = do_sau_hinh(dv, y, z, r[0].startswith("dai_"))
        if r[0] in ("reu", "co", "hoa", "duong_xi", "cuoi", "lau") or soft:
            d = d - .25
        d = np.broadcast_to(d[:, None], a.shape[:2])
        q = (slice(y0, y1), slice(x0, x1))
        m = (a[..., 3] > .5) & (d < mem[q])
        ra[q][m] = a[..., :3][m]
        mem[q][m] = d[m]
        dong = r[0] in ("green", "maple", "cherry", "pine", "yeu", "forest", "forest_b", "forest_c", "dai_co_thu", "dai_hoa")
        c = a[..., :3]                                                          # tán lá đung đưa, thân gỗ thì không
        go = (c[..., 0] > c[..., 1]) & (c[..., 1] > c[..., 2]) & (r[0] not in ("maple",))
        if tron is not None:
            go = tron[2][y0 - py:y1 - py, x0 - px:x1 - px]
        la[q][m] = np.where(go[m], 0, np.clip(dv / 3, 0, 1)[:, None].repeat(a.shape[1], 1)[m]) if dong else 0
        if not soft:
            D_[q][m] = d[m] if tron is None else (d + tron[0][y0 - py:y1 - py, x0 - px:x1 - px])[m]
            O_[q][m] = oid
    return D_, O_


DO_SAU = 256         # nửa dải độ sâu của ảnh D_ (the_gioi_dat.DEPTH_HALF)


def ghi16(a, path):
    b = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], 1, oiio.UINT16))
    b.set_pixels(oiio.ROI(), np.ascontiguousarray((a / 65535.0).astype(np.float32))[..., None])
    b.write(path)


def den_dem(hinh, sau, phat, den, u0, v0, huong):
    """Lớp đèn đêm: màu cảnh nhân với ánh đèn (tắt dần theo khoảng cách, chia nấc như tranh), cộng vật tự sáng."""
    j, i = np.mgrid[:N, :N]
    u, v = u0 + (i + .5) / G, v0 + O - (j + .5) / G
    y, z = S30 * v + C30 * sau, C30 * v - S30 * sau
    E = np.zeros((N, N, 3))
    for x, yy, zz, cr, cg, cb, manh, tam in den:
        s = S30 * yy + C30 * zz
        if not (u0 - 3 * tam < x < u0 + O + 3 * tam and v0 - 3 * tam < s < v0 + O + 3 * tam):
            continue
        dx, dy, dz = x - u, yy - y, zz - z
        d2 = dx * dx + dy * dy + dz * dz
        cos = np.clip((dx * huong[..., 0] + dy * huong[..., 1] + dz * huong[..., 2]) / np.sqrt(np.maximum(d2, 1e-3)) + .08, 0, 1)
        E += (.152 * manh * tam ** 2 * cos / np.maximum(d2, .15) * (d2 < (4 * tam) ** 2))[..., None] * np.array([cr, cg, cb])
    m = E.max(-1)
    b_ = np.log(np.maximum(m, 1e-4) / .006) / np.log(1.42) + (bam(i // 2, j // 2, 101) - .5) * .5      # nấc sát nhau, mép lấm tấm
    q = np.where(m < .006, 0, np.minimum(.006 * 1.42 ** np.floor(b_), 1.1))
    E = E / np.maximum(m, 1e-6)[..., None] * q[..., None]
    tuyen = np.where(hinh <= .04045, hinh / 12.92, ((hinh + .055) / 1.055) ** 2.4)
    return np.clip(srgb(tuyen * E + np.clip(phat, 0, 1) * (.25 + .75 * tuyen)), 0, 1)


# ------------------------------------------------------------------ chạy

DUONG = dict(nen=os.path.join(GOC, "Assets/SkillTrial/Resources/SkillTrial/PixelFX"), thht=os.path.join(GOC, "Assets/Art/ThanhHuyenTong"))


def _so_chat(p):
    return set(np.unique(np.load(p)["chat"]).tolist())


def _do_mau(p):
    z = np.load(p)
    c, m = z["chat"].ravel(), z["mau"].reshape(-1, 3)
    r = {}
    for k in np.flatnonzero(np.bincount(c)):
        q = m[c == k]
        r[int(k)] = q[::max(1, len(q) // 1500)][:1500].astype(np.float32)
    return r


def trung_binh(lop, ds, song):
    """Màu trung bình (OKLab), độ lệch sáng và độ lệch sắc của từng chất liệu, đo chung mọi ô rồi cất vào chat.json: đổi
    số này là đổi màu của cả thế giới, nên chỉ đo lại khi xoá tệp. Đo ở lớp A; chất chỉ thấy khi vật che ẩn đi thì đo ở lớp
    B, chất mới thêm vào cảnh thì đo ở những ô đang có: đều thêm vào sau mà không đổi số của các chất đã đo."""
    p = os.path.join(lop, "chat.json")
    r = {"da_do": ""}
    if os.path.exists(p):
        with open(p, encoding="utf-8") as fh:
            r = json.load(fh)
        r.setdefault("da_do", "A")
    for b in "AB":
        tep = [q for q in (os.path.join(lop, f"{n}_{b}.npz") for n in ds) if os.path.exists(q)]
        if len(tep) < len(ds) or b in r["da_do"] and not {str(k) for q in song(_so_chat, tep) for k in q} - set(r):
            continue
        t = {}
        for q in song(_do_mau, tep):
            for k, v in q.items():
                if str(k) not in r:
                    t.setdefault(str(k), []).append(v)
        for k, v in t.items():
            q = lab(np.clip(srgb(np.concatenate(v).astype(float)), 0, 1))
            r[k] = (q.mean(0).tolist(), float(q[:, 0].std()), float(q[:, 1:].std(0).max()))
        r["da_do"] += b if b not in r["da_do"] else ""
        with open(p, "w", encoding="utf-8") as fh:
            json.dump(r, fh)
    r.pop("da_do")
    r = {int(k): v for k, v in r.items()}
    return {k: (np.array(v[0]), v[1], v[2]) for k, v in r.items()}


# phần chân đứng lên được của các vật thấp: mặt bậc trên đường, mặt đài truyền tống trận
MAT_DUNG = re.compile(r"bậc đường .* bậc \d|array (top|ring|rune|heart)")
KE_CHAN = .08        # mặt đứng ghi lùi ra sau mặt đi lại chừng này (m) để bàn chân không bị cắt


def nap_mat_di(the_gioi):
    """Độ cao mặt đi lại của mọi vùng (<vùng>_Height.bytes), kể cả mặt bậc, mặt đài: [(gốc x, gốc y, cỡ ô, lưới)]."""
    ra = []
    for f in sorted(glob.glob(os.path.join(the_gioi, "*", "*_Height.bytes"))):
        with open(f[:-len("_Height.bytes")] + ".json", encoding="utf-8") as fh:
            g = json.load(fh)["grid"]
        ra.append((g["x0"], g["y0"], g["cell"], np.fromfile(f, "<i2").reshape(g["ny"], g["nx"]) * .01))
    return ra


def cao_mat_di(x, y):
    h = np.full(x.shape, np.nan)
    for x0, y0, c, luoi in KHO["mat_di"]:
        fx, fy = (x - x0) / c - .5, (y - y0) / c - .5
        m = np.isnan(h) & (fx >= 0) & (fy >= 0) & (fx < luoi.shape[1] - 1) & (fy < luoi.shape[0] - 1)
        i, j = np.floor(fx[m]).astype(int), np.floor(fy[m]).astype(int)
        tx, ty = fx[m] - i, fy[m] - j
        h[m] = (luoi[j, i] * (1 - tx) + luoi[j, i + 1] * tx) * (1 - ty) + (luoi[j + 1, i] * (1 - tx) + luoi[j + 1, i + 1] * tx) * ty
    return h


def vat_thap(D_, O_, vat, u0, v0):
    """Vật thấp (bậc đá trên đường, đài trận, luống thuốc, rào: canh.json, mục thap) không ghi số hiệu, nên lúc nào cũng
    ghi độ sâu thật và che phần thân đứng sau nó; trước kia chúng mang số hiệu để nhân vật luôn vẽ đè lên, thành ra đứng
    ngoài bậc đá mà như đi xuyên vào trong. Mặt bậc, mặt đài thì độ sâu lùi về mặt đi lại (chân đi theo dốc thẳng, còn mặt
    bậc nhấp nhô cao hơn tới một bậc), không thì bàn chân người đứng trên đó bị cắt."""
    thap = np.isin(O_, KHO["canh"].get("thap", ()))
    ten = np.array([False] + [bool(MAT_DUNG.match(t)) for t in KHO["canh"]["mau"]])
    di = ten[vat]
    di |= (lan(di, 1, 0) | lan(di, -1, 0) | lan(di, 0, 1) | lan(di, 0, -1)) & thap          # nét viền sát mặt đứng
    di &= thap | (O_ == 0)
    D_, O_ = D_.copy(), np.where(thap, 0, O_)
    j, i = np.nonzero(di)
    if not len(j):
        return D_, O_
    x, v, d = u0 + (i + .5) / G, v0 + O - (j + .5) / G, D_[j, i]
    y0 = S30 * v + C30 * d
    dy = np.arange(-.6, .601, .05)
    y = y0[:, None] + dy
    f = S30 * y + C30 * cao_mat_di(np.broadcast_to(x[:, None], y.shape), y) - v[:, None]    # > 0: tia nhìn đã xuống dưới mặt
    cat = (f[:, :-1] <= 0) & (f[:, 1:] > 0)
    k = np.where(cat, np.abs(dy[:-1] + .025), 9).argmin(1)
    n = np.arange(len(j))
    a, b = f[n, k], f[n, k + 1]
    y = y0 + dy[k] + .05 * np.where(cat[n, k], -a / np.where(cat[n, k], b - a, 1), 0)
    D_[j, i] = np.where(cat[n, k], np.maximum(d, (y - S30 * v) / C30 + KE_CHAN), d + KE_CHAN)
    return D_, O_


KHO = {}


def mo_kho(lop, cay, duong, tb, giu=(), bac=(), mat_di=()):
    DUONG.update(duong)
    with open(os.path.join(lop, "canh.json"), encoding="utf-8") as fh:
        MAT_TIEN["anh"] = anh(os.path.join(DUONG["thht"], "ThanNhaPixel.png"))
        KHO.update(lop=lop, canh=json.load(fh), D=Dat(), C=Cay(cay), tb=tb, giu=giu, bac=bac, mat_di=mat_di)


def ve_o(viec):
    """Vẽ một ô: A_, D_, O_, L_, M_ từ lớp thô A, B_, E_ từ lớp thô B."""
    n, b, ra = viec
    lop, canh = KHO["lop"], KHO["canh"]
    r, c = map(int, n.split("_"))
    u0, v0, le = c * O - 80, r * O - 40, canh.get("le", 0)
    p = os.path.join(lop, f"{n}_{b}")
    L, so = dict(np.load(p + ".npz")), np.load(p + "_so.npy") if os.path.exists(p + "_so.npy") else None
    if so is None:
        so = np.zeros(L["chat"].shape, int)
    hinh, sau, sh, them = ve(L, so, u0, v0, KHO["D"], canh["chat"], KHO["tb"], le, canh.get("nha", ()), canh["mau"])
    bo = bo_nuoc(them["kieu"], sau, le, u0, v0)
    q = slice(le, le + N)
    hinh, sau, sh = hinh[q, q].copy(), sau[q, q].copy(), sh[q, q].copy()
    them = {k: a[q, q].copy() for k, a in them.items()}
    ds = [q for q in canh["vat"] if (b == "A" or not q[6] or q[7]) and gan_o(q, u0, v0)] + bo
    la = np.zeros((N, N))
    mem = sau.copy()
    D_, O_ = dan(hinh, sau, sh, ds, KHO["C"], u0, v0, mem, la)
    co_hinh = mem != sau                                   # chỗ có cây đá dán lên: không phát sáng, không gợn nước
    mo = np.ones((N, N))
    ghi(np.dstack([hinh, mo]), os.path.join(ra, f"{b}_{n}.png"))
    d_ghi, o_ghi = vat_thap(D_, O_, them["vat"], u0, v0)
    e = np.where(d_ghi > 5e3, 65535, np.round(np.clip((d_ghi + DO_SAU) / (2 * DO_SAU), 0, 1) * 65535))
    if b == "B":                                           # vật thấp và đá, thấy được cả khi vật che phía trước mờ đi
        ghi16(np.where(np.isin(O_, canh.get("thap", ())) | (D_ != sau), e, 65535), os.path.join(ra, f"E_{n}.png"))
    else:
        ghi16(e, os.path.join(ra, f"D_{n}.png"))
        ghi16(o_ghi, os.path.join(ra, f"O_{n}.png"))
        them["dong"][co_hinh] = [0, 1, 0]
        them["dong"][..., 2] = np.where(co_hinh, la, them["dong"][..., 2])
        them["phat"][co_hinh] = 0
        ghi(np.dstack([them["dong"], mo]), os.path.join(ra, f"M_{n}.png"))
        them["huong"][co_hinh] = [0, -.6, .8]
        ghi(np.dstack([den_dem(hinh, D_, them["phat"], canh.get("den", []), u0, v0, them["huong"]), mo]),
            os.path.join(ra, f"L_{n}.png"))
    return n, b


def loc_sau(thu, thu_goc):
    """Lớp E_ (độ sâu của vật thấp, đá nằm sau vật che) chỉ giữ điểm nào có vật che ở lớp O_ phủ lên; ô không có điểm nào
    thì bỏ tệp. Thiếu lớp này thì vật che vừa mờ đi là nhân vật vẽ đè lên mọi thứ sau nó: đứng ngoài lan can bậc đá mà như đi
    xuyên vào trong. Trả về số điểm giữ lại."""
    def o_cua(n):
        return next(p for p in (os.path.join(t, f"O_{n}.png") for t in (thu, thu_goc)) if os.path.exists(p))
    giu = 0
    for p in sorted(glob.glob(os.path.join(thu, "E_*.png"))):
        doc = lambda q: oiio.ImageBuf(q).get_pixels(oiio.UINT16)[..., 0].astype(int)
        e = np.where(doc(o_cua(os.path.basename(p)[2:-4])) > 0, doc(p), 65535)
        os.remove(p)
        if (e < 65535).any():
            ghi16(e, p)
            giu += int((e < 65535).sum())
    return giu


def che(ra, goc, vung):
    """<vùng>_Cover.bytes từ O_, D_ vừa vẽ (như the_gioi.export_cover) và <vùng>.json với số điểm mỗi mét mới."""
    with open(os.path.join(goc, vung, vung + ".json"), encoding="utf-8") as fh:
        meta = json.load(fh)
    c = meta["cover"]
    buoc = G // c["ppu"]
    so, sau = np.zeros((c["ny"], c["nx"]), np.uint16), np.full((c["ny"], c["nx"]), 65535, np.uint16)
    for t in meta["tiles"]:
        doc = lambda lop: oiio.ImageBuf(os.path.join(ra, vung, "Tiles", f"{lop}_{t['name']}.png")).get_pixels(oiio.UINT16)[::-1, :, 0]
        o, d = doc("O")[buoc // 2::buoc, buoc // 2::buoc], doc("D")[buoc // 2::buoc, buoc // 2::buoc]
        x, y = round((t["u"] - c["u0"]) * c["ppu"]), round((t["v"] - c["v0"]) * c["ppu"])
        so[y:y + o.shape[0], x:x + o.shape[1]], sau[y:y + o.shape[0], x:x + o.shape[1]] = o, d
    sau[so == 0] = 65535
    with open(os.path.join(ra, vung, vung + "_Cover.bytes"), "wb") as fh:
        fh.write(gzip.compress(so.astype("<u2").tobytes() + sau.astype("<u2").tobytes(), 9))
    meta["ppu"] = G
    with open(os.path.join(ra, vung, vung + ".json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, ensure_ascii=False)
    print(f"[pixel_canh] {vung}: bản đồ che {c['nx']}x{c['ny']}, {len(np.unique(so)) - 1} số hiệu", flush=True)


def main():
    args = sys.argv[1:]
    if args[0] == "che":                                   # che <thư mục ra> <thư mục TheGioi đang có json>
        for v in sorted(os.listdir(args[1])):
            if os.path.isdir(os.path.join(args[1], v, "Tiles")):
                che(args[1], args[2], v)
        return
    lop, cay, ra = args[:3]
    lay = lambda ten, md: next((a[len(ten) + 3:] for a in args if a.startswith(f"--{ten}=")), md)
    duong = dict(nen=lay("nen", DUONG["nen"]), thht=lay("thht", DUONG["thht"]))
    with open(os.path.join(lop, "canh.json"), encoding="utf-8") as fh:
        vung = json.load(fh)["o"]
    co = lambda n, b: os.path.exists(os.path.join(lop, f"{n}_{b}.npz"))
    chon_o = lay("only", "").split(",") if lay("only", "") else None
    luong = int(lay("luong", "6"))
    with ProcessPoolExecutor(luong) as ex:
        tb = trung_binh(lop, [n for ns in vung.values() for n in ns if co(n, "A")], ex.map)
    giu = cho_giu(lay("thegioi", os.path.join(GOC, "Assets/Art/TheGioi")))
    print(f"[pixel_canh] {len(giu)} chỗ không được để cây che", flush=True)
    bac = nap_bac(lay("thegioi", os.path.join(GOC, "Assets/Art/TheGioi")))
    mat_di = nap_mat_di(lay("thegioi", os.path.join(GOC, "Assets/Art/TheGioi")))
    viec = []
    for v, ns in vung.items():
        for n in ns:
            if chon_o and n not in chon_o:
                continue
            thu = os.path.join(ra, v, "Tiles")
            os.makedirs(thu, exist_ok=True)
            viec += [(n, b, thu) for b in lay("lop", "AB") if co(n, b) and not (
                "--tiep" in args and os.path.exists(os.path.join(thu, f"{b}_{n}.png")))]
    with ProcessPoolExecutor(min(luong, max(1, len(viec))), initializer=mo_kho, initargs=(lop, cay, duong, tb, giu, bac, mat_di)) as ex:
        for n, b in ex.map(ve_o, viec):
            print(f"[pixel_canh] {b} {n} xong", flush=True)
    if any(b == "B" for _, b, _ in viec):
        for thu in sorted({t for _, _, t in viec}):
            v = os.path.basename(os.path.dirname(thu))
            n = loc_sau(thu, os.path.join(lay("thegioi", os.path.join(GOC, "Assets/Art/TheGioi")), v, "Tiles"))
            print(f"[pixel_canh] {v}: {len(glob.glob(os.path.join(thu, 'E_*.png')))} ô có lớp E_, {n} điểm", flush=True)


if __name__ == "__main__":
    main()
