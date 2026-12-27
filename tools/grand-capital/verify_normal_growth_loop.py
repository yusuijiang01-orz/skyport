"""Ordinary guest touchscreen economy -> equipment -> mine entry.
Optional SKYPORT_QUARRY_ROUTE=bridge or amber continues via keyboard combat.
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
spin=os.environ.get('SKYPORT_QA_UNDERTOW')=='1'
miss=spin and os.environ.get('SKYPORT_QA_SPIN_MISS')=='1'
slam=spin and os.environ.get('SKYPORT_QA_SLAM')=='1'
assert not (slam and miss)
if spin:
 assert os.environ.get('SKYPORT_QA_MANUAL')=='1' and os.environ.get('SKYPORT_QA_GALE_FIRST')=='1'
config_override=os.environ.get('SKYPORT_QA_TOWN_CONFIG')
if config_override or not spin or os.environ.get('SKYPORT_QA_USE_TOWN_CONFIG')=='1':
 config_source=pathlib.Path(config_override) if config_override else root.parent/'站点'/'town.json'
 assert config_source.is_file(),'explicit QA config missing'
 shutil.copy2(config_source,srv/'town.json')
print('QA town config SHA256',__import__('hashlib').sha256((srv/'town.json').read_bytes()).hexdigest(),flush=True)
shutil.copytree(build,srv/'MioWeb')
config=json.loads((srv/'town.json').read_text(encoding='utf-8-sig'));start=config['startCash'];pay=config['deliveryPay']
assert start<20 and start+pay<20<=start+2*pay,"actual town configuration no longer has a two-delivery first upgrade"
f=srv/'mobile.mjs';s=f.read_text(encoding='utf8');orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert orig in s;f.write_text(s.replace(orig,'18784'),encoding='utf8')
with socket.socket() as sock:sock.bind(('127.0.0.1',18784))
proc=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];log_times=[];errors=[]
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
  if os.environ.get('SKYPORT_QA_RENDER_COUNTERS')=='1':
   ctx.add_init_script("""(()=>{const m=window.__skyportRenderQA={calls:0,indices:0};for(const T of [window.WebGLRenderingContext,window.WebGL2RenderingContext]){if(!T)continue;for(const [name,index] of [['drawElements',1],['drawArrays',2],['drawElementsInstanced',1],['drawArraysInstanced',2]]){const own=Object.getOwnPropertyDescriptor(T.prototype,name);if(!own||typeof own.value!=='function')continue;const f=own.value;Object.defineProperty(T.prototype,name,{...own,value:function(...a){m.calls++;m.indices+=Number(a[index]||0)*(name.endsWith('Instanced')?Number(a[a.length-1]||1):1);return f.apply(this,a)}})}}})()""")
  page=ctx.new_page();page.on('console',lambda m:(logs.append(m.text),log_times.append(time.monotonic())));page.on('pageerror',lambda e:errors.append(str(e)))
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
  shot('02-dock')
  action();page.wait_for_timeout(450);tap(W/2,H/2-126);expect('parcel-accepted',start,0,True);expect('arrive-bread',start,0,True);shot('03-bread')
  action();expect('parcel-delivered',start+pay,1,False);shot('04-first-pay')
  tap(88,305);expect('arrive-dock',start+pay,1,False)
  action();page.wait_for_timeout(450);tap(W/2,H/2-126);expect('parcel-accepted',start+pay,1,True);expect('arrive-bread',start+pay,1,True)
  action();expect('parcel-delivered',start+2*pay,2,False);shot('05-two-wages')
  tap(88,305);expect('arrive-gear',start+2*pay,2,False)
  action();expect('open-gear',start+2*pay,2,False);shot('06-gear-before')
  tap(W/2,H/2-85);expect('weapon-upgraded',start+2*pay-20,2,False,1);shot('07-gear-after')
  # Second upgrade cannot be bought with the remaining earnings; prove from
  # markers at actual arrival/entry, not from a synthetic save.
  tap(W/2,H/2-85);page.wait_for_timeout(350)
  if spin:
   tap(W/2-140,H/2+167);shot('07b-undertow')
  tap(W/2,H/2+167);expect('arrive-mine',start+2*pay-20,2,False,1)
  action();expect('open-mine',start+2*pay-20,2,False,1)
  tap(W/2,H/2-85);page.wait_for_timeout(500)
  record_clip=(os.environ.get('SKYPORT_QA_SKILL_CLIP')=='1' and
               os.environ.get('SKYPORT_QA_MANUAL')=='1' and os.environ.get('SKYPORT_QA_SKILL_VFX')=='1' and
               not any(os.environ.get('SKYPORT_QA_'+mode)=='1' for mode in ('GALE_FIRST','FOLLOW','WALK_CAPTURE')))
  if record_clip or slam:
   # Warm the canvas encoder before combat so first-frame stalls do not hide the swing.
   page.evaluate("""() => {const canvas=[...document.querySelectorAll('canvas')].sort((a,b)=>b.width*b.height-a.width*a.height)[0];
     if(!canvas)throw Error('game canvas missing');const stream=canvas.captureStream(30);const chunks=[];
     const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:2500000});
     recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};
     window.skillQAClip={recorder,stream,chunks};window.clipStart=performance.now();recorder.start(100);}""")
   page.wait_for_timeout(1600)
  mine_entry_start=len(logs);tap(W/2-172,H/2-142);expect('mine-entered',start+2*pay-20,2,False,1)
  if os.environ.get('SKYPORT_QUARRY_ROUTE'):
   from play_quarry import play_quarry
   play_quarry(page,logs,errors,out,os.environ['SKYPORT_QUARRY_ROUTE'],revision,tap,W,H)
   browser.close()
   raise SystemExit(0)
  if os.environ.get('SKYPORT_QA_PURSUIT')=='1' or os.environ.get('SKYPORT_QA_SKILL_VFX')=='1' or os.environ.get('SKYPORT_QA_GALE_FIRST')=='1':page.screenshot(path=str(out/'08-equipped-mine-entry.png'))
  else:shot('08-equipped-mine-entry')
  if os.environ.get('SKYPORT_QA_MANUAL')=='1':
   # Ordinary touch input on a real guest, not a scene fixture or debug call.
   # Trace is a QA build observer only. All combat state advances in Update.
   def trace(after=0):
    return [dict(re.findall(r'(\w+)=([^\s]+)',x.split('MANUAL_COMBAT ',1)[1])) for x in logs[after:] if 'MANUAL_COMBAT event=' in x]
   def wait_trace(event,after=0,check=lambda e:True,seconds=8):
    deadline=time.monotonic()+seconds
    while time.monotonic()<deadline:
     for e in trace(after):
      if e['event']==event and check(e):return e
     page.wait_for_timeout(20)
    raise AssertionError(f'{event} not observed: {trace(after)[-25:]}')
   def attack():tap(W-104,H-102)
   def roll():tap(W-260,H-86)
   def skill():tap(W-260,H-226)
   if os.environ.get('SKYPORT_QA_AIR_PROBE')=='1':
    # Separate acceptance probe: actual guest input, no injected state or practice fixture.
    # Capture the entire jump and repeated attack taps, not a selected still.
    page.evaluate("""() => {const canvas=[...document.querySelectorAll('canvas')].sort((a,b)=>b.width*b.height-a.width*a.height)[0];
      if(!canvas)throw Error('game canvas missing');const stream=canvas.captureStream(30);const chunks=[];
      const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:3500000});recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};
      window.airProbe={recorder,stream,chunks};recorder.start(100);}""")
    page.wait_for_timeout(650);start_air=len(logs);tap(W-91,H-264)
    jump=wait_trace('play-Jump',start_air,seconds=2)
    page.wait_for_timeout(185);attack();strike=wait_trace('play-AirStrike',start_air,seconds=2)
    page.wait_for_timeout(120);attack();page.wait_for_timeout(90);attack()
    land=wait_trace('air-land',start_air,seconds=2);page.wait_for_timeout(800)
    import base64
    captured=page.evaluate("""() => new Promise(resolve=>{const {recorder,stream,chunks}=window.airProbe;
      recorder.onstop=()=>{stream.getTracks().forEach(x=>x.stop());const r=new FileReader();r.onload=()=>resolve(r.result.split(',')[1]);r.readAsDataURL(new Blob(chunks,{type:'video/webm'}));};recorder.stop();})""")
    (out/'air-combat-actual.webm').write_bytes(base64.b64decode(captured))
    contact=[e for e in trace(start_air) if e['event']=='air-contact']
    evidence={'requested_basic_attacks':3,'actual_air_contacts':len(contact),'jump':jump,'strike':strike,'land':land,'trace':trace(start_air),'errors':errors}
    assert not errors and len(contact)==1 and strike['auto']=='0',evidence
    (out/'air-probe.json').write_text(json.dumps(evidence,indent=2),encoding='utf8');print('AIR PROBE OBSERVED ONE BASIC CONTACT FOR THREE TAPS',json.dumps(evidence),flush=True)
    browser.close();raise SystemExit(0)
   elif os.environ.get('SKYPORT_QA_WALK_CAPTURE')=='1':
    # Ordinary joystick gait capture, no debug placement or gameplay calls.
    page.evaluate("""() => {const canvas=[...document.querySelectorAll('canvas')].sort((a,b)=>b.width*b.height-a.width*a.height)[0];
      if(!canvas)throw Error('game canvas missing');const stream=canvas.captureStream(30);const chunks=[];
      const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:3000000});
      recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};
      window.skillQAClip={recorder,stream,chunks};recorder.start(100);}""")
    cdp=ctx.new_cdp_session(page);x=round(l+112*scale);y=round(t+(H-108)*scale);foot_start=len(logs)
    def gait(dx,dy,duration,name=None):
     cdp.send('Input.dispatchTouchEvent',{'type':'touchStart','touchPoints':[{'x':x,'y':y,'id':1}]})
     try:
      page.wait_for_timeout(35)
      cdp.send('Input.dispatchTouchEvent',{'type':'touchMove','touchPoints':[{'x':x+round(dx*scale),'y':y+round(dy*scale),'id':1}]})
      if name:
       page.wait_for_timeout(duration//2);page.screenshot(path=str(out/name));page.wait_for_timeout(duration-duration//2)
      else:page.wait_for_timeout(duration)
     finally:cdp.send('Input.dispatchTouchEvent',{'type':'touchEnd','touchPoints':[]})
     page.wait_for_timeout(130)
    gait(0,-27,540)
    gait(27,0,540,'08a-foot-walk.png')
    gait(0,27,540)
    gait(-27,0,540)
    gait(0,-66,260,'08b-foot-run.png')
    gait(0,66,220)
    page.wait_for_timeout(350)
    import base64
    captured=page.evaluate("""() => new Promise(resolve=>{const {recorder,stream,chunks}=window.skillQAClip;
      recorder.onstop=()=>{stream.getTracks().forEach(x=>x.stop());const r=new FileReader();
        r.onload=()=>resolve(r.result.split(',')[1]);r.readAsDataURL(new Blob(chunks,{type:'video/webm'}));};recorder.stop();})""")
    (out/'mine-foot-actual.webm').write_bytes(base64.b64decode(captured))
    walk=wait_trace('play-Walk',foot_start,seconds=2);run=wait_trace('play-Run',foot_start,seconds=2)
    assert walk['auto']=='0' and run['auto']=='0',(walk,run)
    (out/'foot-touch.json').write_text(json.dumps({'walk':walk,'run':run,'trace':trace(foot_start)},indent=2),encoding='utf8')
    print('NORMAL MINE WALK RUN TOUCH PASS',walk,run,flush=True)
   elif os.environ.get('SKYPORT_QA_GALE_FIRST')=='1':
    # Earned sword, normal joystick aiming and actual skill command.
    # No QA state changes. Silent recording of the actual game canvas.
    if not slam:
     page.evaluate("""() => {const canvas=[...document.querySelectorAll('canvas')].sort((a,b)=>b.width*b.height-a.width*a.height)[0];
       if(!canvas)throw Error('game canvas missing');const stream=canvas.captureStream(30);const chunks=[];
       const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:4000000});
       recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};
       window.skillQAClip={recorder,stream,chunks};recorder.start(100);}""")
    cdp=ctx.new_cdp_session(page);x=round(l+112*scale);y=round(t+(H-108)*scale)
    cdp.send('Input.dispatchTouchEvent',{'type':'touchStart','touchPoints':[{'x':x,'y':y,'id':1}]})
    try:
     page.wait_for_timeout(35)
     cdp.send('Input.dispatchTouchEvent',{'type':'touchMove','touchPoints':[{'x':x-round(24*scale),'y':y-round(66*scale),'id':1}]})
     page.wait_for_timeout(65 if miss else 620 if slam else 655 if spin else 210)
    finally:cdp.send('Input.dispatchTouchEvent',{'type':'touchEnd','touchPoints':[]})
    skill='undertow' if spin else 'gale'
    gale_start=len(logs);tap(W-260,H-365)
    gale_cast=wait_trace('play-GaleSkill',gale_start,seconds=2);assert gale_cast['auto']=='0'
    if slam:
     wait_trace('spin-launch',gale_start,seconds=2)
     page.wait_for_timeout(110);tap(W-91,H-264)
     wait_trace('play-Jump',gale_start,seconds=2)
     page.wait_for_timeout(205);attack()
     wait_trace('air-pursuit-damage',gale_start,seconds=2)
     spike=wait_trace('spin-spike',gale_start,seconds=2)
     ground=wait_trace('spin-ground',gale_start,seconds=2)
     assert int(spike['value'])>10 and float(ground['real'])>float(spike['real'])
     wait_trace('air-land',gale_start,seconds=2)
     assert sum(e['event']=='spin-ground' for e in trace(gale_start))==1
     page.wait_for_timeout(320)
    else:
     page.wait_for_timeout(110);page.screenshot(path=str(out/('08b-'+skill+'-charge.png')))
     page.wait_for_timeout(185);page.screenshot(path=str(out/('08b-'+skill+'-release.png')))
     if spin:
      page.wait_for_timeout(455)
      cdp.send('Input.dispatchTouchEvent',{'type':'touchStart','touchPoints':[{'x':x,'y':y,'id':1}]})
      try:
       page.wait_for_timeout(35)
       cdp.send('Input.dispatchTouchEvent',{'type':'touchMove','touchPoints':[{'x':x+round(66*scale),'y':y,'id':1}]})
       page.wait_for_timeout(520)
      finally:cdp.send('Input.dispatchTouchEvent',{'type':'touchEnd','touchPoints':[]})
      page.wait_for_timeout(180)
     else:page.wait_for_timeout(550)
    import base64
    captured=page.evaluate("""() => new Promise(resolve=>{const {recorder,stream,chunks}=window.skillQAClip;
       recorder.onstop=()=>{stream.getTracks().forEach(x=>x.stop());const r=new FileReader();
         r.onload=()=>resolve(r.result.split(',')[1]);r.readAsDataURL(new Blob(chunks,{type:'video/webm'}));};recorder.stop();})""")
    (out/(skill+'-actual.webm')).write_bytes(base64.b64decode(captured))
    damage=[e for e in trace(gale_start) if e['event']==skill+'-damage' and int(e['value'])>0]
    (out/(skill+'-direct-touch.json')).write_text(json.dumps({'cast':gale_cast,'damage':damage,'trace':trace(gale_start)},indent=2),encoding='utf8')
    if miss:assert not damage,damage
    else:assert damage, skill+' missed, footage retained'
    print('NORMAL '+skill+(' MISS' if miss else ' DIRECT HIT')+' PASS',json.dumps(damage),flush=True)
   elif os.environ.get('SKYPORT_QA_FOLLOW')=='1':
    # Queue a manual normal attack at release; it must start from the
    # committed recovery while the detached projectile keeps travelling.
    begin=len(logs);skill()
    wait_trace('tide-release',begin,seconds=2);attack()
    follow=wait_trace('play-Combo',begin,seconds=2)
    assert follow['action']=='TideSkill' and .60<=float(follow['clip'])<1.10,follow
    wait_trace('tide-damage',begin,seconds=2)
    wait_trace('tide-end',begin,seconds=2)
    roll();wait_trace('play-Roll',begin,seconds=2)
    (out/'skill-follow.json').write_text(json.dumps(trace(begin),indent=2),encoding='utf8')
    print('NORMAL TIDE FOLLOW PASS',follow,flush=True)
    page.wait_for_timeout(900)
   elif os.environ.get('SKYPORT_QA_SKILL_VFX')=='1':
    # Ordinary guest acceptance of the two real active-skill buttons.
    # No debug placement or changes to combat state.
    if record_clip:
     page.wait_for_timeout(200)
     (out/'clip-start-ms.txt').write_text(str(page.evaluate('performance.now()-window.clipStart')))
    tide_start=len(logs);skill()
    tide_action=wait_trace('play-TideSkill',tide_start,seconds=2)
    assert tide_action['auto']=='0'
    if not record_clip:
     page.wait_for_timeout(155);page.screenshot(path=str(out/'08-tide-charge.png'))
     page.wait_for_timeout(125);page.screenshot(path=str(out/'08-tide-release.png'))
    if record_clip:
     # Avoid synchronous browser readback in the middle of the recorded swing.
     page.wait_for_timeout(1350)
     import base64
     captured=page.evaluate("""() => new Promise(resolve=>{const {recorder,stream,chunks}=window.skillQAClip;
       recorder.onstop=()=>{stream.getTracks().forEach(x=>x.stop());const r=new FileReader();
         r.onload=()=>resolve(r.result.split(',')[1]);r.readAsDataURL(new Blob(chunks,{type:'video/webm'}));};recorder.stop();})""")
     (out/'tide-actual.webm').write_bytes(base64.b64decode(captured))
    release=wait_trace('tide-release',tide_start,seconds=2)
    wait_trace('tide-end',tide_start,seconds=3)
    stride=wait_trace('tide-step-cm',tide_start,seconds=2)
    assert 0<int(stride['value'])<=116,stride
    assert float(release['real'])-float(tide_action['real'])<.40,release
    damage=[e for e in trace(tide_start) if e['event']=='tide-damage' and int(e['value'])>0]
    (out/'direct-skill-touch.json').write_text(json.dumps({'tide':tide_action,'release':release,'damage':damage,'trace':trace(tide_start)},indent=2),encoding='utf8')
    assert damage,'ordinary mine entrance tide missed, actual trace/footage retained'
    print('NORMAL TIDE DIRECT TOUCH HIT PASS',json.dumps(damage),flush=True)
    roll();wait_trace('play-Roll',tide_start,seconds=2)
    page.wait_for_timeout(850)
   elif os.environ.get('SKYPORT_QA_PURSUIT')=='1':
    # Real directional drag, taps, and observed damage; no debug placement.
    cdp=ctx.new_cdp_session(page)
    def push_forward(duration,direction=1):
     x=round(l+112*scale);y=round(t+(H-108)*scale)
     cdp.send('Input.dispatchTouchEvent',{'type':'touchStart','touchPoints':[{'x':x,'y':y,'id':1}]})
     try:
      page.wait_for_timeout(35)
      cdp.send('Input.dispatchTouchEvent',{'type':'touchMove','touchPoints':[{'x':x,'y':y-direction*round(66*scale),'id':1}]})
      page.wait_for_timeout(duration)
     finally:cdp.send('Input.dispatchTouchEvent',{'type':'touchEnd','touchPoints':[]})
    # Real tell timestamps are observation only; roll late enough to dodge
    # within the circle, then use actual counter and jump buttons.
    push_forward(330);launched=None;attempts=[];cursor=mine_entry_start
    for attempt in range(4):
     pursuit_start=len(logs)
     try:
      deadline=time.monotonic()+5
      tell_index=None
      while time.monotonic()<deadline:
       fresh=[i for i in range(cursor,len(logs)) if 'MANUAL_COMBAT event=crawler-tell ' in logs[i] and time.monotonic()-log_times[i]<.70]
       if fresh:tell_index=fresh[0];break
       page.wait_for_timeout(15)
      assert tell_index is not None,'no fresh crawler tell'
      cursor=tell_index+1
      due=log_times[tell_index]+.63
      page.wait_for_timeout(max(0,int((due-time.monotonic())*1000)))
      roll();perfect=wait_trace('crawler-perfect-dodge',pursuit_start,seconds=1.1)
      attack();wait_trace('counter-consumed',pursuit_start,seconds=1.1)
      launched=wait_trace('crawler-launch',pursuit_start,seconds=1.3)
      break
     except AssertionError as e:
      attempts.append({'error':str(e),'trace':trace(pursuit_start)})
      cursor=len(logs);page.wait_for_timeout(420)
      push_forward(130)
    assert launched is not None,{'attempts':attempts}
    tap(W-91,H-264);jump=wait_trace('play-Jump',pursuit_start,seconds=2)
    page.wait_for_timeout(210);attack();strike=wait_trace('play-AirStrike',pursuit_start,seconds=2)
    hit=wait_trace('air-pursuit-damage',pursuit_start,seconds=2)
    page.screenshot(path=str(out/'08f-real-air-pursuit.png'))
    land=wait_trace('air-land',pursuit_start,seconds=2)
    assert launched['auto']=='0' and hit['auto']=='0' and int(hit['value'])>0 and 860<=int(land['value'])<=940
    evidence={'perfect_dodge':perfect,'launch':launched,'jump':jump,'strike':strike,'hit':hit,'land':land,'attempts':attempts,'trace':trace(pursuit_start)}
    (out/'pursuit-combat.json').write_text(json.dumps(evidence,indent=2),encoding='utf8')
    print('NORMAL PURSUIT TOUCH PASS',json.dumps({k:v for k,v in evidence.items() if k!='trace'}),flush=True)
    page.wait_for_timeout(850)
   else:
    # Three separate taps, not a held finger or automatic fighting.
    # Wait for the first actual melee start then queue the two follow-ups.
    manual_start=len(logs);attack();first=wait_trace('play-Combo',manual_start)
    assert first['auto']=='0';page.wait_for_timeout(80);attack();page.wait_for_timeout(80);attack()
    third=wait_trace('contact',manual_start,lambda e:e['value']=='3')
    touches=[e for e in trace(manual_start) if e['event']=='touch-attack']; assert len(touches)==3 and all(e['auto']=='0' for e in touches),touches
    assert third['chain']=='3' and [e['chain'] for e in touches[1:]]==['1','2'],(third,touches)
    # Contact marker opens the authored active window; damage can arrive on a later frame.
    wait_trace('melee-damage',manual_start,seconds=.18)
    damage=[e for e in trace(manual_start) if e['event']=='melee-damage'];assert damage,trace(manual_start)
    # Cancel during the real third-hit follow-through, before the other
    # crawler's attack. No screenshot delay before the defensive input.
    roll_start=len(logs);roll();first_dodge=wait_trace('play-Roll',roll_start,lambda e:e['action']=='Combo',seconds=2)
    page.screenshot(path=str(out/'08c-manual-combo-roll.png'))
    # A live enemy can interrupt a valid buffered skill, so do not treat a
    # legitimately interrupted cast as a missing input. Retry only after
    # observed natural recovery, not by changing health/cooldowns/target.
    page.wait_for_timeout(850)
    rejected=[];tide=None
    for attempt in range(3):
     skill_start=len(logs);attack()
     try:
      wait_trace('play-Combo',skill_start,seconds=2)
      wait_trace('contact',skill_start,lambda e:e['value']=='1',seconds=2)
      skill() # buffer before the authored cancel frame is reached
      tide=wait_trace('play-TideSkill',skill_start,lambda e:e['action']=='Combo',seconds=2)
      break
     except AssertionError:
      rejected.append(trace(skill_start));page.wait_for_timeout(750)
      roll();page.wait_for_timeout(850)
    assert tide is not None,{'failed_attempts':rejected}
    assert tide['auto']=='0'
    page.wait_for_timeout(570);roll();dodge=wait_trace('play-Roll',skill_start,lambda e:e['action']=='TideSkill',seconds=3);assert dodge['auto']=='0'
    page.screenshot(path=str(out/'08d-tide-to-roll.png'));page.wait_for_timeout(850)
    evidence={'manual_taps':len(touches),'first':first,'third':third,'real_damage_events':damage,'combo_to_roll':first_dodge,'combo_to_tide':tide,'tide_to_roll':dodge,'interrupted_attempts':rejected,'trace':trace(manual_start)}
    (out/'manual-combat.json').write_text(json.dumps(evidence,indent=2),encoding='utf8')
    print('NORMAL MANUAL COMBAT TOUCH PASS',json.dumps({k:v for k,v in evidence.items() if k!='trace'}),flush=True)
    # Normal guest jump and attack use only the actual touch controls.
    if os.environ.get('SKYPORT_QA_AIR')=='1':
     start_air=len(logs)
     tap(W-91,H-264);jump=wait_trace('play-Jump',start_air,seconds=2)
     page.wait_for_timeout(210);attack()
     strike=wait_trace('play-AirStrike',start_air,seconds=2)
     contact=wait_trace('air-contact',start_air,seconds=2)
     page.screenshot(path=str(out/'08e-air-strike.png'))
     # Additional taps must not create another aerial hit in this jump.
     attack();attack();land=wait_trace('air-land',start_air,seconds=2)
     assert 860<=int(land['value'])<=940 and len([e for e in trace(start_air) if e['event']=='air-contact'])==1,trace(start_air)
     assert strike['auto']=='0' and contact['action']=='AirStrike'
     air_evidence={'jump':jump,'strike':strike,'contact':contact,'land':land,'damage':[e for e in trace(start_air) if e['event']=='air-damage'],'trace':trace(start_air)}
     (out/'air-combat.json').write_text(json.dumps(air_evidence,indent=2),encoding='utf8')
     print('NORMAL AIR COMBAT TOUCH PASS',json.dumps({k:v for k,v in air_evidence.items() if k!='trace'}),flush=True)
     page.wait_for_timeout(850)
  # A true normal-query mobile touch of the second ability after the
  # earned first sword. No scene-selection or gameplay QA commands.
  if os.environ.get('SKYPORT_QA_GALE_FIRST')=='1':pass # already cast and verified above
  elif os.environ.get('SKYPORT_QA_AIR')=='1' and os.environ.get('SKYPORT_QA_MANUAL')=='1':
   # A live crawler can hit during landing recovery. Wait for a real
   # actionable state, then retry via normal defensive input if interrupted.
   gale_start=len(logs);gale_cast=None
   for attempt in range(3):
    tap(W-260,H-365)
    try:
     gale_cast=wait_trace('play-GaleSkill',gale_start,seconds=2)
     break
    except AssertionError:
     roll();page.wait_for_timeout(850)
   assert gale_cast is not None,trace(gale_start)
  else:tap(W-260,H-365)
  expect('undertow-cast' if spin else 'gale-cast',start+2*pay-20,2,False,1)
  if os.environ.get('SKYPORT_QA_SKILL_VFX')=='1':
   page.wait_for_timeout(115);page.screenshot(path=str(out/'08b-gale-charge.png'))
   page.wait_for_timeout(170);page.screenshot(path=str(out/'08b-gale-release.png'))
  else:shot('08b-undertow' if spin else '08b-earned-wind-step')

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
