"""Original Skyport adventurer guild exterior; matches the existing cottage's placement.
Blender editable source plus SKF1 native Unity static mesh, without preview set.
"""
import bpy,math,struct,random,sys,pathlib,json
from mathutils import Vector
from math import pi,cos,sin
random.seed(27)
bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
for c in list(bpy.data.collections):
 if c.name!="Collection":bpy.data.collections.remove(c)
scene=bpy.context.scene
game=bpy.data.collections.new("GAME · Adventurer Guild");scene.collection.children.link(game)
preview=bpy.data.collections.new("PREVIEW ONLY");scene.collection.children.link(preview)
blend,asset,img=map(pathlib.Path,sys.argv[sys.argv.index("--")+1:])
def lin(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def mat(name,h,metal=0,rough=.60):
 m=bpy.data.materials.new(name);m.use_nodes=True;rgb=tuple(int(h[i:i+2],16) for i in (0,2,4));m["game_rgb"]=rgb
 bs=m.node_tree.nodes.get("Principled BSDF");bs.inputs["Base Color"].default_value=tuple(lin(x/255) for x in rgb)+(1,)
 bs.inputs["Metallic"].default_value=metal;bs.inputs["Roughness"].default_value=rough;return m
plaster=mat("Warm lime plaster","e0ceac");ash=mat("Light limestone","d6c2a2")
stone=[mat("Foundation stone "+str(i),h) for i,h in enumerate(["8c9b97","a3a69a","b4b6a5","a4a195"])]
wood=mat("Carved oak","735539");gold=mat("Gilded signwork","d4ae6e",.58,.38);dark=mat("Deep walnut","514438");woodLight=mat("Oak trim","947052")
teal=mat("Marine blue door","376b70",0,.47);tealEdge=mat("Weathered teal","6c9d9c")
glass=mat("Blue-gray window glazing","799ba6",.1,.33);banner=mat("Heraldic cloth","285c70",0,.82);ivory=mat("Pale embroidery","eddbc0",0,.75)
tiles=[mat("Glazed slate "+str(i),h,0,.62) for i,h in enumerate(["355366","405e70","4e6976","536d79","47616d"])]
bronze=mat("Aged bronze fittings","9d7950",.58,.42);lamp=mat("Amber lantern glass","f6d79a",.1,.28)
def link(o,coll=game):
 for c in list(o.users_collection):c.objects.unlink(o)
 coll.objects.link(o);return o
def box(name,p,d,m,bevel=.02,rot=(0,0,0),coll=game):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p,rotation=rot);o=link(bpy.context.object,coll);o.name=name;o.dimensions=d;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.data.materials.append(m)
 if bevel:mod=o.modifiers.new("Rounded edge","BEVEL");mod.width=bevel;mod.segments=1
 return o
def mesh(name,v,f,m,coll=game):
 d=bpy.data.meshes.new(name);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(name,d);coll.objects.link(o);o.data.materials.append(m);return o
def prism(name,pts,y0,y1,m):
 n=len(pts);v=[(x,y,z) for y in (y0,y1) for x,z in pts]
 f=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 return mesh(name,v,f,m)
def beam(name,a,b,w,m,coll=game):
 a,b=Vector(a),Vector(b);v=b-a;o=box(name,(a+b)/2,(w,w,v.length),m,.008,coll=coll);o.rotation_euler=v.to_track_quat("Z","Y").to_euler();return o
def ico(name,p,r,m,scale=(1,1,1)):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=r,location=p);o=link(bpy.context.object);o.name=name;o.scale=scale;o.data.materials.append(m);return o
def ring(name,center,r,w,m):
 x,y,z=center;v=[]
 for depth in (-.022,.022):
  for rr in (r-w,r):
   v += [(x+rr*cos(2*pi*i/40),y+depth,z+rr*sin(2*pi*i/40)) for i in range(40)]
 faces=[]
 for k in range(40):
  j=(k+1)%40
  faces += [(k,j,j+40,k+40),(k+80,k+120,j+120,j+80),(k,k+80,j+80,j),(k+40,j+40,j+120,k+120)]
 return mesh(name,v,faces,m)
# same 6 x 4.8 meter building core and existing lower silhouette
box("Solid guild walls",(0,0,1.70),(5.92,4.72,3.36),plaster,.035)
box("Foundation course",(0,0,.26),(6.10,4.86,.47),ash,.025)
for j in range(2):
 for i in range(11):
  x=-2.68+i*.535+(j%2)*.05
  for side in (-1,1):
   box("Masonry ashlar",(x,side*2.44,.125+j*.23),(.51,.10,.21),stone[(i+j)%4],.016)
 for i in range(8):
  y=-2.10+i*.60
  for side in (-1,1):
   box("Side masonry ashlar",(side*3.04,y,.124+j*.23),(.09,.58,.21),stone[(i+j+2)%4],.016)
