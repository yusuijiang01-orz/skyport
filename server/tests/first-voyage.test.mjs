import {DatabaseSync} from 'node:sqlite'
import assert from 'node:assert/strict'
import {economy} from '../economy.mjs'
const db=new DatabaseSync(':memory:')
const get=(q,...a)=>db.prepare(q).get(...a),all=(q,...a)=>db.prepare(q).all(...a),run=(q,...a)=>db.prepare(q).run(...a)
db.exec('CREATE TABLE users(id INTEGER PRIMARY KEY,gold INTEGER,save TEXT,rewardTime INTEGER,version INTEGER,cash REAL);CREATE TABLE mint(id INTEGER PRIMARY KEY,anchor INTEGER,issued INTEGER);INSERT INTO mint VALUES(1,5,10000000000);INSERT INTO users VALUES(1,40,null,0,0,0)')
const api=economy(db,get,run,all,[100,80,140])
let now=Date.now(),v=0
Date.now=()=>now
const empty=()=>({cropId:'',cycle:0,readyAtMs:0,tilled:false,dry:false})
const stack=(itemId,count,durability=0,water=0)=>({itemId,stackId:itemId,count,durability,maxDurability:durability,water,capacity:water,quality:0})
const life={ready:[0,0,0],stock:[0,0,0],ore:0,gear:0,kills:0,shops:0,inventory:0,sold:0,produce:[0,0,0],bread:0,flour:0,dishes:0,feed:0,
farm:{initialized:true,plots:Array.from({length:9},empty)},starterClaimed:true,itemSchema:1,
items:{stacks:[stack('hoe',1,100),stack('watering_can',1,100,5),...['pumpkin','wheat','corn','radish'].map(x=>stack('seed_'+x,3))],hotbar:{slots:Array(5).fill(''),selected:0,collapsed:false}},
branches:Array.from({length:3},()=>({stock:0,price:7,gross:0,wages:0,cost:0,units:0,open:false,staff:false,next:0}))}
life.fishing={fish:[0,0,0],lastCatchMs:0}; const state={cash:40,count:0,life}
function save(s=state){const r=api.save({id:1},{save:JSON.stringify(s),schema:2,version:v});v=r.version}
function deny(change){let other=structuredClone(state);change(other);assert.throws(()=>save(other),e=>e.status===400);assert.equal(get('SELECT version FROM users').version,v)}
assert.equal(api.start,40)
const blank=()=>({id:0,kg:0,health:0,clean:0,water:0,food:0,since:0,litterTaken:false})
const pen=life.pigs={rev:0,slots:[blank(),blank()],at:0,op:'',slot:0}
deny(s=>s.life.items.stacks[3].count++)
save()
deny(s=>s.cash+=40)
state.tracked=1;state.chapter=1;state.errands=32;save()
const act=(op,props={})=>{
 pen.op=op;pen.rev++;pen.at=now;Object.assign(pen.slots[0],props)
}
act('buy',{id:1,kg:12,health:80,clean:6});state.cash-=12;save()
act('water',{water:6});save()
act('sack');life.feed=2
deny(()=>{})
state.cash-=2;save()
deny(s=>s.life.stock[1]++)
act('feed',{food:4,since:now});life.feed--;save()
const p=pen.slots[0]
for(let i=0;i<6;i++){
 now+=60000
 Object.assign(p,{kg:p.kg+8,health:Math.min(100,p.health+8),food:0,water:2,since:now,clean:2})
 act('clean',{clean:6});save()
 if(i===5)break
 act('water',{water:6});save()
 if(!life.feed){act('sack');life.feed=2;state.cash-=2;save()}
 act('feed',{food:4});life.feed--;save()
}
act('collect',{litterTaken:true});life.stock[1]++;save()
deny(s=>{s.life.pigs.rev++;s.life.stock[1]++})
deny(s=>{s.life.pigs.slots[0].litterTaken=false})
pen.slot=1;pen.rev++;pen.op='legacy'
Object.assign(pen.slots[1],{id:pen.rev,kg:12,health:80,clean:6})
life.stock[1]--;save()
assert.equal(get('SELECT gold FROM users').gold,22)
console.log('Opening balance, story, seed kit, paid feed and one litter per sow pass')
