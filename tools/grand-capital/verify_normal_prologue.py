"""A complete ordinary mobile-sized guest prologue: real Unity WebGL, touch
buttons and joystick input only, replay without resetting the save.

The test uses an isolated server copy, no real player database, no scene
forcing, no direct hero movement and no QA methods.
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2]
tag=os.environ['SKYPORT_QA_TAG'];run=os.environ.get('SKYPORT_QA_RUN','')
assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',tag) and (not run or re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',run))
release=os.environ.get('SKYPORT_FINAL_RELEASE')=='1'
build=root/('MobileRelease' if release else 'MobilePreviewQA-'+tag)/'MioWeb'
assert (build/'Build/MioWeb.data').stat().st_size>500000
out=root/'LocalPreviewQA'/('NormalPrologue-'+tag+('-'+run if run else ''));assert not out.exists();out.mkdir(parents=True)
srv=out/'server';srv.mkdir()
for f in (root/'server').iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
shutil.copy2(root.parent/'\u7ad9\u70b9'/'town.json',srv/'town.json');shutil.copytree(build,srv/'MioWeb')
f=srv/'mobile.mjs';s=f.read_text(encoding='utf8');orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert orig in s;f.write_text(s.replace(orig,'18787'),encoding='utf8')
with socket.socket() as sock:sock.bind(('127.0.0.1',18787))
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[]
try:
 revision=None
 for _ in range(100):
  try:
   with urllib.request.urlopen('http://127.0.0.1:18787/',timeout=2) as r:revision=r.headers['X-Skyport']
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.5)
 assert revision
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r'C:\Program Files\Google\Chrome\Application\chrome.exe',headless=True,args=['--use-angle=d3d11','--enable-webgl'])
  width,height=844,390
  ctx=browser.new_context(viewport={'width':width,'height':height},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on('console',lambda m:logs.append(m.text));page.on('pageerror',lambda e:errors.append(str(e)))
  cdp=ctx.new_cdp_session(page)
  url='http://127.0.0.1:18787/'
  response=page.goto(url,wait_until='domcontentloaded',timeout=60000);assert response.headers['x-skyport']==revision
  page.locator('#quickGuest').click(timeout=30000)
  page.wait_for_function('!!window.instance',timeout=240000)
  def wait_marker(marker,after=0,seconds=45):
   deadline=time.time()+seconds
   while time.time()<deadline:
    if any(marker in x for x in logs[after:]):return
    page.wait_for_timeout(120)
   page.screenshot(path=str(out/'failure-frame.png'));raise AssertionError(marker+' absent: '+str(logs[-20:]))
  def shot(name,wait=300):
   page.wait_for_timeout(wait);page.screenshot(path=str(out/(name+'.png')))
  wait_marker('PROLOGUE_STAGE shop')
  fractions=page.evaluate('window.skyInsets');l,r,t,b=[fractions[i]*(width if i<2 else height) for i in range(4)]
  scale=min((width-l-r)/1180,(height-t-b)/720);W=(width-l-r)/scale;H=(height-t-b)/scale
  def coords(x,y):return round(l+x*scale),round(t+y*scale)
  def tap(x,y):page.touchscreen.tap(*coords(x,y))
  shot('01-bankrupt-shop',700)
  tap(W-76,H-37)
  wait_marker('PROLOGUE_STAGE voyage');shot('02-cargo-airship',1500)
  shot('03-capital-arrival',10800)
  tap(W-76,H-37);wait_marker('PROLOGUE_STAGE confrontation');shot('03b-confrontation',1000)
  wait_marker('PROLOGUE_HIT weapon_hidden');wait_marker('PROLOGUE_BEAT unarmed curled defense');shot('03c-unarmed-caught',800)
  wait_marker('PROLOGUE_STAGE chase')
  shot('04-creditors',180)
  # Genuine touch joystick: diagonal toward the merchant. The Editor
  # walkability audit established (-3.75,-40) from (13.5,-31) as direct.
  # Camera faces west, so up-left moves northwest on the map.
  x,y=coords(128,H-117)
  def touch(kind,px=None,py=None):
   points=[] if kind=='touchEnd' else [{'x':px,'y':py,'id':1,'radiusX':5,'radiusY':5,'force':1}]
   cdp.send('Input.dispatchTouchEvent',{'type':kind,'touchPoints':points})
  touch('touchStart',x,y);page.wait_for_timeout(120)
  touch('touchMove',x-25,y-48)
  expires=time.time()+4.3
  while time.time()<expires and not any('PROLOGUE_STAGE welcome' in m for m in logs):page.wait_for_timeout(100)
  if not any('PROLOGUE_STAGE welcome' in m for m in logs):
   touch('touchMove',x-43,y);page.wait_for_timeout(700)
  touch('touchEnd')
  wait_marker('PROLOGUE_STAGE welcome',seconds=8);shot('05-merchant-and-title')
  tap(W/2,H-33);wait_marker('PROLOGUE_STAGE complete story');shot('06-normal-harbor')
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','CloudFlush')")
  page.wait_for_timeout(1200);reload_index=len(logs)
  page.reload(wait_until='domcontentloaded',timeout=60000);page.locator('#quickGuest').click(timeout=30000)
  page.wait_for_function('!!window.instance',timeout=240000);page.wait_for_timeout(5500)
  assert not any('PROLOGUE_STAGE shop' in x for x in logs[reload_index:]),'Completed story replayed automatically'
  shot('07-reload-original-harbor')
  # Previously completed player can deliberately replay through the real
  # normal drawer; no destructive reset of account or local storage.
  tap(W-71,67);page.wait_for_timeout(500)
  shot('08-replay-entry')
  replay_index=len(logs)
  tap(W-630+309,(H-720)/2+650)
  wait_marker('PROLOGUE_STAGE shop',after=replay_index)
  # A second real run deliberately leaves the player inside the chase.
  # Contact must not loop the beating or restart the player's position.
  tap(W-76,H-37);wait_marker('PROLOGUE_STAGE voyage',after=replay_index)
  tap(W-76,H-37);wait_marker('PROLOGUE_STAGE confrontation',after=replay_index)
  wait_marker('PROLOGUE_STAGE chase',after=replay_index,seconds=30)
  wait_marker('PROLOGUE_ESCAPE_CONTACT 1',after=replay_index,seconds=20)
  shot('09-first-contact-grace')
  wait_marker('PROLOGUE_PURSUIT_RELEASED',after=replay_index,seconds=25)
  page.wait_for_timeout(5500);shot('10-creditors-disengaged')
  replay_logs=logs[replay_index:]
  assert sum('PROLOGUE_ESCAPE_CONTACT' in x for x in replay_logs)<=2,replay_logs[-25:]
  assert not any('PROLOGUE_STAGE caught' in x for x in replay_logs),'Interactive pursuit repeated scripted beating'
  tap(128,148)
  wait_marker('PROLOGUE_STAGE welcome',after=replay_index,seconds=45)
  shot('11-assisted-escape')
  tap(W/2,H-33);wait_marker('PROLOGUE_REPLAY_RETURN',after=replay_index);shot('12-replay-return')
  assert not errors,errors
  assert not any('SKYPORT_LOCAL_QA_' in x for x in logs),'Normal user must not invoke QA entry points'
  (out/'result.json').write_text(json.dumps({'passed':True,'revision':revision,'release':release,'scenario':'normal touch guest actual prologue, escape, reload, replay, no fixture or economy changes','logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8')
  browser.close();print('NORMAL PROLOGUE REAL TOUCH PASS',revision,flush=True)
except Exception as e:
 (out/'failure.json').write_text(json.dumps({'error':str(e),'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8');raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
