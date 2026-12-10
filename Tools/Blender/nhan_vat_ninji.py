"""Ninji 3D: the old pixel-art ninja (Assets/Art/Prototype/Ninji.png) rebuilt as a chibi 3D character
and rendered into a 4-direction sprite sheet for Unity.

Keeps the pixel character's design and palette: flat-topped teal hair swept to one side, red headband with an
orange plate and tails knotted on the left, dark grey mask with tall white eyes, dark grey suit, red belt
with an orange buckle, orange gloves, black outline. Same camera (30 degrees down, facing north), sun and
colour pipeline as cuu_tang_thap.py, so it sits in the same world as the Blender-rendered buildings.

Run headless:
  blender -b --factory-startup -P Tools/Blender/nhan_vat_ninji.py -- <out_dir> [preview|final]
NPCs (same body, another palette, standing pose only, one PNG per direction):
  blender -b --factory-startup -P Tools/Blender/nhan_vat_ninji.py -- <out_dir> final --palette=chap_su --idle --name=ChapSu
  palettes: ninji (the hero), chap_su, su_huynh, truong_lao and the area keepers in PALETTES. With --idle the sheets have only the idle column
  (rows down/up/left/right) and are named <name>_Color.png, <name>_Normal.png, <name>.json.
  NPC sheets go in Assets/Art/Sect3D/NPC (their .meta files cut the four idle sprites, pivot at the feet).

Writes into <out_dir>:
  Ninji3D_Color.png    sprite sheet, rows down/up/left/right, columns idle + 8 run frames,
                       ground shadow and outline baked in (transparent background)
  Ninji3D_Normal.png   matching camera-space normal map sheet for URP 2D lights
  Ninji3D.json         pixels per unit, cell size, pivot and the rect of every frame

Output goes in Assets/Art/Sect3D/Ninji3D.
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
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(argv[0] if argv else "ninji_out")
FINAL = (argv[1] if len(argv) > 1 else "preview") == "final"
OPTS = {a[2:].split("=", 1)[0]: (a.split("=", 1)[1] if "=" in a else True) for a in argv if a.startswith("--")}
NAME = OPTS.get("name", "Ninji3D")
PALETTE = OPTS.get("palette", "ninji")
IDLE_ONLY = bool(OPTS.get("idle", False))
os.makedirs(OUT, exist_ok=True)
TMP = os.path.join(OUT, "_frames")
os.makedirs(TMP, exist_ok=True)

PPU = 128 if FINAL else 64
SAMPLES = 96 if FINAL else 16
CAM_ELEVATION = math.radians(30)
SUN_DIR = Vector((-0.70, -0.72, 0.0)).normalized()
SUN_ELEVATION = math.radians(58)
TAU = math.tau
RUN_FRAMES = 8
CELL_W, CELL_H = 180 / 128, 152 / 128     # world units per sprite cell (180x152 px at 128 ppu, multiples of 4)
CELL_CENTER = (0.13, 0.43)                # cell centre on screen, relative to the feet
OUTLINE_PX = 1.6 if FINAL else 1.0       # black outline like the pixel art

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
except Exception as exc:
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


def finalize(m, nt, bsdf, normal_socket=None):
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
    REG.append({"links": links, "out": out, "color": bsdf.outputs[0], "normal": em.outputs[0]})
    links.new(bsdf.outputs[0], out.inputs["Surface"])
    return m


def set_mode(mode):
    for r in REG:
        r["links"].new(r[mode], r["out"].inputs["Surface"])


def principled(nodes, base, rough, metal=0.0, coat=0.0):
    b = nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = base + (1,)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if coat:
        b.inputs["Coat Weight"].default_value = coat
        b.inputs["Coat Roughness"].default_value = 0.2
    return b


def bump_from(nodes, links, height, strength, distance=0.004):
    bp = nodes.new("ShaderNodeBump")
    bp.inputs["Strength"].default_value = strength
    bp.inputs["Distance"].default_value = distance
    links.new(height, bp.inputs["Height"])
    return bp.outputs["Normal"]


def mat_plain(name, color, rough, metal=0.0, coat=0.0):
    m, nt, nodes, links = new_mat(name)
    return finalize(m, nt, principled(nodes, color, rough, metal, coat))


def mat_glow(name, color, strength):
    """Lit white that also glows a little, so small details stay readable from far away."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, 0.3, 0.0, 0.5)
    b.inputs["Emission Color"].default_value = (*color, 1.0)
    b.inputs["Emission Strength"].default_value = strength
    return finalize(m, nt, b)


