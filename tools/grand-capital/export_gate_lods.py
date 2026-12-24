"""Reopen the actual southern city gate model and bake a geometry-preserving LOD
candidate: original parts and material colors, no microscopic bevels. One SKF1
mesh per architectural module; Unity integration pending.
"""
import bpy,json,pathlib,sys,struct
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out.mkdir(parents=True,exist_ok=True)
game=bpy.data.collections["GAME · City gate architecture"]
assert len(game.children)==8
for c in game.children:
 for ob in c.objects:
  for m in ob.modifiers:
   if m.type=="BEVEL":m.show_viewport=False
mode=sys.argv[sys.argv.index("--")+2] if len(sys.argv)>sys.argv.index("--")+2 else "near"
assert mode in ("near","far")
# Near version retains all tower/wall stone joints; collapse only the
# extra upper gatehouse facing surfaces slightly to meet 70k budget.
for c in game.children:
 if mode=="far" or c.name=="Central gatehouse and open arch":
  for ob in c.objects:
   m=ob.modifiers.new("Static LOD collapse","DECIMATE");m.decimate_type="COLLAPSE";m.ratio=.43 if mode=="far" else .80;m.use_collapse_triangulate=True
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
 path=out/f"gate-mobile-{i:02}.bytes"
 with path.open("wb") as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(ind),*ind))
 assert path.stat().st_size==12+28*len(v)+4*len(ind)
 report[c.name]={"triangles":len(ind)//3,"vertices":len(v),"bytes":path.stat().st_size}
 n=len(room_v);room_v+=raw_v;room_f.extend(tuple(n+j for j in f) for f in raw_f)
bvh=BVHTree.FromPolygons(room_v,room_f,all_triangles=True);checks=0
for x in [-4.8,-4,-3,-2,-1,0,1,2,3,4,4.8]:
 for z in [.20,.7,1.3,1.8,2.5,3.5,4.5,5.5,6.5,7.3]:
  assert bvh.ray_cast(Vector((x,-9.0,z)),Vector((0,1,0)),18)[0] is None,(x,z);checks+=1
total=sum(r["triangles"] for r in report.values());assert total<(70000 if mode=="near" else 35000),total
d={"mode":mode,"triangle_count":total,"module_count":len(report),"clear_rays":checks,"modules":report,"static_candidate_only":True}
print("GATE_MOBILE",json.dumps(d),flush=True);(out/"mobile-stats.json").write_text(json.dumps(d,indent=2)+"\n")
