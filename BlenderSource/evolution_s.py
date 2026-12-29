"""Blender 5.3, background only. Build S-class promotions from the four original airframes."""
import sys, json
from pathlib import Path
from math import sin, cos, pi, radians
import bpy
from mathutils import Vector, Matrix
sys.path.insert(0,str(Path(__file__).resolve().parent))
import evolution as e
from evolution import plate, rail, ring, cap, mirrored, joint, solid, sides, dark, metal

FLEET={
    'XichUng':('Fleet/XichUng','C62828','20232B'),
    'SaoBang':('Fleet/SaoBang','E9EEF5','1F5FD0'),
    'ThietGiap':('Fleet/ThietGiap','6E7F3A','D9A441'),
    'Mirage':('Flight14/SP_14_Mirage','EE2573','F0BC79')
}

def pose(o,d=(0,0,0),angle=(0,0,0)):
    base=o.location.copy()
    for f,k in [(1,0),(32,1),(72,1),(104,0)]:
        o.location=base+Vector(d)*k
        o.rotation_euler=[radians(t)*k for t in angle]
        for key in ['location','rotation_euler']: o.keyframe_insert(data_path=key,frame=f)
    rigid.add(o.name)

def marker(tag,xyz,parent):
    o=bpy.data.objects['Wing_Trail_'+tag]
    o.parent=parent
    o.matrix_parent_inverse=Matrix.Identity(4)
    o.location=Vector(xyz)-parent.location
    anchors[o.name]=parent.name

def profile(p,label,rows,colors,smooth=False):
    n=len(rows[0]);vs=[v for row in rows for v in row]
    fs=[tuple(range(n)),tuple(range(len(vs)-n,len(vs)))]
    cs=[colors[0],colors[-1]]
    for j in range(len(rows)-1):
        for k in range(n):
            a=j*n+k;b=j*n+(k+1)%n
            fs.append((a,b,b+n,a+n));cs.append(colors[k])
    o=solid(p,label,vs,fs,cs)
    if smooth:
        for f in list(o.data.polygons)[2:]:f.use_smooth=True
    return o

def blade(p,s,stations,colors,label):
    # Cross-section across a swept blade. Raised leading bevel, paint, seam, light, armour and underside.
    rows=[]
    section=[(-.5,0),(-.36,.64),(-.23,.80),(.06,1),(.115,.97),(.33,.74),(.50,0),(.31,-.71),(-.23,-.67)]
    for x,y,z,w,h in stations:
        rows.append([(s*(x+w*u),y,z+h*v) for u,v in section])
    return profile(p,label,rows,colors)

def hub(p,x,y,z,r,colour):
    cap(p,'Axle',x,y,z,r,.135,dark,16)
    ring(p,'Bearing',(x,y,z+.13),r,.079,.101,colour,16)
    cap(p,'Rotary lock',x,y,z+.132,r*.52,.075,metal,10)
    cap(p,'Bolt',x,y,z+.202,r*.25,.03,dark,6)

