"""Shared kit for rendering the sect's scenery into 2D sprites for Unity.

Same camera (orthographic, looking north, 30 degrees down), sun, colour management and passes as the
Cửu Tầng Tháp (cuu_tang_thap.py), so every asset matches the tower:
  <Name>_Color.png   lit colour sprite (transparent background)
  <Name>_Normal.png  camera-space normal map for URP 2D lights
  <Name>_Glow.png    windows, lanterns and fire only (unlit glow layer), when the asset has any
  <Name>_Shadow.png  ground shadow, drawn under everything
  <Name>.json        pixels per unit, pivots, footprint (collider) and night lights, read by Unity

World units are game units (1 = one tile). The asset stands on z = 0 with its footprint centred on the
origin; the origin becomes the sprite pivot, i.e. the point Unity depth-sorts by.
"""
import json
import math
import os
import random
import struct
import zlib

import bmesh
import bpy
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector, noise

CAM_ELEVATION = math.radians(30)
SIN_E, COS_E = math.sin(CAM_ELEVATION), math.cos(CAM_ELEVATION)
SUN_DIR = Vector((-0.70, -0.72, 0.0)).normalized()   # towards the sun, horizontal part
SUN_ELEVATION = math.radians(58)
TAU = math.tau


class _State:
    final = False
    ppu = 40
    samples = 24
    objs = []
    reg = []
    mats = {}
    footprint = []
    walk_block = []
    walk_floor = []
    lights = []
    glow = False


S = _State()
scene = None


# ---------------------------------------------------------------- scene

def begin(final):
    """Fresh empty scene with the render settings of the tower."""
    global scene
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    S.final = final
    S.ppu = 128 if final else 48
    S.samples = 64 if final else 20
    S.objs, S.reg, S.mats, S.footprint, S.lights, S.glow = [], [], {}, [], [], False
    S.walk_block, S.walk_floor = [], []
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
    scene.cycles.samples = S.samples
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
    return scene


# ---------------------------------------------------------------- material plumbing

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


def math_node(nodes, links, op, a, b=None):
    n = nodes.new("ShaderNodeMath")
    n.operation = op
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            n.inputs[i].default_value = v
        else:
            links.new(v, n.inputs[i])
    return n.outputs[0]


def noise_tex(nodes, links, vec, scale, detail=4.0, rough=0.55):
    n = nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    if vec is not None:
        links.new(vec, n.inputs["Vector"])
    return n.outputs["Fac"]


def voronoi(nodes, links, vec, scale, feature="F1", out="Distance"):
    n = nodes.new("ShaderNodeTexVoronoi")
    n.feature = feature
    n.inputs["Scale"].default_value = scale
    if vec is not None:
        links.new(vec, n.inputs["Vector"])
    return n.outputs[out]


def ramp(nodes, links, fac, lo, hi):
    """Smooth 0..1 between lo and hi."""
    n = nodes.new("ShaderNodeMapRange")
    n.inputs["From Min"].default_value = lo
    n.inputs["From Max"].default_value = hi
    n.interpolation_type = "SMOOTHSTEP"
    links.new(fac, n.inputs["Value"])
    return n.outputs["Result"]


def finalize(m, nt, bsdf, normal_socket=None, glow_socket=None):
    """Register the colour / normal / glow outputs of a material for the three render passes."""
    nodes, links = nt.nodes, nt.links
    out = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
    if normal_socket is None:
        normal_socket = nodes.new("ShaderNodeNewGeometry").outputs["Normal"]
    vt = nodes.new("ShaderNodeVectorTransform")
    vt.vector_type, vt.convert_from, vt.convert_to = "NORMAL", "WORLD", "CAMERA"
    links.new(normal_socket, vt.inputs["Vector"])
    vm = nodes.new("ShaderNodeVectorMath")
    vm.operation = "MULTIPLY_ADD"
    links.new(vt.outputs[0], vm.inputs[0])
    vm.inputs[1].default_value = (0.5, 0.5, 0.5)
    vm.inputs[2].default_value = (0.5, 0.5, 0.5)
    em = nodes.new("ShaderNodeEmission")
    links.new(vm.outputs[0], em.inputs["Color"])
    if glow_socket is None:
        glow_socket = nodes.new("ShaderNodeHoldout").outputs[0]
    else:
        S.glow = True
    S.reg.append({"links": links, "out": out, "color": bsdf.outputs[0], "normal": em.outputs[0], "glow": glow_socket})
    links.new(bsdf.outputs[0], out.inputs["Surface"])
    return m


def set_mode(mode):
    for r in S.reg:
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


def bump_from(nodes, links, height, strength, distance=0.02, normal=None):
    bp = nodes.new("ShaderNodeBump")
    bp.inputs["Strength"].default_value = strength
    bp.inputs["Distance"].default_value = distance
    links.new(height, bp.inputs["Height"])
    if normal is not None:
        links.new(normal, bp.inputs["Normal"])
    return bp.outputs["Normal"]


def cached(fn):
    """Materials are built once per asset and looked up by their arguments."""
    def wrap(*args, **kw):
        key = (fn.__name__, args, tuple(sorted(kw.items())))
        if key not in S.mats:
            S.mats[key] = fn(*args, **kw)
        return S.mats[key]
    return wrap


# ---------------------------------------------------------------- materials

