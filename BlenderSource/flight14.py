"""Run with Blender --background --factory-startup --disable-autoexec -P BlenderSource/flight14.py.
Local +Y is forward, Z is up. FBX bakes the same axes as export_specialists.py.
"""
from pathlib import Path
from math import cos,sin,pi,radians
from mathutils import Matrix,Vector as V
import bpy,bmesh,sys
from collections import defaultdict

BASE=Path(__file__).resolve().parent
OUT=BASE.parent/'Assets/_Game'
SRC=BASE/'Flight14'
CHECK=BASE.parent/'Logs/Art14'
for path in (SRC,CHECK):path.mkdir(exist_ok=True,parents=True)
colors=dict(Dark='272B3A',Metal='C4CBDA',Glass='141B30',Team='408BEB',Ivory14='FFF1D1',
            Amber14='F49612',Petrol14='095061',Berry14='731739',
            Kite_Pri='32D7C5',Kite_Sec='E4F60A',Kite_Light='FFDF31',
            Anvil_Pri='2444AD',Anvil_Sec='CB723E',Anvil_Light='38C6FF',
            Mirage_Pri='EE2573',Mirage_Sec='F0BC79',Mirage_Light='FFAF36')
D='Dark';M='Metal';W='Ivory14';A='Amber14';B='Berry14'
def obj(n,data=None,parent=None,loc=(0,0,0)):
    o=bpy.data.objects.new(n,data);coll.objects.link(o);o.parent=parent;o.location=loc
    return o
def part(n,p):
    t=obj(n,None,root,p); t.empty_display_size=.24
    return t
def marker(n,p,g=None):
    o=obj(n,None,g or root,V(p)-(g.location if g else V((0,0,0))))
    o.empty_display_type='ARROWS';o.empty_display_size=.24;markers.append(o)
def mesh(n,verts,faces,c,bevel=0,smooth=False):
    me=bpy.data.meshes.new(n);me.from_pydata([V(x)-group.location for x in verts],[],faces)
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.update()
    o=obj(n,me,group);me.materials.append(mat[c]);sources.append(o)
    if smooth:
        for p in me.polygons:p.use_smooth=True
    if bevel:
        md=o.modifiers.new('Radiused edges','BEVEL');md.width=bevel;md.segments=1 if bevel<.03 else 2;md.harden_normals=True;md.angle_limit=.4
        o.modifiers.new('Panel normals','WEIGHTED_NORMAL')
    return o
def join(n,rows,c,b=0,smooth=False,closed=False):
    m=len(rows);k=len(rows[0]);faces=[]
    for i in range(m if closed else m-1):
        for j in range(k):
            a=i*k;d=(i+1)%m*k;l=(j+1)%k
            faces.append((a+j,a+l,d+l,d+j))
    if not closed:faces.extend([list(range(k)),list(range((m-1)*k,m*k))])
    return mesh(n,sum(rows,[]),faces,c,b,smooth)
def curve(k=16,p=.8):
    def f(t):return (abs(t)**p)*(1 if t>=0 else -1)
    return [(f(cos(i*2*pi/k)),f(sin(i*2*pi/k))) for i in range(k)]
def hull(n,data,c,x=0,b=.04,k=16,p=.72):
    return join(n,[[(x+u*w,y,z+v*h) for u,v in curve(k,p)] for y,w,h,z in data],c,b,k>12)
def panel(n,xy,z,h,c,b=.025):
    return join(n,[[(x,y,q) for x,y in xy] for q in(z-h*.5,z+h*.5)],c,b)
def drum(n,x,y,z,r,depth,c,axis=1,k=32):
    a=[0,1,2];a.remove(axis)
    def pt(u,v,t):
        p=[x,y,z];p[axis]+=t;p[a[0]]+=u*r;p[a[1]]+=v*r;return p
    return join(n,[[pt(u,v,t) for u,v in curve(k,1)] for t in (-depth/2,depth/2)],c,min(depth*.19,.036),True)
def lens(n,pos,scale,c,k=24):
    x,y,z=pos;w,d,h=scale
    hull(n,[(y+d*sin(t),w*cos(t),h*cos(t),z) for t in [-1.56,-1.38,-1.1,-.82,-.54,-.27,0,.27,.54,.82,1.1,1.38,1.56]],c,x,0,k,1)
