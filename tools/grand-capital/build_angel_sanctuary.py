"""Original monumental Angel Sanctuary for the Grand Capital. White stone,
blue slate, sculpted wing statue, real approach/stair/vestibule geometry.
The source reference is not embedded. Blender x=east, y=north, z=height.
blender -b -t 6 --python-exit-code 1 --python ... -- output.blend previewdir
"""
import bpy,sys,pathlib,math,json,hashlib,random
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:sys.argv.index("--")+3])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Angel Sanctuary | Grand Capital crown"
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
rng=random.Random(9026)
def group(name,parent=None,asset=False):
 c=bpy.data.collections.new(name);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · Angel sanctuary architecture");studio=group("PREVIEW ONLY")
def mod(name):return group(name,game,True)
pave=[material("Paving stone "+str(i),h,.73,noise=.115) for i,h in enumerate(["cdd1cf","dfe0d7","bec8ca","d4d9d7"])]
relief=material("Statue warm ivory","eae5d5",.6,noise=.062)
reliefShade=material("Statue cool limestone","c4cdd0",.65,noise=.06)
reliefLight=material("Statue alabaster","f3efe1",.52,noise=.07)
glass=[material("Cathedral azure glass "+str(i),h,.32,.13,noise=.07) for i,h in enumerate(["345b80","41739c","4e8cb5","2c4b70","6297b5"])]
wood=material("Bronze blue oak doors","4d5b62",.66,noise=.14)
# General polygonal lofts, cathedral tracery and stone details.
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

# -------- Podium, broad sculpted ten-step southern approach --------
c=mod("Foundation, broad approach and marble court")
m=Mesh()
# True separate stair flights outside the rectangular foundation; broad
# central risers move from -16.80 to -11.30; each tread remains unobstructed.
for i in range(10):
 z=(i+1)*.20;y=-16.80+i*.55+.275;w=25.7-i*.72
 m.box(0,y,(z-.028)/2,w,.55,z-.028,pave[i%4])
 m.box(0,y,z-.014,w+.035,.56,.028,marble)
 # Slightly curved outer stone cheeks, outside passage.
 for s in (-1,1):
  x=s*(w/2+.21);m.box(x,y,z*.5+.045,.34,.55,z+.09,stone[1]);m.box(x,y,z+.095,.42,.56,.12,stone[2])
# Main platform has a clean southern edge and no underlapping disk.
m.box(0,2.0,.88,72,26.60,1.76,stone[1])
m.box(0,2.0,1.88,72.55,26.60,.24,stone[0])
# Front podium left and right shallow terraces and stepped stone margins.
for s in (-1,1):
 for i in range(4):
  w=21.5-i*.32;x=s*24.2;y=-12.05-i*.31;h=1.65-i*.34
  m.box(x,y,(h-.03)*.5,w,.32,h-.03,pave[i%4])
  m.box(x,y,h-.015,w+.08,.34,.03,marble)
# Real coping along the podium's upper rim. Keep the center approach clear.
m.box(0,15.22,2.03,72.2,.15,.13,marble)
for side in(-1,1):
 m.box(side*36.0,1.99,2.03,.14,26.53,.13,marble)
 m.box(side*24.35,-11.22,2.03,23.25,.13,.13,marble)
m.finish("Actual stone podium and ten independently modeled treads",c)
# Separate thin paving tile overlays; base below is continuous walkable stone.
m=Mesh()
for j in range(21):
 y=-10.72+j*1.18
 for i in range(54):
  x=-35.13+i*1.31+(j%2)*.26
  if abs(x)>35.5:continue
  m.add([(x-.6425,y-.5785,2.042),(x+.6425,y-.5785,2.042),(x+.6425,y+.5785,2.042),(x-.6425,y+.5785,2.042)],[(0,1,2,3)],pave[(i+j*3)%4])
# Blue and gold floor inlay in front of central arch, true inset shapes.
for s in(-1,1):
 m.box(s*5.1,-8.35,2.052,.14,5.55,.025,azure)
 m.box(s*5.28,-8.35,2.053,.067,5.55,.027,gold)
m.finish("Court paving overlay and inlays",c)

# -------- Colonnades and side wing walls --------
for side in(-1,1):
 c=mod("West ivory colonnade" if side<0 else "East ivory colonnade")
 # Construct east in local coordinates, mirror via yaw only using separate
 # meshes; material and stone detail direction remains consistent.
 m=Mesh()
 # Solid wing footprint starts beyond the main central interior.
 xa,xb=sorted([side*10.0,side*33.2])
 xc=(xa+xb)*.5;w=xb-xa
 m.box(xc,1.1,10.2,w,20.2,16.4,stone[1])
 # Facing masonry front: broad vertical panels, window tracery and columns.
 stone_course(m,xa+.13,xb-.13,-9.12,2.10,17.28,course=.63,width=1.45)
 bays=8
 for i in range(bays):
  x=xa+(i+.5)*w/bays
  lancet(m,x,-9.24,4.25,1.68,10.10,True)
  m.box(x,-9.32,3.61,1.80,.25,.52,marble)
 for i in range(bays+1):
  x=xa+i*w/bays
  column(m,x,-10.0,2.1,14.65,.43)
  # slender gilded vertical accent on rear pilaster
  m.box(x,-9.25,9.20,.18,.22,13.1,marble)
 trim(m,xa,xb,-10.02,16.94)
 m.box(xc,-9.45,17.76,w+.54,1.25,.78,marble)
 m.box(xc,-9.58,18.25,w+.78,1.53,.22,gold)
 # Rear equally articulated windows, with real geometry not front-only card.
 # back coordinates rotate 180; x range reflected -> invert desired wing.
 # A simple external face has rear-window sections from transformed source.
 rear=Mesh()
 # build symmetric position around xc then rotate local to rear
 for j in range(6):lancet(rear,(j-2.5)*w/6,-.06,4.6,1.81,9.1,False)
 m.transformed(rear,xc,11.34,0,180)
 # outer end return face with buttress columns and stained glass.
 end=Mesh()
 for j in range(5):
  lancet(end,-8.2+j*4.08,-.03,4.4,1.78,9.1,False)
  column(end,-10.1+j*4,.02,2.10,14.9,.37)
 trim(end,-10.10,10.1,-.10,17.0)
 m.transformed(end,side*33.25,1.10,0,90*side)
 m.finish("Stone wall, true fluted columns and layered lancet glazing",c,.012)

