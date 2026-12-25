import pathlib,struct,collections,json,math,hashlib,gzip
root=pathlib.Path(__file__).resolve().parents[2];p=root/"SkyportUnity/Assets/Resources/GrandCapitalFull"
raw=(p/"ArtGrid.bytes").read_bytes();sig,nx,nz,x0,z0,step=struct.unpack_from("<4sII3f",raw);a=struct.unpack_from("<"+"h"*(nx*nz),raw,24)
def idx(x,z):
 i=math.floor((x-x0)/step+.5);j=math.floor((z-z0)/step+.5);return j*nx+i
def coords(k):return (x0+(k%nx)*step,z0+(k//nx)*step)
start=idx(0,-112);q=collections.deque([start]);parent={start:-1}
while q:
 n=q.popleft();i,j=n%nx,n//nx;h=a[n]
 for ni,nj in ((i+1,j),(i-1,j),(i,j+1),(i,j-1)):
  if not(0<=ni<nx and 0<=nj<nz):continue
  k=nj*nx+ni
  if k in parent or a[k]==-32768:continue
  x,z=coords(k);limit=43 if abs(x+105)<=1.25 and -14.3<=z<=-10.7 else 34
  if abs(a[k]-h)>limit:continue
  parent[k]=n;q.append(k)
targets={"arrival":(0,-112),"gate":(0,-67),"mine":(-80,-116),"central plaza":(0,0),"portal return":(57.5,0),"rune":(-105,-2),"sanctuary":(0,99),"academy":(-84,95.5),"cathedral interior":(85,109.5),"guild reception":(102,-22.5),"guild court":(115.6,-22.75),"merchant aisle":(-59,12.25),"western twin stair":(-105,72),"eastern twin stair":(105,72)}
results={};paths=[]
for name,(x,z) in targets.items():
 k=idx(x,z);results[name]={"point":[x,z],"reachable":k in parent,"height":a[k]/100 if a[k]!=-32768 else None}
 if k in parent:
  ps=[]
  while k>=0:
   X,Z=coords(k);ps.append({"x":X,"y":a[k]/100,"z":Z});k=parent[k]
  ps.reverse();paths.append({"name":name,"points":ps})
print("CONNECTED",len(parent),json.dumps(results,ensure_ascii=False))
assert all(v["reachable"] for v in results.values())
# Prove both actual author stair centerlines are directly traversable (not a
# route via the other terrace), using same quantized step rule.
for x in (-105,105):
 heights=[a[idx(x,39.5+i*.5)] for i in range(68)]
 assert all(h!=-32768 for h in heights),(x,[39.5+i*.5 for i,h in enumerate(heights) if h==-32768])
 assert all(abs(b-a)<=34 for a,b in zip(heights,heights[1:])),(x,heights)
# Every part's packed checksum and actual vertex/index envelope.
m=json.loads((p/"Manifest.json").read_text(encoding="utf8"));assert hashlib.sha256(raw).hexdigest()==m["gridSHA"]
for part in m["parts"]:
 b=(p/(part["file"]+".bytes")).read_bytes()
 assert hashlib.sha256(b).hexdigest()==part["sha256"] and len(b)==part["packedBytes"]
 d=gzip.decompress(b);magic,nv,ni=struct.unpack_from("<4sII",d);assert magic==b"SKF1" and nv==part["vertices"] and ni//3==part["triangles"] and len(d)==part["rawBytes"]
 for off in range(12,12+28*nv,28):
  x,y,z,nx0,ny0,nz0=struct.unpack_from("<6f",d,off)
  assert abs(x)<=3000 and abs(z)<=3000 and -500<=y<=1000 and .89<=nx0*nx0+ny0*ny0+nz0*nz0<=1.11,(part["file"],x,y,z)
 ix=struct.unpack_from("<"+"I"*ni,d,12+nv*28);assert max(ix)<nv
m["reachableFromArrival"]=results;m["connectedCells"]=len(parent);m["directTwinStairs"]=True
(p/"Manifest.json").write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding="utf8")
(p/"QAPaths.json").write_text(json.dumps({"routes":paths},ensure_ascii=False,separators=(",",":")),encoding="utf8")
print("Verified all 14 destinations, both direct stairs, and every actual author part SHA/mesh bound.")
