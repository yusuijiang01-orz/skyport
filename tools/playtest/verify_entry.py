from pathlib import Path
import shutil,tempfile,subprocess,time,os,urllib.request,sys
from playwright.sync_api import sync_playwright
src=Path(__file__).resolve().parents[2]/'server'
out=Path(os.environ.get('SKYPORT_SCREENSHOTS',tempfile.gettempdir()))
out.mkdir(parents=True,exist_ok=True)
with tempfile.TemporaryDirectory(prefix='skyport-ui-') as tmp:
 root=Path(tmp);server=root/'server';server.mkdir()
 for f in src.iterdir():
  if f.is_file() and f.suffix in {'.mjs','.html','.js','.png','.jpg','.json','.txt'}:shutil.copy2(f,server/f.name)
 build=server/'MioWeb'/'Build';build.mkdir(parents=True)
 for ext in ['loader.js','framework.js','data','wasm']:(build/f'MioWeb.{ext}').write_text("function createUnityInstance(){return Promise.reject(new Error('Fixture: no Unity runtime'));}" if ext=='loader.js' else 'fixture')
 child=subprocess.Popen(['node','mobile.mjs','--bundle-preview'],cwd=server,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
 try:
  assert child.stdout.readline().startswith('Mio '), 'Fixture failed to bind; check port 18780'
  url='http://127.0.0.1:18780/'
  with sync_playwright() as pw:
   browser=pw.chromium.launch(executable_path=os.environ.get('BROWSER_BIN'),headless=True,args=['--no-sandbox','--disable-dev-shm-usage'],env={**os.environ,'HOME':'/tmp','XDG_CACHE_HOME':'/tmp'})
   for width,height in [(844,390),(1280,720),(390,844),(667,375)]:
    ctx=browser.new_context(viewport={'width':width,'height':height},device_scale_factor=1,has_touch=width<1000)
    page=ctx.new_page();errs=[];page.on('pageerror',lambda e:errs.append(str(e)))
    page.goto(url,wait_until='networkidle')
    assert page.locator('#quickGuest').is_visible() and page.locator('#quickGuest').is_enabled()
    assert not page.locator('#handle').is_visible()
    for selector in ['#auth','#quickGuest','#accountEntry','.title-wordmark','#gate header']:
     loc=page.locator(selector)
     if loc.is_visible():
      b=loc.bounding_box();assert b['x']>=-1 and b['y']>=-1 and b['x']+b['width']<=width+1 and b['y']+b['height']<=height+1,(width,selector,b)
    page.screenshot(path=str(out/f'浮空港-标题重设计-{width}x{height}.png'),animations='disabled')
    page.locator('#accountEntry').click();assert page.locator('#handle').is_visible()
    page.locator('#auth [data-mode=register]').click();assert page.locator('#secret').get_attribute('autocomplete')=='new-password'
    page.locator('#auth [data-mode=find]').click();assert page.locator('#recovery').is_visible() and not page.locator('#secret').is_visible()
    page.locator('#toWelcome').click();assert page.locator('#quickGuest').is_visible()
    if width==844:
     page.locator('#accountEntry').click();page.screenshot(path=str(out/'浮空港-标题重设计-账号-844x390.png'),animations='disabled')
     page.locator('#toWelcome').click()
     page.route('**/api/me',lambda route:route.abort())
     page.reload(wait_until='networkidle');assert page.locator('#quickGuest').is_enabled()
     requests=[]
     page.on('request',lambda r:requests.append(r.url) if '/Build/MioWeb.loader.js' in r.url else None)
     page.locator('#quickGuest').click();page.locator('#retryLoad').wait_for(state='visible')
     assert not page.locator('#gate').is_visible() and len(requests)==1
    assert not errs,errs
    print('PASS',width,height,'responsive bounds, guest visible, login/register/recovery, return')
    ctx.close()
   browser.close()
 finally:
  child.terminate();child.wait(timeout=5)
