"""Two patches and a merged patch reconstruct byte-identical trees, isolated fixture only."""
import pathlib,tempfile
from webgl_patch import make,apply,merge,files,delta_bytes,restore_delta,manifest
import hashlib,json,random,struct,zipfile
root=pathlib.Path(__file__).resolve().parents[2]
testdir=root/'LocalPreviewQA';testdir.mkdir(exist_ok=True)
with tempfile.TemporaryDirectory(prefix='patch-unit-',dir=testdir) as tmp:
 d=pathlib.Path(tmp).resolve();assert testdir.resolve() in d.parents
 def tree(name,data,wasm,extra=True):
  p=d/name;(p/'Build').mkdir(parents=True)
  for ext,b in [('loader.js',b'loader'),('framework.js',b'framework'),('data',data),('wasm',wasm)]: (p/'Build'/('MioWeb.'+ext)).write_bytes(b)
  if extra:(p/'old.txt').write_text('legacy')
  return p
 a=tree('base',b'original',b'code-a');b=tree('second',b'resource-update',b'code-a',False);c=tree('third',b'resource-update',b'code-b',False);(c/'notes.txt').write_text('updated')
 p=d/'p1.zip';q=d/'p2.zip';m=d/'merged.zip'
 x=make(a,b,'111111111111','222222222222',p);assert x['changed']==['Build/MioWeb.data'] and x['removed']==['old.txt']
 y=make(b,c,'222222222222','333333333333',q);assert y['changed']==['Build/MioWeb.wasm','notes.txt']
 apply(a,p,d/'unpacked');assert files(d/'unpacked')==files(b)
 try:apply(a,q,d/'wrong');raise AssertionError('wrong base accepted')
 except AssertionError as e:assert 'base tree' in str(e)
 z=merge(a,[p,q],m);assert z['targetRevision']=='333333333333' and z['changed']==['Build/MioWeb.data','Build/MioWeb.wasm','notes.txt']
 apply(a,m,d/'combined');assert files(d/'combined')==files(c)
 assert not (d/'wrong').exists()
print('PASS static patch create, verified apply, removal, wrong-base rejection and merged patch byte equality')

# Shifted and reordered blocks, random bytes and tiny literal changes.
random.seed(991)
a=random.randbytes(1024*1024); b=b'new-header'+a[:300000]+b'edited '+a[300011:]+a[:4096]
d=delta_bytes(a,b);assert restore_delta(a,d,len(b))==b
for invalid in (b'BAD!',b'SPD2C'+struct.pack('<QQ',len(a)-1,2),b'SPD2L'+struct.pack('<Q',10)+b'bad',d[:-1]):
 try:restore_delta(a,invalid,len(b));raise AssertionError('corrupt accepted')
 except ValueError:pass
with tempfile.TemporaryDirectory(prefix='patch-delta-',dir=testdir) as tmp:
 d=pathlib.Path(tmp);a0=tree('old',a,b'code');b0=tree('new',b,b'code');p=d/'v2.zip'
 x=make(a0,b0,'111111111111','222222222222',p);assert x['encodings']['Build/MioWeb.data']=='delta'
 apply(a0,p,d/'output');assert files(d/'output')==files(b0)
 # V1 hand-built from a verified small full-file patch.
 c0=tree('third',b,b'changed');q=d/'v2-small.zip';y=make(b0,c0,'222222222222','333333333333',q)
 v1=d/'v1.zip';old_manifest=dict(y);old_manifest['format']='skyport-static-patch-v1';old_manifest.pop('encodings')
 with zipfile.ZipFile(q) as src,zipfile.ZipFile(v1,'w') as dest:
  for name in src.namelist():
   dest.writestr(name,json.dumps(old_manifest) if name=='manifest.json' else src.read(name))
 assert manifest(v1)['encodings']=={'Build/MioWeb.wasm':'full'}
 m=d/'merged.zip';merge(a0,[p,v1],m);apply(a0,m,d/'merged-output');assert files(d/'merged-output')==files(c0)
print('PASS shifted binary ranges, truncated/out-of-range rejection, v2 delta, v1 compatibility and mixed chain merge')
