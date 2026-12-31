"""Soát đi lại của thế giới mở trên ảnh nền đã render, gọi từ the_gioi.py (mode soat):

    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- soat <thư mục ra của all>

Tìm năm loại chỗ, ghi vào <thư mục>/_soat/: bao_cao.md (bảng theo loại, mỗi cụm một dòng: vùng, toạ độ, diện tích, lý do),
ảnh soi từng cụm lớn (<loại>_<số>.png: ảnh màu, chấm ở chân từng ô) và toan_canh.png.

  che       tới được mà ảnh nền vẽ đè lên thân nhân vật; lý do là thứ che: đất (bờ dốc) hay vật (tên vật). Vật che có
            số hiệu (nhà, cây) thì mờ đi nên không tính.
  cột ẩn    cụm ô bị chặn rất nhỏ nằm giữa chỗ tới được, không do vật thấy được (VISIBLE): thành một vòng va chạm
            nhỏ, nhân vật vấp mà không thấy gì.
  đường chặn ô nhìn như đi được (đường, đường lát, sân, bậc, cầu, bệ, đài trận) mà bị chặn không do vật thấy được.
  khe hẹp   tới được trên lưới đi lại nhưng chân nhân vật (hộp 0,42 x 0,3 m) không lọt tới.
  bị tách   đi được, sát chỗ tới được mà không tới được (lưới tách rời ở đâu đó).
"""
import collections
import math
import os

import bpy
import numpy as np
from mathutils import Vector

import quy_hoach as Q
import the_gioi_dat as D
import the_gioi_layout as W

FEET = (0.42, 0.3)        # hộp chân nhân vật (TongMonSetup: BoxCollider2D), m
BODY_X = (-0.2, 0.0, 0.2)
BODY_Z = (0.5, 0.7, 0.9, 1.1, 1.3, 1.5)
COVER_HITS = 4            # như the_gioi.COVER_HITS
SPECK = 16                # cụm chặn từ chừng này ô trở xuống (1 m²) nằm lọt giữa chỗ tới được là cột ẩn
PPU = 64
DEPTH_HALF = D.DEPTH_HALF
SHOTS = 14                # số ảnh soi mỗi loại (cụm lớn nhất)
# luật chặn có vật thấy được ("hụt chân": mép đài, mép bệ cao hơn nửa mét)
VISIBLE = ("chân vật", "chặn khai báo", "đá", "nước", "dung nham", "lan can", "khối đặc", "hụt chân")

COLORS = {"tới": (0.15, 0.95, 0.2), "chặn": (0.95, 0.12, 0.1), "che": (1.0, 0.1, 1.0), "cột ẩn": (1.0, 0.9, 0.0),
          "đường chặn": (0.0, 0.95, 1.0), "khe hẹp": (1.0, 0.55, 0.0), "bị tách": (0.25, 0.35, 1.0)}


# ------------------------------------------------------------------ lưới

def shift(a, dj, di, fill=False):
    """a dời đi (dj, di): out[j, i] = a[j - dj, i - di]."""
    out = np.full(a.shape, fill, a.dtype)
    ny, nx = a.shape
    out[max(dj, 0):ny + min(dj, 0), max(di, 0):nx + min(di, 0)] = \
        a[max(-dj, 0):ny + min(-dj, 0), max(-di, 0):nx + min(-di, 0)]
    return out


def dilate(a, r):
    out = a.copy()
    for _ in range(r):
        out = out | shift(out, 1, 0) | shift(out, -1, 0) | shift(out, 0, 1) | shift(out, 0, -1)
    return out


def components(mask, cap=None):
    """Các cụm 8 hướng của mask: danh sách mảng chỉ số phẳng. cap: cụm lớn hơn thì bỏ (trả về None ở chỗ đó)."""
    ny, nx = mask.shape
    m = mask.ravel().copy()
    out = []
    for start in np.flatnonzero(m):
        if not m[start]:
            continue
        m[start] = False
        q = collections.deque([start])
        got = [start]
        big = False
        while q:
            k = q.popleft()
            j, i = divmod(k, nx)
            for dj in (-1, 0, 1):
                for di in (-1, 0, 1):
                    jj, ii = j + dj, i + di
                    if (dj or di) and 0 <= jj < ny and 0 <= ii < nx:
                        kk = jj * nx + ii
                        if m[kk]:
                            m[kk] = False
                            q.append(kk)
                            got.append(kk)
            if cap and len(got) > cap:
                big = True
        out.append(None if big else np.array(got))
    return out


