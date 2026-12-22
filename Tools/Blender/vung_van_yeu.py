"""Vạn Yêu Lâm (vùng mã 2): rừng cổ thụ phía tây tông môn, bãi săn quái đầu tiên (Luyện Khí 2–5).

Mặt bằng theo quy_hoach.py: rừng cổ thụ dày (the_gioi_dat.nature theo mật độ "co_thu"), Phế Tích Cổ quanh (−121, 15)
với tường đổ và cột gãy, đền cổ trên nền đá hai tầng ở (−124, −30) có truyền tống trận phía nam, Rừng Sương Mù phía
tây với vài cột đá cổ, cây Thụ Yêu khổng lồ giữa bãi quái tinh anh, bia trấn vực gần ranh giới Tiên Phong Doanh.
Đường đất: từ cổng bắc doanh trại lên phế tích rồi lên mỏ; từ cổng tây tông môn (chưa mở, có kết giới) tới đền cổ.

Hàm build(D) nhận module the_gioi_dat.
"""
import random

import kit_the_gioi as KT
import quy_hoach as Q
import tong_mon_parts as T

TEMPLE = (-124.0, -30.0)
RUINS = (-121.0, 15.0)
RUBBLE = [(-136.5, -22.5, 1.0), (-111.5, -24.5, 0.8), (-131.5, -44.0, 1.0), (-131.0, 3.5, 1.1), (-110.5, 20.0, 0.9),
          (-117.0, 27.0, 0.8), (-125.0, 9.0, 0.7), (-152.0, 4.0, 0.9)]

# Thụ Yêu: lá tím sẫm ánh đỏ, vỏ đen
T.TREE_LOOKS.setdefault("yeu", (((0.09, 0.03, 0.08), (0.3, 0.07, 0.16)), ((0.03, 0.008, 0.025), (0.08, 0.02, 0.05)),
                                (0.05, 0.035, 0.035)))

PLACES = [
    ("đền cổ, tầng trên", -124.0, -31.0),
    ("truyền tống trận đền cổ", -124.0, -51.0),
    ("Phế Tích Cổ", -121.0, 15.0),
    ("bia trấn vực Vạn Yêu Lâm", -142.0, -53.0),
    ("Rừng Sương Mù", -166.0, 12.0),
    ("bãi Thanh Lang", -134.0, 36.0),
    ("bãi Độc Chu", -190.0, 25.0),
    ("bãi Thụ Yêu", -158.0, -27.0),
]


