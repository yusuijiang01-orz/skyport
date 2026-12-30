using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 // The park connects physically to the east side of the existing bridge.
 const float ParkGateZ=-20f, ParkWest=48.0f,ParkEast=85f,ParkSouth=-28f,ParkNorth=42f;
 static bool ParkSurface(float x,float z)=> (x>=ParkWest&&x<=ParkEast&&z>=ParkSouth&&z<=ParkNorth)||
  (x>=47.55f&&x<ParkWest&&Abs(z-ParkGateZ)<2.5f);
 static float ParkHeight(float x,float z)=>CapitalOrigin.y;
 static bool ParkWalkable(float x,float z){
  if(!ParkSurface(x,z))return false;
  if(x<ParkWest+.28f&&Abs(z-ParkGateZ)>2.15f)return false;
  if(x>ParkEast-.30f||z<ParkSouth+.30f||z>ParkNorth-.30f)return false;
  // Track station is separate from the pedestrian platform; the rail support
  // feet and the other attraction footprints are kept outside walk lanes.
  if(x>55.0f&&x<57.7f&&z< -8.0f)return false;
  return true;
 }
 bool InPark=>hero&&!InQuarry&&!CapitalExploring&&!FerryAloft&&ParkSurface(hero.position.x,hero.position.z);
 readonly V coasterBoard=new V(53.7f,0,-21.5f);
 Transform parkRoot,coasterRoot;
 Transform[] coasterCars;
 HarborCoasterPath coasterTrack;
 HarborCoasterMotion coasterMotion;
 bool CoasterRiding=>coasterMotion!=null;
 bool coasterFirst=true,coasterReduced,coasterStarted,parkNear;
 float coasterWait,coasterYaw,coasterPitch,coasterSavedYaw,coasterSavedPitch,coasterSavedFov;
 Quaternion coasterSavedRotation;
 Renderer[] coasterHideRenderers;
 bool[] coasterHideStates;
 int coasterFinger=-1;
 AudioSource coasterWind,coasterClick;
 AudioClip coasterWindClip,coasterClackClip;
 int lastCoasterJoint;
 Rect ParkBoardButton=>new Rect(W/2-168,Ht-210,336,68);
 bool ParkCanBoard=>InPark&&!CoasterRiding&&page==0&&!inspect&&Ready&&lift<.02f&&!FishingActive&&!bucketMenu&&!PrologueActive&&hp>0&&Flat(hero.position-coasterBoard).sqrMagnitude<2.35f*2.35f;
 bool ParkHit(Vector2 p)=>ParkCanBoard&&ParkBoardButton.Contains(p);
 void BuildPark(){
  parkRoot=Node("Starwish amusement harbor",transform,V.zero);
  parkRoot.gameObject.SetActive(false);
 }
 // Delay visual generation until nearby. The deck and bridge use the same
 // coordinate system, and movement never loads another scene.
 void ParkProximity(){
  if(!hero||parkRoot==null)return;
  var p=hero.position;
  bool close=!InQuarry&&!CapitalExploring&&(p.x-54)*(p.x-54)+(p.z+12)*(p.z+12)<92*92;
  if(close&&!parkNear){CreateParkCoaster();parkNear=true;}
  if(parkRoot.gameObject.activeSelf!=close)parkRoot.gameObject.SetActive(close);
 }
 void CreateParkCoaster(){
  float h=CapitalOrigin.y;
  Color stone=Hex(0xb0a79a),wood=Hex(0x8e664c),dark=Hex(0x243b45),golden=Hex(0xe4ad59),
   creamStone=Hex(0xdfc9a5),red=Hex(0xb93837),green=Hex(0x278c84),steel=Hex(0xc0ced3);
  var deck=new Form();
  // Stone seawall, wooden boardwalk access and alternating stone pavers.
  deck.Block(new V((ParkWest+ParkEast)*.5f,h-1.4f,(ParkSouth+ParkNorth)*.5f),new V(ParkEast-ParkWest,2.8f,ParkNorth-ParkSouth),stone);
  deck.Block(new V(48,h-.12f,ParkGateZ),new V(1.5f,.24f,4.5f),wood);
  for(int z=-27;z<42;z++)for(int x=49;x<85;x++){
   bool lane=x<53||x>80||Abs(z+20)<2||Abs(z-15)<2;
   deck.Block(new V(x+.5f,h+.014f,z+.5f),new V(.985f,.035f,.985f),lane?creamStone*(.93f+.04f*((x+z+81)%4)):Hex(0xa7b5a3)*(.9f+.04f*((x*3+z+81)%4)));
  }
  void Rail(V a,V b){
   deck.Beam(a+V.up*.88f,b+V.up*.88f,.12f,dark);
   deck.Beam(a+V.up*.42f,b+V.up*.42f,.08f,wood);
   int n=CeilToInt(V.Distance(a,b)/2.4f);
   for(int i=0;i<=n;i++){V p=V.Lerp(a,b,i/(float)n);deck.Block(p+V.up*.5f,new V(.16f,1,.16f),dark);deck.RoundProp(p+V.up*1.07f,V.one*.13f,golden,8);}
  }
  Rail(new V(ParkWest,h,ParkSouth),new V(ParkWest,h,ParkGateZ-2.5f));
  Rail(new V(ParkWest,h,ParkGateZ+2.5f),new V(ParkWest,h,ParkNorth));
  Rail(new V(ParkWest,h,ParkSouth),new V(ParkEast,h,ParkSouth));
  Rail(new V(ParkEast,h,ParkSouth),new V(ParkEast,h,ParkNorth));
  Rail(new V(ParkEast,h,ParkNorth),new V(ParkWest,h,ParkNorth));
  deck.Finish("Amusement pier masonry and paving",parkRoot,earth);
  var architecture=new Form();var bulbs=new Form();
  // Carved timber entrance and lit finials, real ticket booths, station canopy.
  foreach(int s in new[]{-1,1}){
   V p=new V(50.1f,h,ParkGateZ+s*2.15f);
   architecture.PropPipe(p,p+V.up*4.35f,.22f,.15f,red,14);
   architecture.Block(p+V.up*.22f,new V(.62f,.45f,.62f),stone);
   architecture.RoundProp(p+V.up*4.48f,V.one*.33f,golden,12);
  }
  for(int i=0;i<24;i++){
   float a=PI*i/24,b=PI*(i+1)/24;
   V Q(float t)=>new V(50.1f,h+3.65f+2.14f*Sin(t),ParkGateZ+2.14f*Cos(t));
   architecture.Beam(Q(a),Q(b),.22f,golden);
   bulbs.RoundProp(Q(a)+V.left*.17f,V.one*.08f,Hex(0xffdf85),8);
  }
  // Boarding deck is on the west side of the front car; the train floor aligns
  // with the raised planks. No decorative mesh masks the rail contact.
  architecture.Block(new V(54.2f,h-.04f,-21.8f),new V(2.7f,.10f,12.2f),wood);
  architecture.Block(new V(53.6f,h+.07f,-21.5f),new V(2.6f,.14f,4.0f),creamStone);
  foreach(float z in new[]{-27f,-23f,-19f,-15f})foreach(float x in new[]{53f,58f}){
   architecture.PropPipe(new V(x,h,z),new V(x,h+4.0f,z),.14f,.12f,dark,12);
   architecture.RoundProp(new V(x,h+4.04f,z),V.one*.18f,golden,10);
  }
  for(int i=0;i<16;i++){
   float z=-28+i*.93f;
   architecture.Block(new V(55.4f,h+4.07f,z),new V(5.9f,.16f,.93f),i%2==0?red:creamStone);
   bulbs.RoundProp(new V(52.5f,h+3.90f,z),V.one*.08f,Hex(0xffcc70),8);
  }
  architecture.Block(new V(51.8f,h+1.9f,-25.4f),new V(1.35f,2.6f,1.65f),green);
  architecture.Block(new V(51.8f,h+3.25f,-25.4f),new V(1.8f,.18f,2.1f),golden);
  architecture.Finish("Starwish gate and roller coaster station",parkRoot,earth);
  bulbs.Finish("Park festoon lamps",parkRoot,lamps);
  coasterRoot=Node("Windrunner railway",parkRoot,V.zero);
  coasterTrack=new HarborCoasterPath(h);
  var rails=new Form();var supports=new Form();var ties=new Form();
  V RailAt(float d,float s)=>coasterTrack.Point(d)+coasterTrack.Frame(d)*new V(s,0,0);
  int segments=CeilToInt(coasterTrack.Length/.42f);
  for(int i=0;i<segments;i++){
   float a=coasterTrack.Length*i/segments,b=coasterTrack.Length*(i+1)/segments;
   foreach(float s in new[]{-.57f,.57f}) rails.PropPipe(RailAt(a,s),RailAt(b,s),.071f,.071f,steel,8,false);
  }
  int tieCount=CeilToInt(coasterTrack.Length/.90f);
  for(int i=0;i<tieCount;i++){
   float d=coasterTrack.Length*i/tieCount;
   var p=coasterTrack.Point(d);var rot=coasterTrack.Frame(d);
   ties.Block(p-rot*V.up*.10f,new V(1.49f,.13f,.20f),dark,rot);
   if(d<coasterTrack.LiftEnd)ties.Block(p-rot*V.up*.18f,new V(.19f,.11f,.39f),golden,rot);
  }
  int supportsCount=CeilToInt(coasterTrack.Length/5.3f);
  for(int i=0;i<supportsCount;i++){
   float d=coasterTrack.Length*i/supportsCount;
   V p=coasterTrack.Point(d);if(p.y<h+2.6f)continue;
   V side=coasterTrack.Frame(d)*V.right;
   V a=p+side*.76f-V.up*.18f,b=p-side*.76f-V.up*.18f;
   V feetA=new V(a.x,h+.15f,a.z)+Flat(side).normalized*.48f;
   V feetB=new V(b.x,h+.15f,b.z)-Flat(side).normalized*.48f;
   supports.PropPipe(feetA,a,.16f,.10f,dark,10);supports.PropPipe(feetB,b,.16f,.10f,dark,10);
   supports.Beam(a,b,.17f,golden);
   supports.Block(feetA-V.up*.10f,new V(.65f,.28f,.65f),stone);
   supports.Block(feetB-V.up*.10f,new V(.65f,.28f,.65f),stone);
   if(p.y>h+5)for(float y=h+3;y<p.y-1.1f;y+=3.6f){
    float k=(y-h)/(p.y-h);V ca=V.Lerp(feetA,a,k),cb=V.Lerp(feetB,b,Min(1,k+.11f));
    supports.Beam(ca,cb,.095f,dark);
   }
  }
  rails.Finish("Seamless paired steel rails",coasterRoot,earth);
  ties.Finish("Cross ties and lift chain",coasterRoot,earth);
  supports.Finish("Braced steel supports",coasterRoot,earth);
  coasterCars=new Transform[3];
  for(int i=0;i<coasterCars.Length;i++){
   var car=new Form();
   car.Block(new V(0,.31f,0),new V(1.45f,.39f,1.86f),dark);
   car.RoundProp(new V(0,.48f,.78f),new V(.72f,.29f,.45f),red,16);
   car.Block(new V(0,.48f,-.22f),new V(1.40f,.15f,1.13f),red);
   car.Block(new V(0,.62f,-.14f),new V(1.28f,.18f,.73f),green);
   car.Block(new V(0,.94f,-.51f),new V(1.28f,.75f,.18f),green);
   foreach(int s in new[]{-1,1}){
    car.RoundProp(new V(s*.67f,.54f,0),new V(.16f,.42f,.79f),red,12);
    foreach(float z in new[]{-.63f,.63f}){
     car.PropPipe(new V(s*.48f,.035f,z),new V(s*.75f,.035f,z),.16f,.16f,dark,16);
     car.PropPipe(new V(s*.75f,.035f,z),new V(s*.78f,.035f,z),.095f,.095f,steel,12);
    }
    car.PropPipe(new V(s*.57f,.67f,-.38f),new V(s*.57f,1.03f,.43f),.035f,.035f,golden,10);
   }
   car.PropPipe(new V(-.57f,1.03f,.43f),new V(.57f,1.03f,.43f),.046f,.046f,golden,12);
   coasterCars[i]=car.Finish("Windrunner coach "+(i+1),coasterRoot,earth);
  }
  SetCoasterCars(0,0);
 }
 void SetCoasterCars(float distance,float speed){
  for(int i=0;i<coasterCars.Length;i++){
   float s=distance-i*2.20f;
   // The chassis uses a geometrically banked track frame, independent of
   // speed: wheels remain glued to the exact same rail gauge.
   coasterCars[i].SetPositionAndRotation(coasterTrack.Point(s),coasterTrack.Frame(s));
  }
 }
 void ToggleCoasterView(){
  if(!CoasterRiding)return;
  coasterFirst=!coasterFirst;CoasterVisibility();
 }
 void CoasterVisibility(){
  if(coasterHideRenderers==null)return;
  for(int i=0;i<coasterHideRenderers.Length;i++)if(coasterHideRenderers[i])
   coasterHideRenderers[i].enabled=coasterHideStates[i]&&!coasterFirst;
 }
 bool BoardCoaster(){
  if(!ParkCanBoard||coasterCars==null)return false;
  Halt();lift=0;drag=touchHeld=false;stick=Vector2.zero;moveFinger=attackFinger=lookFinger=hotbarFinger=-1;
  jumpRequest=rollRequest=attackRequest=0;ResetCameraPinch();Play(Act.Idle,0);
  coasterSavedYaw=orbit;coasterSavedPitch=cameraPitch;coasterSavedFov=cam.fieldOfView;coasterSavedRotation=hero.rotation;
  // Persist a valid station checkpoint before the rider leaves the ground.
  hero.position=At(coasterBoard.x,coasterBoard.z);Persist();
  coasterMotion=new HarborCoasterMotion(coasterTrack);coasterFirst=true;coasterYaw=coasterPitch=0;coasterWait=1.5f;coasterStarted=false;coasterFinger=-1;
  coasterHideRenderers=hero.GetComponentsInChildren<Renderer>(true);
  coasterHideStates=new bool[coasterHideRenderers.Length];
  for(int i=0;i<coasterHideRenderers.Length;i++)coasterHideStates[i]=coasterHideRenderers[i].enabled;
  CoasterVisibility();PrepareCoasterSound();lastCoasterJoint=-1;cam.fieldOfView=69;coasterWind.Play();
  CoasterSeat(0);return true;
 }
 void CoasterSeat(float dt){
  Transform car=coasterCars[0];
  hero.SetPositionAndRotation(car.TransformPoint(new V(0,.04f,0)),car.rotation);
  Sample(0,1);
  if(galeHip){
   galeHip.position=car.TransformPoint(new V(0,.76f,-.18f));
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,car.TransformPoint(new V(-.21f,.38f,.46f)),car.forward);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,car.TransformPoint(new V(.21f,.38f,.46f)),car.forward);
   SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,car.TransformPoint(new V(-.31f,1.03f,.43f)),-car.up);
   SolveGaleLimb(galeUpper,galeFore,galeHand,car.TransformPoint(new V(.31f,1.03f,.43f)),-car.up);
  }
  var look=car.rotation*Quaternion.Euler(coasterPitch,coasterYaw,0);
  float v=coasterMotion.Speed;
  float j=coasterReduced?0:Min(.028f,.003f+v*.0009f);
  V tremor=car.up*j*Sin(coasterMotion.Distance*2*PI/.90f)+car.right*j*.38f*Sin(coasterMotion.Distance*4.3f);
  var eye=car.TransformPoint(new V(0,1.34f,.02f));
  if(coasterFirst){cam.transform.SetPositionAndRotation(eye+tremor,look);}
  else{cam.transform.SetPositionAndRotation(eye-look*V.forward*4.8f+car.up*1.52f+tremor,look);cam.transform.LookAt(eye+car.forward*1.1f);}
 }
 void CoasterInput(){
  if(Input.GetKeyDown(KeyCode.V))ToggleCoasterView();
  if(Input.GetKeyDown(KeyCode.Escape)){LeaveCoaster();return;}
  if(Input.touchCount==0){
   if(Input.GetMouseButton(1)){coasterYaw=Clamp(coasterYaw+Input.GetAxis("Mouse X")*4,-160,160);coasterPitch=Clamp(coasterPitch-Input.GetAxis("Mouse Y")*4,-65,65);}
   coasterFinger=-1;
  }else{
   bool active=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);var q=MapTouch(t.position);
    if(t.phase==TouchPhase.Began&&coasterFinger<0&&q.y>105&&q.y<Ht-95)coasterFinger=t.fingerId;
    if(t.fingerId!=coasterFinger)continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){coasterFinger=-1;continue;}
    active=true;
    if(t.phase==TouchPhase.Moved){coasterYaw=Clamp(coasterYaw+t.deltaPosition.x/scale*.23f,-160,160);coasterPitch=Clamp(coasterPitch-t.deltaPosition.y/scale*.20f,-65,65);}
   }
   if(!active)coasterFinger=-1;
  }
 }
 void CoasterTick(float dt){
  CoasterInput();if(!CoasterRiding)return;
  coasterWait-=dt;
  if(coasterWait<=0){coasterStarted=true;coasterMotion.Advance(dt);}
  SetCoasterCars(coasterMotion.Distance,coasterMotion.Speed);
  CoasterSeat(dt);
  float speed=coasterMotion.Speed;
  coasterWind.volume=coasterReduced?.03f:Clamp01(speed/25)*.17f;
  coasterWind.pitch=.72f+speed*.032f;
  int joint=FloorToInt(coasterMotion.Distance/(coasterMotion.Distance<coasterTrack.LiftEnd?.62f:1.8f));
  if(joint!=lastCoasterJoint&&speed>1.5f){lastCoasterJoint=joint;coasterClick.pitch=.76f+speed*.017f;coasterClick.PlayOneShot(coasterClackClip,.13f);}
  if(coasterMotion.Complete)LeaveCoaster();
 }
 void LeaveCoaster(){
  if(!CoasterRiding)return;
  coasterMotion=null;coasterWind.Stop();coasterClick.Stop();
  coasterFirst=false;CoasterVisibility();coasterHideRenderers=null;coasterHideStates=null;
  SetCoasterCars(0,0);
  hero.SetPositionAndRotation(At(coasterBoard.x,coasterBoard.z),coasterSavedRotation);
  orbit=coasterSavedYaw;cameraPitch=coasterSavedPitch;cam.fieldOfView=coasterSavedFov;
  coasterFinger=-1;lift=0;velocity=V.zero;Play(Act.Idle,0);Sample(0,1);ResetCameraPinch();Follow();Persist();
 }
 void PrepareCoasterSound(){
  if(coasterWind)return;
  // Original procedural wind and rail-clack effects, no imported music.
  const int hz=22050;var noise=new System.Random(7714);
  var wind=new float[hz*2];float n=0;
  for(int i=0;i<wind.Length;i++){n=.92f*n+.08f*((float)noise.NextDouble()*2-1);wind[i]=n*.5f;}
  for(int i=0;i<512;i++){float t=i/512f;wind[i]*=t;wind[wind.Length-1-i]*=t;}
  coasterWindClip=AudioClip.Create("Original ride wind",wind.Length,1,hz,false);coasterWindClip.SetData(wind,0);
  var clack=new float[hz/12];
  for(int i=0;i<clack.Length;i++){float t=i/(float)hz;clack[i]=Exp(-54*t)*(.25f*Sin(t*2*PI*370)+.16f*((float)noise.NextDouble()*2-1));}
  coasterClackClip=AudioClip.Create("Original rail joint",clack.Length,1,hz,false);coasterClackClip.SetData(clack,0);
  coasterWind=gameObject.AddComponent<AudioSource>();coasterWind.playOnAwake=false;coasterWind.loop=true;coasterWind.clip=coasterWindClip;coasterWind.volume=0;
  coasterClick=gameObject.AddComponent<AudioSource>();coasterClick.playOnAwake=false;
 }
 void ParkHud(){
  Box(new Rect(W/2-191,70,382,51),night,20);Text("星愿欢乐港",W/2-191,95,24,cream,true,382);
  BridgeControls();
  if(ParkCanBoard&&PortAction(ParkBoardButton,Handheld?"乘坐过山车":"F  乘坐过山车"))BoardCoaster();
 }
 void CoasterHud(){
  Box(new Rect(W/2-208,22,416,60),night,8);
  Text("风行者 · "+(coasterStarted?RoundToInt(coasterMotion.Speed*3.6f)+" km/h":"安全压杆已锁定"),W/2-208,51,22,cream,true,416);
  Box(new Rect(W/2-180,73,360,3),enamel,1);Box(new Rect(W/2-180,73,360*Clamp01(coasterMotion.Distance/coasterTrack.Length),3),brass,1);
  if(PortAction(new Rect(W-208,Ht-86,194,65),coasterFirst?"第三人称":"第一人称"))ToggleCoasterView();
  if(PortAction(new Rect(16,Ht-86,178,65),"返回站台"))LeaveCoaster();
  if(CoasterRiding&&PortAction(new Rect(W-208,14,194,64),coasterReduced?"轻震动":"减少震动"))coasterReduced=!coasterReduced;
 }
 #if UNITY_STANDALONE && DEVELOPMENT_BUILD && !UNITY_EDITOR
 IEnumerator ParkNativeQA(){
  try{
   ParkProximity();if(!parkNear){CreateParkCoaster();parkNear=true;}
   hero.position=At(coasterBoard.x,coasterBoard.z);ParkProximity();
   if(!ParkCanBoard||!ParkWalkable(coasterBoard.x,coasterBoard.z)||!Free(47.65f,ParkGateZ)||!Free(48.4f,ParkGateZ))throw new System.Exception("Park access");
   Debug.Log("PARK_ROUTE_PASS length="+coasterTrack.Length+" lift="+coasterTrack.LiftEnd);
   var motion=new HarborCoasterMotion(coasterTrack);float max=0;int count=0;
   while(!motion.Complete&&count++<120*160){motion.Advance(1f/120);max=Max(max,motion.Speed);}
   if(!motion.Complete||max<12||motion.Age<25||motion.Age>130)throw new System.Exception("Coaster dynamics");
   Debug.Log("PARK_MOTION_PASS seconds="+motion.Age+" maxKmH="+max*3.6f);
   if(!BoardCoaster())throw new System.Exception("Board failed");
   coasterMotion.Advance(.15f);SetCoasterCars(coasterTrack.LiftEnd,9);CoasterSeat(0);
   var before=cam.transform.rotation;coasterYaw=65;CoasterSeat(0);
   if(Quaternion.Angle(before,cam.transform.rotation)<50)throw new System.Exception("Look");
   ToggleCoasterView();if(coasterFirst)throw new System.Exception("View toggle");
   LeaveCoaster();if(CoasterRiding||V.Distance(hero.position,At(coasterBoard.x,coasterBoard.z))>.08f)throw new System.Exception("Exit");
   Debug.Log("PARK_NATIVE_QA_PASS");
  }catch(System.Exception ex){Debug.LogError(ex);Application.Quit(1);yield break;}
  yield return null;Application.Quit(0);
 }
 #endif
}