def region_of(x, y):
    for r in W.built():
        if W.inside(r["poly"], x, y):
            return r["id"]
    return "-"


# ------------------------------------------------------------------ ảnh nền

class Tiles:
    """Đọc ô nền đã render (A_ màu, D_ độ sâu, O_ số hiệu) theo toạ độ màn hình, giữ vài ô vừa đọc."""

    def __init__(self, root):
        self.root = root
        self.where = {}
        for r in W.built():
            tdir = os.path.join(root, r["id"], "Tiles")
            if os.path.isdir(tdir):
                for f in os.listdir(tdir):
                    self.where[f] = os.path.join(tdir, f)
        self.cache = collections.OrderedDict()

    def layer(self, kind, row, col):
        name = f"{kind}_{row}_{col}." + ("jpg" if kind == "A" else "png")
        if name not in self.cache:
            p = self.where.get(name)
            if p is None:
                self.cache[name] = None
            else:
                im = bpy.data.images.load(p)
                if kind != "A":
                    im.colorspace_settings.name = "Non-Color"
                w, h = im.size
                px = np.empty(w * h * 4, np.float32)
                im.pixels.foreach_get(px)
                bpy.data.images.remove(im)
                px = px.reshape(h, w, 4)
                self.cache[name] = px[..., :3].copy() if kind == "A" else px[..., 0].copy()
            if len(self.cache) > 24:
                self.cache.popitem(last=False)
        return self.cache[name]

    def sample(self, kind, u, v):
        """Giá trị lớp kind tại các điểm màn hình (u, v) (mảng); None ở chỗ không có ô."""
        u, v = np.asarray(u, float), np.asarray(v, float)
        row = np.floor((v - W.GRID_V0) / W.TILE).astype(int)
        col = np.floor((u - W.GRID_U0) / W.TILE).astype(int)
        out = np.full(u.shape + ((3,) if kind == "A" else ()), np.nan, np.float32)
        key = row * 100000 + col
        for k in np.unique(key):
            sel = key == k
            r_, c_ = int(row[sel][0]), int(col[sel][0])
            t = self.layer(kind, r_, c_)
            if t is None:
                continue
            px = np.clip(((u[sel] - (W.GRID_U0 + c_ * W.TILE)) * PPU).astype(int), 0, t.shape[1] - 1)
            py = np.clip(((v[sel] - (W.GRID_V0 + r_ * W.TILE)) * PPU).astype(int), 0, t.shape[0] - 1)
            out[sel] = t[py, px]
        return out


# ------------------------------------------------------------------ vật gần một điểm (để gọi tên thứ che)

