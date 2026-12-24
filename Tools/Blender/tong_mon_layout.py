"""Bố cục Thanh Huyền Tông dựng lại theo ảnh mẫu (tông môn trên núi, bốn tầng).

Toạ độ Blender: x sang đông, y lên bắc, z lên cao; 1 đơn vị = 1 ô của game (nhân vật cao 1.1).
Bản đồ 2D của Unity là (x, y) này; độ cao lấy từ bản đồ độ cao mà tong_mon.py xuất ra.

Từ nam lên bắc (gần camera ra xa):
  Tầng 0  Khu Tạp Dịch Lao Động, ngoài cùng là Cổng Tạp Dịch      z = 0
  Tầng 1  Ngoại Môn: hai khu ở, Sân Luyện Võ, Khu Học Tập          z = 3.2
  Tầng 2  Nội Môn: khu ở, Sân Luyện Võ, Đình Khí Cụ, Tàng Thư Các,
          Khu Trưởng Lão, suối và cầu vòm                           z = 7.2
  Tầng 3  Sân Triệu Tập, Nhà Luyện Đan, Sảnh Chính Thánh Điện       z = 11.6
          hai đồi: Khu Chân Truyền (tây), Tháp Truyền Thừa (đông)  z = 13.6
Sau lưng là núi đá, hai thác đổ xuống khe giữa sân và hai đồi.
"""
import math

Z0, Z1, Z2, Z3, ZH = 0.0, 3.2, 7.2, 11.6, 13.6
ZHALL = 14.2                     # nền Sảnh Chính
STEP_RISE, STEP_RUN = 0.2, 0.34  # một bậc đá


def mirror(points):
    """Đối xứng một đường gấp khúc qua trục giữa (x = 0), giữ chiều đi."""
    return [(-x, y) for x, y in points]


def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def chamfer_rect(x0, y0, x1, y1, c):
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


# ------------------------------------------------------------------ địa hình

# Tầng đất: tên, mặt trên z, chân vách z, viền (ngược chiều kim đồng hồ), mặt đất, vách ("rock" | "masonry")
TIERS = [
    ("Ngoại Môn", Z1, Z0 - 0.6, [(-54, -36), (54, -36), (64, -26), (64, 30), (-64, 30), (-64, -26)], "grass", "rock"),
    ("Nội Môn", Z2, Z0 - 0.6, [(-40, -8), (40, -8), (50, 2), (50, 18), (62, 24), (62, 78), (-62, 78), (-62, 24),
                                (-50, 18), (-50, 2)], "grass", "rock"),
    ("Sân Triệu Tập", Z3, Z0 - 0.6, [(-22, 16), (22, 16), (27, 21), (27, 72.5), (-27, 72.5), (-27, 21)], "grass", "rock"),
    ("Đồi Chân Truyền", ZH, Z0 - 0.6, [(-57, 25), (-35, 25), (-31.5, 28.5), (-31.5, 75), (-60, 75), (-60, 28)],
     "grass", "rock"),
    ("Đồi Truyền Thừa", ZH, Z0 - 0.6, [(35, 25), (57, 25), (60, 28), (60, 75), (31.5, 75), (31.5, 28.5)],
     "grass", "rock"),
    ("Nền Thánh Điện", ZHALL, Z3 - 0.3, chamfer_rect(-17, 44, 17, 60, 1.2), "paving", "masonry"),
]

# Bậc thang lên tầng trên: tên, x giữa, mép trước của tầng trên (y), z dưới, z trên, bề rộng
STAIRS = [
    ("Bậc lên Ngoại Môn", 0.0, -36.0, Z0, Z1, 7.0),
    ("Bậc lên Nội Môn", 0.0, -8.0, Z1, Z2, 7.0),
    ("Bậc lên Sân Triệu Tập", 0.0, 16.0, Z2, Z3, 8.0),
    ("Bậc lên Thánh Điện", 0.0, 44.0, Z3, ZHALL, 9.0),
]

# Cầu bậc từ sân lên hai đồi, bắc qua khe thác: tên, x đầu sân, x đầu đồi, y, z sân, z đồi, bề rộng
SIDE_BRIDGES = [
    ("Cầu lên Khu Chân Truyền", -27.0, -31.5, 36.0, Z3, ZH, 3.2),
    ("Cầu lên Tháp Truyền Thừa", 27.0, 31.5, 36.0, Z3, ZH, 3.2),
]


