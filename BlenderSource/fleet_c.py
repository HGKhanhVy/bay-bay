"""Ragnarok, Archangel, Abyss, Oblivion, Omega theo ảnh concept."""
from boss_kit import *

def ragnarok():
    o='Hull'
    #   y   zt   zk   zm   zb   w   wm   wb
    ST=[(112,26.4,26,25.6,25.2,.35,.3,.2),(99,24.4,20,6,-6,5,3,.4),(85,22,15.5,-12,-38,10.5,6,.5),(72,21,12.6,-12,-27,15.4,10,3),(63,20.6,11,-10,-22,18,13,5)]
    AF=[(63,12.6,10,-9,-21,18.4,13.4,6),(40,12.4,9,-9,-19,20.6,15,7),(0,12.4,8.6,-8,-18,21.6,15.4,7),(-45,12.6,8.6,-6,-15,20.6,14.6,6),(-80,14,9.6,-2,-10,17,12,4),(-104,16,12,4,0,11,7,2)]
    def sec(t):y,zt,zk,zm,zb,w,wm,wb=t;return [(-w*.94,y,zt),(w*.94,y,zt),(w,y,zk),(wm,y,zm),(wb,y,zb),(-wb,y,zb),(-wm,y,zm),(-w,y,zk)]
    loft(o,[sec(t) for t in ST],lambda j,i:P if i in (1,2,6,7) else (R if i==0 else M),.3);loft(o,[sec(t) for t in AF],lambda j,i:P if i in (1,7) else (R if i==0 else D if i in (3,4,5) else M),.3)
    ALL=ST[:-1]+AF
    def sf(s,y,u):
        for a,b in zip(ALL,ALL[1:]):
            if a[0]>=y>=b[0]:
                f=(a[0]-y)/(a[0]-b[0]);t=[p+(r-p)*f for p,r in zip(a,b)];break
        else:t=ALL[-1]
        _,zt,zk,zm,zb,w,wm,wb=t;ks=[(w*.94,zt),(w,zk),(wm,zm),(wb,zb)];i=min(2,int(u+1));f=u+1-i;p,r_=ks[i],ks[i+1];return V((s*(p[0]+(r_[0]-p[0])*f),y,p[1]+(r_[1]-p[1])*f))
    def strip(s,rows,c,t=1.0,b=.15):
        L_=[]
        for y,a,b_ in rows:
            u=[a,min(max(a+.03,.02),b_-.06),min(max(a+.06,1.02),b_-.03),b_];n=V((s*(.75 if y>66 else .95),.5 if y>66 else .08,-.25)).normalized();p=[sf(s,y,v) for v in u]
            L_.append([v+n*t for v in p]+[v-n*1.2 for v in p[::-1]])
        loft(o,L_,c,b)
    for s in S:
        # viền đỏ mũi rìu
        n=V((s*.93,.36,0));stem=[V((0,112.6,26.6)),V((0,98,-7)),V((0,84.6,-39))]
        def bl(a,b_,c_,d_,cc,t=1.1):loft(o,[[V(p)-n*.5 for p in (a,b_,c_,d_)],[V(p)+n*t for p in (a,b_,c_,d_)]],cc,.15)
        i0,i1=sf(s,103,.05),sf(s,84.5,1.62);bl(stem[0],i0,i1,stem[2],A)
        strip(s,[(107,-.9,.1),(98,-.95,.2),(88,-.95,.36),(80,-.95,.3),(67,-.95,.06)],A)
        strip(s,[(85.4,1.45,1.98),(76,.9,1.9),(70,.45,1.35),(60,.2,.95),(50,-.4,.62)],A,1.2)
        for k_ in range(4):   # khe lò trong hốc mũi
            y0=99.4-k_*2.6;u0=.42+k_*.27;p0,p1=sf(s,y0,u0),sf(s,y0-9+k_*1.2,u0+.09);beam(o,p0+n*1.2,p1+n*1.2,2.6,D,2.4,.05);beam(o,p0+n*2.1,p1+n*2.1,1.7,L,1.6,0)
        # dải đỏ mạn tàu gãy khúc
        strip(s,[(52,-.4,.42),(30,-.4,.42),(26,-.4,.2)],A);strip(s,[(25,-.45,.32),(8,-.45,.32),(3,-.45,.9),(-12,-.45,.9),(-18,-.45,.3)],A,1.1);strip(s,[(-19,-.45,.36),(-44,-.45,.36),(-49,-.45,.8),(-56,-.45,.75),(-62,-.45,.2)],A)
        strip(s,[(-64,-.6,.6),(-80,-.7,.8),(-103,-.8,.9)],A,1.6)
        for y,w_,k_ in ((37,12,3),(-32,17,7)):
            c=sf(s,y,.62);m=face(s,.05,-.36);box(o,c,(w_,5.4,1.6),D,.2,m)
            for i in range(k_):box(o,at(c,m,((i-(k_-1)/2)*w_*.86/k_,0,.85)),(w_*.86/k_*.62,3.2,.4),L,0,m)
        c=sf(s,62,1.55);m=face(s,.2,-.7);box(o,c,(17,4,2),D,.2,m)
        for dz in (-.8,.8):box(o,at(c,m,(0,dz,1.1)),(14,1,.4),L,0,m)
        # bụng gân lò nung
        for i in range(15):
            y=52-i*9.2;k_=1-max(0,i-9)*.06;p0,p1,p2=sf(s,y,.98),sf(s,y-1.5,1.5),sf(s,y-3,1.98)
            path(o,[p0+V((s*1.8,2,0)),p1+V((s*2,0,-1)),p2+V((0,-2,-1.4))],2.4*k_,M,3.6,.3)
            if i<14:
                q0,q1=sf(s,y-4,1.12),sf(s,y-6,1.9);beam(o,q0+V((s*.7,0,-.4)),q1+V((s*.6,0,-.6)),6*k_,O,1.2,.05);beam(o,q0+V((s*1.1,0,-.6)),q1+V((s*1,0,-.9)),3.8*k_,L,1.2,0)
        for y,h in ((-56,15),(-68,12),(-78,11),(-87,9),(-95,7)):p=sf(s,y,.8);loft(o,[[p+V((s*a,b_,c_)) for a,b_,c_ in ((-1,5,1),(1.8,4,1),(1.8,-4,1),(-1,-5,1))],[p+V((s*(a-1),b_-3,-h)) for a,b_ in ((-.2,.4),(.2,.4),(.2,-.4),(-.2,-.4))]],A,.15)
        if q(1):   # lan can
            for z,x,y0,y1 in ((12.6,20,58,-44),(21.4,12.4,56,-6)):
                path(o,[(s*(x-(1.4 if y0==58 else 0)),y0,z+2),(s*x,(y0+y1)/2,z+2),(s*x,y1,z+2)],.24,T,.24)
                for i in range(18 if q(0) else 6):y=y0+(y1-y0)*i/(17 if q(0) else 5);box(o,(s*(x-.2-(1.2*max(0,(y-(y0+y1)/2)/(y0-y1)*2) if y0==58 else 0)),y,z+.5),(.22,.22,3),T,0)
        gun('S'+side(s)+'0',(s*13.6,26,12.4),7.2,3,o,3.1,20,0,(A,A,M),fat=.19,gap=.62);gun('S'+side(s)+'1',(s*13.6,-8,12.4),7.2,3,o,3.1,20,0,(A,A,M),fat=.19,gap=.62)
        for y in (-29,-46):   # nắp kho đạn
            for i in range(3):
                yy=y+5-i*5;loft(o,[[(s*(12+a),yy+d,12.2+z) for a,z in ((-7,0),(8,0),(8,3.4),(5,7),(-4,7),(-7,4.4))] for d in (-2.3,2.3)],R,.35)
            for yy in (y+2.5,y-2.5):path(o,[(s*20.4,yy,13),(s*20.4,yy,15.8),(s*17.2,yy,19.5),(s*8,yy,19.5)],.8,T,.5,0)
            pbox(o,(s*20.6,y,13),(2,3,3),M,.2)
        pbox(o,(s*13,-68,16),(10,22,8),P,.4,trim=.85);pbox(o,(s*13.4,-68,20.4),(11,23,1.2),A,.2);wins(o,(s*18,-62,16),out(s),9,6,1.2);greeble(o,(s*18.3,-73,15.6),out(s),9,6,7)
        path(o,[(s*17,-55,13.4),(s*17,-55,18),(s*13,-55,20.4)],2.4,L,2.4,.3);path(o,[(s*17,-59,13.4),(s*17,-59,18),(s*13,-59,20.4)],2.4,O,2.4,.3)
        for y in (54,10,-22):pbox(o,(s*20.6,y,12),(2.6,5,4.4),M,.3,trim=.85)
    # boong trên
    pbox(o,(0,82,22.2),(13,20,1.8),P,.3,trim=.9);pbox(o,(0,84,24),(5,6,2.4),M,.2,trim=.7);disk(o,(0,84,26),1.8,2.4,P,Z,12);mast(o,0,84,27,3,.24)
    slab(o,0,25,12.2,19.6,27,68,25,66,P,.3,.18);slab(o,0,25,19.4,21.4,28,70,26.4,68,A,.25,.18);box(o,(0,25,21.5),(24,62,.3),R,0)
    for s in S:
        for y in (48,34,18,2):wins(o,(s*13.3,y,16),out(s),6,4,.9)
    gun('Main0',(0,42,21.4),7.8,3,o,3.1,20,0,(A,A,M),fat=.19,gap=.62);gun('Main1',(0,8,21.4),7.8,3,o,3.1,20,0,(A,A,M),fat=.19,gap=.62)
    # đài chỉ huy pháo đài
    b=joint('Bridge',(0,-24,20));slab(b,0,-34,12,21,30,48,28,46,P,.3,.2);slab(b,0,-34,21,22.6,32,50,30,48,A,.2,.2)
    z=tier(b,0,-25,22.4,28,28,5.2,18,P,A,.26,.8,1.1,2);z=tier(b,0,-24,z,21,20,4.4,14,M,P,.28,.9,1.12);z=tier(b,0,-25,z,12,13,4.4,9,P,A,.3,.9,1.14)
    slab(b,0,-26,z,z+8,7.4,8,5.4,6,P,.2);z+=8;z=tier(b,0,-26,z,9.4,9.4,3.4,7,M,A,.3,.8,1.2);slab(b,0,-26,z,z+4,4,4,3,3,P,.15);slab(b,0,-26,z+4,z+5.2,7,6,6.4,5.4,A,.1);mast(b,0,-26,z+5,8,.4);box(b,(0,-26,z+9),(5,.4,.4),M,0)
    for x,y,zz,h in ((8,-14,33,7),(-8,-14,33,9),(9,-34,33,6),(-10,-4,22,9)):mast(b,x,y,zz-2,h,.34);pbox(b,(x,y,zz-1),(4,4,3),M,.2,trim=.7)
    for i in range(4):   # vây răng cưa
        y=-36-i*7;zt=45-i*3;loft(b,[[(x,y+a,zz) for x in (-w,w) for a in ((ya,yb) if x<0 else (yb,ya))] for w,ya,yb,zz in ((2.4,4,-5,24),(2,3,-5,zt-9),(.3,-6.4,-7,zt))],A,.12);pbox(b,(0,y,26),(10-i,6,9),P,.3,trim=.8)
    # ba ống khói lò nung
    for i,(y,h) in enumerate(((-66,57),(-80,54),(-93,51))):
        c=joint(f'Furnace_{i}',(0,y,20));pbox(o,(0,y,18),(17-i*2,13,8),P,.4,trim=.86);roundpart(c,(0,y,22),[(0,7.4),(4,7.2),(5,6.2),(11,5.4)],lambda j,i_:[P,A,A][j] if i_>=0 else P,Z,12)
        disk(c,(0,y,(33+h-6)/2),3.6,h-6-33,L,Z,12);disk(c,(0,y,33.4),5,1.6,P,Z,12);disk(c,(0,y,40),3.75,1.2,N,Z,12)
        for t in range(6):a=t*pi/3;beam(c,(4.6*cos(a),y+4.6*sin(a),32),(4*cos(a),y+4*sin(a),h-5),1.7,A,1.2,.15)
        roundpart(c,(0,y,h),[(-7,4.6),(-6,5),(-1.4,4.7),(0,5.1),(0,3.8),(-3,3.6)],lambda j,i_:M if i_>=0 else D,Z,14);disk(c,(0,y,h-2),3.5,.6,O,Z,12);marker(f'FX_Smoke_{i}',(0,y,h+1),c)
    for s in S:engine(side(s),(s*6,-104,8),5.4,14,cols=(M,A,P,D));beam(o,(s*8,-92,15),(s*13,-108,17),4,A,3,.3)
    c=joint('Core',(0,6,-19));box(c,(0,6,-19.4),(9,26,2.4),D,.3);box(c,(0,6,-20.8),(6,22,.8),O,.1);box(c,(0,6,-21.4),(3,18,.5),N,0);marker('FX_Core',(0,6,-23),c);end((0,0,8))

