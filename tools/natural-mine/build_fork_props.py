"""Author original timber bridge and winch geometry for the existing fork.
Existing CC0 timber / original iron maps; preserve authored walking surface.
Exports SKM1 only into staging. Blender 4.3, Z-up -> Unity Y-up.
"""
import bpy,sys,math,random,struct,json
from pathlib import Path
from mathutils import Vector
base=Path(__file__).resolve().parents[2]
out=Path(sys.argv[sys.argv.index("--")+1]).resolve() if "--" in sys.argv else base/"Art/QuarryForkProps"
out.mkdir(parents=True,exist_ok=True)
res=base/'SkyportUnity/Assets/Resources/NaturalMine'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
rng=random.Random(23166)
materials={}
def mat(name,tint,texture='',metal=0,em=(0,0,0)):
 m=bpy.data.materials.new(name);m.diffuse_color=(*tint,1);m.use_nodes=True
 bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*tint,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.69
 if texture:
  im=bpy.data.images.load(str(res/(texture+'-base.png')),check_existing=True);im.pack()
  t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=im
  mult=m.node_tree.nodes.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1;mult.inputs[2].default_value=(*tint,1)
  m.node_tree.links.new(t.outputs['Color'],mult.inputs[1]);m.node_tree.links.new(mult.outputs[0],bs.inputs['Base Color'])
 if max(em)>0:bs.inputs['Emission Color'].default_value=(*em,1);bs.inputs['Emission Strength'].default_value=1
 materials[name]=(tint,texture,em);return m
woods=[mat('Cedar weathered '+str(i),t,'timber') for i,t in enumerate([(.88,.73,.55),(.72,.63,.51),(.99,.88,.70),(.62,.53,.43)])]
iron=mat('Forged black iron',(.63,.73,.76),'iron',.52);brass=mat('Oxidized brass',(.97,.69,.35),'iron',.66)
rope=mat('Tarred rope',(.45,.34,.22),'timber'); stone=mat('Slate foundation',(.70,.76,.80),'slate')
signal=mat('Winch latch enamel',(.09,.28,.22),'',.34,em=(.07,.25,.17))
groups={};cur=[]
def attach(o,name,m):
 o.name=name;o.data.materials.append(m);cur.append(o);return o
def box(name,p,sz,m,b=.008,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=sz;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if rot:o.rotation_euler=rot
 attach(o,name,m)
 if b:
  mod=o.modifiers.new('Worn edge','BEVEL');mod.width=b;mod.segments=1;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
def beam(name,a,b,w,h,m):
 a,b=Vector(a),Vector(b);d=b-a;o=box(name,(a+b)*.5,(w,h,d.length),m,.012);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return o
def cyl(name,a,b,r,m,segments=12):
 a,b=Vector(a),Vector(b);d=b-a;bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=r,depth=d.length,location=(a+b)*.5)
 o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return attach(o,name,m)
def height(x):
 return .36+.9*(x+3.45)/1.4 if x<-2.05 else 1.26-1.14*(x+2.05)/4.5
# Exact 20 original positions, slope-matched upper faces and wide clear deck.
for i in range(20):
 x=-3.3+i*.295;z=height(x);slope=.9/1.4 if x<-2.05 else -1.14/4.5
 angle=-math.atan(slope)
 board=box('Scuffed deck board %02d'%i,(x,4,z-.098),(.294*math.sqrt(1+slope*slope)-.009,1.69,.19),woods[rng.randrange(4)],.012,(0,angle,0))
 # Head of fastener is recessed beside edge rather than walking lane.
 for side in (-1,1):
  cyl('Square washer',(x,4+side*.68,z+.004),(x,4+side*.68,z+.012),.033,iron,6)
  cyl('Flush bolt',(x,4+side*.68,z+.013),(x,4+side*.68,z+.022),.019,brass,6)
# Four longitudinal stringers and braces below the deck. No protrusions into walkable corridor.
for y in (3.36,4.64):
 for x,x2 in [(-3.45,-2.05),(-2.05,2.45)]:
  beam('Load-bearing cedar stringer',(x,y,height(x)-.24),(x2,y,height(x2)-.24),.14,.18,woods[3])
