"""Bộ phận riêng của Thanh Huyền Tông dựng lại (dùng trong tong_mon.py).

Địa hình tầng bậc có vách đá, núi bao quanh, mặt lát, bàn thái cực, bậc thang, tường thành, nước, thác,
lều tranh, cối nước, ruộng, tháp nhiều tầng, cầu vòm đá và các loại cây. Mọi thứ dựng theo toạ độ thế giới
(x đông, y bắc, z cao; 1 đơn vị = 1 ô game). Vật cản ghi vào FOOT (đa giác mặt bằng) cho va chạm của Unity.
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

import sect_kit as K
import sect_assets as A
from sect_kit import TAU, add_mesh, blob, box, cyl, hip_roof, lathe, leaf_cloud, sphere, tube

FOOT = []          # vật cản: đa giác (x, y)
ROCKS = []         # đá: bao lồi mặt bằng của từng khối đá — chỉ chặn đường đi, không đổi cảnh (cỏ, rải vật như cũ)
FLOOR = []         # mặt đi được nằm trên nước hay khe: (đa giác, hàm độ cao(x, y) hoặc số)


# ================================================================== vật liệu

@K.cached
def grass_ground(name="GrassGround"):
    """Cỏ nhìn từ xa: mảng xanh đậm nhạt, chỗ đất trơ, gân lá nhỏ."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.2, 0.3, 0.08), 0.92)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    big = K.noise_tex(nodes, links, co, 0.045, 4, 0.6)
    mid = K.noise_tex(nodes, links, co, 0.32, 6, 0.6)
    fine = K.voronoi(nodes, links, co, 26.0)
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, big, 0.3, 0.7), (0.035, 0.05, 0.018), (0.075, 0.095, 0.035))
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, mid, 0.62, 0.74), col, (0.1, 0.085, 0.05))
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, fine, 0.0, 0.55), (0.03, 0.05, 0.015), col)
    links.new(col, b.inputs["Base Color"])
    nrm = K.bump_from(nodes, links, fine, 0.55, 0.02)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def earth(color=(0.3, 0.22, 0.13), name="Earth"):
    """Đất nện: vệt bánh xe, sỏi nhỏ."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, color, 0.95)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    big = K.noise_tex(nodes, links, co, 0.6, 5, 0.6)
    peb = K.voronoi(nodes, links, co, 14.0)
    col = K.mix_rgb(nodes, links, big, tuple(c * 0.7 for c in color), tuple(min(1, c * 1.2) for c in color))
    stones = K.ramp(nodes, links, peb, 0.12, 0.05)
    col = K.mix_rgb(nodes, links, stones, col, (0.42, 0.4, 0.36))
    links.new(col, b.inputs["Base Color"])
    nrm = K.bump_from(nodes, links, K.math_node(nodes, links, "ADD", big, stones), 0.4, 0.03)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def sand(name="Sand"):
    """Sân cát luyện võ: cát mịn, vệt cào."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.58, 0.5, 0.36), 0.95)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    big = K.noise_tex(nodes, links, co, 0.4, 4, 0.5)
    grain = K.noise_tex(nodes, links, co, 60.0, 2, 0.5)
    wave = nodes.new("ShaderNodeTexWave")
    wave.inputs["Scale"].default_value = 2.2
    wave.inputs["Distortion"].default_value = 1.5
    links.new(co, wave.inputs["Vector"])
    col = K.mix_rgb(nodes, links, big, (0.46, 0.39, 0.27), (0.62, 0.54, 0.4))
    links.new(col, b.inputs["Base Color"])
    nrm = K.bump_from(nodes, links, K.math_node(nodes, links, "ADD", K.math_node(nodes, links, "MULTIPLY", wave.outputs["Fac"], 0.4), grain), 0.3, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def slabs(color=(0.4, 0.39, 0.36), w=1.1, h=0.75, name="Slabs"):
    """Đá lát lớn cho sân, đường: tấm lệch hàng, rêu ở mạch."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, color, 0.78)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.5
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = w
    br.inputs["Row Height"].default_value = h
    br.inputs["Mortar Size"].default_value = 0.018
    br.inputs["Mortar Smooth"].default_value = 0.4
    br.inputs["Bias"].default_value = 0.0
    br.inputs["Color1"].default_value = color + (1,)
    br.inputs["Color2"].default_value = tuple(c * 0.72 for c in color) + (1,)
    br.inputs["Mortar"].default_value = (0.07, 0.08, 0.05, 1)
    br.inputs["Bias"].default_value = 0.2
    links.new(co, br.inputs["Vector"])
    stain = K.noise_tex(nodes, links, co, 1.6, 6, 0.6)
    speck = K.noise_tex(nodes, links, co, 22.0, 3, 0.6)
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, stain, 0.42, 0.75), br.outputs["Color"], tuple(c * 0.62 for c in color))
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, speck, 0.45, 0.7), 0.35), col,
                    tuple(c * 0.55 for c in color))
    links.new(col, b.inputs["Base Color"])
    rough = K.noise_tex(nodes, links, co, 9.0, 4, 0.5)
    hgt = K.math_node(nodes, links, "ADD", K.math_node(nodes, links, "SUBTRACT", 1.0, br.outputs["Fac"]),
                      K.math_node(nodes, links, "MULTIPLY", rough, 0.15))
    nrm = K.bump_from(nodes, links, hgt, 0.4, 0.015)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def thatch(name="Thatch"):
    """Mái tranh: sợi rơm chạy dọc mái (UV của hip_roof: U dọc mép mái, V xuôi mái)."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.4, 0.3, 0.15), 0.95)
    uv = nodes.new("ShaderNodeTexCoord").outputs["UV"]
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (34.0, 2.0, 1.0)
    links.new(uv, mp.inputs["Vector"])
    straw = K.noise_tex(nodes, links, mp.outputs[0], 1.0, 6, 0.7)
    age = K.noise_tex(nodes, links, uv, 1.4, 4, 0.6)
    col = K.mix_rgb(nodes, links, straw, (0.22, 0.15, 0.07), (0.52, 0.4, 0.2))
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, age, 0.5, 0.75), col, (0.2, 0.18, 0.12))
    links.new(col, b.inputs["Base Color"])
    nrm = K.bump_from(nodes, links, straw, 0.9, 0.05)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def falls_water(name="FallsWater"):
    """Nước thác: vệt trắng xanh chảy dọc, hơi phát sáng cho tươi."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.8, 0.88, 0.9), 0.25)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (3.0, 3.0, 0.25)
    links.new(co, mp.inputs["Vector"])
    streak = K.noise_tex(nodes, links, mp.outputs[0], 2.0, 8, 0.65)
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, streak, 0.35, 0.7), (0.32, 0.5, 0.55), (0.93, 0.96, 0.97))
    links.new(col, b.inputs["Base Color"])
    b.inputs["Emission Color"].default_value = (0.75, 0.86, 0.9, 1)
    b.inputs["Emission Strength"].default_value = 0.12
    nrm = K.bump_from(nodes, links, streak, 0.6, 0.05)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def pond_water(name="PondWater"):
    """Mặt nước ao, suối: xanh ngọc sâu, gợn nhỏ, phản chiếu trời."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.03, 0.12, 0.12), 0.03, coat=1.0)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    n = K.noise_tex(nodes, links, co, 1.2, 3, 0.5)
    ripple = K.noise_tex(nodes, links, co, 9.0, 2, 0.5)
    links.new(K.mix_rgb(nodes, links, n, (0.02, 0.09, 0.1), (0.07, 0.22, 0.2)), b.inputs["Base Color"])
    nrm = K.bump_from(nodes, links, ripple, 0.18, 0.02)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def mountain_rock(name="MountainRock"):
    """Núi: đá xám xanh, rừng phủ chỗ thoải, nhạt dần về phía bắc (không khí xa)."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.3, 0.31, 0.3), 0.9)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    geo = nodes.new("ShaderNodeNewGeometry")
    n1 = K.noise_tex(nodes, links, co, 0.12, 8, 0.62)
    n2 = K.noise_tex(nodes, links, co, 0.9, 6, 0.6)
    crowns = K.voronoi(nodes, links, co, 1.6)
    stone = K.mix_rgb(nodes, links, n1, (0.09, 0.095, 0.09), (0.25, 0.255, 0.24))
    stone = K.mix_rgb(nodes, links, K.ramp(nodes, links, n2, 0.55, 0.8), stone, (0.32, 0.32, 0.3))
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geo.outputs["Normal"], sep.inputs["Vector"])
    flat = K.ramp(nodes, links, sep.outputs["Z"], 0.28, 0.5)

    patch = K.ramp(nodes, links, K.noise_tex(nodes, links, co, 0.35, 5, 0.6), 0.3, 0.5)
    forest = K.math_node(nodes, links, "MULTIPLY", flat, patch)
    canopy = K.mix_rgb(nodes, links, K.ramp(nodes, links, crowns, 0.0, 0.5), (0.02, 0.05, 0.02),
                       K.mix_rgb(nodes, links, n2, (0.06, 0.13, 0.04), (0.15, 0.24, 0.07)))
    col = K.mix_rgb(nodes, links, forest, stone, canopy)
    pos = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geo.outputs["Position"], pos.inputs["Vector"])
    far = K.ramp(nodes, links, pos.outputs["Y"], 80.0, 150.0)
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", far, 0.55), col, (0.5, 0.58, 0.64))
    links.new(col, b.inputs["Base Color"])
    hgt = K.math_node(nodes, links, "ADD", n1, K.math_node(nodes, links, "MULTIPLY", n2, 0.35))
    hgt = K.math_node(nodes, links, "ADD", hgt, K.math_node(nodes, links, "MULTIPLY",
                      K.math_node(nodes, links, "SUBTRACT", 1.0, crowns), K.math_node(nodes, links, "MULTIPLY", forest, 0.6)))
    nrm = K.bump_from(nodes, links, hgt, 0.7, 0.3)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def cliff_rock(name="CliffRock"):
    """Vách đá tự nhiên: vân lớp nằm ngang, khe nứt tối, vệt nước chảy dọc, rêu trên gờ."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.26, 0.25, 0.23), 0.88)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    geo = nodes.new("ShaderNodeNewGeometry")
    strata_map = nodes.new("ShaderNodeMapping")
    strata_map.inputs["Scale"].default_value = (0.25, 0.25, 3.2)
    links.new(co, strata_map.inputs["Vector"])
    strata = K.noise_tex(nodes, links, strata_map.outputs[0], 1.0, 6, 0.6)
    streak_map = nodes.new("ShaderNodeMapping")
    streak_map.inputs["Scale"].default_value = (2.4, 2.4, 0.18)
    links.new(co, streak_map.inputs["Vector"])
    streak = K.noise_tex(nodes, links, streak_map.outputs[0], 1.0, 5, 0.6)
    big = K.noise_tex(nodes, links, co, 0.35, 6, 0.6)
    warp = nodes.new("ShaderNodeVectorMath")
    warp.operation = "ADD"
    links.new(co, warp.inputs[0])
    links.new(nodes.new("ShaderNodeTexNoise").outputs["Color"], warp.inputs[1])
    crack = K.voronoi(nodes, links, warp.outputs[0], 0.9, "DISTANCE_TO_EDGE")
    col = K.mix_rgb(nodes, links, big, (0.14, 0.135, 0.12), (0.4, 0.39, 0.35))
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, strata, 0.4, 0.62), K.mix_rgb(nodes, links, 0.5, col, (0.2, 0.18, 0.15)), col)
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, streak, 0.55, 0.72), col, (0.1, 0.1, 0.09))
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, crack, 0.012, 0.0), 0.18), col,
                    (0.08, 0.08, 0.07))
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geo.outputs["Normal"], sep.inputs["Vector"])
    ledge = K.ramp(nodes, links, sep.outputs["Z"], 0.45, 0.75)
    patch = K.ramp(nodes, links, K.noise_tex(nodes, links, co, 1.1, 5, 0.6), 0.35, 0.55)
    moss_col = K.mix_rgb(nodes, links, big, (0.05, 0.1, 0.02), (0.16, 0.24, 0.06))
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", ledge, patch), col, moss_col)
    links.new(col, b.inputs["Base Color"])
    hgt = K.math_node(nodes, links, "ADD", K.math_node(nodes, links, "MULTIPLY", strata, 0.8),
                      K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, crack, 0.0, 0.05), 0.15))
    hgt = K.math_node(nodes, links, "ADD", hgt, K.math_node(nodes, links, "MULTIPLY", K.noise_tex(nodes, links, co, 6.0, 4, 0.6), 0.3))
    nrm = K.bump_from(nodes, links, hgt, 0.75, 0.12)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


