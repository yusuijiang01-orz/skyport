import assert from 'node:assert/strict';
import {test} from 'node:test';
import {randomBytes} from 'node:crypto';
import {mkdtemp,writeFile,readFile,rm,mkdir} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {pack,verify,compare} from './pack.mjs';
test('round-trip, shifted-offset reuse and corruption rejection',async()=>{
 const root=await mkdtemp(join(tmpdir(),'skyport-patch-'));
 try{
  for(const d of ['a','b'])await mkdir(join(root,d));
  const data=randomBytes(8*1024*1024);
  for(const [ext,bytes] of [['loader.js',Buffer.from('loader')],['framework.js',Buffer.from('framework')],['wasm',randomBytes(512*1024)],['data',data]]){
   await writeFile(join(root,'a','MioWeb.'+ext),bytes);
   await writeFile(join(root,'b','MioWeb.'+ext),ext==='data'?Buffer.concat([Buffer.from('new bytes'),bytes]):bytes);
  }
  const a=await pack(join(root,'a'),join(root,'out-a'),'old');
  const b=await pack(join(root,'b'),join(root,'out-b'),'new');
  assert.ok((await verify(join(root,'out-b'),b)).raw>data.length);
  const delta=compare(a,b);assert.ok(delta.cached>0);assert.ok(delta.download<delta.total);
  const first=b.files['MioWeb.data'].chunks[0];
  const p=join(root,'out-b','b-'+first.hash+'.gz');
  const damaged=await readFile(p);damaged[10]^=255;await writeFile(p,damaged);
  await assert.rejects(verify(join(root,'out-b'),b));
 }finally{await rm(root,{recursive:true,force:true})}
});
