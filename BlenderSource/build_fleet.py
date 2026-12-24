# Doi bay SKY BANG: 7 mau dung tu cung bo khung voi XF-01 (tam giap om than, khe toi, dong co vanh xa) + ban nhe cua XF-01.
# Chay: blender -b --factory-startup -P build_fleet.py -- <thu_muc_preview>
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sky_kit import *
from bpy_extras.io_utils import axis_conversion
ROOT = os.path.dirname(HERE); OUT = os.path.join(ROOT, "Assets", "_Game", "Models"); ICONS = os.path.join(ROOT, "Assets", "_Game", "Icons")
PREV = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else None
os.makedirs(ICONS, exist_ok=True)
SIDES = [(1, "Right", "R"), (-1, "Left", "L")]

# ------------------------------------------------------------ khoi dung chung
class Ship:
    def __init__(s, id, pri, sec): s.id, s.pri, s.sec, s.P, s.pts = id, pri, sec, {}, []
    def part(s, n, pivot=(0, 0, 0), parent=None):
        if n not in s.P: s.P[n] = Part(pivot, parent)
        return s.P[n]
    def pt(s, n, q): s.pts.append((n, V(q)))

def hull(sh, keys, breaks, pattern, prof=(.34, .76, .60, .52), skew=.18, th=.03):
    """Than: vo toi + cac tam giap om theo. keys (y, nua rong, z canh, z dinh, z day) tang dan theo y."""
    a, b, c, d = prof
    def half(y):
        w, zc, zt, zb = hermite(keys, y)
        return [(0, zt), (a*w, zt-.03*w), (b*w, lerp(zc, zt, c)), (w, zc), (.95*w, zc-.15*(zc-zb)), (d*w, zb+.03*w), (0, zb)]
    y0, y1 = keys[0][0], keys[-1][0]; n = 13; ys = [y0 + (y1-y0)*i/n for i in range(n+1)]
    loft(sh.part("Body"), [[V((x, y, z)) for x, z in half(y)] + [V((-x, y, z)) for x, z in half(y)[-2:0:-1]] for y in ys], DARK, bev=0)
    def S_(side):
        def S(y, t):
            m = -1 if t < 0 else 1; t = min(abs(t), 5.999); h = half(y); i = int(t); k = t - i
            x, z = lerp(h[i][0], h[i+1][0], k), lerp(h[i][1], h[i+1][1], k); zc = hermite(keys, y)[1]
            return V((side*m*x, y, z)), V((side*m*x, 0, (z - zc)*1.4 + (.001 if t < 3 else -.001)))
        return S
    bands = [(.06, .94, 1), (1.06, 1.94, 1), (2.06, 2.92, 1), (3.1, 4.94, 2), (5.06, 5.95, 1)]
    for sd, _, _ in SIDES:
        S = S_(sd)
        for i in range(len(breaks)-1):
            for j, (t0, t1, nv) in enumerate(bands):
                m = pattern(i, j)
                if m is None: continue
                ya, yb = breaks[i]-.035, breaks[i+1]+.035; k = skew*(1 if j % 2 else -1); s0, s1 = (0, k) if i else (0, 0); e0, e1 = (0, k) if i < len(breaks)-2 else (0, 0)
                patch(sh.part("Armor"), S, [(ya+s0, t0), (yb+e0, t0), (yb+e1, t1), (ya+s1, t1)], 2, nv, th, -.03, m, .012)
    return S_

def canopy(sh, keys, glass, frames=(.4,), back=PRI, n=12):
    def H(y, a):
        w, h, z = hermite(keys, y); f = lambda q: math.copysign(abs(q)**.85, q)
        return V((w*f(cos(a)), y, z + h*f(sin(a)))), V((cos(a), 0, sin(a)))
    ring = lambda y: [V((0, y, hermite(keys, y)[2]))*0 + H(y, pi*i/n)[0] for i in range(n+1)]
    y0, y1 = keys[0][0], keys[-1][0]; g0, g1 = glass; cp = sh.part("Cockpit")
    loft(cp, [ring(lerp(g0, g1, i/7)) for i in range(8)], GLASS, bev=0)
    for k in (0,) + tuple(frames): y = lerp(g0, g1, k); patch(cp, H, [(y+.05, .05), (y-.05, .05), (y-.05, pi-.05), (y+.05, pi-.05)], 1, 10, .022, -.01, METAL if k == 0 else DARK, 0)
    if y0 < g0 - .3:
        loft(cp, [ring(lerp(y0, g0, i/5)) for i in range(6)], DARK, bev=0)
        for i in range(2):
            a, b = lerp(g0, y0, i/2) - .08, lerp(g0, y0, (i+1)/2) + .04
            for q0, q1 in ((.15, 1.15), (pi-1.15, pi-.15)): patch(sh.part("Armor"), H, [(a, q0), (b, q0), (b, q1), (a, q1)], 2, 2, .025, -.02, back, .01)
        for i in range(3): y = lerp(g0, y0, .1) - i*.17; patch(cp, H, [(y, 1.25), (y-.08, 1.25), (y-.08, pi-1.25), (y, pi-1.25)], 1, 1, .045, 0, METAL, 0)
    return H

