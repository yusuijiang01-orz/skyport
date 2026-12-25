"""Original seamless layered slate albedo for the existing mine UVs.
No external materials; deterministic periodic multi-scale grain and faults.
"""
from pathlib import Path
import numpy as np
import struct,zlib
root=Path(__file__).resolve().parents[2];res=root/'SkyportUnity'/'Assets'/'Resources'/'NaturalMine'
N=512;rng=np.random.default_rng(19519);y,x=np.mgrid[0:N,0:N]/N
# periodic noise via bilinear interpolation of a wrapped grid
# all scales tile exactly; bands are warped with several independent fields.
def noise(n):
    a=rng.random((n,n));u=x*n;v=y*n;i=u.astype(int);j=v.astype(int);f=u-i;g=v-j
    f=f*f*(3-2*f);g=g*g*(3-2*g)
    return (1-g)*((1-f)*a[j%n,i%n]+f*a[j%n,(i+1)%n])+g*((1-f)*a[(j+1)%n,i%n]+f*a[(j+1)%n,(i+1)%n])
large=noise(5);medium=noise(12);fine=noise(45);dust=noise(140);micro=rng.random((N,N))
# Level layers bend around faults; narrow quartz seams interleave dark split lines.
warp= .16*(large-.5)+.055*(medium-.5)+.013*(fine-.5)
phase=(y*11+x*3+warp*11)%1
thin=np.exp(-((np.minimum(phase,1-phase))/.055)**2)
ridge=np.exp(-((phase-.15)/.065)**2)
# Sparse intersecting fissures, not a regular Voronoi tiled pattern.
fault=((x*7-y*2+large*.9+medium*.35)%1);fracture=np.exp(-((np.minimum(fault,1-fault))/.025)**2)*(noise(8)>.57)
emboss=(ridge-thin)*(.045+.09*medium)
b=.48+(large-.5)*.20+(medium-.5)*.17+(fine-.5)*.13+(dust-.5)*.11+(micro-.5)*.045+emboss-fracture*.09
flecks=(fine>.81)*(dust>.70)*.075 + (micro>.994)*.05
base=np.stack([b*.99+flecks,b*1.015+flecks,b*1.035+flecks],axis=-1)
img=(np.clip(base,.15,.77)*255).astype(np.uint8);
def chunk(tag,data):return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
raw=b''.join(b'\x00'+row.tobytes() for row in img)
(res/'slate-detail-base.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',N,N,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))
print('MINE_SLATE_DETAIL_PASS',img.shape,img.min(),img.max())
