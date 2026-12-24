"""Original high-city Academy: carved ivory rotunda, a blue slate dome,
central celestial observatory with a spire, cantilevered arcane pavilions,
clear five-tread southern entry and a real ground-level teaching chamber.
No reference bitmap is embedded; coordinates are Blender x=east,y=north,z=up.
"""
import bpy,sys,pathlib,math,json,hashlib,random
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt,atan2
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:sys.argv.index("--")+3])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Grand Capital | Academy of the Aether"
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
rng=random.Random(1872)
def group(n,parent=None,asset=False):
 c=bpy.data.collections.new(n);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · Magic academy architecture");studio=group("PREVIEW ONLY")
def mod(n):return group(n,game,True)
pave=[material("Academy court stone "+str(i),h,.72,noise=.13) for i,h in enumerate(["dadbd3","c6cbca","e8e7dd","d2d7d6"])]
glass=[material("Astral window "+str(i),h,.32,.16,noise=.07) for i,h in enumerate(["25547b","3c709a","5199c4","206c96","65b7d8"])]
gem=[material("Suspended aether facet "+str(i),h,.26,.20,emission=.25+.2*i) for i,h in enumerate(["227eae","40b7d9","78d9eb","c6f3f5","55a5d7"])]
brass=material("Ancient bronze astrolabe","8d7951",.44,.52,noise=.12)
wood=material("Academy interior dark oak","664c3b",.7,noise=.17)
ink=material("Bound volumes indigo","303f66",.66,noise=.12)
red=material("Bound volumes burgundy","744b4b",.73)
def smooth(obj):
 for p in obj.data.polygons:p.use_smooth=True
 return obj
def tube(m,points,r,mat,n=8):
 points=[Vector(p) for p in points];verts=[]
 for i,p in enumerate(points):
  direction=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
  ref=Vector((0,1,0)) if abs(direction.y)<.95 else Vector((1,0,0))
  u=direction.cross(ref).normalized();v=direction.cross(u)
  rr=r[i] if isinstance(r,(list,tuple)) else r
  verts.extend([p+rr*(cos(2*pi*j/n)*u+sin(2*pi*j/n)*v) for j in range(n)])
 faces=[tuple(range(n-1,-1,-1)),tuple((len(points)-1)*n+j for j in range(n))]
 for i in range(len(points)-1):
  for j in range(n):k=i*n+j;l=i*n+(j+1)%n;faces.append((k,l,l+n,k+n))
 m.add(verts,faces,mat)
def shape(m,rows,mat,n=36,fold=0,phase=0):
 # Elliptic loft: each (x, y, z, half-width, half-depth) cross-section.
 v=[]
 for i,(x,y,z,rx,ry) in enumerate(rows):
  for k in range(n):
   a=2*pi*k/n
   f=1+fold*(.6*sin(9*a+.55*i+phase)+.4*sin(14*a-.65*i+phase))
   v.append((x+rx*cos(a)*f,y+ry*sin(a)*f,z))
 f=[tuple(range(n-1,-1,-1)),tuple((len(rows)-1)*n+k for k in range(n))]
 for i in range(len(rows)-1):
  for k in range(n):a=i*n+k;b=i*n+(k+1)%n;f.append((a,b,b+n,a+n))
 m.add(v,f,mat)
def spindle(m,x,y,z,h,r,mat):
 m.lathe(x,y,[(z,r*1.35),(z+.14,r*1.5),(z+.42,r),(z+h*.52,r*.65),(z+h*.82,r*.34),(z+h,.018)],mat,12)
def arch_profile(a,spring,x,n=15):
 return [(x-a+2*a*cos(pi/3*i/n),spring+2*a*sin(pi/3*i/n)) for i in range(n+1)]
def band(m,x,y,spring,a,b,depth,mat,n=15,gap=0):
 pp=[arch_profile(r,spring,x,n) for r in (a,b)]
 if gap and n>=20:
  for side in (-1,1):
   for i in range(n):
    def point(j,t):
     u,v=pp[j][i];u2,v2=pp[j][i+1];return (x+side*(u+(u2-u)*t-x),v+(v2-v)*t)
    p=[point(0,gap),point(1,gap),point(1,1-gap),point(0,1-gap)]
    if side<0:p=p[::-1]
    m.extrude(p,y-depth/2,y+depth/2,mat[i%len(mat)] if isinstance(mat,list) else mat)
  return
 for side in (-1,1):
  v=[(x+side*(pp[k][i][0]-x),y+d*depth*.5,pp[k][i][1]) for i in range(n+1) for k,d in ((0,-1),(1,-1),(1,1),(0,1))]
  # Continuous trim has no coincident internal end caps.
  fs=[(0,3,2,1),tuple(range(n*4,n*4+4))]
  for i in range(n):
   for k in range(4):
    a1=i*4+k;b1=i*4+(k+1)%4;fs.append((a1,b1,b1+4,a1+4))
  if side<0:fs=[tuple(reversed(f)) for f in fs]
  m.add(v,fs,mat[0] if isinstance(mat,list) else mat)