def CLIFF():
    return cliff_rock()


def GRASS_BLADE():
    return K.leaves((0.07, 0.15, 0.025), (0.27, 0.34, 0.07), 0.62, scale=30, name="GrassBlade")


def POLISHED(color, name):
    return K.simple(color, 0.28, coat=0.3, grain=0.1, grain_scale=6, name=name)


def MUD_WALL():
    return K.simple((0.5, 0.42, 0.31), 0.95, grain=0.25, grain_scale=5, name="MudWall")


def TIMBER():
    return K.wood((0.2, 0.13, 0.08), 0.8, name="Timber")


def WALL_PLASTER():
    return K.simple((0.74, 0.72, 0.66), 0.88, grain=0.12, grain_scale=3, name="WallPlaster")


def WALL_STONE():
    return K.stone_blocks((0.4, 0.39, 0.36), name="WallStone")


# ================================================================== hình học chung

def signed_area(poly):
    return 0.5 * sum(poly[i - 1][0] * poly[i][1] - poly[i][0] * poly[i - 1][1] for i in range(len(poly)))


def ccw(poly):
    return list(poly) if signed_area(poly) > 0 else list(reversed(poly))


def resample(poly, step, closed=True):
    pts = []
    n = len(poly)
    for i in range(n if closed else n - 1):
        a, b = Vector((poly[i][0], poly[i][1])), Vector((poly[(i + 1) % n][0], poly[(i + 1) % n][1]))
        k = max(1, math.ceil((b - a).length / step))
        pts += [a.lerp(b, j / k) for j in range(k)]
    if not closed:
        pts.append(Vector((poly[-1][0], poly[-1][1])))
    return pts


def ring_normals(ring, closed=True):
    """Pháp tuyến ngoài (đa giác ngược chiều kim đồng hồ) tại mỗi điểm."""
    out = []
    n = len(ring)
    for i in range(n):
        if closed:
            a, b, c = ring[i - 1], ring[i], ring[(i + 1) % n]
        else:
            a, b, c = ring[max(0, i - 1)], ring[i], ring[min(n - 1, i + 1)]
        d1, d2 = (b - a), (c - b)
        n1 = Vector((d1.y, -d1.x)).normalized() if d1.length > 1e-6 else Vector((0, 0))
        n2 = Vector((d2.y, -d2.x)).normalized() if d2.length > 1e-6 else Vector((0, 0))
        nn = n1 + n2
        out.append(nn.normalized() if nn.length > 1e-6 else n1)
    return out


def offset_line(pts, d):
    """Dời một đường gấp khúc sang trái (d > 0) theo chiều đi."""
    ring = [Vector(p[:2]) for p in pts]
    nrm = ring_normals(ring, closed=False)
    return [(p.x - n.x * d, p.y - n.y * d) for p, n in zip(ring, nrm)]


