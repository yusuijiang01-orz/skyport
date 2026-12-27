import pathlib, os, shutil, subprocess, time, json, urllib.request, re
from PIL import Image
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2]
spin_only=os.environ.get("SKYPORT_QA_UNDERTOW")=="1"
beast_only=os.environ.get("SKYPORT_QA_BEAST")=="1"
quarry_only=os.environ.get("SKYPORT_QA_QUARRY")=="1"
assert sum((spin_only,beast_only,quarry_only))<=1
tag=os.environ.get("SKYPORT_QA_TAG","")
assert not tag or re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",tag),"Invalid local QA tag"
suffix="-"+tag if tag else ""
run=os.environ.get("SKYPORT_QA_RUN","")
assert not run or re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",run),"Invalid QA run tag"
run_suffix=suffix+("-"+run if run else "")
view=os.environ.get("SKYPORT_QA_VIEWPORT","844x390")
assert view in ("844x390","1536x864"),"Unsupported QA viewport"
width,height=map(int,view.split("x"))
out=root/"LocalPreviewQA"/("MobileBrowser"+run_suffix);out.mkdir(parents=True,exist_ok=True)
build=root/("MobilePreviewQA"+suffix)/"MioWeb"
assert (build/"Build"/"MioWeb.data").stat().st_size>500000
server=root/"LocalPreviewQA"/("MobileServer"+run_suffix)
if spin_only or quarry_only:
 # Keep both bundle and parent SQLite files unique to this guest run.
 server=server/"guest"
assert not server.exists(), "Use new isolated QA directory to preserve old test evidence"
server.mkdir(parents=True)
for f in (root/"server").iterdir():
 if f.is_file() and f.suffix in (".mjs",".js",".html",".png",".jpg",".txt",".json"):
  shutil.copy2(f,server/f.name)
# Use exact real town customization, only copy non-player configuration.
config_override=os.environ.get("SKYPORT_QA_TOWN_CONFIG")
if config_override or not spin_only or os.environ.get("SKYPORT_QA_USE_TOWN_CONFIG")=="1":
 config_source=pathlib.Path(config_override) if config_override else root.parent/"站点"/"town.json"
 assert config_source.is_file(),"explicit QA config missing"
 shutil.copy2(config_source,server/"town.json")
print("QA town config SHA256",__import__("hashlib").sha256((server/"town.json").read_bytes()).hexdigest(),flush=True)
shutil.copytree(build,server/"MioWeb")
f=server/"mobile.mjs";s=f.read_text(encoding="utf8")
src="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
port="18780" if quarry_only else "18937" if spin_only else "18938" if beast_only else "18781"
assert src in s;f.write_text(s.replace(src,port),encoding="utf8")
# The quarry check needs the exact loopback origin. Fail before opening
# the browser if another preview owns it. Never reuse that server.
if quarry_only:
 import socket
 with socket.socket() as sock:sock.bind(("127.0.0.1",18780))
