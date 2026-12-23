"""Texture ảnh chụp thật (CC0, Poly Haven) cho cảnh thế giới mở. Ảnh tải bằng tai_texture.py vào Tools/Blender/texture.

Ảnh chụp không thay màu của cảnh: màu lớn (sắc cỏ từng vùng, đất đỏ, tuyết...) vẫn tính bằng code như trước, ảnh chỉ
góp phần chi tiết nhỏ (hạt đất, sỏi, thớ gỗ, vân đá, sợi rơm). Cách làm: chia ảnh cho màu trung bình của chính nó
thành "tỉ lệ chi tiết" quanh 1, nhân vào màu cũ theo độ đậm k, và lấy độ sáng của ảnh làm gồ ghề (bump) chồng lên
bump cũ. Mỗi chỗ lấy ảnh hai lần ở hai cỡ, hai góc xoay khác nhau rồi trộn theo nhiễu lớn, để mặt đất rộng không lộ
ô ảnh lặp lại.

Chỉ cảnh thế giới dùng (the_gioi_dat.ground_material và upgrade_objects() gọi từ the_gioi.build): chất liệu chung của
tông môn không đổi, nên ô nền tông môn render lại từng phần vẫn khớp ô cũ.
"""
import json
import os

import bpy
import numpy as np

import sect_kit as K

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "texture")
_INFO = {}
_IMG = {}

# Vật liệu của vật dựng (nhà, đồ, đá...) nhận ảnh theo tên: (chữ trong tên, mã ảnh, độ đậm, cỡ tấm ảnh nhân thêm).
# Quy tắc đầu tiên khớp thì dùng; tên có chữ trong SKIP thì bỏ qua (lá, nước, đồ phát sáng, kim loại, mái ngói).
RULES = [
    ("bark", "bark_brown_02", 0.75, 1.0), ("log", "bark_brown_02", 0.7, 1.0), ("trunk", "bark_brown_02", 0.7, 1.0),
    ("thatch", "thatch_roof_angled", 0.75, 1.6), ("straw", "thatch_roof_angled", 0.6, 1.2),
    ("hay", "thatch_roof_angled", 0.6, 1.2),
    ("canvas", "rough_linen", 0.45, 2.0), ("cloth", "rough_linen", 0.4, 2.0),
    ("plank", "wood_planks", 0.45, 1.0), ("wood", "wood_planks", 0.4, 1.0), ("timber", "wood_planks", 0.4, 1.0),
    ("beam", "wood_planks", 0.4, 1.0), ("crate", "wood_planks", 0.45, 1.0), ("post", "wood_planks", 0.35, 1.0),
    ("ruin", "medieval_blocks_02", 0.35, 1.0), ("aged", "medieval_blocks_02", 0.35, 1.0),
    ("flag", "monastery_stone_floor", 0.45, 1.0), ("temple", "monastery_stone_floor", 0.45, 1.0),
    ("rock", "rock_face", 0.6, 0.8), ("stone", "rock_face", 0.45, 0.6), ("cliff", "rock_face", 0.6, 1.0),
    ("boulder", "rock_face", 0.6, 0.8), ("kerb", "rock_face", 0.4, 0.6), ("ledge", "rock_face", 0.4, 0.6),
    ("block", "rock_face", 0.4, 0.6), ("slab", "rock_face", 0.35, 0.6), ("basalt", "rock_face", 0.6, 0.8),
    ("bone", "rock_face", 0.25, 0.3),
    ("earth", "dirt_floor", 0.6, 1.0), ("soil", "dirt_floor", 0.6, 1.0), ("dyke", "dirt_floor", 0.55, 1.0),
    ("bank", "brown_mud_02", 0.55, 1.0), ("mud", "brown_mud_02", 0.6, 1.0), ("sand", "sand_01", 0.55, 1.0),
    ("gravel", "gravel_floor", 0.6, 1.0), ("ore", "gravel_floor", 0.5, 0.6),
    ("deck", "wood_planks", 0.45, 1.0), ("board", "wood_planks", 0.4, 1.0), ("bucket", "wood_planks", 0.4, 0.6),
    ("shelf", "wood_planks", 0.4, 1.0), ("hive", "wood_planks", 0.45, 0.8), ("shaft", "wood_planks", 0.3, 0.5),
    ("twig", "bark_brown_02", 0.5, 0.5), ("footing", "rock_face", 0.4, 0.6), ("cheek", "rock_face", 0.4, 0.6),
    ("base", "rock_face", 0.35, 0.6), ("paving", "monastery_stone_floor", 0.45, 1.0),
    ("sack", "rough_linen", 0.45, 2.0), ("coat", "rough_linen", 0.4, 2.0),
]
# xét trước danh sách bỏ qua (tên có chữ trùng từ bỏ qua: tà vẹt ray, nóc rơm)
FIRST = [("railtie", "wood_planks", 0.5, 1.0), ("strawridge", "thatch_roof_angled", 0.6, 1.2)]
# tiền tố bỏ đi trước khi xét ("BridgePlank" không phải "ridge", "CrystalRock" là đá quanh tinh thể)
PREFIX = ("bridge", "crystalbed", "crystal")
SKIP = ("leaf", "grass", "blade", "moss", "ivy", "water", "foam", "glow", "crystal", "gem", "jade", "gold", "iron",
        "flame", "ember", "lava", "lantern", "paper", "rune", "talisman", "ink", "shadow", "inside", "roof", "tile",
        "ridge", "lacquer", "pearl", "relic", "petal", "flower", "mushroom", "cap", "fern", "frond", "spirit", "ward",
        "rope", "char", "plaster", "frieze", "gable", "pollen", "lotus", "rail", "metal", "copper", "bronze")


