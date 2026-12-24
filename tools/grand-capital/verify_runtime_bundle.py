"""CI verifies the exact compressed runtime mesh/grid bundle and prior proofs.
Headless C# tests exercise the actual reader and controller. Not Unity.
"""
from pathlib import Path
import gzip,hashlib,json,struct,math
root=Path(__file__).resolve().parents[2]
art=root/"Art/Town/GrandCapital/Terrain"
proof=json.loads((art/"combined-far.json").read_text())
manifest=json.loads((art/"runtime-bundle.json").read_text())
packed=(root/"SkyportUnity/Assets/Resources/GrandCapital/Capital.bytes").read_bytes()
assert hashlib.sha256(packed).hexdigest()==manifest["bundle_sha256"] and len(packed)==manifest["compressed_bytes"]<6200000
assert hashlib.sha256((art/"combined-far.json").read_bytes()).hexdigest()==manifest["combined_proof_sha256"]
raw=gzip.decompress(packed);assert 0<len(raw)==manifest["raw_bytes"]<24000000 and hashlib.sha256(raw).hexdigest()==manifest["raw_sha256"]
sig,version,parts=struct.unpack_from("<4sII",raw);assert sig==b"SKCP" and version==1 and parts==manifest["mesh_parts"]==61
pos=12;tris=0
for k in range(parts):
 length,=struct.unpack_from("<I",raw,pos);pos+=4
 part=memoryview(raw)[pos:pos+length];pos+=length
 sig,nv,ni=struct.unpack_from("<4sII",part)
 assert sig==b"SKF1" and 3<=nv<65535 and ni>=3 and ni%3==0 and len(part)==12+28*nv+4*ni==length
 for i in range(nv):
  x,y,z,a,b,c=struct.unpack_from("<6f",part,12+i*28)
  assert all(math.isfinite(v) for v in (x,y,z,a,b,c)) and abs(x)<=142 and abs(z)<=136 and -35<=y<=95 and .89<=a*a+b*b+c*c<=1.11
 inds=struct.unpack_from("<"+"I"*ni,part,12+28*nv);assert max(inds)<nv
 tris+=ni//3
assert tris==proof["triangles_total"]==manifest["triangles"]==285129
length,=struct.unpack_from("<I",raw,pos);pos+=4
nav=memoryview(raw)[pos:pos+length];assert pos+length==len(raw)
sig,nx,nz,x,z,step=struct.unpack_from("<4sII3f",nav)
assert (sig,nx,nz,x,z,step)==(b"SKCN",561,521,-140,-130,.5) and length==24+2*nx*nz
grid=struct.unpack_from("<"+"h"*nx*nz,nav,24)
assert all(v==-32768 or -15<=v<=2450 for v in grid)
count=sum(v!=-32768 for v in grid)
assert count==manifest["grid"]["open_cells"]>=150000 and len(grid)-count==manifest["grid"]["blocked_cells"]
def walkable(a,b):return grid[round((b-z)/step)*nx+round((a-x)/step)]!=-32768
assert walkable(0,-112) and walkable(-80,-116) and walkable(0,-55) and not walkable(8,-78) and not walkable(-74,-101) and not walkable(68,0)
assert set(manifest["grid"]["route_samples"])=={"gate_north","mine_front","mine_through","plaza","portal","rune_tower","guild","academy","cathedral","sanctuary","direct_stairs","rune_entry","sanctuary_entry","academy_entry"}
assert set(manifest["grid"]["route_waypoints_x_z_h"])==set(manifest["grid"]["route_samples"])
print(f"Grand Capital runtime bundle: 61 exact parts, {tris} triangles, {count} actual mesh-grid cells; source provenance verified.")
near=json.loads((art/"runtime-near-bundle.json").read_text())
assert near["combined_near_author_geometry_triangles"]==535218
assert near["rune_entry_near_floor_rays"]==423 and near["rune_entry_near_body_rays"]==1260
assert near["sanctuary_entry_near_floor_rays"]==588 and near["sanctuary_entry_near_body_rays"]==1755
assert near["academy_entry_near_floor_rays"]==693 and near["academy_entry_near_body_rays"]==2070
assert near["one_near_group_max_visible_triangles"]==354238
assert [near[k] for k in ("actual_floor_support_rays","actual_body_clearance_rays","actual_stair_tread_rays")]==[proof[k] for k in ("actual_floor_support_rays","actual_body_clearance_rays","actual_stair_tread_rays")]
assert set(near["near_groups"])=={"city_gate","central_portal","mine_hall","floating_rune_tower","angel_sanctuary","academy"}
for key,keydir in (("city_gate","Gate"),("central_portal","Portal"),("mine_hall","MineHall"),("floating_rune_tower","RuneTower"),("angel_sanctuary","AngelSanctuary"),("academy","MagicAcademy")):
 g=near["near_groups"][key]
 d=json.loads((art.parent/keydir/"mobile-near.json").read_text())
 assert g["geometry_triangles"]==d["triangle_count"] and g["geometry_parts"]==d["module_count"]
 if all("sha256" in x for x in d["modules"].values()):
  assert sorted(g["native_source_sha256"].values())==sorted(x["sha256"] for x in d["modules"].values()),key
 data=(root/"SkyportUnity/Assets/Resources/GrandCapital"/g["file"]).read_bytes()
 assert len(data)==g["compressed_bytes"]<(1900000 if key=="angel_sanctuary" else 1600000) and hashlib.sha256(data).hexdigest()==g["sha256"]
 raw=gzip.decompress(data);assert len(raw)<8000000
 sig,version,count=struct.unpack_from("<4sII",raw);assert sig==b"SKCL" and version==1 and count==(11 if key=="academy" else 12 if key=="angel_sanctuary" else 7 if key=="floating_rune_tower" else 8)==g["packed_parts"]
 pos=12;triangles=0
 for k in range(count):
  length,=struct.unpack_from("<I",raw,pos);pos+=4;part=memoryview(raw)[pos:pos+length];pos+=length
  sig,nv,ni=struct.unpack_from("<4sII",part);assert sig==b"SKF1" and nv<65535 and ni%3==0 and length==12+28*nv+4*ni
  for i in range(nv):
   x,y,z,a,b,c=struct.unpack_from("<6f",part,12+i*28)
   assert all(math.isfinite(v) for v in (x,y,z,a,b,c)) and abs(x)<=142 and abs(z)<=136 and -35<=y<=95 and .89<=a*a+b*b+c*c<=1.11
  inds=struct.unpack_from("<"+"I"*ni,part,12+28*nv);assert max(inds)<nv
  if key=="central_portal" and k==7:
   assert ni//3==g["fx_triangles"] and all(part[12+i*28+27]==145 for i in range(nv))
  if key=="floating_rune_tower" and k==6:
   assert ni//3==g["fx_triangles"]==d["FX"]["triangles"] and set(part[12+i*28+27] for i in range(nv))=={54,156}
  triangles+=ni//3
 assert pos==len(raw) and triangles==g["geometry_triangles"]+g.get("fx_triangles",0)
print("Grand Capital close LOD: original gate, mine, portal, rune tower, sanctuary and Academy (two separate FX batches), exact native packed proofs; single close group maximum 354238 visible triangles.")