for i in [0,4,8,12,16,19]:
 x=-3.3+i*.295;z=height(x)
 for side in (-1,1):
  y=4+side*.81
  box('Handrail stanchion',(x,y,z+.30),(.105,.105,.65),woods[1],.012)
  box('Forged post collar',(x,y,z+.39),(.138,.138,.09),iron,.007)
  for sign in (-1,1):
   cyl('Rivet',(x,y+sign*.072,z+.39),(x,y+sign*.085,z+.39),.020,brass,8)
 if i in (4,8,12,16):
  beam('Cross tie',(x,3.23,z-.25),(x,4.77,z-.25),.085,.14,iron)
for side in (-1,1):
 y=4+side*.82
 xs=[-3.3+i*.295 for i in [0,4,8,12,16,19]]
 for x,x2 in zip(xs,xs[1:]):
  mid=(x+x2)/2
  for a,b in [((x,y,height(x)+.48),(mid,y,height(mid)+.43)),((mid,y,height(mid)+.43),(x2,y,height(x2)+.48))]:
   cyl('Sagged safety cable',a,b,.023,rope,8)
  beam('Lower edge brace',(x,y,height(x)+.08),(x2,y,height(x2)+.08),.075,.09,iron)
groups['bridge']=cur;cur=[]
# Compact windlass: twin wood cheeks, axle, forged gear teeth, rope wraps, handle.
box('Stone base',(0,0,.085),(.67,.61,.17),stone,.027)
for side in (-1,1):
 box('Oak cheek',(side*.19,0,.43),(.17,.42,.57),woods[1],.023)
 box('Iron strap',(side*.19,-.22,.47),(.17,.047,.48),iron,.006)
 cyl('Worn axle collar',(side*.29,0,.71),(side*.34,0,.71),.095,brass,16)
cyl('Main barrel',(-.17,0,.71),(.17,0,.71),.13,woods[0],16)
for i in range(8):
 x=-.143+i*.041
 cyl('Coiled hemp',(x,0,.71),(x+.026,0,.71),.149,rope,18)
for side in (-1,1):
 cyl('Side flange',(side*.17,0,.71),(side*.215,0,.71),.18,iron,18)
# Wheel faces original player-facing -Y. Hub, continuous rim, hand crank.
center=Vector((0,-.28,.84))
cyl('Drive hub',center+Vector((0,-.05,0)),center+Vector((0,.10,0)),.09,brass,16)
for i in range(18):
 a=math.tau*i/18;b=math.tau*(i+1)/18
 p=center+Vector((.34*math.cos(a),0,.34*math.sin(a)));q=center+Vector((.34*math.cos(b),0,.34*math.sin(b)))
 cyl('Cast wheel rim',p,q,.028,brass,8)
 if i%3==0:beam('Forged spoke',center,p,.037,.042,iron)
 if i%2==0:
  v=(p-center).normalized();box('Wheel edge lug',p+v*.018,(.059,.065,.059),iron,.004)
p=center+Vector((.24,0,.24));cyl('Crank grip',p,p+Vector((0,-.15,0)),.038,woods[2],12)
box('Green lock indicator',(0,-.245,.43),(.135,.037,.08),signal,.008)
groups['winch']=cur
# UV map, including aligned wood grain along long axis; different deterministic offsets.
for model,objs in groups.items():
 for o in objs:
  me=o.data;uv=me.uv_layers.active or me.uv_layers.new(name='Timber grain');offset=rng.random()
  extent=[max(v.co[i] for v in me.vertices)-min(v.co[i] for v in me.vertices) for i in range(3)]
  long=max(range(3),key=lambda i:extent[i])
  for face in me.polygons:
   normal=max(range(3),key=lambda i:abs(face.normal[i]));axes=[i for i in range(3) if i!=normal]
   if long in axes:axes.remove(long);axes.append(long)
   for li in face.loop_indices:
    v=me.vertices[me.loops[li].vertex_index].co
    uv.data[li].uv=(v[axes[0]]*1.8+offset,v[axes[1]]*.78+offset*.7)
