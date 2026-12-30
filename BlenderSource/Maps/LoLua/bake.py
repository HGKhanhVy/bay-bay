import bpy, math, bmesh, random, sys, os, json
from mathutils import Vector as V
from math import tau,sin,cos,pi,radians
from pathlib import Path
D=Path(__file__).resolve().parent
final='final' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name='SKY BANG  |  06   Lo Lua'
sc.unit_settings.system='METRIC'
R=random.Random(103)
U=R.uniform
S=.355
tilt=radians(13)
def wp(p):return V((p[0]-900,p[1]-40,p[2]-100))*S
def Z(py,y):return (470.5-py-y*sin(tilt))/cos(tilt)
def grp(n):
 global col
 col=bpy.data.collections.new(n);sc.collection.children.link(col);return col
def color(h):
 return tuple(((v/255+.055)/1.055)**2.4 if v>10 else v/3294.6 for v in bytes.fromhex(h))+(1,)
def mat(n,h,e=0,metal=0):
 m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=color(h)
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 p.inputs['Base Color'].default_value=color(h);p.inputs['Metallic'].default_value=metal
 p.inputs['Roughness'].default_value=.74 if not metal else .36
 if e:
  p.inputs['Emission Color'].default_value=color(h);p.inputs['Emission Strength'].default_value=e
 return m
def node(m,t,x,y):
 n=m.node_tree.nodes.new('ShaderNode'+t);n.location=x,y;return n
def wire(m,a,o,b,i):m.node_tree.links.new(a.outputs[o],b.inputs[i])
rocks=[mat('Basalt | '+str(i),h,.12) for i,h in enumerate(['4b3b51','514057','624452','493849','55415a','694b59','463651'])]
tops=[mat('Oxide | '+str(i),h,.16) for i,h in enumerate(['957069','765862','8f696c','735b6a'])]
sod=mat('Saffron moss','bea834',.2)
crust=mat('Caldera | hot rim','ff5104',3)
gold=mat('Flow | yellow','ff9e0a',3)
light=mat('Ejecta | bright','ffdc39',4)
white=mat('Ceramic','fcf0e2',.26,.13); ochre=mat('Rescue orange','ff9709',.13,.3)
iron=mat('Titanium','45415a',.1,.55); silver=mat('Pipe','b5a6ae',.16,.55); window=mat('Glass','17324c',.3,.35); cyan=mat('Pilot beacon','41edff',5)
def ramp(m,source,j,pairs):
 n=node(m,'ValToRGB',-490,450);r=n.color_ramp;r.elements.remove(r.elements[1])
 for k,(a,h) in enumerate(pairs):
  q=r.elements.new(a) if k else r.elements[0];q.position=a;q.color=color(h)
 wire(m,source,j,n,0);p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 for t in ['Base Color','Emission Color']:wire(m,n,0,p,t)
def noise(m,f):
 a=node(m,'TexCoord',-1550,500);n=node(m,'TexNoise',-1280,500);n.inputs['Scale'].default_value=f;n.inputs['Detail'].default_value=4;wire(m,a,'Object',n,0);return n
ramp(sod,noise(sod,.085),0,[(.26,'5a5528'),(.49,'888024'),(.64,'ae991d'),(.8,'e2c728')])
def lava(n,f,fall=False):
 m=mat(n,'ff5800',1.63)
 if fall:
  t=node(m,'TexCoord',-1390,0);a=node(m,'VectorMath',-1150,0);a.operation='MULTIPLY';a.inputs[1].default_value=(1,1,.055);wire(m,t,'Object',a,0)
  b=node(m,'TexNoise',-850,0);b.inputs['Scale'].default_value=f;b.inputs['Detail'].default_value=3.2;wire(m,a,0,b,0)
  ramp(m,b,0,[(.23,'be1a00'),(.45,'ff4200'),(.59,'ff9404'),(.72,'ffed42')])
 else:
  a=noise(m,f*.65);b=node(m,'VectorMath',-1030,600);b.operation='SCALE';b.inputs['Scale'].default_value=8;wire(m,a,'Color',b,0)
  c=node(m,'VectorMath',-830,500);wire(m,b,0,c,0);wire(m,next(x for x in m.node_tree.nodes if x.type=='TEX_COORD'),'Object',c,1)
  d=node(m,'TexVoronoi',-660,500);d.feature='DISTANCE_TO_EDGE';d.inputs['Scale'].default_value=f;wire(m,c,0,d,0)
  ramp(m,d,0,[(.008,'ffb506'),(.02,'ff9700'),(.06,'ff5700'),(.14,'ef3500'),(.4,'af1700')])
 return m
pool=lava('Magma | convection cells',.063);run=lava('Magma | chutes',.36,True)
def obj(n,data):
 o=bpy.data.objects.new(n,data);col.objects.link(o);return o
def mesh(n,v,f,m,idx=None,bev=0,recalc=True):
 me=bpy.data.meshes.new(n);me.from_pydata([wp(p) for p in v],[],f);me.update()
 o=obj(n,me)
 for ma in m if type(m)==list else [m]:me.materials.append(ma)
 if idx:me.polygons.foreach_set('material_index',idx)
 if recalc:
  bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
 if bev:
  b=o.modifiers.new('Edge light','BEVEL');b.width=bev*S;b.segments=1;b.angle_limit=.48;b.harden_normals=True
 return o
