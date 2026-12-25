"""Pack the actual deterministic same-source near/far author variants as SKF1,
then independently read every packed float32 vertex and recheck all actual routes.
Not connected to runtime. Never substitutes a collision-only model."""
import bpy,sys,pathlib,json,hashlib,struct,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from collections import defaultdict
args=sys.argv[sys.argv.index("--")+1:];out=pathlib.Path(args[0]);source=pathlib.Path(args[1]);out.mkdir(parents=True,exist_ok=True)
p=pathlib.Path(bpy.data.filepath);meta=json.loads(p.with_suffix(".json").read_text())
h=lambda q:hashlib.sha256(q.read_bytes()).hexdigest()
assert meta["quality"] in ("near","far") and h(p)==meta["blend_sha256"] and h(source)==meta["author_source_sha256"]
g=bpy.data.collections["GAME · Eastern cathedral"];stats={};counter=0
for obj in g.objects:
 if obj.type!="MESH":continue
 mesh=obj.data;mesh.calc_loop_triangles();matrix=obj.matrix_world;normal=matrix.to_3x3().inverted().transposed()
 v=[];idx=[];cache={};part=0
 def flush():
  global counter,part,v,idx,cache
  if not idx:return
  data=bytearray(struct.pack("<4sII",b"SKF1",len(v),len(idx)))
  for q in v:data+=struct.pack("<6f4B",*q)
  data+=struct.pack("<"+"I"*len(idx),*idx)
  f=out/f"cathedral-{counter:02d}.bytes";f.write_bytes(data)
  stats[f.name]={"module":obj.name,"part":part,"vertices":len(v),"triangles":len(idx)//3,"bytes":len(data),"sha256":h(f)}
  counter+=1;part+=1;v=[];idx=[];cache={}
 for t in mesh.loop_triangles:
  if t.area<1e-10:continue
  mat=mesh.materials[t.material_index];c=tuple(mat["game_rgb"]);tri=[]
  for loop in (t.loops[0],t.loops[2],t.loops[1]):
   x=matrix@mesh.vertices[mesh.loops[loop].vertex_index].co;n=(normal@mesh.corner_normals[loop].vector).normalized()
   if n.length_squared<.89:n=(normal@t.normal).normalized()
   if n.length_squared<.89:break
   tri.append((x.x,x.z,x.y,n.x,n.z,n.y,*c,255))
  if len(tri)!=3:continue
  if len(v)+sum(q not in cache for q in tri)>58000 or len(idx)+3>120000:flush()
  for q in tri:
   if q not in cache:cache[q]=len(v);v.append(q)
   idx.append(cache[q])
 flush()
# All support is checked directly against what the engine would load.
vv=[];ff=[]
for f in sorted(out.glob("cathedral-*.bytes")):
 raw=f.read_bytes();sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1" and 0<nv<65535 and ni%3==0 and len(raw)==12+28*nv+4*ni
 ix=len(vv)
 for i in range(nv):
  x,z,y,nx,nz,ny=struct.unpack_from("<6f",raw,12+28*i)
  assert all(math.isfinite(q) for q in (x,y,z,nx,ny,nz)) and .9<nx*nx+ny*ny+nz*nz<1.1
  assert abs(x)<23.5 and -20<y<20 and -.05<z<52
  vv.append(Vector((x,y,z)))
 ii=struct.unpack_from("<"+"I"*ni,raw,12+28*nv);assert max(ii)<nv
 ff.extend((ix+ii[j],ix+ii[j+2],ix+ii[j+1]) for j in range(0,ni,3))
bvh=BVHTree.FromPolygons(vv,ff,all_triangles=True);ground=body=0
for a,b in meta["routes"]:
 dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);n=math.ceil(l/.23)
 for side in (-.38,0,.38):
  old=None
  for i in range(n+1):
   x=a[0]+i/n*dx-side*dy/l;y=a[1]+i/n*dy+side*dx/l
   hit=bvh.ray_cast(Vector((x,y,.21)),Vector((0,0,-1)),.30)[0]
   assert hit is not None and -.005<=hit.z<=.085,("packed floor",x,y,hit)
   ground+=1;q=Vector((x,y,hit.z))
   if old is not None:
    delta=q-old
    for z in (.36,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,z)),delta.normalized(),delta.length)[0]
     assert hit is None,("packed body",x,y,z,hit)
     body+=1
   old=q
assert (ground,body)==(meta["route_ground_rays"],meta["route_body_rays"])
r={"mode":meta["quality"],"author_source_sha256":meta["author_source_sha256"],"variant_source_sha256":meta["blend_sha256"],"variant_triangles":meta["geometry_triangles"],"triangle_count":len(ff),"actual_ground_rays":ground,"actual_body_rays":body,"mesh_parts":len(stats),"modules":stats,"static_candidate_only":True}
(out/"mobile-stats.json").write_text(json.dumps(r,indent=2)+"\n")
print("CATHEDRAL_NATIVE",json.dumps({k:v for k,v in r.items() if k!="modules"}),flush=True)