def mat_cloth(name, color, trim=None, trim_from=0.88, sheen=0.5, weave=0.1):
    """Woven cloth; with `trim`, the end of the UV v range gets a contrasting hem band."""
    m, nt, nodes, links = new_mat(name)
    b = principled(nodes, color, 0.78)
    b.inputs["Sheen Weight"].default_value = sheen
    b.inputs["Sheen Roughness"].default_value = 0.4
    co = nodes.new("ShaderNodeTexCoord")
    g = noise(nodes, links, co.outputs["Object"], 260.0, 3, 0.5)
    folds = noise(nodes, links, co.outputs["Object"], 14.0, 2, 0.5)
    shade = tuple(c * (1 - weave) for c in color)
    col = mix_rgb(nodes, links, g, shade, color)
    col = mix_rgb(nodes, links, folds, tuple(c * 0.82 for c in color), col) if weave else col
    if trim is not None:
        sep = nodes.new("ShaderNodeSeparateXYZ")
        links.new(co.outputs["UV"], sep.inputs["Vector"])
        band = nodes.new("ShaderNodeMath")
        band.operation = "GREATER_THAN"
        links.new(sep.outputs["Y"], band.inputs[0])
        band.inputs[1].default_value = trim_from
        col = mix_rgb(nodes, links, band.outputs[0], col, trim)
    links.new(col, b.inputs["Base Color"])
    nrm = bump_from(nodes, links, folds, 0.25, 0.01)
    links.new(nrm, b.inputs["Normal"])
    return finalize(m, nt, b, nrm)


# palette of Ninji.png (sRGB) taken to linear and toned for the sun: teal 38C4C4, red E82818,
# orange F8A850, greys 595652 / 333232, white FFF6F6
COLORS = {
    "hair": (0.04, 0.5, 0.49), "band": (0.62, 0.022, 0.01), "plate": (0.95, 0.46, 0.13),
    "mask": (0.14, 0.133, 0.125), "suit": (0.17, 0.162, 0.152), "trousers": (0.06, 0.058, 0.055),
    "glove": (0.92, 0.4, 0.1), "eye": (0.95, 0.92, 0.92), "eye_glow": 0.6,
}
SKIN = (0.58, 0.36, 0.24)
DARK_EYE = (0.03, 0.025, 0.025)
# sect NPCs: the mask becomes the face (skin) with dark eyes, the gloves bare hands
PALETTES = {
    "ninji": {},
    # outer-court steward (Tap Dich): brown work clothes, bronze plate
    "chap_su": {"hair": (0.02, 0.018, 0.016), "band": (0.24, 0.13, 0.05), "plate": (0.5, 0.36, 0.14),
                "mask": SKIN, "suit": (0.26, 0.15, 0.07), "trousers": (0.08, 0.06, 0.045), "glove": SKIN,
                "eye": DARK_EYE, "eye_glow": 0.0},
    # outer-sect senior brother: sect blue, silver plate
    "su_huynh": {"hair": (0.015, 0.015, 0.02), "band": (0.05, 0.16, 0.42), "plate": (0.72, 0.74, 0.76),
                 "mask": SKIN, "suit": (0.06, 0.2, 0.46), "trousers": (0.03, 0.04, 0.08), "glove": SKIN,
                 "eye": DARK_EYE, "eye_glow": 0.0},
    # elder: silver hair, white robe, purple sash, gold plate
    "truong_lao": {"hair": (0.66, 0.66, 0.68), "band": (0.26, 0.07, 0.36), "plate": (0.9, 0.62, 0.18),
                   "mask": SKIN, "suit": (0.72, 0.7, 0.66), "trousers": (0.22, 0.08, 0.3), "glove": SKIN,
                   "eye": DARK_EYE, "eye_glow": 0.0},
}


def _npc(hair, band, plate, suit, trousers):
    return {"hair": hair, "band": band, "plate": plate, "mask": SKIN, "suit": suit, "trousers": trousers,
            "glove": SKIN, "eye": DARK_EYE, "eye_glow": 0.0}


