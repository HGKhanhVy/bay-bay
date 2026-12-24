# XF-01 Crimson Falcon (SKY BANG) - sinh toan bo model bang code.
# Chay: blender -b --factory-startup -P build_xf01.py -- [thu_muc_anh] [ten_view,ten_view]
# He truc Blender: mui +Y, len +Z, ben phai +X. 1 unit = 1 m.
import bpy, bmesh, math, os, sys
from math import sin, cos, pi, radians
from mathutils import Vector as V, Matrix
HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SHOTS = ARGS[0] if ARGS else None
NAME = "XF_01_CrimsonFalcon"
DIM = V((9, 12, 3))
RED, DARK, METAL, GLASS, GLOW, CORE = range(6)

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
P = {}
def part(n, *a, **k): P[n] = Part(*a, **k); return P[n]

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

# ------------------------------------------------------------ be mat goc
BODY = [ # y, nua rong, z song canh, z dinh, z day
 (-5.45,.16,.07,.17,-.04),(-4.5,.42,.08,.36,-.28),(-3,.78,.10,.58,-.48),(-1.5,.94,.12,.70,-.58),(0,.95,.12,.74,-.62),(1,.86,.09,.70,-.60),
 (2,.74,.05,.61,-.55),(3,.60,-.01,.46,-.49),(4,.42,-.09,.24,-.42),(5,.215,-.19,-.02,-.36),(5.6,.09,-.26,-.18,-.35),(6,.012,-.325,-.315,-.34)]
def half(y):
    w, zc, zt, zb = hermite(BODY, y); ws = lerp(zc, zt, .60)
    return [(0, zt), (.34*w, zt-.03*w), (.76*w, ws), (w, zc), (.95*w, zc-.12*(zc-zb)), (.52*w, zb+.03*w), (0, zb)]
def body(side):
    def S(y, t):
        m = -1 if t < 0 else 1; t = abs(t); h = half(y); i = min(int(t), 5); a, b = h[i], h[i+1]; k = t - i
        x, z = lerp(a[0], b[0], k), lerp(a[1], b[1], k); zc = hermite(BODY, y)[1]
        return V((side*m*x, y, z)), V((side*m*x, 0, (z - zc) * 1.4 + (.001 if t < 3 else -.001)))
    return S
HUMP = [ # y, nua rong, cao, z chan
 (-4.2,.03,.03,.36),(-2.6,.13,.17,.52),(-1,.21,.29,.60),(.4,.29,.40,.60),(1.3,.345,.47,.565),(2.1,.36,.47,.49),(2.9,.29,.36,.36),(3.5,.18,.20,.23),(4.0,.05,.045,.15)]
def hump(y, a):
    w, h, z = hermite(HUMP, y); ca, sa = cos(a), sin(a); f = lambda q: math.copysign(abs(q) ** .82, q)
    return V((w * f(ca), y, z + h * f(sa))), V((ca, 0, sa))
NAC = [(-2.4,.93,.65,.65,2.0),(-1.2,.94,.59,.60,2.8),(0,.98,.53,.54,4),(1,1.02,.46,.48,5),(2,1.05,.41,.45,6)]
def nac(side, k=1.0):
    def S(y, a, shear=True):
        cx, w, h, n = hermite(NAC, y); c, s = cos(a), sin(a); f = lambda q: math.copysign(abs(q) ** (2 / n), q)
        dx, dz = k * w * f(c), k * h * f(s); sh = max(0, min(1, (y - .6) / 1.4)) if shear else 0
        return V((side * (cx + dx), y + sh * (.42 * dz / h - .30 * dx / w), .10 + dz)), V((side * c, 0, s))
    return S
ENG = [(-5.0,.63),(-4.5,.68),(-3.6,.725),(-2.7,.71),(-2.2,.655)]
EX = .93; EZ = .10
def eng(side):
    def S(y, a):
        r = hermite(ENG, y)[0]; return V((side * (EX + r * cos(a)), y, EZ + r * sin(a))), V((side * cos(a), 0, sin(a)))
    return S
WLE = [(1.45,.38),(2.25,.08),(2.7,-.42),(3.2,-1.25),(4.5,-3.95)]; WTE = [(1.45,-1.85),(2.6,-2.35),(3.6,-3.25),(4.5,-4.15)]
WZ = [(1.45,.13),(2.3,.18),(3.2,.09),(4.5,-.22)]; WT = [(1.45,.20),(2.3,.18),(3.4,.11),(4.5,.035)]
TAU = [(0,.0),(.06,.55),(.28,1),(.6,.9),(.92,.42),(1,.14)]
def wing(side, up=1):
    def S(x, c):
        return V((side * x, lerp(linear(WLE, x), linear(WTE, x), c), linear(WZ, x) + up * linear(WT, x) / 2 * linear(TAU, c))), V((0, 0, up))
    return S
FD = V((.40, 0, .917)); FN = V((.917, 0, -.40)); FB = V((1.17, 0, .72)); FSPAN = 1.40
def fin(side, out=1):
    def S(s, c):
        le, te = lerp(-2.95, -4.95, s), lerp(-4.70, -5.62, s); q = FB + FD * (s * FSPAN) + FN * (out * lerp(.13, .035, s) / 2 * linear(TAU, c)); q.y = lerp(le, te, c); q.x *= side
        n = FN * out; return q, V((n.x * side, 0, n.z))
    return S
SEG = [(1, "Right", "R"), (-1, "Left", "L")]

