"""Grand Capital terrain dimensions, accessible ramps and route graph.
Coordinate order in authoring is (x east, z north, height). This is data for the
actual authoring mesh, not Unity movement. All lengths are in metres.
"""
import math,heapq
# Plan based on the eight reserved landmark sites. Wide platforms, cut corners.
PLATFORMS=[
 ("lower_port",0,[(-124,-130),(124,-130),(140,-114),(140,-62),(-140,-62),(-140,-114)]),
 ("central_city",8,[(-140,-42),(140,-42),(140,24),(124,40),(-124,40),(-140,24)]),
 ("upper_city",22,[(-140,72),(140,72),(140,116),(126,130),(-126,130),(-140,116)]),
]
RAMPS=[
 ("lower_west",(-13,-62,0),(-57,-42,8),13),
 ("lower_east",(13,-62,0),(57,-42,8),13),
 ("upper_west",(-13,40,8),(-81,72,22),15),
 ("upper_east",(13,40,8),(81,72,22),15),
]
STAIRS=[("lower_stairs",-62,-42,0,8,32,10),("upper_stairs",40,72,8,22,56,12)]
NODES={
 "arrival":(0,-112,0),"mine_front":(-80,-116,0),"mine_through":(-80,-86,0),
 "gate_south":(0,-90,0),"gate_north":(0,-67,0),
 "lower_west":RAMPS[0][1],"lower_east":RAMPS[1][1],
 "central_west":RAMPS[0][2],"central_east":RAMPS[1][2],
 "central_south":(0,-34,8),"plaza":(0,0,8),"portal":(57.5,0,8),
 "west_cross":(-63,-22,8),"rune_tower":(-105,-16,8),
 "east_cross":(74,-40,8),"guild":(104,-40,8),
 "upper_west":RAMPS[2][1],"upper_east":RAMPS[3][1],
 "academy_approach":RAMPS[2][2],"cathedral_approach":RAMPS[3][2],
 "academy":(-84,73,22),"cathedral":(85,74.8,22),
 "upper_square":(0,77,22),"sanctuary":(0,80.5,22),
}
EDGES=[
 ("arrival","mine_front",[(0,-118,0),(-80,-118,0)]),
 ("mine_front","mine_through",[]),
 ("arrival","gate_south",[]),("gate_south","gate_north",[]),
 ("gate_north","lower_west",[]),("gate_north","lower_east",[]),
 ("lower_west","central_west",[]),("lower_east","central_east",[]),
 ("central_west","central_south",[]),("central_east","central_south",[]),
 ("central_south","plaza",[]),("plaza","portal",[]),
 ("central_west","west_cross",[]),("west_cross","rune_tower",[]),
 ("central_east","east_cross",[]),("east_cross","guild",[]),
 ("plaza","upper_west",[]),("plaza","upper_east",[]),
 ("upper_west","academy_approach",[]),("upper_east","cathedral_approach",[]),
 ("academy_approach","academy",[]),("cathedral_approach","cathedral",[]),
 ("academy_approach","upper_square",[(-81,73.3,22),(-59,73.3,22)]),("cathedral_approach","upper_square",[(81,73.3,22),(60,73.3,22)]),
 ("upper_square","sanctuary",[]),
]
DESTINATIONS=["gate_north","mine_front","mine_through","plaza","portal","rune_tower","guild","academy","cathedral","sanctuary"]
def polyline(edge):
 a,b,via=edge;return [NODES[a],*via,NODES[b]]
def segments():
 for e in EDGES:
  p=polyline(e)
  for a,b in zip(p,p[1:]):yield e[0]+"→"+e[1],a,b
def slope(a,b):return abs(b[2]-a[2])/math.hypot(b[0]-a[0],b[1]-a[1])
def in_polygon(v,p):
 x,z=v;return all((b[0]-a[0])*(z-a[1])-(b[1]-a[1])*(x-a[0])>=-1e-6 for a,b in zip(p,p[1:]+p[:1]))
def terrain_height(x,z):
 # Ramps are represented by the exact same parallel cross-section as the mesh.
 for _,a,b,w in RAMPS:
  f=(z-a[1])/(b[1]-a[1])
  if 0<=f<=1 and abs(x-(a[0]+f*(b[0]-a[0])))<=w/2+1e-6:return a[2]+f*(b[2]-a[2])
 for _,y,p in PLATFORMS:
  if in_polygon((x,z),p):return y
 return None
def routes():
 graph={k:[] for k in NODES}
 for a,b,via in EDGES:
  points=polyline((a,b,via));length=sum(math.dist(p,q) for p,q in zip(points,points[1:]))
  graph[a].append((b,length,points));graph[b].append((a,length,list(reversed(points))))
 dist={"arrival":0};parent={};queue=[(0,"arrival")]
 while queue:
  d,a=heapq.heappop(queue)
  if d!=dist[a]:continue
  for b,w,p in graph[a]:
   if d+w<dist.get(b,math.inf):
    dist[b]=d+w;parent[b]=(a,p);heapq.heappush(queue,(d+w,b))
 result={}
 for name in DESTINATIONS:
  seq=[];node=name
  while node!="arrival":
   node,p=parent[node];seq.insert(0,p)
  points=seq[0]+[p for q in seq[1:] for p in q[1:]]
  result[name]={"distance_m":round(dist[name],2),"seconds_at_4mps":round(dist[name]/4,1),"waypoints_x_z_h":points}
 return result
def verify_layout():
 assert len(set(NODES))==len(NODES)
 # The two parallel accessible routes have the stipulated max 20% grade.
 for name,a,b,w in RAMPS:
  assert slope(a,b)<=.20
  assert w*abs(b[1]-a[1])/math.hypot(b[0]-a[0],b[1]-a[1])>=5
 checked=0
 for _,a,b in segments():
  assert slope(a,b)<=.20
  length=math.dist(a,b);n=math.ceil(length/.5)
  dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz)
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t;z=a[1]+dz*t;h=a[2]+(b[2]-a[2])*t
   for side in (-.45,0,.45):
    xx=x-side*dz/l;zz=z+side*dx/l;y=terrain_height(xx,zz)
    # Cross section of ramps is at true north/south coordinates. At their
    # endpoints adjacent platforms are flush at the common edge.
    assert y is not None and abs(y-h)<=.21,(_,x,z,side,y,h)
    checked+=1
 return checked
def navigation():
 return {"schema":1,"coordinate_order":"x,z,height","actor_radius_m":.45,
 "walkable_platforms":[{"id":n,"height":h,"polygon_x_z":p} for n,h,p in PLATFORMS],
 "accessible_ramps":[{"id":n,"start_x_z_h":a,"end_x_z_h":b,"cross_section_width_x":w} for n,a,b,w in RAMPS],
 "stairs":[{"id":n,"z_start":a,"z_end":b,"y_start":h0,"y_end":h1,"treads":k,"width":w} for n,a,b,h0,h1,k,w in STAIRS],
 "nodes":NODES,"edges":[{"from":a,"to":b,"via":v} for a,b,v in EDGES],
 "arrival":NODES["arrival"],"destinations":DESTINATIONS,"runtime_connected":False}
if __name__=="__main__":
 import sys,json,pathlib
 if len(sys.argv)>1:pathlib.Path(sys.argv[1]).write_text(json.dumps(navigation(),indent=2)+"\n")
 else:print(verify_layout(),routes())
