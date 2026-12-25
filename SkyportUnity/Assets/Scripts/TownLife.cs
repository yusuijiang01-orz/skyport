using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 float lensDistance=.71f,lensVelocity;
 bool Inside=>hero.position.z< -49&&Abs(hero.position.x)<4;
 bool Safe=>hero.position.z< -6;
 float orbit;
 int lookFinger=-1;
 Quaternion View=>Quaternion.Euler(0,orbit,0);
 Vector2 lookStart;
 float lookLast;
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
   if(Abs(delta.x)<16||Abs(delta.x)<Abs(delta.y))return;
   lookActive=true;
   lookLast=lookStart.x+Sign(delta.x)*16;
  }
  orbit+=(q.x-lookLast)*.21f;
  lookLast=q.x;
 }
 void Look(){
  if(page!=0||inspect){lookFinger=-1;return;}
  // Unity can emulate a held right mouse button from the second finger.
  // Never treat that mouse event as a camera drag.
  int count=Input.touchCount;
  if(count==0&&Time.unscaledTime>=touchUntil&&Input.GetMouseButton(1))
   orbit+=Input.GetAxis("Mouse X")*4;
  if(Input.GetKey(KeyCode.E))orbit+=Time.deltaTime*103;
  if(Input.GetKeyDown(KeyCode.R)){orbit=0;lookFinger=-1;}
  bool present=false;
  for(int i=0;i<count;i++){
   var t=Input.GetTouch(i);
   if(t.phase==TouchPhase.Began&&AtFishingSpot&&(FishButton.Contains(MapTouch(t.position))||FishExit.Contains(MapTouch(t.position))))continue;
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
 void HarbourCamera(V p){
  V focus=p+V.up*1.13f;
  V offset=View*new V(.37f,1.38f,-5.02f);
  float limit=Lerp(.71f,1,SmoothStep(0,1,(p.z+49.5f)/3));
  if(Inside){
   // Keep the camera inside the room, even when turning against the back wall.
   focus.y=quay+1.2f+lift*.17f;
   offset=View*new V(.37f,1.38f,-5.02f)*.71f;
   V eye=focus+offset;
   eye.x=Clamp(eye.x,-3.56f,3.56f);
   eye.z=Max(eye.z,-56.56f);
   if(Abs(eye.x)>1.32f||Abs(p.x)>1.32f)eye.z=Min(eye.z,-49.56f);
   float distance=Vector2.Distance(new Vector2(eye.x,eye.z),new Vector2(p.x,p.z));
   float close=1-SmoothStep(0,1,distance/3.2f);
   eye.y=Lerp(eye.y,quay+3.28f,close);
   V target=focus+View*new V(.263f,.09f,0)*(1-close)-V.up*(close*.28f);
   cam.transform.position=eye;
   cam.transform.rotation=View*Quaternion.Euler(Atan2(eye.y-target.y,Max(.05f,distance))*Rad2Deg,0,0);
   lensDistance=.71f;lensVelocity=0;
   return;
  }
  for(int i=0;i<screens.Count;i++){
   var r=screens[i];

   float near=0,far=limit;
   bool Slab(float delta,float axis,float extent){
    if(Abs(axis)<.0001f)return Abs(delta)<extent;
    float a=(delta-extent)/axis,b=(delta+extent)/axis;
    near=Max(near,Min(a,b));far=Min(far,Max(a,b));return near<=far;
   }
   bool shop=shopScreens.TryGetValue(i,out var pair);
   bool blocked=Slab(r.x-p.x,offset.x,r.z-.08f)&&Slab(r.y-p.z,offset.z,r.w+(shop?.14f:-.08f));
   if(shop){
    // Cut away only the shop between the lens and Mio. Keep its footprint and baked shadow.
    bool hide=blocked&&near<.61f;
    pair.house.enabled=pair.windows.enabled=!hide;
    if(hide)continue;
   }
   if(blocked)limit=Max(.21f,near-.04f);
  }
  // Keep the whole player in view even with the camera backed up against a shop.
  if(checking)lensDistance=limit;
  else lensDistance=SmoothDamp(lensDistance,limit,ref lensVelocity,.14f,6,Time.deltaTime);
  limit=Min(lensDistance,limit+.065f);
  float squeeze=1-SmoothStep(0,1,(limit-.21f)/.39f);
  focus.y-=.25f*squeeze;
  cam.transform.position=focus+offset*limit+V.up*(2.22f*squeeze);
  cam.transform.rotation=View*Quaternion.Euler(Atan2(offset.y*limit+2.22f*squeeze,5.02f*limit)*Rad2Deg-1.4f,0,0);
 }
 string District(){
  V p=hero.position;
  if(InQuarry)return trial==10?"潮落礁滩":trials[trial];
  if(CapitalExploring)return CapitalDistrict();
  if(Inside)return "潮声公寓  ·  201";
  if(p.z< -48)return "海风住宅区";
  if(p.z< -36)return "晨市长街";
  if(p.z< -26)return p.x>7?"白帆码头":"罗盘广场";
  if(p.z< -16)return "商会大道";
  if(Safe)return p.x>4?"牧场":p.x< -4?"南瓜田":"北城门";
  return p.z<10?"落风山径":p.z<18?"碧水桥":p.z<37?"灯笼村":"天空港";
 }
 void TownJob(){
  if(state.parcel){state.parcel=false;state.cash+=data.deliveryPay;state.count++;Talk("面包房收到了面粉，工钱 +"+data.deliveryPay+" 金币");}
  else{state.parcel=true;Talk("把面粉送往广场南侧的面包房");}
  Persist();ProgressionEvidence(state.parcel?"parcel-accepted":"parcel-delivered");
 }
 void TownHUD(float w,float h){
  if(InQuarry){QuarryHUD();return;}
  if(HousingHUD())return;
  V p=hero.position;
  bool Near(float x,float z,float r=2.6f)=>Abs(p.x-x)<r&&Abs(p.z-z)<r;
  bool Action(string s)=>Btn(w/2-115,h-208,230,56,s,true);
  if(Safe||pin!=null){
   V target=state.delivery?Pier(0,-6):state.parcel?Pier(-3.7f,-42):Pier(8,-31);
   if(Inside)target=Pier(0,-48);
   else if(!state.delivery&&!state.parcel&&p.z< -35&&p.x< -3)target=Pier(-2,-35);
   else if(state.parcel&&p.z> -34&&p.x>=0)target=Pier(2.5f,-35);
   else if(p.x<4&&p.z< -35&&!state.parcel&&!state.delivery)target=Pier(3,-34);
   else if(state.parcel&&p.z< -34&&p.x>0)target=Pier(-2,-35);
   if(pin!=null){
    target=pin.point;
    if(Inside&&pin.id!="home")target=Pier(0,-48);
    else if(pin.z> -6&&Safe)target=Pier(0,-6);
    else if(pin.z< -6&&!Safe)target=Pier(0,-6);
    if(walking!=null&&waypoint<way.Count)target=At(way[waypoint].x,way[waypoint].z);
    else if((pin.point-p).sqrMagnitude<3.2f)pin=null;
   }
   V relative=Quaternion.Inverse(View)*(target-p);
   float angle=Atan2(relative.x,relative.z)*Rad2Deg;
   var prev=GUI.matrix;var center=new Vector2(w/2,112);
   GUI.matrix=prev*Matrix4x4.TRS(new V(center.x,center.y,0),Quaternion.Euler(0,0,angle),V.one);
   Box(new Rect(-4,-34,8,12),gold,4);
   GUI.matrix=prev;
   if(Btn(center.x-21,center.y-21,42,42,"正"))orbit=0;
   Text("目标 "+RoundToInt(V.Distance(target,p))+" m",center.x-75,154,15,cream,true,150);
   void Label(float x,float z,string name){
    V a=cam.WorldToScreenPoint(Pier(x,z)+V.up*2.12f);
    if(a.z<2||a.z>16)return;
    float u=MapTouch(a).x,v=MapTouch(a).y;
    if(u<96||u<309&&v<286||u>w-95||v<175||v>h-195)return;
    Box(new Rect(u-61,v-17,122,34),night,15);
    Text(name,u-61,v,16,cream,true,122);
   }
   if(!Inside)foreach(var shop in data.venues){
    if((shop.point-p).sqrMagnitude<114&&shop.z<0)Label(shop.x,shop.z,shop.name);
   }
  }
  if(walking!=null){if(Action("停止导航"))Halt();return;}
  if(Inside){if(Action("休息 · 恢复体力")){hp=100;Talk("休息好了，出门沿街走到喷泉右转");}return;}
  if(GardenHUD()||FishingHUD())return;
  Venue nearest=null;float best=2.72f*2.72f;
  foreach(var shop in data.venues){
   if(shop.id=="home"||shop.id=="gate")continue;
   float r=(shop.point-p).sqrMagnitude;
   if(r<best){nearest=shop;best=r;}
  }
  if(nearest!=null){
   if(nearest.id=="dock"){
    if(Btn(w/2-140,h-399,280,48,"前往主城",true)){EnterCapital();return;}
    if(life.harborRescued&&Btn(w/2-140,h-332,280,48,"乘船 · 潮落礁滩")){
     trial=10;EnterQuarry();return;
    }
    if(Btn(w/2-140,h-275,280,50,CanEnterQuarry?"登船 · 救援货船":"航线冷却 "+Seconds(life.quarryReady)+" 秒")&&CanEnterQuarry){
     trial=2;dockJourney=true;EnterQuarry();return;
    }
    if(!state.parcel&&Action("接单 · 运送面粉")){TownJob();Navigate(Place("bread"));}
    else if(state.parcel&&Action("指引到面包房"))Navigate(Place("bread"));
    return;
   }
   if(nearest.id=="bread"&&state.parcel){
    if(Action("交付面粉  +"+data.deliveryPay)){TownJob();pin=null;}return;
   }
   if(nearest.id!="guild"){
    if(Action(nearest.name)){location=nearest;page=nearest.id=="desk"?1:nearest.id=="bank"?2:5;ProgressionEvidence("open-"+nearest.id);}
    return;
   }
  }
  if(Safe&&!Near(-4,-21))foreach(var local in people)if(local.body.gameObject.activeSelf&&V.Distance(local.body.position,p)<1.82f){
    if(Action("和居民聊聊"))Talk(local.line);return;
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

