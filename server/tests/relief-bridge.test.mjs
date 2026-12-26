import {test} from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import vm from 'node:vm'

test('WebGL bridge drains saves, discards stale polls and resumes at committed version',async()=>{
 const html=readFileSync(new URL('../mobile.html',import.meta.url),'utf8')
 const script=html.slice(html.indexOf('port.saveGame='),html.indexOf('port.order=raw'))
 const requests=[],port={online:true}
 const api=(path,body)=>new Promise(resolve=>requests.push({path,body,resolve}))
 const ctx={api,port,setTimeout,el:()=>({}),queuedSave:[],saving:false,saveVersion:5,conflict:false,trading:false,lastRequest:0}
 vm.runInNewContext(script,ctx)
 let bridge
 vm.runInNewContext(readFileSync(new URL('../../SkyportUnity/Assets/Plugins/WebGL/Mio.jslib',import.meta.url),'utf8'),{
  LibraryManager:{library:{}},mergeInto:(_,lib)=>{bridge=lib},window:{port},UTF8ToString:s=>s,
  lengthBytesUTF8:s=>s.length,_malloc:()=>({}),stringToUTF8:(s,ptr)=>{ptr.value=s}
 })
 const poll=ctx.refresh()
 bridge.PortSend(0,'first')
 bridge.PortSend(0,'second')
 bridge.PortSend(10,JSON.stringify({action:'ship',round:1,amount:1}))
 assert.equal(requests.length,2)
 requests[1].resolve({version:6})
 await new Promise(resolve=>setImmediate(resolve))
 assert.equal(requests[2].body.version,6)
 requests[2].resolve({version:7})
 for(let i=0;i<50&&!requests[3];i++)await new Promise(resolve=>setTimeout(resolve,10))
 assert.equal(requests[3].path,'relief')
 assert.equal(requests[3].body.version,7)
 requests[3].resolve({cash:2,ore:0,version:8,relief:{cargo:1}})
 await new Promise(resolve=>setImmediate(resolve))
 requests[0].resolve({relief:{cargo:0}});await poll
 assert.equal(bridge.PortRead(1),0)
 assert.equal(JSON.parse(bridge.PortRead(3).value).relief.cargo,1)
 assert.equal(bridge.PortRead(3),0)
 bridge.PortSend(0,'after')
 assert.equal(requests[4].body.version,8)
 requests[4].resolve({version:9})
})
