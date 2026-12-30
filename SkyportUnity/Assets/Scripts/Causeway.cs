using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 // The last pier plank and the south road share world coordinates. Only
 // the movement controller transfers ownership at the end of the deck.
 const float PierEnd=24.65f,TurnX=46,TurnZ=-31,HalfLane=1.85f,SouthRoad=51.5f;
 bool bridgeHint,returningOnFoot;
 float nextCityLoad;
 static bool CausewayFloor(float x,float z)=>
  x>=PierEnd&&x<=TurnX+HalfLane&&Abs(z-TurnZ)<=HalfLane||
  Abs(x-TurnX)<=HalfLane&&z>=TurnZ&&z<=SouthRoad||SouthSpur(x,z);
 bool OnCauseway=>hero!=null&&!capitalActive&&!InQuarry&&CausewayFloor(hero.position.x,hero.position.z);
 void ShowBridgeRoute(){
  Halt();bridgeHint=true;
  Talk("沿码头向东走，到桥头向北");
 }
 #if SKYPORT_LOCAL_QA
 float bridgeSample;
 #endif
 void UpdateCityView(){
  #if SKYPORT_LOCAL_QA
  if(hero!=null&&!InQuarry&&hero.position.x>6&&hero.position.z<80&&Time.unscaledTime>=bridgeSample){
   bridgeSample=Time.unscaledTime+.25f;
   BridgeEvidence(CapitalExploring?"in-city":OnCauseway?"on-bridge":"in-town");
  }
  #endif
  if(capitalActive||InQuarry||hero==null||CurrentIsle>=0||FerryAloft)return;
  var p=hero.position;
  if(OnCauseway){
   bridgeHint=false;
   if(Abs(velocity.z)>1&&p.z>=TurnZ+2)returningOnFoot=velocity.z<0;
   else if(Abs(velocity.x)>1&&p.z<TurnZ+2)returningOnFoot=velocity.x<0;
   if((capitalRoot==null||!capitalRoot.gameObject.activeSelf)&&Time.unscaledTime>=nextCityLoad){
    nextCityLoad=Time.unscaledTime+8;
    var bridgeLoadTimer=System.Diagnostics.Stopwatch.StartNew();
    if(LoadCapital()){
     long loaded=bridgeLoadTimer.ElapsedMilliseconds;capitalRoot.gameObject.SetActive(true);nextCityLoad=0;
     Debug.Log(System.FormattableString.Invariant($"CAPITAL_BRIDGE_ACTIVATE_CPU load={loaded} activation={bridgeLoadTimer.ElapsedMilliseconds-loaded} t={Time.realtimeSinceStartup:F3}"));
    }
    else Talk("主城资源异常，请稍后重试");
   }
  }else if(p.x<20){
   returningOnFoot=false;
   if(capitalRoot!=null&&capitalRoot.gameObject.activeSelf)capitalRoot.gameObject.SetActive(false);
  }
 }
 bool WalkIntoCity(V p,V step){
  if(!OnCauseway||p.z+step.z<=SouthRoad||step.z<=0)return false;
  if(!Ready||walking!=null||page!=0||capitalGrid==null)return true;
  float x=Clamp(p.x+step.x-TurnX,-HalfLane,HalfLane);
  float z=p.z+step.z-CapitalOrigin.z;
  if(!capitalGrid.TryHeight(x,z,out float h)||Abs(h)>.34f)return true;
  if(!EnterCapital(true))return true;
  hero.position=CapitalOrigin+new V(x,h,z);
  returningOnFoot=false;
  BridgeEvidence("city");
  Persist();
  return true;
 }
 bool WalkOutOfCity(V p,V step){
  if(step.z>=0||p.z+step.z>SouthRoad||Abs(p.x-TurnX)>HalfLane)return false;
  if(!Ready||page!=0||Abs(p.y-CapitalOrigin.y)>.34f)return true;
  if(!LeaveCapital(true))return true;
  hero.position=new V(Clamp(p.x+step.x,TurnX-HalfLane,TurnX+HalfLane),CapitalOrigin.y,p.z+step.z);
  returningOnFoot=true;
  BridgeEvidence("bridge");
  Persist();
  return true;
 }
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void BridgeEvidence(string area){
  Debug.Log(System.FormattableString.Invariant($"CAUSEWAY {area} x={hero.position.x:F2} z={hero.position.z:F2} cash={state.cash}"));
 }
 void CausewayHUD(){
  var p=hero.position;
  bool northLeg=returningOnFoot?p.z>TurnZ+HalfLane:p.x>=TurnX-HalfLane;
  float remaining=returningOnFoot?Max(0,p.z-TurnZ)+Max(0,p.x-PierEnd):Max(0,TurnX-p.x)+SouthRoad-p.z;
  string direction=returningOnFoot?(northLeg?"向南走":"向西走"):(northLeg?"向北走":"向东走");
  Box(new Rect(W/2-210,70,420,53),night,22);
  string sign=(returningOnFoot?"白帆码头":"王城南门")+"  ·  "+direction+"  "+CeilToInt(remaining)+" m";
  if(OnBalcony(p.x,p.z))sign="北 · 白帆长桥     东南 · 晒盐亭";
  else if(SouthSpur(p.x,p.z))sign=velocity.z>.05f?"白帆长桥  ·  向北走  "+CeilToInt(TurnZ-p.z)+" m":
    "听风台  ·  向南走  "+CeilToInt(p.z-BalconyZ-LandingRadius)+" m";
  else if(Abs(p.z-TurnZ)<2.2f&&p.x>TurnX-6)sign="北 · 王城     南 · 听风台     西 · 码头";
  if(Abs(p.x-TurnX)<2.2f&&Abs(p.z-ParkGateZ)<6)sign="东 · 星愿欢乐港";
  Text(sign,W/2-210,96,23,cream,true,420);
  BridgeControls();
 }
 void BridgeControls(){
  DrawHotbar();
  Vector2 center=drag?new Vector2(Clamp((anchor.x-padL)/scale,70,W-70),Clamp(Ht-(anchor.y-padB)/scale,70,Ht-70)):new Vector2(128,Ht-117);
  DrawTouchJoystick(center,96,stick,drag);
  if(Circle(W-rollPos.x,Ht-rollPos.y,66,TouchRoll,false,cool))RequestRoll(.25f);
  if(Circle(W-jumpPos.x,Ht-jumpPos.y,66,TouchJump))RequestJump(.28f);
  if(!DrawFishingControl()&&Circle(W-attackPos.x,Ht-attackPos.y,92,TouchAttack,touchHeld))Strike();
 }
 void BuildCauseway(HarborVista vista){
  var deck=new Form();
  Color timber=Hex(0x986346),edge=Hex(0x513b36),brassTrim=Hex(0xe6b35c);
  V Point(float x,float y,float z)=>new V(x,CapitalOrigin.y+y,z);
  void Rail(V a,V b){
   int spans=CeilToInt(V.Distance(a,b)/3.3f);
   deck.Beam(a+V.up*.78f,b+V.up*.78f,.11f,edge);
   deck.Beam(a+V.up*.36f,b+V.up*.36f,.07f,timber);
   for(int i=0;i<=spans;i++){
    var pos=V.Lerp(a,b,(float)i/spans);
    deck.Block(pos-V.up*1.6f,new V(.25f,5.1f,.25f),edge);
    deck.Block(pos+V.up*.96f,new V(.31f,.1f,.31f),brassTrim);
    if(i%3!=0)continue;
    vista.QuayLamp(pos,b-a);
   }
  }
  const float start=24.94f,outer=TurnX+2.15f,inner=TurnX-2.15f;
  void Boards(bool north,float from,float to){
   int n=CeilToInt((to-from)/.42f);float width=(to-from)/n;
   for(int i=0;i<n;i++){
    float u=from+(i+.5f)*width;
    deck.Block(north?Point(TurnX,-.12f,u):Point(u,-.12f,TurnZ),
     north?new V(4.3f,.24f,width-.006f):new V(width-.006f,.24f,4.3f),timber*(1+(i*7%5)*.045f));
   }
  }
  Boards(false,start,outer);Boards(true,TurnZ+2.15f,50.02f); // Paving starts 1.5m before the first traversable grid row.
  Rail(Point(start,0,TurnZ-2.15f),Point(inner,0,TurnZ-2.15f));
  Rail(Point(start,0,TurnZ+2.15f),Point(inner,0,TurnZ+2.15f));
  Rail(Point(inner,0,TurnZ+2.15f),Point(inner,0,SouthRoad));
  Rail(Point(outer,0,TurnZ-2.15f),Point(outer,0,ParkGateZ-2.6f));Rail(Point(outer,0,ParkGateZ+2.6f),Point(outer,0,SouthRoad));
  vista.EndQuayBatch();
  // Overlap the first row of road tiles with a shallow stone abutment.
  deck.Block(Point(TurnX,-.29f,50.82f),new V(4.32f,.60f,1.66f),Hex(0xb6aca0));
  foreach(int side in new[]{-1,1}){
   float x=TurnX+side*2.22f;
   deck.Block(Point(x,-.65f,50.82f),new V(.48f,2.16f,1.9f),Hex(0x847c73));
   deck.Block(Point(x,.48f,50.82f),new V(.56f,.13f,1.98f),Hex(0xd4c3a0));
  }
  var crossing=new Material(earth);crossing.SetFloat("_Mode",9);
  deck.Finish("White Sail crossing",transform,crossing);
  var bay=new Form();
  bay.Quad(new V(13,2.67f,8),new V(13,2.67f,77),new V(109,2.67f,77),new V(109,2.67f,8),Hex(0x176aa5));
  bay.Finish("North channel",transform,clearWater);
 }
}