# ------------------------------------------------------------ BODY (khung toi) + ARMOR
bd = part("Body"); ar = part("Armor")
ys = [-5.45,-5,-4.5,-3.75,-3,-1.5,0,1,1.5,2,2.5,3,3.5,4,4.5,5,5.3,5.6,5.85,6]
loft(bd, [[V((x, y, z)) for x, z in half(y)] + [V((-x, y, z)) for x, z in half(y)[-2:0:-1]] for y in ys], DARK, bev=.012)
# song lung noi tiep buong lai
def humpring(y, k=1.0, n=14): return [V((0, y, hermite(HUMP, y)[2])) + (hump(y, pi * i / n)[0] - V((0, y, hermite(HUMP, y)[2]))) * k for i in range(n + 1)] 
loft(bd, [humpring(y) for y in (-4.2,-3.4,-2.6,-1.8,-1,-.3,.4,.9,1.32)], DARK, bev=0)
for y0, y1 in ((1.18,.42),(.36,-.55),(-.61,-1.55)):
    for a0, a1 in ((.16,.95),(pi-.95,pi-.16)): patch(ar, hump, [(y0-.06,a0),(y1-.10,a0),(y1,a1),(y0,a1)], 2, 4, .022, -.02)
patch(ar, hump, [(1.18,1.05),(-.55,1.15),(-.55,pi-1.15),(1.18,pi-1.05)], 4, 4, .03, -.02, DARK)
patch(ar, hump, [(-1.62,.3),(-3.5,.45),(-3.5,pi-.45),(-1.62,pi-.3)], 4, 6, .02, -.02)
for i in range(4): patch(bd, hump, [(.95-i*.2,1.25),(.87-i*.2,1.25),(.87-i*.2,pi-1.25),(.95-i*.2,pi-1.25)], 1, 2, .05, 0, METAL, .006)
patch(bd, hump, [(.02,1.4),(-.5,1.45),(-.5,pi-1.45),(.02,pi-1.4)], 1, 2, .042, 0, GLOW, .005)

for sd, LR, lr in SEG:
    S = body(sd)
    # mui: mo chim nhon
    patch(ar, S, [(5.93,.04),(4.95,.05),(4.75,1.95),(5.90,1.95)], 4, 2, .012, -.02, RED, .004)
    patch(ar, S, [(5.93,2.04),(4.55,2.04),(4.75,2.93),(5.90,2.93)], 4, 1, .012, -.02, RED, .004)
    patch(ar, S, [(5.93,3.1),(4.62,3.1),(4.5,5.9),(5.90,5.9)], 4, 3, .010, -.02, METAL, .004)
    # "mat" chim ung phat sang
    patch(bd, S, [(4.50,2.16),(3.72,2.42),(3.55,2.86),(4.36,2.60)], 3, 1, .018, -.02, GLOW, .005)
    # tam giap hai ben buong lai
    patch(ar, S, [(4.88,.05),(4.12,.05),(4.02,1.1),(4.68,1.95)], 2, 2, .026)
    patch(ar, S, [(4.60,1.35),(3.05,1.25),(2.75,1.95),(4.05,1.95)], 4, 1, .032)
    patch(ar, S, [(3.98,2.05),(2.68,2.05),(2.45,2.95),(3.42,2.95)], 3, 1, .034)
    patch(ar, S, [(2.98,1.25),(1.55,1.25),(1.45,1.95),(2.68,1.95)], 3, 1, .036)
    patch(ar, S, [(2.60,2.05),(1.35,2.05),(1.35,2.95),(2.37,2.95)], 3, 1, .044)
    patch(ar, S, [(1.47,1.25),(-.2,1.25),(-.2,1.95),(1.37,1.95)], 3, 1, .036)
    for i in range(5): patch(bd, S, [(1.22-i*.16,2.2),(1.14-i*.16,2.2),(1.04-i*.16,2.8),(1.12-i*.16,2.8)], 1, 1, .035, -.01, METAL, .006)
    # suon duoi va bung
    patch(ar, S, [(4.42,3.1),(3.2,3.1),(2.9,4.95),(4.15,4.95)], 3, 2, .022, -.03, RED)
    patch(ar, S, [(3.12,3.1),(1.7,3.1),(1.5,4.95),(2.82,4.95)], 3, 2, .022, -.03, DARK)
    patch(ar, S, [(4.42,5.06),(2.9,5.06),(2.7,5.95),(4.42,5.95)], 3, 1, .02, -.03, DARK)
    patch(ar, S, [(2.8,5.06),(1.4,5.06),(1.4,5.95),(2.6,5.95)], 3, 1, .02, -.03, RED)
    patch(ar, S, [(-2.45,5.06),(-4.4,5.06),(-4.4,5.95),(-2.45,5.95)], 3, 1, .02, -.03, RED)
    patch(ar, S, [(-3.4,.75),(-5.3,.4),(-5.3,2.6),(-3.4,2.2)], 4, 3, .025, -.03, RED)
    # khoang hut gio + vo than dong co
    N = nac(sd); A = [2 * pi * i / 24 for i in range(24)]
    nys = [-2.4,-1.8,-1.2,0,1,1.5,2]
    rings = [[N(y, a)[0] for a in A] for y in nys]; I = lambda k, y: [nac(sd, k)(2, a)[0] + V((0, y, 0)) for a in A]
    rings += [I(1.03, .06), I(.96, .10), I(.86, .02), I(.80, -.35), I(.78, -1.0)]
    loft(bd, rings, [DARK]*5 + [DARK, METAL, METAL, METAL, DARK, DARK], cap1=True, bev=0)
    cx = sd * 1.05
    for i in range(7): # canh quat hut gio
        a = 2*pi*i/7; r0, r1 = .07, .31; d = V((cos(a), 0, sin(a))); t = V((-sin(a), 0, cos(a))); c = V((cx, 1.12, .10))
        q = [c+d*r0-t*.02+V((0,.05,0)), c+d*r0+t*.03-V((0,.05,0)), c+d*r1+t*.10-V((0,.05,0)), c+d*r1-t*.06+V((0,.05,0))]
        bd.add(q + [w + V((0, .015, 0)) for w in q], [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)], METAL, 0)
    lathe(bd, [(.10,1.05),(.10,1.18),(.05,1.30),(.01,1.36)], (cx, 0, .10), 12, METAL, bev=0)
    a = lambda d: radians(d)
    patch(ar, N, [(1.86,a(48)),(.62,a(48)),(.45,a(132)),(1.86,a(132))], 3, 4, .034)
    patch(ar, N, [(.54,a(48)),(-.85,a(50)),(-1.0,a(128)),(.37,a(132))], 4, 4, .044)
    patch(ar, N, [(-.94,a(50)),(-2.2,a(48)),(-2.2,a(132)),(-1.09,a(128))], 3, 5, .034)
    patch(ar, N, [(1.86,a(-38)),(.9,a(-38)),(.62,a(38)),(1.86,a(38))], 3, 4, .034)
    patch(ar, N, [(-.98,a(16)),(-2.2,a(16)),(-2.2,a(44)),(-.98,a(44))], 2, 3, .030, mat=DARK)
    patch(ar, N, [(.4,a(-132)),(-2.1,a(-132)),(-2.1,a(-50)),(.4,a(-50))], 3, 3, .03, mat=DARK)
    patch(ar, N, [(1.8,a(-132)),(.5,a(-132)),(.5,a(-50)),(1.8,a(-50))], 2, 3, .03, mat=RED)
    # glove: hai ban kep giu goc canh xoay
    m = lambda poly: [(sd * x, y) for x, y in poly]
    for zt, zb, mt in ((.335,.255,RED),(.015,-.065,DARK)):
        prism(ar, m([(1.25,1.72),(1.56,1.42),(2.02,.52),(2.10,-.55),(1.86,-1.25),(1.25,-1.62)]), zt, zb, mt, .016)
    prism(bd, m([(1.25,1.60),(1.53,1.34),(1.96,.50),(1.25,.44)]), .26, 0, DARK, .01)
    prism(bd, m([(1.565,1.36),(1.60,1.36),(2.02,.50),(1.97,.50)]), .19, .09, GLOW, .004)
    prism(ar, m([(1.50,1.02),(1.66,.96),(1.86,.42),(1.90,-.10),(1.50,-.10)]), .37, .32, DARK, .012)
    H = (sd * 1.72, -.55)
    lathe(bd, [(.27,.30),(.27,.375),(.22,.40),(.19,.40),(.17,.365),(.10,.365),(.10,.41),(.04,.42)], (*H, 0), 16, [DARK,METAL,METAL,DARK,DARK,METAL,METAL], "Z", bev=.006)
    lathe(bd, [(.22,-.02),(.22,-.10),(.16,-.13),(.05,-.13)], (*H, 0), 16, METAL, "Z", bev=.006)
    for i in range(6): lathe(bd, [(.022,.37),(.022,.415)], (H[0] + .245*cos(i*pi/3), H[1] + .245*sin(i*pi/3), 0), 6, METAL, "Z", bev=0)

