import {createHash} from 'node:crypto';
import {gzipSync,gunzipSync} from 'node:zlib';
import {mkdir,readFile,writeFile,stat} from 'node:fs/promises';
import {join} from 'node:path';
import {pathToFileURL} from 'node:url';

export const sha=b=>createHash('sha256').update(b).digest('hex');
const extensions=['loader.js','framework.js','data','wasm'];
const min=256*1024,max=4*1024*1024,mask=(1<<20)-1;
// Deterministic content-defined boundaries tolerate shifted offsets.
let seed=0x92c46c31;
const gear=Uint32Array.from({length:256},()=>{seed^=seed<<13;seed^=seed>>>17;seed^=seed<<5;return seed>>>0});
export function* chunkRanges(b){
 let start=0,rolling=0;
 for(let i=0;i<b.length;i++){
  rolling=((rolling<<1)+gear[b[i]])>>>0;
  const len=i-start+1;
  if(len>=min&&((rolling&mask)===0||len>=max)){yield [start,i+1];start=i+1;rolling=0}
 }
 if(start<b.length)yield [start,b.length];
}
function framework(b){
 const call='if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()';
 return Buffer.from(b.toString().replace(call,'var fn=getWasmTableEntry(callbackfunc);if(WebAssembly.promising){if(e.cancelable)e.preventDefault();WebAssembly.promising(fn)(eventTypeId,touchEvent,userData)}else '+call));
}
export async function pack(build,output,version){
 if(!/^[a-z0-9][a-z0-9-]{0,79}$/.test(version))throw Error('Invalid version');
 await mkdir(output,{recursive:true});
 const manifest={schema:1,version,files:{}},seen=new Map();
 for(const ext of extensions){
  const name='MioWeb.'+ext;
  let b=await readFile(join(build,name));if(ext==='framework.js')b=framework(b);
  if(!b.length)throw Error('Empty asset: '+name);
  const chunks=[];
  for(const [a,z] of chunkRanges(b)){
   const bytes=b.subarray(a,z),hash=sha(bytes),file='b-'+hash+'.gz';
   let chunk=seen.get(hash);
   if(!chunk){const compressed=gzipSync(bytes,{level:6});chunk={hash,bytes:bytes.length,download:compressed.length};await writeFile(join(output,file),compressed);seen.set(hash,chunk)}
   chunks.push(chunk);
  }
  manifest.files[name]={hash:sha(b),bytes:b.length,type:ext.endsWith('js')?'application/javascript':ext==='wasm'?'application/wasm':'application/octet-stream',chunks};
 }
 if(seen.size>995)throw Error('Release asset count too high');
 await writeFile(join(output,'manifest.json'),JSON.stringify(manifest));
 return manifest;
}
export async function verify(output,manifest){
 const chunks=new Set;let download=0,raw=0;
 for(const [name,f] of Object.entries(manifest.files)){
  const whole=createHash('sha256');let bytes=0;
  for(const c of f.chunks){
   const gz=await readFile(join(output,'b-'+c.hash+'.gz'));
   if(gz.length!==c.download)throw Error('Bad compressed length');
   const b=gunzipSync(gz);if(b.length!==c.bytes||sha(b)!==c.hash)throw Error('Bad chunk: '+c.hash);
   whole.update(b);bytes+=b.length;
   if(!chunks.has(c.hash)){chunks.add(c.hash);download+=gz.length;}
  }
  if(bytes!==f.bytes||whole.digest('hex')!==f.hash)throw Error('Bad complete file '+name);
  raw+=bytes;
 }
 return {uniqueChunks:chunks.size,raw,download};
}
export function compare(oldM,newM){
 const old=new Set(Object.values(oldM.files).flatMap(f=>f.chunks.map(c=>c.hash)));
 const used=new Set;let unchanged=0,needed=0;
 for(const c of Object.values(newM.files).flatMap(f=>f.chunks)){
  if(used.has(c.hash))continue;used.add(c.hash);
  if(old.has(c.hash))unchanged+=c.download;else needed+=c.download;
 }
 return {total:unchanged+needed,cached:unchanged,download:needed,savings:unchanged/(unchanged+needed)};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
 const [verb,...args]=process.argv.slice(2);
 if(verb==='pack'){const m=await pack(...args);console.log(JSON.stringify(await verify(args[1],m)))}
 else if(verb==='compare'){console.log(JSON.stringify(compare(...await Promise.all(args.map(async p=>JSON.parse(await readFile(p,'utf8')))))))}
 else throw Error('Usage: pack BUILD_DIR OUTPUT_DIR VERSION | compare OLD_MANIFEST NEW_MANIFEST');
}
