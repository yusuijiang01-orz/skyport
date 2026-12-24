const goods={pumpkin:['南瓜','stock',0],citrus:['柑橘','stock',2],
 wheat:['小麦','produce',0],corn:['玉米','produce',1],radish:['萝卜','produce',2],gear:['装备','gear']}
const max=9999999
const integer=(n,min=0,limit=max)=>Number.isSafeInteger(n)&&n>=min&&n<=limit
function check(ok,message='寄售请求无效',status=400){
 if(!ok)throw Object.assign(Error(message),{status})
}
function slot(life,item){
 const [,field,index]=goods[item]
 return field==='gear'?[life,field]:[life[field],index]
}
function change(player,item,delta){
 const [bag,key]=slot(player.state.life,item)
 const n=bag[key]+delta
 check(n>=0,'可寄售库存不足')
 check(n<=max&&(delta<0||item==='gear'||n<=9999),'库存已满，请先腾出空间')
 bag[key]=n
}

export function listings(db,get,run,all){
 // Open rows hold the entire lot outside both players' spendable inventories.
 db.exec(`CREATE TABLE IF NOT EXISTS player_listings(
  id INTEGER PRIMARY KEY AUTOINCREMENT,seller INTEGER NOT NULL,buyer INTEGER,
  item TEXT NOT NULL,qty INTEGER NOT NULL CHECK(qty>0),price INTEGER NOT NULL CHECK(price>0),
  created INTEGER NOT NULL,closed INTEGER,
  CHECK(buyer IS NULL OR (buyer<>seller AND closed IS NOT NULL)));
 CREATE INDEX IF NOT EXISTS pl_open ON player_listings(id) WHERE closed IS NULL;
 CREATE INDEX IF NOT EXISTS pl_seller ON player_listings(seller,id);
 CREATE INDEX IF NOT EXISTS pl_buyer ON player_listings(buyer,id);`)
 function load(id){
  const row=get('SELECT gold,save,version FROM users WHERE id=?',id)
  check(row?.save,'请先在城镇保存进度')
  const state=JSON.parse(row.save)
  const life=state?.life
  check(life&&integer(row.gold)&&state.cash===row.gold,'存档余额异常')
  life.produce??=[0,0,0]
  life.gear??=0
  check([life.stock,life.produce].every(a=>Array.isArray(a)&&a.length===3&&a.every(n=>integer(n)))&&integer(life.gear),'库存异常')
  return {id,state,version:row.version}
 }
 function write(p){
  const result=run('UPDATE users SET gold=?,save=?,version=version+1 WHERE id=? AND version=?',
   p.state.cash,JSON.stringify(p.state),p.id,p.version)
  check(result.changes===1,'存档已变化，请刷新',409)
 }
 function page(p,op,before=Number.MAX_SAFE_INTEGER){
  check(integer(before,1,Number.MAX_SAFE_INTEGER))
  const uid=p.id
  const [where,...args]=op==='history'?['closed IS NOT NULL AND (seller=? OR buyer=?)',uid,uid]:
   op==='mine'?['closed IS NULL AND seller=?',uid]:['closed IS NULL']
  const rows=all(`SELECT id,item,qty,price,created,closed,seller=? AS mine,buyer IS NOT NULL AS sold
   FROM player_listings WHERE id<? AND ${where} ORDER BY id DESC LIMIT 31`,uid,before,...args)
  const inventory=Object.keys(goods).map(item=>{
   const [bag,key]=slot(p.state.life,item)
   return {item,name:goods[item][0],qty:bag[key]}
  })
  return {version:p.version,gold:p.state.cash,inventory,more:rows.length>30,rows:rows.slice(0,30).map(r=>({
   id:r.id,item:r.item,qty:r.qty,price:r.price,mine:!!r.mine,at:r.closed??r.created,
   status:r.closed===null?'open':!r.sold?'cancelled':r.mine?'sold':'bought'
  }))}
 }
 return (uid,b={})=>{
  check(integer(uid,1,Number.MAX_SAFE_INTEGER)&&b&&typeof b==='object'&&!Array.isArray(b))
  const {op='list',item,qty,price}=b
  const read=['list','mine','history'].includes(op)
  check(read||['sell','buy','cancel'].includes(op))
  db.exec(read?'BEGIN':'BEGIN IMMEDIATE')
  try{
   const p=load(uid)
   if(!read||b.version!==undefined)check(b.version===p.version,'存档已变化，请刷新游戏',409)
   let id=b.id
   if(!read){
    const now=Date.now()
    if(op==='sell'){
     check(typeof item==='string'&&Object.hasOwn(goods,item)&&integer(qty,1)&&integer(price,1))
     change(p,item,-qty)
     id=run('INSERT INTO player_listings(seller,item,qty,price,created) VALUES(?,?,?,?,?)',uid,item,qty,price,now).lastInsertRowid
    }else{
     check(integer(id,1,Number.MAX_SAFE_INTEGER))
     const lot=get('SELECT seller,item,qty,price FROM player_listings WHERE id=? AND closed IS NULL',id)
     check(lot,'寄售已结束，请更新列表')
     const buy=op==='buy'
     check(buy?lot.seller!==uid:lot.seller===uid,buy?'不能购买自己的商品':'只能撤回自己的商品')
     change(p,lot.item,lot.qty)
     if(buy){
      const seller=load(lot.seller)
      check(p.state.cash>=lot.price,'金币不足')
      check(seller.state.cash+lot.price<=max,'卖方余额已达上限')
      p.state.cash-=lot.price
      seller.state.cash+=lot.price
      write(seller)
     }
     check(run('UPDATE player_listings SET closed=?,buyer=? WHERE id=? AND closed IS NULL',now,buy?uid:null,id).changes===1,'寄售已结束')
    }
    write(p)
   }
   const result=read?page(p,op,b.before):{id,version:p.version+1,reload:true}
   db.exec('COMMIT')
   return result
  }catch(e){db.exec('ROLLBACK');throw e}
 }
}