def stair_span(stair):
    """(y đầu dưới, y đầu trên, số bậc) của một bậc thang."""
    _, _, y_top, z0, z1, _ = stair
    n = max(1, round((z1 - z0) / STEP_RISE))
    return y_top - n * STEP_RUN, y_top, n


# Mặt lát trên các tầng: tên, z, đa giác, vật liệu ("paving" | "road" | "sand" | "plaza" | "soil")
def _road(x0, x1, y0, y1):
    return rect(x0, y0, x1, y1)


SURFACES = [
    ("Đường làng Tạp Dịch", Z0, _road(-3.6, 3.6, -72.0, stair_span(STAIRS[0])[0] + 0.05), "paving"),
    ("Đường Ngoại Môn", Z1, _road(-4.2, 4.2, -36.0, stair_span(STAIRS[1])[0] + 0.05), "paving"),
    ("Đường Nội Môn", Z2, _road(-4.6, 4.6, -8.0, stair_span(STAIRS[2])[0] + 0.05), "paving"),
    ("Sân Triệu Tập", Z3, [(-21, 16.4), (21, 16.4), (25.5, 21), (25.5, 42), (-25.5, 42), (-25.5, 21)], "plaza"),
    ("Sân Luyện Võ Ngoại Môn", Z1, chamfer_rect(-35, -33, -9.5, -18.5, 1.5), "sand"),
    ("Sân Luyện Võ Nội Môn", Z2, chamfer_rect(-25, -5, -8, 9, 1.0), "paving"),
    ("Sân Khu Học Tập", Z1, rect(9.5, -33, 33, -11.5), "paving"),
    ("Sân Đình Khí Cụ", Z2, rect(8.5, -5, 22, 9), "paving"),
    ("Sân Khu ở Ngoại Môn tây", Z1, [(-53.2, -33), (-40.5, -33), (-40.5, -11.5), (-61.5, -11.5), (-61.5, -24.7)], "paving"),
    ("Sân Khu ở Ngoại Môn đông", Z1, mirror([(-53.2, -33), (-40.5, -33), (-40.5, -11.5), (-61.5, -11.5), (-61.5, -24.7)]), "paving"),
    ("Sân Khu ở Nội Môn", Z2, rect(-47.5, 3.3, -29, 17), "paving"),
    ("Sân Khu Trưởng Lão", Z2, rect(34, 6, 48.5, 21), "paving"),
    ("Đảo Thủy Tạ", Z1, chamfer_rect(25.4, -24.4, 28.6, -21.2, 0.8), "paving"),
    ("Sân Khu Chân Truyền", ZH, rect(-55, 30, -36, 52), "paving"),
    ("Sân Tháp Truyền Thừa", ZH, rect(36, 30, 55, 52), "paving"),
    # đường đất qua cổng tây, cổng đông: từ chân rừng ngoài tường vào giữa xóm Tạp Dịch
    ("Đường cổng tây", Z0, _road(-77.0, -63.0, -46.6, -43.4), "road"),
    ("Đường cổng đông", Z0, _road(63.0, 77.0, -46.6, -43.4), "road"),
]

# Bàn thái cực lát trên sân: x, y, z, bán kính
TAIJI = [
    ("Thái cực Sân Triệu Tập", 0.0, 29.0, Z3, 6.5),
    ("Thái cực Sân Luyện Võ Ngoại Môn", -22.0, -25.5, Z1, 4.6),
    ("Thái cực Sân Luyện Võ Nội Môn", -16.5, 2.0, Z2, 4.2),
]


# ------------------------------------------------------------------ tường thành

