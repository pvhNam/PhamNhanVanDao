"""Bộ kit dựng cảnh cho thế giới mở (KE_HOACH_THE_GIOI.md, mục 5.4): doanh trại gỗ, phế tích đá, kết giới.

Hàm dựng mẫu (lều, tháp canh, tường cọc...) dựng ở gốc toạ độ: mặt đất z = 0, mặt trước quay về nam (−y) như đồ vật của
sect_assets, để the_gioi_dat.place() nhân bản ra nhiều chỗ. Hàm dựng thẳng (tường đổ, bệ đá, cầu, dây kết giới) nhận
toạ độ thế giới. Chỗ chặn đi lại khai báo bằng K.footprint_*, đèn đêm bằng K.night_light.
Đơn vị mét, cùng tỉ lệ với tông môn (nhà đệ tử rộng khoảng 5,5 m, nhân vật cao khoảng 1,7 m).
"""
import math
import random

import bpy
from mathutils import Vector

import sect_assets as A
import sect_kit as K
import tong_mon_parts as T
from sect_kit import TAU, add_mesh, blob, box, cyl, lathe, sphere, tube


# ------------------------------------------------------------------ vật liệu

def CANVAS():
    return K.cloth((0.62, 0.56, 0.43), name="Canvas")


def CANVAS_DARK():
    return K.cloth((0.42, 0.36, 0.26), name="CanvasDark")


def CANVAS_RED():
    return K.cloth((0.4, 0.08, 0.05), name="CanvasRed")


def CANVAS_BLUE():
    return K.cloth((0.1, 0.14, 0.26), name="CanvasBlue")


def LOG():
    return K.bark((0.15, 0.1, 0.06), name="Log")


def LOG_END():
    return K.wood((0.36, 0.25, 0.14), 0.8, name="LogEnd")


def PLANK():
    return K.wood((0.27, 0.18, 0.1), 0.75, name="Plank")


def ROPE():
    return K.simple((0.42, 0.35, 0.22), 0.9, name="Rope")


def SHADOW():
    return K.simple((0.025, 0.02, 0.016), 0.95, name="TentInside")


def RUIN():
    return aged_blocks((0.27, 0.26, 0.23), name="RuinBlocks")


def OLD_STONE():
    return K.rock((0.3, 0.29, 0.26), moss=(0.06, 0.12, 0.03), moss_amount=0.55, scale=2.2, name="OldStone")


@K.cached
def aged_blocks(color=(0.27, 0.26, 0.23), moss=(0.045, 0.085, 0.025), course=(0.62, 0.3), name="AgedBlocks"):
    """Đá khối cũ (toạ độ vật): viên đậm nhạt khác nhau, mạch sẫm, vệt nước chảy dọc mặt, rêu đọng ở mạch và mặt
    trên, mặt đá rỗ."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, color, 0.9)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    geo = nodes.new("ShaderNodeNewGeometry")
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(co, sep.inputs["Vector"])
    cmb = nodes.new("ShaderNodeCombineXYZ")
    links.new(K.math_node(nodes, links, "ADD", sep.outputs["X"], sep.outputs["Y"]), cmb.inputs["X"])
    links.new(sep.outputs["Z"], cmb.inputs["Y"])
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.5
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = course[0]
    br.inputs["Row Height"].default_value = course[1]
    br.inputs["Mortar Size"].default_value = 0.014
    br.inputs["Mortar Smooth"].default_value = 0.5
    br.inputs["Bias"].default_value = 0.0
    br.inputs["Color1"].default_value = color + (1,)
    br.inputs["Color2"].default_value = tuple(c * 0.68 for c in color) + (1,)
    br.inputs["Mortar"].default_value = (0.035, 0.035, 0.028, 1)
    links.new(cmb.outputs[0], br.inputs["Vector"])
    col = br.outputs["Color"]
    stain = K.noise_tex(nodes, links, co, 0.9, 5, 0.6)
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, stain, 0.4, 0.75), col, tuple(c * 0.55 for c in color))
    # vệt nước chảy dọc: nhiễu kéo dài theo trục đứng
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (7.0, 7.0, 0.45)
    links.new(co, mp.inputs["Vector"])
    streak = K.ramp(nodes, links, K.noise_tex(nodes, links, mp.outputs[0], 1.0, 4, 0.55), 0.55, 0.78)
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", streak, 0.55), col, (0.06, 0.065, 0.045))
    speck = K.noise_tex(nodes, links, co, 24.0, 3, 0.7)
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, speck, 0.55, 0.72), 0.4),
                    col, tuple(min(1.0, c * 1.35) for c in color))
    # rêu: ở mạch, và trên mặt hướng lên
    nz = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geo.outputs["Normal"], nz.inputs["Vector"])
    patchy = K.ramp(nodes, links, K.noise_tex(nodes, links, co, 1.6, 6, 0.62), 0.45, 0.6)
    up = K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, nz.outputs["Z"], 0.55, 0.9), patchy)
    joint = K.math_node(nodes, links, "MULTIPLY", br.outputs["Fac"], K.ramp(nodes, links, stain, 0.35, 0.55))
    mossy = K.math_node(nodes, links, "MAXIMUM", up, joint)
    moss_col = K.mix_rgb(nodes, links, speck, tuple(c * 0.6 for c in moss), moss)
    col = K.mix_rgb(nodes, links, mossy, col, moss_col)
    links.new(col, b.inputs["Base Color"])
    pit = K.noise_tex(nodes, links, co, 14.0, 6, 0.65)
    hgt = K.math_node(nodes, links, "ADD", K.math_node(nodes, links, "SUBTRACT", 1.0, br.outputs["Fac"]),
                      K.math_node(nodes, links, "MULTIPLY", pit, 0.35))
    nrm = K.bump_from(nodes, links, hgt, 0.55, 0.025)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


@K.cached
def flagstones(color=(0.3, 0.28, 0.245), joint=(0.1, 0.08, 0.05), moss=0.0, scale=1.25, cut=None, name="Flagstones"):
    """Đá lát (nhìn từ trên, toạ độ vật): mỗi phiến một sắc, mạch đất hoặc rêu, vết bẩn. cut = (dài, rộng): phiến
    đẽo vuông lệch hàng, có vết nứt (sân đền cổ); None: phiến đá tự nhiên không đều (đường trại). moss: lượng rêu mọc ở
    mạch và loang lên mặt đá."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, color, 0.86)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    # bẻ cong toạ độ một chút cho mép phiến đá không thẳng
    warp = nodes.new("ShaderNodeTexNoise")
    warp.inputs["Scale"].default_value = 2.2
    warp.inputs["Detail"].default_value = 3
    links.new(co, warp.inputs["Vector"])
    wv = nodes.new("ShaderNodeVectorMath")
    wv.operation = "MULTIPLY_ADD"
    links.new(warp.outputs["Color"], wv.inputs[0])
    wv.inputs[1].default_value = (0.12, 0.12, 0.0)
    links.new(co, wv.inputs[2])
    edge = nodes.new("ShaderNodeTexVoronoi")
    edge.feature = "DISTANCE_TO_EDGE"
    edge.inputs["Scale"].default_value = scale
    edge.inputs["Randomness"].default_value = 0.8
    links.new(wv.outputs[0], edge.inputs["Vector"])
    cell = nodes.new("ShaderNodeTexVoronoi")
    cell.feature = "F1"
    cell.inputs["Scale"].default_value = scale
    cell.inputs["Randomness"].default_value = 0.8
    links.new(wv.outputs[0], cell.inputs["Vector"])
    stone_m = K.ramp(nodes, links, edge.outputs["Distance"], 0.018, 0.06)       # 0 ở mạch, 1 giữa phiến
    tone = nodes.new("ShaderNodeSeparateColor")
    links.new(cell.outputs["Color"], tone.inputs["Color"])
    edge_d = edge.outputs["Distance"]
    if cut:
        # phiến đẽo: mạch theo hàng gạch lớn, sắc mỗi phiến lấy từ màu ngẫu nhiên của viên gạch, vết nứt mảnh
        br = nodes.new("ShaderNodeTexBrick")
        br.offset = 0.5
        br.inputs["Scale"].default_value = 1.0
        br.inputs["Brick Width"].default_value = cut[0]
        br.inputs["Row Height"].default_value = cut[1]
        br.inputs["Mortar Size"].default_value = 0.022
        br.inputs["Mortar Smooth"].default_value = 0.6
        br.inputs["Bias"].default_value = 0.0
        br.inputs["Color1"].default_value = (1, 1, 1, 1)
        br.inputs["Color2"].default_value = (0, 0, 0, 1)
        links.new(co, br.inputs["Vector"])
        crack = nodes.new("ShaderNodeTexVoronoi")
        crack.feature = "DISTANCE_TO_EDGE"
        crack.inputs["Scale"].default_value = 1.7
        links.new(wv.outputs[0], crack.inputs["Vector"])
        crack_on = K.ramp(nodes, links, K.noise_tex(nodes, links, co, 0.7, 3, 0.5), 0.58, 0.66)
        cracks = K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, crack.outputs["Distance"], 0.012, 0.0), crack_on)
        stone_m = K.math_node(nodes, links, "MULTIPLY", K.math_node(nodes, links, "SUBTRACT", 1.0, br.outputs["Fac"]),
                              K.math_node(nodes, links, "SUBTRACT", 1.0, cracks))
        tone = nodes.new("ShaderNodeSeparateColor")
        tmix = K.mix_rgb(nodes, links, 0.5, br.outputs["Color"], cell.outputs["Color"])
        links.new(tmix, tone.inputs["Color"])
        edge_d = K.math_node(nodes, links, "MULTIPLY", K.math_node(nodes, links, "SUBTRACT", 1.0, br.outputs["Fac"]), 0.2)
    col = K.mix_rgb(nodes, links, tone.outputs[0], tuple(c * 0.68 for c in color), tuple(min(1.0, c * 1.12) for c in color))
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", tone.outputs[1], 0.35), col,
                    (color[0] * 1.08, color[1] * 0.96, color[2] * 0.82))
    stain = K.noise_tex(nodes, links, co, 0.55, 5, 0.6)
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, stain, 0.45, 0.75), 0.6), col,
                    joint)
    grit = K.noise_tex(nodes, links, co, 18.0, 4, 0.7)
    col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", K.ramp(nodes, links, grit, 0.5, 0.7), 0.35), col,
                    tuple(c * 0.6 for c in color))
    jcol = joint
    if moss:
        mz = K.ramp(nodes, links, K.noise_tex(nodes, links, co, 0.8, 6, 0.6), 0.62 - 0.25 * moss, 0.75 - 0.25 * moss)
        jcol = K.mix_rgb(nodes, links, mz, joint, (0.04, 0.075, 0.022))
        spread = K.math_node(nodes, links, "MULTIPLY", mz, K.ramp(nodes, links, edge_d, 0.12, 0.02))
        col = K.mix_rgb(nodes, links, K.math_node(nodes, links, "MULTIPLY", spread, 0.8), col, (0.05, 0.085, 0.025))
    col = K.mix_rgb(nodes, links, stone_m, jcol, col)
    links.new(col, b.inputs["Base Color"])
    hgt = K.math_node(nodes, links, "ADD", stone_m, K.math_node(nodes, links, "MULTIPLY", grit, 0.2))
    nrm = K.bump_from(nodes, links, hgt, 0.5, 0.02)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


