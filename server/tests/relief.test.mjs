import {test} from 'node:test'
import assert from 'node:assert/strict'
import {DatabaseSync} from 'node:sqlite'
import {relief} from '../relief.mjs'
import {economy} from '../economy.mjs'
import {play} from '../../tools/playtest/port-crisis-lab.mjs'

function setup(t,players){
 const db=new DatabaseSync(':memory:')
 const get=(q,...a)=>db.prepare(q).get(...a),all=(q,...a)=>db.prepare(q).all(...a),run=(q,...a)=>db.prepare(q).run(...a)
 const start=Date.now()
 t.mock.method(Date,'now',()=>now)
 let now=start
 t.after(()=>db.close())
 db.exec('CREATE TABLE users(id INTEGER PRIMARY KEY,gold INTEGER,save TEXT,rewardTime INTEGER,version INTEGER,cash REAL);CREATE TABLE mint(id INTEGER PRIMARY KEY,anchor INTEGER,issued INTEGER);INSERT INTO mint VALUES(1,5,10000000000)')
 const api=economy(db,get,run,all,[100,80,140]),port=relief(db,get,run,all)
 const row=id=>get('SELECT gold,version,save FROM users WHERE id=?',id)
 const load=id=>JSON.parse(row(id).save)
 function save(id,change){
  const s=load(id);change(s,s.life)
  api.save({id},{version:row(id).version,schema:2,save:JSON.stringify(s)})
  assert.equal(row(id).gold,s.cash)
 }
 players.forEach(([cash,ore=0],i)=>{
  const life={ore,ready:[0,0,0],stock:[0,0,0],kills:0,gear:0,inventory:0,shops:0,sold:0}
  run('INSERT INTO users VALUES(?,?,?,0,0,0)',i+1,cash,JSON.stringify({life,cash,count:0,checkpoint:{scene:2}}))
 })
 function act(id,action,amount,overrides={}){
  const {round,delivered}=port.view(id)
  const r=port.act(id,{action,round,amount,version:row(id).version,at:delivered,...overrides})
  assert.equal(row(id).gold,load(id).cash)
  assert.deepEqual(load(id).checkpoint,{scene:2})
  return r
 }
 function clear(id){
  now+=31000
  save(id,(s,l)=>{s.cash+=12;l.ore+=8;l.quarryClears=(l.quarryClears||0)+1;l.quarryReady=621355968000000000+(now+30000)*10000})
 }
 return {act,clear,load,save,view:port.view,row,advance:ms=>now+=ms,db}
}

test('quarry clears match lab, pay for weapon and tide training through normal saves',t=>{
 const {clear,act,save,load}=setup(t,[[5]])
 for(let i=0;i<3;i++){clear(1);act(1,'sell',8)}
 assert.equal(act(1,'claim').cash,play('adventurer').players.adventurer.cash)
 save(1,(s,l)=>{s.cash-=20;l.weaponRank=1})
 save(1,(s,l)=>{s.cash-=35;l.tideRank=1})
 assert.equal(load(1).cash,76)
 assert.equal(load(1).life.ore,0)
})
test('merchant only, server clock, new round, operating branch speeds shipping',t=>{
 const {act,advance,save,load}=setup(t,[[12]])
 for(let round=1;round<=2;round++){
  for(let i=0;i<6;i++){
   act(1,'ship',4)
   assert.throws(()=>act(1,'ship',1))
   advance(19999);assert.throws(()=>act(1,'unload'))
   advance(1);act(1,'unload');assert.throws(()=>act(1,'unload'))
   act(1,'sell',4)
  }
  act(1,'claim');assert.throws(()=>act(1,'claim'))
  if(round===1)assert.equal(load(1).cash,play('merchant').players.merchant.cash)
  assert.throws(()=>act(1,'restart'))
  advance(120000);act(1,'restart')
 }
 assert.equal(load(1).cash,48)
 save(1,(s,l)=>{s.cash-=35;l.shops=1})
 save(1,(s,l)=>{
  s.cash-=9;l.branches=Array.from({length:3},(_,i)=>({stock:i?0:3,price:7,gross:0,wages:0,cost:i?0:9,units:0,open:false,staff:false,next:0}))
 })
 save(1,(s,l)=>{l.branches[0].open=true;l.branches[0].next=Date.now()+12000})
 assert.equal(act(1,'ship',1).relief.eta,10)
})
test('stale quotes, rollback, late cargo, unpaid dividends and nonparticipants survive restart',t=>{
 const {act,view,advance,row,db}=setup(t,[[0,11],[0,13],[12],[5]])
 const untouched=row(4)
 act(3,'ship',4);act(1,'sell',11)
 assert.throws(()=>act(2,'sell',13,{at:0}))
 assert.throws(()=>act(1,'sell',1,{version:0}))
 db.exec("CREATE TRIGGER fail BEFORE UPDATE ON users BEGIN SELECT RAISE(ABORT,'disk error'); END")
 assert.throws(()=>act(2,'sell',13),/disk error/)
 assert.equal(view(1).bonus,0);assert.equal(view(2).delivered,11)
 db.exec('DROP TRIGGER fail')
 assert.equal(act(2,'sell',13).cash,40)
 assert.equal(view(1).bonus,3);assert.equal(view(2).bonus,3)
 assert.throws(()=>act(1,'sell',1))
 advance(120000);act(1,'restart')
 assert.throws(()=>act(3,'unload',0,{round:1}))
 assert.equal(act(3,'unload').ore,4)
 assert.equal(act(1,'claim').cash+act(2,'claim').cash,90)
 assert.deepEqual(row(4),untouched)
})
test('mixed play shares one budget and matches lab contributions',t=>{
 const {act,clear,advance,view}=setup(t,[[5],[12]])
 for(let i=0;i<2;i++){
  act(2,'ship',4)
  clear(1);act(1,'sell',8)
  advance(20000);act(2,'unload');act(2,'sell',4)
 }
 const lab=play('mixed').players
 assert.equal(view(1).contribution,16)
 assert.equal(view(2).contribution,8)
 assert.equal(act(1,'claim').cash,lab.adventurer.cash)
 assert.equal(act(2,'claim').cash,lab.merchant.cash)
})

