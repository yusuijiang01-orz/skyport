"""Original Skyport capital authoring scene. Layout and blocker geometry share
meter-scale data; building materials are source-owned. Not connected to runtime.
Run blender -b -t 6 --python tools/capital/build_capital.py -- <blend> <preview-dir>.
"""
import bpy, json, pathlib, sys, math, random, hashlib
from mathutils import Vector
from math import pi,cos,sin
root=pathlib.Path(__file__).resolve().parents[2];out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
d=json.loads((root/"Art/Town/Capital/layout.json").read_text());out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
random.seed(810)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Skyport | Capital blockout"
def coll(n):c=bpy.data.collections.new(n);sc.collection.children.link(c);return c
ground=coll("00 · Terrain and routes");city=coll("01 · City architecture");over=coll("02 · Open gate arch");studio=coll("PREVIEW ONLY")
def mat(n,h,rough=.62,metal=0):
 m=bpy.data.materials.new(n);m.use_nodes=True
 rgb=[int(h[k:k+2],16)/255 for k in (0,2,4)];lin=lambda x:x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
 b=m.node_tree.nodes["Principled BSDF"];b.inputs["Base Color"].default_value=(*[lin(x) for x in rgb],1);b.inputs["Roughness"].default_value=rough;b.inputs["Metallic"].default_value=metal;m.diffuse_color=(*rgb,1);return m
stone=[mat("Limestone "+str(i),c) for i,c in enumerate(["cfbd9d","d6c8aa","b9b5a2","e1d2b4","c5c4b2"])]
dark=mat("Weathered joint","807e71");trim=mat("Pale carved stone","eddebd");teal=mat("Blue enamel roof","325b70");teal2=mat("Blue glazed slate","456f80");gold=mat("Aged brass","bb9457",.42,.45);wood=mat("Oak","6b503b");glass=mat("Blue window recess","294859");paving=mat("Quay flagstone","b5b6a8");edge=mat("Road border","d2c7ae");green=mat("Market canopy","397e6d");red=mat("Smith canopy","a65342")
materials=stone+[dark,trim,teal,teal2,gold,wood,glass,paving,edge,green,red]
class MeshBuild:
 def __init__(self):self.v=[];self.f=[];self.m=[]
 def poly(self,v,f,m):
  k=len(self.v);self.v.extend(v);self.f.extend(tuple(k+i for i in t) for t in f);self.m.extend([materials.index(m)]*len(f))
 def cube(self,x,y,z,w,dep,h,m):
  if min(w,dep,h)<=0:return
  v=[(x+a*w/2,y+b*dep/2,z+c*h/2) for c in (-1,1) for b in (-1,1) for a in (-1,1)]
  self.poly(v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],m)
 def prism(self,points,y0,y1,m):
  n=len(points);v=[(x,y,z) for y in (y0,y1) for x,z in points]
  self.poly(v,[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],m)
 def cylinder(self,x,y,b,r1,r2,h,m,n=16):
  v=[(x+cos(i*2*pi/n)*r,y+sin(i*2*pi/n)*r,b+z) for r,z in [(r1,0),(r2,h)] for i in range(n)]
  self.poly(v,[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],m)
 def finish(self,n,c,loc=(0,0,0),yaw=0):
  me=bpy.data.meshes.new(n);me.from_pydata(self.v,[],self.f);me.update()
  for m in materials:me.materials.append(m)
  for p,i in zip(me.polygons,self.m):p.material_index=i
  o=bpy.data.objects.new(n,me);c.objects.link(o);o.location=loc;o.rotation_euler.z=yaw*pi/180;return o
def level(z):
 t=d["terrain"];return t["rise"]*max(0,min(1,(z-t["ramp_start_z"])/(t["ramp_end_z"]-t["ramp_start_z"])))
# Three continuous ground bands. The middle 20 m slopes 4 m.
g=MeshBuild()
for a,b in [(-62,8),(8,28),(28,68)]:
 y0=level(a);y1=level(b)
 g.poly([(-52,a,y0),(52,a,y0),(52,b,y1),(-52,b,y1)],[(0,1,2,3)],paving)
 # wide main avenue with finer flagstone bands; follow slope exactly
 for z in range(a,b,2):
  z1=min(z+1.93,b);h0=level(z)+.016;h1=level(z1)+.016
  for x in range(-8,8,2):
   q=x+1;g.poly([(x+.035,z+.025,h0),(x+1.96,z+.025,h0),(x+1.96,z1,h1),(x+.035,z1,h1)],[(0,1,2,3)],stone[(x+z)%len(stone)])
 for x in (-8.2,8.2):
  g.poly([(x-.17,a,y0+.025),(x+.17,a,y0+.025),(x+.17,b,y1+.025),(x-.17,b,y1+.025)],[(0,1,2,3)],edge)