def tuft(name, radius, count, h, mat, seed, lean=0.5, at=(0.0, 0.0), squash=1.0):
    """Búi cỏ tròn (cùng kiểu lá cỏ của tông môn): lá dày ở giữa, thưa và thấp dần ra mép, không thành ô vuông."""
    rnd = random.Random(seed)
    verts, faces, var, nrm = [], [], [], []
    for i in range(count):
        x, y = rnd.gauss(0, radius / 2.2), rnd.gauss(0, radius / 2.2)
        d = math.hypot(x, y) / radius
        if d > 1.0:
            continue
        hh = rnd.uniform(*h) * (1.0 - 0.55 * d * d) * (1.6 if rnd.random() < 0.06 else 1.0)
        a = rnd.uniform(0, TAU)
        w = rnd.uniform(0.012, 0.022)
        la = math.atan2(y, x) + rnd.uniform(-0.9, 0.9) if d > 0.2 else rnd.uniform(0, TAU)
        ln = rnd.uniform(0.15, lean) * hh * (0.6 + d)
        c, s = math.cos(a), math.sin(a)
        k = len(verts)
        ox, oy = at[0] + x, at[1] + y * squash
        verts += [(ox - c * w, oy - s * w, -0.01), (ox + c * w, oy + s * w, -0.01),
                  (ox + math.cos(la) * ln, oy + math.sin(la) * ln, hh)]
        faces.append((k, k + 1, k + 2))
        var += [rnd.random()] * 3
        nrm += [Vector((math.cos(la) * 0.3, math.sin(la) * 0.3, 1.0)).normalized()] * 3
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    for p in me.polygons:
        p.use_smooth = True
    me.normals_split_custom_set_from_vertices([tuple(n) for n in nrm])
    attr = me.attributes.new("leafvar", "FLOAT", "POINT")
    attr.data.foreach_set("value", var)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    K.scene.collection.objects.link(ob)
    K.S.objs.append(ob)
    return ob


def grass_tuft(seed=0, radius=0.7, flowers=0):
    """Búi cỏ đứng lẻ trên đất nện, mép đường, nền rừng."""
    rnd = random.Random(seed)
    tuft("búi cỏ", radius, int(1500 * radius * radius), (0.06, 0.17), T.GRASS_BLADE(), seed)
    if flowers:
        white = K.cloth((0.92, 0.92, 0.86), name="Petal")
        yellow = K.cloth((0.95, 0.78, 0.2), name="PetalYellow")
        heart = K.simple((0.95, 0.75, 0.15), 0.5, name="Pollen")
        for i in range(flowers):
            x, y = rnd.gauss(0, radius / 3), rnd.gauss(0, radius / 3)
            K.flower(f"hoa {i}", (x, y, rnd.uniform(0.1, 0.18)), rnd.uniform(0.03, 0.045),
                     white if rnd.random() < 0.6 else yellow, heart, petals=5, cup=0.15, facing=(0, -0.4, 1),
                     seed=seed * 31 + i)


def IVY_LEAF():
    return K.leaves((0.03, 0.085, 0.02), (0.09, 0.19, 0.04), 0.6, name="IvyLeaf")


def ivy_drape(name, top, length, width, drop, yaw, seed):
    """Dây leo bằng lá thật: thảm lá phủ đỉnh tường, vài dải lá rủ xuống mặt nam. top = (x, y, z) giữa đỉnh."""
    rnd = random.Random(seed)
    x, y, z = top
    c, s = math.cos(yaw), math.sin(yaw)
    blobs = [((x, y, z), (length * 0.5, width * 0.6, 0.12))]
    for k in range(rnd.randint(2, 4)):
        t = rnd.uniform(-0.42, 0.42) * length
        d = rnd.uniform(0.35, 1.0) * drop
        px, py = x + c * t + s * width * 0.55, y + s * t - c * width * 0.55
        blobs.append(((px, py, z - d / 2), (rnd.uniform(0.14, 0.26), 0.06, d / 2)))
    area = sum(r[0] * r[2] + r[0] * r[1] for _, r in blobs)
    K.leaf_cloud(name, blobs, int(900 * area) + 120, 0.07, 0.055, IVY_LEAF(), seed=seed, droop=0.35, shell=(0.85, 1.05),
                 top_bias=0.2)


def WARD_GLOW():
    return K.emissive((0.12, 0.45, 0.5), (0.35, 0.95, 1.0), 1.0, rough=0.3, glow_strength=3.0, name="WardGlow")


def TALISMAN():
    return K.cloth((0.86, 0.68, 0.2), name="Talisman")


def INK_RED():
    return K.simple((0.45, 0.04, 0.02), 0.6, name="InkRed")


def FLAME():
    return K.emissive((1.0, 0.42, 0.08), (1.0, 0.5, 0.12), 5.0, rough=0.5, glow_strength=7.0, name="Flame")


def EMBER():
    return K.emissive((0.3, 0.05, 0.01), (1.0, 0.25, 0.04), 2.0, rough=0.7, glow_strength=3.0, name="Ember")


def CHAR():
    return K.simple((0.05, 0.035, 0.025), 0.9, name="Charred")


# ------------------------------------------------------------------ doanh trại

def ridge_tent(cloth, seed=0):
    """Lều vải bạt: nóc chạy dọc bắc nam, cửa tam giác vén rèm ở đầu hồi phía nam, cột, dây néo, cờ đuôi nheo."""
    rnd = random.Random(seed)
    W, L, hr, he = 3.4, 4.4, 2.35, 0.5
    n, m = 10, 5
    for side in (-1, 1):
        verts, faces = [], []
        for j in range(n + 1):
            y = -L / 2 + L * j / n
            sag = 0.09 * math.sin(math.pi * j / n)
            for i in range(m + 1):
                t = i / m
                verts.append((side * (W / 2) * t, y, hr - sag + (he - hr + sag) * t - 0.07 * math.sin(math.pi * t)))
        for j in range(n):
            for i in range(m):
                a = j * (m + 1) + i
                faces.append((a, a + 1, a + m + 2, a + m + 1) if side > 0 else (a, a + m + 1, a + m + 2, a + 1))
        ob = add_mesh(f"mái lều {side}", verts, faces, cloth, smooth=True)
        ob.modifiers.new("dày", "SOLIDIFY").thickness = 0.03
        box(f"vách lều {side}", (side * W / 2, 0, he / 2), (0.04, L, he), cloth)
    for sgn in (-1, 1):
        y = sgn * L / 2
        add_mesh(f"đầu hồi {sgn}", [(-W / 2, y, 0), (W / 2, y, 0), (W / 2, y, he), (0, y, hr - 0.02), (-W / 2, y, he)],
                 [(0, 1, 2, 3, 4)], cloth)
    y = -L / 2 - 0.015
    add_mesh("cửa lều", [(-0.62, y, 0.02), (0.62, y, 0.02), (0, y, 1.78)], [(0, 1, 2)], SHADOW())
    flap = CANVAS_DARK()
    for sx in (-1, 1):
        add_mesh(f"rèm {sx}", [(sx * 0.62, y - 0.01, 0.02), (sx * 0.05, y - 0.01, 1.7), (sx * 0.98, y - 0.25, 0.25)],
                 [(0, 1, 2)], flap)
    log = LOG()
    for sgn in (-1, 1):
        cyl(f"cột lều {sgn}", (0, sgn * (L / 2 + 0.03)), 0.045, 0.0, hr + 0.28, log, n=8)
        top = (0, sgn * (L / 2 + 0.03), hr + 0.1)
        for sx in (-1, 1):
            stake = (sx * 0.75, sgn * (L / 2 + 1.05), 0.05)
            tube(f"dây néo {sgn} {sx}", [top, stake], 0.012, ROPE())
            cyl(f"cọc néo {sgn} {sx}", stake[:2], 0.03, -0.05, 0.18, log, n=6)
    tube("đòn nóc", [(0, -L / 2, hr - 0.02), (0, L / 2, hr - 0.02)], 0.04, log)
    pen = CANVAS_RED() if rnd.random() < 0.6 else CANVAS_BLUE()
    add_mesh("cờ lều", [(0, -L / 2 - 0.05, hr + 0.28), (0, -L / 2 - 0.05, hr + 0.06), (0.55, -L / 2 - 0.08, hr + 0.15)],
             [(0, 1, 2)], pen)
    K.footprint_rect(0, 0, W / 2 + 0.15, L / 2 + 0.2)


