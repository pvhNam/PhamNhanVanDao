"""Đất của thế giới mở (KE_HOACH_THE_GIOI.md, mục 5.4): địa hình, sông suối, cây cỏ, kết giới, cách đặt công trình,
lưới đi lại và cách chia ô nền. the_gioi.py dựng cảnh theo thứ tự:

    prepare() → build(D) của từng tệp bố cục vùng (vung_*.py) → nature() → walk() → tiles() → ward()
    → ground(), water(), grass()

Địa hình, màu đất, sông, đường, mật độ cây đều tính bằng quy_hoach.py (bố cục đã duyệt ngày 16/12/2026), nên cảnh
khớp ảnh đã duyệt; dời sông, đường, mặt bằng thì sửa ở đó. Toạ độ thế giới chung với tông môn: x đông, y bắc, z cao
(mét); phép chiếu như tông môn: u = x, v = 0.5·y + 0.866·z.

Hai lưới:
  data  CELL m, phủ lõi các vùng đã dựng (rộng thêm 4 m): độ cao, đi lại, dữ liệu xuất cho Unity.
  land  MESH_CELL m, rộng hơn nhiều (mọi chỗ camera có thể thấy): lưới mặt đất render, màu đất, mật độ cây.

Chỗ đi được:
  - nằm trong lõi (đa giác ranh giới) của một vùng đã dựng, cách ranh giới ngoài ít nhất INSET;
  - camera từ đó không thấy ô nền nào của tông môn (tông môn chưa dựng lại chung với thế giới, giai đoạn 5);
  - đất không dốc quá SLOPE_WALK, không ngập nước, không bị đất phía nam che khuất (camera chúc 30°: sườn dốc phía
    nam cao hơn tia nhìn thì che mất nhân vật, mà mặt đất không mờ đi như nhà cửa);
  - không vướng nhà, cây, đá.
Chỗ đất đi được mà bị chặn chỉ vì hai luật đầu thì dựng kết giới (cột trấn giới, dây bùa) để người chơi hiểu vì sao
không đi tiếp được.
"""
import math
import random

import bpy
import numpy as np

import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q
import the_gioi_anh as P
import sect_assets as A
import sect_kit as K
import the_gioi_layout as W
import tong_mon as TM
import tong_mon_parts as T

CELL = 0.25                 # lưới đi lại (m)
MESH_CELL = 0.5             # lưới mặt đất render (m)
DEPTH_HALF = 256.0          # độ sâu d = 0.866·y − 0.5·z của thế giới nằm trong −256..256 (tông môn: 128)
SIN_E, COS_E = 0.5, math.cos(math.radians(30.0))
TAN_VIEW = math.tan(math.radians(30.0))
SLOPE_WALK = 0.9            # dốc hơn (m/m) thì không đi được
SEEN = 0.9                  # phần thân nhân vật (m trên chân) luôn phải thấy được, không bị đất phía nam che
INSET = 0.5                 # chỗ đi được cách ranh giới ngoài của các vùng đã dựng ít nhất chừng này (m)
WARD_STEP = 5.0             # khoảng cách cột trấn giới (m)
WARD_LINK = 8.6             # hai cột gần hơn chừng này thì nối dây bùa
WARD_GAP = 3.2              # hai cột không đứng gần nhau hơn chừng này
LAND_MARGIN = (46.0, 112.0, 46.0, 46.0)     # lưới mặt đất rộng hơn lõi: tây, nam, đông, bắc (m)

FLOORS = []     # mặt đứng được dựng thẳng (bệ đá, đài trận): (đa giác, z)
RAMPS = []      # bậc, dốc: (đa giác, điểm đầu, hướng, dài, z đầu, z cuối)
CLEAR = []      # đa giác không mọc cây, đá, bụi (sân trại, nền đền)
RAILS = []      # lan can cầu: chỉ chặn trong va chạm xuất ra (late_walk), không tính là vật cản lúc rải cây cỏ
PAVED = []      # đa giác lát đá (đường, sân trong trại): không mọc cỏ
YARDS = []      # sân đất nện tô lên mặt đất: (tâm x, tâm y, rộng, cao, bo góc, độ đậm)
PLACES = []     # chỗ phải đi tới được: (tên, x, y)
TELEPORTS = []  # truyền tống trận đã đặt: mỗi trận là một chỗ xuất phát khi loang tìm chỗ đi tới được
NEXT_ID = {}    # số thứ tự vật che đã cấp theo mã số vùng
G = {}          # lưới, độ cao, mặt nạ đã tính
RIMS = {}       # bờ hồ có tường đã dò (lake_rim): tên hồ → [(góc độ, bán kính mép nước, có tường)]
RIM_STEP = 2.0  # bước góc khi dò bờ hồ (độ)
WALL_THICK = 0.7    # bề dày tường đá kè bờ nước (m)

# Màu cỏ từng vùng: nhân với màu cỏ của tông môn (tuyến tính)
TINT = {
    "tien_phong_doanh": (1.0, 1.0, 1.0),
    "van_yeu": (0.66, 0.84, 0.76),
    "than_thao": (1.14, 1.18, 1.0),
    "linh_thach": (0.95, 0.9, 0.8),
    "huyen_tinh": (0.95, 1.0, 1.0),
    "yeu_vuong": (0.75, 0.6, 0.58),
    "huyet_thu": (1.45, 0.95, 0.6),
    "bach_duoc": (1.05, 1.1, 0.95),
}

# Rừng già Vạn Yêu Lâm: lá sẫm hơn cây tông môn, ba sắc (xanh sẫm, xanh vàng, xanh lam) cho tán rừng không đều màu
T.TREE_LOOKS.setdefault("forest", (((0.035, 0.12, 0.03), (0.13, 0.25, 0.06)), ((0.012, 0.04, 0.012), (0.03, 0.08, 0.02)),
                                   (0.1, 0.075, 0.055)))
T.TREE_LOOKS.setdefault("forest_b", (((0.07, 0.15, 0.025), (0.24, 0.32, 0.06)), ((0.02, 0.05, 0.012), (0.05, 0.1, 0.02)),
                                     (0.12, 0.09, 0.06)))
T.TREE_LOOKS.setdefault("forest_c", (((0.02, 0.085, 0.045), (0.08, 0.19, 0.1)), ((0.008, 0.03, 0.015), (0.02, 0.06, 0.03)),
                                     (0.085, 0.07, 0.06)))


# ================================================================== lưới

def prepare():
    """Tính lưới data và land: độ cao, màu, mật độ cây, sông."""
    polys = [r["poly"] for r in W.built()]
    xs = [p[0] for poly in polys for p in poly]
    ys = [p[1] for poly in polys for p in poly]
    x0, y0, x1, y1 = min(xs), min(ys), max(xs), max(ys)
    box = (x0 - 4.0, y0 - 4.0, x1 + 4.0, y1 + 4.0)
    G["data"] = TM.Grid(*box, CELL)
    G["dq"] = Q.Grid(*box, CELL)
    G["Ht"] = Q.height(G["dq"])
    w, s, e, n = LAND_MARGIN
    gl = Q.Grid(x0 - w, y0 - s, x1 + e, y1 + n, MESH_CELL)
    H = Q.height(gl)
    _, masks = Q.paint(gl, H)
    G.update(land=gl, H=H, masks=masks, dens=Q.tree_density(gl, H, masks))
    G["rivers"] = rivers(gl)
    print(f"[the_gioi] lưới đi lại {G['data'].nx}x{G['data'].ny}, mặt đất {gl.nx}x{gl.ny} "
          f"(x {gl.x0:.0f}..{gl.x1:.0f}, y {gl.y0:.0f}..{gl.y1:.0f}), {len(G['rivers'])} sông suối", flush=True)


def rivers(g):
    """Sông suối khoét lòng chạy qua lưới g. half: nửa bề rộng mặt nước (chỗ bờ dốc gặp mức nước). Suối đá (Q.RIVERS có
    brook): đường mịn và mặt nước từng điểm của Q.brook_course, half là nửa rộng lớn nhất (vũng mạch nước)."""
    out = []
    for r in Q.RIVERS:
        if not r["carve"]:
            continue
        xs, ys = [p[0] for p in r["pts"]], [p[1] for p in r["pts"]]
        if max(xs) < g.x0 or min(xs) > g.x1 or max(ys) < g.y0 or min(ys) > g.y1:
            continue
        if "brook" in r:
            c = Q.brook_course(r)
            out.append(dict(name=r["name"], pts=c["pts"], levels=c["levels"], brook=c,
                            half=float(Q.brook_water_half(c, np.zeros(1))[0])))
            continue
        out.append(dict(name=r["name"], pts=r["pts"], levels=r["levels"], half=r["half"] + 1.0 / r["slope"]))
    return out


def flooded(g, H, rise=0.0):
    """Chỗ ngập nước trên lưới g (H: độ cao đất) và mức nước ở đó."""
    wet = np.zeros(H.shape, bool)
    level = np.full(H.shape, -1e9)
    for r in G["rivers"]:
        d, s, cum = g.along(r["pts"], r["half"] + 3.0)
        lv = np.interp(s, cum, r["levels"])
        near = d < r["half"] + 2.5
        level = np.where(near, np.maximum(level, lv), level)
        if "brook" in r:        # suối đá: đúng bề rộng mặt nước từng chỗ (ngoài gờ bờ, đất đắp có thể thấp hơn mặt nước)
            wet |= (d < Q.brook_water_half(r["brook"], s) + 0.05) & (H < lv - 0.02 + rise)
        else:
            wet |= (d < r["half"] + 0.6) & (H < lv - 0.02 + rise)
    for lk in Q.LAKES:
        d = Q.lake_dist(g.X, g.Y, lk)
        level = np.where(d < lk["r"] + 6.0, np.maximum(level, lk["level"]), level)
        inside = d < lk["r"] + 5.0
        if "wall" in lk:
            # góc nào mép nước lùi về tường thì nước chỉ tới tường, ngoài tường là đất khô
            rim = lake_rim(lk)
            k = np.round(np.degrees(np.arctan2(g.Y - lk["y"], g.X - lk["x"])) / RIM_STEP).astype(int) % len(rim)
            edge = np.array([e for _, e, _ in rim])[k]
            inside = np.where(edge < lk["r"] + 7.0, np.hypot(g.X - lk["x"], g.Y - lk["y"]) < edge, inside)
        wet |= inside & (H < lk["level"] - 0.02 + rise)
    return wet, level


def lava_mask(g, pad=0.0):
    """Chỗ có dung nham trên lưới g (Q.Grid): vực dung nham, các dòng chảy trên sườn núi lửa, miệng núi lửa."""
    c = Q.LAVA_CHASM
    d, _, _ = g.along(c["pts"], c["half"] + 4.0 + pad)
    m = d < c["half"] + 0.6 + pad
    for f in Q.LAVA_FLOWS:
        d, _, _ = g.along(f, 4.0 + pad)
        m |= d < 1.5 + pad
    v = Q.VOLCANO
    m |= np.hypot(g.X - v["x"], g.Y - v["y"]) < v["crater"] + pad
    return m


def sample(g, A, x, y):
    """Nội suy song tuyến mảng A (theo tâm ô của lưới g) tại các điểm x, y (số hoặc mảng)."""
    fx = (np.asarray(x, float) - g.x0) / g.cell - 0.5
    fy = (np.asarray(y, float) - g.y0) / g.cell - 0.5
    i = np.clip(np.floor(fx).astype(int), 0, g.nx - 2)
    j = np.clip(np.floor(fy).astype(int), 0, g.ny - 2)
    tx = np.clip(fx - i, 0.0, 1.0)
    ty = np.clip(fy - j, 0.0, 1.0)
    a = A[j, i] * (1 - tx) + A[j, i + 1] * tx
    b = A[j + 1, i] * (1 - tx) + A[j + 1, i + 1] * tx
    return a * (1 - ty) + b * ty


def terrain(x, y):
    """Độ cao đất tự nhiên (chưa tính bệ, bậc)."""
    g = G["dq"]
    if g.x0 + 0.5 < x < g.x1 - 0.5 and g.y0 + 0.5 < y < g.y1 - 0.5:
        return float(sample(g, G["Ht"], x, y))
    return float(sample(G["land"], G["H"], x, y))


def ground(x, y):
    """Độ cao đặt đồ vật: mặt bệ nếu nằm trên bệ dựng thẳng, không thì mặt đất."""
    for poly, z in reversed(FLOORS):
        if W.inside(poly, x, y):
            return z
    return terrain(x, y)


