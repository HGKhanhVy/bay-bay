# Bo dung cu dung hinh hard-surface dung chung (tach tu build_xf01.py).
import bpy, bmesh, math, os, sys
from math import sin, cos, pi, radians
from mathutils import Vector as V, Matrix
HERE = os.path.dirname(os.path.abspath(__file__))
RED, DARK, METAL, GLASS, GLOW, CORE, SEC, TEAM = range(8)
PRI = RED
# ------------------------------------------------------------ tien ich
def lerp(a, b, t): return a + (b - a) * t
def hermite(keys, x):
    """keys: [(x, v0, v1..)] tang dan theo x; noi suy muot, khong vot lo."""
    if x <= keys[0][0]: return keys[0][1:]
    if x >= keys[-1][0]: return keys[-1][1:]
    i = next(i for i in range(len(keys) - 1) if keys[i][0] <= x <= keys[i + 1][0])
    a, b = keys[i], keys[i + 1]; h = b[0] - a[0]; t = (x - a[0]) / h; out = []
    def slope(j, k):
        if j == 0 or j == len(keys) - 1:
            p, q = (0, 1) if j == 0 else (j - 1, j)
            return (keys[q][k] - keys[p][k]) / (keys[q][0] - keys[p][0])
        l = (keys[j][k] - keys[j-1][k]) / (keys[j][0] - keys[j-1][0]); r = (keys[j+1][k] - keys[j][k]) / (keys[j+1][0] - keys[j][0])
        return 0 if l * r <= 0 else 2 * l * r / (l + r)
    for k in range(1, len(a)):
        m0, m1 = slope(i, k) * h, slope(i + 1, k) * h
        out.append((2*t**3-3*t*t+1)*a[k] + (t**3-2*t*t+t)*m0 + (-2*t**3+3*t*t)*b[k] + (t**3-t*t)*m1)
    return out
def linear(keys, x):
    if x <= keys[0][0]: return keys[0][1]
    for a, b in zip(keys, keys[1:]):
        if x <= b[0]: return lerp(a[1], b[1], (x - a[0]) / (b[0] - a[0]))
    return keys[-1][1]

class Part:
    def __init__(s, pivot=(0, 0, 0), parent=None): s.v, s.f, s.m, s.b, s.pivot, s.parent = [], [], [], [], V(pivot), parent
    def add(s, verts, faces, mats, bev=.012):
        verts = [V(p) for p in verts]; c = sum(verts, V()) / len(verts); vol = 0
        for f in faces:
            for i in range(1, len(f) - 1): vol += (verts[f[0]] - c).dot((verts[f[i]] - c).cross(verts[f[i+1]] - c))
        if vol < 0: faces = [tuple(reversed(f)) for f in faces]
        o = len(s.v); s.v += verts; s.f += [tuple(i + o for i in f) for f in faces]
        s.m += mats if isinstance(mats, list) else [mats] * len(faces); s.b += [bev] * len(faces)

def loft(p, rings, mats, cap0=True, cap1=True, bev=.012, capm=None):
    n = len(rings[0]); v = [q for r in rings for q in r]; f = []; m = []
    for i in range(len(rings) - 1):
        for j in range(n):
            k = (j + 1) % n; f.append((i*n+j, i*n+k, (i+1)*n+k, (i+1)*n+j)); m.append(mats[i] if isinstance(mats, list) else mats)
    if cap0: f.append(tuple(reversed(range(n)))); m.append(m[0] if capm is None else capm)
    if cap1: f.append(tuple((len(rings)-1)*n + j for j in range(n))); m.append(m[-2] if capm is None else capm)
    p.add(v, f, m, bev)
