"""Walk from the dock to the south gate, return, and reload on the bridge.
No QA gameplay calls, save injection, real player database, public network or live release.
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,uuid,socket
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2]
tag=os.environ.get('SKYPORT_QA_TAG','causeway2')
build=root/('MobilePreviewQA-'+tag)/'MioWeb'
assert (build/'Build/MioWeb.data').stat().st_size>500000
out=root/'LocalPreviewQA'/('Walk2-city-'+time.strftime('%Y%m%d-%H%M%S'))
out.mkdir(parents=True)
srv=out/'server';srv.mkdir()
for f in (root/'server').iterdir():
 if f.is_file() and f.suffix in ('.mjs','.js','.html','.png','.jpg','.txt','.json'):shutil.copy2(f,srv/f.name)
shutil.copytree(build,srv/'MioWeb')
port=18915;url=f'http://127.0.0.1:{port}/'
for name,old,new in [('mobile.mjs',"(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779",str(port)),('harbor.mjs','http://127.0.0.1:18780',url.rstrip('/'))]:
 f=srv/name;s=f.read_text(encoding='utf8');assert old in s;f.write_text(s.replace(old,new),encoding='utf8')
with socket.socket() as s:s.bind(('127.0.0.1',port))
logfile=(out/'server.log').open('w',encoding='utf8')
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=logfile,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[];journal=[];page=None
try:
 for _ in range(100):
  try:
   with urllib.request.urlopen(url,timeout=2) as r:revision=r.headers['X-Skyport']
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError('isolated server failed')
   time.sleep(.5)
 else:raise RuntimeError('isolated server timeout')
 print('REVIEW REVISION',revision,flush=True)
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r'C:\Program Files\Google\Chrome\Application\chrome.exe',headless=True,args=['--use-angle=d3d11','--enable-webgl'])
  ctx=browser.new_context(viewport={'width':844,'height':390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on('console',lambda m:logs.append(m.text));page.on('pageerror',lambda e:errors.append(str(e)))
  assert page.goto(url,wait_until='domcontentloaded',timeout=60000).headers['x-skyport']==revision
  name='review_'+uuid.uuid4().hex[:8];password='test-'+uuid.uuid4().hex
  def login(register=False):
   page.locator('#accountEntry').click(timeout=30000)
   if register:page.locator('button[data-mode=register]').click()
   page.locator('#handle').fill(name);page.locator('#secret').fill(password)
   page.locator('#go').click()
   if register:
    page.wait_for_function("!document.getElementById('backup').hidden || document.getElementById('notice').classList.contains('err')",timeout=30000)
    assert page.locator('#backup').is_visible(),page.locator('#notice').inner_text();page.locator('#go').click()
   page.wait_for_function('!!window.instance && window.port.online',timeout=240000);page.wait_for_timeout(4500)
  def screenshot(name):page.screenshot(path=str(out/(name+'.png')))
  def refresh_layout():
   global l,r,t,b,scale,W,H
   f=page.evaluate('window.skyInsets');l,r,t,b=[f[i]*(844 if i<2 else 390) for i in range(4)]
   scale=min((844-l-r)/1180,(390-t-b)/720);W=(844-l-r)/scale;H=(390-t-b)/scale
  def tap(x,y):page.touchscreen.tap(round(l+x*scale),round(t+y*scale))
  def saved():
   return page.evaluate("api('load').then(r=>({version:r.version,save:JSON.parse(r.save||'{}')}))")
  def wait_save(check,label,seconds=55):
   end=time.monotonic()+seconds;last=None
   while time.monotonic()<end:
    try:
     last=saved();s=last['save']
     if check(s):return last
    except Exception:pass
    page.wait_for_timeout(400)
   screenshot('failure-'+label);raise AssertionError(label+' not persisted; '+str(last and {k:last['save'].get(k) for k in ['cash','count','parcel','checkpoint']}))
  login(True);refresh_layout();assert not any('SKYPORT_LOCAL_QA_READY' in x for x in logs)
  assert any('PROLOGUE_STAGE shop' in x for x in logs),logs[-15:]
  tap(W-61,32);page.wait_for_timeout(1200);screenshot('01-start-dock')
  before=saved()
  assert before['save'].get('cash')==5,before
  # Fresh ordinary account: leave dock vicinity by real touch joystick. No quest accepted, no search typed.
  assert saved()['save'].get('cash')==5 and not saved()['save'].get('parcel')
  cdp=ctx.new_cdp_session(page)
  def touch(kind,pts):cdp.send('Input.dispatchTouchEvent',{'type':kind,'touchPoints':pts})
  def spot(x,y):return {'x':round(l+x*scale),'y':round(t+y*scale),'id':7}
  import re
  def pos():
   for line in reversed(logs):
    m=re.search(r'CAUSEWAY ([a-z-]+) x=(-?[\d.]+) z=(-?[\d.]+)',line)
    if m:return (m[1],float(m[2]),float(m[3]))
   raise AssertionError('no position observer')
  def move(dx,dy,until,shot,seconds=32):
   touch('touchStart',[spot(128,H-117)]);page.wait_for_timeout(55)
   touch('touchMove',[spot(128+dx*82,H-117-dy*82)])
   try:
    end=time.monotonic()+seconds
    while time.monotonic()<end:
     page.wait_for_timeout(90)
     if until(*pos()):break
    else:raise AssertionError((shot,pos(),[x for x in logs if 'BRIDGE_GRID' in x][-1:]))
   finally:touch('touchEnd',[])
   page.wait_for_timeout(550);screenshot(shot);journal.append((shot,pos()));print(shot,pos(),flush=True)
  tap(W/2,H-196);page.wait_for_timeout(650);screenshot('02-services')
  tap(W/2-175,H/2+22);page.wait_for_timeout(1000);screenshot('03-guide')
  assert pos()[0]=='in-town' and abs(pos()[1]-9)<.1,pos()
  move(1,0,lambda a,x,z:x>46,'04-turn',22)
  page.evaluate("""() => {
   const stream=document.querySelector('canvas').captureStream(25),chunks=[];
   const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:2800000});
   recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};
   window.crossing={recorder,stream,chunks};recorder.start(250)}""")
  move(0,1,lambda a,x,z:z>9,'05-span')
  move(0,1,lambda a,x,z:z>43,'06-south')
  move(0,1,lambda a,x,z:a=='in-city' and z>68,'07-arrived',10)
  import base64
  clip=page.evaluate("""async()=>{const {recorder,stream,chunks}=window.crossing;
   await new Promise(resolve=>{recorder.onstop=resolve;recorder.stop()});
   stream.getTracks().forEach(t=>t.stop());
   return await new Promise(resolve=>{const r=new FileReader();r.onload=()=>resolve(r.result.split(',')[1]);r.readAsDataURL(new Blob(chunks))})}""")
  (out/'walk.webm').write_bytes(base64.b64decode(clip))
  assert any('CAUSEWAY city ' in x for x in logs)
  wait_save(lambda s:s.get('checkpoint',{}).get('scene')==2,'city')
  tap(W-99,100);page.wait_for_timeout(650);screenshot('08-directory')
  tap(W/2+247,H/2-81);page.wait_for_timeout(900);screenshot('09-back-guide')
  assert pos()[0]=='in-city' and abs(pos()[2]-journal[-1][1][2])<.1,pos()
  move(0,-1,lambda a,x,z:z<47,'10-depart',12)
  move(0,-1,lambda a,x,z:z<0,'11-middle')
  bridgeSave=wait_save(lambda s:s.get('checkpoint',{}).get('scene')==1 and s['checkpoint']['x']>44 and -26<s['checkpoint']['z']<10,'bridge')
  ctx.close()
  ctx=browser.new_context(viewport={'width':844,'height':390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on('console',lambda m:logs.append(m.text));page.on('pageerror',lambda e:errors.append(str(e)))
  page.goto(url,wait_until='domcontentloaded');login();refresh_layout();page.wait_for_timeout(900)
  cdp=ctx.new_cdp_session(page)
  assert any('SKYPORT_CHECKPOINT_RESTORED harbor' in x for x in logs),pos()
  screenshot('12-restored');assert pos()[0]=='on-bridge',pos()
  expected=bridgeSave['save']['checkpoint']
  assert abs(pos()[1]-expected['x'])<.1 and abs(pos()[2]-expected['z'])<.1, (expected,pos())
  move(0,-1,lambda a,x,z:z< -31,'13-corner')
  move(-1,0,lambda a,x,z:x<10,'14-home')
  assert sum('CAUSEWAY city ' in x for x in logs)==1
  assert sum('CAUSEWAY bridge ' in x for x in logs)==1
  assert pos()[0]=='in-town' and saved()['save']['cash']==5 and not errors
  (out/'result.json').write_text(json.dumps({'journal':journal,'revision':revision,'errors':errors,'evidence':[x for x in logs if 'CAUSEWAY ' in x or 'CHECKPOINT_RESTORED' in x]},indent=2))
  browser.close();print('WALK BOTH DIRECTIONS PASS',out)
except Exception as e:
 try:
  if page:page.screenshot(path=str(out/'failure.png'))
 except Exception:pass
 (out/'failure.json').write_text(json.dumps({'error':str(e),'journal':journal,'logs':logs,'errors':errors},ensure_ascii=False,indent=2),encoding='utf8');raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
 logfile.close()