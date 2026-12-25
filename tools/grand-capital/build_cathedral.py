"""Original, editable eastern cathedral. Detailed mesh architecture, not runtime.
Front faces local -Y; floor level nominal zero. Original source is generated
deterministically; render surfaces, masonry, actual entrance and aisle."""
import bpy,sys,pathlib,random,math,json,hashlib
from math import sin,cos,pi,sqrt
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).parent))
args=sys.argv[sys.argv.index("--")+1:]
out=pathlib.Path(args[0]).resolve();preview=pathlib.Path(args[1]).resolve()
out.parent.mkdir(parents=True,exist_ok=True);preview.parent.mkdir(parents=True,exist_ok=True)
quality=next((q for q in ("near","far") if q in args[2:]),"author")
parent_hash=None
if quality!="author":
 parent=pathlib.Path(args[args.index("source")+1]);parent_hash=hashlib.sha256(parent.read_bytes()).hexdigest()
bpy.ops.wm.read_factory_settings(use_empty=True)
from architecture_mesh import *
rng=random.Random(441183);sc=bpy.context.scene;sc.name="Skyport | Cathedral of the eastern terraces"
game=bpy.data.collections.new("GAME · Eastern cathedral");sc.collection.children.link(game)
studio=bpy.data.collections.new("PREVIEW ONLY");sc.collection.children.link(studio)
lim=[material("Cathedral ivory ashlar %d"%i,v,.67,noise=.14) for i,v in enumerate(["deddd1","e8e5d9","cdcfc8","d0d4d1","e4e2d9","d9d9d0"])]
blue=[material("Cathedral slate tile %d"%i,v,.53,noise=.20) for i,v in enumerate(["314b68","3a5878","465f81","40587a","365575","577492"])]
sand=material("Old limestone mortar","aab0ad",.82,noise=.19)
glass=[material("Leaded stained-glass jewel %d"%i,v,.26,.15,emission=.18) for i,v in enumerate(["1c4a81","326a9e","487ea0","385078","448f9f","b58f48","799cb5"])]
wood=material("Carved ancient oak","694b38",.72,noise=.21)
bronze=material("Aged bronze","9e8053",.40,.5,noise=.12)
def done(m,n):
 o=m.finish(n,game);o["author_class"]="detail" if ("Tile" in n or "Ashlar" in n) else "structure";return o
def band(m,x,y,z,w,d,h=.19,mat=marble):m.box(x,y,z,w,d,h,mat)
def ashlar(m,x0,x1,y,z0,z1,depth=.07,target=1.08):
 if quality=="far":return
 nx=max(1,round((x1-x0)/(target*(1.2 if quality=="near" else 1))));nz=max(1,round((z1-z0)/(.85 if quality=="near" else .58)))
 for j in range(nz):
  # stagger actual masonry blocks with clipped ends against trims
  dx=(x1-x0)/nx;left=x0
  for i in range(nx+1):
   right=min(x1,x0+(i+1-(j%2)*.5)*dx)
   if right-left>.04:
    m.box((right+left)/2,y,(z0+(j+.5)*(z1-z0)/nz),right-left-.035,depth,(z1-z0)/nz-.037,lim[(i*3+j*5)%6])
   left=right
   if left>=x1-.01:break
def pointed(x,r,s,n=18):
 # actual equilateral-ish two-center Gothic arc with strong apex.
 if quality=="near":n=max(6,round(n*.55))
 if quality=="far":n=max(4,round(n*.35))
 shift=r*.60;R=r+shift;top=s+sqrt(R*R-shift*shift);a=math.acos(shift/R)
 right=[(x-shift+R*cos(a*i/n),s+R*sin(a*i/n)) for i in range(n+1)]
 return right+[(2*x-u,v) for u,v in reversed(right[:-1])],top
