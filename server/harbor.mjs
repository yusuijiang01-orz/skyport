import {relief} from './relief.mjs'
import {listings} from './listings.mjs'
import {visit} from './homes.mjs'
import {economy,units,fixed} from './economy.mjs'
import {DatabaseSync} from 'node:sqlite'
import {randomBytes,createHash,scrypt,timingSafeEqual} from 'node:crypto'
import {promisify} from 'node:util'
import {fileURLToPath} from 'node:url'
// Packaged local previews are independently persisted; legacy and live launches remain unchanged.
const bundlePreview=process.argv.includes('--bundle-preview')
const preview=bundlePreview||process.argv.includes('--preview')
const db=new DatabaseSync(fileURLToPath(new URL(bundlePreview?'../preview-harbor.sqlite':preview?'../TownWork/online/test.sqlite':'../harbor.sqlite',import.meta.url)))
db.exec(`PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;
CREATE TABLE IF NOT EXISTS users(id INTEGER PRIMARY KEY,name TEXT UNIQUE,salt TEXT,pw TEXT,code TEXT UNIQUE,save TEXT,version INTEGER DEFAULT 0,cash REAL DEFAULT 0,seen INTEGER DEFAULT 0);
CREATE TABLE IF NOT EXISTS sessions(token TEXT PRIMARY KEY,uid INTEGER,expires INTEGER);
CREATE TABLE IF NOT EXISTS orders(id INTEGER PRIMARY KEY AUTOINCREMENT,uid INTEGER,asset INTEGER,side INTEGER,spot INTEGER,lev INTEGER,stake REAL,lim REAL,entry REAL,units REAL);
CREATE INDEX IF NOT EXISTS owner ON orders(uid);
CREATE TABLE IF NOT EXISTS quotes(id INTEGER PRIMARY KEY,json TEXT);
CREATE TABLE IF NOT EXISTS exits(id INTEGER PRIMARY KEY AUTOINCREMENT,uid INTEGER,oid INTEGER,asset INTEGER,side INTEGER,spot INTEGER,lev INTEGER,entry REAL,price REAL,units REAL,stake REAL,pnl REAL,reason TEXT,at INTEGER);
CREATE INDEX IF NOT EXISTS recent ON exits(uid,id);
CREATE TABLE IF NOT EXISTS bars(period INTEGER,asset INTEGER,at INTEGER,o REAL,h REAL,l REAL,c REAL,PRIMARY KEY(period,asset,at)) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS ledger(uid INTEGER,nonce TEXT,PRIMARY KEY(uid,nonce));`)
const get=(q,...a)=>db.prepare(q).get(...a),all=(q,...a)=>db.prepare(q).all(...a),run=(q,...a)=>db.prepare(q).run(...a)
const random=()=>randomBytes(24).toString('base64url'),hash=s=>createHash('sha256').update(s).digest('hex')
function check(ok,msg='请求无效',status=400){if(!ok)throw Object.assign(new Error(msg),{status})}
let pending=0
async function derive(password,salt){
 check(typeof password==='string'&&password.length>=10&&password.length<=128,'密码长度需为 10 至 128 位')
 check(pending<3,'请稍后重试',429);pending++
 try{return await promisify(scrypt)(password,salt,32,{N:131072,r:8,p:1,maxmem:180*1024*1024})}finally{pending--}
}
const bursts=new Map()
function throttle(key,max){
 let b=bursts.get(key)
 if(!b||b.until<Date.now()){b={n:0,until:Date.now()+60000};bursts.set(key,b)}
 check(++b.n<=max,'操作过于频繁，请稍后再试',429)
}
const base=[100,80,140]
const bazaar=listings(db,get,run,all)
const rescue=relief(db,get,run,all)
const mint=economy(db,get,run,all,base)
let market=JSON.parse(get('SELECT json FROM quotes WHERE id=1')?.json||'null')||{
 price:[...base],hist:base.map(x=>Array(180).fill(x)),hour:base.map(x=>Array(24).fill(x)),pressure:[0,0,0],ticks:0,volume:0
}
function commit(fn){
 const previous=JSON.stringify(market)
 db.exec('BEGIN IMMEDIATE')
 try{
  fn()
  run('INSERT OR REPLACE INTO quotes VALUES(1,?)',JSON.stringify(market))
  db.exec('COMMIT')
 }catch(e){db.exec('ROLLBACK');market=JSON.parse(previous);throw e}
}
function impact(t,val){
 market.pressure[t.asset]+=t.side*val*t.lev
 market.volume+=Math.abs(val*t.lev)
}
function recordExit(t,reason,price,fraction,paid){
 run('INSERT INTO exits(uid,oid,asset,side,spot,lev,entry,price,units,stake,pnl,reason,at) VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)',
  t.uid,t.id,t.asset,t.side,t.spot,t.lev,t.entry,price,t.units*fraction,t.stake*fraction,paid-t.stake*fraction,reason,Date.now())
}
const candle=db.prepare(`INSERT INTO bars VALUES(?,?,?,?,?,?,?) ON CONFLICT(period,asset,at)
 DO UPDATE SET h=max(h,excluded.h),l=min(l,excluded.l),c=excluded.c`)