def lathe(p, prof, center, segs, mats, axis="Y", closed=False, bev=.01, phase=0, scale=(1, 1)):
    """prof [(ban kinh, vi tri doc truc)]. closed: noi diem cuoi ve diem dau (vanh rong)."""
    c = V(center); rings = []
    for r, h in prof:
        ring = []
        for i in range(segs):
            a = phase + 2 * pi * i / segs; x, z = r * cos(a) * scale[0], r * sin(a) * scale[1]
            ring.append(c + (V((x, h, z)) if axis == "Y" else V((x, z, h))))
        rings.append(ring)
    if closed: rings.append(rings[0])
    if closed:
        n = segs; R = rings[:-1]; k = len(R); v = [q for r in R for q in r]; f = []; m = []
        for i in range(k):
            for j in range(n):
                f.append((i*n+j, i*n+(j+1)%n, ((i+1)%k)*n+(j+1)%n, ((i+1)%k)*n+j)); m.append(mats[i] if isinstance(mats, list) else mats)
        # huong mat: vanh rong can tinh tich phan quanh tam, van dung vi luoi kin
        p.add(v, f, m, bev)
    else: loft(p, rings, mats, bev=bev)
def patch(p, S, quad, nu=1, nv=1, top=.03, base=-.03, mat=RED, bev=.012, closed=False):
    """Tam giap om theo be mat tham so S(u,v)->(diem, huong ngoai). quad: 4 goc (u,v)."""
    e = .02; T = []; B = []
    for i in range(nu + 1):
        for j in range(nv + 1):
            s, t = i / nu, j / nv
            u, w = [lerp(lerp(quad[0][k], quad[1][k], s), lerp(quad[3][k], quad[2][k], s), t) for k in (0, 1)]
            q, o = S(u, w); n = (S(u + e, w)[0] - S(u - e, w)[0]).cross(S(u, w + e)[0] - S(u, w - e)[0])
            n = o.normalized() if n.length < 1e-9 else n.normalized()
            if n.dot(o) < 0: n = -n
            T.append(q + n * top); B.append(q + n * base)
    N = len(T); g = lambda i, j: i * (nv + 1) + j; f = []
    for i in range(nu):
        for j in range(nv):
            a = (g(i, j), g(i+1, j), g(i+1, j+1), g(i, j+1)); f.append(a)
            if closed: f.append(tuple(N + x for x in reversed(a)))
    rim = [g(i, 0) for i in range(nu)] + [g(nu, j) for j in range(nv)] + [g(i, nv) for i in range(nu, 0, -1)] + [g(0, j) for j in range(nv, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]): f.append((b, a, N + a, N + b))
    p.add(T + B, f, mat, bev)
def prism(p, poly, zt, zb, mat=RED, bev=.012, sidemat=None):
    """Da giac (x,y) day len giua hai ham cao do."""
    n = len(poly); zt = zt if callable(zt) else (lambda x, y, k=zt: k); zb = zb if callable(zb) else (lambda x, y, k=zb: k)
    v = [(x, y, zt(x, y)) for x, y in poly] + [(x, y, zb(x, y)) for x, y in poly]
    f = [tuple(range(n)), tuple(reversed(range(n, 2*n)))] + [((i+1) % n, i, n+i, n+(i+1) % n) for i in range(n)]
    p.add(v, f, [mat, mat] + [mat if sidemat is None else sidemat] * n, bev)
def tube(p, pts, r, mat, seg=6, bev=0):
    pts = [V(q) for q in pts]; rings = []
    for i, q in enumerate(pts):
        d = (pts[min(i+1, len(pts)-1)] - pts[max(i-1, 0)]).normalized(); a = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((1, 0, 0))).normalized(); b = d.cross(a)
        rings.append([q + a * r * cos(2*pi*k/seg) + b * r * sin(2*pi*k/seg) for k in range(seg)])
    loft(p, rings, mat, bev=bev)
def inset(poly, k, c=None):
    c = c or (sum(q[0] for q in poly) / len(poly), sum(q[1] for q in poly) / len(poly))
    return [(lerp(x, c[0], k), lerp(y, c[1], k)) for x, y in poly]

