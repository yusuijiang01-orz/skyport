"""Actually export merchant arcade meshes to bounded native SKF1, independently
test the exact packed Float32 street/arcade geometry. No Unity execution.
"""
import bpy,sys,pathlib,json,hashlib,struct,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from collections import defaultdict
args=sys.argv[sys.argv.index("--")+1:];out=pathlib.Path(args[0]);mode=args[1];assert mode in ("near","far")
preserve_bevels=mode=="near" and "beveled" in args[2:]
out.mkdir(parents=True,exist_ok=True)
p=pathlib.Path(bpy.data.filepath);manifest=json.loads(p.with_suffix(".json").read_text());assert hashlib.sha256(p.read_bytes()).hexdigest()==manifest["blend_sha256"]
game=bpy.data.collections["GAME · Royal merchants arcade architecture"];detail=bpy.data.collections["GAME · Actual original merchandise and window modules"]
assert len(bpy.data.libraries)==3 and all(q.filepath.startswith("//") and pathlib.Path(bpy.path.abspath(q.filepath)).is_file() for q in bpy.data.libraries)
root=p.parents[4]
for name,sha in manifest["original_sources_sha256"].items():
 f=root/name;assert f.is_file() and hashlib.sha256(f.read_bytes()).hexdigest()==sha,(name,f)
# Local visual bevels are stripped for native budget; keep all true structural
# walls, window metalwork, floor, merchandise. Far leaves actual roof core
# intact and omits separately authored individual tile overlays only.
local_groups={c.name for c in game.children_recursive}
for c in game.children_recursive:
 for ob in c.objects:
  for mod in ob.modifiers:
   if mod.type=="BEVEL" and not preserve_bevels:mod.show_viewport=False
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
instance_names={o.name for o in detail.objects};groups=defaultdict(list)
for inst in deps.object_instances:
 ob=inst.object
 if ob.type!="MESH":continue
 if inst.is_instance:
  if not inst.parent or inst.parent.original.name not in instance_names:continue
  name="Linked "+inst.parent.original.name
 else:
  ids=[c.name for c in ob.original.users_collection if c.name in local_groups]
  if not ids:continue
  if mode=="far" and "individual" in ob.original.name.lower() and "shingles" in ob.original.name.lower():continue
  name=ids[0]
 me=ob.to_mesh();me.calc_loop_triangles();normal=inst.matrix_world.to_3x3().inverted().transposed()
 for t in me.loop_triangles:
  if t.area<1e-10:continue
  color=tuple(int(v) for v in me.materials[t.material_index]["game_rgb"]);key=[]
  for k in (t.loops[0],t.loops[2],t.loops[1]):
   v=inst.matrix_world@me.vertices[me.loops[k].vertex_index].co
   n=(normal@me.corner_normals[k].vector).normalized()
   if n.length_squared<.89:n=(normal@t.normal).normalized()
   assert .97<n.length_squared<1.03,(name,n)
   key.append((v.x,v.z,v.y,n.x,n.z,n.y,*color,255))
  groups[name].append(key)
 ob.to_mesh_clear()
