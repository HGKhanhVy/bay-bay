"""Dung toan bo model cua Bay-Bay. Chay:
blender -b --factory-startup -P build_models.py -- <thu muc FBX> <anh preview.png>
Quy uoc: mui may bay huong -Y trong Blender = +Z trong Unity. Ham ben duoi dung f = huong toi."""
import bpy, bmesh, math, random, sys, os
from mathutils import Vector, noise

args = sys.argv[sys.argv.index("--") + 1:]
OUT, PREVIEW = args[0], args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)

COLORS = dict(Team=(.08, .35, .95), Body=(.86, .88, .92), Dark=(.09, .1, .14), Glass=(.05, .35, .5),
              Accent=(1, .62, .08), Glow=(.3, .95, 1), Rock=(.42, .36, .34), Grass=(.3, .6, .2),
              Sand=(.85, .72, .45), Wood=(.55, .32, .14), Metal=(.45, .5, .56), Cloud=(1, 1, 1))
MATS = {}
for n, c in COLORS.items():
    m = bpy.data.materials.new(n); m.diffuse_color = (*c, 1); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Roughness"].default_value = .5
    if n == "Glow":
        b.inputs["Emission Color"].default_value = (*c, 1); b.inputs["Emission Strength"].default_value = 2
    MATS[n] = m

def finish(bm, mat, bevel=0, angle=40, name="part"):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    me.materials.append(MATS[mat])
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    if bevel:
        md = o.modifiers.new("b", "BEVEL"); md.width = bevel; md.segments = 2; md.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier="b")
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
    return o

def loft(secs, mat, x=0, n=16, power=1.0):
    """secs: (f, nua rong, nua cao, z)"""
    bm = bmesh.new(); rings = []
    for f, w, h, z in secs:
        r = []
        for i in range(n):
            a = 2 * math.pi * i / n; c, s = math.cos(a), math.sin(a)
            r.append(bm.verts.new((x + w * math.copysign(abs(c) ** power, c), -f, z + h * math.copysign(abs(s) ** power, s))))
        rings.append(r)
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return finish(bm, mat)

def wing(pts, th, z, mat, dihedral=0, bevel=.025, both=True):
    """pts: da giac (x, f) canh phai"""
    out = []
    for s in ((1, -1) if both else (1,)):
        bm = bmesh.new()
        lo = [bm.verts.new((s * x, -f, z + abs(x) * dihedral - th / 2)) for x, f in pts]
        hi = [bm.verts.new((s * x, -f, z + abs(x) * dihedral + th / 2)) for x, f in pts]
        bm.faces.new(lo); bm.faces.new(hi)
        for i in range(len(pts)):
            j = (i + 1) % len(pts); bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
        out.append(finish(bm, mat, bevel))
    return out

def fin(pts, th, x, mat, lean=0, both=True):
    """pts: (f, z) - canh dung duoi"""
    out = []
    z0 = min(p[1] for p in pts)
    for s in ((1, -1) if both else (1,)):
        bm = bmesh.new(); L = []
        for d in (-th / 2, th / 2):
            L.append([bm.verts.new((s * (x + (z - z0) * lean) + d, -f, z)) for f, z in pts])
        bm.faces.new(L[0]); bm.faces.new(L[1])
        for i in range(len(pts)):
            j = (i + 1) % len(pts); bm.faces.new((L[0][i], L[0][j], L[1][j], L[1][i]))
        out.append(finish(bm, mat, .02))
    return out

def box(cx, cf, cz, sx, sf, sz, mat, bevel=.03):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = Vector((cx + v.co.x * sx, -cf + v.co.y * sf, cz + v.co.z * sz))
    return finish(bm, mat, bevel)

def ell(cx, cf, cz, rx, rf, rz, mat, sub=2):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
    for v in bm.verts: v.co = Vector((cx + v.co.x * rx, -cf + v.co.y * rf, cz + v.co.z * rz))
    return finish(bm, mat, angle=180)

def vcyl(cx, cf, z0, z1, r0, r1, mat, n=20, bevel=0):
    bm = bmesh.new()
    a = [bm.verts.new((cx + r0 * math.cos(2 * math.pi * i / n), -cf + r0 * math.sin(2 * math.pi * i / n), z0)) for i in range(n)]
    b = [bm.verts.new((cx + r1 * math.cos(2 * math.pi * i / n), -cf + r1 * math.sin(2 * math.pi * i / n), z1)) for i in range(n)]
    bm.faces.new(a); bm.faces.new(b)
    for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    return finish(bm, mat, bevel)