def info():
    if not _INFO:
        path = os.path.join(ROOT, "info.json")
        if not os.path.exists(path):
            raise SystemExit("Chưa có texture ảnh chụp: chạy Tools/Blender/tai_texture.py trước (xem README).")
        with open(path, encoding="utf-8") as fh:
            _INFO.update(json.load(fh))
    return _INFO


def image(tid):
    """Ảnh màu của texture tid: (ảnh Blender, màu trung bình tuyến tính, cỡ tấm ảnh m)."""
    if tid not in _IMG:
        meta = info()[tid]
        img = bpy.data.images.load(os.path.join(ROOT, meta["maps"]["diff"]), check_existing=True)
        img.colorspace_settings.name = "sRGB"
        px = np.empty(img.size[0] * img.size[1] * 4, np.float32)
        img.pixels.foreach_get(px)
        rgb = px.reshape(-1, 4)[:, :3]
        lin = np.where(rgb <= 0.04045, rgb / 12.92, ((rgb + 0.055) / 1.055) ** 2.4)
        _IMG[tid] = (img, np.maximum(lin.mean(0), 1e-3), float(meta["size_m"][0]))
    return _IMG[tid]


def _sample(nodes, links, vec, img, scale, rot, offset, box):
    mp = nodes.new("ShaderNodeMapping")
    links.new(vec, mp.inputs["Vector"])
    mp.inputs["Location"].default_value = (offset, offset * 0.61, 0.0)
    mp.inputs["Rotation"].default_value = (0.0, 0.0, rot)
    mp.inputs["Scale"].default_value = (scale, scale, scale)
    tx = nodes.new("ShaderNodeTexImage")
    tx.image = img
    tx.interpolation = "Cubic"
    if box:
        tx.projection = "BOX"
        tx.projection_blend = 0.3
    links.new(mp.outputs[0], tx.inputs["Vector"])
    return tx.outputs["Color"]


def detail(nodes, links, vec, tid, size_mul=1.0, box=False):
    """Tỉ lệ chi tiết (màu, quanh 1) và độ cao gồ ghề (0..1 quanh 0.5) của ảnh tid lấy theo toạ độ vec (mét)."""
    img, mean, size = image(tid)
    s = 1.0 / (size * size_mul)
    a = _sample(nodes, links, vec, img, s, 0.0, 0.0, box)
    b = _sample(nodes, links, vec, img, s * 0.71, 0.83, 0.37, box)
    nz = nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 0.09 / max(0.3, size_mul)
    nz.inputs["Detail"].default_value = 2.0
    links.new(vec, nz.inputs["Vector"])
    fac = K.ramp(nodes, links, nz.outputs["Fac"], 0.42, 0.58)
    mixed = K.mix_rgb(nodes, links, fac, a, b)
    ratio = nodes.new("ShaderNodeVectorMath")
    ratio.operation = "MULTIPLY"
    links.new(mixed, ratio.inputs[0])
    ratio.inputs[1].default_value = tuple(float(1.0 / c) for c in mean)
    bw = nodes.new("ShaderNodeRGBToBW")
    links.new(mixed, bw.inputs[0])
    return ratio.outputs[0], bw.outputs[0]


