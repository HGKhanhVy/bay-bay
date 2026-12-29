"""Leviathan, Hydra, Aegis, Kraken theo ảnh concept."""
from boss_kit import *

def leviathan():
    o='Hull';st=[(66.6,0,-.6,13,.9,.9),(66,0,.4,16.6,7.6,8.4),(63.6,0,.4,21,11.6,12),(58,0,0,23.2,14.2,15),(50,0,0,23.6,15,16.8),(30,0,0,22.8,15,17.2),(0,0,0,21,15,16.4),(-28,0,.8,19,14.2,13.4),(-52,0,3,13.5,12,9),(-72,0,7,7.5,9.5,5.6),(-88,0,11,4,8,3.6)]
    def col(j,a):
        if j<0:return A
        if a>=179:return W
        if a<94:return P
        if a<101:return A if j<5 else P
        if j<5:return W
        return P if a<134 else (W if a<152 else M)
    tube(o,st,col)
    def sp(s,j,a,e=0):   # điểm trên vỏ tại trạm j, góc a
        y,cx,cz,w,u,d=st[j];sa,ca=sin(radians(a)),cos(radians(a));k=(abs(sa)**2.7+abs(ca)**2.7)**(-1/2.7);return (cx+s*(w*sa*k+e),y+(e if j<2 else 0),cz+(u if ca>0 else d)*ca*k)
    for s in S:
        path(o,[(0,66.8,-.9)]+[sp(s,j,97,.3) for j in range(5)],1.6,A,3.0,.2)
        if q(1):
            for a in (113,126,140,156):path(o,[sp(s,j,a,-.02) for j in range(1,5)],.22,D,.22,0)
    # vành đồng gãy khúc, mảng ngà hông, chữ V mũi
    for s in S:
        path(o,[(s*22.9,38,-1),(s*22.8,31,-6),(s*22.2,18,-6),(s*21.6,14,-1),(s*21.6,7.5,-1)],1.5,A,1.2)
        path(o,[(s*20.9,18,-9),(s*20.9,4,-9.4),(s*20.4,0,-7.6),(s*19.6,-22,-7),(s*17,-40,-4),(s*13.6,-52,1)],2.4,W,1.4)
        path(o,[(s*20.2,16,-11),(s*19.6,-18,-10.2),(s*15.6,-42,-6.4)],.8,A,1.2)
        path(o,[(s*18,-46,8),(s*13,-55,10),(s*9.6,-66,14)],1.3,W,1)
        panel(o,[(-9,3),(7,3.4),(9,-1),(6,-3.6),(-7,-3)],face(s,.26),(s*22.4,40,-6.6),1.0,W,W,.86,False)
        for y,z in ((37,-10),(16,-3.6)):wins(o,(s*(22.6 if y>20 else 22),y,z),face(s,.1),4,4,1.4)
        path(o,[(0,66,6.4),(s*4.6,63.8,11.2),(s*10,57.6,14)],2.4,A,1.6)
        # khe bên bờ boong
    box(o,(0,-2,14.9),(29,102,1.0),W,.2,cut=.12);box(o,(0,-2,15.3),(27.4,100,.6),R,0,cut=.12)
    for s in S:
        box(o,(s*9.5,8,15.65),(.5,76,.12),T,0);box(o,(s*13,-2,15.65),(.35,92,.12),H,0)
        box(o,(s*3.2,26,15.65),(.8,12,.12),T,0)
    box(o,(0,26,15.65),(6,.9,.12),T,0);box(o,(0,8,15.65),(9,7,.12),H,0);box(o,(0,8,15.7),(7.4,5.4,.12),R,0);box(o,(0,40,15.65),(16,.6,.12),T,0)
    # 6 cửa mang mỗi bên
    for s in S:
        for i in range(6):
            y=13.5-i*11.2;x=[21.4,21.3,21,20.2,18.8,17][i];z=2.6+(i>3)*.4;k=[1,1,.98,.95,.9,.86][i]
            g=joint(f'Gill_{side(s)}{i}',(s*x,y,z),travel=(s*1.2,0,1.6));m=face(s,-.05 if i<3 else -.18,.06);w,h=3.9*k,8.2*k
            pr=[(-w,-h*.72),(-w*.55,-h),(w*.55,-h),(w,-h*.72),(w,h*.62),(w*.45,h),(-w*.45,h),(-w,h*.62)]
            panel(g,pr,m,(s*x,y,z),1.6,D,M,.9,False)
            pts=[at((s*x,y,z),m,(a,b,.9)) for a,b in pr]
            path(g,pts[7:]+pts[:4]+[pts[4]],.8,W,1.1);path(g,pts[4:8],2.0,W,1.8,.2)
            decal(g,[(a*.8,b*.82) for a,b in pr],m,(s*x,y,z),1.15,O,.3)
            for t in range(9 if q(0) else 5 if q(1) else 1):
                nn=9 if q(0) else 5;hh=h*1.45/nn if q(1) else h*1.4
                box(g,at((s*x,y,z),m,(0,(t-(nn-1)/2)*h*1.5/nn if q(1) else 0,1.35)),(w*1.42,hh*.72,.3),L,0,m)
            if q(1):box(g,at((s*x,y,z),m,(0,h*.98,2.0)),(w*.7,.6,.3),H,0,m)
            marker(f'Missile_{side(s)}{i}',at((s*x,y,z),m,(0,0,3)),g)
    # vây trước
    for s in S:
        c=V((s*18.6,27,-8));box(o,(s*17,27,-8),(6,11,8),M,.4);f=joint('Fin_'+side(s),c,turn=(0,s*-14,0))
        for r_,h,cc in ((4.6,5,B),(4.0,6,A),(2.7,6.8,D),(2.2,7.3,L),(1.7,7.7,M)):disk(f,c+V((s*1.2,0,0)),r_,h,cc,X,18)
        u=V((s*.955,-.2,-.24)).normalized();v=V((s*.2,.9,-.42));v=(v-u*v.dot(u)).normalized();m=K.axes(u,v,u.cross(v));og=c+V((s*2,-1,-1.5))
        pts=[(1,7.5),(9,9.5),(22,7),(34,1),(42.5,-8),(34,-9.6),(20,-11.5),(9,-10.5),(1,-6)]
        panel(f,pts,m,og,1.5,A,W,.9);
        for a in ((9.5,14.5),(25.5,30)):
            for sg in S:poly(f,[(a[0],7.9 if a[0]<20 else 3.6),(a[1]-1,7.0 if a[0]<20 else 1.2),(a[1]+2,-10 if a[0]<20 else -8.6),(a[0]+2,-9.6 if a[0]<20 else -9.4)],sg*1.13,.2,P,0,m,og)
        for a in (5,18):
            if q(1):beam(f,at(og,m,(a,-7,.9)),at(og,m,(a-1,5.4,.9)),.18,D,.16)
        for dy in (-3,3):beam(f,c+V((s*2,dy,3)),at(og,m,(9,dy*.7,1.4)),1.5,M,1.5,.15);beam(f,c+V((s*3,dy,3.2)),at(og,m,(6,dy*.7,1.6)),.8,A)
        # vây sau và bệ nâng
        c=V((s*13,-56,-2.6));box(o,c,(8,8,5),M,.4);disk(o,c+V((s*4,0,0)),2.6,3,A,X,12)
        u=V((s*.93,-.3,-.2)).normalized();v=V((s*.3,.9,-.4));v=(v-u*v.dot(u)).normalized();m=K.axes(u,v,u.cross(v))
        panel(o,[(1,4),(8,5),(20,-1),(24,-6),(10,-6.5),(1,-3)],m,c+V((s*4,0,-.6)),1.0,A,W,.88)
        for sg in S:poly(o,[(9,4),(12,3),(13,-5.8),(10,-6)],sg*.8,.16,P,0,m,c+V((s*4,0,-.6)))
        lift(o,(s*13,-55,-5),4.4,3.2,D,M)
        panel(o,[(0,4),(16,1),(16,-1),(0,-5)],K.axes((s,0,0),(0,1,0),(0,0,s)),(s*6,-74,7.4),1,A,W,.86)
    for y,r_,z in ((31,8.6,-16.4),(-6,6.6,-15.6),(-26,5.6,-13)):
        pbox(o,(0,y,z+.8),(r_*2.6,r_*2.3,2.4),M,.3,cut=.3);greeble(o,(0,y+r_*1.15,z+.4),FWD,r_*2,2.4,int(y)+50);lift(o,(0,y,z-.8),r_,3.6,D,M)
    # đuôi
    loft(o,[[(x*w,y,z) for x,y in ((-1,ya),(1,ya),(1,yb),(-1,yb))] for w,ya,yb,z in ((3.6,-70,-88,12),(2.6,-79,-90,19),(2.2,-83,-91,24))],P,.3)
    path(o,[(0,-71,15),(0,-79.4,20),(0,-83,24)],1.4,A,4,.1);pbox(o,(0,-87.5,24.6),(7,8,4),M,.3)
    for s in S:
        t=joint('Fluke_'+side(s),(s*3,-87,25),turn=(0,s*12,0));disk(t,(s*4,-87,25),2.2,6,A,Y,12)
        u=V((s*.97,-.12,.2)).normalized();v=V((s*.12,.86,-.5));v=(v-u*v.dot(u)).normalized();m=K.axes(u,v,u.cross(v))
        panel(t,[(0,4),(8,6.4),(19,4.6),(26,-1),(25,-4),(14,-5.6),(0,-4)],m,(s*4.6,-88,25.4),1.3,A,W,.9)
        for sg in S:poly(t,[(7,5.6),(12,5.4),(15,-5),(10,-5)],sg*1.0,.2,P,0,m,(s*4.6,-88,25.4))
        t2=V((s*30,-91.4,35.4));
    # đài chỉ huy lệch, buồm, radar
    b=joint('Bridge',(3,-24,16));z=tier(b,3,-24,15.4,19,28,3.4,14,W,P,.3,1.0);z=tier(b,3,-25,z,19,22,3.2,16,P,W,.3,1.1,1.04);z=tier(b,3,-26,z,13,16,2.8,10,W,P,.3,.9);z=tier(b,3,-27,z,8,10,2.4,7,W,W,.3,.7)
    loft(b,[[(3+a,y,zz) for a,y in ((-w,ya),(w,ya),(w,yb),(-w,yb))] for w,ya,yb,zz in ((3,-30,-48,16),(2.4,-33,-47,27),(1.7,-37,-49,32),(1.4,-39,-51,35))],P,.25)
    path(b,[(3,-30,18),(3,-33,27.6),(3,-37,32),(3,-39,35.4)],1.3,A,5.6,.1);path(b,[(3,-39,35.3),(3,-51,35.3)],1.2,A,3.4,.1)
    r=joint('Radar',(3,-26,z+2),b,(0,0,120));disk(r,(3,-26,z+1.4),1.0,3.4,D,Z,10);ax=V((.55,.62,.55)).normalized()
    roundpart(r,V((3,-26,z+4.4)),[(0,1),(.6,3.2),(1.5,4.8),(1.8,4.8),(.9,3.0),(.4,.7)],W,ax,20);beam(r,V((3,-26,z+4.4)),V((3,-26,z+4.4))+ax*4,.4,M)
    for x,y,h in ((-3,-18,9),(-5,-20,6),(5,-34,11),(9,-32,7)):mast(b,x,y,17.6 if x<0 else 23,h+(5.4 if x<0 else 0),.34)
    pbox(b,(-6,-40,18.4),(9,14,6),W,.3,trim=.9);wins(b,(-6,-32.9,18.6),FWD,6,5,.9);orb(b,(-6,-38,24.4),2.8,W);pbox(b,(-6,-54,17),(10,8,3),W,.3,trim=.9)
    for i,(x,y,w,d,r_) in enumerate(((-10.5,2,7,18,3.4),(10.5,20,6,14,0),(9.5,-2,8,12,4.2),(-10,-20,7,14,0),(-9,-62,8,12,3.8),(10.4,38,5,10,0),(-11,21,5,11,0))):
        n=S[0] if x<0 else S[1];pbox(o,(x,y,16.6),(w,d,2.4),W if i%2 else P,.25,trim=.88);pbox(o,(x,y,18.1),(w*.8,d*.8,.7),M,.1);wins(o,(x+n*w*.46,y,16.6),out(n),d*.7,int(d*.6),.8)
        path(o,[(x-n*w*.42,y-d*.45,17.8),(x-n*w*.42,y+d*.45,17.8)],.6,A,.5)
        if r_:ring(o,(x,y,18.8),r_,.8,1,D,Z,18);disk(o,(x,y,18.6),r_*.8,.5,L,Z,16)
    for n,x,y in (('Bow_L',-15.4,29),('Bow_R',15.4,29),('Aft_L',-12.4,-6),('Aft_R',12.4,-33)):
        s=1 if x>0 else -1;tub=[(-4,-6),(4,-6),(4.8,3),(2.6,7),(-2.6,7),(-4.8,3)];k=1 if 'Bow' in n else .62
        loft(o,[[(x+a*k*f,y+b_*k*f,zz) for a,b_ in tub] for zz,f in ((13.4,1),(17.4,1.04))],W,.25);path(o,[(x+a*k*1.05,y+b_*k*1.05,17.4) for a,b_ in tub]+[(x-4*k*1.05,y-6*k*1.05,17.4)],.8,W,.9)
        gun(n,(x,y,16.4 if k==1 else 17),3.1*k,2,o,3.2,16,cols=(M,P,D))
    # lõi nằm ở bệ nâng mũi
    c=joint('Core',(0,31,-19.5));disk(c,(0,31,-20.4),4.4,1.2,O,Z,18);disk(c,(0,31,-21),2.6,1,N,Z,16);marker('FX_Core',(0,31,-22),c);end((0,-8,4))

