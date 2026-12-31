"""Kit vật riêng của sáu vùng sau (Thần Thảo Cốc, Bách Dược Sơn, Linh Thạch Khoáng Động, Huyền Tinh Sơn Mạch, Huyết Thú
Nguyên, Yêu Vương Điện). Cùng cách dựng với kit_the_gioi.py: hàm dựng mẫu dựng ở gốc toạ độ (mặt đất z = 0, mặt
trước quay về nam), hàm dựng thẳng nhận toạ độ thế giới và hàm độ cao zf(x, y).

    Thần Thảo Cốc   bù nhìn, giàn hoa, chuồng thỏ trắng không có: chỉ cảnh nông thôn
    Bách Dược Sơn   nấm khổng lồ, luống thảo dược, lò luyện đan ngoài trời
    Linh Thạch      đường ray, xe goòng, đống quặng, cửa hầm mỏ, chùm tinh thể, giàn gỗ chống
    Huyền Tinh      đình đá, chùm tinh thể tím, cờ phướn cầu phúc
    Huyết Thú       cây khô, bộ xương thú khổng lồ, đầu lâu, đống xương, cột đá đỏ
    Yêu Vương       tường thành đen, tháp đen, điện quỷ, tượng quỷ, chậu lửa, kết giới đỏ, dung nham, đá bazan
"""
import math
import random

from mathutils import Vector

import kit_the_gioi as KT
import sect_assets as A
import sect_kit as K
import tong_mon_parts as T
from sect_kit import TAU, add_mesh, blob, box, cyl, lathe, sphere, tube


# ------------------------------------------------------------------ vật liệu

def BONE():
    return K.simple((0.6, 0.55, 0.45), 0.75, grain=0.35, grain_scale=18, name="Bone")


def BONE_OLD():
    return K.simple((0.4, 0.35, 0.27), 0.85, grain=0.45, grain_scale=14, name="BoneOld")


def BASALT():
    return K.rock((0.05, 0.045, 0.045), moss=(0.2, 0.05, 0.02), moss_amount=0.12, scale=2.5, name="Basalt")


def RED_ROCK():
    return K.rock((0.36, 0.15, 0.08), moss=(0.5, 0.32, 0.18), moss_amount=0.35, scale=1.6, name="RedRock")


def DEMON_STONE():
    return KT.aged_blocks((0.075, 0.065, 0.065), moss=(0.14, 0.03, 0.02), course=(0.9, 0.42), name="DemonBlocks")


def DEMON_TRIM():
    return K.stone_blocks((0.12, 0.1, 0.1), name="DemonKerbStone")


def BLACK_LACQUER():
    return K.simple((0.03, 0.02, 0.02), 0.35, coat=0.4, name="BlackLacquer")


def LAVA_GLOW():
    return K.emissive((0.5, 0.12, 0.03), (1.0, 0.36, 0.06), 6.0, rough=0.6, glow_strength=6.0, name="LavaGlow")


def DEMON_RUNE():
    return K.emissive((0.4, 0.04, 0.02), (1.0, 0.12, 0.05), 3.0, glow_strength=3.0, name="DemonRune")


def BARRIER():
    m = K.emissive((0.6, 0.05, 0.04), (1.0, 0.15, 0.08), 1.6, rough=0.2, glow_strength=1.6, name="BarrierGlow")
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Alpha"].default_value = 0.45
    return m


def ICE_GEM():
    return K.emissive((0.1, 0.45, 0.6), (0.35, 0.85, 1.0), 0.8, rough=0.08, glow_strength=1.5, name="IceCrystal")


def VIOLET_GEM():
    return K.emissive((0.3, 0.1, 0.5), (0.7, 0.35, 1.0), 0.9, rough=0.08, glow_strength=1.6, name="VioletCrystal")


GEMS = {"xanh_bang": (ICE_GEM, (0.35, 0.85, 1.0)), "tim": (VIOLET_GEM, (0.7, 0.4, 1.0))}


