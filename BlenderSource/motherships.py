"""SKY BANG Expedition — editable motherships, built in an isolated Blender 5.3 process."""
from pathlib import Path
from math import sin, cos, pi, tau, radians
from mathutils import Vector as V, Matrix
import sys,json,bpy,bmesh
BASE=Path(__file__).resolve().parent/'Motherships'
NAMES='Goliath Leviathan Hydra Tempest Aegis HiveQueen Kraken Eclipse Chronos Ragnarok Archangel Abyss Oblivion Omega'.split()
SIZE=[100,140,132,146,145,119,176,164,160,205,210,226,250,300]
COLORS=[
'535F71 98A4B7 F04B22 FFB125','213967 FFF1DC D99052 26FFFE','A45423 E7A84D 971D20 FF3523',
'30316F AEAEDA 5638AE CB69FF','2356AD FFF4DA D49143 16FFFB','333641 696878 FFAD07 FF9113',
'243E53 7B91A9 E84C25 FF9423','211B37 595677 932452 F049FF','263CAA EBF5FF E7A642 28ECFF',
'43232F 80505B E23220 FF6416','F4EEE2 FFFEF7 F3AE29 21FFAB','2E3468 635A8D E79A33 FF35DF',
'ADB1BE F7F1DE C63128 FF3712','322235 BA2634 EFAB41 FF1233']
P,W,A,L,D,M,G,H=range(8)
X,Y,Z=(1,0,0),(0,1,0),(0,0,1)
S=(-1,1)
def side(s):return 'L' if s<0 else 'R'
def rot(axis,a):return Matrix.Rotation(radians(a),3,axis)
I=Matrix.Identity(3)
def basis(d):return V(d).normalized().to_track_quat('Z','Y').to_matrix()
def axes(u,v,w):return Matrix([u,v,w]).transposed()
def at(c,m,v):return V(c)+m@V(v)
def joint(name,pos=(0,0,0),parent='Hull',turn=(0,0,0),travel=(0,0,0),weak=True):
    assert name not in parts,name
    parts[name]=(V(pos),parent,V(turn),V(travel))
    if weak: marker('Weak_'+name,pos,name)
    return name
def marker(name,pos,parent='Hull'):
    assert name not in marks,name
    marks[name]=(V(pos),parent)
def raw(o,v,f,c,b=0):
    if type(c)==int:c=[c]*len(f)
    assert len(f)==len(c)
    chunks.setdefault((o,b),[]).append((v,f,c))
def loft(o,loops,mat,b=0,closed=False):
    n=len(loops[0]); k=len(loops)
    faces=[]; colors=[]
    for j in range(k if closed else k-1):
        for i in range(n):
            l=(i+1)%n; q=(j+1)%k*n
            faces.append((j*n+i,j*n+l,q+l,q+i))
            colors.append(mat(j,i) if callable(mat) else mat)
    if not closed:
        faces.extend([tuple(range(n)),tuple(range((k-1)*n,k*n))])
        colors.extend([mat(0,-1),mat(k-2,-1)] if callable(mat) else [mat]*2)
    raw(o,[p for row in loops for p in row],faces,colors,b)
def rect(x,y,d=.25):
    f=1-d
    return [(-x*f,-y),(x*f,-y),(x,-y*f),(x,y*f),(x*f,y),(-x*f,y),(-x,y*f),(-x,-y*f)]
def poly(o,xy,z,h,c,b=0,m=I,org=(0,0,0),trim=1):
    mid=V((sum(x for x,y in xy)/len(xy),sum(y for x,y in xy)/len(xy),0))
    loft(o,[[at(org,m,mid+V((x-mid.x,y-mid.y,0))*k+V((0,0,z+t*h*.5))) for x,y in xy] for t,k in [(-1,1),(1,trim)]],c,b)
def box(o,ctr,size,c,b=0,m=I,cut=.16,trim=1):
    x,y,z=size;poly(o,rect(x/2,y/2,cut),0,z,c,b,m,ctr,trim)
def beam(o,a,b,w,c,h=None,bev=0):
    d=V(b)-V(a);box(o,(V(a)+V(b))*.5,(w,h or w,d.length),c,bev,basis(d))
def roundpart(o,ctr,rs,c,axis=Z,n=16,inner=False,ratio=1,m=None):
    m=basis(axis) if m is None else m
    n=max(6,int(n*[1,.76,.51][lod]))
    loft(o,[[at(ctr,m,(r*cos(t*tau/n),r*ratio*sin(t*tau/n),h)) for t in range(n)] for h,r in rs],c,0,inner)
def disk(o,ctr,r,h,c,axis=Z,n=16,ratio=1):
    roundpart(o,ctr,[(-h*.5,r),(h*.5,r)],c,axis,n,False,ratio)
def ring(o,ctr,r,w,h,c,axis=Z,n=28,ratio=1,m=None):
    roundpart(o,ctr,[(-h/2,r),(h/2,r),(h/2,r-w),(-h/2,r-w)],c,axis,n,True,ratio,m)
def orb(o,ctr,r,c,ratio=1):
    roundpart(o,ctr,[(r*z,r*k) for z,k in [(-.98,.21),(-.7,.71),(-.38,.93),(0,1),(.38,.93),(.7,.71),(.98,.21)]],c,Z,16,False,ratio)
def gem(o,ctr,r,h,c):
    roundpart(o,ctr,[(-h,.05),(-h*.06,r),(h*.06,r),(h,.05)],c,Z,6)
def ribs(o,sections,c,b=.22,cut=.34):
    # (station along Y, center X, elevation, half beam, half depth)
    loft(o,[[(x+a,y,z+d) for a,d in rect(w,h,cut)] for y,x,z,w,h in sections],c,b)
def shaft(o,ctr,r,d,c,axis=Y):
    roundpart(o,ctr,[(-d*.5,r*.83),(-d*.39,r),(d*.38,r),(d*.5,r*.81)],c,axis,12)
def portholes(o,ctr,w,num,m=I,color=H):
    if lod==2:return
    box(o,ctr,(w,.34,1.2),D,0,m)
    for i in range(num):
        if i%6!=4:box(o,at(ctr,m,((i-(num-1)*.5)*w/num,.195,0)),(.62*w/num,.14,.59),color,0,m,0)
def vent(o,ctr,w,d,m=I):
    if lod==2:return
    box(o,ctr,(w,d,.26),D,0,m)
    if not lod:
        for i in range(5):
            box(o,at(ctr,m,(0,(i-2)*d*.17,.23)),(w*.87,d*.087,.32),M,0,m,0)
def bridge(pos,w=18,k=3,radar=True,name="Bridge"):
    x,y,z=pos;o=joint(name,(x,y,z))
    for j in range(k):
        a=w*(1-j*.17);dep=a*.62
        box(o,(x,y,z+1.65),(a,dep,3.4),P,.23,cut=.34,trim=.84)
        box(o,(x,y,z+2.07),(a*.95,dep*.95,1.4),D,.12,cut=.34)
        portholes(o,(x,y+dep*.478,z+2.12),a*.6,int(a*.48)+3)
        for s in S:portholes(o,(x+s*a*.477,y,z+2.12),dep*.6,5,rot(Z,-90*s))
        box(o,(x,y,z+3.36),(a*.91,dep*.91,.62),W,.105,cut=.32)
        z+=3.57;y-=.57
    if radar:
        r=joint('Radar' if name=='Bridge' else name+'_Radar',(x,y,z),o,(0,0,137))
        disk(r,(x,y,z+.6),2,1.25,D)
        disk(r,(x,y,z+2.92),.38,4.8,M)
        box(r,(x,y,z+5),(8,1.2,3.75),M,.16)
        box(r,(x,y+.6,z+5),(7.45,.2,3.27),D)
        if lod<2:
            for i in range(7):box(r,(x+1.05*(i-3),y+.75,z+5),(.13,.1,3.15),M)
            for s in S:box(r,(x,y+.76,z+s*.56+5),(7.4,.1,.13),M)
    for s in S:
        x1=x+s*w*.175
        disk(o,(x1,y+1,z+1),.5,2.4,M)
        disk(o,(x1,y+1,z+2.8),.16,3.4+s*.95,D)
        disk(o,(x1,y+1,z+4.5+s*.475),.25,.55,L)