def hydra():
    o='Hull'
    def sec(y,w,zt=4,zb=-13,k=.66):return [(-w*.96,y,zt),(w*.96,y,zt),(w+1.6,y,zt-4),(w+1.2,y,-6),(w*k,y,zb),(-w*k,y,zb),(-w-1.2,y,-6),(-w-1.6,y,zt-4)]
    st=[sec(63,3.4,3,-9),sec(53,14.5,4,-12.6),(sec(41,27.4,4.4)),sec(30,31,4.4),sec(-40,30,4.4),sec(-60,24,4.4,-11),sec(-70,17,3.6,-8)]
    loft(o,st,lambda j,i:(M if i<0 else (R if j in (3,) else P) if i==0 else [0,W,P,M,D,M,P,W][i]),.3)
    # tấm mũi: nêm giữa, chữ V đỏ
    loft(o,[[(x*w,y,z) for x,y,z in ((-1,55.5+dy,4.6),(1,55.5+dy,4.6),(1,59+dy,1),(.72,57+dy,-13),(-.72,57+dy,-13),(-1,59+dy,1))] for w,dy in ((5.6,5),)]+[[(x*7,y,z) for x,y,z in ((-1,54,5),(1,54,5),(1,54,1),(.8,53,-14),(-.8,53,-14),(-1,54,1))]],W,.3)
    for s in S:
        m=face(s*.62,.78);c=(s*16,52.6,-1)
        for zz,cc,h,x0,x1 in ((3.2,W,2.6,-11,13),(-7.4,W,4.6,-11,12),):loft(o,[[at(c,m,(t,b,d)) for b,d in ((zz-1-h/2,-.6),(zz-1+h/2,-.6),(zz-1+h/2,1.7),(zz-1-h/2,1.9))] for t in (x0*(1),x1)],cc,.2)
        # sọc đỏ gãy khúc
        t=-s
        pts=[(t*-13.4,-8.4),(t*-13.4,-3.4),(t*-2,2.6),(t*12,2.6),(t*10.2,-1.0),(t*-1,-1.6)]
        poly(o,pts if s<0 else pts[::-1],1.5,1.6,A,.12,m,c)
        m2=face(s*.97,.24);c2=(s*31.4,34,-.8);pts=[(t*-6.5,-2.8),(t*-3.6,2.4),(t*7,2.6),(t*8,.6),(t*5,-2.8)]
        poly(o,[(a*1.35,b*1.3) for a,b in (pts if s<0 else pts[::-1])],.7,1.4,A,.12,m2,c2)
        beam(o,(s*33.6,27,3.4),(s*28.5,42,3.6),2.2,W,2.4,.2);beam(o,(s*33.2,25,-6.6),(s*27.4,42,-7.2),3.0,W,2.6,.2)
        # mép boong, tai giáp, hốc máy
        for y in (24,13,-9,-33,-46):pbox(o,(s*30.8,y,4.6),(6.4,3.6,2.8),W,.3,trim=.82);beam(o,(s*33,y,3.6),(s*34.6,y-1.4,-6.6),2.6,M,3,.2)
        pbox(o,(s*26,24,6),(7,9,3.2),W,.4,trim=.72)
        pbox(o,(s*32.6,16,-7),(6,16,3.2),W,.3,trim=.9);greeble(o,(s*32,20,-1.4),out(s),7,5,3)
        for k_,y in enumerate((3,-21)):dock(f'{side(s)}{k_}',(s*35.4,y,-1.2),out(s),15,7.6,5,frame=W,inner=B,lamp=H);box(o,(s*34,y,3.6),(8,18,1.4),W,.2);path(o,[(s*37.6,y-6,3.6),(s*37.6,y+6,3.6)],.8,M,.8)
        pbox(o,(s*31.6,-9,-7.6),(5.4,48,3),W,.3,trim=.92);
        for y in (5,-27):pbox(o,(s*33.4,y,-9.6),(1.4,6,4),A,.15)
        wins(o,(s*34.4,-13,-7.6),out(s),5,4,1.1);pbox(o,(s*30.4,-42,-1),(5,14,8),W,.3,trim=.9);pbox(o,(s*33,-41,-.6),(1,5.4,6.4),A,.12);pbox(o,(s*27,-55,0),(6,14,9),W,.4,trim=.86)
        # động cơ tầng
        for j,(x,y,z,l) in enumerate(((25,-64,8,15),(28,-66,-1.4,17),(23,-66,-10,14))):
            e=joint(f'Engine_{side(s)}{j}',(s*x,y,z));box(e,(s*x,y,z),(12,l,8),M,.6,cut=.3);box(e,(s*x,y+1,z+3.4),(10.6,l*.8,2.4),A if j<2 else P,.3,trim=.86);box(e,(s*(x+6.1),y+1,z),(.5,l*.62,3.2),D,0)
            for dz in (-.8,.8):box(e,(s*(x+6.3),y+1,z+dz),(.4,l*.55,.95),L,0);box(e,(s*x,y-l/2-.1,z+dz),(8.4,.5,1),L,0)
            marker(f'Exhaust_{side(s)}{j}',(s*x,y-l/2-2,z),e)
        # bệ nâng hông
        for y,w in ((26,11),(-4,11),(-30,9),(-48,8)):
            pbox(o,(s*21,y,-14),(13,w*1.5,4.4),M,.4,trim=.8);disk(o,(s*21,y,-17),w*.62,2.6,D,Z,8);
            for m3 in (out(s),FWD):
                n_=m3@V(Z);box(o,V((s*21,y,-16.4))+n_*w*.6,(w*.62,.9,.5),L,0,m3)
    lift(o,(0,34,-14.6),11,6,M,W);box(o,(0,45,-17.6),(12,.6,1.1),L,0);pbox(o,(0,20,-14),(26,40,4),M,.4,trim=.86);pbox(o,(0,42,-12.6),(16,12,5),W,.3,trim=.8);pbox(o,(0,-22,-13.4),(24,46,4),D,.4,trim=.86)
    # boong
    for s in S:box(o,(s*9,2,4.75),(.4,50,.12),T,0);box(o,(s*21,-4,4.75),(.35,60,.12),T,0)
    box(o,(0,18,4.75),(30,.4,.12),T,0);box(o,(0,-8,4.75),(18,.4,.12),T,0)
    for x,y in ((16,33),(-16,33),(12,-12),(-12,-12),(18,-20),(-18,-20)):pbox(o,(x,y,5.6),(5,5,1.8),W,.25,trim=.8)
    # đài chỉ huy bậc thang
    b=joint('Bridge',(0,-32,6));slab(b,0,-34,4.4,8,52,38,44,32,W,.4,.34);z=tier(b,0,-32,7.6,37,27,4.4,22,M,W,.4,1.2,1.1);z=tier(b,0,-33,z,28,20,4,18,M,W,.4,1.1,1.14);z=tier(b,0,-34,z,18,13,3.4,11,M,P,.38,1.0,1.14)
    for s in S:
        pbox(b,(s*17,-25,11),(9,12,6),P,.4,trim=.72);path(b,[(s*20,-19.6,8.4),(s*17,-20.6,13.8)],3,A,1.4);wins(b,(s*21.4,-30,9),face(s,0,.3),7,6,1)
        loft(b,[[(s*7+a,y,zz) for a,y in ((-w,ya),(w,ya),(w,yb),(-w,yb))] for w,ya,yb,zz in ((1.6,-44,-56,12),(1.1,-50,-58,24))],A,.2);path(b,[(s*7,-57,12),(s*7,-58.4,24)],1.2,P,2.2)
    disk(b,(0,-34,z+4),1.6,8,M,Z,8);slab(b,0,-34,z+5,z+7,5,5,4,4,P);mast(b,0,-34,z+8,8,.34)
    for x,y,h in ((-6,-30,7),(5,-31,8),(-4,-38,5)):mast(b,x,y,z,h,.28)
    c=joint('Core',(0,34,-20));disk(c,(0,34,-21),6,1.2,O,Z,16);disk(c,(0,34,-21.6),3.4,1,N,Z,12);marker('FX_Core',(0,34,-23),c)
    # ba cổ và đầu pháo
    def neck(n,bs,hd,mid,yaw,k):
        bs,hd,mid=V(bs),V(hd),V(mid);nk=joint('Neck_'+n,bs,turn=(-8,0,-6 if hd.x>0 else 6 if hd.x<0 else 0))
        pbox(nk,bs+V((0,0,.6)),(11,11,6),W,.5,trim=.8);pbox(nk,bs+V((0,5.4,0)),(5.6,2,6.4),A,.2);
        d1=(mid-bs);d2=(hd-V((0,0,7.5*k))-mid)
        def fr(d):
            d=d.normalized();y_=V((0,1,0));u=y_.cross(d).normalized();return K.axes(u,d.cross(u),d)
        for a,d,m,segs in ((bs,d1,fr(d1),((.24,W),(.52,A if n!='M' else W),(.82,P))),(mid,d2,fr(d2),((.26,A if n=='M' else P),(.62,W),(.94,P)))):
            box(nk,a+d*.5,(5.4,5.0,d.length+3),M,.3,m)
            for t,cc in segs:box(nk,a+d*t+m@V((0,.7,0)),(7.0,6.4,d.length*.2),cc,.35,m,cut=.2)
            for s in S:
                p0,p1=a+m@V((s*4.4,-3.4,1)),a+d*.95+m@V((s*4.0,-3.4,0));beam(nk,p0,p1,1.1,W);beam(nk,p0,p0+(p1-p0)*.45,1.9,M,1.9,.1)
        disk(nk,mid,3.6,9.4,M,X,14)
        if q(1):ring(nk,mid,2.7,.6,10,T,X,14)
        h=joint('Head_'+n,hd,nk,(6,0,-14 if n=='M' else 10 if hd.x>0 else -10));mz=Matrix.Rotation(radians(yaw),3,'Z');f=lambda x,y,z:hd+mz@V((x*k,y*k,z*k));bx=lambda c_,sz,cc,b_=.25,m=None,**kw:box(h,f(*c_),tuple(a*k for a in sz),cc,b_*k,mz@(m or I),**kw)
        disk(h,f(0,-3,-7.4),3.4*k,11*k,M,mz@V(X),14);ring(h,f(0,-3,-7.4),2.4*k,.6*k,11.6*k,T,mz@V(X),14);bx((0,-3,-6),(6,8,5),D)
        bx((0,-1,0),(10,20,11),M,.4);bx((0,-10,.5),(12,6,9),P,.4)
        # khe đỏ thẳng đứng ở mặt trước
        bx((0,9.2,-.4),(6.6,1.4,11.6),D,.2);
        for s in S:bx((s*2.8,9.9,-.4),(1.2,1.4,11.6),B,.1);bx((s*1.05,9.95,-.4),(.5,.6,9.6),O,0)
        bx((0,10.1,-.4),(3.6,.9,10.6),L,0);bx((0,10.5,-.4),(1.3,.5,9.6),N,0)
        # vỏ giáp trên, má, hàm
        def pl(pts,x0,x1,cc):loft(h,[[f(x,y,z) for y,z in pts] for x in (x0,x1)],cc,.25*k)
        pl([(11.6,3.4),(10.4,7),(4,8.6),(-9,7),(-12,4.2),(-4,4)],-6.4,6.4,W);pl([(9,7.4),(2,9.6),(-6,9),(-8,7)],-3.4,3.4,M)
        for s in S:
            pl([(12.4,4.6),(11.4,7),(5,7.4),(-2,4.6),(-11,4.4),(-12.6,1.4),(-3,.6),(4,3.6)],s*5.2,s*7.6,W)
            pl([(10.8,-2),(11.6,-6),(8.4,-8.4),(3,-7.4),(1,-4.8),(4.5,-4.4),(6.6,-2)],s*4.4,s*7.2,W);pl([(11,4),(11.4,-1),(10,-1),(9.6,4)],s*3.6,s*6.4,P)
            bx((s*6.2,-6,-1),(1.6,9,4.4),A);
            for i in range(3):bx((s*7.05,-3.6-i*2,-.8),(.4,1,2.4),L,0)
            bx((s*5.6,3,-.6),(1.2,5,4),D,.1)
        loft(h,[[f(a,y,zz) for a,y in ((-w,ya),(w,ya),(w,yb),(-w,yb))] for w,ya,yb,zz in ((1,-6,-12,7),(.7,-9.6,-13.4,13))],A,.15);bx((0,-12.4,9.4),(1.6,1,5),P)
        for x,y,hh in ((-2.4,-1,8),(1.8,-3,13),(3,1,5)):
            disk(h,f(x,y,8+hh*.25),.6*k,hh*.5*k,M,Z,8);disk(h,f(x,y,8+hh*.6),.28*k,hh*.8*k,M,Z,6)
        marker('Laser_'+n,f(0,12,-.4),h)
    neck('M',(0,47.5,6.5),(0,51,46),(0,47,25),-8,.86);neck('R',(14,45,6),(38,51,33),(25,45,18),-8,.76);neck('L',(-14,45,6),(-35,49,33),(-24,45,18),-8,.8);end((0,-4,6))

