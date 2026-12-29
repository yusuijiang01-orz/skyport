import {test} from 'node:test'
import assert from 'node:assert/strict'
import {mkdtempSync,mkdirSync,readdirSync,copyFileSync,writeFileSync,readFileSync,existsSync,rmSync} from 'node:fs'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
import {fileURLToPath} from 'node:url'
import {spawn} from 'node:child_process'
import {once} from 'node:events'

// Real isolated local server and account API. Tiny fake build files are only
// a harness to exercise packaging and HTTP, not evidence of a Unity build.
test('bundle preview creates a local account and never accepts the live origin',{timeout:25000},async()=>{
 const opening=JSON.parse(readFileSync(new URL('../town.json',import.meta.url))).startCash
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
  // Two independent authenticated accounts race for the final load.
  async function fixture(id,session){
   const headers={cookie:session.split(';')[0]}
   const call=(path,b={})=>post('/api/'+path,{uid:id,...b},headers)
   const life={ore:0,ready:[0,0,0],stock:[0,0,0],kills:0,gear:0,inventory:0,shops:0,sold:0}
   const state={cash:opening,count:0,life}
   async function save(version){
    const res=await call('save',{version,schema:2,save:JSON.stringify(state)})
    assert.equal(res.status,200,await res.text())
   }
   await save(0)
   life.quarryReady=621355968000000000+(Date.now()+30000)*10000
   life.ore=8;life.quarryClears=1;state.cash+=12
   await save(1)
   return call
  }
  const register=async name=>{
   const res=await post('/api/register',{name,password:'only-local-fixture-password'})
   return fixture((await res.json()).id,res.headers.get('set-cookie'))
  }
  const a=await fixture(account.id,cookie),b=await register('port_b'),c=await register('port_c'),d=await register('port_d')
  const sell=(call,at)=>call('relief',{round:1,version:2,action:'sell',at,amount:8})
  assert.equal((await sell(a,0)).status,200)
  assert.equal((await sell(b,8)).status,200)
  const race=await Promise.all([sell(c,16),sell(d,16)])
  assert.deepEqual(race.map(r=>r.status).sort(),[200,400])
  const states=await Promise.all([c,d].map(async call=>JSON.parse((await (await call('load')).json()).save)))
  assert.equal(states[0].life.ore+states[1].life.ore,8)
  const claim=()=>a('relief',{round:1,action:'claim',version:3})
  assert.deepEqual((await Promise.all([claim(),claim()])).map(r=>r.status).sort(),[200,409])
  assert.equal((await post('/api/logout',{},{cookie:cookie.split(';')[0]})).status,200)
  assert.deepEqual(await (await post('/api/me',{},{cookie:cookie.split(';')[0]})).json(),{})
  const login=await post('/api/login',{name:'bundle_test',password:'only-local-fixture-password'})
  const headers={cookie:login.headers.get('set-cookie').split(';')[0]}
  const restored=await (await post('/api/load',{uid:account.id},headers)).json()
  assert.equal(restored.version,4)
  assert.equal(JSON.parse(restored.save).cash,opening+46)
  assert.equal(JSON.parse(restored.save).life.ore,0)
  const {relief}=await (await post('/api/market',{uid:account.id},headers)).json()
  assert.equal(relief.delivered,24);assert.equal(relief.bonus,0)
  assert.ok(existsSync(join(root,'preview-harbor.sqlite')))
  assert.ok(!existsSync(join(root,'harbor.sqlite')))
  assert.ok(!existsSync(join(root,'TownWork')))
 }finally{
  if(child&&child.exitCode===null){const done=once(child,'exit');child.kill();await done}
  rmSync(root,{recursive:true,force:true})
 }
})
