"""Bộ dựng hình quái: khối mềm (trường khoảng cách trộn mượt), vật cứng (sừng, vuốt, lông vũ, tinh thể), lông thú,
chất liệu và mắt. Dùng bởi quai_vat.py.

Quy ước: quái nhìn về -Y, bên trái của nó là +X, chân ở z = 0, đơn vị mét như trong game (nhân vật chính cao ~0,95 m).
"""
import math

import bpy
import numpy as np
import openvdb

PARTS = []          # mọi object của con đang dựng
RNG = np.random.default_rng(7)


def reset(seed=7):
    global RNG
    RNG = np.random.default_rng(seed)
    PARTS.clear()


def hx(s):
    """Màu #rrggbb (sRGB) sang tuyến tính."""
    s = s.lstrip("#")
    c = np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)], float) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def col(c):
    return hx(c) if isinstance(c, str) else np.asarray(c, float)


def rot(rx=0, ry=0, rz=0):
    a, b, c = (math.radians(v) for v in (rx, ry, rz))
    X = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    Y = np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]])
    Z = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    return Z @ Y @ X


def dich(v):
    m = np.eye(4)
    m[:3, 3] = v
    return m


def xoay(p, rx=0.0, ry=0.0, rz=0.0):
    """Xoay quanh điểm p. rx dương: mũi chúc xuống, đuôi nhấc lên."""
    m = np.eye(4)
    m[:3, :3] = rot(rx, ry, rz)
    return dich(np.asarray(p, float)) @ m @ dich(-np.asarray(p, float))


def phong_to(p, k):
    """Phóng to quanh điểm p."""
    m = np.diag([k, k, k, 1.0])
    return dich(np.asarray(p, float)) @ m @ dich(-np.asarray(p, float))


def gian(a, b, a2, b2, ngang=1.0):
    """Khúc xương a→b chuyển sang a2→b2: xoay ít nhất có thể, dài ra hay co lại cho vừa, bề ngang nhân với ngang."""
    a, b, a2, b2 = (np.asarray(v, float) for v in (a, b, a2, b2))
    l, l2 = np.linalg.norm(b - a), max(np.linalg.norm(b2 - a2), 1e-4)
    u, v = (b - a) / l, (b2 - a2) / l2 if l2 > 1e-3 else (b - a) / l
    w, c = np.cross(u, v), float(u @ v)
    K = np.array([[0, -w[2], w[1]], [w[2], 0, -w[0]], [-w[1], w[0], 0]])
    R = np.eye(3) + K + K @ K / (1 + c) if c > -0.999 else np.diag([-1.0, -1.0, 1.0])
    m = np.eye(4)
    m[:3, :3] = R @ (np.eye(3) * ngang + np.outer(u, u) * (l2 / l - ngang))
    return dich(a2) @ m @ dich(-a)


def gan_nhat(P, bo, k=0.012):
    """Mỗi điểm thuộc bộ phận nào: bo là danh sách (các điểm tim, bán kính từng điểm). Trả về trọng số (n x số bộ phận), chỗ hai
    bộ phận nối nhau thì trộn dần trong khoảng k mét."""
    P = np.asarray(P, float)
    d = np.empty((len(P), len(bo)))
    for j, (q, r) in enumerate(bo):
        X = spline(q, 24)
        ban = np.interp(np.linspace(0, 1, 25), np.linspace(0, 1, len(r)), r)
        d[:, j] = np.min(np.stack([np.linalg.norm(P - x, axis=1) - q for x, q in zip(X, ban)]), 0)
    W = np.exp(-(d - d.min(1, keepdims=True)) / k)
    return W / W.sum(1, keepdims=True)


def ap(m, p):
    return m[:3, :3] @ np.asarray(p, float) + m[:3, 3]


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    t = np.asarray(t, float)
    if t.ndim == 1:
        t = t[:, None]
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


# ---------------------------------------------------------------- nhiễu
_T = np.random.default_rng(11).random((32, 32, 32)).astype(np.float32)


def noise(P, f=1.0, seed=0):
    """Nhiễu giá trị 0..1."""
    q = np.asarray(P, float) * f + seed * 7.31 + 100
    i = np.floor(q).astype(int)
    t = q - i
    t = t * t * (3 - 2 * t)
    r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (t[..., 0] if dx else 1 - t[..., 0]) * (t[..., 1] if dy else 1 - t[..., 1]) \
                    * (t[..., 2] if dz else 1 - t[..., 2])
                r = r + w * _T[(i[..., 0] + dx) & 31, (i[..., 1] + dy) & 31, (i[..., 2] + dz) & 31]
    return r


def fbm(P, f=1.0, octaves=4, seed=0):
    s, a, r = 0, 0.5, 0
    for o in range(octaves):
        r = r + a * noise(P, f * 2 ** o, seed + o)
        s += a
        a *= 0.5
    return r / s


def spline(points, n):
    """Catmull-Rom qua các điểm, n+1 mẫu."""
    p = np.asarray(points, float)
    if p.ndim == 1:
        p = p[:, None]
    m = len(p)
    if m == 1:
        return np.repeat(p, n + 1, 0)
    e = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    u = np.linspace(0, m - 1, n + 1)
    i = np.minimum(u.astype(int), m - 2)
    t = (u - i)[:, None]
    a, b, c, d = e[i], e[i + 1], e[i + 2], e[i + 3]
    return 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)


# ---------------------------------------------------------------- khối mềm
FAR = 9.0