def engine(n,c,r,d,axis=(0,-1,0),parent='Hull'):
    v=V(axis);o=joint('Engine_'+n,c,parent)
    def off(t):return V(c)+v*(t*d)
    roundpart(o,c,[(-.55*d,r*.65),(-.39*d,r),(-.27*d,r*1.04),(.18*d,r),(.26*d,r*.85),(.41*d,r*.89),(.5*d,r*.73)],lambda j,i:[D,A,W,P,D,M,D][j],axis,20)
    for t,f,col in [(.51,.59,M),(.524,.48,L),(.55,.34,D),(.57,.27,L)]:
        disk(o,off(t),r*f,d*.032,col,axis,18)
    marker('Exhaust_'+n,off(.61),o)
    if lod==0:
        for t in [-.23,.15,.33]:ring(o,off(t),r*(1.05 if t<.2 else .91),r*.08,d*.035,D,axis,20)
def turret(n,c,r=4,count=2,parent='Hull',long=2.5,angle=0):
    x,y,z=c;h=joint('Turret_'+n,c,parent,(0,0,angle or (25 if x>=0 else -25)))
    for f,t,k,col in [(1.14,.11,.22,D),(1,.33,.23,M),(.96,.5,.16,A)]:
        disk(h,(x,y,z+t*r),f*r,k*r,col,Z,14)
    box(h,(x,y,z+.94*r),(1.8*r,1.84*r,.95*r),P,.14,cut=.34,trim=.76)
    for s in S:box(h,(x+s*.75*r,y,z+1.0*r),(.41*r,1.44*r,.84*r),A,.12,cut=.32,trim=.78)
    g=joint('Barrels_'+n,(x,y,z+r),h,(16+stage,0,0),weak=False)
    for j in range(count):
        a=x+(j-(count-1)/2)*r*.5
        shaft(g,(a,y+.83*r,z+r),r*.28,.97*r,D)
        disk(g,(a,y+long*r*.5,z+r),r*.172,long*r,M,Y,10)
        shaft(g,(a,y+long*r,z+r),r*.23,.53*r,D)
        disk(g,(a,y+(long+.28)*r,z+r),r*.113,r*.047,L,Y,10)
        marker('Muzzle_'+n+'_'+str(j),(a,y+(long+.31)*r,z+r),g)
    if lod==0:vent(h,(x,y-.19*r,z+1.42*r),r*.67,r*.69)
def bay(n,c,w,d=6,m=I,parent='Hull'):
    o=joint('Hangar_'+n,c,parent)
    def pt(x,y,z):return at(c,m,(x,y,z))
    box(o,c,(w,3,d),D,.13,m)
    for s in S:
        box(o,pt(s*w*.508,1,0),(w*.116,5,d+1.6),W,.2,m)
        box(o,pt(0,1,s*d*.54),(w,5.1,1.15),P,.15,m)
        box(o,pt(s*w*.31,3,-d*.43),(.32,4,.13),H,0,m)
        door=joint('Door_'+n+side(s),pt(s*w*.45,1.9,0),o,travel=m@V((s*w*.15,0,0)),weak=False)
        box(door,pt(s*w*.38,1.9,0),(w*.22,.5,d*.89),M,.09,m)
        box(door,pt(s*w*.29,2.17,0),(.33,.2,d*.64),A,0,m)
    box(o,pt(0,3.54,d*.55),(w*.46,.22,.31),H,0,m)
    marker('Launch_'+n,pt(0,4,0),o)
def lens(n,c,r,axis=Y,parent='Hull'):
    o=joint(n,c,parent)
    for i,(f,col) in enumerate([(1,D),(.89,M),(.75,A),(.63,D),(.56,L),(.37,H)]):
        if lod and i in [1,3]:continue
        disk(o,V(c)+V(axis)*r*i*.06,r*f,r*.45,col,axis,22)
    marker('FX_'+n,V(c)+V(axis)*r*.59,o)
def arrow(o,c,w,m=I):
    poly(o,[(-w,1),(-w,-.2),(0,-2.4),(w,-.2),(w,1),(0,-1.1)],0,.09,W,0,m,c)
def launchpod(n,c,m=I,parent='Hull'):
    o=joint('Missiles_'+n,c,parent,travel=m@V((0,0,1.65)))
    box(o,c,(5.2,7,2.45),P,.18,m)
    box(o,at(c,m,(0,0,1.21)),(4.7,6.5,.37),D,.06,m)
    for j in (-1,0,1):
        for s in S:
            v=at(c,m,(s*1.03,j*1.99,1.4));disk(o,v,.79,.16,A,m@V(Z),8)
            if lod<2:disk(o,v+m@V((0,0,.13)),.53,.2,L,m@V(Z),8)
    marker('Missile_'+n,at(c,m,(0,0,2)),o)
def tower(o,c,w,h,col=W):
    x,y,z=c
    box(o,(x,y,z+h*.36),(w,w,h*.74),col,.16,cut=.32,trim=.69)
    box(o,(x,y,z+h*.8),(w*.69,w*.69,h*.43),A,.1,cut=.4,trim=.13)
    box(o,(x,y+w*.43,z+h*.35),(w*.29,.5,h*.53),L,.08,trim=.78)
def armor(o,c,size,col=P):
    box(o,c,size,col,.23,cut=.22,trim=.94)
def spine(half,length,h,clr=P):
    f=half;t=length/2
    ribs('Hull',[(y*t,0,z*h,x*f,a*h) for y,x,z,a in [(-1,.66,0,.56),(-.72,.95,0,.92),(-.28,1,0,1),(.49,.95,.09,.91),(.87,.69,.13,.68),(1,.34,.16,.31)]],lambda j,i:D if i in [0,1,7] else clr,.38)
    for s in S:
        for j in range(4):
            y=(-.59+.29*j)*t
            box('Hull',(s*f*.935,y,-.43*h),(f*.16,.253*t,h*.61),P if j%2 else D,.17)
            box('Hull',(s*f*1.014,y,-.42*h),(.22,.16*t,.52),L)
def enginebank(xs,y,z,r,d):
    for i,x in enumerate(xs):engine(str(i+1),(x,y,z),r,d)
def band(o,c,r,w,d,n,angle=0,span=360,base=0,col=P,metal=W):
    # Individually armored sectors around a local Z axis
    mat=rot(X,angle)
    for i in range(n):
        a=radians(base+span*(i+.5)/n);m=mat@rot(Z,90+a*180/pi)
        length=2*r*sin(radians(span/n*.5))
        pt=at(c,mat,(r*cos(a),r*sin(a),0))
        box(o,pt,(length*1.05,w,d),col if i%4 else metal,.19,m,cut=.12,trim=.97)
        box(o,at(pt,m,(0,-w*.499,0)),(length*.62,.25,d*.42),D,0,m)
        box(o,at(pt,m,(0,-w*.52,0)),(length*.48,.32,d*.135),L,0,m)
        if lod==0:box(o,at(pt,m,(0,0,d*.51)),(length*.85,w*.56,.25),M,0,m)