# Tường lớn: tên, z chân, cao, dày, kiểu ("battlement" lỗ châu mai | "tiled" mái ngói), đường đi.
# Chỗ suối chảy qua để trống (cửa nước), đầu tường ăn vào trụ cổng (Cổng Tạp Dịch x = ±3.4; cổng tây, cổng đông
# y = −45 ± 2.8).
WALLS = [
    ("Tường ngoài phía tây", Z0, 2.7, 1.0, "battlement", [(-64.2, -26.1), (-69, -30.9), (-69, -42.2)]),
    ("Tường ngoài phía tây nam", Z0, 2.7, 1.0, "battlement", [(-69, -47.8), (-69, -62), (-7.65, -62)]),
    ("Tường ngoài phía đông", Z0, 2.7, 1.0, "battlement", [(7.65, -62), (58.2, -62)]),
    ("Tường ngoài góc đông", Z0, 2.7, 1.0, "battlement", [(61.4, -62), (69, -62), (69, -47.8)]),
    ("Tường ngoài phía đông bắc", Z0, 2.7, 1.0, "battlement", [(69, -42.2), (69, -30.9), (64.2, -26.1)]),
    ("Tường Ngoại Môn phía tây", Z1, 2.5, 0.9, "battlement", [(-62.6, 23.4), (-62.6, -25.4), (-53.4, -34.6), (-3.4, -34.6)]),
    ("Tường Ngoại Môn phía đông", Z1, 2.5, 0.9, "battlement", [(3.4, -34.6), (36.8, -34.6)]),
    ("Tường Ngoại Môn góc đông", Z1, 2.5, 0.9, "battlement", [(40.4, -34.6), (53.4, -34.6), (62.6, -25.4), (62.6, 23.4)]),
    ("Tường Nội Môn phía tây", Z2, 2.4, 0.9, "tiled", [(-48.6, 15), (-48.6, 1.4), (-39.4, -6.6), (-3.4, -6.6)]),
    ("Tường Nội Môn phía đông", Z2, 2.4, 0.9, "tiled", [(3.4, -6.6), (26.4, -6.6)]),
    ("Tường Nội Môn góc đông", Z2, 2.4, 0.9, "tiled", [(29.6, -6.6), (39.4, -6.6), (48.6, 1.4), (48.6, 15)]),
]

# Tường rào thấp quanh các khu: tên, z, đường đi (có chừa cổng)
LOW_WALLS = [
    # cổng ở mặt trong (x = ±40.2, y −22.5): phía nam sát tường thành, chừa cổng ở đó thì không lọt người
    ("Rào Khu ở Ngoại Môn tây", Z1, [(-40.2, -21.2), (-40.2, -11.2), (-61.8, -11.2), (-61.8, -24.6), (-53.0, -33.4), (-40.2, -33.4), (-40.2, -23.8)]),
    ("Rào Khu ở Ngoại Môn đông", Z1, mirror([(-40.2, -21.2), (-40.2, -11.2), (-61.8, -11.2), (-61.8, -24.6), (-53.0, -33.4), (-40.2, -33.4), (-40.2, -23.8)])),
    ("Rào Khu ở Nội Môn", Z2, [(-36.5, 3.0), (-47.8, 3.0), (-47.8, 17.3), (-28.7, 17.3), (-28.7, 3.0), (-33.5, 3.0)]),
    ("Rào Khu Trưởng Lão", Z2, [(39.5, 5.7), (33.7, 5.7), (33.7, 21.3), (48.8, 21.3), (48.8, 5.7), (42.5, 5.7)]),
]

# Lan can đá mép các sân cao: tên, z, đường đi
BALUSTRADES = [
    ("Lan can Sân Triệu Tập tây", Z3, [(-4.3, 16.4), (-21.6, 16.4), (-26.6, 21.4), (-26.6, 33.6)]),
    ("Lan can Sân Triệu Tập tây sau", Z3, [(-26.6, 38.4), (-26.6, 64)]),
    ("Lan can Sân Triệu Tập đông", Z3, mirror([(-4.3, 16.4), (-21.6, 16.4), (-26.6, 21.4), (-26.6, 33.6)])),
    ("Lan can Sân Triệu Tập đông sau", Z3, mirror([(-26.6, 38.4), (-26.6, 64)])),
    ("Lan can Thánh Điện", ZHALL, [(-4.9, 44.3), (-15.9, 44.3), (-16.7, 45.2), (-16.7, 59), (16.7, 59), (16.7, 45.2),
                                   (15.9, 44.3), (4.9, 44.3)]),
    ("Lan can đồi Chân Truyền", ZH, [(-34.2, 25.4), (-56.6, 25.4), (-59.6, 28.4)]),
    ("Lan can đồi Truyền Thừa", ZH, mirror([(-34.2, 25.4), (-56.6, 25.4), (-59.6, 28.4)])),
]

