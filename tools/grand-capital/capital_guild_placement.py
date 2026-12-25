"""Link the original authored adventurer district in its reserved city plot.
Combination checks prove interior/side court access, no runtime changes."""
import bpy,hashlib,pathlib,json,math
from mathutils import Vector
GROUP="LINKED · Adventurers district in capital (author)"
ORIGIN=(104.,-28.,8.02)
def place(root,scene):
 p=pathlib.Path(root)/"AdventurerGuild/Adventurers_District.blend";d=json.loads(p.with_suffix(".json").read_text())
 sha=hashlib.sha256(p.read_bytes()).hexdigest();assert sha==d["blend_sha256"] and not d["runtime_connected"]
 with bpy.data.libraries.load(str(p),link=True) as (src,dst):dst.collections=["GAME · Adventurers district"]
 assert dst.collections[0] is not None
 c=bpy.data.collections.new(GROUP);scene.collection.children.link(c)
 o=bpy.data.objects.new("Original adventurers district architecture",None);c.objects.link(o);o.instance_type="COLLECTION";o.instance_collection=dst.collections[0];o.location=ORIGIN
 return {"source":"AdventurerGuild/Adventurers_District.blend","source_sha256":sha,"origin":list(ORIGIN),"source_triangles":d["geometry_triangles"],"source_objects":d["objects"],"local_routes":d["routes"],"source_ground":d["route_ground_rays"],"source_body":d["route_body_rays"],"connector":[[104,-40],[104,-38.5]],"training_connector":[[104,-40],[115.6,-40],[115.6,-38.8]],"runtime_connected":False}
def proof(bvh,r):
 def run(routes,step,offset,tol):
  floor=body=0
  for a,b in routes:
   dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);n=math.ceil(l/step)
   for side in (-.38,0,.38):
    old=None
    for i in range(n+1):
     x=offset[0]+a[0]+i/n*dx-side*dy/l;y=offset[1]+a[1]+i/n*dy+side*dx/l
     hit=bvh.ray_cast(Vector((x,y,offset[2]+.235)),Vector((0,0,-1)),.44)[0]
     assert hit is not None and abs(hit.z-offset[2])<=tol,("guild floor",x,y,hit)
     floor+=1;q=Vector((x,y,hit.z))
     if old is not None:
      d=q-old
      for z in (.36,1.15,1.9):
       hit=bvh.ray_cast(old+Vector((0,0,z)),d.normalized(),d.length)[0]
       assert hit is None,("guild body",x,y,z,hit)
       body+=1
     old=q
  return floor,body
 f,b=run(r["local_routes"],.22,r["origin"],.14);assert (f,b)==(r["source_ground"],r["source_body"])
 cf,cb=run([r["connector"]],.18,(0.,0.,8.),.14)
 tf,tb=run(list(zip(r["training_connector"],r["training_connector"][1:])),.22,(0.,0.,8.),.14)
 return {"interior_support":f,"interior_body":b,"approach_support":cf,"approach_body":cb,"side_court_support":tf,"side_court_body":tb}
