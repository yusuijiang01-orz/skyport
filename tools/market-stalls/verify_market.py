"""Independent check of five native market meshes, same collision envelope as original stalls."""
import struct, math,json
from pathlib import Path
root=Path(__file__).resolve().parents[2]/"SkyportUnity/Assets/Resources/TownLandmarks"
stats=json.loads((root/"market-stats.json").read_text())
assert len(stats)==5
total=0
for i,stat in enumerate(stats,1):
 b=(root/f"market-{i}.bytes").read_bytes();magic,nv,ni=struct.unpack_from('<4sII',b)
 assert magic==b'SKF1' and 3<=nv<=65535 and 3<=ni<30000 and ni%3==0 and len(b)==12+28*nv+4*ni
 vs=list(struct.iter_unpack('<6f4B',b[12:12+nv*28]))
 assert all(all(map(math.isfinite,v[:6])) and .97<=math.sqrt(sum(x*x for x in v[3:6]))<=1.03 and v[-1]==255 for v in vs)
 assert all(abs(v[0])<=1.61 and -.005<=v[1]<=2.75 and abs(v[2])<=.87 for v in vs)
 assert all(0<=j<nv for j, in struct.iter_unpack('<I',b[12+28*nv:]))
 assert len(set(v[6:] for v in vs))>=5 and stat["venue"]==i and stat["vertices"]==nv and stat["triangles"]==ni//3
 total+=ni//3
 print(f'PASS market-{i}: {nv} vertices, {ni//3} triangles, original footprint')
print(f'All five one-mesh stalls: {total} triangles')