def torus(cx, cf, cz, R, r, mat, axis="Z", n=24, k=8):
    bm = bmesh.new(); g = []
    for i in range(n):
        a = 2 * math.pi * i / n; ring = []
        for j in range(k):
            b = 2 * math.pi * j / k; q = R + r * math.cos(b)
            p = (q * math.cos(a), q * math.sin(a), r * math.sin(b)) if axis == "Z" else (q * math.cos(a), r * math.sin(b), q * math.sin(a))
            ring.append(bm.verts.new((cx + p[0], -cf + p[1], cz + p[2])))
        g.append(ring)
    for i in range(n):
        for j in range(k):
            bm.faces.new((g[i][j], g[(i + 1) % n][j], g[(i + 1) % n][(j + 1) % k], g[i][(j + 1) % k]))
    return finish(bm, mat, angle=180)

def flat(o):
    out = []
    for i in o: out += flat(i) if isinstance(i, (list, tuple)) else [i]
    return out

def join(parts, name, origin=(0, 0, 0)):
    parts = flat(parts)
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name
    v = Vector(origin)
    if v.length:
        for q in o.data.vertices: q.co -= v
        o.location = v
    return o

def prop(x, f, z, R, blades=3, vertical=False):
    """Canh quat: PropZ quay quanh truc toi, RotorY quay quanh truc dung"""
    parts = []
    for i in range(blades):
        a = 2 * math.pi * i / blades; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts:
            u, w, t = (v.co.x + .5) * R, v.co.y * R * .17, v.co.z * .03 + v.co.y * .05
            p, q = u * math.cos(a) - w * math.sin(a), u * math.sin(a) + w * math.cos(a)
            v.co = Vector((x + p, -f + q, z + t)) if vertical else Vector((x + p, -f + t, z + q))
        parts.append(finish(bm, "Dark"))
    parts.append(ell(x, f, z, .1, .1, .1, "Accent"))
    prop.n += 1
    return join(parts, ("RotorY_" if vertical else "PropZ_") + str(prop.n), (x, -f, z))
prop.n = 0

SETS = {}
def model(name, *objs):
    root = bpy.data.objects.new(name, None); bpy.context.collection.objects.link(root)
    for o in flat(objs): o.parent = root
    SETS[name] = root

# ---------------- 1. SAO BANG: tiem kich da dung ----------------
b = [loft([(1.75, .03, .03, 0), (1.4, .16, .14, 0), (.8, .3, .27, .03), (0, .4, .32, .04), (-.8, .38, .28, .03), (-1.25, .28, .22, .02)], "Body"),
     loft([(1.78, .02, .02, 0), (1.42, .165, .145, 0), (1.3, .2, .175, .003)], "Team"),
     ell(0, .55, .27, .19, .5, .2, "Glass"),
     wing([(.3, .55), (1.45, -.55), (1.5, -.95), (.3, -.8)], .08, 0, "Team"),
     wing([(1.18, -.3), (1.47, -.57), (1.52, -.97), (1.2, -.91)], .1, 0, "Accent"),
     wing([(.25, -.85), (.8, -1.2), (.8, -1.45), (.25, -1.3)], .06, .05, "Body"),
     fin([(-.55, .22), (-1.1, .85), (-1.4, .85), (-1.3, .2)], .06, .24, "Team", .3)]
for s in (1, -1):
    b += [loft([(.45, .12, .13, -.08), (.4, .16, .17, -.08), (-1.3, .17, .17, -.02), (-1.45, .13, .13, -.02)], "Dark", x=s * .36),
          loft([(-1.44, .1, .1, -.02), (-1.5, .07, .07, -.02)], "Glow", x=s * .36),
          loft([(.55, .035, .035, -.1), (-.3, .05, .05, -.1)], "Dark", x=s * .85)]
model("Plane_SaoBang", join(b, "Body_1"))

