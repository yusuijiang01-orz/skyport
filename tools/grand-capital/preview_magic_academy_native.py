"""Render the actual exported SKF1 candidate meshes, with their original
vertex colors and normal vectors. No Unity engine or source Blender model.
"""
import bpy,sys,pathlib,struct,math
from mathutils import Vector
src=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out=pathlib.Path(sys.argv[sys.argv.index("--")+2]);out.mkdir(exist_ok=True,parents=True)
mode=sys.argv[sys.argv.index("--")+3];assert mode in ("near","far")
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Actual academy native mesh preview — not Unity"
def lin(t):t=t/255;return t/12.92 if t<=.04045 else ((t+.055)/1.055)**2.4
mat=bpy.data.materials.new("Packed original vertex color");mat.use_nodes=True
n=mat.node_tree.nodes;links=mat.node_tree.links;vc=n.new("ShaderNodeVertexColor");vc.layer_name="PackedColor";b=n.get("Principled BSDF");b.inputs["Roughness"].default_value=.72;links.new(vc.outputs["Color"],b.inputs["Base Color"])
for f in sorted(src.glob("*.bytes")):
 data=f.read_bytes();sig,nv,ni=struct.unpack_from("<4sII",data);assert sig==b"SKF1" and len(data)==12+28*nv+4*ni;v=[];norm=[];col=[]
 for i in range(nv):
  o=12+28*i;x,h,z,nx,nh,nz,r,g,bl,a=struct.unpack_from("<6f4B",data,o)
  v.append((x,z,h));norm.append((nx,nz,nh));col.append((lin(r),lin(g),lin(bl),a/255))
 idx=struct.unpack_from("<"+"I"*ni,data,12+28*nv);faces=[(idx[i],idx[i+2],idx[i+1]) for i in range(0,ni,3)]
 me=bpy.data.meshes.new(f.stem);me.from_pydata(v,[],faces);me.update();me.materials.append(mat)
 for p in me.polygons:p.use_smooth=True
 me.normals_split_custom_set_from_vertices(norm)
 attr=me.color_attributes.new(name="PackedColor",type="FLOAT_COLOR",domain="POINT")
 for i,c in enumerate(col):attr.data[i].color=c
 ob=bpy.data.objects.new(f.stem,me);sc.collection.objects.link(ob)
plane=bpy.data.meshes.new("Studio floor");plane.from_pydata([(-150,-150,-.02),(150,-150,-.02),(150,150,-.02),(-150,150,-.02)],[],[(0,1,2,3)]);plane.update()
floor=bpy.data.objects.new("Preview floor only",plane);sc.collection.objects.link(floor)
fm=bpy.data.materials.new("Neutral studio floor");fm.diffuse_color=(.31,.34,.36,1);plane.materials.append(fm)
world=bpy.data.worlds.new("Neutral sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.55,.65,.80,1);world.node_tree.nodes["Background"].inputs[1].default_value=.58;sc.world=world
d=bpy.data.lights.new("Sun","SUN");d.energy=2.4;d.angle=.22;d.color=(1,.93,.83);o=bpy.data.objects.new("Preview sun",d);sc.collection.objects.link(o);o.rotation_euler=(.53,-.55,-.31)
def cam(name,eye,target,scale):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=eye;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;d.clip_end=400;return o
sc.render.engine="CYCLES";sc.cycles.samples=28;sc.cycles.use_denoising=False;sc.render.resolution_x=1680;sc.render.resolution_y=1480;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX"
sc.camera=cam("Native author-scale view",(32,-88,30),(0,0,20.6),57)
sc.render.filepath=str(out/("Academy_Native_"+mode+".png"));bpy.ops.render.render(write_still=True)
if mode=="near" and "hero-only" not in sys.argv:
 sc.camera=cam("Native astral medallion with exported normals",(14,-45,14),(0,-7,12),30)
 sc.render.filepath=str(out/"Academy_Native_Medallion.png");bpy.ops.render.render(write_still=True)
 sc.camera=cam("Native walk-in portico",(0,-35,6),(0,-6,5),20)
 sc.render.filepath=str(out/"Academy_Native_Entry.png");bpy.ops.render.render(write_still=True)
