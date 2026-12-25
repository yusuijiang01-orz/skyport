using UnityEngine;
using System.Collections.Generic;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Intro-only motion is isolated from the economy, quest flags and normal
 // scene checkpoints. Only a genuinely new save gets introPending=true.
 enum PrologueStage { None, Shop, Voyage, Chase, Welcome }
 PrologueStage prologueStage;
 bool PrologueActive=>prologueStage!=PrologueStage.None;
 float prologueElapsed,prologueOldFov,prologueOldFar,prologueOldNear,prologueOldFogDensity;
 bool prologueOldFog,prologueOldCloud;
 Color prologueOldBackground;
 CameraClearFlags prologueOldClear;
 V prologueShipFrom,prologueEscapeStart;
 Transform prologueCreditorRoot;
 readonly List<V> prologueTrail=new();
 readonly Transform[] prologuePursuers=new Transform[2];
 readonly Transform[,] prologueBoots=new Transform[2,2];
 readonly int[] prologuePursuitIndex=new int[2];
 bool prologueCaught,prologueReplay;
 V prologueReturn;
 Quaternion prologueReturnFacing;float prologueReturnOrbit,prologueSavedTime;
 bool CanReplayPrologue=>!PrologueActive&&!state.prologuePending&&Safe&&!InQuarry&&!CapitalExploring&&roomLayout==null&&!aboard;
 const float ShopSeconds=19,VoyageSeconds=22;
 bool BeginPrologue(bool replay=false){
  if(PrologueActive||replay&&!CanReplayPrologue)return false;
  prologueReplay=replay;prologueReturn=hero.position;prologueReturnFacing=hero.rotation;prologueReturnOrbit=orbit;prologueSavedTime=time;
  try{
   BuildPrologueMaterials();
   prologueOldFov=cam.fieldOfView;prologueOldFar=cam.farClipPlane;prologueOldNear=cam.nearClipPlane;
   prologueOldFog=RenderSettings.fog;prologueOldFogDensity=RenderSettings.fogDensity;
   prologueOldBackground=cam.backgroundColor;prologueOldClear=cam.clearFlags;prologueOldCloud=legacyCloudline.enabled;
   Halt();page=0;inspect=false;autoFight=false;ClearCapitalMotion();fade=0;SafeControls();
   prologueStage=PrologueStage.Shop;prologueElapsed=0;
   prologueSet=PrologueSets.Shop(transform,PrologueShopOrigin,prologueShopMaterial,prologueGlowMaterial);
   hero.SetPositionAndRotation(PrologueShopOrigin+new V(-.20f,.02f,.44f),Quaternion.Euler(0,-40,0));
   Debug.Log("PROLOGUE_STAGE shop");
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Hex(0x242b37);cam.farClipPlane=60;cam.nearClipPlane=.04f;RenderSettings.fog=false;
   legacyCloudline.enabled=false;CameraShop(0);
   return true;
  }catch(System.Exception e){Debug.LogWarning("PROLOGUE_START_FAILED "+e.Message);FinishPrologue(false);return false;}
 }
 void RestorePrologueLens(){
  cam.fieldOfView=prologueOldFov;cam.farClipPlane=prologueOldFar;cam.nearClipPlane=prologueOldNear;
  cam.backgroundColor=prologueOldBackground;cam.clearFlags=prologueOldClear;
  RenderSettings.fog=prologueOldFog;RenderSettings.fogDensity=prologueOldFogDensity;legacyCloudline.enabled=prologueOldCloud;
 }
 void CameraShop(float t){
  float u=SmoothStep(0,1,Clamp01(t/13));
  V eye=V.Lerp(new V(2.82f,2.12f,-3.58f),new V(1.35f,1.72f,1.13f),u);
  V look=V.Lerp(new V(-.55f,1.32f,1.48f),new V(-.64f,1.08f,1.57f),u);
  if(t>13){
   float exit=SmoothStep(0,1,Clamp01((t-13)/5));
   eye=V.Lerp(eye,new V(2.9f,2.0f,1.3f),exit);
   look=V.Lerp(look,new V(.1f,1.2f,-3.8f),exit);
  }
  cam.transform.position=PrologueShopOrigin+eye;cam.transform.LookAt(PrologueShopOrigin+look);cam.fieldOfView=Lerp(57,44,u);
 }
 void BeginVoyage(){
  try{
   ClearPrologueSet();RestorePrologueLens();
   var dock=Place("dock");hero.SetPositionAndRotation(dock.point,Quaternion.identity);
   location=dock;orbit=0;page=0;
   if(!EnterCapital()||!capitalFullActive){BeginChase();return;}
   prologueShipFrom=CapitalOrigin+new V(3,37,-229);
   prologueSet=PrologueSets.CargoShip(transform,prologueShipFrom,prologueShipMaterial,prologueGlowMaterial,prologueClothMaterial);
   PrologueCloudBank(prologueSet,prologueShipFrom);
   prologueStage=PrologueStage.Voyage;prologueElapsed=0;fade=0;Debug.Log("PROLOGUE_STAGE voyage");
   CameraVoyage(0);
  }catch(System.Exception e){Debug.LogWarning("PROLOGUE_VOYAGE_FAILED "+e.Message);BeginChase();}
 }
 void CameraVoyage(float t){
  float u=SmoothStep(0,1,Clamp01(t/VoyageSeconds));
  V origin=prologueShipFrom+new V(0,.12f*Sin(t*1.5f),u*34);
  var delta=origin-prologueSet.position;prologueSet.position=origin;
  // Clouds float in world space; only the ship and passenger move together.
  foreach(Transform child in prologueSet)if(child.name.StartsWith("Moving cloudbank"))child.position-=delta*.97f;
  hero.SetPositionAndRotation(origin+new V(.35f,.25f,1.5f),Quaternion.identity);
  float camera=SmoothStep(0,1,Clamp01((t-3)/11));
  cam.transform.position=origin+V.Lerp(new V(20,10,-18),new V(3.7f,4.1f,-5.8f),camera);
  V focus=V.Lerp(origin+new V(0,3.5f,0),CapitalOrigin+new V(0,24,-35),camera);
  cam.transform.LookAt(focus);cam.fieldOfView=Lerp(49,54,camera);
 }
 void MakePrologueCreditor(int i,V p){
  var f=new Form();Color coat=Hex(0x3e3443),fur=i==0?Hex(0x9d7771):Hex(0x6a6f81),trim=Hex(0xb89362);
  f.Ball(V.up*.53f,new V(.33f,.45f,.29f),coat);
  f.Ball(V.up*1.02f,new V(.36f,.34f,.32f),fur);
  for(int s=-1;s<=1;s+=2){
   f.Pipe(new V(s*.22f,1.18f,0),new V(s*.29f,1.49f,0),.15f,.02f,fur,8);
   f.Ball(new V(s*.13f,1.06f,.29f),new V(.042f,.06f,.03f),Hex(0x252234),8);
   f.Ball(new V(s*.07f,.93f,.31f),new V(.09f,.065f,.053f),Hex(0xc3b3a5),8);
   f.Ball(new V(s*.34f,.55f,0),new V(.10f,.19f,.12f),coat,8);
  }
  f.Ball(new V(0,.97f,.36f),V.one*.036f,Hex(0x3d292d),6);
  f.PropPipe(V.up*1.28f,V.up*1.43f,.39f,.28f,coat,14);
  f.Block(new V(0,.72f,.29f),new V(.49f,.11f,.052f),trim);
  f.Block(new V(.13f,.68f,.32f),new V(.115f,.15f,.028f),Hex(0xb54b39),Quaternion.Euler(0,0,45));
  var root=f.Finish("Creditor agent "+i,prologueCreditorRoot,prologueShipMaterial);root.position=p;root.localScale=V.one*1.22f;
  prologuePursuers[i]=root;
  for(int k=0;k<2;k++){
   var leg=new Form();leg.Ball(new V(0,-.17f,.045f),new V(.11f,.135f,.16f),Hex(0x29232f),8);
   leg.Pipe(V.zero,V.down*.20f,.09f,.095f,coat,8);
   var b=leg.Finish("Coat boot",root,prologueShipMaterial);b.localPosition=new V((k==0?-1:1)*.15f,.31f,0);prologueBoots[i,k]=b;
  }
 }
 void ClearPrologueCreditor(){
  if(prologueCreditorRoot!=null){
   prologueCreditorRoot.gameObject.SetActive(false);
   foreach(var f in prologueCreditorRoot.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh!=null)Destroy(f.sharedMesh);
   Destroy(prologueCreditorRoot.gameObject);
  }
  prologueCreditorRoot=null;prologuePursuers[0]=prologuePursuers[1]=null;prologueTrail.Clear();
 }
 void BeginChase(){
  ClearPrologueSet();
  if(CapitalExploring)LeaveCapital();
  RestorePrologueLens();
  ClearCapitalMotion();Halt();page=0;fade=0;orbit=-90;
  prologueEscapeStart=At(13.5f,-31);
  if(!Free(prologueEscapeStart.x,prologueEscapeStart.z))prologueEscapeStart=At(9,-31);
  hero.SetPositionAndRotation(prologueEscapeStart,Quaternion.Euler(0,-90,0));
  prologueStage=PrologueStage.Chase;prologueElapsed=0;prologueCaught=false;Debug.Log("PROLOGUE_STAGE chase");
  ResetProloguePursuit();
  PrologueChaseFollow();TownTime();
 }
 void ResetProloguePursuit(){
  ClearPrologueCreditor();
  prologueCreditorRoot=Node("Prologue creditors",transform,V.zero);
  V p1=At(prologueEscapeStart.x+3.6f,prologueEscapeStart.z),p2=At(prologueEscapeStart.x+5.6f,prologueEscapeStart.z);
  if(!Free(p1.x,p1.z)||!ClearPath(p1,prologueEscapeStart))p1=At(prologueEscapeStart.x+1.0f,prologueEscapeStart.z);
  if(!Free(p2.x,p2.z)||!ClearPath(p2,p1))p2=p1+new V(.45f,0,.05f);
  MakePrologueCreditor(0,p1);MakePrologueCreditor(1,p2);
  prologuePursuitIndex[0]=prologuePursuitIndex[1]=0;
  prologueTrail.Add(prologueEscapeStart);
 }
 void PrologueMoveInput(){
  SafeControls();moveFinger=-1;
  if(Input.GetKeyDown(KeyCode.Space))RequestJump(.18f);
  if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.K))RequestRoll(.25f);
  if(Input.touchCount>0){
   touchUntil=Time.unscaledTime+.35f;
   int prior=prologueMoveFinger;bool has=false;
   for(int i=0;i<Input.touchCount;i++)if(Input.GetTouch(i).fingerId==prior&&Input.GetTouch(i).phase!=TouchPhase.Ended&&Input.GetTouch(i).phase!=TouchPhase.Canceled)has=true;
   if(!has)prior=-1;
   stick=Vector2.zero;drag=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);var local=MapTouch(t.position);
    if(t.phase==TouchPhase.Began){
     var d=new Vector2(Screen.width-padR-t.position.x,t.position.y-padB)/scale;
     if(Vector2.Distance(d,rollPos)<=72){RequestRoll(.25f);continue;}
     if(Vector2.Distance(d,jumpPos)<=72){RequestJump(.28f);continue;}
     if(prior<0&&local.x<W*.46f&&local.y>Ht*.42f){prior=t.fingerId;anchor=t.position;}
    }
    if(t.fingerId==prior){drag=true;stick=Vector2.ClampMagnitude((t.position-anchor)/(scale*74),1);}
   }
   moveFinger=prologueMoveFinger=prior;return;
  }
  prologueMoveFinger=-1;
  if(Time.unscaledTime<touchUntil){drag=false;stick=Vector2.zero;return;}
  if(Input.GetMouseButtonDown(0)&&Input.mousePosition.x<Screen.width*.46f&&Input.mousePosition.y<Screen.height*.6f){anchor=Input.mousePosition;drag=true;}
  if(!Input.GetMouseButton(0))drag=false;
  stick=drag?Vector2.ClampMagnitude(((Vector2)Input.mousePosition-anchor)/(scale*62),1):Vector2.zero;
 }
 int prologueMoveFinger=-1;
 void PrologueChaseFollow(){
  Follow();
  // Shorter over-the-shoulder camera follows the existing collision-checked
  // view ray; it does not let a rear pursuer's head fill the screen.
  V focus=hero.position+V.up*1.18f;
  cam.transform.position=V.Lerp(focus,cam.transform.position,.61f);
  cam.transform.LookAt(focus+View*V.forward*.5f);
 }
 void Pursuit(float dt){
  if((Flat(hero.position)-Flat(prologueTrail[prologueTrail.Count-1])).sqrMagnitude>.34f*.34f)prologueTrail.Add(At(hero.position.x,hero.position.z));
  for(int i=0;i<2;i++){
   if(prologueElapsed<1.5f+i*.65f)continue;
   var p=prologuePursuers[i];int index=prologuePursuitIndex[i];
   while(index<prologueTrail.Count-1&&(Flat(p.position)-Flat(prologueTrail[index])).sqrMagnitude<.24f*.24f)index++;
   prologuePursuitIndex[i]=index;
   V d=Flat(prologueTrail[index]-p.position);
   if(d.magnitude>.05f){
    V step=V.ClampMagnitude(d,(i==0?3.35f:3.1f)*dt);
    V next=p.position+step;
    if(Free(next.x,next.z)&&ClearPath(p.position,next))p.position=At(next.x,next.z);
    p.rotation=Quaternion.RotateTowards(p.rotation,Quaternion.LookRotation(d),240*dt);
    float swing=Sin(prologueElapsed*11+i)*36;
    prologueBoots[i,0].localRotation=Quaternion.Euler(swing,0,0);prologueBoots[i,1].localRotation=Quaternion.Euler(-swing,0,0);
   }
   if(V.Distance(Flat(hero.position),Flat(p.position))<1.15f&&!Flying&&act!=Act.Roll){prologueCaught=true;hero.SetPositionAndRotation(prologueEscapeStart,Quaternion.Euler(0,-90,0));ClearCapitalMotion();orbit=-90;prologueElapsed=0;ResetProloguePursuit();return;}
  }
 }
 void PrologueTick(float dt,bool input=true,Vector2 qaAxis=default){
  if(!PrologueActive)return;if(input)SafeControls();prologueElapsed+=dt;
  switch(prologueStage){
   case PrologueStage.Shop:
    if(prologueElapsed>13){
     float u=SmoothStep(0,1,Clamp01((prologueElapsed-13)/5));hero.position=PrologueShopOrigin+V.Lerp(new V(-.20f,.02f,.44f),new V(.06f,.02f,-3.75f),u);hero.rotation=Quaternion.Euler(0,180,0);
     if(act!=Act.Walk)Play(Act.Walk,.16f);
    }
    Sample(dt,1);CameraShop(prologueElapsed);if(prologueElapsed>=ShopSeconds)BeginVoyage();break;
   case PrologueStage.Voyage:
    if(act!=Act.Idle)Play(Act.Idle,.11f);Sample(dt,1);CameraVoyage(prologueElapsed);
    if(prologueElapsed>=VoyageSeconds)BeginChase();break;
   case PrologueStage.Chase:
    if(input){PrologueMoveInput();Look();}
    time+=dt;Tick(dt,input?Axis():qaAxis,false,false);TownTime();PrologueChaseFollow();
    var bread=Place("bread");
    if(bread!=null&&Destination(hero.position,bread)){ClearPrologueCreditor();ClearCapitalMotion();prologueStage=PrologueStage.Welcome;prologueElapsed=0;Debug.Log("PROLOGUE_STAGE welcome");Follow();break;}
    Pursuit(dt);break;
   case PrologueStage.Welcome:
    if(act!=Act.Idle)Play(Act.Idle,.1f);Sample(dt,1);Follow();break;
  }
  if(input&&Input.GetKeyDown(KeyCode.Escape))FinishPrologue(true);
 }
 void FinishPrologue(bool complete){
  var old=prologueStage;
  ClearPrologueSet();ClearPrologueCreditor();
  if(CapitalExploring)LeaveCapital();
  if(old!=PrologueStage.None)RestorePrologueLens();
  prologueStage=PrologueStage.None;prologueElapsed=0;time=prologueSavedTime;ClearCapitalMotion();Halt();page=0;inspect=false;fade=0;
  if(prologueReplay){hero.SetPositionAndRotation(prologueReturn,prologueReturnFacing);orbit=prologueReturnOrbit;}
  else if(old==PrologueStage.Shop||old==PrologueStage.Voyage||old==PrologueStage.Chase){
   // Skip always lands in an already walkable original harbor. It does
   // not award goods or money, complete a job, or create a new map.
   var dock=Place("dock");V spawn=At(9,-31);
   if(dock!=null&&Free(spawn.x,spawn.z))hero.SetPositionAndRotation(spawn,Quaternion.identity);
   else hero.SetPositionAndRotation(At(0,-53),Quaternion.identity);orbit=0;
  }
  if(complete&&!prologueReplay){state.prologuePending=false;Persist();Debug.Log("PROLOGUE_STAGE complete "+(old==PrologueStage.Welcome?"story":"skip"));}
  if(complete&&prologueReplay)Debug.Log("PROLOGUE_REPLAY_RETURN");prologueReplay=false;
  TownTime();Follow();
 }
