"""Vẽ bản đồ phím M của thế giới mở thành tranh pixel, cùng kiểu với bản đồ tông môn (Tools/SectOverview.mjs).

    blender -b --factory-startup -P Tools/Blender/the_gioi_lop.py -- <thư mục lớp> --ban-do      (khoảng 2 phút)
    <Blender>/5.3/python/bin/python.exe Tools/Blender/ban_do_pixel.py <thư mục lớp> <ảnh ra .png>    (khoảng 10 giây)

Khung như mục map của TheGioi.json, TI_LE điểm vẽ mỗi mét: ở màn hình 1080p một điểm vẽ đúng bằng một điểm màn hình, cả trên
bản đồ lớn lẫn bản đồ góc (cỡ khung đặt ở TheGioiSetup.SetUpMap).

    đất, nước, đường   lấy từ lớp thô nhìn thẳng từ trên xuống (ban_do_nen.npz), tô lại bằng mảng màu phẳng
    núi                chia bậc theo độ cao, chân mỗi bậc quay về nam có vách tối
    nhà, cây, đá       biểu tượng vẽ bằng code, đặt theo canh.json; loại chưa có biểu tượng thì in tên ra
    tông môn           thu nhỏ từ SectPlan.png (tranh của tông môn), chỗ giáp nối có hàng cây
"""
import json
import os
import re
import sys

import numpy as np
import OpenImageIO as oiio

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pixel_canh as PC  # noqa: E402
from pixel import lab, rgb  # noqa: E402

TI_LE = 2.5
GOC = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."))
SECT_PLAN = os.path.join(GOC, "Assets/SkillTrial/Resources/SkillTrial/PixelFX/SectPlan.png")


def m(h):
    return np.array([h >> 16, h >> 8 & 255, h & 255], float)


# bảng màu của SectOverview.mjs
MUC, VANG, KEM = m(0x182736), m(0xe5ad51), m(0xf2e3b9)
DA, DA_LAT, NUOC = m(0x48605b), m(0xbabbb0), m(0x237b88)
VO_CAY, NGOI, LA = m(0x643735), m(0x146071), m(0x457849)
GO, RANH_NUOC, NGOC = m(0xba7749), m(0x77bcad), m(0x60e8c8)
DAT = dict(co=m(0x63894d), co_rung=m(0x567f47), la=m(0x66523c), dat=m(0xb59466), da=m(0x74867f), soi=m(0x9a9482),
           do=m(0xbb6843), cat=m(0xe0c08a), da_do=m(0x9d4c37), tro=m(0x54505b), bazan=m(0x413e4a), tuyet=m(0xe2ebef))


