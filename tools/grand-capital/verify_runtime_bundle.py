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
assert hashlib.sha256(packed).hexdigest()==manifest["bundle_sha256"] and len(packed)==manifest["compressed_bytes"]<4000000
assert hashlib.sha256((art/"combined-far.json").read_bytes()).hexdigest()==manifest["combined_proof_sha256"]
raw=gzip.decompress(packed);assert 0<len(raw)==manifest["raw_bytes"]<18000000 and hashlib.sha256(raw).hexdigest()==manifest["raw_sha256"]
sig,version,parts=struct.unpack_from("<4sII",raw);assert sig==b"SKCP" and version==1 and parts==manifest["mesh_parts"]==32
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
assert tris==proof["triangles_total"]==manifest["triangles"]==124116
length,=struct.unpack_from("<I",raw,pos);pos+=4
nav=memoryview(raw)[pos:pos+length];assert pos+length==len(raw)
sig,nx,nz,x,z,step=struct.unpack_from("<4sII3f",nav)
assert (sig,nx,nz,x,z,step)==(b"SKCN",561,521,-140,-130,.5) and length==24+2*nx*nz
grid=struct.unpack_from("<"+"h"*nx*nz,nav,24)
assert all(v==-32768 or -15<=v<=2240 for v in grid)
count=sum(v!=-32768 for v in grid)
assert count==manifest["grid"]["open_cells"]>=150000 and len(grid)-count==manifest["grid"]["blocked_cells"]
def walkable(a,b):return grid[round((b-z)/step)*nx+round((a-x)/step)]!=-32768
assert walkable(0,-112) and walkable(-80,-116) and walkable(0,-55) and not walkable(8,-78) and not walkable(-74,-101) and not walkable(68,0)
assert set(manifest["grid"]["route_samples"])=={"gate_north","mine_front","mine_through","plaza","portal","rune_tower","guild","academy","cathedral","sanctuary","direct_stairs"}
assert set(manifest["grid"]["route_waypoints_x_z_h"])==set(manifest["grid"]["route_samples"])
print(f"Grand Capital runtime bundle: 32 exact parts, {tris} triangles, {count} actual mesh-grid cells; source provenance verified.")