def engine(sh, name, c, r, yf, yr, front="intake", mats=(PRI, DARK), petals=12, vfx=None, armor=((18, 78), (102, 162), (-78, -18), (-162, -102))):
    """Dong co: vo + giap + canh hoa + vanh xa dong tam + loi sang. yf dau truoc, yr mieng phun."""
    c = V(c); C = V((c.x, 0, c.z)); L = yf - yr; e = sh.part(name, (c.x, (yf+yr)/2, c.z)); Y = lambda t: yf - L*t; a = radians; seg = 20
    prof = [(.90, .02), (.95, .10), (.89, .11), (.89, .14), (1, .15), (1, .45), (.95, .58), (.89, .59), (.89, .62), (.95, .63), (.90, .70), (.70, .705)]
    rows = [(r*q, Y(t)) for q, t in prof]
    if front == "cone":
        rows = [(r*q, yf + r*h) for q, h in ((.03, 2.3), (.30, 1.6), (.62, .8), (.84, .2))] + rows; mt = [METAL, mats[0], mats[0], DARK]
    else: mt = []
    lathe(e, rows, C, seg, mt + [METAL, DARK, GLOW, DARK, DARK, DARK, METAL, DARK, METAL, DARK, DARK], bev=0)
    if front == "intake":
        lathe(e, [(r*.90, yf-r*.18), (r*1.0, yf), (r*.97, yf+r*.16), (r*.84, yf+r*.14), (r*.77, yf-r*.18)], C, seg, [METAL, METAL, METAL, DARK, DARK], closed=True, bev=0)
        lathe(e, [(r*.80, yf-r*.16), (r*.05, yf-r*.17)], C, seg, DARK, bev=0)
        lathe(e, [(r*.22, yf-r*.16), (r*.16, yf), (r*.02, yf+r*.08)], C, 10, METAL, bev=0)
        for i in range(8):
            t = 2*pi*i/8; d = V((cos(t), 0, sin(t))); k = V((-sin(t), 0, cos(t))); y = V((0, yf-r*.08, 0))
            e.add([C+y+d*r*.2-k*r*.05, C+y+d*r*.2+k*r*.05, C+y+d*r*.76+k*r*.16, C+y+d*r*.76-k*r*.10] + [C+y+V((0, -.03, 0))+d*r*.2, C+y+V((0, -.03, 0))+d*r*.76], [(0, 1, 2, 3), (0, 3, 5, 4), (1, 4, 5, 2)], METAL, 0)
    E = lambda y, t: (V((c.x + r*cos(t), y, c.z + r*sin(t))), V((cos(t), 0, sin(t))))
    for i, (d0, d1) in enumerate(armor): patch(e, E, [(Y(.17), a(d0)), (Y(.44), a(d0)), (Y(.40), a(d1)), (Y(.17), a(d1))], 1, 3, .06*r+.01, -.02, mats[i % len(mats)], .012)
    n = petals
    for i in range(n):
        m0, m1 = 2*pi*(i+.06)/n, 2*pi*(i+.94)/n
        def K(y, t): q = r*linear([(yr, .76), (Y(.86), .88), (Y(.68), .92)], y); return V((c.x+q*cos(t), y, c.z+q*sin(t))), V((cos(t), 0, sin(t)))
        patch(e, K, [(Y(.69), m0), (yr, m0+.04), (yr, m1-.04), (Y(.69), m1)], 2, 1, .035*r, -.03*r, METAL if i % 2 else DARK, 0, closed=True)
    lathe(e, [(r*.84, Y(.70)), (r*.84, Y(.85)), (r*.74, yr+.03), (r*.71, yr+.03), (r*.79, Y(.84)), (r*.79, Y(.70))], C, seg, DARK, closed=True, bev=0)
    lathe(e, [(r*.80, Y(.76)), (r*.02, Y(.77))], C, seg, CORE, bev=0)
    for q0, q1, t in ((.52, .64, .90), (.24, .36, .85)): lathe(e, [(r*q0, Y(.74)), (r*q0, Y(t)), (r*(q0+q1)/2, Y(t+.01)), (r*q1, Y(t)), (r*q1, Y(.74))], C, 16, METAL, closed=True, bev=0)
    lathe(e, [(r*.16, Y(.75)), (r*.13, Y(.84)), (r*.02, Y(.92))], C, 10, CORE, bev=0)
    if vfx: sh.pt("Engine_Exhaust_" + vfx, (c.x, yr, c.z))

def surf(side, root, dih, LE, TE, T, bend, up):
    ca, sa = cos(radians(dih)), sin(radians(dih)); o = V((0, 0, 1))
    def S(s, c):
        off = linear(bend, s) + up*linear(T, s)/2*linear([(0, 0), (.06, .55), (.28, 1), (.6, .9), (.92, .42), (1, .16)], c)
        return V((side*(root[0] + s*ca - off*sa), lerp(linear(LE, s), linear(TE, s), c), root[1] + s*sa + off*ca)), V((-side*sa*up, 0, ca*up))
    return S
def wing(sh, name, side, root, dih, LE, TE, T, breaks, bend=((0, 0),), rows=((.13, .50), (.555, .86)), mats=lambda i, j: PRI, tip=TEAM, glow=True, pivot=None, th=.03, le=METAL, under=SEC, trail=None):
    """Canh/duoi bat ky goc nghieng: LE, TE la y theo sai canh s."""
    U, D = surf(side, root, dih, LE, TE, T, bend, 1), surf(side, root, dih, LE, TE, T, bend, -1); sp = LE[-1][0]
    if pivot is None: pivot = (side*root[0], (LE[0][1]+TE[0][1])/2, root[1])
    w = sh.part(name, pivot); xs = sorted({0, sp, sp*.98} | {q[0] for q in LE} | {q[0] for q in TE} | set(breaks)); cs = [0, .06, .28, .6, .92, 1]
    loft(w, [[U(x, c)[0] for c in cs] + [D(x, c)[0] for c in reversed(cs[1:])] for x in xs], DARK, bev=0)
    g = .035
    for i in range(len(breaks)-1):
        a, b = breaks[i]+g, breaks[i+1]-g; last = i == len(breaks)-2; nu = max(1, min(3, round((b-a)/.8)))
        for F in (U, D):
            patch(w, F, [(a, .012), (b, .012), (b, .10), (a, .10)], nu, 1, .012, -.012, le, 0)
            if F is U or abs(dih) > 35:
                for j, (c0, c1) in enumerate(rows):
                    m = mats(i, j)
                    if m is not None: patch(w, F, [(a, c0), (b, c0), (b, c1), (a, c1)], nu, 1, th*(1-.35*i/max(1, len(breaks)-1)), -.02, tip if last and tip is not None else m, .010)
            else: patch(w, F, [(a, .14), (b, .14), (b, .84), (a, .84)], nu, 1, .018, -.02, under if i % 2 == 0 else DARK, 0)
        if glow and not last: patch(w, U, [(a, .905), (b, .905), (b, .955), (a, .955)], nu, 1, .022, -.02, GLOW, 0)
    if trail: q = U(sp, 1)[0]; sh.pt("Wing_Trail_" + trail, q)
    return U
