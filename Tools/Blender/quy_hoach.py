"""Quy hoạch thế giới mở, bản dựng thô để duyệt bố cục (KE_HOACH_THE_GIOI.md, mục 4).

Thanh Huyền Tông nằm giữa, tám vùng bao quanh, giữ hướng như ảnh ý tưởng "Bản đồ thế giới – Khu vực thử thách tu
tiên": Linh Thạch Khoáng Động ở tây bắc, Huyền Tinh Sơn Mạch phía bắc (sau núi tông môn), Yêu Vương Điện đông bắc,
Huyết Thú Nguyên phía đông, Bách Dược Sơn đông nam, Thần Thảo Cốc phía nam, Tiên Phong Doanh tây nam. Vạn Yêu Lâm
(giữa ảnh ý tưởng) dời sang phía tây để nhường chỗ cho tông môn.

Tông môn có bốn cửa ra: cổng nam qua cầu đá sang Thần Thảo Cốc, cổng tây qua cầu gỗ sang Vạn Yêu Lâm, cổng đông qua
cầu đá sang Huyết Thú Nguyên, cổng hậu sơn lên Huyền Tinh Sơn Mạch (cả bốn đã có trong tong_mon_layout). Tới giai đoạn
5, dải đất quanh tông môn là kết giới (Hộ Sơn Đại Trận), mỗi cửa nối với một trận môn trên mép kết giới (PORTALS).

ban_do.py dựng cảnh thô từ tệp này và render ảnh nhìn thẳng từ trên xuống:

    blender -b --factory-startup -P Tools/Blender/ban_do.py -- all <thư mục ra>

Tệp chỉ có dữ liệu và hàm numpy, không cần bpy. Cảnh thật của thế giới (the_gioi.py, the_gioi_dat.py và bố cục từng
vùng vung_<...>.py) dùng lại height(), paint(), tree_density() và các danh sách ở đây, nên sửa bố cục thì sửa ở đây.

Toạ độ mặt bằng (m): x hướng đông, y hướng bắc, cùng gốc với tông môn (tông môn nằm trong x −74..74, y −72..66).
"""
import math

import numpy as np

X0, X1, Y0, Y1 = -230.0, 210.0, -180.0, 190.0  # ranh giới thế giới; ngoài là núi bao quanh
SECT = (-74.0, -72.0, 74.0, 66.0)             # mặt bằng tông môn (đã có), không thuộc vùng nào
WATER = -0.6                                   # mặt nước sông chính

# Cửa ra của tông môn: tên, chỗ trên mép tông môn, đã có hay phải làm thêm, chỗ ghi tên trên ảnh
SECT_EXITS = [
    dict(name="Cổng nam", x=0.0, y=-72.0, new=False, label=(30.0, -77.0)),
    dict(name="Cổng tây", x=-74.0, y=-45.0, new=False, label=(-74.0, -34.0)),
    dict(name="Cổng đông", x=74.0, y=-45.0, new=False, label=(74.0, -34.0)),
    dict(name="Hậu sơn", x=20.0, y=70.5, new=False, label=(30.0, 76.0)),
]

# ------------------------------------------------------------------ vùng
# poly: ranh giới mặt bằng (theo sông, sườn núi, mép tông môn). label: chỗ đặt tên vùng trên ảnh toàn cảnh.
# info: các dòng in trên ảnh của vùng, lấy từ bảng mục 4 của kế hoạch.
REGIONS = [
    dict(id="tien_phong_doanh", name="Tiên Phong Doanh", role="Trại an toàn, điểm xuất phát", label=(-196, -170),
         poly=[(-230, -180), (-87, -180), (-84, -158), (-76, -130), (-80, -105), (-78, -80), (-74, -72), (-74, -62),
               (-86, -56), (-110, -52), (-140, -55), (-170, -50), (-200, -54), (-230, -50)],
         info=["Doanh trại tường gỗ, tháp canh, lều, lửa trại, Trạm Tiếp Tế",
               "Không có quái. Hồi khí huyết. NPC giao việc, bán đồ",
               "Truyền tống trận về tông môn. Cảnh giới: mọi cảnh giới"]),
    dict(id="linh_thach", name="Linh Thạch Khoáng Động", role="Khu mỏ linh thạch", label=(-150, 178),
         poly=[(-230, 56), (-200, 50), (-170, 56), (-140, 54), (-110, 48), (-92, 50), (-74, 54), (-74, 66), (-70, 84),
               (-76, 100), (-64, 128), (-72, 160), (-68, 190), (-230, 190)],
         info=["Núi đá xám, đường ray, Bãi Khai Thác, tinh thạch xanh",
               "Hầm tối, tinh thạch là nguồn sáng. Hầm Mỏ Cổ là bí cảnh riêng",
               "Quái: Thạch Khôi, Tinh Thử, Huyết Bức. Luyện Khí 5–8"]),
    dict(id="huyen_tinh", name="Huyền Tinh Sơn Mạch", role="Núi tuyết, tinh thể tím", label=(-28, 176),
         poly=[(-74, 66), (74, 66), (82, 80), (74, 108), (88, 138), (80, 170), (84, 190), (-68, 190), (-72, 160),
               (-64, 128), (-76, 100), (-70, 84)],
         info=["Núi tuyết, tinh thể tím, Thác Vân Vụ, Đỉnh Linh Phong",
               "Gió lạnh trên đỉnh hút linh lực. Có vực phải ngự kiếm qua",
               "Quái: Tuyết Viên, Phong Ưng, Băng Linh. Luyện Khí 7–9"]),
    dict(id="yeu_vuong", name="Yêu Vương Điện", role="Vùng trùm", label=(150, 176),
         poly=[(74, 66), (90, 72), (128, 67), (156, 66), (184, 69), (210, 71), (210, 190), (84, 190), (80, 170),
               (88, 138), (74, 108), (82, 80)],
         info=["Núi Lửa Ma Thần, Vực Dung Nham, thành quỷ",
               "Dung nham chặn đường và đốt. Kết giới chỉ mở cho Trúc Cơ",
               "Quái: Hoả Yêu, Ma Binh, trùm Yêu Vương. Cảnh giới: Trúc Cơ"]),
    dict(id="van_yeu", name="Vạn Yêu Lâm", role="Rừng săn quái chính", label=(-192, -40),
         poly=[(-230, -50), (-200, -54), (-170, -50), (-140, -55), (-110, -52), (-86, -56), (-74, -62), (-74, 54),
               (-92, 50), (-110, 48), (-140, 54), (-170, 56), (-200, 50), (-230, 56)],
         info=["Rừng cổ thụ, Phế Tích Cổ, Rừng Sương Mù",
               "Sương mù che tầm nhìn và bản đồ nhỏ. Quái phục kích",
               "Quái: Thanh Lang, Độc Chu, Thụ Yêu (tinh anh). Luyện Khí 2–5"]),
    dict(id="huyet_thu", name="Huyết Thú Nguyên", role="Hoang mạc đá đỏ", label=(162, 48),
         poly=[(74, 66), (74, -72), (95, -55), (110, -60), (150, -58), (180, -62), (210, -60), (210, 71), (184, 69),
               (156, 66), (128, 67), (90, 72)],
         info=["Hẻm đá đỏ, xương thú khổng lồ, Sa Nguyên",
               "Ban đêm quái mạnh hơn",
               "Quái: Sa Hạt, Cốt Lang, Huyết Thú (tinh anh). Luyện Khí 8 – Trúc Cơ 1"]),
    dict(id="than_thao", name="Thần Thảo Cốc", role="Vùng nhập môn", label=(10, -158),
         poly=[(-74, -72), (74, -72), (95, -55), (98, -62), (105, -80), (115, -100), (118, -140), (112, -180),
               (-87, -180), (-84, -158), (-76, -130), (-80, -105), (-78, -80)],
         info=["Thung lũng hoa, Đồng Linh Thảo, ruộng, suối, cầu gỗ",
               "Dễ: quái hiền, nhiều điểm hái linh thảo",
               "Quái: Linh Thố, Độc Phong. Luyện Khí 1–3"]),
    dict(id="bach_duoc", name="Bách Dược Sơn", role="Đồi dược liệu", label=(154, -174),
         poly=[(95, -55), (110, -60), (150, -58), (180, -62), (210, -60), (210, -180), (112, -180), (118, -140),
               (115, -100), (105, -80), (98, -62)],
         info=["Ruộng bậc thang, nấm khổng lồ, Hồ Linh Dược, thác",
               "Bào tử nấm: đứng trong vùng bào tử thì mất máu",
               "Quái: Nấm Yêu, Dược Xà, Hồ Quy (tinh anh). Luyện Khí 4–7"]),
]


def region(rid):
    return next(r for r in REGIONS if r["id"] == rid)


