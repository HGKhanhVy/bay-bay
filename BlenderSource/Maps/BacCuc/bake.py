"""Blender 5.3 • run with -b --factory-startup -P bake.py. All coordinates in metres."""
import bpy, math, random, struct, sys
from pathlib import Path
from mathutils import Vector as V
from mathutils.geometry import delaunay_2d_cdt
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi
import bmesh
D=Path(__file__).resolve().parent
quick='draft' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
R=random.Random(3210)
u=R.uniform
def group(name):
    global col
    col=bpy.data.collections.new(name)
    sc.collection.children.link(col)
    return col
def obj(name,data):
    o=bpy.data.objects.new(name,data)
    col.objects.link(o)
    return o
def rgb(s):
    if type(s)!=str:return V(s)
    return V([int(s[i:i+2],16)/255 for i in (0,2,4)])
def lin(v):
    return tuple((x/12.92 if x<.04045 else ((x+.055)/1.055)**2.4) for x in rgb(v))+(1,)
def mix(a,b,t):return rgb(a).lerp(rgb(b),max(0,min(1,t)))
def paint(name):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nt=m.node_tree
    nt.nodes.clear()
    node=nt.nodes.new
    v=node("ShaderNodeVertexColor");v.layer_name='Frost';v.location=(-350,0)
    e=node("ShaderNodeEmission")
    output=node("ShaderNodeOutputMaterial");output.location=(240,0)
    nt.links.new(v.outputs[0],e.inputs[0]);nt.links.new(e.outputs[0],output.inputs[0])
    return m
mats=[paint(n) for n in ('Snow • lavender','Ice • caustics','Station • enamel','Signal • lantern','Glacier • crystal')]
batch=[]
def mesh(name,verts,faces,kind=1,tint=None,solid=True):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces);data.update()
    o=obj(name,data)
    data.materials.append(mats[kind])
    o['style']=kind
    o['solid']=solid
    o['tone']=tint or ''
    batch.append(o)
    return o
# Project the reference plan onto the upper deck and onto the floes independently.
H=180
W=1672;Y=941
f=3010;dist=1320
a=math.radians(19.6);s=sin(a);c=cos(a)
def xyz(x,y,z=H):
    v=(300-y)/f
    dy=(dist*v-(z-H)*(c+v*s))/(s-v*c)
    return V(((x-836)*(dist+dy*c-(z-H)*s)/f,dy,z))
def loop(n,r=1,offset=0):
    for j in range(n):
        t=2*pi*j/n+offset
        yield cos(t)*r,sin(t)*r
def drum(name,p,r,b,h,tint,k=2,n=8,offset=0,solid=True):
    pts=[V(p)+V((x*scale,y*scale,z)) for scale,z in [(r,0),(b,h)] for x,y in loop(n,1,offset)]
    faces=[tuple(reversed(range(n))),tuple(range(n,n*2))]
    faces+=[(j,(j+1)%n,(j+1)%n+n,j+n) for j in range(n)]
    return mesh(name,pts,faces,k,tint,solid)
def box(name,p,size,tint,k=2,bevel=.0,solid=True):
    x,y,z=[v*.5 for v in size]
    o=mesh(name,[V(p)+V((i*x,j*y,l*z)) for l in (-1,1) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)],k,tint,solid)
    if bevel:
        bm=bmesh.new();bm.from_mesh(o.data)
        bmesh.ops.bevel(bm,geom=list(bm.edges),offset=bevel,segments=1,affect='EDGES')
        bm.to_mesh(o.data);bm.free()
    return o
def shard(name,p,rx,ry,h,bias=0,crystal=False,solid=True):
    verts=[];faces=[];n=R.randint(9,13)
    for k,(level,scale) in enumerate([(-.08,1),(.39,.61),(.78,.205)]):
        for j,(x,y) in enumerate(loop(n)):
            noise=u(.75,1.2)
            verts.append(V(p)+V((rx*(x*scale*noise+bias*level),ry*(y*scale*noise+.25*level),h*(level+u(-.07,.07)))))
            if k:
                i=(k-1)*n+j;l=(k-1)*n+(j+1)%n
                faces.extend([(i,l,i+n),(i+n,l,l+n)])
    verts.append(V(p)+V((rx*bias,ry*.24,h)))
    faces.extend([(n*2+j,n*2+(j+1)%n,3*n) for j in range(n)])
    faces.append(tuple(reversed(range(n))))
    if h<0:faces=[t[::-1] for t in faces]
    return mesh(name,verts,faces,4 if crystal else 1,'Peak' if h>0 else 'Berg',solid)
