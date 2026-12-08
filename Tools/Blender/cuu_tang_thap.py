"""Cửu Tầng Tháp: procedural 9-storey pagoda rendered into 2D sprites for Unity.

Run headless:
  blender -b --factory-startup -P Tools/Blender/cuu_tang_thap.py -- <out_dir> [preview|final]

Append --geometry-only --hexagonal to save the six-sided Blender model for the fortress map.

Writes into <out_dir>:
  CuuTangThap3D_Color.png   lit colour sprite (transparent background)
  CuuTangThap3D_Normal.png  camera-space normal map for URP 2D lights
  CuuTangThap3D_Glow.png    windows and lanterns only, for an unlit glow layer
  CuuTangThap3D_Shadow.png  ground shadow, drawn under the tower
  CuuTangThap3D.json        pixels per unit and pivots, read by Unity (Phàm Nhân/Cảnh 3D menu)

Output goes in Assets/Art/Sect3D/CuuTangThap3D.
"""
import json
import math
import os
import struct
import sys
import zlib

import bpy
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0] if argv else "tower_out")
FINAL = (argv[1] if len(argv) > 1 else "preview") == "final"
GEOMETRY_ONLY = "--geometry-only" in argv
SIDES = 6 if "--hexagonal" in argv else 8
os.makedirs(OUT, exist_ok=True)

PPU = 128 if FINAL else 40            # sprite pixels per game unit (1 unit = 1 tile)
SAMPLES = 160 if FINAL else 24
CAM_ELEVATION = math.radians(30)      # camera looks down 30 degrees, facing north
SUN_DIR = Vector((-0.70, -0.72, 0.0)).normalized()   # towards the sun, horizontal part
SUN_ELEVATION = math.radians(58)
TAU = math.tau

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
try:
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "OPTIX"
    prefs.get_devices()
    for d in prefs.devices:
        d.use = d.type == "OPTIX"
    scene.cycles.device = "GPU"
except Exception as exc:  # fall back to CPU
    print("GPU unavailable:", exc)
scene.cycles.samples = SAMPLES
scene.cycles.use_denoising = True
scene.cycles.denoiser = "OPENIMAGEDENOISE"
scene.cycles.max_bounces = 6
scene.render.film_transparent = True
scene.cycles.filter_width = 1.2
scene.view_settings.view_transform = "AgX"
for look in ("AgX - Medium High Contrast", "Medium High Contrast", "None"):
    try:
        scene.view_settings.look = look
        break
    except TypeError:
        pass
scene.view_settings.exposure = -0.1

# ---------------------------------------------------------------- materials
REG = []


def new_mat(name):
    m = bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    return m, nt, nt.nodes, nt.links


def sock(node, name, kind=None):
    for s in node.inputs:
        if s.name == name and (kind is None or s.type == kind):
            return s
    raise KeyError(name)


def mix_rgb(nodes, links, fac, a, b):
    mx = nodes.new("ShaderNodeMix")
    mx.data_type = "RGBA"
    if isinstance(fac, (int, float)):
        mx.inputs[0].default_value = fac
    else:
        links.new(fac, mx.inputs[0])
    for value, target in ((a, sock(mx, "A", "RGBA")), (b, sock(mx, "B", "RGBA"))):
        if isinstance(value, tuple):
            target.default_value = value + (1,) if len(value) == 3 else value
        else:
            links.new(value, target)
    return [o for o in mx.outputs if o.type == "RGBA"][0]


def noise(nodes, links, vec, scale, detail=4.0, rough=0.55):
    n = nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    if vec is not None:
        links.new(vec, n.inputs["Vector"])
    return n.outputs["Fac"]


def finalize(m, nt, bsdf, normal_socket=None, glow_socket=None):
    nodes, links = nt.nodes, nt.links
    out = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
    if normal_socket is None:
        normal_socket = nodes.new("ShaderNodeNewGeometry").outputs["Normal"]
    vt = nodes.new("ShaderNodeVectorTransform")
    vt.vector_type, vt.convert_from, vt.convert_to = "NORMAL", "WORLD", "CAMERA"
    links.new(normal_socket, vt.inputs["Vector"])   # Blender 5 adds a hidden LightIndex input first
    vm = nodes.new("ShaderNodeVectorMath")
    vm.operation = "MULTIPLY_ADD"
    links.new(vt.outputs[0], vm.inputs[0])
    vm.inputs[1].default_value = (0.5, 0.5, 0.5)
    vm.inputs[2].default_value = (0.5, 0.5, 0.5)
    em = nodes.new("ShaderNodeEmission")
    links.new(vm.outputs[0], em.inputs["Color"])
    if glow_socket is None:
        glow_socket = nodes.new("ShaderNodeHoldout").outputs[0]
    REG.append({"links": links, "out": out, "color": bsdf.outputs[0], "normal": em.outputs[0], "glow": glow_socket})
    links.new(bsdf.outputs[0], out.inputs["Surface"])
    return m


def set_mode(mode):
    for r in REG:
        r["links"].new(r[mode], r["out"].inputs["Surface"])