# Cổng: tên, x, y, xoay (độ), tỉ lệ
GATES = [
    ("Cổng Tạp Dịch", 0.0, -62.0, 0, 1.0),
    ("Cổng Ngoại Môn", 0.0, -34.6, 0, 1.4),
    ("Cổng Nội Môn", 0.0, -6.6, 0, 1.4),
    # cổng nhỏ vào hai khu ở Ngoại Môn, mở ra phía trong (sân luyện võ, khu học tập); tường rào ăn vào hai trụ
    ("Cổng Khu ở Ngoại Môn tây", -40.2, -22.5, 90, 0.6),
    ("Cổng Khu ở Ngoại Môn đông", 40.2, -22.5, -90, 0.6),
    # cổng tây, cổng đông ra thế giới (đường sang Vạn Yêu Lâm, Huyết Thú Nguyên), mặt cổng quay ra ngoài
    ("Cổng tây", -69.0, -45.0, -90, 1.2),
    ("Cổng đông", 69.0, -45.0, 90, 1.2),
]

# Cổng hậu sơn: chân núi sau Sân Triệu Tập, phía đông Sảnh Chính (giữa sau lưng Sảnh Chính thì mái che mất), mặt quay về
# nam; sau cổng là bậc đá lên rừng núi (lối lên Huyền Tinh Sơn Mạch). Dựng sau vật rải (build_scatter dùng chung một
# RNG: cổng mà dựng trước thì đổi chỗ trống của vật rải mép tầng, cảnh xê dịch khắp map).
BACK_GATE = ("Cổng hậu sơn", 20.0, 70.5, 0, 1.2)
# bậc sau cổng: x giữa, y chân bậc, z chân, z đỉnh, bề rộng. Sườn núi dốc gần 1 m mỗi mét, bậc 0,59: bậc lên tới
# y ≈ 80 thì chạm sườn, đỉnh bậc như lối đi vào rừng
BACK_STAIR = ("Bậc hậu sơn", 20.0, 71.3, Z3, Z3 + 5.2, 3.0)
# lối rừng sau cổng không mọc cây: x giữa, nửa bề rộng, y0, y1
BACK_PATH = (20.0, 3.0, 71.0, 86.0)


# ------------------------------------------------------------------ nước

# Suối nông chảy trên mặt tầng: tên, đường đi (x, y), bề rộng. Mặt nước lấy theo mặt đất.
STREAMS = [
    ("Suối khe đông", [(29.2, 72.5), (29.2, 40), (29.0, 26), (28.2, 12), (27.6, 0), (28.0, -7.6)], 2.4),
    ("Suối Ngoại Môn", [(28.0, -8.8), (27.6, -14), (27.2, -17.8)], 2.2),
    ("Suối ra thác Ngoại Môn", [(31.0, -25.6), (34.5, -29.5), (37.6, -33.2), (38.6, -35.8)], 1.8),
    ("Suối Tạp Dịch", [(38.8, -36.6), (44, -42), (52, -46.5), (57, -52), (59.5, -61.4), (60.5, -70)], 2.4),
    ("Suối khe tây", [(-29.2, 72.5), (-29.2, 40), (-29.0, 27), (-29.4, 21.5)], 2.4),
]

# Hồ: tên, x, y, bán kính x, bán kính y, số cụm sen
PONDS = [
    ("Hồ Khu Học Tập", 26.5, -22.5, 6.2, 5.0, 10),
    ("Hồ khe tây", -29.5, 20.0, 2.8, 1.9, 3),
    ("Hồ Khu Trưởng Lão", 45.2, 11.0, 2.3, 1.7, 4),
    ("Ao Tạp Dịch", -50.0, -54.5, 3.4, 2.4, 5),
    ("Hồ sau Thánh Điện", 0.0, 66.6, 4.2, 1.4, 0),
]

# Thác giữa hai tầng: tên, x, y mép trên, bề rộng (đổ về nam, từ mặt tầng trên xuống mặt tầng dưới)
FALLS = [
    ("Thác Nội Môn", 28.0, -8.0, 2.2),
    ("Thác Ngoại Môn", 38.6, -36.0, 1.8),
]
# Thác từ núi sau xuống: tên, x, bề rộng, z đỉnh
MOUNTAIN_FALLS = [
    ("Thác khe đông", 29.2, 2.6, 34.0),
    ("Thác khe tây", -29.2, 2.6, 36.0),
    ("Thác sau Thánh Điện", 0.0, 3.6, 40.0),
]