def lancet(m,x,y,b,w,h,ornate=True):
 a=w/2;sp=b+h-a*sqrt(3);pr=arch_profile(a,sp,x,10)
 # true blue glass seated against a solid wall, no false open door.
 poly=[(x-a,b),(x+a,b)]+pr+[(2*x-u,v) for u,v in reversed(pr)]
 m.extrude(poly,y-.12,y-.025,glass[1])
 # Lead ribs, shoulders, separately modeled gilded trim.
 band(m,x,y-.11,sp,a,a+.16,.22,marble,10,.012)
 band(m,x,y-.245,sp,a+.025,a+.066,.055,gold,10,.008)
 for s in(-1,1):
  m.box(x+s*(a+.075),y-.13,(b+sp)/2,.15,.26,sp-b,marble)
  m.box(x+s*(a+.028),y-.27,(b+sp)/2,.035,.05,sp-b,gold)
 m.box(x,y-.18,b-.04,w+.33,.34,.16,stone[0])
 m.box(x,y-.20,(b+sp)/2,.092,.12,sp-b,marble)
 if ornate:
  for rz in [b+(sp-b)*.33,b+(sp-b)*.68]:
   for s in (-1,1):
    m.rod((x,y-.225,rz-.75),(x+s*(a-.10),y-.225,rz+.55),.035,gold,6)
  m.ring(x,y-.22,sp+.26,.22,.29,.10,bright,12)
def column(m,x,y,b,h,r=.52):
 # Fluted shaft with taper, carved capital collar and acanthus lobes.
 m.lathe(x,y,[(b,.92),(b+.18,.92),(b+.22,.81),(b+.45,.81),(b+.52,.68),(b+.75,.59)],stone[0],20)
 n=32;levels=[(b+.75,r),(b+1.0,r),(b+h*.34,r*.97),(b+h*.65,r*.92),(b+h-1.11,r*.86)]
 v=[(x+(rr*(1+.05*cos(8*2*pi*j/n)))*cos(2*pi*j/n),y+(rr*(1+.05*cos(8*2*pi*j/n)))*sin(2*pi*j/n),z) for z,rr in levels for j in range(n)]
 f=[]
 for i in range(len(levels)-1):
  for j in range(n):a=i*n+j;bb=i*n+(j+1)%n;f.append((a,bb,bb+n,a+n))
 m.add(v,f,marble)
 m.lathe(x,y,[(b+h-1.13,r*.92),(b+h-.94,r*1.16),(b+h-.76,r*1.18),(b+h-.62,r*1.01),(b+h-.20,r*1.40),(b+h-.10,r*1.48)],stone[2],24)
 for k in range(8):
  a=2*pi*k/8;u=Vector((cos(a),sin(a),0));v2=Vector((-sin(a),cos(a),0));p=Vector((x,y,b+h-.9));start=p+u*r*.92
  m.add([start,p+u*r*1.23+v2*r*.22+Vector((0,0,.28)),p+u*r*1.57+Vector((0,0,.58)),p+u*r*1.23-v2*r*.22+Vector((0,0,.28)),p+u*r*1.41+Vector((0,0,.20))],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],gold if k%4==0 else marble)
 m.box(x,y,b+h-.04,1.67*r*2,1.67*r*2,.19,marble)
def stone_course(m,x0,x1,y,z0,z1,front=True,course=.52,width=1.44):
 # Separated facing masonry panels. Only these are ornament; structural
 # wall behind them remains watertight. Small relief makes real joints.
 k=0
 while z0+k*course<z1-.02:
  lo=z0+k*course;hi=min(lo+course-.026,z1)
  x=x0-(width*.5 if k%2 else 0);j=0
  while x<x1:
   a=max(x+.02,x0);b=min(x+width-.02,x1)
   if b-a>.045:
    m.add([(a,y-.08,lo),(b,y-.08,lo),(b,y-.08,hi),(a,y-.08,hi)],[(0,1,2,3)],stone[(k+j*3)%len(stone)])
   x+=width;j+=1
  k+=1
def trim(m,x0,x1,y,z):
 m.box((x0+x1)/2,y,z,x1-x0,.46,.50,marble)
 m.box((x0+x1)/2,y-.25,z+.30,x1-x0,.17,.12,gold)
 m.box((x0+x1)/2,y-.22,z-.29,x1-x0,.14,.11,bright)
 for j in range(int((x1-x0)/.94)):
  x=x0+.45+j*.94
  if x>=x1-.2:break
  # incised gold diamond frieze, not a flat texture.
  m.add([(x-.32,y-.258,z),(x,y-.258,z+.15),(x+.32,y-.258,z),(x,y-.258,z-.15)],[(0,1,2,3)],gold)

def arc(m,rx,ry,cy,z0,z1,r0,r1,a,b,mat):
 v=[(rx*r*cos(t),cy+ry*r*sin(t),z) for z,r in ((z0,r0),(z1,r1)) for t in (a,b)]
 m.add(v,[(0,1,3,2)],mat)
def elliptic_strip(m,rx,ry,cy,z,lo,hi,mat,n=72,start=0,span=2*pi):
 for i in range(n):
  a=start+span*i/n;b=start+span*(i+1)/n
  m.add([(rx*r*cos(t),cy+ry*r*sin(t),z) for r,t in [(lo,a),(hi,a),(hi,b),(lo,b)]],[(0,1,2,3)],mat)
def crystal(m,x,y,z,r,h,rot=0):
 n=6
 v=[(x+r*a*cos(rot+i*2*pi/n),y+r*a*sin(rot+i*2*pi/n),z+h*t) for t,a in [(-.32,.65),(0,1),(.32,.7)] for i in range(n)]
 v.extend([(x,y,z-h/2),(x,y,z+h/2)])
 for i in range(n):
  j=(i+1)%n
  m.add([v[-2],v[j],v[i]],[(0,1,2)],gem[i%5])
  m.add([v[i],v[j],v[j+n],v[i+n]],[(0,1,2,3)],gem[(i+1)%5])
  m.add([v[i+n],v[j+n],v[j+2*n],v[i+2*n]],[(0,1,2,3)],gem[(i+2)%5])
  m.add([v[2*n+i],v[2*n+j],v[-1]],[(0,1,2)],gem[(i+3)%5])