# ------------------------------------------------------------------ nước, đường, cầu
# Sông: mức nước theo từng điểm; lòng sông khoét sâu 1 m dưới mức nước, bờ dốc slope.
# Sông Vân Vụ từ chân Thác Vân Vụ chảy vòng phía đông rồi phía nam tông môn, ra khỏi thế giới ở mép nam.
RIVERS = [
    dict(name="Sông Vân Vụ", half=6.0, slope=0.4, carve=True,
         pts=[(48, 84), (70, 88), (90, 76), (96, 58), (102, 34), (109, 6), (105, -28), (98, -50), (90, -74), (66, -84),
              (30, -85), (0, -84), (-30, -83), (-58, -84), (-74, -90), (-80, -105), (-76, -130), (-83, -158),
              (-90, -196)],
         levels=[0.0] + [WATER] * 18),
    dict(name="Suối Khoáng", half=4.0, slope=0.5, carve=True,
         pts=[(-106, 70), (-100, 52), (-88, 30), (-83, 0), (-83, -30), (-82, -50), (-79, -70), (-76, -86)],
         levels=[6.5, 4.0, 2.5, 1.5, 0.8, 0.3, WATER, WATER]),
    # wall: kè đá một bờ (bên +1: bờ trái theo chiều nước chảy, s: đoạn dọc dòng chảy, mét) chỗ đất bờ thấp hơn mặt
    # nước (mặt nước nổi lơ lửng, thấy bóng đen dưới mép); the_gioi_dat.water_walls dựng
    dict(name="Suối Dược", half=3.5, slope=0.6, carve=True,
         pts=[(124, -117), (115, -100), (105, -80), (98, -62), (96, -54)], levels=[2.0, 1.2, 0.3, WATER, WATER],
         wall=dict(side=1, s=(-0.5, 28.5))),
    dict(name="Suối Linh Thảo", half=2.5, slope=0.6, carve=True,
         pts=[(44, -176), (41, -145), (36, -112), (32, -86)], levels=[1.8, 0.9, 0.2, WATER]),
    # Suối trên núi: chỉ tô, không khoét (đổ xuống bậc thì thành thác)
    dict(name="Suối Vân Vụ", half=2.2, slope=0.0, carve=False,
         pts=[(26, 134), (32, 118), (39, 104), (44, 94), (48, 84)], levels=None),
    # Suối đá (brook, xem brook_course): mạch nước trên đỉnh đồi, chảy xuống hồ thành từng bậc vũng nước và thác ngắn.
    # half, depth: nửa rộng lòng suối, đáy sâu dưới mặt nước; spring: bán kính vũng mạch nước ở đầu suối; pool: dài mỗi
    # vũng (m, ngẫu nhiên trong khoảng); floor: mặt hồ nơi suối đổ vào. pts là các điểm uốn, đường suối nắn mịn qua đó.
    dict(name="Suối thác Bách Dược", half=1.1, depth=0.45, carve=True, levels=None,
         brook=dict(spring=2.4, pool=(2.2, 3.6), floor=2.0, seed=5),
         pts=[(188, -112.5), (182, -114), (176, -115.5), (171, -117.5), (166, -118.8), (162, -119.8), (159.3, -120.6),
              (156, -122.5), (152, -125.5), (148, -127.2), (144.5, -127.8)]),
]
# Hồ: đĩa nước rộng tới r + 7 m, đất bờ cao hơn mặt nước che phần thừa. wall: hồ đắp nổi, bờ tây và nam thấp hơn mặt
# nước nên có tường đá bán kính r (mét, mặt trong); the_gioi_dat.lake_rim tính tường ở góc nào.
LAKES = [dict(name="Hồ Linh Dược", x=134.0, y=-128.0, r=15.0, level=2.0, wall=dict(r=17.0))]
FALLS = [(45.0, 91.0, "Thác Vân Vụ")]   # chỗ thác đổ (tô bọt trắng); thác của suối đá tự tính (brook_course)

# Dung nham: vực có lòng dung nham, các dòng chảy trên sườn núi lửa, miệng núi lửa
# Vực nông (đáy dưới mặt đất khoảng 4 m): sâu hơn thì vách phía nam che mất lòng dung nham (camera chúc 30°)
LAVA_CHASM = dict(pts=[(106, 70), (128, 67), (156, 66), (184, 69), (216, 72)], level=1.5, half=6.0)
LAVA_FLOWS = [[(140, 129), (131, 132), (121, 130), (112, 126), (105, 117), (103, 104), (104, 90), (106, 74)],
              [(160, 128), (170, 132), (181, 130), (191, 124), (197, 113), (200, 98), (202, 84), (204, 73)],
              [(146, 138), (138, 146), (128, 152), (118, 158)]]
VOLCANO = dict(x=150.0, y=130.0, r=60.0, h=44.0, crater=10.0, lava=6.0)

# Đường: w bề rộng (m); kiểu: dat (đất), da (đá), cat (cát), ray (đất có đường ray)
ROADS = [
    # Tiên Phong Doanh: đường giữa doanh trại; trạm → cổng bắc doanh trại; ngoài cổng nam rẽ đông xuống cầu gỗ sang
    # Thần Thảo Cốc. Cầu nằm ở y −139 (không phải −108 như bản đầu): đầu cầu phía đông ở y −110, cả cổng đông doanh
    # trại, đều nằm trong vùng camera thấy ô nền tông môn, nên cổng đông vẫn đóng.
    dict(kind="dat", w=3.5, pts=[(-183, -100), (-119, -100)]),
    dict(kind="dat", w=3.0, pts=[(-151, -141), (-124, -142), (-104, -141), (-90, -138.5)]),
    dict(kind="dat", w=3.5, pts=[(-151, -160), (-151, -63)]),
    # Vạn Yêu Lâm: cổng bắc doanh trại → Phế Tích Cổ → lên mỏ; cổng tây tông môn → đền cổ; vào Rừng Sương Mù
    dict(kind="dat", w=3.0, pts=[(-151, -63), (-146, -48), (-141, -30), (-137, -12), (-128, 2), (-121, 15),
                                 (-117, 30), (-116, 40), (-118, 58), (-124, 72)]),
    dict(kind="dat", w=3.0, pts=[(-74, -45), (-92, -46), (-106, -46), (-124, -45), (-143, -40)]),
    dict(kind="dat", w=2.6, pts=[(-137, -12), (-154, -4), (-172, 2), (-188, -4)]),
    # Linh Thạch: đường ray trong mỏ; đèo sang Huyền Tinh
    dict(kind="ray", w=3.0, pts=[(-122, 80), (-148, 106), (-174, 132), (-180, 139)]),
    dict(kind="ray", w=2.6, pts=[(-130, 80), (-168, 84), (-188, 86)]),
    dict(kind="da", w=2.6, pts=[(-148, 106), (-112, 122), (-80, 122), (-50, 108), (-22, 98), (-6, 98)]),
    # Huyền Tinh: đường hậu sơn từ sau Sảnh Chính lên núi
    dict(kind="da", w=2.6, pts=[(0, 66), (-12, 80), (-6, 98), (2, 112), (9, 128)]),
    # Thần Thảo Cốc: cổng nam tông môn → cầu đá; đường ngang thung lũng; đường phía nam sang Bách Dược
    dict(kind="da", w=3.5, pts=[(0, -72), (0, -93), (4, -102), (10, -112)]),
    dict(kind="dat", w=3.0, pts=[(-67, -140.5), (-48, -132), (-30, -124), (-8, -120), (10, -112), (40, -118), (70, -104),
                                 (94, -86), (118, -88)]),
    dict(kind="dat", w=2.6, pts=[(10, -112), (10, -138)]),
    # đoạn cuối vòng qua phía tây góc bờ ruộng bậc thang cạnh nhà dược nông rồi đi trên bậc ruộng 10,4 m tới đầu trên
    # bậc đá của đường Dược Các: không còn bậc đá đổ về bắc (bậc nhô lên che nhân vật), mặt đường san mịn (GRADES)
    dict(kind="dat", w=2.6, pts=[(45, -119), (64, -132), (90, -137), (112, -142), (130, -150), (150, -142), (160, -124),
                                 (156, -104), (152.2, -100.3), (152.4, -94), (154.5, -90.6)]),
    # Bách Dược: lên Dược Các, ra hồ, đèo sang Huyết Thú
    dict(kind="dat", w=3.0, pts=[(118, -88), (140, -92), (160, -90), (176, -92)]),
    dict(kind="dat", w=2.6, pts=[(140, -92), (136, -110)]),
    dict(kind="dat", w=3.0, pts=[(160, -90), (166, -80), (174, -70), (180, -60), (179, -50), (178, -40), (168, -30)]),
    # Huyết Thú: cổng đông tông môn → cầu đá → Sa Nguyên; vòng qua Hẻm Núi Cốt Thú; lên cầu kết giới
    dict(kind="cat", w=3.0, pts=[(74, -45), (88, -44), (112, -42), (130, -28), (168, -30)]),
    dict(kind="cat", w=3.0, pts=[(130, -28), (124, -10), (120, 8), (124, 22), (132, 28), (156, 22), (178, 8),
                                 (180, -10), (168, -30)]),
    dict(kind="cat", w=3.0, pts=[(152, 24), (149, 46), (148, 58)]),
    dict(kind="da", w=3.5, pts=[(148, 76), (148, 96)]),
]

# Vùng có bờ bậc nhảy qua được (StepJump.cs): the_gioi.py xuất thêm <vùng>_Bank.bytes, pixel_canh.py vẽ sườn bậc thành
# vách đá có mép cỏ. Vùng không ghi ở đây thì sườn dốc chỉ chặn đường như cũ.
STEP_REGIONS = ("van_yeu", "bach_duoc", "linh_thach", "huyen_tinh", "huyet_thu", "yeu_vuong")

# Lối mòn chỉ vẽ lên mặt đất (cảnh pixel và bản đồ M): không san đất, không dọn cây, không đổi va chạm hay số hiệu vật
# che, nên thêm một lối chỉ phải vẽ lại vài ô bằng pixel_canh.py. Điểm uốn phải nằm trên chỗ đi được.
TRAILS = [
    # Huyết Thú Nguyên: bến sông (trận môn Đông Bắc) → truyền tống trận thứ hai → chân cầu đá sang Yêu Vương Điện
    dict(w=3.0, pts=[(105.5, 50.5), (114, 50.9), (122, 51.9), (129.5, 52.5), (134.5, 52.8), (140, 54.0), (144, 55.2),
                     (148.5, 55.0)]),
]


def trail_cover(x, y):
    """Độ phủ 0..1 của các lối mòn (TRAILS) tại những điểm mặt bằng x, y; mép mềm 0,5 m."""
    r = np.zeros(np.broadcast(x, y).shape)
    for t in TRAILS:
        for (ax, ay), (bx, by) in zip(t["pts"], t["pts"][1:]):
            dx, dy = bx - ax, by - ay
            k = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1)
            r = np.maximum(r, np.clip(.5 + (t["w"] / 2 - np.hypot(x - ax - k * dx, y - ay - k * dy)) / .5, 0, 1))
    return r


# Cầu: a → b qua sông; go (gỗ) hoặc da (đá). Lội: bãi đá qua sông.
BRIDGES = [
    dict(a=(-92, -46), b=(-74, -45), w=3.5, kind="go", note="cầu gỗ cổng tây"),
    dict(a=(0, -75), b=(0, -93), w=4.0, kind="da", note="cầu đá cổng nam"),
    dict(a=(88, -44), b=(112, -42), w=4.0, kind="da", note="cầu đá cổng đông"),
    dict(a=(-90, -138.5), b=(-67, -140.5), w=3.5, kind="go", note="cầu gỗ"),
    dict(a=(33, -117), b=(45, -119), w=3.0, kind="go", note="cầu gỗ"),
    # đầu đông trên bờ khô: mặt cầu cao hơn mặt Suối Dược (0,75 m chỗ này), không chìm
    dict(a=(95, -86), b=(115.6, -88.3), w=3.5, kind="go", note="cầu gỗ"),
    dict(a=(148, 57), b=(148, 77), w=4.0, kind="da", note="cầu đá, kết giới"),
    dict(a=(159.8, -123.1), b=(158.8, -118.0), w=3.0, kind="go", note="cầu gỗ qua suối thác Bách Dược"),
]
FORDS = []

