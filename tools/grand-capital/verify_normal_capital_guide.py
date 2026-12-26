"""Normal (non-QA query) isolated touch browser: actual spawn button -> timed
original walking -> original dock button -> actual city. No production data.
Requires the tagged local editor build and the existing Playwright installation.
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];tag=os.environ['SKYPORT_QA_TAG']
assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',tag)
build=root/('MobilePreviewQA-'+tag)/'MioWeb';assert (build/'Build/MioWeb.data').stat().st_size>500000
out=root/'LocalPreviewQA'/('NormalCapitalGuide-'+tag);assert not out.exists();out.mkdir(parents=True)
srv=out/'server';srv.mkdir()
for f in (root/'server').iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
config_source=pathlib.Path(os.environ['SKYPORT_QA_TOWN_CONFIG']) if os.environ.get('SKYPORT_QA_TOWN_CONFIG') else root.parent/'站点'/'town.json'
assert config_source.is_file(),'explicit QA config missing'
shutil.copy2(config_source,srv/'town.json')
print('QA town config SHA256',__import__('hashlib').sha256((srv/'town.json').read_bytes()).hexdigest(),flush=True)
shutil.copytree(build,srv/'MioWeb')
f=srv/'mobile.mjs';s=f.read_text(encoding='utf8');orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert orig in s;f.write_text(s.replace(orig,'18783'),encoding='utf8')
with socket.socket() as sock:sock.bind(('127.0.0.1',18783))
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[]
try:
 revision=None
 for _ in range(100):
  try:
   with urllib.request.urlopen('http://127.0.0.1:18783/',timeout=2) as r:revision=r.headers['X-Skyport']
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.5)
 assert revision
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r'C:\Program Files\Google\Chrome\Application\chrome.exe',headless=True,args=['--use-angle=d3d11','--enable-webgl'])
  ctx=browser.new_context(viewport={'width':844,'height':390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on('console',lambda m:logs.append(m.text));page.on('pageerror',lambda e:errors.append(str(e)))
  response=page.goto('http://127.0.0.1:18783/',wait_until='domcontentloaded',timeout=60000);assert response.headers['x-skyport']==revision
  page.locator('#quickGuest').click(timeout=30000)
  page.wait_for_function('!!window.instance',timeout=240000);page.wait_for_timeout(5500)
  assert not any('SKYPORT_LOCAL_QA_READY' in x for x in logs),'Unexpected QA mode'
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
  assert not any('SKYPORT_LOCAL_QA_' in x for x in logs),'Normal run must not use QA methods'
  (out/'result.json').write_text(json.dumps({'passed':True,'revision':revision,'scenario':'normal guest, actual timed auto-navigation, touchscreen taps only','logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8')
  browser.close();print('NORMAL VERIFIED SPAWN TO CAPITAL',revision,flush=True)
except Exception as e:
 (out/'failure.json').write_text(json.dumps({'error':str(e),'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8');raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
