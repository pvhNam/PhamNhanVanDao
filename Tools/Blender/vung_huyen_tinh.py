"""Huyền Tinh Sơn Mạch (vùng mã 6): núi tuyết sau lưng tông môn, tinh thể tím (Luyện Khí 7–9).

Mặt bằng theo quy_hoach.py: núi dâng dần lên phía bắc, chân núi thành bậc, tuyết trên cao (màu đất theo độ cao), Thác
Vân Vụ và suối trên núi, các đình nghỉ chân dọc đường hậu sơn, chùm tinh thể tím. Phần núi phía nam (y dưới khoảng
150) camera nhìn thấy ô nền tông môn, nên tới giai đoạn 5 chỉ đi được trên dải núi tuyết phía bắc: truyền tống trận,
bia trấn vực, đình ngắm tuyết, cờ phướn và tinh thể tím đặt trên dải đó; phần phía nam vẫn dựng đủ để nhìn xuống.

Dải núi tuyết (từ trận môn Bắc của Hộ Sơn Đại Trận đi lên): lối đá từ trận môn lên sân lát quanh truyền tống trận
(đất san phẳng, quy_hoach.PADS), bãi Băng Linh có chùm tinh thể băng, Băng Tinh Các trên bệ đá ở bãi tuyết phía tây,
trạm nghỉ của tu sĩ (lều, lửa trại) ở phía đông.

Hàm build(D) nhận module the_gioi_dat.
"""
import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q
import sect_kit as K
import tong_mon_parts as T

TELEPORT = (0.0, 172.0)
STELE = (-22.0, 168.0)
RIDGE_CRYSTALS = [(-57.0, 174.0, 5.0), (31.0, 177.0, 6.0), (46.0, 165.0, 4.0), (-62.0, 165.0, 3.5),
                  (14.0, 163.0, 3.0)]
FLAGS = [((-10.0, 176.0), (-3.0, 179.0)), ((6.0, 179.0), (14.0, 176.0)), ((36.0, 169.0), (44.0, 171.0))]
PINES = [(-62.0, 177.0, 1.2), (-38.0, 180.0, 1.0), (-14.0, 183.0, 1.3), (14.0, 184.0, 1.1), (40.0, 181.0, 1.2),
         (64.0, 177.0, 1.0), (-57.0, 161.0, 0.9), (60.0, 161.0, 1.0), (-30.0, 176.0, 0.8), (50.0, 176.0, 0.9)]
ROCKS = [(-40.0, 165.0), (30.0, 163.0), (-8.0, 160.0), (-66.0, 170.0), (68.0, 168.0), (8.0, 178.0)]
PATH = [(-22.0, 166.5), (-12.0, 168.5), (0.0, 169.6), (11.0, 169.0), (17.0, 167.2), (22.0, 164.4)]
# dải núi tuyết, thêm 20/12/2026: dựng sau mọi thứ ở trên (số hiệu vật che của vùng chỉ lệch từ đây trở đi)
SQUARE = (0.0, 171.0, 6.0, 4.5)                     # sân lát quanh truyền tống trận: tâm, nửa rộng, nửa sâu
ARRIVE_PATH = [(4.0, 155.0), (3.6, 159.5), (2.6, 163.5), (1.2, 166.8)]     # trận môn Bắc → sân trận
SHRINE = (-42.0, 174.0)                             # Băng Tinh Các: tâm bệ đá 12 x 8 m, bậc mặt nam
SHRINE_PATH = [(-22.0, 166.5), (-29.0, 166.0), (-36.0, 166.4), (-42.0, 167.6)]
CAMP = (56.0, 170.0)                                # trạm nghỉ của tu sĩ
ICE = [(-10.0, 157.5, 2.6), (15.0, 159.0, 3.2), (12.0, 163.5, 2.2), (-3.5, 162.0, 1.8), (-14.0, 161.0, 2.0)]
MORE_PINES = [(-66.0, 166.0, 1.1), (-50.0, 181.0, 1.0), (-22.0, 179.0, 0.9), (28.0, 180.5, 1.0), (70.0, 165.0, 1.1),
              (68.0, 176.0, 0.9), (-60.0, 183.0, 1.0), (46.0, 182.5, 0.9)]
MORE_ROCKS = [(-52.0, 162.0), (-27.0, 159.5), (34.0, 159.0), (66.0, 162.0), (-15.0, 175.0), (40.0, 165.0)]
MORE_FLAGS = [((-54.0, 178.0), (-47.0, 180.0)), ((26.0, 176.0), (33.0, 178.0)), ((48.0, 176.0), (55.0, 178.0))]