def aegis():
    o='Hull';hx=lambda r,z,ky=1:[(r*cos(radians(a)),ky*r*sin(radians(a)),z) for a in (12,48,72,108,132,168,192,228,252,288,312,348)]
    loft(o,[hx(47,9),hx(50,7),hx(50,2),hx(44,-5),hx(36,-10),hx(30,-13)],lambda j,i:R if i<0 and j==0 else [W,P,W,M,M][min(j,4)] if i>=0 else D,.35)
    for i in range(12):  # sọc brass
        a=radians(12+30*i);
        if i%2:box(o,(44*cos(a),44*sin(a),-5.4),(8,5,4),A if 0 else B,.3,rot(Z,degrees(a)))
    if q(1):
        for r_ in (20,34):
            for i in range(12):
                a,b=radians(30*i),radians(30*i+30);beam(o,(r_*cos(a),r_*sin(a),9.05),(r_*cos(b),r_*sin(b),9.05),.35,T,.12)
        for x in (-14,0,14):
            for y0,y1 in ((22,44),(-46,-28)):box(o,(x,(y0+y1)/2,9.05),(.35,y1-y0,.12),T,0)
    # mũi tàu
    def nz(y,w,zt,zm,zb,k=.55):return [(-w*k,y,zt),(w*k,y,zt),(w,y,zm),(w*.8,y,zb),(-w*.8,y,zb),(-w,y,zm)]
    loft(o,[nz(75,7,-3,-5,-8,.8),nz(70,12,1.4,-3,-11,.62),nz(56,20,6.6,1,-14,.6),nz(44,25,9.2,2,-15,.6),nz(30,28,9,2,-15)],lambda j,i:W if i<0 or i in (0,3) else P if j>0 and i in (1,5) else W,.4)
    loft(o,[[(-w,y,zt),(w,y,zt),(w*.7,y,zb),(-w*.7,y,zb)] for y,w,zt,zb in ((76,7.4,-5.4,-9.6),(70,12.2,-4.6,-13.4),(56,20.4,-3,-16),(44,24,-3,-16))],P,.3);box(o,(0,74.6,-6.4),(7,1.8,1.9),D,.1);box(o,(0,75.5,-6.4),(5.8,.6,1.1),L,0)
    m=K.axes((1,0,0),V((0,-13,6)).normalized(),V((0,6,13)).normalized());poly(o,[(-3.2,-5),(3.2,-5),(5.6,6),(-5.6,6)],0,.7,P,.06,m,(0,62.6,4.5));poly(o,[(-2,0),(2,0),(4,9),(1.4,9),(0,7),(-1.4,9),(-4,9)],0,.7,P,.06,K.axes((1,0,0),(0,-.99,.14),(0,.14,.99)),(0,56,8.6))
    for s in S:
        def strip(ys,off,a,b,c):loft(o,[[(s*(w_-3),y,zm+a),(s*(w_+off),y,zm+a-.5),(s*(w_+off),y,zm+b+.5),(s*(w_-3),y,zm+b)] for y,w_,zm in ys],c,.3)
        strip(((71,11.4,-3),(56,20,1),(46,24.2,2)),1.2,2.6,-1.6,W);strip(((66,14.6,-2),(56,20,1),(38,26.4,2)),.7,-1.4,-6.4,P);strip(((58,18.4,.6),(48,22.6,1.8),(36,26,2)),1.5,-6,-11.6,W);strip(((43,25,2),(34,28.4,2)),1.6,3,-5.6,W)
        beam(o,(s*11.6,70,-7),(s*14.6,61,-3),.9,L);pbox(o,(s*18,38,10.6),(10,14,3),W,.4,trim=.84);pbox(o,(s*17.4,40,12.4),(5,6,.8),P,.1);wins(o,(s*22.4,50,-7.6),face(s*.9,.44),7,5,1)
        pbox(o,(s*24,33,-3),(8,12,7),W,.5,trim=.8);pbox(o,(s*22,26,-8),(10,16,5),P,.4)
    b=joint('Bridge',(0,39,12));slab(b,0,40,9,12.4,24,20,20,15,W,.4,.32);z=tier(b,0,40,12,17,14,4.6,13,W,W,.36,1.3,1.1);z=tier(b,0,40,z-.2,11,9.6,2.6,9,W,W,.36,.8,1.1);slab(b,0,40,z,z+2.4,5,5,3,3,W);
    disk(b,(0,40,z+6),.9,8,W,Z,8);disk(b,(0,40,z+12.4),.4,7,W,Z,6);box(b,(0,40,z+9.6),(5,.6,.6),W,.05);pbox(b,(3.4,37,z+2),(1.4,2.4,5),W,.2,trim=.5)
    for s in S:disk(b,(s*7,36,17.4),.5,4,M,Z,8);orb(b,(s*7,36,20.4),1.8,W);pbox(b,(s*10,38,14),(5,8,4),W,.4,trim=.7);wins(b,(s*9.6,42.2,14.4),face(0,1,.3),3,3,1)
    # thành trung tâm
    t=joint('Citadel',(0,-14,12));y=-16;slab(t,0,y,9,13,56,42,52,38,P,.4,.34);slab(t,0,y,13,14.6,54,40,48,34,W,.4,.34)
    for nx,ny,off,w in ((0,1,20.9,30),(.7,.7,24.6,13),(-.7,.7,24.6,13),(1,0,27.9,13),(-1,0,27.9,13)):wins(t,(nx*off,y+ny*off*(1 if nx==0 else .82 if ny else 1),11),face(nx,ny),w,int(w*.7),1.5)
    slab(t,0,y,14.4,19,40,30,31,23,W,.4,.34)
    for s in S:
        m=K.axes((1,0,0),V((0,-4,5.2)).normalized(),V((0,5.2,4)).normalized());poly(t,[(-4.6,-3),(4.6,-3),(3.6,2.6),(-3.6,2.6)],.3,.6,P,.06,m,(s*6.4,y+13.4,16.8));m=face(s,0,.96);poly(t,[(-7,-3),(7,-3),(5,2.8),(-5,2.8)],.3,.6,P,.06,m,(s*18,y,16.8))
        pbox(t,(s*21,-5,14.2),(8,12,4),W,.4,trim=.8);disk(t,(s*21,-5,19),1.3,8,W,Z,8);disk(t,(s*21,-5,25),.5,6,B,Z,6)
    pbox(t,(0,y+14.6,16.6),(4,3,6),B,.2,trim=.8);z=tier(t,0,y,18.9,28,22,4,18,M,W,.36,1.5,1.06);slab(t,0,y,z,z+3,21,17,15,12,P,.3,.34);slab(t,0,y,z+2.8,z+3.8,16,13,15,12,W,.2,.34);z+=3.8
    for x,yy,w,h in ((0,0,4,12),(3,.6,3.4,18),(-3,0,3,14),(0,-3,4,10),(5.4,1,2.4,8),(-5.4,1,2.4,8)):slab(t,x,y+yy,z-1,z+h*.6,w,w,w*.8,w*.8,W,.15,.25);slab(t,x,y+yy,z+h*.6,z+h,w*.7,w*.7,w*.15,w*.15,W,.05,.25)
    box(t,(0,y+2.2,z+4),(1.4,.5,8),L,0)
    for a in range(6):
        x,yy=9.6*cos(radians(60*a)),7.6*sin(radians(60*a));slab(t,x,y+yy,z-5,z+1,2,2,1.6,1.6,W);disk(t,(x,y+yy,z+4),.45,6,B,Z,6)
    for x,yy in ((26,14),(-26,14),(30,-34),(-30,-34),(16,28),(-16,28)):pbox(o,(x,yy,10.6),(9,4,3),W,.3,trim=.86);wins(o,(x,yy+2.1,10.4),FWD,6,4,.8)
    box(o,(-8,26,10.2),(22,2.2,2.2),W,.2,rot(Z,-24));slab(o,-17,30,9,14,4,4,3,3,W)
    # sáu khiên, tay đòn đồng
    for n,ang,rr,zc,tl in (('R0',30,60,4,1),('R1',-8,63,6,1),('R2',-52,62,9,1),('L0',150,60,4,1),('L1',188,63,6,1),('L2',232,62,9,1)):
        a=radians(ang);nx,ny=cos(a),sin(a);c=V((nx*rr,ny*rr,zc));m=face(nx,ny,-.02);g=joint('Shield_'+n,c,travel=(nx*7,ny*7,0))
        pts=[(-13,-22.5),(9,-22.5),(21.5,-11),(23,9),(13,22.5),(-9,22.5),(-22,11),(-22.5,-9)]
        cx=lambda k,kx=None:[(x*k,yy*k) for x,yy in pts]
        # viền ngà vát, nẹp ngọc, mặt cobalt lõm hai phía
        loft(g,[[at(c,m,(x*k,yy*k,d)) for x,yy in pts] for k,d in ((.86,-3),(1,-1.7),(1,1.7),(.86,3))],W,.3)
        for sg in S:
            poly(g,cx(.85),sg*3.02,.3,A,0,m,c);poly(g,cx(.765),sg*3.2,.4,P,0,m,c)
            for p0,p1 in ((0,1),(4,5)):  # khe giữa nẹp ngọc
                xm=(pts[p0][0]+pts[p1][0])/2*.81;ym=pts[p0][1]*.81;box(g,at(c,m,(xm+5,ym,sg*3.3)),(4,4,.5),P,0,m)
            if q(1):
                rh=2.75;cells=[(x*rh*3/2,(yy+(x%2)*.5)*rh*3**.5) for x in range(-3,4) for yy in range(-3,4)]
                seen=set()
                for hx_,hy in cells:
                    if hypot(hx_,hy)>9.6:continue
                    cc=[(hx_+rh*cos(radians(60*i)),hy+rh*sin(radians(60*i))) for i in range(6)]
                    for i in range(6):
                        p0,p1=cc[i],cc[(i+1)%6];key=tuple(sorted((tuple(round(v,1) for v in p0),tuple(round(v,1) for v in p1))))
                        if key in seen:continue
                        seen.add(key);beam(g,at(c,m,(*p0,sg*3.45)),at(c,m,(*p1,sg*3.45)),.38,L,.16)
        for dz in (13,-13):
            for sd in S:
                p0=at(c,m,(sd*13,dz,-3.4));p1=V((nx*(rr-14),ny*(rr-14),2+dz*.5))+m@V((sd*11,0,0));e=p0+V((-nx*5,-ny*5,-dz*.12))
                disk(g,e,2.6,5.6,B,m@V(X),12);beam(o,p1,e+(e-p1).normalized()*3.6,4.6,B,4.4,.4);box(g,p0,(6.4,8,3),B,.3,m);disk(o,p1,2.8,6,B,m@V(X),12)
        for sd in S:
            p=V((nx*(rr-9),ny*(rr-9),4))+m@V((sd*13,0,0));disk(o,p,2.3,13,D,Z,12)
            for i in range(5 if q(1) else 1):disk(o,p+V((0,0,(i-2)*2.3 if q(1) else 0)),2.55,1.5 if q(1) else 11,L,Z,12)
            box(o,p+V((-nx*3,-ny*3,0)),(5,5,14),M,.3,rot(Z,ang))
        marker('FX_Shield_'+n,at(c,m,(0,0,5)),g)
    # bụng nhiều tầng
    roundpart(o,(0,6,-13),[(-18,14),(-12,22),(-7,25),(0,28)],lambda j,i:[M,W,W][j] if i>=0 else M,Z,16);roundpart(o,(0,6,-13),[(-9,25),(-7.4,25.6)],B,Z,16)
    lift(o,(0,6,-30),20,8,M,B,n=20)
    for x,yy,r_ in ((23,36,9.4),(-23,36,9.4),(26,-14,9.4),(-26,-14,9.4),(16,-40,8.4),(-16,-40,8.4)):roundpart(o,(x,yy,-10),[(-8,r_),(0,r_*1.3)],D,Z,14);lift(o,(x,yy,-17),r_,5,M,B)
    c=joint('Core',(0,6,-38));disk(c,(0,6,-38.6),6,1.4,L,Z,18);disk(c,(0,6,-39.4),3,1,N,Z,14);marker('FX_Core',(0,6,-41),c);end((0,0,8))

