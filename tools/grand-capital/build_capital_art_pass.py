"""Visual composition pass over the ORIGINAL six-landmark author scene.
Build real, individually editable architectural geometry, not an illustration.
Keep existing landmark transforms and route grade, prove routes against the
complete new assembly. Separate candidate: not a Unity build or published map.
blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain.blend -t 6 --python-exit-code 1 --python tools/grand-capital/build_capital_art_pass.py -- <candidate.blend> <render>
"""
import bpy,sys,pathlib,json,math,random,hashlib,os
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
from collections import defaultdict
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
from capital_routes import PLATFORMS,RAMPS,STAIRS,segments,terrain_height
from capital_merchant_placement import place as place_merchant,overlaps as merchant_overlap,routes_proof as merchant_proof,MERCHANT_GROUP,CONNECTOR
from capital_cathedral_placement import place as place_cathedral,proof as cathedral_proof,GROUP as CATHEDRAL_GROUP
from capital_guild_placement import place as place_guild,proof as guild_proof,GROUP as GUILD_GROUP
sc=bpy.context.scene
args=sys.argv[sys.argv.index("--")+1:];out,preview=map(lambda p:pathlib.Path(p).resolve(),args[:2]);draft="draft" in args[2:]
out.parent.mkdir(parents=True,exist_ok=True);preview.parent.mkdir(parents=True,exist_ok=True)
source=pathlib.Path(bpy.data.filepath);source_hash=hashlib.sha256(source.read_bytes()).hexdigest()
root=source.parent.parent;plan=json.loads((root/'plan.json').read_text())
game=bpy.data.collections["GAME · Grand terrain"];linked=bpy.data.collections["LINKED · Six existing original landmarks"]
new=bpy.data.collections.new("ART PASS · Royal city structure and life");game.children.link(new)
back=bpy.data.collections.new("PREVIEW · Distant alpine ridges (not navigation)");sc.collection.children.link(back)
rng=random.Random(120825)
pavers=[material("Royal marble paving "+str(i),v,.58,noise=.12) for i,v in enumerate(["dad7ca","d4d4d0","e0ded6","cacdd1","e5e0d4","c9cecf"])]
joint=material("Paving shadow joints","a5a9a5",.75,noise=.1)
warm=material("Brushed amber gold inlaid stone","b68c42",.44,.18)
mortar=material("White/gray masonry structure","a4adb7",.78,noise=.12)
grass2=[material("Garden ground "+str(i),v,.84,noise=.24) for i,v in enumerate(["7c985f","819a66","547944","6a8d49"])]
leaf=[material("Deciduous crown "+str(i),v,.85,noise=.15) for i,v in enumerate(["47704a","62894a","8ba65e","a3b46b","527849"])]
bark=material("Warm tree bark","665341",.85,noise=.25);flowers=[material("Royal border bloom "+str(i),v,.6) for i,v in enumerate(["b05545","d3b24e","8b6295","e4dac5"])]
def group(name,parent=new):
 c=bpy.data.collections.new(name);parent.children.link(c);c.asset_mark();return c
