"""Actual author-scene integration of the verified Royal Merchant Arcade.
Preserve game terrain/production pack and all original landmarks. Flatten ONLY
the outer nested collection instances to top-level author scene instances so
the geometry/ray checks cannot miss real original stalls, lamps or fountain.
"""
import bpy,pathlib,json,hashlib,math,os
from mathutils import Matrix,Vector

PLACEMENT=(-59.,14.,8.020)
FOOTPRINT=(24.,13.) # local x +/-24 and local y -17..9, not symmetrical in z
BOUNDS=(-83.,-35.,-3.,23.)
CONNECTOR=[(0.,0.),(-18.,2.3),(-39.,5.65)]
MERCHANT_GROUP="LINKED · Royal merchant arcade in capital (author)"

def overlaps(x,y,z,r):
 """Conservative placement/foliage rejection on the central terrace."""
 if abs(z-8)>.1:return False
 a,b,c,d=BOUNDS
 if x+r+.4>a and x-r-.4<b and y+r+.4>c and y-r-.4<d:return True
 for p,q in zip(CONNECTOR,CONNECTOR[1:]):
  dx=q[0]-p[0];dy=q[1]-p[1];t=max(0,min(1,((x-p[0])*dx+(y-p[1])*dy)/(dx*dx+dy*dy)))
  if math.hypot(x-p[0]-t*dx,y-p[1]-t*dy)<r+1.35:return True
 return False

def place(root,scene):
 root=pathlib.Path(root);path=root/"MerchantArcade/Royal_Merchant_Arcade.blend"
 d=json.loads(path.with_suffix(".json").read_text());sha=hashlib.sha256(path.read_bytes()).hexdigest()
 assert sha==d["blend_sha256"] and len(d["routes"])==5 and d["actual_source_instances"]==15
 with bpy.data.libraries.load(str(path),link=True) as (src,dst):
  dst.collections=["GAME · Royal merchants arcade architecture","GAME · Actual original merchandise and window modules"]
 arch,props=dst.collections
 assert arch is not None and props is not None and len(props.objects)==15
 c=bpy.data.collections.new(MERCHANT_GROUP);scene.collection.children.link(c)
 T=Matrix.Translation(PLACEMENT)
 def instance(name,collection,matrix):
  ob=bpy.data.objects.new(name,None);c.objects.link(ob)
  ob.instance_type="COLLECTION";ob.instance_collection=collection;ob.matrix_world=matrix
  return ob
 instance("Merchant architecture · original author collection",arch,T)
 mapping=[];fountain=None
 for srcob in sorted(props.objects,key=lambda x:x.name):
  assert srcob.parent is None and srcob.instance_type=="COLLECTION" and srcob.instance_collection is not None
  # Source object transform is in its own collection. Preserve collection
  # anchor, rotation, and scale (including original modular lantern anchors).
  # A linked source object that is not evaluated in this scene can
  # report an identity matrix_local. Use the actual saved transform
  # channels (the source objects are unparented XYZ Euler instances).
  assert srcob.rotation_mode=="XYZ"
  saved=Matrix.Translation(srcob.location)@srcob.rotation_euler.to_matrix().to_4x4()@Matrix.Diagonal((*srcob.scale,1.0))
  ob=instance("Merchant linked · "+srcob.name,srcob.instance_collection,T@saved)
  bpy.context.view_layer.update()
  assert max(abs(a-b) for row1,row2 in zip(ob.matrix_world,T@saved) for a,b in zip(row1,row2))<1e-4,srcob.name
  if srcob.name=="Original compass fountain, author sample":fountain=ob
  mapping.append({"source_name":srcob.name,"collection":srcob.instance_collection.name,
    "matrix":[list(row) for row in ob.matrix_world]})
 assert len(c.objects)==16 and fountain is not None
 # Copy only the matching 2 water surfaces and 8 preview jet arcs used
 # by the original source fountain. Real original basins/fixtures remain
 # the collision geometry; water is explicitly author-preview-only.
 from architecture_mesh import Mesh,material
 water=material("Merchant fountain turquoise water preview","438da5",.16,.16,noise=.075)
 water.node_tree.nodes["Principled BSDF"].inputs["Coat Weight"].default_value=.52
 jet=material("Merchant chilled water jet preview","b6e9e9",.15,.09)
 wc=bpy.data.collections.new("PREVIEW · Merchant fountain water only");scene.collection.children.link(wc)
 m=Mesh();m.lathe(0,0,[(.526,.0001),(.526,1.70),(.530,1.70),(.530,.0001)],water,80);m.lathe(0,0,[(1.765,.0001),(1.765,.83),(1.770,.83),(1.770,.0001)],water,64)
 ob=m.finish("Original fountain two water surfaces (preview only)",wc);ob.matrix_world=fountain.matrix_world.copy()
 for i in range(8):
  a=i*2*math.pi/8
  curve=bpy.data.curves.new("Merchant preview water jet "+str(i),"CURVE");curve.dimensions="3D";curve.resolution_u=16;curve.bevel_depth=.024;curve.bevel_resolution=3
  sp=curve.splines.new("POLY");sp.points.add(32)
  for j,point in enumerate(sp.points):
   u=j/32;r=.77+.82*u;h=1.744+1.64*u-2.93*u*u
   point.co=(r*math.cos(a),r*math.sin(a),h,1)
  ob=bpy.data.objects.new(curve.name,curve);wc.objects.link(ob);curve.materials.append(jet);ob.matrix_world=fountain.matrix_world.copy()
 # Only preview lighting. Geometry/authority unchanged; Unity has no new lights.
 for name,p,power,col,size,target in [
  ("Candidate merchant interior light",(0,-2.0,4.40),300,(1,.78,.55),5,(0,2.4,1.35)),
  ("Candidate shopfront reflected daylight",(0,-8,2.8),160,(1,.90,.70),7,(0,2.0,1.2))]:
  light=bpy.data.lights.new(name,"AREA");light.energy=power;light.color=col;light.shape="DISK";light.size=size
  ob=bpy.data.objects.new(name,light);scene.collection.objects.link(ob);ob.location=Vector(p)+Vector(PLACEMENT);ob.rotation_euler=(Vector(target)+Vector(PLACEMENT)-ob.location).to_track_quat("-Z","Y").to_euler()
 return {"source":"MerchantArcade/Royal_Merchant_Arcade.blend","source_sha256":sha,
  "origin_x_z_h":list(PLACEMENT),"bounds_x_min_max_z_min_max":list(BOUNDS),
  "original_source_instances":15,"source_instance_map":mapping,
  "source_linked_triangles":d["new_authored_triangles"]+d["original_linked_triangles"],
  "local_routes":d["routes"],"source_route_ground":d["route_ground_rays"],"source_route_body":d["route_body_rays"],"preview_fountain_water":True,"connector":CONNECTOR,"runtime_connected":False}

