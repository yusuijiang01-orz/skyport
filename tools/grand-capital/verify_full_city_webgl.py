import pathlib, os, shutil, subprocess, time, json, urllib.request, re
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2]
tag=os.environ.get("SKYPORT_QA_TAG","")
assert not tag or re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",tag),"Invalid local QA tag"
suffix="-"+tag if tag else ""
out=root/"LocalPreviewQA"/("MobileBrowser"+suffix);out.mkdir(parents=True,exist_ok=True)
build=root/("MobilePreviewQA"+suffix)/"MioWeb"
assert (build/"Build"/"MioWeb.data").stat().st_size>500000
server=root/"LocalPreviewQA"/("MobileServer"+suffix)
assert not server.exists(), "Use new isolated QA directory to preserve old test evidence"
server.mkdir(parents=True)
for f in (root/"server").iterdir():
 if f.is_file() and f.suffix in (".mjs",".js",".html",".png",".jpg",".txt",".json"):
  shutil.copy2(f,server/f.name)
# Use exact real town customization, only copy non-player configuration.
shutil.copy2(root.parent/"站点"/"town.json",server/"town.json")
shutil.copytree(build,server/"MioWeb")
f=server/"mobile.mjs";s=f.read_text(encoding="utf8")
src="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779"
assert src in s;f.write_text(s.replace(src,"18781"),encoding="utf8")
# Port 18780 is an existing user's preview process, leave it untouched.
# Intercept only browser's local test origin and forward to the independent
# 18781 copy: no request uses the existing preview or production real DB.
proc=subprocess.Popen(["node","mobile.mjs","--bundle-preview"],cwd=server,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[]
try:
 revision=None
 for _ in range(90):
  try:
   r=urllib.request.urlopen("http://127.0.0.1:18781/",timeout=2);revision=r.headers["X-Skyport"];r.close();break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.5)
 assert revision, "isolated QA server not ready"
 print("QA server revision",revision,flush=True)
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r"C:\Program Files\Google\Chrome\Application\chrome.exe",headless=True,args=["--use-angle=d3d11","--enable-webgl","--disable-web-security=false","--disable-background-timer-throttling"])
  ctx=browser.new_context(viewport={"width":844,"height":390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();errors=[]
  page.on("console",lambda m:logs.append(m.text))
  page.on("pageerror",lambda e:errors.append(str(e)))
  def route_proxy(route):
   url=route.request.url
   assert url.startswith("http://127.0.0.1:18780/")
   response=route.fetch(url=url.replace("127.0.0.1:18780","127.0.0.1:18781",1),timeout=180000)
   route.fulfill(response=response)
  page.route("http://127.0.0.1:18780/**",route_proxy)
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
  page.evaluate("window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA','full-capital')")
  wait_marker("SKYPORT_LOCAL_QA_OK full-capital",180)
  assert any("FULL_MOBILE_QA_PASS" in s for s in logs)
  assert any("CAPITAL_SKYLINE_FRAMING_PASS" in s for s in logs)
  for token in ("FULL_MOBILE_REACHED merchant aisle","FULL_MOBILE_REACHED guild reception","FULL_MOBILE_REACHED cathedral interior","FULL_MOBILE_REACHED mine"):
   assert any(token in s for s in logs),token
  page.wait_for_timeout(1500)
  page.screenshot(path=str(out/"mobile-capital-hud.png"),animations="disabled")
  # Observe original boss mesh in same isolated browser, not only offline desktop.
  for scenario in ("dwarf","beast","tide-skill"):
   page.evaluate("(n)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',n)",scenario)
   wait_marker("SKYPORT_LOCAL_QA_OK "+scenario,120)
   page.wait_for_timeout(700);page.screenshot(path=str(out/(scenario+".png")))
  assert not errors,errors
  (out/"result.json").write_text(json.dumps({"passed":True,"revision":revision,"viewport":"844x390 touch desktop Chrome (not iPhone)","logs":logs,"errors":errors},ensure_ascii=False,indent=2),encoding="utf8")
  browser.close()
  print("FULL MOBILE WEBGL QA PASSED",flush=True)
except Exception as e:
 (out/"failure.json").write_text(json.dumps({"error":str(e),"logs":logs},ensure_ascii=False,indent=2),encoding="utf8")
 raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