# Trận môn của Hộ Sơn Đại Trận (CongChuyenCanh.cs). Dải đất quanh tông môn mà camera thấy ô nền tông môn (thế giới chưa
# dựng chung với tông môn, giai đoạn 5) là kết giới của tông môn: cột trấn giới dựng ở mép, không đi vào được. Mỗi
# đường, cầu đi vào kết giới có một trận môn: bước vào khung `rect` (x0, y0, x1, y1), đang đi về phía kết giới, thì
# sang cổng `to` (scene, mã cổng) của tông môn. Ghép một đối một: mỗi trận môn có một cổng, một nhánh đường riêng phía
# tông môn (CongChuyenCanh.SectGates), đi ra nhánh nào thì đứng ở `arrive` của trận môn đó. Khung phải phủ mép chỗ đi
# được; arrive nằm trên chỗ tới được, ngoài khung, về phía người chơi đi tới (hướng từ arrive tới giữa khung là hướng
# bước vào, trừ khi khai báo `into`). clear=True: không đặt cột trấn giới trong khung (nới `WARD_CLEAR` m), đổi thì phải
# render lại ô ở đó. Cổng phía tông môn khai báo trong CongChuyenCanh.cs.
# Chỗ tới đặt trên đường, cách khung chừng 3 m: thấy ngay trận môn vừa ra, đi nhầm thì quay lại mất một hai bước (người
# chơi chọn 24/12/2026; trước đó cách 7–21 m, thấy xa quá). Dời chỗ tới thì vẽ lại các ô quanh đó (pixel_canh.cho_giu
# không để cây che chỗ này).
PORTALS = [
    dict(id="tran_mon_tay", title="Trận môn Tây · Thanh Huyền Tông", rect=(-106.2, -48.4, -104.0, -44.4),
         arrive=(-109.6, -44.6), into=(1.0, 0.0), to=("ThanhHuyenTong", "cong_tay"), clear=False),
    dict(id="tran_mon_nam", title="Trận môn Nam · Thanh Huyền Tông", rect=(7.5, -115.0, 12.5, -112.8),
         arrive=(10.0, -118.1), to=("ThanhHuyenTong", "cong_nam"), clear=False),
    dict(id="tran_mon_dong", title="Trận môn Đông · Thanh Huyền Tông", rect=(102.0, -44.6, 106.2, -40.7),
         arrive=(109.4, -42.1), to=("ThanhHuyenTong", "cong_dong")),
    dict(id="tran_mon_bac", title="Trận môn Bắc · Thanh Huyền Tông", rect=(1.0, 150.5, 7.0, 154.0),
         arrive=(3.3, 157.1), to=("ThanhHuyenTong", "cong_hau_son"), clear=False),
    # các nhánh rẽ ngoài cổng tông môn: nhánh nam của cổng đông → cầu gỗ Bách Dược; nhánh phải của Cổng Tạp Dịch → bờ
    # đông Thần Thảo Cốc; nhánh bắc của cổng đông → bến sông cạnh truyền tống trận thứ hai của Huyết Thú Nguyên
    dict(id="cau_go_bach_duoc", title="Trận môn cầu gỗ Bách Dược", rect=(102.0, -89.0, 106.4, -85.1),
         arrive=(109.6, -87.6), to=("ThanhHuyenTong", "cong_dong_nam")),
    # đường chạy chéo đông bắc qua khung: khai báo hướng bước vào, không theo hướng từ chỗ tới
    dict(id="duong_than_thao", title="Trận môn đường Thần Thảo", rect=(46.5, -115.0, 52.0, -113.3),
         arrive=(47.5, -118.2), into=(0.4, 1.0), to=("ThanhHuyenTong", "cong_nam_phai")),
    dict(id="tran_mon_dong_bac", title="Trận môn Đông Bắc · Thanh Huyền Tông", rect=(106.2, 47.8, 108.9, 53.2),
         arrive=(111.5, 50.5), to=("ThanhHuyenTong", "cong_dong_bac"), clear=False),
]
WARD_CLEAR = 2.5

# Đoạn đường san mịn: mặt đường theo đất tự nhiên làm mịn dọc đường (cửa sổ `smooth` m, hai đầu khớp đất cũ), ngoài nửa
# rộng `half` thì xén, đắp dần với dốc GRADE_BANK tới GRADE_REACH m. Dùng cho đường cắt qua bờ ruộng bậc thang thay
# cho bậc đá. Đường đổ về bắc (xa camera) phải thoải hơn 0,58, không thì sườn phía nam che nhân vật.
GRADES = [
    dict(name="đường hồ lên Dược Các qua nhà dược nông", road=13, first=7, half=1.5, smooth=4.0),
]
GRADE_BANK, GRADE_REACH = 1.0, 1.4     # bờ hẹp: không chạm đài truyền tống trận ở phía đông

# Mặt bằng san phẳng: tâm, cỡ, độ cao (None: lấy độ cao giữa vùng)
PADS = [
    dict(x=-151, y=-100, w=96, h=78, level=1.2, soft=6),     # doanh trại
    dict(x=-151, y=-154, w=46, h=24, level=1.0, soft=5),     # Trạm Tiếp Tế
    dict(x=-121, y=15, w=28, h=20, level=2.6, soft=5),       # Phế Tích Cổ
    dict(x=-124, y=-30, w=36, h=28, level=3.0, soft=6),      # đền cổ
    dict(x=148, y=101, w=72, h=38, level=8.0, soft=5),       # sân thành quỷ
    dict(x=148, y=107, w=28, h=16, level=11.0, soft=1.5),    # nền Yêu Vương Điện
    dict(x=176, y=-92, w=20, h=16, level=None, soft=3),      # Dược Các
    dict(x=-10, y=-102, w=16, h=12, level=None, soft=3),     # nhà người trồng thảo
    dict(x=-38, y=-129, w=38, h=22, level=None, soft=3),     # ruộng linh mễ (thửa ruộng cần mặt phẳng)
    dict(x=0, y=171, w=15, h=11, level=None, soft=3),        # sân truyền tống trận Huyền Tinh (đài từng lún vào sườn)
    dict(x=-42, y=173, w=16, h=12, level=35.4, soft=5),      # Băng Tinh Các, Huyền Tinh: mức chân bậc (giữa nền cao
                                                             # hơn góc đông nam 2 m, mép dốc chặn lối đá)
    dict(x=56, y=170, w=18, h=12, level=None, soft=3),       # trạm nghỉ của tu sĩ, Huyền Tinh
    dict(x=159.5, y=-99.5, w=3.2, h=3.2, level=12.8, soft=3.6, late=True),   # đài truyền tống Bách Dược, trên bãi cỏ dốc
                                                             # phía nam đường (late: xem height)
]
# Cây tự mọc phía nam bậc đá trên đường, tán phủ mất bậc: bỏ cây trong vòng này (x, y, bán kính). Cây bị bỏ vẫn chiếm một số
# hiệu, nên số hiệu của mọi vật dựng sau không lệch
NO_TREES = [(130.8, -100.3, 1.0), (141.2, -150.9, 1.0), (73.7, -150.6, 1.0), (66.2, -154.0, 1.0)]
# Khoảng trống quanh cảnh đỉnh (canh_dinh.py): không cây, bụi, đá tự mọc trong vòng này (x, y, bán kính), số hiệu vẫn giữ như
# NO_TREES
GLADES = [(-93.6, -126.0, 9.5), (-95.0, -137.0, 6.0),                       # Cự Kiếm
          (-194.0, 1.0, 10.0), (-193.0, -10.0, 8.0), (-192.0, -18.0, 5.0),  # Vạn Niên Cổ Thụ
          (2.6, -149.0, 12.0), (3.0, -160.0, 6.0),                          # Vạn Hoa Thụ
          (-124.0, 81.0, 7.0), (131.0, 34.5, 7.5),                          # Linh Thạch Mẫu, Cự Long Cốt
          (134.6, 74.0, 6.0), (161.4, 74.0, 6.0)]                           # Ma Đầu Dung Nham

# Khoét thung lũng, đèo, hẻm: mức đáy theo từng điểm, nửa bề rộng, độ dốc bờ
VALLEYS = [
    dict(pts=[(-116, 36), (-118, 58), (-124, 74)], levels=[2.5, 5.0, 7.0], half=8, slope=0.9),   # Vạn Yêu Lâm lên mỏ
    dict(pts=[(-122, 80), (-148, 106), (-174, 132), (-182, 140)], levels=[7.0, 10.0, 13.0, 14.0], half=8, slope=0.9),
    dict(pts=[(-140, 78), (-168, 84), (-190, 86)], levels=[7.0, 8.0, 8.5], half=6, slope=1.0),
    dict(pts=[(-148, 106), (-112, 122), (-80, 122), (-50, 108)], levels=[10.0, 14.0, 17.0, 18.0], half=6,
         slope=0.9),                                                                              # đèo sang Huyền Tinh
    dict(pts=[(108, 22), (132, 28), (156, 22), (178, 8), (196, -8)], levels=[0.0, 1.0, 1.6, 2.2, 2.6], half=9,
         slope=0.8),                                                                              # Hẻm Núi Cốt Thú
    dict(pts=[(152, 26), (149, 46), (148, 60)], levels=[1.6, 4.0, 6.0], half=5, slope=1.2),
    # đèo Bách Dược → Huyết Thú (mức = đáy + 1). Đường đổ về bắc, tức là xa camera: dốc dọc đường và bờ khoét phải
    # thoải hơn tia nhìn 30° (độ dốc 0,58), không thì sườn phía nam che mất nhân vật.
    dict(pts=[(160, -90), (166, -80), (174, -70), (180, -60), (179, -50), (178, -40), (168, -30)],
         levels=[12.0, 10.5, 8.5, 6.0, 5.0, 3.4, 3.2], half=3.5, slope=0.5),
]
QUARRY = dict(x=-124.0, y=80.0, r=18.0, level=7.0)

# ------------------------------------------------------------------ công trình, mốc
# kind: hall (nhà lớn), house, tower, tent, fire, crystal, pavilion, ruin_wall, column, platform, cave, crate,
# skeleton, wall (tường theo đường gấp khúc), statue, barrier
WOOD, STONE, DARK = "go", "da", "den"
_CAMP = (-197.0, -137.0, -105.0, -63.0)


