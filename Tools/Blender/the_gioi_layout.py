"""Bảng vùng của thế giới mở (KE_HOACH_THE_GIOI.md, mục 4 và 5).

Bố cục đã duyệt ngày 16/12/2026 (quy_hoach.py): Thanh Huyền Tông ở giữa, tám vùng bao quanh. Ranh giới mặt bằng của
từng vùng lấy thẳng từ quy_hoach.REGIONS, nên dời ranh giới thì sửa ở đó.

Mỗi vùng:
  id      mã vùng, cũng là tên thư mục Assets/Art/TheGioi/<id> và scene Assets/Scenes/TheGioi/Vung_<id>.unity.
          Đã phát hành thì không đổi (sau này ghi vào tệp lưu).
  code    1..13. Số hiệu vật che trong vùng = code·4096 + số thứ tự, nên sửa vùng này không làm lệch số hiệu vùng khác.
          Không dùng 14, 15: tông môn đang dùng số hiệu 1..1701 và 60000..60899 (tường chia theo ô), hai dải đó phải
          còn trống để sau này tông môn nạp chung với các vùng.
  title   tên hiện trong game.
  layout  tệp dựng công trình của vùng (vung_<...>.py); None là vùng chưa dựng: không xuất, không đi vào được.

Lõi mặt bằng của vùng là đa giác ranh giới: điểm nằm trong thì vùng đó trả lời độ cao và giữ va chạm.

Ô nền dùng một lưới chung cho cả thế giới, cùng gốc với ô nền tông môn: ô (hàng, cột) phủ u = −80 + 32·cột .. +32,
v = −40 + 32·hàng .. +32, tên "hàng_cột". Ô không khai báo tay: the_gioi.py chia theo tầm nhìn. Ô nào camera có thể
thấy từ một chỗ đi tới được thì phải có, và thuộc đúng một vùng đã dựng (vùng có nhiều mặt đất nằm trong ô đó nhất).
Các ô 0..3 × 0..4 là của tông môn (Assets/Art/TongMon): chỗ đi được của các vùng phải đủ xa để camera không bao giờ
thấy chúng, cho tới khi tông môn được dựng lại chung với thế giới (giai đoạn 5).
"""
import math

import quy_hoach as Q

TILE = 32.0
GRID_U0, GRID_V0 = -80.0, -40.0
ID_BLOCK = 4096

# Ô nền của tông môn (hàng, cột từ .. tới, tính cả hai đầu)
SECT_ROWS, SECT_COLS = (0, 3), (0, 4)

# Khung nhìn lớn nhất của camera quanh chân nhân vật, đơn vị màn hình (TongMonView: thu nhỏ tối đa 13 đơn vị nửa chiều
# cao, màn hình 16:9, nhìn cao hơn chân 0,9; ngự kiếm nâng hình thêm tới 2,5), cộng lề 1,4.
VIEW_HALF_W = 24.5
VIEW_DOWN = 13.1
VIEW_UP = 16.4

REGIONS = [
    dict(id="tien_phong_doanh", code=1, layout="vung_tien_phong"),
    dict(id="van_yeu", code=2, layout="vung_van_yeu"),
    dict(id="than_thao", code=3, layout="vung_than_thao"),
    dict(id="bach_duoc", code=4, layout="vung_bach_duoc"),
    dict(id="linh_thach", code=5, layout="vung_linh_thach"),
    dict(id="huyen_tinh", code=6, layout="vung_huyen_tinh"),
    dict(id="huyet_thu", code=7, layout="vung_huyet_thu"),
    dict(id="yeu_vuong", code=8, layout="vung_yeu_vuong"),
]
for _r in REGIONS:
    _q = Q.region(_r["id"])
    _r["title"] = _q["name"]
    _r["poly"] = [tuple(map(float, p)) for p in _q["poly"]]
del _r, _q


def region(rid):
    for r in REGIONS:
        if r["id"] == rid:
            return r
    raise SystemExit(f"Không có vùng '{rid}'. Các vùng: {', '.join(r['id'] for r in REGIONS)}")


def built():
    """Các vùng đã dựng (có tệp bố cục), theo mã số."""
    return [r for r in REGIONS if r["layout"]]


# ------------------------------------------------------------------ đa giác

def inside(poly, x, y):
    """Điểm (x, y) nằm trong đa giác."""
    res = False
    for i in range(len(poly)):
        (ax, ay), (bx, by) = poly[i], poly[i - 1]
        if (ay > y) != (by > y) and x < ax + (y - ay) * (bx - ax) / (by - ay):
            res = not res
    return res


def distance(poly, x, y):
    """Khoảng cách từ điểm tới biên đa giác (0 nếu nằm trong)."""
    if inside(poly, x, y):
        return 0.0
    best = math.inf
    for i in range(len(poly)):
        (ax, ay), (bx, by) = poly[i - 1], poly[i]
        dx, dy = bx - ax, by - ay
        t = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / max(dx * dx + dy * dy, 1e-9)))
        best = min(best, math.hypot(x - ax - t * dx, y - ay - t * dy))
    return best


def bbox(poly):
    xs, ys = [p[0] for p in poly], [p[1] for p in poly]
    return min(xs), min(ys), max(xs), max(ys)


def code_at(x, y):
    """Mã số vùng chứa điểm mặt bằng (vật che lấy số hiệu theo vùng chứa gốc của nó); ngoài mọi vùng thì vùng gần
    nhất."""
    best, code = math.inf, REGIONS[0]["code"]
    for r in REGIONS:
        d = distance(r["poly"], x, y)
        if d <= 0.0:
            return r["code"]
        if d < best:
            best, code = d, r["code"]
    return code


# ------------------------------------------------------------------ ô nền

def tile_name(row, col):
    return f"{row}_{col}"


def tile(name):
    """Ô nền theo tên: tên, góc dưới trái (u, v), cỡ."""
    row, col = (int(s) for s in name.split("_"))
    return {"name": name, "u": GRID_U0 + col * TILE, "v": GRID_V0 + row * TILE, "w": TILE, "h": TILE}


def is_sect_tile(row, col):
    return SECT_ROWS[0] <= row <= SECT_ROWS[1] and SECT_COLS[0] <= col <= SECT_COLS[1]


def sect_screen():
    """Vùng màn hình (u0, v0, u1, v1) các ô của tông môn phủ."""
    return (GRID_U0 + SECT_COLS[0] * TILE, GRID_V0 + SECT_ROWS[0] * TILE,
            GRID_U0 + (SECT_COLS[1] + 1) * TILE, GRID_V0 + (SECT_ROWS[1] + 1) * TILE)


def screen_rect(names):
    """Vùng màn hình (u0, v0, u1, v1) một nhóm ô phủ."""
    ts = [tile(n) for n in names]
    return (min(t["u"] for t in ts), min(t["v"] for t in ts),
            max(t["u"] + t["w"] for t in ts), max(t["v"] + t["h"] for t in ts))