def round_tent(cloth, trim, seed=0):
    """Lều tròn chỉ huy: vách tròn, mái nón, dải viền màu, cửa rèm phía nam, cột cờ trên chóp."""
    R, hw, hr = 2.3, 1.55, 3.4
    lathe("vách lều tròn", [(R, 0.0), (R, hw)], cloth, n=32, close=False)
    lathe("mái lều tròn", [(R + 0.28, hw - 0.12), (R * 0.78, hw + 0.55), (R * 0.45, hw + 1.2), (0.22, hr - 0.06),
                            (0.0, hr)], cloth, n=32)
    lathe("viền vách", [(R + 0.012, hw - 0.32), (R + 0.012, hw - 0.04)], trim, n=32, close=False)
    lathe("viền mái", [(R + 0.3, hw - 0.14), (R + 0.2, hw - 0.02)], trim, n=32, close=False)
    box("cửa lều tròn", (0, -R - 0.02, 0.66), (1.0, 0.03, 1.32), SHADOW())
    for sx in (-1, 1):
        box(f"rèm lều tròn {sx}", (sx * 0.62, -R - 0.05, 0.7), (0.28, 0.05, 1.36), trim)
    cyl("chóp", (0, 0), 0.16, hr - 0.05, hr + 0.18, K.GOLD(), n=10, r_top=0.03)
    cyl("cột cờ chóp", (0, 0), 0.03, hr, hr + 1.0, LOG(), n=6)
    add_mesh("cờ chóp", [(0, 0, hr + 1.0), (0, 0, hr + 0.62), (0.75, -0.02, hr + 0.8)], [(0, 1, 2)], trim)
    K.footprint_circle(0, 0, R + 0.12, 12)


def watchtower():
    """Tháp canh gỗ: bốn chân gỗ tròn giằng chéo, sàn ván có lan can, mái ngói xanh cong, thang ở mặt nam, đèn lồng."""
    log, plank = LOG(), PLANK()
    b0, b1, zp = 2.0, 1.65, 6.0
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]

    def at(sx, sy, z):
        b = b0 + (b1 - b0) * z / zp
        return (sx * b, sy * b, z)

    for k, (sx, sy) in enumerate(corners):
        tube(f"chân tháp {k}", [(sx * b0, sy * b0, -0.3), at(sx, sy, zp + 0.05)], 0.17, log, taper=[1.15, 0.9])
    for k in range(4):
        (ax, ay), (bx, by) = corners[k], corners[(k + 1) % 4]
        for z0, z1 in ((0.4, 3.0), (3.2, 5.7)):
            tube(f"giằng {k} {z0}a", [at(ax, ay, z0), at(bx, by, z1)], 0.06, log)
            tube(f"giằng {k} {z0}b", [at(bx, by, z0), at(ax, ay, z1)], 0.06, log)
        tube(f"xà {k}", [at(ax, ay, 3.1), at(bx, by, 3.1)], 0.07, log)
    hw = b1 + 0.45
    box("sàn tháp", (0, 0, zp + 0.1), (2 * hw, 2 * hw, 0.2), plank)
    for k in range(4):
        a = k * math.pi / 2
        c, s = math.cos(a), math.sin(a)
        cx, cy = s * hw, -c * hw
        box(f"lan can {k}", (cx, cy, zp + 0.7), (2 * hw, 0.07, 1.0), plank, yaw=a)
        box(f"tay vịn {k}", (cx, cy, zp + 1.22), (2 * hw + 0.1, 0.13, 0.07), log, yaw=a)
    for sx, sy in corners:
        cyl(f"cột mái {sx} {sy}", (sx * (hw - 0.1), sy * (hw - 0.1)), 0.09, zp + 0.2, zp + 2.35, log, n=10)
    ze = zp + 2.3
    K.hip_roof("mái tháp", (0, 0), (0.05, 0.05), (hw + 0.6, hw + 0.6), ze + 1.3, ze, K.roof_tiles(*K.ROOF_BLUE),
               lift=0.18, fascia=K.DARK_WOOD(), ridge=A.RIDGE(), curls=True, rows=8, per_unit=5)
    sphere("ngọc nóc tháp", (0, 0, ze + 1.42), 0.13, K.GOLD(), squash=1.3)
    for sx in (-1, 1):
        tube(f"thang {sx}", [(sx * 0.32, -b0 - 0.95, 0.0), (sx * 0.32, -hw + 0.05, zp + 0.2)], 0.05, log)
    for k in range(1, 15):
        t = k / 15
        y, z = -b0 - 0.95 + (b0 + 0.95 - hw + 0.05) * t, (zp + 0.2) * t
        tube(f"bậc thang {k}", [(-0.32, y, z), (0.32, y, z)], 0.03, log)
    A.hanging_lantern("đèn tháp", 0, -hw + 0.12, ze - 0.02, size=0.2)
    K.footprint_rect(0, -0.4, b0 + 0.25, b0 + 0.65)


def palisade(length, seed=0):
    """Tường cọc gỗ dài `length` theo trục x: cọc tròn đầu vót nhọn cao thấp so le, hai đai ngang ở mặt trong (+y)."""
    rnd = random.Random(seed)
    log, tip = LOG(), LOG_END()
    n = max(2, int(round(length / 0.36)))
    for i in range(n):
        x = -length / 2 + (i + 0.5) * length / n
        y = rnd.uniform(-0.03, 0.03)
        r, h = rnd.uniform(0.15, 0.19), rnd.uniform(3.0, 3.5)
        cyl(f"cọc {i}", (x, y), r, -0.25, h, log, n=8)
        cyl(f"đầu cọc {i}", (x, y), r, h, h + 0.4, tip, n=8, r_top=0.02)
    for z in (0.9, 2.5):
        tube(f"đai {z}", [(-length / 2, 0.21, z), (length / 2, 0.21, z)], 0.07, T.TIMBER())
    K.footprint_rect(0, 0, length / 2, 0.32)


def camp_gate(width, closed=False):
    """Cổng trại: hai trụ gỗ lớn, hai xà, mái ngói nhỏ, biển gỗ sẫm viền vàng; closed: cánh cổng ván đóng kín."""
    log, plank = LOG(), PLANK()
    hw = width / 2
    for sx in (-1, 1):
        cyl(f"trụ cổng {sx}", (sx * (hw + 0.1), 0), 0.28, -0.25, 5.4, log, n=12)
        cyl(f"đầu trụ {sx}", (sx * (hw + 0.1), 0), 0.3, 5.4, 5.55, K.DARK_WOOD(), n=12)
        K.footprint_circle(sx * (hw + 0.1), 0, 0.36, 8)
    box("xà cổng", (0, 0, 4.85), (width + 1.4, 0.4, 0.34), plank)
    box("xà trên", (0, 0, 5.32), (width + 2.0, 0.5, 0.24), plank)
    K.hip_roof("mái cổng", (0, 0), (hw + 0.5, 0.05), (hw + 1.3, 0.75), 6.15, 5.5, K.roof_tiles(*K.ROOF_BLUE), lift=0.15,
               fascia=K.DARK_WOOD(), ridge=A.RIDGE(), curls=True, rows=6, per_unit=4)
    box("biển cổng", (0, -0.24, 4.3), (2.6, 0.08, 0.78), K.DARK_WOOD())
    for dz in (-0.42, 0.42):
        box(f"viền biển {dz}", (0, -0.28, 4.3 + dz), (2.7, 0.05, 0.06), K.GOLD())
    for k in range(4):
        box(f"chữ {k}", (-0.84 + 0.56 * k, -0.29, 4.3), (0.3, 0.03, 0.42), K.GOLD())
    if closed:
        for sx in (-1, 1):
            box(f"cánh cổng {sx}", (sx * hw / 2, 0, 1.85), (hw - 0.04, 0.16, 3.7), plank)
            for z in (0.7, 3.0):
                box(f"nẹp cánh {sx} {z}", (sx * hw / 2, -0.1, z), (hw - 0.1, 0.06, 0.22), log)
        box("then cài", (0, -0.16, 1.9), (1.4, 0.12, 0.18), K.DARK_WOOD())
        K.footprint_rect(0, 0, hw, 0.3)


def war_banner(color=(0.1, 0.14, 0.26), seed=0):
    """Cờ trại: cột gỗ sơn, xà ngang, lá cờ dài đuôi én viền vàng (vải tĩnh, ghép vào nền)."""
    rnd = random.Random(seed)
    st = K.stone_blocks((0.3, 0.3, 0.28))
    box("chân cờ", (0, 0, 0.12), (0.5, 0.5, 0.24), st, bevel=0.02)
    cyl("cán cờ", (0, 0), 0.05, 0.24, 4.4, K.LACQUER(), n=10)
    sphere("đầu cán", (0, 0, 4.5), 0.09, K.GOLD(), squash=1.5)
    box("xà cờ", (0.33, 0, 4.15), (0.66, 0.05, 0.05), K.DARK_WOOD())
    cloth = K.cloth(color, name=f"BannerCloth{color}")
    cols, rows = 3, 12
    verts, faces = [], []
    for j in range(rows + 1):
        t = j / rows
        z = 4.1 - 2.2 * t
        for i in range(cols + 1):
            u = i / cols
            x = 0.06 + 0.56 * u
            if j == rows:
                z = 4.1 - 2.2 + (0.35 if 0 < i < cols else 0.0) * (1 - abs(2 * u - 1))
            y = 0.06 * math.sin(t * 2.6 + u * 1.3 + rnd.random() * 0.3) * t
            verts.append((x, y, z))
    for j in range(rows):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
    add_mesh("lá cờ", verts, faces, cloth, smooth=True)
    for x in (0.08, 0.6):
        tube(f"viền cờ {x}", [(x, -0.01, 4.08), (x, -0.01, 1.95)], 0.012, K.GOLD())
    box("dấu cờ", (0.34, -0.03, 3.4), (0.3, 0.02, 0.3), K.GOLD())
    K.footprint_circle(0, 0, 0.26, 8)