# Mép chân núi (núi mọc lên ngoài các đường này): tây (x theo y), bắc (y theo x)
MOUNTAIN_WEST = [(-78, -90), (-78, -32), (-65.2, -22), (-65.2, 22), (-63.0, 26), (-63.0, 74)]
MOUNTAIN_NORTH = [(-90, 73.5), (-27.5, 73.5), (-26, 71.2), (26, 71.2), (27.5, 73.5), (90, 73.5)]

# ------------------------------------------------------------------ công trình và đồ vật

# Tài sản của kit (sect_assets.py) đặt vào cảnh: tên tài sản, x, y, xoay (độ), tỉ lệ. z lấy theo tầng.
def _houses_row(x, y, n, dx, asset="DiscipleHouse", scale=1.3):
    return [(asset, x + i * dx, y, 0, scale) for i in range(n)]


PLACEMENTS = [
    # --- Tầng 3: Sân Triệu Tập, Thánh Điện
    ("MainHall", 0.0, 52.5, 0, 1.75),
    ("GuardianLion", -6.2, 41.6, 0, 1.4), ("GuardianLion", 6.2, 41.6, 0, 1.4),
    ("IncenseUrn", -7.5, 36.5, 0, 1.6), ("IncenseUrn", 7.5, 36.5, 0, 1.6),
    ("Library", -18.5, 37.6, 0, 0.85),                   # Nhà Luyện Đan
    ("AlchemyCauldron", -17.5, 30.0, 0, 2.2),            # đỉnh luyện đan lớn trước nhà
    ("HerbShelf", -23.6, 30.5, 90, 1.25), ("HerbShelf", -23.6, 26.0, 90, 1.25), ("JadePots", -13.0, 34.0, 0, 1.3),
    ("StoneLantern", -12.0, 17.8, 0, 1.6), ("StoneLantern", 12.0, 17.8, 0, 1.6),
    ("StoneLantern", -24.0, 40.0, 0, 1.6), ("StoneLantern", 24.0, 40.0, 0, 1.6),
    ("ArtifactPavilion", 18.5, 33.5, 0, 1.0),            # gác chuông phía đông sân
    # --- Đồi Chân Truyền (tây) và Tháp Truyền Thừa (đông)
    ("Study", -44.0, 48.0, 0, 1.3), ("DiscipleHouse", -51.5, 38.0, 0, 1.3), ("DiscipleHouse", -40.0, 36.5, 0, 1.3),
    ("TeaTable", -43.0, 30.5, 0, 1.2),
    ("StoneLantern", -36.5, 29.5, 0, 1.4), ("StoneLantern", -55.5, 30.0, 0, 1.4),
    ("BambooGrove", 53.0, 50.5, 0, 1.6), ("BambooGrove", 38.5, 51.0, 0, 1.5), ("BambooGrove", 54.5, 33.0, 0, 1.4),
    ("StoneLantern", 37.0, 29.5, 0, 1.4), ("StoneLantern", 53.0, 29.5, 0, 1.4),
    # --- Tầng 2: Nội Môn
    ("MartialHall", -16.5, 12.8, 0, 1.25),               # võ đường Nội Môn sau sân
    ("TrainingPost", -23.0, -2.0, 0, 1.3), ("TrainingPost", -10.0, -2.0, 0, 1.3),
    ("TrainingPost", -23.0, 6.5, 0, 1.3), ("TrainingPost", -10.0, 6.5, 0, 1.3),
    ("Banner", -24.0, 9.6, 0, 1.2), ("Banner", -9.0, 9.6, 0, 1.2),
    ("DiscipleHouse", -43.0, 13.5, 0, 1.3), ("DiscipleHouse", -34.5, 13.5, 0, 1.3), ("DiscipleHouse", -43.5, 7.0, 0, 1.3),
    ("StoneLantern", -31.5, 5.5, 0, 1.4),
    ("ArtifactPavilion", 15.0, 6.0, 0, 1.25),            # Đình Khí Cụ
    ("StoneShelf", 9.5, -4.0, 0, 1.4), ("JadePots", 20.5, -4.0, 0, 1.4),
    ("Study", 40.5, 18.2, 0, 1.3),                       # Khu Trưởng Lão
    ("TeaTable", 37.5, 10.0, 0, 1.25),
    ("StoneLantern", 6.0, -5.5, 0, 1.4), ("StoneLantern", -6.0, -5.5, 0, 1.4),
    ("StoneLantern", 6.0, 6.5, 0, 1.4), ("StoneLantern", -6.0, 6.5, 0, 1.4),
    # --- Tầng 1: Ngoại Môn
    ("MartialHall", -22.0, -13.6, 0, 1.25),              # võ đường Ngoại Môn
    # hàng mộc nhân phía nam lùi khỏi tường thành (y −29.5): gần hơn thì chân mộc nhân khuất sau lỗ châu mai
    ("TrainingPost", -31.5, -29.5, 0, 1.3), ("TrainingPost", -28.5, -29.5, 0, 1.3), ("TrainingPost", -15.5, -29.5, 0, 1.3),
    ("TrainingPost", -12.5, -29.5, 0, 1.3), ("TrainingPost", -31.5, -20.5, 0, 1.3), ("TrainingPost", -12.5, -20.5, 0, 1.3),
    ("Library", 17.5, -14.0, 0, 1.3),                    # Khu Học Tập Ngoại Môn
    ("Study", 15.0, -27.5, 0, 1.15),
    ("StoneLantern", 6.0, -33.0, 0, 1.4), ("StoneLantern", -6.0, -33.0, 0, 1.4),
    ("StoneLantern", 6.0, -24.0, 0, 1.4), ("StoneLantern", -6.0, -24.0, 0, 1.4),
    ("StoneLantern", 6.0, -16.5, 0, 1.4), ("StoneLantern", -6.0, -16.5, 0, 1.4),
    ("DiscipleHouse", -55.5, -16.0, 0, 1.3), ("DiscipleHouse", -46.5, -16.0, 0, 1.3),
    ("DiscipleHouse", -53.5, -26.0, 0, 1.3),
    ("DiscipleHouse", 55.5, -16.0, 0, 1.3), ("DiscipleHouse", 46.5, -16.0, 0, 1.3),
    ("DiscipleHouse", 53.5, -26.0, 0, 1.3),
    ("HerbShelf", -45.5, -29.5, 0, 1.2), ("JadePots", 46.0, -29.5, 0, 1.3),
    # --- Tầng 0: Tạp Dịch
    ("PathLantern", 5.2, -58.0, 0, 1.4), ("PathLantern", -5.2, -58.0, 0, 1.4),
    ("PathLantern", 5.2, -50.0, 0, 1.4), ("PathLantern", -5.2, -50.0, 0, 1.4),
    ("PathLantern", 5.2, -43.5, 0, 1.4), ("PathLantern", -5.2, -43.5, 0, 1.4),
    ("TeaStall", -12.0, -44.5, 0, 1.2),
    ("HerbShelf", 13.0, -44.0, 0, 1.2),
]

