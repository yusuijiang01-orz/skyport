"""Portable verification of the exact authored source and actual native LOD proofs.
Pass two actual export folders to verify every generated SKF1 part by SHA and mesh headers.
"""
from pathlib import Path
import hashlib,json,struct,math,sys
root=Path(__file__).resolve().parents[2]
p=root/"Art/Town/GrandCapital/MerchantArcade"
d=json.loads((p/"Royal_Merchant_Arcade.json").read_text())
assert hashlib.sha256((p/"Royal_Merchant_Arcade.blend").read_bytes()).hexdigest()==d["blend_sha256"]
for f,h in d["original_sources_sha256"].items():assert hashlib.sha256((root/f).read_bytes()).hexdigest()==h
assert d["footprint_m"]==[48,26] and d["actual_source_instances"]==15 and d["original_linked_triangles"]==49741 and d["new_authored_triangles"]>150000
assert not d["runtime_connected"] and d["preview_only_camera"]
assert d["route_ground_rays"]==1311 and d["route_body_rays"]==3888 and len(d["routes"])==5
for i,(mode,total) in enumerate((("near",141405),("far",81970))):
 m=json.loads((p/f"mobile-{mode}.json").read_text());assert m["source_blend_sha256"]==d["blend_sha256"] and m["mode"]==mode
 assert m["static_candidate_only"] and m["triangle_count"]==total==sum(v["triangles"] for v in m["modules"].values())
 assert m["mesh_parts"]==len(m["modules"])==(21 if mode=="near" else 20)
 assert [m["actual_ground_rays"],m["actual_body_rays"]]==[1311,3888]
 for f,v in m["modules"].items():
  assert 0<v["vertices"]<65535 and 0<3*v["triangles"]<=150000 and len(v["sha256"])==64
  if len(sys.argv)>i+1:
   dat=(Path(sys.argv[i+1])/f).read_bytes();assert len(dat)==v["bytes"] and hashlib.sha256(dat).hexdigest()==v["sha256"]
   sig,nv,ni=struct.unpack_from("<4sII",dat);assert sig==b"SKF1" and ni//3==v["triangles"] and nv==v["vertices"] and len(dat)==12+28*nv+4*ni
   for k in range(nv):
    x,h,z,a,b,c=struct.unpack_from("<6f",dat,12+28*k)
    assert all(math.isfinite(t) for t in (x,h,z,a,b,c)) and abs(x)<24.6 and -17.3<z<9.4 and -.3<h<21.0 and .9<a*a+b*b+c*c<1.1,(f,k,x,h,z)
   idx=struct.unpack_from("<"+"I"*ni,dat,12+28*nv);assert max(idx)<nv
print("Royal merchant arcade: 15 exact linked source instances; 141405 near/81970 far triangles; true packed supports/body 1311/3888 each. Independent author/native candidates only.")
