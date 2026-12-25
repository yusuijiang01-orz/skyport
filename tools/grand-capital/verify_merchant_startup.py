"""Actual ordinary guest touch-only first business: capital, inventory, staffed sales, and earned equipment.
No QA gameplay commands, no starting money injection, isolated private server copy.
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];tag=os.environ['SKYPORT_QA_TAG'];run=os.environ.get('SKYPORT_QA_RUN','')
assert re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',tag) and (not run or re.fullmatch(r'[a-zA-Z0-9_-]{1,48}',run))
build=root/('MobilePreviewQA-'+tag)/'MioWeb';assert (build/'Build/MioWeb.data').stat().st_size>500000
out=root/'LocalPreviewQA'/('MerchantStartup-'+tag+('-'+run if run else ''));assert not out.exists();out.mkdir(parents=True)
srv=out/'server';srv.mkdir()
for f in (root/'server').iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
shutil.copy2(root.parent/'站点'/'town.json',srv/'town.json');shutil.copytree(build,srv/'MioWeb')
config=json.loads((srv/'town.json').read_text(encoding='utf8-sig'));start=config['startCash'];pay=config['deliveryPay']
assert start<20 and start+pay<20<=start+2*pay,"actual town configuration no longer has a two-delivery first upgrade"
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
  response=page.goto('http://127.0.0.1:18787/',wait_until='domcontentloaded',timeout=60000);assert response.headers['x-skyport']==revision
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
  shot('01-startup')
  def merchant(step,cash,shops,stock,gross,wages,cost,opened,staff,weapon=0):
   marker=f"MERCHANT_QA {step} cash={cash:.2f} shops={shops} stock={stock} gross={gross} wages={wages} cost={cost} open={opened} staff={staff} weapon={weapon}"
   deadline=time.time()+60
   while time.time()<deadline:
    if any(marker in x for x in logs):print(marker,flush=True);return
    page.wait_for_timeout(250)
   page.screenshot(path=str(out/'failure-frame.png'))
   raise AssertionError(marker+' not observed; '+str(logs[-20:]))
  opening=config['shop'];stock_cost=9;goal=opening+stock_cost
  jobs=(goal-start+pay-1)//pay;assert jobs==4,(goal,jobs)
  cash=start
  for i in range(jobs):
   tap(160,414);expect('arrive-dock',cash,i,False)
   action();expect('parcel-accepted',cash,i,True);expect('arrive-bread',cash,i,True)
   action();cash+=pay;expect('parcel-delivered',cash,i+1,False)
  shot('02-capital-earned')
  tap(160,414);expect('arrive-shop',cash,jobs,False);action();expect('open-shop',cash,jobs,False)
  shot('03-shop-opening')
  tap(W/2,H/2-1);cash-=opening;merchant('shop-opened',cash,1,0,0,0,0,False,False)
  tap(W/2,H/2+83);shot('04-shop-room')
  tap(W/2+254,H/2-47);cash-=stock_cost;merchant('restock',cash,1,3,0,0,9,False,False)
  tap(W/2+254,H/2-111);merchant('staff-toggle',cash,1,3,0,0,9,False,True)
  tap(W/2+254,H/2-175);merchant('open-toggle',cash,1,3,0,0,9,True,True)
  shot('05-staffed-shop')
  initial=cash
  for i in range(1,4):
   cash=initial+6*i;merchant('orders-served',cash,1,3-i,7*i,i,9,True,True)
  shot('06-real-sales')
  assert cash>=20 and initial<20
  tap(W/2+388,H/2-247);page.wait_for_timeout(700)
  tap(88,305);expect('arrive-gear',cash,jobs,False)
  action();expect('open-gear',cash,jobs,False)
  tap(W/2,H/2-85);cash-=20;expect('weapon-upgraded',cash,jobs,False,1);shot('07-earned-sword')
  assert not errors,errors
  assert not any('SKYPORT_LOCAL_QA_' in x for x in logs)
  (out/'result.json').write_text(json.dumps({'passed':True,'revision':revision,'scenario':'ordinary mobile merchant guide, four earned deliveries, real shop opening and staffed sales, earned weapon; no money injection or QA gameplay methods','starting_cash':start,'wages':jobs*pay,'opening_cost':opening,'stock_cost':stock_cost,'gross':21,'payroll':3,'stock_net':9,'weapon_cost':20,'remaining_cash':cash,'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8')
  browser.close();print('NORMAL MERCHANT STARTUP VERIFIED',revision,flush=True)
except Exception as e:
 (out/'failure.json').write_text(json.dumps({'error':str(e),'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8');raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
