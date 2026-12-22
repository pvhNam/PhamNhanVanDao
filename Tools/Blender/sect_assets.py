"""Thanh Huyền Tông scenery, modelled in Blender and rendered to 2D sprites (same look as the Cửu Tầng Tháp).

    blender -b -P Tools/Blender/sect_assets.py -- <out_root> <Name[,Name...]|all|list> [final]

Every asset lands in <out_root>/<Name>/ (see sect_kit.finish for the files). Assets are modelled at about their
in-game size (1 unit = 1 tile). Unity scales each placed copy by oldWidth / designedFor, where designedFor is the
width of the old hand-painted sprite this model stands for at scale 1; 0 means "the new sprite's own width", so the
model takes the old sprite's place at the same width.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sect_kit as K  # noqa: E402
from sect_kit import (TAU, blob, block_rect, box, cyl, flower, footprint_circle, footprint_poly, footprint_rect,  # noqa: E402
                      walk_floor, walk_stairs,
                      grass, hip_roof, lathe, leaf_cloud, night_light, panel, rail_line, sphere, steps, tube)
from mathutils import Vector  # noqa: E402

ASSETS = {}


def asset(name, designed_for):
    def reg(fn):
        ASSETS[name] = (fn, designed_for)
        return fn
    return reg


# ---------------------------------------------------------------- shared materials

def RIDGE():
    return K.simple((0.05, 0.06, 0.08), 0.35, coat=0.3, name="RidgeTile")


def RIDGE_TEAL():
    return K.simple((0.04, 0.12, 0.11), 0.35, coat=0.3, name="RidgeTeal")


def GREEN_FRIEZE():
    return K.simple((0.08, 0.26, 0.22), 0.45, grain=0.15, name="Frieze")


def BLUE_FRIEZE():
    return K.simple((0.05, 0.12, 0.25), 0.45, grain=0.15, name="FriezeBlue")


def WOOD_FLOOR():
    return K.wood((0.2, 0.1, 0.05), 0.55, name="Floor")


def GRASS():
    return K.leaves((0.13, 0.26, 0.05), (0.32, 0.42, 0.1), 0.6, name="Grass")


def LEAF_GREEN():
    return K.leaves((0.06, 0.2, 0.04), (0.2, 0.38, 0.08), 0.55, name="LeafGreen")


# ---------------------------------------------------------------- building parts

def podium(p, W, D, h, stairs=None, stairs_n=3, rim=True, landing=None):
    """Stone platform W x D, top at z = h, with optional front stairs `stairs` wide.
    Đi lại: bệ đặc; bậc đi lên được. landing: y của mặt trước nhà, có thì mở chiếu nghỉ từ đầu bậc tới đó (đứng trước
    cửa). Nhà mở mặt trước thì tự khai báo thêm walk_floor cho sàn trong nhà."""
    box(p + " podium", (0, 0, h / 2), (W, D, h), K.stone_blocks())
    if rim:
        box(p + " podium rim", (0, 0, h - 0.035), (W + 0.08, D + 0.08, 0.07), K.STONE_LIGHT())
    box(p + " floor", (0, 0, h + 0.005), (W - 0.04, D - 0.04, 0.02), K.paving())
    walk_floor(-W / 2, -D / 2, W / 2, D / 2, h, open=False)
    if stairs:
        steps(p + " stairs", (0, -D / 2, h), stairs, 0.17, h, stairs_n, K.STONE_LIGHT())
        for sx in (-1, 1):
            box(f"{p} stair cheek {sx}", (sx * (stairs / 2 + 0.07), -D / 2 - stairs_n * 0.085, h / 2 - 0.02),
                (0.14, stairs_n * 0.17, h - 0.04), K.STONE())
            # má bậc: không bước ngang ra khỏi bậc (lệch ra ngoài một chút để ít ăn vào bề ngang bậc)
            block_rect(sx * (stairs / 2 + 0.1), -D / 2 - stairs_n * 0.085, 0.07, stairs_n * 0.085)
        walk_stairs(0, stairs, -D / 2, 0.17, stairs_n, h)
        if landing is not None:
            walk_floor(-(stairs / 2 + 0.14), -D / 2, stairs / 2 + 0.14, landing, h)


def column(p, x, y, z0, h, r=0.085, mat=None):
    cyl(p + " col", (x, y), r, z0, z0 + h, mat or K.LACQUER(), n=12)
    cyl(p + " col base", (x, y), r * 1.6, z0, z0 + 0.08, K.STONE_LIGHT(), n=12, r_top=r * 1.25)


def lattice_window(p, cx, y, z0, w, h, glow=(1.0, 0.6, 0.24), strength=3.0, facing=-math.pi / 2):
    cells = (max(2, round(w / 0.11)), max(2, round(h / 0.11)))
    mat = K.lattice((0.32, 0.05, 0.03), glow, strength, cells=cells)
    nx, ny = math.cos(facing), math.sin(facing)
    panel(p + " window", (cx + nx * 0.052, y + ny * 0.052, z0 + h / 2), w, h, mat, facing=facing)
    # frame
    tx, ty = -ny, nx
    for sgn in (-1, 1):
        box(f"{p} window jamb {sgn}", (cx + tx * sgn * w / 2 + nx * 0.06, y + ty * sgn * w / 2 + ny * 0.06, z0 + h / 2),
            (0.05 if abs(tx) > 0.5 else 0.06, 0.05 if abs(ty) > 0.5 else 0.06, h + 0.05), K.LACQUER())
    for zz in (z0, z0 + h):
        box(f"{p} window rail {zz:.2f}", (cx + nx * 0.06, y + ny * 0.06, zz),
            (w + 0.06 if abs(tx) > 0.5 else 0.06, w + 0.06 if abs(ty) > 0.5 else 0.06, 0.05), K.LACQUER())


def double_door(p, cx, y, z0, w, h):
    for sgn in (-1, 1):
        leaf_x = cx + sgn * w / 4
        box(f"{p} door leaf {sgn}", (leaf_x, y - 0.03, z0 + h / 2), (w / 2 - 0.015, 0.05, h), K.DOOR())
        for r in range(4):
            for c in range(3):
                sphere(f"{p} stud {sgn} {r} {c}", (leaf_x + (c - 1) * w * 0.11, y - 0.06, z0 + h * (0.25 + 0.17 * r)),
                       0.018, K.GOLD(), rings=4, segs=6)
        sphere(f"{p} ring {sgn}", (cx + sgn * 0.06, y - 0.07, z0 + h * 0.5), 0.03, K.GOLD(), rings=4, segs=8)
    box(p + " door frame top", (cx, y - 0.04, z0 + h + 0.03), (w + 0.1, 0.07, 0.06), K.LACQUER())
    for sgn in (-1, 1):
        box(f"{p} door post {sgn}", (cx + sgn * (w / 2 + 0.03), y - 0.04, z0 + h / 2), (0.06, 0.07, h), K.LACQUER())


def plaster_bay(p, cx, y, z0, w, h, facing_y=-1, thick=0.08):
    box(p + " wall", (cx, y, z0 + h / 2), (w, thick, h), K.PLASTER())
    box(p + " dado", (cx, y + facing_y * 0.01, z0 + 0.2), (w, thick + 0.01, 0.4), K.DARK_WOOD())


def hall(p, W, D, z0, H, bays, back="wall", sides="wall", col_r=0.085, side_bays=None, frieze=None):
    """Columns and walls of one storey: W x D between column centres, floor at z0, height H.
    bays: front bays left to right, each 'wall' | 'window' | 'door' | 'open' | 'tallwindow'."""
    n = len(bays)
    xs = [-W / 2 + W * i / n for i in range(n + 1)]
    m = side_bays or max(1, round(D / 1.3))
    ys = [-D / 2 + D * j / m for j in range(m + 1)]
    for x in xs:
        for y in (-D / 2, D / 2):
            column(f"{p} {x:.2f} {y:.2f}", x, y, z0, H, col_r)
    for y in ys[1:-1]:
        for x in (-W / 2, W / 2):
            column(f"{p} {x:.2f} {y:.2f}", x, y, z0, H, col_r)
    yf = -D / 2 + 0.03
    for i, kind in enumerate(bays):
        x0, x1 = xs[i] + col_r, xs[i + 1] - col_r
        cx, w = (x0 + x1) / 2, x1 - x0
        q = f"{p} bay {i}"
        if kind == "wall":
            plaster_bay(q, cx, yf, z0, w, H)
        elif kind == "window":
            plaster_bay(q, cx, yf, z0, w, H)
            lattice_window(q, cx, yf, z0 + H * 0.38, w * 0.78, H * 0.48)
        elif kind == "tallwindow":
            box(q + " sill", (cx, yf, z0 + 0.2), (w, 0.08, 0.4), K.DARK_WOOD())
            lattice_window(q, cx, yf, z0 + 0.42, w * 0.94, H - 0.5)
            box(q + " head", (cx, yf, z0 + H - 0.04), (w, 0.08, 0.08), K.PLASTER())
        elif kind == "door":
            box(q + " head", (cx, yf + 0.01, z0 + H * 0.88), (w, 0.08, H * 0.24), K.PLASTER())
            lattice_window(q + " transom", cx, yf, z0 + H * 0.8, w * 0.7, H * 0.13)
            box(q + " inside", (cx, yf + 0.25, z0 + H * 0.4), (w, 0.04, H * 0.8), K.simple((0.03, 0.02, 0.02), 0.9, name="Dark"))
            double_door(q, cx, yf, z0, w * 0.86, H * 0.76)
        elif kind == "open":
            pass
    yb = D / 2 - 0.03
    if back == "wall":
        box(p + " back wall", (0, yb, z0 + H / 2), (W, 0.08, H), K.PLASTER())
    if sides == "wall":
        for sx in (-1, 1):
            box(f"{p} side wall {sx}", (sx * (W / 2 - 0.03), 0, z0 + H / 2), (0.08, D, H), K.PLASTER())
            box(f"{p} side dado {sx}", (sx * (W / 2 - 0.02), 0, z0 + 0.2), (0.09, D, 0.4), K.DARK_WOOD())
    elif sides == "window":
        for sx in (-1, 1):
            box(f"{p} side wall {sx}", (sx * (W / 2 - 0.03), 0, z0 + H / 2), (0.08, D, H), K.PLASTER())
            lattice_window(f"{p} side {sx}", sx * (W / 2 - 0.03), 0, z0 + H * 0.38, D * 0.6, H * 0.45,
                           facing=0.0 if sx > 0 else math.pi)
    # architrave and painted frieze
    zt = z0 + H
    box(p + " beam", (0, 0, zt + 0.06), (W + 0.2, D + 0.2, 0.12), K.LACQUER())
    box(p + " frieze", (0, 0, zt + 0.17), (W + 0.22, D + 0.22, 0.1), frieze or GREEN_FRIEZE())
    box(p + " gold line", (0, 0, zt + 0.125), (W + 0.23, D + 0.23, 0.015), K.GOLD())
    # bracket sets under the eaves
    k = max(4, round(W / 0.55))
    for i in range(k + 1):
        x = -W / 2 - 0.05 + (W + 0.1) * i / k
        for y in (-D / 2 - 0.11, D / 2 + 0.11):
            box(f"{p} bracket {i} {y:.1f}", (x, y, zt + 0.27), (0.12, 0.1, 0.09), K.GOLD())
            box(f"{p} bracket arm {i} {y:.1f}", (x, y, zt + 0.33), (0.22, 0.08, 0.04), K.LACQUER())
    return zt + 0.3


def railing(p, pts, z, height=0.38, post=0.06):
    rail_line(p, pts, height, K.LACQUER(), K.LACQUER(), spacing=0.42, post=post, z=z)


def hanging_lantern(p, x, y, z_top, size=0.16, drop=0.18, light=True):
    """Red paper lantern hanging from z_top."""
    tube(p + " cord", [(x, y, z_top), (x, y, z_top - drop)], 0.008, K.GOLD())
    zc = z_top - drop - size * 0.75
    lathe(p + " lantern", [(0.0, zc - size * 0.72), (size * 0.45, zc - size * 0.7), (size * 0.85, zc - size * 0.4),
                           (size, zc), (size * 0.85, zc + size * 0.4), (size * 0.45, zc + size * 0.7),
                           (0.0, zc + size * 0.72)], K.LANTERN(), center=(x, y), n=16)
    cyl(p + " cap top", (x, y), size * 0.45, zc + size * 0.66, zc + size * 0.78, K.GOLD(), n=10)
    cyl(p + " cap bottom", (x, y), size * 0.45, zc - size * 0.78, zc - size * 0.66, K.GOLD(), n=10)
    tube(p + " tassel", [(x, y, zc - size * 0.78), (x, y, zc - size * 1.4)], 0.012, K.simple((0.6, 0.05, 0.03), 0.6, name="Tassel"),
         taper=[0.6, 1.4])
    if light:
        night_light((x, y, zc), (1.0, 0.45, 0.2), 1.2, 2.2)


def ridge_pearl(p, x, y, z, mat=None):
    sphere(p + " pearl base", (x, y, z + 0.04), 0.09, K.GOLD(), squash=0.6)
    sphere(p + " pearl", (x, y, z + 0.17), 0.09, mat or K.JADE())
    tube(p + " flame", [(x, y, z + 0.25), (x, y, z + 0.38)], 0.04, K.GOLD(), taper=[1.0, 0.1])


def roof(p, W, D, z_eave, rise, colors=K.ROOF_BLUE, over=0.55, lift=0.2, ridge_mat=None, ends=None, center=(0, 0)):
    """Hip-and-gable roof over a W x D hall; returns the ridge height."""
    return K.xieshan_roof(p + " roof", center, (W / 2, D / 2), over, z_eave, rise, K.roof_tiles(*colors),
                          ridge_mat or RIDGE(), ends if ends is not None else K.JADE(),
                          K.simple((0.36, 0.06, 0.04), 0.5, grain=0.1, name="Gable"), K.LACQUER(), lift=lift,
                          ornament=K.GOLD())


# ---------------------------------------------------------------- buildings

@asset("DiscipleHouse", 0)
def disciple_house():
    W, D, ph = 4.2, 2.4, 0.3
    podium("house", W + 0.7, D + 0.6, ph, stairs=1.1, landing=-D / 2 - 0.09)
    zt = hall("house", W, D, ph, 1.5, ["wall", "window", "door", "window", "wall"])
    top = roof("house", W, D, zt, 1.0, K.ROOF_BLUE, over=0.55)
    ridge_pearl("house", 0, 0, top + 0.05)
    footprint_rect(0, 0, (W + 0.7) / 2, (D + 0.6) / 2)


@asset("Library", 0)
def library():
    """Tàng Kinh Các: two storeys, lit reading windows, a gabled porch over the door."""
    W, D, ph = 7.0, 3.0, 0.4
    podium("lib", W + 0.8, D + 0.8, ph, stairs=1.4, landing=-D / 2 - 0.09)
    zt = hall("lib", W, D, ph, 1.5, ["window", "window", "window", "door", "window", "window", "window"],
              sides="window")
    # lower eave skirt up to the upper storey
    Wu, Du = W - 1.8, D - 0.9
    hip_roof("lib skirt", (0, 0), (Wu / 2, Du / 2), (W / 2 + 0.55, D / 2 + 0.55), zt + 0.55, zt, K.roof_tiles(*K.ROOF_BLUE),
             lift=0.2, fascia=K.LACQUER(), ridge=RIDGE(), curls=True)
    z2 = zt + 0.5
    box("lib balcony", (0, 0, z2 + 0.03), (Wu + 0.5, Du + 0.5, 0.06), K.DARK_WOOD())
    railing("lib balcony rail", [(-Wu / 2 - 0.22, -Du / 2 - 0.22), (Wu / 2 + 0.22, -Du / 2 - 0.22)], z2 + 0.06, 0.28, 0.045)
    zt2 = hall("lib upper", Wu, Du, z2 + 0.06, 1.0, ["tallwindow"] * 5, sides="wall")
    top = roof("lib upper", Wu, Du, zt2, 1.0, K.ROOF_BLUE, over=0.55)
    ridge_pearl("lib", 0, 0, top + 0.05)
    # porch over the door
    pw, pd = 1.5, 0.9
    for sx in (-1, 1):
        column(f"lib porch {sx}", sx * pw / 2, -D / 2 - pd, ph, 1.45, 0.07)
    box("lib porch beam", (0, -D / 2 - pd / 2, ph + 1.5), (pw + 0.15, pd + 0.1, 0.1), K.LACQUER())
    box("lib porch frieze", (0, -D / 2 - pd / 2, ph + 1.58), (pw + 0.17, pd + 0.12, 0.07), GREEN_FRIEZE())
    hip_roof("lib porch roof", (0, -D / 2 - pd / 2 + 0.05), (0.05, pd / 2 + 0.05), (pw / 2 + 0.4, pd / 2 + 0.45),
             ph + 2.2, ph + 1.62, K.roof_tiles(*K.ROOF_BLUE), lift=0.15, fascia=K.LACQUER(), ridge=RIDGE(),
             ridge_ends=K.JADE())
    hanging_lantern("lib porch l", -pw / 2 + 0.12, -D / 2 - pd, ph + 1.45)
    hanging_lantern("lib porch r", pw / 2 - 0.12, -D / 2 - pd, ph + 1.45)
    footprint_rect(0, 0, (W + 0.8) / 2, (D + 0.8) / 2)


@asset("MartialHall", 0)
def martial_hall():
    """Võ Đường: open-fronted training hall, banners on the back wall, lanterns at the front."""
    W, D, ph = 7.8, 2.8, 0.25
    podium("dojo", W + 0.6, D + 0.6, ph, stairs=2.2, stairs_n=2)
    zt = hall("dojo", W, D, ph, 1.6, ["open"] * 7, sides="wall", frieze=BLUE_FRIEZE())
    # đi vào trong: từ mép bệ tới trước giá binh khí ở vách sau; cột mặt trước chặn, lối vào giữa các cột
    walk_floor(-W / 2 + 0.15, -(D + 0.6) / 2, W / 2 - 0.15, D / 2 - 0.35, ph + 0.02)
    for i in range(1, 7):
        block_rect(-W / 2 + W * i / 7, -D / 2, 0.09, 0.09)
    # dark wooden floor with the sect emblem
    box("dojo boards", (0, 0, ph + 0.02), (W - 0.1, D - 0.1, 0.03), WOOD_FLOOR())
    cyl("dojo emblem ring", (0, -0.15), 0.85, ph + 0.035, ph + 0.045, K.GOLD(), n=40)
    cyl("dojo emblem", (0, -0.15), 0.8, ph + 0.036, ph + 0.05, K.simple((0.2, 0.08, 0.04), 0.5, name="Emblem"), n=40)
    cyl("dojo emblem eye", (0, -0.15), 0.18, ph + 0.04, ph + 0.055, K.GOLD(), n=20)
    # banners and weapon racks on the back wall
    banner = K.cloth((0.75, 0.55, 0.12), name="Banner")
    for sx in (-1, 1):
        box(f"dojo banner {sx}", (sx * 2.5, D / 2 - 0.1, ph + 0.95), (0.55, 0.02, 1.05), banner)
        box(f"dojo banner rod {sx}", (sx * 2.5, D / 2 - 0.12, ph + 1.5), (0.65, 0.03, 0.03), K.GOLD())
        panel(f"dojo sigil {sx}", (sx * 2.5, D / 2 - 0.12, ph + 1.0), 0.28, 0.28, K.simple((0.35, 0.05, 0.02), 0.6, name="Sigil2"), uv=False)
    rack = K.DARK_WOOD()
    for sx in (-1, 1):
        for k in range(2):
            x = sx * (0.6 + k * 0.7)
            box(f"dojo rack {sx}{k}", (x, D / 2 - 0.2, ph + 0.55), (0.55, 0.06, 0.05), rack)
            for j in range(4):
                tube(f"dojo spear {sx}{k}{j}", [(x - 0.2 + j * 0.13, D / 2 - 0.25, ph + 0.05), (x - 0.2 + j * 0.13, D / 2 - 0.25, ph + 1.3)],
                     0.012, K.wood((0.35, 0.2, 0.08), name="Shaft"))
                sphere(f"dojo spear tip {sx}{k}{j}", (x - 0.2 + j * 0.13, D / 2 - 0.25, ph + 1.36), 0.03, K.simple((0.6, 0.6, 0.62), 0.25, metal=1.0, name="Steel"), squash=2.0)
    top = roof("dojo", W, D, zt, 1.05, K.ROOF_BLUE, over=0.6)
    ridge_pearl("dojo", 0, 0, top + 0.05)
    for sx in (-1, 1):
        hanging_lantern(f"dojo lantern {sx}", sx * (W / 2 - 0.05), -D / 2 - 0.05, ph + 1.6)
        hanging_lantern(f"dojo lantern in {sx}", sx * (W / 2 - 2.25), -D / 2 - 0.05, ph + 1.6, light=False)
    footprint_rect(0, 0, (W + 0.6) / 2, (D + 0.6) / 2)


@asset("MainHall", 0)
def main_hall():
    """Chính Điện: double-eaved main hall on a two-tier terrace with a lantern-lit porch."""
    W, D = 10.4, 3.8
    box("main terrace low", (0, 0, 0.18), (W + 2.0, D + 1.8, 0.36), K.stone_blocks())
    box("main terrace low rim", (0, 0, 0.345), (W + 2.06, D + 1.86, 0.05), K.STONE_LIGHT())
    ph = 0.7
    box("main terrace", (0, 0.05, 0.36 + 0.17), (W + 1.0, D + 0.9, 0.34), K.stone_blocks())
    box("main terrace rim", (0, 0.05, ph - 0.025), (W + 1.06, D + 0.96, 0.05), K.STONE_LIGHT())
    box("main floor", (0, 0.05, ph + 0.005), (W + 0.95, D + 0.85, 0.02), K.paving())
    steps("main stairs low", (0, -(D + 1.8) / 2, 0.36), 2.6, 0.17, 0.36, 2, K.STONE_LIGHT())
    steps("main stairs", (0, -(D + 0.9) / 2 + 0.05, ph), 2.2, 0.17, 0.34, 2, K.STONE_LIGHT())
    # balustrade along the upper terrace front
    for sx in (-1, 1):
        x0, x1 = sx * 1.25, sx * (W + 1.0) / 2
        rail_line(f"main balustrade {sx}", [(x0, -(D + 0.9) / 2 + 0.1), (x1, -(D + 0.9) / 2 + 0.1)], 0.3,
                  K.STONE_LIGHT(), K.STONE_LIGHT(), spacing=0.5, post=0.08, z=ph)
    bays = ["window", "window", "window", "door", "door", "door", "window", "window", "window"]
    zt = hall("main", W, D, ph, 1.8, bays, sides="window")
    Wu, Du = W - 2.2, D - 1.2
    hip_roof("main skirt", (0, 0), (Wu / 2, Du / 2), (W / 2 + 0.6, D / 2 + 0.6), zt + 0.6, zt, K.roof_tiles(*K.ROOF_BLUE),
             lift=0.24, fascia=K.LACQUER(), ridge=RIDGE())
    zt2 = hall("main upper", Wu, Du, zt + 0.5, 0.5, ["tallwindow"] * 7, sides="wall", frieze=BLUE_FRIEZE())
    top = roof("main upper", Wu, Du, zt2, 1.35, K.ROOF_BLUE, over=0.6, lift=0.3)
    ridge_pearl("main", 0, 0, top + 0.05)
    # gilded name board under the upper eave
    box("main plaque", (0, -Du / 2 - 0.14, zt + 0.75), (1.4, 0.05, 0.42), K.simple((0.07, 0.06, 0.12), 0.4, name="PlaqueBlue"))
    box("main plaque frame", (0, -Du / 2 - 0.12, zt + 0.75), (1.5, 0.04, 0.5), K.GOLD())
    for i, x in enumerate((-W / 2 + W / 9 * 3, W / 2 - W / 9 * 3)):
        hanging_lantern(f"main lantern {i}", x, -D / 2 - 0.12, ph + 1.8, 0.18)
    for i, x in enumerate((-W / 2, W / 2)):
        hanging_lantern(f"main corner lantern {i}", x, -D / 2 - 0.12, ph + 1.8, 0.15)
    # bronze cauldrons flanking the stairs
    for sx in (-1, 1):
        x = sx * 2.2
        y = -(D + 0.9) / 2 + 0.35
        lathe(f"main censer {sx}", [(0.0, ph), (0.16, ph + 0.02), (0.22, ph + 0.18), (0.2, ph + 0.34), (0.23, ph + 0.38),
                                    (0.0, ph + 0.38)], K.bronze(), center=(x, y), n=16)
    footprint_rect(0, 0.05, (W + 1.0) / 2, (D + 0.9) / 2)
    # đi lại: bậc dưới lên lối dọc mặt trước thềm thấp, bậc giữa lên chiếu nghỉ trước ba cửa; phần còn lại của hai thềm đặc
    y_low, y_up = -(D + 1.8) / 2, -(D + 0.9) / 2 + 0.05
    walk_floor(-(W + 2.0) / 2, y_low, (W + 2.0) / 2, (D + 1.8) / 2, 0.36, open=False)
    walk_floor(-(W + 1.0) / 2, y_up, (W + 1.0) / 2, (D + 0.9) / 2 + 0.05, ph, open=False)
    walk_floor(-(W + 2.0) / 2, y_low, (W + 2.0) / 2, y_up, 0.36)
    walk_stairs(0, 2.6, y_low, 0.17, 2, 0.36)
    walk_stairs(0, 2.2, y_up, 0.17, 2, ph, z_bot=0.36)
    walk_floor(-1.75, y_up, 1.75, -D / 2 - 0.09, ph)
    for sx in (-1, 1):
        block_rect(sx * 1.48, y_up + 0.05, 0.38, 0.07)                # lan can hai bên đầu bậc trên
        block_rect(sx * 1.4, y_low - 0.17, 0.07, 0.17)                # hai bên bậc dưới


@asset("ArtifactPavilion", 0)
def artifact_pavilion():
    """Vạn Khí Các: teal-roofed treasure pavilion, glowing display cases on both floors."""
    W, D, ph = 7.2, 3.2, 0.45
    podium("vk", W + 0.8, D + 0.8, ph, stairs=1.8, stairs_n=3, landing=-D / 2 - 0.09)
    teal_glow = (0.25, 0.95, 0.85)
    zt = hall("vk", W, D, ph, 1.75, ["tallwindow", "tallwindow", "open", "open", "open", "tallwindow", "tallwindow"],
              sides="window")
    # vào trong qua ba gian mở, tới trước vách trưng bày; cột giữa các gian và ba bệ ngọc chặn
    walk_floor(-1.45, -D / 2 - 0.09, 1.45, D / 2 - 0.55, ph)
    for x in (-W / 14, W / 14):
        block_rect(x, -D / 2, 0.09, 0.09)
    for x in (-1.0, 0.0, 1.0):
        block_rect(x, 0.3, 0.22, 0.22)
    # display niches seen through the open bays
    box("vk inner wall", (0, D / 2 - 0.4, ph + 0.9), (W * 0.45, 0.06, 1.7),
        K.emissive((0.05, 0.25, 0.22), teal_glow, 0.6, glow_strength=0.8, name="DisplayWall"))
    for i, x in enumerate((-1.0, 0.0, 1.0)):
        cyl(f"vk plinth {i}", (x, 0.3), 0.2, ph, ph + 0.55, K.STONE_LIGHT(), n=8)
        sphere(f"vk relic {i}", (x, 0.3, ph + 0.72), 0.14, K.emissive((0.3, 0.9, 0.8), teal_glow, 2.5, name="Relic"))
        night_light((x, 0.3, ph + 0.75), (0.35, 1.0, 0.85), 1.0, 2.0)
    Wu, Du = W - 2.0, D - 1.0
    hip_roof("vk skirt", (0, 0), (Wu / 2, Du / 2), (W / 2 + 0.6, D / 2 + 0.6), zt + 0.6, zt, K.roof_tiles(*K.ROOF_TEAL),
             lift=0.3, fascia=K.LACQUER(), ridge=RIDGE_TEAL(), curls=True)
    z2 = zt + 0.55
    box("vk balcony", (0, 0, z2 + 0.03), (Wu + 0.5, Du + 0.5, 0.06), K.DARK_WOOD())
    railing("vk balcony rail", [(-Wu / 2 - 0.22, -Du / 2 - 0.22), (Wu / 2 + 0.22, -Du / 2 - 0.22)], z2 + 0.06, 0.3, 0.045)
    zt2 = hall("vk upper", Wu, Du, z2 + 0.06, 1.25, ["tallwindow"] * 5, sides="window")
    top = roof("vk upper", Wu, Du, zt2, 1.25, K.ROOF_TEAL, over=0.6, lift=0.34, ridge_mat=RIDGE_TEAL(), ends=K.GOLD())
    ridge_pearl("vk", 0, 0, top + 0.05, K.emissive((0.3, 0.9, 0.8), teal_glow, 1.5, name="Pearl"))
    for sx in (-1, 1):
        hanging_lantern(f"vk lantern {sx}", sx * (W / 2 - 0.05), -D / 2 - 0.1, ph + 1.75, 0.16)
        hanging_lantern(f"vk lantern up {sx}", sx * (Wu / 2 - 0.05), -Du / 2 - 0.1, z2 + 1.3, 0.13, light=False)
    footprint_rect(0, 0, (W + 0.8) / 2, (D + 0.8) / 2)


@asset("SectGate", 0)
def sect_gate():
    """Cổng Tông Môn: stone piers, a tiled double roof and lanterns; walk through the middle."""
    span, pier, ph = 3.6, 0.75, 2.5
    for sx in (-1, 1):
        x = sx * (span / 2 + pier / 2)
        box(f"gate pier base {sx}", (x, 0, 0.12), (pier + 0.2, pier + 0.2, 0.24), K.STONE_LIGHT())
        box(f"gate pier {sx}", (x, 0, 0.24 + ph / 2), (pier, pier, ph), K.stone_blocks((0.42, 0.42, 0.4)))
        box(f"gate pier panel {sx}", (x, -pier / 2 - 0.01, 0.3 + ph * 0.5), (pier * 0.65, 0.03, ph * 0.6),
            K.simple((0.5, 0.5, 0.47), 0.7, grain=0.3, grain_scale=14, name="Carving"))
        for k in range(3):
            tube(f"gate cloud {sx}{k}", [(x - 0.17 + 0.34 * t / 5, -pier / 2 - 0.035, 0.75 + k * 0.5 + 0.08 * math.sin(t * 1.4))
                                        for t in range(6)], 0.025, K.JADE())
        box(f"gate pier cap {sx}", (x, 0, 0.24 + ph + 0.06), (pier + 0.14, pier + 0.14, 0.12), K.STONE_LIGHT())
    zb = 0.24 + ph + 0.12
    box("gate lintel", (0, 0, zb + 0.15), (span + 2 * pier + 0.3, 0.55, 0.3), K.LACQUER())
    box("gate frieze", (0, 0, zb + 0.38), (span + 2 * pier + 0.32, 0.57, 0.16), GREEN_FRIEZE())
    box("gate plaque", (0, -0.3, zb - 0.22), (1.3, 0.04, 0.34), K.simple((0.06, 0.08, 0.1), 0.4, name="Plaque"))
    box("gate plaque frame", (0, -0.29, zb - 0.22), (1.42, 0.03, 0.44), K.GOLD())
    for k in range(4):
        box(f"gate plaque glyph {k}", (-0.42 + k * 0.28, -0.325, zb - 0.22), (0.16, 0.01, 0.2), K.GOLD())
    for sx in (-1, 1):
        tube(f"gate plaque hanger {sx}", [(sx * 0.5, -0.29, zb - 0.05), (sx * 0.5, -0.29, zb)], 0.012, K.GOLD())
    k = 9
    for i in range(k + 1):
        x = -(span / 2 + pier) + (span + 2 * pier) * i / k
        for y in (-0.3, 0.3):
            box(f"gate bracket {i} {y}", (x, y, zb + 0.5), (0.12, 0.1, 0.09), K.GOLD())
    zr = zb + 0.55
    hip_roof("gate roof", (0, 0), (span / 2 + pier - 0.4, 0.05), (span / 2 + pier + 0.55, 0.95), zr + 0.75, zr,
             K.roof_tiles(*K.ROOF_TEAL), lift=0.3, fascia=K.LACQUER(), ridge=RIDGE_TEAL(), ridge_ends=K.JADE())
    # small upper roof
    box("gate upper post", (0, 0, zr + 0.95), (1.4, 0.4, 0.4), K.LACQUER())
    hip_roof("gate roof top", (0, 0), (0.45, 0.05), (1.25, 0.6), zr + 1.65, zr + 1.15, K.roof_tiles(*K.ROOF_TEAL),
             lift=0.22, fascia=K.LACQUER(), ridge=RIDGE_TEAL(), ridge_ends=K.JADE())
    ridge_pearl("gate", 0, 0, zr + 1.68)
    for sx in (-1, 1):
        hanging_lantern(f"gate lantern {sx}", sx * (span / 2 + pier + 0.35), -0.5, zr + 0.02, 0.16, drop=0.3)
    box("gate threshold", (0, 0, 0.04), (span, 0.7, 0.08), K.STONE_LIGHT())
    for sx in (-1, 1):
        footprint_rect(sx * (span / 2 + pier / 2), 0, (pier + 0.2) / 2, (pier + 0.2) / 2)


@asset("TeaStall", 0)
def tea_stall():
    W, D = 2.9, 1.6
    wd = K.wood((0.3, 0.16, 0.07), name="StallWood")
    box("stall deck", (0, 0, 0.06), (W + 0.3, D + 0.3, 0.12), K.STONE_LIGHT())
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(f"stall post {sx}{sy}", (sx * W / 2, sy * D / 2), 0.06, 0.12, 2.0, wd, n=10)
    box("stall beam front", (0, -D / 2, 1.95), (W + 0.2, 0.1, 0.12), K.LACQUER())
    box("stall beam back", (0, D / 2, 1.95), (W + 0.2, 0.1, 0.12), K.LACQUER())
    for sx in (-1, 1):
        box(f"stall beam side {sx}", (sx * W / 2, 0, 1.95), (0.1, D + 0.2, 0.12), K.LACQUER())
    hip_roof("stall roof", (0, 0), (W / 2 - 0.5, 0.05), (W / 2 + 0.45, D / 2 + 0.45), 2.75, 2.02,
             K.roof_tiles(*K.ROOF_TEAL), lift=0.22, fascia=K.LACQUER(), ridge=RIDGE_TEAL(), ridge_ends=K.JADE())
    # counter with a red cloth front
    box("stall counter", (0, -D / 2 + 0.35, 0.55), (W - 0.2, 0.5, 0.86), wd)
    box("stall counter top", (0, -D / 2 + 0.35, 1.0), (W - 0.1, 0.58, 0.05), K.DARK_WOOD())
    box("stall cloth", (0, -D / 2 + 0.09, 0.6), (W - 0.3, 0.02, 0.7), K.cloth((0.45, 0.06, 0.04), name="RedCloth"))
    panel("stall cloth emblem", (0, -D / 2 + 0.075, 0.62), 0.4, 0.4, K.cloth((0.75, 0.55, 0.15), name="ClothGold"), uv=False)
    # curtain (noren) across the front top
    cream = K.cloth((0.75, 0.7, 0.58), name="Noren")
    for i in range(4):
        x = -W / 2 + 0.3 + (W - 0.6) * (i + 0.5) / 4
        box(f"stall noren {i}", (x, -D / 2 - 0.02, 1.68), ((W - 0.7) / 4 - 0.04, 0.015, 0.45), cream)
    # shelves and jars at the back
    for k, z in enumerate((0.7, 1.15)):
        box(f"stall shelf {k}", (0, D / 2 - 0.2, z), (W - 0.3, 0.32, 0.04), wd)
        for j in range(6):
            x = -W / 2 + 0.45 + j * (W - 0.9) / 5
            h = 0.18 + 0.06 * ((j + k) % 3)
            lathe(f"stall jar {k}{j}", [(0, z + 0.02), (0.07, z + 0.03), (0.09, z + h * 0.6), (0.05, z + h),
                                        (0.0, z + h)], K.celadon() if (j + k) % 2 else K.simple((0.35, 0.2, 0.1), 0.4, coat=0.5, name="BrownJar"),
                  center=(x, D / 2 - 0.2), n=12)
    box("stall back panel", (0, D / 2, 1.0), (W, 0.04, 1.8), K.wood((0.22, 0.11, 0.05), name="BackPanel"))
    # teapot and cups
    lathe("stall teapot", [(0, 1.025), (0.08, 1.03), (0.11, 1.09), (0.08, 1.16), (0.03, 1.18), (0, 1.2)], K.celadon(), center=(-0.5, -D / 2 + 0.35), n=14)
    tube("stall spout", [(-0.4, -D / 2 + 0.35, 1.08), (-0.33, -D / 2 + 0.35, 1.15)], 0.015, K.celadon())
    for j in range(3):
        cyl(f"stall cup {j}", (0.1 + j * 0.18, -D / 2 + 0.3), 0.04, 1.025, 1.07, K.simple((0.85, 0.82, 0.75), 0.3, name="Porcelain"), n=10)
    for sx in (-1, 1):
        hanging_lantern(f"stall lantern {sx}", sx * (W / 2 + 0.05), -D / 2 - 0.05, 1.9, 0.15, drop=0.12)
    footprint_rect(0, 0, (W + 0.3) / 2, (D + 0.3) / 2)


# ---------------------------------------------------------------- lotus pond retreats

def bamboo_clump(p, cx, cy, count, h0, h1, seed):
    """A clump of bamboo culms with long narrow leaves at the top."""
    rnd = random.Random(seed)
    culm = K.simple((0.22, 0.36, 0.08), 0.45, coat=0.3, grain=0.2, grain_scale=30, name="BambooCulm")
    node = K.simple((0.3, 0.38, 0.14), 0.5, name="BambooNode")
    leaf = K.leaves((0.08, 0.24, 0.04), (0.28, 0.46, 0.1), 0.5, name="BambooLeaf")
    blobs = []
    for i in range(count):
        a = rnd.uniform(0, TAU)
        r = rnd.uniform(0.0, 0.28)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a) * 0.7
        h = rnd.uniform(h0, h1)
        lean = (rnd.uniform(-0.25, 0.25), rnd.uniform(-0.1, 0.12))
        top = (x + lean[0], y + lean[1], h)
        tube(f"{p} culm {i}", [(x, y, 0.0), (x + lean[0] * 0.4, y + lean[1] * 0.4, h * 0.5), top], 0.032, culm, taper=[1.0, 0.8, 0.6])
        z = 0.35
        while z < h - 0.3:
            t = z / h
            cyl(f"{p} node {i} {z:.2f}", (x + lean[0] * t * t, y + lean[1] * t * t), 0.038, z, z + 0.025, node, n=8)
            z += rnd.uniform(0.32, 0.4)
        blobs.append(((top[0], top[1], h - 0.35), (0.38, 0.3, 0.42)))
        blobs.append(((top[0] - lean[0] * 0.3, top[1], h - 0.95), (0.3, 0.25, 0.3)))
    leaf_cloud(p + " leaves", blobs, 260 * count, 0.17, 0.035, leaf, seed=seed, droop=0.55, shell=(0.5, 1.0), spread=0.8)
    grass(p + " grass", (cx, cy, 0), 0.4, 40, 0.22, GRASS(), seed=seed)
    footprint_circle(cx, cy, 0.32, 8)


@asset("Study", 0)
def study():
    """Thư Phòng: a scholar's study by the east lotus pond: slate roof, lit lattice windows, a plaque over the door,
    a veranda with a writing desk and a scroll jar, bamboo at both sides."""
    W, D, ph = 3.2, 1.9, 0.3
    PW, PD, cy = W + 0.8, D + 1.2, -0.3          # podium, deeper at the front for the veranda
    box("study podium", (0, cy, ph / 2), (PW, PD, ph), K.stone_blocks())
    box("study podium rim", (0, cy, ph - 0.035), (PW + 0.08, PD + 0.08, 0.07), K.STONE_LIGHT())
    box("study floor", (0, cy, ph + 0.005), (PW - 0.04, PD - 0.04, 0.02), WOOD_FLOOR())
    steps("study stairs", (0, cy - PD / 2, ph), 1.0, 0.17, ph, 3, K.STONE_LIGHT())
    for sx in (-1, 1):
        box(f"study stair cheek {sx}", (sx * 0.57, cy - PD / 2 - 0.255, ph / 2 - 0.02), (0.14, 0.51, ph - 0.04), K.STONE())
        block_rect(sx * 0.6, cy - PD / 2 - 0.255, 0.07, 0.255)
    # đi lại: bệ đặc, bậc và lối giữa hiên lên tới cửa (bàn viết và bình quyển trục hai bên chắn phần hiên còn lại)
    walk_floor(-PW / 2, cy - PD / 2, PW / 2, cy + PD / 2, ph, open=False)
    walk_stairs(0, 1.0, cy - PD / 2, 0.17, 3, ph)
    walk_floor(-0.64, cy - PD / 2, 0.64, -D / 2 - 0.09, ph)
    zt = hall("study", W, D, ph, 1.4, ["window", "door", "window"], sides="window", frieze=BLUE_FRIEZE())
    slate = ((0.022, 0.025, 0.03), (0.085, 0.09, 0.1))
    roof("study", W, D, zt, 0.95, slate, over=0.65)
    # plaque over the door
    yf = -D / 2
    box("study plaque frame", (0, yf - 0.07, zt - 0.08), (0.95, 0.03, 0.3), K.GOLD())
    box("study plaque", (0, yf - 0.085, zt - 0.08), (0.85, 0.03, 0.22), K.simple((0.06, 0.08, 0.1), 0.4, name="Plaque"))
    for k in range(2):
        box(f"study plaque glyph {k}", (-0.17 + k * 0.34, yf - 0.105, zt - 0.08), (0.16, 0.01, 0.16), K.GOLD())
    # veranda: low railing at the front corners, a writing desk and a scroll jar
    yv = cy - PD / 2 + 0.1
    for sx in (-1, 1):
        railing(f"study rail {sx}", [(sx * 0.62, yv), (sx * (PW / 2 - 0.1), yv), (sx * (PW / 2 - 0.1), yf - 0.05)], ph + 0.01, 0.32, 0.05)
    desk_x, desk_y = -1.05, yf - 0.42
    box("study desk top", (desk_x, desk_y, ph + 0.33), (0.75, 0.36, 0.04), K.DARK_WOOD())
    for sx in (-1, 1):
        box(f"study desk leg {sx}", (desk_x + sx * 0.33, desk_y, ph + 0.16), (0.05, 0.3, 0.32), K.LACQUER())
    paper = K.simple((0.85, 0.8, 0.66), 0.7, name="RicePaper")
    box("study desk paper", (desk_x + 0.05, desk_y - 0.02, ph + 0.355), (0.34, 0.22, 0.005), paper)
    box("study ink stone", (desk_x - 0.24, desk_y + 0.04, ph + 0.37), (0.12, 0.08, 0.03), K.simple((0.04, 0.04, 0.05), 0.3, name="Ink"))
    cyl("study brush pot", (desk_x + 0.28, desk_y + 0.08), 0.045, ph + 0.35, ph + 0.47, K.celadon(), n=10)
    for k in range(3):
        tube(f"study brush {k}", [(desk_x + 0.28 + (k - 1) * 0.015, desk_y + 0.08, ph + 0.45),
                                  (desk_x + 0.28 + (k - 1) * 0.04, desk_y + 0.08, ph + 0.6)], 0.006, K.wood((0.4, 0.3, 0.12), name="BrushHandle"))
    jar_x = 1.05
    lathe("study scroll jar", [(0, ph + 0.01), (0.12, ph + 0.02), (0.17, ph + 0.18), (0.13, ph + 0.4), (0.15, ph + 0.44),
                               (0, ph + 0.44)], K.celadon((0.45, 0.6, 0.62)), center=(jar_x, yf - 0.4), n=16)
    for k, (dx, dy, lean) in enumerate(((-0.05, 0.0, -0.08), (0.04, 0.03, 0.06), (0.0, -0.04, 0.02), (0.07, -0.02, 0.12))):
        tube(f"study scroll {k}", [(jar_x + dx, yf - 0.4 + dy, ph + 0.3), (jar_x + dx + lean, yf - 0.4 + dy, ph + 0.75)], 0.028,
             paper)
        sphere(f"study scroll knob {k}", (jar_x + dx + lean, yf - 0.4 + dy, ph + 0.77), 0.035, K.LACQUER(), rings=4, segs=8)
    for sx in (-1, 1):
        hanging_lantern(f"study lantern {sx}", sx * (W / 2 - 0.1), yf - 0.22, zt - 0.02, 0.13, drop=0.1)
    # bamboo beside the study
    bamboo_clump("study bamboo left", -PW / 2 - 0.55, 0.35, 8, 2.6, 3.4, seed=11)
    bamboo_clump("study bamboo right", PW / 2 + 0.45, 0.6, 5, 2.1, 2.8, seed=12)
    footprint_rect(0, cy, PW / 2, PD / 2)


@asset("TeaTable", 0)
def tea_table():
    """Bàn trà đàm đạo: a stone tea terrace by the west lotus pond: low lacquered table with a celadon tea set and a
    scroll, two cushions for the talkers, a red paper parasol, a floor lantern and a potted pine."""
    box("tea deck", (0, 0, 0.06), (2.9, 2.2, 0.12), K.stone_blocks())
    box("tea deck rim", (0, 0, 0.115), (2.96, 2.26, 0.03), K.STONE_LIGHT())
    box("tea deck floor", (0, 0, 0.128), (2.86, 2.16, 0.01), K.paving())
    box("tea mat", (0, -0.05, 0.138), (1.9, 1.1, 0.01), K.wood((0.42, 0.33, 0.16), 0.8, name="ReedMat"))
    lac, z = K.LACQUER(), 0.14
    top_z = z + 0.34
    box("tea table top", (0, 0, top_z), (1.0, 0.6, 0.05), K.DARK_WOOD())
    box("tea table apron", (0, 0, top_z - 0.06), (0.92, 0.52, 0.07), lac)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"tea table leg {sx}{sy}", (sx * 0.43, sy * 0.23, z + 0.15), (0.06, 0.06, 0.3), lac)
    box("tea tray", (0, 0.04, top_z + 0.035), (0.5, 0.3, 0.02), K.wood((0.3, 0.15, 0.06), name="Tray"))
    zt = top_z + 0.045
    cel = K.celadon()
    lathe("teapot", [(0, zt), (0.07, zt + 0.005), (0.095, zt + 0.05), (0.07, zt + 0.1), (0.03, zt + 0.115),
                     (0.035, zt + 0.13), (0, zt + 0.135)], cel, center=(-0.08, 0.06), n=14)
    tube("teapot spout", [(0.0, 0.06, zt + 0.04), (0.07, 0.04, zt + 0.1)], 0.012, cel)
    tube("teapot handle", [(-0.16, 0.06, zt + 0.09), (-0.2, 0.06, zt + 0.06), (-0.16, 0.06, zt + 0.03)], 0.01, cel)
    porcelain = K.simple((0.85, 0.82, 0.75), 0.3, name="Porcelain")
    tea = K.simple((0.35, 0.25, 0.05), 0.1, name="Tea")
    for i, (x, y, z0) in enumerate(((0.12, 0.0, zt), (0.17, 0.1, zt), (-0.36, -0.12, top_z + 0.025), (0.36, -0.12, top_z + 0.025))):
        cyl(f"tea cup {i}", (x, y), 0.032, z0, z0 + 0.04, porcelain, n=10)
        cyl(f"tea in cup {i}", (x, y), 0.026, z0 + 0.03, z0 + 0.036, tea, n=10)
    tube("tea scroll", [(-0.05, -0.2, top_z + 0.045), (0.25, -0.2, top_z + 0.045)], 0.025, K.simple((0.85, 0.8, 0.66), 0.7, name="RicePaper"))
    for sx in (-1, 1):
        sphere(f"tea scroll knob {sx}", (0.1 + sx * 0.16, -0.2, top_z + 0.045), 0.03, lac, rings=4, segs=8)
    cushion = K.cloth((0.5, 0.12, 0.06), name="Cushion")
    for sx in (-1, 1):
        lathe(f"tea cushion {sx}", [(0, z), (0.22, z), (0.26, z + 0.05), (0.23, z + 0.1), (0, z + 0.11)], cushion,
              center=(sx * 0.82, -0.08), n=20)
        lathe(f"tea cushion tuft {sx}", [(0, z + 0.105), (0.04, z + 0.11), (0, z + 0.125)], K.GOLD(), center=(sx * 0.82, -0.08), n=8)
    # red paper parasol at the back right, leaning over the table
    base = (1.05, 0.7)
    cyl("parasol stand", base, 0.12, z, z + 0.12, K.STONE_LIGHT(), n=10)
    top = (0.62, 0.42, 1.95)
    tube("parasol pole", [(base[0], base[1], z + 0.1), top], 0.022, K.wood((0.35, 0.2, 0.08), name="Pole"))
    paper = K.cloth((0.34, 0.035, 0.025), name="ParasolPaper")
    zc = top[2] + 0.1
    lathe("parasol canopy", [(0.0, zc + 0.14), (0.55, zc - 0.04), (0.98, zc - 0.26), (1.0, zc - 0.3), (0.0, zc + 0.08)],
          paper, center=(top[0], top[1]), n=24)
    rib = K.simple((0.1, 0.05, 0.03), 0.5, name="Rib")
    for i in range(16):
        a = TAU * i / 16
        tube(f"parasol rib {i}", [(top[0], top[1], zc + 0.125), (top[0] + 0.55 * math.cos(a), top[1] + 0.55 * math.sin(a), zc - 0.03),
                                  (top[0] + 0.99 * math.cos(a), top[1] + 0.99 * math.sin(a), zc - 0.27)], 0.008, rib)
    sphere("parasol finial", (top[0], top[1], zc + 0.17), 0.04, K.GOLD())
    lathe("parasol rim", [(0.985, zc - 0.31), (1.005, zc - 0.31), (1.005, zc - 0.27), (0.985, zc - 0.27)], K.GOLD(),
          center=(top[0], top[1]), n=32, close=False)
    # floor lantern at the front left
    wd = K.wood((0.18, 0.08, 0.04), name="LanternPost")
    lx, ly = -1.2, -0.8
    glow = K.emissive((0.8, 0.7, 0.5), (1.0, 0.7, 0.35), 0.4, glow_strength=2.2, name="AndonPaper")
    box("tea andon", (lx, ly, z + 0.32), (0.24, 0.24, 0.42), glow, bevel=0.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"tea andon frame {sx}{sy}", (lx + sx * 0.12, ly + sy * 0.12, z + 0.28), (0.03, 0.03, 0.56), wd)
    box("tea andon top", (lx, ly, z + 0.56), (0.3, 0.3, 0.03), wd)
    night_light((lx, ly - 0.05, z + 0.35), (1.0, 0.6, 0.28), 1.0, 2.2)
    # potted pine at the back left
    px, py = -1.05, 0.7
    lathe("tea pine pot", [(0, z), (0.18, z), (0.22, z + 0.08), (0.24, z + 0.2), (0, z + 0.2)], K.celadon((0.35, 0.5, 0.48)),
          center=(px, py), n=16)
    pts = bend_path((px, py, z + 0.18), (px + 0.25, py, z + 0.85), 5, 0.06, 3)
    branch("tea pine trunk", pts, 0.05, 0.025, K.bark())
    leaf_cloud("tea pine crown", [((px + 0.28, py, z + 0.9), (0.32, 0.22, 0.14)), ((px - 0.05, py, z + 0.65), (0.22, 0.18, 0.1))],
               700, 0.06, 0.018, K.leaves((0.04, 0.14, 0.04), (0.15, 0.3, 0.07), 0.6, name="PineNeedles"), seed=5, droop=0.1)
    footprint_rect(0, -0.04, 1.12, 0.36)
    footprint_circle(base[0], base[1], 0.13, 6)
    footprint_circle(px, py, 0.24, 8)


# ---------------------------------------------------------------- alchemy

@asset("AlchemyCauldron", 0)
def alchemy_cauldron():
    """Lò luyện đan: bronze tripod cauldron on a hexagonal stone base, fire glowing through the vents."""
    lathe("cauldron base", [(1.0, 0.0), (1.0, 0.18), (0.92, 0.22), (0.92, 0.3), (0.0, 0.3)], K.stone_blocks((0.4, 0.4, 0.38)), n=6)
    lathe("cauldron base rim", [(1.04, 0.16), (1.04, 0.2), (0.0, 0.2)], K.STONE_LIGHT(), n=6)
    z0 = 0.3
    for i in range(3):
        a = TAU * i / 3 - math.pi / 2
        x, y = 0.5 * math.cos(a), 0.5 * math.sin(a)
        tube(f"cauldron leg {i}", [(x * 1.1, y * 1.1, z0), (x, y, z0 + 0.35), (x * 0.8, y * 0.8, z0 + 0.6)], 0.09, K.bronze(),
             taper=[1.3, 0.9, 1.0])
        sphere(f"cauldron paw {i}", (x * 1.12, y * 1.12, z0 + 0.06), 0.13, K.bronze(), squash=0.55)
    zb = z0 + 0.45
    body = [(0.0, zb), (0.35, zb + 0.02), (0.62, zb + 0.18), (0.74, zb + 0.45), (0.72, zb + 0.75), (0.62, zb + 0.95),
            (0.58, zb + 1.0), (0.64, zb + 1.04), (0.0, zb + 1.04)]
    lathe("cauldron body", body, K.bronze(), n=32)
    # fire vents glowing round the belly
    fire = K.emissive((0.4, 0.1, 0.02), (1.0, 0.42, 0.08), 6.0, name="Fire")
    for i in range(5):
        a = -math.pi / 2 + (i - 2) * 0.42
        r = 0.685
        panel(f"cauldron vent {i}", (r * math.cos(a), r * math.sin(a), zb + 0.3), 0.14, 0.12, fire, facing=a, uv=False)
    sphere("cauldron embers", (0, 0, z0 + 0.3), 0.28, K.emissive((0.2, 0.04, 0.01), (1.0, 0.3, 0.05), 0.8, glow_strength=2.5, name="Embers"), squash=0.35)
    # jade cloud medallions
    for i, a in enumerate((-math.pi / 2 - 0.9, -math.pi / 2 + 0.9)):
        cyl(f"cauldron medal {i}", (0.72 * math.cos(a), 0.72 * math.sin(a)), 0.13, zb + 0.55, zb + 0.56, K.JADE(), n=14)
        sphere(f"cauldron medal boss {i}", (0.74 * math.cos(a), 0.74 * math.sin(a), zb + 0.6), 0.12, K.celadon((0.35, 0.6, 0.52)), squash=0.5)
    sphere("cauldron medal front", (0, -0.75, zb + 0.6), 0.16, K.celadon((0.35, 0.6, 0.52)), squash=0.45)
    # handles
    for sx in (-1, 1):
        pts = [(sx * (0.6 + 0.25 * math.sin(t / 10 * math.pi)), 0, zb + 0.85 + 0.35 * (t / 10) + 0.1 * math.sin(t / 10 * math.pi)) for t in range(11)]
        tube(f"cauldron handle {sx}", pts, 0.05, K.bronze())
    # lid
    lid = [(0.66, zb + 1.04), (0.6, zb + 1.18), (0.42, zb + 1.32), (0.2, zb + 1.38), (0.12, zb + 1.45), (0.16, zb + 1.55),
           (0.0, zb + 1.6)]
    lathe("cauldron lid", [(0.0, zb + 1.04)] + lid, K.bronze(), n=32)
    sphere("cauldron knob", (0, 0, zb + 1.66), 0.1, K.bronze(), squash=1.2)
    night_light((0, -0.6, zb + 0.3), (1.0, 0.45, 0.12), 1.8, 3.0)
    footprint_poly([(math.cos(TAU * i / 6) * 1.0, math.sin(TAU * i / 6) * 1.0) for i in range(6)])


@asset("HerbShelf", 0)
def herb_shelf():
    """Kệ dược liệu: lacquered shelf of celadon jars, tinctures and dried herbs."""
    W, D, H = 1.9, 0.45, 2.0
    lac = K.LACQUER()
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"shelf post {sx}{sy}", (sx * W / 2, sy * D / 2, H / 2), (0.08, 0.08, H), lac)
    levels = [0.12, 0.62, 1.12, 1.6]
    for k, z in enumerate(levels):
        box(f"shelf board {k}", (0, 0, z), (W, D, 0.05), K.wood((0.25, 0.09, 0.05), name="ShelfWood"))
    box("shelf back", (0, D / 2 - 0.02, H / 2), (W, 0.03, H - 0.1), K.wood((0.2, 0.07, 0.04), name="ShelfBack"))
    box("shelf top", (0, 0, H + 0.03), (W + 0.18, D + 0.1, 0.07), lac)
    box("shelf crest", (0, 0, H + 0.17), (W * 0.55, 0.06, 0.22), lac)
    sphere("shelf crest jade", (0, -0.04, H + 0.18), 0.1, K.JADE(), squash=0.5)
    rnd = random.Random(4)
    jar_mats = [K.celadon(), K.celadon((0.55, 0.68, 0.6)), K.simple((0.55, 0.3, 0.08), 0.15, coat=0.8, name="Amber")]
    for k, z in enumerate(levels[:3]):
        x = -W / 2 + 0.2
        while x < W / 2 - 0.2:
            kind = rnd.random()
            if kind < 0.55:
                r = rnd.uniform(0.09, 0.14)
                h = rnd.uniform(0.2, 0.32)
                lathe(f"shelf jar {k} {x:.2f}", [(0, z + 0.025), (r * 0.7, z + 0.03), (r, z + h * 0.55), (r * 0.55, z + h),
                                                  (r * 0.6, z + h + 0.03), (0, z + h + 0.03)], jar_mats[rnd.randrange(2)],
                      center=(x, 0.0), n=14)
                x += r * 2 + 0.06
            elif kind < 0.8:
                lathe(f"shelf bottle {k} {x:.2f}", [(0, z + 0.025), (0.05, z + 0.03), (0.05, z + 0.17), (0.02, z + 0.22),
                                                     (0.02, z + 0.26), (0, z + 0.26)], jar_mats[2], center=(x, -0.05), n=10)
                x += 0.14
            else:
                box(f"shelf box {k} {x:.2f}", (x + 0.05, 0, z + 0.08), (0.24, 0.22, 0.12), K.wood((0.35, 0.2, 0.08), name="Box"))
                x += 0.32
    for i in range(3):
        x = -0.4 + i * 0.4
        tube(f"shelf herbs {i}", [(x, 0.0, levels[3] + 0.4), (x + 0.02, 0.0, levels[3] + 0.05)], 0.05,
             K.leaves((0.2, 0.25, 0.05), (0.4, 0.3, 0.08), name="DriedHerb"), taper=[0.4, 1.2])
        tube(f"shelf string {i}", [(x, 0.0, levels[3] + 0.42), (x, 0.0, levels[3] + 0.47)], 0.01, K.simple((0.5, 0.1, 0.05), name="String"))
    footprint_rect(0, 0, W / 2 + 0.05, D / 2 + 0.05)


# ---------------------------------------------------------------- trees and plants

def branch(p, pts, r0, r1, mat):
    n = len(pts)
    tube(p, pts, 1.0, mat, taper=[r0 + (r1 - r0) * i / (n - 1) for i in range(n)])


def bend_path(a, b, n=6, wobble=0.06, seed=0, lift=0.0):
    rnd = random.Random(seed)
    a, b = Vector(a), Vector(b)
    out = []
    for i in range(n):
        t = i / (n - 1)
        p = a.lerp(b, t)
        if 0 < i < n - 1:
            p += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.5, 0.5))) * wobble
            p.z += lift * math.sin(t * math.pi)
        out.append(tuple(p))
    return out


def ochre_tree(seed):
    rnd = random.Random(seed)
    bark = K.bark((0.16, 0.1, 0.06))
    gold = K.leaves((0.55, 0.28, 0.03), (0.85, 0.6, 0.1), 0.5, name="OchreLeaf")
    gold_dark = K.leaves((0.3, 0.14, 0.02), (0.45, 0.25, 0.04), 0.6, name="OchreInner")
    trunk_top = (0.04, 0.02, 0.85)
    branch("trunk", bend_path((0, 0, 0), trunk_top, 6, 0.04, seed), 0.15, 0.09, bark)
    for k in range(4):
        tube(f"root {k}", [(0.18 * math.cos(k * 1.6 + 0.3), 0.18 * math.sin(k * 1.6 + 0.3), 0.0), (0, 0, 0.22)], 0.04, bark, taper=[0.6, 1.2])
    crowns = []
    for k in range(6):
        a = TAU * k / 6 + rnd.uniform(-0.3, 0.3)
        rr = rnd.uniform(0.45, 0.75)
        c = (math.cos(a) * rr, math.sin(a) * rr * 0.7, rnd.uniform(1.35, 1.75))
        crowns.append((c, (rnd.uniform(0.42, 0.55), rnd.uniform(0.38, 0.48), rnd.uniform(0.32, 0.4))))
        branch(f"bough {k}", bend_path(trunk_top, (c[0] * 0.8, c[1] * 0.8, c[2] - 0.1), 5, 0.05, seed + k, lift=0.05), 0.07, 0.025, bark)
    crowns.append(((0.0, 0.05, 1.95), (0.55, 0.5, 0.38)))
    for i, (c, r) in enumerate(crowns):
        blob(f"crown core {i}", c, tuple(v * 0.8 for v in r), gold_dark, seed=seed + i, rough=0.2)
    leaf_cloud("crown", crowns, 5200, 0.12, 0.09, gold, seed=seed, droop=0.3)
    footprint_circle(0, 0, 0.2)


def pine_tree(seed):
    rnd = random.Random(seed)
    bark = K.bark((0.17, 0.11, 0.07))
    needles = K.leaves((0.05, 0.14, 0.05), (0.16, 0.3, 0.1), 0.55, scale=14, name="Needles")
    inner = K.leaves((0.02, 0.06, 0.02), (0.05, 0.1, 0.03), 0.7, name="NeedleInner")
    trunk = [(0, 0, 0), (0.1, 0.02, 0.35), (0.02, 0.0, 0.7), (-0.15, 0.03, 1.0), (-0.12, 0.05, 1.3), (0.02, 0.05, 1.55),
             (0.1, 0.06, 1.75)]
    branch("trunk", trunk, 0.17, 0.06, bark)
    for k in range(4):
        tube(f"root {k}", [(0.24 * math.cos(k * 1.7), 0.2 * math.sin(k * 1.7), 0.0), (0, 0, 0.2)], 0.05, bark, taper=[0.5, 1.2])
    pads = [((0.75, 0.0, 0.95), (0.62, 0.42, 0.16), (0.05, 0.0, 0.75)),
            ((-0.8, 0.05, 1.2), (0.6, 0.4, 0.15), (-0.12, 0.03, 1.05)),
            ((0.55, 0.15, 1.45), (0.5, 0.38, 0.15), (-0.05, 0.05, 1.35)),
            ((-0.45, 0.1, 1.65), (0.48, 0.36, 0.14), (0.0, 0.05, 1.55)),
            ((0.15, 0.08, 1.92), (0.45, 0.38, 0.18), (0.1, 0.06, 1.75)),
            ((0.95, -0.1, 0.7), (0.32, 0.26, 0.11), (0.06, 0.0, 0.6))]
    blobs = []
    for i, (c, r, src) in enumerate(pads):
        c = (c[0] + rnd.uniform(-0.05, 0.05), c[1], c[2] + rnd.uniform(-0.04, 0.04))
        branch(f"limb {i}", bend_path(src, (c[0] * 0.85, c[1], c[2] - 0.08), 5, 0.06, seed + i, lift=0.06), 0.06, 0.02, bark)
        blob(f"pad core {i}", c, (r[0] * 0.85, r[1] * 0.85, r[2] * 0.8), inner, seed=seed + i, rough=0.25)
        blobs.append((c, r))
    leaf_cloud("needles", blobs, 9000, 0.1, 0.035, needles, seed=seed, droop=0.05, spread=0.5, shell=(0.75, 1.05),
               top_bias=0.85, normal_mix=0.8)
    footprint_circle(0, 0, 0.22)


@asset("OchreTree", 0)
def ochre_tree_a():
    ochre_tree(3)


@asset("OchreTree2", 0)
def ochre_tree_b():
    ochre_tree(11)


@asset("Pine", 0)
def pine_a():
    pine_tree(5)


@asset("Pine2", 0)
def pine_b():
    pine_tree(17)


@asset("PeonyShrub", 0)
def peony_shrub():
    leaf = LEAF_GREEN()
    blobs = [((0, 0, 0.26), (0.32, 0.25, 0.22)), ((-0.18, 0.02, 0.2), (0.2, 0.18, 0.17)), ((0.2, 0.0, 0.22), (0.2, 0.18, 0.17))]
    blob("shrub core", (0, 0, 0.22), (0.3, 0.22, 0.2), K.leaves((0.02, 0.07, 0.02), (0.05, 0.12, 0.03), name="ShrubInner"), seed=2, rough=0.2)
    leaf_cloud("shrub", blobs, 1400, 0.07, 0.045, leaf, seed=2, droop=0.15)
    pink = K.cloth((0.85, 0.32, 0.42), name="Peony")
    heart = K.simple((0.95, 0.75, 0.2), 0.5, name="Pollen")
    rnd = random.Random(7)
    for i in range(8):
        a = rnd.random() * TAU
        p = (math.cos(a) * rnd.uniform(0.05, 0.28), math.sin(a) * rnd.uniform(0.05, 0.2) - 0.06, rnd.uniform(0.34, 0.5))
        flower(f"peony {i}", p, 0.09, pink, heart, petals=6, rings=3, cup=0.5, facing=(math.cos(a) * 0.4, -0.4, 1), seed=i)
    footprint_circle(0, 0, 0.22)


@asset("MeadowFlowers", 0)
def meadow_flowers():
    grass("grass", (0, 0, 0), 0.3, 90, 0.38, GRASS(), seed=3)
    white = K.cloth((0.92, 0.92, 0.88), name="Petal")
    heart = K.simple((0.95, 0.75, 0.15), 0.5, name="Pollen")
    stem = K.simple((0.15, 0.3, 0.06), 0.6, name="Stem")
    for i, (x, y, h) in enumerate(((-0.12, -0.05, 0.42), (0.1, 0.02, 0.5), (0.02, -0.12, 0.3), (0.2, -0.08, 0.36))):
        tube(f"stem {i}", [(x, y, 0), (x + 0.02, y, h * 0.6), (x, y, h)], 0.008, stem)
        flower(f"daisy {i}", (x, y, h), 0.06, white, heart, petals=5, cup=0.12, facing=(0, -0.5, 1), seed=i)


@asset("StoneShelf", 0)
def stone_shelf():
    rk = K.rock((0.17, 0.18, 0.16), moss=(0.06, 0.14, 0.02), moss_amount=0.4, scale=4.0)
    blob("slab", (0.0, 0.0, 0.1), (0.38, 0.24, 0.15), rk, seed=1, rough=0.2, freq=1.2, flat_bottom=0.0)
    blob("slab 2", (0.28, 0.08, 0.07), (0.2, 0.16, 0.1), rk, seed=2, rough=0.25, flat_bottom=0.0)
    blob("pebble", (-0.3, -0.12, 0.03), (0.07, 0.06, 0.05), rk, seed=3, rough=0.2, subdiv=3)
    grass("tuft", (-0.25, 0.08, 0), 0.1, 20, 0.16, GRASS(), seed=5)
    footprint_poly([(-0.38, -0.2), (0.45, -0.12), (0.45, 0.2), (-0.38, 0.2)])


@asset("MossyBoulder", 0)
def mossy_boulder():
    rk = K.rock((0.17, 0.18, 0.16), moss=(0.05, 0.13, 0.02), moss_amount=0.6, scale=1.4)
    blob("boulder", (0.0, 0.0, 0.5), (1.15, 0.75, 0.62), rk, seed=4, rough=0.18, freq=1.1, subdiv=5, flat_bottom=0.0)
    blob("boulder small", (0.95, -0.25, 0.18), (0.3, 0.25, 0.22), rk, seed=5, rough=0.25, flat_bottom=0.0)
    blob("pebble a", (-1.1, -0.4, 0.06), (0.12, 0.1, 0.08), rk, seed=6, subdiv=3, flat_bottom=0.0)
    blob("pebble b", (1.3, -0.5, 0.05), (0.09, 0.08, 0.06), rk, seed=7, subdiv=3, flat_bottom=0.0)
    for i, (x, y) in enumerate(((-0.9, -0.45), (0.5, -0.6), (-0.2, -0.65), (1.2, 0.1))):
        grass(f"tuft {i}", (x, y, 0), 0.16, 30, 0.22, GRASS(), seed=10 + i)
    footprint_poly([(-1.15, -0.45), (-0.6, -0.72), (0.6, -0.72), (1.25, -0.4), (1.2, 0.35), (0.6, 0.7), (-0.6, 0.7),
                    (-1.15, 0.35)])


@asset("KarstPeaks", 0)
def karst_peaks():
    rk = K.rock((0.15, 0.19, 0.17), moss=(0.05, 0.13, 0.02), moss_amount=0.45, scale=0.9)
    peaks = [((0.0, 0.4, 0.0), 0.95, 3.6), ((-1.3, 0.1, 0.0), 0.8, 2.6), ((1.35, 0.25, 0.0), 0.85, 2.9),
             ((-2.2, -0.3, 0.0), 0.55, 1.5), ((2.3, -0.25, 0.0), 0.6, 1.7), ((0.6, -0.5, 0.0), 0.5, 1.2),
             ((-0.7, -0.6, 0.0), 0.45, 0.9)]
    green = LEAF_GREEN()
    for i, (c, r, h) in enumerate(peaks):
        blob(f"peak {i}", (c[0], c[1], h * 0.5), (r, r * 0.8, h * 0.5), rk, seed=20 + i, rough=0.3, freq=2.6, subdiv=5,
             flat_bottom=0.0, stretch=0.3)
        leaf_cloud(f"peak moss {i}", [((c[0] - 0.05, c[1] - 0.05, h * 0.97), (r * 0.5, r * 0.4, 0.15))], 500, 0.1, 0.06,
                   green, seed=i, droop=0.4)
    for i, (x, y) in enumerate(((-1.8, -0.8), (-0.2, -1.0), (1.0, -0.9), (2.4, -0.8), (-2.6, -0.5))):
        leaf_cloud(f"bush {i}", [((x, y, 0.2), (0.3, 0.2, 0.2))], 400, 0.08, 0.05, green, seed=40 + i, droop=0.2)
        grass(f"tuft {i}", (x + 0.25, y - 0.1, 0), 0.15, 25, 0.25, GRASS(), seed=50 + i)
    footprint_poly([(-2.7, -0.7), (2.8, -0.7), (2.8, 0.4), (1.5, 1.0), (-1.5, 0.9), (-2.7, 0.3)])


# ---------------------------------------------------------------- props

@asset("StoneLantern", 0)
def stone_lantern():
    st = K.rock((0.22, 0.23, 0.21), moss=(0.07, 0.15, 0.03), moss_amount=0.35, scale=6.0, name="LanternStone")
    lathe("base", [(0.3, 0.0), (0.3, 0.08), (0.24, 0.12), (0.0, 0.12)], st, n=6)
    lathe("shaft", [(0.12, 0.12), (0.1, 0.3), (0.1, 0.5), (0.13, 0.55), (0.0, 0.55)], st, n=6)
    lathe("ring", [(0.22, 0.55), (0.24, 0.6), (0.2, 0.64), (0.0, 0.64)], st, n=6)
    glow = K.emissive((0.8, 0.55, 0.25), (1.0, 0.65, 0.28), 4.0, name="LanternFire")
    lathe("firebox", [(0.15, 0.64), (0.15, 0.86), (0.0, 0.86)], st, n=6)
    for i in range(3):
        a = -math.pi / 2 + (i - 1) * (TAU / 6)
        r = 0.15 * math.cos(math.pi / 6) + 0.005
        panel(f"window {i}", (r * math.cos(a), r * math.sin(a), 0.75), 0.11, 0.13, glow, facing=a, uv=False)
    lathe("cap", [(0.32, 0.86), (0.3, 0.9), (0.18, 0.98), (0.08, 1.04), (0.0, 1.05)], st, n=6)
    sphere("finial", (0, 0, 1.1), 0.06, st, squash=1.3)
    night_light((0, -0.1, 0.75), (1.0, 0.6, 0.28), 1.0, 2.0)
    footprint_circle(0, 0, 0.26, 6)


@asset("PathLantern", 0.9)
def path_lantern():
    wd = K.wood((0.18, 0.08, 0.04), name="LanternPost")
    box("post", (0, 0, 0.45), (0.1, 0.1, 0.9), wd)
    box("foot", (0, 0, 0.04), (0.22, 0.22, 0.08), K.STONE())
    paper = K.emissive((0.35, 0.03, 0.02), (1.0, 0.35, 0.12), 0.25, glow_strength=2.4, name="RedPaper")
    box("box", (0, 0, 1.03), (0.3, 0.3, 0.3), paper, bevel=0.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"frame {sx}{sy}", (sx * 0.15, sy * 0.15, 1.03), (0.03, 0.03, 0.34), wd)
    lathe("roof", [(0.27, 1.18), (0.22, 1.22), (0.08, 1.3), (0.0, 1.31)], K.DARK_WOOD(), n=4)
    night_light((0, -0.05, 1.03), (1.0, 0.45, 0.2), 1.0, 2.0)
    footprint_circle(0, 0, 0.12, 6)


def frond(name, base, angle, L, mat, lift=0.9, droop=0.8, pairs=9, leaflet=0.13):
    """Fern frond: a curved rachis with pairs of leaflet cards shrinking towards the tip."""
    d = Vector((math.cos(angle), math.sin(angle) * 0.8, 0.0))
    side = Vector((-d.y, d.x, 0.0)).normalized()
    b = Vector(base)

    def at(u):
        return b + d * L * u + Vector((0, 0, L * lift * u - L * droop * u * u))

    verts, faces = [], []
    for k in range(pairs):
        u = (k + 0.5) / pairs
        p = at(u)
        tangent = (at(min(1, u + 0.02)) - at(max(0, u - 0.02))).normalized()
        size = leaflet * (1 - 0.75 * u)
        for sgn in (-1, 1):
            tip = p + side * sgn * size + tangent * size * 0.5 + Vector((0, 0, -size * 0.25))
            q = len(verts)
            verts += [tuple(p - tangent * size * 0.2), tuple(p + (side * sgn * 0.5 + tangent * 0.35) * size),
                      tuple(tip), tuple(p + tangent * size * 0.4)]
            faces.append((q, q + 1, q + 2, q + 3) if sgn > 0 else (q, q + 3, q + 2, q + 1))
    K.add_mesh(name, verts, faces, mat, smooth=False)
    tube(name + " rachis", [tuple(at(t / 8)) for t in range(9)], 0.006, mat)


@asset("JadePots", 0)
def jade_pots():
    cel = K.celadon((0.4, 0.62, 0.55))
    lathe("big jar", [(0.0, 0.0), (0.24, 0.0), (0.38, 0.18), (0.44, 0.42), (0.38, 0.62), (0.24, 0.72), (0.23, 0.78),
                      (0.27, 0.8), (0.0, 0.8)], cel, center=(-0.2, 0.05), n=28)
    lathe("small jar", [(0.0, 0.0), (0.17, 0.0), (0.27, 0.14), (0.3, 0.3), (0.24, 0.45), (0.15, 0.52), (0.16, 0.56),
                        (0.0, 0.56)], K.celadon((0.5, 0.68, 0.62)), center=(0.42, -0.12), n=24)
    soil = K.simple((0.08, 0.05, 0.03), 0.9, name="Soil")
    cyl("soil", (-0.2, 0.05), 0.24, 0.76, 0.77, soil)
    fern = K.leaves((0.1, 0.32, 0.05), (0.3, 0.5, 0.1), 0.5, name="Fern")
    rnd = random.Random(2)
    for i in range(11):
        a = TAU * i / 11 + rnd.uniform(-0.2, 0.2)
        frond(f"frond {i}", (-0.2, 0.05, 0.77), a, rnd.uniform(0.45, 0.7), fern)
    twig = K.bark((0.15, 0.1, 0.07), name="Twig")
    blossom = K.cloth((0.95, 0.92, 0.88), name="Blossom")
    heart = K.simple((0.95, 0.7, 0.2), 0.5, name="Pollen")
    for i, (dx, h) in enumerate(((-0.08, 0.55), (0.06, 0.62), (0.15, 0.45))):
        pts = bend_path((0.42, -0.12, 0.54), (0.42 + dx * 2, -0.12, 0.54 + h), 5, 0.04, i)
        branch(f"twig {i}", pts, 0.015, 0.006, twig)
        for j, p in enumerate(pts[2:]):
            flower(f"blossom {i}{j}", (p[0] + 0.03, p[1] - 0.02, p[2]), 0.035, blossom, heart, petals=5, cup=0.2,
                   facing=(0.3, -0.6, 1), seed=i * 7 + j)
    for i, (x, y) in enumerate(((-0.55, -0.2), (0.75, -0.25), (0.15, -0.35))):
        blob(f"pebble {i}", (x, y, 0.04), (0.08, 0.07, 0.05), K.rock(), seed=i, subdiv=3, flat_bottom=0.0)
        grass(f"tuft {i}", (x + 0.06, y + 0.04, 0), 0.08, 14, 0.15, GRASS(), seed=i)
    footprint_poly([(-0.65, -0.3), (0.75, -0.42), (0.75, 0.2), (-0.65, 0.45)])


@asset("JadeFountain", 0)
def jade_fountain():
    jade_stone = K.stone_blocks((0.13, 0.23, 0.19))
    R, H = 1.45, 0.55
    lathe("basin wall", [(R, 0.0), (R, H), (R - 0.18, H), (R - 0.18, 0.12), (0.0, 0.12)], jade_stone, n=6)
    lathe("basin rim", [(R + 0.05, H - 0.04), (R + 0.05, H + 0.04), (R - 0.22, H + 0.04), (R - 0.22, H - 0.04)],
          K.simple((0.2, 0.32, 0.27), 0.6, grain=0.2, grain_scale=10, name="JadeRim"), n=6)
    lathe("water", [(R - 0.18, H - 0.1), (0.0, H - 0.1)], K.water(), n=6)
    # back stele with a lion-head spout
    sy = R * 0.82
    box("stele", (0, sy, H + 0.55), (0.75, 0.3, 1.1), jade_stone)
    lathe("stele cap", [(0.42, H + 1.1), (0.4, H + 1.18), (0.2, H + 1.28), (0.0, H + 1.3)], K.JADE(), center=(0, sy), n=8, squash_y=0.6)
    sphere("lion head", (0, sy - 0.2, H + 0.6), 0.2, K.celadon((0.42, 0.6, 0.52)), squash=0.9)
    for sx in (-1, 1):
        sphere(f"lion ear {sx}", (sx * 0.15, sy - 0.15, H + 0.76), 0.07, K.celadon((0.42, 0.6, 0.52)))
        sphere(f"lion eye {sx}", (sx * 0.07, sy - 0.37, H + 0.66), 0.03, K.simple((0.05, 0.08, 0.07), 0.3, name="Eye"))
    sphere("lion muzzle", (0, sy - 0.36, H + 0.53), 0.1, K.celadon((0.42, 0.6, 0.52)), squash=0.7)
    stream = K.emissive((0.5, 0.8, 0.85), (0.55, 0.9, 1.0), 0.6, rough=0.05, glow_strength=0.4, name="Stream")
    tube("stream", [(0, sy - 0.43, H + 0.5), (0, sy - 0.55, H + 0.4), (0, sy - 0.62, H + 0.2), (0, sy - 0.64, H - 0.08)],
         0.035, stream)
    for k, r in enumerate((0.12, 0.22, 0.34)):
        lathe(f"ripple {k}", [(r, H - 0.095), (r + 0.015, H - 0.09), (r + 0.03, H - 0.095)],
              K.simple((0.5, 0.75, 0.75), 0.1, name="Ripple"), center=(0, sy - 0.64), n=24, close=False)
    for i, (x, y) in enumerate(((-1.3, -0.9), (1.35, -0.85), (-0.9, 1.2))):
        leaf_cloud(f"fern {i}", [((x, y, 0.15), (0.25, 0.2, 0.18))], 300, 0.1, 0.05, LEAF_GREEN(), seed=i, droop=0.3)
    footprint_poly([(math.cos(TAU * i / 6) * (R + 0.05), math.sin(TAU * i / 6) * (R + 0.05)) for i in range(6)])


BRIDGE_L, BRIDGE_W, BRIDGE_RISE = 5.6, 1.35, 0.55


def bridge_z(x):
    return 0.08 + BRIDGE_RISE * (1 - (2 * x / BRIDGE_L) ** 2)


def bridge_railing(tag, y):
    L = BRIDGE_L
    xs = [-L / 2 + L * t / 8 for t in range(9)]
    for j, x in enumerate(xs):
        z = bridge_z(x)
        box(f"rail post {tag}{j}", (x, y, z + 0.3), (0.09, 0.09, 0.6), K.LACQUER())
        if j in (0, 8, 4):
            sphere(f"finial {tag}{j}", (x, y, z + 0.67), 0.07, K.GOLD(), squash=1.3)
    for level in (0.28, 0.55):
        tube(f"rail {tag} {level}", [(x, y, bridge_z(x) + level) for x in [(-L / 2 + L * t / 16) for t in range(17)]],
             0.03 if level > 0.5 else 0.022, K.LACQUER())


@asset("Bridge", 0)
def bridge():
    """Arched wooden bridge: deck, stringers and the far railing (drawn under the player, no collider).
    The near railing is BridgeRail, drawn over the player."""
    L, Wd = BRIDGE_L, BRIDGE_W
    wd = K.wood((0.32, 0.17, 0.09), name="Planks")
    n = 24
    for i in range(n):
        x0 = -L / 2 + L * i / n
        xm = x0 + L / n / 2
        ang = math.atan(-8 * BRIDGE_RISE * xm / (L * L))
        ob = box(f"plank {i}", (0, 0, 0), (L / n - 0.01, Wd, 0.07), wd)
        ob.location = (xm, 0, bridge_z(xm))
        ob.rotation_euler = (0, -ang, 0)
    for sy in (-1, 1):
        tube(f"stringer {sy}", [(x, sy * Wd / 2, bridge_z(x) - 0.08) for x in [(-L / 2 + L * t / 16) for t in range(17)]],
             0.06, K.LACQUER())
    bridge_railing("back", Wd / 2 - 0.03)
    for sx in (-1, 1):
        box(f"abutment {sx}", (sx * (L / 2 + 0.15), 0, 0.06), (0.5, Wd + 0.3, 0.12), K.stone_blocks())


@asset("BridgeRail", 0)
def bridge_rail():
    """Near railing of the bridge, built around its own base line (y = 0) so it sorts at the front edge."""
    bridge_railing("front", 0.0)


@asset("Lotus", 0.85)
def lotus():
    pad = K.leaves((0.12, 0.35, 0.08), (0.3, 0.5, 0.12), 0.35, name="LotusPad")

    def lily(name, cx, cy, r, notch):
        n = 28
        verts = [(cx, cy, 0.02)]
        for i in range(n + 1):
            a = notch + 0.35 + (TAU - 0.7) * i / n
            verts.append((cx + r * math.cos(a), cy + r * math.sin(a) * 0.9, 0.015 + 0.01 * math.sin(i)))
        faces = [(0, i, i + 1) for i in range(1, n + 1)]
        K.add_mesh(name, verts, faces, pad, smooth=True)

    lily("pad", -0.08, 0.02, 0.32, 0.4)
    lily("pad small", 0.27, -0.12, 0.16, 2.2)
    pink = K.cloth((0.92, 0.45, 0.6), name="LotusPetal")
    heart = K.simple((0.95, 0.8, 0.25), 0.5, name="Seedpod")
    flower("lotus", (0.12, 0.08, 0.05), 0.12, pink, heart, petals=8, rings=2, cup=0.9, seed=1)
    lathe("bud", [(0, 0.03), (0.04, 0.08), (0.035, 0.16), (0, 0.22)], pink, center=(-0.25, -0.12), n=10)


@asset("TrainingPost", 1.0)
def training_post():
    wd = K.wood((0.3, 0.16, 0.07), name="DummyWood")
    box("stand", (0, 0, 0.05), (0.5, 0.35, 0.1), K.DARK_WOOD())
    cyl("trunk", (0, 0), 0.11, 0.1, 1.45, wd, n=14)
    sphere("top", (0, 0, 1.45), 0.11, wd, squash=0.5)
    for i, (z, a, L) in enumerate(((1.15, -0.5, 0.35), (1.15, 0.5, 0.35), (0.85, 0.0, 0.32))):
        tube(f"arm {i}", [(0, 0, z), (math.sin(a) * L, -math.cos(a) * L, z + 0.04)], 0.035, wd)
    tube("leg", [(0, 0, 0.45), (0, -0.25, 0.4), (0.02, -0.38, 0.12)], 0.04, wd)
    for z in (0.3, 1.3):
        cyl(f"band {z}", (0, 0), 0.115, z, z + 0.05, K.simple((0.25, 0.22, 0.2), 0.4, metal=1.0, name="Iron"), n=14)
    footprint_circle(0, 0, 0.18, 8)


@asset("GuardianLion", 2.1)
def guardian_lion():
    st = K.rock((0.36, 0.35, 0.32), moss=(0.15, 0.22, 0.07), moss_amount=0.25, scale=5.0, name="LionStone")
    box("plinth", (0, 0, 0.12), (1.25, 0.95, 0.24), K.stone_blocks((0.42, 0.42, 0.4)))
    box("plinth top", (0, 0, 0.44), (1.05, 0.8, 0.4), K.stone_blocks((0.46, 0.46, 0.43)))
    box("plinth cap", (0, 0, 0.67), (1.15, 0.88, 0.07), K.STONE_LIGHT())
    z = 0.7
    blob("haunch", (0, 0.12, z + 0.3), (0.38, 0.3, 0.3), st, seed=1, rough=0.12, flat_bottom=z)
    blob("chest", (0, -0.08, z + 0.6), (0.3, 0.26, 0.38), st, seed=2, rough=0.1)
    for sx in (-1, 1):
        cyl(f"foreleg {sx}", (sx * 0.17, -0.22), 0.08, z, z + 0.55, st, n=10)
        sphere(f"paw {sx}", (sx * 0.17, -0.27, z + 0.05), 0.1, st, squash=0.6)
    sphere("ball", (0.17, -0.38, z + 0.2), 0.14, st)
    head_c = Vector((0, -0.2, z + 1.08))
    sphere("head", tuple(head_c), 0.27, st, squash=0.95)
    rnd = random.Random(3)
    for i in range(16):
        a = TAU * i / 16
        p = head_c + Vector((math.cos(a) * 0.27, 0.12 + 0.05 * math.sin(a), math.sin(a) * 0.27))
        sphere(f"mane {i}", tuple(p), 0.1 + rnd.uniform(0, 0.03), st, rings=5, segs=8)
    sphere("snout", tuple(head_c + Vector((0, -0.24, -0.06))), 0.13, st, squash=0.7)
    for sx in (-1, 1):
        sphere(f"eye {sx}", tuple(head_c + Vector((sx * 0.1, -0.22, 0.07))), 0.05, st)
        sphere(f"brow {sx}", tuple(head_c + Vector((sx * 0.1, -0.2, 0.13))), 0.06, st, squash=0.5)
    tube("tail", [(0, 0.38, z + 0.25), (0, 0.48, z + 0.55), (0, 0.42, z + 0.75)], 0.08, st, taper=[0.6, 1.2, 1.5])
    footprint_rect(0, 0, 0.63, 0.48)


@asset("IncenseUrn", 2.2)
def incense_urn():
    box("plinth", (0, 0, 0.15), (1.2, 1.0, 0.3), K.stone_blocks())
    box("plinth cap", (0, 0, 0.32), (1.28, 1.08, 0.06), K.STONE_LIGHT())
    z = 0.35
    for i in range(3):
        a = TAU * i / 3 - math.pi / 2
        tube(f"leg {i}", [(0.32 * math.cos(a), 0.32 * math.sin(a), z), (0.28 * math.cos(a), 0.28 * math.sin(a), z + 0.3)],
             0.06, K.bronze(), taper=[1.3, 0.9])
    zb = z + 0.2
    lathe("urn", [(0.0, zb), (0.3, zb + 0.02), (0.48, zb + 0.18), (0.52, zb + 0.4), (0.46, zb + 0.55), (0.5, zb + 0.6),
                  (0.0, zb + 0.6)], K.bronze(), n=28)
    for sx in (-1, 1):
        tube(f"ear {sx}", [(sx * 0.38, 0, zb + 0.58), (sx * 0.4, 0, zb + 0.75), (sx * 0.3, 0, zb + 0.78)], 0.04, K.bronze())
    cyl("ash", (0, 0), 0.44, zb + 0.55, zb + 0.56, K.simple((0.45, 0.42, 0.38), 0.95, name="Ash"))
    ember = K.emissive((0.6, 0.2, 0.05), (1.0, 0.35, 0.08), 6.0, name="Ember")
    stick = K.simple((0.45, 0.1, 0.05), 0.6, name="Incense")
    for i, (x, y) in enumerate(((-0.1, 0.0), (0.0, 0.05), (0.1, -0.02))):
        tube(f"stick {i}", [(x, y, zb + 0.55), (x + 0.02 * i - 0.02, y, zb + 1.05)], 0.008, stick)
        sphere(f"ember {i}", (x + 0.02 * i - 0.02, y, zb + 1.06), 0.014, ember, rings=4, segs=6)
    sphere("medallion", (0, -0.5, zb + 0.35), 0.11, K.celadon((0.35, 0.6, 0.52)), squash=0.45)
    night_light((0, -0.2, zb + 0.9), (1.0, 0.5, 0.2), 0.6, 1.4)
    footprint_rect(0, 0, 0.64, 0.54)


# ---------------------------------------------------------------- courtyard walls (repeating strips)

WALL_T, WALL_H = 0.8, 0.95      # thickness (depth) and height to the coping ridge


def wall_run(length, along="x", windows=True):
    """A straight wall centred on the origin, `length` long along x or y."""
    T = WALL_T
    plaster = K.simple((0.56, 0.6, 0.54), 0.85, grain=0.12, grain_scale=10, name="WallPlaster")
    tiles = K.roof_tiles(*K.ROOF_TEAL)
    if along == "x":
        def bx(name, cy, cz, sy, sz, mat, x0=-length / 2, x1=length / 2):
            box(name, ((x0 + x1) / 2, cy, cz), (x1 - x0, sy, sz), mat)
    else:
        def bx(name, cy, cz, sy, sz, mat, x0=-length / 2, x1=length / 2):
            box(name, (cy, (x0 + x1) / 2, cz), (sy, x1 - x0, sz), mat)
    bx("wall footing", 0, 0.08, T + 0.1, 0.16, K.stone_blocks((0.3, 0.31, 0.29)))
    bx("wall body", 0, 0.16 + 0.31, T, 0.62, plaster)
    bx("wall band", 0, 0.8, T + 0.04, 0.05, K.DARK_WOOD())
    # tiled coping: two slopes along the wall
    z0, z1, over = 0.82, WALL_H, 0.14
    half = T / 2 + over
    n = 8
    for sgn in (-1, 1):
        verts, faces, uvs = [], [], []
        for j in range(3):
            u = j / 2
            for i in range(n + 1):
                a = -length / 2 + length * i / n
                b = sgn * half * u
                z = z1 + (z0 - z1) * u - 0.03 * u * (1 - u)
                verts.append((a, b, z) if along == "x" else (b, a, z))
                uvs.append((a, u * 0.6))
        for j in range(2):
            for i in range(n):
                q = j * (n + 1) + i
                f = (q, q + n + 1, q + n + 2, q + 1)
                if (sgn > 0) != (along == "y"):
                    f = f[::-1]
                faces.append(f)
        ob = K.add_mesh(f"coping {sgn}", verts, faces, tiles, smooth=True, uvs=uvs)
        ob.modifiers.new("thickness", "SOLIDIFY").thickness = 0.05
    p0 = (-length / 2, 0, z1 + 0.03) if along == "x" else (0, -length / 2, z1 + 0.03)
    p1 = (length / 2, 0, z1 + 0.03) if along == "x" else (0, length / 2, z1 + 0.03)
    tube("coping ridge", [p0, p1], 0.045, RIDGE_TEAL())
    if windows and along == "x":
        # a jade lattice "leak window" every 2 units, on the visible (south) face
        for k in range(int(length // 2)):
            x = -length / 2 + 1 + 2 * k
            y, zc, r = -T / 2 - 0.01, 0.5, 0.17
            ring = [(x + r * math.cos(TAU * i / 20), y, zc + r * math.sin(TAU * i / 20)) for i in range(20)]
            panel(f"leak {k} opening", (x, y + 0.005, zc), 2 * r, 2 * r, K.simple((0.06, 0.09, 0.08), 0.9, name="Opening"), uv=False)
            tube(f"leak {k} ring", ring, 0.025, K.JADE(), cyclic=True)
            for a in (math.pi / 4, -math.pi / 4):
                tube(f"leak {k} bar {a:.2f}", [(x - r * math.cos(a), y - 0.01, zc - r * math.sin(a)),
                                               (x + r * math.cos(a), y - 0.01, zc + r * math.sin(a))], 0.014, K.JADE())


@asset("WallH", 0)
def wall_h():
    wall_run(8.0, "x")


@asset("WallV", 0)
def wall_v():
    wall_run(24.0, "y", windows=False)


@asset("WallVEnd", 0)
def wall_v_end():
    """South end of a north-south wall: the end face and a short piece of coping."""
    wall_run(0.7, "y", windows=False)
    for ob in K.S.objs:
        ob.location.y += 0.35


TILES = {"WallH": ("x", -1.0, 1.0), "WallV": ("y", 1.0, 2.0), "TerraceWall": ("x", -2.0, 2.0)}


# ---------------------------------------------------------------- terraces, Hậu Sơn, banners, teleport arrays

TERRACE_H = 0.99       # top of the coping = ground of the upper terrace
TERRACE_P = 4.0        # the wall sprite repeats every 4 units (cropped to x -2..2)


def _period_blocks(rnd, offset, w_lo, w_hi, period=TERRACE_P):
    """Widths that fill exactly one period starting at `offset`: [(x0, x1), ...]."""
    xs, x = [], offset
    end = offset + period
    while end - x > w_hi:
        w = rnd.uniform(w_lo, w_hi)
        if end - x - w < w_lo:
            w = (end - x) / 2
        xs.append((x, x + w))
        x += w
    xs.append((x, end))
    return xs


@asset("TerraceWall", 0)
def terrace_wall():
    """Bậc thềm: retaining wall of a raised terrace. Coursed stone 0.9 high, battered back a little, a coping of light
    slabs on top (level with the upper ground), a buttress on every seam, grass at the foot and over the lip.
    Built for three periods and cropped to one, so copies laid side by side join without a seam."""
    rnd = random.Random(7)
    stones = [K.rock((0.31, 0.31, 0.28), moss=(0.08, 0.15, 0.04), moss_amount=0.3, scale=3.0, name="TerraceStoneA"),
              K.rock((0.37, 0.36, 0.32), moss=(0.08, 0.15, 0.04), moss_amount=0.3, scale=3.0, name="TerraceStoneB"),
              K.rock((0.26, 0.27, 0.25), moss=(0.07, 0.14, 0.04), moss_amount=0.35, scale=3.0, name="TerraceStoneC")]
    coping = K.rock((0.46, 0.45, 0.41), moss=(0.1, 0.17, 0.05), moss_amount=0.2, scale=2.0, name="TerraceCoping")
    mortar = K.simple((0.12, 0.12, 0.11), 0.95, name="TerraceMortar")
    box("terrace backing", (0, 0.3, 0.45), (3 * TERRACE_P, 0.5, 0.9), mortar)
    courses = [(0.0, 0.33), (0.33, 0.63), (0.63, 0.9)]
    blocks = []
    for k, (z0, z1) in enumerate(courses):
        for x0, x1 in _period_blocks(rnd, -2.0 + 0.3 * k + rnd.uniform(0, 0.2), 0.45, 0.85):
            blocks.append((x0, x1, z0, z1, 0.02 * k + rnd.uniform(-0.012, 0.012), rnd.randrange(3)))
    slabs = _period_blocks(rnd, -1.7, 0.85, 1.25)
    tufts = [(rnd.uniform(-2, 2), rnd.uniform(0.12, 0.2)) for _ in range(5)]
    tops = [(rnd.uniform(-2, 2), rnd.uniform(0.6, 0.85)) for _ in range(3)]
    for shift in (-TERRACE_P, 0.0, TERRACE_P):
        tag = f"{shift:+.0f}"
        for i, (x0, x1, z0, z1, inset, mi) in enumerate(blocks):
            box(f"terrace block {tag} {i}", ((x0 + x1) / 2 + shift, inset + 0.22, (z0 + z1) / 2),
                (x1 - x0 - 0.03, 0.44, z1 - z0 - 0.03), stones[mi], bevel=0.018)
        for i, (x0, x1) in enumerate(slabs):
            box(f"terrace coping {tag} {i}", ((x0 + x1) / 2 + shift, 0.22, 0.945), (x1 - x0 - 0.025, 0.56, 0.09), coping,
                bevel=0.012)
        # buttress on the seam: half of it shows at each end of the sprite, a whole one where two copies meet
        bx = 2.0 + shift
        box(f"terrace buttress {tag}", (bx, 0.05, 0.47), (0.38, 0.32, 0.94), stones[1], bevel=0.02)
        box(f"terrace buttress cap {tag}", (bx, 0.05, 0.985), (0.46, 0.4, 0.07), coping, bevel=0.012)
        for i, (x, r) in enumerate(tufts):
            grass(f"terrace foot grass {tag} {i}", (x + shift, -0.06, 0), r, 22, 0.2, GRASS(), seed=60 + i)
        for i, (x, r) in enumerate(tops):
            grass(f"terrace lip grass {tag} {i}", (x + shift, 0.52, TERRACE_H - 0.02), r * 0.3, 18, 0.16, GRASS(), seed=70 + i)


def stone_stairs(width):
    """Stone steps up a terrace wall: the foot on the lower ground at y = -1.2, the top level with the coping at y = 0
    (the wall's front line), low cheeks at both sides with a post at each end."""
    n, run = 4, 0.3
    rise = TERRACE_H / n
    riser = K.stone_blocks((0.4, 0.39, 0.36), name="StairRiser")
    tread = K.rock((0.5, 0.49, 0.45), moss=(0.1, 0.17, 0.05), moss_amount=0.15, scale=2.0, name="StairTread")
    cheek = K.rock((0.3, 0.3, 0.28), moss=(0.08, 0.15, 0.04), moss_amount=0.35, scale=3.0, name="StairCheek")
    inner = width - 0.44
    for s in range(n):
        z = rise * (s + 1)
        y0 = -n * run + s * run
        box(f"stair riser {s}", (0, (y0 + 0.5) / 2, z / 2), (inner, 0.5 - y0, z), riser)
        box(f"stair tread {s}", (0, y0 + run / 2 - 0.01, z + 0.012), (inner + 0.02, run + 0.03, 0.025), tread, bevel=0.008)
    for sx in (-1, 1):
        x = sx * (width / 2 - 0.11)
        for s in range(n):
            z = rise * (s + 1) + 0.12
            y0 = -n * run + s * run
            box(f"stair cheek {sx} {s}", (x, (y0 + 0.5) / 2, z / 2), (0.22, 0.5 - y0, z), cheek, bevel=0.015)
        box(f"stair post low {sx}", (x, -n * run + 0.1, 0.26), (0.26, 0.26, 0.52), cheek, bevel=0.02)
        sphere(f"stair post low knob {sx}", (x, -n * run + 0.1, 0.56), 0.1, K.STONE_LIGHT(), squash=0.8)
        box(f"stair post high {sx}", (x, 0.3, TERRACE_H + 0.17), (0.26, 0.26, 0.34), cheek, bevel=0.02)
        sphere(f"stair post high knob {sx}", (x, 0.3, TERRACE_H + 0.38), 0.1, K.STONE_LIGHT(), squash=0.8)
        grass(f"stair grass {sx}", (x + sx * 0.2, -n * run + 0.05, 0), 0.14, 24, 0.2, GRASS(), seed=80 + sx)


@asset("StoneStairs", 0)
def stone_stairs_wide():
    stone_stairs(6.0)


@asset("StoneStairsNarrow", 0)
def stone_stairs_narrow():
    stone_stairs(2.8)


def falls_water():
    m, nt, nodes, links = K.new_mat("FallsWater")
    b = K.principled(nodes, (0.75, 0.88, 0.92), 0.12)
    co = nodes.new("ShaderNodeTexCoord").outputs["Object"]
    mp = nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (16.0, 1.0, 0.6)
    links.new(co, mp.inputs["Vector"])
    n = K.noise_tex(nodes, links, mp.outputs[0], 2.5, 5.0, 0.62)
    links.new(K.mix_rgb(nodes, links, K.ramp(nodes, links, n, 0.35, 0.7), (0.3, 0.55, 0.62), (0.94, 0.98, 1.0)),
              b.inputs["Base Color"])
    b.inputs["Emission Color"].default_value = (0.55, 0.78, 0.88, 1)
    b.inputs["Emission Strength"].default_value = 0.3
    return K.finalize(m, nt, b)


FALLS_TOP, FALLS_W = 3.55, 0.75   # lip of the falls (z) and half width at the lip


@asset("Waterfall", 0)
def waterfall():
    """Thác nước: a mossy cliff across the head of the river, water pouring over a notch in the middle into foam at the
    foot (the lake itself is the water tiles in front). Shrubs and grass on the ledges."""
    rk = K.rock((0.2, 0.22, 0.2), moss=(0.06, 0.14, 0.03), moss_amount=0.5, scale=1.1, name="CliffRock")
    rk2 = K.rock((0.26, 0.27, 0.24), moss=(0.06, 0.14, 0.03), moss_amount=0.4, scale=1.6, name="CliffRockLight")
    masses = [((-3.2, 1.9, 2.0), (2.1, 1.25, 2.15), 31, rk), ((3.3, 2.0, 2.1), (2.2, 1.25, 2.25), 32, rk),
              ((0.0, 2.35, 1.75), (1.6, 0.95, 1.85), 33, rk2), ((-1.55, 1.55, 1.55), (0.95, 0.75, 1.6), 34, rk2),
              ((1.6, 1.6, 1.6), (1.0, 0.75, 1.65), 35, rk2), ((-4.6, 1.2, 0.9), (0.9, 0.7, 0.95), 36, rk),
              ((4.7, 1.3, 1.0), (0.9, 0.7, 1.0), 37, rk)]
    for i, (c, r, seed, mat) in enumerate(masses):
        blob(f"cliff {i}", c, r, mat, seed=seed, rough=0.28, freq=2.0, subdiv=5, flat_bottom=0.0, stretch=0.45)
    blob("falls lip", (0, 1.35, FALLS_TOP - 0.12), (1.0, 0.45, 0.2), rk2, seed=38, rough=0.2, subdiv=4)
    for i, (x, y, r) in enumerate(((-1.45, 0.45, 0.5), (1.5, 0.5, 0.55), (-2.4, 0.3, 0.35), (2.5, 0.35, 0.4))):
        blob(f"pool rock {i}", (x, y, r * 0.45), (r, r * 0.75, r * 0.6), rk2, seed=40 + i, rough=0.25, subdiv=4,
             flat_bottom=0.0)
    # the falling sheet: from the lip it bows out a little, then drops into the foam
    rows, cols = 14, 6
    verts, faces = [], []
    for j in range(rows + 1):
        t = j / rows
        z = FALLS_TOP * (1 - t) ** 1.05
        y = 1.18 - 0.85 * t + 0.12 * math.sin(math.pi * t)
        w = FALLS_W + 0.3 * t
        for i in range(cols + 1):
            u = i / cols
            x = -w + 2 * w * u
            verts.append((x, y - 0.04 * math.sin(math.pi * u), z))
    for j in range(rows):
        for i in range(cols):
            q = j * (cols + 1) + i
            faces.append((q, q + 1, q + cols + 2, q + cols + 1))
    sheet = K.add_mesh("falls sheet", verts, faces, falls_water(), smooth=True)
    sheet.modifiers.new("thickness", "SOLIDIFY").thickness = 0.04
    foam = K.simple((0.88, 0.94, 0.96), 0.6, name="Foam")
    rnd = random.Random(5)
    for i in range(14):
        a = rnd.uniform(-1.2, 1.2)
        sphere(f"foam {i}", (a, 0.32 + rnd.uniform(-0.15, 0.2), 0.04), rnd.uniform(0.16, 0.3), foam, squash=0.45, rings=6,
               segs=10)
    # greenery on the ledges and the cliff top
    green = LEAF_GREEN()
    for i, (x, y, z, r) in enumerate(((-3.4, 1.9, 4.05, 0.7), (-2.0, 2.1, 3.5, 0.45), (3.2, 2.1, 4.25, 0.75),
                                      (2.0, 2.2, 3.6, 0.45), (-4.6, 1.2, 1.75, 0.4), (4.75, 1.3, 1.9, 0.42),
                                      (0.0, 2.5, 3.5, 0.5))):
        leaf_cloud(f"ledge shrub {i}", [((x, y, z), (r, r * 0.7, r * 0.55))], int(700 * r), 0.11, 0.05, green,
                   seed=90 + i, droop=0.35)
    for i, (x, y) in enumerate(((-3.6, 0.3), (-0.9, 0.0), (3.7, 0.35), (1.1, 0.05), (-5.0, 0.6), (5.1, 0.7))):
        grass(f"falls grass {i}", (x, y, 0), 0.2, 28, 0.25, GRASS(), seed=100 + i)
    footprint_poly([(-5.4, 0.55), (-1.25, 0.75), (1.25, 0.75), (5.4, 0.6), (5.4, 3.2), (-5.4, 3.2)])


BANNER_ATTACH = (0.27, 3.08)          # where the cloth hangs from the crossbar: x, z
CLOTH_W, CLOTH_L, CLOTH_TOP = 0.5, 2.2, 2.35


@asset("Banner", 0)
def banner():
    """Cột cờ phướn: stone foot, lacquered pole, gilt finial, a crossbar for the cloth (the cloth is BannerCloth,
    hung and swayed by Unity)."""
    st = K.stone_blocks((0.3, 0.3, 0.28))
    box("banner foot", (0, 0, 0.11), (0.52, 0.52, 0.22), st, bevel=0.02)
    box("banner foot top", (0, 0, 0.25), (0.36, 0.36, 0.06), K.STONE_LIGHT())
    cyl("banner pole", (0, 0), 0.045, 0.27, 3.42, K.LACQUER(), n=10)
    sphere("banner finial", (0, 0, 3.52), 0.085, K.GOLD(), squash=1.5)
    cyl("banner ring", (0, 0), 0.06, 3.0, 3.06, K.GOLD(), n=10)
    box("banner crossbar", (0.26, 0, BANNER_ATTACH[1] + 0.03), (0.5, 0.045, 0.045), K.DARK_WOOD())
    sphere("banner crossbar end", (0.52, 0, BANNER_ATTACH[1] + 0.03), 0.035, K.GOLD())
    footprint_circle(0, 0, 0.26, 8)


@asset("BannerCloth", 0)
def banner_cloth():
    """The hanging cloth of a phướn: crimson with gilt edges, a dark band with gilt glyphs, a swallow-tail end. Its top
    edge is at z = CLOTH_TOP; Unity hangs it from the banner's crossbar and lets it sway."""
    cols, rows = 4, 18
    verts, faces = [], []
    for j in range(rows + 1):
        t = j / rows
        for i in range(cols + 1):
            u = i / cols
            x = -CLOTH_W / 2 + CLOTH_W * u
            z = CLOTH_TOP - CLOTH_L * t
            if j == rows:
                z += 0.22 * (1 - abs(2 * u - 1))       # swallow tail: the middle of the hem is cut up
            y = 0.03 * math.sin(z * 2.4 + u * 1.3) * t
            verts.append((x, y, z))
    for j in range(rows):
        for i in range(cols):
            q = j * (cols + 1) + i
            faces.append((q, q + cols + 1, q + cols + 2, q + 1))
    cloth = K.add_mesh("banner cloth", verts, faces, K.cloth((0.48, 0.035, 0.03), name="BannerCrimson"), smooth=True)
    cloth.modifiers.new("thickness", "SOLIDIFY").thickness = 0.012
    tube("banner rod", [(-CLOTH_W / 2 - 0.03, 0, CLOTH_TOP), (CLOTH_W / 2 + 0.03, 0, CLOTH_TOP)], 0.016, K.DARK_WOOD())
    for sx in (-1, 1):
        x = sx * (CLOTH_W / 2 - 0.012)
        tube(f"banner edge {sx}", [(x, -0.01, CLOTH_TOP - 0.02), (x, -0.01, CLOTH_TOP - CLOTH_L + 0.05)], 0.012, K.GOLD())
    band_top, band_bot = CLOTH_TOP - 0.28, CLOTH_TOP - 1.45
    panel("banner band", (0, -0.02, (band_top + band_bot) / 2), 0.22, band_top - band_bot,
          K.simple((0.03, 0.03, 0.04), 0.5, name="BannerBand"), uv=False)
    for k in range(3):
        z = band_top - 0.2 - k * 0.38
        box(f"banner glyph {k}", (0, -0.035, z), (0.12, 0.01, 0.15), K.GOLD())
        box(f"banner glyph bar {k}", (0, -0.04, z - 0.1), (0.15, 0.01, 0.025), K.GOLD())
    for sx in (-1, 1):
        sphere(f"banner tassel {sx}", (sx * 0.11, -0.01, CLOTH_TOP - CLOTH_L + 0.08), 0.03, K.GOLD(), squash=1.6)


@asset("TruyenTongTran", 0)
def truyen_tong_tran():
    """Truyền tống trận: an octagonal stone dais with two rings of glowing jade, eight runes between them, a glowing
    heart and four short jade-topped posts. Lies flat (the player walks over it)."""
    st = K.stone_blocks((0.3, 0.31, 0.3))
    lathe("array base", [(1.38, 0.0), (1.38, 0.08), (1.3, 0.11), (0.0, 0.11)], st, n=8)
    lathe("array top", [(1.16, 0.11), (1.16, 0.18), (1.1, 0.2), (0.0, 0.2)], K.STONE_LIGHT(), n=32)
    rune = K.emissive((0.06, 0.3, 0.28), (0.3, 1.0, 0.88), 2.2, glow_strength=4.0, name="RuneJade")
    for k, r in enumerate((0.98, 0.58)):
        tube(f"array ring {k}", [(r * math.cos(TAU * i / 40), r * math.sin(TAU * i / 40), 0.2) for i in range(40)],
             0.028, rune, cyclic=True)
    for i in range(8):
        a = TAU * i / 8 + TAU / 16
        box(f"array rune {i}", (0.78 * math.cos(a), 0.78 * math.sin(a), 0.205), (0.16, 0.05, 0.02), rune, yaw=a + math.pi / 2)
        box(f"array rune dot {i}", (0.78 * math.cos(a - TAU / 16), 0.78 * math.sin(a - TAU / 16), 0.205), (0.05, 0.05, 0.02),
            rune)
    lathe("array heart", [(0.24, 0.2), (0.2, 0.24), (0.0, 0.25)], rune, n=8)
    for i in range(4):
        a = TAU * i / 4 + TAU / 8
        x, y = 1.26 * math.cos(a), 1.26 * math.sin(a)
        cyl(f"array post {i}", (x, y), 0.08, 0.08, 0.36, st, n=8)
        sphere(f"array post jade {i}", (x, y, 0.42), 0.07, rune, squash=1.3)
    night_light((0, 0, 0.35), (0.35, 0.95, 0.88), 1.1, 2.6)


@asset("BambooGrove", 0)
def bamboo_grove():
    """Rừng trúc: three clumps of bamboo for the back hill."""
    bamboo_clump("grove a", -0.95, 0.25, 9, 3.0, 4.2, seed=21)
    bamboo_clump("grove b", 0.9, 0.45, 7, 2.6, 3.6, seed=22)
    bamboo_clump("grove c", 0.05, -0.45, 6, 2.2, 3.0, seed=23)


# ---------------------------------------------------------------- điểm hái (sprite động trong Unity, không ghép vào nền)

def spirit_blade(name, base, angle, length, width, mat, rise=0.9, droop=0.75, n=8):
    """Lá linh thảo: phiến lá hình mũi mác gấp chữ V theo gân giữa, vươn lên rồi rủ xuống."""
    ca, sa = math.cos(angle), math.sin(angle)
    bx, by, bz = base
    verts, faces = [], []
    for k in range(n + 1):
        t = k / n
        r = length * t
        z = bz + length * (rise * t - droop * t * t)
        w = width * math.sin(math.pi * min(1.0, t * 1.08)) * (1.0 - 0.25 * t)
        cx, cy = bx + ca * r, by + sa * r
        px, py = -sa * w / 2, ca * w / 2
        verts += [(cx + px, cy + py, z - w * 0.22), (cx, cy, z), (cx - px, cy - py, z - w * 0.22)]
    for k in range(n):
        a = 3 * k
        faces += [(a, a + 3, a + 4, a + 1), (a + 1, a + 4, a + 5, a + 2)]
    return K.add_mesh(name, verts, faces, mat, smooth=True)


def crystal(name, base, axis, length, radius, mat, sides=6):
    """Tinh thể lục giác đầu nhọn mọc từ <base> theo hướng <axis>."""
    ax = Vector(axis).normalized()
    side = ax.orthogonal().normalized()
    up = ax.cross(side).normalized()
    b = Vector(base)
    rings = [(radius, 0.0), (radius * 0.92, length * 0.72), (0.0, length)]
    verts, faces = [], []
    for r, h in rings[:2]:
        for i in range(sides):
            a = TAU * i / sides
            verts.append(tuple(b + ax * h + (side * math.cos(a) + up * math.sin(a)) * r))
    verts.append(tuple(b + ax * length))
    tip = len(verts) - 1
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, sides + j, sides + i))
        faces.append((sides + i, sides + j, tip))
    faces.append(tuple(range(sides - 1, -1, -1)))
    return K.add_mesh(name, verts, faces, mat)


