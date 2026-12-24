"""Author four circular watchtowers, dressed curtain walls and a truly open
city gateway using the original Skyport Grand Capital art direction.
blender -b -t 6 --python tools/grand-capital/build_city_gate.py -- <gate.blend> <preview-dir>
"""
import bpy, pathlib, sys, math, json, hashlib, random
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True);random.seed(93)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Grand Capital | Southern Gate"
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
basalt=material("Blue-grey ashlar foundations","7791a4",noise=.14)
iron=material("Blackened forged hinges","344958",.48,.48)
oak=material("Weathered portcullis oak","685340",noise=.19)
relief=material("Pale carved limestone","eae4da",.56,noise=.11)
paving=material("Courtyard pale stone","acb7be",noise=.14)
def group(name,parent=None,asset=False):
 c=bpy.data.collections.new(name);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · City gate architecture");studio=group("PREVIEW ONLY")
def module(n):return group(n,game,True)
def ring_segment(m,x,y,r0,r1,z0,z1,a,b,mat):
 v=[(x+r*cos(t),y+r*sin(t),z) for z in (z0,z1) for r in (r0,r1) for t in (a,b)]
 m.add(v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],mat)
def radius(z,r):
 return r*(1.0-.075*max(0,min(1,(z-1.0)/14.5)))
def brick_course(m,x,r,z0,z1,i,n=24):
 # Raised stone voussoirs around true cylindrical wall, staggered joints.
 for j in range(n):
  phase=(.5 if i%2 else 0);a=2*pi*(j+phase+.025)/n;b=2*pi*(j+1+phase-.025)/n;rr=radius((z0+z1)/2,r)
  ring_segment(m,x,0,rr-.045,rr+.035,z0,z1,a,b,stone[(i*3+j*5)%len(stone)])
def semicircle_band(m,x,y,spring,r0,r1,depth,n,mats,gap=.012):
 for i in range(n):
  a=(i+gap)*pi/n;b=(i+1-gap)*pi/n
  pts=[(x+r0*cos(a),spring+r0*sin(a)),(x+r1*cos(a),spring+r1*sin(a)),(x+r1*cos(b),spring+r1*sin(b)),(x+r0*cos(b),spring+r0*sin(b))]
  m.extrude(pts,y-depth/2,y+depth/2,mats[i%len(mats)] if isinstance(mats,list) else mats)
def lancet_panel(m,x,y,b,w,h):
 # Gothic slit recess, layered white stone and thin golden inner relief.
 a=w*.5;spring=b+h-a*sqrt(3)
 right=[(x-a+2*a*cos(pi*i/3/14),spring+2*a*sin(pi*i/3/14)) for i in range(15)]
 left=[(2*x-x0,z) for x0,z in right]
 pts=[(x-a,b),(x+a,b)]+right+list(reversed(left))[1:]
 m.extrude(pts,y-.07,y+.03,deep)
 for side in (-1,1):
  for j in range(14):
   t0=j*pi/42;t1=(j+1)*pi/42
   v=[(x+side*(-rr+2*rr*cos(t)),spring+2*rr*sin(t)) for rr,t in [(a,t0),(a+.13,t0),(a+.13,t1),(a,t1)]]
   m.extrude(v,y-.15,y-.04,marble)
  m.box(x+side*(a+.065),y-.05,(b+spring)/2,.13,.18,spring-b,marble)
  m.box(x+side*a,y-.17,(b+spring)/2,.045,.06,spring-b,gold)
 m.box(x,y-.10,b-.065,w+.24,.27,.13,marble);m.box(x,y-.12,b+(h-.25)/2,.065,.06,h-.25,gold)
