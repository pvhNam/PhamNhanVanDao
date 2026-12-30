"""Bách Dược Sơn (vùng mã 4): đồi dược liệu phía đông nam, ruộng bậc thang trồng thuốc (Luyện Khí 4–7).

Mặt bằng theo quy_hoach.py: đồi dâng dần lên đỉnh (192, −112), địa hình bậc thang 2,6 m (bậc đá tự đặt chỗ đường cắt
qua bờ bậc, the_gioi_dat.road_stairs); Dược Các trên nền san phẳng (176, −92) cùng lò đan, kệ thuốc, luống thảo dược;
Hồ Linh Dược (134, −128) có sen, chòi nghỉ và cầu ván ra hồ (Hồ Quy, tinh anh, sống dưới hồ); rừng nấm khổng lồ phía
nam (the_gioi_dat.nature theo mật độ "nam"); suối thác Bách Dược (suối đá từ mạch nước trên đỉnh đồi, từng bậc vũng
nước và thác ngắn, quy_hoach.brook_course) đổ xuống hồ, cầu gỗ chỗ suối cắt đường; đèo phía bắc (x 180) sang Huyết Thú.

Hàm build(D) nhận module the_gioi_dat.
"""
import math

import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q
import tong_mon_parts as T

TELEPORT = (159.5, -99.5)       # trên bãi cỏ phía nam đường (mặt bằng riêng ở quy_hoach.PADS): sát đường thì trên màn hình đài đè lên đường
STELE = (130.0, -86.0)
HALL = (176.0, -91.0)
LOTUS = [(124, -121), (127, -118), (122, -126), (141, -118), (144, -121), (139, -137), (130, -140), (126, -137),
         (146, -132), (121, -132), (135, -116), (148, -126)]

PLACES = [
    ("truyền tống trận Bách Dược", *TELEPORT),
    ("trước Dược Các", 176.0, -98.0),
    ("chòi bờ Hồ Linh Dược", 134.0, -108.0),
    ("trong chòi bờ hồ", 133.0, -103.0),
    ("trong Dược Các", 176.0, -91.0),
    ("rừng nấm", 168.0, -146.0),
    ("bãi Dược Xà", 114.0, -142.0),
    ("chân thác Bách Dược", 167.5, -121.5),
    ("đầu cầu ván ra hồ", 127.0, -117.0),
    ("đường qua nhà dược nông", 152.3, -98.0),
    ("bia trấn vực Bách Dược", 130.0, -89.5),
    ("đèo sang Huyết Thú", 177.5, -65.0),
]


def herb_terraces(D):
    """Luống thảo dược nằm dọc theo các bậc ruộng thang quanh đỉnh đồi: chỉ đặt ở mặt bậc phẳng, xa đường, xoay theo
    đường đồng mức."""
    hx, hy = Q.HILL
    gl = D.G["land"]
    road = D.G["masks"]["road"]
    water = D.G["masks"]["water"]
    step = 3.6
    count = 0
    for j in range(int(120 / step)):
        for i in range(int(120 / step)):
            rnd = D.cell_rnd(620, i, j)
            x = hx - 60 + (i + 0.5 + rnd.uniform(-0.2, 0.2)) * step
            y = hy - 60 + (j + 0.5 + rnd.uniform(-0.2, 0.2)) * step
            d = math.hypot(x - hx, y - hy)
            if not (14.0 < d < 58.0) or rnd.random() > 0.55 or D.sample(gl, road, x, y) < 2.5:
                continue
            if any(D.sample(gl, water, x + dx, y + dy) > 0.02 for dx, dy in ((0, 0), (-3, 0), (3, 0), (0, -2.4), (0, 2.4))):
                continue        # cách suối đá một quãng
            if not D.W.inside(D.W.region("bach_duoc")["poly"], x, y) or math.hypot(x - HALL[0], y - HALL[1]) < 13:
                continue
            if math.hypot(x - TELEPORT[0], y - TELEPORT[1]) < 5:
                continue        # mặt bằng của đài truyền tống trận
            zs = [D.terrain(x + dx, y + dy) for dx, dy in ((-1.8, 0), (1.8, 0), (0, -1.0), (0, 1.0))]
            if max(zs) - min(zs) > 0.25:
                continue
            yaw = math.degrees(math.atan2(y - hy, x - hx)) + 90.0
            v = rnd.randrange(3)
            D.place(f"Luống thuốc {v}", lambda v=v: KV.herb_bed(v), x, y, min(zs) + 0.0, yaw, 1.0, occlude=D.GHOST)
            count += 1
    return count


