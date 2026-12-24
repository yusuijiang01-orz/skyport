"""Original mine gatehouse, exposed timber and a genuine walk-through stone tunnel.
All model parts are authored geometry. The studio is excluded from native LODs.
blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_mine_hall.py -- <blend> <preview>
"""
import bpy,sys,pathlib,random,math,hashlib,json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Grand Capital | Crystal Mine Hall"
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
rng=random.Random(8194)
rock=[material("Igneous schist "+str(i),h,noise=.22) for i,h in enumerate(["4e555a","666968","777b7b","545e62","90908a","3a444c"])]
ore=[material("Translucent azure ore "+str(i),h,.27,.24,emission=e) for i,(h,e) in enumerate([("1d6699",.18),("298fc4",.3),("5abbe6",.44),("90dbf9",.55),("d0f2ff",.75)])]
timber=[material("Darkened oak "+str(i),h,noise=.25) for i,h in enumerate(["695139","8f704a","4e4436","a58152"])]
iron=material("Forged rail iron","37444a",.36,.65);dark=material("Mine tunnel deep rock","313940",noise=.25)
pave=[material("Mine paving "+str(i),h,noise=.16) for i,h in enumerate(["949da0","aab1af","bec1bb","879191"])]
def group(n,parent=None,asset=False):
 c=bpy.data.collections.new(n);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · Mine hall architecture");studio=group("PREVIEW ONLY")
def mod(n):return group(n,game,True)
def beam(m,a,b,width,depth,mat):
 a,b=Vector(a),Vector(b);u=(b-a).normalized();r=u.cross(Vector((0,1,0)))
 if r.length<.01:r=Vector((1,0,0))
 else:r.normalize()
 s=u.cross(r).normalized()
 v=[tuple(p+r*(x*width/2)+s*(y*depth/2)) for p in (a,b) for x,y in ((-1,-1),(1,-1),(1,1),(-1,1))]
 m.add(v,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)
def masonry(m,x0,x1,y,z0,z1,depth=.2,step=.65,width=.94,clip=None):
 for row in range(math.ceil((z1-z0)/step)):
  low=z0+row*step;high=min(z1,low+step-.035)
  f=x0-(width*.5 if row%2 else 0)
  while f<x1:
   a=max(x0,f);b=min(x1,f+width-.025)
   if clip:a,b=clip(a,b,low,high)
   if b-a>.07 and high-low>.04:m.box((a+b)/2,y,(low+high)/2,b-a,depth,high-low,stone[(round((f-x0)/width)+row*3)%5])
   f+=width
# The ogee opening is wide at the base, then smoothly converges to a crown.
base=[(6.0,0),(6.0,2.6),(5.60,4.36),(4.90,6.10),(3.60,7.82),(1.75,9.25),(0,10.3)]
def profile(offset):
 return [(x+offset*(x/6 if x<1 else .86),z+offset*(z/10.3)) for x,z in base]
def arch_strip(m,a,b,y0,y1,mat,div=3,gap=.012):
 ps=profile(a);qs=profile(b)
 for s in (-1,1):
  for i in range(len(ps)-1):
   for j in range(div):
    def interp(P,f):
     x,z=P[i];X,Z=P[i+1];return (s*(x+(X-x)*f),z+(Z-z)*f)
    t=(j+gap)/div;u=(j+1-gap)/div
    m.extrude([interp(ps,t),interp(qs,t),interp(qs,u),interp(ps,u)],y0,y1,mat[(i*div+j)%len(mat)] if isinstance(mat,list) else mat)
def arch_x(z,p):
 if z>=p[-1][1]:return 0
 for a,b in zip(p,p[1:]):
  if a[1]<=z<b[1]:
   t=(z-a[1])/(b[1]-a[1]);return a[0]*(1-t)+b[0]*t
 return p[0][0]