test('limited supply, no negative or fractional stock, no gold overdraft',t=>{
 const {act,advance,row}=setup(t,[[5],[100]])
 const before=row(1)
 for(const n of [0,-1,1.5,2,5,'1',null])assert.throws(()=>act(1,'ship',n))
 assert.throws(()=>act(1,'sell',1))
 assert.deepEqual(row(1),before)
 for(let i=0;i<6;i++){act(2,'ship',4);advance(20000);act(2,'unload')}
 assert.throws(()=>act(1,'ship',1))
 advance(40000);assert.equal(act(1,'ship',1).cash,2)
})
for(const [name,order,total,cash] of [['south first',[0,2,1,3],44,53],['market first',[2,0,1,3],56,56]]){
 test('priority route: '+name,t=>{
  const {act,advance,view}=setup(t,[[17]])
  let seconds=0
  for(const [i,zone] of order.entries()){
   const ship=act(1,'ship',6,{zone})
   seconds+=ship.relief.eta
   advance(ship.relief.eta*1000-1)
   assert.throws(()=>act(1,'direct',6,{zone}))
   advance(1)
   const result=act(1,'direct',6,{zone})
   assert.equal(result.ore,0)
   assert.deepEqual(result.relief.zones,[0,1,2,3].map(z=>order.slice(0,i+1).includes(z)?6:0))
   assert.throws(()=>act(1,'direct',6,{zone}))
  }
  assert.equal(seconds,total)
  assert.equal(act(1,'claim').cash,cash)
  advance(120000);act(1,'restart')
  assert.deepEqual(view(1).zones,[0,0,0,0])
 })
}
test('co-op: partial direct sale keeps surplus, stale requests preserve cargo, no fabricated discounts',t=>{
 const {act,advance,view,row}=setup(t,[[17],[0,8]])
 assert.throws(()=>act(1,'ship',6,{zone:4}))
 const order=act(1,'ship',6,{zone:2,cost:0,eta:0})
 assert.equal(order.cash,2);assert.equal(order.relief.eta,20)
 act(2,'sell',4,{zone:2})
 advance(20000)
 assert.throws(()=>act(1,'direct',6,{zone:2,at:0}))
 assert.equal(view(1).cargo,6)
 const r=act(1,'direct',2,{zone:2})
 assert.equal(r.ore,4);assert.equal(r.cash,10)
 assert.deepEqual(view(2).zones,[0,0,6,0])
 assert.throws(()=>act(2,'sell',1,{zone:2}))
 assert.equal(row(2).gold,16)
 assert.equal(act(1,'ship',4,{zone:0}).cash,2)
})
test('v1 in-progress relief migration is idempotent and preserves cargo',t=>{
 const {db,act}=setup(t,[[20,10]])
 act(1,'sell',10);act(1,'ship',4)
 db.exec('DROP TABLE relief_districts')
 const query=method=>(q,...a)=>db.prepare(q)[method](...a)
 for(let i=0;i<2;i++){
  const p=relief(db,query('get'),query('run'),query('all'))
  assert.deepEqual(p.view(1).zones,[6,4,0,0])
  assert.equal(p.view(1).cargo,4)
 }
})