def falcon(t):
    for s,tag in sides:
        wing=bpy.data.objects['Wing_'+('Left' if s<0 else 'Right')]
        # Hexagonal lobed intake with a recessed grille and a coloured cowl.
        shape=[(-.53,-.23),(-.58,.16),(-.31,.38),(.25,.38),(.55,.14),(.51,-.24)]
        def row(y,z,k):return [(s*(1.21+x*k),y,z+h*k) for x,h in shape]
        profile(g,'Ram • intake',[row(-1.89,.63,.45),row(-1.03,.68,.91),row(.88,.74,1.03),row(1.17,.70,.96)],[dark,dark,dark,dark,dark,dark])
        profile(g,'Lip',[row(1.13,.7,.99),row(1.24,.7,.94),row(1.25,.7,.80)],[P]*6)
        profile(g,'Intake • recess',[row(1.251,.7,.79),row(1.26,.7,.78)],[dark]*6)
        for j in range(4):
            rail(g,'Intake • fin',(s*.86,1.271,.584+j*.082),(s*1.56,1.271,.584+j*.082),.045,.025,metal)
        rail(g,'Intake • blue trace',(s*1.772,.65,.805),(s*1.703,-.82,.784),.038,.038,cyan)
        for y,r,w,c in [(-4.23,.833,.11,metal),(-4.46,.829,.075,dark),(-4.58,.84,.083,metal)]:
            ring(g,'Twin jet • cuff',(s*.932,y,.07),r,.105,w,c,24,90)
        for j in range(10):
            a=j*pi/5
            x=s*.932+.814*cos(a);z=.068+.814*sin(a)
            rail(g,'Clasp',(x,-4.60,z),(x,-4.19,z),.088,.055,metal)
        plate(g,'Cheek • foreplane',mirrored(s,[(.58,3.47,.41),(1.49,2.69,.3),(1.82,1.84,.23),(.68,2.26,.5)]),0,.112,P,.021,dark)
        rail(g,'Cheek • tip',(s*1.47,2.67,.403),(s*1.81,1.85,.31),.078,.048,metal)
        if t==2:
            pose(wing,angle=(0,0,-s*23))
            marker(tag,(s*4.48,-4.54,-.26),wing)
            continue
        bpy.data.objects.remove(wing,do_unlink=True)
        plate(g,'Socket',mirrored(s,[(1.3,.73),(2.49,-.29),(2.26,-1.29),(1.34,-2.2)]),-.133,.325,dark,.032)
        hub(g,s*2.09,-.57,.197,.402,P)
        for j in range(t-1):
            z=.117+j*.105
            p=joint('Talon'+str(j)+'_'+tag,(s*2.09,-.57,z),(0,0,0),(0,-s*(5+j*4),-s*(17-j*4)))
            if j==0:
                a=[(2.05,-.26,z,.48,.074),(2.55,-.66,z,1.39,.115),(3.4,-1.45,.17,1.25,.14),
                   (3.96,-1.78,.21,.76,.106),(4.68,-2.8,.31,.86,.102),(5.03,-3.5,.46,.64,.065),(5.31,-4.55,.73,.018,.01)]
                marker(tag,(s*5.31,-4.55,.73),p)
            elif j==1:
                a=[(2.04,-.37,z,.44,.087),(2.28,-1.04,z,.77,.089),(2.63,-2.11,.39,.81,.12),
                   (3.17,-2.53,.47,.83,.11),(3.39,-3.4,.56,.68,.103),(3.72,-4.53,.87,.58,.084),(3.81,-5.45,1.06,.02,.01)]
            else:
                a=[(2,-.5,z,.32,.081),(2.06,-1.73,.56,.46,.118),(2.13,-2.85,.92,.64,.13),
                   (2.49,-3.67,1.15,.56,.101),(2.36,-4.82,1.47,.54,.09),(2.15,-6.21,1.88,.024,.012)]
            blade(p,s,a,[dark,P,dark,red,P,P,metal,dark,dark],'Razor • '+str(j))
            x,y,h,w,_=a[-2]
            plate(p,'Silver flight edge',mirrored(s,[(x-w*.46,y,h+.044),(x+w*.45,y,h+.041),(a[-1][0],a[-1][1],a[-1][2])]),0,.042,metal)
            if j==0 and t==4:
                plate(p,'Spur',mirrored(s,[(2.44,-.38,.134),(3.62,-.92,.23),(4.55,-1.53,.21),(3.19,-1.25,.196)]),0,.084,P,.018,metal)
        if t==4:
            rail(g,'Spine • flare',(s*.24,1.71,.898),(s*.75,-2.35,1.055),.087,.059,red)
            rail(g,'Spine • v',(s*.75,-2.35,1.055),(s*1.079,-3.61,.88),.082,.051,red)
            plate(g,'Spine • armour',mirrored(s,[(.014,1.45,.92),(.54,-1.1,1.02),(.36,-2.36,1.12),(.012,-3.02,1.07)]),0,.175,dark,.031,metal)
            for i in range(3):
                rail(g,'Spine • slot',(s*.064,-.74-.38*i,1.21),(s*.378,-1.02-.38*i,1.22),.067,.048,metal)

