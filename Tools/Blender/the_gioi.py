"""Thế giới mở: dựng cảnh các vùng đã dựng và xuất cho Unity theo từng vùng (KE_HOACH_THE_GIOI.md, mục 5.4).

    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- data <out_dir>
    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- preview <out_dir> [ppu] [samples]
    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- tiles <vùng[,vùng]> <out_dir> [samples] [A,D,O,B,L,M] [--only=-1_-2,...]
    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- cover <vùng> <thư mục vùng>
    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- soat <out_dir>     (soát che, chặn: the_gioi_soat.py)
    blender -b --factory-startup -P Tools/Blender/the_gioi.py -- all <out_dir> [samples] [--tiep]

--tiep (với all hoặc tiles): bỏ qua ô, lớp đã có tệp trong out_dir, để render tiếp sau khi dừng giữa chừng. Chỉ dùng
khi cảnh chưa sửa gì từ lần render trước (số hiệu vật che, cây cỏ phải giống hệt).

Bảng vùng nằm trong the_gioi_layout.py; đất, cây cỏ, kết giới, đi lại trong the_gioi_dat.py; công trình của từng vùng
trong tệp bố cục của vùng (vung_<mã>.py). Phép chiếu, ô nền và định dạng ảnh giống hệt tông
môn (tong_mon.py, dùng lại các hàm render của nó), trừ độ sâu: ảnh D_ của thế giới ghi d trong −256..256.

data: kiểm tra đi lại (in "tới <chỗ>: được"), xuất _walk.png, lưới độ cao, độ rọi, va chạm, danh sách ô nền của từng
vùng. Ô nền không khai báo tay: ô nào camera thấy được từ một chỗ đi tới được thì phải có; vùng giữ ô là vùng có nhiều
mặt đất trong ô nhất. Thêm, bớt công trình có thể làm đổi danh sách ô: xem dòng "ô nền" trong log.

preview: ảnh góc nhìn trong game của cả phần ô nền mỗi vùng (ppu mặc định 8), để duyệt trước khi render ô thật.

map: TheGioi_Map.jpg, ảnh chân thật nhìn thẳng từ trên xuống của cả thế giới (MAP_PPM px/m, khung như mục map của
TheGioi.json); phần tông môn dán từ Assets/Art/TongMon/TongMon_Map.jpg. Chỉ để xem: từ 24/12/2026 bản đồ phím M của game
là tranh pixel TheGioi_Map.png, vẽ bằng ban_do_pixel.py.

Thư mục ra (chép nguyên vào Assets/Art/TheGioi, trừ _walk.png, _shade.exr và ảnh xem trước):
    TheGioi.json                 danh sách vùng (mã, tên, lõi mặt bằng dạng đa giác), chỗ xuất hiện, cổng chuyển
                                 cảnh (quy_hoach.PORTALS), khung bản đồ, truyền tống trận (mã ghi vào tệp lưu: không
                                 đổi thứ tự dựng trận trong một vùng), tên vùng và địa danh cho bản đồ
    TheGioi_Map.jpg              ảnh chân thật nhìn từ trên xuống (chế độ map), không dùng trong game
    _walk.png                    ảnh kiểm tra đi lại (xám tới được, đỏ chặn, xanh không tới được, cam kết giới)
    <vùng>/<vùng>.json           ô nền, lưới độ cao, lõi, vùng màn hình, bản đồ che, va chạm của riêng vùng
    <vùng>/<vùng>_Bank.bytes     lưới bờ bậc (step_banks), cùng lưới độ cao, một byte mỗi ô; chỉ các vùng trong
                                 quy_hoach.STEP_REGIONS
    <vùng>/<vùng>_Fly.bytes      lưới ngự kiếm (the_gioi_bay.py), cùng lưới độ cao, hai lớp byte: vật cản cao chừng
                                 nào, mặt nước cao chừng nào
    <vùng>/<vùng>_Height.bytes   độ cao đi được (int16 xăng-ti-mét), lưới phủ lõi vùng rộng thêm MARGIN mỗi bên
    <vùng>/<vùng>_Shade.bytes    độ rọi nắng 0..255
    <vùng>/<vùng>_Cover.bytes    số hiệu và độ sâu thô (gzip) để biết vật nào che nhân vật
    <vùng>/Tiles/A_|D_|O_|B_|L_|M_<hàng>_<cột>   ô nền như tông môn

Mọi chế độ đều dựng lại cả cảnh (vài phút) vì danh sách ô nền và số hiệu vật che phụ thuộc cả thế giới.
"""
import gzip
import importlib
import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402

import canh_dinh  # noqa: E402
import sect_kit as K  # noqa: E402
import the_gioi_anh as P  # noqa: E402
import the_gioi_bay as B  # noqa: E402
import the_gioi_dat as D  # noqa: E402
import the_gioi_layout as W  # noqa: E402
import tong_mon as TM  # noqa: E402   (chỉ dùng các hàm render, ghi ảnh, dò biên; không dựng tông môn)