# ------------------------------------------------------------ COCKPIT
cp = part("Cockpit", (0, 2.4, .5))
cy = [1.28,1.6,1.95,2.3,2.65,2.95,3.25,3.5,3.75,3.98]
loft(cp, [humpring(y, 1.0, 16) for y in cy], GLASS, bev=0)
for y, w in ((1.30,.10),(2.02,.05),(2.98,.05)): patch(cp, hump, [(y+w,.05),(y-w,.05),(y-w,pi-.05),(y+w,pi-.05)], 1, 12, .020, -.01, DARK if w < .06 else METAL, .006)
for a0, a1 in ((.0,.20),(pi-.20,pi)): patch(cp, hump, [(3.95,a0),(1.25,a0),(1.25,a1),(3.95,a1)], 7, 1, .018, -.02, DARK, .006)
patch(cp, hump, [(3.97,.1),(3.62,.1),(3.52,pi-.1),(3.97,pi-.1)][0:1] + [(3.60,.1),(3.60,pi-.1),(3.97,pi-.1)], 2, 10, .018, -.02, DARK, .006)

# ------------------------------------------------------------ CANH
for sd, LR, lr in SEG:
    w = part("Wing_" + LR, (sd * 1.72, -.55, .13)); U, L = wing(sd), wing(sd, -1)
    xs = [1.45,1.85,2.25,2.48,2.7,2.95,3.2,3.6,4.05,4.5]; cs = [0,.06,.28,.6,.92,1]
    loft(w, [[U(x, c)[0] for c in cs] + [L(x, c)[0] for c in reversed(cs[1:])] for x in xs], DARK, bev=.008)
    # mep truoc kim loai
    for x0, x1, n in ((2.10,2.72,4),(2.76,3.52,4),(3.56,4.42,3)):
        for F in (U, L): patch(w, F, [(x0,.012),(x1,.012),(x1,.10),(x0,.10)], n, 2, .012, -.012, METAL, .005)
    # giap tren: 3 lop chong len nhau
    patch(w, U, [(2.14,.13),(2.74,.13),(2.86,.50),(2.14,.42)], 3, 2, .030)
    patch(w, U, [(2.80,.13),(3.55,.13),(3.62,.55),(2.92,.50)], 3, 2, .026)
    patch(w, U, [(3.61,.13),(4.36,.13),(4.32,.62),(3.68,.55)], 3, 2, .020)
    patch(w, U, [(1.95,.55),(2.86,.56),(2.90,.86),(1.95,.86)], 3, 2, .040)
    patch(w, U, [(2.94,.56),(3.66,.61),(3.62,.86),(2.98,.86)], 3, 2, .034, mat=DARK)
    patch(w, U, [(3.73,.62),(4.28,.68),(4.20,.88),(3.70,.86)], 2, 2, .022)
    patch(w, U, [(2.10,.905),(3.85,.905),(3.85,.955),(2.10,.955)], 8, 1, .022, -.02, GLOW, .004)
    patch(w, U, [(2.30,.22),(2.62,.22),(2.68,.36),(2.30,.33)], 2, 1, .048, .02, DARK, .008)
    for i in range(4): patch(w, U, [(2.10+i*.13,.62),(2.17+i*.13,.62),(2.17+i*.13,.79),(2.10+i*.13,.79)], 1, 1, .062, .03, DARK, .006)
    # duoi canh
    patch(w, L, [(2.14,.14),(3.10,.14),(3.10,.82),(2.14,.82)], 4, 2, .02, mat=RED)
    patch(w, L, [(3.18,.14),(4.30,.14),(4.15,.82),(3.18,.82)], 4, 2, .016, mat=DARK)
    # long vu co khi: cac la canh xep lop o mep sau
    for i, (x, dx, ov) in enumerate(((1.78,.74,.55),(2.44,.72,.70),(3.08,.66,.82),(3.66,.52,.72))):
        te = lambda q: linear(WTE, q); z = lambda q, _y, k=0: linear(WZ, abs(q)) + k
        poly = [(x, te(x) + .30), (x + dx*.92, te(x + dx*.92) + .34), (x + dx*1.10, te(x + dx) - ov*.62), (x + dx*.98, te(x + dx) - ov), (x + .10, te(x) - .14)]
        poly = [(sd * a, b) for a, b in poly]; h = -.012 * i
        prism(w, poly, lambda a, b, h=h: z(a, b, .030 + h), lambda a, b, h=h: z(a, b, -.030 + h), DARK, .010)
        q = inset(poly, .20, (poly[3][0] * .45 + poly[0][0] * .55, poly[3][1] * .45 + poly[1][1] * .55))
        prism(w, q, lambda a, b, h=h: z(a, b, .052 + h), lambda a, b, h=h: z(a, b, .0 + h), RED if i % 2 == 0 else METAL, .008)
    # dau canh nhon
    t = [(4.02,-2.98),(4.5,-3.95),(4.5,-4.55),(4.30,-4.02),(4.10,-3.72)]
    prism(w, [(sd*a, b) for a, b in t], lambda a, b: linear(WZ, abs(a)) + .045, lambda a, b: linear(WZ, abs(a)) - .045, METAL, .010)

