import test from 'node:test'
import assert from 'node:assert/strict'
import {validate} from '../fish-rules.mjs'

const stamp=1788200012345
const prices=[3,5,8,4,7,10,6,0,12,48,0,0,24]
const life=()=>({fishing:{fish:prices.map(()=>0),released:0,lastCatchMs:0},dishes:0})

test('the old three-species bucket upgrades without granting or losing anything',()=>{
 const prev={fishing:{fish:[6,2,3],lastCatchMs:100}}
 const next=life()
 next.fishing.fish.splice(0,3,6,2,3)
 next.fishing.lastCatchMs=100
 assert.equal(validate(prev,next,stamp),0)
 next.fishing.fish[9]=1
 assert.throws(()=>validate(prev,next,stamp))
})

test('all catch slots, single payout, release and cooking restrictions',()=>{
 for(let k=0;k<prices.length;k++){
  const start=life(),caught=life(),spent=life()
  caught.fishing.lastCatchMs=spent.fishing.lastCatchMs=stamp
  caught.fishing.fish[k]=1
  assert.equal(validate(start,caught,stamp),0)
  assert.equal(validate(caught,spent,stamp),prices[k])
  spent.fishing.released=1
  assert.equal(validate(caught,spent,stamp),0)
  spent.dishes=1
  assert.throws(()=>validate(caught,spent,stamp))
  spent.fishing.released=0
  if(k<6)assert.equal(validate(caught,spent,stamp),0)
  else assert.throws(()=>validate(caught,spent,stamp))
 }
})

test('no duplicate rewards or timestamp resets',()=>{
 const prev=life(),next=life()
 prev.fishing.lastCatchMs=stamp-3000
 next.fishing.lastCatchMs=stamp
 next.fishing.fish[9]=1
 assert.throws(()=>validate(prev,next,stamp))
 prev.fishing.lastCatchMs=stamp-5000
 next.fishing.fish[12]=1
 assert.throws(()=>validate(prev,next,stamp))
 next.fishing.fish[12]=0
 next.fishing.released=1
 assert.throws(()=>validate(prev,next,stamp))
 next.fishing.released=0
 next.fishing.fish.pop()
 assert.throws(()=>validate(prev,next,stamp))
})