def finish(m,n,c):return m.finish(n,c)
def quad(m,x0,x1,y0,y1,z,mat):m.add([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[(0,1,2,3)],mat)
def ringflat(m,x,y,z,r0,r1,mat,n=96):
 for i in range(n):
  a,b=2*pi*i/n,2*pi*(i+1)/n
  m.add([(x+r*cos(t),y+r*sin(t),z) for r,t in ((r0,a),(r1,a),(r1,b),(r0,b))],[(0,1,2,3)],mat if not isinstance(mat,list) else mat[i%len(mat)])
def diamond(m,x,y,z,rx,ry,thick,mat):
 o=[(x,y-ry,z),(x+rx,y,z),(x,y+ry,z),(x-rx,y,z)];i=[(x,y-ry+thick,z),(x+rx-thick,y,z),(x,y+ry-thick,z),(x-rx+thick,y,z)]
 m.add(o+i,[(k,(k+1)%4,4+(k+1)%4,4+k) for k in range(4)],mat)
# Tile the civic floors (not grass lawns) at real surface height. Keep thin
# terrain-conforming tessellation under pre-existing path details.
paving=group("Processional marble courts and gold inlays")
def brickcourt(name,x0,x1,y0,y1,h,step=2.5):
 m=Mesh();nx=math.ceil((x1-x0)/step);ny=math.ceil((y1-y0)/step)
 for j in range(ny):
  for i in range(nx):
   xa=x0+i*(x1-x0)/nx;xb=x0+(i+1)*(x1-x0)/nx;ya=y0+j*(y1-y0)/ny;yb=y0+(j+1)*(y1-y0)/ny
   if not all(terrain_height(x,y)!=None and abs(terrain_height(x,y)-h)<.01 for x,y in ((xa,ya),(xb,ya),(xb,yb),(xa,yb))):continue
   quad(m,xa+.028,xb-.028,ya+.028,yb-.028,h+.008,pavers[(i*7+j*11+rng.randrange(3))%len(pavers)])
 finish(m,name,paving)
brickcourt("Central marble civic court", -120,120,-40,37,8,2.7)
brickcourt("Upper imperial forecourt",-119,119,72.3,116,22,2.5)
brickcourt("Southern royal approach",-48,48,-129,-63,0,2.5)
brickcourt("Mine entrance paved apron",-110,-51,-122,-85,0,2.4)
m=Mesh()
for h,lo,hi in ((0,-129,-87),(0,-66,-62.7),(8,-41.5,39.4),(22,72.3,81.4)):
 for x in (-8.1,-7.65,7.65,8.1):quad(m,x-.17,x+.17,lo,hi,h+.082,warm)
 for y in range(math.ceil(lo)+2,math.floor(hi)-1,7):diamond(m,0,y,h+.086,5.9,3.1,.34,warm)
 # Tall royal axes with inset side panels, not generic roads.
for x,y,r in [(-105,0,16),(68,0,23),(0,0,23)]:
 for r0,r1 in ((r-.85,r-.48),(r-.35,r)):
  ringflat(m,x,y,8.075,r0,r1,warm,96)
finish(m,"Gold processional axes and concentric court edging",paving)
# Reusable true masonry walls with pilasters, top cornice and tower silhouettes.
fort=group("Royal fortifications and terrace retaining facades")
def turret(m,x,y,h,r,th,roof=True):
 m.lathe(x,y,[(h-.3,r*1.06),(h+.5,r*1.12),(h+1.0,r),(h+th-.9,r),(h+th-.65,r*1.12),(h+th+.1,r*1.12)],stone[0],16,pi/16)
 for q in (h+1.25,h+th-.85):m.lathe(x,y,[(q,r*1.045),(q+.18,r*1.045)],marble,16)
 for i in range(8):
  a=i*pi/4
  if roof:
   m.box(x+(r+.015)*cos(a),y+(r+.015)*sin(a),h+th*.55,.40,.40,1.65,deep)
  else:
   m.box(x+(r*.86)*cos(a),y+(r*.86)*sin(a),h+th+.48,.82,.82,.95,stone[1])
 if roof:
  m.lathe(x,y,[(h+th+.05,r*1.15),(h+th+1.1,r),(h+th+3.7,r*.56),(h+th+5.2,r*.27),(h+th+6.0,.12)],slate[0],16)
  m.lathe(x,y,[(h+th+.08,r*1.16),(h+th+.23,r*1.14)],gold,16)
  m.lathe(x,y,[(h+th+5.9,.14),(h+th+6.7,.045)],gold,10)
def wall(name,a,b,y,base,top,d=2.3,roof=False):
 m=Mesh();x=(a+b)/2;w=b-a
 m.box(x,y,(base+top)/2,w,d,top-base,mortar)
 # Local facade stone blocks scale with human use, and actual carved bands.
 rows=max(1,int((top-base)/1.5));cols=max(1,math.ceil(w/3.1))
 for j in range(rows):
  z=base+(j+.5)*(top-base)/rows
  for i in range(cols):
   xa=a+i*w/cols;xb=a+(i+1)*w/cols
   m.box((xa+xb)/2,y-d/2-.055,z,xb-xa-.055,.10,(top-base)/rows-.055,stone[(i+j*2)%5])
 for z in (base+.2,top-.9,top-.3,top+.12):
  m.box(x,y,z,w,d+.44,.22,marble)
 for x1 in range(math.ceil(a+2),math.floor(b-2),4):m.box(x1,y,top+.58,1.35,d+.2,.95,stone[0])
 for x1 in (a+1.6,b-1.6):
  turret(m,x1,y,base,2.15,top-base+1.7,roof)
 finish(m,name,fort)
# Southern perimeter extends actual authored gate to a full fortification.
wall("West city wall", -132,-37.0,-78,0,8.6,2.8,True)
wall("East city wall", 37.0,132,-78,0,8.6,2.8,True)
m=Mesh()
for x in (-112,-82,-56,56,82,112):
 turret(m,x,-78,0,3.65,10.6,True)
 for q in (-1,1):m.box(x+q*2.2,-81.20,4.7,.35,.46,7.3,marble)
finish(m,"Six intermediate rounded blue-roof watchtowers",fort)
# Actual exposed stepped retaining facades (not facades inside the old rock).
from capital_landscape_art import build_retaining,build_landscape,sky
tier_manifest=build_retaining(game,group)
# Palace silhouette frames, but does not replace, the original Angel Sanctuary.
# Occupies rear of the existing upper platform. Monumental rear arch spans
# two decorated towers and opens so the sacred building remains readable.
palace=group("Royal rear skyline and ceremonial arcade")
# Keep the original six libraries and existing sanctuary geometry; for the
# composition candidate enlarge only its actual sculpted statue modules
# around the original roof anchor, not the entry or player-size floors.
sanctuary=next(o for o in linked.objects if o.name.startswith("angel_sanctuary") and o.instance_collection)
original_collection=sanctuary.instance_collection
variant=bpy.data.collections.new("CANDIDATE · Sanctum with monumental original sculpture")
variant.use_fake_user=True
sculpture_names={"Angel statue, carved face, robes and hands","West sculpted angel feather wing","East sculpted angel feather wing"}
statue_count=0;anchor=31.08;factor=1.42
for ob0 in original_collection.all_objects:
 copy=ob0.copy();mat=ob0.matrix_world.copy();copy.parent=None
 if any(c.name in sculpture_names for c in ob0.users_collection):
  mat=Matrix.Translation((0,0,anchor))@Matrix.Scale(factor,4)@Matrix.Translation((0,0,-anchor))@mat;statue_count+=1
 copy.matrix_world=mat;variant.objects.link(copy)
assert statue_count>=12,statue_count
sanctuary.instance_collection=variant
m=Mesh()
for s in (-1,1):
 x=s*55
 m.box(x,121.8,47,10.5,8.6,50,stone[1]);m.box(x,121.8,22.6,11.4,9.8,1.2,marble)
 for z in (29,41,54,64,71):m.box(x,121.8,z,10.1,8.9,.45,marble)
 for q in (-2.4,2.4):
  m.box(x+q,117.7,45,.50,.55,40,marble)
 m.box(x,117.2,52,3.55,.26,20.0,deep)
 turret(m,x,121.8,72,6.1,3.4,True)
# Actual voussoir blocks forming a huge open vaulted central span. Top height approximately 87 metres.
for i in range(38):
 a=i*pi/38;b=(i+1)*pi/38
 pts=[(r*cos(t),55+r*sin(t)*.98) for r,t in ((47,a),(51,a),(51,b),(47,b))]
 m.extrude(pts,119.1,125.7,stone[i%5])
# Distant central keep behind arch, no misleading usable interior.
m.box(0,128.0,62,27,3.8,80,stone[1])
m.extrude([(-14,101),(-14,103),(-8,108),(8,108),(14,103),(14,101)],125.6,129.8,slate[0])
for xx in (-12,12):m.box(xx,125.4,79,.65,.65,36,marble)
for x in (-15,15):
 turret(m,x,127,82,3.1,15.5,True)
m.box(0,125.7,97.0,26.5,.55,2.3,marble)
for x in (-8.3,-4.1,0,4.1,8.3):m.box(x,125.45,88.4,2.6,.12,6.6,deep)
finish(m,"Imperial arch, towers and rear keep",palace)
m=Mesh()
for sgn in (-1,1):
 x=sgn*46;y=100;z=22.1;w=18.0;d=18.0;h=14.5
 m.box(x,y,z+h/2,w,d,h,stone[1]);m.box(x,y,z+.38,w+.7,d+.7,.75,marble)
 for band in (z+4,z+9.5,z+14.1):m.box(x,y,band,w+.45,d+.48,.30,marble)
 for side in (-1,1):
  xx=x+side*(w/2-.55)
  m.box(xx,y-d/2-.15,z+h/2,.82,.54,h,marble)
  turret(m,xx,y+d*.40,z+h-.1,1.7,2.4,True)
 for j in range(4):
  xx=x+(j-1.5)*3.85
  m.box(xx,y-d/2-.05,z+8.50,2.15,.12,5.25,deep)
  for k in range(18):
   a0=pi*k/18;b0=pi*(k+1)/18;zh=z+11.08
   pts=[(xx+r*cos(t),zh+r*sin(t)) for r,t in ((1.09,a0),(1.28,a0),(1.28,b0),(1.09,b0))]
   m.extrude(pts,y-d/2-.34,y-d/2-.11,marble)
  m.box(xx,y-d/2-.17,z+6.0,2.65,.34,.22,bright)
  m.box(xx,y-d/2-.18,z+8.9,.12,.27,5.4,gold)
  m.lathe(xx,y-d/2-.92,[(z,.43),(z+.29,.52),(z+.53,.34),(z+3.8,.34),(z+4.05,.51)],marble,12)
 m.box(x,y-d/2-.9,z+4.35,w+.12,2.0,.45,stone[0])
 # Steep blue hipped roof, decorative vertical gold roof bands.
 p=[(x-w/2-.5,z+h),(x+w/2+.5,z+h),(x+w/2+.5,z+h+.4),(x,z+h+8.2),(x-w/2-.5,z+h+.4)]
 m.extrude(p,y-d/2-.65,y+d/2+.65,slate[0])
 m.rod((x,y-d/2-.67,z+h+8.2),(x,y+d/2+.67,z+h+8.2),.15,gold)
 for q in (-1,1):m.rod((x+q*(w/2+.5),y-d/2-.69,z+h+.4),(x,y-d/2-.69,z+h+8.2),.16,gold)
finish(m,"Connected royal sanctuary arcaded side wings",palace)
# Landscaped courts and building-scale street structures with no route
# intersection. Actual route clearance is independently checked below.
land=group("Living gardens, lamp posts and arcaded court villas")
sites=[]
for b in plan['landmarks']:
 x,y=b['center'];w,d=b.get("footprint",b.get("footprint_local"))
 if abs(b.get('yaw',0))==90:w,d=d,w
 sites.append((x,y,w/2,d/2,b['base_y']))
def free(x,y,z,r):
 # Replace conflicting repetitive decorative villas/planters, not original landmarks.
 if merchant_overlap(x,y,z,r):return False
 if abs(z-22)<.1 and abs(abs(x)-46)<9.4+r and abs(y-100)<9.5+r:return False
 for sx,sy,w,d,h in sites:
  if abs(h-z)<.1 and abs(x-sx)<w+r+1.0 and abs(y-sy)<d+r+1.0:return False
 for _,a,b in segments():
  if abs(a[2]-z)>.1 or abs(b[2]-z)>.1:continue
  dx,dy=b[0]-a[0],b[1]-a[1];t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy)))
  if math.hypot(x-a[0]-t*dx,y-a[1]-t*dy)<r+1.9:return False
 return all(terrain_height(a,b)!=None and abs(terrain_height(a,b)-z)<.08 for a,b in ((x-r,y),(x+r,y),(x,y-r),(x,y+r)))