def coast(path,step,noise):
    out=[]
    for A,B in zip(path,path[1:]+path[:1]):
        length=(B-A).length
        for j in range(max(1,round(length/step))):
            p=A.lerp(B,j/max(1,round(length/step)))
            if j:p+=V((u(-noise,noise),u(-noise,noise),0))
            out.append(p)
    return out
def shelf(name,rings,depth,solid=True):
    # Solid annular surface, with the same topology on the underside. No cap across the rift.
    n=sum(map(len,rings));P=sum(rings,[]);F=[];j=0
    for ring in rings:F.append(list(range(j,j+len(ring))));j+=len(ring)
    def inside(p,ring):
        x,y=p[:2]
        return sum(1 for a,b in zip(ring,ring[1:]+ring[:1]) if (a.y>y)!=(b.y>y) and x<(b.x-a.x)*(y-a.y)/(b.y-a.y)+a.x)%2
    h=P[0].z
    x0=min(p.x for p in P);x1=max(p.x for p in P)
    y0=min(p.y for p in P);y1=max(p.y for p in P)
    for _ in range(340 if len(rings)>1 else 6):
        p=V((u(x0,x1),u(y0,y1),h))
        if sum(inside(p,ring) for ring in rings)==1:P.append(p)
    edges=[(a,b) for f0 in F for a,b in zip(f0,f0[1:]+f0[:1])]
    vs,_,fs,_,_,_=delaunay_2d_cdt([v.xy for v in P],edges,F,0,.00001)
    assert len(vs)==len(P)
    fs=[tuple(tri) for tri in fs if sum(inside(sum((vs[i] for i in tri),V((0,0)))/3,ring) for ring in rings)==1]
    top=[V((v.x,v.y,h)) for v in vs]
    bottom=[V((v.x,v.y,h-depth*u(.82,1.18))) for v in vs]
    mesh(name+' • wind crust',top,fs,0,None,solid)
    mesh(name+' • blue vault',bottom,[t[::-1] for t in fs],1,'Vault',solid)
    for b,ring in enumerate(rings):
        v=[];faces=[];m=len(ring)
        ctr=sum(ring,V((0,0,0)))/m
        for k in range(4):
            for j,p in enumerate(ring):
                idx=F[b][j]
                base=bottom[idx]
                if k==0:r=p
                elif k==3:r=base
                else:
                    r=p.lerp(base,u(.055,.15) if k==1 else u(.32,.77))
                    r+=V((u(-1,1),u(-1,1),0))*min(depth*.075,2.9)
                v.append(r)
                if k:
                    i=(k-1)*m+j;l=(k-1)*m+(j+1)%m
                    faces.extend([(i,i+m,l),(l,i+m,l+m)])
        if sum(p.x*q.y-q.x*p.y for p,q in zip(ring,ring[1:]+ring[:1]))<0:faces=[t[::-1] for t in faces]
        if b:faces=[t[::-1] for t in faces]
        o=mesh(name+' • facets',v,faces,1,'Wall',solid);o['surface']=h;o['depth']=depth