class Soft:
    """Ghép khối cầu, ống, hộp bằng phép hợp mượt rồi xuất thành một lưới liền. sym=True: thêm bản đối xứng qua x."""

    def __init__(self, vox=0.008, k=0.04):
        self.vox, self.k, self.p = vox, k, []

    def _add(self, d, c, k, sym, op, c2=None, stain=0.0):
        d.update(stain=stain, col=col(c), col2=col(c2) if c2 is not None else None, k=self.k if k is None else k, op=op)
        self.p.append(d)
        if sym:
            m = dict(d)
            f = np.array([-1.0, 1, 1])
            if d["t"] == "ball" or d["t"] == "box":
                m["c"] = d["c"] * f
                m["R"] = np.diag(f) @ d["R"] @ np.diag(f)
            else:
                m["pts"] = d["pts"] * f
                if d["flat"] is not None:
                    m["flat"] = (d["flat"][0] * f, d["flat"][1])
            self.p.append(m)

    def ball(self, c, r, color, k=None, R=None, sym=False, op="add", stain=0.0):
        r = np.full(3, r, float) if np.isscalar(r) else np.asarray(r, float)
        self._add(dict(t="ball", c=np.asarray(c, float), r=r, R=np.eye(3) if R is None else R), color, k, sym, op, None, stain)

    def box(self, c, half, rnd, color, k=None, R=None, sym=False, op="add"):
        self._add(dict(t="box", c=np.asarray(c, float), r=np.asarray(half, float), rnd=rnd,
                       R=np.eye(3) if R is None else R), color, k, sym, op)

    def tube(self, pts, rad, color, k=None, n=None, flat=None, sym=False, op="add", c2=None,
             stain=0.0):
        """Ống qua các điểm với bán kính từng điểm. flat=(hướng, tỉ lệ): ép dẹt theo hướng đó."""
        m = len(pts)
        rad = np.full(m, rad, float) if np.isscalar(rad) else np.asarray(rad, float)
        n = (1 if m == 2 else (m - 1) * 5) if n is None else n
        P = spline(pts, n)
        r = np.maximum(spline(rad, n)[:, 0], 0.0008)
        if flat is not None:
            flat = (unit(flat[0]), flat[1])
        self._add(dict(t="tube", pts=P, rad=r, flat=flat), color, k, sym, op, c2, stain)

    def eye(self, c, r, gaze, iris, skin, open=0.62, tilt=12, lid=1.28, rim="#0c0a0a", rimw=None, sym=True, **o):
        """Mắt có mí: thêm gờ mí quanh nhãn cầu, khoét khe hình hạnh nhân, đặt nhãn cầu bên trong."""
        c, g = np.asarray(c, float), unit(gaze)
        a = unit(np.cross(g, [0, 0, 1.0]))
        b = np.cross(a, g)
        t = math.radians(tilt)
        a, b = math.cos(t) * a - math.sin(t) * b, math.cos(t) * b + math.sin(t) * a
        self.ball(c, r * lid, skin, k=r * 0.9, sym=sym)
        self.ball(c + g * r * 0.75, (r * 1.02, r * open, r * 1.3), rim, k=r * 0.22, R=np.stack([a, b, g], 1), sym=sym,
                  op="sub", stain=r * 0.45 if rimw is None else rimw)
        eye(c, r, gaze, iris, sym=sym, **o)

    @staticmethod
    def _seg(P, a, b, ra, rb, flat):
        ab = b - a
        L = max(float(ab @ ab), 1e-12)
        ap = P - a
        t = np.clip((ap @ ab) / L, 0, 1)
        v = ap - t[..., None] * ab
        if flat is None:
            return np.sqrt((v * v).sum(-1)) - (ra + (rb - ra) * t), t
        n, f = flat
        dn = v @ n
        v = v + ((1 / f - 1) * dn)[..., None] * n
        return (np.sqrt((v * v).sum(-1)) - (ra + (rb - ra) * t)) * (0.4 + 0.6 * f), t

    def _d(self, q, P):
        if q["t"] == "ball":
            v = (P - q["c"]) @ q["R"]
            k0 = np.sqrt(((v / q["r"]) ** 2).sum(-1))
            k1 = np.sqrt(((v / q["r"] ** 2) ** 2).sum(-1))
            return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
        if q["t"] == "box":
            v = np.abs((P - q["c"]) @ q["R"]) - (q["r"] - q["rnd"])
            return np.sqrt((np.maximum(v, 0) ** 2).sum(-1)) + np.minimum(v.max(-1), 0) - q["rnd"]
        raise ValueError

    def mesh(self, kind, paint=None, disp=None, name="Mem", relax=1, **mat):
        """Xuất lưới. paint(P, N, C) trả về C hoặc (C, phát sáng). disp(P, N) trả về độ dời theo pháp tuyến."""
        vox = self.vox
        lo, hi = np.full(3, 1e9), np.full(3, -1e9)
        for q in self.p:
            if q["op"] != "add":
                continue
            if q["t"] == "tube":
                r = q["rad"].max()
                a, b = q["pts"].min(0) - r, q["pts"].max(0) + r
            else:
                e = np.abs(q["R"]) @ q["r"]
                a, b = q["c"] - e, q["c"] + e
            lo, hi = np.minimum(lo, a), np.maximum(hi, b)
        pad = 4 * vox + 0.02
        lo, hi = lo - pad, hi + pad
        n = np.ceil((hi - lo) / vox).astype(int) + 1
        F = np.full(n, FAR, np.float32)
        ax = [lo[i] + np.arange(n[i]) * vox for i in range(3)]

        def block(a, b):
            i0 = np.clip(np.floor((a - lo) / vox).astype(int), 0, n)
            i1 = np.clip(np.ceil((b - lo) / vox).astype(int) + 1, 0, n)
            return tuple(slice(x, y) for x, y in zip(i0, i1))

        def grid(s):
            g = np.empty(tuple(x.stop - x.start for x in s) + (3,), np.float32)
            g[..., 0] = ax[0][s[0]][:, None, None]
            g[..., 1] = ax[1][s[1]][None, :, None]
            g[..., 2] = ax[2][s[2]][None, None, :]
            return g

        for q in self.p:
            m = q["k"] + 3 * vox
            if q["t"] == "tube":
                r = q["rad"].max()
                s = block(q["pts"].min(0) - r - m, q["pts"].max(0) + r + m)
                if min(x.stop - x.start for x in s) <= 0:
                    continue
                d = np.full(tuple(x.stop - x.start for x in s), FAR, np.float32)
                for a, b, ra, rb in zip(q["pts"][:-1], q["pts"][1:], q["rad"][:-1], q["rad"][1:]):
                    rr = max(ra, rb) + m
                    s2 = block(np.minimum(a, b) - rr, np.maximum(a, b) + rr)
                    s2 = tuple(slice(max(x.start, y.start), min(x.stop, y.stop)) for x, y in zip(s, s2))
                    if min(x.stop - x.start for x in s2) <= 0:
                        continue
                    v, _ = self._seg(grid(s2), a, b, ra, rb, q["flat"])
                    w = tuple(slice(y.start - x.start, y.stop - x.start) for x, y in zip(s, s2))
                    d[w] = np.minimum(d[w], v)
            else:
                e = np.abs(q["R"]) @ q["r"] + m
                s = block(q["c"] - e, q["c"] + e)
                if min(x.stop - x.start for x in s) <= 0:
                    continue
                d = self._d(q, grid(s))
            f, k = F[s], max(q["k"], 1e-5)
            if q["op"] == "add":
                h = np.maximum(k - np.abs(f - d), 0) / k
                F[s] = np.minimum(f, d) - h * h * k / 4
            else:
                h = np.maximum(k - np.abs(f + d), 0) / k
                F[s] = np.maximum(f, -d) + h * h * k / 4
        g = openvdb.FloatGrid(FAR)
        g.copyFromArray(np.minimum(F, 4 * vox))
        V, Q = _polys(g)
        V = V * vox + lo
        for _ in range(relax):
            V = _relax(V, Q)
        N = _normals(V, Q)
        C = self.colors(V)
        glow = np.zeros(len(V))
        if disp is not None:
            V = V + N * np.asarray(disp(V, N))[:, None]
            N = _normals(V, Q)
        if paint is not None:
            C = paint(V, N, C)
            if isinstance(C, tuple):
                C, glow = C
        for q in self.p:                        # viền màu quanh chỗ khoét (mí mắt, môi)
            if q["op"] == "sub" and q["stain"] > 0:
                if q["t"] == "tube":
                    d = np.min([self._seg(V, a, b, ra, rb, q["flat"])[0] for a, b, ra, rb in
                                zip(q["pts"][:-1], q["pts"][1:], q["rad"][:-1], q["rad"][1:])], 0)
                else:
                    d = self._d(q, V)
                C = mix(C, q["col"], smooth(q["stain"], q["stain"] * 0.25, d))
        return add_object(name, V, Q, C, glow, kind, **mat)

    def colors(self, V):
        best = np.full(len(V), 1e9)
        D, K = [], []
        for q in self.p:
            if q["op"] != "add":
                continue
            c = np.repeat(q["col"][None], len(V), 0)
            if q["t"] == "tube":
                d = np.full(len(V), 1e9)
                u = np.zeros(len(V))
                m = len(q["pts"]) - 1
                for i in range(m):
                    v, t = self._seg(V, q["pts"][i], q["pts"][i + 1], q["rad"][i], q["rad"][i + 1], q["flat"])
                    w = v < d
                    d = np.where(w, v, d)
                    u = np.where(w, (i + t) / m, u)
                if q["col2"] is not None:
                    c = mix(q["col"], q["col2"], u)
            else:
                d = self._d(q, V)
            D.append(d)
            K.append(c)
            best = np.minimum(best, d)
        W = 0
        C = 0
        for d, c in zip(D, K):
            w = np.exp(-(d - best) / (0.4 * self.k + 1e-3))[:, None]
            C = C + c * w
            W = W + w
        return C / W


