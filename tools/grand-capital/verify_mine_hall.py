"""Portable CI verifies exact authored asset and real Blender LOD reports.
Actual collision and support rays run in the generator/exporter; no Unity claim.
"""
from pathlib import Path
import hashlib,json
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
p=root/"MineHall/Mine_Hall.blend";m=json.loads(p.with_suffix(".json").read_text())
plan=json.loads((root/"plan.json").read_text());site=next(b for b in plan["landmarks"] if b["id"]=="mine_hall")
assert hashlib.sha256(p.read_bytes()).hexdigest()==m["blend_sha256"]
assert m["module_count"]==len(m["modules"])==8
assert m["triangles"]==sum(v["triangles"] for v in m["modules"].values())
assert site["footprint"]==[40,28] and site["height"]==17
assert all(max(abs(v) for v in b)<=lim for b,lim in zip(m["bounds_blender_m"],[20,14,17]))
assert m["clear_passage_rays"]==49 and m["floor_support_rays"]==70 and m["tested_passage_width_m"]==6 and m["tested_passage_height_m"]==4.5
assert not m["runtime_connected"]
for name,limit in (("near",70000),("far",35000)):
 d=json.loads((p.parent/f"mobile-{name}.json").read_text())
 assert d["mode"]==name and d["clear_rays"]==49 and d["floor_support_rays"]==70 and d["module_count"]==8 and d["triangle_count"]==sum(v["triangles"] for v in d["modules"].values())<limit
 assert all(v["vertices"]<65535 for v in d["modules"].values()) and d["static_candidate_only"]
print("Mine hall asset SHA, 8 groups, three LOD envelopes; 49 clear tunnel rays and 70 floor support rays verified from actual Blender evidence. Runtime not connected.")
