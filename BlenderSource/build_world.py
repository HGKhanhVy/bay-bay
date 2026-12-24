# Vach da, vom da va phao dai can cu cho ban do hem nui.
# Chay: blender -b --factory-startup -P build_world.py -- <anh_preview.png>
import sys, os, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sky_kit import *
import re
src = open(os.path.join(HERE, "build_fleet.py"), encoding="utf8").read()
exec(src[src.index("from bpy_extras"):src.index("PREV =")]); exec(src[src.index("# ------------------------------------------------------------ xuat"):src.index("def falcon")])
exec(src[src.index("# ------------------------------------------------------------ khoi dung chung"):src.index("def hull")])
ROCK, STONE, D, M_, T, G = range(6)

def column(p, cx, cy, r, z0, z1, rnd, tiers, lean=(0, 0)):
    """Cot da nhieu tang: moi tang la khoi da giac lech nhau, mep tren vat."""
    n = rnd.randint(6, 8); ang = sorted(2*pi*(i + rnd.uniform(-.28, .28))/n for i in range(n)); rad = [r*rnd.uniform(.82, 1.12) for _ in range(n)]; rings = []; z = z0
    cuts = sorted(rnd.uniform(.12, .92) for _ in range(tiers-1)); hs = [lerp(z0, z1, k) for k in cuts] + [z1]
    for t, h in enumerate(hs):
        k = 1 - .12*t/tiers; ox, oy = rnd.uniform(-1, 1)*r*.10 + lean[0]*t, rnd.uniform(-1, 1)*r*.10 + lean[1]*t; j = [rnd.uniform(.93, 1.05) for _ in range(n)]
        ring = lambda z, q: [V((cx + ox + rad[i]*j[i]*k*q*cos(ang[i]), cy + oy + rad[i]*j[i]*k*q*sin(ang[i]), z + (rnd.uniform(-1, 1)*r*.05))) for i in range(n)]
        c = min(2.4, (h - z)*.25); rings += [ring(z, .93), ring(z + c*.6, 1.02), ring(h - c, 1.0), ring(h, .84)]; z = h
    loft(p, rings, ROCK, bev=0)
def rock(seed, h):
    rnd = random.Random(seed); p = Part(); column(p, 0, 0, 8.6, -34, h, rnd, 5)
    for i in range(4):
        a = 2*pi*(i + rnd.uniform(-.3, .3))/4; d = rnd.uniform(5.5, 7.5); column(p, d*cos(a), d*sin(a), rnd.uniform(4.2, 6.0), -34, h*rnd.uniform(.35, .92), rnd, rnd.randint(3, 4))
    return p
def arch(seed):
    rnd = random.Random(seed); p = Part(); n = 9; rings = []
    for i in range(n+1):
        t = i/n; x = lerp(-34, 34, t); z = 6*sin(pi*t) + rnd.uniform(-1.2, 1.2); w, h = lerp(9, 6, sin(pi*t)), lerp(10, 4.5, sin(pi*t))
        rings.append([V((x + rnd.uniform(-1, 1), w*cos(a)*rnd.uniform(.88, 1.1), z + h*sin(a)*rnd.uniform(.88, 1.1))) for a in [2*pi*k/7 + .2 for k in range(7)]])
    loft(p, rings, ROCK, bev=0); return p

