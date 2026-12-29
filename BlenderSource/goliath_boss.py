"""Goliath — boss dựng theo ảnh concept của Khánh Vy. Chạy nền, không đụng phiên Blender đang mở:
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/goliath_boss.py -- [draft] [nobake]
Dùng lại các hàm khối của motherships.py. +Y là mũi, +Z lên, đơn vị mét. Trong ảnh, bên phải là phía -X.
"""
from pathlib import Path
from math import sin,cos,pi,tau,radians
import sys,json,random,bpy,bmesh,numpy as np
from mathutils import Vector as V,Matrix
HERE=Path(__file__).resolve().parent;sys.path.insert(0,str(HERE))
import motherships as K
from motherships import box,poly,loft,disk,ring,roundpart,beam,joint,marker,rot,at,rect,side,X,Y,Z,S,I
OUT=HERE/'Motherships'/'GoliathBoss';LABEL='01_Goliath_Boss'
GAME=HERE.parent/'Assets'/'_Game'/'Models'/'Boss'
# chỉ số vật liệu: xám vừa, xám sáng, đỏ cam, đèn cam, khe tối, thép, kem, cửa sổ, đồng lõi, mặt boong, vạch sơn, tâm lõi
P,W,A,L,D,M,C,H,B,R,T,N,O=range(13)
PAL=['74777F','A2A5AE','E8492A','FF9A12','23252E','4A4C58','F6E3BE','FFB822','6A3420','5A5C68','F09A2C','FFDF4E','F2600C']
NAMES='Paint Light Red Glow Recess Steel Cream Window Copper Deck Line CoreHot Ember'.split()
GLOW={L:.8,H:.9,N:1,O:.55}
def q(v):return K.lod<=v   # chi tiết chỉ có từ mức LOD này trở lên
def pbox(o,c,s,mat,b=.12,**k):box(o,c,s,mat,b,**k)
def prism(o,pts,axis,a,b,c,bev=0,ctr=(0,0,0)):
    """Đùn đa giác 2D dọc trục: 'x' -> (y,z), 'y' -> (x,z), 'z' -> (x,y)."""
    f={'x':lambda p,t:(t,p[0],p[1]),'y':lambda p,t:(p[0],t,p[1]),'z':lambda p,t:(p[0],p[1],t)}[axis]
    loft(o,[[V(ctr)+V(f(p,t)) for p in pts] for t in (a,b)],c,bev)
