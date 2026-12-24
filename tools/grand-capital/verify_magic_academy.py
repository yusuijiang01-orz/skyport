"""Verify the exact independent Academy asset and actual dual-Lod proofs.
The runtime integration and Unity playtest are separately tracked."""
from pathlib import Path
import json,hashlib,math,sys,struct
root=Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
folder=root/"MagicAcademy";p=folder/"Magic_Academy.blend"
m=json.loads(p.with_suffix(".json").read_text());plan=json.loads((root/"plan.json").read_text())
site=next(x for x in plan["landmarks"] if x["id"]=="academy")
assert site["center"]==[-84,91] and site["base_y"]==22 and site["footprint"]==[46,34] and site["height"]==44
assert hashlib.sha256(p.read_bytes()).hexdigest()==m["blend_sha256"]
assert m["module_count"]==len(m["modules"])==11 and m["triangles"]==sum(x["triangles"] for x in m["modules"].values())==82402
for axis,bound in zip(m["bounds_blender_m"],(23,17,44)):assert all(math.isfinite(x) and abs(x)<=bound for x in axis)
assert 43<m["bounds_blender_m"][2][1]<44
assert [m[k] for k in ("entry_rays_clear","court_support_rays","entry_stair_tread_rays","stair_platform_join_rays")]==[42,77,25,20]
assert m["tested_clear_width_m"]==3.3 and m["tested_clear_height_above_floor_m"]==3.6 and not m["runtime_connected"]
assert "Ground floor study chamber and reading furniture" in m["modules"]
assert "Four suspended crystal observatory platforms" in m["modules"]
for mode,count,limit in (("near",82402,90000),("far",56840,60000)):
 d=json.loads((folder/f"mobile-{mode}.json").read_text())
 assert d["mode"]==mode and d["triangle_count"]==sum(x["triangles"] for x in d["modules"].values())==count<limit
 assert d["module_count"]==len(d["modules"])==11 and set(d["modules"])==set(m["modules"])
 assert all(0<x["vertices"]<65535 and 3*x["triangles"]<=150000 and x["bytes"]==12+28*x["vertices"]+12*x["triangles"] and x["bytes"]<=2200000 and len(x["sha256"])==64 for x in d["modules"].values())
 assert [d[k] for k in ("entry_rays_clear","court_support_rays","entry_stair_tread_rays","stair_platform_join_rays")]==[42,77,25,20] and d["static_candidate_only"]
print("Magic Academy: exact original 11-module source, dual native LODs, 42 opening, 77 floor support and 25 actual tread and 20 tread-platform seam rays at each level. Independent author proof, not Unity.")

# Optional local exact byte verification of Blender-exported candidates.
if len(sys.argv)==3:
 for mode,dirname in zip(("near","far"),sys.argv[1:]):
  d=json.loads((folder/f"mobile-{mode}.json").read_text())
  files=sorted(Path(dirname).glob("magic-academy-mobile-*.bytes"))
  assert len(files)==11
  for f,(name,v) in zip(files,d["modules"].items()):
   raw=f.read_bytes();magic,nv,ni=struct.unpack_from("<4sII",raw)
   assert magic==b"SKF1" and nv==v["vertices"] and ni==3*v["triangles"] and len(raw)==v["bytes"]
   assert hashlib.sha256(raw).hexdigest()==v["sha256"],name
 print("Actual near and far SKF1 files: exact size, counts and hashes verified.")
