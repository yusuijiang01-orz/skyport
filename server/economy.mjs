import {stores} from './stores.mjs'
import {validate as pigCheck,legacyUsed} from './pig-rules.mjs'
import {validate as fishCheck} from './fish-rules.mjs'
const gardenSeconds={pumpkin:60,wheat:65,corn:90,radish:75}
const gardenGoods=['wheat','corn','radish']
import {readFileSync} from 'node:fs'
const SCALE=10000, pool=1000000*SCALE, depth=10000
const fee=Number(process.env.SKYPORT_FEE_BPS??200)
if(!Number.isInteger(fee)||fee<0||fee>2500)throw Error('Invalid SKYPORT_FEE_BPS')
const config=JSON.parse(readFileSync(new URL('town.json',import.meta.url),'utf8'))
export const units=x=>Math.round(x*SCALE), fixed=x=>units(x)/SCALE
const goldMax=9999999
const due=x=>Number(x||0)/10000-62135596800000
function requireOk(ok,msg='金币收支未核对，请刷新后重试'){
 if(!ok)throw Object.assign(Error(msg),{status:400})
}
// Mirror ItemIds and the serialized Int32 fields in Items.cs.
const itemIds=new Set(['hoe','watering_can','seed_pumpkin','seed_wheat','seed_corn','seed_radish',
 'pumpkin','wheat','corn','radish','piglet','citrus','feed','fish','flour','bread'])