# Explicit plaza paving and lateral routes. Keep them level with the terrain
# and independent from structures; added on the flat lower and upper terraces.
for xa,xb,za,zb in [(-22,22,-16,8),(-23,23,39,51)]:
 for z in range(za,zb,2):
  for x in range(xa,xb,2):
   if -8<=x<8:continue
   z1=min(z+1.96,zb);x1=min(x+1.96,xb)
   g.poly([(x+.03,z+.03,level(z)+.015),(x1,z+.03,level(z)+.015),(x1,z1,level(z)+.015),(x+.03,z1,level(z)+.015)],[(0,1,2,3)],stone[(x+z)%5])
g.finish("Terrain • 104 × 130m, broad rising avenue and two plazas",ground)
# Gate, hall and tower details share custom procedural modules.
def courses(m,w,dep,base,h):
 # shallow alternating masonry courses plus corner piers, no separate draw calls
 m.cube(0,0,base+h/2,w*.94,dep*.94,h,stone[1])
 for z in range(int(base+.8),int(base+h),2):
  m.cube(0,0,z,w*.97,dep*.97,.10,stone[2])
 for x in (-w*.43,w*.43):
  for y in (-dep*.43,dep*.43):
   m.cube(x,y,base+h/2,w*.09,dep*.09,h,trim)
 m.cube(0,0,base+.33,w,dep,.66,stone[0]);m.cube(0,0,base+h-.22,w,dep,.44,trim)
def window(m,x,y,h,w=1.0,tall=2.4):
 # stone arched panel on the front, visually deep dark inset
 m.prism([(x-w*.5,h),(x+w*.5,h),(x+w*.5,h+tall-w*.5),(x,h+tall),(x-w*.5,h+tall-w*.5)],y-.14,y+.04,trim)
 m.prism([(x-w*.38,h+.15),(x+w*.38,h+.15),(x+w*.38,h+tall-w*.57),(x,h+tall-.16),(x-w*.38,h+tall-w*.57)],y-.17,y-.145,glass)
 m.cube(x,y-.19,h+tall*.46,.08,.04,tall*.67,gold)
def tower(m,w,dep,h,roof=True):
 top=h-4 if roof else h-1.1;courses(m,w,dep,0,top)
 for y in [2.3,5.8,9.4,13]:
  if y+2.4<top:
   for x in [-w*.22,w*.22]:window(m,x,-dep*.48,y,1.12,2.65)
 if roof:
  m.cube(0,0,top-.1,w,dep,.5,trim)
  # eight-sided sloping observatory cap with ribbed bronze collar.
  m.cylinder(0,0,top,w*.52,w*.44,.48,gold,8);m.cylinder(0,0,top+.48,w*.47,.20,h-top-.9,teal,8)
  m.cylinder(0,0,h-.5,.12,.06,.5,gold,10)
 else:
  for x in (-w*.39,0,w*.39):
   for y in (-dep*.4,dep*.4):m.cube(x,y,top+.32,w*.19,dep*.13,.9,trim)
def roof(m,w,dep,h,peak):
 m.prism([(-w/2,h),(w/2,h),(w/2,h+.22),(0,h+peak),(-w/2,h+.22)],-dep/2,dep/2,teal)
 for i in range(1,7):
  x=(i/7)*w/2
  for sign in (-1,1):
   z=h+peak*(1-x/(w/2))
   m.cube(sign*x,0,z,.055,dep,.05,teal2)
def hall(m,w,dep,h,accent):
 # broad three-story guild/exchange facades; original distinct forms.
 top=h-3.0;courses(m,w,dep,0,top)
 for xx in [(-w*.38),(-w*.19),w*.19,w*.38]:
  for hz in (2.0,5.1):
   if hz+2.4<top:window(m,xx,-dep*.48,hz,1.2,2.5)
 for xx in [-w*.34,-w*.11,w*.11,w*.34]:
  m.cube(xx,-dep*.45,top*.48,.33,.72,top*.90,trim)
 m.prism([(-1.8,.3),(1.8,.3),(1.8,2.7),(0,4.4),(-1.8,2.7)],-dep*.5,-dep*.46,trim)
 m.prism([(-1.45,.3),(1.45,.3),(1.45,2.55),(0,3.8),(-1.45,2.55)],-dep*.51,-dep*.505,wood)
 m.cube(0,-dep*.52,1.65,.05,.04,2.7,gold)
 m.cube(0,-dep*.475,4.78,5.0,.42,.28,gold)
 m.cube(0,-dep*.475,5.15,4.9,.22,.35,accent)
 roof(m,w,dep,top,3)
