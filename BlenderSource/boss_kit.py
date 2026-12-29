"""Bộ khối dùng chung cho 13 tàu mẹ dựng theo ảnh concept (fleet_bosses.py). Mũi +Y, lên +Z, mét."""
from math import sin,cos,pi,tau,radians,atan2,degrees,hypot
import random
from mathutils import Vector as V,Matrix
import motherships as K, goliath_boss as G
from motherships import box,poly,loft,disk,ring,roundpart,beam,joint,marker,rot,at,rect,side,orb,X,Y,Z,S,I
P,W,A,L,D,M,C,H,B,R,T,N,O=range(13)
q=G.q;prism=G.prism;pbox=G.pbox
def face(nx,ny,nz=0):
    """Hệ trục mặt phẳng: x ngang, y dọc, z là pháp tuyến ra ngoài."""
    n=V((nx,ny,nz)).normalized();u=V(Z).cross(n).normalized() if abs(n.z)<.99 else V(X);return K.axes(u,n.cross(u),n)
def out(s):return face(s,0)
FWD=face(0,1);AFT=face(0,-1);DOWN=rot(X,180)
def greeble(o,c,m,w,h,seed,n=6,mats=(M,D,P),glow=L):
    if not q(1):return
    r=random.Random(seed)
    for i in range(n if q(0) else n//2):
        a,b=r.uniform(.12,.3)*w,r.uniform(.2,.45)*h;x,y=r.uniform(-.5,.5)*(w-a),r.uniform(-.5,.5)*(h-b);d=r.uniform(.4,1.1)
        box(o,at(c,m,(x,y,d*.4)),(a,b,d),r.choice(mats),.07,m)
        if i%4==0 and q(0):box(o,at(c,m,(x,y,d*.93)),(a*.5,min(.4,b*.3),.14),glow,0,m)
def wins(o,c,m,w,n,h=.8,back=D,col=H,pad=.35):
    """Dãy cửa sổ trên nền tối."""
    box(o,c,(w+pad*2,h+pad*2,.3),back,0,m)
    if not q(1):box(o,at(c,m,(0,0,.17)),(w,h*.8,.12),col,0,m);return
    for i in range(n):
        if n<5 or i%7!=5:box(o,at(c,m,((i-(n-1)/2)*w/n,0,.18)),(w/n*.66,h,.14),col,0,m)
def slab(o,x,y,z0,z1,w0,d0,w1,d1,c,b=.2,cut=.3):loft(o,[[(x+a,y+d,z) for a,d in rect(w/2,dd/2,cut)] for z,w,dd in ((z0,w0,d0),(z1,w1,d1))],c,b)
def tier(o,x,y,z,w,d,h=3.4,n=8,body=P,roof=W,cut=.3,wh=.9,over=1.08,rows=1,col=H,nd=None):
    """Một tầng đài chỉ huy: thân, dãy kính bốn phía, mái chìa. Trả về cao độ đỉnh."""
    hb=h*.72;slab(o,x,y,z,z+hb,w,d,w*.97,d*.97,body,.15,cut)
    for r_ in range(rows):
        zz=z+hb*(r_+1)/(rows+1)
        for (nx,ny,ln,off,k) in ((0,1,w,d/2,n),(0,-1,w,d/2,n),(1,0,d,w/2,nd or n),(-1,0,d,w/2,nd or n)):
            f=1-cut*1.15
            wins(o,(x+nx*(off*.99),y+ny*(off*.99),zz),face(nx,ny),ln*f,max(2,k),wh*min(1,hb/(rows*1.7)),D,col)
    slab(o,x,y,z+hb,z+h,w*over,d*over,w*.9,d*.9,roof,.18,cut);return z+h
def mast(o,x,y,z,h,r=.3,col=M,tip=L):
    disk(o,(x,y,z+h*.3),r*1.7,h*.6,col,Z,8);disk(o,(x,y,z+h*.7),r*.8,h*.6,col,Z,6)
    if q(1):disk(o,(x,y,z+h),r*1.1,.4,tip,Z,6)
def panel(o,pts,m,org,t,edge,fc,k=.88,both=True,lift=.18,bev=.12):
    """Tấm giáp đa giác có viền: pts 2D trong hệ m, dày t theo trục z của m."""
    cx=sum(p[0] for p in pts)/len(pts);cy=sum(p[1] for p in pts)/len(pts)
    poly(o,pts,0,t,edge,bev,m,org)
    inn=[(cx+(x-cx)*k,cy+(y-cy)*k) for x,y in pts]
    for sg in ((1,-1) if both else (1,)):poly(o,inn,sg*(t/2+lift/2),lift,fc,0,m,org)
def decal(o,pts,m,org,z,c,t=.16):poly(o,pts,z,t,c,0,m,org)
def path(o,pts,w,c,h=None,b=.08):
    for a,e in zip(pts,pts[1:]):
        d=(V(e)-V(a));d=d.normalized()*(w*.25) if d.length else d;beam(o,V(a)-d,V(e)+d,w,c,h,b)
def lift(o,c,r,h,body=M,rim=P,glow=L,n=16):
    """Bệ nâng tròn dưới bụng, c là tâm mặt trên."""
    x,y,z=c
    roundpart(o,(x,y,z),[(-h*.45,r),(0,r*1.05)],rim,Z,n)
    roundpart(o,(x,y,z),[(-h*.62,r*.9),(-h*.4,r*.95)],glow,Z,n)
    roundpart(o,(x,y,z),[(-h,r*.62),(-h*.6,r*.88)],body,Z,n)
    disk(o,(x,y,z-h*1.02),r*.45,h*.12,O,Z,n)
def engine(n,c,r,l,parent='Hull',cols=(M,A,P,D),axis=(0,-1,0),slits=0):
    """Động cơ trụ, loa phụt phía cuối trục."""
    o=joint('Engine_'+n,c,parent);v=V(axis);k0,k1,k2,k3=cols
    roundpart(o,c,[(-.5*l,r*.72),(-.4*l,r),(-.05*l,r*1.03),(.1*l,r*1.03),(.32*l,r*.97),(.5*l,r*.8),(.5*l,r*.62),(.3*l,r*.62)],lambda j,i:[k0,k2,k1,k2,k0,k3,k3,k3][j] if i>=0 else k3,axis,18)
    disk(o,V(c)+v*l*.34,r*.6,l*.05,O,axis,18);disk(o,V(c)+v*l*.37,r*.45,l*.05,L,axis,16);disk(o,V(c)+v*l*.4,r*.27,l*.04,N,axis,14)
    ring(o,V(c)+v*l*.47,r*.86,r*.12,l*.05,L,axis,18)
    if q(1):
        for t in (-.28,.22):ring(o,V(c)+v*l*t,r*1.08,r*.1,l*.05,k3,axis,18)
        for i in range(slits):
            a=i*tau/slits;m=K.basis(axis)@Matrix.Rotation(a,3,'Z');box(o,at(c,m,(0,r*1.02,l*.2)),(r*.3,.3,l*.12),L,0,m)
    marker('Exhaust_'+n,V(c)+v*l*.62,o);return o
def gun(n,c,r,count,parent,ln=3,pitch=0,yaw=0,cols=(P,A,M),turn=20,gap=.62,fat=.17):
    """Ụ pháo: thân vát, nòng dài. pitch, yaw là tư thế nghỉ (độ)."""
    x,y,z=c;b,a,m0=cols;h=joint('Turret_'+n,c,parent,(0,0,turn if x>=0 else -turn))
    mz=Matrix.Rotation(radians(yaw),3,'Z');f=lambda v:at(c,mz,v)
    disk(h,f((0,0,.12*r)),r*1.08,.3*r,D,Z,16);disk(h,f((0,0,.32*r)),r*.95,.2*r,m0,Z,16)
    loft(h,[[f((u*r,v*r,t*r)) for u,v in ((-.62*k,1.05*k),(.62*k,1.05*k),(1.02*k,.35),(1.02*k,-.8),(.7*k,-1.25*k),(-.7*k,-1.25*k),(-1.02*k,-.8),(-1.02*k,.35))] for t,k in ((.4,1),(.8,1),(1.3,.7))],lambda j,i:a if j==1 or i<0 else b,.05*r)
    if q(1):box(h,f((0,-.35*r,1.34*r)),(.7*r,.8*r,.16*r),m0,.03*r,mz)
    g=joint('Barrels_'+n,f((0,.7*r,.85*r)),h,(14,0,0),weak=False);mm=mz@rot(X,pitch);o0=f((0,.7*r,.85*r))
    for j in range(count):
        u=(j-(count-1)/2)*r*gap;pt=lambda t:at(o0,mm,(u,t*r,0));ax=mm@V(Y)
        disk(g,(pt(-.1)+pt(.9))/2,r*fat*1.45,r,m0,ax,10);disk(g,(pt(.8)+pt(ln))/2,r*fat,r*(ln-.8),m0,ax,10)
        disk(g,pt(ln-.12),r*fat*1.25,r*.3,D,ax,10);disk(g,pt(ln+.05),r*fat*.75,r*.05,L,ax,8)
        marker(f'Muzzle_{n}_{j}',pt(ln+.15),g)
    return h
def dock(n,c,m,w,h,dep,parent='Hull',frame=W,inner=D,floor=R,lamp=H,mk=True):
    """Khoang phóng: khung vát nhô ra, lòng tối, sàn và đèn. c ở giữa cửa."""
    o=joint('Hangar_'+n,c,parent) if mk else parent;p=lambda x,y,z:at(c,m,(x,y,z))
    box(o,p(0,0,-dep*.5),(w,h,.6),inner,0,m)
    box(o,p(0,h*.56,0),(w*1.12,h*.2,dep),frame,.18,m);box(o,p(0,-h*.54,.3),(w*1.1,h*.12,dep*1.3),floor,.1,m)
    for s in S:
        prism_pts=[(s*w*.5,-h*.5),(s*w*.62,-h*.5),(s*w*.62,h*.35),(s*w*.5,h*.62),(s*w*.36,h*.5),(s*w*.5,h*.2)]
        loft(o,[[p(a,b,t) for a,b in prism_pts] for t in (-dep*.5,dep*.5)],frame,.12)
        if q(1):box(o,p(s*w*.3,h*.42,dep*.1),(w*.2,h*.06,.4),lamp,0,m);box(o,p(s*w*.36,-h*.46,.4),(.25,.2,dep*1.2),T,0,m)
    if q(1):
        for i in range(4):box(o,p((i-1.5)*w*.22,0,-dep*.42),(w*.1,h*.5,.3),lamp if i%2 else M,0,m)
    if mk:marker('Launch_'+n,p(0,0,dep),o)
def spike(o,c,r,h,cols=(M,L,W),n=6,ratio=1):
    """Gai nhọn chúc xuống, c ở gốc trên."""
    a,g,t=cols;roundpart(o,c,[(-h,r*.04),(-h*.55,r*.42),(-h*.18,r*.82),(0,r)],lambda j,i:[t,a,a][j] if i>=0 else a,Z,n,False,ratio)
    if q(1):
        for s in S:box(o,V(c)+V((s*r*.62,0,-h*.3)),(.35,r*.22,h*.34),g,0,rot(Y,-s*degrees(atan2(r*.5,h*.6))*1.0))
def tube(o,st,col,angs=(0,18,36,54,70,84,94,101,116,134,152,168,180),p=2.7,b=.1):
    """Thân cong: trạm (y, x, z, nửa rộng, cao trên, cao dưới); góc tính từ đỉnh, đối xứng hai bên."""
    full=[a for a in angs]+[360-a for a in angs[-2:0:-1]]
    def pt(s,a):
        y,cx,cz,w,u,d=s;sa,ca=sin(radians(a)),cos(radians(a));k=(abs(sa)**p+abs(ca)**p)**(-1/p)
        return (cx+w*sa*k,y,cz+(u if ca>0 else d)*ca*k)
    loft(o,[[pt(s,a) for a in full] for s in st],lambda j,i:col(j,(lambda t:t if t<=180 else 360-t)(full[i]+.5*((full+[360])[i+1]-full[i]))) if i>=0 else col(j,180),b)
def hexring(r,a0=30):return [(r*cos(radians(a0+60*i)),r*sin(radians(a0+60*i))) for i in range(6)]
def end(cam=(0,0,0)):marker('Camera_Target',cam);marker('Forward',(0,80,0))