def loft(name,rings,m,bev=0,caps=True,tri=False,top=None):
 n=len(rings[0]);f=[];ids=[]
 mats=list(m) if type(m)==list else [m]
 def side(q):
  i=R.randrange(len(mats)) if len(mats)>1 else 0
  if tri:
   a,b,c,d=q;f.extend([(a,b,c),(a,c,d)]);ids.extend([i,R.randrange(len(mats)) if R.random()<.52 else i])
  else:f.append(q);ids.append(i)
 for j in range(len(rings)-1):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;side((a,b,b+n,a+n))
 if caps:
  f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))]);ids.extend([0,len(mats) if top else 0])
  if top:mats.append(top)
 return mesh(name,sum(rings,[]),f,mats,ids,bev)
def ring(x,y,z,a,b,N=8,t=0):
 return [(x+a*cos(t+tau*i/N),y+b*sin(t+tau*i/N),z) for i in range(N)]
def cyl(n,x,y,z,a,b,h,m,N=8,t=0,bev=.45):
 return loft(n,[ring(x,y,z,a,a,N,t),ring(x,y,z+h,b,b,N,t)],m,bev)
def box(n,x,y,z,w,d,h,m,bev=.5,t=0):
 def face(k):return [(x+i*w*cos(t)/2-j*d*sin(t)/2,y+i*w*sin(t)/2+j*d*cos(t)/2,z+k) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 return loft(n,[face(0),face(h)],m,bev)
def bar(n,a,b,r,m,N=6):
 v=(V(b)-V(a)).normalized();l=v.orthogonal().normalized()*r;k=v.cross(l)
 return loft(n,[[V(p)+l*cos(tau*i/N)+k*sin(tau*i/N) for i in range(N)] for p in [a,b]],m)
def path(n,pts,r,m,N=6):
 for a,b in zip(pts,pts[1:]):bar(n,a,b,r,m,N)
def pillar(x,y,z,r,h,dx=0,dy=0,taper=.72,base=None,high=None):
 N=R.randint(5,8);t=U(0,6);a=[(cos(t+tau*(i+U(-.12,.12))/N),sin(t+tau*(i+U(-.12,.12))/N)) for i in range(N)]
 def band(k,s,c=0):return [(x+dx*k+i*r*s,y+dy*k+j*r*s,z-h*k+U(-c,c)) for i,j in a]
 return loft('Column',[band(1,taper),band(.45,U(.78,1.1),.04*h),band(.04,1),band(0,.93)],base or rocks,1.4,True,True,high or R.choice(tops))
def lamp(n,p,h,pow,r):
 l=bpy.data.lights.new(n,'POINT');l.energy=pow*1.46;l.color=color(h)[:3];l.shadow_soft_size=r*S;o=obj(n,l);o.location=wp(p)

body=grp('01   CALDERA   /   pierced massif')
# Broken scoria slopes, five irregular horizons
N=38;angles=[tau*(i+U(-.22,.22))/N for i in range(N)]
skirt=[U(.92,1.07) for i in angles]
def arc(x,y,z,rx,ry,dz,w):
 return [(x+rx*cos(t)*(1+w*(a-1)),y+ry*sin(t)*(1+w*(a-1)),z+U(-dz,dz)) for t,a in zip(angles,skirt)]
mass=loft('Vulcan  /  solid with galleries',[
 arc(722,-245,-300,14,22,6,.1),arc(820,-109,-145,221,195,44,1),
 arc(884,-16,-34,409,346,49,1.27),arc(892,38,62,473,424,17,1),
 arc(919,63,140,403,369,24,1),arc(951,95,211,334,299,15,1),
 arc(970,118,289,262,232,9,.49),arc(982,120,297,228,203,4,.25),
 arc(985,120,257,207,180,3,.1)],rocks,tri=True)
def carve(rings):
 cut=loft('tunnel cutter',rings,rocks[0],tri=True)
 md=mass.modifiers.new('bore','BOOLEAN');md.operation='DIFFERENCE';md.solver='EXACT';md.object=cut
 bpy.context.view_layer.objects.active=mass
 bpy.ops.object.modifier_apply(modifier=md.name)
 bpy.data.objects.remove(cut,do_unlink=True)
def gallery(y,k,ceiling,bed):
 x=796+.24*y
 return [(x+i*k,y,bed+(ceiling-bed)*j) for i,j in [(-1,0),(-1,.38),(-.9,.63),(-.68,.83),(-.37,.965),(-.13,1),(.24,.99),(.49,.93),(.82,.77),(1,.46),(1,0)]]
carve([gallery(*i) for i in [(-615,226,425,18),(-360,183,350,52),(-242,163,325,85),(-153,154,281,112),(-67,158,255,119),(53,153,229,96),(225,142,206,65),(460,135,199,46),(690,140,208,43)]])
# West and east cross-bore
def cross(x):
 y=99+.12*(x-900)
 return [(x,y+u,132+w) for u,w in [(-81,-56),(-92,5),(-76,43),(-37,69),(15,71),(66,56),(87,15),(83,-48),(40,-62),(-44,-62)]]
carve([cross(x) for x in (245,1540)])
rim=grp('02   CROWN   /   basalt organ pipes')
for i in range(42):
 t=tau*i/42
 a,b=cos(t),sin(t);x=985+237*a;y=120+210*b
 h=U(9,27)+(max(0,b)*17)+(24 if i in (6,16,17,21,36,37) else 0)
 if b<-.45:h*=.54
 if 30<=i<=31:continue
 pillar(x,y,292+h,U(22,31),U(60,83) if i not in (21,22,23,24,25,26,27) else 38,a*19,b*20)
# flank buttresses
for i in range(32):
 t=tau*(i+.33)/32;a,b=cos(t),sin(t)
 if b<0 and a<.05 and a>-.87:continue
 if abs(b)<.38 or (b>0 and abs(x0:=301*a+12)<165):continue
 x=945+301*a;y=98+269*b
 pillar(x,y,U(240,291),U(24,51),U(144,193),a*108,b*99,.84)
for x,y,z,r in [(617,-27,292,21),(577,-39,270,20),(523,-98,217,23),(482,-114,182,19),(1111,-179,172,28),(1072,-258,137,24),(1014,-270,148,26),(974,-278,147,23),(941,-299,99,23),(1264,-47,148,33),(1301,-11,130,26)]:
 pillar(x,y,z,r,128,(x-860)*.15,-32)
# frontal flutes
for x,y,z in [(458,-188,138),(481,-207,146),(530,-222,136),(564,-231,120),(599,-223,139),(616,-206,151),(653,-203,176),(863,-142,195),(883,-151,186),(906,-148,193)]:
 pillar(x,y,z,U(19,27),U(94,164),-11,-12)
for i in range(9):
 x=537+i*22;y=-318-U(-13,13)
 pillar(x,y,U(24,56),U(19,30),U(76,170),18,42)
grp('03   LAVA   /   magma shelf and falls')
loft('Caldera lake',[ring(985,120,249,218,197,62),ring(985,120,275,220,195,62)],pool)
def river(n,rows,m,th=4):
 # center, width measured on X
 return loft(n,[[(x-w/2,y,z),(x+w/2,y,z),(x+w/2,y,z-th),(x-w/2,y,z-th)] for x,y,z,w in rows],m)
def cascade(x,y,z,w,h,drift):
 rows=[(x,y+12,z-1,w*1.1),(x,y,z,w),(x+drift*.13,y-13,z-9,w*.94),(x+drift*.38,y-28,z-h*.21,w*.87),(x+drift*.8,y-43,z-h*.6,w*.64),(x+drift,y-45,z-h,w*.47)]
 fallmat=run.copy();fallmat.name='Incandescent flow'
 if h>150:
  n=node(fallmat,'TexCoord',-510,-460);sp=node(fallmat,'SeparateXYZ',-310,-460);wire(fallmat,n,'Generated',sp,0)
  a=node(fallmat,'MapRange',-100,-490);a.inputs[1].default_value=.008;a.inputs[2].default_value=.39;wire(fallmat,sp,2,a,0)
  m=node(fallmat,'MixShader',454,-20);tr=node(fallmat,'BsdfTransparent',120,-430)
  wire(fallmat,a,0,m,0);wire(fallmat,tr,0,m,1);wire(fallmat,next(t for t in fallmat.node_tree.nodes if t.type=='BSDF_PRINCIPLED'),0,m,2);wire(fallmat,m,0,next(t for t in fallmat.node_tree.nodes if t.type=='OUTPUT_MATERIAL'),0)
 river('Lava fall',rows,fallmat,4)
 for k in range(7):
  d=U(-.42,.42);path('Incandescent thread',[(a+e*d,b-1,c+1) for a,b,c,e in rows[:min(5,R.randint(4,6))]],U(.45,1.65),R.choice([gold,crust,light]))
 lamp('Fall bounce',(x,y-19,z-14),'ff570c',13200*w/40,17)
 lamp('Fall bounce',(x+drift*.65,y-51,z-h*.45),'ff470a',5900*w/40,18)
river('West branch',[(646,-121,145,74),(600,-175,139,47),(548,-216,141,42),(502,-248,135,43)],pool)
cascade(501,-246,135,38,288,-47)
river('Lower fan',[(755,-180,121,91),(705,-244,97,96),(655,-302,89,106),(622,-363,66,112),(577,-392,44,54)],pool)
cascade(581,-389,45,45,268,-32)
river('Basalt ford',[(818,36,105,57),(785,-63,125,90),(753,-140,132,131),(720,-188,135,65)],pool)
cascade(720,-190,135,22,37,1)
river('Spillway',[(921,8,278,50),(949,-90,300,38),(943,-133,298,33)],pool)
cascade(944,-132,298,29,120,-21)
river('Hanging basin',[(944,-154,192,42),(891,-167,197,51),(861,-184,195,22)],pool)
cascade(866,-184,194,17,90,-3)
def seam(pts,w):
 path('Fissure',pts,w,crust,5);path('Fissure core',[(x,y-1,z+2) for x,y,z in pts],w*.38,gold,4)
seam([(1043,-116,296),(1051,-171,237),(1091,-209,210),(1107,-230,169)],4)
seam([(1198,72,313),(1222,52,257),(1246,44,249),(1265,24,186)],3)
seam([(837,-388,83),(749,-461,28),(704,-469,4),(719,-434,-22),(695,-430,-67),(716,-325,-156)],6)
seam([(634,-40,244),(571,-71,222),(556,-100,189),(456,-155,158)],4)
for p in [(748,-99,177),(882,-96,174),(814,146,106),(1072,120,139),(1006,48,311),(850,121,307),(1110,173,304)]:lamp('Magma bounce',p,'ff5006',57000,33)
def sparks(n,pts):
 verts=[];faces=[];ids=[]
 for x,y,z,r,h in pts:
  k=len(verts);verts.extend([(x-r,y,z),(x,y+r,z),(x+r,y,z),(x,y-r,z),(x,y,z+h),(x,y,z-h)])
  a=R.randrange(3)
  for i in range(4):faces.extend([(k+i,k+(i+1)%4,k+4),(k+(i+1)%4,k+i,k+5)]);ids.extend([a,a])
 mesh(n,verts,faces,[crust,gold,light],ids,recalc=False)
pts=[]
for i in range(490):
 h=U(0,1)**1.6;x=R.gauss(1001,5+17*h);y=R.gauss(169,8+h*12);pts.append((x,y,276+196*h,U(.35,1.38),U(1,3.3)))
sparks('Fountain  /  incandescent spray',pts)
for i in range(22):
 x,y=U(980,1022),U(151,181)
 bar('Jet',(x,y,273),(x+U(-7,7),y,276+U(5,56)),U(.4,1.3),R.choice([gold,light]))
for r in (24,37,64):
 pts=ring(1001,169,277,r,r,32);path('Wave',pts+[pts[0]],1,gold,4)

grp('04   RIDGES   /   talus')
for x,y,py,r,dx in [(1100,-204,390,43,-18),(1072,-293,405,38,-45),(1018,-307,418,43,-30),(977,-301,391,36,-48),(935,-310,369,39,-56),(890,-343,400,41,-85),(851,-356,436,43,-108),(791,-378,493,56,-135),(746,-408,538,34,-68),(685,-383,553,33,-30),(645,-378,565,32,21)]:
 z=Z(py,y)
 pillar(x,y,z,r,min(U(120,210),z+160),dx,43,.32)
for x,y,py in [(417,-87,383),(488,-126,414),(555,-220,446),(633,-310,492),(808,-370,549),(864,-334,541),(1030,-263,519),(1154,-214,446),(1351,-77,367)]:
 pillar(x,y,Z(py,y),U(33,59),U(108,195),35 if x<680 else -63,35,.1)
# Volcanic rock vents over the mouth
for x,y,py in [(755,-66,190),(782,-79,184),(811,-89,182),(843,-114,190),(876,-110,192),(909,-126,210)]:
 pillar(x,y,Z(py,y),19,49,-9,-16,.92)
def beacon(x,y,z,k=1):
 for a,b,f,h,m in [(16,15,0,4,iron),(15,14,4,5,ochre),(12,7,9,25,white),(8,7,34,4,ochre),(5,4,38,5,iron),(3,3,43,10,cyan),(3,2,53,2,white),(1,1,55,6,ochre)]:
  cyl('Marker',x,y,z+(f-.33)*k,a*k,b*k,(h+.66)*k,m,6,.24)
 box('Marker inlay',x,y-9*k,z+15*k,3*k,3*k,14*k,ochre)
 lamp('Guide light',(x,y-3*k,z+48*k),'32edff',120*k,5*k)
def shelf(x,y,z,w,d,h,t=0):
 # edge colonnade framing an ochre moss field
 N=max(11,int(w/13));pars=[(tau*i/N,U(.9,1.05)) for i in range(N)]
 def layer(a,b,k,j=0):
  out=[]
  for ang,r in pars:
   u=w*a*r*cos(ang);v=d*a*r*sin(ang)
   out.append((x+u*cos(t)-v*sin(t)-w*.09*k,y+u*sin(t)+v*cos(t),z+b+U(-j,j)))
  return out
 grid=layer(1,-2,0)
 loft('Island  /  bedrock',[layer(.07,-h,1,5),layer(.67,-h*.43,.6,12),layer(.97,-26,0,6),grid,layer(.94,0,0)],rocks,0,True,True,sod)
 for i,(px,py,_) in enumerate(grid):
  rr=w*pi/N*U(.91,1.25)
  if abs(cos(pars[i][0]))>.79:rr*=.77
  ht=U(-7,6) if py<y else U(3,27)
  pillar(px,py,z+ht,rr,h*U(.43,.77)+ht,(x-px)*.35,(y-py)*.37,.35)
 # smaller polygon moss patches
 for i in range(int(w/2)):
  a=U(0,tau);r=U(.1,.92);u,v=w*r*cos(a),d*r*sin(a)
  px,py=x+u*cos(t)-v*sin(t),y+u*sin(t)+v*cos(t)
  rad=U(2.5,10)
  loft('Lichen',[ring(px,py,z-2,rad,rad*.68,6,a),ring(px,py,z+U(.3,2),rad*.74,rad*.61,6,a)],sod)
grp('05   OUTPOST   /   southern face')
for x,y,py,r in [(1030,-374,482,35),(1084,-345,472,45),(1142,-302,458,53),(1195,-278,443,49),(1218,-237,440,32),(1246,-170,411,62),(1293,-125,407,55),(1338,-89,396,40)]:
 pillar(x,y,Z(py,y),r,U(108,163),-48,34,.56,high=sod)
for x,y,py,r in [(1000,-421,515,24),(1049,-415,511,22),(1081,-391,498,23),(1123,-375,490,26),(1164,-350,473,24),(1203,-312,461,22),(1249,-254,439,28)]:
 pillar(x,y,Z(py,y),r,U(120,210),-38,52,.17)
river('East hot spring',[(1041,-318,75,61),(1007,-383,78,71),(979,-429,55,43)],pool)
cascade(978,-429,55,48,361,-43)
beacon(1127,-343,68,.99)
# overhanging angled industrial station
def deck(x,y,z,w,d,h,m):
 l=w/2;b=d/2;c=12
 outline=[(-l+c,-b),(l-c,-b),(l,-b+c),(l,b-c),(l-c,b),(-l+c,b),(-l,b-c),(-l,-b+c)]
 return loft('Apron', [[(x+u,y+v,p) for u,v in outline] for p in [z,z+h]],m,1)
deck(1232,-199,114,251,130,8,iron);deck(1232,-199,122,253,131,5,silver)
for i in range(6):
 x=1125+i*41
 box('Rail',x,-264,117,40,5,6,ochre,1)
 bar('Strut',(x,-261,116),(x-20,-208,66),3,iron)
 bar('Strut',(x-20,-208,66),(x-29,-250,116),1.8,ochre)
 for j in range(4):box('Rail groove',x+j*8-12,-267,118,4,2,3,iron)
for z,r,h,m in [(127,35,4,iron),(131,31,11,white),(142,32,3,ochre),(145,26,1,window)]:
 cyl('Pad',1196,-223,z,r,r,h,m,16)
for i in range(8):
 a=tau*i/8;box('Coupler',1196+30*cos(a),-223+30*sin(a),130,6,7,11,iron,.7,a)
for x,y,w,d,h in [(1307,-165,79,56,36),(1268,-213,73,55,32)]:
 box('Control center',x,y,128,w,d,h,white,5)
 box('Roof',x,y,128+h-3,w*.91,d*.9,5,ochre,1.6)
 box('Strip window',x,y-d/2,130+h*.4,w*.78,3,9,window)
 for i in [-1,0,1]:box('Pylon',x+i*w*.35,y-d/2,129,4,4,h-1,ochre)
 box('Airlock',x,y-d/2-2,129,13,3,19,iron)
 box('Light',x,y-d/2-4,147,12,1,1.5,cyan)
for z,h,r,t,m in [(163,6,15,15,iron),(169,44,11,6,white),(213,4,11,11,ochre),(217,12,6,6,window),(229,4,12,12,ochre),(233,5,10,6,white),(238,4,4,3,cyan),(242,36,1.6,.6,ochre)]:
 cyl('ATC',1330,-161,z,r,t,h,m)
for k in range(2):
 x=1204+k*28;path('Coolant',[(x,-145,127),(x,-145,174+10*k),(x+8,-145,182+10*k),(x+31,-145,182+10*k),(x+38,-145,175+10*k),(x+38,-145,141)],5,ochre)
for o in list(col.objects):
 if o.type=='MESH' and not o.name.startswith(('Column','Marker','Lava','Incandescent','East')):
  for v in o.data.vertices:
   d=v.co-wp((1230,-198,130))
   v.co.y+=d.x*.48
grp('06   RING   /   outer stepping stones')
for i,(x,y,py,w,d,h,t) in enumerate([(102,-90,380,210,155,273,.87),(236,-700,872,301,149,332,.49),(1120,-770,827,221,131,269,.67),(1417,-544,593,147,103,195,.63),(1550,-311,430,79,69,112,.1),(1570,67,321,65,54,69,-.5),(1486,408,234,53,43,48,-.4),(1377,601,188,45,38,47,.4)]):
 z=Z(py,y)
 shelf(x,y,z,w,d,h,t)
 if i==0:beacon(276,y+103,z+13,.87)
 if i==2:beacon(1045,y-36,z+3,1.27)
grp('07   HORIZON   /   distant isles')
haze=mat('Evening haze','865270',.86)
for x,py,r in [(54,106,30),(297,102,25),(398,99,82),(536,126,24),(594,65,40),(669,80,25),(1276,72,31),(1366,86,25),(1435,98,14),(1494,80,15),(1569,87,48)]:
 y=U(1750,2650);z=Z(py,y)
 loft('Far island',[ring(x,y,z-r,.05*r,.07*r,9),ring(x,y,z-r*.25,.72*r,.54*r,9),ring(x,y,z,r,r*.62,9)],haze)
 for _ in range(4):pillar(x+U(-.58,.58)*r,y,z+U(0,.41)*r,r*.14,r*.76,base=haze,high=haze)

grp('08   MAGMA   /   embers and bounce')
for x,y,z in [(805,-139,194),(672,-245,128),(952,-165,239),(748,-240,104),(969,-481,18),(559,-440,-19),(662,-356,105),(966,-82,320),(890,231,308),(1021,221,344),(1127,100,327),(947,140,361),(898,-393,-113),(1176,-338,-104),(699,-422,-89),(514,-308,-61)]:
 lamp('Amber',(x,y,z),'ff5203',U(37000,79000),24)
for x,y,z,h in [(478,-288,105,203),(562,-443,47,201),(951,-482,70,304)]:
 sparks('Spray',[(x+R.gauss(-u*18,9+u*13),y+U(-9,10),z-h*u,U(.23,1.2),U(.6,2.6)) for u in (R.random() for _ in range(144))])
for x,y,z in [(667,-277,105),(615,-281,105),(562,-328,94),(646,-210,132),(789,-234,108),(757,-261,109),(688,-315,93),(703,-344,80),(908,-231,98),(1023,-452,61),(1053,-401,77),(964,-403,80),(931,-412,60)]:
 pillar(x,y,z,U(13,23),U(48,94),U(-14,14),11,.64)

grp('09   FOUNDATION   /   plinths')
for x,y,z,h,r in [(276,13,Z(380,-90)+14,61,18),(1045,-806,Z(827,-770)+4,30,23),(1127,-343,69,32,18),(475,-183,133,112,30),(1037,-425,58,93,31),(915,-392,55,94,31)]:
 pillar(x,y,z,r,h,0,10,.86)
for x,y,z,r,h in [(885,-234,92,42,250),(816,-300,54,47,230),(771,-377,3,44,170),(1091,-287,26,42,152),(1130,-247,46,35,140),(1158,-208,62,41,166),(1235,-157,47,47,145),(912,-287,4,60,156),(1291,-120,64,38,135),(555,-163,153,37,133),(432,-108,146,45,77)]:
 pillar(x,y,z,r,h,-43 if x>670 else 25,46,.09)
# Unbroken supporting shelf under the terrace
loft('Black basalt ledge',[ring(1091,-262,-99,36,55,9),ring(1126,-307,44,98,82,9),ring(1126,-307,58,96,79,9)],rocks,tri=True,top=sod)
for x,y,z in [(670,-76,243),(575,-87,190),(1100,-166,101),(1031,-352,74),(798,-411,-35),(769,-399,-112),(1218,-225,6)]:
 lamp('Grazing',(x-64,y-48,z+6),'ff7923',24000,26)
for o in list(sc.objects):
 if o.name.startswith('Fissure'):bpy.data.objects.remove(o,do_unlink=True)
# Weld luminous ribbons to triangulated slopes
from mathutils.bvhtree import BVHTree
bpy.context.view_layer.update()
vv=[];ff=[]
for o in sc.objects:
 if o.type=='MESH' and o.name.startswith(('Vulcan','Column')):
  k=len(vv);vv.extend(v.co.copy() for v in o.data.vertices);ff.extend(tuple(k+i for i in p.vertices) for p in o.data.polygons)
tree=BVHTree.FromPolygons(vv,ff)
def fissure(points,w):
 v=[];faces=[];mats=[]
 for p,q in zip(points,points[1:]):
  a=V(p);b=V(q);delta=b-a;steps=int(delta.length/2)+1;normal=V((delta.y,-delta.x)).normalized()
  for j in range(steps):
   uv=a.lerp(b,j/steps)
   o=wp((uv.x,0,Z(uv.y,0)));inc=V((0,cos(tilt),-sin(tilt)))
   loc,_,_,_=tree.ray_cast(o-inc*385,inc,600)
   if loc is None:continue
   k=len(v);width=w*(.85+.15*sin(k*.38))
   for mul in [-1,-.36,.36,1]:
    offset=normal*mul*width
    point=loc-inc*1.2+V((offset.x,0,-offset.y))*S
    v.append(point/S+V((900,40,100)))
   if k and (V(v[k])-V(v[k-4])).length<14:
    for i in range(3):
     l=k+i;faces.append((l-4,l-3,l+1,l));mats.append(1 if i==1 else 0)
 mesh('Lava vein',v,faces,[crust,gold],mats,recalc=False)
fissure([(823,485),(743,539),(706,568),(719,592),(690,639),(715,703)],4.1)
fissure([(1045,231),(1050,280),(1094,318),(1103,355)],3)
fissure([(1204,160),(1224,204),(1246,216),(1262,267)],2.1)
fissure([(613,235),(566,271),(539,282),(506,313),(442,339)],2.6)
for m in rocks+tops:
 gg=node(m,'NewGeometry',-1120,370);d=node(m,'VectorMath',-890,370);d.operation='DOT_PRODUCT';d.inputs[1].default_value=(-.91,-.18,.32)
 wire(m,gg,'Normal',d,0)
 r=node(m,'ValToRGB',-655,370);e=r.color_ramp.elements;e[0].color=m.diffuse_color;e[0].position=.49;e[1].color=color('ff9834');e[1].position=.99
 t=e.new(.82);t.color=color('cd6041')
 wire(m,d,'Value',r,0);p=next(t for t in m.node_tree.nodes if t.type=='BSDF_PRINCIPLED')
 wire(m,r,0,p,'Emission Color');p.inputs['Emission Strength'].default_value=.255

grp('10   GALLERIES   /   basalt ribs')
# Anchor the molten terraces to the bed, and form a rocky stream in the through-bore
river('Bed under rapids',[(818,36,104,66),(785,-63,124,102),(753,-140,131,144),(720,-188,134,75)],rocks,34)
river('Bed under west branch',[(646,-121,144,78),(600,-175,138,56),(548,-216,140,55),(502,-248,133,48)],rocks,53)
river('Bed under lower fan',[(755,-180,119,98),(705,-244,95,103),(655,-302,87,114),(622,-363,64,122),(577,-392,42,61)],rocks,47)
river('Basalt steps',[(950,-154,189,56),(891,-167,195,56),(861,-184,192,27)],rocks,86)
river('Lava stream',[(818,32,105,58),(842,88,87,43),(807,144,83,41),(851,196,73,47),(881,294,64,26),(882,353,62,7)],pool,12)
for i in range(18):
 y=U(-114,-9) if i<7 else U(224,409)
 center=796+.24*y; bed=105-.16*y
 for a in (-1,1):
  x=center+a*U(109,144)
  pillar(x,y,bed+U(22,127),U(14,31),160,a*11,4,1.2)
for i in range(22):
 y=U(-135,375);center=796+.24*y; bed=104-.16*y
 if 2<y<200:continue
 for a in (-1,1):
  x=center+a*U(48,100)
  pillar(x,y,bed+U(0,21),U(10,23),72,a*17,1,.94)
for i in range(34):
 x=U(511,669) if i<12 else U(997,1247)
 y=99+.12*(x-900)
 a=R.choice([-1,1])
 pillar(x,y+a*U(75,97),U(96,182),U(12,23),123,0,a*8,.97)
for x in [616,1035,1176]:
 y=99+.12*(x-900)
 for a in (-1,1):
  pillar(x,y+a*68,99,15,71,3,a*8)
  cyl('Route marker',x,y+a*68,99,4,3,8,iron)
  cyl('Safe heading',x,y+a*68,107,3,3,7,cyan)
for x,y,z in [(786,-45,124),(941,197,78),(856,322,74),(629,53,85),(1115,130,84),(1292,147,86)]:
 lamp('Underground bounce',(x,y,z+15),'ff6a09',18000,16)

studio=grp('90   SKY   /   beauty camera only')
axis=V((0,-cos(tilt),sin(tilt)));up=V((0,sin(tilt),cos(tilt)));target=wp((836,0,0));span=1672*S
cam=obj('06   /   Concept',bpy.data.cameras.new('Ortho'));cam.data.type='ORTHO';cam.data.ortho_scale=span;cam.data.clip_end=6000
cam.location=target+axis*1160;cam.rotation_euler=(-axis).to_track_quat('-Z','Y').to_euler();sc.camera=cam
im=bpy.data.images.load(str(D/'Dusk.png'));im.pack()
world=sc.world=bpy.data.worlds.new('Violet ambient');world.use_nodes=True
bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=color('cfb6f5');bg.inputs[1].default_value=.8
# The backdrop is screen mapped in the world, never a physical object in the arena
back=None
W=world.node_tree
t=W.nodes.new('ShaderNodeTexCoord');t.location=(-800,-380)
img=W.nodes.new('ShaderNodeTexImage');img.image=im;img.location=(-570,-370);img.extension='EXTEND'
W.links.new(t.outputs['Window'],img.inputs[0])
emit=W.nodes.new('ShaderNodeBackground');emit.location=(-200,-300);W.links.new(img.outputs[0],emit.inputs[0])
mix=W.nodes.new('ShaderNodeMixShader');mix.location=(260,10)
lpath=W.nodes.new('ShaderNodeLightPath');lpath.location=(-380,380)
W.links.new(lpath.outputs['Is Camera Ray'],mix.inputs[0]);W.links.new(bg.outputs[0],mix.inputs[1]);W.links.new(emit.outputs[0],mix.inputs[2]);out=next(x for x in W.nodes if x.type=='OUTPUT_WORLD');out.location=(480,30);W.links.new(mix.outputs[0],out.inputs[0])
def sun(d,h,p):
 l=bpy.data.lights.new('Sun','SUN');l.color=color(h)[:3];l.energy=p;l.angle=.13;o=obj('Sun',l);o.rotation_euler=(-V(d)).to_track_quat('-Z','Y').to_euler()
sun((-1,.47,.33),'ffab46',12);sun((.85,-.48,.45),'929bef',.55);sun((-.5,.4,-.89),'ff6730',1.8)
sc.render.engine='CYCLES';sc.cycles.samples=16 if final else 3;sc.cycles.use_denoising=True;sc.cycles.max_bounces=2;sc.cycles.diffuse_bounces=1
sc.render.resolution_x=1672;sc.render.resolution_y=941;sc.render.resolution_percentage=100 if final else 70
sc.view_settings.view_transform='Standard'
sc.render.image_settings.file_format='PNG';sc.render.filepath=str(D/('LoLua.png' if final else 'test.png'))
sc.render.use_compositing=True
tree=bpy.data.node_groups.new('Magma glow','CompositorNodeTree');sc.compositing_node_group=tree
tree.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
a=tree.nodes.new('CompositorNodeRLayers');b=tree.nodes.new('CompositorNodeGlare');c=tree.nodes.new('NodeGroupOutput');a.location.x=-350;c.location.x=350

b.inputs['Type'].default_value='Fog Glow'
b.inputs['Threshold'].default_value=1.12;b.inputs['Size'].default_value=.58;b.inputs['Strength'].default_value=1.06
tree.links.new(a.outputs[0],b.inputs[0]);tree.links.new(b.outputs[0],c.inputs[0])
bpy.context.view_layer.update()

from mathutils.bvhtree import BVHTree
def check():
 dg=bpy.context.evaluated_depsgraph_get()
 vv=[];ff=[];ref=[];tri=0
 for o in sc.objects:
  if o.type!='MESH' or o==back:continue
  e=o.evaluated_get(dg);me=e.data;off=len(vv)
  vv.extend(e.matrix_world@v.co for v in me.vertices)
  ff.extend(tuple(i+off for i in p.vertices) for p in me.polygons);ref.extend([o.name]*len(me.polygons));tri+=sum(len(p.vertices)-2 for p in me.polygons)
 t=BVHTree.FromPolygons(vv,ff)
 report={'triangles':tri,'routes':{}}
 for name,route in routes.items():
  values=[]
  for a,b in zip(route,route[1:]):
   a=wp(a);b=wp(b);n=math.ceil((a-b).length/.45)
   for j in range(n+1):
    p=a.lerp(b,j/n)
    _,_,idx,d=t.find_nearest(p)
    values.append((round(d,3),ref[idx],tuple(round(c,1) for c in p)))
  print('Clearance',name,min(values),flush=True)
  print('Pinches', [v for v in values[::20] if v[0]<11],flush=True)
  report['routes'][name]=dict(minimum_sample= min(values),centerline=[list(wp(p)) for p in route],sample_pitch_m=.45)
 print('COUNT',tri,flush=True)
 (D/'Clearance.json').write_text(json.dumps(report,indent=2))
routes={'A  /  South to North':[(796+.24*y,y,h) for y,h in [(-600,194),(-155,194),(0,177),(180,141),(590,134)]],
 'B  /  West to East':[(210,215,158),(357,72,142)]+[(x,99+.12*(x-900),133) for x in [445,900,1300]]+[(1540,240,137)]}
check()

def audit():
 dg=bpy.context.evaluated_depsgraph_get()
 from mathutils.bvhtree import BVHTree
 objs=[o for o in sc.objects if o.type=='MESH' and o!=back and o.users_collection[0].name[:2] not in ('07','90')]
 bv={};bb={}
 for o in objs:
  e=o.evaluated_get(dg)
  pts=[e.matrix_world@V(c) for c in e.bound_box]
  bb[o]=tuple((min(q),max(q)) for q in zip(*pts))
 def hit(o,t):
  if any(a>d or c>b for (a,b),(c,d) in zip(bb[o],bb[t])):return False
  for g in [o,t]:
   if g not in bv:bv[g]=BVHTree.FromObject(g,dg)
  return bool(bv[o].overlap(bv[t]))
 groups=[];pending=set(objs)
 while pending:
  group={pending.pop()};stack=list(group)
  while stack:
   g=stack.pop()
   for o in list(pending):
    if hit(g,o):
     pending.remove(o);stack.append(o);group.add(o)
  groups.append(sorted(group,key=lambda o:o.dimensions.length,reverse=True))
 for g in sorted(groups,key=len,reverse=True):
  if g[0].dimensions.length>2:print('ISLE',len(g),g[0].name,tuple(round(.5*(u+v)/S+o) for (u,v),o in zip(bb[g[0]],(900,40,100))),flush=True)

if 'audit' in sys.argv:audit()

# Optional scale reference for the poster, isolated from terrain
hero=grp('91   POSTER   /   Xich Ung   (hide for gameplay)')
asset=D.parent.parent/'Fleet'/'XichUng.blend'
if asset.exists():
 with bpy.data.libraries.load(str(asset)) as (a,b):b.objects=a.objects
 for o in b.objects:
  if o and o.type in ('EMPTY','MESH') and not o.name.startswith('Collider'):hero.objects.link(o)
 root=bpy.data.objects['Plane_XichUng'];root.location=wp((299,-1140,Z(671,-1140)));root.scale=(2.75,)*3
 root.rotation_euler=(radians(10),radians(15),radians(-47))
 bpy.context.view_layer.update()
 for name in ('Engine_Exhaust_L','Engine_Exhaust_R'):
  o=bpy.data.objects.get(name)
  if not o:continue
  p=o.matrix_world.translation/S+V((900,40,100));v=V((-328,-306,-99))
  bar('Contrail',p,p+v*.09,1.83,cyan)
  bar('Contrail',p+v*.09,p+v,1.24,mat('Wake','69b9fe',1.12))
 lamp('Key',(261,-1161,113),'fff3ec',22000,15)



def shot(name,p,t,lens):
 o=obj(name,bpy.data.cameras.new(name));o.data.lens=lens;o.data.clip_end=4500;o.location=wp(p);o.rotation_euler=(wp(t)-o.location).to_track_quat('-Z','Y').to_euler();return o
grp('92   TEST FLIGHTS   /   cameras')
cave=shot('A1   /   Lava gate',(670,-480,185),(803,4,173),27)
inside=shot('A2   /   Inner passage',(797,7,175),(906,440,126),19)
across=shot('B   /   West arch',(338,69,144),(910,75,123),23)
orbit=shot('C   /   Upper rim',(1460,-785,645),(880,0,82),28)
grp('93   FLIGHT PATHS   /   guides only')
for name,route in routes.items():
 cu=bpy.data.curves.new(name,'CURVE');cu.dimensions='3D';sp=cu.splines.new('POLY');sp.points.add(len(route)-1)
 for v,p in zip(sp.points,route):v.co=(*wp(p),1)
 o=obj(name,cu);o.hide_render=True;o.hide_set(True);o.color=(.2,1,1,1)
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':
  sp=a.spaces.active;sp.clip_end=6500;sp.clip_start=.15;sp.overlay.show_overlays=False
  sp.shading.type='SOLID';sp.shading.light='STUDIO';sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True;sp.shading.cavity_type='WORLD'
  sp.region_3d.view_perspective='CAMERA';sp.region_3d.view_camera_zoom=15;sp.region_3d.view_distance=325;sp.region_3d.view_location=(0,0,0);sp.region_3d.view_rotation=cam.rotation_euler.to_quaternion()
sc.render.fps=30;sc.cycles.preview_samples=8
if final:
 sc['Source']='06-Lo-Lua.png / 1672 x 941 / SKY BANG'
 sc['Navigation']='Two crossing tunnels, four portals. Toggle curves in collection 93. Select camera 06 for artwork.'
 sc['Display']='F12: final lighting. Collections 90-93: presentation only. Static geometry, no gameplay scripts.'
 bpy.context.preferences.filepaths.save_version=0
 sc.render.filepath='//LoLua.png'
 sc.render.use_file_extension=True
 bpy.ops.wm.save_as_mainfile(filepath=str(D/'SKY_BANG_06_LoLua.blend'),compress=True)
 sc.render.filepath=str(D/'LoLua.png')
if 'check' not in sys.argv and 'extra' not in sys.argv:bpy.ops.render.render(write_still=True)
if 'extra' in sys.argv or final:
 hero.hide_render=True
 sc.cycles.samples=8;sc.render.resolution_percentage=72
 for o,f in [(cave,'Approach'),(inside,'Inside'),(across,'West'),(orbit,'Orbit')]:
  sc.camera=o;sc.render.filepath=str(D/(f+'.png'));bpy.ops.render.render(write_still=True)

