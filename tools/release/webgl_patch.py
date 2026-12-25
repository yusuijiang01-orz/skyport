"""Verified, file-level static WebGL release patches.
No access to player data and never edits the live directory. The caller must
apply into a fresh staging directory and verify before an authorized swap.
"""
import argparse,hashlib,io,json,pathlib,re,shutil,struct,tempfile,zipfile,zlib

# Content-defined anchors let unchanged ranges survive insertions/reordering.
# A bounded max chunk size guarantees progress even on unstructured data.
_ANCHOR=re.compile(rb"\x00[\x81-\x84]\x00")
_MIN_DELTA=256*1024
def chunks(data):
 p=0
 while p<len(data):
  end=min(len(data),p+65536);m=_ANCHOR.search(data,p+2048,end);q=m.end() if m else end
  yield p,q;p=q
def delta_bytes(old,new):
 index={hashlib.sha256(old[p:q]).digest(): (p,q-p) for p,q in chunks(old)}
 out=io.BytesIO();out.write(b"SPD2");literal=bytearray()
 def flush():
  if literal:
   out.write(b"L"+struct.pack("<Q",len(literal)));out.write(literal);literal.clear()
 for p,q in chunks(new):
  match=index.get(hashlib.sha256(new[p:q]).digest())
  if match and match[1]==q-p and old[match[0]:match[0]+match[1]]==new[p:q]:
   flush();out.write(b"C"+struct.pack("<QQ",*match))
  else:literal.extend(new[p:q])
 flush();return out.getvalue()
def restore_delta(old,delta,target_size):
 src=io.BytesIO(delta);result=io.BytesIO()
 if src.read(4)!=b"SPD2":raise ValueError("invalid delta marker")
 def exact(n):
  b=src.read(n)
  if len(b)!=n:raise ValueError("truncated delta")
  return b
 while tag:=src.read(1):
  if tag==b"C":
   pos,length=struct.unpack("<QQ",exact(16))
   if not length or pos+length>len(old) or result.tell()+length>target_size:raise ValueError("delta copy range")
   result.write(old[pos:pos+length])
  elif tag==b"L":
   length,=struct.unpack("<Q",exact(8))
   if not length or result.tell()+length>target_size:raise ValueError("delta literal range")
   result.write(exact(length))
  else:raise ValueError("invalid delta opcode")
 if result.tell()!=target_size:raise ValueError("delta target length mismatch")
 return result.getvalue()

def files(root):
 root=pathlib.Path(root).resolve();assert root.is_dir()
 result={}
 for p in sorted(root.rglob('*')):
  if p.is_symlink():raise ValueError("symlink in static release tree")
  if p.is_file():
   rel=p.relative_to(root).as_posix()
   result[rel]={'sha256':sha(p),'bytes':p.stat().st_size}
 assert result and all('Build/MioWeb.'+x in result for x in ('loader.js','framework.js','data','wasm'))
 return result
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for block in iter(lambda:f.read(1024*1024),b''):h.update(block)
 return h.hexdigest()
def safe(root,rel):
 if not isinstance(rel,str) or rel.startswith('/') or '\\' in rel or ':' in rel or '..' in pathlib.PurePosixPath(rel).parts or rel!=pathlib.PurePosixPath(rel).as_posix():raise ValueError('unsafe path')
 target=(root/pathlib.PurePosixPath(rel)).resolve()
 if root.resolve() not in target.parents:raise ValueError('path outside staging')
 return target
def make(base,target,base_rev,target_rev,archive):
 assert re.fullmatch('[0-9a-f]{12}',base_rev) and re.fullmatch('[0-9a-f]{12}',target_rev)
 base=pathlib.Path(base).resolve();target=pathlib.Path(target).resolve();archive=pathlib.Path(archive).resolve()
 assert not archive.exists() and base!=target and base not in archive.parents and target not in archive.parents
 old,new=files(base),files(target);changed=sorted(k for k in new if old.get(k)!=new[k]);removed=sorted(set(old)-set(new))
 manifest={'format':'skyport-static-patch-v2','baseRevision':base_rev,'targetRevision':target_rev,'base':old,'target':new,'changed':changed,'removed':removed,'changedBytes':sum(new[k]['bytes'] for k in changed),'fullBytes':sum(v['bytes'] for v in new.values())}
 archive.parent.mkdir(exist_ok=True,parents=True)
 with zipfile.ZipFile(archive,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=4) as z:
  encodings={}
  for k in changed:
   old_path=safe(base,k);new_path=safe(target,k)
   if k in old and old[k]['bytes']>=_MIN_DELTA and new[k]['bytes']>=_MIN_DELTA:
    new_bytes=new_path.read_bytes();delta=delta_bytes(old_path.read_bytes(),new_bytes)
    # Use raw file payload if compressed delta does not materially beat it.
    if len(zlib.compress(delta,4))+32768 < len(zlib.compress(new_bytes,4))*0.95:
     encodings[k]='delta';z.writestr('payload/'+k,delta);continue
   encodings[k]='full';z.write(new_path,'payload/'+k)
  manifest['encodings']=encodings
  z.writestr('manifest.json',json.dumps(manifest,ensure_ascii=False,indent=2))
 return manifest