@asset("LinhThao", 0)
def linh_thao():
    """Bụi linh thảo: khóm lá ngọc bích mọc giữa cỏ, ba nụ linh quang trên cuống mảnh."""
    grass("tuft", (0, 0, 0), 0.3, 90, 0.22, GRASS(), seed=31)
    leaf = K.leaves((0.02, 0.2, 0.15), (0.12, 0.46, 0.33), 0.4, scale=14.0, name="SpiritLeaf")
    rnd = random.Random(41)
    # ba vòng lá: vòng ngoài xoè rộng, vòng trong dựng đứng, để khóm lá tròn đầy nhìn từ trên xuống
    for ring, (count, length, width, rise, droop, z) in enumerate(((13, (0.36, 0.48), (0.12, 0.16), (0.9, 1.2), (0.75, 0.95), 0.02),
                                                                  (9, (0.3, 0.4), (0.11, 0.14), (1.5, 1.9), (1.0, 1.3), 0.04),
                                                                  (6, (0.22, 0.3), (0.09, 0.11), (2.4, 2.9), (1.4, 1.8), 0.06))):
        for i in range(count):
            a = (i + 0.5 * ring) / count * TAU + rnd.uniform(-0.2, 0.2)
            spirit_blade(f"leaf {ring}.{i}", (0.0, 0.0, z), a, rnd.uniform(*length), rnd.uniform(*width), leaf,
                         rise=rnd.uniform(*rise), droop=rnd.uniform(*droop))
    stem = K.simple((0.12, 0.3, 0.2), 0.6, name="SpiritStem")
    bud = K.emissive((0.25, 0.85, 0.72), (0.2, 0.9, 0.7), 0.9, rough=0.35, name="SpiritBud")
    for i, (x, y, h) in enumerate(((-0.12, 0.04, 0.6), (0.13, -0.03, 0.52), (0.02, 0.1, 0.7), (0.06, -0.08, 0.44))):
        tube(f"stem {i}", [(x * 0.2, y * 0.2, 0.08), (x * 0.6, y * 0.6, h * 0.55), (x, y, h)], 0.011, stem)
        sphere(f"bud {i}", (x, y, h + 0.05), 0.05, bud, squash=1.4)
        for k in range(4):
            a = k / 4 * TAU + i
            spirit_blade(f"sepal {i}.{k}", (x, y, h), a, 0.075, 0.045, leaf, rise=1.7, droop=0.7, n=4)
    footprint_circle(0, 0, 0.3)