def prism(name, poly, z0, z1, mat, cap_mat=None, bottom=False):
    """Khối lăng trụ đứng từ đa giác mặt bằng."""
    poly = ccw(poly)
    n = len(poly)
    verts = [(x, y, z0) for x, y in poly] + [(x, y, z1) for x, y in poly]
    faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    ob = add_mesh(name, verts, faces + [tuple(range(n, 2 * n))] + ([tuple(range(n - 1, -1, -1))] if bottom else []), mat)
    if cap_mat is not None and cap_mat is not mat:
        ob.data.materials.append(cap_mat)
        ob.data.polygons[n].material_index = 1
    ob.modifiers.clear()
    return ob


def flat_poly(name, poly, z, mat):
    poly = ccw(poly)
    return add_mesh(name, [(x, y, z) for x, y in poly], [tuple(range(len(poly)))], mat)


def rect_foot(cx, cy, hx, hy, yaw=0.0):
    c, s = math.cos(yaw), math.sin(yaw)
    FOOT.append([(cx + dx * c - dy * s, cy + dx * s + dy * c) for dx, dy in ((-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy))])


def ellipse(cx, cy, rx, ry, n=40, wobble=0.0, seed=0):
    rnd = random.Random(seed)
    ph = [rnd.uniform(0, TAU) for _ in range(3)]
    out = []
    for i in range(n):
        a = TAU * i / n
        k = 1 + wobble * (math.sin(2 * a + ph[0]) * 0.5 + math.sin(3 * a + ph[1]) * 0.3 + math.sin(5 * a + ph[2]) * 0.2)
        out.append((cx + rx * k * math.cos(a), cy + ry * k * math.sin(a)))
    return out


def ribbon(pts, width):
    """Đa giác bao một đường gấp khúc rộng `width`."""
    left = offset_line(pts, width / 2)
    right = offset_line(pts, -width / 2)
    return left + list(reversed(right))


# ================================================================== địa hình

def cliff_offset(x, y, z, top, rough=1.0):
    """Độ lồi của vách đá tại một điểm (theo pháp tuyến ngoài): khối lớn, gờ lớp ngang, mấu nhỏ."""
    depth = top - z
    p = Vector((x * 0.3, y * 0.3, z * 0.42))
    n1 = noise.noise(p)
    n2 = noise.noise(Vector((x * 1.1, y * 1.1, z * 1.5)))
    n3 = noise.noise(Vector((x * 2.6, y * 2.6, z * 3.1)))
    phase = z * 2.2 + n1 * 2.5
    ledge = 0.16 * (abs(math.sin(phase)) ** 3) - 0.05
    off = (0.42 * n1 + 0.14 * n2 + 0.05 * n3 + ledge) * rough + 0.08 * depth
    return off * min(1.0, depth / 0.5)


def tier(name, top, bottom, outline, ground_mat, face="rock", calm=None):
    """Một tầng đất: mặt trên phẳng và vách quanh. calm(x, y) -> 0..1 làm phẳng vách (chỗ bậc thang tựa vào)."""
    ring = resample(ccw(outline), 0.32)
    nrm = ring_normals(ring)
    rows = max(2, math.ceil((top - bottom) / 0.26))
    zs = [top - (top - bottom) * r / rows for r in range(rows + 1)]
    N = len(ring)
    verts = []
    for z in zs:
        for p, nv in zip(ring, nrm):
            if face == "rock":
                off = cliff_offset(p.x, p.y, z, top)
                if calm is not None:
                    off *= calm(p.x, p.y)
            else:
                off = 0.04 * (top - z)
            verts.append((p.x + nv.x * off, p.y + nv.y * off, z))
    faces = [(r * N + i, (r + 1) * N + i, (r + 1) * N + (i + 1) % N, r * N + (i + 1) % N)
             for r in range(rows) for i in range(N)]
    mat = CLIFF() if face == "rock" else K.stone_blocks((0.4, 0.4, 0.37), name="TerraceStone")
    add_mesh(name + " vách", verts, faces, mat, smooth=(face == "rock")).modifiers.clear()
    add_mesh(name + " mặt", [(p.x, p.y, top) for p in ring], [tuple(range(N))], ground_mat)