# -------- Central sanctuary chamber and rear hall --------
c=mod("Central chamber, rear apsidal wall and interior")
m=Mesh()
# True chamber volume; no invisible central solid box.
for s in(-1,1):
 m.box(s*9.58,1.0,12.45,1.18,21.6,20.8,stone[1])
 # Exterior tall buttress stack meets broad side roofs.
 for y in (-3.8,4.2,9.25):
  m.box(s*9.50,y,14.6,1.82,1.24,17.6,stone[0])
m.box(0,10.9,12.5,18.6,1.15,20.9,stone[1])
# A carved open-volume altar wall; viewed through central opening but not
# a fake fully navigable church. Leave front vestibule through y=2 clear.
for x in(-6.85,-3.45,0,3.45,6.85):
 lancet(m,x,10.20,4.15,2.2,13.15,True)
for s in(-1,1):
 for j in range(4):
  y=-5.4+j*4.75;x=s*8.55
  column(m,x,y,2.1,18.8,.52)
  # roof-side wall inside, thin gold panel band
  m.box(x+s*.54,y,18.9,.20,3.25,.20,gold)
# Secondary raised sanctuary altar at the rear; actual path deliberately stops
# before the altar but is open through vestibule from y=-11 to y=1.5.
m.box(0,7.8,2.35,7.5,3.0,.60,marble)
m.box(0,8.75,3.15,4.6,1.25,1.50,stone[0])
m.box(0,8.66,3.97,5.05,1.50,.22,gold)
m.ring(0,9.95,10.2,2.20,2.36,.22,gold,46)
for k in range(12):
 a=2*pi*k/12;m.rod((0,9.83,10.2),(2.18*cos(a),9.83,10.2+2.18*sin(a)),.06,bright,7)
m.finish("Hollow central hall and carved rear altar",c,.012)

# -------- Front crown portico with real main arch --------
c=mod("Front triple pointed portico and sculpted pediment")
m=Mesh()
# Center primary arch: jambs and voussoirs, clear symmetrical entrance.
# Front wall leaves the real 6.30m wide path free.
for s in(-1,1):
 # Columns stand outside the main opening.
 for x,r in [(s*4.12,.70),(s*10.0,.70)]:column(m,x,-11.30,2.10,17.3,r)
 # Real continuous stone backing on each lateral bay. The central
 # 6.26m opening remains entirely open; close only the smaller doors.
 m.box(s*7.04,-9.12,10.74,5.85,.53,17.34,stone[0])
 # masonry piers behind column and side openings
 m.box(s*3.95,-9.60,8.45,1.58,1.22,12.7,stone[1])
 m.box(s*9.60,-9.60,8.45,1.18,1.22,12.7,stone[1])
 # smaller recessed doorway arches support a true Gothic façade, actual
 # blue oak doors close these lateral bays; no gameplay opening claimed.
 x=s*6.78;sp=11.35;a=1.78
 m.box(x,-9.55,6.68,3.48,.45,9.16,wood)
 band(m,x,-10.02,sp,a,a+.44,.58,stone,20,.012)
 band(m,x,-10.35,sp,a+.04,a+.14,.15,gold,20)
 for ydir in (-1,1):
  m.box(x+ydir*(a+.20),-10.05,(2.10+sp)/2,.37,.74,sp-2.10,marble)
 m.box(x,-10.22,6.4,.16,.28,8.7,gold)
 # Actual recessed leaf panel frames and antique gold crossbars.
 for leaf in (-1,1):
  lx=x+leaf*.83
  for z in (3.48,6.25,9.10):
   m.box(lx,-9.835,z,1.24,.13,2.18,deep)
   for side2 in (-1,1):
    m.box(lx+side2*.61,-9.93,z,.055,.06,2.18,gold)
    m.box(lx,-9.93,z+side2*1.08,1.26,.06,.055,gold)
   m.ring(lx,-9.98,z,.19,.27,.06,bright,16)
  for z in (5.0,8.0):m.box(lx+leaf*.50,-10.0,z,.24,.15,.18,gold)
  m.torus(lx-leaf*.38,-10.08,5.33,.16,.035,gold,16,6)
 lancet(m,x,-9.94,11.5,2.3,5.4,True)
 # Fill spandrel beside each side arch with masonry panels well outside
 # central aperture.
 m.box(s*7.0,-9.52,16.98,5.72,1.18,3.10,stone[0])