def feathers(sh, name, side, root, dih, LE, TE, T, spec, bend=((0, 0),), mats=(PRI, METAL)):
    F = surf(side, root, dih, LE, TE, [(0, .05), (9, .05)], bend, 0); w = sh.part(name)
    for i, (s, ds, ov) in enumerate(spec):
        te = lambda q: linear(TE, q); poly = [(s, te(s)+.30), (s+ds*.92, te(s+ds)+.34), (s+ds*1.1, te(s+ds)-ov*.6), (s+ds*.98, te(s+ds)-ov), (s+.1, te(s)-.14)]
        def pts(pl, h): return [V((o.x - side*sin(radians(dih))*h, y, o.z + cos(radians(dih))*h)) for o, y in ((F(q[0], 0)[0], q[1]) for q in pl)]
        for pl, h0, h1, m in ((poly, .03, -.03, DARK), (inset(poly, .2), .055, 0, mats[i % len(mats)])):
            n = 5; v = pts(pl, h0 - .012*i) + pts(pl, h1 - .012*i); w.add(v, [tuple(range(n)), tuple(reversed(range(n, 2*n)))] + [((k+1) % n, k, n+k, n+(k+1) % n) for k in range(n)], m, .008)

def sbox(c, w, h, y, n=5, seg=12):
    f = lambda q: math.copysign(abs(q)**(2/n), q); return [V((c.x + w*f(cos(2*pi*i/seg + pi/seg)), y, c.z + h*f(sin(2*pi*i/seg + pi/seg)))) for i in range(seg)]
def fairing(p, c, st, mat, n=4, seg=12, bev=.012): loft(p, [sbox(V(c), w, h, y, n, seg) for y, w, h in st], mat, bev=bev)
def gatling(sh, lr, c, y, k=1.0, mat=PRI, barrels=6):
    c = V(c); n = {"R": "Weapon_Primary_Right", "L": "Weapon_Primary_Left"}.get(lr, "Weapon_Primary"); g = sh.part(n, (c.x, y-.8*k, c.z))
    fairing(g, c, [(y-2.6*k, .07*k, .05*k), (y-2.1*k, .19*k, .17*k), (y-.35*k, .23*k, .21*k), (y, .18*k, .17*k)], DARK)
    fairing(g, c, [(y-1.7*k, .245*k, .13*k), (y-.6*k, .27*k, .14*k)], mat); lathe(g, [(.17*k, y), (.17*k, y+.1*k), (.05*k, y+.13*k)], (c.x, 0, c.z), 12, METAL, bev=0)
    b = sh.part("Barrels_" + lr, (c.x, y, c.z), n)
    for i in range(barrels):
        t = 2*pi*i/barrels; o = c + V((.09*k*cos(t), 0, .09*k*sin(t))); lathe(b, [(.03*k, y+.05*k), (.03*k, y+1.35*k), (.038*k, y+1.36*k), (.038*k, y+1.48*k), (.015*k, y+1.46*k)], (o.x, 0, o.z), 6, [METAL, METAL, METAL, DARK], bev=0)
    for d in (.3, .75, 1.15): lathe(b, [(.135*k, y+d*k), (.135*k, y+(d+.07)*k), (.04*k, y+(d+.07)*k), (.04*k, y+d*k)], (c.x, 0, c.z), 12, DARK, closed=True, bev=0)
    sh.pt("Muzzle_" + lr, (c.x, y+1.5*k, c.z))
def tubes(p, c, y, nx, nz, r, w, h, l, mat):
    """Hop phong ten lua."""
    c = V(c); fairing(p, c, [(y-l, w*.7, h*.7), (y-l*.85, w, h), (y-.12, w, h), (y, w*.93, h*.92)], DARK, 7); fairing(p, c, [(y-l*.75, w*1.06, h*.72), (y-.25, w*1.06, h*.72)], mat, 7); fairing(p, c, [(y-l*.7, w*.7, h*1.08), (y-.35, w*.7, h*1.08)], mat, 7)
    for i in range(nx):
        for j in range(nz):
            q = (c.x + (i-(nx-1)/2)*r*2.35, 0, c.z + (j-(nz-1)/2)*r*2.35); lathe(p, [(r, y-.05), (r, y+.05), (r*.82, y+.06), (r*.8, y-.02)], q, 10, METAL, bev=0); lathe(p, [(r*.62, y-.03), (r*.45, y+.10), (.01, y+.2)], q, 8, [TEAM, GLOW], bev=0)
def prongs(p, c, y0, y1, r0, r1, mat, seg=8): lathe(p, [(r0, y0), (r0, lerp(y0, y1, .6)), (r1, y1)], (c[0], 0, c[2]), seg, mat, bev=0)

# ------------------------------------------------------------ 7 MAU
def sao_bang():
    """Sao Bang: mot dong co khong lo, canh nguoc truoc, canard, hai vay bung xoe."""
    s = Ship("SaoBang", "E9EEF5", "1F5FD0")
    S = hull(s, [(-3.2,.80,.1,.75,-.62),(-1.5,1.0,.1,.85,-.66),(.5,.92,.08,.76,-.60),(2,.66,.0,.52,-.50),(3.6,.42,-.08,.24,-.40),(4.9,.20,-.2,-.05,-.33),(5.7,.015,-.27,-.26,-.28)],
        [5.62,4.5,3.3,2.0,.6,-.9,-2.6], lambda i, j: SEC if (i == 0 or (i == 3 and j > 1)) else DARK if (i, j) in ((5, 2), (2, 4)) else PRI)
    canopy(s, [(-2.6,.12,.12,.70),(-.6,.28,.36,.66),(.6,.36,.46,.60),(1.6,.35,.42,.44),(2.6,.22,.24,.26),(3.3,.05,.05,.14)], (.5, 3.25), (.42, .75), SEC)
    engine(s, "Engine_Main", (0, 0, .12), .98, -1.6, -5.5, "none", (PRI, SEC), 14, "C")
    for sd, LR, lr in SIDES:
        engine(s, "Engine_" + LR, (sd*1.28, 0, .02), .40, 1.5, -3.9, "intake", (SEC, PRI), 8, lr)
        LE, TE = [(0,-1.0),(1.0,-1.1),(3.6,1.3)], [(0,-3.3),(1.0,-2.9),(3.6,.45)]
        wing(s, "Wing_" + LR, sd, (1.5,.05), 4, LE, TE, [(0,.24),(3.6,.05)], [.12,1.0,2.0,2.95,3.55], mats=lambda i, j: (PRI, SEC)[(i+j) % 2 if i else 0], pivot=(sd*1.6,-1.6,.05), trail=lr)
        wing(s, "Canards", sd, (.55,-.05), 8, [(0,3.1),(1.7,2.0)], [(0,2.2),(1.7,1.6)], [(0,.10),(1.7,.03)], [.1,.9,1.65], rows=((.14,.85),), mats=lambda i, j: SEC, glow=False, pivot=(0,2.6,0))
        wing(s, "Fins", sd, (.75,-.35), -48, [(0,-2.0),(1.9,-3.9)], [(0,-3.9),(1.9,-4.7)], [(0,.13),(1.9,.04)], [.25,1.1,1.85], mats=lambda i, j: SEC, pivot=(0,-3.2,0))
        prongs(s.part("Weapon_Primary"), (sd*.72,0,-.42), .8, 3.4, .06, .04, METAL); fairing(s.part("Weapon_Primary"), (sd*.72,0,-.42), [(-.6,.08,.06),(-.1,.14,.11),(1.4,.13,.10),(1.7,.08,.07)], SEC); s.pt("Muzzle_" + lr, (sd*.72,3.4,-.42))
    wing(s, "Fins", 1, (0,.9), 90, [(0,-1.6),(1.7,-4.0)], [(0,-3.9),(1.7,-4.9)], [(0,.16),(1.7,.05)], [.12,.95,1.65], mats=lambda i, j: SEC if j else PRI)
    return s