def tower(x,r,inner=False):
 c=module(("Inner" if inner else "Outer")+(" west tower" if x<0 else " east tower"))
 m=Mesh()
 h=17.4 if inner else 17.6;floor=h+.82
 # Plinth and tapered cylindrical structural wall. A real core remains
 # underneath the individual stone joint pieces.
 m.lathe(x,0,[(0,r+.45),(.37,r+.45),(.51,r+.35),(.92,r+.35),(1.12,r+.23),(1.82,r+.18),(2.13,r+.01)],marble,36)
 m.lathe(x,0,[(.93,r+.32),(2.00,r+.13)],basalt,36)
 m.lathe(x,0,[(2.00,r+.14),(2.14,r+.14),(2.24,r+.05)],gold,36)
 m.lathe(x,0,[(2.24,radius(2.24,r)-.06),(15.4,radius(15.4,r)-.06),(h,r*.98)],stone[2],36)
 n=20 if inner else 30
 for i in range(20):
  z0=2.27+i*.65;z1=min(15.39,z0+.61)
  if z1>z0:brick_course(m,x,r,z0,z1,i,n)
 for z,rr in [(2.24,radius(2.24,r)+.09),(10.5,radius(10.5,r)+.027),(14.9,radius(14.9,r)+.16)]:
  m.lathe(x,0,[(z-.08,rr),(z+.08,rr)],gold if z!=10.5 else marble,36)
 # Corbels and actual three-layer overhanging crown.
 m.lathe(x,0,[(15.20,r*.94),(15.48,r*1.02),(15.67,r*1.05),(16.45,r*1.05),(16.7,r*1.07),(16.95,r*1.07)],stone[1],36)
 for i in range(20 if inner else 28):
  a=2*pi*i/(20 if inner else 28);w=.13 if inner else .095
  ring_segment(m,x,0,r*.94,r*1.11,15.52,16.45,a-w,a+w,marble)
 m.lathe(x,0,[(16.55,r*1.10),(16.73,r*1.11),(16.91,r*1.10),(17.04,r*1.08)],marble,36)
 m.lathe(x,0,[(17.04,r*1.08),(17.18,r*1.08)],gold,36)
 m.cylinder(x,0,17.18,r*1.07,floor-17.18,stone[2],36)
 # Open crenelated parapet. Alternating gaps reveal actual walk surface.
 count=16 if inner else 24
 for i in range(count):
  a=2*pi*i/count;b=2*pi*(i+1)/count
  ring_segment(m,x,0,r*.88,r*1.08,floor,floor+.78,a,b,stone[(i+1)%5])
  if i%2==0:
   ring_segment(m,x,0,r*.87,r*1.10,floor+.78,floor+1.70,a+.025,b-.025,stone[i%5])
   ring_segment(m,x,0,r*.855,r*1.115,floor+1.70,floor+1.85,a+.015,b-.015,marble)
 # Front decorative shield/lancet and strategic slits in the upper shaft.
 if inner:
  front=Mesh();lancet_panel(front,0,-r*.97,3.3,1.27,7.3)
  # Diamond plinth inset and two long fine columns create ceremony.
  for s in (-1,1):
   front.rod((s*1.04,-r,2.25),(s*1.04,-r,11.2),.14,marble)
   front.rod((s*1.13,-r-.04,2.35),(s*1.13,-r-.04,11),.046,gold)
  front.extrude([(-.7,2.85),(0,3.32),(.7,2.85),(0,2.40)],-r-.18,-r-.06,gold)
  front.extrude([(-.39,2.85),(0,3.11),(.39,2.85),(0,2.59)],-r-.20,-r-.185,azure)
  for direction in (0,180):m.transformed(front,x,0,0,direction)
 else:
  for direction in (0,90,180,270):
   p=Mesh();lancet_panel(p,0,-r*.925,11.6,.63,2.15);m.transformed(p,x,0,0,direction)
 m.finish("Dressed circular masonry / open crenellations",c,.012)
# World's scale: 76m allocation. Towers' actual maximum is under 38m.
for sx in (-1,1):tower(sx*31.15,5.70);tower(sx*9.45,3.30,True)
def wall(s):
 c=module("Curtain wall west" if s<0 else "Curtain wall east");m=Mesh()
 x0=12.0;x1=27.3;xx=(x0+x1)/2*s;w=x1-x0;d=5.8;h=11.8
 m.box(xx,0,h/2,w,d*.93,h,stone[1]);m.box(xx,0,.35,w,d+.28,.7,marble);m.box(xx,0,1.32,w,d+.10,1.16,basalt);m.box(xx,0,2.01,w,d+.20,.19,gold)
 for face in (-1,1):
  for row in range(17):
   z=.78+row*.62
   # stagger actual masonry rows; never go beyond wall envelope.
   nx=15;step=w/nx
   for j in range(nx+1):
    a=max(x0,x0+j*step-(.5*step if row%2 else 0));b=min(x1,x0+(j+1)*step-(.5*step if row%2 else 0))
    if b-a<.025:continue
    m.box(s*(a+b)/2,face*d*.470,z,b-a-.023,.17,.584,basalt if row<2 else stone[(row+j*4)%5])
  m.box(xx,face*d*.465,8.9,w,.26,.15,gold)
 # Crenels on both sides, genuine accessible-width parapet deck.
 m.box(xx,0,h+.12,w,d+.14,.32,marble)
 for face in (-1,1):
  m.box(xx,face*(d/2-.18),h+.6,w,.52,.75,stone[2])
  for j in range(11):
   x=s*(x0+.85+j*(w-1.70)/10)
   m.box(x,face*(d/2-.18),h+1.49,1.0,.61,1.05,stone[(j+2)%5])
   m.box(x,face*(d/2-.18),h+2.04,1.12,.68,.12,marble)
 # Rear wall-side stairs join a higher tower walkway. Actual individual risers.
 for j in range(14):
  h0=11.98+.18*(j+1)
  x=s*(16.5+.31*j)
  m.box(x,2.03,(11.98+h0)*.5,.34,1.55,h0-11.98,stone[(j+1)%5])
  m.box(x,2.03,h0-.02,.35,1.57,.04,marble)
 m.finish("Dressed curtain wall with crown walk and stairs",c,.012)