def tree(m,x,y,z,h):
 m.lathe(x,y,[(z,.22),(z+h*.66,.15),(z+h*.9,.05)],bark,9)
 for j in range(6):
  a=2*pi*j/6;xx=x+cos(a)*h*.20;yy=y+sin(a)*h*.20;zz=z+h*(.57+rng.random()*.12);r=h*.26
  m.lathe(xx,yy,[(zz-r*.64,r*.40),(zz-r*.23,r*.91),(zz+r*.35,r),(zz+r*.87,r*.49),(zz+r,0.035)],leaf[(j+rng.randrange(4))%5],10,rng.random())
def planter(m,x,y,z,rad):
 m.lathe(x,y,[(z,rad),(z+.22,rad),(z+.31,rad*.96)],stone[0],20)
 m.lathe(x,y,[(z+.305,rad*.88),(z+.35,rad*.88)],grass2[1],20)
 tree(m,x,y,z+.35,rng.uniform(5.1,7.7))
 for i in range(10):
  a=2*pi*i/10;xx=x+cos(a)*rad*.69;yy=y+sin(a)*rad*.69
  m.lathe(xx,yy,[(z+.35,.16),(z+.58,.25),(z+.75,.12)],flowers[i%4],7)
villas0=[(-75,25,8),(102,25,8),(-45,-20,8),(45,-20,8),(-110,-31,8),(65,-117,0),(105,-112,0),(-120,84,22),(120,84,22)]
villas0=[(x,y,z) for x,y,z in villas0 if free(x,y,z,8.8)]
# The reference has larger natural garden islands by the main plaza; these
# are sizeable actual planted beds with mature, varied crowns.
garden_islands=[(-25,-15,8),(25,-15,8),(-28,16,8),(28,16,8),(-27,-111,0),(27,-111,0)]
garden_islands=[(x,y,h) for x,y,h in garden_islands if free(x,y,h,6.3) and all(math.hypot(x-a,y-b)>15 for a,b,z in villas0 if z==h)]
m=Mesh()
for x,y,h in garden_islands:
 m.lathe(x,y,[(h,6.2),(h+.28,6.2),(h+.36,5.94)],marble,32)
 m.lathe(x,y,[(h+.355,5.76),(h+.43,5.76)],grass2[1],32)
 for q in range(5):
  a=q*2*pi/5;xx=x+cos(a)*2.72;yy=y+sin(a)*2.72
  tree(m,xx,yy,h+.43,rng.uniform(6.4,9.0))
 for q in range(26):
  a=q*2*pi/26;xx=x+cos(a)*4.95;yy=y+sin(a)*4.95
  m.lathe(xx,yy,[(h+.42,.20),(h+.81,.39),(h+1.05,.16)],flowers[q%4],9,a)