def thiet_giap():
    """Thiet Giap: phao dai bay, than rong, 4 dong co, canh thang day, hop ten lua."""
    s = Ship("ThietGiap", "6E7F3A", "D9A441")
    hull(s, [(-4.6,.75,.25,.75,-.25),(-3.2,1.25,.15,.98,-.72),(-1,1.62,.1,1.08,-.95),(1.4,1.62,.05,1.0,-.98),(3.0,1.3,-.02,.70,-.92),(4.2,.92,-.1,.36,-.78),(4.8,.55,-.18,.10,-.60)],
        [4.75,3.9,2.7,1.2,-.4,-2.0,-3.3,-4.5], lambda i, j: SEC if (i == 1 and j == 1) or (i == 4 and j in (0, 2)) else DARK if (i+j) % 4 == 3 else PRI, (.55,.86,.55,.66), .10, .055)
    canopy(s, [(-1.6,.30,.12,.95),(.2,.50,.34,.92),(1.4,.55,.46,.80),(2.4,.48,.36,.62),(3.3,.22,.14,.42)], (.6, 3.25), (.35, .7), PRI)
    for sd, LR, lr in SIDES:
        LE, TE = [(0,1.5),(2.6,1.1),(5.0,.2)], [(0,-2.4),(2.6,-2.0),(5.0,-1.9)]
        wing(s, "Wing_" + LR, sd, (1.35,.15), 3, LE, TE, [(0,.46),(2.6,.36),(5.0,.16)], [.15,1.1,2.3,3.5,4.9], mats=lambda i, j: SEC if (i, j) == (2, 0) else PRI, th=.05, pivot=(sd*1.4,-.4,.15), trail=lr)
        engine(s, "Engine_" + LR, (sd*2.55, 0, .20), .72, 1.9, -3.9, "intake", (PRI, SEC), 12, lr)
        engine(s, "Engine_Outer_" + LR, (sd*4.35, 0, .22), .50, 1.0, -3.1, "intake", (PRI, DARK), 10, lr + "2")
        wing(s, "Fins", sd, (.95,.75), 76, [(0,-2.6),(1.75,-3.9)], [(0,-4.5),(1.75,-5.0)], [(0,.20),(1.75,.08)], [.1,.95,1.7], mats=lambda i, j: PRI if j else SEC)
        wing(s, "Fins", sd, (.6,.35), 4, [(0,-3.6),(2.0,-4.3)], [(0,-4.7),(2.0,-5.0)], [(0,.12),(2.0,.05)], [.2,1.0,1.95], rows=((.14,.86),), glow=False)
        tubes(s.part("Weapon_Secondary"), (sd*3.45,0,-.42), 1.5, 3, 2, .13, .50, .34, 2.4, PRI)
        gatling(s, lr, (sd*.75,0,-1.0), 3.0, 1.25, SEC)
        fairing(s.part("Armor"), (sd*1.55,0,.55), [(-2.4,.12,.12),(-1.8,.30,.30),(.9,.30,.30),(1.5,.16,.14)], PRI, 5)
    return s

def ung_nhan():
    """Ung Nhan: mui kim, canh tam giac lon, phao ray chay doc bung."""
    s = Ship("UngNhan", "3A3F55", "8C5BE8")
    hull(s, [(-4.4,.55,.1,.55,-.45),(-2.5,.80,.1,.70,-.52),(0,.74,.08,.66,-.48),(2.5,.50,.02,.44,-.38),(4.8,.27,-.06,.14,-.28),(6.2,.10,-.13,-.05,-.21),(7.0,.012,-.165,-.16,-.17)],
        [6.9,5.6,4.2,2.8,1.2,-.6,-2.4,-4.2], lambda i, j: SEC if (i in (0, 3) and j != 3) else DARK if i == 5 and j < 2 else PRI, skew=.35)
    canopy(s, [(-3.4,.08,.08,.52),(-1,.20,.28,.60),(.8,.29,.38,.56),(1.9,.29,.35,.44),(3.1,.18,.18,.28),(3.9,.05,.04,.18)], (.4, 3.85), (.35, .7), PRI)
    engine(s, "Engine_Main", (0, 0, .10), .74, -2.4, -6.0, "none", (PRI, SEC), 12, "C")
    r = s.part("Weapon_Primary", (0, 2, -.75)); fairing(r, (0,0,-.72), [(-3.2,.10,.08),(-2.6,.26,.24),(.6,.26,.24),(1.4,.17,.16)], SEC, 6)
    for x in (-.13, .13): prism(r, [(x-.055,7.4),(x+.055,7.4),(x+.075,1.0),(x-.075,1.0)], -.60, -.86, METAL, .012)
    prism(r, [(-.05,7.0),(.05,7.0),(.05,1.2),(-.05,1.2)], -.69, -.77, GLOW, 0)
    for y in (2.0,3.2,4.4,5.6,6.7): fairing(r, (0,0,-.73), [(y,.24,.18),(y+.22,.24,.18)], DARK if y < 6 else SEC, 7)
    fairing(r, (0,0,-.5), [(-2,.10,.16),(2.2,.10,.12)], DARK); s.pt("Muzzle_C", (0,7.4,-.73))
    for sd, LR, lr in SIDES:
        LE, TE = [(0,2.4),(1.2,.4),(3.9,-3.9)], [(0,-4.0),(2.2,-3.7),(3.9,-4.7)]
        wing(s, "Wing_" + LR, sd, (.62,.02), -3, LE, TE, [(0,.20),(3.9,.04)], [.1,.9,1.8,2.8,3.8], mats=lambda i, j: SEC if (i+j) % 3 == 2 else PRI, pivot=(sd*.8,-1.5,.02), trail=lr)
        engine(s, "Engine_" + LR, (sd*1.25,0,.08), .36, .2, -5.0, "intake", (SEC, PRI), 8, lr)
        wing(s, "Fins", sd, (2.0,.08), 64, [(0,-2.8),(1.5,-4.6)], [(0,-4.3),(1.5,-5.3)], [(0,.11),(1.5,.03)], [.1,.8,1.45], mats=lambda i, j: PRI if j else SEC)
        wing(s, "Fins", sd, (2.0,-.05), -62, [(0,-3.1),(.9,-4.2)], [(0,-4.2),(.9,-4.8)], [(0,.10),(.9,.03)], [.1,.85], rows=((.14,.86),), glow=False)
    return s

