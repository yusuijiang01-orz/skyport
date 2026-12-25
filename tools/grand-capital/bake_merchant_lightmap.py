"""Bake the actual original authored merchant materials and studio lighting to UV.
The geometry is the exact verified polished native merchant, in author coordinates.
Outputs one Cycles combined atlas and per-corner UV16 sidecars, never replaces source.
blender -b <author.blend> -t 3 --python-exit-code 1 --python <script> -- <near-source> <output> [2048]
"""
import bpy,sys,pathlib,json,hashlib,struct,math,time,collections
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:];src,out=map(pathlib.Path,args[:2]);size=int(args[2]) if len(args)>2 else 2048
samples=int(args[3]) if len(args)>3 else 24
assert size in (2048,3072,4096) and 8<=samples<=256 and not out.exists();out.mkdir(parents=True)
source=pathlib.Path(bpy.data.filepath);original=bpy.context.scene;meta=json.loads((src/'mobile-stats.json').read_text())
assert meta['preserve_bevels'] and meta['source_blend_sha256']==hashlib.sha256(source.read_bytes()).hexdigest()
materials={}
for m in sorted(bpy.data.materials,key=lambda x:x.name):
 c=m.get('game_rgb')
 if c is not None and len(c)==3 and m.use_nodes and m.node_tree and any(n.type=='BSDF_PRINCIPLED' for n in m.node_tree.nodes):materials.setdefault(tuple(map(int,c)),m)
