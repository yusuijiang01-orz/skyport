"""Recover exact emissive fixture anchors from the original native geometry.
Never invent lamp locations or modify the scene, grid, baked materials or assets.
The output is a deterministic manifest independently checked during CI.
"""
import collections,gzip,hashlib,json,pathlib,struct,sys
root=pathlib.Path(__file__).resolve().parents[2]
R=root/"SkyportUnity/Assets/Resources/GrandCapitalFull"
j=json.loads((R/"Manifest.json").read_text(encoding="utf-8"))
def recover(parts,color,kind,expected_n,expected_tri):
    P={};pts=[];parent=[];faces=[];sources={}
    def find(x):
        while parent[x]!=x:parent[x]=parent[parent[x]];x=parent[x]
        return x
    def key(p):
        if p not in P:P[p]=len(pts);pts.append(p);parent.append(len(parent))
        return P[p]
    def union(a,b):
        a,b=find(a),find(b)
        if a!=b:parent[a]=b
    for q in parts:
        blob=(R/(q["file"]+".bytes")).read_bytes()
        assert hashlib.sha256(blob).hexdigest()==q["sha256"]
        raw=gzip.decompress(blob);sig,nv,ni=struct.unpack_from("<4sII",raw);assert sig==b"SKF1"
        v=[struct.unpack_from("<3f",raw,12+i*28) for i in range(nv)]
        c=[raw[12+i*28+24:12+i*28+27] for i in range(nv)]
        ii=struct.unpack_from("<"+"I"*ni,raw,12+nv*28)
        for f in range(0,ni,3):
            a,b,t=ii[f:f+3]
            if c[a]!=color:continue
            assert c[a]==c[b]==c[t]
            aa,bb,cc=(key(v[x]) for x in (a,b,t));union(aa,bb);union(bb,cc)
            faces.append(aa);sources[q["file"]]=q["sha256"]
    groups=collections.defaultdict(list)
    for i,p in enumerate(pts):groups[find(i)].append(p)
    n=collections.Counter(find(a) for a in faces)
    assert len(groups)==expected_n and set(n.values())=={expected_tri},(kind,len(groups),n)
    ret=[]
    for i,p in groups.items():
        lo=[min(v[k] for v in p) for k in range(3)]
        hi=[max(v[k] for v in p) for k in range(3)]
        x,y,z=[round((a+b)/2,5) for a,b in zip(lo,hi)]
        assert .35<hi[0]-lo[0]<.9 and .35<hi[1]-lo[1]<.9 and .35<hi[2]-lo[2]<.9
        if kind=="avenue":assert abs(abs(x)-9.6)<.0001 and y in (4.06,12.06,26.06)
        else:assert -64<x<-54 and 11.5<y<11.9 and 13.5<z<14.5
        ret.append({"x":x,"y":y,"z":z,"kind":kind})
    return ret,sources
a,sa=recover([q for q in j["parts"] if q["group"]=="terrain and civic art"],bytes.fromhex("4eb9dc"),"avenue",16,44)
b,sb=recover(next(g["parts"] for g in j["nearGroups"] if g["index"]==6),bytes.fromhex("e7b773"),"merchant",3,156)
anchors=sorted(a+b,key=lambda x:(x["kind"],x["x"],x["z"]))
result={"schema":1,"sourceSHA":j["sourceSHA"],"lamps":anchors,"avenueTriangles":16*44,"merchantTriangles":3*156,"sources":dict(sorted((sa|sb).items()))}
out=pathlib.Path(sys.argv[1]) if len(sys.argv)>1 else R/"CapitalLamps.json"
if out.exists():assert json.loads(out.read_text(encoding="utf-8"))==result,"native lamp anchor verification failed"
else:out.write_text(json.dumps(result,separators=(",",":"))+"\n",encoding="utf-8")
print("EXACT CAPITAL LAMPS PASS",len(a),"avenue",len(b),"merchant",result["avenueTriangles"],result["merchantTriangles"],"source faces")