# Lều tranh Tạp Dịch: x, y, xoay, rộng, sâu
HUTS = [
    (-58.0, -45.5, 0, 6.0, 4.4), (-45.5, -43.0, 0, 5.2, 4.0), (-32.0, -45.0, 0, 5.6, 4.0), (-20.0, -42.6, 0, 4.6, 3.6),
    (20.5, -43.0, 0, 5.0, 3.8), (33.0, -45.0, 0, 5.4, 4.0), (-60.0, -56.0, 90, 4.4, 3.6),
]
# Bánh xe nước: x, y tâm bánh (giữa dòng), hướng dòng chảy (độ), phía đặt nhà (+1 trái dòng, -1 phải dòng)
WATERMILL = (48.0, -44.25, -29.4, 1)
# Ruộng: x0, y0, x1, y1, hướng luống ("x" | "y"), cây ("rice" | "veg" | "herb")
FIELDS = [
    # Phía tây dành riêng cho Ao Tạp Dịch và lối đi quanh bờ.
    (-41, -60.5, -30, -50.5, "x", "veg"), (-27, -60.5, -17, -50.5, "y", "herb"),
    (-14, -60, -8, -49, "y", "veg"),
    (18, -60.5, 30, -50.5, "x", "rice"), (33, -60.5, 44, -52, "x", "veg"),
]
# Chuồng (hàng rào gỗ): đa giác
PENS = [
    [(44.5, -59.5), (52.5, -59.5), (52.5, -53.5), (44.5, -53.5)],
]
HAYSTACKS = [(-51.5, -48.0), (-38.5, -48.5), (-25.5, -47.5), (26.5, -48.0), (39.0, -49.5), (63.0, -38.5)]
WOODPILES = [(-63.0, -38.5), (-15.75, -40.3), (14.0, -38.5), (64.0, -48.0)]