BLACK_HAIR, GREY_HAIR = (0.015, 0.015, 0.02), (0.5, 0.5, 0.52)
GOLD, SILVER, BRONZE = (0.9, 0.62, 0.18), (0.72, 0.74, 0.76), (0.5, 0.36, 0.14)
PALETTES.update({
    # người trông coi các khu (NpcSetup.cs)
    "giao_dau": _npc(BLACK_HAIR, (0.4, 0.03, 0.02), SILVER, (0.03, 0.22, 0.18), (0.02, 0.05, 0.045)),     # võ đường Nội Môn
    "khi_cu": _npc((0.05, 0.03, 0.02), (0.18, 0.1, 0.05), (0.75, 0.38, 0.18), (0.09, 0.09, 0.1), (0.12, 0.07, 0.04)),
    "thu_cac": _npc(GREY_HAIR, (0.05, 0.15, 0.08), (0.25, 0.6, 0.4), (0.14, 0.2, 0.1), (0.05, 0.07, 0.04)),  # Tàng Thư Các
    "dong_tu": _npc(BLACK_HAIR, (0.3, 0.6, 0.25), GOLD, (0.45, 0.62, 0.4), (0.1, 0.16, 0.08)),          # Khu Trưởng Lão
    "dan_su": _npc(BLACK_HAIR, (0.8, 0.55, 0.12), GOLD, (0.6, 0.12, 0.04), (0.15, 0.04, 0.02)),         # Nhà Luyện Đan
    "chap_phap": _npc(BLACK_HAIR, (0.62, 0.02, 0.01), GOLD, (0.025, 0.025, 0.03), (0.04, 0.01, 0.01)),
    "chan_truyen": _npc(BLACK_HAIR, (0.85, 0.6, 0.15), (0.8, 0.85, 0.82), (0.6, 0.72, 0.82), (0.08, 0.12, 0.25)),
    "thu_thap": _npc((0.62, 0.62, 0.65), (0.02, 0.02, 0.025), SILVER, (0.12, 0.04, 0.18), (0.04, 0.02, 0.05)),
    "giao_tap": _npc(BLACK_HAIR, (0.02, 0.05, 0.2), SILVER, (0.05, 0.28, 0.36), (0.02, 0.06, 0.08)),     # Khu Học Tập
    "quan_su": _npc((0.03, 0.02, 0.02), (0.24, 0.13, 0.05), BRONZE, (0.18, 0.2, 0.26), (0.06, 0.06, 0.08)),
    "lao_tra": _npc((0.62, 0.6, 0.58), (0.5, 0.4, 0.25), (0.3, 0.18, 0.08), (0.42, 0.32, 0.18), (0.12, 0.09, 0.06)),
    "gac_cong": _npc(BLACK_HAIR, (0.05, 0.16, 0.42), SILVER, (0.1, 0.12, 0.14), (0.03, 0.04, 0.07)),
})
P = {**COLORS, **PALETTES[PALETTE]}
M = {
    "hair": mat_cloth("Hair", P["hair"], sheen=0.0, weave=0.06),
    "band": mat_cloth("Band", P["band"], sheen=0.3, weave=0.12),
    "plate": mat_plain("Plate", P["plate"], 0.3, metal=0.7),
    "mask": mat_cloth("Mask", P["mask"], sheen=0.3, weave=0.08),
    "suit": mat_cloth("Suit", P["suit"], sheen=0.35, weave=0.12),
    "trousers": mat_cloth("Trousers", P["trousers"], weave=0.12),
    "boot": mat_plain("Boots", (0.022, 0.022, 0.022), 0.5, coat=0.2),
    "glove": mat_cloth("Gloves", P["glove"], sheen=0.2, weave=0.06),
    "eye": mat_glow("Eyes", P["eye"], P["eye_glow"]),
    "ground": mat_plain("Ground", (0.33, 0.33, 0.3), 0.85),
}

# ---------------------------------------------------------------- armature
arm_data = bpy.data.armatures.new("rig")
arm = bpy.data.objects.new("rig", arm_data)
scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
BONES = {
    # name: (head, tail, parent) in rest pose; the character faces -Y, its left is +X. Chibi: head ~ half the height
    "hips": ((0, 0, 0.13), (0, 0, 0.2), None),
    "spine": ((0, 0, 0.2), (0, 0, 0.42), "hips"),
    "head": ((0, 0, 0.43), (0, 0, 0.85), "spine"),
    "band_tails": ((0.25, 0.035, 0.665), (0.37, 0.1, 0.64), "head"),
}
for side, sx in (("L", 1), ("R", -1)):
    BONES.update({
        f"upper_arm.{side}": ((sx * 0.14, 0, 0.385), (sx * 0.17, 0, 0.3), "spine"),
        f"forearm.{side}": ((sx * 0.17, 0, 0.3), (sx * 0.18, -0.01, 0.235), f"upper_arm.{side}"),
        f"thigh.{side}": ((sx * 0.062, 0, 0.145), (sx * 0.064, 0, 0.078), "hips"),
        f"shin.{side}": ((sx * 0.064, 0, 0.078), (sx * 0.065, 0.003, 0.03), f"thigh.{side}"),
        f"foot.{side}": ((sx * 0.065, 0.003, 0.03), (sx * 0.065, -0.06, 0.012), f"shin.{side}"),
    })
