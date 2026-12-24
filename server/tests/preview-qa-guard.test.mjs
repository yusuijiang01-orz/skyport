import {test} from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import vm from 'node:vm'

test('WebGL inspection guard is opt-in exact loopback and offline only',()=>{
 const source=readFileSync(new URL('../../SkyportUnity/Assets/Plugins/WebGL/Mio.jslib',import.meta.url),'utf8')
 let api
 const win={location:{origin:'http://127.0.0.1:18780',search:'?skyportQA=1'},port:{online:false}}
 vm.runInNewContext(source,{window:win,URLSearchParams,LibraryManager:{library:{}},mergeInto:(_,lib)=>{api=lib}})
 assert.equal(api.SkyportLocalQAAllowed(),1)
 win.location.search='';assert.equal(api.SkyportLocalQAAllowed(),0)
 win.location.search='?skyportQA=1';win.port.online=true;assert.equal(api.SkyportLocalQAAllowed(),0)
 win.port.online=false;win.location.origin='https://zero.lovenom.eu.org';assert.equal(api.SkyportLocalQAAllowed(),0)
 win.location.origin='http://localhost:18780';assert.equal(api.SkyportLocalQAAllowed(),0)
 win.location.origin='http://127.0.0.1:18779';assert.equal(api.SkyportLocalQAAllowed(),0)
})
