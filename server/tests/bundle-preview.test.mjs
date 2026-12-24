import {test} from 'node:test'
import assert from 'node:assert/strict'
import {mkdtempSync,mkdirSync,readdirSync,copyFileSync,writeFileSync,existsSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
import {fileURLToPath} from 'node:url'
import {spawn} from 'node:child_process'
import {once} from 'node:events'

// Real isolated local server and account API. Tiny fake build files are only
// a harness to exercise packaging and HTTP, not evidence of a Unity build.
test('bundle preview creates a local account and never accepts the live origin',{timeout:25000},async()=>{
 const root=mkdtempSync(join(tmpdir(),'skyport-preview-')),server=join(root,'server')
 let child
 try{
  const src=fileURLToPath(new URL('../',import.meta.url))
  mkdirSync(join(server,'MioWeb','Build'),{recursive:true})
  for(const f of readdirSync(src,{withFileTypes:true})){
   if(f.isFile()&&/\.(mjs|html|json|js|png|jpg|txt)$/.test(f.name))copyFileSync(join(src,f.name),join(server,f.name))
  }
  for(const ext of ['loader.js','framework.js','data','wasm'])writeFileSync(join(server,'MioWeb','Build','MioWeb.'+ext),'test-fixture')
  child=spawn(process.execPath,['mobile.mjs','--bundle-preview'],{cwd:server,stdio:['ignore','pipe','pipe']})
  let err='',out=''
  child.stderr.on('data',c=>{err+=c})
  // Wait for this specific child to successfully bind. Never send account
  // requests to a different process that happened to be on the same port.
  await new Promise((resolve,reject)=>{
   child.once('error',reject);child.once('exit',code=>reject(Error('child exited '+code+' '+err)))
   child.stdout.on('data',c=>{out+=c;if(/Mio [0-9a-f]{12}/.test(out))resolve()})
  })
  const url='http://127.0.0.1:18780',post=(path,b={},headers={})=>fetch(url+path,{method:'POST',body:JSON.stringify(b),headers:{'content-type':'application/json',origin:url,...headers}})
  const home=await fetch(url)
  assert.match(home.headers.get('x-skyport'),/^[0-9a-f]{12}$/)
  assert.equal((await post('/api/me',{}, {origin:'https://zero.lovenom.eu.org'})).status,403)
  assert.equal((await post('/api/me',{}, {origin:'http://localhost:18780'})).status,403)
  assert.deepEqual(await (await post('/api/me')).json(),{})
  const reg=await post('/api/register',{name:'bundle_test',password:'only-local-fixture-password'})
  assert.equal(reg.status,200)
  const account=await reg.json(),cookie=reg.headers.get('set-cookie')
  assert.equal(account.name,'bundle_test');assert.match(cookie,/HttpOnly; SameSite=Strict/);assert.doesNotMatch(cookie,/; Secure/)
  const me=await post('/api/me',{},{cookie:cookie.split(';')[0]})
  assert.equal((await me.json()).name,'bundle_test')
  assert.equal((await post('/api/logout',{},{cookie:cookie.split(';')[0]})).status,200)
  assert.deepEqual(await (await post('/api/me',{},{cookie:cookie.split(';')[0]})).json(),{})
  assert.ok(existsSync(join(root,'preview-harbor.sqlite')))
  assert.ok(!existsSync(join(root,'harbor.sqlite')))
  assert.ok(!existsSync(join(root,'TownWork')))
 }finally{
  if(child&&child.exitCode===null){const done=once(child,'exit');child.kill();await done}
  rmSync(root,{recursive:true,force:true})
 }
})