def _polys(g):
    r = g.convertToQuads(0.0)
    return np.asarray(r[0], float), np.asarray(r[1], int)


def _relax(V, Q):
    S = np.zeros_like(V)
    W = np.zeros(len(V))
    for a, b in ((0, 1), (1, 2), (2, 3), (3, 0)):
        for i, j in ((a, b), (b, a)):
            for x in range(3):
                S[:, x] += np.bincount(Q[:, i], V[Q[:, j], x], len(V))
            W += np.bincount(Q[:, i], minlength=len(V))
    return V * 0.5 + 0.5 * S / np.maximum(W, 1)[:, None]


def _normals(V, Q):
    n = np.cross(V[Q[:, 2]] - V[Q[:, 0]], V[Q[:, 3 if Q.shape[1] > 3 else 1]] - V[Q[:, 1 if Q.shape[1] > 3 else 0]])
    if Q.shape[1] == 3:
        n = -n
    N = np.zeros_like(V)
    for c in range(Q.shape[1]):
        for x in range(3):
            N[:, x] += np.bincount(Q[:, c], n[:, x], len(V))
    return unit(N)


def add_object(name, V, F, C, glow, kind, flat_shade=False, **mat):
    """F: mảng (m, 4) hoặc danh sách mặt có số đỉnh khác nhau."""
    me = bpy.data.meshes.new(name)
    V = np.asarray(V, np.float32)
    if isinstance(F, np.ndarray):
        idx, start = F.ravel(), np.arange(len(F)) * F.shape[1]
    else:
        L = np.array([len(f) for f in F])
        idx, start = np.concatenate([np.asarray(f, int) for f in F]), np.concatenate([[0], np.cumsum(L)[:-1]])
    me.vertices.add(len(V))
    me.vertices.foreach_set("co", V.ravel())
    me.loops.add(len(idx))
    me.loops.foreach_set("vertex_index", idx.astype(np.int32))
    me.polygons.add(len(start))
    me.polygons.foreach_set("loop_start", start.astype(np.int32))
    me.update(calc_edges=True)
    me.validate()
    if not flat_shade:
        me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool))
    a = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    a.data.foreach_set("color", np.hstack([np.clip(C, 0, 1), np.ones((len(V), 1))]).astype(np.float32).ravel())
    a = me.attributes.new("Glow", "FLOAT", "POINT")
    a.data.foreach_set("value", np.broadcast_to(np.asarray(glow, np.float32), (len(V),)).copy())
    me.materials.append(material(kind, **mat))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob["_np"] = len(PARTS)
    PARTS.append(dict(ob=ob, V=V, F=F, C=np.clip(C, 0, 1), kind=kind))
    return PARTS[-1]


