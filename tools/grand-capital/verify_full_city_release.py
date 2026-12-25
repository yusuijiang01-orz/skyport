import pathlib, os, shutil, subprocess, time, json, urllib.request
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];out=root/"LocalPreviewQA"/"MobileReleaseSmoke";out.mkdir(parents=True,exist_ok=True)
build=root/"MobileRelease"/"MioWeb"/"Build"
assert all((build/f"MioWeb.{ext}").is_file() and (build/f"MioWeb.{ext}").stat().st_size>20000 for ext in ("data","wasm","loader.js","framework.js"))
srv=root/"LocalPreviewQA"/"MobileReleaseServer"; assert not srv.exists()
srv.mkdir(parents=True)
for f in (root/"server").iterdir():
 if f.is_file() and f.suffix in (".mjs",".js",".html",".png",".jpg",".txt",".json"):shutil.copy2(f,srv/f.name)
shutil.copy2(root.parent/"站点"/"town.json",srv/"town.json")
shutil.copytree(root/"MobileRelease"/"MioWeb",srv/"MioWeb")
f=srv/"mobile.mjs";s=f.read_text(encoding="utf8");src="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779";assert src in s;f.write_text(s.replace(src,"18782"),encoding="utf8")
proc=subprocess.Popen(["node","mobile.mjs","--bundle-preview"],cwd=srv,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
try:
 rev=None
 for i in range(100):
  try:
   with urllib.request.urlopen("http://127.0.0.1:18782/",timeout=2) as r:rev=r.headers["X-Skyport"]
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError(proc.stdout.read())
   time.sleep(.5)
 assert rev
 for ext in ("data","wasm","loader.js","framework.js"):
  req=urllib.request.Request(f"http://127.0.0.1:18782/Build/MioWeb.{ext}?v={rev}",method="HEAD")
  with urllib.request.urlopen(req,timeout=10) as r:assert r.status==200 and r.headers["X-Skyport"]==rev
 print("Release assets revision",rev,flush=True)
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r"C:\Program Files\Google\Chrome\Application\chrome.exe",headless=True,args=["--use-angle=d3d11","--enable-webgl"])
  ctx=browser.new_context(viewport={"width":844,"height":390},device_scale_factor=1,has_touch=True,is_mobile=True)
  page=ctx.new_page();errors=[];logs=[];page.on("pageerror",lambda e:errors.append(str(e)));page.on("console",lambda m:logs.append(m.text))
  response=page.goto("http://127.0.0.1:18782/",wait_until="domcontentloaded",timeout=60000);assert response.headers["x-skyport"]==rev
  page.locator("#quickGuest").click(timeout=30000)
  page.wait_for_function("!!window.instance",timeout=240000)
  page.wait_for_timeout(2500)
  assert not errors,errors
  page.screenshot(path=str(out/"release-normal-guest.png"))
  (out/"result.json").write_text(json.dumps({"passed":True,"revision":rev,"errors":errors,"logs":logs,"normalGuest":True},ensure_ascii=False,indent=2),encoding="utf8")
  browser.close()
 print("PRODUCTION_ARTIFACT_SMOKE_PASS",rev)
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
