"""Bake a bounded compressed Unity runtime bundle from the independently
verified combined far native mesh files, plus a real-mesh walkability grid.
All visual source geometry and original world are preserved; no Unity execution.
blender -b -t 4 --python-exit-code 1 --python ... -- terrain gate portal mine output.bytes
"""
import sys,pathlib,json,math,struct,hashlib,gzip
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from capital_routes import terrain_height,STAIRS,routes,NODES
root=pathlib.Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
plan=json.loads((root/"plan.json").read_text());proof=json.loads((root/"Terrain/combined-far.json").read_text())
dirs=[pathlib.Path(p).resolve() for p in sys.argv[sys.argv.index("--")+1:-1]]
assert len(dirs)==7
out=pathlib.Path(sys.argv[-1]).resolve();out.parent.mkdir(parents=True,exist_ok=True)
vs=[];fs=[];parts=[]
for key,p in zip(("terrain","city_gate","central_portal","mine_hall","floating_rune_tower","angel_sanctuary","academy"),dirs):
 if key=="terrain":x=y=z=ang=0
 else:
  o=next(s for s in plan["landmarks"] if s["id"]==key);x,y=o["center"];z=o["base_y"]+.055;ang=math.radians(o.get("yaw",0))
 hashes={};count=0;c,s=math.cos(ang),math.sin(ang)
 for f in sorted(p.glob("*.bytes")):
  if f.name=="rune-tower-effects.bytes":continue
  data=f.read_bytes();hashes[f.name]=hashlib.sha256(data).hexdigest()
  sig,n,m=struct.unpack_from("<4sII",data)
  assert sig==b"SKF1" and len(data)==12+28*n+4*m and n<65535 and m%3==0
  dest=bytearray(data);n0=len(vs)
  for i in range(n):
   off=12+i*28;px,ph,py,nx,nh,ny=struct.unpack_from("<6f",data,off)
   # Author x,z,h -> Unity x,y,z. Bake world-local transform, so the
   # runtime loader never approximates the landmark yaw or placement.
   X=x+px*c-py*s;Y=z+ph;Z=y+px*s+py*c
   struct.pack_into("<6f",dest,off,X,Y,Z,nx*c-ny*s,nh,nx*s+ny*c)
   # Use exactly the same packed Float32 coordinates for the actual BVH.
   q=struct.unpack_from("<3f",dest,off);vs.append(Vector((q[0],q[2],q[1])))
  idx=struct.unpack_from("<"+"I"*m,data,12+28*n)
  assert max(idx)<n;fs.extend((n0+idx[i],n0+idx[i+1],n0+idx[i+2]) for i in range(0,m,3))
  count+=m//3;parts.append(bytes(dest))
 g=proof["groups"][key];assert hashes==g["mesh_sha256"] and count==g["triangles"],key
assert len(parts)==61 and len(fs)==285129,len(parts)
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
step=.5;x0=-140.;z0=-130.;nx=561;nz=521;blocked=-32768
def expected(x,z):
 # Exact five-step Academy path and its accessible reading chamber.
 if abs(x+84)<=1.65 and 74.4<=z<77.4:return 22.055+(min(4,math.floor((z-74.4+1e-6)/.6))+1)*.2
 if abs(x+84)<=1.65 and 77.4<=z<=97:return 23.055
 # Exact sanctuary approach and ten stone stair heights.
 if abs(x)<=2.1 and 82.2<=z<87.7:return 22.055+(min(9,math.floor((z-82.2+1e-6)/.55))+1)*.2
 if abs(x)<=2.1 and 87.7<=z<=100.5:return 24.055
 # Exact tower podium and south stair heights, baked from the same LOD.
 dx=x+105;r=math.hypot(dx,z)
 if abs(dx)<=1.70 and -13.82<=z<-11.09:
  return 8.055+(min(6,math.floor((z+13.82)/.39))+1)*1.37/7
 if r<=12.65 and not (z<-11.1 and abs(math.atan2(dx,-z))<.205):
  return 9.425
 for _,a,b,h0,h1,n,w in STAIRS:
  if a<=z<b and abs(x)<=w/2-.05:
   i=math.floor((z-a)*n/(b-a));return h0+(i+1)*(h1-h0)/n
 return terrain_height(x,z)
def forbidden(x,z):
 # Preserve the exact wide, geometry-tested gate and mine corridor.
 # The rest of their envelopes are deliberately conservative in this
 # first playable district, and the portal stairs remain off-limits.
 if abs(z+78)<9.0 and abs(x)<38.0 and abs(x)>4.75:return True
 if abs(z+101)<14 and abs(x+80)<20 and abs(x+80)>3.05:return True
 if abs(x-68)<9 and abs(z)<22:return True
 if abs(x)<36.5 and 82.2<=z<115.5 and not (abs(x)<=2.1 and z<=100.5):return True
 if abs(x+84)<22.6 and 74.4<=z<107.02 and not (abs(x+84)<=1.65 and z<=97):return True
 dx=x+105;r=math.hypot(dx,z)
 # Reserve the cliff-like edge except the actual southern stair opening.
 if 12.5<r<13.6 and not (abs(dx)<=1.70 and z<0):return True
 if r<5.6 and not (abs(dx)<=1.18 and z<=1.5):return True
 return False