def build(D):
    # Dược Các: lầu hai tầng mái ngọc trên nền san phẳng, sân đất nện, lò đan, kệ thuốc, chum ngọc
    cx, cy = HALL
    D.CLEAR.append(D.rect(cx, cy, 11.0, 9.0))
    D.YARDS.append((cx, cy - 2.0, 22.0, 16.0, 4.0, 0.7))
    D.place("ArtifactPavilion", D.kit("ArtifactPavilion"), cx, cy + 2.0, None, 0, 1.7)
    D.place("Lò luyện đan", KV.alchemy_furnace, cx - 6.0, cy - 6.0, None, 0, 1.0)
    D.place("AlchemyCauldron", D.kit("AlchemyCauldron"), cx + 6.5, cy - 5.5, None, 0, 1.6)
    D.place("HerbShelf", D.kit("HerbShelf"), cx + 9.0, cy - 1.0, None, -90, 1.5)
    D.place("JadePots", D.kit("JadePots"), cx - 9.5, cy - 1.5, None, 90, 1.5)
    for x in (cx - 3.0, cx + 3.0):
        D.place("StoneLantern", D.kit("StoneLantern"), x, cy - 8.5, None, 0, 1.3)
    D.place("Bia trấn vực", KT.stele, *STELE, None, 0, 1.0)
    D.teleport(*TELEPORT)

    # nhà tranh của dược nông
    for k, (x, y) in enumerate(((148.0, -102.0), (156.0, -134.0))):
        D.CLEAR.append(D.rect(x, y, 6.0, 5.0))
        D.place(f"Nhà dược nông {k}", lambda k=k: T.hut("Nhà dược nông", 0, 0, 0, 6.5, 4.6, seed=31 + k), x, y, None,
                0, 1.0)
        D.place("Đống củi", lambda: T.woodpile("Đống củi", 0, 0, 0, seed=24), x - 4.6, y + 0.5, None, 90, 1.0)
    D.place("Giá phơi 0", lambda: KT.drying_rack(seed=0), 152.6, -104.8, None, 0, 1.0)    # chừa đường lên Dược Các
    D.place("Giá phơi 1", lambda: KT.drying_rack(seed=1), 161.5, -136.0, None, 0, 1.0)

    # Hồ Linh Dược: sen, chòi nghỉ bờ bắc, cầu ván ra hồ
    lk = Q.LAKES[0]
    for k, (x, y) in enumerate(LOTUS):
        D.place("Lotus", D.kit("Lotus"), x, y, lk["level"] + 0.01, 37 * k, 1.5, occlude=False, block=False)
    # chòi quay mặt ra hồ, đất phía trước thấp hơn sàn hơn 2 m: móng đá, lan can phía hồ, lối lên ở thềm đất phía sau;
    # móng không rộng hết bệ, chừa bậc đá của đường chạy sát bên đông
    D.place("Chòi bờ hồ", lambda: KV.pavilion(door="sau", base=(2.0, -1.6, 0.75)), 134.0, -104.5, None, 0, 1.7)
    # cầu ván đi được: chân cầu ở chỗ bờ cao hơn mặt hồ không quá 0,4 m (mặt cầu ngang bờ), chìa ra hồ 7,5 m
    y = -110.5
    while D.terrain(127.0, y) > lk["level"] + 0.4:
        y -= 0.25
    D.walk_bridge((127.0, y), (127.0, y - 7.5), 2.0, "cầu ván ra hồ", pier=True)

    # cầu gỗ chỗ suối thác cắt qua đường lên truyền tống trận
    b = next(b for b in Q.BRIDGES if b["note"] == "cầu gỗ qua suối thác Bách Dược")
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu gỗ suối thác")

    # luống thảo dược trên các bậc ruộng thang
    n = herb_terraces(D)
    print(f"[the_gioi] Bách Dược Sơn: {n} luống thuốc", flush=True)

    # cầu gỗ qua Suối Dược phía bắc (bên kia là kết giới, chỉ để nhìn) đã dựng trong vung_than_thao
