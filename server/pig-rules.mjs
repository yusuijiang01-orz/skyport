// One persisted action per transition. The host accounts for crafting and
// wholesale separately. Check workshop input independently in the host
// and exclude legacyUsed() from wholesale.
const empty = () => ({id:0,kg:0,health:0,clean:0,water:0,food:0,since:0})
const blank = () => ({slots:[empty(),empty()],rev:0,slot:0,at:0,op:''})
const fields = Object.keys(empty())
const check = ok => {
  if (!ok) throw Object.assign(new Error('牧场操作或库存变化无效'),{status:400})
}
const count = x => Number.isInteger(x) && x>=0 && x<=2147483647
const time = x => Number.isSafeInteger(x) && x>=0
const same = (a,b) => fields.every(k=>a[k]===b[k]) && !!a.litterTaken===!!b.litterTaken
const growing = p => p.food>0 && p.water>0 && p.kg<60
function read(life){
  const s=life?.pigs??blank()
  check(Object.keys(s).every(k=>['slots','at','op','slot','rev'].includes(k)))
  check(count(s.rev) && time(s.at) && (s.slot===0||s.slot===1))
  check(Array.isArray(s.slots) && s.slots.length===2)
  for(const p of s.slots){
    check(p && Object.keys(p).every(k=>fields.includes(k)||k==='litterTaken') && typeof (p.litterTaken??false)==='boolean' && fields.every(k=>k==='since'?time(p[k]):count(p[k])))
    if(!p.id) check(same(p,empty()))
    else check(p.id<=s.rev && p.kg>=12 && p.kg<=60 && p.health>=40 && p.health<=100 &&
               p.clean<=6 && p.water<=6 && p.food<=4 && p.since<=s.at)
  }
  if(!s.rev)check(!s.at && !s.slot && s.op==='')
  else check(s.at>0 && ['buy','legacy','water','clean','feed','sell','sack','collect'].includes(s.op))
  return s
}
function advance(before,at){
  const p={...before}
  while(growing(p) && at-p.since>=15000){
    p.since+=15000
    p.kg+=2
    p.health=Math.min(100,Math.max(40,p.health+(p.clean?2:-6)))
    p.clean=Math.max(0,p.clean-1)
    p.water--
    p.food--
  }
  return p
}
export function legacyUsed(oldLife,newLife){
  const s=newLife?.pigs
  return s?.op==='legacy' && s.rev===(oldLife?.pigs?.rev??0)+1 ? 1 : 0
}
export function validate(oldLife,newLife,nowMs){
  check(time(nowMs) && newLife && typeof newLife==='object' && !Array.isArray(newLife))
  const a=read(oldLife), b=read(newLife)
  const feed=oldLife?.feed===undefined?0:oldLife.feed
  const next=newLife.feed===undefined?0:newLife.feed
  check(count(feed) && count(next))
  if(a.rev===b.rev){
    if(next!==feed){
      const corn=oldLife?.produce?.[1]
      check(count(corn) && corn>0 && Array.isArray(oldLife.produce) && Array.isArray(newLife.produce)
            && newLife.produce[1]===corn-1 && [1,2].includes(next-feed))
    }
    check(a.op===b.op && a.slot===b.slot && a.at===b.at &&
          a.slots.every((p,i)=>same(p,b.slots[i])))
    return 0
  }
  check(b.rev===a.rev+1 && b.at>=a.at && b.at<=nowMs+2000 && b.at>=nowMs-30000)
  const i=b.slot
  check(same(a.slots[1-i],b.slots[1-i]))
  check(next===feed+(b.op==='sack'?2:b.op==='feed'?-1:0))
  let p=advance(a.slots[i],b.at), delta=0
  const running=growing(p)
  if(b.op==='buy'||b.op==='legacy'){
    check(!p.id)
    if(b.op==='buy') delta=-12
    else{
      const n=oldLife?.stock?.[1]
      check(Array.isArray(oldLife?.stock) && Array.isArray(newLife.stock) &&
            count(n) && n>0 && newLife.stock[1]===n-1)
    }
    p={...empty(),id:b.rev,kg:12,health:80,clean:6}
  }else{
    check(p.id)
    switch(b.op){
      case 'sack': check(!feed && p.kg<60 && !p.food); delta=-2; break
      case 'collect':
        check(p.kg===60 && !p.litterTaken && count(oldLife.stock?.[1]) && oldLife.stock[1]<9999 && newLife.stock?.[1]===oldLife.stock[1]+1)
        p.litterTaken=true;break
      case 'feed': check(p.water && !p.food && p.kg<60); p.food=4; break
      case 'water': check(p.water<6); p.water=6; break
      case 'clean': check(p.clean<6); p.clean=6; break
      case 'sell': delta=Math.floor(p.kg*p.health/100); p=empty(); break
      default: check(false)
    }
  }
  if(!running && growing(p)) p.since=b.at
  check(same(p,b.slots[i]))
  return delta
}

