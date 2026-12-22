"""Hậu kỳ màu "tươi sáng mà vẫn thật" cho ô nền đã render (người dùng chọn 22/12/2026, thay cho kiểu anime trộn pixel).

Chỉ chỉnh màu và độ rõ, không làm mờ, không gom khối, không viền: nâng vùng tối, cỏ lá từ xanh ô liu sang xanh lá tươi,
đậm màu vừa phải, nước trong hơn, chỗ sáng hơi ấm, bóng hơi lam, tương phản nhẹ, rõ nét thêm một chút.
Chỉ đổi ảnh màu A_, B_ (cùng một cách, nên vật che mờ đi không lộ chỗ khác màu); D_, O_, L_, M_ giữ nguyên.
Phần làm rõ nét lấy 8 px mép từ ô bên cạnh, nên chỗ nối hai ô không lộ.

LUÔN chạy trên ô GỐC vừa render, không chạy lại trên ô đã hậu kỳ (màu bị đẩy hai lần). Ô gốc của thế giới là thư mục
render (Logs/TheGioi_Render), của tông môn giữ ở Logs/TongMon_Goc/Tiles.

Cách chạy (Blender headless):
  blender -b --factory-startup --python Tools/Blender/phong_cach.py -- ve <gốc vào> <gốc ra> [--muc=1] [--only=r_c,...]
  blender -b --factory-startup --python Tools/Blender/phong_cach.py -- ban_do <ảnh vào> <ảnh ra> [--muc=1]
<gốc vào> là một thư mục ô (có A_*.jpg) hoặc thư mục chứa nhiều <vùng>/Tiles (cả thế giới là một bộ ô: mép lấy từ ô
của vùng bên cạnh); ô ra ghi theo đúng đường dẫn tương đối dưới <gốc ra>. --muc là độ mạnh (0 = như gốc).
ban_do: ảnh bản đồ M, đổi màu như ô nền nhưng không làm rõ nét. tong_mon.py (data) và the_gioi.py (map) gọi sẵn
map_style khi xuất ảnh bản đồ.
"""
import bpy
import glob
import os
import sys
import time

import numpy as np

MUC = 1.0           # độ mạnh mặc định
QUALITY = 92        # JPEG của ô nền (như ảnh render gốc; phần làm rõ nét đã làm tệp lớn hơn gốc khoảng 20%)
EDGE = 8            # mép lấy từ ô bên cạnh (đủ cho phần làm rõ nét, bán kính 4 px)


def load_rgb(path):
    """Ảnh 8 bit → mảng float (hàng 0 = mép dưới, như Blender)."""
    im = bpy.data.images.load(os.path.abspath(path))      # Blender không đọc được đường dẫn tương đối
    w, h = im.size
    buf = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(buf)
    bpy.data.images.remove(im)
    return np.ascontiguousarray(buf.reshape(h, w, 4)[:, :, :3])