# ------------------------------------------------------------ CANH DUOI
for sd, LR, lr in SEG:
    s = part("Stabilizer_" + LR, (sd * FB.x, -3.95, FB.z)); O, I_ = fin(sd), fin(sd, -1); cs = [0,.06,.28,.6,.92,1]
    loft(s, [[O(k, c)[0] for c in cs] + [I_(k, c)[0] for c in reversed(cs[1:])] for k in (-.06, .35, .7, 1)], DARK, bev=.008)
    for F in (O, I_):
        patch(s, F, [(.10,.012),(.97,.012),(.97,.10),(.10,.10)], 3, 2, .010, -.01, METAL, .004)
        patch(s, F, [(.12,.14),(.46,.14),(.40,.88),(.12,.88)], 2, 3, .022)
        patch(s, F, [(.50,.14),(.94,.14),(.90,.60),(.485,.42)], 2, 2, .018)
        patch(s, F, [(.475,.50),(.89,.67),(.86,.90),(.43,.90)], 2, 2, .014, mat=DARK)
        patch(s, F, [(.10,.915),(.80,.915),(.80,.96),(.10,.96)], 3, 1, .016, -.02, GLOW, .003)

# ------------------------------------------------------------ DONG CO
for sd, LR, lr in SEG:
    C = V((sd * EX, 0, EZ)); e = part("Engine_" + LR, (C.x, -3.6, EZ)); S = eng(sd); a = radians
    # vo ngoai co ranh co khi
    prof = [(.52,-2.0),(.655,-2.2),(.69,-2.45),(.645,-2.47),(.645,-2.55),(.712,-2.57),(.725,-3.6),(.70,-4.18),(.65,-4.20),(.65,-4.32),(.70,-4.34),(.68,-4.62),(.62,-4.66),(.62,-4.86),(.40,-4.88)]
    lathe(e, prof, C, 24, [DARK,METAL,DARK,GLOW,DARK,DARK,DARK,DARK,METAL,DARK,METAL,DARK,METAL,DARK], bev=.006)
    # giap om dong co
    for d0, d1, mt in ((18,62,RED),(112,160,RED),(-52,-20,RED),(-160,-128,RED),(-120,-60,DARK)):
        patch(e, S, [(-2.66,a(d0)),(-3.62,a(d0)),(-3.50,a(d1)),(-2.66,a(d1))], 2, 3, .045, -.02, mt, .012)
        if mt == RED: patch(e, S, [(-3.70,a(d0+3)),(-4.12,a(d0+6)),(-4.12,a(d1-6)),(-3.58,a(d1-3))], 1, 3, .034, -.02, DARK, .010)
    # khe tan nhiet ben hong
    for c0 in (0, 180):
        for i in range(8): patch(e, S, [(-2.72-i*.11,a(c0-14)),(-2.77-i*.11,a(c0-14)),(-2.80-i*.11,a(c0+13)),(-2.75-i*.11,a(c0+13))], 1, 2, .040, -.01, METAL, 0)
    # de canh duoi
    q = V((sd * 1.17, 0, .72))
    e.add([(q.x+sd*x*k, y, q.z+z+sd*0) for z, k, y0, y1 in ((-.16,1,-2.72,-4.82),(.07,.62,-2.98,-4.70)) for x, y in ((-.15,y0),(.15,y0),(.15,y1),(-.15,y1))],
          [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)], DARK, .014)
    # ong dan va khop noi
    for d in (-6, 8, 172, 188):
        r = .70; pts = [(C.x + sd*(r+o)*cos(a(d)), y, EZ + (r+o)*sin(a(d))) for y, o in ((-3.72,.02),(-3.80,.06),(-4.12,.05),(-4.27,.02),(-4.42,.05),(-4.72,-.01))]
        tube(e, pts, .024, METAL, 6)
    # canh hoa voi phun
    n = 16
    for i in range(n):
        m0, m1 = 2*pi*(i+.06)/n, 2*pi*(i+.94)/n
        def cone(y, t): r = linear([(-6.0,.535),(-5.5,.625),(-4.7,.655)], y); return V((C.x + r*cos(t), y, EZ + r*sin(t))), V((cos(t), 0, sin(t)))
        patch(e, cone, [(-4.76,m0),(-5.95,m0+.03),(-5.95,m1-.03),(-4.76,m1)], 2, 1, .024, -.020, METAL if i % 2 else DARK, .008, closed=True)
        patch(e, cone, [(-4.98,m0+.09),(-5.40,m0+.11),(-5.40,m1-.11),(-4.98,m1-.09)], 1, 1, .046, .015, DARK if i % 2 else RED, 0)
    # vanh xa dong tam, loi nang luong lui dan vao trong
    lathe(e, [(.60,-4.80),(.60,-5.45),(.545,-5.90),(.515,-5.90),(.565,-5.40),(.565,-4.80)], C, 24, DARK, closed=True, bev=0)
    lathe(e, [(.565,-5.02),(.40,-5.06),(.40,-5.0),(.565,-4.96)], C, 24, CORE, closed=True, bev=0)
    lathe(e, [(.475,-5.0),(.465,-5.62),(.43,-5.67),(.395,-5.62),(.385,-5.0)], C, 24, METAL, closed=True, bev=0)
    lathe(e, [(.405,-5.08),(.27,-5.12),(.27,-5.0),(.405,-5.0)], C, 24, CORE, closed=True, bev=0)
    lathe(e, [(.315,-5.0),(.305,-5.42),(.27,-5.47),(.235,-5.42),(.225,-5.0)], C, 24, METAL, closed=True, bev=0)
    lathe(e, [(.255,-5.0),(.255,-5.16),(.16,-5.18),(.13,-5.34),(.02,-5.56)], C, 16, [CORE,CORE,DARK,CORE], bev=0)
    for i in range(8): # thanh giang giua cac vanh
        t = 2*pi*(i+.5)/8; d = V((cos(t),0,sin(t))); k = V((-sin(t),0,cos(t)))*.018
        q = [C+d*r+k*g+V((0,y,0)) for y in (-5.10,-5.36) for r, g in ((.27,-1),(.57,-1),(.57,1),(.27,1))]
        e.add(q, [(7,6,5,4),(0,4,5,1),(2,6,7,3)], METAL, 0)