@cached
def simple(color, rough=0.6, metal=0.0, coat=0.0, grain=0.0, grain_scale=40.0, name="Simple"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, rough, metal, coat)
    nrm = None
    if grain:
        co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
        g = noise_tex(nodes, links, co, grain_scale, 6, 0.6)
        dark = tuple(c * (1 - grain) for c in color)
        links.new(mix_rgb(nodes, links, g, dark, color), b.inputs["Base Color"])
        nrm = bump_from(nodes, links, g, 0.25, 0.01)
        links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def roof_tiles(dark, light, name="RoofTiles"):
    """Glazed tile roof: channels run down the slope (U), overlaps across (V). UVs in world units."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, dark, 0.38, coat=0.2)
    uv = nodes.new("ShaderNodeTexCoord").outputs["UV"]
    w1 = nodes.new("ShaderNodeTexWave")
    w1.wave_type, w1.bands_direction, w1.wave_profile = "BANDS", "X", "SIN"
    w1.inputs["Scale"].default_value = 0.314 / 0.15
    w1.inputs["Distortion"].default_value = 0.0
    links.new(uv, w1.inputs["Vector"])
    w2 = nodes.new("ShaderNodeTexWave")
    w2.wave_type, w2.bands_direction, w2.wave_profile = "BANDS", "Y", "SAW"
    w2.inputs["Scale"].default_value = 0.314 / 0.2
    w2.inputs["Distortion"].default_value = 0.0
    links.new(uv, w2.inputs["Vector"])
    h = nodes.new("ShaderNodeMath")
    h.operation = "MULTIPLY_ADD"
    links.new(w2.outputs["Fac"], h.inputs[0])
    h.inputs[1].default_value = 0.35
    links.new(w1.outputs["Fac"], h.inputs[2])
    var = noise_tex(nodes, links, uv, 1.2, 3, 0.5)
    col = mix_rgb(nodes, links, w1.outputs["Fac"], dark, light)
    col = mix_rgb(nodes, links, var, tuple(c * 0.75 for c in dark), col)
    links.new(col, b.inputs["Base Color"])
    nrm = bump_from(nodes, links, h.outputs[0], 0.55, 0.03)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def emissive(base, glow, strength, rough=0.5, glow_strength=None, name="Emissive"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, base, rough)
    b.inputs["Emission Color"].default_value = glow + (1,)
    b.inputs["Emission Strength"].default_value = strength
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = glow + (1,)
    em.inputs["Strength"].default_value = strength if glow_strength is None else glow_strength
    return finalize(m, nt, b, None, em.outputs[0])


@cached
def lattice(wood, glow, strength, cells=(6, 4), name="Window"):
    """Window: wooden lattice over warm light; UV 0..1 over the panel."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, wood, 0.5)
    uv = nodes.new("ShaderNodeTexCoord").outputs["UV"]
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.0
    br.squash = 1.0
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = 1.0 / cells[0]
    br.inputs["Row Height"].default_value = 1.0 / cells[1]
    br.inputs["Mortar Size"].default_value = 0.03
    br.inputs["Mortar Smooth"].default_value = 0.0
    links.new(uv, br.inputs["Vector"])
    mortar = br.outputs["Fac"]
    pane = math_node(nodes, links, "SUBTRACT", 1.0, mortar)
    links.new(mix_rgb(nodes, links, mortar, (0.9, 0.74, 0.46), wood), b.inputs["Base Color"])
    b.inputs["Emission Color"].default_value = glow + (1,)
    links.new(math_node(nodes, links, "MULTIPLY", pane, strength), b.inputs["Emission Strength"])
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


