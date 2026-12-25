"""Independent eighth landmark for original capital author scene.
Original timber and cut ashlar, genuine roof shingles, open entrance,
interior quest hall and an eastern training court with true access.
Author candidate only: no gameplay or Unity resource claims."""
import bpy,sys,pathlib,random,math,json,hashlib
from math import sin,cos,pi,sqrt
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).parent))
args=sys.argv[sys.argv.index("--")+1:];out=pathlib.Path(args[0]).resolve();preview=pathlib.Path(args[1]).resolve()
out.parent.mkdir(parents=True,exist_ok=True);preview.parent.mkdir(parents=True,exist_ok=True)
quality=next((q for q in ("near","far") if q in args[2:]),"author")
source_hash=hashlib.sha256(pathlib.Path(args[args.index("source")+1]).read_bytes()).hexdigest() if quality!="author" else None
bpy.ops.wm.read_factory_settings(use_empty=True)
from architecture_mesh import *
sc=bpy.context.scene;sc.name="Skyport | Adventurers district original architecture"
game=bpy.data.collections.new("GAME · Adventurers district");sc.collection.children.link(game)
studio=bpy.data.collections.new("PREVIEW ONLY");sc.collection.children.link(studio)
rng=random.Random(52351)
cut=[material("Guild cut blue limestone %d"%i,v,.76,noise=.20) for i,v in enumerate(["8496a2","9aabb3","b4bfbd","8fa4ae","768b9a","a1b2bd","c3c8c1"])]
lim=[material("Guild worn pale arch stone %d"%i,v,.73,noise=.18) for i,v in enumerate(["e0ddd0","c9c7bc","e7e3d5","d5d3c7"])]
mortar=material("Recessed stone mortar","737e81",.85,noise=.20);plaster=material("Weathered warm lime plaster","e0d8c3",.82,noise=.17)
oak=[material("Guild aged timber %d"%i,v,.66,noise=.28) for i,v in enumerate(["64482f","8a6140","a0784d","493428","76543b"])]
roofmat=[material("Guild hand-laid blue slate %d"%i,v,.67,noise=.24) for i,v in enumerate(["304357","364c60","405569","32465a","455c6e","3b5062"])]
iron=material("Blackened forged iron","454647",.45,.56,noise=.18);bronze=material("Aged brass fitting","a98347",.46,.49,noise=.12)
amber=material("Amber lantern glass","dfb66d",.3,.04,emission=.55);glazing=material("Deep blue leaded glass","305573",.29,.22,noise=.11)
cloth=[material("Guild embroidered wool %d"%i,v,.84,noise=.12) for i,v in enumerate(["275e8a","a34d39","476e53","c09a4f"])]
paper=[material("Old pinned parchment %d"%i,v,.94,noise=.17) for i,v in enumerate(["e7d9ac","cbb785","d9c69a"])]
paving=[material("Hand worn guild flagstone %d"%i,v,.8,noise=.18) for i,v in enumerate(["c7c2ad","b5b5a9","d6cdbd","a5a9a5","c1b89e","c9c9bd"])]
leaves=[material("Guild garden deciduous %d"%i,v,.8,noise=.22) for i,v in enumerate(["5f7c48","6f8e50","85a05c","496d43","a0ad66"])]
soil=material("Garden soil","6e6a4c",.93,noise=.24);bark=material("Oak bark","584837",.92,noise=.33);hay=material("Woven training straw","a68e51",.82,noise=.18)
def done(m,n):
 if not m.f:return
 ob=m.finish(n,game);ob["source_role"]="Guild editable architecture, "+quality;return ob
