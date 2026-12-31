"""Lưới ngự kiếm của thế giới mở (WorldFlight.cs): mỗi ô của lưới đi lại cho biết người đang bay có qua được không.

the_gioi.py gọi `fly_grid` lúc xuất dữ liệu và ghi <vùng>_Fly.bytes, cùng khung với <vùng>_Height.bytes, hai lớp byte nối
nhau (hết lớp thứ nhất mới tới lớp thứ hai):

    lớp 1  đỉnh vật cản cao hơn mặt tựa bao nhiêu (0,1 m). 0: chỗ chân tới được, đáp xuống được. 255: không bao giờ bay
           vào (ngoài vùng mở, hoặc camera sẽ thấy ô nền chưa có hay ô nền tông môn). Chỗ không đáp được luôn từ 1 trở lên.
    lớp 2  mặt tựa cao hơn lưới độ cao bao nhiêu (0,05 m): mặt nước, mặt dung nham. Người bay lướt trên mặt nước, không
           chúc xuống theo lòng sông. 255: chỗ chân tới được mà trên đầu có mái (đình, hiên nhà, cổng, cửa động, nấm
           khổng lồ); lớp 1 lúc đó là đỉnh mái, mặt tựa là mặt đất. Đứng đây không cất cánh, cũng không đáp xuống được.

Khối của vật và mái che đo từ chính model trong cảnh (do_khoi.py). Cây chỉ tính thân: tán lá thì lướt qua được, nên lấy TRUNK bề cao của cây,
quanh gốc. Bụi, cỏ, nấm nhỏ không tính.
"""
import numpy as np

import do_khoi as K
import the_gioi_dat as D
import the_gioi_layout as W

TRUNK = 0.6             # thân gỗ cao bằng chừng này phần của cả cây
TRUNK_R = 1.1           # bán kính quanh gốc tính là thân (m), phủ kín chỗ gốc chặn đi lại
TREES = ("Cổ thụ ", "Cây ", "Thông ", "Anh đào ", "Thụ Yêu", "Vạn hoa thụ")
BRUSHED = D.SOFT + ("Bụi",)
HUGE = "Nấm khổng lồ"     # cũng tên là nấm nhưng to như cái đình, không lướt qua được
CAMERA_LIFT = 2.6       # đang bay thì camera nhích lên theo người chừng này (đơn vị màn hình, TongMonView.followLift)
NEVER, TOP_UNIT, LIFT_UNIT = 255, 0.1, 0.05
ROOFED = 255


def _keep(name, ob):
    return not ob.get("soft") and not name.startswith(BRUSHED) or name.startswith(HUGE)


def _tops(g, H):
    """Đỉnh của vật (độ cao tuyệt đối) ở mỗi ô lưới g, thân cây để riêng; và ô nào có mái trên đầu."""
    solid = np.full((g.ny, g.nx), -1e3)
    trunk = solid.copy()
    roofs = K.Roofs(g, H)

    def raise_to(p):
        i, j = np.floor((p[:, 0] - g.x0) / g.cell).astype(int), np.floor((p[:, 1] - g.y0) / g.cell).astype(int)
        m = (i >= 0) & (j >= 0) & (i < g.nx) & (j < g.ny)
        np.maximum.at(solid, (j[m], i[m]), p[m, 2])
        roofs.add(p)

    gx, gy = g.x0 + (np.arange(g.nx) + 0.5) * g.cell, g.y0 + (np.arange(g.ny) + 0.5) * g.cell
    for name, (x, y, z), p in K.placed(_keep):
        if not name.startswith(TREES):
            raise_to(p)
            continue
        i = np.nonzero(np.abs(gx - x) < TRUNK_R)[0]
        j = np.nonzero(np.abs(gy - y) < TRUNK_R)[0]
        if len(i) and len(j):
            box = trunk[j[0]:j[-1] + 1, i[0]:i[-1] + 1]
            near = np.hypot(*np.meshgrid(gx[i] - x, gy[j] - y)) < TRUNK_R
            box[near] = np.maximum(box[near], z + (p[:, 2].max() - z) * TRUNK)
    for _, p in K.direct(lambda name: not name.startswith(BRUSHED)):
        raise_to(p)
    return solid, trunk, roofs.grid()


def _seen(g, surface, names):
    """Chỗ mà camera ở mức xa nhất, đang theo một người bay, vẫn chỉ thấy ô nền có trong `names`."""
    x = g.x0 + (np.arange(g.nx) + 0.5) * g.cell
    v = D.SIN_E * (g.y0 + (np.arange(g.ny) + 0.5) * g.cell)[:, None] + D.COS_E * surface
    r0 = np.floor((v - W.VIEW_DOWN - W.GRID_V0) / W.TILE).astype(int)
    r1 = np.floor((v + W.VIEW_UP + CAMERA_LIFT - W.GRID_V0) / W.TILE).astype(int)
    c0 = np.floor((x - W.VIEW_HALF_W - W.GRID_U0) / W.TILE).astype(int)
    c1 = np.floor((x + W.VIEW_HALF_W - W.GRID_U0) / W.TILE).astype(int)
    low, high = min(r0.min(), c0.min()), max(r1.max(), c1.max())
    have = np.zeros((high - low + 1,) * 2, bool)
    for name in names:
        r, c = (int(s) - low for s in name.split("_"))
        if 0 <= r < len(have) and 0 <= c < len(have):
            have[r, c] = True
    ok = np.ones(surface.shape, bool)
    for dr in range((r1 - r0).max() + 1):
        for dc in range((c1 - c0).max() + 1):
            ok &= have[np.minimum(r0 + dr, r1) - low, np.minimum(c0 + dc, c1)[None] - low]
    return ok


def fly_grid(H, reach, lim, names):
    """Hai lớp byte (ny, nx) của lưới ngự kiếm; `names`: các ô nền đã có, `lim`: vùng mở, `reach`: chỗ chân tới được."""
    g, gq = D.G["data"], D.G["dq"]
    wet, level = D.flooded(gq, D.G["Ht"])
    surface = np.where(wet, np.maximum(H, level), H)
    chasm = D.Q.LAVA_CHASM
    lava = gq.along(chasm["pts"], chasm["half"] + 4.0)[0] < chasm["half"] + 0.6
    surface = np.where(lava & ~reach, np.maximum(surface, chasm["level"]), surface)
    lift = np.where(reach, 0, np.clip(np.ceil((surface - H) / LIFT_UNIT - 1e-6), 0, ROOFED - 1)).astype(np.uint8)
    base = H + lift * LIFT_UNIT
    solid, trunk, roof = _tops(g, H)
    roof &= reach
    top = np.clip(np.ceil((np.maximum(solid, trunk) - base) / TOP_UNIT - 1e-6), 1, NEVER - 1)
    free = lim & _seen(g, base, names)
    grid = np.where(roof, top, np.where(reach, 0, np.where(free, top, NEVER))).astype(np.uint8)
    lift[roof] = ROOFED
    a = g.cell ** 2
    print(f"[the_gioi] ngự kiếm: bay được {(grid < NEVER).sum() * a / 1e4:.2f} ha, trong đó đáp được "
          f"{(grid == 0).sum() * a / 1e4:.2f} ha; dưới mái {roof.sum() * a:.0f} m²; vật cao hơn 5,4 m chặn {((grid > 54) & (grid < NEVER)).sum() * a:.0f} m²",
          flush=True)
    return grid, lift