if m.v:finish(m,"Large planted royal parterres around the compass plaza",land)
m=Mesh();spots=[]
for h,ys,xs in [(8,[-28,-16,14,27],[-120,-88,-54,-34,-18,18,34,54,88,120]),(22,[83,109],[-126,-49,49,126]),(0,[-120,-105,-90,-68],[-120,-42,-15,15,42,77,113])]:
 for y in ys:
  for x in xs:
   if free(x,y,h,3.2) and all(math.hypot(x-a,y-b)>12.6 for a,b,z in villas0 if z==h) and all(math.hypot(x-a,y-b)>9.7 for a,b,z in garden_islands if z==h):
    planter(m,x,y,h,2.9);spots.append([x,y,h])
finish(m,"Paved court raised gardens and broad canopy trees",land)
# Street lights along central spine; locate beside, not on, its path.
m=Mesh()
for h,ys in [(0,[-124,-113,-101,-91]),(8,[-34,-25,-16,16,25,34]),(22,[80])]:
 for y in ys:
  for x in [-9.6,9.6]:
   if not free(x,y,h,.8):continue
   m.lathe(x,y,[(h,.56),(h+.25,.51),(h+.5,.27),(h+3.5,.16),(h+3.7,.30)],marble,12)
   m.lathe(x,y,[(h+3.7,.38),(h+4.3,.30),(h+4.42,.05)],crystal,8)
   m.lathe(x,y,[(h+4.42,.35),(h+4.72,.06)],gold,8)