def quad(m,a,b,c,d,z,mat):m.add([(a,c,z),(b,c,z),(b,d,z),(a,d,z)],[(0,1,2,3)],mat)
def box(m,*a):m.box(*a)
def beam(m,a,b,r,mat):
 # rectangular broad timbers with lengthwise warm edge and carved end
 a=Vector(a);b=Vector(b);d=b-a;ref=Vector((0,1,0));v=d.normalized().cross(ref)
 if v.length<.1:v=d.normalized().cross(Vector((1,0,0)))
 v.normalize();w=d.normalized().cross(v).normalized()
 verts=[p+s*v*r+t*w*r*.62 for p in (a,b) for s,t in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 m.add(verts,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)
def stone_band(m,a,b,y,z0,z1):
 if quality=="far":return
 rows=max(1,round((z1-z0)/(.56 if quality=="author" else .8)))
 for j in range(rows):
  left=a;length=(1.02 if quality=="author" else 1.33)
  while left<b-.06:
   step=length*(.72+rng.random()*.6);right=min(b,left+step)
   if right-left>.055:
    w=right-left-.035;h=(z1-z0)/rows-.037;zz=z0+(j+.5)*(z1-z0)/rows
    m.box((left+right)/2,y-.046-rng.random()*.022,zz,w,.11,h,cut[rng.randrange(len(cut))])
   left=right
def arch(m,x,y,b,r,s,depth=.55):
 n=18 if quality=="author" else 12 if quality=="near" else 8
 for j in range(n):
  a=j*pi/n;c=(j+1)*pi/n
  pts=[(x+rr*cos(t),s+rr*sin(t)) for rr,t in ((r,a),(r+.36,a),(r+.36,c),(r,c))]
  m.extrude(pts,y-depth/2,y+depth/2,lim[(j*3)%4])
  if quality!="far":
   m.extrude([(x+rr*cos(t),s+rr*sin(t)) for rr,t in ((r+.38,a),(r+.46,a),(r+.46,c),(r+.38,c))],y-depth/2-.05,y-depth/2+.035,oak[2])
 for q in (-1,1):
  xx=x+q*(r+.18);m.box(xx,y,(b+s)/2,.36,depth,s-b,lim[0])
  for z in (b+.14,s-.14):m.box(xx,y-.035,z,.49,depth+.18,.23,lim[2])
def window(m,x,y,b,w,h):
 r=w*.5;s=b+h-r;pts=[(x-r,b),(x+r,b)]+[(x+r*cos(i*pi/14),s+r*sin(i*pi/14)) for i in range(15)]
 m.extrude(pts,y+.005,y+.10,glazing)
 # recessed frame, actual stone voussoirs and forged lattice
 arch(m,x,y-.07,b,r,s,.24)
 m.box(x,y-.20,b-.12,w+.50,.46,.16,lim[1])
 m.box(x,y-.18,(b+s)/2,.07,.12,s-b,oak[1])
 for j in range(int((s-b)/.32)+1):
  zz=b+.08+j*.32
  if zz+.32>s:continue
  m.rod((x-r+.06,y-.11,zz),(x+r-.06,y-.11,zz+.33),.025,bronze,5)
  m.rod((x+r-.06,y-.12,zz),(x-r+.06,y-.12,zz+.33),.025,bronze,5)
def lantern(m,x,y,z):
 m.lathe(x,y,[(z-.32,.13),(z-.21,.18),(z-.17,.13),(z+.22,.13),(z+.29,.20),(z+.38,.04)],bronze,8,pi/8)
 m.cylinder(x,y,z-.19,.12,.42,amber,8)
 for k in range(4):
  a=k*pi/2+pi/4;m.rod((x+.14*cos(a),y+.14*sin(a),z-.22),(x+.14*cos(a),y+.14*sin(a),z+.26),.018,iron,5)
 m.rod((x,y,z+.38),(x,y,z+.52),.018,bronze,6)
def crest(m,x,y,z,w):
 # Original sky compass emblem: long golden diamond rays, independent mesh.
 for i in range(8):
  a=i*pi/4;r=w*(.56 if i%2==0 else .32);q=w*.11
  m.extrude([(x,z),(x+q*cos(a+pi/2),z+q*sin(a+pi/2)),(x+r*cos(a),z+r*sin(a)),(x+q*cos(a-pi/2),z+q*sin(a-pi/2))],y-.03,y,bright)
 m.torus(x,y-.045,z,w*.19,.027,gold,24,5)
def banner(m,x,y,z,w,h,mat):
 # Woven banner simulated in actual mildly folded mesh, golden compass.
 nx=8;ny=10;verts=[];faces=[]
 for j in range(ny+1):
  t=j/ny
  for i in range(nx+1):
   u=i/nx;v=z-h*t+(.15+abs(u-.5)*.5)*t**6
   verts.append((x+w*(u-.5),y+.05*sin(u*4*pi+t*.8),v))
 for j in range(ny):
  for i in range(nx):
   a=j*(nx+1)+i;faces.append((a,a+1,a+nx+2,a+nx+1))
 m.add(verts,faces,mat);m.rod((x-w*.65,y,z+.055),(x+w*.65,y,z+.055),.054,oak[3],8)
 for q in (-1,1):m.lathe(x+q*w*.65,y,[(z,.06),(z+.16,.08),(z+.29,.008)],gold,8)
 for q in (-1,1):m.rod((x+q*w*.45,y-.065,z-.06),(x+q*w*.45,y-.065,z-h+.33),.026,bright,5)
 crest(m,x,y-.08,z-h*.46,w*.64)
# Scene positions: center hall -2, front wall -5.7, rear 8.4.
cx=-2.0;left=-14.2;right=10.2;front=-5.6;rear=8.25;floor_h=4.25;upper_h=8.0
m=Mesh();m.box(0,0,-.08,32,22,.16,mortar)
if quality!="far":
 for j in range(28):
  for i in range(42):
   x=-15.80+i*.75;y=-10.80+j*.77
   if x+.71>15.95 or y+.73>10.95:continue
   quad(m,x,x+.72,y,y+.73,.02,paving[(i*3+j*5)%6])
# Flush blue slate courtyard band, no curb across paths.
for s in (-1,1):quad(m,cx+s*2.12-.07,cx+s*2.12+.07,-10.9,5.7,.036,gold)
for i in range(60):
 a=i*pi/30;b=(i+1)*pi/30
 m.add([(13.1+r*cos(t),-2.1+r*sin(t),.039) for r,t in ((2.03,a),(2.12,a),(2.12,b),(2.03,b))],[(0,1,2,3)],bronze)
done(m,"Flagstone district and training compass inlay")
# Lower building true actual open entry. Side shells have interior clearance.
m=Mesh();brick=Mesh();orn=Mesh()
entry=2.05
m.box((left+cx-entry)/2,front,2.10,cx-entry-left,.86,4.2,mortar)
m.box((right+cx+entry)/2,front,2.10,right-cx-entry,.86,4.2,mortar)
m.box(cx,front,3.94,2*entry,.86,.52,mortar)
for a,b in ((left,cx-entry),(cx+entry,right)):
 stone_band(brick,a,b,front-.43,.32,4.16)
 m.box((a+b)/2,front-.12,.19,b-a,.90,.38,lim[1])
 m.box((a+b)/2,front-.15,4.09,b-a,1.0,.23,lim[0])
# Actual arch voussoirs over the threshold. Two opened oak door leaves.
arch(orn,cx,front-.54,.04,2.08,1.53,.72)
for q in (-1,1):
 xx=cx+q*1.95
 m.box(xx,front+1.06,1.52,.13,2.2,3.0,oak[0])
 for j in range(6):m.box(xx-q*.075,front+.16+j*.36,1.52,.055,.056,2.83,oak[(j%3)])
 for z in (.52,2.47):m.box(xx-q*.09,front+1.03,z,.09,2.04,.12,iron)
 orn.torus(xx-q*.13,front+.55,1.42,.13,.025,bronze,14,6)
for xx in (left+2.3,left+6.4,right-6.0,right-2.0):
 window(orn,xx,front-.68,.81,1.20,2.08)
# Side and rear massive walls. Side front-facing details transformed to all faces.
m.box(left+.35,(front+rear)/2,2.10,.70,rear-front,4.2,mortar)
m.box(right-.35,(front+rear)/2,2.10,.70,rear-front,4.2,mortar)
m.box(cx,rear,2.10,right-left,.70,4.2,mortar)
for xx,yaw in ((left,-90),(right,90)):
 side=Mesh();stone_band(side,-(rear-front)/2,(rear-front)/2,-.04,.32,4.14)
 for sy in (-4.4,.25,4.5):window(side,sy,-.23,1.02,1.17,2.05)
 brick.transformed(side,dx=xx,dy=(front+rear)/2,yaw=yaw)
side=Mesh();stone_band(side,-12.1,12.1,-.04,.32,4.14)
for xx in (-8,-3,3,8):window(side,xx,-.23,.92,1.16,2.08)
brick.transformed(side,dx=cx,dy=rear+.35,yaw=180)
# Plaster second floor, actual inter-storey slab; upper storey inaccessible
# in current artist candidate. No fake game functionality.
m.box(cx,(front+rear)/2,4.20,right-left+.35,rear-front+.32,.22,oak[3])
m.box(cx,front-.20,6.20,right-left+.25,.60,3.86,plaster)
m.box(cx,rear+.13,6.20,right-left+.25,.60,3.86,plaster)
for s,xx in ((-1,left),(1,right)):m.box(xx+s*.02,(front+rear)/2,6.20,.60,rear-front+.65,3.86,plaster)
# Real structural columns and carved half timber grid. Front slightly
# jettied second floor above masonry; round carved braces at first storey.
def timber_face(m,xmin,xmax,y,z0,z1,bays):
 m.box((xmin+xmax)/2,y,z0,xmax-xmin+.20,.34,.28,oak[3])
 m.box((xmin+xmax)/2,y,z1,xmax-xmin+.20,.34,.25,oak[0])
 m.box((xmin+xmax)/2,y,z0+.77,xmax-xmin+.16,.22,.14,oak[1])
 for i in range(bays+1):
  x=xmin+i*(xmax-xmin)/bays
  m.box(x,y,(z0+z1)/2,.22,.32,z1-z0,oak[0 if i%2 else 3])
  for a in (-1,1):m.box(x,y-.19,z0+.13,.34,.06,.11,oak[2])
  if i<bays and i%2==0:
   xx=x+(xmax-xmin)/bays*.92
   beam(m,(x+.04,y-.04,z1-.15),(xx,y-.04,z0+.85),.105,oak[0])
 for i in range(bays):
  x=xmin+(i+.5)*(xmax-xmin)/bays
  if i%2==1:window(m,x,y-.13,z0+1.22,.88,1.73)
for a,b in ((left,cx-4.13),(cx+4.13,right)):
 timber_face(orn,a,b,front-.54,4.41,7.91,4)
for xx,yaw in ((left-.38,-90),(right+.38,90)):
 side=Mesh();timber_face(side,-(rear-front)/2,(rear-front)/2,-.03,4.41,7.91,5)
 orn.transformed(side,dx=xx,dy=(front+rear)/2,yaw=yaw)
side=Mesh();timber_face(side,-12.2,12.2,-.035,4.41,7.91,8);orn.transformed(side,dx=cx,dy=rear+.48,yaw=180)
for xx in (left+.40,left+5,left+9,right-9,right-5,right-.40):
 m.box(xx,front-.52,2.22,.22,.48,3.66,oak[3])
 # curved series of thick timbers carrying projecting beam.
 for j in range(7):
  a=j*pi/14;b=(j+1)*pi/14
  beam(orn,(xx+.95*sin(a),front-.84,4.10-.98*cos(a)),(xx+.95*sin(b),front-.84,4.10-.98*cos(b)),.10,oak[0])
# Central projecting double height gable, stone balcony front and oak balusters.
m.box(cx,front-.67,6.23,8.0,.40,3.78,plaster)
m.extrude([(cx-4.15,8.0),(cx+4.15,8.0),(cx,13.46)],front-.86,front-.37,plaster)
beam(orn,(cx-4.15,front-.9,8.0),(cx,front-.9,13.46),.19,oak[3])
beam(orn,(cx+4.15,front-.9,8.0),(cx,front-.9,13.46),.19,oak[3])
for zz,w in ((8.13,8.1),(9.08,6.6),(10.63,4.2)):
 orn.box(cx,front-.94,zz,w,.24,.22,oak[1])
orn.box(cx,front-.94,10.82,.23,.25,5.23,oak[3])
for q in (-1,1):
 beam(orn,(cx+q*3.80,front-.92,8.25),(cx+q*1.2,front-.92,9.55),.115,oak[0])
window(orn,cx-1.14,front-.99,9.16,1.24,1.65);window(orn,cx+1.14,front-.99,9.16,1.24,1.65)
# Central upper balcony has detailed closed oak door and side window panels.
m.box(cx,front-1.43,4.42,7.6,1.55,.28,oak[0])
for q in (-1,1):
 xx=cx+q*2.32;window(orn,xx,front-.96,5.06,.86,1.65)
arch(orn,cx,front-.96,4.55,1.25,6.04,.42)
# Actual arched upper door in its arch, not coincident duplicate trim.
m.extrude([(cx-1.22,4.55),(cx+1.22,4.55)]+[(cx+1.22*cos(i*pi/16),6.04+1.22*sin(i*pi/16)) for i in range(17)],front-1.11,front-.82,oak[3])
for j in range(10):
 xx=cx-1.13+j*.25;top=6.04+sqrt(max(0,1.20**2-(xx-cx)**2))-.045
 m.box(xx,front-1.145,(4.60+top)/2,.23,.07,top-4.60,oak[(j+1)%4])
m.torus(cx+.23,front-1.16,5.58,.11,.022,bronze,18,5)
m.box(cx,front-2.11,5.48,7.60,.20,.18,oak[3])
for j in range(21):
 xx=cx-3.64+j*.364
 m.lathe(xx,front-2.11,[(4.58,.095),(4.68,.11),(4.89,.055),(5.15,.075),(5.35,.10),(5.43,.10)],oak[j%4],8)
for q in (-1,1):
 m.box(cx+q*3.68,front-1.50,5.4,.18,1.21,.18,oak[0])
 for z in (4.42,5.52):m.box(cx+q*3.62,front-2.10,z,.35,.29,.24,oak[2])
# Original guild crest with individual flags (not UI).
for j,(xx,col) in enumerate(((left-.30,cloth[0]),(cx-4.37,cloth[0]),(cx+4.37,cloth[1]),(right+.28,cloth[2]))):
 banner(orn,xx,front-.78,4.22,1.04,2.33,col)
for xx in (cx-2.78,cx+2.78):
 lantern(orn,xx,front-1.05,2.83);orn.rod((xx,front-.48,3.28),(xx,front-1.05,3.35),.045,iron,6)
done(m,"True two-storey timber and stone shell, main arch open")
done(brick,"Individual blue cut limestone and side window mesh")
done(orn,"Carved oak framing, leaded glazing, balcony, arch and guild flags")
# Roof designed as intersecting transverse hall and central chalet gable.
m=Mesh();tiles=Mesh();le=7.96;ridge=12.28;yf=front-.75;yb=rear+.64;ym=(yf+yb)/2;xl=left-.65;xr=right+.65
def zmain(y):return le+(ridge-le)*(1-abs(y-ym)/((yb-yf)/2))
def roof_quad(m,pts,mat,th=.10):
 m.add(pts+[(x,y,z-th) for x,y,z in pts],[(0,1,2,3),(3,2,6,7),(1,5,6,2),(0,4,5,1),(0,3,7,4),(4,7,6,5)],mat)
for ya,yb0 in ((yf,ym),(ym,yb)):
 roof_quad(m,[(xl,ya,zmain(ya)),(xr,ya,zmain(ya)),(xr,yb0,zmain(yb0)),(xl,yb0,zmain(yb0))],roofmat[0],.18)
 if quality!="far":
  rows=max(10,math.ceil((yb0-ya)/(.39 if quality=="author" else .65)));cols=math.ceil((xr-xl)/(.56 if quality=="author" else .85))
  for i in range(rows):
   a=ya+(yb0-ya)*i/rows;b=min(yb0,a+(yb0-ya)/rows*1.10)
   for j in range(cols):
    x=xl+(j+.16*(i%2))*(xr-xl)/cols;xx=min(xr,x+(xr-xl)/cols-.017)
    if xx<=x:continue
    roof_quad(tiles,[(x,a,zmain(a)+.07),(xx,a,zmain(a)+.07),(xx,b,zmain(b)+.07),(x,b,zmain(b)+.07)],roofmat[rng.randrange(6)],.045)
for yy in (yf,yb):
 beam(m,(xl,yy,le),(xr,yy,le),.16,oak[3])
 for i in range(34):
  xx=xl+(i+.5)*(xr-xl)/34;m.box(xx,yy,le-.14,.17,.48,.33,oak[i%4])
for xx in (xl,xr):
 for yy in (yf,yb):beam(m,(xx,yy,le),(xx,ym,ridge),.16,oak[0])
 # Vertical side gable wall under transverse roof end. Build in local XZ
 # and rotate to world. Recessed attic shutter and diagonal timber.
 side=Mesh();sh=(yb-yf)/2
 side.extrude([(-sh,le),(sh,le),(0,ridge)],-.09,.33,plaster)
 side.box(0,-.15,le+.18,2*sh,.28,.25,oak[3])
 side.box(0,-.19,(le+ridge)/2,.21,.22,ridge-le,oak[3])
 for q in (-1,1):
  beam(side,(q*sh,-.21,le),(0,-.21,ridge),.12,oak[1])
  beam(side,(q*sh*.62,-.22,le),(q*.56,-.22,le+2.45),.094,oak[0])
  window(side,q*.87,-.24,le+.55,.72,1.32)
 m.transformed(side,dx=xx+(.11 if xx==xl else -.11),dy=ym,yaw=-90 if xx==xl else 90)
m.rod((xl,ym,ridge+.08),(xr,ym,ridge+.08),.12,oak[1],9)
# Gable roof ridge over main arch, covers only where above main rooftop.
gf=front-2.22;gb=ym+.45;gr=4.53;gz=13.72;ez=7.97
def zcross(x):return gz-(gz-ez)*abs(x-cx)/gr
for q in (-1,1):
 # Each panel independently clips y at intersection with roof.
 rows=20 if quality=="author" else 13 if quality=="near" else 8
 for i in range(rows):
  a=cx+q*gr*i/rows;b=cx+q*gr*(i+1)/rows
  z0=zcross(a);z1=zcross(b)
  # Max usable north end; slate intersection above primary roof.
  yend=gb if min(z0,z1)>ridge+.1 else min(gb,yf+(min(z0,z1)-le)/max(.01,ridge-le)*(ym-yf))
  yend=max(yf+.1,yend)
  roof_quad(m,[(a,gf,z0),(b,gf,z1),(b,yend,z1),(a,yend,z0)],roofmat[0],.15)
  if quality!="far":
   count=max(1,math.ceil((yend-gf)/(.45 if quality=="author" else .68)))
   for j in range(count):
    ya=gf+(j+.08*(i%2))*(yend-gf)/count;yb1=min(yend,ya+(yend-gf)/count-.017)
    if yb1<=ya:continue
    roof_quad(tiles,[(a,ya,z0+.075),(b,ya,z1+.075),(b,yb1,z1+.075),(a,yb1,z0+.075)],roofmat[rng.randrange(6)],.048)
 beam(m,(cx+q*gr,gf,ez),(cx,gf,gz),.18,oak[0])
 beam(m,(cx+q*gr,gf-.12,ez+.07),(cx,gf-.12,gz+.07),.055,oak[2])
m.rod((cx,gf,gz+.055),(cx,gb,gz+.055),.115,bronze,8)
for xx,yy,z in ((xl,ym,ridge),(xr,ym,ridge),(cx,gf,gz)):
 m.lathe(xx,yy,[(z,.11),(z+.22,.15),(z+.42,.058),(z+.73,.012)],bronze,10)
# Real stone chimney with cap and individual joints.
m.box(right-2.1,rear-2.4,11.2,1.25,1.5,3.5,mortar)
for j in range(7):
 m.box(right-2.1,rear-3.17,9.89+j*.43,1.25,.10,.39,cut[j%6])
m.box(right-2.1,rear-2.4,13.0,1.54,1.73,.26,lim[1])
done(m,"Weatherproof intersecting roof core and exposed timber eaves")
done(tiles,"Individual overlapping hand laid slate roof pieces")
# Actual bulletin board, objects and interior furniture placed beside the
# access corridor. No text fake interface nor training mechanics.
m=Mesh()
def crate(x,y,z,w=.83):
 m.box(x,y,z+w*.5,w,w,w,oak[3])
 for t in range(5):m.box(x-w*.40+t*w*.20,y-w*.51,z+w*.5,w*.18,.055,w*.94,oak[t%3])
 for a in (-1,1):
  m.box(x+a*(w*.5-.055),y-w*.54,z+w*.5,.09,.10,w,oak[1])
  m.box(x,y-w*.54,z+w*(.5+a*.40),w,.10,.09,oak[1])
 beam(m,(x-w*.42,y-w*.56,z+.09),(x+w*.42,y-w*.56,z+w-.09),.05,oak[2])
def barrel(x,y,z,r=.40,h=.98):
 m.lathe(x,y,[(z,r*.83),(z+.13*h,r*.96),(z+.5*h,r),(z+.91*h,r*.92),(z+h,r*.82)],oak[0],14)
 for zz in (z+.13*h,z+.87*h):m.cylinder(x,y,zz,r*.99,.06,iron,14)
 for k in range(10):
  a=k*pi/5;m.rod((x+r*.82*cos(a),y+r*.82*sin(a),z+.018),(x+r*.82*cos(a),y+r*.82*sin(a),z+h-.02),.018,oak[3],5)
def board(x,y):
 for q in (-1,1):
  m.box(x+q*1.14,y,1.39,.19,.25,2.72,oak[3])
  m.box(x+q*1.14,y,.125,.38,.40,.25,lim[2])
 m.box(x,y,1.62,2.24,.19,1.65,oak[3])
 for j in range(10):m.box(x-1.04+j*.23,y-.13,1.62,.21,.06,1.53,oak[j%4])
 m.extrude([(x-1.27,2.47),(x+1.27,2.47),(x,2.93)],y-.22,y+.28,oak[1])
 for q in (-1,1):beam(m,(x+q*1.27,y-.28,2.47),(x,y-.28,2.93),.075,oak[0])
 for j in range(5):
  xx=x-.70+(j%3)*.68;zz=2.11-(j//3)*.65;ww=.51;hh=.51 if j!=4 else .64
  m.box(xx,y-.19,zz,ww,.034,hh,paper[j%3]);m.box(xx,y-.215,zz+hh*.40,.07,.04,.06,bronze)
  for k in range(5):m.box(xx+(k%2)*.045,y-.222,zz+.13-k*.075,ww*.73-(k%3)*.06,.015,.017,oak[4])
board(left+5.75,front-1.13)
# Correctly spaced furnishing; real entrances to central hall kept clear.
for x,y in ((left+1.1,front-1.7),(right-1.0,front-1.9),(left+2.3,front-1.5)):
 crate(x,y,0,.78)
for x,y in ((right-2.4,front-1.7),(left+1.15,front-.92)):
 barrel(x,y,0)
for sn in (-1,1):
 xx=cx+sn*5.8
 for yy in (-1.65,3.9):
  m.box(xx,yy,.91,2.65,1.29,.18,oak[1])
  for q in (-1,1):
   for s in (-1,1):m.box(xx+q*1.07,yy+s*.43,.44,.15,.15,.81,oak[3])
  for s in (-1,1):
   m.box(xx,yy+s*1.05,.49,2.5,.42,.17,oak[2])
   for q in (-1,1):m.box(xx+q*.91,yy+s*1.05,.23,.13,.25,.43,oak[3])
  for q in (-1,1):
   m.cylinder(xx+q*.55,yy,.99,.12,.17,bronze,10)
  m.box(xx,yy+0.13,1.02,.56,.38,.045,paper[1])
 # back shelves and banners framing real central axis
 m.box(xx,rear-.79,1.38,3.32,.35,2.74,oak[3])
 for z in (.43,1.12,1.82,2.59):
  m.box(xx,rear-1.02,z,3.44,.57,.12,oak[1])
  for j in range(9):
   bx=xx-1.4+j*.32;bh=.22+.08*((j+int(z*10))%3)
   m.box(bx,rear-1.10,z+.07+bh/2,.25,.30,bh,cloth[(j+int(z*10))%4])
   m.box(bx,rear-1.263,z+.105,.22,.024,.035,gold)
   m.box(bx,rear-1.263,z+bh+.035,.22,.024,.028,oak[2])
# Reception counter at back but leave passage until y5.5.
m.box(cx,6.9,.58,3.55,.83,1.16,oak[3]);m.box(cx,6.9,1.18,3.70,1.0,.12,oak[1])
for xx in (cx-1.6,cx+1.6):lantern(m,xx,6.92,1.65)
# Real carving on exterior face of the reception desk.
for i in range(5):
 xx=cx+(i-2)*.67;m.box(xx,6.445,.56,.58,.075,.86,oak[1])
 for q in (-1,1):m.box(xx+q*.255,6.397,.56,.057,.06,.79,oak[3])
 m.box(xx,6.39,.19,.54,.065,.08,oak[3]);m.box(xx,6.39,.94,.54,.065,.08,oak[3])
 if i==2:crest(m,xx,6.34,.58,.46)
 else:
  m.extrude([(xx-.16,.57),(xx,.73),(xx+.16,.57),(xx,.41)],6.36,6.39,bronze)
for xx in (cx-1.78,cx+1.78):
 m.box(xx,6.45,.60,.12,.16,1.18,oak[3])
done(m,"Guild notice board, casks, open hall tables and reception")
# Interior art pass, actual mesh detail beyond mere navigable gray box.
# Columns and visible ceiling joists remain outside current route corridors.
m=Mesh()
for j in range(5):
 yy=front+.9+j*2.72
 m.box(cx,yy,3.93,right-left-.95,.28,.30,oak[3])
 m.box(cx,yy-.16,4.04,right-left-.90,.08,.07,oak[2])
 for q in (-1,1):
  xx=cx+q*4.0
  if j not in (1,3):continue
  m.box(xx,yy,1.99,.23,.25,3.85,oak[0])
  m.box(xx,yy,.22,.51,.53,.37,lim[2])
  m.box(xx,yy,3.63,.41,.43,.29,oak[1])
  for side in (-1,1):beam(m,(xx,yy,3.26),(xx+side*.95,yy,3.83),.11,oak[1])
for j in range(30 if quality!="far" else 12):
 xx=left+.50+j*(right-left-1.0)/(30 if quality!="far" else 12)
 w=(right-left-1.0)/(30 if quality!="far" else 12)
 m.box(xx+w*.5,(front+rear)/2,4.06,w-.027,rear-front-.72,.08,oak[(j*3)%4])
# Rear limestone feature wall and gilded wooden crest / hall flag.
stone_band(m,left+.5,right-.5,rear-.39,.29,3.96)
m.box(cx,rear-.50,.20,right-left-1.0,.13,.32,lim[1])
m.box(cx,rear-.50,3.92,right-left-1.0,.18,.21,oak[3])
for xx in (cx-7.8,cx-3.6,cx+3.6,cx+7.8):
 m.box(xx,rear-.44,2.10,.23,.24,3.65,oak[0])
 for z in (.42,3.72):m.box(xx,rear-.49,z,.40,.33,.19,oak[2])
# Full-scale rear banner on real fabric and layered oak frame.
banner(m,cx,rear-.58,3.71,1.76,2.08,cloth[0])
for q in (-1,1):
 banner(m,cx+q*3.18,rear-.56,3.69,.84,1.50,cloth[1 if q<0 else 2])
# Back wall framing details and two side-wall matching timber panel bands
# (not transparent glass; baked visual panel only).
for x,yaw in ((left+.38,90),(right-.38,-90)):
 side=Mesh()
 stone_band(side,-(rear-front)/2+.4,(rear-front)/2-.4,-.02,.25,3.91)
 side.box(0,-.11,.22,rear-front-.8,.18,.26,lim[1])
 side.box(0,-.13,3.76,rear-front-.8,.25,.21,oak[3])
 for sy in (-4.4,.25,4.5):window(side,sy,-.19,1.13,1.08,1.88)
 m.transformed(side,dx=x,dy=(front+rear)/2,yaw=yaw)
# Two low-profile ring chandeliers and lantern frames at safe height.
for yy in (-1.25,4.4):
 m.rod((cx,yy,4.02),(cx,yy,3.50),.037,iron,6)
 for i in range(14):
  a=i*pi/7;b=(i+1)*pi/7;m.rod((cx+.65*cos(a),yy+.65*sin(a),3.54),(cx+.65*cos(b),yy+.65*sin(b),3.54),.045,bronze,6)
 for i in range(4):
  a=i*pi/2;xx=cx+.62*cos(a);yyy=yy+.62*sin(a)
  m.rod((cx,yy,3.86),(xx,yyy,3.54),.023,iron,5);lantern(m,xx,yyy,3.35)
# Actual thin woven runner and gold border. No height discontinuity.
runner=material("Guild woven navy floor runner","31516d",.91,noise=.24)
quad(m,cx-1.62,cx+1.62,-3.75,5.36,.039,runner)
for q in (-1,1):quad(m,cx+q*1.51-.045,cx+q*1.51+.045,-3.65,5.26,.046,bronze)
for yy in (-3.66,5.25):quad(m,cx-1.55,cx+1.55,yy-.045,yy+.045,.046,bronze)
for a in range(4):
 yy=-2.55+a*2.12;rx=.63;ry=.84
 pts=[(cx,yy-ry,.047),(cx+rx,yy,.047),(cx,yy+ry,.047),(cx-rx,yy,.047)]
 for j in range(4):
  A=Vector(pts[j]);B=Vector(pts[(j+1)%4]);d=(B-A).normalized();offset=Vector((-d.y,d.x,0))*.027
  m.add([A-offset,B-offset,B+offset,A+offset],[(0,1,2,3)],bright)
done(m,"Guild interior carved beams, masonry, flags, runner and suspended bronze lamps")
# Training courtyard, benches, rounded target posts and real dense branching
# planar foliage. These are visual props only, not functional gameplay.
m=Mesh()
for y in (-.9,3.65):
 x=14.6
 m.lathe(x,y,[(.02,.38),(.16,.42),(.20,.27),(.68,.14),(2.30,.14)],oak[3],12)
 m.rod((x-.62,y,1.55),(x+.62,y,1.55),.10,oak[0],8)
 m.lathe(x,y,[(.96,.42),(1.18,.51),(1.76,.43),(1.87,.24)],hay,12)
 m.lathe(x,y,[(1.85,.24),(2.20,.29),(2.37,.12)],hay,12)
 for k in range(8):
  a=k*pi/4
  m.rod((x+.40*cos(a),y+.4*sin(a),1.08),(x+.40*cos(a),y+.4*sin(a),1.76),.023,oak[2],5)
# A compact practice fence and rack on east perimeter.
for ya,yb1 in ((-7.5,-5.0),(5.5,9.0)):
 for i in range(5):
  yy=ya+i*(yb1-ya)/4;m.box(15.6,yy,.65,.17,.15,1.28,oak[0]);m.lathe(15.6,yy,[(1.27,.13),(1.43,.085),(1.54,.02)],oak[2],7)
 for z in (.43,.97):m.box(15.6,(ya+yb1)/2,z,.12,yb1-ya,.13,oak[1])
for yy in (-6.9,7.52):
 m.box(13.3,yy,.48,2.4,.48,.13,oak[1])
 for q in (-1,1):
  m.box(13.3+q*.92,yy,.21,.16,.40,.43,oak[3])
# Small planter on north-east corner with branch geometry and irregular
# nested canopies; no giant toy cone used.
x,y=13.55,9.00;m.lathe(x,y,[(.02,1.44),(.29,1.44),(.38,1.33)],lim[1],22)
m.cylinder(x,y,.35,1.24,.05,soil,22)
m.lathe(x,y,[(.39,.24),(1.6,.18),(2.7,.12),(3.65,.065)],bark,10)
def crown(x,y,z,rx,ry,rz,seed):
 rr=random.Random(seed);n=10 if quality!="far" else 7;k=5 if quality!="far" else 3;v=[];faces=[]
 for j in range(k+1):
  t=pi*j/k
  for i in range(n):
   a=2*pi*i/n;q=1+.12*rr.uniform(-1,1)
   v.append((x+rx*max(.025,sin(t))*cos(a)*q,y+ry*max(.025,sin(t))*sin(a)*q,z+rz*cos(t)*q))
 for j in range(k):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;faces.append((a,b,b+n,a+n))
 faces.extend([tuple(range(n-1,-1,-1)),tuple(k*n+i for i in range(n))]);m.add(v,faces,leaves[seed%len(leaves)])
for i in range(7):
 a=i*2*pi/7;ex=x+1.10*cos(a);ey=y+1.10*sin(a);zz=2.8+rng.random()*.9
 m.rod((x,y,1.95+i*.11),(ex,ey,zz),.085,bark,7)
 for j in range(3):
  aa=a+(j-1)*.55;xx=ex+.47*cos(aa);yy=ey+.47*sin(aa);h=zz+.43+j*.13
  m.rod((ex,ey,zz),(xx,yy,h),.036,bark,6);crown(xx,yy,h+.52,.90,.83,.83,i*5+j)
crown(x,y,4.2,1.21,1.18,1.0,51)
done(m,"Real practice courtyard, target posts, seats and planted oak")
# Geometric proof, central axis + left/right hall and open side court.
routes=[[[0,-10.5],[cx,-7.9]],[[cx,-7.9],[cx,5.55]],[[cx,.40],[7.8,.40]],[[11.6,-10.8],[11.6,5.25]]]
deps=bpy.context.evaluated_depsgraph_get();vv=[];ff=[]
for ob in game.objects:
 me=ob.data;me.calc_loop_triangles();i=len(vv);vv.extend(ob.matrix_world@v.co for v in me.vertices);ff.extend(tuple(i+k for k in t.vertices) for t in me.loop_triangles)
bvh=BVHTree.FromPolygons(vv,ff,all_triangles=True);ground=body=0
for a,b in routes:
 dx=b[0]-a[0];dy=b[1]-a[1];length=math.hypot(dx,dy);n=math.ceil(length/.22)
 for side in (-.38,0,.38):
  old=None
  for i in range(n+1):
   x=a[0]+i/n*dx-side*dy/length;y=a[1]+i/n*dy+side*dx/length
   hit=bvh.ray_cast(Vector((x,y,.17)),Vector((0,0,-1)),.28)[0]
   assert hit is not None and -.005<=hit.z<=.075,("guild floor",x,y,hit)
   q=Vector((x,y,hit.z));ground+=1
   if old is not None:
    d=q-old
    for h in (.36,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,h)),d.normalized(),d.length)[0]
     assert hit is None,("guild body",x,y,h,hit)
     body+=1
   old=q
