"""Real login, server JSON save, logout/login and location resume, isolated local
test account only. Uses normal gameplay (no LocalPreviewQA fixture or save injection).
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket,uuid,math
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];tag=os.environ["SKYPORT_QA_TAG"];run=os.environ.get("SKYPORT_QA_RUN","")
assert re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",tag) and (not run or re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",run))
release=os.environ.get("SKYPORT_FINAL_RELEASE")=="1"
build=root/("MobileRelease" if release else "MobilePreviewQA-"+tag)/"MioWeb";assert (build/"Build/MioWeb.data").stat().st_size>500000
out=root/"LocalPreviewQA"/("NormalCheckpoint-"+tag+("-"+run if run else ""));assert not out.exists();out.mkdir(parents=True)
srv=out/"server";srv.mkdir()
for f in (root/"server").iterdir():
 if f.is_file() and f.suffix in (".mjs",".js",".html",".png",".jpg",".txt",".json"):shutil.copy2(f,srv/f.name)
# Copy only the public town settings and original compiled build, never any database.
config_override=os.environ.get("SKYPORT_QA_TOWN_CONFIG")
assert not (release and config_override),"Final release requires the original configured site, not an override"
config_source=pathlib.Path(config_override) if config_override else root.parent/"\u7ad9\u70b9"/"town.json"
assert config_source.is_file(),"explicit QA config missing"
shutil.copy2(config_source,srv/"town.json")
print("QA town config SHA256",__import__("hashlib").sha256((srv/"town.json").read_bytes()).hexdigest(),flush=True)
shutil.copytree(build,srv/"MioWeb")
f=srv/"mobile.mjs";s=f.read_text(encoding="utf8");orig="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert orig in s;f.write_text(s.replace(orig,"18786"),encoding="utf8")
# Restrict only the isolated copied server to this test origin, preserving CSRF.
f=srv/"harbor.mjs";s=f.read_text(encoding="utf8");origin="http://127.0.0.1:18780"
assert origin in s;f.write_text(s.replace(origin,"http://127.0.0.1:18786"),encoding="utf8")
with socket.socket() as sock:sock.bind(("127.0.0.1",18786))
proc=subprocess.Popen(["node","mobile.mjs","--bundle-preview"],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[];bookmarks=[];restores=[]
try:
 revision=None
 for _ in range(100):
  try:
   with urllib.request.urlopen("http://127.0.0.1:18786/",timeout=2) as r:revision=r.headers["X-Skyport"]
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError("private server failed")
   time.sleep(.5)
 assert revision
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r"C:\Program Files\Google\Chrome\Application\chrome.exe",headless=True,args=["--use-angle=d3d11","--enable-webgl"])
  ctx=browser.new_context(viewport={"width":844,"height":390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on("console",lambda m:logs.append(m.text));page.on("pageerror",lambda e:errors.append(str(e)))
  def api_failure(r):
   if "/api/" in r.url and r.status>=400:
    try:logs.append(f"API_ERROR {r.status} {r.url.split('/api/')[-1]} {r.json().get('error','')}")
    except Exception:logs.append(f"API_ERROR {r.status}")
  page.on("response",api_failure)
  url="http://127.0.0.1:18786/";response=page.goto(url,wait_until="domcontentloaded",timeout=60000);assert response.headers["x-skyport"]==revision
  name="qa_travel_"+uuid.uuid4().hex[:6];password="test-"+uuid.uuid4().hex
  def sign_in(register=False):
   page.locator("#accountEntry").click(timeout=30000)
   if register:page.locator("button[data-mode=register]").click()
   page.locator("#handle").fill(name);page.locator("#secret").fill(password)
   assert page.locator("#secret").input_value()==password,"password input changed"
   with page.expect_request(lambda req: req.url.endswith("/api/register" if register else "/api/login")) as req:
    page.locator("#go").click()
   submitted=req.value.post_data_json
   assert submitted.get("password")==password,f"submission password length {len(submitted.get('password',''))}, expected {len(password)}, name length {len(submitted.get('name',''))}"
   if register:
    page.wait_for_function("!document.getElementById('backup').hidden || document.getElementById('notice').classList.contains('err')",timeout=30000)
    assert page.locator("#backup").is_visible(),page.locator("#notice").inner_text()
    page.locator("#go").click()
   page.wait_for_function("!!window.instance",timeout=240000);page.wait_for_timeout(4500)
   assert page.evaluate("port.online"),"local account not logged in"
  def checkpoint(scene,nonarrival=False):
   version=page.evaluate("api('load').then(r=>r.version)")
   page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','CloudFlush')")
   deadline=time.time()+25
   while time.time()<deadline:
    page.wait_for_timeout(1300)
    c=page.evaluate("api('load').then(r=>{let s=JSON.parse(r.save||'{}');return {checkpoint:s.checkpoint,cash:s.cash,version:r.version}})")
    b=c.get("checkpoint")
    if c["version"]>version and b and b.get("schema")==1 and b.get("scene")==scene and (not nonarrival or math.hypot(b["x"],b["z"]+112)>1):
     return c
   raise AssertionError("checkpoint not persisted to isolated server")
  def logout():
   page.evaluate("window.portPanel(3,'')")
   page.locator("#leave").click(timeout=10000);page.wait_for_url(url,timeout=30000)
   page.locator("#accountEntry").wait_for(state="visible",timeout=30000)
  def restore_marker(b,scene):
   if release:
    restored=checkpoint(1 if scene=="harbor" else 2)["checkpoint"]
    assert math.hypot(restored["x"]-b["x"],restored["z"]-b["z"])<.04,(scene,restored,b)
    assert abs(restored["view"]-b["view"])<.1 and abs(restored["facing"]-b["facing"])<.1
    restores.append({"scene":scene,"actual":restored});return
   deadline=time.time()+35
   while time.time()<deadline:
    mark=[m for m in logs if m.startswith("SKYPORT_CHECKPOINT_RESTORED "+scene+" ")]
    if mark:
     parts=mark[-1].split();x,z=float(parts[-2]),float(parts[-1])
     assert math.hypot(x-b["x"],z-b["z"])<.04,(scene,x,z,b)
     restores.append({"scene":scene,"actual":[x,z],"marker":mark[-1].strip()});return
    page.wait_for_timeout(200)
   raise AssertionError("restore marker missing for "+scene)
  sign_in(True)
  assert any('PROLOGUE_STAGE shop' in x for x in logs),logs[-20:]
  width,height=844,390;fractions=page.evaluate('window.skyInsets');l,r,t,b=[fractions[i]*(width if i<2 else height) for i in range(4)]
  scale=min((width-l-r)/1180,(height-t-b)/720)
  page.touchscreen.tap(round(width-r-61*scale),round(t+32*scale));page.wait_for_timeout(800)
  assert any('PROLOGUE_STAGE complete skip' in x for x in logs),logs[-20:]
  town=checkpoint(1);assert math.hypot(town["checkpoint"]["x"],town["checkpoint"]["z"]+53)>5,"harbor never moved"
  bookmarks.append({"harbor":town});page.screenshot(path=str(out/"harbor-before-logout.png"));logout()
  logs.clear();sign_in();assert not any("PROLOGUE_STAGE shop" in x for x in logs),"completed intro replayed";restore_marker(town["checkpoint"],"harbor")
  page.screenshot(path=str(out/"harbor-after-login.png"))
  page.touchscreen.tap(422,187)
  deadline=time.time()+30
  while time.time()<deadline and not any("CAPITAL_FULL_AUTHOR_READY 8 landmarks" in m for m in logs):page.wait_for_timeout(250)
  assert any("CAPITAL_FULL_AUTHOR_READY 8 landmarks" in m for m in logs),"restored dock couldn't enter capital"
  page.wait_for_timeout(1200)
  # Normal Unity keyboard input in mobile viewport; no direct transforms or QA calls.
  page.keyboard.down("w");page.wait_for_timeout(1600);page.keyboard.up("w");page.wait_for_timeout(500)
  city=checkpoint(2,True);assert city["cash"]==town["cash"],"travel changed coins"
  bookmarks.append({"capital":city});page.screenshot(path=str(out/"capital-before-logout.png"));logout()
  logs.clear();sign_in();restore_marker(city["checkpoint"],"capital")
  assert any("CAPITAL_FULL_AUTHOR_READY 8 landmarks" in m for m in logs),"capital restore didn't load full city"
  page.screenshot(path=str(out/"capital-after-login.png"))
  assert not errors,errors
  (out/"result.json").write_text(json.dumps({"passed":True,"revision":revision,"bookmarks":bookmarks,"restores":restores,"release":release,"logs":logs,"errors":errors},ensure_ascii=False,indent=2),encoding="utf8")
  browser.close();print("NORMAL PRIVATE ACCOUNT LOCATION LOGOUT LOGIN PASS",revision,flush=True)
except Exception as e:
 (out/"failure.json").write_text(json.dumps({"error":str(e),"logs":logs,"errors":errors,"bookmarks":bookmarks},ensure_ascii=False,indent=2),encoding="utf8");raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
