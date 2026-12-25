"""Real previous/current production artifacts on one isolated origin, Chrome HTTP cache.
No real accounts/database, no live writes. Also loads a normal WebGL guest.
"""
import argparse,hashlib,json,pathlib,re,shutil,socket,subprocess,time,urllib.request,urllib.error
from playwright.sync_api import sync_playwright
ap=argparse.ArgumentParser();ap.add_argument('--tag',required=True);args=ap.parse_args();assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',args.tag)
root=pathlib.Path(__file__).resolve().parents[2];site=root.parent/'\u7ad9\u70b9';backup=root.parent/'\u53d1\u5e03\u5907\u4efd'/'gale-patch-20261225-1533'/'MioWeb.previous';target=site/'MioWeb'
out=root/'LocalPreviewQA'/('AssetCache-'+args.tag);out.mkdir(exist_ok=False);srv=out/'server';srv.mkdir()
for p in site.iterdir():
 if p.is_file() and p.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(p,srv/p.name)
for n in ('mobile.mjs','mobile.html'):shutil.copy2(root/'server'/n,srv/n)
with socket.socket() as probe:
 probe.bind(('127.0.0.1',0));port=probe.getsockname()[1]
origin=f'http://127.0.0.1:{port}'
f=srv/'mobile.mjs';src=f.read_text(encoding='utf8');needle="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779";assert needle in src;f.write_text(src.replace(needle,str(port)),encoding='utf8')
exts=('loader.js','framework.js','data','wasm');proc=None

def start():
 global proc
 proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
 for _ in range(100):
  try:
   with urllib.request.urlopen(origin+'/',timeout=2) as r:
    html=r.read().decode();return r.headers['X-Skyport'],json.loads(re.search(r'const assetHashes=(\{[^\n]+\})',html).group(1))
  except (OSError,ValueError):
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.25)
 raise RuntimeError('server not ready')
def stop():
 global proc
 if proc is not None and proc.poll() is None:proc.terminate();proc.wait(timeout=10)
 proc=None

def headers(hashes,rev):
 for ext,digest in hashes.items():
  url=origin+'/Build/MioWeb.'+ext+'?h='+digest
  with urllib.request.urlopen(urllib.request.Request(url,method='HEAD'),timeout=15) as r:
   assert r.headers['X-Skyport']==rev and r.headers['X-Skyport-Content']==digest and 'immutable' in r.headers['Cache-Control']
  with urllib.request.urlopen(url,timeout=30) as r:assert hashlib.sha256(r.read()).hexdigest()==digest
  try:urllib.request.urlopen(urllib.request.Request(url[:-1]+('0' if digest[-1]!='0' else '1'),method='HEAD'),timeout=10);raise AssertionError('wrong content hash returned')
  except urllib.error.HTTPError as e:assert e.code==404 and e.headers['Cache-Control']=='no-store'

def fetch(page,hashes):
 return page.evaluate('''async hashes=>{performance.clearResourceTimings();const out=[];for(const [ext,h] of Object.entries(hashes)){const path='/Build/MioWeb.'+ext+'?h='+h,r=await fetch(path);const b=await r.arrayBuffer();if(!r.ok)throw Error(path);const entries=performance.getEntriesByName(location.origin+path);const a=entries[entries.length-1];out.push({ext,bytes:b.byteLength,transferred:a.transferSize,decoded:a.decodedBodySize})}return out}''',hashes)
try:
 shutil.copytree(backup,srv/'MioWeb');rev1,h1=start();headers(h1,rev1)
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r'C:\Program Files\Google\Chrome\Application\chrome.exe',headless=True,args=['--use-angle=d3d11','--enable-webgl'])
  ctx=browser.new_context(viewport={'width':844,'height':390},device_scale_factor=1,has_touch=True,is_mobile=True);page=ctx.new_page();page.goto(origin+'/',wait_until='domcontentloaded')
  cold=fetch(page,h1);warm=fetch(page,h1);print('COLD',cold,flush=True);print('WARM',warm,flush=True);assert all(r['transferred']>0 for r in cold) and all(r['transferred']==0 for r in warm if r['ext']!='data'),'small resource cache not reused';raw_data_cached=next(r['transferred'] for r in warm if r['ext']=='data')==0
  stop();(srv/'MioWeb').rename(srv/'MioWeb.previous');shutil.copytree(target,srv/'MioWeb');rev2,h2=start();headers(h2,rev2)
  assert rev1!=rev2;reused=[e for e in exts if h1[e]==h2[e]];changed=[e for e in exts if h1[e]!=h2[e]];assert reused and changed
  page.goto(origin+'/',wait_until='domcontentloaded');next_load=fetch(page,h2);print('ACROSS RELEASE',next_load,flush=True)
  assert all((r['transferred']==0)==(r['ext'] in reused) for r in next_load),'per-content reuse failed'
  logs=[];errors=[];page.on('console',lambda m:logs.append(m.text));page.on('pageerror',lambda e:errors.append(str(e)))
  def normal_guest():
   page.evaluate('performance.clearResourceTimings()')
   page.locator('#quickGuest').click(timeout=30000);page.wait_for_function('!!window.instance',timeout=240000);page.wait_for_timeout(1500);assert not errors,errors
   return page.evaluate("performance.getEntriesByType('resource').filter(x=>x.name.includes('/Build/MioWeb.')).map(x=>({url:x.name,transferred:x.transferSize,decoded:x.decodedBodySize}))")
  guest_cold=normal_guest();print('GUEST COLD',guest_cold,flush=True);page.screenshot(path=str(out/'normal-game.png'))
  page.reload(wait_until='domcontentloaded');guest_warm=normal_guest();print('GUEST WARM',guest_warm,flush=True)
  assert not any('SKYPORT_LOCAL_QA_READY' in x for x in logs);print('CACHE LOGS',[x for x in logs if 'cache' in x.lower()],flush=True)
  assert any('/Build/MioWeb.data' in r['url'] and r['transferred']>0 for r in guest_cold),'missing actual cold data request'
  assert not any('/Build/MioWeb.data' in r['url'] and r['transferred']>0 for r in guest_warm),'real game data re-downloaded despite immutable cache'
  browser.close()
 result={'passed':True,'previous':rev1,'current':rev2,'reused':reused,'changed':changed,'cold':cold,'warm':warm,'across':next_load,'normalGuest':True,'rawDataCached':raw_data_cached,'guestCold':guest_cold,'guestWarm':guest_warm,'sourceHashes':{n:hashlib.sha256((root/'server'/n).read_bytes()).hexdigest() for n in ('mobile.mjs','mobile.html')},'artifactHashes':h2}
 (out/'result.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('PER_ASSET_CACHE_PASS',json.dumps(result),flush=True)
finally:stop()