#if UNITY_EDITOR || (UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA)
 void PreviewPrologueFlow(string scenario){
  float cash=state.cash;int count=state.count,ore=life.ore;bool parcel=state.parcel;bool pending=state.prologuePending;
  if(scenario=="prologue-flow-shop"){
   PreviewAssert(!PrologueActive&&BeginPrologue()&&prologueStage==PrologueStage.Shop,"actual intro shop entry");
   for(int i=0;i<150;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Shop&&hero.position.y>60,"story shop frame");
  }else if(scenario=="prologue-flow-voyage"){
   for(int i=0;i<600&&prologueStage==PrologueStage.Shop;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Voyage&&CapitalExploring,"shop to actual city voyage");
   for(int i=0;i<240;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Voyage,"actual voyage camera");
  }else if(scenario=="prologue-flow-chase"){
   for(int i=0;i<600&&prologueStage==PrologueStage.Voyage;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Chase&&!CapitalExploring&&prologuePursuers[0]!=null&&Free(hero.position.x,hero.position.z),"actual port chase entry");
   PreviewAssert(Plan(hero.position,Place("bread")),"safe route to merchant blocked");
   Debug.Log("PROLOGUE_CHASE_ROUTE_READY "+way.Count+" waypoints from "+hero.position+" via "+string.Join(" / ",way));
  }else if(scenario=="prologue-flow-welcome"){
   PreviewAssert(prologueStage==PrologueStage.Chase&&Plan(hero.position,Place("bread")),"chase route missing");
   var route=way.ToArray();int idx=0;
   for(int k=0;k<1800&&prologueStage==PrologueStage.Chase;k++){
    if(idx<route.Length&&V.Distance(Flat(hero.position),Flat(route[idx]))<.32f)idx++;
    V q=idx<route.Length?Quaternion.Inverse(View)*Flat(route[idx]-hero.position):V.zero;
    PrologueTick(.04f,false,new Vector2(q.x,q.z).normalized);
    PreviewAssert(!prologueCaught,"controlled route caught; revisiting chase design");
   }
   PreviewAssert(prologueStage==PrologueStage.Welcome&&Destination(hero.position,Place("bread")),"real movement to merchant failed entry "+hero.position);
  }else if(scenario=="prologue-flow-finished"){
   PreviewAssert(prologueStage==PrologueStage.Welcome,"merchant story not reached");
   FinishPrologue(true);PreviewAssert(!PrologueActive&&!CapitalExploring&&prologueSet==null&&prologueCreditorRoot==null&&Destination(hero.position,Place("bread")),"intro cleanup or normal harbour return");
   Debug.Log("PROLOGUE_FLOW_PASS timed shop and voyage, actual movement, no payout, normal harbor");
  }else if(scenario=="prologue-flow-skip"){
   PreviewAssert(!PrologueActive&&BeginPrologue(),"restart skip fixture");
   FinishPrologue(true);PreviewAssert(!PrologueActive&&Free(hero.position.x,hero.position.z)&&DockEntranceNear(Place("dock")),"skip must go to original safe harbor");
   Debug.Log("PROLOGUE_SKIP_PASS safe port, no payouts");
  }else if(scenario=="prologue-flow-replay"){
   var back=hero.position;float view=orbit;state.prologuePending=false;PreviewAssert(CanReplayPrologue&&BeginPrologue(true),"old profile replay not available");FinishPrologue(true);PreviewAssert(!PrologueActive&&V.Distance(hero.position,back)<.02f&&Mathf.Abs(orbit-view)<.01f,"replay changed prior location");Debug.Log("PROLOGUE_REPLAY_PASS original location and balance");
  }
  PreviewAssert(cash==state.cash&&ore==life.ore&&parcel==state.parcel&&count==state.count,"intro minted or spent economy assets");
 }