# ---------------------------------------------------------------- vật cứng
class Hard:
    """Gom sừng, vuốt, răng, lông vũ, lá, tinh thể, tấm giáp vào một lưới."""

    def __init__(self):
        self.V, self.F, self.C, self.G, self.n = [], [], [], [], 0

    def raw(self, V, F, C, glow=0.0):
        V = np.asarray(V, float)
        C = np.asarray(C, float)
        self.V.append(V)
        self.C.append(np.repeat(C[None], len(V), 0) if C.ndim == 1 else C)
        self.G.append(np.broadcast_to(np.asarray(glow, float), (len(V),)).copy())
        self.F += [[i + self.n for i in f] for f in F]
        self.n += len(V)

    def grid(self, X, C, glow=0.0, wrap=False, cap=False):
        """X: (nu, nv, 3), lưới mặt cong; wrap: khép vòng theo v."""
        nu, nv = X.shape[:2]
        F = []
        for i in range(nu - 1):
            for j in range(nv if wrap else nv - 1):
                a, b = i * nv + j, i * nv + (j + 1) % nv
                F.append((a, b, b + nv, a + nv))
        if cap:
            F.append(tuple(range(nv))[::-1])
            F.append(tuple((nu - 1) * nv + j for j in range(nv)))
        C = np.asarray(C, float)
        if C.ndim == 2:
            C = np.repeat(C, nv, 0)
        elif C.ndim == 3:
            C = C.reshape(-1, 3)
        g = np.asarray(glow, float)
        if g.ndim == 1 and len(g) == nu:
            g = np.repeat(g, nv)
        elif g.ndim == 2:
            g = g.ravel()
        self.raw(X.reshape(-1, 3), F, C, g)

    def tube(self, pts, rad, c1, c2=None, seg=14, n=20, flat=None, ridge=0.0, ridges=0, twist=0.0, glow=0.0,
             glow2=None):
        """Ống thuôn: sừng, vuốt, răng, cành. ridge/ridges: gờ vòng của sừng. flat=(hướng, tỉ lệ)."""
        P = spline(pts, n)
        r = np.maximum(spline(np.asarray(rad, float), n)[:, 0], 0.0004)
        T = unit(np.gradient(P, axis=0))
        ref = np.array([0, 0, 1.0]) if abs(T[0][2]) < 0.9 else np.array([1.0, 0, 0])
        A = np.empty_like(P)
        a = unit(np.cross(T[0], ref))
        for i in range(len(P)):
            a = unit(a - T[i] * (a @ T[i]))
            A[i] = a
        B = np.cross(T, A)
        u = np.linspace(0, 1, n + 1)
        if ridges:
            r = r * (1 + ridge * (np.abs(np.sin(u * ridges * math.pi)) - 0.5) * (1 - u ** 3))
        th = np.linspace(0, math.tau, seg, endpoint=False)[None] + (u * twist)[:, None]
        O = (np.cos(th)[..., None] * A[:, None] + np.sin(th)[..., None] * B[:, None]) * r[:, None, None]
        if flat is not None:
            f = unit(flat[0])
            O = O - (1 - flat[1]) * (O @ f)[..., None] * f
        c1 = col(c1)
        c2 = c1 if c2 is None else col(c2)
        self.grid(P[:, None] + O, mix(c1, c2, u ** 1.3), glow + ((glow2 if glow2 is not None else glow) - glow) * u,
                  wrap=True, cap=True)

    def ball(self, c, r, color, R=None, seg=24, rings=14, glow=0.0):
        r = np.full(3, r, float) if np.isscalar(r) else np.asarray(r, float)
        th = np.linspace(0.02, math.pi - 0.02, rings)
        ph = np.linspace(0, math.tau, seg, endpoint=False)
        X = np.stack([np.sin(th)[:, None] * np.cos(ph), np.sin(th)[:, None] * np.sin(ph),
                      np.repeat(np.cos(th)[:, None], seg, 1)], -1) * r
        if R is not None:
            X = X @ R.T
        self.grid((X + np.asarray(c, float))[:, ::-1], col(color), glow, wrap=True, cap=True)

    def blade(self, root, d, nrm, length, width, c1, c2, bend=0.0, camber=0.12, nu=9, nv=5, shape="feather", glow=0.0,
              edge=None, thick=0.0):
        """Phiến mỏng: lông vũ, lá, vây, cánh hoa. bend: độ cong về phía ngược nrm."""
        d = unit(d)
        nrm = unit(np.asarray(nrm, float) - d * (np.asarray(nrm, float) @ d))
        s = np.cross(d, nrm)
        u = np.linspace(0, 1, nu)
        v = np.linspace(-1, 1, nv)
        w = {"feather": np.minimum(1, (u + 0.08) * 6) ** 0.5 * np.sqrt(np.clip(1 - u ** 5, 0, 1)) * (0.75 + 0.25 * u),
             "leaf": np.sin(math.pi * np.clip(u, 0.02, 1) ** 0.75) ** 0.8,
             "petal": np.sin(math.pi * np.clip(u * 0.995, 0.02, 1) ** 1.5) ** 0.55,
             "spike": (1 - u) ** 0.8,
             "wide": np.sqrt(np.clip(1 - (2 * u - 1) ** 4, 0, 1))}[shape]
        X = (np.asarray(root, float) + d * (u * length)[:, None]
             - nrm * (bend * length * u ** 2)[:, None])[:, None] \
            + s * (w * width / 2)[:, None, None] * v[None, :, None] \
            - nrm * ((v ** 2)[None] * camber * width * w[:, None])[..., None]
        C = mix(col(c1), col(c2), u)[:, None].repeat(nv, 1)
        if edge is not None:
            C = C * (1 - (np.abs(v) > 0.8)[None, :, None]) + col(edge) * (np.abs(v) > 0.8)[None, :, None]
        else:
            C = C * (0.86 + 0.14 * np.abs(v))[None, :, None]
        self.grid(X, C, glow)
        if thick:
            self.grid((X - nrm * thick)[:, ::-1], C, glow)

    def crystal(self, root, d, length, r, c1, c2, sides=6, glow=0.0, glow2=None, spin=None):
        """Lăng trụ tinh thể có mũi nhọn, mặt phẳng."""
        d = unit(d)
        ref = np.array([0, 0, 1.0]) if abs(d[2]) < 0.9 else np.array([1.0, 0, 0])
        a = unit(np.cross(d, ref))
        b = np.cross(d, a)
        t0 = RNG.random() * 6 if spin is None else spin
        V, C, G, F = [], [], [], []
        c1, c2 = col(c1), col(c2)
        glow2 = glow if glow2 is None else glow2
        off = (RNG.random(2) - 0.5) * r * 0.5
        rings = [(0, 0.72), (0.16, 1.0), (0.68, 0.86)]
        P = [np.asarray(root, float) + d * (length * h)
             + (math.cos(t0 + math.tau * j / sides) * a + math.sin(t0 + math.tau * j / sides) * b) * r * s
             for h, s in rings for j in range(sides)]
        tip = np.asarray(root, float) + d * length + a * off[0] + b * off[1]
        hs = [h for h, _ in rings for _ in range(sides)] + [1.0]
        P.append(tip)
        faces = [(i * sides + j, i * sides + (j + 1) % sides, (i + 1) * sides + (j + 1) % sides, (i + 1) * sides + j)
                 for i in range(2) for j in range(sides)]
        faces += [(2 * sides + j, 2 * sides + (j + 1) % sides, 3 * sides) for j in range(sides)]
        faces.append(tuple(range(sides))[::-1])
        for f in faces:                         # tách đỉnh để cạnh sắc
            k = len(V)
            tint = 0.82 + 0.3 * RNG.random()
            for i in f:
                V.append(P[i])
                C.append(np.clip(mix(c1, c2, np.array([hs[i]]))[0] * tint, 0, 1))
                G.append(glow + (glow2 - glow) * hs[i])
            F.append(tuple(range(k, k + len(f))))
        self.raw(V, F, np.array(C), np.array(G))

    def rock(self, c, r, color, R=None, seed=0, cut=9, rough=0.12, res=1.0):
        """Tảng đá cạnh phẳng: khối cầu bị cắt bởi các mặt phẳng ngẫu nhiên."""
        g = np.random.default_rng(seed)
        r = np.full(3, r, float) if np.isscalar(r) else np.asarray(r, float)
        th = np.linspace(0.03, math.pi - 0.03, int(22 * res))
        ph = np.linspace(0, math.tau, int(34 * res), endpoint=False)
        X = np.stack([np.sin(th)[:, None] * np.cos(ph), np.sin(th)[:, None] * np.sin(ph),
                      np.repeat(np.cos(th)[:, None], len(ph), 1)], -1)
        X = np.sign(X) * np.abs(X) ** 0.72
        N = unit(g.normal(size=(cut + 6, 3)))
        N[:6] = np.vstack([np.eye(3), -np.eye(3)]) + g.normal(size=(6, 3)) * 0.12
        N = unit(N)
        for m, h in zip(N, g.uniform(0.74, 0.95, len(N))):
            s = X @ m - h
            X = X - np.maximum(s, 0)[..., None] * m
        X = X * (1 + rough * (fbm(X, 2.2, 3, seed) - 0.5))[..., None] * r
        cc = col(color) * (0.8 + 0.4 * fbm(X / r.max(), 3.0, 3, seed + 5))[..., None]
        if R is not None:
            X = X @ R.T
        self.grid((X + np.asarray(c, float))[:, ::-1], cc[:, ::-1], 0.0, wrap=True, cap=True)

    def lathe(self, prof, color, c=(0, 0, 0), R=None, seg=40, glow=0.0, squash=(1, 1)):
        """Tròn xoay quanh trục z: prof = [(bán kính, z)...], color: một màu hoặc màu từng mức."""
        p = np.asarray(prof, float)
        ph = np.linspace(0, math.tau, seg, endpoint=False)
        X = np.stack([p[:, :1] * np.cos(ph) * squash[0], p[:, :1] * np.sin(ph) * squash[1],
                      np.repeat(p[:, 1:], seg, 1)], -1)
        if R is not None:
            X = X @ R.T
        cc = np.array([col(x) for x in color]) if isinstance(color, (list, tuple)) and isinstance(color[0], str) \
            else col(color)
        self.grid(X + np.asarray(c, float), cc, glow, wrap=True)

    def dai(self, p, d, r, w, color, t=0.006, seg=48):
        """Đai kim loại ôm quanh một ống: tâm p, trục d, bán kính r (hoặc hai đầu), bề rộng w, có gờ hai mép."""
        r0, r1 = (r, r) if np.isscalar(r) else r
        z = unit(d)
        a = unit(np.cross(z, [0.0, 1, 0.1]))
        R = np.stack([a, np.cross(z, a), z], 1)
        f = lambda q: r0 + (r1 - r0) * (q + 0.5)
        pr = [(f(q) + e * t, q * w) for q, e in ((-0.5, -0.6), (-0.5, 1.0), (-0.42, 1.5), (-0.32, 1.0), (-0.27, 0.6), (0.27, 0.6), (0.32, 1.0), (0.42, 1.5), (0.5, 1.0), (0.5, -0.6))]
        self.lathe(pr, color, c=p, R=R, seg=seg)

    def slab(self, X, thick, color, glow=0.0):
        """Tấm giáp từ mặt lưới X (nu, nv, 3), dày thick về phía trong, viền kín."""
        du, dv = np.gradient(X, axis=0), np.gradient(X, axis=1)
        N = unit(np.cross(du, dv))
        Y = X - N * thick
        nu, nv = X.shape[:2]
        C = np.asarray(color, float) if not isinstance(color, str) else col(color)
        self.grid(X, C, glow)
        self.grid(Y[:, ::-1], C[:, ::-1] if C.ndim == 3 else C, glow)
        ring = [(i, 0) for i in range(nu)] + [(nu - 1, j) for j in range(1, nv)] \
            + [(i, nv - 1) for i in range(nu - 2, -1, -1)] + [(0, j) for j in range(nv - 2, 0, -1)]
        ii, jj = np.array(ring).T
        E = np.stack([X[ii, jj], Y[ii, jj]], 0)
        CC = np.stack([C[ii, jj]] * 2, 0) if C.ndim == 3 else C
        self.grid(E, CC, glow, wrap=True)

    def bien(self, f):
        """Biến đổi mọi đỉnh bằng f(V)."""
        self.V = [f(v) for v in self.V]
        return self

    def mirror(self):
        """Thêm bản đối xứng qua x của mọi thứ đang có."""
        n = self.n
        F = [[i + n for i in f[::-1]] for f in self.F]
        self.V += [v * np.array([-1.0, 1, 1]) for v in self.V]
        self.C += list(self.C)
        self.G += list(self.G)
        self.F += F
        self.n *= 2
        return self

    def join(self, other):
        self.V += other.V
        self.C += other.C
        self.G += other.G
        self.F += [[i + self.n for i in f] for f in other.F]
        self.n += other.n
        return self

    def mesh(self, kind, name="Cung", paint=None, **mat):
        if not self.V:
            return None
        V, C, G = np.vstack(self.V), np.vstack(self.C), np.concatenate(self.G)
        if paint is not None:
            C = paint(V, C)
        return add_object(name, V, self.F, C, G, kind, **mat)