def meteor(t):
    for y,r,w,c in [(-3.22,1.022,.14,metal),(-3.41,1.093,.21,S),(-3.605,1.098,.124,cyan),
                    (-3.784,1.096,.16,dark),(-3.90,1.111,.14,metal),(-4.062,1.109,.128,S)]:
        ring(g,'Booster • collar',(0,y,.12),r,.146,w,c,32,90)
    for i in range(12):
        a=2*pi*i/12
        x,z=1.099*cos(a),.12+1.099*sin(a)
        rail(g,'Turbine • rib',(x,-3.776,z),(x,-4.08,z),.073,.041,dark)
    for s,tag in sides:
        wing=bpy.data.objects['Wing_'+('Left' if s<0 else 'Right')]
        for y,r,c in [(-3.31,.439,metal),(-3.45,.445,cyan),(-3.54,.433,S)]:
            ring(g,'Outrigger • seal',(s*1.28,y,.02),r,.076,.082,c,18,90)
        if t==2:
            pose(wing,angle=(0,0,-s*22))
            marker(tag,(s*5.09,.45,.31),wing)
            plate(wing,'Shoulder • ceramic',mirrored(s,[(1.41,-2.57,.22),(2.35,-2.39,.29),(2.64,-1.74,.3),(1.78,-.72,.26),(1.41,-.68,.24)]),0,.113,metal,.024,dark)
            for j in range(3):
                rail(wing,'Shoulder • grille',(s*(1.625+j*.202),-2.27,.402),(s*(1.625+j*.202),-1.48-.142*j,.387),.123,.068,P,.023)
            continue
        bpy.data.objects.remove(wing,do_unlink=True)
        wing=joint('Wing_'+('Left' if s<0 else 'Right'),(s*1.6,-1.6,.05),(0,0,0),(0,0,-s*10))
        plate(wing,'Wing • bridge',mirrored(s,[(1.18,-2.69),(2.65,-2.96),(3.87,-2.25),(4.71,-1.31),(3.53,-.36),(1.32,-.526)]),-.11,.357,P,.036,S)
        pts=[(2.16,-2.956,.12,.54,.094),(2.89,-2.618,.18,1.59,.163),(3.47,-2.12,.253,2.02,.17),
             (4.12,-1.23,.265,1.69,.158),(4.52,-.28,.305,1.363,.148),(4.74,.62,.336,1.109,.119)]
        if t==4:
            pts+=[(4.77,1.48,.34,.872,.09),(4.53,2.53,.376,.61,.069),(4.08,3.65,.417,.35,.05),(3.26,4.98,.51,.025,.009)]
        else:
            pts+=[(4.57,1.64,.398,.915,.094),(4.3,2.97,.517,.014,.009)]
        blade(wing,s,pts,[cyan,S,P,metal,P,S,dark,S,metal],'Lunar • main plane')
        for j in range(2,len(pts)-1):
            x,y,z,w,h=pts[j];x2,y2,z2,w2,h2=pts[j+1]
            rail(wing,'Arc • light',(s*(x-.48*w),y,z+.028),(s*(x2-.48*w2),y2,z2+.028),.079,.059,cyan)
        marker(tag,(s*pts[-1][0],pts[-1][1],pts[-1][2]),wing)
        if t==3:
            plate(wing,'Cobalt • wingtip',mirrored(s,[(4.51,1.01,.431),(5.33,.81,.38),(4.84,2.26,.509),(4.31,2.97,.51)]),0,.051,S,.015)
            plate(wing,'Rack',mirrored(s,[(1.48,-1.68),(3.35,-1.61),(3.73,-.51),(1.61,-.481)]),.222,.167,dark,.035)
            for j in range(3):
                x=(1.961+j*.611)*s
                ring(wing,'Rocket • socket',(x,-1,.44),.281,.069,.128,metal,16,inner=S)
                cap(wing,'Rocket • pulse',x,-1,.41,.206,.119,cyan,16)
            rail(wing,'Rack • lip',(s*1.67,-1.7,.446),(s*3.31,-1.63,.415),.155,.107,metal,.025)
        else:
            x=s*2.417; y=-1.51
            cap(wing,'Rocket • bank',x,y,.32,1.082,.173,dark,8)
            ring(wing,'Rocket • frame',(x,y,.536),1.03,.142,.186,metal,8,inner=S)
            for a,b in [(0,.416),(0,-.416),(-.46,0),(.46,0)]:
                cap(wing,'Rocket • crown',x+a,y+b,.49,.324,.118,S,6)
                cap(wing,'Rocket • pulse',x+a,y+b,.61,.259,.036,cyan,6)
    if t<4:return
    for i in range(8):
        a=(i+.5)*pi/4
        x=cos(a);z=sin(a)
        p=joint('Corona_'+str(i),(x,-4.04,.12+z),(0,0,0),(-z*19,0,x*19))
        rows=[]
        for y,r,w in [(-3.951,1.012,.126),(-4.311,1.138,.327),(-4.895,1.24,.388),(-5.421,1.36,.267),(-6.117,1.65,.011)]:
            rows.append([(x*(r+h)-z*w*u,y,.12+z*(r+h)+x*w*u) for u,h in [(-1,0),(-.791,.113),(.06,.175),(.82,.092),(1,0),(.57,-.025),(-.66,-.044)]])
        profile(p,'Corona • petal',rows,[metal,P,P,S,cyan,dark,cyan])

