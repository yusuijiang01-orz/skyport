"""Fast offline preview of actual Unity editor scene. No full player/WebGL build.
Usage: python tools/playtest/fast_preview.py render --scenes merchant-baked,crawler-detail,tide-skill
       python tools/playtest/fast_preview.py serve
Loopback only; actual captures are not interactive WebGL gameplay or mobile QA.
"""
import argparse,datetime as dt,json,os,pathlib,re,subprocess,time
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
from urllib.parse import urlsplit
from PIL import Image
root=pathlib.Path(__file__).resolve().parents[2]
out=root/'LocalPreviewQA'/'FastPreview';out.mkdir(parents=True,exist_ok=True)
html="""<!doctype html><html lang=zh-CN><head><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>浮空港 · 后台预览</title><style>body{background:#101921;color:#e6edf0;font:16px system-ui,sans-serif;margin:0}header{padding:25px max(22px,5vw);border-bottom:1px solid #334953}h1{font-weight:500;margin:0 0 6px;font-size:26px}p{color:#a1b8be;margin:8px 0}main{padding:20px max(22px,5vw);display:grid;gap:22px}figure{margin:0}img{width:100%;display:block;max-height:71vh;object-fit:contain;background:#0a1116}figcaption{font-size:14px;color:#a6c0c5;padding:9px 0}#status{color:#86dacc}small{color:#a1b8be}</style></head><body><header><h1>浮空港 · 后台预览</h1><p id=status>等待最新编辑器画面…</p><p><a style='color:#86dacc' href='/desktop.html'>查看独立后台桌面上的 Unity 窗口</a></p><small>真实 Unity 编辑器相机画面，自动刷新。此页不是可操作游戏，也不代表正式线上版本。画面不含 HUD。</small></header><main id=frames></main><script>let current='';async function refresh(){try{let r=await fetch('/latest.json',{cache:'no-store'});if(!r.ok)return;let d=await r.json();if(d.run===current)return;current=d.run;document.getElementById('status').textContent='最新完成：'+new Date(d.completed_at).toLocaleString()+' · '+d.seconds+' 秒';let e=document.getElementById('frames');e.replaceChildren();for(let v of d.frames){let f=document.createElement('figure'),i=document.createElement('img'),c=document.createElement('figcaption');i.src=v.path;c.textContent=v.scene;f.append(i,c);e.append(f)}}catch(e){}}refresh();setInterval(refresh,2000)</script></body></html>"""
(out/'index.html').write_text(html,encoding='utf8')
desktop_html="""<!doctype html><html lang=zh-CN><head><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>浮空港 · 后台桌面</title><style>body{margin:0;background:#15181c;color:#e8ebed;font:15px system-ui,sans-serif}header{padding:15px 22px;border-bottom:1px solid #42484c;display:flex;flex-wrap:wrap;justify-content:space-between;gap:8px}h1{font-size:19px;font-weight:500;margin:0}a{color:#9bd6e1}#status{color:#9bd6e1}#screen{width:100%;display:block;max-height:89vh;object-fit:contain;background:#0b0d0f}small{color:#aeb7bd;display:block;padding:9px 22px}</style></head><body><header><h1>设计-小韩 · 独立后台桌面</h1><span id=status>等待后台 Unity 编辑器…</span><a href="/">游戏相机预览</a></header><img id=screen alt="当前独立桌面上的 Unity 窗口"><small>只读镜像：真实 Win32 后台桌面所属 Unity 窗口。没有桌面任务栏；不抓取你的前台桌面，也不会共享鼠标键盘。关闭后显示上一次实际窗口。</small><script>let last='';async function refresh(){try{let r=await fetch('/desktop-live.json',{cache:'no-store'});if(!r.ok)return;let d=await r.json();let stamp=d.captured_at;document.getElementById('status').textContent=(d.running?'后台运行中':'后台窗口已关闭 · 最后画面')+' · '+new Date(stamp).toLocaleTimeString()+' · '+d.title;if(last!==stamp){last=stamp;document.getElementById('screen').src='/desktop-live.png?t='+encodeURIComponent(stamp)}}catch(e){}}refresh();setInterval(refresh,500)</script></body></html>"""
(out/'desktop.html').write_text(desktop_html,encoding='utf8')

