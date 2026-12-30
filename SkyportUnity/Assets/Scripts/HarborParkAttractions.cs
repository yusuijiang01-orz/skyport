using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 enum ParkRide { None,Carousel,Drop,Wheel }
 ParkRide otherRide;
 bool ParkRiding=>CoasterRiding||otherRide!=ParkRide.None;
 float otherAge,otherDuration,rideSpeedNow,dropHeight;
 int carouselChoice;
 Transform carouselDeck,dropCab,dropSeat,wheelRotor;
 Transform[] carouselSeats,wheelCabins;
 readonly string[] carouselNames={"大笑","独角兽","爱心","墨镜","小猫","青蛙","熊猫","火箭"};
 static readonly V carouselCenter=new(64.5f,0,23.5f),dropCenter=new(72.8f,0,15.5f),wheelCenter=new(38,0,21);
 static readonly V carouselBoard=new(64.5f,0,17.9f),dropBoard=new(72.8f,0,19.2f),wheelBoard=wheelCenter+V.right*3.86f,houseCenter=new(79,0,-1);
 const float WheelRadius=81,WheelAxle=85.5f,CarouselRadius=3.85f,HousePlateau=1.65f;
 static readonly Color steelRide=Hex(0xa5c5cc);
 Transform christmasTrain,christmasTreeGlow,parkInterior;
 bool christmasLit=true,trainPlaying;
 float toyTrainAngle;
 static float ParkHill(float x,float z)=>HousePlateau*(1-SmoothStep(0,1,InverseLerp(4.1f,6f,V.Distance(new V(x,0,z),houseCenter))));
 static bool HouseInside(V p)=>Abs(p.x-houseCenter.x)<2.96f&&Abs(p.z-houseCenter.z)<2.57f;
 bool InParkHouse=>parkNear&&InPark&&!ParkRiding&&HouseInside(hero.position);
 static bool OtherParkObstacle(float x,float z){
  V p=new(x,0,z);
  bool Circle(V center,float r)=>(p-center).sqrMagnitude<r*r;
  if(Circle(carouselCenter,4.85f)||Circle(dropCenter,2.75f))return true;
  V pier=p-wheelCenter;
  if(Abs(pier.x)<2.12f&&Abs(pier.z)<2.08f||Abs(pier.x-2.6f)<.8f&&Abs(pier.z)<1.75f)return true;
  if(Abs(Abs(pier.x)-3.67f)<1.1f&&Abs(Abs(pier.z)-4.48f)<1.14f)return true;
  V v=p-houseCenter;
  if(Abs(v.z)<2.86f&&Abs(v.x-3.14f)<.25f)return true;
  if(Abs(v.z)<2.86f&&Abs(v.x+3.14f)<.25f&&Abs(v.z)>.82f)return true;
  if(Abs(v.x)<3.25f&&(Abs(v.z-2.74f)<.26f||Abs(v.z+2.74f)<.26f))return true;
  if(HouseInside(p)){
   if(v.x>1.82f&&v.z> -1.82f&&v.z<.49f||Circle(houseCenter+new V(2.03f,0,1.43f),.86f))return true;
   if(v.x>-.98f&&v.x<1.23f&&v.z< -1.50f)return true;
   if(v.z>1.57f&&v.x<-.65f)return true;
  }
  return false;
 }
 void CreateOtherAttractions(){CreateCarousel();CreateDropTower();CreateWheel();CreateChristmasHouse();CreateParkGarden();}
 V OtherBoard(ParkRide id)=>id==ParkRide.Carousel?carouselBoard:id==ParkRide.Drop?dropBoard:wheelBoard;
 string OtherName(ParkRide id)=>id==ParkRide.Carousel?"表情旋转木马":id==ParkRide.Drop?"484 米跳楼机":"观景摩天轮";
 ParkRide OtherNear{
  get{
   if(!parkNear||!InPark||ParkRiding||page!=0||inspect||!Ready||lift>.02f||FishingActive||bucketMenu||hp<=0)return ParkRide.None;
   foreach(var id in new[]{ParkRide.Carousel,ParkRide.Drop,ParkRide.Wheel})
    if(Flat(hero.position-OtherBoard(id)).sqrMagnitude<2.35f*2.35f)return id;
   return ParkRide.None;
  }
 }
 void BoardOther(ParkRide id){
  if(id!=OtherNear)return;
  otherAge=rideSpeedNow=0;otherDuration=id==ParkRide.Carousel?34:id==ParkRide.Drop?TowerDuration:WheelDuration;var p=OtherBoard(id);
  Halt();lift=0;drag=touchHeld=false;stick=Vector2.zero;moveFinger=attackFinger=lookFinger=hotbarFinger=-1;
  jumpRequest=rollRequest=attackRequest=0;ResetCameraPinch();Play(Act.Idle,0);
  coasterSavedYaw=orbit;coasterSavedPitch=cameraPitch;coasterSavedFov=cam.fieldOfView;coasterSavedRotation=hero.rotation;
  hero.position=At(p.x,p.z);Persist();
  if(id==ParkRide.Drop){towerBelow=false;towerGaze=0;savedTowerFar=cam.farClipPlane;cam.farClipPlane=Max(850,savedTowerFar);}
  wheelPaused=wheelZoom=false;
  otherRide=id;coasterFirst=id!=ParkRide.Carousel;coasterYaw=coasterPitch=0;coasterFinger=-1;
  coasterHideRenderers=hero.GetComponentsInChildren<Renderer>(true);coasterHideStates=new bool[coasterHideRenderers.Length];
  for(int i=0;i<coasterHideRenderers.Length;i++)coasterHideStates[i]=coasterHideRenderers[i].enabled;
  CoasterVisibility();PrepareCoasterSound();coasterWind.Play();cam.fieldOfView=65;OtherPose(0);
 }
 const float TowerHeight=484,TowerClimb=24,TowerWait=2.65f,TowerFree=8.3f,TowerG=9.81f;
 const float TowerRelease=TowerClimb+TowerWait,TowerEntry=TowerRelease+TowerFree;
 const float TowerBrakeHeight=TowerHeight-.5f*TowerG*TowerFree*TowerFree;
 const float TowerBrakeTime=2*TowerBrakeHeight/(TowerG*TowerFree);
 const float TowerStop=TowerEntry+TowerBrakeTime,TowerDuration=TowerStop+2.5f;
 Transform[] towerBars;
 Transform towerBeacon;
 float savedTowerFar,towerGaze;
 bool towerBelow;
 void ToggleTowerGaze(){
  if(otherRide!=ParkRide.Drop)return;
  towerBelow=!towerBelow;
  coasterPitch=0;
 }
 string DropStage=>otherAge<1.35f?"压杆锁定":otherAge<TowerClimb?"上升":otherAge<TowerRelease?"悬停":otherAge<TowerEntry?"自由落体":otherAge<TowerStop?"磁力制动":"缓冲";
 static float TowerLevel(float t){
  // A two-second ease at each end of the constant-speed lift.
  const float ramp=2,start=1.35f,duration=TowerClimb-start;
  if(t<TowerClimb){
   float x=Max(0,t-start),remain=duration-x;
   float d=x<ramp?x*x/(2*ramp):remain<ramp?duration-ramp-remain*remain/(2*ramp):x-ramp*.5f;
   return TowerHeight*d/(duration-ramp);
  }
  if(t<TowerRelease)return TowerHeight;
  if(t<TowerEntry){float f=t-TowerRelease;return TowerHeight-.5f*TowerG*f*f;}
  if(t<TowerStop){
   // Integral of a raised cosine, matching the entry velocity and stopping at the deck.
   float u=(t-TowerEntry)/TowerBrakeTime;
   return Max(0,TowerBrakeHeight*(1-u-Sin(PI*u)/PI));
  }
  float elapsed=t-TowerStop;
  return 2.7f*Exp(-2.4f*elapsed)*Pow(Sin(PI*Clamp01(elapsed/1.55f)),2);
 }
 void LockTowerBars(float amount){
  foreach(var b in towerBars)b.localRotation=Quaternion.Euler(-72*(1-amount),0,0);
 }
 void TowerCamera(Transform seat,V eye,V tremor){
  float height=SmoothStep(0,1,dropHeight/TowerHeight);
  float fall=SmoothStep(0,1,rideSpeedNow/82);
  float wind=coasterReduced?0:height*.009f;
  V buffeting=seat.right*(wind*Sin(11*otherAge))+seat.up*(wind*Sin(16*otherAge));
  cam.fieldOfView=65+(coasterReduced?0:fall*15);
  if(coasterFirst){
   float pitch=Clamp(coasterPitch+Lerp(height*51+fall*17,82,towerGaze),-65,85);
   cam.transform.SetPositionAndRotation(eye+seat.forward*(.19f+.41f*towerGaze)+tremor+buffeting,
    seat.rotation*Quaternion.Euler(pitch,coasterYaw,0));
  }else{
   float yaw=coasterYaw+29+67*Sin(otherAge*.21f);
   float elevation=Clamp(Lerp(14+height*29+fall*12,71,towerGaze)-coasterPitch,-24,74);
   V focus=dropCab.position+V.up*.83f;
   V lens=focus+Quaternion.Euler(-elevation,yaw,0)*V.forward*(6.5f+height*4+3*fall);
   lens.y=Max(lens.y,CapitalOrigin.y+1.4f);
   cam.transform.position=lens+buffeting;cam.transform.LookAt(focus);
  }
 }
 void TowerPose(float dt){
  towerGaze=Lerp(towerGaze,towerBelow?1:0,1-Exp(-dt*5.5f));
  float y=TowerLevel(otherAge);
  rideSpeedNow=dt>0?Abs(y-dropHeight)/dt:0;
  dropHeight=y;dropCab.localPosition=V.up*(.2f+y);
  LockTowerBars(SmoothStep(0,1,otherAge/1.15f));
  if(dt>0){
   bool lockBar=otherAge>=1.15f&&otherAge-dt<1.15f;
   bool launch=otherAge>=TowerRelease&&otherAge-dt<TowerRelease;
   bool brake=otherAge>=TowerEntry&&otherAge-dt<TowerEntry;
   if(otherAge>=TowerClimb&&otherAge<TowerRelease&&CeilToInt(TowerRelease-otherAge)!=CeilToInt(TowerRelease-otherAge+dt)){
    coasterClick.pitch=1.2f;coasterClick.PlayOneShot(coasterClackClip,.48f);
   }
   if(lockBar||launch||brake){
    rideMechanism.PlayOneShot(brake?airBrakeClip:latchClip,brake?.88f:.65f);
    if(!coasterReduced)FishBuzz(launch?2:1);
   }
  }
  ParkSeat(dropSeat,0,rideSpeedNow,y);
 }
 void OtherPose(float dt){
  float t=Clamp01(otherAge/otherDuration),ease=SmoothStep(0,1,t);
  if(otherRide==ParkRide.Carousel){
   float turns=3*(t-Sin(2*PI*t)/(2*PI));PositionCarousel(turns);
   rideSpeedNow=CarouselRadius*(6*PI/otherDuration)*(1-Cos(2*PI*t));
   ParkSeat(carouselSeats[carouselChoice],0,rideSpeedNow,turns*2*PI*CarouselRadius);
  }else if(otherRide==ParkRide.Wheel)WheelPose();
  else TowerPose(dt);
 }
 void OtherRideTick(float dt){
  CoasterInput();if(otherRide==ParkRide.None)return;
  if(!wheelPaused)otherAge=Min(otherDuration,otherAge+dt);
  OtherPose(dt);
  coasterWind.volume=coasterReduced?.02f:Clamp01(rideSpeedNow/25)*.14f;coasterWind.pitch=.75f+Min(20,rideSpeedNow)*.03f;
  if(otherRide==ParkRide.Drop){
   coasterWind.volume=(coasterReduced?.035f:.19f)*Clamp01(.34f*dropHeight/TowerHeight+rideSpeedNow/82);
   coasterWind.pitch=.68f+rideSpeedNow*.014f;
  }
  if(otherRide==ParkRide.Drop&&rideSpeedNow>45&&!coasterReduced&&Time.unscaledTime-parkLastRumble>1.4f){parkLastRumble=Time.unscaledTime;FishBuzz(2);}
  if(otherAge>=otherDuration)LeaveOtherRide();
 }
 void LeaveParkRide(){if(CoasterRiding)LeaveCoaster();else if(otherRide!=ParkRide.None)LeaveOtherRide();}
 void LeaveOtherRide(){
  ParkRide former=otherRide;if(former==ParkRide.None)return;otherRide=ParkRide.None;
  rideMechanism.Stop();coasterWind.Stop();coasterClick.Stop();coasterFirst=false;CoasterVisibility();coasterHideRenderers=null;coasterHideStates=null;
  if(former==ParkRide.Drop){cam.farClipPlane=savedTowerFar;LockTowerBars(0);}
  wheelPaused=wheelZoom=false;SetWheelDoors(1);
  PositionCarousel(0);PositionWheel(0);dropCab.localPosition=V.up*.2f;dropHeight=0;
  V p=OtherBoard(former);hero.SetPositionAndRotation(At(p.x,p.z),coasterSavedRotation);
  orbit=coasterSavedYaw;cameraPitch=coasterSavedPitch;cam.fieldOfView=coasterSavedFov;
  coasterFinger=-1;lift=0;velocity=V.zero;Play(Act.Idle,0);Sample(0,1);ResetCameraPinch();Follow();Persist();
 }
 void OtherRideHud(){
  if(otherRide==ParkRide.Wheel){WheelHud();return;}
  Box(new Rect(W/2-208,22,416,60),night,8);
  string phase=otherRide==ParkRide.Drop?DropStage+"  "+RoundToInt(dropHeight)+" m":RoundToInt(otherAge)+" / "+RoundToInt(otherDuration)+" s";
  Text(otherRide==ParkRide.Drop?phase+"    "+RoundToInt(rideSpeedNow*3.6f)+" km/h":OtherName(otherRide)+" · "+phase,W/2-208,51,22,cream,true,416);
  Box(new Rect(W/2-180,73,360,3),enamel,1);Box(new Rect(W/2-180,73,360*Clamp01(otherAge/otherDuration),3),brass,1);
  if(otherRide==ParkRide.Drop){
   if(PortAction(new Rect(W/2-121,Ht-86,242,65),(Handheld?"":"空格  ")+(towerBelow?"恢复视角":"向下俯瞰")))ToggleTowerGaze();
   if(otherAge>=TowerClimb&&otherAge<TowerRelease){
    int count=CeilToInt(TowerRelease-otherAge);
    Box(new Rect(W/2-49,96,98,73),night,18);
    Text(count.ToString(),W/2-49,131,42,brass,true,98);
   }
  }
  if(PortAction(new Rect(W-208,Ht-86,194,65),coasterFirst?"第三人称":"第一人称"))ToggleCoasterView();
  if(PortAction(new Rect(16,Ht-86,178,65),"返回站台"))LeaveOtherRide();
  if(ParkRiding&&PortAction(new Rect(W-208,14,194,64),coasterReduced?"轻震动":"减少震动"))coasterReduced=!coasterReduced;
 }
 Rect OtherSeatButton=>new Rect(W/2-168,Ht-288,336,65);
 bool ChristmasNear=>InParkHouse&&page==0&&!ParkRiding;
 bool OtherParkHit(Vector2 p)=>DoorInReach&&ParkBoardButton.Contains(p)||OtherNear!=ParkRide.None&&(ParkBoardButton.Contains(p)||OtherNear==ParkRide.Carousel&&OtherSeatButton.Contains(p))||ChristmasNear&&(ParkBoardButton.Contains(p)||ToyButton.Contains(p)||LightsButton.Contains(p));
 void OtherParkHud(){
  if(DoorInReach){if(PortAction(ParkBoardButton,(Handheld?"":"F  ")+"拧门把手"))TurnLatch();return;}
  var id=OtherNear;
  if(id==ParkRide.Carousel&&PortAction(OtherSeatButton,"座椅 · "+carouselNames[carouselChoice]+"  →"))carouselChoice=(carouselChoice+1)%carouselSeats.Length;
  if(id!=ParkRide.None&&PortAction(ParkBoardButton,(Handheld?"":"F  ")+"乘坐"+OtherName(id)))BoardOther(id);
  if(ChristmasNear)CottageHud();
 }
 void ParkDecorTick(float dt){
  if(wheelRotor&&parkRoot.gameObject.activeSelf)WheelLights();
  if(towerBeacon&&parkNear)towerBeacon.localScale=V.one*(1+.31f*Sin(time*5));
  if(!parkInterior)return;
  parkHouseLight.enabled=InParkHouse;
  bool close=hero&&!CapitalExploring&&!InQuarry&&Flat(hero.position-houseCenter).sqrMagnitude<16*16&&hero.position.y<CapitalOrigin.y+10;
  if(parkInterior.gameObject.activeSelf!=close)parkInterior.gameObject.SetActive(close);
  CottageTick(dt,close);
 }
 // Preserve the user's viewing direction at all distances, including against a wall.
 // The old piecewise furniture clamps changed both azimuth and arm length in one frame.
 bool roomLensActive;
 V roomEye;
 Quaternion roomLook;
 bool RoomLensNeeded(){
  if(!InPark||ParkRiding||!parkInterior)return false;
  V p=hero.position-houseCenter;
  // Start tracking before the handle is touched, so finishing the animation
  // never switches cameras. Keep the same lens until clear of the stairs.
  return InParkHouse||p.x>=-8.3f&&p.x<=-2.95f&&Abs(p.z)<3.15f;
 }
 void ParkHouseCamera(V p){
  V origin=parkInterior.position,local=p-origin;
  float dt=Min(.08f,Time.unscaledDeltaTime);
  V offset=View*CameraOrbitOffset(new V(.49f,.69f,-2.68f),true);
  V eye=local+V.up*1.09f+offset;
  eye.x=Clamp(eye.x,-2.81f,2.79f);
  eye.z=Clamp(eye.z,-2.32f,2.32f);
  // Feather the furniture limits over the width of each corner.
  float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
  float mantel=Ease(-2.22f,-1.76f,eye.z);
  eye.x=Min(eye.x,Lerp(2.79f,Lerp(1.77f,.95f,Ease(-.07f,.96f,eye.z)),mantel));
  eye.z=Min(eye.z,Lerp(2.32f,1.38f,Ease(-.09f,-.79f,eye.x)));
  float shortArm=1-Ease(.37f,1.91f,V.Dot(local-eye,View*V.forward));
  eye.y=Clamp(eye.y+.32f*shortArm,.57f,2.48f);
  Quaternion look=View*Quaternion.Euler(Atan2(offset.y,Max(.35f,Flat(offset).magnitude))*Rad2Deg,0,0);
  // Use the same doorway waypoint from either side. The blend is a function
  // of position, not a proximity switch, so reversing on the sill is continuous.
  if(local.x< -1.91f){
   float pass=Ease(-3.46f,-2.91f,local.x);
   float corridor=Ease(1.39f,.78f,Abs(local.z));
   V portal=new(-3.12f,1.91f,Clamp(local.z*.34f+.09f,-.25f,.31f));
   if(!InParkHouse){
    HarbourCamera(p);
    V outside=cam.transform.position-origin;
    float wall=Ease(-8.3f,-5.1f,local.x)*Ease(3.15f,2.38f,Abs(local.z));
    outside.x=Lerp(outside.x,Min(outside.x,-3.57f),wall);
    // Show the player's hand against the lever from over the right shoulder.
    float detail=turningLatch?SmoothStep(0,1,latchTime/.38f):0;
    float facing=Ease(.1f,.82f,(View*V.forward).x);
    float approach=Max(detail,doorOpen*facing*Ease(-4.52f,-3.64f,local.x))*corridor;
    V shoulder=local+View*new V(.72f,1.61f,-1.67f);
    shoulder.x=Min(shoulder.x,-3.57f);
    outside=V.Lerp(outside,shoulder,approach);
    float through=pass*doorOpen*corridor;
    eye=V.Lerp(outside,portal,through);
    Quaternion handleAim=Quaternion.LookRotation(new V(-3.06f,1.13f,.49f)-shoulder,V.up);
    look=Quaternion.Slerp(Quaternion.Slerp(cam.transform.rotation,handleAim,approach),look,through);
   }else{
    float inside=Ease(-2.94f,-1.91f,local.x);
    eye=V.Lerp(eye,portal,(1-inside)*doorOpen*corridor);
   }
  }
  if(!roomLensActive||(roomEye-eye).sqrMagnitude>121){roomEye=eye;roomLook=look;}
  roomLensActive=true;
  roomEye=V.Lerp(roomEye,eye,1-Exp(-16*dt));
  roomLook=Quaternion.Slerp(roomLook,look,1-Exp(-19*dt));
  cam.transform.SetPositionAndRotation(origin+roomEye,roomLook);
 }
}