def _camp_walls():
    x0, y0, x1, y1 = _CAMP
    g = 4.5
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    lines = [[(x0, y0), (x0, my - g)], [(x0, my + g), (x0, y1)], [(x1, y0), (x1, my - g)], [(x1, my + g), (x1, y1)],
             [(x0, y1), (mx - g, y1)], [(mx + g, y1), (x1, y1)], [(x0, y0), (mx - g, y0)], [(mx + g, y0), (x1, y0)]]
    return [dict(kind="wall", pts=p, mat=WOOD, thick=0.9, h=3.5) for p in lines]


STRUCTURES = _camp_walls() + [
    # Tiên Phong Doanh
    *[dict(kind="tower", x=x, y=y, w=4.5, h=9, roof="xanh") for x, y in
      [(-197, -137), (-105, -137), (-105, -63), (-197, -63), (-156, -63), (-146, -63), (-197, -104.5), (-105, -95.5)]],
    dict(kind="platform", x=-151, y=-80, w=32, d=18, h=1.2, mat=STONE),
    dict(kind="hall", x=-151, y=-80, w=26, d=12, h=6.5, roof="do", tiers=2),
    dict(kind="house", x=-177, y=-80, w=10, d=8, h=4, roof="xanh"),
    dict(kind="house", x=-125, y=-80, w=10, d=8, h=4, roof="xanh"),
    *[dict(kind="tent", x=x, y=y, r=2.4) for x, y in
      [(-181, -112), (-173, -122), (-183, -126), (-167, -130), (-133, -112), (-123, -122), (-135, -128), (-117, -114),
       (-121, -131), (-175, -112)]],
    *[dict(kind="fire", x=x, y=y) for x, y in [(-167, -116), (-127, -118), (-151, -124)]],
    dict(kind="crystal", x=-151, y=-100, r=2.2, h=6, color="xanh_bang"),
    dict(kind="house", x=-151, y=-156, w=18, d=9, h=4.5, roof="xanh"),
    *[dict(kind="crate", x=x, y=y) for x, y in [(-165, -150), (-163, -158), (-137, -150), (-136, -158), (-167, -154)]],
    # Linh Thạch Khoáng Động
    dict(kind="cave", x=-180, y=141, w=9, rot=0),
    dict(kind="cave", x=-190, y=86, w=7, rot=-90, glow="tim"),
    dict(kind="house", x=-108, y=88, w=8, d=6, h=3.5, roof="nau"),
    dict(kind="house", x=-158, y=114, w=7, d=6, h=3.5, roof="nau"),
    *[dict(kind="crystal", x=x, y=y, r=r, h=h, color="xanh_bang") for x, y, r, h in
      [(-124, 82, 3.5, 9), (-130, 76, 1.8, 5), (-118, 76, 1.6, 4), (-174, 144, 2.0, 5), (-186, 136, 1.6, 4),
       (-162, 94, 1.4, 3.5), (-100, 102, 1.6, 4), (-194, 160, 1.8, 4.5), (-140, 130, 1.4, 3.5)]],
    *[dict(kind="crate", x=x, y=y) for x, y in [(-132, 90), (-116, 66), (-140, 84), (-166, 126)]],
    # Huyền Tinh Sơn Mạch
    dict(kind="pavilion", x=-6, y=98, w=7, h=4.5, roof="xanh"),
    dict(kind="pavilion", x=-40, y=106, w=6, h=4, roof="xanh"),
    dict(kind="pavilion", x=9, y=130, w=5, h=4, roof="xanh"),
    *[dict(kind="crystal", x=x, y=y, r=r, h=h, color="tim") for x, y, r, h in
      [(22, 116, 3.0, 9), (-28, 122, 2.4, 7), (46, 134, 2.6, 8), (-2, 150, 2.2, 6), (60, 108, 1.8, 5),
       (-50, 132, 1.8, 5)]],
    # Vạn Yêu Lâm: Phế Tích Cổ
    *[dict(kind="ruin_wall", pts=p, h=h) for p, h in
      [([(-134, 6), (-134, 24), (-120, 24)], 3.0), ([(-114, 24), (-108, 24), (-108, 14)], 2.0),
       ([(-108, 8), (-108, 6), (-126, 6)], 1.5)]],
    *[dict(kind="column", x=x, y=y, h=h) for x, y, h in
      [(-128, 10, 4), (-128, 18, 4), (-114, 10, 3), (-114, 18, 4), (-121, 10, 2), (-121, 18, 3), (-146, 30, 3),
       (-100, 30, 3)]],
    # Vạn Yêu Lâm: đền cổ
    dict(kind="platform", x=-124, y=-30, w=30, d=22, h=1.5, mat=STONE),
    dict(kind="platform", x=-124, y=-28, w=18, d=12, h=3.0, mat=STONE),
    *[dict(kind="ruin_wall", pts=p, h=h) for p, h in
      [([(-132, -34), (-132, -22), (-124, -22)], 4.0), ([(-120, -22), (-116, -22), (-116, -30)], 3.0)]],
    *[dict(kind="column", x=x, y=y, h=h) for x, y, h in [(-135, -38, 5), (-113, -38, 5), (-135, -18, 5),
                                                          (-113, -18, 4), (-116, -44, 3)]],
    # Vạn Yêu Lâm: Rừng Sương Mù
    *[dict(kind="column", x=x, y=y, h=h) for x, y, h in [(-162, 7, 4), (-156, 7, 3), (-168, -7, 3)]],
    # Thần Thảo Cốc
    dict(kind="house", x=-10, y=-102, w=9, d=7, h=3.5, roof="rom"),
    dict(kind="house", x=66, y=-140, w=7, d=6, h=3.2, roof="rom"),
    # Bách Dược Sơn
    dict(kind="hall", x=176, y=-92, w=12, d=10, h=6, roof="xanh", tiers=3),
    dict(kind="house", x=148, y=-102, w=8, d=6, h=3.5, roof="rom"),
    dict(kind="house", x=156, y=-134, w=8, d=6, h=3.5, roof="rom"),
    # Huyết Thú Nguyên
    dict(kind="skeleton", pts=[(136, 34), (148, 31), (160, 31), (170, 34)], size=6.0),
    dict(kind="skeleton", pts=[(138, -40), (146, -36), (154, -36)], size=3.5),
    dict(kind="skeleton", pts=[(186, 22), (194, 24)], size=2.5),
    # Yêu Vương Điện
    *[dict(kind="wall", pts=p, mat=DARK, thick=2.4, h=6.0) for p in
      [[(143, 82), (112, 82), (112, 120), (184, 120), (184, 82), (153, 82)]]],
    *[dict(kind="tower", x=x, y=y, w=6, h=11, roof="do_den") for x, y in
      [(112, 82), (184, 82), (112, 120), (184, 120), (142, 82), (154, 82)]],
    dict(kind="hall", x=148, y=107, w=26, d=13, h=9, roof="do", tiers=3),
    dict(kind="statue", x=130, y=96), dict(kind="statue", x=166, y=96),
    dict(kind="barrier", x=148, y=78, w=7),
]

# Bãi quái: tên, tâm, bán kính; elite = tinh anh hoặc trùm
MONSTERS = [
    dict(name="Linh Thố", x=-38, y=-150, r=16), dict(name="Độc Phong", x=76, y=-150, r=14),
    dict(name="Thanh Lang", x=-134, y=36, r=16), dict(name="Độc Chu", x=-190, y=25, r=14),
    dict(name="Thụ Yêu", x=-158, y=-21, r=11, elite=True),
    dict(name="Nấm Yêu", x=168, y=-146, r=13), dict(name="Dược Xà", x=114, y=-140, r=10),
    dict(name="Hồ Quy", x=134, y=-128, r=10, elite=True),
    dict(name="Thạch Khôi", x=-124, y=80, r=14), dict(name="Tinh Thử", x=-162, y=120, r=11),
    dict(name="Huyết Bức", x=-180, y=152, r=9),
    dict(name="Tuyết Viên", x=40, y=168, r=12), dict(name="Phong Ưng", x=-45, y=168, r=12),
    dict(name="Băng Linh", x=6, y=156, r=9),
    dict(name="Sa Hạt", x=164, y=-28, r=14), dict(name="Cốt Lang", x=152, y=28, r=12),
    dict(name="Huyết Thú", x=186, y=-2, r=11, elite=True),
    dict(name="Hoả Yêu", x=124, y=110, r=9), dict(name="Ma Binh", x=148, y=92, r=10),
    dict(name="Yêu Vương", x=148, y=110, r=8, elite=True),
]

# Điểm hái: loại → màu trong ban_do.py
GATHER = [
    *[("linh_thao", x, y) for x, y in [(-4, -136), (10, -146), (24, -134), (-22, -146), (-44, -116), (60, -122),
                                       (82, -130), (-54, -160)]],
    *[("linh_thach", x, y) for x, y in [(-128, 86), (-118, 72), (-176, 136), (-161, 88), (-194, 158), (-110, 92)]],
    *[("huyen_tinh", x, y) for x, y in [(20, 160), (-28, 160), (48, 166), (-50, 171)]],
    *[("tuyet_lien", x, y) for x, y in [(-1, 152), (30, 158)]],
    *[("linh_moc", x, y) for x, y in [(-140, 0), (-109, 26), (-180, 15), (-148, -13)]],
    *[("linh_chi", x, y) for x, y in [(154, -150), (126, -160), (190, -130), (158, -110)]],
    *[("thu_cot", x, y) for x, y in [(150, 30), (142, -38), (190, 22)]],
    *[("hoa_tinh", x, y) for x, y in [(124, 106), (172, 112), (107, 93)]],
]

# Truyền tống trận và bia trấn vực (mỗi vùng một bia)
# Huyền Tinh: phần núi thấp phía nam vướng luật camera (thấy ô nền tông môn) tới giai đoạn 5, nên trận và bia đặt trên
# dải núi tuyết phía bắc (y 150–180), chỗ đi được.
TELEPORTS = [(-151, -110), (-112, 78), (0, 172), (-124, -51), (14.3, -126), (159.5, -99.5), (156, -20), (136, 50),
             (148, 92)]
STELES = [(-189, -96), (-125.5, 60), (-22, 168), (-142, -50), (-56, -121), (130, -86), (122, 15), (136.5, 87)]