# ------------------------------------------------------------ VU KHI
def sbox(c, w, h, y, n=5, seg=16): # tiet dien hop bo goc
    f = lambda q: math.copysign(abs(q) ** (2/n), q)
    return [V((c.x + w*f(cos(2*pi*i/seg + pi/seg)), y, c.z + h*f(sin(2*pi*i/seg + pi/seg)))) for i in range(seg)]
for sd, LR, lr in SEG:
    c = V((sd * 1.10, 0, -.56)); g = part("Weapon_Primary_" + LR, (c.x, 1.3, c.z))
    st = [(-.75,.07,.05),(-.45,.17,.14),(.1,.225,.20),(1.55,.235,.215),(1.85,.20,.185),(2.0,.185,.175)]
    loft(g, [sbox(c, w, h, y) for y, w, h in st], DARK, bev=.01)
    def pod(y, t):
        w, h = hermite([(q[0], q[1], q[2]) for q in st], y); f = lambda q: math.copysign(abs(q)**.4, q)
        return c + V((sd*w*f(cos(t)), y, h*f(sin(t)))), V((sd*cos(t), 0, sin(t)))
    a = radians
    patch(g, pod, [(1.62,a(-42)),(.35,a(-42)),(.10,a(42)),(1.45,a(42))], 3, 4, .022)
    patch(g, pod, [(1.62,a(-138)),(.35,a(-138)),(.35,a(-48)),(1.62,a(-48))], 3, 4, .022)
    patch(g, pod, [(1.45,a(138)),(.10,a(138)),(.35,a(222)),(1.62,a(222))], 3, 4, .022, mat=DARK)
    for i in range(4): patch(g, pod, [(.24-i*.13,a(-30)),(.18-i*.13,a(-30)),(.10-i*.13,a(30)),(.16-i*.13,a(30))], 1, 1, .025, -.01, METAL, .005)
    # gia treo lien khoi voi vo khoang hut gio
    prism(g, [(c.x-sd*.13,1.45),(c.x+sd*.13,1.30),(c.x+sd*.13,-.30),(c.x-sd*.13,-.45)], -.30, -.42, METAL, .014)
    lathe(g, [(.17,1.95),(.17,2.06),(.15,2.10),(.05,2.10)], c, 20, [METAL,METAL,DARK], bev=.008)
    b = part(f"Barrels_{lr}", (c.x, 2.10, c.z), parent="Weapon_Primary_" + LR)
    lathe(b, [(.045,2.05),(.045,3.40),(.02,3.46)], c, 8, DARK, bev=0)
    for i in range(6):
        t = i*pi/3; k = c + V((.092*cos(t), 0, .092*sin(t)))
        lathe(b, [(.030,2.06),(.030,3.42),(.036,3.43),(.036,3.52),(.020,3.52),(.020,3.44)], k, 6, [METAL,METAL,METAL,METAL,DARK], bev=0)
    for y, r in ((2.30,.138),(2.78,.134),(3.24,.134)): lathe(b, [(r,y),(r,y+.07),(.07,y+.07),(.07,y)], c, 12, DARK if y > 2.5 else METAL, closed=True, bev=0)

