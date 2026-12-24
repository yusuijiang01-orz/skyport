"""Independent runtime asset validation; no Unity license needed."""
import math,struct,json
from pathlib import Path
p=Path(__file__).resolve().parents[2]/'SkyportUnity/Assets/Resources/TownLandmarks/compass-fountain.bytes'
b=p.read_bytes();magic,nv,ni=struct.unpack_from('<4sII',b)
assert magic==b'SKF1' and 3<=nv<=65535 and 3<=ni<=90000 and ni%3==0 and len(b)==12+28*nv+4*ni
verts=list(struct.iter_unpack('<6f4B',b[12:12+28*nv]))
assert all(all(map(math.isfinite,v[:6])) and .97<=math.sqrt(sum(x*x for x in v[3:6]))<=1.03 and v[-1]==255 for v in verts)
rad=max(math.hypot(v[0],v[2]) for v in verts);height=max(v[1] for v in verts)
assert rad<=1.99 and height<=3.68 and min(v[1] for v in verts)>=0
assert len(set(tuple(v[6:]) for v in verts))>=8
assert all(0<=i<nv for i, in struct.iter_unpack('<I',b[12+28*nv:]))
stats=json.loads(p.with_suffix('.json').read_text());assert (stats['vertices'],stats['triangles'])==(nv,ni//3) and not stats['preview_water_included_in_asset']
print(f'PASS native compass fountain: {nv} vertices, {ni//3} triangles, r={rad:.3f}m ≤ original 1.99m collision half-width, h={height:.3f}m')