@cached
def paving(name="Paving"):
    """Worn stone slabs (object space)."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, (0.36, 0.35, 0.33), 0.8)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.5
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = 0.62
    br.inputs["Row Height"].default_value = 0.42
    br.inputs["Mortar Size"].default_value = 0.012
    br.inputs["Mortar Smooth"].default_value = 0.3
    br.inputs["Bias"].default_value = 0.0
    br.inputs["Color1"].default_value = (0.37, 0.36, 0.34, 1)
    br.inputs["Color2"].default_value = (0.30, 0.30, 0.28, 1)
    br.inputs["Mortar"].default_value = (0.15, 0.15, 0.13, 1)
    links.new(co, br.inputs["Vector"])
    stain = noise_tex(nodes, links, co, 3.0, 6, 0.6)
    links.new(mix_rgb(nodes, links, stain, (0.24, 0.24, 0.22), br.outputs["Color"]), b.inputs["Base Color"])
    nrm = bump_from(nodes, links, math_node(nodes, links, "SUBTRACT", 1.0, br.outputs["Fac"]), 0.35, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def stone_blocks(color=(0.33, 0.33, 0.31), name="StoneBlocks"):
    """Coursed ashlar for platforms and piers (object space)."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, 0.82)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1.0, 1.0, 1.0)
    links.new(co, mp.inputs["Vector"])
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(mp.outputs[0], sep.inputs["Vector"])
    # bricks on the XZ and YZ planes: use x+y as the horizontal coordinate
    add = math_node(nodes, links, "ADD", sep.outputs["X"], sep.outputs["Y"])
    cmb = nodes.new("ShaderNodeCombineXYZ")
    links.new(add, cmb.inputs["X"])
    links.new(sep.outputs["Z"], cmb.inputs["Y"])
    br = nodes.new("ShaderNodeTexBrick")
    br.offset = 0.5
    br.inputs["Scale"].default_value = 1.0
    br.inputs["Brick Width"].default_value = 0.5
    br.inputs["Row Height"].default_value = 0.17
    br.inputs["Mortar Size"].default_value = 0.012
    br.inputs["Bias"].default_value = 0.0
    c2 = tuple(c * 0.86 for c in color)
    br.inputs["Color1"].default_value = color + (1,)
    br.inputs["Color2"].default_value = c2 + (1,)
    br.inputs["Mortar"].default_value = tuple(c * 0.5 for c in color) + (1,)
    links.new(cmb.outputs[0], br.inputs["Vector"])
    stain = noise_tex(nodes, links, co, 2.5, 6, 0.6)
    col = mix_rgb(nodes, links, stain, tuple(c * 0.72 for c in color), br.outputs["Color"])
    links.new(col, b.inputs["Base Color"])
    g = noise_tex(nodes, links, co, 30.0, 6, 0.6)
    hgt = math_node(nodes, links, "MULTIPLY_ADD", math_node(nodes, links, "SUBTRACT", 1.0, br.outputs["Fac"]), 1.0)
    hgt = math_node(nodes, links, "ADD", hgt, math_node(nodes, links, "MULTIPLY", g, 0.15))
    nrm = bump_from(nodes, links, hgt, 0.35, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def rock(base=(0.34, 0.35, 0.32), moss=(0.16, 0.24, 0.07), moss_amount=0.55, scale=2.0, name="Rock"):
    """Weathered stone with moss settling on the upward faces."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, base, 0.85)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    geo = nodes.new("ShaderNodeNewGeometry")
    n1 = noise_tex(nodes, links, co, scale, 8, 0.62)
    n2 = noise_tex(nodes, links, co, scale * 6, 6, 0.6)
    stone = mix_rgb(nodes, links, n1, tuple(c * 0.62 for c in base), base)
    stone = mix_rgb(nodes, links, ramp(nodes, links, n2, 0.55, 0.75), stone, tuple(min(1, c * 1.25) for c in base))
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geo.outputs["Normal"], sep.inputs["Vector"])
    up = ramp(nodes, links, sep.outputs["Z"], 1.0 - moss_amount, 1.0 - moss_amount + 0.25)
    patch = ramp(nodes, links, noise_tex(nodes, links, co, scale * 2.2, 6, 0.6), 0.42, 0.56)
    mossy = math_node(nodes, links, "MULTIPLY", up, patch)
    moss_col = mix_rgb(nodes, links, n2, tuple(c * 0.7 for c in moss), moss)
    links.new(mix_rgb(nodes, links, mossy, stone, moss_col), b.inputs["Base Color"])
    hgt = math_node(nodes, links, "ADD", n1, math_node(nodes, links, "MULTIPLY", n2, 0.4))
    nrm = bump_from(nodes, links, hgt, 0.6, 0.06)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def leaves(a, b_col, rough=0.55, scale=9.0, name="Leaves"):
    """Foliage: colour variation between two greens, crisp leafy bump."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, a, rough)
    b.inputs["Sheen Weight"].default_value = 0.3
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    big = noise_tex(nodes, links, co, scale * 0.25, 4, 0.5)
    small = voronoi(nodes, links, co, scale * 4)
    attr = nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "leafvar"
    fac = math_node(nodes, links, "ADD", math_node(nodes, links, "MULTIPLY", big, 0.5),
                    math_node(nodes, links, "MULTIPLY", attr.outputs["Fac"], 0.7))
    col = mix_rgb(nodes, links, ramp(nodes, links, fac, 0.25, 0.95), a, b_col)
    col = mix_rgb(nodes, links, ramp(nodes, links, small, 0.0, 0.5), tuple(c * 0.55 for c in a), col)
    links.new(col, b.inputs["Base Color"])
    try:
        b.inputs["Subsurface Weight"].default_value = 0.15
        b.inputs["Subsurface Radius"].default_value = (0.2, 0.3, 0.1)
    except KeyError:
        pass
    nrm = bump_from(nodes, links, small, 0.5, 0.02)
    links.new(nrm, b.inputs["Normal"])
    m["leafy"] = 1          # lá: đung đưa trước gió trong game (lớp M của tong_mon.py)
    return finalize(m, nt, b, nrm)


@cached
def bark(color=(0.12, 0.08, 0.05), name="Bark"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, 0.85)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (14.0, 14.0, 2.5)
    links.new(co, mp.inputs["Vector"])
    n = noise_tex(nodes, links, mp.outputs[0], 3.0, 8, 0.65)
    col = mix_rgb(nodes, links, n, tuple(c * 0.5 for c in color), tuple(min(1, c * 1.6) for c in color))
    links.new(col, b.inputs["Base Color"])
    nrm = bump_from(nodes, links, n, 0.8, 0.03)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def bronze(name="Bronze"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, (0.2, 0.13, 0.07), 0.42, metal=1.0)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    n = noise_tex(nodes, links, co, 6.0, 6, 0.6)
    patina = ramp(nodes, links, n, 0.55, 0.7)
    col = mix_rgb(nodes, links, patina, (0.2, 0.12, 0.06), (0.1, 0.22, 0.18))
    links.new(col, b.inputs["Base Color"])
    links.new(math_node(nodes, links, "SUBTRACT", 1.0, math_node(nodes, links, "MULTIPLY", patina, 0.8)), b.inputs["Metallic"])
    links.new(math_node(nodes, links, "ADD", 0.38, math_node(nodes, links, "MULTIPLY", patina, 0.4)), b.inputs["Roughness"])
    nrm = bump_from(nodes, links, noise_tex(nodes, links, co, 40.0, 4, 0.5), 0.15, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def celadon(color=(0.42, 0.62, 0.54), name="Celadon"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, 0.15, coat=0.6)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    crack = voronoi(nodes, links, co, 18.0, "DISTANCE_TO_EDGE")
    lines = ramp(nodes, links, crack, 0.0, 0.03)
    col = mix_rgb(nodes, links, lines, tuple(c * 0.7 for c in color), color)
    shade = noise_tex(nodes, links, co, 3.0, 3, 0.5)
    col = mix_rgb(nodes, links, ramp(nodes, links, shade, 0.3, 0.8), tuple(c * 0.85 for c in color), col)
    links.new(col, b.inputs["Base Color"])
    return finalize(m, nt, b)


@cached
def water(name="Water"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, (0.04, 0.16, 0.15), 0.04, coat=1.0)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    n = noise_tex(nodes, links, co, 5.0, 3, 0.5)
    links.new(mix_rgb(nodes, links, n, (0.03, 0.12, 0.12), (0.1, 0.3, 0.27)), b.inputs["Base Color"])
    nrm = bump_from(nodes, links, n, 0.15, 0.02)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


@cached
def cloth(color, name="Cloth"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, 0.8)
    b.inputs["Sheen Weight"].default_value = 0.5
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    n = noise_tex(nodes, links, co, 8.0, 3, 0.5)
    links.new(mix_rgb(nodes, links, n, tuple(c * 0.8 for c in color), color), b.inputs["Base Color"])
    return finalize(m, nt, b)


@cached
def wood(color=(0.22, 0.11, 0.05), rough=0.6, name="Wood"):
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, rough)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    w = nodes.new("ShaderNodeTexWave")
    w.wave_type, w.bands_direction = "BANDS", "Z"
    w.inputs["Scale"].default_value = 3.0
    w.inputs["Distortion"].default_value = 6.0
    w.inputs["Detail"].default_value = 3.0
    links.new(co, w.inputs["Vector"])
    links.new(mix_rgb(nodes, links, w.outputs["Fac"], tuple(c * 0.7 for c in color), color), b.inputs["Base Color"])
    nrm = bump_from(nodes, links, w.outputs["Fac"], 0.15, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


# common palette (the tower's)
def LACQUER():
    return simple((0.40, 0.045, 0.03), 0.42, coat=0.2, grain=0.12, grain_scale=60, name="RedLacquer")


def DARK_WOOD():
    return simple((0.12, 0.03, 0.02), 0.55, grain=0.2, name="DarkWood")


def GOLD():
    return simple((0.83, 0.58, 0.2), 0.32, metal=1.0, grain=0.08, name="Gold")


def JADE():
    return simple((0.22, 0.42, 0.36), 0.3, coat=0.4, grain=0.15, name="JadeTrim")


def PLASTER():
    return simple((0.7, 0.72, 0.64), 0.85, grain=0.08, grain_scale=12, name="Plaster")


def STONE():
    return simple((0.27, 0.27, 0.25), 0.8, grain=0.3, grain_scale=6, name="Stone")


def STONE_LIGHT():
    return simple((0.37, 0.36, 0.34), 0.75, grain=0.25, grain_scale=9, name="StoneLight")


def WINDOW():
    return lattice((0.32, 0.05, 0.03), (1.0, 0.6, 0.24), 3.0)


def DOOR():
    return simple((0.26, 0.028, 0.018), 0.45, coat=0.3, grain=0.18, grain_scale=25, name="DoorLacquer")


def LANTERN():
    return emissive((0.5, 0.025, 0.015), (1.0, 0.18, 0.04), 0.3, rough=0.35, glow_strength=2.2, name="Lantern")


ROOF_BLUE = ((0.018, 0.03, 0.07), (0.07, 0.1, 0.19))
ROOF_TEAL = ((0.015, 0.06, 0.055), (0.06, 0.18, 0.15))
ROOF_GREEN = ((0.03, 0.07, 0.05), (0.1, 0.2, 0.13))


# ---------------------------------------------------------------- geometry

def add_mesh(name, verts, faces, mat, smooth=False, uvs=None, bevel=0.0):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.validate()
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
    if bevel:
        bv = ob.modifiers.new("bevel", "BEVEL")
        bv.width = bevel
        bv.segments = 2
        bv.limit_method = "ANGLE"
    S.objs.append(ob)
    return ob


def box(name, center, size, mat, yaw=0.0, bevel=0.0):
    cx, cy, cz = center
    sx, sy, sz = (s / 2 for s in size)
    c, s = math.cos(yaw), math.sin(yaw)
    pts = []
    for dz in (-sz, sz):
        for dx, dy in ((-sx, -sy), (sx, -sy), (sx, sy), (-sx, sy)):
            pts.append((cx + dx * c - dy * s, cy + dx * s + dy * c, cz + dz))
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return add_mesh(name, pts, faces, mat, bevel=bevel or min(size) * 0.08)


def cyl(name, center, radius, z0, z1, mat, n=16, r_top=None):
    cx, cy = center
    r_top = radius if r_top is None else r_top
    verts = [(cx + r * math.cos(TAU * i / n), cy + r * math.sin(TAU * i / n), z)
             for z, r in ((z0, radius), (z1, r_top)) for i in range(n)]
    faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    faces += [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
    ob = add_mesh(name, verts, faces, mat, smooth=True)
    for p in ob.data.polygons[-2:]:
        p.use_smooth = False
    return ob


def lathe(name, profile, mat, center=(0.0, 0.0), n=24, close=True, squash_y=1.0):
    """Surface of revolution; profile = [(radius, z), ...] from bottom to top."""
    cx, cy = center
    verts, faces = [], []
    for r, z in profile:
        for i in range(n):
            a = TAU * i / n
            verts.append((cx + r * math.cos(a), cy + r * squash_y * math.sin(a), z))
    for j in range(len(profile) - 1):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    if close:
        if profile[0][0] > 1e-4:
            faces.append(tuple(range(n - 1, -1, -1)))
        if profile[-1][0] > 1e-4:
            k = (len(profile) - 1) * n
            faces.append(tuple(range(k, k + n)))
    return add_mesh(name, verts, faces, mat, smooth=True)


def sphere(name, center, radius, mat, squash=1.0, rings=8, segs=14):
    return lathe(name, [(radius * math.sin(math.pi * r / rings), center[2] - radius * squash * math.cos(math.pi * r / rings))
                        for r in range(rings + 1)], mat, center[:2], segs)


def tube(name, points, radius, mat, cyclic=False, taper=None):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = radius
    cu.bevel_resolution = 2
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(points) - 1)
    for i, (p, co) in enumerate(zip(sp.points, points)):
        p.co = (co[0], co[1], co[2], 1)
        if taper is not None:
            p.radius = taper[i]
    sp.use_cyclic_u = cyclic
    cu.materials.append(mat)
    ob = bpy.data.objects.new(name, cu)
    scene.collection.objects.link(ob)
    S.objs.append(ob)
    return ob


def panel(name, center, width, height, mat, facing=-math.pi / 2, uv=True):
    """Vertical rectangle facing `facing` (angle of its normal; -pi/2 = towards the camera)."""
    cx, cy, cz = center
    nx, ny = math.cos(facing), math.sin(facing)
    tx, ty = -ny, nx
    hw, hh = width / 2, height / 2
    verts = [(cx - tx * hw, cy - ty * hw, cz - hh), (cx + tx * hw, cy + ty * hw, cz - hh),
             (cx + tx * hw, cy + ty * hw, cz + hh), (cx - tx * hw, cy - ty * hw, cz + hh)]
    uvs = [(0, 0), (1, 0), (1, 1), (0, 1)] if uv else None
    return add_mesh(name, verts, [(0, 1, 2, 3)], mat, uvs=uvs)


def blob(name, center, radii, mat, seed=0, rough=0.35, freq=1.6, subdiv=4, flat_bottom=None, stretch=1.0):
    """Lumpy icosphere: rocks, foliage masses. stretch < 1 draws the lumps out vertically (karst ridges)."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    off = Vector((seed * 13.1, seed * 7.7, seed * 3.3))
    for v in bm.verts:
        d = v.co.normalized()
        n = noise.fractal(Vector((d.x, d.y, d.z * stretch)) * freq + off, 0.6, 2.2, 4)
        v.co = d * (1.0 + rough * n)
        v.co.x *= radii[0]
        v.co.y *= radii[1]
        v.co.z *= radii[2]
        if flat_bottom is not None and v.co.z < flat_bottom:
            v.co.z = flat_bottom + (v.co.z - flat_bottom) * 0.15
        v.co += Vector(center)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    S.objs.append(ob)
    return ob


def leaf_cloud(name, blobs, count, leaf_len, leaf_w, mat, seed=0, droop=0.25, shell=(0.7, 1.0), spread=0.6,
               bend=0.2, normal_mix=0.7, top_bias=0.6):
    """Crown of leaf cards scattered over ellipsoids blobs = [(centre, radii), ...]. The card normals lean towards
    the crown's outward normal so the canopy shades as one soft volume. Each leaf gets a random 'leafvar'."""
    rnd = random.Random(seed)
    verts, faces, normals, var = [], [], [], []
    areas = [r[0] * r[1] + r[1] * r[2] + r[0] * r[2] for _, r in blobs]
    total = sum(areas)
    off = Vector((seed * 1.31, seed * 0.77, seed * 0.29))
    for (c, r), area in zip(blobs, areas):
        c = Vector(c)
        for _ in range(int(count * area / total)):
            d = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized()
            if d.z < -0.15 and rnd.random() < top_bias:
                d.z = -d.z * 0.6
                d.normalize()
            lump = 1.0 + 0.22 * noise.noise(d * 2.1 + off)
            k = rnd.uniform(*shell) * lump
            p = c + Vector((d.x * r[0], d.y * r[1], d.z * r[2])) * k
            n = Vector((d.x / r[0], d.y / r[1], d.z / r[2])).normalized()
            jitter = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
            axis = (n + jitter * spread + Vector((0, 0, -droop))).normalized()
            side = axis.cross(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))))
            if side.length < 1e-3:
                continue
            side.normalize()
            face_n = axis.cross(side)
            if face_n.dot(n) < 0:
                side, face_n = -side, -face_n
            size = rnd.uniform(0.7, 1.3)
            length, width = leaf_len * size, leaf_w * size
            base = p - axis * length * 0.35
            mid = base + axis * length * 0.45 + face_n * bend * width
            a = len(verts)
            verts += [base, mid - side * width / 2, base + axis * length, mid + side * width / 2]
            faces.append((a, a + 1, a + 2, a + 3))
            vn = (n * normal_mix + face_n * (1 - normal_mix)).normalized()
            normals += [vn] * 4
            v = rnd.random()
            var += [v] * 4
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    for p in me.polygons:
        p.use_smooth = True
    me.normals_split_custom_set_from_vertices([tuple(n) for n in normals])
    attr = me.attributes.new("leafvar", "FLOAT", "POINT")
    attr.data.foreach_set("value", var)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    S.objs.append(ob)
    return ob


