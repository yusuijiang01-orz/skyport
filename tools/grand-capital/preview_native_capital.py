import bpy,sys,gzip,struct,pathlib,math
from mathutils import Vector
root=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out=pathlib.Path(sys.argv[sys.argv.index("--")+2]);out.mkdir(parents=True,exist_ok=True)
def parts(path):
 raw=gzip.decompress(path.read_bytes());sig,ver,count=struct.unpack_from("<4sII",raw);assert sig in (b"SKCP",b"SKCL")
 pos=12;arr=[]
 for k in range(count):
  length,=struct.unpack_from("<I",raw,pos);pos+=4;arr.append(raw[pos:pos+length]);pos+=length
 return arr
far=parts(root/"Capital.bytes");gate=parts(root/"GateNear.bytes");portal=parts(root/"PortalNear.bytes")
rune=parts(root/"RuneNear.bytes");angel=parts(root/"SanctuaryNear.bytes");academy=parts(root/"AcademyNear.bytes");assert len(academy)==11 and len(far)==61 and len(angel)==12 and len(gate)==8 and len(portal)==8 and len(rune)==7
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Exact packed close mesh preview (not Unity)"
mat=bpy.data.materials.new("Native SKF1 vertex color");mat.use_nodes=True
nodes=mat.node_tree.nodes;links=mat.node_tree.links
vc=nodes.new("ShaderNodeVertexColor");vc.layer_name="NativeColors"
bs=nodes.get("Principled BSDF");bs.inputs["Roughness"].default_value=.66;links.new(vc.outputs["Color"],bs.inputs["Base Color"])
fx=bpy.data.materials.new("Existing portal FX vertex emission preview");fx.use_nodes=True;n=fx.node_tree.nodes;l=fx.node_tree.links
v=n.new("ShaderNodeVertexColor");v.layer_name="NativeColors"
# Preview respects the packed per-vertex alpha. Actual Unity uses SrcAlpha One.
# Cycles emission mixed with transparency is only a visual approximation.
transparent=n.new("ShaderNodeBsdfTransparent");em=n.new("ShaderNodeEmission");em.inputs["Strength"].default_value=2.2
mix=n.new("ShaderNodeMixShader");l.new(v.outputs["Alpha"],mix.inputs[0]);l.new(transparent.outputs[0],mix.inputs[1]);l.new(em.outputs[0],mix.inputs[2]);l.new(v.outputs["Color"],em.inputs["Color"]);l.new(mix.outputs[0],n.get("Material Output").inputs["Surface"])
def linear(x):
 x=x/255;return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def build(data,label,effect=False):
 sig,nv,ni=struct.unpack_from("<4sII",data);assert sig==b"SKF1"
 verts=[];colors=[]
 for i in range(nv):
  off=12+i*28;x,h,z=struct.unpack_from("<3f",data,off);r,g,bl,a=struct.unpack_from("<4B",data,off+24)
  verts.append((x,z,h));colors.append((linear(r),linear(g),linear(bl),a/255))
 ind=struct.unpack_from("<"+"I"*ni,data,12+28*nv)
 faces=[(ind[j],ind[j+2],ind[j+1]) for j in range(0,ni,3)]
 me=bpy.data.meshes.new(label);me.from_pydata(verts,[],faces);me.update();me.materials.append(fx if effect else mat)
 attr=me.color_attributes.new(name="NativeColors",type="FLOAT_COLOR",domain="POINT")
 for j,c in enumerate(colors):attr.data[j].color=c
 ob=bpy.data.objects.new(label,me);sc.collection.objects.link(ob);return ob
# All 61 exact far native meshes; selectively display only the same single
# near building group which the actual Unity source chooses.
farobs=[build(p,"Far "+str(i)) for i,p in enumerate(far)]
gateobs=[build(p,"Close gate "+str(i)) for i,p in enumerate(gate)]
portalobs=[build(p,"Close portal "+str(i),i==7) for i,p in enumerate(portal)]
runeobs=[build(p,"Close rune tower "+str(i),i==6) for i,p in enumerate(rune)]
angelobs=[build(p,"Close sanctuary "+str(i)) for i,p in enumerate(angel)]
academyobs=[build(p,"Close Academy "+str(i)) for i,p in enumerate(academy)]
for o in academyobs:o.hide_render=True
for o in angelobs:o.hide_render=True
world=bpy.data.worlds.new("Native preview sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.30,.45,.65,1);world.node_tree.nodes["Background"].inputs[1].default_value=.72;sc.world=world
d=bpy.data.lights.new("Preview sun","SUN");d.energy=2.1;d.angle=.12;ob=bpy.data.objects.new("Preview sun",d);sc.collection.objects.link(ob);ob.rotation_euler=(.50,-.48,-.30)
def camera(name,eye,target,lens):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=eye;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.lens=lens;d.clip_end=450;return o
sc.render.engine="CYCLES";sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.render.resolution_x=1600;sc.render.resolution_y=940;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
for o in runeobs:o.hide_render=True
for o in farobs[9:17]:o.hide_render=True
for o in portalobs:o.hide_render=True
sc.camera=camera("Near gate native",(0,-112,3.3),(0,-78,9),28)
sc.render.filepath=str(out/"Native_Gate_Near.png")
if "academy-only" not in sys.argv and "rune-only" not in sys.argv and "angel-only" not in sys.argv:bpy.ops.render.render(write_still=True)
for o in gateobs:o.hide_render=True
for o in farobs[9:17]:o.hide_render=False
for o in farobs[17:24]:o.hide_render=True
for o in portalobs:o.hide_render=False
sc.camera=camera("Near portal native",(25,-6,12),(68,0,21),26)
sc.render.filepath=str(out/"Native_Portal_Near.png")
if "academy-only" not in sys.argv and "rune-only" not in sys.argv and "angel-only" not in sys.argv:bpy.ops.render.render(write_still=True)

for o in portalobs:o.hide_render=True
for o in farobs[17:24]:o.hide_render=False
for o in farobs[32:38]:o.hide_render=True
for o in runeobs:o.hide_render=False
sc.camera=camera("Near rune native",(-58,-49,27),(-105,0,30),26)
sc.render.filepath=str(out/"Native_Rune_Near.png")
if "academy-only" not in sys.argv and "angel-only" not in sys.argv:bpy.ops.render.render(write_still=True)

sc.camera=camera("Rune entry native",(-96,-22,12.0),(-105,-1,15.0),27)
sc.render.filepath=str(out/"Native_Rune_Entry.png")
if "academy-only" not in sys.argv and "angel-only" not in sys.argv:bpy.ops.render.render(write_still=True)
for o in runeobs:o.hide_render=True
for o in farobs[32:38]:o.hide_render=False
for o in farobs[38:50]:o.hide_render=True
for o in angelobs:o.hide_render=False
sc.camera=camera("Sanctuary exterior near native",(26,46,28),(0,99,49),25)
sc.render.filepath=str(out/"Native_Sanctuary_Near.png")
sc.cycles.use_denoising=False
if "academy-only" not in sys.argv and "rune-only" not in sys.argv:bpy.ops.render.render(write_still=True)
for o in angelobs:o.hide_render=True
for o in farobs[38:50]:o.hide_render=False
for o in farobs[50:61]:o.hide_render=True
for o in academyobs:o.hide_render=False
sc.camera=camera("Academy exterior near native",(-39,27,37),(-84,91,42),24)
sc.render.filepath=str(out/"Native_Academy_Near.png")
if "rune-only" not in sys.argv and "angel-only" not in sys.argv:bpy.ops.render.render(write_still=True)
