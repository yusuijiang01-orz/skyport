"""Bake verified near LOD landmark packs and portal's existing visual FX.
Retest native near structures in the exact same far-terrain city coordinates.
blender -b -t 4 --python-exit-code 1 --python tools/grand-capital/build_capital_near.py -- terrain gate portal mine outputdir
"""
import bpy,sys,pathlib,json,struct,math,hashlib,gzip
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from capital_routes import segments,terrain_height,STAIRS
root=pathlib.Path(__file__).resolve().parents[2]/"Art/Town/GrandCapital"
plan=json.loads((root/"plan.json").read_text());far=json.loads((root/"Terrain/combined-far.json").read_text())
dirs=[pathlib.Path(p).resolve() for p in sys.argv[sys.argv.index("--")+1:-1]]
out=pathlib.Path(sys.argv[-1]).resolve();out.mkdir(parents=True,exist_ok=True)
vs=[];fs=[];groups={};bundle={}
def transform(data,x,y,z,ang,collision=True):
 sig,n,m=struct.unpack_from("<4sII",data);assert sig==b"SKF1" and n<65535 and m%3==0 and len(data)==12+28*n+4*m
 d=bytearray(data);n0=len(vs);c,s=math.cos(ang),math.sin(ang)
 for i in range(n):
  off=12+i*28;px,ph,py,nx,nh,ny=struct.unpack_from("<6f",data,off)
  struct.pack_into("<6f",d,off,x+px*c-py*s,z+ph,y+px*s+py*c,nx*c-ny*s,nh,nx*s+ny*c)
  if collision:
   q=struct.unpack_from("<3f",d,off);vs.append(Vector((q[0],q[2],q[1])))
 idx=struct.unpack_from("<"+"I"*m,data,12+28*n);assert max(idx)<n
 if collision:fs.extend((n0+idx[i],n0+idx[i+1],n0+idx[i+2]) for i in range(0,m,3))
 return bytes(d),m//3,n
# Actual existing portal authored FX, no invented art and no colliders.
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(str(root/"Portal/Central_Portal.blend"),link=False) as (src,dst):
 dst.collections=["FX · Separate emissive geometry"]
fx=dst.collections[0];bpy.context.scene.collection.children.link(fx);bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
vert=[];ind=[];index={}
for ob in fx.objects:
 eo=ob.evaluated_get(deps);me=eo.to_mesh();me.calc_loop_triangles();normal=ob.matrix_world.to_3x3().inverted().transposed()
 for t in me.loop_triangles:
  color=tuple(int(v) for v in me.materials[t.material_index]["game_rgb"]);alpha=145
  for k in (t.loops[0],t.loops[2],t.loops[1]):
   v=ob.matrix_world@me.vertices[me.loops[k].vertex_index].co;n=(normal@me.corner_normals[k].vector).normalized()
   key=(v.x,v.z,v.y,n.x,n.z,n.y,*color,alpha)
   if key not in index:index[key]=len(vert);vert.append(key)
   ind.append(index[key])
 eo.to_mesh_clear()
assert len(vert)<65535 and 0<len(ind)//3<15000
fxraw=bytearray(struct.pack("<4sII",b"SKF1",len(vert),len(ind)))
for v in vert:fxraw+=struct.pack("<6f4B",*v)
fxraw+=struct.pack("<"+"I"*len(ind),*ind)
for key,p,folder in zip(("terrain","city_gate","central_portal","mine_hall","floating_rune_tower","angel_sanctuary","academy"),dirs,(None,"Gate","Portal","MineHall","RuneTower","AngelSanctuary","MagicAcademy")):
 if key=="terrain":x=y=z=ang=0
 else:
  o=next(s for s in plan["landmarks"] if s["id"]==key);x,y=o["center"];z=o["base_y"]+.055;ang=math.radians(o.get("yaw",0))
 count=0;parts=[];hashes={}
 for f in sorted(p.glob("*.bytes")):
  if f.name=="rune-tower-effects.bytes":continue
  data=f.read_bytes();hashes[f.name]=hashlib.sha256(data).hexdigest()
  part,tri,n=transform(data,x,y,z,ang);parts.append(part);count+=tri
 if key=="terrain":
  assert hashes==far["groups"][key]["mesh_sha256"] and count==far["groups"][key]["triangles"]
 else:
  proof=json.loads((root/folder/"mobile-near.json").read_text())
  assert count==proof["triangle_count"] and len(parts)==proof["module_count"]
  # Newer author manifests bind independent bytes to each authored module.
  if all("sha256" in x for x in proof["modules"].values()):
   assert sorted(hashes.values())==sorted(x["sha256"] for x in proof["modules"].values()),key
  groups[key]={"geometry_parts":len(parts),"geometry_triangles":count,"native_source_sha256":hashes}
  if key=="floating_rune_tower":
   dat=(p/"rune-tower-effects.bytes").read_bytes();assert hashlib.sha256(dat).hexdigest()==proof["FX"]["sha256"]
   pfx,fxtris,_=transform(dat,x,y,z,ang,False);parts.append(pfx);groups[key]["fx_triangles"]=fxtris
  if key=="central_portal":
   pfx,fxtris,_=transform(bytes(fxraw),x,y,z,ang,False);parts.append(pfx);groups[key]["fx_triangles"]=fxtris
  buf=bytearray(struct.pack("<4sII",b"SKCL",1,len(parts)))
  for part in parts:buf+=struct.pack("<I",len(part))+part
  packed=gzip.compress(buf,compresslevel=6,mtime=0);name={"city_gate":"GateNear","central_portal":"PortalNear","mine_hall":"MineNear","floating_rune_tower":"RuneNear","angel_sanctuary":"SanctuaryNear","academy":"AcademyNear"}[key]
  (out/(name+".bytes")).write_bytes(packed)
  groups[key].update({"packed_parts":len(parts),"file":name+".bytes","compressed_bytes":len(packed),"sha256":hashlib.sha256(packed).hexdigest()})