def ground_plane(z=0.0, x0=-160, x1=160, y0=-110, y1=200):
    add_mesh("Đất bằng", [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [(0, 1, 2, 3)], grass_ground())


def surface(name, z, poly, kind):
    mats = {"road": earth(), "paving": slabs(), "plaza": slabs((0.45, 0.44, 0.41), 1.6, 1.1, name="PlazaSlabs"),
            "sand": sand(), "soil": earth((0.24, 0.17, 0.1), name="Soil")}
    edge = K.stone_blocks((0.36, 0.36, 0.33), name="Kerb")
    ob = prism(name, poly, z - 0.06, z + 0.04, edge, mats[kind])
    return ob


# ------------------------------------------------------------------ núi

def mountain_field(name, outer, height_fn, x0, x1, y0, y1, cell=0.6):
    """Núi dạng lưới độ cao: chỉ dựng ô nằm ngoài vùng tông môn (height_fn trả < 0 bên trong)."""
    nx, ny = int((x1 - x0) / cell) + 1, int((y1 - y0) / cell) + 1
    hs = [[height_fn(x0 + i * cell, y0 + j * cell) for i in range(nx)] for j in range(ny)]
    verts, faces, index = [], [], {}

    def vid(i, j):
        key = (i, j)
        if key not in index:
            index[key] = len(verts)
            verts.append((x0 + i * cell, y0 + j * cell, hs[j][i]))
        return index[key]

    for j in range(ny - 1):
        for i in range(nx - 1):
            if max(hs[j][i], hs[j][i + 1], hs[j + 1][i], hs[j + 1][i + 1]) < 0.05:
                continue
            faces.append((vid(i, j), vid(i + 1, j), vid(i + 1, j + 1), vid(i, j + 1)))
    ob = add_mesh(name, verts, faces, mountain_rock(), smooth=True)
    ob.modifiers.clear()
    return ob, hs


# ------------------------------------------------------------------ bàn thái cực

def taiji(name, x, y, z, r):
    """Sân thái cực: âm dương lát đá đen trắng, vòng bát quái quanh."""
    dark = POLISHED((0.05, 0.055, 0.06), "TaijiDark")
    light = POLISHED((0.74, 0.72, 0.66), "TaijiLight")
    ring_mat = K.stone_blocks((0.5, 0.48, 0.44), name="TaijiRing")
    n = 72
    disc = [(x + r * math.cos(TAU * i / n), y + r * math.sin(TAU * i / n)) for i in range(n)]
    prism(name + " nền", ellipse(x, y, r + 1.7, r + 1.7, 96), z - 0.05, z + 0.03, ring_mat)
    prism(name + " viền", ellipse(x, y, r + 0.28, r + 0.28, 96), z, z + 0.05, K.GOLD() if r > 6 else ring_mat)
    prism(name + " dương", disc, z, z + 0.06, light)
    pts = [(x + r * math.cos(math.radians(a)), y + r * math.sin(math.radians(a))) for a in range(90, 271, 5)]
    pts += [(x + r / 2 * math.cos(math.radians(a)), y - r / 2 + r / 2 * math.sin(math.radians(a))) for a in range(-85, 91, 5)]
    pts += [(x + r / 2 * math.cos(math.radians(a)), y + r / 2 + r / 2 * math.sin(math.radians(a))) for a in range(265, 94, -5)]
    prism(name + " âm", pts, z, z + 0.065, dark)
    prism(name + " mắt dương", ellipse(x, y - r / 2, r * 0.13, r * 0.13, 24), z, z + 0.07, light)
    prism(name + " mắt âm", ellipse(x, y + r / 2, r * 0.13, r * 0.13, 24), z, z + 0.07, dark)
    # tám quẻ: mỗi quẻ ba vạch liền / đứt
    trigrams = ["111", "011", "101", "001", "110", "010", "100", "000"]
    for k, code in enumerate(trigrams):
        a = TAU * k / 8 + math.pi / 2
        c, s = math.cos(a), math.sin(a)
        for j, bit in enumerate(code):
            rr = r + 0.62 + j * 0.32
            L = 0.12 * rr * 1.6
            parts = [(-L / 2, L / 2)] if bit == "1" else [(-L / 2, -L * 0.1), (L * 0.1, L / 2)]
            for p0, p1 in parts:
                mid = (p0 + p1) / 2
                cx, cy = x + c * rr - s * mid, y + s * rr + c * mid
                box(f"{name} quẻ {k} {j} {p0:.2f}", (cx, cy, z + 0.045), (0.16, p1 - p0, 0.03), dark, yaw=a)


# ------------------------------------------------------------------ bậc thang, cầu bậc

def stair_run(name, start, direction, length, z0, z1, width, cheek=0.55, base=None, step_rise=0.2):
    """Bậc đá đi lên theo `direction` từ `start` (mép dưới, giữa bậc). Hai bên có thành bậc và lan can đá.
    base: z đáy của khối (mặc định z0 - 0.4)."""
    d = Vector(direction).normalized()
    side = Vector((-d.y, d.x))
    yaw = math.atan2(d.y, d.x) - math.pi / 2
    n = max(1, round((z1 - z0) / step_rise))
    run = length / n
    base = z0 - 0.4 if base is None else base
    step_mat = slabs((0.46, 0.45, 0.42), 0.9, 0.34, name="StepStone")
    s0 = Vector(start)
    for k in range(n):
        top = z0 + (k + 1) * (z1 - z0) / n
        c = s0 + d * (run * (k + 0.5))
        box(f"{name} bậc {k}", (c.x, c.y, (base + top) / 2), (width, run + 0.01, top - base), step_mat, yaw=yaw, bevel=0.015)
    wall = K.stone_blocks((0.38, 0.37, 0.34), name="StairCheek")
    cap = K.STONE_LIGHT()
    for sgn in (-1, 1):
        o = side * (sgn * (width / 2 + cheek / 2))
        a, b = s0 + o, s0 + o + d * length
        # thành bậc: khối nghiêng theo dốc
        hw = cheek / 2
        q = [a - side * hw, a + side * hw, b + side * hw, b - side * hw]
        rail = 0.55
        verts = [(q[0].x, q[0].y, base), (q[1].x, q[1].y, base), (q[2].x, q[2].y, base), (q[3].x, q[3].y, base),
                 (q[0].x, q[0].y, z0 + rail), (q[1].x, q[1].y, z0 + rail), (q[2].x, q[2].y, z1 + rail), (q[3].x, q[3].y, z1 + rail)]
        faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        add_mesh(f"{name} thành {sgn}", verts, faces, wall, bevel=0.03)
        tube(f"{name} gờ {sgn}", [(a.x, a.y, z0 + rail + 0.04), (b.x, b.y, z1 + rail + 0.04)], 0.07, cap)
        for k, pt in enumerate((a, b)):
            zz = z0 if k == 0 else z1
            box(f"{name} trụ {sgn} {k}", (pt.x, pt.y, zz + 0.45), (cheek + 0.12, cheek + 0.12, 0.9), cap)
            box(f"{name} trụ đế {sgn} {k}", (pt.x, pt.y, (base + zz) / 2), (cheek + 0.05, cheek + 0.05, zz - base), wall)
            sphere(f"{name} ngọc {sgn} {k}", (pt.x, pt.y, zz + 1.02), 0.14, cap, squash=1.2)
        FOOT.append([tuple(q[0] - side * 0.06), tuple(q[1] + side * 0.06), tuple(q[2] + side * 0.06), tuple(q[3] - side * 0.06)])
    return n


def arch_bridge(name, x, y, angle_deg, length, width, z_end, rise, z_water):
    """Cầu vòm đá bắc qua suối; mặt cầu z(t) = z_end + rise * 4 t (1 - t), t = 0..1 theo chiều dài."""
    a = math.radians(angle_deg)
    d, side = Vector((math.cos(a), math.sin(a))), Vector((-math.sin(a), math.cos(a)))
    c = Vector((x, y))
    stone = K.stone_blocks((0.42, 0.41, 0.38), name="BridgeStone")
    deck = slabs((0.44, 0.43, 0.4), 0.5, 0.35, name="BridgeDeck")
    n = 24
    prof_top = [(t / n, z_end + rise * 4 * (t / n) * (1 - t / n)) for t in range(n + 1)]
    # thân cầu: mặt cắt dọc có vòm bên dưới, đùn theo bề rộng
    under = []
    span = 0.7
    for t in range(n, -1, -1):
        u = t / n
        if u < (1 - span) / 2 or u > (1 + span) / 2:
            zb = z_water - 0.3
        else:
            k = (u - (1 - span) / 2) / span
            zb = z_water - 0.3 + (rise + z_end - z_water - 0.2) * math.sin(math.pi * k) ** 0.6
        under.append((u, zb))
    profile = prof_top + under

    def world(u, z, w):
        p = c + d * (length * (u - 0.5)) + side * w
        return (p.x, p.y, z)

    verts = [world(u, z, -width / 2) for u, z in profile] + [world(u, z, width / 2) for u, z in profile]
    m = len(profile)
    faces = [tuple(range(m)), tuple(range(2 * m - 1, m - 1, -1))]
    faces += [(i, (i + 1) % m, m + (i + 1) % m, m + i) for i in range(m)]
    ob = add_mesh(name + " thân", verts, faces, stone)
    ob.modifiers.clear()
    # mặt lát
    dv = [world(u, z + 0.02, -width / 2 + 0.25) for u, z in prof_top] + [world(u, z + 0.02, width / 2 - 0.25) for u, z in prof_top]
    add_mesh(name + " mặt", dv, [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)], deck)
    # lan can đá
    rail = K.STONE_LIGHT()
    for sgn in (-1, 1):
        w = sgn * (width / 2 - 0.12)
        pts = [world(u, z + 0.55, w) for u, z in prof_top]
        tube(f"{name} tay vịn {sgn}", pts, 0.06, rail)
        for k in range(0, n + 1, 3):
            u, z = prof_top[k]
            px, py, _ = world(u, z, w)
            box(f"{name} trụ {sgn} {k}", (px, py, z + 0.3), (0.16, 0.16, 0.6), rail)
        a0, a1 = world(0, z_end, w), world(1, z_end, w)
        rect_foot(a0[0], a0[1], 0.15, 0.15)
        rect_foot(a1[0], a1[1], 0.15, 0.15)
    # chỗ đi: dải giữa hai lan can
    hw = width / 2 - 0.25
    poly = [tuple(c + d * (length * (u - 0.5)) + side * (sgn * hw)) for sgn, us in ((-1, (0, 1)), (1, (1, 0))) for u in us]
    FLOOR.append((poly, ("arch", x, y, angle_deg, length, z_end, rise)))
    # chân lan can là vật cản hai bên mép cầu
    for sgn in (-1, 1):
        w0, w1 = sgn * (width / 2 - 0.2), sgn * (width / 2 + 0.1)
        FOOT.append([tuple(c + d * (length * (u - 0.5)) + side * w) for u, w in ((0.08, w0), (0.92, w0), (0.92, w1), (0.08, w1))])


def plank_bridge(name, x, y, angle_deg, length, width, z):
    a = math.radians(angle_deg)
    d, side = Vector((math.cos(a), math.sin(a))), Vector((-math.sin(a), math.cos(a)))
    c = Vector((x, y))
    wd = K.wood((0.3, 0.2, 0.12), name="BridgePlank")
    n = int(length / 0.3)
    for k in range(n):
        p = c + d * (length * ((k + 0.5) / n - 0.5))
        box(f"{name} ván {k}", (p.x, p.y, z + 0.08), (0.27, width, 0.07), wd, yaw=a)
    for sgn in (-1, 1):
        p0, p1 = c - d * length / 2 + side * sgn * width / 2, c + d * length / 2 + side * sgn * width / 2
        tube(f"{name} dầm {sgn}", [(p0.x, p0.y, z + 0.02), (p1.x, p1.y, z + 0.02)], 0.06, TIMBER())
    hw = width / 2
    poly = [tuple(c + d * (length * (u - 0.5)) + side * (sgn * hw)) for sgn, us in ((-1, (0, 1)), (1, (1, 0))) for u in us]
    FLOOR.append((poly, z + 0.12))


