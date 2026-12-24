"""Independent geometry/path validation of the capital plan (not Unity NavMesh)."""
import json,math,heapq,pathlib,hashlib
from collections import deque
root=pathlib.Path(__file__).resolve().parents[2]
p=root/"Art/Town/Capital/layout.json";d=json.loads(p.read_text())
xmin,xmax,zmin,zmax=d["bounds"];r=d["player_radius"];s=d["structures"];trim=.4
assert len({b["id"] for b in s})==len(s)
assert all(b["w"]>0 and b["d"]>0 and b["h"]>0 for b in s)
def height(z):
 t=d["terrain"];return t["rise"]*max(0,min(1,(z-t["ramp_start_z"])/(t["ramp_end_z"]-t["ramp_start_z"])))
assert (height(8),height(18),height(28))==(0,2,4)
assert d["terrain"]["rise"]/(28-8)<=.25
def free(x,z):
 if not (xmin+r<=x<=xmax-r and zmin+r<=z<=zmax-r):return False
 return not any(abs(x-b["x"])<b["w"]/2+r+trim and abs(z-b["z"])<b["d"]/2+r+trim for b in s)
start=tuple(d["spawn"]);assert free(*start)
# Conservative half-meter grid and diagonal corner protection; weighted ascent.
step=.5
def to_grid(x,z):return round(x/step),round(z/step)
def pos(a):return a[0]*step,a[1]*step
def ok(a):return free(*pos(a))
source=to_grid(*start);dist={source:0.};queue=[(0.,source)];parent={}
for name,pt in d["destinations"].items():assert free(*pt),(name,pt)
targets={to_grid(*pt):name for name,pt in d["destinations"].items()}
pending=set(targets)
while queue and pending:
 cost,a=heapq.heappop(queue)
 if cost!=dist[a]:continue
 pending.discard(a)
 for dx,dz in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)):
  b=(a[0]+dx,a[1]+dz)
  if not ok(b) or dx and dz and (not ok((a[0]+dx,a[1])) or not ok((a[0],a[1]+dz))):continue
  length=math.sqrt((dx*step)**2+(dz*step)**2+(height(pos(a)[1])-height(pos(b)[1]))**2)
  n=cost+length
  if n<dist.get(b,1e9):dist[b]=n;parent[b]=a;heapq.heappush(queue,(n,b))
assert not pending,pending
results={}
for a,name in targets.items():
 route=[a]
 while route[-1]!=source:route.append(parent[route[-1]])
 route=list(reversed(route))
 # Keep only turning points; the full half-meter walk was used for validation.
 corners=[route[0]]
 for i in range(1,len(route)-1):
  dx1,dz1=route[i][0]-route[i-1][0],route[i][1]-route[i-1][1]
  dx2,dz2=route[i+1][0]-route[i][0],route[i+1][1]-route[i][1]
  if (dx1,dz1)!=(dx2,dz2):corners.append(route[i])
 if route[-1]!=corners[-1]:corners.append(route[-1])
 results[name]={"distance_m":round(dist[a],2),"seconds_at_4mps":round(dist[a]/4,1),"height_m":height(pos(a)[1]),"waypoints":[list(pos(k)) for k in corners]}
assert all(v["distance_m"]<135 for v in results.values()),results
for g in d["gates_overhead"]:
 assert g["clear_height"]>2.1 and g["clear_width"]>6
 assert all(free(g["x"]+i*.5,g["z"]) for i in range(-10,11))
report={"format":1,"checked":len(results),"grid_m":step,"actor_radius_m":r,"trim_clearance_m":trim,"terrain_slope":d["terrain"]["rise"]/20,"results":results}
print(json.dumps({k:v["distance_m"] for k,v in results.items()}))
if __name__=="__main__":
 import sys
 if len(sys.argv)>1:pathlib.Path(sys.argv[1]).write_text(json.dumps(report,indent=2)+"\n")
 else:
  assert json.loads((p.parent/"routes.json").read_text())==report,"Saved route proof no longer matches layout"
  manifest=json.loads((p.parent/"Capital_Blockout.json").read_text())
  assert manifest["layout_sha256"]==hashlib.sha256(p.read_bytes()).hexdigest()
  assert manifest["blend_sha256"]==hashlib.sha256((p.parent/"Capital_Blockout.blend").read_bytes()).hexdigest()
  assert manifest["structures"]==len(s) and manifest["runtime_connected"] is False
  print("Capital path proof and authored asset integrity verified.")
