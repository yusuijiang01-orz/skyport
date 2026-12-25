"""Portable author/native candidate verification. Actual optional bytes are
verified independently (exporter ray-tests the same bytes after reading them)."""
import pathlib,hashlib,json,struct,math,sys
p=pathlib.Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital/AdventurerGuild"
d=json.loads((p/"Adventurers_District.json").read_text());sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
assert sha(p/"Adventurers_District.blend")==d["blend_sha256"] and not d["runtime_connected"] and d["quality"]=="author"
assert d["objects"]==8 and len(d["routes"])==4 and d["geometry_triangles"]==80948
assert [d["route_ground_rays"],d["route_body_rays"]]==[597,1755]
for i,(mode,total,raw_tri,parts) in enumerate((("near",55934,55952,8),("far",29926,29944,7))):
 r=json.loads((p/f"mobile-{mode}.json").read_text())
 assert r["mode"]==mode and r["author_source_sha256"]==d["blend_sha256"] and r["static_candidate_only"]
 assert [r["actual_ground_rays"],r["actual_body_rays"]]==[597,1755] and r["variant_triangles"]==raw_tri
 assert r["triangle_count"]==total==sum(q["triangles"] for q in r["modules"].values()) and r["mesh_parts"]==len(r["modules"])==parts
 for n,q in r["modules"].items():
  assert q["vertices"]<65535 and q["triangles"]*3<=120000 and len(q["sha256"])==64
  if len(sys.argv)>i+1:
   f=pathlib.Path(sys.argv[i+1])/n;raw=f.read_bytes();assert sha(f)==q["sha256"] and len(raw)==q["bytes"]
   sign,nv,ni=struct.unpack_from("<4sII",raw);assert sign==b"SKF1" and nv==q["vertices"] and ni//3==q["triangles"] and len(raw)==12+28*nv+4*ni
   for j in range(nv):
    x,h,y,nx,nz,ny=struct.unpack_from("<6f",raw,12+j*28);assert all(math.isfinite(a) for a in (x,y,h,nx,nz,ny)) and abs(x)<16.3 and -11.1<y<11.5 and -.17<h<15.2 and .9<nx*nx+nz*nz+ny*ny<1.1
   idx=struct.unpack_from("<"+"I"*ni,raw,12+nv*28);assert max(idx)<nv
print("Adventurers district: same-source near/far 55934/29926 packed triangles; actual 597/1755 route rays each; no Unity connection.")
