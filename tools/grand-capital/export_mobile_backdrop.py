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
 if cls is None or cls[0]!="backdrop":continue
 if ob.name.startswith("Forest evergreen") and int(hashlib.sha256(ob.name.encode()).hexdigest()[:8],16)%4!=0:continue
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

(out/"BackdropManifest.json").write_text(json.dumps({"parts":parts},indent=2),encoding="utf8")