# Tên địa danh: (chữ, x, y, mức). Mức 1 hiện cả ảnh toàn cảnh, mức 2 chỉ ảnh từng vùng.
LABELS = [
    ("Tiền Đồn Tu Tiên", -151, -70, 1), ("Trạm Tiếp Tế", -151, -166, 1),
    ("Động Linh Thạch", -178, 132, 1), ("Hầm Mỏ Cổ (bí cảnh)", -188, 76, 1), ("Bãi Khai Thác", -120, 102, 1),
    ("Đỉnh Linh Phong", 10, 142, 1), ("Thác Vân Vụ", 58, 98, 1),
    ("Núi Lửa Ma Thần", 182, 134, 1), ("Vực Dung Nham", 190, 60, 1),
    ("Phế Tích Cổ", -121, 32, 1), ("Rừng Sương Mù", -166, 20, 1), ("Đền cổ", -124, -10, 2),
    ("Hẻm Núi Cốt Thú", 162, 12, 1), ("Sa Nguyên Huyết Thú", 166, -46, 1),
    ("Đồng Linh Thảo", 10, -144, 1), ("Ruộng linh mễ", -38, -128, 2), ("Vườn anh đào", -56, -104, 2),
    ("Hồ Linh Dược", 134, -104, 1), ("Dược Các", 176, -80, 2), ("Rừng nấm", 186, -158, 2),
    ("Sông Vân Vụ", 40, -84, 2), ("Suối Khoáng", -96, 14, 2), ("Suối Dược", 116, -70, 2),
    ("Yêu Vương Điện", 148, 124, 2),
    ("cầu gỗ sang Thần Thảo Cốc", -78, -147, 2), ("cầu gỗ sang Bách Dược Sơn", 104, -98, 2),
    ("đèo đông bắc", 192, -56, 2), ("đèo sang Huyền Tinh", -96, 132, 2), ("đường lên mỏ", -132, 48, 2),
    ("cầu đá, kết giới Trúc Cơ", 120, 64, 2),
]
# Tên cảnh đỉnh (canh_dinh.py, CanhDinh.cs) trên bản đồ M. Để riêng: LABELS còn dùng để đặt tên trận, tên cổng gần nó nhất
SIGHTS = [
    ("Cự Kiếm", -93.6, -125, 1), ("Vạn Niên Cổ Thụ", -194, 1.5, 1), ("Vạn Hoa Thụ", -1, -154, 1),
    ("Liên Đài", 134, -126.5, 1), ("Linh Thạch Mẫu", -124, 82.5, 1), ("Vân Hải", 3, 142, 1),
    ("Cự Long Cốt", 131, 35.4, 1), ("Ma Đầu Môn", 148, 73, 1),
]

# Rừng và vật rải: kiểu cây → (khoảng cách lưới rải m, bán kính tán m)
TREE_KINDS = {
    "co_thu": (5.0, (2.6, 4.0)), "cay": (6.5, (1.8, 2.7)), "thong": (5.5, (1.5, 2.2)),
    "anh_dao": (5.5, (1.8, 2.5)), "cay_kho": (12.0, (0.9, 1.3)), "nam": (5.0, (1.6, 3.0)),
}
FOG = [(-168, 1, 14), (-154, -19, 12), (-180, 15, 10), (-144, 11, 9)]      # Rừng Sương Mù: tâm, bán kính
CHERRY = [(-52, -102, 16), (28, -98, 10)]
MUSHROOM_GROVES = [(168, -146, 16), (130, -158, 11), (196, -132, 9)]
FIELDS = (-38, -128, 36, 20)                    # ruộng linh mễ: tâm, cỡ
FLOWERS = (10, -138, 64, 34)                    # Đồng Linh Thảo: tâm, cỡ
HILL = (192.0, -112.0)                          # đỉnh đồi Bách Dược
PLAIN = (164.0, -28.0)                          # tâm Sa Nguyên


# ================================================================== lưới và hàm numpy

def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


class Grid:
    """Lưới đều, mảng [hàng, cột], hàng 0 ở phía nam. Toạ độ là tâm ô."""

    def __init__(self, x0, y0, x1, y1, cell):
        self.x0, self.y0, self.x1, self.y1, self.cell = x0, y0, x1, y1, cell
        self.nx = int(round((x1 - x0) / cell))
        self.ny = int(round((y1 - y0) / cell))
        self.cx = x0 + (np.arange(self.nx) + 0.5) * cell
        self.cy = y0 + (np.arange(self.ny) + 0.5) * cell
        self.X, self.Y = np.meshgrid(self.cx, self.cy)
        self.cache = {}

    def window(self, xa, ya, xb, yb):
        c = self.cell
        i0, i1 = max(0, int((xa - self.x0) / c)), min(self.nx, int(math.ceil((xb - self.x0) / c)) + 1)
        j0, j1 = max(0, int((ya - self.y0) / c)), min(self.ny, int(math.ceil((yb - self.y0) / c)) + 1)
        if i0 >= i1 or j0 >= j1:
            return None
        return slice(j0, j1), slice(i0, i1)

    def along(self, pts, reach):
        """Khoảng cách tới đường gấp khúc (inf nếu xa hơn reach) và quãng đường dọc theo nó (m)."""
        P = np.asarray(pts, float)
        seg = P[1:] - P[:-1]
        length = np.hypot(seg[:, 0], seg[:, 1])
        cum = np.concatenate([[0.0], np.cumsum(length)])
        dist = np.full((self.ny, self.nx), np.inf)
        s_at = np.zeros((self.ny, self.nx))
        for i in range(len(seg)):
            (ax, ay), (bx, by) = P[i], P[i + 1]
            w = self.window(min(ax, bx) - reach, min(ay, by) - reach, max(ax, bx) + reach, max(ay, by) + reach)
            if w is None:
                continue
            X, Y = self.X[w], self.Y[w]
            dx, dy = seg[i]
            t = np.clip(((X - ax) * dx + (Y - ay) * dy) / max(length[i] ** 2, 1e-9), 0.0, 1.0)
            d = np.hypot(X - ax - t * dx, Y - ay - t * dy)
            better = d < dist[w]
            dist[w] = np.where(better, d, dist[w])
            s_at[w] = np.where(better, cum[i] + t * length[i], s_at[w])
        return dist, s_at, cum

    def inside(self, poly):
        P = np.asarray(poly, float)
        res = np.zeros(self.X.shape, bool)
        for i in range(len(P)):
            (ax, ay), (bx, by) = P[i], P[(i + 1) % len(P)]
            if ay == by:
                continue
            cond = (ay > self.Y) != (by > self.Y)
            xi = ax + (self.Y - ay) * (bx - ax) / (by - ay)
            res ^= cond & (self.X < xi)
        return res

    def sdf(self, poly):
        """Khoảng cách có dấu tới biên đa giác, dương bên trong."""
        d, _, _ = self.along(list(poly) + [poly[0]], 1e9)
        return np.where(self.inside(poly), d, -d)

    def region_sdf(self, rid):
        key = ("sdf", rid)
        if key not in self.cache:
            self.cache[key] = self.sdf(region(rid)["poly"])
        return self.cache[key]


_LAT = {}


