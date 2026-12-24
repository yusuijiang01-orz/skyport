"""Verify the actual native far LOD meshes from all seven related exports
together in city transforms. This checks geometry/route contract, not Unity.
blender -b --python-exit-code 1 --python ... -- terrain gate portal mine output.json
"""
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import sys,pathlib,json,struct,math,hashlib
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from capital_routes import segments,terrain_height,STAIRS
root=pathlib.Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
plan=json.loads((root/"plan.json").read_text());dirs=[pathlib.Path(p).resolve() for p in sys.argv[sys.argv.index("--")+1:-1]]
assert len(dirs)==7
out=pathlib.Path(sys.argv[-1]).resolve();vs=[];fs=[];groups={}
for key,p in zip(("terrain","city_gate","central_portal","mine_hall","floating_rune_tower","angel_sanctuary","academy"),dirs):
 if key=="terrain":x=y=z=ang=0
 else:
  o=next(s for s in plan["landmarks"] if s["id"]==key);x,y=o["center"];z=o["base_y"]+.055;ang=math.radians(o.get("yaw",0))
 counts=0;sha={}
 for f in sorted(p.glob("*.bytes")):
  if f.name=="rune-tower-effects.bytes":continue
  data=f.read_bytes();sig,n,m=struct.unpack_from("<4sII",data);assert sig==b"SKF1" and len(data)==12+28*n+4*m and n<65535 and m%3==0
  verts=[struct.unpack_from("<3f",data,12+i*28) for i in range(n)]
  n0=len(vs)
  for px,ph,py in verts:vs.append(Vector((x+px*math.cos(ang)-py*math.sin(ang),y+px*math.sin(ang)+py*math.cos(ang),z+ph)))
  idx=struct.unpack_from("<"+"I"*m,data,12+28*n)
  assert max(idx)<n
  fs.extend((n0+idx[i],n0+idx[i+1],n0+idx[i+2]) for i in range(0,m,3))
  counts+=m//3;sha[f.name]=hashlib.sha256(data).hexdigest()
 assert counts>0
 groups[key]={"triangles":counts,"module_count":len(sha),"mesh_sha256":sha}
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
floor=body=step=0
for name,a,b in segments():
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);n=math.ceil(l/.5)
 for side in (-.45,0,.45):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t-side*dz/l;y=a[1]+dz*t+side*dx/l;z=terrain_height(x,y);assert z is not None
   hit=bvh.ray_cast(Vector((x,y,z+.235)),Vector((0,0,-1)),.44)[0]
   assert hit is not None and abs(hit.z-z)<=.14,(name,x,y,z,hit);floor+=1
   q=Vector((x,y,z))
   if old is not None:
    offset=q-old;length=offset.length
    for h in (.35,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,h)),offset/length,length)[0]
     assert hit is None,(name,tuple(old),tuple(q),h,hit);body+=1
   old=q
for name,y0,y1,z0,z1,n,w in STAIRS:
 for i in range(n):
  y=y0+(i+.5)*(y1-y0)/n;h=z0+(i+1)*(z1-z0)/n
  q=bvh.ray_cast(Vector((0,y,h+.10)),Vector((0,0,-1)),.25)[0]
  assert q is not None and abs(q.z-h)<.015,(name,i,q);step+=1
total=sum(g["triangles"] for g in groups.values());assert total<300000
report={"mode":"combined-far","triangles_total":total,"groups":groups,"actual_floor_support_rays":floor,"actual_body_clearance_rays":body,"actual_stair_tread_rays":step,"runtime_connected":False}
print("COMBINED_FAR_VERIFIED",json.dumps({k:v for k,v in report.items() if k!="groups"}),flush=True);out.write_text(json.dumps(report,indent=2)+"\n")