def bulwark(t):
    rail(g,'Bumper',( -.66,4.744,-.63),(.66,4.744,-.63),.36,.341,metal,.06)
    for s,tag in sides:
        wing=bpy.data.objects['Wing_'+('Left' if s<0 else 'Right')]
        pose(wing,angle=(0,0,-s*8))
        marker(tag,(s*6.34,-1.907,.42),wing)
        for x,y,z,r in [(2.55,1.369,.2,.78),(4.35,.555,.22,.573)]:
            ring(g,'Intake • guard',(s*x,y,z),r,.119,.187,S,24,90)
            for j in (-1,0,1):
                rail(g,'Intake • rib',(s*x+j*.207,y,z+r-.068),(s*x+j*.207,y-.715,z+r-.116),.113,.107,S,.019)
        plate(g,'Jaw',mirrored(s,[(.45,4.62),(1.28,4.248),(1.685,3.6),(1.53,2.75),(.955,2.2),(.598,3.822)]),-.493,.697,P,.09,dark)
        rail(g,'Jaw • light',(s*1.636,3.331,-.081),(s*1.29,4.187,-.091),.082,.103,cyan)
        rail(g,'Cheek • brace',(s*.532,4.775,-.63),(s*1.49,4.041,-.63),.341,.345,metal,.052)
        rail(g,'Bumper • mount',(s*1.49,4.041,-.63),(s*1.404,3.027,-.63),.395,.345,dark,.062)
        if t==2:continue
        x=s*2.45;y=-1.012
        cap(g,'Shoulder • base',x,y,.785,1.04,.386,dark,6)
        ring(g,'Shoulder • gold',(x,y,1.197),1.071,.187,.235,S,6,inner=metal)
        cap(g,'Shoulder • field',x,y,1.128,.838,.114,cyan,6)
        for i in range(7):
            a=pi*i/3;d=.459 if i<6 else 0
            cap(g,'Aegis • honeycomb',x+d*cos(a),y+d*sin(a),1.241,.231,.038,'Sapphire',6)
            if i<6:cap(g,'Shoulder • bolt',x+.953*cos(a),y+.953*sin(a),1.312,.062,.043,metal,8)
        outer=[(4.88,-2.063),(6.44,-2.146),(6.74,-1.706),(6.75,-.476),(5.36,1.1),(4.933,.842)]
        plate(wing,'Guard • spar',mirrored(s,outer),-.281,.829,dark,.055)
        plate(wing,'Guard • plate',mirrored(s,outer),.542,.175,metal,.055)
        plate(wing,'Guard • cap',mirrored(s,[(4.983,-1.907),(6.124,-1.917),(6.431,-.668),(5.333,.77),(5.044,.619)]),.691,.118,P,.041)
        rail(wing,'Aft • trace',(s*5.19,-2.115,.06),(s*6.331,-2.171,.06),.074,.121,cyan)
        rail(wing,'Bow • trace',(s*5.48,1.038,.06),(s*6.666,-.308,.06),.123,.121,cyan)
        if t<4:continue
        # Piston and two-step hydraulic sleeve. Plate lies over the fans until Guard.
        for j in range(2):
            p=joint('Piston'+str(j)+'_'+tag,(s*1.49,1.46,.83),(0,(j+1)*1.48,-(j+1)*.357))
            rail(p,'Ram • titanium',(s*1.49,-.48,.93),(s*1.49,1.594,.656),.293-j*.096,.21,metal if j else dark,.032)
            cap(p,'Ram • joint',s*1.49,1.533,.638,.196,.28,metal)
        p=joint('Pavise_'+tag,(s*1.456,1.553,1.201),(0,3.012,-1.156),(-90,0,0))
        # -90 X in Blender carries local -Y into +Z and +Z into +Y.
        def face(n,coords,z,h,m,b=.02):
            plate(p,n,mirrored(s,[(x,1.553-y) for x,y in coords]),1.20+z,h,m,b,dark)
        border=[(1.41,-.86),(1.46,1.02),(2.784,1.48),(4.09,1.073),(4.68,.34),(4.334,-.91),(3.838,-1.228),(1.923,-1.139)]
        face('Pavise • rim',border,-.103,.261,metal,.042)
        face('Pavise • armour',[(1.606,-.788),(1.622,.842),(2.8,1.335),(4.063,.911),(4.495,.302),(4.179,-.811),(3.688,-1.09),(2.022,-.982)],.146,.162,P,.052)
        face('Pavise • chevron',[(1.761,-.022),(2.641,.716),(4.117,.421),(4.312,.625),(4.015,.068),(2.708,.401)],.308,.045,S)
        face('Pavise • keel',[(1.827,-.831),(2.194,-.557),(3.739,-.692),(3.59,-.967)],.306,.089,dark)
        rail(p,'Pavise • light',(s*2.237,2.267,1.60),(s*3.29,2.366,1.60),.089,.051,cyan)
        ring(p,'Pavise • emitter',(s*3.227,1.784,1.545),.467,.128,.182,metal,6,inner=dark)
        cap(p,'Pavise • iris',s*3.227,1.784,1.509,.337,.111,cyan,6)
        cap(p,'Pavise • node',s*3.227,1.784,1.622,.238,.031,'Sapphire',6)

