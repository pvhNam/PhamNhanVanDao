"""Thần Thảo Cốc (vùng mã 3): thung lũng hoa phía nam tông môn, vùng nhập môn (Luyện Khí 1–3).

Mặt bằng theo quy_hoach.py: Đồng Linh Thảo (cánh đồng hoa trắng, lam, tím quanh (10, −138)), ruộng linh mễ (−38, −128)
chia thửa có bờ, hai vườn anh đào (the_gioi_dat.nature theo mật độ "anh_dao"), nhà tranh của người trồng thảo, Suối
Linh Thảo chảy từ nam lên bắc chia thung lũng làm hai, cầu gỗ qua suối. Đầu tây là cầu gỗ qua Sông Vân Vụ sang Tiên
Phong Doanh (dựng trong vung_tien_phong.py), đường phía nam đi sang Bách Dược Sơn.

Phần phía bắc thung lũng (y trên khoảng −115) camera nhìn thấy ô nền tông môn nên chưa đi vào được (có kết giới), nhưng
vẫn dựng đủ để nhìn từ phía nam: nhà người trồng thảo, vườn anh đào, cầu đá cổng nam.

Hàm build(D) nhận module the_gioi_dat.
"""
import math
import random

import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q
import sect_kit as K
import tong_mon_parts as T

TELEPORT = (14.3, -126.0)       # trên bãi cỏ phía đông đường, cách mép đường hơn 1 m
STELE = (-56.0, -121.0)
FIELD_ROWS = [-136.0, -131.5, -127.0, -122.5]       # tâm từng hàng thửa ruộng (thửa 11,2 × 4 m)
FIELD_COLS = [-50.0, -38.0, -26.0]
SCARECROWS = [(-44.0, -133.7), (-32.0, -124.8)]
HIVES = [(70.0, -146.0), (72.5, -147.5), (82.0, -154.0), (84.0, -151.5), (79.0, -158.0)]
ROCKS = [(-30.0, -160.0), (-48.0, -146.0), (22.0, -165.0), (58.0, -160.0), (96.0, -150.0), (-66.0, -165.0)]

PLACES = [
    ("truyền tống trận Thần Thảo Cốc", *TELEPORT),
    ("Đồng Linh Thảo", 10.0, -147.0),
    ("bờ ruộng linh mễ", -38.0, -141.0),
    ("bãi Linh Thố", -38.0, -153.0),
    ("bãi Độc Phong", 76.0, -153.0),
    ("nhà tranh phía đông", 66.0, -147.0),
    ("bên kia cầu Suối Linh Thảo", 49.0, -121.0),
    ("đầu cầu sang Tiên Phong Doanh", -62.0, -142.0),
    ("bia trấn vực Thần Thảo Cốc", -56.0, -124.5),
    ("đường sang Bách Dược Sơn", 112.0, -142.0),
]


def beehive(seed=0):
    """Tổ ong gỗ (bãi Độc Phong): chân gỗ, ba thùng chồng, nắp rộng."""
    wood = KT.PLANK()
    box_mat = K.wood((0.5, 0.36, 0.18), 0.8, name="HiveBox")
    K.box("chân tổ ong", (0, 0, 0.22), (0.62, 0.62, 0.44), wood)
    for i in range(3):
        K.box(f"thùng ong {i}", (0, 0, 0.6 + 0.31 * i), (0.56, 0.56, 0.29), box_mat, bevel=0.01)
    K.box("nắp tổ ong", (0, 0, 1.52), (0.74, 0.74, 0.07), wood)
    K.box("cửa tổ ong", (0, -0.285, 0.5), (0.2, 0.01, 0.04), KT.SHADOW())
    K.footprint_rect(0, 0, 0.36, 0.36)


def meadow(D, cx, cy, w, h, step, prob, salt, skip):
    """Khóm hoa rải theo lưới lệch trong hình chữ nhật bo góc (cx, cy, w, h); bỏ chỗ skip(x, y)."""
    count = 0
    for j in range(int(h / step)):
        for i in range(int(w / step)):
            rnd = D.cell_rnd(salt, i, j)
            x = cx - w / 2 + (i + 0.5 + rnd.uniform(-0.4, 0.4)) * step
            y = cy - h / 2 + (j + 0.5 + rnd.uniform(-0.4, 0.4)) * step
            edge = Q.rounded_box(x, y, cx, cy, w, h, min(12.0, h / 3))
            if edge > 0 or rnd.random() > prob * min(1.0, -edge / 4.0 + 0.2) or skip(x, y):
                continue
            v = rnd.randrange(4)
            cols = [[(0.92, 0.92, 0.88), (0.55, 0.66, 0.95)], [(0.8, 0.55, 0.92), (0.92, 0.92, 0.88)],
                    [(0.98, 0.82, 0.3), (0.95, 0.55, 0.25)], [(0.55, 0.66, 0.95), (0.8, 0.55, 0.92), (0.98, 0.82, 0.3)]][v]
            D.place(f"Khóm hoa {v}", lambda v=v, cols=cols: KV.flower_clump(500 + v, cols), x, y, D.terrain(x, y) - 0.02,
                    rnd.uniform(0, 360), rnd.uniform(0.9, 1.5), occlude=False, block=False)
            count += 1
    return count