# Tháp: tên, x, y, số tầng, tỉ lệ
PAGODAS = [
    ("Tháp Truyền Thừa", 45.0, 41.0, 9, 1.0),
    ("Tàng Thư Các", 37.5, -1.5, 7, 0.85),
    ("Thủy Tạ Khu Học Tập", 27.0, -22.8, 3, 0.5),    # tháp nhỏ giữa hồ
]

# Cầu vòm đá: tên, x, y, hướng mặt cầu (độ), dài, rộng, độ vồng
ARCH_BRIDGES = [
    ("Cầu vòm suối đông nam", 27.75, 2.5, 0, 5.2, 2.6, 0.7),
    ("Cầu vòm suối đông bắc", 28.6, 19.0, 0, 5.2, 2.6, 0.7),
    ("Cầu đá suối Tạp Dịch", 54.5, -49.3, 42, 5.2, 2.6, 0.6),
]
# Cầu ván: tên, x, y, hướng (độ), dài, rộng
PLANK_BRIDGES = [
    ("Cầu ván suối Ngoại Môn", 27.6, -12.5, 0, 4.2, 2.0),
    ("Cầu ván Thủy Tạ", 22.9, -22.8, 0, 5.2, 1.5),
]
# Bánh xe nước Đình Khí Cụ (cùng kiểu WATERMILL) và xưởng cạnh nó
WATERWHEEL_KHI_CU = (27.95, 7.5, -93.0, -1)

# Cây: loại, x, y, tỉ lệ, hạt giống. Loại: pine | cherry | maple | green | willow
TREES = [
    # Sân Triệu Tập và đồi
    ("pine", -24.0, 46.0, 2.2, 1), ("pine", 24.0, 47.0, 2.3, 2), ("cherry", -21.0, 20.0, 1.7, 3),
    ("cherry", 21.0, 20.0, 1.7, 4), ("pine", -57.0, 44.0, 2.4, 5), ("pine", -34.5, 53.5, 2.2, 6),
    ("cherry", -50.0, 30.0, 1.8, 7), ("pine", 57.5, 40.0, 2.4, 8), ("cherry", 35.0, 38.0, 1.6, 9),
    # Nội Môn
    ("cherry", -30.5, 8.0, 1.8, 10), ("cherry", -45.5, 8.0, 1.6, 11), ("green", -27.0, -4.0, 1.9, 12),
    ("cherry", 30.5, 19.5, 1.7, 13), ("green", 22.5, 15.0, 1.9, 14), ("pine", 47.0, 2.5, 2.1, 15),
    ("cherry", 9.0, 12.5, 1.6, 16), ("green", -9.0, 13.0, 1.8, 17), ("maple", 49.0, -4.0, 1.8, 18),
    # Ngoại Môn
    ("cherry", 33.5, -14.0, 1.8, 19), ("cherry", 20.0, -32.0, 1.6, 20), ("green", 32.0, -31.5, 1.8, 21),
    ("cherry", -37.5, -13.5, 1.8, 22), ("green", -8.5, -12.5, 1.7, 23), ("cherry", -36.5, -31.0, 1.6, 24),
    ("pine", -63.0, 10.0, 2.3, 25), ("pine", 63.0, 10.0, 2.3, 26), ("green", -51.0, -21.0, 1.6, 27),
    ("green", 51.0, -21.0, 1.6, 28), ("maple", 37.5, -24.0, 1.7, 29),
    ("pine", -58.0, 0.0, 2.2, 39), ("cherry", -54.0, 9.0, 1.7, 40), ("green", -58.5, 19.0, 2.0, 41),
    ("pine", 58.0, 0.0, 2.2, 42), ("cherry", 54.0, 9.0, 1.7, 43), ("green", 58.5, 19.0, 2.0, 44),
    ("maple", -40.0, 21.5, 1.7, 45), ("green", 40.0, 23.5, 1.8, 46),
    # Tạp Dịch
    ("green", -66.0, -55.0, 2.0, 30), ("green", -37.0, -40.0, 1.9, 31), ("maple", -8.5, -45.0, 1.7, 32),
    ("green", 9.0, -45.0, 1.8, 33), ("willow", 41.5, -39.0, 2.0, 34), ("green", 62.0, -56.0, 2.0, 35),
    ("cherry", -26.0, -40.0, 1.6, 36), ("green", 27.0, -40.0, 1.8, 37), ("willow", 58.0, -40.5, 1.9, 38),
]