PPU = TM.PPU_TILES
COVER_PPU = TM.COVER_PPU
MARGIN = 2.0          # lưới độ cao của vùng phủ rộng hơn lõi chừng này (m) để nội suy ở ranh giới không bị cụt
LAYERS = "A,D,O,B,L,M"
# điểm soát trên thân nhân vật: ba cột ngang thân (m lệch khỏi tâm), sáu độ cao từ trên gối tới đầu (m trên chân);
# ảnh nền vẽ đè lên từ COVER_HITS điểm trở lên thì tô tím trong _walk.png (cỏ, bờ ruộng che chân thì không sao)
BODY_X = (-0.2, 0.0, 0.2)
BODY_Z = (0.5, 0.7, 0.9, 1.1, 1.3, 1.5)
COVER_HITS = 4
FEET_BIAS = 0.18             # TongMonView.FeetBias: hình nhân vật nhích về phía camera chừng này (m)

STATE = {}


def layouts():
    """Các tệp bố cục của vùng đã dựng, theo thứ tự trong bảng vùng."""
    return [importlib.import_module(r["layout"]) for r in W.built()]


def spawn():
    return next(m.SPAWN for m in layouts() if hasattr(m, "SPAWN"))


def build(with_grass=True):
    K.begin(False)
    D.prepare()
    for layout in layouts():
        layout.build(D)
        D.PLACES.extend(getattr(layout, "PLACES", []))
    D.roads()
    D.water_walls()
    D.nature()
    canh_dinh.build(D)
    H, walk, free, lim = D.walk()
    # loang từ chỗ xuất hiện và từ mọi truyền tống trận (đi bộ không tới thì vẫn tới bằng truyền tống)
    reach = D.reach_from(walk, *spawn())
    for x, y in D.TELEPORTS:
        if not D.taken(D.G["data"], reach, x, y):
            try:
                reach |= D.reach_from(walk, x, y)
            except SystemExit as e:
                print(f"[the_gioi] truyền tống trận ({x}, {y}) không đứng được: {e}", flush=True)
    owner = D.tiles(H, reach)
    D.ward(free, lim, reach)
    D.ground_mesh()
    D.water()
    if with_grass:
        D.grass(owner)
        done, skipped = P.upgrade_objects()
        print(f"[the_gioi] ảnh chụp cho {len(done)} vật liệu; không khớp quy tắc: "
              f"{' '.join(sorted({n.split('.')[0] for n in skipped}))}", flush=True)
    TM.setup_light()
    K.set_mode("color")
    K.scene.render.film_transparent = False
    STATE.update(H=H, walk=walk, free=free, lim=lim, reach=reach, owner=owner)
    for r in W.built():
        names = region_tiles(r)
        print(f"[the_gioi] ô nền {r['id']}: {len(names)} ô {' '.join(names)}", flush=True)
    print(f"[the_gioi] {len(bpy.data.objects)} vật, {len(TM.OCCLUDERS)} vật che, số hiệu theo vùng {D.NEXT_ID}, "
          f"{len(TM.WORLD_FOOT)} chỗ chặn, {len(TM.WORLD_LIGHTS)} đèn đêm", flush=True)


def region_tiles(r):
    """Tên các ô nền của vùng, xếp theo hàng rồi cột."""
    names = [n for n, rid in STATE["owner"].items() if rid == r["id"]]
    return sorted(names, key=lambda n: tuple(int(s) for s in n.split("_")))


# ------------------------------------------------------------------ va chạm

def simplify_open(points, eps):
    """Douglas–Peucker cho một đường hở."""
    P = np.asarray(points, float)
    if len(P) < 3:
        return P

    def dp(a):
        if len(a) < 3:
            return a
        s, e = a[0], a[-1]
        d = e - s
        n = math.hypot(*d)
        dist = np.hypot(*(a - s).T) if n < 1e-9 else np.abs(d[0] * (a[:, 1] - s[1]) - d[1] * (a[:, 0] - s[0])) / n
        k = int(np.argmax(dist))
        if dist[k] <= eps:
            return np.array([s, e])
        return np.vstack([dp(a[:k + 1])[:-1], dp(a[k:])])

    return dp(P)


def region_walls(g, loops, poly):
    """Va chạm của một vùng: phần các vòng biên đi lại có cạnh (trung điểm) nằm trong lõi đa giác của vùng. Vòng nằm
    trọn trong lõi giữ khép kín; vòng vắt qua ranh giới bị cắt thành các đoạn hở (vùng bên kia giữ phần còn lại), nên
    ở ranh giới không có tường giả và hai vùng không chồng va chạm lên nhau."""
    out = []
    x0, y0, x1, y1 = W.bbox(poly)
    for loop in loops:
        n = len(loop)
        mids = [(g.x0 + (loop[k][0] + loop[(k + 1) % n][0]) * 0.5 * g.cell,
                 g.y0 + (loop[k][1] + loop[(k + 1) % n][1]) * 0.5 * g.cell) for k in range(n)]
        inside = [x0 <= mx <= x1 and y0 <= my <= y1 and W.inside(poly, mx, my) for mx, my in mids]
        if all(inside):
            pts = np.array([(g.x0 + i * g.cell, g.y0 + j * g.cell) for i, j in loop])
            s = TM.simplify(pts, 0.11)
            if len(s) >= 3:
                out.append({"points": [round(float(v), 3) for v in s.reshape(-1)], "closed": True})
            continue
        if not any(inside):
            continue
        start = next(k for k in range(n) if inside[k] and not inside[k - 1])
        run = []
        for step in range(n + 1):
            k = (start + step) % n
            if step < n and inside[k]:
                if not run:
                    run.append(loop[k])
                run.append(loop[(k + 1) % n])
            elif run:
                pts = np.array([(g.x0 + i * g.cell, g.y0 + j * g.cell) for i, j in run])
                s = simplify_open(pts, 0.11)
                if len(s) >= 2:
                    out.append({"points": [round(float(v), 3) for v in s.reshape(-1)], "closed": False})
                run = []
    return out


