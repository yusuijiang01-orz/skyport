"""Original nautical stone/brass fountain; Blender source and Unity static mesh.
Usage (from repo): blender -b -t 6 --python tools/compass-fountain/build_fountain.py -- <blend> <skb> <preview.png>
Only the Landmarked game collection exports; the display lighting, plaza and
water in the preview are not included in the runtime mesh.
"""
import bpy, math, random, struct, sys, pathlib, json
from mathutils import Vector, Quaternion
from collections import defaultdict
from math import pi, sin, cos
random.seed(42)
bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
for c in list(bpy.data.collections):
 if c.name!="Collection":bpy.data.collections.remove(c)
scene=bpy.context.scene
game=bpy.data.collections.new("GAME · Compass Fountain");scene.collection.children.link(game)
display=bpy.data.collections.new("PREVIEW ONLY");scene.collection.children.link(display)
blend,asset,preview=map(pathlib.Path,sys.argv[sys.argv.index("--")+1:])
palette={}
def srgb(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def mat(name,h,metal=0.,rough=.48):
 m=bpy.data.materials.new(name);m.use_nodes=True
 rgb=tuple(int(h[i:i+2],16)/255 for i in (0,2,4));m["game_rgb"]=tuple(round(k*255) for k in rgb)
 bs=m.node_tree.nodes.get("Principled BSDF");bs.inputs["Base Color"].default_value=tuple(srgb(k) for k in rgb)+(1,)
 bs.inputs["Metallic"].default_value=metal;bs.inputs["Roughness"].default_value=rough
 m.diffuse_color=tuple(srgb(k) for k in rgb)+(1,)
 palette[name]=m;return m
stone=mat("01 Ivory limestone","d9c7a6",0,.65)
stoneLight=mat("02 Polished limestone","f1dcba",0,.42)
stoneDark=mat("03 Recessed carved stone","a99884",0,.67)
stoneWarm=mat("04 Warm sandstone","c6ad86",0,.62)
bronze=mat("05 Patinated bronze","846039",.66,.4)
gold=mat("06 Warm gilded edges","e3bb71",.62,.28)
dark=mat("07 Dark bronze inset","4a453c",.6,.52)
teal=mat("08 Deep marine enamel","346d70",.36,.31)
tealLight=mat("09 Seafoam mineral inlay","83c3b8",.28,.33)
pearl=mat("10 Pearl porcelain","ede5cb",.1,.36)
# Materials on the real source mesh are identical to the exported vertex palette.
def link(o,coll=game):
 for c in list(o.users_collection):c.objects.unlink(o)
 coll.objects.link(o);return o
def mesh_obj(name,verts,faces,material,coll=game):
 d=bpy.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update()
 o=bpy.data.objects.new(name,d);coll.objects.link(o);d.materials.append(material);return o
def lathe(name,profile,m,seg=64,coll=game,smooth=True):
 # profile is (radius,height), connected into a closed radial cross section
 verts=[(r*cos(i*2*pi/seg),r*sin(i*2*pi/seg),z) for r,z in profile for i in range(seg)]
 faces=[(j*seg+i,j*seg+(i+1)%seg,((j+1)%len(profile))*seg+(i+1)%seg,((j+1)%len(profile))*seg+i) for j in range(len(profile)) for i in range(seg)]
 o=mesh_obj(name,verts,faces,m,coll)
 if smooth:
  for p in o.data.polygons:p.use_smooth=True
 return o
def ring(name,r,z,depth,width,m,seg=64):
 return lathe(name,[(r-width,z-depth/2),(r,z-depth/2),(r+.006,z),(r,z+depth/2),(r-width,z+depth/2)],m,seg)
def box(name,loc,dim,m,rounding=.02,rot=(0,0,0),coll=game):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc,rotation=rot)
 o=link(bpy.context.object,coll);o.name=name;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.data.materials.append(m)
 if rounding:
  mod=o.modifiers.new("Cut stone bevel","BEVEL");mod.width=rounding;mod.segments=2
  mod.affect='EDGES'
 return o
def ico(name,loc,r,m,coll=game,sub=2,scale=None):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=r,location=loc)
 o=link(bpy.context.object,coll);o.name=name;o.data.materials.append(m)
 if scale:o.scale=scale
 return o
def torus(name,loc,major,minor,m,rot=(0,0,0),coll=game):
 bpy.ops.mesh.primitive_torus_add(major_segments=48,minor_segments=8,location=loc,rotation=rot,major_radius=major,minor_radius=minor)
 o=link(bpy.context.object,coll);o.name=name;o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=True
 return o
