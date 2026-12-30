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
 string OtherName(ParkRide id)=>id==ParkRide.Carousel?"表情旋转木马":id==ParkRide.Drop?"三十米跳楼机":"观景摩天轮";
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
  otherAge=rideSpeedNow=0;otherDuration=id==ParkRide.Carousel?34:id==ParkRide.Drop?22:100;var p=OtherBoard(id);
  Halt();lift=0;drag=touchHeld=false;stick=Vector2.zero;moveFinger=attackFinger=lookFinger=hotbarFinger=-1;
  jumpRequest=rollRequest=attackRequest=0;ResetCameraPinch();Play(Act.Idle,0);
  coasterSavedYaw=orbit;coasterSavedPitch=cameraPitch;coasterSavedFov=cam.fieldOfView;coasterSavedRotation=hero.rotation;
  hero.position=At(p.x,p.z);Persist();
  otherRide=id;coasterFirst=id!=ParkRide.Carousel;coasterYaw=coasterPitch=0;coasterFinger=-1;
  coasterHideRenderers=hero.GetComponentsInChildren<Renderer>(true);coasterHideStates=new bool[coasterHideRenderers.Length];
  for(int i=0;i<coasterHideRenderers.Length;i++)coasterHideStates[i]=coasterHideRenderers[i].enabled;
  CoasterVisibility();PrepareCoasterSound();coasterWind.Play();cam.fieldOfView=65;OtherPose(0);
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
  }else{
   float y;
   if(otherAge<13)y=30*SmoothStep(0,1,otherAge/13);
   else if(otherAge<15.2f)y=30;
   else if(otherAge<17.2f){float a=otherAge-15.2f;y=30-4.905f*a*a;}
   else if(otherAge<18.25f){float a=otherAge-17.2f;y=10.38f-19.62f*a+9.343f*a*a;}
   else y=0;
   y=Max(0,y);rideSpeedNow=dt>0?Abs(y-dropHeight)/dt:0;dropHeight=y;dropCab.localPosition=V.up*(.2f+y);
   ParkSeat(dropSeat,0,rideSpeedNow,y);
  }
 }
 void OtherRideTick(float dt){
  CoasterInput();if(otherRide==ParkRide.None)return;otherAge=Min(otherDuration,otherAge+dt);OtherPose(dt);
  coasterWind.volume=coasterReduced?.02f:Clamp01(rideSpeedNow/25)*.14f;coasterWind.pitch=.75f+Min(20,rideSpeedNow)*.03f;
  if(otherRide==ParkRide.Drop&&rideSpeedNow>13&&!coasterReduced&&Time.unscaledTime-parkLastRumble>1.4f){parkLastRumble=Time.unscaledTime;FishBuzz(2);}
  if(otherAge>=otherDuration)LeaveOtherRide();
 }
 void LeaveParkRide(){if(CoasterRiding)LeaveCoaster();else if(otherRide!=ParkRide.None)LeaveOtherRide();}
 void LeaveOtherRide(){
  ParkRide former=otherRide;if(former==ParkRide.None)return;otherRide=ParkRide.None;
  coasterWind.Stop();coasterClick.Stop();coasterFirst=false;CoasterVisibility();coasterHideRenderers=null;coasterHideStates=null;
  PositionCarousel(0);PositionWheel(0);dropCab.localPosition=V.up*.2f;dropHeight=0;
  V p=OtherBoard(former);hero.SetPositionAndRotation(At(p.x,p.z),coasterSavedRotation);
  orbit=coasterSavedYaw;cameraPitch=coasterSavedPitch;cam.fieldOfView=coasterSavedFov;
  coasterFinger=-1;lift=0;velocity=V.zero;Play(Act.Idle,0);Sample(0,1);ResetCameraPinch();Follow();Persist();
 }
 void OtherRideHud(){
  Box(new Rect(W/2-208,22,416,60),night,8);
  string phase=otherRide==ParkRide.Drop?RoundToInt(dropHeight)+" m":RoundToInt(otherAge)+" / "+RoundToInt(otherDuration)+" s";
  Text(OtherName(otherRide)+" · "+phase,W/2-208,51,22,cream,true,416);
  Box(new Rect(W/2-180,73,360,3),enamel,1);Box(new Rect(W/2-180,73,360*Clamp01(otherAge/otherDuration),3),brass,1);
  if(PortAction(new Rect(W-208,Ht-86,194,65),coasterFirst?"第三人称":"第一人称"))ToggleCoasterView();
  if(PortAction(new Rect(16,Ht-86,178,65),"返回站台"))LeaveOtherRide();
  if(ParkRiding&&PortAction(new Rect(W-208,14,194,64),coasterReduced?"轻震动":"减少震动"))coasterReduced=!coasterReduced;
 }
 Rect OtherSeatButton=>new Rect(W/2-168,Ht-288,336,65);
 bool ChristmasNear=>InParkHouse&&page==0&&!ParkRiding;
 bool OtherParkHit(Vector2 p)=>OtherNear!=ParkRide.None&&(ParkBoardButton.Contains(p)||OtherNear==ParkRide.Carousel&&OtherSeatButton.Contains(p))||ChristmasNear&&(ParkBoardButton.Contains(p)||ToyButton.Contains(p)||LightsButton.Contains(p));
 void OtherParkHud(){
  var id=OtherNear;
  if(id==ParkRide.Carousel&&PortAction(OtherSeatButton,"座椅 · "+carouselNames[carouselChoice]+"  →"))carouselChoice=(carouselChoice+1)%carouselSeats.Length;
  if(id!=ParkRide.None&&PortAction(ParkBoardButton,"乘坐"+OtherName(id)))BoardOther(id);
  if(ChristmasNear)CottageHud();
 }
 void ParkDecorTick(float dt){
  if(!parkInterior)return;
  parkHouseLight.enabled=InParkHouse;
  bool close=hero&&!CapitalExploring&&!InQuarry&&Flat(hero.position-houseCenter).sqrMagnitude<16*16&&hero.position.y<CapitalOrigin.y+10;
  if(parkInterior.gameObject.activeSelf!=close)parkInterior.gameObject.SetActive(close);
  CottageTick(dt,close);
 }
 void ParkHouseCamera(V p){
  // Look past the near shoulder. At the threshold a wall-clamped orbit otherwise looks
  // straight down at the hero's head and hides the room and the star by the rails.
  V focus=p+V.up*1.08f,offset=View*CameraOrbitOffset(new V(.58f,.71f,-2.75f),true),eye=focus+offset;
  eye.x=Clamp(eye.x,houseCenter.x-2.83f,houseCenter.x+2.83f);eye.z=Clamp(eye.z,houseCenter.z-2.45f,houseCenter.z+2.45f);
  eye.y=Clamp(eye.y,CapitalOrigin.y+HousePlateau+.48f,CapitalOrigin.y+HousePlateau+2.58f);
  // Keep the chase camera in front of the tree, cabinet and the mantel.
  V local=eye-houseCenter;
  if(local.x>1.02f&&local.z>.37f)eye.x=houseCenter.x+1.02f;
  if(local.z>1.43f&&local.x<-.48f)eye.z=houseCenter.z+1.43f;
  if(local.x>1.79f&&local.z> -1.91f&&local.z<=.37f)eye.x=houseCenter.x+1.79f;
  float depth=V.Dot(p-eye,View*V.forward);
  float tight=1-SmoothStep(0,1,InverseLerp(.55f,2.32f,depth));
  V sight=focus+View*new V(.08f,.045f,.12f);
  V forward=eye+View*CameraOrbitOffset(new V(-.1f,-.58f,2.75f),true);
  cam.transform.position=eye;cam.transform.LookAt(V.Lerp(sight,forward,tight));
 }
}
