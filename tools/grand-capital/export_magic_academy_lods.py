"""Reopen the actual authored magic academy and export separate SKF1 architectural
parts. Preserve all real structural approach geometry. Candidate only until
capital bundle and Unity runtime integration are explicitly verified.
"""
import bpy,sys,pathlib,json,struct,hashlib,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]);out.mkdir(parents=True,exist_ok=True)
mode=sys.argv[sys.argv.index("--")+2];assert mode in ("near","far")
game=bpy.data.collections["GAME · Magic academy architecture"];assert len(game.children)==11
for c in game.children:
 for ob in c.objects:
  for m in ob.modifiers:
   if m.type=="BEVEL":m.show_viewport=False
  # Keep actual stair, shell, structure and roof core fully intact at
  # both LODs. Reduce solely ornamental dense buttress/arcane objects.
  if mode=="far":
   ratios={"Twenty-bay Gothic window and buttress rhythm":.58,
           "Cantilever braces, platform rims and four floating arcane crystals":.58,
           "Original celestial blue-glass dial and pointed tracery":.72,
           "Dome radial gilded ribs and crown":.75}
   if ob.name in ratios:
    m=ob.modifiers.new("Far ornamental mesh LOD","DECIMATE");m.decimate_type="COLLAPSE";m.ratio=ratios[ob.name];m.use_collapse_triangulate=True
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();report={};room_v=[];room_f=[]
for i,c in enumerate(game.children):
 v=[];ind=[];cache={};raw_v=[];raw_f=[];assert c.asset_data
 for ob in c.objects:
  # Keep uninterrupted coarse roof and floor surfaces. Fine overlays,
  # individual books and ashlar facing stay in the close candidate.
  if mode=="far" and ("Fine " in ob.name):continue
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
 path=out/f"magic-academy-mobile-{i:02}.bytes"
 with path.open("wb") as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(ind),*ind))
 report[c.name]={"triangles":len(ind)//3,"vertices":len(v),"bytes":path.stat().st_size,"sha256":hashlib.sha256(path.read_bytes()).hexdigest()}
 n=len(room_v);room_v+=raw_v;room_f.extend(tuple(n+j for j in f) for f in raw_f)
bvh=BVHTree.FromPolygons(room_v,room_f,all_triangles=True);clear=ground=stair=join=0
for x in (-1.65,-1.10,-.55,0,.55,1.1,1.65):
 for h in (1.28,1.8,2.5,3.2,4.0,4.6):
  hit=bvh.ray_cast(Vector((x,-13.5,h)),Vector((0,1,0)),19.5)[0];assert hit is None,("academy open entry/chamber",x,h,hit);clear+=1
 for y in (-13.4,-12,-10,-8,-6,-4,-2,0,2,4,6):
  hit=bvh.ray_cast(Vector((x,y,1.22)),Vector((0,0,-1)),.45)[0];assert hit is not None and abs(hit.z-1)<.04,("academy floor",x,y,hit);ground+=1
for x in (-1.65,-.825,0,.825,1.65):
 for i in range(5):
  y=-16.6+i*.6+.3;h=(i+1)*.2
  hit=bvh.ray_cast(Vector((x,y,1.2)),Vector((0,0,-1)),1.4)[0];assert hit is not None and abs(hit.z-h)<.024,("academy step",x,y,h,hit);stair+=1
for x in (-1.65,-.825,0,.825,1.65):
 for y in (-13.61,-13.56,-13.51,-13.46):
  hit=bvh.ray_cast(Vector((x,y,1.2)),Vector((0,0,-1)),.45)[0];assert hit is not None and abs(hit.z-1)<.02,("academy stair/platform join",x,y,hit);join+=1
total=sum(r["triangles"] for r in report.values());print("TOTAL",mode,total,flush=True)
assert total<(90000 if mode=="near" else 60000),total
d={"mode":mode,"triangle_count":total,"module_count":len(report),"entry_rays_clear":clear,"court_support_rays":ground,"entry_stair_tread_rays":stair,"stair_platform_join_rays":join,"modules":report,"static_candidate_only":True}
(out/"mobile-stats.json").write_text(json.dumps(d,indent=2)+"\n");print("MAGIC_ACADEMY_MOBILE",json.dumps(d),flush=True)
