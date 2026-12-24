import {DatabaseSync} from 'node:sqlite'
import assert from 'node:assert/strict'
import {economy} from '../economy.mjs'
const db=new DatabaseSync(':memory:')
const get=(q,...a)=>db.prepare(q).get(...a),all=(q,...a)=>db.prepare(q).all(...a),run=(q,...a)=>db.prepare(q).run(...a)
db.exec('CREATE TABLE users(id INTEGER PRIMARY KEY,gold INTEGER,save TEXT,rewardTime INTEGER,version INTEGER,cash REAL);CREATE TABLE mint(id INTEGER PRIMARY KEY,anchor INTEGER,issued INTEGER);INSERT INTO mint VALUES(1,5,10000000000);INSERT INTO users VALUES(1,120,null,0,0,0)')
const api=economy(db,get,run,all,[100,80,140])
let now=Date.now(),v=0
Date.now=()=>now
const empty=()=>({cropId:'',cycle:0,readyAtMs:0,tilled:false,dry:false})
const stack=(itemId,count,durability=0,water=0)=>({itemId,stackId:itemId,count,durability,maxDurability:durability,water,capacity:water,quality:0})
const life={ready:[0,0,0],stock:[0,0,0],ore:0,gear:0,kills:0,shops:0,inventory:0,sold:0,produce:[0,0,0],bread:0,flour:0,dishes:0,feed:0,
farm:{initialized:true,plots:Array.from({length:9},empty)},starterClaimed:true,itemSchema:1,
items:{stacks:[stack('hoe',1,100),stack('watering_can',1,100,5),stack('seed_pumpkin',3)],hotbar:{slots:['hoe','watering_can','seed_pumpkin','',''],selected:0,collapsed:false}},
branches:Array.from({length:3},()=>({stock:0,price:7,gross:0,wages:0,cost:0,units:0,open:false,staff:false,next:0}))}
const state={cash:120,count:0,life}
function save(s=state){const r=api.save({id:1},{save:JSON.stringify(s),schema:2,version:v});v=r.version}
function deny(change){let other=structuredClone(state);change(other);assert.throws(()=>save(other),e=>e.status===400);assert.equal(get('SELECT version FROM users').version,v)}
save()

function reject(rank,cash){deny(s=>{s.life.tideRank=rank;s.cash=cash})}
reject(1,120);reject(1,86);reject(2,0)
reject(-1,0);reject(1.5,0);reject(null,0);reject(3,0);reject("1",0)
state.life.tideRank=1;state.cash-=35;save()
assert.equal(get('SELECT gold FROM users').gold,85)
reject(0,85);reject(2,0)
const legacy=structuredClone(state)
delete legacy.life.tideRank
save(legacy)
assert.equal(JSON.parse(get('SELECT save FROM users').save).life.tideRank,1)
// Earn the actual dock delivery reward before being able to afford rank 2.
state.parcel=true;save()
state.parcel=false;state.cash+=12;state.count++;save()
assert.equal(get('SELECT gold FROM users').gold,97)
reject(2,8) // one coin short of the required training cost
deny(s=>{s.life.tideRank=2;s.life.weaponRank=1;s.cash=0}) // cannot combine costs beyond the previous purse
state.life.tideRank=2;state.cash-=90;save()
assert.equal(get('SELECT gold FROM users').gold,7)
assert.equal(JSON.parse(get('SELECT save FROM users').save).life.tideRank,2)
reject(1,7);reject(3,0);reject(null,7)
assert.equal(get('SELECT gold FROM users').gold,7)
console.log('TIDE ECONOMY PASS: paid 35/90 ranks, real dock delivery earnings, legacy preservation and rejected invalid/free/skipped/combined purchases')
