using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 const int RouteBook=91;
 readonly Venue embarkation=new Venue{id="air_wharf",name="白帆空港",x=22,z=-31};
 Transform skyFerry;
 int ferryOrigin,ferryDestination;
 float ferryAge,ferryDuration;
 bool FerryAloft=>ferryDuration>0;
 int CurrentIsle {
  get{
   if(!hero||InQuarry||CapitalExploring||FerryAloft)return -1;
   V p=hero.position;
   return IsleWorld.Surface(p.x,p.z,out var id,out _)?id:-1;
  }
 }
 bool AtMooring {
  get{
   if(!hero||FerryAloft||InQuarry||CapitalExploring||PrologueActive||aboard||roomLayout!=null)return false;
   int id=CurrentIsle;
   return (id<0||id%4==0)&&(hero.position-IsleWorld.Port(id)).sqrMagnitude<2.6f*2.6f;
  }
 }
 static V Berth(int id)=>IsleWorld.Port(id)+(id<0?new V(0,.14f,-4.15f):V.up*2.11f);
 void BuildFerry(){
  skyFerry=Instantiate(windJunk,vistaRoot);
  skyFerry.name="云梭 · 十二岛客船";
  skyFerry.localScale=V.one*.76f;
  skyFerry.SetPositionAndRotation(Berth(-1),Quaternion.Euler(0,90,0));
 }
 bool Depart(int destination){
  if(!AtMooring||!Ready||lift>.01f||hp<=0||FishingActive||bucketMenu||walking!=null)return false;
  if(destination!=-1&&destination!=0&&destination!=4&&destination!=8)return false;
  ferryOrigin=CurrentIsle;if(destination==ferryOrigin)return false;
  Halt();page=0;bridgeHint=inspect=drag=touchHeld=false;attackFinger=moveFinger=lookFinger=-1;stick=Vector2.zero;
  rollRequest=jumpRequest=attackRequest=0;
  Play(Act.Idle,.12f);
  // An interrupted voyage always resumes on solid ground at the departure berth.
  CaptureTravelCheckpoint();Persist();
  ferryDestination=destination;ferryAge=0;
  ferryDuration=5.2f+V.Distance(Berth(ferryOrigin),Berth(destination))*.022f;
  skyFerry.gameObject.SetActive(true);
  FerryStep(0);Cue(7);return true;
 }
 void FerryStep(float dt){
  ferryAge+=dt;
  float u=Clamp01(ferryAge/ferryDuration),t=SmoothStep(0,1,u);
  V a=Berth(ferryOrigin),b=Berth(ferryDestination),heading=Flat(b-a).normalized;
  V side=V.Cross(V.up,heading);
  float climb=Sin(PI*u);
  V keel=V.Lerp(a,b,t)+V.up*climb*(42+V.Distance(a,b)*.065f)+side*(climb*8);
  var facing=Quaternion.LookRotation(heading);
  var list=facing*Quaternion.Euler(0,0,Sin(2*PI*u)*4);
  skyFerry.SetPositionAndRotation(keel,list);
  V deck=keel+list*new V(.59f,1.02f,-.73f);
  hero.SetPositionAndRotation(deck,facing);
  V eye=keel+side*(9.2f+climb*4)-heading*(3.08f+climb*1.3f)+V.up*(4.1f+climb*4);
  cam.transform.position=eye;
  cam.transform.LookAt(keel+V.up*1.94f+heading*2.15f);
  if(u<1)return;
  ferryDuration=0;cameraPitch=terrainLift=0;
  orbit=ferryDestination<0?-90:0;
  hero.SetPositionAndRotation(IsleWorld.Port(ferryDestination),View);
  skyFerry.gameObject.SetActive(ferryDestination<0);
  if(ferryDestination<0)skyFerry.rotation=Quaternion.Euler(0,90,0);
  TownTime();Follow();Persist();Talk("抵达"+IsleWorld.Name(ferryDestination));
 }
 Rect AtlasButton=>new Rect(W-(Handheld?329:292),19,Handheld?198:186,63);
 Rect BoardingButton=>new Rect(W/2-170,Ht-225,340,72);
 bool AtlasAllowed=>hero&&!CapitalExploring&&!InQuarry&&!PrologueActive&&!FishingActive&&!bucketMenu&&!inspect&&!aboard&&roomLayout==null&&!walletOpen;
 bool AtlasHit(Vector2 q)=>FerryAloft||page==RouteBook||IslandJournalHit(q)||AtlasAllowed&&(AtlasButton.Contains(q)||AtMooring&&BoardingButton.Contains(q));
 void OpenAtlas(){
  if(!AtlasAllowed)return;
  page=RouteBook;drag=false;stick=Vector2.zero;moveFinger=attackFinger=lookFinger=-1;ResetCameraPinch();Cue(1);
 }
 void VoyageInput(){
  if(!AtlasAllowed||page!=0)return;
  if(Input.GetKeyDown(KeyCode.F)&&AtMooring||Input.GetKeyDown(KeyCode.N)){OpenAtlas();return;}
  if(CurrentIsle>=0)IslandJournalInput();
 }
 void VoyageBar(){
  Box(new Rect(W/2-240,38,480,78),night,8);
  Text(IsleWorld.Name(ferryOrigin)+"   ·   飞往 "+IsleWorld.Name(ferryDestination),W/2-230,69,24,cream,true,460);
  Box(new Rect(W/2-206,96,412,4),enamel,2);
  Box(new Rect(W/2-206,96,412*Clamp01(ferryAge/ferryDuration),4),brass,2);
 }
 void VoyageActions(){
  if(!AtlasAllowed)return;
  if(PortAction(AtlasButton,Handheld?"十二岛航图":"N   十二岛航图")){OpenAtlas();return;}
  if(AtMooring&&!IslandJournalNearby&&walking==null&&!bridgeHint&&
   PortAction(BoardingButton,Handheld?"登上飞舟 · 选择航线":"F   登上飞舟 · 选择航线"))OpenAtlas();
 }
 static readonly int[] harbors={-1,0,4,8};
 static readonly string[] harborsTitle={"白帆码头","东岸 · 天衡阁","南溟 · 双汐岛","北天 · 星槎行宫"};
 void VoyageMap(){
  float x=(W-1044)/2,y=(Ht-638)/2;
  Box(new Rect(0,0,W,Ht),Wash(oldInk,.59f),0);
  AtlasGuide(x,y,"十二岛航图");
  if(ClosePage(new Rect(x+957,y+9,64,63))){page=0;return;}
  bool here=AtMooring;int islandId=CurrentIsle;
  V Plot(V p)=>new V(x+312+p.x*2.31f,y+268-p.z*1.925f,0);
  Text("索桥可步行通过  ·  金色菱标为飞舟码头",x+299,y+40,19,quietInk,false,612);
  var bounds=new Rect(x+26,y+91,656,518);
  Linen(bounds,new Color(.041f,.108f,.126f,.92f));
  for(int j=0;j<9;j++){
   float u=x+76+j*71;
   Stroke(u,bounds.y,u,bounds.yMax,Wash(mint,.06f));
   u=y+117+j*58;
   Stroke(bounds.x,u,bounds.xMax,u,Wash(mint,.06f));
  }
  Rose(x+93,y+158,38);Text("北",x+78,y+103,16,paperGold,true,30);
  void Connect(V p,V q,Color c,float width){V a=Plot(p),b=Plot(q);Stroke(a.x,a.y,b.x,b.y,c,width);}
  Connect(IsleWorld.Port(-1),new V(46,0,-31),mint,2);
  Connect(new V(46,0,-31),IsleWorld.Center(-1),mint,2);
  foreach(var link in IsleWorld.links)Connect(IsleWorld.Center(link.from),IsleWorld.Center(link.to),Wash(mint,.72f),2.3f);
  for(int i=0;i<IsleWorld.Count;i++){
   var p=Plot(IsleWorld.Center(i));float r=IsleWorld.Radius(i)*1.19f;
   Box(new Rect(p.x-r,p.y-r,r*2,r*2),i==islandId?Hex(0x467869):Hex(0x265152),r);
   if(i%4==0)AtlasGem(p.x,p.y,9,brass);
   else Box(new Rect(p.x-5,p.y-5,10,10),IslandFinished(i)?mint:cream,5);
   Text(IsleWorld.Name(i),p.x-62,p.y+23,19,i==islandId?paperGold:cream,true,124);
  }
  var basePort=Plot(IsleWorld.Port(-1));AtlasGem(basePort.x,basePort.y,9,brass);
  Text("白帆码头",basePort.x-80,basePort.y-25,21,paperGold,true,160);
  var lookout=Plot(IsleWorld.Center(-1));Text("听风台",lookout.x-101,lookout.y,18,cream,false,95);
  var player=Plot(hero.position);AtlasGem(player.x,player.y,7,hot);
  float left=x+704;
  Heading(here?"选择航程":"飞舟站点",left+5,y+118,28,paperGold,false,292);
  for(int i=0;i<4;i++){
   float row=y+152+i*81;
   int dest=harbors[i];bool current=dest==islandId;
   string caption=harborsTitle[i]+(current?"   · 此地":i==0?"":"   "+IslandProgress(i-1)+"/4");
   var r=new Rect(left,row,307,70);
   if(here&&!current){
    if(PortAction(r,caption)){if(!Depart(dest))Talk("站稳后再登船");return;}
   }else{
    Text(caption,left+16,row+33,20,current?mint:quietInk,false,298);
    BookRule(left,row+67,290);
   }
  }
  if(here){
   Text("选择目的地直接登船，航程免费。",left,y+510,19,mint,false,312);
   Text("中途离开将返回出发地。",left,y+550,18,quietInk,false,309);
  }else if(islandId<0&&!OnCauseway){
   Text("沿白帆码头往东，前往引航灯下。",left,y+497,18,cream,false,313);
   if(PortAction(new Rect(left,y+526,307,70),"步行前往飞舟码头")){page=0;Navigate(embarkation);}
  }else{
   Text(islandId<0?"向西回码头，向南过桥进群岛。":"跟随手记沿索桥抵达主岛。",left,y+507,19,cream,false,324);
   Text(islandId<0?"听风台南侧接晒盐亭。":"主岛南侧蓝灯下可登船。",left,y+548,18,mint,false,316);
  }
 }
}