def archangel():
    o='Hull'
    def sec(y,w,zt,zk,zm,zb,k=.62,kb=.5):return [(-w*k,y,zt),(w*k,y,zt),(w,y,zk),(w*.96,y,zm),(w*kb,y,zb),(-w*kb,y,zb),(-w*.96,y,zm),(-w,y,zk)]
    loft(o,[sec(90,6,6,2,-4,-9),sec(84,11,10,4,-7,-15),sec(74,15.6,13,5,-8,-18),sec(56,18,15.4,6,-7,-17),sec(34,20,16.4,8,-5,-16,.8),sec(-30,22,16.4,8,-4,-14,.86),sec(-70,22,16,8,-3,-11,.86),sec(-90,14,14,8,0,-6,.8)],lambda j,i:(W if i in (0,1,7) else P if i!=4 else M) if i>=0 else P,.45)
    # mỏ vàng, hàm ngọc
    loft(o,[[(x*w,y,z) for x,z in ((-.7,zt),(.7,zt),(1,zm),(.55,zb),(-.55,zb),(-1,zm))] for y,w,zt,zm,zb in ((93.6,3.4,3.6,.6,-4),(91,6.4,6.6,1,-8),(83,8.4,11.4,2,-9))],A,.35)
    m=K.axes((1,0,0),V((0,-.8,.6)).normalized(),V((0,.6,.8)).normalized());panel(o,[(-1.8,-4.4),(1.8,-4.4),(3,1),(2,5),(-2,5),(-3,1)],m,(0,86.4,10.8),1.6,A,L,.66,False)
    loft(o,[[(x,y,z) for x,y in ((-w,ya),(w,ya),(w*.8,yb),(-w*.8,yb))] for z,w,ya,yb in ((-7,6.4,90,76),(-13,6,87,72),(-20,2.4,82,72))],A,.3)
    m=face(0,.86,-.5)
    for x in (-2.4,0,2.4):beam(o,(x*1.1,90.4,-8.4),(x*.6,84.6,-17.6),1.6,L,1.0,0)
    for s in S:
        path(o,[(s*7,90,2),(s*12.6,82,6),(s*16.6,72,5.6),(s*17.8,60,2.4),(s*19,52,2.4)],1.8,A,2.4,.2);path(o,[(s*8,86,-7),(s*13,76,-9.6),(s*13,62,-9)],1.6,A,2,.2);path(o,[(s*10.6,81.6,-7),(s*8,78,-17),(s*5,74,-19.6)],1.4,A,1.4,.1)
        panel(o,[(-8,-3),(-5,3),(7,4),(9,0),(5,-4)],face(s,.22,.1),(s*17.2,66,-2),1.4,A,W,.86,False)
        wins(o,(s*9.9,71,-13.4),face(s,.1,-.9),14,8,1.6,D,L)
        # tầng cửa sổ, sọc vàng, hốc ngọc bên sườn
        for y,n_ in ((44,9),(24,9),(4,9),(-16,9),(-36,9),(-56,9)):
            x=19.7 if y>30 else 20.3 if y>10 else 21.7;wins(o,(s*x,y,2.6),out(s),16,n_*2 if q(0) else n_,1.5,M,L);box(o,(s*(x+.3),y,6.6),(1.6,18,2),W,.25);box(o,(s*(x+.3),y,-1.4),(1.8,18,2.4),P,.3)
            for yy in (y+9.6,):box(o,(s*(x+.4),yy,2.6),(2,1.4,8),A if (y//4)%2 else W,.2)
        path(o,[(s*21.6,38,9.4),(s*22.6,20,9.4),(s*23,14,6),(s*23,-4,6),(s*23.2,-8,9.4),(s*23.2,-60,9.4)],1.2,A,1.2,.1)
        for y,h,w_ in ((30,18,8),(8,13,5)):
            m=face(s,0,-.18);c=(s*22,y,-4);panel(o,[(-w_*.6,h*.5),(w_*.6,h*.5),(w_*.55,h*.1),(0,-h*.62),(-w_*.55,h*.1)],m,c,3,A,W,.82,False);poly(o,[(-w_*.3,h*.38),(w_*.3,h*.38),(w_*.24,h*.05),(0,-h*.42),(-w_*.24,h*.05)],2.0,.7,L,0,m,c)
        c=(s*16.4,46,-9.6);m=face(s,.05,-.6);box(o,c,(16,4.6,2.4),A,.3,m);box(o,at(c,m,(0,0,1.3)),(12,2.2,.5),L,0,m)
        for i in range(10):box(o,(s*(13+(i%2)*1.5),-8-i*7,-12+i*.4),(6,4.6,6.4),W if i%3 else A,.3,rot(X,14),trim=.75);box(o,(s*17.4,-11-i*7,-8+i*.3),(.6,2,2.4),L,0)
        for y in (30,-5):[disk(o,(s*18.6,y+d,15+h*.3),.7,h,A,Z,8) or disk(o,(s*18.6,y+d,14+h),.35,h*.5,A,Z,6) for d,h in ((-1.6,5),(0,9),(1.6,6))]
        engine(side(s),(s*8,-92,5),5.6,15,cols=(W,A,P,D));box(o,(s*3.4,49,16.6),(5,20,2),A,.3,trim=.8)
    # buồng lái kính
    b=joint('Bridge',(0,64,14));
    def dome(o_,cy,rows,mats,ky,n=16):K.roundpart(o_,(0,cy,0),rows,mats,Z,n,False,ky)
    dome(b,66,[(9,15.6),(12,15.4),(17.4,11),(18.6,11.8),(19.8,11.2),(19.8,9),(22.2,7.8),(23,8.4),(24.6,6.8),(25.8,3)],lambda j,i:[W,B if 0 else O,A,W,W,O,A,W,W][j] if i>=0 else W,1.05)
    if q(1):
        for i in range(16):
            a=(i)*tau/16;beam(b,(15.5*cos(a),66+16.3*sin(a),12),(11.2*cos(a),66+11.8*sin(a),17.5),.5,W,.5)
    for x,h in ((-2,6),(0,9),(2,6)):disk(b,(x,64,25.4+h*.4),.5,h,A,Z,8)
    # đài nâu thứ hai
    z=tier(b,-0,42,16,24,18,4.6,18,W,W,.3,1.8,1.04,1,L);z=tier(b,0,41,z,19,14,4.2,14,W,W,.3,1.6,1.05,1,L);z=tier(b,0,41,z,14,10,3.8,10,W,A,.3,1.4,1.06,1,L);panel(b,[(-2.4,-5),(2.4,-5),(2.4,2),(0,5.4),(-2.4,2)],face(0,1,.24),(0,51,21),1.4,A,L,.66,False)
    for x,h in ((-2,7),(0,13),(2,7)):disk(b,(x,41,z+h*.35),.5,h*.7,A,Z,8);disk(b,(x,41,z+h*.8),.22,h*.5,A,Z,6)
    # boong
    box(o,(0,2,16.8),(30,54,.8),R,.1)
    for x in (-10,10):box(o,(x,2,17.3),(.4,50,.14),T,0)
    for y in (20,2,-16):box(o,(0,y,17.3),(8,.4,.14),T,0);ring(o,(0,y-8,17.3),4,.4,.14,T,Z,20)
    for s in S:
        for i,y in enumerate((22,8,-6,-20)):
            d=joint(f'Hangar_{side(s)}{i}',(s*17.4,y,18));loft(d,[[(s*x,yy,z) for x,z in ((13.6,16.6),(20,16.6),(20,19.4),(17.4,21.6),(13.6,21))] for yy in (y-5.6,y+5.6)],W,.4);m=face(-s,0);box(d,(s*13.5,y,18.6),(8.6,3.2,.5),A,.1,m);box(d,(s*13.3,y,18.6),(7.4,2.2,.6),L,0,m);marker(f'Launch_{side(s)}{i}',(s*11,y,18.6),d)
        for y in (28,-26):pbox(o,(s*13,y,17.4),(3,3,1.4),W,.2)
    # nhà thờ lớn
    t=joint('Cathedral',(0,-54,16));y=-56
    slab(t,0,y,14,20,62,44,60,42,W,.35,.2);slab(t,0,y,20,21.2,64,46,62,44,A,.2,.2)
    for x in (-24,-14,14,24):wins(t,(x,y+22.3,17),FWD,8,6,3,M,L)
    slab(t,0,y,21,27,52,36,50,34,W,.35,.2);slab(t,0,y,27,28,53,37,51,35,W,.2,.2);wins(t,(-17,y+18,24),FWD,12,9,3,M,L);wins(t,(17,y+18,24),FWD,12,9,3,M,L)
    for s in S:wins(t,(s*31,y,17),out(s),24,18,3,M,L);wins(t,(s*26,y,24),out(s),20,14,3,M,L)
    [slab(t,0,y,a,b_,w_,d_,w_*.9,d_*.9,W,.3,.22) or slab(t,0,y,b_-.3,b_+.5,w_*.94,d_*.94,w_*.93,d_*.93,A if i_%2 else W,.1,.22) for i_,(a,b_,w_,d_) in enumerate(((27.6,35,38,29),(35,42,30,24),(42,49,24,19),(49,55,17.6,14.4),(55,60,12.4,10.6),(60,65,8,7.6)))];slab(t,0,y,64,74,4.6,4.6,1.6,1.6,A,.1,.3);disk(t,(0,y,78),.4,9,A,Z,6)
    for s in S:   # trụ ốp chính diện
        loft(t,[[(s*x+a,y+d+b_,z) for a,b_ in ((-1.5,-2),(1.5,-2),(1.5,1.6),(-1.5,1.6))] for x,d,z in ((9,19,21),(8.4,16.5,36),(5.4,11,50),(3,7.6,61))],W,.3)
        path(t,[(s*7,y+20.8,21),(s*6.4,y+18.4,34),(s*2.6,y+15.6,42),(s*2.8,y+11,54),(s*1.6,y+8,62)],1.0,A,1.0,.1)
        for x,yy,h,w_ in ((17,y+8,56,9),(27,y+13,45,7.4),(15,y-12,48,8),(26,y-14,38,7)):
            slab(t,s*x,yy,26,h-16,w_,w_,w_*.8,w_*.8,W,.25);slab(t,s*x,yy,h-16,h-14.6,w_*.96,w_*.96,w_*.9,w_*.9,A,.12);slab(t,s*x,yy,h-14.6,h-3,w_*.68,w_*.68,w_*.28,w_*.28,W,.15);roundpart(t,(s*x,yy,h-3.4),[(0,w_*.2),(7,.12)],A,Z,8)
            box(t,(s*x,yy+w_*.36,h-10),(1.2,.9,7),L,0);wins(t,(s*x,yy+w_*.46,h-19.6),FWD,w_*.7,4,2.6,M,L)
    arch=lambda w,h:[(-w,-h),(w,-h),(w,h*.35),(w*.6,h*.75),(0,h),(-w*.6,h*.75),(-w,h*.35)]
    c=(0,y+19.6,30);m=face(0,1,.06);panel(t,arch(5.6,10.4),m,c,2.4,A,O,.82,False)
    if q(1):
        for x in (-2.2,0,2.2):box(t,at(c,m,(x,-1.6,1.6)),(.4,14.6 if x else 17,.5),L,0,m)
        for yy in (-5,0,4):box(t,at(c,m,(0,yy,1.6)),(8.6,.4,.5),L,0,m)
    c=(0,y+11.4,50);m=face(0,1,.2);panel(t,arch(2.4,8.6),m,c,1.8,A,L,.7,False)
    h=joint('Halo',(0,y,71),t,(0,0,60));ring(h,(0,y,71),18,1.1,1.0,N if 0 else A,Z,40);ring(h,(0,y,71.05),18.1,.5,1.3,H,Z,40)
    for a in range(3):d=V((cos(a*tau/3),sin(a*tau/3),0));beam(h,V((0,y,71))+d*1,V((0,y,71))+d*18,.28,A,.28)
    # sáu cánh
    for s in S:
        for i,(rt,ln,ch,up_) in enumerate((((44,-47,36),62,17,.36),((43,-44,19),60,16,.22),((38,-40,4),52,13,.12))):
            r0=V((s*20,-54,(24,14,5)[i]));hb=V((s*rt[0],rt[1],rt[2]));j=joint(f'Wing_{side(s)}{i}',hb,turn=(0,s*-10,0));d=(hb-r0).normalized()
            beam(o,r0,hb,7,M,6.4,.5);beam(o,r0+d*2,r0+d*(hb-r0).length*.45,9.4,A,7.6,.6);beam(o,r0+d*(hb-r0).length*.6,hb-d*1,8.4,A,7,.5);pbox(o,r0,(8,14,11),W,.5,trim=.85)
            u=V((s*.9,.34,up_)).normalized();n=V((s*-.3,.92,.12));n=(n-u*n.dot(u)).normalized();v=n.cross(u);v=v if v.z>0 else -v;mm=K.axes(u,v,u.cross(v))
            disk(o,hb,5.6,8,B,n,16);ring(o,hb+n*4.2,4.4,1.2,1,A,n,16);disk(o,hb+n*4.3,2.7,.9,L,n,14)
            box(j,hb+u*7,(11,8,6),M,.4,mm);box(j,hb+u*9,(9,10,7),A,.5,mm)
            c=hb+u*12;k=ch/17
            pts=[(0,-6*k),(6,-10*k),(ln-15,-10*k),(ln-4,-2*k),(ln,3*k),(ln-4,7*k),(ln-13,9.6*k),(20,9.6*k),(8,5*k),(0,3.4*k)]
            loft(j,[[at(c,mm,(x*f+(1-f)*ln*.48,y_*f,t)) for x,y_ in pts] for f,t in ((.95,-2.6),(1,-1.4),(1,1.4),(.95,2.6))],W,.3)
            fs=1 if (mm@V(Z)).dot(n)>0 else -1
            path(j,[at(c,mm,p) for p in ((ln-22,-10.2*k,0),(ln-15,-10*k,0),(ln-4,-2*k,0),(ln+.4,3*k,0),(ln-4,7*k,0),(ln-13,9.7*k,0))],2.2,A,4.4,.3)
            for sg in (1,-1):
                path(j,[at(c,mm,p) for p in ((1,2*k,sg*2.7),(9,3.4*k,sg*2.7),(13,6*k,sg*2.7),(26,8*k,sg*2.7))],2.6,A,.9,.1) if 0 else [poly(j,[(0,-1*k),(7,.6*k),(11,3.6*k),(24,6*k),(28,8*k),(14,6.8*k),(0,3*k)],sg*2.7,.6,A,0,mm,c)]
                poly(j,[(ln-27,6.4*k),(ln-10,6.4*k),(ln-7,4.4*k),(ln-24,4.4*k)],sg*2.8,.6,L,0,mm,c);poly(j,[(6,-5.6*k),(23,-5.6*k),(23,-7.2*k),(8,-7.2*k)],sg*2.8,.6,L,0,mm,c)
                box(j,at(c,mm,(29,-6.6*k,sg*2.4)),(8.4,5.6*k,1.6),A,.3,mm);box(j,at(c,mm,(29,-6.9*k,sg*3.1)),(6,3*k,.5),O,0,mm);box(j,at(c,mm,(29,-5.7*k,sg*3.35)),(5,.7,.3),L,0,mm);wins(j,at(c,mm,(37,-6*k,sg*2.6)),mm if sg>0 else mm@rot(Y,180),5,4,1.1,D,L)
            marker(f'Launch_Wing_{side(s)}{i}',at(c,mm,(29,-5*k,fs*6)),j)
            if i==0:disk(o,hb+V((0,0,8)),.9,9,W,Z,8);disk(o,hb+V((0,0,14)),.4,6,A,Z,6)
    c=joint('Core',(0,4,-14));box(c,(0,4,-15),(9,30,2.4),A,.4);box(c,(0,4,-16.4),(6,26,.8),L,.1);box(c,(0,4,-17),(2.4,20,.5),N,0);marker('FX_Core',(0,4,-19),c);end((0,0,14))

def abyss():
    o='Hull'
    BL=dict(ForeUp=([(128,8),(102,20),(62,31),(14,46),(11,31),(20,23),(30,10),(34,-2),(72,-4),(112,1)],15),AftUp=([(-10,46),(-88,25),(-106,18),(-66,10),(-40,19),(-24,17),(-11,30)],14),ForeLow=([(84,-15),(62,-21),(36,-24),(24,-25),(17,-34),(17,-52),(38,-48),(66,-37)],13),AftLow=([(-84,-6),(-50,-6),(-36,-12),(-27,-24),(-17,-34),(-17,-52),(-46,-42),(-76,-28)],13))
    j={}
    for n,(p,w) in BL.items():
        cy=sum(a for a,_ in p)/len(p);cz=sum(b for _,b in p)/len(p);b=j[n]=o
        loft(b,[[(x,cy+(y-cy)*k,cz+(z-cz)*k) for y,z in p] for x,k in ((-w,.93),(-w*.8,1),(w*.8,1),(w,.93))],lambda jj,i:P if i<0 else R if i in dict(ForeUp=(0,1,2),AftUp=(0,1),ForeLow=(0,1),AftLow=(0,1))[n] else M if jj==1 else P,.4)
        lx=dict(ForeUp=((82,-3.6,26),(50,-5,28)),AftUp=((-76,13,24),(-50,13.6,20)),ForeLow=((46,-44,26),),AftLow=((-44,-40,30),))[n]
        for y,z,l in lx:pbox(o,(0,y,z),(w*1.5,l,7),M,.4,trim=1);[greeble(o,(s*w*.75,y,z-1),out(s),l*.9,4,int(y)+90,8) or wins(o,(s*(w*.75+.1),y,z-2.2),out(s),l*.6,int(l*.5),.7) for s in S]
        # khung thép bên trong lòng vòng
    def side_(b,s,w,pts,c,t=.7,z0=0):loft(b,[[(s*(w+d),y,z) for y,z in pts] for d in (-.8,t)],c,.12)
    for s in S:
        A_=lambda n,pts,c,t=.7:side_(j[n],s,BL[n][1],pts,c,t)
        A_('ForeUp',[(110,14.6),(92,19.6),(82,16),(94,5),(113,3)],A,.9);A_('ForeUp',[(124,8),(114,12.5),(111,3)],W,.9)
        A_('ForeUp',[(29,38),(14.6,43),(14.6,38),(24,33)],A,.9);A_('ForeUp',[(29,38),(24,33),(30,24),(37,28)],A,.9);A_('ForeUp',[(37,28),(30,24),(40,19.5),(47,23)],A,.9);A_('ForeUp',[(47,23),(40,19.5),(43,8),(49,9.6)],A,.9)
        A_('ForeUp',[(72,8),(38,9.4),(34,3),(36,.4),(48,.4),(54,3.6),(70,3.6)],W,1.3)
        A_('AftUp',[(-13,42),(-19,42.6),(-28,33),(-24,30)],A,.9);A_('AftUp',[(-24,30),(-28,33),(-46,30),(-52,25)],A,.9);A_('AftUp',[(-84,24.6),(-92,22),(-95,17),(-86,18)],A,.9)
        A_('ForeLow',[(54,-24.4),(44,-24.4),(37,-34),(47,-33)],A,.9);A_('ForeLow',[(47,-33),(37,-34),(26,-46),(34,-45.6)],A,.9);A_('ForeLow',[(66,-33.6),(40,-42),(18.6,-48.6),(18.6,-51),(38,-46.6),(64,-36.6)],W,1.1)
        A_('AftLow',[(-61,-10),(-68,-10),(-58,-22),(-50,-22)],A,.9);A_('AftLow',[(-50,-22),(-58,-22),(-49,-36),(-41,-36)],A,.9);A_('AftLow',[(-18.6,-48.6),(-46,-37),(-74,-25),(-74,-27.6),(-46,-40.4),(-18.6,-51.4)],W,1.1)
        # dải cửa sổ, viền tím
        for y,z,l,n_ in ((84,3,24,14),(56,5.6,12,7),(48,-37.4,16,9),(-62,-28.4,18,10),(-56,20,14,7)):wins(o,(s*((14.9 if y>0 else 13.9) if z>-20 else 12.9),y,z),out(s),l,n_,1,D,H)
        for pts,w in (([(82,-15.6),(62,-21.4),(38,-24.4)],11.6),([(-82,-6.4),(-52,-6.6),(-38,-12.4)],11.6)):path(o,[(s*w,y,z+.4) for y,z in pts],1.6,L,1.2,0)
        # cung kẹp quanh hố đen
        for a0,a1 in ((52,18),(132,162),(222,200),(318,338)):
            pt=lambda r_,a,x:(s*x,r_*cos(radians(a)),r_*sin(radians(a)))
            am=[a0+(a1-a0)*t/3 for t in range(4)];path(o,[pt(27.4,a,9) for a in am],5.6,M,7,.3);path(o,[pt(26.2,a,13) for a in am],2.0,D,1.6,.1);path(o,[pt(26.2,a,13.9) for a in am],1.1,L,.6,0)
            for a in am[1:3]:beam(o,pt(24,a,9),pt(33,a,9),3.4,D,5,.2)
    path(o,[(0,-38,19.6),(0,-58,14.4),(0,-68,10)],24,D,1.4);[path(o,[(s*12.6,-34,18.4),(s*12.6,-56,14.6),(s*12.6,-66,10)],1.6,L,1.4,0) for s in S]
    # hố đen: cầu tối, vành thép và vành sáng
    c=joint('Core',(0,0,0),turn=(60,0,0));roundpart(c,(0,0,0),[(-19*cos(radians(a)),max(.3,19*sin(radians(a)))) for a in range(0,181,18)],B,X,28)
    ring(o,(0,0,0),23.2,4,9,M,X,40);ring(o,(0,0,0),24.4,1.6,12,D,X,40)
    for s in S:ring(o,(s*5,0,0),20.8,1.2,1.2,L,X,40);ring(o,(s*5.4,0,0),20.0,.5,1.0,N,X,40)
    if q(1):
        for i in range(24):
            a=i*tau/24
            for s in S:box(o,(s*4.8,23.6*cos(a),23.6*sin(a)),(1.2,1.0,2.6),R if i%2 else D,.1,rot(X,degrees(a)-90))
    # đĩa bồi tụ nghiêng
    dk=joint('Accretion',(0,0,0),turn=(0,0,40),weak=False);ax=(rot(X,-19)@V(Z))
    mk=K.basis(ax);nseg=56
    def fl(r0,r1,t,cc,wob=0,ph=0):
        L_=[]
        for i in range(nseg):
            a=i*tau/nseg;d=mk@V((cos(a),sin(a),0));f=1+wob*sin(a*3+ph)+wob*.6*sin(a*7+ph*2);L_.append([d*r0-ax*t,d*r1*f-ax*t*.4,d*r1*f+ax*t*.4,d*r0+ax*t])
        loft(dk,L_,cc,0,True)
    fl(20.4,23,.9,N,.01);fl(22.6,30,.72,L,.02,1);fl(29,33,.6,O,.02,2);fl(32.4,34.6,.55,N,.02,2);fl(34,41,.45,L,.025,3);fl(40,47,.36,O,.03,4);fl(46,49,.3,L,.035,4);fl(48.4,56,.2,O,.04,5)
    if q(1):
        for k_ in range(5):   # vệt xoáy
            a0=k_*tau/5;pp=[mk@V((cos(a0+t*.22)*(22+t*2.2),sin(a0+t*.22)*(22+t*2.2),0)) for t in range(9)]
            for sg in S:path(dk,[p+ax*sg*(.95-.06*t) for t,p in enumerate(pp)],.9,N,.3,0)
    r=random.Random(5);rk=joint('Rocks',(0,0,0),turn=(0,0,-25),weak=False)
    for i in range(26 if q(0) else 12):
        a=radians(r.choice((r.uniform(60,120),r.uniform(240,300))));rr=r.uniform(57,66);p=V((rr*cos(a)*.7,rr*sin(a)*(1 if sin(a)>0 else 1),0));p.z=-p.y*.34-r.uniform(1,7)+(2 if p.y<0 else 0);sz=r.uniform(.7,2.4)
        poly(rk,[(sz*r.uniform(.7,1.2)*cos(t*tau/6),sz*r.uniform(.7,1.2)*sin(t*tau/6)) for t in range(6)],0,sz*1.3,M,sz*.3,rot(X,r.uniform(0,180))@rot(Z,r.uniform(0,180)),p,.6)
    # sống giữa: tháp trên, kiếm dưới
    slab(o,0,0,24,34,8,9,12,13,M,.4);slab(o,0,0,34,50,12,13,11,12,M,.4);slab(o,0,0,50,56,14,15,13,14,P,.4);slab(o,0,0,56,58,18,19,16,17,W,.3)
    for s in S:
        box(o,(s*6.2,0,41),(1,2,17),L,.1);box(o,(s*6.6,3.6,40),(1.6,2.6,20),D,.2);box(o,(s*6.6,-3.6,40),(1.6,2.6,20),D,.2);wins(o,(s*7,0,53),out(s),9,6,1.4)
        for y in (9,-9):beam(o,(s*4,y*.6,46),(s*6,y*1.5,40),4,M,5,.3)
        for y in (12,-12):box(o,(s*3,y,-40),(8,16,12),M,.5,trim=.9);pbox(o,(s*4.4,y,-40),(8.6,5,14),R,.4)
    spike(o,(0,0,26),5,-1) if 0 else None
    k_=joint('Keel',(0,0,-36),turn=(0,0,0),travel=(0,0,-6));slab(k_,0,0,-46,-32,17,19,15,17,M,.4);slab(k_,0,0,-44,-41.4,20,22,20,22,A,.4);roundpart(k_,(0,0,-44),[(-56,.3),(-26,5.4),(-8,8.6),(0,9)],lambda jj,i:[C,M,M][jj] if i>=0 else M,Z,6)
    for s in S:
        loft(k_,[[(s*x,y,z) for y,z in ((-3.6,0),(3.6,0),(2.6,-16),(0,-27),(-2.6,-16))] for x in (6,9.6)],A,.3) if 0 else None
        beam(k_,(s*8.6,2,-46),(s*5.4,1.4,-70),3.4,A,1.2,.15)
        for y in (-4.4,5.6):beam(k_,(s*7.6,y,-34),(s*6.2,y*.7,-66),1.0,L,1,0)
        slab(k_,s*5.4,0,-34,-22,5,7,3,4,M,.3);roundpart(k_,(s*5.6,0,-22),[(0,2),(8,.2)],W,Z,6)
    marker('FX_Core',(0,0,0),c)
    # gai chúc xuống
    for i,(y,z,r_,h) in enumerate(((84,-3,5,29),(53,-2,6,10),(60,-32,3.6,19),(36,-40,6.4,38),(22,-46,3,18),(-22,-46,3,18),(-37,-38,6,36),(-66,-28,3.6,19),(-64,12,5,25),(-76,14,3,14),(-86,16,2.4,9))):
        s_=joint(f'Spike_{i}',(0,y,z)) if h>24 else 'Hull';slab(o,0,y,z-3,z+4,r_*3.4,r_*2.4,r_*4,r_*2.8,M,.3)
        for x in ((-6,6) if r_<4 else (0,)):spike(s_,(x,y,z-2),r_,h,(M,L,C if i%2 else A))
    # đài chỉ huy, pháo, tháp đuôi
    b=joint('Bridge',(0,42,34));tl=rot(X,0)
    slab(b,0,44,26,34,24,36,20,28,R,.3);z=tier(b,0,42,33,20,24,3.8,12,M,W,.34,.8,1.14);z=tier(b,0,41,z,17,20,3.4,10,M,W,.34,.8,1.14);z=tier(b,0,40,z,13,15,3.2,8,M,A,.34,.7,1.14);z=tier(b,0,40,z,8,10,2.8,5,M,W,.34,.6,1.1);orb(b,(0,44,z+2),3,W)
    for y,h in ((36,9),(33,15),(30,11)):slab(b,0,y,z-3,z+h*.6,3,3,1.8,1.8,M,.1);disk(b,(0,y,z+h*.8),.28,h*.5,M,Z,6)
    for y,h in ((56,9),(52,12)):mast(b,0,y,z-15,h+9,.3)
    for i,(y,z_,x,rr) in enumerate(((94,22,0,4),(74,28,0,4),(-34,39.6,0,3.4),(-56,34,0,3.4),(-74,29,0,3.4))):
        slab(o,x,y,z_-4,z_,12,11,8,8,R,.3)
        for s in S:gun(f'{side(s)}{i}',(s*4.6,y,z_-.2),rr*.72,2,o,3.4,4,s*-14 if y>0 else s*-166,(P,W,M))
    slab(o,0,100,17,21,20,15,16,12,P,.3);wins(o,(0,107.4,19),FWD,10,8,.9);[wins(o,(s*9.6,100,19),out(s),9,6,.9) for s in S]
    for y,z_ in ((62,-19),(74,-16)):slab(o,0,y,z_-1,z_+7,15,10,12,8,M,.3);slab(o,0,y,z_+7,z_+8.4,15,11,13,9,P,.2)
    for y,z_ in ((-50,-5),(-62,-5),(-74,-5)):slab(o,0,y,z_-2,z_+4,17,11,14,8,M,.3);wins(o,(8,y,z_+1),out(1),7,5,1);wins(o,(-8,y,z_+1),out(-1),7,5,1)
    loft(o,[[(x,y,z_) for x,y in ((-w,ya),(w,ya),(w,yb),(-w,yb))] for w,ya,yb,z_ in ((2.4,-84,-99,18),(1.8,-90,-98,30),(1,-94,-98,38))],P,.3);box(o,(0,-92.6,28),(4.6,2,12),R,.2);disk(o,(0,-110,18),.4,12,M,Y,6)
    end((0,10,-10))

def oblivion():
    o='Hull'
    oc=lambda w,zt,zb,c1=4,c2=3:[(-w+c1,zt),(w-c1,zt),(w,zt-c1),(w,zb+c2),(w-c2,zb),(-w+c2,zb),(-w,zb+c2),(-w,zt-c1)]
    # hai ray từ trường
    for s in S:
        rl=joint('Rail_'+side(s),(s*20,20,0),travel=(s*2,0,0));x0=s*20
        def seg(y0,y1,w,zt,zb,c,b=.4,e0=1):loft(rl,[[(x0+a*k,y,(zt+zb)/2+(z-(zt+zb)/2)*k) for a,z in oc(w,zt,zb)] for y,k in ((y0,e0),(y0-3.4 if e0<1 else y0-.1,1),(y1,1))],c,b)
        loft(rl,[[(x0+s*a,y,z) for a,z in ((-2,8),(6,8),(6,-7),(-2,-7))] for y in (124,-12)],M,.3)
        # đầu ray bọc trắng, nắp đỏ, khe lò
        seg(130,112,9,10.4,-9.6,W,.5,.86);panel(rl,[(-3,-6),(3.4,-6),(4,-2),(4,4),(1,7),(-3,7)] if s>0 else [(3,-6),(3,7),(-1,7),(-4,4),(-4,-2),(-3.4,-6)],FWD@rot(Y,0) if 0 else face(0,1),(x0+s*2.4,129.9,0),1.4,A,A,.9,False)
        for z in (-4,0,4):box(rl,(x0-s*4.8,130.2,z),(5.4,1.6,2),D,.1);box(rl,(x0-s*4.8,130.9,z),(4.4,.6,1.1),L,0)
        # vỏ trên và vỏ ngoài thành từng đoạn
        for y0,y1,zt in ((111.6,78,10.4),(77.4,46,10.4),(45.4,14,10),(13.4,-12,9.6)):
            loft(rl,[[(x0+s*a,y,z) for a,z in ((-8.4,zt-3.4),(-5,zt),(5,zt),(9.4,zt-4.4),(9.4,zt-8.6),(6,zt-8.6),(6,zt-6),(-8.4,zt-6))] for y in (y0,y1)],W,.4)
            loft(rl,[[(x0+s*a,y,z) for a,z in ((-7,-6.4),(6,-6.4),(8.4,-4.6),(8.4,-7.4),(5,-10),(-7,-10))] for y in (y0-2,y1+1)],P,.35);box(rl,(x0+s*7,(y0+y1)/2,-2.6),(2.4,abs(y1-y0),4.4),M,.2)
        m=face(s,0);p3=lambda y,z,a:(x0+s*a,y,z)
        for pp in (((110,6.4,9.4),(92,10.4,5),(79.4,10.4,5),(83,6.2,9.4)),((110,6.4,9.4),(83,6.4,9.4),(90,.6,9.4),(97,.6,9.4))):loft(rl,[[p3(y,z+d*.6,a+d) for y,z,a in pp] for d in (-.6,.7)],A,.1)
        poly(rl,[(-1.6,-4),(3.4,-4),(6.4,2.6),(1.4,2.6)] if s<0 else [(1.6,-4),(-1.4,2.6),(-6.4,2.6),(-3.4,-4)],.5,1.4,A,0,m,(x0+s*9.3,30,2.6));poly(rl,[(-1.4,-3),(1.4,-3),(4,1),(9,1),(9,2.8),(3,2.8)] if s<0 else [(1.4,-3),(-3,2.8),(-9,2.8),(-9,1),(-4,1),(-1.4,-3)],.5,1.4,A,0,m,(x0+s*9.3,18,2.4))
        box(rl,(x0+s*9.4,2,5),(.8,14,1.4),A,.1)
        wins(rl,(x0+s*8.6,56,-2.6),out(s),12,5,1.4,D,L);wins(rl,(x0+s*8.6,24,-3),out(s),9,4,1.2,D,L)
        path(rl,[(x0+s*9,90,-6),(x0+s*10,72,-6),(x0+s*10,40,-6)],1.8,M,1.8,.3);path(rl,[(x0+s*10,64,-5.6),(x0+s*10,46,-5.6)],1.6,O,1.6,.2);pbox(rl,(x0+s*8.6,8,-8),(5,26,6),W,.5,trim=.85);pbox(rl,(x0+s*9.4,-2,-3),(4,12,5),P,.4)
        for y in (77.6,45.6,13.6,60,28):pbox(rl,(x0+s*2,y,10.8),(6,5.4,2.4),M if y in (60,28) else P,.3,trim=.7);box(rl,(x0-s*7.6,y,-1),(3,2.4,14),M,.2)
        for y in (108,103):box(rl,(x0-s*8.4,y,-1),(1,2.6,10),L,.1)
        for y in (110.4,105.5,100):box(rl,(x0-s*8,y,-1),(2.6,2.2,14),M,.2)
        # cuộn từ phát sáng dọc lòng ray
        nc=30 if q(0) else 15 if q(1) else 8
        disk(rl,(x0-s*5.6,43,-1),4.4,110,O,Y,12)
        for i in range(nc):
            y=96-i*106/(nc-1);w_=106/nc;ring(rl,(x0-s*5.6,y,-1),5.7,1.7,w_*.52,B if i%5 else M,Y,16);ring(rl,(x0-s*5.6,y-w_*.5,-1),5.0,1.2,w_*.3,L,Y,16)
        for i in range(4):marker(f'FX_Coil_{side(s)}{i}',(x0-s*10,96-i*32,-1),rl)
    # luồng hạt giữa hai ray
    bm=joint('Beam',(0,40,-6),weak=False);box(bm,(0,58,-6.6),(16,146,.5),O,0);box(bm,(0,58,-6.2),(11,146,.6),L,0);box(bm,(0,58,-5.8),(7,146,.6),N,0)
    c=joint('Core',(0,-14,0));box(c,(0,-17,1),(24,4,17),D,.3);box(c,(0,-14.8,0),(17,.8,11),O,.2);box(c,(0,-14.2,0),(11,.8,7),L,.2);box(c,(0,-13.6,0),(5,.8,3.4),N,.1);marker('FX_Core',(0,-10,0),c);marker('Muzzle_Main',(0,132,-4),c)
    for z in (9.6,11.8):box(o,(0,-15,z),(25,3,1.2),P,.1);box(o,(0,-13.4,z),(18,.4,.5),H,0)
    # cổng vòm và thân trạm
    for s in S:
        loft(o,[[(s*x,y,z) for x,z in ((12,20),(22,20),(33,12),(33,-9),(24,-13),(24,8),(18,13),(12,13))] for y in (-10,-32)],W,.6);pbox(o,(s*28.6,-9.4,0),(6,3,15),P,.4);pbox(o,(s*33.6,-20,0),(2.4,14,12),M,.3);box(o,(s*17,-9.6,16.6),(8,1.2,4),W,.2)
    pbox(o,(0,-20,16.8),(25,22,8.4),A,.5,trim=.9);box(o,(0,-8.8,16.6),(16,.8,3.6),A,.15)
    P8=lambda w,y0,y1,c:[(-w+c,y0),(w-c,y0),(w,y0-c),(w,y1+c),(w-c,y1),(-w+c,y1),(-w,y1+c),(-w,y0-c)]
    def pl(w,y0,y1,c,z0,z1,cc,k=1,b=.4):loft(o,[[(x*f,(y0+y1)/2+(y-(y0+y1)/2)*f,z) for x,y in P8(w,y0,y1,c)] for z,f in ((z0,1),(z1,k))],cc,b)
    pl(30,-14,-110,10,-13,8,M);pl(40,-28,-104,9,8,15,M,.98);pl(43,-26,-107,10,14.6,18,W,.97);pl(27,-14,-112,8,17.6,21.6,W,.97);pl(24,-17,-109,7,21.4,22,R,1,.1);pl(39,-30,-102,8,17.8,18.4,R,1,.1);pl(24,-20,-104,8,-18,-12.6,P,1);pl(16,-28,-96,6,-22,-17.6,M,1)
    for s in S:
        for y,l in ((-46,24),(-74,24),(-96,8)):wins(o,(s*39.9,y,11.6),out(s),l,int(l*.7),1.8)
        for f,(x,y) in ((face(s*.7,.7),(s*35.6,-32,)),):wins(o,(x,y,11.6),f,9,6,1.8)
        pbox(o,(s*37,-96,4),(16,26,20),W,.8,trim=.86);pbox(o,(s*45,-96,2),(2.4,18,10),A,.3,trim=.85);pbox(o,(s*40,-82,20),(9,12,5),W,.5,trim=.7);pbox(o,(s*32,-44,20),(13,9,5),W,.5,trim=.72);pbox(o,(s*32,-44,23),(5,3,1.4),M,.2);pbox(o,(s*30,-66,20.4),(8,10,4),P,.4,trim=.75);pbox(o,(s*16,-92,24),(9,8,5),W,.5,trim=.7);mast(o,s*17,-100,22,12,.4);mast(o,s*14,-101,22,10,.4)
        if q(1):
            for x,y0,y1 in ((10,-22,-104),(20,-30,-104),(36,-38,-92)):
                for i in range(12 if q(0) else 6):n_=12 if q(0) else 6;box(o,(s*x,y0+(y1-y0)*(i+.5)/n_,22.1 if x<30 else 18.5),(.4,(y0-y1)/n_*.6,.14),T,0)
        # trống lò phản ứng nằm ngang
        for i,(y,z) in enumerate(((-46,-4),(-74,1))):
            r_=11;d=joint(f'Drum_{side(s)}{i}',(s*46,y,z),turn=(30,0,0));ax=V((s,0,0));disk(o,(s*34,y,z),6,12,M,X,14)
            for a in range(6):v=V((0,cos(a*pi/3),sin(a*pi/3)))*7.4;beam(o,V((s*31,y,z))+v,V((s*40,y,z))+v,1.6,B,1.6,.1)
            roundpart(d,(s*49,y,z),[(-10.4,8.6),(-9.6,10.2),(-7.4,10.2),(-7.2,r_),(15,r_),(15.6,r_*1.04),(18,r_*1.0),(21,r_*.86),(21,r_*.68),(17,r_*.62)],lambda j,i_:[M,M,M,W,M,M,M,D,D][j] if i_>=0 else D,ax,24)
            ring(d,(s*39.4,y,z),9.6,1.6,1.4,L,X,24);ring(d,(s*52,y,z),r_*1.012,.8,5,A,X,24);ring(d,(s*45,y,z),r_*1.02,.6,.7,D,X,24);ring(d,(s*58,y,z),r_*1.02,.6,.7,D,X,24)
            disk(d,(s*67,y,z),6.7,1.2,O,X,20);disk(d,(s*67.7,y,z),4.8,1,L,X,18);disk(d,(s*68.3,y,z),2.6,.8,N,X,14)
            for a in range(8):v=V((0,cos(a*pi/4),sin(a*pi/4)));beam(d,V((s*65,y,z))+v*10.6,V((s*70.4,y,z))+v*8.4,2,M,1.6,.2)
            pbox(o,(s*47,y,z-11.4),(12,7,3),P,.4,trim=.8);beam(o,(s*46,y,z-11),(s*28,y,z-10),4,M,3.4,.3);marker(f'FX_Drum_{side(s)}{i}',(s*67,y,z),d)
        # tấm tản nhiệt chữ V
        h=V((s*38,-98,20));rd=joint('Radiator_'+side(s),h,turn=(0,s*-14,0));u=V((s*.8,-.1,.6)).normalized();v=V((s*-.2,.78,-.6));v=(v-u*v.dot(u)).normalized();m=K.axes(u,v,u.cross(v));box(o,h,(7,12,5),P,.4);beam(rd,h,h+u*6,5,M,4,.3)
        panel(rd,[(4,-11),(30,-15),(33,-12),(33,12),(30,15),(4,11)],m,h,1.6,A,M,.86)
        if q(1):
            for i in range(9):
                for sg in S:box(rd,at(h,m,(18.6,-9.6+i*2.4,sg*1.15)),(24,.9,.5),D,0,m)
        engine(side(s)+'0',(s*18,-114,2),9,18,cols=(M,A,P,D));engine(side(s)+'1',(s*37,-110,2),6,12,cols=(M,A,P,D))
    # tháp điều khiển bát giác
    t=joint('Bridge',(0,-44,22));y=-44;pbox(t,(0,y,23.4),(24,24,4),M,.4,cut=.3,trim=.9);roundpart(t,(0,y,25),[(0,9.6),(6,8.4),(6.6,8),(9.6,7.4),(10.2,7.6),(16,6)],lambda j,i:[W,M,A if 0 else M,M,W][j] if i>=0 else W,Z,8);ring(t,(0,y,33.2),7.9,.6,1.4,A,Z,8)
    roundpart(t,(0,y,41),[(0,6),(2.4,12),(2.8,12.6),(6,12.8),(6.4,13.4),(8,12.4),(9,10)],lambda j,i:[W,M,D,M,A,W][j] if i>=0 else R,Z,8)
    for i in range(8):a=(i+.5)*tau/8;rr=12.7*cos(pi/8);wins(t,(rr*cos(a),y+rr*sin(a),45.4),face(cos(a),sin(a)),8,6,1.8)
    for x,yy,h in ((-3,0,9),(0,2,16),(3,-3,11),(-6,-4,8)):mast(t,x,y+yy,50,h,.42)
    box(t,(0,y+2,62),(5,.5,.5),M,0);disk(t,(7,y-2,51.6),1,3.6,M,Z,8);orb(t,(7,y-2,55),3.4,W);end((0,0,8))

def omega():
    o='Hull';G_=C
    P8=lambda w,d,c:[(-w+c,-d),(w-c,-d),(w,-d+c),(w,d-c),(w-c,d),(-w+c,d),(-w,d-c),(-w,-d+c)]
    def lay(par,y,rows,cc,b=.35,cy=.34):loft(par,[[(x,y+yy,z) for x,yy in P8(w,d,min(w,d)*cy)] for z,w,d in rows],cc,b)
    y0=-22
    # chóp ngược nhiều tầng: (z đáy, z đỉnh, nửa rộng, nửa dài)
    TI=[(20,31,88,54),(8,18,90,55),(-6,6,78,50),(-18,-8,65,44),(-30,-20,50,36),(-42,-32,37,28),(-52,-44,26,21)]
    for i,(z0,z1,w,d) in enumerate(TI):
        lay(o,y0,[(z0,w*.94,d*.94),(z1,w*.97,d*.97)],A if i>4 else M if i%2 else P);lay(o,y0,[(z1-.2,w*1.0,d*1.0),(z1+.7,w*1.07,d*1.08),(z1+2.2,w*1.06,d*1.07)],G_ if i in (1,2,4,5) or i==0 else G_,.2);lay(o,y0,[(z1+2.1,w*.99,d*.99),(z1+2.4,w*.99,d*.99)],R,.05)
        for nx,ny,ln,off in ((0,1,w*1.2,d*.955),(0,-1,w*1.2,d*.955),(1,0,d*1.2,w*.955),(-1,0,d*1.2,w*.955)):
            m=face(nx,ny,-.02);k_=4 if ln>90 else 3 if ln>50 else 2
            for t in range(k_):
                p=((t-(k_-1)/2)*ln/k_*.98);c=V((nx*off,y0+ny*off,(z0+z1)/2+1.4))+m@V((p,0,0));wins(o,c,m,ln/k_*.62,int(ln/k_*.62*.62),1.3)
                greeble(o,at(c,m,(0,-4,-.6)),m,ln/k_*.7,3.6,i*11+t+int(nx*3+ny*7),3,(P,M,R,G_),H)
        cc=min(w,d)*.34
        for sx in S:
            for sy in S:wins(o,(sx*(w-cc/2)*.955,y0+sy*(d-cc/2)*.955,(z0+z1)/2+1),face(sx,sy),cc*.95,int(cc*.7),1.3)
    # mũi chóp đỏ gân vàng
    lay(o,y0,[(-100,.3,.3),(-78,6.4,5.6),(-54,17,14)],lambda j,i:(A if i%2==0 else P) if i>=0 else P,.2)
    c=joint('Tip',(0,y0,-78));
    for a in range(8):
        v=V((cos(a*pi/4),sin(a*pi/4)*.84,0));m=face(cos(a*pi/4),sin(a*pi/4)*.84,-.4)
        if a%2==0:path(o,[V((0,y0,-50))+v*19.4,V((0,y0,-66))+v*12.6,V((0,y0,-80))+v*6.8],3.6,G_ if 0 else O,1.8,.2);[beam(o,V((0,y0,z+2.4))+v*r_,V((0,y0,z-1))+v*(r_-1.4),6.4,G_,2,.2) for z,r_ in ((-52,20),(-68,12.6),(-80,7.4))];beam(c,V((0,y0,-82))+v*5.6,V((0,y0,-98))+v*.8,.9,L,.8,0)
        else:path(o,[V((0,y0,-32))+v*30,V((0,y0,-46))+v*24.4,V((0,y0,-64))+v*14],8.4,A,2.4,.3)
    box(c,(0,y0,-79),(11,10,1.4),G_,.2,rot(Z,45))
    # nêm mũi vàng lớn
    def nz(y,w,zt,zs,zm,zb,k=.86):return [(-w*k,y,zt),(w*k,y,zt),(w,y,zs),(w*.72,y,zm),(1.2,y,zb),(-1.2,y,zb),(-w*.72,y,zm),(-w,y,zs)]
    loft(o,[nz(122,11,19,14,4,-10),nz(108,18,25,18,3,-30),nz(84,27,29,21,5,-18),nz(50,34,32,23,8,-6),nz(14,38,33,24,10,2)],lambda j,i:[R,P,P,A,M,A,P,P][i] if i>=0 else P,.4)
    for s in S:
        loft(o,[[(s*x,y,z) for x,y,z in p] for p in (((0,132,19),(0,129,2),(0,124,6),(0,125,20)),((9,130,22),(11,126,3),(10,120,4),(9,121,24)),((20,114,28),(21,110,10),(18,106,8),(17,108,29)),((23,104,30),(24,102,19),(20,98,18),(20,100,30)))],G_,.4)
        path(o,[(s*21.6,103,28),(s*28.6,83,30.4),(s*35.6,50,33),(s*39,16,34)],3.4,G_,3,.35)
        loft(o,[[(s*x,y,z) for x,y,z in p] for p in (((0,116,-4),(0,103,-33),(0,99,-30),(0,113,-2)),((6,114,-2),(1.4,102,-32),(1.4,97,-28),(6,110,0)))],G_,.2);beam(o,(s*7,118.6,3),(s*2.4,112,-14),1.6,L,1.2,0)
        path(o,[(s*1.6,103,-32),(s*4,88,-20),(s*8,66,-8)],2.2,G_,2,.2)
        for y,x,n_ in ((94,23.2,12),(66,30.2,14),(40,34.6,12)):
            m=face(s,.26 if y>60 else .14,-.5);wins(o,(s*(x-.6),y,17),m,20,n_,1.8);wins(o,(s*(x+.3),y,24.6),face(s,.26 if y>60 else .14),16,n_-3,1.3)
        for y,w,zm,zb,l in ((97,21.6,4,-25,15),(80,28,5.4,-17,15),(63,32,7,-10,15)):
            c=V((s*(w*.72*.6+.5),y,zm*.6+zb*.4));m=face(s*(zm-zb),.1*w,-w*.72);h_=hypot(zm-zb,w*.72)*.36;panel(o,[(a if s>0 else -a,b_) for a,b_ in (((-l*.5,-h_),(l*.36,-h_),(l*.5,h_),(-l*.3,h_)) if s>0 else ((l*.36,-h_),(-l*.5,-h_),(-l*.3,h_),(l*.5,h_)))],m,c,1.2,D,A,.94,False)
        path(o,[(s*33,60,9),(s*29,54,20),(s*36,46,27)],2.4,G_,2,.2)
    slab(o,0,62,31,33.4,48,76,44,72,R,.2,.2);loft(o,[[(x,y,z) for x,y in ((-6,18),(6,18),(5,100),(-5,100))] for z in (33.3,33.9)],A,.05)
    for s in S:path(o,[(s*7,20,33.9),(s*6,98,33.7)],.8,G_,.6,0)
    pbox(o,(0,108,28.6),(20,14,5),P,.4,trim=.8);wins(o,(0,114.7,28),FWD,12,8,1.4)
    for n_,x,y in (('Main0',0,86),('Main1',14,60),('Main2',-14,60)):gun(n_,(x,y,33.4),6.2,2,o,2.6,6,cols=(G_,P,M),fat=.15)
    # tầng thượng, bệ tinh thể
    lay(o,y0,[(33,74,45),(39,72,44)],P);lay(o,y0,[(38.8,76,47),(40.6,75,46)],G_,.2);lay(o,y0,[(40.5,58,36),(46,57,35)],M);lay(o,y0,[(45.8,60,38),(47.6,59,37)],G_,.2)
    for z,d,w,n_ in ((36,45,98,46),(43,36,76,36)):wins(o,(0,y0+d*.99,z),FWD,w*.8,n_,1.6);wins(o,(0,y0-d*.99,z),AFT,w*.8,n_,1.6);[wins(o,(s*(72.9 if z<40 else 57.3),y0,z),out(s),30 if z<40 else 24,16,1.6) for s in S]
    for z,w,d in ((33,84,51),(40.7,72,43),(47.7,56,34)):lay(o,y0,[(z-.3,w,d),(z+.25,w,d)],R,.05)
    t=joint('Throne',(0,-28,47));z=tier(t,0,-28,47,34,26,6,16,M,G_,.3,1.6,1.06);slab(t,0,-28,z,z+4,22,18,16,13,P,.3);slab(t,0,-28,z+4,z+5.4,18,15,15,12,G_,.2);zc=80
    c=joint('Core',(0,-28,zc),t,(0,0,60));K.roundpart(c,(0,-28,zc),[(-17,.4),(-2,10),(2,16.6),(6,15),(17,.4)],lambda j,i:[A,O,O,L][j] if i>=0 else O,Z,8) if 0 else K.roundpart(c,(0,-28,zc),[(-20,.3),(1.6,20.4),(4,19),(18.4,.3)],lambda j,i:(O if (i+j)%2 else L) if i>=0 else O,Z,8)
    K.roundpart(c,(0,-28,zc),[(-19,.5),(-14,3.4)],N,Z,8);marker('FX_Core',(0,-28,zc),c)
    pts=[];r_=26
    for i in range(24):
        a=i*tau/24
        if 200<degrees(a)<340:continue
        pts.append((a,V((r_*cos(a),-28,zc+r_*sin(a)))))
    pts.sort(key=lambda p:(p[0]+pi*.6)%tau)
    path(t,[p for _,p in pts],3.4,M,5,.3)
    for k_,(a,p) in enumerate(pts):
        if k_%3==1:a2=degrees(a);box(t,p,(5.6,6.4,7.4 if k_%2 else 8.6),G_,.4,rot(Y,-a2)@I)
    for s in S:
        box(t,(s*26.6,-28,zc),(9,7,7),G_,.5);path(t,[(s*25.6,-28,zc-3),(s*20,-28,zc-18),(s*14,-28,51)],6,G_,6,.4);path(t,[(s*19,-20,zc-16),(s*16,-17,60),(s*15,-17,49)],4.4,G_,5,.3);beam(t,(s*17,-26,60),(s*8,-26,60),2.4,O,2,.2)
    slab(t,0,-28,zc+23,zc+30,9,8,7,6,G_,.4);slab(t,0,-28,zc+29,zc+44,6,5,1,1,G_,.2)
    for s in S:loft(t,[[(s*x,-28+yy,z) for x,yy in ((4,-2),(7.4,-2),(7.4,2),(4,2))] if z<zc+30 else [(s*x,-28+yy,z) for x,yy in ((4.6,-.3),(5,-.3),(5,.3),(4.6,.3))] for z in (zc+22,zc+29,zc+40)],P,.2)
    # bốn vuốt vương miện
    for s in S:
        for n_,r0,mid,tip,k in (('A',(74,-26,46),(108,-30,72),(90,-28,104),1.3),('B',(44,-42,50),(60,-46,82),(43,-44,112),1.15)):
            f=lambda p:V((s*p[0],p[1],p[2]));a,b_,e=f(r0),f(mid),f(tip);j=joint(f'Claw_{side(s)}{n_}',a,turn=(0,s*-10,0));pbox(o,a+V((0,0,-2)),(20*k,16*k,8),P,.5,trim=.85);box(o,a+V((0,0,2.4)),(17*k,14*k,2.6),G_,.4)
            y_=V((0,1,0));d1=(b_-a).normalized();d2=(e-b_).normalized()
            def rg(p,d,w,th):u=y_.cross(d).normalized()*s;u=u if u.x*s>0 else -u;return [p-u*w-y_*th,p+u*w-y_*th*.8,p+u*w+y_*th*.8,p-u*w+y_*th]
            bis=(d1+d2).normalized();e1=b_+(e-b_)*.5
            for w0,w1,cc,xo,kk in ((-1,.35,P,0,1),(.2,1,G_,0,1.12)):
                L_=[]
                for p,d,w,th in ((a,d1,6.4,5),(a+(b_-a)*.55,d1,7,5),(b_,bis,8.4,5),(e1,d2,5.4,3.8),(e,d2,.5,.4)):
                    u=y_.cross(d).normalized();u=u if u.x*s>0 else -u;w*=k;th*=k*kk
                    if cc==G_ and p==a:p=a+(b_-a)*.2
                    L_.append([p+u*w*w0-y_*th,p+u*w*w1-y_*th*.8,p+u*w*w1+y_*th*.8,p+u*w*w0+y_*th])
                loft(j,L_,cc,.35)
            for p0,p1 in ((a+(b_-a)*.3,a+(b_-a)*.8),(b_+(e-b_)*.12,b_+(e-b_)*.42)):
                u=y_.cross((p1-p0).normalized());u=u if u.x*s>0 else -u
                for sg in S:beam(j,p0-u*2.6*k+y_*sg*5.1*k,p1-u*2.4*k+y_*sg*(5.1 if p0.z<b_.z else 4.5)*k,1.3,L,.8,0)
            marker(f'FX_Claw_{side(s)}{n_}',e,j)
    # khoang phóng rực lửa có sân đáp
    for s in S:
        for i,(y,z,w,x) in enumerate(((-2,-1,20,78),(-10,-24,18,52))):
            m=out(s);dock(f'{side(s)}{i}',(s*x,y,z+1),m,w,9,9,frame=G_,floor=R,lamp=L);box(o,(s*(x+9),y,z-4.4),(20,w*1.5,1.6),G_,.3);box(o,(s*(x+9),y,z-3.5),(18.6,w*1.4,.4),R,0);box(o,(s*(x-3.4),y,z+.6),(1,w*.8,5),O,0);[box(o,(s*(x+9),y+q_*w*.5,z-3.2),(16,.4,.14),T,0) for q_ in S]
    # cờ trận
    def flag(p,m,w,h):panel('Hull',[(-w,h),(-w,-h*.6),(0,-h),(w,-h*.6),(w,h)],m,p,.8,G_,A,.8,True);box('Hull',at(p,m,(0,h,0)),(w*2.6,1.6,2),G_,.2,m)
    for s in S:
        flag((s*72,y0+50,20),face(s*.7,.7),6,13);flag((s*91,y0+16,20),out(s),6,13);flag((s*56,y0+40,-14),face(s*.7,.7),5,12);flag((s*52,y0+46.4,34),face(s*.2,1),4,8)
    # sáu đảo pháo vệ tinh nối bằng cầu
    for s in S:
        for i,(x,y,z,w,l,up_) in enumerate(((132,-6,20,20,32,1),(124,6,-7,16,24,0),(104,12,-29,12,19,0))):
            j=joint(f'Island_{side(s)}{i}',(s*x,y,z),travel=(s*4,0,0));mm=rot(Z,-s*62)   # mũi hướng ra trước, chếch ngoài
            f=lambda a,b_,c_:V((s*x,y,z))+mm@V((a,b_,c_))
            sh=lambda k,zz:[f(a*k,b_*k,zz) for a,b_ in ((-w*.7,-l),(w*.7,-l),(w,-l*.1),(w*.62,l*.8),(-w*.62,l*.8),(-w,-l*.1))]
            loft(j,[sh(.3,-w*.9),sh(.72,-w*.34),sh(1,1),sh(1,3.4)],lambda jj,i_:([A if i_%2 else P,P,P][jj]) if i_>=0 else R,.4)
            rim=[(-w*.7,-l),(w*.7,-l),(w,-l*.1),(w*.62,l*.8),(-w*.62,l*.8),(-w,-l*.1)];path(j,[f(a,b_,2.6) for a,b_ in rim+rim[:1]],2.6,G_,3,.3)
            loft(j,[[f(a,b_,c_) for a,b_,c_ in p] for p in (((-w*.66,l*.7,4.4),(w*.66,l*.7,4.4),(w*.7,l*.62,-2),(-w*.7,l*.62,-2)),((-w*.4,l*1.02,3.4),(w*.4,l*1.02,3.4),(w*.22,l*.8,-w*.74),(-w*.22,l*.8,-w*.74)))],G_,.35)
            for sg in S:box(j,f(sg*w*.86,-l*.2,-2.4),(1.6,l*.5,2),D,.1,mm);box(j,f(sg*w*.92,-l*.2,-2.6),(1,l*.4,1),L,0,mm)
            gun(f'I{side(s)}{i}',tuple(f(0,l*.36,3.4)),w*.24,2,j,2.6,6,-s*62,(G_,P,M))
            zt=3.4
            if i<2:
                for w1,h_ in ((.62,4),(.44,3.6)):
                    if i and w1<.5:continue
                    loft(j,[[f(a*w*w1*k,-l*.42+b_*l*w1*.5*k,zc_) for a,b_ in rect(1,1,.3)] for zc_,k in ((zt,1),(zt+h_*.7,.96),(zt+h_*.72,1.14),(zt+h_,1.06))],lambda jj,i_:[M,G_,G_][jj] if i_>=0 else P,.2)
                    for sg in (1,-1):wins(j,f(0,-l*.42+sg*l*w1*.505,zt+h_*.38),mm@face(0,sg),w*w1,7,1.1)
                    zt+=h_
            for a,h_ in ((-3,9),(0,13),(3,8)) if i<2 else ((0,6),):mast(j,*f(a,-l*.42,zt),h_,.45)
            marker(f'FX_Island_{side(s)}{i}',f(0,0,-w*.9),j);e0=V((s*(82 if i==0 else 70 if i==1 else 50),y0+6,z-1));e1=f(0,0,-1)-V((s*w*.6,0,0));beam(o,e0,e1,9-i,M,5,.4);beam(o,e0+V((0,0,2.6)),e1+V((0,0,2.6)),6-i,A,1,.1)
            for sg in S:beam(o,e0+V((0,sg*(4.6-i*.5),2)),e1+V((0,sg*(4.6-i*.5),2)),1,G_,1.6,.1)
            beam(o,e0+V((0,0,-9)),e0+(e1-e0)*.7+V((0,0,-2)),3,P,3,.3)
        engine(side(s),(s*28,-70,14),9,18,cols=(M,G_,P,D));engine(side(s)+'2',(s*22,-64,-10),7,14,cols=(M,G_,P,D))
    end((0,0,10))