#endif
 void DrawPrologue(){
  float w=W,h=Ht;
  if(prologueStage==PrologueStage.Chase){
   Box(new Rect(20,17,350,100),new Color(.03f,.04f,.06f,.78f),8);
   Text("白帆码头",35,38,24,cream);Text(prologueCaught?"快跑！不要停下。":"甩开债主，前往商铺。",35,67,18,Color.white);
   Text("移动摇杆"+"  ·  "+"跳跃 / 闪避",35,92,14,cream);
   var bread=Place("bread");
   if(bread!=null){
    V relative=Quaternion.Inverse(View)*(bread.point-hero.position);
    float angle=Atan2(relative.x,relative.z)*Rad2Deg;
    var prev=GUI.matrix;GUI.matrix=prev*Matrix4x4.TRS(new V(w/2,70,0),Quaternion.Euler(0,0,angle),V.one);
    Box(new Rect(-4,-27,8,22),gold,2);GUI.matrix=prev;
    Text(RoundToInt(V.Distance(bread.point,hero.position))+" m",w/2-68,105,18,cream,true,136);
   }
   Vector2 center=drag?new Vector2(Clamp((anchor.x-padL)/scale,70,w-70),Clamp(h-(anchor.y-padB)/scale,70,h-70)):new Vector2(128,h-117);
   DrawTouchJoystick(center,66,stick,drag);
   if(Circle(w-rollPos.x,h-rollPos.y,66,TouchRoll,false,cool))RequestRoll(.25f);
   if(Circle(w-jumpPos.x,h-jumpPos.y,66,TouchJump))RequestJump(.28f);
  }else{
   float fullW=Screen.width/scale,fullX=-padL/scale;Box(new Rect(fullX,-padT/scale,fullW,padT/scale+55),Color.black,0);Box(new Rect(fullX,h-110,fullW,110+padB/scale),new Color(.02f,.028f,.04f,.90f),0);
   string line=prologueStage==PrologueStage.Shop?(prologueElapsed<6?"那批货物消失后，我失去了一切。":prologueElapsed<13?"债主：开门！今天必须还钱！":"这座城没有我的容身之处了。"):prologueStage==PrologueStage.Voyage?(prologueElapsed<10?"下一艘商船，前往白帆码头。":"远方就是浮空港。也许这里还有机会。"):"商人：你先躲在这里。码头正缺人送货。";
   Text(line,52,prologueStage==PrologueStage.Welcome?h-86:h-62,24,cream,true,w-104);
   if(prologueStage==PrologueStage.Welcome){
    Text("浮空港",w/2-210,h*.36f,58,cream,true,420);
    if(Btn(w/2-110,h-53,220,40,"开始旅程",true))FinishPrologue(true);
   }else if(Btn(w-128,h-56,104,38,"继续")){if(prologueStage==PrologueStage.Shop)BeginVoyage();else BeginChase();}
  }
  if(Btn(w-110,12,98,39,"跳过"))FinishPrologue(true);
 }
}