group('01  |  Crosswind shelf')
outline=[(26,117),(132,101),(230,101),(330,115),(470,143),(603,180),(771,204),(843,209),(990,194),(1144,164),(1310,108),(1475,78),(1580,96),(1635,118),(1615,130),(1517,150),(1458,171),(1370,189),(1298,219),(1191,240),(1132,264),(1196,310),(1293,337),(1388,391),(1498,429),(1604,451),(1752,530),(1860,598),(1642,618),(1518,604),(1424,564),(1354,542),(1280,517),(1140,485),(1080,458),(1134,443),(1040,414),(906,376),(828,394),(745,402),(643,435),(603,466),(525,481),(422,543),(288,563),(201,610),(57,647),(-85,674),(-191,646),(-170,553),(40,486),(181,438),(314,405),(415,360),(541,328),(679,278),(563,248),(467,239),(344,204),(254,178),(136,151),(49,130)]
hole=[(687,277),(706,264),(733,255),(729,242),(798,233),(850,213),(889,227),(946,236),(990,253),(974,270),(997,283),(977,311),(922,339),(880,348),(852,379),(750,391),(703,371),(720,346),(690,332),(690,315),(672,298),(696,301)]
shelf('Rift',[coast([xyz(*p) for p in path],9,1.8) for path in (outline,hole)],28)
group('02  |  Subglacial keels')
for x,y,r,h in [(150,132,40,79),(234,152,35,75),(270,160,58,98),(378,185,37,40),(501,224,41,39),(1367,182,58,97),(1492,136,47,60),(1562,119,32,47),(1428,539,43,87),(1558,573,32,55),(1330,502,33,60),(1172,455,26,38),(1057,393,35,68),(875,398,23,34),(770,398,20,42),(429,494,48,69),(302,507,40,57),(150,570,53,95),(35,611,45,68)]:
    p=xyz(x,y);p.z-=17
    shard('Pendant',p,r,r*.84,-h,u(-.4,.4))
    shard('Needle',p+V((r*.72,0,0)),r*.53,r*.48,-h*.75)
group('03  |  Wind ridges')
for x,y,r,h,b in [(190,111,72,35,-.52),(377,132,61,27,-.42),(475,160,47,25,-.6),(411,168,53,20,-.34),(650,195,33,12,-.4),(1425,112,95,36,.65),(1461,111,46,48,.58),(1196,193,69,38,.67),(622,359,41,36,-.37),(417,423,56,24,-.27),(205,513,55,23,-.42),(677,392,33,16,.53),(1062,366,37,13,-.38),(1325,506,55,39,.32),(1515,477,30,12,.42)]:
    p=xyz(x,y);shard('Cornice',p,r,r*.36,h,b,x==1196)
    shard('Spur',p+V((r*.55,-5,0)),r*.49,r*.28,h*.54,b)
group('04  |  Drift field')
def floe(x,y,z,w,d,deep,cr=0,solid=True):
    p=xyz(x,y,z)
    k=(dist+p.y*c-(z-H)*s)/f
    r=w*k/2
    path=[p+V((i*r*u(.72,1.19),j*d*k*u(.82,1.15),0)) for i,j in loop(12)]
    shelf('Floe',[coast(path,10,1.1)],deep*.44,solid)
    shard('Blue root',p-V((0,0,deep*.22)),r*.91,d*k*.93,-deep*1.17,.14,False,solid)
    if cr:
        for j,amp in enumerate([1,.53,.36]):
            shard('Spindrift',p+V(([0,-.49,.59][j]*r,0,0)),r*amp*.49,r*amp*.31,cr*amp,.53 if x<1000 else -.38,True,solid)
for row in [(1170,739,34,361,85,68,54),(991,685,38,162,42,38),(895,587,46,172,44,40,55),(805,623,37,146,39,40),(737,539,66,80,22,27),(646,578,60,155,38,35),(632,716,37,115,37,36),(544,744,36,97,25,20),(1024,629,41,70,21,23),(1066,655,42,37,12,18),(760,603,39,71,16,23),(135,298,98,122,32,36,10),(211,324,97,83,28,30),(286,359,98,132,26,34),(351,369,93,83,32,26,23),(1410,355,91,88,25,26),(1474,323,92,64,25,16),(1510,294,97,94,32,29),(1554,272,96,62,22,31),(1594,245,103,95,22,34)]:
    floe(*row)
group('05  |  Horizon')
for x,y in [(400,73),(561,75),(680,102),(851,76),(1196,85),(1636,189),(467,783)]:
    floe(x,y,-126,93 if x==680 else 42,14,44,13,False)
group('06  |  Borealis radar')
orange='f7751d';navy='173559';white='fff7ee';blue='2667b1';metal='6073a5'
def tower(x,y,tall,outer=False):
    p=xyz(x,y);h=tall
    for z,r,b,d,m in [(-.5,9,8,1.8,navy),(1,8.4,7.7,1.4,orange),(2,6,2,h*.62,white if outer else orange),(h*.63,3,2,1.6,navy),(h*.68,2.2,1.2,h*.25,orange),(h*.87,3.1,3,.8,navy),(h*.91,2,1.4,h*.14,'52f8ff' if outer else 'ffad25')]:
        drum('Gate lantern',p+V((0,0,z)),r,b,d,m,3 if z==h*.91 else 2,4,pi/4)
    for i in [-1,1]:
        for j in [-1,1]:
            drum('Buttress',p+V((i*3,j*3,2)),1.9,.27,h*.51,orange if outer else navy,2,4)
