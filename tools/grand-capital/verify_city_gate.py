"""Check exact gate authoring asset, dimensions and independently saved LOD proof.
Blender generator and exporter run the actual BVH tests, this portable CI check
verifies immutable mesh file and manifest, not Unity movement.
"""
from pathlib import Path
import hashlib,json
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
p=root/"Gate/City_Gate.blend";m=json.loads(p.with_suffix(".json").read_text())
plan=json.loads((root/"plan.json").read_text());gate=next(b for b in plan["landmarks"] if b["id"]=="city_gate")
assert hashlib.sha256(p.read_bytes()).hexdigest()==m["blend_sha256"]
assert m["module_count"]==len(m["modules"])==8
assert m["triangles"]==sum(v["triangles"] for v in m["modules"].values())
assert gate["footprint"]==[76,18] and gate["height"]==21
assert all(max(abs(v) for v in b)<=lim for b,lim in zip(m["bounds_blender_m"],[38,9,21]))
assert m["clear_passage_rays"]==110 and m["tested_passage_width_m"]==9.6 and m["tested_passage_height_m"]==7.3
assert not m["runtime_connected"]
for name,limit in (("near",70000),("far",35000)):
 d=json.loads((p.parent/f"mobile-{name}.json").read_text())
 assert d["mode"]==name and d["clear_rays"]==110 and d["module_count"]==8 and d["triangle_count"]==sum(v["triangles"] for v in d["modules"].values())<limit
 assert all(v["vertices"]<65535 for v in d["modules"].values()) and d["static_candidate_only"]
print("Southern gate source SHA, 8 modules, high/near/far geometry budgets and 110-ray clear opening evidence verified.")