def cylinder(name,a,b,r1,r2,m,coll=game,verts=12):
 a=Vector(a);b=Vector(b);d=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=verts,radius1=r1,radius2=r2,depth=d.length,location=(a+b)*.5)
 o=link(bpy.context.object,coll);o.name=name;o.rotation_euler=d.to_track_quat("Z","Y").to_euler();o.data.materials.append(m);return o
def prism(name,pts,y0,y1,m):
 # points in XZ; extruded around the tall compass focal plane.
 v=[(x,y,z) for y in (y0,y1) for x,z in pts];n=len(pts)
 f=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 return mesh_obj(name,v,f,m)
# Wide, rounded two-step base. The entire footprint stays inside r=1.99.
lathe("Lower stepped plinth",[(.0001,.03),(1.73,.03),(1.82,.047),(1.91,.09),(1.94,.14),(1.94,.19),(1.88,.22),(1.78,.24),(.0001,.24)],stoneDark)
ring("Lower pale beveled course",1.94,.145,.08,.12,stoneLight)
ring("Patinated line round base",1.905,.225,.028,.11,bronze)
# Basin is hollow. The runtime water height is .527 and water radius 1.72.
lathe("Carved lower basin",[(1.63,.21),(1.78,.21),(1.79,.30),(1.86,.42),(1.92,.51),(1.95,.58),(1.91,.63),(1.74,.63),(1.69,.57),(1.67,.30),(1.62,.26)],stone)
ring("Ivory rim coping",1.95,.59,.085,.23,stoneLight)
ring("Outer gilded coping edge",1.94,.548,.024,.04,gold)
ring("Recessed marine band",1.89,.40,.09,.075,teal)
ring("Bronze border below enamel",1.88,.347,.025,.065,bronze)
# Distinct stone courses rather than random noisy blocks.
for i in range(16):
 a=2*pi*i/16
 x,y=cos(a),sin(a);rot=(0,0,a-pi/2)
 # Tangential panels with beveled surface relief on the outer wall.
 box("Bas relief stone panel",(1.817*x,1.817*y,.315),(.38,.045,.135),stoneWarm,.013,rot)
 if i%2==0:
  box("Compass medallion enamel",(1.885*x,1.885*y,.41),(.17,.04,.102),tealLight,.016,rot)
  ico("Small brass boss",(1.914*x,1.914*y,.41),.029,gold,sub=1,scale=(1,1,.67))
 for side in (-1,1):
  b=a+side*.084
  ico("Coping pin",(1.914*cos(b),1.914*sin(b),.545),.017,bronze,sub=1)
# Sculpted pedestal, eight fluted posts, warm stem to second basin.
lathe("Pedestal foot",[(.0001,.24),(.50,.24),(.51,.31),(.48,.42),(.38,.51),(.32,.61),(.0001,.61)],stoneLight,48)
ring("Pedestal enamel neck",.373,.56,.055,.08,teal,48)
lathe("Fluted pedestal shaft",[(.27,.54),(.35,.54),(.35,.67),(.28,.84),(.27,1.04),(.35,1.21),(.43,1.29),(.25,1.29)],stone,48)
for i in range(8):
 a=2*pi*i/8;x,y=cos(a),sin(a)
 cylinder("Pedestal engaged rib",(.28*x,.28*y,.64),(.28*x,.28*y,1.12),.025,.026,stoneLight,verts=8)
 ico("Rib gilded cap",(.33*x,.33*y,1.15),.045,gold,sub=1)
ring("Capital marine enamel",.43,1.24,.065,.09,teal,48)
ring("Capital brass crown",.45,1.285,.037,.09,gold,48)
# Top bowl; water plane 1.767, radius .83, jets begin at radius .77.
lathe("Upper carved basin",[(.24,1.25),(.38,1.28),(.54,1.35),(.71,1.46),(.85,1.58),(.92,1.70),(.98,1.77),(.96,1.84),(.85,1.84),(.81,1.77),(.72,1.54),(.29,1.31)],stoneLight,64)
ring("Upper marine frieze",.918,1.68,.075,.06,teal,64)
ring("Upper brass rim",.979,1.787,.035,.075,gold,64)
for i in range(8):
 a=i*2*pi/8;x,y=cos(a),sin(a)
 # Bronze mouths at the authentic runtime water arc origin
 cylinder("Radial bronze spout",(.64*x,.64*y,1.718),(.785*x,.785*y,1.745),.045,.064,bronze,verts=12)
 cylinder("Gilt spout collar",(.76*x,.76*y,1.745),(.795*x,.795*y,1.75),.058,.058,gold,verts=12)
 ico("Spout porcelain housing",(.61*x,.61*y,1.70),.091,pearl,sub=2,scale=(1,1,.85))