def save_jpg(px, path, quality=QUALITY):
    path = os.path.abspath(path)
    h, w = px.shape[:2]
    img = bpy.data.images.new("ra", w, h, alpha=False)
    rgba = np.concatenate([np.clip(px, 0, 1), np.ones((h, w, 1), np.float32)], -1)
    img.pixels.foreach_set(rgba.astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "JPEG"
    img.save(quality=quality)
    bpy.data.images.remove(img)
    if not os.path.exists(path):
        raise RuntimeError(f"không ghi được {path}")


def lum(c):
    return c[..., 0] * 0.2126 + c[..., 1] * 0.7152 + c[..., 2] * 0.0722


def box(img, r):
    """Trung bình ô vuông (2r+1) quanh mỗi điểm (tích phân ảnh, mép kéo dài)."""
    pad = np.pad(img, ((r + 1, r), (r + 1, r)), mode="edge")
    s = pad.cumsum(0, dtype=np.float64).cumsum(1)
    k = 2 * r + 1
    return ((s[k:, k:] - s[:-k, k:] - s[k:, :-k] + s[:-k, :-k]) / (k * k)).astype(np.float32)


def rgb2hsv(c):
    r, g, b = c[..., 0], c[..., 1], c[..., 2]
    mx, mn = c.max(-1), c.min(-1)
    d = mx - mn + 1e-6
    h = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    s = np.where(mx > 1e-6, (mx - mn) / (mx + 1e-6), 0)
    return h.astype(np.float32), s.astype(np.float32), mx


def hsv2rgb(h, s, v):
    k = lambda n: (n + h / 60) % 6
    f = lambda n: v - v * s * np.clip(np.minimum(k(n), 4 - k(n)), 0, 1)
    return np.stack([f(5), f(3), f(1)], -1).astype(np.float32)


def fresh(c, t=MUC, sharpen=True):
    """Tươi sáng mà vẫn thật. t: độ mạnh (0 = như gốc)."""
    c = np.clip(c, 0, 1) ** (1 - 0.24 * t) * (1 + 0.04 * t)              # nâng vùng tối, sáng lên chút
    h, s, v = rgb2hsv(np.clip(c, 0, 1))
    green = np.clip(1 - np.abs(h - 80) / 45, 0, 1) * np.clip(s * 4, 0, 1)  # cỏ, lá (xanh ô liu quanh 65°)
    h = h + green * (95 - h) * 0.7 * t                                    # → xanh lá tươi
    s = s * (1 + 0.12 * t + 0.38 * t * green)
    v = v * (1 + 0.18 * t * green)
    teal = np.clip(1 - np.abs(h - 190) / 35, 0, 1)                        # nước
    s = s * (1 + 0.2 * t * teal)
    v = v * (1 + 0.06 * t * teal)
    c = hsv2rgb(h % 360, np.clip(s, 0, 1), np.clip(v, 0, 1))
    y = lum(c)[..., None]
    c = c + np.clip(1 - y / 0.35, 0, 1) * np.array([-0.005, 0.0, 0.02], np.float32) * t \
          + np.clip((y - 0.6) / 0.4, 0, 1) * np.array([0.025, 0.012, -0.015], np.float32) * t
    c = (c - 0.5) * (1 + 0.07 * t) + 0.5
    if sharpen:                                                           # rõ nét: tương phản chi tiết theo độ sáng
        y = lum(c)
        c = c + ((y - box(box(y, 2), 2)) * 0.35 * t)[..., None]
    return np.clip(c, 0, 1).astype(np.float32)


def map_style(px, t=MUC):
    """Ảnh bản đồ M (nhìn từ trên xuống, ít điểm ảnh mỗi mét): đổi màu như ô nền, không làm rõ nét."""
    return fresh(px, t, sharpen=False)


def style_map_file(path, t=MUC):
    save_jpg(map_style(load_rgb(path), t), path, 92)


class Tiles:
    """Mọi ô dưới một gốc (một thư mục ô, hoặc <vùng>/Tiles), tra theo tên `hàng_cột`. Ô bên cạnh chỉ cần dải mép,
    nên chỉ giữ dải mép của mỗi ảnh đã đọc (ảnh 2048 px đủ ba kênh float là 50 MB)."""

    def __init__(self, root):
        self.root = os.path.abspath(root)
        files = glob.glob(os.path.join(self.root, "A_*.jpg")) + glob.glob(os.path.join(self.root, "*", "Tiles", "A_*.jpg"))
        self.dirs = {os.path.basename(p)[2:-4]: os.path.dirname(p) for p in files}
        self.strips = {}

    def full(self, layer, name):
        img = load_rgb(os.path.join(self.dirs[name], f"{layer}{name}.jpg"))
        e = EDGE        # mảng Blender: hàng 0 là mép dưới (nam), cột 0 là mép tây
        self.strips[(layer, name)] = {"nam": img[:e].copy(), "bac": img[-e:].copy(),
                                      "tay": img[:, :e].copy(), "dong": img[:, -e:].copy()}
        return img

    def strip(self, layer, name, side):
        if (layer, name) not in self.strips:
            self.full(layer, name)
        return self.strips[(layer, name)][side]

    def padded(self, layer, name):
        """Ảnh ô kèm EDGE px mép của tám ô quanh nó (hàng + 1 là phía bắc, nằm trên); thiếu ô thì kéo dài mép."""
        r, c = map(int, name.split("_"))
        mid = self.full(layer, name)
        n, e = mid.shape[0], EDGE
        out = np.pad(mid, ((e, e), (e, e), (0, 0)), mode="edge")
        put = {-1: slice(0, e), 0: slice(e, e + n), 1: slice(e + n, n + 2 * e)}     # chỗ trong ảnh ra
        take = {-1: slice(n - e, n), 0: slice(0, n), 1: slice(0, e)}                # cột lấy trong ô bên cạnh
        for dr in (-1, 0, 1):
            for dc in (-1, 0, 1):
                other = f"{r + dr}_{c + dc}"
                if not (dr or dc) or other not in self.dirs:
                    continue
                if dr:          # ô phía nam lấy dải mép bắc của nó, ô phía bắc lấy dải mép nam
                    piece = self.strip(layer, other, "bac" if dr < 0 else "nam")[:, take[dc]]
                else:           # ô phía tây lấy dải mép đông, ô phía đông lấy dải mép tây
                    piece = self.strip(layer, other, "dong" if dc < 0 else "tay")
                if piece.shape[:2] == out[put[dr], put[dc]].shape[:2]:
                    out[put[dr], put[dc]] = piece
        return out


def run_tiles(src, dst, t, only):
    ts = Tiles(src)
    dst = os.path.abspath(dst)
    names = sorted(ts.dirs, key=lambda s: tuple(map(int, s.split("_"))))
    if only:
        names = [n for n in names if n in only]
    print(f"[phong_cach] {len(names)} ô, độ mạnh {t}", flush=True)
    t0 = time.time()
    e = EDGE
    for i, name in enumerate(names):
        rel = os.path.relpath(ts.dirs[name], ts.root)
        out_dir = os.path.normpath(os.path.join(dst, rel))
        os.makedirs(out_dir, exist_ok=True)
        for layer in ("A_", "B_"):
            save_jpg(fresh(ts.padded(layer, name), t)[e:-e, e:-e], os.path.join(out_dir, f"{layer}{name}.jpg"))
        print(f"[phong_cach] {i + 1}/{len(names)} {rel}/{name} ({time.time() - t0:.0f} s)", flush=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    opts = {a.split("=")[0]: a.split("=", 1)[1] for a in args if a.startswith("--")}
    args = [a for a in args if not a.startswith("--")]
    t = float(opts.get("--muc", MUC))
    if args[0] == "ve":
        run_tiles(args[1], args[2], t, {n for n in opts.get("--only", "").split(",") if n})
    elif args[0] == "ban_do":
        save_jpg(map_style(load_rgb(args[1]), t), args[2], 92)
        print(f"[phong_cach] bản đồ → {args[2]}", flush=True)
    else:
        raise SystemExit(f"mode không biết: {args[0]}")


if __name__ == "__main__":
    main()