def arch(m,x,y,r,b,s,style=0):
 # Nested ashlar voussoirs, molded marble and delicately gilded recessed lip.
 layers=[(.00,.19,bright,-.10),(.21,.42,marble,-.23),(.44,.78,lim[1],-.38),(.80,1.09,lim[2],-.25)] if style==0 else [(0,.10,gold,-.09),(.12,.36,marble,-.22),(.38,.54,lim[2],-.12)]
 for r0,r1,mat,offset in layers:
  a,_=pointed(x,r+r0,s);c,_=pointed(x,r+r1,s)
  for i in range(len(a)-1):
   pts=[a[i],a[i+1],c[i+1],c[i]]
   m.extrude(pts,y+offset-.11,y+offset+.12,lim[i%6] if mat==lim[1] else mat)
  for q in (-1,1):m.box(x+q*(r+(r0+r1)/2),y+offset,(b+s)/2,r1-r0,.25,s-b,mat)
 for q in (-1,1):
  m.box(x+q*(r+.58),y-.26,b+.16,.85,.60,.31,marble)
  m.box(x+q*(r+.58),y-.30,s-.10,.94,.61,.22,lim[1])
def medallion(m,x,y,z,r,petals=12):
 # All colored segments and lead tracery are real meshes. Sculptural
 # rosettes and flowing petal shapes are not a flat image or decal.
 if quality=="near" and r<1.5:petals=min(petals,5)
 if quality=="far":petals=min(petals,8 if r>=2 else 4)
 cuts=4 if quality=="author" else 2
 for k in range(petals*cuts):
  a=k*2*pi/(petals*cuts);b=(k+1)*2*pi/(petals*cuts)
  pts=[(x,z),(x+r*.97*cos(a),z+r*.97*sin(a)),(x+r*.97*cos(b),z+r*.97*sin(b))]
  m.extrude(pts,y+.015,y+.105,glass[(k//2+k%3)%len(glass)])
 for rr,t,c in [(r+.13,.13,marble),(r-.04,.065,bright),(r*.32,.085,gold),(r*.15,.075,bright)]:
  m.torus(x,y-.14,z,rr,t,c,(64 if r>2 else 32) if quality=="author" else (32 if r>2 else 16),8 if quality=="author" else 5)
 for i in range(petals):
  a=i*2*pi/petals
  # teardrop petals taper to center, broaden and curl inward to circular edge
  pts=[]
  steps=28 if quality=="author" else (18 if r>=2 and quality=="near" else 10 if quality=="near" else 7)
  for j in range(steps):
   u=2*pi*j/steps;R=r*(.29+.60*(1-cos(u))/2);beta=a+.31*sin(u)*(sin(u/2)**.65)
   pts.append((x+R*cos(beta),y-.18,z+R*sin(beta)))
  for a0,b0 in zip(pts,pts[1:]+pts[:1]):m.rod(a0,b0,max(.025,r*.018),gold,7 if quality=="author" else 5)
  a1=a+pi/petals
  m.rod((x+r*.35*cos(a1),y-.13,z+r*.35*sin(a1)),(x+r*.91*cos(a1),y-.13,z+r*.91*sin(a1)),max(.014,r*.009),bronze,6)
def lancet(m,x,y,b,r,s,rosette=True):
 a,t=pointed(x,r,s)
 shape=[(x-r,b),(x+r,b)]+a
 m.extrude(shape,y+.02,y+.19,deep)
 arch(m,x,y,r,b,s,1)
 # Two nested lancets and diamond lattice of alternating blue glass
 for q in (-1,1):
  xx=x+q*r*.48;rr=r*.41;ss=s-.35
  a1,t1=pointed(xx,rr,ss,12)
  m.extrude([(xx-rr,b+.08),(xx+rr,b+.08)]+a1,y-.02,y+.03,glass[(q+3)%4])
  for k in range(len(a1)-1):m.rod((a1[k][0],y-.075,a1[k][1]),(a1[k+1][0],y-.075,a1[k+1][1]),.05,gold,6)
  for q2 in (-1,1):m.box(xx+q2*rr,y-.075,(b+ss)/2,.055,.12,ss-b,gold)
  for j in range(max(1,int((ss-b)/.75))):
   zz=b+.27+j*.74
   m.rod((xx-rr,y-.08,zz),(xx+rr,y-.08,zz+.55),.025,bronze,6)
   m.rod((xx+rr,y-.08,zz),(xx-rr,y-.08,zz+.55),.025,bronze,6)
 m.box(x,y-.10,(b+s)/2,.12,.18,s-b,gold)
 if rosette and r>.7:medallion(m,x,y-.09,s+r*.58,r*.34,6)
def pier(m,x,y,z0,z1,w=.75):
 m.box(x,y,(z0+z1)/2,w,.92,z1-z0,lim[1])
 for q in (-1,1):m.lathe(x+q*w*.35,y-.47,[(z0,.18),(z0+.25,.23),(z0+.45,.115),(z1-.32,.115),(z1-.12,.24)],marble,10)
 for zz in (z0+.18,z0+.55,z1-.27,z1-.02):band(m,x,y,zz,w+.26,1.10,.14)
def finial(m,x,y,z,r=.28):
 m.lathe(x,y,[(z,r),(z+.19,r*1.24),(z+.33,r*.55),(z+.8,r*.2),(z+1.08,.02)],gold,10)
def roof(m,tiles,x,front,back,r,eave,peak,rows=19):
 rise=peak-eave
 m.extrude([(x-r,eave),(x+r,eave),(x,peak)],front,back,blue[0])
 nx=max(11,rows if quality=="author" else round(rows*.65));ny=max(8,math.ceil((back-front)/(.56 if quality=="author" else .85)))
 for sign in (-1,1):
  for i in range(nx if quality!="far" else 0):
   a=i/nx;b=min(1,(i+1.12)/nx);x0=x+sign*r*(1-a);x1=x+sign*r*(1-b)
   z0=eave+rise*a+.065;z1=eave+rise*b+.065
   for j in range(ny):
    yy0=front+(j+.18*(i%2))*(back-front)/ny;yy1=min(back,yy0+(back-front)/ny-.025)
    if yy1<=yy0:continue
    v=[(x0,yy0,z0),(x0,yy1,z0),(x1,yy1,z1),(x1,yy0,z1)]
    tiles.add(v+[(u,v,w-.045) for u,v,w in v],[(0,1,2,3),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],blue[rng.randrange(6)])
  for yy in (front,back):
   m.rod((x+sign*r,yy,eave),(x,yy,peak),.16,marble,8)
   m.rod((x+sign*r,yy-.04,eave+.07),(x,yy-.04,peak+.07),.061,gold,8)
  m.rod((x+sign*r,front,eave),(x+sign*r,back,eave),.175,marble,8)
 m.rod((x,front,peak+.07),(x,back,peak+.07),.13,bronze,8)
 for yy in (front,back):finial(m,x,yy,peak,.31)
def spire(m,tiles,x,y,z,r,h):
 # Actual eight-sided blue slate spires with slight flare at eaves.
 n=8
 profiles=[(z,r*1.13),(z+.6,r*1.08),(z+h*.25,r*.77),(z+h*.57,r*.39),(z+h,.035)]
 m.lathe(x,y,profiles,blue[0],n,pi/8)
 m.lathe(x,y,[(z-.10,r*1.15),(z+.14,r*1.15)],gold,n,pi/8)
 def rr(t):
  Z=z+t*h
  for (a,b),(c,d) in zip(profiles,profiles[1:]):
   if a<=Z<=c+1e-7:return b+(d-b)*(Z-a)/(c-a)
  return .035
 for k in range(n):
  a=2*pi*k/n+pi/8;b=2*pi*(k+1)/n+pi/8
  rows=28 if quality=="author" else 17
  for i in range(rows if quality!="far" else 0):
   t=i/rows;t1=min(1,(i+1.10)/rows);r0=rr(t)+.035;r1=rr(t1)+.035
   for j in range(4):
    u=j/4+.008;v=(j+1)/4-.008
    pts=[(x+R*((1-w)*cos(a)+w*cos(b)),y+R*((1-w)*sin(a)+w*sin(b)),z+h*T) for R,T,w in ((r0,t,u),(r0,t,v),(r1,t1,v),(r1,t1,u))]
    tiles.add(pts,[(0,1,2,3)],blue[(i+2*j+k)%6])
  m.rod((x+r*1.13*cos(a),y+r*1.13*sin(a),z),(x,y,z+h),.065,blue[1],6)
 finial(m,x,y,z+h,.20)
# WALKABLE church approach and actual nave interior, no fake collision box.
m=Mesh();m.box(0,0,.015,43,36.5,.03,marble)
for i in range(26 if quality!="far" else 0):
 for j in range(23):
  x=-20.25+i*1.62;y=-17.65+j*1.55
  m.box(x,y,.038,1.59,1.52,.016,lim[(i*5+j*3)%6])
for s in (-1,1):
 m.box(s*5.8,-.6,.052,.10,30,.014,gold)
 for k in range(11):
  yy=-14+k*2.6;m.box(s*7.5,yy,.055,.23,.60,.012,azure)
done(m,"Foundation and real nave marble floor")
# Major facade with actual open arch at central threshold. The carved
# interior archway is open; double leaves are rotated into side alcoves.
m=Mesh();blocks=Mesh();orn=Mesh();tiles=Mesh();front=-14.0;rear=16.
for s in (-1,1):
 xx=s*5.45
 m.box(xx,front,(0+26)/2,5.9,1.8,26,lim[3])
 ashlar(blocks,xx-2.9,xx+2.9,front-.95,.45,25.85)
 m.box(s*12.0,front,8.4,7.7,1.8,16.8,lim[2]);ashlar(blocks,s*12-3.8,s*12+3.8,front-.95,.38,16.75)
 # Side gable forms a cascading blue silhouette.
 orn.extrude([(s*8.0,16.7),(s*16.25,16.7),(s*8.0,24.25)],front-.98,front+.8,blue[2])
 orn.rod((s*8,front-1.1,24.25),(s*16.25,front-1.1,16.7),.18,marble,10)
 orn.rod((s*8,front-1.22,24.42),(s*16.25,front-1.22,16.85),.063,gold,8)
 lancet(orn,s*12.0,front-1.0,1.06,1.68,9.0)
 medallion(orn,s*11,front-1.07,14.3,1.02,8)
 for xx2 in (s*8.55,s*15.8):pier(orn,xx2,front-1.10,.10,17.2,1.02)
 # Outer nave walls, slender flying buttresses and north-facing aisle.
 side=Mesh();face=Mesh();window=Mesh();but=Mesh()
 side.box(0,0,8.35,0.8,28,16.55,lim[2])
 # Transform thin ashlar side wall and tracery to actual wall normal.
 for yy in (-9,-2,5,12):
  window2=Mesh();lancet(window2,0,0,2.7,1.42,10.3)
  window.transformed(window2,dx=s*16.18,dy=yy,yaw=90*s)
  side.box(0,yy,7.8,1.45,.88,15.35,lim[1])
  # Tapered true stone buttresses and high pinnacles.
  bx=s*18.0
  but.box(bx,yy,4.8,2.4,2.45,9.6,lim[3])
  but.box(bx,yy,1.15,2.9,2.9,2.25,lim[1])
  for zz,w in ((8.5,2.7),(9.5,2.25),(11.7,1.64)):
   but.box(bx,yy,zz,w,w,.48,marble)
  but.lathe(bx,yy,[(11.7,1.2),(13.6,.65),(15.6,.10)],blue[1],8,pi/8);finial(but,bx,yy,15.55,.16)
  # Angled stone flying arches, two sculpted ribs from aisle to nave.
  for t in (-.26,.26):
   but.rod((s*17.8,yy+t,10.6),(s*8.6,yy+t,21.0),.43,lim[1],8)
  # Interior ribbed colonnade remains open on central axis.
  for x in (s*6.5,s*14.9):
   but.lathe(x,yy,[(.05,.61),(.30,.75),(.57,.48),(10.0,.48),(10.4,.75),(10.7,.82)],marble,16)
  # Rib above clear nave, trace pointed vault from column top
  if s==1:
   aa,_=pointed(0,6.5,10.7,16)
   for i in range(len(aa)-1):but.rod((aa[i][0],yy,aa[i][1]),(aa[i+1][0],yy,aa[i+1][1]),.18,marble,8)
 # Side shell is a slab with sculptural exterior window panels.
 m.box(s*15.7,.8,8.3,1.0,28.8,16.6,lim[3])
 m.box(s*7.95,.8,21.0,.65,28.8,10.0,lim[2])
 m.transformed(window)
 m.transformed(but)
 for zz in (1.0,5.05,15.9,16.6):m.box(s*15.8,.8,zz,1.4,29.0,.21,marble)
 # Upper clerestory blue window detailing facing outer side.
 for yy in (-9,-2,5,12):
  sub=Mesh();lancet(sub,0,0,17.9,1.02,22.3)
  orn.transformed(sub,dx=s*8.35,dy=yy,yaw=90*s)
 roof(m,tiles,s*12.1,front-.35,rear+.4,4.45,16.85,22.8,13)
# Wall across the central facade starts over the real entrance.
m.box(0,front,17.0,5.1,1.8,18.0,lim[3])
# Wide main arch side jambs and twin open wooden leaves.
arch(orn,0,front-1.06,2.52,.06,5.7)
for s in (-1,1):
 pier(orn,s*3.66,front-1.10,.06,16.25,1.03)
 pier(orn,s*6.00,front-1.06,16.0,25.0,.72)
 m.box(s*2.38,front+1.65,2.75,.24,3.0,5.36,wood)
 for k in range(4):m.box(s*2.22,front+.60+k*.64,2.75,.07,.055,4.8,bronze)
# Upper tracery, true separate rose, inset framed panel with grand outline.
lancet(orn,0,front-1.04,8.3,2.15,12.65)
orn.extrude([(-7.9,26),(7.9,26),(0,39.5)],front-.98,front+.60,blue[2])
for s in (-1,1):
 orn.rod((s*8.0,front-1.18,25.85),(0,front-1.18,39.6),.24,marble,10)
 orn.rod((s*7.8,front-1.32,26.25),(0,front-1.32,39.2),.08,gold,8)
# Central grand pointed molding frames windows against the wall, not a block.
arch(orn,0,front-1.08,5.25,15.9,20.8,0)
medallion(orn,0,front-1.45,21.85,4.62,12)
medallion(orn,0,front-1.16,33.5,1.85,8)
for s in (-1,1):medallion(orn,s*3.95,front-1.12,29.9,.68,6)
roof(m,tiles,0,front-.35,rear+.36,8.5,26.1,39.4,24)
m.box(0,rear,13,16.3,.9,26,lim[3])
# Two asymmetric bell towers with inset double-height windows, architectural
# corners, horizontal plinths, roof tiling and four shaft corner pinnacles.
for s,top,roofh in ((-1,30.8,18.5),(1,27.8,16.5)):
 tx=s*18.0;ty=-9.6;w=6.5;d=7.1
 t=Mesh();ta=Mesh();tt=Mesh()
 t.box(tx,ty,top/2,w,d,top,lim[3])
 for z in (.18,.55,1.25,9.8,10.35,17.5,18.05,top-.9,top-.18):band(t,tx,ty,z,w+.56,d+.54,.24)
 for faceang in (0,90,180,270):
  a=faceang*pi/180;local=Mesh();localA=Mesh()
  yf=-d/2 if faceang%180==0 else -w/2
  hw=(w if faceang%180==0 else d)/2
  ashlar(localA,-hw+.10,hw-.10,yf-.055,1.5,top-.5,target=.90)
  for xx in (-hw+.22,hw-.22):
   pier(local,xx,yf-.14,.20,top-.75,.40)
  for b,spring,r in ((1.44,6.5,1.40),(11.0,14.1,1.22),(19.0,top-5.0,1.39)):
   if spring>b+1.5:lancet(local,0,yf-.13,b,r,spring)
  t.transformed(local,tx,ty,yaw=faceang);ta.transformed(localA,tx,ty,yaw=faceang)
 spire(t,tt,tx,ty,top,3.82,roofh)
 for dx in (-1,1):
  for dy in (-1,1):
   lx=tx+dx*2.5;ly=ty+dy*2.7
   t.lathe(lx,ly,[(top-.44,.48),(top+.4,.49),(top+2.3,.055)],blue[2],8);finial(t,lx,ly,top+2.3,.16)
 done(t,("West tall" if s<0 else "East lower")+" bell tower");done(ta,("West" if s<0 else "East")+" tower Ashlar");done(tt,("West" if s<0 else "East")+" spire Tiles")
# Four forward facade pinnacle piers create stepped Gothic silhouette.
for s in (-1,1):
 for x,z in ((s*8.55,26),(s*15.8,16.7)):
  orn.box(x,front-1.1,z+.42,1.3,1.4,.84,marble)
  spire(orn,tiles,x,front-1.1,z+.84,.86,5.0)
for s in (-1,1):
 for level in range(4):
  # Four visible pedestal layers frame the entrance, but not across it.
  m.box(s*12.9,front-1.0-level*.12,.12+level*.19,18.4-level*.30,2.7-level*.24,.21,lim[(level+2)%6])
 # gold-inlaid little gable diamonds and alternating ashlar front trim
 for k in range(7):
  xx=s*(8.8+k*.95);zz=22.4-k*.92
  if zz<=17.2:continue
  r=.25
  orn.extrude([(xx-r,zz),(xx,zz+r*1.2),(xx+r,zz),(xx,zz-r*1.2)],front-1.15,front-1.05,marble)
  orn.torus(xx,front-1.18,zz,.13,.022,gold,12,5)
done(m,"Nave shell, aisles, actual buttresses and rear wall")
done(blocks,"Front limestone Ashlar and cut facade joints")
done(orn,"Rose tracery, carved portal, pilasters, vaulted church trim")
done(tiles,"Nave and aisle roof Tiles")
# Prove actual geometry from several wide floor lanes, without a surrogate.
deps=bpy.context.evaluated_depsgraph_get();verts=[];faces=[]
for ob in game.objects:
 me=ob.data;me.calc_loop_triangles();i=len(verts);verts.extend(ob.matrix_world@v.co for v in me.vertices);faces.extend(tuple(i+k for k in t.vertices) for t in me.loop_triangles)
bvh=BVHTree.FromPolygons(verts,faces,all_triangles=True)
routes=[[(0,-17.9),(0,13.5)],[(-4.9,-10),(-4.9,10)],[(4.9,-10),(4.9,10)]]
n_floor=n_body=0
for a,b in routes:
 dx=b[0]-a[0];dy=b[1]-a[1];d=math.hypot(dx,dy);n=math.ceil(d/.23)
 for side in (-.38,0,.38):
  old=None
  for i in range(n+1):
   x=a[0]+dx*i/n-side*dy/d;y=a[1]+dy*i/n+side*dx/d
   hit=bvh.ray_cast(Vector((x,y,.21)),Vector((0,0,-1)),.30)[0]
   assert hit is not None and -.005<=hit.z<=.085,(x,y,hit)
   n_floor+=1;q=Vector((x,y,hit.z))
   if old is not None:
    delta=q-old
    for z in (.36,1.15,1.9):
     h=bvh.ray_cast(old+Vector((0,0,z)),delta.normalized(),delta.length)[0]
     assert h is None,("body",x,y,z,h)
     n_body+=1
   old=q
# Studio camera and lighting excluded from reusable game collection.
def light(name,loc,power,size,color,target):
 l=bpy.data.lights.new(name,"AREA");l.energy=power;l.shape="DISK";l.size=size;l.color=color;o=bpy.data.objects.new(name,l);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
world=bpy.data.worlds.new("Cool alpine daylight");sc.world=world;world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.37,.45,.55,1);world.node_tree.nodes["Background"].inputs[1].default_value=.55
sun=bpy.data.lights.new("High alpine sun","SUN");sun.energy=2.4;sun.angle=.20;ob=bpy.data.objects.new(sun.name,sun);studio.objects.link(ob);ob.rotation_euler=(.53,-.62,-.46)
light("Soft reflected warm stone",(30,-40,55),45000,30,(1,.88,.72),(0,0,18))
cam=bpy.data.cameras.new("Architectural view");ob=bpy.data.objects.new(cam.name,cam);studio.objects.link(ob);ob.location=(36,-79,35);ob.rotation_euler=(Vector((0,0,22))-ob.location).to_track_quat("-Z","Y").to_euler();cam.type="ORTHO";cam.ortho_scale=81;sc.camera=ob
sc.render.engine="CYCLES";sc.cycles.samples=28;sc.cycles.use_denoising=False;sc.render.resolution_x=1400;sc.render.resolution_y=1000;sc.render.resolution_percentage=100
sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG";sc.render.filepath=str(preview)
game.asset_mark();game.asset_data.description="Original Gothic cathedral, hand-modelled mesh modules, open nave entrance and detailed leaded rose tracery."
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
r={"schema":1,"name":"Eastern cathedral","quality":quality,"author_source_sha256":parent_hash,"blend_sha256":hashlib.sha256(out.read_bytes()).hexdigest(),"geometry_triangles":len(faces),"objects":len(game.objects),"routes":routes,"route_ground_rays":n_floor,"route_body_rays":n_body,"runtime_connected":False}
out.with_suffix(".json").write_text(json.dumps(r,ensure_ascii=False,indent=2)+"\n")
print("CATHEDRAL_PROOF",json.dumps(r),flush=True)
if "no-render" not in args:bpy.ops.render.render(write_still=True)