def ong_tho():
    """Ong Tho: than tron soc vang den, hai quat ong, bon vay chu X."""
    s = Ship("OngTho", "FFC21A", "2B2F3A")
    S = hull(s, [(-4.6,.05,-.05,.03,-.12),(-3.6,.45,.0,.36,-.40),(-2.2,.95,.1,.85,-.72),(-.6,1.18,.12,1.02,-.86),(1.0,1.05,.08,.86,-.80),(2.3,.85,.0,.55,-.70),(3.2,.50,-.1,.20,-.50),(3.6,.2,-.15,-.0,-.32)],
        [3.5,2.4,1.1,.4,-.3,-1.0,-1.7,-2.4,-3.1,-3.9], lambda i, j: PRI if i < 2 else (SEC if i % 2 else PRI), (.42,.80,.62,.55), .0, .05)
    canopy(s, [(-.6,.42,.20,.90),(.6,.62,.48,.72),(1.5,.66,.60,.46),(2.4,.52,.46,.22),(3.1,.22,.18,.05)], (.2, 3.05), (.3, .65), SEC, 14)
    for sd, LR, lr in SIDES:
        w = s.part("Wing_" + LR, (sd*1.1,.1,.15)); wing(s, "Wing_" + LR, sd, (1.0,.15), 6, [(0,1.0),(1.1,.7)], [(0,-1.0),(1.1,-.6)], [(0,.30),(1.1,.22)], [.1,1.05], tip=None, glow=False, pivot=(sd*1.1,.1,.15))
        cx = sd*3.15; lathe(w, [(1.35,.02),(1.42,.12),(1.40,.52),(1.30,.62),(1.16,.60),(1.14,.10),(1.22,.0)], (cx,.1,0), 28, [DARK,PRI,PRI,METAL,DARK,DARK,DARK], "Z", closed=True, bev=0)
        for i in range(6):
            t = radians(60*i + 30); q = lambda a, z, r: (V((cx + r*cos(a), .1 + r*sin(a), z)), V((cos(a), sin(a), 0)))
            patch(w, lambda a, z: q(a, z, 1.415), [(t-.32,.17),(t+.32,.17),(t+.32,.47),(t-.32,.47)], 3, 1, .05, -.01, SEC if i % 2 else TEAM, .01)
        for i in range(3):
            t = pi*2*i/3 + .5; tube(w, [(cx,.1,.12),(cx+1.2*cos(t),.1+1.2*sin(t),.12)], .05, METAL, 6)
        lathe(w, [(.30,.05),(.30,.30),(.22,.42),(.05,.50)], (cx,.1,0), 14, [DARK,METAL,GLOW], "Z", bev=0)
        ro = s.part("PropY_" + lr, (cx,.1,.36), "Wing_" + LR)
        for i in range(7):
            t = 2*pi*i/7; d = V((cos(t), sin(t), 0)); k = V((-sin(t), cos(t), 0)); o = V((cx,.1,.36))
            ro.add([o+d*.25-k*.05+V((0,0,.03)), o+d*.25+k*.05-V((0,0,.03)), o+d*1.10+k*.16-V((0,0,.05)), o+d*1.10-k*.10+V((0,0,.05))] + [o+d*.25-k*.05+V((0,0,.01)), o+d*.25+k*.05-V((0,0,.05)), o+d*1.10+k*.16-V((0,0,.07)), o+d*1.10-k*.10+V((0,0,.03))], [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)], METAL, 0)
        engine(s, "Engine_" + LR, (sd*.95,0,.35), .42, -.9, -3.9, "intake", (PRI, SEC), 10, lr)
        for d in (38, -34): wing(s, "Fins", sd, (.45,.05), d, [(0,-2.3),(2.1,-3.6)], [(0,-3.5),(2.1,-4.4)], [(0,.13),(2.1,.04)], [.5,1.3,2.05], mats=lambda i, j: PRI if j else SEC)
        gatling(s, lr, (sd*.62,0,-.78), 2.1, .85, PRI, 5); tube(s.part("Body"), [(sd*.3,3.1,.1),(sd*.55,3.8,.55),(sd*.75,4.5,.7)], .03, DARK, 5); lathe(s.part("Body"), [(.02,4.45),(.07,4.52),(.02,4.6)], (sd*.75,0,.7), 8, GLOW, bev=0)
        s.pt("Wing_Trail_" + lr, (sd*4.5,-.4,.3))
    return s

