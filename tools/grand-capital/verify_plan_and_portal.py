"""Verify exactly the authored portal asset and proposed 8-landmark reservation.
No claim of an actual terrain or route: the plan reserves site envelopes only.
"""
from pathlib import Path
import json,hashlib,itertools
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
p=json.loads((root/"plan.json").read_text())
assert len(p["landmarks"])==8
assert [x["label"] for x in p["landmarks"]]==["天使圣殿","中央传送门广场建筑","魔法学院塔楼","教堂式尖顶建筑","主城城门","矿区入口大厅","浮空符文塔","冒险者行会"]
xmin,xmax,zmin,zmax=p["playable_bounds"];assert (xmax-xmin,zmax-zmin)==(280,260)
boxes={}
for b in p["landmarks"]:
 x,z=b["center"];w,d=b.get("footprint",b.get("footprint_local"))
 if abs(b.get("yaw",0))==90:w,d=d,w
 box=(x-w/2,x+w/2,z-d/2,z+d/2);assert xmin<=box[0]<box[1]<=xmax and zmin<=box[2]<box[3]<=zmax
 assert any(t["height"]==b["base_y"] and t["z_range"][0]<=box[2]<=box[3]<=t["z_range"][1] for t in p["terraces"]),(b["id"],box)
 boxes[b["id"]]=box
for (a,A),(b,B) in itertools.combinations(boxes.items(),2):
 assert not (min(A[1],B[1])>max(A[0],B[0]) and min(A[3],B[3])>max(A[2],B[2])),(a,b)
for c in p["transition_corridors"]:assert c["rise"]/c["accessible_switchback_min_length"]<=.2
f=root/"Portal/Central_Portal.blend";m=json.loads(f.with_suffix(".json").read_text())
assert hashlib.sha256(f.read_bytes()).hexdigest()==m["blend_sha256"] and m["module_count"]==len(m["modules"])==7
assert sum(b["triangle_count"] for b in m["modules"].values())==m["triangle_count"]
assert all(b["vertices"]<65535 for b in m["modules"].values())
assert m["passage_rays_clear"]==63 and m["FX_separate"] and not m["runtime_connected"]
assert all(max(map(abs,b))<=limit for b,limit in zip(m["bounds_blender_m"],[22.0,9.0,30.0]))
for name,lim in (("near",73000),("far",35000)):
 d=json.loads((f.parent/f"mobile-{name}.json").read_text())
 assert d["mode"]==name and d["clear_rays"]==63 and d["module_count"]==7 and d["triangle_count"]==sum(b["triangles"] for b in d["modules"].values())<lim
 assert d["static_candidate_only"] and all(b["vertices"]<65535 for b in d["modules"].values())
print("Grand Capital reservations: 8 sites fit, no overlaps, authored portal SHA-256 and three geometry budgets/clearance results verified. Terrain/navigation not connected.")