mw = part("Weapon_Secondary", (0, .2, -.60)); c = V((0, 0, -.68))
st = [(-2.3,.16,.04),(-1.7,.42,.15),(-.6,.56,.225),(.75,.57,.235),(1.05,.545,.22)]
loft(mw, [sbox(c, w, h, y, 7, 16) for y, w, h in st], DARK, bev=.010)
def bay(y, t):
    w, h = hermite(st, y); f = lambda q: math.copysign(abs(q)**(2/7), q)
    return c + V((w*f(cos(t)), y, h*f(sin(t)))), V((cos(t), 0, sin(t)))
for x0, x1 in ((-.50,-.025),(.025,.50)): # cua khoang bung
    def door(x, y, x0=x0): w, h = hermite(st, y); return V((x * w/.57, y, c.z - h)), V((0, 0, -1))
    patch(mw, door, [(x0,.92),(x1,.92),(x1,-.42),(x0,-.42)], 1, 3, .022, -.02, RED, .012)
    patch(mw, door, [(x0,-.50),(x1,-.50),(x1,-1.65),(x0,-1.65)], 1, 3, .020, -.02, DARK, .012)
for i in range(3): patch(mw, lambda x, y: (V((x, y, c.z - hermite(st, y)[1])), V((0, 0, -1))), [(-.09,.70-i*.42),(.09,.70-i*.42),(.09,.62-i*.42),(-.09,.62-i*.42)], 1, 1, .04, 0, METAL, 0)
for x in (-.405,-.135,.135,.405): # 4 ong phong dan
    k = c + V((x, 0, 0)); lathe(mw, [(.125,1.0),(.125,1.10),(.105,1.13),(.095,1.10),(.095,1.02)], k, 12, [METAL,METAL,METAL,DARK], bev=0)
    lathe(mw, [(.075,1.0),(.075,1.12),(.055,1.20),(.012,1.31)], k, 8, [METAL,RED,GLOW], bev=0)

# ------------------------------------------------------------ chuan hoa kich thuoc 9 x 12 x 3
allv = [q for p in P.values() for q in p.v]; lo = V([min(q[i] for q in allv) for i in range(3)]); hi = V([max(q[i] for q in allv) for i in range(3)])
target_mid = V((0, 0, .5)); mid = (lo + hi) / 2; mid.x = 0
SC = V([DIM[i] / (hi[i] - lo[i]) for i in range(3)]); fix = lambda q: V([(q[i] - mid[i]) * SC[i] + target_mid[i] for i in range(3)])
print("RAW", [round(x, 3) for x in hi - lo], "hieu chinh", [round(x, 4) for x in SC])
for p in P.values(): p.v = [fix(q) for q in p.v]; p.pivot = fix(p.pivot)

# ------------------------------------------------------------ scene, vat lieu
for o in list(bpy.data.objects): bpy.data.objects.remove(o)   # file moi rieng, chi xoa khoi lap phuong mac dinh
for c_ in list(bpy.data.collections): bpy.data.collections.remove(c_)
sc = bpy.context.scene; sc.unit_settings.system = "METRIC"; sc.unit_settings.scale_length = 1
col = bpy.data.collections.new(NAME); sc.collection.children.link(col)
def lin(h): return tuple((lambda x: x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4)(int(h[i:i+2], 16)/255) for i in (0, 2, 4)) + (1,)
MATS = []
for n, hx, met, rough, coat, emi in (("M_Armor_Crimson","C62828",.25,.36,.35,0),("M_Armor_Dark","20232B",.45,.48,0,0),("M_Metal","D6DBE3",.95,.30,0,0),("M_Cockpit_Glass","0B0D12",.0,.06,1,0),("M_Energy_Emissive","FF8A00",0,.5,0,1.0),("M_Engine_Core","FF8A00",0,.5,0,1.35)):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; m.diffuse_color = lin(hx); m.metallic = met; m.roughness = rough
    b.inputs["Base Color"].default_value = lin(hx); b.inputs["Metallic"].default_value = met; b.inputs["Roughness"].default_value = rough; b.inputs["Coat Weight"].default_value = coat
    if emi: b.inputs["Base Color"].default_value = (.02,.01,0,1); b.inputs["Emission Color"].default_value = lin(hx); b.inputs["Emission Strength"].default_value = emi
    MATS.append(m)
def empty(n, loc, parent, kind="PLAIN_AXES", size=.25):
    o = bpy.data.objects.new(n, None); o.empty_display_type = kind; o.empty_display_size = size; col.objects.link(o); place(o, V(loc), parent); return o
WORLD = {}
def place(o, loc, parent):
    o.parent = parent; o.location = loc - (WORLD[parent.name] if parent else V()); WORLD[o.name] = V(loc)
