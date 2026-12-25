"""Independently reopen the real architecture candidate and check source links,
SHA and actual geometry-derived route/entrance support, not Unity.
blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend --python-exit-code 1 --python tools/grand-capital/verify_capital_art_pass.py
"""
import bpy,sys,pathlib,json,hashlib,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from collections import defaultdict
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from capital_routes import terrain_height,segments,STAIRS
from capital_merchant_placement import MERCHANT_GROUP,routes_proof as merchant_proof
from capital_cathedral_placement import GROUP as CATHEDRAL_GROUP,proof as cathedral_proof
from capital_guild_placement import GROUP as GUILD_GROUP,proof as guild_proof
p=pathlib.Path(bpy.data.filepath)
r=json.loads(p.with_suffix('.json').read_text())
assert hashlib.sha256(p.read_bytes()).hexdigest()==r["candidate_sha256"]
assert hashlib.sha256(p.with_name("Grand_Terrain.blend").read_bytes()).hexdigest()==r["source_sha256"]
assert len(bpy.data.libraries)==12 and all(q.filepath.startswith("//") and pathlib.Path(bpy.path.abspath(q.filepath)).is_file() for q in bpy.data.libraries)
m=r["merchant_placement"];asset=p.parent.parent/m["source"];assert hashlib.sha256(asset.read_bytes()).hexdigest()==m["source_sha256"]
assert m["origin_x_z_h"]==[-59.,14.,8.02] and m["original_source_instances"]==15
merchant=bpy.data.collections[MERCHANT_GROUP];assert len(merchant.objects)==16
guild=r["guild_placement"];gp=p.parent.parent/guild["source"];assert hashlib.sha256(gp.read_bytes()).hexdigest()==guild["source_sha256"]
gg=bpy.data.collections[GUILD_GROUP];assert len(gg.objects)==1
go=gg.objects[0];assert max(abs(x-y) for x,y in zip(go.location,guild["origin"]))<1e-4 and len(go.instance_collection.objects)==guild["source_objects"]
cath=r["cathedral_placement"];cp=p.parent.parent/cath["source"];assert hashlib.sha256(cp.read_bytes()).hexdigest()==cath["source_sha256"]
cg=bpy.data.collections[CATHEDRAL_GROUP];assert len(cg.objects)==1
co=cg.objects[0];assert max(abs(x-y) for x,y in zip(co.location,cath["origin"]))<1e-4 and len(co.instance_collection.objects)==cath["source_objects"]
# Verify reopened saved transform of each flattened original linked source.
for q in m["source_instance_map"]:
 ob=merchant.objects.get("Merchant linked · "+q["source_name"]);assert ob and ob.instance_collection.name==q["collection"]
 assert max(abs(a-b) for ra,rb in zip(ob.matrix_world,q["matrix"]) for a,b in zip(ra,rb))<1e-4,q["source_name"]
# New composition scales exactly the original sculpture modules while
# preserving the original temple walkable floors/entrance geometry.
variant=bpy.data.collections["CANDIDATE · Sanctum with monumental original sculpture"]
scaled=[o for o in variant.objects if all(abs(v-r["original_sculpture_candidate_scale"])<.0002 for v in o.scale)]
assert len(scaled)==r["original_sculpture_modules"]==18
assert all(o.data.library is not None for o in variant.objects if o.type=="MESH")
assert bpy.data.objects.get("Continuous mountainside below transport inclines") is None

sc=bpy.context.scene;game=bpy.data.collections["GAME · Grand terrain"];art=bpy.data.collections["ART PASS · Royal city structure and life"];linked=bpy.data.collections["LINKED · Six existing original landmarks"]
groups={game.name}|{q.name for q in game.children_recursive};artgroups={q.name for q in art.children_recursive};names={q.name for q in linked.objects}
vs=[];fs=[];counts=defaultdict(int);merchant_names={q.name for q in merchant.objects};cathedral_names={q.name for q in cg.objects};guild_names={q.name for q in gg.objects}
for inst in bpy.context.evaluated_depsgraph_get().object_instances:
 ob=inst.object
 if ob.type!="MESH":continue
 if inst.is_instance:
  if not inst.parent:continue
  if inst.parent.original.name in guild_names:cat="guild"
  elif inst.parent.original.name in cathedral_names:cat="cathedral"
  elif inst.parent.original.name in merchant_names:cat="merchant"
  elif inst.parent.original.name in names:cat="landmarks"
  else:continue
 else:
  if not any(c.name in groups for c in ob.original.users_collection):continue
  cat="new" if any(c.name in artgroups for c in ob.original.users_collection) else "terrain"
 me=ob.to_mesh();me.calc_loop_triangles();k=len(vs);vs.extend(inst.matrix_world@v.co for v in me.vertices);fs.extend(tuple(k+i for i in t.vertices) for t in me.loop_triangles);counts[cat]+=len(me.loop_triangles);ob.to_mesh_clear()