def nozzle(n,x,y,z,w,h,c,depth=.13,k=8,p=.38):
    hull(n,[(y-depth/2,w,h,z),(y+depth/2,w,h,z)],c,x,min(.028,depth/6),k,p)
def kite():
    global group
    hull('Needle keel',[(-3.24,.37,.32,.12),(-2.55,.65,.62,.12),(-1.43,.9,.67,0),(1.85,.87,.69,0),(3,.63,.55,0),(4.2,.28,.26,0),(6.22,.024,.03,0)],D,b=.035,k=12)
    hull('Dorsal shroud',[(-3.18,.06,.04,.29),(-2.6,.41,.15,.7),(-1.6,.57,.19,.64),(.7,.63,.14,.62),(1.54,.42,.14,.68)],D)
    hull('Power spine',[(-3.24,.028,.04,.61),(-2.44,.27,.1,.86),(-1.2,.045,.036,.85)],L,b=.018,k=8)
    hull('Canopy gasket',[(.38,.08,.08,.65),(1.33,.55,.37,.66),(2.57,.62,.51,.48),(3.52,.38,.32,.34),(4.16,.07,.09,.19)],'Glass')
    hull('Solar glass',[(.65,.08,.1,.74),(1.42,.5,.43,.71),(2.52,.54,.53,.58),(3.48,.32,.34,.41),(4.01,.03,.065,.25)],A,k=28,p=1)
    for s,side in [(-1,'L'),(1,'R')]:
        panel('Turquoise blade',[(s*x,y) for x,y in [(.31,.56),(.6,1.75),(.87,1.3),(.89,-1.23),(.34,-3.75),(.56,-1.36)]],.52,.24,P,.052)
        panel('Chin rail',[(s*x,y) for x,y in [(.06,4.95),(.49,3.16),(.7,2.4),(.37,2.88)]],.12,.17,P)
        panel('Ventral chine',[(s*x,y) for x,y in [(.17,2.5),(.56,1.45),(.63,-1.44),(.18,-2.8)]],-.52,.12,P)
        hull('Vector nacelle',[(-2.21,.32,.31,0),(-1.56,.37,.44,.01),(-.45,.32,.55,0),(.72,.23,.45,0),(1.52,.19,.24,.06)],P,s*.85,.028,10,.44)
        hull('Air rake',[(-1.28,.14,.19,0),(.45,.14,.32,0),(1.24,.05,.17,.05)],D,s*1.07,.02,8,.5)
        for i in range(4):
            nozzle('Intake vane',s*1.18,-.48+.23*i,0,.048,.19,S if not i else M,.09,6)
        hull('Flight deck rail',[(.52,.12,.14,.72),(1.38,.085,.09,.83),(2.75,.065,.075,.56),(3.42,.04,.036,.31)],S,s*.45,.012,8)
        nozzle('Yaw jet',s*.82,-1.94,.0,.33,.32,D,.76)
        nozzle('Vector port',s*.82,-2.34,0,.21,.14,L)
        marker('Muzzle_'+side,(s*.5,3.16,-.17))
        marker('Engine_Exhaust_'+side+'2',(s*.82,-2.43,0))
        for f,label in [(1,'Fore'),(-1,'Aft')]:
            y0=f*1.62
            group=part('Foil_'+label+'_'+side,(s*1.14,y0,0))
            for xx,r,d,c in [(.92,.51,.49,D),(1.04,.61,.24,S),(1.39,.59,.18,D),(1.52,.48,.14,M),(1.68,.41,.23,D)]:
                drum('Servo',s*xx,y0,0,r,d,c,0,24)
            drum('Hub cap',s*1.28,y0,.02,.42,.86,D,1,24)
            drum('Bearing',s*1.28,y0+f*.45,.02,.29,.07,'Glass',1,20)
            def blade(x,u,v):
                t=(x-1.65)/4.85
                return (s*x,f*(1.62+2.82*t+u*(.91-.68*t)), -f*1.81*t+v*(.26-.18*t))
            sec=[(-1,0),(-.65,.78),(.45,1),(.91,.66),(1,0),(.4,-.65),(-.56,-.92)]
            for x0,x1,c in [(1.67,1.92,D),(1.92,2.07,M),(2.07,5.93,P),(5.93,6.5,S)]:
                join('Swept foil',[[blade(x,u,v) for u,v in sec] for x in(x0,x1)],c,.023)
            for x,w,c in [(2.48,.055,'Team'),(4.69,.09,W),(4.88,.21,W),(5.17,.065,W)]:
                join('Racing band',[[blade(a+u*.095,u*1.023,v*1.055) for u,v in sec] for a in(x,x+w)],c,.007)
            join('Blade spar',[[blade(x,u,v) for u,v in [(-1.045,0),(-.68,.83),(-.24,.94),(-.26,.46),(-.71,-.51)]] for x in(1.9,3.22)],D,.018)
            for a,b,u,w,c in [(2.12,4.57,.55,.39,D),(2.25,4.4,.62,.085,L),(3.42,5.91,-.86,.21,D),(5.38,6.19,.14,.31,'Glass')]:
                join('Split aileron',[[blade(x,i,j) for i,j in [(u,.99),(u+w,.78),(u+w,-.27),(u,-.61)]] for x in (a,b)],c,.009)
            for i in range(3):
                join('Air bleed',[[blade(x+u*.17,u,v) for u,v in [(-.2,1.04),(.24,1.05),(.24,.71),(-.2,.72)]] for x in (2.81+i*.18,2.91+i*.18)],D)
            marker('Wing_Trail_'+label+side,blade(6.29,-1,0),group)
            marker('Blade_'+label+'_'+side,blade(6.32,1,0),group)
            group=root
    for y,r,c in [(-3.03,.83,D),(-3.29,.72,M),(-3.39,.66,D),(-3.5,.5,L)]:
        nozzle('Diamond turbine',0,y,.04,r*.79,r,c,.27,4,1)
    for i in range(6):
        nozzle('Dorsal louvre',0,-1.13+i*.24,.82,.42-i*.025,.051,M if i==0 else P,.14)
    hull('Ventral skid',[(-2.47,.13,.12,-.39),(-1.22,.37,.14,-.64),(1.82,.26,.16,-.63),(3.87,.04,.06,-.28)],'Glass',0,.02,10)
    for i in range(4):nozzle('Chin radiator',0,-.55+i*.24,-.765,.19,.034,S,.13)
    marker('Engine_Exhaust_C',(0,-3.69,.04))