def mirage(t):
    e.remove('Hologram lens')
    if t>=3:
        e.remove('Inner ring','Petal','Gold ferrule','Outer cheek','Break line','Pulse guide','Ventral inlay','Solar ribbon','Warp cells','Team key')
    orbit=bpy.data.objects['Orbit']
    pose(orbit,angle=(-4,0,0))
    def arc(p,start,stop,radius,wide,high,z,name,n,trim,split=0):
        rows=[]
        for j in range(n+1):
            u=j/n; a=radians(start+(stop-start)*u)
            h=.08+1.46*max(0,-cos(a))**2-.65*max(0,cos(a))**2+z
            w=1 if not split else (.018+.982*sin(pi*u)**.68)
            profile2=[(-1,0),(-.93,.47),(-.54,.86),(-.14,.98),(.07,1),(.539,.87),(.933,.49),(1,0),(.901,-.62),(.12,-1),(-.68,-.81)]
            rows.append([((radius+wide*w*x)*sin(a),-.59+(radius+wide*w*x)*.765*cos(a),h+high*w*y) for x,y in profile2])
        profile(p,name,rows,[S,trim,P,rose,P,trim,S,S,dark,P,trim],True)
    for s,tag in sides:
        prism=bpy.data.objects['Prism_'+tag]
        x=s*6.1; y=-.59
        z=1.481 if t==2 else 1.849
        prism.location=(x,y,z)
        prism.children[0].location=(0,0,0)
        pose(prism,(0,0,.55),(0,0,120*s))
        anchors['Echo_'+tag]=prism.name
        ring(g,'Prism • turret',(x,y,.619),.982,.267,.424,S,24,inner=dark)
        ring(g,'Prism • flare',(x,y,.839),.846,.162,.062,rose,24)
        ring(g,'Prism • gimbal',(x,y,.935),.723,.156,.151,S,24)
        if t>=3:
            ring(g,'Prism • stem',(x,y,1.067),.441,.099,.359,dark,16,inner=rose)
        for k in (-1,1):
            rail(g,'Gem • claw',(x,y+.396*k,.872),(x,y+.789*k,z-.194),.136,.151,S,.031)
            cap(g,'Claw pin',x,y+.793*k,z-.167,.126,.185,S)
        vs=[(x,y,z+1.063),(x,y,z-.812)]
        for j in range(8):
            a=j*pi/4
            vs.append((x+.686*cos(a),y+.686*sin(a),z))
        solid(prism,'Rose • cut crystal',vs,[(v,j+2,(j+1)%8+2) for v in [0,1] for j in range(8)],
              [rose,P,'Rose14','Berry14',P,rose,P,'Berry14']*2)
        ring(prism,'Gem • equator',(x,y,z),.708,.048,.041,'Ivory14',8)
        rail(g,'Fuselage • flare',(s*1.986,-1.68,.212),(s*1.832,.55,.31),.113,.096,rose)
    if t==2:return
    if t==3:
        for i in range(4):
            a=90*i
            for k in range(2):
                arc(orbit,a+2,a+87-k*9,5.867+1.183*k,.552,.34,.041,'Split • crescent',26,S,1)
            arc(orbit,a-8,a+8,6.249,1.069,.342,.041,'Split • yoke',7,S)
            arc(orbit,a+4,a+62,6.382,.128,.153,.051,'Split • guide',19,'Berry14')
    else:
        for j in range(4):
            arc(orbit,j*90+4,j*90+86,6.019,.694,.394,.028,'Primary • band',25,P)
            arc(orbit,j*90-4,j*90+4,6.019,.78,.455,.028,'Primary • clasp',6,S)
        # Two ellipse sections rotate around their long axes, above and below the main ring.
        for s,tag in sides:
            p=joint('Orrery_'+tag,(0,-.59,.09),(0,0,0),(0,-s*16,0))
            for j in range(4):
                start=j*90+1;stop=j*90+89
                rows=[]
                for i in range(25):
                    t0=i/24; a=radians(start+(stop-start)*t0)
                    r=7.716+.297*sin(pi*t0)
                    w=.175+.175*sin(pi*t0)**2
                    row=[]
                    for k in range(10):
                        u=k*pi/5; x=(r+w*cos(u))*sin(a)
                        y=-.59+(r*.753+w*cos(u))*cos(a)
                        z=.06+.92*max(0,-cos(a))**2-.39*max(0,cos(a))**2+.166*sin(u)+s*.108*x
                        row.append((x,y,z))
                    rows.append(row)
                profile(p,'Orrery • inlaid quadrant',rows,[S,P,rose,P,S,S,P,'Berry14',P,S],True)
            for d in (-1,1):
                cap(p,'Meridian • stud',0,-.59+d*5.81,(-.55 if d>0 else .701),.34,.538,S,16)
        for d in (-1,1):
            rail(g,'Meridian • mount',(0,-.59+d*4.2,(-.64 if d>0 else 1.151)),(0,-.59+d*5.79,(-.47 if d>0 else .932)),.39,.247,S,.046)