def routes_proof(bvh,report,owners=None):
 """Prove exact original 5 local arcade routes at new world placement
 plus traversable connection to compass plaza in actual combined mesh."""
 ox,oy,oz=report["origin_x_z_h"];floor=body=0
 for a,b in report["local_routes"]:
  dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);n=math.ceil(l/.18)
  for side in (-.38,0,.38):
   old=None
   for i in range(n+1):
    t=i/n;x=ox+a[0]+t*dx-side*dy/l;y=oy+a[1]+t*dy+side*dx/l
    hit=bvh.ray_cast(Vector((x,y,oz+.14)),Vector((0,0,-1)),.25)[0]
    assert hit is not None and abs(hit.z-oz)<.045,("merchant merged floor",x,y,hit)
    floor+=1;q=Vector((x,y,oz+.015))
    if old is not None:
     d=q-old
     for z in (.35,1.15,1.93):
      res=bvh.ray_cast(old+Vector((0,0,z)),d.normalized(),d.length);hit=res[0]
      assert hit is None,("merchant merged body",x,y,z,hit,owners[res[2]] if owners is not None and res[2] is not None else "")
      body+=1
    old=q
 assert (floor,body)==(report["source_route_ground"],report["source_route_body"]),(floor,body)
 cf=cb=0
 for a,b in zip(report["connector"],report["connector"][1:]):
  dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);n=math.ceil(l/.25)
  for side in (-.42,0,.42):
   old=None
   for i in range(n+1):
    t=i/n;x=a[0]+t*dx-side*dy/l;y=a[1]+t*dy+side*dx/l
    hit=bvh.ray_cast(Vector((x,y,8.235)),Vector((0,0,-1)),.44)[0]
    assert hit is not None and abs(hit.z-8)<.14,("connector merged floor",x,y,hit)
    cf+=1;q=Vector((x,y,hit.z))
    if old is not None:
     d=q-old
     for z in (.35,1.15,1.93):
      hit=bvh.ray_cast(old+Vector((0,0,z)),d.normalized(),d.length)[0]
      assert hit is None,("connector merged body",x,y,z,hit)
      cb+=1
    old=q
 return {"merchant_support":floor,"merchant_body":body,"plaza_connector_support":cf,"plaza_connector_body":cb}
