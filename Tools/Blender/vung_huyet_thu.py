"""Huyết Thú Nguyên (vùng mã 7): hoang mạc đá đỏ phía đông tông môn (Luyện Khí 8 – Trúc Cơ 1).

Mặt bằng theo quy_hoach.py: cao nguyên đất đỏ có mặt bàn đá (màu đất đỏ nứt, vách đá đỏ: the_gioi_dat theo thuộc tính
biome), Sa Nguyên cát phẳng có cồn quanh (164, −28), Hẻm Núi Cốt Thú chạy chéo từ tây bắc xuống đông nam, ba bộ xương
thú khổng lồ vùi trong cát, đầu lâu và xương vụn rải rác, cột đá đỏ phong hoá, cây khô (the_gioi_dat.nature theo mật
độ "cay_kho"), trạm nghỉ của thợ săn cạnh truyền tống trận Sa Nguyên. Phía bắc là cầu đá sang Yêu Vương Điện (dựng
trong vung_yeu_vuong.py), phía tây là cầu đá cổng đông tông môn (chỉ để nhìn, bên kia là kết giới).

Hàm build(D) nhận module the_gioi_dat.
"""
import random

import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q

STELE = (122.0, 15.0)
SKULLS = [(146.0, -12.0, 1.3), (174.0, 40.0, 1.1), (120.0, -48.0, 0.9), (196.0, -30.0, 1.4), (168.0, 4.0, 1.0)]
BONES = [(150.0, -46.0), (128.0, 2.0), (190.0, 12.0), (160.0, 44.0), (178.0, -48.0), (140.0, 22.0), (198.0, -16.0)]
SPIRES = [(118.5, 28.5, 6.0), (182.0, 16.0, 5.0), (192.0, -36.0, 7.0), (116.0, -22.0, 5.5), (170.0, 52.0, 4.5),
          (200.0, 30.0, 6.5)]
CAMP = (150.0, -24.0)

PLACES = [
    ("truyền tống trận Sa Nguyên", 156.0, -20.0),
    ("truyền tống trận Hẻm Cốt Thú", 136.0, 50.0),
    ("Sa Nguyên", 164.0, -40.0),
    ("bãi Cốt Lang", 152.0, 24.0),
    ("bãi Huyết Thú", 186.0, -2.0),
    ("bia trấn vực Huyết Thú", 122.0, 11.5),
    ("đầu cầu sang Yêu Vương Điện", 142.0, 54.0),
    ("trạm thợ săn", 148.0, -28.0),
]


def build(D):
    for x, y in ((156.0, -20.0), (136.0, 50.0)):
        D.teleport(x, y)
    D.place("Bia trấn vực", KT.stele, *STELE, None, 0, 1.0)

    # bộ xương thú khổng lồ (dựng thẳng theo đường sống lưng), đầu lâu, xương vụn
    for k, s in enumerate(s for s in Q.STRUCTURES if s["kind"] == "skeleton"):
        x, y = s["pts"][len(s["pts"]) // 2]
        D.CLEAR.append(D.rect(x, y, s["size"] * 1.4, s["size"] * 1.1))
        # đầu của bộ xương lớn là Cự Long Cốt (canh_dinh.py)
        D.direct(lambda s=s, k=k: KV.skeleton(f"bộ xương {k}", s["pts"], s["size"], D.terrain, seed=k * 10, head_too=k > 0), x, y)
    for k, (x, y, sc) in enumerate(SKULLS):
        D.place(f"Đầu lâu thú {k % 2}", lambda k=k: KV.skull(k % 2), x, y, D.terrain(x, y) - 0.15, 70 * k, sc)
    for k, (x, y) in enumerate(BONES):
        D.place(f"Đống xương {k % 3}", lambda k=k: KV.bone_pile(k % 3), x, y, None, 50 * k, 1.0, occlude=False,
                block=False)
    for k, (x, y, h) in enumerate(SPIRES):
        D.place(f"Cột đá đỏ {k}", lambda k=k, h=h: KV.red_spire(k, h), x, y, D.terrain(x, y) - 0.3, 35 * k, 1.0)

    # trạm thợ săn: hai lều vải đỏ bạc màu, lửa trại, hàng hoá, đuốc
    cx, cy = CAMP
    D.CLEAR.append(D.rect(cx, cy, 8.0, 6.0))
    D.YARDS.append((cx, cy, 14.0, 10.0, 3.0, 0.5))
    D.place("Lều thợ săn", lambda: KT.ridge_tent(KT.CANVAS_RED(), seed=4), cx - 4.0, cy + 2.0, None, 10, 1.0)
    D.place("Lều thợ săn", lambda: KT.ridge_tent(KT.CANVAS_RED(), seed=4), cx + 3.5, cy + 3.0, None, -15, 1.0)
    D.place("Lửa trại 0", lambda: KT.campfire(seed=0), cx, cy - 1.0, None, 0, 1.0)
    D.place("Hàng tiếp tế 1", lambda: KT.crate_pile(seed=1), cx + 6.0, cy - 1.5, None, 20, 1.0)
    D.place("Xe kéo 1", lambda: KT.cart(seed=1), cx - 7.0, cy - 2.0, None, 30, 1.0)
    for x, y in ((cx - 2.5, cy - 4.5), (cx + 2.5, cy - 4.5)):
        D.place("Đuốc trại", KT.torch_post, x, y, None, 0, 1.0)

    # cầu đá cổng đông tông môn: đi được tới cổng chuyển cảnh sang tông môn (quy_hoach.PORTALS)
    b = next(b for b in Q.BRIDGES if b["a"] == (88, -44))
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu đá cổng đông", kind="da", rise=1.2)
    rnd = random.Random(21)
    for k in range(8):
        x, y = 164 + rnd.uniform(-16, 16), -28 + rnd.uniform(-12, 12)
        if abs(x - 156) < 4 and abs(y + 20) < 4:
            continue
        D.place(f"Đá đỏ {k % 3}", lambda k=k: KV.red_rock(k % 3), x, y, None, rnd.uniform(0, 360), rnd.uniform(0.8, 1.4),
                occlude=False, block=False)
