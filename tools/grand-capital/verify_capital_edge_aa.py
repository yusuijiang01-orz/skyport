"""Actual isolated WebGL same-camera edge AA comparison, never production data.
Render-only frame intervals (headless desktop GPU, not iPhone gameplay FPS).
"""
import pathlib,os,shutil,subprocess,time,json,urllib.request,re,socket
from PIL import Image
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[2];tag=os.environ["SKYPORT_QA_TAG"];run=os.environ.get("SKYPORT_QA_RUN","")
assert re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",tag) and (not run or re.fullmatch(r"[a-zA-Z0-9_-]{1,48}",run))
dpr=int(os.environ.get("SKYPORT_QA_DPR","1"));assert dpr in (1,2)
width,height=844,390;out=root/"LocalPreviewQA"/("CapitalEdge-"+tag+("-"+run if run else ""));assert not out.exists();out.mkdir(parents=True)
server=out/"server";server.mkdir();build=root/("MobilePreviewQA-"+tag)/"MioWeb";assert (build/"Build/MioWeb.data").stat().st_size>500000
for f in (root/"server").iterdir():
 if f.is_file() and f.suffix in (".mjs",".js",".html",".png",".jpg",".txt",".json"):shutil.copy2(f,server/f.name)
shutil.copy2(root.parent/"\u7ad9\u70b9"/"town.json",server/"town.json");shutil.copytree(build,server/"MioWeb")
f=server/"mobile.mjs";s=f.read_text(encoding="utf8");src="(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779";assert src in s;f.write_text(s.replace(src,"18781"),encoding="utf8")
with socket.socket() as sock:sock.bind(("127.0.0.1",18781))
proc=subprocess.Popen(["node","mobile.mjs","--bundle-preview"],cwd=server,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,creationflags=subprocess.CREATE_NO_WINDOW)
logs=[];errors=[];stats={}
def metrics(a,b):
 a=a.convert("L");b=b.convert("L");w,h=a.size;assert b.size==a.size
 ar,br=a.tobytes(),b.tobytes();ab=[abs(x-y) for x,y in zip(ar,br)]
 # Original high-contrast transitions and their corresponding new differences.
 # A decline is not a quality proof by itself: visually inspect for blur.
 orig=[];new=[];flat=[]
 for y in range(2,h-2):
  for x in range(2,w-2):
   k=y*w+x
   for j in (k+1,k+w):
    v=abs(ar[k]-ar[j]);z=abs(br[k]-br[j]);
    if v>=45:orig.append(v);new.append(z)
   if max(abs(ar[k]-ar[i]) for i in (k-1,k+1,k-w,k+w))<5:flat.append(ab[k])
 return {"mean_luma_difference":sum(ab)/len(ab),"changed_fraction_5":sum(v>=5 for v in ab)/len(ab),"baseline_strong_edges":len(orig),"baseline_edge_mean":sum(orig)/max(1,len(orig)),"new_edge_mean":sum(new)/max(1,len(new)),"flat_mean_change":sum(flat)/max(1,len(flat))}
try:
 rev=None
 for _ in range(100):
  try:
   with urllib.request.urlopen("http://127.0.0.1:18781/",timeout=2) as r:rev=r.headers["X-Skyport"]
   break
  except Exception:
   if proc.poll() is not None:raise RuntimeError("isolated server failed")
   time.sleep(.5)
 assert rev
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=r"C:\Program Files\Google\Chrome\Application\chrome.exe",headless=True,args=["--use-angle=d3d11","--enable-webgl","--disable-background-timer-throttling"])
  ctx=browser.new_context(viewport={"width":width,"height":height},device_scale_factor=dpr,has_touch=True,is_mobile=True)
  page=ctx.new_page();page.on("console",lambda m:logs.append(m.text));page.on("pageerror",lambda e:errors.append(str(e)))
  def proxy(route):
   u=route.request.url;assert u.startswith("http://127.0.0.1:18780/");route.fulfill(response=route.fetch(url=u.replace("127.0.0.1:18780","127.0.0.1:18781",1),timeout=180000))
  page.route("http://127.0.0.1:18780/**",proxy)
  r=page.goto("http://127.0.0.1:18780/?skyportQA=1",wait_until="domcontentloaded",timeout=60000);assert r.headers["x-skyport"]==rev
  page.locator("#quickGuest").click(timeout=30000);page.wait_for_function("!!window.instance",timeout=240000)
  def marker(m,timeout=100):
   deadline=time.time()+timeout
   while time.time()<deadline:
    if any("SKYPORT_LOCAL_QA_FAIL" in x for x in logs):raise AssertionError([x for x in logs if "FAIL" in x][-8:])
    v=[x for x in logs if m in x]
    if v:return v[-1].strip()
    page.wait_for_timeout(200)
   raise AssertionError("missing marker "+m+str(logs[-15:]))
  marker("SKYPORT_LOCAL_QA_READY",180)
  modes=("off","msaa2","msaa4","off-repeat")
  for mode in modes:
   scenario="capital-edge-"+mode
   page.evaluate("n=>window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA',n)",scenario)
   marker("SKYPORT_LOCAL_QA_OK "+scenario)
   m=marker("CAPITAL_EDGE_BENCH "+scenario+" ");stats[mode]={k:v for k,v in re.findall(r"([a-zA-Z0-9_]+)=([^ ]+)",m)}
   stats[mode]["canvas"]=page.evaluate("()=>{let c=document.querySelector('canvas#game'),g=c.getContext('webgl2');return {width:c.width,height:c.height,antialias:g?.getContextAttributes()?.antialias??null,drawingSamples:g?.getParameter(g.SAMPLES)??null}}")
   page.wait_for_timeout(400);page.screenshot(path=str(out/(scenario+".png")),scale="css");print(mode,stats[mode],flush=True)
  assert len({(v["size"],v["canvas"]["width"],v["canvas"]["height"]) for v in stats.values()})==1,stats
  # Same view of facade, windows and roof; exclude outer HUD, trees and sky control.
  box=(int(width*.18),int(height*.13),int(width*.66),int(height*.90));images={m:Image.open(out/("capital-edge-"+m+".png")).convert("RGB").crop(box) for m in modes}
  comparisons={m:metrics(images["off"],images[m]) for m in modes if m!="off"}
  print("EDGE_PIXEL_COMPARISONS",comparisons,flush=True)
  assert comparisons["off-repeat"]["mean_luma_difference"]<1.5,comparisons
  assert comparisons["msaa2"]["new_edge_mean"]<comparisons["msaa2"]["baseline_edge_mean"]*.88,comparisons
  assert comparisons["msaa2"]["flat_mean_change"]<.6,comparisons
  page.evaluate("window.instance.SendMessage('Skyport \u2022 Mountain Pass','LocalPreviewQA','capital-edge-policy')");marker("SKYPORT_LOCAL_QA_OK capital-edge-policy");marker("CAPITAL_EDGE_POLICY_PASS")
  assert not errors,errors
  (out/"result.json").write_text(json.dumps({"passed":True,"revision":rev,"viewport":[width,height],"device_scale":dpr,"stats":stats,"comparisons":comparisons,"box":box,"notes":"render-only Unity frame intervals in desktop Chromium; not iPhone or gameplay benchmark","logs":logs,"errors":errors},indent=2),encoding="utf8")
  browser.close();print("CAPITAL EDGE COMPARISON PASS",rev,flush=True)
except Exception as e:
 (out/"failure.json").write_text(json.dumps({"error":str(e),"logs":logs,"errors":errors,"stats":stats},indent=2),encoding="utf8");raise
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