def goliath():
    spine(21,88,10)
    for s in S:
        launchpod('Nose'+side(s),(s*9.8,21,11.48))
        for j in range(5):
            box('Hull',(s*5.15,-25+j*12,-9.85),(9.95,11.54,2.86),P,.25,cut=.26)
            box('Hull',(s*8.26,-25+j*12,-11.28),(1.04,7,.29),A)
            if j%2==0:vent('Hull',(s*4,-25+j*12,-11.4),4,6,rot(X,180))
        beam('Hull',(s*13,-32,-9.52),(s*13,32,-9.52),1.8,M)
        for j in range(3):
            box('Hull',(s*(3+j*5.3),-43.54,-.7),(4.87,3.3,9),P,.22)
            box('Hull',(s*(3+j*5.3),-45.22,-.7),(3,.28,1.3),L)
    armor('Hull',(0,-3,9),(43,68,4),M)
    for i in range(-2,3):
        box('Hull',(i*5.4,8,11.05),(5.3,40,.24),P,.05,cut=.02)
    for s in S:
        q=side(s)
        o=joint('Bastion_'+q,(s*23,0,0))
        ribs(o,[(y,s*x,z,w,h) for y,x,z,w,h in [(-40,20,0,10,7),(-27,22,0,13,11),(3,23,0,14,12),(29,23,0,14,12),(45,23,-1,12,7),(49,23,-2,11,5)]],lambda j,i:D if i in [0,7,1] else P,.5)
        box(o,(s*23,49,-1.5),(17,.9,4),D,.19)
        box(o,(s*23,49.53,-1.5),(12,.2,1.1),L)
        for k in S:
            beam(o,(23*s+k*10,30,11.25),(23*s+k*8.9,46,5.46),3.4,A,1.88,.17)
        m=rot(X,-20)@rot(Z,180)
        for j in (0,1):arrow(o,(s*23,36+j*3,10.11-j*1.1),4.6,m)
        for j in range(6):
            y=-21+j*9.7
            X1=35.4 if j<2 else 36.4
            armor(o,(s*X1,y,.3),(3.58,9.18,12),A if j in (1,4) else P)
            if j in (1,4):box(o,(s*X1,y,5),(3.06,9.16,5.3),A,.16)
            else:
                portholes(o,(s*(X1+1.75),y,2.51),7,6,rot(Z,-90*s))
                box(o,(s*(X1+1.82),y,-2.7),(.36,6.33,2.8),M,.12)
        for j,y in enumerate([-24,3,29]):
            c=(s*24,y,-13)
            engine('Lift'+q+str(j),c,6.5,10,(0,0,-1),o)
            box(o,(s*24,y,-14.3),(13,14,5.6),P,.2,cut=.38)
            box(o,(s*24,y,-16.24),(13.2,14.1,1.38),A,.1,cut=.38)
        for j in range(4):
            y=-26+j*13.7
            box(o,(s*32.1,y,11.66),(6.22,12.9,1.24),P,.18)
            if j in (0,2):vent(o,(s*32.4,y,12.31),4.45,6.8)
            for b in S:box(o,(s*33.8,y+b*4,12.36),(1.13,1.02,.34),W)
        for j in range(3):
            y=31+j*5
            box(o,(s*35.55,y,-.57),(1.55,4.72,5.3),M,.14)
        for j in range(3):
            box(o,(s*(13+j*3),30.45,11.74),(2.45,1.9,1.12),M,.12)
        for j in range(4):
            box(o,(s*(17+j*3.86),43,-8.46),(3.37,3.2,1.87),D,.18)
        turret('Main'+q,(s*23,18,11.96),6.65,2,o,2.34)
        armor(o,(s*20,-15,13),(20,21,10),P)
        bay('Deck'+q,(s*19,-5.62,14.32),14,6.25,parent=o)
        for k in S:box(o,(s*19+k*4.4,3,12.19),(.39,11,.13),A)
        for k in S:box('Hull',(s*(6+k*2.57),10,11.2),(.32,41,.12),A)
        vent(o,(s*27,-17,18.11),4,8)
        if stage>=2:
            turret('Laser'+q,(s*19,-15,18),4.6,1,o,2.14,38*s)
            lens('Optic_'+q,(s*19,-10.6,20.7),2.12,parent='Turret_Laser'+q)
        if stage>=3:
            armor(o,(s*39,-6,0),(9,29,14),D)
            bay('Drone'+q,(s*43,-6,0),22,8,rot(Z,-s*90),o)
            for j in S:box(o,(s*39,-6+j*11,7),(9.4,3,1.4),A,.17)
        if stage>=4:
            gen=joint('Shield_'+q,(s*31,-18,9),o,(0,s*17,0))
            beam(gen,(s*31,-18,9),(s*35,-22,25),4,M,4,.26)
            ring(gen,(s*36,-22,26),7.2,2.3,5,A,Y,12)
            ring(gen,(s*36,-22,26),5.22,.82,5.3,L,Y,12)
            for j in range(3):
                box(o,(s*38,13+j*6,0),(6.6,5.8,16),W if j==0 else P,.34,trim=.78)
        if stage>=5:
            launchpod(q,(s*32,3,12.3))
            turret('Siege'+q,(s*7,-3,12),4.53,2,long=5)
    armor('Hull',(0,-21,12),(27,27,9),P)
    bridge((0,-19,16.43),23,4)
    enginebank([-19,0,19],-39,12,9.4,22)
    for s in S:
        box('Hull',(s*9,40,0),(5,12,15),M,.33)
        sh=joint('Shutter_'+side(s),(s*8.6,45,0),travel=(s*3,0,0))
        box(sh,(s*9,45,0),(5.5,6,15),P,.26,cut=.27)
    lens('Core',(0,43,0),8.35 if stage<5 else 10.1)
    if stage==5:
        ring('Core',(0,47,0),8.75,.83,1.8,L,Y)
        for s in S:
            beam('Hull',(s*9,-29,15),(s*15,-38,40),4,A,6,.27)

def leviathan():
    rows=[(-48,3,3,4),(-36,4,7,7),(-26,3,14,11),(-13,1,19,15),(10,0,21,16),(29,0,20,16),(42,1,17,14),(48,2,12,10),(51,2,7,6),(52,2,2,2)]
    def hullrow(y,z,w,h):
        return [(w*x,y,z+h*t) for x,t in [(-.62,.83),(.62,.83),(.89,.63),(1,.27),(.988,.16),(.9,-.42),(.58,-.86),(.22,-1),(-.22,-1),(-.58,-.86),(-.9,-.42),(-.988,.16),(-1,.27),(-.89,.63)]]
    loft('Hull',[hullrow(*row) for row in rows],lambda j,i:A if i in [3,11] else W if 4<=i<=10 else P,.21)
    bridge((0,-9,13),16,3)
    for s in S:
        for j in range(5):
            y=-16+j*9
            box('Hull',(s*13.4,y,12.8),(5.45,8.65,1.4),W if j==0 else P,.18)
            portholes('Hull',(s*16.08,y,12.61),6.5,6,rot(Z,-90*s))
        for j in range(3):
            box('Hull',(s*7,-15-j*3,13.45-j*.46),(4,2.8,.62),A,.14)
        beam('Hull',(s*8,37,13.1),(s*2,43,11.6),.9,A)
        box('Hull',(s*4,36.7,13.28),(5.4,2,.5),W,.12)
    box('Hull',(0,11,13.2),(21,43,1.1),P,.15)
    for s in S:
        q=side(s)
        beam('Hull',(s*7,31,13.78),(s*7,-3,13.78),.31,W)
        for j in range(6):
            y=-10+j*7.18;x=s*(19.12+1.11*sin(j*.56))
            o=joint('Gill_'+q+str(j),(x,y,3),turn=(0,s*(23+stage*3),0))
            m=rot(Y,11*s)
            box(o,(x,y,-.84),(2.7,6.6,11.8),A,.32,m,cut=.24)
            box(o,(x+s*1.43,y,-.84),(1,5.6,10.4),D,.2,m)
            for k in range(6):
                box(o,at((x,y,-.84),m,(s*1.95,0,k*1.44-3.6)),(.4,4.48,1.1),L,.11,m)
            marker('Torpedo_'+q+str(j),(x+s*2.45,y,0),o)
        fin=joint('Flipper_'+q,(s*17,27,-4),turn=(0,-s*24,0))
        shaft(fin,(s*18,27,-4),3.88,7,W,X)
        lens('Hinge_'+q,(s*20,27,-4),3,X if s>0 else (-1,0,0),fin)
        for j in range(3):
            u=j/3;v=(j+1)/3
            def f(k,front):return (s*(19+24*k),27-18*k+(4.7 if front else -6)*(1-.28*k))
            poly(fin,[f(u,0),f(u,1),f(v,1),f(v,0)],-4-j*.34,2.3,W if j!=1 else P,.2,trim=.94)
        beam(fin,(s*20,31.7,-3.8),(s*43,12.3,-4.6),1.4,A,1.7,.1)
        tail=joint('Tail_'+q,(0,-45,9),turn=(12,0,0))
        poly(tail,[(0,-42),(s*18,-40),(s*23,-44),(s*7,-51),(0,-50)],10,3.8,W,.26,trim=.78)
        beam(tail,(0,-49,10),(s*22,-44,10),2.3,A)
        engine(q,(s*9,-29,2),5.5,12)
        engine('Lift_'+q,(s*8,12,-12),5.8,8,(0,0,-1))
        bay(q,(s*11,3,13),7,3.3)
        turret(q,(s*9,26,13.8),2.3)
        if stage>=2:launchpod(q,(s*8,14,14.2))
        if stage>=3:turret('Dorsal'+q,(s*9,-14,13),3.55,3)
        if stage>=4:
            for j in range(3):beam('Hull',(s*11,-19+j*6,10),(s*17,-26+j*6,20+j*2),3,A,4,.16)
        if stage>=5:engine('TailDrive'+q,(s*16,-24,0),6.5,22)
    beam('Hull',(0,-37,4),(0,-47,10),7,P)
    for j in range(6):box('Hull',(0,8+j*4.31,13.8),(.44,2.9,.15),W)
    lens('Core',(0,14,-15),5,(0,0,-1))