# ------------------------------------------------------------------ tường thành

def wall_run(name, z, height, thick, pts, style="battlement"):
    """Tường theo đường gấp khúc: chân đá, thân trát vữa / xây đá, mái ngói hoặc lỗ châu mai."""
    base_mat = WALL_STONE()
    body_mat = WALL_PLASTER() if style == "tiled" else K.stone_blocks((0.46, 0.45, 0.42), name="Rampart")
    tiles = K.roof_tiles(*K.ROOF_BLUE)
    ridge = A.RIDGE()
    P = [Vector(p) for p in pts]
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]
        d = b - a
        L = d.length
        yaw = math.atan2(d.y, d.x)
        mid = (a + b) / 2
        box(f"{name} chân {i}", (mid.x, mid.y, z + 0.15), (L + thick * 0.3, thick + 0.2, 1.1), base_mat, yaw=yaw)
        body_top = z + height - (0.45 if style == "tiled" else 0.0)
        box(f"{name} thân {i}", (mid.x, mid.y, (z + 0.7 + body_top) / 2), (L + 0.02, thick, body_top - z - 0.7), body_mat, yaw=yaw)
        c, s = math.cos(yaw), math.sin(yaw)
        if style == "tiled":
            # mái ngói hai mái chạy dọc tường
            over = 0.32
            hw = thick / 2 + over
            zt, ze = z + height, z + height - 0.42
            verts, faces, uvs = [], [], []
            for k, (w, zz) in enumerate(((-hw, ze), (0.0, zt), (hw, ze))):
                for t in (-L / 2 - 0.1, L / 2 + 0.1):
                    verts.append((mid.x + c * t - s * w, mid.y + s * t + c * w, zz))
                    uvs.append((t, abs(w) * 1.6))
            faces = [(0, 1, 3, 2), (2, 3, 5, 4)]
            ob = add_mesh(f"{name} mái {i}", verts, faces, tiles, uvs=uvs)
            sol = ob.modifiers.new("thick", "SOLIDIFY")
            sol.thickness = 0.06
            tube(f"{name} bờ nóc {i}", [verts[2], verts[3]], 0.06, ridge)
        else:
            # lỗ châu mai
            k = max(2, int(L / 1.1))
            for j in range(k):
                t = -L / 2 + L * (j + 0.5) / k
                box(f"{name} răng {i} {j}", (mid.x + c * t, mid.y + s * t, body_top + 0.28), (L / k * 0.55, thick + 0.04, 0.56),
                    body_mat, yaw=yaw)
            box(f"{name} gờ {i}", (mid.x, mid.y, body_top + 0.02), (L + 0.05, thick + 0.16, 0.08), K.STONE_LIGHT(), yaw=yaw)
        rect_foot(mid.x, mid.y, L / 2 + 0.05, thick / 2 + 0.12, yaw)
    for i, p in enumerate(P):
        hb = thick * 0.75 + 0.1
        top = z + height + (0.35 if style == "battlement" else 0.1)
        box(f"{name} trụ góc {i}", (p.x, p.y, (z - 0.4 + top) / 2), (hb * 2, hb * 2, top - z + 0.4), base_mat if style == "battlement" else body_mat)
        if style == "tiled":
            hip_roof(f"{name} mũ trụ {i}", (p.x, p.y), (0.05, 0.05), (hb + 0.25, hb + 0.25), top + 0.45, top, tiles,
                     lift=0.08, fascia=None, ridge=ridge, curls=False, rows=4, per_unit=4)
        rect_foot(p.x, p.y, hb + 0.05, hb + 0.05)


def low_fence(name, z, pts, height=1.15):
    """Tường rào thấp trát vữa có mái ngói nhỏ."""
    wall_run(name, z, height, 0.36, pts, style="tiled")


def wood_fence(name, z, pts, closed=True):
    wd = TIMBER()
    ring = pts + ([pts[0]] if closed else [])
    K.rail_line(name, [tuple(p) for p in ring], 0.85, wd, wd, spacing=0.9, post=0.1, z=z)
    for a, b in zip(ring[:-1], ring[1:]):
        a, b = Vector(a), Vector(b)
        mid = (a + b) / 2
        rect_foot(mid.x, mid.y, (b - a).length / 2 + 0.05, 0.12, math.atan2((b - a).y, (b - a).x))


# ------------------------------------------------------------------ nước

def stream(name, pts, width, z, seed=0, paved=False):
    """Suối nông trên mặt tầng: lòng suối đất ướt (suối qua sân lát thì bờ đá, z là mặt lát), mặt nước, đá cuội hai bờ."""
    pts2 = [p[:2] for p in pts]
    bed = K.stone_blocks((0.36, 0.36, 0.33), name="PondKerb") if paved else earth((0.16, 0.13, 0.09), name="WetBank")
    bank = flat_poly(name + " lòng", ribbon(pts2, width + 0.9), z + 0.012, bed)
    flat_poly(name + " nước", ribbon(pts2, width), z + 0.035, pond_water())
    rnd = random.Random(seed)
    rk = K.rock((0.3, 0.3, 0.28), moss=(0.08, 0.16, 0.03), moss_amount=0.5, scale=3.0, name="BankRock")
    for sgn in (-1, 1):
        edge = resample(offset_line(pts2, sgn * (width / 2 + 0.2)), 0.9, closed=False)
        for i, p in enumerate(edge):
            if rnd.random() < 0.55:
                r = rnd.uniform(0.18, 0.42)
                rock_foot(blob(f"{name} đá {sgn} {i}", (p.x + rnd.uniform(-0.2, 0.2), p.y + rnd.uniform(-0.2, 0.2),
                                                         z + r * 0.3), (r, r * 0.8, r * 0.6), rk,
                               seed=seed * 100 + i * 2 + (sgn > 0), rough=0.3, subdiv=2, flat_bottom=-r * 0.3))
    return bank


def rock_foot(ob):
    """Chặn đường đúng chỗ khối đá: bao lồi mặt bằng các đỉnh của nó (toạ độ lúc dựng) vào ROCKS."""
    from mathutils.geometry import convex_hull_2d
    pts = [v.co.xy.copy() for v in ob.data.vertices]
    ROCKS.append([tuple(pts[i]) for i in convex_hull_2d(pts)])
    return ob