def bo_ngua():
    """Bo Ngua: hai cang dai phia truoc, canh luoi hai cong ve truoc."""
    s = Ship("BoNgua", "2FA84F", "C8F04A")
    hull(s, [(-3.6,.35,.15,.45,-.2),(-2,.80,.12,.72,-.48),(-.2,.86,.1,.74,-.52),(1.4,.62,.02,.50,-.44),(2.7,.30,-.08,.12,-.32),(3.4,.03,-.15,-.12,-.19)],
        [3.3,2.2,1.0,-.3,-1.7,-3.4], lambda i, j: SEC if i == 0 or (i == 3 and j == 0) else PRI)
    canopy(s, [(-2.8,.10,.10,.56),(-1,.27,.34,.62),(.2,.35,.46,.56),(1.1,.33,.40,.42),(2.0,.20,.20,.26),(2.6,.05,.04,.14)], (-.2, 2.5), (.4, .75), PRI)
    for sd, LR, lr in SIDES:
        b = s.part("Claw_" + LR, (sd*1.45,1,0)); c = V((sd*1.45,0,-.02))
        st = [(-2.2,.42,.40),(-.6,.46,.46),(1.4,.38,.40),(3.4,.27,.30),(4.9,.16,.20)]
        fairing(b, c, st, DARK, 3.2, 14, 0)
        def pod(y, t, c=c, st=st, sd=sd): w, h = hermite([q for q in st], y); f = lambda q: math.copysign(abs(q)**.62, q); return c + V((sd*w*f(cos(t)), y, h*f(sin(t)))), V((sd*cos(t), 0, sin(t)))
        for k, (y0, y1) in enumerate(((4.85,3.5),(3.42,1.6),(1.52,-.4),(-.48,-2.1))):
            for a0, a1, m in ((25,85,PRI),(95,155,SEC if k % 2 == 0 else PRI),(-40,18,PRI),(-155,-50,DARK)): patch(b, pod, [(y0,radians(a0)),(y1,radians(a0)),(y1+.15,radians(a1)),(y0+.0,radians(a1))], 2, 2, .035, -.02, m, .01)
        prism(b, [(c.x-.05*sd-.05,5.0),(c.x+.09*sd,4.9),(c.x-.30*sd,6.4)], .09, -.09, METAL, .015); prism(b, [(c.x+.15*sd,4.2),(c.x+.42*sd,3.6),(c.x+.30*sd,5.2)], .05, -.05, SEC, .01)
        patch(b, pod, [(4.4,radians(165)),(2.0,radians(165)),(2.0,radians(180)),(4.4,radians(180))], 2, 1, .03, -.02, GLOW, 0)
        engine(s, "Engine_" + LR, (sd*1.45,0,-.02), .58, -1.6, -4.7, "none", (PRI, SEC), 12, lr)
        LE, TE = [(0,.2),(1.3,-.9),(2.4,-.3),(3.5,2.9)], [(0,-2.0),(1.3,-2.6),(2.6,-1.6),(3.5,2.5)]
        wing(s, "Wing_" + LR, sd, (1.75,.05), 9, LE, TE, [(0,.24),(2,.14),(3.5,.03)], [.12,1.0,1.9,2.7,3.4], mats=lambda i, j: SEC if i == 2 else PRI, pivot=(sd*1.9,-.9,.05), trail=lr)
        wing(s, "Fins", sd, (.55,.45), 58, [(0,-1.8),(1.8,-3.6)], [(0,-3.2),(1.8,-4.4)], [(0,.13),(1.8,.03)], [.1,.95,1.75], mats=lambda i, j: PRI if j else SEC)
        s.pt("Muzzle_" + lr, (sd*1.2,6.2,0)); wing(s, "Fins", sd, (.5,.0), 0, [(0,1.0),(.75,1.0)], [(0,-1.5),(.75,-1.6)], [(0,.3),(.75,.3)], [.0,.7], tip=None, glow=False)
    return s

def cu_dem():
    """Cu Dem: canh lien than tang hinh, mep sau rang cua, cap mat phat sang."""
    s = Ship("CuDem", "262A3D", "6A4BC4")
    hull(s, [(-3.0,.9,.1,.42,-.25),(-1.6,1.5,.1,.72,-.42),(.2,1.55,.06,.80,-.46),(1.6,1.15,.0,.56,-.42),(2.6,.62,-.06,.22,-.32),(3.2,.05,-.12,-.08,-.17)],
        [3.12,2.1,.9,-.4,-1.7,-2.9], lambda i, j: SEC if (i == 1 and j == 1) or (i == 3 and j in (0, 2)) else PRI, (.40,.78,.55,.62), .25)
    canopy(s, [(-1.6,.20,.10,.68),(-.2,.42,.28,.70),(.8,.46,.34,.60),(1.7,.34,.24,.40),(2.4,.10,.06,.24)], (-.3, 2.3), (.45,), SEC)
    for sd, LR, lr in SIDES:
        LE, TE = [(0,1.9),(1.5,.5),(5.0,-2.6)], [(0,-2.9),(1.2,-1.7),(2.4,-3.0),(3.4,-2.3),(5.0,-3.3)]
        wing(s, "Wing_" + LR, sd, (.95,.04), 0, LE, TE, [(0,.46),(1.5,.26),(5.0,.04)], [.5,1.4,2.4,3.4,4.3,4.95], bend=((0,0),(2.5,.12),(5,-.10)), mats=lambda i, j: SEC if (i+2*j) % 4 == 1 else PRI, pivot=(sd*1.6,-.6,.04), le=DARK, trail=lr)
        feathers(s, "Wing_" + LR, sd, (.95,.04), 0, LE, TE, None, [(1.5,.7,.45),(2.6,.7,.5),(3.5,.6,.55)], bend=((0,0),(2.5,.12),(5,-.10)), mats=(SEC, PRI))
        engine(s, "Engine_" + LR, (sd*.72,0,.16), .50, .6, -3.6, "intake", (PRI, SEC), 10, lr)
        # mat cu va tai
        lathe(s.part("Body"), [(.30,1.75),(.30,2.12),(.24,2.20),(.20,2.10)], (sd*.52,0,.16), 16, [PRI,METAL,DARK], bev=0); lathe(s.part("Body"), [(.21,2.08),(.02,2.17)], (sd*.52,0,.16), 16, GLOW, bev=0)
        wing(s, "Fins", sd, (.70,.48), 62, [(0,1.3),(1.0,-.5)], [(0,.0),(1.0,-.9)], [(0,.12),(1.0,.03)], [.08,.95], mats=lambda i, j: SEC, glow=False)
        prongs(s.part("Weapon_Primary"), (sd*1.6,0,-.22), .2, 2.6, .07, .045, METAL); fairing(s.part("Weapon_Primary"), (sd*1.6,0,-.22), [(-1.2,.08,.06),(-.7,.17,.13),(.8,.15,.12),(1.1,.09,.07)], SEC); s.pt("Muzzle_" + lr, (sd*1.6,2.6,-.22))
    m = s.part("Weapon_Secondary"); fairing(m, (0,0,-.5), [(-1.8,.3,.08),(-1.3,.55,.18),(.8,.55,.18),(1.2,.35,.10)], DARK, 6)
    for y in (-.9,-.2,.5): lathe(m, [(.20,-.62),(.20,-.72),(.08,-.76)], (0,y,0), 12, [METAL, GLOW], "Z", bev=0)
    return s