for x,y in [(77,119),(1596,118),(73,631),(1549,585)]:tower(x,y,19,True)
tower(766,233,29);tower(1024,319,30)
q=xyz(1026,237)
def station(n,p,d,m,b=.3,k=2):
    return box(n,q+V(p),d,m,k,b)
for dx,dy,w,h in [(0,0,25,17),(17,2,14,10),(-12,-4,11,12)]:
    station('Footing',(dx,dy,.7),(w+2,17,2),navy)
    station('Polar lab',(dx,dy,h/2+1),(w,16,h),blue,1.5)
    station('Eave',(dx,dy,h+1),(w+1,17,1.5),navy)
    station('Snowcap',(dx,dy,h+1.85),(w,16,.55),white,.15)
    for j in range(3):
        pos=dx+(j-1)*w*.27
        station('Frame',(pos,dy-8,h*.63),(w*.25,1,4.6),navy)
        station('Window',(pos,dy-8.56,h*.63),(w*.17,.4,3.1),'63eaff',.12,3)
    for j in range(4):station('Cooling',(dx+w*.5,dy+j*2-3,h*.5),(1,1,h*.53),metal)
for i in range(5):station('Step',(-12,-14-i,1.95-i*.38),(8,1.4,.55),metal,.1)
for r,h,z,m in [(10.8,2,18,navy),(8.9,2.5,20,metal),(8.5,1,22,orange)]:
    drum('Bearing',q+V((0,0,z)),r,r,h,m,2,16)
bm=bmesh.new();bmesh.ops.create_icosphere(bm,subdivisions=2,radius=10.4)
bm.verts.index_update()
mesh('Doppler radome',[v.co+q+V((0,0,30)) for v in bm.verts],[[v.index for v in t.verts] for t in bm.faces],2,'fff6eb');bm.free()
for z,r,d,m in [(9,1.5,13,navy),(21,.8,21,metal),(42,.38,9,navy),(50,.7,1.6,'ff5c20')]:
    drum('Aerial',q+V((17,3,z)),r,r*.61,d,m,3 if z==50 else 2)
for x,y in [(913,219),(957,232),(958,338),(736,236)]:
    p=xyz(x,y)
    for j in range(5):
        box('Edge stripe',p+V(((j-2)*4,0,1.55)),(4,2.5,3.5),orange if j%2==0 else white,2,.25)
    for i in (-9,9):box('Anchor',p+V((i,0,2)),(2,3,5),orange,2,.24)
# Bake per-facet sunset response for the shared Blender and Unity palette.
allv=[];allf=[]
for o in batch:
    if not o['solid']:continue
    ofs=len(allv)
    allv.extend(v.co.copy() for v in o.data.vertices)
    allf.extend(tuple(i+ofs for i in p.vertices) for p in o.data.polygons)
tree=BVHTree.FromPolygons(allv,allf)
sun=V((-.64,.48,.95)).normalized()
def shade(o):
    me=o.data;k=o['style'];tone=o['tone']
    attr=me.color_attributes.new(name='Frost',type='FLOAT_COLOR',domain='CORNER')
    for poly in me.polygons:
        n=poly.normal;light=max(0,n.dot(sun));p=poly.center
        glow=max(0,1-math.hypot(p.x,p.y)/160)
        if k==0:base=mix('b4c5ef','fff4ff',u(.55,.94))
        elif k==2:base=rgb(tone)*(u(.94,1.04)*(.77+.36*light+.09*n.z))
        elif k==3:base=rgb(tone)*1.23
        elif tone=='Peak':
            base=mix('23568d','61dbef',u(.09,.58)+light*.4)
            if k==4:base=mix('07aaca','89ffff',u(.08,.72)+.25*light)
            if n.z>.74 and (k!=4 or n.z>.84):base=mix('bbd4ff','fffafa',.08+light)
        elif tone=='Vault':base=mix('122f72','288fcc',u(.14,.48)+.26*glow)
        elif tone=='Berg':base=mix('163575','2e9ed9',u(.03,.39)+.22*light)
        else:base=mix('114f99','55fafa',u(.13,.70)+light*.37+.28*glow)
        for li in poly.loop_indices:
            v=me.vertices[me.loops[li].vertex_index].co
            color=base.copy()
            if tone=='Wall':
                depth=(o['surface']-v.z)/o['depth']
                color=mix(base,'184183',depth*.23)+V((.04,.34,.27))*glow+V((0,.09,.02))
                if depth<.16:color=mix(color,'daebff',.85-depth*3.2)
            if tone=='Peak' and k==4:color=mix('058eaf',color,max(.26,n.z+.42))+V((.09,.15,.13))*max(0,n.z)
            if k==0:
                # Cast several samples towards the warm horizon.
                loc=v.lerp(p,.32)+V((0,0,.4))
                if tree.ray_cast(loc,sun,160)[0] is not None:color=mix(color,'869cd9',.75)
                if math.hypot(v.x,v.y)<110:color=mix(color,'c7ffff',.28)
            if not o['solid']:color=mix(color,'a8cdff',.56)
            attr.data[li].color=lin(color)