def build(D):
    # Đồng Linh Thảo: hoa dày giữa đồng, thưa dần ra mép; chừa đường, trận, suối
    fx, fy, fw, fh = Q.FLOWERS
    sx, sy = TELEPORT

    def skip(x, y):
        if math.hypot(x - sx, y - sy) < 4.0 or abs(x - 10.0) < 2.2 and y > -140:
            return True
        return D.sample(D.G["land"], D.G["masks"]["water"], x, y) > 0.02

    n = meadow(D, fx, fy, fw, fh, 2.3, 0.75, 610, skip)
    # hoa dại lác đác khắp thung lũng phía nam
    n += meadow(D, 15.0, -150.0, 170.0, 50.0, 5.5, 0.22, 611, skip)
    print(f"[the_gioi] Thần Thảo Cốc: {n} khóm hoa", flush=True)

    # ruộng linh mễ: thửa lúa có bờ (mặt bằng đã san phẳng trong quy_hoach.PADS)
    for r, y in enumerate(FIELD_ROWS):
        for c, x in enumerate(FIELD_COLS):
            v = (r + c) % 2
            D.place(f"Thửa lúa {v}", lambda v=v: T.field("Thửa lúa", -5.6, -2.0, 5.6, 2.0, "x", "rice", seed=40 + v),
                    x, y, None, 0, 1.0, occlude=False)
    for k, (x, y) in enumerate(SCARECROWS):
        D.place("Bù nhìn", KV.scarecrow, x, y, None, 15 - 30 * k, 1.0)
    D.CLEAR.append(D.rect(-38.0, -129.0, 19.0, 11.0))

    # nhà người trồng thảo (phía bắc, nhìn từ xa), nhà tranh phía đông có rào, đống rơm, củi
    D.CLEAR.append(D.rect(-10.0, -102.0, 9.0, 7.0))
    D.place("Nhà người trồng thảo", lambda: T.hut("Nhà thảo", 0, 0, 0, 7.5, 5.0, seed=21), -10.0, -101.0, None, 0, 1.0)
    D.place("Đống rơm", lambda: T.haystack("Đống rơm", 0, 0, seed=23), -1.0, -104.0, None, 0, 1.0)
    D.CLEAR.append(D.rect(66.0, -140.0, 8.0, 7.0))
    D.YARDS.append((66.0, -142.0, 14.0, 11.0, 3.0, 0.6))
    D.place("Nhà tranh phía đông", lambda: T.hut("Nhà tranh", 0, 0, 0, 6.5, 4.6, seed=22), 66.0, -139.0, None, 0, 1.0)
    D.place("Đống củi", lambda: T.woodpile("Đống củi", 0, 0, 0, seed=24), 60.5, -138.5, None, 90, 1.0)
    D.place("Đống rơm", lambda: T.haystack("Đống rơm", 0, 0, seed=23), 72.5, -137.5, None, 0, 1.0)
    z = D.terrain(66.0, -142.0)
    D.direct(lambda: T.wood_fence("rào nhà tranh", z, [(59.5, -146.5), (72.5, -146.5), (72.5, -134.0)], closed=False),
             66.0, -146.5, occlude=D.GHOST)
    D.place("Giếng", KT.well, 61.0, -144.0, None, 0, 1.0)
    for k, (x, y) in enumerate(HIVES):
        D.place("Tổ ong", beehive, x, y, None, 20 * k, 1.0)
    for k, (x, y) in enumerate(ROCKS):
        D.place(f"Đá {k % 3}", lambda k=k: T.rock_cluster(70 + k % 3), x, y, None, 50 * k, 1.6, occlude=False,
                block=False)

    # truyền tống trận, bia trấn vực, đèn đá ven đường
    D.teleport(*TELEPORT)
    D.place("Bia trấn vực", KT.stele, *STELE, None, 0, 1.0)
    for x, y in ((6.5, -121.0), (13.5, -121.0)):
        D.place("StoneLantern", D.kit("StoneLantern"), x, y, None, 0, 1.3)

    # cầu: gỗ qua Suối Linh Thảo, gỗ sang Bách Dược (đi được tới cổng chuyển cảnh giữa cầu, quy_hoach.PORTALS), đá
    # cổng nam tông môn (chỉ để nhìn)
    b = next(b for b in Q.BRIDGES if b["a"] == (33, -117))
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu gỗ Suối Linh Thảo")
    b = next(b for b in Q.BRIDGES if b["a"] == (95, -86))
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu gỗ sang Bách Dược Sơn")
    b = next(b for b in Q.BRIDGES if b["a"] == (0, -75))
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu đá cổng nam", kind="da", rise=1.0, walk=False)
    rnd = random.Random(3)
    for k in range(6):
        x, y = 28 + rnd.uniform(-6, 6), -100 + rnd.uniform(-6, 6)
        D.place(f"Đá {k % 3}", lambda k=k: T.rock_cluster(70 + k % 3), x, y, None, rnd.uniform(0, 360), 1.2,
                occlude=False, block=False)