wall(-1);wall(1)
# Open portal actual opening: clear width 11.0m, spring height 6.7m.
c=module("Central gatehouse and open arch");m=Mesh()
spring=6.7;r0=5.5;r1=6.95
for side in (-1,1):
 m.box(side*6.70,0,3.35,2.4,6.8,6.7,stone[1])
 m.box(side*6.08,0,.32,1.15,7.0,.64,marble)
 for face in (-1,1):
  y=face*3.38
  m.box(side*5.82,y,3.55,.44,.30,6.26,marble);m.box(side*5.61,y+face*.12,3.55,.105,.18,6.12,gold)
  m.box(side*6.70,y,6.7,2.35,.38,.22,marble)
# Main arch structural wedges, inset gold and pale blocks on both faces.
semicircle_band(m,0,0,spring,r0,r1,6.65,24,stone)
for face in (-1,1):
 y=face*3.45
 semicircle_band(m,0,y,spring,r0,r0+.16,.32,24,marble)
 semicircle_band(m,0,y+face*.17,spring,r0+.16,r0+.22,.15,24,gold)
 semicircle_band(m,0,y,spring,r0+.22,r0+.94,.31,24,stone)
 semicircle_band(m,0,y+face*.17,spring,r0+.96,r0+1.09,.15,24,marble)
 # outer shoulder stone carefully fills between arch top radius and horizontal band.
for i in range(24):
 a=i*pi/24;b=(i+1)*pi/24
 pts=[(r1*cos(a),spring+r1*sin(a)),(r1*cos(b),spring+r1*sin(b)),(r1*cos(b),15.3),(r1*cos(a),15.3)]
 m.extrude(pts,-3.26,3.26,stone[i%5])
m.box(0,0,16.37,15.30,6.55,2.14,stone[1]);m.box(0,0,17.55,15.4,6.65,.30,marble)
# The central arch shoulders use the same irregular masonry language as the
# towers. Add raised facing courses only outside the arch's outer radius.
for face in (-1,1):
 for row in range(17):
  low=7.0+row*.61;high=min(17.41,low+.56)
  if high<=low:continue
  edge=sqrt(max(0,r1*r1-(low-spring)*(low-spring)))+.10 if low<spring+r1 else 0
  for side in (-1,1):
   for j in range(9):
    a=max(edge,j*.85+(.34 if row%2 else 0));b=min(7.63,(j+1)*.85+(.34 if row%2 else 0))
    if b-a<.07:continue
    m.box(side*(a+b)/2,face*3.32,(low+high)/2,b-a-.025,.125,high-low,stone[(j*3+row+side)%5])
 # Substantial molded crown above dressed central wall.
 m.box(0,face*3.37,17.44,15.45,.16,.13,gold)
for face in (-1,1):
 m.box(0,face*3.0,18.10,15.45,.6,.95,stone[2])
 for i in range(9):
  x=-6.8+i*1.7;m.box(x,face*3.0,19.06,1.02,.64,.90,stone[i%5]);m.box(x,face*3.0,19.56,1.1,.72,.10,marble)
 # Actual large keystone stands proud of entry arch.
 y=face*3.72;pts=[(-.48,12.54),(0,13.12),(.48,12.54),(0,11.98)]
 m.extrude(pts,y-.12,y+.12,gold)