# ------------------------------------------------------------------ xuất

def flat(poly):
    return [round(float(v), 3) for p in poly for v in p]


def covered_cells(out_dir, H, cells):
    """Ô lưới đi lại mà ảnh nền đã render trong out_dir vẽ đè lên thân nhân vật đứng ở đó (bờ ruộng bậc thang, búi cỏ,
    đá ở phía nam cao quá đầu gối). Như trong Unity: hình nhân vật là tấm đứng thẳng ở chân (TongMonView.Stand), độ sâu
    từng điểm so với ảnh D_; điểm nào vật che (O_ khác 0) vẽ đè thì không tính vì vật che mờ đi. cells: mặt nạ ô cần
    soát. Trả về mặt nạ ô bị che, hoặc None khi out_dir chưa có đủ ảnh D_, O_ của các vùng."""
    paths = {}
    for r in W.built():
        for n in region_tiles(r):
            d, o = (os.path.join(out_dir, r["id"], "Tiles", f"{k}_{n}.png") for k in "DO")
            if not (os.path.exists(d) and os.path.exists(o)):
                return None
            paths[n] = (d, o)
    gq = D.G["dq"]
    js, is_ = np.nonzero(cells)
    x, y, h = gq.cx[is_], gq.cy[js], H[js, is_]
    hits = np.zeros(len(js), int)
    diem = []
    for dx, zz in ((a, b) for a in BODY_X for b in BODY_Z):
        u = x + dx
        col = np.floor((u - W.GRID_U0) / W.TILE).astype(int)
        v = D.SIN_E * y + D.COS_E * (h + zz)
        dc = D.COS_E * y - D.SIN_E * (h + zz) - FEET_BIAS
        row = np.floor((v - W.GRID_V0) / W.TILE).astype(int)
        diem.append((row * 1000 + col, row, col, u, v, dc))
    # xong hết mọi điểm trên thân của một ô nền rồi mới sang ô khác: mỗi ảnh chỉ phải đọc một lần
    for k in np.unique(np.concatenate([np.unique(q[0]) for q in diem])):
        for key, row, col, u, v, dc in diem:
            sel = np.nonzero(key == k)[0]
            if not len(sel):
                continue
            r_, c_ = int(row[sel[0]]), int(col[sel[0]])
            if f"{r_}_{c_}" not in paths:
                break
            depth, ids = (_load_gray(p) for p in paths[f"{r_}_{c_}"])
            px = np.clip(((u[sel] - (W.GRID_U0 + c_ * W.TILE)) * PPU).astype(int), 0, depth.shape[1] - 1)
            py = np.clip(((v[sel] - (W.GRID_V0 + r_ * W.TILE)) * PPU).astype(int), 0, depth.shape[0] - 1)
            enc = depth[py, px]
            db = enc * 2.0 * D.DEPTH_HALF - D.DEPTH_HALF
            hits[sel] += (db < dc[sel] - 0.1) & (enc < 0.9999) & (np.round(ids[py, px] * 65535.0) == 0)
    hit = hits >= COVER_HITS
    out = np.zeros(cells.shape, bool)
    out[js[hit], is_[hit]] = True
    return out


_GRAY = {}


def _load_gray(path):
    """Kênh đỏ của ảnh 16 bit (D_, O_) dưới dạng số thực 0..1, hàng 0 là đáy ảnh (như toạ độ v); giữ vài ảnh vừa đọc."""
    if path not in _GRAY:
        if len(_GRAY) > 8:
            _GRAY.clear()
        im = bpy.data.images.load(path)
        im.colorspace_settings.name = "Non-Color"
        w, h = im.size
        px = np.empty(w * h * 4, np.float32)
        im.pixels.foreach_get(px)
        bpy.data.images.remove(im)
        _GRAY[path] = px.reshape(h, w, 4)[..., 0].copy()
    return _GRAY[path]


