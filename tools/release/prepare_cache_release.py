"""Check exact tested static cache candidate against the current production assets."""
import hashlib,json,pathlib,re,sys
root=pathlib.Path(__file__).resolve().parents[2];site=root.parent/'\u7ad9\u70b9';tag=sys.argv[1];assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',tag)
qa=json.loads((root/'LocalPreviewQA'/('AssetCache-'+tag)/'result.json').read_text(encoding='utf8'));assert qa['passed'] and qa['normalGuest'] and not any(x['transferred'] for x in qa['guestWarm'])
for n,h in qa['sourceHashes'].items():assert n in ('mobile.mjs','mobile.html') and hashlib.sha256((root/'server'/n).read_bytes()).hexdigest()==h
assert set(qa['sourceHashes'])=={'mobile.mjs','mobile.html'}
base=hashlib.sha256();candidate=hashlib.sha256();pre={};raw={}
for ext in ('loader.js','framework.js','data','wasm'):
 p=site/'MioWeb'/'Build'/('MioWeb.'+ext);b=p.read_bytes();raw[p.name]=hashlib.sha256(b).hexdigest()
 if ext=='framework.js':
  call='if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()';replacement='var fn=getWasmTableEntry(callbackfunc);if(WebAssembly.promising){if(e.cancelable)e.preventDefault();WebAssembly.promising(fn)(eventTypeId,touchEvent,userData)}else '+call
  b=b.decode('utf8').replace(call,replacement,1).encode('utf8')
 assert hashlib.sha256(b).hexdigest()==qa['artifactHashes'][ext]
 base.update(b);candidate.update(b)
for n in ['listings.js','harbor.png','title-backdrop.jpg','Noto-LICENSE.txt','mobile.html','town.json',*[p.name for p in sorted(site.glob('*.mjs'))]]:
 b=(site/n).read_bytes();base.update(b)
 if n in qa['sourceHashes']:
  pre[n]=hashlib.sha256(b).hexdigest();candidate.update((root/'server'/n).read_bytes())
 else:candidate.update(b)
print(json.dumps({'expectedPrior':base.hexdigest()[:12],'expectedNew':candidate.hexdigest()[:12],'oldSources':pre,'newSources':qa['sourceHashes'],'rawAssets':raw,'servedHashes':qa['artifactHashes']}))
