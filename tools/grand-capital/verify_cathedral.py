"""Check actual cathedral author and two generated native candidate LOD proofs.
If export directories are supplied, independently verify the actual bytes."""
import pathlib,hashlib,json,struct,math,sys
p=pathlib.Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital/Cathedral"
d=json.loads((p/"Eastern_Cathedral.json").read_text())
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
assert sha(p/"Eastern_Cathedral.blend")==d["blend_sha256"] and not d["runtime_connected"]
assert d["objects"]==11 and len(d["routes"])==3 and d["geometry_triangles"]>550000
assert [d["route_ground_rays"],d["route_body_rays"]]==[942,2799]
for i,(mode,total,parts) in enumerate((("near",267144,17),("far",149660,9))):
 r=json.loads((p/f"mobile-{mode}.json").read_text())
 assert r["mode"]==mode and r["author_source_sha256"]==d["blend_sha256"] and r["static_candidate_only"]
 assert [r["actual_ground_rays"],r["actual_body_rays"]]==[942,2799]
 assert r["triangle_count"]==r["variant_triangles"]==total==sum(q["triangles"] for q in r["modules"].values()) and r["mesh_parts"]==len(r["modules"])==parts
 for n,q in r["modules"].items():
  assert q["vertices"]<65535 and q["triangles"]*3<=120000 and len(q["sha256"])==64
  if len(sys.argv)>i+1:
   f=pathlib.Path(sys.argv[i+1])/n;raw=f.read_bytes();assert sha(f)==q["sha256"] and len(raw)==q["bytes"]
   sign,nv,ni=struct.unpack_from("<4sII",raw);assert sign==b"SKF1" and nv==q["vertices"] and ni//3==q["triangles"] and len(raw)==12+28*nv+4*ni
   for j in range(nv):
    x,h,y,nx,nz,ny=struct.unpack_from("<6f",raw,12+j*28);assert all(math.isfinite(a) for a in (x,y,h,nx,nz,ny)) and abs(x)<23.5 and abs(y)<20 and 0<=h<52 and .9<nx*nx+nz*nz+ny*ny<1.1
   idx=struct.unpack_from("<"+"I"*ni,raw,12+nv*28);assert max(idx)<nv
print("Eastern cathedral: same-source near/far 267144/149660 triangles, actual packed 942/2799 route rays each. Author candidate, not Unity.")
