"""Project the authored water outlines and decoration positions for the pixel shore.
blender -b --factory-startup -P Tools/Blender/tong_mon_shore.py
node Tools/SectWater.mjs
"""
from pathlib import Path
import sys
import json
import math

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder))
import tong_mon as world

parts, layout = world.T, world.L
world.K.begin(False)
out = {"water": [], "stones": [], "pads": [], "lotus": [], "bridges": []}


def view(x, y, z):
    return [round(x, 5), round(y * .5 + z * math.sqrt(.75), 5)]


# Record the same procedural placements and RNG order as the map. Nothing
# from the scene is saved, and the gameplay collision export is untouched.
def record_rock(name, origin, size, *args, **kwargs):
    out["stones"].append([*view(*origin), round(size[0], 4)])


def record_pad(name, centre, radius, z0, z1, *args, **kwargs):
    out["pads"].append([*view(*centre, z1), round(radius, 4)])


def record_flower(name, origin, *args, **kwargs):
    out["lotus"].append(view(*origin))


def record_surface(name, points, z, material):
    if name.endswith(" nước"):
        out["water"].append([view(*pt, z) for pt in points])


parts.blob, parts.rock_foot = record_rock, lambda rock: None
parts.cyl, parts.K.flower, parts.flat_poly = record_pad, record_flower, record_surface
for i, (name, path, width) in enumerate(layout.STREAMS):
    z, paved = world.stream_level(path, layout.ground_z(*path[len(path) // 2]))
    parts.stream(name, path, width, z, seed=i, paved=paved)
for i, (name, x, y, rx, ry, count) in enumerate(layout.PONDS):
    z, paved = world.pond_level(x, y)
    parts.pond(name, x, y, rx, ry, z, 10 + i, count, paved)
for name, x, y, angle, length, width in layout.PLANK_BRIDGES:
    assert angle == 0
    level = layout.ground_z(x, y) + (.18 if "Thủy Tạ" in name else .08)
    out["bridges"].append([*view(x, y, level + .115), length, width])
assert len(out["water"]) == 10 and len(out["pads"]) == 66
target = folder.parents[1] / "Logs" / "SectShore.json"
target.parent.mkdir(exist_ok=True)
target.write_text(json.dumps(out), encoding="utf-8")
print({key: len(value) for key, value in out.items()})