for o in batch:shade(o)
# Northern floes, visible to pilots emerging from the rift below the sheet.
group('04  |  North channel')
start=len(batch)
for x,y,z,r,h in [(-84,158,44,44,37),(104,184,53,50,42),(-48,266,48,41,35),(65,300,44,62,48),(-165,247,70,39,34),(14,210,34,18,16),(-190,88,42,35,26)]:
    p=V((x,y,z))
    path=[p+V((i*r*u(.75,1.16),j*r*.68*u(.75,1.16),0)) for i,j in loop(12)]
    shelf('North drift',[coast(path,9,1.5)],16)
    shard('Pendant',p-V((0,0,9)),r*.94,r*.65,-h*1.6,.14)
    shard('Ice fin',p,r*.46,r*.35,h,.55,True)
    shard('Spur',p+V((-r*.48,-2,0)),r*.23,r*.22,h*.55,.27,True)
for o in batch[start:]:shade(o)
# Unity retains the actual rift, hanging crystals and structures as concave collision geometry.
out=D.parents[2]/'Assets/_Game/Resources/FreeFlight/Arctic'
out.mkdir(exist_ok=True,parents=True)
if not quick:
    chunks={}
    pack=struct.Struct('<fffBBBB').pack
    for o in batch:
        key=o.users_collection[0].name.split()[0]
        buf=chunks.setdefault(key,bytearray())
        me=o.data
        for tri in me.loop_triangles:
            if tri.area<.00001:continue
            for li in tri.loops:
                v=me.vertices[me.loops[li].vertex_index].co
                color=me.color_attributes['Frost'].data[li].color_srgb
                buf+=pack(v.x,v.z,v.y,*(min(255,round(255*x)) for x in color[:3]),o['style'])
    with (out/'Rift.bytes').open('wb') as stream:
        stream.write(b'ICE1'+struct.pack('<i',len(chunks)))
        for k,buf in chunks.items():
            stream.write(bytes([len(k)])+k.encode()+struct.pack('<i',len(buf)//16)+buf)
            print('ICE',k,len(buf)//48)
group('90  |  Look development')
def camera(name,p,target,lens):
    cam=obj(name,bpy.data.cameras.new(name));cam.location=p;cam.data.lens=lens;cam.data.clip_end=6500
    cam.rotation_euler=(V(target)-V(p)).to_track_quat('-Z','Y').to_euler()
    return cam
hero=camera('03  |  Polar Rift',(0,-dist*c,H+dist*s),(0,0,H),f*36/W)
hero.data.shift_y=(300-Y/2)/W
sc.camera=hero
camera('Approach',(0,-315,235),(0,0,161),26)
camera('Under ice',(-139,-142,106),(70,46,119),24)
world=sc.world=bpy.data.worlds.new('Marine layer');world.use_nodes=True
Wn=world.node_tree
t=Wn.nodes.new('ShaderNodeTexCoord');t.location=(-800,-380)
img=Wn.nodes.new('ShaderNodeTexImage');img.image=bpy.data.images.load(str(D/'Dawn.png'));img.image.pack();img.location=(-570,-370)
Wn.links.new(t.outputs['Window'],img.inputs[0])
bg=next(n for n in Wn.nodes if n.type=='BACKGROUND');Wn.links.new(img.outputs[0],bg.inputs[0])
sc.render.engine='CYCLES';sc.cycles.samples=3 if quick else 7;sc.cycles.max_bounces=0
sc.render.resolution_x=W;sc.render.resolution_y=Y;sc.render.resolution_percentage=60 if quick else 100
sc.view_settings.view_transform='Standard'
sc.render.image_settings.file_format='PNG'
sc.render.filepath=str(D/('draft.png' if quick else 'BacCuc.png'))
# The scale ship and suspended powder are presentation layers only.
group('91  |  Approach • Xich Ung')
asset=D.parent.parent/'Fleet'/'XichUng.blend'
if asset.exists():
    with bpy.data.libraries.load(str(asset)) as (a,b):b.objects=a.objects
    for o in b.objects:
        if o and o.type in ('EMPTY','MESH') and not o.name.startswith('Collider'):col.objects.link(o)
    root=bpy.data.objects['Plane_XichUng']
    root.location=xyz(346,776,111);root.scale=(2.58,)*3
    root.rotation_euler=(.14,.23,-.64)
    bpy.context.view_layer.update()
    for name in ('Engine_Exhaust_L','Engine_Exhaust_R'):
        o=bpy.data.objects.get(name)
        if o:
            d=V((-46,-81,-3))
            ray=drum('Vapour',V((0,0,0)),.94,.05,d.length,'83dcff',3)
            shade(ray);ray.location=o.matrix_world.translation;ray.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    l=bpy.data.lights.new('Ship key','SUN');l.energy=3.2
    obj('Ship key',l).rotation_euler=(.6,.2,-.7)
group('92  |  Wind and refraction')
vs=[];fs=[]
for i in range(2800):
    pt=R.choice([xyz(431,147),xyz(590,285),xyz(1205,173),xyz(1327,368),xyz(1203,499),xyz(267,570),xyz(851,222)])
    pt+=V((u(-59,59),u(-12,12),R.expovariate(.18)))
    r=u(.055,.36)
    j=len(vs);vs.extend([pt,pt+V((r*1.2,0,r)),pt+V((-r*.75,0,r))]);fs.append((j,j+1,j+2))
shade(mesh('Snow drift',vs,fs,3,'ecfcff',False))
def halo(p,r,alpha,tint):
    bm=bmesh.new();bmesh.ops.create_icosphere(bm,subdivisions=2,radius=r)
    me=bpy.data.meshes.new('Mist');bm.to_mesh(me);bm.free();ob=obj('Mist',me);ob.location=p
    m=bpy.data.materials.new('Refracted light');m.use_nodes=True;me.materials.append(m)
    nt=m.node_tree;nt.nodes.clear();node=nt.nodes.new
    out=node('ShaderNodeOutputMaterial');mix=node('ShaderNodeMixShader')
    t=node('ShaderNodeBsdfTransparent');e=node('ShaderNodeEmission');e.inputs[0].default_value=lin(tint)
    mix.inputs[0].default_value=alpha
    nt.links.new(t.outputs[0],mix.inputs[1]);nt.links.new(e.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],out.inputs[0])
for j in range(6):halo((0,0,105),50+j*11,.041,'25faff')
for p in [xyz(766,233),xyz(1024,319)]:
    for j in range(3):halo(p+V((0,0,29)),2.2+1.25*j,.1,'ff9515')
sc.cycles.transparent_max_bounces=32
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active;sp.clip_end=7000;sp.clip_start=.15;sp.overlay.show_overlays=False
        sp.shading.type='SOLID';sp.shading.light='FLAT';sp.shading.color_type='VERTEX'
        sp.region_3d.view_perspective='CAMERA';sp.region_3d.view_camera_zoom=14;sp.region_3d.view_distance=640;sp.region_3d.view_location=(0,0,H);sp.region_3d.view_rotation=hero.rotation_euler.to_quaternion()
if not quick:
    sc['Source']='03-Bac-Cuc.png • 1672 x 941'
    sc['Scale']='Deck 180 m. Center rift at X=0 Y=0. All collidable except horizon islands.'
    bpy.context.preferences.filepaths.save_version=0
    sc.render.filepath='//BacCuc.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(D/'SKY_BANG_03_KheBangBacCuc.blend'),compress=True)
    sc.render.filepath=str(D/'BacCuc.png')
bpy.ops.render.render(write_still=True)