def hydra():
    spine(19,92,8)
    armor('Hull',(0,-4,7),(40,72,5),P)
    bridge((0,-19,9),19,3)
    for s in S:
        for k in range(5):
            box('Hull',(s*6.6,-2+4.5*k,9.53),(.49,3,.15),W)
            box('Hull',(s*16,-23+10*k,9.48),(6,9.52,.54),A if k==1 else W,.12)
        vent('Hull',(s*3,12,9.6),4.3,7)
        box('Hull',(s*13,29,6),(10,14,5),A,.46)
        portholes('Hull',(s*16,28,6.65),8,7,rot(Z,-90*s))
    enginebank([-14,0,14],-43,3,7,15)
    for s in S:
        q=side(s);m=rot(Z,-90*s)
        for j in range(3):
            y=-22+j*18.5
            bay(q+str(j),(s*19,y,3.8),14,7,m)
            box('Hull',(s*20,y,-4),(4,17.6,5),A if j==1 else P,.21)
            box('Hull',(s*21.9,y,-4),(.42,10,.85),L)
            engine('Lift'+q+str(j),(s*13,y,-7),4.7,7,(0,0,-1))
            if j<stage-1:turret('Guard'+q+str(j),(s*14,y,9.22),3)
        beam('Hull',(s*18,-27,7),(s*20,-39,17+stage),3.4,A,6,.16)
        if stage>=4:launchpod(q,(s*9,6,10.3))
        if stage==5:engine('Assault'+q,(s*22,-26,9),5.8,14)
    for s in (-1,0,1):
        q=str(s+2);a=(s*11,28,6);b=(s*16,32,15 if s else 21);c=(s*19,28,23 if s else 32)
        o=joint('Neck_'+q,a,turn=(11,s*9,0))
        for i,(u,v) in enumerate([(a,b),(b,c)]):
            beam(o,u,v,7.9,P,7,.34)
            beam(o,V(u)+V((0,3,0)),V(v)+V((0,3,0)),4,A,2,.12)
            shaft(o,v,4.5,9,D,X)
            for d in S:
                disk(o,V(v)+V((d*4.55,0,0)),3.06,.8,W,X)
                beam(o,V(u)+V((d*3.3,-3,0)),V(v)+V((d*3.3,-3,0)),1.3,M)
        x,y,z=c
        g=joint('Head_'+q,c,o,(8,0,-s*26))
        armor(g,(x,y+2,z+5),(13,18,12),W)
        box(g,(x,y+11,z+5),(9.6,3,10),D,.3)
        box(g,(x,y+12.6,z+5),(2.1,1.4,8.3),L,.15)
        for d in S:
            box(g,(x+d*5.9,y+3,z+5),(2.3,16,6),P,.22)
            portholes(g,(x+d*7.1,y+3,z+5),9,5,rot(Z,-d*90),L)
            disk(g,(x+d*2,y,z+12),.25,4,M)
            if stage>=3:beam(g,(x+d*3,y-3,z+9),(x+d*5,y-8,z+14+stage),2,A,3,.11)
        vent(g,(x,y+6,z+11),6,4)
        marker('Laser_'+q,(x,y+13.6,z+5),g)
    lens('Core',(0,44,0),5)
def tempest():
    ring('Hull',(0,0,-2),48,13,7,P,Z,48)
    band('Hull',(0,0,0),42,16,11,32)
    ring('Hull',(0,0,5.5),44,.43,.21,W,Z,64)
    ring('Hull',(0,0,5.5),39,.25,.21,H,Z,64)
    ring('Hull',(0,0,-4),35.2,1.4,1.1,L,Z,48)
    ring('Hull',(0,0,5.85),43,6,.75,P,Z,64)
    ring('Hull',(0,0,6.25),40,.46,.12,W,Z,64)
    for j in range(24):
        m=rot(Z,j*15)
        box('Hull',at((0,0,0),m,(0,41,6.3)),(.62,3,.16),H,0,m)
        if j%3==0:portholes('Hull',m@V((0,34,1)),6.3,6,m@rot(Z,180))
    armor('Hull',(0,41,1),(21,18,13),P)
    bridge((0,41,7),14,2,False)
    lens('Core',(0,49,1),5.6)
    for j,a in enumerate([0,-65,65]):
        m=rot(Z,a);c=m@V((0,-41,5))
        o=joint('Conductor_'+str(j),c,turn=(0,0,30))
        h=1 if j else 1.31
        roundpart(o,c,[(0,10),(2,8),(6,5),(7,4)],lambda i,k:[W,P,D][i])
        disk(o,c+V((0,0,11*h)),1.61,11*h,M)
        for i in range(6):disk(o,c+V((0,0,(7+i*1.62)*h)),2.86-i*.22,.75,L)
        for s in S:
            pts=[at(c,m,(s*u,0,v*h)) for u,v in [(3,5),(8,14),(8,18),(4,25)]]
            for u,v in zip(pts,pts[1:]):
                beam(o,u,v,3.44,W,3.9,.21)
                beam(o,u+m@V((-s*1.7,0,0)),v+m@V((-s*1.7,0,0)),.54,L)
            marker('Arc_'+str(j)+side(s),pts[-1],o)
    for s in S:
        engine(side(s),(s*20,-40,-3),6,13)
        bay(side(s),(s*27,31,6),9,3.2,rot(Z,-s*38))
        for j in range(3):
            m=rot(Z,-s*(18+31*j));p=m@V((0,42,5.5))
            if stage>j+1:turret(side(s)+str(j),p,3)
            else:vent('Hull',p,5,6,m)
        if stage>=3:
            for j in range(stage-1):
                a=-s*(19+j*24);p=rot(Z,a)@V((0,43,-4))
                engine('Cap'+side(s)+str(j),p,5,17,(0,0,-1))
        if stage==5:
            ring('Hull',(0,0,1),31,2.6,3,A,Z,40)
            ring('Hull',(0,0,2.4),30,.88,.61,L,Z,40)
            beam('Hull',(s*30,0,1),(s*36,0,1),4,M)
def aegis():
    spine(26,83,10)
    disk('Hull',(0,-5,6),31,9,P,Z,8)
    ring('Hull',(0,-5,10.3),30,1,.9,A,Z,8)
    bridge((0,21,8),15,2,False,"Forebridge")
    bridge((0,-9,10),23,3,False)
    tower('Bridge',(0,-10,19),8,15+stage*1.4)
    enginebank([-14,0,14],-34,0,7,16)
    lens('Core',(0,41,1),5)
    for s in S:
        bay(side(s),(s*11,29,7.3),10,4)
        for j in range(3):
            m=rot(Z,-s*(50+j*42));c=at((0,-5,0),m,(0,26,2))
            o=joint('Shield_'+side(s)+str(j),c,turn=(0,0,s*9),travel=m@V((0,5,3)))
            box(o,at(c,m,(0,6.55,7)),(16,1.2,16),P,.12,m,cut=.45)
            portholes(o,at(c,m,(0,5.93,6)),12,7,m@rot(Z,180),L)
            for k in S:
                beam(o,at(c,m,(k*4,-1,1)),at(c,m,(k*4,10,8)),3,A,3,.18)
                disk(o,at(c,m,(k*4,3,5)),2,2,M,m@V(X))
            for y,r,col,h in [(9,15,W,4),(11,13.6,D,1),(11.6,12.9,L,.5),(11.9,11.9,P,.7)]:
                disk(o,at(c,m,(0,y,7)),r,h,col,m@V(Y),6)
            for u,v in [(0,0),(0,5.4),(0,-5.4),(4.68,2.7),(-4.68,2.7),(4.68,-2.7),(-4.68,-2.7)]:
                ring(o,at(c,m,(u,12.32,7+v)),3.09,.23,.16,L,m@V(Y),6)
            if stage>=j+2:turret('Guard'+side(s)+str(j),at(c,m,(0,-4,9)),3)
        if stage>=3:tower('Hull',(s*10,-16,10),4.6,stage*4)
        if stage==5 and s>0:ring('Bridge',(0,-10,35),13,.95,1.24,A,Z,36)