def principled(nodes, base, rough, metal=0.0, coat=0.0):
    b = nodes.get("Principled BSDF")
    if isinstance(base, tuple):
        b.inputs["Base Color"].default_value = base + (1,)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if coat:
        b.inputs["Coat Weight"].default_value = coat
        b.inputs["Coat Roughness"].default_value = 0.15
    return b


def bump_from(nodes, links, height, strength, distance=0.02):
    bp = nodes.new("ShaderNodeBump")
    bp.inputs["Strength"].default_value = strength
    bp.inputs["Distance"].default_value = distance
    links.new(height, bp.inputs["Height"])
    return bp.outputs["Normal"]


def mat_simple(name, color, rough, metal=0.0, coat=0.0, grain=0.0, grain_scale=40.0):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, rough, metal, coat)
    nrm = None
    if grain:
        co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
        g = noise(nodes, links, co, grain_scale, 6, 0.6)
        dark = tuple(c * (1 - grain) for c in color)
        links.new(mix_rgb(nodes, links, g, dark, color), b.inputs["Base Color"])
        nrm = bump_from(nodes, links, g, 0.25, 0.01)
        links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


def mat_roof(name, dark, light):
    """Glazed tile roof: channels run down the slope (U), overlaps across (V)."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, dark, 0.32, coat=0.35)
    uv = nodes.new("ShaderNodeTexCoord").outputs["UV"]
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(uv, sep.inputs["Vector"])
    w1 = nodes.new("ShaderNodeTexWave")
    w1.wave_type, w1.bands_direction, w1.wave_profile = "BANDS", "X", "SIN"
    w1.inputs["Scale"].default_value = 0.314 / 0.16   # one tile channel every 0.16 units
    w1.inputs["Distortion"].default_value = 0.0
    links.new(uv, w1.inputs["Vector"])
    w2 = nodes.new("ShaderNodeTexWave")
    w2.wave_type, w2.bands_direction, w2.wave_profile = "BANDS", "Y", "SAW"
    w2.inputs["Scale"].default_value = 0.314 / 0.22   # tile overlap every 0.22 units
    w2.inputs["Distortion"].default_value = 0.0
    links.new(uv, w2.inputs["Vector"])
    h = nodes.new("ShaderNodeMath")
    h.operation = "MULTIPLY_ADD"
    links.new(w2.outputs["Fac"], h.inputs[0])
    h.inputs[1].default_value = 0.35
    links.new(w1.outputs["Fac"], h.inputs[2])
    var = noise(nodes, links, uv, 1.2, 3, 0.5)
    col = mix_rgb(nodes, links, w1.outputs["Fac"], dark, light)
    col = mix_rgb(nodes, links, var, tuple(c * 0.75 for c in dark), col)
    links.new(col, b.inputs["Base Color"])
    nrm = bump_from(nodes, links, h.outputs[0], 0.55, 0.035)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


def mat_emissive(name, base, glow, strength, rough=0.5, glow_strength=None):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, base, rough)
    b.inputs["Emission Color"].default_value = glow + (1,)
    b.inputs["Emission Strength"].default_value = strength
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = glow + (1,)
    em.inputs["Strength"].default_value = strength if glow_strength is None else glow_strength
    return finalize(m, nt, b, None, em.outputs[0])


def mat_lattice(name, wood, glow, strength, cells=(6, 4)):
    """Window: wooden lattice (mortar of a brick grid) over warm light."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, wood, 0.5)
    uv = nodes.new("ShaderNodeTexCoord").outputs["UV"]
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.0
    br.squash = 1.0
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = 1.0 / cells[0]
    br.inputs["Row Height"].default_value = 1.0 / cells[1]
    br.inputs["Mortar Size"].default_value = 0.022
    br.inputs["Mortar Smooth"].default_value = 0.0
    links.new(uv, br.inputs["Vector"])
    mortar = br.outputs["Fac"]
    pane = nodes.new("ShaderNodeMath")
    pane.operation = "SUBTRACT"
    pane.inputs[0].default_value = 1.0
    links.new(mortar, pane.inputs[1])
    links.new(mix_rgb(nodes, links, mortar, (0.95, 0.78, 0.48), wood), b.inputs["Base Color"])
    b.inputs["Emission Color"].default_value = glow + (1,)
    st = nodes.new("ShaderNodeMath")
    st.operation = "MULTIPLY"
    links.new(pane.outputs[0], st.inputs[0])
    st.inputs[1].default_value = strength
    links.new(st.outputs[0], b.inputs["Emission Strength"])
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = glow + (1,)
    em.inputs["Strength"].default_value = strength
    hold = nodes.new("ShaderNodeHoldout")
    mixs = nodes.new("ShaderNodeMixShader")
    links.new(mortar, mixs.inputs[0])
    links.new(em.outputs[0], mixs.inputs[1])
    links.new(hold.outputs[0], mixs.inputs[2])
    nrm = bump_from(nodes, links, mortar, 0.4, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm, mixs.outputs[0])


