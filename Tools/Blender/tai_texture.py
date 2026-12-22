"""Tải bộ texture ảnh chụp thật (giấy phép CC0, Poly Haven) cho cảnh thế giới mở.

    "C:/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" Tools/Blender/tai_texture.py

Ghi vào Tools/Blender/texture/<mã>/ (không đưa vào git): ảnh màu, ảnh pháp tuyến (kiểu OpenGL), ảnh độ nhám, bản 1K
dạng JPG, kèm texture/info.json ghi cỡ thật của mỗi tấm (mét). Tệp nào đã có và đúng md5 thì bỏ qua.

Bản 1K là đủ: ô nền chỉ có 64 điểm ảnh mỗi mét, mỗi tấm texture phủ 1–2,4 m nên đã có 400–1000 điểm ảnh mỗi mét.
Thêm texture: thêm một dòng vào TEXTURES (mã lấy trên polyhaven.com) rồi chạy lại. the_gioi_anh.py dùng các tệp này.
"""
import hashlib
import json
import os
import sys
import urllib.request

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "texture")
API = "https://api.polyhaven.com"
AGENT = "texture-fetch/1.0"
RES = "1k"
MAPS = {"diff": "Diffuse", "nor": "nor_gl", "rough": "Rough"}

TEXTURES = {
    "dirt_floor": "đất nện sân trại",
    "forest_floor": "nền rừng, lá mục",
    "forrest_ground_01": "đất có cỏ dưới thảm cỏ",
    "rock_face": "vách đá, đá tảng",
    "snow_02": "tuyết",
    "cracked_red_ground": "đất đỏ nứt (Huyết Thú Nguyên)",
    "burned_ground_01": "đất cháy (Yêu Vương Điện)",
    "gravel_floor": "sỏi (bãi mỏ)",
    "brown_mud_02": "bùn ruộng",
    "monastery_stone_floor": "sàn đá cũ (đền, điện)",
    "medieval_blocks_02": "tường đá khối cổ",
    "wood_planks": "ván gỗ",
    "bark_brown_02": "vỏ cây, gỗ tròn",
    "thatch_roof_angled": "mái tranh",
    "rough_linen": "vải lều",
    "sand_01": "cát",
}


def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": AGENT})
    with urllib.request.urlopen(req, timeout=60) as r:
        return r.read()


def md5(path):
    with open(path, "rb") as fh:
        return hashlib.md5(fh.read()).hexdigest()


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    os.makedirs(ROOT, exist_ok=True)
    index = json.loads(get(f"{API}/assets?t=textures"))
    info, total = {}, 0
    for tid, role in TEXTURES.items():
        if tid not in index:
            raise SystemExit(f"Poly Haven không có texture '{tid}'.")
        files = json.loads(get(f"{API}/files/{tid}"))
        out = os.path.join(ROOT, tid)
        os.makedirs(out, exist_ok=True)
        entry = {"role": role, "size_m": [d / 1000.0 for d in index[tid]["dimensions"]], "maps": {}}
        for key, api_key in MAPS.items():
            f = files[api_key][RES]["jpg"]
            path = os.path.join(out, f"{tid}_{key}_{RES}.jpg")
            if not (os.path.exists(path) and md5(path) == f["md5"]):
                data = get(f["url"])
                if hashlib.md5(data).hexdigest() != f["md5"]:
                    raise SystemExit(f"Sai md5 khi tải {f['url']}")
                with open(path, "wb") as fh:
                    fh.write(data)
                total += len(data)
            entry["maps"][key] = os.path.relpath(path, ROOT).replace("\\", "/")
        info[tid] = entry
        print(f"[texture] {tid}: {role}, {entry['size_m'][0]:.2f} m", flush=True)
    with open(os.path.join(ROOT, "info.json"), "w", encoding="utf-8") as fh:
        json.dump(info, fh, ensure_ascii=False, indent=1)
    print(f"[texture] xong, tải mới {total / 1e6:.1f} MB vào {ROOT}", flush=True)


if __name__ == "__main__":
    sys.exit(main())