finish(m,"Royal blue crystal avenue lamps",land)
# Four market/pavilion blocks, with individually detailed real roofs.
def villa(m,x,y,z,w=12,d=9):
 m.box(x,y,z+3.35,w,d,6.7,stone[1]);m.box(x,y,z+.35,w+.7,d+.7,.7,marble)
 for h in (z+2.9,z+6.6):m.box(x,y,h,w+.48,d+.48,.23,marble)
 for k in (-1,0,1):
  xx=x+k*w*.29
  m.box(xx,y-d/2-.03,z+4.7,1.5,.09,2.15,deep)
  m.box(xx,y-d/2-.085,z+3.62,1.85,.19,.11,gold)
  for s in (-1,1):m.box(xx+s*.8,y-d/2-.10,z+4.7,.12,.18,2.30,marble)
 for s in (-1,1):
  m.box(x+s*(w*.5-.17),y-d/2-.22,z+3.6,.46,.45,6.1,marble)
 pts=[(x-w/2-.5,z+6.75),(x+w/2+.5,z+6.75),(x+w/2+.5,z+7.0),(x,z+11.2),(x-w/2-.5,z+7.0)]
 m.extrude(pts,y-d/2-.55,y+d/2+.55,slate[0])
 m.rod((x,y-d/2-.62,z+11.2),(x,y+d/2+.62,z+11.2),.12,gold)
 for k in (-1,1):m.rod((x+k*(w/2+.48),y-d/2-.62,z+6.9),(x,y-d/2-.62,z+11.2),.13,gold)
 # Open portico recess, lower facade behind arcade columns.
 for k in (-1,0,1):
  xx=x+k*w*.30
  m.lathe(xx,y-d/2-.92,[(z,.35),(z+.24,.44),(z+.38,.27),(z+2.65,.27),(z+2.85,.46)],marble,10)
 m.box(x,y-d/2-.9,z+3.0,w+.25,2.0,.35,stone[0])