def gem(m,x,y,z,r,h,leanx=0,leany=0):
 n=6;rot=rng.random()*pi;rows=[(0,.78),(.12,1),(.70,.89)]
 v=[]
 for t,rr in rows:
  for i in range(n):
   a=rot+i*2*pi/n;v.append((x+leanx*t+r*rr*cos(a),y+leany*t+r*rr*sin(a),z+h*t))
 v.append((x+leanx,y+leany,z+h));m.add(v,[tuple(range(n-1,-1,-1))],ore[0])
 for j in range(2):
  for i in range(n):m.add([v[j*n+i],v[j*n+(i+1)%n],v[(j+1)*n+(i+1)%n],v[(j+1)*n+i]],[(0,1,2,3)],ore[(i+j)%4])
 for i in range(n):m.add([v[2*n+i],v[2*n+(i+1)%n],v[-1]],[(0,1,2)],ore[1+(i%4)])
 # Narrow highlight on one actual face, no billboard or imported texture.
# Architecture: raised stone face supported by a continuous true Gothic frame.
c=mod("Central arch and dressed gable");m=Mesh()
arch_strip(m,0,1.42,-10.05,-8.2,stone,div=4,gap=0)
arch_strip(m,-.02,.22,-10.48,-10.02,marble,4)
arch_strip(m,.22,.86,-10.37,-10.04,azure,4)
arch_strip(m,.86,1.10,-10.57,-10.04,marble,4)
arch_strip(m,1.10,1.42,-10.45,-10.04,stone,4)
# Fill above and along the frame, never inside its true opening.
P=profile(1.20);half=7.9;gable=lambda x:15.9-.48*abs(x)
for side in (-1,1):
 for i in range(len(P)-1):
  a,b=P[i],P[i+1]
  m.extrude([(side*a[0],a[1]),(side*half,a[1]),(side*half,b[1]),(side*b[0],b[1])],-10.04,-7.6,stone[i%5])
 m.extrude([(0,P[-1][1]),(side*half,P[-1][1]),(side*half,gable(half)),(0,gable(0))],-10.04,-7.6,stone[2])
 for z in (0.27,.63,1.34):
  m.box(side*6.72,-9.44,z,1.96,2.35,.4 if z<1 else .18,marble if z<1 else azure)
 for z in (2.4,7.1,11.6):
  m.box(side*7.73,-10.2,z,.38,.39,.23,marble)
 # Gable side wall ashlar clips both arch and roof slope.
 def clip(a,b,low,high):
  left=arch_x(low,P)+.08;right=min(half,(15.9-high)/.48)
  if side>0:return max(a,left),min(b,right)
  return max(a,-right),min(b,-left)
 masonry(m,0 if side>0 else -half,half if side>0 else 0,-10.05,.90,15.82,.18,.61,1.08,clip)
 beam(m,(side*7.98,-10.23,12.02),(0,-10.23,15.91),.44,.48,marble)
 beam(m,(side*8.02,-10.40,12.10),(0,-10.40,16.03),.14,.16,azure)
 m.box(side*7.66,-10.18,10.4,.62,.4,3.6,azure)
 m.box(side*7.66,-10.43,10.4,.12,.11,3.2,gold)
# A sculpted octagonal gem shield above the arch, set in blue enamel and stone.
z=11.95
for scale,y0,y1,mat in [(1.34,-10.44,-9.97,marble),(1.08,-10.61,-10.43,azure),(.88,-10.74,-10.60,gold),(.74,-10.83,-10.73,deep)]:
 pts=[(scale*cos(pi/4*i),z+scale*1.27*sin(pi/4*i)) for i in range(8)]
 m.extrude(pts,y0,y1,mat)