def body_walk(out_dir=None):
    """Lưới đi lại và chỗ tới được cho va chạm trong Unity, loang từ chỗ xuất hiện và các truyền tống trận. Chỉ dùng khi
    xuất: cảnh (ô nền, cột kết giới) vẫn dựng theo STATE như cũ, nên không phải render lại.
    1. Ô chỉ bị chặn vì luật "bị đất che" (ước lượng bằng địa hình thô) thì mở lại nếu ảnh nền đã render trong out_dir
       cho thấy thân nhân vật vẫn hiện (covered_cells), hoặc nếu ô nằm trên đường, sân, bậc (D.looks_walkable: đường
       không bao giờ bị chặn ngang mà không thấy gì; chỗ bị che thì Unity hiện bóng xuyên), trừ khi đứng đó camera thấy
       ô nền chưa render.
    2. D.late_walk, D.drop_cells: lan can cầu, vật to rải tự do, chỗ hụt chân quá nửa mét (hông bậc thềm, mép đài trận).
    3. D.clean_walk: lấp cột chặn vô hình, chỉ giữ chỗ chân nhân vật lọt tới."""
    H, why = STATE["H"], D.G["why"]
    why.pop("hụt chân", None)
    walk = D.late_walk(STATE["walk"])
    only = why["bị đất che"].copy()
    for n, m in why.items():
        if n != "bị đất che":
            only &= ~m
    cov = covered_cells(out_dir, H, only) if out_dir else None
    if cov is not None:
        seen = only & (~cov | D.looks_walkable())
        gq = D.G["dq"]
        js, is_ = np.nonzero(seen)
        x, y = gq.cx[is_], gq.cy[js]
        v = D.SIN_E * y + D.COS_E * H[js, is_]
        c0 = np.floor((x - W.VIEW_HALF_W - W.GRID_U0) / W.TILE).astype(int)
        c1 = np.floor((x + W.VIEW_HALF_W - W.GRID_U0) / W.TILE).astype(int)
        r0 = np.floor((v - W.VIEW_DOWN - W.GRID_V0) / W.TILE).astype(int)
        r1 = np.floor((v + W.VIEW_UP - W.GRID_V0) / W.TILE).astype(int)
        have = set(STATE["owner"])
        ok = np.array([all(W.tile_name(r, c) in have for r in range(a, b + 1) for c in range(e, f + 1))
                       for a, b, e, f in zip(r0, r1, c0, c1)], bool)
        walk[js[ok], is_[ok]] = True
        g = D.G["data"]
        print(f"[the_gioi] luật bị đất che: mở lại {ok.sum() * g.cell * g.cell:.0f} m² (ảnh nền vẫn thấy nhân vật, "
              f"hoặc nằm trên đường), {(~ok).sum() * g.cell * g.cell:.0f} m² nữa thấy ô nền chưa render nên giữ chặn",
              flush=True)
    # ô mép bệ đang bị chặn cũng xét: cụm nhỏ của luật đó được clean_walk lấp lại, trừ chỗ hụt chân
    why["hụt chân"] = D.drop_cells(H, walk | why["mép bệ"])
    walk &= ~why["hụt chân"]
    cell = D.G["data"].cell ** 2
    print("[the_gioi] chặn thêm lúc xuất: " + ", ".join(f"{n} {why[n].sum() * cell:.1f} m²" for n in
                                                        ("lan can", "khối đặc", "hụt chân")), flush=True)
    return D.clean_walk(walk, [spawn()] + list(D.TELEPORTS))


def step_banks(H, reach):
    """Lưới bờ bậc cho cú nhảy qua sườn bậc thang (StepJump.cs) và cho nét vẽ bờ bậc (pixel_canh.py): 0 chỗ chân nhân
    vật tới được; cờ 1: bị chặn vì dốc hay bị đất che; cờ 2: chặn hẳn (vật, nước, kết giới, ngoài vùng mở); 4: mép đài
    truyền tống trận nhô cao hơn đất bên ngoài, đi bộ từ trên đài ra thì tự nhún xuống, từ dưới lên thì phải nhảy. Chỉ có
    cờ 1 thì nhảy qua được, có cả hai là sườn bậc có vật đứng trên. Ngoài vùng mở (bên kia kết giới, núi xa) không có cờ 1,
    trừ phần nối liền 4 m của sườn bên trong, để vách không bị cắt ngang ở mép."""
    why = D.G["why"]
    soft = why["dốc"] | why["bị đất che"]
    seen = soft & ~why["ngoài vùng mở"]
    for _ in range(int(4.0 / D.CELL)):
        grow = seen.copy()
        grow[1:] |= seen[:-1]
        grow[:-1] |= seen[1:]
        grow[:, 1:] |= seen[:, :-1]
        grow[:, :-1] |= seen[:, 1:]
        seen = grow & soft
    soft = seen
    hard, firm = np.zeros(H.shape, bool), np.zeros(H.shape, bool)       # firm: không kể mép bệ, chỗ hụt chân
    for n, m in why.items():
        if n not in D.INVISIBLE:
            hard |= m
            if n not in ("mép bệ", "hụt chân"):
                firm |= m
    out = np.where(reach, 0, soft + 2 * (hard | ~soft)).astype(np.uint8)
    out[D.on_teleport() & ~reach & ~firm & ~soft] = 4
    return out


