import assert from 'node:assert/strict';
import {test} from 'node:test';
import {PortCrisis,play} from './port-crisis-lab.mjs';
const totals=s=>Object.values(s.players).reduce((a,p)=>({cash:a.cash+p.cash,ore:a.ore+p.ore,contribution:a.contribution+p.contributed,relief:a.relief+p.reliefIncome,cost:a.cost+p.tradeCost,clears:a.clears+p.clears}),{cash:0,ore:0,contribution:0,relief:0,cost:0,clears:0});
for(const style of ['adventurer','merchant','mixed']){
 test(style+' reaches full city restoration with conserved treasury and ore',()=>{
  const s=play(style),t=totals(s);
  assert.equal(s.completed,true);assert.equal(s.districts,4);assert.equal(s.fund,0);assert.equal(t.relief,90);assert.equal(t.contribution,24);
  assert.equal(t.cash,(style==='adventurer'?5:style==='merchant'?12:17)+12*t.clears+t.relief-t.cost);
  assert.equal(t.ore+s.inTransit.reduce((n,x)=>n+x.n,0)+t.contribution,8*t.clears+t.cost/3);
  for(const p of Object.values(s.players))assert.ok(p.cash>=0&&p.ore>=0&&p.contributed>0);
  if(style==='merchant')assert.equal(s.players.merchant.clears,0);
  if(style==='adventurer')assert.equal(s.players.adventurer.tradeCost,0);
 });
}
test('price changes only with actual ore, rejected actions leave state unchanged',()=>{
 const lab=new PortCrisis({a:{cash:12},b:{cash:0}});
 function reject(fn){const before=lab.snapshot();assert.throws(fn);assert.deepEqual(lab.snapshot(),before);}
 reject(()=>lab.deliver('a',4));reject(()=>lab.dispatch('b',4));reject(()=>lab.dispatch('a',5));
 lab.dispatch('a',4);reject(()=>lab.deliver('a',4));reject(()=>lab.dispatch('a',1));
 lab.advance();reject(()=>lab.deliver('a',4));lab.advance();
 assert.equal(lab.quote(4),16);lab.deliver('a',4);
 lab.mineReceipt('b','clear-1');reject(()=>lab.mineReceipt('b','clear-1'));
 lab.deliver('b',8);assert.equal(lab.districts,2);assert.equal(lab.quote(4),12);
 lab.mineReceipt('b','clear-2');lab.deliver('b',8);lab.mineReceipt('b','clear-3');
 reject(()=>lab.deliver('b',5));lab.deliver('b',4);assert.equal(lab.player('b').ore,4);
 reject(()=>lab.deliver('b',1));reject(()=>lab.dispatch('a',1));
 assert.equal(lab.fund,0);
});
test('late convoy retains purchased materials after other players restore the city',()=>{
 const lab=new PortCrisis({a:{cash:12},b:{cash:0}});
 lab.dispatch('a',4);
 for(let i=0;i<3;i++){lab.mineReceipt('b','clear-'+i);lab.deliver('b',8);}
 lab.advance();lab.advance();
 assert.equal(lab.player('a').ore,4);assert.equal(lab.player('a').reliefIncome,0);
 assert.equal(lab.player('b').reliefIncome,90);assert.equal(lab.fund,0);
});
test('1000 mixed contribution orders conserve every coin and award no repeat payouts',()=>{
 for(let s=1;s<=1000;s++){
  const lab=new PortCrisis({a:{cash:0,ore:24},b:{cash:0,ore:24},c:{cash:0,ore:24}});
  let rng=s;
  while(!lab.completed){
   rng=(rng*48271)%2147483647;
   const id=['a','b','c'][rng%3],qty=Math.min(1+rng%6,24-lab.recovered);
   lab.deliver(id,qty);
  }
  const v=lab.snapshot(),t=totals(v);
  assert.equal(t.cash,90);assert.equal(t.ore,48);assert.equal(v.districts,4);assert.equal(v.fund,0);
  assert.throws(()=>lab.deliver('a',1));assert.equal(totals(lab.snapshot()).cash,90);
 }
});