def arch_open(m,x,y,b,a,spring,thick):
 # True opening; cap and left/right jambs are separated.
 peak=spring+a*sqrt(3)
 for s in (-1,1):
  m.box(x+s*(a+thick/2),y,(b+spring)/2,thick,.75,spring-b,stone[0])
 band(m,x,y,spring,a,a+thick,.85,stone[2],18,.008)
 band(m,x,y-.48,spring,a+.06,a+.15,.12,gold,18)
 return peak
def elliptic_point(rx,ry,cy,a,z):return Vector((rx*cos(a),cy+ry*sin(a),z))
def pane_decor(m,x,y,b,w,h):
 # Original pointed windows with inset blue glazing and diamond tracery.
 lancet(m,x,y,b,w,h,True)
 for s in (-1,1):
  m.rod((x,y-.26,b+h*.15),(x+s*w*.43,y-.26,b+h*.42),.032,bright,6)
  m.rod((x+s*w*.43,y-.26,b+h*.42),(x,y-.26,b+h*.70),.032,bright,6)
def disk(m,x,y,z,r,mat,n=48):
 q=[(x+r*cos(i*2*pi/n),y,z+r*sin(i*2*pi/n)) for i in range(n)]
 m.add(q,[tuple(range(n))],mat)

# Five real walkable stair treads and broad platform. No obstacle over
# the southern central entry. Floor top = 1.0m, entry x±2m.
c=mod("Ivory foundation, five steps and compass court");m=Mesh()
for i in range(5):
 h=(i+1)*.2;y=-16.6+i*.6+.3
 # Extend the final tread 12 cm to overlap the actual podium lip by
 # 2 cm; otherwise the nominal .6m tread leaves a 10cm floor seam.
 depth=.72 if i==4 else .60
 if i==4:y+=.06
 m.box(0,y,(h-.025)/2,9.6,depth,h-.025,pave[i%4]);m.box(0,y,h-.0125,9.67,depth,.025,marble)
 for s in (-1,1):
  m.box(s*5.05,y,(h+.14)*.5,.42,.60,h+.14,stone[1]);m.box(s*5.05,y,h+.15,.49,.61,.13,gold)
m.box(0,1.22,.40,44.5,29.44,.80,stone[1])
m.box(0,1.22,.9,44.6,29.44,.20,stone[0])
# Decorative plinth fascia stays below the walking plane.
for y in (-13.54,15.98):
 for i in range(40):
  x=-21.7+i*1.11
  m.box(x,y,.57,1.06,.08,.37,pave[i%4])
m.finish("Actual entry treads and continuous stone floor",c)
m=Mesh()
for r0,r1,mat in [(0,1.25,azure),(1.25,1.36,gold),(1.36,2.82,pave[2]),(2.82,2.95,gold),(2.95,3.16,azure),(3.16,3.25,marble)]:
 elliptic_strip(m,1,1,-1.4,1.007,r0,r1,mat,64)
for i in range(8):
 a=i*pi/4
 m.add([(r*cos(t),-1.4+r*sin(t),1.012) for r,t in [(1.35,a),(2.0,a-.17),(2.79,a),(2.0,a+.17)]],[(0,1,2,3)],gold if i%2==0 else azure)
m.finish("Inlaid stone astrolabe teaching floor",c)
m=Mesh()
for x in range(-21,22):
 for i in range(28):
  y=-12.75+i*1.0
  if (x*x+(y+1.4)**2)<12.2:continue
  # Thin separate facing, not additional raised obstacles.
  m.add([(x-.48,y-.48,1.003),(x+.48,y-.48,1.003),(x+.48,y+.48,1.003),(x-.48,y+.48,1.003)],[(0,1,2,3)],pave[(x*3+i)%4])
m.finish("Fine court tile overlay",c)

# Real elliptical rotunda shell. Main passage opens from the south tower
# through the wall into the teaching chamber. The base remains hollow.
c=mod("Ivory rotunda complete shell and buttress supports");m=Mesh()
rx,ry,cy=15.25,12.05,1.65
levels=[1.0,1.30,2.0,3.0,4.0,5.1,6.3,7.8,8.8,9.35,9.75]
def rot_gap(z):
 if z<=6.3:return .23
 if z>=8.8:return 0
 return .23*(8.8-z)/2.5
for i in range(len(levels)-1):
 a0=rot_gap(levels[i]);a1=rot_gap(levels[i+1])
 for k in range(72):
  def pt(level,g,t,inner):
   a=-pi/2+g+(2*pi-2*g)*t/72;r=.945 if inner else 1
   return (rx*r*cos(a),cy+ry*r*sin(a),level)
  v=[pt(z,g,t,q) for z,g in [(levels[i],a0),(levels[i+1],a1)] for q in (True,False) for t in (k,k+1)]
  f=[(0,1,5,4),(2,6,7,3)]
  if i==0:f.append((0,2,3,1))
  if i==len(levels)-2:f.append((4,5,7,6))
  if k==0 and (a0>0 or a1>0):f.append((0,4,6,2))
  if k==71 and (a0>0 or a1>0):f.append((1,3,7,5))
  m.add(v,f,stone[(i*2+k)%5])
# Exterior concentric stone and gold cornices respect open entry gap.
for z,r0,r1,h,mat in [(1.16,1,1.026,.25,marble),(1.85,1,1.019,.19,stone[2]),(9.0,1,1.032,.23,marble),(9.31,1,1.042,.26,gold),(9.64,1,1.045,.24,marble)]:
 g=rot_gap(z)
 for i in range(72):
  a=-pi/2+g+(2*pi-2*g)*i/72;b=-pi/2+g+(2*pi-2*g)*(i+1)/72
  arc(m,rx,ry,cy,z,z+h,r1,r1,a,b,mat)
  elliptic_strip(m,rx,ry,cy,z+h,r0,r1,mat,1,a,b-a)