def export_data(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    g = D.G["data"]
    H, free, lim = (STATE[k] for k in ("H", "free", "lim"))
    walk, reach = body_walk(out_dir)
    # chỗ ảnh nền đã render vẽ đè lên thân nhân vật: vẫn cho đứng (Unity vẽ phần bị che thành bóng xuyên, HinhXuyen.cs),
    # chỉ tô tím trong _walk.png để soát; chặn ở đây thì người chơi bị cản ở chỗ nhìn không thấy vật gì
    covered = covered_cells(out_dir, H, reach)
    if covered is None:
        covered = np.zeros(walk.shape, bool)
        print("[the_gioi] chưa có đủ ảnh D_, O_ trong thư mục ra: chưa soát chỗ nhân vật bị ảnh nền che", flush=True)
    else:
        print(f"[the_gioi] bị ảnh nền che (vẫn đi được, hiện bóng xuyên): {covered.sum() * g.cell * g.cell:.0f} m²",
              flush=True)
    for name, x, y in D.PLACES:
        i, j = int((x - g.x0) / g.cell), int((y - g.y0) / g.cell)
        ok = reach[max(0, j - 2):j + 3, max(0, i - 2):i + 3].any()
        print(f"[the_gioi] tới {name}: {'được' if ok else 'KHÔNG ĐƯỢC'}", flush=True)
    for p in D.Q.PORTALS:
        x0, y0, x1, y1 = p["rect"]
        i0, i1 = int((x0 - g.x0) / g.cell), int((x1 - g.x0) / g.cell) + 1
        j0, j1 = int((y0 - g.y0) / g.cell), int((y1 - g.y0) / g.cell) + 1
        ax, ay = p["arrive"]
        i, j = int((ax - g.x0) / g.cell), int((ay - g.y0) / g.cell)
        hit = reach[j0:j1, i0:i1].sum() * g.cell * g.cell
        land = reach[j, i] and not (x0 <= ax <= x1 and y0 <= ay <= y1)
        print(f"[the_gioi] cổng {p['title']}: khung chạm chỗ tới được {hit:.1f} m², chỗ đứng khi tới "
              f"{'được' if land else 'KHÔNG ĐƯỢC'}", flush=True)
    print(f"[the_gioi] vùng đi tới được {reach.sum() / max(1, walk.sum()) * 100:.1f}% chỗ đi được, "
          f"{reach.sum() * g.cell * g.cell / 1e4:.2f} ha", flush=True)
    shade_px = np.clip(40 + H * 10, 0, 255)
    ward = free & ~lim
    # xám: tới được; tím: tới được nhưng ảnh nền che thân; xanh: đi được mà không tới được; cam: dải camera thấy ô nền
    # tông môn
    dbg = np.stack([np.where(covered, 200, np.where(reach, shade_px, np.where(walk, 30, np.where(ward, 235, 200)))),
                    np.where(covered, 30, np.where(reach, shade_px, np.where(walk, 60, np.where(ward, 140, shade_px * 0.3)))),
                    np.where(covered, 220, np.where(reach, shade_px, np.where(walk, 230, np.where(ward, 20, shade_px * 0.3))))],
                   -1)
    TM.write_png(os.path.join(out_dir, "_walk.png"), dbg[::-1].astype(np.uint8))
    sun = sun_map(g, out_dir)
    loops = TM.trace_loops(reach)
    banks = step_banks(H, reach)
    fly = B.fly_grid(H, reach, lim, STATE["owner"])

    regions = []
    for r in W.built():
        x0, y0, x1, y1 = W.bbox(r["poly"])
        i0 = max(0, int(math.floor((x0 - MARGIN - g.x0) / g.cell)))
        i1 = min(g.nx, int(math.ceil((x1 + MARGIN - g.x0) / g.cell)))
        j0 = max(0, int(math.floor((y0 - MARGIN - g.y0) / g.cell)))
        j1 = min(g.ny, int(math.ceil((y1 + MARGIN - g.y0) / g.cell)))
        rdir = os.path.join(out_dir, r["id"])
        os.makedirs(rdir, exist_ok=True)
        heights = np.clip(np.round(H[j0:j1, i0:i1] * 100.0), -32768, 32767).astype("<i2")
        with open(os.path.join(rdir, r["id"] + "_Height.bytes"), "wb") as fh:
            fh.write(np.ascontiguousarray(heights).tobytes())
        with open(os.path.join(rdir, r["id"] + "_Shade.bytes"), "wb") as fh:
            fh.write(np.ascontiguousarray(sun[j0:j1, i0:i1]).tobytes())
        if r["id"] in D.Q.STEP_REGIONS:
            with open(os.path.join(rdir, r["id"] + "_Bank.bytes"), "wb") as fh:
                fh.write(np.ascontiguousarray(banks[j0:j1, i0:i1]).tobytes())
        with open(os.path.join(rdir, r["id"] + "_Fly.bytes"), "wb") as fh:
            for layer in fly:
                fh.write(np.ascontiguousarray(layer[j0:j1, i0:i1]).tobytes())
        walls = region_walls(g, loops, r["poly"])
        names = region_tiles(r)
        u0, v0, u1, v1 = W.screen_rect(names)
        meta = {
            "id": r["id"], "code": r["code"], "title": r["title"], "ppu": PPU, "depthHalf": D.DEPTH_HALF,
            "lampScale": TM.LAMP_SCALE,
            "tiles": [W.tile(n) for n in names],
            "grid": {"x0": g.x0 + i0 * g.cell, "y0": g.y0 + j0 * g.cell, "cell": g.cell, "nx": i1 - i0, "ny": j1 - j0},
            "core": flat(r["poly"]),
            "back": {"u0": u0, "v0": v0, "u1": u1, "v1": v1},
            "cover": {"u0": u0, "v0": v0, "ppu": COVER_PPU, "nx": int(round((u1 - u0) * COVER_PPU)),
                      "ny": int(round((v1 - v0) * COVER_PPU))},
            "walls": walls,
        }
        with open(os.path.join(rdir, r["id"] + ".json"), "w", encoding="utf-8") as fh:
            json.dump(meta, fh, ensure_ascii=False, indent=1)
        regions.append({"id": r["id"], "title": r["title"], "core": meta["core"]})
        print(f"[the_gioi] vùng {r['id']}: {len(names)} ô nền, lưới {i1 - i0}x{j1 - j0}, {len(walls)} đường va chạm "
              f"({sum(w['closed'] for w in walls)} vòng kín)", flush=True)
    sx, sy = spawn()
    portals = [{"id": p["id"], "title": p["title"], "rect": list(p["rect"]), "arrive": list(p["arrive"]),
                "into": list(p.get("into", (0.0, 0.0))), "toScene": p["to"][0], "toGate": p["to"][1]} for p in D.Q.PORTALS]
    x1, y1 = g.x0 + g.nx * g.cell, g.y0 + g.ny * g.cell
    world = {"regions": regions, "spawn": {"x": sx, "y": sy}, "portals": portals,
             "map": {"x0": g.x0, "y0": g.y0, "x1": x1, "y1": y1}, "teleports": teleport_list(),
             "labels": map_labels()}
    with open(os.path.join(out_dir, "TheGioi.json"), "w", encoding="utf-8") as fh:
        json.dump(world, fh, ensure_ascii=False, indent=1)


def teleport_list():
    """Truyền tống trận đã dựng: mã theo vùng chứa trận (vùng thứ hai trở đi thêm _2, _3 theo thứ tự dựng; mã ghi vào
    tệp lưu khi người chơi kích hoạt trận, nên không đổi thứ tự dựng), tên là tên vùng, vùng có nhiều trận thì thêm địa
    danh gần nhất."""
    out, count = [], {}
    for x, y in D.TELEPORTS:
        r = next((r for r in W.built() if W.inside(r["poly"], x, y)), None)
        rid = r["id"] if r else "ngoai_vung"
        k = count.get(rid, 0) + 1
        count[rid] = k
        out.append({"id": rid if k == 1 else f"{rid}_{k}", "region": rid, "name": r["title"] if r else "Truyền tống trận",
                    "x": float(x), "y": float(y)})
    for e in out:
        if count[e["region"]] > 1:
            near = min(D.Q.LABELS, key=lambda lb: (lb[1] - e["x"]) ** 2 + (lb[2] - e["y"]) ** 2)
            e["name"] += " · " + near[0]
        print(f"[the_gioi] truyền tống trận {e['id']}: {e['name']} ({e['x']:.0f}, {e['y']:.0f})", flush=True)
    return out


def map_labels():
    """Chữ trên bản đồ M: tên vùng (kind 0) ở chỗ ghi tên của quy hoạch, địa danh (kind 1: mức 1, kind 2: mức 2)."""
    out = [{"text": r["title"], "x": float(D.Q.region(r["id"])["label"][0]), "y": float(D.Q.region(r["id"])["label"][1]),
            "kind": 0} for r in W.built()]
    out += [{"text": t, "x": float(x), "y": float(y), "kind": int(level)} for t, x, y, level in D.Q.LABELS + D.Q.SIGHTS]
    return out


MAP_PPM = 4


def export_map(out_dir):
    """TheGioi_Map.jpg: ảnh nhìn thẳng từ trên xuống của cả lưới dữ liệu (bản đồ phím M), MAP_PPM px/m. Cảnh thế giới
    không dựng tông môn, nên phần tông môn dán từ ảnh bản đồ của tông môn (cùng phép nhìn từ trên xuống)."""
    os.makedirs(out_dir, exist_ok=True)
    g = D.G["data"]
    x0, x1, y0, y1 = g.x0, g.x0 + g.nx * g.cell, g.y0, g.y0 + g.ny * g.cell
    TM.aim_camera(x0, x1, y0, y1, MAP_PPM, top_down=True)
    raw = os.path.join(out_dir, "_map.png")
    TM.render_still(raw, 24, "PNG")
    world = bpy.data.images.load(raw)
    w, h = world.size
    px = np.empty(w * h * 4, np.float32)
    world.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)                    # hàng 0 = phía nam
    # phong cách anime trộn pixel (phong_cach.py): phần thế giới đổi màu, nét cọ nhẹ; ảnh tông môn dán vào đã đổi sẵn
    import phong_cach as PC
    px[..., :3] = PC.map_style(px[..., :3])
    sect_path = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "..", "Assets", "Art",
                             "TongMon", "TongMon_Map.jpg")
    meta_path = os.path.join(os.path.dirname(sect_path), "TongMon.json")
    if os.path.exists(sect_path) and os.path.exists(meta_path):
        box = json.load(open(meta_path, encoding="utf-8"))["map"]
        sw, sh = int(round((box["x1"] - box["x0"]) * MAP_PPM)), int(round((box["y1"] - box["y0"]) * MAP_PPM))
        sect = bpy.data.images.load(sect_path)
        sect.scale(sw, sh)
        sp = np.empty(sw * sh * 4, np.float32)
        sect.pixels.foreach_get(sp)
        c0, r0 = int(round((box["x0"] - x0) * MAP_PPM)), int(round((box["y0"] - y0) * MAP_PPM))
        px[r0:r0 + sh, c0:c0 + sw] = sp.reshape(sh, sw, 4)
        bpy.data.images.remove(sect)
        print(f"[the_gioi] bản đồ: dán tông môn {sw}x{sh} px ở cột {c0}, hàng {r0}", flush=True)
    else:
        print("[the_gioi] bản đồ: không thấy TongMon_Map.jpg, tông môn để trống", flush=True)
    world.pixels.foreach_set(px.ravel())
    world.file_format = "JPEG"
    path = os.path.join(out_dir, "TheGioi_Map.jpg")
    world.save(filepath=path, quality=90)
    bpy.data.images.remove(world)
    os.remove(raw)
    print(f"[the_gioi] bản đồ {w}x{h} px → {path}", flush=True)


