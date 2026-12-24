"""Export the existing Blender instance origins, without baking new map tiles.

From the Unity project root run
blender -b --factory-startup -P Tools/Blender/tong_mon_nature.py -- --no-grass
then node Tools/SectNature.mjs
"""
import json
from pathlib import Path
import sys

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder))
import tong_mon as world

if "--no-grass" not in sys.argv:
    sys.argv.append("--no-grass")
world.build()
origins = []
for obj in world.OCCLUDERS:
    if obj.instance_type != "COLLECTION":
        continue
    key = obj.name.split(" (")[0]
    kind = key.rstrip("0123456789 ").lower()
    if kind not in ("pine", "green", "willow", "maple", "cherry", "bamboogrove", "bụi", "đá"):
        continue
    if kind == "bụi":
        kind = "blossom" if key.endswith("3") else "shrub"
    if kind == "đá":
        kind = "rock"
    matrix = obj.matrix_world
    origins.append([int(obj["oid"]), kind, *[round(v, 4) for v in matrix.translation], round(matrix.to_scale().x, 4)])
out = folder.parents[1] / "Logs" / "SectNature.json"
out.parent.mkdir(exist_ok=True)
out.write_text(json.dumps(sorted(origins), ensure_ascii=False), encoding="utf-8")
print(f"Exported {len(origins)} origins to {out}")