def taken(g, arr, x, y):
    """Ô chứa (x, y) đã bị chiếm trong mảng arr, hoặc nằm ngoài lưới g."""
    i, j = int((x - g.x0) / g.cell), int((y - g.y0) / g.cell)
    return not (0 <= i < g.nx and 0 <= j < g.ny) or bool(arr[j, i])


# ================================================================== đặt vật

def new_id(x, y):
    """Số hiệu vật che = mã số vùng chứa gốc vật · 4096 + số thứ tự trong vùng."""
    code = W.code_at(x, y)
    n = NEXT_ID.get(code, 0) + 1
    if n >= W.ID_BLOCK:
        raise SystemExit(f"Vùng mã {code} đã hết số hiệu vật che ({W.ID_BLOCK - 1}).")
    NEXT_ID[code] = n
    return code * W.ID_BLOCK + n


# cây cỏ thấp nhân vật lội qua: không vẽ vào lớp độ sâu D_ và lớp số hiệu O_, nên không bao giờ che nhân vật (nhân vật
# vẽ đè lên cỏ). Cỏ cao phía nam từng che nửa người nhân vật đứng ngay sau nó.
SOFT = ("Cỏ ", "Búi cỏ ", "Dương xỉ ", "Nấm ", "Bụi khô ", "Khóm hoa ", "Rêu lát ")


# occlude=GHOST: vật thấp nhân vật đứng lên hoặc đi sát (bậc đá trên đường, đài truyền tống trận, luống thuốc, rào):
# không bao giờ mờ, vẫn có trong lớp B (cảnh phía sau). Chúng có số hiệu riêng để pixel_canh.py nhận ra (canh.json, mục
# thap): số đó không ghi vào O_, độ sâu là độ sâu thật nên che được người đứng sau, riêng mặt bậc, mặt đài lùi về đúng mặt
# đi lại để không cắt chân người đứng trên (vat_thap).
GHOST = "ghost"


def place(key, fn, x, y, z=None, yaw=0.0, scale=1.0, occlude=True, block=True, oid=None):
    """Nhân bản mẫu `key` (dựng một lần bằng fn ở gốc toạ độ) tới (x, y). occlude: vật che nhân vật (mờ khi che,
    ẩn ở lớp B), số hiệu theo vùng chứa (x, y); GHOST: xem trên. Mẫu đã dùng làm vật che thì luôn là vật che. Mẫu có tên
    mở đầu bằng một mục của SOFT (cây cỏ thấp, không chặn, không che) thì không vẽ vào lớp D_, O_. oid: số hiệu cho sẵn,
    không lấy số kế tiếp trong dãy (canh_dinh.py)."""
    z = ground(x, y) if z is None else z
    em = TM.place(key, fn, x, y, z, yaw, scale, occlude=False, block=block)
    if key.startswith(SOFT) and not occlude and not block:
        em["soft"] = True
    if occlude == GHOST:
        em["oid"] = new_id(x, y)
        em["ochunk"] = 0
        em["ghost"] = True
        TM.OCCLUDERS.append(em)
    elif occlude:
        em["oid"] = new_id(x, y) if oid is None else oid
        em["ochunk"] = 0
        TM.OCCLUDERS.append(em)
        for ob in TM.PROTOS[key][3]:
            ob["occluder"] = True
    return em


def direct(fn, x, y, occlude=True):
    """Dựng thẳng theo toạ độ thế giới (tường đổ, bệ đá, cầu); cả nhóm vật chung một số hiệu theo (x, y). occlude=GHOST:
    xem GHOST."""
    new = TM.direct(fn)
    if occlude:
        oid = new_id(x, y)
        for ob in new:
            ob["oid"] = oid
            ob["ochunk"] = 0
            if occlude == GHOST:
                ob["ghost"] = True
        TM.OCCLUDERS.extend(new)
    return new


def kit(name):
    return A.ASSETS[name][0]


def teleport(x, y, scale=1.15):
    """Truyền tống trận nằm phẳng, đứng lên được (mặt đài cao 0,2 m)."""
    z = ground(x, y)
    TELEPORTS.append((x, y))
    place("TruyenTongTran", kit("TruyenTongTran"), x, y, z, 0.0, scale, occlude=GHOST, block=False)
    FLOORS.append((dais(x, y, scale), z + 0.2 * scale))
    CLEAR.append([(x - 2.6, y - 2.6), (x + 2.6, y - 2.6), (x + 2.6, y + 2.6), (x - 2.6, y + 2.6)])


def dais(x, y, scale=1.15):
    """Mặt đài truyền tống trận: hình tám cạnh."""
    r = 1.16 * scale
    return [(x + r * math.cos(math.tau * (k + 0.5) / 8), y + r * math.sin(math.tau * (k + 0.5) / 8)) for k in range(8)]


def on_teleport():
    """Ô lưới dữ liệu nằm trên mặt đài của một truyền tống trận."""
    return G["data"].raster([dais(x, y) for x, y in TELEPORTS])


def rect(cx, cy, hx, hy):
    return [(cx - hx, cy - hy), (cx + hx, cy - hy), (cx + hx, cy + hy), (cx - hx, cy + hy)]


# ================================================================== cây cỏ

def tree_kind(kind, v):
    """Mẫu cây theo kiểu cây của quy_hoach: (khoá mẫu, hàm dựng, khoảng tỉ lệ)."""
    if kind == "co_thu":
        look = ("forest", "forest_b", "forest_c")[v]
        return f"Cổ thụ {v}", (lambda: T.broadleaf(look, 101 + 13 * v)), (2.7, 3.7)
    if kind == "cay":
        look = ("green", "green", "maple")[v]
        return f"Cây {look} {v}", (lambda: T.broadleaf(look, 3 + 7 * v)), (1.8, 2.5)
    if kind == "thong":
        return f"Thông {v}", (lambda: A.pine_tree(5 + 12 * v)), (2.3, 3.4)
    if kind == "anh_dao":
        return f"Anh đào {v}", (lambda: T.broadleaf("cherry", 3 + 7 * v)), (1.8, 2.4)
    if kind == "nam":
        return f"Nấm khổng lồ {v}", (lambda: KV.giant_mushroom(v)), (0.75, 1.3)
    if kind == "cay_kho":
        return f"Cây khô {v}", (lambda: KV.dead_tree(40 + v)), (0.85, 1.3)
    return None


def cell_rnd(salt, i, j):
    """Mỗi ô rải một dãy ngẫu nhiên riêng: sửa bố cục chỗ nào thì cây cỏ chỉ đổi quanh chỗ đó."""
    return random.Random((salt * 100_003 + j) * 100_003 + i)


def busy_mask(g, grow):
    """Chỗ đã có công trình (vật cản, bệ, bậc, sân dọn) trên lưới g (TM.Grid), nới thêm `grow` ô."""
    polys = TM.WORLD_FOOT + [p for p, _ in FLOORS] + [r[0] for r in RAMPS] + CLEAR
    return TM.dilate(g.raster(polys), grow)


def in_glade(x, y):
    return any(math.hypot(x - cx, y - cy) < r for cx, cy, r in Q.GLADES)


def nature():
    """Cây (theo mật độ của quy_hoach), bụi, đá, cây đổ trên cả lưới mặt đất."""
    gl, dens, masks = G["land"], G["dens"], G["masks"]
    tg = TM.Grid(gl.x0, gl.y0, gl.x1, gl.y1, gl.cell)
    busy = busy_mask(tg, 3)
    counts = {}
    for salt, kind in enumerate(("co_thu", "cay", "thong", "anh_dao", "nam", "cay_kho")):
        D = dens[kind]
        if D.max() < 0.02:
            continue
        step = Q.TREE_KINDS[kind][0]
        for j in range(int((gl.y1 - gl.y0) / step)):
            for i in range(int((gl.x1 - gl.x0) / step)):
                rnd = cell_rnd(10 + salt, i, j)
                x = gl.x0 + (i + 0.5 + rnd.uniform(-0.38, 0.38)) * step
                y = gl.y0 + (j + 0.5 + rnd.uniform(-0.38, 0.38)) * step
                if rnd.random() >= sample(gl, D, x, y) or taken(tg, busy, x, y):
                    continue
                if in_glade(x, y) or any(math.hypot(x - cx, y - cy) < r for cx, cy, r in Q.NO_TREES):
                    new_id(x, y)
                    continue
                v = rnd.randrange(3)
                key, fn, (s0, s1) = tree_kind(kind, v)
                big = 1.3 if kind == "co_thu" and rnd.random() < 0.1 else 1.0     # thỉnh thoảng một cây cổ thụ lớn
                place(key, fn, x, y, terrain(x, y) - 0.05, rnd.uniform(0, 360), rnd.uniform(s0, s1) * big)
                counts[kind] = counts.get(kind, 0) + 1
    # bụi, đá, cây đổ, đá rêu
    forest = dens["co_thu"]
    trees = dens["cay"] + dens["thong"]
    road = masks["road"]
    slope = masks["slope"]
    rm = Q.region_masks(gl, 4.0)
    hot = lava_mask(gl, 2.0)
    step = 3.2
    for j in range(int((gl.y1 - gl.y0) / step)):
        for i in range(int((gl.x1 - gl.x0) / step)):
            rnd = cell_rnd(20, i, j)
            x = gl.x0 + (i + 0.5 + rnd.uniform(-0.4, 0.4)) * step
            y = gl.y0 + (j + 0.5 + rnd.uniform(-0.4, 0.4)) * step
            if taken(tg, busy, x, y) or sample(gl, road, x, y) < 1.5:
                continue
            f, t, sl = float(sample(gl, forest, x, y)), float(sample(gl, trees, x, y)), float(sample(gl, slope, x, y))
            wet = sample(gl, masks["water"], x, y) > 0.02
            if wet or sl > 1.4:
                continue
            z = terrain(x, y)
            p = rnd.random()
            if in_glade(x, y):
                if p < 0.42 * f + 0.22 * t:
                    new_id(x, y)                # bụi bị bỏ vẫn chiếm một số hiệu
                continue
            if p < 0.42 * f + 0.22 * t:
                v = rnd.randrange(4)
                look = "forest" if f > 0.2 else ("green" if v < 3 else "maple")
                place(f"Bụi {look} {v}", lambda v=v, look=look: T.shrub(60 + v, look), x, y, z - 0.05, rnd.uniform(0, 360),
                      rnd.uniform(1.3, 2.1), block=False)
                counts["bụi"] = counts.get("bụi", 0) + 1
            elif p < 0.42 * f + 0.22 * t + 0.05 + 0.3 * Q.smooth(0.45, 1.0, sl):
                v = rnd.randrange(3)
                red, black = float(sample(gl, rm["huyet_thu"], x, y)), float(sample(gl, rm["yeu_vuong"], x, y))
                if taken(gl, hot, x, y):
                    continue
                if black > 0.5:
                    place(f"Đá bazan {v}", lambda v=v: KV.basalt_rock(v), x, y, z - 0.1, rnd.uniform(0, 360),
                          rnd.uniform(0.8, 1.5), occlude=False, block=False)
                elif red > 0.5:
                    place(f"Đá đỏ {v}", lambda v=v: KV.red_rock(v), x, y, z - 0.1, rnd.uniform(0, 360),
                          rnd.uniform(0.8, 1.6), occlude=False, block=False)
                else:
                    place(f"Đá {v}", lambda v=v: T.rock_cluster(70 + v), x, y, z - 0.08, rnd.uniform(0, 360),
                          rnd.uniform(0.9, 1.7), occlude=False, block=False)
                counts["đá"] = counts.get("đá", 0) + 1
            elif p < 0.62 and float(sample(gl, rm["huyet_thu"], x, y)) > 0.5 and rnd.random() < 0.35:
                v = rnd.randrange(3)
                place(f"Bụi khô {v}", lambda v=v: KV.dry_bush(v), x, y, z - 0.03, rnd.uniform(0, 360),
                      rnd.uniform(0.8, 1.4), occlude=False, block=False)
                counts["bụi khô"] = counts.get("bụi khô", 0) + 1
            elif f > 0.3 and rnd.random() < 0.09:
                v = rnd.randrange(3)
                if rnd.random() < 0.5:
                    place(f"Cây đổ {v}", lambda v=v: KT.fallen_log(30 + v), x, y, z, rnd.uniform(0, 360), 1.0,
                          occlude=False)
                else:
                    place("Đá rêu", kit("MossyBoulder"), x, y, z - 0.1, rnd.uniform(0, 360), rnd.uniform(1.0, 1.6),
                          occlude=False)
                counts["cây đổ, đá rêu"] = counts.get("cây đổ, đá rêu", 0) + 1
    # dương xỉ, nấm dưới tán cây; ở Vạn Yêu Lâm có linh cô phát sáng xanh về đêm
    step = 1.4
    for j in range(int((gl.y1 - gl.y0) / step)):
        for i in range(int((gl.x1 - gl.x0) / step)):
            rnd = cell_rnd(40, i, j)
            x = gl.x0 + (i + 0.5 + rnd.uniform(-0.4, 0.4)) * step
            y = gl.y0 + (j + 0.5 + rnd.uniform(-0.4, 0.4)) * step
            f, t = float(sample(gl, forest, x, y)), float(sample(gl, trees, x, y))
            if f + t < 0.08 or taken(tg, busy, x, y) or sample(gl, road, x, y) < 1.5 or in_glade(x, y):
                continue
            if sample(gl, masks["water"], x, y) > 0.02 or float(sample(gl, slope, x, y)) > 1.1:
                continue
            z = terrain(x, y)
            p = rnd.random()
            if p < 0.6 * f + 0.15 * t:
                v = rnd.randrange(4)
                place(f"Dương xỉ {v}", lambda v=v: KT.fern_patch(80 + v), x, y, z - 0.03, rnd.uniform(0, 360),
                      rnd.uniform(1.0, 1.6), occlude=False, block=False)
                counts["dương xỉ"] = counts.get("dương xỉ", 0) + 1
            elif p < 0.6 * f + 0.15 * t + 0.05 * f:
                v = rnd.randrange(4)
                glow = v == 3 and W.code_at(x, y) == 2
                place(f"Nấm {v}{' sáng' if glow else ''}", lambda v=v, glow=glow: KT.mushroom_cluster(90 + v, glow), x, y,
                      z - 0.02, rnd.uniform(0, 360), rnd.uniform(0.9, 1.4), occlude=False, block=False)
                counts["nấm"] = counts.get("nấm", 0) + 1
    print(f"[the_gioi] cây cỏ: {counts}", flush=True)


