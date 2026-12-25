"""Verify source author, baked PNG, and exact original indexed native mesh corners.
Portable CI: stdlib only. This checks data integrity, not visual quality or GPU.
"""
import pathlib,json,hashlib,gzip,struct
root=pathlib.Path(__file__).resolve().parents[2];resources=root/'SkyportUnity/Assets/Resources/GrandCapitalFull';bake=resources/'MerchantBake'
city=json.loads((resources/'Manifest.json').read_text(encoding='utf8'));m=json.loads((bake/'Manifest.json').read_text(encoding='utf8'));near=next(g['parts'] for g in city['nearGroups'] if g['index']==6)
author=root/'Art/Town/GrandCapital/MerchantArcade/Royal_Merchant_Arcade.blend';assert m['schema']==1 and m['sourceSHA']==hashlib.sha256(author.read_bytes()).hexdigest()
png=(bake/'Lighting.png').read_bytes();assert len(png)==m['textureBytes'] and hashlib.sha256(png).hexdigest()==m['textureSHA'] and png[:8]==b'\x89PNG\r\n\x1a\n'
assert png[12:16]==b'IHDR' and struct.unpack_from('>II',png,16)==(m['resolution'],m['resolution']) and m['resolution'] in (2048,4096)
assert len(near)==len(m['parts']) and m['triangles']==sum(q['triangles'] for q in near)
tri=0;verts=0
for q,x in zip(near,m['parts']):
 assert x['baseFile']==q['file'] and x['baseSHA']==q['sha256']
 real=(resources/(q['file']+'.bytes')).read_bytes();assert hashlib.sha256(real).hexdigest()==q['sha256'];raw=gzip.decompress(real);sig,nv,ni=struct.unpack_from('<4sII',raw);assert sig==b'SKF1' and ni==x['indices']
 old=struct.unpack_from('<'+'I'*ni,raw,12+28*nv)
 blob=(bake/(x['file']+'.bytes')).read_bytes();assert len(blob)==x['packedBytes'] and hashlib.sha256(blob).hexdigest()==x['sha256'];d=gzip.decompress(blob);sig,newn,idx=struct.unpack_from('<4sII',d)
 assert sig==b'MBK1' and newn==x['vertices'] and 0<newn<65535 and idx==ni and len(d)==x['rawBytes']==12+6*newn+2*ni
 row=[struct.unpack_from('<HHH',d,12+6*j)[0] for j in range(newn)];assert max(row)<nv
 ind=struct.unpack_from('<'+'H'*ni,d,12+6*newn);assert max(ind)<newn and all(row[k]==j for k,j in zip(ind,old))
 tri+=ni//3;verts+=newn
assert tri==m['triangles'] and verts==m['vertices'];print('MERCHANT EXACT AUTHOR CYCLES BAKE PASS',m['resolution'],'px',len(near),'parts',tri,'triangles',verts,'UV-split vertices, all indexed corners unchanged')