def campfire(seed=0):
    """Lửa trại: vòng đá, củi chụm, ngọn lửa phát sáng, than hồng, hai khúc gỗ ngồi."""
    rnd = random.Random(seed)
    rk = K.rock((0.3, 0.29, 0.27), moss=(0.08, 0.12, 0.04), moss_amount=0.2, scale=3.0, name="FireRing")
    for i in range(10):
        a = TAU * i / 10 + rnd.uniform(-0.1, 0.1)
        r = rnd.uniform(0.14, 0.2)
        blob(f"đá bếp {i}", (0.62 * math.cos(a), 0.62 * math.sin(a), r * 0.35), (r * 1.3, r, r * 0.8), rk, seed=seed + i,
             rough=0.3, subdiv=2, flat_bottom=-r * 0.3)
    char = CHAR()
    for i in range(5):
        a = TAU * i / 5 + 0.3
        tube(f"củi {i}", [(0.5 * math.cos(a), 0.5 * math.sin(a), 0.05), (0.06 * math.cos(a), 0.06 * math.sin(a), 0.45)],
             0.06, char)
    blob("than hồng", (0, 0, 0.05), (0.42, 0.42, 0.08), EMBER(), seed=seed, rough=0.5, subdiv=3)
    fl = FLAME()
    for i, (dx, dy, h, r) in enumerate(((0, 0, 0.95, 0.22), (0.12, -0.05, 0.7, 0.15), (-0.12, 0.04, 0.62, 0.14),
                                         (0.02, 0.12, 0.55, 0.12))):
        lathe(f"lửa {i}", [(r, 0.1), (r * 1.1, 0.1 + h * 0.25), (r * 0.7, 0.1 + h * 0.6), (0.0, 0.1 + h)], fl,
              center=(dx, dy), n=10)
    log = LOG()
    for k, a in enumerate((0.6, 2.9)):
        c = Vector((1.75 * math.cos(a), 1.75 * math.sin(a), 0.2))
        d = Vector((-math.sin(a), math.cos(a), 0)) * 0.75
        tube(f"ghế gỗ {k}", [tuple(c - d), tuple(c + d)], 0.19, log)
        K.footprint_rect(c.x, c.y, 0.5, 0.5)
    K.night_light((0, 0, 0.7), (1.0, 0.5, 0.2), 2.6, 6.5)
    K.footprint_circle(0, 0, 0.85, 10)


def crate_pile(seed=0):
    """Hàng tiếp tế: hòm gỗ đóng nẹp, thùng tròn đai sắt, bao tải."""
    rnd = random.Random(seed)
    wd = K.wood((0.32, 0.22, 0.12), 0.7, name="CrateWood")
    edge = K.wood((0.16, 0.1, 0.05), 0.7, name="CrateEdge")
    iron = K.simple((0.12, 0.12, 0.13), 0.45, metal=0.8, name="Hoop")
    sack = K.cloth((0.55, 0.47, 0.32), name="Sack")
    pts = []
    for k, (x, y, s) in enumerate(((0.0, 0.0, 0.85), (0.92, 0.12, 0.75), (-0.85, 0.2, 0.7))[:rnd.randint(2, 3)]):
        box(f"hòm {k}", (x, y, s / 2), (s, s * 0.9, s), wd, yaw=rnd.uniform(-0.15, 0.15))
        for dz in (0.12, s - 0.12):
            box(f"nẹp hòm {k} {dz}", (x, y, dz), (s + 0.02, s * 0.9 + 0.02, 0.07), edge)
        pts.append((x, y, s))
    if rnd.random() < 0.7:
        x, y, s = pts[0]
        box("hòm trên", (x + 0.05, y, s + 0.3), (0.6, 0.55, 0.6), wd, yaw=0.3)
    for k in range(rnd.randint(1, 2)):
        x, y = -0.3 + k * 0.7, -0.85
        lathe(f"thùng {k}", [(0.3, 0.0), (0.36, 0.35), (0.3, 0.72), (0.0, 0.72)], wd, center=(x, y), n=16)
        for z in (0.15, 0.57):
            lathe(f"đai thùng {k} {z}", [(0.33, z - 0.03), (0.35, z + 0.03)], iron, center=(x, y), n=16, close=False)
    for k in range(rnd.randint(1, 3)):
        blob(f"bao {k}", (rnd.uniform(-1.1, 1.2), rnd.uniform(0.7, 0.95), 0.22), (0.34, 0.26, 0.24), sack,
             seed=seed * 7 + k, rough=0.25, subdiv=3, flat_bottom=-0.2)
    K.footprint_poly([(-1.3, -1.2), (1.4, -1.2), (1.4, 1.2), (-1.3, 1.2)])


def spirit_crystal(h=6.0):
    """Linh thạch trụ giữa trại: tinh thể ngọc lam lớn mọc trên tảng đá, vành đá quanh chân, sáng về đêm."""
    gem = K.emissive((0.07, 0.42, 0.52), (0.3, 0.9, 1.0), 0.7, rough=0.08, glow_strength=1.4, name="SpiritCrystal")
    rock = K.rock((0.23, 0.24, 0.25), moss=(0.06, 0.13, 0.04), moss_amount=0.3, scale=2.0, name="CrystalRock")
    blob("đá chân tinh thể", (0, 0, 0.3), (1.6, 1.3, 0.7), rock, seed=5, rough=0.3, subdiv=4, flat_bottom=0.0)
    A.crystal("tinh thể chính", (0, 0, 0.4), (0.04, -0.06, 1.0), h, 0.62, gem)
    rnd = random.Random(3)
    for i in range(7):
        a = TAU * i / 7 + rnd.uniform(-0.3, 0.3)
        base = (0.75 * math.cos(a), 0.6 * math.sin(a), 0.35)
        axis = (math.cos(a) * 0.55, math.sin(a) * 0.55, 1.0)
        A.crystal(f"tinh thể phụ {i}", base, axis, rnd.uniform(1.2, 2.6), rnd.uniform(0.18, 0.3), gem)
    st = K.stone_blocks((0.32, 0.32, 0.3), name="CrystalKerb")
    for i in range(18):
        a = TAU * i / 18
        box(f"vành đá {i}", (2.75 * math.cos(a), 2.75 * math.sin(a), 0.12), (0.9, 0.5, 0.3), st, yaw=a + math.pi / 2)
    K.night_light((0, 0, 2.6), (0.35, 0.9, 1.0), 2.4, 7.5)
    K.footprint_circle(0, 0, 3.05, 16)


def stele():
    """Bia trấn vực: bệ đá, thân bia đá sẫm, mũ bia, ba hàng chữ khắc ánh vàng ở mặt nam."""
    st = K.stone_blocks((0.3, 0.3, 0.29), name="SteleBase")
    slab = K.simple((0.19, 0.2, 0.19), 0.55, grain=0.25, grain_scale=8, name="SteleSlab")
    rune = K.emissive((0.55, 0.42, 0.14), (1.0, 0.75, 0.3), 0.6, glow_strength=1.6, name="SteleRune")
    box("bệ bia", (0, 0, 0.25), (1.7, 1.0, 0.5), st, bevel=0.04)
    box("bệ bia trên", (0, 0, 0.56), (1.4, 0.8, 0.12), K.STONE_LIGHT())
    box("thân bia", (0, 0, 0.62 + 1.15), (1.05, 0.3, 2.3), slab, bevel=0.03)
    box("mũ bia", (0, 0, 2.99), (1.25, 0.4, 0.22), st, bevel=0.04)
    sphere("ngọc mũ bia", (0, 0, 3.15), 0.14, K.JADE(), squash=1.2)
    for c in range(3):
        for r in range(7):
            box(f"chữ bia {c}.{r}", (-0.28 + 0.28 * c, -0.155, 2.5 - 0.22 * r), (0.11, 0.012, 0.13), rune)
    K.night_light((0, -0.5, 1.7), (1.0, 0.8, 0.4), 0.6, 2.0)
    K.footprint_rect(0, 0, 0.85, 0.5)


# ------------------------------------------------------------------ kết giới

def ward_pillar():
    """Cột trấn giới (Hộ Sơn Đại Trận, kết giới phong toả): trụ đá vuông, vòng phù văn sáng, ngọc trên chóp, lá bùa."""
    st = K.stone_blocks((0.2, 0.21, 0.23), name="WardStone")
    glow = WARD_GLOW()
    box("đế trụ", (0, 0, 0.12), (0.66, 0.66, 0.24), st, bevel=0.03)
    box("thân trụ", (0, 0, 0.24 + 0.85), (0.42, 0.42, 1.7), st, bevel=0.02)
    box("vòng phù", (0, 0, 1.47), (0.46, 0.46, 0.13), glow)
    cyl("chóp trụ", (0, 0), 0.32, 1.94, 2.22, st, n=4, r_top=0.03)
    sphere("ngọc trụ", (0, 0, 2.3), 0.1, glow)
    box("lá bùa", (0, -0.218, 1.0), (0.15, 0.012, 0.44), TALISMAN())
    box("chữ bùa", (0, -0.226, 1.0), (0.035, 0.012, 0.32), INK_RED())
    K.night_light((0, 0, 1.55), (0.35, 0.9, 1.0), 0.7, 2.4)
    K.footprint_rect(0, 0, 0.33, 0.33)


