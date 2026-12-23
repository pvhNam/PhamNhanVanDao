"""Tiên Phong Doanh (vùng mã 1): tiền đồn của Thanh Huyền Tông ở tây nam, chỗ xuất phát của thế giới mở.

Mặt bằng theo quy_hoach.py (STRUCTURES, PADS, ROADS): doanh trại tường cọc 92 × 74 m (x −197..−105, y −137..−63) trên
nền san phẳng; bốn cổng giữa bốn mặt, cổng đông đóng vì bên ngoài là kết giới (camera thấy ô nền tông môn), đường
sang Thần Thảo Cốc ra cổng nam rồi rẽ đông xuống cầu gỗ qua Sông Vân Vụ; tám
tháp canh; Võ Đường chỉ huy và hai nhà ở phía bắc; mười lều hai bên đường lớn phía nam; ba đống lửa; linh thạch trụ ở
ngã tư giữa trại, truyền tống trận ngay phía nam (chỗ xuất hiện). Trạm Tiếp Tế ngoài cổng nam. Ngoài trại là đồng cỏ
thưa cây (the_gioi_dat.nature theo mật độ của quy_hoach), phía đông là Sông Vân Vụ.

Hàm build(D) nhận module the_gioi_dat: D.place, D.direct, D.ground, D.FLOORS... Vật quay mặt về nam (camera).
"""
import math

import kit_the_gioi as KT
import quy_hoach as Q
import tong_mon_parts as T

SPAWN = (-151.0, -110.0)            # giữa truyền tống trận
CAMP = Q._CAMP                      # x0, y0, x1, y1
GATE = 4.5                          # nửa bề rộng cổng (như quy_hoach._camp_walls)
PIECE = 4.2                         # tường cọc dài nhất một khúc (mỗi khúc một số hiệu vật che)

TOWERS = [(-197, -137), (-105, -137), (-105, -63), (-197, -63), (-159, -63), (-143, -63), (-197, -107.5),
          (-105, -92.5)]
TENTS = [(-181, -112, 0), (-173, -122, 8), (-183, -126, -6), (-167, -130, 4), (-175, -112, -4),
         (-133, -112, 4), (-123, -122, -8), (-135, -128, 6), (-117, -114, 0), (-121, -131, -4)]
FIRES = [(-167, -116.5), (-127, -118), (-143, -125)]
CRATES = [(-191, -88), (-190, -93.5), (-165, -150), (-163, -158), (-137, -150), (-136, -158), (-168, -154.5)]
BANNERS = [(-157, -67, 0), (-145, -67, 0), (-157, -133, 1), (-145, -133, 1), (-157, -106, 0), (-145, -106, 0)]
LANTERNS = [(-160, -113.5), (-142, -113.5), (-160, -92.5), (-142, -92.5)]    # bốn góc sân lát giữa trại
POSTS = [(-134, -91), (-130, -93), (-126, -91), (-121, -93), (-117, -91)]
PLAZA = (-151.0, -103.0, 7.0, 9.5)                        # sân lát quanh linh thạch: tâm, nửa rộng, nửa cao
ROADS = [[(-151, -112.5), (-151, -138)], [(-158, -100), (-199, -100)], [(-144, -100), (-107, -100)],
         [(-151, -93.5), (-151, -82.5)]]
ROAD_W = 4.0
TORCHES = [(-154.2, -121), (-147.8, -121), (-154.2, -131), (-147.8, -131), (-170, -97.2), (-170, -102.8),
           (-185, -97.2), (-185, -102.8), (-132, -97.2), (-132, -102.8), (-118, -97.2), (-118, -102.8),
           (-193.5, -95.5), (-193.5, -104.5)]
TABLES = [(-166, -111), (-127, -113), (-143, -120.5)]
TARGETS = [(-166, -87), (-170, -87), (-174, -87)]
RACKS = [(-136, -85.5), (-116, -85.5)]
CARTS = [(-189, -113, 0), (-147, -149.5, 20)]
BALES = [(-174, -152), (-136, -163)]
DRYING = [(-186, -119), (-114, -124)]

PLACES = [
    ("truyền tống trận", -151.0, -110.0),
    ("trước Võ Đường", -151.0, -88.0),
    ("ngoài cổng bắc", -151.0, -59.0),
    ("ngoài cổng tây", -201.0, -100.0),
    ("ngoài cổng nam", -151.0, -141.0),
    ("Trạm Tiếp Tế", -151.0, -152.0),
    ("bia trấn vực", -189.0, -99.0),
    ("bờ sông đông nam", -96.0, -140.0),
    ("đường ra cầu gỗ", -120.0, -141.0),
]