def flower(name, center, radius, petal_mat, heart_mat, petals=5, rings=1, cup=0.35, facing=(0, 0, 1), seed=0):
    """Flower head from petal cards around a heart; rings > 1 stacks smaller, more upright rings (peony)."""
    rnd = random.Random(seed)
    c = Vector(center)
    up = Vector(facing).normalized()
    t1 = up.cross(Vector((0.3, 0.2, 0.9)) if abs(up.z) < 0.9 else Vector((1, 0, 0))).normalized()
    t2 = up.cross(t1)
    verts, faces = [], []
    for ring in range(rings):
        k = petals + ring * 2
        rr = radius * (1 - ring * 0.25)
        lift = cup + ring * 0.25
        rot = rnd.random() * TAU
        for i in range(k):
            a = rot + TAU * i / k
            out = t1 * math.cos(a) + t2 * math.sin(a)
            side = up.cross(out)
            tip = c + out * rr + up * rr * lift
            mid = c + out * rr * 0.5 + up * rr * lift * 0.3
            w = rr * (0.55 if petals <= 6 else 0.45)
            b = len(verts)
            verts += [tuple(c + up * rr * 0.05 * ring), tuple(mid - side * w), tuple(tip), tuple(mid + side * w)]
            faces.append((b, b + 1, b + 2, b + 3))
    petals_ob = add_mesh(name + " petals", verts, faces, petal_mat, smooth=True)
    sphere(name + " heart", tuple(c + up * radius * 0.08), radius * 0.22, heart_mat, squash=0.6, rings=5, segs=8)
    return petals_ob