def vnoise(X, Y, scale, seed):
    if (scale, seed) not in _LAT:
        n = int(1600 / scale) + 4
        _LAT[(scale, seed)] = np.random.default_rng(seed).random((n, n)) * 2 - 1
    L = _LAT[(scale, seed)]
    fx, fy = (X + 500) / scale, (Y + 700) / scale
    ix, iy = np.floor(fx).astype(np.int64), np.floor(fy).astype(np.int64)
    tx, ty = fx - ix, fy - iy
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    a, b, c, d = L[iy, ix], L[iy, ix + 1], L[iy + 1, ix], L[iy + 1, ix + 1]
    return (a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty


def fbm(X, Y, scale, seed, octaves=4):
    total, amp, norm = 0.0, 1.0, 0.0
    for k in range(octaves):
        total = total + amp * vnoise(X, Y, scale / 2 ** k, seed + 17 * k)
        norm += amp
        amp *= 0.5
    return total / norm


def ridged(X, Y, scale, seed, octaves=4):
    """Nhiễu sống núi 0..1: sống nhọn, thung lũng tròn."""
    total, amp, norm = 0.0, 1.0, 0.0
    for k in range(octaves):
        n = 1 - np.abs(vnoise(X, Y, scale / 2 ** k, seed + 31 * k))
        total = total + amp * n * n
        norm += amp
        amp *= 0.5
    return total / norm


def bach_duoc_hill(X, Y):
    """Đồi Bách Dược: vòm thoải quanh đỉnh HILL, ruộng bậc thang chạy theo đường đồng mức."""
    return 2 + 20 * smooth(72, 8, np.hypot(X - HILL[0], Y - HILL[1])) + 3 * fbm(X, Y, 30, 11)


def lake_dist(X, Y, lk):
    """Khoảng cách tới tâm hồ, bờ hồ méo theo nhiễu."""
    return np.hypot(X - lk["x"], Y - lk["y"]) + 4.0 * fbm(X, Y, 12, 91, 3)


def sect_dist(X, Y):
    """Khoảng cách tới mép mặt bằng tông môn (âm bên trong)."""
    x0, y0, x1, y1 = SECT
    return rounded_box(X, Y, (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, 1.0)


def terrace(h, step, steep=0.22):
    k = np.floor(h / step)
    return (k + smooth(1 - steep, 1.0, h / step - k)) * step


def rounded_box(X, Y, cx, cy, w, h, rad):
    qx, qy = np.abs(X - cx) - (w / 2 - rad), np.abs(Y - cy) - (h / 2 - rad)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - rad


def carve(g, H, pts, levels, half, slope, depth=1.0):
    """Hạ địa hình thành lòng sông hoặc thung lũng: đáy = mức − depth trong nửa bề rộng, bờ dốc slope."""
    reach = half + min(160.0, 70.0 / max(slope, 0.05))
    d, s, cum = g.along(pts, reach)
    level = np.interp(s, cum, levels)
    target = level - depth + np.maximum(0.0, d - half) * slope
    return np.minimum(H, np.where(np.isfinite(d), target, np.inf)), d, level


BROOK_STEP = 0.25               # bước lấy mẫu dọc đường suối đá (m)
BROOK_RAMP = 0.75               # chiều dài thác giữa hai vũng (m): ngắn, dốc cho thác nhìn từ camera không thành mảng trắng
BANK_IN, BANK_TOP = 0.45, 0.2   # bờ trong của suối đá: rộng, gờ bờ cao hơn mặt nước
BANK_CUT, BANK_FILL = 0.85, 0.6  # ngoài gờ bờ: dốc xén đất cao, dốc đắp đất thấp (dưới SLOPE_WALK, vẫn đi được)


def smooth_path(pts, step):
    """Đường cong Catmull-Rom qua các điểm, lấy mẫu đều mỗi `step` mét: mảng (n, 2)."""
    P = np.asarray(pts, float)
    P = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    t = np.linspace(0.0, 1.0, 40, endpoint=False)[:, None]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        out.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2
                          + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    C = np.vstack(out + [P[-2][None]])
    cum = np.concatenate([[0.0], np.cumsum(np.hypot(*(C[1:] - C[:-1]).T))])
    s = np.arange(0.0, cum[-1], step)
    return np.stack([np.interp(s, cum, C[:, 0]), np.interp(s, cum, C[:, 1])], 1)


def brook_course(r):
    """Đường và mặt nước của suối đá r (có r["brook"]): đường mịn qua r["pts"], chia thành các vũng mặt nước phẳng dài
    b["pool"] m (đất bằng thì một vũng dài), cuối mỗi vũng là thác dài BROOK_RAMP xuống vũng sau. Mặt nước mỗi vũng thấp
    hơn đất tự nhiên ở giữa vũng BANK_TOP: brook_bed xén đầu vũng, đắp bờ cuối vũng, nên mặt nước không bao giờ nổi trên
    đất mà bờ cũng không cao che mất nước. Không thấp hơn b["floor"] (mặt hồ); suối dừng sau khi vào hồ 1.5 m.
    Tính một lần trên lưới riêng nên mọi lưới (đi lại, mặt đất, bản đồ) cho cùng kết quả.
    Trả về dict(pts, levels mỗi điểm, pools=[(s đầu, s cuối, mặt nước)], half, depth, spring, floor)."""
    if "_course" in r:
        return r["_course"]
    b = r["brook"]
    P = smooth_path(r["pts"], BROOK_STEP)
    x0, y0 = P.min(0) - 4.0
    x1, y1 = P.max(0) + 4.0
    g = Grid(x0, y0, x1, y1, BROOK_STEP)
    H = height(g, brooks=False)
    fx, fy = (P[:, 0] - g.x0) / g.cell - 0.5, (P[:, 1] - g.y0) / g.cell - 0.5
    i, j = np.floor(fx).astype(int), np.floor(fy).astype(int)
    u, v = fx - i, fy - j
    z = H[j, i] * (1 - u) * (1 - v) + H[j, i + 1] * u * (1 - v) + H[j + 1, i] * (1 - u) * v + H[j + 1, i + 1] * u * v
    z = np.convolve(np.pad(z, 2, mode="edge"), np.ones(5) / 5, "valid")      # bớt gợn nhỏ của địa hình
    prof = np.minimum.accumulate(z)                                           # nước không chảy ngược lên dốc
    floor = b["floor"]
    lake = np.nonzero(prof < floor + 0.05)[0]
    n = len(P) if not len(lake) else min(len(P), lake[0] + int(1.5 / BROOK_STEP))
    P, prof = P[:n], prof[:n]
    rnd = np.random.default_rng(b["seed"])
    tail = int(round(1.2 / BROOK_STEP))
    pools, k = [], 0
    while k < n:
        e = min(n - 1, k + int(round(rnd.uniform(*b["pool"]) / BROOK_STEP)) - 1)
        while e + 1 < n and prof[k] - prof[e + 1] < 0.15:      # đất bằng: một vũng dài
            e += 1
        if n - 1 - e < tail:                                   # đoạn cuối ngắn quá: nhập vào vũng này
            e = n - 1
        L = max(float(prof[(k + e) // 2]) - BANK_TOP, floor)
        if pools and pools[-1][2] - L < 0.05:                  # cùng mặt nước với vũng trước (mặt hồ): nối dài
            pools[-1][1] = e
        else:
            pools.append([k, e, L])
        k = e + 1
    if len(lake) and pools[-1][2] > floor:                     # vũng cuối vào tới hồ: cùng mặt nước với hồ
        pools[-1][2] = floor
    levels = np.empty(n)
    ramp = int(round(BROOK_RAMP / BROOK_STEP)) - 1
    for q, (k, e, L) in enumerate(pools):
        levels[k:e + 1] = L
        if q + 1 < len(pools):                                 # thác ở cuối vũng, nước vẫn dưới đất của vũng
            m = min(ramp, e - k)
            levels[e - m + 1:e + 1] = L + (pools[q + 1][2] - L) * np.arange(1, m + 1) / (m + 1)
    r["_course"] = dict(pts=P, levels=levels, pools=[(k * BROOK_STEP, e * BROOK_STEP, L) for k, e, L in pools],
                        half=r["half"], depth=r["depth"], spring=b["spring"], floor=floor)
    return r["_course"]


def brook_half(c, s):
    """Nửa rộng lòng suối đá theo quãng đường s: vũng mạch nước tròn bán kính spring ở đầu suối."""
    R = c["spring"]
    return np.maximum(c["half"], np.sqrt(np.maximum(0.0, R * R - np.square(s))))


def brook_water_half(c, s):
    """Nửa rộng mặt nước của suối đá (chỗ bờ trong gặp mặt nước)."""
    return brook_half(c, s) + BANK_IN * c["depth"] / (c["depth"] + BANK_TOP)


def brook_bed(g, H, c):
    """Lòng suối đá trên lưới g: đáy thấp hơn mặt nước depth trong nửa rộng (brook_half), bờ trong dốc lên tới gờ bờ cao
    hơn mặt nước BANK_TOP, ngoài gờ đất cao hơn thì xén dốc BANK_CUT, thấp hơn thì đắp dốc BANK_FILL. Chỗ đất thấp hơn
    floor (lòng hồ) chỉ khoét, không đắp."""
    d, s, cum = g.along(c["pts"], c["spring"] + BANK_IN + 5.0)
    near = np.isfinite(d)
    L = np.interp(s, cum, c["levels"])
    half = brook_half(c, s)
    depth = c["depth"]
    inner = L - depth + np.clip(d - half, 0.0, BANK_IN) * (depth + BANK_TOP) / BANK_IN
    out = np.maximum(d - half - BANK_IN, 0.0)
    hi = L + BANK_TOP + out * BANK_CUT
    lo = np.where(H < c["floor"], -np.inf, L + BANK_TOP - out * BANK_FILL)
    inside = d <= half + BANK_IN
    new = np.where(inside, np.where(H < c["floor"], np.minimum(H, inner), inner), np.clip(H, lo, hi))
    return np.where(near, new, H)


# ================================================================== địa hình

def region_masks(g, soft=10.0, wobble=6.0):
    """Mặt nạ mềm của từng vùng (cộng lại gần bằng 1 trong thế giới). Ranh giới cảnh xê dịch theo nhiễu cho tự nhiên."""
    key = ("wobble", wobble)
    if key not in g.cache:
        g.cache[key] = wobble * fbm(g.X, g.Y, 24, 77, 3)
    return {r["id"]: smooth(-soft, soft, g.region_sdf(r["id"]) + g.cache[key]) for r in REGIONS}


def grade_profile(r):
    """Mặt đường của đoạn san r (một mục GRADES): đường gấp khúc (đoạn của ROADS[road] từ điểm first), độ cao dọc đường
    mỗi GRADE_STEP m (đất tự nhiên làm mịn, hai đầu khớp đất cũ). Tính một lần trên lưới riêng như brook_course."""
    if "_profile" in r:
        return r["_profile"]
    P = np.asarray(ROADS[r["road"]]["pts"][r["first"]:], float)
    seg = np.hypot(*(P[1:] - P[:-1]).T)
    cum = np.concatenate([[0.0], np.cumsum(seg)])
    s = np.arange(0.0, cum[-1] + 1e-6, GRADE_STEP)
    xs, ys = np.interp(s, cum, P[:, 0]), np.interp(s, cum, P[:, 1])
    x0, y0, x1, y1 = xs.min() - 4.0, ys.min() - 4.0, xs.max() + 4.0, ys.max() + 4.0
    g = Grid(x0, y0, x1, y1, GRADE_STEP)
    H = height(g, brooks=False)
    fx, fy = (xs - g.x0) / g.cell - 0.5, (ys - g.y0) / g.cell - 0.5
    i, j = np.floor(fx).astype(int), np.floor(fy).astype(int)
    u, v = fx - i, fy - j
    z = H[j, i] * (1 - u) * (1 - v) + H[j, i + 1] * u * (1 - v) + H[j + 1, i] * (1 - u) * v + H[j + 1, i + 1] * u * v
    k = max(1, int(round(r["smooth"] / GRADE_STEP)))
    zs = np.convolve(np.pad(z, k, mode="edge"), np.ones(2 * k + 1) / (2 * k + 1), "valid")
    w = smooth(0.0, r["smooth"], np.minimum(s, s[-1] - s))     # hai đầu: đất cũ
    prof = z * (1 - w) + zs * w
    r["_profile"] = dict(pts=P, cum=cum, s=s, z=prof)
    return r["_profile"]


def grade_bed(g, H, r):
    """San đoạn đường r trên lưới g: trong nửa rộng là mặt đường, ra ngoài xén / đắp theo GRADE_BANK, mờ dần ở hai đầu
    đoạn (cách đầu dưới r["smooth"] m) cho khớp phần đường còn lại."""
    p = grade_profile(r)
    d, s, cum = g.along(p["pts"], r["half"] + GRADE_REACH)
    near = np.isfinite(d)
    if not near.any():
        return H
    L = np.interp(s, p["s"], p["z"])
    out = np.maximum(d - r["half"], 0.0)
    new = np.clip(H, L - out * GRADE_BANK, L + out * GRADE_BANK)
    k = smooth(0.0, r["smooth"], np.minimum(s, cum[-1] - s)) * smooth(r["half"] + GRADE_REACH, r["half"] + GRADE_REACH - 0.5, d)
    return np.where(near, H + (new - H) * k, H)


GRADE_STEP = 0.25


def level_pad(g, H, p):
    """San một mặt bằng của PADS trên lưới g, ra ngoài mép thì mờ dần trong p["soft"] m."""
    k = smooth(p["soft"], 0.0, rounded_box(g.X, g.Y, p["x"], p["y"], p["w"], p["h"], min(6.0, p["h"] / 3)))
    level = p["level"]
    if level is None:
        w = g.window(p["x"] - 2, p["y"] - 2, p["x"] + 2, p["y"] + 2)
        if w is None:
            return H
        level = float(np.median(H[w]))
    return H * (1 - k) + level * k


def height(g, brooks=True):
    """Độ cao địa hình (m) trên lưới g. Trả kèm các trường phụ cho việc tô màu. brooks=False: đất tự nhiên, chưa khoét
    suối đá, chưa san đường (để brook_course, grade_profile tính theo đất tự nhiên)."""
    X, Y = g.X, g.Y
    base = 1.2 + 1.4 * fbm(X, Y, 60, 1)
    m = region_masks(g, 12.0)
    shape = {}
    shape["tien_phong_doanh"] = 1.0 + 1.6 * fbm(X, Y, 50, 2)
    shape["than_thao"] = 0.6 + 1.0 * fbm(X, Y, 60, 3)
    shape["van_yeu"] = 1.6 + 2.4 * fbm(X, Y, 45, 4)
    shape["linh_thach"] = 8 + 16 * ridged(X, Y, 40, 5) + 6 * smooth(25, 100, Y) + 3 * fbm(X, Y, 20, 15)
    # Huyền Tinh: dâng dần lên phía bắc, chân núi thành bậc 9 m, đỉnh Linh Phong nhọn
    hb = 4 + 28 * smooth(64, 150, Y) + 10 * ridged(X, Y, 34, 6) * smooth(80, 120, Y) + 4 * fbm(X, Y, 30, 6)
    ht = np.where(hb < 28, terrace(hb, 9.0), hb)
    for px, py, ph, sg in [(10, 138, 54, 15), (-40, 152, 40, 14), (56, 152, 44, 15)]:
        ht = np.maximum(ht, ph * np.exp(-((X - px) ** 2 + (Y - py) ** 2) / (2 * sg * sg)))
    shape["huyen_tinh"] = ht
    # Yêu Vương: cao nguyên đá đen, núi lửa có miệng
    v = VOLCANO
    dv = np.hypot(X - v["x"], Y - v["y"])
    cone = v["h"] * np.clip(1 - dv / v["r"], 0, 1) ** 1.4
    yv = np.maximum(6 + 2 * fbm(X, Y, 30, 7), cone)
    yv = np.where(dv < v["crater"], 29 + 4 * (dv / v["crater"]) ** 2, yv)
    shape["yeu_vuong"] = yv
    # Huyết Thú: cao nguyên đỏ có mặt bàn đá, Sa Nguyên thấp phẳng có cồn cát
    mesa = 9 * smooth(0.12, 0.3, fbm(X, Y, 26, 8))
    plain = smooth(34, 14, np.hypot(X - PLAIN[0], Y - PLAIN[1]))
    dune = 0.35 * np.sin(X * 0.45 + 0.8 * fbm(X, Y, 20, 9) * 6)
    shape["huyet_thu"] = (5 + 1.5 * fbm(X, Y, 40, 10) + mesa) * (1 - plain) + (2.4 + dune) * plain
    # Bách Dược: đồi dâng lên phía đông, ruộng bậc thang 2.6 m
    shape["bach_duoc"] = terrace(bach_duoc_hill(X, Y), 2.6, 0.3)
    wsum = sum(m.values())
    H = sum(m[k] * shape[k] for k in shape) + base * np.maximum(0.0, 1 - wsum)
    H = H / np.maximum(1.0, wsum)
    # sống núi giữa Bách Dược và Huyết Thú, chừa đèo ở x 180
    ridge = 11 * np.exp(-((Y + 61) / 7) ** 2) * (1 - np.exp(-((X - 180) / 9) ** 2)) * smooth(104, 114, X)
    H = H + ridge
    # quanh tông môn: đất dâng dần theo các tầng của tông môn (nam thấp, bắc là núi sau lưng)
    k = 0.85 * smooth(28.0, 0.0, sect_dist(X, Y))
    H = H * (1 - k) + np.interp(Y, [-72, -30, 0, 30, 66, 110], [0.0, 1.0, 4.0, 9.0, 14.0, 22.0]) * k
    # núi bao quanh thế giới ở phía tây, đông, bắc. Phía nam chỉ là đồi thoải bắt đầu sát ranh thế giới: camera nhìn từ
    # phía nam chếch 30°, núi cao ở mép nam sẽ che mất cả dải đất phía sau nó (vách 20 m che chừng 35 m)
    e = np.minimum.reduce([X - X0, X1 - X, Y1 - Y])
    rim = smooth(26, 2, e) * (20 + 20 * ridged(X, Y, 30, 12))
    south = smooth(Y0 + 12, Y0 - 30, Y) * (8 + 4 * ridged(X, Y, 30, 12))
    H = np.maximum(H, np.maximum(rim, south))
    # mặt bằng
    for p in PADS:
        if not p.get("late"):
            H = level_pad(g, H, p)
    # mỏ lộ thiên: đáy phẳng, thành bậc
    q = QUARRY
    dq = np.hypot(X - q["x"], Y - q["y"])
    H = np.minimum(H, q["level"] + terrace(np.maximum(0.0, dq - q["r"]) * 0.8, 2.5, 0.4))
    for vly in VALLEYS:
        H, _, _ = carve(g, H, vly["pts"], vly["levels"], vly["half"], vly["slope"])
    for r in RIVERS:
        if r["carve"] and "brook" not in r:
            H, _, _ = carve(g, H, r["pts"], r["levels"], r["half"], r["slope"])
    for lk in LAKES:
        H = np.minimum(H, lk["level"] - 1.2 + np.maximum(0.0, lake_dist(X, Y, lk) - lk["r"]) * 0.6)
    for p in PADS:                                     # nằm trong lòng chảo của hồ thì san sau hồ, không thì bị hồ ghi đè
        if p.get("late"):
            H = level_pad(g, H, p)
    if brooks:
        for r in RIVERS:
            if "brook" in r:
                H = brook_bed(g, H, brook_course(r))
        for r in GRADES:
            H = grade_bed(g, H, r)
    c = LAVA_CHASM
    H, _, _ = carve(g, H, c["pts"], [c["level"]] * len(c["pts"]), c["half"], 3.0, depth=0.6)
    return H


# ================================================================== màu nền

def _rgb(c):
    return np.asarray(c, float)


BIOME = {   # (màu chính, màu đá) sRGB 0..1
    "tien_phong_doanh": ((0.42, 0.58, 0.27), (0.46, 0.44, 0.40)),
    "than_thao": ((0.47, 0.66, 0.30), (0.46, 0.45, 0.40)),
    "van_yeu": ((0.26, 0.40, 0.20), (0.40, 0.40, 0.36)),
    "linh_thach": ((0.50, 0.49, 0.47), (0.38, 0.37, 0.36)),
    "huyen_tinh": ((0.38, 0.50, 0.33), (0.52, 0.53, 0.56)),
    "yeu_vuong": ((0.32, 0.27, 0.26), (0.22, 0.18, 0.17)),
    "huyet_thu": ((0.70, 0.40, 0.24), (0.58, 0.31, 0.20)),
    "bach_duoc": ((0.45, 0.62, 0.30), (0.34, 0.46, 0.23)),
}
ROAD_COLOR = {"dat": (0.70, 0.60, 0.43), "da": (0.66, 0.66, 0.64), "cat": (0.86, 0.70, 0.52),
              "ray": (0.62, 0.54, 0.42)}


def paint(g, H):
    """Ảnh màu nền (sRGB 0..1) và mặt nạ: water, lava, foam; road (khoảng cách tới đường gần nhất)."""
    X, Y = g.X, g.Y
    n1 = fbm(X, Y, 16, 31, 3)
    n2 = vnoise(X, Y, 2.5, 32)
    gy, gx = np.gradient(H, g.cell)
    slope = np.hypot(gx, gy)
    m = region_masks(g, 6.0)
    wsum = np.maximum(sum(m.values()), 1e-6)
    col = np.zeros(H.shape + (3,))
    for rid, w in m.items():
        main, rock = (_rgb(c) for c in BIOME[rid])
        c = main[None, None, :] * (0.88 + 0.16 * n1[..., None] + 0.05 * n2[..., None])
        if rid == "linh_thach":     # đáy thung lũng đất bụi, chân núi thấp còn cỏ
            low = smooth(9, 4, H)[..., None]
            c = c * (1 - low) + _rgb((0.42, 0.50, 0.30)) * low
            flat = smooth(0.35, 0.1, slope)[..., None] * (1 - low)
            c = c * (1 - flat) + _rgb((0.56, 0.49, 0.38)) * flat
        if rid == "huyen_tinh":     # cỏ thấp, đá giữa, tuyết trên cao
            rk = smooth(19, 26, H + 3 * n1)[..., None]
            c = c * (1 - rk) + rock * rk
            sn = smooth(32, 36, H + 4 * n1)[..., None]
            c = c * (1 - sn) + _rgb((0.93, 0.95, 0.98)) * sn
        if rid == "yeu_vuong":      # tro đỏ gần dung nham
            heat = smooth(20, 4, np.minimum(*_lava_dist(g)))[..., None]
            c = c * (1 - heat * 0.6) + _rgb((0.42, 0.16, 0.10)) * heat * 0.6
        if rid == "bach_duoc":      # ruộng bậc thang: mỗi bậc một sắc, mép bậc sẫm
            hb = bach_duoc_hill(X, Y) / 2.6
            step = (np.floor(hb) % 2)[..., None]
            c = c * (0.94 + 0.12 * step)
            riser = smooth(0.66, 0.74, hb - np.floor(hb))[..., None]
            c = c * (1 - riser) + _rgb((0.30, 0.40, 0.20)) * riser
        if rid == "huyet_thu":      # cát ở Sa Nguyên và đáy hẻm
            sand = np.maximum(smooth(30, 16, np.hypot(X - PLAIN[0], Y - PLAIN[1])), smooth(4.0, 2.5, H))[..., None]
            c = c * (1 - sand) + _rgb((0.84, 0.64, 0.44)) * sand
        steep = smooth(0.9, 1.6, slope)[..., None]
        if rid == "huyen_tinh":
            steep = steep * (1 - smooth(32, 36, H + 4 * n1)[..., None] * 0.75)
        c = c * (1 - steep) + rock * (0.9 + 0.2 * n1[..., None]) * steep
        if rid == "yeu_vuong":
            k = smooth(1.0, -1.0, rounded_box(X, Y, 148, 101, 70, 36, 2))[..., None]
            tile = 0.9 + 0.1 * ((np.floor(X / 3) + np.floor(Y / 3)) % 2)[..., None]
            c = c * (1 - k) + _rgb((0.40, 0.36, 0.34)) * tile * k
        col += c * w[..., None]
    col /= wsum[..., None]
    out = (0.25 * smooth(0.0, -8.0, np.minimum.reduce([X - X0, X1 - X, Y - Y0, Y1 - Y])))[..., None]
    col = col * (1 - out) + _rgb((0.36, 0.38, 0.34)) * out
    # đá và tuyết trên núi bao quanh
    rim_rock = (smooth(14, 24, H) * (1 - m["huyen_tinh"]) * (1 - m["yeu_vuong"]))[..., None]
    col = col * (1 - rim_rock) + _rgb((0.48, 0.47, 0.45)) * rim_rock
    rim_snow = smooth(33, 37, H + 3 * n1)[..., None]
    col = col * (1 - rim_snow) + _rgb((0.92, 0.94, 0.97)) * rim_snow

    _fields(g, col, n2)
    # đường
    road = np.full(H.shape, np.inf)
    for rd in ROADS:
        d, _, _ = g.along(rd["pts"], rd["w"])
        k = smooth(rd["w"] / 2, rd["w"] / 2 - 0.6, d)[..., None] * (0.85 + 0.15 * n2[..., None])
        col = col * (1 - k) + _rgb(ROAD_COLOR[rd["kind"]]) * k
        if rd["kind"] == "ray":
            rail = (np.abs(d - 0.7) < 0.14)[..., None]                  # hai thanh ray cách tim 0.7 m
            col = np.where(rail, _rgb((0.28, 0.20, 0.14)), col)
        road = np.minimum(road, d - rd["w"] / 2)
    # mặt bằng doanh trại: sân đất
    x0, y0, x1, y1 = _CAMP
    yard = smooth(1.0, -1.0, rounded_box(X, Y, (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0 - 2, y1 - y0 - 2, 3))
    yard *= 0.75 + 0.25 * smooth(-0.2, 0.4, n1)
    col = col * (1 - yard[..., None]) + _rgb((0.66, 0.56, 0.40)) * yard[..., None]
    k = smooth(1.0, -1.0, rounded_box(X, Y, -151, -154, 40, 20, 3))[..., None]
    col = col * (1 - k) + _rgb((0.64, 0.55, 0.40)) * k

    # nước
    water = np.zeros(H.shape)
    for r in RIVERS:
        d, _, _ = g.along(brook_course(r)["pts"] if "brook" in r else r["pts"], r["half"] + 2)
        w = smooth(r["half"], r["half"] - 1.2, d)
        water = np.maximum(water, w)
    for lk in LAKES:
        water = np.maximum(water, smooth(lk["r"], lk["r"] - 1.5, lake_dist(X, Y, lk)))
    deep = smooth(0.0, 0.6, water)
    wc = _rgb((0.24, 0.48, 0.62)) * (1 - deep[..., None] * 0.25) + _rgb((0.16, 0.36, 0.52)) * deep[..., None] * 0.25
    col = col * (1 - water[..., None]) + wc * water[..., None]
    # bọt ở thác và chỗ suối dốc
    foam = np.zeros(H.shape)
    for fx, fy, _ in FALLS:
        foam = np.maximum(foam, smooth(5.0, 1.5, np.hypot(X - fx, Y - fy)))
    foam = np.maximum(foam, water * smooth(0.6, 1.4, slope))
    foam *= 0.7 + 0.3 * n2
    col = col * (1 - foam[..., None]) + _rgb((0.90, 0.95, 0.98)) * foam[..., None]
    # dung nham
    dc, dfl = _lava_dist(g)
    wig = 0.5 * fbm(X, Y, 3, 95, 2)
    lava = np.maximum(smooth(LAVA_CHASM["half"] - 0.5, LAVA_CHASM["half"] - 1.8, dc + wig),
                      smooth(1.1, 0.4, dfl + wig) * smooth(-0.6, 0.2, fbm(X, Y, 6, 96, 2)))
    v = VOLCANO
    lava = np.maximum(lava, smooth(v["lava"], v["lava"] - 1.5, np.hypot(X - v["x"], Y - v["y"]) + 2 * wig))
    crust = smooth(0.2, 0.6, fbm(X, Y, 4, 97, 2))[..., None]
    lc = _rgb((1.0, 0.45, 0.10)) * (1 - crust) + _rgb((0.55, 0.12, 0.05)) * crust
    col = col * (1 - lava[..., None]) + lc * lava[..., None]
    return np.clip(col, 0, 1), dict(water=water, lava=lava, foam=foam, road=road, slope=slope)


def _lava_dist(g):
    if "lava" not in g.cache:
        c = LAVA_CHASM
        dc, _, _ = g.along(c["pts"], c["half"] + 20)
        dfl = np.full(g.X.shape, np.inf)
        for f in LAVA_FLOWS:
            d, _, _ = g.along(f, 20)
            dfl = np.minimum(dfl, d)
        g.cache["lava"] = (dc, dfl)
    return g.cache["lava"]


def _fields(g, col, n2):
    """Ruộng linh mễ, Đồng Linh Thảo (chấm hoa), vườn anh đào (nền hồng nhạt)."""
    X, Y = g.X, g.Y
    # ruộng: các thửa xen màu, có bờ
    k = smooth(1.0, -1.0, rounded_box(X, Y, *FIELDS, 2))
    yy = Y + 2.5 * fbm(X, Y, 14, 93, 2)
    xx = X + 3.0 * fbm(X, Y, 10, 94, 2)
    stripe = (np.floor(yy / 4.5) + np.floor(xx / 12)) % 3
    fc = np.where(stripe[..., None] == 0, _rgb((0.55, 0.72, 0.36)),
                  np.where(stripe[..., None] == 1, _rgb((0.42, 0.62, 0.40)), _rgb((0.62, 0.74, 0.42))))
    bund = ((np.abs((yy % 4.5) - 2.25) > 1.95) | (np.abs((xx % 12) - 6) > 5.7))[..., None]
    fc = np.where(bund, _rgb((0.50, 0.46, 0.32)), fc)
    col[:] = col * (1 - k[..., None]) + fc * k[..., None]
    # đồng linh thảo: nền cỏ sáng, chấm hoa trắng, lam, tím
    k = smooth(4.0, -4.0, rounded_box(X, Y, *FLOWERS, 12))
    col[:] = col * (1 - k[..., None] * 0.6) + _rgb((0.56, 0.74, 0.40)) * k[..., None] * 0.6
    r = vnoise(X, Y, 0.9, 41)
    for thr, c in [(0.78, (0.95, 0.95, 0.92)), (0.70, (0.55, 0.70, 0.95)), (0.62, (0.80, 0.60, 0.92))]:
        dot = (r > thr) & (k > 0.5)
        col[dot] = _rgb(c)
        r = vnoise(X + 13, Y - 7, 0.9, 42 + int(thr * 100))
    # chấm hoa rải rác khắp Thần Thảo Cốc
    m = smooth(-4, 4, g.region_sdf("than_thao"))
    dot = (vnoise(X, Y, 1.1, 51) > 0.86) & (m > 0.5)
    col[dot] = _rgb((0.96, 0.86, 0.40))
    for cx, cy, rr in CHERRY:
        k = smooth(rr + 4, rr - 6, np.hypot(X - cx, Y - cy))[..., None] * 0.5
        col[:] = col * (1 - k) + _rgb((0.86, 0.66, 0.72)) * k
    for cx, cy, rr in MUSHROOM_GROVES:
        k = smooth(rr + 3, rr - 4, np.hypot(X - cx, Y - cy))[..., None] * 0.45
        col[:] = col * (1 - k) + _rgb((0.46, 0.40, 0.42)) * k


# ================================================================== cây

def tree_density(g, H, masks):
    """Xác suất có cây ở mỗi điểm lưới rải, theo kiểu cây (khoảng cách lưới trong TREE_KINDS)."""
    X, Y = g.X, g.Y
    m = region_masks(g, 4.0)
    n = fbm(X, Y, 30, 61, 3)
    clear = (smooth(1.0, 4.0, masks["road"]) * smooth(0.05, 0.0, masks["water"])
             * smooth(1.4, 0.9, masks["slope"]) * smooth(0.05, 0.0, masks["lava"]))
    pads = np.ones(H.shape)
    for p in PADS:
        pads *= smooth(-2.0, 6.0, rounded_box(X, Y, p["x"], p["y"], p["w"], p["h"], 3))
    clear *= pads
    x0, y0, x1, y1 = _CAMP
    clear *= smooth(-2.0, 8.0, rounded_box(X, Y, (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, 2))
    lake = np.ones(H.shape)
    for lk in LAKES:
        lake *= smooth(lk["r"] + 1, lk["r"] + 5, lake_dist(X, Y, lk))
    clear *= lake
    clear *= smooth(-1.0, 2.0, sect_dist(X, Y))     # trong tông môn đã có cảnh riêng
    fields = smooth(-2, 6, rounded_box(X, Y, *FIELDS, 2)) * smooth(-2, 8, rounded_box(X, Y, *FLOWERS, 12))
    dq = np.hypot(X - QUARRY["x"], Y - QUARRY["y"])
    out = {}
    ruins = smooth(10, 20, np.hypot(X + 121, Y - 15)) * smooth(14, 24, np.hypot(X + 124, Y + 30))
    out["co_thu"] = m["van_yeu"] * 0.9 * ruins * smooth(-0.3, 0.1, n + 0.5) * clear
    cay = (0.6 * m["tien_phong_doanh"] * smooth(-0.35, 0.05, n) + 0.42 * m["than_thao"] * smooth(-0.3, 0.1, n) * fields
           + 0.16 * m["bach_duoc"] * smooth(-0.2, 0.2, n))
    out["cay"] = cay * clear * smooth(8, 4, H)
    e = np.minimum.reduce([X - X0, X1 - X, Y - Y0 + 16, Y1 - Y])    # phía nam: rừng thông nằm ngoài ranh thế giới
    rim = smooth(26, 10, e) * smooth(30, 22, H)
    out["thong"] = (np.maximum(rim * 0.55, 0.30 * m["linh_thach"] * smooth(20, 30, dq) * smooth(26, 18, H))
                    + 0.45 * m["huyen_tinh"] * smooth(24, 16, H)) * clear * (1 - m["yeu_vuong"]) \
        * (1 - m["huyet_thu"])
    cher = np.zeros(H.shape)
    for cx, cy, rr in CHERRY:
        cher = np.maximum(cher, smooth(rr, rr - 6, np.hypot(X - cx, Y - cy)))
    out["anh_dao"] = 0.75 * cher * clear
    out["cay_kho"] = 0.18 * m["huyet_thu"] * clear + 0.08 * m["yeu_vuong"] * clear * smooth(20, 10, H)
    gr = np.zeros(H.shape)
    for cx, cy, rr in MUSHROOM_GROVES:
        gr = np.maximum(gr, smooth(rr, rr - 6, np.hypot(X - cx, Y - cy)))
    out["nam"] = 0.7 * gr * clear
    out["co_thu"] *= 1 - cher
    out["cay"] *= (1 - cher) * (1 - gr)
    return out
