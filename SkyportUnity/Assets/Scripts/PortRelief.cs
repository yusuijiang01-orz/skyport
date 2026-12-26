using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;

public partial class Pass {
 [Serializable] class ReliefView {
  public int[] zones;public int round,delivered,supply,wait,refill,cargo,eta,bonus,contribution;
 }
 [Serializable] class ReliefOrder {public string action;public int round,at,amount,zone;}
 [Serializable] class ReliefResult {public int version,cash,ore;public ReliefView relief;public string message;public bool blocked;}
 ReliefView relief;
 bool reliefPending,reliefBlocked;
 int reliefLot=6,reliefTarget;
 readonly string[] reliefPerks={"航程缩短","铁匠休整","采购降价","居民复工"};
 bool ReliefLit(int zone)=>relief==null||relief.zones[zone-1]==6;
 Vector4 ReliefLights=>new Vector4(ReliefLit(1)?1:0,ReliefLit(2)?1:0,ReliefLit(3)?1:0,ReliefLit(4)?1:0);
 int ReliefAffordable=>Clamp(FloorToInt(state.cash/(ReliefLit(3)?2:3)),1,6);
 int ReliefCost(int n)=>ReliefLit(3)?2*n:n==6?15:n*3;
 int ReliefSeconds(){
  int seconds=ReliefLit(1)?8:20;
  for(int i=0;i<life.shops;i++)if(life.branches[i].open&&life.branches[i].stock>0)return seconds/2;
  return seconds;
 }
 string reliefChange;
 readonly string[] reliefAreas={"南港","广场","商街","北城"};

