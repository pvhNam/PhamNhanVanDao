"""Linh Thạch Khoáng Động (vùng mã 5): khu mỏ linh thạch phía tây bắc, núi đá xám (Luyện Khí 5–8).

Mặt bằng theo quy_hoach.py: Bãi Khai Thác là mỏ lộ thiên hình phễu có bậc quanh (−124, 80), giữa mỏ là chùm linh
thạch khổng lồ; hai đường ray chạy theo thung lũng lên Động Linh Thạch (−180, 141) và vào Hầm Mỏ Cổ (−190, 86, bí cảnh,
ánh tím trong hầm); lán thợ mỏ, đống quặng, xe goòng, giá dụng cụ, giàn gỗ chống vách; tinh thạch xanh mọc rải rác trên
sườn núi. Đèo đá phía đông lên Huyền Tinh nằm trong vùng camera thấy ô nền tông môn (kết giới tới giai đoạn 5).

Hàm build(D) nhận module the_gioi_dat.
"""
import math
import random

import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q
import tong_mon_parts as T

TELEPORT = (-112.0, 78.0)
STELE = (-125.5, 60.0)
CRATES = [(-132, 90), (-116, 66), (-140, 84), (-166, 126)]
ORE = [(-134, 70), (-112, 90), (-138, 92), (-152, 100), (-170, 128), (-176, 90), (-160, 84), (-186, 132)]
CARTS = [(-150.5, 108.0, -45.0), (-168.0, 84.4, 3.0), (-139.0, 97.5, -45.0)]
PROPS = [(-160.0, 121.0, 135.0), (-156.0, 89.0, 180.0), (-178.0, 91.0, 180.0), (-143.0, 110.0, 135.0)]
TORCHES = [(-134.0, 76.0), (-140.0, 96.0), (-160.0, 116.0), (-172.0, 133.0), (-150.0, 86.5), (-178.0, 88.5),
           (-118.0, 88.0)]

PLACES = [
    ("truyền tống trận Linh Thạch", -112.0, 78.0),
    ("Bãi Khai Thác", -124.0, 72.0),
    ("bãi Tinh Thử", -162.0, 118.0),
    ("bãi Huyết Bức", -180.0, 150.0),
    ("cửa Động Linh Thạch", -178.0, 134.0),
    ("cửa Hầm Mỏ Cổ", -184.0, 86.0),
    ("bia trấn vực Linh Thạch", -125.0, 57.0),
    ("lán thợ mỏ", -108.0, 83.0),
]


def build(D):
    D.teleport(*TELEPORT)
    D.place("Bia trấn vực", KT.stele, *STELE, None, 0, 1.0)

    # đường ray theo hai đường "ray" của quy hoạch, xe goòng trên ray
    for k, rd in enumerate(r for r in Q.ROADS if r["kind"] == "ray"):
        D.direct(lambda k=k, rd=rd: KV.rail_track(f"đường ray {k}", rd["pts"], D.terrain), rd["pts"][0][0],
                 rd["pts"][0][1], occlude=False)
    for k, (x, y, yaw) in enumerate(CARTS):
        D.place(f"Xe goòng {k % 2}", lambda k=k: KV.mine_cart(k % 2), x, y, None, yaw, 1.0)

    # cửa hầm: Động Linh Thạch quay mặt về nam, Hầm Mỏ Cổ quay về đông
    D.CLEAR.append(D.rect(-180.0, 139.0, 7.0, 6.0))
    D.place("Cửa Động Linh Thạch", lambda: KV.mine_entrance(4.6, None, seed=1), -180.0, 141.5, None, 0, 1.5)
    D.CLEAR.append(D.rect(-188.0, 86.0, 6.0, 6.0))
    D.place("Cửa Hầm Mỏ Cổ", lambda: KV.mine_entrance(4.0, "tim", seed=2), -192.0, 86.0, None, 90, 1.4)

    # chùm linh thạch: khổng lồ giữa mỏ, nhỏ hơn rải trên sườn
    for k, s in enumerate(s for s in Q.STRUCTURES if s["kind"] == "crystal" and s["y"] > 50 and s["x"] < -74):
        h = s["h"] * (0.85 if k else 1.0)
        if k == 0:
            # chùm giữa mỏ là Linh Thạch Mẫu, dựng sau cùng (canh_dinh.py). Ở đây chỉ giữ số hiệu, chỗ chặn của chùm 9 m cũ để
            # cây đá dựng sau không xê dịch
            D.new_id(s["x"], s["y"])
            D.TM.WORLD_FOOT.append([(s["x"] + h * 0.28 * math.cos(math.tau * i / 10), s["y"] + h * 0.28 * math.sin(math.tau * i / 10))
                                    for i in range(10)])
            continue
        D.place(f"Chùm linh thạch {k}", lambda h=h, k=k: KV.crystal_cluster("xanh_bang", h, seed=60 + k), s["x"], s["y"],
                None, 25 * k, 1.0)

    # lán thợ mỏ, hàng hoá, quặng, dụng cụ, giàn chống, đuốc
    for k, s in enumerate(s for s in Q.STRUCTURES if s["kind"] == "house" and s["y"] > 50 and s["x"] < -74):
        D.CLEAR.append(D.rect(s["x"], s["y"], 6.0, 5.0))
        D.place(f"Lán thợ mỏ {k}", lambda k=k: T.hut("Lán thợ mỏ", 0, 0, 0, 6.0, 4.4, seed=51 + k), s["x"], s["y"], None,
                0, 1.0)
    for k, (x, y) in enumerate(CRATES):
        D.place(f"Hàng tiếp tế {k % 3}", lambda k=k: KT.crate_pile(seed=k % 3), x, y, None, 30 * k, 1.0)
    for k, (x, y) in enumerate(ORE):
        D.place(f"Đống quặng {k % 3}", lambda k=k: KV.ore_pile(k % 3, gems=k % 2 == 0), x, y, None, 45 * k, 1.0)
    D.place("Giá dụng cụ mỏ", KV.pick_rack, -135.5, 67.0, None, 0, 1.0)
    D.place("Giá dụng cụ mỏ", KV.pick_rack, -104.0, 85.0, None, 90, 1.0)
    for k, (x, y, yaw) in enumerate(PROPS):
        D.place("Giàn gỗ chống", KV.timber_prop, x, y, None, yaw, 1.0)
    for x, y in TORCHES:
        D.place("Đuốc trại", KT.torch_post, x, y, None, 0, 1.0)
    rnd = random.Random(9)
    for k in range(10):
        x, y = -124 + rnd.uniform(-15, 15), 80 + rnd.uniform(-15, 15)
        if abs(x + 124) < 5 and abs(y - 80) < 5:
            continue
        D.place(f"Đá {k % 3}", lambda k=k: T.rock_cluster(70 + k % 3), x, y, None, rnd.uniform(0, 360), 1.3,
                occlude=False, block=False)