def eye(c, r, gaze, iris, pupil=0.42, slit=False, sclera="#f4efe2", glow=0.0, iris_size=0.85, sym=True, rim="#120c0a"):
    """Mắt: cầu nhẵn, tròng tô theo góc lệch khỏi hướng nhìn."""
    th = np.linspace(0, math.pi, 40)
    ph = np.linspace(0, math.tau, 48, endpoint=False)
    for s in ((1, -1) if sym else (1,)):
        m = np.array([s, 1.0, 1.0])
        g = unit(np.asarray(gaze, float) * m)
        a = unit(np.cross(g, [0, 0, 1.0]))
        b = np.cross(a, g)
        D = np.cos(th)[:, None, None] * g + np.sin(th)[:, None, None] * (np.cos(ph)[:, None] * a
                                                                         + np.sin(ph)[:, None] * b)
        x, z = np.sin(th)[:, None] * np.cos(ph), np.sin(th)[:, None] * np.sin(ph)
        q = np.hypot(x / 0.32, z) if slit else np.hypot(x, z)
        ang = np.repeat(th[:, None], len(ph), 1)
        C = np.empty(ang.shape + (3,))
        C[:] = col(sclera)
        i = ang < iris_size
        ring = np.clip(ang / iris_size, 0, 1)[..., None]
        C[i] = (col(iris) * (1.25 - 0.75 * ring ** 3))[i]
        C[(ang > iris_size * 0.9) & (ang < iris_size * 1.08)] = col(rim)
        p = (q < math.sin(pupil)) & (ang < 1.5)
        C[p] = 0.004
        G = np.where(i & ~p, glow, 0.0)
        h = Hard()
        h.grid(np.asarray(c, float) * m + D * r, C, G, wrap=True)
        h.mesh("eye", "Mat")