def greeble(o,c,m,w,h,seed,n=6,mats=(M,D,P)):
    """Cụm hộp máy trên một mặt phẳng (m: x ngang, y dọc, z ra ngoài)."""
    if not q(1):return
    r=random.Random(seed)
    for i in range(n if q(0) else n//2):
        a,b=r.uniform(.12,.3)*w,r.uniform(.18,.42)*h
        x,y=r.uniform(-.5,.5)*(w-a),r.uniform(-.5,.5)*(h-b);d=r.uniform(.35,.95)
        box(o,at(c,m,(x,y,d*.4)),(a,b,d),r.choice(mats),.07,m)
        if i%3==0 and q(0):box(o,at(c,m,(x,y,d*.93)),(a*.5,.22,.12),L,0,m)
def out(s):return K.axes((0,s,0),(0,0,1),(s,0,0))   # mặt sườn nhìn ra ngoài
UPF=K.axes((-1,0,0),(0,0,1),(0,1,0))  # mặt nhìn về mũi

# ---------------------------------------------------------------- hai thân mũi
def bastion(s):
    o=joint('Bastion_'+side(s),(s*23,0,0));cx=s*23
    def pt(x,y,z):return (cx+s*x,y,z)   # x dương = phía ngoài
    # mỗi trạm: 12 điểm, mặt trên chia 3 dải để tách sọc đỏ và bảng chevron
    def sec(yt,yl,zt,zl,w,wt,yb=None,ws=None):
        ws=ws or wt*.62
        zs=zt-min(2.4,(zt-zl)*.28);ys=yt+(yl-yt)*(zt-zs)/(zt-zl)
        return [pt(-wt,yt,zt),pt(-ws,yt,zt),pt(ws,yt,zt),pt(wt,yt,zt),pt(w,ys,zs),pt(w,(ys+yl)/2,(zs+zl)/2),pt(w,yl,zl),
                pt(w-2.6,yl-.6,zl-2.6),pt(-w+2.6,yl-.6,zl-2.6),pt(-w,yl,zl),pt(-w,(ys+yl)/2,(zs+zl)/2),pt(-w,ys,zs)]
    st=[sec(50,50,1.7,-3.1,5.1,4.5),sec(41.4,41.4,4.0,-4.1,7.6,6.6),sec(29.5,33.5,8.3,-5.0,10.8,8.8),
        sec(26,34.6,8.5,-5.0,11,9.2),sec(25,28,8.5,-5.0,11,9.2),sec(-25,-15,8.5,-5.0,11,9.2),sec(-32,-22,8.5,-5,11,9.2),sec(-50,-47,8.3,-4,10.6,8.8),sec(-57,-51,7.2,-1,9.4,7.6)]
    # dải thứ i: 0..2 mặt trên, 3 vát ngoài, 4-5 sườn ngoài, 6-8 bụng, 9-10 sườn trong, 11 vát trong
    def col(j,i):
        if i<0:return D if j==0 else M
        if i in (6,7,8):return A if i==6 and j in (2,5) else M if j else D
        if j==0:return W
        if j==1:return R if i==1 else A
        if j==2:return W if i in (0,1,2) else A
        if j==3:return W
        if j==4:return W if i in (3,) else R if i in (0,1,2) else P
        if j==5:return P if i in (0,1,2) else A if i in (3,4,5) else P
        return P if i in (0,1,2) else M
    loft(o,st,col,.16)
    # khung đèn trước mũi
    f=50.02
    for x,z,a,b in [(0,1.0,9.2,.75),(0,-2.6,9.2,.9),(-4.25,-.8,.8,3.2),(4.25,-.8,.8,3.2)]:pbox(o,pt(x,f+.1,z),(a,.9,b),P,.12)
    pbox(o,pt(0,f,-.8),(7.7,.5,2.9),D,0)
    if q(1):
        for z,h in ((.35,.32),(-1.95,.32)):box(o,pt(0,f+.3,z),(6.7,.5,h),M,.05)
    box(o,pt(0,f+.32,-.75),(5.1,.42,.85),L,0)
    # cằm hai tầng
    def chin(rows,c,b=.2):loft(o,[[pt(x*a,y,z) for x,z in ((-w,zt),(w,zt),(w*.98,(zt+zb)/2),(w*.62,zb),(-w*.62,zb),(-w*.98,(zt+zb)/2))] for y,w,zt,zb in rows for a in (1,)],c,b)
    chin([(49.3,4.7,-3.2,-5.6),(44,6.6,-3.6,-7.2),(30,8.6,-4,-8.4),(-30,8.8,-4,-8.4),(-50,7.4,-2,-5)],M)
    chin([(46.6,3.7,-6,-10.2),(42,5.6,-6,-11.3),(26,7.2,-6.5,-11.8),(4,7,-6.5,-11.4),(-12,5.4,-6,-9.4)],lambda j,i:P if j==1 and i in (1,4) else D if j==0 else M)
    pbox(o,pt(0,46.6,-8.0),(4.9,.8,1.7),D,.1);box(o,pt(0,46.95,-7.95),(3.7,.5,.6),L,0)
    pbox(o,pt(0,48.6,-4.9),(2.4,1.6,1.3),D,.12)
    for y in (18,2,-16,-34):  # gân bụng
        prism(o,[(-9.2,-5.6),(9.2,-5.6),(7.4,-9.6),(5,-12.2 if y>0 else -9.6),(-5,-12.2 if y>0 else -9.6),(-7.4,-9.6)],'y',y-1.6,y+1.6,P if y==18 else M,.18,(cx,0,0))
    # chevron kem trên dốc mũi
    a=pt(0,41.4,4.0);b=pt(0,29.5,8.3)
    d=(V(a)-V(b)).normalized();n=V((d.x,-d.z,d.y));m=K.axes(V((1,0,0)),d,n)
    for t in (.33,.65):
        c=V(b)+(V(a)-V(b))*t+n*.07
        w=3.9 if t<.5 else 3.7
        for k in S:  # hai cánh chữ V, đỉnh chỉ về mũi
            poly(o,[(0,2.0),(k*w,-.3),(k*w,-2.1),(0,.2)] if k>0 else [(0,.2),(k*w,-2.1),(k*w,-.3),(0,2.0)],0,.16,C,0,m,c)
    m=out(s)
    # hốc máy sườn ngoài: khung sáng quanh khe tối, trong có hộp phát sáng
    xo=11
    prism(o,[(22,3.6),(-19,3.6),(-17,.6),(-6,.6),(-2,-2.8),(17,-2.8),(19,-1),(19,.8),(22,1.6)],'x',cx+s*(xo-.4),cx+s*(xo+.1),D,0)
    fr=[(22,3.6),(-19,3.6),(-17,.6),(-6,.6),(-2,-2.8),(17,-2.8),(19,-1),(19,.8),(22,1.6)]
    for i in range(len(fr)):
        p,r=fr[i],fr[(i+1)%len(fr)]
        beam(o,pt(xo+.22,*p),pt(xo+.22,*r),.7,W,1.15,.1)
    for y,z,w,h,c in [(12,.3,3.4,4.0,M),(2.4,.8,5.0,4.4,P),(-11.5,2.1,4,1.9,M),(17.6,.3,2.6,3,M),(-4.6,2.0,3,2.4,D),(7.5,2.3,3,1.4,M)]:
        pbox(o,pt(xo+.45,y,z),(1.5,w,h),c,.16)
    box(o,pt(xo+1.22,2.4,.8),(.2,3.7,3.2),D,0)
    for z in (-.1,.8,1.7):box(o,pt(xo+1.3,2.4,z),(.24,2.9,.42),L,0)
    box(o,pt(xo+1.22,11.3,.3),(.2,.5,2.3),L,0);box(o,pt(xo+1.22,-11.5,2.1),(.2,2,.6),D,0)
    pbox(o,pt(xo+.3,20.5,-3.6),(1.3,3.2,3),M,.16);box(o,pt(xo+.98,20.3,-3.6),(.2,1.3,1.5),D,0)
    # sườn đuôi nhiều hộp máy
    for y,z,w,h in [(-35,3.8,4.2,4.4),(-41,1.6,3.2,5.4),(-46.4,3.4,4,3.4),(-37,-1.7,3.4,3),(-30.8,-1.8,2.4,3.4),(-50.6,3.8,2.6,5.4)]:
        pbox(o,pt(10.95,y,z),(1.6,w,h),M,.18)
        if q(1):box(o,pt(11.8,y,z),(.24,w*.55,h*.6),P,.05)
    if q(1):
        box(o,pt(11.96,-46.4,3.9),(.16,1.5,.4),L,0)
        for y in (-34,-28,-12,-3):box(o,pt(9.3,y,-6.3),(1.6,4.4,2),D,.12)
    # sườn trong
    for y in (22,8,-6):pbox(o,pt(-11,y,-.4),(1.4,9.6,6),M,.18)
    greeble(o,pt(-10.4,33,-2),out(-s),7,5,3)
    # viền boong
    for y,l in ((12,20),(-9,20)):pbox(o,pt(9.35,y,8.75),(1.5,l,.7),W,.1)
    if q(1):
        for y in (-3,-8,-14,-17):pbox(o,pt(8.2,y,8.95),(.9,1.6,.7),M,.1)
    for y in (22.6,):  # nẹp chéo trước ụ pháo
        for k in S:pbox(o,pt(k*7.8,y,8.9),(2.6,7,1.3),M,.2,trim=.8)
    # khối đuôi
    pbox(o,pt(5.6,-44,9.6),(7.4,16,3.4),P,.25,trim=.88);pbox(o,pt(6.4,-37,11.2),(4.8,5,2),M,.2,trim=.85)
    pbox(o,pt(-3.6,-48,9.2),(8,12,2.6),M,.25,trim=.88)
    greeble(o,pt(5.6,-46,11.3),I,6.4,11,7,7)
    turret('Main'+side(s),pt(0,11,8.4),o,s)
    hangar('Deck'+side(s),pt(2.6,-20,8.5),o,s)
    return o

def turret(n,c,parent,s):
    x,y,z=c;o=parent
    # bệ tròn cố định 12 múi
    roundpart(o,(x,y,z),[(-.5,10.4),(.2,10.4),(.75,9.7)],M,Z,24)
    roundpart(o,(x,y,z+1.3),[(-.9,8.6),(.5,8.6),(1.1,7.6)],P,Z,24)
    for i in range(12):
        a=i*tau/12;m=Matrix.Rotation(a,3,'Z')
        pbox(o,at((x,y,z+1.15),m,(0,8.7,0)),(3.0,1.9,2.0),P if i%3 else M,.2,m=m,trim=.86)
        if q(1):box(o,at((x,y,z+.95),m,(0,9.66,0)),(1.3,.2,.42),L if i%3==1 else D,0,m)
    h=joint('Turret_'+n,(x,y,z+2.4),parent,(0,0,s*-24))
    zz=z+2.4
    disk(h,(x,y,zz+.15),6.2,1.2,D,Z,22);disk(h,(x,y,zz+1.1),6.7,.9,M,Z,22)
    for i in range(12):
        a=i*tau/12+.3;m=Matrix.Rotation(a,3,'Z')
        if q(1):box(h,at((x,y,zz+.15),m,(0,6.15,0)),(1.7,.25,.32),L if i%3 else D,0,m)
    zz+=1.5
    # thân: khối xám, hai má đỏ vát, nắp sáng
    prism(h,[(-3.3,6.0),(3.3,6.0),(5.2,2.6),(5.2,-3.6),(3.4,-6.4),(-3.4,-6.4),(-5.2,-3.6),(-5.2,2.6)],'z',zz,zz+1.8,M,.25,(x,y,0))
    for k in S:
        X0=x+k*2.7;X1=x+k*6.0
        loft(h,[[(X0,y+5.4,zz+.3),(X0,y+2.4,zz+4.6),(X0,y-3.6,zz+4.9),(X0,y-5.8,zz+3.2),(X0,y-5.6,zz+.4)],
                [(x+k*4.9,y+5.0,zz+.3),(x+k*4.8,y+2.4,zz+4.4),(x+k*4.8,y-3.4,zz+4.7),(x+k*4.8,y-5.4,zz+3.1),(x+k*4.9,y-5.2,zz+.4)],
                [(X1,y+3.4,zz+.3),(X1,y+1.7,zz+2.9),(X1,y-2.8,zz+3.2),(X1,y-4.4,zz+2.4),(X1,y-4.2,zz+.4)]],A,.14)
        pbox(h,(x+k*5.9,y-3.4,zz+1.2),(1.9,4.6,2.0),P,.25)
        if q(1):box(h,(x+k*6.9,y-3.4,zz+1.3),(.2,1.2,.9),D,0)
    pbox(h,(x,y-1.2,zz+3.0),(5.2,9.6,3.6),P,.25,trim=.9);pbox(h,(x,y+.8,zz+4.9),(4.6,5.4,.8),W,.18,trim=.88)
    pbox(h,(x+s*.6,y-3.7,zz+5.4),(4.4,3.0,1.5),M,.22,trim=.85)
    if q(1):box(h,(x+s*.6,y-2.15,zz+5.5),(2.0,.2,.5),L,0)
    pz=zz+2.2;g=joint('Barrels_'+n,(x,y+3.2,pz),h,(9,0,0),weak=False)
    disk(g,(x,y+3.2,pz),1.55,7.2,D,X,12)
    for j in (0,1):
        a=x+(j-.5)*3.3
        def bar(y0,y1,w,hh,c,b=.16):box(g,(a,y+(y0+y1)/2,pz),(w,hh,y1-y0),c,b,K.basis(Y),cut=.24)
        bar(3.2,7,2.5,2.9,M,.2);bar(6.6,17,2.05,2.3,P,.18);bar(16.6,19.4,2.45,2.85,M,.2)
        bar(19.3,19.5,1.75,2.1,D,0);box(g,(a,y+19.52,pz),(.72,.2,1.35),L,0)
        if q(1):
            for k in S:box(g,(a+k*1.04,y+11.4,pz+.25),(.14,7.4,.4),D,0)
            box(g,(a,y+7.2,pz+1.4),(.9,.8,.4),L,0)
        marker(f'Muzzle_{n}_{j}',(a,y+20,pz),g)

def hangar(n,c,parent,s):
    x,y,z=c;o=joint('Hangar_'+n,(x,y,z+3),parent)
    w,h,dep=5.7,5.5,17  # nửa rộng, cao, sâu
    arch=[(-w,0),(-w,h-1.7),(-w+1.7,h),(w-1.7,h),(w,h-1.7),(w,0)]
    big=[(-w-1.7,0),(-w-1.7,h-.7),(-w+1.0,h+1.9),(w-1.0,h+1.9),(w+1.7,h-.7),(w+1.7,0)]
    def shell(y0,y1,outer,inner,c0,bev):
        lo=[[(x+a,yy,z+b) for a,b in pr] for yy,pr in ((y0,outer),(y1,outer),(y1,inner),(y0,inner))]
        k=len(outer);F=[];cs=[];vs=[V(p) for r in lo for p in r]
        for j in range(4):
            for i in range(k-1):
                l=(j+1)%4;F.append((j*k+i,j*k+i+1,l*k+i+1,l*k+i));cs.append(c0 if j!=2 else D)
        F+= [(0,k,2*k,3*k),(k-1,2*k-1,3*k-1,4*k-1)];cs+=[M,M]
        K.raw(o,vs,F,cs,bev)
    shell(y-dep,y,big,arch,P,.18)
    lip=[(a*1.06,b*1.04) for a,b in big]
    shell(y-.4,y+1.3,lip,arch,W,.16)
    prism(o,[(a*.99,b*.99) for a,b in arch],'y',y-dep+.3,y-dep+1,D,0,(x,0,z))
    box(o,(x,y-dep/2+2,z+.08),(w*2,dep+3,.2),R,0)
    for k,ww in ((-.62,.26),(.05,.2),(.66,.26)):box(o,(x+k*w,y-dep/2+6,z+.2),(ww,dep+11,.12),T,0)
    if q(1):
        for j in (-1,0,1):box(o,(x+j*2.9,y-.6,z+h-.25),(1.6,.5,.34),H,0);box(o,(x+j*2.9,y-8,z+h-.25),(1.6,.5,.34),H,0)
        for k in S:
            for j in range(3):box(o,(x+k*(w-.15),y-3-j*4.6,z+2),(.4,.5,3.8),M,0)
    # hai khối bên và mái
    xo=x+s*(w+2.6)
    pbox(o,(xo,y-5,z+2.8),(3.6,9.4,5.6),P,.3,trim=.74);pbox(o,(xo+s*.2,y+.3,z+1.1),(3.2,3.4,2.2),M,.25)
    if q(1):box(o,(xo,y-.18,z+4.0),(1.6,.5,1.7),D,.05)
    xi=x-s*(w+3.1)
    pbox(o,(xi,y-4,z+2.6),(3.6,8,5.2),M,.3,trim=.84)
    if q(1):box(o,(xi,y+.05,z+3),(1.8,.4,1.8),D,.05);box(o,(xi+.3,y+.26,z+3.1),(.6,.16,.8),L,0)
    for yy,l,ww in ((y-5,6,8),(y-13,5,5)):pbox(o,(x,yy,z+h+2.1),(ww,l,1.0),M,.2,trim=.88)
    pbox(o,(x-s*3.4,y-9,z+h+2.7),(3,3,2.2),P,.25,trim=.8)
    if s>0:  # cột anten bên trái ảnh
        box(o,(x+3.6,y-4,z+h+2.6),(1.6,1.6,1.6),M,.12);disk(o,(x+3.6,y-4,z+h+4.8),.42,3.2,P,Z,8);disk(o,(x+3.6,y-4,z+h+7),.16,2.4,M,Z,6)
    marker('Launch_'+n,(x,y+3,z+2.6),o)

# ---------------------------------------------------------------- thân giữa
def center():
    o='Hull'
    loft(o,[[(x*w,y,z) for x,z in ((-1,zt),(1,zt),(1,-3),(.7,zb),(-.7,zb),(-1,-3))] for y,w,zt,zb in
        [(29,14,7.6,-8),(20,14,8.2,-9),(-48,14,8.2,-9),(-60,15,5,-8),(-76,17,1.5,-5),(-93,15,.6,-3)]],lambda j,i:W if i==0 and j<2 else P if i==0 else M,.3)
    pbox(o,(0,0,8.2),(27,56,.7),W,.1)
    # đường băng giữa và vạch cam
    box(o,(0,9,8.62),(16,34,.16),R,0)
    for xx in (-7.6,7.6):box(o,(xx,9,8.74),(.34,34,.1),T,0)
    for j in range(5):box(o,(0,-4.6+j*6.8,8.74),(.3,4,.1),T,0)
    for yy in (26,-8):box(o,(0,yy,8.74),(15.4,.3,.1),T,0)
    for xx,yy,l in ((-10.6,2,18),(10.6,2,18)):box(o,(xx,yy,8.62),(.3,l,.12),T,0)
    if q(1):
        box(o,(3.2,27.6,8.72),(5,1.2,.14),T,0);box(o,(-2,28.2,8.7),(3,.8,.14),T,0)
    # khung bát giác quanh lõi
    y0=29
    oct=lambda a,b,c:[(-a,-b+c),(-a,b-c),(-a+c,b),(a-c,b),(a,b-c),(a,-b+c),(a-c,-b),(-a+c,-b)]
    outer,inner=oct(13.2,9.2,4),oct(9.9,7.6,3.4)
    vs=[V((a,yy,b-.4)) for yy,pr in ((y0-4,outer),(y0+3,outer),(y0+3,inner),(y0-4,inner)) for a,b in pr]
    F=[(j*8+i,j*8+(i+1)%8,(j+1)%4*8+(i+1)%8,(j+1)%4*8+i) for j in range(4) for i in range(8)]
    K.raw(o,vs,F,[P if j<2 else D for j in range(4) for i in range(8)],.3)
    prism(o,oct(10.4,8,3.5),'y',y0-3.6,y0-2.6,D,0,(0,0,-.4))
    for k in S:
        for z,h in ((0,5.2),(5.6,2.6),(-6,2.6)):pbox(o,(k*11.6,y0+3.1,z-.4),(2.4,1.4,h),M,.2)
        greeble(o,(k*8,y0-2.4,-6),UPF,4,3,11);greeble(o,(k*8,y0-2.4,5.4),UPF,4,3,12)
        # vai giáp trên khung + khối hộp ở mép boong
        pbox(o,(k*9.6,31,8.1),(7.4,7,2.0),P,.3,trim=.86)
        pbox(o,(k*9.8,26.6,9.7),(4.4,4.2,2.6),M,.25,trim=.86);pbox(o,(k*9.8,28.8,9.4),(2.5,.7,1.7),D,.08)
        for kk in S:pbox(o,(k*9.8+kk*1.9,27.6,9.8),(.8,4.4,3.0),P,.14,trim=.9)
        pbox(o,(k*13.8,25.5,8.9),(3,3.4,1.5),M,.2)
        beam(o,(k*13,27,-4),(k*13,33,-4),2.6,M,5,.2)
        pbox(o,(k*10.6,32,-8.4),(9,12,3.4),M,.3,trim=.9);greeble(o,(k*10.6,38,-8.2),UPF,7,2.6,31,5)
    # mái che lõi
    loft(o,[[(a,34.6,6.7),(-a,34.6,6.7),(-a,34.6,7.6),(-a*.82,33.4,9.4),(a*.82,33.4,9.4),(a,34.6,7.6)] if 0 else
            [(xx*k,yy,zz) for xx,yy,zz in ((1,35.6,6.8),(1,35.4,7.7),(.84,32.4,9.9),(.84,25,10.2),(1,25,7),(1,30,6.6))] for k,a in ((-5.9,0),(5.9,0))],W,.2)
    box(o,(0,35.5,6.75),(9.4,.5,.36),L,0);pbox(o,(0,29.6,10.25),(5,2.6,.5),D,.06)
    pbox(o,(0,26,10.2),(8,1.8,1),T,.05)
    # sống bụng
    def keel(rows,c):loft(o,[[(k*w,y,z) for k,z in ((-1,zt),(1,zt),(1,(zt*2+zb)/3),(.55,zb),(-.55,zb),(-1,(zt*2+zb)/3))] for y,w,zt,zb in rows],c,.25)
    keel([(34.6,6.0,-8.0,-14.4),(29,7.2,-8,-17.2),(12,7.2,-8,-17),(-20,8,-8,-14),(-46,8,-8,-11)],lambda j,i:P if j==0 and i!=-1 else M)
    keel([(29.6,4.2,-16,-19.6),(24,5,-15,-21.4),(6,5,-15,-20.6),(-8,4,-13,-16)],lambda j,i:A if i in (3,2) and j in (0,1) else M)
    pbox(o,(0,34.8,-9.9),(6.4,1.4,3.4),M,.2)
    for xx,zz,a,b in ((0,-10.9,4.4,.62),(-2.0,-10.0,.6,1.8),(2.0,-10.0,.6,1.8)):box(o,(xx,35.6,zz),(a,.3,b),L,0)
    for j in range(4):pbox(o,(0,-8-j*11,-10.2),(19,7,3.4),M,.3)
    # cụm đuôi đỡ động cơ
    pbox(o,(0,-62,4),(30,26,7),P,.4,trim=.86);pbox(o,(0,-52,9.2),(24,14,3),M,.3,trim=.86)
    for k in S:pbox(o,(k*19,-60,-1),(8,22,8),M,.35,trim=.9)
    if q(1):
        for k in S:
            for j in range(4):box(o,(k*23.1,-53-j*4.4,-1),(.4,2.8,4.4),P,.1)
        for j in range(5):box(o,(-10+j*5,-93.1,-1.2),(3,.8,1.7),L if j%2 else D,.05)
    pbox(o,(0,-87,2.6),(38,10,5.4),M,.4,trim=.9);pbox(o,(0,-79,2),(30,10,4.6),P,.35,trim=.9)
    for k in S:beam(o,(k*16,-62,1),(k*18,-86,2),5,M,4,.3)
    # lõi
    c=joint('Core',(0,31.5,0));cy=33.0
    ring(c,(0,cy-1.5,-.2),6.9,1.3,4,M,Y,24);ring(c,(0,cy-1.2,-.2),5.8,.8,3.6,B,Y,24)
    ring(c,(0,cy-1.4,-.2),5.05,.35,3.2,O,Y,24);ring(c,(0,cy-1.2,-.2),4.75,.85,3.0,B,Y,24)
    ring(c,(0,cy-1.6,-.2),3.95,.5,3.2,L,Y,24);ring(c,(0,cy-1.7,-.2),3.5,.7,3.0,O,Y,24)
    roundpart(c,(0,cy-1.4,-.2),[(-1,2.9),(.1,2.9),(.45,2.2),(.8,1.75),(1.0,.9)],lambda j,i:N if j>=2 else L if j==1 else O,Y,24)
    if q(1):
        for i in range(12):
            m=Matrix.Rotation(i*tau/12,3,'Y');box(c,at((0,cy+.35,-.2),m,(0,0,5.9)),(1.5,1.2,1.0),B if i%3 else M,.1,m)
            if i%3==0:box(c,at((0,cy+1.0,-.2),m,(0,0,5.9)),(.9,.2,.3),L,0,m)
    marker('FX_Core',(0,cy+1.5,0),c)
    for k in S:  # hai mảnh giáp ôm lõi, trượt ra khi bắn
        sh=joint('Shutter_'+side(k),(k*7,34.6,0),travel=(k*3,.4,0))
        pr=[(2.9,7.1),(4.3,7.1),(9.3,3.2),(9.3,-3.2),(4.3,-7.1),(2.9,-7.1),(2.9,-4.3),(4.9,-1.7),(4.9,1.7),(2.9,4.3)]
        prism(sh,[(k*a,b-.1) for a,b in pr],'y',33.4,35.9,P,.2)
        for a,b in zip(pr[5:]+pr[:1],pr[6:]+pr[:1]):
            if a!=b:beam(sh,(k*(a[0]-.05),34.5,a[1]-.1),(k*(b[0]-.05),34.5,b[1]-.1),.34,T,1.9)
        pbox(sh,(k*5.9,35.95,-.1),(1.9,.4,1.7),M,.08)
        pbox(sh,(k*9.6,33.2,-.1),(1.8,2.4,4),M,.2)

def bridge():
    o=joint('Bridge',(0,-22,14));y=-23
    def slab(z0,z1,w0,d0,w1,d1,c,yy=y,b=.22,cut=.3,x=0):
        loft(o,[[(x+a,yy+d,z) for a,d in rect(w,dd,cut)] for z,w,dd in ((z0,w0/2,d0/2),(z1,w1/2,d1/2))],c,b)
    # đế: hai chân chống dốc và cửa giữa
    slab(8.3,14.6,26,22,20,18,P);slab(8.3,12.6,33,15,29,13,M,y-4)
    for k in S:
        prism(o,[(-9.4,8.4),(-13.6,8.4),(-16,14.6),(-12.6,14.6)] if 0 else [(-7.4,8.4),(-15,8.4),(-16,15.2),(-12.6,15.2)],'x',k*3.3,k*8.4,P,.25)
        pbox(o,(k*11.2,-17,12),(4.6,7,7),P,.3,trim=.7);
        if q(1):pbox(o,(k*11.2,-13.95,12.8),(1.4,.8,2.4),D,.06)
        pbox(o,(k*15.4,-25,12.4),(5,9,5),M,.3,trim=.84)
        greeble(o,(k*17.8,-26,12),out(k),8,4,21)
    prism(o,[(-9.6,12),(-15,12),(-15,15.4),(-12.2,15.4)],'x',-3.5,3.5,P,.2);pbox(o,(0,-12,10),(6.6,1.6,3.4),M,.12)
    for j in (-1,0,1):box(o,(j*2,-11.1,9.8),(1.6,.24,2.8),D,.04)
    def windows(z,w,d,yy,n,wm=.62,sidew=True,h=.85):
        slab(z-.75,z+.75,w,d,w,d,D,yy,0)
        if not q(1):
            box(o,(0,yy+d/2+.05,z),(w*wm,.2,h*.8),H,0);return
        for i in range(n):
            box(o,((i-(n-1)/2)*w*wm/n,yy+d/2+.05,z),(w*wm/n*.68,.22,h),H,0)
        if sidew:
            for k in S:
                for i in range(4):box(o,(k*(w/2+.05),yy+(i-1.5)*d*.14,z),(.22,d*.09,h),H,0)
    # tầng 1
    windows(17.2,14,13,y+2.6,9);slab(17.9,20,15.6,14.6,13,12.4,P,y+2.6);slab(14.3,16.5,17,17,15,14.2,P,y+2.6)
    slab(14.2,19.4,22,16,17,13,P,y-2.6)
    # tầng 2: cánh rộng hai bên có vệt đỏ
    windows(21.2,13.4,11.4,y+1.4,7);slab(19.6,20.5,14.6,12.4,14.4,12.2,P,y+1.4);slab(21.9,23.3,15.2,13,11.6,10,W,y+1.4)
    for k in S:
        slab(19.3,20.2,8.4,10,8,9.6,P,y-.6,x=k*9.0);slab(20.2,21.5,6.6,8.6,6.6,8.6,D,y-.6,0,x=k*9.0);slab(21.5,22.9,9.6,10.8,7,8.4,P,y-.6,x=k*9.0)
        loft(o,[[(k*9-1.5,y-.6+4.3+t*1.1,22.95-t*1.4),(k*9+1.5,y-.6+4.3+t*1.1,22.95-t*1.4),(k*9+1.5,y-.6+4.45+t*1.1,23.1-t*1.4),(k*9-1.5,y-.6+4.45+t*1.1,23.1-t*1.4)] for t in (0,1.02)],A,0)
        pbox(o,(k*9,y+3.9,19.8),(3.4,1.6,1.1),A,.06)
        for i in (-1,1):box(o,(k*9+i*1.9,y+3.75,20.85),(.8,.2,.7),L,0)
        # chụp radar cầu
        pbox(o,(k*8.6,y-1,23.3),(3,3,1.2),M,.15);disk(o,(k*8.6,y-1,24.1),.7,.9,D,Z,10)
        K.orb(o,(k*8.6,y-1,25.4),1.4,W)
    # tầng 3 và lan can
    slab(22.6,23.4,10.6,9.4,10.4,9.2,P,y+.6);windows(24.1,9.4,8.2,y+.6,7,.72);slab(24.8,26.2,11.2,9.8,9,7.8,P,y+.6)
    if q(0):
        for a,b in ((9,0),(0,7.6)):
            for k in S:
                if a:box(o,(0,y+.6+k*3.8,27.2),(a,.12,.12),M,0)
                else:box(o,(k*4.4,y+.6,27.2),(.12,b,.12),M,0)
        for i in range(5):
            for k in S:box(o,((i-2)*2.2,y+.6+k*3.8,26.7),(.12,.12,1.1),M,0)
    slab(26.2,27.8,4.8,4.8,2.8,2.8,M,y+.6);slab(27.8,28.25,7.4,5.4,7.4,5.4,P,y+.6,.08);slab(28.2,29.2,2.4,2.4,1.8,1.8,D,y+.6)
    for k,h in ((-1,2.6),(1,2)):disk(o,(k*5,y+3,26.4+h/2),.1,h,M,Z,6)
    # cột anten cao bên phải ảnh
    for r,z0,z1 in ((1.0,18,23.4),(.5,23.4,25.8),(.32,25.8,27.8),(.15,27.8,30.4)):disk(o,(-11.6,y-3.6,(z0+z1)/2),r,z1-z0,M if r!=.34 else P,Z,8)
    r=joint('Radar',(0,y+.6,29.2),o,(0,0,137));yy=y+.6
    disk(r,(0,yy,29.3),.9,.9,M,Z,10);box(r,(0,yy,31.4),(9.4,1.0,3.9),M,.18)
    box(r,(0,yy+.5,31.4),(8.8,.24,3.3),D,0);box(r,(0,yy-.5,31.4),(8.8,.24,3.3),D,0)
    if q(1):
        for f in S:
            for i in range(7):box(r,((i-3)*1.42,yy+f*.66,31.4),(.16,.2,3.3),P,0)
            for i in range(4):box(r,(0,yy+f*.66,30.2+i*.8),(8.8,.2,.14),P,0)
    disk(r,(0,yy,34),.13,1.6,M,Z,6)

def engine(i,x):
    y0,z=-80,10;o=joint('Engine_'+str(i),(x,y0-7,z));n=12;c=(x,y0,z)
    r=7.3;turn=Matrix.Rotation(pi/12,3,'Y')@K.basis((0,-1,0))
    def rp(p,rs,m,inner=False):roundpart(p,c,rs,m,Y,n if q(1) else 16,inner,1,turn)
    # vỏ 12 cạnh: vành sáng trước, đai đỏ, khoang sau tối. Trục +h chạy về đuôi.
    rp(o,[(0,r*.80),(1.1,r*.97),(5,r),(8.6,r),(9,r*.96),(9.4,r),(14.2,r*.97),(16.6,r*.78),(16.6,r*.5),(3.2,r*.5),(3.2,r*.66),(1.0,r*.70)],
       lambda j,i:[W,W,A,M,M,M,M,D,D,D,D,M][j],True)
    roundpart(o,c,[(.6,r*.70),(.6,r*.60),(3.4,r*.50),(3.4,r*.70)],M,Y,20,True,1,turn)
    roundpart(o,c,[(1.8,r*.56),(1.8,r*.47),(4.2,r*.47),(4.2,r*.56)],B,Y,20,True,1,turn)
    roundpart(o,c,[(2.2,1.7),(2.5,2.3),(3.0,2.9),(3.3,3.5),(4.4,3.5)],lambda j,i:[N,L,O,O][j] if i>=0 else N if j==0 else O,Y,20,False,1,turn)
    disk(o,(x,y0-14.6,z),r*.52,1.2,O,Y,20);disk(o,(x,y0-15.2,z),r*.40,.5,L,Y,18);disk(o,(x,y0-15.45,z),r*.24,.4,N,Y,16)
    ring(o,(x,y0-16.4,z),r*.66,r*.12,1.2,M,Y,20)
    pbox(o,(x,y0-6.2,z+r*.98),(3.4,6.4,.9),M,.16);pbox(o,(x,y0-6.2,z+r*1.08),(2.2,4.6,.6),P,.1)
    pbox(o,(x,y0-7,z-r*.98),(6,9,3.4),M,.3)
    marker('Exhaust_'+str(i),(x,y0-17.4,z),o)

def pod(n,x,y,z):
    s=1 if x>0 else -1;o=joint('Lift_'+n,(x,y,z+5))
    # cổ treo: trụ tròn, vòng đèn, tay đỡ
    disk(o,(x,y,z+7.9),3.6,4.2,D,Z,12);disk(o,(x,y,z+6.6),4.6,1.6,M,Z,12)
    if q(1):
        for i in range(8):
            m=Matrix.Rotation(i*tau/8,3,'Z');box(o,at((x,y,z+6.7),m,(0,4.45,0)),(1.7,.5,.6),L if i%2 else D,.04,m)
    for k in S:pbox(o,(x+k*4.2,y-1.5,z+7.6),(2.4,3.6,4.4),P,.3,trim=.72)
    pbox(o,(x,y-3.6,z+9),(5,3,5),M,.3)
    def oc(w,d,zz,f=.3):return [(x+a,y+b,zz) for a,b in rect(w,d,f)]
    loft(o,[oc(4.51,4.51,z+5.2),oc(5.52,5.52,z+3.7),oc(5.61,5.61,z-.9),oc(5.24,5.24,z-2.7),oc(4.88,4.88,z-2.9),oc(3.13,3.13,z-7.4)],lambda j,i:[W,W,A,M,M][j] if i>=0 else M,.16)
    if q(1):
        for m in (UPF,out(s)):
            nrm=m@V(Z);c=V((x,y,z-4.9))+nrm*4.1
            tilt=m@rot(X,24)
            box(o,c,(3.6,3.4,.5),D,.08,tilt);box(o,c+nrm*.3+V((0,0,.4)),(2.2,.62,.3),L,0,tilt)
    # chevron nhỏ mặt ngoài
    m=out(s)
    for dz in (0,-1.9):
        c=V((x+s*5.66,y,z+2.2+dz))
        for k in S:
            p=[(0,-1.7),(k*2.1,.4),(k*2.1,1.5),(0,-.6)];poly(o,p if k>0 else p[::-1],0,.14,C,0,m,c)
    marker('FX_Lift_'+n,(x,y,z-7.8),o)

def ship():
    joint('Hull',(0,0,0),'Root',weak=False)
    center()
    for s in S:bastion(s)
    bridge()
    for i,x in enumerate((-14.5,0,14.5)):engine(i,x)
    for s in S:
        q_=side(s)
        pod(q_+'0',s*11.8,36,-15.8);pod(q_+'1',s*28.5,2,-14.6);pod(q_+'2',s*28.5,-42,-10.4)
    marker('Camera_Target',(0,-10,6));marker('Forward',(0,60,0))

# ---------------------------------------------------------------- vật liệu, nướng texture
def mesh(n,groups):
    """Như motherships.mesh nhưng cạnh vát giữ màu của mặt kề (material=-1), kèm pháp tuyến mượt cho shader viền."""
    out_=bmesh.new()
    for b,batch in groups:
        v=[];f=[];cs=[]
        for vs,fs,cl in batch:
            k=len(v);v+=[V(x)-K.parts[n][0] for x in vs];f+=[tuple(i+k for i in q_) for q_ in fs];cs+=cl
        me=bpy.data.meshes.new('t');me.from_pydata(v,[],f)
        for m in K.palette:me.materials.append(m)
        me.polygons.foreach_set('material_index',cs);bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.normal_update()
        if b>0 and K.lod==0:bmesh.ops.bevel(bm,geom=[e for e in bm.edges if e.calc_face_angle(0)>.12],offset=b,segments=1,affect='EDGES',clamp_overlap=True,material=-1)
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
        bmesh.ops.dissolve_degenerate(bm,dist=.00001,edges=bm.edges[:]);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bm.to_mesh(me);bm.free();out_.from_mesh(me);bpy.data.meshes.remove(me)
    bad=sum(not e.is_manifold for e in out_.edges);assert not bad,(n,bad)
    for f in out_.faces:f.smooth=False
    out_.normal_update();cl=out_.loops.layers.float_color.new('Smooth')
    for v in out_.verts:
        for l in v.link_loops:l[cl]=(v.normal.x*.5+.5,v.normal.z*.5+.5,v.normal.y*.5+.5,1)   # hệ trục Unity
    me=bpy.data.meshes.new(n+'_Mesh')
    for m in K.palette:me.materials.append(m)
    out_.to_mesh(me);out_.free();me.update();return me
def lin(h):return tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))
def panels(path,size=2048,span=48.):
    """Họa tiết tấm giáp lát được: đường ghép so le, đinh tán, độ đậm mỗi tấm khác nhau."""
    r=random.Random(5);tone=np.ones((size,size),np.float32);line=np.zeros((size,size),np.float32);k=size/span
    def hl(x0,x1,y,w=3.4):line[int(y):int(y+w)+1,int(x0):int(x1)]=1
    def vl(y0,y1,x,w=3.4):line[int(y0):int(y1),int(x):int(x+w)+1]=1
    def cut(x0,y0,x1,y1,d):
        w,h=x1-x0,y1-y0
        if d==0 or max(w,h)<6.5*k or (d<3 and r.random()<.16):
            tone[int(y0):int(y1),int(x0):int(x1)]=r.uniform(.93,1.05)
            if min(w,h)>3*k and r.random()<.5:  # khấc nhỏ kiểu ghép giáp
                a,b=r.uniform(x0+k,x1-2*k),r.uniform(.7,1.4)*k
                vl(y0,y0+b,a);hl(a,a+b*1.2,y0+b);vl(y0,y0+b,a+b*1.2)
            for dx in (.35,-.35):
                if r.random()<.3:
                    px,py=(x0 if dx>0 else x1)+dx*k,y0+.4*k;line[int(py)-4:int(py)+4,int(px)-4:int(px)+4]=.8
            return
        t=r.uniform(.33,.67)
        if w>h*r.uniform(.8,1.3):
            m=x0+w*t;j=y0+h*r.uniform(.3,.7);o=r.choice((-1,1))*k*.7 if r.random()<.45 else 0
            vl(y0,j,m);vl(j,y1,m+o);hl(min(m,m+o),max(m,m+o)+2,j)
            cut(x0,y0,m,y1,d-1);cut(m,y0,x1,y1,d-1)
        else:
            m=y0+h*t;hl(x0,x1,m);cut(x0,y0,x1,m,d-1);cut(x0,m,x1,y1,d-1)
    hl(0,size,0);vl(0,size,0);cut(0,0,size,size,6)
    im=bpy.data.images.new('Panels',size,size,float_buffer=False,is_data=True)
    a=np.ones((size,size,4),np.float32);a[...,0]=1-line;a[...,1]=tone*.8;a[...,2]=0
    im.pixels.foreach_set(a.ravel());im.filepath_raw=str(path);im.file_format='PNG';im.save();return im