def pond(name, x, y, rx, ry, z, seed=0, lotus=0, paved=False):
    """Hồ: bờ đất ướt (hồ giữa sân lát thì bờ đá), mặt nước, đá bờ, lá sen. z là mặt đặt hồ: hồ giữa sân lát thì
    đặt lên mặt lát, nếu không lớp lát sẽ đè mất nước."""
    bank = K.stone_blocks((0.36, 0.36, 0.33), name="PondKerb") if paved else earth((0.16, 0.13, 0.09), name="WetBank")
    flat_poly(name + " bờ", ellipse(x, y, rx + 0.6, ry + 0.6, 48, 0.06, seed), z + 0.012, bank)
    flat_poly(name + " nước", ellipse(x, y, rx, ry, 48, 0.06, seed), z + 0.035, pond_water())
    rnd = random.Random(seed)
    rk = K.rock((0.3, 0.3, 0.28), moss=(0.08, 0.16, 0.03), moss_amount=0.5, scale=3.0, name="BankRock")
    for i, (px, py) in enumerate(ellipse(x, y, rx + 0.35, ry + 0.35, int((rx + ry) * 3), 0.06, seed)):
        r = rnd.uniform(0.2, 0.5)
        rock_foot(blob(f"{name} đá {i}", (px, py, z + r * 0.25), (r, r * 0.85, r * 0.55), rk, seed=seed * 50 + i, rough=0.3,
                       subdiv=2, flat_bottom=-r * 0.25))
    pads = K.leaves((0.08, 0.22, 0.05), (0.18, 0.36, 0.08), 0.4, name="LotusPad")
    pink = K.cloth((0.9, 0.45, 0.55), name="LotusPetal")
    heart = K.simple((0.95, 0.8, 0.2), 0.5, name="Pollen")
    for i in range(lotus):
        a, k = rnd.uniform(0, TAU), rnd.uniform(0.2, 0.8)
        px, py = x + math.cos(a) * rx * k, y + math.sin(a) * ry * k
        for j in range(3):
            q = (px + rnd.uniform(-0.4, 0.4), py + rnd.uniform(-0.3, 0.3))
            cyl(f"{name} lá sen {i} {j}", q, rnd.uniform(0.18, 0.3), z + 0.04, z + 0.055, pads, n=12)
        if rnd.random() < 0.6:
            K.flower(f"{name} sen {i}", (px, py, z + 0.12), 0.12, pink, heart, petals=8, rings=2, cup=0.6, seed=i)


def falls_sheet(name, path, width, seed=0, across=(1.0, 0.0)):
    """Dải thác theo đường (x, y, z) từ trên xuống, bề ngang theo `across`; bọt trắng ở chân."""
    n = len(path)
    verts = []
    side = Vector((across[0], across[1], 0.0)).normalized()
    for i, p in enumerate(path):
        w = width * (1 + 0.25 * i / max(1, n - 1))
        verts.append(tuple(Vector(p) - side * w / 2))
        verts.append(tuple(Vector(p) + side * w / 2))
    faces = [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n - 1)]
    ob = add_mesh(name, verts, faces, falls_water(), smooth=True)
    ob.modifiers.clear()
    foam = K.simple((0.85, 0.9, 0.92), 0.6, name="Foam")
    bx, by, bz = path[-1]
    rnd = random.Random(seed)
    for i in range(9):
        r = rnd.uniform(0.3, 0.7) * width / 2.5
        blob(f"{name} bọt {i}", (bx + rnd.uniform(-1, 1) * width * 0.6, by + rnd.uniform(-0.8, 0.2), bz + 0.05),
             (r * 1.4, r, r * 0.5), foam, seed=seed + i, rough=0.5, subdiv=2)


# ------------------------------------------------------------------ nhà tranh, cối nước, ruộng

def hut(name, x, y, yaw_deg, w, d, seed=0, lamp=True):
    """Nhà tranh Tạp Dịch: nền đá, khung gỗ, vách đất, mái tranh dày."""
    yaw = math.radians(yaw_deg)
    c, s = math.cos(yaw), math.sin(yaw)

    def P(px, py, pz=0.0):
        return (x + px * c - py * s, y + px * s + py * c, pz)

    z = 0.0
    box(name + " nền", P(0, 0, 0.12), (w + 0.4, d + 0.4, 0.24), K.stone_blocks((0.36, 0.34, 0.3), name="HutFooting"), yaw=yaw)
    H = 1.55
    box(name + " vách", P(0, 0, 0.24 + H / 2), (w, d, H), MUD_WALL(), yaw=yaw)
    tim = TIMBER()
    for px in (-w / 2, -w / 6, w / 6, w / 2):
        for py in (-d / 2, d / 2):
            box(f"{name} cột {px:.1f} {py:.1f}", P(px, py, 0.24 + H / 2), (0.14, 0.14, H + 0.05), tim, yaw=yaw)
    box(name + " xà trước", P(0, -d / 2 - 0.02, 0.24 + H - 0.06), (w + 0.1, 0.14, 0.14), tim, yaw=yaw)
    box(name + " cửa", P(-w / 6 + 0.05, -d / 2 - 0.02, 0.24 + 0.6), (0.75, 0.06, 1.2), K.DOOR(), yaw=yaw)
    K.panel(name + " cửa sổ", P(w / 4 + 0.1, -d / 2 - 0.04, 0.24 + 0.95), 0.7, 0.5, K.WINDOW(), facing=yaw - math.pi / 2)
    ze = 0.24 + H + 0.05
    hip_roof(name + " mái", (x, y), (max(0.05, w / 2 - d / 2), 0.05), (w / 2 + 0.6, d / 2 + 0.6), ze + d * 0.55 + 0.2, ze - 0.15,
             thatch(), lift=0.04, steep=1.4, thickness=0.22, ridge=None, curls=False, rows=8, per_unit=4)
    if abs(yaw_deg) > 0.1:      # hip_roof dựng theo trục: xoay mái quanh tâm nhà
        K.S.objs[-1].matrix_world = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Translation((-x, -y, 0))
    tube(name + " bó nóc", [P(-max(0.05, w / 2 - d / 2), 0, ze + d * 0.55 + 0.25), P(max(0.05, w / 2 - d / 2), 0, ze + d * 0.55 + 0.25)],
         0.12, K.simple((0.3, 0.22, 0.1), 0.95, name="StrawRidge"))
    if lamp:
        K.night_light(P(w / 4 + 0.1, -d / 2 - 0.6, 1.1), (1.0, 0.6, 0.3), 0.9, 2.6)
    rect_foot(x, y, w / 2 + 0.25, d / 2 + 0.25, yaw)


def water_wheel(name, x, y, flow_deg, radius=1.6, width=0.6):
    """Bánh xe nước đứng trong dòng chảy: hai vành, nan hoa, gáo."""
    a = math.radians(flow_deg)
    d = Vector((math.cos(a), math.sin(a), 0))
    ax = Vector((-math.sin(a), math.cos(a), 0))
    wd = K.wood((0.24, 0.15, 0.08), name="WheelWood")
    zc = radius - 0.35

    def pt(t, r, w):
        return tuple(Vector((x, y, zc)) + d * (r * math.cos(t)) + Vector((0, 0, r * math.sin(t))) + ax * w)

    for w in (-width / 2, width / 2):
        tube(f"{name} vành {w:.2f}", [pt(TAU * i / 32, radius, w) for i in range(32)], 0.06, wd, cyclic=True)
        tube(f"{name} vành trong {w:.2f}", [pt(TAU * i / 24, radius * 0.72, w) for i in range(24)], 0.04, wd, cyclic=True)
        for k in range(8):
            t = TAU * k / 8
            tube(f"{name} nan {w:.2f} {k}", [pt(t, 0.15, w), pt(t, radius, w)], 0.045, wd)
    for k in range(16):
        t = TAU * k / 16
        p0, p1 = Vector(pt(t, radius * 0.72, 0)), Vector(pt(t, radius * 1.08, 0))
        mid = (p0 + p1) / 2
        ob = box(f"{name} gáo {k}", (0, 0, 0), ((p1 - p0).length, width + 0.05, 0.05), wd)
        ob.matrix_world = Matrix.Translation(mid) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(-t, 4, "Y")
    tube(name + " trục", [pt(0, 0, -width / 2 - 0.7), pt(0, 0, width / 2 + 0.3)], 0.12, TIMBER())
    rect_foot(x, y, radius + 0.1, width / 2 + 0.2, a)


