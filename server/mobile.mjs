import {api} from './harbor.mjs'
import http from 'node:http'
import fs from 'node:fs'
import {gzipSync} from 'node:zlib'
import {createHash} from 'node:crypto'
import {fileURLToPath} from 'node:url'
process.chdir(fileURLToPath(new URL('.',import.meta.url)))
const files=new Map(),hash=createHash('sha256')
function add(path,type,body){
 hash.update(body)
 files.set(path,{type,body,gz:gzipSync(body,{level:6})})
}
for(const ext of ['loader.js','framework.js','data','wasm']){
 let path='/Build/MioWeb.'+ext
 let bytes=fs.readFileSync('MioWeb'+path)
 if(ext==='framework.js'){
   const call='if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()'
   const replacement='var fn=getWasmTableEntry(callbackfunc);if(WebAssembly.promising){if(e.cancelable)e.preventDefault();WebAssembly.promising(fn)(eventTypeId,touchEvent,userData)}else '+call
   bytes=Buffer.from(bytes.toString().replace(call,replacement))
 }
 add(path,ext.endsWith('js')?'application/javascript':ext==='wasm'?'application/wasm':'application/octet-stream',bytes)
}
add('/listings.js','application/javascript',fs.readFileSync('listings.js'))
add('/harbor.png','image/png',fs.readFileSync('harbor.png'))
add('/title-backdrop.jpg','image/jpeg',fs.readFileSync('title-backdrop.jpg'))
add('/Noto-LICENSE.txt','text/plain',fs.readFileSync('Noto-LICENSE.txt'))
for(const file of ['mobile.html','town.json',...fs.readdirSync('.').filter(f=>f.endsWith('.mjs')).sort()])hash.update(fs.readFileSync(file))
const rev=hash.digest('hex').slice(0,12)
const html=Buffer.from(fs.readFileSync('mobile.html','utf8').replaceAll('__REV__',rev))
files.set('/',{type:'text/html; charset=utf-8',body:html,gz:gzipSync(html)})
http.createServer((req,res)=>{
 const path=req.url.split('?')[0],f=files.get(path==='/index.html'?'/':path)
 if(path.startsWith('/api/'))return api(req,res,path)
 if(path==='/town.json'&&['HEAD','GET'].includes(req.method)){
  try{
   const bytes=fs.readFileSync('town.json')
   if(bytes.length>65536||JSON.parse(bytes.toString('utf8')).schema!==1)throw Error('Invalid patch')
   res.writeHead(200,{'Content-Type':'application/json; charset=utf-8','Content-Length':bytes.length,'Cache-Control':'no-store'})
   return res.end(bytes)
  }catch{res.writeHead(503,{'Cache-Control':'no-store'});return res.end()}
 }
 if(!f||!['HEAD','GET'].includes(req.method)){res.writeHead(404);return res.end()}
 const gzip=/\bgzip\b/.test(req.headers['accept-encoding']||''),buf=gzip?f.gz:f.body
 if(gzip)res.setHeader('Content-Encoding','gzip')
 res.writeHead(200,{'Content-Type':f.type,'Content-Length':buf.length,'Vary':'Accept-Encoding','Cache-Control':req.url.endsWith('?v='+rev)?'public,max-age=86400':'no-store','X-Skyport':rev})
 res.end(buf)
}).listen((process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779,'127.0.0.1',()=>console.log('Mio',rev))