def baker(j,img,emit):
    """Vật liệu dùng khi nướng: phát ra màu đã vẽ (màu gốc x khe giáp x bóng khe + viền sáng)."""
    m=bpy.data.materials.new('Bake_'+NAMES[j]);m.use_nodes=True;t=m.node_tree;t.nodes.clear();n=t.nodes.new;ln=t.links.new
    def math(op,a,b=None,c=None):
        x=n('ShaderNodeMath');x.operation=op
        for i,v in enumerate((a,b,c)):
            if v is None:continue
            if isinstance(v,(int,float)):x.inputs[i].default_value=v
            else:ln(v,x.inputs[i])
        return x.outputs[0]
    em=n('ShaderNodeEmission');o=n('ShaderNodeOutputMaterial');ln(em.outputs[0],o.inputs[0])
    if emit:
        v=GLOW.get(j,0);em.inputs[0].default_value=(v,v,v,1);return m
    if j in GLOW:em.inputs[0].default_value=lin(PAL[j])+(1,);return m
    geo=n('ShaderNodeNewGeometry')
    ao=n('ShaderNodeAmbientOcclusion');ao.samples=8;ao.inputs['Distance'].default_value=2.6
    ao2=n('ShaderNodeAmbientOcclusion');ao2.samples=8;ao2.only_local=False;ao2.inputs['Distance'].default_value=.45
    bv=n('ShaderNodeBevel');bv.samples=8;bv.inputs[0].default_value=.2
    dt=n('ShaderNodeVectorMath');dt.operation='DOT_PRODUCT';ln(bv.outputs[0],dt.inputs[0]);ln(geo.outputs['True Normal'],dt.inputs[1])
    edge=math('SMOOTHSTEP' if 0 else 'MULTIPLY',math('SUBTRACT',1,dt.outputs['Value']),7);edge=math('MINIMUM',edge,1)
    tx=n('ShaderNodeTexImage');tx.image=img;tx.projection='BOX';tx.projection_blend=0
    mp=n('ShaderNodeMapping');mp.inputs['Scale'].default_value=(1/48.,)*3;ln(geo.outputs['Position'],mp.inputs[0]);ln(mp.outputs[0],tx.inputs[0])
    sp=n('ShaderNodeSeparateColor');ln(tx.outputs[0],sp.inputs[0])
    flat=j in (C,T,B)
    seam=1 if flat else math('ADD',math('MULTIPLY',sp.outputs[0],.68),.32)
    tone=1 if flat else math('MULTIPLY',sp.outputs[1],1.25)
    occ=math('ADD',math('MULTIPLY',math('POWER',ao.outputs['AO'],1.25),.72),.28)
    near=math('ADD',math('MULTIPLY',ao2.outputs['AO'],.6),.4)
    v=math('MULTIPLY',math('MULTIPLY',occ,near),math('MULTIPLY',seam,tone))
    v=math('MULTIPLY',v,math('ADD',1,math('MULTIPLY',edge,math('MULTIPLY',ao2.outputs['AO'],.0 if flat else .55))))
    mx=n('ShaderNodeVectorMath');mx.operation='SCALE';mx.inputs[0].default_value=lin(PAL[j]);ln(v,mx.inputs['Scale']);ln(mx.outputs[0],em.inputs[0])
    return m