def fortress():
    f = Part(); c = (0, 0, 0)
    lathe(f, [(1.2,-19),(3.2,-16),(3.6,-12.5),(6.2,-9),(6.6,-7.6),(11,-4.2),(15.2,-2.6),(16,-1.4),(16,.6),(14.6,1.6),(9.5,1.9),(8.6,3.6),(7.4,4.0),(6.4,4.0),(6.0,2.6),(2,2.5)], c, 32, [G,D,M_,D,G,D,STONE,M_,STONE,D,M_,STONE,M_,D,G], "Z", bev=0)
    for i in range(16):
        a0, a1 = 2*pi*(i+.07)/16, 2*pi*(i+.93)/16
        S = lambda a, k: (V((lerp(11.2,15.0,k)*cos(a), lerp(11.2,15.0,k)*sin(a), lerp(-4.1,-2.7,k))), V((.3*cos(a), .3*sin(a), -1))); patch(f, S, [(a0,.05),(a1,.05),(a1,.95),(a0,.95)], 2, 1, .35, -.1, STONE if i % 2 else T, .01)
        S = lambda a, k: (V((lerp(9.9,14.4,k)*cos(a), lerp(9.9,14.4,k)*sin(a), lerp(1.9,1.65,k))), V((0,0,1))); patch(f, S, [(a0,.05),(a1,.05),(a1,.95),(a0,.95)], 2, 1, .35, -.1, T if i % 4 == 0 else STONE, .01)
        S = lambda a, z: (V((16*cos(a), 16*sin(a), z)), V((cos(a), sin(a), 0))); patch(f, S, [(a0+.1,-.9),(a1-.1,-.9),(a1-.1,.1),(a0+.1,.1)], 2, 1, .2, -.1, G if i % 2 else D, 0)
    for i in range(4): # thap cong om loi nang luong
        a = pi/4 + i*pi/2; d = V((cos(a), sin(a), 0)); k = V((-sin(a), cos(a), 0)); prof = [(12.6,1.4,2.2,2.6),(13.0,7,1.9,2.2),(11.4,13,1.5,1.8),(8.0,17.5,1.1,1.3),(5.2,19.5,.5,.6)]
        rings = [[d*(r+u*w) + k*(v*t) + V((0,0,z)) for u, v in ((1,.6),(.6,1),(-.6,1),(-1,.6),(-1,-.6),(-.6,-1),(.6,-1),(1,-.6))] for r, z, w, t in prof]; loft(f, rings, [STONE,T,STONE,M_], bev=0)
        for z0, z1 in ((3,6),(8,11.5)): q = [d*(linear([(1.4,14.95),(7,15.0),(13,13.05)], z)) + k*s*.45 + V((0,0,z)) for z, s in ((z0,-1),(z0,1),(z1,1),(z1,-1))]; f.add(q + [x - d*.5 for x in q], [(0,1,2,3),(3,2,6,7),(0,4,5,1),(1,5,6,2),(0,3,7,4)], G, 0)
        b = a + pi/4; o = V((17.4*cos(b), 17.4*sin(b), -.4)) # phao tru
        lathe(f, [(.6,-4.4),(2.4,-3),(2.8,-.6),(2.8,.4),(2.0,2.0),(.4,2.6)], tuple(o), 14, [D,M_,T,STONE,M_], "Z", bev=0)
        e = V((cos(b), sin(b), .12)).normalized(); s_ = V((-sin(b), cos(b), 0))
        for sg in (-.7, .7): tube(f, [o + s_*sg + V((0,0,.9)), o + s_*sg + V((0,0,.9)) + e*5.2], .32, D, 8); tube(f, [o + s_*sg + V((0,0,.9)) + e*5.0, o + s_*sg + V((0,0,.9)) + e*5.8], .46, M_, 8)
    cr = Part((0, 0, 10)); lathe(cr, [(.1,3.6),(2.6,8.4),(2.9,10.4),(1.9,14),(.1,17.6)], c, 6, G, "Z", bev=0)
    for z, r in ((8.6,4.3),(12.2,3.6)): lathe(cr, [(r,z),(r+.5,z+.15),(r+.5,z+.55),(r,z+.7)], c, 24, M_, "Z", closed=True, bev=0)
    return {"Body": f, "RotorY_Core": cr}

LIST = [("Rock_0", rock(3, 78)), ("Rock_1", rock(8, 92)), ("Rock_2", rock(21, 70)), ("Rock_3", rock(34, 104)), ("Arch", arch(5)), ("BaseCore", fortress())]
sc = bpy.context.scene
def make_objs(name, parts):
    ms = [mat("Rock", "8A4B4A", 0, .9), mat("Body", "C9CEDA", .2, .4), mat("Dark", "20232B", .4, .5), mat("Metal", "D6DBE3", .7, .35), mat("Team", "2F7BFF"), mat("Glow", "59C8FF", 0, .5, 2)]
    top = bpy.data.objects.new(name, None); sc.collection.objects.link(top); n_ = 0
    for n, p in (parts.items() if isinstance(parts, dict) else [("Mesh_" + name, parts)]):
        me = bpy.data.meshes.new(n); me.from_pydata([q - p.pivot for q in p.v], [], p.f)
        for m in ms: me.materials.append(m)
        me.polygons.foreach_set("material_index", p.m); me.shade_flat(); o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); o.parent = top; o.location = p.pivot
        if name == "BaseCore": me.shade_smooth(); me.set_sharp_from_angle(angle=radians(28))
        n_ += sum(len(f) - 2 for f in p.f)
    print("WORLD", name, n_); return top
tops = []
for name, parts in LIST: clear(); export(make_objs(name, parts))
clear(); x = 0
for name, parts in LIST: t = make_objs(name, parts); t.location.x = x; x += 48 if name != "Rock_3" else 70
l = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); l.data.energy = 4; l.rotation_euler = (.9, .3, .5); sc.collection.objects.link(l)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.location = (130, -260, 90); cam.rotation_euler = (V((130, 0, 25)) - cam.location).to_track_quat("-Z", "Y").to_euler(); cam.data.lens = 34; cam.data.clip_end = 2000
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.2,.2,.3,1)
sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x, sc.render.resolution_y = 1600, 700; sc.render.filepath = sys.argv[-1]; bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "World.blend"))