def build(D):
    cx, cy = TEMPLE
    # đền cổ: sân đất đá quanh nền, nền hai tầng, tường đổ, cột, lư hương, sư tử đá
    D.YARDS.append((cx, cy - 2, 36, 30, 6, 0.55))
    D.YARDS.append((RUINS[0], RUINS[1], 30, 22, 5, 0.45))
    D.CLEAR.append(D.rect(cx, cy - 3, 18, 15))
    D.CLEAR.append(D.rect(RUINS[0], RUINS[1], 15, 11))
    z0 = D.terrain(cx, cy)
    z1 = z0 + 1.5
    D.direct(lambda: KT.stone_platform("đền tầng dưới", cx, cy, 30, 22, 1.5, z0, 6.0, D.FLOORS, D.RAMPS), cx, cy - 11)
    D.direct(lambda: KT.stone_platform("đền tầng trên", cx, cy + 2, 18, 12, 1.5, z1, 4.0, D.FLOORS, D.RAMPS), cx,
             cy - 4)
    for k, (pts, h) in enumerate([([(-132, -33), (-132, -23), (-124, -23)], 4.0),
                                  ([(-120, -23), (-116, -23), (-116, -30)], 3.0)]):
        D.direct(lambda pts=pts, h=h, k=k: KT.ruin_wall(f"tường đền {k}", pts, h, 40 + k, D.ground), pts[1][0], pts[1][1])
    for k, (x, y, h) in enumerate([(-135, -38, 5), (-113, -38, 5), (-135, -18, 5), (-113, -18, 4), (-116, -44, 3)]):
        broken = k in (3, 4)
        D.place(f"Cột đền {k}", lambda h=h, broken=broken, k=k: KT.stone_column(h, broken, seed=50 + k), x, y, None,
                0, 1.0)
    D.place("IncenseUrn", D.kit("IncenseUrn"), cx, cy + 3.5, None, 0, 1.8)
    for sx in (-1, 1):
        D.place("GuardianLion", D.kit("GuardianLion"), cx + sx * 3.2, cy - 6.6, None, 0, 1.4)
    D.teleport(-124.0, -51.0)
    D.place("Bia trấn vực", KT.stele, -142.0, -50.0, None, 0, 1.0)
    D.place("Cổng đá đổ", KT.ruined_gate, cx, -46.0, None, 0, 1.0)
    for x, y in ((-131.0, -39.5), (-117.0, -39.5)):
        D.place("StoneLantern", D.kit("StoneLantern"), x, y, None, 0, 1.3)
    D.place("Cổ thụ đền", lambda: T.broadleaf("forest_c", 333), -143.0, -28.0, None, 35, 4.6)
    # rêu và cỏ mọc kẽ đá trên mặt nền đền
    rnd = random.Random(17)
    for k in range(26):
        x, y = cx + rnd.uniform(-14.2, 14.2), cy + rnd.uniform(-10.4, 10.4)
        if abs(x - cx) < 9.3 and -4.2 < y - cy < 8.3:
            continue                                    # tầng trên: rêu ít hơn
        D.place(f"Rêu lát {k % 3}", lambda k=k: KT.moss_patch(seed=k % 3), x, y, D.ground(x, y) + 0.035,
                rnd.uniform(0, 360), rnd.uniform(0.8, 1.5), occlude=False, block=False)
    for k in range(34):
        x, y = cx + rnd.uniform(-14.6, 14.6), cy + rnd.uniform(-10.8, 10.8)
        edge = min(14.6 - abs(x - cx), 10.8 - abs(y - cy))
        if edge > 2.5 and rnd.random() < 0.6:
            continue                                    # cỏ mọc nhiều ở mép nền
        D.place(f"Cỏ kẽ đá {k % 3}", lambda k=k: T.grass_patch(260 + k % 3, size=0.9, count=700), x, y,
                D.ground(x, y) + 0.02, rnd.uniform(0, 360), rnd.uniform(0.6, 1.0), occlude=False, block=False)
    for k in range(9):
        x, y = cx + rnd.uniform(-8.4, 8.4), cy + 2 + rnd.uniform(-5.4, 5.4)
        if abs(x - cx) < 2.5 and y - cy < 6:
            continue                                    # chừa lối giữa tới lư hương
        D.place(f"Rêu lát {k % 3}", lambda k=k: KT.moss_patch(seed=k % 3), x, y, D.ground(x, y) + 0.035,
                rnd.uniform(0, 360), rnd.uniform(0.6, 1.1), occlude=False, block=False)
    for k, (x, y, s) in enumerate(RUBBLE):
        D.place(f"Đống đá vỡ {k % 3}", lambda k=k: KT.rubble(seed=k % 3), x, y, None, 40 * k, s)

    # Phế Tích Cổ
    for k, (pts, h) in enumerate([([(-134, 6), (-134, 24), (-120, 24)], 3.0),
                                  ([(-114, 24), (-108, 24), (-108, 14)], 2.0),
                                  ([(-108, 8), (-108, 6), (-126, 6)], 1.5)]):
        D.direct(lambda pts=pts, h=h, k=k: KT.ruin_wall(f"phế tích {k}", pts, h, 60 + k, D.ground), pts[1][0],
                 pts[1][1])
    for k, (x, y, h) in enumerate([(-128, 10, 4), (-128, 18, 4), (-114, 10, 3), (-114, 18, 4), (-121, 10, 2),
                                   (-121, 18, 3), (-146, 30, 3), (-100, 30, 3)]):
        broken = h < 4
        D.place(f"Cột phế tích {k}", lambda h=h, broken=broken, k=k: KT.stone_column(h, broken, seed=70 + k), x, y,
                None, 0, 1.0)
    rnd = random.Random(5)
    for k in range(5):
        x, y = RUINS[0] + rnd.uniform(-12, 12), RUINS[1] + rnd.uniform(-8, 8)
        D.place(f"Cột đổ {k % 2}", lambda k=k: KT.fallen_column(3.2 + 0.6 * (k % 2), seed=k % 2), x, y, None,
                rnd.uniform(0, 180), 1.0, occlude=False)

    # Rừng Sương Mù: cột đá cổ giữa rừng
    for k, (x, y, h) in enumerate([(-162, 7, 4), (-156, 7, 3), (-168, -7, 3)]):
        D.place(f"Cột sương mù {k}", lambda h=h, k=k: KT.stone_column(h, h < 4, seed=90 + k), x, y, None, 0, 1.0)

    # bãi quái: khoảng trống giữa rừng; Thụ Yêu là cây cổ thụ khổng lồ
    for m in Q.MONSTERS:
        if m["name"] in ("Thanh Lang", "Độc Chu", "Thụ Yêu"):
            r = 6.0 if m["name"] != "Thụ Yêu" else 8.0
            D.CLEAR.append(D.rect(m["x"], m["y"], r, r))
    D.place("Thụ Yêu", lambda: T.broadleaf("yeu", 777), -158.0, -15.5, None, 20, 5.6)
    for k, (x, y) in enumerate([(-139, 40), (-130, 41), (-128, 31), (-186, 29), (-195, 21)]):
        D.place(f"Đá {k % 3}", lambda k=k: T.rock_cluster(70 + k % 3), x, y, None, 60 * k, 1.5, occlude=False,
                block=False)

    # cầu gỗ cổng tây tông môn (bên kia kết giới, chỉ để nhìn)
    b = next(b for b in Q.BRIDGES if b["a"] == (-92, -46))
    D.bridge(b["a"], b["b"], b["w"], "cầu gỗ cổng tây")
