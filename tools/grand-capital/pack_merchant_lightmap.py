"""Convert exact Cycles bake UV sidecars to bounded runtime mesh remap records.
The existing native SKF1 geometry stays byte-for-byte unchanged; atlas UV
seams duplicate vertices only, and every new indexed corner maps to the exact
old indexed vertex. MBK1 stores uint16 source index + UV16 and uint16 indices.
"""
import pathlib,sys,json,hashlib,gzip,struct,shutil
root=pathlib.Path(__file__).resolve().parents[2]
source,bake,out=map(pathlib.Path,sys.argv[1:4]);assert not out.exists();out.mkdir(parents=True)
resources=root/'SkyportUnity/Assets/Resources/GrandCapitalFull';city=json.loads((resources/'Manifest.json').read_text());near=next(g['parts'] for g in city['nearGroups'] if g['index']==6)
manifest=json.loads((bake/'BakeManifest.json').read_text());atlas=bake/manifest['texture'];assert hashlib.sha256(atlas.read_bytes()).hexdigest()==manifest['textureSHA'];shutil.copy2(atlas,out/'Lighting.png')
assert manifest['exactTriangles']==sum(q['triangles'] for q in near) and len(manifest['parts'])==len(near)
parts=[];total=0
for i,(r,q) in enumerate(zip(manifest['parts'],near)):
 src=(source/r['mesh']).read_bytes();assert hashlib.sha256(src).hexdigest()==r['meshSHA'];_,nv,ni=struct.unpack_from('<4sII',src);assert nv==q['vertices'] and ni//3==q['triangles']
 native=(resources/(q['file']+'.bytes')).read_bytes();assert hashlib.sha256(native).hexdigest()==q['sha256'];placed=gzip.decompress(native)
 assert src[:12]==placed[:12] and src[12+nv*28:]==placed[12+nv*28:]
 for j in range(nv):
  k=12+28*j;x,y,z=struct.unpack_from('<3f',src,k);a,b,c=struct.unpack_from('<3f',placed,k)
  assert max(abs(a-x+59),abs(b-y-8.02),abs(c-z-14))<.00005 and src[k+12:k+28]==placed[k+12:k+28]
 uvs=(bake/r['uv']).read_bytes();assert hashlib.sha256(uvs).hexdigest()==r['uvSHA'] and len(uvs)==ni*4
 original=struct.unpack_from('<'+'I'*ni,src,12+nv*28);lut={};rows=[];indices=[]
 for j,(u,v) in zip(original,struct.iter_unpack('<HH',uvs)):
  key=(j,u,v)
  if key not in lut:lut[key]=len(rows);rows.append(key)
  indices.append(lut[key])
 assert len(rows)<65535 and all(rows[k][0]==j for k,j in zip(indices,original))
 data=bytearray(struct.pack('<4sII',b'MBK1',len(rows),ni))
 for key in rows:data+=struct.pack('<HHH',*key)
 data+=struct.pack('<'+'H'*ni,*indices)
 blob=gzip.compress(data,compresslevel=4,mtime=0);file=f'Part_{i:04d}';(out/(file+'.bytes')).write_bytes(blob)
 parts.append({'baseFile':q['file'],'baseSHA':q['sha256'],'file':file,'vertices':len(rows),'indices':ni,'rawBytes':len(data),'packedBytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest()});total+=len(rows)
report={'schema':1,'sourceSHA':manifest['authorSHA'],'textureSHA':manifest['textureSHA'],'textureBytes':manifest['textureBytes'],'resolution':manifest['resolution'],'triangles':manifest['exactTriangles'],'vertices':total,'samples':manifest['samples'],'device':manifest['device'],'bakeType':manifest['bakeType'],'degenerateTriangles':manifest['nonRasterizingDegenerateTriangles'],'parts':parts}
if 'padding' in manifest:report['padding']=manifest['padding']
(out/'Manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
print('BAKED_MERCHANT_RUNTIME_PACK_PASS',len(parts),'parts',total,'UV-split vertices',report['triangles'],'triangles;',sum(x['packedBytes'] for x in parts),'compressed UV remap bytes')
