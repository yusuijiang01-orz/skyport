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
used=collections.Counter()
for q in parts:
 blob=(resources/(q['file']+'.bytes')).read_bytes()
 assert hashlib.sha256(blob).hexdigest()==q['sha256']
 raw=gzip.decompress(blob);sig,nv,ni=struct.unpack_from('<4sII',raw)
 assert sig==b'SKF1' and nv==q['vertices'] and ni//3==q['triangles'] and len(raw)==12+28*nv+4*ni
 for i in range(nv):used[tuple(raw[12+i*28+24:12+i*28+27])]+=1
assert all(c in lookup for c in used),(set(used)-set(lookup))
assert sum(used.values())>100000 and len(used)>30
print('MERCHANT MATERIAL PALETTE PASS',len(parts),'mesh parts',sum(used.values()),'vertices',len(used),'used material colors',len(lookup),'source entries; zero missing')