def studio(sc):
    sc.unit_settings.system='METRIC'
    sc.unit_settings.scale_length=1
    if sc.camera:return
    for pos,size,w,c in [((7,8,12),7,1850,(1,.94,.90)),((-9,4,6),8,1160,(.65,.8,1)),((-3,-10,8),7,1990,(.86,.93,1)),((3,1,-8),6,840,(.82,.87,1))]:
        data=bpy.data.lights.new('Softbox','AREA')
        data.size=size;data.energy=w;data.color=c
        l=e.link(bpy.data.objects.new('Studio • softbox',data),None)
        l.location=pos;l.rotation_euler=(-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    cam=e.link(bpy.data.objects.new('Studio',bpy.data.cameras.new('Studio')),None)
    sc.camera=cam
    cam.location=(14,19,17)
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=18
    sc.render.resolution_x=1440;sc.render.resolution_y=960
    sc.render.engine='CYCLES';sc.cycles.device='CPU'
    sc.world=bpy.data.worlds.new('Dusk')
    sc.world.use_nodes=True
    next(n for n in sc.world.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.028,.045,.078,1)
    sc.view_settings.view_transform='AgX'

def build(ship,t):
    global g,P,S,red,cyan,rose,rigid,anchors
    path,a,b=FLEET[ship]
    bpy.ops.wm.open_mainfile(filepath=str(e.HERE/(path+'.blend')),load_ui=False)
    sc=bpy.context.scene
    sc.frame_set(1)
    e.root=sc.objects.get('Root') or sc.objects['Plane_'+ship]
    e.root.name='Root'
    e.root.empty_display_size=.32
    label=ship+'_T'+str(t)
    e.collection=bpy.data.collections.new(label)
    sc.collection.children.link(e.collection)
    studio(sc)
    g=e.group=e.link(bpy.data.objects.new('Evolution_T'+str(t),None),e.root)
    e.mats={m.name:m for m in bpy.data.materials}
    e.palette={m.name:m.name for m in bpy.data.materials}
    base='Falcon' if ship=='XichUng' else ship
    P=base+'_Pri';S=base+'_Sec';red='Falcon_Light';cyan='Glow';rose='Rose14'
    for key,hue in [(P,a),(S,b),(dark,'181E2A'),(metal,'ABB8CF'),('Sapphire','1574AF')]:
        e.material(key,hue,.46)
    e.palette['Sapphire']='SaoBang_Sec'
    for key,hue in [(red,'FF3026'),(cyan,'44DFFF'),(rose,'FF448D')]:
        e.material(key,hue,.09,.18,2.47)
    rigid={'Barrels_L','Barrels_R'}
    anchors={}
    {'XichUng':falcon,'SaoBang':meteor,'ThietGiap':bulwark,'Mirage':mirage}[ship](t)
    sc.frame_set(1)
    objs,dims,counts=e.measure()
    sc.frame_end=104
    sc.timeline_markers.new('Flight',frame=1)
    sc.timeline_markers.new('Deploy',frame=40)
    sc.timeline_markers.new('Return',frame=104)
    for window in bpy.context.screen.areas if bpy.context.screen else []:
        if window.type=='VIEW_3D':
            v=window.spaces.active
            v.region_3d.view_distance=18
            v.region_3d.view_location=Vector((0,0,0))
            v.overlay.show_overlays=False
            v.shading.color_type='MATERIAL'
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(e.SOURCE/(label+'.blend')),compress=True)
    dst=e.GAME/(label+'.fbx')
    total,keys=e.bake(ship,e.palette,e.root,objs,dst,rigid,anchors)
    e.remap(dst,ship,keys)
    print('FORM',label,dims,total,flush=True)
    (e.PROOF/(label+'.json')).write_text(json.dumps(dict(dimensions=dims,triangles=total,parts=counts),indent=2))

if __name__=='__main__':
    if not bpy.app.background:raise RuntimeError('Use background Blender')
    args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    for ship in FLEET:
        for t in range(2,5):
            if not args or ship in args or ship+str(t) in args:build(ship,t)