top = empty(NAME, (0,0,0), None, "ARROWS", 1); root = empty("Root", (0,0,0), top, "CUBE", .3)
BEV = .02
def make(n, p, parent):
    me = bpy.data.meshes.new(n); me.from_pydata([q - p.pivot for q in p.v], [], p.f)
    for m in MATS: me.materials.append(m)
    me.polygons.foreach_set("material_index", p.m)
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); wl = bm.edges.layers.float.new("bevel_weight_edge")
    for ed in bm.edges:
        if len(ed.link_faces) != 2: continue
        bv = p.b[ed.link_faces[0].index]; an = ed.calc_face_angle(0)
        if an > radians(28):
            if bv > 0: ed[wl] = bv / BEV
            else: ed.smooth = False
    for f in bm.faces: f.smooth = True
    bm.to_mesh(me); bm.free(); me.update()
    o = bpy.data.objects.new(n, me); col.objects.link(o); place(o, p.pivot, parent)
    b = o.modifiers.new("Bevel", "BEVEL"); b.width = BEV; b.segments = 1; b.limit_method = "WEIGHT"; b.use_clamp_overlap = False; b.miter_outer = "MITER_SHARP"
    w = o.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL"); w.keep_sharp = True; w.weight = 60
    return o
ORDER = ["Body","Cockpit","Armor","Wing_Left","Wing_Right","Stabilizer_Left","Stabilizer_Right","Engine_Left","Engine_Right","Weapon_Primary_Left","Weapon_Primary_Right","Weapon_Secondary"]
OBJ = {n: make(n, P[n], top) for n in ORDER}
for n, p in P.items():
    if p.parent: OBJ[n] = make(n, p, OBJ[p.parent])
for sd, LR in ((1,"Right"),(-1,"Left")): OBJ["Wing_"+LR]["boost_retract_deg_z"] = -28.0 * sd
vfx = empty("VFX_Points", (0,0,0), top, size=.3)
def pt(n, q): empty(n, fix(V(q)), vfx, "ARROWS", .4)
for n, s in (("L",-1),("R",1)): pt("Engine_Exhaust_"+n, (s*EX,-5.95,EZ))
for n, s in (("L",-1),("R",1)): pt("Muzzle_"+n, (s*1.10,3.54,-.56))
for n, s in (("L",-1),("R",1)): pt("Wing_Trail_"+n, (s*4.48,-4.5,-.22))
for o in vfx.children: o.rotation_euler = (0, 0, pi if "Exhaust" in o.name or "Trail" in o.name else 0)
empty("Camera_Target", fix(V((0,.3,.6))), top, "SPHERE", .3)
colr = empty("Colliders", (0,0,0), top, size=.3); HIDDEN = []
def collider(n, verts, faces):
    vs = [fix(V(q)) for q in verts]; c_ = sum(vs, V()) / len(vs); p = Part(c_); p.add(vs, faces, 0, 0)
    me = bpy.data.meshes.new(n); me.from_pydata([q - c_ for q in p.v], [], p.f); o = bpy.data.objects.new(n, me); col.objects.link(o); place(o, c_, colr)
    o.display_type = "WIRE"; o.hide_render = True; HIDDEN.append(o)
HX = [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
box = lambda sec: [(x, y, z) for y, x0, x1, z0, z1 in sec for x, z in ((x0,z0),(x1,z0),(x1,z1),(x0,z1))]
collider("COL_Fuselage_Front", box([(6,-.05,.05,-.36,-.28),(1.5,-.85,.85,-.66,1.0)]), HX)
collider("COL_Fuselage_Mid", box([(1.9,-1.52,1.52,-.92,1.0),(-2.3,-1.6,1.6,-.92,.8)]), HX)
for n, s in (("L",-1),("R",1)):
    q = [(s*1.45,.4),(s*2.3,.1),(s*4.5,-3.95),(s*4.5,-4.6),(s*1.45,-2.2)]; k = len(q)
    collider("COL_Wing_"+n, [(x,y,.30) for x,y in q]+[(x,y,-.25) for x,y in q], [tuple(range(k)),tuple(reversed(range(k,2*k)))]+[((i+1)%k,i,k+i,k+(i+1)%k) for i in range(k)])
    collider("COL_Engine_"+n, box([(-2.2,s*EX-.74,s*EX+.74,-.64,.84),(-6,s*EX-.58,s*EX+.58,-.48,.68)]), HX)
    collider("COL_Stabilizer_"+n, box([(-2.95,s*1.05,s*1.30,.7,.8),(-5.65,s*1.10,s*1.80,.7,2.0)]), HX)
bpy.context.view_layer.update()
# UV co ban de gan texture sau nay
for o in OBJ.values():
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=radians(60), island_margin=.002); bpy.ops.object.mode_set(mode="OBJECT")

# ------------------------------------------------------------ kiem tra
dg = bpy.context.evaluated_depsgraph_get(); total = 0; pts = []
for n, o in OBJ.items():
    ev = o.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles(); t = len(me.loop_triangles); total += t; pts += [o.matrix_world @ q.co for q in me.vertices]
    deg = sum(1 for x in me.loop_triangles if x.area < 1e-9); print(f"PART {n:26s} tris {t:6d} suy bien {deg:3d} pivot {tuple(round(x,3) for x in WORLD[n])} rot0 {all(abs(x)<1e-6 for x in o.rotation_euler)} scale1 {all(abs(x-1)<1e-6 for x in o.scale)}"); ev.to_mesh_clear()
