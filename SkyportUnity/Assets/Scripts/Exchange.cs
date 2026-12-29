using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
public partial class Pass {
 [Serializable] public class Ticket {
  public int id,asset,side,lev;
  public float stake,entry,units,limit,legacy;
  public bool spot;
  public float Profit(float price)=>side*(price-entry)*units;
  public float Stop=>entry+side*(.04f*units*entry-stake-legacy)/units;
  public string Kind=>spot?"现货":(side>0?"多 ":"空 ")+lev+"×";
 }
 float Equity(){
  float sum=shared?feed.cash:state.cash+(life?.yachtValue??0)+(state.manor?64:0)+(state.boat?120:0);
  foreach(var t in state.positions)sum+=t.stake+t.Profit(prices[t.asset]);
  foreach(var t in state.orders)sum+=t.stake;
  return sum;
 }
 void UpgradeWallet(){
  state.positions??=new();state.orders??=new();
  if(state.direction!=0&&state.amount>0&&state.asset>=0&&state.asset<3){
   float backing=collateral;
   state.positions.Add(new Ticket{asset=state.asset,side=state.direction,stake=state.margin,units=state.amount,entry=state.entry,
    legacy=backing,lev=Max(1,RoundToInt(state.entry*state.amount/Max(.001f,state.margin+backing)))});
  }
  state.pledged=false;state.direction=0;state.margin=state.amount=0;
 }
 static string Money(float v)=>v.ToString("0.00",CultureInfo.InvariantCulture);
 static string Gain(float v)=>v.ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture);
 static bool Executable(Ticket t,float p)=>t.limit<=0||t.side*(p-t.limit)<=0;
 void Fill(Ticket t,float p){
  t.entry=p;t.units=t.stake*t.lev/p;t.limit=0;
  state.positions.Insert(0,t);
 }
 void Submit(int side,float funds,float limit){
  if(funds<.01f||funds>Available||!float.IsFinite(funds)){Talk("金额需在 0.01 与可用余额之间");return;}
  if(shared){
   SendTrade(new Request{op="open",spot=spotMode,all=portion==4&&budget<0,lev=spotMode?1:leverage,side=side,asset=contract,stake=funds,limit=limit});
   book=limit>0&&side*(prices[contract]-limit)>0?1:0;bookScroll.Reset();budget=-1;portion=1;return;
  }
  if(!spotMode&&leverage>1&&state.count<2){Talk("完成两次讨伐或配送后解锁杠杆");return;}
  if(spotMode&&side<0||limit<0||!float.IsFinite(limit))return;
  var t=new Ticket{asset=contract,side=side,spot=spotMode,lev=spotMode?1:leverage,stake=funds,limit=limit};
  state.cash-=funds;
  if(Executable(t,prices[contract])){
   Fill(t,prices[contract]);Talk(t.Kind+" 成交 · "+Money(t.stake)+" 金");book=0;
  }else{state.orders.Insert(0,t);Talk("已挂单，冻结 "+Money(t.stake)+" 金");book=1;}
  bookScroll.Reset();budget=-1;portion=1;Persist();
 }
 void Cancel(Ticket t){
  if(shared){SendTrade(new Request{op="cancel",id=t.id,fraction=1});return;}
  if(!state.orders.Remove(t))return;
  state.cash+=t.stake;Talk("撤单成功，已退回冻结资金");Persist();
 }
 void Reduce(Ticket t,float fraction){
  if(shared){SendTrade(new Request{op="close",id=t.id,fraction=fraction});return;}
  if(!state.positions.Contains(t)||fraction<=0||fraction>1)return;
  if(t.legacy>0&&fraction<1){Talk("旧抵押仓位需一次结清");return;}
  float profit=t.Profit(prices[t.asset])*fraction;
  float back=t.stake*fraction+profit;
  if(t.legacy>0){
   if(back<0&&state.manor){back+=64;state.manor=false;}
   if(back<0&&state.boat){back+=120;state.boat=false;}
  }
  LogExit(t,fraction,prices[t.asset],fraction==1?"close":"partial",Max(0,back)-t.stake*fraction);
  state.cash+=Max(0,back);
  if(fraction>=1)state.positions.Remove(t);
  else{t.units*=1-fraction;t.stake*=1-fraction;}
  Talk((t.spot?"已卖出":"已平仓")+" · 盈亏 "+Gain(profit));Persist();
 }
 bool MatchOrders(){
  var quote=state.board.price;
  for(int i=state.orders.Count-1;i>=0;i--){
   var t=state.orders[i];float p=quote[t.asset];
   if(!Executable(t,p))continue;
   state.orders.RemoveAt(i);Fill(t,p);
   if(!catching)Talk(guilds[t.asset]+" 限价成交 "+Money(p));
  }
  bool loss=false;
  for(int i=state.positions.Count-1;i>=0;i--){
   var t=state.positions[i];if(t.spot)continue;
   float eq=t.stake+t.legacy+t.Profit(quote[t.asset]);
   if(eq>.04f*t.units*t.entry)continue;
   if(t.legacy>0)state.boat=state.manor=false;
   LogExit(t,1,quote[t.asset],"liquidation",-t.stake);state.positions.RemoveAt(i);state.ruins++;loss=true;
   if(!catching)Talk(guilds[t.asset]+" "+t.Kind+" 已强平，其他资金保留");
  }
  return loss;
 }
 bool spotMode=true,limitMode;
 int portion=1,book,keypad;
 float budget=-1,quoteLimit;
 string digits="";
 static readonly int[] parts={10,25,50,75,100};
 static readonly int[] factors={1,3,5};
 float Funds=>budget>=0?budget:portion==4?Available:shared?(float)(Math.Floor((decimal)Available*parts[portion]*100m)/10000m):Mathf.Floor(Available*parts[portion]+.00001f)/100;
 void NumberPad(float x,float y){
  Box(new Rect(x,y,443,496),Hex(0x132527),14);
  Text(keypad==1?(shared?"输入金额 · 钻石":"输入金额 · 金币"):"委托价格",x+20,y+32,21,cream);
  Text(digits==""?"0":digits,x+20,y+88,32,Color.white);
  for(int i=0;i<12;i++){
   string v=i==9?".":i==10?"0":i==11?"退格":(i+1).ToString();
   if(!Btn(x+15+i%3*139,y+122+i/3*70,132,62,v))continue;
   if(i==11){if(digits.Length>0)digits=digits.Substring(0,digits.Length-1);continue;}
   if(digits.Length>=10||digits.Contains(".")&&(i==9||digits.Length-digits.IndexOf('.')>(shared&&keypad==1?4:2)))continue;
   digits+=v;
  }
  if(Btn(x+15,y+409,199,62,"取消"))keypad=0;
  if(Btn(x+222,y+409,201,62,"确定",true)){
   if(!float.TryParse(digits,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out float v)||v<.01f){Talk("请输入大于零的数值");return;}
   if(keypad==1)budget=v;else quoteLimit=v;
   keypad=0;
  }
 }
 void Desk(){
  float x=(W-1110)/2,y=(Ht-650)/2;
  Box(new Rect(0,0,W,Ht),new Color(.01f,.03f,.06f,.59f),0);
  AtlasPanel(new Rect(x,y,1110,650),12);
  Rose(x+50,y+36,18,true);
  Box(new Rect(x+630,y+77,1,547),new Color(.85f,.73f,.53f,.32f),0);
  Box(new Rect(x+23,y+67,1064,1),brass,0);
  AtlasGem(x+630,y+67,5,cream);
  Heading("交易所",x+85,y+36,30,cream);Text(shared?feed.online+" 人":"离线",x+198,y+39,15,quietInk);
  Text("净值  "+Balance(total)+Currency,x+300,y+36,18,Color.white);
  Text("可用  "+Balance(Available)+Currency,x+543,y+36,18,mint);
  if(life.amber>0&&!shared&&Btn(x+830,y+10,184,50,"卖琥珀 +10 金",true)){SellAmber();return;}
  if(shared&&Btn(x+830,y+10,184,50,"金币 / 钻石兑换",true)){Wallet();return;}
  if(Btn(x+1030,y+10,60,50,"×")){page=keypad=0;return;}
  for(int i=0;i<3;i++)if(Chapter(x+23+i*201,y+78,194,48,guilds[i],contract==i)){
   contract=i;quoteLimit=Round(prices[i]*100)/100;keypad=0;
  }
  float now=prices[contract],p24=hourBuf[contract*HourCount],d=(now/Max(p24,.01f)-1)*100;
  Text(Money(now),x+26,y+160,32,Color.white);
  Text("24 小时  "+Gain(d)+"%",x+207,y+160,18,d>=0?mint:hot);
  if(!shared)Chart(x+23,y+192,590,133,contract);
#if UNITY_WEBGL && !UNITY_EDITOR
  if(Btn(x+407,y+137,206,46,"K 线 · 历史行情")||GUI.Button(new Rect(x+23,y+190,590,166),"",GUIStyle.none))OpenReport(1);
#endif
  if(!shared)Text(NewsLine(),x+26,y+347,15,cream);else Text("苍穹航运 · 全服店铺营业额 "+(feed?.turnover??0)+" 金",x+26,y+347,15,cream);
  if(Chapter(x+23,y+369,174,46,"持仓 "+state.positions.Count,book==0)){book=0;bookScroll.Reset();}
  if(Chapter(x+205,y+369,174,46,"挂单 "+state.orders.Count,book==1)){book=1;bookScroll.Reset();}
  var rows=book==0?state.positions:state.orders;
  #if UNITY_WEBGL && !UNITY_EDITOR
  if(Chapter(x+387,y+369,226,46,unreadLoss?"强平提醒 · 查看历史":"历史仓位"))OpenReport(2);
#else
  if(Chapter(x+387,y+369,226,46,"历史仓位"))page=7;
#endif
  if(rows.Count==0){
   Text(book==0?"先选公司，右侧输入金额，买入后在这里卖出。":"限价未到时资金会冻结，点撤单退回。",x+29,y+467,21,cream,false,570);
   Text(shared?"没有钻石？点右上角兑换金币或钻石。":"余额不足时，去码头送货或卖出收成。",x+29,y+512,19,mint,false,564);
  }
  GUI.BeginGroup(LedgerArea);
  float left=x;x=-22;
  for(int i=FloorToInt(bookScroll.offset/106);i<rows.Count;i++){
   var t=rows[i];float top=i*106-bookScroll.offset,pl=t.Profit(prices[t.asset]);
   if(top>=211)break;
   Box(new Rect(x+22,top,592,98),Hex(0x213737),10);
   Text(guilds[t.asset]+"  "+t.Kind+(t.legacy>0?" 抵押":""),x+34,top+23,18,Color.white);
   Text((book==0?"成本 "+Money(t.entry):"限价 "+Money(t.limit))+"   "+(t.spot?"金额 ":"保证金 ")+Balance(t.stake),x+34,top+51,15,cream);
   if(book==1){
    Text("冻结 "+Balance(t.stake)+Currency,x+34,top+78,15,Color.white);
    LedgerButton(x+454,top+18,144,"撤单");
   }else{
    Text("盈亏 "+(shared?Balance(pl):Gain(pl)),x+212,top+23,16,pl>=0?mint:hot);
    Text(t.units.ToString("0.#####")+" 份"+(t.spot?"":"   强平 "+Money(t.Stop)),x+34,top+78,15,Color.white);
    string action=t.spot?"卖":"平";
    if(t.legacy==0)LedgerButton(x+370,top+19,107,action+" 50%");
    LedgerButton(x+484,top+19,115,action+" 100%");
   }
  }
  GUI.EndGroup();bookScroll.Rail(this,LedgerArea,rows.Count*106);
  x=left+640;
  Box(new Rect(x-7,y+72,459,563),Wash(brass,.033f),1);
  if(Chapter(x+6,y+84,207,51,"现货",spotMode)){spotMode=true;keypad=0;}
  if(Chapter(x+222,y+84,216,51,"逐仓合约",!spotMode)){spotMode=false;keypad=0;}
  if(keypad!=0){NumberPad(x,y+140);return;}
  if(Chapter(x+6,y+150,207,48,"市价",!limitMode))limitMode=false;
  if(Chapter(x+222,y+150,216,48,"限价",limitMode)){limitMode=true;quoteLimit=Round(now*100)/100;}
  if(limitMode){
   if(Btn(x+6,y+212,432,51,"委托价   "+Money(quoteLimit)+"   ·   点击修改")){digits="";keypad=2;}
  }else Text(spotMode?"市价立即成交，点下方金额或比例":"开多看涨，开空看跌。杠杆会放大亏损。",x+16,y+237,19,cream,false,420);
  if(Btn(x+6,y+275,432,54,(spotMode?"买入金额  ":"保证金  ")+Balance(Funds)+Currency+"   ·   点击修改")){digits="";keypad=1;}
  for(int i=0;i<5;i++)if(Btn(x+6+i*87,y+342,81,48,parts[i]+"%",budget<0&&portion==i)){portion=i;budget=-1;}
  if(!spotMode){
   for(int i=0;i<3;i++)if(Btn(x+6+i*145,y+403,141,46,factors[i]+"×",leverage==factors[i]))leverage=factors[i];
  }else Text("持仓中可卖出一半或全部",x+12,y+425,17,cream);
  float units=Funds*(spotMode?1:leverage)/Max(.01f,limitMode?quoteLimit:now);
  Text("预计 "+units.ToString("0.#####")+" 份   余 "+Balance(Available-Funds)+Currency,x+12,y+474,17,Color.white);
  bool OrderButton(float u,float width,string label,Color c){
   Rect r=new Rect(u,y+498,width,63);Box(r,c,2);Box(r,Wash(brass,.56f),2,1);
   Heading(label,u,y+530,22,cream,true,width);return GUI.Button(r,"",GUIStyle.none);
  }
  if(OrderButton(x+6,spotMode?432:210,spotMode?"买入现货":"开多",Hex(0x336854)))Submit(1,Funds,limitMode?quoteLimit:0);
  if(!spotMode&&OrderButton(x+224,214,"开空",Hex(0xb44256)))Submit(-1,Funds,limitMode?quoteLimit:0);
  if(Btn(x+271,y+571,166,56,"买卖练习")){StartLesson();return;}
  Text(spotMode?"现货无强平 · 挂单可撤":"杠杆放大亏损 · 可能强平",x+12,y+586,16,cream,false,245);
  Text(shared?"服务器持续结算  ·  模拟交易":"离线行情最多补算 24 小时",x+12,y+612,15,Color.white,false,245);
 }
}