def grass(name, center, radius, count, height, mat, seed=0, spread_z=0.0):
    """Tuft of curved grass blades (one mesh)."""
    rnd = random.Random(seed)
    verts, faces = [], []
    cx, cy, cz = center
    for _ in range(count):
        r = radius * math.sqrt(rnd.random())
        a = rnd.random() * TAU
        bx, by = cx + r * math.cos(a), cy + r * math.sin(a) * 0.8
        h = height * (0.55 + 0.45 * rnd.random())
        lean = rnd.uniform(-0.5, 0.5)
        dir_a = rnd.random() * TAU
        w = 0.012 + 0.01 * rnd.random()
        k = len(verts)
        segs = 4
        for s in range(segs + 1):
            t = s / segs
            off = lean * h * t * t
            ww = w * (1 - t)
            px = bx + math.cos(dir_a) * off
            py = by + math.sin(dir_a) * off
            verts += [(px - ww * math.sin(dir_a), py + ww * math.cos(dir_a), cz + h * t),
                      (px + ww * math.sin(dir_a), py - ww * math.cos(dir_a), cz + h * t)]
        for s in range(segs):
            a0 = k + 2 * s
            faces.append((a0, a0 + 1, a0 + 3, a0 + 2))
    return add_mesh(name, verts, faces, mat, smooth=True)


