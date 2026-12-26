// Same marginal prices and largest-remainder dividend as port-crisis-lab.
// Only settled inventory is spendable. No client clears, clocks or prices.
const check=(ok,message,status=400)=>{
 if(!ok)throw Object.assign(Error(message),{status})
}
export function relief(db,get,run,all){
 db.exec(`CREATE TABLE IF NOT EXISTS relief_city(
 id INTEGER PRIMARY KEY, round INTEGER, delivered INTEGER, supply INTEGER, refill INTEGER, restart INTEGER);
 INSERT OR IGNORE INTO relief_city VALUES(1,1,0,24,0,0);
 CREATE TABLE IF NOT EXISTS relief_players(
 uid INTEGER PRIMARY KEY, contribution INTEGER DEFAULT 0, cargo INTEGER DEFAULT 0,
 arrival INTEGER DEFAULT 0, bonus INTEGER DEFAULT 0);`)
 function city(now){
  const c=get('SELECT * FROM relief_city WHERE id=1')
  // An absent shipper must not block a whole server.
  if(c.refill&&now>=c.refill){c.supply=24;c.refill=0}
  return c
 }
 function view(uid,now=Date.now()){
  const {round,delivered,supply,restart,refill}=city(now)
  const p=get('SELECT * FROM relief_players WHERE uid=?',uid)
  const seconds=t=>Math.max(0,Math.ceil((t-now)/1000))
  return {round,delivered,supply,wait:seconds(restart),refill:seconds(refill),
   cargo:p?.cargo??0,eta:seconds(p?.arrival??0),bonus:p?.bonus??0,contribution:p?.contribution??0}
 }
 function dividends(){
  const rows=all('SELECT uid,contribution FROM relief_players WHERE contribution>0 ORDER BY contribution%4 DESC,uid')
  const extra=6-rows.reduce((n,p)=>n+Math.floor(p.contribution/4),0)
  for(const [index,p] of rows.entries()){
   const amount=Math.floor(p.contribution/4)+Number(index<extra)
   run('UPDATE relief_players SET bonus=bonus+? WHERE uid=?',amount,p.uid)
  }
 }
 function act(uid,b){
  db.exec('BEGIN IMMEDIATE')
  try{
   const now=Date.now(),c=city(now)
   const user=get('SELECT version,gold,save FROM users WHERE id=?',uid)
   check(user&&user.version===b.version,'存档已变化，请刷新',409)
   check(c.round===b.round,'委托已换期，请重新查看')
   const save=JSON.parse(user.save||'null')
   check(save?.life&&save.cash===user.gold,'请先同步城镇存档')
   const life=save.life
   life.ore??=0
   run('INSERT OR IGNORE INTO relief_players(uid) VALUES(?)',uid)
   const p=get('SELECT * FROM relief_players WHERE uid=?',uid)
   const n=b.amount
   let message
   switch(b.action){
    case 'ship':{
     check(!p.cargo&&c.delivered<24,'已有货船或救援已结束')
     check(Number.isInteger(n)&&n>=1&&n<=4&&n<=c.supply,'货源不足或超载')
     check(save.cash>=3*n,'金币不足')
     save.cash-=3*n;c.supply-=n
     if(!c.supply)c.refill=now+60000
     const express=life.branches?.some((s,i)=>i<life.shops&&s.open&&s.stock>0)
     p.arrival=now+(express?10000:20000);p.cargo=n
     message=express?'分店协运 · 10 秒到港':'货船出发 · 20 秒到港'
     break
    }
    case 'unload':
     check(p.cargo&&now>=p.arrival,'尚无到港货物')
     life.ore+=p.cargo;message='矿石入库 +'+p.cargo
     p.cargo=p.arrival=0
     break
    case 'sell':{
     check(c.delivered===b.at,'其他人刚刚交货，请确认新报价')
     check(Number.isInteger(n)&&n>0&&n<=life.ore&&n<=24-c.delivered,'库存或需求不足')
     const pay=3*n+Math.min(n,Math.max(0,12-c.delivered))
     life.ore-=n;save.cash+=pay;c.delivered+=n;p.contribution+=n
     message='交付 '+n+' 矿石 · +'+pay+' 金'
     if(c.delivered===24)c.restart=now+120000
     break
    }
    case 'claim':
     check(p.bonus>0,'没有待领分红')
     save.cash+=p.bonus;message='领取分红 +'+p.bonus+' 金';p.bonus=0
     break
    case 'restart':
     check(c.delivered===24&&now>=c.restart,'王城仍在休整')
     c.round++;c.delivered=c.restart=c.refill=0;c.supply=24
     run('UPDATE relief_players SET contribution=0 WHERE contribution>0')
     p.contribution=0;message='新一轮矿灾救援开始'
     break
    default:check(false,'未知港务操作')
   }
   for(const v of [life.ore,save.cash])check(Number.isSafeInteger(v)&&v>=0&&v<=9999999,'库存或金币超出容量')
   run('UPDATE relief_players SET contribution=?,cargo=?,arrival=?,bonus=? WHERE uid=?',p.contribution,p.cargo,p.arrival,p.bonus,uid)
   if(b.action==='sell'&&c.delivered===24)dividends()
   run('UPDATE relief_city SET round=?,delivered=?,supply=?,refill=?,restart=? WHERE id=1',c.round,c.delivered,c.supply,c.refill,c.restart)
   run('UPDATE users SET gold=?,save=?,version=version+1 WHERE id=?',save.cash,JSON.stringify(save),uid)
   const result={version:user.version+1,cash:save.cash,ore:life.ore,relief:view(uid,now),message}
   db.exec('COMMIT')
   return result
  }catch(e){db.exec('ROLLBACK');throw e}
 }
 return {act,view}
}
