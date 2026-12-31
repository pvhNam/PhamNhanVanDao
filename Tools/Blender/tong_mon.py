"""Thanh Huyền Tông dựng lại theo ảnh mẫu: cả tông môn trong một cảnh Blender, render thành nền cho Unity.

    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- preview <out.png> [ppu] [samples]
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- view <out.png> <u0> <u1> <v0> <v1> <ppu> [samples]
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- views <prefix> <samples> u0,u1,v0,v1,ppu ...
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- tiles <out_dir> [samples] [A,D,O,B,L,M] [--only=1_2,...]
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- cover <tile_dir> <out_dir>
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- data <out_dir> [--no-maps]
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- list <file.txt>
    blender -b --factory-startup -P Tools/Blender/tong_mon.py -- save <file.blend>

Bố cục nằm trong tong_mon_layout.py, bộ phận riêng trong tong_mon_parts.py, nhà cửa và đồ vật lấy từ
sect_assets.py (cùng bộ kit với Cửu Tầng Tháp). Camera trực giao nhìn về bắc, chúc 30° như mọi sprite của game:
màn hình u = x, v = y·sin30 + z·cos30; độ sâu d = y·cos30 − z·sin30.

tiles: các ô nền 32×32 đơn vị (64 px/đơn vị) cho Unity — A_ màu, D_ độ sâu 16 bit (d từ −128 đến 128), B_ cảnh khi
nhà / cây / tường ẩn hẳn (cảnh phía sau khi vật che mờ đi), O_ số hiệu vật che 16 bit, L_ đèn đêm (nửa độ phân giải),
M_ mặt nạ chuyển động (nửa độ phân giải; R nước, G thác và bọt, B lá / cỏ / lúa). Bỏ trống danh sách lớp thì chỉ có A,D,B,L.
list: tên và toạ độ mọi vật đặt theo mẫu, để so hai lần dựng xem sửa bố cục có làm xê dịch chỗ khác không.
cover: TongMon_Cover.bytes — số hiệu và độ sâu thô (8 điểm / đơn vị) để Unity biết vật nào đang che nhân vật.
data: TongMon.json (ô nền, va chạm, truyền tống trận, đèn, khói, hồ, khu), TongMon_Height.bytes (độ cao đi được, int16
xăng-ti-mét), TongMon_Shade.bytes (độ rọi nắng 0..255), TongMon_Map.jpg (bản đồ từ trên xuống) và _walk.png để xem.
"""
import gzip
import json
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector, noise  # noqa: E402

import sect_kit as K  # noqa: E402
import sect_assets as A  # noqa: E402
import tong_mon_layout as L  # noqa: E402
import do_khoi  # noqa: E402
import tong_mon_walls  # noqa: E402
import tong_mon_parts as T  # noqa: E402
import tam_quan  # noqa: E402

SIN_E, COS_E = K.SIN_E, K.COS_E
FORWARD = Vector((0.0, COS_E, -SIN_E))

WORLD_FOOT = []        # vật cản (đa giác mặt bằng)
WALK_BLOCK = []        # chỉ chặn đi lại (má bậc, lan can, cột): cỏ và vật rải không tránh, nên thêm vào không đổi ảnh nền
WALK_FLOOR = []        # bệ, thềm, bậc của công trình: (loại, đa giác, điểm đầu, hướng, dài, z đầu, z cuối), xem K.walk_floor
ROCK_FOOT = []         # đá (bao lồi mặt bằng): chặn đường đi; không tính vào chỗ trống khi rải cỏ, rải vật
WORLD_LIGHTS = []      # đèn đêm (toạ độ thế giới)
OCCLUDERS = []         # vật che nhân vật: ẩn khỏi camera ở lớp B
OBJECT_IDS = [0]       # số hiệu vật che cấp gần nhất (lớp O: cả vật mờ đi khi nó che nhân vật)
CHUNK = 8.0            # tường, rào, lan can dài: mỗi ô CHUNK × CHUNK mét mặt bằng một số hiệu riêng
CHUNK_NX = 30          # ô thứ i = (x + 120) / CHUNK, j = (y + 104) / CHUNK, cả hai trong 0..29
CHUNK_BASE = 60000     # số hiệu theo ô: CHUNK_BASE + j·CHUNK_NX + i
RAMPS = []             # bậc thang / cầu bậc: (đa giác, điểm đầu, hướng, dài, z đầu, z cuối)
WATER = []             # mặt nước (đa giác) — không đi được trừ chỗ có cầu
FALLS_FEET = []        # chân thác: (tên, x, y, mặt nước z, bề rộng) — hơi nước, gợn sóng trong game
PROTOS = {}
# vật mẫu không tính là mái che trên đầu (tán lá thì ngự kiếm lướt qua được)
OPEN_SKY = ("green", "pine", "cherry", "maple", "willow", "BambooGrove", "Bụi", "Cỏ", "Đá ")


# ================================================================== tiện ích

def ground(x, y):
    """Độ cao đặt đồ vật: mặt tầng, cộng lớp lát nếu nằm trên sân / đường."""
    z = L.ground_z(x, y)
    for _, sz, poly, _ in L.SURFACES:
        if abs(sz - z) < 0.01 and L.point_in_poly(x, y, poly):
            return z + 0.04
    return z


def capture(fn):
    n_obj, n_foot, n_kfoot, n_light = len(K.S.objs), len(T.FOOT), len(K.S.footprint), len(K.S.lights)
    n_rock, n_walk, n_floor = len(T.ROCKS), len(K.S.walk_block), len(K.S.walk_floor)
    fn()
    new = K.S.objs[n_obj:]
    foot = T.FOOT[n_foot:] + K.S.footprint[n_kfoot:]
    lights = K.S.lights[n_light:]
    rocks = T.ROCKS[n_rock:]
    walk = K.S.walk_block[n_walk:]
    floors = K.S.walk_floor[n_floor:]
    del T.FOOT[n_foot:], K.S.footprint[n_kfoot:], K.S.lights[n_light:], T.ROCKS[n_rock:], K.S.walk_block[n_walk:]
    del K.S.walk_floor[n_floor:]
    return new, foot, lights, rocks, walk, floors


def next_id():
    OBJECT_IDS[0] += 1
    assert OBJECT_IDS[0] < CHUNK_BASE, "quá nhiều vật che"
    return OBJECT_IDS[0]