 static int ReliefZone(float x,float z)=>z< -60?1:x< -20?3:z<0?2:4;
 bool ReliefWaiting(CapitalLifeRules.Post p){
  if(p.Stationary)return false;
  // The guild visitor is waiting for the northbound road to reopen.
  int zone=p.X>80?4:ReliefZone(p.X,p.Z);
  return !ReliefLit(zone);
 }
 void SetRelief(ReliefView next){
  if(next.zones==null||next.zones.Length!=4)return;
  reliefChange=null;
  for(int i=0;i<4;i++){
   bool lit=next.zones[i]==6;
   if(lit==ReliefLit(i+1))continue;
   capitalLampSelected=false;
   reliefChange=lit?reliefAreas[i]+"复明 · "+reliefPerks[i]:"矿区断供 · 选择救援街区";
  }
  bool newRound=relief==null||next.round!=relief.round;
  relief=next;
  if(newRound)reliefTarget=0;
  if(next.delivered<24&&next.zones[reliefTarget]==6){
   reliefLot=6;reliefTarget=Array.FindIndex(next.zones,n=>n<6);
  }
  if(CapitalExploring&&reliefChange!=null)Talk(reliefChange);
 }
 void ReliefAction(string action,int amount=0){
#if UNITY_WEBGL && !UNITY_EDITOR
  if(reliefPending||reliefBlocked||!shared)return;
  Persist();
  reliefPending=true;
  PortSend(10,JsonUtility.ToJson(new ReliefOrder{action=action,round=relief.round,at=relief.delivered,amount=amount,zone=reliefTarget}));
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
   SetRelief(result.relief);
   if(result.relief.cargo==0&&life.ore==0)reliefLot=state.cash>=ReliefCost(6)?6:ReliefAffordable;
   if(reliefChange!=null)result.message+=" · "+reliefChange;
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
  reliefLot=life.ore>0||state.cash>=ReliefCost(6)?6:ReliefAffordable;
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
  Text(done?"全城复明 · 王城铁匠免费休整":"点选优先救援的街区 · 每区 6 矿石 · 矿洞通关得 8 矿石",x+24,y+80,17,Color.white,false,612);
  bool busy=reliefPending||reliefBlocked;
  for(int i=0;i<4;i++){
   float left=x+24+i*155;
   int count=r.zones[i];
   bool lit=count==6;
   if(Btn(left,y+104,146,49,reliefAreas[i]+(lit?" 已复明":"  "+count+"/6"),!done&&reliefTarget==i)&&!busy&&!lit)reliefTarget=i;
   Text(reliefPerks[i],left,y+173,16,lit?gold:cream,true,146);
  }
  Text("全服 "+r.delivered+"/24 · 我交付 "+r.contribution+" · 前 12 份单价 4 金，之后 3 金 · 按贡献分 6 金",x+24,y+202,16,cream,false,612);
  if(busy){Text(reliefBlocked?"结算未确认，请刷新游戏":"港务处正在核账…",x+24,y+260,20,gold,false,612);return;}
  if(!done){
   int limit=6-r.zones[reliefTarget];
   int lot=Min(reliefLot,limit);
   if(Btn(x+24,y+224,52,48,"−"))reliefLot=Max(1,lot-1);
   Text(lot+" 份",x+76,y+248,19,cream,true,78);
   if(Btn(x+154,y+224,52,48,"+"))reliefLot=Min(limit,lot+1);
   int n=Min(lot,life.ore),pay=3*n+Min(n,Max(0,12-r.delivered));
   if(Btn(x+220,y+224,416,48,n>0?"库存交给"+reliefAreas[reliefTarget]+" "+n+" 份  +"+pay+" 金":"暂无库存 · 采购或前往矿洞",n>0)&&n>0)ReliefAction("sell",n);
  }else if(Btn(x+24,y+224,612,48,r.wait>0?"港区休整  "+r.wait+" 秒":"发起下一轮全服救援")&&r.wait==0)ReliefAction("restart");
  string hint="收益可用于升阶、训练和开店";
  if(r.cargo>0){
   if(r.eta>0){
    Text("载矿 "+r.cargo+" 份 · 约 "+r.eta+" 秒后到港",x+24,y+311,19,mint,true,612);
    hint="可离开经营或冒险 · 货物跨期保留";
   }else{
    int n=Min(r.cargo,6-r.zones[reliefTarget]);
    int pay=3*n+Min(n,Max(0,12-r.delivered));
    if(!done&&Btn(x+24,y+284,390,55,"到港直交"+reliefAreas[reliefTarget]+" "+n+" 份  +"+pay+" 金",true))ReliefAction("direct",n);
    if(Btn(x+424,y+284,212,55,"全部入库  +"+r.cargo))ReliefAction("unload");
    hint="直交剩余矿石自动入库 · 也可留作锻造";
   }
  }else if(!done){
   int buy=Min(Min(reliefLot,6-r.zones[reliefTarget]),r.supply);
   int cost=ReliefCost(buy);
   if(Btn(x+24,y+284,612,55,buy>0?"采购 "+buy+" 份   −"+cost+" 金   ·   "+ReliefSeconds()+" 秒到港   ·   外港余 "+r.supply:"外港补货中  "+r.refill+" 秒",buy>0)&&buy>0)ReliefAction("ship",buy);
   hint=state.cash<cost?"金币不足 · 减少数量或先去赚金币":"南港航程 20 → 8 秒 · 商街单价 3 → 2 金 · 整船 15 → 12 金";
  }
  if(r.bonus>0){
   if(Btn(x+24,y+348,612,50,"领取累计贡献分红  +"+r.bonus+" 金",true))ReliefAction("claim");
  }else Text(hint,x+24,y+373,17,mint,false,612);
  Text("营业分店有货时航程减半 · 等船时可离开",x+24,y+417,17,cream,false,612);
  if(Btn(x+24,y+448,192,55,"矿洞冒险"))Navigate(Place("mine"));
  if(Btn(x+232,y+448,192,55,"武器与潮刃"))Navigate(Place("gear"));
  if(Btn(x+440,y+448,196,55,"开店与补货"))Navigate(Place("shop"));
 }
}
