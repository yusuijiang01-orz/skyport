import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket,hashlib,argparse
from playwright.sync_api import sync_playwright
args=argparse.ArgumentParser();args.add_argument('--tag',required=True);args.add_argument('--source-commit',required=True);args.add_argument('--include-mobile-html',action='store_true');args=args.parse_args()
assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',args.tag) and re.fullmatch(r'[0-9a-f]{40}',args.source_commit)
root=pathlib.Path(__file__).resolve().parents[2]
build=root/'MobileRelease'/'MioWeb'
site=root.parent/'\u7ad9\u70b9'
out=root/'LocalPreviewQA'/('ProductionSmoke-'+args.tag)
assert not out.exists()
out.mkdir(parents=True);srv=out/'server';srv.mkdir()
for f in site.iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
shutil.copytree(build,srv/'MioWeb')
html_plan=None
if args.include_mobile_html:
 candidate=root/'server'/'mobile.html';live=site/'mobile.html'
 html_plan={'old':hashlib.sha256(live.read_bytes()).hexdigest(),'new':hashlib.sha256(candidate.read_bytes()).hexdigest()}
 assert html_plan['old']!=html_plan['new']
 shutil.copy2(candidate,srv/'mobile.html')
# Calculate exact production revision as mobile.mjs will do, before modifying test port.
h=hashlib.sha256();served_hashes={}
for ext in ('loader.js','framework.js','data','wasm'):
 p=build/'Build'/('MioWeb.'+ext);b=p.read_bytes();assert len(b)>20000
 if ext=='framework.js':
  call='if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()'
  replacement='var fn=getWasmTableEntry(callbackfunc);if(WebAssembly.promising){if(e.cancelable)e.preventDefault();WebAssembly.promising(fn)(eventTypeId,touchEvent,userData)}else '+call
  b=b.decode('utf8').replace(call,replacement,1).encode('utf8')
 h.update(b);served_hashes[ext]=hashlib.sha256(b).hexdigest()
for f in ['listings.js','harbor.png','title-backdrop.jpg','Noto-LICENSE.txt','mobile.html','town.json',*[p.name for p in sorted(site.glob('*.mjs'))]]:h.update((srv/f).read_bytes())
expected=h.hexdigest()[:12]
f=srv/'mobile.mjs';s=f.read_text(encoding='utf8');orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert orig in s;f.write_text(s.replace(orig,'18783'),encoding='utf8')
with socket.socket() as sock:sock.bind(('127.0.0.1',18783))
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[]
try:
 rev=None
 for _ in range(100):
  try:
   with urllib.request.urlopen('http://127.0.0.1:18783/',timeout=2) as r:rev=r.headers['X-Skyport']
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.5)
 assert rev
 for ext in ('loader.js','framework.js','data','wasm'):
  req=urllib.request.Request('http://127.0.0.1:18783/Build/MioWeb.'+ext+'?v='+rev,method='HEAD')
  with urllib.request.urlopen(req,timeout=10) as resp:assert resp.status==200 and resp.headers['X-Skyport']==rev
  req=urllib.request.Request('http://127.0.0.1:18783/Build/MioWeb.'+ext+'?h='+served_hashes[ext],method='HEAD')
  with urllib.request.urlopen(req,timeout=10) as resp:assert resp.status==200 and resp.headers['X-Skyport-Content']==served_hashes[ext] and 'immutable' in resp.headers['Cache-Control']
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r'C:\Program Files\Google\Chrome\Application\chrome.exe',headless=True,args=['--use-angle=d3d11','--enable-webgl'])
  ctx=browser.new_context(viewport={'width':844,'height':390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on('console',lambda m:logs.append(m.text));page.on('pageerror',lambda e:errors.append(str(e)))
  response=page.goto('http://127.0.0.1:18783/',wait_until='domcontentloaded',timeout=60000);assert response.headers['x-skyport']==rev
  page.locator('#quickGuest').click(timeout=30000)
  page.wait_for_function('!!window.instance',timeout=240000);page.wait_for_timeout(5500)
  assert not any('SKYPORT_LOCAL_QA_READY' in x for x in logs)
  assert any('PROLOGUE_STAGE shop' in x for x in logs),logs[-20:]
  width,height=844,390;fractions=page.evaluate('window.skyInsets');l,r,t,b=[fractions[i]*(width if i<2 else height) for i in range(4)]
  scale=min((width-l-r)/1180,(height-t-b)/720)
  page.touchscreen.tap(round(width-r-61*scale),round(t+32*scale));page.wait_for_timeout(800)
  assert any('PROLOGUE_STAGE complete skip' in x for x in logs),logs[-20:]
  page.screenshot(path=str(out/'normal-spawn.png'))
  # Skipping the new-player story lands directly at the original dock.
  page.screenshot(path=str(out/'normal-dock-after-walk.png'))
  page.touchscreen.tap(422,187)
  deadline=time.time()+30
  while time.time()<deadline and not any('CAPITAL_FULL_AUTHOR_READY' in x for x in logs):page.wait_for_timeout(250)
  assert any('CAPITAL_FULL_AUTHOR_READY 8 landmarks' in x for x in logs),logs[-25:]
  page.wait_for_timeout(1500);page.screenshot(path=str(out/'normal-capital-arrival.png'))
  assert not errors,errors
  assert not any('SKYPORT_LOCAL_QA_' in x for x in logs)
  browser.close()
 (out/'result.json').write_text(json.dumps({'passed':True,'sourceCommit':args.source_commit,'isolatedRevision':rev,'expectedProductionRevision':expected,'scenario':'actual no-QA release guest, timed automatic navigation, normal touchscreen only','servedHashes':served_hashes,'mobileHtml':html_plan,'artifacts':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (build/'Build').iterdir() if p.is_file()},'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8')
 print('PRODUCTION_RELEASE_REAL_ROUTE_PASS',expected,rev,flush=True)
except Exception as e:
 (out/'failure.json').write_text(json.dumps({'error':str(e),'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8');raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
