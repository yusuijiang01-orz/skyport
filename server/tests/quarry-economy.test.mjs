import {DatabaseSync} from 'node:sqlite'
import assert from 'node:assert/strict'
import {economy} from '../economy.mjs'
const db=new DatabaseSync(':memory:')
const get=(q,...a)=>db.prepare(q).get(...a),all=(q,...a)=>db.prepare(q).all(...a),run=(q,...a)=>db.prepare(q).run(...a)
db.exec('CREATE TABLE users(id INTEGER PRIMARY KEY,gold INTEGER,save TEXT,rewardTime INTEGER,version INTEGER,cash REAL);CREATE TABLE mint(id INTEGER PRIMARY KEY,anchor INTEGER,issued INTEGER);INSERT INTO mint VALUES(1,5,10000000000);INSERT INTO users VALUES(1,100,null,0,0,0)')
const api=economy(db,get,run,all,[100,80,140])
let now=Date.now(),v=0
Date.now=()=>now
const empty=()=>({cropId:'',cycle:0,readyAtMs:0,tilled:false,dry:false})
const stack=(itemId,count,durability=0,water=0)=>({itemId,stackId:itemId,count,durability,maxDurability:durability,water,capacity:water,quality:0})
const life={ready:[0,0,0],stock:[0,0,0],ore:0,gear:0,kills:0,shops:0,inventory:0,sold:0,produce:[0,0,0],bread:0,flour:0,dishes:0,feed:0,
farm:{initialized:true,plots:Array.from({length:9},empty)},starterClaimed:true,itemSchema:1,
items:{stacks:[stack('hoe',1,100),stack('watering_can',1,100,5),stack('seed_pumpkin',3)],hotbar:{slots:['hoe','watering_can','seed_pumpkin','',''],selected:0,collapsed:false}},
branches:Array.from({length:3},()=>({stock:0,price:7,gross:0,wages:0,cost:0,units:0,open:false,staff:false,next:0}))}
const state={cash:100,count:0,life}
function save(s=state){const r=api.save({id:1},{save:JSON.stringify(s),schema:2,version:v});v=r.version}
function deny(change){let other=structuredClone(state);change(other);assert.throws(()=>save(other),e=>e.status===400);assert.equal(get('SELECT version FROM users').version,v)}
save()
const ready=()=>621355968000000000+(now+30000)*10000
function clear(s){
 s.life.quarryClears=(s.life.quarryClears??0)+1
 s.life.quarryReady=ready()
 s.life.ore+=8;s.cash+=12
}
deny(s=>{clear(s);s.life.ore++})
deny(s=>{clear(s);s.life.quarryClears++})
clear(state);save()
deny(clear)
deny(s=>{s.life.quarryOrders=1;s.life.ore-=3;s.cash+=18})
life.quarryOrders=1;life.ore-=4;state.cash+=18;save()
deny(s=>{s.life.quarryOrders++;s.life.ore-=4;s.cash+=18})
life.ore-=3;life.gear++;save()
life.ore--;state.cash+=2;save()
now+=30000
clear(state);save()
assert.equal(life.ore,8)
assert.equal(life.gear,1)
assert.equal(state.cash,144)
deny(s=>s.life.amber=1)
now+=30000
deny(s=>{clear(s);s.life.amber=3})
clear(state);life.amber=2;save()
deny(s=>{s.life.amber=1;s.cash+=11})
deny(s=>{s.life.amber=0;s.cash+=20})
const legacy=structuredClone(state);delete legacy.life.amber;save(legacy)
assert.equal(JSON.parse(get('SELECT save FROM users').save).life.amber,2)
life.amber--;state.cash+=10;save()
deny(s=>{s.life.weaponRank=1;s.life.amber=0;s.cash-=4})
life.weaponRank=1;life.amber--;state.cash-=5;save()
deny(s=>{s.life.amber--;s.cash+=10})
now+=30000;clear(state);life.amber++;save()
life.shops=1;state.cash=0;save()
deny(s=>{s.life.branches[0].stock=3;s.life.amber--;s.cash+=10})
life.amber--;life.branches[0].stock=3;save()
deny(s=>s.life.branches[0].stock+=3)
console.log('QUARRY ECONOMY PASS',v,state.cash)
db.close()