def cell_id(x, y):
    """Số hiệu theo ô mặt bằng chứa (x, y), như của tường (TongMonBackdrop.WallCell trong Unity)."""
    return CHUNK_BASE + int((y + 104) // CHUNK) * CHUNK_NX + int((x + 120) // CHUNK)


def direct(fn, occlude=False, chunked=False):
    """chunked: vật dài (tường, rào, lan can) chia số hiệu theo ô mặt bằng, để chỉ đoạn che nhân vật mờ đi."""
    new, foot, lights, rocks, walk, floors = capture(fn)
    WORLD_FOOT.extend(foot)
    WALK_BLOCK.extend(walk)
    WALK_FLOOR.extend(floors)
    WORLD_LIGHTS.extend(lights)
    ROCK_FOOT.extend(rocks)
    if occlude:
        OCCLUDERS.extend(new)
        oid = 0 if chunked else next_id()
        for ob in new:
            ob["oid"] = oid
            ob["ochunk"] = 1 if chunked else 0
    return new


def proto(key, fn):
    if key not in PROTOS:
        new, foot, lights, rocks, walk, floors = capture(fn)
        coll = bpy.data.collections.new("Mẫu " + key)
        for ob in new:
            for c in list(ob.users_collection):
                c.objects.unlink(ob)
            coll.objects.link(ob)
        PROTOS[key] = (coll, foot, lights, new, rocks, walk, floors)
    return PROTOS[key]


def block_trunk(x, y, scale):
    """Gốc cây rừng (đặt với block=False để không xê dịch vật rải) chỉ chặn đi lại, không tính là vật cản khi xếp cảnh."""
    r = 0.15 * scale
    WALK_BLOCK.append([(x - r, y - r), (x + r, y - r), (x + r, y + r), (x - r, y + r)])


def place(key, fn, x, y, z=None, yaw=0.0, scale=1.0, occlude=True, block=True, oid=None):
    """oid: số hiệu vật che cho sẵn, không lấy số kế tiếp trong dãy (vật thêm sau, để số của các vật khác giữ nguyên)."""
    coll, foot, lights, objs, rocks, walk, floors = proto(key, fn)
    z = ground(x, y) if z is None else z
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Scale(scale, 4)
    em = bpy.data.objects.new(f"{key} ({x:.1f}, {y:.1f})", None)
    em.instance_type = "COLLECTION"
    em.instance_collection = coll
    em.matrix_world = M
    K.scene.collection.objects.link(em)
    if block:
        for poly in foot:
            WORLD_FOOT.append([tuple((M @ Vector((px, py, 0))).xy) for px, py in poly])
        for poly in walk:
            WALK_BLOCK.append([tuple((M @ Vector((px, py, 0))).xy) for px, py in poly])
        for kind, poly, (sx, sy), (dx, dy), length, z0, z1 in floors:
            d = (M.to_3x3() @ Vector((dx, dy, 0))).normalized()
            WALK_FLOOR.append((kind, [tuple((M @ Vector((px, py, 0))).xy) for px, py in poly],
                               tuple((M @ Vector((sx, sy, 0))).xy), (d.x, d.y), length * scale,
                               z + z0 * scale, z + z1 * scale))
    # đá luôn chặn đường, kể cả đá rải không tính là vật cản khi xếp cảnh (block=False)
    for poly in rocks:
        ROCK_FOOT.append([tuple((M @ Vector((px, py, 0))).xy) for px, py in poly])
    for li in lights:
        WORLD_LIGHTS.append({**li, "pos": list(M @ Vector(li["pos"])), "radius": li["radius"] * scale})
    if occlude:
        OCCLUDERS.append(em)
        em["oid"] = next_id() if oid is None else oid
        em["ochunk"] = 0
        for ob in objs:
            ob["occluder"] = True
    return em


def kit(name):
    return A.ASSETS[name][0]


def mountain_h(x, y):
    """Núi quanh tông môn: âm bên trong, dựng đứng ngay ngoài mép (MOUNTAIN_WEST, đối xứng sang đông, MOUNTAIN_NORTH)."""
    def along(line, t):
        for (a0, b0), (a1, b1) in zip(line[:-1], line[1:]):
            if b0 <= t <= b1:
                return a0 + (a1 - a0) * (t - b0) / max(1e-6, b1 - b0)
        return line[0][0] if t < line[0][1] else line[-1][0]

    def along_x(line, t):
        for (a0, b0), (a1, b1) in zip(line[:-1], line[1:]):
            if a0 <= t <= a1:
                return b0 + (b1 - b0) * (t - a0) / max(1e-6, a1 - a0)
        return line[0][1] if t < line[0][0] else line[-1][1]

    xw = along(L.MOUNTAIN_WEST, y)
    yn = along_x(L.MOUNTAIN_NORTH, x)
    dw, de, dn = xw - x, x + xw, y - yn
    d = max(dw, de, dn)
    d -= 2.6 * (0.5 + 0.5 * noise.noise(Vector((x * 0.06, y * 0.06, 5.0))))   # chân núi lượn, chỉ lùi ra ngoài
    if d < 0:
        return -2.0
    # chân núi bắt đầu ngang mặt tầng kề bên rồi lên dần (đồi rừng), xa hơn mới dựng thành núi
    if dn >= max(dw, de):
        edge = L.ground_z(x, yn - 1.6)
    elif dw >= de:
        edge = L.ground_z(xw + 1.6, y)
    else:
        edge = L.ground_z(-xw - 1.6, y)
    p = Vector((x * 0.02, y * 0.02, 0.37))
    H = 52 + 16 * noise.noise(p) + 8 * noise.noise(p * 2.7)
    W = 36 + 10 * noise.noise(Vector((x * 0.015, y * 0.015, 4.4)))
    t = min(1.0, d / W)
    base = edge + (H - edge) * t * t * (3 - 2 * t) + max(0.0, d - W) * 0.4
    rough = noise.fractal(Vector((x * 0.11, y * 0.11, 1.3)), 0.62, 2.0, 5)
    raw = base + (1.0 + 4.0 * (1 - math.exp(-d / 9.0))) * rough * (1 - math.exp(-d / 2.0))
    # bậc đá: gờ phẳng (rừng mọc) xen vách đá
    step = 4.5 + 1.5 * noise.noise(Vector((x * 0.03, y * 0.03, 9.0)))
    q = max(0.0, raw - edge) / step
    f = q - math.floor(q)
    k = max(0.0, min(1.0, (f - 0.55) / 0.45))
    terraced = edge + step * (math.floor(q) + k * k * (3 - 2 * k))
    return raw + (terraced - raw) * 0.55 * min(1.0, d / 4.0) - 0.15


def pip(px, py, poly):
    """Điểm (mảng) nằm trong đa giác."""
    inside = np.zeros(px.shape, bool)
    xs = np.array([p[0] for p in poly], float)
    ys = np.array([p[1] for p in poly], float)
    for i in range(len(poly)):
        x1, y1, x2, y2 = xs[i], ys[i], xs[i - 1], ys[i - 1]
        if y1 == y2:
            continue
        cond = (y1 > py) != (y2 > py)
        inside ^= cond & (px < (x2 - x1) * (py - y1) / (y2 - y1) + x1)
    return inside


class Grid:
    """Lưới mặt bằng đều ô: dùng raster hoá đa giác."""

    def __init__(self, x0, y0, x1, y1, cell):
        self.x0, self.y0, self.cell = x0, y0, cell
        self.nx, self.ny = int(round((x1 - x0) / cell)), int(round((y1 - y0) / cell))
        self.cx = x0 + (np.arange(self.nx) + 0.5) * cell
        self.cy = y0 + (np.arange(self.ny) + 0.5) * cell

    def raster(self, polys, out=None):
        out = np.zeros((self.ny, self.nx), bool) if out is None else out
        for poly in polys:
            xs, ys = [p[0] for p in poly], [p[1] for p in poly]
            i0 = max(0, int((min(xs) - self.x0) / self.cell))
            i1 = min(self.nx, int((max(xs) - self.x0) / self.cell) + 2)
            j0 = max(0, int((min(ys) - self.y0) / self.cell))
            j1 = min(self.ny, int((max(ys) - self.y0) / self.cell) + 2)
            if i0 >= i1 or j0 >= j1:
                continue
            gx, gy = np.meshgrid(self.cx[i0:i1], self.cy[j0:j1])
            out[j0:j1, i0:i1] |= pip(gx, gy, poly)
        return out

    def at(self, arr, x, y):
        i, j = int((x - self.x0) / self.cell), int((y - self.y0) / self.cell)
        if 0 <= i < self.nx and 0 <= j < self.ny:
            return arr[j, i]
        return True


def dilate(a, r):
    out = a.copy()
    for _ in range(r):
        b = out.copy()
        b[1:, :] |= out[:-1, :]
        b[:-1, :] |= out[1:, :]
        b[:, 1:] |= out[:, :-1]
        b[:, :-1] |= out[:, 1:]
        out = b
    return out


def calm(x, y):
    """Làm phẳng vách đá chỗ bậc thang, cầu bậc và thác tựa vào."""
    k = 1.0
    for _, sx, y_top, _, _, w in L.STAIRS:
        dist = math.hypot(max(0.0, abs(x - sx) - (w / 2 + 0.8)), max(0.0, abs(y - y_top) - 0.3))
        k = min(k, dist / 2.5)
    for _, xa, xb, yb, _, _, w in L.SIDE_BRIDGES:
        for ex in (xa, xb):
            dist = math.hypot(max(0.0, abs(y - yb) - (w / 2 + 0.8)), max(0.0, abs(x - ex) - 0.3))
            k = min(k, dist / 2.5)
    for _, fx, fy, fw in L.FALLS:
        dist = math.hypot(max(0.0, abs(x - fx) - fw / 2 - 0.4), abs(y - fy))
        k = min(k, dist / 2.0)
    return max(0.0, min(1.0, k))


# ================================================================== các phần của cảnh

def build_terrain():
    T.ground_plane()
    for name, top, bottom, outline, gkind, face in L.TIERS:
        gmat = T.grass_ground() if gkind == "grass" else T.slabs((0.45, 0.44, 0.41), 1.6, 1.1, name="PlazaSlabs")
        T.tier(name, top, bottom, outline, gmat, face, calm if face == "rock" else None)
    T.mountain_field("Núi", None, mountain_h, -112, 112, -95, 125, 0.7)


def build_surfaces():
    for name, z, poly, kind in L.SURFACES:
        if name.startswith("Đảo"):
            T.prism(name, poly, z - 0.4, z + 0.32, K.stone_blocks((0.4, 0.39, 0.36), name="IslandStone"),
                    T.slabs((0.44, 0.43, 0.4), 0.8, 0.5, name="IslandSlabs"))
            continue
        T.surface(name, z, poly, kind)
    for name, x, y, z, r in L.TAIJI:
        T.taiji(name, x, y, ground(x, y), r)


def build_stairs():
    for st in L.STAIRS:
        name, sx, y_top, z0, z1, w = st
        y_bot, _, _ = L.stair_span(st)
        direct(lambda: T.stair_run(name, (sx, y_bot), (0, 1), y_top - y_bot, z0, z1, w))
        RAMPS.append((L.rect(sx - w / 2, y_bot, sx + w / 2, y_top), (sx, y_bot), (0.0, 1.0), y_top - y_bot, z0, z1))
    for name, xa, xb, yb, za, zb, w in L.SIDE_BRIDGES:
        sgn = 1.0 if xb > xa else -1.0
        direct(lambda: T.stair_run(name, (xa, yb), (sgn, 0), abs(xb - xa), za, zb, w, base=za - 1.1), occlude=False)
        RAMPS.append((L.rect(min(xa, xb), yb - w / 2, max(xa, xb), yb + w / 2), (xa, yb), (sgn, 0.0), abs(xb - xa), za, zb))


def balustrade(name, z, pts):
    st = K.STONE_LIGHT()
    plinth = K.stone_blocks((0.42, 0.41, 0.38), name="Plinth")
    P = [Vector(p) for p in pts]
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]
        d = b - a
        L_ = d.length
        yaw = math.atan2(d.y, d.x)
        mid = (a + b) / 2
        K.box(f"{name} đế {i}", (mid.x, mid.y, z + 0.08), (L_, 0.32, 0.16), plinth, yaw=yaw)
        K.box(f"{name} tay vịn {i}", (mid.x, mid.y, z + 0.74), (L_, 0.2, 0.12), st, yaw=yaw)
        K.box(f"{name} song {i}", (mid.x, mid.y, z + 0.42), (L_, 0.08, 0.5), plinth, yaw=yaw)
        n = max(1, round(L_ / 1.8))
        for k in range(n + 1):
            p = a + d * (k / n)
            K.box(f"{name} trụ {i} {k}", (p.x, p.y, z + 0.45), (0.24, 0.24, 0.9), st)
            K.sphere(f"{name} búp {i} {k}", (p.x, p.y, z + 0.98), 0.1, st, squash=1.3)
        T.rect_foot(mid.x, mid.y, L_ / 2 + 0.12, 0.2, yaw)