# Tall slim compass support. Profile has gold rings and teal enamel panels.
lathe("Compass column",[(.0001,1.48),(.24,1.48),(.26,1.63),(.19,1.78),(.19,2.12),(.24,2.21),(.18,2.34),(.10,2.45),(.0001,2.45)],stoneLight,48)
ring("Compass foot band",.235,1.67,.07,.07,bronze,48)
ring("Compass neck band",.232,2.22,.065,.07,teal,48)
ring("Compass crown ring",.17,2.38,.05,.065,gold,48)
# Compass ring stands in XZ (front faces -Y), stays inside original outer envelope.
cz=2.92
torus("Aged bronze compass ring",(0,0,cz),.585,.058,bronze,(pi/2,0,0))
torus("Inner gilded compass line",(0,-.025,cz),.529,.018,gold,(pi/2,0,0))
torus("Rear gilded compass line",(0,.025,cz),.529,.018,gold,(pi/2,0,0))
for k in range(16):
 a=k*2*pi/16;long=k%4==0
 r=.571; x,z=r*sin(a),cz+r*cos(a)
 box("Compass cardinal marking",(x,-.046,z),(.028 if long else .016,.035,.072 if long else .042),gold,.004,(0,-a,0))
 box("Compass rear marking",(x,.046,z),(.028 if long else .016,.035,.072 if long else .042),gold,.004,(0,-a,0))
# Faceted star, contrasting enamel/gold faces on the four big points.
for k in range(8):
 a=2*pi*k/8;reach=.51 if k%2==0 else .335
 tip=(reach*sin(a),cz+reach*cos(a))
 l=(.125*sin(a-.40),cz+.125*cos(a-.40))
 r=(.125*sin(a+.40),cz+.125*cos(a+.40))
 center=(0,cz)
 prism("Compass star gilded facet",[center,l,tip],-.033,.033,gold if k%2==0 else bronze)
 prism("Compass star sea enamel facet",[center,tip,r],-.035,.035,tealLight if k%2==0 else teal)
ico("Compass central pearl",(0,-.049,cz),.094,pearl,sub=2,scale=(1,.46,1))
ico("Compass rear pearl",(0,.049,cz),.094,pearl,sub=2,scale=(1,.46,1))
# Twin sculptural wings echo the existing Skyport emblem, not a generic statue.
for side in (-1,1):
 for j in range(6):
  inn=.22+j*.048;outer=.67+j*.048;bottom=2.42+j*.091
  # Each slim swept feather is individually bevelled; no stacked rectangular blocks.
  pts=[(side*inn,bottom),(side*(inn+.13),bottom-.023),(side*(outer-.11),bottom+.045),
       (side*(outer+.15),bottom+.237),(side*(outer+.035),bottom+.202),
       (side*(outer-.14),bottom+.128),(side*inn,bottom+.081)]
  feather=prism("Wing feather "+str(side)+"/"+str(j),pts,-.019,.019,gold if j%2==0 else bronze)
  bevel=feather.modifiers.new("Fine polished feather edge","BEVEL");bevel.width=.006;bevel.segments=2
  cylinder("Feather glint",(side*(outer-.13),-.026,bottom+.066),(side*(outer+.09),-.026,bottom+.196),.008,.004,stoneLight,verts=6)
# Northstar terminal beneath 3.65 m.
ico("Northstar jewel",(0,0,3.57),.092,gold,sub=2,scale=(.71,.71,1.0))
# Export evaluated GAME geometry as one mesh. Blender x,y,z => Unity x,z,y.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
vertices=[];indices=[];lookup={};materials=defaultdict(int)
for o in game.objects:
 if o.type!="MESH":continue
 e=o.evaluated_get(deps);m=e.to_mesh();m.calc_loop_triangles()
 normal=o.matrix_world.to_3x3().inverted().transposed()
 for tri in m.loop_triangles:
  material=m.materials[tri.material_index];rgb=tuple(int(x) for x in material["game_rgb"])
  materials[material.name]+=1
  for loop in (tri.loops[0],tri.loops[2],tri.loops[1]):
   v=o.matrix_world@m.vertices[m.loops[loop].vertex_index].co;n=(normal@m.corner_normals[loop].vector).normalized()
   key=(v.x,v.z,v.y,n.x,n.z,n.y,*rgb,255)
   if key not in lookup:lookup[key]=len(vertices);vertices.append(key)
   indices.append(lookup[key])
 e.to_mesh_clear()
