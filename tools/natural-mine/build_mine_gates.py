"""Original matched-width industrial mine gates and route plaques for SKM1.
Blender 4.3, existing CC0 maps, no navigational or collider changes.
"""
import bpy,sys,math,random,struct,json
from pathlib import Path
from mathutils import Vector
base=Path(__file__).resolve().parents[2];out=Path(sys.argv[sys.argv.index('--')+1]).resolve();out.mkdir(parents=True,exist_ok=True)
res=base/'SkyportUnity/Assets/Resources/NaturalMine';rng=random.Random(4912)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
materials={};cur=[];groups={}
def mat(name,tint,texture='',metal=0,em=(0,0,0)):
 m=bpy.data.materials.new(name);m.diffuse_color=(*tint,1);m.use_nodes=True
 bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*tint,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.57
 if texture:
  im=bpy.data.images.load(str(res/(texture+'-base.png')),check_existing=True);im.pack();tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=im
  mul=m.node_tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1);m.node_tree.links.new(tex.outputs['Color'],mul.inputs[1]);m.node_tree.links.new(mul.outputs[0],bs.inputs['Base Color'])
 bs.inputs['Emission Color'].default_value=(*em,1);bs.inputs['Emission Strength'].default_value=1;materials[name]=(tint,texture,em);return m
iron=mat('Gate forged iron',(.50,.57,.61),'iron',.68);edge=mat('Gate worn metal',(.82,.78,.66),'iron',.59);wood=mat('Gate weathered oak',(.93,.72,.48),'timber',0);rust=mat('Gate aged bronze',(.91,.55,.22),'iron',.54);teal=mat('Route winch enamel',(.16,.65,.53),'',.24,(.015,.11,.08));amber=mat('Route amber enamel',(1,.53,.075),'',.25,(.15,.055,.005))
def attach(o,name,m):
 o.name=name;o.data.materials.append(m);cur.append(o);return o
def box(name,p,sz,m,b=.006,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=sz;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if rot:o.rotation_euler=rot
 attach(o,name,m)
 if b:
  mod=o.modifiers.new('Worn edges','BEVEL');mod.width=b;mod.segments=1;bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
def beam(name,a,b,w,h,m,bevel=.004):
 a,b=Vector(a),Vector(b);d=b-a;o=box(name,(a+b)*.5,(w,h,d.length),m,bevel);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return o
def cyl(name,a,b,r,m,segments=8):
 a,b=Vector(a),Vector(b);d=b-a;bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=r,depth=d.length,location=(a+b)*.5);o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return attach(o,name,m)
def rivet(x,z,depth=.15):
 for side in (-1,1):cyl('Forged rivet',(x,side*depth,z),(x,side*(depth+.018),z),.029,edge,6)
for key,width in [('gate-wide',10),('gate-west',2.4),('gate-east',4)]:
 cur=[];N=math.ceil(width/.44);step=width/N
 # A heavy timber brace across the top and base, iron channel and real fasteners.
 for z in (.145,2.205):
  box('Main cedar crossbeam',(0,0,z),(width-.035,.24,.22),wood,.016)
  for side in (-1,1):box('Iron reinforcing band',(0,side*.137,z),(width-.055,.035,.118),iron,.006)
  for i in range(N):rivet((i-(N-1)*.5)*step,z,.155)
 for i in range(N):
  x=(i-(N-1)*.5)*step;thick=.104 if i%5==0 or i in (0,N-1) else .072
  box('Rusted upright',(x,0,1.18),(thick,.124,2.09),iron,.008)
  # Thin worn edge gives readable metal at normal game distance.
  box('Worn front edge',(x,-.066,1.17),(.022,.014,1.86),edge,.002)
  for z in (.34,2.02):box('Socket collar',(x,0,z),(thick+.032,.151,.09),rust,.008)
  if i%5==0:
   box('Central brace',(x,0,1.18),(.15,.17,1.93),iron,.007);rivet(x,1.08,.095);rivet(x,1.28,.095)
 # Thin structural locking rail; gaps elsewhere keep the chamber readable.
 box('Locking rail',(0,0,1.21),(width-.05,.135,.12),iron,.009)
 panels=max(1,round(width/2.6))
 for i in range(panels):
  x=-width/2+(i+.5)*width/panels;platew=min(.71,width/panels*.65)
  box('Recessed lock plate',(x,-.107,1.21),(platew,.10,.31),edge,.018)
  box('Black inset',(x,-.166,1.21),(platew-.12,.024,.21),iron,.006)
  for dx in (-platew*.39,platew*.39):rivet(x+dx,1.21,.165)
  if key=='gate-wide':
   for j in range(3):beam('Brass chevron',(x-.15+j*.12,-.187,1.16),(x-.07+j*.12,-.187,1.26),.025,.02,rust,.003)
 if key=='gate-west':
  # West route: a small green winch symbol, cut into an iron signboard.
  x=0;z=1.21;cy=-.195
  for j in range(10):
   a=math.tau*j/10;b=math.tau*(j+1)/10;p=(x+.085*math.cos(a),cy,z+.085*math.sin(a));q=(x+.085*math.cos(b),cy,z+.085*math.sin(b));cyl('Winch symbol',p,q,.013,teal,6)
   if j%2==0:cyl('Winch spokes',(x,cy,z),p,.009,teal,6)
 elif key=='gate-east':
  for x in (-width*.25,width*.25):
   for a,b in [((x,-.20,1.30),(x-.075,-.20,1.20)),((x-.075,-.20,1.20),(x,-.20,1.115)),((x,-.20,1.115),(x+.075,-.20,1.20)),((x+.075,-.20,1.20),(x,-.20,1.30))]:cyl('Amber route glyph',a,b,.014,amber,6)
 groups[key]=cur