def build_walls():
    for name, z, h, t, style, pts in L.WALLS:
        direct(lambda: T.wall_run(name, z, h, t, pts, style), occlude=True, chunked=True)
    for name, z, pts in L.LOW_WALLS:
        direct(lambda: T.low_fence(name, z, pts), occlude=True, chunked=True)
    for name, z, pts in L.BALUSTRADES:
        direct(lambda: balustrade(name, z, pts), occlude=True, chunked=True)
    for name, x, y, rot, s in L.GATES:
        key, model = ("TamQuan", tam_quan.main_gate) if name == "Cổng Tạp Dịch" else ("SectGate", kit("SectGate"))
        # Hai cổng ra thế giới thêm sau. Shader pixel (TongMonBackdrop.shader, TongMonCrossings.hlsl) và các bảng trong
        # TongMonBackdrop.*.cs ghi cứng số hiệu 1..498, nên hai cổng này dùng số của ô tường, không chen vào dãy: từng
        # làm mọi số sau nó lệch 2, cầu vòm và bậc cửa bị cỏ, nước vẽ đè.
        place(key, model, x, y, L.ground_z(x, y + 0.5), rot, s,
              oid=cell_id(x, y) if name in ("Cổng tây", "Cổng đông") else None)


def pond_level(x, y):
    """Mặt đặt hồ và hồ có nằm giữa sân lát không (đảo giữa hồ không tính): hồ giữa sân đặt lên mặt lát."""
    z = L.ground_z(x, y)
    for name, sz, poly, _ in L.SURFACES:
        if not name.startswith("Đảo") and abs(sz - z) < 0.01 and L.point_in_poly(x, y, poly):
            return z + 0.04, True
    return z, False


def stream_level(pts, z):
    """Suối có đoạn chạy qua sân lát cùng tầng thì đặt cả suối lên mặt lát (như hồ), nếu không lớp lát đè mất nước."""
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        n = max(1, int(math.hypot(bx - ax, by - ay) / 0.5))
        for k in range(n + 1):
            x, y = ax + (bx - ax) * k / n, ay + (by - ay) * k / n
            if abs(L.ground_z(x, y) - z) < 0.01 and pond_level(x, y)[1]:
                return z + 0.04, True
    return z, False