# Actual combined near geometry, excluding noncolliding effect.
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True);floor=body=steps=0
for name,a,b in segments():
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);n=math.ceil(l/.5)
 for side in (-.45,0,.45):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t-side*dz/l;y=a[1]+dz*t+side*dx/l;z=terrain_height(x,y)
   assert z is not None
   hit=bvh.ray_cast(Vector((x,y,z+.235)),Vector((0,0,-1)),.44)[0]
   assert hit is not None and abs(hit.z-z)<=.14,(name,x,y,z,hit);floor+=1
   q=Vector((x,y,z))
   if old is not None:
    offset=q-old;length=offset.length
    for h in (.35,1.15,1.9):
     hit=bvh.ray_cast(old+Vector((0,0,h)),offset/length,length)[0];assert hit is None,(name,old,q,h,hit);body+=1
   old=q
for name,y0,y1,z0,z1,n,w in STAIRS:
 for i in range(n):
  y=y0+(i+.5)*(y1-y0)/n;h=z0+(i+1)*(z1-z0)/n
  q=bvh.ray_cast(Vector((0,y,h+.10)),Vector((0,0,-1)),.25)[0];assert q is not None and abs(q.z-h)<.015;steps+=1
# Exact packed near terrain and tower mesh support across the actual entry;
# sample the same corridor at multiple offsets. Do not substitute the grid.
rune_floor=rune_body=0
for side in (-.42,0,.42):
 old=None
 for i in range(141):
  z=-16+i*.10
  if z<-13.82:h=8
  elif z<-11.09:h=8.055+(min(6,math.floor((z+13.82)/.39))+1)*1.37/7
  else:h=9.425
  x=-105+side
  hit=bvh.ray_cast(Vector((x,z,h+.21)),Vector((0,0,-1)),.39)[0]
  assert hit is not None and abs(hit.z-h)<=.14,("rune entry near support",x,z,h,hit)
  q=Vector((x,z,hit.z));rune_floor+=1
  if old is not None:
   v=q-old
   for head in (.40,1.15,1.9):
    wall=bvh.ray_cast(old+Vector((0,0,head)),v.normalized(),v.length)[0]
    assert wall is None,("rune entry near body",x,z,head,wall)
    rune_body+=1
  old=q
angel_floor=angel_body=0
for side in (-.42,0,.42):
 old=None
 for i in range(196):
  z=80.523+i*.10
  if z<82.2:h=22
  elif z<87.7:h=22.055+(min(9,math.floor((z-82.2+1e-5)/.55))+1)*.2
  else:h=24.055
  hit=bvh.ray_cast(Vector((side,z,h+.24)),Vector((0,0,-1)),.44)[0]
  assert hit is not None and abs(hit.z-h)<=.14,("sanctuary entry near support",side,z,h,hit)
  q=Vector((side,z,hit.z));angel_floor+=1
  if old is not None:
   v=q-old
   for head in (.40,1.15,1.9):
    wall=bvh.ray_cast(old+Vector((0,0,head)),v.normalized(),v.length)[0]
    assert wall is None,("sanctuary entry near body",side,z,head,wall)
    angel_body+=1
  old=q
academy_floor=academy_body=0
for side in (-.42,0,.42):
 old=None
 for i in range(231):
  z=73.023+i*.10
  if z<74.4:h=22
  elif z<77.4:h=22.055+(min(4,math.floor((z-74.4+1e-6)/.6))+1)*.2
  else:h=23.055
  x=-84+side
  hit=bvh.ray_cast(Vector((x,z,h+.24)),Vector((0,0,-1)),.44)[0]
  assert hit is not None and abs(hit.z-h)<=.14,("academy entry near support",x,z,h,hit)
  q=Vector((x,z,hit.z));academy_floor+=1
  if old is not None:
   v=q-old
   for head in (.40,1.15,1.9):
    wall=bvh.ray_cast(old+Vector((0,0,head)),v.normalized(),v.length)[0]
    assert wall is None,("academy entry near body",x,z,head,wall)
    academy_body+=1
  old=q
total=len(fs);assert total==535218
report={"schema":1,"near_groups":groups,"combined_near_author_geometry_triangles":total,"actual_floor_support_rays":floor,"actual_body_clearance_rays":body,"actual_stair_tread_rays":steps,"rune_entry_near_floor_rays":rune_floor,"rune_entry_near_body_rays":rune_body,"sanctuary_entry_near_floor_rays":angel_floor,"sanctuary_entry_near_body_rays":angel_body,"academy_entry_near_floor_rays":academy_floor,"academy_entry_near_body_rays":academy_body,"one_near_group_max_visible_triangles":far["triangles_total"]+max(g["geometry_triangles"]+g.get("fx_triangles",0)-far["groups"][key]["triangles"] for key,g in groups.items())}
(root/"Terrain/runtime-near-bundle.json").write_text(json.dumps(report,indent=2)+"\n")
print("CAPITAL_NEAR",json.dumps(report),flush=True)