for name, (h, t, _) in BONES.items():
    eb = arm_data.edit_bones.new(name)
    eb.head, eb.tail, eb.roll = h, t, 0.0
for name, (_, _, parent) in BONES.items():
    if parent:
        arm_data.edit_bones[name].parent = arm_data.edit_bones[parent]
bpy.ops.object.mode_set(mode="OBJECT")

PARTS = []
CHAR = bpy.data.collections.new("character")
scene.collection.children.link(CHAR)


def add_mesh(name, verts, faces, mat, uvs=None, smooth=True, groups=None, bevel=0.0, solidify=0.0):
    """groups: bone name, or a list of {bone: weight} per vertex. uvs: {loop index: (u, v)}."""
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    if uvs is not None:
        layer = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li, vi in zip(poly.loop_indices, poly.vertices):
                layer.data[li].uv = uvs.get(li, (0.0, 0.0))
    for p in me.polygons:
        p.use_smooth = smooth
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    CHAR.objects.link(ob)
    ob.parent = arm
    if isinstance(groups, str):
        ob.vertex_groups.new(name=groups).add(range(len(verts)), 1.0, "REPLACE")
    elif groups:
        vgs = {}
        for vi, weights in enumerate(groups):
            for bone, w in weights.items():
                if w <= 0:
                    continue
                if bone not in vgs:
                    vgs[bone] = ob.vertex_groups.new(name=bone)
                vgs[bone].add([vi], w, "REPLACE")
    if solidify:
        so = ob.modifiers.new("solidify", "SOLIDIFY")
        so.thickness = solidify
        so.offset = 0.0
    if bevel:
        bv = ob.modifiers.new("bevel", "BEVEL")
        bv.width = bevel
        bv.segments = 3
    mod = ob.modifiers.new("rig", "ARMATURE")
    mod.object = arm
    PARTS.append(ob)
    return ob


def spow(v, p):
    return math.copysign(abs(v) ** p, v)


def lathe(name, rings, mat, bone, segs=20, cap_top=False, cap_bottom=False, center=(0.0, 0.0), weights=None, power=1.0):
    """rings: (z, rx, ry[, dy]) from top to bottom. UV v runs 0 (top) to 1 (bottom); the seam is at the back."""
    verts, faces, uv_loop = [], [], {}
    n = len(rings)
    for ring in rings:
        z, rx, ry = ring[:3]
        dy = ring[3] if len(ring) > 3 else 0.0
        for s in range(segs):
            a = math.pi / 2 + TAU * s / segs
            verts.append((center[0] + rx * spow(math.cos(a), power), center[1] + dy + ry * spow(math.sin(a), power), z))
    loop_uv = []
    for i in range(n - 1):
        for s in range(segs):
            s1 = (s + 1) % segs
            faces.append((i * segs + s, (i + 1) * segs + s, (i + 1) * segs + s1, i * segs + s1))
            u0, u1 = s / segs, (s + 1) / segs
            v0, v1 = i / (n - 1), (i + 1) / (n - 1)
            loop_uv += [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]
    if cap_top:
        faces.append(tuple(range(segs)))
        loop_uv += [(0.5, 0.0)] * segs
    if cap_bottom:
        faces.append(tuple(reversed([(n - 1) * segs + s for s in range(segs)])))
        loop_uv += [(0.5, 1.0)] * segs
    uvs = {li: uv for li, uv in enumerate(loop_uv)}
    groups = weights(verts) if weights else bone
    return add_mesh(name, verts, faces, mat, uvs=uvs, groups=groups)


def ellipsoid(name, center, radii, mat, bone, rings=10, segs=16, keep=None, power=1.0):
    """power < 1 gives a rounded box (superellipsoid); keep(d) filters faces by their unit direction d."""
    cx, cy, cz = center
    rx, ry, rz = radii
    verts = [(cx, cy, cz - rz)]
    dirs = [(0, 0, -1)]
    for r in range(1, rings):
        t = math.pi * r / rings
        for s in range(segs):
            a = TAU * s / segs
            d = (math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), -math.cos(t))
            dirs.append(d)
            verts.append((cx + rx * spow(d[0], power), cy + ry * spow(d[1], power), cz + rz * spow(d[2], power)))
    verts.append((cx, cy, cz + rz))
    dirs.append((0, 0, 1))
    faces = [(0, 1 + (s + 1) % segs, 1 + s) for s in range(segs)]
    for r in range(rings - 2):
        b0 = 1 + r * segs
        for s in range(segs):
            faces.append((b0 + s, b0 + (s + 1) % segs, b0 + segs + (s + 1) % segs, b0 + segs + s))
    top = len(verts) - 1
    b0 = 1 + (rings - 2) * segs
    faces += [(b0 + s, b0 + (s + 1) % segs, top) for s in range(segs)]
    if keep:
        faces = [f for f in faces if keep(Vector([sum(dirs[i][k] for i in f) / len(f) for k in range(3)]).normalized())]
    return add_mesh(name, verts, faces, mat, groups=bone)


