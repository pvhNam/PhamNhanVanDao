"""Đo khối của mọi vật trong cảnh Blender: rải điểm kín mặt model, rồi hỏi ô lưới đi lại nào có mái che trên đầu.

the_gioi_bay.py (thế giới mở) và tong_mon.py (tông môn) gọi lúc xuất dữ liệu, không chạy riêng. Trong game, đứng dưới mái
thì không ngự kiếm được (HeroActions.Tick), và người đang bay không đáp xuống đó, để không ai đi xuyên mái nhà.
"""
import bpy
import numpy as np

STEP, LAYER = 0.1, 0.25     # điểm đo cách nhau chừng này (m), theo mặt bằng và theo chiều cao
HEAD = 1.6                  # vật ở cao hơn mặt đất chừng này trở lên thì là ở trên đầu (nhân vật cao 1,41 m)
HIGH = 6.5                  # mặt dưới cao hơn chừng này thì người đang bay (chân ở 4,8 m) lọt dưới được, không tính
WIDE, CLEAR = 2.0, 0.75     # mái phải rộng chừng này mỗi chiều; khoảng trống dưới mái (vòm cổng) thì chừng này là đủ


def _thin(p):
    """Mỗi khối STEP x STEP x LAYER giữ một điểm, điểm cao nhất."""
    c = np.floor(p / (STEP, STEP, LAYER)).astype(np.int64) + 500_000
    key = (c[:, 0] << 40) + (c[:, 1] << 20) + c[:, 2]
    o = np.lexsort((p[:, 2], key))
    key = key[o]
    return p[o][np.r_[key[1:] != key[:-1], True]]