def hip_roof(name, center, inner, outer, z_top, z_eave, tiles, lift=0.25, flare=0.06, steep=2.0,
             thickness=0.08, fascia=None, ridge=None, ridge_ends=None, curls=True, rows=10, per_unit=6):
    """Four-sided concave roof from an inner rectangle (a ridge line, or the walls of an upper storey for an eave
    skirt) at z_top down to the eave rectangle at z_eave, corners swept up. inner/outer = (half_x, half_y).
    Returns point(side, s, u) on the roof surface (side 0 = front, s along the side, u = 0 ridge .. 1 eave)."""
    cx, cy = center
    ix, iy = inner
    ox, oy = outer
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]

    def point(side, s, u):
        (ax, ay), (bx, by) = corners[side], corners[(side + 1) % 4]
        fx, fy = ax + (bx - ax) * s, ay + (by - ay) * s
        corner = abs(2 * s - 1) ** 3
        x = fx * (ix + (ox - ix) * u) + fx * flare * corner * u
        y = fy * (iy + (oy - iy) * u) + fy * flare * corner * u
        z = z_top + (z_eave - z_top) * (1 - (1 - u) ** steep) + lift * (u ** 3) * corner
        return (cx + x, cy + y, z)

    verts, faces, uvs, edge = [], [], [], []
    for side in range(4):
        (ax, ay), (bx, by) = corners[side], corners[(side + 1) % 4]
        length = math.hypot((bx - ax) * ox, (by - ay) * oy)
        n = max(6, int(length * per_unit))
        base = len(verts)
        for j in range(rows + 1):
            for i in range(n + 1):
                verts.append(point(side, i / n, j / rows))
                uvs.append(((i / n) * length, (j / rows) * 1.5))
        for j in range(rows):
            for i in range(n):
                a = base + j * (n + 1) + i
                faces.append((a, a + n + 1, a + n + 2, a + 1))
        edge += [point(side, i / n, 1.0) for i in range(n)]
    ob = add_mesh(name, verts, faces, tiles, smooth=True, uvs=uvs)
    ob.modifiers.new("weld", "WELD").merge_threshold = 0.003
    sol = ob.modifiers.new("thickness", "SOLIDIFY")
    sol.thickness = thickness
    sol.offset = -1
    if fascia is not None:
        tube(name + " fascia", [(x, y, z - thickness * 0.6) for x, y, z in edge], 0.035, fascia, cyclic=True)
    if ridge is not None:
        for k, (sx, sy) in enumerate(corners):
            pts = [point(k, 0.0, t / 12) for t in range(13)]
            pts = [(x, y, z + 0.035) for x, y, z in pts]
            if curls:
                x, y, z = pts[-1]
                pts += [(x + sx * 0.04 * t, y + sy * 0.04 * t, z + 0.035 * t * t) for t in (1, 2, 3)]
            tube(f"{name} hip {k}", pts, 0.032, ridge, taper=[1.0] * (len(pts) - 2) + [0.8, 0.6])
        if iy < 0.15 and ix > 0.05:
            ends = [(cx - ix, cy, z_top + 0.05), (cx + ix, cy, z_top + 0.05)]
        elif ix < 0.15 and iy > 0.05:
            ends = [(cx, cy - iy, z_top + 0.05), (cx, cy + iy, z_top + 0.05)]
        else:
            ends = None
        if ends:
            tube(f"{name} ridge", ends, 0.06, ridge)
            if ridge_ends is not None:
                for e, sgn in ((ends[0], -1), (ends[1], 1)):
                    along = Vector(ends[1]) - Vector(ends[0])
                    along.normalize()
                    pts = [Vector(e) + along * sgn * 0.02 * t + Vector((0, 0, 0.06 * t)) for t in range(4)]
                    pts += [Vector(e) + along * sgn * (0.07 - 0.07 * t) + Vector((0, 0, 0.3 + 0.05 * t)) for t in range(4)]
                    tube(f"{name} ridge end {sgn}", [tuple(p) for p in pts], 0.05, ridge_ends,
                         taper=[1.2, 1.1, 1.0, 1.0, 0.9, 0.8, 0.6, 0.4])
    return point


def xieshan_roof(name, center, half, over, z_eave, rise, tiles, ridge, ends, gable, fascia, lift=0.2, flare=0.06,
                 run_frac=0.55, ornament=None):
    """Hip-and-gable roof: a hipped skirt from the eaves up to a mid rectangle, then two gabled slopes up to a long
    ridge, with vertical gable triangles on the sides. half = (half_x, half_y) of the hall; over = eave overhang."""
    cx, cy = center
    ox, oy = half[0] + over, half[1] + over
    run = oy * run_frac
    mx, my = ox - run, oy - run
    z_mid = z_eave + rise * 0.42
    z_top = z_eave + rise
    hip_roof(name + " skirt", center, (mx, my), (ox, oy), z_mid, z_eave, tiles, lift=lift, flare=flare,
             fascia=fascia, ridge=ridge, curls=True)

    def prof(u):
        return z_top + (z_mid - z_top) * (1 - (1 - u) ** 1.6)

    gx = mx + 0.1
    rows, n = 8, max(8, int(2 * gx * 6))
    for sgn in (-1, 1):
        verts, faces, uvs = [], [], []
        for j in range(rows + 1):
            u = j / rows
            for i in range(n + 1):
                x = -gx + 2 * gx * i / n
                verts.append((cx + x, cy + sgn * (my + 0.04) * u, prof(u)))
                uvs.append((x, u * 1.2))
        for j in range(rows):
            for i in range(n):
                a = j * (n + 1) + i
                faces.append((a, a + n + 1, a + n + 2, a + 1) if sgn < 0 else (a, a + 1, a + n + 2, a + n + 1))
        ob = add_mesh(f"{name} slope {sgn}", verts, faces, tiles, smooth=True, uvs=uvs)
        sol = ob.modifiers.new("thickness", "SOLIDIFY")
        sol.thickness = 0.07
        sol.offset = -1
        tube(f"{name} verge {sgn} l", [(cx - gx, cy + sgn * my * t / 8, prof(t / 8) + 0.03) for t in range(9)], 0.03, ridge)
        tube(f"{name} verge {sgn} r", [(cx + gx, cy + sgn * my * t / 8, prof(t / 8) + 0.03) for t in range(9)], 0.03, ridge)
    for sx in (-1, 1):
        x = cx + sx * (mx - 0.02)
        outline = [(x, cy - my * t / 10, prof(t / 10)) for t in range(10, -1, -1)]
        outline += [(x, cy + my * t / 10, prof(t / 10)) for t in range(1, 11)]
        verts = [(x, cy, z_mid)] + outline
        faces = [(0, i + 1, i) if sx > 0 else (0, i, i + 1) for i in range(1, len(outline))]
        add_mesh(f"{name} gable {sx}", verts, faces, gable)
        if ornament is not None:
            sphere(f"{name} gable boss {sx}", (x + sx * 0.03, cy, z_top - (z_top - z_mid) * 0.35), 0.08, ornament, squash=1.0,
                   rings=5, segs=10)
    tube(name + " ridge", [(cx - gx - 0.05, cy, z_top + 0.05), (cx + gx + 0.05, cy, z_top + 0.05)], 0.065, ridge)
    if ends is not None:
        for sgn in (-1, 1):
            e = Vector((cx + sgn * (gx + 0.05), cy, z_top + 0.05))
            pts = [e + Vector((sgn * 0.02 * t, 0, 0.06 * t)) for t in range(4)]
            pts += [e + Vector((sgn * (0.07 - 0.08 * t), 0, 0.3 + 0.05 * t)) for t in range(4)]
            tube(f"{name} ridge end {sgn}", [tuple(p) for p in pts], 0.055, ends, taper=[1.2, 1.1, 1.0, 1.0, 0.9, 0.8, 0.6, 0.4])
    return z_top


def steps(name, center, width, depth_each, rise_total, count, mat, facing=-1):
    """Front stairs going down towards -Y from center (top front edge)."""
    cx, cy, cz = center
    for s in range(count):
        h = rise_total * (count - s) / count
        y = cy + facing * depth_each * (s + 0.5)
        box(f"{name} {s}", (cx, y, cz - rise_total + h / 2), (width, depth_each, h), mat)


