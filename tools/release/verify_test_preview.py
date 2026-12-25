"""Verify the new public game-only preview against an isolated real static server.
No real player data is copied or contacted. The existing game assets must remain byte-identical.
"""
import argparse,hashlib,json,os,pathlib,re,shutil,socket,subprocess,sys,time,urllib.request,urllib.error
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];site=root.parent/'\u7ad9\u70b9';sys.path.insert(0,str(root/'tools'/'playtest'));from publish_test_preview import publish_latest
p=argparse.ArgumentParser();p.add_argument('--tag',required=True);p.add_argument('--expected-prior',required=True);args=p.parse_args();assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',args.tag) and re.fullmatch(r'[a-f0-9]{12}',args.expected_prior)
out=root/'LocalPreviewQA'/('TestPreview-'+args.tag);assert not out.exists();out.mkdir(parents=True);srv=out/'server';srv.mkdir();public=srv/'test-preview';public.mkdir();(public/'public-enabled.json').write_text('{"game_frames_only":true,"version":1}')
# Copy only known non-player configuration and static assets.
for f in site.iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
shutil.copytree(site/'MioWeb',srv/'MioWeb');manifest=publish_latest(public)
old_hash=hashlib.sha256();new_hash=hashlib.sha256();raw_assets={};served_hashes={}
for ext in ('loader.js','framework.js','data','wasm'):
 f='MioWeb.'+ext;b=(site/'MioWeb'/'Build'/f).read_bytes();raw_assets[f]=hashlib.sha256(b).hexdigest()
 if ext=='framework.js':
  call='if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()';replacement='var fn=getWasmTableEntry(callbackfunc);if(WebAssembly.promising){if(e.cancelable)e.preventDefault();WebAssembly.promising(fn)(eventTypeId,touchEvent,userData)}else '+call;b=b.decode('utf8').replace(call,replacement).encode('utf8')
 old_hash.update(b);new_hash.update(b);served_hashes[ext]=hashlib.sha256(b).hexdigest()
for n in ['listings.js','harbor.png','title-backdrop.jpg','Noto-LICENSE.txt','mobile.html','town.json']:
 b=(site/n).read_bytes();old_hash.update(b);new_hash.update(b)
old_files={f.name:f.read_bytes() for f in site.glob('*.mjs')};assert 'test-preview.mjs' not in old_files
new_files=old_files.copy();changed=['mobile.mjs','test-preview.mjs'];new_sources={}
for n in changed:
 b=(root/'server'/n).read_bytes();new_files[n]=b;new_sources[n]=hashlib.sha256(b).hexdigest();(srv/n).write_bytes(b)
for n in sorted(old_files):old_hash.update(old_files[n])
for n in sorted(new_files):new_hash.update(new_files[n])
assert old_hash.hexdigest()[:12]==args.expected_prior
old_sources={'mobile.mjs':hashlib.sha256(old_files['mobile.mjs']).hexdigest()};expected=new_hash.hexdigest()[:12]
with socket.socket() as sock:sock.bind(('127.0.0.1',0));port=sock.getsockname()[1]
file=srv/'mobile.mjs';s=file.read_text(encoding='utf8');orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779";assert orig in s;file.write_text(s.replace(orig,str(port)),encoding='utf8')
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
base=f'http://127.0.0.1:{port}'
def fetch(path,method='GET'):return urllib.request.urlopen(urllib.request.Request(base+path,method=method),timeout=10)
try:
 for _ in range(100):
  try:
   with fetch('/test') as r:assert r.status==200 and 'no-store' in r.headers['Cache-Control'];break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read());
   time.sleep(.25)
 else:raise AssertionError('server not ready')
 with fetch('/test/latest.json') as r:assert r.headers['X-Robots-Tag']=='noindex, nofollow';d=json.load(r)
 assert d['run']==manifest['run'] and len(d['frames'])==len(manifest['frames']) and set(d)=={'run','completed_at','frames'}
 for frame in d['frames']:
  with fetch(frame['url']) as r:assert r.headers['Content-Type']=='image/png' and r.read()==(public/d['run']/(frame['scene']+'.png')).read_bytes()
  with fetch(frame['url'],'HEAD') as r:assert r.status==200 and r.read()==b''
 for route in ('/test/desktop.html','/test/desktop-live.png','/test/editor.log','/test/frame/'+d['run']+'/desktop-live.png','/test/frame/'+d['run']+'/../latest.json','/test/frame/%2e%2e/desktop-live.png','/test/public-enabled.json','/test/frame/'+d['run']+'/result.txt'):
  try:fetch(route);raise AssertionError('private/unknown file accessible: '+route)
  except urllib.error.HTTPError as e:assert e.code==404,(route,e.code)
 for ext,digest in served_hashes.items():
  with fetch('/Build/MioWeb.'+ext+'?h='+digest,'HEAD') as r:assert r.status==200 and r.headers['X-Skyport-Content']==digest and 'immutable' in r.headers['Cache-Control']
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r'C:\Program Files\Google\Chrome\Application\chrome.exe',headless=True)
  page=browser.new_page(viewport={'width':390,'height':844},device_scale_factor=1,is_mobile=True,has_touch=True);errors=[];page.on('pageerror',lambda e:errors.append(str(e)));page.goto(base+'/test',wait_until='networkidle');page.wait_for_function("document.querySelectorAll('figure img').length>0 && document.querySelector('figure img').naturalWidth===1280",timeout=15000)
  assert page.locator('figure img').count()==len(d['frames']) and not errors;page.screenshot(path=str(out/'phone-preview.png'));browser.close()
 result={'passed':True,'expectedPrior':args.expected_prior,'expectedNew':expected,'oldSources':old_sources,'newSources':new_sources,'rawAssets':raw_assets,'servedHashes':served_hashes,'game_only_manifest':d,'verified_denials':8,'mobile_viewport':True}
 (out/'result.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('TEST_PREVIEW_QA_PASS',expected,d['run'],len(d['frames']),flush=True)
finally:
 proc.terminate();proc.wait(timeout=10)