# Author positioning: Unity x,y,z -> Blender x,z,y. Reconstruct EXACT triangles
# in native order, weld identical positions for robust UV charting, retain every
# per-corner normal and material from the original native mesh.
verts=[];faces=[];normals=[];matkeys=[];lookup={};parts=[];degenerate=0
for name,record in sorted(meta['modules'].items()):
 raw=(src/name).read_bytes();assert hashlib.sha256(raw).hexdigest()==record['sha256'];sig,nv,ni=struct.unpack_from('<4sII',raw);assert sig==b'SKF1' and nv==record['vertices'] and ni//3==record['triangles']
 local=[];vnorm=[];rgb=[]
 for i in range(nv):
  x,y,z,nx,ny,nz,r,g,b,a=struct.unpack_from('<6f4B',raw,12+28*i);p=(x,z,y)
  if p not in lookup:lookup[p]=len(verts);verts.append(p)
  local.append(lookup[p]);vnorm.append((nx,nz,ny));rgb.append((r,g,b))
 ind=struct.unpack_from('<'+'I'*ni,raw,12+28*nv);face_ids=[]
 for j in range(0,ni,3):
  a,b,c=ind[j],ind[j+2],ind[j+1];assert rgb[a]==rgb[b]==rgb[c] and rgb[a] in materials
  tri=(local[a],local[b],local[c]);
  if len(set(tri))<3:
   face_ids.append(-1);degenerate+=1;continue
  va,vb,vc=(Vector(verts[k]) for k in tri)
  if (vb-va).cross(vc-va).length_squared<=1e-22:
   face_ids.append(-1);degenerate+=1;continue
  face_ids.append(len(faces));faces.append(tri);normals.extend((vnorm[a],vnorm[b],vnorm[c]));matkeys.append(rgb[a])
 parts.append((name,face_ids,ni//3,record['sha256']))
assert len(faces)+degenerate==meta['triangle_count'] and degenerate<.005*meta['triangle_count']
scene=bpy.data.scenes.new('Skyport merchant exact lightmap bake');bpy.context.window.scene=scene
scene.world=original.world;scene.render.engine='CYCLES';scene.view_settings.view_transform=original.view_settings.view_transform;scene.view_settings.look=original.view_settings.look;scene.view_settings.exposure=original.view_settings.exposure;scene.view_settings.gamma=original.view_settings.gamma
for ob in original.objects:
 if ob.type=='LIGHT':
  light=ob.copy();light.data=ob.data.copy();scene.collection.objects.link(light);light.matrix_world=ob.matrix_world.copy()
assert sum(x.type=='LIGHT' for x in scene.objects)==4
mesh=bpy.data.meshes.new('Exact native beveled triangles');mesh.from_pydata(verts,[],faces);mesh.update();assert len(mesh.polygons)==len(faces) and len(mesh.loops)==len(normals)
obj=bpy.data.objects.new('Merchant real author geometry for bake',mesh);scene.collection.objects.link(obj)
keys=sorted(set(matkeys));indices={k:i for i,k in enumerate(keys)}
for key in keys:mesh.materials.append(materials[key].copy())
for p,key in zip(mesh.polygons,matkeys):p.material_index=indices[key];p.use_smooth=True
mesh.normals_split_custom_set(normals)
print('BAKE EXACT MESH',len(verts),'welded vertices',len(faces),'triangles',len(keys),'author materials',flush=True)
obj.select_set(True);bpy.context.view_layer.objects.active=obj
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0008,area_weight=.1,correct_aspect=True,scale_to_bounds=True);bpy.ops.object.mode_set(mode='OBJECT')
uv=mesh.uv_layers.active;assert uv is not None
uv_records=[]
for name,face_ids,count,sha in parts:
 data=bytearray()
 for fi in face_ids:
  if fi<0:data+=bytes(12);continue
  poly=mesh.polygons[fi];loops=poly.loop_indices;assert len(loops)==3
  for j in (loops[0],loops[2],loops[1]):
   u,v=uv.data[j].uv;assert -.0001<=u<=1.0001 and -.0001<=v<=1.0001
   data+=struct.pack('<HH',max(0,min(65535,round(u*65535))),max(0,min(65535,round(v*65535))))
 assert len(data)==count*12
 fname=name.replace('.bytes','.uv16');(out/fname).write_bytes(data);uv_records.append({'mesh':name,'uv':fname,'meshSHA':sha,'uvSHA':hashlib.sha256(data).hexdigest(),'triangles':count,'uvBytes':len(data)})
print('BAKE UV PASS',len(uv_records),'parts',flush=True)
image=bpy.data.images.new('Merchant combined original lighting',width=size,height=size,alpha=True,float_buffer=True)
for m in mesh.materials:
 n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=image;m.node_tree.nodes.active=n
scene.cycles.samples=samples;scene.cycles.use_denoising=False;scene.cycles.max_bounces=6;scene.cycles.diffuse_bounces=4;scene.cycles.glossy_bounces=2
prefs=bpy.context.preferences.addons['cycles'].preferences
try:
 prefs.compute_device_type='OPTIX';prefs.refresh_devices()
 gpu=[d for d in prefs.devices if d.type=='OPTIX' and 'NVIDIA' in d.name.upper()]
 if gpu:
  for d in prefs.devices:d.use=d in gpu
  scene.cycles.device='GPU'
 else:scene.cycles.device='CPU'
except Exception as e:print('GPU setup failed',e,flush=True);scene.cycles.device='CPU'
scene.render.threads_mode='FIXED';scene.render.threads=3
scene.render.bake.margin=4;scene.render.bake.use_clear=True;scene.render.bake.use_selected_to_active=False
print('BAKE START',scene.cycles.device,size,'samples',scene.cycles.samples,flush=True)
t=time.monotonic();bpy.ops.object.bake(type='COMBINED');print('BAKE COMPLETE seconds',round(time.monotonic()-t,1),flush=True)
# Extend only formerly empty chart texels after Cycles bake, never alter any
# originally baked color. This prevents black atlas gutters from polluting
# seam filtering and mip levels. Use actual alpha coverage, not arbitrary paint.
import numpy as np
pixels=np.empty(size*size*4,dtype=np.float32);image.pixels.foreach_get(pixels);rgba=pixels.reshape(size,size,4)
covered=rgba[:,:,3]>.5;mode='actual bake alpha'
if covered.all() or not covered.any():
 covered=np.max(rgba[:,:,:3],axis=2)>1e-7;mode='exact zero-color clear background'
original_covered=covered.copy();before=int(covered.sum());assert before>size*size*.10
for step in range(12):
 remaining=~covered;updated=np.zeros_like(covered)
 for dy,dx in ((1,0),(-1,0),(0,1),(0,-1)):
  if dy==1:dst=(slice(1,None),slice(None));srcp=(slice(None,-1),slice(None))
  elif dy==-1:dst=(slice(None,-1),slice(None));srcp=(slice(1,None),slice(None))
  elif dx==1:dst=(slice(None),slice(1,None));srcp=(slice(None),slice(None,-1))
  else:dst=(slice(None),slice(None,-1));srcp=(slice(None),slice(1,None))
  fill=remaining[dst]&covered[srcp]&~updated[dst]
  dest=rgba[dst];source_pixels=rgba[srcp];dest[fill,:3]=source_pixels[fill,:3];dest[fill,3]=1;updated[dst]|=fill
 if not updated.any():break
 covered|=updated
assert not np.any(original_covered&~covered)
rgba[:,:,3]=1
image.pixels.foreach_set(pixels);image.update()
padding={'sourceMask':mode,'paddingSteps':12,'originalBakedTexels':before,'paddedTexels':int(covered.sum())-before}
print('BAKE EDGE PADDING',padding,flush=True)
scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGB';scene.render.image_settings.color_depth='8'
texture=out/'MerchantBakedLighting.png';image.save_render(str(texture),scene=scene);assert texture.is_file() and texture.stat().st_size>1024
report={'schema':1,'authorSHA':meta['source_blend_sha256'],'exactTriangles':len(faces)+degenerate,'nonRasterizingDegenerateTriangles':degenerate,'weldedVertices':len(verts),'sourceMaterialCount':len(keys),'texture':texture.name,'textureSHA':hashlib.sha256(texture.read_bytes()).hexdigest(),'textureBytes':texture.stat().st_size,'resolution':size,'samples':scene.cycles.samples,'device':scene.cycles.device,'bakeType':'Cycles combined from original author world and 4 lights, AgX display transform','padding':padding,'parts':uv_records}
(out/'BakeManifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
print('MERCHANT_REAL_AUTHOR_BAKE_PASS',json.dumps({k:v for k,v in report.items() if k!='parts'}),flush=True)
