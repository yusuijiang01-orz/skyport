"""Actual ordinary guest touch-only economy -> equipment -> mine entry.
No QA gameplay commands, no starting money injection, isolated private server copy.
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];tag=os.environ['SKYPORT_QA_TAG'];run=os.environ.get('SKYPORT_QA_RUN','')
assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',tag) and (not run or re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',run))
build=root/('MobilePreviewQA-'+tag)/'MioWeb';assert (build/'Build/MioWeb.data').stat().st_size>500000
out=root/'LocalPreviewQA'/('NormalGrowthLoop-'+tag+('-'+run if run else ''));assert not out.exists();out.mkdir(parents=True)
srv=out/'server';srv.mkdir()
for f in (root/'server').iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
shutil.copy2(root.parent/'站点'/'town.json',srv/'town.json');shutil.copytree(build,srv/'MioWeb')
config=json.loads((srv/'town.json').read_text(encoding='utf8-sig'));start=config['startCash'];pay=config['deliveryPay']
assert start<20 and start+pay<20<=start+2*pay,"actual town configuration no longer has a two-delivery first upgrade"
f=srv/'mobile.mjs';s=f.read_text(encoding='utf8');orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert orig in s;f.write_text(s.replace(orig,'18784'),encoding='utf8')
with socket.socket() as sock:sock.bind(('127.0.0.1',18784))
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[]
try:
 revision=None
 for _ in range(100):
  try:
   with urllib.request.urlopen('http://127.0.0.1:18784/',timeout=2) as r:revision=r.headers['X-Skyport']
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
  response=page.goto('http://127.0.0.1:18784/',wait_until='domcontentloaded',timeout=60000);assert response.headers['x-skyport']==revision
  page.locator('#quickGuest').click(timeout=30000)
  page.wait_for_function('!!window.instance',timeout=240000);page.wait_for_timeout(5500)
  assert not any('SKYPORT_LOCAL_QA_READY' in x for x in logs),'Unexpected QA mode'
  fractions=page.evaluate('window.skyInsets');l,r,t,b=[fractions[i]*(width if i<2 else height) for i in range(4)]
  scale=min((width-l-r)/1180,(height-t-b)/720);W=(width-l-r)/scale;H=(height-t-b)/scale
  def tap(x,y):page.touchscreen.tap(round(l+x*scale),round(t+y*scale))
  def action():tap(W/2,H-180)
  def shot(name):page.wait_for_timeout(700);page.screenshot(path=str(out/(name+'.png')))
  def expect(step,cash,jobs,parcel,weapon=0,tide=0,after=0):
   marker=f"PROGRESSION_QA {step} cash={cash:.2f} jobs={jobs} parcel={parcel} weapon={weapon} tide={tide}"
   deadline=time.time()+60
   while time.time()<deadline:
    if any(marker in x for x in logs[after:]):print(marker,flush=True);return
    page.wait_for_timeout(250)
   page.screenshot(path=str(out/'failure-frame.png'))
   raise AssertionError(marker+' not observed; '+str(logs[-20:]))
  assert any('PROLOGUE_STAGE shop' in x for x in logs),logs[-20:]
  tap(W-61,32);page.wait_for_timeout(800)
  assert any('PROLOGUE_STAGE complete skip' in x for x in logs),logs[-20:]
  shot('01-new-guest')
  tap(88,305);expect('arrive-dock',start,0,False);shot('02-dock')
  action();expect('parcel-accepted',start,0,True);expect('arrive-bread',start,0,True);shot('03-bread')
  action();expect('parcel-delivered',start+pay,1,False);shot('04-first-pay')
  tap(88,305);expect('arrive-dock',start+pay,1,False)
  action();expect('parcel-accepted',start+pay,1,True);expect('arrive-bread',start+pay,1,True)
  action();expect('parcel-delivered',start+2*pay,2,False);shot('05-two-wages')
  tap(88,305);expect('arrive-gear',start+2*pay,2,False)
  action();expect('open-gear',start+2*pay,2,False);shot('06-gear-before')
  tap(W/2,H/2-85);expect('weapon-upgraded',start+2*pay-20,2,False,1);shot('07-gear-after')
  # Second upgrade cannot be bought with the remaining earnings; prove from
  # markers at actual arrival/entry, not from a synthetic save.
  tap(W/2,H/2-85);page.wait_for_timeout(350)
  tap(W/2,H/2+167);expect('arrive-mine',start+2*pay-20,2,False,1)
  action();expect('open-mine',start+2*pay-20,2,False,1)
  tap(W/2,H/2-85);page.wait_for_timeout(500)
  tap(W/2-172,H/2-142);expect('mine-entered',start+2*pay-20,2,False,1);shot('08-equipped-mine-entry')
  # A true normal-query mobile touch of the second ability after the
  # earned first sword. No scene-selection or gameplay QA commands.
  tap(W-260,H-365);expect('gale-cast',start+2*pay-20,2,False,1);shot('08b-earned-wind-step')

  # Reload the same guest during the instance. A safe exterior mine checkpoint,
  # rather than the starter house or a live fight, must resume. Opening the
  # actual nearby mine panel again proves the restored equipment/economy.
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','CloudFlush')")
  page.wait_for_timeout(1200);reload_index=len(logs)
  page.reload(wait_until='domcontentloaded',timeout=60000)
  page.locator('#quickGuest').click(timeout=30000)
  page.wait_for_function('!!window.instance',timeout=240000);page.wait_for_timeout(5500)
  assert any('SKYPORT_CHECKPOINT_RESTORED harbor -5.750 3.250' in x for x in logs[reload_index:]),logs[-20:]
  shot('09-reloaded-mine-entrance')
  tap(W/2,H-205);expect('open-mine',start+2*pay-20,2,False,1,after=reload_index);shot('10-reloaded-persistent-rank')
  assert not errors,errors
  assert not any('SKYPORT_LOCAL_QA_' in x for x in logs),'Normal guest must not use QA methods'
  assert len([x for x in logs if 'PROGRESSION_QA weapon-upgraded' in x])==1
  (out/'result.json').write_text(json.dumps({'passed':True,'revision':revision,'scenario':'normal guest, actual timed collision-checked navigation, touchscreen taps only, no QA state changes','starting_cash':start,'two_wages':2*pay,'sword_cost':20,'remaining_cash':start+2*pay-20,'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8')
  browser.close();print('NORMAL GROWTH LOOP VERIFIED',revision,flush=True)
except Exception as e:
 (out/'failure.json').write_text(json.dumps({'error':str(e),'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8');raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
