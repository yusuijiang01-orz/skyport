"""Locate exact original ornamental border flowers from source-color + topology,
and export an independent immutable SKF1 face mask and plant anchors."""
import pathlib,gzip,struct,json,collections,hashlib,sys,math
root=pathlib.Path(__file__).resolve().parents[2]
R=root/"SkyportUnity/Assets/Resources/GrandCapitalFull"
j=json.loads((R/"Manifest.json").read_text(encoding="utf8"))
palette={bytes.fromhex(c):i for i,c in enumerate(("b05545","d3b24e","8b6295","e4dac5"))}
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
 blob=(R/(q["file"]+".bytes")).read_bytes()
 assert hashlib.sha256(blob).hexdigest()==q["sha256"]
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
tri=collections.Counter(find(a) for a,*_ in faces);anchors=[];counts=collections.Counter()
for i,vs in groups.items():
 n=tri[i]; assert n in (38,50),n
 y=min(v[1] for v in vs);bottom=[v for v in vs if abs(v[1]-y)<.0001]
 x=sum(v[0] for v in bottom)/len(bottom);z=sum(v[2] for v in bottom)/len(bottom)
 radius=max(math.hypot(v[0]-x,v[2]-z) for v in vs)
 height=max(v[1] for v in vs)-y
 assert len(bottom)==(7 if n==38 else 9) and abs(radius-(.25 if n==38 else .39))<.001
 assert abs(height-(.40 if n==38 else .63))<.001
 anchors.append(dict(x=round(x,5),y=round(y,5),z=round(z,5),radius=round(radius,3),color=palette[points[i][0]]))
 counts[n]+=1
assert counts=={38:390,50:130} and len(anchors)==520
anchors.sort(key=lambda a:(a["x"],a["z"],a["y"]))
assert len({(a["x"],a["z"],a["y"]) for a in anchors})==520
byfile={q["file"]:q for q in j["parts"]}; rejected=collections.defaultdict(list)
for _,q,f in faces:rejected[q].append(f)
tree=json.loads((R/"CapitalTreeReplacement.json").read_text(encoding="utf8"))
tree_masks={q["baseFile"]:set(q["removed"]) for q in tree["parts"]}
parts=[]
for file,indices in sorted(rejected.items()):
 q=byfile[file];indices.sort()
 assert len(set(indices))==len(indices) and indices[-1]<q["triangles"]
 assert not set(indices)&tree_masks.get(file,set()),"tree/flower overlap"
 parts.append(dict(baseFile=file,baseSHA=q["sha256"],originalTriangles=q["triangles"],removed=indices))
assert sum(len(q["removed"]) for q in parts)==21320
data=dict(schema=1,sourceSHA=j["sourceSHA"],flowerCount=520,removedTriangles=21320,flowers=anchors,parts=parts)
out=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else R/"CapitalGardenReplacement.json"
if out.exists():assert json.loads(out.read_text(encoding="utf8"))==data,"garden mask mismatch"
else:out.write_text(json.dumps(data,separators=(",",":"))+"\n",encoding="utf8")
print("EXACT CAPITAL BORDER FLOWER MASK PASS",len(anchors),len(parts),len(faces),"no tree overlap")