def rai(part, n, seed=3):
    """Rải n điểm đều trên lưới Soft: (vị trí, pháp tuyến, màu)."""
    g = np.random.default_rng(seed)
    V, Q, C = np.asarray(part["V"], float), part["F"], part["C"]
    T = np.vstack([Q[:, [0, 1, 2]], Q[:, [0, 2, 3]]])
    A = np.linalg.norm(np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]), axis=1)
    t = g.choice(len(T), n, p=A / A.sum())
    w = g.dirichlet((1, 1, 1), n)[..., None]
    N = _normals(V, Q)
    return (V[T[t]] * w).sum(1), unit((N[T[t]] * w).sum(1)), (C[T[t]] * w).sum(1)


# ---------------------------------------------------------------- lông thú
def fur(part, count, length, flow, lift=0.35, radius=0.0011, clump=0.016, clumping=0.55, jitter=0.25, droop=0.12,
        tip=1.25, root=0.55, color=None, pts=5, seed=3):
    """Mọc lông trên một lưới Soft. length(P, N): độ dài từng gốc (<= 0 thì không mọc); flow(P): hướng nằm của lông."""
    g = np.random.default_rng(seed)
    V, Q, C = part["V"].astype(float), part["F"], part["C"]
    T = np.vstack([Q[:, [0, 1, 2]], Q[:, [0, 2, 3]]])
    n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    A = np.linalg.norm(n, axis=1)
    t = g.choice(len(T), count, p=A / A.sum())
    a, b = g.random(count), g.random(count)
    f = a + b > 1
    a[f], b[f] = 1 - a[f], 1 - b[f]
    W = np.stack([1 - a - b, a, b], 1)[..., None]
    P = (V[T[t]] * W).sum(1)
    VN = _normals(V, Q)
    N = unit((VN[T[t]] * W).sum(1))
    K = (C[T[t]] * W).sum(1)
    L = np.asarray(length(P, N), float) * g.uniform(0.7, 1.12, count)
    ok = L > 0.0015
    P, N, K, L = P[ok], N[ok], K[ok], L[ok]
    m = len(P)
    if color is not None:
        K = color(P, N, K)
    D = np.asarray(flow(P), float)
    D = np.broadcast_to(D, P.shape)
    D = unit(D - N * (D * N).sum(1, keepdims=True) + 1e-6)
    D = unit(D + g.normal(size=P.shape) * jitter)
    d0 = unit(D * (1 - lift) + N * lift)
    u = np.linspace(0, 1, pts)[None, :, None]
    X = P[:, None] + L[:, None, None] * (u * d0[:, None] + u ** 2 * (0.35 * (D - d0))[:, None]
                                         + u ** 2 * np.array([0, 0, -droop]))
    # chụm lông: kéo ngọn về giữa từng cụm
    lv = np.digitize(L, (0.012, 0.024, 0.05))
    cs = (clump * np.array([0.3, 0.5, 0.8, 1.15]))[lv]
    warp = np.stack([noise(P, 0.9 / clump, i + 20) for i in range(3)], 1) - 0.5
    cell = np.floor(P / cs[:, None] + warp * 2.2 + g.random(3)).astype(int)
    _, inv = np.unique(np.column_stack([cell, lv]), axis=0, return_inverse=True)
    inv = inv.ravel()
    clumping = (clumping * np.array([0.5, 0.75, 1.0, 1.1]))[lv][:, None, None]
    cnt = np.bincount(inv)
    tipc = np.stack([np.bincount(inv, X[:, -1, i]) / cnt for i in range(3)], 1)[inv]
    shade = (0.82 + 0.36 * g.random(len(cnt)))[inv]
    X = X + (u ** 1.5) * clumping * (tipc - X[:, -1])[:, None]
    cu = bpy.data.hair_curves.new("Long")
    cu.add_curves([pts] * m)
    cu.position_data.foreach_set("vector", X.astype(np.float32).ravel())
    s = np.linspace(0, 1, pts)
    r = cu.attributes.get("radius") or cu.attributes.new("radius", "FLOAT", "POINT")
    r.data.foreach_set("value", np.tile(radius * (1 - s ** 2 * 0.85), m).astype(np.float32))
    cc = K[:, None] * (root + (tip - root) * s[None, :, None]) * (shade * g.uniform(0.88, 1.12, m))[:, None, None]
    at = cu.attributes.new("Col", "FLOAT_COLOR", "POINT")
    at.data.foreach_set("color", np.concatenate([np.clip(cc, 0, 1), np.ones((m, pts, 1))], -1).astype(np.float32).ravel())
    at = cu.attributes.new("Glow", "FLOAT", "POINT")
    at.data.foreach_set("value", np.zeros(m * pts, np.float32))
    cu.materials.append(material("hair"))
    ob = bpy.data.objects.new("Long", cu)
    bpy.context.scene.collection.objects.link(ob)
    PARTS.append(dict(ob=ob, V=X.reshape(-1, 3), F=None, C=None, kind="hair"))
    return ob


def soi(X, radius, color, glow=0.0, name="Soi"):
    """Sợi tơ, sợi lông đặt tay: X (m, n, 3); radius: số, (m,), (n,) hoặc (m, n); color: màu, (m, 3) hoặc (m, n, 3)."""
    X = np.asarray(X, float)
    m, n = X.shape[:2]
    cu = bpy.data.hair_curves.new(name)
    cu.add_curves([n] * m)
    cu.position_data.foreach_set("vector", X.astype(np.float32).ravel())
    r = np.asarray(radius, float)
    r = r[:, None] if r.shape == (m,) and m != n else r
    a = cu.attributes.get("radius") or cu.attributes.new("radius", "FLOAT", "POINT")
    a.data.foreach_set("value", np.broadcast_to(r, (m, n)).astype(np.float32).ravel())
    c = col(color) if isinstance(color, str) else np.asarray(color, float)
    c = np.broadcast_to(c[:, None] if c.ndim == 2 else c, (m, n, 3))
    a = cu.attributes.new("Col", "FLOAT_COLOR", "POINT")
    a.data.foreach_set("color", np.concatenate([np.clip(c, 0, 1), np.ones((m, n, 1))], -1).astype(np.float32).ravel())
    a = cu.attributes.new("Glow", "FLOAT", "POINT")
    a.data.foreach_set("value", np.broadcast_to(np.asarray(glow, float), (m, n)).astype(np.float32).ravel())
    cu.materials.append(material("hair"))
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    PARTS.append(dict(ob=ob, V=X.reshape(-1, 3), F=None, C=None, kind="hair"))
    return ob


