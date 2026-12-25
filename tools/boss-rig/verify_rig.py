"""Independent structural check for checked-in SKB1 assets; requires only Python."""
import io, math, pathlib, struct, collections
root=pathlib.Path(__file__).resolve().parents[2]/"SkyportUnity/Assets/Resources/MineBosses"
def check(key,bones,triangles):
 b=io.BytesIO((root/(key+".bytes")).read_bytes())
 def get(fmt):
  s=struct.Struct("<"+fmt)
  return s.unpack(b.read(s.size))
 def string():return b.read(get("H")[0]).decode("utf8")
 magic,nb,nm,nv,nt=get("4s4i")
 assert (magic,nb,nt)==(b"SKB1",bones,triangles) and 0<nm<=16 and 0<nv<65536
 names=[];heads=[]
 for j in range(nb):
  n=string();parent,*p=get("i3f")
  assert n not in names and -1<=parent<j and all(map(math.isfinite,p))
  names.append(n);heads.append(p)
 assert names[0]=="root" and "head" in names and "chest" in names
 for j in range(nm):
  name,tex=string(),string();colors=get("6f");assert name and all(map(math.isfinite,colors))
  if tex:
   img=(root/(tex+".png")).read_bytes()
   assert img[:8]==b"\x89PNG\r\n\x1a\n"
   w,h=struct.unpack(">II",img[16:24]);assert w==h and w in ((256,) if key=="crawler" else (512,1024))
 vertices=[get("8fH") for _ in range(nv)]
 counts=collections.Counter(v[-1] for v in vertices)
 assert all(all(map(math.isfinite,v[:-1])) and 0<=v[-1]<nb for v in vertices)
 assert all(.98<=math.sqrt(sum(x*x for x in v[3:6]))<=1.02 for v in vertices)
 assert len(counts)==nb-1 and 0 not in counts # root has no geometry, but all child bones do
 extent=[max(v[i] for v in vertices)-min(v[i] for v in vertices) for i in range(3)]
 assert abs(min(v[1] for v in vertices))<1e-5
 if key=="crawler":
  assert abs(extent[0]-1.36)<.001 and .78<extent[1]<.85 and 1.30<extent[2]<1.35
  assert all(f"leg_{s}{i}_{joint}" in names for s in ("L","R") for i in range(3) for joint in ("upper","lower"))
  assert "jaw_L" in names and "jaw_R" in names
 else:
  assert 2.0<extent[1]<2.2 and 1.0<extent[0]<2.2
  assert abs(extent[2]-(3.9 if key=="beast" else 1.11405))<.001
 total=0
 for j in range(nm):
  n=get("I")[0];assert n>0 and n%3==0
  indices=get("I"*n);assert all(x<nv for x in indices)
  total+=n
 assert total==nt*3 and b.read()==b""
 # Test the real rigid binding: a rotation around a bone head displaces its actual vertices.
 name="fore_L_upper" if key=="beast" else "hand.R" if key=="dwarf" else "leg_L0_lower"
 at=names.index(name);pivot=heads[at]
 movement=max(math.hypot(v[1]-pivot[1],v[2]-pivot[2]) for v in vertices if v[-1]==at)
 assert movement>.10
 print(f"PASS {key}: {nb} bones, {nt} source triangles, {nm} material groups, {nv} vertices; bounds {tuple(round(x,3) for x in extent)}; articulation radius {movement:.3f} m")
check("beast",22,18302)
check("dwarf",16,17972)

check("crawler",17,8486)