# ================================================================== đi lại

def walk():
    """Lưới đi lại trên lưới data. Trả về (H có bệ, đi được, đất trống trước khi giới hạn, trong giới hạn)."""
    g, gq, Ht = G["data"], G["dq"], G["Ht"]
    GX, GY = gq.X, gq.Y
    H = Ht.copy()
    floor = np.zeros(H.shape, bool)     # bệ, bậc dựng thẳng: đi được dù bên dưới là nước hay đất dốc
    top = np.zeros(H.shape, bool)       # mặt bệ: mép cao hơn ô bên cạnh (trừ đầu bậc) thì chặn, không bước hụt
    ramp = np.zeros(H.shape, bool)
    for poly, z in FLOORS:
        m = g.raster([poly])
        H[m] = z
        floor |= m
        top |= m
    for poly, (sx, sy), (dx, dy), length, z0, z1 in RAMPS:
        m = g.raster([poly])
        t = np.clip(((GX - sx) * dx + (GY - sy) * dy) / length, 0.0, 1.0)
        H[m] = (z0 + (z1 - z0) * t)[m]
        floor |= m
        ramp |= m
        top &= ~m
    # bệ, thềm, bậc của nhà mẫu (như tong_mon.height_and_walk): vật cản trong phần mở thì không chặn
    flat = np.zeros(H.shape, bool)
    opened = np.zeros(H.shape, bool)
    solid = []
    for kind, poly, (sx, sy), (dx, dy), length, z0, z1 in TM.WALK_FLOOR:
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
    why = {}                            # từng luật chặn riêng, để the_gioi_soat.py biết ô bị chặn vì đâu
    why["chân vật"] = TM.fine_raster(g, TM.WORLD_FOOT + solid) & ~opened
    why["chặn khai báo"] = TM.fine_raster(g, TM.WALK_BLOCK)
    why["mép bệ"] = TM.drop_edges(H, flat, opened) | TM.drop_edges(H, top, ramp, rise=0.3)
    blocked = why["chân vật"] | why["chặn khai báo"] | why["mép bệ"]
    near = TM.dilate(floor, 3)
    rocks = []
    for poly in TM.ROCK_FOOT:
        xs, ys = [p[0] for p in poly], [p[1] for p in poly]
        i0, i1 = int((min(xs) - g.x0) / g.cell), int((max(xs) - g.x0) / g.cell) + 1
        j0, j1 = int((min(ys) - g.y0) / g.cell), int((max(ys) - g.y0) / g.cell) + 1
        if i1 <= 0 or j1 <= 0 or i0 >= g.nx or j0 >= g.ny:
            continue
        if not near[max(0, j0):j1, max(0, i0):i1].any():
            rocks.append(poly)
    why["đá"] = TM.fine_raster(g, rocks)
    wet, _ = flooded(gq, Ht)
    why["nước"] = wet & ~floor
    why["dung nham"] = lava_mask(gq, 0.5) & ~floor
    gy, gx = np.gradient(Ht, CELL)
    why["dốc"] = (np.hypot(gx, gy) > SLOPE_WALK) & ~floor
    blocked |= why["đá"] | why["nước"] | why["dung nham"] | why["dốc"]
    # đất phía nam cao hơn tia nhìn của camera: che mất nhân vật
    hidden = np.zeros(H.shape, bool)
    for k in range(1, int(48.0 / CELL)):
        hidden[k:] |= Ht[:-k] > H[k:] + SEEN + TAN_VIEW * k * CELL
    blocked |= hidden
    why["bị đất che"] = hidden
    blocked[0, :] = blocked[-1, :] = True
    blocked[:, 0] = blocked[:, -1] = True
    free = ~blocked
    lim = limit(H)
    why["ngoài vùng mở"] = ~lim
    G["why"] = why
    G["floor"] = floor
    G["walk_H"] = H
    print(f"[the_gioi] đá chặn {len(rocks)}/{len(TM.ROCK_FOOT)}, ngập {wet.sum() * CELL * CELL:.0f} m², "
          f"bị đất che {hidden.sum() * CELL * CELL:.0f} m²", flush=True)
    return H, free & lim, free, lim


# vật to rải tự do, thân đặc mà mẫu không khai báo chỗ chặn: chặn đúng những ô có khối ngang thân nhân vật
SOLID = ("bộ xương ", "Đầu lâu thú ", "Đống xương ", "Cửa Động ", "Cửa Hầm ")
SOLID_BODY = (0.35, 1.1)    # khoảng cao của thân (m trên mặt đất) đem so với khối
STEP_MAX = 0.5              # hai ô kề nhau chênh quá chừng này (m) thì không bước qua được


def late_walk(walk):
    """Chỉnh lưới đi lại lúc xuất, không đụng tới cảnh (cây cỏ, số hiệu vật che vẫn như lúc dựng): sửa độ cao tại chỗ,
    trả về lưới đi được đã trừ các luật "lan can", "khối đặc" (thêm vào G["why"]).
    Chỗ bệ, bậc, cầu bị đất vùi thì chân đứng trên mặt đất, đúng thứ nhìn thấy; hai bậc chồng nhau thì lấy bậc trên."""
    g, H, Ht, why = G["data"], G["walk_H"], G["Ht"], G["why"]
    GX, GY = np.meshgrid(g.cx, g.cy)
    top = np.full(H.shape, -1e9)
    for poly, z in FLOORS:
        m = g.raster([poly])
        top[m] = np.maximum(top[m], z)
    for poly, (sx, sy), (dx, dy), length, z0, z1 in RAMPS:
        m = g.raster([poly])
        t = np.clip(((GX - sx) * dx + (GY - sy) * dy) / length, 0.0, 1.0)
        top[m] = np.maximum(top[m], (z0 + (z1 - z0) * t)[m])
    m = top > -1e8
    for kind, poly, *_ in TM.WALK_FLOOR:
        if kind != "solid":
            m |= g.raster([poly])
    H[m] = np.maximum(np.maximum(H, top), Ht)[m]
    why["lan can"] = TM.fine_raster(g, RAILS)
    why["khối đặc"] = solid_cells(H, walk)
    return walk & ~why["lan can"] & ~why["khối đặc"]