def anvil():
    global group
    hull('Armoured spine',[(-8.5,.72,.55,0),(-7.97,1.11,.93,.03),(-4.5,1.12,1.06,.08),(-1.43,1.41,1.36,0),(1,1.72,1.46,0),(4.2,1.56,1.26,0),(7.84,.81,.58,-.18),(8.37,.57,.43,-.19)],P,b=.13,k=12,p=.35)
    hull('Copper prow',[(7.96,.84,.61,-.18),(8.44,.7,.52,-.19),(8.5,.57,.38,-.19)],S,b=.06,k=12,p=.37)
    hull('Keel fairing',[(-7.86,.79,.18,-.85),(-1.6,1.1,.37,-1.23),(3.6,1,.3,-1.18),(6,.54,.25,-.8)],D,b=.09,k=12)
    hull('Canopy frame',[(.73,.64,.4,1.23),(1.89,1.05,.71,1.44),(3.88,.89,.56,1.22),(5.41,.61,.19,.94)],S,b=.08,k=12)
    hull('Armoured amber canopy',[(1,.6,.25,1.65),(2,.95,.76,1.59),(3.65,.82,.59,1.47),(5.23,.5,.13,1.13)],A,b=.08,k=10)
    for x in(-.29,.29):
        hull('Ivory spine',[(-8.36,.19,.035,.61),(-7.9,.19,.035,.97),(-4.5,.19,.035,1.14),(-1.43,.19,.04,1.38),(.89,.19,.04,1.49)],W,x,.012,8,.26)
        hull('Nose stripe',[(5.15,.19,.045,1.1),(7.93,.13,.04,.397)],W,x*.78,.01,8)
    for s,side in [(-1,'L'),(1,'R')]:
        def wing(n,rows,c):
            join(n,[[(s*x,y+u*w,z+v*h) for u,v in curve(12,.28)] for x,y,w,h,z in rows],c,.069)
        wing('Shoulder',[(1.24,1.62,2.57,1.15,0),(2.3,1.62,2.22,.94,0),(5.8,1.6,2.04,.83,0)],P)
        for y in (1.26,2.02):
            wing('Armour stripe',[(1.84,y,.24,1.07,0),(2.35,y,.24,.97,0),(5.4,y,.24,.88,0)],W)
        for x in (1.83,4.8):
            wing('Coupler',[(x,1.62,2.32,1.04,0),(x+.23,1.62,2.32,1.04,0)],S)
        for i in range(5):
            panel('Recess intake',[(s*x,y) for x,y in [(2.7+i*.32,.03),(2.87+i*.32,.03),(2.76+i*.32,.62),(2.59+i*.32,.62)]],.864,.07,D,.018)
        wing('Tailplane',[(.66,-6.43,1.03,.43,.06),(4.74,-6.95,.61,.22,.29)],P)
        wing('Tail tip',[(4.62,-6.95,.65,.26,.29),(4.92,-6.95,.61,.22,.29)],S)
        for x in (3.32,3.78):
            wing('Rank',[(a,-6.84,.75,.32,.21) for a in(x,x+.26)],W)
        for y0,z0,c in [(-6.62,.92,P),(-6.98,2.74,S)]:
            top=z0>2
            join('Dorsal stabilizer',[[ (s*(x+u*.19),y0+v*l+dy,z) for u,v in curve(8,.27)] for x,z,l,dy in ([(1.03,.55,1.68,.26),(1.36,2.75,.98,-.38)] if not top else [(1.36,2.68,1,0),(1.41,2.99,.88,-.03)])],c,.065)
        hull('Ram air sponson',[(-1.97,.18,.2,.21),(-.46,.59,.84,.1),(2.88,.66,.85,.23),(4.64,.48,.61,.17),(5.21,.3,.34,.02)],D,s*1.62,.07,10,.38)
        hull('Shoulder shield',[(-1.56,.11,.18,.36),(-.09,.5,.44,.58),(2.66,.56,.35,.86),(4.33,.44,.31,.68),(5.23,.2,.24,.24)],P,s*1.7,.055,10,.42)
        nozzle('Intake lip',s*1.62,5.22,.06,.34,.31,S,.17)
        nozzle('Scoop',s*1.62,5.32,.06,.26,.23,'Glass',.095)
        for i in range(3):nozzle('Scoop bars',s*1.62,5.38,-.061+i*.12,.204,.022,L if i==0 else M,.037,6)
        hull('Tail truss',[(-7.8,.09,.15,.25),(-4.8,.38,.48,.65),(-2.81,.4,.52,.71),(.84,.51,.46,.76)],D,s*1.02,.045,8,.4)
        for i in range(6):nozzle('Oil cooler',s*1.04,-4.28+i*.39,1.126+i*.022,.28,.064,S if i==0 else M,.22,6)
        hull('Chin guard',[(4.43,.13,.26,-.42),(5.55,.32,.41,-.32),(7.85,.16,.26,-.21)],D,s*1.01,.052,8,.4)
        x=6.31*s
        group=part('Resonator_'+side,(x,1.54,0))
        def block(n,y,y2,w,h,c,b=.085):
            shape=[(-.71,1),(.71,1),(1,.72),(1,-.72),(.71,-1),(-.71,-1),(-1,-.72),(-1,.72)]
            join(n,[[(x+s*u*w,t,v*h) for u,v in shape] for t in(y,y2)],c,b)
        block('Reactor housing',-1.11,4.02,1.64,1.7,P,.14)
        for y in (-.92,3.38):
            block('Structural band',y,y+.32,1.69,1.75,S)
        for j,(r,c) in enumerate([(1.64,D),(1.54,S),(1.39,D),(1.29,S),(1.14,D),(.97,S),(.81,D),(.61,'Glass'),(.38,L)]):
            block('Acoustic lamella',3.93+j*.13,4.15+j*.13,r,r*1.06,c,.04)
        for j,(r,c) in enumerate([(1.58,S),(1.49,D),(1.27,'Glass')]):
            block('Exhaust collar',-1.32-j*.16,-1-j*.16,r,r*.89,c,.06)
        for z in(-.39,.39):
            nozzle('Exhaust slot',x,-1.67,z,1.07,.18,L,.13,12,.5)
        for z in(-.54,.54):
            panel('Service recess',[(x+s*u,v) for u,v in [(1.57,.24),(1.665,.24),(1.665,2.77),(1.57,2.77)]],z,.22,D)
        panel('Team strip',[(x+u,v) for u,v in [(-.66,.01),(.66,.01),(.66,.27),(-.66,.27)]],1.7,.04,'Team',.01)
        for f in [-1,1]:
            def hatch(n,pts,z,h,c,b=.026):
                panel(n,[(x+s*u,y) for u,y in pts],z*f,h,c,b)
            hatch('Access seal',[(-1.13,.34),(1.12,.34),(1.12,2.68),(.76,3.27),(-.84,3.27),(-1.13,2.84)],1.707,.095,D)
            for j in (-1,1):
                hatch('Split armour',[(j*u,y) for u,y in [(.52,.39),(1.045,.39),(1.045,2.65),(.72,3.23),(.06,3.23),(.06,2.23),(.52,1.87)]],1.78,.14,P)
                hatch('Copper sill',[(j*u,y) for u,y in [(.75,.4),(.91,.4),(.91,2.6),(.56,3.22),(.4,3.22),(.75,2.56)]],1.86,.04,S,.01)
            for i in range(5):nozzle('Radiator',x,.58+i*.28,f*1.777,.395,.071,L if i==0 else M,.156,6)
        for i in range(4):
            nozzle('Side duct',x+s*1.645,.52+i*.58,0,.08,.39,D,.44)
            nozzle('Flux meter',x+s*1.735,.52+i*.58,0,.02,.21,L,.073,6)
        marker('Muzzle_'+side,(x,5.27,0),group)
        marker('Engine_Exhaust_'+side,(x,-1.79,0),group)
        marker('Wing_Trail_'+side,(x+s*1.22,-1.55,.13),group)
        group=root
    hull('Bridge bow',[(3.14,.93,.664,1.495),(3.31,.914,.656,1.472)],D,b=.022,k=10)
    for z,r,c in [(-1.4,1.26,S),(-1.57,1.14,D),(-1.68,.91,M),(-1.74,.78,D),(-1.81,.48,L)]:drum('Gravity well',0,1,z,r,.18,c,2,12)
    for i in range(7):nozzle('Ventral baffle',0,-4.69+i*.52,-1.264-i*.056,.64,.095,S if i%3==0 else M,.29)
    marker('Engine_Exhaust_C',(0,-8.54,0))
    nozzle('Cruise jet',0,-8.48,0,.52,.29,D)
    nozzle('Cruise heat',0,-8.54,0,.39,.13,L)