def apply(nodes, links, color, ratio, k):
    """Màu `color` (socket hoặc bộ số) nhân với tỉ lệ chi tiết theo độ đậm k (socket hoặc số)."""
    mx = nodes.new("ShaderNodeMix")
    mx.data_type = "RGBA"
    mx.blend_type = "MULTIPLY"
    mx.clamp_result = False
    if isinstance(k, (int, float)):
        mx.inputs[0].default_value = k
    else:
        links.new(k, mx.inputs[0])
    a, b = K.sock(mx, "A", "RGBA"), K.sock(mx, "B", "RGBA")
    if isinstance(color, tuple):
        a.default_value = color + (1,) if len(color) == 3 else color
    else:
        links.new(color, a)
    links.new(ratio, b)
    return [o for o in mx.outputs if o.type == "RGBA"][0]


def bump(nodes, links, height, strength, distance, normal=None):
    bp = nodes.new("ShaderNodeBump")
    bp.inputs["Strength"].default_value = strength
    bp.inputs["Distance"].default_value = distance
    links.new(height, bp.inputs["Height"])
    if normal is not None:
        links.new(normal, bp.inputs["Normal"])
    return bp.outputs["Normal"]


# ------------------------------------------------------------------ vật dựng

def _rule(name):
    low = name.lower()
    for key, tid, k, size_mul in FIRST:
        if key in low:
            return tid, k, size_mul
    for p in PREFIX:
        if low.startswith(p) and len(low) > len(p):
            low = low[len(p):]
            break
    if any(s in low for s in SKIP):
        return None
    for key, tid, k, size_mul in RULES:
        if key in low:
            return tid, k, size_mul
    return None


def upgrade_objects():
    """Thêm chi tiết ảnh chụp vào vật liệu của mọi vật dựng trong cảnh (trừ đất, đã có sẵn). Trả về số vật liệu đã
    sửa và tên những vật liệu không khớp quy tắc nào (để thêm quy tắc khi cần)."""
    done, skipped = [], []
    for m in bpy.data.materials:
        if not m.use_nodes or m.node_tree is None or m.get("photo") or m.name.startswith("WorldGround"):
            continue
        nt = m.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            continue
        if bsdf.inputs["Metallic"].default_value > 0.5 or bsdf.inputs["Emission Strength"].default_value > 0.0 \
                or bsdf.inputs["Emission Strength"].is_linked:
            continue
        rule = _rule(m.name.split(".")[0])
        if rule is None:
            skipped.append(m.name)
            continue
        tid, k, size_mul = rule
        nodes, links = nt.nodes, nt.links
        vec = nodes.new("ShaderNodeTexCoord").outputs["Object"]
        ratio, height = detail(nodes, links, vec, tid, size_mul, box=True)
        base = bsdf.inputs["Base Color"]
        src = base.links[0].from_socket if base.is_linked else tuple(base.default_value)
        links.new(apply(nodes, links, src, ratio, k), base)
        nrm_in = bsdf.inputs["Normal"]
        old = nrm_in.links[0].from_socket if nrm_in.is_linked else None
        new = bump(nodes, links, height, 0.35 * k, 0.012, old)
        links.new(new, nrm_in)
        # lớp pháp tuyến (K.finalize) đọc cùng socket: nối lại cho khớp
        for n in nt.nodes:
            if n.type == "VECT_TRANSFORM" and n.inputs["Vector"].is_linked and old is not None \
                    and n.inputs["Vector"].links[0].from_socket == old:
                links.new(new, n.inputs["Vector"])
        m["photo"] = tid
        done.append(m.name)
    return done, skipped