def _spread(tri):
    """Rải điểm kín các tam giác (n, 3, 3)."""
    a, b, c = tri[:, 0], tri[:, 1], tri[:, 2]
    longest = np.maximum.reduce([np.linalg.norm(q, axis=1) for q in (b - a, c - a, c - b)])
    n = np.clip(np.ceil(longest / STEP).astype(int), 1, 400)
    out = []
    for k in np.unique(n):
        i, j = np.meshgrid(np.arange(k + 1), np.arange(k + 1), indexing="ij")
        m = i + j <= k
        u, v = (i[m] / k)[None, :, None], (j[m] / k)[None, :, None]
        rows = np.nonzero(n == k)[0]
        size = max(1, 4_000_000 // int(m.sum()))
        for q in range(0, len(rows), size):
            r = rows[q:q + size]
            out.append(_thin((a[r][:, None] + (b[r] - a[r])[:, None] * u + (c[r] - a[r])[:, None] * v).reshape(-1, 3)))
    return _thin(np.concatenate(out))


def _triangles(mesh, matrix):
    mesh.calc_loop_triangles()
    if not len(mesh.loop_triangles):
        return np.empty((0, 3, 3))
    v = np.empty(len(mesh.vertices) * 3)
    mesh.vertices.foreach_get("co", v)
    m = np.array(matrix)
    v = v.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
    i = np.empty(len(mesh.loop_triangles) * 3, np.int32)
    mesh.loop_triangles.foreach_get("vertices", i)
    return v[i].reshape(-1, 3, 3)


def placed(keep):
    """Từng vật đặt theo mẫu: (tên mẫu, chỗ đặt, điểm khối trong cảnh). Chỉ lấy vật mà keep(tên mẫu, vật) đúng."""
    groups = {}
    for ob in bpy.data.objects:
        c = ob.instance_collection if ob.instance_type == "COLLECTION" else None
        if c and c.name.startswith("Mẫu ") and keep(c.name[4:], ob):
            groups.setdefault(c.name[4:], []).append(ob)
    # đo mỗi mẫu một lần, qua bản to nhất của nó
    first = {max(obs, key=lambda o: o.matrix_world.to_scale().x).name: k for k, obs in groups.items()}
    parts = {}
    for q in bpy.context.evaluated_depsgraph_get().object_instances:
        k = first.get(q.parent.original.name) if q.is_instance and q.parent else None
        if k is None or q.object.type != "MESH":
            continue
        parts.setdefault(k, []).append(_triangles(q.object.to_mesh(), q.parent.matrix_world.inverted() @ q.matrix_world))
        q.object.to_mesh_clear()
    for k, tri in parts.items():
        p = _spread(np.concatenate(tri))
        for ob in groups[k]:
            m = np.array(ob.matrix_world)
            q = p @ m[:3, :3].T + m[:3, 3]
            # bản phóng to thì điểm đo thưa ra: rải thêm nửa bước cho kín ô
            wide = STEP * np.linalg.norm(m[:3, 0])
            if wide > 0.13:
                q = np.concatenate([q] + [q + (dx * wide / 2, dy * wide / 2, 0.0)
                                          for dx, dy in ((-1, -1), (-1, 1), (1, -1), (1, 1))])
            yield k, m[:3, 3], q


def direct(keep):
    """Từng vật dựng thẳng trong cảnh (tường, bệ, cầu…): (tên, điểm khối). Bỏ mặt đất, tấm nước phủ cả cảnh."""
    deps = bpy.context.evaluated_depsgraph_get()
    inside = {o.name for c in bpy.data.collections if c.name.startswith("Mẫu ") for o in c.all_objects}
    for ob in bpy.context.scene.objects:
        if ob.type != "MESH" or ob.name in inside or not keep(ob.name):
            continue
        real = ob.evaluated_get(deps)
        tri = _triangles(real.to_mesh(), ob.matrix_world)
        real.to_mesh_clear()
        if len(tri) and len(tri) <= 400_000 and np.ptp(tri[..., 0]) <= 300.0:
            yield ob.name, _spread(tri)


class Roofs:
    """Gom điểm khối của các vật, rồi cho biết ô nào của lưới g có mái (hay vòm, tán nấm, trần hang) trên đầu.

    ground: độ cao mặt đất đi lại của từng ô.
    """

    def __init__(self, g, ground):
        self.g, self.ground = g, ground
        self.under = np.full(ground.shape, 1e3)         # mặt dưới của thứ ở trên đầu, tính từ mặt đất
        self.filled = np.zeros(ground.shape, bool)      # có khối ngang thân người: tường, cột

    def add(self, p):
        g = self.g
        i, j = np.floor((p[:, 0] - g.x0) / g.cell).astype(int), np.floor((p[:, 1] - g.y0) / g.cell).astype(int)
        m = (i >= 0) & (j >= 0) & (i < g.nx) & (j < g.ny)
        i, j = i[m], j[m]
        h = p[m, 2] - self.ground[j, i]
        m = (h > 0.35) & (h < 1.4)
        self.filled[j[m], i[m]] = True
        m = h > HEAD
        np.minimum.at(self.under, (j[m], i[m]), h[m])

    def grid(self):
        over = self.under < HIGH
        clear = over & ~self.filled
        cells = [max(1, round(size / self.g.cell)) for size in (WIDE, CLEAR)]
        # mũ tường, cờ, đuốc, đầu cột hẹp thì không phải mái
        roof = clear & (_opened(over, cells[0]) | _opened(clear, cells[1]))
        # ô sát tường dưới mái hiên vừa có tường vừa có mái
        near = np.zeros_like(roof)
        for dy in range(-2, 3):
            for dx in range(-2, 3):
                near |= np.roll(roof, (dy, dx), (0, 1))
        return roof | (over & near)


def _opened(mask, k):
    """Chỉ giữ phần của mask chứa lọt một ô vuông k x k ô lưới."""
    s = np.pad(np.cumsum(np.cumsum(mask.astype(int), 0), 1), ((1, 0), (1, 0)))
    j, i = np.nonzero(s[k:, k:] - s[:-k, k:] - s[k:, :-k] + s[:-k, :-k] == k * k)
    d = np.zeros(s.shape, int)
    d[j, i] += 1
    d[j + k, i] -= 1
    d[j, i + k] -= 1
    d[j + k, i + k] += 1
    return np.cumsum(np.cumsum(d, 0), 1)[:-1, :-1] > 0