offsets=((0,0),(.66,0),(-.66,0),(0,.66),(0,-.66),(.46,.46),(.46,-.46),(-.46,.46),(-.46,-.46))
def support(x,z,near=False):
 h=expected(x,z)
 if h is None or forbidden(x,z):return None
 hit=bvh.ray_cast(Vector((x,z,h+.24)),Vector((0,0,-1)),.44)[0]
 # Quantized cells can land exactly on a temple tread seam. Both
 # adjacent verified tread surfaces are legitimate at that seam only.
 seam=abs(x)<=2.1 and 82.2<=z<=87.7 and abs((z-82.2)/.55-round((z-82.2)/.55))<.012
 seam=seam or (abs(x+84)<=1.65 and 74.4<=z<=77.4 and abs((z-74.4)/.6-round((z-74.4)/.6))<.012)
 if hit is None or abs(hit.z-h)>(.215 if seam else .14):return None
 # Real obstruction through the body volume. Conservative footprint
 # exclusions above prevent sampling inside thick masonry bodies.
 hit2=bvh.ray_cast(Vector((x,z,hit.z+2.03)),Vector((0,0,-1)),1.78)[0]
 if hit2 is not None:return None
 # A ray starting inside a cedar trunk can miss its vertical wall.
 # Nearest-surface clearance at torso height catches such thin bodies.
 if near and bvh.find_nearest(Vector((x,z,hit.z+1.10)),.35)[0] is not None:return None
 return hit.z
cells=[];open_count=0
for iz in range(nz):
 z=z0+iz*step
 for ix in range(nx):
  x=x0+ix*step;h=support(x,z,True)
  if h is not None:
   # Sample full conservative body footprint; support outside the
   # current surface means a cliff edge or closed boundary.
   for ox,oz in offsets[1:]:
    if support(x+ox,z+oz) is None:h=None;break
  if h is not None:cells.append(round(h*100));open_count+=1
  else:cells.append(blocked)
 if iz%100==0:print("NAV",iz,open_count,flush=True)
assert open_count>150000
def sample(x,z):
 ix=math.floor((x-x0)/step+.5);iz=math.floor((z-z0)/step+.5)
 if ix<0 or iz<0 or ix>=nx or iz>=nz:return None
 h=cells[iz*nx+ix];return None if h==blocked else h/100
def check_path(points):
 checks=0
 for a,b in zip(points,points[1:]):
  n=math.ceil(math.hypot(b[0]-a[0],b[1]-a[1])/.15)
  for i in range(n+1):
   t=i/n;x=a[0]+(b[0]-a[0])*t;z=a[1]+(b[1]-a[1])*t
   h=sample(x,z);assert h is not None,(a,b,x,z);checks+=1
 return checks
# Essential first city roundtrip plus actual accessible incline routes.
r=routes();route_checks={}
route_waypoints={k:list(r[k]["waypoints_x_z_h"]) for k in r}
# Keep the conservative runtime capsule inside the terrace on the way
# from the east ramp to the guild plot instead of skimming the cliff edge.
gp=route_waypoints["guild"];i=gp.index((57,-42,8));gp.insert(i+1,(57,-40,8))
route_waypoints["rune_entry"]=[(-105,-16,8),(-105,-14.5,8),(-105,-11,9.425),(-105,-6,9.425),(-105,-2,9.425),(-105,-6,9.425),(-105,-11,9.425),(-105,-14.5,8)]
route_waypoints["sanctuary_entry"]=[(0,80.5,22),(0,81.5,22),(0,88,24.055),(0,93,24.055),(0,99.5,24.055),(0,93,24.055),(0,88,24.055),(0,81.5,22),(0,80.5,22)]
route_waypoints["academy_entry"]=[(-84,73,22),(-84,73.5,22),(-84,78,23.055),(-84,86,23.055),(-84,96,23.055),(-84,86,23.055),(-84,78,23.055),(-84,73.5,22),(-84,73,22)]
route_waypoints["direct_stairs"]=[(0,-67,0),(0,-62,0),(0,-42,8),(0,-34,8),(0,0,8),(0,40,8),(0,72,22),(0,80,22)]
for k,points in route_waypoints.items():route_checks[k]=check_path(points)
assert sample(0,-112) is not None and sample(-80,-116) is not None and sample(0,-55) is not None
assert sample(8,-78) is None and sample(-74,-101) is None and sample(68,0) is None and sample(138,-52) is None and sample(200,0) is None
nav=struct.pack("<4sII3f",b"SKCN",nx,nz,x0,z0,step)+struct.pack("<"+"h"*len(cells),*cells)
raw=bytearray(struct.pack("<4sII",b"SKCP",1,len(parts)))
for p in parts:raw+=struct.pack("<I",len(p))+p
raw+=struct.pack("<I",len(nav))+nav
blob=gzip.compress(raw,compresslevel=6,mtime=0);out.write_bytes(blob)
report={"schema":1,"bundle_sha256":hashlib.sha256(blob).hexdigest(),"raw_sha256":hashlib.sha256(raw).hexdigest(),"compressed_bytes":len(blob),"raw_bytes":len(raw),"mesh_parts":len(parts),"triangles":len(fs),"grid":{"nx":nx,"nz":nz,"step":step,"open_cells":open_count,"blocked_cells":len(cells)-open_count,"route_samples":route_checks,"route_waypoints_x_z_h":route_waypoints},"combined_proof_sha256":hashlib.sha256((root/"Terrain/combined-far.json").read_bytes()).hexdigest()}
(root/"Terrain/runtime-bundle.json").write_text(json.dumps(report,indent=2)+"\n")
print("CAPITAL_BUNDLE",json.dumps(report),flush=True)