function tick(){
 commit(()=>{
  market.ticks++
  const retail=get('SELECT COALESCE(sum(turnover),0) AS n FROM retail_history').n
  const sales=Math.max(0,retail-(market.turnover??0))
  market.turnover=retail
  if(sales)market.pressure[2]+=Math.min(100,sales*.25)
  const now=Date.now()
  if(market.ticks%1800===0){
   for(const [period,days] of [[10,1],[60,30],[3600,365]])
    for(let a=0;a<3;a++)run('DELETE FROM bars WHERE period=? AND asset=? AND at<?',period,a,now-days*86400000)
  }
  for(let i=0;i<3;i++){
   const p=market.price[i]
   const move=.003*Math.tanh(market.pressure[i]/800)+.001*(base[i]/p-1)+(Math.random()-.5)*.003
   market.price[i]=Math.max(base[i]*.2,Math.min(base[i]*5,p*(1+move)))
   market.pressure[i]=0
   for(const seconds of [10,60,3600]){
    const at=Math.floor(now/(seconds*1000))*seconds*1000,price=market.price[i]
    candle.run(seconds,i,at,p,Math.max(p,price),Math.min(p,price),price)
   }
   for(const [arr,interval] of [[market.hist[i],5],[market.hour[i],1800]]){
    if(market.ticks%interval===0){arr.shift();arr.push(market.price[i])}
   }
  }
  for(const t of all('SELECT * FROM orders')){
   const p=market.price[t.asset]
   if(!t.entry){
    if((p-t.lim)*t.side<=0){
     run('UPDATE orders SET entry=?,units=?,lim=0 WHERE id=?',p,t.stake*t.lev/p,t.id);impact(t,t.stake)
    }
   }else if(!t.spot&&t.stake+t.side*(p-t.entry)*t.units<=.04*t.units*t.entry){
    recordExit(t,'liquidation',p,1,0)
    run('DELETE FROM orders WHERE id=?',t.id);impact(t,-t.stake)
   }
  }
 })
}
setInterval(tick,2000)
setInterval(()=>{
 for(const [k,v] of bursts)if(v.until<Date.now())bursts.delete(k)
 run('DELETE FROM sessions WHERE expires<?',Date.now())
},60000)
function trade(u,b){
 check(typeof b.nonce==='string'&&/^[a-z0-9-]{16,64}$/i.test(b.nonce))
 commit(()=>{
  if(!run('INSERT OR IGNORE INTO ledger VALUES(?,?)',u.id,b.nonce).changes)return
  if(b.op==='open'){
   let {asset,side,spot,lev,stake,limit}=b
   check([0,1,2].includes(asset)&&[1,-1].includes(side)&&typeof spot==='boolean'&&[1,3,5].includes(lev)&&(!spot||side===1&&lev===1))
   check(Number.isFinite(limit)&&limit>=0&&limit<=1e6&&Number.isFinite(stake)&&stake>=.01)
   check(get('SELECT count(*) n FROM orders WHERE uid=?',u.id).n<100,'最多同时保留 100 笔')
   const cash=get('SELECT cash FROM users WHERE id=?',u.id).cash
   stake=b.all===true?cash:fixed(stake)
   check(stake>=.01&&units(stake)<=units(cash),'可用钻石不足')
   const price=market.price[asset],fill=limit===0||(price-limit)*side<=0
   run('UPDATE users SET cash=? WHERE id=?',fixed(cash-stake),u.id)
   run('INSERT INTO orders(uid,asset,side,spot,lev,stake,lim,entry,units) VALUES(?,?,?,?,?,?,?,?,?)',u.id,asset,side,+spot,lev,stake,fill?0:limit,fill?price:0,fill?stake*lev/price:0)
   check(mint.backing().free>=0,'储备不足，请减小下单金额')
   if(fill)impact(b,stake)
  }else{
   const t=get('SELECT * FROM orders WHERE uid=? AND id=?',u.id,b.id)
   check(t,'委托已变化，请刷新')
   let f=b.fraction
   check(b.op==='cancel'?!t.entry&&f===1:b.op==='close'&&t.entry&&[.5,1].includes(f))
   if(f===.5)f=Math.floor(units(t.stake)/2)/units(t.stake)
   const pay=t.stake+(market.price[t.asset]-t.entry)*t.side*t.units
   check(t.stake*f>=.001||f===1,'剩余金额请全部平仓')
   const paid=fixed(Math.max(0,pay*f))
   run('UPDATE users SET cash=round(cash+?,4) WHERE id=?',paid,u.id)

   if(t.entry)recordExit(t,f===1?'close':'partial',market.price[t.asset],f,paid)
   if(f===1)run('DELETE FROM orders WHERE id=?',t.id)
   else run('UPDATE orders SET units=?,stake=? WHERE id=?',t.units*(1-f),fixed(t.stake*(1-f)),t.id)
   if(t.entry)impact(t,-t.stake*f)
  }
 })
}
function snapshot(id){
 const ranks=all('SELECT id,cash AS value FROM users'),map=new Map(ranks.map(r=>[r.id,r]))
 const positions=[],orders=[]
 for(const t of all('SELECT * FROM orders ORDER BY id DESC')){
  map.get(t.uid).value+=t.stake+t.side*t.units*(market.price[t.asset]-t.entry)
  if(t.uid===id)(t.entry?positions:orders).push({...t,spot:!!t.spot,limit:t.lim})
 }
 ranks.sort((a,b)=>b.value-a.value)
 return {lastLoss:get("SELECT max(id) id FROM exits WHERE uid=? AND reason='liquidation'",id).id||0,price:market.price,hist:market.hist.flat(),hour:market.hour.flat(),cash:get('SELECT cash FROM users WHERE id=?',id).cash,volume:market.volume,turnover:market.turnover||0,
  online:get('SELECT count(*) n FROM users WHERE seen>?',Date.now()-20000).n,positions,orders,uid:id,rank:ranks.findIndex(r=>r.id===id)+1,ranks:ranks.slice(0,6)}
}
export async function api(req,res,path){
 const reply=(data,status=200)=>{res.writeHead(status,{'Content-Type':'application/json','Cache-Control':'no-store','X-Content-Type-Options':'nosniff'});res.end(JSON.stringify(data))}
 try{
  check(req.method==='POST'&&req.headers['content-type']==='application/json'&&req.headers.origin===(preview?'http://127.0.0.1:18780':'https://zero.lovenom.eu.org'),'请求来源无效',403)
  const ip=req.headers['cf-connecting-ip']||req.socket.remoteAddress
  throttle(ip,480)
  let text='';req.setEncoding('utf8')
  for await(const chunk of req){text+=chunk;check(text.length<=64000)}
  let b;try{b=JSON.parse(text)}catch{check(false)}
  check(b&&typeof b==='object')
  const token=hash((req.headers.cookie||'').match(/(?:^|; *)port=([\w-]+)/)?.[1]||'')
  const u=get('SELECT users.id,name,version FROM users JOIN sessions ON users.id=uid WHERE token=? AND expires>?',token,Date.now())
  const cookie=(v,age)=>res.setHeader('Set-Cookie','port='+v+'; Path=/; HttpOnly; SameSite=Strict; Max-Age='+age+(preview?'':'; Secure'))
  function login(id,name,code){
   const key=random()
   run('DELETE FROM sessions WHERE token=?',token)
   run('INSERT INTO sessions VALUES(?,?,?)',hash(key),id,Date.now()+604800000);cookie(key,604800)
   return reply({id,name,code})
  }
  if(path==='/api/me')return reply(u||{})
  if(path==='/api/logout'){run('DELETE FROM sessions WHERE token=?',token);cookie('',0);return reply({})}
  if(['/api/register','/api/login','/api/reset','/api/find'].includes(path)){
   throttle('auth'+ip,18)
   if(path==='/api/find'||path==='/api/reset'){
    const old=hash(String(b.code||'').trim()),row=get('SELECT id,name FROM users WHERE code=?',old)
    check(row,'恢复码无效或已使用')
    if(path==='/api/find')return reply(row)
    const salt=random(),code=random(),pw=await derive(b.password,salt)
    check(run('UPDATE users SET salt=?,pw=?,code=? WHERE code=?',salt,pw.toString('hex'),hash(code),old).changes,'恢复码已失效')
    run('DELETE FROM sessions WHERE uid=?',row.id)
    return login(row.id,row.name,code)
   }
   const name=String(b.name||'').normalize('NFKC').trim().toLowerCase()
   check(/^[a-z0-9_一-龥]{2,18}$/.test(name),'用户名需为 2 至 18 位中文、字母、数字或下划线')
   const row=get('SELECT id,salt,pw FROM users WHERE name=?',name)
   const salt=row?.salt||random(),pw=await derive(b.password,salt)
   if(path==='/api/register'){
    throttle('reg'+ip,5)
    const code=random(),r=run('INSERT OR IGNORE INTO users(name,salt,pw,code,cash,gold) VALUES(?,?,?,?,0,?)',name,salt,pw.toString('hex'),hash(code),mint.start)
    check(r.changes,'该用户名已被使用');return login(r.lastInsertRowid,name,code)
   }
   check(row&&timingSafeEqual(pw,Buffer.from(row.pw,'hex'))&&get('SELECT id FROM users WHERE id=? AND pw=?',row.id,row.pw),'用户名或密码错误')
   return login(row.id,name)
  }
  check(u&&b.uid===u.id,'登录已失效，请刷新',401)
  if(path==='/api/listings'){throttle('listing'+u.id,80);return reply(bazaar(u.id,b))}
  if(path==='/api/visit')return reply(visit(get,u.id,b))
  if(path==='/api/retail')return reply({turnover:market.turnover??0})
  if(path==='/api/relief'){throttle('relief'+u.id,80);return reply(rescue.act(u.id,b))}
  if(path==='/api/save'){
   return reply(mint.save(u,b))
  }
  if(path==='/api/wallet')return reply(mint.wallet(u.id))
  if(path==='/api/swap'){throttle('swap'+u.id,50);return reply(mint.swap(u.id,b))}
  if(path==='/api/load')return reply(get('SELECT save,version FROM users WHERE id=?',u.id))
  if(path==='/api/history'){
   const before=b.before??Number.MAX_SAFE_INTEGER
   check(Number.isSafeInteger(before)&&before>0)
   const rows=b.onlyLoss===true
    ?all("SELECT * FROM exits WHERE uid=? AND reason='liquidation' AND id<? ORDER BY id DESC LIMIT 51",u.id,before)
    :all('SELECT * FROM exits WHERE uid=? AND id<? ORDER BY id DESC LIMIT 51',u.id,before)
   return reply({rows:rows.slice(0,50),more:rows.length>50,losses:get("SELECT count(*) n FROM exits WHERE uid=? AND reason='liquidation'",u.id).n})
  }
  if(path==='/api/bars'){
   const {asset,period,before=Number.MAX_SAFE_INTEGER}=b
   check([0,1,2].includes(asset)&&[10,60,900,3600,14400,86400].includes(period)&&Number.isSafeInteger(before)&&before>0)
   const source=period===900?60:period>3600?3600:period
   const ms=period*1000
   const rows=source===period?all('SELECT at,o,h,l,c FROM bars WHERE period=? AND asset=? AND at<? ORDER BY at DESC LIMIT ?',period,asset,before,b.compact?110:241):
    all(`WITH buckets AS (
     SELECT CAST(at / ? AS INTEGER)*? AS bucket,min(at) AS first,max(at) AS last,max(h) AS high,min(l) AS low
     FROM bars WHERE period=? AND asset=? AND at<? GROUP BY bucket ORDER BY bucket DESC LIMIT 241
    ) SELECT bucket AS at,a.o,high AS h,low AS l,z.c FROM buckets
     JOIN bars a ON a.period=? AND a.asset=? AND a.at=first
     JOIN bars z ON z.period=? AND z.asset=? AND z.at=last ORDER BY bucket DESC`,ms,ms,source,asset,before,source,asset,source,asset)
   return reply({rows:rows.slice(0,240).reverse(),more:rows.length>240})
  }
  check(path==='/api/trade'||path==='/api/market')
  if(path==='/api/trade'){throttle('trade'+u.id,70);trade(u,b)}
  run('UPDATE users SET seen=? WHERE id=?',Date.now(),u.id)
  reply({...snapshot(u.id),relief:rescue.view(u.id)})
 }catch(e){if(!e.status)console.error('api error',e.code);reply({error:e.status?e.message:'请求失败，请重试'},e.status||400)}
}
