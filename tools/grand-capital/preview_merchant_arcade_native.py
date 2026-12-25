"""Render actual near/far packed native mesh geometry, no source materials
beyond exported per-vertex RGB. No Unity screenshot or shader claim."""
import bpy,sys,pathlib,struct
from mathutils import Vector
root=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out=pathlib.Path(sys.argv[sys.argv.index("--")+2]);mode=sys.argv[sys.argv.index("--")+3];out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
def linear(v):
 v=v/255
 return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
mat=bpy.data.materials.new("Actual SKF1 vertex colors");mat.use_nodes=True;n=mat.node_tree.nodes;l=mat.node_tree.links;v=n.new("ShaderNodeVertexColor");v.layer_name="NativeColor";l.new(v.outputs["Color"],n["Principled BSDF"].inputs["Base Color"]);n["Principled BSDF"].inputs["Roughness"].default_value=.66
for f in sorted(root.glob("merchant-*.bytes")):
 raw=f.read_bytes();sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1"
 pts=[];cols=[]
 for i in range(nv):
  off=12+i*28;x,h,y=struct.unpack_from("<3f",raw,off);r,g,b,a=struct.unpack_from("<4B",raw,off+24);pts.append((x,y,h));cols.append((linear(r),linear(g),linear(b),a/255))
 idx=struct.unpack_from("<"+"I"*ni,raw,12+28*nv)
 me=bpy.data.meshes.new(f.stem);me.from_pydata(pts,[],[(idx[j],idx[j+2],idx[j+1]) for j in range(0,ni,3)]);me.update()
 col=me.color_attributes.new(name="NativeColor",type="FLOAT_COLOR",domain="POINT")
 for i,c in enumerate(cols):col.data[i].color=c
 me.materials.append(mat);o=bpy.data.objects.new(f.stem,me);sc.collection.objects.link(o)
world=bpy.data.worlds.new("Real native test light");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.25,.42,.72,1);world.node_tree.nodes["Background"].inputs[1].default_value=.55;sc.world=world
d=bpy.data.lights.new("Sun","SUN");d.energy=3.0;d.angle=.12;d.color=(1,.92,.79);o=bpy.data.objects.new("Sun",d);sc.collection.objects.link(o);o.rotation_euler=(.51,-.50,-.41)
d=bpy.data.lights.new("Hall fill","AREA");d.energy=300;d.shape="DISK";d.size=5;d.color=(1,.78,.55);o=bpy.data.objects.new(d.name,d);sc.collection.objects.link(o);o.location=(0,-2,4.35);o.rotation_euler=(Vector((0,2.4,1.35))-o.location).to_track_quat("-Z","Y").to_euler()
c=bpy.data.cameras.new("Native street sample");o=bpy.data.objects.new(c.name,c);sc.collection.objects.link(o);o.location=(24,-44,17);o.rotation_euler=(Vector((0,-1,8.2))-o.location).to_track_quat("-Z","Y").to_euler();c.lens=36;sc.camera=o
sc.render.engine="CYCLES";sc.cycles.samples=18;sc.cycles.use_denoising=False;sc.render.resolution_x=1200;sc.render.resolution_y=720;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.filepath=str(out/f"Merchant_Native_{mode}.png");bpy.ops.render.render(write_still=True)