def ward_rope(name, a, b):
    """Dây bùa giữa hai cột kết giới (toạ độ thế giới, a, b là chỗ buộc), võng xuống, treo lá bùa."""
    a, b = Vector(a), Vector(b)
    d = b - a
    L = d.length
    n = max(4, int(L / 0.5))
    pts = []
    for i in range(n + 1):
        t = i / n
        p = a + d * t
        p.z -= 0.28 * math.sin(math.pi * t) * min(1.0, L / 6)
        pts.append(tuple(p))
    tube(name, pts, 0.022, K.emissive((0.6, 0.48, 0.2), (1.0, 0.82, 0.4), 0.5, glow_strength=1.2, name="WardRope"))
    yaw = math.atan2(d.y, d.x)
    k = int(L / 1.1)
    for i in range(1, k):
        t = i / k
        p = Vector(pts[int(round(t * n))])
        box(f"{name} bùa {i}", (p.x, p.y, p.z - 0.15), (0.09, 0.012, 0.24), TALISMAN(), yaw=yaw)


# ------------------------------------------------------------------ phế tích

def ruin_wall(name, pts, h, seed, zf, ivy=0.35):
    """Tường đá đổ theo đường gấp khúc (toạ độ thế giới): từng khối cao thấp như bị vỡ, gạch rơi quanh chân, dây leo
    phủ một phần (tỉ lệ khối có dây leo: ivy). zf(x, y): mặt đặt tường."""
    rnd = random.Random(seed)
    mat = RUIN()
    P = [Vector(p) for p in pts]
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]
        d = b - a
        L = d.length
        yaw = math.atan2(d.y, d.x)
        n = max(1, int(round(L / 0.95)))
        for k in range(n):
            p = a + d * ((k + 0.5) / n)
            hk = h * (0.42 + 0.58 * (0.5 + 0.5 * math.sin(seed * 1.7 + (k + i * 7) * 0.83))) * rnd.uniform(0.78, 1.05)
            z0 = zf(p.x, p.y) - 0.3
            box(f"{name} {i}.{k}", (p.x, p.y, z0 + (hk + 0.3) / 2), (L / n + 0.03, 0.72, hk + 0.3), mat, yaw=yaw)
            if rnd.random() < ivy:
                ivy_wall_top(f"{name} dây leo {i}.{k}", (p.x, p.y, z0 + hk + 0.32), L / n, yaw, hk, seed * 31 + i * 7 + k)
        for k in range(rnd.randint(2, 4)):
            q = a + d * rnd.random()
            q = Vector((q.x + rnd.uniform(-1.7, 1.7), q.y + rnd.uniform(-1.7, 1.7)))
            box(f"{name} gạch rơi {i}.{k}", (q.x, q.y, zf(q.x, q.y) + 0.12), (0.55, 0.4, 0.3), mat, yaw=rnd.uniform(0, TAU))
        c, s = math.cos(yaw), math.sin(yaw)
        mid = (a + b) / 2
        hx, hy = L / 2 + 0.36, 0.42
        K.footprint_poly([(mid.x + c * px - s * py, mid.y + s * px + c * py)
                          for px, py in ((-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy))])


def stone_column(h=4.0, broken=False, seed=0):
    """Cột đá cổ: chân vuông, thân tròn thót, đầu cột hai tầng; broken: gãy ngang, mặt gãy lởm chởm."""
    rnd = random.Random(seed)
    mat, trim = OLD_STONE(), RUIN()
    box("chân cột", (0, 0, 0.15), (1.05, 1.05, 0.3), trim, bevel=0.04)
    top = h if not broken else h * rnd.uniform(0.45, 0.8)
    cyl("thân cột", (0, 0), 0.4, 0.3, top, mat, n=18, r_top=0.36)
    if broken:
        blob("mặt gãy", (0, 0, top), (0.37, 0.37, 0.2), mat, seed=seed, rough=0.55, subdiv=3)
    else:
        box("đầu cột", (0, 0, top + 0.12), (0.95, 0.95, 0.24), trim)
        box("đầu cột trên", (0, 0, top + 0.3), (0.72, 0.72, 0.12), trim)
    K.footprint_circle(0, 0, 0.56, 10)


def fallen_column(length=3.6, seed=0):
    """Khúc cột đổ nằm trên đất."""
    mat = OLD_STONE()
    tube("cột đổ", [(-length / 2, 0, 0.34), (length / 2, 0, 0.36)], 0.36, mat)
    blob("đầu gãy", (length / 2, 0, 0.36), (0.2, 0.36, 0.36), mat, seed=seed, rough=0.5, subdiv=3)
    K.footprint_rect(0, 0, length / 2 + 0.1, 0.42)


def fallen_log(seed=0):
    """Thân cây đổ phủ rêu trong rừng."""
    rnd = random.Random(seed)
    L = rnd.uniform(3.2, 5.0)
    r = rnd.uniform(0.26, 0.38)
    tube("thân đổ", [(-L / 2, 0, r * 0.85), (0, 0.08, r * 0.9), (L / 2, 0, r * 0.8)], r, LOG(), taper=[1.1, 1.0, 0.85])
    moss = K.simple((0.05, 0.12, 0.03), 0.9, grain=0.4, grain_scale=14, name="LogMoss")
    for k in range(4):
        x = -L / 2 + L * (k + 0.5) / 4
        blob(f"rêu {k}", (x, 0, r * 1.6), (0.5, r * 0.8, 0.12), moss, seed=seed + k, rough=0.4, subdiv=3)
    K.footprint_rect(0, 0, L / 2 + 0.1, r + 0.1)


def stone_platform(name, cx, cy, w, d, h, z0, stairs_w, floors, ramps):
    """Bệ đá cổ (toạ độ thế giới) mặt lát, bậc ở mặt nam. Mặt bệ và bậc ghi vào floors, ramps cho lưới đi lại."""
    mat = RUIN()
    top = flagstones((0.21, 0.2, 0.18), (0.05, 0.05, 0.035), moss=0.8, cut=(1.35, 0.9), name="TempleFlags")
    zt = z0 + h
    box(name, (cx, cy, z0 + h / 2 - 0.2), (w, d, h + 0.4), mat)
    box(name + " mặt", (cx, cy, zt + 0.01), (w - 0.1, d - 0.1, 0.04), top)
    box(name + " gờ", (cx, cy, zt - 0.05), (w + 0.12, d + 0.12, 0.1), aged_blocks((0.31, 0.3, 0.27), course=(1.1, 0.1),
                                                                                  name="RuinLedge"))
    n = max(2, int(round(h / 0.22)))
    depth = 0.3
    K.steps(name + " bậc", (cx, cy - d / 2, zt), stairs_w, depth, h, n, mat, facing=-1)
    for sx in (-1, 1):
        box(f"{name} má bậc {sx}", (cx + sx * (stairs_w / 2 + 0.16), cy - d / 2 - n * depth / 2, z0 + h / 2 - 0.1),
            (0.32, n * depth, h + 0.2), mat)
        K.block_rect(cx + sx * (stairs_w / 2 + 0.16), cy - d / 2 - n * depth / 2, 0.16, n * depth / 2)
    floors.append(([(cx - w / 2, cy - d / 2), (cx + w / 2, cy - d / 2), (cx + w / 2, cy + d / 2), (cx - w / 2, cy + d / 2)],
                   zt))
    y0 = cy - d / 2 - n * depth
    ramps.append(([(cx - stairs_w / 2, y0), (cx + stairs_w / 2, y0), (cx + stairs_w / 2, cy - d / 2),
                   (cx - stairs_w / 2, cy - d / 2)], (cx, y0), (0.0, 1.0), n * depth, z0, zt))
    return zt


# ------------------------------------------------------------------ cầu

def plank_bridge(name, a, b, width, z):
    """Cầu ván gỗ (toạ độ thế giới) từ a tới b ở mặt cầu z: ván ngang, dầm, cột chân xuống nước, lan can dây."""
    a, b = Vector(a), Vector(b)
    d = b - a
    L = d.length
    ang = math.degrees(math.atan2(d.y, d.x))
    mid = (a + b) / 2
    T.plank_bridge(name, mid.x, mid.y, ang, L, width, z)
    del T.FLOOR[-1:]
    u = d.normalized()
    side = Vector((-u.y, u.x))
    log = LOG()
    n = max(2, int(L / 3.5))
    for sgn in (-1, 1):
        tops = []
        for i in range(n + 1):
            p = a + d * (i / n) + side * sgn * (width / 2 + 0.1)
            cyl(f"{name} cột {sgn} {i}", (p.x, p.y), 0.11, z - 3.0, z + 1.05, log, n=8)
            tops.append((p.x, p.y, z + 1.0))
        tube(f"{name} lan can {sgn}", tops, 0.035, ROPE())


# ------------------------------------------------------------------ đồ trong trại

def IRON():
    return K.simple((0.09, 0.09, 0.1), 0.4, metal=0.85, name="Iron")


def STRAW():
    return K.simple((0.58, 0.47, 0.25), 0.95, grain=0.6, grain_scale=60, name="Straw")


def IVY():
    return K.simple((0.045, 0.12, 0.03), 0.8, grain=0.55, grain_scale=26, name="Ivy")


def MOSS():
    m = K.leaves((0.03, 0.06, 0.016), (0.07, 0.12, 0.03), 0.95, scale=30.0, name="MossBlade")
    if "leafy" in m:
        del m["leafy"]          # rêu không đung đưa theo gió
    return m