PLACES = [
    ("truyền tống trận Huyền Tinh", 0.0, 172.0),
    ("bia trấn vực Huyền Tinh", -22.0, 164.5),
    ("bãi Băng Linh", 6.0, 158.0),
    ("dải tuyết phía tây", -50.0, 168.0),
    ("dải tuyết phía đông", 48.0, 172.0),
    ("đình ngắm tuyết", 22.0, 169.8),
]


def build(D):
    D.teleport(*TELEPORT)
    D.place("Bia trấn vực", KT.stele, *STELE, None, 0, 1.0)
    D.CLEAR.append(D.rect(22.0, 171.0, 4.5, 4.5))
    D.place("Đình ngắm tuyết", lambda: KV.pavilion(K.ROOF_TEAL, seed=3, door="bậc ngoài", base=(1.3, -1.6, 1.6)), 22.0,
            171.5, None, 0, 1.6)
    # sườn tuyết trước đình dốc xuống: bậc đá dài từ mép bệ xuống tới mặt đất. Không phải vật che, để số hiệu của các vật
    # dựng sau giữ nguyên
    x, y1, z1 = 22.0, 171.5 - 1.6 * 1.6, D.terrain(22.0, 171.5) + 1.6 * 0.35
    run = 0.5
    while z1 - D.terrain(x, y1 - run) > 0.85 * run:
        run += 0.05
    y0, z0 = y1 - run, D.terrain(x, y1 - run)
    D.direct(lambda: T.stair_run("bậc đường đình ngắm tuyết", (x, y0), (0.0, 1.0), run, z0, z1, 2.2, cheek=0.35), x, y0,
             occlude=False)
    # dải bậc hết đúng ở mép bệ: lấn vào trong thì tới mép vẫn còn thấp hơn mặt bệ, luật "mép bệ" chặn mất lối vào
    poly, p0, d, length = D._strip((x, y0), (x, y1), 1.1, 0.3, 0.02)
    D.RAMPS.append((poly, p0, d, length, z0, z1))
    # đình nghỉ chân dọc đường hậu sơn (phần núi phía nam, nhìn từ trên xuống)
    for k, s in enumerate(s for s in Q.STRUCTURES if s["kind"] == "pavilion"):
        D.CLEAR.append(D.rect(s["x"], s["y"], s["w"] / 2 + 2, s["w"] / 2 + 2))
        D.place("Đình nghỉ chân", lambda: KV.pavilion(K.ROOF_TEAL, seed=3), s["x"], s["y"], None, 0, s["w"] / 3.2)
    # chùm tinh thể tím
    for k, s in enumerate(s for s in Q.STRUCTURES if s["kind"] == "crystal" and s["color"] == "tim"):
        D.place(f"Tinh thể tím {k}", lambda s=s, k=k: KV.crystal_cluster("tim", s["h"] * 0.8, seed=80 + k), s["x"],
                s["y"], None, 40 * k, 1.0)
    for k, (x, y, h) in enumerate(RIDGE_CRYSTALS):
        D.place(f"Tinh thể tím dải {k}", lambda h=h, k=k: KV.crystal_cluster("tim", h, seed=90 + k), x, y, None,
                30 * k, 1.0)
    # cờ phướn cầu phúc dọc dải núi tuyết
    for k, (a, b) in enumerate(FLAGS):
        D.direct(lambda k=k, a=a, b=b: KV.prayer_flags(f"cờ phướn {k}", a, b, D.terrain(*a), D.terrain(*b), seed=k),
                 (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, occlude=False)
    for x, y in ((-4.0, 167.5), (4.0, 167.5)):
        D.place("StoneLantern", D.kit("StoneLantern"), x, y, None, 0, 1.3)
    # lối đá từ bia qua trận tới đình, thông tuyết, đá
    D.direct(lambda: KT.paved_path("lối đá dải tuyết", PATH, 2.2, D.terrain), PATH[0][0], PATH[0][1], occlude=False)
    for x, y in PATH:
        D.PAVED.append(D.rect(x, y, 2.0, 1.6))
    for k, (x, y, s) in enumerate(PINES):
        D.place("Pine", D.kit("Pine"), x, y, None, 47 * k, s)
    for k, (x, y) in enumerate(ROCKS):
        D.place(f"Đá {k % 3}", lambda k=k: T.rock_cluster(70 + k % 3), x, y, None, 60 * k, 1.4, occlude=False,
                block=False)
    build_snow_ridge(D)


def build_snow_ridge(D):
    """Dải núi tuyết đi được: sân trận, lối từ trận môn Bắc, bãi Băng Linh, Băng Tinh Các, trạm nghỉ phía đông."""
    # sân lát quanh truyền tống trận, đèn đá và cờ ở hai góc bắc
    sx, sy, hx, hy = SQUARE
    D.CLEAR.append(D.rect(sx, sy, hx + 1.5, hy + 1.5))
    D.direct(lambda: KT.paved_square("sân trận Huyền Tinh", sx, sy, hx, hy, D.terrain), sx, sy, occlude=False)
    D.PAVED.append(D.rect(sx, sy, hx, hy))
    for s in (-1, 1):
        D.place("StoneLantern", D.kit("StoneLantern"), sx + s * 4.5, sy + hy - 0.9, None, 0, 1.3)
        D.place("Cờ sân trận", lambda: KT.war_banner((0.12, 0.3, 0.36), seed=7), sx + s * (hx + 0.8), sy + hy - 0.4,
                None, 0, 1.0)
    # lối đá từ trận môn Bắc lên sân trận, đèn lồng hai bên
    D.direct(lambda: KT.paved_path("lối đá từ trận môn Bắc", ARRIVE_PATH, 2.0, D.terrain), *ARRIVE_PATH[0],
             occlude=False)
    for x, y in ARRIVE_PATH:
        D.PAVED.append(D.rect(x, y, 1.8, 1.6))
    for x, y in ((6.3, 159.6), (0.4, 163.9)):
        D.place("PathLantern", D.kit("PathLantern"), x, y, None, 0, 1.2)
    # bãi Băng Linh: chùm tinh thể băng quanh lối lên
    for k, (x, y, h) in enumerate(ICE):
        D.place(f"Tinh thể băng {k}", lambda h=h, k=k: KV.crystal_cluster("xanh_bang", h, seed=120 + k), x, y, None,
                50 * k, 1.0)
    # Băng Tinh Các trên bệ đá (đất đã san phẳng), lư hương, sư tử đá, đèn đá; lối đá nối từ bia trấn vực
    mx, my = SHRINE
    D.CLEAR.append(D.rect(mx, my - 1.0, 9.0, 8.0))
    z0 = D.terrain(mx, my)
    D.direct(lambda: KT.stone_platform("bệ Băng Tinh Các", mx, my, 12.0, 8.0, 1.0, z0, 3.2, D.FLOORS, D.RAMPS), mx,
             my - 4.0)
    D.place("Băng Tinh Các", D.kit("ArtifactPavilion"), mx, my + 0.8, z0 + 1.0, 0, 1.1)
    D.place("IncenseUrn", D.kit("IncenseUrn"), mx, my - 7.4, None, 0, 1.5)
    for s in (-1, 1):
        D.place("GuardianLion", D.kit("GuardianLion"), mx + s * 3.0, my - 6.2, None, 0, 1.3)
        D.place("StoneLantern", D.kit("StoneLantern"), mx + s * 5.2, my - 5.8, None, 0, 1.3)
    D.direct(lambda: KT.paved_path("lối đá Băng Tinh Các", SHRINE_PATH, 2.0, D.terrain), *SHRINE_PATH[0],
             occlude=False)
    for x, y in SHRINE_PATH:
        D.PAVED.append(D.rect(x, y, 1.8, 1.6))
    # trạm nghỉ của tu sĩ: hai lều, lửa trại, hàng tiếp tế, đuốc
    cx, cy = CAMP
    D.CLEAR.append(D.rect(cx, cy, 9.0, 6.0))
    D.YARDS.append((cx, cy, 16.0, 10.0, 3.0, 0.5))
    D.place("Lều tu sĩ", lambda: KT.ridge_tent(KT.CANVAS_BLUE(), seed=5), cx + 0.5, cy + 4.0, None, 8, 1.0)
    D.place("Lều tu sĩ", lambda: KT.ridge_tent(KT.CANVAS_BLUE(), seed=5), cx + 7.0, cy + 0.5, None, -80, 1.0)
    D.place("Lửa trại 0", lambda: KT.campfire(seed=0), cx - 2.0, cy - 1.5, None, 0, 1.0)
    D.place("Hàng tiếp tế 2", lambda: KT.crate_pile(seed=2), cx + 5.5, cy - 4.0, None, 15, 1.0)
    for x, y in ((cx - 5.5, cy + 2.5), (cx + 3.5, cy - 4.5)):
        D.place("Đuốc trại", KT.torch_post, x, y, None, 0, 1.0)
    # thông, đá, cờ phướn thêm dọc dải
    for k, (x, y, s) in enumerate(MORE_PINES):
        D.place("Pine", D.kit("Pine"), x, y, None, 31 * k + 11, s)
    for k, (x, y) in enumerate(MORE_ROCKS):
        D.place(f"Đá {k % 3}", lambda k=k: T.rock_cluster(70 + k % 3), x, y, None, 45 * k + 20, 1.2, occlude=False,
                block=False)
    for k, (a, b) in enumerate(MORE_FLAGS):
        D.direct(lambda k=k, a=a, b=b: KV.prayer_flags(f"cờ phướn thêm {k}", a, b, D.terrain(*a), D.terrain(*b),
                                                      seed=10 + k),
                 (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, occlude=False)