# ---------------- 2. THIET GIAP: oanh tac co hang nang ----------------
b = [loft([(1.35, .22, .2, 0), (1.15, .42, .38, 0), (.6, .55, .5, .02), (-.3, .55, .48, .04), (-1.1, .3, .28, .12), (-1.6, .14, .14, .18)], "Body", power=.8),
     ell(0, 1.05, .16, .36, .42, .32, "Glass"),
     box(0, .1, .5, .5, 1.1, .12, "Team"),
     wing([(.4, .55), (1.75, .3), (1.8, -.2), (.4, -.45)], .16, .1, "Team"),
     wing([(1.5, .36), (1.78, .3), (1.83, -.2), (1.5, -.26)], .19, .1, "Accent"),
     wing([(.1, -1.15), (.85, -1.3), (.85, -1.65), (.1, -1.65)], .1, .2, "Team"),
     fin([(-1.05, .2), (-1.35, .85), (-1.7, .85), (-1.7, .2)], .1, .72, "Team"),
     vcyl(0, -.35, .5, .68, .26, .22, "Dark", bevel=.03)]
props = []
for s in (1, -1):
    b += [loft([(.95, .13, .13, .06), (.85, .25, .25, .06), (.2, .27, .27, .06), (-.6, .12, .12, .08)], "Dark", x=s * 1.02),
          torus(s * 1.02, .8, .06, .245, .035, "Accent", "Y"),
          loft([(.35, .05, .05, .6), (-.35, .06, .06, .6)], "Dark", x=s * .1),
          loft([(1.62, .05, .05, -.22), (1.0, .06, .06, -.22)], "Dark", x=s * .2)]
    props.append(prop(s * 1.02, 1.0, .06, .52, 4))
model("Plane_ThietGiap", join(b, "Body_2"), props)

# ---------------- 3. UNG NHAN: ban tia tam xa ----------------
b = [loft([(1.5, .06, .06, 0), (1.1, .17, .15, .02), (.3, .23, .22, .04), (-.7, .2, .19, .04), (-1.3, .1, .1, .06)], "Body"),
     ell(0, .5, .2, .14, .42, .16, "Glass"),
     wing([(.12, .15), (1.0, -.35), (1.95, -.1), (1.98, -.3), (1.0, -.78), (.12, -.6)], .06, .05, "Team", .06),
     wing([(1.6, -.19), (1.95, -.1), (1.98, -.3), (1.62, -.47)], .08, .05, "Accent", .06),
     wing([(.1, 1.05), (.55, .85), (.55, .7), (.1, .75)], .05, .04, "Team"),
     fin([(-.7, .15), (-1.2, .75), (-1.45, .75), (-1.3, .1)], .05, .08, "Team", .75),
     loft([(2.25, .05, .05, -.2), (.2, .06, .06, -.2)], "Dark"),
     loft([(2.4, .09, .09, -.2), (2.15, .09, .09, -.2)], "Accent"),
     loft([(2.42, .05, .05, -.2), (2.39, .05, .05, -.2)], "Glow"),
     box(0, .2, -.2, .2, .9, .2, "Dark"),
     loft([(-1.0, .16, .16, .05), (-1.42, .13, .13, .05)], "Dark"),
     loft([(-1.4, .1, .1, .05), (-1.47, .07, .07, .05)], "Glow")]
model("Plane_UngNhan", join(b, "Body_3"))

# ---------------- 4. ONG THO: canh quat nghieng ho tro ----------------
b = [ell(0, .2, .05, .52, .85, .45, "Body", 3),
     ell(0, .68, .16, .37, .42, .31, "Glass", 3),
     loft([(-.4, .26, .25, .1), (-1.2, .1, .1, .18), (-1.5, .07, .07, .2)], "Body"),
     torus(0, -.2, .05, .47, .055, "Accent", "Y"), torus(0, -.45, .07, .35, .05, "Accent", "Y"),
     wing([(.3, .3), (1.25, .2), (1.25, -.15), (.3, -.25)], .12, .2, "Team"),
     wing([(.05, -1.2), (.55, -1.35), (.55, -1.6), (.05, -1.55)], .07, .2, "Team"),
     fin([(-1.1, .22), (-1.4, .75), (-1.65, .75), (-1.55, .2)], .07, 0, "Team", both=False),
     box(0, -.05, .5, .42, .13, .08, "Glow", .01), box(0, -.05, .5, .13, .42, .08, "Glow", .01)]