# Broad stone threshold, 20cm tall axes remain clear. Doors stowed open
# along side jambs so an actual human-width corridor exists.
m.box(0,0,-.075,11.0,7.95,.15,stone[2])
for s in (-1,1):
 # fully open timber doors are not mesh geometry across the passage.
 m.box(s*5.45,0,3.12,.17,5.35,5.73,oak)
 for j in range(8):m.box(s*5.33,-2.30+j*.64,3.12,.09,.06,5.68,shade)
 for z in (1.2,3.1,5.1):
  m.box(s*5.30,0,z,.09,5.32,.17,iron)
  for j in range(6):m.cylinder(s*5.22,-2.3+j*.92,z-.045,.053,.09,gold,6)
m.finish("Actual tunnel aperture / stone arch / open oak leaves",c,.012)
# Original winged crest: sculptural silhouette made out of individual
# tapered feather relief prisms, layered robe and small head.
c=module("Winged capital crest");m=Mesh()
def ellipsoid(m,x,y,z,rx,ry,rz,mat,n=14,k=7):
 v=[(x+rx*sin(pi*j/k)*cos(2*pi*i/n),y+ry*sin(pi*j/k)*sin(2*pi*i/n),z+rz*cos(pi*j/k)) for j in range(k+1) for i in range(n)]
 f=[]
 for j in range(k):
  for i in range(n):a=j*n+i;b=j*n+(i+1)%n;f.append((a,b,b+n,a+n))
 m.add(v,f,mat)
def feather(m,x0,z0,x1,z1,w,y0,y1,mat):
 # Tapered carved feather silhouette with a shallow central ridge.
 dx=x1-x0;dz=z1-z0;l=sqrt(dx*dx+dz*dz);ux,uz=dx/l,dz/l;vx,vz=-uz,ux
 pts=[(x0,z0),(x0+dx*.28+vx*w*.5,z0+dz*.28+vz*w*.5),(x0+dx*.78+vx*w*.29,z0+dz*.78+vz*w*.29),(x1,z1),(x0+dx*.77-vx*w*.24,z0+dz*.77-vz*w*.24),(x0+dx*.22-vx*w*.34,z0+dz*.22-vz*w*.34)]
 m.extrude(pts,y0,y1,mat)
 m.rod((x0+dx*.12,y0-.025,z0+dz*.12),(x0+dx*.91,y0-.025,z0+dz*.91),.025,marble,5)
# Front stone shield with sculpted angel wings on dark slate blue backing.
p=Mesh()
p.box(0,-.12,0,5.10,.30,4.38,marble);p.box(0,-.30,0,4.74,.12,4.04,azure)
p.box(0,-.385,2.04,5.1,.16,.16,gold);p.box(0,-.385,-2.04,5.1,.16,.16,gold)
for side in (-1,1):
 p.box(side*2.49,-.385,0,.14,.16,4.2,gold)
 p.rod((side*2.30,-.47,-1.85),(side*2.30,-.47,1.82),.09,marble)
 for z0 in (-1.70,1.72):
  x0=side*2.02
  p.extrude([(x0,z0+.18),(x0+.17,z0),(x0,z0-.18),(x0-.17,z0)],-.52,-.39,bright)
# Stylized draped figure, hand-carved rather than a pasted emblem.
p.extrude([(-.35,.70),(.35,.70),(.28,.17),(.54,-1.34),(0,-1.74),(-.51,-1.30),(-.25,.15)],-.57,-.37,relief)
p.extrude([(-.14,.58),(.06,.52),(.18,-.92),(-.08,-1.58),(-.26,-1.33),(-.06,-.4)],-.62,-.56,marble)
p.extrude([(.1,.65),(.27,.48),(.46,-1.21),(.25,-1.51),(.08,-.64)],-.62,-.56,marble)
ellipsoid(p,0,-.53,.96,.27,.21,.32,relief)
p.ring(0,-.55,1.02,.33,.41,.065,bright,32)
# Arms and wing vanes, laid in overlapping tiers.
for s in (-1,1):
 p.rod((s*.26,-.56,.55),(s*.58,-.57,.18),.12,relief,9);p.rod((s*.58,-.57,.18),(s*.94,-.58,.52),.09,relief,9)
 for tier in range(2):
  for j in range(7):
   x0=s*(.31+.105*j+.05*tier);z0=.43-.095*j-.16*tier
   x1=s*(1.17+.18*j-.08*tier);z1=1.63-.24*j-.11*tier
   feather(p,x0,z0,x1,z1,.28 if tier==0 else .23,-.45-.08*tier,-.36-.08*tier,relief if (j+tier)%2==0 else stone[2])
 # shoulder overlay in two pieces covers roots
 p.extrude([(s*.26,.52),(s*.69,.64),(s*1.11,.95),(s*.96,.42),(s*.46,.12)],-.60,-.53,marble)
