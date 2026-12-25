"""Create local mobile art resource set from exact verified author variants.
The desktop original and original 6-landmark native runtime stay intact.
All placement baked using actual author transform origins. No server changes."""
import json, pathlib, gzip, struct, hashlib, shutil
root=pathlib.Path(__file__).resolve().parents[2];desktop=root/"DesktopFullAuthorResources";lod=root/"MobileLOD";out=root/"SkyportUnity/Assets/Resources/GrandCapitalFull"
out.mkdir(parents=True,exist_ok=True)
meta=json.loads((desktop/"Manifest.json").read_text(encoding="utf8"))
author=json.loads((root/"Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.json").read_text(encoding="utf8"))
assert author["candidate_sha256"]==meta["sourceSHA"]
parts=[];nearGroups=[]
def addraw(raw,role,group,dest,offset=None):
 sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1" and len(raw)==12+28*nv+4*ni and nv<65535 and ni%3==0
 if offset:
  data=bytearray(raw);x,y,z=offset
  for i in range(nv):
   p=12+28*i;xx,yy,zz=struct.unpack_from("<3f",data,p);struct.pack_into("<3f",data,p,xx+x,yy+y,zz+z)
  raw=bytes(data)
 name=("Part_" if dest is parts else dest["_prefix"])+f"{len(parts) if dest is parts else len(dest['parts']):04d}"
 blob=gzip.compress(raw,compresslevel=4,mtime=0);(out/(name+".bytes")).write_bytes(blob)
 m=dict(file=name,role=role,group=group,vertices=nv,triangles=ni//3,rawBytes=len(raw),packedBytes=len(blob),sha256=hashlib.sha256(blob).hexdigest())
 (dest if dest is parts else dest["parts"]).append(m)
def transfer_part(p,folder,dest,group=None):
 data=(folder/(p["file"]+".bytes")).read_bytes();assert hashlib.sha256(data).hexdigest()==p["sha256"]
 addraw(gzip.decompress(data),p["role"],group or p["group"],dest)
# Keep actual authored civic art, larger original celestial sanctuary (the
# authored large statue transform differs from legacy LOD), and original
# non-collision magic/water from the full author scene. Other five landmarks
# use the already validated original native far + independently switched near
# assets from the existing project, not duplicate high-resolution geometry.
for q in meta["parts"]:
 if q["group"] in ("terrain and civic art","angel_sanctuary authored building","fountain") or q["role"]=="magic":
  transfer_part(q,desktop,parts)
back=json.loads((lod/"backdrop/BackdropManifest.json").read_text(encoding="utf8"))
for q in back["parts"]:transfer_part(q,lod/"backdrop",parts)
spec=[("merchant",6,(-59.,8.02,14.),1311,3888),("cathedral",7,(85.,22.01,96.),942,2799),("guild",8,(104.,8.02,-28.),597,1755)]
for group,index,offset,floor,body in spec:
 for mode in ("far","near"):
  d=lod/f"{group}-{mode}"
  if group=="merchant" and mode=="near" and (root/"Art/Town/GrandCapital/MerchantArcade/mobile-near-polished.json").exists():
   d=lod/"merchant-near-beveled-ao"
  m=json.loads((d/"mobile-stats.json").read_text(encoding="utf8"))
  assert (m["actual_ground_rays"],m["actual_body_rays"])==(floor,body)
  if mode=="far":dest=parts
  else:dest={"index":index,"name":group,"_prefix":f"Near_{index}_","parts":[]}
  for name,stats in sorted(m["modules"].items()):
   raw=(d/name).read_bytes();assert hashlib.sha256(raw).hexdigest()==stats["sha256"]
   addraw(raw,"solid",group,dest,offset)
  if mode=="near":dest.pop("_prefix");nearGroups.append(dest)
# Legacy far included only in runtime using original verified package groups
# 0,1,2,3,5. No duplicate old terrain/old sanctuary geometry.
legacy=root/"SkyportUnity/Assets/Resources/GrandCapital/Capital.bytes"
raw=gzip.decompress(legacy.read_bytes());sig,v,n=struct.unpack_from("<4sII",raw);assert sig==b"SKCP" and n==61
off=12;baseline=[]
for i in range(n):
 k=struct.unpack_from("<I",raw,off)[0];off+=4;d=raw[off:off+k];off+=k
 _,nv,ni=struct.unpack_from("<4sII",d);baseline.append(ni//3)
baseline_count=sum(baseline[9:38])+sum(baseline[50:61])
assert baseline_count>0
for name in ("ArtGrid.bytes","QAPaths.json"):shutil.copy2(desktop/name,out/name)
r={**meta,"parts":parts,"meshParts":len(parts),"triangles":sum(q["triangles"] for q in parts),"nearGroups":nearGroups,"desktopFullQuality":False,"mobileCandidate":True,"mobileUsesBaseline":True,"legacyFarTriangles":baseline_count,"totalSceneTriangles":sum(q["triangles"] for q in parts)+baseline_count}
polished=root/"Art/Town/GrandCapital/MerchantArcade/mobile-near-polished.json"
if polished.exists():
 p=json.loads(polished.read_text(encoding="utf8"));g=nearGroups[0]
 assert p==json.loads((lod/"merchant-near-beveled-ao/mobile-stats.json").read_text(encoding="utf8"))
 assert p["triangle_count"]==sum(q["triangles"] for q in g["parts"])
 r["merchantPolishedNear"]={"triangles":p["triangle_count"],"meshParts":len(g["parts"]),"sourceSHA":p["source_blend_sha256"],"ambientOcclusion":p["baked_vertex_ao"]}
(out/"Manifest.json").write_text(json.dumps(r,ensure_ascii=False,indent=2),encoding="utf8")
for q in parts+[q for g in nearGroups for q in g["parts"]]:
 data=(out/(q["file"]+".bytes")).read_bytes();assert hashlib.sha256(data).hexdigest()==q["sha256"]
 raw=gzip.decompress(data);sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1" and nv==q["vertices"] and ni//3==q["triangles"]
assert hashlib.sha256((out/"ArtGrid.bytes").read_bytes()).hexdigest()==r["gridSHA"]
print("MOBILE_PACK",r["meshParts"],r["triangles"],r["legacyFarTriangles"],r["totalSceneTriangles"],"near",[(g["name"],sum(q["triangles"] for q in g["parts"])) for g in nearGroups],"bytes",sum(q.stat().st_size for q in out.glob("*.bytes")))