def disc(name, center, radius, mat, tilt=0.0, n=24, facing=-1):
    """Đĩa đứng quay mặt về nam (facing −1), ngả ra sau `tilt` rad: mặt khiên, mặt bia bắn."""
    cx, cy, cz = center
    verts = [(cx, cy, cz)]
    for i in range(n):
        a = TAU * i / n
        x, z = radius * math.cos(a), radius * math.sin(a)
        verts.append((cx + x, cy - facing * z * math.sin(tilt), cz + z * math.cos(tilt)))
    faces = [(0, 1 + i, 1 + (i + 1) % n) if facing < 0 else (0, 1 + (i + 1) % n, 1 + i) for i in range(n)]
    return add_mesh(name, verts, faces, mat, smooth=True)


def weapon_rack(seed=0):
    """Giá binh khí: khung gỗ chữ A, sáu cây giáo dựng nghiêng có tua đỏ, hai khiên tròn tựa chân giá."""
    rnd = random.Random(seed)
    log, iron = LOG(), IRON()
    L = 2.4
    for sx in (-1, 1):
        x = sx * L / 2
        tube(f"chân giá {sx}a", [(x, -0.45, 0), (x, 0, 1.6)], 0.05, log)
        tube(f"chân giá {sx}b", [(x, 0.45, 0), (x, 0, 1.6)], 0.05, log)
    tube("xà giá", [(-L / 2 - 0.1, 0, 1.55), (L / 2 + 0.1, 0, 1.55)], 0.045, log)
    tube("xà dưới", [(-L / 2, -0.3, 0.35), (L / 2, -0.3, 0.35)], 0.035, log)
    shaft = K.wood((0.3, 0.2, 0.1), 0.6, name="SpearShaft")
    tassel = CANVAS_RED()
    n = 6
    for k in range(n):
        x = -L / 2 + 0.25 + (L - 0.5) * k / (n - 1) + rnd.uniform(-0.05, 0.05)
        foot = Vector((x, -0.42, 0.0))
        top = Vector((x + rnd.uniform(-0.06, 0.06), 0.12, 2.6 + rnd.uniform(-0.15, 0.2)))
        d = (top - foot).normalized()
        tube(f"cán giáo {k}", [tuple(foot), tuple(top)], 0.022, shaft)
        tube(f"mũi giáo {k}", [tuple(top), tuple(top + d * 0.34)], 0.032, iron, taper=[1.0, 0.08])
        if k % 2 == 0:
            blob(f"tua {k}", tuple(top - d * 0.06), (0.07, 0.07, 0.11), tassel, seed=k, rough=0.3, subdiv=2)
    face = K.wood((0.34, 0.12, 0.06), 0.55, name="ShieldFace")
    for k, x in enumerate((-0.75, 0.6)):
        disc(f"khiên {k}", (x, -0.62, 0.48), 0.46, face, tilt=0.35)
        tube(f"vành khiên {k}", [(x + 0.47 * math.cos(a), -0.62 + 0.47 * math.sin(a) * math.sin(0.35),
                                  0.48 + 0.47 * math.sin(a) * math.cos(0.35))
                                 for a in [TAU * i / 20 for i in range(20)]], 0.025, iron, cyclic=True)
        sphere(f"núm khiên {k}", (x, -0.66, 0.48), 0.08, K.GOLD(), squash=0.6)
    K.footprint_rect(0, 0, L / 2 + 0.2, 0.6)


def archery_target(seed=0):
    """Bia tập bắn: bia rơm tròn trên giá ba chân, vòng sơn đỏ trắng, tâm vàng, vài mũi tên cắm."""
    rnd = random.Random(seed)
    log = LOG()
    tilt, cz = 0.22, 1.25
    for sx in (-1, 1):
        tube(f"chân bia {sx}", [(sx * 0.55, -0.25, 0), (sx * 0.12, 0.05, cz + 0.5)], 0.04, log)
    tube("chân sau", [(0, 0.85, 0), (0, 0.15, cz + 0.4)], 0.04, log)
    paint = [STRAW(), K.simple((0.75, 0.72, 0.64), 0.8, name="TargetWhite"),
             K.simple((0.55, 0.06, 0.04), 0.7, name="TargetRed"), K.simple((0.75, 0.72, 0.64), 0.8, name="TargetWhite"),
             K.GOLD()]
    for k, (r, mat) in enumerate(zip((0.72, 0.56, 0.4, 0.25, 0.11), paint)):
        disc(f"vòng bia {k}", (0, -0.02 - 0.012 * k, cz), r, mat, tilt=tilt)
    lathe("vành rơm", [(0.72, -0.12), (0.76, -0.06), (0.74, 0.0)], STRAW(), center=(0, 0), n=24, close=False)
    shaft = K.wood((0.45, 0.33, 0.18), 0.6, name="ArrowShaft")
    fletch = K.simple((0.8, 0.78, 0.72), 0.8, name="Fletch")
    for k in range(rnd.randint(2, 4)):
        a, r = rnd.uniform(0, TAU), rnd.uniform(0.05, 0.5)
        p = Vector((r * math.cos(a), -0.1, cz + r * math.sin(a) * math.cos(tilt)))
        q = p + Vector((rnd.uniform(-0.1, 0.1), -0.62, rnd.uniform(-0.08, 0.12)))
        tube(f"tên {k}", [tuple(p), tuple(q)], 0.008, shaft)
        add_mesh(f"lông tên {k}", [tuple(q), tuple(q + Vector((0, 0.14, 0.05))), tuple(q + Vector((0, 0.14, -0.03)))],
                 [(0, 1, 2)], fletch)
    K.footprint_circle(0, 0.2, 0.6, 10)


def cart(seed=0):
    """Xe kéo tay hai bánh: thùng ván, bánh gỗ nan hoa, càng chống xuống đất, chở bao tải và thùng."""
    rnd = random.Random(seed)
    plank, log, iron = PLANK(), LOG(), IRON()
    W, Lb, zb, R = 1.45, 2.2, 0.78, 0.62
    box("sàn xe", (0, 0, zb), (W, Lb, 0.08), plank)
    for sx in (-1, 1):
        box(f"thành xe {sx}", (sx * (W / 2 - 0.03), 0, zb + 0.24), (0.06, Lb, 0.42), plank)
    for sy in (-1, 1):
        box(f"đầu xe {sy}", (0, sy * (Lb / 2 - 0.03), zb + 0.2), (W, 0.06, 0.34), plank)
    for sx in (-1, 1):
        x = sx * (W / 2 + 0.12)
        tube(f"vành bánh {sx}", [(x, R * math.cos(a), R + R * math.sin(a)) for a in [TAU * i / 28 for i in range(28)]],
             0.05, log, cyclic=True)
        for k in range(8):
            a = TAU * k / 8 + 0.2
            tube(f"nan {sx} {k}", [(x, 0, R), (x, (R - 0.04) * math.cos(a), R + (R - 0.04) * math.sin(a))], 0.022, log)
        tube(f"moay ơ {sx}", [(x - 0.1, 0, R), (x + 0.1, 0, R)], 0.08, iron)
        tube(f"càng {sx}", [(sx * 0.42, -Lb / 2 + 0.2, zb - 0.06), (sx * 0.36, -Lb / 2 - 1.5, 0.08)], 0.05, log)
    tube("trục xe", [(-W / 2 - 0.2, 0, R), (W / 2 + 0.2, 0, R)], 0.045, iron)
    tube("đòn ngang càng", [(-0.36, -Lb / 2 - 1.35, 0.15), (0.36, -Lb / 2 - 1.35, 0.15)], 0.035, log)
    sack = K.cloth((0.55, 0.47, 0.32), name="Sack")
    for k in range(rnd.randint(3, 5)):
        blob(f"bao xe {k}", (rnd.uniform(-0.35, 0.35), rnd.uniform(-0.7, 0.7), zb + 0.25 + 0.15 * (k > 2)),
             (0.34, 0.27, 0.22), sack, seed=seed * 5 + k, rough=0.25, subdiv=3, flat_bottom=-0.16)
    K.footprint_rect(0, -0.6, W / 2 + 0.25, Lb / 2 + 0.95)


def well():
    """Giếng đá: thành giếng xây đá, nước sẫm, khung gỗ mái ngói nhỏ, trục quay dây thừng, gầu gỗ."""
    st = K.stone_blocks((0.36, 0.35, 0.33), name="WellStone")
    lathe("thành giếng", [(0.98, 0.0), (0.98, 0.78), (0.72, 0.78), (0.72, 0.1)], st, n=28, close=False)
    lathe("miệng giếng", [(1.02, 0.74), (1.02, 0.84), (0.68, 0.84), (0.68, 0.74)], K.STONE_LIGHT(), n=28)
    cyl("nước giếng", (0, 0), 0.72, 0.0, 0.32, K.simple((0.02, 0.035, 0.04), 0.08, name="WellWater"), n=24)
    log = LOG()
    for sx in (-1, 1):
        cyl(f"cột giếng {sx}", (sx * 0.95, 0), 0.08, 0.0, 2.4, log, n=8)
    tube("trục quay", [(-1.0, 0, 1.7), (1.0, 0, 1.7)], 0.06, log)
    tube("tay quay", [(1.0, 0, 1.7), (1.25, 0, 1.7), (1.25, -0.22, 1.55)], 0.025, IRON())
    tube("dây giếng", [(0.1, 0, 1.66), (0.1, 0, 1.05)], 0.012, ROPE())
    lathe("gầu", [(0.13, 0.9), (0.16, 1.08), (0.0, 1.08)], K.wood((0.3, 0.2, 0.1), 0.7, name="Bucket"),
          center=(0.1, 0), n=12, close=False)
    K.hip_roof("mái giếng", (0, 0), (0.05, 0.05), (1.4, 0.9), 2.95, 2.35, K.roof_tiles(*K.ROOF_BLUE), lift=0.1,
               fascia=K.DARK_WOOD(), ridge=A.RIDGE(), curls=True, rows=4, per_unit=5)
    K.footprint_circle(0, 0, 1.08, 14)


