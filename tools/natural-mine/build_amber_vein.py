"""Original amber ore outcrop for the existing breakable target (visual only).
Uses the existing CC0 slate and SKM1 asset format. No navigation changes.
Run Blender -b -t 4 -P this.py -- <staging directory>.
"""
import bpy,sys,math,random,struct,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
base=Path(__file__).resolve().parents[2];out=Path(sys.argv[sys.argv.index('--')+1]).resolve();out.mkdir(parents=True,exist_ok=True)
res=base/'SkyportUnity/Assets/Resources/NaturalMine';rng=random.Random(14284)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
materials={};objects=[]
def material(name,tint,tex='',em=(0,0,0),mineral=False):
 m=bpy.data.materials.new(name);m.diffuse_color=(*tint,1);m.use_nodes=True
 bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*tint,1);bs.inputs['Roughness'].default_value=.25 if mineral else .8
 if mineral:
  bs.inputs['Coat Weight'].default_value=.48;bs.inputs['Coat Roughness'].default_value=.16;bs.inputs['IOR'].default_value=1.53
  nodes=m.node_tree.nodes;links=m.node_tree.links
  coord=nodes.new('ShaderNodeTexCoord');noise=nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=4.8;noise.inputs['Detail'].default_value=3.0;links.new(coord.outputs['Generated'],noise.inputs['Vector'])
  wave=nodes.new('ShaderNodeTexWave');wave.wave_type='BANDS';wave.bands_direction='Z';wave.inputs['Scale'].default_value=1.45;wave.inputs['Distortion'].default_value=1.1;wave.inputs['Detail Scale'].default_value=1.8;links.new(coord.outputs['Generated'],wave.inputs['Vector'])
  colors=nodes.new('ShaderNodeValToRGB');colors.color_ramp.elements[0].position=.12;colors.color_ramp.elements[0].color=(*tuple(c*.73 for c in tint),1);colors.color_ramp.elements[1].position=.93;colors.color_ramp.elements[1].color=(*tuple(min(1,c*1.13+.006) for c in tint),1);links.new(wave.outputs['Color'],colors.inputs['Fac'])
  mul=nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=.28;links.new(colors.outputs['Color'],mul.inputs[1]);links.new(noise.outputs['Fac'],mul.inputs[2]);links.new(mul.outputs[0],bs.inputs['Base Color'])
  bs.inputs['Roughness'].default_value=.22

 if tex:
  im=bpy.data.images.load(str(res/(tex+'-base.png')),check_existing=True);im.pack();t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=im
  mul=m.node_tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1);m.node_tree.links.new(t.outputs['Color'],mul.inputs[1]);m.node_tree.links.new(mul.outputs[0],bs.inputs['Base Color'])
 bs.inputs['Emission Color'].default_value=(*em,1);bs.inputs['Emission Strength'].default_value=1
 materials[name]=(tint,tex,em);return m
slate=material('Amber host stone',(.65,.60,.54),'slate')
facets=[material('Crystal_amber_facet_'+str(i),t,'',e,True) for i,(t,e) in enumerate([((.77,.27,.045),(.05,.012,.002)),((1,.56,.10),(.13,.046,.006)),((.98,.82,.34),(.19,.10,.017)),((.52,.15,.026),(.036,.006,.001))])]
def add(o,name,mat):
 o.name=name;o.data.materials.append(mat);objects.append(o);return o
# Low irregular host-rock beds, each mineral root deliberately embedded in stone.
for x,y,z,s in [(0,0,.095,(.66,.39,.21)),(-.38,.16,.10,(.35,.24,.16)),(.39,-.12,.085,(.31,.26,.17))]:
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3,radius=1,location=(x,y,z));o=bpy.context.object
 for v in o.data.vertices:v.co*=rng.uniform(.91,1.10)
 o.scale=s;add(o,'Fractured slate host',slate)
 for p in o.data.polygons:p.use_smooth=True
# Ray-cast against the actual host rocks: no detached/floating shards.
bpy.context.view_layer.update();hv=[];hf=[]
for o in objects:
 start=len(hv);hv.extend([o.matrix_world@v.co for v in o.data.vertices]);hf.extend([tuple(start+j for j in f.vertices) for f in o.data.polygons])
host=BVHTree.FromPolygons(hv,hf);root_clearance=[]
# Real hexagonal prisms, offset growth rings and oblique termination planes.
def crystal(name,root,tip,r,seed):
 g=random.Random(seed);a,b=Vector(root),Vector(tip);before=a.copy()
 for _ in range(8):
  hit,_,_,_=host.ray_cast(Vector((a.x,a.y,2)),Vector((0,0,-1)),4)
  if hit is not None:break
  a.x*=.88;a.y*=.88
 assert hit is not None,name
 a.z=min(a.z,hit.z-.035);b+=a-before;root_clearance.append(hit.z-a.z)
 d=b-a;axis=d.normalized();u=axis.cross(Vector((0,1,0))).normalized();v=axis.cross(u);N=6;vtx=[];faces=[]
 tilt=g.uniform(-.3,.3);phase=g.random()*math.tau
 for h,rr in [(0,.76),(.15,1),(.76,.89),(.91,.69)]:
  for j in range(N):
   t=phase+math.tau*j/N;rad=r*rr*(.90+.18*g.random());vtx.append(a+d*h+(u*math.cos(t)+v*math.sin(t))*rad)
 apex=b+u*r*tilt+v*r*.15;vtx.append(apex)
 for ring in range(3):
  for j in range(N):faces.append((ring*N+j,ring*N+(j+1)%N,(ring+1)*N+(j+1)%N,(ring+1)*N+j))
 for j in range(N):faces.append((3*N+j,3*N+(j+1)%N,24))
 faces.append(tuple(reversed(range(N))))
 me=bpy.data.meshes.new(name);me.from_pydata(vtx,[],faces);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);objects.append(o)
 for m in facets:me.materials.append(m)
 for poly in me.polygons:poly.material_index=(2 if poly.index>=18 else g.choices([0,1,2,3],[4,5,1,2])[0]);poly.use_smooth=False
 return o
