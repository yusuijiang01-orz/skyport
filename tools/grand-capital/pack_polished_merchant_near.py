"""Pack only polished merchant close detail from verified author bevel + AO.
Does not modify production or the rest of the city. Output is a separate
candidate folder, which can be inspected before copying to the stage project.
"""
import pathlib,sys,json,hashlib,gzip,struct,collections
root=pathlib.Path(__file__).resolve().parents[2]
src,out=map(pathlib.Path,sys.argv[1:3]);assert not out.exists();out.mkdir(parents=True)
current=root/'SkyportUnity/Assets/Resources/GrandCapitalFull';old=json.loads((current/'Manifest.json').read_text(encoding='utf8'));stats=json.loads((src/'mobile-stats.json').read_text(encoding='utf8'))
author=root/'Art/Town/GrandCapital/MerchantArcade/Royal_Merchant_Arcade.blend'
assert hashlib.sha256(author.read_bytes()).hexdigest()==stats['source_blend_sha256']
assert stats['mode']=='near' and stats['preserve_bevels'] and stats['triangle_count']>141405 and [stats['actual_ground_rays'],stats['actual_body_rays']]==[1311,3888]
assert stats['baked_vertex_ao']['occluded_vertices']>1000
near=[];hist=collections.Counter()
for i,(name,meta) in enumerate(sorted(stats['modules'].items())):
 raw=(src/name).read_bytes();assert hashlib.sha256(raw).hexdigest()==meta['sha256']
 sig,nv,ni=struct.unpack_from('<4sII',raw);assert sig==b'SKF1' and nv<65535 and ni%3==0 and ni//3<=48000
 data=bytearray(raw)
 for j in range(nv):
  k=12+28*j;x,y,z=struct.unpack_from('<3f',raw,k);struct.pack_into('<3f',data,k,x-59,y+8.02,z+14);hist[raw[k+27]]+=1
 assert len(data)==len(raw)==12+28*nv+4*ni
 file=f'Near_6_{i:04d}';blob=gzip.compress(bytes(data),compresslevel=4,mtime=0);(out/(file+'.bytes')).write_bytes(blob)
 near.append({'file':file,'role':'solid','group':'merchant','vertices':nv,'triangles':ni//3,'rawBytes':len(data),'packedBytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest()})
assert len(near)==stats['mesh_parts'] and sum(x['triangles'] for x in near)==stats['triangle_count']
assert sum(hist.values())==stats['baked_vertex_ao']['vertices'] and sum(n for a,n in hist.items() if a<250)==stats['baked_vertex_ao']['occluded_vertices']
g=next(x for x in old['nearGroups'] if x['index']==6 and x['name']=='merchant');g['parts']=near
old['merchantPolishedNear']={'triangles':stats['triangle_count'],'meshParts':len(near),'sourceSHA':stats['source_blend_sha256'],'ambientOcclusion':stats['baked_vertex_ao']}
(out/'Manifest.json').write_text(json.dumps(old,ensure_ascii=False,indent=2),encoding='utf8')
print('POLISHED_MERCHANT_NEAR_PACK_PASS',len(near),stats['triangle_count'],sum(hist.values()),'AO range',min(hist),max(hist))