def rail_line(name, pts, height, mat_post, mat_rail, spacing=0.45, post=0.06, z=0.0):
    """Posts along a polyline with two rails."""
    total = []
    for (x0, y0), (x1, y1) in zip(pts[:-1], pts[1:]):
        seg = math.hypot(x1 - x0, y1 - y0)
        n = max(1, int(seg / spacing))
        for i in range(n + (1 if (x1, y1) == pts[-1] else 0)):
            t = i / n
            total.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t))
    for i, (x, y) in enumerate(total):
        box(f"{name} post {i}", (x, y, z + height / 2), (post, post, height), mat_post)
        box(f"{name} cap {i}", (x, y, z + height + 0.02), (post * 1.4, post * 1.4, 0.04), mat_post)
    for level in (0.4, 0.9):
        tube(f"{name} rail {level}", [(x, y, z + height * level) for x, y in pts], 0.018, mat_rail)


# ---------------------------------------------------------------- footprint and lights for Unity

def footprint_rect(cx, cy, hx, hy):
    S.footprint.append([(cx - hx, cy - hy), (cx + hx, cy - hy), (cx + hx, cy + hy), (cx - hx, cy + hy)])


def footprint_poly(points):
    S.footprint.append(list(points))


def footprint_circle(cx, cy, r, n=10):
    S.footprint.append([(cx + r * math.cos(TAU * i / n), cy + r * math.sin(TAU * i / n)) for i in range(n)])


def _rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def block_rect(cx, cy, hx, hy):
    """Chỉ chặn đi lại (má bậc, lan can, cột, đồ đặt trên thềm). Khác footprint: cỏ và vật rải không tránh vùng này,
    nên thêm vào không làm xê dịch cảnh và không phải render lại ảnh nền. Chặn cả khi nằm trong walk_floor mở."""
    S.walk_block.append(_rect(cx - hx, cy - hy, cx + hx, cy + hy))


def walk_floor(x0, y0, x1, y1, z, open=True):
    """Mặt đứng được của đồ vật (bệ, thềm, sàn) ở độ cao z, toạ độ của đồ vật: lưới độ cao lấy mặt này.

    open=True: mở lối đi ở đây dù footprint phủ lên. Mép nào cao hơn ô đứng bên ngoài thì tự chặn một ô (không bước hụt
    xuống), nên lối lên chỉ còn là bậc (walk_stairs).
    open=False: phần bệ đặc, nâng độ cao và chặn đi lại; để chỗ đứng sát bên không bị kéo thấp khi nội suy độ cao.
    Khai báo phần đặc trước, phần mở và bậc sau: ô nào thuộc nhiều mặt thì lấy độ cao của mặt khai báo sau cùng."""
    S.walk_floor.append(("open" if open else "solid", _rect(x0, y0, x1, y1), (x0, y0), (0.0, 1.0), 1.0, z, z))


def walk_stairs(cx, width, y_top, depth_each, count, z_top, z_bot=0.0, facing=-1, low=1.0):
    """Bậc đi lên theo hướng +y, mép trên ở y_top, như steps() dựng. Độ cao đi theo mũi bậc, không thấp hơn mặt bậc
    nào, để chân nhân vật không lún vào bậc. Hai bên bậc không tự chặn: thêm block_rect cho má bậc. facing=1: bậc ở
    mặt sau, đi lên theo hướng -y. low < 1: bậc quá cao so với chân (nhà phóng to), chân bậc bắt đầu ở phần này của bậc
    đầu, để độ cao lên dần chứ không nhảy một bậc."""
    y_bot = y_top + facing * depth_each * count
    rise = (z_top - z_bot) / count
    S.walk_floor.append(("stairs", _rect(cx - width / 2, min(y_bot, y_top), cx + width / 2, max(y_bot, y_top)),
                         (cx, y_bot), (0.0, -float(facing)),
                         max(depth_each * (count - low), 1e-3), z_bot + rise * low, z_top))


def night_light(pos, color=(1.0, 0.55, 0.25), intensity=1.4, radius=2.6):
    """A point light Unity adds for the night (position in world units of the asset)."""
    S.lights.append({"pos": list(pos), "color": list(color), "intensity": intensity, "radius": radius})


# ---------------------------------------------------------------- lighting, camera, render

def _setup_world_and_sun():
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
    return -sun_vec


def _ground():
    m, nt, nodes, links = new_mat("Ground")
    principled(nodes, (0.3, 0.32, 0.24), 0.9)
    gme = bpy.data.meshes.new("ground")
    g = 80
    gme.from_pydata([(-g, -g, 0), (g, -g, 0), (g, g, 0), (-g, g, 0)], [], [(0, 1, 2, 3)])
    gme.materials.append(m)
    ground = bpy.data.objects.new("ground", gme)
    scene.collection.objects.link(ground)
    return ground


def _corners(objs):
    deps = bpy.context.evaluated_depsgraph_get()
    pts = []
    for ob in objs:
        if ob.type not in {"MESH", "CURVE"}:
            continue
        ev = ob.evaluated_get(deps)
        if ob.type == "CURVE":
            # curve bound boxes come out padded; measure the evaluated geometry instead
            me = ev.to_mesh()
            if len(me.vertices):
                co = [ev.matrix_world @ v.co for v in me.vertices]
                lo = Vector((min(c.x for c in co), min(c.y for c in co), min(c.z for c in co)))
                hi = Vector((max(c.x for c in co), max(c.y for c in co), max(c.z for c in co)))
                pts += [Vector((x, y, z)) for x in (lo.x, hi.x) for y in (lo.y, hi.y) for z in (lo.z, hi.z)]
            ev.to_mesh_clear()
            continue
        pts += [ev.matrix_world @ Vector(c) for c in ev.bound_box]
    return pts


def _project(p):
    """Screen position (units) of a world point relative to the projected origin."""
    return p.x, p.y * SIN_E + p.z * COS_E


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


def _exr_to_normal_png(exr, png):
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
    write_png(png, np.concatenate([n * 0.5 + 0.5, np.ones_like(a)], axis=2))
    bpy.data.images.remove(img)


