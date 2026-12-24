"""Reopen the actual authored temple and export separate SKF1 architectural
parts. Preserve all real structural approach geometry. Candidate only until
capital bundle and Unity runtime integration are explicitly verified.
"""
import bpy,sys,pathlib,json,struct,hashlib,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out.mkdir(parents=True,exist_ok=True)
mode=sys.argv[sys.argv.index("--")+2];assert mode in ("near","far")
game=bpy.data.collections["GAME · Angel sanctuary architecture"];assert len(game.children)==12
for c in game.children:
 for ob in c.objects:
  for m in ob.modifiers:
   if m.type=="BEVEL":m.show_viewport=False
  # Far LOD: preserve foundation, actual open chamber and portal structures;
  # simplify only upper roof/feather sculpture and decorative closed wings.
  if mode=="far":
   ratios={"West ivory colonnade":.41,"East ivory colonnade":.41,
    "Angel statue, carved face, robes and hands":.42,"West sculpted angel feather wing":.38,
    "East sculpted angel feather wing":.38}
   if c.name in ratios:
    m=ob.modifiers.new("Far architectural candidate","DECIMATE");m.decimate_type="COLLAPSE";m.ratio=ratios[c.name];m.use_collapse_triangulate=True
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();report={};room_v=[];room_f=[]
for i,c in enumerate(game.children):
 v=[];ind=[];cache={};raw_v=[];raw_f=[];assert c.asset_data
 for ob in c.objects:
  # Near floor tiles and fine shingles are actual separate objects; distant
  # core floor and eight staggered coarse slate courses remain uninterrupted surfaces.
  if mode=="far" and ("Dense slate tile overlay" in ob.name or "Court paving overlay" in ob.name or "Fine feather surface quills" in ob.name):continue
  e=ob.evaluated_get(deps);me=e.to_mesh();me.calc_loop_triangles();normal=ob.matrix_world.to_3x3().inverted().transposed()
  n0=len(raw_v);raw_v.extend([ob.matrix_world@p.co for p in me.vertices])
  for t in me.loop_triangles:
   rgb=tuple(int(x) for x in me.materials[t.material_index]["game_rgb"])
   raw_f.append(tuple(n0+j for j in t.vertices))
   for k in (t.loops[0],t.loops[2],t.loops[1]):
    q=ob.matrix_world@me.vertices[me.loops[k].vertex_index].co;n=(normal@me.corner_normals[k].vector).normalized()
    assert .98<n.length_squared<1.02,(c.name,n)
    key=(q.x,q.z,q.y,n.x,n.z,n.y,*rgb,255)
    if key not in cache:cache[key]=len(v);v.append(key)
    ind.append(cache[key])
  e.to_mesh_clear()
 print("LOD",mode,c.name,len(v),len(ind)//3,flush=True)
 assert 0<len(v)<65535 and 0<len(ind)<=150000,(c.name,len(v),len(ind))
 path=out/f"angel-sanctuary-mobile-{i:02}.bytes"
 with path.open("wb") as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(ind),*ind))
 report[c.name]={"triangles":len(ind)//3,"vertices":len(v),"bytes":path.stat().st_size,"sha256":hashlib.sha256(path.read_bytes()).hexdigest()}
 n=len(room_v);room_v+=raw_v;room_f.extend(tuple(n+j for j in f) for f in raw_f)
bvh=BVHTree.FromPolygons(room_v,room_f,all_triangles=True);clear=ground=stair=0
for x in (-2.1,-1.4,-.7,0,.7,1.4,2.1):
 for z in (2.26,2.9,3.7,4.6,5.5,6.4):
  hit=bvh.ray_cast(Vector((x,-11.5,z)),Vector((0,1,0)),13.0)[0];assert hit is None,("real portico opening",x,z,hit);clear+=1
 for y in (-11.0,-10,-9,-8,-7,-6,-5,-4,-3,-2,-1,0,1):
  hit=bvh.ray_cast(Vector((x,y,2.28)),Vector((0,0,-1)),.45)[0];assert hit is not None and 1.96<=hit.z<=2.09,("court support",x,y,hit);ground+=1
for x in (-2.1,-1.05,0,1.05,2.1):
 for i in range(10):
  y=-16.8+i*.55+.275;h=(i+1)*.2
  hit=bvh.ray_cast(Vector((x,y,2.25)),Vector((0,0,-1)),2.5)[0];assert hit is not None and abs(hit.z-h)<.031,("true stair tread",x,y,h,hit);stair+=1
total=sum(r["triangles"] for r in report.values());print("TOTAL",mode,total,flush=True)
assert total<(145000 if mode=="near" else 70000),total
d={"mode":mode,"triangle_count":total,"module_count":len(report),"entry_rays_clear":clear,"court_support_rays":ground,"entry_stair_tread_rays":stair,"modules":report,"static_candidate_only":True}
(out/"mobile-stats.json").write_text(json.dumps(d,indent=2)+"\n");print("ANGEL_SANCTUARY_MOBILE",json.dumps(d),flush=True)