def torch_post(seed=0):
    """Đuốc trại: cột gỗ, chậu sắt trên đỉnh, lửa cháy, sáng về đêm."""
    log, iron = LOG(), IRON()
    cyl("cột đuốc", (0, 0), 0.07, -0.1, 2.3, log, n=8)
    for k in range(3):
        a = TAU * k / 3
        tube(f"chống đuốc {k}", [(0.35 * math.cos(a), 0.35 * math.sin(a), 0.0), (0.05 * math.cos(a), 0.05 * math.sin(a), 0.6)],
             0.03, log)
    lathe("chậu đuốc", [(0.06, 2.25), (0.24, 2.4), (0.27, 2.55)], iron, n=12, close=False)
    blob("than đuốc", (0, 0, 2.45), (0.2, 0.2, 0.06), EMBER(), seed=seed, rough=0.5, subdiv=2)
    fl = FLAME()
    for i, (dx, dy, h, r) in enumerate(((0, 0, 0.55, 0.13), (0.07, -0.04, 0.38, 0.09), (-0.07, 0.03, 0.34, 0.08))):
        lathe(f"lửa đuốc {i}", [(r, 2.48), (r * 1.1, 2.48 + h * 0.25), (r * 0.65, 2.48 + h * 0.6), (0.0, 2.48 + h)], fl,
              center=(dx, dy), n=8)
    K.night_light((0, 0, 2.75), (1.0, 0.55, 0.2), 1.5, 5.0)
    K.footprint_circle(0, 0, 0.2, 8)


def mess_table(seed=0):
    """Bàn ăn dài ngoài trời, hai ghế băng, bát, vò rượu."""
    rnd = random.Random(seed)
    plank, log = PLANK(), LOG()
    box("mặt bàn", (0, 0, 0.78), (2.6, 0.85, 0.07), plank)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(f"chân bàn {sx} {sy}", (sx * 1.1, sy * 0.3), 0.05, 0.0, 0.75, log, n=6)
        box(f"ghế {sx}", (0, sx * 0.75, 0.45), (2.4, 0.3, 0.06), plank)
        for x in (-0.95, 0.95):
            box(f"chân ghế {sx} {x}", (x, sx * 0.75, 0.21), (0.08, 0.26, 0.42), log)
    bowl = K.celadon((0.5, 0.55, 0.5), name="BowlGlaze")
    for k in range(rnd.randint(3, 5)):
        x, y = rnd.uniform(-1.1, 1.1), rnd.uniform(-0.28, 0.28)
        lathe(f"bát {k}", [(0.04, 0.815), (0.09, 0.84), (0.11, 0.88)], bowl, center=(x, y), n=12, close=False)
    jar = K.simple((0.28, 0.17, 0.09), 0.5, coat=0.3, name="WineJar")
    lathe("vò rượu", [(0.0, 0.815), (0.1, 0.815), (0.16, 0.95), (0.12, 1.08), (0.06, 1.12), (0.07, 1.16), (0.0, 1.16)], jar,
          center=(0.7, 0.05), n=14)
    K.footprint_rect(0, 0, 1.35, 0.95)


def hay_bales(seed=0):
    """Ụ rơm: kiện rơm vuông xếp chồng, buộc dây."""
    rnd = random.Random(seed)
    straw, rope = STRAW(), ROPE()
    spots = [(-0.6, 0, 0), (0.6, 0, 0), (0, 0.05, 1)] if rnd.random() < 0.6 else [(-0.6, 0, 0), (0.6, 0, 0), (0, 0.9, 0)]
    for k, (x, y, lv) in enumerate(spots):
        z = 0.28 + 0.56 * lv
        yaw = rnd.uniform(-0.12, 0.12)
        box(f"kiện rơm {k}", (x, y, z), (1.15, 0.75, 0.55), straw, yaw=yaw, bevel=0.06)
        for dx in (-0.3, 0.3):
            box(f"dây rơm {k} {dx}", (x + dx, y, z), (0.04, 0.77, 0.57), rope, yaw=yaw)
    K.footprint_rect(0, 0.4, 1.25, 0.9)


def drying_rack(seed=0):
    """Giá phơi: khung gỗ, sào ngang vắt da thú và vải."""
    rnd = random.Random(seed)
    log = LOG()
    for sx in (-1, 1):
        tube(f"chân phơi {sx}a", [(sx * 1.3, -0.4, 0), (sx * 1.3, 0, 1.9)], 0.045, log)
        tube(f"chân phơi {sx}b", [(sx * 1.3, 0.4, 0), (sx * 1.3, 0, 1.9)], 0.045, log)
    tube("sào phơi", [(-1.45, 0, 1.85), (1.45, 0, 1.85)], 0.035, log)
    hide = K.simple((0.4, 0.28, 0.17), 0.8, grain=0.5, grain_scale=10, name="Hide")
    for k, x in enumerate((-0.8, 0.05, 0.8)):
        mat = hide if k != 1 else CANVAS_DARK()
        w, h = rnd.uniform(0.55, 0.75), rnd.uniform(0.8, 1.1)
        add_mesh(f"đồ phơi {k}", [(x - w / 2, -0.02, 1.85), (x + w / 2, -0.02, 1.85), (x + w / 2 + 0.04, -0.06, 1.85 - h),
                                  (x - w / 2 - 0.05, -0.05, 1.85 - h * 0.9)], [(0, 1, 2, 3)], mat)
    K.footprint_rect(0, 0, 1.45, 0.45)


def mushroom_cluster(seed=0, glow=False):
    """Cụm nấm dưới rừng: nấm mũ đỏ đốm trắng, hoặc linh cô phát sáng xanh lam về đêm."""
    rnd = random.Random(seed)
    stem = K.simple((0.78, 0.74, 0.62), 0.7, name="MushStem")
    if glow:
        cap = K.emissive((0.08, 0.32, 0.42), (0.3, 0.85, 1.0), 0.8, rough=0.4, glow_strength=1.6, name="SpiritMush")
    else:
        cap = K.simple((0.48, 0.07, 0.04), 0.45, coat=0.3, name="MushCap")
    for k in range(rnd.randint(3, 7)):
        x, y = rnd.uniform(-0.35, 0.35), rnd.uniform(-0.3, 0.3)
        h, r = rnd.uniform(0.08, 0.26), rnd.uniform(0.05, 0.13)
        cyl(f"chân nấm {k}", (x, y), r * 0.28, 0.0, h, stem, n=8)
        lathe(f"mũ nấm {k}", [(r * 0.3, h - 0.01), (r, h + 0.01), (r * 0.85, h + r * 0.45), (0.0, h + r * 0.65)], cap,
              center=(x, y), n=12)
    if glow:
        K.night_light((0, 0, 0.3), (0.35, 0.85, 1.0), 0.45, 2.2)


def fern_patch(seed=0):
    """Khóm dương xỉ dưới tán rừng: vài bụi, mỗi bụi lá xoè tròn."""
    rnd = random.Random(seed)
    mat = K.leaves((0.03, 0.1, 0.025), (0.09, 0.2, 0.04), 0.6, name="Fern")
    for c in range(rnd.randint(2, 3)):
        cx, cy = rnd.uniform(-0.45, 0.45), rnd.uniform(-0.35, 0.35)
        n = rnd.randint(7, 10)
        for k in range(n):
            a = TAU * k / n + rnd.uniform(-0.2, 0.2)
            A.frond(f"dương xỉ {c}.{k}", (cx, cy, 0.02), a, rnd.uniform(0.45, 0.7), mat, lift=rnd.uniform(0.7, 1.0),
                    droop=0.85, pairs=9, leaflet=0.11)


def moss_patch(seed=0):
    """Mảng rêu xốp trên mặt đá lát: sợi rêu ngắn mọc dày, mép loang."""
    rnd = random.Random(seed)
    for k in range(rnd.randint(2, 4)):
        r = rnd.uniform(0.22, 0.5)
        tuft(f"rêu lát {k}", r, int(5200 * r * r), (0.012, 0.035), MOSS(), seed * 7 + k, lean=0.9,
             at=(rnd.uniform(-0.45, 0.45), rnd.uniform(-0.35, 0.35)), squash=rnd.uniform(0.6, 1.0))


def rubble(seed=0, size=1.0):
    """Đống đá vỡ: khối đá đẽo gãy đổ chồng lên nhau, đá vụn quanh chân."""
    rnd = random.Random(seed)
    mat, old = RUIN(), OLD_STONE()
    for k in range(rnd.randint(4, 7)):
        w, d, h = rnd.uniform(0.45, 0.95) * size, rnd.uniform(0.35, 0.6) * size, rnd.uniform(0.25, 0.45) * size
        lv = 1 if k > 3 else 0
        box(f"khối vỡ {k}", (rnd.uniform(-0.7, 0.7) * size, rnd.uniform(-0.5, 0.5) * size, h / 2 + lv * 0.3 * size),
            (w, d, h), mat, yaw=rnd.uniform(0, TAU), bevel=0.03)
    for k in range(rnd.randint(4, 8)):
        r = rnd.uniform(0.08, 0.18) * size
        blob(f"đá vụn {k}", (rnd.uniform(-1.1, 1.1) * size, rnd.uniform(-0.9, 0.9) * size, r * 0.4), (r, r * 0.8, r * 0.6),
             old, seed=seed * 11 + k, rough=0.4, subdiv=2, flat_bottom=-r * 0.3)
    K.footprint_circle(0, 0, 0.85 * size, 10)


