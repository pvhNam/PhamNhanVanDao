"""Lưới vượt tường Thanh Huyền Tông. Chạy riêng với thư mục chứa TongMon.json hoặc qua tong_mon.py data.

TongMon_Walls.bytes có hai lớp byte nối nhau, cùng lưới độ cao: lớp 1 là tường (xem `export`), lớp 2 là chỗ có mái trên đầu
(255) hay không (0), đo bằng do_khoi.py nên chỉ tong_mon.py data mới làm mới được; chạy riêng thì giữ lớp cũ trong thư mục.
"""
import json
import sys
from collections import deque
from pathlib import Path

import numpy as np

import tong_mon_layout as layout


def clear_bridge_decks(blocked, x, y):
    """Keep the cliff safety margin off the inner paving. Rails stay solid."""
    for _, cx, cy, angle, length, width, _ in layout.ARCH_BRIDGES:
        a = np.radians(angle)
        u = (x - cx) * np.cos(a) + (y - cy) * np.sin(a)
        v = (y - cy) * np.cos(a) - (x - cx) * np.sin(a)
        blocked[(abs(u) <= length / 2) & (abs(v) < width / 2 - .46)] = False
    # The cherry at the NE bridge is now on the north bank. Replace its
    # old footprint on the deck with one adjoining the existing bank.
    blocked[(abs(x - 30.5) < .25) & (abs(y - 20.75) < .25)] = True


def floors(data):
    """Quét lại các vòng va chạm đã xuất, chỉ giữ đất liền đi tới được từ điểm xuất hiện."""
    g = data["grid"]
    scan = np.zeros((g["ny"], g["nx"]), dtype=bool)
    for wall in data["walls"]:
        points = np.asarray(wall["points"]).reshape(-1, 2)
        cells = (points - (g["x0"], g["y0"])) / g["cell"]
        for (x, y), (u, v) in zip(cells, np.roll(cells, -1, axis=0)):
            if y == v:
                continue
            rows = np.arange(round(min(y, v)), round(max(y, v)))
            cols = np.floor(x + (rows + .5 - y) * (u - x) / (v - y) + .5).astype(int)
            scan[rows, cols] ^= True
    walk = np.cumsum(scan, axis=1) % 2 != 0
    reachable = np.zeros_like(walk)
    start = data["spawn"]
    pending = deque([(int((start["y"] - g["y0"]) / g["cell"]), int((start["x"] - g["x0"]) / g["cell"]))])
    while pending:
        y, x = pending.popleft()
        if reachable[y, x] or not walk[y, x]:
            continue
        reachable[y, x] = True
        pending.extend(((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)))
    return reachable


def export(out_dir, data, roof=None):
    # 0: đất đáp được. 255: vẫn chặn. Các ô khác lưu cao độ chân tường theo dm cộng 1.
    g = data["grid"]
    root = Path(out_dir)
    land = floors(data)
    height = np.fromfile(root / "TongMon_Height.bytes", dtype="<i2").reshape(land.shape) * .01
    x = g["x0"] + (np.arange(g["nx"]) + .5) * g["cell"]
    y = g["y0"] + (np.arange(g["ny"])[:, None] + .5) * g["cell"]
    walls = np.zeros(land.shape, dtype=np.uint8)

    def mark(z, points, width, cliff=0, lip=0):
        # Ở mép tầng, vách đá và tường sát nhau cùng nằm trong một vòng EdgeCollider2D.
        margin = np.where((height < z - .5) & (height >= z - 4.6), cliff, width)
        for (a, b), (c, d) in zip(points, points[1:]):
            dx, dy = c - a, d - b
            t = np.clip(((x - a) * dx + (y - b) * dy) / (dx * dx + dy * dy), 0, 1)
            # Các đoạn thành lớn đi ngược chiều kim đồng hồ, mép ngoài tầng nằm bên phải.
            outside = dx * (y - b) < dy * (x - a)
            radius = np.where(outside, np.maximum(margin, lip), margin)
            mask = (x - a - t * dx) ** 2 + (y - b - t * dy) ** 2 <= radius ** 2
            walls[mask] = np.maximum(walls[mask], 1 + round(z * 10))

    for _, z, _, thickness, _, points in layout.WALLS:
        mark(z, points, thickness / 2 + .5, 2.65 if z > 0 else 0, 1.65 if z > 0 else 0)
    for _, z, points in layout.LOW_WALLS:
        mark(z, points, .55)
    for _, z, points in layout.BALUSTRADES:
        mark(z, points, .8, 1.6)
    walls[walls == 0] = 255
    walls[land] = 0
    path = root / "TongMon_Walls.bytes"
    if roof is None:
        old = np.fromfile(path, dtype=np.uint8) if path.exists() else walls[:0]
        if old.size != 2 * walls.size:
            raise SystemExit("Chưa có lớp mái che: chạy tong_mon.py data.")
        roof = old[walls.size:].reshape(walls.shape) > 0
    np.stack([walls, np.where(roof & land, 255, 0).astype(np.uint8)]).tofile(path)


if __name__ == "__main__":
    folder = Path(sys.argv[1])
    export(folder, json.loads((folder / "TongMon.json").read_text(encoding="utf-8")))