def linh_thach_rock():
    rk = K.rock((0.19, 0.2, 0.19), moss=(0.05, 0.13, 0.03), moss_amount=0.35, scale=3.0)
    blob("rock", (0.0, 0.05, 0.2), (0.48, 0.34, 0.28), rk, seed=11, rough=0.22, freq=1.3, subdiv=4, flat_bottom=0.0)
    blob("rock small", (0.4, -0.14, 0.09), (0.17, 0.14, 0.11), rk, seed=12, rough=0.25, flat_bottom=0.0)
    blob("pebble", (-0.45, -0.2, 0.04), (0.08, 0.07, 0.05), rk, seed=13, subdiv=3, flat_bottom=0.0)
    for i, (x, y) in enumerate(((-0.42, 0.05), (0.2, -0.32), (0.55, 0.1))):
        grass(f"tuft {i}", (x, y, 0), 0.12, 24, 0.18, GRASS(), seed=50 + i)
    footprint_circle(0, 0, 0.45)


# (gốc, hướng, dài, bán kính) của các tinh thể: mọc từ mặt đá, chĩa lên và ra phía trước
LINH_THACH_CRYSTALS = [
    ((-0.12, -0.12, 0.3), (-0.35, -0.45, 1.0), 0.52, 0.085),
    ((0.08, -0.16, 0.28), (0.25, -0.5, 1.0), 0.44, 0.075),
    ((-0.02, 0.02, 0.42), (0.05, -0.15, 1.0), 0.36, 0.07),
    ((0.3, -0.2, 0.16), (0.8, -0.6, 0.7), 0.3, 0.06),
    ((-0.3, -0.18, 0.18), (-0.9, -0.5, 0.6), 0.26, 0.055),
]