props = []
for s in (1, -1):
    b += [torus(s * 1.32, .02, .24, .58, .06, "Team"), vcyl(s * 1.32, .02, -.02, .28, .12, .14, "Dark"),
          box(s * 1.32, .02, .22, 1.14, .07, .05, "Dark", .01),
          loft([(1.05, .04, .04, -.2), (.4, .05, .05, -.2)], "Dark", x=s * .25)]
    props.append(prop(s * 1.32, .02, .33, .52, 3, True))
model("Plane_OngTho", join(b, "Body_4"), props)

# ---------------- MOI TRUONG ----------------
random.seed(7)
def rock(name, seed, r=1.2, top=1.1, bottom=-3.4):
    bm = bmesh.new(); n = 11; levels = 9; rings = []
    for l in range(levels):
        t = l / (levels - 1); z = bottom + (top - bottom) * t
        rr = r * (.12 + .93 * t ** .6 + .06 * math.sin(t * 9 + seed))
        rings.append([bm.verts.new((rr * math.cos(2 * math.pi * i / n) * (1 + .28 * noise.noise(Vector((i * 1.7, l * .8, seed * 5.1)))),
                                    rr * math.sin(2 * math.pi * i / n) * (1 + .28 * noise.noise(Vector((i * 1.3 + 9, l * .8, seed * 3.3)))),
                                    z + .15 * noise.noise(Vector((i * 2.1, l, seed))))) for i in range(n)])
    for a, c in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i]))
    bm.faces.new(rings[-1])
    parts = [finish(bm, "Rock", angle=15)]
    parts.append(vcyl(0, 0, top - .25, top + .12, r * 1.05, r * .85, "Grass", 9, .06))
    for k in range(2):
        a = seed * 2 + k * 2.6; x, f = .5 * r * math.cos(a), .5 * r * math.sin(a); h = .5 + .25 * k
        parts.append(vcyl(x, f, top + .1, top + .1 + h, .34, .02, "Grass", 7))
    model(name, join(parts, name + "_m"))
for i in range(3): rock("Rock_%d" % i, i + 1)

b = [box(0, 0, 0, 1.55, 1.55, 1.3, "Wood", .05)]
for x in (-1, 1):
    for y in (-1, 1): b.append(box(x * .72, y * .72, 0, .26, .26, 1.45, "Metal", .03))
for z in (-1, 1):
    for s in (-1, 1): b += [box(0, s * .76, z * .6, 1.6, .16, .2, "Metal", .02), box(s * .76, 0, z * .6, .16, 1.6, .2, "Metal", .02)]
b += [box(0, 0, .67, .7, .7, .08, "Accent", .02), vcyl(0, 0, -.95, -.65, .3, .55, "Dark"), vcyl(0, 0, -1.05, -.94, .22, .26, "Glow")]
model("Crate", join(b, "Crate_m"))

b = [ell(0, 0, 0, 1.15, 1.15, .75, "Cloud", 3)]
for i in range(7):
    a = i * 2 * math.pi / 7 + .3; r = random.uniform(.5, .75)
    b.append(ell(.85 * math.cos(a), .85 * math.sin(a), random.uniform(-.15, .2), r, r, r * .8, "Cloud", 3))
model("Cloud", join(b, "Cloud_m"))

b = [vcyl(0, 0, -.9, -.2, 1.6, 3.1, "Metal", 8, .08), vcyl(0, 0, -.2, .1, 3.2, 3.1, "Body", 8, .06), vcyl(0, 0, .08, .16, 2.5, 2.5, "Team", 32),
     vcyl(0, 0, .1, .5, 1.5, 1.2, "Dark", 8, .06), torus(0, 0, 1.0, 1.25, .1, "Accent"), torus(0, 0, 2.1, .95, .08, "Accent"),
     vcyl(0, 0, -1.5, -.85, .5, 1.1, "Dark"), vcyl(0, 0, -1.7, -1.45, .4, .48, "Glow")]
for i in range(4):
    a = math.pi / 4 + i * math.pi / 2; c, s = math.cos(a), math.sin(a)
    b += [box(1.25 * c, 1.25 * s, 1.1, .3, .3, 2.2, "Team", .05), vcyl(2.55 * c, 2.55 * s, .1, .7, .3, .24, "Metal"), ell(2.55 * c, 2.55 * s, .8, .22, .22, .22, "Glow")]
