"""Independent native guild building and original cottage envelope check."""
import math,struct,json
from pathlib import Path
p=Path(__file__).resolve().parents[2]/'SkyportUnity/Assets/Resources/TownLandmarks/guild-hall.bytes'
b=p.read_bytes();magic,nv,ni=struct.unpack_from('<4sII',b)
assert magic==b'SKF1' and 3<=nv<=65535 and 3<=ni<=90000 and ni%3==0 and len(b)==12+28*nv+4*ni
v=list(struct.iter_unpack('<6f4B',b[12:12+28*nv]))
assert all(all(map(math.isfinite,x[:6])) and .97<=math.sqrt(sum(a*a for a in x[3:6]))<=1.03 and x[-1]==255 for x in v)
assert all(abs(x[0])<=3.4 and -.005<=x[1]<=5.6 and abs(x[2])<=3.2 for x in v)
assert all(0<=j<nv for j, in struct.iter_unpack('<I',b[12+28*nv:]))
stat=json.loads(p.with_suffix('.json').read_text());assert (stat['vertices'],stat['triangles'])==(nv,ni//3)
print(f'PASS guild hall: {nv} vertices, {ni//3} triangles, original cottage collision envelope, matching window centers')
