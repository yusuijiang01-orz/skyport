"""Lightweight integrity verification for CI. Full geometry test runs in Blender
in build_modules.py; this verifies the exact resulting file and recipe contract.
"""
from pathlib import Path
import hashlib,json
root=Path(__file__).resolve().parents[2]
base=root/"Art/Town/ModularHarbor"
d=json.loads((base/"Harbor_Modules.json").read_text());m=d["modules"];v=d["verification"]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(base/"Harbor_Modules.blend")==d["blend_sha256"]
for name,h in d["source_sha256"].items():assert sha(root/name)==h, name
assert len(m)==16 and len({a["collection"] for a in m.values()})==16
assert all(len(a["original_anchor"])==3 and a["triangles"]>0 and a["objects"]>0 and all(lo<hi for lo,hi in a["relative_bounds_m"]) for a in m.values())
assert v["source_objects"]==v["reassembled_objects"]==sum(a["objects"] for a in m.values())
assert v["triangles"]==sum(a["triangles"] for a in m.values())
assert v["geometry_material_hash_match"] and v["maximum_transform_error_m"]<2e-6
recipes=d["assemblies"]
r=recipes["Exact original assemblies"]
assert set(r0["module"] for r0 in r)==set(m) and len(r)==len(m)
assert all(r0["position"]==m[r0["module"]]["original_anchor"] and r0["scale"]==1 for r0 in r)
variant=recipes["Provisioner assembled from shared modules"]
assert {"Market_Awning","Market_Counter","Market_Produce"}<=set(a["module"] for a in variant) and not any(a["module"]=="CompassSign" for a in variant)
assert sum(m[a["module"]]["triangles"] for a in variant)<30000
print(f"Verified modular asset file hash, 16 independent anchors, {v['reassembled_objects']} reassembled source parts, and distinct merchant recipe.")
