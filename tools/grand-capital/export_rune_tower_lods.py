"""Reopen the actual rune tower model and bake a geometry-preserving LOD
candidate: original parts and material colors, no microscopic bevels. One SKF1
mesh per architectural module; Unity integration pending.
"""
import bpy,json,pathlib,sys,struct,hashlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out.mkdir(parents=True,exist_ok=True)
game=bpy.data.collections["GAME · Rune tower architecture"]
assert len(game.children)==6
for c in game.children:
 for ob in c.objects:
  for m in ob.modifiers:
   if m.type=="BEVEL":m.show_viewport=False
mode=sys.argv[sys.argv.index("--")+2] if len(sys.argv)>sys.argv.index("--")+2 else "near"
assert mode in ("near","far")
# Preserve the entire walk-in vestibule and podium; simplify distant
# upper details only. Near LOD removes microscopic bevel, not tile geometry.
for c in game.children:
 if mode=="far" and c.name not in ("Circular terrace and broad stone stairs","Open vestibule and carved base","Eight levitating crystal formations"):
  for ob in c.objects:
   m=ob.modifiers.new("Static LOD collapse","DECIMATE");m.decimate_type="COLLAPSE";m.ratio=.30;m.use_collapse_triangulate=True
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
 path=out/f"rune-tower-mobile-{i:02}.bytes"
 with path.open("wb") as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(ind),*ind))
 assert path.stat().st_size==12+28*len(v)+4*len(ind)
 report[c.name]={"triangles":len(ind)//3,"vertices":len(v),"bytes":path.stat().st_size,"sha256":hashlib.sha256(path.read_bytes()).hexdigest()}
 n=len(room_v);room_v+=raw_v;room_f.extend(tuple(n+j for j in f) for f in raw_f)
bvh=BVHTree.FromPolygons(room_v,room_f,all_triangles=True);checks=0
floor=0
for x in (-.8,-.4,0,.4,.8):
 for z in (1.58,2.05,2.7,3.3,4.0,4.65):
  hit=bvh.ray_cast(Vector((x,-6.3,z)),Vector((0,1,0)),6.3)[0];assert hit is None,(x,z,hit);checks+=1
 for y in (-11,-10,-9,-8,-7,-6,-5,-4,-3,-2,-1,0):
  hit=bvh.ray_cast(Vector((x,y,1.62)),Vector((0,0,-1)),.43)[0];assert hit is not None and 1.32<=hit.z<=1.48,(x,y,hit);floor+=1
stair=0
for x in (-1.25,0,1.25):
 for i in range(7):
  y=-13.82+i*.39+.195;h=(i+1)*1.37/7
  q=bvh.ray_cast(Vector((x,y,1.8)),Vector((0,0,-1)),2.0)[0]
  assert q is not None and abs(q.z-h)<.026,("actual stair tread",x,y,h,q);stair+=1
total=sum(r["triangles"] for r in report.values());assert total<(80000 if mode=="near" else 38000),total
# Existing authored aurora geometry exports separately, with real per-vertex
# alpha; no colliders or fake building surface.
fx=bpy.data.collections["FX · Rune ribbon and light traces"];v=[];ind=[];cache={}
for ob in fx.objects:
 e=ob.evaluated_get(deps);me=e.to_mesh();me.calc_loop_triangles();normal=ob.matrix_world.to_3x3().inverted().transposed()
 for t in me.loop_triangles:
  mat=me.materials[t.material_index];rgb=tuple(int(a) for a in mat["game_rgb"]);alpha=54 if "Translucent" in mat.name else 156
  for loop in (t.loops[0],t.loops[2],t.loops[1]):
   q=ob.matrix_world@me.vertices[me.loops[loop].vertex_index].co;n=(normal@me.corner_normals[loop].vector).normalized()
   k=(q.x,q.z,q.y,n.x,n.z,n.y,*rgb,alpha)
   if k not in cache:cache[k]=len(v);v.append(k)
   ind.append(cache[k])
 e.to_mesh_clear()
assert len(v)<65535 and len(ind)>0
path=out/"rune-tower-effects.bytes"
with path.open("wb") as f:
 f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
 for a in v:f.write(struct.pack("<6f4B",*a))
 f.write(struct.pack("<"+"I"*len(ind),*ind))
fxreport={"triangles":len(ind)//3,"vertices":len(v),"bytes":path.stat().st_size,"sha256":hashlib.sha256(path.read_bytes()).hexdigest(),"separate_noncollider":True}
d={"mode":mode,"triangle_count":total,"module_count":len(report),"clear_rays":checks,"floor_support_rays":floor,"entry_stair_tread_rays":stair,"modules":report,"FX":fxreport,"static_candidate_only":True}
print("RUNE_TOWER_MOBILE",json.dumps(d),flush=True);(out/"mobile-stats.json").write_text(json.dumps(d,indent=2)+"\n")