# Load authentic modular buildings and fountain as reusable instances.
with bpy.data.libraries.load(str(root/"Art/Town/ModularHarbor/Harbor_Modules.blend"),link=False) as (src,dst):
 dst.collections=[n for n in src.collections if n.startswith("HK · ")]
kit={c.name.split(" · ",1)[1]:c for c in dst.collections}
with bpy.data.libraries.load(str(root/"Art/Town/CompassFountain/Compass_Fountain.blend"),link=False) as (src,dst):
 dst.collections=[next(n for n in src.collections if n=="GAME · Compass Fountain")]
fountain=dst.collections[0];fountain.instance_offset=(0,0,0)
recipe=json.loads((root/"Art/Town/ModularHarbor/Harbor_Modules.json").read_text())["modules"]
def inst(c,name,pos,yaw,scale):
 o=bpy.data.objects.new(name,None);city.objects.link(o);o.instance_type="COLLECTION";o.instance_collection=c;o.location=pos;o.rotation_euler.z=yaw*pi/180;o.scale=(scale,)*3;return o
def assemble(b,keys):
 x,z=b["x"],b["z"];yaw=b["yaw"];k=b["scale"];f=yaw*pi/180
 for key in keys:
  a=recipe[key]["original_anchor"]
  if key.startswith("Market_"):a=[a[0],a[1]+1.15,a[2]]
  xx=k*(a[0]*cos(f)-a[1]*sin(f));yy=k*(a[0]*sin(f)+a[1]*cos(f))
  inst(kit[key],b["id"]+" / "+key,(x+xx,z+yy,level(z)+k*a[2]),yaw,k)
# Only original objects; no placeholders masquerade as operational NPCs
for b in d["structures"]:
 t=b["type"];x,z,w,dep,h=[b[k] for k in ("x","z","w","d","h")]
 if t=="guild_module":
  assemble(b,[k for k in kit if not k.startswith("Market_") and not (b.get("variant") and k in ("CompassSign","Pennant_L","Pennant_R"))]);continue
 if t=="market_module":assemble(b,["Market_Awning","Market_Counter","Market_Produce"]);continue
 if t=="fountain":inst(fountain,b["id"],(x,z,level(z)),0,2.0);continue
 m=MeshBuild()
 if t in ("gate_tower","landmark_tower"):
  tower(m,w,dep,h)
  # ceremonial pennant relief on the tower face
  col=teal if t=="gate_tower" else red
  for xx in [-w*.23,w*.23]:
   m.prism([(xx-.55,h*.70),(xx+.55,h*.70),(xx+.55,h*.44),(xx,h*.39),(xx-.55,h*.44)],-dep*.475,-dep*.46,col)
   m.cube(xx,-dep*.48,h*.70,1.35,.14,.12,gold)
 elif t=="wall":
  # Repeated stone bays; tall side walls stepped to the same terrace elevations.
  count=max(1,int(max(w,dep)/4))
  if dep>w:
   for i in range(count):
    yy=-dep/2+(i+.5)*dep/count;hh=level(z+yy)-level(z)
    m.cube(0,yy,hh+h/2,w,dep/count,h,stone[i%4]);m.cube(0,yy,hh+h-.1,w,dep/count,.3,trim);m.cube(0,yy,hh+h+.35,w*.8,1,.8,trim)
  else:
   for i in range(count):
    xx=-w/2+(i+.5)*w/count;m.cube(xx,0,h/2,w/count,dep,h,stone[i%4]);m.cube(xx,0,h-.1,w/count,dep,.3,trim);m.cube(xx,0,h+.35,1,dep*.8,.8,trim)
 elif t=="hall":
  # yaw 90 rotates dimensions; choose local front width from global depth
  a={"green":green,"red":red,"blue":teal}[b["accent"]]
  hall(m,dep,w,h,a)
 elif t=="citadel":
  # Multi-tier central keep with sea-blue observatory spires, not an imported palace.
  courses(m,w,dep,0,12);courses(m,16,dep*.73,12,9)
  for sx in (-1,1):
   m.cylinder(sx*11.6,-.5,12,3.5,3.5,9,stone[1],12)
   m.cylinder(sx*11.6,-.5,21,3.6,3.6,.55,trim,12)
   m.cylinder(sx*11.6,-.5,21.55,3.6,.1,7.4,teal,12)
  m.cylinder(0,0,21,5.0,4.8,4.9,trim,12)
  m.cylinder(0,0,25.9,5.1,4.6,.55,gold,12)
  m.cylinder(0,0,26.45,4.6,.12,8.1,teal,12);m.cylinder(0,0,34.55,.10,.04,.45,gold,8)
  for xx in [-12,-8,-4,0,4,8,12]:
   window(m,xx,-dep*.48,5.2,1.45,3.6)
  for xx in [-5,0,5]:window(m,xx,-dep*.35,13.5,1.4,3.8)
  m.prism([(-3,0),(3,0),(3,4.1),(0,7.2),(-3,4.1)],-dep*.5,-dep*.46,trim)
  m.prism([(-2.5,.1),(2.5,.1),(2.5,4),(0,6.6),(-2.5,4)],-dep*.505,-dep*.5,teal)
 else:raise ValueError(t)
 m.finish(b["id"],city,(x,z,level(z)),b.get("yaw",0))
