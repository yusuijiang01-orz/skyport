"""Extract exact tree anchors and face masks from verified authored tree components.
No new landscape positions, no modifications to original SKF1 geometry or grid.
Leaves/shrubs share a palette in the ledges: classify by actual component topology,
not broad color rejection. Re-run to independently check the saved manifest.
"""
import pathlib,gzip,struct,json,collections,math,hashlib,sys
root=pathlib.Path(__file__).resolve().parents[2]
R=root/"SkyportUnity/Assets/Resources/GrandCapitalFull"
j=json.loads((R/"Manifest.json").read_text(encoding="utf-8"))
main={bytes.fromhex(c) for c in ("47704a","62894a","8ba65e","a3b46b","527849")}
ledge={bytes.fromhex(c) for c in ("4d7041","73934d","5c8544","8ba45c","3c6946","a0ae69")}
bark={bytes.fromhex("665341"):"court",bytes.fromhex("65513b"):"ledge"}
palette=main|ledge|set(bark)
P={};points=[];parent=[];faces=[]
def find(x):
 while parent[x]!=x:parent[x]=parent[parent[x]];x=parent[x]
 return x
def key(rgb,pos):
 k=(rgb,pos)
 if k not in P:P[k]=len(points);points.append(k);parent.append(len(parent))
 return P[k]
def union(a,b):
 a,b=find(a),find(b)
 if a!=b:parent[a]=b
for q in j["parts"]:
 if q["group"]!="terrain and civic art":continue
 blob=(R/(q["file"]+".bytes")).read_bytes();assert hashlib.sha256(blob).hexdigest()==q["sha256"]
 raw=gzip.decompress(blob);sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1"
 pos=[struct.unpack_from("<3f",raw,12+i*28) for i in range(nv)]
 colors=[raw[12+i*28+24:12+i*28+27] for i in range(nv)]
 idx=struct.unpack_from("<"+"I"*ni,raw,12+28*nv)
 for f in range(0,ni,3):
  a,b,c=idx[f:f+3];rgb=colors[a]
  if rgb not in palette:continue
  assert colors[b]==colors[c]==rgb
  aa,bb,cc=(key(rgb,pos[x]) for x in (a,b,c));union(aa,bb);union(bb,cc)
  faces.append((aa,q["file"],f//3))
groups=collections.defaultdict(list)
for idx,(rgb,pos) in enumerate(points):groups[find(idx)].append(pos)
tri=collections.Counter(find(a) for a,*_ in faces)
removed=set();trees=[];counts=collections.Counter();kept=collections.Counter()
for index,vs in groups.items():
 rgb=points[index][0];n=tri[index]
 if rgb in bark:
  kind=bark[rgb]
  assert n in ((50,) if kind=="court" else (20,68)),(kind,n)
  removed.add(index)
  if n==(50 if kind=="court" else 68):
   y=min(p[1] for p in vs);bottom=[p for p in vs if abs(p[1]-y)<.0001]
   x=sum(p[0] for p in bottom)/len(bottom);z=sum(p[2] for p in bottom)/len(bottom)
   h=(max(p[1] for p in vs)-y)/(.90 if kind=="court" else .86)
   assert len(bottom)==9 and 2.5<h<10.2 and -150<x<150 and -139<z<138, (len(bottom),x,y,z,h)
   trees.append({"x":round(x,5),"y":round(y,5),"z":round(z,5),"height":round(h,5),"kind":kind})
   counts[kind]+=1
 elif rgb in main:
  assert n==96,n;removed.add(index);counts["courtCrowns"]+=1
 elif rgb in ledge:
  assert n in (60,96),n
  if n==96:removed.add(index);counts["ledgeCrowns"]+=1
  else:kept["ornamentalShrubs"]+=1
assert counts["court"]==64 and counts["ledge"]==79 and counts["courtCrowns"]==64*6 and counts["ledgeCrowns"]==79*8,counts
assert len({(t["x"],t["y"],t["z"]) for t in trees})==143
trees.sort(key=lambda t:(t["kind"],t["x"],t["z"],t["y"]))
rejected=collections.defaultdict(list)
for a,q,f in faces:
 if find(a) in removed:rejected[q].append(f)
# SHA-checked exact source triangle offsets, in monotonic order; all other
# original index triples remain unchanged, including planter beds and shrubs.
byfile={q["file"]:q for q in j["parts"]}
parts=[]
for file,indices in sorted(rejected.items()):
 q=byfile[file];indices.sort()
 assert len(set(indices))==len(indices) and indices[-1]<q["triangles"]
 parts.append({"baseFile":file,"baseSHA":q["sha256"],"originalTriangles":q["triangles"],"removed":indices})
result={"schema":1,"sourceSHA":j["sourceSHA"],"treeCount":len(trees),"removedTriangles":sum(len(q["removed"]) for q in parts),"counts":dict(counts),"preservedShrubs":dict(kept),"trees":trees,"parts":parts}
# Emit plain JSON so the source mask is auditable and independent of Unity.
out=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else R/"CapitalTreeReplacement.json"
if out.exists():
 assert json.loads(out.read_text(encoding="utf-8"))==result,"tree replacement resource mismatch"
else:out.write_text(json.dumps(result,separators=(",",":"))+"\n",encoding="utf-8")
print("EXACT TREE ANCHOR AND MASK PASS",len(trees),"trees",result["removedTriangles"],"triangles",dict(counts),"retained",dict(kept),len(parts),"parts")
