"""Bake actual complete capital author scene into bounded native local-preview resources.
Original live project and old runtime bundle are untouched. Full-quality desktop
preview, collision from actual evaluated city geometry, not a mobile FPS claim."""
import bpy,sys,pathlib,json,hashlib,gzip,struct,math,ast,collections
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from capital_routes import terrain_height,STAIRS,routes
args=sys.argv[sys.argv.index("--")+1:]
out=pathlib.Path(args[0]).resolve();out.mkdir(parents=True,exist_ok=True)
old=pathlib.Path(args[1]).resolve()
p=pathlib.Path(bpy.data.filepath);meta=json.loads(p.with_suffix(".json").read_text())
assert hashlib.sha256(p.read_bytes()).hexdigest()==meta["candidate_sha256"]
assert len(bpy.data.libraries)==12
sc=bpy.context.scene;deps=bpy.context.evaluated_depsgraph_get()
game=bpy.data.collections["GAME · Grand terrain"]
game_names={game.name}|{c.name for c in game.children_recursive}
linked=[c for c in sc.collection.children if c.name.startswith("LINKED")]
parents={o.name for c in linked for o in c.objects}
background="PREVIEW · Distant alpine ridges (not navigation)"
water="PREVIEW · Merchant fountain water only"
waterparents={o.name for o in bpy.data.collections[water].objects}
rstats={};parts=[];batches=collections.defaultdict(list);batchsize=collections.defaultdict(int)
vcol=[];fcol=[];vcount=0;counts=collections.Counter();renderobjects=collections.Counter()
# Packed record: 6 little-endian float32 and RGBA8 (SKF1 compatible).
dtype=np.dtype([("p","<f4",(3,)),("n","<f4",(3,)),("c","u1",(4,))],align=False)
def writepart(key,arr):
 role,group=key; n=len(parts);name=f"Part_{n:04d}"
 # Deduplicate complete vertex records, not just position (sharp normals/material seams).
 raw=arr.view(np.dtype((np.void,28))).reshape(-1)
 _,first,idx=np.unique(raw,return_index=True,return_inverse=True)
 verts=arr[first];idx=idx.astype("<u4")
 assert len(verts)<65535 and len(idx)%3==0 and len(idx)<=145000
 data=struct.pack("<4sII",b"SKF1",len(verts),len(idx))+verts.tobytes()+idx.tobytes()
 blob=gzip.compress(data,compresslevel=4,mtime=0)
 (out/(name+".bytes")).write_bytes(blob)
 parts.append(dict(file=name,role=role,group=group,vertices=len(verts),triangles=len(idx)//3,rawBytes=len(data),packedBytes=len(blob),sha256=hashlib.sha256(blob).hexdigest()))
def flush(key):
 if batchsize[key]:
  writepart(key,np.concatenate(batches[key]));batches[key]=[];batchsize[key]=0
def queue(key,arr):
 # <=48000 directed corners; <=48000 distinct vertices guaranteed.
 for start in range(0,len(arr),48000):
  a=arr[start:start+48000]
  if batchsize[key]+len(a)>48000:flush(key)
  batches[key].append(a);batchsize[key]+=len(a)
  if batchsize[key]>=48000:flush(key)
def material_rgb(mat):
 if mat is None:return (170,170,170,255)
 c=mat.get("game_rgb")
 if c is not None:return tuple(max(0,min(255,int(x))) for x in c[:3])+(255,)
 c=mat.diffuse_color
 return tuple(max(0,min(255,round(float(x)*255))) for x in c[:3])+(255,)
def classify(inst):
 ob=inst.object; src=ob.original
 if inst.is_instance:
  if not inst.parent:return None
  par=inst.parent.original.name
  if par in waterparents:return ("water","fountain",False)
  if par not in parents:return None
  if "magic geometry" in par:return ("magic",par,False)
  if "Merchant" in par:return ("solid","merchant",True)
  if "cathedral" in par:return ("solid","cathedral",True)
  if "adventurers" in par:return ("solid","guild",True)
  return ("solid",par,True)
 names={c.name for c in src.users_collection}
 if src.hide_render:return None
 if background in names:return ("backdrop","alpine",False)
 if water in names:return ("water","fountain",False)
 if names&game_names:return ("solid","terrain and civic art",True)
 # Design reserve outlines and studio lights/cameras are not actual scenery.
 return None
for inst in deps.object_instances:
 ob=inst.object
 if ob.type not in {"MESH","CURVE"}:continue
 cls=classify(inst)
 if cls is None:continue
 role,group,collision=cls
 me=ob.to_mesh()
 if me is None:continue
 me.calc_loop_triangles();nv=len(me.vertices);nl=len(me.loops);nt=len(me.loop_triangles)
 if nt==0:ob.to_mesh_clear();continue
 xyz=np.empty((nv,3),np.float32);me.vertices.foreach_get("co",xyz.ravel())
 matrix=np.array(inst.matrix_world,dtype=np.float64)
 xyz=(xyz@matrix[:3,:3].T+matrix[:3,3]).astype(np.float32)
 # Geometric triangle vertices and corner indices.
 vi=np.empty((nt,3),np.int32);me.loop_triangles.foreach_get("vertices",vi.ravel())
 li=np.empty((nt,3),np.int32);me.loop_triangles.foreach_get("loops",li.ravel())
 mi=np.empty(nt,np.int32);me.loop_triangles.foreach_get("material_index",mi)
 normals=np.empty((nl,3),np.float32)
 me.corner_normals.foreach_get("vector",normals.ravel())
 normmat=np.linalg.inv(matrix[:3,:3]).T;normals=(normals@normmat.T).astype(np.float32)
 # Remove degenerate zero-area geometry only, preserving the actual render.
 tri=xyz[vi];cross=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);lens=np.linalg.norm(cross,axis=1)
 ok=np.isfinite(lens)&(lens>1e-9);vi=vi[ok];li=li[ok];mi=mi[ok];cross=cross[ok];lens=lens[ok]
 if len(vi)==0:ob.to_mesh_clear();continue
 if collision:
  vcol.append(xyz);fcol.append(vi+vcount);vcount+=nv
 # Axis flip Blender x,y,z -> Unity x,z,y changes handedness; reverse winding.
 vi=vi[:,[0,2,1]];li=li[:,[0,2,1]];pos=xyz[vi].reshape(-1,3)[:,[0,2,1]]
 n=normals[li].reshape(-1,3);ln=np.linalg.norm(n,axis=1);bad=ln<.0001
 if bad.any():n[bad]=np.repeat(cross/lens[:,None],3,axis=0)[bad];ln=np.linalg.norm(n,axis=1)
 n=(n/ln[:,None])[:,[0,2,1]]
 palette=np.array([material_rgb(m) for m in me.materials] or [(190,190,190,255)],dtype=np.uint8)
 colors=np.repeat(palette[np.clip(mi,0,len(palette)-1)],3,axis=0)
 # Actual authored landscape uses a per-point mountain color attribute.
 attr=me.color_attributes.get("MountainColor")
 if attr is not None and attr.domain=="POINT":
  rgb=np.empty((nv,4),np.float32);attr.data.foreach_get("color_srgb",rgb.ravel())
  colors=(np.clip(rgb[vi].reshape(-1,4),0,1)*255+.5).astype(np.uint8)
 arr=np.empty(len(pos),dtype=dtype)
 arr["p"]=pos;arr["n"]=n;arr["c"]=colors
 # World bounds checked and separately handled as non-collision backdrop.
 assert np.all(np.isfinite(pos)) and np.all(np.isfinite(n)),src.name if (src:=ob.original) else ""
 queue((role,group),arr)
 counts[(role,group)]+=len(vi);renderobjects[(role,group)]+=1
 ob.to_mesh_clear()
for key in list(batches):flush(key)
print("PACKED",len(parts),sum(q["triangles"] for q in parts),dict((str(k),int(v)) for k,v in counts.items()),flush=True)
# Real evaluated full city BVH. No backdrop, water or transparent magic collision.
vs=np.concatenate(vcol);fs=np.concatenate(fcol);del vcol,fcol
bvh=BVHTree.FromPolygons(vs.tolist(),fs.tolist(),all_triangles=True);del vs,fs
# Existing exact baseline grid provides old movement restrictions and floor levels.
raw=gzip.decompress(old.read_bytes());sig,ver,n=struct.unpack_from("<4sII",raw)
assert sig==b"SKCP" and ver==1
off=12
for i in range(n):
 k=struct.unpack_from("<I",raw,off)[0];off+=4+k
size=struct.unpack_from("<I",raw,off)[0];nav=raw[off+4:off+4+size]
ns,nx,nz,x0,z0,step=struct.unpack_from("<4sII3f",nav);assert ns==b"SKCN" and nx==561 and nz==521
oldcells=np.frombuffer(nav[24:],dtype="<i2").reshape(nz,nx)
# Old special elevation and shelter exclusions unchanged, extracted definitions
# from existing checked-in exporter (no top-level execution).
tree=ast.parse((pathlib.Path(__file__).parent/"build_runtime_bundle.py").read_text(encoding="utf-8"))
functions=[node for node in tree.body if isinstance(node,ast.FunctionDef) and node.name in {"expected","forbidden"}]
exec(compile(ast.Module(body=functions,type_ignores=[]),"baseline navigation rules","exec"),globals())
def newheight(x,z):
 # Real author-only twin staircase dimensions, checked against actual mesh.
 if 40<=z<=72 and (abs(x-105)<5.25 or abs(x+105)<5.25):
  return 8+min(56,math.floor((z-40)/ (32/56))+1)*.25
 return expected(x,z)
def old_cell(x,z):
 i=math.floor((x-x0)/step+.5);j=math.floor((z-z0)/step+.5)
 return oldcells[j,i] if 0<=i<nx and 0<=j<nz else -32768
def pointdist(x,z,a,b):
 dx,dz=b[0]-a[0],b[1]-a[1];l=dx*dx+dz*dz
 t=max(0,min(1,((x-a[0])*dx+(z-a[1])*dz)/max(l,1e-9)))
 return math.hypot(x-a[0]-t*dx,z-a[1]-t*dz)
pathsegs=[]
checks={}
for key,field in [("merchant","merchant_placement"),("cathedral","cathedral_placement"),("guild","guild_placement")]:
 m=meta[field];origin=m.get("origin",m.get("origin_x_z_h"))
 rr=m.get("local_routes",m.get("routes",[]))
 print("NEW ROUTES",key,origin,rr,flush=True)
 clean=[]
 for a,b in rr:
  a=(a[0]+origin[0],a[1]+origin[1]);b=(b[0]+origin[0],b[1]+origin[1]);clean.append((a,b));pathsegs.append((a,b))
 for f in ("connector","training_connector"):
  c=m.get(f,[])
  for a,b in zip(c,c[1:]):clean.append((a,b));pathsegs.append((a,b))
 checks[key]=clean
# Exclude the 8 solid decorative villas (not intended interior travel).
def villa_block(x,z):
 for a,b,h in meta["decorative_villas"]:
  if abs(x-a)<9 and abs(z-b)<7:return True
 return False
def newroute(x,z):
 return any(pointdist(x,z,a,b)<.70 for a,b in pathsegs)
# New landmarks have true walls; the preexisting grid stops at older solid
# envelopes. For sensitive author-only building plots, open only existing
# true courtyard/support or the verified actual room circulation.
def restricted(x,z):
 if villa_block(x,z):return True
 if 76<x<94 and 80<z<112 and not newroute(x,z):return True
 if 89<x<114 and -34<z<-19 and not newroute(x,z):return True
 if -82<x<-36 and 6<z<23 and not newroute(x,z):return True
 return False
def support(x,z,check_near=False):
 h=newheight(x,z)
 if h is None or forbidden(x,z) or restricted(x,z):return None
 if old_cell(x,z)==-32768 and not newroute(x,z) and not (39.0<=z<=73.0 and (abs(x-105)<5.25 or abs(x+105)<5.25)):return None
 hit=bvh.ray_cast(Vector((x,z,h+.28)),Vector((0,0,-1)),.48)[0]
 if hit is None or abs(hit.z-h)>.23:return None
 if bvh.ray_cast(Vector((x,z,hit.z+2.02)),Vector((0,0,-1)),1.76)[0] is not None:return None
 if check_near and bvh.find_nearest(Vector((x,z,hit.z+1.10)),.34)[0] is not None:return None
 return hit.z
cells=np.full((nz,nx),-32768,dtype="<i2");opens=0
for j in range(nz):
 z=z0+j*step
 for i in range(nx):
  x=x0+i*step;h=support(x,z,True)
  if h is None:continue
  # True geometric clearance; old baseline grid already reserves 0.66m
  # along tested original routes. Use additional capsule offsets.
  if any(support(x+ox,z+oz) is None for ox,oz in ((.35,0),(-.35,0),(0,.35),(0,-.35))):continue
  cells[j,i]=round(h*100);opens+=1
 if j%100==0:print("NAV",j,opens,flush=True)
def cell(x,z):
 i=math.floor((x-x0)/step+.5);j=math.floor((z-z0)/step+.5)
 return int(cells[j,i]) if 0<=i<nx and 0<=j<nz else -32768
# Old path and new routes: report exact blocked samples for repair without
# falsely force-opening cells. New local routing may require path retuning.
baseline=json.loads((p.parent/"runtime-bundle.json").read_text())
for name,pts in baseline["grid"]["route_waypoints_x_z_h"].items():
 checks["old_"+name]=list(zip(pts,pts[1:]))
route_report={}
for name,segments in checks.items():
 bad=[];tested=0
 for a,b in segments:
  nn=max(1,math.ceil(math.hypot(b[0]-a[0],b[1]-a[1])/.20))
  for i in range(nn+1):
   t=i/nn;x=a[0]+(b[0]-a[0])*t;z=a[1]+(b[1]-a[1])*t;tested+=1
   if cell(x,z)==-32768:bad.append([round(x,2),round(z,2)])
 route_report[name]={"samples":tested,"blocked":len(bad),"first":bad[:12]}
print("GRID",opens,route_report,flush=True)
nav=struct.pack("<4sII3f",b"SKCN",nx,nz,x0,z0,step)+cells.tobytes()
(out/"ArtGrid.bytes").write_bytes(nav)
manifest={"schema":1,"sourceSHA":meta["candidate_sha256"],"triangles":sum(q["triangles"] for q in parts),"meshParts":len(parts),"parts":parts,"openCells":opens,"gridSHA":hashlib.sha256(nav).hexdigest(),"routeReport":route_report,"allLandmarks":8,"actualAuthorScene":True,"desktopFullQuality":True}
(out/"Manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print("COMPLETE",len(parts),manifest["triangles"],opens,flush=True)