def tube(name, points, radii, mat, bone, segs=8, flat=1.0):
    """Round tube along a polyline; radii is a number or one radius per point; flat < 1 squashes it into a blade."""
    if isinstance(radii, (int, float)):
        radii = [radii] * len(points)
    pts = [Vector(p) for p in points]
    verts, faces = [], []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        ref = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        u = t.cross(ref).normalized()
        v = t.cross(u).normalized() * flat
        for s in range(segs):
            a = TAU * s / segs
            verts.append(tuple(p + (u * math.cos(a) + v * math.sin(a)) * radii[i]))
    n = len(pts)
    for i in range(n - 1):
        for s in range(segs):
            s1 = (s + 1) % segs
            faces.append((i * segs + s, i * segs + s1, (i + 1) * segs + s1, (i + 1) * segs + s))
    faces.append(tuple(reversed(range(segs))))
    faces.append(tuple((n - 1) * segs + s for s in range(segs)))
    return add_mesh(name, verts, faces, mat, groups=bone)


def ribbon(name, points, widths, mat, bone, sides, thickness=0.006):
    """Flat cloth strip along a polyline; sides[i] is the direction of its width at point i."""
    verts, faces = [], []
    for p, w, side in zip(points, widths, sides):
        sv = Vector(side).normalized()
        verts += [tuple(Vector(p) - sv * w / 2), tuple(Vector(p) + sv * w / 2)]
    for i in range(len(points) - 1):
        faces.append((2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2))
    return add_mesh(name, verts, faces, mat, groups=bone, solidify=thickness)


def box(name, center, size, mat, bone, bevel=True):
    cx, cy, cz = center
    hx, hy, hz = (s / 2 for s in size)
    verts = [(cx + x * hx, cy + y * hy, cz + z * hz) for z in (-1, 1) for y in (-1, 1) for x in (-1, 1)]
    faces = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
    return add_mesh(name, verts, faces, mat, groups=bone, smooth=bevel, bevel=min(size) * 0.3 if bevel else 0.0)


def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- body
# legs and boots
for side, sx in (("L", 1), ("R", -1)):
    tube(f"thigh {side}", [(sx * 0.062, 0, 0.16), (sx * 0.064, 0, 0.078)], [0.047, 0.042], M["trousers"], f"thigh.{side}")
    tube(f"shin {side}", [(sx * 0.064, 0, 0.082), (sx * 0.065, 0.003, 0.035)], [0.04, 0.037], M["trousers"], f"shin.{side}")
    box(f"boot {side}", (sx * 0.065, -0.016, 0.022), (0.072, 0.1, 0.044), M["boot"], f"foot.{side}")


def suit_weights(verts):
    return [{"spine": smoothstep(0.17, 0.26, z), "hips": 1 - smoothstep(0.17, 0.26, z)} for _, _, z in verts]


# suit: short round body, closed at the neck
lathe("suit", [(0.448, 0.06, 0.05), (0.432, 0.112, 0.086), (0.4, 0.146, 0.106), (0.34, 0.153, 0.113),
               (0.26, 0.151, 0.112), (0.19, 0.149, 0.11), (0.13, 0.153, 0.113), (0.11, 0.151, 0.111)],
      M["suit"], "spine", segs=24, cap_top=True, weights=suit_weights)
tube("collar", [(0.075 * math.cos(a), 0.06 * math.sin(a), 0.44) for a in [TAU * k / 16 for k in range(17)]],
     0.016, M["trousers"], "spine", segs=6)
# red belt with an orange buckle
lathe("belt", [(0.258, 0.157, 0.117), (0.236, 0.159, 0.119), (0.214, 0.157, 0.117)], M["band"], "hips", segs=24)
box("buckle", (0, -0.12, 0.236), (0.056, 0.014, 0.042), M["plate"], "hips")