# Half-timber facade, carved lintel and timber joints.
for side in (-1,1):
 y=side*2.42
 for x in (-2.90,-1.12,1.12,2.90):
  box("Carved facade post",(x,y,1.88),(.15,.16,2.71),wood,.016)
 for z in (.55,3.12):
  box("Horizontal timber rail",(0,y,z),(6.03,.17,.145),wood,.012)
 for x in (-2.65,2.65):
  beam("Diagonal braces",(x,y,2.78),(x*.54,y,3.12),.11,woodLight)
 x=side*2.99
 for y in (-2.23,-.74,.74,2.23):
  box("Side timber post",(x,y,1.88),(.16,.15,2.71),wood,.012)
 for z in (.55,3.12):box("Side timber rail",(x,0,z),(.17,4.83,.145),wood,.012)
 # plaster panel diagonals on the exposed sides
 beam("Side frame diagonal",(x,-2.15,.62),(x,-.80,1.54),.12,woodLight)
 beam("Side frame diagonal",(x,2.15,.62),(x,.80,1.54),.12,woodLight)
# Front arched double timber door. Decorative stone surround is real geometry.
for s in (-1,1):
 box("Arched stone pilaster",(s*.91,-2.54,1.045),(.22,.29,1.78),ash,.024)
 box("Stone pilaster foot",(s*.91,-2.57,.17),(.29,.34,.22),stone[1],.02)
 # inner panel supports arch, wooden door leaves symmetric.
 pts=[(0,.16),(s*.77,.16),(s*.77,1.87),(s*.69,2.13),(s*.53,2.31),(s*.31,2.42),(0,2.46)]
 prism("Guild door leaf",pts,-2.665,-2.48,teal)
 for j in range(4):
  x=s*(.095+j*.18)
  z=2.35-.11*j
  box("Door raised plank",(x,-2.68,1.18),(.055,.045,2.04-.08*j),tealEdge,.009)
 box("Door cross bar",(s*.38,-2.70,.82),(.72,.065,.13),wood,.01)
 box("Door mid rail",(s*.38,-2.70,1.65),(.72,.065,.13),wood,.01)
 ico("Door knob",(s*.12,-2.755,1.17),.047,gold,(1,.65,1))
for i in range(13):
 a=i*pi/13;b=(i+1)*pi/13;inner=.79;outer=1.015;zc=1.83
 pts=[(inner*cos(a),zc+inner*sin(a)),(outer*cos(a),zc+outer*sin(a)),(outer*cos(b),zc+outer*sin(b)),(inner*cos(b),zc+inner*sin(b))]
 o=prism("Cut voussoir "+str(i),pts,-2.72,-2.44,ash if i%2 else stone[1])
 bevel=o.modifiers.new("Worn edges","BEVEL");bevel.width=.013;bevel.segments=1
box("Keystone crest",(0,-2.745,2.79),(.22,.13,.25),gold,.019)
for i,(y,h,d) in enumerate([(-2.73,.18,.26),(-2.91,.12,.24),(-3.075,.06,.17)]):
 box("Stone entrance step",(0,y,h/2),(2.02-i*.12,d,h),stone[1],.014)
# Windows positioned for runtime emission overlay; windows intentionally
# have accurate frame dimensions and separate material preview.
for side in (-1,1):
 x=side*1.99
 box("Window carved timber surround",(x,-2.48,1.83),(1.07,.16,1.32),wood,.022)
 box("Inset blue glazing",(x,-2.58,1.83),(.84,.055,1.09),glass,.012)
 box("Central mullion",(x,-2.622,1.83),(.052,.055,1.13),wood,.007)
 box("Horizontal mullion",(x,-2.622,1.83),(.86,.055,.052),wood,.007)
 box("Window sill",(x,-2.67,1.20),(1.17,.30,.115),ash,.019)
 for a in (-1,1):box("Teal folding shutter",(x+a*.62,-2.57,1.83),(.21,.12,1.20),teal,.014)
 # Ember lantern by entry.
 bx=side*1.24
 beam("Lantern bracket",(bx,-2.45,2.31),(bx,-2.81,2.31),.035,bronze)
 beam("Lantern hook",(bx,-2.8,2.31),(bx,-2.8,2.16),.027,bronze)
 box("Lantern pane",(bx,-2.80,2.0),(.18,.18,.24),lamp,.012)
 for z in (1.85,2.14):box("Lantern bronze cap",(bx,-2.8,z),(.24,.24,.06),bronze,.012)
 for dx in (-.087,.087):
  for dy in (-.087,.087):box("Lantern slim frame",(bx+dx,-2.8+dy,2.0),(.018,.018,.26),dark,.003)
 # Heraldic hanging cloth, navy ground and geometric embroidery.
 bx=side*2.72
 box("Banner pole",(bx,-2.56,3.01),(.39,.08,.065),gold,.012)
 v=[(bx-.18,-2.59,2.98),(bx+.18,-2.59,2.98),(bx+.18,-2.60,2.46),(bx,-2.61,2.35),(bx-.18,-2.60,2.46)]
 mesh("Guild hanging pennant",v,[(0,1,2,3,4)],banner)
 for j in (-1,1):beam("Cloth gilded hem",(bx+j*.16,-2.612,2.97),(bx+j*.16,-2.612,2.48),.018,gold)
 ico("Pennant diamond",(bx,-2.623,2.70),.058,ivory,(.70,.25,1.1))