def solid_cells(H, walk):
    """Ô đi được mà ngang thân nhân vật (SOLID_BODY) có khối của các vật SOLID. Cắt từng ô bằng một tia đứng và bốn tia
    ngang, nên vỏ mỏng, xương mảnh cũng không lọt."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    g, (lo, hi) = G["data"], SOLID_BODY
    out, trees = np.zeros(walk.shape, bool), {}
    for q in bpy.context.evaluated_depsgraph_get().object_instances:
        ob = q.object
        name = (q.parent if q.is_instance and q.parent else ob).original.name
        if ob.type != "MESH" or not name.startswith(SOLID):
            continue
        M = q.matrix_world.copy()
        box = np.array([tuple(M @ Vector(c)) for c in ob.bound_box])
        a, b = box.min(0), box.max(0)
        i0, i1 = max(0, int((a[0] - g.x0) / g.cell)), int((b[0] - g.x0) / g.cell) + 1
        j0, j1 = max(0, int((a[1] - g.y0) / g.cell)), int((b[1] - g.y0) / g.cell) + 1
        h = H[j0:j1, i0:i1]
        js, is_ = np.nonzero(walk[j0:j1, i0:i1] & (h + hi > a[2]) & (h + lo < b[2]))
        if not len(js):
            continue
        key = ob.original.name
        if key not in trees:
            me = ob.to_mesh()
            me.calc_loop_triangles()
            trees[key] = BVHTree.FromPolygons([v.co.copy() for v in me.vertices],
                                              [tuple(t.vertices) for t in me.loop_triangles])
            ob.to_mesh_clear()
        inv = M.inverted()
        rot, c = inv.to_3x3(), g.cell
        for j, i in zip(js + j0, is_ + i0):
            x, y, z = g.cx[i], g.cy[j], H[j, i]
            rays = [((x, y, z + hi), (0, 0, lo - hi))]
            for up in (0.5, 0.9):
                rays += [((x - c / 2, y, z + up), (c, 0, 0)), ((x, y - c / 2, z + up), (0, c, 0))]
            for p, d in rays:
                v = rot @ Vector(d)
                if trees[key].ray_cast(inv @ Vector(p), v, v.length)[0] is not None:
                    out[j, i] = True
                    break
    return out


def drop_cells(H, walk):
    """Ô cao hơn ô kề bên quá STEP_MAX mà cả hai đều đứng được: hông bậc thềm, mép đài trận nhô khỏi sườn dốc. Chặn ô
    trên, để không bước hụt xuống hay đi xuyên từ dưới lên; chỗ có bậc thì độ cao đổi dần nên không dính."""
    out = np.zeros(walk.shape, bool)
    a, b = (slice(None), slice(None, -1)), (slice(None), slice(1, None))
    c, d = (slice(None, -1), slice(None)), (slice(1, None), slice(None))
    for here, there in ((a, b), (b, a), (c, d), (d, c)):
        out[here] |= walk[here] & walk[there] & (H[here] - H[there] > STEP_MAX)
    return out


SPECK = 16          # cụm chặn vô hình nhỏ từ chừng này ô trở xuống (1 m²) thì lấp
INVISIBLE = ("dốc", "bị đất che")    # luật chặn không có vật nào thấy được trên màn hình
SPECK_FILL = INVISIBLE + ("mép bệ",)  # cụm nhỏ lọt giữa chỗ đi được do các luật này thì lấp (mép bệ: một ô lẻ ở mép đài)


def _shift(a, dj, di):
    """out[j, i] = a[j - dj, i - di] (ngoài lưới: False)."""
    out = np.zeros(a.shape, a.dtype)
    ny, nx = a.shape
    out[max(dj, 0):ny + min(dj, 0), max(di, 0):nx + min(di, 0)] = \
        a[max(-dj, 0):ny + min(-dj, 0), max(-di, 0):nx + min(-di, 0)]
    return out


def _small_parts(mask, cap):
    """Các cụm 8 hướng của mask có không quá cap ô: danh sách (mảng j, mảng i)."""
    ny, nx = mask.shape
    m = mask.ravel().copy()
    out = []
    for start in np.flatnonzero(m):
        if not m[start]:
            continue
        m[start] = False
        stack, got = [start], [start]
        while stack:
            k = stack.pop()
            j, i = divmod(k, nx)
            for jj in (j - 1, j, j + 1):
                for ii in (i - 1, i, i + 1):
                    if 0 <= jj < ny and 0 <= ii < nx and m[jj * nx + ii]:
                        m[jj * nx + ii] = False
                        stack.append(jj * nx + ii)
                        got.append(jj * nx + ii)
        if len(got) <= cap:
            out.append(np.divmod(np.array(got), nx))
    return out


def looks_walkable():
    """Ô nhìn như đi được: lòng đường của quy hoạch, sân đất nện, đường lát, bệ, bậc, cầu, đài trận."""
    g, gq = G["data"], G["dq"]
    look = np.zeros((gq.ny, gq.nx), bool)
    for rd in Q.ROADS:
        xs, ys = [p[0] for p in rd["pts"]], [p[1] for p in rd["pts"]]
        if max(xs) < gq.x0 or min(xs) > gq.x1 or max(ys) < gq.y0 or min(ys) > gq.y1:
            continue
        d, _, _ = gq.along(rd["pts"], rd["w"])
        look |= d < rd["w"] / 2 - 0.4
    for cx, cy, w, h, rad, _k in YARDS:
        look |= Q.rounded_box(gq.X, gq.Y, cx, cy, w, h, rad) < -0.6
    if PAVED:
        look |= g.raster(PAVED)
    return look | G["floor"]


def clean_walk(walk, starts):
    """Lưới đi lại cho va chạm trong Unity (vòng biên của chỗ tới được):
    1. lấp cụm chặn nhỏ không thấy được (SPECK_FILL; tới SPECK ô) nằm lọt giữa chỗ đi được: mỗi cụm thành một vòng
       va chạm nhỏ, nhân vật vấp vào mà không thấy gì. Một ô "hụt chân" lẻ loi giữa chỗ đi được (mép đường dốc cắt
       vào sườn đất, chênh vừa quá STEP_MAX) cũng vậy;
    2. chỉ giữ chỗ chân nhân vật (hộp 0,42 x 0,3 m trong TongMonSetup, tức cần 2 x 2 ô) lọt tới được từ starts: khe hẹp
       hơn chân không còn tính là đi được, va chạm ôm đúng chỗ đi thật.
    Trả về (walk đã lấp, reach)."""
    g, why = G["data"], G["why"]
    walk = walk.copy()
    blocked = ~walk
    soft = np.zeros(walk.shape, bool)
    for n in SPECK_FILL:
        soft |= why[n]
    for n, m in why.items():
        if n not in SPECK_FILL:
            soft &= ~m
    crowd = np.zeros(walk.shape, np.int32)
    for dj in range(-4, 5):
        for di in range(-4, 5):
            crowd += _shift(blocked, dj, di)
    near = sum(_shift(blocked, dj, di).astype(np.int32) for dj in (-1, 0, 1) for di in (-1, 0, 1))
    lone = why.get("hụt chân", np.zeros(walk.shape, bool)) & blocked & (near == 1)
    walk[lone] = True
    filled = int(lone.sum())
    for js, is_ in _small_parts(blocked & (crowd <= SPECK), SPECK):
        if not soft[js, is_].all():
            continue
        ring = np.zeros(walk.shape, bool)
        ring[js, is_] = True
        ring = TM.dilate(ring, 1)
        ring[js, is_] = False
        if walk[ring].all():
            walk[js, is_] = True
            filled += len(js)
    fit = walk & _shift(walk, 0, -1) & _shift(walk, -1, 0) & _shift(walk, -1, -1)
    body = np.zeros(walk.shape, bool)
    for x, y in starts:
        if not taken(g, body, x, y):
            try:
                body |= reach_from(fit, x, y)
            except SystemExit:
                pass
    reach = body | _shift(body, 0, 1) | _shift(body, 1, 0) | _shift(body, 1, 1)
    print(f"[the_gioi] lưới va chạm: lấp {filled} ô chặn vô hình ({filled * g.cell * g.cell:.1f} m²), "
          f"chân nhân vật tới được {reach.sum() * g.cell * g.cell / 1e4:.2f} ha", flush=True)
    return walk, reach


def limit(H):
    """Trong lõi các vùng đã dựng (cách ranh giới ngoài INSET) và camera không thấy ô nền tông môn."""
    gq = G["dq"]
    cores = np.zeros(H.shape, bool)
    for r in W.built():
        cores |= gq.inside(r["poly"])
    # ranh giới ngoài: chỗ trong lõi mà cách mép hợp các lõi chưa tới INSET
    edge = ~cores
    lim = cores & ~TM.dilate(edge, int(round(INSET / CELL)))
    u0, v0, u1, v1 = W.sect_screen()
    V = SIN_E * gq.Y + COS_E * H
    sees = ((gq.X + W.VIEW_HALF_W > u0) & (gq.X - W.VIEW_HALF_W < u1) & (V + W.VIEW_UP > v0) &
            (V - W.VIEW_DOWN < v1))
    return lim & ~sees


def reach_from(walk_mask, x, y):
    """Chỗ đi tới được từ (x, y) (loang theo bốn hướng)."""
    g = G["data"]
    ny, nx = walk_mask.shape
    i, j = int((x - g.x0) / g.cell), int((y - g.y0) / g.cell)
    if not walk_mask[j, i]:
        js, is_ = np.nonzero(walk_mask[max(0, j - 12):j + 13, max(0, i - 12):i + 13])
        if not len(js):
            raise SystemExit(f"Chỗ xuất hiện ({x}, {y}) không đi được.")
        k = int(np.argmin((js - min(j, 12)) ** 2 + (is_ - min(i, 12)) ** 2))
        j, i = max(0, j - 12) + js[k], max(0, i - 12) + is_[k]
    w = walk_mask.ravel()
    seen = np.zeros(w.size, bool)
    front = np.array([j * nx + i])
    seen[front] = True
    while front.size:
        cand = np.concatenate([front - 1, front + 1, front - nx, front + nx])
        cand = cand[(cand >= 0) & (cand < w.size)]
        cand = np.unique(cand[w[cand] & ~seen[cand]])
        seen[cand] = True
        front = cand
    return seen.reshape(walk_mask.shape)


# ================================================================== ô nền

def tiles(H, reach):
    """Ô nền cần có (camera thấy được từ một chỗ đi tới được) và vùng giữ từng ô: {tên ô: mã vùng}."""
    gq = G["dq"]
    step = 4
    sel = reach[::step, ::step]
    X, Y = gq.X[::step, ::step][sel], gq.Y[::step, ::step][sel]
    V = SIN_E * Y + COS_E * H[::step, ::step][sel]
    c0 = np.floor((X - W.VIEW_HALF_W - W.GRID_U0) / W.TILE).astype(int)
    c1 = np.floor((X + W.VIEW_HALF_W - W.GRID_U0) / W.TILE).astype(int)
    r0 = np.floor((V - W.VIEW_DOWN - W.GRID_V0) / W.TILE).astype(int)
    r1 = np.floor((V + W.VIEW_UP - W.GRID_V0) / W.TILE).astype(int)
    who = np.zeros(X.shape, int)
    for k, r in enumerate(W.built()):
        who[np.array([W.inside(r["poly"], x, y) for x, y in zip(X, Y)], bool)] = k
    seen = {}
    for dc in range(int(math.ceil(2 * W.VIEW_HALF_W / W.TILE)) + 1):
        for dr in range(int(math.ceil((W.VIEW_UP + W.VIEW_DOWN) / W.TILE)) + 1):
            ok = (c0 + dc <= c1) & (r0 + dr <= r1)
            for row, col, k in set(zip((r0 + dr)[ok].tolist(), (c0 + dc)[ok].tolist(), who[ok].tolist())):
                seen.setdefault(W.tile_name(row, col), {}).setdefault(k, 0)
                seen[W.tile_name(row, col)][k] += 1
    bad = [n for n in seen if W.is_sect_tile(*map(int, n.split("_")))]
    if bad:
        raise SystemExit(f"Camera thấy ô nền tông môn {bad}: kiểm tra limit().")
    # mặt đất lõi của từng vùng rơi vào ô nào
    gl = G["land"]
    ground_in = []
    for r in W.built():
        x0, y0, x1, y1 = W.bbox(r["poly"])
        g1 = Q.Grid(x0, y0, x1, y1, 1.0)
        m = g1.inside(r["poly"])
        px, py = g1.X[m], g1.Y[m]
        pv = SIN_E * py + COS_E * sample(gl, G["H"], px, py)
        names = [W.tile_name(rr, cc) for rr, cc in zip(np.floor((pv - W.GRID_V0) / W.TILE).astype(int).tolist(),
                                                        np.floor((px - W.GRID_U0) / W.TILE).astype(int).tolist())]
        cnt = {}
        for nm in names:
            cnt[nm] = cnt.get(nm, 0) + 1
        ground_in.append(cnt)
    built = W.built()
    owner = {}
    for name, viewers in seen.items():
        k = max(range(len(built)), key=lambda k: (ground_in[k].get(name, 0), viewers.get(k, 0)))
        owner[name] = built[k]["id"]
    return owner


# ================================================================== kết giới

def ward(free, lim, reach):
    """Cột trấn giới và dây bùa dọc chỗ đất còn đi được nhưng bị chặn vì vùng bên kia chưa mở."""
    gq = G["dq"]
    band = free & ~lim & TM.dilate(reach, 3)
    for p in Q.PORTALS:         # chỗ cổng chuyển cảnh: để trống, người chơi đi tiếp vào cổng
        if not p.get("clear", True):
            continue
        x0, y0, x1, y1 = p["rect"]
        c = Q.WARD_CLEAR
        band &= ~((gq.X > x0 - c) & (gq.X < x1 + c) & (gq.Y > y0 - c) & (gq.Y < y1 + c))
    js, is_ = np.nonzero(band)
    xs, ys = gq.cx[is_], gq.cy[js]
    best = {}
    for x, y in zip(xs.tolist(), ys.tolist()):
        key = (math.floor(x / WARD_STEP), math.floor(y / WARD_STEP))
        cx, cy = (key[0] + 0.5) * WARD_STEP, (key[1] + 0.5) * WARD_STEP
        d = (x - cx) ** 2 + (y - cy) ** 2
        if key not in best or d < best[key][0]:
            best[key] = (d, x, y)
    kept = []
    for _, x, y in sorted(best.values(), key=lambda b: (b[2], b[1])):
        if all((x - a) ** 2 + (y - b) ** 2 >= WARD_GAP ** 2 for a, b in kept):
            kept.append((x, y))
    pillars = [(x, y, terrain(x, y)) for x, y in kept]
    for x, y, z in pillars:
        place("Cột trấn giới", KT.ward_pillar, x, y, z - 0.05, 0.0, 1.0)
    links = set()
    for a, (ax, ay, _) in enumerate(pillars):
        near = sorted((math.hypot(bx - ax, by - ay), b) for b, (bx, by, _) in enumerate(pillars) if b != a)
        for d, b in near[:2]:
            if d < WARD_LINK:
                links.add((min(a, b), max(a, b)))
    for a, b in sorted(links):
        (ax, ay, az), (bx, by, bz) = pillars[a], pillars[b]
        direct(lambda: KT.ward_rope(f"dây bùa {a}-{b}", (ax, ay, az + 1.62), (bx, by, bz + 1.62)),
               (ax + bx) / 2, (ay + by) / 2, occlude=False)
    print(f"[the_gioi] kết giới: {len(pillars)} cột, {len(links)} dây", flush=True)


# ================================================================== mặt đất, nước, cỏ

def ground_masks():
    """Màu cỏ theo vùng (tint, kênh alpha là tuyết) và mặt nạ (mask: R đất nện, G đá, B lá mục) cho từng đỉnh."""
    gl, H, masks, dens = G["land"], G["H"], G["masks"], G["dens"]
    X, Y = gl.X, gl.Y
    n1 = Q.fbm(X, Y, 16, 31, 3)
    n2 = Q.vnoise(X, Y, 2.5, 32)
    slope = masks["slope"]
    m = Q.region_masks(gl, 6.0)
    wsum = sum(m.values())
    tint = np.zeros(H.shape + (3,))
    for rid, w in m.items():
        tint += w[..., None] * np.asarray(TINT[rid])
    tint += np.maximum(0.0, 1.0 - wsum)[..., None] * np.asarray((0.9, 0.92, 0.88))
    tint /= np.maximum(1.0, wsum)[..., None]
    # tuyết: núi phía bắc từ 33 m; càng về nam càng phải cao hơn (phía nam gần như không có), không có trên núi lửa
    # và cao nguyên đỏ
    k = 12.0 * Q.smooth(60.0, -60.0, Y)
    snow = Q.smooth(33 + k, 37 + k, H + 3 * n1) * (1 - m["yeu_vuong"]) * (1 - m["huyet_thu"])
    rock = np.maximum(Q.smooth(0.7, 1.25, slope) * (1 - 0.75 * m["bach_duoc"]),
                      Q.smooth(14, 24, H) * (1 - m["huyen_tinh"]) * (1 - m["yeu_vuong"]))
    dirt = np.zeros(H.shape)
    for rd in Q.ROADS:
        xs, ys = [p[0] for p in rd["pts"]], [p[1] for p in rd["pts"]]
        if max(xs) < gl.x0 or min(xs) > gl.x1 or max(ys) < gl.y0 or min(ys) > gl.y1:
            continue
        d, _, _ = gl.along(rd["pts"], rd["w"])
        dirt = np.maximum(dirt, Q.smooth(rd["w"] / 2, rd["w"] / 2 - 0.6, d) * (0.85 + 0.15 * n2))
    for cx, cy, w, h, rad, k in YARDS:
        yard = Q.smooth(1.0, -1.0, Q.rounded_box(X, Y, cx, cy, w, h, rad)) * (0.75 + 0.25 * Q.smooth(-0.2, 0.4, n1))
        dirt = np.maximum(dirt, yard * k)
    _, level = flooded(gl, H)
    mud = Q.smooth(level + 0.5, level + 0.1, H)                         # bờ sông: bùn ẩm
    for r in G["rivers"]:       # bờ suối đá: đá ẩm thay cho bùn (đất đắp cuối vũng thấp hơn mặt nước, không phải bờ)
        if "brook" in r:
            d, s, _ = gl.along(r["pts"], r["half"] + 4.0)
            edge = d - Q.brook_water_half(r["brook"], s)
            mud *= Q.smooth(3.0, 4.0, edge)
            bank = Q.smooth(1.3, 0.3, edge) * (0.75 + 0.25 * n2)
            rock = np.maximum(rock, bank)
            dirt *= 1.0 - bank
    dirt = np.maximum(dirt, mud)
    litter = Q.smooth(0.12, 0.5, dens["co_thu"]) * (1 - dirt)
    # đất riêng của vùng: R đất đỏ nứt (Huyết Thú), G tro cháy (Yêu Vương), B sỏi bụi (đáy mỏ Linh Thạch), A cát
    plain = Q.smooth(30, 16, np.hypot(X - Q.PLAIN[0], Y - Q.PLAIN[1]))
    sand = m["huyet_thu"] * np.maximum(plain, Q.smooth(4.0, 2.5, H)) * (0.8 + 0.2 * n2)
    gravel = m["linh_thach"] * Q.smooth(5.0, 9.0, H) * (0.75 + 0.25 * Q.smooth(-0.3, 0.3, n1))
    dq = np.hypot(X - Q.QUARRY["x"], Y - Q.QUARRY["y"])
    gravel = np.maximum(gravel, Q.smooth(Q.QUARRY["r"] + 8, Q.QUARRY["r"], dq))
    G["biome"] = np.stack([m["huyet_thu"], m["yeu_vuong"], np.clip(gravel, 0, 1), np.clip(sand, 0, 1)], -1)
    G["tint"] = np.concatenate([tint, snow[..., None]], -1)
    G["mask"] = np.stack([dirt, rock, litter], -1)


def _mix(nodes, links, fac, a, b, blend="MIX"):
    mx = nodes.new("ShaderNodeMix")
    mx.data_type = "RGBA"
    mx.blend_type = blend
    if isinstance(fac, (int, float)):
        mx.inputs[0].default_value = fac
    else:
        links.new(fac, mx.inputs[0])
    for value, target in ((a, K.sock(mx, "A", "RGBA")), (b, K.sock(mx, "B", "RGBA"))):
        if isinstance(value, tuple):
            target.default_value = value + (1,) if len(value) == 3 else value
        else:
            links.new(value, target)
    return [o for o in mx.outputs if o.type == "RGBA"][0]


@K.cached
def ground_material(name="WorldGround"):
    """Mặt đất: cỏ (như cỏ tông môn, nhuộm theo vùng), lá mục dưới rừng, đất nện, đá, tuyết; trộn theo thuộc tính đỉnh
    tint, mask, mép trộn có nhiễu cho tự nhiên."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.1, 0.12, 0.05), 0.92)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    tint = nodes.new("ShaderNodeAttribute")
    tint.attribute_name = "tint"
    mask = nodes.new("ShaderNodeAttribute")
    mask.attribute_name = "mask"
    sep = nodes.new("ShaderNodeSeparateColor")
    links.new(mask.outputs["Color"], sep.inputs["Color"])
    dirt, rock, litter = sep.outputs[0], sep.outputs[1], sep.outputs[2]
    snow = tint.outputs["Alpha"]
    mix, ramp, noise, vor, math_ = (lambda *a: K.mix_rgb(nodes, links, *a)), (lambda *a: K.ramp(nodes, links, *a)), \
        (lambda *a: K.noise_tex(nodes, links, co, *a)), (lambda *a: K.voronoi(nodes, links, co, *a)), \
        (lambda *a: K.math_node(nodes, links, *a))
    # cỏ
    big, mid, fine = noise(0.045, 4, 0.6), noise(0.32, 6, 0.6), vor(26.0)
    grass = mix(ramp(big, 0.3, 0.7), (0.035, 0.05, 0.018), (0.075, 0.095, 0.035))
    grass = mix(ramp(mid, 0.62, 0.74), grass, (0.1, 0.085, 0.05))
    grass = mix(ramp(fine, 0.0, 0.55), (0.03, 0.05, 0.015), grass)
    grass = _mix(nodes, links, 1.0, grass, tint.outputs["Color"], "MULTIPLY")
    # lá mục dưới rừng già: nâu sẫm, đốm lá khô, mảng rêu
    leaf_n = vor(6.0)
    # nền rừng: lá mục nâu, lá rụng mới vàng nâu, mảng rêu, cành khô
    lit = mix(noise(0.8, 4, 0.6), (0.045, 0.034, 0.02), (0.095, 0.07, 0.04))
    lit = mix(math_("MULTIPLY", ramp(leaf_n, 0.22, 0.0), 0.65), lit, (0.17, 0.1, 0.04))
    lit = mix(math_("MULTIPLY", ramp(vor(15.0), 0.2, 0.0), 0.5), lit, (0.2, 0.15, 0.06))
    lit = mix(math_("MULTIPLY", ramp(noise(3.0, 4, 0.65), 0.62, 0.7), 0.6), lit, (0.025, 0.018, 0.012))
    lit = mix(ramp(noise(0.22, 4, 0.6), 0.55, 0.68), lit, (0.035, 0.06, 0.018))
    # đất nện: mảng sáng tối lớn, vết ẩm, hạt đất, sỏi, rơm vụn
    eb, peb = noise(0.6, 5, 0.6), vor(14.0)
    earth = mix(ramp(noise(0.07, 3, 0.5), 0.3, 0.72), (0.13, 0.095, 0.058), (0.27, 0.2, 0.12))
    earth = mix(ramp(eb, 0.35, 0.7), earth, (0.31, 0.24, 0.15))
    earth = mix(math_("MULTIPLY", ramp(noise(0.22, 3, 0.55), 0.6, 0.72), 0.38), earth, (0.11, 0.08, 0.05))
    earth = mix(math_("MULTIPLY", ramp(noise(6.0, 3, 0.7), 0.3, 0.75), 0.35), earth, (0.07, 0.05, 0.03))
    earth = mix(ramp(peb, 0.16, 0.06), earth, (0.33, 0.31, 0.27))
    earth = mix(math_("MULTIPLY", ramp(vor(3.2), 0.06, 0.0), 0.8), earth, (0.4, 0.33, 0.17))
    # đá
    r1, r2 = noise(0.12, 8, 0.62), noise(0.9, 6, 0.6)
    stone = mix(r1, (0.09, 0.095, 0.09), (0.25, 0.255, 0.24))
    stone = mix(ramp(r2, 0.55, 0.8), stone, (0.32, 0.32, 0.3))
    # trộn: mép có nhiễu
    edge = math_("MULTIPLY", math_("SUBTRACT", noise(1.3, 4, 0.6), 0.5), 0.4)

    def f(sock, lo, hi):
        return ramp(math_("ADD", sock, edge), lo, hi)

    # ảnh chụp thật: chi tiết hạt đất, lá mục, vân đá, tuyết (the_gioi_anh)
    photo = {}

    def ph(sock, tid, k, size_mul=1.0):
        if tid not in photo:
            photo[tid] = P.detail(nodes, links, co, tid, size_mul)
        return P.apply(nodes, links, sock, photo[tid][0], k)

    grass = ph(grass, "forrest_ground_01", 0.35)
    lit = ph(lit, "forest_floor", 0.9)
    earth = ph(earth, "dirt_floor", 0.85)
    stone = ph(stone, "rock_face", 0.9, 2.0)
    snow_c = ph((0.72, 0.75, 0.8), "snow_02", 0.5)
    # đất riêng của vùng
    bio = nodes.new("ShaderNodeAttribute")
    bio.attribute_name = "biome"
    sb = nodes.new("ShaderNodeSeparateColor")
    links.new(bio.outputs["Color"], sb.inputs["Color"])
    desert_w, ash_w, gravel_w, sand_w = sb.outputs[0], sb.outputs[1], sb.outputs[2], bio.outputs["Alpha"]
    red = ph(mix(ramp(noise(0.05, 3, 0.5), 0.3, 0.7), (0.2, 0.075, 0.035), (0.32, 0.13, 0.06)), "cracked_red_ground",
             0.95)
    sand_c = ph(mix(ramp(noise(0.08, 3, 0.5), 0.35, 0.65), (0.42, 0.25, 0.13), (0.55, 0.36, 0.2)), "sand_01", 0.75)
    red_rock = ph(mix(r1, (0.12, 0.04, 0.02), (0.3, 0.11, 0.05)), "rock_face", 0.9, 2.0)
    ash = ph(mix(ramp(noise(0.06, 3, 0.5), 0.3, 0.7), (0.025, 0.021, 0.019), (0.075, 0.06, 0.05)),
             "burned_ground_01", 0.95)
    basalt = ph(mix(r1, (0.018, 0.016, 0.016), (0.06, 0.055, 0.052)), "rock_face", 0.9, 2.0)
    gravel = ph(mix(ramp(noise(0.07, 3, 0.5), 0.3, 0.7), (0.15, 0.14, 0.125), (0.27, 0.24, 0.2)), "gravel_floor",
                0.9)
    rk = f(rock, 0.35, 0.65)
    dk = f(dirt, 0.3, 0.6)
    desert = mix(f(sand_w, 0.35, 0.65), red, sand_c)
    desert = mix(rk, mix(dk, desert, sand_c), red_rock)
    ashc = mix(rk, mix(dk, ash, mix(0.5, ash, earth)), basalt)
    grav = mix(rk, mix(dk, gravel, earth), stone)

    col = mix(f(litter, 0.35, 0.65), grass, lit)
    col = mix(dk, col, earth)
    col = mix(rk, col, stone)
    col = mix(f(gravel_w, 0.3, 0.6), col, grav)
    col = mix(f(desert_w, 0.4, 0.6), col, desert)
    col = mix(f(ash_w, 0.4, 0.6), col, ashc)
    col = mix(f(snow, 0.3, 0.6), col, snow_c)
    links.new(col, b.inputs["Base Color"])
    hgt = math_("ADD", math_("MULTIPLY", fine, 0.5), math_("MULTIPLY", math_("ADD", ramp(peb, 0.16, 0.06),
                                                                        math_("MULTIPLY", noise(6.0, 3, 0.7), 0.4)),
                                                         dk))
    hgt = math_("ADD", hgt, math_("MULTIPLY", r1, rk))
    nrm = K.bump_from(nodes, links, hgt, 0.5, 0.03)
    # gồ ghề theo ảnh của lớp đang lộ ra
    ph_h = math_("ADD", math_("MULTIPLY", photo["dirt_floor"][1], dk), math_("MULTIPLY", photo["rock_face"][1], rk))
    ph_h = math_("ADD", ph_h, math_("MULTIPLY", photo["forest_floor"][1], f(litter, 0.35, 0.65)))
    ph_h = math_("ADD", ph_h, math_("MULTIPLY", photo["cracked_red_ground"][1], desert_w))
    ph_h = math_("ADD", ph_h, math_("MULTIPLY", photo["gravel_floor"][1], gravel_w))
    nrm = P.bump(nodes, links, ph_h, 0.45, 0.02, nrm)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