def mat_paving(name, slab=(0.62, 0.42)):
    """Worn stone slabs for the tower platform (object space)."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, (0.36, 0.35, 0.33), 0.8)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.5
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = slab[0]
    br.inputs["Row Height"].default_value = slab[1]
    br.inputs["Mortar Size"].default_value = 0.012
    br.inputs["Mortar Smooth"].default_value = 0.3
    br.inputs["Bias"].default_value = 0.0
    br.inputs["Color1"].default_value = (0.37, 0.36, 0.34, 1)
    br.inputs["Color2"].default_value = (0.30, 0.30, 0.28, 1)
    br.inputs["Mortar"].default_value = (0.15, 0.15, 0.13, 1)
    links.new(co, br.inputs["Vector"])
    stain = noise(nodes, links, co, 3.0, 6, 0.6)
    col = mix_rgb(nodes, links, stain, (0.24, 0.24, 0.22), br.outputs["Color"])
    links.new(col, b.inputs["Base Color"])
    neg = nodes.new("ShaderNodeMath")
    neg.operation = "SUBTRACT"
    neg.inputs[0].default_value = 1.0
    links.new(br.outputs["Fac"], neg.inputs[1])
    nrm = bump_from(nodes, links, neg.outputs[0], 0.35, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


def mat_ground(name):
    """Stone-paved plaza with a grass margin (object space, 1 unit = 1 tile)."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, (0.4, 0.4, 0.38), 0.85)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(co, sep.inputs["Vector"])
    # plaza mask: |x| < 17, |y| < 9 with a ragged edge
    def band(axis, half):
        a = nodes.new("ShaderNodeMath")
        a.operation = "ABSOLUTE"
        links.new(sep.outputs[axis], a.inputs[0])
        lt = nodes.new("ShaderNodeMath")
        lt.operation = "LESS_THAN"
        links.new(a.outputs[0], lt.inputs[0])
        lt.inputs[1].default_value = half
        return lt.outputs[0]
    mk = nodes.new("ShaderNodeMath")
    mk.operation = "MULTIPLY"
    links.new(band("X", 17.0), mk.inputs[0])
    links.new(band("Y", 9.0), mk.inputs[1])
    # paving slabs
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.5
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = 1.6
    br.inputs["Row Height"].default_value = 0.8
    br.inputs["Mortar Size"].default_value = 0.025
    br.inputs["Mortar Smooth"].default_value = 0.4
    br.inputs["Bias"].default_value = 0.0
    br.inputs["Color1"].default_value = (0.40, 0.39, 0.36, 1)
    br.inputs["Color2"].default_value = (0.33, 0.33, 0.30, 1)
    br.inputs["Mortar"].default_value = (0.2, 0.21, 0.18, 1)
    links.new(co, br.inputs["Vector"])
    stain = noise(nodes, links, co, 0.9, 5, 0.6)
    stone = mix_rgb(nodes, links, stain, (0.27, 0.27, 0.24), br.outputs["Color"])
    moss = noise(nodes, links, co, 2.5, 6, 0.65)
    mossy = nodes.new("ShaderNodeMath")
    mossy.operation = "GREATER_THAN"
    links.new(moss, mossy.inputs[0])
    mossy.inputs[1].default_value = 0.62
    stone = mix_rgb(nodes, links, mossy.outputs[0], stone, (0.22, 0.3, 0.12))
    # grass
    g1 = noise(nodes, links, co, 0.6, 4, 0.6)
    g2 = noise(nodes, links, co, 18.0, 8, 0.75)
    grass = mix_rgb(nodes, links, g1, (0.12, 0.2, 0.06), (0.27, 0.36, 0.1))
    grass = mix_rgb(nodes, links, g2, tuple(c * 0.7 for c in (0.12, 0.2, 0.06)), grass)
    links.new(mix_rgb(nodes, links, mk.outputs[0], grass, stone), b.inputs["Base Color"])
    hgt = nodes.new("ShaderNodeMath")
    hgt.operation = "MULTIPLY_ADD"
    links.new(mk.outputs[0], hgt.inputs[0])
    links.new(br.outputs["Fac"], hgt.inputs[1])
    links.new(g2, hgt.inputs[2])
    neg = nodes.new("ShaderNodeMath")
    neg.operation = "SUBTRACT"
    neg.inputs[0].default_value = 1.0
    links.new(hgt.outputs[0], neg.inputs[1])
    nrm = bump_from(nodes, links, neg.outputs[0], 0.35, 0.02)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


M = {
    "roof": mat_roof("RoofTiles", (0.028, 0.045, 0.085), (0.11, 0.15, 0.22)),
    "jade": mat_simple("JadeTrim", (0.22, 0.42, 0.36), 0.3, coat=0.4, grain=0.15),
    "lacquer": mat_simple("RedLacquer", (0.40, 0.045, 0.03), 0.42, coat=0.2, grain=0.12, grain_scale=60),
    "wood_dark": mat_simple("DarkWood", (0.12, 0.03, 0.02), 0.55, grain=0.2),
    "gold": mat_simple("Gold", (0.83, 0.58, 0.2), 0.32, metal=1.0, grain=0.08),
    "plaster": mat_simple("Plaster", (0.74, 0.77, 0.71), 0.85, grain=0.08, grain_scale=12),
    "stone": mat_simple("Stone", (0.27, 0.27, 0.25), 0.8, grain=0.3, grain_scale=6),
    "stone_light": mat_simple("StoneLight", (0.37, 0.36, 0.34), 0.75, grain=0.25, grain_scale=9),
    "paving": mat_paving("Paving"),
    "window": mat_lattice("Window", (0.32, 0.05, 0.03), (1.0, 0.6, 0.24), 3.0),
    "door": mat_simple("DoorLacquer", (0.26, 0.028, 0.018), 0.45, coat=0.3, grain=0.18, grain_scale=25),
    "lantern": mat_emissive("Lantern", (0.5, 0.025, 0.015), (1.0, 0.18, 0.04), 0.3, rough=0.35, glow_strength=2.2),
    "ground": mat_ground("Courtyard"),
}