class Things:
    def __init__(self):
        self.grid = collections.defaultdict(list)
        for ob in bpy.data.objects:
            if ob.type == "EMPTY" and ob.instance_type == "COLLECTION":
                x, y = ob.matrix_world.translation.xy
                name = ob.name.split(" (")[0]
            elif ob.type == "MESH" and ob.data and len(ob.data.vertices) and ob.parent is None:
                bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
                x, y = sum(c.x for c in bb) / 8, sum(c.y for c in bb) / 8
                if max(c.x for c in bb) - min(c.x for c in bb) > 40:     # mặt đất, mặt nước
                    continue
                name = ob.name.split(".")[0]
            else:
                continue
            self.grid[(int(x // 2), int(y // 2))].append((x, y, name))
        self.ramps = [(r[0], "bậc") for r in D.RAMPS] + [(p, "bệ, đài") for p, _ in D.FLOORS]

    def near(self, x, y):
        for poly, name in self.ramps:
            if W.inside(poly, x, y):
                return name
        best = (2.5, "vật không tên")
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                for ox, oy, name in self.grid.get((int(x // 2) + dx, int(y // 2) + dy), ()):
                    d = math.hypot(ox - x, oy - y)
                    if d < best[0]:
                        best = (d, name)
        return best[1]


# ------------------------------------------------------------------ soát

def run(root, H, walk, reach, spawn):
    g, gq = D.G["data"], D.G["dq"]
    Ht, why, floor = D.G["Ht"], D.G["why"], D.G["floor"]
    cell = g.cell
    out_dir = os.path.join(root, "_soat")
    os.makedirs(out_dir, exist_ok=True)
    tiles = Tiles(root)
    issues = {}      # loại -> mặt nạ
    causes = {}      # loại -> mảng lý do theo ô (chuỗi) hoặc hàm

    # 1. che
    js, is_ = np.nonzero(reach)
    x, y, h = gq.cx[is_], gq.cy[js], H[js, is_]
    hits = np.zeros(len(js), int)
    terr = np.zeros(len(js), int)
    who = np.zeros((len(js), 2))      # điểm che đầu tiên thuộc vật (x, y)
    has = np.zeros(len(js), bool)
    for dx in BODY_X:
        for zz in BODY_Z:
            u = x + dx
            v = D.SIN_E * y + D.COS_E * (h + zz)
            dc = D.COS_E * y - D.SIN_E * (h + zz) - 0.18
            enc = tiles.sample("D", u, v)
            oid = np.round(np.nan_to_num(tiles.sample("O", u, v)) * 65535.0)
            db = enc * 2.0 * DEPTH_HALF - DEPTH_HALF
            hit = (db < dc - 0.1) & (enc < 0.9999) & (oid == 0) & ~np.isnan(enc)
            # điểm che trên mặt bằng: y = S v + C d, z = C v − S d
            cy_ = D.SIN_E * v + D.COS_E * db
            cz = D.COS_E * v - D.SIN_E * db
            ci = np.clip(((u - g.x0) / cell).astype(int), 0, g.nx - 1)
            cj = np.clip(((np.nan_to_num(cy_) - g.y0) / cell).astype(int), 0, g.ny - 1)
            ground = np.abs(cz - Ht[cj, ci]) < 0.3
            hits += hit
            terr += hit & ground
            obj = hit & ~ground & ~has
            who[obj] = np.stack([u[obj], cy_[obj]], -1)
            has |= obj
    cov = hits >= COVER_HITS
    issues["che"] = np.zeros(walk.shape, bool)
    issues["che"][js[cov], is_[cov]] = True
    things = Things()
    che_why = {}
    for k in np.flatnonzero(cov):
        che_why[(js[k], is_[k])] = "đất (bờ dốc)" if terr[k] * 2 >= hits[k] or not has[k] else \
            things.near(*who[k])
    causes["che"] = lambda cells: _vote([che_why.get(c, "?") for c in cells])
    print(f"[soát] che: {cov.sum() * cell * cell:.0f} m²", flush=True)

    # lý do chặn theo ô
    def block_why(cells):
        names = []
        for j, i in cells:
            names.append(next((n for n, m in why.items() if m[j, i]), "?"))
        return _vote(names)

    # 2. cột ẩn: cụm chặn nhỏ lọt giữa chỗ tới được
    blocked = ~walk
    near_reach = dilate(reach, 2)
    cand = blocked & near_reach & ~dilate(~near_reach, 1)
    speck = np.zeros(walk.shape, bool)
    nx = walk.shape[1]
    # chỉ lấy cụm không chạm phần chặn lớn: cụm của blocked (cap SPECK) mà mọi ô kề đều tới được hoặc trong cụm
    rim = np.zeros(walk.shape, bool)        # mép đài thấp dần theo sườn: phần dưới nửa mét nối liền chỗ hụt chân
    for comp in components(cand & _small_blocks(blocked), cap=SPECK):
        if comp is None:
            continue
        cj, ci = np.divmod(comp, nx)
        ring = dilate(_mask(walk.shape, cj, ci), 1)
        ring[cj, ci] = False
        if reach[ring].all():
            speck[cj, ci] = True
            if why["hụt chân"][cj, ci].any():
                rim[cj, ci] = why["mép bệ"][cj, ci]
    seen = rim
    for n in VISIBLE:
        seen |= why[n]
    issues["cột ẩn"] = speck & ~seen
    causes["cột ẩn"] = block_why

    # 3. đường chặn: ô nhìn như đi được mà bị chặn
    look = D.looks_walkable()
    bad = look & blocked & ~why["ngoài vùng mở"] & dilate(reach, 12)
    issues["đường chặn"] = bad & ~seen
    causes["đường chặn"] = block_why

    # 4. khe hẹp: chân nhân vật (hộp 2 x 2 ô) không lọt tới
    fit = walk & shift(walk, 0, -1) & shift(walk, -1, 0) & shift(walk, -1, -1)
    body = D.reach_from(fit, *spawn)
    for tx, ty in D.TELEPORTS:
        if not D.taken(g, body, tx, ty):
            try:
                body |= D.reach_from(fit, tx, ty)
            except SystemExit:
                pass
    got = body | shift(body, 0, 1) | shift(body, 1, 0) | shift(body, 1, 1)
    narrow = reach & ~got
    # bỏ khe sát tường rộng một ô (chân không chạm tới cũng không sao); giữ phần có bề rộng thật
    keep = np.zeros(walk.shape, bool)
    for comp in components(narrow):
        if comp is not None and len(comp) * cell * cell >= 0.75:
            cj, ci = np.divmod(comp, nx)
            keep[cj, ci] = True
    issues["khe hẹp"] = keep

    def narrow_why(cells):
        ring = dilate(_mask(walk.shape, *np.array(cells).T), 2) & blocked
        rj, ri = np.nonzero(ring)
        return "khe chặn bởi " + block_why(list(zip(rj, ri)))
    causes["khe hẹp"] = narrow_why
    for name, px, py in D.PLACES:
        if D.taken(g, ~dilate(got, 4), px, py):
            print(f"[soát] {name} ({px}, {py}): chân nhân vật KHÔNG tới được", flush=True)

    # 5. bị tách
    apart = walk & ~reach & dilate(reach, 6)
    keep = np.zeros(walk.shape, bool)
    for comp in components(apart):
        if comp is not None and len(comp) * cell * cell >= 1.0:
            cj, ci = np.divmod(comp, nx)
            keep[cj, ci] = True
    issues["bị tách"] = keep

    def apart_why(cells):
        ring = dilate(_mask(walk.shape, *np.array(cells).T), 3) & blocked & dilate(reach, 3)
        rj, ri = np.nonzero(ring)
        return "ngăn bởi " + block_why(list(zip(rj, ri)))
    causes["bị tách"] = apart_why

    # báo cáo
    lines = ["# Soát đi lại thế giới mở", "",
             "Mỗi dòng một cụm (các ô cùng loại cách nhau dưới 1 m). Toạ độ là tâm cụm (x đông, y bắc, m).", ""]
    total = {}
    for kind, mask in issues.items():
        clusters = []
        grouped = dilate(mask, 4) & dilate(mask, 4)
        for comp in components(grouped):
            cj, ci = np.divmod(comp, nx)
            sel = mask[cj, ci]
            cj, ci = cj[sel], ci[sel]
            if not len(cj):
                continue
            cells = list(zip(cj.tolist(), ci.tolist()))
            area = len(cells) * cell * cell
            cx, cy = float(gq.cx[ci].mean()), float(gq.cy[cj].mean())
            clusters.append((area, cx, cy, cells))
        clusters.sort(key=lambda c: -c[0])
        total[kind] = (len(clusters), sum(c[0] for c in clusters))
        lines += [f"## {kind}: {len(clusters)} cụm, {total[kind][1]:.1f} m²", "",
                  "| # | vùng | x | y | m² | lý do | ảnh |", "|---|---|---|---|---|---|---|"]
        for n, (area, cx, cy, cells) in enumerate(clusters):
            shot = ""
            if n < SHOTS:
                shot = f"{_slug(kind)}_{n}.png"
                picture(os.path.join(out_dir, shot), tiles, H, walk, reach, issues, kind, cells, cx, cy)
            lines.append(f"| {n} | {region_of(cx, cy)} | {cx:.1f} | {cy:.1f} | {area:.2f} | {causes.get(kind, lambda c: '')(cells)} "
                         f"| {shot} |")
        lines.append("")
        print(f"[soát] {kind}: {total[kind][0]} cụm, {total[kind][1]:.1f} m²", flush=True)
    with open(os.path.join(out_dir, "bao_cao.md"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines))
    overview(os.path.join(out_dir, "toan_canh.png"), walk, reach, issues)


def _small_blocks(blocked):
    """Ô chặn mà quanh 9 x 9 ô có không quá SPECK ô chặn: ứng viên cột ẩn (lọc nhanh trước khi gom cụm)."""
    n = np.zeros(blocked.shape, int)
    for dj in range(-4, 5):
        for di in range(-4, 5):
            n += shift(blocked, dj, di)
    return n <= SPECK


def _mask(shape, js, is_):
    m = np.zeros(shape, bool)
    m[js, is_] = True
    return m


def _vote(names):
    c = collections.Counter(names)
    return ", ".join(f"{n} {k * 100 // max(1, len(names))}%" for n, k in c.most_common(3))


def _slug(s):
    return {"che": "che", "cột ẩn": "cot_an", "đường chặn": "duong_chan", "khe hẹp": "khe_hep",
            "bị tách": "bi_tach"}[s]


def picture(path, tiles, H, walk, reach, issues, kind, cells, cx, cy, half=7.0, ppu=36):
    """Ảnh màu quanh cụm, chấm ở chân từng ô (mỗi 0,5 m) theo loại; khung 2·half m mặt bằng."""
    g, gq = D.G["data"], D.G["dq"]
    x0, x1, y0, y1 = cx - half, cx + half, cy - half * 0.7, cy + half * 0.7
    j0, j1 = int((y0 - g.y0) / g.cell), int((y1 - g.y0) / g.cell)
    i0, i1 = int((x0 - g.x0) / g.cell), int((x1 - g.x0) / g.cell)
    hs = H[max(j0, 0):j1, max(i0, 0):i1]
    v0 = D.SIN_E * y0 + D.COS_E * float(hs.min()) - 1.0
    v1 = D.SIN_E * y1 + D.COS_E * float(hs.max()) + 2.0
    w, h = int((x1 - x0) * ppu), int((v1 - v0) * ppu)
    uu = x0 + (np.arange(w) + 0.5) / ppu
    vv = v0 + (np.arange(h) + 0.5) / ppu
    U, V = np.meshgrid(uu, vv)
    img = np.nan_to_num(tiles.sample("A", U.ravel(), V.ravel())).reshape(h, w, 3)
    img = img * 0.8
    mine = issues[kind]
    for j in range(max(j0, 0), min(j1, g.ny)):
        for i in range(max(i0, 0), min(i1, g.nx), 2):
            if mine[j, i]:
                col = COLORS[kind]
            elif any(m[j, i] for k, m in issues.items() if k != kind):
                col = next(COLORS[k] for k, m in issues.items() if k != kind and m[j, i])
            elif reach[j, i]:
                col = COLORS["tới"]
            elif not walk[j, i]:
                col = COLORS["chặn"]
            else:
                col = COLORS["bị tách"]
            u = gq.cx[i]
            v = D.SIN_E * gq.cy[j] + D.COS_E * H[j, i]
            pi, pj = int((u - x0) * ppu), int((v - v0) * ppu)
            r = 1 if mine[j, i] else 0
            if r <= pi < w - r and r <= pj < h - r:
                img[pj - r:pj + r + 1, pi - r:pi + r + 1] = col
    save(path, img)


def overview(path, walk, reach, issues, k=2):
    img = np.where(reach[..., None], 0.55, np.where(walk[..., None], 0.3, 0.12)) * np.ones(3)
    for kind, m in issues.items():
        img[dilate(m, 2)] = COLORS[kind]
    save(path, img[::k, ::k].copy())


def save(path, rgb):
    h, w = rgb.shape[:2]
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = np.clip(rgb, 0, 1)
    im = bpy.data.images.new(os.path.basename(path), w, h)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()
    bpy.data.images.remove(im)