# Arch spans 12m horizontally, clear 8m at the sides. Never add a collider across it.
m=MeshBuild();dep=4.6
for i in range(17):
 a=i*pi/17;b=(i+1)*pi/17
 points=[(6*cos(a),8+6*sin(a)),(7.2*cos(a),8+7.2*sin(a)),(7.2*cos(b),8+7.2*sin(b)),(6*cos(b),8+6*sin(b))]
 m.prism(points,-dep/2,dep/2,stone[i%5])
m.cube(0,0,15.45,14.2,dep,1.0,trim);m.cube(0,0,16.2,14.5,dep,0.7,stone[2])
for x in [-6,-3,0,3,6]:m.cube(x,0,17,1.35,dep*.94,1.1,trim)
# Real open arch, bronze navigation insignia at crown.
m.cylinder(0,0,16.7,.8,.5,.75,gold,12)
m.finish("Open main gate • 12m × 8m minimum passage",over,(0,-36,0))
# Visual landmark scale markers, deliberately excluded from authored collision.
marker=MeshBuild();marker.cylinder(0,-56,0,.22,.22,1.45,teal,10);marker.cylinder(0,-56,1.45,.20,.10,.35,gold,10);marker.finish("1.8 m scale reference (not player model)",studio)
def light(name,loc,power,color,size):
 a=bpy.data.lights.new(name,"AREA");a.energy=power;a.color=color;a.shape="DISK";a.size=size
 o=bpy.data.objects.new(name,a);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,0))-o.location).to_track_quat("-Z","Y").to_euler()
sun=bpy.data.lights.new("Harbor afternoon","SUN");sun.energy=2.2;sun.angle=.12;sun.color=(1,.85,.66);o=bpy.data.objects.new("Harbor afternoon",sun);studio.objects.link(o);o.rotation_euler=(math.radians(26),math.radians(-36),math.radians(-26))
world=bpy.data.worlds.new("Aerial blue");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.24,.37,.49,1);world.node_tree.nodes["Background"].inputs[1].default_value=.85;sc.world=world
def camera(name,loc,target,lens,ortho=None):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.lens=lens;d.clip_end=600
 if ortho:d.type="ORTHO";d.ortho_scale=ortho
 return o
entry=camera("Arrival bridge at human scale",(-3.8,-55,2.6),(0,-10,11),24)
overview=camera("All district layout",(71,-105,98),(0,3,10),34,186)
plaza=camera("Central avenue",(13,-19,2.8),(0,54,19),26)
sc.render.engine="CYCLES";sc.cycles.samples=28;sc.cycles.use_denoising=False;sc.render.resolution_x=1600;sc.render.resolution_y=1000;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
sc.camera=entry
# Verify all expected structure instances exist; tally source model triangles from
# actual evaluated geometry rather than multiplying a rough estimate.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();tri=0;objects=0
for i in deps.object_instances:
 if i.object.type=="MESH":
  me=i.object.to_mesh();me.calc_loop_triangles();tri+=len(me.loop_triangles);objects+=1;i.object.to_mesh_clear()
assert tri>70000 and len(city.objects)>=len(d["structures"])
report={"layout_sha256":hashlib.sha256((root/"Art/Town/Capital/layout.json").read_bytes()).hexdigest(),"evaluated_mesh_instances":objects,"triangles_including_preview":tri,"structures":len(d["structures"]),"height_m":39,"dimensions_m":[104,130],"runtime_connected":False}
print("CAPITAL_MODEL",json.dumps(report),flush=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest()
out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for cam,name in [(entry,"Capital_Gate.png"),(overview,"Capital_Overview.png"),(plaza,"Capital_Avenue.png")]:
 sc.camera=cam;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
