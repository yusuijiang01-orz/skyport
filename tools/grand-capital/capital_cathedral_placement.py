"""Eastern church author scene link, with verified real approach and interior.
Not a Unity resource, not a new gameplay/teleport destination."""
import bpy,hashlib,pathlib,json,math
from mathutils import Vector
GROUP="LINKED · Eastern cathedral in capital (author)"
ORIGIN=(85.,96.,22.01)
def place(root,scene):
 p=pathlib.Path(root)/"Cathedral/Eastern_Cathedral.blend"
 d=json.loads(p.with_suffix(".json").read_text())
 sha=hashlib.sha256(p.read_bytes()).hexdigest();assert sha==d["blend_sha256"] and not d["runtime_connected"]
 with bpy.data.libraries.load(str(p),link=True) as (src,dst):dst.collections=["GAME · Eastern cathedral"]
 assert dst.collections[0] is not None
 c=bpy.data.collections.new(GROUP);scene.collection.children.link(c)
 o=bpy.data.objects.new("Original eastern cathedral architecture",None);c.objects.link(o);o.instance_type="COLLECTION";o.instance_collection=dst.collections[0];o.location=ORIGIN
 return {"source":"Cathedral/Eastern_Cathedral.blend","source_sha256":sha,"origin":list(ORIGIN),"source_triangles":d["geometry_triangles"],"source_objects":d["objects"],"local_routes":d["routes"],"source_ground":d["route_ground_rays"],"source_body":d["route_body_rays"],"connector":[[85,74.8],[85,78.1]],"runtime_connected":False}
def proof(bvh,r):
 def run(routes,step,offset,tolerance):
  floor=body=0
  for a,b in routes:
   dx=b[0]-a[0];dy=b[1]-a[1];length=math.hypot(dx,dy);n=math.ceil(length/step)
   for side in (-.38,0,.38):
    old=None
    for i in range(n+1):
     x=offset[0]+a[0]+i/n*dx-side*dy/length;y=offset[1]+a[1]+i/n*dy+side*dx/length
     hit=bvh.ray_cast(Vector((x,y,offset[2]+.24)),Vector((0,0,-1)),.40)[0]
     assert hit is not None and abs(hit.z-offset[2])<tolerance,("cathedral ground",x,y,hit)
     floor+=1;q=Vector((x,y,hit.z))
     if old is not None:
      d=q-old
      for z in (.36,1.15,1.9):
       h=bvh.ray_cast(old+Vector((0,0,z)),d.normalized(),d.length)[0]
       assert h is None,("cathedral body",x,y,z,h)
       body+=1
     old=q
  return floor,body
 f,b=run(r["local_routes"],.23,r["origin"],.14)
 assert (f,b)==(r["source_ground"],r["source_body"])
 g,h=run([r["connector"]],.18,(0.,0.,22.),.14)
 return {"interior_support":f,"interior_body":b,"approach_support":g,"approach_body":h}