for i,(a,b,r) in enumerate([((-.02,-.04,.11),(.07,-.04,1.27),.22),((-.3,.05,.11),(-.52,.08,.91),.16),((.26,.08,.10),(.51,.15,.81),.16),((-.2,-.19,.14),(-.32,-.37,.62),.12),((.23,-.16,.12),(.39,-.29,.51),.105),((.08,.22,.095),(.14,.33,.77),.13),((-.46,.18,.12),(-.65,.24,.44),.10),((.44,.08,.09),(.62,.16,.39),.09),((-.06,-.30,.12),(-.14,-.39,.42),.075),((.05,.28,.11),(-.15,.4,.55),.09)]):crystal('Amber growth %02d'%i,a,b,r,410+i)
# Embedded small fractures and fragment tips sit outside the main cluster.
for i in range(7):
 x=rng.uniform(-.64,.64);y=rng.uniform(-.30,.32);r=rng.uniform(.035,.066);crystal('Amber fragment %02d'%i,(x,y,.11),(x+rng.uniform(-.045,.045),y+.015,rng.uniform(.22,.36)),r,700+i)
for o in objects:
 me=o.data;uv=me.uv_layers.active or me.uv_layers.new(name='Planar detail UV')
 for p in me.polygons:
  axis=max(range(3),key=lambda i:abs(p.normal[i]));axes=[i for i in range(3) if i!=axis]
  for li in p.loop_indices:
   v=me.vertices[me.loops[li].vertex_index].co;uv.data[li].uv=(v[axes[0]]*2.2,v[axes[1]]*2.2)
bpy.context.view_layer.update();data={};bounds=[]
for o in objects:
 me=o.data;me.calc_loop_triangles();normal=o.matrix_world.to_3x3().inverted().transposed()
 for tri in me.loop_triangles:
  name=me.materials[tri.material_index].name;g=data.setdefault(name,[[],[],{}]);n=(normal@me.polygons[tri.polygon_index].normal).normalized()
  for j in (0,2,1):
   v=o.matrix_world@me.vertices[tri.vertices[j]].co;uv=me.uv_layers.active.data[tri.loops[j]].uv;bounds.append(tuple(v));n=(normal@(me.vertices[tri.vertices[j]].normal if me.polygons[tri.polygon_index].use_smooth else me.polygons[tri.polygon_index].normal)).normalized();key=tuple(round(c,5) for c in (*v,*n,*uv))
   if key not in g[2]:
    l=max(0,n.dot(Vector((-.34,-.69,.64)).normalized()));c=(.47+.46*l,.45+.39*l,.42+.32*l);g[2][key]=len(g[0]);g[0].append((v.x,v.z,v.y,n.x,n.z,n.y,uv.x,uv.y,*c))
   g[1].append(g[2][key])
path=out/'amber-prop.bytes'
def string(f,s):
 b=s.encode();f.write(struct.pack('<H',len(b)));f.write(b)
with path.open('wb') as f:
 f.write(b'SKM1');f.write(struct.pack('<I',len(data)))
 for label,(verts,idx,_) in data.items():
  tint,tex,em=materials[label];string(f,label);string(f,tex);f.write(struct.pack('<6f',*tint,*em));f.write(struct.pack('<II',len(verts),len(idx)))
  for v in verts:f.write(struct.pack('<11f',*v))
  f.write(struct.pack('<%dI'%len(idx),*idx))
stats={'triangles':sum(len(g[1])//3 for g in data.values()),'groups':len(data),'bounds':[[min(v[i] for v in bounds) for i in range(3)],[max(v[i] for v in bounds) for i in range(3)]],'bytes':path.stat().st_size,'minimum_root_embedding':min(root_clearance)}
assert stats['triangles']<2600 and stats['bounds'][1][2]<1.36 and stats['bounds'][0][0]>-.9 and stats['bounds'][1][0]<.9
(out/'stats.json').write_text(json.dumps(stats,indent=2));bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out/'AmberVein.blend'))
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=1120;scene.render.resolution_y=840;scene.render.resolution_percentage=100;scene.world.color=(.065,.074,.10)
bpy.ops.mesh.primitive_plane_add(size=10,location=(0,0,-.12));bpy.context.object.data.materials.append(slate)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,energy,size,col in [((-2,-2,3),400,3,(1,.72,.43)),((2,1,2),360,2,(.60,.76,1))]:
 bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=energy;l.data.shape='DISK';l.data.size=size;l.data.color=col;aim(l,(0,0,.4))
bpy.ops.object.camera_add(location=(2,-3,2.0));cam=bpy.context.object;aim(cam,(0,0,.52));cam.data.type='ORTHO';cam.data.ortho_scale=2.05;scene.camera=cam
scene.render.filepath=str(out/'amber-preview.png');bpy.ops.render.render(write_still=True);print('AMBER_ART_STAGING_PASS',json.dumps(stats),flush=True)