# ---------------------------------------------------------------- geometry
TOWER = []
FACE0 = -math.pi / 2          # first face points south (-Y), towards the camera
SEG = math.tau / SIDES


def add_mesh(name, verts, faces, mat, smooth=False, uvs=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    if uvs is not None:
        layer = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li, vi in zip(poly.loop_indices, poly.vertices):
                layer.data[li].uv = uvs[vi]
    for p in me.polygons:
        p.use_smooth = smooth
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    TOWER.append(ob)
    return ob


def corner_angle(k):
    return FACE0 + SEG / 2 + k * SEG


def face_angle(k):
    return FACE0 + k * SEG


def oct_point(apothem, k, z):
    r = apothem / math.cos(SEG / 2)
    a = corner_angle(k)
    return (r * math.cos(a), r * math.sin(a), z)


def prism(name, apothem, z0, z1, mat, top=True):
    verts = [oct_point(apothem, k, z) for z in (z0, z1) for k in range(SIDES)]
    faces = [(k, (k + 1) % SIDES, SIDES + (k + 1) % SIDES, SIDES + k) for k in range(SIDES)]
    faces.append(tuple(range(SIDES - 1, -1, -1)))
    if top:
        faces.append(tuple(range(SIDES, 2 * SIDES)))
    return add_mesh(name, verts, faces, mat)


def box(name, center, size, mat, yaw=0.0):
    cx, cy, cz = center
    sx, sy, sz = (s / 2 for s in size)
    c, s = math.cos(yaw), math.sin(yaw)
    pts = []
    for dz in (-sz, sz):
        for dx, dy in ((-sx, -sy), (sx, -sy), (sx, sy), (-sx, sy)):
            pts.append((cx + dx * c - dy * s, cy + dx * s + dy * c, cz + dz))
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return add_mesh(name, pts, faces, mat)


def cylinder(name, center, radius, z0, z1, mat, n=12):
    cx, cy = center
    verts = [(cx + radius * math.cos(TAU * i / n), cy + radius * math.sin(TAU * i / n), z) for z in (z0, z1) for i in range(n)]
    faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    faces += [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
    return add_mesh(name, verts, faces, mat, smooth=True)


def sphere(name, center, radius, mat, squash=1.0, rings=8, segs=14):
    cx, cy, cz = center
    verts = [(cx, cy, cz - radius * squash)]
    for r in range(1, rings):
        t = math.pi * r / rings
        for s in range(segs):
            a = TAU * s / segs
            verts.append((cx + radius * math.sin(t) * math.cos(a), cy + radius * math.sin(t) * math.sin(a), cz - radius * squash * math.cos(t)))
    verts.append((cx, cy, cz + radius * squash))
    faces = [(0, 1 + (s + 1) % segs, 1 + s) for s in range(segs)]
    for r in range(rings - 2):
        b0 = 1 + r * segs
        for s in range(segs):
            faces.append((b0 + s, b0 + (s + 1) % segs, b0 + segs + (s + 1) % segs, b0 + segs + s))
    top = len(verts) - 1
    b0 = 1 + (rings - 2) * segs
    faces += [(b0 + s, b0 + (s + 1) % segs, top) for s in range(segs)]
    return add_mesh(name, verts, faces, mat, smooth=True)


def face_panel(name, apothem, k, zc, width, height, mat, out=0.006, uv=True, shift=0.0):
    a = face_angle(k)
    nx, ny = math.cos(a), math.sin(a)
    tx, ty = -ny, nx
    cx, cy = nx * (apothem + out) + tx * shift, ny * (apothem + out) + ty * shift
    hw, hh = width / 2, height / 2
    verts = [(cx - tx * hw, cy - ty * hw, zc - hh), (cx + tx * hw, cy + ty * hw, zc - hh),
             (cx + tx * hw, cy + ty * hw, zc + hh), (cx - tx * hw, cy - ty * hw, zc + hh)]
    uvs = [(0, 0), (1, 0), (1, 1), (0, 1)] if uv else None
    return add_mesh(name, verts, [(0, 1, 2, 3)], mat, uvs=uvs)


def tube(name, points, radius, mat, cyclic=False):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = radius
    cu.bevel_resolution = 2
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(points) - 1)
    for p, co in zip(sp.points, points):
        p.co = (co[0], co[1], co[2], 1)
    sp.use_cyclic_u = cyclic
    cu.materials.append(mat)
    ob = bpy.data.objects.new(name, cu)
    scene.collection.objects.link(ob)
    TOWER.append(ob)
    return ob


def roof(name, a_in, z_in, a_out, z_eave, lift, flare, steep=2.0):
    """Octagonal roof skirt with a concave slope and upturned corners."""
    per_side, rings = 18, 12
    n = SIDES * per_side

    def surface(phi, u):
        d = (phi - FACE0 + SEG / 2) % SEG - SEG / 2
        corner = (abs(d) / (SEG / 2)) ** 2
        r_in = a_in / math.cos(d)
        r_out = a_out / math.cos(d) * (1 + flare * corner)
        r = r_in + (r_out - r_in) * u
        z = z_in + (z_eave - z_in) * (1 - (1 - u) ** steep) + lift * (u ** 3) * corner ** 1.5
        return r * math.cos(phi), r * math.sin(phi), z

    verts, uvs = [], []
    for j in range(rings + 1):
        u = j / rings
        for i in range(n):
            phi = FACE0 + math.pi + TAU * i / n          # UV seam at the back, out of sight
            x, y, z = surface(phi, u)
            verts.append((x, y, z))
            radius = a_in + (a_out - a_in) * u
            uvs.append((phi * radius, u * (a_out - a_in)))   # world units
    faces = []
    for j in range(rings):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    ob = add_mesh(name, verts, faces, M["roof"], smooth=True, uvs=uvs)
    sol = ob.modifiers.new("thickness", "SOLIDIFY")
    sol.thickness = 0.07
    sol.offset = -1
    # red fascia along the eave and jade hip ridges with curled tips
    edge = [surface(FACE0 + TAU * i / n, 1.0) for i in range(n)]
    tube(name + " fascia", [(x, y, z - 0.07) for x, y, z in edge], 0.045, M["lacquer"], cyclic=True)
    tips = []
    for k in range(SIDES):
        phi = corner_angle(k)
        pts = [surface(phi, t / 10) for t in range(11)]
        pts = [(x, y, z + 0.045) for x, y, z in pts]
        tube(f"{name} ridge {k}", pts, 0.035, M["jade"])
        x, y, z = pts[-1]
        ux, uy = math.cos(phi), math.sin(phi)
        curl = [(x + ux * 0.035 * t, y + uy * 0.035 * t, z + 0.025 * t * t) for t in range(4)]
        tube(f"{name} curl {k}", curl, 0.03, M["jade"])
        tips.append(pts[-1])
        # wind bell under the corner
        bx, by = x - ux * 0.05, y - uy * 0.05
        tube(f"{name} bell cord {k}", [(bx, by, z - 0.08), (bx, by, z - 0.2)], 0.008, M["gold"])
        sphere(f"{name} bell {k}", (bx, by, z - 0.26), 0.06, M["gold"], squash=1.3)
    return surface


def brackets(name, apothem, z, per_side, depth=0.12):
    for k in range(SIDES):
        a = face_angle(k)
        nx, ny = math.cos(a), math.sin(a)
        tx, ty = -ny, nx
        side = 2 * apothem * math.tan(SEG / 2)
        for i in range(per_side):
            t = (i + 0.5) / per_side - 0.5
            cx, cy = nx * (apothem + depth / 2) + tx * t * side * 0.9, ny * (apothem + depth / 2) + ty * t * side * 0.9
            box(f"{name} {k}.{i}", (cx, cy, z), (0.09, depth, 0.07), M["gold"] if i % 2 else M["lacquer"], yaw=a - math.pi / 2)
            box(f"{name} cap {k}.{i}", (cx + nx * 0.03, cy + ny * 0.03, z + 0.07), (0.13, depth * 0.8, 0.05), M["lacquer"], yaw=a - math.pi / 2)


def railing(name, apothem, z, height, mat_post, mat_rail, per_side=3, gap_front=0.0, post=0.07):
    """Posts and two rails around an octagon; optional opening on the front face."""
    side = 2 * apothem * math.tan(SEG / 2)
    rails = []
    for k in range(SIDES):
        a = face_angle(k)
        nx, ny = math.cos(a), math.sin(a)
        tx, ty = -ny, nx
        for i in range(per_side + 1):
            t = i / per_side - 0.5
            if k == 0 and gap_front and abs(t * side) < gap_front / 2:
                continue
            cx, cy = nx * apothem + tx * t * side, ny * apothem + ty * t * side
            box(f"{name} post {k}.{i}", (cx, cy, z + height / 2), (post, post, height), mat_post, yaw=a)
            box(f"{name} cap {k}.{i}", (cx, cy, z + height + 0.025), (post * 1.4, post * 1.4, 0.05), mat_post, yaw=a)
        for level in (0.35, 0.85):
            pts = []
            for i in range(9):
                t = i / 8 - 0.5
                if k == 0 and gap_front and abs(t * side) < gap_front / 2 + 0.05:
                    if pts:
                        rails.append(pts)
                    pts = []
                    continue
                pts.append((nx * apothem + tx * t * side, ny * apothem + ty * t * side, z + height * level))
            if pts:
                rails.append(pts)
    for i, pts in enumerate(rails):
        if len(pts) > 1:
            tube(f"{name} rail {i}", pts, 0.018 if height < 0.3 else 0.03, mat_rail)


# ---- platform and stairs
PLAT_A, PLAT_H = 3.0, 0.45
prism("platform", PLAT_A, 0.0, PLAT_H - 0.06, M["stone"])
prism("platform top", PLAT_A + 0.06, PLAT_H - 0.06, PLAT_H, M["paving"])
prism("plinth", PLAT_A + 0.14, 0.0, 0.08, M["stone"])
railing("balustrade", PLAT_A - 0.08, PLAT_H, 0.36, M["stone_light"], M["stone_light"], per_side=3, gap_front=1.7, post=0.1)
for s in range(3):
    depth = 0.26
    y = -(PLAT_A + 0.06) - depth * (s + 0.5)
    h = PLAT_H * (3 - s) / 3
    box(f"step {s}", (0, y + depth * s * 0.0, h / 2), (1.6, depth, h), M["stone_light"])
for side in (-1, 1):
    box(f"stair cheek {side}", (side * 0.88, -(PLAT_A + 0.45), PLAT_H * 0.45), (0.16, 0.9, PLAT_H * 0.9), M["stone"])

# ---- storeys
TIERS = 9
z = PLAT_H
apo = [1.8 * (1 - 0.065 * i) for i in range(TIERS)]
for i in range(TIERS):
    a = apo[i]
    h = 1.35 if i == 0 else 1.0 * (1 - 0.035 * (i - 1))
    z0, z1 = z, z + h
    side = 2 * a * math.tan(SEG / 2)
    prism(f"storey {i} wall", a - 0.04, z0, z1, M["plaster"], top=False)
    prism(f"storey {i} sill", a + 0.02, z0, z0 + 0.08, M["lacquer"], top=False)
    prism(f"storey {i} beam", a + 0.03, z1 - 0.12, z1, M["lacquer"], top=False)
    prism(f"storey {i} trim", a + 0.035, z1 - 0.15, z1 - 0.12, M["gold"], top=False)
    for k in range(SIDES):
        cx, cy, _ = oct_point(a, k, 0)
        cylinder(f"storey {i} column {k}", (cx, cy), 0.07 if i else 0.09, z0, z1 - 0.1, M["lacquer"])
        if i == 0:
            cylinder(f"column base {k}", (cx, cy), 0.13, z0, z0 + 0.1, M["stone_light"])
    win_h = h * (0.42 if i == 0 else 0.52)
    for k in range(SIDES):
        if i == 0 and k == 0:
            # front door: closed lacquered double door with gold studs and rings
            face_panel("door frame", a - 0.04, 0, z0 + 0.58, 0.86, 1.12, M["wood_dark"], out=0.004, uv=False)
            face_panel("door leaves", a - 0.04, 0, z0 + 0.55, 0.7, 1.02, M["door"], out=0.014, uv=False)
            face_panel("door seam", a - 0.04, 0, z0 + 0.55, 0.012, 1.02, M["wood_dark"], out=0.016, uv=False)
            face_panel("door lintel", a - 0.04, 0, z0 + 1.1, 0.9, 0.07, M["gold"], out=0.012, uv=False)
            face_panel("door threshold", a - 0.04, 0, z0 + 0.06, 0.86, 0.06, M["stone_light"], out=0.03, uv=False)
            yf = -(a - 0.04 + 0.02)
            for sgn in (-1, 1):
                for r in range(5):
                    for c in range(3):
                        sphere(f"door stud {sgn} {r} {c}", (sgn * (0.075 + 0.095 * c), yf, z0 + 0.19 + 0.18 * r), 0.018,
                               M["gold"], rings=5, segs=8)
                ring = [(sgn * 0.035 + 0.032 * math.sin(TAU * t / 12), yf - 0.012, z0 + 0.52 - 0.032 * math.cos(TAU * t / 12))
                        for t in range(12)]
                tube(f"door ring {sgn}", ring, 0.007, M["gold"], cyclic=True)
                sphere(f"door ring boss {sgn}", (sgn * 0.035, yf, z0 + 0.555), 0.026, M["gold"], squash=0.6, rings=5, segs=10)
            continue
        if i == 0 and k in (2, SIDES - 2):
            face_panel(f"roundel {k}", a - 0.04, k, z0 + 0.62, 0.42, 0.42, M["window"], out=0.006)
            continue
        width = side * (0.42 if i == 0 else 0.5)
        face_panel(f"storey {i} window {k}", a - 0.04, k, z0 + h * 0.5, width, win_h, M["window"], out=0.006)
        face_panel(f"storey {i} window frame {k}", a - 0.04, k, z0 + h * 0.5, width + 0.06, win_h + 0.06, M["wood_dark"], out=0.003, uv=False)
    brackets(f"storey {i} brackets", a, z1 + 0.03, 4 if i < 3 else 3)
    prism(f"storey {i} frieze", a - 0.02, z1, z1 + 0.16, M["lacquer"], top=False)
    last = i == TIERS - 1
    a_next = 0.07 if last else apo[i + 1]
    rise = 0.95 if last else 0.26
    overhang = 0.45 + 0.2 * (a / 1.8)
    z_in = z1 + rise
    roof(f"roof {i}", a_next, z_in, a + overhang, z1 + 0.02, lift=0.26 if i == 0 else 0.22, flare=0.06,
         steep=1.6 if last else 2.2)
    if not last:
        railing(f"balcony {i + 1}", apo[i + 1] + 0.16, z_in - 0.02, 0.2, M["lacquer"], M["lacquer"], per_side=2, post=0.04)
        prism(f"balcony floor {i + 1}", apo[i + 1] + 0.2, z_in - 0.06, z_in - 0.01, M["wood_dark"])
    z = z_in - 0.02
    if i == 0:
        for sgn in (-1, 1):
            # hanging lanterns at the front corners of the first storey
            cx, cy, _ = oct_point(a + overhang * 0.55, 0 if sgn > 0 else SIDES - 1, 0)
            tube(f"lantern cord {sgn}", [(cx, cy, z1 + 0.05), (cx, cy, z1 - 0.18)], 0.01, M["gold"])
            sphere(f"lantern {sgn}", (cx, cy, z1 - 0.34), 0.13, M["lantern"], squash=1.25)
            cylinder(f"lantern cap {sgn}", (cx, cy), 0.08, z1 - 0.2, z1 - 0.16, M["gold"])
            cylinder(f"lantern foot {sgn}", (cx, cy), 0.07, z1 - 0.52, z1 - 0.48, M["gold"])

# ---- spire
top = z + 0.02
cylinder("spire base", (0, 0), 0.2, top - 0.05, top + 0.18, M["gold"], n=8)
sphere("spire bowl", (0, 0, top + 0.32), 0.2, M["gold"], squash=0.7)
for r in range(6):
    zz = top + 0.5 + r * 0.13
    cylinder(f"spire ring {r}", (0, 0), 0.16 - r * 0.015, zz, zz + 0.05, M["gold"], n=16)
cylinder("spire mast", (0, 0), 0.035, top + 0.3, top + 1.55, M["gold"], n=8)
sphere("spire pearl", (0, 0, top + 1.42), 0.12, M["jade"])
sphere("spire tip", (0, 0, top + 1.62), 0.06, M["gold"], squash=1.6)
TOWER_TOP = top + 1.7
print("tower height", round(TOWER_TOP, 2))
if GEOMETRY_ONLY:
    scene["tower_sides"] = SIDES
    scene["tower_storeys"] = TIERS
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "CuuTangThapGeometry.blend"))
    sys.exit(0)

