"""Tempest, Hive Queen, Eclipse, Chronos theo ảnh concept."""
from boss_kit import *

def tempest():
    o='Hull';up=lambda a:(sin(radians(a)),cos(radians(a)))   # góc đo từ mũi (+Y), chiều dương về +X
    n=48;st=[]
    def sect(a):
        x,y=up(a);f=max(0,cos(radians(a)));back=max(0,-cos(radians(a)));ro=77-back*7;t=1-.25*back
        return [(x*r_,y*r_,z) for r_,z in ((46,7),(48.5,9.4),(63,9.4),(66,8),(ro,-1*t),(ro-3,-6),(66,-13*t),(54,-15*t),(47,-9))]
    def mat(j,i):
        a=(j+.5)*360/n;a=a if a<180 else a-360
        if i==1:return R
        if i in (0,2):return W
        if i==3:
            if abs(a)>128:return M
            return P if (int((abs(a)+4)//15)%2==1) else W
        return M if i in (4,5,8) else D
    loft(o,[sect(j*360/n) for j in range(n)],mat,.25,True)
    # dấu vạch đường băng, lan can trong
    for j in range(36):
        a=j*10+5;x,y=up(a);m=rot(Z,-a)
        if j%2==0:box(o,(x*55,y*55,9.5),(5,.4,.14),T,0,m)
        if q(1):box(o,(x*61.6,y*61.6,9.5),(9,.3,.12),T,0,m)
        if j%3==1:pbox(o,(x*64.5,y*64.5,10.2),(4.6,3,2),W,.25,m=m,trim=.75)
    # nanh giáp ôm sườn và đèn tím giữa các nanh
    for s in S:
        for k_,a in enumerate((38,52,66,79,91,102,112,121)):
            x,y=up(s*a);t=V((y,-x,0));r_=V((x,y,0));k=1.12-.05*k_
            def rg(rad,z,wt,th):c=r_*rad+V((0,0,z));return [c+t*wt-r_*th,c+t*wt+r_*th,c-t*wt+r_*th,c-t*wt-r_*th]
            loft(o,[rg(67.5,8.6,5.4*k,2),rg(75,4.4,5.4*k,2.2),rg(80,-4,4.8*k,2.2),rg(79.5,-13*k,3.2*k,1.7),rg(74.5,-22*k,.4,.4)],lambda j,i:P if j<2 and k_%2==0 else W,.3)
        for a in (31,45,59,73,85,97,107,117):
            x,y=up(s*a);m=face(x,y,-.25);Rr=74.6 if a<110 else 72;box(o,(x*Rr,y*Rr,-5.5),(9,6,2),D,.2,m)
            for dz in (-1.2,.8):box(o,at((x*Rr,y*Rr,-5.5),m,(0,dz,1.1)),(7,.9,.3),L,0,m)
        for a in (29,143,165):
            x,y=up(s*a);wins(o,(x*45.9,y*45.9,1.5),face(-x,-y),12,8,2.4,D,H)
    for a in range(-160,200,20):x,y=up(a);pbox(o,(x*57,y*57,-14),(12,10,6),M if a%40 else D,.4,m=rot(Z,-a),trim=1)
    # mũi nêm bọc bạc, sống giữa chàm
    def wg(y,w,zt,zb,k):return [(-w*k,y,zt),(w*k,y,zt),(w,y,zt-5),(w*.72,y,zb),(-w*.72,y,zb),(-w,y,zt-5)]
    loft(o,[wg(89,5,4,-16,.7),wg(85,12,6.6,-16,.7),wg(73,27,10.6,-13.4,.76),wg(60,38,12,-10,.8),wg(46,30,11,-11,.78)],W,.5)
    loft(o,[[(x*w,y,z) for x,y,z in ((-1,yb,zt),(1,yb,zt),(1,yf,zt-1),(.7,yf-3,zb),(-.7,yf-3,zb),(-1,yb,zb+3))] for w,yb,yf,zt,zb in ((6.6,62,92,13,-22),)]+[[(x*10,y,z) for x,y,z in ((-1,60,12),(1,60,12),(1,87,3),(.7,83,-18.6),(-.7,83,-18.6),(-1,60,-14))]],P,.35)
    loft(o,[[(x*w,y,z) for x,y in ((-1,yf-8),(-.8,yf),(.8,yf),(1,yf-8))] for z,w,yf in ((7,8,91),(-2,8,93),(-13,5.6,93.4),(-25,1,91.4))],P,.35)
    path(o,[(0,62,13.4),(0,74,12.2),(0,86,7.2)],16,P,2.2,.4)
    for s in S:
        path(o,[(s*15,75,9.4),(s*25,62,8)],7,W,3.4,.4)
        m=face(s*.62,.78,-.2);c=(s*20,75,-6)
        for zz in (1.4,):box(o,c,(17,8.6,3),W,.4,m);box(o,at(c,m,(0,.2,1.6)),(12.4,5,.5),D,.1,m)
        for i in range(5):box(o,at(c,m,(-4.4+i*2.2,.2,2.0)),(1.1,4.2,.4),L,0,m@rot(Z,-18*s))
        c=(s*35,64.5,-4);m=face(s*.42,.9,-.15);box(o,c,(12,7,3),D,.3,m)
        for dz in (-1.2,.6):box(o,at(c,m,(0,dz,1.7)),(7.6,1,.4),L,0,m)
        pbox(o,(s*30,60,-13),(16,9,6),W,.5,m=rot(Z,-s*26),trim=.86);greeble(o,(s*41,62,1),face(s*.5,.86),10,5,9);dock('Bow'+side(s),(s*42,62.5,-2),face(s*.56,.83),12,6.6,5,frame=M,floor=T)
    # sống bụng nhiều tầng
    def kl(y0,y1,w,zt,zb,cc):loft(o,[[(x,y,z) for x,y in ((-ww,y0+d),(ww,y0+d),(ww*.8,y1-d*2),(-ww*.8,y1-d*2))] for z,ww,d in ((zt,w,0),((zt+zb)/2,w*.82,2.5),(zb,w*.3,8))],cc,.4)
    kl(24,74,22,-10,-26,M);kl(32,67,15,-21,-34,W);kl(37,62,9,-30,-39,M)
    for s in S:
        for y,z,w in ((66,-19,8),(52,-20,8)):
            m=face(s*.75,.66,-.5) if y>60 else face(s,.1,-.5);c=V((s*(15 if y>60 else 18),y+(3 if y>60 else 0),z));box(o,c,(w+3,9,2),D,.2,m)
            for i in range(4):box(o,at(c,m,(0,-3+i*2,1.1)),(w*.7,1,.3),L,0,m)
        beam(o,(s*18,48,-11),(s*8,50,-33),3,W,4,.3)
    # đài chỉ huy lệch
    b=joint('Bridge',(13,55,13));x0=11;pbox(b,(x0,55,13.4),(40,24,3.4),W,.4,cut=.3,trim=.9);z=tier(b,x0,55,14.6,38,21,3.6,24,M,W,.32,1.1,1.12);z=tier(b,x0,55,z,28,16,3.4,18,M,W,.32,1.0,1.12);z=tier(b,x0,55,z,16,11,3,10,M,W,.32,.9,1.12)
    for dx in (-1.4,1.6):disk(b,(x0+dx,55,z+3),.7,6.4,M,Z,8);disk(b,(x0+dx,55,z+1),1.2,2,W,Z,8)
    pbox(b,(-10,60,14),(9,10,4),W,.4,trim=.75);greeble(b,(-13,64,12),face(0,1,.4),7,4,12)
    # ba tháp thu lôi, chạc và hồ quang
    for n_,ax,ay,k in (('Mid',30,-46,1.16),('Left',59,-14,.92),('Right',-25,-54,.92)):
        base=V((ax,ay,9));rad=degrees(atan2(ax,ay));t=joint('Spire_'+n_,base,turn=(0,0,10));u=V((cos(radians(33)),sin(radians(33)),0));m=K.axes(u,V(Z).cross(u),Z);p=lambda x,y,z:base+m@V((x*k,y*k,z*k))
        for hh,ww,cc in ((-7,20,M),(-1,17,W)):poly(t,rect(ww*k*.8,ww*k*.72,.3),(hh+3.4)*k,7*k,cc,.4,m,base,.8)
        poly(t,rect(9.4*k,8.6*k,.3),8*k,7*k,M,.4,m,base,.66);poly(t,rect(7*k,6.4*k,.3),12.6*k,2.6*k,W,.3,m,base,.94);poly(t,rect(5.6*k,5*k,.3),14.4*k,1.6*k,M,.2,m,base)
        for a in (0,90,180,270):   # máng dẫn sét chảy xuống boong
            mm=m@rot(Z,a+0);w=2.2*k
            for x in (-2.4,2.4):beam(t,base+mm@V((x*k,6.4*k,12*k)),base+mm@V((x*k*1.3,12.4*k,1.2*k)),1.5*k,P,2.4*k,.2);beam(t,base+mm@V((x*k*1.3,12*k,1.6*k)),base+mm@V((x*k*1.7,16*k,.6)),1.5*k,P,2*k,.2)
            pth=[(0,6.2,12.4),(0,11.6,2.6),(0,16.4,.9)]
            path(t,[base+mm@V(tuple(v*k for v in q_)) for q_ in pth],3.0*k,O,1.6*k);path(t,[base+mm@V((q_[0],q_[1]*k,q_[2]*k+.7*k)) for q_ in pth],1.3*k,N,1.2*k)
            for x in (-7,7):box(t,base+mm@V((x*k,9*k,5*k)),(4*k,6*k,9*k),W if a%180 else M,.4,mm,trim=.6)
        disk(t,p(0,0,20),1.0*k,11*k,D,Z,10)
        for i in range(7 if q(0) else 4):zz=15.8+i*(1.5 if q(0) else 2.6);disk(t,p(0,0,zz),(2.3-.17*i*(1 if q(0) else 1.7))*k,.8*k,L if i%2==0 or not q(0) else N,Z,14)
        disk(t,p(0,0,28),.28*k,5*k,N,Z,6)
        for s in S:
            pr=[(5.0,14.6),(5.8,20),(9.6,26),(9.2,31),(6.2,38.4)];wd=[3.4,3.6,3.9,3.1,.7]
            for (cc,off,yy,dd) in ((W,.9,2.6,0),(P,-.7,2.0,.5)):
                loft(t,[[p(s*(x+off+a*w_*(.5 if cc==W else .42)),y*w_/3.6*yy*.9,z+dd) for a,y in ((-1,-1),(1,-.7),(1,.7),(-1,1))] for (x,z),w_ in zip(pr,wd)],cc,.25)
            if q(1):
                for z in (24,28,31.5):box(t,p(s*(6.6 if z<30 else 7.0),0,z),(1.2*k,.8*k,.7*k),L,0,m)
        arc=joint('Arc_'+n_,p(0,0,31),t,weak=False);r=random.Random(len(n_))
        for z0 in (27.5,31,33.5) if q(1) else (31,):
            pp=[p(x,r.uniform(-.6,.6),z0+r.uniform(-1.3,1.3)) for x in (-7.6,-5,-2.4,0,2.4,5,7.6)];path(arc,pp,.42*k,N if z0>30 else L,.42*k,0)
        marker('FX_Spire_'+n_,p(0,0,32),t)
    # cột phướn bão
    for a,h in ((62,15),(80,17),(-104,18),(-112,14),(150,11),(-160,11),(98,16)):
        x,y=up(a);c=V((x*65,y*65,9));pbox(o,c+V((0,0,1)),(6,6,2.6),M,.3,trim=.7);disk(o,c+V((0,0,h*.5)),.9,h,M,Z,8);disk(o,c+V((0,0,h)),.6,3,W,Z,8);u=V((-cos(radians(33)),-sin(radians(33)),0))
        for z,l in ((h,9),(h-4.6,7)):loft(o,[[c+u*d+V((0,0,z+e))+V((0,yy,0)) for d,e,yy in ((.4,1.2,-.3),(.4,1.2,.3),(.4,-1.6,.3),(.4,-1.6,-.3))],[c+u*l+V((0,0,z+e+1.4))+V((0,yy,0)) for e,yy in ((.25,-.12),(.25,.12),(-.1,.12),(-.1,-.12))]],W,.05)
    c=joint('Core',(0,50,-37));box(c,(0,50,-39),(6,12,2),D,.3);box(c,(0,50,-40.2),(4,9,.7),L,0);box(c,(0,50,-40.7),(1.8,7,.5),N,0);marker('FX_Core',(0,50,-43),c);end((0,0,4))

def hivequeen():
    o='Hull'
    def rg(r_,z,n=12,a0=15):return [(r_*cos(radians(a0+i*360/n)),r_*sin(radians(a0+i*360/n)),z) for i in range(n)]
    loft(o,[rg(38,-9),rg(46,-6),rg(52,0),rg(52,5),rg(47,8.6)],lambda j,i:(R if j else D) if i<0 else [M,P,M,P][j],.4)
    disk(o,(0,0,9),44,.8,R,Z,24)
    # vạch lục giác trên boong
    for x,y,r_ in ((2,24,7),(-14,26,6),(14,12,6),(-20,10,8),(20,28,5),(0,4,9)):
        h=hexring(r_)
        for i in range(6):beam(o,(x+h[i][0],y+h[i][1],9.5),(x+h[(i+1)%6][0],y+h[(i+1)%6][1],9.5),.5,T,.16)
    # tám tầng tổ ong thuôn xuống
    rows=[(40,-9,-19.5,14),(35,-19.5,-29.5,14),(28.6,-29.5,-38,12),(22.6,-38,-45.4,12),(16.6,-45.4,-51.8,10),(11,-51.8,-57,8),(6.4,-57,-61.4,6)]
    for k_,(r_,z0,z1,n) in enumerate(rows):
        r1=rows[k_+1][0] if k_+1<len(rows) else 3.6;a0=(k_%2)*180/n;h=z0-z1
        loft(o,[rg(r1*1.0+1,z1,n*1,a0+180/n),rg((r_+r1)/2+1.2,z1+h*.22,n,a0+180/n),rg(r_,z0-h*.12,n,a0+180/n),rg(r_*.96,z0+.4,n,a0+180/n)],M,.15)
        loft(o,[rg(r_*.98,z0-h*.2,n,a0+180/n),rg(r_*1.045,z0-h*.06,n,a0+180/n),rg(r_*.98,z0+h*.06,n,a0+180/n)],P,.12)
        sl=(r_-(r_+r1)/2)/(h*.75);cr=min(h*.55,2*pi*(r_+r1)/2/n*.5)
        for i in range(n):
            a=radians(a0+i*360/n);rr=((r_+r1)/2+r_)/2*cos(pi/n)+.5;c=V((rr*cos(a),rr*sin(a),(z0+z1)/2+h*.02));m=face(cos(a),sin(a),-sl)
            g=joint(f'Bay_{k_}_{i}',c,weak=False) if k_ in (0,1) and i%3==0 else o
            hx=lambda f:[(cr*f*cos(radians(60*t)),cr*f*sin(radians(60*t))) for t in range(6)]
            L6=[[at(c,m,(x,y,d)) for x,y in hx(f)] for f,d in ((1.04,-1.2),(1.04,1.5),(.82,1.9),(.74,-.6))]
            K.raw(o,[p for r__ in L6 for p in r__],[(j*6+t,j*6+(t+1)%6,(j+1)%4*6+(t+1)%6,(j+1)%4*6+t) for j in range(4) for t in range(6)],[D]*6+[P]*6+[L]*6+[M]*6,.1)
            poly(o,hx(.8),-.8,.5,B,0,m,c)
            if q(1):   # lòng tổ sáng vàng
                poly(o,hx(.52),-.4,.4,O,0,m,c);box(o,at(c,m,(0,-cr*.42,.2)),(cr*1.0,cr*.12,1.2),L,0,m);box(o,at(c,m,(0,cr*.05,.1)),(cr*1.2,cr*.08,.6),T,0,m)
                for x in (-.42,.42):box(o,at(c,m,(cr*x,0,0)),(cr*.08,cr*1.0,.8),T,0,m)
            else:poly(o,hx(.6),-.3,.4,L,0,m,c)
            if q(1) and k_<5:
                a2=a+pi/n;c2=V((((r_+r1)/2+1.4)*cos(a2),((r_+r1)/2+1.4)*sin(a2),z1+h*.36));m2=face(cos(a2),sin(a2),-sl);box(o,c2,(cr*.95,1.3,1.2),D,.05,m2)
                for t in range(3):box(o,at(c2,m2,((t-1)*cr*.3,0,.62)),(cr*.2,.6,.2),L,0,m2)
            if g!=o:box(g,at(c,m,(0,cr*.3,.1)),(cr*1.1,.3,.8),T,0,m);marker(f'Launch_{k_}_{i}',at(c,m,(0,0,3)),g)
    c=joint('Core',(0,0,-62));roundpart(c,(0,0,-61),[(-6.4,1.0),(-3,3.2),(0,4.4)],lambda j,i:M if i<0 or j==0 else D,Z,8);[box(c,(3.7*cos(radians(a)),3.7*sin(radians(a)),-62.4),(1.6,.5,2.2),L,0,face(cos(radians(a)),sin(radians(a)),-.4)) for a in range(0,360,45)];disk(c,(0,0,-67.6),.8,.6,N,Z,8);marker('FX_Core',(0,0,-69),c)
    # mũi tàu: hai tầng giáp than viền vàng, nằm phía +Y
    loft(o,[[(x*w,y,z) for x,z in ((-1,zt),(1,zt),(1.12,zm),(.8,zb),(-.8,zb),(-1.12,zm))] for y,w,zt,zm,zb in ((71,9,2.6,0,-4),(64,16,5.6,1,-7.4),(48,24,9.2,2,-10),(30,28,9.2,2,-10))],lambda j,i:[P,P,M,M,M,P][i] if i>=0 else M,.5)
    for s in S:
        path(o,[(s*4,72.2,.6),(s*13,67,-.8),(s*20,56,-2),(s*30,44,-4)],4.4,A,5,.5);path(o,[(0,72.4,.8),(s*10,70,.2)],3,A,3,.3);loft(o,[[(s*x,y,z) for x,y in ((6,68),(15,61),(22,48),(12,50))] for z in (5.4,8.6)],P,.5)
        panel(o,[(-13,3),(8,4.6),(14,1),(9,-5),(-6,-6)],face(s*.86,.5,.1),(s*27,50,1),3,P,M,.8,False)
    box(o,(0,70,-4.6),(12,3,3),D,.3);[box(o,(x,71.7,-4.4),(2.4,.5,1),L,0) for x in (-4,0,4)]
    # hai giáp vai vàng lớn + trục
    for s in S:
        n_=V((s*.86,.5,.12));m=face(*n_);c=V((s*46,24,0));pts=[(-22,5),(-17,12),(-4,13.4),(17,9.6),(23,4),(19,-1),(2,-5),(-12,-12),(-17,-10),(-13,0)]
        pts=pts if s>0 else [(-x,y) for x,y in pts][::-1]
        panel(o,pts,m,c+n_*4,5,D,A,.97,False,1.6,.5);sg=1 if s>0 else -1
        dk=[(-15,2),(-3,3),(3,7.4),(12,7.6),(9,5),(4,4.4),(-1,-.4),(-13,-1.6)];poly(o,[(sg*x,y) for x,y in (dk if s>0 else dk[::-1])],8.3,1.2,D,.1,m,c)
        h=at(c,m,(-sg*20,-3,4));beam(o,h,h-n_*16-V((s*6,0,2)),7,M,7,.4);disk(o,h,6,9,M,n_,16);ring(o,h+n_*4.8,5.4,1.2,1.4,D,n_,16);disk(o,h+n_*5,3,1.2,O,n_,12);box(o,h+n_*5.4,(1.2,4,.8),L,0,m)
    # bốn cánh giáp cong
    for n_,a in (('R0',-10),('R1',-74),('L0',192),('L1',114)):
        ra=radians(a);r_=V((cos(ra),sin(ra),0));t=V((-sin(ra),cos(ra),0));j=joint('Petal_'+n_,r_*54+V((0,0,-2)),turn=(-r_.y*0+t.x*10,t.y*10,0))
        prof=[(52,41,1),(65,35,11),(75,22,18),(79,5,20),(77,-12,18),(69,-29,12),(57,-43,1)]
        for lay,(cc,d0,d1,wf) in enumerate(((M,0,3.4,1),(A,3.2,6.4,.9))):
            L_=[]
            for i,(rr,z,w) in enumerate(prof):
                pv,nx=prof[max(0,i-1)],prof[min(len(prof)-1,i+1)];tg=V((nx[0]-pv[0],0,nx[1]-pv[1])).normalized();nn=V((-tg.z,0,tg.x));nn=nn if nn.x>0 or i==0 else -nn;nn=r_*nn.x+V((0,0,nn.z));p0=r_*rr+V((0,0,z));sh=t*(z*-.22)
                f=.25 if i in (0,len(prof)-1) else 1
                L_.append([p0+sh-t*w*wf+nn*d0*f,p0+sh+nn*(d0-(1.5 if lay==0 else 0))*f,p0+sh+t*w*wf+nn*d0*f,p0+sh+t*w*wf*.62+nn*d1*f,p0+sh+nn*(d1+1.6)*f,p0+sh-t*w*wf*.62+nn*d1*f])
            loft(j,L_,(lambda j_,i_:(D if (j_==1 and i_==2) or (j_==4 and i_==3) else A) if i_>=0 else D) if lay else (lambda j_,i_:M if i_ in (0,1) else P),.3)
        for z,rr,ww in ((17,83,4),(-16,82,-3)):box(j,r_*rr+V((0,0,z))+t*(ww-z*.22),(1.6,6.6,1),L,0,K.axes(t,(V((0,0,1))+r_*(-.35 if z>0 else .35)).normalized(),r_))
        for dz,dt in ((9,6),(-7,-6)):   # hai tay thủy lực
            p0=r_*48+V((0,0,dz*.35))+t*dt;p1=r_*62+V((0,0,dz*1.2))+t*dt*1.2;p2=r_*78+V((0,0,dz*1.0))+t*dt*.9
            beam(o,p0,p1,4,W,3.4,.4);disk(o,p1,3,5.4,M,t,12);disk(o,p1,1.6,5.8,L,t,10);beam(j,p1,p2,4.4,M,4.4,.3);disk(o,p0,4,5,D,t,12)
        marker('FX_Petal_'+n_,r_*86,j)
    # cụm đài chỉ huy phía sau boong
    b=joint('Bridge',(4,-12,10));x0,y0=2,-14;slab(b,x0,y0,9,11.6,52,34,46,30,P,.4,.32);z=tier(b,x0,y0,11.4,34,23,4.6,20,M,W,.32,1.1,1.1);z=tier(b,x0,y0,z,30,20,4.6,18,M,W,.32,1.2,1.12);slab(b,x0,y0,z,z+3,20,15,17,12,P,.3,.32);wins(b,(x0,y0+7.4,z+1.4),FWD,11,8,.9);slab(b,x0,y0,z+3,z+4,19,14,17,12,W,.2,.32)
    slab(b,x0-2,y0,z+4,z+8,7,7,5,5,M,.2);slab(b,x0-2,y0,z+8,z+10,11,9,10,8,P,.2,.32);mast(b,x0-2,y0,z+10,9,.6);mast(b,x0+1,y0,z+10,6,.36);disk(b,(x0-9,y0,z+4.6),1.4,2.4,M,Z,8);orb(b,(x0-9,y0,z+8.2),3.4,W)
    pbox(b,(24,-8,13),(24,14,5),P,.4,trim=.84);wins(b,(24,-.7,12.6),face(0,1,.1),14,8,1);pbox(b,(26,-14,18),(9,9,8),M,.3,trim=.8);[mast(b,x,-14,20,h,.5) for x,h in ((24,13),(28,10),(29,6))];pbox(b,(29,-11,20),(4,4,5),T,.2)
    for x,y in ((34,14),(-34,14),(22,38),(-22,36),(-36,-14),(10,42)):pbox(o,(x,y,10.6),(8,6,4),P,.4,trim=.72);pbox(o,(x,y,12.6),(4,4,2),M,.2)
    mast(o,-26,-20,9,9,.4);pbox(o,(38,4,8.8),(9,12,2),A,.4,trim=.8)
    end((0,0,-6))

def eclipse():
    o='Hull'
    def blade(st,cols,b=.25,x0=0):
        """st: (y, z trên, z vai, z cằm, z dưới, nửa rộng, độ lệch vai)."""
        loft(o,[[(x0,y,a),(x0+w*k,y,s1),(x0+w,y,(s1+s2)/2),(x0+w*k,y,s2),(x0,y,d),(x0-w*k,y,s2),(x0-w,y,(s1+s2)/2),(x0-w*k,y,s1)] for y,a,s1,s2,d,w,k in st],lambda j,i:cols(j,i) if i>=0 else P,b)
    # lưỡi liềm trên
    U=[(96,-2.2,-2.6,-3.4,-3.8,.3,.8),(84,5,4.2,1.6,.6,2.8,.8),(68,13.4,12.4,8,6.6,5.6,.8),(50,20.4,19,13,11.2,8.6,.82),(32,25,23.4,15.6,13.4,11.6,.84),(14,26.4,25,15,11.6,14.4,.86),(0,26,24.8,13,7,16.4,.88),(-24,25.6,24.6,11,5,18,.9),(-60,25,24,12,8,16,.9),(-88,24.6,24,18,16,9,.9)]
    blade(U,lambda j,i:(W if j<2 else A if (j==2 or j in (5,)) else P) if i in (0,7) else (W if j<2 else [P,P,P,A,P,P,A,P,P,P][j]) if i in (1,6) else (P if j<6 else M) if i in (2,5) else D,.3)
    Lo=[(92,-7,-7.4,-8,-8.6,.3,.8),(78,-11,-12,-15,-17,3,.8),(60,-13,-14.4,-21,-24,6.4,.82),(40,-13,-14.6,-25.4,-29,9.6,.84),(22,-11.6,-13,-26,-30,12.4,.86),(4,-6,-7.4,-23,-27.6,14.4,.88),(-14,0,-1.4,-19,-23,15.6,.9),(-50,8,6.8,-9,-13,14.6,.9),(-90,15.4,15,10,9,6,.9)]
    blade(Lo,lambda j,i:(M if j<5 else R) if i in (0,7) else (W if j<2 else A if j in (4,) else P) if i in (1,6) else (W if j<1 else A if j in (3,4) else P) if i in (2,5) else D,.3)
    # viền sáng tím theo mép trong
    for s in S:
        path(o,[(s*w*.86,y,z) for y,z,w in ((95,-3.4,.3),(84,1.4,3),(68,7.6,5.8),(50,12.6,8.8),(32,15.2,11.8),(18,15,14.2))],.9,L,.7,0)
        path(o,[(s*w*.86,y,z) for y,z,w in ((91,-7.2,.3),(78,-11.8,3.2),(60,-14,6.6),(44,-14.4,9.4))],.9,L,.7,0)
        path(o,[(s*w,y,z) for y,z,w in ((40,-25.6,8.6),(22,-26.4,11.4),(6,-27,11),(-12,-31.6,6))],.8,L,.7,0)
        # mảng giáp gập chồng
        def sheet(pts,c,x=.7):   # tấm mỏng theo toạ độ (x, y, z)
            v=[V((s*a,b,c_)) for a,b,c_ in pts];nr=V((0,0,0))
            for i in range(1,len(v)-1):nr+=(v[i]-v[0]).cross(v[i+1]-v[0])
            nr=nr.normalized();nr=nr if nr.x*s>0 or (abs(nr.x)<.2 and nr.z>0) else -nr;loft(o,[[p-nr*1.6 for p in v],[p+nr*x for p in v]],c,.2)
        sheet([(12.4,30,23.4),(13.6,12,25.6),(16.6,6,19),(13.2,30,17.8)],M);sheet([(9.6,46,20),(11.6,31,23.4),(13,31,18),(10.4,46,15.4)],P,1.0)
        sheet([(15.4,-6,24.4),(17.8,-34,24.6),(19.4,-34,18),(18.4,0,13.4)],A,1.0);sheet([(16.4,2,20.6),(15,-14,25),(16.4,-2,25)],W,1.3);sheet([(17.6,-2,12),(19.4,-22,16.6),(19,-30,9.6),(17.6,-8,7)],P,.9)
        sheet([(13.6,4,-9),(15.6,-14,-3),(16.6,-14,-9),(14.6,8,-16.4)],A,.9);sheet([(16,-13,-1),(16.4,-24,2.6),(16.8,-20,-11),(15.6,-4,-15)],W,1.1);sheet([(15.8,-2,-17),(16,-20,-12),(15.4,-18,-15.4),(13.6,2,-21)],W,1.0)
        path(o,[(s*15.8,8,-20.8),(s*16.4,-14,-16.6)],.7,L,.6,0)
        # hai tầng khoang phóng khoét sâu: khung bạc, sàn vàng
        for k_,(y,z,yl,h,x) in enumerate(((-48,16.6,34,9.4,17.8),(-40,-2,38,10,16.4))):
            tilt=rot(X,-9 if k_ else -2);m=tilt@out(s);d=joint(f'Hangar_{side(s)}{k_}',(s*x,y,z));box(d,(s*x,y,z),(2.4,yl,h),D,.1,tilt)
            box(d,V((s*(x+1.4),y,z))+tilt@V((0,0,-h*.5)),(6.6,yl*1.1,.9),R,.1,tilt);box(d,V((s*(x+1.4),y,z))+tilt@V((0,0,h*.56)),(5.6,yl*1.12,1.6),P,.2,tilt)
            for yy,cc in ((yl*.55,W),(-yl*.55,W)):beam(d,V((s*(x+1.6),y,z))+tilt@V((0,yy*1.06+(-3 if yy>0 else 3)*0+2.6,-h*.62)),V((s*(x+1.2),y,z))+tilt@V((0,yy*.92-2,h*.62)),2.6,cc,3.6,.3)
            for i in range(7 if q(1) else 2):
                yy=(i-(3 if q(1) else .5))*yl*(.13 if q(1) else .4);box(d,V((s*(x+1.3),y,z))+tilt@V((0,yy,h*.18)),(.4,yl*.06,.5),H,0,tilt);box(d,V((s*(x+1.2),y,z))+tilt@V((0,yy+1.6,0)),(.6,.7,h*.8),M,0,tilt)
            box(d,V((s*(x+4),y,z))+tilt@V((0,0,-h*.5+.55)),(.3,yl*.9,.14),T,0,tilt);marker(f'Launch_{side(s)}{k_}',(s*(x+6),y,z),d)
        path(o,[(s*17.8,-31,10.6),(s*18,-34,22),(s*18,-62,22.6),(s*15,-70,16)],2.2,W,2.6,.25)
        wins(o,(s*17.6,-14,7.2),face(s,.05,-.2),24,20,.8)
        # gai lưng, đuôi nhọn, vây bụng
        for y,z,ln in ((26,26,24),(6,27,26)):loft(o,[[(s*(x+a),y+b_,z+c_) for a,b_,c_ in ((-1,17,-4),(8,5,-5),(0,-9,-3))] for x in (1.5,)]+[[(s*(6+a),y-ln+b_,z+7+c_) for a,b_,c_ in ((0,.4,0),(.3,0,-.2),(0,-.3,.1))]],A if y<10 else P,.1)
        for y,z,ln,cc in ((-78,24,24,A),(-74,14,28,P)):loft(o,[[(s*(x),y+b_,z+c_) for x,b_,c_ in ((3,8,1.6),(13,10,0),(12,4,-2.4),(3,0,-2))],[(s*x,y-ln+b_,z+2+c_) for x,b_,c_ in ((13,.4,.2),(13.4,.4,0),(13.4,0,-.2),(13,0,-.1))]],cc,.15);roundpart(o,(s*13.2,y-ln-6,z+2),[(-3,.2),(0,2.4),(4,.2)],C,Y,3)
        loft(o,[[(s*x,y,z) for x,y,z in ((3,20,-27),(11,18,-24),(9,2,-24),(2,2,-26))],[(s*x,y,z) for x,y,z in ((6,-30,-35.4),(6.4,-30,-35.2),(6.4,-30.6,-35.2),(6,-30.6,-35.4))]],A,.15)
    # cổ nối hai lưỡi
    loft(o,[[(x*w,y,z) for x,y in ((-1,ya),(1,ya),(1,yb),(-1,yb))] for z,w,ya,yb in ((-9,11,14,-30),(0,8,4,-34),(9,13,18,-34))],M,.5)
    for s in S:path(o,[(s*8.6,17,13.4),(s*8.4,6,5.4)],1,L,.8,0);beam(o,(s*9,8,-9),(s*8.6,-3,6),2.6,D,3.4,.3);wins(o,(s*13.2,12,9.6),face(s*.6,.8,-.3),9,8,.6)
    # lò phản ứng kim cương lơ lửng
    cy,cz=37,-.4;c=joint('Core',(0,cy,cz),turn=(0,0,90))
    roundpart(c,(0,cy,cz),[(-12.4,.5),(-1.1,11.6),(1.1,11.6),(12.4,.5)],lambda j,i:[M,D,P][j] if i>=0 else P,Z,4);roundpart(c,(0,cy,cz),[(-.9,17),(0,19),(.9,17),(.6,11),(-.6,11)],lambda j,i:[M,P,W,M,M][j],Z,28,True);ring(c,(0,cy,cz+.9),14.6,.8,.5,L,Z,28);ring(c,(0,cy,cz),10,.9,1.6,L,Z,4 if 0 else 24)
    for a in range(4):
        d=V((cos(a*pi/2),sin(a*pi/2),0))
        for sg in S:beam(c,V((0,cy,cz))+d*11.8+V((0,0,sg*1)),V((0,cy,cz))+d*.5+V((0,0,sg*12.1)),.5,L)
    for sg,zz in ((1,14.4),(-1,-14.6)):
        disk(o,(0,cy,zz),2.4,3.6,M,Z,10);disk(o,(0,cy,zz-sg*1.4),1.5,2.6,N,Z,10)
        for a in range(6):
            d=V((cos(a*pi/3),sin(a*pi/3),0));beam(o,V((0,cy,zz+sg*.6))+d*2,V((0,cy,zz+sg*1.6))+d*6.4,1.3,M,1.3,.15)
    marker('FX_Core',(0,cy,cz),c)
    # boong và đài chỉ huy
    slab(o,0,-26,25,26.6,22,60,20,56,M,.3,.2);box(o,(0,-14,26.8),(15,34,.3),R,0)
    for x in (-5,5):box(o,(x,-14,27),(.3,30,.12),T,0)
    for y in (4,-10,-20):pbox(o,(4,y,27.4),(5,7,2),M,.3,trim=.7);wins(o,(6.7,y,27.4),out(1),4,4,.6);pbox(o,(-5,y-3,27.4),(4,6,2),P,.3,trim=.7)
    b=joint('Bridge',(0,-54,27));slab(b,0,-54,25,29,28,34,17,20,P,.3,.36)
    for s in S:
        for y in (-44,-54,-64):beam(b,(s*13,y,26),(s*8,y,33),2,M,2.6,.2)
    z=tier(b,0,-54,29,19,24,3.4,14,M,P,.36,.8,1.16);slab(b,0,-54,z-.6,z+1.4,27,35,18,24,W,.2,.4);z=tier(b,0,-54,z+1,20,26,3.2,18,M,W,.38,.9,1.2);z=tier(b,0,-55,z,12,15,2.8,12,M,P,.36,.8,1.16)
    for x,y,h,w in ((0,-55,12,2.4),(2,-53,7,1.8),(-2,-57,6,1.8)):slab(b,x,y,z,z+h*.6,w,w*1.4,w*.6,w*.8,M,.1);disk(b,(x,y,z+h*.8),.24,h*.5,M,Z,6)
    loft(b,[[(a,y,zz) for a,y in ((-w,ya),(w,ya),(w,yb),(-w,yb))] for w,ya,yb,zz in ((1.6,-62,-72,28),(1.2,-66,-76,36),(.3,-86,-88,43.6))],A,.2);end((0,0,2))

def chronos():
    o='Hull'
    def bar(x,w,rows,cf,b=.3):loft(o,[[(x+a*w0,y,z) for a,z in ((-.6,zt),(.6,zt),(1,zm),(.55,zb),(-.55,zb),(-1,zm))] for y,w0,zt,zm,zb in rows],cf,b)
    # sống tàu
    bar(0,1,[(34,15,5,1,-6),(20,19,8,2,-8.6),(-6,17,7.4,1.6,-7.6),(-40,13,6.6,1.4,-6),(-78,10,6,1.2,-4.6)],lambda j,i:P if i in (1,5) else R if i==0 else M if i>=0 else M)
    # hai mũi giáo
    for s in S:
        x=s*10.5
        bar(x,1,[(108,.3,-5.8,-6.1,-6.5),(88,3,-2.4,-4.2,-7),(62,5.2,1.6,-2,-7.6),(42,7.2,5.4,0,-8.4),(24,8.6,8.4,1.6,-9),(10,8,8.6,1.6,-8.4)],lambda j,i:B if j==0 else (P if i in (0,1,5) else [0,0,W,M,W][i] if i>=0 else P))
        # mảng xanh, viền vàng
        for y0,y1,w0,w1,z0,z1 in ((78,57,1.2,2.6,-1.2,3.0),(56,36,2.6,3.6,3.4,7.2)):loft(o,[[(x+a*w,y,z+d) for a,d in ((-1,-.8),(1,-.8),(1,.7),(-1,.7))] for y,w,z in ((y0,w0,z0),(y1,w1,z1))],A,.1)
        path(o,[(x+s*7.4,40,1.2),(x+s*4,30,7.6),(x,28,8.8),(x-s*4,30,7.8)],2.2,B,2.2,.15);path(o,[(x+s*3,84,-5.6),(x+s*4.8,62,-6.6),(x+s*6.6,46,-7),(x+s*8.6,34,-3)],1.8,B,1.4,.1)
        m=face(s,.12)
        for (yy,zz,l,cc,h) in ((50,-.8,25,A,6.4),(31,1.4,12,A,7)):panel(o,[(-l/2,-h*.2),(-l*.3,h*.5),(l/2,h*.5),(l*.4,-h*.5),(-l*.2,-h*.5)][::1],m,(x+s*(6.6 if yy>40 else 8.0),yy,zz),1.4,B if yy<40 else cc,cc,.86,False)
        for yy,xx,zz in ((76,3.6,-4.8),(66,4.8,-4.6)):box(o,(x+s*xx,yy,zz),(.8,7,1.1),L,.0)
        path(o,[(x+s*8.8,28,-5),(x+s*9,17,-4),(x+s*8.8,6,-2)],3.4,B,1.6,.2);
        box(o,(x+s*8.6,22,-7),(1.4,14,2.2),D,.1);[box(o,(x+s*9.3,17+i*2.2,-7),(.4,1.4,1.4),L,0) for i in range(5)]
        for yy,l in ((22,18),(2,18),(-14,8)):pbox(o,(x+s*(5.4 if yy>10 else 4.2),yy,6.8),(5,l,4.4),P,.5,trim=.78);pbox(o,(x+s*(7.8 if yy>10 else 6),yy-1,1),(3,l*.9,6),P,.5,trim=.86)
        wins(o,(x+s*8.0,3,2.6),out(s),14,9,1.8,D,L);wins(o,(x+s*8.2,8,-3.6),out(s),12,8,1.2,D,L)
        path(o,[(x+s*3,30,10),(x+s*4.6,14,10),(x+s*3.4,-14,9.4)],.9,B,.7);
        for yy in (34,47,58):box(o,(x-s*(6 if yy<50 else 4.4),yy,-1.6),(1.4,8,2.8),D,.1);box(o,(x-s*(6.7 if yy<50 else 5.1),yy,-1.6),(.4,5,.9),L,0)
        mast(o,x+s*4,14,9,3.4,.34);pbox(o,(x+s*4,14,9.4),(3,3,1.6),W,.2,trim=.7);mast(o,x+s*1,-8,7,4.6,.34)
        # khoang sau và vây động cơ
        pbox(o,(s*9.4,-34,3),(8,12,9),P,.6,trim=.8);pbox(o,(s*8,-66,3),(9,22,9),P,.6,trim=.76);wins(o,(s*13.6,-28,2.4),out(s),7,4,1.4,D,L);box(o,(s*12.6,-66,2),(.8,12,1.2),B,0)
        loft(o,[[(s*(a+x_),y,z) for a,y in ((-.9,ya),(.9,ya),(.9,yb),(-.9,yb))] for x_,ya,yb,z in ((6,-62,-76,7),(8,-74,-84,13))],B,.15);loft(o,[[(s*(a+x_),y,z) for a,y in ((-1.1,ya),(1.1,ya),(1.1,yb),(-1.1,yb))] for x_,ya,yb,z in ((9.4,-56,-72,6),(11,-70,-80,10))],P,.2)
        engine(side(s),(s*6.6,-81,2),4.6,13,cols=(M,P,B,D));beam(o,(s*3,60,-2),(s*8,60,-2),2,B,2) if 0 else None
    for y in (38,30):pbox(o,(0,y,-1),(10,5,6),M,.4);path(o,[(-6,y+3,1),(6,y+3,1)],1.4,B,1.6)
    engine('C',(0,-81,6),4,12,cols=(M,P,B,D));greeble(o,(0,41,-1),FWD,9,5,3)
    # đường băng
    box(o,(0,-34,7.6),(13,74,1.2),W,.2,cut=.08);box(o,(0,-34,8.3),(11.4,72,.3),R,0)
    for x in (-4.4,4.4):box(o,(x,-34,8.5),(.3,68,.12),T,0)
    for i in range(9):box(o,(0,-6-i*7,8.5),(.35,3.4,.12),T,0)
    # đài chỉ huy thon dài
    b=joint('Bridge',(0,14,8))
    fz=lambda z:7+(z-7)*.74
    def lz(y0,y1,w,z0,z1,c,k=.93,b_=.2):
        z0,z1=fz(z0),fz(z1);loft(b,[[(a*w*f/2,y0*(1-t)+y1*t+(0 if f==1 else 0),z) for a,t in ((-.35,0),(.35,0),(1,.4),(1,1),(-1,1),(-1,.4))] for z,f in ((z0,1),(z1,k))],c,b_)
    lz(44,-8,17,7,10,P);lz(43,-7,15.6,10,12.4,D,1,0);lz(44,-8,17,12.2,15,P,.86);lz(30,-6,13,14.8,17,D,1,0);lz(31.6,-7,14.4,16.8,19.4,P,.82);lz(16,-3,7.6,19.2,20.8,D,1,0);lz(18,-4,9,20.6,22.4,P,.7)
    if q(1):
        for s in S:
            for z,yy0,yy1,xx,n in ((11.2,22,-6,7.9,16),(15.9,15,-5,6.6,12),(20,8,-2,3.9,7)):
                for i in range(n):box(b,(s*xx,yy0+(yy1-yy0)*i/(n-1),fz(z)),(.3,(yy0-yy1)/n*.62,.95),L,0)
            for z,ya,xa,yb,xb,n in ((11.2,42,3,23,7.7,8),(15.9,29.4,2.4,16,6.4,6),(20,15.6,1.5,9,3.8,4)):
                d=V((s*(xb-xa),yb-ya,0));m=face(s*abs(d.y),abs(d.x))
                for i in range(n):box(b,V((s*xa,ya,fz(z)))+d*(i+.5)/n,(d.length/n*.62,.95,.4),L,0,m)
    lz(37,24,11,14.8,16.6,B,.9);disk(b,(0,31,14.6),4,1.2,B,Z,18);disk(b,(0,31,15.3),2.6,.5,W,Z,16);path(b,[(-5,20,23.2),(0,20.4,23.6),(5,20,23.2)],1,B,.8) if 0 else None;ring(b,(0,9,17.7),5.6,.9,.7,B,Z,18)
    slab(b,0,3,18,21.6,5,6,3,4,W,.2);slab(b,0,3,21.6,29,2.4,2.6,.8,.8,P,.1);mast(b,-2,5,19.6,6,.3);mast(b,2,1,19.6,8,.3);disk(b,(0,3,30.4),.18,4,M,Z,6)
    # ba vành con quay lệch trục
    for n,y,r_,w,th,az,til,rim,fc in (('0',-22,26,2.8,3.4,14,8,B,P),('1',-42,33,3.2,3.8,-4,-12,B,A),('2',-62,41,4,6.2,10,3,B,D)):
        ax=(rot(Z,az)@rot(X,til))@V(Y);c=V((0,y,1));m=K.basis(ax);g=joint('Ring_'+n,c,turn=(0,0,24 if n!='1' else -24));sg=44
        def rr(r0,r1,h0,h1,cc):K.roundpart(g,c,[(h0,r1),(h1,r1),(h1,r0),(h0,r0)],cc,ax,sg,True,1,m)
        rr(r_-th,r_,-w/2,w/2,(lambda j,i:fc if j!=2 else D) if n!='1' else (lambda j,i:(A if (i//11)%2 else W) if j in (0,1,3) else D));rr(r_-.6,r_+.7,-w/2-.4,-w/2+.6,B);rr(r_-.6,r_+.7,w/2-.6,w/2+.4,B)
        if n=='2':rr(r_-th-.5,r_-th+.5,-w/2-.3,w/2+.3,B)
        for i in range(48 if q(1) else 16):   # vạch chia sáng
            a=i*tau/(48 if q(1) else 16);d=m@V((cos(a),sin(a),0));tn=m@V((-sin(a),cos(a),0));L_=th*(.62 if i%4==0 else .4)
            for f_ in S:box(g,c+d*(r_-th*.5)+ax*f_*(w/2+.12),(.55,L_,.3),L,0,K.axes(tn,d,ax*1))
            box(g,c+d*(r_-th-.1),(.6,w*.6,.5),L,0,K.axes(tn,ax,-d))
        # trục quay chính xác hai bên sườn
        for s in S:
            hx=[13.4,11.6,11][int(n)];h=V((s*hx,y,1));k=1 if n!='2' else .8
            for r2,l,cc in ((6,5,M),(5.4,6.4,B),(4.6,7.4,D),(3.8,8,L),(3.2,8.8,B),(2,10.4,W)):disk(o,h,r2*k,l,cc,X,24)
            if q(1):
                for t in range(12):
                    a=t*tau/12;box(o,h+V((s*2.9,cos(a)*5.6*k,sin(a)*5.6*k)),(1.4,1.1,1.1),B if t%2 else W,.1,rot(X,degrees(a)))
            d=(m@V((1,0,0)));d=V((s,0,0))-ax*(V((s,0,0)).dot(ax));d=d.normalized();e=c+d*(r_-th*.5)
            beam(g,h+V((s*4,0,0)),e,2.4,W,2.8,.2);box(g,e,(th+3.4,w+3,7.4),B,.5,K.axes(d,ax,d.cross(ax)));box(g,e+d*(th*.5+1.6),(1.4,2.6,4),A,.2,K.axes(d,ax,d.cross(ax)));box(g,e+d*(th*.5+2.4),(.3,1.2,2.2),L,0,K.axes(d,ax,d.cross(ax)))
        if n=='2':
            for sz in S:
                d=V((0,0,sz))-ax*(V((0,0,sz)).dot(ax));d=d.normalized();e=c+d*(r_-th*.5);beam(g,c+d*7,e,1.8,W,2.6,.2);beam(g,c+d*7,c+d*14,3,B,3.4,.3);box(g,e,(5.4,w+2.6,th+3),B,.4,K.axes(d.cross(ax),ax,d));beam(o,(0,y,2),c+d*8,4,M,4,.3)
        marker('FX_Ring_'+n,c,g)
    c=joint('Core',(0,-52,-5));disk(c,(0,-52,-6.4),5,2,D,Z,18);disk(c,(0,-52,-7.4),3.8,1,L,Z,18);disk(c,(0,-52,-8),2,.8,N,Z,14);marker('FX_Core',(0,-52,-10),c);end((0,0,2))