def grow(a,steps=12):
    """Loang màu ra ngoài rìa mảnh UV để mipmap không lem nền."""
    for _ in range(steps):
        for ax,d in ((0,1),(0,-1),(1,1),(1,-1)):
            b=np.roll(a,d,ax);m=(a[...,3]==0)&(b[...,3]>0);a[m]=b[m]
    return a
def cycles(sc,samples):
    sc.render.engine='CYCLES';sc.cycles.samples=samples;sc.cycles.use_denoising=False
    try:
        pr=bpy.context.preferences.addons['cycles'].preferences;pr.compute_device_type='OPTIX';pr.get_devices()
        for d in pr.devices:d.use=d.type=='OPTIX'
        sc.cycles.device='GPU'
    except Exception as e:print('CPU',e)
def bake(sc,obs,size,name):
    for o in bpy.context.view_layer.objects:o.select_set(o in obs)
    bpy.context.view_layer.objects.active=obs[0]
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=radians(60),island_margin=0,area_weight=0,correct_aspect=True,scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(rotate=True,margin_method='FRACTION',margin=3.2/size)
    bpy.ops.object.mode_set(mode='OBJECT')
    cycles(sc,24);sc.cycles.max_bounces=0
    sc.render.bake.margin=0;sc.render.bake.use_clear=False
    for o in obs:o.hide_render=False
    bpy.ops.object.duplicate();bpy.ops.object.join();one=bpy.context.view_layer.objects.active;src_obs=obs;obs=[one]
    for o in src_obs:o.hide_render=True
    src=panels(OUT/'Panels.png');res=[]
    keep={o:[s.material for s in o.material_slots] for o in obs}
    nt=2 if size>2048 else 1;ts=size//nt   # ảnh lớn nướng theo mảnh cho đỡ tốn RAM
    lay=one.data.uv_layers.active.data;uv0=np.empty(len(lay)*2,np.float32);lay.foreach_get('uv',uv0);uv0=uv0.reshape(-1,2)
    for emit in (0,1):
        full=np.zeros((size,size,4),np.uint8)
        mats=[baker(j,src,emit) for j in range(len(PAL))];nodes=[]
        for m in mats:
            t=m.node_tree.nodes.new('ShaderNodeTexImage');m.node_tree.nodes.active=t;nodes.append(t)
        for o in obs:
            for s,k in zip(o.material_slots,keep[o]):s.material=mats[K.palette.index(k)]
        sc.cycles.samples=24 if not emit else 1
        for ty in range(nt):
            for tx in range(nt):
                im=bpy.data.images.new(f'{name}_{emit}',ts,ts,alpha=True,float_buffer=True,is_data=True);im.generated_color=(0,0,0,0)
                for t in nodes:t.image=im
                lay=one.data.uv_layers.active.data;lay.foreach_set('uv',(uv0*nt-np.array((tx,ty),np.float32)).ravel());one.data.update()
                bpy.ops.object.bake(type='EMIT',margin=0,use_clear=False)
                a=np.empty(ts*ts*4,np.float32);im.pixels.foreach_get(a);a=a.reshape(ts,ts,4);np.clip(a,0,1,out=a)
                if not emit:np.power(a[...,:3],1/2.2,out=a[...,:3])
                a[...,3]=a[...,3]>.5;full[ty*ts:(ty+1)*ts,tx*ts:(tx+1)*ts]=(a*255+.5).astype(np.uint8);del a
                for t in nodes:t.image=None
                bpy.data.images.remove(im)
        res.append(grow(full));del full
        for o in obs:
            for s,k in zip(o.material_slots,keep[o]):s.material=k
    for o in src_obs:o.hide_render=False
    bpy.data.objects.remove(one)
    rgba=res[0];rgba[...,3]=res[1][...,0];rgba=rgba.astype(np.float32);rgba/=255;res.clear()
    im=bpy.data.images.new(name,size,size,alpha=True);im.alpha_mode='CHANNEL_PACKED';im.pixels.foreach_set(rgba.ravel())
    p=OUT/(name+'.png');im.filepath_raw=str(p);im.file_format='PNG';im.save()
    (OUT/'Panels.png').unlink(missing_ok=True)
    return im
