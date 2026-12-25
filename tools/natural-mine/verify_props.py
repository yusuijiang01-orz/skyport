"""Strict native static prop validation (no Unity, no dependencies)."""
from pathlib import Path
import struct,math,json
root=Path(__file__).resolve().parents[2];res=root/'SkyportUnity'/'Assets'/'Resources'/'NaturalMine';art=root/'Art'/'MineProps';stats=json.loads((art/'mesh-stats.json').read_text())
assert (art/'MineProps.blend').stat().st_size>100000
for name in ('support','supply'):
 data=(res/(name+'-prop.bytes')).read_bytes();at=0
 def read(fmt):
  global at
  result=struct.unpack_from(fmt,data,at);at+=struct.calcsize(fmt);return result
 def string():
  global at
  n,=read('<H');assert n<512;value=data[at:at+n].decode('utf8');at+=n;return value
 assert data[:4]==b'SKM1';at=4;ng,=read('<I');assert 6<=ng<=12
 names=set();total=0;nvtotal=0;radius=0;lo=[1e10]*3;hi=[-1e10]*3
 for g in range(ng):
  label,texture=string(),string();assert label not in names;names.add(label)
  if texture:assert (res/(texture+'-base.png')).read_bytes()[:8]==b'\x89PNG\r\n\x1a\n'
  assert all(math.isfinite(v) for v in read('<6f')); nv,ni=read('<II');assert 3<=nv<30000 and ni>0 and ni%3==0
  verts=[]
  for j in range(nv):
   v=read('<11f');assert all(math.isfinite(k) for k in v);verts.append(v[:3]);radius=max(radius,math.hypot(v[0],v[2]));assert .94<sum(k*k for k in v[3:6])<1.06
   lo=[min(a,b) for a,b in zip(lo,v[:3])];hi=[max(a,b) for a,b in zip(hi,v[:3])]
  indices=read('<%dI'%ni);assert max(indices)<nv;total+=ni//3;nvtotal+=nv
 assert at==len(data) and total==stats[name]['triangles'] and nvtotal==stats[name]['vertices'] and ng==stats[name]['materials']
 assert -.005<=lo[1]<=.005 and hi[1]<(2.70 if name=='support' else .8)
 assert max(abs(lo[0]),abs(hi[0]),abs(lo[2]),abs(hi[2]))<(.55 if name=='support' else .50)
 assert radius<(.74 if name=='support' else .55)
 print(f'PASS {name}: {ng} material groups, {total} triangles, {nvtotal} vertices; envelope {lo}–{hi}')
for tex,size in [('iron',256),('slate-detail',512)]:
 b=(res/(tex+'-base.png')).read_bytes();assert b[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack_from('>II',b,16)==(size,size)
print('PASS original detailed textures and authored model resources')