@K.cached
def lava(name="LavaFlow"):
    """Dung nham: vỏ nguội đen nứt thành mảng, khe nứt sáng cam vàng, sáng hơn ở giữa dòng (thuộc tính 'core')."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.03, 0.018, 0.014), 0.85)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    warp = K.noise_tex(nodes, links, co, 0.35, 3, 0.5)
    vec = nodes.new("ShaderNodeVectorMath")
    vec.operation = "ADD"
    links.new(co, vec.inputs[0])
    links.new(warp, vec.inputs[1])
    crack = K.voronoi(nodes, links, vec.outputs[0], 0.55, "DISTANCE_TO_EDGE", "Distance")
    fine = K.voronoi(nodes, links, vec.outputs[0], 2.3, "DISTANCE_TO_EDGE", "Distance")
    core = nodes.new("ShaderNodeAttribute")
    core.attribute_name = "core"
    glow = K.math_node(nodes, links, "MAXIMUM", K.ramp(nodes, links, crack, 0.16, 0.02),
                       K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, fine, 0.07, 0.0), 0.6))
    glow = K.math_node(nodes, links, "MAXIMUM", glow, K.math_node(nodes, links, "MULTIPLY", core.outputs["Fac"],
                                                                 K.ramp(nodes, links, warp, 0.35, 0.65)))
    hot = K.mix_rgb(nodes, links, K.ramp(nodes, links, glow, 0.5, 1.0), (1.0, 0.22, 0.03), (1.0, 0.62, 0.12))
    links.new(K.mix_rgb(nodes, links, glow, (0.035, 0.02, 0.016), (0.4, 0.08, 0.02)), b.inputs["Base Color"])
    links.new(hot, b.inputs["Emission Color"])
    links.new(K.math_node(nodes, links, "MULTIPLY", glow, 9.0), b.inputs["Emission Strength"])
    nrm = K.bump_from(nodes, links, K.math_node(nodes, links, "SUBTRACT", 1.0, glow), 0.6, 0.05)
    links.new(nrm, b.inputs["Normal"])
    em = nodes.new("ShaderNodeEmission")
    links.new(hot, em.inputs["Color"])
    links.new(K.math_node(nodes, links, "MULTIPLY", glow, 9.0), em.inputs["Strength"])
    return K.finalize(m, nt, b, nrm, em.outputs[0])


# ------------------------------------------------------------------ cây cỏ

def giant_mushroom(seed=0):
    """Nấm khổng lồ Bách Dược Sơn: thân trắng ngà hơi cong, mũ rộng có đốm, mặt dưới mũ có phiến ánh lam lục."""
    rnd = random.Random(seed)
    looks = [((0.42, 0.08, 0.05), (0.95, 0.88, 0.75)), ((0.3, 0.12, 0.36), (0.9, 0.85, 0.95)),
             ((0.55, 0.28, 0.08), (0.95, 0.9, 0.7)), ((0.1, 0.3, 0.32), (0.85, 0.95, 0.9))]
    cap_c, spot_c = looks[seed % len(looks)]
    stem = K.simple((0.78, 0.74, 0.62), 0.7, grain=0.3, grain_scale=10, name="MushroomStem")
    cap = K.simple(cap_c, 0.45, coat=0.3, grain=0.25, grain_scale=6, name=f"MushroomCap{seed % len(looks)}")
    spot = K.simple(spot_c, 0.6, name="MushroomSpot")
    gill = K.emissive((0.55, 0.6, 0.5), (0.45, 1.0, 0.8), 0.25, rough=0.7, glow_strength=0.6, name="MushroomGill")
    h = rnd.uniform(2.6, 3.6)
    lean = Vector((rnd.uniform(-0.3, 0.3), rnd.uniform(-0.1, 0.25), 0))
    pts = [Vector((0, 0, 0)) + lean * (t * t) + Vector((0, 0, h * t)) for t in (0.0, 0.25, 0.5, 0.75, 1.0)]
    tube("thân nấm", [tuple(p) for p in pts], 0.26, stem, taper=[1.5, 1.05, 0.92, 0.85, 0.8])
    top = pts[-1]
    r = rnd.uniform(1.4, 1.9)
    dome = [(0.001, top.z + 0.95), (r * 0.35, top.z + 0.88), (r * 0.68, top.z + 0.62), (r * 0.9, top.z + 0.28),
            (r, top.z - 0.07)]
    lathe("vòm nấm", dome, cap, center=(top.x, top.y), n=28, close=False)
    lathe("phiến nấm", [(r * 0.97, top.z - 0.1), (r * 0.5, top.z + 0.06), (0.22, top.z + 0.12)], gill,
          center=(top.x, top.y), n=28, close=False)
    for i in range(rnd.randint(7, 12)):
        a, k = rnd.uniform(0, TAU), rnd.uniform(0.15, 0.85)
        rr = r * k
        z = top.z + 0.95 - 1.02 * (k ** 2) * 0.95
        sphere(f"đốm nấm {i}", (top.x + rr * math.cos(a), top.y + rr * math.sin(a), z), rnd.uniform(0.09, 0.2), spot,
               squash=0.35)
    K.night_light((top.x, top.y, top.z - 0.3), (0.45, 1.0, 0.8), 0.5, 2.6)
    K.footprint_circle(0, 0, 0.42, 10)


def dead_tree(seed=0):
    """Cây khô: thân xám nâu nứt, cành trơ trụi vặn vẹo (Huyết Thú Nguyên, Yêu Vương Điện)."""
    rnd = random.Random(seed)
    bark = K.bark((0.16, 0.13, 0.1), name="DeadBark")
    h = rnd.uniform(3.6, 5.2)

    def branch(p, d, length, r, depth):
        pts = [p]
        q = Vector(p)
        dd = Vector(d).normalized()
        for _ in range(4):
            dd = (dd + Vector((rnd.uniform(-0.35, 0.35), rnd.uniform(-0.35, 0.35), rnd.uniform(-0.1, 0.25)))).normalized()
            q = q + dd * (length / 4)
            pts.append(q.copy())
        tube(f"cành khô {depth} {rnd.random():.4f}", [tuple(v) for v in pts], r, bark, taper=[1.0, 0.8, 0.6, 0.4, 0.15])
        if depth < 2:
            for _ in range(rnd.randint(2, 3)):
                k = rnd.randint(2, 4)
                a = rnd.uniform(0, TAU)
                nd = Vector((math.cos(a), math.sin(a), rnd.uniform(0.2, 0.9)))
                branch(pts[k], nd, length * rnd.uniform(0.45, 0.65), r * 0.55, depth + 1)

    trunk = [Vector((0, 0, -0.2))]
    q = Vector((0, 0, 0))
    for i in range(4):
        q = q + Vector((rnd.uniform(-0.25, 0.25), rnd.uniform(-0.25, 0.25), h / 4))
        trunk.append(q.copy())
    tube("thân cây khô", [tuple(v) for v in trunk], 0.26, bark, taper=[1.4, 1.0, 0.8, 0.6, 0.4])
    for k in (2, 3, 4):
        for _ in range(2 if k < 4 else 3):
            a = rnd.uniform(0, TAU)
            branch(trunk[k], (math.cos(a), math.sin(a), rnd.uniform(0.3, 1.0)), rnd.uniform(1.3, 2.2), 0.1, 0)
    for i in range(4):
        a = TAU * i / 4 + rnd.uniform(-0.4, 0.4)
        tube(f"rễ khô {i}", [(0, 0, 0.35), (0.5 * math.cos(a), 0.5 * math.sin(a), 0.05),
                             (0.95 * math.cos(a), 0.95 * math.sin(a), -0.08)], 0.11, bark, taper=[1.0, 0.7, 0.2])
    K.footprint_circle(0, 0, 0.35, 8)


def dry_bush(seed=0):
    """Bụi gai khô (sa mạc đỏ): cành nhỏ màu nâu xám, vài lá vàng úa."""
    rnd = random.Random(seed)
    twig = K.bark((0.22, 0.17, 0.12), name="DryTwig")
    for i in range(14):
        a, e = rnd.uniform(0, TAU), rnd.uniform(0.3, 1.1)
        L = rnd.uniform(0.4, 0.8)
        d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
        mid = d * L * 0.5 + Vector((rnd.uniform(-0.08, 0.08), rnd.uniform(-0.08, 0.08), 0))
        tube(f"gai {i}", [(0, 0, 0.02), tuple(mid), tuple(d * L)], 0.018, twig, taper=[1.0, 0.6, 0.2])
    leaf = K.leaves((0.32, 0.25, 0.08), (0.5, 0.4, 0.14), 0.8, name="DryLeaf")
    K.leaf_cloud("lá khô", [((0, 0, 0.35), (0.42, 0.42, 0.25))], 70, 0.06, 0.03, leaf, seed=seed, droop=0.3,
                 shell=(0.5, 1.0))


def flower_clump(seed=0, colors=None):
    """Khóm hoa dại Thần Thảo Cốc: lá thấp, hoa năm cánh nhiều màu nhô cao."""
    rnd = random.Random(seed)
    colors = colors or [(0.92, 0.9, 0.85), (0.55, 0.65, 0.95), (0.85, 0.55, 0.9), (0.98, 0.82, 0.3)]
    leaf = K.leaves((0.05, 0.16, 0.03), (0.15, 0.32, 0.06), 0.6, name="MeadowLeaf")
    K.leaf_cloud("lá khóm hoa", [((0, 0, 0.12), (0.4, 0.4, 0.12))], 120, 0.09, 0.03, leaf, seed=seed, droop=0.1)
    heart = K.simple((0.95, 0.8, 0.2), 0.5, name="Pollen")
    stem = K.simple((0.1, 0.25, 0.06), 0.7, name="FlowerStem")
    for i in range(rnd.randint(9, 15)):
        a, k = rnd.uniform(0, TAU), rnd.uniform(0, 0.38)
        x, y = k * math.cos(a), k * math.sin(a)
        h = rnd.uniform(0.18, 0.36)
        c = colors[rnd.randrange(len(colors))]
        tube(f"cọng hoa {i}", [(x * 0.6, y * 0.6, 0.0), (x, y, h)], 0.006, stem)
        petal = K.cloth(c, name="Petal%02d%02d%02d" % tuple(int(v * 99) for v in c))
        K.flower(f"hoa {i}", (x, y, h), rnd.uniform(0.05, 0.08), petal, heart, petals=5, rings=1, cup=0.3, seed=i)


def scarecrow(seed=0):
    """Bù nhìn ruộng: cọc gỗ, áo vải bạc màu, nón lá."""
    wood = KT.PLANK()
    cyl("cọc bù nhìn", (0, 0), 0.05, 0.0, 1.9, wood, n=8)
    box("tay bù nhìn", (0, 0, 1.45), (1.4, 0.07, 0.07), wood)
    coat = K.cloth((0.38, 0.32, 0.22), name="ScarecrowCoat")
    lathe("áo bù nhìn", [(0.12, 0.9), (0.32, 1.0), (0.3, 1.4), (0.2, 1.5), (0.05, 1.52)], coat, n=10)
    sphere("đầu bù nhìn", (0, 0, 1.68), 0.15, KT.STRAW())
    lathe("nón lá", [(0.42, 1.73), (0.18, 1.85), (0.0, 1.98)], K.simple((0.62, 0.52, 0.3), 0.8, grain=0.4,
                                                                         grain_scale=40, name="StrawHat"), n=18)
    for sx in (-1, 1):
        blob(f"rơm tay {sx}", (sx * 0.75, 0, 1.45), (0.12, 0.08, 0.08), KT.STRAW(), seed=sx + 3, rough=0.6, subdiv=2)
    K.footprint_circle(0, 0, 0.12, 6)


def herb_bed(seed=0, w=3.2, d=1.4):
    """Luống thảo dược Bách Dược Sơn: khung gỗ thấp, đất tơi, hàng cây thuốc xanh lá, vài nụ hoa tím trắng."""
    rnd = random.Random(seed)
    wood = KT.PLANK()
    soil = T.earth((0.13, 0.09, 0.05), name="BedSoil")
    box("đất luống", (0, 0, 0.12), (w - 0.1, d - 0.1, 0.22), soil)
    for sx in (-1, 1):
        box(f"ván dọc {sx}", (0, sx * d / 2, 0.14), (w, 0.08, 0.28), wood)
        box(f"ván ngang {sx}", (sx * w / 2, 0, 0.14), (0.08, d, 0.28), wood)
    looks = [((0.04, 0.18, 0.06), (0.14, 0.38, 0.12)), ((0.08, 0.2, 0.04), (0.25, 0.4, 0.08)),
             ((0.05, 0.16, 0.1), (0.12, 0.32, 0.22))]
    leaf = K.leaves(*looks[seed % 3], 0.55, name=f"HerbLeaf{seed % 3}")
    blobs = []
    for i in range(int(w / 0.45)):
        for j in range(2):
            blobs.append(((-w / 2 + 0.3 + i * 0.45, (j - 0.5) * d * 0.5, 0.36), (0.2, 0.2, 0.15)))
    K.leaf_cloud("cây thuốc", blobs, len(blobs) * 40, 0.09, 0.045, leaf, seed=seed, droop=0.2)
    pet = K.cloth(((0.7, 0.5, 0.9), (0.95, 0.95, 0.9), (0.95, 0.6, 0.3))[seed % 3], name=f"HerbFlower{seed % 3}")
    heart = K.simple((0.95, 0.8, 0.2), 0.5, name="Pollen")
    for i in range(rnd.randint(5, 9)):
        K.flower(f"nụ thuốc {i}", (rnd.uniform(-w / 2 + 0.3, w / 2 - 0.3), rnd.uniform(-d / 3, d / 3), 0.55), 0.05,
                 pet, heart, petals=5, rings=1, cup=0.4, seed=i)
    K.footprint_rect(0, 0, w / 2, d / 2)


def alchemy_furnace():
    """Lò luyện đan ngoài trời: bệ đá, đỉnh đồng ba chân, lửa than dưới đáy, khói mỏng."""
    st = K.stone_blocks((0.3, 0.29, 0.27), name="FurnaceBase")
    box("bệ lò", (0, 0, 0.2), (2.2, 2.2, 0.4), st, bevel=0.04)
    bronze = K.bronze()
    lathe("đỉnh đồng", [(0.0, 0.75), (0.55, 0.8), (0.82, 1.15), (0.85, 1.55), (0.7, 1.75), (0.78, 1.82), (0.72, 1.86),
                        (0.0, 1.86)], bronze, n=24)
    for i in range(3):
        a = TAU * i / 3 + math.pi / 2
        tube(f"chân đỉnh {i}", [(0.45 * math.cos(a), 0.45 * math.sin(a), 0.9), (0.62 * math.cos(a), 0.62 * math.sin(a),
                                                                           0.42)], 0.08, bronze)
    for sx in (-1, 1):
        tube(f"quai đỉnh {sx}", [(sx * 0.75, 0, 1.75), (sx * 0.95, 0, 2.05), (sx * 0.7, 0, 2.15)], 0.05, bronze)
    lathe("nắp đỉnh", [(0.72, 1.86), (0.5, 2.05), (0.15, 2.2), (0.0, 2.3)], bronze, n=24)
    sphere("ngọc nắp", (0, 0, 2.35), 0.1, K.JADE())
    ember = K.emissive((0.6, 0.15, 0.02), (1.0, 0.45, 0.1), 4.0, glow_strength=4.0, name="FurnaceEmber")
    for i in range(7):
        a = TAU * i / 7
        blob(f"than {i}", (0.3 * math.cos(a), 0.3 * math.sin(a), 0.47), (0.14, 0.12, 0.08), ember, seed=i, subdiv=2)
    K.night_light((0, 0, 0.6), (1.0, 0.5, 0.2), 1.6, 4.0)
    K.footprint_rect(0, 0, 1.1, 1.1)


# ------------------------------------------------------------------ mỏ linh thạch

def _resample(pts, step):
    out = []
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        L = math.hypot(bx - ax, by - ay)
        n = max(1, int(L / step))
        for i in range(n):
            t = i / n
            out.append((ax + (bx - ax) * t, ay + (by - ay) * t, math.atan2(by - ay, bx - ax)))
    (ax, ay), (bx, by) = pts[-2], pts[-1]
    out.append((bx, by, math.atan2(by - ay, bx - ax)))
    return out


def rail_track(name, pts, zf, gauge=1.2, step=0.62):
    """Đường ray mỏ (toạ độ thế giới) theo đường gấp khúc pts: tà vẹt gỗ, hai thanh ray sắt bám mặt đất."""
    tie = K.wood((0.2, 0.14, 0.09), 0.85, name="RailTie")
    iron = K.simple((0.12, 0.1, 0.09), 0.45, metal=0.7, name="RailIron")
    rnd = random.Random(len(pts))
    samples = _resample(pts, step)
    rails = {-1: [], 1: []}
    for i, (x, y, a) in enumerate(samples):
        z = zf(x, y)
        box(f"{name} tà vẹt {i}", (x, y, z + 0.06), (0.26, gauge + 0.6, 0.12), tie, yaw=a + rnd.uniform(-0.05, 0.05))
        for s in (-1, 1):
            rails[s].append((x - math.sin(a) * s * gauge / 2, y + math.cos(a) * s * gauge / 2, z + 0.16))
    for s in (-1, 1):
        tube(f"{name} ray {s}", rails[s], 0.035, iron)


def mine_cart(seed=0):
    """Xe goòng chở quặng: thùng gỗ đai sắt, bốn bánh sắt, quặng xám lẫn linh thạch xanh."""
    rnd = random.Random(seed)
    wood = K.wood((0.24, 0.16, 0.1), 0.8, name="CartWood")
    iron = KT.IRON()
    box("thùng goòng", (0, 0, 0.75), (1.0, 1.5, 0.7), wood, bevel=0.03)
    for z in (0.5, 1.02):
        box(f"đai goòng {z}", (0, 0, z), (1.04, 1.54, 0.06), iron)
    for sx in (-1, 1):
        for sy in (-1, 1):
            ob = lathe(f"bánh goòng {sx}{sy}", [(0.0, -0.06), (0.24, -0.06), (0.24, 0.06), (0.0, 0.06)], iron, n=14)
            ob.rotation_euler = (0, math.pi / 2, 0)
            ob.location = (sx * 0.55, sy * 0.48, 0.26)
    ore = K.rock((0.22, 0.22, 0.23), moss=(0.1, 0.1, 0.1), moss_amount=0.0, scale=4.0, name="OreRock")
    blob("quặng goòng", (0, 0, 1.08), (0.42, 0.66, 0.2), ore, seed=seed + 3, rough=0.5, subdiv=3)
    gem = ICE_GEM()
    for i in range(4):
        A.crystal(f"linh thạch goòng {i}", (rnd.uniform(-0.25, 0.25), rnd.uniform(-0.45, 0.45), 1.12),
                  (rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 1.0), rnd.uniform(0.18, 0.3), 0.06, gem)
    K.footprint_rect(0, 0, 0.6, 0.8)


def ore_pile(seed=0, gems=True):
    """Đống quặng đã đào: đá vụn xám, vài mảnh linh thạch."""
    rnd = random.Random(seed)
    ore = K.rock((0.24, 0.24, 0.24), moss=(0.1, 0.1, 0.1), moss_amount=0.0, scale=4.0, name="OreRock")
    blob("đống quặng", (0, 0, 0.15), (1.1, 0.9, 0.55), ore, seed=seed, rough=0.45, subdiv=3, flat_bottom=0.0)
    for i in range(8):
        a, k = rnd.uniform(0, TAU), rnd.uniform(0.8, 1.4)
        r = rnd.uniform(0.12, 0.25)
        blob(f"đá vụn {i}", (k * math.cos(a), k * math.sin(a) * 0.8, r * 0.3), (r, r * 0.8, r * 0.6), ore,
             seed=seed * 10 + i, subdiv=2, flat_bottom=0.0)
    if gems:
        gem = ICE_GEM()
        for i in range(5):
            A.crystal(f"tinh thạch vụn {i}", (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.4, 0.4), 0.45),
                      (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.2), 1.0), rnd.uniform(0.2, 0.4), 0.07, gem)
    K.footprint_circle(0, 0, 1.0, 10)


def pick_rack():
    """Giá dụng cụ mỏ: cuốc chim, xẻng, đèn lồng treo."""
    wood = KT.PLANK()
    iron = KT.IRON()
    for sx in (-1, 1):
        cyl(f"cột giá {sx}", (sx * 0.8, 0), 0.05, 0, 1.5, wood, n=8)
    box("xà giá", (0, 0, 1.4), (1.8, 0.08, 0.08), wood)
    for i, x in enumerate((-0.5, -0.15, 0.2, 0.55)):
        tube(f"cán {i}", [(x, -0.05, 0.05), (x + 0.05, -0.08, 1.35)], 0.025, wood)
        if i % 2 == 0:
            tube(f"lưỡi cuốc {i}", [(x - 0.25, -0.08, 1.38), (x + 0.05, -0.08, 1.42), (x + 0.32, -0.08, 1.36)], 0.03, iron)
        else:
            box(f"lưỡi xẻng {i}", (x, -0.06, 0.2), (0.22, 0.03, 0.3), iron)
    A.hanging_lantern("đèn giá", 0.0, -0.1, 1.4, 0.13)
    K.footprint_rect(0, 0, 0.9, 0.2)


def mine_entrance(w=4.0, glow=None, seed=0):
    """Cửa hầm mỏ: khung gỗ chống (hai cột, xà ngang), lòng hầm tối, đá núi bao quanh, đèn lồng; glow='tim' thì
    trong hầm hắt ánh tím (Hầm Mỏ Cổ)."""
    rnd = random.Random(seed)
    rock = K.rock((0.3, 0.3, 0.3), moss=(0.08, 0.12, 0.05), moss_amount=0.3, scale=1.4, name="CaveRock")
    h = w * 0.85
    for i in range(9):
        a = math.pi * i / 8
        r = rnd.uniform(1.3, 2.0) * w / 4
        x = math.cos(a) * (w / 2 + r * 0.6)
        z = math.sin(a) * (h * 0.85) + 0.3
        blob(f"đá cửa hầm {i}", (x, 0.6 + rnd.uniform(-0.2, 0.3), z), (r, r * 0.9, r * 0.85), rock, seed=seed * 20 + i,
             rough=0.35, subdiv=3)
    blob("vách núi sau hầm", (0, 2.6, h * 0.6), (w * 1.1, 2.2, h * 0.95), rock, seed=seed + 7, rough=0.3, subdiv=4)
    inside = KT.SHADOW()
    lathe("lòng hầm", [(w * 0.42, 0.0), (w * 0.42, h * 0.6), (w * 0.3, h * 0.82), (0.0, h * 0.88)], inside,
          center=(0, 0.9), n=16, squash_y=0.5)
    wood = K.wood((0.22, 0.14, 0.08), 0.85, name="MineTimber")
    for sx in (-1, 1):
        box(f"cột chống {sx}", (sx * w * 0.42, 0.25, h * 0.42), (0.28, 0.28, h * 0.84), wood)
    box("xà chống", (0, 0.25, h * 0.86), (w * 0.98, 0.32, 0.3), wood)
    if glow:
        color = GEMS[glow][1]
        box("ánh trong hầm", (0, 1.6, h * 0.4), (w * 0.6, 0.05, h * 0.7),
            K.emissive((0.05, 0.02, 0.08), color, 1.2, glow_strength=1.2, name="CaveGlow"))
        K.night_light((0, 0.8, h * 0.4), color, 2.0, 5.0)
    for sx in (-1, 1):
        A.hanging_lantern(f"đèn hầm {sx}", sx * w * 0.42, 0.05, h * 0.82, 0.15)
    K.footprint_rect(0, 1.2, w * 0.75, 1.6)


def timber_prop(seed=0):
    """Giàn gỗ chống vách (dọc đường mỏ): hai cột, xà, ván chắn đá."""
    wood = K.wood((0.22, 0.14, 0.08), 0.85, name="MineTimber")
    for sx in (-1, 1):
        box(f"cột {sx}", (sx * 1.2, 0, 1.2), (0.22, 0.22, 2.4), wood)
    box("xà", (0, 0, 2.35), (2.8, 0.24, 0.22), wood)
    for i in range(4):
        box(f"ván {i}", (0, 0.14, 0.35 + i * 0.5), (2.4, 0.05, 0.42), KT.PLANK())
    K.footprint_rect(0, 0, 1.35, 0.2)


def crystal_cluster(color="xanh_bang", h=4.0, seed=0):
    """Chùm tinh thể lớn mọc từ đá: tinh thể chính và nhiều tinh thể phụ, sáng về đêm."""
    rnd = random.Random(seed)
    gem_fn, light = GEMS[color]
    gem = gem_fn()
    rock = K.rock((0.2, 0.2, 0.22), moss=(0.1, 0.1, 0.12), moss_amount=0.2, scale=2.0, name="CrystalBedRock")
    blob("đá chân chùm", (0, 0, 0.15), (h * 0.3, h * 0.25, h * 0.14), rock, seed=seed, rough=0.35, subdiv=3,
         flat_bottom=0.0)
    A.crystal("tinh thể chính", (0, 0, 0.2), (rnd.uniform(-0.15, 0.15), rnd.uniform(-0.15, 0.1), 1.0), h, h * 0.11, gem)
    for i in range(rnd.randint(6, 10)):
        a = rnd.uniform(0, TAU)
        k = rnd.uniform(0.1, 0.25) * h
        base = (k * math.cos(a), k * math.sin(a) * 0.8, 0.15)
        axis = (math.cos(a) * rnd.uniform(0.3, 0.9), math.sin(a) * rnd.uniform(0.3, 0.9), 1.0)
        A.crystal(f"tinh thể phụ {i}", base, axis, h * rnd.uniform(0.25, 0.6), h * rnd.uniform(0.04, 0.07), gem)
    K.night_light((0, 0, h * 0.5), light, 1.2 + 0.3 * h, 2.0 + h)
    K.footprint_circle(0, 0, h * 0.28, 10)


# ------------------------------------------------------------------ Huyền Tinh

def pavilion(roof=K.ROOF_TEAL, seed=0, door="trước", base=None):
    """Đình nghỉ chân trên núi: bệ đá, bốn cột sơn son, lan can thấp, mái cong ngói xanh (dựng theo tỉ lệ của
    sect_assets, đặt với tỉ lệ 1,6–2). door: "trước" có sẵn hai bậc ở mặt trước; "sau" lối lên ở mặt sau, mặt trước là
    lan can (đình quay mặt ra chỗ đất thấp); "bậc ngoài" mặt trước để trống, bậc dài dựng riêng theo mặt đất.
    base: (sâu, x trái, x phải) móng đá dưới bệ khi đất phía trước thấp hơn chỗ đặt đình."""
    W, D, ph = 2.6, 2.6, 0.35
    A.podium("đình", W + 0.6, D + 0.6, ph, stairs=1.1 if door == "trước" else None, stairs_n=2, landing=0.0)
    if base:
        deep, x0, x1 = base
        box("đình móng", ((x0 + x1) / 2, 0, -deep / 2), (x1 - x0 - 0.12, D + 0.48, deep), K.stone_blocks())
        for x in (x0 + 0.13, x1 - 0.13):
            box(f"đình móng góc {x:.2f}", (x, -(D + 0.48) / 2 + 0.1, -deep / 2), (0.26, 0.26, deep), K.STONE_LIGHT())
        for i in range(int((W / 2 + 0.3 - x1) / 0.35)):         # phần bệ chìa ra ngoài móng: con sơn đá đỡ
            box(f"đình con sơn {i}", (x1 + 0.2 + 0.35 * i, -D / 2 - 0.05, -0.1), (0.14, 0.4, 0.2), K.STONE())
    for sx in (-1, 1):
        for sy in (-1, 1):
            A.column(f"đình {sx}{sy}", sx * W / 2, sy * D / 2, ph, 1.7, 0.08)
    y = -D / 2 if door == "sau" else D / 2
    A.railing("đình lan can sau", [(-W / 2, y), (W / 2, y)], ph, 0.32, 0.04)
    for sx in (-1, 1):
        A.railing(f"đình lan can {sx}", [(sx * W / 2, -D / 2), (sx * W / 2, D / 2)], ph, 0.32, 0.04)
    box("đình bàn đá", (0, 0.2, ph + 0.35), (0.7, 0.7, 0.06), K.STONE_LIGHT())
    cyl("đình chân bàn", (0, 0.2), 0.12, ph, ph + 0.33, K.STONE_LIGHT(), n=10)
    A.roof("đình", W, D, ph + 1.7, 1.0, roof, over=0.6, lift=0.32)
    A.hanging_lantern("đình đèn", 0, -D / 2 - 0.05, ph + 1.65, 0.13)
    if door == "sau":
        top = (D + 0.6) / 2
        K.steps("đình bậc sau", (0, top, ph), 1.1, 0.17, ph, 2, K.STONE_LIGHT(), facing=1)
        for sx in (-1, 1):
            box(f"đình má bậc sau {sx}", (sx * 0.62, top + 0.17, ph / 2 - 0.02), (0.14, 0.34, ph - 0.04), K.STONE())
            K.block_rect(sx * 0.65, top + 0.17, 0.07, 0.17)
        K.walk_floor(-W / 2 + 0.1, -D / 2 + 0.2, W / 2 - 0.1, top, ph)
        K.walk_stairs(0, 1.1, top, 0.17, 2, ph, facing=1)
    else:
        K.walk_floor(-W / 2 + 0.1, -D / 2 - 0.3, W / 2 - 0.1, D / 2 - 0.3, ph)
    for sx in (-1, 1):
        for sy in (-1, 1):
            K.block_rect(sx * W / 2, sy * D / 2, 0.1, 0.1)
    K.block_rect(0, 0.2, 0.4, 0.4)


def prayer_flags(name, a, b, za, zb, seed=0):
    """Dây cờ phướn cầu phúc (toạ độ thế giới) giữa hai cọc: năm màu, võng xuống."""
    rnd = random.Random(seed)
    wood = KT.PLANK()
    for (x, y), z in ((a, za), (b, zb)):
        cyl(f"{name} cọc {x:.0f}", (x, y), 0.06, z - 0.2, z + 2.6, wood, n=8)
    A_, B_ = Vector((a[0], a[1], za + 2.5)), Vector((b[0], b[1], zb + 2.5))
    d = B_ - A_
    L = d.length
    n = max(4, int(L / 0.45))
    pts = []
    for i in range(n + 1):
        t = i / n
        p = A_ + d * t
        p.z -= 0.5 * math.sin(math.pi * t) * min(1.0, L / 6)
        pts.append(p)
    tube(f"{name} dây", [tuple(p) for p in pts], 0.012, KT.ROPE())
    cols = [(0.1, 0.25, 0.6), (0.85, 0.85, 0.8), (0.6, 0.08, 0.05), (0.15, 0.45, 0.12), (0.8, 0.62, 0.1)]
    yaw = math.atan2(d.y, d.x)
    for i in range(1, n):
        c = cols[i % 5]
        box(f"{name} cờ {i}", (pts[i].x, pts[i].y, pts[i].z - 0.16), (0.22, 0.01, 0.28),
            K.cloth(c, name="PrayerFlag%d" % (i % 5)), yaw=yaw + rnd.uniform(-0.1, 0.1))


# ------------------------------------------------------------------ Huyết Thú

def skeleton(name, pts, size, zf, seed=0, head_too=True):
    """Bộ xương thú khổng lồ nằm vùi nửa trong cát (toạ độ thế giới): sống lưng theo pts, xương sườn cong vồng hai
    bên, đầu lâu có sừng ở đầu pts[0] (head_too=False: để trống chỗ đó, vẫn chặn đường). size: bán kính vòng sườn lớn
    nhất (m)."""
    rnd = random.Random(seed)
    bone, old = BONE(), BONE_OLD()
    P = [Vector((x, y, 0.0)) for x, y in pts]
    L = sum((P[i + 1] - P[i]).length for i in range(len(P) - 1))
    n = max(6, int(L / (size * 0.32)))
    spine = []
    for k in range(n + 1):
        s = L * k / n
        for i in range(len(P) - 1):
            seg = (P[i + 1] - P[i]).length
            if s <= seg or i == len(P) - 2:
                q = P[i] + (P[i + 1] - P[i]) * min(1.0, s / seg)
                d = (P[i + 1] - P[i]).normalized()
                break
            s -= seg
        t = k / n
        rise = size * (0.25 + 0.35 * math.sin(math.pi * min(1.0, t * 1.4)))
        spine.append((q, d, rise, t))
    for k, (q, d, rise, t) in enumerate(spine):
        z = zf(q.x, q.y)
        r = size * (0.11 - 0.06 * t)
        blob(f"{name} đốt sống {k}", (q.x, q.y, z + rise), (r * 1.3, r * 1.3, r), old if k % 3 else bone, seed=seed + k,
             rough=0.25, subdiv=2)
        if 0.12 < t < 0.75:
            side = Vector((-d.y, d.x, 0))
            span = size * (0.6 + 0.4 * math.sin(math.pi * (t - 0.12) / 0.63))
            for s in (-1, 1):
                rib = []
                for j in range(7):
                    u = j / 6
                    ang = u * math.pi * 0.62
                    p = q + side * s * math.sin(ang) * span + d * (-u * size * 0.18)
                    rib.append((p.x, p.y, z + rise + math.cos(ang) * span * 0.9 - span * 0.75 * u * u - 0.2 * u))
                tube(f"{name} sườn {k} {s}", rib, size * 0.035, bone, taper=[1.2, 1.1, 1.0, 0.9, 0.8, 0.6, 0.4])
                K.footprint_circle(rib[-1][0], rib[-1][1], size * 0.08, 6)
    # đầu lâu
    q, d, rise, _ = spine[0]
    head = q - d * size * 0.55
    if head_too:
        z = zf(head.x, head.y)
        blob(f"{name} sọ", (head.x, head.y, z + size * 0.28), (size * 0.32, size * 0.32, size * 0.26), bone, seed=seed + 99,
             rough=0.2, subdiv=3)
        snout = head - d * size * 0.35
        blob(f"{name} mõm", (snout.x, snout.y, z + size * 0.18), (size * 0.2, size * 0.2, size * 0.14), bone,
             seed=seed + 98, rough=0.2, subdiv=3)
        side = Vector((-d.y, d.x, 0))
        for s in (-1, 1):
            eye = head - d * size * 0.12 + side * s * size * 0.15
            sphere(f"{name} hốc mắt {s}", (eye.x, eye.y, z + size * 0.36), size * 0.07, KT.SHADOW(), squash=0.8)
            h0 = head + side * s * size * 0.2
            horn = [(h0.x, h0.y, z + size * 0.42)]
            for j in range(1, 6):
                u = j / 5
                p = h0 + side * s * size * 0.45 * u + d * size * 0.35 * u * u
                horn.append((p.x, p.y, z + size * (0.42 + 0.55 * u - 0.2 * u * u)))
            tube(f"{name} sừng {s}", horn, size * 0.06, old, taper=[1.0, 0.85, 0.7, 0.5, 0.3, 0.08])
    K.footprint_circle(head.x, head.y, size * 0.3, 10)
    for q, _, _, _ in spine[::2]:
        K.footprint_circle(q.x, q.y, size * 0.12, 6)


def skull(seed=0, size=1.0):
    """Đầu lâu thú lẻ có sừng, cắm nghiêng trên cát."""
    skeleton_like = BONE()
    rnd = random.Random(seed)
    blob("sọ lẻ", (0, 0, 0.32 * size), (0.42 * size, 0.5 * size, 0.32 * size), skeleton_like, seed=seed, rough=0.2,
         subdiv=3)
    blob("mõm lẻ", (0, -0.45 * size, 0.22 * size), (0.24 * size, 0.3 * size, 0.18 * size), skeleton_like,
         seed=seed + 1, rough=0.2, subdiv=3)
    for s in (-1, 1):
        sphere(f"hốc mắt lẻ {s}", (s * 0.2 * size, -0.3 * size, 0.42 * size), 0.09 * size, KT.SHADOW(), squash=0.8)
        tube(f"sừng lẻ {s}", [(s * 0.3 * size, 0.05 * size, 0.5 * size), (s * 0.7 * size, 0.2 * size, 0.8 * size),
                              (s * 0.8 * size, 0.55 * size, 1.15 * size + rnd.uniform(0, 0.2))], 0.08 * size,
             BONE_OLD(), taper=[1.0, 0.6, 0.1])
    K.footprint_circle(0, 0, 0.45 * size, 8)


def bone_pile(seed=0):
    """Đống xương vụn: xương dài, xương sườn gãy, vài đốt sống."""
    rnd = random.Random(seed)
    for i in range(9):
        a = rnd.uniform(0, TAU)
        L = rnd.uniform(0.5, 1.2)
        x, y = rnd.uniform(-0.6, 0.6), rnd.uniform(-0.5, 0.5)
        tube(f"xương {i}", [(x, y, 0.06), (x + L * math.cos(a) * 0.5, y + L * math.sin(a) * 0.5, 0.12 + rnd.uniform(0, 0.1)),
                            (x + L * math.cos(a), y + L * math.sin(a), 0.05)], 0.05, BONE() if i % 2 else BONE_OLD())
        sphere(f"đầu xương {i}", (x, y, 0.07), 0.08, BONE(), squash=0.8)
    for i in range(3):
        blob(f"đốt vụn {i}", (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.4, 0.4), 0.08), (0.13, 0.13, 0.1), BONE_OLD(),
             seed=seed * 7 + i, subdiv=2)


def red_rock(seed=0):
    """Tảng đá đỏ sa mạc và hai hòn nhỏ cạnh bên."""
    rnd = random.Random(seed)
    rk = RED_ROCK()
    T.rock_foot(blob("đá đỏ", (0, 0, 0.3), (0.9, 0.75, 0.55), rk, seed=seed, rough=0.3, subdiv=3, flat_bottom=0.0))
    for i in range(2):
        r, a = rnd.uniform(0.25, 0.4), rnd.uniform(0, TAU)
        T.rock_foot(blob(f"đá đỏ nhỏ {i}", (1.0 * math.cos(a), 0.8 * math.sin(a), r * 0.3), (r, r * 0.85, r * 0.6), rk,
                         seed=seed * 5 + i, subdiv=2, flat_bottom=0.0))


def red_spire(seed=0, h=5.0):
    """Cột đá đỏ phong hoá (hẻm núi): khối đá cao thắt eo, nhiều tầng vân."""
    rnd = random.Random(seed)
    rk = RED_ROCK()
    z = 0.0
    k = 0
    while z < h:
        r = rnd.uniform(0.7, 1.3) * (1.0 - 0.35 * z / h)
        hh = rnd.uniform(0.8, 1.4)
        blob(f"tầng đá {k}", (rnd.uniform(-0.15, 0.15), rnd.uniform(-0.15, 0.15), z + hh / 2), (r, r * 0.9, hh * 0.62),
             rk, seed=seed * 10 + k, rough=0.25, subdiv=3, stretch=0.6)
        z += hh * 0.85
        k += 1
    K.footprint_circle(0, 0, 1.1, 10)


# ------------------------------------------------------------------ Yêu Vương

def dark_wall(name, pts, h, thick, zf, gates=()):
    """Tường thành quỷ (toạ độ thế giới) theo đường gấp khúc: đá đen, răng cưa trên đỉnh, chân tường mở rộng.
    gates: danh sách (x, y, nửa bề rộng) bỏ trống."""
    st, trim = DEMON_STONE(), DEMON_TRIM()
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        L = math.hypot(bx - ax, by - ay)
        n = max(1, int(L / 3.0))
        yaw = math.atan2(by - ay, bx - ax)
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            x, y = ax + (bx - ax) * (t0 + t1) / 2, ay + (by - ay) * (t0 + t1) / 2
            if any(math.hypot(x - gx, y - gy) < gw for gx, gy, gw in gates):
                continue
            seg = L / n
            z = min(zf(ax + (bx - ax) * t0, ay + (by - ay) * t0), zf(ax + (bx - ax) * t1, ay + (by - ay) * t1))
            box(f"{name} tường {x:.0f} {y:.0f}", (x, y, z + h / 2 - 0.5), (seg + 0.05, thick, h + 1.0), st, yaw=yaw)
            box(f"{name} chân {x:.0f} {y:.0f}", (x, y, z + 0.25), (seg + 0.1, thick + 0.6, 0.9), trim, yaw=yaw)
            box(f"{name} gờ {x:.0f} {y:.0f}", (x, y, z + h + 0.1), (seg + 0.1, thick + 0.25, 0.2), trim, yaw=yaw)
            for k in range(2):
                u = (k + 0.5) / 2 - 0.5
                cx, cy = x + math.cos(yaw) * u * seg, y + math.sin(yaw) * u * seg
                box(f"{name} răng {x:.0f} {y:.0f} {k}", (cx, cy, z + h + 0.55), (seg * 0.3, thick + 0.1, 0.7), st,
                    yaw=yaw)
            K.footprint_poly([(x + math.cos(yaw) * sx * seg / 2 - math.sin(yaw) * sy * (thick / 2 + 0.3),
                               y + math.sin(yaw) * sx * seg / 2 + math.cos(yaw) * sy * (thick / 2 + 0.3))
                              for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])


DEMON_ROOF = ((0.02, 0.008, 0.008), (0.1, 0.025, 0.02))


def dark_tower():
    """Tháp canh thành quỷ: thân đá đen vuông thu nhỏ dần, cửa sổ đỏ, mái ngói đen đỏ, chậu lửa trên chóp."""
    st, trim = DEMON_STONE(), DEMON_TRIM()
    w, h = 5.4, 8.0
    box("thân tháp", (0, 0, h / 2), (w, w, h), st, bevel=0.05)
    box("chân tháp", (0, 0, 0.4), (w + 0.7, w + 0.7, 0.8), trim, bevel=0.05)
    box("gờ tháp", (0, 0, h + 0.15), (w + 0.5, w + 0.5, 0.3), trim)
    rune = DEMON_RUNE()
    for z in (3.0, 5.6):
        for sx in (-0.9, 0.9):
            box(f"cửa sổ {z} {sx}", (sx, -w / 2 - 0.02, z), (0.45, 0.06, 0.9), rune)
    A.roof("tháp quỷ", w - 0.6, w - 0.6, h + 0.3, 2.2, DEMON_ROOF, over=0.9, lift=0.45, ridge_mat=BLACK_LACQUER(),
           ends=DEMON_RUNE())
    K.night_light((0, -w / 2 - 0.4, 4.0), (1.0, 0.2, 0.08), 1.2, 4.0)
    K.footprint_rect(0, 0, w / 2 + 0.35, w / 2 + 0.35)


def demon_hall():
    """Yêu Vương Điện: điện ba tầng mái đen đỏ trên bệ đá đen cao, cột sơn son, đèn lồng đỏ, cửa hắt ánh đỏ (dựng
    theo tỉ lệ sect_assets, đặt với tỉ lệ khoảng 2,6)."""
    W, D = 8.6, 3.6
    st = DEMON_TRIM()
    box("điện bệ dưới", (0, 0, 0.3), (W + 2.4, D + 2.2, 0.6), st)
    ph = 1.0
    box("điện bệ trên", (0, 0.1, 0.6 + 0.2), (W + 1.2, D + 1.0, 0.4), st)
    box("điện sàn", (0, 0.1, ph + 0.005), (W + 1.15, D + 0.95, 0.02), K.paving())
    K.steps("điện bậc dưới", (0, -(D + 2.2) / 2, 0.6), 3.0, 0.17, 0.6, 3, DEMON_TRIM())
    K.steps("điện bậc trên", (0, -(D + 1.0) / 2 + 0.1, ph), 2.4, 0.17, 0.4, 2, DEMON_TRIM())
    bays = ["window", "window", "window", "door", "door", "door", "window", "window", "window"]
    zt = A.hall("điện", W, D, ph, 2.0, bays, sides="window", col_r=0.1)
    Wu, Du = W - 2.0, D - 1.0
    K.hip_roof("điện mái hiên", (0, 0), (Wu / 2, Du / 2), (W / 2 + 0.7, D / 2 + 0.7), zt + 0.65, zt,
               K.roof_tiles(*DEMON_ROOF), lift=0.3, fascia=BLACK_LACQUER(), ridge=BLACK_LACQUER())
    zt2 = A.hall("điện tầng hai", Wu, Du, zt + 0.55, 1.2, ["tallwindow"] * 7, sides="wall")
    Wt, Dt = Wu - 1.8, Du - 0.6
    K.hip_roof("điện mái hai", (0, 0), (Wt / 2, Dt / 2), (Wu / 2 + 0.6, Du / 2 + 0.6), zt2 + 0.55, zt2,
               K.roof_tiles(*DEMON_ROOF), lift=0.3, fascia=BLACK_LACQUER(), ridge=BLACK_LACQUER())
    zt3 = A.hall("điện tầng ba", Wt, Dt, zt2 + 0.5, 1.0, ["tallwindow"] * 5, sides="wall")
    top = A.roof("điện tầng ba", Wt, Dt, zt3, 1.4, DEMON_ROOF, over=0.65, lift=0.4, ridge_mat=BLACK_LACQUER(),
                 ends=DEMON_RUNE())
    A.ridge_pearl("điện", 0, 0, top + 0.05, DEMON_RUNE())
    box("điện biển", (0, -Du / 2 - 0.14, zt + 0.85), (1.6, 0.05, 0.45), BLACK_LACQUER())
    box("điện chữ", (0, -Du / 2 - 0.17, zt + 0.85), (1.2, 0.02, 0.25), DEMON_RUNE())
    box("điện ánh cửa", (0, -D / 2 + 0.15, ph + 0.9), (2.6, 0.04, 1.7), DEMON_RUNE())
    for i, x in enumerate((-W / 2, -W / 6, W / 6, W / 2)):
        A.hanging_lantern(f"điện đèn {i}", x, -D / 2 - 0.12, ph + 2.0, 0.18)
    K.night_light((0, -D / 2 - 0.6, ph + 1.0), (1.0, 0.15, 0.06), 2.5, 6.0)
    K.footprint_rect(0, 0.1, (W + 1.2) / 2, (D + 1.0) / 2)
    K.walk_floor(-(W + 2.4) / 2, -(D + 2.2) / 2, (W + 2.4) / 2, (D + 2.2) / 2, 0.6, open=False)
    K.walk_floor(-(W + 1.2) / 2, -(D + 1.0) / 2 + 0.1, (W + 1.2) / 2, (D + 1.0) / 2 + 0.1, ph, open=False)
    K.walk_floor(-(W + 2.4) / 2, -(D + 2.2) / 2, (W + 2.4) / 2, -(D + 1.0) / 2 + 0.1, 0.6)
    K.walk_stairs(0, 3.0, -(D + 2.2) / 2, 0.17, 3, 0.6)
    K.walk_stairs(0, 2.4, -(D + 1.0) / 2 + 0.1, 0.17, 2, ph, z_bot=0.6, low=0.35)
    K.walk_floor(-1.6, -(D + 1.0) / 2 + 0.1, 1.6, -D / 2 - 0.09, ph)


def demon_statue(seed=0):
    """Tượng yêu thú đá đen ngồi trên bệ: thân, đầu có sừng, mắt đỏ rực."""
    st = BASALT()
    box("bệ tượng", (0, 0, 0.5), (1.8, 1.8, 1.0), DEMON_TRIM(), bevel=0.05)
    blob("thân tượng", (0, 0.1, 1.8), (0.7, 0.6, 0.85), st, seed=seed + 1, rough=0.15, subdiv=3)
    blob("đầu tượng", (0, -0.25, 2.85), (0.42, 0.4, 0.38), st, seed=seed + 2, rough=0.15, subdiv=3)
    blob("hàm tượng", (0, -0.6, 2.7), (0.26, 0.28, 0.18), st, seed=seed + 3, rough=0.15, subdiv=2)
    for s in (-1, 1):
        blob(f"chân trước {s}", (s * 0.4, -0.45, 1.3), (0.2, 0.3, 0.32), st, seed=seed + 4 + s, rough=0.15, subdiv=2)
        tube(f"sừng tượng {s}", [(s * 0.25, -0.2, 3.1), (s * 0.55, -0.05, 3.45), (s * 0.6, 0.25, 3.8)], 0.08, st,
             taper=[1.0, 0.6, 0.1])
        sphere(f"mắt tượng {s}", (s * 0.15, -0.6, 2.95), 0.06, DEMON_RUNE())
    K.night_light((0, -0.8, 2.9), (1.0, 0.1, 0.05), 0.6, 2.0)
    K.footprint_rect(0, 0, 0.95, 0.95)


def brazier(seed=0):
    """Chậu lửa đá đen: chân trụ, chậu loe, lửa đỏ cam cháy cao."""
    st = DEMON_TRIM()
    cyl("chân chậu", (0, 0), 0.25, 0.0, 1.0, st, n=8, r_top=0.18)
    lathe("chậu lửa", [(0.18, 1.0), (0.55, 1.15), (0.62, 1.4), (0.0, 1.4)], BASALT(), n=12)
    flame = KT.FLAME()
    rnd = random.Random(seed)
    for i in range(5):
        a = TAU * i / 5
        cyl(f"lửa {i}", (0.2 * math.cos(a), 0.2 * math.sin(a)), rnd.uniform(0.12, 0.2), 1.38, 1.38 + rnd.uniform(0.5, 0.9),
            flame, n=6, r_top=0.0)
    cyl("lửa giữa", (0, 0), 0.26, 1.38, 2.5, flame, n=8, r_top=0.0)
    K.night_light((0, 0, 1.9), (1.0, 0.45, 0.15), 1.8, 5.0)
    K.footprint_circle(0, 0, 0.5, 8)


def barrier_gate(w=9.0):
    """Kết giới Trúc Cơ trên đầu cầu: hai cột đá đen khắc phù văn đỏ, màn sáng đỏ mờ giữa hai cột."""
    st = DEMON_TRIM()
    rune = DEMON_RUNE()
    for sx in (-1, 1):
        x = sx * (w / 2 + 0.5)
        box(f"cột kết giới {sx}", (x, 0, 2.3), (0.9, 0.9, 4.6), st, bevel=0.04)
        cyl(f"chóp kết giới {sx}", (x, 0), 0.62, 4.6, 5.4, st, n=4, r_top=0.05)
        sphere(f"ngọc kết giới {sx}", (x, 0, 5.55), 0.22, rune)
        for k in range(4):
            box(f"phù {sx} {k}", (x, -0.46, 1.0 + k * 0.85), (0.4, 0.03, 0.5), rune)
        K.night_light((x, -0.6, 2.5), (1.0, 0.15, 0.08), 1.2, 3.5)
    box("màn kết giới", (0, 0, 2.2), (w, 0.08, 4.2), BARRIER())
    box("vòm kết giới", (0, 0, 4.5), (w + 1.8, 0.5, 0.4), st)
    for k in range(5):
        box(f"chữ vòm {k}", (-w / 3 + k * w / 6, -0.27, 4.5), (0.35, 0.03, 0.25), rune)
    for sx in (-1, 1):
        K.footprint_rect(sx * (w / 2 + 0.5), 0, 0.5, 0.5)


def basalt_rock(seed=0):
    """Tảng đá bazan đen có khe nứt đỏ âm ỉ (gần dung nham)."""
    rnd = random.Random(seed)
    T.rock_foot(blob("bazan", (0, 0, 0.35), (1.0, 0.8, 0.6), BASALT(), seed=seed, rough=0.35, subdiv=3,
                     flat_bottom=0.0))
    for i in range(3):
        a = rnd.uniform(0, TAU)
        box(f"khe đỏ {i}", (0.7 * math.cos(a), 0.55 * math.sin(a), 0.4), (0.4, 0.03, 0.05), LAVA_GLOW(),
            yaw=a + math.pi / 2)


def lava_ribbon(name, pts3, width, core=1.0):
    """Dải dung nham (toạ độ thế giới) theo các điểm (x, y, z) đã bám mặt đất: ba hàng đỉnh ngang, giữa dòng nóng hơn
    (thuộc tính 'core' cho vật liệu)."""
    verts, faces, cores = [], [], []
    n = len(pts3)
    for i, (x, y, z) in enumerate(pts3):
        a = pts3[min(i + 1, n - 1)]
        b = pts3[max(i - 1, 0)]
        dx, dy = a[0] - b[0], a[1] - b[1]
        L = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / L, dx / L
        for k, u in enumerate((-1.0, -0.4, 0.0, 0.4, 1.0)):
            verts.append((x + nx * u * width / 2, y + ny * u * width / 2, z + (0.06 if abs(u) < 1 else 0.0)))
            cores.append(core * (1 - abs(u)))
        if i:
            o = 5 * (i - 1)
            for k in range(4):
                faces.append((o + k, o + k + 1, o + k + 6, o + k + 5))
    ob = add_mesh(name, verts, faces, lava(), smooth=True)
    at = ob.data.attributes.new("core", "FLOAT", "POINT")
    at.data.foreach_set("value", cores)
    return ob