# Side and rear window openings add depth off the main route.
for x in (-3.04,3.04):
 for y in (-1.15,1.15):
  box("Side window surround",(x,y,1.80),(.14,.91,1.13),wood,.018)
  box("Side glazing",(x+(.10 if x>0 else -.10),y,1.80),(.052,.72,.93),glass,.01)
  box("Side mullion",(x+(.145 if x>0 else -.145),y,1.80),(.05,.045,.95),wood,.006)
# Main gabled roof with individual staggered slate shingles, not a solid block.
v=[(-3.16,-2.70,3.30),(3.16,-2.70,3.30),(-3.16,2.70,3.30),(3.16,2.70,3.30),(-3.16,0,5.04),(3.16,0,5.04)]
mesh("Gabled roof mass",v,[(0,1,5,4),(2,4,5,3),(0,4,2),(1,3,5),(0,2,3,1)],tiles[0])
# trim and shingles: each tile has 8 vertices, one face top and a real overlap lip.
def tile(name,x0,x1,y0,y1,side,m):
 def z(y):return 5.075-abs(y)*1.74/2.70
 v=[(x0,y0,z(y0)),(x1,y0,z(y0)),(x1,y1,z(y1)),(x0,y1,z(y1))]
 v += [(x,y,h-.045) for x,y,h in v]
 faces=[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]
 if side<0:faces=[tuple(reversed(f)) for f in faces]
 return mesh(name,v,faces,m)
for side in (-1,1):
 for row in range(12):
  y=side*(row*.225+.045);end=side*min(2.76,(row+1)*.225+.039)
  for j in range(16):
   x=-3.16+j*.395+(row%2)*.068
   tile("Individual slate shingle",x,min(3.23,x+.387),y,end,side,tiles[(row+j*3)%len(tiles)])
 for x in (-3.23,3.23):
  beam("Eave rake timber",(x,side*2.76,3.34),(x,0,5.13),.16,wood)
 beam("Long eave fascia",(-3.27,side*2.78,3.33),(3.27,side*2.78,3.33),.18,wood)
 for j in range(9):
  x=-2.92+j*.73;box("Carved eave bracket",(x,side*2.59,3.16),(.12,.34,.22),woodLight,.015)
# Distinctive timberwork and attic window on both gable faces.
for side in (-1,1):
 x=side*3.19
 beam("Gable lower tie beam",(x,-2.63,3.38),(x,2.63,3.38),.12,wood)
 beam("Gable angled timber",(x,-2.35,3.4),(x,-.22,4.88),.11,woodLight)
 beam("Gable angled timber",(x,2.35,3.4),(x,.22,4.88),.11,woodLight)
 box("Attic window frame",(x,0,4.23),(.12,.67,.65),wood,.024)
 box("Attic blue glass",(x+side*.078,0,4.23),(.035,.48,.46),glass,.016)
 box("Attic window mullion",(x+side*.105,0,4.23),(.05,.033,.48),wood,.006)
beam("Ridge cap",(-3.30,0,5.11),(3.30,0,5.11),.17,tiles[2])
# Chimney with articulated masonry bands, fits below roof height budget.
box("Chimney stack",(1.76,.72,4.81),(.48,.54,1.15),stone[1],.018)
for z in (4.40,4.68,4.94,5.20):box("Chimney masonry course",(1.76,.72,z),(.50,.56,.046),stone[2],.005)
box("Chimney cap",(1.76,.72,5.45),(.60,.65,.11),ash,.017)
# Front guild insignia: framed crest and stylized compass in a simple high
# relief sign above entrance. No fake lettering.
box("Guild sign hanging rail",(0,-2.84,3.16),(1.50,.17,.12),wood,.015)
for side in (-1,1):beam("Sign chain",(side*.51,-2.85,3.15),(side*.51,-2.85,2.96),.024,bronze)
pts=[(-.59,2.98),(.59,2.98),(.62,2.73),(.47,2.56),(0,2.49),(-.47,2.56),(-.62,2.73)]
prism("Guild sign timber shield",pts,-2.96,-2.82,dark)
ring("Guild sign brass compass",(0,-2.977,2.74),.205,.028,gold)
for k in range(4):
 a=k*pi/2;pt=(.169*sin(a),2.74+.169*cos(a));l=(.043*sin(a-.62),2.74+.043*cos(a-.62));r=(.043*sin(a+.62),2.74+.043*cos(a+.62))
 prism("Compass star shaped sign",[l,pt,r,(0,2.74)],-2.99,-2.96,gold if k%2==0 else tealEdge)