# arms with orange gloves
for side, sx in (("L", 1), ("R", -1)):
    tube(f"upper arm {side}", [(sx * 0.135, 0, 0.395), (sx * 0.17, 0, 0.3)], [0.047, 0.041], M["suit"], f"upper_arm.{side}")
    tube(f"forearm {side}", [(sx * 0.17, 0, 0.305), (sx * 0.18, -0.01, 0.25)], [0.04, 0.037], M["suit"], f"forearm.{side}")
    ellipsoid(f"glove {side}", (sx * 0.183, -0.012, 0.222), (0.041, 0.04, 0.043), M["glove"], f"forearm.{side}", rings=8, segs=12)

# head: a big rounded-box grey mask with two tall white eyes right under the headband (like the pixel face)
HEAD_P = 0.75
MASK_C, MASK_R = (0.0, 0.0, 0.625), (0.215, 0.2, 0.19)
ellipsoid("mask", MASK_C, MASK_R, M["mask"], "head", rings=16, segs=28, power=HEAD_P)


def on_mask_front(x, z):
    """y of the mask's front surface at (x, z)."""
    e = 2 / HEAD_P
    rest = 1 - abs(x / MASK_R[0]) ** e - abs((z - MASK_C[2]) / MASK_R[2]) ** e
    return MASK_C[1] - MASK_R[1] * max(rest, 0.0) ** (1 / e)


for sx in (1, -1):
    ellipsoid(f"eye {sx}", (sx * 0.082, on_mask_front(0.082, 0.572) + 0.004, 0.572), (0.03, 0.012, 0.056),
              M["eye"], "head", rings=8, segs=14)

# teal hair: a flat-topped helmet down to the band in front and over the back of the head,
# with blade-like locks swept across the top to the character's right, the biggest one jutting out front-right
HAIR_C, HAIR_R = (0.0, 0.015, 0.665), (0.235, 0.228, 0.17)
ellipsoid("hair cap", HAIR_C, HAIR_R, M["hair"], "head", rings=16, segs=28, power=HEAD_P,
          keep=lambda d: d.z > -0.05 or (d.y > 0.3 and d.z > -0.97) or (d.y > 0.05 and d.z > -0.45))
LOCKS = [
    # (points, radii, flat)
    ([(0.07, 0.03, 0.8), (-0.1, -0.04, 0.85), (-0.22, -0.09, 0.86), (-0.31, -0.12, 0.875)], [0.075, 0.07, 0.045, 0.005], 0.55),
    ([(0.12, 0.1, 0.79), (-0.07, 0.06, 0.83), (-0.2, 0.02, 0.83), (-0.29, 0.0, 0.82)], [0.07, 0.065, 0.04, 0.005], 0.5),
    ([(0.14, 0.17, 0.74), (-0.05, 0.16, 0.79), (-0.2, 0.14, 0.78), (-0.28, 0.13, 0.75)], [0.065, 0.06, 0.035, 0.005], 0.5),
    ([(0.06, 0.22, 0.68), (-0.1, 0.23, 0.7), (-0.24, 0.19, 0.67), (-0.3, 0.17, 0.64)], [0.055, 0.05, 0.03, 0.005], 0.55),
    ([(0.15, -0.1, 0.78), (0.0, -0.17, 0.79), (-0.13, -0.22, 0.765), (-0.2, -0.25, 0.74)], [0.05, 0.045, 0.03, 0.005], 0.5),
]
for k, (pts, radii, flat) in enumerate(LOCKS):
    tube(f"hair lock {k}", pts, radii, M["hair"], "head", segs=10, flat=flat)

# red headband with an orange plate in front, knotted on the character's left with two tails
lathe("headband", [(0.692, 0.245, 0.235, 0.012), (0.665, 0.25, 0.24, 0.012), (0.638, 0.247, 0.237, 0.012)],
      M["band"], "head", segs=32, power=HEAD_P)
box("headband plate", (0, -0.232, 0.665), (0.12, 0.012, 0.04), M["plate"], "head")
ellipsoid("headband knot", (0.252, 0.035, 0.665), (0.026, 0.03, 0.03), M["band"], "head", rings=6, segs=10)
ribbon("headband tail a", [(0.26, 0.04, 0.674), (0.315, 0.07, 0.69), (0.375, 0.1, 0.676)], [0.042, 0.042, 0.032],
       M["band"], "band_tails", sides=[(0, 0, 1)] * 3, thickness=0.008)
ribbon("headband tail b", [(0.26, 0.04, 0.656), (0.305, 0.08, 0.632), (0.345, 0.115, 0.6)], [0.038, 0.037, 0.03],
       M["band"], "band_tails", sides=[(0, 0.3, 1)] * 3, thickness=0.008)

