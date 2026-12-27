const empty=()=>({stock:0,price:7,gross:0,wages:0,cost:0,units:0,open:false,staff:false,next:0})
const check=x=>{if(!x)throw Object.assign(Error('请核对分店库存和结账记录'),{status:400})}
export function stores(a,b,now){
 const read=l=>{
  const list=l.branches??[empty(),empty(),empty()]
  check(Array.isArray(list)&&list.length===3)
  for(const s of list){
   check(s&&typeof s.open==='boolean'&&typeof s.staff==='boolean')
   for(const k of ['price','stock','units','next','gross','wages','cost'])check(Number.isSafeInteger(s[k])&&s[k]>=0)
   check(s.price>=3&&s.price<=12&&s.stock<=9999)
  }
  return list
 }
 let cash=0,used=0,sales=0,changes=0,amber=0
 const prior=read(a)
 read(b).forEach((s,i)=>{
  const p=prior[i]
  if(Object.keys(empty()).every(k=>s[k]===p[k]))return
  check(++changes===1&&i<a.shops)
  const sold=s.units-p.units,expense=s.cost-p.cost
  const flags=Number(s.staff!==p.staff)+Number(s.open!==p.open)+Math.abs(s.price-p.price)
  check(sold>=0&&s.gross-p.gross===p.price*sold&&s.wages-p.wages===(p.staff?sold:0))
  const restock=s.stock-p.stock+sold
  if(sold){
   check(p.open&&p.price<=9&&p.next>0&&p.next<=now+1500&&!flags&&!expense&&!restock)
   check(sold<=(p.staff?Math.min(240,1+Math.floor((now+1500-p.next)/12000)):1))
   sales=sold*p.price
   cash=sales-(p.staff?sold:0)
  }else if(flags)check(flags===1&&!expense&&!restock)
  else if(expense){check(expense===9&&restock===3);cash=-9}
  else if(restock===3){check(a.amber>0&&b.amber===a.amber-1);amber=1}
  else{check(restock===1&&a.bread>0&&b.bread===a.bread-1);used=1}
  if(!s.stock||!s.open)check(s.next===0)
  else if(restock&&p.next)check(s.next===p.next)
  else check(Math.abs(s.next-now-12000)<3500)
 })
 return {cash,used,sales,amber}
}