def skin(im):
    m=bpy.data.materials.new(LABEL);m.use_nodes=True;t=m.node_tree
    b=next(x for x in t.nodes if x.type=='BSDF_PRINCIPLED');i=t.nodes.new('ShaderNodeTexImage');i.image=im
    t.links.new(i.outputs[0],b.inputs['Base Color']);t.links.new(i.outputs[0],b.inputs['Emission Color'])
    s=t.nodes.new('ShaderNodeMath');s.operation='MULTIPLY';s.inputs[1].default_value=1.6;t.links.new(i.outputs[1],s.inputs[0]);t.links.new(s.outputs[0],b.inputs['Emission Strength'])
    b.inputs['Roughness'].default_value=.62;b.inputs['Metallic'].default_value=0;b.inputs['Specular IOR Level'].default_value=.02
    return m

# Camera khớp với ảnh gốc (vị trí, yaw, pitch, roll, tiêu cự px trên ảnh 938 px)
BOSS='Goliath';SHIP=None;PX=938;POSE={'Turret_MainL':(0,0,-33),'Turret_MainR':(0,0,-33),'Barrels_MainL':(11,0,0),'Barrels_MainR':(11,0,0)}
TEX=[4096,2048,1024];PACK=True;AUTO=None
CAM=(-149.94,304.78,54.87,.457,-.162,.009,2961.2)
def studio(sc):
    w=bpy.data.worlds.new('Sky');sc.world=w;w.use_nodes=True;bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs[0].default_value=(.42,.52,.72,1);bg.inputs[1].default_value=.62
    for n,d,c,e in (('Sun',(-.30,.62,.85),(1,.95,.86),3.1),('Fill',(.8,.5,-.35),(.62,.75,1),.55)):
        l=bpy.data.lights.new(n,'SUN');l.energy=e;l.color=c;l.angle=.03;o=bpy.data.objects.new(n,l);sc.collection.objects.link(o);o.rotation_euler=(-V(d)).to_track_quat('-Z','Y').to_euler()
    cd=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',cd);sc.collection.objects.link(cam);sc.camera=cam
    x,y,z,yaw,pit,rol,f=CAM;fw=V((sin(yaw)*cos(pit),-cos(yaw)*cos(pit),sin(pit)));r=fw.cross(V(Z)).normalized();u=r.cross(fw)
    r,u=r*cos(rol)+u*sin(rol),u*cos(rol)-r*sin(rol)
    cam.matrix_world=Matrix((r,u,-fw)).transposed().to_4x4();cam.location=(x,y,z)
    cd.sensor_width=36;cd.lens=f/PX*36;cd.clip_end=5000
    sc.render.resolution_x,sc.render.resolution_y=1407,924;sc.render.resolution_percentage=100
    sc.view_settings.view_transform='Standard';sc.render.image_settings.file_format='PNG'
    return cam