@asset("LinhThach", 0)
def linh_thach():
    """Mạch linh thạch: tảng đá rêu, chùm tinh thể ngọc lục giác phát sáng nhẹ."""
    linh_thach_rock()
    gem = K.emissive((0.08, 0.6, 0.5), (0.15, 0.85, 0.65), 0.35, rough=0.1, name="LinhThachCrystal")
    for i, (base, axis, length, radius) in enumerate(LINH_THACH_CRYSTALS):
        crystal(f"crystal {i}", base, axis, length, radius, gem)


@asset("LinhThachCan", 0)
def linh_thach_can():
    """Mạch linh thạch đã đào: cùng tảng đá, chỉ còn chân tinh thể gãy, không sáng."""
    linh_thach_rock()
    stub = K.simple((0.3, 0.42, 0.38), 0.35, name="LinhThachStub")
    for i, (base, axis, length, radius) in enumerate(LINH_THACH_CRYSTALS):
        crystal(f"stub {i}", base, axis, min(length * 0.22, 0.07), radius * 0.9, stub)


# ---------------------------------------------------------------- CLI

def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out_root = args[0] if args else "."
    which = args[1] if len(args) > 1 else "all"
    final = "final" in args[2:]
    if which == "list":
        print("ASSETS", " ".join(ASSETS))
        return
    names = list(ASSETS) if which == "all" else which.split(",")
    for name in names:
        fn, designed_for = ASSETS[name]
        K.begin(final)
        fn()
        extra = {"designedFor": designed_for, "name": name}
        if name == "WallV":
            extra["lift"] = round(WALL_H * K.COS_E, 4)     # the coping is drawn this far above the wall's ground line
        if name == "Bridge":
            # the deck the player walks on: Unity lifts walkers by bridge_z over this span (BridgeArch)
            extra["deck"] = {"length": BRIDGE_L, "width": BRIDGE_W, "rise": BRIDGE_RISE}
        if name == "BridgeRail":
            extra["attach"] = {"to": "Bridge", "offset": [0.0, round(-(BRIDGE_W / 2 - 0.03) * K.SIN_E, 4)]}
        K.finish(name, os.path.join(out_root, name), extra, TILES.get(name))


if __name__ == "__main__":
    main()