bpy.context.view_layer.update()
# Planar, aligned grain/metal textures; group triangle list, SKM1 Y-up.
def export(name,objs):
 data={};bounds=[]
 for o in objs:
  me=o.data;uv=me.uv_layers.active or me.uv_layers.new();off=rng.random();extent=[max(v.co[i] for v in me.vertices)-min(v.co[i] for v in me.vertices) for i in range(3)];long=max(range(3),key=lambda i:extent[i])
  for f in me.polygons:
   axis=max(range(3),key=lambda i:abs(f.normal[i]));axes=[i for i in range(3) if i!=axis]
   if long in axes:axes.remove(long);axes.append(long)
   for li in f.loop_indices:
    v=me.vertices[me.loops[li].vertex_index].co;uv.data[li].uv=(v[axes[0]]*1.9+off,v[axes[1]]*.91+off*.42)
  me.calc_loop_triangles();normal=o.matrix_world.to_3x3().inverted().transposed()
  for tri in me.loop_triangles:
   label=me.materials[tri.material_index].name;g=data.setdefault(label,[[],[],{}]);n=(normal@me.polygons[tri.polygon_index].normal).normalized()
   for j in (0,2,1):
    p=o.matrix_world@me.vertices[tri.vertices[j]].co;uv=me.uv_layers.active.data[tri.loops[j]].uv;bounds.append(tuple(p));k=tuple(round(c,5) for c in (*p,*n,*uv))
    if k not in g[2]:
     light=max(0,n.dot(Vector((-.4,-.7,.64)).normalized()));c=(.48+.42*light,.49+.40*light,.51+.38*light);g[2][k]=len(g[0]);g[0].append((p.x,p.z,p.y,n.x,n.z,n.y,uv.x,uv.y,*c))
    g[1].append(g[2][k])
 path=out/(name+'-prop.bytes')
 def string(f,s):
  b=s.encode();f.write(struct.pack('<H',len(b)));f.write(b)
 with path.open('wb') as f:
  f.write(b'SKM1');f.write(struct.pack('<I',len(data)))
  for label,(verts,ix,_) in data.items():
   tint,tex,em=materials[label];string(f,label);string(f,tex);f.write(struct.pack('<6f',*tint,*em));f.write(struct.pack('<2I',len(verts),len(ix)))
   for v in verts:f.write(struct.pack('<11f',*v))
   f.write(struct.pack('<%dI'%len(ix),*ix))
 return dict(triangles=sum(len(g[1])//3 for g in data.values()),groups=len(data),bounds=[[min(p[i] for p in bounds) for i in range(3)],[max(p[i] for p in bounds) for i in range(3)]],bytes=path.stat().st_size)
stats={k:export(k,o) for k,o in groups.items()}
for k,w in [('gate-wide',10),('gate-west',2.4),('gate-east',4)]:
 s=stats[k];assert s['triangles']<9000 and s['bounds'][0][0]>=-w/2-.01 and s['bounds'][1][0]<=w/2+.01 and s['bounds'][1][2]<2.40 and s['bounds'][0][2]>=0 and max(abs(s['bounds'][0][1]),abs(s['bounds'][1][1]))<.25
(out/'stats.json').write_text(json.dumps(stats,indent=2));
for key,objs in groups.items():
 coll=bpy.data.collections.new(key);bpy.context.scene.collection.children.link(coll)
 for o in objs:
  for c in list(o.users_collection):c.objects.unlink(o)
  coll.objects.link(o)
  if key=='gate-west':o.location+=Vector((-3.2,-1.5,0))
  if key=='gate-east':o.location+=Vector((2.2,-1.5,0))
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out/'MineGates.blend'))
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=1280;scene.render.resolution_y=800;scene.render.resolution_percentage=100;scene.world.color=(.07,.08,.11)
def aim(o,t):o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.mesh.primitive_plane_add(size=25,location=(0,0,0));bpy.context.object.data.materials.append(mat('Studio stone',(.28,.3,.33),'slate'))
for loc,n,size,c in [((-4,-5,5),1700,5,(1,.73,.49)),((5,2,4),1800,5,(.61,.76,1))]:
 bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=n;l.data.size=size;l.data.color=c;aim(l,(0,-.5,1.15))
bpy.ops.object.camera_add(location=(3,-9,4.7));cam=bpy.context.object;aim(cam,(0,-.5,1.15));cam.data.type='ORTHO';cam.data.ortho_scale=12;scene.camera=cam
scene.render.filepath=str(out/'gates-preview.png');bpy.ops.render.render(write_still=True)
# close individual route marks without overlapping the large rear gate
for key,x in [('gate-west',-3.2),('gate-east',2.2)]:
 cam.location=(x+.9,-5.0,2.9);aim(cam,(x,-1.5,1.2));cam.data.ortho_scale=4.6 if key=='gate-east' else 3.3;scene.render.filepath=str(out/(key+'-preview.png'));bpy.ops.render.render(write_still=True)
print('MINE_GATE_ART_PASS',json.dumps(stats),flush=True)