# Real faceted front-facing shield crystal.
v=[(0,-11.04,z+1.08),(-.63,-10.82,z),(0,-11.54,z),(.63,-10.82,z),(0,-11.04,z-.94)]
for f,mat in [((0,1,2),ore[3]),((0,2,3),ore[2]),((1,4,2),ore[1]),((2,4,3),ore[4])]:m.add([v[i] for i in f],[(0,1,2)],mat)
m.finish("Layered open arch with ashlar and crystal badge",c,.008)
# Roof: deep blue thick tile courses, ridge cap, return eaves. Actual sloped tiles.
def gable_roof(m,x,y,w,d,eave,ridge,tilew=.49):
 run=w/2
 pts=[(x-run,eave-.15),(x,eave+ridge-.15),(x+run,eave-.15),(x+run,eave),(x,eave+ridge),(x-run,eave)]
 m.extrude(pts,y-d/2,y+d/2,slate[0])
 rows=math.ceil(run/.40)
 for s in (-1,1):
  for i in range(rows):
   x0=run*i/rows;x1=run*(i+1)/rows+.023
   def ht(q):return eave+ridge*(1-q/run)+.06
   j=-1
   while (yy:=y-d/2+j*tilew-(tilew*.5 if i%2 else 0))<y+d/2:
    y0=max(y-d/2,yy);y1=min(y+d/2,yy+tilew-.017);j+=1
    if y1-y0<.05:continue
    m.extrude([(x+s*x0,ht(x0)),(x+s*x1,ht(x1)),(x+s*x1,ht(x1)+.105),(x+s*x0,ht(x0)+.105)],y0,y1,slate[(i+j*3)%5])
  beam(m,(x+s*run,y-d/2,eave-.14),(x+s*run,y+d/2,eave-.14),.20,.29,azure)
  for face in (-1,1):
   beam(m,(x+s*run,y+face*d/2,eave-.08),(x,y+face*d/2,eave+ridge+.02),.26,.25,slate[1])
   beam(m,(x+s*run,y+face*(d/2+.08),eave-.25),(x,y+face*(d/2+.08),eave+ridge-.15),.13,.12,marble)
 for j in range(math.ceil(d/.62)):
  yy=min(y+d/2-.17,y-d/2+.19+j*.62)
  m.box(x,yy,eave+ridge+.12,.32,.62,.17,slate[(j+1)%5])