def mirage():
    global group
    hull('Pearl pod',[(-6,.42,.32,.16),(-5.74,.99,.64,.16),(-4.6,1.64,1.04,.18),(-2.52,1.91,1.3,.13),(.42,1.86,1.42,.02),(2.66,1.57,1.22,-.06),(4.4,1.04,.87,-.12),(5.8,.46,.4,-.29),(6,.09,.1,-.29)],S,k=36,p=.95)
    hull('Wing saddle',[(-5,.24,.17,-.66),(-2.67,1.29,.4,-1),(.8,1.29,.36,-1.20),(3.8,.6,.22,-.92),(5.44,.17,.09,-.74)],B,k=24,p=1)
    hull('Glass seal',[(-2.88,.08,.12,1.15),(-1.6,1.016,.57,1.045),(-.22,1.59,.93,.81),(2.24,1.45,.97,.51),(4.31,.94,.67,.25),(5.65,.15,.12,.0)],B,k=40,p=1,b=0)
    hull('Panoramic glass',[(-2.76,.05,.09,1.18),(-1.6,.98,.57,1.11),(-.22,1.55,.93,.87),(2.24,1.41,.97,.57),(4.31,.9,.67,.31),(5.61,.13,.12,.05)],'Petrol14',k=40,p=1)
    for y,w,h,c in [(-5.44,1.36,.89,B),(-5.62,1.21,.72,P),(-5.81,1.06,.59,B),(-5.9,.9,.33,'Rose14')]:
        nozzle('Drive diffuser',0,y,.12,w,h,c,.42,24,.76)
    marker('Engine_Exhaust_C',(0,-6.18,.12))
    for s,side in [(-1,'L'),(1,'R')]:
        join('Gold suspension',[[(s*x,u*w-.6,z+v*h) for u,v in curve(16,.6)] for x,w,h,z in [(1.48,1.14,.56,.05),(2.3,.48,.28,.05),(4.72,.27,.25,.1),(5.65,.64,.52,.12)]],S,.055,True)
        marker('Muzzle_'+side,(s*1.2,3.81,-.24))
        marker('Wing_Trail_'+side,(s*4.18,-4.46,.81))
        hull('Blush fairing',[(-5.45,.14,.24,.13),(-4.35,.47,.51,.35),(-2.35,.68,.69,.39),(.26,.64,.54,.23),(2.65,.35,.32,.13),(3.88,.09,.12,-.03)],P,s*1.37,.042,16)
        hull('Aperture',[(-4.69,.09,.19,.24),(-3.3,.23,.45,.38),(-1.52,.21,.42,.39),(-.33,.047,.14,.14)],B,s*1.807,.017,14)
        for i in range(4):nozzle('Pulse reed',s*1.99,-3.13+i*.36,.38,.056,.23,S if i else L,.135,8)
        hull('Canopy brow',[(-2.64,.08,.08,1.17),(-1.43,.28,.21,1.13),(.02,.22,.18,.88),(2.09,.13,.11,.57),(2.32,.035,.04,.37)],S,s*1.34,.023,12)
        for z,r,c in [(.54,.73,B),(.64,.61,S),(.73,.49,'Petrol14'),(.795,.31,L)]:drum('Projector',s*6.11,-.6,z,r,.135,c,2,16)
        group=part('Prism_'+side,(s*6.11,-.6,1.3))
        def gem(r,h,c,z):
            join('Hologram lens',[[(s*6.11+u*r*m,-.6+v*r*m,z+d*h) for u,v in curve(6,1)] for m,d in [(.025,-1),(1,0),(.025,1)]],c,.013)
        gem(.372,.57,S,1.26);gem(.386,.44,L,1.29)
        marker('Echo_'+side,(s*6.11,-.6,1.35),group)
        group=root
    hull('Crown',[(-5.86,.32,.2,.78),(-4.5,.86,.32,1.1),(-3.11,.94,.31,1.32),(-1.66,.17,.11,1.51)],B,0,.036,16)
    hull('Dorsal teardrop',[(-5.85,.05,.1,.93),(-4.34,.52,.27,1.28),(-3.18,.38,.2,1.49),(-2,.02,.03,1.629)],P,0,.014,16)
    for i in range(4):nozzle('Crown slot',0,-4.65+i*.32,1.53+i*.055,.32-i*.033,.052,L if i==0 else S,.116)
    for z,r,c in [(-1.39,.91,S),(-1.51,.74,B),(-1.61,.53,'Rose14')]:drum('Relay',0,.16,z,r,.19,c,2,20)
    group=part('Orbit',(0,-.6,0))
    def point(a,r,h):
        t=radians(a)
        return (r*sin(t),-.6+r*.765*cos(t),.07+1.46*max(0,-cos(t))**2-.65*max(0,cos(t))**2+h)
    def band(n,a,b,rad,w,h,z,c,k=22,bevel=0):
        join(n,[[point(a+(b-a)*j/k,rad+w*u,z+h*v) for u,v in curve(12,.66)] for j in range(k+1)],c,bevel,True)
    band('Inner ring',0,360,6.05,.76,.35,-.08,B,88)
    for i in range(4):
        a=i*90
        band('Petal',a+5,a+85,6.1,.9,.48,.05,P)
        band('Gold ferrule',a-5,a+5,6.1,.91,.49,.05,S,5)
        for j in (12,40,78):band('Break line',a+j,a+j+.78,6.1,.91,.49,.05,B,2)
        band('Outer cheek',a+16,a+73,6.96,.073,.178,.05,B,19)
        band('Pulse guide',a+21,a+68,7.026,.036,.046,.05,'Rose14',17)
        band('Team key',a+7,a+9,6.1,.915,.49,.05,'Team',3)
        band('Ventral inlay',a+16,a+74,6.12,.18,.048,-.449,S)
        for j in range(5):
            band('Warp cells',a+j*16+6,a+j*16+18,5.2,.059,.133,.05,L,5,0)
        for j in range(2):
            rows=[]
            for k in range(19):
                t=k/18
                rows.append([point(a+16+j*6+(58-9*j)*t,6+.24*sin(t*pi)+.27*j+u*(.012+(.118-.07*j)*sin(t*pi)),.522-.045*j+.022*v) for u,v in curve(6,.6)])
            join('Solar ribbon',rows,W if j else L,0,True)
    group=root