def sun_map(g, out_dir):
    """Độ rọi nắng của mặt đất (bóng nhà, cây đổ lên nhân vật), chuẩn hoá chung cho cả thế giới."""
    scene = K.scene
    x0, x1, y0, y1 = g.x0, g.x0 + g.nx * g.cell, g.y0, g.y0 + g.ny * g.cell
    TM.aim_camera(x0, x1, y0, y1, 1.0 / g.cell, top_down=True)
    # bậc đá dựng thẳng (GHOST) vẫn đổ bóng, đứng trên nó thì lấy nắng của mặt bậc như trước khi có GHOST
    hidden = [ob for ob in TM.occluder_objects(everything_placed=True)
              if not (ob.get("ghost") and ob.instance_type != "COLLECTION")]
    TM.set_camera_visible(hidden, False)
    # cây cỏ thấp (D.SOFT) không đổ bóng: ngọn cỏ làm nhân vật đi qua bãi cỏ tối sáng lấm tấm, và `data` (không dựng
    # thảm cỏ) với `all` (có cỏ) phải ra cùng một bản đồ nắng
    soft = [ob for ob in scene.objects if ob.get("soft") and not ob.hide_render]
    for ob in soft:
        ob.hide_render = True
    scene.view_layers[0].material_override = TM.white_material()
    with TM.linear_exr_settings(16), TM.Settings(cycles__use_denoising=True, cycles__filter_width=1.0):
        lum = TM.render_exr(os.path.join(out_dir, "_shade.exr"))
    lum = lum[..., :3].mean(axis=2)[::-1]
    scene.view_layers[0].material_override = None
    for ob in soft:
        ob.hide_render = False
    TM.set_camera_visible(hidden, True)
    lo, hi = np.percentile(lum, 3), np.percentile(lum, 97)
    shade = np.clip((lum - lo) / max(hi - lo, 1e-6), 0.0, 1.0)
    print(f"[the_gioi] độ rọi: thấp {lo:.3f}, cao {hi:.3f}", flush=True)
    return np.round(shade * 255).astype(np.uint8)


