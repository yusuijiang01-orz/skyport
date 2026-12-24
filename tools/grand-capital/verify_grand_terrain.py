"""Portable CI verifies source and actual geometry proof; Blender exporters
are independently reproducible. This does not represent Unity movement.
"""
from pathlib import Path
import json,hashlib,math,struct
from capital_routes import PLATFORMS,RAMPS,STAIRS,EDGES,NODES,DESTINATIONS,segments,routes,verify_layout,slope,navigation
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital";p=root/"Terrain"
def load(n):return json.loads((p/n).read_text())
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
m=load("Grand_Terrain.json");plan=json.loads((root/"plan.json").read_text())
assert m["blend_sha256"]==sha(p/"Grand_Terrain.blend") and m["plan_sha256"]==sha(root/"plan.json")
assert m["dimensions_m"]==[280,260] and m["terrace_heights_m"]==[0,8,22] and not m["runtime_connected"]
assert set(m["authored_landmarks"])=={"city_gate","central_portal","mine_hall","floating_rune_tower","angel_sanctuary","academy"}
for b in m["authored_landmarks"].values():assert sha(root/b["source"])==b["sha256"]
assert m["route_count"]==len(DESTINATIONS)==10 and json.loads(json.dumps(routes()))==m["routes"]
assert verify_layout()==m["layout_sample_count"]
assert max(m["ramp_slopes"].values())<.2 and m["ramp_slopes"]=={n:round(slope(a,b),5) for n,a,b,w in RAMPS}
# All sampled path centres leave room around currently unbuilt site envelopes.
for name,a,b in segments():
 for site in plan["landmarks"]:
  if site["id"] in m["authored_landmarks"]:continue
  x,z=site["center"];w,d=site["footprint"];count=math.ceil(math.dist(a,b)/.5)
  for j in range(count+1):
   t=j/count;px=a[0]+(b[0]-a[0])*t;pz=a[1]+(b[1]-a[1])*t
   h=a[2]+(b[2]-a[2])*t
   if abs(h-site["base_y"])<.1:
    assert abs(px-x)>=w/2+.45 or abs(pz-z)>=d/2+.45,(name,site["id"],px,pz)
nav=load("navigation.json");assert nav==json.loads(json.dumps(navigation()))
keys=["actual_floor_support_rays","actual_body_clearance_rays","actual_stair_tread_rays"]
lengths=[math.ceil(math.hypot(b[0]-a[0],b[1]-a[1])/.5) for _,a,b in segments()]
assert [m[k] for k in keys]==[3*sum(n+1 for n in lengths),9*sum(lengths),sum(x[5] for x in STAIRS)]
for mode,lim in (("near",50000),("far",35000)):
 d=load("mobile-"+mode+".json")
 assert d["mode"]==mode and d["module_count"]==len(d["modules"])==9 and d["triangle_count"]==sum(b["triangles"] for b in d["modules"].values())<lim
 assert all(b["vertices"]<65535 for b in d["modules"].values()) and [d[k] for k in keys]==[m[k] for k in keys]
 assert d["static_candidate_only"] and sha(p/"Walkable_Surface.bytes")==d["modules"]["terrain-00-00.bytes"]["sha256"]
sig,n,ni=struct.unpack_from("<4sII",(p/"Walkable_Surface.bytes").read_bytes())
assert sig==b"SKF1" and n==34 and ni==60 and (p/"Walkable_Surface.bytes").stat().st_size==12+28*n+4*ni
combined=load("combined-far.json");assert combined["mode"]=="combined-far" and not combined["runtime_connected"]
assert combined["triangles_total"]==sum(g["triangles"] for g in combined["groups"].values())<300000
assert [combined[k] for k in keys]==[m[k] for k in keys]
assert combined["groups"]["terrain"]["mesh_sha256"]=={f:b["sha256"] for f,b in load("mobile-far.json")["modules"].items()}
for key,folder in (("city_gate","Gate"),("central_portal","Portal"),("mine_hall","MineHall"),("floating_rune_tower","RuneTower"),("angel_sanctuary","AngelSanctuary"),("academy","MagicAcademy")):
 d=json.loads((root/folder/"mobile-far.json").read_text())
 assert combined["groups"][key]["triangles"]==d["triangle_count"] and combined["groups"][key]["module_count"]==d["module_count"]
 if all("sha256" in x for x in d["modules"].values()):
  assert sorted(combined["groups"][key]["mesh_sha256"].values())==sorted(x["sha256"] for x in d["modules"].values()),key
print("Grand Capital: linked source geometry, 10 routes, four grades under 20%, "+str(m[keys[0]])+" support, "+str(m[keys[1]])+" body and "+str(m[keys[2]])+" stair actual mesh rays; combined native far "+str(combined["triangles_total"])+" tris; no Unity runtime claim.")