c=mod("Central glazed slate roof");m=Mesh();gable_roof(m,0,-4.6,16.9,12.3,12.02,4.10);m.finish("Stone cornice and overlapping slate courses",c,.006)
# Left and right flanking wings with tapering stone watchtowers, lantern arcades,
# covered timber goods lanes and separately open, arched alcoves.
for side in (-1,1):
 c=mod("West wing and timber arcade" if side<0 else "East wing and timber arcade");m=Mesh()
 x=side*11.1
 # Side building behind the arcade, actual door opening to a small gallery.
 m.box(x,-2.8,5.1,7.1,7.5,10.2,stone[1])
 for face in (-1,1):
  masonry(m,x-3.52,x+3.52,-2.8+face*3.77,0.7,9.8,.15,.64,.86)
 m.box(x,-6.60,.27,7.4,.4,.54,marble);m.box(x,-6.63,7.03,7.2,.34,.22,marble)
 m.box(x,-6.64,7.7,7.2,.20,1.10,azure);m.box(x,-6.69,8.26,7.28,.32,.18,marble)
 # Small blue Gothic pane set into the facade rather than pictorial decal.
 m.extrude([(x-.44,7.24),(x+.44,7.24),(x+.44,7.79),(x,8.21),(x-.44,7.79)],-6.84,-6.66,deep)
 for a,b in [((x-.47,-6.90,7.2),(x-.47,-6.90,7.78)),((x-.47,-6.90,7.78),(x,-6.90,8.23)),((x,-6.90,8.23),(x+.47,-6.90,7.78)),((x+.47,-6.90,7.78),(x+.47,-6.90,7.20))]:beam(m,a,b,.11,.10,marble)
 # Long wing roof oriented along the x axis: convert tiled gable built locally.
 wing=Mesh();gable_roof(wing,0,0,8.3,7.70,10.18,2.25,.56);m.transformed(wing,x,-2.8,0,90)
 # Square tapered watchtower and actual open upper lantern gallery.
 tx=side*14.35;ty=-1.6
 m.box(tx,ty,.32,2.96,2.96,.64,marble)
 for row in range(15):
  z0=.66+row*.65;size=2.77-.021*row
  m.box(tx,ty,z0+.302,size-.045,size-.045,.605,stone[row%5])
  for face in (-1,1):
   for sidewall in (False,True):
    for j in range(3):
     v=(j-1)*size/3
     m.box(tx+(face*size/2 if sidewall else v),ty+(v if sidewall else face*size/2),z0+.302,.13 if sidewall else size/3-.03,size/3-.03 if sidewall else .13,.60,stone[(j+row*2)%5])
 m.box(tx,ty,10.56,3.05,3.05,.52,marble);m.box(tx,ty,10.92,3.16,3.16,.18,gold)
 for a in (-1,1):
  for b in (-1,1):
   m.box(tx+a*1.18,ty+b*1.18,12.05,.29,.29,2.25,timber[1])
 for a in (-1,1):
  for b in (-1,1):
   beam(m,(tx+a*1.18,ty+b*1.18,11.65),(tx,ty+b*1.18,13.13),.14,.18,timber[1])
 m.box(tx,ty,13.17,3.12,3.12,.24,timber[0])
 # Square pavilion roof as actual 4-sided stepped slate pyramid.
 for k in range(9):
  r0=1.72*(1-k/9);r1=1.72*(1-(k+1)/9)+.03
  m.lathe(tx,ty,[(13.30+k*.27,r0*sqrt(2)),(13.30+(k+1)*.27,r1*sqrt(2)),(13.30+(k+1)*.27+.11,r1*sqrt(2))],slate[k%5],4,pi/4)
 m.lathe(tx,ty,[(15.76,.18),(16.01,.13),(16.32,.035)],gold,8)
 # Weathered wooden canopy set in front, pitched blue tiles and beam joinery.
 for dx in (-3.15,0,3.15):
  for yy in (-11.05,-6.95):
   m.box(x+dx,yy,.23,.66,.64,.46,marble)
   m.box(x+dx,yy,2.47,.36,.36,4.27,timber[1])
   m.box(x+dx,yy,4.53,.47,.47,.28,timber[0])
 for yy in (-11.05,-7.0):
  beam(m,(x-3.60,yy,4.53),(x+3.60,yy,4.53),.35,.38,timber[0])
  for dx in (-3.15,0,3.15):
   for s in (-1,1):
    if abs(dx+s*1.10)>3.3:continue
    beam(m,(x+dx,yy,3.50),(x+dx+s*1.10,yy,4.54),.18,.22,timber[1])
 for dx in (-3.4,-2.24,-1.12,0,1.12,2.24,3.4):
  beam(m,(x+dx,-11.46,4.78),(x+dx,-6.68,6.47),.17,.23,timber[2])
 for row in range(12):
  y0=-11.52+row*.405;y1=y0+.42
  for j in range(16):
   x0=x-3.73+j*.465-(.22 if row%2 else 0);x1=min(x+3.73,x0+.45);x0=max(x-3.73,x0)
   if x1-x0<.05:continue
   h0=4.86+(y0+11.52)*.36;h1=4.86+(y1+11.52)*.36
   vs=[(X,Y,Z+o) for o in (0,.12) for X,Y,Z in [(x0,y0,h0),(x1,y0,h0),(x1,y1,h1),(x0,y1,h1)]]
   m.add(vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],slate[(row+j)%5])
 # Dark inset cart service portal, shallow secondary entry not part of main cave.
 px=x+side*.9
 m.extrude([(px-1.0,.02),(px+1.0,.02),(px+1.0,1.68),(px+.72,2.26),(px,2.53),(px-.72,2.26),(px-1.0,1.68)],-6.88,-6.69,dark)
 for s in (-1,1):
  m.box(px+s*1.16,-6.93,1.0,.32,.33,2.0,marble)
  for j in range(8):
   a=j*pi/16;b=(j+1)*pi/16
   m.extrude([(px+s*r*cos(t),1.6+r*sin(t)) for r,t in [(1,a),(1.3,a),(1.3,b),(1,b)]],-7.05,-6.7,stone[j%5])
 m.finish("Limestone wing, watchtower and timber-supported roof",c,.009)
# Real irregular stone tunnel: continuous ring triangulation with multiple rock
# strata and structural ribs along its full depth, open front AND rear.
c=mod("Walk-through natural rock tunnel");m=Mesh()
sections=[-9.0,-7.4,-5.2,-2.8,-.4,2.2,4.8,7.4,10.0,13.6]
n=30
inner=[];outer=[]
for i,y in enumerate(sections):
 for j in range(n+1):
  t=pi*j/n
  # high clear cross-section with jagged natural variable silhouette.
  rx=5.92+.22*sin(i*.75)+rng.uniform(-.17,.23)
  rz=9.65+.18*sin(i*.83)+rng.uniform(-.34,.28)
  z=rz*sin(t)+(.06 if 0<j<n else -.04)
  x=rx*cos(t)
  inner.append((x,y+rng.uniform(-.28,.28) if i not in(0,len(sections)-1) else y,z))
  outer.append((x*1.34,y,z*1.19+.22))