def export(name,objects):
 data={};bounds=[]
 for o in objects:
  m=o.data;m.calc_loop_triangles();norm=o.matrix_world.to_3x3().inverted().transposed()
  for tri in m.loop_triangles:
   label=m.materials[tri.material_index].name;g=data.setdefault(label,[[],[],{}]);n=(norm@m.polygons[tri.polygon_index].normal).normalized()
   for j in (0,2,1):
    v=o.matrix_world@m.vertices[tri.vertices[j]].co;uv=m.uv_layers.active.data[tri.loops[j]].uv;bounds.append(tuple(v))
    k=tuple(round(c,5) for c in (*v,*n,*uv))
    if k not in g[2]:
     light=max(0,n.dot(Vector((-.34,-.69,.64)).normalized()));cool=max(0,n.dot(Vector((.42,.72,.54)).normalized()))
     c=(.54+.33*light+.09*cool,.58+.27*light+.11*cool,.64+.20*light+.13*cool)
     g[2][k]=len(g[0]);g[0].append((v.x,v.z,v.y,n.x,n.z,n.y,uv.x,uv.y,*c))
    g[1].append(g[2][k])
 path=out/(name+'-prop.bytes')
 def string(f,s):
  b=s.encode();f.write(struct.pack('<H',len(b)));f.write(b)
 with path.open('wb') as f:
  f.write(b'SKM1');f.write(struct.pack('<I',len(data)))
  for label,(verts,idx,_) in data.items():
   tint,tex,em=materials[label];string(f,label);string(f,tex);f.write(struct.pack('<6f',*tint,*em));f.write(struct.pack('<II',len(verts),len(idx)))
   for v in verts:f.write(struct.pack('<11f',*v))
   f.write(struct.pack('<%dI'%len(idx),*idx))
 return dict(objects=len(objects),materials=len(data),triangles=sum(len(g[1])//3 for g in data.values()),bounds=[[min(v[i] for v in bounds) for i in range(3)],[max(v[i] for v in bounds) for i in range(3)]],bytes=path.stat().st_size)
stats={name:export(name,objects) for name,objects in groups.items()}
assert stats['bridge']['bounds'][0][0]>-3.65 and stats['bridge']['bounds'][1][0]<2.65
assert stats['bridge']['bounds'][1][2]<2 and stats['winch']['bounds'][1][2]<1.3
(out/'stats.json').write_text(json.dumps(stats,indent=2))
# Preview asset layout (source geometry is saved after export, editable by group).
for name,objects in groups.items():
 coll=bpy.data.collections.new(name.title());bpy.context.scene.collection.children.link(coll)
 for o in objects:
  for c in list(o.users_collection):c.objects.unlink(o)
  coll.objects.link(o)
  if name=='winch':o.location+=Vector((-3.61,4.05,.05))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'QuarryForkProps.blend'))
# Simple studio inspection only, not Unity output.
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=1120;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.world.color=(.12,.12,.12)
bpy.ops.mesh.primitive_plane_add(size=20,location=(0,4,-.05));ground=bpy.context.object;g=mat('Preview neutral ground',(.22,.24,.27));ground.data.materials.append(g)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,energy,size,col in [((-3,1,6),1250,5,(1,.82,.62)),((3,7,5),1100,4,(.68,.82,1))]:
 bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=energy;l.data.shape='DISK';l.data.size=size;l.data.color=col;aim(l,(0,4,.6))
bpy.ops.object.camera_add(location=(4.6,-2.4,4.1));cam=bpy.context.object;aim(cam,(-.6,4,.65));cam.data.type='ORTHO';cam.data.ortho_scale=8.8;scene.camera=cam
scene.render.filepath=str(out/'bridge-preview.png');bpy.ops.render.render(write_still=True)
bpy.ops.object.camera_add(location=(-2.04,2.35,2.18));cam=bpy.context.object;aim(cam,(-3.6,4.05,.68));cam.data.type='ORTHO';cam.data.ortho_scale=2.1;scene.camera=cam
scene.render.filepath=str(out/'winch-preview.png');bpy.ops.render.render(write_still=True)
print('QUARRY_ART_STAGING_PASS',json.dumps(stats),flush=True)
