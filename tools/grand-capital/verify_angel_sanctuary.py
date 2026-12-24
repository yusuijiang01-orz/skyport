"""Portable verification for the independent fifth landmark's exact source
and reproducible actual mesh manifests. Runtime remains a separate milestone."""
from pathlib import Path
import json,hashlib,math
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
folder=root/"AngelSanctuary";p=folder/"Angel_Sanctuary.blend";m=json.loads(p.with_suffix(".json").read_text())
plan=json.loads((root/"plan.json").read_text());site=next(x for x in plan["landmarks"] if x["id"]=="angel_sanctuary")
assert site["center"]==[0,99] and site["base_y"]==22 and site["footprint"]==[74,34] and site["height"]==65
assert hashlib.sha256(p.read_bytes()).hexdigest()==m["blend_sha256"]
assert m["module_count"]==len(m["modules"])==12 and m["triangles"]==sum(x["triangles"] for x in m["modules"].values())==218450
for axis,bound in zip(m["bounds_blender_m"],(37,17,65)):assert all(math.isfinite(x) and abs(x)<=bound for x in axis)
assert 62<m["bounds_blender_m"][2][1]<65
assert m["entry_rays_clear"]==42 and m["court_support_rays"]==91 and m["entry_stair_tread_rays"]==50
assert m["tested_clear_width_m"]==4.2 and m["tested_clear_height_above_floor_m"]==4.3 and not m["runtime_connected"]
assert "Angel statue, carved face, robes and hands" in m["modules"]
assert all(m["modules"][name]["objects"]==4 for name in ("West sculpted angel feather wing","East sculpted angel feather wing"))
for mode,count,limit in (("near",137946,145000),("far",68837,70000)):
 d=json.loads((folder/f"mobile-{mode}.json").read_text())
 assert d["mode"]==mode and d["triangle_count"]==sum(x["triangles"] for x in d["modules"].values())==count<limit
 assert d["module_count"]==len(d["modules"])==12 and set(d["modules"])==set(m["modules"])
 assert all(0<x["vertices"]<65535 and 3*x["triangles"]<=150000 and x["bytes"]==12+28*x["vertices"]+12*x["triangles"] and x["bytes"]<=2200000 and len(x["sha256"])==64 for x in d["modules"].values())
 assert [d[k] for k in ("entry_rays_clear","court_support_rays","entry_stair_tread_rays")]==[42,91,50] and d["static_candidate_only"]
print("Angel Sanctuary: exact independent 12-module source, sculpted statue and dual native candidate budgets; 42 entry, 91 support, 50 actual tread rays each. Independent author proof; runtime integration checked separately.")
