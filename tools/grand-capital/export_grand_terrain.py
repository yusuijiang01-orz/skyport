"""Read saved capital assembly, verify its relative linked .blend sources,
bake actual mobile-ready terrain groups into SKF1, retest all authored routes.
The three linked landmarks retain their separate already-tested LOD pipelines.
blender -b <Grand_Terrain.blend> -t 4 --python-exit-code 1 --python export_grand_terrain.py -- <output> near|far
"""
import bpy,pathlib,sys,struct,hashlib,json,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from capital_routes import segments,terrain_height,STAIRS
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]).resolve();out.mkdir(parents=True,exist_ok=True)
mode=sys.argv[sys.argv.index("--")+2];assert mode in ("near","far")
game=bpy.data.collections["GAME · Grand terrain"];landmarks=bpy.data.collections["LINKED · Three existing original landmarks"]
source=pathlib.Path(bpy.data.filepath).resolve().parent.parent
assert len(bpy.data.libraries)==3
for lib in bpy.data.libraries:
 assert lib.filepath.startswith("//"),lib.filepath
 p=pathlib.Path(bpy.path.abspath(lib.filepath)).resolve()
 assert p.is_relative_to(source) and p.exists(),p
# Preserve all collision-relevant terrain and rail/stair meshes. Garden
# trees and ornamental planters, plus outer rock facets, are visual-only
# beyond the tested paths, so they can be simplified.
for c in game.children:
 for ob in c.objects:
  for m in ob.modifiers:
   if m.type=="BEVEL":m.show_viewport=False
  if c.name in ("Terrace gardens and boundary stone","Rock retaining terrain") and not ob.name.startswith("Continuous mountainside"):
   m=ob.modifiers.new("Mobile visual LOD","DECIMATE");m.decimate_type="COLLAPSE";m.ratio=.38 if mode=="near" else .16;m.use_collapse_triangulate=True
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
def in_game(ob):return any(c==game or c.name in game.children for c in ob.users_collection)
points=[];faces=[];stats={};baked=0;linktris=0
def encode(outpath,v,tri):
 with outpath.open("wb") as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(tri)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(tri),*tri))
 assert outpath.stat().st_size==12+28*len(v)+4*len(tri)
 return {"triangles":len(tri)//3,"vertices":len(v),"bytes":outpath.stat().st_size,"sha256":hashlib.sha256(outpath.read_bytes()).hexdigest()}
for inst in deps.object_instances:
 ob=inst.object
 if ob.type!="MESH":continue
 if inst.is_instance:
  if not inst.parent or inst.parent.original.name not in {o.name for o in landmarks.objects}:continue
  linked=True
 else:
  if not in_game(ob.original):continue
  linked=False
 me=ob.to_mesh();me.calc_loop_triangles();n0=len(points)
 mat=inst.matrix_world;normal=mat.to_3x3().inverted().transposed()
 points.extend(mat@v.co for v in me.vertices);faces.extend(tuple(n0+i for i in t.vertices) for t in me.loop_triangles)
 if linked:linktris+=len(me.loop_triangles)
 else:
  # Keep each candidate module below the 16-bit vertex ceiling; export
  # exactly evaluated triangles, not a count estimate.
  v=[];tri=[];index={};chunk=0
  for t in me.loop_triangles:
   if len(v)>65000:
    p=out/f"terrain-{baked:02}-{chunk:02}.bytes";stats[p.name]={"object":ob.name,**encode(p,v,tri)};v=[];tri=[];index={};chunk+=1
   rgb=tuple(int(a) for a in me.materials[t.material_index]["game_rgb"])
   for loop in (t.loops[0],t.loops[2],t.loops[1]):
    q=mat@me.vertices[me.loops[loop].vertex_index].co;n=(normal@me.corner_normals[loop].vector).normalized()
    key=(q.x,q.z,q.y,n.x,n.z,n.y,*rgb,255)
    if key not in index:index[key]=len(v);v.append(key)
    tri.append(index[key])
  if tri:
   p=out/f"terrain-{baked:02}-{chunk:02}.bytes";stats[p.name]={"object":ob.name,**encode(p,v,tri)}
  baked+=1
 ob.to_mesh_clear()
assert linktris>300000
bvh=BVHTree.FromPolygons(points,faces,all_triangles=True);floor=body=step=0
for name,a,b in segments():
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);n=math.ceil(l/.5)
 for side in (-.45,0,.45):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t-side*dz/l;y=a[1]+dz*t+side*dx/l;z=terrain_height(x,y);assert z is not None
   hit=bvh.ray_cast(Vector((x,y,z+.235)),Vector((0,0,-1)),.44)[0]
   assert hit is not None and abs(hit.z-z)<=.14,(name,x,y,z,hit);floor+=1
   q=Vector((x,y,z))
   if old is not None:
    offset=q-old;length=offset.length
    for h in (.35,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,h)),offset/length,length)[0]
     assert hit is None,(name,tuple(old),tuple(q),h,hit);body+=1
   old=q
for name,y0,y1,z0,z1,n,w in STAIRS:
 for i in range(n):
  y=y0+(i+.5)*(y1-y0)/n;h=z0+(i+1)*(z1-z0)/n
  q=bvh.ray_cast(Vector((0,y,h+.10)),Vector((0,0,-1)),.25)[0]
  assert q is not None and abs(q.z-h)<.015,(name,i,q);step+=1
total=sum(s["triangles"] for s in stats.values());assert all(s["vertices"]<65535 for s in stats.values())
report={"mode":mode,"triangle_count":total,"module_count":len(stats),"actual_floor_support_rays":floor,"actual_body_clearance_rays":body,"actual_stair_tread_rays":step,"linked_author_tris":linktris,"modules":stats,"static_candidate_only":True}
print("GRAND_TERRAIN_MOBILE",json.dumps(report),flush=True);(out/"mobile-stats.json").write_text(json.dumps(report,indent=2)+"\n")