def render(scenes,separate_desktop=False,mirror_window=False,hold_seconds=0):
 names=[x.strip() for x in scenes.split(',')];assert names and all(re.fullmatch(r'[a-z0-9-]{1,48}',n) for n in names)
 run='run-'+dt.datetime.now().strftime('%Y%m%d-%H%M%S');d=out/run;d.mkdir()
 env=os.environ.copy();env['SKYPORT_FAST_OUTPUT']=str(d);env['SKYPORT_FAST_SCENES']=','.join(names);env['SKYPORT_FAST_HOLD_SECONDS']=str(max(0,min(120,hold_seconds)))
 unity=pathlib.Path(env.get('SKYPORT_UNITY_EXE',r'E:\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'));assert unity.is_file()
 started=time.monotonic();log=d/'editor.log'
 cmd=[str(unity),'-batchmode','-job-worker-count','3','-projectPath',str(root/'SkyportUnity'),'-executeMethod','SkyportFastPreview.Run','-skyportFastPreview','-screen-width','1280','-screen-height','720','-logFile',str(log)]
 kw={}
 if os.name=='nt':
  si=subprocess.STARTUPINFO();si.dwFlags|=subprocess.STARTF_USESHOWWINDOW;si.wShowWindow=subprocess.SW_HIDE
  kw={'startupinfo':si,'creationflags':subprocess.BELOW_NORMAL_PRIORITY_CLASS|subprocess.CREATE_NO_WINDOW}
 desktop=None
 if separate_desktop:
  if os.name!='nt':raise RuntimeError("Separate Win32 desktop requires Windows")
  from windows_preview_desktop import run_preview
  env["SKYPORT_DESKTOP_MIRROR"]=str(out) if mirror_window else ""
  desktop=run_preview(cmd,env)
 else:subprocess.run(cmd,check=True,timeout=220,env=env,**kw)
 assert (d/'result.txt').read_text().startswith('PASS ')
 if desktop is not None:
  assert "SKYPORT_FAST_EDITOR_DESKTOP "+desktop["desktop"] in log.read_text(encoding="utf8",errors="replace"),"Unity editor did not self-verify its desktop"
  desktop["unity_self_verified"]=True
 frames=[]
 for n in names:
  f=d/(n+'.png');im=Image.open(f).convert('RGB');assert im.size==(1280,720)
  rgb=im.getextrema();assert max(x[1]-x[0] for x in rgb)>70 and len(im.getcolors(maxcolors=1280*720) or [])>100,"blank/not textured actual frame"
  frames.append({'scene':n,'path':f'/{run}/{n}.png','bytes':f.stat().st_size})
 manifest={'run':run,'completed_at':dt.datetime.now(dt.timezone.utc).isoformat(),'seconds':round(time.monotonic()-started,1),'frames':frames,'mode':'actual editor camera, offline isolated QA, no HUD or WebGL compilation','separate_desktop':desktop}
 temp=out/(run+'.tmp.json');temp.write_text(json.dumps(manifest,ensure_ascii=False),encoding='utf8');os.replace(temp,out/'latest.json')
 print('FAST_PREVIEW_PASS',json.dumps(manifest,ensure_ascii=False),flush=True)
 # Opt-in on the user's host; only validated game captures, never desktop mirror.
 try:
  from publish_test_preview import publish_latest,PUBLIC
  if (PUBLIC/'public-enabled.json').is_file():publish_latest()
 except Exception as e:print('GAME_ONLY_PREVIEW_WARNING',str(e),flush=True)
class Handler(SimpleHTTPRequestHandler):
 def __init__(self,*args,**kwargs):super().__init__(*args,directory=str(out),**kwargs)
 def do_GET(self):
  # No file-system browsing/logs; only the public-to-owner local preview page
  # and validated images. Bind to loopback, NEVER publish or expose the port.
  path=urlsplit(self.path).path
  if path not in ('/','/index.html','/latest.json','/desktop.html','/desktop-live.json','/desktop-live.png') and not re.fullmatch(r'/run-\d{8}-\d{6}/[a-z0-9-]{1,48}\.png',path):
   self.send_error(404);return
  super().do_GET()
 def end_headers(self):self.send_header('Cache-Control','no-store');super().end_headers()
if __name__=='__main__':
 ap=argparse.ArgumentParser();sub=ap.add_subparsers(dest='cmd',required=True)
 s=sub.add_parser('render');s.add_argument('--scenes',default='merchant-baked,crawler-detail,tide-skill');s.add_argument('--separate-desktop',action='store_true');s.add_argument('--mirror-window',action='store_true');s.add_argument('--hold-seconds',type=int,default=0)
 sub.add_parser('serve');args=ap.parse_args()
 if args.cmd=='render':render(args.scenes,args.separate_desktop,args.mirror_window,args.hold_seconds)
 else:
  print('Fast preview http://127.0.0.1:18785/',flush=True)
  ThreadingHTTPServer(('127.0.0.1',18785),Handler).serve_forever()