def ruined_gate(seed=0):
    """Cổng đá đổ (tam quan cổ) trước đền: hai trụ đá vuông, xà đá gãy một đầu rơi chéo xuống đất, rêu phủ."""
    rnd = random.Random(seed)
    mat, trim = OLD_STONE(), RUIN()
    for sx, h in ((-1, 4.6), (1, 3.3)):
        x = sx * 3.4
        box(f"chân trụ cổng {sx}", (x, 0, 0.25), (1.2, 1.2, 0.5), trim, bevel=0.04)
        box(f"trụ cổng {sx}", (x, 0, 0.5 + h / 2), (0.8, 0.8, h), mat, bevel=0.03)
        if sx < 0:
            box("đầu trụ cổng", (x, 0, 0.5 + h + 0.15), (1.1, 1.1, 0.3), trim, bevel=0.03)
        else:
            blob("mặt gãy trụ", (x, 0, 0.5 + h), (0.42, 0.42, 0.2), mat, seed=seed, rough=0.55, subdiv=3)
    tube("xà cổng đổ", [(-3.4, 0, 5.15), (2.6, -0.4, 0.35)], 0.32, mat)
    box("xà cổng gãy", (-2.55, 0, 5.3), (1.9, 0.62, 0.5), trim, bevel=0.03)
    ivy_drape("dây leo cổng", (-3.4, 0.0, 5.55), 1.3, 1.1, 2.6, 0.0, seed + 1)
    for k in range(rnd.randint(3, 5)):
        x = rnd.uniform(1.4, 3.6)
        box(f"gạch cổng {k}", (x, rnd.uniform(-1.2, 0.6), 0.15), (0.5, 0.4, 0.3), trim, yaw=rnd.uniform(0, TAU))
    for sx in (-1, 1):
        K.footprint_rect(sx * 3.4, 0, 0.62, 0.62)
    K.footprint_rect(1.0, -0.25, 1.5, 0.3)


def ivy_wall_top(name, center, length, yaw, h, seed):
    """Dây leo phủ trên đỉnh một khối tường đổ, rủ xuống mặt nam."""
    ivy_drape(name, center, length, 0.72, 0.85 * h, yaw, seed)


def paved_path(name, pts, width, zf, lift=0.035):
    """Đường lát đá trong trại (toạ độ thế giới): dải đá lát bám mặt đất, mép viền đá."""
    mat = flagstones()
    kerb = aged_blocks((0.25, 0.24, 0.21), name="CampKerb")
    P = [Vector(p) for p in pts]
    verts, faces = [], []
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]
        d = (b - a)
        L = d.length
        u = d.normalized()
        side = Vector((-u.y, u.x))
        n = max(1, int(L / 0.5))
        for k in range(n + (1 if i == len(P) - 2 else 0)):
            p = a + d * (k / n)
            for sgn in (-1, 1):
                q = p + side * sgn * width / 2
                verts.append((q.x, q.y, zf(q.x, q.y) + lift))
    rows = len(verts) // 2
    for r in range(rows - 1):
        faces.append((2 * r, 2 * r + 1, 2 * r + 3, 2 * r + 2))
    add_mesh(name, verts, faces, mat)
    for sgn in (-1, 1):
        edge = [verts[2 * r + (sgn > 0)] for r in range(rows)]
        tube(f"{name} viền {sgn}", [(x, y, z + 0.01) for x, y, z in edge], 0.07, kerb)


def draped_rect(name, cx, cy, hx, hy, zf, lift, mat, step=0.5):
    """Tấm chữ nhật (toạ độ thế giới) phủ bám mặt đất zf(x, y) + lift, lưới mỗi ô step m."""
    nx, ny = max(1, round(2 * hx / step)), max(1, round(2 * hy / step))
    verts = [(cx - hx + 2 * hx * i / nx, cy - hy + 2 * hy * j / ny) for j in range(ny + 1) for i in range(nx + 1)]
    verts = [(x, y, zf(x, y) + lift) for x, y in verts]
    faces = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i)
             for j in range(ny) for i in range(nx)]
    add_mesh(name, verts, faces, mat)
    ring = [(cx - hx + 2 * hx * i / nx, cy - hy) for i in range(nx)] + \
           [(cx + hx, cy - hy + 2 * hy * j / ny) for j in range(ny)] + \
           [(cx + hx - 2 * hx * i / nx, cy + hy) for i in range(nx)] + \
           [(cx - hx, cy + hy - 2 * hy * j / ny) for j in range(ny)]
    return [(x, y, zf(x, y) + lift) for x, y in ring]


def paved_square(name, cx, cy, hx, hy, zf, lift=0.04):
    """Sân lát đá chữ nhật (toạ độ thế giới) ở ngã tư giữa trại, bám mặt đất, viền đá."""
    mat = flagstones()
    ring = draped_rect(name, cx, cy, hx, hy, zf, lift, mat)
    kerb = aged_blocks((0.25, 0.24, 0.21), name="CampKerb")
    tube(name + " viền", [(x, y, z + 0.01) for x, y, z in ring], 0.08, kerb, cyclic=True)


def notice_board(seed=0):
    """Bảng cáo thị: hai cột gỗ, mái ngói nhỏ, tấm ván dán giấy nhiệm vụ, chân đá."""
    rnd = random.Random(seed)
    log, plank = LOG(), PLANK()
    st = K.stone_blocks((0.32, 0.31, 0.29), name="BoardBase")
    for sx in (-1, 1):
        box(f"chân cột bảng {sx}", (sx * 1.15, 0, 0.12), (0.34, 0.34, 0.24), st, bevel=0.02)
        cyl(f"cột bảng {sx}", (sx * 1.15, 0), 0.08, 0.2, 2.75, log, n=10)
    box("ván bảng", (0, 0, 1.6), (2.2, 0.09, 1.3), plank)
    for dz in (-0.7, 0.7):
        box(f"nẹp bảng {dz}", (0, -0.05, 1.6 + dz), (2.3, 0.06, 0.09), K.DARK_WOOD())
    paper = K.simple((0.86, 0.82, 0.7), 0.9, name="NoticePaper")
    ink = K.simple((0.05, 0.04, 0.04), 0.8, name="NoticeInk")
    for k in range(rnd.randint(4, 6)):
        x, z = rnd.uniform(-0.8, 0.8), rnd.uniform(1.15, 2.05)
        w, h = rnd.uniform(0.3, 0.42), rnd.uniform(0.38, 0.5)
        box(f"giấy {k}", (x, -0.055, z), (w, 0.01, h), paper, yaw=rnd.uniform(-0.04, 0.04))
        for r in range(3):
            box(f"chữ {k}.{r}", (x - w * 0.25 + r * w * 0.25, -0.062, z), (0.035, 0.008, h * 0.7), ink)
    box("đỏ dấu", (0.6, -0.06, 2.0), (0.12, 0.01, 0.12), INK_RED())
    K.hip_roof("mái bảng", (0, 0), (0.9, 0.05), (1.65, 0.55), 3.25, 2.75, K.roof_tiles(*K.ROOF_BLUE), lift=0.12,
               fascia=K.DARK_WOOD(), ridge=A.RIDGE(), curls=True, rows=4, per_unit=5)
    K.footprint_rect(0, 0, 1.3, 0.3)


def stone_wall(name, pts, ztop, zbot, thick=0.7):
    """Tường đá kè bờ nước (hồ, suối), toạ độ thế giới: thân đá xây chạy theo đường gấp khúc pts (điểm giữa tường, cách
    nhau chừng nửa mét để uốn theo bờ cong), gờ đá phiến trên đỉnh. ztop, zbot: độ cao đỉnh và đáy tại từng điểm (đáy
    chôn dưới đất và dưới mặt nước, để mép mặt nước nằm khuất trong thân tường). Chặn đi lại theo thân tường."""
    P = [Vector((x, y, 0.0)) for x, y in pts]
    n = len(P)
    N = []
    for i in range(n):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized()
        N.append(Vector((-t.y, t.x, 0.0)))

    def band(label, half, z0s, z1s, mat):
        # mỗi điểm 4 đỉnh: chân trong, đỉnh trong, đỉnh ngoài, chân ngoài; nối thành ống chữ nhật, bịt hai đầu
        verts, faces = [], []
        for p, nn, z0, z1 in zip(P, N, z0s, z1s):
            for side, z in ((-1, z0), (-1, z1), (1, z1), (1, z0)):
                q = p + nn * (side * half)
                verts.append((q.x, q.y, z))
        for i in range(n - 1):
            a, b = 4 * i, 4 * (i + 1)
            faces += [(a + k, a + (k + 1) % 4, b + (k + 1) % 4, b + k) for k in range(4)]
        e = 4 * (n - 1)
        faces += [(0, 1, 2, 3), (e + 3, e + 2, e + 1, e)]
        add_mesh(f"{name} {label}", verts, faces, mat)

    band("thân", thick / 2, zbot, ztop, K.stone_blocks((0.36, 0.36, 0.33), name="PondKerb"))
    band("gờ", thick / 2 + 0.09, [z - 0.02 for z in ztop], [z + 0.14 for z in ztop],
         K.stone_blocks((0.47, 0.46, 0.42), name="CopingSlab"))
    h = thick / 2 + 0.1
    for i in range(n - 1):
        K.footprint_poly([(P[i].x - N[i].x * h, P[i].y - N[i].y * h), (P[i + 1].x - N[i + 1].x * h, P[i + 1].y - N[i + 1].y * h),
                          (P[i + 1].x + N[i + 1].x * h, P[i + 1].y + N[i + 1].y * h), (P[i].x + N[i].x * h, P[i].y + N[i].y * h)])


def sand_yard(name, cx, cy, w, d, zf):
    """Sân cát luyện võ (toạ độ thế giới): nền cát bám mặt đất, viền gỗ thấp."""
    ring = draped_rect(name, cx, cy, w / 2, d / 2, zf, 0.05, T.sand())
    tube(f"{name} viền", [(x, y, z + 0.03) for x, y, z in ring], 0.09, T.TIMBER(), cyclic=True)