def hive():
    roundpart('Hull',(0,0,0),[(-32,6),(-25,10),(-13,21),(6,34),(13,38),(20,34),(22,26)],lambda j,i:[D,P,D,A,P,W][j],Z,24)
    bridge((0,-9,22),19,3)
    lens('Core',(0,0,-32),5,(0,0,-1))
    for i in range(4):
        z=2-i*7.29;r=33-i*5.7;count=21-i*4
        o=joint('Brood_'+str(i),(0,0,z),turn=(0,0,(-1)**i*12))
        for j in range(count):
            m=rot(Z,j*360/count+8*i)@rot(X,-31)
            c=rot(Z,j*360/count+8*i)@V((0,r,z))
            d=m@V(Y)
            for q,w,v,col in [(0,4.6,1,D),(.65,4.15,.59,A),(1.11,3.21,.4,D)]:
                if lod==2 and q==0:continue
                disk(o,c+d*q,w,v,col,d,6)
            if not lod:ring(o,c+d*1.42,2.83,.27,.31,L,d,6)
            box(o,c+d*1.5,(3,.24,.69),H,0,m)
            marker('Launch_'+str(i)+'_'+str(j),c+d*2.3,o)
    band('Hull',(0,0,16),35,8,6,16,0,360,0,A,P)
    ring('Hull',(0,0,22),25,.55,.44,A,Z,24)
    for i in range(4):
        m=rot(Z,51+i*90);pt=lambda x,y,z:m@V((x,y,z))
        o=joint('Petal_'+str(i),pt(0,34,12),turn=(0,0,16),travel=pt(0,6,-2))
        beam(o,pt(0,34,12),pt(0,45,6),4,M)
        shaft(o,pt(0,45,6),4,6,D,m@V(X))
        path=[(37,-20),(44,-11),(48,1),(48,13),(44,21),(39,26+stage)]
        loft(o,[[pt(x,y+b,z) for x,b in rect(w,h)] for (y,z),w,h in zip(path,[.4,4,7,7,4,.4],[.6,3,4,4,3,.6])],lambda j,k:A if k in [3,4,5] else P,.22)
        if lod<2:
            for s in S:beam(o,pt(s*3,52,2),pt(s*3,52,12),.73,L)
        if stage>=2:turret('Sentry'+str(i),pt(0,24,22),3)
        if stage>=3:engine(str(i),pt(0,35,11),4.6,10,(0,0,-1))
        if stage>=4:tower('Hull',pt(0,17,22),6,12,A)
    if stage==5:
        ring('Hull',(0,-9,42),14,2,2,A,Z,12)
        ring('Hull',(0,-9,42.95),13,.53,.31,L,Z,12)
        for s in S:beam('Hull',(s*13,-9,42),(s*7,-9,25),2.4,P)
    for s in S:engine('Aft'+side(s),(s*12,-32,11),6,13)
def kraken():
    spine(19,80,9)
    box('Hull',(0,0,9),(37,60,2.3),M,.24)
    bridge((0,17,10.1),21,3)
    lens('Core',(0,38,1),5)
    enginebank([-12,0,12],-37,4,6.3,16)
    for s in S:
        q=side(s)
        bay(q,(s*18,-2,5),10,6,rot(Z,-s*90))
        for j in range(4):
            n=q+str(j);y=24-j*16;f=(1.5-j)*7
            a=V((s*14,y,-2));b=V((s*(28+stage),y+f,-6));c=V((s*(36+stage*1.7),y+1.43*f,-18-j%2*4))
            o=joint('Arm_'+n,a,turn=(0,17*s,-s*6))
            arm=joint('Elbow_'+n,b,o,(0,s*-22,0))
            for p,u,v in [(o,a,b),(arm,b,c)]:
                shaft(p,u,4.34,8,A,Y)
                disk(p,u+V((0,4.18,0)),2.85,.7,D,Y)
                disk(p,u+V((0,4.58,0)),1.66,.41,M,Y)
                beam(p,u,v,5.93,P,6.67,.36)
                for k in S:
                    beam(p,u+V((0,k*3,0)),v+V((0,k*3,0)),1.14,M)
                mid=u.lerp(v,.46)
                beam(p,mid,u.lerp(v,.68),6.3,W,7.18,.17)
            shaft(arm,c,3.52,6,A,Z)
            for k in S:
                claw=joint('Claw_'+n+side(k),c+V((k*2,0,0)),arm,(0,k*32,0),weak=False)
                u=c+V((k*4.6,0,-5.6));v=c+V((k*2.56,0,-10))
                beam(claw,c,u,2.5,D,2.87,.2);beam(claw,u,v,1.94,A,2.49,.18)
                marker('Grip_'+n+side(k),v,claw)
            if j<stage-1:launchpod(n,(s*14,y,11))
            box('Hull',(s*17,y,7),(5,13,5.24),A if j==0 else P,.24)
            portholes('Hull',(s*19.48,y,7),10,8,rot(Z,-s*90))
        turret(q,(s*10,-20,10),3.4)
        if stage>=3:engine('Boost'+q,(s*16,-32,-4),5.3,14)
    beam('Hull',(0,-12,10),(0,-22,22),3.3,A)
    beam('Hull',(0,-22,22),(12,-20,24),2.8,A)
    if stage>=4:tower('Hull',(0,-10,10),7,24,A)
    if stage==5:ring('Hull',(0,-10,23),10,2,2.6,L)
def eclipse():
    ribs('Hull',[(-49,0,0,3,2),(-35,0,0,12,7),(-12,0,0,18,9),(1,0,0,11,7),(8,0,0,6,4)],P,.36)
    bridge((0,-27,7),12,2,False)
    enginebank([-5,5],-42,0,3.8,13)
    core=joint('Core',(0,23,0),turn=(0,0,105))
    gem(core,(0,23,0),8.42,10,A);ring(core,(0,23,0),9,.67,.6,L,Z,12)
    marker('FX_Core',(0,23,0),core)
    for s in S:
        o=joint('Blade_'+side(s),(0,-26,0),turn=(s*9,0,0))
        ribs(o,[(y,0,z*s,w,h) for y,z,w,h in [(-43,3,6,3),(-29,6,15,4),(-7,9,17,4.76),(8,12,14,3.9),(25,13,9,2.82),(40,9,4,1.5),(52,5,.31,.29)]],lambda j,i:W if i in [1,5] else P,.23)
        for k in S:
            path=[(k*15,-26,6*s),(k*17,-7,9*s),(k*14,8,12*s),(k*9,25,13*s),(k*4,40,9*s),(k*.32,52,5*s)]
            for a,b in zip(path,path[1:]):beam(o,a,b,.5,L)
            bay(side(s)+side(k),(k*15,-16,s*4),13,4.4,rot(Z,-k*90))
            for j in range(stage):
                y=-26+6.7*j; x=k*(14+.52*j)
                beam(o,(x,y,s*10),(x*1.25,y-13,s*(11+stage)),2.34,A if j%2 else W,3.2,.17)
        if stage>=3:
            ring(o,(0,23,11.64*s),4.53,.74,.9,A)
            disk(o,(0,23,11.54*s),2,2.3,L)
        if stage>=4:turret('Umbra'+side(s),(s*8,-19,10),2.51)
        if stage==5 and s>0:ring(core,(0,23,0),9.8,.54,.59,L,Y,24)