# ---------------------------------------------------------------- chất liệu
_MATS = {}


def material(kind, **o):
    key = (kind, tuple(sorted(o.items())))
    m = _MATS.get(key)
    try:
        if m is not None and m.name:
            return m
    except ReferenceError:
        pass
    m = bpy.data.materials.new(kind)
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    N, L = nt.nodes, nt.links
    b = next(x for x in N if x.type == "BSDF_PRINCIPLED")
    out = next(x for x in N if x.type == "OUTPUT_MATERIAL")
    at = N.new("ShaderNodeAttribute")
    at.attribute_name = "Col"
    gl = N.new("ShaderNodeAttribute")
    gl.attribute_name = "Glow"
    co = N.new("ShaderNodeTexCoord").outputs["Object"]

    def math_(op, a, c=None, clamp=False):
        x = N.new("ShaderNodeMath")
        x.operation = op
        x.use_clamp = clamp
        for i, v in enumerate((a, c)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                x.inputs[i].default_value = v
            else:
                L.new(v, x.inputs[i])
        return x.outputs[0]

    def nz(scale, detail=5, rough=0.6, stretch=None):
        x = N.new("ShaderNodeTexNoise")
        x.inputs["Scale"].default_value = scale
        x.inputs["Detail"].default_value = detail
        x.inputs["Roughness"].default_value = rough
        v = co
        if stretch:
            mp = N.new("ShaderNodeMapping")
            mp.inputs["Scale"].default_value = stretch
            L.new(co, mp.inputs["Vector"])
            v = mp.outputs[0]
        L.new(v, x.inputs["Vector"])
        return x.outputs[0]

    def vor(scale, feature="F1", rnd=1.0, warp=0.0):
        x = N.new("ShaderNodeTexVoronoi")
        x.feature = feature
        x.inputs["Scale"].default_value = scale
        x.inputs["Randomness"].default_value = rnd
        v = co
        if warp:
            nn = N.new("ShaderNodeTexNoise")
            nn.inputs["Scale"].default_value = scale * 0.8
            L.new(co, nn.inputs["Vector"])
            mm = N.new("ShaderNodeVectorMath")
            mm.operation = "MULTIPLY_ADD"
            L.new(nn.outputs["Color"], mm.inputs[0])
            mm.inputs[1].default_value = (warp,) * 3
            L.new(co, mm.inputs[2])
            v = mm.outputs[0]
        L.new(v, x.inputs["Vector"])
        return x.outputs["Distance"]

    def bump(h, strength, dist, prev=None):
        x = N.new("ShaderNodeBump")
        x.inputs["Strength"].default_value = strength
        x.inputs["Distance"].default_value = dist
        L.new(h, x.inputs["Height"])
        if prev is not None:
            L.new(prev, x.inputs["Normal"])
        return x.outputs[0]

    def ramp(f, a, c):
        x = N.new("ShaderNodeMapRange")
        x.inputs["From Min"].default_value, x.inputs["From Max"].default_value = a, c
        L.new(f, x.inputs["Value"])
        return x.outputs[0]

    def shade(f, lo, hi):
        """Màu thuộc tính nhân với lo..hi theo f."""
        x = N.new("ShaderNodeMapRange")
        x.inputs["To Min"].default_value, x.inputs["To Max"].default_value = lo, hi
        L.new(f, x.inputs["Value"])
        y = N.new("ShaderNodeVectorMath")
        y.operation = "SCALE"
        L.new(at.outputs["Color"], y.inputs[0])
        L.new(x.outputs[0], y.inputs["Scale"])
        return y.outputs[0]

    S = b.inputs
    base = at.outputs["Color"]
    emi, emi_s = at.outputs["Color"], gl.outputs["Fac"]
    rough, nrm = 0.6, None
    if kind == "skin":
        n1 = nz(o.get("scale", 40))
        nrm = bump(n1, 0.35, 0.004)
        base = shade(n1, 0.8, 1.2)
        rough = o.get("rough", 0.55)
        S["Subsurface Weight"].default_value = 0.08
        S["Subsurface Radius"].default_value = (0.02, 0.008, 0.005)
    elif kind == "under":
        base = shade(nz(30), 0.45, 0.7)
        rough = 0.9
    elif kind == "chitin":
        n1 = nz(o.get("scale", 55))
        nrm = bump(n1, 0.25, 0.003)
        base = shade(n1, 0.75, 1.2)
        nrm = bump(nz(o.get("scale", 55) * 4, 3, 0.7), o.get("grain", 0.0), 0.002, nrm)
        rough = o.get("rough", 0.28)
        S["Coat Weight"].default_value = o.get("coat", 0.45)
        S["Coat Roughness"].default_value = 0.18
    elif kind == "scale":
        s = o.get("scale", 60)
        v = vor(s, "DISTANCE_TO_EDGE", 0.55)
        h = ramp(v, 0.0, 0.16)
        nrm = bump(h, 0.6, 0.006)
        base = shade(h, 0.45, 1.12)
        rough = o.get("rough", 0.36)
        S["Coat Weight"].default_value = 0.25
    elif kind == "stone":
        n1, n2 = nz(o.get("scale", 9), 8, 0.62), nz(60, 4, 0.7)
        nrm = bump(n2, 0.4, 0.006, bump(n1, 0.6, 0.03))
        base = shade(n1, 0.5, 1.45)
        rough = 0.88
    elif kind == "bark":
        n1 = nz(o.get("scale", 16), 7, 0.65, (1, 1, 0.16))
        nrm = bump(nz(70, 3), 0.3, 0.004, bump(n1, 1.0, 0.035))
        base = shade(n1, 0.25, 1.65)
        rough = 0.9
    elif kind == "crystal":
        S["Transmission Weight"].default_value = o.get("trans", 0.35)
        S["IOR"].default_value = 1.45
        S["Coat Weight"].default_value = o.get("coat", 0.3)
        S["Coat Roughness"].default_value = 0.05
        base = shade(nz(11, 5, 0.65), 0.55, 1.35)
        rough = o.get("rough", 0.14)
        nrm = bump(nz(14, 3), 0.12, 0.01)
    elif kind == "horn":
        n1 = nz(22, 5, 0.6, (1, 1, 1))
        nrm = bump(n1, 0.3, 0.004)
        base = shade(n1, 0.7, 1.25)
        rough = o.get("rough", 0.38)
        S["Coat Weight"].default_value = 0.25
    elif kind == "bone":
        n1 = nz(26, 6, 0.65)
        nrm = bump(n1, 0.45, 0.006)
        base = shade(n1, 0.62, 1.22)
        rough = 0.62
    elif kind == "metal":
        n1 = nz(o.get("scale", 24), 6, 0.7)
        nrm = bump(n1, 0.18, 0.004)
        base = shade(n1, 0.7, 1.2)
        rough = o.get("rough", 0.36)
        S["Metallic"].default_value = o.get("metal", 0.85)
    elif kind == "cloth":
        n1 = nz(9, 4)
        nrm = bump(nz(220, 2), 0.3, 0.002, bump(n1, 0.4, 0.02))
        base = shade(n1, 0.6, 1.25)
        rough = 0.85
        S["Sheen Weight"].default_value = 0.3
    elif kind == "lava":
        s = o.get("scale", 9)
        v = vor(s, "DISTANCE_TO_EDGE", 1.0, 0.09)
        crack = math_("SUBTRACT", 1.0, ramp(v, 0.012, o.get("width", 0.07)), True)
        n1 = nz(22, 6, 0.65)
        nrm = bump(n1, 0.5, 0.008, bump(ramp(v, 0.0, 0.12), 0.9, 0.025))
        base = shade(n1, 0.5, 1.4)
        rough = 0.85
        if "nguoi" in o:                        # có đoạn kẽ nứt đã nguội
            crack = math_("MULTIPLY", crack, ramp(nz(o["nguoi"], 3, 0.5), 0.4, 0.62))
        hot = N.new("ShaderNodeValToRGB")
        hot.color_ramp.elements[0].color = (*col(o.get("c1", "#a01808")), 1)
        hot.color_ramp.elements[1].color = (*col(o.get("c2", "#ffb52e")), 1)
        if "c15" in o:
            hot.color_ramp.elements.new(o.get("giua", 0.55)).color = (*col(o["c15"]), 1)
        L.new(crack, hot.inputs[0])
        emi = hot.outputs[0]
        emi_s = math_("ADD", math_("MULTIPLY", crack, o.get("power", 5.0)), gl.outputs["Fac"])
    elif kind == "eye":
        rough = 0.08
        S["Coat Weight"].default_value = 1.0
        S["Coat Roughness"].default_value = 0.02
    elif kind == "leaf":
        rough = 0.5
        base = shade(nz(30), 0.75, 1.25)
        S["Subsurface Weight"].default_value = 0.0
    elif kind == "feather":
        n1 = nz(120, 3, 0.6)
        base = shade(n1, 0.75, 1.2)
        rough = 0.6
    elif kind == "hair":
        rough = 0.55
        S["Specular IOR Level"].default_value = 0.35
    elif kind == "ngoc":                        # ngọc, đan, hạt châu: vân cuộn bên trong, sáng từ lõi ra
        n1 = nz(o.get("scale", 3.0), 5, 0.6)
        w = vor(o.get("scale", 3.0) * 0.9, "SMOOTH_F1", 1.0, o.get("xoay", 0.5))
        x = N.new("ShaderNodeMix")
        x.data_type = "RGBA"
        L.new(ramp(math_("ADD", math_("MULTIPLY", n1, 0.8), math_("MULTIPLY", w, 0.6)), 0.38, 0.85), x.inputs[0])
        L.new(at.outputs["Color"], x.inputs[6])
        x.inputs[7].default_value = (*col(o.get("c2", "#ffffff")), 1)
        base = emi = x.outputs[2]
        lw = N.new("ShaderNodeLayerWeight")
        lw.inputs[0].default_value = 0.35
        core = math_("POWER", math_("SUBTRACT", 1.0, lw.outputs["Facing"], True), o.get("loi", 2.2))
        emi_s = math_("ADD", math_("MULTIPLY", core, o.get("power", 0.6)), gl.outputs["Fac"])
        rough = o.get("rough", 0.13)
        S["Subsurface Weight"].default_value = o.get("sss", 0.2)
        S["Subsurface Radius"].default_value = (0.06, 0.05, 0.05)
        S["Transmission Weight"].default_value = o.get("trans", 0.0)
        S["Coat Weight"].default_value = o.get("coat", 0.8)
        S["Coat Roughness"].default_value = 0.04
    elif kind == "kinh":                        # thuỷ tinh
        S["Transmission Weight"].default_value = 1.0
        S["IOR"].default_value = o.get("ior", 1.3)
        rough = o.get("rough", 0.03)
    elif kind == "su":                          # sứ tráng men
        rough = o.get("rough", 0.22)
        nrm = bump(nz(9, 3), 0.05, 0.02)
        S["Coat Weight"].default_value = 1.0
        S["Coat Roughness"].default_value = 0.05
        S["Subsurface Weight"].default_value = 0.08
        S["Subsurface Radius"].default_value = (0.03, 0.03, 0.03)
    elif kind == "glow":
        rough = 0.5
    elif kind == "flame":                       # chỉ phát sáng, không nhận nắng (nhận nắng thì bạc màu)
        x = N.new("ShaderNodeVectorMath")
        x.operation = "SCALE"
        L.new(at.outputs["Color"], x.inputs[0])
        x.inputs["Scale"].default_value = 0.12
        base = x.outputs[0]
        S["Specular IOR Level"].default_value = 0.0
    elif kind == "wet":
        rough = o.get("rough", 0.18)
        S["Coat Weight"].default_value = 0.6
    L.new(base, S["Base Color"])
    S["Roughness"].default_value = rough
    if nrm is not None:
        L.new(nrm, S["Normal"])
    L.new(emi, S["Emission Color"])
    L.new(emi_s, S["Emission Strength"])
    surf = b.outputs[0]
    if kind in ("membrane", "leaf", "flame", "ghost"):
        # mỏng, cho ánh sáng lọt qua
        tr = N.new("ShaderNodeBsdfTranslucent")
        L.new(base if kind == "flame" else at.outputs["Color"], tr.inputs[0])
        mx = N.new("ShaderNodeMixShader")
        mx.inputs[0].default_value = {"leaf": 0.3, "membrane": 0.35}.get(kind, 0.2)
        L.new(surf, mx.inputs[1])
        L.new(tr.outputs[0], mx.inputs[2])
        surf = mx.outputs[0]
        alpha = o.get("alpha", 1.0)
        if alpha < 1.0:
            tp = N.new("ShaderNodeBsdfTransparent")
            m2 = N.new("ShaderNodeMixShader")
            m2.inputs[0].default_value = alpha
            L.new(tp.outputs[0], m2.inputs[1])
            L.new(surf, m2.inputs[2])
            surf = m2.outputs[0]
    L.new(surf, out.inputs["Surface"])
    _MATS[key] = m
    return m