assert [counts[k] for k in ("new","terrain","landmarks")]==[r["new_geometry_triangles"],r["existing_terrain_triangles"],r["existing_linked_triangles"]]
assert counts["merchant"]==m["source_linked_triangles"]
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
mp=merchant_proof(bvh,m);assert mp==m["merged_proof"]
assert counts["cathedral"]==cath["source_triangles"]
qp=cathedral_proof(bvh,cath);assert qp==cath["merged_proof"]
assert counts["guild"]==guild["source_triangles"]
gpr=guild_proof(bvh,guild);assert gpr==guild["merged_proof"]
floor=body=0
for name,a,b in segments():
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);n=math.ceil(l/.5)
 for side in (-.45,0,.45):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t-side*dz/l;y=a[1]+dz*t+side*dx/l;z=terrain_height(x,y)
   hit=bvh.ray_cast(Vector((x,y,z+.235)),Vector((0,0,-1)),.44)[0]
   assert hit is not None and abs(hit.z-z)<=.14,(name,x,y,z,hit);floor+=1
   q=Vector((x,y,z))
   if old is not None:
    d=q-old
    for h in (.35,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,h)),d.normalized(),d.length)[0];assert hit is None,(name,x,y,h,hit);body+=1
   old=q
assert (floor,body)==(6216,18369)
assert r.get("royal_twin_stairs")==[[-105,40,72,8,22,56],[105,40,72,8,22,56]]
assert len(r["exposed_retaining_tiers"])>=20
# Verify real width of both new ceremonial stairs, walking support from
# landing to landing as well as the original old steps. Candidate only.
twinfloor=twinbody=0
for x in (-105,105):
 for side in (-5,0,5):
  old=None
  points=[(39.3,8),(39.8,8)]+[(40+(i+.5)*32/56,8+(i+1)*.25) for i in range(56)]+[(72.2,22),(73,22),(74,22)]
  for y,h in points:
   q=bvh.ray_cast(Vector((x+side,y,h+.14)),Vector((0,0,-1)),.26)[0]
   assert q is not None and abs(q.z-h)<=.035,("royal stair",x+side,y,h,q);twinfloor+=1
   if old is not None:
    d=q-old
    for bh in (.35,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,bh)),d.normalized(),d.length)[0]
     assert hit is None,("royal stair body",x+side,y,bh,hit);twinbody+=1
   old=q
steps=0
for name,a,b,h0,h1,n,w in STAIRS:
 for i in range(n):
  y=a+(i+.5)*(b-a)/n;h=h0+(i+1)*(h1-h0)/n
  q=bvh.ray_cast(Vector((0,y,h+.10)),Vector((0,0,-1)),.25)[0];assert q is not None and abs(q.z-h)<.015,(name,i,q);steps+=1
# Actual existing three landmark entry corridors. Samples avoid seams by
# slight displacement and use original tread geometry, no fake floor grid.
def rune(z):
 return 8 if z< -13.82 else 8.055+(min(6,math.floor((z+13.82)/.39))+1)*1.37/7 if z< -11.09 else 9.425
def angel(z):
 return 22 if z<82.2 else 22.055+(min(9,math.floor((z-82.2+1e-5)/.55))+1)*.2 if z<87.7 else 24.055
def academy(z):
 return 22 if z<74.4 else 22.055+(min(4,math.floor((z-74.4+1e-6)/.6))+1)*.2 if z<77.4 else 23.055
proof={}
for name,x,z0,n,f in [("rune",-105,-16.0,141,rune),("sanctuary",0,80.523,196,angel),("academy",-84,73.023,231,academy)]:
 floor=body=0
 for side in (-.42,0,.42):
  old=None
  for i in range(n):
   z=z0+i*.10;h=f(z)
   q=bvh.ray_cast(Vector((x+side,z,h+.235)),Vector((0,0,-1)),.44)[0]
   assert q is not None and abs(q.z-h)<=.14,(name,x+side,z,h,q);floor+=1
   if old is not None:
    d=q-old
    for bh in (.4,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,bh)),d.normalized(),d.length)[0]
     assert hit is None,(name,x+side,z,bh,hit);body+=1
   old=q
 proof[name]=[floor,body]
print("ART_PASS_REOPENED",json.dumps({"support":6216,"body":18369,"steps":steps,"additional_entry_rays":proof,"royal_twin_stair_support":twinfloor,"royal_twin_stair_body":twinbody,"merchant_reopened_proof":mp,"cathedral_reopened_proof":qp,"guild_reopened_proof":gpr,"native_runtime":False}),flush=True)
