"""Original hanging ownership sign for the harbor grocer (Blender 4.3).
Keep original 3.22 x 1.74m storefront envelope; existing licensed grocer
atlas tiles reused. No gameplay/collision changes.
"""
import bpy, bmesh, math, struct, sys, json, random
import numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
root=Path(__file__).resolve().parents[2]
out=Path(sys.argv[sys.argv.index("--")+1]).resolve() if "--" in sys.argv else root/"Art/Town/OwnedGrocerSign"
out.mkdir(parents=True,exist_ok=True)
tex=root/'LocalPreviewQA/market-art-sample/pbr-export'
rng=random.Random(17234)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
mats={};groups={};objs=[]
def linear(v):return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def make_mat(name,rgb,tile=-1,rough=.7,metal=0,strength=.5):
 m=bpy.data.materials.new(name);m.use_nodes=True
 nodes=m.node_tree.nodes;bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
 tint=tuple(linear(v) for v in rgb)
 bs.inputs['Base Color'].default_value=(*tint,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 m.diffuse_color=(*tint,1)
 if tile>=0:
  path=tex/({0:'wood-albedo.jpg',1:'canvas-ivory-albedo.jpg',2:'canvas-green-albedo.jpg'}[tile])
  if path.is_file():im=bpy.data.images.load(str(path),check_existing=True)
  else:
   atlas=bpy.data.images.load(str(root/"SkyportUnity/Assets/Resources/TownLandmarks/grocer-albedo.png"),check_existing=True)
   arr=np.array(atlas.pixels[:],dtype=np.float32).reshape((1024,1024,4));x,y=[(0,0),(512,0),(0,512)][tile]
   patch=arr[y+16:y+496,x+16:x+496].copy()
   im=bpy.data.images.new("Existing atlas tile "+str(tile),width=480,height=480,alpha=True)
   im.pixels.foreach_set(patch.ravel())
  im.pack()
  t=nodes.new('ShaderNodeTexImage');t.image=im
  mul=nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1)
  # Match the existing grocer shader's measured warm wood calibration.
  if tile==0:mul.inputs[2].default_value=(min(1,tint[0]*2.8),min(1,tint[1]*2.4),min(1,tint[2]*2.0),1)
  m.node_tree.links.new(t.outputs['Color'],mul.inputs[1]);m.node_tree.links.new(mul.outputs[0],bs.inputs['Base Color'])
 mats[name]=(tile,strength,rough,*tint,metal)
 return m
wood=make_mat('Golden weathered oak',(.83,.80,.68),0,.74,0,.7)
edge=make_mat('Polished honey rim',(.99,.88,.69),0,.50,0,.65)
darkwood=make_mat('Carved timber recess',(.54,.48,.42),0,.83,0,.65)
linen=make_mat('Canvas ivory',(.98,.96,.91),1,.86,0,.51)
rust=make_mat('Russet canvas',(.50,.24,.16),1,.86,0,.55)
teal=make_mat('Teal canvas',(.76,.94,.93),2,.83,0,.52)
steel=make_mat('Forged steel',(.61,.67,.72),-1,.34,.75)
dark=make_mat('Dark oxide',(.24,.28,.31),-1,.72,.62)
edgeSteel=make_mat('Polished steel edges',(.88,.91,.92),-1,.23,.82)
brass=make_mat('Patinated brass',(.67,.50,.27),-1,.42,.58)
leather=make_mat('Leather dark',(.22,.12,.075),-1,.89)
leather2=make_mat('Leather warm',(.48,.30,.17),-1,.79)
glass=make_mat('Amber glass',(.97,.75,.38),-1,.29,.1)
bluegem=make_mat('Azure inset',(.22,.67,.81),-1,.28,.22)
redgem=make_mat('Ruby inset',(.62,.29,.23),-1,.30,.18)
charcoal=make_mat('Soot and charcoal',(.13,.11,.09),-1,.92)
def obj(o,name,m):
 o.name=name;o.data.materials.append(m);objs.append(o);return o