def ca_map():
    """Ca Map: than day, ham rang, vay lung lon, canh cup xuong, hai gian ten lua."""
    s = Ship("CaMap", "2C7F93", "E6EDF0")
    S = hull(s, [(-4.6,.35,.15,.45,-.15),(-3,.70,.12,.76,-.50),(-.8,.98,.1,.98,-.80),(1.4,.98,.05,.90,-.86),(3.2,.78,-.02,.62,-.74),(4.7,.48,-.06,.30,-.46),(5.7,.20,-.06,.08,-.20),(6.1,.03,-.06,-.03,-.09)],
        [6.0,5.0,3.7,2.2,.7,-.9,-2.5,-4.3], lambda i, j: SEC if j >= 3 else (DARK if (i, j) == (5, 1) else PRI), (.30,.72,.62,.50), .22, .04)
    canopy(s, [(-1.8,.16,.10,.92),(.2,.32,.32,.88),(1.2,.38,.44,.80),(2.2,.36,.40,.66),(3.2,.22,.20,.52),(3.9,.05,.04,.44)], (.6, 3.85), (.4, .75), PRI)
    for sd, LR, lr in SIDES:
        F = S(sd); b = s.part("Armor")
        patch(b, F, [(5.75,3.15),(3.6,3.02),(3.55,3.75),(5.55,3.95)], 4, 1, .05, -.02, TEAM, 0)   # ham do
        for i in range(8):                                                                         # rang
            y = 5.55 - i*.245; q = [F(y, 3.08)[0], F(y-.21, 3.08)[0], F(y-.10, 3.50)[0]]; n = V((sd, 0, -.1)); v = [p + n*.075 for p in q] + [p + n*.03 for p in q]; b.add(v, [(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)], METAL, 0)
            if i < 7: y -= .12; q = [F(y, 3.88)[0], F(y-.19, 3.88)[0], F(y-.09, 3.55)[0]]; v = [p + n*.08 for p in q] + [p + n*.03 for p in q]; b.add(v, [(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)], METAL, 0)
        patch(b, F, [(4.75,2.35),(4.40,2.45),(4.35,2.8),(4.62,2.7)], 1, 1, .06, -.02, GLOW, 0)      # mat
        for i in range(4): patch(b, F, [(2.75-i*.2,2.2),(2.66-i*.2,2.2),(2.52-i*.2,3.6),(2.61-i*.2,3.6)], 1, 2, .065, -.02, DARK, 0)  # mang
        LE, TE = [(0,1.7),(1.4,.6),(4.2,-2.9)], [(0,-1.6),(1.6,-1.8),(4.2,-3.5)]
        wing(s, "Wing_" + LR, sd, (.9,-.05), -13, LE, TE, [(0,.28),(4.2,.05)], [.15,1.1,2.1,3.2,4.1], mats=lambda i, j: PRI if j == 0 else (SEC if i == 1 else PRI), pivot=(sd*1.0,-.2,-.05), trail=lr)
        engine(s, "Engine_" + LR, (sd*.82,0,.12), .60, -.8, -5.0, "intake", (PRI, SEC), 12, lr)
        tubes(s.part("Weapon_Secondary"), (sd*1.32,0,.62), 1.7, 2, 2, .13, .34, .33, 2.2, PRI)
        gatling(s, lr, (sd*.52,0,-.98), 2.4, .9, SEC)
        wing(s, "Fins", sd, (.55,.45), 62, [(0,-3.2),(1.5,-4.8)], [(0,-4.6),(1.5,-5.6)], [(0,.13),(1.5,.04)], [.1,.8,1.45])
        wing(s, "Fins", sd, (.45,-.1), -58, [(0,-3.5),(1.1,-4.7)], [(0,-4.6),(1.1,-5.2)], [(0,.11),(1.1,.03)], [.1,1.05], rows=((.14,.86),), glow=False)
    wing(s, "Fins", 1, (0,.85), 90, [(0,.4),(.8,-.9),(1.9,-2.3)], [(0,-2.4),(.8,-2.2),(1.9,-2.8)], [(0,.22),(1.9,.05)], [.12,.95,1.85], glow=False)
    return s

# ------------------------------------------------------------ xuat
def lin(h): return tuple((lambda x: x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4)(int(h[i:i+2], 16)/255) for i in (0, 2, 4)) + (1,)
def mat(n, hx, met=.2, rough=.4, emi=0):
    m = bpy.data.materials.get(n)
    if m: return m
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = lin(hx); b.inputs["Metallic"].default_value = met; b.inputs["Roughness"].default_value = rough
    if emi: b.inputs["Emission Color"].default_value = lin(hx); b.inputs["Emission Strength"].default_value = emi
    return m
def mats(id, pri, sec): return [mat(id + "_Pri", pri), mat("Dark", "20232B", .4, .5), mat("Metal", "D6DBE3", .7, .35), mat("Glass", "0B0D12", 0, .06), mat("Glow", "59C8FF", 0, .5, 1.6), mat("Glow", "59C8FF"), mat(id + "_Sec", sec), mat("Team", "2F7BFF")]

