"""Prepare SKB1 staging binary from real mobile Quartz reference. No gameplay or repo edits.
Uses old runtime coordinate convention, authored hard-part rigid weights, existing slate texture.
Native reference pivots will be compared with UniRig before integration.
"""
import bpy,sys,pathlib,struct,json,math
from mathutils import Vector,Matrix
from collections import defaultdict
out=pathlib.Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
arm=bpy.data.objects['Quartz reference rig'];bones=list(arm.data.bones);ids={b.name:i for i,b in enumerate(bones)}
objs=[o for o in bpy.data.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object==arm for m in o.modifiers)];assert len(objs)==18 and len(bones)==18
# Preserve original gameplay scale; new design has no tail. x width, y length, z height (Blender).
scale=Vector((.52,.76,.60));S=Matrix.Diagonal(scale);N=S.inverted().transposed()
xyz=lambda v:(float(v.x),float(v.z),float(v.y))
def point(v):return xyz(S@v)
def srgb(c):return tuple(12.92*x if x<.0031308 else 1.055*x**(1/2.4)-.055 for x in c[:3])
# The artist's procedural texture itself is not baked into this stage. Use source base colors and project real scanned slate.
matlist=[];materials={};by_mat=defaultdict(list);verts=[];lookup={};report={};triangles=0
for o in objs:
 d=o.data;d.calc_loop_triangles();normalmat=N@o.matrix_world.to_3x3().inverted().transposed()
 weights=[];part=o.name
 for v in d.vertices:
  pairs=[(g.weight,ids[o.vertex_groups[g.group].name]) for g in v.groups if o.vertex_groups[g.group].name in ids and g.weight>1e-5]
  assert len(pairs)==1 and abs(pairs[0][0]-1)<1e-4,(o.name,v.index,pairs);weights.append(pairs[0][1])
 coords=[point(o.matrix_world@v.co) for v in d.vertices];report[part]={'min':[min(v[k] for v in coords) for k in range(3)],'max':[max(v[k] for v in coords) for k in range(3)],'triangles':len(d.loop_triangles)}
 for t in d.loop_triangles:
  m=d.materials[t.material_index];name=m.name
  if name not in materials:
   bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');base=srgb(m.diffuse_color)
   em=tuple(float(c)*min(1.2,bs.inputs['Emission Strength'].default_value)*.6 for c in bs.inputs['Emission Color'].default_value[:3]);rock=name.startswith('Gneiss') or name=='Deep slate';tex='beast-slate-base' if rock else ''
   runtime='Quartz Crystal '+name if name.startswith('Beryl') or name=='Bright edges' else 'Quartz '+name
   materials[name]=len(matlist);matlist.append((runtime,tex,base,em))
  mid=materials[name];triangles+=1
  p0,p1,p2=[Vector(coords[i]) for i in t.vertices];face=tuple((p2-p0).cross(p1-p0).normalized());assert sum(v*v for v in face)>.99;axis=max(range(3),key=lambda k:abs(face[k])); uvaxes=([1,2],[0,2],[0,1])[axis]
  for li in (t.loops[0],t.loops[2],t.loops[1]):
   vi=d.loops[li].vertex_index;v=coords[vi];n=xyz((normalmat@d.corner_normals[li].vector).normalized());n=face if sum(q*q for q in n)<.98 else n;uv=tuple(v[k]*1.2 for k in uvaxes)
   key=v+n+uv+(weights[vi],)
   if key not in lookup:lookup[key]=len(verts);verts.append(key)
   by_mat[mid].append(lookup[key])
assert triangles==19318 and len(verts)<=65535 and len(matlist)<=16,(triangles,len(verts),len(matlist))
def string(f,s):
 b=s.encode('utf8');f.write(struct.pack('<H',len(b)));f.write(b)
heads={}
with (out/'quartz.bytes').open('wb') as f:
 f.write(struct.pack('<4s4i',b'SKB1',len(bones),len(matlist),len(verts),triangles))
 for i,b in enumerate(bones):
  parent=ids[b.parent.name] if b.parent else -1;assert parent<i;head=point(arm.matrix_world@b.head_local);heads[b.name]=head;string(f,b.name);f.write(struct.pack('<i3f',parent,*head))
 for name,tex,base,em in matlist:string(f,name);string(f,tex);f.write(struct.pack('<6f',*base,*em))
 for v in verts:f.write(struct.pack('<8fH',*v))
 for i in range(len(matlist)):
  ind=by_mat[i];f.write(struct.pack('<i',len(ind)));f.write(struct.pack('<'+'I'*len(ind),*ind))
# Paw effect contact tip computed from actual visible mesh extent.
contact={}
for side in ['L','R']:
 n='fore_'+side+'_paw';head=heads[n];p=report[n];contact[side]=[0,p['min'][1]-head[1],p['min'][2]-head[2]]
result=dict(kind='Native rigid reference staging only',scale_blender=list(scale),bones=heads,triangles=triangles,vertices=len(verts),materials=matlist,part_bounds=report,fore_contact_offset=contact)
(out/'quartz-skb1-report.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('SKB1_STAGING_PASS',len(bones),len(matlist),len(verts),triangles,contact)
