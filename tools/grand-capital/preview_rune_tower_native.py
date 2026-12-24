"""Independent Blender render of actual exported SKF1 near mesh and FX, not Unity."""
import bpy,sys,pathlib,struct
from mathutils import Vector
p=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out=pathlib.Path(sys.argv[sys.argv.index("--")+2]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
def linear(x):x=x/255;return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
mat=bpy.data.materials.new("Native color");mat.use_nodes=True;n=mat.node_tree.nodes;l=mat.node_tree.links;v=n.new("ShaderNodeVertexColor");v.layer_name="PackedColor";pbr=n.get("Principled BSDF");pbr.inputs["Roughness"].default_value=.58;l.new(v.outputs["Color"],pbr.inputs["Base Color"])
fx=bpy.data.materials.new("Native effects independent color/alpha");fx.use_nodes=True;n=fx.node_tree.nodes;l=fx.node_tree.links;v=n.new("ShaderNodeVertexColor");v.layer_name="PackedColor";pr=n.get("Principled BSDF");tr=n.new("ShaderNodeBsdfTransparent");mix=n.new("ShaderNodeMixShader");l.new(v.outputs["Color"],pr.inputs["Base Color"]);l.new(v.outputs["Color"],pr.inputs["Emission Color"]);pr.inputs["Emission Strength"].default_value=2.0;l.new(v.outputs["Alpha"],mix.inputs[0]);l.new(tr.outputs[0],mix.inputs[1]);l.new(pr.outputs[0],mix.inputs[2]);l.new(mix.outputs[0],n["Material Output"].inputs[0])
for file in sorted(p.glob("*.bytes")):
 b=file.read_bytes();sig,nv,ni=struct.unpack_from("<4sII",b);assert sig==b"SKF1"
 verts=[];colors=[]
 for i in range(nv):
  off=12+i*28;x,h,z=struct.unpack_from("<3f",b,off);r,g,bl,a=struct.unpack_from("<4B",b,off+24)
  verts.append((x,z,h));colors.append((linear(r),linear(g),linear(bl),a/255))
 ind=struct.unpack_from("<"+"I"*ni,b,12+28*nv);faces=[(ind[i],ind[i+2],ind[i+1]) for i in range(0,ni,3)]
 me=bpy.data.meshes.new(file.stem);me.from_pydata(verts,[],faces);me.update();me.materials.append(fx if "effects" in file.name else mat)
 attr=me.color_attributes.new(name="PackedColor",type="FLOAT_COLOR",domain="POINT")
 for j,c in enumerate(colors):attr.data[j].color=c
 ob=bpy.data.objects.new(file.stem,me);s.collection.objects.link(ob)
world=bpy.data.worlds.new("Neutral native preview");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.31,.42,.58,1);world.node_tree.nodes["Background"].inputs[1].default_value=.58;s.world=world
d=bpy.data.lights.new("Soft sunlight","SUN");d.energy=2.5;d.angle=.15;ob=bpy.data.objects.new("Soft sunlight",d);s.collection.objects.link(ob);ob.rotation_euler=(.51,-.60,-.24)
d=bpy.data.cameras.new("Near native tower");o=bpy.data.objects.new("Near native tower",d);s.collection.objects.link(o);o.location=(20,-100,27);o.rotation_euler=(Vector((0,0,21.5))-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=52;s.camera=o
s.render.engine="CYCLES";s.cycles.samples=24;s.cycles.use_denoising=False;s.render.resolution_x=1120;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.view_settings.view_transform="AgX";s.render.image_settings.file_format="PNG";s.render.filepath=str(out/"Rune_Tower_Native_Near.png");bpy.ops.render.render(write_still=True)