def render(name,direction,width,height,margin=1.08):
    cam.location=direction;cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    inv=cam.rotation_euler.to_matrix().transposed()
    pts=[inv@p for p in cloud]
    lo,hi=[V([f(x) for x in zip(*pts)]) for f in (min,max)]
    cam.location+=inv.transposed()@((hi+lo)/2)
    cam.data.ortho_scale=max((hi-lo).x,(hi-lo).y*width/height)*margin
    sc.render.resolution_x=width;sc.render.resolution_y=height;sc.render.filepath=str(name)
    bpy.ops.render.render(write_still=True)
def pack(id):
    rot=Matrix(((-1,0,0),(0,0,1),(0,1,0)))
    dg=bpy.context.evaluated_depsgraph_get()
    parts=defaultdict(list);tris=0
    for o in sources:parts[o.parent].append(o)
    top=obj('Plane_'+id)
    nodes={root:top}
    bpy.ops.object.select_all(action='DESELECT');top.select_set(True)
    for p,items in parts.items():
        pts=[];faces=[];materials=[];idx=[];norms=[]
        for item in items:
            ev=item.evaluated_get(dg);me=ev.data
            me.calc_loop_triangles()
            offset=len(pts)
            pts.extend(rot@(ev.matrix_world@v.co-p.location) for v in me.vertices)
            m=me.materials[0]
            if m not in materials:materials.append(m)
            for t in me.loop_triangles:
                faces.append(tuple(offset+j for j in t.vertices));idx.append(materials.index(m))
                norms.extend(rot@me.corner_normals[j].vector for j in t.loops)
        md=bpy.data.meshes.new('Rigid');md.from_pydata(pts,[],faces);md.update()
        for m in materials:md.materials.append(m)
        for face,k in zip(md.polygons,idx):face.material_index=k;face.use_smooth=True
        md.normals_split_custom_set(norms)
        name='Hull' if p==root else p.name
        p.name='Source_'+p.name
        body=obj(name,md,top,rot@p.location);body.select_set(True)
        if p!=root:nodes[p]=body
        tris+=len(faces)
    for m in markers:
        name=m.name;m.name='Source_'+name
        obj(name,None,nodes[m.parent],rot@m.location).select_set(True)
    bpy.context.view_layer.objects.active=top
    bpy.ops.export_scene.fbx(filepath=str(OUT/'Models'/('Plane_'+id+'.fbx')),use_selection=True,object_types={'EMPTY','MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',use_space_transform=False,bake_anim=False,add_leaf_bones=False,use_triangles=True)
    print('FLIGHT14',id,len(parts),tris,len(markers),flush=True)

if not bpy.app.background:raise RuntimeError('Isolated background build only')
colors['Rose14']='FF439B'
for id,code,design,size in [('Kite','IX_12',kite,(13,11,3.8)),('Anvil','HF_13',anvil,(16,17,5)),('Mirage','SP_14',mirage,(14,12,3.5))]:
    if '--' in sys.argv and id not in sys.argv[sys.argv.index('--')+1:]:continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    sc=bpy.context.scene;sc.name=code+'_'+id;sc.unit_settings.system='METRIC'
    coll=bpy.data.collections.new(sc.name);sc.collection.children.link(coll)
    mat={}
    for n,hexcode in colors.items():
        m=bpy.data.materials.new(n);mat[n]=m
        rgb=tuple((int(hexcode[i:i+2],16)/255)**2.2 for i in(0,2,4))+(1,)
        m.diffuse_color=rgb;m.use_nodes=True
        bs=m.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=rgb
        bs.inputs['Roughness'].default_value=.17 if n in (A,'Petrol14') else .31
        bs.inputs['Metallic'].default_value=.61 if n in (M,D,id+'_Sec',A,'Petrol14') else .24
        if n.endswith('_Light') or n=='Rose14':
            bs.inputs['Emission Color'].default_value=rgb;bs.inputs['Emission Strength'].default_value=3
    P=id+'_Pri';S=id+'_Sec';L=id+'_Light'
    sources=[];markers=[]
    root=group=obj('Root');root.empty_display_size=.35
    design();marker('Camera_Target',(0,0,.38))
    bpy.context.view_layer.update()
    cloud=[o.matrix_world@v.co for o in sources for v in o.data.vertices]
    span=V([max(col)-min(col) for col in zip(*cloud)])
    adjust=Matrix.Diagonal(V([size[i]/span[i] for i in range(3)]))
    for o in sources:o.data.transform(adjust.to_4x4())
    for o in coll.objects:o.location=adjust@o.location
    bpy.context.view_layer.update()
    def evaluated_bounds():
        dg=bpy.context.evaluated_depsgraph_get()
        return [o.matrix_world@v.co for o in sources for v in o.evaluated_get(dg).data.vertices]
    cloud=evaluated_bounds()
    # Correct the reduction in span at sharp bevelled tips.
    if id=='Kite':
        span=[max(c)-min(c) for c in zip(*cloud)]
        correction=Matrix.Diagonal(V([size[i]/span[i] for i in range(3)]))
        for o in sources:o.data.transform(correction.to_4x4())
        for o in coll.objects:o.location=correction@o.location
        bpy.context.view_layer.update()
        cloud=evaluated_bounds()
    coll=bpy.data.collections.new('Studio');sc.collection.children.link(coll)
    cam=obj('Catalogue',bpy.data.cameras.new('Orthographic'));cam.data.type='ORTHO';sc.camera=cam
    for pos,power,area,color in [((3,-3,-12),1700,10,(.8,.9,1)),((8,5,16),3400,9,(1,.94,.84)),((-10,-8,10),3800,8,(.66,.8,1)),((1,13,3),1450,8,(1,1,1)),((1,-14,2),1600,10,(.88,.91,1))]:
        light=bpy.data.lights.new('Softbox','AREA');light.energy=power;light.shape='DISK';light.size=area;light.color=color
        o=obj('Softbox',light,None,pos);o.rotation_euler=(-V(pos)).to_track_quat('-Z','Y').to_euler()
    sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
    sc.world=bpy.data.worlds.new('Pearl');sc.world.color=(.38,.42,.54)
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.film_transparent=True;sc.render.resolution_percentage=100;sc.render.image_settings.color_mode='RGBA'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                v=area.spaces.active;v.overlay.show_overlays=False;v.shading.color_type='MATERIAL';v.shading.show_cavity=True
                v.region_3d.view_distance=max(size)*1.36;v.region_3d.view_rotation=V((-15,23,18)).to_track_quat('-Z','Y')
    for view,d in [('Belly',(0,0,-27)),('Top',(0,0,27)),('Rear',(0,-27,2)),('Side',(25,0,0)),('Front',(0,26,0))]:
        render(CHECK/(id+view+'.png'),d,480,400)
    render(OUT/'Icons'/(id+'.png'),(17,21,15),384,288)
    sc.cycles.samples=10
    sc.world.color=(.085,.111,.17);sc.render.film_transparent=False
    render(CHECK/(id+'.png'),(-15,23,18),1100,850)
    print('BOUNDS',id,[round(max(v)-min(v),3) for v in zip(*cloud)],flush=True)
    sc.cycles.samples=32
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/(sc.name+'.blend')),compress=True)
    pack(id)

