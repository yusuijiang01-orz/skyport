// Regression of the real server save validator and retail ledger. No Unity,
// production service, account credentials, player database or seeded gold.
// Transitions mirror Civic.cs and Shops.cs; client/UI remains a separate gate.
import {DatabaseSync} from 'node:sqlite';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {test} from 'node:test';
import {economy} from '../economy.mjs';
const town=JSON.parse(readFileSync(new URL('../town.json',import.meta.url),'utf8'));
const empty=()=>({cropId:'',cycle:0,readyAtMs:0,tilled:false,dry:false});
const branch=()=>({stock:0,price:7,gross:0,wages:0,cost:0,units:0,open:false,staff:false,next:0});
const checkpoint=(scene,x,z)=>({schema:1,scene,x,z,facing:0,view:0,mineEntrance:false,returnX:0,returnZ:-42,returnFacing:0,returnView:0});
const initial=()=>({cash:town.startCash,count:0,parcel:false,checkpoint:checkpoint(1,0,-42),life:{ready:[0,0,0],stock:[0,0,0],ore:0,gear:0,kills:0,shops:0,inventory:0,sold:0,produce:[0,0,0],bread:0,flour:0,dishes:0,feed:0,food:0,weaponRank:0,tideRank:0,farm:{initialized:true,plots:Array.from({length:9},empty)},branches:Array.from({length:3},branch)}});

test('merchant earns, travels, invests, sells, upgrades and returns without corrupting save',()=>{
 const db=new DatabaseSync(':memory:');
 const read=(q,...a)=>db.prepare(q).get(...a),all=(q,...a)=>db.prepare(q).all(...a),run=(q,...a)=>db.prepare(q).run(...a);
 const realNow=Date.now;
 let now=realNow();Date.now=()=>now;
 try {
  db.exec('CREATE TABLE users(id INTEGER PRIMARY KEY,gold INTEGER,save TEXT,rewardTime INTEGER,version INTEGER,cash REAL);CREATE TABLE mint(id INTEGER PRIMARY KEY,anchor INTEGER,issued INTEGER);INSERT INTO mint VALUES(1,5,10000000000)');
  for(const id of [1,2])run('INSERT INTO users VALUES(?,?,null,0,0,0)',id,town.startCash);
  const api=economy(db,read,run,all,[100,80,140]);
  const row=(id=1)=>({...read('SELECT gold,save,version FROM users WHERE id=?',id)});
  const untouched=structuredClone(row(2));
  const wire=(state,version)=>({save:JSON.stringify(state),schema:2,version});
  let version=api.save({id:1},wire(initial(),0)).version;
  const saved=()=>JSON.parse(row().save);
  function change(fn){
   const s=saved();fn(s,s.life.branches[0]);
   version=api.save({id:1},wire(s,version)).version;
   assert.equal(row().gold,s.cash);assert.equal(row().version,version);
   assert.deepEqual(row(2),untouched,'different player must be unchanged');
   return saved();
  }
  function reject(fn,status=400,stale=false){
   const before=row(),ledger=all('SELECT * FROM retail_history');
   const s=saved();fn(s,s.life.branches[0]);
   assert.throws(()=>api.save({id:1},wire(s,stale?version-1:version)),e=>e.status===status);
   assert.deepEqual(row(),before,'rejected save must be atomic');
   assert.deepEqual(all('SELECT * FROM retail_history'),ledger,'rejected sale must not affect retail ledger');
  }
  // Bankrupt newcomer: earn startup capital via normal port delivery transitions.
  const deliveries=Math.max(1,Math.ceil((town.shop+9+town.breakfast-town.startCash)/town.deliveryPay));
  for(let i=0;i<deliveries;i++){
   change(s=>{s.parcel=true;});now+=2000;
   change(s=>{s.parcel=false;s.count++;s.cash+=town.deliveryPay;});now+=2000;
  }
  const earned=town.startCash+deliveries*town.deliveryPay;
  assert.equal(saved().cash,earned);
  const arrival=checkpoint(2,-71,4);
  const beforeTravel=saved();
  change(s=>{s.checkpoint=arrival;});
  assert.deepEqual(saved(),{...beforeTravel,checkpoint:arrival});
  // Buy a real food item and pay to open, supply and staff a shop in town.
  change(s=>{s.cash-=town.breakfast;s.life.food++;});
  reject(s=>{s.life.shops=1;});
  change(s=>{s.life.shops=1;s.cash-=town.shop;});
  reject((s,b)=>{b.stock+=3;b.cost+=9;});
  change((s,b)=>{b.stock+=3;b.cost+=9;s.cash-=9;});
  change((s,b)=>{b.staff=true;});
  change((s,b)=>{b.open=true;b.next=now+12000;});
  const invested=earned-town.breakfast-town.shop-9;
  assert.equal(saved().cash,invested);
  // Cannot credit premature sales or sell more than the shelf holds.
  const sell=(s,b,n)=>{b.stock-=n;b.units+=n;b.gross+=b.price*n;b.wages+=n;s.cash+=(b.price-1)*n;b.next=b.stock?now+12000:0;};
  reject((s,b)=>sell(s,b,1));
  now+=12000;
  reject((s,b)=>sell(s,b,4));
  reject((s,b)=>{sell(s,b,1);s.cash++;});
  change((s,b)=>sell(s,b,1));
  reject((s,b)=>sell(s,b,1),409,true); // old tab replay after new version won
  now+=24000;
  change((s,b)=>sell(s,b,2));
  const revenue=all('SELECT turnover FROM retail_history ORDER BY version').map(r=>r.turnover);
  assert.deepEqual(revenue,[7,14]);
  const b=saved().life.branches[0];
  assert.deepEqual(b,{stock:0,price:7,gross:21,wages:3,cost:9,units:3,open:true,staff:true,next:0});
  assert.equal(saved().cash,invested+18);
  // A merchant's income must be usable for real equipment growth, not just UI.
  while(saved().cash<20){
   change(s=>{s.parcel=true;});now+=2000;
   change(s=>{s.parcel=false;s.count++;s.cash+=town.deliveryPay;});now+=2000;
  }
  const purse=saved().cash;
  change(s=>{s.life.weaponRank=1;s.cash-=20;});
  assert.equal(saved().cash,purse-20);
  const citySave=saved();
  const harbor=checkpoint(1,0,-42);
  change(s=>{s.checkpoint=harbor;});
  assert.deepEqual(saved(),{...citySave,checkpoint:harbor});
  change(s=>{s.checkpoint=arrival;});
  assert.deepEqual(saved(),citySave,'round trip retains entire economy and equipment snapshot');
  reject(s=>{s.cash+=1;},409,true); // stale village tab cannot overwrite city save
  assert.equal(all('SELECT * FROM retail_history').length,2);
  console.log(`CAPITAL COMMERCE PASS: ${deliveries} orders, 1 paid shop, 3 sales, 21 turnover / 3 wages / 9 restock, weapon rank 1, city → harbor → city snapshot, independent player untouched`);
 } finally {Date.now=realNow;db.close();}
});