# Intercept only browser's local test origin and forward to the independent
# 18781 copy: no request uses the existing preview or production real DB.
proc=subprocess.Popen(["node","mobile.mjs","--bundle-preview"],cwd=server,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[]
try:
 revision=None
 for _ in range(90):
  try:
   r=urllib.request.urlopen("http://127.0.0.1:"+port+"/",timeout=2);revision=r.headers["X-Skyport"];r.close();break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.5)
 assert revision, "isolated QA server not ready"
 print("QA server revision",revision,flush=True)
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r"C:\Program Files\Google\Chrome\Application\chrome.exe",headless=True,args=["--use-angle=d3d11","--enable-webgl","--disable-web-security=false","--disable-background-timer-throttling"])
  ctx=browser.new_context(viewport={"width":width,"height":height},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();errors=[]
  page.on("console",lambda m:logs.append(m.text))
  page.on("pageerror",lambda e:errors.append(str(e)))
  def route_proxy(route):
   url=route.request.url
   assert url.startswith("http://127.0.0.1:18780/")
   response=route.fetch(url=url.replace("127.0.0.1:18780","127.0.0.1:"+port,1),timeout=180000)
   route.fulfill(response=response)
  if not quarry_only:page.route("http://127.0.0.1:18780/**",route_proxy)
  r=page.goto("http://127.0.0.1:18780/?skyportQA=1",wait_until="domcontentloaded",timeout=60000)
  assert r.headers["x-skyport"]==revision
  page.locator("#quickGuest").click(timeout=30000)
  page.wait_for_function("!!window.instance",timeout=240000)
  def wait_marker(marker,sec=150):
   end=time.time()+sec
   while time.time()<end:
    if any("SKYPORT_LOCAL_QA_FAIL" in v or "CAPITAL_FULL_AUTHOR_FAILED" in v or "CAPITAL_NEAR_FAILED" in v for v in logs):
     raise AssertionError([v for v in logs if "FAIL" in v][-12:])
    if any(marker in v for v in logs):return
    page.wait_for_timeout(200)
   raise AssertionError("Missing marker "+marker+" messages "+str(logs[-20:]))
  wait_marker("SKYPORT_LOCAL_QA_READY",180)
  print("Actual WebGL guest loaded",flush=True)
  if quarry_only:
   # Isolated fixtures check both routes and payout. The controller starts from
   # a fresh rank-one loadout and advances solely by controller frames.
   entry="mine-run-spin-entry" if os.environ.get("SKYPORT_QA_MINE_UNDERTOW")=="1" else "mine-run-entry"
   for name in ("duel-test",entry,"mine-run-middle","mine-run-boss","mine-run-payout"):
    page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",name)
    wait_marker("SKYPORT_LOCAL_QA_OK "+name,300)
    page.wait_for_timeout(400);page.screenshot(path=str(out/(name+".png")))
   payouts=[x for x in logs if "MINE_CONTINUOUS_PAYOUT " in x]
   assert len(payouts)==1,payouts
   elapsed=float(re.search(r"elapsed=([0-9.]+)",payouts[0]).group(1))
   assert elapsed>0 and "ore=8" in payouts[0],payouts
   assert not errors,errors
   exceptions=[x[:200] for x in logs if "Exception:" in x]
   assert not exceptions,exceptions[:3]
   result=dict(revision=revision,entry=entry,simulated_seconds=elapsed,payout=payouts[0],viewport=view)
   (out/"quarry.json").write_text(json.dumps(result,indent=2),encoding="utf8")
   print("QUARRY WEBGL CONTROLLER PASS",result,flush=True)
   browser.close()
   raise SystemExit(0)
  if beast_only:
   import base64
   def scene(name,shot=True):
    page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",name)
    wait_marker("SKYPORT_LOCAL_QA_OK "+name)
    if shot:
     page.wait_for_timeout(300);page.screenshot(path=str(out/(name+".png")))
     if name.endswith(("-load","-legacy","-contact")) and ("-sweep-" in name or "-slam-" in name):
      crop=Image.open(out/(name+".png")).convert("RGB").crop((int(width*.3),int(height*.13),int(width*.72),int(height*.78)))
      crystal=sum(b>125 and g>65 and b>1.40*r and g>1.20*r for r,g,b in crop.getdata())
      assert crystal>500,(name,"actual crystal boss not visible",crystal)
    print(name,flush=True)
   for attack in ("charge","support","sweep","slam"):
    for phase in ("load","legacy","contact","recover"):
     scene(f"beast-motion-{attack}-{phase}")
   scene("beast-motion-sweep-mirror")
   assert any("BEAST_NATIVE_CHAIN_PASS" in x for x in logs)
   for attack in ("sweep","slam"):
    scene(f"beast-motion-{attack}-video-setup",False)
    page.evaluate("""() => {const canvas=[...document.querySelectorAll('canvas')].sort((a,b)=>b.width*b.height-a.width*a.height)[0];
      const stream=canvas.captureStream(30),chunks=[],recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:3500000});
      recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};window.beastClip={recorder,stream,chunks};recorder.start(100);}""")
    for i in range(45):
     page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",f"beast-motion-{attack}-video-step")
     page.wait_for_timeout(35)
    captured=page.evaluate("""() => new Promise(resolve=>{const {recorder,stream,chunks}=window.beastClip;
      recorder.onstop=()=>{stream.getTracks().forEach(x=>x.stop());const reader=new FileReader();reader.onload=()=>resolve(reader.result.split(',')[1]);reader.readAsDataURL(new Blob(chunks,{type:'video/webm'}));};recorder.stop();})""")
    (out/f"beast-{attack}-actual.webm").write_bytes(base64.b64decode(captured))
   assert not errors,errors
   lines=[x for x in logs if "BEAST_NATIVE_" in x]
   print("\n".join(lines),flush=True)
   (out/"result.json").write_text(json.dumps(dict(passed=True,revision=revision,viewport=view,logs=logs,errors=errors),ensure_ascii=False,indent=2),encoding="utf8")
   browser.close()
   print("BEAST NATIVE WEBGL QA PASSED",flush=True)
   raise SystemExit(0)
  if spin_only:
   scale=min(width/1180,height/720)
   def scene(name):
    page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",name)
    wait_marker("SKYPORT_LOCAL_QA_OK "+name)
    page.wait_for_timeout(500)
    page.screenshot(path=str(out/(name+".png")))
    print(name,flush=True)
   def tap(x,y):
    page.touchscreen.tap(round(x),round(y))
    page.wait_for_timeout(400)
   scene("progression-gear")
   tap(width/2,height/2-85*scale)
   scene("progression-gear-check")
   tap(width/2-140*scale,height/2+167*scale)
   page.screenshot(path=str(out/"equipped.png"))
   scene("gale-spin-setup")
   tap(width-260*scale,height-365*scale)
   scene("gale-spin-confirm")
   tap(width-91*scale,height-264*scale)
   scene("spin-jump-confirm")
   tap(width-104*scale,height-102*scale)
   scene("spin-slam-confirm")
   for name in ("gale-spin-pose","gale-spin-sweep","gale-spin-armor","gale-spin-wall","gale-spin-interrupt","gale-strike","gale-armor","gale-chain","tide-upgraded",
                "gale-windup","gale-miss","gale-wall","gale-interrupted","gale-pose-recover",
                "tide-charge","tide-pose-contact","tide-pose-wave","tide-pose-recover","tide-skill","tide-interrupted","tide-range-base"):
    scene(name)
   assert any("UNDERTOW_VISUAL_GATE_CLIP" in x for x in logs) and any("UNDERTOW_ACTUAL_BLADE_TRAIL" in x for x in logs),"actual wall-clipped sword trail not verified"
   assert not errors,errors
   (out/"result.json").write_text(json.dumps(dict(passed=True,revision=revision,viewport=view,logs=logs,errors=errors),ensure_ascii=False,indent=2),encoding="utf8")
   browser.close()
   print("UNDERTOW MOBILE WEBGL QA PASSED",flush=True)
   raise SystemExit(0)
  page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','capital-guide-spawn')")
  wait_marker("SKYPORT_LOCAL_QA_OK capital-guide-spawn",120)
  page.wait_for_timeout(1500)
  page.screenshot(path=str(out/"capital-guide-spawn.png"))
  # IMGUI logical design rect at (22,337,276,48), viewport scale=min(w/1180,h/720).
  scale=min(width/1180,height/720)
  page.mouse.click(round(160*scale),round(361*scale))
  wait_marker("CAPITAL_GUIDE_REQUEST",90)
  page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','capital-guide-walk')")
  wait_marker("SKYPORT_LOCAL_QA_OK capital-guide-walk",120)
  page.screenshot(path=str(out/"capital-guide-dock.png"))
  # Original dock button, not a programmatic call to EnterCapital.
  page.mouse.click(width//2,round((height/scale-375)*scale))
  wait_marker("CAPITAL_FULL_AUTHOR_READY",120)
  page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','capital-guide-arrived')")
  wait_marker("CAPITAL_GUIDE_ACTUAL_ENTRY_PASS",120)
  page.screenshot(path=str(out/"capital-guide-arrived.png"))
  assert any("CAPITAL_POPULATION_READY 18 / 18" in x for x in logs),"actual city population"
  for service in ("bar","shop","auction","smith","gear"):
   scenario="capital-life-visit-"+service
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.screenshot(path=str(out/("capital-life-"+service+".png")))
   # The same ordinary touch button opens the real, shared Commerce panel.
   page.touchscreen.tap(width//2,round((height/scale-180)*scale))
   wait_marker("PROGRESSION_QA open-capital-"+service,60)
   page.screenshot(path=str(out/("capital-life-"+service+"-commerce.png")))
   if service=="bar":
    # Controlled guest intentionally starts with zero coins. First test the
    # actual button denial, then use a declared isolated starter-purse fixture.
    # It never saves and is not an ordinary guest earnings/persistence test.
    def purchase_attempt():
     start=len(logs)
     page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','capital-life-food-before')")
     end=time.time()+60
     while not any("SKYPORT_LOCAL_QA_OK capital-life-food-before" in x for x in logs[start:]):
      assert time.time()<end and not any("SKYPORT_LOCAL_QA_FAIL" in x for x in logs[start:]),logs[start:]
      page.wait_for_timeout(100)
     page.touchscreen.tap(width//2,round(height/2-85*scale))
     page.wait_for_timeout(350)
     page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','capital-life-food-after')")
     end=time.time()+60
     while not any("SKYPORT_LOCAL_QA_OK capital-life-food-after" in x for x in logs[start:]):
      assert time.time()<end and not any("SKYPORT_LOCAL_QA_FAIL" in x for x in logs[start:]),logs[start:]
      page.wait_for_timeout(100)
     return logs[start:]
    attempt=purchase_attempt()
    assert any("CAPITAL_POPULATION_PURCHASE_DENIED" in x for x in attempt),attempt
    page.screenshot(path=str(out/"capital-life-bar-denied-food.png"))
    page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','capital-life-food-fund-fixture')")
    wait_marker("CAPITAL_POPULATION_FIXTURE_START_CASH",60)
    wait_marker("SKYPORT_LOCAL_QA_OK capital-life-food-fund-fixture",60)
    attempt=purchase_attempt()
    assert any("CAPITAL_POPULATION_PURCHASE_PASS food=1" in x for x in attempt),attempt
    page.screenshot(path=str(out/"capital-life-bar-purchased-food.png"))
   scenario="capital-life-confirm-"+service
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,90)
  page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','full-capital')")
  wait_marker("SKYPORT_LOCAL_QA_OK full-capital",180)
  assert any("FULL_MOBILE_QA_PASS" in s for s in logs)
  assert any("CAPITAL_SKYLINE_FRAMING_PASS" in s for s in logs)
  for token in ("FULL_MOBILE_REACHED merchant aisle","FULL_MOBILE_REACHED guild reception","FULL_MOBILE_REACHED cathedral interior","FULL_MOBILE_REACHED mine"):
   assert any(token in s for s in logs),token
  page.wait_for_timeout(1500)
  page.screenshot(path=str(out/"mobile-capital-hud.png"),animations="disabled")
  assert any("CAPITAL_SKY_TRANSITIONS_PASS" in x for x in logs),"sky transition regression"
  assert any("CAPITAL_ALPINE_WORLD_READY" in x for x in logs),"world alpine ranges missing"
  for scenario in ("capital-sky-east","capital-sky-west","capital-sky-night","capital-sky-sun","capital-sky-moon"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(600);page.screenshot(path=str(out/(scenario+".png")))
  # Same place, same clock, different actual world heading.
  east=Image.open(out/"capital-sky-east.png").convert("RGB");west=Image.open(out/"capital-sky-west.png").convert("RGB")
  night=Image.open(out/"capital-sky-night.png").convert("RGB")
  region=(int(width*.20),int(height*.08),int(width*.80),int(height*.47))
  uv=(int(width*.35),int(height*.15),int(width*.65),int(height*.25))
  rot=[abs(a-b) for a,b in zip(east.crop(region).tobytes(),west.crop(region).tobytes())]
  tod=[a-b for a,b in zip(east.crop(uv).convert("L").tobytes(),night.crop(uv).convert("L").tobytes())]
  # Measurable sky change and actual city daytime/nighttime, not camera-local wallpaper.
  dusk_metrics={"heading_mean_channel_change":sum(rot)/len(rot),"same_heading_day_night_luma_change":sum(tod)/len(tod),"color_region":region,"sky_region":uv}
  assert dusk_metrics["heading_mean_channel_change"]>5 and dusk_metrics["same_heading_day_night_luma_change"]>15,dusk_metrics
  for celestial in ("sun","moon"):
   frame=Image.open(out/("capital-sky-"+celestial+".png")).convert("RGB")
   cx,cy=width//2,height//2
   disk=frame.crop((cx-6,cy-6,cx+6,cy+6)).convert("L")
   # A real bright celestial disk in the center of the actual engine camera.
   assert max(disk.getdata())>100,(celestial,max(disk.getdata()))
  print("ACTUAL WORLD SKY PIXELS",dusk_metrics,flush=True)
  assert any("CAPITAL_TREE_MASK_PASS 118748" in x for x in logs),"exact source tree faces not replaced"
  for scenario in ("capital-tree-original","capital-tree-refined"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(650);page.screenshot(path=str(out/(scenario+".png")))
  original=Image.open(out/"capital-tree-original.png").convert("RGB")
  refined=Image.open(out/"capital-tree-refined.png").convert("RGB")
  box_tree=(int(width*.28),int(height*.04),int(width*.73),int(height*.75))
  diff=[abs(a-b) for a,b in zip(original.crop(box_tree).tobytes(),refined.crop(box_tree).tobytes())]
  tree_metrics={"same_camera_mean_channel_difference":sum(diff)/len(diff),"region":box_tree}
  assert tree_metrics["same_camera_mean_channel_difference"]>3,tree_metrics
  print("ACTUAL SOURCE TREE COMPARISON",tree_metrics,flush=True)
  assert any("CAPITAL_LIVING_BORDERS_MASK_PASS 21320" in x for x in logs),"exact source flower mask absent"
  for scenario in ("capital-garden-original","capital-garden-refined"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(650);page.screenshot(path=str(out/(scenario+".png")))
  garden0=Image.open(out/"capital-garden-original.png").convert("RGB")
  garden1=Image.open(out/"capital-garden-refined.png").convert("RGB")
  region_garden=(int(width*.2),int(height*.30),int(width*.80),int(height*.92))
  diff_garden=[abs(a-b) for a,b in zip(garden0.crop(region_garden).tobytes(),garden1.crop(region_garden).tobytes())]
  garden_metrics={"same_camera_mean_channel_difference":sum(diff_garden)/len(diff_garden),"region":region_garden}
  assert garden_metrics["same_camera_mean_channel_difference"]>1.0,garden_metrics
  print("ACTUAL LIVING GARDEN COMPARISON",garden_metrics,flush=True)
  assert any("CAPITAL_CARVED_LAMPS_MASK_PASS 3008" in x for x in logs),"exact source lamp body masks absent"
  for scenario in ("capital-lampbody-original","capital-lampbody-refined"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(650);page.screenshot(path=str(out/(scenario+".png")))
  lamp0=Image.open(out/"capital-lampbody-original.png").convert("RGB")
  lamp1=Image.open(out/"capital-lampbody-refined.png").convert("RGB")
  region_lampbody=(int(width*.35),int(height*.025),int(width*.65),int(height*.98))
  diff_lampbody=[abs(a-b) for a,b in zip(lamp0.crop(region_lampbody).tobytes(),lamp1.crop(region_lampbody).tobytes())]
  lampbody_metrics={"same_camera_mean_channel_difference":sum(diff_lampbody)/len(diff_lampbody),"region":region_lampbody}
  assert lampbody_metrics["same_camera_mean_channel_difference"]>2,lampbody_metrics
  print("ACTUAL CARVED LAMP COMPARISON",lampbody_metrics,flush=True)
  assert any("CAPITAL_LAMPS_READY 16 exact avenue crystals and 3 original merchant warm lamps" in x for x in logs)
  assert any("CAPITAL_LAMP_TRANSITIONS_PASS" in x for x in logs)
  for scenario in ("capital-paving-original","capital-paving-refined"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(650);page.screenshot(path=str(out/(scenario+".png")))
  paving0=Image.open(out/"capital-paving-original.png").convert("RGB")
  paving1=Image.open(out/"capital-paving-refined.png").convert("RGB")
  region_paving=(int(width*.18),int(height*.63),int(width*.83),int(height*.88))
  dp=[abs(a-b) for a,b in zip(paving0.crop(region_paving).tobytes(),paving1.crop(region_paving).tobytes())]
  paving_metrics={"mean_channel_difference":sum(dp)/len(dp),"region":region_paving}
  assert paving_metrics["mean_channel_difference"]>2,paving_metrics
  print("ACTUAL CIVIC STONE COMPARISON",paving_metrics,flush=True)
  for scenario in ("capital-masonry-original","capital-masonry-refined","capital-masonry-cathedral-original","capital-masonry-cathedral-refined"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(650);page.screenshot(path=str(out/(scenario+".png")))
  def masonry_region(prefix,box):
   r=tuple(int(v*s) for v,s in zip(box,(width,height,width,height)))
   a,b=[Image.open(out/(prefix+"-"+mode+".png")).convert("RGB").crop(r) for mode in ("original","refined")]
   ar,br=a.tobytes(),b.tobytes();n=len(ar)//3
   rgb=lambda x:[sum(x[i::3])/n for i in range(3)]
   old,new=rgb(ar),rgb(br)
   return {"mean_channel_difference":sum(abs(x-y) for x,y in zip(ar,br))/len(ar),"original_rgb":old,"refined_rgb":new,"region":r}
  masonry_metrics={"wall":masonry_region("capital-masonry",(.37,.32,.53,.59)),"cathedral_glass":masonry_region("capital-masonry-cathedral",(.48,.19,.57,.34)),"sky_control":masonry_region("capital-masonry-cathedral",(.86,.02,.96,.20))}
  wall=masonry_metrics["wall"];glass=masonry_metrics["cathedral_glass"]
  assert wall["mean_channel_difference"]>3 and (wall["original_rgb"][2]-wall["original_rgb"][0])-(wall["refined_rgb"][2]-wall["refined_rgb"][0])>4,masonry_metrics
  assert glass["mean_channel_difference"]>3 and glass["refined_rgb"][2]>glass["original_rgb"][2]+3,masonry_metrics
  assert masonry_metrics["sky_control"]["mean_channel_difference"]<2,masonry_metrics
  print("ACTUAL AUTHORED FACADE MATERIAL COMPARISON",masonry_metrics,flush=True)
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','capital-edge-policy')")
  wait_marker("SKYPORT_LOCAL_QA_OK capital-edge-policy",120)
  assert any("CAPITAL_EDGE_POLICY_PASS balanced2 high4 low0 fallback5" in x for x in logs)
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','checkpoint-restore')")
  wait_marker("SKYPORT_LOCAL_QA_OK checkpoint-restore",120)
  assert any("CHECKPOINT_RESTORE_EDITOR_PASS harbor capital exact" in x for x in logs)
  lamp_metrics={}
  for group in ("avenue","merchant"):
   for mode in ("off","on"):
    scenario="capital-lamps-"+group+"-"+mode
    page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
    wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
    page.wait_for_timeout(600);page.screenshot(path=str(out/(scenario+".png")))
   off=Image.open(out/("capital-lamps-"+group+"-off.png")).convert("L")
   on=Image.open(out/("capital-lamps-"+group+"-on.png")).convert("L")
   box=(int(width*.16),int(height*.16),int(width*.84),int(height*.94))
   gain=[b-a for a,b in zip(off.crop(box).tobytes(),on.crop(box).tobytes())]
   lamp_metrics[group]={"mean_luma_gain":sum(gain)/len(gain),"pixels_brighter_by_12":sum(v>=12 for v in gain)/len(gain),"region":box}
   assert lamp_metrics[group]["mean_luma_gain"]>.5 and lamp_metrics[group]["pixels_brighter_by_12"]>.01,lamp_metrics[group]
  print("ACTUAL CAPITAL NIGHT LIGHT POOLS",lamp_metrics,flush=True)
  # Observe original boss mesh in same isolated browser, not only offline desktop.
  for scenario in ("merchant-shadow-off","merchant-shadow-on","merchant-baked","dwarf","beast","tide-charge","tide-pose-contact","tide-pose-wave","tide-pose-recover","tide-skill","tide-interrupted","tide-range-base","crawler-legacy","crawler-idle","crawler-detail","crawler-gait","crawler-windup","crawler-strike","crawler-hit-react","crawler-collapse","crawler-fade","crawler-dodge"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(700);page.screenshot(path=str(out/(scenario+".png")))
  # Real GUI attack click while the controlled perfect-dodge fixture is live.
  page.mouse.click(round(width-104*scale),round(height-102*scale))
  page.wait_for_timeout(300)
  page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)","crawler-counter-step")
  wait_marker("SKYPORT_LOCAL_QA_OK crawler-counter-step",120)
  page.wait_for_timeout(500)
  page.screenshot(path=str(out/"crawler-counter-step.png"))
  assert any("CRAWLER_COUNTER_STEP_PASS" in x for x in logs)
  page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)","crawler-counter-confirm")
  wait_marker("SKYPORT_LOCAL_QA_OK crawler-counter-confirm",120)
  page.wait_for_timeout(500)
  page.screenshot(path=str(out/"crawler-counter-confirm.png"))
  assert any("CRAWLER_COUNTER_READY_PASS" in x for x in logs)
  assert any("CRAWLER_COUNTER_GUI_PASS damage=2 hp=100" in x for x in logs)
  for scenario in ("crawler-air-miss","crawler-air-wall","beast-air-armor","crawler-air-setup"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
  for scenario,button in (("crawler-air-rise",(width-91*scale,height-264*scale)),("crawler-air-swing",(width-104*scale,height-102*scale)),("crawler-air-contact",None),("crawler-air-land",None)):
   if button:
    page.mouse.click(*map(round,button));page.wait_for_timeout(300)
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(500);page.screenshot(path=str(out/(scenario+".png")))
  for token in ("CRAWLER_AIR_NO_HIT_PASS crawler-air-miss","CRAWLER_AIR_NO_HIT_PASS crawler-air-wall","AIR_ARMOR_PASS","CRAWLER_AIR_GUI_PASS","CRAWLER_AIR_LAND_PASS"):
   assert any(token in x for x in logs),token
  for scenario in ("crawler-launch-expiry","crawler-pursuit-setup"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
  for scenario,button in (("crawler-pursuit-first",(width-104*scale,height-102*scale)),("crawler-pursuit-launch",(width-104*scale,height-102*scale)),("crawler-pursuit-jump",(width-91*scale,height-264*scale)),("crawler-pursuit-contact",(width-104*scale,height-102*scale)),("crawler-pursuit-land",None)):
   if button:
    page.mouse.click(*map(round,button));page.wait_for_timeout(300)
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(500);page.screenshot(path=str(out/(scenario+".png")))
  for token in ("CRAWLER_LAUNCH_EXPIRY_PASS","CRAWLER_LAUNCH_PASS","CRAWLER_PURSUIT_JUMP_PASS","CRAWLER_PURSUIT_GUI_PASS","CRAWLER_PURSUIT_LAND_PASS"):
   assert any(token in x for x in logs),token
  for scenario in ("spitter-wall","spitter-warning","spitter-flight","spitter-cancel","spitter-side","spitter-hit","spitter-dodge-setup","spitter-dodge-confirm"):
   if scenario=="spitter-dodge-confirm":
    page.mouse.click(round(width-260*scale),round(height-86*scale));page.wait_for_timeout(300)
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(500);page.screenshot(path=str(out/(scenario+".png")))
  for token in ("SPITTER_WALL_PASS","SPITTER_TELL_PASS","SPITTER_FLIGHT_PASS","SPITTER_CANCEL_PASS","SPITTER_RESOLVE_PASS spitter-side hp=100","SPITTER_RESOLVE_PASS spitter-hit hp=92","SPITTER_DODGE_GUI_PASS"):
   assert any(token in x for x in logs),token
  for scenario in ("progression-gear","progression-gear-check","tide-upgraded"):
   if scenario=="progression-gear-check":
    # Actual gear shop button, not a QA call assigning the upgraded rank.
    page.mouse.click(width//2,round(height/2-85*scale))
    page.wait_for_timeout(300)
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(600);page.screenshot(path=str(out/(scenario+".png")))
  for scenario in ("gale-locked","gale-windup","gale-strike","gale-side","gale-pose-recover","gale-wall","gale-miss","gale-interrupted","gale-armor","gale-chain","gale-touch-setup","gale-touch-confirm"):
   if scenario=="gale-touch-confirm":
    # This controlled QA disables Update/SafeControls and uses zero pads.
    # The normal guest script separately uses the actual device safe insets.
    page.mouse.click(round(width-260*scale),round(height-365*scale))
    page.wait_for_timeout(300)
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(500);page.screenshot(path=str(out/(scenario+".png")))
  for token in ("GALE_LOCKED_PASS","GALE_WINDUP_PASS","GALE_HIT_PASS","GALE_NO_HIT_PASS gale-wall","GALE_NO_HIT_PASS gale-miss","GALE_INTERRUPTION_PASS","GALE_ARMOR_PASS","GALE_TIDE_CHAIN_PASS","GALE_ACTUAL_GUI_PASS"):
   assert any(token in x for x in logs),token
  assert any("PROGRESSION_GEAR_UI_PASS" in x for x in logs)
  assert any("PROGRESSION_COMBAT_UPGRADED_PASS" in x for x in logs)
  assert any("PROGRESSION_COMBAT_BASE_PASS" in x for x in logs)
  assert any("CRAWLER_GAIT_PASS" in x for x in logs)
  assert any("CRAWLER_CONTACT_PASS crawler-strike hp=93" in x for x in logs)
  assert any("CRAWLER_CONTACT_PASS crawler-dodge hp=100" in x for x in logs)
  for token in ("CRAWLER_RECOIL_PASS original hp=2","CRAWLER_DEFEAT_POSE_PASS crawler-collapse","CRAWLER_DEFEAT_POSE_PASS crawler-fade"):
   assert any(token in x for x in logs),token
  assert any("TIDE_CHARGE_INTERRUPTION_PASS" in x for x in logs),"actual interrupted windup released or left FX"
  assert sum("CAPITAL_MERCHANT_SOURCE_PALETTE_PASS" in x for x in logs)==3,"exact authored material mapping failed"
  assert any("CAPITAL_MERCHANT_BAKED_RENDER_PASS" in x for x in logs),"actual baked texture not loaded"
  # One continuous fixture loadout, then actual controller ticks. No direct
  # damage, teleports, stage switches, or HP resets after mine entry.
  for attack in ("shield","sweep","slam"):
   for phase in ("load","contact","recover"):
    scenario=f"dwarf-motion-{attack}-{phase}"
    page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
    wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
    page.wait_for_timeout(400);page.screenshot(path=str(out/(scenario+".png")))
    # Confirm the actual camera sees the bronze armored body rather than a
    # blue cave wall. Geometric assertions alone cannot prove screenshot visibility.
    if phase=="load":
     shot=Image.open(out/(scenario+".png")).convert("RGB").crop((int(width*.30),int(height*.20),int(width*.72),int(height*.82)))
     bronze=sum(r>75 and r>1.16*g and g>1.30*b for r,g,b in shot.getdata())
     assert bronze>300,(scenario,"native dwarf invisible",bronze)
  for token in ("DWARF_MOTION_LOAD","DWARF_MOTION_CONTACT","DWARF_MOTION_RECOVERY"):
   selected=[x for x in logs if token in x];assert len(selected)==3,selected
   print(token,selected,flush=True)
  page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)","dwarf-motion-shield-chain")
  wait_marker("DWARF_MOTION_CHAIN_PASS 0->1->2 missed hp=100",120)
  # Actual engine canvas recording of the controlled native overhead slam.
  page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)","dwarf-motion-slam-video-setup")
  wait_marker("SKYPORT_LOCAL_QA_OK dwarf-motion-slam-video-setup",120)
  page.evaluate("""() => {const canvas=[...document.querySelectorAll('canvas')].sort((a,b)=>b.width*b.height-a.width*a.height)[0];
    const stream=canvas.captureStream(30),chunks=[];const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8',videoBitsPerSecond:3500000});
    recorder.ondataavailable=e=>{if(e.data.size)chunks.push(e.data)};window.dwarfClip={recorder,stream,chunks};recorder.start(100);}""")
  for i in range(42):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)","dwarf-motion-slam-video-step")
   page.wait_for_timeout(45)
  import base64
  captured=page.evaluate("""() => new Promise(resolve=>{const {recorder,stream,chunks}=window.dwarfClip;
    recorder.onstop=()=>{stream.getTracks().forEach(x=>x.stop());const r=new FileReader();r.onload=()=>resolve(r.result.split(',')[1]);r.readAsDataURL(new Blob(chunks,{type:'video/webm'}));};recorder.stop();})""")
  (out/"dwarf-slam-actual.webm").write_bytes(base64.b64decode(captured))
  assert any("DWARF_MOTION_VIDEO_CONTACT mode=2 hp=83" in x for x in logs),"actual slam clip lacked resolved strike"
  for scenario in ("mine-feet-measure","mine-feet-preview-off","mine-feet-preview-on"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,180)
   page.wait_for_timeout(500);page.screenshot(path=str(out/(scenario+".png")))
  foot_measure=[x for x in logs if "MINE_FOOT_MEASURE" in x]
  foot_preview=[x for x in logs if "MINE_FOOT_PREVIEW" in x]
  assert len(foot_measure)==1 and len(foot_preview)==2, (foot_measure,foot_preview)
  assert foot_preview[0].split(" position=")[-1]==foot_preview[1].split(" position=")[-1],foot_preview
  print("ACTUAL MINE FOOT CONTACT",foot_measure[0],foot_preview,flush=True)
  mine_spin=os.environ.get("SKYPORT_QA_MINE_UNDERTOW")=="1"
  for scenario in ("mine-run-spin-entry" if mine_spin else "mine-run-entry","mine-run-ground-original","mine-run-ground-refined","mine-run-contacts-off","mine-run-contacts-on","mine-run-middle","mine-prop-supply","mine-run-boss","mine-prop-support","mine-run-payout"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,180)
   page.wait_for_timeout(500);page.screenshot(path=str(out/(scenario+".png")))
  if mine_spin:
   evidence=[x for x in logs if "MINE_CONTINUOUS_UNDERTOW_PASS" in x];assert evidence,"equipped Undertow did not damage enemies in a complete run"
   print("ACTUAL FULL MINE WITH UNDERTOW",evidence,flush=True)
  contact_frames=[x for x in logs if "MINE_CONTACT_FRAME" in x]
  assert len(contact_frames)==2 and contact_frames[0].split(" position=")[-1]==contact_frames[1].split(" position=")[-1],contact_frames
  assert any("MINE_CONTACT_AIRBORNE_PASS" in x for x in logs)
  assert all(any(f"MINE_CONTACT_BOSS_PASS stage={stage}" in x for x in logs) for stage in (2,3))
  from PIL import ImageChops, ImageStat
  off=Image.open(out/"mine-run-contacts-off.png").convert("RGB")
  on=Image.open(out/"mine-run-contacts-on.png").convert("RGB")
  d=ImageChops.difference(off,on).convert("L")
  count=sum(d.histogram()[5:])
  # Identical pose and camera; actual shadow pixels should change, not the whole world.
  assert 40<count<width*height*.16,(count,d.getbbox())
  assert ImageStat.Stat(on.convert("L")).mean[0]<ImageStat.Stat(off.convert("L")).mean[0],count
  print("ACTUAL MINE CONTACT COMPARISON",count,d.getbbox(),flush=True)
  # The QA switches only floor texture/mode without advancing the scene.
  # The reference crop is deliberately clear of character, rails and HUD.
  ground_frames=[x for x in logs if "MINE_GROUND_FRAME" in x]
  assert len(ground_frames)==2 and ground_frames[0].split(" position=")[-1]==ground_frames[1].split(" position=")[-1],ground_frames
  ground_metrics={}
  if view=="844x390":
   from PIL import ImageChops, ImageStat
   original=Image.open(out/"mine-run-ground-original.png").convert("RGB")
   refined=Image.open(out/"mine-run-ground-refined.png").convert("RGB")
   a,b=(im.crop((120,265,370,376)).convert("L") for im in (original,refined))
   ground_metrics={"old_luma":ImageStat.Stat(a).mean[0],"new_luma":ImageStat.Stat(b).mean[0],"old_detail":ImageStat.Stat(a).stddev[0],"new_detail":ImageStat.Stat(b).stddev[0],"rock_control_difference":sum(ImageStat.Stat(ImageChops.difference(original.crop((740,58,830,135)),refined.crop((740,58,830,135)))).mean)/3}
   assert 4<ground_metrics["new_luma"]-ground_metrics["old_luma"]<35 and ground_metrics["new_detail"]>ground_metrics["old_detail"]*1.5 and ground_metrics["rock_control_difference"]<1,ground_metrics
   print("ACTUAL MINE GROUND COMPARISON",ground_metrics,flush=True)
  # Real commerce continuation after the continuous fixture. No post-payout
  # state injection or teleport. Actual HUD taps select the original route;
  # checking mode freezes Update, so the QA ticks the collision-checked walker.
  wait_marker("MINE_COMMISSION_GUIDE_READY",120)
  # checking mode freezes the Update that normally applies device safe
  # insets; match the actual QA IMGUI transform (as capital guide above).
  # Ordinary guest tests apply the true window.skyInsets separately.
  l=t=0;cscale=min(width/1180,height/720);W=width/cscale;H=height/cscale
  # QA freezes Update, so IMGUI clicks use the same mouse input as the
  # existing capital guide fixture. The ordinary guest suite uses real touch.
  def ctap(x,y):
   page.mouse.click(round(l+x*cscale),round(t+y*cscale));page.wait_for_timeout(400)
  def cstep(step,cash,tide=0):wait_marker(f"PROGRESSION_QA {step} cash={cash:.2f} jobs=0 parcel=False weapon=1 tide={tide}",90)
  def cshot(name):page.wait_for_timeout(700);page.screenshot(path=str(out/(name+".png")))
  cshot("mine-commission-guide")
  ctap(88,305);page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','mine-commission-walk-smith')");wait_marker("MINE_COMMERCIAL_ROUTE_PASS smith",90);cstep("arrive-smith",21);ctap(W/2,H-180);cstep("open-smith",21);cshot("mine-commission-smith")
  ctap(W/2,H/2+167);cstep("mine-commission",39);cshot("mine-commission-reward")
  ctap(W/2,H/2+167);cstep("mine-commission-denied",39)
  ctap(W/2+249,H/2-221);ctap(88,305);page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','mine-commission-walk-gear')");wait_marker("MINE_COMMERCIAL_ROUTE_PASS gear",90);cstep("arrive-gear",39);ctap(W/2,H-180);cstep("open-gear",39)
  ctap(W/2,H/2-1);cstep("skill-trained",4,1);cshot("mine-commission-trained")
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','mine-commission-growth-verified')")
  wait_marker("MINE_COMMERCIAL_LOOP_PASS",90)
  for scenario in ("tide-range-earned","tide-earned-exit"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario);wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120);cshot(scenario)
  assert any("TIDE_BASE_RANGE_MISS_PASS" in x for x in logs)
  assert any("TIDE_EARNED_RANGE_PASS tide-range-earned" in x for x in logs)
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','mine-prop-break')")
  wait_marker("SKYPORT_LOCAL_QA_OK mine-prop-break",120);cshot("mine-prop-break")
  for token in ("MINE_CONTINUOUS_STAGE 1->2","MINE_CONTINUOUS_STAGE 2->3","MINE_CONTINUOUS_ARMOR","MINE_CONTINUOUS_PAYOUT","MINE_NATIVE_SUPPLY_PASS","MINE_CRYSTAL_OPTICAL_PASS groups=5","MINE_COMMERCIAL_LOOP_PASS","MINE_NATIVE_SUPPORT_PASS","MINE_SUPPORT_LAMP_BREAK_PASS controlled actual charge"):
   assert any(token in x for x in logs),token
  assert not any("MissingReferenceException" in x for x in logs),"destroyed shadow renderer regression"
  assert not errors,errors
  # Same fixed source-author camera and same light direction. A pixel change
  # proves the runtime shader actually receives occlusion, not only that a
  # renderer checkbox was set. Exclude outer HUD-heavy regions.
  off=Image.open(out/"merchant-shadow-off.png").convert("L");on=Image.open(out/"merchant-shadow-on.png").convert("L")
  assert off.size==on.size,(off.size,on.size)
  w,h=off.size;box=(int(w*.18),int(h*.15),int(w*.78),int(h*.96))
  delta=[a-b for a,b in zip(off.crop(box).tobytes(),on.crop(box).tobytes())]
  shadow_metrics={"mean_luma_darkening":sum(delta)/len(delta),"strong_darkened_fraction":sum(d>=12 for d in delta)/len(delta),"region":box}
  assert shadow_metrics["mean_luma_darkening"]>.5 and shadow_metrics["strong_darkened_fraction"]>.01,shadow_metrics
  print("Actual merchant shadow pixels",shadow_metrics,flush=True)
  # Same actual game camera, compare original runtime fallback with baked
  # Cycles atlas. A loaded texture alone is not visual proof.
  baked=Image.open(out/"merchant-baked.png").convert("RGB");fallback=Image.open(out/"merchant-shadow-on.png").convert("RGB")
  assert baked.size==fallback.size==off.size
  diffs=[abs(a-b) for a,b in zip(baked.crop(box).tobytes(),fallback.crop(box).tobytes())]
  bake_metrics={"mean_absolute_channel_difference":sum(diffs)/len(diffs),"channels_changed_at_least_12":sum(d>=12 for d in diffs)/len(diffs),"region":box}
  assert bake_metrics["mean_absolute_channel_difference"]>2 and bake_metrics["channels_changed_at_least_12"]>.05,bake_metrics
  print("Actual Cycles atlas pixel difference",bake_metrics,flush=True)
  (out/"result.json").write_text(json.dumps({"passed":True,"revision":revision,"viewport":view+" touch desktop Chrome (not iPhone)","shadow_metrics":shadow_metrics,"bake_metrics":bake_metrics,"dusk_metrics":dusk_metrics,"tree_metrics":tree_metrics,"garden_metrics":garden_metrics,"lampbody_metrics":lampbody_metrics,"lamp_metrics":lamp_metrics,"paving_metrics":paving_metrics,"masonry_metrics":masonry_metrics,"ground_metrics":ground_metrics,"logs":logs,"errors":errors},ensure_ascii=False,indent=2),encoding="utf8")
  browser.close()
  print("FULL MOBILE WEBGL QA PASSED",flush=True)
except Exception as e:
 (out/"failure.json").write_text(json.dumps({"error":str(e),"logs":logs},ensure_ascii=False,indent=2),encoding="utf8")
 raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