ico("Sign central enamel",(0,-3.00,2.74),.034,tealEdge,(1,.45,1))
# Export as native static mesh with original colors/normals, no preview set.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();vertices=[];indices=[];lookup={}
for o in game.objects:
 e=o.evaluated_get(deps);m=e.to_mesh();m.calc_loop_triangles();normal=o.matrix_world.to_3x3().inverted().transposed()
 for t in m.loop_triangles:
  rgb=tuple(int(x) for x in m.materials[t.material_index]["game_rgb"])
  for loop in (t.loops[0],t.loops[2],t.loops[1]):
   q=o.matrix_world@m.vertices[m.loops[loop].vertex_index].co;n=(normal@m.corner_normals[loop].vector).normalized()
   key=(q.x,q.z,q.y,n.x,n.z,n.y,*rgb,255)
   if key not in lookup:lookup[key]=len(vertices);vertices.append(key)
   indices.append(lookup[key])
 e.to_mesh_clear()
bounds=[(min(v[i] for v in vertices),max(v[i] for v in vertices)) for i in range(3)]
assert max(abs(x) for x in bounds[0])<=3.4 and max(abs(x) for x in bounds[2])<=3.2 and bounds[1][0]>=-.005 and bounds[1][1]<=5.6,(bounds,)
assert len(vertices)<65535 and len(indices)//3<=30000,(len(vertices),len(indices)//3)
asset.parent.mkdir(parents=True,exist_ok=True)
with asset.open("wb") as f:
 f.write(struct.pack("<4sII",b"SKF1",len(vertices),len(indices)))
 for v in vertices:f.write(struct.pack("<6f4B",*v))
 f.write(struct.pack("<"+"I"*len(indices),*indices))
stats={"vertices":len(vertices),"triangles":len(indices)//3,"bounds":bounds,"objects":len(game.objects),"windowCentersUnity":[[-1.99,1.83,-2.61],[1.99,1.83,-2.61]]}
asset.with_suffix(".json").write_text(json.dumps(stats,indent=2));print("GUILD",stats)
# True model preview, not a city runtime screenshot.
ground=mat("Preview paving","b8b9a5")
for i in range(-6,7):
 for j in range(-5,6):
  box("Paving",(i*.65,j*.65,-.065),(.63,.63,.12),ground,.008,coll=preview)
box("Preview studio",(0,0,-.16),(100,100,.19),mat("Studio slate","7f9695"),0,coll=preview)
def area(name,loc,power,color,size):
 d=bpy.data.lights.new(name,"AREA");d.energy=power;d.color=color;d.shape="DISK";d.size=size
 o=bpy.data.objects.new(name,d);preview.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,2.5))-o.location).to_track_quat("-Z","Y").to_euler()
area("Golden key",(-5,-7,9),2200,(1,.86,.7),6);area("Sea fill",(7,-3,8),1500,(.64,.84,1),6);area("Roof rim",(0,6,9),2000,(1,.91,.76),5)
world=bpy.data.worlds.new("Harbor sky");scene.world=world;world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.17,.22,.25,1);world.node_tree.nodes["Background"].inputs[1].default_value=.7
d=bpy.data.cameras.new("Guild model preview");cam=bpy.data.objects.new("Guild model preview",d);preview.objects.link(cam);cam.location=(8,-13,8);cam.rotation_euler=(Vector((0,0,2.55))-cam.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=10.0;scene.camera=cam
scene.render.engine="CYCLES";scene.cycles.samples=80;scene.cycles.use_denoising=False;scene.render.resolution_x=1400;scene.render.resolution_y=1200;scene.render.resolution_percentage=100;scene.view_settings.view_transform="AgX"
scene.render.image_settings.file_format="PNG";scene.render.filepath="//Guild_Hall-preview.png"
blend.parent.mkdir(parents=True,exist_ok=True);bpy.ops.wm.save_as_mainfile(filepath=str(blend),compress=True)
scene.render.filepath=str(img);bpy.ops.render.render(write_still=True)
