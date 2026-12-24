"""Portable exact source/LOD evidence check for fourth original city landmark."""
from pathlib import Path
import json,hashlib
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
p=root/"RuneTower/Rune_Tower.blend";m=json.loads(p.with_suffix(".json").read_text())
plan=json.loads((root/"plan.json").read_text());site=next(s for s in plan["landmarks"] if s["id"]=="floating_rune_tower")
assert m["blend_sha256"]==hashlib.sha256(p.read_bytes()).hexdigest()
assert site["center"]==[-105,0] and site["base_y"]==8 and site["footprint"]==[28,28] and site["height"]==47
assert m["module_count"]==len(m["modules"])==6 and m["triangles"]==sum(x["triangles"] for x in m["modules"].values())
assert m["triangles"]==169400 and m["modules"]["Eight levitating crystal formations"]["objects"]==8
assert all(max(abs(v) for v in b)<=lim for b,lim in zip(m["bounds_blender_m"],[14,14,47]))
assert m["vestibule_rays_clear"]==30 and m["terrace_support_rays"]==60 and m["entry_stair_tread_rays"]==21 and m["tested_clear_width_m"]==1.6 and m["tested_clear_height_above_floor_m"]==3.2 and m["FX_separate"] and not m["runtime_connected"]
reports=[]
for mode,lim in (("near",80000),("far",38000)):
 d=json.loads((p.parent/f"mobile-{mode}.json").read_text())
 assert d["mode"]==mode and d["triangle_count"]==sum(x["triangles"] for x in d["modules"].values())<lim
 assert d["module_count"]==len(d["modules"])==6 and all(v["vertices"]<65535 and len(v["sha256"])==64 and v["bytes"]==12+28*v["vertices"]+12*v["triangles"] for v in d["modules"].values())
 assert d["clear_rays"]==30 and d["floor_support_rays"]==60 and d["entry_stair_tread_rays"]==21 and d["static_candidate_only"]
 fx=d["FX"]
 assert fx["separate_noncollider"]
 assert fx["triangles"]==m["FX_triangles"]==11416 and fx["vertices"]<65535
 reports.append(d)
assert reports[0]["FX"]==reports[1]["FX"]
print("Rune tower: six independent groups, real near/far SKF1 mesh stats, 30 entrance, 60 terrace support and 21 step tread rays; separate 11416-triangle original arcane FX. Independent model proof; city integration checked by verify_runtime_bundle.py.")