def build_water():
    for i, (name, pts, w) in enumerate(L.STREAMS):
        z, paved = stream_level(pts, L.ground_z(*pts[len(pts) // 2]))
        if paved:
            print(f"[tong_mon] suối trên sân lát: {i}")
        direct(lambda: T.stream(name, pts, w, z, seed=i, paved=paved))
        WATER.append(T.ribbon(pts, w + 0.3))
    for i, (name, x, y, rx, ry, lotus) in enumerate(L.PONDS):
        z, paved = pond_level(x, y)
        direct(lambda: T.pond(name, x, y, rx, ry, z, seed=10 + i, lotus=lotus, paved=paved))
        WATER.append(T.ellipse(x, y, rx + 0.2, ry + 0.2, 40, 0.06, 10 + i))
    for i, (name, fx, fy, fw) in enumerate(L.FALLS):
        top, bottom = L.ground_z(fx, fy + 0.6), L.ground_z(fx, fy - 1.6)
        n = max(3, int((top - bottom) / 0.35))
        path = [(fx, fy + 0.4, top + 0.035)]
        for k in range(n + 1):
            z = top + 0.03 - (top - bottom) * k / n
            path.append((fx, fy - 0.2 - 0.04 * (top - z), z))
        direct(lambda: T.falls_sheet(name, path, fw, seed=20 + i))
        FALLS_FEET.append((name, fx, path[-1][1] - 0.3, path[-1][2] + 0.045, fw))
    for i, (name, fx, fw, ztop) in enumerate(L.MOUNTAIN_FALLS):
        y = 60.0
        while mountain_h(fx, y) < L.ground_z(fx, y - 1.0) and y < 110:
            y += 0.25
        foot_z = L.ground_z(fx, y - 1.0)
        path = []
        yy = y
        while yy < 125:
            h = mountain_h(fx, yy)
            path.append((fx, yy - 0.45, max(h, foot_z) + 0.25))
            if h > ztop:
                break
            yy += 0.4
        path = list(reversed(path))
        path.append((fx, y - 1.4, foot_z + 0.04))
        direct(lambda: T.falls_sheet(name, path, fw, seed=30 + i))
        FALLS_FEET.append((name, fx, y - 1.7, foot_z + 0.04, fw))
    for name, x, y, ang, length, w, rise in L.ARCH_BRIDGES:
        z = L.ground_z(x, y)
        direct(lambda: T.arch_bridge(name, x, y, ang, length, w, z, rise, z), occlude=True)
    for name, x, y, ang, length, w in L.PLANK_BRIDGES:
        z = L.ground_z(x, y)
        direct(lambda: T.plank_bridge(name, x, y, ang, length, w, z + (0.18 if "Thủy Tạ" in name else 0.08)))


def build_buildings():
    for asset, x, y, rot, s in L.PLACEMENTS:
        place(asset, kit(asset), x, y, None, rot, s, occlude=asset not in ("StoneShelf",))
    for name, x, y, tiers, s in L.PAGODAS:
        base_w = {9: 4.4, 7: 3.8, 3: 3.0}.get(tiers, 3.6)
        z = ground(x, y)
        if "Thủy Tạ" in name:
            z = L.Z1 + 0.32
        place(f"Tháp {tiers} tầng", lambda: T.pagoda(name, tiers, base_w, tier_h=1.15), x, y, z, 0, s)
    for x, y in L.BANNERS:
        place("Banner", kit("Banner"), x, y, None, 0, 1.15)
    for name, x, y in L.ARRAYS:
        place("TruyenTongTran", kit("TruyenTongTran"), x, y, None, 0, 1.15, occlude=False, block=False)


def build_village():
    for i, (x, y, rot, w, d) in enumerate(L.HUTS):
        place(f"Lều {w}x{d}", lambda: T.hut("Lều", 0, 0, 0, w, d, seed=i), x, y, 0.0, rot, 1.0)

    def mill(side, hut_w, hut_d):
        def build():
            T.water_wheel("Bánh xe nước", 0, 0, 0)
            T.hut("Nhà cối", 0, side * (hut_d / 2 + 0.9), 0 if side > 0 else 180, hut_w, hut_d)
        return build

    x, y, flow, side = L.WATERMILL
    place(f"Cối nước {side}", mill(side, 4.6, 3.4), x, y, L.ground_z(x, y), flow, 1.0)
    x, y, flow, side = L.WATERWHEEL_KHI_CU
    place(f"Cối nước nhỏ {side}", mill(side, 3.6, 2.8), x, y, L.ground_z(x, y), flow, 0.85)
    for i, (x0, y0, x1, y1, rows, crop) in enumerate(L.FIELDS):
        direct(lambda: T.field(f"Ruộng {i}", x0, y0, x1, y1, rows, crop, seed=40 + i))
    for i, pts in enumerate(L.PENS):
        direct(lambda: T.wood_fence(f"Chuồng {i}", 0.0, pts), occlude=True, chunked=True)
    for i, (x, y) in enumerate(L.HAYSTACKS):
        place("Đống rơm", lambda: T.haystack("Đống rơm", 0, 0, seed=3), x, y, 0.0, 37 * i, 1.0 + 0.1 * (i % 3))
    for i, (x, y) in enumerate(L.WOODPILES):
        place("Đống củi", lambda: T.woodpile("Đống củi", 0, 0, 0, seed=4), x, y, 0.0, 50 * i, 1.0)


def tree_builder(kind, variant):
    if kind == "pine":
        return lambda: A.pine_tree(5 + 12 * variant)
    return lambda: T.broadleaf(kind, 3 + 7 * variant)


def build_trees():
    for kind, x, y, s, seed in L.TREES:
        v = seed % 3
        place(f"{kind}{v}", tree_builder(kind, v), x, y, L.ground_z(x, y), (seed * 47) % 360, s)


def blocked(x, y, margin=0.6):
    for poly in WATER:
        if L.point_in_poly(x, y, poly):
            return True
    for _, z, poly, _ in L.SURFACES:
        if L.point_in_poly(x, y, poly):
            return True
    for poly, *_ in RAMPS:
        xs, ys = [p[0] for p in poly], [p[1] for p in poly]
        if min(xs) - 1.5 < x < max(xs) + 1.5 and min(ys) - 1.5 < y < max(ys) + 1.5:
            return True
    for poly in WORLD_FOOT:
        xs, ys = [p[0] for p in poly], [p[1] for p in poly]
        if min(xs) - margin < x < max(xs) + margin and min(ys) - margin < y < max(ys) + margin:
            return True
    for _, ax, ay in L.ARRAYS:
        if math.hypot(x - ax, y - ay) < 2.4:
            return True
    for x0, y0, x1, y1, *_ in L.FIELDS:
        if x0 - 0.5 < x < x1 + 0.5 and y0 - 0.5 < y < y1 + 0.5:
            return True
    return False


def build_scatter():
    """Bụi cây và đá dọc mép các tầng, dưới chân vách và rải trên núi."""
    rnd = random.Random(77)
    for name, top, _, outline, _, face in L.TIERS:
        if face != "rock":
            continue
        ring = T.resample(T.ccw(outline), 2.2)
        nrm = T.ring_normals(ring)
        for p, n in zip(ring, nrm):
            for side in (-1, 1):
                if rnd.random() > 0.55:
                    continue
                dist = rnd.uniform(0.9, 2.0)
                q = p + n * (side * dist) * (1 if side > 0 else 1)
                x, y = q.x, q.y
                if side < 0:      # trên mép tầng
                    z = top
                    if abs(L.ground_z(x, y) - top) > 0.01:
                        continue
                else:             # dưới chân vách
                    z = L.ground_z(x, y)
                    if z >= top - 0.5 or mountain_h(x, y) > z:
                        continue
                if blocked(x, y):
                    continue
                if rnd.random() < 0.7:
                    v = rnd.randrange(4)
                    look = "green" if v < 3 else "cherry"
                    place(f"Bụi {v}", lambda v=v, look=look: T.shrub(60 + v, look), x, y, z, rnd.uniform(0, 360),
                          rnd.uniform(1.2, 2.0), block=False)
                else:
                    v = rnd.randrange(3)
                    place(f"Đá {v}", lambda v=v: T.rock_cluster(70 + v), x, y, z, rnd.uniform(0, 360), rnd.uniform(0.9, 1.6),
                          block=False)
    # rừng trên núi: lưới thưa có xê dịch, chỉ trong khung nhìn thấy (v <= 70)
    y = -60.0
    while y < 105:
        x = -100.0
        while x < 100:
            px, py = x + rnd.uniform(-1.0, 1.0), y + rnd.uniform(-1.0, 1.0)
            x += 2.3
            h = mountain_h(px, py)
            if h < 0 or py * SIN_E + h * COS_E > 72:
                continue
            e = 0.8
            slope = math.hypot(mountain_h(px + e, py) - mountain_h(px - e, py),
                               mountain_h(px, py + e) - mountain_h(px, py - e)) / (2 * e)
            if slope > 2.2 or rnd.random() < 0.12:
                continue
            if any(abs(px - fx) < 3.2 for _, fx, _, _ in L.MOUNTAIN_FALLS):
                continue
            v = rnd.randrange(3)
            pine = rnd.random() < 0.7
            yaw = rnd.uniform(0, 360)
            s = rnd.uniform(2.2, 3.4) if pine else rnd.uniform(2.0, 2.8)
            # lối rừng sau cổng hậu sơn: bỏ cây sau khi đã rút đủ số ngẫu nhiên, để rừng chỗ khác giữ nguyên
            bx, bw, by0, by1 = L.BACK_PATH
            if abs(px - bx) < bw and by0 < py < by1:
                continue
            kind = "pine" if pine else "green"
            place(f"{kind}{v}", tree_builder(kind, v), px, py, h - 0.3, yaw, s, block=False)
            block_trunk(px, py, s)
        y += 2.3
    # cây ngoài tường nam
    for i in range(40):
        x, y = rnd.uniform(-75, 75), rnd.uniform(-90, -65)
        if abs(x) < 8 or blocked(x, y):
            continue
        kind = rnd.choice(["green", "green", "pine", "maple"])
        v = rnd.randrange(3)
        yaw, s = rnd.uniform(0, 360), rnd.uniform(1.6, 2.4)
        place(f"{kind}{v}", tree_builder(kind, v), x, y, 0.0, yaw, s, block=False)
        block_trunk(x, y, s)


def build_back_gate():
    """Cổng hậu sơn và bậc đá sau cổng lên rừng núi. Bậc không ghi vào RAMPS: người chơi bước qua cổng là sang thế giới
    (cổng chuyển cảnh trong Unity), không đi lên bậc; ghi vào thì đổi chỗ trống của cỏ và vật rải."""
    name, x, y, rot, s = L.BACK_GATE
    place("SectGate", kit("SectGate"), x, y, L.ground_z(x, y), rot, s)
    sname, sx, sy, z0, z1, w = L.BACK_STAIR
    n = max(1, round((z1 - z0) / L.STEP_RISE))
    direct(lambda: T.stair_run(sname, (sx, sy), (0, 1), n * L.STEP_RUN, z0, z1, w, base=z0 - 0.6), occlude=False)


def build_grass():
    """Thảm cỏ thật: mảng cỏ nhân bản phủ mọi chỗ đất trống (trừ sân, đường, nước, nhà, ruộng, bậc)."""
    g = Grid(-112, -100, 112, 130, 0.5)
    busy = g.raster([poly for _, _, poly, _ in L.SURFACES])
    busy = g.raster(WATER, busy)
    busy = g.raster([poly for poly, *_ in RAMPS], busy)
    busy = g.raster([L.rect(x0, y0, x1, y1) for x0, y0, x1, y1, *_ in L.FIELDS], busy)
    busy = g.raster(WORLD_FOOT, busy)
    busy = g.raster([T.ellipse(x, y, 2.0, 2.0, 12) for _, x, y in L.ARRAYS], busy)
    busy0 = busy
    busy = dilate(busy, 1)
    covered = np.zeros_like(busy)
    paved = [outline for _, _, _, outline, gkind, _ in L.TIERS if gkind != "grass"]

    def on_paving(px, py):
        return any(L.point_in_poly(px, py, poly) for poly in paved)

    def mark(px, py, r):
        i0, i1 = int((px - r - g.x0) / g.cell), int((px + r - g.x0) / g.cell) + 1
        j0, j1 = int((py - r - g.y0) / g.cell), int((py + r - g.y0) / g.cell) + 1
        covered[max(0, j0):max(0, j1), max(0, i0):max(0, i1)] = True

    # Mỗi ô lưới một dãy số ngẫu nhiên riêng (theo chỉ số ô), không dùng chung một dãy: sửa bố cục chỗ nào (dời trận,
    # thêm nhà) thì cỏ chỉ đổi ở chỗ đó, cỏ cả bản đồ không xê dịch theo.
    def cell_rnd(pass_no, ix, jy):
        return random.Random((pass_no * 100_003 + jy) * 100_003 + ix)

    step = 1.15
    count = 0

    y = -82.0
    jy = 0
    while y < 76:
        x = -82.0
        ix = 0
        while x < 82:
            rnd = cell_rnd(1, ix, jy)
            px, py = x + rnd.uniform(-0.35, 0.35), y + rnd.uniform(-0.35, 0.35)
            x += step
            ix += 1
            z = L.ground_z(px, py)
            if mountain_h(px, py) > z - 0.3:
                continue
            if any(abs(L.ground_z(px + dx, py + dy) - z) > 0.01 for dx, dy in ((-0.8, -0.8), (0.8, -0.8), (0.8, 0.8), (-0.8, 0.8))):
                continue
            if any(g.at(busy, px + dx, py + dy) for dx, dy in ((0, 0), (-0.6, 0), (0.6, 0), (0, -0.6), (0, 0.6))):
                continue
            v = rnd.randrange(5)
            yaw, size = rnd.uniform(0, 360), rnd.uniform(0.9, 1.1)
            mark(px, py, 0.8)
            if on_paving(px, py):
                continue
            place(f"Cỏ {v}", lambda v=v: T.grass_patch(200 + v, flowers=14 if v == 4 else 0), px, py, z,
                  yaw, size, occlude=False, block=False)
            count += 1
        y += step
        jy += 1
    # lượt hai: mảng nhỏ lấp chỗ hở sát nhà, sân, bậc
    small = 0
    y = -82.0
    jy = 0
    while y < 76:
        x = -82.0
        ix = 0
        while x < 82:
            rnd = cell_rnd(2, ix, jy)
            px, py = x + rnd.uniform(-0.15, 0.15), y + rnd.uniform(-0.15, 0.15)
            x += 0.55
            ix += 1
            if g.at(covered, px, py) or g.at(busy0, px, py):
                continue
            z = L.ground_z(px, py)
            if mountain_h(px, py) > z - 0.3:
                continue
            if any(abs(L.ground_z(px + dx, py + dy) - z) > 0.01 for dx, dy in ((-0.4, -0.4), (0.4, -0.4), (0.4, 0.4), (-0.4, 0.4))):
                continue
            v = rnd.randrange(5)
            yaw, size = rnd.uniform(0, 360), rnd.uniform(0.42, 0.5)
            mark(px, py, 0.36)
            if on_paving(px, py):
                continue
            place(f"Cỏ {v}", lambda v=v: T.grass_patch(200 + v, flowers=14 if v == 4 else 0), px, py, z,
                  yaw, size, occlude=False, block=False)
            small += 1
        y += 0.55
        jy += 1
    print("[tong_mon] grass patches", count, "+", small)


def build():
    K.begin(False)
    build_terrain()
    build_surfaces()
    build_stairs()
    build_walls()
    build_water()
    build_buildings()
    build_village()
    build_trees()
    build_scatter()
    build_back_gate()
    if "--no-grass" not in sys.argv:
        build_grass()

    print(f"[tong_mon] objects {len(bpy.data.objects)}, protos {len(PROTOS)}, lights {len(WORLD_LIGHTS)}, "
          f"foot {len(WORLD_FOOT)} rocks {len(ROCK_FOOT)} chặn {len(WALK_BLOCK)} bệ {len(WALK_FLOOR)}")


# ================================================================== ánh sáng, camera, render

def setup_light():
    K._setup_world_and_sun()
    world = K.scene.world
    nt = world.node_tree
    bg = nt.nodes.get("Background")
    haze = nt.nodes.new("ShaderNodeBackground")
    haze.inputs["Color"].default_value = (0.72, 0.8, 0.86, 1)
    haze.inputs["Strength"].default_value = 1.0
    lp = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    out = nt.nodes.get("World Output")
    nt.links.new(lp.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(bg.outputs[0], mix.inputs[1])
    nt.links.new(haze.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    K.scene.render.film_transparent = False


def make_camera(u0, u1, v0, v1, ppu):
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.sensor_fit = "HORIZONTAL"
    cam_data.ortho_scale = u1 - u0
    cam_data.clip_start = 1.0
    cam_data.clip_end = 900
    cam = bpy.data.objects.new("cam", cam_data)
    K.scene.collection.objects.link(cam)
    K.scene.camera = cam
    cx, cy = (u0 + u1) / 2, (v0 + v1) / 2
    target = Vector((cx, cy / SIN_E, 0.0))
    cam.location = target - FORWARD * 320
    cam.rotation_euler = (math.pi / 2 - K.CAM_ELEVATION, 0, 0)
    r = K.scene.render
    r.resolution_x = int(round((u1 - u0) * ppu))
    r.resolution_y = int(round((v1 - v0) * ppu))
    r.resolution_percentage = 100
    r.use_border = False
    return cam


def render_still(path, samples, fmt="PNG"):
    K.scene.cycles.samples = samples
    s = K.scene.render.image_settings
    s.file_format = fmt
    if fmt == "PNG":
        s.color_mode, s.color_depth, s.compression = "RGB", "8", 60
    elif fmt == "JPEG":
        s.color_mode, s.quality = "RGB", 92
    else:
        s.color_mode, s.color_depth = "RGBA", "32"
    K.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


# ================================================================== xuất cho Unity

TILE = 32.0                          # cạnh một ô nền, đơn vị màn hình (2048 px ở 64 px/đơn vị)
BACK_U = (-80.0, 80.0)               # vùng nền xuất ra (u = x)
BACK_V = (-40.0, 64.0)               # (v = 0.5 y + 0.866 z)
DEPTH_HALF = 128.0                   # độ sâu d trong -128..128 ghi vào 0..65535; nền trời = 65535
LAMP_SCALE = 0.5                     # lớp đèn đêm render nửa độ phân giải


def tile_grid():
    tiles = []
    v, row = BACK_V[0], 0
    while v < BACK_V[1] - 1e-6:
        h = min(TILE, BACK_V[1] - v)
        u, col = BACK_U[0], 0
        while u < BACK_U[1] - 1e-6:
            w = min(TILE, BACK_U[1] - u)
            tiles.append({"name": f"{row}_{col}", "u": u, "v": v, "w": w, "h": h})
            u, col = u + w, col + 1
        v, row = v + h, row + 1
    return tiles


def aim_camera(u0, u1, v0, v1, ppu, top_down=False):
    """Camera trực giao dùng lại giữa các lần render (giữ dữ liệu cảnh trong Cycles)."""
    cam = K.scene.camera
    if cam is None:
        cam = make_camera(u0, u1, v0, v1, ppu)
    cam.data.ortho_scale = u1 - u0
    cx, cy = (u0 + u1) / 2, (v0 + v1) / 2
    if top_down:
        cam.location = (cx, cy, 300.0)
        cam.rotation_euler = (0.0, 0.0, 0.0)
    else:
        cam.location = Vector((cx, cy / SIN_E, 0.0)) - FORWARD * 320
        cam.rotation_euler = (math.pi / 2 - K.CAM_ELEVATION, 0, 0)
    r = K.scene.render
    r.resolution_x = int(round((u1 - u0) * ppu))
    r.resolution_y = int(round((v1 - v0) * ppu))
    return cam


def write_png(path, arr):
    """PNG xám/RGB 8 hoặc 16 bit; arr[0] là hàng trên cùng."""
    import struct
    import zlib
    a = np.ascontiguousarray(arr)
    h, w = a.shape[:2]
    ch = 1 if a.ndim == 2 else a.shape[2]
    if a.dtype == np.uint16:
        bits, raw = 16, a.astype(">u2").view(np.uint8).reshape(h, w * ch * 2)
    else:
        bits, raw = 8, a.astype(np.uint8).reshape(h, w * ch)
    rows = np.concatenate([np.zeros((h, 1), np.uint8), raw], axis=1).tobytes()

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    with open(path, "wb") as fh:
        fh.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, bits, {1: 0, 3: 2, 4: 6}[ch], 0, 0, 0))
                 + chunk(b"IDAT", zlib.compress(rows, 6)) + chunk(b"IEND", b""))


def read_exr(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    os.remove(path)
    return px.reshape(h, w, 4)[::-1]


def value_material(name, value_socket_fn):
    """Vật liệu phát sáng mang một giá trị (độ sâu, độ rọi) để đọc lại từ EXR."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    links.new(value_socket_fn(nodes, links), out.inputs["Surface"])
    return m


def depth_material():
    def build(nodes, links):
        geo = nodes.new("ShaderNodeNewGeometry")
        dot = nodes.new("ShaderNodeVectorMath")
        dot.operation = "DOT_PRODUCT"
        links.new(geo.outputs["Position"], dot.inputs[0])
        dot.inputs[1].default_value = FORWARD
        add = nodes.new("ShaderNodeMath")
        add.operation = "ADD"
        links.new(dot.outputs["Value"], add.inputs[0])
        add.inputs[1].default_value = 1000.0
        em = nodes.new("ShaderNodeEmission")
        links.new(add.outputs[0], em.inputs["Color"])
        em.inputs["Strength"].default_value = 1.0
        return em.outputs[0]
    return value_material("Độ sâu", build)


def id_material():
    """Số hiệu vật che: thuộc tính "oid" của vật (hoặc vật nhân bản ra nó); vật dài lấy số hiệu theo ô mặt bằng."""
    def build(nodes, links):
        def attr(name):
            a = nodes.new("ShaderNodeAttribute")
            a.attribute_type = "INSTANCER"
            a.attribute_name = name
            return a.outputs["Fac"]

        def op(kind, a, b=None, c=None):
            m = nodes.new("ShaderNodeMath")
            m.operation = kind
            for k, v in enumerate((a, b, c)):
                if v is None:
                    continue
                if isinstance(v, (int, float)):
                    m.inputs[k].default_value = v
                else:
                    links.new(v, m.inputs[k])
            return m.outputs[0]

        geo = nodes.new("ShaderNodeNewGeometry")
        sep = nodes.new("ShaderNodeSeparateXYZ")
        links.new(geo.outputs["Position"], sep.inputs[0])
        i = op("MINIMUM", op("MAXIMUM", op("FLOOR", op("DIVIDE", op("ADD", sep.outputs["X"], 120.0), CHUNK)), 0.0),
               CHUNK_NX - 1)
        j = op("MINIMUM", op("MAXIMUM", op("FLOOR", op("DIVIDE", op("ADD", sep.outputs["Y"], 104.0), CHUNK)), 0.0),
               CHUNK_NX - 1)
        cell = op("ADD", op("MULTIPLY_ADD", j, CHUNK_NX, i), CHUNK_BASE)
        value = op("MULTIPLY_ADD", attr("ochunk"), cell, attr("oid"))
        em = nodes.new("ShaderNodeEmission")
        links.new(value, em.inputs["Color"])
        em.inputs["Strength"].default_value = 1.0
        return em.outputs[0]
    return value_material("Số hiệu vật", build)


def white_material():
    def build(nodes, links):
        d = nodes.new("ShaderNodeBsdfDiffuse")
        d.inputs["Color"].default_value = (0.8, 0.8, 0.8, 1)
        return d.outputs[0]
    return value_material("Trắng", build)


class Settings:
    """Đổi tạm các thiết lập render rồi trả lại như cũ."""

    def __init__(self, **kw):
        self.kw, self.old = kw, {}

    def __enter__(self):
        for path, value in self.kw.items():
            owner, attr = self.resolve(path)
            self.old[path] = getattr(owner, attr)
            setattr(owner, attr, value)

    def __exit__(self, *exc):
        for path, value in self.old.items():
            owner, attr = self.resolve(path)
            setattr(owner, attr, value)

    @staticmethod
    def resolve(path):
        parts = path.split("__")
        owner = K.scene
        for p in parts[:-1]:
            owner = getattr(owner, p)
        return owner, parts[-1]


def linear_exr_settings(samples):
    return Settings(cycles__samples=samples, cycles__use_denoising=False, cycles__use_adaptive_sampling=False,
                    cycles__filter_width=0.01, view_settings__exposure=0.0, cycles__sample_clamp_direct=0.0,
                    cycles__sample_clamp_indirect=0.0)


def render_exr(path):
    s = K.scene.render.image_settings
    s.file_format, s.color_mode, s.color_depth = "OPEN_EXR", "RGBA", "32"
    K.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return read_exr(path)


def occluder_objects(everything_placed=False):
    """Vật che nhân vật (nhà, cây, tường...): ẩn ở lớp B (cảnh phía sau khi vật che mờ đi).
    everything_placed: ẩn cả mọi thứ đặt theo mẫu (cỏ, đồ vật) — cho bản đồ bóng nhìn từ trên xuống."""
    names = {ob.name for ob in OCCLUDERS}
    out = []
    for ob in bpy.data.objects:
        if ob.name in names or ob.get("occluder"):
            out.append(ob)
        elif everything_placed and (ob.instance_type == "COLLECTION" or
                                    any(c.name.startswith("Mẫu ") for c in ob.users_collection)):
            out.append(ob)
    return out


def set_camera_visible(objs, flag):
    for ob in objs:
        ob.visible_camera = flag


def night_lights():
    """Đèn điểm cho lớp đèn đêm, từ các night_light của mọi đồ vật."""
    made = []
    for i, li in enumerate(WORLD_LIGHTS):
        d = bpy.data.lights.new(f"đèn đêm {i}", "POINT")
        d.energy = 6.0 * li["intensity"] * li["radius"] ** 2
        d.color = li["color"][:3]
        d.shadow_soft_size = 0.12
        d.use_shadow = False          # đèn nằm trong lồng / chụp: không để vỏ đèn chặn hết ánh sáng
        ob = bpy.data.objects.new(f"đèn đêm {i}", d)
        ob.location = li["pos"]
        K.scene.collection.objects.link(ob)
        made.append(ob)
    return made


# Lớp M (mặt nạ chuyển động, nửa độ phân giải): R mặt nước (hồ, suối, ruộng), G thác (1) và bọt chân thác (0,5),
# B lá đung đưa trước gió (cây 1, lúa 0,5, cỏ 0,35). Shader nền làm nước gợn, thác chảy, lá đung đưa theo lớp này.
MOTION_SCALE = 0.5
MOTION_CLASSES = {"PondWater": (1.0, 0.0, 0.0), "Water": (1.0, 0.0, 0.0), "PaddyWater": (0.6, 0.0, 0.0),
                  "FallsWater": (0.0, 1.0, 0.0), "Foam": (0.0, 0.5, 0.0)}
MOTION_SWAY = {"GrassBlade": 0.35, "Grass": 0.35, "Crop": 0.5, "LotusPad": 0.0}


def motion_class(m):
    base = m.name.split(".")[0]
    if base in MOTION_CLASSES:
        return MOTION_CLASSES[base]
    if m.get("leafy"):
        return (0.0, 0.0, MOTION_SWAY.get(base, 1.0))
    return (0.0, 0.0, 0.0)


def motion_materials():
    """Tạm thay bề mặt mọi vật liệu bằng màu phát sáng của lớp M; trả về những gì cần nối lại."""
    saved = []
    for m in bpy.data.materials:
        if not m.use_nodes or m.node_tree is None:
            continue
        nt = m.node_tree
        outs = [n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"]
        if not outs:
            continue
        em = nt.nodes.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (*motion_class(m), 1.0)
        em.inputs["Strength"].default_value = 1.0
        old = []
        for o in outs:
            for name in ("Surface", "Volume", "Displacement"):
                for link in list(o.inputs[name].links):
                    old.append((link.from_socket, link.to_socket))
                    nt.links.remove(link)
            nt.links.new(em.outputs[0], o.inputs["Surface"])
        saved.append((m, em, old))
    return saved


def restore_materials(saved):
    for m, em, old in saved:
        nt = m.node_tree
        nt.nodes.remove(em)
        for a, b in old:
            nt.links.new(a, b)


def export_tiles(out_dir, ppu, samples, layers):
    os.makedirs(out_dir, exist_ok=True)
    scene = K.scene
    scene.render.use_persistent_data = True
    tiles = tile_grid()
    only = [a for a in sys.argv if a.startswith("--only=")]
    if only:
        keep = only[0][len("--only="):].split(",")
        tiles = [t for t in tiles if t["name"] in keep]

    def each(prefix, fmt, scale=1.0, convert=None):
        for t in tiles:
            aim_camera(t["u"], t["u"] + t["w"], t["v"], t["v"] + t["h"], ppu * scale)
            path = os.path.join(out_dir, f"{prefix}_{t['name']}")
            if convert:
                convert(path)
            else:
                render_still(path + "." + fmt.lower().replace("jpeg", "jpg"), samples, fmt)
            print(f"[tong_mon] {prefix} {t['name']} xong", flush=True)

    if "A" in layers:
        each("A", "JPEG")
    if "D" in layers:
        def depth(path):
            px = render_exr(path + ".exr")[..., 0]
            d = px - 1000.0
            enc = np.clip((d + DEPTH_HALF) / (2 * DEPTH_HALF), 0.0, 1.0) * 65535.0
            enc[px < 500.0] = 65535.0
            write_png(path + ".png", np.round(enc).astype(np.uint16))
        world = scene.world
        scene.view_layers[0].material_override = depth_material()
        scene.world = None
        with linear_exr_settings(1):
            each("D", "", convert=depth)
        scene.view_layers[0].material_override = None
        scene.world = world
    if "O" in layers:
        def ids(path):
            px = render_exr(path + ".exr")[..., 0]
            write_png(path + ".png", np.clip(np.round(px), 0, 65535).astype(np.uint16))
        world = scene.world
        scene.view_layers[0].material_override = id_material()
        scene.world = None
        with linear_exr_settings(1):
            each("O", "", convert=ids)
        scene.view_layers[0].material_override = None
        scene.world = world
    if "B" in layers:
        occ = occluder_objects()
        set_camera_visible(occ, False)
        for ob in occ:
            ob.visible_shadow = False
        each("B", "JPEG")
        set_camera_visible(occ, True)
        for ob in occ:
            ob.visible_shadow = True
    if "L" in layers:
        sun = bpy.data.objects.get("sun")
        sun.hide_render = True
        strengths = []
        for n in scene.world.node_tree.nodes:
            if n.type == "BACKGROUND":
                strengths.append((n, n.inputs["Strength"].default_value))
                n.inputs["Strength"].default_value = 0.0
        lamps = night_lights()
        each("L", "JPEG", LAMP_SCALE)
        for ob in lamps:
            bpy.data.objects.remove(ob)
        for n, s in strengths:
            n.inputs["Strength"].default_value = s
        sun.hide_render = False
    if "M" in layers:
        def mask(path):
            px = render_exr(path + ".exr")[..., :3]
            write_png(path + ".png", np.round(np.clip(px, 0.0, 1.0) * 255.0).astype(np.uint8))
        sun = bpy.data.objects.get("sun")
        sun.hide_render = True
        world = scene.world
        scene.world = None
        saved = motion_materials()
        with Settings(cycles__samples=16, cycles__use_denoising=False, cycles__use_adaptive_sampling=False,
                      view_settings__exposure=0.0):
            each("M", "", MOTION_SCALE, convert=mask)
        restore_materials(saved)
        scene.world = world
        sun.hide_render = False


COVER_PPU = 8


def read_png16(path):
    """Đọc PNG xám 16 bit do write_png ghi (lọc 0 mọi hàng); hàng 0 là hàng trên cùng."""
    import struct
    import zlib
    data = open(path, "rb").read()
    pos, idat, w = 8, b"", 0
    while pos < len(data):
        n, tag = struct.unpack(">I4s", data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + n]
        if tag == b"IHDR":
            w, h, bits, kind = struct.unpack(">IIBB", body[:10])
            assert bits == 16 and kind == 0, path
        elif tag == b"IDAT":
            idat += body
        pos += 12 + n
    raw = np.frombuffer(zlib.decompress(idat), np.uint8).reshape(h, 1 + 2 * w)
    assert (raw[:, 0] == 0).all(), path
    return raw[:, 1:].copy().view(">u2").astype(np.uint16)


def export_cover(tile_dir, out_dir):
    """TongMon_Cover.bytes (gzip): số hiệu vật rồi độ sâu (uint16, như ảnh D), hàng 0 ở dưới cùng (v nhỏ nhất).
    Unity đọc chỗ hình nhân vật đứng để biết vật nào đang che nhân vật."""
    step = PPU_TILES // COVER_PPU
    nx = int(round((BACK_U[1] - BACK_U[0]) * COVER_PPU))
    ny = int(round((BACK_V[1] - BACK_V[0]) * COVER_PPU))
    ids = np.zeros((ny, nx), np.uint16)
    depth = np.full((ny, nx), 65535, np.uint16)
    for t in tile_grid():
        o = read_png16(os.path.join(tile_dir, f"O_{t['name']}.png"))[::-1]
        d = read_png16(os.path.join(tile_dir, f"D_{t['name']}.png"))[::-1]
        o, d = o[step // 2::step, step // 2::step], d[step // 2::step, step // 2::step]
        cx = int(round((t["u"] - BACK_U[0]) * COVER_PPU))
        cy = int(round((t["v"] - BACK_V[0]) * COVER_PPU))
        ids[cy:cy + o.shape[0], cx:cx + o.shape[1]] = o
        depth[cy:cy + d.shape[0], cx:cx + d.shape[1]] = d
    depth[ids == 0] = 65535
    os.makedirs(out_dir, exist_ok=True)
    payload = ids.astype("<u2").tobytes() + depth.astype("<u2").tobytes()
    with open(os.path.join(out_dir, "TongMon_Cover.bytes"), "wb") as fh:
        fh.write(gzip.compress(payload, 9))
    used = np.unique(ids)
    print(f"[tong_mon] bản đồ che {nx}x{ny}, {len(used) - 1} số hiệu, theo ô {(used >= CHUNK_BASE).sum()}", flush=True)


# ------------------------------------------------------------------ dữ liệu đi lại

def vec_interp_x_at_y(line, ys):
    pts = sorted(line, key=lambda p: p[1])
    return np.interp(ys, [p[1] for p in pts], [p[0] for p in pts])


def vec_interp_y_at_x(line, xs):
    pts = sorted(line, key=lambda p: p[0])
    return np.interp(xs, [p[0] for p in pts], [p[1] for p in pts])


def drop_edges(H, flat, opened, rise=0.2):
    """Ô mặt bệ mở (flat) kề một ô ngoài lối đi thấp hơn nó quá `rise`: mép bệ, chặn để không bước hụt xuống.
    Bậc không tính (chân bậc sát mặt đất), hai bên bậc do má bậc chặn."""
    e = np.zeros(H.shape, bool)
    a, b = (slice(None), slice(None, -1)), (slice(None), slice(1, None))
    c, d = (slice(None, -1), slice(None)), (slice(1, None), slice(None))
    for here, there in ((a, b), (b, a), (c, d), (d, c)):
        e[here] |= flat[here] & ~opened[there] & (H[there] < H[here] - rise)
    return e


def fine_raster(g, polys):
    """Raster ở nửa ô rồi gộp: vật mảnh (lan can, cột) không lọt lưới."""
    f = Grid(g.x0, g.y0, g.x0 + g.nx * g.cell, g.y0 + g.ny * g.cell, g.cell / 2)
    a = f.raster(polys)
    return a[0::2, 0::2] | a[1::2, 0::2] | a[0::2, 1::2] | a[1::2, 1::2]


def height_and_walk():
    g = Grid(L.DATA_X[0], L.DATA_Y[0], L.DATA_X[1], L.DATA_Y[1], L.DATA_CELL)
    GX, GY = np.meshgrid(g.cx, g.cy)
    H = np.full(GX.shape, L.Z0, float)
    for _, top, _, outline, _, _ in L.TIERS:
        m = g.raster([outline])
        H[m] = np.maximum(H[m], top)
    base = H.copy()
    paved = np.zeros(H.shape, bool)
    for name, sz, poly, _ in L.SURFACES:
        m = g.raster([poly]) & (np.abs(base - sz) < 0.01)
        if name.startswith("Đảo"):
            H[m] = sz + 0.32
        else:
            paved |= m
    H[paved] += 0.04
    floor = np.zeros(H.shape, bool)     # đi được dù bên dưới là nước (cầu, bậc bắc qua suối)
    for poly, (sx, sy), (dx, dy), length, z0, z1 in RAMPS:
        m = g.raster([poly])
        floor |= m
        t = np.clip(((GX - sx) * dx + (GY - sy) * dy) / length, 0.0, 1.0)
        H[m] = (z0 + (z1 - z0) * t)[m]
    for poly, spec in T.FLOOR:
        m = g.raster([poly])
        floor |= m
        if isinstance(spec, tuple):
            _, x, y, ang, length, z_end, rise = spec
            a = math.radians(ang)
            t = np.clip(((GX - x) * math.cos(a) + (GY - y) * math.sin(a)) / length + 0.5, 0.0, 1.0)
            H[m] = (z_end + rise * 4 * t * (1 - t) + 0.02)[m]
        else:
            H[m] = spec
    # mặt đài truyền tống trận (người đứng lên trên)
    for _, x, y in L.ARRAYS:
        m = (GX - x) ** 2 + (GY - y) ** 2 < (1.16 * 1.15) ** 2
        H[m] = ground(x, y) + 0.2 * 1.15

    # bệ, thềm, bậc của công trình: nhân vật đi lên bậc, đứng trên thềm như nhà thật. Vách tầng (bên dưới) tính theo độ
    # cao trước khi có bệ, để mép bệ không thành "vách" chặn cả dải đất quanh mọi ngôi nhà.
    tiers_h = H.copy()
    solid, opened, flat = [], np.zeros(H.shape, bool), np.zeros(H.shape, bool)
    for kind, poly, (sx, sy), (dx, dy), length, z0, z1 in WALK_FLOOR:
        m = g.raster([poly])
        t = np.clip(((GX - sx) * dx + (GY - sy) * dy) / length, 0.0, 1.0)
        H[m] = (z0 + (z1 - z0) * t)[m]
        if kind == "solid":
            solid.append(poly)
            opened &= ~m
            flat &= ~m
        else:
            opened |= m
            if kind == "open":
                flat |= m
            else:
                flat &= ~m

    blocked = fine_raster(g, WORLD_FOOT + solid) & ~opened
    blocked |= fine_raster(g, WALK_BLOCK)
    blocked |= drop_edges(H, flat, opened)
    # đá chặn đúng khối đá, trừ đá dưới gầm hay sát chân cầu, bậc (trong 0,75 m quanh mặt cầu): không chặn lối lên cầu
    near = dilate(floor, 3)
    rocks = []
    for poly in ROCK_FOOT:
        xs, ys = [p[0] for p in poly], [p[1] for p in poly]
        i0, i1 = int((min(xs) - g.x0) / g.cell), int((max(xs) - g.x0) / g.cell) + 1
        j0, j1 = int((min(ys) - g.y0) / g.cell), int((max(ys) - g.y0) / g.cell) + 1
        if not near[max(0, j0):j1, max(0, i0):i1].any():
            rocks.append(poly)
    print(f"[tong_mon] đá chặn {len(rocks)}/{len(ROCK_FOOT)}")
    blocked |= fine_raster(g, rocks)
    blocked |= g.raster(WATER) & ~floor
    # núi: tính hàm độ cao núi chỉ quanh chân núi
    xw = vec_interp_x_at_y(L.MOUNTAIN_WEST, GY)
    yn = vec_interp_y_at_x(L.MOUNTAIN_NORTH, GX)
    near = np.maximum.reduce([xw - GX, GX + xw, GY - yn]) > -0.5
    for j, i in zip(*np.nonzero(near)):
        if mountain_h(GX[j, i], GY[j, i]) > tiers_h[j, i] + 0.3:
            blocked[j, i] = True
    # vách đá: chênh cao giữa hai ô kề nhau
    cliff = np.zeros(H.shape, bool)
    jx = np.abs(np.diff(tiers_h, axis=1)) > 0.45
    jy = np.abs(np.diff(tiers_h, axis=0)) > 0.45
    cliff[:, 1:] |= jx
    cliff[:, :-1] |= jx
    cliff[1:, :] |= jy
    cliff[:-1, :] |= jy
    blocked |= dilate(cliff, 2)
    tong_mon_walls.clear_bridge_decks(blocked, GX, GY)
    blocked[0, :] = blocked[-1, :] = True
    blocked[:, 0] = blocked[:, -1] = True
    return g, H, ~blocked


def trace_loops(walk):
    """Biên giữa ô đi được và ô bị chặn thành các vòng khép kín (toạ độ đỉnh lưới)."""
    ny, nx = walk.shape
    w = np.zeros((ny + 2, nx + 2), bool)
    w[1:-1, 1:-1] = walk
    out = {}

    def add(js, is_, d0, d1):
        for j, i in zip(js, is_):
            a = (i + d0[0], j + d0[1])
            b = (i + d1[0], j + d1[1])
            out.setdefault(a, []).append(b)

    c = w[1:-1, 1:-1]
    # ô (j, i) của walk ứng với w[j+1, i+1]; đỉnh lưới (i, j) là góc dưới trái của ô (j, i)
    j, i = np.nonzero(c & ~w[:-2, 1:-1])      # dưới bị chặn: đi +x
    add(j, i, (0, 0), (1, 0))
    j, i = np.nonzero(c & ~w[2:, 1:-1])       # trên bị chặn: đi -x
    add(j, i, (1, 1), (0, 1))
    j, i = np.nonzero(c & ~w[1:-1, :-2])      # trái bị chặn: đi -y
    add(j, i, (0, 1), (0, 0))
    j, i = np.nonzero(c & ~w[1:-1, 2:])       # phải bị chặn: đi +y
    add(j, i, (1, 0), (1, 1))

    loops = []
    while out:
        start = next(iter(out))
        loop = [start]
        cur, prev_dir = start, None
        while True:
            nexts = out.get(cur)
            if not nexts:
                break
            if len(nexts) == 1 or prev_dir is None:
                nxt = nexts.pop(0)
            else:
                left = (-prev_dir[1], prev_dir[0])
                order = sorted(nexts, key=lambda p: 0 if (p[0] - cur[0], p[1] - cur[1]) == left else
                               (1 if (p[0] - cur[0], p[1] - cur[1]) == prev_dir else 2))
                nxt = order[0]
                nexts.remove(nxt)
            if not nexts:
                del out[cur]
            prev_dir = (nxt[0] - cur[0], nxt[1] - cur[1])
            cur = nxt
            if cur == start:
                break
            loop.append(cur)
        if len(loop) >= 4:
            loops.append(loop)
    return loops


def simplify(points, eps):
    """Douglas–Peucker cho một vòng khép kín."""
    P = np.asarray(points, float)
    if len(P) < 4:
        return P
    # tách vòng tại hai điểm xa nhau nhất (xấp xỉ)
    far = int(np.argmax(np.sum((P - P[0]) ** 2, axis=1)))

    def dp(a):
        if len(a) < 3:
            return a
        s, e = a[0], a[-1]
        d = e - s
        n = math.hypot(*d)
        if n < 1e-9:
            dist = np.hypot(*(a - s).T)
        else:
            dist = np.abs(d[0] * (a[:, 1] - s[1]) - d[1] * (a[:, 0] - s[0])) / n
        k = int(np.argmax(dist))
        if dist[k] <= eps:
            return np.array([s, e])
        return np.vstack([dp(a[:k + 1])[:-1], dp(a[k:])])

    first = dp(np.vstack([P[:far + 1]]))
    second = dp(np.vstack([P[far:], P[:1]]))
    return np.vstack([first[:-1], second[:-1]])


def export_data(out_dir, write_maps=True):
    os.makedirs(out_dir, exist_ok=True)
    g, H, walk = height_and_walk()
    loops = trace_loops(walk)
    walls = []
    for loop in loops:
        pts = np.array([(g.x0 + i * g.cell, g.y0 + j * g.cell) for i, j in loop])
        s = simplify(pts, 0.11)
        if len(s) >= 3:
            walls.append({"points": [round(float(v), 3) for v in s.reshape(-1)]})
    # đi được từ chỗ xuất hiện tới mọi truyền tống trận?
    def cell(x, y):
        return int((y - g.y0) / g.cell), int((x - g.x0) / g.cell)
    reach = np.zeros(walk.shape, bool)
    reach[cell(*L.SPAWN)] = True
    while True:
        grown = dilate(reach, 4) & walk
        if (grown == reach).all():
            break
        reach = grown
    for name, x, y in L.ARRAYS:
        print(f"[tong_mon] tới {name}: {'được' if reach[cell(x, y)] else 'KHÔNG ĐƯỢC'}", flush=True)
    print(f"[tong_mon] vùng đi tới được {reach.sum() / walk.sum() * 100:.1f}% chỗ đi được", flush=True)
    # ảnh kiểm tra: độ cao xám, ô bị chặn đỏ, chỗ đi được mà không tới được xanh (chỉ để xem)
    shade = np.clip(40 + H * 12, 0, 255)
    dbg = np.stack([np.where(walk, np.where(reach, shade, 30), 200), np.where(walk, np.where(reach, shade, 60), shade * 0.3),
                    np.where(walk, np.where(reach, shade, 230), shade * 0.3)], -1)
    write_png(os.path.join(out_dir, "_walk.png"), dbg[::-1].astype(np.uint8))
    heights = np.clip(np.round(H * 100.0), -32768, 32767).astype("<i2")
    with open(os.path.join(out_dir, "TongMon_Height.bytes"), "wb") as fh:
        fh.write(heights.tobytes())
    print(f"[tong_mon] lưới {g.nx}x{g.ny}, đi được {walk.mean() * 100:.1f}%, {len(walls)} vòng va chạm, "
          f"{sum(len(w['points']) // 2 for w in walls)} điểm", flush=True)

    def z_at(x, y):
        i, j = int((x - g.x0) / g.cell), int((y - g.y0) / g.cell)
        return float(H[min(max(j, 0), g.ny - 1), min(max(i, 0), g.nx - 1)])

    lamps = [{"x": round(li["pos"][0], 3), "y": round(li["pos"][1], 3), "z": round(li["pos"][2], 3),
              "r": li["color"][0], "g": li["color"][1], "b": li["color"][2],
              "intensity": li["intensity"], "radius": li["radius"]} for li in WORLD_LIGHTS]
    ponds = []
    for name, x, y, rx, ry, _ in L.PONDS:
        island = [(sx, sy) for sname, sz, poly, _ in L.SURFACES if sname.startswith("Đảo")
                  for sx, sy in [tuple(np.mean(np.array(poly), axis=0))] if (sx - x) ** 2 / rx ** 2 + (sy - y) ** 2 / ry ** 2 < 1]
        ponds.append({"name": name, "x": x, "y": y, "rx": rx, "ry": ry, "z": round(pond_level(x, y)[0] + 0.035, 3),
                      "islandX": island[0][0] - x if island else 0.0, "islandY": island[0][1] - y if island else 0.0,
                      "islandR": 2.2 if island else 0.0})
    meta = {
        "ppu": PPU_TILES, "depthHalf": DEPTH_HALF, "lampScale": LAMP_SCALE,
        "tiles": tile_grid(),
        "grid": {"x0": g.x0, "y0": g.y0, "cell": g.cell, "nx": g.nx, "ny": g.ny},
        "walls": walls,
        "arrays": [{"name": n, "x": x, "y": y, "z": round(z_at(x, y), 3)} for n, x, y in L.ARRAYS],
        "lamps": lamps,
        "smoke": [{"x": x, "y": y, "z": round(z_at(x, y), 3), "height": h} for x, y, h in L.SMOKE],
        "ponds": ponds,
        "falls": [{"name": n, "x": round(x, 2), "y": round(y, 2), "z": round(z, 3), "w": w} for n, x, y, z, w in FALLS_FEET],
        "fireflies": [{"x0": a, "y0": b, "x1": c, "y1": d} for a, b, c, d in L.FIREFLIES],
        "districts": [{"name": n, "x0": a, "y0": b, "x1": c, "y1": d} for n, a, b, c, d in L.DISTRICTS],
        "spawn": {"x": L.SPAWN[0], "y": L.SPAWN[1]},
        "map": {"x0": L.DATA_X[0], "y0": L.DATA_Y[0], "x1": L.DATA_X[1], "y1": L.DATA_Y[1]},
        "back": {"u0": BACK_U[0], "v0": BACK_V[0], "u1": BACK_U[1], "v1": BACK_V[1]},
        "cover": {"u0": BACK_U[0], "v0": BACK_V[0], "ppu": COVER_PPU,
                  "nx": int(round((BACK_U[1] - BACK_U[0]) * COVER_PPU)),
                  "ny": int(round((BACK_V[1] - BACK_V[0]) * COVER_PPU))},
    }
    with open(os.path.join(out_dir, "TongMon.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, ensure_ascii=False, indent=1)
    # mái che: chỉ nhà cửa đặt theo mẫu; cây cối, đá, tường, vách núi thì không
    roofs = do_khoi.Roofs(g, H)
    for _, _, points in do_khoi.placed(lambda name, ob: not name.startswith(OPEN_SKY) and not ob.hide_render):
        roofs.add(points)
    tong_mon_walls.export(out_dir, meta, roofs.grid())
    if write_maps:
        export_maps(out_dir, g)


def export_maps(out_dir, g):
    """Bản đồ nhìn thẳng từ trên xuống (cho phím M) và độ rọi nắng của mặt đất (bóng đổ lên nhân vật)."""
    scene = K.scene
    x0, x1, y0, y1 = g.x0, g.x0 + g.nx * g.cell, g.y0, g.y0 + g.ny * g.cell
    # 1. bản đồ màu, 6 px/m
    aim_camera(x0, x1, y0, y1, 6, top_down=True)
    render_still(os.path.join(out_dir, "TongMon_Map.jpg"), 24, "JPEG")
    # phong cách anime trộn pixel (phong_cach.py): đổi màu, nét cọ nhẹ ngay trên ảnh vừa render
    import phong_cach as PC
    PC.style_map_file(os.path.join(out_dir, "TongMon_Map.jpg"))
    # 2. độ rọi: mọi thứ trắng, nhà/cây/đồ vật ẩn khỏi camera nhưng vẫn đổ bóng. Thảm cỏ thì không đổ bóng: ngọn cỏ
    # làm nhân vật đi trên bãi cỏ tối sáng lấm tấm (như the_gioi.sun_map)
    aim_camera(x0, x1, y0, y1, 1.0 / g.cell, top_down=True)
    hidden = occluder_objects(everything_placed=True)
    set_camera_visible(hidden, False)
    grass = [ob for ob in bpy.data.objects
             if ob.instance_type == "COLLECTION" and ob.name.startswith("Cỏ ") and not ob.hide_render]
    for ob in grass:
        ob.hide_render = True
    scene.view_layers[0].material_override = white_material()
    with linear_exr_settings(16), Settings(cycles__use_denoising=True, cycles__filter_width=1.0):
        lum = render_exr(os.path.join(out_dir, "_shade.exr"))[..., :3].mean(axis=2)[::-1]   # hàng 0 = phía nam
    scene.view_layers[0].material_override = None
    for ob in grass:
        ob.hide_render = False
    set_camera_visible(hidden, True)
    lo, hi = np.percentile(lum, 3), np.percentile(lum, 97)
    shade = np.clip((lum - lo) / max(hi - lo, 1e-6), 0.0, 1.0)
    with open(os.path.join(out_dir, "TongMon_Shade.bytes"), "wb") as fh:
        fh.write(np.round(shade * 255).astype(np.uint8).tobytes())
    print(f"[tong_mon] độ rọi: thấp {lo:.3f}, cao {hi:.3f}", flush=True)


PPU_TILES = 64


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    mode = args[0] if args else "preview"
    if mode == "cover":
        # cover <thư mục ô nền có O_ và D_> <thư mục ra>
        export_cover(os.path.abspath(args[1]), os.path.abspath(args[2]))
        return
    build()
    setup_light()
    K.set_mode("color")
    if mode == "save":
        make_camera(L.VIEW_U[0], L.VIEW_U[1], L.VIEW_V[0], L.VIEW_V[1], 8)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args[1]))
    elif mode == "preview":
        ppu = float(args[2]) if len(args) > 2 else 8
        samples = int(args[3]) if len(args) > 3 else 16
        make_camera(L.VIEW_U[0], L.VIEW_U[1], L.VIEW_V[0], L.VIEW_V[1], ppu)
        render_still(os.path.abspath(args[1]), samples)
    elif mode == "view":
        u0, u1, v0, v1, ppu = (float(a) for a in args[2:7])
        samples = int(args[7]) if len(args) > 7 else 24
        make_camera(u0, u1, v0, v1, ppu)
        render_still(os.path.abspath(args[1]), samples)
    elif mode == "views":
        # views <prefix> <samples> u0,u1,v0,v1,ppu ...
        samples = int(args[2])
        for i, spec in enumerate(args[3:]):
            u0, u1, v0, v1, ppu = (float(a) for a in spec.split(","))
            aim_camera(u0, u1, v0, v1, ppu)
            render_still(os.path.abspath(f"{args[1]}_{i}.png"), samples)
    elif mode == "tiles":
        # tiles <out_dir> [samples] [lớp: A,D,O,B,L] [--only=0_0,1_2]
        samples = int(args[2]) if len(args) > 2 and args[2].isdigit() else 32
        layers = args[3] if len(args) > 3 and not args[3].startswith("--") else "A,D,B,L"
        export_tiles(os.path.abspath(args[1]), PPU_TILES, samples, layers.split(","))
    elif mode == "data":
        export_data(os.path.abspath(args[1]), "--no-maps" not in args)
    elif mode == "list":
        # list <tệp>: mọi vật đặt theo mẫu (tên, toạ độ) — so hai lần dựng xem đổi bố cục có làm xê dịch cảnh không
        with open(os.path.abspath(args[1]), "w", encoding="utf-8") as f:
            for ob in sorted(bpy.data.objects, key=lambda o: o.name):
                if ob.instance_type == "COLLECTION":
                    t = ob.matrix_world.translation
                    f.write(f"{ob.name} {t.x:.3f} {t.y:.3f} {t.z:.3f}" + chr(10))


if __name__ == "__main__":
    main()
