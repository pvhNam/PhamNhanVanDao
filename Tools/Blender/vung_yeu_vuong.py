"""Yêu Vương Điện (vùng mã 8): vùng trùm phía đông bắc, chỉ mở cho Trúc Cơ.

Mặt bằng theo quy_hoach.py: Vực Dung Nham chắn phía nam, cầu đá qua vực có kết giới Trúc Cơ ở đầu bắc (chặn hay không
là việc của Unity, lưới đi lại vẫn cho qua); thành quỷ tường đá đen, sáu tháp canh mái đen đỏ, cổng nam giữa hai tháp;
trong thành là sân lát đá đen, đại lộ từ cổng tới bậc lớn lên nền Yêu Vương Điện (cao hơn sân 3 m), hai tượng yêu thú,
chậu lửa; phía bắc là Núi Lửa Ma Thần với miệng núi và các dòng dung nham chảy vòng hai bên thành (the_gioi_dat.lava),
đá bazan, cây khô cháy.

Hàm build(D) nhận module the_gioi_dat.
"""
import math

import kit_the_gioi as KT
import kit_vung as KV
import quy_hoach as Q
import tong_mon_parts as T

TELEPORT = (148.0, 88.5)
STELE = (136.5, 87.0)
HALL = (148.0, 109.0)
STAIRS = (148.0, 94.0, 99.5, 8.0)        # x, y chân bậc, y đầu bậc, bề rộng
BRAZIERS = [(141.0, 85.0), (155.0, 85.0), (141.0, 91.5), (155.0, 91.5), (139.0, 98.0), (157.0, 98.0), (124.0, 92.0),
            (172.0, 92.0)]
PIECE = 12.0

PLACES = [
    ("truyền tống trận Yêu Vương Điện", 148.0, 85.0),
    ("đầu cầu kết giới phía bắc", 148.0, 79.6),
    ("trước Yêu Vương Điện", 148.0, 101.5),
    ("bãi Ma Binh", 132.0, 102.0),
    ("bãi Hoả Yêu", 122.0, 110.0),
    ("bia trấn vực Yêu Vương", 136.5, 85.0),
    ("sân đông thành quỷ", 170.0, 104.0),
]


def dark_flags():
    return KT.flagstones((0.085, 0.075, 0.07), (0.025, 0.018, 0.016), moss=0.0, cut=(1.2, 0.8), name="DemonFlags")


def build(D):
    # cầu đá qua Vực Dung Nham, kết giới Trúc Cơ ở đầu bắc
    b = next(b for b in Q.BRIDGES if b["a"] == (148, 57))
    D.walk_bridge(b["a"], b["b"], b["w"], "cầu đá Vực Dung Nham", kind="da", rise=1.5)
    s = next(s for s in Q.STRUCTURES if s["kind"] == "barrier")
    D.place("Kết giới Trúc Cơ", lambda: KV.barrier_gate(s["w"]), s["x"], s["y"], None, 0, 1.0)

    # tường thành: mỗi khúc tối đa PIECE m một số hiệu vật che (chỉ khúc che nhân vật mờ đi)
    wall = next(s for s in Q.STRUCTURES if s["kind"] == "wall" and s["mat"] == "den")
    pts = wall["pts"]
    k = 0
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        L = math.hypot(bx - ax, by - ay)
        n = max(1, math.ceil(L / PIECE))
        for i in range(n):
            p = (ax + (bx - ax) * i / n, ay + (by - ay) * i / n)
            q = (ax + (bx - ax) * (i + 1) / n, ay + (by - ay) * (i + 1) / n)
            D.direct(lambda p=p, q=q, k=k: KV.dark_wall(f"tường thành {k}", [p, q], wall["h"], wall["thick"], D.terrain),
                     (p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
            k += 1
    for s in (s for s in Q.STRUCTURES if s["kind"] == "tower" and s.get("roof") == "do_den"):
        D.place("Tháp thành quỷ", KV.dark_tower, s["x"], s["y"], None, 0, 1.0)

    # sân lát đá đen: đại lộ từ cổng nam tới bậc lớn, sân trước bậc
    for name, (cx, cy, hx, hy) in (("đại lộ thành quỷ", (148.0, 87.5, 3.5, 5.5)),
                                   ("sân trước điện", (148.0, 95.5, 15.0, 3.5))):
        D.direct(lambda name=name, cx=cx, cy=cy, hx=hx, hy=hy: KT.draped_rect(name, cx, cy, hx, hy, D.terrain, 0.04,
                                                                               dark_flags()), cx, cy, occlude=False)
        D.PAVED.append(D.rect(cx, cy, hx, hy))
    D.CLEAR.append(D.rect(148.0, 101.0, 36.0, 19.0))

    # bậc lớn lên nền điện (nền san phẳng ở mức 11, sân ở mức 8)
    x, y0, y1, w = STAIRS
    z0, z1 = D.terrain(x, y0), D.terrain(x, y1 + 1.0)
    D.direct(lambda: T.stair_run("bậc lớn Yêu Vương Điện", (x, y0), (0.0, 1.0), y1 - y0, z0, z1, w, cheek=0.7), x, y0)
    poly, p0, d, length = D._strip((x, y0), (x, y1), w / 2, 0.3, 0.6)
    D.RAMPS.append((poly, p0, d, length, z0, z1))
    D.place("Yêu Vương Điện", KV.demon_hall, HALL[0], HALL[1], None, 0, 2.1)
    for s in (s for s in Q.STRUCTURES if s["kind"] == "statue"):
        D.place("Tượng yêu thú", KV.demon_statue, s["x"], s["y"], None, 0, 1.3)
    for x, y in BRAZIERS:
        D.place("Chậu lửa", KV.brazier, x, y, None, 0, 1.0)
    D.teleport(*TELEPORT)
    D.place("Bia trấn vực", KT.stele, *STELE, None, 0, 1.0)