def tunnel_skin(rows,flip=False):
 for i in range(len(sections)-1):
  for j in range(n):
   a=i*(n+1)+j;b=a+1;c0=a+n+1;d=b+n+1
   mat=rock[(i+j*3+rng.randrange(4))%len(rock)]
   if i>=4 and not flip:mat=rock[3+(i+j)%3]
   vs=[rows[k] for k in (a,b,c0,d)]
   faces=[(0,1,2),(1,3,2)] if (i+j)%2==0 else [(0,1,3),(0,3,2)]
   if flip:faces=[tuple(reversed(f)) for f in faces]
   m.add(vs,faces,mat)
tunnel_skin(inner);tunnel_skin(outer,True)
for i in (0,len(sections)-1):
 for j in range(n):
  a=i*(n+1)+j;b=a+1
  m.add([inner[a],inner[b],outer[b],outer[a]],[(0,1,2,3)],rock[(j+2)%5])
# Genuine subterranean supports, not blockers.
for yy in (-8.70,-3.8,1.6,7.0,11.9):
 for s in (-1,1):
  beam(m,(s*5.65,yy,.02),(s*5.38,yy,3.95),.29,.37,timber[0])
  beam(m,(s*5.38,yy,3.95),(s*4.76,yy,6.15),.27,.37,timber[1])
  beam(m,(s*4.76,yy,6.15),(s*2.7,yy,8.35),.29,.37,timber[0])
  beam(m,(s*2.7,yy,8.35),(0,yy,9.14),.31,.37,timber[1])
  beam(m,(s*5.30,yy,3.65),(s*4.10,yy,5.04),.15,.20,timber[2])
  m.box(s*5.55,yy,.14,.65,.65,.28,rock[2])
  m.box(s*5.02,yy-.20,3.40,.22,.24,.31,gold)
  m.box(s*5.02,yy-.35,3.53,.14,.14,.21,crystal)
m.finish("Faceted deep tunnel and repeated working timber ribs",c,.003)
# Rock masses are actual faceted irregular polyhedra, with layered angular
# overlapping ridges and protruding ore clusters. Silhouette asymmetry is intentional.
def boulder(m,x,y,z,rx,ry,h):
 n=9;rot=rng.random()*pi;v=[]
 for f,rr in [(0,.88),(.27,1),(.52,.87),(.78,.67),(.95,.38)]:
  ox=rng.uniform(-.20,.20)*rx;oy=rng.uniform(-.15,.15)*ry
  for j in range(n):
   a=2*pi*j/n+rot;noise=rng.uniform(.81,1.17)
   v.append((x+ox+rx*rr*noise*cos(a),y+oy+ry*rr*noise*sin(a),z+h*(f+rng.uniform(-.035,.035))))
 v.append((x+rng.uniform(-.25,.25)*rx,y+rng.uniform(-.25,.25)*ry,z+h))
 for k in range(4):
  for i in range(n):
   a=k*n+i;b=k*n+(i+1)%n;c=a+n;d=b+n
   m.add([v[a],v[b],v[c],v[d]],[(0,1,2),(1,3,2)],rock[rng.randrange(5)])
 for i in range(n):m.add([v[4*n+i],v[4*n+(i+1)%n],v[-1]],[(0,1,2)],rock[rng.randrange(5)])
