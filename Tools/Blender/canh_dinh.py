"""Cảnh đỉnh: mỗi vùng của thế giới mở một cảnh lớn để nhớ (31/12/2026).

    Tiên Phong Doanh   Cự Kiếm: thanh kiếm cổ cao 14 m cắm giữa bãi cỏ ven sông, xích sắt neo bốn phía, kiếm gãy quanh chân
    Vạn Yêu Lâm        Vạn Niên Cổ Thụ: cây cao 17 m cuối đường Rừng Sương Mù, hốc cây có đèn
    Thần Thảo Cốc      Vạn Hoa Thụ: cây anh đào khổng lồ giữa biển hoa (hoa mọc lúc chạy: WorldSun.Grass.cs)
    Bách Dược Sơn      Cửu Phẩm Liên Đài: đoá sen khổng lồ giữa Hồ Linh Dược
    Linh Thạch         Linh Thạch Mẫu: chùm tinh thể cao 16 m giữa Bãi Khai Thác (thay chùm 9 m cũ)
    Huyết Thú Nguyên   Cự Long Cốt: đầu lâu rồng có gạc nối vào bộ xương trong Hẻm Núi Cốt Thú (thay đầu lâu cũ)
    Yêu Vương Điện     Ma Đầu Dung Nham: hai đầu lâu quỷ trên vách vực, dung nham trào ra từ miệng
    Huyền Tinh         Vân Hải: biển mây dưới chân dải núi tuyết, không có model (vẽ lúc chạy: WorldSun.Sea.cs)

the_gioi.py gọi build(D) sau khi cây cỏ đã mọc: vật ở đây có số hiệu vật che riêng (từ SO_DAU của từng vùng), nên thêm bớt
không làm lệch số hiệu của vật khác. Cây tự mọc quanh cảnh đỉnh dọn bằng quy_hoach.GLADES (cây bị bỏ vẫn giữ số hiệu).
Hai cây khổng lồ chỉ dùng model để đổ bóng, tính độ cao, chặn đường; hình là tranh vẽ sẵn của Tools/WorldNature.mjs.

Xem nhanh model (vài chục giây):  blender -b --factory-startup -P Tools/Blender/canh_dinh.py -- <ảnh ra.png> [tên,tên]
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Matrix, Vector  # noqa: E402

import kit_the_gioi as KT  # noqa: E402
import kit_vung as KV  # noqa: E402
import sect_assets as A  # noqa: E402
import sect_kit as K  # noqa: E402
import tong_mon_parts as T  # noqa: E402
from sect_kit import TAU, add_mesh, blob, box, cyl, lathe, sphere, tube  # noqa: E402

SO_DAU = 3900       # số thứ tự vật che đầu tiên của cảnh đỉnh trong mỗi vùng (số tự cấp của các vùng chưa tới 1000)


# ------------------------------------------------------------------ vật liệu (dải màu: pixel_canh.RIENG)

def THEP():
    return K.simple((0.13, 0.19, 0.23), 0.5, grain=0.3, grain_scale=6, name="DinhThep")


def LUOI():
    return K.simple((0.5, 0.6, 0.64), 0.35, grain=0.2, grain_scale=8, name="DinhLuoi")


def DONG():
    return K.simple((0.42, 0.25, 0.09), 0.5, grain=0.3, grain_scale=9, name="DinhDong")


def XICH():
    return K.simple((0.12, 0.1, 0.1), 0.6, grain=0.4, grain_scale=14, name="DinhXich")


def PHU():
    return K.emissive((0.15, 0.5, 0.55), (0.3, 0.95, 1.0), 2.2, glow_strength=2.6, name="DinhPhu")


def VAI_DO():
    return K.simple((0.5, 0.05, 0.05), 0.8, grain=0.2, name="DinhVaiDo")


def COT_MA():
    return K.simple((0.36, 0.3, 0.25), 0.85, grain=0.5, grain_scale=3, name="DinhCotMa")


def SUNG_MA():
    return K.simple((0.075, 0.055, 0.06), 0.6, grain=0.4, grain_scale=5, name="DinhSungMa")


def COT_LONG():
    return K.simple((0.62, 0.55, 0.42), 0.8, grain=0.4, grain_scale=4, name="DinhCotLong")


def GAC_LONG():
    return K.simple((0.34, 0.26, 0.18), 0.8, grain=0.4, grain_scale=5, name="DinhGacLong")


def MA_TROI():
    return K.emissive((0.1, 0.4, 0.6), (0.25, 0.8, 1.0), 3.0, glow_strength=3.0, name="DinhMaTroi")


def SEN(k):
    c = ((0.95, 0.75, 0.8), (0.9, 0.42, 0.56), (0.8, 0.2, 0.42))[k]
    return K.simple(c, 0.5, name=f"DinhSen{k}")


def LA_SEN():
    return K.simple((0.05, 0.22, 0.08), 0.5, grain=0.4, grain_scale=3, name="DinhLaSen")


def NHUY():
    return K.emissive((0.8, 0.55, 0.12), (1.0, 0.72, 0.25), 1.4, glow_strength=2.4, name="DinhNhuy")


# ------------------------------------------------------------------ phụ

def bien(tu, M):
    """Biến hình mọi khối dựng từ thứ tự `tu` trong K.S.objs."""
    for ob in K.S.objs[tu:]:
        ob.data.transform(M)


def rang(name, goc, huong, dai, r, mat):
    """Răng, nanh: nón cong nhẹ từ goc theo hướng huong."""
    g, h = Vector(goc), Vector(huong).normalized()
    tube(name, [tuple(g), tuple(g + h * dai * 0.55), tuple(g + h * dai)], r, mat, taper=[1.0, 0.72, 0.06])


def mang(name, pts, mat, day=0.06):
    """Mảng phẳng dày `day` theo đa giác pts (x, z) quay mặt về nam, đặt ở y = 0."""
    n = len(pts)
    v = [(x, -day / 2, z) for x, z in pts] + [(x, day / 2, z) for x, z in pts]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
    return add_mesh(name, v, f, mat)


# ------------------------------------------------------------------ Cự Kiếm

def kiem_co(name, cao, rong, seed=0, me=True):
    """Thanh kiếm cổ dựng đứng, mũi cắm xuống đất: cao tính từ mặt đất tới đốc. Lưỡi mẻ, thân khắc phù văn."""
    rnd = random.Random(seed)
    zk = cao * 0.66                                           # chỗ kiếm cách
    hang = [-0.08 * cao + (zk + 0.08 * cao) * i / 16 for i in range(17)]
    w = [rong * (0.40 + 0.10 * max(0, z) / zk) * (1 - (rnd.uniform(0.08, 0.2) if me and rnd.random() < 0.28 else 0)) for z in hang]
    t = rong * 0.16
    vien, than = [], []
    for z, b in zip(hang, w):
        c = rong * 0.27
        vien.append(((-b, 0, z), (-c, -t, z), (c, -t, z), (b, 0, z), (c, t, z), (-c, t, z)))
    v = [p for r in vien for p in r]
    luoi, giua = [], []
    for i in range(len(vien) - 1):
        for k in range(6):
            a, b = i * 6 + k, i * 6 + (k + 1) % 6
            (giua if k in (1, 4) else luoi).append((a, b, b + 6, a + 6))
    add_mesh(f"{name} lưỡi", v, luoi, LUOI())
    add_mesh(f"{name} thân", v, giua, THEP())
    return zk, t


def cu_kiem():
    """Cự Kiếm nghiêng, cắm giữa hố đá vỡ; bốn xích sắt neo từ kiếm cách xuống trụ đá dán bùa; kiếm cũ cắm quanh."""
    rnd = random.Random(8)
    tu = len(K.S.objs)
    cao, rong = 14.0, 2.6
    zk, t = kiem_co("cự kiếm", cao, rong, 3)
    # rãnh máu có phù văn sáng
    box("cự kiếm rãnh", (0, -t - 0.02, zk * 0.52), (0.34, 0.08, zk * 0.86), XICH())
    for i in range(8):
        z = 1.3 + i * 0.93
        kieu = i % 4
        box(f"phù {i} dọc", (0, -t - 0.09, z), (0.12, 0.06, 0.56), PHU())
        box(f"phù {i} ngang", (0, -t - 0.09, z + (0.18, -0.1, 0.05, -0.2)[kieu]), (0.42, 0.06, 0.12), PHU())
        if kieu in (1, 3):
            box(f"phù {i} ngang 2", (0, -t - 0.09, z + 0.2), (0.3, 0.06, 0.1), PHU())
    # kiếm cách hình cánh, mặt thú, ngọc giữa
    canh = [(0, -0.75), (0.9, -0.6), (2.1, -0.15), (3.1, 0.75), (3.6, 1.7), (2.9, 1.25), (2.2, 0.95), (1.2, 0.85), (0.55, 1.1)]
    pts = [(x, z + zk) for x, z in canh] + [(-x, z + zk) for x, z in reversed(canh[1:])]
    mang("kiếm cách", pts, DONG(), day=1.0)
    for s in (-1, 1):
        tube(f"gờ kiếm cách {s}", [(s * x, -0.52, z + zk + 0.12) for x, z in ((0.5, -0.45), (1.9, 0.05), (2.9, 0.85), (3.45, 1.6))], 0.13,
             K.GOLD(), taper=[1.0, 1.0, 0.8, 0.3])
    lathe("đế ngọc", [(0.8, -0.2), (0.8, 0.16), (0.55, 0.3)], K.GOLD(), n=12)
    sphere("ngọc kiếm", (0, 0, 0.32), 0.52, PHU(), squash=0.7)
    for ob in K.S.objs[-2:]:
        ob.data.transform(Matrix.Translation((0, -0.42, zk + 0.12)) @ Matrix.Rotation(math.pi / 2, 4, "X"))
    # chuôi quấn dây, đốc vòng, tua đỏ bay
    z0, z1 = zk + 0.9, cao - 0.9
    cyl("chuôi", (0, 0), 0.4, z0, z1, KT.LOG(), n=12)
    n = 9
    for i in range(n):
        z = z0 + (z1 - z0) * (i + 0.5) / n
        cyl(f"quấn {i}", (0, 0), 0.47, z - 0.1, z + 0.1, VAI_DO(), n=12)
    lathe("cổ đốc", [(0.5, z1 - 0.1), (0.62, z1 + 0.12), (0.5, z1 + 0.3)], K.GOLD(), n=12)
    tube("vòng đốc", [(0.72 * math.cos(a), 0, z1 + 0.95 + 0.72 * math.sin(a)) for a in [TAU * i / 20 for i in range(20)]], 0.17, DONG(),
         cyclic=True)
    for k, (dx, L) in enumerate(((0.15, 3.6), (-0.1, 2.9))):
        r0 = [(0.7 + dx + 0.62 * L * u + 0.18 * math.sin(u * 7 + k), -0.25 - 0.1 * k, z1 + 0.6 - 1.9 * u ** 1.4 * (0.8 + 0.4 * k) + 0.28 * math.sin(u * 9 + k * 2))
              for u in [i / 12 for i in range(13)]]
        v = [p for q in r0 for p in (q, (q[0] + 0.06, q[1], q[2] - 0.5))]
        add_mesh(f"tua {k}", v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(12)], VAI_DO())
    M = Matrix.Rotation(math.radians(9), 4, "Y") @ Matrix.Rotation(math.radians(-3), 4, "X")
    bien(tu, M)
    # xích neo
    goc = [M @ Vector((s * 2.7, 0, zk + 0.55)) for s in (-1, 1)]
    neo = [(-6.4, -1.6), (6.9, -0.6), (-5.2, 3.6), (6.2, 4.0)]
    for i, (x, y) in enumerate(neo):
        cyl(f"trụ neo {i}", (x, y), 0.46, -0.3, 1.5, K.STONE(), n=8, r_top=0.36)
        cyl(f"mũ neo {i}", (x, y), 0.56, 1.5, 1.8, K.STONE_LIGHT(), n=8)
        box(f"bùa {i}", (x, y - 0.45, 0.95), (0.34, 0.05, 0.8), KT.TALISMAN())
        K.footprint_circle(x, y, 0.45, 8)
        a, b = goc[i % 2], Vector((x, y, 1.45))
        L = (b - a).length
        m = int(L / 0.62)
        for j in range(m):
            u, u2 = j / m, (j + 1) / m
            P = [a.lerp(b, q) - Vector((0, 0, 1.5 * 4 * q * (1 - q))) for q in (u, u2)]
            d = (P[1] - P[0]).normalized()
            ben = d.cross(Vector((0, 1, 0)) if j % 2 else Vector((1, 0, 0.3))).normalized()
            g = (P[0] + P[1]) / 2
            tube(f"mắt xích {i} {j}", [tuple(g + d * 0.44 * math.cos(q) + ben * 0.2 * math.sin(q)) for q in [TAU * k / 10 for k in range(10)]],
                 0.085, XICH(), cyclic=True)
    # hố đá vỡ
    da = K.rock((0.3, 0.3, 0.28), moss=(0.1, 0.18, 0.04), moss_amount=0.45, scale=1.6, name="FieldRock")
    blob("ụ đất", (0, 0, 0.0), (2.7, 2.2, 0.5), da, seed=5, rough=0.25, subdiv=4, flat_bottom=0.0)
    for i in range(13):
        a = TAU * i / 13 + rnd.uniform(-0.15, 0.15)
        r = rnd.uniform(1.7, 2.5)
        s = rnd.uniform(0.55, 1.05)
        tu2 = len(K.S.objs)
        blob(f"phiến vỡ {i}", (0, 0, s * 0.55), (s * 0.55, s * 0.3, s * 0.95), da, seed=20 + i, rough=0.35, subdiv=3)
        bien(tu2, Matrix.Translation((r * math.cos(a), r * math.sin(a) * 0.85, 0.05)) @ Matrix.Rotation(a, 4, "Z")
             @ Matrix.Rotation(rnd.uniform(0.4, 0.8), 4, "Y"))
    K.footprint_circle(0, 0, 2.5, 14)
    # kiếm cũ
    for i, (x, y, h, g1, g2) in enumerate([(-3.4, -2.9, 1.9, 12, 5), (3.3, -3.1, 1.6, -14, 0), (4.6, 2.2, 2.0, 8, 8), (-4.6, 1.4, 1.7, -10, -6),
                                           (1.0, -4.3, 1.4, 18, 0), (-1.8, 4.0, 1.9, -7, 6), (-6.6, 1.2, 1.3, 15, 0)]):
        tu2 = len(K.S.objs)
        zz, tt = kiem_co(f"kiếm cũ {i}", h, 0.52, 40 + i)
        box(f"cách cũ {i}", (0, 0, zz), (0.7, 0.16, 0.14), DONG())
        cyl(f"chuôi cũ {i}", (0, 0), 0.075, zz, h, KT.LOG(), n=8)
        bien(tu2, Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(20 * i), 4, "Z") @ Matrix.Rotation(math.radians(g1), 4, "Y")
             @ Matrix.Rotation(math.radians(g2), 4, "X"))
        K.footprint_circle(x, y, 0.2, 6)
    K.night_light((0, -1.2, 5.5), (0.35, 0.85, 1.0), 1.9, 5.5)
    K.night_light((0, -1.0, 1.4), (0.35, 0.85, 1.0), 1.3, 4.0)


# ------------------------------------------------------------------ Linh Thạch Mẫu

def linh_thach_mau():
    """Chùm linh thạch khổng lồ: trụ giữa 16 m, bảy trụ lớn toả ra, nhiều trụ nhỏ, vài mảnh lơ lửng quanh ngọn."""
    rnd = random.Random(12)
    bang, tim = KV.ICE_GEM(), KV.VIOLET_GEM()
    da = K.rock((0.2, 0.2, 0.22), moss=(0.1, 0.1, 0.12), moss_amount=0.2, scale=2.0, name="CrystalBedRock")
    blob("đá mẹ", (0, 0, 0.2), (4.6, 3.6, 1.7), da, seed=4, rough=0.35, subdiv=4, flat_bottom=0.0)
    for i in range(9):
        a = TAU * i / 9 + rnd.uniform(-0.2, 0.2)
        r = rnd.uniform(0.7, 1.2)
        blob(f"đá con {i}", (4.3 * math.cos(a), 3.3 * math.sin(a), r * 0.3), (r, r * 0.85, r * 0.7), da, seed=60 + i, subdiv=3, flat_bottom=0.0)
    A.crystal("trụ giữa", (0.1, 0.2, 0.4), (0.03, 0.02, 1.0), 15.6, 1.65, bang)
    for i, (a, nga, L, r) in enumerate([(200, 0.30, 11.0, 1.15), (340, 0.34, 9.6, 1.05), (95, 0.22, 12.4, 1.2), (150, 0.55, 7.6, 0.85),
                                        (20, 0.62, 7.0, 0.8), (255, 0.42, 7.2, 0.85), (300, 0.50, 5.8, 0.75)]):
        q = math.radians(a)
        A.crystal(f"trụ lớn {i}", (1.7 * math.cos(q), 1.35 * math.sin(q), 0.4), (nga * math.cos(q), nga * math.sin(q), 1.0), L, r,
                  tim if i == 4 else bang)
    for i in range(20):
        q = rnd.uniform(0, TAU)
        k = rnd.uniform(2.6, 4.4)
        A.crystal(f"trụ nhỏ {i}", (k * math.cos(q), k * 0.8 * math.sin(q), 0.35), (0.7 * math.cos(q), 0.6 * math.sin(q), 1.0),
                  rnd.uniform(1.6, 4.2), rnd.uniform(0.22, 0.48), tim if i % 6 == 0 else bang)
    for i, (x, y, z, L) in enumerate([(-4.6, 0, 9.5, 1.7), (4.9, 0.4, 8.2, 1.5), (3.1, 0.2, 13.2, 1.3), (-2.9, 0.3, 14.2, 1.1), (5.6, 0.2, 11.4, 0.8),
                                      (-5.4, 0.2, 12.3, 0.8)]):
        g = Vector((x, y, z))
        ax = Vector((0.16 * math.cos(i * 2.2), 0.1, 1.0)).normalized()
        A.crystal(f"mảnh trên {i}", tuple(g), tuple(ax), L * 0.62, L * 0.24, bang)
        A.crystal(f"mảnh dưới {i}", tuple(g), tuple(-ax), L * 0.5, L * 0.24, bang)
    K.night_light((0, -1.5, 6.5), (0.35, 0.85, 1.0), 3.2, 9.0)
    K.night_light((-2.6, -2.2, 2.0), (0.35, 0.85, 1.0), 1.8, 5.0)
    K.night_light((2.8, -2.0, 2.0), (0.7, 0.4, 1.0), 1.6, 5.0)
    K.footprint_poly([(4.4 * math.cos(TAU * i / 14), 3.4 * math.sin(TAU * i / 14)) for i in range(14)])


# ------------------------------------------------------------------ Ma Đầu Dung Nham

def ma_dau():
    """Đầu lâu quỷ khổng lồ trồi lên từ vách vực: sừng cong, hốc mắt cháy, dung nham trào từ miệng xuống vực. Mặt quay về
    nam, z = 0 là mặt dung nham."""
    cot, sung, toi, lua = COT_MA(), SUNG_MA(), KT.SHADOW(), KV.LAVA_GLOW()
    blob("sọ", (0, 0.9, 8.3), (4.3, 3.3, 3.5), cot, seed=3, rough=0.16, subdiv=5)
    for s in (-1, 1):
        blob(f"thái dương {s}", (s * 3.3, 0.6, 7.0), (1.35, 1.9, 1.9), cot, seed=5 + s, rough=0.2, subdiv=4)
        blob(f"gò má {s}", (s * 2.75, -1.75, 5.35), (1.45, 1.1, 0.8), cot, seed=8 + s, rough=0.2, subdiv=4)
        # hốc mắt xếch, lửa bên trong
        tu = len(K.S.objs)
        blob(f"hốc mắt {s}", (0, 0, 0), (1.4, 0.8, 0.92), toi, seed=2, rough=0.12, subdiv=4)
        bien(tu, Matrix.Translation((s * 1.75, -2.05, 7.15)) @ Matrix.Rotation(s * 0.38, 4, "Y"))
        tu = len(K.S.objs)
        blob(f"mắt lửa {s}", (0, 0, 0), (0.75, 0.5, 0.4), lua, seed=4, rough=0.1, subdiv=3)
        bien(tu, Matrix.Translation((s * 1.7, -2.6, 7.0)) @ Matrix.Rotation(s * 0.45, 4, "Y"))
        # gờ mày
        tube(f"mày {s}", [(s * 0.35, -2.75, 7.35), (s * 1.3, -2.75, 8.05), (s * 2.6, -2.2, 8.75), (s * 3.6, -1.1, 8.9)], 0.55, cot,
             taper=[0.9, 1.1, 1.1, 0.7])
        # sừng lớn, gân sừng
        P = [(s * 3.0, 0.7, 10.0), (s * 4.7, 0.5, 11.0), (s * 6.3, 0.2, 11.3), (s * 7.5, 0.0, 12.4), (s * 7.7, -0.1, 14.0), (s * 7.0, -0.1, 15.4)]
        tube(f"sừng {s}", P, 0.95, sung, taper=[1.15, 1.0, 0.82, 0.62, 0.38, 0.05])
        for i in range(5):
            u = (i + 0.4) / 5 * 3.6
            j = int(u)
            p = Vector(P[j]).lerp(Vector(P[j + 1]), u - j)
            sphere(f"gân sừng {s} {i}", tuple(p), 1.16 - 0.14 * i, sung, squash=0.45)
        for i, (x, z, L) in enumerate(((1.7, 11.2, 1.5), (2.9, 9.9, 1.1))):
            rang(f"gai {s} {i}", (s * x, 0.2, z), (s * 0.5, -0.1, 1.0), L, 0.36, sung)
    mang("mũi", [(0, 6.7), (0.72, 5.35), (0.25, 5.15), (0, 5.45), (-0.25, 5.15), (-0.72, 5.35)], toi, day=0.4)
    bien(len(K.S.objs) - 1, Matrix.Translation((0, -2.85, 0)))
    blob("hàm trên", (0, -1.2, 4.5), (2.75, 1.75, 1.0), cot, seed=11, rough=0.16, subdiv=4)
    blob("miệng", (0, -0.6, 2.6), (2.5, 1.7, 2.0), toi, seed=12, rough=0.1, subdiv=4)
    for s in (-1, 1):
        for i, q in enumerate((0.16, 0.42, 0.66, 0.9)):
            a = -math.pi / 2 + s * q
            nanh = i == 2
            rang(f"răng trên {s} {i}", (2.6 * math.cos(a), -1.2 + 1.75 * math.sin(a), 4.0), (0, -0.1, -1), 2.3 if nanh else 0.95, 0.42 if nanh else 0.3,
                 KV.BONE())
        tube(f"hàm dưới {s}", [(s * 3.3, 0.2, 5.0), (s * 3.35, -0.4, 2.6), (s * 2.7, -1.9, 0.9), (s * 1.3, -2.9, 0.45)], 0.72, cot,
             taper=[0.9, 1.0, 1.1, 1.0])
        for i, (x, y) in enumerate(((2.75, -1.9), (2.05, -2.5))):
            rang(f"răng dưới {s} {i}", (s * x, y, 1.2), (s * 0.12, -0.1, 1), 1.9 if i == 0 else 1.0, 0.36 if i == 0 else 0.28, KV.BONE())
    # dung nham trào ra
    v, f = [], []
    n = 10
    for i in range(n + 1):
        u = i / n
        y = -1.6 - 2.6 * min(1.0, u * 1.5) ** 0.8
        z = 3.0 - 0.7 * u - 2.5 * u ** 2.2
        w = 1.35 + 0.5 * u
        for k in range(5):
            x = w * (k / 2 - 1)
            v.append((x, y - 0.35 * (1 - (k / 2 - 1) ** 2), z + 0.1))
    for i in range(n):
        for k in range(4):
            a = i * 5 + k
            f.append((a, a + 1, a + 6, a + 5))
    ob = add_mesh("dòng dung nham", v, f, KV.lava(), smooth=True)
    lop = ob.data.attributes.new("core", "FLOAT", "POINT")
    for i in range(len(v)):
        lop.data[i].value = 1.0
    # khe nứt cháy trên trán
    for i, P in enumerate([[(0.2, 10.9), (-0.2, 10.0), (0.35, 9.3), (0.05, 8.5)], [(-1.5, 10.6), (-1.1, 9.9), (-1.7, 9.3)], [(1.9, 10.3), (1.4, 9.7), (1.9, 9.2)]]):
        Q = []
        for x, z in P:
            k = max(0.0, 1 - (x / 4.3) ** 2 - ((z - 8.3) / 3.5) ** 2)
            Q.append((x, 0.9 - 3.38 * math.sqrt(k), z))
        tube(f"khe nứt {i}", Q, 0.13, lua, taper=[0.5, 1.0, 1.0, 0.4][:len(Q)])
    K.night_light((0, -4.5, 3.0), (1.0, 0.38, 0.1), 1.6, 8.0)
    K.night_light((0, -4.2, 7.2), (1.0, 0.3, 0.1), 1.4, 4.5)
    K.footprint_rect(0, 1.2, 4.4, 2.6)


# ------------------------------------------------------------------ Cự Long Cốt

def so_long():
    """Đầu lâu rồng dài 9 m nằm trên cát, mõm hướng nam (đặt thì xoay): răng nhọn, gạc phân nhánh, ma trơi trong hốc mắt."""
    cot, gac, toi = COT_LONG(), GAC_LONG(), KT.SHADOW()
    blob("sọ rồng", (0, 0.7, 2.35), (2.0, 2.1, 1.65), cot, seed=3, rough=0.14, subdiv=5)
    blob("trán rồng", (0, -1.1, 2.55), (1.55, 1.7, 1.0), cot, seed=4, rough=0.14, subdiv=4)
    blob("mõm rồng", (0, -3.5, 1.95), (1.25, 2.7, 0.85), cot, seed=5, rough=0.12, subdiv=5)
    blob("mũi rồng", (0, -5.75, 2.1), (1.12, 0.85, 0.75), cot, seed=6, rough=0.14, subdiv=4)
    tube("sống mũi", [(0, -1.6, 3.35), (0, -3.4, 2.85), (0, -5.2, 2.75)], 0.28, cot, taper=[1.2, 1.0, 0.8])
    for s in (-1, 1):
        sphere(f"lỗ mũi {s}", (s * 0.62, -6.3, 2.35), 0.3, toi)
        tu = len(K.S.objs)
        blob(f"hốc mắt {s}", (0, 0, 0), (0.62, 0.95, 0.68), toi, seed=2, rough=0.1, subdiv=4)
        bien(tu, Matrix.Translation((s * 1.42, -0.95, 2.75)) @ Matrix.Rotation(-0.35, 4, "X"))
        sphere(f"ma trơi {s}", (s * 1.85, -1.1, 2.75), 0.32, MA_TROI())
        tube(f"mày {s}", [(s * 1.05, -2.3, 3.05), (s * 1.75, -1.3, 3.55), (s * 1.9, 0.0, 3.5), (s * 1.7, 1.1, 3.1)], 0.34, cot, taper=[0.6, 1.1, 1.1, 0.6])
        blob(f"gò má {s}", (s * 1.75, 0.2, 1.75), (0.75, 1.2, 0.7), cot, seed=9 + s, rough=0.18, subdiv=4)
        tube(f"hàm dưới {s}", [(s * 1.75, 1.5, 1.6), (s * 1.6, 0.4, 0.75), (s * 1.25, -2.2, 0.45), (s * 0.85, -4.8, 0.5), (s * 0.25, -5.7, 0.6)], 0.42, cot,
             taper=[1.1, 1.2, 1.0, 0.9, 0.8])
        for i in range(7):
            u = i / 6
            y = -1.7 - 4.2 * u
            x = 1.28 - 0.42 * u
            rang(f"răng trên {s} {i}", (s * x, y, 1.5), (s * 0.08, 0, -1), 1.15 if i in (2, 6) else 0.68, 0.2 if i in (2, 6) else 0.15, KV.BONE())
            if i < 6:
                rang(f"răng dưới {s} {i}", (s * (x - 0.04), y - 0.35, 0.65), (s * 0.05, 0, 1), 0.62, 0.14, KV.BONE())
        # gạc
        G = [(s * 0.95, 0.9, 3.6), (s * 1.7, 1.9, 4.9), (s * 2.7, 2.9, 5.9), (s * 3.2, 3.6, 7.3), (s * 2.9, 4.0, 8.8)]
        tube(f"gạc {s}", G, 0.4, gac, taper=[1.15, 1.0, 0.85, 0.6, 0.12])
        for i, (j, d, L) in enumerate(((1, (s * 0.9, -0.5, 0.75), 2.2), (2, (s * 1.0, 0.2, 0.35), 2.4), (3, (-s * 0.7, 0.0, 0.8), 1.7), (0, (s * 0.2, -0.9, 0.8), 1.3))):
            g, h = Vector(G[j]), Vector(d).normalized()
            tube(f"nhánh gạc {s} {i}", [tuple(g), tuple(g + h * L * 0.55 + Vector((0, 0, 0.12))), tuple(g + h * L + Vector((0, 0, 0.5)))], 0.27, gac,
                 taper=[1.0, 0.75, 0.1])
        for i in range(3):
            rang(f"gai sau {s} {i}", (s * (1.7 - 0.35 * i), 1.6 + 0.4 * i, 2.4 + 0.45 * i), (s * 0.7, 1.0, 0.35), 1.5, 0.3, cot)
    for i in range(3):                                          # cổ nối vào sống lưng của bộ xương
        blob(f"đốt cổ {i}", (0.1 * i, 3.1 + 1.2 * i, 1.35 + 0.05 * i), (0.75, 0.55, 0.65), gac if i % 2 else cot, seed=30 + i, rough=0.25, subdiv=3)
    K.night_light((0, -1.6, 2.8), (0.3, 0.75, 1.0), 1.5, 4.5)
    K.footprint_poly([(-1.9, 2.4), (-2.1, 0.0), (-1.5, -3.0), (-1.1, -6.3), (1.1, -6.3), (1.5, -3.0), (2.1, 0.0), (1.9, 2.4)])
    K.footprint_rect(0.1, 4.0, 0.6, 1.7)


# ------------------------------------------------------------------ Cửu Phẩm Liên Đài

def canh_sen(name, goc_xoay, r0, dai, rong, nghieng, cuon, mat):
    """Một cánh sen: gốc cách tâm r0, dài `dai`, ngả ra `nghieng` (0 đứng, 1 nằm), mũi cong vào `cuon`. Ba dải màu từ gốc tới mũi."""
    n, m = 10, 6
    ca, sa = math.cos(goc_xoay), math.sin(goc_xoay)
    v = []
    r, z, g = r0, 0.0, math.radians(90 - 78 * nghieng)
    for i in range(n + 1):
        u = i / n
        b = rong * 0.5 * (0.42, 0.62, 0.8, 0.93, 1.0, 1.0, 0.92, 0.77, 0.56, 0.3, 0.0)[i]
        for k in range(m + 1):
            t = 2 * k / m - 1
            lom = 0.34 * b * t * t                              # lòng cánh trũng
            x, y, zz = r - lom * math.sin(g) * 1.0, t * b, z + lom * math.cos(g)
            v.append((x * ca - y * sa, x * sa + y * ca, zz))
        r += dai / n * math.cos(g)
        z += dai / n * math.sin(g)
        g += math.radians(cuon) / n
    dai_mau = (range(0, 5), range(5, 8), range(8, n))
    for k, hang in enumerate(dai_mau):
        f = [(i * (m + 1) + j, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j + 1, (i + 1) * (m + 1) + j) for i in hang for j in range(m)]
        ob = add_mesh(f"{name} {k}", v, f, mat[k], smooth=True)
        ob.modifiers.new("dày", "SOLIDIFY").thickness = 0.05


def doa_sen(ten, co, seed=0):
    """Đoá sen nở, bán kính chừng 4,6 m khi co = 1, z = 0 là mặt nước."""
    mau = [SEN(0), SEN(1), SEN(2)]
    for vong, (so, r0, dai, rong, nghieng, cuon, z) in enumerate([(10, 0.8, 3.9, 1.9, 1.02, 34, 0.10), (9, 0.7, 3.8, 1.9, 0.76, 30, 0.35),
                                                                   (8, 0.55, 3.5, 1.7, 0.5, 26, 0.6), (6, 0.42, 3.0, 1.4, 0.27, 20, 0.8)]):
        for i in range(so):
            tu = len(K.S.objs)
            canh_sen(f"{ten} cánh {vong} {i}", TAU * (i + 0.5 * (vong % 2)) / so + 0.13, r0 * co, dai * co, rong * co, nghieng, cuon, mau)
            bien(tu, Matrix.Translation((0, 0, z * co)))
    lathe(f"{ten} đài", [(0.35 * co, 0.6 * co), (0.8 * co, 1.9 * co), (0.86 * co, 2.25 * co), (0.0, 2.35 * co)], NHUY(), n=16)
    for i in range(18):
        a = TAU * i / 18
        tube(f"{ten} nhị {i}", [(0.9 * co * math.cos(a), 0.9 * co * math.sin(a), 1.2 * co), (1.2 * co * math.cos(a), 1.2 * co * math.sin(a), 2.35 * co)], 0.06 * co,
             NHUY())


def la_sen(ten, x, y, r, seed=0):
    """Lá sen nổi: đĩa khuyết một góc, mép cong lên."""
    rnd = random.Random(seed)
    a0 = rnd.uniform(0, TAU)
    n = 22
    v = [(x, y, 0.05)]
    for vong, (k, z) in enumerate(((0.55, 0.04), (0.92, 0.07), (1.0, 0.2))):
        for i in range(n + 1):
            a = a0 + 0.22 + (TAU - 0.44) * i / n
            q = r * k * (1 + 0.03 * math.sin(5 * a + seed))
            v.append((x + q * math.cos(a), y + q * math.sin(a), z))
    f = [(0, 1 + i, 2 + i) for i in range(n)]
    for vong in range(2):
        a, b = 1 + vong * (n + 1), 1 + (vong + 1) * (n + 1)
        f += [(a + i, b + i, b + i + 1, a + i + 1) for i in range(n)]
    add_mesh(ten, v, f, LA_SEN())
    for i in range(7):
        a = a0 + 0.4 + (TAU - 0.8) * i / 6
        tube(f"{ten} gân {i}", [(x, y, 0.09), (x + r * 0.86 * math.cos(a), y + r * 0.86 * math.sin(a), 0.11)], 0.045, K.simple((0.2, 0.45, 0.14), 0.6, name="DinhGanSen"))


def lien_dai():
    """Cửu Phẩm Liên Đài: sen khổng lồ, hai đoá con, nụ, lá nổi quanh. z = 0 là mặt nước."""
    for i, (x, y, r) in enumerate([(-5.9, -1.0, 2.1), (5.6, -2.2, 1.9), (-3.9, -4.6, 1.7), (1.4, -5.8, 2.0), (6.6, 2.6, 1.6), (-6.4, 3.4, 1.8),
                                   (-1.9, 6.1, 1.7), (4.0, 5.6, 1.4), (-8.6, -2.9, 1.1), (4.7, -5.9, 1.0), (8.6, 0.2, 1.1)]):
        la_sen(f"lá sen {i}", x, y, r, i)
    doa_sen("sen lớn", 1.12)
    for i, (x, y, c) in enumerate(((-4.6, -3.9, 0.3), (6.2, -1.7, 0.36))):
        tu = len(K.S.objs)
        doa_sen(f"sen con {i}", c, i)
        bien(tu, Matrix.Translation((x, y, 0.15)))
    for i, (x, y, h) in enumerate(((-6.9, 0.3, 2.1), (3.4, -4.6, 1.7))):
        tube(f"cuống nụ {i}", [(x, y, 0), (x + 0.1, y, h * 0.6), (x + 0.05, y, h)], 0.1, LA_SEN())
        lathe(f"nụ {i}", [(0.12, h - 0.1), (0.42, h + 0.35), (0.34, h + 0.85), (0.0, h + 1.35)], SEN(1), center=(x + 0.05, y), n=10)
        lathe(f"mũi nụ {i}", [(0.27, h + 0.98), (0.0, h + 1.42)], SEN(2), center=(x + 0.05, y), n=10)
    K.night_light((0, -1.0, 2.8), (1.0, 0.72, 0.36), 2.6, 6.0)     # pixel_den.py nhận ra theo màu này
    K.night_light((0, -4.6, 1.2), (1.0, 0.45, 0.6), 1.2, 5.0)


# ------------------------------------------------------------------ hai cây khổng lồ (chỉ đổ bóng, đo cao, chặn đường)

def cay_khong_lo(look, cao, rong, goc, r_goc):
    """Model thô của cây khổng lồ: thân, cành, các khối tán. Hình thật là tranh vẽ sẵn của WorldNature.mjs."""
    (la, _), (ia, ib), vo = T.TREE_LOOKS[look]
    bark, leaf = K.bark(vo), K.leaves(ia, ib, 0.6, name=f"Inner{look.title()}")
    tube("thân", [(0, 0, -0.3), (0.3, 0, cao * 0.2), (-0.2, 0, cao * 0.42), (0.1, 0, cao * 0.6)], r_goc, bark, taper=[1.35, 1.0, 0.85, 0.6])
    for i in range(8):
        a = TAU * i / 8 + 0.2
        p = (math.cos(a) * rong * 0.36, math.sin(a) * rong * 0.26, cao * (0.62 + 0.06 * (i % 3)))
        tube(f"cành {i}", [(0, 0, cao * 0.36), (p[0] * 0.5, p[1] * 0.5, cao * 0.52), p], r_goc * 0.36, bark, taper=[1.2, 0.9, 0.4])
        blob(f"tán {i}", p, (rong * 0.2, rong * 0.16, cao * 0.13), leaf, seed=i, rough=0.25, subdiv=3)
    blob("tán giữa", (0, 0, cao * 0.82), (rong * 0.28, rong * 0.22, cao * 0.17), leaf, seed=9, rough=0.25, subdiv=3)
    for i in range(7):
        a = TAU * i / 7
        tube(f"rễ {i}", [(0, 0, 0.9), (math.cos(a) * goc * 0.55, math.sin(a) * goc * 0.5, 0.35), (math.cos(a) * goc, math.sin(a) * goc * 0.8, -0.1)], 0.42, bark,
             taper=[1.3, 0.9, 0.3])
    K.footprint_circle(0, 0, goc * 0.72, 12)


def co_thu():
    """Vạn Niên Cổ Thụ."""
    cay_khong_lo("green", 17.5, 24.0, 4.2, 1.75)
    K.night_light((0.4, -2.4, 1.6), (1.0, 0.72, 0.34), 2.0, 5.0)
    for x, z in ((-7.2, 6.4), (6.6, 6.9), (-3.6, 5.4), (9.4, 8.2)):
        K.night_light((x, -1.0, z), (1.0, 0.66, 0.3), 1.0, 3.2)


def van_hoa():
    """Vạn Hoa Thụ."""
    cay_khong_lo("cherry", 13.5, 19.0, 3.0, 1.15)
    K.night_light((0, -2.0, 4.0), (1.0, 0.62, 0.75), 1.1, 5.5)


# ------------------------------------------------------------------ đặt vào thế giới

# (vùng, tên mẫu, hàm dựng, x, y, z, xoay độ, cỡ): z None là mặt đất
CHO = [
    ("tien_phong_doanh", "Cự Kiếm", cu_kiem, -93.6, -125.0, None, 0.0, 1.0),
    ("van_yeu", "Cổ thụ vạn niên", co_thu, -194.0, 1.5, None, 0.0, 1.0),
    ("than_thao", "Vạn hoa thụ", van_hoa, -1.0, -149.5, None, 0.0, 1.0),
    ("bach_duoc", "Liên đài", lien_dai, 134.0, -126.5, 2.0, 0.0, 1.25),
    ("linh_thach", "Linh thạch mẫu", linh_thach_mau, -124.0, 82.5, None, 0.0, 1.0),
    ("huyet_thu", "Cự long cốt", so_long, 131.0, 35.4, -0.35, -62.0, 1.1),
    ("yeu_vuong", "Ma đầu", ma_dau, 134.6, 73.6, 1.3, 0.0, 1.0),
    ("yeu_vuong", "Ma đầu", ma_dau, 161.4, 73.6, 1.3, 0.0, 1.0),
]


def build(D):
    """Đặt các cảnh đỉnh; gọi sau D.nature(), trước D.walk()."""
    thu = {}
    for vung, ten, ham, x, y, z, xoay, co in CHO:
        k = thu.get(vung, 0)
        thu[vung] = k + 1
        D.place(ten, ham, x, y, z, xoay, co, oid=D.W.code_at(x, y) * D.W.ID_BLOCK + SO_DAU + k)


# ------------------------------------------------------------------ xem nhanh

def xem():
    import bpy
    import tong_mon as TM
    args = sys.argv[sys.argv.index("--") + 1:]
    can = args[1].split(",") if len(args) > 1 else None
    K.begin(False)
    m = K.simple((0.12, 0.2, 0.07), 0.9, name="Đất xem")
    ds = {ham.__name__: (ten, ham, xoay) for _, ten, ham, _, _, _, xoay, _ in CHO if not can or ham.__name__ in can}
    x = 0.0
    for k, (ten, ham, xoay) in ds.items():
        TM.place(ten, ham, x + 10, 0, 0, xoay, 1.0, occlude=False)
        x += 20.0
    box("nền", (x / 2, 0, -0.2), (x + 60, 120, 0.4), m)
    TM.setup_light()
    TM.aim_camera(0, x, -4.5, 14.0, 24)
    K.scene.cycles.use_denoising = False
    TM.render_still(os.path.abspath(args[0]), 24)


if __name__ == "__main__":
    xem()