def finish(name, out_dir, extra=None, tile=None):
    """Render the passes of the asset built in the current scene and write its JSON (plus `extra` keys).
    tile = ("x" | "y", a, b): crop exactly to screen units a..b on that axis, for sprites that repeat (walls)."""
    os.makedirs(out_dir, exist_ok=True)
    travel = _setup_world_and_sun()
    ground = _ground()
    objs = [o for o in S.objs if o.name in bpy.data.objects]
    bpy.context.view_layer.update()

    pts = _corners(objs)
    shadow_pts = []
    for p in pts:
        t = max(p.z, 0.0) / -travel.z
        shadow_pts.append(Vector((p.x + travel.x * t, p.y + travel.y * t, 0)))
        shadow_pts.append(Vector((p.x, p.y, 0)))

    # one camera frame holding the object and its shadow; each pass renders its own crop
    sx = [_project(p)[0] for p in pts + shadow_pts]
    sy = [_project(p)[1] for p in pts + shadow_pts]
    margin = 0.3
    x0, x1, y0, y1 = min(sx) - margin, max(sx) + margin, min(sy) - margin, max(sy) + margin
    if tile and tile[0] == "x":
        x0, x1 = tile[1], tile[2]
    if tile and tile[0] == "y":
        y0, y1 = tile[1], tile[2]
    # whole pixels: the frame is an exact number of pixels on both axes
    x1 = x0 + round((x1 - x0) * S.ppu) / S.ppu
    y1 = y0 + round((y1 - y0) * S.ppu) / S.ppu
    width, height = x1 - x0, y1 - y0
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.sensor_fit = "HORIZONTAL"
    cam_data.ortho_scale = width
    cam_data.clip_end = 400
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    # the point at screen centre (cx, cy): a ground-level world point whose projection is that
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    forward = Vector((0, COS_E, -SIN_E))
    target = Vector((cx, cy / SIN_E, 0.0))
    cam.location = target - forward * 150
    cam.rotation_euler = (math.pi / 2 - CAM_ELEVATION, 0, 0)
    scene.render.resolution_x = int(round(width * S.ppu))
    scene.render.resolution_y = int(round(height * S.ppu))
    scene.render.resolution_percentage = 100
    bpy.context.view_layer.update()

    def pixel_box(points, pad):
        rx, ry = scene.render.resolution_x, scene.render.resolution_y
        xs, ys = [], []
        for p in points:
            v = world_to_camera_view(scene, cam, p)
            xs.append(v.x * rx)
            ys.append(v.y * ry)
        return (max(0, math.floor(min(xs)) - pad), max(0, math.floor(min(ys)) - pad),
                min(rx, math.ceil(max(xs)) + pad), min(ry, math.ceil(max(ys)) + pad))

    def crop(b):
        rx, ry = scene.render.resolution_x, scene.render.resolution_y
        r = scene.render
        r.use_border = True
        r.use_crop_to_border = True
        r.border_min_x, r.border_max_x = b[0] / rx, b[2] / rx
        r.border_min_y, r.border_max_y = b[1] / ry, b[3] / ry

    def pivot(b):
        rx, ry = scene.render.resolution_x, scene.render.resolution_y
        v = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
        return ((v.x * rx - b[0]) / (b[2] - b[0]), (v.y * ry - b[1]) / (b[3] - b[1]))

    def render(path, fmt="PNG"):
        s = scene.render.image_settings
        s.file_format = fmt
        if fmt == "PNG":
            s.color_mode, s.color_depth, s.compression = "RGBA", "8", 90
        else:
            s.color_mode, s.color_depth = "RGBA", "32"
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)

    obj_box = pixel_box(pts, 6)
    shadow_box = pixel_box(shadow_pts, 16)
    if tile:
        rx, ry = scene.render.resolution_x, scene.render.resolution_y
        k = 0 if tile[0] == "x" else 1
        full = (0, rx) if k == 0 else (0, ry)
        obj_box = (full[0], obj_box[1], full[1], obj_box[3]) if k == 0 else (obj_box[0], full[0], obj_box[2], full[1])
        shadow_box = (full[0], shadow_box[1], full[1], shadow_box[3]) if k == 0 else (shadow_box[0], full[0], shadow_box[2], full[1])
    meta = {"ppu": S.ppu, "cameraElevationDeg": math.degrees(CAM_ELEVATION), "sprites": {}}

    # 1. colour
    set_mode("color")
    ground.visible_camera = False
    crop(obj_box)
    render(os.path.join(out_dir, f"{name}_Color.png"))
    meta["sprites"]["Color"] = {"box": list(obj_box), "pivot": pivot(obj_box)}

    # 2. shadow only: object hidden from the camera, ground catches its shadow
    ground.visible_camera = True
    ground.is_shadow_catcher = True
    for ob in objs:
        ob.visible_camera = False
    crop(shadow_box)
    render(os.path.join(out_dir, f"{name}_Shadow.png"))
    meta["sprites"]["Shadow"] = {"box": list(shadow_box), "pivot": pivot(shadow_box)}
    ground.is_shadow_catcher = False
    ground.visible_camera = False
    for ob in objs:
        ob.visible_camera = True

    # 3. normals and glow: emission only, no denoising
    scene.cycles.use_denoising = False
    scene.cycles.samples = 16 if S.final else 4
    crop(obj_box)
    set_mode("normal")
    exr = os.path.join(out_dir, "_normal.exr")
    render(exr, "OPEN_EXR")
    _exr_to_normal_png(exr, os.path.join(out_dir, f"{name}_Normal.png"))
    os.remove(exr)
    meta["sprites"]["Normal"] = meta["sprites"]["Color"]
    if S.glow:
        set_mode("glow")
        scene.cycles.samples = 32 if S.final else 8
        render(os.path.join(out_dir, f"{name}_Glow.png"))
        meta["sprites"]["Glow"] = meta["sprites"]["Color"]
    set_mode("color")

    for key, sp in meta["sprites"].items():
        bx0, by0, bx1, by1 = sp["box"]
        sp["size"] = [bx1 - bx0, by1 - by0]
    meta["spriteWidth"] = round(meta["sprites"]["Color"]["size"][0] / S.ppu, 4)
    # footprint on the ground, in sprite units around the pivot (y foreshortened by the camera)
    meta["footprint"] = [[[round(x, 4), round(y * SIN_E, 4)] for x, y in poly] for poly in S.footprint + S.walk_block]
    meta["lights"] = [{"pos": [round(l["pos"][0], 4), round(l["pos"][1] * SIN_E + l["pos"][2] * COS_E, 4)],
                       "height": round(l["pos"][2], 3), "color": l["color"], "intensity": l["intensity"],
                       "radius": l["radius"]} for l in S.lights]
    if tile:
        meta["tile"] = {"axis": tile[0], "from": tile[1], "to": tile[2]}
    meta.update(extra or {})
    with open(os.path.join(out_dir, f"{name}.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=1)
    print("DONE", name, meta["sprites"]["Color"])
