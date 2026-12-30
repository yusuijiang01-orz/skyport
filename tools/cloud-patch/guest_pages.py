import gzip,hashlib,json,re,shutil,sys
from pathlib import Path

patch,source,out=map(Path,sys.argv[1:4])
manifest=json.loads((patch/'manifest.json').read_text())
expected='023ace1b149d57088b721d8141e30a27e5b35356'
assert manifest['schema']==1 and manifest['version']==expected
files=manifest['files']
assert set(files)=={'MioWeb.loader.js','MioWeb.framework.js','MioWeb.data','MioWeb.wasm'}
out.mkdir(parents=True,exist_ok=True)
hashes={}
for name,f in files.items():
 assert re.fullmatch(r'[0-9a-f]{64}',f['hash'])
 path=out/'Build'/f['hash']/name
 path.parent.mkdir(parents=True,exist_ok=True)
 sha=hashlib.sha256();size=0
 with path.open('wb') as dest:
  for chunk in f['chunks']:
   assert re.fullmatch(r'[0-9a-f]{64}',chunk['hash'])
   packed=(patch/('b-'+chunk['hash']+'.gz')).read_bytes()
   assert len(packed)==chunk['download']
   b=gzip.decompress(packed)
   assert len(b)==chunk['bytes'] and hashlib.sha256(b).hexdigest()==chunk['hash']
   sha.update(b);size+=len(b);dest.write(b)
 assert sha.hexdigest()==f['hash'] and size==f['bytes']
 hashes[name.removeprefix('MioWeb.')]=f['hash']
# Opt-in, versioned patch transport. The default guest entry remains the ordinary build.
chunk_dir=out/'patch'/expected
chunk_dir.mkdir(parents=True,exist_ok=True)
for name in {c['hash'] for f in files.values() for c in f['chunks']}:
 shutil.copy2(patch/('b-'+name+'.gz'),chunk_dir/('b-'+name))
shutil.copy2(patch/'manifest.json',chunk_dir/'manifest.json')
shutil.copy2(Path(__file__).with_name('patch-sw.js'),out/'patch-sw.js')
for name in ['harbor.png','title-backdrop.jpg','Noto-LICENSE.txt','listings.js','town.json']:
 shutil.copy2(source/name,out/name)
audio_dir=source/'audio'
tracks={'folio','quay','market','moon','duel','surf','wood','cave','dusk','town','snowlight'}
(out/'audio').mkdir(exist_ok=True)
for track in sorted(tracks):
 name=track+'.mp3'
 assert (audio_dir/name).stat().st_size>0
 shutil.copy2(audio_dir/name,out/'audio'/name)
html=(source/'mobile.html').read_text(encoding='utf8')
def replace(a,b):
 global html
 assert a in html, a
 html=html.replace(a,b)
replace('__ASSET_HASHES__',json.dumps(hashes))
replace('__REV__',expected[:12])
replace('const asset=ext=>\'/Build/MioWeb.\'+ext+\'?h=\'+assetHashes[ext]', f"let patchMode=new URLSearchParams(location.search).get('patch')!=='0'&&!!(navigator.serviceWorker&&window.isSecureContext&&window.DecompressionStream&&window.crypto?.subtle&&window.caches);\nconst asset=ext=>new URL(patchMode?'./patch/{expected}/file/MioWeb.'+ext:'./Build/'+assetHashes[ext]+'/MioWeb.'+ext,location.href).href")
start=html.index('const assetCache=url=>')
end=html.index('\n',start)
html=html[:start]+"let fastDiskCache=false;const assetCache=url=>(!window.skyportLowMemory&&(!patchMode||fastDiskCache))&&Object.keys(assetHashes).some(ext=>new URL(url,location.href).href===asset(ext))?'immutable':'no-store'"+html[end:]
replace("fetch('/town.json'","fetch('./town.json'")
replace('url(/','url(./')
replace('href="/','href="./')
replace('src="/','src="./')
replace("el('accountEntry').onclick=()=>show('login')","el('accountEntry').hidden=true")
replace('游客进度保存在本机','游客试玩 · 进度保存在本机')
replace("el('leave').textContent=online?'保存并退出登录':'返回登录'","el('leave').textContent=online?'保存并退出登录':'返回主菜单'")
# This explicitly offline edition never sends or accepts account credentials.
start=html.index('async function api(path,body={})')
end=html.index('\nconst notes=',start)
html=html[:start]+"async function api(){throw Error('游客预览版暂未开放云账号')}"+html[end:]
start=html.index("api('me').then(")
end=html.index('\n',start)
html=html[:start]+html[end:]
html=html.replace('</html>','<style>#accountEntry{display:none!important}</style></html>') if '</html>' in html else html+'<style>#accountEntry{display:none!important}</style>'
replace(' document.head.append(s)', ''' if(patchMode){
  try{
   const ready=(async()=>{await navigator.serviceWorker.register('./patch-sw.js');await navigator.serviceWorker.ready;if(!navigator.serviceWorker.controller)await new Promise(resolve=>navigator.serviceWorker.addEventListener('controllerchange',resolve,{once:true}));if(!navigator.serviceWorker.controller)throw Error('patch controller missing')})();
   await Promise.race([ready,new Promise((_,reject)=>setTimeout(()=>reject(Error('patch worker timeout')),12000))]);
  }catch(e){patchMode=false;s.src=asset('loader.js');console.warn('Patch unavailable, using full build');}
 }
 // Keep the verified compressed chunks for incremental updates. Reuse the
 // assembled Unity data too when there is enough origin storage headroom.
 if(patchMode&&!window.skyportLowMemory&&new URLSearchParams(location.search).get('fastcache')!=='0'&&navigator.storage?.estimate){
  try{const q=await navigator.storage.estimate();fastDiskCache=Number.isFinite(q.quota)&&Number.isFinite(q.usage)&&q.quota-q.usage>=512*1024*1024;}catch(_){}
 }
 window.skyportFastCache=fastDiskCache;
 window.skyportPatchMode=patchMode;
 document.head.append(s)''')
# A genuine fetch/decode failure uses the existing full-build URL on a fresh navigation.
replace("const fail=e=>{","const fail=e=>{if(patchMode){const u=new URL(location.href);u.searchParams.set('patch','0');try{if(!window.skyportLowMemory)sessionStorage.setItem('skyportGuestFallback','1');else sessionStorage.removeItem('skyportGuestFallback')}catch(_){}location.replace(u.href);return;}")

replace("\nshow('welcome')\n", "\nshow('welcome')\ntry{if(!window.skyportLowMemory&&new URLSearchParams(location.search).get('patch')==='0'&&sessionStorage.getItem('skyportGuestFallback')==='1'){sessionStorage.removeItem('skyportGuestFallback');setTimeout(startGuest,0)}}catch(_){}\n")
replace("productVersion:'0.6'","productVersion:'0.6-'+assetHashes.data.slice(0,12)")
(out/'index.html').write_text(html,encoding='utf8')
(out/'.nojekyll').write_text('')
(out/'version.json').write_text(json.dumps({'source':expected,'mode':'guest-local-only','assets':hashes,'patch_preview':True}))
print('Verified and packaged static Unity guest preview',expected)
