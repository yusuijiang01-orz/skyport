"""Original Skyport title screen key art, using the actual new fountain and market models.
Not an in-game view; it is the title scene only.
Run with Compass_Fountain.blend open: blender -b Art/Town/CompassFountain/Compass_Fountain.blend -t 6 --python tools/title-art/render_title.py -- <repo> <jpg> <blend>
"""
import bpy, math, pathlib, sys, random
from mathutils import Vector
from math import pi
repo,out,blend=map(pathlib.Path,sys.argv[sys.argv.index("--")+1:])
scene=bpy.context.scene
random.seed(9)
# Keep the actual fountain, its matching preview water and jet geometry.
preview=bpy.data.collections["PREVIEW ONLY"]
for o in list(preview.objects):
 if o.name.startswith("Preview water") or o.name.startswith("Preview lower water") or o.name.startswith("Preview upper water") or o.name.startswith("Preview droplets"):continue
 bpy.data.objects.remove(o,do_unlink=True)
def linear(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def mat(name,h,rough=.55,metal=0,emission=0):
 m=bpy.data.materials.new(name);m.use_nodes=True
 col=tuple(linear(int(h[i:i+2],16)/255) for i in (0,2,4))+(1.,)
 b=m.node_tree.nodes["Principled BSDF"];b.inputs["Base Color"].default_value=col;b.inputs["Roughness"].default_value=rough;b.inputs["Metallic"].default_value=metal
 if emission:b.inputs["Emission Color"].default_value=col;b.inputs["Emission Strength"].default_value=emission
 return m
ground=mat("Title slate paving","536e78",.68);dark=mat("Distant stone","344653",.77);warm=mat("Title brass lamplight","f5ce91",.28,.1,1.7)
stone=mat("Title background stone","52616b",.78);timber=mat("Title dark timber","293d41",.64);roof=mat("Title slate roof","1f3649",.7)
water=mat("Title sea","275361",.22,.05)
def box(name,p,dim,m,bevel=.015,rot=(0,0,0)):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p,rotation=rot);o=bpy.context.object
 for c in list(o.users_collection):c.objects.unlink(o)
 preview.objects.link(o);o.name=name;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 if bevel:mod=o.modifiers.new("Small bevel","BEVEL");mod.width=bevel;mod.segments=1
 return o
def mesh(name,v,f,m):
 d=bpy.data.meshes.new(name);d.from_pydata(v,[],f);d.update();o=bpy.data.objects.new(name,d);preview.objects.link(o);d.materials.append(m);return o
# Plaza cobblestones, with a calm, dark negative area at the left.
for i in range(-11,10):
 for j in range(-7,11):
  box("Quay stone",(i*.70+(j%2)*.35,j*.70,-.074),(.683,.682,.14),ground,.015)
box("Sea behind quay",(0,15,-.26),(80,22,.32),water,0)
# Real vendor models from this project; deliberately placed in the middle
# distance and not presented as the actual gameplay map.
lib=repo/"Art/Town/MarketStalls/Market_Stalls.blend"
with bpy.data.libraries.load(str(lib),link=False) as (src,dst):
 dst.collections=[n for n in src.collections if n.startswith("GAME 2 ") or n.startswith("GAME 3 ")]
for coll in dst.collections:
 scene.collection.children.link(coll)
 if coll.name.startswith("GAME 2 "):old=Vector((0,-1.15,0));target=Vector((4.4,5.6,0))
 else:old=Vector((3.4,-1.15,0));target=Vector((-3.5,6.2,0))
 for o in coll.objects:o.location+=target-old
# Restrained silhouette of a gabled, maritime street in far depth.
for i,x in enumerate((-9.4,-5.9,6.4,9.9)):
 h=3.9+(i%2)*.65;y=13.2
 box("Distant plaster townhouse",(x,y,h/2),(3.3,2.7,h),stone,.02)
 for side in (-1,1):
  box("Gable timber post",(x+side*1.45,y-1.4,h/2),(.12,.16,h),timber,.01)
 box("Timber crossbeam",(x,y-1.4,h*.57),(3.2,.16,.12),timber,.01)
 v=[(x-1.8,y-1.55,h),(x+1.8,y-1.55,h),(x,y-1.55,h+1.25),(x-1.8,y+1.55,h),(x+1.8,y+1.55,h),(x,y+1.55,h+1.25)]
 mesh("Simple gable roof",v,[(0,2,1),(3,4,5),(0,3,5,2),(1,2,5,4),(0,1,4,3)],roof)
 for side in (-1,1):
  box("Window frame",(x+side*.78,y-1.38,h*.70),(.58,.10,.88),timber,.015)
  box("Window warm glass",(x+side*.78,y-1.45,h*.70),(.46,.045,.73),warm,.009)
  box("Window mullion",(x+side*.78,y-1.49,h*.70),(.036,.035,.73),timber,0)
# Distant sailing silhouette in the open harbor between gables.
sail=mat("Title sail silhouette","799296",.84)
box("Sailboat hull",(1.0,15.5,.02),(2.5,.72,.45),timber,.03)
box("Sailboat mast",(1.0,15.5,2.0),(.075,.075,4.0),timber,.005)
mesh("Distant lateen sail",[(-.58,15.46,.8),(1.04,15.46,3.9),(1.04,15.46,.8)],[(0,1,2)],sail)
# Subtle mist / open horizon rather than ornamental marketing decorations.
def area(name,loc,power,color,size,target):
 d=bpy.data.lights.new(name,"AREA");d.energy=power;d.color=color;d.shape="DISK";d.size=size
 o=bpy.data.objects.new(name,d);preview.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Warm setting sun on brass",(3,-2,5),800,(1,.76,.45),3.2,(0,0,1.7))
area("Cold coastal sky",(-4,-5,6),200,(.38,.66,1),5.0,(0,0,1.5))
area("Edge light on winged compass",(2.7,4.4,5.2),770,(.66,.85,1),3.5,(0,0,2))
area("Distant stall lantern light",(3,5,3.7),115,(1,.68,.36),2.1,(2,4,1))
world=bpy.data.worlds.new("Dusk sky");scene.world=world;world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.037,.076,.12,1);world.node_tree.nodes["Background"].inputs[1].default_value=.26
d=bpy.data.cameras.new("Title camera");cam=bpy.data.objects.new("Title camera",d);preview.objects.link(cam);cam.location=(.25,-10.8,3.05);target=Vector((-1.65,.1,1.66));cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
d.type="PERSP";d.lens=42;d.dof.use_dof=True;d.dof.focus_distance=(Vector((0,0,1.55))-cam.location).length;d.dof.aperture_fstop=3.8;scene.camera=cam
scene.render.engine="CYCLES";scene.cycles.samples=80;scene.cycles.use_denoising=False
for layer in scene.view_layers:layer.cycles.use_denoising=False
scene.render.resolution_x=1600;scene.render.resolution_y=900;scene.render.resolution_percentage=100
scene.view_settings.view_transform="AgX";scene.view_settings.look="AgX - Medium High Contrast";scene.view_settings.exposure=-.70
scene.render.image_settings.file_format="JPEG";scene.render.image_settings.quality=92
scene.render.filepath="//Title_Backdrop.jpg";bpy.ops.wm.save_as_mainfile(filepath=str(blend),compress=True)
scene.render.filepath=str(out);bpy.ops.render.render(write_still=True)
