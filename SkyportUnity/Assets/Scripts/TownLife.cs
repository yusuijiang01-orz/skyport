using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 float workView,workVelocity,terrainLift;
 bool Inside=>roomLabObject?RoomLabInside(hero.position):hero.position.z< -49&&Abs(hero.position.x)<4;
 bool Safe=>InPark||OnCauseway||hero.position.z< -6||CurrentIsle>=0||FerryAloft;
 float orbit;
 int lookFinger=-1;
 Quaternion View=>Quaternion.Euler(0,orbit,0);
 Vector2 lookStart;
 Vector2 lookLast;
 bool lookActive;
 void BeginLook(int finger,Vector2 q){
  if(lookFinger!=-1||q.x<W*.56f||q.x>=W-195||q.y<=210||q.y>=Ht-115)return;
  if(MineFocused){if(MineLayout.BlocksWorld(q.x,Ht-q.y,MineInteractVisible))return;}
  else if(Vector2.Distance(new Vector2(W-q.x,q.y),rollPos)<82)return;
  lookFinger=finger;lookStart=q;lookActive=false;
 }
 void MoveLook(Vector2 q){
  if(!lookActive){
   Vector2 delta=q-lookStart;
   float fraction=CameraGestureRules.DragFraction(delta.x,delta.y);if(fraction<=0)return;
   lookActive=true;lookLast=lookStart+delta*(1-fraction);
  }
  Vector2 deltaLook=q-lookLast;orbit+=deltaLook.x*CameraGestureRules.HorizontalRate;cameraPitch=CameraGestureRules.Pitch(cameraPitch,deltaLook.y);if(Abs(deltaLook.y)>.01f)CameraGestureTrace("look");
  lookLast=q;
 }
 void Look(){
  if(bucketMenu||FishingActive||page!=0||inspect||cameraPinchedThisFrame){lookFinger=-1;return;}
  // Unity can emulate a held right mouse button from the second finger.
  // Never treat that mouse event as a camera drag.
  int count=Input.touchCount;
  if(count==0&&Time.unscaledTime>=touchUntil){
   if(Input.GetMouseButton(1)){orbit+=Input.GetAxis("Mouse X")*4;cameraPitch=CameraGestureRules.Pitch(cameraPitch,Input.GetAxis("Mouse Y")*22);}
   float wheel=Input.mouseScrollDelta.y;if(Abs(wheel)>.001f)ZoomCamera(Pow(1.13f,wheel));
  }
  if(Input.GetKey(KeyCode.E))orbit+=Time.deltaTime*103;
  if(Input.GetKeyDown(KeyCode.R)){orbit=0;cameraPitch=0;cam.fieldOfView=48;lookFinger=-1;ResetCameraPinch();}
  bool present=false;
  for(int i=0;i<count;i++){
   var t=Input.GetTouch(i);
   if(t.phase==TouchPhase.Began&&(ParkHit(MapTouch(t.position))||AtlasHit(MapTouch(t.position))||WorkHit(MapTouch(t.position))||AtFishingSpot&&FishTouch(MapTouch(t.position))))continue;
   if(t.fingerId==moveFinger||t.fingerId==attackFinger||t.fingerId==hotbarFinger)continue;
   Vector2 q=(t.position-new Vector2(padL,padB))/scale;
   if(t.phase==TouchPhase.Began)BeginLook(t.fingerId,q);
   if(lookFinger!=t.fingerId)continue;
   if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){lookFinger=-1;continue;}
   present=true;
   if(t.phase==TouchPhase.Moved)MoveLook(q);
  }
  if(!present)lookFinger=-1;
 }
 // Sample the full arm, including the near plane. Rise immediately to keep it
 // above the hill, then ease out of the correction rather than bouncing downhill.
 V ClearHarborSlope(V focus,V eye){
  float needed=0;
  for(int i=2;i<=16;i++){
   float u=i/16f;V q=V.Lerp(focus,eye,u);
   float floor=Floor(q.x,q.z);
   needed=Max(needed,(floor+Lerp(.16f,.50f,u)-q.y)/u);
  }
  terrainLift=Max(needed,terrainLift*Exp(-8*Time.unscaledDeltaTime));
  return eye+V.up*terrainLift;
 }
 void HarbourCamera(V p){
  // A shared shoulder view for keeper conversations. Lift both faces clear
  // of the lower dialogue panel and restore the player's orbit on close.
  if(page==IslePage&&islePane==IslePageKind.Talk&&CurrentIsle>=0){
   V npc=IsleWorld.Npc(CurrentIsle);
   V facing=Flat(npc-p).normalized;
   V right=V.Cross(V.up,facing);
   V gaze=V.Lerp(p,npc,.54f)+V.up*.89f;
   cam.transform.position=gaze+right*2.84f-facing*1.97f+V.up*.86f;
   cam.transform.LookAt(gaze);
   return;
  }
  V focus=p+V.up*(page==15?.43f:1.13f);
  float goal=WorkingHere?(GardenContext?1:.68f):0;
  workView=SmoothDamp(workView,goal,ref workVelocity,.32f,2.4f,Time.unscaledDeltaTime);
  float work=SmoothStep(0,1,workView);
  // Leave room above the rooftops for the floating districts at the neutral angle.
  // Rejoin the original camera arc at either pitch limit and for close-up jobs.
  float skyline=(1-work)*(1-SmoothStep(0,1,Abs(cameraPitch)/22f));
  V localOffset=CameraOrbitOffset(new V(Lerp(.57f,.36f,work),1.04f+4.07f*work-.49f*skyline,-4.12f));
  V offset=View*localOffset;
  if(Inside){
   // Keep the camera inside the room, even when turning against the back wall.
   focus.y=quay+1.2f+lift*.17f;
   offset=View*CameraOrbitOffset(new V(.37f,1.38f,-5.02f),true)*.71f;
   V eye=focus+offset;
   eye.x=Clamp(eye.x,-3.56f,3.56f);
   eye.z=Max(eye.z,-56.56f);
   if(Abs(eye.x)>1.32f||Abs(p.x)>1.32f)eye.z=Min(eye.z,-49.56f);
   float distance=Vector2.Distance(new Vector2(eye.x,eye.z),new Vector2(p.x,p.z));
   float close=1-SmoothStep(0,1,distance/3.2f);
   eye.y=Clamp(Lerp(eye.y,quay+3.28f,close),quay+.45f,quay+3.45f);
   V target=focus+View*new V(.263f,.09f,0)*(1-close)-V.up*(close*.28f);
   cam.transform.position=eye;
   cam.transform.rotation=View*Quaternion.Euler(Atan2(eye.y-target.y,Max(.05f,distance))*Rad2Deg,0,0);
   terrainLift=0;
   return;
  }
  focus+=View*new V(0,-.59f,.83f)*work;
  V lens=ClearHarborSlope(focus,focus+offset);
  V arm=lens-focus;
  foreach(var entry in shopScreens){
   var r=screens[entry.Key];var pair=entry.Value;
   float near=0,far=1;
   bool Slab(float delta,float axis,float extent){
    if(Abs(axis)<.0001f)return Abs(delta)<extent;
    float a=(delta-extent)/axis,b=(delta+extent)/axis;
    near=Max(near,Min(a,b));far=Min(far,Max(a,b));return near<=far;
   }
   // A cutaway never moves the camera, including when crossing a shop corner.
   bool blocked=Slab(r.x-focus.x,arm.x,r.z+.14f)&&Slab(r.y-focus.z,arm.z,r.w+.24f);
   pair.house.enabled=pair.windows.enabled=!blocked;
  }
  cam.transform.position=lens;
  cam.transform.rotation=View*Quaternion.Euler(Atan2(arm.y,CameraBackDistance(localOffset))*Rad2Deg-1.4f*(1-work),0,0);
 }
 string District(){
  V p=hero.position;
  if(InQuarry)return trial==10?"潮落礁滩":trials[trial];
  if(CapitalExploring)return CapitalDistrict();
  if(CurrentIsle>=0)return IsleWorld.Name(CurrentIsle);
  if(OnBalcony(p.x,p.z))return "听风台";
  if(SouthSpur(p.x,p.z))return "登云栈道";
  if(OnCauseway)return "白帆长桥";
  if(Inside)return "潮声公寓  ·  201";
  if(p.z< -48)return "海风住宅区";
  if(p.z< -36)return "晨市长街";
  if(p.z< -26)return p.x>7?"白帆码头":"罗盘广场";
  if(p.z< -16)return "商会大道";
  if(Safe)return p.x>4?"牧场":p.x< -4?"南瓜田":"北城门";
  return p.z<10?"落风山径":p.z<18?"碧水桥":p.z<37?"灯笼村":"天空港";
 }
 void TownJob(){
  if(state.parcel){if(state.chapter==0)state.chapter=1;state.parcel=false;state.cash+=data.deliveryPay;state.count++;Talk("面包房收到了面粉，工钱 +"+data.deliveryPay+" 金币");}
  else{state.parcel=true;Talk("把面粉送往广场南侧的面包房");}
  Persist();ProgressionEvidence(state.parcel?"parcel-accepted":"parcel-delivered");
 }
 // One world interaction. All existing dock services are available only after choosing the NPC.
 void DockServices(){
  float w=760,h=570,x=(W-w)/2,y=(Ht-h)/2;
  Box(new Rect(0,0,W,Ht),new Color(.015f,.03f,.05f,.52f),0);
  Book(new Rect(x,y,w,h));
  Text("白帆码头 · 阿岚",x+35,y+42,34,cream,false,620);
  Text(state.parcel?"面粉已经装好，送到面包房。":state.chapter==5?"商会撤了你的欠单。七号船今天又要出港了。":state.chapter==0?"七号船没沉。把缝过的面粉袋捎给麦穗。":"查账的事我记着。缺盘缠也能在这里接活。",x+35,y+91,24,reliefMuted,false,690);
  if(Btn(x+w-81,y+14,60,54,"×")){page=0;return;}
  if(ReliefMain(x+35,y+125,w-70,state.parcel?"指引到面包房":"接单 · 运送面粉",true)){
   page=0;if(!state.parcel)TownJob();Navigate(Place("bread"));return;
  }
  Text("航线与其他服务",x+35,y+244,21,reliefMuted);
  float bw=(w-82)/2,l=x+35,rr=l+bw+12;
  if(Btn(l,y+271,bw,72,"主城步行路线")){page=0;ShowBridgeRoute();return;}
  if(Btn(rr,y+271,bw,72,"港务委托")&&relief!=null){reliefLot=6;reliefChoose=reliefDetails=false;page=10;return;}
  if(Btn(l,y+355,bw,72,"矿洞冒险")){page=0;Navigate(Place("mine"));return;}
  if(Btn(rr,y+355,bw,72,MerchantGuideLabel)){if(life.shops==0&&state.cash<MerchantOpeningCapital){Talk("先接单赚取金币");return;}page=0;GuideMerchant();return;}
  if(Btn(l,y+439,bw,72,"任务日志"))OpenLog();
  if(Btn(rr,y+439,bw,72,"去栈桥钓鱼"))FollowLog(3);
 }
 void TownHUD(float w,float h){
  if(InQuarry){QuarryHUD();return;}
  if(HousingHUD())return;
  V p=hero.position;
  bool Near(float x,float z,float r=2.6f)=>Abs(p.x-x)<r&&Abs(p.z-z)<r;
  bool Action(string s)=>PortAction(new Rect(w/2-148,h-224,296,62),s);
  if(bridgeHint||!WorkingHere&&!DockContext&&!DeliveryAtDestination&&(Safe||pin!=null)){
   V target=state.delivery?Pier(0,-6):state.parcel?Pier(-3.7f,-42):Pier(8,-31);
   if(Inside)target=Pier(0,-48);
   else if(!state.delivery&&!state.parcel&&p.z< -35&&p.x< -3)target=Pier(-2,-35);
   else if(state.parcel&&p.z> -34&&p.x>=0)target=Pier(2.5f,-35);
   else if(p.x<4&&p.z< -35&&!state.parcel&&!state.delivery)target=Pier(3,-34);
   else if(state.parcel&&p.z< -34&&p.x>0)target=Pier(-2,-35);
   if(LogOn&&pin==null&&state.tracked==0&&state.chapter<5)target=Place(StoryTarget).point;
   if(pin!=null){
    target=pin.point;
    if(Inside&&pin.id!="home")target=Pier(0,-48);
    else if(pin.z> -6&&Safe)target=Pier(0,-6);
    else if(pin.z< -6&&!Safe)target=Pier(0,-6);
    if(walking!=null&&waypoint<way.Count)target=At(way[waypoint].x,way[waypoint].z);
    else if((pin.point-p).sqrMagnitude<3.2f)pin=null;
   }
   if(bridgeHint)target=Pier(46,-31);
   V relative=Quaternion.Inverse(View)*(target-p);
   float angle=Atan2(relative.x,relative.z)*Rad2Deg;
   CompassTrack(angle,V.Distance(target,p));
   void Label(float x,float z,string name){
    V a=cam.WorldToScreenPoint(Pier(x,z)+V.up*2.12f);
    if(a.z<2||a.z>16)return;
    float u=MapTouch(a).x,v=MapTouch(a).y;
    if(u<96||u<309&&v<286||u>w-95||v<175||v>h-195)return;
    Box(new Rect(u-61,v-17,122,34),night,15);
    Text(name,u-61,v,16,cream,true,122);
   }
   if(!Inside)foreach(var shop in data.venues){
    if((pin==shop||state.parcel&&shop.id=="bread")&&(shop.point-p).sqrMagnitude<114&&shop.z<0)Label(shop.x,shop.z,shop.name);
   }
  }
  if(bridgeHint){if(Action("取消指引"))bridgeHint=false;return;}
  if(walking!=null){if(Action("停止导航"))Halt();return;}
  if(Inside){if(Action("休息 · 恢复体力")){hp=100;Persist();if(roomLabObject)Debug.Log("MERCHANT_ROOM_REST hp="+hp);Talk("休息好了，出门沿街走到喷泉右转");}return;}
  if(WorkingHere||FishingActive)return;
  Venue nearest=null;float best=2.72f*2.72f;
  foreach(var shop in data.venues){
   if(shop.id=="home"||shop.id=="gate")continue;
   float r=(shop.point-p).sqrMagnitude;
   if(r<best){nearest=shop;best=r;}
  }
  if(nearest!=null){
   if(nearest.id==StoryTarget&&state.chapter!=3){
    bool dock=nearest.id=="dock";
    if(PortAction(DockTalkRect,state.chapter==0?(state.parcel?"主线 · 交给麦穗":"主线 · 询问领班"):state.chapter==1?"主线 · 查货单":state.chapter==2?"主线 · 查船印":"主线 · 交还原账")){
     StartConversation();return;
    }
    if(PortAction(new Rect(w/2-145,h-150,290,62),dock?"码头服务":nearest.name)){
     location=nearest;
     if(dock)page=11;else if(nearest.id=="desk")OpenDesk();else page=5;
    }
    return;
   }
   if(nearest.id=="dock"){
    var r=DockTalkRect;
    if(PortAction(r,"与领班交谈"))page=11;
    return;
   }
   if(nearest.id=="bread"&&state.parcel){
    if(Action("交付面粉  +"+data.deliveryPay)){TownJob();pin=null;}return;
   }
   if(nearest.id!="guild"){
    string title=nearest.id=="shop"&&life.shops>0?(life.branches[0].open?"我的商铺 · 营业中":"我的商铺 · 休业中"):nearest.name;
    if(Action(title)){if(nearest.stall!=0){var keeper=people.Find(a=>a.imported!=null&&a.body.gameObject.activeSelf&&a.place>=0&&a.place<data.venues.Length&&data.venues[a.place]==nearest);if(keeper!=null)keeper.imported.Speak();}location=nearest;if(nearest.id=="desk")OpenDesk();else page=nearest.id=="bank"?2:5;ProgressionEvidence("open-"+nearest.id);}
    return;
   }
  }
  if(Safe&&!Near(-4,-21))foreach(var local in people)if(local.body.gameObject.activeSelf&&V.Distance(local.body.position,p)<1.82f){
    if(Action("和居民聊聊")){if(local.imported!=null)local.imported.Speak();Talk(state.parcel?"麦穗正在等面粉，去广场南边找她。":state.chapter==1?"林舟在交易所，他手里有每一趟船的底账。":state.chapter==2?"铁匠铺在广场西边，老炉认得船印。":state.chapter==4?"阿岚还在等你，快带原账去码头。":local.line);}return;
  }
  if(!state.delivery&&(Near(-4,-21)||p.z>=-6&&p.z<5)&&Action("接取药箱")){state.delivery=true;hp=100;Talk("出北门过桥，靠左到药店");Persist();}
  if(state.delivery&&p.z>20&&p.z<29&&p.x<0&&Action("交付药箱")){state.delivery=false;Reward();}
 }