def ground_mesh():
    """Lưới mặt đất cả vùng land, mỗi đỉnh mang màu cỏ (tint) và mặt nạ (mask)."""
    ground_masks()
    gl, H = G["land"], G["H"]
    nx, ny = gl.nx, gl.ny
    verts = np.stack([gl.X.ravel(), gl.Y.ravel(), H.ravel()], 1).astype(np.float32)
    ii, jj = np.meshgrid(np.arange(nx - 1), np.arange(ny - 1))
    a = (jj * nx + ii).ravel()
    quads = np.stack([a, a + 1, a + nx + 1, a + nx], 1).astype(np.int32)
    me = bpy.data.meshes.new("Đất thế giới")
    me.vertices.add(len(verts))
    me.vertices.foreach_set("co", verts.ravel())
    me.loops.add(quads.size)
    me.loops.foreach_set("vertex_index", quads.ravel())
    me.polygons.add(len(quads))
    me.polygons.foreach_set("loop_start", np.arange(0, quads.size, 4, dtype=np.int32))
    me.update(calc_edges=True)
    try:
        me.shade_smooth()
    except AttributeError:
        me.polygons.foreach_set("use_smooth", np.ones(len(quads), bool))
    for name, arr in (("tint", G["tint"]), ("mask", G["mask"]), ("biome", G["biome"])):
        rgba = arr if arr.shape[-1] == 4 else np.concatenate([arr, np.ones(arr.shape[:-1] + (1,))], -1)
        at_ = me.color_attributes.new(name, "FLOAT_COLOR", "POINT")
        at_.data.foreach_set("color", rgba.reshape(-1).astype(np.float32))
    me.materials.append(ground_material())
    ob = bpy.data.objects.new("Đất thế giới", me)
    K.scene.collection.objects.link(ob)
    print(f"[the_gioi] mặt đất {len(verts)} đỉnh", flush=True)