def box(name,p,sz,m,b=.013,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=sz;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if rot:o.rotation_euler=rot
 obj(o,name,m)
 if b:
  mod=o.modifiers.new('Soft worn edges','BEVEL');mod.width=b;mod.segments=2;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
def rod(name,a,b,r,m,n=12,r2=None,smooth=True):
 a,b=Vector(a),Vector(b);d=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=d.length,location=(a+b)*.5)
 o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
 if smooth:
  for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
 return obj(o,name,m)
def ico(name,p,scale,m,s=2):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=s,radius=1,location=p);o=bpy.context.object;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return obj(o,name,m)
def mesh(name,verts,faces,m):
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
 o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o);return obj(o,name,m)
# The grocer's native collision envelope is 3.22 x 1.74m. Local front=-Y.
# The body occupies a previously audited empty left-front volume, with tiny
# chain links attached only at the upper awning. State gems and crate badges
# are separate meshes so actual shop data, not decorative animation, drives them.
box('Carved oak ownership board',(-.91,-.738,1.665),(.70,.078,.45),wood,.022)
box('Beveled teal enamel insert',(-.91,-.788,1.665),(.61,.026,.352),teal,.015)
for sx in (-1,1):
 for sz in (-1,1):
  ico('Brass corner stud',(-.91+sx*.308,-.806,1.665+sz*.183),(.019,.010,.019),brass,2)
# The emblem is a carved sailboat on a dark brass-rimmed medallion,
# a merchant mark rather than a medical-looking four-arm cross.
rod('Merchant medallion rim',(-1.045,-.805,1.68),(-1.045,-.826,1.68),.108,brass,40)
rod('Merchant recessed dial',(-1.045,-.827,1.68),(-1.045,-.834,1.68),.092,dark,40)
rod('Raised sailboat mast',(-1.045,-.847,1.625),(-1.045,-.847,1.755),.007,edgeSteel,8)
mesh('Raised port sail',[(-1.057,-.848,1.745),(-1.057,-.848,1.642),(-1.116,-.848,1.642)],[(0,1,2)],glass)
mesh('Raised starboard sail',[(-1.034,-.848,1.750),(-1.034,-.848,1.642),(-.979,-.848,1.642)],[(0,1,2)],brass)
mesh('Raised merchant ship hull',[(-1.126,-.85,1.633),(-.966,-.85,1.633),(-.997,-.85,1.610),(-1.098,-.85,1.610)],[(0,1,2,3)],edgeSteel)
# Recessed seats for status stone and three distinct stock tokens.
rod('Status jewel setting',(-.75,-.813,1.72),(-.75,-.829,1.72),.078,brass,24)
for i in range(3):
 x=-.895+i*.105;box('Stock socket',(x,-.817,1.53),(.087,.017,.077),darkwood,.009)
for x in (-1.17,-.65):
 rod('Forged hanging link', (x,-.738,1.89),(x,-.771,2.214),.011,brass,10)
 # Two forged eyelets are integrated at each end of the solid hanger.
 for z in (1.921,2.183):
  bpy.ops.mesh.primitive_torus_add(major_segments=16,minor_segments=6,location=(x,-.767 if z>2 else -.742,z),rotation=(pi/2,0,0),major_radius=.021,minor_radius=.005)
  obj(bpy.context.object,'Forged hanger collar',dark)
groups['shop-sign']=objs;objs=[]
# Positive state uses a polished green stone; closed amber visibly distinct.
greenGem=make_mat('Open jade',(.24,.90,.62),-1,.28,.15)
closedGem=make_mat('Closed amber',(.96,.51,.22),-1,.35,.15)
ico('Open jewel',(-.75,-.84,1.72),(.063,.016,.063),greenGem,3);groups['shop-open']=objs;objs=[]
ico('Closed jewel',(-.75,-.84,1.72),(.063,.016,.063),closedGem,3);groups['shop-closed']=objs;objs=[]
box('Inventory crate token',(-.895,-.839,1.53),(.072,.019,.062),edge,.008)
box('Crate reinforcing brass strip',(-.895,-.852,1.53),(.016,.009,.053),brass,.004)
groups['shop-crate']=objs;objs=[]
def uv_assign(o):
 me=o.data;uv=me.uv_layers.active or me.uv_layers.new(name='Trade surface')
 ext=[max(v.co[i] for v in me.vertices)-min(v.co[i] for v in me.vertices) for i in range(3)];long=max(range(3),key=lambda i:ext[i])
 offset=rng.random()
 for face in me.polygons:
  axis=max(range(3),key=lambda i:abs(face.normal[i]));axes=[i for i in range(3) if i!=axis]
  if long in axes:axes.remove(long);axes.append(long)
  for li in face.loop_indices:
   v=me.vertices[me.loops[li].vertex_index].co
   uv.data[li].uv=(v[axes[0]]*1.8+offset,v[axes[1]]*.78+offset*.57)