def build(lv,opts):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene;sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1;sc.frame_start,sc.frame_end=1,96
    K.lod=lv;K.stage=1;K.scale=1;K.parts={};K.marks={};K.chunks={};K.objects={};K.palette=[]
    K.col=bpy.data.collections.new('BOSS_'+LABEL);sc.collection.children.link(K.col)
    for j,h in enumerate(PAL):
        m=bpy.data.materials.new(BOSS+'_'+NAMES[j]);m.use_nodes=True;m.diffuse_color=lin(h)+(1,)
        b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED');b.inputs['Base Color'].default_value=lin(h)+(1,);b.inputs['Roughness'].default_value=.6
        if j in GLOW:b.inputs['Emission Color'].default_value=lin(h)+(1,);b.inputs['Emission Strength'].default_value=1.6
        K.palette.append(m)
    if SHIP:joint('Hull',(0,0,0),'Root',weak=False);SHIP()
    else:ship()
    parts,marks=K.parts,K.marks
    meshes={n:mesh(n,[(b,ls) for (o,b),ls in K.chunks.items() if o==n]) for n in parts if any(k==n for k,b in K.chunks)}
    pts=[v.co+parts[n][0] for n,me in meshes.items() for v in me.vertices]
    lo,hi=[V([f(a) for a in zip(*pts)]) for f in (min,max)]
    root=K.obj('Root',None,None,(0,0,0));root['Boss']=BOSS;root['Stage']=1
    parts['Root']=(V((0,0,0)),None,V((0,0,0)),V((0,0,0)));tri=0;meta={}
    for n,(pos,par,turn,trav) in parts.items():
        if not par:continue
        me=meshes.get(n);ob=K.obj(n,me,par,pos-parts[par][0])
        if me:
            tri+=len(me.loop_triangles) if me.loop_triangles else (me.calc_loop_triangles() or len(me.loop_triangles))
            used=sorted({f.material_index for f in me.polygons});ids=[used.index(f.material_index) for f in me.polygons]
            me.materials.clear()
            for k in used:me.materials.append(K.palette[k])
            me.polygons.foreach_set('material_index',ids);me.update()
        if turn.length or trav.length:
            for fr,f in ((1,0),(32,1),(64,1),(96,0)):
                ob.location=pos-parts[par][0]+trav*f;ob.rotation_euler=[radians(a)*f for a in turn]
                for pr in ('location','rotation_euler'):ob.keyframe_insert(data_path=pr,frame=fr)
        meta[n]=dict(parent=par,rest=list(pos-parts[par][0]),turn=list(turn),shift=list(trav))
        if me:
            bb=[V(c) for c in ob.bound_box];meta[n]['collider']=[list((bb[0]+bb[6])*.5),list(bb[6]-bb[0])]
    for n,(pos,par) in marks.items():
        ob=K.obj(n,None,par,pos-parts[par][0]);ob.empty_display_type='SPHERE' if n.startswith('Weak') else 'ARROWS'
    sc.frame_set(1);obs=[o for o in K.objects.values() if o.type=='MESH']
    print('GEOMETRY',lv,tri,'size',[round(v,1) for v in hi-lo],flush=True)
    if 'nobake' not in opts:
        im=bake(sc,obs,TEX[lv],f'{LABEL}_LOD{lv}');m=skin(im)
        for o in obs:
            o.data.materials.clear();o.data.materials.append(m);o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons))
        if lv==0 and PACK:im.pack()
    if lv==0:
        if AUTO:
            global CAM
            yaw,pit=[radians(v) for v in AUTO];f=3000;d=f/PX*max((hi-lo).x,(hi-lo).y)*1.0;c=(hi+lo)*.5;fw=V((sin(yaw)*cos(pit),-cos(yaw)*cos(pit),sin(pit)));rr=fw.cross(V(Z)).normalized();uu=rr.cross(fw)
            for _ in range(12):   # đưa hộp chiếu về giữa khung, chiếm 90%
                e=c-fw*d;u_=[f*(v-e).dot(rr)/(v-e).dot(fw) for v in pts];w_=[f*(v-e).dot(uu)/(v-e).dot(fw) for v in pts]
                c=c+rr*(max(u_)+min(u_))/2*d/f+uu*(max(w_)+min(w_))/2*d/f;d*=max((max(u_)-min(u_))/PX,(max(w_)-min(w_))/(PX/1.5))/.9
            CAM=(*(c-fw*d),yaw,pit,0,f)
        studio(sc);cycles(sc,48);sc.cycles.use_denoising=True;sc.cycles.max_bounces=3
        for fr,t in ((1,'Cruise'),(32,'Attack'),(64,'Hold'),(96,'Reset')):sc.timeline_markers.new(t,frame=fr)
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(LABEL+'.blend')),compress=True)
        # ảnh đối chiếu: ụ pháo quay như trong concept
        for n,a in POSE.items():K.objects[n].animation_data_clear();K.objects[n].rotation_euler=[radians(v) for v in a]
        ink=bpy.data.materials.new('Ink');ink.use_nodes=True;t=ink.node_tree;t.nodes.clear();n=t.nodes.new   # nét viền chỉ cho ảnh xem trước, Unity vẽ bằng shader
        g,lp,mx,tr,em,mo,op=[n('ShaderNode'+x) for x in ('NewGeometry','LightPath','MixShader','BsdfTransparent','Emission','Math','OutputMaterial')]
        mo.operation='SUBTRACT';mo.use_clamp=True;em.inputs[0].default_value=(.006,.006,.012,1)
        for a,b in ((lp.outputs['Is Camera Ray'],mo.inputs[0]),(g.outputs['Backfacing'],mo.inputs[1]),(mo.outputs[0],mx.inputs[0]),(tr.outputs[0],mx.inputs[1]),(em.outputs[0],mx.inputs[2]),(mx.outputs[0],op.inputs[0])):t.links.new(a,b)
        for o in obs:
            o.data.materials.append(ink);k=o.modifiers.new('Ink','SOLIDIFY');k.thickness=.13;k.offset=1;k.use_flip_normals=True;k.use_rim=False;k.material_offset=99;k.use_even_offset=False
        sc.cycles.transparent_max_bounces=48
        sc.render.filepath=str(OUT/(LABEL+'.png'));bpy.ops.render.render(write_still=True)
        for n in POSE:K.objects[n].rotation_euler=(0,0,0)
        for o in obs:o.modifiers.clear();o.data.materials.pop(index=-1)
        STATS.update(label=LABEL,name=BOSS,stage=1,dimensions=list(hi-lo),parts=meta,markers={n:p for n,(v,p) in marks.items()},tris=[])
    STATS['tris'].append(tri)
    if 'draft' not in opts:
        conv=Matrix(((-1,0,0),(0,0,1),(0,1,0)))
        for o in K.objects.values():
            o.animation_data_clear();o.rotation_euler=(0,0,0)
            if o.name in meta:o.location=meta[o.name]['rest']
            o.location=conv@o.location
            if o.type=='MESH':o.data.transform(conv.to_4x4());o.data.update()
        bpy.ops.object.select_all(action='DESELECT')
        for o in K.objects.values():o.select_set(True)
        bpy.context.view_layer.objects.active=root;bpy.context.view_layer.update()
        bpy.ops.export_scene.fbx(filepath=str(OUT/f'{LABEL}_LOD{lv}.fbx'),use_selection=True,object_types={'EMPTY','MESH'},apply_scale_options='FBX_SCALE_ALL',
            axis_forward='-Z',axis_up='Y',use_space_transform=False,bake_anim=False,add_leaf_bones=False,use_triangles=True,colors_type='LINEAR')
    (OUT/(LABEL+'.json')).write_text(json.dumps(STATS,indent=1))
STATS={}
def publish():
    import shutil
    GAME.mkdir(parents=True,exist_ok=True)
    for i in range(3):
        for e in ('.fbx','.png'):shutil.copy2(OUT/f'{LABEL}_LOD{i}{e}',GAME/f'{BOSS}_LOD{i}{e}')
if __name__=='__main__':
    assert bpy.app.background
    opts=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [];OUT.mkdir(parents=True,exist_ok=True)
    for lv in range(1 if 'draft' in opts else 3):build(lv,opts)
    if 'draft' not in opts and 'nobake' not in opts:publish()
    print('GOLIATH OK',STATS['tris'],flush=True)