def water():
    """Mặt nước sông suối: dải theo dòng chảy, cao theo mức nước từng đoạn, rộng tới chỗ bờ gặp nước."""
    mat = T.pond_water()
    for k, r in enumerate(G["rivers"]):
        if "brook" in r:
            continue
        P = np.asarray(r["pts"], float)
        seg = np.hypot(*(P[1:] - P[:-1]).T)
        cum = np.concatenate([[0.0], np.cumsum(seg)])
        s = np.arange(-4.0, cum[-1] + 4.0, 1.0)
        x = np.interp(s, cum, P[:, 0], left=np.nan, right=np.nan)
        y = np.interp(s, cum, P[:, 1], left=np.nan, right=np.nan)
        d0, d1 = (P[1] - P[0]) / seg[0], (P[-1] - P[-2]) / seg[-1]
        x = np.where(s < 0, P[0, 0] + d0[0] * s, np.where(s > cum[-1], P[-1, 0] + d1[0] * (s - cum[-1]), x))
        y = np.where(s < 0, P[0, 1] + d0[1] * s, np.where(s > cum[-1], P[-1, 1] + d1[1] * (s - cum[-1]), y))
        z = np.interp(s, cum, r["levels"]) - 0.003 * k
        tx, ty = np.gradient(x), np.gradient(y)
        ln = np.hypot(tx, ty)
        nx_, ny_ = -ty / ln, tx / ln
        hw = r["half"] + 0.6
        verts, faces = [], []
        for i in range(len(s)):
            verts += [(x[i] + nx_[i] * hw, y[i] + ny_[i] * hw, z[i]), (x[i] - nx_[i] * hw, y[i] - ny_[i] * hw, z[i])]
            if i:
                a = 2 * (i - 1)
                faces.append((a, a + 1, a + 3, a + 2))
        K.add_mesh(f"Nước {r['name']}", verts, faces, mat)
    # hồ: đĩa nước ở mức nước, rộng hơn bờ (đất bờ cao hơn mức nước che phần thừa); hồ có tường thì mép nước lùi về
    # tường ở chỗ đất bờ thấp (lake_rim)
    for lk in Q.LAKES:
        if "wall" in lk:
            rim = [(a, R) for a, R, _ in lake_rim(lk)]
        else:
            rim = [(360.0 * k / 96, lk["r"] + 7.0) for k in range(96)]
        n = len(rim)
        verts = [(lk["x"], lk["y"], lk["level"])] + [(lk["x"] + R * math.cos(math.radians(a)),
                                                     lk["y"] + R * math.sin(math.radians(a)), lk["level"])
                                                    for a, R in rim]
        K.add_mesh(f"Nước {lk['name']}", verts, [(0, 1 + k, 1 + (k + 1) % n) for k in range(n)], mat)
    # suối trên núi (không khoét lòng): dải nước bám mặt đất, đoạn dốc thành thác trắng, bọt ở chân thác
    fall_mat = T.falls_water()
    for r in Q.RIVERS:
        if r["carve"]:
            continue
        P = np.asarray(r["pts"], float)
        seg = np.hypot(*(P[1:] - P[:-1]).T)
        cum = np.concatenate([[0.0], np.cumsum(seg)])
        s = np.arange(0.0, cum[-1], 0.6)
        xs, ys = np.interp(s, cum, P[:, 0]), np.interp(s, cum, P[:, 1])
        if xs.max() < G["land"].x0 or xs.min() > G["land"].x1:
            continue
        zs = np.array([terrain(x, y) for x, y in zip(xs, ys)])
        zs = np.minimum.accumulate(zs + 0.08)             # nước không chảy ngược lên dốc
        tx, ty = np.gradient(xs), np.gradient(ys)
        ln = np.hypot(tx, ty)
        nx_, ny_ = -ty / ln, tx / ln
        verts, faces, steep = [], [], []
        hw = r["half"]
        for i in range(len(s)):
            for u in (-1.0, 0.0, 1.0):
                x, y = xs[i] + nx_[i] * u * hw, ys[i] + ny_[i] * u * hw
                verts.append((x, y, max(zs[i], terrain(x, y) + 0.05) if u else zs[i]))
            if i:
                a = 3 * (i - 1)
                drop = (zs[i - 1] - zs[i]) / 0.6
                for k in range(2):
                    faces.append((a + k, a + k + 1, a + k + 4, a + k + 3))
                    steep.append(drop > 0.45)
        ob = K.add_mesh(f"Suối {r['name']}", verts, faces, mat)
        ob.data.materials.append(fall_mat)
        ob.data.polygons.foreach_set("material_index", np.array(steep, np.int32))
    foam = K.simple((0.85, 0.9, 0.92), 0.6, name="Foam")
    for r in G["rivers"]:
        if "brook" in r:
            brook_water(r, mat, foam)
    for fx, fy, _ in Q.FALLS:
        if not (G["land"].x0 < fx < G["land"].x1 and G["land"].y0 < fy < G["land"].y1):
            continue
        rnd = random.Random(int(fx * 7 + fy))
        for i in range(10):
            x, y = fx + rnd.uniform(-2.2, 2.2), fy + rnd.uniform(-2.2, 2.2)
            rr = rnd.uniform(0.35, 0.8)
            K.blob(f"bọt thác {fx:.0f} {i}", (x, y, terrain(x, y) + 0.1), (rr * 1.4, rr, rr * 0.45), foam, seed=i,
                   rough=0.5, subdiv=2)
    TM.direct(lava)            # qua TM.direct để đèn đêm của dung nham vào danh sách đèn


def brook_water(rv, mat, foam):
    """Suối đá (Q.brook_course): mặt nước phẳng từng vũng, thác giữa hai vũng (vật liệu thác), vũng mạch nước tròn ở đầu
    suối; bọt trắng dưới chân thác, tảng đá hai bên mép thác, đá cuội dọc bờ, đá quanh mạch nước. Đá, bọt là vật dựng
    thẳng, không chặn đường (đã nằm trong chỗ nước chặn hoặc sát mép), không che nhân vật."""
    c, name = rv["brook"], rv["name"]
    P, lv = c["pts"], c["levels"]
    st = Q.BROOK_STEP
    tan = np.gradient(P, axis=0)
    tan /= np.hypot(*tan.T)[:, None]
    nrm = np.stack([-tan[:, 1], tan[:, 0]], 1)
    s = np.arange(len(P)) * st
    tuck = 0.25                                                   # mép mặt nước luồn dưới bờ
    rw = float(Q.brook_water_half(c, np.zeros(1))[0]) + tuck
    back = np.arange(-rw, 0.0, st)                                # nửa vòng tròn sau điểm đầu: vũng mạch nước tròn
    S = np.concatenate([back, s])
    X = np.concatenate([P[0] + tan[0] * back[:, None], P])
    N = np.concatenate([np.repeat(nrm[:1], len(back), 0), nrm])
    Z = np.concatenate([np.full(len(back), lv[0]), lv])
    hw = np.where(S < 0, np.sqrt(np.maximum(rw * rw - S * S, 0.0)), Q.brook_water_half(c, np.maximum(S, 0.0)) + tuck)
    verts, faces, steep = [], [], []
    for i in range(len(S)):
        for u in (-1.0, -0.5, 0.0, 0.5, 1.0):
            verts.append((X[i, 0] + N[i, 0] * u * hw[i], X[i, 1] + N[i, 1] * u * hw[i], Z[i]))
        if i:
            a = 5 * (i - 1)
            drop = (Z[i - 1] - Z[i]) / st
            for k in range(4):
                faces.append((a + k, a + k + 5, a + k + 6, a + k + 1))     # pháp tuyến hướng lên
                steep.append(drop > 0.5)
    ob = K.add_mesh(f"Suối {name}", verts, faces, mat)
    ob.data.materials.append(brook_falls())
    ob.data.polygons.foreach_set("material_index", np.array(steep, np.int32))

    rk = K.rock((0.3, 0.3, 0.28), moss=(0.08, 0.16, 0.03), moss_amount=0.5, scale=3.0, name="BankRock")
    rnd = random.Random(sum(map(ord, name)))
    count = [0]

    def at(sv):
        i = int(np.clip(round(sv / st), 0, len(P) - 1))
        return P[i], nrm[i], tan[i], float(lv[i]), float(Q.brook_water_half(c, np.array([max(sv, 0.0)]))[0])

    def rock(x, y, z, r, flat=0.6):
        K.blob(f"{name} đá {count[0]}", (x, y, z), (r, r * rnd.uniform(0.75, 0.95), r * flat), rk,
               seed=rnd.randrange(10000), rough=0.32, subdiv=2, flat_bottom=-r * 0.35)
        count[0] += 1

    pools = c["pools"]
    for q, (s0, s1, L) in enumerate(pools):
        # đá cuội dọc bờ vũng
        for sv in np.arange(max(s0, 0.3), s1 - BROOK_FALL_GAP, 0.8):
            for sgn in (-1, 1):
                if rnd.random() < 0.6:
                    p, n_, t_, z, wh = at(sv + rnd.uniform(-0.3, 0.3))
                    r = rnd.uniform(0.18, 0.4)
                    d = wh + rnd.uniform(-0.15, 0.2)
                    x, y = p + n_ * sgn * d
                    rock(x, y, max(z, terrain(x, y)) - r * 0.3, r)
        if q + 1 == len(pools):
            continue
        fall = L - pools[q + 1][2]
        # tảng đá hai bên mép thác, đôi khi một tảng giữa dòng chia nước
        p, n_, t_, z, wh = at(s1 - Q.BROOK_RAMP * 0.6)
        zm = (L + pools[q + 1][2]) / 2
        for sgn in (-1, 1):
            r = rnd.uniform(0.45, 0.75)
            x, y = p + n_ * sgn * (wh - 0.05 + rnd.uniform(-0.1, 0.15))
            rock(x, y, max(zm, terrain(x, y) - 0.2) - r * 0.2, r, 0.7)
        for k in range(rnd.randint(1, 2)):          # đá giữa dòng thác: nước trắng tách quanh đá
            sv = s1 - Q.BROOK_RAMP * rnd.uniform(0.2, 0.9)
            p2, n2_, _, z2, wh2 = at(sv)
            r = rnd.uniform(0.2, 0.38)
            x, y = p2 + n2_ * rnd.uniform(-0.6, 0.6) * (wh2 - 0.4)
            rock(x, y, z2 + 0.05 - r * 0.25, r)
        # bọt trắng dưới chân thác
        p, n_, t_, z, wh = at(s1 + st)
        for i in range(6 + int(fall * 4)):
            r = rnd.uniform(0.08, 0.2) * (0.8 + 0.15 * min(fall, 2.0))
            x, y = p + t_ * rnd.uniform(0.0, 1.1) ** 1.5 + n_ * rnd.uniform(-0.7, 0.7) * (wh - 0.3)
            K.blob(f"{name} bọt {q} {i}", (x, y, pools[q + 1][2] + 0.02), (r * 1.5, r, r * 0.3), foam,
                   seed=rnd.randrange(10000), rough=0.6, subdiv=2)
    # vũng mạch nước: đá quanh bờ (chừa chỗ nước chảy ra), mấy tảng lớn và bọt sủi ở phía nước phun lên
    ox, oy = P[0]
    out_a = math.atan2(tan[0, 1], tan[0, 0])
    R = rw - tuck
    for k in range(int(2 * math.pi * R / 0.7)):
        a = 2 * math.pi * k / int(2 * math.pi * R / 0.7)
        if abs((a - out_a + math.pi) % (2 * math.pi) - math.pi) < math.radians(38) or rnd.random() > 0.75:
            continue
        r = rnd.uniform(0.2, 0.45)
        x, y = ox + math.cos(a) * (R + rnd.uniform(-0.1, 0.2)), oy + math.sin(a) * (R + rnd.uniform(-0.1, 0.2))
        rock(x, y, max(lv[0], terrain(x, y)) - r * 0.3, r)
    for k in range(3):
        a = out_a + math.pi + rnd.uniform(-0.6, 0.6)
        r = rnd.uniform(0.6, 0.95)
        x, y = ox + math.cos(a) * (R + 0.15), oy + math.sin(a) * (R + 0.15)
        rock(x, y, max(lv[0], terrain(x, y)) - r * 0.25, r, 0.75)
    for i in range(6):
        a = out_a + math.pi + rnd.uniform(-0.7, 0.7)
        rr = rnd.uniform(0.3, R - 0.8)
        r = rnd.uniform(0.08, 0.18)
        K.blob(f"{name} bọt nguồn {i}", (ox + math.cos(a) * rr, oy + math.sin(a) * rr, lv[0] + 0.03),
               (r * 1.3, r, r * 0.35), foam, seed=rnd.randrange(10000), rough=0.5, subdiv=2)
    print(f"[the_gioi] suối đá {name}: {len(pools)} vũng, {len(pools) - 1} thác, {count[0]} hòn đá, "
          f"dài {s[-1]:.0f} m", flush=True)