m.finish("True elliptical cut limestone wall, open south foyer",c)
# Stone tracery around real curved facade, face-mounted glazing to the
# walls and structural articulated buttresses. Original modules repeat.
c=mod("Rotunda lancet windows and sculpted buttresses");m=Mesh()
for j in range(20):
 a=-pi/2+(j+.5)*2*pi/20
 if abs((a+pi/2+pi)%(2*pi)-pi)<.28:continue
 # Tangent plane aligned with the ellipse-facing wall. Windows fit
 # between alternating buttress bays; not used for terrain geometry.
 x,y,_=elliptic_point(rx,ry,cy,a,0)
 n=Vector((cos(a)/rx,sin(a)/ry,0)).normalized();yaw=math.degrees(atan2(n.x,-n.y))
 part=Mesh();pane_decor(part,0,-.13,2.35,2.05,5.63)
 m.transformed(part,x,y,0,yaw)
for j in range(20):
 a=-pi/2+j*2*pi/20
 if abs((a+pi/2+pi)%(2*pi)-pi)<.27:continue
 n=Vector((cos(a)/rx,sin(a)/ry,0)).normalized();x,y,_=elliptic_point(rx,ry,cy,a,0)
 # Tapered external ribs with a spire at the eave; facing each window bay.
 t=Mesh()
 t.extrude([(-.43,1.04),(.43,1.04),(.43,6.95),(.29,8.88),(0,10.2),(-.29,8.88),(-.43,6.95)],-.54,.17,marble)
 for s in (-1,1):
  t.box(s*.52,-.26,1.45,.20,.94,.7,stone[2]);t.box(s*.40,-.36,5.15,.09,.14,6.35,gold)
 t.lathe(0,-.27,[(8.6,.65),(8.87,.65),(9.15,.43),(9.8,.31),(10.3,.025)],stone[0],12)
 m.transformed(t,x+n.x*.12,y+n.y*.12,0,math.degrees(atan2(n.x,-n.y)))
m.finish("Twenty-bay Gothic window and buttress rhythm",c)
# Near-only separate masonry face courses, not part of the structural shell.
m=Mesh()
for j in range(20):
 a=-pi/2+j*2*pi/20
 if abs((a+pi/2+pi)%(2*pi)-pi)<.28:continue
 for k in range(10):
  z=2.0+k*.66;lo=a+.012+(k%2)*.008;hi=a+.038+(k%2)*.008
  arc(m,rx,ry,cy,z,z+.62,1.006,1.006,lo,hi,stone[(k+j)%5])
m.finish("Fine ashlar overlay",c)

