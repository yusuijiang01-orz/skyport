"""Export the five original Astra FK models as bounded mobile native skin resources.
All-quad source is read-only. Unity requires triangulation; only the runtime copy is simplified.
"""
import bpy,sys,pathlib,struct,json,math,hashlib
from mathutils import Vector
from collections import defaultdict
src,out=map(pathlib.Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True)
spec=[
 ('01_Ember_Forge','astra-ember',2.05,'height',.55),
 ('02_Suncrown','astra-suncrown',1.36,'width',.44),
 ('03_Jade_Carapace','astra-jade',1.36,'width',.44),
 ('04_Hearthguard','astra-hearthguard',2.15,'height',.32),
 ('05_Tide_Aegis','astra-tide',2.05,'height',.46),
]
def xyz(v):return (float(v.x),float(v.z),float(v.y))
def srgb(v):return max(0.,min(1.,12.92*v if v<=.0031308 else 1.055*v**(1/2.4)-.055))
def string(f,s):
 b=s.encode();f.write(struct.pack('<H',len(b)));f.write(b)
reports=[]
for filename,key,target,mode,ratio in spec:
 path=src/(filename+'.blend')
 bpy.ops.wm.open_mainfile(filepath=str(path))
 arm=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
 objs=[o for o in bpy.context.scene.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object==arm for m in o.modifiers)]
 quads=sum(len(o.data.polygons) for o in objs)
 assert quads<=60000 and all(len(f.vertices)==4 for o in objs for f in o.data.polygons)
 coords=[o.matrix_world@v.co for o in objs for v in o.data.vertices]
 lo=[min(v[i] for v in coords) for i in range(3)];hi=[max(v[i] for v in coords) for i in range(3)]
 k=0 if mode=='width' else 2; scale=target/(hi[k]-lo[k]); origin=Vector((0,0,lo[2]))
 point=lambda v:xyz((v-origin)*scale)
 bones=list(arm.data.bones);ids={b.name:i for i,b in enumerate(bones)}
 def mapbone(n):
  if mode=='width':
   if n=='Thorax':return 'chest'
   if n=='Head':return 'head'
   if n.startswith('Mandible.'):return 'jaw_'+('L' if n[-1]=='R' else 'R')
   if n.startswith(('Coxa.','Tibia.')):
    part,i,side=n.split('.');return 'leg_'+('L' if side=='R' else 'R')+str(int(i)-1)+('_upper' if part=='Coxa' else '_lower')
  else:
   names={'Root':'root','Pelvis':'pelvis','Chest':'chest','Head':'head','Hammer':'hammer','Shield':'shield'}
   if n in names:return names[n]
   parts={'UpperArm':'upper_arm','Forearm':'forearm','Hand':'hand','Thigh':'thigh','Shin':'shin','Foot':'foot'}
   if '.' in n:
    a,b=n.split('.',1)
    if a in parts:return parts[a]+'.'+b
  return n
 aliases=[mapbone(b.name) for b in bones];assert len(set(aliases))==len(bones)
 matlist=[];matids={};by_mat=defaultdict(list);verts=[];lookup={};tex_names={}
 def material(m):
  if m.name in matids:return matids[m.name]
  bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
  base=tuple(srgb(float(c)) for c in bs.inputs['Base Color'].default_value[:3])
  em=tuple(float(c)*min(2.,bs.inputs['Emission Strength'].default_value)*.5 for c in bs.inputs['Emission Color'].default_value[:3])
  tex=''
  link=bs.inputs['Base Color'].links
  if link and link[0].from_node.type=='TEX_IMAGE':
   img=link[0].from_node.image
   tex='astra-'+pathlib.Path(img.name).stem.lower()
   if not (out/(tex+'.png')).exists():
    cp=img.copy();cp.scale(512,512);cp.filepath_raw=str(out/(tex+'.png'));cp.file_format='PNG';cp.save();bpy.data.images.remove(cp)
   base=(1.,1.,1.)
  matids[m.name]=len(matlist);matlist.append(('Astra '+m.name,tex,base,em));return matids[m.name]
 triangles=0
 for ob in objs:
  # Authored mesh parts are 100% assigned to one FK joint; no weight guessing.
  assert len(ob.vertex_groups)==1 and all(len(v.groups)==1 and abs(v.groups[0].weight-1)<.001 for v in ob.data.vertices)
  boneid=ids[ob.vertex_groups[0].name]
  # Evaluate a duplicate with only decimation, not the armature modifier.
  copy=ob.copy();copy.data=ob.data.copy();bpy.context.scene.collection.objects.link(copy)
  copy.modifiers.clear()
  if len(copy.data.polygons)>180:
   mod=copy.modifiers.new('Mobile runtime collapse','DECIMATE');mod.ratio=min(1.,max(ratio,180/len(copy.data.polygons)))
  dg=bpy.context.evaluated_depsgraph_get();ev=copy.evaluated_get(dg);d=ev.to_mesh(preserve_all_data_layers=True,depsgraph=dg)
  d.calc_loop_triangles();uv=d.uv_layers.active.data
  normalmat=copy.matrix_world.to_3x3().inverted().transposed()
  for t in d.loop_triangles:
   if t.area<1e-12:continue
   mid=material(d.materials[t.material_index]);triangles+=1
   for li in (t.loops[0],t.loops[2],t.loops[1]):
    vi=d.loops[li].vertex_index
    n=xyz((normalmat@d.corner_normals[li].vector).normalized())
    rec=point(copy.matrix_world@d.vertices[vi].co)+n+tuple(uv[li].uv)+(boneid,)
    if rec not in lookup:lookup[rec]=len(verts);verts.append(rec)
    by_mat[mid].append(lookup[rec])
  ev.to_mesh_clear();bpy.data.objects.remove(copy,do_unlink=True)
 assert 0<triangles<=quads*2 and len(verts)<=200000 and len(matlist)<=16
 assert all(math.isfinite(float(v)) for rec in verts for v in rec)
 heads={aliases[i]:point(arm.matrix_world@bone.head_local) for i,bone in enumerate(bones)}
 with (out/(key+'.bytes')).open('wb') as f:
  f.write(struct.pack('<4s4i',b'SKB1',len(bones),len(matlist),len(verts),triangles))
  for i,bone in enumerate(bones):
   parent=ids[bone.parent.name] if bone.parent else -1;assert parent<i
   string(f,aliases[i]);f.write(struct.pack('<i3f',parent,*heads[aliases[i]]))
  for name,tex,base,em in matlist:string(f,name);string(f,tex);f.write(struct.pack('<6f',*base,*em))
  for v in verts:f.write(struct.pack('<8fH',*v))
  for i in range(len(matlist)):
   ind=by_mat[i];f.write(struct.pack('<i',len(ind)));f.write(struct.pack('<'+'I'*len(ind),*ind))
 reports.append(dict(name=filename,key=key,source_sha256=hashlib.sha256(path.read_bytes()).hexdigest(),source_quads=quads,runtime_triangles=triangles,runtime_vertices=len(verts),materials=matlist,bones=heads,extent=[(hi[i]-lo[i])*scale for i in range(3)],scale=scale))
 print('ASTRA_EXPORT',key,quads,triangles,len(verts),len(matlist),len(bones),flush=True)
(out/'astra-export-report.json').write_text(json.dumps(reports,indent=2),encoding='utf8')
