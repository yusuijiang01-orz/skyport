"""Two patches and a merged patch reconstruct byte-identical trees, isolated fixture only."""
import pathlib,tempfile
from webgl_patch import make,apply,merge,files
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
