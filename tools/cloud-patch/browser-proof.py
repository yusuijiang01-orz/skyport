from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from pathlib import Path
from collections import Counter
from threading import Thread
from urllib.parse import urlparse
import re, json, sys, time
from playwright.sync_api import sync_playwright

root=Path(sys.argv[1]).resolve()
sw=(Path(__file__).parent/'patch-sw.js').read_bytes()
counts=Counter()
class Handler(BaseHTTPRequestHandler):
    protocol_version='HTTP/1.0'
    def log_message(self,*args): pass
    def do_GET(self):
        p=urlparse(self.path).path
        if not re.search(r'/b-[a-f0-9]{64}$',p): print('HTTP',p,flush=True)
        if p=='/':
            body=b'<!doctype html><title>Patch QA only</title>'
            typ='text/html'
        elif p=='/patch-sw.js':
            body=sw; typ='application/javascript'
        else:
            m=re.fullmatch(r'/patch/(room-v1|room-v2)/(manifest\.json|b-[a-f0-9]{64})',p)
            if not m: self.send_error(404);return
            ver=m[1][-2:]; path=root/ver/(m[2]+'.gz' if m[2].startswith('b-') else m[2])
            if not path.is_file(): self.send_error(404);return
            body=path.read_bytes();typ='application/json' if m[2]=='manifest.json' else 'application/octet-stream'
            if m[2].startswith('b-'): counts[ver]+=len(body)
        self.send_response(200);self.send_header('Content-Type',typ);self.send_header('Content-Length',str(len(body)));self.send_header('Cache-Control','no-store');self.end_headers();self.wfile.write(body)
server=ThreadingHTTPServer(('127.0.0.1',0),Handler)
Thread(target=server.serve_forever,daemon=True).start()
try:
    with sync_playwright() as p:
        browser=p.chromium.launch(channel='chrome',headless=True,args=['--no-proxy-server','--disable-background-timer-throttling'])
        page=browser.new_page()
        print('browser launched',flush=True)
        page.goto(f'http://127.0.0.1:{server.server_port}/',timeout=15000)
        print('page loaded',flush=True)
        page.on('console',lambda msg: print('browser:',msg.text,flush=True))
        page.evaluate("""async()=>{await navigator.serviceWorker.register('/patch-sw.js');return true;}""")
        page.wait_for_function('navigator.serviceWorker.controller !== null',timeout=15000)
        print('worker ready',flush=True)
        print('cache primed',page.evaluate("async()=>{const c=await caches.open('skyport-verified-patch-v1');return !!c}"),flush=True)
        for ver in ['v1','v2','v2']:
            m=json.loads((root/ver/'manifest.json').read_text())
            before=counts[ver]
            # The browser reconstructs full WebGL assets with exact digests;
            # the browser must not request any direct original asset.
            for name,f in m['files'].items():
                print('fetch',ver,name,flush=True);t0=time.monotonic()
                page.evaluate("""p=>{window.qaResult=null;window.qaError=null;(async()=>{const r=await fetch(p,{signal:AbortSignal.timeout(180000)});if(!r.ok)throw Error('HTTP '+r.status);const b=await r.arrayBuffer();const h=await crypto.subtle.digest('SHA-256',b);window.qaResult=[b.byteLength,Array.from(new Uint8Array(h),x=>x.toString(16).padStart(2,'0')).join('')]})().catch(e=>window.qaError=String(e))}""",f'/patch/{m["version"]}/file/{name}')
                page.wait_for_function('window.qaResult !== null || window.qaError !== null',timeout=190000)
                actual=page.evaluate('window.qaResult || window.qaError');print('asset seconds',round(time.monotonic()-t0,2),'network chunk bytes',counts[ver]-before,flush=True)
                assert actual==[f['bytes'],f['hash']],(name,actual)
            print(json.dumps({'version':ver,'network_chunk_bytes':counts[ver]-before,'verified_assets':len(m['files'])}),flush=True)
        browser.close()
finally:
    server.shutdown()
