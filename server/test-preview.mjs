// Public game-only preview. Do not serve the LocalPreviewQA directory or desktop mirror.
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const previewRoot=fileURLToPath(new URL('./test-preview/',import.meta.url));
const html=Buffer.from(`<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover"><title>浮空港 · 测试画面</title><style>html{color-scheme:dark}body{margin:0;background:#101920;color:#e8eef2;font:15px system-ui,sans-serif}header{padding:16px 20px;border-bottom:1px solid #35464d;display:flex;align-items:baseline;flex-wrap:wrap;gap:10px}h1{font-size:20px;font-weight:500;margin:0;color:#f4e3bc}#status{color:#82d8c8}main{max-width:1440px;margin:auto;padding:12px}figure{margin:0 0 20px}img{display:block;width:100%;height:auto;aspect-ratio:16/9;object-fit:contain;background:#0b1117;border-radius:4px}figcaption{padding:7px 1px;color:#acbdc3}small{padding:0 20px 12px;display:block;color:#a4b5be}a{color:#a7dfe4}</style></head><body><header><h1>浮空港 · 测试画面</h1><span id="status">等待完整预览</span><a href="/">返回正式游戏</a></header><main id="frames"></main><small>每次完整后台渲染通过后自动更新。仅游戏画面，不含电脑桌面、编辑器窗口、账户或日志。不是实时可操作游戏。</small><script>let current='';async function refresh(){try{const r=await fetch('/test/latest.json',{cache:'no-store'});if(!r.ok){document.getElementById('status').textContent='等待新的有效画面';return}const d=await r.json();if(current===d.run)return;const m=document.createDocumentFragment();for(const f of d.frames){const fig=document.createElement('figure'),img=document.createElement('img'),cap=document.createElement('figcaption');img.src=f.url;img.alt=f.scene;img.loading='lazy';cap.textContent=f.scene;fig.append(img,cap);m.append(fig)}document.getElementById('frames').replaceChildren(m);current=d.run;document.getElementById('status').textContent='更新：'+new Date(d.completed_at).toLocaleString()}catch{document.getElementById('status').textContent='连接中断，正在重试…'}}refresh();setInterval(refresh,3000)</script></body></html>`);
const runPattern=/^run-\d{8}-\d{6}$/;const scenePattern=/^[a-z0-9-]{1,48}$/;
function loadManifest(){
 const f=path.join(previewRoot,'latest.json');const st=fs.lstatSync(f);if(!st.isFile()||st.isSymbolicLink()||st.size>32768)throw Error('invalid latest preview');
 const d=JSON.parse(fs.readFileSync(f,'utf8'));if(!runPattern.test(d.run)||!Array.isArray(d.frames)||!d.frames.length||d.frames.length>24||!Number.isFinite(Date.parse(d.completed_at)))throw Error('bad preview');
 const seen=new Set();const frames=[];for(const o of d.frames){if(!scenePattern.test(o.scene)||seen.has(o.scene))throw Error('bad scene');seen.add(o.scene);frames.push({scene:o.scene,url:'/test/frame/'+d.run+'/'+o.scene+'.png'})}
 return {run:d.run,completed_at:d.completed_at,frames};
}
function reply(req,res,status,type,body){res.writeHead(status,{'Content-Type':type,'Content-Length':body.length,'Cache-Control':'no-store','X-Content-Type-Options':'nosniff','X-Robots-Tag':'noindex, nofollow'});res.end(req.method==='HEAD'?undefined:body)}
export function testPreview(req,res,urlPath){
 if(urlPath!=='/test'&&!urlPath.startsWith('/test/'))return false;
 const send=(status,type,body)=>reply(req,res,status,type,body);
 if(!['GET','HEAD'].includes(req.method)){send(405,'text/plain',Buffer.from('Read only'));return true;}
 if(urlPath==='/test'||urlPath==='/test/'){send(200,'text/html; charset=utf-8',html);return true;}
 try{
  const manifest=loadManifest();if(urlPath==='/test/latest.json'){send(200,'application/json; charset=utf-8',Buffer.from(JSON.stringify(manifest)));return true;}
  // Only an exact current manifest frame. Never accept an arbitrary path, desktop image, or log.
  const item=manifest.frames.find(f=>f.url===urlPath);if(!item){send(404,'text/plain',Buffer.from('Not found'));return true;}
  const dir=path.join(previewRoot,manifest.run),filename=path.join(dir,item.scene+'.png');
  const dr=fs.lstatSync(dir),s=fs.lstatSync(filename);if(!dr.isDirectory()||dr.isSymbolicLink()||!s.isFile()||s.isSymbolicLink()||s.size<8||s.size>10*1024*1024)throw Error('invalid file');
  const b=fs.readFileSync(filename);if(!b.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10])))throw Error('not PNG');send(200,'image/png',b);
 }catch{send(404,'text/plain',Buffer.from('Preview unavailable'));}
 return true;
}