# ---------------------------------------------------------------- poses
POSE_BONES = arm.pose.bones


def rot(name, rx=0.0, ry=0.0, rz=0.0):
    """Rotate a bone about the character's rest axes (X: left/right, Y: back, Z: up)."""
    pb = POSE_BONES[name]
    r = Matrix.Rotation(rz, 3, "Z") @ Matrix.Rotation(ry, 3, "Y") @ Matrix.Rotation(rx, 3, "X")
    b = pb.bone.matrix_local.to_3x3()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = (b.inverted() @ r @ b).to_quaternion()


def reset_pose():
    for pb in POSE_BONES:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)
    arm.location.z = 0.0


def pose_idle():
    reset_pose()
    for side, sx in (("L", 1), ("R", -1)):
        rot(f"upper_arm.{side}", 0.05, -sx * 0.12)
        rot(f"forearm.{side}", -0.2)
    rot("band_tails", -0.15, 0.0, 0.1)


def pose_run(k):
    """Run cycle, k = 0..RUN_FRAMES-1. Forward is -Y: forward swings of downward bones are negative X rotations."""
    reset_pose()
    p = TAU * k / RUN_FRAMES
    for side, sx, ph in (("L", 1, p), ("R", -1, p + math.pi)):
        s, c = math.sin(ph), math.cos(ph)
        thigh = -0.8 * s
        knee = 0.1 + 1.25 * max(0.0, c) ** 1.2
        rot(f"thigh.{side}", thigh, -sx * 0.03)
        rot(f"shin.{side}", knee)
        rot(f"foot.{side}", -0.45 * thigh - 0.4 * knee + 0.2 * max(0.0, -s))
        rot(f"upper_arm.{side}", 0.75 * s, -sx * 0.2)
        rot(f"forearm.{side}", -1.1 + 0.2 * s)
    rot("hips", 0.04, 0.0, 0.12 * math.sin(p))
    rot("spine", 0.1, 0.0, -0.18 * math.sin(p))
    rot("head", -0.05 + 0.03 * math.cos(2 * p), 0.0, 0.06 * math.sin(p))
    rot("band_tails", 0.15 * math.sin(2 * p + 1.0), 0.0, 0.55 + 0.15 * math.sin(2 * p))
    arm.location.z = 0.028 * (1 - math.cos(2 * p)) / 2


DIRECTIONS = [("down", 0.0), ("up", math.pi), ("left", -math.pi / 2), ("right", math.pi / 2)]
FRAMES = [("idle", None)] + ([] if IDLE_ONLY else [(f"run_{k}", k) for k in range(RUN_FRAMES)])


def apply_frame(direction_angle, frame):
    if frame is None:
        pose_idle()
    else:
        pose_run(frame)
    arm.rotation_euler = (0, 0, direction_angle)
    bpy.context.view_layer.update()


# ---------------------------------------------------------------- ground, light, camera
gme = bpy.data.meshes.new("ground")
GS = 20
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

