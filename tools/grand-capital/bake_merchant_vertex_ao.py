"""Bake deterministic short-range ambient occlusion into existing SKF1 alpha.
Uses actual complete merchant near geometry (including original author bevels),
not hand-painted or image-derived shadows. Preserve all other packed bytes.
Run: blender -b -t 3 --python bake_merchant_vertex_ao.py -- <sourceDir> <outputDir>
"""
import sys,pathlib,json,hashlib,math,struct,collections,time
from mathutils import Vector
from mathutils.bvhtree import BVHTree
args=sys.argv[sys.argv.index('--')+1:];src,out=(pathlib.Path(x) for x in args)
assert not out.exists();out.mkdir(parents=True)
report=json.loads((src/'mobile-stats.json').read_text());assert report['mode']=='near' and report['preserve_bevels']
vertices=[];faces=[];files=[]
for name,meta in sorted(report['modules'].items()):
 data=(src/name).read_bytes();assert hashlib.sha256(data).hexdigest()==meta['sha256'];sig,nv,ni=struct.unpack_from('<4sII',data);assert sig==b'SKF1' and nv==meta['vertices'] and ni//3==meta['triangles']
 base=len(vertices);vertices.extend(Vector(struct.unpack_from('<3f',data,12+i*28)) for i in range(nv))
 ind=struct.unpack_from('<'+'I'*ni,data,12+nv*28);faces.extend((base+ind[i],base+ind[i+1],base+ind[i+2]) for i in range(0,ni,3));files.append((name,data,nv))
assert len(faces)==report['triangle_count'];bvh=BVHTree.FromPolygons(vertices,faces,all_triangles=True)
# A stable 9-ray hemisphere, weighted by hit distance. For corner normals,
# exclude self intersections with a normal offset, and never modify topology.
ring=[(math.cos(i*math.tau/8),math.sin(i*math.tau/8)) for i in range(8)]
cache={};hist=collections.Counter();start=time.monotonic();newstats={}
for name,original,nv in files:
 data=bytearray(original)
 for i in range(nv):
  j=12+i*28;vals=struct.unpack_from('<6f',original,j);key=tuple(round(x,5) for x in vals)
  ao=cache.get(key)
  if ao is None:
   p=Vector(vals[:3]);n=Vector(vals[3:]).normalized();base=p+n*.028
   t=n.cross(Vector((0,1,0)) if abs(n.y)<.85 else Vector((1,0,0))).normalized();u=n.cross(t).normalized()
   occlusion=0.;R=.85
   for d in [n]+[(n*.60+t*(a*.8)+u*(b*.8)).normalized() for a,b in ring]:
    _,_,_,dist=bvh.ray_cast(base,d,R)
    if dist is not None and dist>.002:occlusion+=max(0,1-dist/R)
   ao=round(255*(1-.62*occlusion/9));ao=max(96,min(255,ao));cache[key]=ao
  data[j+27]=ao;hist[ao]+=1
 # Byte-level proof that no position, normal, RGB or index has changed.
 check=bytearray(data)
 for i in range(nv):j=12+i*28+27;check[j]=original[j]
 assert bytes(check)==original
 (out/name).write_bytes(data);meta=dict(report['modules'][name]);meta['source_before_ao_sha256']=meta['sha256'];meta['sha256']=hashlib.sha256(data).hexdigest();newstats[name]=meta
 print('AO',name,nv,round(time.monotonic()-start,1),flush=True)
report['modules']=newstats;report['baked_vertex_ao']={'ray_count':9,'ray_distance_m':.85,'normal_offset_m':.028,'unique_position_normal_samples':len(cache),'vertices':sum(hist.values()),'occluded_vertices':sum(n for a,n in hist.items() if a<250),'min_alpha':min(hist),'max_alpha':max(hist),'mean_alpha':sum(a*n for a,n in hist.items())/sum(hist.values()),'algorithm':'actual packed mesh BVH short-range hemisphere rays; alpha only'}
assert report['baked_vertex_ao']['occluded_vertices']>1000 and max(hist)==255
(out/'mobile-stats.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
print('MERCHANT_BAKED_AO_PASS',json.dumps(report['baked_vertex_ao']),flush=True)
