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
from sect_kit import (TAU, blob, box, cyl, flower, footprint_circle, footprint_poly, footprint_rect,  # noqa: E402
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

def podium(p, W, D, h, stairs=None, stairs_n=3, rim=True):
    """Stone platform W x D, top at z = h, with optional front stairs `stairs` wide."""
    box(p + " podium", (0, 0, h / 2), (W, D, h), K.stone_blocks())
    if rim:
        box(p + " podium rim", (0, 0, h - 0.035), (W + 0.08, D + 0.08, 0.07), K.STONE_LIGHT())
    box(p + " floor", (0, 0, h + 0.005), (W - 0.04, D - 0.04, 0.02), K.paving())
    if stairs:
        steps(p + " stairs", (0, -D / 2, h), stairs, 0.17, h, stairs_n, K.STONE_LIGHT())
        for sx in (-1, 1):
            box(f"{p} stair cheek {sx}", (sx * (stairs / 2 + 0.07), -D / 2 - stairs_n * 0.085, h / 2 - 0.02),
                (0.14, stairs_n * 0.17, h - 0.04), K.STONE())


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
    podium("house", W + 0.7, D + 0.6, ph, stairs=1.1)
    zt = hall("house", W, D, ph, 1.5, ["wall", "window", "door", "window", "wall"])
    top = roof("house", W, D, zt, 1.0, K.ROOF_BLUE, over=0.55)
    ridge_pearl("house", 0, 0, top + 0.05)
    footprint_rect(0, 0, (W + 0.7) / 2, (D + 0.6) / 2)


@asset("Library", 0)
def library():
    """Tàng Kinh Các: two storeys, lit reading windows, a gabled porch over the door."""
    W, D, ph = 7.0, 3.0, 0.4
    podium("lib", W + 0.8, D + 0.8, ph, stairs=1.4)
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
    # back and sides block; the open front is walkable up to the floor edge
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


@asset("ArtifactPavilion", 0)
def artifact_pavilion():
    """Vạn Khí Các: teal-roofed treasure pavilion, glowing display cases on both floors."""
    W, D, ph = 7.2, 3.2, 0.45
    podium("vk", W + 0.8, D + 0.8, ph, stairs=1.8, stairs_n=3)
    teal_glow = (0.25, 0.95, 0.85)
    zt = hall("vk", W, D, ph, 1.75, ["tallwindow", "tallwindow", "open", "open", "open", "tallwindow", "tallwindow"],
              sides="window")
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


TILES = {"WallH": ("x", -1.0, 1.0), "WallV": ("y", 1.0, 2.0)}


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