def export_tiles(r, out_dir, samples, layers):
    """Ô nền của một vùng, như tong_mon.export_tiles (độ sâu ghi theo D.DEPTH_HALF)."""
    os.makedirs(out_dir, exist_ok=True)
    scene = K.scene
    scene.render.use_persistent_data = True
    tiles = [W.tile(n) for n in region_tiles(r)]
    only = [a for a in sys.argv if a.startswith("--only=")]
    if only:
        keep = only[0][len("--only="):].split(",")
        tiles = [t for t in tiles if t["name"] in keep]

    resume = "--tiep" in sys.argv
    done = [0]

    def each(prefix, fmt, scale=1.0, convert=None):
        for t in tiles:
            path = os.path.join(out_dir, f"{prefix}_{t['name']}")
            if resume and os.path.exists(path + (".png" if convert else "." + fmt.lower().replace("jpeg", "jpg"))):
                continue
            TM.aim_camera(t["u"], t["u"] + t["w"], t["v"], t["v"] + t["h"], PPU * scale)
            if convert:
                convert(path)
            else:
                TM.render_still(path + "." + fmt.lower().replace("jpeg", "jpg"), samples, fmt)
            done[0] += 1
            print(f"[the_gioi] {r['id']} {prefix} {t['name']} xong", flush=True)

    if "A" in layers:
        each("A", "JPEG")
    # cây cỏ thấp (D.SOFT) không vẽ vào lớp độ sâu và lớp số hiệu: nhân vật luôn vẽ đè lên cỏ
    soft = [ob for ob in scene.objects if ob.get("soft")]
    for ob in soft:
        ob.hide_render = True
    if "D" in layers:
        def depth(path):
            px = TM.render_exr(path + ".exr")[..., 0]
            enc = np.clip((px - 1000.0 + D.DEPTH_HALF) / (2 * D.DEPTH_HALF), 0.0, 1.0) * 65535.0
            enc[px < 500.0] = 65535.0
            TM.write_png(path + ".png", np.round(enc).astype(np.uint16))
        world = scene.world
        scene.view_layers[0].material_override = TM.depth_material()
        scene.world = None
        with TM.linear_exr_settings(1):
            each("D", "", convert=depth)
        scene.view_layers[0].material_override = None
        scene.world = world
    if "O" in layers:
        def ids(path):
            px = TM.render_exr(path + ".exr")[..., 0]
            TM.write_png(path + ".png", np.clip(np.round(px), 0, 65535).astype(np.uint16))
        world = scene.world
        scene.view_layers[0].material_override = TM.id_material()
        scene.world = None
        with TM.linear_exr_settings(1):
            each("O", "", convert=ids)
        scene.view_layers[0].material_override = None
        scene.world = world
    for ob in soft:
        ob.hide_render = False
    if "B" in layers:
        occ = [ob for ob in TM.occluder_objects() if not ob.get("ghost")]     # GHOST vẫn có trong lớp B
        TM.set_camera_visible(occ, False)
        for ob in occ:
            ob.visible_shadow = False
        each("B", "JPEG")
        TM.set_camera_visible(occ, True)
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
        lamps = TM.night_lights()
        each("L", "JPEG", TM.LAMP_SCALE)
        for ob in lamps:
            bpy.data.objects.remove(ob)
        for n, s in strengths:
            n.inputs["Strength"].default_value = s
        sun.hide_render = False
    if "M" in layers:
        def mask(path):
            px = TM.render_exr(path + ".exr")[..., :3]
            TM.write_png(path + ".png", np.round(np.clip(px, 0.0, 1.0) * 255.0).astype(np.uint8))
        sun = bpy.data.objects.get("sun")
        sun.hide_render = True
        world = scene.world
        scene.world = None
        saved = TM.motion_materials()
        with TM.Settings(cycles__samples=16, cycles__use_denoising=False, cycles__use_adaptive_sampling=False,
                         view_settings__exposure=0.0):
            each("M", "", TM.MOTION_SCALE, convert=mask)
        TM.restore_materials(saved)
        scene.world = world
        sun.hide_render = False
    return done[0]


