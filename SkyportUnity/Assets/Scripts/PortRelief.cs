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
 // One focused task per state. Extra choices and settlement rules remain accessible.
 bool reliefChoose,reliefDetails;
 readonly Color reliefInk=new Color(.025f,.055f,.076f,.96f);
 readonly Color reliefEdge=Hex(0x9D814B);
 readonly Color reliefMuted=Hex(0xA8B9BD);
 // The HUD opens a fresh six-item order. Resolve exactly the same state
 // as the board, including whether the player can actually afford the order.
 ReliefGuideRules.Step ReliefStep(int lot){
  var r=relief;
  int limit=r.delivered==24?0:6-r.zones[Clamp(reliefTarget,0,3)];
  int buy=Max(0,Min(Min(lot,limit),r.supply));
  int sell=Min(Min(lot,limit),life.ore);
  return ReliefGuideRules.Resolve(reliefPending,reliefBlocked,r.delivered,r.bonus,r.cargo,r.eta,sell,buy>0&&state.cash>=ReliefCost(buy),r.supply);
 }
 Rect ReliefNoticeRect=>new Rect(22,294,276,70);
 bool ReliefNoticeVisible=>CapitalExploring&&page==0&&!inspect&&!hidden&&relief!=null;
 bool ReliefNotice(){
  if(!ReliefNoticeVisible)return false;
  Rect r=ReliefNoticeRect;
  float x=r.x,y=r.y;
  Box(r,reliefInk,8);
  Box(new Rect(x+2,y+7,3,56),gold,1);
  Text("港务委托 · "+relief.delivered+"/24",x+14,y+21,18,reliefMuted,false,220);
  Text(ReliefGuideRules.Label(ReliefStep(6))+"  >",x+14,y+48,25,cream,false,252);
  if(!GUI.Button(r,"",GUIStyle.none))return false;
  Cue(1);
  reliefLot=6;
  reliefChoose=reliefDetails=false;page=10;return true;
 }
 bool ReliefMain(float x,float y,float w,string label,bool active=true){
  Rect r=new Rect(x,y,w,86);
  Box(new Rect(x,y+3,w,86),new Color(0,0,0,.24f),9);
  Box(r,active?Hex(0xC4A161):Hex(0x33474D),9);
  Text(label,x,y+43,29,active?Hex(0x132A31):reliefMuted,true,w);
  bool tap=GUI.Button(r,"",GUIStyle.none);
  if(!tap||!active)return false;
  Cue(1);return true;
 }
 void ReliefDistrictSelect(float x,float y,bool busy){
  Text("先救援哪处街区？",x+36,y+110,36,cream,false,808);
  Text("每区需要 6 矿石，复明后获得不同服务。",x+36,y+160,25,reliefMuted,false,808);
  string[] desc={"航程缩短 20 → 8 秒","铁匠提供免费休整","采购从 3 金降为 2 金","居民恢复通行"};
  for(int i=0;i<4;i++){
   float xx=x+36+(i%2)*414,yy=y+201+(i/2)*142;
   bool lit=relief.zones[i]==6;
   Rect box=new Rect(xx,yy,398,122);
   Box(box,Hex(0x132D39),7);
   if(i==reliefTarget&&!lit)Box(box,reliefEdge,7,2);
   Box(new Rect(xx+12,yy+16,5,90),lit?mint:reliefEdge,2);
   Text(reliefAreas[i]+(lit?" · 已复明":"  "+relief.zones[i]+"/6"),xx+28,yy+32,29,lit?mint:cream,false,356);
   Text(desc[i],xx+28,yy+82,23,reliefMuted,false,356);
   if(GUI.Button(box,"",GUIStyle.none)&&!lit&&!busy){Cue(1);reliefTarget=i;reliefLot=6;reliefChoose=false;}
  }
  if(Btn(x+36,y+511,808,72,"返回委托"))reliefChoose=false;
 }
 void ReliefRouteEarn(){
  if(CapitalExploring){CapitalGuideTo("南门 · 白帆长桥",0,-126);Talk("返回白帆码头，接单赚取金币");}
  else Navigate(Place("dock"));
 }
 void ReliefBoard(){
  if(relief==null){page=0;return;}
  float panelW=880,panelH=630,x=(W-panelW)/2,y=(Ht-panelH)/2;
  Box(new Rect(0,0,W,Ht),new Color(0,.018f,.03f,.46f),0);
  Box(new Rect(x-3,y+7,panelW+6,panelH),new Color(0,0,0,.22f),14);
  Box(new Rect(x,y,panelW,panelH),reliefInk,14);
  Box(new Rect(x+1,y+1,panelW-2,panelH-2),new Color(.68f,.55f,.34f,.48f),14,1.3f);
  Box(new Rect(x+36,y+23,30,3),gold,1);
  Text("港务委托",x+80,y+27,20,reliefMuted,false,230);
  Text("第 "+relief.round+" 轮",x+658,y+27,19,reliefMuted,false,110);
  if(Btn(x+796,y+12,66,64,"×")&&!reliefPending){page=0;return;}
  var r=relief;
  bool busy=reliefPending||reliefBlocked,done=r.delivered==24;
  if(reliefChoose&&!done){ReliefDistrictSelect(x,y,busy);return;}
  reliefTarget=Clamp(reliefTarget,0,3);
  int limit=done?0:6-r.zones[reliefTarget];
  int available=Max(0,Min(Min(reliefLot,limit),r.supply));
  int buy=available;
  int sell=Min(Min(reliefLot,limit),life.ore);
  int direct=Min(r.cargo,limit);
  string area=reliefAreas[reliefTarget];
  string title=done?"全城复明": "恢复"+area;
  Text(title,x+36,y+83,42,cream,false,680);
  string subtitle=done?"街灯已亮，居民恢复生活。":"矿灾断了能源供应，运来矿石，让街灯重新亮起。";
  Text(subtitle,x+36,y+136,25,reliefMuted,false,808);
  // A single, large six-part progress indicator only for the current goal.
  int progress=done?6:r.zones[reliefTarget];
  for(int i=0;i<6;i++)Box(new Rect(x+36+i*77,y+171,69,13),i<progress?gold:Hex(0x29414A),2);
  Text(done?"24/24 矿石":progress+"/6 矿石",x+507,y+177,24,cream,false,140);
  if(!done&&Btn(x+665,y+147,179,61,"换街区")&&!busy){reliefChoose=true;return;}
  Box(new Rect(x+36,y+220,808,2),Hex(0x29414A),0);
  if(reliefDetails){
   float dx=x+29,dy=y+225;
   Box(new Rect(dx,dy,822,317),Hex(0x132D39),8);
   Text("全城 "+r.delivered+"/24 · 我的贡献 "+r.contribution,dx+18,dy+28,26,cream,false,790);
   Text("前12份每份4金，之后3金，完成按贡献分6金。",dx+18,dy+69,23,reliefMuted,false,790);
   Text("外港库存 "+r.supply+"  ·  待领取 "+r.bonus+" 金",dx+18,dy+107,23,reliefMuted,false,790);
   if(!done&&!busy){
    reliefLot=Clamp(reliefLot,1,Max(1,limit));
    if(Btn(dx+18,dy+131,64,61,"−"))reliefLot=Max(1,reliefLot-1);
    Text(reliefLot+" 份",dx+89,dy+162,25,cream,true,110);
    if(Btn(dx+206,dy+131,64,61,"+"))reliefLot=Min(limit,reliefLot+1);
    if(Btn(dx+284,dy+131,500,61,"确认数量并返回",true))reliefDetails=false;
   }
   if(!busy&&r.bonus>0&&Btn(dx+18,dy+202,766,50,"领取分红 +"+r.bonus+" 金",true))ReliefAction("claim");
   if(!busy&&Btn(dx+18,dy+261,375,50,"装备与潮刃"))Navigate(Place("gear"));
   if(!busy&&Btn(dx+409,dy+261,375,50,"开店与补货"))Navigate(Place("shop"));
   if(Btn(x+671,y+557,173,61,"返回委托")&&!busy)reliefDetails=false;
   return;
  }
  string[] payoff={"复明后：航程 20 → 8 秒","复明后：铁匠免费休整","复明后：采购 3 → 2 金","复明后：居民恢复通行"};
  Text(done?"本轮收益":payoff[reliefTarget],x+36,y+245,24,gold,false,808);
  string head="",body="",cta="",alt=null;bool act=true;string action=null;int amount=0;
  var step=ReliefStep(reliefLot);
  if(step==ReliefGuideRules.Step.Busy){head=reliefBlocked?"结算尚未确认":"正在核账";body=reliefBlocked?"请刷新游戏，保留已经结算的货物。":"正在确认货物与金币，请等待。";cta="请等待";act=false;}
  else if(step==ReliefGuideRules.Step.Bonus){head="领取救援分红";body="按本轮贡献结算，金币可用于成长。";cta="领取 +"+r.bonus+" 金";action="claim";}
  else if(step==ReliefGuideRules.Step.Transit){head="货船正在路上";body="还需 "+r.eta+" 秒，可以先去冒险或经营。";cta="继续探索";action="close";}
  else if(step==ReliefGuideRules.Step.Arrival){head="货船已到港";body=done?"货物可入库，留待下一轮。":"交付矿石，恢复"+area+"。";cta=done?"卸货入库 +"+r.cargo+" 矿石":"交付 "+direct+" 矿石  ·  +"+(3*direct+Min(direct,Max(0,12-r.delivered)))+" 金";
   action=done?"unload":"direct";amount=done?0:direct;act=done||direct>0;alt=done?null:"全部入库";}
  else if(step==ReliefGuideRules.Step.Done){head="本轮救援完成";body=r.wait>0?"下一轮 "+r.wait+" 秒后开放。":"可以发起下一轮救援。";cta=r.wait>0?"继续探索":"开启下一轮";action=r.wait>0?"close":"restart";}
  else if(step==ReliefGuideRules.Step.Deliver){head="交付已有矿石";body="交给"+area+"，库存 "+life.ore+" 矿石。";cta="交付 "+sell+" 矿石  ·  +"+(3*sell+Min(sell,Max(0,12-r.delivered)))+" 金";action="sell";amount=sell;}
  else if(step==ReliefGuideRules.Step.Buy){head="取得矿石";body="外港采购 "+buy+" 矿石，航程 "+ReliefSeconds()+" 秒。";cta="采购 "+buy+" 矿石  ·  "+ReliefCost(buy)+" 金";action="ship";amount=buy;alt="矿洞冒险 · 8 矿石";}
  else if(step==ReliefGuideRules.Step.Refill){head="外港正在补货";body="还需 "+r.refill+" 秒，也可以去矿洞取得矿石。";cta="前往矿洞";action="mine";}
  else{head="先赚取启动金币";body="返回白帆码头接单，或去矿洞获取矿石。";cta="前往码头接单";action="earn";alt="矿洞冒险 · 8 矿石";}
  Text(head,x+36,y+300,34,cream,false,808);
  Text(body,x+36,y+348,25,reliefMuted,false,808);
  if(ReliefMain(x+36,y+382,808,cta,act)){
   if(action=="close")page=0;
   else if(action=="earn")ReliefRouteEarn();
   else if(action=="mine")Navigate(Place("mine"));
   else if(action!=null)ReliefAction(action,amount);
  }
  if(alt!=null&&!busy&&Btn(x+36,y+480,808,72,alt)){
   if(alt=="全部入库")ReliefAction("unload");
   else Navigate(Place("mine"));
  }
  // Wallet and optional detail switch are visually quiet, never competing with CTA.
  Text(Coins(state.cash)+" 金  ·  "+life.ore+" 矿石",x+36,y+588,23,reliefMuted,false,350);
  if(Btn(x+671,y+557,173,61,reliefDetails?"收起说明":"查看说明")&&!busy)reliefDetails=!reliefDetails;

 }
}