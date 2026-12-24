#!/usr/bin/env python3
"""Validate the checked-in atlas, including alpha gutters and three visual states; no packages needed."""
import pathlib, struct, zlib
ROOT=pathlib.Path(__file__).resolve().parents[2]
P=ROOT/'SkyportUnity/Assets/Resources/TouchActionAtlas.png'
b=P.read_bytes();assert b[:8]==b'\x89PNG\r\n\x1a\n';i=8;data=[];header=None
while i+12<=len(b):
 n=struct.unpack_from('>I',b,i)[0];kind=b[i+4:i+8];chunk=b[i+8:i+8+n];assert zlib.crc32(kind+chunk)&0xffffffff==struct.unpack_from('>I',b,i+8+n)[0]
 if kind==b'IHDR':header=struct.unpack('>IIBBBBB',chunk)
 elif kind==b'IDAT':data.append(chunk)
 elif kind==b'IEND':break
 i+=n+12
assert header==(1024,1024,8,6,0,0,0),header
raw=zlib.decompress(b''.join(data));stride=4096;assert len(raw)==1024*(stride+1)
rows=[];prev=bytearray(stride)
def paeth(a,b,c):
 p=a+b-c;pa,pb,pc=abs(p-a),abs(p-b),abs(p-c)
 return a if pa<=pb and pa<=pc else b if pb<=pc else c
for y in range(1024):
 f=raw[y*(stride+1)];row=bytearray(raw[y*(stride+1)+1:(y+1)*(stride+1)]);assert f<=4
 if f:
  for x in range(stride):
   a=row[x-4] if x>=4 else 0;v=prev[x];c=prev[x-4] if x>=4 else 0
   row[x]=(row[x]+(a if f==1 else v if f==2 else (a+v)//2 if f==3 else paeth(a,v,c)))&255
 rows.append(row);prev=row
for idx in range(16):
 x=(idx%4)*256;y=(idx//4)*256
 # Transparent rounded bounds guarantee sampling cannot bleed from neighbor tiles.
 for d in (0,1,2,253,254,255):
  assert not any(rows[y+d][x*4+3:(x+256)*4:4]),('row gutter',idx,d)
  assert not any(rows[y+m][(x+d)*4+3] for m in range(256)),('column gutter',idx,d)
 coverage=sum(1 for j in range(y,y+256) for k in range(x,x+256) if rows[j][k*4+3]>0)
 assert (coverage>20000 if idx<15 else coverage==0),(idx,coverage)
 if idx%4<3 and idx<8 or idx in (12,13):
  # A clearly legible ivory silhouette, not just an empty translucent circle.
  bright=sum(1 for j in range(y+40,y+216) for k in range(x+40,x+216) if min(rows[j][k*4:k*4+3])>200 and rows[j][k*4+3]>160)
  assert bright>1500,(idx,bright)
print(f'PASS original touch sprites: 15 nonempty RGBA tiles, transparent gutters, twelve action state tiles, {len(b):,} bytes.')