def export_cover(r, tile_dir, out_dir):
    """<vùng>_Cover.bytes: như TongMon_Cover.bytes nhưng chỉ phủ các ô của vùng (chỗ không có ô: số hiệu 0)."""
    with open(os.path.join(out_dir, r["id"] + ".json"), encoding="utf-8") as fh:
        meta = json.load(fh)
    step = PPU // COVER_PPU
    c = meta["cover"]
    u0, v0, nx, ny = c["u0"], c["v0"], c["nx"], c["ny"]
    ids = np.zeros((ny, nx), np.uint16)
    depth = np.full((ny, nx), 65535, np.uint16)
    for t in meta["tiles"]:
        o = TM.read_png16(os.path.join(tile_dir, f"O_{t['name']}.png"))[::-1]
        d = TM.read_png16(os.path.join(tile_dir, f"D_{t['name']}.png"))[::-1]
        o, d = o[step // 2::step, step // 2::step], d[step // 2::step, step // 2::step]
        cx = int(round((t["u"] - u0) * COVER_PPU))
        cy = int(round((t["v"] - v0) * COVER_PPU))
        ids[cy:cy + o.shape[0], cx:cx + o.shape[1]] = o
        depth[cy:cy + d.shape[0], cx:cx + d.shape[1]] = d
    depth[ids == 0] = 65535
    with open(os.path.join(out_dir, r["id"] + "_Cover.bytes"), "wb") as fh:
        fh.write(gzip.compress(ids.astype("<u2").tobytes() + depth.astype("<u2").tobytes(), 9))
    used = np.unique(ids)
    print(f"[the_gioi] {r['id']} bản đồ che {nx}x{ny}, {len(used) - 1} số hiệu "
          f"({used[1] if len(used) > 1 else 0}..{used[-1]})", flush=True)


def preview(out_dir, ppu, samples):
    """Ảnh góc nhìn trong game của phần ô nền mỗi vùng (để duyệt trước khi render ô thật)."""
    os.makedirs(out_dir, exist_ok=True)
    for r in W.built():
        u0, v0, u1, v1 = W.screen_rect(region_tiles(r))
        TM.aim_camera(u0, u1, v0, v1, ppu)
        path = os.path.join(out_dir, f"xem_{r['id']}.png")
        TM.render_still(path, samples)
        print(f"[the_gioi] xem trước {r['id']}: u {u0:.0f}..{u1:.0f}, v {v0:.0f}..{v1:.0f} → {path}", flush=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    mode = args[0] if args else ""
    if mode == "cover":
        r = W.region(args[1])
        rdir = os.path.abspath(args[2])
        export_cover(r, os.path.join(rdir, "Tiles"), rdir)
        return
    if mode not in ("data", "preview", "tiles", "all", "soat", "map"):
        raise SystemExit(__doc__)
    build(with_grass=mode not in ("data", "soat", "map"))
    if mode == "data":
        export_data(os.path.abspath(args[1]))
    elif mode == "map":
        export_map(os.path.abspath(args[1]))
    elif mode == "soat":
        import the_gioi_soat
        walk, reach = body_walk(os.path.abspath(args[1]))
        the_gioi_soat.run(os.path.abspath(args[1]), STATE["H"], walk, reach, spawn())
    elif mode == "preview":
        ppu = float(args[2]) if len(args) > 2 else 8
        samples = int(args[3]) if len(args) > 3 else 16
        preview(os.path.abspath(args[1]), ppu, samples)
    elif mode == "tiles":
        samples = int(args[3]) if len(args) > 3 and args[3].isdigit() else 32
        layers = next((a for a in args[3:] if not a.isdigit() and not a.startswith("--")), LAYERS)
        for rid in args[1].split(","):
            export_tiles(W.region(rid), os.path.abspath(args[2]), samples, layers.split(","))
    elif mode == "all":
        out = os.path.abspath(args[1])
        samples = int(args[2]) if len(args) > 2 else 32
        resume = "--tiep" in sys.argv
        if not (resume and os.path.exists(os.path.join(out, "TheGioi.json"))):
            export_data(out)
        for r in W.built():
            rdir = os.path.join(out, r["id"])
            n = export_tiles(r, os.path.join(rdir, "Tiles"), samples, LAYERS.split(","))
            if n or not (resume and os.path.exists(os.path.join(rdir, f"{r['id']}_Cover.bytes"))):
                export_cover(r, os.path.join(rdir, "Tiles"), rdir)
        # xuất lại dữ liệu đi lại khi đã có đủ ảnh nền: soát chỗ nhân vật bị ảnh nền che
        export_data(out)


if __name__ == "__main__":
    main()
