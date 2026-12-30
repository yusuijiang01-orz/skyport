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
 static float ParkHeight(float x,float z)=>CapitalOrigin.y+ParkHill(x,z);
 static bool ParkWalkable(float x,float z){
  if(!ParkSurface(x,z))return false;
  if(x<ParkWest+.28f&&Abs(z-ParkGateZ)>2.15f)return false;
  if(x>ParkEast-.30f||z<ParkSouth+.30f||z>ParkNorth-.30f)return false;
  // Track station is separate from the pedestrian platform; the rail support
  // feet and the other attraction footprints are kept outside walk lanes.
  if(x>55.0f&&x<57.7f&&z< -8.0f)return false;
  for(int i=0;i<parkFeet.Count;i++)if((new V(x,0,z)-parkFeet[i]).sqrMagnitude<.45f*.45f)return false;
  return !OtherParkObstacle(x,z);
 }
 bool InPark=>hero&&!InQuarry&&!CapitalExploring&&!FerryAloft&&ParkSurface(hero.position.x,hero.position.z);
 readonly V coasterBoard=new V(53.7f,0,-21.5f);
 Transform parkRoot,coasterRoot;
 Material parkPaint,parkMetal,parkWood,parkSnow,parkPaving,parkHouseMat,parkFoliage,parkEmissive;
 Material ParkFinish(float metal,float smooth,float grain,float fill){var m=new Material(Resources.Load<Shader>("ParkFinish"));m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Grain",grain);m.SetFloat("_Fill",fill);return m;}
 Transform[] coasterCars,coasterRestraints;
 static readonly System.Collections.Generic.List<V> parkFeet=new();
 float parkLastRumble;
 HarborCoasterPath coasterTrack;
 HarborCoasterMotion coasterMotion;
 bool CoasterRiding=>coasterMotion!=null;
 bool coasterFirst=true,coasterReduced,coasterStarted,parkNear;
 float coasterWait,coasterYaw,coasterPitch,coasterSavedYaw,coasterSavedPitch,coasterSavedFov;
 Quaternion coasterSavedRotation;
 Renderer[] coasterHideRenderers;
 bool[] coasterHideStates;
 bool[] carouselRenderOff;
 int coasterFinger=-1;
 AudioSource coasterWind,coasterClick;
 AudioClip coasterWindClip,coasterClackClip;
 int lastCoasterJoint;
 Rect ParkBoardButton=>new Rect(W/2-168,Ht-210,336,68);
 bool ParkCanBoard=>InPark&&!ParkRiding&&page==0&&!inspect&&Ready&&lift<.02f&&!FishingActive&&!bucketMenu&&!PrologueActive&&hp>0&&Flat(hero.position-coasterBoard).sqrMagnitude<2.35f*2.35f;
 bool ParkHit(Vector2 p)=>ParkCanBoard&&ParkBoardButton.Contains(p)||OtherParkHit(p);
 void BuildPark(){
  parkRoot=Node("Starwish amusement harbor",transform,V.zero);parkPaint=ParkFinish(.12f,.68f,.025f,.38f);parkMetal=ParkFinish(.62f,.72f,.04f,.34f);parkWood=ParkFinish(.025f,.33f,.08f,.43f);parkSnow=ParkFinish(0,.30f,.055f,.28f);
  parkPaving=ParkFinish(.015f,.27f,.045f,.28f);parkPaving.mainTexture=Resources.Load<Texture2D>("stone_floor");parkPaving.SetFloat("_WorldScale",.35f);
  parkHouseMat=ParkFinish(.005f,.21f,.045f,.34f);parkHouseMat.mainTexture=Resources.Load<Texture2D>("wooden_planks");parkHouseMat.SetFloat("_WorldScale",.55f);parkHouseMat.SetFloat("_House",1);
  parkFoliage=ParkFinish(0,.12f,.07f,.27f);parkEmissive=ParkFinish(.02f,.38f,.02f,1.35f);
  CreateParkCoaster();CreateOtherAttractions();parkNear=true;parkRoot.gameObject.SetActive(false);
 }
 // Delay visual generation until nearby. The deck and bridge use the same
 // coordinate system, and movement never loads another scene.
 void ParkProximity(){
  if(!hero||parkRoot==null)return;
  var p=hero.position;
  bool close=!InQuarry&&!CapitalExploring&&(p.x-54)*(p.x-54)+(p.z+12)*(p.z+12)<62*62;
  if(close&&!parkNear){CreateParkCoaster();CreateOtherAttractions();parkNear=true;}
  if(parkRoot.gameObject.activeSelf!=close)parkRoot.gameObject.SetActive(close);
 }
 void CreateParkCoaster(){
  parkFeet.Clear();float h=CapitalOrigin.y;
  Color stone=Hex(0xcdbda8),wood=Hex(0x8e664c),dark=Hex(0x243b45),golden=Hex(0xe4ad59),
   creamStone=Hex(0xdfc9a5),red=Hex(0xb93837),green=Hex(0x278c84),steel=Hex(0xc0ced3);
  var deck=new Form();
  // Stone seawall, wooden boardwalk access and alternating stone pavers.
  deck.Block(new V((ParkWest+ParkEast)*.5f,h-1.4f,(ParkSouth+ParkNorth)*.5f),new V(ParkEast-ParkWest,2.8f,ParkNorth-ParkSouth),stone);
  deck.Block(new V(48,h-.12f,ParkGateZ),new V(1.5f,.24f,4.5f),wood);
  for(int z=-27;z<42;z++)for(int x=49;x<85;x++){
   bool lane=x<53||x>80||Abs(z+20)<2||Abs(z-15)<2;
   deck.Block(new V(x+.5f,h+.014f,z+.5f),new V(.985f,.035f,.985f),lane?creamStone*(.93f+.04f*((x+z+81)%4)):Hex(0xd1c0a6)*(.9f+.04f*((x*3+z+81)%4)));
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
  deck.Finish("Amusement pier masonry and paving",parkRoot,parkPaving);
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
  architecture.Finish("Starwish gate and roller coaster station",parkRoot,parkWood);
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
  int supportsCount=CeilToInt(coasterTrack.Length/7.6f);
  for(int i=0;i<supportsCount;i++){
   float d=coasterTrack.Length*i/supportsCount;
   V p=coasterTrack.Point(d);if(p.y<h+2.6f)continue;
   V side=coasterTrack.Frame(d)*V.right;
   V a=p+side*.76f-V.up*.18f,b=p-side*.76f-V.up*.18f;
   V feetA=new V(a.x,h+.15f,a.z)+Flat(side).normalized*.48f;
   V feetB=new V(b.x,h+.15f,b.z)-Flat(side).normalized*.48f;
   supports.PropPipe(feetA,a,.16f,.10f,dark,10);supports.PropPipe(feetB,b,.16f,.10f,dark,10);
   supports.Beam(a,b,.17f,golden);
   parkFeet.Add(Flat(feetA));parkFeet.Add(Flat(feetB));
   supports.Block(feetA-V.up*.10f,new V(.65f,.28f,.65f),stone);
   supports.Block(feetB-V.up*.10f,new V(.65f,.28f,.65f),stone);
   if(p.y>h+5)for(float y=h+3;y<p.y-1.1f;y+=3.6f){
    float k=(y-h)/(p.y-h);V ca=V.Lerp(feetA,a,k),cb=V.Lerp(feetB,b,Min(1,k+.11f));
    supports.Beam(ca,cb,.095f,dark);
   }
  }
  rails.Finish("Seamless paired steel rails",coasterRoot,parkMetal);
  ties.Finish("Cross ties and lift chain",coasterRoot,parkMetal);
  supports.Finish("Braced steel supports",coasterRoot,parkMetal);
  coasterCars=new Transform[3];coasterRestraints=new Transform[3];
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

   }

   coasterCars[i]=car.Finish("Windrunner coach "+(i+1),coasterRoot,parkPaint);
   var bar=new Form();foreach(float s in new[]{-.57f,.57f}){bar.PropPipe(new V(s,0,0),new V(s,.30f,.81f),.042f,.042f,golden,12);bar.RoundProp(new V(s,0,0),V.one*.095f,steel,16);}
   bar.PropPipe(new V(-.57f,.30f,.81f),new V(.57f,.30f,.81f),.055f,.055f,golden,16);
   coasterRestraints[i]=bar.Finish("Hinged safety restraint",coasterCars[i],parkPaint);
   coasterRestraints[i].localPosition=new V(0,.67f,-.38f);
   coasterRestraints[i].localRotation=Quaternion.Euler(-67,0,0);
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
  if(!ParkRiding)return;
  coasterFirst=!coasterFirst;CoasterVisibility();
 }
 void CoasterVisibility(){
  if(coasterHideRenderers==null)return;
  // Leave the skinned renderers bound when the carousel camera passes inside the
  // rider. Restore each previous override even when dismounting in first person.
  if(otherRide==ParkRide.Carousel&&carouselRenderOff==null){
   carouselRenderOff=new bool[coasterHideRenderers.Length];
   for(int i=0;i<carouselRenderOff.Length;i++)carouselRenderOff[i]=coasterHideRenderers[i].forceRenderingOff;
  }
  if(carouselRenderOff!=null){
   for(int i=0;i<carouselRenderOff.Length;i++)if(coasterHideRenderers[i])
    coasterHideRenderers[i].forceRenderingOff=carouselRenderOff[i]||coasterFirst;
   if(otherRide!=ParkRide.Carousel)carouselRenderOff=null;
   return;
  }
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
  ParkSeat(coasterCars[0],0,coasterMotion.Speed,coasterMotion.Distance);
 }
 void ParkSeat(Transform car,float seatY,float v,float travel){
  V Seat(V p)=>car.TransformPoint(p+V.up*seatY);
  bool carousel=otherRide==ParkRide.Carousel;
  hero.SetPositionAndRotation(Seat(new V(0,.04f,0)),car.rotation);
  // BoardOther seeds the manual graph at age zero. The carousel has a fixed
  // seat pose, so a camera change must not resample standing idle over the IK.
  if(!carousel||otherAge==0)Sample(0,1);
  if(galeHip){
   galeHip.position=Seat(new V(0,.76f,-.18f));
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,Seat(new V(-.21f,.38f,.46f)),car.forward);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,Seat(new V(.21f,.38f,.46f)),car.forward);
   // Hand bones sit at the wrist, just behind and above the palm on the grip.
   V wrist=carousel?CarouselGrip(1)+new V(-.005f,.020f,-.047f):new V(.31f,1.03f,.43f);
   SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,Seat(new V(-wrist.x,wrist.y,wrist.z)),-car.up);
   SolveGaleLimb(galeUpper,galeFore,galeHand,Seat(wrist),-car.up);
  }
  var look=car.rotation*Quaternion.Euler(coasterPitch,coasterYaw,0);

  float j=coasterReduced?0:Min(.028f,.003f+v*.0009f);
  V tremor=car.up*j*Sin(travel*2*PI/.90f)+car.right*j*.38f*Sin(travel*4.3f);
  var eye=Seat(carousel?new V(0,1.46f,-.055f):new V(0,1.34f,.02f));
  if(coasterFirst){cam.transform.SetPositionAndRotation(eye+tremor,look);}
  else if(carousel){
   // Orbit the space between the rider and the prow. Local -X is outside the ride.
   V focus=Seat(new V(0,1.0f,.35f));
   cam.transform.position=focus+look*new V(-2.16f,.97f,2.45f)+tremor;
   cam.transform.LookAt(focus);
  }else{V pos=eye-look*V.forward*3.4f+car.up*1.10f;cam.transform.SetPositionAndRotation(pos+tremor,look);cam.transform.LookAt(eye+car.forward*.18f);}
 }
 void CoasterInput(){
  if(Input.GetKeyDown(KeyCode.V))ToggleCoasterView();
  if(Input.GetKeyDown(KeyCode.Escape)){LeaveParkRide();return;}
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
  coasterWait-=dt;foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.Euler(-67*Clamp01(coasterWait/1.5f),0,0);
  if(coasterWait<=0){coasterStarted=true;coasterMotion.Advance(dt);}
  SetCoasterCars(coasterMotion.Distance,coasterMotion.Speed);
  CoasterSeat(dt);
  float speed=coasterMotion.Speed;
  coasterWind.volume=coasterReduced?.03f:Clamp01(speed/25)*.17f;
  coasterWind.pitch=.72f+speed*.032f;
  int joint=FloorToInt(coasterMotion.Distance/(coasterMotion.Distance<coasterTrack.LiftEnd?.62f:1.8f));
  if(joint!=lastCoasterJoint&&speed>1.5f){lastCoasterJoint=joint;coasterClick.pitch=.76f+speed*.017f;coasterClick.PlayOneShot(coasterClackClip,.13f);}
  if(!coasterReduced&&speed>12&&Time.unscaledTime-parkLastRumble>1.4f&&Abs(coasterMotion.Acceleration)>3.5f){parkLastRumble=Time.unscaledTime;FishBuzz(2);}
  if(coasterMotion.Complete)LeaveCoaster();
 }
 void LeaveCoaster(){
  if(!CoasterRiding)return;
  coasterMotion=null;coasterWind.Stop();coasterClick.Stop();foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.Euler(-67,0,0);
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
  if(ParkCanBoard&&PortAction(ParkBoardButton,Handheld?"乘坐过山车":"F  乘坐过山车"))BoardCoaster();else OtherParkHud();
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
 void ParkEvidence(string name){
  string folder=System.Environment.GetEnvironmentVariable("SKYPORT_PARK_QA_OUT");if(string.IsNullOrEmpty(folder))return;
  System.IO.Directory.CreateDirectory(folder);
  var old=cam.targetTexture;var prev=RenderTexture.active;
  var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
  try{cam.targetTexture=target;cam.Render();RenderTexture.active=target;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),tex.EncodeToPNG());Destroy(tex);
  }finally{cam.targetTexture=old;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(target);}
 }
 void CheckCarouselPose(Transform seat,string stage){
  if(!galeHip||!galeFootL||!galeFootR||!galeHand||!galeLeftHand)throw new System.Exception("carousel rider bones missing");
  V Local(Transform bone)=>seat.InverseTransformPoint(bone.position);
  V hip=Local(galeHip),left=Local(galeFootL),right=Local(galeFootR);
  V handL=Local(galeLeftHand),handR=Local(galeHand);
  float reach=Min(handL.z,handR.z);
  string hands=$"handL={handL.ToString("F3")} handR={handR.ToString("F3")}";
  if(V.Distance(hip,new V(0,.76f,-.18f))>.025f||Min(left.z,right.z)<.15f||reach<.12f)
   throw new System.Exception($"carousel pose {stage} hip={hip} feet={left},{right} reach={reach} {hands}");
  for(int i=0;i<coasterHideRenderers.Length;i++){
   var r=coasterHideRenderers[i];
   if(r&&(r.forceRenderingOff!=(carouselRenderOff[i]||coasterFirst)||r.enabled!=coasterHideStates[i]))
    throw new System.Exception("carousel visibility "+stage+" "+r.name);
  }
  Debug.Log($"PARK_CAROUSEL_POSE_PASS {stage} frame={Time.frameCount} hip={hip} feet={left},{right} reach={reach} {hands}");
 }
 IEnumerator ParkNativeChecks(){
   ParkProximity();if(!parkNear){CreateParkCoaster();parkNear=true;}
   hero.position=At(coasterBoard.x,coasterBoard.z);ParkProximity();
   if(!ParkCanBoard||!ParkWalkable(coasterBoard.x,coasterBoard.z)||!Free(47.65f,ParkGateZ)||!Free(48.4f,ParkGateZ))throw new System.Exception("Park access");
   const float gridStep=.25f;
   int nx=149,nz=279;var seen=new bool[nx*nz];var queue=new System.Collections.Generic.Queue<int>();
   int Cell(V v)=>Clamp(RoundToInt((v.x-ParkWest)/gridStep),0,nx-1)+Clamp(RoundToInt((v.z-ParkSouth)/gridStep),0,nz-1)*nx;
   int origin=Cell(new V(48.35f,0,ParkGateZ));seen[origin]=true;queue.Enqueue(origin);
   while(queue.Count>0){int n=queue.Dequeue();int cx=n%nx,cz=n/nx;
    foreach(var d in new[]{new Vector2Int(-1,0),new Vector2Int(1,0),new Vector2Int(0,-1),new Vector2Int(0,1)}){
     int x=cx+d.x,z=cz+d.y;if(x<0||x>=nx||z<0||z>=nz)continue;int k=x+z*nx;
     if(seen[k]||!Free(ParkWest+x*gridStep,ParkSouth+z*gridStep))continue;
     seen[k]=true;queue.Enqueue(k);
    }
   }
   foreach(V p in new[]{coasterBoard,carouselBoard,dropBoard,wheelBoard,new V(78,0,-1)})if(!seen[Cell(p)])throw new System.Exception("unreachable park venue "+p);
   int tris=0,verts=0;var meshes=parkRoot.GetComponentsInChildren<MeshFilter>(true);foreach(var m in meshes){verts+=m.sharedMesh.vertexCount;tris+=(int)m.sharedMesh.GetIndexCount(0)/3;}
   Debug.Log("PARK_ASSET_BUDGET meshes="+meshes.Length+" triangles="+tris+" vertices="+verts);
   Debug.Log("PARK_WALKABLE_PASS "+System.Array.FindAll(seen,b=>b).Length+" connected cells");
   Debug.Log("PARK_ROUTE_PASS length="+coasterTrack.Length+" lift="+coasterTrack.LiftEnd);
   var motion=new HarborCoasterMotion(coasterTrack);float max=0;int count=0;
   while(!motion.Complete&&count++<120*160){motion.Advance(1f/120);max=Max(max,motion.Speed);}
   if(!motion.Complete||max<12||motion.Age<25||motion.Age>130)throw new System.Exception("Coaster dynamics");
   Debug.Log("PARK_MOTION_PASS seconds="+motion.Age+" maxKmH="+max*3.6f);
   TownTime();
   cam.fieldOfView=55;cam.transform.position=new V(23,CapitalOrigin.y+40,-62);cam.transform.LookAt(new V(65,CapitalOrigin.y+21,7));ParkEvidence("01-park-overview");cam.fieldOfView=48;
   if(!BoardCoaster())throw new System.Exception("Board failed");
   coasterMotion.Advance(.15f);SetCoasterCars(coasterTrack.LiftEnd+10,9);CoasterSeat(0);
   foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.identity;ParkEvidence("02-coaster-first-person");
   var before=cam.transform.rotation;coasterYaw=65;CoasterSeat(0);
   if(Quaternion.Angle(before,cam.transform.rotation)<50)throw new System.Exception("Look");
   ToggleCoasterView();if(coasterFirst)throw new System.Exception("View toggle");
   LeaveCoaster();if(CoasterRiding||V.Distance(hero.position,At(coasterBoard.x,coasterBoard.z))>.08f)throw new System.Exception("Exit");
   int tangentChecks=0;float tangentMin=1;
   foreach(float phase in new[]{0f,.031f,.125f,.37f,.72f,.999f,1f,2.84f,3f}){
    PositionCarousel(phase);V[] start=new V[8],forward=new V[8];
    for(int i=0;i<8;i++){start[i]=carouselSeats[i].position;forward[i]=Flat(carouselSeats[i].forward).normalized;}
    PositionCarousel(phase+.0005f);
    for(int i=0;i<8;i++){V direction=Flat(carouselSeats[i].position-start[i]).normalized;float dot=V.Dot(direction,forward[i]);
     tangentMin=Min(tangentMin,dot);if(dot<.999f)throw new System.Exception("Seat direction is not the forward tangent");tangentChecks++;}
   }
   PositionCarousel(0);Debug.Log("PARK_CAROUSEL_TANGENT_PASS checks="+tangentChecks+" minimumDot="+tangentMin);
   // Actual exterior and face-level evidence; the ride test below still checks mounted POV.
   cam.fieldOfView=46;cam.transform.position=new V(58.2f,CapitalOrigin.y+3.7f,12.4f);cam.transform.LookAt(carouselCenter+V.up*(CapitalOrigin.y+3.0f));ParkEvidence("05-carousel-exterior");
   carouselChoice=0;
   Transform chariot=carouselSeats[carouselChoice];
   cam.fieldOfView=48;
   // Give each change of pose and visibility its own skinning frame. Camera.Render
   // calls made in the same frame can otherwise reuse the stationary hero mesh.
   yield return null;
   foreach(var id in new[]{ParkRide.Carousel,ParkRide.Drop,ParkRide.Wheel}){
    V p=OtherBoard(id);hero.position=At(p.x,p.z);
    if(!Free(p.x,p.z)||OtherNear!=id)throw new System.Exception("ride station "+id);
    BoardOther(id);if(otherRide!=id)throw new System.Exception("boarding "+id);
    otherAge=id==ParkRide.Drop?14:otherDuration*.5f;OtherPose(0);
    if(id==ParkRide.Drop&&Abs(dropHeight-30)>.001f)throw new System.Exception("drop height");
    if(id==ParkRide.Wheel&&(Abs(wheelCabins[0].up.y-1)>.01f||wheelCabins[0].position.y<CapitalOrigin.y+50))throw new System.Exception("wheel upright top");
    if(id==ParkRide.Carousel){
     yield return null;
     CheckCarouselPose(chariot,"third");
     if(carouselSeats.Length!=8||V.Dot(hero.forward,carouselSeats[carouselChoice].forward)<.9999f)throw new System.Exception("mounted passenger tangent");
     Debug.Log("PARK_CAROUSEL_RIDER_TANGENT_PASS");
    }
    ParkEvidence("03-"+id);
    if(id==ParkRide.Carousel){
     ToggleCoasterView();OtherPose(0);
     yield return null;
     if(!coasterFirst||V.Dot(cam.transform.forward,chariot.forward)<.999f)throw new System.Exception("carousel first-person view");
     CheckCarouselPose(chariot,"first");
     ParkEvidence("08-carousel-first-person");
     ToggleCoasterView();OtherPose(0);
     yield return null;
     if(coasterFirst)throw new System.Exception("carousel third-person restore");
     CheckCarouselPose(chariot,"restored");
     ParkEvidence("09-carousel-third-person-restored");
    }
    LeaveOtherRide();if(ParkRiding||V.Distance(hero.position,At(p.x,p.z))>.08f)throw new System.Exception("dismount "+id);
    if(id==ParkRide.Carousel){
     // Dismount resets the deck to phase zero. Shoot the empty car only after all rider views.
     yield return null;
     cam.fieldOfView=34;cam.transform.position=chariot.TransformPoint(new V(-.66f,1.03f,3.52f));
     cam.transform.LookAt(chariot.TransformPoint(new V(0,.79f,1.06f)));ParkEvidence("06-carousel-chariot-detail");
     cam.fieldOfView=32;cam.transform.position=chariot.TransformPoint(new V(-2.40f,1.61f,2.75f));
     cam.transform.LookAt(chariot.TransformPoint(new V(0,.77f,.43f)));ParkEvidence("07-carousel-three-quarter");
     cam.fieldOfView=48;
    }
    Debug.Log("PARK_RIDE_PASS "+id);
   }
   // Move through the actual door using the standard movement controller.
   hero.position=At(74.6f,-1);hero.rotation=Quaternion.LookRotation(V.right);
   for(int i=0;i<35;i++)TravelBy(V.right*.10f);
   if(!InParkHouse||hero.position.x<77.75f)throw new System.Exception("Cottage door passage");
   if(Free(75.86f,-2.5f))throw new System.Exception("Cottage wall collision");
   ParkDecorTick(0);cam.transform.position=new V(77.15f,CapitalOrigin.y+HousePlateau+1.85f,-.62f);cam.transform.LookAt(new V(81.1f,CapitalOrigin.y+HousePlateau+1.15f,.3f));
   ParkEvidence("04-cottage-interior");
   for(int i=0;i<35;i++)TravelBy(V.left*.10f);
   if(InParkHouse)throw new System.Exception("Cottage exit");
   Debug.Log("PARK_COTTAGE_PASS");
   Debug.Log("PARK_NATIVE_QA_PASS");
 }
 IEnumerator ParkNativeQA(){
  var checks=ParkNativeChecks();
  while(true){
   try{if(!checks.MoveNext())break;}
   catch(System.Exception ex){Debug.LogError(ex);Application.Quit(1);yield break;}
   yield return checks.Current;
  }
  string frames=System.Environment.GetEnvironmentVariable("SKYPORT_PARK_RIDE_CAPTURE");
  if(!string.IsNullOrEmpty(frames))yield return StartCoroutine(ParkRideCapture(frames));
  yield return null;Application.Quit(0);
 }
 IEnumerator ParkRideCapture(string folder){
  System.IO.Directory.CreateDirectory(folder);
  hero.position=At(coasterBoard.x,coasterBoard.z);if(!BoardCoaster()){Debug.LogError("Capture ride boarding failed");Application.Quit(1);yield break;}
  const int fps=30,w=960,h=540;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
  var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);var old=cam.targetTexture;var oldActive=RenderTexture.active;
  int frame=0;float ride=0;cam.targetTexture=rt;
  while(CoasterRiding&&frame<fps*100){
   float t=frame/(float)fps;coasterWait=Max(0,1.5f-t);
   foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.Euler(-67*Clamp01(coasterWait/1.5f),0,0);
   if(t>=1.5f){coasterMotion.Advance(1f/fps);ride=coasterMotion.Age;}
   SetCoasterCars(coasterMotion.Distance,coasterMotion.Speed);
   coasterYaw=38*Sin(PI*Clamp01((ride-10)/8))-42*Sin(PI*Clamp01((ride-32)/6));
   coasterPitch=-10*Sin(PI*Clamp01((ride-19)/6));
   CoasterSeat(1f/fps);cam.Render();RenderTexture.active=rt;
   pixels.ReadPixels(new Rect(0,0,w,h),0,0);pixels.Apply();
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"ride-"+frame.ToString("D05")+".jpg"),pixels.EncodeToJPG(88));frame++;
   if(coasterMotion.Complete)break;
   yield return null;
  }
  bool pass=CoasterRiding&&coasterMotion.Complete;
  cam.targetTexture=old;RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);Destroy(pixels);
  LeaveCoaster();Debug.Log("PARK_CAPTURE "+pass+" frames="+frame+" fps="+fps+" rideSeconds="+ride);
  if(!pass)Application.Quit(1);
 }
 #endif
}
