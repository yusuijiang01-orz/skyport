/**
 * Isolated balancing lab, not a game/server entry point.
 * All money/items are fictional scratch fixtures. A turn represents merchant
 * delivery latency, not a real clock. No live account, database, API, assets.
 * For real implementation mine receipts must come from authoritative gameplay.
 */
import {fileURLToPath} from 'node:url';
import {resolve} from 'node:path';
const TARGET=24, FUND=90, IMPORT_COST=3, CHUNK=4;
const invariant=(ok,why)=>{if(!ok)throw new Error(why);};
const integer=(x)=>Number.isSafeInteger(x)&&x>=0;
export class PortCrisis {
 constructor(players){
  invariant(players&&Object.keys(players).length>0,'players required');
  this.players=Object.fromEntries(Object.entries(players).map(([id,p])=>{
   invariant(integer(p.cash)&&integer(p.ore??0),'invalid starting inventory');
   return [id,{cash:p.cash,ore:p.ore??0,contributed:0,reliefIncome:0,tradeCost:0,clears:0}];
  }));
  this.turn=0;this.recovered=0;this.fund=FUND;this.source=TARGET;
  this.inTransit=[];this.completed=false;this.receipts=new Set();
  this.events=[];
 }
 player(id){invariant(Object.hasOwn(this.players,id),'unknown player');return this.players[id];}
 // Quote per unit, not a stale cart-wide quote. The first three city districts
 // have priority; ore delivered after half the stock is restored is worth less.
 unitPrice(at){return at<12?4:3;}
 quote(n){invariant(integer(n)&&n>0&&n<=TARGET-this.recovered,'not needed');
  return Array.from({length:n},(_,i)=>this.unitPrice(this.recovered+i)).reduce((a,b)=>a+b,0);
 }
 mineReceipt(id,key){
  const p=this.player(id);invariant(typeof key==='string'&&key&&!this.receipts.has(key),'duplicate/invalid mine receipt');
  // Same reward scale as current quarry. One controlled receipt simulates
  // the existing clear; not an instruction to grant this on a public client.
  this.receipts.add(key);p.ore+=8;p.cash+=12;p.clears++;
  this.events.push({turn:this.turn,type:'mine-receipt',id,ore:8,cash:12});
 }
 dispatch(id,n=CHUNK){
  const p=this.player(id);invariant(!this.completed,'crisis resolved');
  invariant(integer(n)&&n>=1&&n<=CHUNK&&this.source>=n,'convoy stock or capacity');
  invariant(p.cash>=n*IMPORT_COST,'not enough gold');
  // No forced loss if somebody restores the city before arrival: incoming ore
  // is player property and remains usable or sellable at ordinary prices.
  p.cash-=n*IMPORT_COST;p.tradeCost+=n*IMPORT_COST;this.source-=n;
  this.inTransit.push({id,n,arrives:this.turn+2});
  this.events.push({turn:this.turn,type:'convoy-departed',id,n,cost:n*IMPORT_COST,arrives:this.turn+2});
 }
 advance(){
  this.turn++;
  const arrived=this.inTransit.filter(x=>x.arrives<=this.turn);
  this.inTransit=this.inTransit.filter(x=>x.arrives>this.turn);
  for(const x of arrived){
   this.player(x.id).ore+=x.n;
   this.events.push({turn:this.turn,type:'convoy-arrived',id:x.id,n:x.n});
  }
 }
 deliver(id,n){
  const p=this.player(id);invariant(!this.completed,'crisis resolved');
  invariant(integer(n)&&n>0&&n<=p.ore&&n<=TARGET-this.recovered,'incorrect delivery');
  const reward=this.quote(n);invariant(this.fund>=reward,'contract funding unavailable');
  p.ore-=n;p.cash+=reward;p.reliefIncome+=reward;p.contributed+=n;
  this.recovered+=n;this.fund-=reward;
  this.events.push({turn:this.turn,type:'ore-delivered',id,n,reward,restored:this.recovered,districts:this.districts});
  if(this.recovered===TARGET)this.finish();
 }
 get districts(){return Math.floor(this.recovered/6);}
 finish(){
  invariant(!this.completed&&this.recovered===TARGET&&this.fund===6,'invalid closure');
  // Fixed six-coin public rebate allocated by actual contribution: distribute
  // integer remainders deterministically, never pay merely for last hit.
  const contributors=Object.entries(this.players).filter(([,p])=>p.contributed>0);
  const awards=contributors.map(([id,p])=>({id,bonus:Math.floor(6*p.contributed/TARGET),rem:(6*p.contributed)%TARGET}));
  let remaining=6-awards.reduce((s,a)=>s+a.bonus,0);
  awards.sort((a,b)=>b.rem-a.rem||a.id.localeCompare(b.id));
  for(let i=0;i<remaining;i++)awards[i].bonus++;
  for(const a of awards){const p=this.player(a.id);p.cash+=a.bonus;p.reliefIncome+=a.bonus;this.fund-=a.bonus;}
  this.completed=true;this.events.push({turn:this.turn,type:'city-restored',districts:4,awards:awards.map(({id,bonus})=>({id,bonus}))});
 }
 snapshot(){return structuredClone({turn:this.turn,recovered:this.recovered,fund:this.fund,source:this.source,completed:this.completed,districts:this.districts,players:this.players,inTransit:this.inTransit,events:this.events});}
}
export function play(style){
 const lab=new PortCrisis(style==='mixed'?{adventurer:{cash:5},merchant:{cash:12}}:style==='merchant'?{merchant:{cash:12}}:{adventurer:{cash:5}});
 if(style==='adventurer'){
  for(let i=0;i<3;i++){lab.mineReceipt('adventurer','mine-'+i);lab.deliver('adventurer',8);lab.advance();}
 } else if(style==='merchant'){
  for(let i=0;i<6;i++){lab.dispatch('merchant');lab.advance();lab.advance();lab.deliver('merchant',4);}
 } else if(style==='mixed'){
  for(let i=0;i<3;i++){
   lab.dispatch('merchant');lab.advance();lab.advance();
   if(i<2){lab.mineReceipt('adventurer','mine-'+i);lab.deliver('adventurer',8);}
   if(!lab.completed)lab.deliver('merchant',Math.min(4,TARGET-lab.recovered));
   if(lab.completed)break;
  }
 } else throw new Error('unknown style');
 return lab.snapshot();
}
if(process.argv[1]&&resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 for(const style of ['adventurer','merchant','mixed']){
  const s=play(style);
  console.log(JSON.stringify({style,turns:s.turn,districts:s.districts,fund:s.fund,players:s.players},null,2));
 }
}