def manifest(archive):
 with zipfile.ZipFile(archive) as z:
  names=z.namelist();assert len(names)==len(set(names)) and 'manifest.json' in names
  m=json.loads(z.read('manifest.json'));assert m['format'] in ('skyport-static-patch-v1','skyport-static-patch-v2')
  if m['format']=='skyport-static-patch-v1':m['encodings']={k:'full' for k in m['changed']}
  assert set(m['encodings'])==set(m['changed']) and all(v in ('full','delta') for v in m['encodings'].values())
  assert all(v!='delta' or k in m['base'] for k,v in m['encodings'].items())
  assert re.fullmatch('[0-9a-f]{12}',m['baseRevision']) and re.fullmatch('[0-9a-f]{12}',m['targetRevision'])
  assert sorted(m['changed'])==sorted(k for k in m['target'] if m['base'].get(k)!=m['target'][k])
  assert sorted(m['removed'])==sorted(set(m['base'])-set(m['target']))
  assert set(names)=={'manifest.json'}|{'payload/'+k for k in m['changed']}
  return m
def apply(base,archive,dest):
 base=pathlib.Path(base).resolve();dest=pathlib.Path(dest).resolve()
 assert not dest.exists() and base not in dest.parents and dest not in base.parents
 m=manifest(archive);assert files(base)==m['base'],'base tree does not match patch'
 # Validate EVERY manifest path, before creating or removing anything.
 for k in set(m['base'])|set(m['target']):safe(dest,k)
 shutil.copytree(base,dest)
 with zipfile.ZipFile(archive) as z:
  for k in m['removed']:
   p=safe(dest,k);assert p.is_file() and not p.is_symlink();p.unlink()
  for k in m['changed']:
   p=safe(dest,k);p.parent.mkdir(parents=True,exist_ok=True)
   if m['encodings'][k]=='delta':p.write_bytes(restore_delta(safe(base,k).read_bytes(),z.read('payload/'+k),m['target'][k]['bytes']))
   else:
    with z.open('payload/'+k) as src,p.open('wb') as out:shutil.copyfileobj(src,out)
   assert sha(p)==m['target'][k]['sha256'] and p.stat().st_size==m['target'][k]['bytes']
 assert files(dest)==m['target'],'assembled patch differs from exact target tree'
 return m
def merge(base,patches,archive):
 base=pathlib.Path(base).resolve();archive=pathlib.Path(archive).resolve();assert patches and not archive.exists()
 archive.parent.mkdir(parents=True,exist_ok=True)
 # Temporary directory is created exclusively for reconstruction, beneath the
 # requested archive parent. Original base and patch files remain unchanged.
 with tempfile.TemporaryDirectory(prefix='skyport-patch-merge-',dir=archive.parent) as tmp:
  temp=pathlib.Path(tmp).resolve();assert archive.parent in temp.parents
  prior=base;first=previous=None
  for i,p in enumerate(patches):
   m=manifest(p)
   if first is None:first=m['baseRevision']
   else:assert m['baseRevision']==previous,'broken patch revision chain'
   nxt=temp/f'stage-{i}';apply(prior,p,nxt);prior=nxt;previous=m['targetRevision']
  return make(base,prior,first,previous,archive)
if __name__=='__main__':
 ap=argparse.ArgumentParser();sub=ap.add_subparsers(dest='cmd',required=True)
 c=sub.add_parser('create');c.add_argument('base');c.add_argument('target');c.add_argument('base_rev');c.add_argument('target_rev');c.add_argument('archive')
 a=sub.add_parser('apply');a.add_argument('base');a.add_argument('archive');a.add_argument('dest')
 m=sub.add_parser('merge');m.add_argument('base');m.add_argument('archive');m.add_argument('patches',nargs='+')
 args=ap.parse_args()
 if args.cmd=='create':r=make(args.base,args.target,args.base_rev,args.target_rev,args.archive)
 elif args.cmd=='apply':r=apply(args.base,args.archive,args.dest)
 else:r=merge(args.base,args.patches,args.archive)
 print(json.dumps({k:r[k] for k in ('baseRevision','targetRevision','changed','removed','changedBytes','fullBytes','encodings')},ensure_ascii=False))