BROOK_FALL_GAP = 1.2     # đá cuội dọc bờ dừng trước mép thác chừng này (mép thác có tảng đá riêng)
TM.MOTION_CLASSES.setdefault("BrookFalls", (0.0, 1.0, 0.0))     # lớp M: nước thác của suối đá chảy như thác


@K.cached
def brook_falls(name="BrookFalls"):
    """Nước thác của suối đá: vệt bọt trắng chảy dọc xen nước xanh sẫm (thác ngắn qua đá, không phải tấm trắng)."""
    m, nt, nodes, links = K.new_mat(name)
    b = K.principled(nodes, (0.6, 0.7, 0.72), 0.2, coat=0.6)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (2.6, 2.6, 0.35)
    links.new(co, mp.inputs["Vector"])
    streak = K.noise_tex(nodes, links, mp.outputs[0], 2.4, 8, 0.7)
    col = K.mix_rgb(nodes, links, K.ramp(nodes, links, streak, 0.42, 0.6), (0.05, 0.17, 0.17), (0.9, 0.94, 0.95))
    links.new(col, b.inputs["Base Color"])
    b.inputs["Emission Color"].default_value = (0.7, 0.82, 0.85, 1)
    b.inputs["Emission Strength"].default_value = 0.05
    nrm = K.bump_from(nodes, links, streak, 0.8, 0.05)
    links.new(nrm, b.inputs["Normal"])
    return K.finalize(m, nt, b, nrm)


def lava():
    """Dung nham: lòng vực (mặt phẳng dưới đáy vực), các dòng chảy bám sườn núi lửa, hồ dung nham trong miệng núi; đèn
    đêm dọc theo để ban đêm vẫn rực đỏ."""
    gl = G["land"]
    c = Q.LAVA_CHASM
    if max(p[0] for p in c["pts"]) < gl.x0 or min(p[1] for p in c["pts"]) > gl.y1:
        return
    pts = []
    P = np.asarray(c["pts"], float)
    seg = np.hypot(*(P[1:] - P[:-1]).T)
    cum = np.concatenate([[0.0], np.cumsum(seg)])
    for s in np.arange(-6.0, cum[-1] + 6.0, 1.0):
        pts.append((float(np.interp(s, cum, P[:, 0])) + (s < 0) * s * (P[1, 0] - P[0, 0]) / seg[0]
                    + (s > cum[-1]) * (s - cum[-1]) * (P[-1, 0] - P[-2, 0]) / seg[-1],
                    float(np.interp(s, cum, P[:, 1])), c["level"] - 0.3))
    KV.lava_ribbon("Vực dung nham", pts, 2 * c["half"] + 2.0, core=0.6)
    for k in range(0, len(pts), 9):
        x, y, z = pts[k]
        K.night_light((x, y, z + 1.0), (1.0, 0.35, 0.08), 2.5, 9.0)
    for n, f in enumerate(Q.LAVA_FLOWS):
        P = np.asarray(f, float)
        seg = np.hypot(*(P[1:] - P[:-1]).T)
        cum = np.concatenate([[0.0], np.cumsum(seg)])
        pts = []
        for s in np.arange(0.0, cum[-1], 0.7):
            x, y = float(np.interp(s, cum, P[:, 0])), float(np.interp(s, cum, P[:, 1]))
            pts.append((x, y, terrain(x, y) + 0.04))
        KV.lava_ribbon(f"Dòng dung nham {n}", pts, 2.6, core=1.0)
        for k in range(0, len(pts), 11):
            x, y, z = pts[k]
            K.night_light((x, y, z + 0.8), (1.0, 0.4, 0.1), 1.6, 6.0)
    v = Q.VOLCANO
    n = 48
    R = v["lava"] + 2.0
    z = 29.0 + 4.0 * (v["lava"] / v["crater"]) ** 2 - 0.3
    verts = [(v["x"], v["y"], z)] + [(v["x"] + R * math.cos(math.tau * k / n), v["y"] + R * math.sin(math.tau * k / n), z)
                                    for k in range(n)]
    ob = K.add_mesh("Hồ dung nham miệng núi", verts, [(0, 1 + k, 1 + (k + 1) % n) for k in range(n)], KV.lava())
    at = ob.data.attributes.new("core", "FLOAT", "POINT")
    at.data.foreach_set("value", [1.0] + [0.4] * n)
    K.night_light((v["x"], v["y"], z + 2.0), (1.0, 0.4, 0.1), 4.0, 14.0)


def bridge(a, b, width, name):
    """Cầu gỗ bắc qua sông (chỉ để nhìn: cả hai đầu cầu hiện nằm ngoài chỗ đi được)."""
    za, zb = terrain(*a), terrain(*b)
    z = max(za, zb) + 0.1
    direct(lambda: KT.plank_bridge(name, a, b, width, z), (a[0] + b[0]) / 2, (a[1] + b[1]) / 2)


def _strip(a, b, hw, ext0=0.0, ext1=0.0):
    """Dải chữ nhật từ a tới b (nới thêm ext0 phía a, ext1 phía b), nửa bề rộng hw: (đa giác, điểm đầu, hướng, dài)."""
    (ax, ay), (bx, by) = a, b
    L = math.hypot(bx - ax, by - ay)
    dx, dy = (bx - ax) / L, (by - ay) / L
    sx, sy = -dy, dx
    p0 = (ax - dx * ext0, ay - dy * ext0)
    p1 = (bx + dx * ext1, by + dy * ext1)
    poly = [(p0[0] - sx * hw, p0[1] - sy * hw), (p1[0] - sx * hw, p1[1] - sy * hw), (p1[0] + sx * hw, p1[1] + sy * hw),
            (p0[0] + sx * hw, p0[1] + sy * hw)]
    return poly, p0, (dx, dy), L + ext0 + ext1


def walk_bridge(a, b, width, name, kind="go", rise=1.2, walk=True, pier=False):
    """Cầu đi được: gỗ (mặt phẳng) hoặc vòm đá (cong lên `rise` ở giữa). Hai đầu chênh nhau thì đầu thấp có bậc đá đi
    lên cầu. Mặt cầu và bậc ghi vào RAMPS cho lưới đi lại (đi qua được cả trên nước, dung nham). pier: cầu ván chìa ra
    nước, mặt cầu ngang bờ ở đầu a, đầu b lơ lửng trên nước (không bậc, không lối xuống)."""
    za, zb = terrain(*a), terrain(*b)
    if pier:
        zb = za
    z = max(za, zb) + (0.12 if kind == "go" else 0.25)
    cx, cy = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    L = math.hypot(b[0] - a[0], b[1] - a[1])
    dx, dy = (b[0] - a[0]) / L, (b[1] - a[1]) / L
    hw = width / 2 - (0.15 if kind == "go" else 0.3)

    def build():
        if kind == "go":
            KT.plank_bridge(name, a, b, width, z - 0.12)
        else:
            T.arch_bridge(name, cx, cy, math.degrees(math.atan2(dy, dx)), L, width, z, rise, min(za, zb) - 1.0)
        for (ex, ey), ze, sgn in ((a, za, -1), (b, zb, 1)):
            if z - ze > 0.45 and not (pier and sgn > 0):
                run = (z - ze) / 0.5
                start = (ex + sgn * dx * run, ey + sgn * dy * run)
                T.stair_run(f"{name} bậc {sgn}", start, (-sgn * dx, -sgn * dy), run, ze, z, width - 0.4, cheek=0.4)

    direct(build, cx, cy)
    if not walk:
        return
    # lan can hai bên, kể cả hai đầu cầu đã nằm trên bờ: không bước ngang qua được
    off, thick = (width / 2 + 0.1, 0.13) if kind == "go" else (width / 2 - 0.1, 0.12)
    for sgn in (-1, 1):
        s0, s1 = sgn * off - thick, sgn * off + thick
        RAILS.append([(px - dy * s, py + dx * s) for (px, py), s in ((a, s0), (b, s0), (b, s1), (a, s1))])
    n = 1 if kind == "go" else 8
    for k in range(n):
        t0, t1 = k / n, (k + 1) / n
        p = (a[0] + dx * L * t0, a[1] + dy * L * t0)
        q = (a[0] + dx * L * t1, a[1] + dy * L * t1)
        z0 = z + (0 if kind == "go" else rise * 4 * t0 * (1 - t0))
        z1 = z + (0 if kind == "go" else rise * 4 * t1 * (1 - t1))
        poly, p0, d, length = _strip(p, q, hw, 0.05, 0.05)
        RAMPS.append((poly, p0, d, length, z0, z1))
    for (ex, ey), ze, sgn in ((a, za, -1), (b, zb, 1)) if not pier else ((a, za, -1),):
        run = max(0.8, (z - ze) / 0.5 if z - ze > 0.45 else 0.8)
        far = (ex + sgn * dx * run, ey + sgn * dy * run)
        poly, p0, d, length = _strip(far, (ex, ey), hw, 0.3, 0.05)
        RAMPS.append((poly, p0, d, length, terrain(*far), z))
    print(f"[the_gioi] cầu {name}: {L:.0f} m, mặt cầu {z:.2f} m, hai đầu {za:.2f} / {zb:.2f} m", flush=True)


def roads():
    """Bậc đá trên mọi đoạn đường dốc của quy hoạch (gọi sau khi dựng các vùng, trước cây cỏ)."""
    n = 0
    for k, rd in enumerate(Q.ROADS):
        n += road_stairs(rd["pts"], max(2.0, rd["w"] - 0.6), f"bậc đường {k}")
    print(f"[the_gioi] bậc đá trên đường dốc: {n}", flush=True)


