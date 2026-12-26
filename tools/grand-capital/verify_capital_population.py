#!/usr/bin/env python3
"""Verify the 18 actual source placements against the full native capital grid.
No Unity, no generated scene and no real player data.
"""
from pathlib import Path
from collections import deque
import math,re,struct
ROOT=Path(__file__).resolve().parents[2]
source=(ROOT/'SkyportUnity/Assets/Scripts/CapitalLifeRules.cs').read_text()
post_re=re.compile(r'new\("([^"]*)","([^"]*)","([^"]*)","([^"]*)",([\-\d.f]+),([\-\d.f]+),([\-\d.f]+),([\-\d.f]+),(\d+),(\d+)\)')
posts=[(m[0],m[1],m[2],m[3],*[float(x.rstrip('f')) for x in m[4:8]],int(m[8]),int(m[9])) for m in post_re.findall(source)]
assert len(posts)==18
assert sum(bool(p[0]) for p in posts)==6
assert {p[0] for p in posts if p[0]}=={'bar','shop','auction','smith','gear'}
p=(ROOT/'SkyportUnity/Assets/Resources/GrandCapitalFull/ArtGrid.bytes').read_bytes()
magic,nx,nz,x0,z0,step=struct.unpack_from('<Iii3f',p)
assert magic==0x4e434b53 and (nx,nz,x0,z0,step)==(561,521,-140.,-130.,.5)
grid=struct.unpack_from('<'+'h'*(nx*nz),p,24)
def cell(x,z):
 if 0<=x<nx and 0<=z<nz:
  v=grid[z*nx+x]
  if v!=-32768:return v*.01
def idx(v,origin):return math.floor((v-origin)/step+.5)
def h(x,z):
 if x<x0 or z<z0 or x>x0+(nx-1)*step or z>z0+(nz-1)*step:return None
 u,v=(x-x0)/step,(z-z0)/step
 a=cell(math.floor(u+.5),math.floor(v+.5))
 if a is None:return None
 i,j=math.floor(u),math.floor(v)
 vals=[cell(i,j),cell(i+1,j),cell(i,j+1),cell(i+1,j+1)]
 if all(k is not None for k in vals) and max(vals)-min(vals)<=.32:
  a,b,c,d=vals;tx=u-i;tz=v-j
  return a+(b-a)*tx+(c+(d-c)*tx-(a+(b-a)*tx))*tz
 return a
def valid(x,z):
 base=h(x,z)
 return base is not None and all(v is not None and abs(v-base)<.32 for v in [h(x+.35,z),h(x-.35,z),h(x,z+.35),h(x,z-.35)])
# Single connected-component BFS from normal arrival, same four-neighbor rules as C#.
start=(idx(0,x0),idx(-112,z0));seen={start};queue=deque([start])
while queue:
 ix,iz=queue.popleft();y=cell(ix,iz);x,z=x0+ix*step,z0+iz*step
 for i,j in [(ix-1,iz),(ix+1,iz),(ix,iz-1),(ix,iz+1)]:
  if (i,j) in seen:continue
  v=cell(i,j)
  mid=h((x+x0+i*step)*.5,(z+z0+j*step)*.5)
  if v is not None and mid is not None and abs(y-v)<=.34 and abs(y-mid)<=.34 and abs(v-mid)<=.34:
   seen.add((i,j));queue.append((i,j))
samples=0
for service,name,person,line,x,z,tx,tz,species,look in posts:
 n=max(1,math.ceil(math.hypot(tx-x,tz-z)/.15));prev=None
 for i in range(n+1):
  xx=x+(tx-x)*i/n;zz=z+(tz-z)*i/n;y=h(xx,zz)
  assert valid(xx,zz) and (prev is None or abs(prev-y)<=.32),(person,xx,zz)
  assert (idx(xx,x0),idx(zz,z0)) in seen,(person,'not connected',xx,zz)
  prev=y;samples+=1
 print(f'{person} {service or "resident"}: {x:.2f},{z:.2f} -> {tx:.2f},{tz:.2f} at {h(x,z):.2f}m PASS')
print(f'PASS {len(posts)} residents, 6 existing commerce posts, {samples} body/route samples, {len(seen)} connected city cells.')
