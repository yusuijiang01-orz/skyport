"""Verify authored material data covers every vertex of the real mobile merchant.
No Blender runtime required; author SHA, native part hashes and RGB identity checked.
"""
import pathlib,json,hashlib,gzip,struct,collections
root=pathlib.Path(__file__).resolve().parents[2]
resources=root/'SkyportUnity/Assets/Resources/GrandCapitalFull'
m=json.loads((resources/'Manifest.json').read_text(encoding='utf8'))
p=json.loads((resources/'MerchantPalette.json').read_text(encoding='utf8'))
source=root/'Art/Town/GrandCapital/MerchantArcade/Royal_Merchant_Arcade.blend'
assert p['schema']==1 and p['sourceSHA']==hashlib.sha256(source.read_bytes()).hexdigest()
lookup={tuple(q['rgb']):q for q in p['entries']}
assert len(lookup)==len(p['entries']) and not p['ambiguous']
assert all(0<=q['roughness']<=1 and 0<=q['metallic']<=1 and 0<=q['noise']<=.6 and 0<=q['emission']<=8 for q in lookup.values())
parts=[q for q in m['parts'] if q['group']=='merchant']+next(g['parts'] for g in m['nearGroups'] if g['name']=='merchant')
used=collections.Counter();ao=collections.Counter()
for q in parts:
 blob=(resources/(q['file']+'.bytes')).read_bytes()
 assert hashlib.sha256(blob).hexdigest()==q['sha256']
 raw=gzip.decompress(blob);sig,nv,ni=struct.unpack_from('<4sII',raw)
 assert sig==b'SKF1' and nv==q['vertices'] and ni//3==q['triangles'] and len(raw)==12+28*nv+4*ni
 for i in range(nv):
  k=12+i*28+24;used[tuple(raw[k:k+3])]+=1
  if q["file"].startswith("Near_6_"):ao[raw[k+3]]+=1
assert all(c in lookup for c in used),(set(used)-set(lookup))
assert sum(used.values())>100000 and len(used)>30
print('MERCHANT MATERIAL PALETTE PASS',len(parts),'mesh parts',sum(used.values()),'vertices',len(used),'used material colors',len(lookup),'source entries; zero missing')

if "merchantPolishedNear" in m:
 proof=m['merchantPolishedNear'];author_report=json.loads((root/'Art/Town/GrandCapital/MerchantArcade/mobile-near-polished.json').read_text(encoding='utf8'))
 assert proof['sourceSHA']==p['sourceSHA']==author_report['source_blend_sha256'] and author_report['preserve_bevels']
 assert proof['meshParts']==author_report['mesh_parts']==len(next(g['parts'] for g in m['nearGroups'] if g['index']==6))
 assert proof['triangles']==author_report['triangle_count']==sum(q['triangles'] for q in parts if q['file'].startswith('Near_6_')) and proof['triangles']>141405
 assert [author_report['actual_ground_rays'],author_report['actual_body_rays']]==[1311,3888]
 a=proof['ambientOcclusion'];assert a==author_report['baked_vertex_ao'] and a['vertices']==sum(ao.values()) and a['occluded_vertices']==sum(n for x,n in ao.items() if x<250)>100000 and a['min_alpha']==min(ao) and a['max_alpha']==max(ao)
 assert abs(a['mean_alpha']-sum(x*n for x,n in ao.items())/sum(ao.values()))<1e-6
 print('POLISHED AUTHOR NEAR + BAKED AO PASS',proof['triangles'],'triangles,',a['occluded_vertices'],'actual occluded vertices')