#if UNITY_STANDALONE
 IEnumerator TownQA(){
  yield return null;
  foreach(var s in new (string name,float x,float z,float yaw)[]{("Room",0,-53,0),("Rear",0,-53,180),("Wall",0,-56.4f,0),("Return",0,-49.4f,180),("Street",0,-46,0),("Square",-1,-38,13),("Port",9,-31,72),("Dock",15,-31,65),("Evening",0,-45,0),("Farm",0,-19,0),("FarmClose",-4.1f,-12,270),("Stall",-6,-39,-48),("Quarry",-6,0,-20),("NearShop",5,-38,0),("Spray",0,-35,0),("Pier",20,-31,90),("Marina",15,-31,140),("Gate",0,-4,0)}){
   time=s.name=="Evening"?228:3;life.yacht=s.name=="Marina";
   if(s.name=="FarmClose"){
    long now=FarmNow();life.farm.plots[0]=new FarmPlot{cropId=FarmCrop.Pumpkin,cycle=1,readyAtMs=now+30000};
    life.farm.plots[1]=new FarmPlot{cropId=FarmCrop.Pumpkin,cycle=1,readyAtMs=now-1};
   }
   DayLife();
   if(s.name=="FarmClose"&&(farmPlants[0]==null||!farmPlants[0].gameObject.activeSelf))Debug.LogError("Civic failed farm visual maturity");
   hero.position=At(s.x,s.z);orbit=s.yaw;hero.rotation=View;
   TownTime();Follow();yield return null;yield return new WaitForEndOfFrame();var rt=RenderTexture.GetTemporary(1440,810,24);
   cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   var pic=new Texture2D(1440,810,TextureFormat.RGB24,false);
   pic.ReadPixels(new Rect(0,0,1440,810),0,0);pic.Apply();
   RenderTexture.active=null;cam.targetTexture=null;
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),s.name+".png"),pic.EncodeToPNG());
   Destroy(pic);RenderTexture.ReleaseTemporary(rt);
  }
  hero.position=At(0,-53);orbit=0;
  void Walk(float x,float z){
   V d=At(x,z)-hero.position;int n=CeilToInt(d.magnitude/.1f);
   for(int i=0;i<n;i++)TravelBy(d/n);
   if(V.Distance(At(x,z),hero.position)>.15f)Debug.LogError("Blocked at "+hero.position+" going to "+x+","+z);
  }
  Walk(0,-37);Walk(3,-35);Walk(3,-31);Walk(9,-31);TownJob();Walk(23,-31);Walk(9,-31);Walk(3,-31);Walk(3,-35);Walk(-3,-35);Walk(-3,-42);
  float before=state.cash;TownJob();if(state.parcel||state.cash!=before+data.deliveryPay)Debug.LogError("Pay mismatch");
  Walk(-3,-35);Walk(-2.4f,-34);Walk(-2.4f,-25);Walk(0,-23);Walk(0,0);
  CivicQA();
  for(float z=-16.2f;z<=-10.2f;z+=.2f)if(!Free(-8,z))Debug.LogError("Civic failed farm gate blocked at "+z.ToString("0.0"));
  for(int i=0;i<FarmState.PlotCount;i++){
   V plot=FarmWorldPosition(i);
   if(!Free(plot.x,plot.z))Debug.LogError("Civic failed farm plot blocked "+i);
  }
  location=Place("field");page=5;yield return new WaitForEndOfFrame();Shot("FarmUI");
  Debug.Log("Town QA finished");Application.Quit();
 }
#endif
}

