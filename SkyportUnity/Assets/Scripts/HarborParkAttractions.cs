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
 static readonly V carouselBoard=new(64.5f,0,17.9f),dropBoard=new(72.8f,0,19.2f),wheelBoard=wheelCenter+V.right*2.55f,houseCenter=new(79,0,-1);
 const float WheelRadius=24.5f,WheelAxle=27.1f,CarouselRadius=3.85f,HousePlateau=1.65f;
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
  foreach(float dx in new[]{-1.65f,1.65f})foreach(float dz in new[]{-3.05f,3.05f})if(Circle(wheelCenter+new V(dx,0,dz),.68f))return true;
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
  otherAge=rideSpeedNow=0;otherDuration=id==ParkRide.Carousel?34:id==ParkRide.Drop?TowerDuration:100;var p=OtherBoard(id);
  Halt();lift=0;drag=touchHeld=false;stick=Vector2.zero;moveFinger=attackFinger=lookFinger=hotbarFinger=-1;
  jumpRequest=rollRequest=attackRequest=0;ResetCameraPinch();Play(Act.Idle,0);
  coasterSavedYaw=orbit;coasterSavedPitch=cameraPitch;coasterSavedFov=cam.fieldOfView;coasterSavedRotation=hero.rotation;
  hero.position=At(p.x,p.z);Persist();
  if(id==ParkRide.Drop){savedTowerFar=cam.farClipPlane;cam.farClipPlane=Max(850,savedTowerFar);}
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
 float savedTowerFar;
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
   float pitch=Clamp(coasterPitch+height*32+fall*16,-65,83);
   cam.transform.SetPositionAndRotation(eye+seat.forward*.19f+tremor+buffeting,
    seat.rotation*Quaternion.Euler(pitch,coasterYaw,0));
  }else{
   float yaw=coasterYaw+29+67*Sin(otherAge*.21f);
   float elevation=Clamp(14+height*22+fall*15-coasterPitch,-24,72);
   V focus=dropCab.position+V.up*.83f;
   V lens=focus+Quaternion.Euler(-elevation,yaw,0)*V.forward*(6.5f+height*4+3*fall);
   lens.y=Max(lens.y,CapitalOrigin.y+1.4f);
   cam.transform.position=lens+buffeting;cam.transform.LookAt(focus);
  }
 }
 void TowerPose(float dt){
  float y=TowerLevel(otherAge);
  rideSpeedNow=dt>0?Abs(y-dropHeight)/dt:0;
  dropHeight=y;dropCab.localPosition=V.up*(.2f+y);
  LockTowerBars(SmoothStep(0,1,otherAge/1.15f));
  if(dt>0){
   bool lockBar=otherAge>=1.15f&&otherAge-dt<1.15f;
   bool launch=otherAge>=TowerRelease&&otherAge-dt<TowerRelease;
   bool brake=otherAge>=TowerEntry&&otherAge-dt<TowerEntry;
   if(lockBar||launch||brake){
    coasterClick.pitch=launch?1.4f:brake?.54f:.84f;
    coasterClick.PlayOneShot(coasterClackClip,.58f);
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
  }else if(otherRide==ParkRide.Wheel){
   PositionWheel(ease);rideSpeedNow=WheelRadius*2*PI*6*t*(1-t)/otherDuration;
   ParkSeat(wheelCabins[0],-1.67f,rideSpeedNow,ease*2*PI*WheelRadius);
  }else TowerPose(dt);
 }
 void OtherRideTick(float dt){
  CoasterInput();if(otherRide==ParkRide.None)return;otherAge=Min(otherDuration,otherAge+dt);OtherPose(dt);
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
  coasterWind.Stop();coasterClick.Stop();coasterFirst=false;CoasterVisibility();coasterHideRenderers=null;coasterHideStates=null;
  if(former==ParkRide.Drop){cam.farClipPlane=savedTowerFar;LockTowerBars(0);}
  PositionCarousel(0);PositionWheel(0);dropCab.localPosition=V.up*.2f;dropHeight=0;
  V p=OtherBoard(former);hero.SetPositionAndRotation(At(p.x,p.z),coasterSavedRotation);
  orbit=coasterSavedYaw;cameraPitch=coasterSavedPitch;cam.fieldOfView=coasterSavedFov;
  coasterFinger=-1;lift=0;velocity=V.zero;Play(Act.Idle,0);Sample(0,1);ResetCameraPinch();Follow();Persist();
 }
 void OtherRideHud(){
  Box(new Rect(W/2-208,22,416,60),night,8);
  string phase=otherRide==ParkRide.Drop?DropStage+"  "+RoundToInt(dropHeight)+" m":RoundToInt(otherAge)+" / "+RoundToInt(otherDuration)+" s";
  Text(otherRide==ParkRide.Drop?phase+"    "+RoundToInt(rideSpeedNow*3.6f)+" km/h":OtherName(otherRide)+" · "+phase,W/2-208,51,22,cream,true,416);
  Box(new Rect(W/2-180,73,360,3),enamel,1);Box(new Rect(W/2-180,73,360*Clamp01(otherAge/otherDuration),3),brass,1);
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
  if(id!=ParkRide.None&&PortAction(ParkBoardButton,"乘坐"+OtherName(id)))BoardOther(id);
  if(ChristmasNear)CottageHud();
 }
 void ParkDecorTick(float dt){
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
  return InParkHouse||doorOpen==1&&p.x>=-4.85f&&p.x<=-2.95f&&Abs(p.z)<1.04f;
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
  // Guide the lens through the opening on the same continuous path in both directions.
  if(doorOpen==1&&local.x< -1.83f){
   float porch=Ease(.74f,.33f,Abs(local.z));
   if(local.x< -2.94f)porch=1;
   V portal=new(-3.12f,1.86f,Clamp(local.z*.35f+.12f,-.26f,.35f));
   float enter=Ease(-3.23f,-1.83f,local.x);
   V through=V.Lerp(portal,eye,enter);
   if(local.x< -3.23f){
    HarbourCamera(p);
    float t=Ease(-4.85f,-3.23f,local.x);
    through=V.Lerp(cam.transform.position-origin,portal,t);
    look=Quaternion.Slerp(cam.transform.rotation,look,t);
   }
   eye=V.Lerp(eye,through,porch);
  }
  if(!roomLensActive){roomEye=eye;roomLook=look;}
  roomLensActive=true;
  roomEye=V.Lerp(roomEye,eye,1-Exp(-16*dt));
  roomLook=Quaternion.Slerp(roomLook,look,1-Exp(-19*dt));
  cam.transform.SetPositionAndRotation(origin+roomEye,roomLook);
 }
}