for side in (-1,1):
 c=mod("Western cliff and crystal vein" if side<0 else "Eastern cliff and crystal vein");m=Mesh()
 # Mountain lobes wrap each flank and continue behind, without sealing passage.
 for row in range(4):
  for j in range(4):
   if row==0 and j<3:continue # leave the entire front timber canopy visible
   yy=(-5.25 if row==0 else 1.7+(row-1)*4.4)+rng.uniform(-.35,.35)
   xx=side*(9.7+j*2.48+rng.uniform(-.20,.20))
   h=(9.8-j*1.1)*rng.uniform(.81,1.10)+(1.0 if side>0 else 0)
   boulder(m,xx,yy,-.05,1.65+rng.uniform(.0,.25),2.5 if row<3 else 2.15,h)
 for j in range(8):
  xx=side*(15.5+j*.40+rng.uniform(-.18,.18));yy=-9.3+rng.uniform(-.45,.50)
  boulder(m,xx,yy,-.05,.55+rng.random()*.32,.66+rng.random()*.50,.4+rng.random()*1.28)
 # Blue veins grow in front of the flanking rocks rather than inside solid
 # masonry. Distinct large spires and small shards generate a layered silhouette.
 for cluster,yy,sz,count in [(17.0,-11.15,1.10 if side<0 else 1.43,13),(15.65,-11.6,.44,7),(17.9,-8.0,.74,7)]:
  for j in range(count):
   angle=(j/(count-1)-.5)*1.7
   rr=.27+(.53 if j<3 else .24)*rng.random()
   height=sz*rng.uniform(2.7,5.2)*(1.24 if j==0 else 1)
   xx=side*(cluster+rng.uniform(-.70,.62));y=yy+rng.uniform(-.38,.40)
   max_lean=(19.7-abs(xx)-rr*sz)
   lean=side*max(-1.5,min(max_lean,sin(angle)*height*.26))
   gem(m,xx,y,.04,rr*sz,height,lean,rng.uniform(-.10,.10)*height)
 m.finish("Natural jagged cliffs and actual faceted ore formations",c,.002)
# Forecourt, flush walkable tunnel floor, rail sidings, ore carts and crates.
c=mod("Mine floor, working rails and carts");m=Mesh()
m.box(0,0,-.13,39.2,27.4,.20,pave[1])
for ix in range(35):
 for jy in range(24):
  xx=-19.1+ix*1.12+(jy%2)*.21;yy=-13.0+jy*1.12
  if xx>19.35:continue
  m.box(xx,yy,-.026,1.09,1.08,.052,pave[(ix+jy*3)%4])
for s in (-1,1):
 x=s*12.0
 for o in (-.53,.53):
  m.box(x+o,-10.1,.13,.085,6.8,.10,iron)
  m.box(x+o,-10.1,.20,.13,6.8,.065,iron)
 for j in range(13):
  yy=-13.3+j*.52;m.box(x,yy,.055,1.58,.25,.10,timber[0])
  for o in (-.53,.53):m.box(x+o,yy,.119,.20,.12,.035,iron)
 # Four small working cart wheels, solid rolling axles, iron-framed hopper.
 for cartY in (-11.05,-7.4):
  if cartY>-9 and s<0:continue
  for a in (-.65,.65):
   m.rod((x-.76,cartY+a,.31),(x+.76,cartY+a,.31),.075,iron,8)
   for b in (-.69,.69):
    m.rod((x+b-.065,cartY+a,.31),(x+b+.065,cartY+a,.31),.28,iron,12)
    m.rod((x+b-.08,cartY+a,.31),(x+b+.08,cartY+a,.31),.1,timber[1],8)
  m.box(x,cartY,.57,1.26,1.63,.24,iron)
  m.box(x,cartY,.73,1.23,1.55,.11,timber[2])
  bot=.58;top=.86;z0=.71;z1=1.23
  for a in (-1,1):
   v=[(x+a*bot,cartY-.78,z0),(x+a*bot,cartY+.78,z0),(x+a*top,cartY+.93,z1),(x+a*top,cartY-.93,z1)]
   m.add(v,[(0,1,2,3)],timber[1]);beam(m,v[3],v[2],.08,.10,iron)
   v=[(x-bot,cartY+a*.78,z0),(x+bot,cartY+a*.78,z0),(x+top,cartY+a*.93,z1),(x-top,cartY+a*.93,z1)]
   m.add(v,[(0,1,2,3)],timber[1]);beam(m,v[3],v[2],.08,.10,iron)
  for j in range(6):gem(m,x+rng.uniform(-.48,.48),cartY+rng.uniform(-.60,.60),.77,.12,.24+rng.random()*.22)
 for j in range(4):
  xx=s*(9.40+.72*(j%2));yy=-8.0+j*.73
  m.box(xx,yy,.33,.61,.65,.65,timber[1])
  for a in (-1,1):
   m.box(xx+a*.25,yy,.33,.10,.68,.70,timber[0])