# ------------------------------------------------------------------ cho Unity

# Truyền tống trận (phím số đi theo thứ tự này): tên, x, y
ARRAYS = [
    ("Cổng Tạp Dịch", 11.0, -55.0),
    ("Ngoại Môn", 10.0, -28.5),       # lùi vào trong sân: sát tường thành nam thì tường che mất người đứng trên trận
    ("Nội Môn", 12.0, 0.5),
    ("Sân Triệu Tập", -11.0, 21.5),
    ("Khu Chân Truyền", -46.0, 41.5),
    ("Tháp Truyền Thừa", 44.0, 33.0),
]

# Cờ phướn hai bên đường chính: x, y
BANNERS = [(-5.6, -38.0), (5.6, -38.0), (-5.4, -11.0), (5.4, -11.0), (-6.0, 12.0), (6.0, 12.0),
           (-5.8, 38.0), (5.8, 38.0)]

# Khói: x, y, độ cao miệng khói (trên mặt đất)
SMOKE = [(-7.5, 36.5, 2.4), (7.5, 36.5, 2.4), (-17.5, 30.0, 5.2)]

# Đom đóm: x0, y0, x1, y1
FIREFLIES = [(-68, -60, -44, -46), (30, -60, 66, -40), (-34, -6, -26, 22), (24, -20, 34, -12), (30, 24, 34, 60),
             (-34, 24, -30, 60), (36, 30, 58, 54)]

# Khu vực cho bản đồ: tên, x0, y0, x1, y1
DISTRICTS = [
    ("Khu Tạp Dịch Lao Động", -70, -66, 70, -37),
    ("Khu ở Ngoại Môn", -64, -35, -39, -9), ("Sân Luyện Võ Ngoại Môn", -37, -35, -9, -9),
    ("Khu Học Tập Ngoại Môn", 9, -35, 37, -9), ("Khu ở Ngoại Môn", 39, -35, 64, -9),
    ("Khu ở Nội Môn", -50, -7, -28, 18), ("Sân Luyện Võ Nội Môn", -27, -7, -6, 16),
    ("Đình Khí Cụ", 7, -7, 26, 14), ("Tàng Thư Các", 27, -7, 36, 8), ("Khu Trưởng Lão", 33, 4, 50, 24),
    ("Sân Triệu Tập", -26, 16, 26, 43), ("Nhà Luyện Đan", -26, 21, -12, 40),
    ("Sảnh Chính Thánh Điện", -17, 43, 17, 61), ("Khu Chân Truyền", -60, 25, -31, 56),
    ("Tháp Truyền Thừa", 31, 25, 60, 56),
]

SPAWN = (0.0, -57.0)

# Vùng render nền cho Unity (đơn vị màn hình: u = x, v = 0.5 y + 0.866 z)
VIEW_U = (-78.0, 78.0)
VIEW_V = (-38.0, 62.0)
# Vùng xuất bản đồ độ cao và va chạm (toạ độ mặt bằng)
DATA_X = (-74.0, 74.0)
DATA_Y = (-72.0, 74.0)      # tới chân núi sau Sân Triệu Tập (cổng hậu sơn)
DATA_CELL = 0.25


def point_in_poly(x, y, poly):
    inside = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[i - 1]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            inside = not inside
    return inside


def ground_z(x, y):
    """Mặt đất (không tính nhà cửa) tại một điểm của mặt bằng."""
    z = Z0
    for _, top, _, outline, _, _ in TIERS:
        if top > z and point_in_poly(x, y, outline):
            z = top
    return z