# Open central arch. Its voussoirs join separate side piers and pediment.
sp=10.75
for s in(-1,1):
 m.box(s*3.37,-10.17,(2.10+sp)/2,.53,1.08,sp-2.10,marble)
 m.box(s*3.12,-10.75,(2.10+sp)/2,.085,.17,sp-2.10,gold)
band(m,0,-10.20,sp,3.13,3.78,1.25,stone,26,.009)
band(m,0,-10.88,sp,3.20,3.32,.13,gold,26)
band(m,0,-10.78,sp,3.52,3.72,.22,marble,26)
# Close spandrel above opening using segments directly outside arch curve.
for s in(-1,1):
 inner=arch_profile(3.75,sp,0,24)
 for idx in range(len(inner)-1):
  a,b=inner[idx],inner[idx+1];xa,za=a;xb,zb=b
  m.extrude([(s*xa,za),(s*xb,zb),(s*xb,19.35),(s*xa,19.35)],-9.74,-9.03,stone[(idx//3)%5])
# Crown cornices and tall triangular pediment with crystalline inset.
trim(m,-11.3,11.3,-11.21,19.65)
m.box(0,-10.21,20.27,23.1,2.35,.77,marble)
m.box(0,-10.46,20.76,23.7,2.30,.22,gold)
m.extrude([(-11.45,20.8),(11.45,20.8),(0,28.65)],-11.42,-8.80,stone[0])
# True three nested relief bands trace the triangular pediment roof.
for s in(-1,1):
 for z,dx,depth,mat in [(21.03,11.65,.24,marble),(21.48,10.72,.14,gold),(21.83,10.0,.12,stone[2])]:
  m.extrude([(s*dx,z),(0,28.71-(z-21.03)*.16),(0,28.41-(z-21.03)*.16),(s*dx,z-.27)],-11.78-depth,-11.55,mat)
# Angel wings crest, sun disc and engraved laurel within pediment.
m.ring(0,-11.61,24.00,1.75,2.05,.28,marble,48)
m.ring(0,-11.79,24,1.67,1.76,.10,bright,48)
m.extrude([(1.6*cos(2*pi*j/48),24+1.6*sin(2*pi*j/48)) for j in range(48)],-11.69,-11.58,azure)
for s in(-1,1):
 for i in range(8):
  a=(i-3.4)*.22
  q=Vector((s*(.36+i*.18),-11.83,23.82+i*.18))
  r=Vector((s*(.80+i*.15),-11.85,23.68+i*.21))
  m.rod(q,r,.075,gold,6)
m.extrude([(-.25,23.2),(0,24.85),(.25,23.2),(0,23.42)],-11.90,-11.80,bright)
# Pediment corner spires and carved roof support.
for s in(-1,1):spindle(m,s*10.10,-9.4,21.0,4.0,.22,gold)
m.finish("Triumphal triple portico, genuine central opening and heraldic pediment",c,.012)

# -------- Roof architecture: actual slate tiles, not planar textures --------
def roof(m,tiles,x0,x1,y0,y1,eave,ridge,span=None):
 cy=(y0+y1)/2
 # Real closed long roof prism: four rectangular sloped faces and gables.
 m.extrude([],0,0,slate[0]) if False else None
 vs=[(x,y,z) for x in (x0,x1) for y,z in [(y0,eave),(cy,ridge),(y1,eave),(y1,eave-.32),(cy,ridge-.32),(y0,eave-.32)]]
 m.add(vs,[(0,1,2,3,4,5),(11,10,9,8,7,6),(0,6,7,1),(1,7,8,2),(2,8,9,3),(3,9,10,4),(4,10,11,5),(5,11,6,0)],slate[0])
 # Solid gable walls sit under the roof instead of exposing floating
 # black openings on either end. The thin roof is not treated as a wall.
 for x in (x0+.035,x1-.035):
  g=[(x,y0+.06,eave-.04),(x,cy,ridge-.34),(x,y1-.06,eave-.04)]
  m.add(g,[(0,1,2) if x<x1-.1 else (2,1,0)],stone[0])
 # Coarse retained stone-slate bands are deliberate far geometry. Near tiles
 # sit above them. They preserve both silhouette and material at distance.
 run=(y1-y0)/2;rise=ridge-eave;rows=math.ceil(run/.66);cols=math.ceil((x1-x0)/.86);tilew=(x1-x0)/cols
 for side in(-1,1):
  # Even far away, long alternating horizontal stripes made the roof
  # feel like a smooth painted plate. Use broad staggered slate clusters
  # with restrained blues, not costly fine raised shingles.
  coarse_rows=8;coarse_cols=max(4,math.ceil((x1-x0)/2.7));cw=(x1-x0)/coarse_cols
  for row in range(coarse_rows):
   a=row/coarse_rows;b=(row+1)/coarse_rows;yA=cy+side*run*(1-a);yB=cy+side*run*(1-b)
   zA=eave+rise*a+.007;zB=eave+rise*b+.007
   for j in range(-1,coarse_cols+1):
    x=max(x0,x0+(j+.5*(row%2))*cw);xx=min(x1,x0+(j+1+.5*(row%2))*cw)
    if xx-x<.02:continue
    m.add([(x,yA,zA),(xx,yA,zA),(xx,yB,zB),(x,yB,zB)],[(0,1,2,3) if side<0 else (3,2,1,0)],slate[(1,2,3,1)[(row*3+j*5)%4]])
  for row in range(rows):
   a=row/rows;b=(row+1)/rows;yA=cy+side*run*(1-a);yB=cy+side*run*(1-b);zA=eave+rise*a+.035;zB=eave+rise*b+.035
   for j in range(-1,cols+1):
    x=x0+(j+(.5 if row%2 else 0))*tilew;xx=max(x0,x+.016);yy=min(x1,x+tilew-.016)
    if yy-xx<.055:continue
    # individually offset top surfaces with real edges, no large UV plate.
    thick=.040;v=[(xx,yA,zA),(yy,yA,zA),(yy,yB,zB),(xx,yB,zB),(xx,yA,zA-thick),(yy,yA,zA-thick)]
    faces=[(0,1,2,3),(0,4,5,1)]
    if side>0:faces=[tuple(reversed(f)) for f in faces]
    tiles.add(v,faces,slate[(row+j*3)%5])
 # Raised ridge and gutter beams, end face tracery.
 m.box((x0+x1)/2,cy,ridge+.11,x1-x0+.16,.37,.26,marble)
 m.box((x0+x1)/2,cy,ridge+.29,x1-x0+.16,.17,.14,gold)
 for side in(-1,1):
  y=cy+side*run
  m.box((x0+x1)/2,y,eave-.12,x1-x0+.20,.52,.43,marble)
  m.box((x0+x1)/2,y+side*.28,eave+.05,x1-x0+.28,.13,.12,gold)
 for x in (x0,x1):
  for y in (y0,y1):
   m.rod((x,y,eave+.08),(x,cy,ridge+.16),.14,marble,8)
   m.rod((x,y,eave+.24),(x,cy,ridge+.32),.055,gold,6)
def roof_pier(m,x,y,z,h=8.5):
 m.box(x,y,z+.30,.92,.92,.60,stone[0]);m.box(x,y,z+1.30,.74,.74,1.4,marble)
 m.lathe(x,y,[(z+1.8,.52),(z+2.05,.58),(z+2.26,.39),(z+3.05,.35),(z+3.14,.42),(z+h,.018)],stone[2],12,pi/4)
 m.lathe(x,y,[(z+3.02,.44),(z+3.19,.44),(z+3.28,.25)],gold,12)
 m.cylinder(x,y,z+h-.13,.08,.20,bright,10)
c=mod("High central blue slate roof")
m=Mesh();tiles=Mesh();roof(m,tiles,-19.85,19.85,-8.64,12.05,23.45,30.55)
# Real clerestory wall below high roof is continuous and carved front/back.
m.box(0,-8.47,20.87,39.1,.80,5.16,stone[0])
m.box(0,11.84,20.87,39.1,.80,5.16,stone[0])
for side in(-1,1):
 m.box(side*19.47,1.65,20.87,.62,20.12,5.16,stone[1])
for x in [-17.8,-15.4,-13,-10.6,10.6,13,15.4,17.8]:
 lancet(m,x,-8.90,20.68,1.23,2.38,False)
trim(m,-19.65,19.65,-8.95,23.05)
for x in(-19.0,19.0):
 for y in(-8.5,11.9):roof_pier(m,x,y,23.35,10.35)
# Central statue plinth on a reinforced architectural pedestal that
# intersects the ridge on both sides (actual mesh, not a floating statue).
m.box(0,1.05,28.48,5.16,4.95,4.45,stone[1])
m.box(0,1.05,29.88,5.54,5.28,.52,marble)
m.box(0,1.05,30.14,5.72,5.40,.16,gold)
m.lathe(0,1.05,[(29.70,3.52),(30.28,3.52),(30.44,3.12),(31.03,3.12),(31.14,2.86)],marble,32)
m.lathe(0,1.05,[(30.30,3.57),(30.51,3.57),(30.62,3.30)],gold,32)
m.finish("High ridge, clerestory and four carved pinacles",c);tiles.finish("Dense slate tile overlay",c)
for s in(-1,1):
 c=mod("West stepped blue slate roof" if s<0 else "East stepped blue slate roof")
 m=Mesh();tiles=Mesh();x0,x1=sorted([s*19.6,s*34.0]);roof(m,tiles,x0,x1,-9.06,11.70,18.40,24.0)
 for y in(-8.8,11.4):roof_pier(m,s*33.55,y,18.58,8.3)
 m.finish("Lower slate wing, cornice and outer pinacles",c);tiles.finish("Dense slate tile overlay",c)
# Center front cross-gable roof, actual true planes & trim, oriented
# perpendicular to the main ridge; doesn't hide the pediment or statue.
c=mod("Cross gable and front heraldic crest")
m=Mesh();temp=Mesh();tiletemp=Mesh();tiles=Mesh();roof(temp,tiletemp,-11.77,3.25,-11.10,11.10,20.72,28.80);m.transformed(temp,0,0,0,90);tiles.transformed(tiletemp,0,0,0,90)
# The cross gable axis runs along y, front roof edge just behind façade.
for s in(-1,1):
 m.rod((s*11.38,-11.70,20.92),(0,-11.70,28.93),.24,marble,10)
 m.rod((s*11.26,-11.99,21.12),(0,-11.99,29.08),.082,gold,8)
m.finish("Front cross gable and gold crest",c);tiles.finish("Dense slate tile overlay",c)

# -------- Monumental sculpted angel: genuine volumetric ivory statue --------
c=mod("Angel statue, carved face, robes and hands")
# The angel is anchored at z31.08, head z54, wings rise to z62. Artist
# model uses continuous elliptical cross-sections and individual cloth folds.
m=Mesh()
# flow of main robe, with an asymmetrical stance and deeply carved folds
rows=[(-.05,1.0,31.1,2.62,1.55),(-.23,1.00,31.7,2.92,1.53),(-.35,1.01,33.0,2.38,1.45),(-.51,1.08,35.0,2.08,1.20),(-.50,1.06,37.0,2.00,1.12),(-.29,1.0,39.05,2.15,1.13),(-.08,.94,41.25,1.90,1.05),(.15,.92,43.15,1.57,.94),(.10,.95,44.2,1.34,.84)]
shape(m,rows,relief,64,.115,.2)
# Bodice and armour-like fitted shoulder silhouette, with organic profile.
shape(m,[(.10,.95,43.50,1.42,.86),(.09,.92,44.3,1.34,.80),(0,.86,45.25,1.45,.88),(0,.78,46.2,1.80,1.02),(0,.84,47.08,2.0,1.03),(0,.95,47.65,1.94,.80),(0,1.0,48.2,1.21,.70),(0,1.02,48.56,.63,.58)],reliefLight,56,.035)
smooth(m.finish("Continuous carved upper robe and torso",c))
# Sculptural folds drape from waist into separate outer mantle lobes. Each
# is a thick smoothly curved ribbon with changing depth; not detached strips.
for s in(-1,1):
 m=Mesh()
 shape(m,[(s*.55,1.37,31.82,.28,.15),(s*1.05,1.37,32.25,.89,.42),(s*1.96,1.47,33.00,1.16,.59),(s*2.34,1.48,35.8,.94,.53),(s*2.07,1.43,38.25,.77,.52),(s*1.62,1.42,40.65,.65,.47),(s*1.24,1.33,43.35,.48,.34),(s*.93,1.22,44.65,.42,.27)],reliefShade,36,.10,s)
 # swept-out cloak behind the arm, slightly windswept, not a cylinder
 shape(m,[(s*3.0,1.88,34.85,.09,.09),(s*3.25,1.68,35.42,.64,.31),(s*3.65,1.70,37.0,.89,.40),(s*3.8,1.52,39.0,.92,.47),(s*2.8,1.43,42.9,1.00,.49),(s*2.40,1.24,45.55,.81,.51),(s*1.65,1.05,47.72,.67,.45)],relief,40,.08,s*1.1)
 smooth(m.finish(("Left" if s<0 else "Right")+" carved mantle panels",c))
# Carved diagonal folds on front robe and breast with tube relief.
m=Mesh()
for s in(-1,1):
 for n in range(4):
  pts=[(s*(1.25+n*.15),.04,44.05+n*.13),(s*(.97+n*.12),-.10,43.8+n*.12),(.12+s*.13*(n+1),-.22,43.0+n*.18),(s*(.2+n*.11),-.12,42.55+n*.14)]
  tube(m,pts,[.085,.115,.095,.035],reliefLight,8)
# girdle central clasp and neckline gilded carving.
m.ring(0,-.10,43.35,.39,.58,.14,gold,24)
m.extrude([(-.26,43.35),(0,43.73),(.26,43.35),(0,42.98)],-.22,-.08,reliefLight)
for s in(-1,1):
 tube(m,[(s*1.22,.12,48.03),(s*.85,.01,47.69),(s*.35,-.04,47.30),(0,-.12,47.18)],[.085,.095,.10,.065],gold,8)
smooth(m.finish("Raised neckline and sculpted waist clasp",c))
# Upright neck and expressive but restrained custom face. Horizontal rings
# vary from chin to brow/temples and crown; a front-weighted nose surface
# is incorporated rather than a separate oversized sphere.
head=Mesh()
shape(head,[(0,1.05,48.05,.58,.50),(0,1.03,48.8,.54,.48),(0,1.03,49.6,.54,.49)],reliefLight,32)
levels=[(49.33,.43,.48,.72),(49.55,.58,.56,.77),(49.82,.74,.62,.82),(50.12,.82,.71,.84),(50.45,.92,.78,.88),(50.82,.99,.84,.91),(51.2,1.01,.86,.93),(51.58,1.02,.86,.95),(51.92,.98,.82,.98),(52.20,.88,.75,1.03),(52.55,.72,.65,1.06),(52.84,.48,.46,1.10),(53.03,.16,.22,1.12)]
n=64;vs=[]
for z,rx,ry,cy in levels:
 for j in range(n):
  a=2*pi*j/n;xx=rx*cos(a);yy=cy+ry*sin(a)
  if sin(a)<0:
   nose=math.exp(-((xx/.19)**2))*(.20*math.exp(-((z-50.83)/.37)**2)+.14*math.exp(-((z-51.27)/.50)**2))
   # cheek plane, lip fullness, recessed eye sockets
   cheek=.09*math.exp(-((abs(xx)-.55)/.27)**2)*math.exp(-((z-50.62)/.40)**2)
   eye=.06*math.exp(-((abs(xx)-.43)/.23)**2)*math.exp(-((z-51.45)/.19)**2)
   lip=.065*math.exp(-((xx/.34)**2))*math.exp(-((z-50.10)/.14)**2)
   yy+=eye-nose-cheek-lip
  vs.append((xx,yy,z))
faces=[tuple(range(n-1,-1,-1)),tuple((len(levels)-1)*n+k for k in range(n))]
for i in range(len(levels)-1):
 for k in range(n):a=i*n+k;b=i*n+(k+1)%n;faces.append((a,b,b+n,a+n))
head.add(vs,faces,reliefLight)
smooth(head.finish("Facial planes: modeled cheeks, forehead, chin and nose",c))
# Subtle sculpted facial relief, placed physically in front of the
# evaluated face surface rather than intersecting it. Eyes are closed in
# meditation, with carved socket planes and a restrained nose/mouth.
m=Mesh()
shape(m,[(0,-.042,50.45,.145,.092),(0,-.126,50.60,.205,.135),(0,-.092,50.78,.143,.137),(0,.018,51.05,.112,.134),(0,.071,51.40,.11,.097),(0,.088,51.68,.07,.052)],reliefLight,24)
for side in(-1,1):
 # tiny nose wings smooth into cheek planes
 shape(m,[(side*.105,.016,50.48,.07,.07),(side*.13,-.043,50.56,.115,.09),(side*.12,.008,50.66,.07,.08)],relief,16)
 # Curved eyelid ridges gently meet sculpted brow; no painted pupils.
 pts=[(side*.15,.041,51.40),(side*.28,.025,51.455),(side*.45,.048,51.461),(side*.62,.154,51.41)]
 tube(m,pts,[.022,.034,.029,.012],reliefShade,8)
 tube(m,[(side*.16,.055,51.61),(side*.31,.020,51.68),(side*.48,.082,51.67),(side*.65,.18,51.61)],[.022,.036,.033,.012],relief,8)
# Thin lips emerge just in front of the skin surface, not isolated lines.
tube(m,[(-.23,.082,50.115),(-.105,.037,50.152),(0,.022,50.13),(.105,.037,50.152),(.23,.082,50.115)],[.014,.031,.028,.031,.014],relief,10)
tube(m,[(-.22,.085,50.095),(0,.031,50.064),(.22,.085,50.095)],[.012,.032,.012],reliefLight,10)
tube(m,[(-.22,.077,50.105),(0,.014,50.102),(.22,.077,50.105)],[.009,.012,.009],reliefShade,6)
smooth(m.finish("Modeled nasal structure, quiet eyelids and facial relief",c))
# Hair volumes flow outward above carved shoulder and down back, no mesh
# image texture. Crown is a hair cap plus persistent tapered carved locks.
hair=Mesh()
shape(hair,[(0,1.35,49.1,.97,.63),(0,1.47,50.16,1.09,.76),(0,1.45,51.8,1.11,.79),(0,1.22,52.65,.94,.68),(0,1.13,53.21,.52,.43),(0,1.12,53.42,.09,.12)],relief,48,.035)
for s in(-1,1):
 for k in range(9):
  p=k/8
  # Preserve open face by sweeping from crown around the temples.
  pts=[(s*(.13+p*.58),1.03+p*.12,53.23-p*.34),(s*(.63+p*.41),.62+p*.35,52.45-p*.18),(s*(.92+p*.28),.64+p*.36,51.59-p*.24),(s*(1.03+p*.31),.80+p*.41,50.58-p*.20),(s*(1.30+p*.42),1.13+p*.36,49.5-p*.45),(s*(1.53+p*.45),1.48+p*.30,48.45+p*.37)]
  tube(hair,pts,[.11,.17,.18,.18,.15,.035],reliefLight if k%3==0 else relief,8)
smooth(hair.finish("Individually flowing sculpted hair locks",c))
# Arm sculpting: each sleeve and exposed forearm as continuous tapered
# forms, palms and separate shaped fingers. Both hands reach forward/down.
for s in(-1,1):
 m=Mesh()
 pts=[(s*1.64,1.04,47.93),(s*2.38,1.00,46.87),(s*2.83,.84,45.67),(s*3.22,.53,44.67)]
 tube(m,pts,[.70,.69,.54,.45],relief,20)
 for k in range(6):
  t=k/5
  tube(m,[(s*(1.88+t*.50),.56,47.36-t*.27),(s*(2.60+t*.31),.45,46.41-t*.36),(s*(3.00+t*.20),.21,45.14-t*.25)],[.05,.10,.04],reliefLight,8)
 tube(m,[(s*3.20,.53,44.72),(s*3.66,.13,43.75),(s*4.18,-.34,42.92),(s*4.46,-.56,42.50)],[.41,.40,.32,.25],reliefLight,20)
 shape(m,[(s*4.60,-.64,41.75,.26,.16),(s*4.44,-.60,42.11,.36,.20),(s*4.43,-.56,42.56,.27,.21)],reliefLight,24)
 for k in range(4):
  # slightly spread fingers share a palm; no floating detached strokes.
  delta=(k-1.5)*.14
  tube(m,[(s*(4.62+delta),-.66,42.03),(s*(4.83+delta*.98),-.77,41.64),(s*(4.89+delta*.97),-.75,41.45+.11*abs(k-1.5))],[.092,.075,.030],reliefLight,8)
 tube(m,[(s*4.30,-.68,42.26),(s*4.18,-.74,41.95),(s*4.32,-.80,41.80)],[.10,.08,.035],reliefLight,8)
 # carved bracer
 tube(m,[(s*3.52,.18,44.02),(s*3.68,.10,43.73)],[.44,.40],gold,20)
 smooth(m.finish(("Left" if s<0 else "Right")+" outward-reaching arm and hand",c))
# Small aureole behind the head; depth leaves actual face free.
m=Mesh();m.torus(0,1.90,51.4,2.20,.095,gold,64,10)
for k in range(12):
 a=2*pi*k/12
 m.rod((2.06*cos(a),1.9,51.4+2.06*sin(a)),(2.36*cos(a),1.9,51.4+2.36*sin(a)),.045,bright,6)
m.finish("Thin bronze saintly aureole",c)

# -------- Swept real feather wings, paired but independently editable --------
def feather(m,start,control,end,width,depth,mat,n=14,seg=10):
 start,control,end=Vector(start),Vector(control),Vector(end);v=[]
 for i in range(n+1):
  t=i/n;p=(1-t)**2*start+2*(1-t)*t*control+t*t*end
  dr=(2*(1-t)*(control-start)+2*t*(end-control)).normalized()
  across=Vector((dr.z,0,-dr.x)).normalized();back=dr.cross(across).normalized()
  if back.y<0:back=-back
  # a curved pointed feather, wide through its upper middle then tapered;
  # central ridged cross section and near edge taper.
  envelope=max(.035,sin(pi*(.07+.91*t))**.72)*(1-.28*t)
  for j in range(seg):
   a=2*pi*j/seg;xx=cos(a)*width*envelope;yy=sin(a)*depth*envelope*(.64+.36*abs(sin(a)))
   v.append(p+across*xx+back*yy)
 faces=[tuple(range(seg-1,-1,-1)),tuple(n*seg+j for j in range(seg))]
 for i in range(n):
  for j in range(seg):a=i*seg+j;b=i*seg+(j+1)%seg;faces.append((a,b,b+seg,a+seg))
 m.add(v,faces,mat)
for s in(-1,1):
 c=mod("West sculpted angel feather wing" if s<0 else "East sculpted angel feather wing")
 # Actual wing core curves away from shoulder and sweeps up; primaries
 # are deliberately asymmetrically fanned, layered, and separated.
 m=Mesh()
 shape(m,[(s*2.63,2.16,45.5,.65,.44),(s*3.20,2.55,47.4,1.10,.64),(s*4.23,2.60,50.3,1.41,.77),(s*5.58,2.95,52.8,1.40,.57),(s*7.15,3.34,54.6,1.22,.44),(s*8.30,3.64,55.8,.48,.27)],reliefShade,32,.08)
 smooth(m.finish("Wing swept sculptural shoulder core",c))
 # Primary feather tips trace the recognizable ascending outer silhouette.
 primary=Mesh();quills=Mesh()
 tips=[(14.1,62.85),(14.8,60.72),(14.65,58.47),(14.18,56.22),(13.59,54.08),(12.86,52.11),(12.08,50.15),(11.13,48.22),(10.05,46.65),(8.87,45.12),(7.58,44.01),(6.24,43.39)]
 for j,(tx,tz) in enumerate(tips):
  t=j/(len(tips)-1);sx=7.12-4.82*t;sz=54.92-6.84*t
  start=(s*sx,3.35-.58*t,sz)
  control=(s*((sx+tx)*.5+1.00),3.40+.35*t,(sz+tz)*.5-.84)
  end=(s*tx,3.23+.48*t,tz)
  feather(primary,start,control,end,1.22-.35*t,.30-.09*t,reliefLight if j%3==0 else relief,15,12)
  # Fine embossed ivory shafts follow the exact same curved centerline;
  # near-only, low relief rather than drawn feather strokes.
  a,b,d=Vector(start),Vector(control),Vector(end);points=[]
  for k in range(10):
   u=.24+.65*k/9;q=(1-u)**2*a+2*(1-u)*u*b+u*u*d
   env=max(.035,sin(pi*(.07+.91*u))**.72)*(1-.28*u)
   q.y-= (.30-.09*t)*env+.028;points.append(q)
  tube(quills,points,[.020+.027*sin(pi*k/9) for k in range(10)],reliefShade,6)
 smooth(primary.finish("Twelve thick individual primary flight feathers",c))
 smooth(quills.finish("Fine feather surface quills",c))
 # Secondary row overlaps the long feathers at front, preserving relief.
 m=Mesh()
 for j in range(12):
  t=j/11;sx=6.54-3.88*t;sz=54.38-5.88*t
  tx=10.30-4.60*t;tz=58.28-13.13*t
  feather(m,(s*sx,2.74-.38*t,sz),(s*((sx+tx)/2+.52),2.57,(sz+tz)/2-.5),(s*tx,2.66,tz),.87-.17*t,.24,reliefLight,12,10)
 # Smaller coverts and layered scalloped shoulder feathers.
 for row in range(3):
  for j in range(11-row*2):
   t=j/max(1,10-row*2);sx=4.8-row*.66-2.5*t;sz=52.78-row*.83-4.12*t
   feather(m,(s*sx,2.26-row*.22,sz),(s*(sx+1.31),2.03-row*.20,sz-.20),(s*(sx+2.42-row*.37),2.11-row*.20,sz-1.51-row*.14),.53-row*.07,.15,relief if row==0 else reliefLight,9,8)
 smooth(m.finish("Layered overlapping secondary and covert feathers",c))

# -------- Studio lighting and camera (excluded from game export) --------
g=Mesh();g.box(0,0,-.20,260,260,.20,pave[2]);g.finish("Preview floor",studio)
sun=bpy.data.lights.new("Soft upper-city sunshine","SUN");sun.energy=2.55;sun.angle=.22;sun.color=(1,.92,.81)
o=bpy.data.objects.new("Main sun",sun);studio.objects.link(o);o.rotation_euler=(.53,-.55,-.31)
def area(name,loc,power,color,size,target):
 d=bpy.data.lights.new(name,"AREA");d.energy=power;d.color=color;d.shape="DISK";d.size=size;o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Reflected cold sky",(45,-55,49),16500,(.64,.79,1),40,(0,0,28))
area("Carving rim",(-30,45,60),19000,(1,.84,.62),37,(0,0,40))
area("Studio bounce inside actual sanctuary",(0,-4,12),2500,(1,.86,.68),7,(0,8,4))
world=bpy.data.worlds.new("High-city daylight");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.55,.65,.80,1);world.node_tree.nodes["Background"].inputs[1].default_value=.53;sc.world=world
def cam(name,eye,target,scale):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=eye;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;d.clip_end=400;return o
hero=cam("Monumental temple perspective",(45,-128,42),(0,0,29),91)
front=cam("Reference-facing temple elevation",(0,-150,31),(0,0,31),83)
statuecam=cam("Angel sculpture front detail",(13,-70,54),(0,1,46.9),37)
entry=cam("Real central entrance and stairs",(14,-45,11),(0,-5,11),36)
sc.camera=hero;sc.render.engine="CYCLES";sc.cycles.samples=36;sc.cycles.use_denoising=False;sc.render.resolution_x=1680;sc.render.resolution_y=1530;sc.render.resolution_percentage=100;sc.render.image_settings.file_format="PNG";sc.view_settings.view_transform="AgX"
# -------- Geometry acceptance from actual evaluated mesh --------
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();verts=[];faces=[];stats={};bounds=[[1e9,-1e9] for _ in range(3)]
for c in game.children:
 count=0
 for ob in c.objects:
  eo=ob.evaluated_get(deps);me=eo.to_mesh();me.calc_loop_triangles();n=len(verts);v=[ob.matrix_world@p.co for p in me.vertices];verts+=v
  faces.extend(tuple(n+i for i in t.vertices) for t in me.loop_triangles)
  for q in v:
   for i in range(3):bounds[i][0]=min(bounds[i][0],q[i]);bounds[i][1]=max(bounds[i][1],q[i])
  count+=len(me.loop_triangles);eo.to_mesh_clear()
 stats[c.name]={"triangles":count,"objects":len(c.objects)}
print("TEMPLE_RAW",json.dumps(stats),bounds,flush=True)
assert len(stats)==12 and all(max(abs(v) for v in b)<=l for b,l in zip(bounds,[37,17,65])),bounds
bvh=BVHTree.FromPolygons(verts,faces,all_triangles=True);clear=ground=stair=0
for x in (-2.1,-1.4,-.7,0,.7,1.4,2.1):
 for z in (2.26,2.9,3.7,4.6,5.5,6.4):
  hit=bvh.ray_cast(Vector((x,-11.5,z)),Vector((0,1,0)),13.0)[0];assert hit is None,("real portico opening",x,z,hit);clear+=1
 for y in (-11.0,-10,-9,-8,-7,-6,-5,-4,-3,-2,-1,0,1):
  hit=bvh.ray_cast(Vector((x,y,2.28)),Vector((0,0,-1)),.45)[0];assert hit is not None and 1.96<=hit.z<=2.09,("court support",x,y,hit);ground+=1
for x in (-2.1,-1.05,0,1.05,2.1):
 for i in range(10):
  y=-16.80+i*.55+.275;h=(i+1)*.20
  hit=bvh.ray_cast(Vector((x,y,2.25)),Vector((0,0,-1)),2.50)[0];assert hit is not None and abs(hit.z-h)<.031,("true stair tread",x,y,h,hit);stair+=1
report={"module_count":len(stats),"modules":stats,"triangles":sum(s["triangles"] for s in stats.values()),"bounds_blender_m":bounds,"entry_rays_clear":clear,"court_support_rays":ground,"entry_stair_tread_rays":stair,"tested_clear_width_m":4.2,"tested_clear_height_above_floor_m":4.3,"runtime_connected":False}
print("ANGEL_SANCTUARY_VERIFIED",json.dumps(report),flush=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for camera,name in [(hero,"Angel_Sanctuary_Perspective.png"),(statuecam,"Angel_Sculpture_Close.png"),(front,"Angel_Sanctuary_Elevation.png"),(entry,"Angel_Entrance.png")]:
 sc.camera=camera;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
 if "hero-only" in sys.argv:break