def chronos():
    spine(9,78,5)
    bridge((0,7,5),12,2,False)
    enginebank([-6,0,6],-39,0,3.3,12)
    lens('Core',(0,36,.18),4)
    for s in S:
        ribs('Hull',[(y,x*s,z,w,h) for y,x,z,w,h in [(-37,10,0,2,3),(-6,10,0,4,4),(19,10,0,5,4),(42,9,-.5,3,2.44),(61,8,-1,.27,.16)]],lambda j,i:A if j==3 or i==3 else W if i in [1,2,4,5,6] else P,.19)
        beam('Hull',(s*10,19,4),(s*8.8,43,2),1.2,P)
        beam('Hull',(s*14,18,.5),(s*11.5,40,.25),.74,L)
        bay(side(s),(s*13,5,.3),12,4,rot(Z,-90*s))
        if stage>=2:turret(side(s),(s*9,19,4),2.66)
        if stage>=4:engine('Sprint'+side(s),(s*12,-37,0),4,19)
    for i in range(3):
        c=V((0,-6-i*13,0));r=18+3*i+stage*.55;m=rot(X,90)@rot(Y,(-1)**i*10)
        o=joint('Orbit_'+str(i),c,turn=(0,(-1)**i*68,(-1)**i*13))
        ring(o,c,r,2.7,3.7,P,n=44,m=m)
        for s in S:
            ring(o,at(c,m,(0,0,s*1.89)),r,.63,.47,A,n=40,m=m)
            beam('Hull',c,c+V((s*r,0,0)),2.8,A)
            shaft('Hull',c+V((s*14,0,0)),3.65,7,M,X)
        for j in range(28):
            p=m@rot(Z,j*360/28)
            box(o,at(c,p,(0,r-1.4,-1.92)),(.55,1.63,.35),L,0,p)
            if j%7==0:box(o,at(c,p,(0,r-1,0)),(4,4,5),A,.21,p)
        if stage>=3:ring(o,c,r-3.41,.47,.86,L,n=40,m=m)
        if stage==5:band(o,c,r+1.55,3.4,2.5,16,90)
        marker('Gate_'+str(i),c,o)

def ragnarok():
    ribs('Hull',[(y,0,z,w,h) for y,z,w,h in [(-48,0,12,8),(-32,-1,18,12),(22,0,17,12),(40,1,12,11),(55,3,.84,10)]],lambda j,i:A if i in [2,5] or j==3 else P,.33)
    armor('Hull',(0,-7,10),(34,67,5),P)
    enginebank([-10,0,10],-45,-1,5.8,13)
    lens('Core',(0,54,0),4)
    bridge((0,-12,12),18,4)
    for k in (-1,0,1):
        x=k*10;o=joint('Foundry_'+str(k+2),(x,-34,12),travel=(0,0,4))
        roundpart(o,(x,-34,12),[(-4,4.9),(3,4.88),(5,4),(14,3.6),(15,4.2),(17,4)],lambda j,i:[P,A,L,P,A][j])
        for j in range(6):beam(o,(x+4*cos(j*pi/3),-34+4*sin(j*pi/3),15),(x+3.91*cos(j*pi/3),-34+3.91*sin(j*pi/3),28),.71,M)
        disk(o,(x,-34,29),3.45,.32,D)
        ring(o,(x,-34,29.21),2.78,.48,.32,L)
        marker('Plume'+str(k+2),(x,-34,30),o)
    for s in S:
        q=side(s)
        for j in range(2):
            y=24-j*18
            box('Hull',(s*7,y,12),(13,14,2+j*6),W,.19)
            turret('Heavy'+q+str(j),(s*7,y,13+j*3),5.7,3,long=3.18+.22*stage)
        for j in range(11):
            y=-25+j*4.76
            beam('Hull',(s*14.6,y,-11),(s*18.3,y,1),2.4,A,2.92,.15)
            beam('Hull',(s*15.96,y,-10),(s*19.53,y,1),.78,L)
            box('Hull',(s*16.6,y,7),(4,4.57,6),W if j%3 else A,.31)
        for j in range(4):
            portholes('Hull',(s*18.51,-19+j*12,3),10,9,rot(Z,-s*90))
            beam('Hull',(s*17,-26+12*j,10),(s*17,-14.3+12*j,10),.64,W)
        for j in range(3):
            box('Hull',(s*12,33,11-j*3),(1,2,1),A)
            beam('Hull',(s*3,52,6-j*3),(s*10,42,7-j*3),1,L)
        bay(q,(s*17,-22,4),12,5,rot(Z,-90*s))
        if stage>=2:launchpod(q,(s*11,-24,13))
        if stage>=3:turret('Siege'+q,(s*13,-7,12),3.25,2,long=3)
        if stage>=4:
            for j in range(3):beam('Hull',(s*11,-14-j*5,11),(s*15,-18-j*6,23+stage),4,A,3,.23)
        if stage==5:turret('Spinal'+q,(s*5,36,12),3.6,2,long=4)
def archangel():
    spine(12,81,7,W)
    bridge((0,17,6),14,2,False)
    bridge((0,-12,6),22,3,False,'Sanctum')
    tower('Sanctum',(0,-14,15),12,23+stage,W)
    ring('Sanctum',(0,-14,36+stage),12,.61,.55,A,Z,38)
    lens('Core',(0,40,2),4.44)
    enginebank([-8,0,8],-38,0,4.2,11)
    for s in S:
        q=side(s)
        beam('Hull',(s*6,30,5),(s*3.7,40,3),2.6,A)
        beam('Hull',(s*4,11,7.2),(s*5,32,6),.69,A)
        for j in range(4):
            portholes('Hull',(s*10.44,-22+10*j,4.06),8,6,rot(Z,-90*s),L)
        tower('Hull',(s*4.62,-8,14),3.65,18,A)
        beam('Sanctum',(s*4.3,-8,16),(s*3,-9.5,31),.63,A)
        for j in range(3):
            y=-1-10*j
            p=V((s*10,y,4));u=V((s*20,y,5+j*5))
            o=joint('Wing_'+q+str(j),p,turn=(0,-s*(14+j*4),-s*9))
            beam(o,p,u,3.44,A,4.54,.27)
            shaft(o,u,3,6,A)
            disk(o,u+V((0,3,0)),1.67,.54,L,Y)
            end=V((s*(47+j*4),y-8,8+j*9))
            d=end-u;m=basis(d)
            loft(o,[[at(u,m,(x,b,d.length*t)) for x,b in rect(w,h,.35)] for t,w,h in [(0,1,1),(.13,3,4),(.72,3.6,4.56),(1,.7,.3)]],lambda k,i:A if k==0 or i in (1,5) else W,.16)
            for k in S:
                beam(o,at(u,m,(k*3.58,0,6)),at(u,m,(k*3.58,0,d.length*.72)),1,L)
            marker('Heal_'+q+str(j),end,o)
            if j<stage-1:tower('Hull',(s*8,y,7),4,7+3*j)
            if stage>=4:beam(o,at(u,m,(0,4,4)),at(u,m,(0,4,d.length*.73)),1.5,A)
        for j in range(3):
            bay(q+str(j),(s*11,18-10*j,1),7,4,rot(Z,-90*s))
        if stage==5:ring('Wing_'+q+'2',(s*27,-23,19),8,.55,.67,A,Y,32)