# Large low-rise curved navy dome: continuous underlying shell + real slate
# courses and gilded structural ribs. Low profile leaves the tall front
# observatory clearly distinguishable from the other city landmark towers.
c=mod("Wide indigo observatory dome and gold ribs");m=Mesh()
profile=[(9.64,1.045),(10.45,1.024),(11.25,.978),(12.1,.91),(13.1,.82),(14.15,.70),(15.1,.55),(15.86,.39),(16.35,.21),(16.55,.03)]
for k in range(len(profile)-1):
 z0,r0=profile[k];z1,r1=profile[k+1]
 for j in range(96):
  a=2*pi*j/96;b=2*pi*(j+1)/96
  arc(m,rx,ry,cy,z0,z1,r0,r1,a,b,slate[(k+j//8)%5])
m.finish("Continuous dome roof skin",c)
m=Mesh()
for j in range(16):
 a=2*pi*j/16
 pts=[elliptic_point(rx*r*1.004,ry*r*1.004,cy,a,z+.055) for z,r in profile]
 tube(m,pts,.08,gold,6)
for z,r in [(9.72,1.055),(11.25,.987),(16.35,.22)]:
 pts=[elliptic_point(rx*r,ry*r,cy,2*pi*j/96,z) for j in range(97)]
 tube(m,pts,.11,bright if z<11 else gold,6)
m.lathe(0,cy,[(16.36,.65),(16.6,.67),(17,.4),(17.55,.18)],gold,16)
m.finish("Dome radial gilded ribs and crown",c)
m=Mesh()
# coarse courses stay visible at both LODs; fine shingles are near-only.
for k in range(len(profile)-1):
 z0,r0=profile[k];z1,r1=profile[k+1]
 for j in range(88):
  a=(j+.12+(k%2)*.5)*2*pi/88;b=a+.80*2*pi/88
  arc(m,rx,ry,cy,z0+.018,z1-.012,r0+.007,r1+.007,a,b,slate[(j*3+k)%5])
m.finish("Coarse dome shingle courses",c)
m=Mesh()
for k in range(len(profile)-1):
 z0,r0=profile[k];z1,r1=profile[k+1]
 for g in range(3):
  t0=g/3;t1=(g+.91)/3
  for j in range(128):
   a=(j+.10+((g+k)%2)*.5)*2*pi/128;b=a+.88*2*pi/128
   arc(m,rx,ry,cy,z0+(z1-z0)*t0+.031,z0+(z1-z0)*t1+.025,r0+(r1-r0)*t0+.011,r0+(r1-r0)*t1+.011,a,b,slate[(j+3*g+k)%5])
m.finish("Fine dome tile overlay",c)

# Two axial side wings, genuine pitched roofs and masonry. They add lateral
# mass and contrast to the broad continuous rotunda.
for s,name in [(-1,"Western study wing"),(1,"Eastern study wing")]:
 c=mod(name);m=Mesh();x=s*18.0
 m.box(x,1.5,4.42,8.1,15.5,6.84,stone[1]);m.box(x,1.5,1.32,8.45,15.85,.64,marble)
 m.box(x,1.5,7.86,8.45,15.85,.34,marble)
 m.box(x,1.5,8.09,8.55,15.89,.13,gold)
 # Ridge is parallel to x; rectangular visible supporting gables.
 for end in (-1,1):
  p=[(x+end*4.02,1.5-7.72,7.9),(x+end*4.02,1.5+7.72,7.9),(x+end*4.02,1.5,12.04)]
  m.add(p,[(0,1,2)],stone[0])
 for side in (-1,1):
  y=1.5+side*8.15
  m.add([(x-4.3,y,8.05),(x+4.3,y,8.05),(x+4.3,1.5,12.1),(x-4.3,1.5,12.1)],[(0,1,2,3)],slate[0])
  m.rod((x-4.3,y,8.05),(x+4.3,y,8.05),.12,gold,8)
 for j in range(2):
  p=Mesh();pane_decor(p,(j-.5)*3.0,-.15,2.17,2.05,4.65)
  m.transformed(p,x,-6.25,0,0)
  m.transformed(p,x,9.25,0,180)
 for j in range(4):
  p=Mesh();pane_decor(p,(j-1.5)*3.15,-.15,2.17,2.05,4.65)
  m.transformed(p,x+s*4.08,1.5,0,90*s)
 for xp in (x-3.85,x+3.85):
  spindle(m,xp,-6.30,8.08,2.55,.26,marble)
  m.box(xp,-6.42,4.6,.38,.42,6.7,marble)
 m.finish("Study hall shell, roof, tracery and pinnacles",c)
 tiles=Mesh()
 for side in (-1,1):
  for row in range(11):
   v0=row/11;v1=(row+.9)/11
   for j in range(12):
    xx=x-4.22+(j+.06+(row%2)*.29)*.68
    if xx+.57>x+4.3:continue
    y0=1.5+side*8.15*(1-v0);y1=1.5+side*8.15*(1-v1)
    z0=8.09+4.05*v0;z1=8.09+4.05*v1
    tiles.add([(xx,y0,z0),(xx+.60,y0,z0),(xx+.60,y1,z1),(xx,y1,z1)],[(0,1,2,3)],slate[(row+j*2)%5])
 tiles.finish("Fine wing tile overlay",c)

# Tall central tower with real passage. Lower enclosing side walls stop
# at the south door, rear remains open through the rotunda's actual notch.
c=mod("Central ivory observatory, open doorway and carved masonry");m=Mesh()
front=-12.95;back=-4.10;cyt=(front+back)*.5
for s in (-1,1):
 m.box(s*3.66,cyt,7.10,.92,back-front,12.20,stone[0])
 # square front masonry on both sides; central aperture remains real
 m.box(s*3.05,front+.43,4.34,1.64,.86,6.68,stone[1])
 m.box(s*3.25,front+.42,8.24,1.24,.84,1.12,marble)
 # Full-depth stone reveal, physically fills the blank flank slots.
 m.box(s*3.20,front-.13,4.55,1.75,.55,7.02,stone[2])
 m.box(s*3.2,front-.15,8.05,1.72,.56,.70,stone[0])
 for z in (1.4,2.1,4.4,7.52,8.1):
  m.box(s*3.22,front-.44,z,1.85,.17,.16,marble)
# Front wall above pointed arch: asymmetric rows of solid masonry
# outside aperture; upper tower mass continuous.
m.box(0,cyt,17.35,8.8,8.86,18.0,stone[1])
peak=arch_open(m,0,front-.26,1.04,2.22,4.06,.50)
band(m,0,front-.57,4.06,2.75,3.02,.38,stone[2],18,.018)
band(m,0,front-.82,4.06,2.87,2.96,.11,gold,18,.006)
# Fill arch spandrels with discrete geometry beyond the clear arc.
for s in (-1,1):
 a=2.78;pr=arch_profile(a,4.06,0,18)
 for j in range(len(pr)-1):
  x0,z0=pr[j];x1,z1=pr[j+1]
  poly=[(s*x0,z0),(s*x1,z1),(s*x1,8.42),(s*x0,8.42)]
  if max(z0,z1)>8.42:continue
  if s<0:poly=poly[::-1]
  m.extrude(poly,front+.01,front+.88,stone[(j+2)%5])
for s in (-1,1):
 for x in [s*3.80,s*2.78]:
  m.lathe(x,front-.46,[(1.04,.52),(1.25,.52),(1.48,.36),(4.02,.29),(4.24,.41),(4.42,.48)],marble,16)
  m.lathe(x,front-.28,[(8.50,.52),(8.73,.52),(9.04,.35),(23.6,.28),(23.85,.48),(24.12,.52)],marble,16)
  m.box(x,front-.54,15.9,.065,.10,13.7,gold)
# Tall decorative vertical bays along side and back facades.
for s in (-1,1):
 t=Mesh();pane_decor(t,0,-.12,10.5,2.3,10.4)
 m.transformed(t,s*4.41,cyt,0,90*s)
m.box(0,front-.28,8.56,8.64,.62,.26,marble);m.box(0,front-.63,8.75,8.72,.16,.12,gold)
m.box(0,cyt,25.65,9.22,9.24,.54,marble)
m.box(0,cyt,26.02,9.35,9.35,.17,gold)
# Corner piers wrap the observatory from ground to upper cornice.
for s in (-1,1):
 for y in (front+.12,back-.12):
  m.box(s*4.28,y,17.0,.66,.68,15.8,marble)
  for z in (9.1,15.1,22.5,24.6):
   m.box(s*4.28,y,z,.87,.88,.18,stone[2])
  m.box(s*4.28,y,24.92,.98,1.00,.40,marble)
 for z in (9.05,21.9,24.55):
  m.box(s*4.44,cyt,z,.26,8.8,.20,marble)
  m.box(s*4.58,cyt,z+.14,.08,8.74,.065,gold)
for z in (23.7,24.68):
 m.box(0,front-.10,z,8.8,.32,.31,marble)
 m.box(0,front-.30,z+.19,8.65,.09,.063,gold)
m.finish("Tower load-bearing walls and actual open arch",c)
# Tall front glazing and formal celestial astrolabe medallion (not portal).
c=mod("Sapphire astral medallion, tracery and carved stone relief");m=Mesh()
pane_decor(m,0,front-.07,9.53,4.95,12.85)
for x in (-1.25,1.25):m.box(x,front-.34,13.25,.13,.18,6.97,marble)
disk(m,0,front-.39,17.8,1.92,deep,56)
m.ring(0,front-.45,17.8,1.74,2.10,.36,marble,56)
m.torus(0,front-.67,17.8,1.79,.081,bright,56,8)
m.torus(0,front-.69,17.8,1.36,.042,gold,48,6)
m.torus(0,front-.67,17.8,.52,.035,gold,32,6)
for i in range(12):
 a=i*pi/6;u=Vector((cos(a),0,sin(a)));v=Vector((-sin(a),0,cos(a)))
 center=Vector((0,front-.65,17.8))
 m.add([center+u*1.49,center+u*1.64+v*.055,center+u*1.76,center+u*1.64-v*.055],[(0,1,2,3)],bright)
for i in range(8):
 a=i*pi/4;m.rod((.52*cos(a),front-.66,17.8+.52*sin(a)),(1.34*cos(a),front-.66,17.8+1.34*sin(a)),.030,gold,6)
m.extrude([(0,19.16),(.46,17.8),(0,16.44),(-.46,17.8)],front-.71,front-.64,glass[4])
# Small diamond crest between entrance and towering medallion.
m.extrude([(0,9.76),(.55,9.07),(0,8.38),(-.55,9.07)],front-.65,front-.50,gold)
m.extrude([(0,9.59),(.38,9.07),(0,8.55),(-.38,9.07)],front-.69,front-.66,glass[3])
m.finish("Original celestial blue-glass dial and pointed tracery",c)
m=Mesh()
# White stone course relief on visible faces, outside window mouths.
for s in (-1,1):
 for k in range(15):
  lo=9.0+k*.98
  for j in range(2):
   x=s*(2.78+j*.64)
   m.add([(x-.29,front-.055,lo),(x+.29,front-.055,lo),(x+.29,front-.055,lo+.94),(x-.29,front-.055,lo+.94)],[(0,1,2,3)],stone[(j+k)%5])
# More thin physical ashlar facing on the upper exposed south and side
# planes; each separated joint retains the natural gray limestone palette.
for k in range(12):
 lo=22.20+k*.26
 if lo>=25.4:break
 for j in range(8):
  x=-3.9+j*.98+(k%2)*.25
  if x+.88>4.25:continue
  m.add([(x,front-.062,lo),(x+.88,front-.062,lo),(x+.88,front-.062,lo+.225),(x,front-.062,lo+.225)],[(0,1,2,3)],stone[(k+j*2)%5])
for sign in (-1,1):
 for k in range(27):
  lo=9.05+k*.59
  for j in range(8):
   y=front+.25+j*1.05+(k%2)*.28
   if y+.98>back-.10:continue
   if abs(y+.49-cyt)<1.38 and 10.3<lo<21.2:continue
   q=[(sign*4.414,y,lo),(sign*4.414,y+.98,lo),(sign*4.414,y+.98,lo+.55),(sign*4.414,y,lo+.55)]
   m.add(q if sign>0 else q[::-1],[(0,1,2,3)],stone[(k+j)%5])
m.finish("Fine tower ashlar overlay",c)

# Tall flaring spire in slate. Distinct golden rib silhouette and a cropped
# gable panel front, real faceted crown crystal.
c=mod("Tall octagonal cobalt spire and aether finial");m=Mesh()
n=8;ang=pi/8
profile=[(25.92,5.05),(26.6,4.85),(27.35,4.32),(28.7,3.64),(30.15,2.96),(32.2,2.30),(34.4,1.61),(36.8,.91),(38.7,.43)]
for k in range(len(profile)-1):
 z0,r0=profile[k];z1,r1=profile[k+1]
 for j in range(n):
  a=ang+2*pi*j/n;b=ang+2*pi*(j+1)/n
  v=[(r*cos(t),cyt+r*sin(t),z) for z,r in ((z0,r0),(z1,r1)) for t in (a,b)]
  m.add(v,[(0,1,3,2)],slate[(j+k)%5])
for j in range(n):
 a=ang+2*pi*j/n
 pts=[(r*cos(a),cyt+r*sin(a),z) for z,r in profile]
 tube(m,pts,.071,gold,6)
for z,r in [(26.09,5.18),(27.4,4.34),(30.3,2.99),(34.5,1.63),(38.72,.48)]:
 m.lathe(0,cyt,[(z-.065,r),(z+.065,r)],gold,8,ang)
m.lathe(0,cyt,[(38.62,.51),(38.86,.60),(39.1,.35),(39.52,.53),(39.72,.27)],gold,16)
crystal(m,0,cyt,41.55,.66,3.65,pi/6)
for j in range(4):
 a=pi/4+j*pi/2
 m.rod((.25*cos(a),cyt+.25*sin(a),39.35),(1.08*cos(a),cyt+1.08*sin(a),40.3),.061,gold,8)
 m.rod((1.08*cos(a),cyt+1.08*sin(a),40.3),(.37*cos(a),cyt+.37*sin(a),40.9),.055,gold,8)
for s in (-1,1):spindle(m,s*4.42,front+.1,25.86,1.68,.28,marble)
# Original roof gable, shallow and visible above main tower.
m.extrude([(-1.62,26.37),(0,30.39),(1.62,26.37)],cyt-5.07,cyt-4.77,stone[0])
for s in (-1,1):
 m.rod((s*1.70,cyt-5.15,26.38),(0,cyt-5.15,30.42),.095,gold,8)
disk(m,0,cyt-5.18,27.74,.82,glass[1],32)
m.ring(0,cyt-5.20,27.74,.78,.94,.17,marble,32);m.torus(0,cyt-5.32,27.74,.78,.045,bright,32,6)
m.finish("Continuous octagonal spire, finial and gold ribs",c)
m=Mesh()
# Thin discrete slate courses across each octagonal face; coarse layers
# protect the far silhouette without expensive decimation.
for k in range(len(profile)-1):
 z0,r0=profile[k];z1,r1=profile[k+1]
 for j in range(n):
  a=ang+2*pi*j/n;b=ang+2*pi*(j+1)/n
  for rr in range(3):
   u0=rr/3;u1=(rr+.9)/3
   for g in range(6):
    t0=(g+.035)/6;t1=(g+.95)/6
    def q(u,t):
     r=r0+(r1-r0)*u+.016
     return (r*((1-t)*cos(a)+t*cos(b)),cyt+r*((1-t)*sin(a)+t*sin(b)),z0+(z1-z0)*u+.014)
    m.add([q(u0,t0),q(u0,t1),q(u1,t1),q(u1,t0)],[(0,1,2,3)],slate[(j+k+rr+g)%5])
m.finish("Fine spire tile overlay",c)

# Four cantilevered observatory pavilions with faceted arcane instruments,
# bronze rings and solid curved supporting ribs, at two heights.
c=mod("Four suspended crystal observatory platforms");m=Mesh()
for s in (-1,1):
 for high in (False,True):
  x=s*(7.65 if high else 12.0);y=-3.35 if high else 1.20;z=20.55 if high else 15.15;r=2.50 if high else 1.95
  # Support rises from actual adjacent architecture, then flares.
  source=(s*(3.9 if high else 10.15),y,z-4.25 if high else z-2.5)
  for k in (-1,0,1):
   pts=[(source[0],source[1]+k*.57,source[2]),(s*(abs(x)-2.1),y+k*.67,z-1.95),(s*(abs(x)-.73),y+k*.82,z-.63),(x,y+k*.9,z-.12)]
   tube(m,pts,.19 if k else .26,marble,8)
  m.lathe(x,y,[(z-1.42,.24),(z-1.02,.41),(z-.53,r*.52),(z-.21,r*.86),(z,r),(z+.18,r)],marble,32)
  m.lathe(x,y,[(z+.18,r),(z+.27,r*1.02),(z+.36,r*.98)],gold,32)
  m.cylinder(x,y,z+.36,r*.78,.085,azure,32)
  for j in range(8):
   a=j*pi/4
   q=Vector((x+r*.89*cos(a),y+r*.89*sin(a),z+.43))
   m.rod(q,q+Vector((.19*cos(a),.19*sin(a),.22)),.055,gold,6)
  # Orb with real geometric ring and faceted crystal suspended above pedestal.
  m.lathe(x,y,[(z+.44,.64),(z+.61,.67),(z+.81,.43),(z+.96,.47)],brass,24)
  crystal(m,x,y,z+2.30,.54 if high else .46,1.98 if high else 1.65,pi/6)
  m.torus(x,y,z+2.27,1.03 if high else .92,.051,bright,32,6)
  pts=[(x+.84*cos(a*2*pi/24),y+.84*sin(a*2*pi/24),z+2.27+.42*sin(a*2*pi/24)) for a in range(25)]
  tube(m,pts,.042,azure,6)
m.finish("Cantilever braces, platform rims and four floating arcane crystals",c)

# Ground-level teaching room: interior bookshelves and two lecture desks
# stay outside the tested central path. These are modeled props, not NPCs.
c=mod("Ground floor study chamber and reading furniture");m=Mesh();books=Mesh()
for s in (-1,1):
 for x in [s*6.7,s*10.2]:
  y=7.4
  m.box(x,y,2.61,2.8,.52,3.22,wood)
  for j in range(4):
   z=1.24+j*.74
   m.box(x,y-.30,z,2.81,.82,.13,wood)
   for k in range(11):
    h=.34+(k*7%5)*.055
    books.box(x-1.20+k*.225,y-.31,z+.08+h*.50,.17,.38,h,[ink,red,azure,wood,brass][(k+j)%5])
  m.box(x,y-.39,3.97,2.92,.21,.13,gold)
 for x,y in [(s*5.8,1.4),(s*7.3,4.7)]:
  m.box(x,y,1.96,2.45,1.15,.19,wood)
  for a in (-1,1):
   for b in (-1,1):m.box(x+a*1.02,y+b*.43,1.48,.14,.14,.92,wood)
  m.box(x,y,2.10,.58,.42,.12,ink);m.box(x+.30,y+.12,2.17,.45,.36,.072,pave[2])
# Rear focal teaching lectern and free-standing geometric compass.
m.lathe(0,9.2,[(1.02,1.6),(1.19,1.6),(1.25,1.32),(1.60,1.17)],marble,32)
m.lathe(0,9.2,[(1.6,.72),(1.82,.72),(2.05,.4),(2.42,.46)],brass,16)
m.torus(0,9.2,3.25,.82,.09,gold,40,8)
crystal(m,0,9.2,3.20,.39,1.20)
m.finish("Study shelves, writing tables and lectern",c)
books.finish("Fine individual study books",c)

# Preview only studio.
m=Mesh();m.box(0,0,-.16,160,160,.18,pave[1]);m.finish("Neutral preview floor",studio)
sun=bpy.data.lights.new("Upper city morning sunlight","SUN");sun.energy=2.75;sun.angle=.16;sun.color=(1,.92,.8)
o=bpy.data.objects.new("Preview sun",sun);studio.objects.link(o);o.rotation_euler=(.51,-.54,-.30)
def area(name,pos,power,col,size,target):
 d=bpy.data.lights.new(name,"AREA");d.energy=power;d.color=col;d.shape="DISK";d.size=size;o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Blue sky bounce",(34,-46,38),13500,(.65,.8,1),32,(0,0,15))
area("Warm stone rim",(-25,32,50),16000,(1,.88,.68),32,(0,0,18))
area("Teaching chamber", (0,2,7),2100,(1,.86,.70),5,(0,0,1))
world=bpy.data.worlds.new("Alpine sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.57,.68,.82,1);world.node_tree.nodes["Background"].inputs[1].default_value=.60;sc.world=world
def cam(n,eye,target,scale):
 d=bpy.data.cameras.new(n);o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=eye;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;d.clip_end=300;return o
hero=cam("Academy three-quarter view",(32,-88,30),(0,0,20.6),57)
frontcam=cam("Academy south elevation",(0,-100,22),(0,0,21),55)
close=cam("Southern arch and astrolabe", (14,-45,14),(0,-7,12),30)
sc.camera=hero;sc.render.engine="CYCLES";sc.cycles.samples=28;sc.cycles.use_denoising=False;sc.render.resolution_x=1500;sc.render.resolution_y=1440;sc.render.resolution_percentage=100;sc.render.image_settings.file_format="PNG";sc.view_settings.view_transform="AgX"

# Actual evaluated geometry support and open central teaching chamber.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
verts=[];faces=[];stats={};bounds=[[1e9,-1e9] for _ in range(3)]
for c in game.children:
 count=0
 for ob in c.objects:
  e=ob.evaluated_get(deps);me=e.to_mesh();me.calc_loop_triangles();n=len(verts);vs=[ob.matrix_world@p.co for p in me.vertices]
  verts.extend(vs);faces.extend(tuple(n+i for i in t.vertices) for t in me.loop_triangles)
  for q in vs:
   for i in range(3):bounds[i][0]=min(bounds[i][0],q[i]);bounds[i][1]=max(bounds[i][1],q[i])
  count+=len(me.loop_triangles);e.to_mesh_clear()
 stats[c.name]={"triangles":count,"objects":len(c.objects)}
print("ACADEMY_RAW",json.dumps(stats),bounds,flush=True)
assert len(stats)==11 and all(max(abs(v) for v in b)<=l for b,l in zip(bounds,(23,17,44))),bounds
bvh=BVHTree.FromPolygons(verts,faces,all_triangles=True)
clear=ground=step=join=0
for x in (-1.65,-1.10,-.55,0,.55,1.1,1.65):
 for h in (1.28,1.8,2.5,3.2,4.0,4.6):
  hit=bvh.ray_cast(Vector((x,-13.5,h)),Vector((0,1,0)),19.5)[0];assert hit is None,("academy open entry/chamber",x,h,hit);clear+=1
 for y in (-13.4,-12,-10,-8,-6,-4,-2,0,2,4,6):
  hit=bvh.ray_cast(Vector((x,y,1.22)),Vector((0,0,-1)),.45)[0];assert hit is not None and abs(hit.z-1)<.04,("academy floor",x,y,hit);ground+=1
for x in (-1.65,-.825,0,.825,1.65):
 for i in range(5):
  y=-16.6+i*.6+.3;h=(i+1)*.2
  hit=bvh.ray_cast(Vector((x,y,1.2)),Vector((0,0,-1)),1.4)[0];assert hit is not None and abs(hit.z-h)<.024,("academy step",x,y,h,hit);step+=1
for x in (-1.65,-.825,0,.825,1.65):
 for y in (-13.61,-13.56,-13.51,-13.46):
  hit=bvh.ray_cast(Vector((x,y,1.2)),Vector((0,0,-1)),.45)[0];assert hit is not None and abs(hit.z-1)<.02,("academy stair/platform join",x,y,hit);join+=1
report={"module_count":len(stats),"modules":stats,"triangles":sum(v["triangles"] for v in stats.values()),"bounds_blender_m":bounds,"entry_rays_clear":clear,"court_support_rays":ground,"entry_stair_tread_rays":step,"stair_platform_join_rays":join,"tested_clear_width_m":3.3,"tested_clear_height_above_floor_m":3.6,"runtime_connected":False}
print("MAGIC_ACADEMY_VERIFIED",json.dumps(report),flush=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for ca,n in [(hero,"Magic_Academy_Perspective.png"),(frontcam,"Magic_Academy_Elevation.png"),(close,"Magic_Academy_Entrance.png")]:
 sc.camera=ca;sc.render.filepath=str(preview/n);bpy.ops.render.render(write_still=True)
 if "hero-only" in sys.argv:break