m.finish("Flush paving, side rails, timber carts with crystal payload",c,.004)
# Studio only.
p=Mesh();p.box(0,0,-.29,220,220,.30,pave[2]);p.finish("Backdrop ground",studio)
# Studio-only dark recess at the continuation boundary, so the exterior
# model can be reviewed without pretending the future connected mine is built.
recess=Mesh()
recess.extrude([(6.15*cos(pi*j/24),10.2*sin(pi*j/24)) for j in range(25)],14.02,14.18,dark)
recess.box(0,13.83,-.13,12.30,.62,.24,dark)
recess.finish("Preview continuation backdrop (not a game asset)",studio)
mk=Mesh();mk.cylinder(0,-12.3,.0,.18,1.39,deep,12);mk.cylinder(0,-12.3,1.39,.17,.32,azure,12);mk.finish("1.71m scale mannequin",studio)
sun=bpy.data.lights.new("Warm mountain sun","SUN");sun.energy=2.6;sun.angle=.15;sun.color=(1,.92,.80);o=bpy.data.objects.new("Sun",sun);studio.objects.link(o);o.rotation_euler=(.61,-.6,-.30)
def area(n,loc,power,c,size,target=(0,0,6)):
 d=bpy.data.lights.new(n,"AREA");d.energy=power;d.color=c;d.shape="DISK";d.size=size;o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Cool fill",(28,-32,26),6400,(.65,.85,1),24);area("Rim",(-23,24,23),7800,(1,.83,.63),22)
# Very subdued cyan bounce tucked inside the cavern; preview only.
area("Crystal bounce",(1,-3,4.5),115,(.22,.58,1),3.5,(0,1,7))
world=bpy.data.worlds.new("Clear mountain air");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.35,.46,.60,1);world.node_tree.nodes["Background"].inputs[1].default_value=.48;sc.world=world
def camera(name,loc,target,scale):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;return o
front=camera("Mine hall perspective",(12,-85,17),(0,-1.8,7.2),45);elev=camera("Architectural front",(0,-85,8.4),(0,-1.0,8.4),43.5)
detail=camera("Walk to the cavern",(-6,-36,8.5),(0,-5,5.1),24)
sc.camera=front;sc.render.engine="CYCLES";sc.cycles.samples=36;sc.cycles.use_denoising=False;sc.render.resolution_x=1600;sc.render.resolution_y=940;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
# Evaluated mesh acceptance: both ends open and a continuous safe-width floor.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();vs=[];fs=[];stats={};bounds=[[1e9,-1e9] for _ in range(3)]
for c in game.children:
 count=0
 for ob in c.objects:
  eo=ob.evaluated_get(deps);me=eo.to_mesh();me.calc_loop_triangles();n0=len(vs);points=[ob.matrix_world@v.co for v in me.vertices];vs+=points
  fs.extend(tuple(n0+i for i in t.vertices) for t in me.loop_triangles)
  for v in points:
   for i in range(3):bounds[i][0]=min(bounds[i][0],v[i]);bounds[i][1]=max(bounds[i][1],v[i])
  count+=len(me.loop_triangles);eo.to_mesh_clear()
 stats[c.name]={"triangles":count,"objects":len(c.objects)}
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
def validate(bvh):
 through=floor=0
 for x in (-3,-2,-1,0,1,2,3):
  for z in (.22,.65,1.3,1.9,2.7,3.5,4.5):
   hit=bvh.ray_cast(Vector((x,-14,z)),Vector((0,1,0)),28)[0];assert hit is None,(x,z,hit);through+=1
  for y in (-13,-10,-7,-4,-1,2,5,8,11,13):
   hit=bvh.ray_cast(Vector((x,y,.22)),Vector((0,0,-1)),.5)[0];assert hit is not None and -.08<=hit.z<=.03,(x,y,hit);floor+=1
 return through,floor
rays,floor=validate(bvh)
assert len(stats)==8 and all(max(abs(v) for v in b)<=l for b,l in zip(bounds,[20,14,17])),bounds
report={"module_count":len(stats),"modules":stats,"triangles":sum(x["triangles"] for x in stats.values()),"bounds_blender_m":bounds,"clear_passage_rays":rays,"floor_support_rays":floor,"tested_passage_width_m":6.0,"tested_passage_height_m":4.5,"runtime_connected":False}
print("MINE_HALL_VERIFIED",json.dumps(report),flush=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for cam,name in [(elev,"Mine_Hall_Elevation.png"),(front,"Mine_Hall_Perspective.png"),(detail,"Mine_Hall_Entrance.png")]:
 sc.camera=cam;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
