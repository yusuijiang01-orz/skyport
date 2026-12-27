/* The service worker handles only versioned game assets, never accounts or APIs. */
'use strict';
const VERSION=/^[a-z0-9][a-z0-9-]{0,79}$/;
const HASH=/^[a-f0-9]{64}$/;
const names=new Set(['MioWeb.loader.js','MioWeb.framework.js','MioWeb.data','MioWeb.wasm']);
const TYPE={'MioWeb.loader.js':'application/javascript','MioWeb.framework.js':'application/javascript','MioWeb.data':'application/octet-stream','MioWeb.wasm':'application/wasm'};
const cacheName='skyport-verified-patch-v1';
self.addEventListener('install',event=>event.waitUntil(self.skipWaiting()));
self.addEventListener('activate',event=>event.waitUntil(self.clients.claim()));
const digest=async bytes=>Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',bytes)),b=>b.toString(16).padStart(2,'0')).join('');
function url(path){return new URL(path,self.location.origin).href}
function check(f){
 if(!f||!HASH.test(f.hash)||!Number.isSafeInteger(f.bytes)||f.bytes<=0||f.bytes>2*1024**3||!Array.isArray(f.chunks)||f.chunks.length>995||!f.chunks.length)throw Error('Invalid manifest');
 let sum=0;for(const c of f.chunks){if(!HASH.test(c.hash)||!Number.isSafeInteger(c.bytes)||c.bytes<=0||c.bytes>4*1024**2||!Number.isSafeInteger(c.download)||c.download<=0||c.download>5*1024**2)throw Error('Invalid chunk');sum+=c.bytes;}
 if(sum!==f.bytes)throw Error('Manifest length mismatch');
}
async function unpack(response,c){
 const gz=await response.arrayBuffer();
 if(gz.byteLength!==c.download)throw Error('Compressed length mismatch');
 const bytes=await new Response(new Blob([gz]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
 if(bytes.byteLength!==c.bytes||await digest(bytes)!==c.hash)throw Error('Patch checksum mismatch');
 return {gz,bytes};
}
async function getChunk(cache,version,c){
 const key=url('/__skyport_cache/'+c.hash);
 const prev=await cache.match(key);
 if(prev){
  try{return (await unpack(prev,c)).bytes}
  catch{await cache.delete(key)}
 }
 const remote=await fetch(url('/patch/'+version+'/b-'+c.hash+'.gz'),{cache:'no-store',credentials:'omit'});
 if(!remote.ok)throw Error('Patch chunk missing');
 const {gz,bytes}=await unpack(remote,c);
 try{await cache.put(key,new Response(gz,{headers:{'Content-Type':'application/octet-stream'}}))}catch{ /* quota: still deliver verified data */ }
 return bytes;
}
async function fileResponse(version,name){
 const resp=await fetch(url('/patch/'+version+'/manifest.json'),{cache:'no-store',credentials:'omit'});
 if(!resp.ok)throw Error('Patch catalog unavailable');
 const manifest=await resp.json();
 if(manifest.schema!==1||manifest.version!==version)throw Error('Manifest version mismatch');
 const f=manifest.files?.[name];check(f);
 const cache=await caches.open(cacheName);let i=0;
 const stream=new ReadableStream({async pull(controller){
  if(i===f.chunks.length){controller.close();return}
  try{const bytes=await getChunk(cache,version,f.chunks[i++]);controller.enqueue(new Uint8Array(bytes))}
  catch(err){controller.error(err)}
 }});
 return new Response(stream,{headers:{'Content-Type':TYPE[name],'Content-Length':String(f.bytes),'Cache-Control':'no-store'}});
}
self.addEventListener('fetch',event=>{
 if(event.request.method!=='GET'||event.request.headers.has('Range'))return;
 const u=new URL(event.request.url);
 if(u.origin!==self.location.origin)return;
 const m=u.pathname.match(/^\/patch\/([^/]+)\/file\/([^/]+)$/);
 if(!m||!VERSION.test(m[1])||!names.has(m[2]))return;
 event.respondWith(fileResponse(m[1],m[2]).catch(()=>new Response('Patch unavailable',{status:502})));
});