def palisade_line(D, a, b, yaw):
    """Tường cọc từ a tới b, chia khúc đều nhau (khúc giống nhau dùng chung mẫu)."""
    (ax, ay), (bx, by) = a, b
    L = math.hypot(bx - ax, by - ay)
    n = max(1, math.ceil(L / PIECE))
    seg = round(L / n, 1)
    for k in range(n):
        t = (k + 0.5) / n
        x, y = ax + (bx - ax) * t, ay + (by - ay) * t
        D.place(f"Tường cọc {seg:.1f}", lambda seg=seg: KT.palisade(seg, seed=7), x, y, None, yaw, 1.0)


def build(D):
    x0, y0, x1, y1 = CAMP
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    D.YARDS.append((mx, my, x1 - x0 - 2, y1 - y0 - 2, 3, 0.85))
    D.YARDS.append((-151.0, -154.0, 40, 20, 3, 0.85))
    D.CLEAR.append(D.rect(mx, my, (x1 - x0) / 2 + 3, (y1 - y0) / 2 + 3))
    D.CLEAR.append(D.rect(-151.0, -154.0, 22, 12))

    # tường cọc: mặt trong (đai ngang) quay vào trại
    for (a, b), yaw in [(((x0, y0), (mx - GATE, y0)), 0), (((mx + GATE, y0), (x1, y0)), 0),
                        (((x0, y1), (mx - GATE, y1)), 180), (((mx + GATE, y1), (x1, y1)), 180),
                        (((x0, y0), (x0, my - GATE)), -90), (((x0, my + GATE), (x0, y1)), -90),
                        (((x1, y0), (x1, my - GATE)), 90), (((x1, my + GATE), (x1, y1)), 90)]:
        palisade_line(D, a, b, yaw)
    # cổng: bắc, nam, tây mở; đông đóng (bên ngoài là kết giới)
    D.place("Cổng trại", lambda: KT.camp_gate(2 * GATE), mx, y1, None, 0, 1.0)
    D.place("Cổng trại", lambda: KT.camp_gate(2 * GATE), mx, y0, None, 0, 1.0)
    D.place("Cổng trại", lambda: KT.camp_gate(2 * GATE), x0, my, None, 90, 1.0)
    D.place("Cổng trại đóng", lambda: KT.camp_gate(2 * GATE, closed=True), x1, my, None, 90, 1.0)
    for x, y in TOWERS:
        D.place("Tháp canh", KT.watchtower, x, y, None, 0, 1.0)

    # Võ Đường chỉ huy, nhà ở
    D.place("MartialHall", D.kit("MartialHall"), mx, -78.0, None, 0, 1.8)
    D.place("DiscipleHouse", D.kit("DiscipleHouse"), -177.0, -80.0, None, 0, 1.3)
    D.place("DiscipleHouse", D.kit("DiscipleHouse"), -125.0, -80.0, None, 0, 1.3)
    D.place("Lều chỉ huy", lambda: KT.round_tent(KT.CANVAS(), KT.CANVAS_RED(), seed=1), -189.0, -72.0, None, 0, 1.0)
    D.place("Lều chỉ huy lam", lambda: KT.round_tent(KT.CANVAS(), KT.CANVAS_BLUE(), seed=2), -113.0, -72.0, None, 0, 1.0)

    # lều, lửa trại
    for k, (x, y, yaw) in enumerate(TENTS):
        v = k % 3
        D.place(f"Lều {v}", lambda v=v: KT.ridge_tent(KT.CANVAS_DARK() if v == 1 else KT.CANVAS(), seed=v), x, y, None,
                yaw, 1.0)
    for k, (x, y) in enumerate(FIRES):
        D.place(f"Lửa trại {k % 2}", lambda k=k: KT.campfire(seed=k % 2), x, y, None, 40 * k, 1.0)

    # đường lát đá từ các cổng vào sân lát giữa trại
    D.direct(lambda: KT.paved_square("sân lát giữa trại", *PLAZA, D.terrain), PLAZA[0], PLAZA[1], occlude=False)
    D.PAVED.append(D.rect(*PLAZA))
    for k, pts in enumerate(ROADS):
        D.direct(lambda k=k, pts=pts: KT.paved_path(f"đường lát {k}", pts, ROAD_W, D.terrain), pts[0][0], pts[0][1],
                 occlude=False)
        (ax, ay), (bx, by) = pts
        D.PAVED.append(D.rect((ax + bx) / 2, (ay + by) / 2, abs(bx - ax) / 2 + ROAD_W / 2, abs(by - ay) / 2 + ROAD_W / 2))

    # ngã tư giữa trại: linh thạch, truyền tống trận, cờ, đèn đá, bảng cáo thị
    D.place("Linh thạch trụ", lambda: KT.spirit_crystal(6.0), -151.0, -100.0, None, 0, 1.0)
    D.place("Bảng cáo thị", KT.notice_board, -145.5, -115.0, None, 0, 1.0)
    D.teleport(*SPAWN)
    for x, y, v in BANNERS:
        color = (0.1, 0.14, 0.26) if v == 0 else (0.4, 0.08, 0.05)
        D.place(f"Cờ trại {v}", lambda color=color, v=v: KT.war_banner(color, seed=v), x, y, None, 0, 1.0)
    for x, y in LANTERNS:
        D.place("StoneLantern", D.kit("StoneLantern"), x, y, None, 0, 1.4)
    for k, (x, y) in enumerate(POSTS):
        D.place("TrainingPost", D.kit("TrainingPost"), x, y, None, 15 * k, 1.3)
    D.place("Bia trấn vực", KT.stele, -189.0, -96.0, None, 0, 1.0)

    # sân cát luyện võ (mộc nhân ở trên), giá binh khí, bãi tập bắn, giếng, bàn ăn, đuốc, đồ phơi, xe, rơm
    D.direct(lambda: KT.sand_yard("sân cát luyện võ", -126.0, -91.0, 24.0, 8.0, D.terrain), -126.0, -91.0,
             occlude=False)
    D.PAVED.append(D.rect(-126.0, -91.0, 12.0, 4.0))
    for x, y in RACKS:
        D.place("Giá binh khí", KT.weapon_rack, x, y, None, 0, 1.0)
    for k, (x, y) in enumerate(TARGETS):
        D.place(f"Bia tập bắn {k % 2}", lambda k=k: KT.archery_target(seed=k % 2), x, y, None, 0, 1.0)
    D.place("Giếng", KT.well, -137.0, -105.5, None, 0, 1.0)
    for k, (x, y) in enumerate(TABLES):
        D.place(f"Bàn ăn {k % 2}", lambda k=k: KT.mess_table(seed=k % 2), x, y, None, 0, 1.0)
    for x, y in TORCHES:
        D.place("Đuốc trại", KT.torch_post, x, y, None, 0, 1.0)
    for k, (x, y) in enumerate(DRYING):
        D.place(f"Giá phơi {k}", lambda k=k: KT.drying_rack(seed=k), x, y, None, 0, 1.0)
    D.place("Hàng tiếp tế 0", lambda: KT.crate_pile(seed=0), -139.0, -80.0, None, 10, 1.0)

    # Trạm Tiếp Tế ngoài cổng nam
    D.place("Trạm Tiếp Tế", lambda: T.hut("Trạm", 0, 0, 0, 8.0, 4.6, seed=11), -159.0, -157.0, None, 0, 1.0)
    D.place("Kho trạm", lambda: T.hut("Kho", 0, 0, 0, 5.6, 4.0, seed=12), -142.0, -158.5, None, 0, 1.0)
    for k, (x, y) in enumerate(CRATES):
        D.place(f"Hàng tiếp tế {k % 3}", lambda k=k: KT.crate_pile(seed=k % 3), x, y, None, 25 * k, 1.0)
    D.place("Đống rơm", lambda: T.haystack("Đống rơm", 0, 0, seed=3), -171.0, -160.0, None, 0, 1.0)
    D.place("Đống củi", lambda: T.woodpile("Đống củi", 0, 0, 0, seed=4), -133.0, -155.0, None, 0, 1.0)
    for k, (x, y, yaw) in enumerate(CARTS):
        D.place(f"Xe kéo {k}", lambda k=k: KT.cart(seed=k), x, y, None, yaw, 1.0)
    for k, (x, y) in enumerate(BALES):
        D.place(f"Ụ rơm {k}", lambda k=k: KT.hay_bales(seed=k), x, y, None, 15 * k, 1.0)

    # cầu gỗ qua Sông Vân Vụ sang Thần Thảo Cốc
    b = next(b for b in Q.BRIDGES if b["a"] == (-90, -138.5))
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu gỗ sang Thần Thảo Cốc")