def field(name, x0, y0, x1, y1, rows, crop, seed=0):
    """Ruộng: bờ đất, luống và cây; lúa trên nền nước."""
    rnd = random.Random(seed)
    poly = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    if crop == "rice":
        flat_poly(name + " nước", poly, 0.03, K.simple((0.12, 0.14, 0.09), 0.08, coat=0.6, name="PaddyWater"))
    else:
        flat_poly(name + " đất", poly, 0.02, earth((0.22, 0.14, 0.08), name="TilledSoil"))
    dyke = earth((0.26, 0.2, 0.12), name="Dyke")
    for (ax, ay), (bx, by) in zip(poly, poly[1:] + poly[:1]):
        L = math.hypot(bx - ax, by - ay)
        box(f"{name} bờ {ax:.0f} {ay:.0f}", ((ax + bx) / 2, (ay + by) / 2, 0.08), (L + 0.4, 0.4, 0.16), dyke,
            yaw=math.atan2(by - ay, bx - ax))
    colors = {"rice": ((0.18, 0.34, 0.06), (0.36, 0.5, 0.1)), "veg": ((0.07, 0.24, 0.05), (0.22, 0.42, 0.1)),
              "herb": ((0.1, 0.22, 0.12), (0.3, 0.45, 0.25))}
    leaf = K.leaves(*colors[crop], 0.55, name="Crop" + crop.title())
    blobs = []
    sx, sy = (0.5, 0.42) if crop == "rice" else (0.55, 0.7)
    if rows == "y":
        sx, sy = sy, sx
    nx, ny = int((x1 - x0 - 0.6) / sx), int((y1 - y0 - 0.6) / sy)
    for i in range(nx):
        for j in range(ny):
            px = x0 + 0.3 + (i + 0.5) * (x1 - x0 - 0.6) / nx + rnd.uniform(-0.04, 0.04)
            py = y0 + 0.3 + (j + 0.5) * (y1 - y0 - 0.6) / ny + rnd.uniform(-0.04, 0.04)
            if crop == "rice":
                blobs.append(((px, py, 0.22), (0.12, 0.12, 0.2)))
            elif crop == "veg":
                blobs.append(((px, py, 0.14), (0.2, 0.2, 0.12)))
            else:
                blobs.append(((px, py, 0.18), (0.16, 0.16, 0.16)))
    leaf_cloud(name + " cây", blobs, len(blobs) * (26 if crop == "rice" else 34), 0.11 if crop == "rice" else 0.1,
               0.025 if crop == "rice" else 0.07, leaf, seed=seed, droop=-0.3 if crop == "rice" else 0.1, spread=0.4)
    FOOT.append(poly)


def haystack(name, x, y, seed=0):
    straw = K.simple((0.48, 0.37, 0.18), 0.95, grain=0.35, grain_scale=30, name="Hay")
    blob(name, (x, y, 0.55), (0.75, 0.75, 0.75), straw, seed=seed, rough=0.12, subdiv=3, flat_bottom=0.0)
    lathe(name + " chóp", [(0.25, 1.2), (0.05, 1.55), (0.0, 1.6)], straw, center=(x, y), n=10)
    tube(name + " cọc", [(x, y, 0), (x, y, 1.9)], 0.04, TIMBER())
    FOOT.append(ellipse(x, y, 0.8, 0.8, 10))


def woodpile(name, x, y, yaw=0.0, seed=0):
    rnd = random.Random(seed)
    log = K.bark((0.2, 0.13, 0.07))
    ends = K.simple((0.55, 0.42, 0.25), 0.8, grain=0.3, name="LogEnd")
    c, s = math.cos(yaw), math.sin(yaw)
    for row in range(4):
        for k in range(5 - row):
            px = (k - (4 - row) / 2) * 0.26
            pz = 0.13 + row * 0.22
            p0 = (x + px * c - (-0.7) * s, y + px * s + (-0.7) * c, pz)
            p1 = (x + px * c - 0.7 * s, y + px * s + 0.7 * c, pz)
            ob = tube(f"{name} khúc {row} {k}", [p0, p1], 0.12 + rnd.uniform(-0.02, 0.02), log)
            ob.data.materials.append(ends)
    rect_foot(x, y, 0.75, 0.8, yaw)


# ------------------------------------------------------------------ tháp nhiều tầng

def pagoda(name, tiers, base_w, tier_h=1.35, shrink=0.88, roof=K.ROOF_TEAL):
    """Tháp vuông nhiều tầng mái cong (dựng tại gốc toạ độ, dùng làm mẫu nhân bản)."""
    podium_h = 0.5
    box(name + " bệ", (0, 0, podium_h / 2), (base_w + 1.6, base_w + 1.6, podium_h), K.stone_blocks((0.42, 0.41, 0.38)))
    K.steps(name + " bậc", (0, -(base_w + 1.6) / 2, podium_h), 1.4, 0.3, podium_h, 3, K.STONE_LIGHT())
    tiles = K.roof_tiles(*roof)
    ridge = A.RIDGE_TEAL() if roof is K.ROOF_TEAL else A.RIDGE()
    z = podium_h
    w = base_w
    for t in range(tiers):
        H = tier_h * (1.25 if t == 0 else 1.0)
        box(f"{name} thân {t}", (0, 0, z + H / 2), (w, w, H), K.PLASTER())
        for sx in (-1, 1):
            for sy in (-1, 1):
                cyl(f"{name} cột {t} {sx}{sy}", (sx * w / 2, sy * w / 2), 0.09 * w / base_w + 0.05, z, z + H, K.LACQUER(), n=10)
        for side in range(4):
            ang = side * math.pi / 2
            fx, fy = math.sin(ang), -math.cos(ang)
            if t == 0 and side == 0:
                A.double_door(f"{name} cửa", 0, -w / 2 - 0.01, z, w * 0.32, H * 0.75)
            else:
                cx, cy = fx * (w / 2 + 0.02), fy * (w / 2 + 0.02)
                K.panel(f"{name} cửa sổ {t} {side}", (cx, cy, z + H * 0.55), w * 0.42, H * 0.5,
                             K.lattice((0.32, 0.05, 0.03), (1.0, 0.6, 0.24), 3.0, cells=(5, 4)), facing=ang - math.pi / 2)
        box(f"{name} xà {t}", (0, 0, z + H + 0.06), (w + 0.12, w + 0.12, 0.12), K.LACQUER())
        box(f"{name} diềm {t}", (0, 0, z + H + 0.16), (w + 0.14, w + 0.14, 0.09), A.GREEN_FRIEZE())
        ze = z + H + 0.22
        over = 0.75 + 0.15 * w / base_w
        hip_roof(f"{name} mái {t}", (0, 0), (w / 2 - 0.05, w / 2 - 0.05), (w / 2 + over, w / 2 + over), ze + 0.55, ze,
                 tiles, lift=0.35, flare=0.1, fascia=K.LACQUER(), ridge=ridge, ridge_ends=None, rows=6, per_unit=5)
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
            A.hanging_lantern(f"{name} đèn {t} {k}", sx * (w / 2 + over - 0.1), sy * (w / 2 + over - 0.1), ze + 0.25, 0.11,
                              drop=0.12, light=(t % 2 == 0))
        z = ze + 0.55
        if t < tiers - 1:
            box(f"{name} lan can {t}", (0, 0, z + 0.1), (w * shrink + 0.3, w * shrink + 0.3, 0.2), K.LACQUER())
        w *= shrink
    # mái chóp
    hip_roof(name + " chóp", (0, 0), (0.05, 0.05), (w / 2 + 0.6, w / 2 + 0.6), z + 1.1, z, tiles, lift=0.3,
             fascia=K.LACQUER(), ridge=ridge, rows=8)
    for k in range(7):
        sphere(f"{name} chuỗi ngọc {k}", (0, 0, z + 1.25 + k * 0.22), 0.13 - k * 0.012, K.GOLD())
    tube(name + " cột chóp", [(0, 0, z + 1.0), (0, 0, z + 2.9)], 0.04, K.GOLD())
    sphere(name + " ngọc đỉnh", (0, 0, z + 3.0), 0.12, K.JADE())
    K.footprint_rect(0, 0, (base_w + 1.6) / 2, (base_w + 1.6) / 2)
    # đi lại: bệ đặc, ba bậc trước bệ và chiếu nghỉ tới cửa tầng dưới; hai bên bậc chặn
    P = base_w + 1.6
    K.walk_floor(-P / 2, -P / 2, P / 2, P / 2, podium_h, open=False)
    K.walk_stairs(0, 1.4, -P / 2, 0.3, 3, podium_h)
    K.walk_floor(-0.7, -P / 2, 0.7, -base_w / 2 - 0.08, podium_h)
    for sx in (-1, 1):
        K.block_rect(sx * 0.8, -P / 2 - 0.45, 0.07, 0.45)
    return z + 3.1