def abyss():
    o=joint('Core',(0,0,0),turn=(0,0,81))
    orb(o,(0,0,0),16.9,D)
    ring(o,(0,0,0),18,.88,2,L,X,48)
    marker('FX_Core',(0,0,0),o)
    for s in S:
        for k in S:
            n=side(s)+side(k)
            m=axes(Y,Z,X);u=V((0,2*s,2*k))
            o=joint('Anchor_'+n,u,turn=(s*k*8,0,0),travel=(0,3*s,2*k))
            path=[(y*s,k*z) for y,z in [(2,22),(10,20),(19,14),(25,6),(41,5),(53,10),(44,19),(27,27),(14,32),(3,32)]]
            poly(o,path,0,18,P,.42,m,trim=.92)
            for j in range(4):
                a,b=path[j],path[j+1]
                beam(o,(8.9,*a),(8.9,*b),.87,L)
                beam(o,(-8.9,*a),(-8.9,*b),.87,L)
            for v in S:
                beam(o,(v*8,11*s,30*k),(v*8,23*s,22*k),3,A,3)
                portholes(o,(v*9.1,s*34,k*12),12,10,rot(Z,-v*90))
            if k<0:
                for j in range(1+stage//2):
                    y=s*(8+10*j);shaft(o,(0,y,-28+j*3),3,12,P,Z)
                    gem(o,(0,y,-32+j*3),2.6,11,W)
            if stage>=2:turret(n,(0,s*27,k*26),3.45,parent=o)
            if stage>=4:lens('Node_'+n,(9,s*14,k*22),4.6,X,o)
    for k in S:
        tower('Hull',(0,0,k*25),5,10,P)
        shaft('Hull',(0,0,k*27),4,19,D,Z)
        box('Hull',(4,0,k*27),(1,1.4,11),L)
    ring('Hull',(0,0,0),23,3.8,8,M,X,44)
    if stage>=3:
        diskplane=rot(Y,18)@rot(X,17)
        ring('Core',(0,0,0),31,1.1,.84,L,n=46,m=diskplane)
        if stage==5:ring('Core',(0,0,0),35,1.9,.82,A,n=42,m=diskplane)
    bridge((0,-18,26),13,2)
    enginebank([-5,5],-43,12,4.6,12)
def oblivion():
    box('Hull',(0,-26,0),(39,38,20),P,.54,trim=.87)
    box('Hull',(0,-27,10),(30,31,2),M,.16)
    for s in S:
        portholes('Hull',(s*11,-7.12,7.86),12,9)
        vent('Hull',(s*10,-34,11.1),7,6)
        box('Hull',(s*17,-23,10),(4.3,26,2.6),A,.14)
    bridge((5,-23,11),15,3)
    lens('Core',(0,-7,0),6.26)
    enginebank([-13,0,13],-44,0,7,12)
    for s in S:
        q=side(s);o=joint('Rail_'+q,(s*9,-8,0),travel=(s*2.6,0,0))
        ribs(o,[(y,s*x,0,w,h) for y,x,w,h in [(-12,10,7,8),(3,10,6,7),(47,9,5,6),(58,9,4,4)]],P,.28)
        for j in range(9):
            y=-4+j*7
            box(o,(s*10,y,6.89-j*.13),(9,6.8,1.56),W if j%3 else A,.17)
            box(o,(s*(15.66-j*.24),y,0),(1.3,6.55,8.3),A if j%3==1 else M,.17)
            box(o,(s*(4.2-j*.14),y,0),(2.2,6.18,8.1),D,.2)
            for k in range(2):box(o,(s*(3.1-j*.14),y-1.4+3*k,0),(1,1.12,6.84),L)
        box(o,(s*9,58,0),(6,.8,5),D,.12)
        box(o,(s*9,58.47,0),(4,.25,1),L)
        marker('Muzzle_'+q,(s*9,59,0),o)
        for k in S:
            p=V((s*23,-20,k*5.92))
            cell=joint('Capacitor_'+q+side(k),p,turn=(0,s*44,0))
            shaft(cell,p,5.87,22,W)
            for j in [-7,-4,5]:ring(cell,p+V((0,j,0)),6.13,1.4,2,A,Y,16)
            lens('Drum_'+q+side(k),p+V((0,11,0)),5,Y,cell)
        beam('Hull',(s*12,-36,8),(s*(26+stage*2),-42,16),2.5,D,14,.3)
        for j in range(stage-1):
            turret(q+str(j),(s*12,-35+j*7,11),2.54)
        if stage>=3:launchpod(q,(s*10,4,8))
        if stage==5:engine('Aux'+q,(s*21,-38,3),6.5,16)
def omega():
    for j in range(5):
        z=6-j*6;w=30-j*4.6
        o=joint('Tier_'+str(j),(0,0,z),turn=(0,0,(-1)**j*11))
        roundpart(o,(0,0,z),[(-4,w-6),(1,w),(3,w),(3.6,w-2)],lambda j,i:[W,P,A][j],Z,8,ratio=1.18)
        for s in S:
            for k in S:
                a=rot(Z,45*(s+2*k))
                box(o,at((0,0,z),a,(0,w,1)),(w*.36,2.57,3.9),A,.18,a)
        if j<3:
            for s in S:
                m=rot(Z,-90*s)
                bay(str(j)+side(s),(s*(w-1),0,z),w*.51,3.16,m,o)
    ribs('Hull',[(-21,0,10,9,3),(7,0,10,9,4),(24,0,7,6,5),(38,0,6,4,3),(42,0,4,.6,1)],P,.22)
    for s in S:
        beam('Hull',(s*8.5,5,14),(s*3.65,38,8.7),1.27,A)
        beam('Hull',(s*21,10,10),(s*15,-14,10),4.61,W)
        tower('Hull',(s*16,-9,10),4,8,W)
        for j in range(3):
            x=s*(13-j*2);y=(30-j*4.6)*1.18-abs(x)*.489-5.81
            portholes('Tier_'+str(j),(x,y+5.67,6.4-j*6),10,7,rot(Z,-s*27))
        for j in range(3):beam('Hull',(s*18,17+j*2,10),(s*23,13+j*2,10),.76,P)
    gem('Hull',(0,0,-22),10,17,W)
    gem('Hull',(0,0,-30),4,10,L)
    bridge((0,5,9.54),22,3,False)
    core=joint('Core',(0,-8,30),turn=(0,0,135),travel=(0,0,2))
    gem(core,(0,-8,30),8.8,10.1,W)
    gem(core,(0,-8,30),7.2,11.7,L)
    ring('Hull',(0,-8,30),13.6,1.57,2.66,A,Y,28)
    ring('Hull',(0,-8,30),12,.56,1,L,Y,28)
    marker('FX_Core',(0,-8,30),core)
    for s in S:
        q=side(s)
        for j in range(3):
            c=V((s*(9+j*6),-11,8))
            o=joint('Crown_'+q+str(j),c,turn=(0,s*16,0))
            b=c+V((s*(8+3*j),0,22-j*3));end=b+V((-s*6,0,11))
            beam(o,c,b,4.7,P,5,.27)
            beam(o,b,end,3.41,A,4,.22)
            beam(o,c+V((0,2.58,0)),b+V((0,2.58,0)),.96,L)
            gem(o,end,2.14,4,A)
        for j in range(1+min(stage-1,2)):
            p=V((s*(39-j*4),2,6-7*j))
            o=joint('Satellite_'+q+str(j),p,turn=(0,0,-s*12),travel=(s*4,2*j,0))
            box(o,p,(18,26,4),P,.21,cut=.37,trim=.85)
            box(o,p+V((0,0,-2)),(17,24,1.04),A,.11,cut=.4)
            portholes(o,p+V((0,12.53,.4)),9,9)
            turret('Aux'+q+str(j),p+V((0,3,2)),3.26,parent=o)
        turret('Main'+q,(s*10,21,9.34),4,2)
        if stage>=4:launchpod(q,(s*20,11,10.1))
        if stage==5:
            if s>0:ring('Hull',(0,-8,30),16.5,.67,1.51,L,Y,24)
            tower('Hull',(s*18,-14,8),5,14,A)
    enginebank([-14,0,14],-25,4,6,14)

DESIGNS=[goliath,leviathan,hydra,tempest,aegis,hive,kraken,eclipse,chronos,ragnarok,archangel,abyss,oblivion,omega]
VIEWS={0:(.92,1.54,.59),1:(1.38,1.12,.83),2:(1.29,1.51,.73),3:(.52,1.31,.89),5:(.98,1.53,.19),6:(1.48,1.25,.37),7:(1.5,.9,.53),8:(1.41,1,.83),9:(1.41,1,.44),10:(.81,1.45,.59),11:(1.77,.5,.51),12:(1,1.45,.8),13:(.87,1.53,.49)}

def studio(sc,span,center,view=0):
    sc.world=bpy.data.worlds.new('Hangar')
    sc.world.use_nodes=True
    bg=next(n for n in sc.world.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs[0].default_value=(.028,.052,.103,1)
    sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
    sc.render.resolution_percentage=100;sc.render.resolution_x=800;sc.render.resolution_y=540
    sc.render.image_settings.file_format='PNG'
    sc.view_settings.view_transform='AgX'
    sc.view_settings.look='AgX - Medium High Contrast'
    for i,(v,c,pow) in enumerate([((.32,.67,1),(1,.88,.74),33),((1,-.45,.26),(.55,.71,1),22),((-.67,-.96,.65),(.76,.85,1),43),((-.45,.58,-.4),(.7,.75,1),10)]):
        data=bpy.data.lights.new('Studio_'+str(i),'AREA');data.energy=span**2*pow;data.shape='DISK';data.size=span*1.03;data.color=c
        obj=bpy.data.objects.new(data.name,data);sc.collection.objects.link(obj);obj.location=center+V(v)*span
        obj.rotation_euler=(-V(v)).to_track_quat('-Z','Y').to_euler()
    cd=bpy.data.cameras.new('Preview');cd.type='ORTHO';cd.clip_end=4000
    cam=bpy.data.objects.new('Preview',cd);sc.collection.objects.link(cam);sc.camera=cam
    return cam
def frame(cam,coords,d):
    rot=(-V(d)).to_track_quat('-Z','Y')
    v=[rot.inverted()@p for p in coords];lo,hi=[V([fn(a) for a in zip(*v)]) for fn in (min,max)]
    cam.location=rot@((hi+lo)*.5+V((0,0,900)))
    cam.rotation_euler=rot.to_euler()
    cam.data.ortho_scale=max((hi-lo).x,(hi-lo).y*800/540)*1.155
def obj(n,data,parent,pos):
    ob=bpy.data.objects.new(n,data);col.objects.link(ob)
    if parent:ob.parent=objects[parent]
    ob.location=pos;objects[n]=ob
    if data is None:ob.empty_display_size=scale*.54
    return ob
def mesh(n,groups):
    out=bmesh.new()
    for b,batch in groups:
        v=[];f=[];cs=[]
        for vs,fs,colors in batch:
            k=len(v);v.extend([V(x)-parts[n][0] for x in vs])
            f.extend([tuple(i+k for i in face) for face in fs]);cs.extend(colors)
        me=bpy.data.meshes.new('tool')
        me.from_pydata(v,[],f)
        for mat in palette:me.materials.append(mat)
        me.polygons.foreach_set('material_index',cs)
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.normal_update()
        if b>0 and lod==0:
            bmesh.ops.bevel(bm,geom=list(bm.edges),offset=b,segments=1,affect='EDGES',clamp_overlap=True)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
        bmesh.ops.dissolve_degenerate(bm,dist=.00001,edges=list(bm.edges))
        bm.to_mesh(me);bm.free();out.from_mesh(me);bpy.data.meshes.remove(me)
    bad=sum(not e.is_manifold for e in out.edges)
    assert not bad,(n,bad)
    out.normal_update()
    for f in out.faces:f.smooth=False

    me=bpy.data.meshes.new(n+'_Mesh')
    for mat in palette:me.materials.append(mat)
    out.to_mesh(me);out.free();me.update()
    return me
def build(idx,t,lv):
    global parts,marks,chunks,stage,lod,scale,palette,col,objects
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene;sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
    sc.frame_start=1;sc.frame_end=96
    stage=t;lod=lv;name=NAMES[idx];label='%02d_%s_%s'%(idx+1,name,'MK'+str(t) if t<5 else ('Overlord' if idx==0 else 'MK5'))
    folder=BASE/name;folder.mkdir(parents=True,exist_ok=True)
    parts={};marks={};chunks={};objects={};palette=[]
    col=bpy.data.collections.new('BOSS_'+label);sc.collection.children.link(col)
    for j,h in enumerate((COLORS[idx]+' 121726 68758B 19384A FFCA68').split()):
        ma=bpy.data.materials.new(name+'_'+['Paint','Ceramic','Accent','Emission','Recess','Steel','Glass','Window'][j])
        ma.use_nodes=True;node=next(x for x in ma.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
        rgb=tuple((int(h[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
        ma.diffuse_color=rgb
        node.inputs['Base Color'].default_value=rgb;node.inputs['Roughness'].default_value=.31
        node.inputs['Metallic'].default_value=.57 if j in [P,M,D] else .26
        if j in [L,H]:
            node.inputs['Emission Color'].default_value=rgb;node.inputs['Emission Strength'].default_value=3.8 if j==L else 2
        palette.append(ma)
    joint('Hull',(0,0,0),'Root',weak=False)
    DESIGNS[idx]()
    assert 'Core' in parts
    marker('Camera_Target',(0,0,0));marker('Forward',(0,30,0))
    meshes={n:mesh(n,[(b,ls) for (q,b),ls in chunks.items() if n==q]) for n in parts if any(k==n for k,b in chunks)}
    points=[v.co+parts[n][0] for n,me in meshes.items() for v in me.vertices]
    lo,hi=[V([fn(a) for a in zip(*points)]) for fn in (min,max)]
    metric=SIZE[idx]/max(hi-lo)
    if lv==0:scales[idx,t]=metric
    scale=scales[idx,t]
    points=[v*scale for v in points]
    center=(hi+lo)*.5*scale
    root=obj('Root',None,None,(0,0,0));root['Boss']=name;root['Stage']=stage
    parts['Root']=(V((0,0,0)),None,V((0,0,0)),V((0,0,0)))
    tri=0;meta={}
    for n,(pos,parent,turn,travel) in parts.items():
        if not parent:continue
        me=meshes.get(n); ob=obj(n,me,parent,(pos-parts[parent][0])*scale)
        if me:
            me.transform(Matrix.Scale(scale,4));tri+=len(me.loop_triangles)
            # Material slots shared by name, retain only the ones used by this joint.
            keys=sorted(set(f.material_index for f in me.polygons))
            ids=[keys.index(f.material_index) for f in me.polygons]
            me.materials.clear()
            for k in keys:me.materials.append(palette[k])
            me.polygons.foreach_set('material_index',ids)
            me.update()
        if turn.length or travel.length:
            for fr,f in [(1,0),(32,1),(64,1),(96,0)]:
                ob.location=(pos-parts[parent][0]+travel*f)*scale
                ob.rotation_euler=[radians(a)*f for a in turn]
                for prop in ['location','rotation_euler']:ob.keyframe_insert(data_path=prop,frame=fr)
        meta[n]=dict(parent=parent,rest=list(ob.location),turn=list(turn),shift=list(travel*scale))
        if me:
            bb=[V(c) for c in ob.bound_box]
            meta[n]['collider']=[list((bb[0]+bb[6])*.5),list(bb[6]-bb[0])]
    for n,(pos,parent) in marks.items():
        ob=obj(n,None,parent,(pos-parts[parent][0])*scale);ob.empty_display_type='SPHERE' if n.startswith('Weak') else 'ARROWS'
    sc.frame_set(1)
    if not lod:
        for fr,title in [(1,'Cruise'),(32,'Attack'),(64,'Hold'),(96,'Reset')]:sc.timeline_markers.new(title,frame=fr)
        cam=studio(sc,max(hi-lo)*scale,center)
        frame(cam,points,VIEWS.get(idx,(1.02,1.43,.67)))
        for area in bpy.context.screen.areas if bpy.context.screen else []:
            if area.type=='VIEW_3D':
                v=area.spaces.active;v.overlay.show_overlays=False;v.shading.color_type='MATERIAL';v.clip_end=5000
                v.region_3d.view_distance=cam.data.ortho_scale*.94;v.region_3d.view_location=center
                v.region_3d.view_rotation=cam.rotation_euler.to_quaternion();v.region_3d.view_perspective='ORTHO'
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=str(folder/(label+'.blend')),compress=True)
        if 'skip' not in opts:
            sc.render.filepath=str(folder/(label+'.png'));bpy.ops.render.render(write_still=True)
        stats[idx,t]=dict(label=label,name=name,stage=t,dimensions=list((hi-lo)*scale),parts=meta,markers={n:p for n,(v,p) in marks.items()},tris=[])
    stats[idx,t]['tris'].append(tri)
    if 'draft' not in opts:
        # Match the flight fleet's baked basis. The rest transforms are translation-only.
        conv=Matrix(((-1,0,0),(0,0,1),(0,1,0)))
        for ob in objects.values():
            ob.animation_data_clear();ob.location=conv@ob.location
            if ob.type=='MESH':ob.data.transform(conv.to_4x4());ob.data.update()
        bpy.ops.object.select_all(action='DESELECT')
        for ob in objects.values():ob.select_set(True)
        bpy.context.view_layer.objects.active=root;bpy.context.view_layer.update()
        path=folder/(label+'_LOD'+str(lod)+'.fbx')
        assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',use_space_transform=False,bake_anim=False,add_leaf_bones=False,use_triangles=True)
    (folder/(label+'.json')).write_text(json.dumps(stats[idx,t],indent=1))
    print('BUILT',label,lod,tri,len(parts),flush=True)

scales={};stats={}
if __name__=='__main__':
    assert bpy.app.background,'Launch in a separate Blender process'
    opts=sys.argv[sys.argv.index('--')+1:]
    for idx in range(len(DESIGNS)):
        if str(idx+1) in opts or 'all' in opts:
            for t in range(1,6):
                if any(a.startswith('t') for a in opts) and 't'+str(t) not in opts:continue
                for lv in range(1 if 'draft' in opts else 3):build(idx,t,lv)
