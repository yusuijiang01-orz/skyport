"""Reopen the actual mine hall model and bake a geometry-preserving LOD
candidate: original parts and material colors, no microscopic bevels. One SKF1
mesh per architectural module; Unity integration pending.
"""
import bpy,json,pathlib,sys,struct
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out.mkdir(parents=True,exist_ok=True)
game=bpy.data.collections["GAME · Mine hall architecture"]
assert len(game.children)==8
for c in game.children:
 for ob in c.objects:
  for m in ob.modifiers:
   if m.type=="BEVEL":m.show_viewport=False
mode=sys.argv[sys.argv.index("--")+2] if len(sys.argv)>sys.argv.index("--")+2 else "near"
assert mode in ("near","far")
# The traversable cavern and floor are never decimated. Keep the same
# navigation envelope. For the far mesh, simplify only decorative pieces.
for c in game.children:
 if mode=="far" and c.name not in ("Walk-through natural rock tunnel","Mine floor, working rails and carts"):
  for ob in c.objects:
   m=ob.modifiers.new("Static LOD collapse","DECIMATE");m.decimate_type="COLLAPSE";m.ratio=.32;m.use_collapse_triangulate=True
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();report={};room_v=[];room_f=[]
for i,c in enumerate(game.children):
 v=[];ind=[];cache={};raw_v=[];raw_f=[]
 assert c.asset_data
 for ob in c.objects:
  e=ob.evaluated_get(deps);me=e.to_mesh();me.calc_loop_triangles();normal=ob.matrix_world.to_3x3().inverted().transposed()
  n0=len(raw_v);raw_v.extend([ob.matrix_world@x.co for x in me.vertices])
  for t in me.loop_triangles:
   rgb=tuple(int(a) for a in me.materials[t.material_index]["game_rgb"]);raw_f.append(tuple(n0+j for j in t.vertices))
   for loop in (t.loops[0],t.loops[2],t.loops[1]):
    q=ob.matrix_world@me.vertices[me.loops[loop].vertex_index].co;n=(normal@me.corner_normals[loop].vector).normalized()
    k=(q.x,q.z,q.y,n.x,n.z,n.y,*rgb,255)
    if k not in cache:cache[k]=len(v);v.append(k)
    ind.append(cache[k])
  e.to_mesh_clear()
 assert len(v)<65535 and len(ind)>0
 path=out/f"mine-hall-mobile-{i:02}.bytes"
 with path.open("wb") as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(ind),*ind))
 assert path.stat().st_size==12+28*len(v)+4*len(ind)
 report[c.name]={"triangles":len(ind)//3,"vertices":len(v),"bytes":path.stat().st_size}
 n=len(room_v);room_v+=raw_v;room_f.extend(tuple(n+j for j in f) for f in raw_f)
bvh=BVHTree.FromPolygons(room_v,room_f,all_triangles=True);checks=0
floor=0
for x in (-3,-2,-1,0,1,2,3):
 for z in (.22,.65,1.3,1.9,2.7,3.5,4.5):
  assert bvh.ray_cast(Vector((x,-14,z)),Vector((0,1,0)),28)[0] is None,(x,z);checks+=1
 for y in (-13,-10,-7,-4,-1,2,5,8,11,13):
  hit=bvh.ray_cast(Vector((x,y,.22)),Vector((0,0,-1)),.5)[0]
  assert hit is not None and -.08<=hit.z<=.03,(x,y,hit);floor+=1
total=sum(r["triangles"] for r in report.values());assert total<(70000 if mode=="near" else 35000),total
d={"mode":mode,"triangle_count":total,"module_count":len(report),"clear_rays":checks,"floor_support_rays":floor,"modules":report,"static_candidate_only":True}
print("MINE_HALL_MOBILE",json.dumps(d),flush=True);(out/"mobile-stats.json").write_text(json.dumps(d,indent=2)+"\n")