# ---------------------------------------------------------------- ground, light, camera
gme = bpy.data.meshes.new("ground")
GS = 60
gme.from_pydata([(-GS, -GS, 0), (GS, -GS, 0), (GS, GS, 0), (-GS, GS, 0)], [], [(0, 1, 2, 3)])
gme.materials.append(M["ground"])
ground = bpy.data.objects.new("ground", gme)
scene.collection.objects.link(ground)

world = bpy.data.worlds.new("sky")
scene.world = world
try:
    world.use_nodes = True
except Exception:
    pass
bg = world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value = (0.52, 0.64, 0.82, 1)
bg.inputs["Strength"].default_value = 0.6

sun_vec = Vector((SUN_DIR.x * math.cos(SUN_ELEVATION), SUN_DIR.y * math.cos(SUN_ELEVATION), math.sin(SUN_ELEVATION)))
sun_data = bpy.data.lights.new("sun", "SUN")
sun_data.energy = 3.3
sun_data.color = (1.0, 0.93, 0.82)
sun_data.angle = math.radians(2.5)
sun = bpy.data.objects.new("sun", sun_data)
scene.collection.objects.link(sun)
sun.rotation_euler = (-sun_vec).to_track_quat("-Z", "Y").to_euler()
LIGHT_TRAVEL = -sun_vec