bm = bmesh.new()
q = [bm.verts.new((.6 * math.cos(i * math.pi / 3), .6 * math.sin(i * math.pi / 3), 1.6)) for i in range(6)]
t, u = bm.verts.new((0, 0, 2.9)), bm.verts.new((0, 0, .6))
for i in range(6): bm.faces.new((q[i], q[(i + 1) % 6], t)); bm.faces.new((q[(i + 1) % 6], q[i], u))
crystal = join([finish(bm, "Glow", angle=5)], "RotorY_Crystal")
model("BaseCore", join(b, "BaseCore_m"), crystal)

b = [vcyl(0, 0, -.12, .12, .62, .62, "Body", 20, .05), torus(0, 0, 0, .64, .08, "Accent"),
     box(0, 0, .14, .75, .24, .12, "Grass", .02), box(0, 0, .14, .24, .75, .12, "Grass", .02)]
model("RepairKit", join(b, "RepairKit_m"))

b = [loft([(.5, .02, .02, 0), (.32, .1, .1, 0), (-.35, .1, .1, 0)], "Body"), loft([(.51, .02, .02, 0), (.32, .105, .105, 0), (.22, .105, .105, 0)], "Team"),
     loft([(-.34, .08, .08, 0), (-.42, .06, .06, 0)], "Glow"), wing([(.05, -.1), (.28, -.35), (.05, -.35)], .03, 0, "Dark", bevel=0),
     fin([(-.1, 0), (-.35, .28), (-.35, 0)], .03, 0, "Dark", both=False)]
model("Missile", join(b, "Missile_m"))

b = [ell(0, 0, 0, 4.2, 3.2, .9, "Sand", 3), ell(.3, .2, .45, 2.8, 2.1, .9, "Grass", 3)]
for i in range(5):
    a = i * 1.35; x, f, h = 1.6 * math.cos(a), 1.2 * math.sin(a), random.uniform(1.5, 2.2)
    b.append(vcyl(x, f, .8, 1 + h, .13, .08, "Wood", 7))
    for k in range(6):
        d = k * math.pi / 3 + a; L = 1.0; bm = bmesh.new(); z = 1 + h
        p = [(0, .0, 0), (.45, .2, .12), (L, 0, -.4), (.45, -.2, .12)]
        lo = [bm.verts.new((x + u * math.cos(d) - v * math.sin(d), -f + u * math.sin(d) + v * math.cos(d), z + w - .04)) for u, v, w in p]
        hi = [bm.verts.new(v.co + Vector((0, 0, .06))) for v in lo]
        bm.faces.new((lo[0], lo[1], lo[2])); bm.faces.new((lo[0], lo[2], lo[3])); bm.faces.new((hi[0], hi[1], hi[2])); bm.faces.new((hi[0], hi[2], hi[3]))
        for m in range(4): bm.faces.new((lo[m], lo[(m + 1) % 4], hi[(m + 1) % 4], hi[m]))
        b.append(finish(bm, "Grass"))
model("Island", join(b, "Island_m"))

# ---------------- XUAT FBX ----------------
os.makedirs(OUT, exist_ok=True)
for name, root in SETS.items():
    if name.startswith(("Plane_", "Rock_", "BaseCore", "Island")): continue  # da thay bang build_fleet.py va build_world.py
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for c in root.children: c.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, bake_anim=False, add_leaf_bones=False)
    tris = sum(len(p.vertices) - 2 for c in root.children for p in c.data.polygons)
    print("EXPORT", name, tris, "tris")

# ---------------- ANH PREVIEW ----------------
for i, (name, root) in enumerate(SETS.items()):
    root.location = ((i % 4) * 5.2, (i // 4) * 7.5, 0)
    if name == "Island": root.scale = (.55,) * 3
sc = bpy.context.scene
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 27
tgt = Vector((7.8, 9.5, 0)); d = Vector((-.25, -.75, .95)).normalized(); cam.location = tgt + d * 60; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.5; sun.rotation_euler = (.6, .4, .3); sc.collection.objects.link(sun)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get("Background") or w.node_tree.nodes.new("ShaderNodeBackground")
bg.inputs[0].default_value = (.35, .6, .85, 1); bg.inputs[1].default_value = .7
sc.render.resolution_x, sc.render.resolution_y = 1500, 1300; sc.render.filepath = PREVIEW
sc.view_settings.view_transform = "Standard"
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), "BayBay_Models.blend"))
bpy.ops.render.render(write_still=True)