def kraken():
    o='Hull'
    def sec(y,w,zt,zm,zl,zb,k=.45):return [(-w,y,zt),(w,y,zt),(w+2.4,y,zm),(w+1.4,y,zl),(w*k,y,zb),(-w*k,y,zb),(-w-1.4,y,zl),(-w-2.4,y,zm)]
    loft(o,[sec(41,17,9,5,-3,-7),sec(36,20.6,10.5,6,-4,-11),sec(24,25.4,11,6,-5,-15.6),(sec(0,27,11,6,-5.4,-19)),sec(-26,26,12,6,-5,-17),sec(-44,20,13,6,-3,-12),sec(-54,16,13,6,-1,-8)],lambda j,i:(R if i==0 else P if i in (1,2,6,7) else M) if i>=0 else P,.35)
    # tấm vỏ hông có dãy cửa sổ
    for s in S:
        for (y0,x0),(y1,x1) in (((22,27.6),(8,29)),((6,29.2),(-10,29.2)),((-12,29.2),(-26,28.2)),((-28,27.8),(-42,22.6))):
            d=V((s*(x1-x0),y1-y0,0));ln=d.length;c=V((s*(x0+x1)/2,(y0+y1)/2,0));n=V((s*abs(d.y),-d.x*s*(1 if d.y<0 else -1),0)).normalized();n=V((s*abs(n.x),n.y,0));m=face(n.x,n.y)
            box(o,c+V((0,0,8.2))+n*.3,(ln*.96,4.4,2.2),P,.3,m@rot(X,-26));wins(o,c+V((0,0,3.6))+n*.2,m,ln*.8,int(ln*.9),1.0);box(o,c+V((0,0,-1.8))+n*.4,(ln*.95,5.6,1.8),P,.3,m@rot(X,14))
        pbox(o,(s*28.8,7,6),(2.4,3.2,11),A,.25);pbox(o,(s*25,-27,14),(3,3,2),A,.2)
        loft(o,[[(s*(x+dx),y,z) for x,z in ((17,14.6),(25,13),(30.4,7),(28,-6),(22,-10),(20,0))] for y,dx in ((-37,-1),(-43,-4))],A,.4)   # đai đỏ đuôi
        if q(1):path(o,[(s*25,22,12.4),(s*26.4,0,12.4),(s*25.4,-26,13)],.25,T,.25);[box(o,(s*26,y,11.8),(.25,.25,1.6),T,0) for y in range(-24,22,5)]
        for y in (30,14,-20):beam(o,(s*22,y,-6),(s*10,y-2,-17),3,P,1.6,.2)
        for y in (28,-30):box(o,(s*17,y,-12.4),(1,8,1.2),L,0,rot(Y,s*42))
    for s in S:
        for z,h_,c_,tl in ((7.4,4,P,-10),(-.6,6,P,12)):m=face(s*.92,.36);box(o,(s*26.2,30,z),(13,h_,2.4),c_,.3,m@rot(X,tl))
        wins(o,(s*26.6,30,3.4),face(s*.92,.36),10,9,1.1)
    for x in (-8,8):box(o,(x,30,-13.6),(8,2,2),L,0,rot(X,-20))
    roundpart(o,(0,2,-17),[(-6,9),(-3,16),(0,20)],lambda j,i:[A,P][j] if i>=0 else M,Z,14)
    # mũi phá băng đỏ sọc trắng
    def bw(x0,x1,c,b=.3,e=0):loft(o,[[(x,y+e,z+e*.4) for y,z in ((59-abs(x)*.42,9.4),(54-abs(x)*.42,11.6),(36,13),(34,-7),(48-abs(x)*.5,-6))] for x in (x0,x1)],c,b)
    bw(-13,-5,A);bw(-5,5,A);bw(5,13,A);bw(-4,4,W,.1,.35)
    for s in S:
        bw(s*13,s*22,A);loft(o,[[(s*x,y,z) for y,z in ((57.2-x*.42,10.7),(54.2-x*.42,12.5),(41,13.5),(41,11.4))] for x in (5.4,12.6)],W,.1);loft(o,[[(s*x,y,z) for y,z in ((57.2-x*.42,10.7),(54.2-x*.42,12.5),(41,13.5),(41,11.4))] for x in (14,21)],W,.1)
        m=face(s*.4,.92);wins(o,(s*17.4,50.6,6.4),m,6,1,1.4,D,D);box(o,(s*17,46.2,-1.4),(8,5,1.4),D,.2,m);box(o,(s*17,46.9,-.4),(5,1.4,1),M,.1,m)
    # đài chỉ huy bề ngang
    b=joint('Bridge',(0,26,12));slab(b,0,24,11,14.4,46,24,44,22,P,.4,.3);wins(b,(0,36.2,12.9),FWD,26,24,.9);z=tier(b,0,24,14.2,46,23,4.6,30,M,P,.3,1.2,1.12);slab(b,0,24,z,z+1,46,23,40,18,W,.2,.3);z=tier(b,0,23,z+.4,34,17,3.2,20,M,P,.3,1.0,1.06);slab(b,0,23,z,z+1.6,24,12,20,10,M,.2,.3)
    disk(b,(3,22,z+2.4),2.4,3,M,Z,12);orb(b,(3,22,z+6),4.4,W);pbox(b,(-7,20,z+2.4),(5,6,5),P,.3,trim=.7);disk(b,(-7,20,z+8),.8,9,M,Z,8);box(b,(-7,20,z+9),(5.6,.7,.7),M,.05);box(b,(-7,20,z+6),(7.6,2.6,.8),M,.1);mast(b,-7,20,z+11,4,.3);orb(b,(-3.4,17,z+3.6),1.9,W)
    for i,(x,y) in enumerate(((13,26),(9,20),(16,18),(-14,24))):mast(b,x,y,z-1,6+i*2%5,.26);pbox(b,(x-1.6,y,z),(2.4,2.4,2),A if i%2 else M,.15)
    for s in S:pbox(b,(s*19,9,14),(8,10,6),P,.4,trim=.75);pbox(b,(s*15,6,16),(5,6,5),A if s<0 else M,.3,trim=.8)
    # boong hàng: tời, thùng, cần cẩu
    def crate(x,y,w,d,h,c):pbox(o,(x,y,10.9+h/2),(w,d,h),c,.15);[box(o,(x+k*w*.3,y,11.0+h/2),(.35,d*1.04,h*1.04),M,0) for k in S]
    def winch(x,y,c1,c2):
        disk(o,(x,y,15.4),2.6,6,W,X,16);[disk(o,(x+k*3.4,y,15.4),3.7,.9,c1 if k<0 else c2,X,18) for k in S];[pbox(o,(x+k*4.8,y,13.4),(1.6,4,3.6),A,.15) for k in S]
    winch(-18,11,T,A);winch(-9,4,T,T);crate(-20,-8,5,4,3.4,W);crate(-15,-17,6,5,3.2,T);crate(-21,-19,4,4,3,T);crate(10,-2,6,5,3.4,W);crate(16,-14,5,6,3.6,T);crate(4,6,8,5,4,M)
    for x,y in ((6,-18),(-22,2),(19,0)):pbox(o,(x,y,12.3),(4,4,3),M,.2,trim=.7);mast(o,x,y,13.6,5,.24)
    box(o,(-2,-10,12.0),(20,.4,.12),T,0);ring(o,(-4,-14,12.0),7,.4,.14,T,Z,24)
    cr=joint('Crane',(-2,-30,13),turn=(0,0,40));disk(cr,(-2,-30,13.4),4,2.6,A,Z,12);pbox(cr,(-2,-30,17),(6,6,6),A,.3,trim=.8);pbox(cr,(-4.6,-30,20.6),(4,5,6),A,.3);disk(cr,(-2,-30,20),2,7,M,Y,12)
    a0,a1,a2=V((-3,-30,22)),V((-17,-28,29.6)),V((-22,-27.4,28));beam(cr,a0,a1,2.4,A,2.4,.2);beam(cr,a0+V((-1,0,-3)),a0+(a1-a0)*.6,1.1,M);beam(cr,a1,a2,2.2,A,2,.2);disk(cr,a1,1.7,3,M,Y,10);disk(cr,(-22,-27.4,24.8),.25,5,M,Z,6);disk(cr,(-22,-27.4,22),1.1,1.4,M,Z,8)
    for i in range(4):
        d=V((cos(i*pi/2),sin(i*pi/2),0));beam(cr,V((-22,-27.4,21.6)),V((-22,-27.4,20.6))+d*2.1,.55,M);beam(cr,V((-22,-27.4,20.6))+d*2.1,V((-22,-27.4,18.6))+d*1.1,.45,M)
    # đuôi, vây, động cơ
    pbox(o,(0,-52,11),(34,20,12),P,.5,trim=.84)
    for s in S:
        for j,(x,y,z,c1,h) in enumerate(((8,-46,16,P,9),(15,-47,15,A,11))):loft(o,[[(s*x+a,yy,zz) for a,yy in ((-w,ya),(w,ya),(w,yb),(-w,yb))] for w,ya,yb,zz in ((2,y+6,y-6,z),(1.3,y,y-8,z+h))],c1,.3)
        engine(side(s)+'0',(s*21,-62,3),8,19,cols=(M,P,P,D),axis=(s*.22,-1,0));engine(side(s)+'1',(s*13,-62,16.5),6.8,17,cols=(M,P,P,D),axis=(s*.22,-1,.03));engine(side(s)+'2',(s*10,-58,-6),5,13,cols=(M,P,P,D));pbox(o,(s*17,-52,3),(12,14,12),P,.4,trim=.85)
    # tám tay máy
    def arm(n,sh,pts,k):
        s=1 if sh[0]>0 else -1;p=[V((s*abs(sh[0]),sh[1],sh[2]))]
        for dx,dy,dz in pts:p.append(p[-1]+V((s*dx,dy,dz)))
        def fr(a,b):
            d=(b-a).normalized();u=V((0,0,1)).cross(d).normalized();return K.axes(u,d.cross(u),d),d
        par='Hull';box('Hull',p[0]-V((s*2,0,-1)),(9*k,11*k,9*k),A,.6*k,rot(Y,s*24),trim=.8)
        for i in range(3):
            m,d=fr(p[i],p[i+1]);L_=(p[i+1]-p[i]).length;j=joint(f'Arm_{n}_{i}',p[i],par,((0,s*8,0),(0,s*-12,0),(0,s*10,0))[i],weak=i==0);par=j;w=(5.4,4.9,4.4)[i]*k
            u=m@V(X);disk(j,p[i],w*.7,w*1.5,A,u,14);disk(j,p[i],w*.42,w*1.66,M,u,12);box(j,p[i]+d*w*.35,(w*1.35,w*1.2,w*1.3),A,.5*k,m,cut=.24,trim=.86)
            box(j,(p[i]+p[i+1])/2,(w*.7,w*.7,L_),D,.2,m)
            if i<2:
                box(j,p[i]+d*L_*.55,(w*1.12,w*1.2,L_*.5),P,.45*k,m,cut=.24,trim=.92)
                for sd in S:beam(j,p[i]+d*w*.6+u*sd*w*.55+m@V((0,w*.5,0)),p[i]+d*L_*.95+u*sd*w*.45+m@V((0,w*.4,0)),w*.17,B)
                if i==1:box(j,p[i]+d*L_*.72,(w*1.18,w*1.26,L_*.07),T,.05,m)
            else:
                e=p[3];box(j,e,(w*1.1,w*1.1,w*1.1),M,.4*k,m)
                for t in range(3 if k<.9 else 2):   # càng kẹp cam
                    an=t*tau/(3 if k<.9 else 2);dr=u*cos(an)+(m@V(Y))*sin(an);r0=w*1.0
                    q0,q1,q2,q3=e+dr*r0*.4,e+dr*r0*1.35+d*w*.25,e+dr*r0*1.5+d*w*1.3,e+dr*r0*.55+d*w*2.5
                    beam(j,q0,q1,w*.62,M,w*.62,.2);md=K.basis(d)
                    side_=d.cross(dr).normalized()
                    def rg(c_,a_,b_):return [c_+dr*a_+side_*b_,c_-dr*a_+side_*b_,c_-dr*a_-side_*b_,c_+dr*a_-side_*b_]
                    loft(j,[rg(q1,w*.36,w*.3),rg((q1+q2)/2+dr*w*.12,w*.42,w*.3),rg(q2,w*.36,w*.26),rg(q3,w*.05,w*.06)],C,.1)
                marker(f'FX_Arm_{n}',e+d*w*2,j)
    for s in S:
        n=side(s);sg=s
        arm(n+'0',(s*22,37,-6),((14,11,-6),(14,13,-11),(3,4,-8)),1.15);arm(n+'1',(s*26,11,-7),((14,1,-5),(11,0,-9),(1,-1,-8)),.85)
        arm(n+'2',(s*26,-9,-6),((19,-2,-5),(22,-3,-11),(6,-1,-9)),1.15);arm(n+'3',(s*21,-36,-4),((17,-9,-3),(16,-9,-3),(5,-3,-6)),.82)
    c=joint('Core',(0,2,-23));disk(c,(0,2,-23.4),6,1.6,O,Z,16);disk(c,(0,2,-24.2),3.4,1,N,Z,12);marker('FX_Core',(0,2,-26),c);end((0,0,2))
