;(()=>{
 let active=false
 window.openListings=function(){
  if(active)return
  active=true
  const host=document.createElement('div')
  document.body.append(host)
  const root=host.attachShadow({mode:'open'})
  root.innerHTML=`<style>
   dialog{margin:auto;width:min(700px,90vw);height:min(510px,86dvh);padding:0;border:1px solid #98cbbd;border-radius:18px;background:#f6f5e9;color:#143e48;font:16px system-ui;overflow:hidden}
   dialog[open]{display:flex;flex-direction:column}
   dialog::backdrop{background:#031e30aa}
   header,nav,footer,article,form{display:flex;align-items:center;gap:8px;padding:8px 14px}
   header{background:#114555;color:white}strong,article span{flex:1}
   button,select,input{font:inherit;border:1px solid #bad5ca;background:white;color:#143e48;border-radius:10px;min-height:40px;padding:0 12px;box-sizing:border-box}
   button{cursor:pointer;touch-action:manipulation}
   button.current,article button,form button{background:#126b67;color:white}
   button:disabled{opacity:.5}header output{color:#ffdb87}
   section{flex:1;overflow:auto;overscroll-behavior:contain;touch-action:pan-y}
   article{border-top:1px solid #d7e2d9;flex-wrap:wrap}small{display:block;color:#537176}
   form{flex-wrap:wrap}label{display:grid;gap:4px}input{width:110px}
   footer{color:#805120;font-size:14px}nav{flex-wrap:wrap}
  </style><dialog aria-label="玩家寄售">
   <header><strong>玩家寄售</strong><output></output><button>关闭</button></header>
   <nav></nav><section></section><footer role="status"></footer></dialog>`
  const $=s=>root.querySelector(s)
  const modal=$('dialog'),body=$('section'),note=$('footer'),close=$('header button')
  let busy=false,locked=false,version,tab='list'
  function leave(){
   if(busy||locked)return
   modal.close();host.remove();active=false
  }
  close.onclick=leave
  modal.oncancel=e=>{e.preventDefault();leave()}
  modal.showModal()
  function reload(message){
   locked=true
   conflict=true
   port.message=message
   $('nav').replaceChildren()
   body.replaceChildren()
   close.hidden=true
   note.textContent=message+'。请刷新并重新进入，加载最新存档。'
   button(body,'刷新游戏',()=>location.reload()).focus()
  }
  function button(parent,title,fn){
   const el=document.createElement('button')
   el.type='button';el.textContent=title
   el.onclick=()=>{if(!busy)fn()}
   parent.append(el)
   return el
  }
  async function request(payload,write=false,key=tab){
   if(busy||locked)return
   if(conflict)return reload('存档已变化')
   if(saving||queuedSave.length||trading){
    note.textContent='进度尚未同步，请稍后再试'
    return
   }
   if(write&&version!==saveVersion)return page(tab)
   busy=true
   note.textContent=write?'正在提交，请勿离开…':'读取寄售中…'
   try{
    const result=await api('listings',{...payload,version:write?version:saveVersion})
    // Never advance saveVersion on the old Unity instance.
    if(write)return reload('操作成功，订单 #'+result.id)
    if(result.version!==saveVersion||conflict)return reload('存档已变化')
    tab=key
    version=result.version
    render(result,payload.before)
   }catch(e){
    if(conflict||e.status===409||e.status===401)return reload('登录或存档已变化')
    if(write&&(!e.status||e.status>=500))return reload('结果待确认，请重进后检查我的挂单和历史')
    note.textContent=e.status?e.message:'连接失败，请重试'
   }finally{busy=false}
  }
  function page(key,before){
   return request({op:key==='sell'?'mine':key,before},false,key)
  }
  function submit(payload,summary){
   if(!busy&&window.confirm(summary+'？操作成功后需刷新游戏。'))request(payload,true)
  }
  function sell(inventory){
   const form=document.createElement('form')
   form.innerHTML=`<label>物品与可用库存<select></select></label>
    <label>数量<input type="number" inputmode="numeric" min="1" required value="1"></label>
    <label>整单金币<input type="number" inputmode="numeric" min="1" max="9999999" required></label>
    <button>冻结并上架</button>`
   const [select,qty,price]=form.elements
   for(const i of inventory)if(i.qty)select.add(new Option(i.name+' × '+i.qty,i.item))
   if(!select.length){body.textContent='没有可寄售的农产品或装备';return}
   select.onchange=()=>{qty.max=inventory.find(i=>i.item===select.value).qty;qty.value=1}
   select.onchange()
   form.onsubmit=e=>{
    e.preventDefault()
    const item=select.value,name=inventory.find(i=>i.item===item).name
    submit({op:'sell',item,qty:+qty.value,price:+price.value},'冻结 '+name+' × '+qty.value+'，整单售价 '+price.value+' 金币')
   }
   body.append(form)
  }
  function render({gold,rows,inventory,more},before){
   $('output').textContent=gold+' 金币'
   body.replaceChildren();body.scrollTop=0
   for(const el of $('nav').children)el.classList.toggle('current',el.dataset.key===tab)
   note.textContent='仅玩家交易 · 按整单结算 · 上架后冻结，撤单退还实物'
   if(tab==='sell')return sell(inventory)
   if(!rows.length)body.textContent=tab==='history'?'暂无个人成交或撤单记录':'暂无挂单'
   for(const r of rows){
    const line=document.createElement('article'),info=document.createElement('span'),time=document.createElement('small')
    const name=inventory.find(i=>i.item===r.item).name
    const title=name+' × '+r.qty+' · '+r.price+' 金币'
    info.textContent=title
    time.textContent='#'+r.id+' · '+new Date(r.at).toLocaleString()
    info.append(time);line.append(info);body.append(line)
    if(r.status==='open'){
     const action=r.mine?'撤单':'购买'
     button(line,action,()=>submit({op:r.mine?'cancel':'buy',id:r.id},action+' #'+r.id+' '+title))
    }else line.append({sold:'已售出',bought:'已购入',cancelled:'已撤单'}[r.status])
   }
   if(before)button(body,'回首页',()=>page(tab))
   if(more)button(body,'下一页',()=>page(tab,rows.at(-1).id))
  }
  if(!port.online||!account){note.textContent='请登录后参与玩家寄售';return}
  for(const [key,label] of Object.entries({list:'市场',sell:'上架',mine:'我的挂单',history:'历史'})){
   button($('nav'),label,()=>page(key)).dataset.key=key
  }
  button($('nav'),'更新',()=>page(tab))
  page('list')
 }
})()