assert max(math.hypot(v[0],v[2]) for v in vertices)<=1.99
assert max(v[1] for v in vertices)<3.68
assert len(indices)//3<30000
asset.parent.mkdir(parents=True,exist_ok=True)
with asset.open('wb') as f:
 f.write(struct.pack("<4sII",b"SKF1",len(vertices),len(indices)))
 for v in vertices:f.write(struct.pack("<6f4B",*v))
 f.write(struct.pack("<"+"I"*len(indices),*indices))
stats={"vertices":len(vertices),"triangles":len(indices)//3,"objects":len(game.objects),"materials":dict(materials),"radius":max(math.hypot(v[0],v[2]) for v in vertices),"height":max(v[1] for v in vertices),"preview_water_included_in_asset":False}
asset.with_suffix('.json').write_text(json.dumps(stats,indent=2))
print("EXPORTED",stats)
# Preview only: matching existing Unity water disks and eight jet curves;
# not imported or represented as a Unity gameplay screenshot.
water=mat("Preview stylized water","59bdbd",.17,.20)
bs=water.node_tree.nodes.get("Principled BSDF");bs.inputs["Coat Weight"].default_value=.45
jet=mat("Preview translucent jet","b3eeec",.13,.16)
lathe("Preview lower water plane",[(.0001,.526),(1.70,.526),(1.70,.530),(.0001,.530)],water,80,display)
lathe("Preview upper water plane",[(.0001,1.765),(.83,1.765),(.83,1.770),(.0001,1.770)],water,64,display)
for i in range(8):
 a=i*2*pi/8;d=Vector((cos(a),sin(a),0))
 curve=bpy.data.curves.new("Water arc "+str(i),"CURVE");curve.dimensions="3D";curve.resolution_u=16;curve.bevel_depth=.024;curve.bevel_resolution=3
 sp=curve.splines.new("POLY");sp.points.add(32)
 for j,p in enumerate(sp.points):
  u=j/32;r=.77+.82*u;h=1.744+1.64*u-2.93*u*u
  v=d*r+Vector((0,0,h));p.co=(*v,1)
 obj=bpy.data.objects.new("Preview water arc "+str(i),curve);display.objects.link(obj);curve.materials.append(jet)
 for j in range(4):
  b=a+(j-1.5)*.025
  ico("Preview droplets",(1.59*cos(b),1.59*sin(b),.55+.045*(j%2)),.019,jet,display,1)
# Outdoor plaza paving context, not part of fountain.
ground=mat("Preview paving","8a938e",0,.75)
for ix in range(-6,7):
 for iy in range(-5,6):
  tile=box("Preview sandstone paver",(ix*.72,iy*.72,-.055),(.702,.702,.1),ground,.009,coll=display)
box("Preview ground",(0,0,-.14),(200,200,.16),mat("Preview ground","697c7c",0,.85),0,coll=display)
def area(name,loc,power,color,size,target=(0,0,1.5)):
 data=bpy.data.lights.new(name,"AREA");data.energy=power;data.color=color;data.shape='DISK';data.size=size
 o=bpy.data.objects.new(name,data);display.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Warm maritime daylight",(-4,-5,8),1200,(1,.88,.71),5)
area("Sea sky fill",(5,-2,5),850,(.63,.86,1),4)
area("Rim on bronze",(0,5,7),1550,(1,.94,.78),4)
world=bpy.data.worlds.new("Harbor overcast");scene.world=world;world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.12,.18,.23,1);world.node_tree.nodes["Background"].inputs[1].default_value=.65
camdata=bpy.data.cameras.new("Preview camera");cam=bpy.data.objects.new("Preview camera",camdata);display.objects.link(cam);cam.location=(5.7,-7.8,4.8);cam.rotation_euler=(Vector((0,0,1.68))-cam.location).to_track_quat("-Z","Y").to_euler();camdata.type="ORTHO";camdata.ortho_scale=5.1;scene.camera=cam
scene.render.engine="CYCLES";scene.cycles.samples=96;scene.cycles.use_denoising=False
scene.render.resolution_x=1200;scene.render.resolution_y=1200;scene.render.resolution_percentage=100
scene.view_settings.view_transform="AgX";scene.render.image_settings.file_format="PNG";scene.render.filepath="//Compass_Fountain-preview.png"
blend.parent.mkdir(parents=True,exist_ok=True);preview.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(blend))
scene.render.filepath=str(preview)
bpy.ops.render.render(write_still=True)