m=Mesh();villas=[]
for x,y,z in villas0:
 if free(x,y,z,8.8):
  large=free(x,y,z,11.1)
  villa(m,x,y,z,17.5 if large else 12,13 if large else 9);villas.append([x,y,z])
if m.v:finish(m,"Carved limestone and blue roof urban pavilions",land)
# Actual linked detailed commercial street inside central city, replacing
# low-detail decorative villa and planting that intersect its exact envelope.
merchant=place_merchant(root,sc)
cathedral=place_cathedral(root,sc)
guild=place_guild(root,sc)
# Flush wayfinding strips on the actual eastern forecourt; leave passage open.
cm=Mesh()
for x in (83.1,86.9):quad(cm,x-.055,x+.055,74.9,77.75,22.065,warm)
finish(cm,"Eastern cathedral approach inlaid edges",paving)
# Modest flush gold border inlay guides plaza-to-street passage without
# collision or a duplicate platform. Actual existing paved terrain preserved.
m=Mesh()
for a,b in zip(CONNECTOR,CONNECTOR[1:]):
 dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);nx=-dy/l;ny=dx/l
 for side in (-1.38,1.38):
  for t0,t1 in ((.08,.94),):
   v=[(a[0]+t*dx+u*nx,a[1]+t*dy+u*ny,8.074) for t,u in ((t0,side-.055),(t1,side-.055),(t1,side+.055),(t0,side+.055))]
   m.add(v,[(0,1,2,3)],warm)
finish(m,"Gilded wayfinding line to real royal merchants arcade",paving)
# Natural continuous mountain ranges and atmospheric terrain beyond city bounds.
for ob in bpy.data.objects:
 if ob.name.startswith("Distant mountain silhouettes") or ob.name.startswith("Alpine pines and raised planter gardens"):ob.hide_render=True
