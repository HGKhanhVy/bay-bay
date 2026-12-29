"""Build SSR stages II-V in an isolated Blender. See Docs/SSR-Evolution.md."""
from pathlib import Path
from math import sin, cos, pi, radians
import sys, json, uuid, re
import bpy, bmesh
from mathutils import Vector, Matrix

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from export_specialists import SHIPS, bake, OUT
SOURCE=HERE/'Evolution'
GAME=OUT/'Resources'/'Evolution'
PROOF=HERE.parent/'Logs'/'Evolution'
for folder in (SOURCE,GAME,PROOF):
    folder.mkdir(parents=True,exist_ok=True)

def link(o,parent):
    collection.objects.link(o)
    o.parent=parent
    return o

def joint(name,pos=(0,0,0),delta=None,turn=(0,0,0)):
    o=link(bpy.data.objects.new(name,None),group)
    o.empty_display_size=.16
    o.location=pos
    if delta is not None:
        for f,k in [(1,0),(32,1),(72,1),(104,0)]:
            o.location=Vector(pos)+Vector(delta)*k
            o.rotation_euler=[radians(a)*k for a in turn]
            for key in ('location','rotation_euler'):
                o.keyframe_insert(data_path=key,frame=f)
    return o

def material(key,hexval,metal=.55,rough=.28,emit=0):
    m=bpy.data.materials.new('Evolution | '+key)
    m.use_nodes=True
    rgb=tuple((int(hexval[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1.,)
    m.diffuse_color=rgb
    p=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
    for k,v in [('Base Color',rgb),('Metallic',metal),('Roughness',rough),('Emission Color',rgb),('Emission Strength',emit)]:
        p.inputs[k].default_value=v
    mats[key]=m
    palette[key]=key

def solid(parent,name,verts,faces,colors,bevel=0):
    # All profiles use aircraft coordinates. Keep the parent pivot in its native space.
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    if isinstance(colors,str): colors=[colors]*len(faces)
    keys=list(dict.fromkeys(colors))
    for key in keys: mesh.materials.append(mats[key])
    for p,c in zip(mesh.polygons,colors): p.material_index=keys.index(c)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges),name
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    o=link(bpy.data.objects.new(name,mesh),parent)
    # Existing animated drone and wing parents have offsets in their rest matrices.
    if parent in group.children or parent==group:
        o.location=-parent.location
    else:
        o.matrix_parent_inverse=parent.matrix_world.inverted()
    if bevel:
        mod=o.modifiers.new('Edge polish','BEVEL')
        mod.width=bevel
        mod.segments=1
        mod.harden_normals=True
        o.modifiers.new('Plane normals','WEIGHTED_NORMAL')
    return o

def plate(p,name,xy,z,h,mat,b=0,side=None):
    n=len(xy)
    vs=[(x,y,(pt[0] if pt else z)+d) for d in (0,h) for x,y,*pt in xy]
    fs=[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    return solid(p,name,vs,fs,[mat,mat]+[side or mat]*n,b)

def rail(p,name,start,end,width,h,mat,b=0):
    a,d=Vector(start),Vector(end)
    n=Vector((d.y-a.y,a.x-d.x,0)).normalized()*width*.5
    return plate(p,name,[a+n,d+n,d-n,a-n],0,h,mat,b)

def ring(p,name,c,r,w,h,mat,n=24,tilt=0,inner=None,ratio=1,phase=0):
    m=Matrix.Rotation(radians(tilt),3,'X')
    vs=[]; fs=[]; cs=[]
    for rad,z in [(r,-h/2),(r,h/2),(r-w,h/2),(r-w,-h/2)]:
        for i in range(n):
            t=phase+2*pi*i/n
            vs.append(Vector(c)+m@Vector((rad*cos(t),ratio*rad*sin(t),z)))
    for j,k in enumerate((1,2,3,0)):
        for i in range(n):
            a=(i+1)%n
            fs.append((j*n+i,j*n+a,k*n+a,k*n+i))
            cs.append(inner if j==2 and inner else mat)
    return solid(p,name,vs,fs,cs)

def cap(p,name,x,y,z,r,h,mat,n=8):
    return plate(p,name,[(x+r*cos(i*2*pi/n),y+r*sin(i*2*pi/n)) for i in range(n)],z,h,mat)

def mirrored(s,xy):
    return [(x*s,y,*z) for x,y,*z in xy]

def jewel(p,name,x,y,z,w,l):
    vs=[(x+w,y,z),(x,y+l,z),(x-w,y,z),(x,y-l,z),(x,y+.06,z+.22),(x,y,z-.09)]
    solid(p,name,vs,[(i,(i+1)%4,k) for k in (4,5) for i in range(4)],[sec,light,sec,sec]+[dark]*4)

def phantom(stage):
    if stage>=4:
        remove('Spine | phase lattice','Wingtip |','Insignia.')
        for o in root.children_recursive:
            if o.type=='MESH' and o.parent.name.startswith(('Wing_','Control_Surface_','Armor_Panels','Cloaking_Emitters')):
                inv=o.matrix_world.inverted()
                for v in o.data.vertices:
                    a=o.matrix_world@v.co
                    if abs(a.x)>3.05:
                        a.x=(1 if a.x>0 else -1)*(3.05+(abs(a.x)-3.05)*.50)
                        v.co=inv@a
        if stage==4:
            jewel(group,'Phase spine',0,-1.68,.87,.45,1.56)
        else:
            ring(group,'Diamond • socket',(0,-1.58,.712),1.04,.32,.32,dark,4,inner=sec,ratio=1.56)
            ring(group,'Diamond • pulse',(0,-1.58,.89),.945,.223,.076,light,4,ratio=1.58)
            ring(group,'Hollow diamond • rim',(0,-1.58,1.086),.97,.24,.322,pri,4,inner=sec,ratio=1.58)
            for s,tag in sides:
                rail(group,'Cloak vane',(s*.76,-1.6,.67),(s*.23,-3.52,.685),.127,.16,metal,.024)
                rail(group,'Cloak trace',(s*.76,-1.6,.83),(s*.23,-3.52,.85),.046,.033,light)
            ring(group,'Hollow diamond • inner light',(0,-1.58,1.25),.79,.08,.05,light,4,ratio=1.58)
            ring(group,'Hollow diamond • edge',(0,-1.58,1.26),.97,.037,.035,metal,4,ratio=1.58)
    for s,tag in sides:
        def panel(label,xy,h,color,b=0):
            return plate(group,label+'.'+tag,mirrored(s,xy),0,h,color,b,dark)
        panel('Mantle',[(.89,2.87,.43),(1.96,1.17,.37),(3.55,-.95,.21),(2.52,-1.41,.32),(1.19,-1.05,.49)],.15,pri,.035)
        panel('Inlaid channel',[(1.16,2.16,.64),(1.34,.74,.65),(1.83,.15,.59),(1.62,1.07,.59)],.03,dark)
        for j in range(3):
            x=s*(1.36+j*.109);y=1.31-j*.26
            rail(group,'Illusion slit',(x,y,.675-j*.01),(x+s*.12,y-.05,.675-j*.01),.055,.025,light)
        ring(group,'Emitter bezel',(s*2.27,-.42,.58),.52,.12,.2,metal,4,ratio=1.56)
        jewel(group,'Amethyst',s*2.27,-.42,.675,.42,.66)
        if stage==3:
            panel('Hook',[(5.27,-1.49,.03),(6.21,-.42,.04),(6.18,-1.94,.09),(5.79,-2.81,.1)],.16,pri,.025)
            rail(group,'Knife light',(6.21*s,-.54,.11),(6.19*s,-1.91,.15),.048,.08,light)
            for j in range(3):
                x=3.28+j*.63;y=1.16-j*.54
                panel('Serration',[(x,y,.11),(x+.7,y-.62,.09),(x+.45,y-.91,.08),(x+.06,y-.45,.14)],.115,pri,.018)
                rail(group,'Broken guide',(s*x,y,.18),(s*(x+.62),y-.55,.15),.044,.056,light)
        if stage<4: continue
        if stage==4:
            p=joint('EclipseArc_'+tag,(s*3.64,-1,.19),(s*.31,0,.09))
            for y in (.03,-2.31):
                rail(p,'Slide',(s*3.11,y,.093),(s*5.69,y,.093),.33,.176,dark,.025)
                rail(p,'Phase piston',(s*3.67,y,.27),(s*5.39,y,.27),.095,.046,light)
                for x in (3.68,5.49):
                    cap(p,'Slide • hub',s*x,y,.268,.167,.117,metal)
                    cap(p,'Slide • lock',s*x,y,.387,.089,.035,dark)
            plate(p,'Crescent',mirrored(s,[(4.58,2.83,.31),(5.88,.13,.17),(6.32,-1.13,.15),(5.84,-2.45,.17),(4.70,-5.06,.39),(5.06,-2.35,.16),(5.33,-1.13,.15),(5.03,.13,.16)]),0,.195,pri,.036)
            for y,t in [(2.83,1),(-5.06,-1)]:
                rail(p,'Arc light',(s*6.28,-1.13,.253),(s*5.84,-1.13+t*1.28,.28),.075,.094,light)
                rail(p,'Arc edge',(s*5.84,-1.13+t*1.28,.28),(s*(4.58 if t>0 else 4.7),y,.47),.068,.086,light)
            bpy.data.objects['Wing_Trail_'+tag].matrix_world.translation=Vector((s*4.7,-5.06,.44))
            continue
        for front in [True,False]:
            t=1 if front else -1
            y=.08 if front else -2.11
            x=3.62 if front else 3.66
            p=joint(('EclipseFore_' if front else 'EclipseAft_')+tag,(s*x,y,.19),
                    (s*.31,t*.12,.09),(0,0,-s*t*12))
            end=4.25 if front else -5.96
            X=4.66 if front else 5.92
            base=4.93 if front else 5.13
            rail(p,'Sliding spar',(s*(x-.55),y,.09),(s*(base+.56),y,.09),.32,.18,dark,.035)
            rail(p,'Phase piston',(s*x,y,.275),(s*base,y,.275),.085,.04,light)
            for r in [x,base+.28]:
                cap(p,'Pivot',s*r,y,.25,.162,.096,metal)
                cap(p,'Hub',s*r,y,.345,.085,.022,dark,6)
            mid=y+(end-y)*.54
            pts=[(base-.29,y-.59*t,.18),(base+.72,y-.91*t,.16),(base+.86,y+.19*t,.23),
                 (X+.4,mid,.38),(X,end,.57),(X-.48,mid,.25),(base-.15,y+.68*t,.17)]
            plate(p,'Eclipse • spear',mirrored(s,pts),0,.17,pri,.024,dark)
            plate(p,'Eclipse • chine',mirrored(s,[(base+.7,y,.42),(X+.35,mid,.565),(X,end-.14*t,.74),(X-.22,mid,.52)]),0,.034,metal)
            for a,d in [((base-.145,y+.66*t,.28),(X-.48,mid,.36)),((X-.48,mid,.36),(X,end,.68))]:
                rail(p,'Eclipse • plasma',(s*a[0],*a[1:]),(s*d[0],*d[1:]),.067,.083,light)
            if not front:
                bpy.data.objects['Wing_Trail_'+tag].matrix_world.translation=Vector((s*X,end,.62))

def foil(p,s,x,y,z,dx,dy,dz,width):
    # Swept airfoil sections, porcelain upper skin, luminous lower bevel and gold chine.
    vs=[]; fs=[]; cs=[]
    prof=[(-.50,0),(-.32,.15),(.10,.205),(.15,.205),(.43,.105),(.50,0),(.15,-.09),(-.36,-.07)]
    for j,(u,w) in enumerate([(0,.24),(.24,.81),(.54,1),(.8,.55),(1,.035)]):
        bend=.27*sin(2*pi*u)
        for f,h in prof:
            vs.append((s*(x+dx*u+bend+width*w*f),y+dy*u,z+dz*u+.16*sin(pi*u)+h*w))
        if j==0:continue
        for k,c in enumerate((pri,pri,gold,pri,pri,light,pri,metal)):
            a=(j-1)*8+k;b=(j-1)*8+(k+1)%8
            fs.append((a,b,b+8,a+8));cs.append(c)
    fs.extend([tuple(range(8)),tuple(range(32,40))]);cs.extend([metal,pri])
    o=solid(p,'Aurora • composite vane',vs,fs,cs)
    for f in o.data.polygons:
        f.use_smooth=f.index<32 and f.index%8 in (1,2,3)
    for j in range(4):
        a=8*j
        rail(p,'Aurora • ion edge',vs[a+5],vs[a+13],.05,.038,light)

def seraph(stage):
    if stage>=4:
        remove('Aegis | arc blade','Aegis | panels','Arc | inboard lamellae','Arc | lightguide','Actuator | lower brace')
        p=joint('AegisDisc',(0,-4.65,1.62),(0,0,.65))
        ring(p,'Sanctuary • dais',(0,-4.65,1.68),1.2,.37,.25,pri,24,inner=metal)
        ring(p,'Sanctuary • filigree',(0,-4.65,1.81),1.15,.046,.035,gold,24)
        cap(p,'Sanctuary • field',0,-4.65,1.58,.86,.16,light,24)
        cap(p,'Sanctuary • hub',0,-4.65,1.75,.52,.09,dark,18)
        ring(p,'Sanctuary • target',(0,-4.65,1.84),.41,.071,.035,light,16)
        if stage==5:
            halo=joint('AegisHalo',(0,-4.65,2.14),(0,0,1.45),(0,0,35))
            ring(halo,'Nimbus • gold',(0,-4.65,2.14),2.35,.073,.076,gold,48,inner=light)
            ring(halo,'Nimbus • cyan',(0,-4.65,2.135),2.247,.045,.05,light,48)
    for s,tag in sides:
        suffix='Left' if s<0 else 'Right'
        drone=bpy.data.objects['Repair_Drone_'+suffix]
        for x,y,z,tilt,r in [(4.427,.301,.535,31,1.248),(2.464,-3.879,-.458,46,1.272)]:
            for offset,a,w,c in [(.20,r+.035,.099,metal),(.266,r+.027,.038,gold)]:
                center=Vector((s*x,y,z))+Matrix.Rotation(radians(tilt),3,'X')@Vector((0,0,offset))
                ring(group,'Drive • double lip',center,a,w,.122 if c==metal else .026,c,24,tilt)
        rail(group,'Flight seam',(s*.76,1.84,.99),(s*.97,-.22,1.12),.057,.05,gold)
        ring(group,'Mender • collar',(s*2.11,3.34,.31),.62,.097,.18,pri,16,90,ratio=.78)
        ring(group,'Mender • trim',(s*2.11,3.45,.31),.62,.065,.06,gold,12,90,ratio=.78)
        if stage>=3:
            ring(drone,'Mender • levitator',(s*2.11,3.52,.885),.64,.089,.12,metal,16,inner=light)
            ring(drone,'Mender • arc',(s*2.11,3.52,.953),.605,.053,.028,light,16)
            for dx in [-.47,.47]:
                rail(drone,'Mender • strut',(s*2.11+dx*.78,3.52,.38),(s*2.11+dx*1.21,3.52,.84),.075,.059,metal)
        if stage==3:
            p=joint('ChoirTail_'+tag,(s*1.15,-2.56,.65),(s*.27,0,.06),(0,-s*14,s*10))
            foil(p,s,1,-2.34,.67,1.09,-4.45,1.48,1.01)
            foil(p,s,1.36,-2.61,.54,2.14,-3.31,1.05,.85)
        if stage<4:continue
        rail(group,'Dais • pillar',(s*.63,-3.79,.89),(s*.83,-4.69,1.63),.24,.24,metal,.035)
        rail(bpy.data.objects['AegisDisc'],'Dais • slider',(s*.78,-4.49,.69),(s*.86,-4.7,1.55),.13,.19,gold)
        wing=bpy.data.objects['Wing_Segment_'+tag]
        plate(wing,'Shield • scimitar',mirrored(s,[(4.71,2.77,.32),(5.57,2.62,.37),(6.53,1.25,.54),(6.61,-.82,.66),(5.87,.35,.53)]),0,.23,pri,.044)
        rail(wing,'Shield • trim',(5.41*s,2.59,.62),(s*6.42,1.17,.83),.064,.039,gold)
        last=(s*6.04,.94,.72)
        spec=[(5.92,.82,.76,-.61,-5.58,1.63,1.02),(6.34,.53,.84,.77,-5.12,1.23,1.04),
              (6.44,1.06,.81,2.22,-4.13,.97,1.06)]
        if stage==5:
            spec=[(5.74,.68,.87,-1.26,-6.43,1.98,1.15),(6.06,.17,.86,.26,-6.08,1.65,1.05),
                  (6.49,.34,.88,1.57,-5.17,1.17,1.15),(6.52,1.02,.77,2.76,-4.05,.75,1.13),
                  (6.02,1.71,.64,3.51,-2.62,.37,.98)]
        for i,(x,y,z,dx,dy,dz,w) in enumerate(spec):
            center=(s*x,y,z)
            rail(wing,'Gold • linkage',last,center,.20,.09,gold)
            cap(wing,'Aegis • pivot',*center,.195,.12,metal)
            cap(wing,'Aegis • cap',s*x,y,z+.12,.127,.044,gold)
            last=center
            vane=joint('Choir'+str(i)+'_'+tag,center,(0,0,0),(0,-s*6,s*(i-1.5)*5))
            # The pursuit camera looks almost down the chord. Stagger the tips vertically.
            rise=(1.37,.94,.54,.25,.07)[i]
            foil(vane,s,x,y,z+.09,dx,dy,dz+rise,w)
            vane.parent=wing
            vane.matrix_parent_inverse=wing.matrix_world.inverted()

def inferno(stage):
    # Compact BM-05. Keep the original four impellers, split prow, spurs and
    # telescoping wings. Spend the extra triangles on the dorsal shoulders,
    # simplifying only the cells behind the closed hatches.
    remove('Cluster | plasma cells','Salvo | glow cells','Hex pack | igniters')
    for j in (-1,0,1):
        for k in (-1,1):
            cap(bpy.data.objects['Cluster_Bomb_Rack'],'Cluster • cell',.54*k,2.13*j-.35,-1.43,.41,.84,light,8)
    for x in [-.48,.48]:
        for i in range(4):
            cap(bpy.data.objects['Salvo_Array'],'Salvo • cell',x,-2.1+.59*i,1.91,.23,.117,light,6)

    if stage==5:
        core=joint('Furnace',(0,-4.34,1.82),(0,0,.32),(0,0,40))
        cap(group,'Reactor • mount',0,-4.34,1.27,.94,.53,sec,14)
        cap(core,'Furnace • pedestal',0,-4.34,1.44,.87,.48,dark,14)
        for r,w,z,c in [(1.19,.176,1.93,body),(1.007,.071,1.96,light),(.93,.21,1.999,sec),(.71,.099,2.05,pri),(.604,.157,2.08,metal)]:
            ring(core,'Furnace • annulus',(0,-4.34,z),r,w,.16,c,14)
        cap(core,'Furnace • core',0,-4.34,1.85,.46,.31,light,12)
        for i in range(8):
            a=i*pi/4
            rail(core,'Furnace • cleat',(.82*cos(a),-4.34+.82*sin(a),2.078),(1.18*cos(a),-4.34+1.18*sin(a),2.078),.112,.077,pri)

    for s,tag in sides:
        pod=bpy.data.objects['Missile_Pod_'+('Left' if s<0 else 'Right')]
        for j in (-1,1):
            for k in (-1.5,-.5,.5,1.5):
                cell=cap(pod,'Pod • igniter',0,0,-.08,.093,.16,light,6)
                cell.data.transform(Matrix.Translation((s*(3.339+.26*k),2.084,.633+.116*j)) @ Matrix.Rotation(-pi/2,4,'X'))
        # Armour follows the gap aft of the forward magazine. Leave the
        # entire face of each impeller visible from the front.
        def panel(n,xy,z,h,c,b=0,side=None):
            return plate(group,n,mirrored(s,xy),z,h,c,b,side)
        panel('Saddle • fairing',[(1.88,-.19),(3.98,-.19),(4.22,-.62),(4.14,-2.27),(3.82,-2.75),(2.24,-3.08),(1.86,-2.47)],.26,.72,sec,.06)
        panel('Saddle • ceramic',[(3.82,-.22),(4.14,-.38),(4.28,-.83),(4.19,-2.42),(3.97,-2.68),(3.86,-2.51)],.43,.63,body,.035)
        panel('Saddle • slash',[(4.21,-.84),(4.29,-.89),(4.25,-1.79),(4.15,-2.15)],.53,.25,pri)
        rail(group,'Saddle • running lamp',(s*4.263,-1.32,.59),(s*4.23,-1.94,.59),.065,.057,light)
        panel('Saddle • gasket',[(2.02,-.23),(3.9,-.23),(4,-.52),(3.94,-2.31),(3.71,-2.68),(2.17,-2.83),(2.02,-2.46)],.95,.113,dark)
        if stage>=3:
            # Canted rear vanes pick up the angle of the original centre fin.
            height={3:1.79,4:2.05,5:2.43}[stage]
            panel('Yoke • blade',[(2.33,-4.57,1.16),(2.62,-4.69,1.21),(3.12,-6.80,height),(2.93,-6.91,height),(2.36,-6.03,1.28)],0,.16,pri,.024,sec)
            rail(group,'Yoke • inlay',(s*2.56,-4.97,1.46),(s*2.99,-6.81,height+.164),.085,.036,body)
        if stage>=4:
            rail(group,'Yoke • heat sink',(s*2.08,-5.19,1.35),(s*2.51,-6.77,height-.24),.18,.119,sec)
            rail(group,'Yoke • heat line',(s*2.08,-5.19,1.47),(s*2.51,-6.77,height-.12),.084,.038,light)
        y=-1.499
        for lane in range(1 if stage<4 else 2):
            x=3.018 if stage<4 else 2.56+.923*lane
            w=.89 if stage<4 else .426
            def deck(p,n,z,h,mat,trim=0,b=0):
                u=w-trim;v=1.075-trim
                xy=[(x-u,y-v+.17),(x-u+.15,y-v),(x+u-.15,y-v),(x+u,y-v+.17),(x+u,y+v-.23),(x+u-.14,y+v),(x-u+.14,y+v),(x-u,y+v-.23)]
                plate(p,n,mirrored(s,xy),z,h,mat,b,dark)
            if stage==2:
                deck(group,'Louver • frame',1.04,.118,pri,0,.025)
                deck(group,'Louver • recess',1.151,.04,dark,.104)
                for i in range(6):
                    Y=y-.69+.28*i
                    rail(group,'Louver • cooling',(s*(x-.606),Y,1.185),(s*(x+.606),Y,1.185),.165,.071,metal,.018)
                continue
            if stage==3:
                hatch=joint('CinderHatch_'+tag,(s*(x+w),y,1.32),(0,0,0),(0,s*79,0))
                deck(hatch,'Array • hatch',1.32,.147,pri,.005,.035)
                rail(hatch,'Hatch • stripe',(s*x,y-.995,1.464),(s*x,y+.995,1.464),.276,.028,body)
                for j in range(3):
                    rail(hatch,'Hatch • gill',(s*(x+.22),y+.11+j*.22,1.464),(s*(x+.73),y-.05+j*.22,1.464),.1,.036,dark)
                p=group; z=1.044
            else:
                tag2=str(lane)+'_'+tag
                lever=joint('CinderLever_'+tag2,(s*x,y+.79,1.095),(0,0,0),(-51,0,0))
                for k in (-1,1):
                    X=s*x+.21*k
                    rail(lever,'Hydraulic strut',(X,y+.79,1.046),(X,y-.73,1.236),.114,.113,metal)
                p=joint('CinderRack_'+tag2,(s*x,y-.73,1.295),(0,.72,1.107),(15,0,0))
                z=1.28
            deck(p,'Array • rim',z,.156,body if stage==5 else pri)
            deck(p,'Array • lining',z+.155,.039,sec,.068)
            if stage==4:
                for j in range(5):
                    Y=y-.68+.34*j
                    rail(p,'Array • charge',(s*x-.252,Y,z+.192),(s*x+.252,Y,z+.192),.122,.047,light)
            else:
                for j in range(4):
                    for k in ((-.38,.38) if stage==3 else (0,)):
                        cap(p,'Honeycomb • bezel',s*(x+k),y-.69+j*.46,z+.192,.211,.044,pri,6)
                        cap(p,'Honeycomb • charge',s*(x+k),y-.69+j*.46,z+.234,.149,.032,light,6)

def remove(*prefixes):
    for o in list(root.children_recursive):
        if o.type=='MESH' and o.name.startswith(prefixes):
            bpy.data.objects.remove(o,do_unlink=True)

def remap(file,ship,keys):
    path=Path(str(file)+'.meta')
    if path.exists():return
    data=(OUT/'Models'/('Plane_'+ship+'.fbx.meta')).read_text()
    data=re.sub(r'(?m)^guid: .*','guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'bay-bay/evolution/'+file.stem).hex,data)
    a=data.index('  externalObjects:'); b=data.index('  materials:',a)
    text='  externalObjects:\n'
    for key in sorted(keys):
        guid=re.search('guid: (.*)',(OUT/'Materials'/(('Team_Blue' if key=='Team' else key)+'.mat.meta')).read_text()).group(1)
        text+=f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {key}
    second: {{fileID: 2100000, guid: {guid}, type: 2}}
"""
    path.write_text(data[:a]+text+data[b:])

def measure():
    dg=bpy.context.evaluated_depsgraph_get()
    objs=[o for o in root.children_recursive if o.type=='MESH' and not o.hide_render]
    pts=[]; counts={}
    for ob in objs:
        o=ob.evaluated_get(dg)
        pts.extend(o.matrix_world@v.co for v in o.data.vertices)
        counts[o.name]=len(o.data.loop_triangles)
    return objs,[round(max(a)-min(a),3) for a in zip(*pts)],counts

def build(ship,stage):
    global group,root,collection,palette,mats,pri,sec,light
    code,base=SHIPS[ship]
    palette=base.copy()
    bpy.ops.wm.open_mainfile(filepath=str(HERE/'Fleet'/(code+'.blend')),load_ui=False)
    sc=bpy.context.scene
    sc.frame_set(1)
    root=sc.objects['Root']
    label=code+'_T'+str(stage)
    collection=bpy.data.collections.new(label)
    sc.collection.children.link(collection)
    group=link(bpy.data.objects.new('Evolution_T'+str(stage),None),root)
    group.empty_display_size=.2
    mats={}
    pri,sec,light=[ship+'_'+k for k in ('Pri','Sec','Light')]
    colors={'PhantomX':('26243A','6427A8','C060FF'),'Seraph':('EDF2F7','35C9ED','A4FFE9'),'Inferno':('E85D17','282A30','FFCC40')}[ship]
    material(pri,colors[0],.38)
    material(sec,colors[1])
    material(light,colors[2],.12,.24,3)
    material(metal,'8492A8',.81)
    material(body,'EFEDE6',.32)
    material(gold,'EDBE79',.73)
    material(dark,'151826')
    {'PhantomX':phantom,'Seraph':seraph,'Inferno':inferno}[ship](stage)
    for key in ('Sanctuary','Launch','Bays','Apocalypse'):
        if key not in root:continue
        for f,val in [(1,0.),(32,1.),(72,1.),(104,0.)]:
            root[key]=val
            root.keyframe_insert(data_path='["'+key+'"]',frame=f)
    sc.frame_set(1)
    objs,dims,counts=measure()
    sc.frame_end=max(sc.frame_end,104)
    sc.timeline_markers.new('Evolution • flight',frame=1)
    sc.timeline_markers.new('Evolution • deploy',frame=40)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(label+'.blend')),compress=True)
    out=GAME/(ship+'_T'+str(stage)+'.fbx')
    total,keys=bake(ship,palette,root,objs,out)
    assert 15000<=total<=30000,(label,total)
    remap(out,ship,keys)
    print('SSR',label,dims,total,flush=True)
    (PROOF/(label+'.json')).write_text(json.dumps(dict(dimensions=dims,triangles=total,parts=counts),indent=2))

sides=[(-1,'L'),(1,'R')]
dark,metal,body,gold='Dark','Metal','Body','Amber14'
if __name__=='__main__':
    if not bpy.app.background: raise RuntimeError('Background Blender only')
    opts=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for name in SHIPS:
        for n in range(2,6):
            if not opts or name in opts or name+str(n) in opts:
                build(name,n)