const amounts=['count','durability','maxDurability','quality','water','capacity']
const stackFields=['itemId','stackId',...amounts]
const itemKeys=['items','itemSchema','starterClaimed']
function shape(value,keys){
 return value!==null&&typeof value==='object'&&!Array.isArray(value)&&
  Object.keys(value).length===keys.length&&keys.every(k=>Object.hasOwn(value,k))
}
function inventory(items){
 const valid=ok=>requireOk(ok,'背包或快捷栏格式无效')
 valid(shape(items,['stacks','hotbar'])&&Array.isArray(items.stacks))
 const stacks=new Map(),goods=new Set()
 for(const s of items.stacks){
  valid(shape(s,stackFields)&&itemIds.has(s.itemId))
  valid(typeof s.stackId==='string'&&s.stackId.trim().length>0&&!stacks.has(s.stackId))
  valid(amounts.every(k=>Number.isInteger(s[k])&&s[k]>=0&&s[k]<=2147483647))
  const can=s.itemId==='watering_can',tool=can||s.itemId==='hoe'
  valid(tool?s.count===1:s.count>0&&!goods.has(s.itemId))
  valid(s.durability<=s.maxDurability&&(tool?s.maxDurability>0:s.maxDurability===0))
  valid(s.water<=s.capacity&&(can?s.capacity>0:s.capacity===0))
  if(!tool)goods.add(s.itemId)
  stacks.set(s.stackId,s)
 }
 const h=items.hotbar
 valid(shape(h,['slots','selected','collapsed'])&&Array.isArray(h.slots)&&h.slots.length===5)
 valid(Number.isInteger(h.selected)&&h.selected>=0&&h.selected<5&&typeof h.collapsed==='boolean')
 const bound=new Set()
 for(const id of h.slots){
  if(id==='')continue
  valid(stacks.has(id)&&!bound.has(id))
  bound.add(id)
 }
 return stacks
}
function itemChange(old,next,plantPumpkin,seedKind,watered){
 const a=old.life||{},b=next.life
 // Omission means an older writer. Explicit null must never clear a stored value.
 for(const key of itemKeys)if(!Object.hasOwn(b,key)&&Object.hasOwn(a,key))b[key]=a[key]
 if(!itemKeys.some(k=>Object.hasOwn(b,k)))return
 const claimed=Object.hasOwn(b,'starterClaimed')?b.starterClaimed:false
 const schema=Object.hasOwn(b,'itemSchema')?b.itemSchema:0
 requireOk((schema===0||schema===1)&&schema>=(a.itemSchema??0),'背包版本无效')
 requireOk(typeof claimed==='boolean'&&(!a.starterClaimed||claimed),'礼包状态无效')
 const before=Object.hasOwn(a,'items')?inventory(a.items):new Map()
 const after=inventory(b.items)
 // Derive the expected inventory from the committed snapshot, never from client deltas.
 if(watered){
  const can=[...before.values()].find(s=>s.itemId==='watering_can')
  requireOk(can?.water>0)
  before.set(can.stackId,{...can,water:can.water-1})
 }
 if(plantPumpkin||seedKind){
  requireOk(a.starterClaimed===true,'请先领取新手礼包')
  const seed=[...before.values()].find(s=>s.itemId==='seed_'+(seedKind||'pumpkin'))
  requireOk(seed,'南瓜种子不足')
  if(seed.count===1)before.delete(seed.stackId)
  else before.set(seed.stackId,{...seed,count:seed.count-1})
 }
 if(claimed&&!a.starterClaimed){
  requireOk(schema===1,'领取礼包时背包版本无效')
  requireOk(next.cash===old.cash&&next.count===(old.count??0),'领取礼包时不能同时结算金币或任务')
  const kit=new Map([['hoe',[1,100,100,0,0,0]],['watering_can',[1,100,100,0,5,5]],
   ['seed_pumpkin',[3,0,0,0,0,0]]])
  // Accept the previous three-item kit from older clients as well.
  if(after.size===6)for(const seed of ['seed_corn','seed_wheat','seed_radish'])kit.set(seed,[3,0,0,0,0,0])
  requireOk(before.size===0&&after.size===kit.size,'初始礼包数量不匹配')
  for(const s of after.values()){
   const expected=kit.get(s.itemId)
   requireOk(expected&&amounts.every((k,i)=>s[k]===expected[i]),'初始礼包内容不匹配')
   kit.delete(s.itemId)
  }
  return
 }
 let cost=0
 if(!seedKind&&!plantPumpkin&&!watered&&a.starterClaimed){
  for(const [id,s] of after){
   const prev=before.get(id)
   if(s.itemId==='watering_can'&&prev&&s.water===prev.capacity&&s.water>prev.water)
    before.set(id,{...prev,water:s.water})
   if((prev?prev.itemId===s.itemId:id===s.itemId)&&s.itemId.startsWith('seed_')&&s.count===(prev?.count||0)+3&&s.quality===0){
    requireOk(!cost&&old.cash>=2&&next.cash===old.cash-2)
    cost=2
    before.set(id,prev?{...prev,count:s.count}:s)
   }
  }
 }
 requireOk(before.size===after.size,'背包数量变化无效')
 for(const [id,s] of after){
  const prior=before.get(id)
  requireOk(prior&&stackFields.every(k=>s[k]===prior[k]),'背包物品变化无效')
 }
 return cost
}
// Verify each individual town transition. Never credit a balance supplied by a save alone.
function townChange(old,next,now){
 const a=old.life||{},b=next.life
 requireOk(b&&Array.isArray(b.ready)&&b.ready.length===3&&Array.isArray(b.stock)&&b.stock.length===3)
 for(const key of ['branches','produce','feed','pigs','fishing','bread','flour','dishes'])if(!(key in b)&&key in a)b[key]=a[key]
 const harvested=[0,0,0]
 let watered=false,seedKind=''
 const farmHarvest=[0,0,0]
 let farmCost=0,plantPumpkin=false
 function idle(p){return p&&p.cropId===''&&p.readyAtMs===0&&Number.isSafeInteger(p.cycle)&&p.cycle>=0}
 function farmShape(f){return f&&f.initialized===true&&Array.isArray(f.plots)&&f.plots.length===9}
 function migrateFarm(legacy,f){
  requireOk(farmShape(f),'农场存档无效')
  const ids=['pumpkin','pig','fruit']
  for(let i=0;i<9;i++){
   const p=f.plots[i],ready=legacy?.[i]
   requireOk(p&&Number.isSafeInteger(p.cycle)&&p.cycle>=0,'农场地块无效')
   if(i<3&&ready){
    const at=Math.ceil(due(ready))
    requireOk(p.cropId===ids[i]&&p.cycle===1&&Number.isSafeInteger(p.readyAtMs)&&Math.abs(p.readyAtMs-at)<=1,'旧农场迁移不匹配')
   }else requireOk(idle(p),'旧农场迁移包含额外地块')
  }
 }
 let oldFarm=a.farm||null,nextFarm=b.farm||null
 if(oldFarm&&!nextFarm){b.farm=oldFarm;nextFarm=oldFarm}
 if(!oldFarm&&nextFarm)migrateFarm(a.ready,nextFarm)
 else if(oldFarm||nextFarm){
  requireOk(farmShape(oldFarm)&&farmShape(nextFarm),'农场存档无效')
  let changes=0
  for(let i=0;i<9;i++){
   const before=oldFarm.plots[i],after=nextFarm.plots[i]
   requireOk(before&&after&&Number.isSafeInteger(before.cycle)&&before.cycle>=0&&Number.isSafeInteger(after.cycle)&&after.cycle>=0,'农场地块无效')
   requireOk(typeof (after.tilled??false)==='boolean'&&typeof (after.dry??false)==='boolean')
   const same=before.cycle===after.cycle&&before.cropId===after.cropId
   if(same&&before.readyAtMs===after.readyAtMs&&!!before.tilled===!!after.tilled&&!!before.dry===!!after.dry)continue
   changes++
   requireOk(changes===1,'每次只能操作一块农田')
   if(idle(before)&&idle(after)&&same&&!before.tilled&&after.tilled&&!after.dry)continue
   if(after.dry||before.dry){
    requireOk(a.starterClaimed&&before.tilled&&after.tilled&&Object.hasOwn(gardenSeconds,after.cropId))
    requireOk(Number.isSafeInteger(after.readyAtMs)&&Math.abs(after.readyAtMs-now-gardenSeconds[after.cropId]*1000)<=5000)
    if(before.dry){requireOk(!after.dry&&same);watered=true}
    else{requireOk(idle(before)&&after.cycle===before.cycle+1);seedKind=after.cropId}
    continue
   }
   if(idle(before)&&!after.tilled&&typeof after.cropId==='string'&&['pumpkin','pig','fruit'].includes(after.cropId)&&after.cycle===before.cycle+1){
    const index=after.cropId==='pumpkin'?0:after.cropId==='pig'?1:2
    const seconds=index===0?Math.max(60,config.growth[0]):config.growth[index]
    const at=after.readyAtMs
    requireOk(Number.isSafeInteger(at)&&at>=now+seconds*1000-5000&&at<=now+seconds*1000+5000,'种植时间不匹配')
    farmCost+=config.cost[index]
    plantPumpkin=index===0
   }else if(typeof before.cropId==='string'&&!after.tilled&&['pumpkin','pig','fruit',...gardenGoods].includes(before.cropId)&&before.readyAtMs>0&&before.cycle===after.cycle&&after.cropId===''&&after.readyAtMs===0){
    requireOk(before.readyAtMs<=now+2000,'作物尚未成熟')
    const index=before.cropId==='pumpkin'?0:before.cropId==='pig'?1:2
    const pos=gardenGoods.indexOf(before.cropId)
    if(pos>=0){harvested[pos]=3;continue}
    farmHarvest[index]+=index===1?1:3
   }else requireOk(false,'农田状态变化无效')
  }
 }
 farmCost+=itemChange(old,next,plantPumpkin,seedKind,watered)||0
 const shop=stores(a,b,now)
 const livestock=shop.cash+pigCheck(a,b,now)+fishCheck(a,b,now)
 const d=k=>(b[k]??0)-(a[k]??0)
 const integer=n=>Number.isSafeInteger(n)&&n>=0&&n<=goldMax
 for(const n of [next.cash,next.count,b.kills,b.gear,b.ore,b.shops,b.sold,b.inventory,...b.stock])requireOk(integer(n))
 const changed=k=>Number(!!next[k])-Number(!!old[k])
 const kills=d('kills'),parcel=changed('parcel')<0,medicine=changed('delivery')<0
 const shift=a.shiftEnd&&!b.shiftEnd?1:0
 requireOk((kills===0||kills===1)&&next.count-(old.count||0)===kills+shift+Number(parcel)+Number(medicine))
 function timer(key,seconds){
  if(b[key]===a[key]||!b[key])return false
  requireOk(!a[key]||due(a[key])<=now+2000)
  requireOk(due(b[key])>=now+seconds*1000-5000)
  return true
 }
 for(const key of ['nextMine','nextRuin'])requireOk(!a[key]||b[key]>=a[key])
 const mine=Number(timer('nextMine',40)),ruin=Number(timer('nextRuin',120))
 for(const key of ['quarryClears','quarryOrders','quarryReady','amber'])if(!(key in b)&&key in a)b[key]=a[key]
 const clears=d('quarryClears'),commissions=d('quarryOrders')
 if(!Object.hasOwn(b,'harborRescued')&&a.harborRescued)b.harborRescued=true
 requireOk(typeof (b.harborRescued??false)==='boolean'&&(!a.harborRescued||b.harborRescued),'码头航线状态无效')
 if(b.harborRescued&&!a.harborRescued)requireOk(clears===1,'请先完成港口救援')
 requireOk([b.quarryClears??0,b.quarryOrders??0].every(integer)&&
  (b.quarryOrders??0)<=(b.quarryClears??0)&&[0,1].includes(clears)&&[0,1].includes(commissions)&&clears+commissions<=1,
  '采石场结算次数不正确')
 // Legacy saves lack amber. Only a clear can yield it, and each spend
 // has exactly one destination (stock, weapon, or a sale).
 const amber=d('amber')
 requireOk(integer(b.amber===undefined?0:b.amber)&&(clears?[0,1,2]:[-1,0]).includes(amber),'琥珀数量无效')
 if(clears){
  const ready=due(b.quarryReady)
  requireOk(now>=due(a.quarryReady)-1500&&ready>=now+25000&&ready<=now+45000,'采石场仍在冷却')
  requireOk(!kills&&!mine&&d('ore')===8&&d('gear')===0,'采石场通关物品不匹配')
 }else requireOk((b.quarryReady??0)===(a.quarryReady??0),'采石场冷却不能单独修改')
 if(commissions)requireOk((a.quarryOrders??0)<(a.quarryClears??0)&&!mine&&!kills&&
  (a.ore??0)>=4&&d('ore')===-4&&d('gear')===0,'采石场委托需要通关凭证和四块矿石')

 if(shift)requireOk(due(a.shiftEnd)<=now+2000)
 timer('shiftEnd',30)
 let delta=30*(kills+Number(medicine))+config.deliveryPay*Number(parcel)+5*shift-farmCost+livestock+12*clears+18*commissions
 // Permanent weapon rank is distinct from equipment goods and cannot mint gold.
 // An old client omitting the new field must preserve the saved rank.
 const previousWeapon=a.weaponRank??0
 if(!Object.hasOwn(b,'weaponRank'))b.weaponRank=previousWeapon
 const weapon=b.weaponRank,weaponPrices=[20,55,120,240]
 let trainingCost=0
 requireOk(Number.isSafeInteger(previousWeapon)&&previousWeapon>=0&&previousWeapon<=4&&Number.isSafeInteger(weapon)&&weapon>=0&&weapon<=4&&[0,1].includes(weapon-previousWeapon),'武器阶级无效')
 if(weapon>previousWeapon){
  const cost=weaponPrices[previousWeapon]-(amber===-1&&!shop.amber?15:0)
  requireOk(old.cash>=cost,'武器升阶金币不足')
  trainingCost+=cost
 }
 // An independently trained skill has the same durable, paid rank invariant.
 const previousTide=a.tideRank??0
 if(!Object.hasOwn(b,'tideRank'))b.tideRank=previousTide
 const tide=b.tideRank,tidePrices=[35,90]
 requireOk(Number.isSafeInteger(previousTide)&&previousTide>=0&&previousTide<=2&&Number.isSafeInteger(tide)&&tide>=0&&tide<=2&&[0,1].includes(tide-previousTide),'潮刃阶级无效')
 if(tide>previousTide)trainingCost+=tidePrices[previousTide]
 requireOk(trainingCost<=old.cash,'升阶金币不足')
 if(amber===-1&&!shop.amber&&weapon===previousWeapon)delta+=10
 delta-=trainingCost

 const listing=Number(timer('auctionEnd',30)),auction=!!a.auctionEnd&&!b.auctionEnd
 if(auction){requireOk(due(a.auctionEnd)<=now+2000&&integer(b.bid)&&b.bid>=6&&b.bid<=52);delta+=b.bid}
 const ore=kills+2*mine+8*clears-4*commissions-d('ore'),gear=ruin+Math.floor(b.kills/2)-Math.floor((a.kills||0)/2)-listing-d('gear')
 if(gear===-1)requireOk(ore===3)
 else{requireOk(ore>=0&&gear>=0);delta+=2*ore+8*gear}
 let wholesale=0
 const goods=b.produce??[0,0,0]
 requireOk(Array.isArray(goods)&&goods.length===3&&goods.every(integer))
 for(const k of ['bread','flour','dishes','feed'])requireOk(integer(b[k]??0))
 const used=goods.map((n,i)=>(a.produce?.[i]||0)+harvested[i]-n)
 const flour=d('flour'),bread=d('bread'),dishes=d('dishes')
 if(flour>0){requireOk(flour===1);used[0]--}
 if(bread>0)requireOk(bread<=2&&flour===-1)
 if(d('feed')>0&&!(b.pigs?.op==='sack'&&b.pigs.rev===(a.pigs?.rev??0)+1))used[1]--
 if(dishes>0){
  requireOk(dishes<=2)
  if(!a.fishing?.fish.some((n,i)=>i<6&&n>b.fishing.fish[i]))used[2]--
 }
 requireOk(used.every(integer))
 wholesale=used[0]*3+used[1]*4+used[2]*3
 delta+=Math.max(0,-bread-shop.used)*5+Math.max(0,-dishes)*6
 for(let i=0;i<3;i++){
  const previous=a.ready?.[i]||0,ready=b.ready[i]
  if(a.farm||b.farm)requireOk(previous===ready)
  let grown=farmHarvest[i]
  if(i===1&&b.pigs?.op==='collect'&&b.pigs.rev===(a.pigs?.rev??0)+1)grown++
  if(!previous&&ready){requireOk(due(ready)>=now+config.growth[i]*1000-5000);delta-=config.cost[i]}
  else if(previous&&!ready){requireOk(due(previous)<=now+2000);grown=i===1?1:3}
  else requireOk(previous===ready)
  const sold=(a.stock?.[i]||0)+grown-b.stock[i]-(i===1?legacyUsed(a,b):0)
  requireOk(sold>=0);wholesale+=sold*config.sale[i]
 }
 const sold=d('sold'),listed=d('inventory')+sold
 requireOk(listed>=0&&listed<=wholesale&&sold>=0&&sold<=(a.inventory||0))
 if(sold)requireOk(a.shops>0&&due(a.nextSale)<=now+2000)
 requireOk(b.shops<=3&&[0,1].includes(d('shops')))
 delta+=wholesale-listed+Math.floor(1.5*b.sold)-Math.floor(1.5*(a.sold||0))-d('shops')*b.shops*config.shop
 if(changed('manor'))delta+=next.manor?-64:56
 requireOk(changed('boat')>=0&&(!a.yacht||b.yacht))
 if(changed('boat'))delta-=120
 if(!a.yacht&&b.yacht)delta-=config.yacht
 // Food and rent are additional sinks, never sources.
 requireOk(next.cash<=old.cash+delta)
 return kills+Number(parcel)+Number(medicine)
}
export function economy(db,get,run,all,base){
 db.exec('BEGIN IMMEDIATE')
 try{
  if(!all('PRAGMA table_info(users)').some(c=>c.name==='gold')){
   db.exec(`ALTER TABLE users ADD COLUMN gold INTEGER NOT NULL DEFAULT 0;
    ALTER TABLE users ADD COLUMN rewardTime INTEGER NOT NULL DEFAULT 0;
    CREATE TABLE mint(id INTEGER PRIMARY KEY,anchor INTEGER NOT NULL,issued INTEGER NOT NULL);
    CREATE TABLE swaps(id INTEGER PRIMARY KEY,uid INTEGER,nonce TEXT,at INTEGER,amount INTEGER,diamonds INTEGER,fee INTEGER,rate INTEGER,UNIQUE(uid,nonce));
    CREATE INDEX walletHistory ON swaps(uid,id);`)
   for(const row of all('SELECT id,save,cash FROM users')){
    const s=JSON.parse(row.save||'null'),gold=Math.round(s?.cash??config.startCash)
    requireOk(Number.isSafeInteger(gold)&&gold>=0)
    if(s)s.cash=gold
    run('UPDATE users SET gold=?,cash=?,save=? WHERE id=?',gold,fixed(row.cash),s?JSON.stringify(s):null,row.id)
   }
   run('UPDATE orders SET stake=round(stake,4)')
   run('INSERT INTO mint VALUES(1,?,?)',Math.max(config.startCash,totalGold()),pool)
  }
  db.exec('COMMIT')
 }catch(e){db.exec('ROLLBACK');throw e}
 db.exec('CREATE TABLE IF NOT EXISTS retail_history(uid INTEGER,version INTEGER,at INTEGER,turnover INTEGER,PRIMARY KEY(uid,version))')
 const {anchor,issued}=get('SELECT * FROM mint WHERE id=1')
 function totalGold(){return get('SELECT coalesce(sum(gold),0) n FROM users').n}
 function backing(){
  const gold=totalGold()
  let reserve=issued-get('SELECT coalesce(sum(round(cash*10000)),0) AS n FROM users').n
  let risk=0
  for(const t of all('SELECT * FROM orders')){
   reserve-=units(t.stake)
   // Reserve maximal profit at the engine's hard price limits, including unfilled orders.
   const edge=t.side===1?5:.2,entry=t.entry||base[t.asset]*(t.side===1?.2:5)
   risk+=Math.ceil(Math.max(0,(edge*base[t.asset]/entry-1)*t.side*t.stake*t.lev)*SCALE)
  }
  const rate=Math.max(1,Math.min(1e8,Math.floor(1e8*(anchor+depth)/(gold+depth))))
  return {rate,gold,reserve,free:reserve-risk,issued,fee}
 }
 function save(u,b){
  db.exec('BEGIN IMMEDIATE')
  try{
   const row=get('SELECT gold,save,rewardTime,version FROM users WHERE id=?',u.id)
   if(!row||row.version!==b.version)throw Object.assign(Error('其他设备已更新，请刷新'),{status:409})
   requireOk(typeof b.save==='string'&&b.schema===2,'请刷新至新版客户端')
   const next=JSON.parse(b.save),old=JSON.parse(row.save||'null')||{cash:row.gold},now=Date.now()
   const events=townChange(old,next,now)
   const revenue=stores(old.life||{},next.life,now).sales
   if(revenue)run('INSERT INTO retail_history VALUES(?,?,?,?)',u.id,b.version+1,now,revenue)
   const rewardTime=Math.max(now-12000,row.rewardTime)+events*1000
   requireOk(rewardTime<=now,'奖励结算过快')
   const result=run('UPDATE users SET gold=?,save=?,version=version+1,rewardTime=? WHERE id=? AND version=?',next.cash,JSON.stringify(next),rewardTime,u.id,row.version)
   if(result.changes!==1)throw Object.assign(Error('其他设备已更新，请刷新'),{status:409})
   db.exec('COMMIT')
   return {version:row.version+1}
  }catch(e){db.exec('ROLLBACK');throw e}
 }
 function wallet(uid){
  const u=get('SELECT cash,gold,version FROM users WHERE id=?',uid)
  return {...backing(),coins:u.gold,diamonds:units(u.cash),version:u.version,
   history:all('SELECT amount,diamonds,fee,at,rate FROM swaps WHERE uid=? ORDER BY id DESC LIMIT 12',uid)}
 }
 function swap(uid,b){
  requireOk(typeof b.nonce==='string'&&/^[a-z0-9-]{16,64}$/i.test(b.nonce))
  db.exec('BEGIN IMMEDIATE')
  try{
   const prev=get('SELECT amount FROM swaps WHERE uid=? AND nonce=?',uid,b.nonce)
   if(prev){requireOk(prev.amount===b.amount);db.exec('COMMIT');return wallet(uid)}
   const w=wallet(uid),n=b.amount
   requireOk(w.version===b.version,'存档已变化，请重新打开兑换')
   requireOk(w.rate===b.rate&&fee===b.fee,'汇率变化，请重新确认')
   requireOk(Number.isSafeInteger(n)&&n!==0&&Math.abs(n)<=goldMax,'请输入整数金币')
   const coins=w.coins-n
   requireOk(coins>=0&&coins<=goldMax,'金币余额不足或超出容量')
   // Signed gold input. Rounding always favors the reserve; never round up a payout.
   const raw=Math.abs(n)*w.rate
   const net=n>0?Number(BigInt(raw)*BigInt(10000-fee)/100000000n):-Math.ceil(raw/(10000-fee))
   const cost=n>0?Math.floor(raw/10000)-net:-net-Math.ceil(raw/10000)
   requireOk(net!==0,'兑换数量太小')
   requireOk(net<=w.free,'可兑换钻石储备不足')
   requireOk(w.diamonds+net>=0,'可用钻石不足')
   const s=JSON.parse(get('SELECT save FROM users WHERE id=?',uid).save||'null')
   requireOk(s&&s.cash===w.coins,'请先同步城镇存档')
   s.cash=coins
   run('UPDATE users SET cash=?,gold=?,save=?,version=version+1 WHERE id=?',(w.diamonds+net)/SCALE,coins,JSON.stringify(s),uid)
   run('INSERT INTO swaps(uid,nonce,at,amount,diamonds,fee,rate) VALUES(?,?,?,?,?,?,?)',uid,b.nonce,Date.now(),n,net,cost,w.rate)
   db.exec('COMMIT')
  }catch(e){db.exec('ROLLBACK');throw e}
  return wallet(uid)
 }
 return {save,wallet,swap,backing,start:config.startCash}
}