cam_data = bpy.data.cameras.new("cam")
cam_data.type = "ORTHO"
cam_data.sensor_fit = "HORIZONTAL"
cam = bpy.data.objects.new("cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
elev = CAM_ELEVATION
forward = Vector((0, math.cos(elev), -math.sin(elev)))
# a ground point whose projection is the cell centre: screen y of a ground point = y * sin(elevation)
target = Vector((CELL_CENTER[0], CELL_CENTER[1] / math.sin(elev), 0))
cam.location = target - forward * 30
cam.rotation_euler = (math.pi / 2 - elev, 0, 0)
cam_data.ortho_scale = CELL_W
cam_data.clip_end = 100
RES_X, RES_Y = int(round(CELL_W * PPU)), int(round(CELL_H * PPU))
scene.render.resolution_x, scene.render.resolution_y = RES_X, RES_Y
scene.render.resolution_percentage = 100
bpy.context.view_layer.update()
foot = world_to_camera_view(scene, cam, Vector((0, 0, 0)))
PIVOT = (foot.x, foot.y)

# ---------------------------------------------------------------- render


def render(path, fmt="PNG"):
    s = scene.render.image_settings
    s.file_format = fmt
    if fmt == "PNG":
        s.color_mode, s.color_depth, s.compression = "RGBA", "8", 15
    else:
        s.color_mode, s.color_depth = "RGBA", "32"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def load_rgba(path, raw=True):
    img = bpy.data.images.load(path)
    if raw:
        img.colorspace_settings.name = "Non-Color"
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(h, w, 4)[::-1]          # top row first


def normal_from_exr(path):
    px = load_rgba(path, raw=False)
    a = px[..., 3:4]
    rgb = np.where(a > 1e-4, px[..., :3] / np.maximum(a, 1e-4), 0.5)
    n = rgb * 2 - 1
    n[..., 2] *= -1          # Cycles camera space looks along +Z; Unity wants +Z towards the viewer
    n[..., 2] = np.where(a[..., 0] > 1e-4, n[..., 2], 1.0)
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
    return np.concatenate([n * 0.5 + 0.5, np.ones_like(a)], axis=2)


def write_png(path, rgba):
    h, w, _ = rgba.shape
    data = (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(h))

    def chunk(tag, payload):
        return struct.pack(">I", len(payload)) + tag + payload + struct.pack(">I", zlib.crc32(tag + payload) & 0xFFFFFFFF)

    with open(path, "wb") as fh:
        fh.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                 + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


cols, rows = len(FRAMES), len(DIRECTIONS)
sheet_w, sheet_h = cols * RES_X, rows * RES_Y
color_sheet = np.zeros((sheet_h, sheet_w, 4), np.float32)
normal_sheet = np.zeros((sheet_h, sheet_w, 4), np.float32)
normal_sheet[..., :3] = (0.5, 0.5, 1.0)
normal_sheet[..., 3] = 1.0
frames_meta = []

# black outline round the character, like the pixel art (colour pass only)
scene.render.use_freestyle = True
scene.render.line_thickness_mode = "ABSOLUTE"
scene.render.line_thickness = OUTLINE_PX
view_layer = scene.view_layers[0]
view_layer.use_freestyle = True
fs = view_layer.freestyle_settings
lineset = fs.linesets[0] if len(fs.linesets) else fs.linesets.new("outline")
lineset.select_by_visibility = True
lineset.visibility = "VISIBLE"
lineset.select_by_edge_types = True
lineset.select_silhouette = True
lineset.select_border = True
lineset.select_external_contour = True
lineset.select_crease = False
lineset.select_by_collection = True
lineset.collection = CHAR
if lineset.linestyle is None:
    lineset.linestyle = bpy.data.linestyles.new("outline")
lineset.linestyle.color = (0.02, 0.02, 0.025)
lineset.linestyle.thickness = OUTLINE_PX

# colour with the ground shadow baked in (ground is a shadow catcher)
set_mode("color")
ground.is_shadow_catcher = True
ground.visible_camera = True
for r, (dname, angle) in enumerate(DIRECTIONS):
    for c, (fname, frame) in enumerate(FRAMES):
        apply_frame(angle, frame)
        path = os.path.join(TMP, f"{dname}_{fname}.png")
        render(path)
        color_sheet[r * RES_Y:(r + 1) * RES_Y, c * RES_X:(c + 1) * RES_X] = load_rgba(path)
        frames_meta.append({"name": f"{dname}_{fname}",
                            "rect": [c * RES_X, sheet_h - (r + 1) * RES_Y, RES_X, RES_Y]})

# normals: emission only, ground hidden, no outline
scene.render.use_freestyle = False
set_mode("normal")
ground.is_shadow_catcher = False
ground.visible_camera = False
scene.cycles.use_denoising = False
scene.cycles.samples = 16 if FINAL else 4
for r, (dname, angle) in enumerate(DIRECTIONS):
    for c, (fname, frame) in enumerate(FRAMES):
        apply_frame(angle, frame)
        path = os.path.join(TMP, f"{dname}_{fname}_normal.exr")
        render(path, "OPEN_EXR")
        normal_sheet[r * RES_Y:(r + 1) * RES_Y, c * RES_X:(c + 1) * RES_X] = normal_from_exr(path)

write_png(os.path.join(OUT, f"{NAME}_Color.png"), color_sheet)
write_png(os.path.join(OUT, f"{NAME}_Normal.png"), normal_sheet)

meta = {
    "ppu": PPU,
    "cell": [RES_X, RES_Y],
    "pivot": list(PIVOT),
    "cameraElevationDeg": math.degrees(CAM_ELEVATION),
    "directions": [d for d, _ in DIRECTIONS],
    "runFrames": RUN_FRAMES,
    "frames": frames_meta,
}
with open(os.path.join(OUT, f"{NAME}.json"), "w", encoding="utf-8") as fh:
    json.dump(meta, fh, indent=2)
if FINAL:
    for f in os.listdir(TMP):
        os.remove(os.path.join(TMP, f))
    os.rmdir(TMP)
print("DONE", RES_X, RES_Y, "pivot", PIVOT)
