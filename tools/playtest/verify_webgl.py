"""Actual isolated Unity browser visual acceptance. Requires real build artifact.
Usage: python verify_webgl.py /path/to/preview-bundle /path/to/output
Optional BROWSER_BIN points to installed Chromium. No fake build assets allowed.
"""
import json, os, re, shutil, subprocess, sys, tempfile
from pathlib import Path
from playwright.sync_api import sync_playwright
bundle=Path(sys.argv[1]).resolve();output=Path(sys.argv[2]).resolve();output.mkdir(parents=True,exist_ok=True)
meta=bundle/'BUILD-INFO.txt'
assert meta.is_file(),"Missing verified build manifest"
info=meta.read_text();assert re.search(r"Git commit: [0-9a-f]{40}",info)
revision=re.search(r"X-Skyport content revision: ([0-9a-f]{12})",info)[1]
build=bundle/'server'/'MioWeb'/'Build'
for ext in ("data","wasm"):
 assert (build/f"MioWeb.{ext}").stat().st_size>500000,"Not a real Unity build"
with tempfile.TemporaryDirectory(prefix="skyport-webgl-qa-") as tmp:
 root=Path(tmp)/"bundle";shutil.copytree(bundle,root,ignore=shutil.ignore_patterns("*.sqlite","*.sqlite-wal","*.sqlite-shm"))
 server=root/"server";proc=subprocess.Popen(["node","mobile.mjs","--bundle-preview"],cwd=server,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
 try:
  assert proc.stdout.readline().strip()=="Mio "+revision,"Bundle differs from manifest or server not started"
  with sync_playwright() as pw:
   browser=pw.chromium.launch(executable_path=os.environ.get("BROWSER_BIN"),headless=True,args=["--no-sandbox","--disable-dev-shm-usage","--use-angle=swiftshader","--enable-unsafe-swiftshader"])
   ctx=browser.new_context(viewport={"width":1280,"height":720},device_scale_factor=1,has_touch=True)
   page=ctx.new_page();logs=[];errors=[]
   page.on("console",lambda m:logs.append(m.text))
   page.on("pageerror",lambda e:errors.append(str(e)))
   url="http://127.0.0.1:18780/?skyportQA=1"
   response=page.goto(url,wait_until="domcontentloaded")
   assert response.headers["x-skyport"]==revision
   page.locator("#quickGuest").click()
   page.wait_for_function("!!window.instance",timeout=180000)
   def wait_log(marker):
    for step in range(120):
     if any("SKYPORT_LOCAL_QA_FAIL" in s for s in logs):raise AssertionError([s for s in logs if "SKYPORT_LOCAL_QA_FAIL" in s])
     if any(marker in s for s in logs):return
     page.wait_for_timeout(250)
    raise AssertionError("missing QA marker: "+marker+"; recent log: "+str(logs[-12:]))
   wait_log("SKYPORT_LOCAL_QA_READY")
   def scenario(name,screen):
    page.evaluate("(name)=>window.instance.SendMessage('Skyport • Mountain Pass','LocalPreviewQA',name)",name)
    wait_log("SKYPORT_LOCAL_QA_OK "+name)
    page.wait_for_timeout(500)
    page.screenshot(path=str(output/screen),animations="disabled")
   scenario("town","01-town.png")
   scenario("guild","01b-adventurer-guild.png")
   scenario("capital","01c-capital-central-portal.png")
   scenario("capital-mine","01d-capital-mine-entry.png")
   scenario("capital-rune","01e-capital-rune-tower.png")
   scenario("capital-angel","01f-capital-angel-sanctuary.png")
   scenario("capital-academy","01g-capital-magic-academy.png")
   scenario("dwarf","02-dwarf-elite.png")
   scenario("beast","03-quartz-beast.png")
   scenario("beast-impact","03b-armored-contact-fx.png")
   scenario("tide-skill","03c-tide-active-skill.png")
   scenario("gear","04-weapon-shop.png")
   # Actual in-game Unity GUI pointer interaction at the existing shop row.
   page.mouse.click(640,275)
   page.wait_for_timeout(300)
   scenario("gear-check","05-weapon-equipped.png")
   page.mouse.click(640,359)
   page.wait_for_timeout(300)
   scenario("training-check","05b-tide-trained.png")
   scenario("tide-trained","05c-trained-tide-actual-cast.png")
   scenario("duel-test","06-logic-test-result.png")
   assert not errors,errors
   assert not any("Town landmark " in s and "fallback" in s or "Missing MineBosses/" in s or "Natural mine unavailable" in s or "CAPITAL_NEAR_FAILED" in s or "CAPITAL_LANDMARK_FX_UNAVAILABLE" in s for s in logs),logs[-40:]
   (output/"QA-RESULT.json").write_text(json.dumps({"build":info,"tested":"actual WebGL canvas; isolated guest; automated visual stage selection and real GUI upgrade; not a human playthrough","logs":logs,"passed":True},ensure_ascii=False,indent=2))
   browser.close()
 finally:
  if proc.poll() is None:proc.terminate();proc.wait(timeout=5)