# ------------------------------------------------------------------ cây

TREE_LOOKS = {
    "cherry": (((0.86, 0.5, 0.62), (0.98, 0.78, 0.84)), ((0.5, 0.2, 0.28), (0.66, 0.34, 0.42)), (0.16, 0.1, 0.08)),
    "green": (((0.06, 0.2, 0.04), (0.24, 0.4, 0.08)), ((0.02, 0.07, 0.02), (0.05, 0.12, 0.03)), (0.14, 0.1, 0.07)),
    "maple": (((0.6, 0.12, 0.03), (0.9, 0.42, 0.08)), ((0.3, 0.05, 0.02), (0.45, 0.14, 0.04)), (0.14, 0.09, 0.06)),
    "willow": (((0.2, 0.34, 0.08), (0.42, 0.55, 0.16)), ((0.06, 0.12, 0.03), (0.12, 0.2, 0.05)), (0.15, 0.12, 0.08)),
}


def broadleaf(look, seed):
    """Cây tán rộng (anh đào, cây xanh, phong, liễu) theo khung của ochre_tree trong sect_assets."""
    rnd = random.Random(seed)
    (la, lb), (ia, ib), bark_col = TREE_LOOKS[look]
    bark = K.bark(bark_col)
    leaf = K.leaves(la, lb, 0.5, name=f"Leaf{look.title()}")
    inner = K.leaves(ia, ib, 0.6, name=f"Inner{look.title()}")
    willow = look == "willow"
    trunk_top = (0.04, 0.02, 0.95 if not willow else 1.15)
    A.branch("trunk", A.bend_path((0, 0, 0), trunk_top, 6, 0.05, seed), 0.16, 0.09, bark)
    for k in range(4):
        tube(f"root {k}", [(0.2 * math.cos(k * 1.6 + 0.3), 0.2 * math.sin(k * 1.6 + 0.3), 0.0), (0, 0, 0.24)], 0.045, bark,
             taper=[0.6, 1.2])
    crowns = []
    for k in range(7):
        a = TAU * k / 7 + rnd.uniform(-0.3, 0.3)
        rr = rnd.uniform(0.5, 0.85)
        c = (math.cos(a) * rr, math.sin(a) * rr * 0.75, rnd.uniform(1.4, 1.85) - (0.25 if willow else 0))
        r = (rnd.uniform(0.45, 0.6), rnd.uniform(0.4, 0.5), rnd.uniform(0.34, 0.42) * (1.5 if willow else 1))
        crowns.append((c, r))
        A.branch(f"bough {k}", A.bend_path(trunk_top, (c[0] * 0.8, c[1] * 0.8, c[2] - 0.1), 5, 0.06, seed + k, lift=0.06),
                 0.075, 0.025, bark)
    crowns.append(((0.0, 0.05, 2.05), (0.6, 0.52, 0.4)))
    for i, (c, r) in enumerate(crowns):
        blob(f"crown core {i}", c, tuple(v * 0.8 for v in r), inner, seed=seed + i, rough=0.2)
    leaf_cloud("crown", crowns, 17000, 0.07, 0.052 if not willow else 0.025, leaf, seed=seed,
               droop=0.3 if not willow else 1.4, spread=0.6 if not willow else 0.3)
    K.footprint_circle(0, 0, 0.22)


def shrub(seed, look="green"):
    rnd = random.Random(seed)
    (la, lb), (ia, ib), _ = TREE_LOOKS[look]
    leaf = K.leaves(la, lb, 0.55, name=f"Leaf{look.title()}")
    inner = K.leaves(ia, ib, 0.6, name=f"Inner{look.title()}")
    blobs = []
    for k in range(3):
        c = (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.2, 0.2), 0.28 + rnd.uniform(0, 0.1))
        r = (rnd.uniform(0.3, 0.42), rnd.uniform(0.26, 0.36), rnd.uniform(0.24, 0.32))
        blobs.append((c, r))
        blob(f"shrub core {k}", c, tuple(v * 0.8 for v in r), inner, seed=seed + k, rough=0.2, subdiv=3)
    leaf_cloud("shrub", blobs, 3200, 0.055, 0.04, leaf, seed=seed, droop=0.15)


def rock_cluster(seed):
    rnd = random.Random(seed)
    rk = K.rock((0.3, 0.3, 0.28), moss=(0.1, 0.18, 0.04), moss_amount=0.55, scale=1.6, name="FieldRock")
    for k in range(rnd.randint(2, 4)):
        r = rnd.uniform(0.25, 0.7) * (1.4 if k == 0 else 1)
        rock_foot(blob(f"rock {k}", (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.4, 0.4), r * 0.35), (r, r * 0.8, r * 0.65), rk,
                       seed=seed * 10 + k, rough=0.3, subdiv=3, flat_bottom=0.0))
    A.grass("tuft", (0.4, -0.3, 0), 0.25, 40, 0.3, A.GRASS(), seed=seed)


def grass_patch(seed, size=1.7, count=2600, h=(0.05, 0.15), flowers=0):
    """Mảng cỏ vuông `size`: lá cỏ tam giác nghiêng ngẫu nhiên, pháp tuyến hướng lên cho sáng đều như thảm cỏ."""
    rnd = random.Random(seed)
    verts, faces, var, nrm = [], [], [], []
    for i in range(count):
        x, y = rnd.uniform(-size / 2, size / 2), rnd.uniform(-size / 2, size / 2)
        hh = rnd.uniform(*h) * (1.7 if rnd.random() < 0.07 else 1.0)
        a = rnd.uniform(0, TAU)
        w = rnd.uniform(0.012, 0.024)
        la, lean = rnd.uniform(0, TAU), rnd.uniform(0.1, 0.55) * hh
        c, s_ = math.cos(a), math.sin(a)
        k = len(verts)
        verts += [(x - c * w, y - s_ * w, -0.01), (x + c * w, y + s_ * w, -0.01),
                  (x + math.cos(la) * lean, y + math.sin(la) * lean, hh)]
        faces.append((k, k + 1, k + 2))
        v = rnd.random()
        var += [v] * 3
        tilt = Vector((math.cos(la) * 0.3, math.sin(la) * 0.3, 1.0)).normalized()
        nrm += [tilt] * 3
    me = bpy.data.meshes.new("grass patch")
    me.from_pydata(verts, [], faces)
    me.update()
    for p in me.polygons:
        p.use_smooth = True
    me.normals_split_custom_set_from_vertices([tuple(n) for n in nrm])
    attr = me.attributes.new("leafvar", "FLOAT", "POINT")
    attr.data.foreach_set("value", var)
    me.materials.append(GRASS_BLADE())
    ob = bpy.data.objects.new("grass patch", me)
    K.scene.collection.objects.link(ob)
    K.S.objs.append(ob)
    if flowers:
        white = K.cloth((0.92, 0.92, 0.86), name="Petal")
        yellow = K.cloth((0.95, 0.78, 0.2), name="PetalYellow")
        heart = K.simple((0.95, 0.75, 0.15), 0.5, name="Pollen")
        for i in range(flowers):
            x, y = rnd.uniform(-size / 2, size / 2), rnd.uniform(-size / 2, size / 2)
            K.flower(f"hoa {i}", (x, y, rnd.uniform(0.1, 0.2)), rnd.uniform(0.03, 0.05), white if rnd.random() < 0.6 else yellow,
                     heart, petals=5, cup=0.15, facing=(0, -0.4, 1), seed=seed * 31 + i)