# Art inspection only.
def light(name,loc,power,size,col,target):
 d=bpy.data.lights.new(name,"AREA");d.energy=power;d.size=size;d.color=col;o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
world=bpy.data.worlds.new("Warm upper city daylight");sc.world=world;world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.39,.48,.58,1);world.node_tree.nodes["Background"].inputs[1].default_value=.64
d=bpy.data.lights.new("Golden daylight","SUN");d.energy=2.6;d.angle=.19;o=bpy.data.objects.new(d.name,d);studio.objects.link(o);o.rotation_euler=(.6,-.55,-.42)
light("Soft warm bounce",(4,-25,20),14000,22,(1,.88,.70),(cx,0,5))
cam=bpy.data.cameras.new("Architectural district preview");o=bpy.data.objects.new(cam.name,cam);studio.objects.link(o);o.location=(24,-49,22);o.rotation_euler=(Vector((0,-.1,6.8))-o.location).to_track_quat("-Z","Y").to_euler();cam.type="ORTHO";cam.ortho_scale=44;sc.camera=o
sc.render.engine="CYCLES";sc.cycles.samples=32;sc.cycles.use_denoising=False;sc.render.resolution_x=1664;sc.render.resolution_y=1000;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG";sc.render.filepath=str(preview)
game.asset_mark();game.asset_data.description="Original eighth landmark; open guild hall with authored training court and notice board mesh."
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
r={"schema":1,"name":"Adventurers district","quality":quality,"author_source_sha256":source_hash,"blend_sha256":hashlib.sha256(out.read_bytes()).hexdigest(),"geometry_triangles":len(ff),"objects":len(game.objects),"routes":routes,"route_ground_rays":ground,"route_body_rays":body,"runtime_connected":False}
out.with_suffix(".json").write_text(json.dumps(r,indent=2)+"\n")
print("GUILD_PROOF",json.dumps(r),flush=True)
if "no-render" not in args:bpy.ops.render.render(write_still=True)