def road_stairs(pts, width, name, steep=0.62):
    """Bậc đá ở những đoạn đường dốc hơn `steep` (bờ ruộng bậc thang, sườn mỏ): bậc nhô ra phía chân dốc cho độ dốc
    bậc vừa phải, ghi vào RAMPS."""
    P = np.asarray(pts, float)
    seg = np.hypot(*(P[1:] - P[:-1]).T)
    cum = np.concatenate([[0.0], np.cumsum(seg)])
    s = np.arange(0.0, cum[-1], 0.25)
    xs, ys = np.interp(s, cum, P[:, 0]), np.interp(s, cum, P[:, 1])
    zs = np.array([terrain(x, y) for x, y in zip(xs, ys)])
    grad = np.abs(np.gradient(zs, 0.25))
    hot = np.convolve(grad > steep, np.ones(5), "same") > 0
    runs, k = [], 0
    while k < len(s):
        if hot[k]:
            j = k
            while j + 1 < len(s) and hot[j + 1]:
                j += 1
            runs.append((max(0, k - 2), min(len(s) - 1, j + 2)))
            k = j + 1
        else:
            k += 1
    made = 0
    for i0, i1 in runs:
        lo, hi = (i0, i1) if zs[i0] < zs[i1] else (i1, i0)
        rise = zs[hi] - zs[lo]
        if rise < 0.5:
            continue
        top = (float(xs[hi]), float(ys[hi]))
        dx, dy = xs[hi] - xs[lo], ys[hi] - ys[lo]
        L = math.hypot(dx, dy)
        if L < 1e-3:
            continue
        dx, dy = dx / L, dy / L
        mid = ((xs[lo] + xs[hi]) / 2, (ys[lo] + ys[hi]) / 2)
        if any(W.inside(r[0], *mid) for r in RAMPS):     # đoạn này đã có bậc hoặc cầu dựng sẵn
            continue
        run = max(L, rise / 0.55)
        start = (top[0] - dx * run, top[1] - dy * run)
        z0 = terrain(*start)
        if zs[hi] - z0 < 0.4:
            continue
        direct(lambda nm=f"{name} {made}", st=start, d=(dx, dy), r=run, a=z0, b=float(zs[hi]):
               T.stair_run(nm, st, d, r, a, b, width, cheek=0.4), top[0], top[1], occlude=GHOST)
        poly, p0, d, length = _strip(start, top, width / 2, 0.3, 0.3)
        RAMPS.append((poly, p0, d, length, z0, float(zs[hi])))
        made += 1
    return made


def _strip_dist(x, y, pts, ext):
    """Khoảng cách từ (x, y) tới đường gấp khúc pts, hai đầu kéo dài thêm ext mét (như dải mặt nước của sông)."""
    P = [(float(px), float(py)) for px, py in pts]
    for i, j in ((0, 1), (-1, -2)):
        (ax, ay), (bx, by) = P[i], P[j]
        L = math.hypot(ax - bx, ay - by)
        P[i] = (ax + (ax - bx) / L * ext, ay + (ay - by) / L * ext)
    best = 1e9
    for (ax, ay), (bx, by) in zip(P[:-1], P[1:]):
        dx, dy = bx - ax, by - ay
        t = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
        best = min(best, math.hypot(x - ax - t * dx, y - ay - t * dy))
    return best


def lake_rim(lk):
    """Bờ của hồ có tường (lk["wall"]). Đĩa nước mặc định rộng tới r + 7 m, đất bờ cao hơn mặt nước che phần thừa; chỗ
    đất ở mép đĩa thấp hơn mặt nước thì đĩa nước nổi lơ lửng, thấy mép tròn và bóng đen bên dưới (bờ thoải còn ngập
    trong khoảng giữa thì không sao: mép đĩa vẫn khuất dưới đất). Ở các góc đó mép nước lùi về
    sát tường đá (mặt trong ở bán kính wall["r"]). Tường dựng chỗ đất ngoài tường thấp hơn đỉnh tường, trừ chỗ tường cắt
    qua dải nước của suối chảy ra khỏi hồ (suối tự kè bờ, Q.RIVERS wall).
    Trả về [(góc độ, bán kính mép nước, có tường)] mỗi RIM_STEP độ."""
    if lk["name"] in RIMS:
        return RIMS[lk["name"]]
    w = lk["wall"]
    top = lk["level"] + 0.3
    rc = w["r"] + WALL_THICK / 2
    n = int(round(360.0 / RIM_STEP))
    low, wall = [], []
    for k in range(n):
        a = math.radians(k * RIM_STEP)
        ca, sa = math.cos(a), math.sin(a)
        low.append(any(terrain(lk["x"] + R * ca, lk["y"] + R * sa) < lk["level"] - 0.02
                       for R in np.arange(lk["r"] + 5.5, lk["r"] + 7.01, 0.5)))
        stream = any(_strip_dist(lk["x"] + rc * ca, lk["y"] + rc * sa, r["pts"], 4.0) < r["half"] + 0.6
                     for r in G["rivers"])
        ro = w["r"] + WALL_THICK + 0.3
        wall.append(low[-1] and not stream and terrain(lk["x"] + ro * ca, lk["y"] + ro * sa) < top - 0.1)

    # nới một bước mỗi đầu: cạnh xiên của đĩa nước giữa hai góc nằm sau tường, hai đầu tường chôn vào bờ dốc, đầu tường
    # giáp suối gối lên tường kè của suối
    def grow(m):
        return [m[k] or m[k - 1] or m[(k + 1) % n] for k in range(n)]

    clip, wall = grow(low), grow(wall)
    RIMS[lk["name"]] = [(k * RIM_STEP, w["r"] + 0.3 if clip[k] else lk["r"] + 7.0, wall[k]) for k in range(n)]
    return RIMS[lk["name"]]


def water_walls():
    """Tường đá kè bờ nước chỗ đất bờ thấp hơn mặt nước: quanh hồ có wall (lake_rim), dọc suối có wall (Q.RIVERS).
    Không phải vật che (nhân vật không bao giờ đứng sau tường: phía sau là nước)."""
    for lk in Q.LAKES:
        if "wall" not in lk:
            continue
        rim = lake_rim(lk)
        n = len(rim)
        on = [w for _, _, w in rim]
        if not any(on):
            continue
        start = next((k for k in range(n) if not on[k]), 0)
        runs, cur = [], []
        for j in range(1, n + 1):
            k = (start + j) % n
            if on[k]:
                cur.append(k)
            elif cur:
                runs.append(cur)
                cur = []
        if cur:
            runs.append(cur)
        rc = lk["wall"]["r"] + WALL_THICK / 2
        top = lk["level"] + 0.3
        for run in runs:
            a0 = run[0] * RIM_STEP - RIM_STEP / 2
            angles = [math.radians(a0 + t * RIM_STEP / 2) for t in range(2 * len(run) + 1)]
            pts = [(lk["x"] + rc * math.cos(a), lk["y"] + rc * math.sin(a)) for a in angles]
            zb = [min(terrain(lk["x"] + (rc + s) * math.cos(a), lk["y"] + (rc + s) * math.sin(a)) for s in (-0.5, 0.5))
                  for a in angles]
            zb = [min(z, lk["level"] - 0.5) - 0.6 for z in zb]
            mx, my = pts[len(pts) // 2]
            direct(lambda: KT.stone_wall(f"Tường {lk['name']}", pts, [top] * len(pts), zb, WALL_THICK), mx, my,
                   occlude=False)
            print(f"[the_gioi] tường đá {lk['name']}: góc {a0 % 360:.0f}..{(a0 + len(run) * RIM_STEP) % 360:.0f}, "
                  f"{rc * math.radians(len(run) * RIM_STEP):.0f} m", flush=True)
    for r in Q.RIVERS:
        if "wall" not in r:
            continue
        rv = next(v for v in G["rivers"] if v["name"] == r["name"])
        P = np.asarray(r["pts"], float)
        seg = np.hypot(*(P[1:] - P[:-1]).T)
        cum = np.concatenate([[0.0], np.cumsum(seg)])
        s0, s1 = r["wall"]["s"]
        s = np.arange(s0, s1 + 0.01, 0.5)
        # như dải mặt nước trong water(): nội suy theo s, kéo dài thẳng trước điểm đầu, pháp tuyến theo gradient
        d0 = (P[1] - P[0]) / seg[0]
        x = np.where(s < 0, P[0, 0] + d0[0] * s, np.interp(s, cum, P[:, 0]))
        y = np.where(s < 0, P[0, 1] + d0[1] * s, np.interp(s, cum, P[:, 1]))
        tx, ty = np.gradient(x), np.gradient(y)
        ln = np.hypot(tx, ty)
        side = r["wall"]["side"]
        off = side * (rv["half"] + 0.6 - 0.15 + WALL_THICK / 2)
        cx, cy = x - ty / ln * off, y + tx / ln * off
        lv = np.interp(s, cum, r["levels"])
        pts = list(zip(cx.tolist(), cy.tolist()))
        zb = [min(terrain(px - side * k * ty[i] / ln[i], py + side * k * tx[i] / ln[i]) for k in (-0.5, 0.5))
              for i, (px, py) in enumerate(pts)]
        zb = [min(z, l - 0.5) - 0.6 for z, l in zip(zb, lv)]
        mx, my = pts[len(pts) // 2]
        direct(lambda: KT.stone_wall(f"Tường {r['name']}", pts, (lv + 0.3).tolist(), zb, WALL_THICK), mx, my,
               occlude=False)
        print(f"[the_gioi] tường đá {r['name']}: s {s0:g}..{s1:g}, {s1 - s0:.0f} m", flush=True)


def grass(owner):
    """Thảm cỏ (mảng cỏ nhân bản như tông môn) trên mọi chỗ đất cỏ thấy được trong các ô nền."""
    gl, H = G["land"], G["H"]
    tg = TM.Grid(gl.x0, gl.y0, gl.x1, gl.y1, gl.cell)
    # sân dọn (CLEAR) vẫn có cỏ; chỉ tránh vật cản, bệ, bậc, đường lát
    busy = TM.dilate(tg.raster(TM.WORLD_FOOT + [p for p, _ in FLOORS] + [r[0] for r in RAMPS] + PAVED), 1)
    wet, _ = flooded(gl, H, rise=0.15)
    wet |= lava_mask(gl, 1.5)
    mask, snow, slope = G["mask"], G["tint"][..., 3], G["masks"]["slope"]
    bio = G["biome"]
    names = set(owner)
    step = 1.2
    count = 0
    for j in range(int((gl.y1 - gl.y0) / step)):
        for i in range(int((gl.x1 - gl.x0) / step)):
            rnd = cell_rnd(30, i, j)
            x = gl.x0 + (i + 0.5 + rnd.uniform(-0.33, 0.33)) * step
            y = gl.y0 + (j + 0.5 + rnd.uniform(-0.33, 0.33)) * step
            z = terrain(x, y)
            v = SIN_E * y + COS_E * z
            if W.tile_name(int(math.floor((v - W.GRID_V0) / W.TILE)), int(math.floor((x - W.GRID_U0) / W.TILE))) \
                    not in names:
                continue
            gi, gj = int((x - gl.x0) / gl.cell), int((y - gl.y0) / gl.cell)
            if not (0 <= gi < gl.nx and 0 <= gj < gl.ny) or busy[gj, gi] or wet[gj, gi]:
                continue
            dirt, rock, litter = mask[gj, gi]
            if rock > 0.45 or snow[gj, gi] > 0.2 or slope[gj, gi] > 1.1 or rnd.random() < litter * 0.85:
                continue
            desert, ash, gravel, sand = bio[gj, gi]
            barren = max(desert, ash, gravel)
            if barren > 0.3:
                # đất đỏ, tro, sỏi: chỉ lác đác búi cỏ khô, càng vào giữa càng thưa
                if ash > 0.5 or sand > 0.4 or rnd.random() > 0.12 * (1.0 - barren) + 0.05:
                    continue
                dirt = max(dirt, 0.5)
            size = rnd.uniform(0.95, 1.12)
            k = rnd.randrange(5)
            if dirt > 0.15 or litter > 0.12:
                # đất nện, mép đường, nền rừng: búi cỏ tròn lẻ, thưa và nhỏ dần vào giữa sân
                if dirt > 0.3 and (dirt > 0.97 or rnd.random() > 1.1 * (1.0 - dirt) ** 1.5):
                    continue
                size *= 0.45 + 0.75 * (1.0 - max(dirt, 0.25))
                place(f"Búi cỏ {k}", lambda k=k: KT.grass_tuft(230 + k, flowers=5 if k == 4 else 0), x, y, z - 0.02,
                      rnd.uniform(0, 360), size, occlude=False, block=False)
            else:
                place(f"Cỏ {k}", lambda k=k: T.grass_patch(200 + k, flowers=14 if k == 4 else 0), x, y, z - 0.02,
                      rnd.uniform(0, 360), size, occlude=False, block=False)
            count += 1
    print(f"[the_gioi] cỏ: {count} mảng", flush=True)