class Tranh:
    """Mảnh giấy vẽ và các nét cơ bản (toạ độ điểm, gốc ở góc trên trái)."""

    def __init__(self, h, w):
        self.a = np.zeros((h, w, 3))
        self.h, self.w = h, w

    def cham(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.a[y, x] = c

    def o(self, x, y, w, h, c):
        self.a[max(0, y):max(0, y + h), max(0, x):max(0, x + w)] = c

    def dia(self, x, y, rx, ry, c):
        for j in range(-ry, ry + 1):
            r = round(rx * (1 - (j / (ry + .22)) ** 2) ** .5)
            self.o(x - r, y + j, 2 * r + 1, 1, c)

    def net(self, x0, y0, x1, y1, c, day=0):
        n = max(1, abs(x1 - x0), abs(y1 - y0))
        for k in range(n + 1):
            x, y = round(x0 + (x1 - x0) * k / n), round(y0 + (y1 - y0) * k / n)
            if day:
                self.o(x - day // 2, y - day // 2, day, day, c)
            else:
                self.cham(x, y, c)


def nhuom(c, n):
    return np.clip(np.asarray(c) + n, 0, 255)


def bam1(x, y, h=0):
    return float(PC.bam(np.array([x]), np.array([y]), h)[0])


# ------------------------------------------------------------------ biểu tượng

def cay(t, x, y, r, c, hat=0):
    """Tán cây tròn nhìn từ trên: viền tối, nấc sáng về góc trên trái, bóng đổ xuống dưới."""
    t.dia(x + 1, y + 2, r, max(1, r - 1), nhuom(t.a[min(max(y, 0), t.h - 1), min(max(x, 0), t.w - 1)] * .45, 6))
    j, i = np.mgrid[-r:r + 1, -r:r + 1]
    n = PC.bam(x + i, y + j, 5 + hat)
    d = np.hypot(i, j) + (PC.bam((x + i) >> 1, (y + j) >> 1, 9 + hat) - .5) * 1.5
    v = 9 - (i + j) * 13.0 / r - 13 * d / r + n * 15 - 7
    for a in range(2 * r + 1):
        for b in range(2 * r + 1):
            if d[a, b] > r + .45:
                continue
            q = nhuom(MUC, 14) if d[a, b] > r - .55 else nhuom(c, round(v[a, b] / 11) * 11 + (26 if n[a, b] > .92 else 0))
            t.cham(x - r + b, y - r + a, q)


def thong(t, x, y, co, hat):
    """Thông: ba tán dẹt so le quanh thân, sẫm hơn cây lá rộng."""
    c = nhuom(m(0x2f6b52), (bam1(x, y, 3) - .5) * 22)
    r = 3 if co > 2.4 else 2
    lech = 1 if bam1(x, y, 4) > .5 else -1
    t.o(x, y, 1, 3, VO_CAY)
    for dx, dy, q in ((3 * lech, 1, r), (-3 * lech, 0, r), (0, -3, r)):
        cay(t, x + dx, y + dy, q, c, hat)


def mai(t, x, y, w, h, kieu="ngoi", hien=True):
    """Mái nhà của SectOverview.mjs ở tỉ lệ này: gờ nóc sáng, diềm vàng, vách và thềm phía nam."""
    mau, vach = {"ngoi": (NGOI, m(0x803729)), "tranh": (m(0xc78a3f), VO_CAY), "quy": (m(0x6f2b2c), m(0x2c2530)),
                 "vai": (m(0xd9c79c), m(0x8a6e53))}[kieu]
    r, b = round(w / 2), round(h / 2)
    t.o(x - r + 1, y - b + 1, 2 * r + 1, 2 * b + 4, nhuom(MUC, 10))
    t.o(x - r, y - b, 2 * r + 1, 2 * b + 1, MUC)
    if hien:
        t.o(x - r + 1, y + b, 2 * r - 1, 2, vach)
        t.o(x - r + 1, y + b + 2, 2 * r - 1, 1, MUC)
    for j in range(-b + 1, b):
        for i in range(-r + 1, r):
            s = (14, -12, 3)[(i + r) % 3] + (8 if j < 0 else -9)
            if kieu == "tranh":
                s = (10, -8)[(i * 3 + j * 5 + r) % 7 < 2] + (10 if j < 0 else -8)
            c = nhuom(mau, s)
            if j == 0:
                c = KEM if kieu != "quy" else VANG
            elif j == b - 1 and kieu in ("ngoi", "quy"):
                c = VANG if kieu == "ngoi" else m(0xb5523a)
            t.cham(x + i, y + j, c)
    if kieu in ("ngoi", "quy"):
        for s in (-1, 1):
            t.cham(x + s * r, y - b - 1, VANG)
            t.cham(x + s * r, y + b - 1, VANG)


def dinh(t, x, y, w, h, kieu="ngoi"):
    """Nhà hai tầng mái: mái dưới rộng, mái trên nhỏ lùi về phía bắc."""
    mai(t, x, y, w, h, kieu)
    mai(t, x, y - 2, round(w * .64), max(6, round(h * .56)), kieu, False)


def thap(t, x, y, r, kieu="ngoi"):
    """Tháp vuông, mái bốn góc."""
    mau = NGOI if kieu == "ngoi" else m(0x6f2b2c)
    t.o(x - r, y - r + 1, 2 * r + 2, 2 * r + 3, nhuom(MUC, 8))
    t.o(x - r + 1, y + r, 2 * r - 1, 2, VO_CAY if kieu == "ngoi" else m(0x3a2f3a))
    for j in range(-r, r + 1):
        for i in range(-r, r + 1):
            if max(abs(i), abs(j)) == r:
                c = MUC
            elif abs(i) == abs(j):
                c = nhuom(mau, 48)
            else:
                c = nhuom(mau, (22 if -j > abs(i) else 6 if -i > abs(j) else -10 if i > abs(j) else -20))
            t.cham(x + i, y + j, c)
    t.o(x - 1, y - 1, 2, 2, VANG)


def leu(t, x, y, r, c=m(0xd9c79c)):
    """Lều vải: hai mái dốc, cửa tối ở mặt nam."""
    t.o(x - r + 1, y + r - 1, 2 * r, 3, nhuom(MUC, 14))
    for j in range(-r, r + 1):
        k = r - (abs(j + r) // 4 if j < 0 else 0)
        for i in range(-k, k + 1):
            vien = abs(i) == k or abs(j) == r
            t.cham(x + i, y + j, MUC if vien else nhuom(KEM, 4) if i == 0 else nhuom(c, 10 if i < 0 else -26))
    t.o(x - 1, y + r - 2, 2, 3, VO_CAY)


def tinh_the(t, x, y, r, c):
    """Cụm tinh thể: một trụ lớn giữa, hai trụ nhỏ nghiêng hai bên."""
    t.dia(x, y + 1, max(2, r - 1), 1, nhuom(MUC, 10))
    for dx, cao, day in ((-r // 2 - 1, r, 0), (r // 2 + 1, r + 1, 0), (0, 2 * r, 1)):
        for k in range(cao + 1):
            w = 0 if k > cao - 2 else day
            X = x + dx + round(dx * .25 * k / max(1, cao))
            t.o(X - w - 1, y - k, 2 * w + 3, 1, MUC)
        for k in range(cao):
            w = 0 if k > cao - 2 else day
            X = x + dx + round(dx * .25 * k / max(1, cao))
            t.o(X - w, y - k, 2 * w + 1, 1, c)
            t.cham(X - w, y - k, nhuom(c, 55))


def nam(t, x, y, r, c):
    t.o(x, y, 1, r + 1, KEM)
    t.dia(x, y - 1, r + 1, r, MUC)
    t.dia(x, y - 1, r, r - 1, c)
    t.cham(x - 1, y - 2, KEM)
    t.cham(x + r - 1, y - 1, KEM)


def da(t, x, y, r, c=m(0x8b9a93)):
    if r < 2:
        t.o(x - 1, y, 4, 2, nhuom(MUC, 14))
        t.o(x - 1, y - 1, 3, 2, c)
        t.o(x - 1, y - 1, 2, 1, nhuom(c, 40))
        return
    t.dia(x, y, r + 1, r, MUC)
    t.dia(x, y, r, max(0, r - 1), c)
    t.o(x - r + 1, y - max(0, r - 1), max(1, r), 1, nhuom(c, 38))


def lua(t, x, y):
    t.dia(x, y + 1, 2, 1, MUC)
    t.o(x - 1, y - 1, 3, 2, m(0xf04a27))
    t.o(x, y - 2, 1, 3, m(0xffd257))


def tran(t, x, y):
    """Truyền tống trận, như trên bản đồ tông môn."""
    for r, c in ((5, MUC), (4, VANG), (3, NGOI), (2, NGOC), (1, NGOI)):
        t.dia(x, y, r, r, c)
    t.cham(x, y, KEM)


def den(t, x, y):
    t.o(x - 1, y - 1, 3, 3, MUC)
    t.cham(x, y, VANG)


def cay_kho(t, x, y, r):
    t.net(x, y, x, y - r, MUC, 2)
    for s in (-1, 1):
        t.net(x, y - r // 2, x + s * r // 2 + s, y - r, MUC)
        t.net(x, y - r, x + s * 2, y - r - 2, MUC)
    t.net(x, y, x, y - r + 1, m(0x8a7a70))


def dau_lau(t, x, y):
    t.o(x - 3, y - 3, 7, 7, MUC)
    t.o(x - 2, y - 2, 5, 3, KEM)
    t.o(x - 1, y + 1, 3, 2, nhuom(KEM, -26))
    for s in (-1, 1):
        t.cham(x + s, y - 1, MUC)
        t.cham(x + 3 * s, y - 4, KEM)
        t.cham(x + 3 * s, y + 3, nhuom(MUC, 30))


def hop(t, x, y, dai, rong, goc, c, vien=MUC):
    """Hình chữ nhật xoay (điểm): tường cọc, luống thuốc, khúc cây đổ."""
    R = int(np.hypot(dai, rong) / 2) + 2
    cs, sn = np.cos(goc), np.sin(goc)
    for j in range(-R, R + 1):
        for i in range(-R, R + 1):
            u, v = i * cs - j * sn, i * sn + j * cs
            if abs(u) <= dai / 2 + .8 and abs(v) <= rong / 2 + .8:
                trong = abs(u) <= dai / 2 and abs(v) <= rong / 2
                if trong or vien is not None:
                    t.cham(x + i, y + j, c(u, v) if trong and callable(c) else c if trong else vien)


# ------------------------------------------------------------------ nền

def nen(L, ten, x0, y1):
    """Đất, nước, đường, bậc, cầu, tường: tô lại lớp thô (đã gộp 2 x 2) bằng mảng màu phẳng."""
    L = dict(L)
    L["sau"] = -L["cao"]
    P = PC.chon(L, np.zeros_like(L["chat"]))
    h, w = P["chat"].shape
    gy, gx = np.mgrid[:h, :w]
    PC.loi_mon(P, x0 + (gx + .5) / TI_LE, y1 - (gy + .5) / TI_LE)
    n = [PC.bam(gx >> k, gy >> k, 11 + k) for k in (0, 1, 3)]
    van = np.round((n[2] * 11 + n[1] * 10 + n[0] * 8 - 14.5) / 4) * 4
    cao = P["cao"]
    kieu = np.array(["troi"] + [PC.chat_lieu(q)[0] for q in ten])[P["chat"]]
    loai = np.array([""] + [q.split(".")[0] for q in ten])[P["chat"]]
    ra = np.zeros((h, w, 3))
    # ---- đất
    rang = (PC.nhieu(gx, gy, 5, 71) - .5) * .34
    dirt, rock, litter, red, tro, soi, cat, tuyet = (P["dat"][..., k] + rang for k in range(8))
    lop = [("co", np.ones((h, w), bool)), ("co_rung", litter > .16), ("la", litter > .5), ("dat", dirt > .45), ("da", rock > .5),
           ("soi", (soi > .45) & (rock <= .5) & (dirt <= .45)), ("do", (red > .5) & (cat <= .5) & (dirt <= .45) & (rock <= .5)),
           ("cat", (red > .5) & ((cat > .5) | (dirt > .45)) & (rock <= .5)), ("da_do", (red > .5) & (rock > .5)),
           ("tro", (tro > .5) & (rock <= .5)), ("bazan", (tro > .5) & (rock > .5)), ("tuyet", tuyet > .45)]
    dat = np.zeros((h, w), int)
    for k, (_, q) in enumerate(lop):
        dat[q] = k
    ten_dat = [k for k, _ in lop]
    ra[:] = np.array([DAT[k] for k in ten_dat])[dat] + van[..., None] * np.where(np.isin(dat, [ten_dat.index("tuyet")]), .5, 1)[..., None]
    # đồi núi: sáng tối theo sườn, bậc theo độ cao; chân bậc quay về nam (dưới, trên ảnh) là vách tối
    zm = cao.copy()
    for _ in range(2):
        zm = (zm + PC.lan(zm, 1, 0) + PC.lan(zm, -1, 0) + PC.lan(zm, 0, 1) + PC.lan(zm, 0, -1)) / 5
    doc_x, doc_y = (PC.lan(zm, 0, -1) - PC.lan(zm, 0, 1)) * TI_LE / 2, (PC.lan(zm, 1, 0) - PC.lan(zm, -1, 0)) * TI_LE / 2
    sang = (doc_x * .55 - doc_y * .62)                 # sườn quay về tây bắc sáng
    la_da = np.isin(dat, [ten_dat.index(k) for k in ("da", "da_do", "bazan")])
    ra += (np.clip(np.round(sang * np.where(la_da, 3.2, 2.2)), -4, 4) * np.where(la_da, 9, 6))[..., None]
    buoc = np.where(la_da, 2.6, 2.0)
    q = np.floor((zm + (PC.nhieu(gx, gy, 9, 31) - .5) * 2.2 + (PC.nhieu(gx, gy, 3, 32) - .5) * .9) / buoc)
    dung = np.hypot(doc_x, doc_y) > np.where(la_da, .34, .50)
    vach = dung & (PC.lan(q, 1, 0) > q)
    vach2 = dung & PC.lan(vach, 1, 0) & (n[0] > .35)
    go = dung & (PC.lan(q, -1, 0) < q)
    ben = dung & ((PC.lan(q, 0, 1) > q) | (PC.lan(q, 0, -1) > q)) & ~vach
    ra = np.where(go[..., None], nhuom(ra, 17), ra)
    ra = np.where(ben[..., None], ra * .80, ra)
    ra = np.where((vach2 & la_da)[..., None], ra * .74 + 4, ra)
    nhe = np.isin(dat, [ten_dat.index(k) for k in ("co", "co_rung", "tuyet")])      # đồi cỏ, đồi tuyết: chỉ một nấc sẫm
    ra = np.where(vach[..., None], np.where(nhe[..., None], ra * .74, ra * .50 + np.array([4, 8, 14])), ra)
    # mép hai loại đất: phía thấp hơn tối đi một nấc
    cap = np.array([dict(co=5, co_rung=5, la=4, tuyet=6, da=3, da_do=3, bazan=3).get(k, 1) for k in ten_dat])[dat]
    ra = np.where(((PC.lan(cap, 1, 0) >= 5) & (cap < 5) & ~vach)[..., None], ra * .76, ra)
    ra = np.where(((cap >= 5) & (PC.lan(cap, 1, 0) == 1))[..., None], ra * .86, ra)
    # ---- nước, thác, dung nham
    nuoc, thac, nham = kieu == "nuoc", np.isin(kieu, ["thac", "bot"]), kieu == "lua"
    uot = nuoc | thac
    kin = lambda a: PC.lan(a, 1, 0) & PC.lan(a, -1, 0) & PC.lan(a, 0, 1) & PC.lan(a, 0, -1)
    cham_ = lambda a: PC.lan(a, 1, 0) | PC.lan(a, -1, 0) | PC.lan(a, 0, 1) | PC.lan(a, 0, -1)
    trong1 = uot & kin(uot)
    ra[uot] = RANH_NUOC
    ra[trong1] = NUOC + (np.round((PC.nhieu(gx, gy, 12, 41) - .5) * 5) * 5)[trong1][:, None]
    vet = trong1 & (PC.bam(gx // 3, gy, 42) > .955) & (gy % 2 == 0)
    ra[vet] = NUOC + 40
    ra[thac] = np.where((n[0] > .4)[..., None], m(0x8dd8cd), m(0xcdf3ec))[thac]
    tron = PC.nhieu(gx, gy, 6, 43)
    nut = (PC.bam(gx >> 1, gy >> 1, 44) > .72) | (np.abs(tron - .5) < .05)
    ra[nham] = np.where((tron > .60)[..., None], m(0xffd257), np.where((tron > .40)[..., None], m(0xf59a2e), m(0xe2571f)))[nham]
    ra[nham & nut] = m(0x6b2620)
    ra[nham & ~kin(nham)] = m(0xffb545)
    # ---- bậc, sân lát, cầu, tường, xương
    vat = kieu == "vat"
    tb = np.zeros((len(ten) + 1, 3))
    ks = np.clip(PC.srgb(P["mau"]), 0, 1)
    for c in np.unique(P["chat"][vat]):
        tb[c] = ks[P["chat"] == c].mean(0)
    for c in np.unique(P["chat"][vat]):
        k, o = ten[c - 1].split(".")[0], P["chat"] == c
        if k.startswith("Bone"):
            mau = np.broadcast_to(KEM, (h, w, 3))
        elif k in ("RailTie", "RailIron"):
            mau = np.where(((gx + gy) % 3 == 0)[..., None], m(0xa9b0ac), VO_CAY)
        elif k.startswith(("BridgePlank", "Timber", "Log")):
            mau = np.where((gx % 3 == 0)[..., None], nhuom(GO, -38), GO)
        elif k.startswith("Demon"):
            mau = np.broadcast_to(m(0x7a6268 if "Kerb" in k else 0x5d4f59), (h, w, 3)) + van[..., None]
        elif k == "Sand":
            mau = np.broadcast_to(m(0xead9ad), (h, w, 3)) + van[..., None] * .5
        elif k in ("BridgeDeck", "StepStone", "BridgeStone", "StairCheek"):
            mau = np.where((gy % 2 == 0)[..., None], nhuom(DA_LAT, 12), nhuom(DA_LAT, -34))
        elif "Rope" in k:
            mau = np.broadcast_to(m(0xe6d9ad), (h, w, 3))
        elif k == "IvyLeaf":
            mau = np.broadcast_to(LA, (h, w, 3)) + van[..., None]
        else:                                          # đá lát: hàng gạch so le
            hang = gy // 3
            mach = (gy % 3 == 0) | ((gx + (hang % 2) * 3) % 6 == 0)
            mau = DA_LAT + np.where(mach, -20, np.floor(PC.bam((gx + (hang % 2) * 3) // 6, hang, 21) * 11))[..., None]
        ra[o] = mau[o]
    # viền: vật nổi lên khỏi đất (tường, cầu, xương) có nét tối phía nam và đông, chỗ thấp ngay cạnh
    cao_hon = np.zeros((h, w), bool)
    for a, b in ((1, 0), (0, 1), (0, -1)):
        cao_hon |= PC.lan(vat, a, b) & (PC.lan(cao, a, b) - cao > .45)
    ra = np.where((cao_hon & ~vat)[..., None], nhuom(MUC, 8), ra)
    ra = np.where((cao_hon & vat & (PC.lan(cao, 1, 0) - cao > .45))[..., None], ra * .55, ra)
    # bờ nước, bờ dung nham: một nét đá tối ở phía đất
    khong = ~vat & ~uot & ~nham
    ra = np.where((khong & cham_(uot))[..., None], DA + van[..., None], ra)
    ra = np.where((khong & cham_(nham))[..., None], m(0x3a2228), ra)
    return np.clip(ra, 0, 255), uot | nham | vat, dat, ten_dat, cao


def tong_mon(w, h):
    """SectPlan.png thu nhỏ: trung bình trong OKLab rồi rõ nét thêm chút (điểm vẽ nhỏ hơn mà nét viền vẫn đậm)."""
    b = oiio.ImageBuf(SECT_PLAN)
    a = np.asarray(b.get_pixels(oiio.FLOAT))[..., :3]
    v = lab(a.reshape(-1, 3)).reshape(a.shape)
    for truc, k in ((0, h), (1, w)):
        n = v.shape[truc]
        c = np.concatenate([np.zeros_like(np.take(v, [0], truc)), np.cumsum(v, truc)], truc)
        e = np.linspace(0, n, k + 1)
        f = np.floor(e).astype(int)
        s = (e - f).reshape([-1 if q == truc else 1 for q in range(3)])
        v = np.diff(np.take(c, f, truc) * (1 - s) + np.take(c, np.minimum(f + 1, n), truc) * s, axis=truc) / (n / k)
    mo = (PC.lan(v, 1, 0) + PC.lan(v, -1, 0) + PC.lan(v, 0, 1) + PC.lan(v, 0, -1)) / 4
    v = v + (v - mo) * .42
    return np.clip(rgb(v), 0, 1) * 255


# ------------------------------------------------------------------ đặt biểu tượng

XANH, TIM, BANG = m(0x3fc3d8), m(0xb884e0), m(0x9fe6f2)
NAM_MAU = (m(0xd8483c), m(0x9b59b0), m(0xe59a3a))
BO_QUA = ("Dương xỉ", "Cỏ ", "Búi cỏ", "Rêu", "Đuốc trại", "Cờ ", "Giàn gỗ", "Đống đá vỡ", "Tổ ong", "Lotus", "Hàng tiếp tế",
          "Giá ", "Bàn ăn", "Bia tập", "Bảng cáo", "Bù nhìn", "HerbShelf", "JadePots", "Đá rêu", "Cột sương mù", "Đống xương",
          "Kết giới Trúc Cơ", "Xe ", "TrainingPost", "Banner", "Cột đổ", "Cọc", "Thuyền", "Biển")


def ve_vat(t, v, X, Y, chiem):
    """Vẽ một vật của canh.json. Trả về False khi loại này chưa có biểu tượng."""
    k, _, _, _, goc, co = v[:6]
    x, y = round(X), round(Y)
    ngang = abs(np.sin(goc)) < .5
    hat = int(bam1(x, y, 1) * 7)
    b = lambda *q: k.startswith(q)
    if b(*BO_QUA):
        return True
    if b("Cổ thụ vạn niên"):                            # cảnh đỉnh (canh_dinh.py), to hơn mọi cây khác
        c = m(0x3f7d4c)
        t.o(x - 2, y - 2, 5, 12, MUC)
        t.o(x - 1, y - 2, 3, 11, VO_CAY)
        for dx, dy, r, n in ((-9, -4, 8, -8), (9, -5, 8, -4), (0, -7, 11, 0), (-5, -13, 7, 12), (6, -14, 7, 16)):
            cay(t, x + dx, y + dy, r, nhuom(c, n))
        for dx, dy in ((-8, 1), (-3, 3), (4, 2), (9, 0)):
            t.cham(x + dx, y + dy, VANG)
    elif b("Vạn hoa thụ"):
        c = m(0xe88fac)
        for i in range(90):                             # biển hoa quanh gốc
            q, r = bam1(x, i, 31) * 6.283, 16 * bam1(y, i, 32) ** .5
            t.cham(x + round(np.cos(q) * r), y + 5 + round(np.sin(q) * r * .7), (KEM, m(0xffb8bd), m(0xf6d25c), m(0xb58ae0))[i % 4])
        t.o(x - 1, y - 2, 4, 9, MUC)
        t.o(x, y - 2, 2, 8, VO_CAY)
        for dx, dy, r, n in ((-7, -4, 7, -12), (8, -4, 7, -6), (0, -7, 9, 0), (1, -11, 6, 16)):
            cay(t, x + dx, y + dy, r, nhuom(c, n))
    elif b("Cự Kiếm"):
        da(t, x, y + 5, 4)
        t.o(x - 2, y - 12, 5, 17, MUC)
        t.o(x - 1, y - 11, 2, 16, m(0xdfe8ec))
        t.o(x + 1, y - 11, 1, 16, m(0x8fa3b0))
        t.o(x - 5, y - 13, 11, 3, MUC)
        t.o(x - 4, y - 12, 9, 1, VANG)
        t.o(x - 1, y - 18, 3, 6, MUC)
        t.o(x, y - 17, 1, 4, m(0xb8473a))
        t.cham(x, y - 18, VANG)
    elif b("Liên đài"):
        for dx, dy, r in ((0, 0, 9), (-13, 5, 4), (12, 7, 4)):
            for i in range(9 if r > 5 else 6):
                q = i * 6.283 / (9 if r > 5 else 6) + .2
                t.dia(x + dx + round(np.cos(q) * r * .72), y + dy + round(np.sin(q) * r * .5), round(r * .38), round(r * .3), m(0xe58aa6))
                t.dia(x + dx + round(np.cos(q) * r * .55), y + dy + round(np.sin(q) * r * .36) - 1, max(1, round(r * .26)), max(1, round(r * .2)), m(0xf8c9d2))
            t.dia(x + dx, y + dy - 1, max(1, r // 4), max(1, r // 5), VANG)
    elif b("Linh thạch mẫu"):
        tinh_the(t, x - 7, y + 3, 6, TIM)
        tinh_the(t, x + 7, y + 3, 6, XANH)
        tinh_the(t, x, y + 2, 12, XANH)
    elif b("Cự long cốt"):
        for i in range(15):                             # sống lưng cong, xương sườn hai bên
            q = i / 14
            px, py = x + round(-20 + 40 * q), y + round(5 * np.sin(q * 3.1) - 4)
            t.o(px, py, 3, 3, MUC)
            t.o(px, py, 2, 2, KEM)
            if 2 < i < 13 and i % 2:
                t.o(px, py - 6, 2, 6, MUC)
                t.o(px, py - 6, 1, 6, m(0xd9c79c))
        dau_lau(t, x + 22, y - 2)
        t.o(x + 20, y - 9, 1, 5, KEM)
        t.o(x + 25, y - 9, 1, 5, KEM)
    elif b("Ma đầu"):
        for dx in (-1, 1):
            t.o(x + dx * 7 - 1, y - 9, 3, 7, MUC)
            t.o(x + dx * 7, y - 8, 1, 5, m(0x8d7a86))
        t.dia(x, y, 8, 7, MUC)
        t.dia(x, y, 7, 6, m(0xb9a9a4))
        t.dia(x - 1, y - 2, 5, 3, m(0xdccfc4))
        for dx in (-3, 3):
            t.dia(x + dx, y, 2, 1, m(0xf04a27))
        t.o(x - 3, y + 4, 7, 2, m(0xf6a02c))
    elif b("Thụ Yêu"):                                 # cây tím khổng lồ giữa rừng
        cay(t, x, y, 9, m(0xa24fa6))
        cay(t, x - 5, y + 3, 5, m(0xb667b8))
        cay(t, x + 5, y + 2, 5, m(0x8d4396))
        cay(t, x - 1, y - 5, 6, m(0xc07cc6))
    elif b("Cổ thụ đền"):
        cay(t, x, y, 9, nhuom(LA, -8))
        cay(t, x - 4, y - 3, 5, nhuom(LA, 12))
    elif b("Cổ thụ"):
        c = nhuom(LA, (bam1(x, y, 2) - .55) * 44) + np.array([0, 0, -6])
        cay(t, x, y, 7 + (co > 3.4), c, hat)
        cay(t, x - 3, y - 3, 4, nhuom(c, 14), hat)
    elif b("Thông", "Pine"):
        thong(t, x, y, co, hat)
    elif b("Cây green", "Cây maple", "Anh đào"):
        c = m(0xe699ac) if b("Anh") else m(0xd1713b) if b("Cây maple") else nhuom(LA, 8)
        cay(t, x, y, 5 if co > 1.9 else 4, c, hat)
        cay(t, x - 2, y - 2, 3, nhuom(c, 15), hat)
    elif b("Cây khô"):
        cay_kho(t, x, y, 7)
    elif b("Cây đổ"):
        hop(t, x, y, 9, 1, goc, m(0x7d4633))
    elif b("Bụi"):
        if bam1(x, y, 6) > .45 and not chiem:
            c = m(0xc9672f) if "maple" in k else m(0x7a5a3a) if "khô" in k else nhuom(LA, 6)
            cay(t, x, y, 2, c, hat)
    elif b("Khóm hoa"):
        if not chiem:
            for i in range(4):
                t.cham(x + round((bam1(x, i, 7) - .5) * 7), y + round((bam1(y, i, 8) - .5) * 5),
                       (KEM, m(0xffb8bd), m(0xf6d25c))[(x + i) % 3])
    elif b("Đá bazan", "Đá đỏ", "Đá 0", "Đá 1", "Đá 2"):
        if (co > 1.25 or b("Đá bazan", "Đá đỏ")) and not chiem and bam1(x, y, 9) > .35:
            da(t, x, y, 2 if co > 1.7 else 1, m(0x5d5864) if b("Đá bazan") else m(0xc0704a) if b("Đá đỏ") else m(0x8b9a93))
    elif b("Cột đá đỏ"):
        da(t, x, y, 3, m(0xb0603f))
        da(t, x, y - 2, 2, m(0xd08558))
    elif b("Nấm khổng lồ"):
        nam(t, x, y, 3 if co > 1 else 2, NAM_MAU[int(k[-1]) % 3])
    elif b("Nấm"):
        if not chiem:
            t.cham(x, y, m(0xe8674a))
    elif b("Cột trấn giới"):
        t.o(x - 1, y - 1, 3, 3, MUC)
        t.o(x, y - 1, 1, 2, m(0xc7d0d2))
    elif b("TruyenTongTran"):
        tran(t, x, y)
    elif b("DiscipleHouse"):
        mai(t, x, y, 17, 9)
    elif b("MartialHall"):
        dinh(t, x, y, 39, 16)
    elif b("ArtifactPavilion", "Băng Tinh Các"):
        dinh(t, x, y, 29, 15)
    elif b("Đình", "Chòi"):
        thap(t, x, y, 6)
    elif b("Kho", "Lán", "Nhà", "Trạm"):
        mai(t, x, y, 23 if b("Trạm") else 17, 11 if b("Trạm") else 10, "tranh")
    elif b("Tháp canh"):
        thap(t, x, y, 5)
    elif b("Tháp thành quỷ"):
        thap(t, x, y, 7, "quy")
    elif b("Điện", "Yêu Vương", "Chính điện"):
        dinh(t, x, y, 55, 27, "quy")
        mai(t, x, y - 5, 20, 8, "quy", False)
    elif b("Cổng trại"):
        mai(t, x, y, 23 if ngang else 7, 7 if ngang else 21)
    elif b("Tường cọc"):
        hop(t, x, y, float(k.split()[-1]) * TI_LE, 1, goc, lambda u, q: m(0xa0603f) if round(u) % 2 else m(0x7d4633))
    elif b("Lều chỉ huy"):
        t.dia(x + 1, y + 1, 7, 6, nhuom(MUC, 14))
        t.dia(x, y, 6, 6, MUC)
        t.dia(x, y, 5, 5, m(0x6f8fb0) if "lam" in k else m(0xe7d7ae))
        t.dia(x - 1, y - 1, 2, 2, KEM)
        t.o(x - 1, y + 4, 2, 2, VO_CAY)
    elif b("Lều"):
        leu(t, x, y, 4, m(0xb8473a) if "thợ săn" in k else m(0x6f8fb0) if "tu sĩ" in k else m(0xd9c79c))
    elif b("Linh thạch trụ"):
        t.dia(x, y + 1, 6, 5, MUC)
        t.dia(x, y + 1, 5, 4, DA_LAT)
        tinh_the(t, x, y + 1, 4, XANH)
    elif b("Chùm linh thạch", "Tinh thể"):
        c = TIM if "tím" in k else BANG if "băng" in k else XANH
        tinh_the(t, x, y, 6 if k == "Chùm linh thạch 0" else 3 if "dải" not in k else 2, c)
    elif b("Lửa trại", "Chậu lửa"):
        lua(t, x, y)
    elif b("StoneLantern", "PathLantern", "IncenseUrn"):
        den(t, x, y)
    elif b("Luống thuốc"):
        hop(t, x, y, 9, 2, goc, lambda u, q: m(0x82b751) if round(u) % 3 else m(0x7a4f38))
    elif b("Thửa lúa"):
        t.o(x - 15, y - 6, 30, 12, m(0x8a5a3a))
        for j in range(-5, 5):
            for i in range(-14, 14):
                t.cham(x + i, y + j, m(0x79b690) if j % 3 == 2 else m(0xd6c95c) if (i + j) % 3 else m(0x82b751))
    elif b("AlchemyCauldron", "Lò luyện đan"):
        for r, c in ((4, MUC), (3, VANG), (2, m(0xf04a27))):
            t.dia(x, y, r, r, c)
        t.o(x - 4, y - 3, 9, 1, VANG)
    elif b("Bia", "Cột phế tích", "Cột đền", "GuardianLion", "Tượng", "Giếng"):
        t.o(x - 1, y - 2, 4, 5, MUC)
        t.o(x, y - 1, 2, 3, m(0xc7d0d2))
    elif b("Cổng đá đổ"):
        hop(t, x, y, 14, 2, goc + .5, DA_LAT)
    elif b("Cửa"):
        t.dia(x, y, 9, 7, MUC)
        t.dia(x, y, 8, 6, m(0x9aa39c))
        t.dia(x - 2, y - 2, 4, 2, m(0xbac2b8))
        t.dia(x, y + 4, 3, 3, MUC)
    elif b("Đống quặng"):
        da(t, x, y, 2, XANH)
    elif b("Đống củi", "Đống rơm", "Ụ rơm"):
        da(t, x, y, 2, m(0xd79a38))
    elif b("Đầu lâu"):
        dau_lau(t, x, y)
    else:
        return False
    return True


def main():
    lop, out = sys.argv[1], sys.argv[2]
    with open(os.path.join(lop, "canh.json"), encoding="utf-8") as fh:
        canh = json.load(fh)
    with open(os.path.join(GOC, "Assets/Art/TheGioi/TheGioi.json"), encoding="utf-8") as fh:
        kh = json.load(fh)["map"]
    with open(os.path.join(GOC, "Assets/Art/TongMon/TongMon.json"), encoding="utf-8") as fh:
        sect = json.load(fh)["map"]
    x0, y1 = kh["x0"], kh["y1"]
    with np.load(os.path.join(lop, "ban_do_nen.npz")) as f:
        a, chiem, dat, ten_dat, _ = nen({k: f[k] for k in f}, canh["chat"], x0, y1)
    t = Tranh(*a.shape[:2])
    t.a = a
    assert (t.w, t.h) == (round((kh["x1"] - x0) * TI_LE), round((y1 - kh["y0"]) * TI_LE)), "lớp thô không cùng khung TheGioi.json"
    doi = lambda x, y: ((x - x0) * TI_LE, (y1 - y) * TI_LE)
    trong = lambda x, y, r=0: sect["x0"] - r < x < sect["x1"] + r and sect["y0"] - r < y < sect["y1"] + r
    chua = {}
    # vật thấp trước, rồi từ bắc xuống nam để vật phía nam đè lên vật phía bắc
    thap_ = ("Luống", "Thửa", "Khóm hoa", "Tường cọc", "Bụi", "Đá", "Cột trấn")
    lop_ve = lambda k: 0 if k.startswith(thap_) else 2 if k.startswith("Truyen") else 1
    for v in sorted(canh["vat"], key=lambda q: (lop_ve(q[0]), -q[2])):
        X, Y = doi(v[1], v[2])
        if not (-12 < X < t.w + 12 and -12 < Y < t.h + 12) or trong(v[1], v[2]):
            continue
        i, j = min(max(int(X), 0), t.w - 1), min(max(int(Y), 0), t.h - 1)
        if not ve_vat(t, v, X, Y, bool(chiem[j, i])):
            chua[re.sub(r" \d+$", "", v[0])] = chua.get(re.sub(r" \d+$", "", v[0]), 0) + 1
    if chua:
        print("[ban_do] chưa có biểu tượng:", chua, flush=True)
    # tông môn, rồi hàng cây che chỗ giáp nối (chừa sông, đường, cổng)
    sx, sy = (round(q) for q in doi(sect["x0"], sect["y1"]))
    sw, sh = round((sect["x1"] - sect["x0"]) * TI_LE), round((sect["y1"] - sect["y0"]) * TI_LE)
    t.a[sy:sy + sh, sx:sx + sw] = tong_mon(sw, sh)
    r = np.random.default_rng(20)
    giap = [(sx + dx, sy + k) for k in range(-2, sh, 6) for dx in (0, sw)] + [(sx + k, sy + dy) for k in range(0, sw, 6) for dy in (0, sh - 1)]
    for x, y in sorted(giap, key=lambda q: q[1]):
        x, y = int(x + r.integers(-2, 3)), int(y + r.integers(-1, 2))
        j, i = slice(max(0, y - 5), y + 6), slice(max(0, x - 6), x + 7)
        if chiem[j, i].any() or np.isin(dat[j, i], [ten_dat.index("dat"), ten_dat.index("cat")]).mean() > .7:
            continue
        gx, gy = x / TI_LE + x0, y1 - y / TI_LE
        if abs(gy + 45) < 6 or (abs(gx - 20) < 6 and gy > 60) or (abs(gx) < 9 and gy < -60):      # các cổng
            continue
        cay(t, x, y, int(r.integers(4, 6)), nhuom(LA, int(r.integers(-16, 8))), int(r.integers(7)))
    p = np.clip(t.a + .5, 0, 255).astype(np.uint8).copy()
    b = oiio.ImageBuf(oiio.ImageSpec(t.w, t.h, 3, oiio.UINT8))
    b.set_pixels(oiio.ROI(), p)
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    b.write(out)
    print(f"[ban_do] {t.w} x {t.h} điểm → {out}", flush=True)


if __name__ == "__main__":
    main()