for items in groups.values():
 for o in items:uv_assign(o)
def export(name,items):
 verts=[];indices=[];cache={}
 for o in items:
  me=o.data
  if any(len(f.vertices)>4 for f in me.polygons):
   bm=bmesh.new();bm.from_mesh(me);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.update()
  me.calc_loop_triangles();me.calc_tangents(uvmap=me.uv_layers.active.name);matrix=o.matrix_world.to_3x3();norm=matrix.inverted().transposed();uv=me.uv_layers.active.data
  material=mats[me.materials[0].name]
  for tri in me.loop_triangles:
   for j in (0,2,1):
    li=tri.loops[j];loop=me.loops[li];v=o.matrix_world@me.vertices[loop.vertex_index].co;n=(norm@me.corner_normals[li].vector).normalized();t=matrix@loop.tangent;t=t-n*t.dot(n)
    if t.length<.0001:t=n.orthogonal()
    t.normalize();sign=-1 if loop.bitangent_sign>0 else 1
    coords=uv[li].uv
    a=(v.x,v.z,v.y,n.x,n.z,n.y,t.x,t.z,t.y,float(sign),coords.x,coords.y,*material)
    k=tuple(round(c,5) for c in a)
    if k not in cache:cache[k]=len(verts);verts.append(a)
    indices.append(cache[k])
 low=[min(v[i] for v in verts) for i in range(3)];high=[max(v[i] for v in verts) for i in range(3)]
 assert -1.61<=low[0] and high[0]<=1.61 and -.87<=low[2] and high[2]<=.87 and -.005<=low[1] and high[1]<=2.75
 assert len(verts)<65535 and len(indices)//3<17000
 p=out/(name+'.bytes')
 with p.open('wb') as f:
  f.write(struct.pack('<4sII',b'STP1',len(verts),len(indices)))
  for v in verts:f.write(struct.pack('<12fi6f',*v))
  f.write(struct.pack('<%dI'%len(indices),*indices))
 return {'objects':len(items),'vertices':len(verts),'triangles':len(indices)//3,'bounds':[low,high],'bytes':p.stat().st_size}
stats={n:export(n,items) for n,items in groups.items()};(out/'stats.json').write_text(json.dumps(stats,indent=2))
for name,items in groups.items():
 col=bpy.data.collections.new('GAME '+name);bpy.context.scene.collection.children.link(col)
 for o in items:
  for c in list(o.users_collection):c.objects.unlink(o)
  col.objects.link(o)
  if name=='shop-closed':o.hide_render=True;o.hide_set(True)
for offset in (.105,.210):
 for o in groups['shop-crate']:
  clone=o.copy();clone.data=o.data.copy();clone.location.x+=offset;bpy.context.scene.collection.objects.link(clone)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out/'OwnedGrocerSign.blend'))
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=900;scene.render.resolution_y=760;scene.render.resolution_percentage=100;scene.world.color=(.17,.17,.17)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,power,size,color in [((-2.1,-3.0,3.2),350,2.6,(1,.84,.68)),((1.0,-2.0,2.6),160,2,(.76,.86,1)),((0,1,3.2),220,2,(1,.92,.75))]:
 bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=color;aim(l,(-.91,-.73,1.75))
bpy.ops.object.camera_add(location=(-.45,-3,2.2));cam=bpy.context.object;aim(cam,(-.91,-.73,1.77));cam.data.type='ORTHO';cam.data.ortho_scale=1.14;scene.camera=cam
scene.render.filepath=str(out/'sign-preview.png');bpy.ops.render.render(write_still=True);print('SHOP SIGN STAGING PASS',json.dumps(stats),flush=True)