lo = [min(q[i] for q in pts) for i in range(3)]; hi = [max(q[i] for q in pts) for i in range(3)]
print("TOTAL tris", total, "DIM XYZ", [round(b - a, 3) for a, b in zip(lo, hi)], "min", [round(x,3) for x in lo], "max", [round(x,3) for x in hi])
def tree(o, d=0): print("TREE " + "    " * d + o.name + ("" if o.type == "EMPTY" else " [mesh]")); [tree(c_, d + 1) for c_ in sorted(o.children, key=lambda q: list(col.objects).index(q))]
tree(top)

# ------------------------------------------------------------ studio
st_ = bpy.data.collections.new("Studio"); sc.collection.children.link(st_)
def look(o, frm, to): o.location = frm; o.rotation_euler = (V(to) - V(frm)).to_track_quat("-Z", "Y").to_euler()
def area(n, frm, to, size, power, color=(1,1,1)):
    l = bpy.data.lights.new(n, "AREA"); l.size = size; l.energy = power; l.color = color; o = bpy.data.objects.new(n, l); st_.objects.link(o); look(o, frm, to)
area("Key", (9,9,11), (0,0,0), 6, 1300, (1,.96,.9)); area("Fill", (-12,4,5), (0,0,0), 8, 420, (.75,.85,1)); area("Rim", (-4,-13,8), (0,0,0), 6, 1200, (.85,.92,1)); area("Top", (0,0,13), (0,0,0), 9, 260); area("Under", (3,3,-7), (0,0,0), 8, 260, (.8,.88,1))
wd = bpy.data.worlds.new("StudioWorld"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (.10,.12,.16,1); wd.node_tree.nodes["Background"].inputs[1].default_value = .9
cam = bpy.data.objects.new("Studio_Camera", bpy.data.cameras.new("Studio_Camera")); st_.objects.link(cam); sc.camera = cam; cam.data.clip_end = 200
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000; sc.view_settings.view_transform = "Standard"
sc.render.engine = "CYCLES"; sc.cycles.samples = 64; sc.cycles.use_denoising = True
try:
    pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", True) for d in pr.devices]; sc.cycles.device = "GPU"
except Exception as ex: print("CPU", ex)
VIEWS = {"hero":((9.2,12.2,5.6),(.3,-.1,0),46),"rear34":((-9,-14,6.5),(0,-1.2,0),45),"chase":((0,-17,7.5),(0,-1.2,.2),42),"front":((0,30,.5),(0,0,.5),-10.5),"side":((30,0,.5),(0,0,.5),-13.5),"top":((0,0,30),(0,0,0),-21),"rear":((0,-30,.5),(0,0,.5),-10.5),"under":((8,9,-7),(0,0,0),45),
  "nose":((4.2,7.6,2.4),(0,3,.1),45),"nozzle":((-3.2,-10,1.6),(-.4,-4.8,.2),45),"wing":((7,-3.5,5.5),(2.4,-1.3,.1),45),"boost":((-9,-14,6.5),(0,-1.2,0),45),"boosttop":((0,0,30),(0,0,0),-21)}
def setview(k):
    f, t, l = VIEWS[k]; look(cam, f, t)
    if k.endswith("top"): cam.rotation_euler = (0, 0, 0)
    cam.data.type = "ORTHO" if l < 0 else "PERSP"
    if l < 0: cam.data.ortho_scale = -l
    else: cam.data.lens = l
flo = bpy.data.meshes.new("Studio_Floor"); flo.from_pydata([(-80,-80,-1.9),(80,-80,-1.9),(80,80,-1.9),(-80,80,-1.9)], [], [(0,1,2,3)]); fm = bpy.data.materials.new("M_Studio_Floor"); fm.use_nodes = True
fb = fm.node_tree.nodes["Principled BSDF"]; fb.inputs["Base Color"].default_value = (.055,.065,.085,1); fb.inputs["Roughness"].default_value = .42; flo.materials.append(fm); floor = bpy.data.objects.new("Studio_Floor", flo); st_.objects.link(floor)
setview("hero")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, NAME + ".blend"))
if SHOTS:
    for k in (ARGS[1].split(",") if len(ARGS) > 1 else VIEWS):
        for sd, LR in ((1,"Right"),(-1,"Left")): OBJ["Wing_"+LR].rotation_euler.z = radians(-28*sd) if k.startswith("boost") else 0
        setview(k); floor.hide_render = k not in ('hero','rear34','chase','boost'); sc.render.filepath = os.path.join(SHOTS, "xf_" + k + ".png"); bpy.ops.render.render(write_still=True)

# ------------------------------------------------------------ xuat FBX (mui +Y Blender -> +Z Unity)
# bake_space_transform cua Blender lam sai object long nhau, nen tu doi truc du lieu; file .blend da luu truoc buoc nay nen khong bi anh huong.
from bpy_extras.io_utils import axis_conversion
for sd, LR in ((1,"Right"),(-1,"Left")): OBJ["Wing_"+LR].rotation_euler.z = 0
R = Matrix(((-1,0,0),(0,0,1),(0,1,0))).to_4x4()   # Unity(x,y,z) = Blender(x,z,y); Unity tu dao dau truc X khi nhap
for o in col.objects:
    if o == top: continue
    o.matrix_basis = R @ o.matrix_basis @ R.inverted()
    if o.type == "MESH": o.data.transform(R)
top.matrix_basis = axis_conversion(to_forward="-Z", to_up="Y").to_4x4().inverted()
bpy.context.view_layer.update(); bpy.ops.object.select_all(action="DESELECT")
for o in col.objects: o.select_set(True)
bpy.context.view_layer.objects.active = top
bpy.ops.export_scene.fbx(filepath=os.path.join(HERE, NAME + ".fbx"), use_selection=True, object_types={"EMPTY","MESH"}, use_mesh_modifiers=True, mesh_smooth_type="OFF",
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=False, bake_anim=False, add_leaf_bones=False)
