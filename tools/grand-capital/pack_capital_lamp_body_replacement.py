"""Recover the exact original avenue lamp bodies by source anchor, RGB palette
and source height envelope, with SHA and per-component face counts."""
import pathlib,struct,gzip,hashlib,json,collections,sys
root=pathlib.Path(__file__).resolve().parents[2] if (pathlib.Path(__file__).resolve().parents[2]/"SkyportUnity").is_dir() else pathlib.Path.cwd()
R=root/"SkyportUnity/Assets/Resources/GrandCapitalFull"
j=json.loads((R/"Manifest.json").read_text(encoding="utf8"))
source=json.loads((R/"CapitalLamps.json").read_text(encoding="utf8"))
assert source["sourceSHA"]==j["sourceSHA"]
lamps=[l for l in source["lamps"] if l["kind"]=="avenue"];assert len(lamps)==16
palette={"f0ede2":116,"4eb9dc":44,"c4a15b":28}
masks={};counts=collections.defaultdict(collections.Counter)
for q in j["parts"]:
 if q["group"]!="terrain and civic art":continue
 blob=(R/(q["file"]+".bytes")).read_bytes();assert hashlib.sha256(blob).hexdigest()==q["sha256"]
 raw=gzip.decompress(blob);sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1"
 pos=[struct.unpack_from("<3f",raw,12+i*28) for i in range(nv)]
 col=[raw[12+i*28+24:12+i*28+27].hex() for i in range(nv)]
 ix=struct.unpack_from("<"+"I"*ni,raw,12+nv*28)
 for i in range(0,ni,3):
  a,b,c=ix[i:i+3];color=col[a]
  if color not in palette:continue
  assert col[b]==col[c]==color
  matches=[l for l in lamps if all(abs(v[0]-l["x"])<.57 and abs(v[2]-l["z"])<.57 and l["y"]-4.0601<=v[1]<=l["y"]+.6601 for v in (pos[a],pos[b],pos[c]))]
  assert len(matches)<=1
  if matches:
   l=matches[0];counts[(l["x"],l["z"])][color]+=1;masks.setdefault(q["file"],[]).append(i//3)
assert len(counts)==16 and all(dict(c)==palette for c in counts.values()),counts
tree=json.loads((R/"CapitalTreeReplacement.json").read_text(encoding="utf8"))
garden=json.loads((R/"CapitalGardenReplacement.json").read_text(encoding="utf8"))
old=collections.defaultdict(set)
for m in tree["parts"]+garden["parts"]:old[m["baseFile"]].update(m["removed"])
parts=[];byfile={q["file"]:q for q in j["parts"]}
for file,indices in sorted(masks.items()):
 q=byfile[file];assert indices==sorted(set(indices)) and not set(indices)&old[file]
 parts.append(dict(baseFile=file,baseSHA=q["sha256"],originalTriangles=q["triangles"],removed=indices))
assert sum(len(q["removed"]) for q in parts)==3008
out=dict(schema=1,sourceSHA=j["sourceSHA"],lampCount=16,removedTriangles=3008,lamps=lamps,parts=parts)
path=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else R/"CapitalLampBodyReplacement.json"
if path.exists():assert json.loads(path.read_text(encoding="utf8"))==out,"lamp mask mismatch"
else:path.write_text(json.dumps(out,separators=(",",":"))+"\n",encoding="utf8")
print("EXACT CAPITAL LAMP BODY MASK PASS",len(lamps),len(parts),3008,"no tree/garden overlap")