# Only on far level: simplify nonstructural approved props as independent
# 3D batches. No new geometry or missing asset is reconstructed. Never
# collapse the building shell, open arches, street floor or access.
if mode=="far":
 for name,tris in list(groups.items()):
  ratio=.34 if name.startswith("Linked Original compass fountain") else .52 if name.startswith("Linked Original venue") else 1
  if ratio==1:continue
  vv=[];ff=[];cache={};cm=[];ci={};faces=[]
  for tri in tris:
   face=[]
   for key in tri:
    xyz=(key[0],key[2],key[1])
    if xyz not in cache:cache[xyz]=len(vv);vv.append(xyz)
    face.append(cache[xyz])
   if len(set(face))<3:continue
   color=tuple(tri[0][6:9])
   if color not in ci:
    ci[color]=len(cm);m=bpy.data.materials.new("Far vertex material");m["game_rgb"]=color;cm.append(m)
   ff.append((face[0],face[2],face[1]));faces.append(ci[color])
  me=bpy.data.meshes.new("Far decorative simplification");me.from_pydata(vv,[],ff);me.update()
  for m in cm:me.materials.append(m)
  for face,idx in zip(me.polygons,faces):face.material_index=idx
  obj=bpy.data.objects.new("Far decorative simplification",me);bpy.context.scene.collection.objects.link(obj)
  mod=obj.modifiers.new("Far decorative-only LOD","DECIMATE");mod.decimate_type="COLLAPSE";mod.ratio=ratio;mod.use_collapse_triangulate=True
  bpy.context.view_layer.update();eo=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=eo.to_mesh();mesh.calc_loop_triangles();simp=[]
  for t in mesh.loop_triangles:
   if t.area<1e-10:continue
   col=tuple(int(v) for v in mesh.materials[t.material_index]["game_rgb"]);keys=[]
   for k in (t.loops[0],t.loops[2],t.loops[1]):
    v=mesh.vertices[mesh.loops[k].vertex_index].co;n=mesh.corner_normals[k].vector.normalized()
    if n.length_squared<.89:n=t.normal.normalized()
    if n.length_squared<.89:break
    keys.append((v.x,v.z,v.y,n.x,n.z,n.y,*col,255))
   if len(keys)==3:simp.append(keys)
  eo.to_mesh_clear();bpy.data.objects.remove(obj,do_unlink=True)
  assert len(simp)>0 and len(simp)<len(tris),(name,len(simp),len(tris))
  groups[name]=simp
stats={};i=0
for name,tris in sorted(groups.items()):
 v=[];ind=[];cache={};part=0
 def flush():
  global i,part,v,ind,cache
  if not ind:return
  assert len(v)<65535 and len(ind)<=150000
  raw=bytearray(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:raw+=struct.pack("<6f4B",*a)
  raw+=struct.pack("<"+"I"*len(ind),*ind)
  f=out/("merchant-%02d.bytes"%i);f.write_bytes(raw)
  stats[f.name]={"module":name,"module_part":part,"triangles":len(ind)//3,"vertices":len(v),"bytes":len(raw),"sha256":hashlib.sha256(raw).hexdigest()}
  i+=1;part+=1;v=[];ind=[];cache={}
 for tri in tris:
  extra=sum(k not in cache for k in tri)
  if len(v)+extra>58000 or len(ind)+3>120000:flush()
  for k in tri:
   if k not in cache:cache[k]=len(v);v.append(k)
   ind.append(cache[k])
 flush()
# Read the actual packed geometry again, not source meshes used to export.
vs=[];fs=[]
for f in sorted(out.glob("merchant-*.bytes")):
 raw=f.read_bytes();sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1" and nv<65535 and ni%3==0 and len(raw)==12+28*nv+4*ni
 k=len(vs)
 for i in range(nv):
  x,h,y=struct.unpack_from("<3f",raw,12+28*i);vs.append(Vector((x,y,h)))
 ind=struct.unpack_from("<"+"I"*ni,raw,12+28*nv);assert max(ind)<nv
 fs.extend((k+ind[j],k+ind[j+2],k+ind[j+1]) for j in range(0,ni,3))
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True);support=body=0
for a,b in manifest["routes"]:
 dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);n=math.ceil(l/.18)
 for side in (-.38,0,.38):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+t*dx-side*dy/l;y=a[1]+t*dy+side*dx/l
   hit=bvh.ray_cast(Vector((x,y,.14)),Vector((0,0,-1)),.25)[0];assert hit is not None and abs(hit.z)<.045,(mode,"ground",x,y,hit);support+=1
   q=Vector((x,y,.015))
   if old is not None:
    d=q-old
    for z in (.35,1.15,1.93):
     hit=bvh.ray_cast(old+Vector((0,0,z)),d.normalized(),d.length)[0];assert hit is None,(mode,"body",x,y,z,hit);body+=1
   old=q
assert support==manifest["route_ground_rays"] and body==manifest["route_body_rays"]
report={"mode":mode,"source_blend_sha256":manifest["blend_sha256"],"actual_ground_rays":support,"actual_body_rays":body,"mesh_parts":len(stats),"triangle_count":len(fs),"modules":stats,"static_candidate_only":True,"preserve_bevels":preserve_bevels}
(out/"mobile-stats.json").write_text(json.dumps(report,indent=2)+"\n")
print("MERCHANT_NATIVE",json.dumps({k:v for k,v in report.items() if k!="modules"}),flush=True)