cam_data = bpy.data.cameras.new("cam")
cam_data.type = "ORTHO"
cam_data.sensor_fit = "HORIZONTAL"
cam = bpy.data.objects.new("cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam


def aim(target, width, height, elevation):
    forward = Vector((0, math.cos(elevation), -math.sin(elevation)))
    cam.location = Vector(target) - forward * 60
    cam.rotation_euler = (math.pi / 2 - elevation, 0, 0)
    cam_data.ortho_scale = width
    cam_data.clip_end = 200
    scene.render.resolution_x = int(round(width * PPU_NOW[0]))
    scene.render.resolution_y = int(round(height * PPU_NOW[0]))
    scene.render.resolution_percentage = 100


PPU_NOW = [PPU]
FRAME_W, FRAME_H = 24.0, 16.0
FRAME_TARGET = (3.0, 0.0, 6.0)
aim(FRAME_TARGET, FRAME_W, FRAME_H, CAM_ELEVATION)
bpy.context.view_layer.update()


def corners(objs):
    deps = bpy.context.evaluated_depsgraph_get()
    pts = []
    for ob in objs:
        ev = ob.evaluated_get(deps)
        pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
    return pts


def pixel_box(points, margin_px=6):
    rx, ry = scene.render.resolution_x, scene.render.resolution_y
    xs, ys = [], []
    for p in points:
        v = world_to_camera_view(scene, cam, p)
        xs.append(v.x * rx)
        ys.append(v.y * ry)
    x0 = max(0, math.floor(min(xs)) - margin_px)
    y0 = max(0, math.floor(min(ys)) - margin_px)
    x1 = min(rx, math.ceil(max(xs)) + margin_px)
    y1 = min(ry, math.ceil(max(ys)) + margin_px)
    return x0, y0, x1, y1


def set_border(box_px):
    rx, ry = scene.render.resolution_x, scene.render.resolution_y
    x0, y0, x1, y1 = box_px
    r = scene.render
    r.use_border = True
    r.use_crop_to_border = True
    r.border_min_x, r.border_max_x = x0 / rx, x1 / rx
    r.border_min_y, r.border_max_y = y0 / ry, y1 / ry


def pivot_for(box_px):
    rx, ry = scene.render.resolution_x, scene.render.resolution_y
    v = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
    x0, y0, x1, y1 = box_px
    return ((v.x * rx - x0) / (x1 - x0), (v.y * ry - y0) / (y1 - y0))


def render(path, fmt="PNG"):
    s = scene.render.image_settings
    s.file_format = fmt
    if fmt == "PNG":
        s.color_mode, s.color_depth, s.compression = "RGBA", "8", 90
    else:
        s.color_mode, s.color_depth = "RGBA", "32"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def write_png(path, rgba):
    """rgba: float array (h, w, 4) in 0..1, top row first."""
    h, w, _ = rgba.shape
    data = (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(h))

    def chunk(tag, payload):
        return struct.pack(">I", len(payload)) + tag + payload + struct.pack(">I", zlib.crc32(tag + payload) & 0xFFFFFFFF)

    with open(path, "wb") as fh:
        fh.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                 + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def exr_to_normal_png(exr, png):
    img = bpy.data.images.load(exr)
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)[::-1]
    a = px[..., 3:4]
    rgb = np.where(a > 1e-4, px[..., :3] / np.maximum(a, 1e-4), 0.5)
    n = rgb * 2 - 1
    n[..., 2] *= -1          # Cycles camera space looks along +Z; Unity wants +Z towards the viewer
    n[..., 2] = np.where(a[..., 0] > 1e-4, n[..., 2], 1.0)
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
    out = np.concatenate([n * 0.5 + 0.5, np.ones_like(a)], axis=2)
    write_png(png, out)
    bpy.data.images.remove(img)
    return w, h