# Tiny top compass glyph, independent original form.
p.extrude([(0,2.28),(.25,2.00),(0,1.77),(-.25,2.00)],-.55,-.39,bright)
m.transformed(p,0,-3.65,15.8,0)
m.transformed(p,0,3.65,15.8,180)
m.finish("Angel silhouette and gold-framed stone relief",c,.007)
# Preview studio and player-scale marker, excluded from native exports.
g=Mesh();g.box(0,0,-.13,250,250,.22,paving);g.finish("Skyport stone studio",studio)
mk=Mesh();mk.cylinder(0,-11,0,.20,1.39,deep,12);mk.cylinder(0,-11,1.39,.18,.35,azure,12);mk.finish("1.74m scale mannequin (preview only)",studio)
sun=bpy.data.lights.new("Harbor soft sun","SUN");sun.energy=2.2;sun.angle=.13;sun.color=(1,.90,.78);o=bpy.data.objects.new("Harbor soft sun",sun);studio.objects.link(o);o.rotation_euler=(.52,-.6,-.25)
def area(n,loc,power,c,size):
 d=bpy.data.lights.new(n,"AREA");d.energy=power;d.color=c;d.shape="DISK";d.size=size;o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,8))-o.location).to_track_quat("-Z","Y").to_euler()
area("Cool reflection",(43,-42,34),12500,(.69,.84,1),35);area("Golden rim",(-40,35,30),16000,(1,.85,.7),30)
world=bpy.data.worlds.new("Mountain capital sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.32,.43,.56,1);world.node_tree.nodes["Background"].inputs[1].default_value=.67;sc.world=world
def camera(name,loc,target,scale):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;return o
front=camera("Three-quarter city entrance",(43,-106,28),(0,0,10),84);elev=camera("Front architecture",(0,-110,11),(0,0,10.4),83.5);detail=camera("Open arch and angel emblem",(-13,-56,15),(0,-1,10.5),34)
sc.camera=front;sc.render.engine="CYCLES";sc.cycles.samples=36;sc.cycles.use_denoising=False;sc.render.resolution_x=1920;sc.render.resolution_y=1100;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
# Actual evaluated geometry: bounds & opening BVH test on every authored solid.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();vertices=[];tri=[];stats={};bounds=[[1e9,-1e9] for _ in range(3)]
for c in game.children:
 count=0
 for ob in c.objects:
  e=ob.evaluated_get(deps);me=e.to_mesh();me.calc_loop_triangles();n=len(vertices);vs=[ob.matrix_world@v.co for v in me.vertices];vertices+=vs
  for t in me.loop_triangles:tri.append(tuple(n+i for i in t.vertices))
  for v in vs:
   for i in range(3):bounds[i][0]=min(bounds[i][0],v[i]);bounds[i][1]=max(bounds[i][1],v[i])
  count+=len(me.loop_triangles);e.to_mesh_clear()
 stats[c.name]={"triangles":count,"objects":len(c.objects)}
bvh=BVHTree.FromPolygons(vertices,tri,all_triangles=True);rays=0
for x in [-4.8,-4,-3,-2,-1,0,1,2,3,4,4.8]:
 for z in [.20,.7,1.3,1.8,2.5,3.5,4.5,5.5,6.5,7.3]:
  ray=bvh.ray_cast(Vector((x,-9.0,z)),Vector((0,1,0)),18)[0];assert ray is None,(x,z,ray);rays+=1
assert all(max(abs(v) for v in b)<=l for b,l in zip(bounds,[38,9,21])),bounds
assert len(stats)==8 and sum(x["triangles"] for x in stats.values())>30000
report={"module_count":len(stats),"modules":stats,"triangles":sum(x["triangles"] for x in stats.values()),"bounds_blender_m":bounds,"clear_passage_rays":rays,"tested_passage_width_m":9.6,"tested_passage_height_m":7.3,"runtime_connected":False}
print("GATE_VERIFIED",json.dumps(report),flush=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for cam,name in [(front,"City_Gate_Perspective.png"),(detail,"City_Gate_Arch_Detail.png"),(elev,"City_Gate_Elevation.png")]:
 sc.camera=cam;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
