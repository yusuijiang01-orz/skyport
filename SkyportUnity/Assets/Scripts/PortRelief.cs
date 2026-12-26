using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;

public partial class Pass {
 [Serializable] class ReliefView {
  public int round,delivered,supply,wait,refill,cargo,eta,bonus,contribution;
 }
 [Serializable] class ReliefOrder {public string action;public int round,at,amount;}
 [Serializable] class ReliefResult {public int version,cash,ore;public ReliefView relief;public string message;public bool blocked;}
 ReliefView relief;
 bool reliefPending,reliefBlocked;
 int reliefLot=4;
 readonly string[] reliefAreas={"南港","广场","商街","北城"};
 int ReliefDistricts=>relief==null?4:relief.delivered/6;
 static int ReliefZone(float x,float z)=>z< -60?1:x< -20?3:z<0?2:4;
 bool ReliefWaiting(CapitalLifeRules.Post p){
  if(p.Stationary)return false;
  // The guild visitor is waiting for the northbound road to reopen.
  int zone=p.X>80?4:ReliefZone(p.X,p.Z);
  return zone>ReliefDistricts;
 }
 void SetRelief(ReliefView next){
  int previous=ReliefDistricts;
  relief=next;
  if(previous==ReliefDistricts)return;
  capitalLampSelected=false;
  if(CapitalExploring)Talk(previous<ReliefDistricts?reliefAreas[ReliefDistricts-1]+"复明 · 居民恢复通行":"矿区断供 · 港务处紧急收矿");
 }
 void ReliefAction(string action,int amount=0){
#if UNITY_WEBGL && !UNITY_EDITOR
  if(reliefPending||reliefBlocked||!shared)return;
  Persist();
  reliefPending=true;
  PortSend(10,JsonUtility.ToJson(new ReliefOrder{action=action,round=relief.round,at=relief.delivered,amount=amount}));
#endif
 }
 void ReceiveRelief(){
#if UNITY_WEBGL && !UNITY_EDITOR
  string raw=PortRead(3);
  if(string.IsNullOrEmpty(raw))return;
  var result=JsonUtility.FromJson<ReliefResult>(raw);
  reliefPending=false;reliefBlocked=result.blocked;
  if(result.version>0){
   state.cash=result.cash;life.ore=result.ore;
   int previous=ReliefDistricts;
   SetRelief(result.relief);
   if(ReliefDistricts>previous)result.message+=" · "+reliefAreas[ReliefDistricts-1]+"复明";
  }
  Talk(result.message);
#endif
 }
 bool ReliefNotice(float x,float y){
  if(relief==null)return false;
  string label=relief.delivered==24?"全城复明":"矿灾求援 "+relief.delivered+"/24";
  if(relief.bonus>0)label+=" · 领分红";
  else if(relief.cargo>0)label+=relief.eta>0?" · 运输中":" · 已到港";
  else if(relief.delivered<24)label+=relief.delivered<12?" · 4 金/矿":" · 3 金/矿";
  if(!Btn(x,y,276,48,label,true))return false;
  reliefLot=life.ore>0?4:Clamp(FloorToInt(state.cash/3),1,4);
  page=10;return true;
 }
 void ReliefBoard(){
  float x=(W-660)/2,y=(Ht-528)/2;
  Box(new Rect(0,0,W,Ht),new Color(0,.04f,.07f,.48f),0);
  Box(new Rect(x,y,660,528),Hex(0x112538),18);Frame(x,y,660);
  var r=relief;
  Text("熄灭的浮空港  /  第 "+r.round+" 期",x+24,y+39,25,cream);
  Text(Coins(state.cash)+" 金  ·  "+life.ore+" 矿石",x+363,y+39,18,gold);
  if(!reliefPending&&Btn(x+584,y+14,52,48,"×")){page=0;return;}
  bool done=r.delivered==24;
  Text(done?"全城复明 · 王城铁匠提供免费休整":"矿灾断供 · 矿洞通关得 8 矿石，或向外港采购。每交 6 份复明一区",x+24,y+87,17,Color.white);
  for(int i=0;i<4;i++){
   float left=x+24+i*155;
   int count=Clamp(r.delivered-i*6,0,6);
   Box(new Rect(left,y+119,145,7),night,3);
   if(count>0)Box(new Rect(left,y+119,145*count/6f,7),mint,3);
   Text(reliefAreas[i]+"  "+count+"/6",left,y+148,18,count==6?gold:cream,true,145);
  }
  Text("全服 "+r.delivered+"/24   ·   我交付 "+r.contribution+"   ·   前 12 份每份 4 金，之后 3 金，完工按贡献分 6 金",x+24,y+186,16,cream);
  if(reliefPending||reliefBlocked){Text(reliefBlocked?"结算未确认，请刷新游戏":"港务处正在核账…",x+24,y+243,20,gold);return;}
  int limit=Min(4,24-r.delivered);
  if(!done){
   reliefLot=Clamp(reliefLot,1,limit);
   if(Btn(x+24,y+212,56,52,"−"))reliefLot=Max(1,reliefLot-1);
   Text(reliefLot+" 份",x+80,y+238,19,cream,true,90);
   if(Btn(x+170,y+212,56,52,"+"))reliefLot=Min(limit,reliefLot+1);
   int n=Min(reliefLot,life.ore),pay=3*n+Min(n,Max(0,12-r.delivered));
   if(Btn(x+240,y+212,396,52,n>0?"交 "+n+" 矿石   +"+pay+" 金":"尚无矿石 · 请采购或前往矿洞",n>0)&&n>0)ReliefAction("sell",n);
  }else if(Btn(x+24,y+212,612,52,r.wait>0?"港区休整  "+r.wait+" 秒":"发起下一轮全服救援")&&r.wait==0)ReliefAction("restart");
  if(r.cargo>0){
   if(Btn(x+24,y+278,612,55,r.eta>0?"货船载矿 "+r.cargo+" 份 · 约 "+r.eta+" 秒后到港":"卸货入库  +"+r.cargo+" 矿石",r.eta==0)&&r.eta==0)ReliefAction("unload");
  }else if(!done){
   int buy=Min(reliefLot,r.supply);
   if(Btn(x+24,y+278,612,55,buy>0?"外港余 "+r.supply+" 份   ·   采购运输 "+buy+" 份   −"+buy*3+" 金":"外港补货中  "+r.refill+" 秒",buy>0)&&buy>0)ReliefAction("ship",buy);
  }
  if(r.bonus>0){
   if(Btn(x+24,y+347,612,50,"领取累计贡献分红  +"+r.bonus+" 金",true))ReliefAction("claim");
  }else Text("航程 20 秒 · 营业且有库存的分店协运只需 10 秒 · 跨期保留货物",x+24,y+373,17,mint);
  Text("收益可用于升阶、训练和开店",x+24,y+421,17,cream);
  if(Btn(x+24,y+448,192,55,"矿洞冒险"))Navigate(Place("mine"));
  if(Btn(x+232,y+448,192,55,"武器与潮刃"))Navigate(Place("gear"));
  if(Btn(x+440,y+448,196,55,"开店与补货"))Navigate(Place("shop"));
 }
}