def visible(objs, camera=True):
    for ob in objs:
        ob.visible_camera = camera


meta = {"ppu": PPU, "cameraElevationDeg": math.degrees(CAM_ELEVATION), "sprites": {}}

tower_box = pixel_box(corners(TOWER))
# shadow footprint: every tower corner pushed along the light onto the ground
shadow_pts = []
for p in corners(TOWER):
    t = p.z / -LIGHT_TRAVEL.z
    shadow_pts.append(Vector((p.x + LIGHT_TRAVEL.x * t, p.y + LIGHT_TRAVEL.y * t, 0)))
    shadow_pts.append(Vector((p.x, p.y, 0)))
shadow_box = pixel_box(shadow_pts, 24)

# 1. colour: tower lit by sun and sky, ground invisible but still bouncing light
set_mode("color")
visible(TOWER, True)
ground.visible_camera = False
ground.is_shadow_catcher = False
set_border(tower_box)
render(os.path.join(OUT, "CuuTangThap3D_Color.png"))
meta["sprites"]["Color"] = {"box": tower_box, "pivot": pivot_for(tower_box)}

# 2. shadow only: tower hidden from the camera, ground catches its shadow
ground.visible_camera = True
ground.is_shadow_catcher = True
visible(TOWER, False)
set_border(shadow_box)
render(os.path.join(OUT, "CuuTangThap3D_Shadow.png"))
meta["sprites"]["Shadow"] = {"box": shadow_box, "pivot": pivot_for(shadow_box)}
ground.is_shadow_catcher = False
ground.visible_camera = False
visible(TOWER, True)

# 3. normals and glow: emission only, no denoising
scene.cycles.use_denoising = False
scene.cycles.samples = 16 if FINAL else 4
set_border(tower_box)
set_mode("normal")
exr = os.path.join(OUT, "_normal.exr")
render(exr, "OPEN_EXR")
exr_to_normal_png(exr, os.path.join(OUT, "CuuTangThap3D_Normal.png"))
os.remove(exr) if FINAL else None
meta["sprites"]["Normal"] = meta["sprites"]["Color"]
set_mode("glow")
scene.cycles.samples = 32 if FINAL else 8
render(os.path.join(OUT, "CuuTangThap3D_Glow.png"))
meta["sprites"]["Glow"] = meta["sprites"]["Color"]
set_mode("color")

for key, sp in meta["sprites"].items():
    x0, y0, x1, y1 = sp["box"]
    sp["size"] = [x1 - x0, y1 - y0]
with open(os.path.join(OUT, "CuuTangThap3D.json"), "w", encoding="utf-8") as fh:
    json.dump(meta, fh, indent=2)
print("DONE", json.dumps(meta))