sc = bpy.context.scene
def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def build(sh):
    col = sc.collection; M = mats(sh.id, sh.pri, sh.sec); W = {}; objs = {}
    top = bpy.data.objects.new("Plane_" + sh.id, None); col.objects.link(top)
    order = sorted(sh.P, key=lambda n: sh.P[n].parent is not None)
    for n in order:
        p = sh.P[n]; me = bpy.data.meshes.new(n); me.from_pydata([q - p.pivot for q in p.v], [], p.f)
        for m in M: me.materials.append(m)
        me.polygons.foreach_set("material_index", p.m); bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); wl = bm.edges.layers.float.new("bevel_weight_edge")
        for e in bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0) > radians(28):
                bv = p.b[e.link_faces[0].index]
                # chi vat mep phia mat tren cua tam giap de giu so tam giac thap
                if bv > 0: e[wl] = 1
                else: e.smooth = False
        for f in bm.faces: f.smooth = True
        bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(n, me); col.objects.link(o); o.parent = objs[p.parent] if p.parent else top; o.location = p.pivot - (sh.P[p.parent].pivot if p.parent else V()); objs[n] = o
        b = o.modifiers.new("Bevel", "BEVEL"); b.width = .018; b.segments = 1; b.limit_method = "WEIGHT"; b.use_clamp_overlap = False; o.modifiers.new("WN", "WEIGHTED_NORMAL").keep_sharp = True
    for n, q in sh.pts:
        o = bpy.data.objects.new(n, None); col.objects.link(o); o.parent = top; o.location = q; o.empty_display_size = .3
    return top
def report(top):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); t = 0; P = []
    for o in top.children_recursive:
        if o.type != "MESH": continue
        ev = o.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles(); t += len(me.loop_triangles); P += [o.matrix_world @ v.co for v in me.vertices]; ev.to_mesh_clear()
    d = [max(q[i] for q in P) - min(q[i] for q in P) for i in range(3)]; print("SHIP", top.name, "tris", t, "dim", [round(x, 2) for x in d], "pts", [o.name for o in top.children if o.type == "EMPTY"])
def export(top):
    R = Matrix(((-1,0,0),(0,0,1),(0,1,0))).to_4x4(); done = set()
    for o in top.children_recursive:
        o.matrix_basis = R @ o.matrix_basis @ R.inverted()
        if o.type == "MESH" and o.data not in done: o.data.transform(R); done.add(o.data)
    top.matrix_basis = axis_conversion(to_forward="-Z", to_up="Y").to_4x4().inverted(); bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT"); top.select_set(True)
    for o in top.children_recursive: o.select_set(True)
    bpy.context.view_layer.objects.active = top
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, top.name + ".fbx"), use_selection=True, object_types={"EMPTY","MESH"}, use_mesh_modifiers=True, mesh_smooth_type="OFF", apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_anim=False, add_leaf_bones=False)

def falcon():
    """Ban nhe cua XF-01 lay truc tiep tu file .blend da dung."""
    with bpy.data.libraries.load(os.path.join(HERE, "XF_01_CrimsonFalcon.blend")) as (src, dst): dst.objects = [n for n in src.objects if not n.startswith(("COL_", "Studio", "Key", "Fill", "Rim", "Top", "Under"))]
    M = {"M_Armor_Crimson": mat("Falcon_Pri", "C62828"), "M_Armor_Dark": mat("Dark", "20232B", .4, .5), "M_Metal": mat("Metal", "D6DBE3", .7, .35), "M_Cockpit_Glass": mat("Glass", "0B0D12", 0, .06), "M_Energy_Emissive": mat("Glow", "59C8FF"), "M_Engine_Core": mat("Glow", "59C8FF")}
    top = None
    for o in dst.objects:
        if o.name in ("Root", "Colliders"): bpy.data.objects.remove(o); continue
        sc.collection.objects.link(o)
        if o.name.startswith("XF_01"): top = o; o.name = "Plane_XichUng"
        if o.type == "MESH":
            for i, m in enumerate(o.data.materials): o.data.materials[i] = M[m.name.split(".")[0]]
            if o.name.startswith(("Engine", "Barrels", "Weapon", "Body", "Wing", "Stab")): # chi giu vat mep o giap va canh
                o.modifiers.remove(o.modifiers["Bevel"]); a = o.data.attributes.get("bevel_weight_edge")
                sh = o.data.attributes.get("sharp_edge") or o.data.attributes.new("sharp_edge", "BOOLEAN", "EDGE")
                for i, w in enumerate(a.data): sh.data[i].value = sh.data[i].value or w.value > 0
    return top

# ------------------------------------------------------------ studio chup bieu tuong
def studio():
    def area(frm, size, power, color=(1,1,1)):
        l = bpy.data.lights.new("L", "AREA"); l.size = size; l.energy = power; l.color = color; o = bpy.data.objects.new("L", l); sc.collection.objects.link(o); o.location = frm; o.rotation_euler = (-V(frm)).to_track_quat("-Z", "Y").to_euler()
    area((9,10,11), 6, 1500, (1,.95,.88)); area((-12,4,5), 8, 800, (.75,.85,1)); area((-4,-13,8), 6, 1500, (.9,.92,1)); area((3,3,-9), 8, 500)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam; return cam
def shoot(cam, frm, to, scale, path, w, h, transp):
    cam.location = frm; cam.rotation_euler = (V(to) - V(frm)).to_track_quat("-Z", "Y").to_euler(); cam.data.type = "ORTHO"; cam.data.ortho_scale = scale; cam.data.clip_end = 200
    sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.film_transparent = transp; sc.render.image_settings.color_mode = "RGBA" if transp else "RGB"; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
try:
    pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", True) for d in pr.devices]; sc.cycles.device = "GPU"
except Exception as ex: print("CPU", ex)
wd = bpy.data.worlds.new("w"); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes["Background"].inputs[0].default_value = (.14,.16,.22,1); wd.node_tree.nodes["Background"].inputs[1].default_value = 1

for f in (falcon, sao_bang, thiet_giap, ung_nhan, ong_tho, bo_ngua, cu_dem, ca_map):
    clear(); r = f(); top = build(r) if isinstance(r, Ship) else r; report(top); id = top.name[6:]
    cam = studio(); shoot(cam, (17,21,15), (0,.2,0), 14, os.path.join(ICONS, id + ".png"), 384, 288, True)
    if PREV:
        shoot(cam, (12,18,11), (0,.2,0), 15, f"{PREV}/{id}_a.png", 800, 500, False); shoot(cam, (-9,-20,11), (0,-.2,0), 15, f"{PREV}/{id}_b.png", 800, 500, False); shoot(cam, (0,0,40), (0,.001,0), 20, f"{PREV}/{id}_c.png", 800, 500, False)
    for o in list(bpy.data.objects):
        if o.name.startswith(("L", "Cam")) and o.type in ("LIGHT", "CAMERA"): bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Fleet", id + ".blend"), copy=True) if os.path.isdir(os.path.join(HERE, "Fleet")) else None
    export(top)