build_landscape(back);sky(sc.world)
sun=bpy.data.objects.get("Golden morning");sun.rotation_euler=(.49,-.52,-.43);sun.data.energy=3.4;sun.data.angle=.11;sun.data.color=(1,.94,.85)
c=bpy.data.cameras.new("Royal capital front panorama");o=bpy.data.objects.new(c.name,c);sc.collection.objects.link(o)
o.location=(-17,-285,100);o.rotation_euler=(Vector((0,10,44))-o.location).to_track_quat("-Z","Y").to_euler()
c.lens=30;c.clip_end=1500;sc.camera=o
sc.render.engine="CYCLES";sc.cycles.samples=32;sc.cycles.use_denoising=False;sc.render.resolution_x=1600;sc.render.resolution_y=900;sc.render.resolution_percentage=100
sc.view_settings.view_transform="AgX";sc.view_settings.look="AgX - Medium High Contrast";sc.render.image_settings.file_format="PNG"
# Geometry proofs against actual evaluated source and all new gameplay geometry.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
guild_names={q.name for q in bpy.data.collections[GUILD_GROUP].objects};cathedral_names={q.name for q in bpy.data.collections[CATHEDRAL_GROUP].objects};merchant_names={q.name for q in bpy.data.collections[MERCHANT_GROUP].objects};landmark_names={q.name for q in linked.objects};game_names={game.name}|{q.name for q in game.children_recursive}
vs=[];fs=[];counts=defaultdict(int);owners=[]
for inst in deps.object_instances:
 ob=inst.object
 if ob.type!="MESH":continue
 if inst.is_instance:
  if not inst.parent:continue
  if inst.parent.original.name in guild_names:cat="guild"
  elif inst.parent.original.name in cathedral_names:cat="cathedral"
  elif inst.parent.original.name in merchant_names:cat="merchant"
  elif inst.parent.original.name in landmark_names:cat="landmarks"
  else:continue
 else:
  if not any(c.name in game_names for c in ob.original.users_collection):continue
  cat="new" if any(c.name in {q.name for q in new.children_recursive} for c in ob.original.users_collection) else "terrain"
 me=ob.to_mesh();me.calc_loop_triangles();k=len(vs);vs.extend(inst.matrix_world@v.co for v in me.vertices);fs.extend(tuple(k+i for i in t.vertices) for t in me.loop_triangles);counts[cat]+=len(me.loop_triangles);owners.extend([ob.original.name]*len(me.loop_triangles));ob.to_mesh_clear()
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
fail=[];floor=body=0
for name,a,b in segments():
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);n=math.ceil(l/.5)
 for side in (-.45,0,.45):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t-side*dz/l;y=a[1]+dz*t+side*dx/l;z=terrain_height(x,y)
   hit=bvh.ray_cast(Vector((x,y,z+.235)),Vector((0,0,-1)),.44)[0]
   if hit is None or abs(hit.z-z)>.14:
    if len(fail)<25:fail.append(["floor",name,x,y,z,list(hit) if hit else None])
   else:floor+=1
   q=Vector((x,y,z))
   if old is not None:
    d=q-old
    for h in (.35,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,h)),d.normalized(),d.length)[0]
     if hit is not None:
      if len(fail)<25:fail.append(["body",name,x,y,h,list(hit)])
     else:body+=1
   old=q
assert counts["merchant"]==merchant["source_linked_triangles"],(counts["merchant"],merchant["source_linked_triangles"])
assert not fail,fail
merchant["merged_proof"]=merchant_proof(bvh,merchant,owners)
assert counts["cathedral"]==cathedral["source_triangles"]
cathedral["merged_proof"]=cathedral_proof(bvh,cathedral)
assert counts["guild"]==guild["source_triangles"]
guild["merged_proof"]=guild_proof(bvh,guild)
assert (floor,body)==(6216,18369)
report={"guild_placement":guild,"cathedral_placement":cathedral,"merchant_placement":merchant,"source_sha256":source_hash,"new_geometry_triangles":counts["new"],"existing_terrain_triangles":counts["terrain"],"existing_linked_triangles":counts["landmarks"],"garden_count":len(spots),"large_parterres":[list(q) for q in garden_islands],"decorative_villas":villas,"exposed_retaining_tiers":tier_manifest,"original_sculpture_candidate_scale":factor,"original_sculpture_modules":statue_count,"royal_twin_stairs":[[-105,40,72,8,22,56],[105,40,72,8,22,56]],"route_support_pass":floor,"route_body_pass":body,"first_failures":fail,"runtime_connected":False}
print("ART_PASS",json.dumps(report),flush=True)
# Every direct asset link must be portable with the repository; directly
# linked MerchantArcade starts absolute when loaded, remap explicitly.
for lib in bpy.data.libraries:
 if lib.filepath.startswith("//") or not pathlib.Path(lib.filepath).is_absolute():continue
 lib.filepath="//"+os.path.relpath(lib.filepath,out.parent)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["candidate_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
if draft:sc.render.resolution_percentage=60;sc.cycles.samples=8
sc.render.filepath=str(preview);bpy.ops.render.render(write_still=True)
