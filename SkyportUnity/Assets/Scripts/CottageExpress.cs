using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 // All toy motion is in cottage coordinates. No rigidbodies or saved inventory.
 sealed class Parcel {
  internal Transform model;
  internal V home,velocity,spin;
  internal float bottom;
  internal bool present,moving;
  internal int wagon=-1;
 }
 readonly List<Parcel> toys=new();
 readonly Transform[] wagons=new Transform[3];
 Parcel carried;
 Transform snowfall,stationStar;
 int loadedGifts;
 float outsideSeconds,treeShake,winterTime,doorOpen;
 bool cottageDirty;
 Transform Loose(Form art,string title,V offset,bool present,Material finish){
  var bounds=new Bounds(art.pts[0],V.zero);
  foreach(var pt in art.pts)bounds.Encapsulate(pt);
  for(int j=0;j<art.pts.Count;j++)art.pts[j]-=bounds.center;
  var obj=art.Finish(title,parkInterior,finish);
  obj.localPosition=bounds.center+offset;
  toys.Add(new Parcel{model=obj,home=obj.localPosition,bottom=bounds.extents.y+.076f,present=present});
  return obj;
 }
 void CreateGiftExpress(){
  Color red=Hex(0xbd1734),green=Hex(0x14634f),g=Hex(0xffbc47),ink=Hex(0x302621),cream=Hex(0xffeac0);
  for(int i=0;i<8;i++){
   float a=(i+.4f)*PI/4;
   V p=treeBase+new V(.771f*Cos(a),.054f,.771f*Sin(a));
   if(i==0)p=new V(-1.78f,.05f,-1.54f);
   if(i==1)p=new V(-2.09f,.05f,1.15f);
   if(i==2)p=new V(1.68f,.05f,-1.83f);
   var box=new Form();float h=.25f+i%3*.038f;
   Color c=i%3==0?red:i%3==1?green:Hex(0x376a96),r=i%2==0?g:cream;
   box.Block(new V(0,h/2,0),new V(.337f,h,.328f),c);
   box.Block(V.up*h,new V(.371f,.061f,.36f),c*1.17f);
   foreach(float angle in new[]{0f,90f}){
    Quaternion q=Quaternion.Euler(0,angle,0);
    box.Block(V.up*(h*.52f),new V(.053f,h+.008f,.341f),r,q);
    box.Block(V.up*h,new V(.053f,.07f,.377f),r,q);
    foreach(int s in new[]{-1,1})
     CarTube(box,t=>V.up*(h+.042f)+q*new V(s*.06f*(1-Cos(t*PI*2)),.063f*Sin(t*PI)+.024f*Sin(2*PI*t),0),.014f,r,16,6);
   }
   Loose(box,"Ribbon parcel",p,true,cottageCloth);
  }
  var track=new Form();
  for(int i=0;i<54;i++){
   float a=i*2*PI/54,b=(i+1)*2*PI/54;
   V Rail(float rad,float t)=>trainHub+new V(Cos(t)*rad,.093f,Sin(t)*rad);
   foreach(float radius in new[]{.617f,.791f})track.Beam(Rail(radius,a),Rail(radius,b),.023f,g);
   if(i%2==0)track.Beam(Rail(.56f,a)-V.up*.021f,Rail(.85f,a)-V.up*.021f,.064f,ink,.026f);
  }
  track.Finish("Brass train track",parkInterior,cottageMetal);
  for(int i=-1;i<wagons.Length;i++){
   var f=new Form();
   f.Block(V.up*.122f,new V(.32f,.088f,.466f),i<0?red:green);
   foreach(int s in new[]{-1,1}){
    foreach(float z in new[]{-.146f,.146f}){
     V p=new(s*.10f,.065f,z);
     f.PropPipe(p,p+V.right*(.054f*s),.068f,.068f,ink,14);
     f.PropPipe(p+V.right*(.054f*s),p+V.right*(.063f*s),.037f,.037f,g,12);
    }
    if(i>=0){
     f.Block(new V(s*.149f,.194f,0),new V(.038f,.079f,.458f),red);
     f.Block(new V(s*.149f,.234f,0),new V(.04f,.013f,.46f),g);
     CarStar(f,new V(s*.17f,.179f,0),V.forward*(-s),V.up,.041f,g);
     foreach(float z in new[]{-.196f,.196f})CarEll(f,new V(s*.172f,.192f,z),V.one*.014f,g,8);
    }else{
     f.Beam(new V(s*.169f,.074f,-.146f),new V(s*.169f,.074f,.146f),.016f,g);
     foreach(float z in new[]{-.146f,.146f})CarEll(f,new V(s*.169f,.074f,z),V.one*.015f,red,8);
    }
   }
   if(i<0){
    f.Block(new V(0,.291f,-.14f),new V(.245f,.26f,.19f),green);
    f.Block(new V(0,.427f,-.14f),new V(.33f,.036f,.267f),red);
    f.PropPipe(V.up*.254f,new V(0,.254f,.23f),.119f,.119f,red,18);
    f.PropPipe(new V(0,.293f,.122f),new V(0,.455f,.122f),.038f,.068f,ink,12);
    foreach(int s in new[]{-1,1})f.Block(new V(.124f*s,.33f,-.14f),new V(.012f,.121f,.123f),cream);
    f.PropPipe(new V(0,.441f,.122f),new V(0,.457f,.122f),.072f,.073f,g,16);
    f.PropPipe(new V(0,.457f,.122f),new V(0,.46f,.122f),.05f,.05f,ink,16);
    f.PropPipe(new V(0,.357f,.014f),new V(0,.393f,.014f),.034f,.051f,g,12);
    CarEll(f,new V(0,.396f,.014f),new V(.051f,.036f,.051f),g,12);
    foreach(float z in new[]{-.021f,.174f,.228f})
     f.PropPipe(new V(0,.254f,z-.008f),new V(0,.254f,z+.006f),.123f,.123f,g,20);
    foreach(int s in new[]{-1,1}){
     f.Block(new V(.132f*s,.33f,-.14f),new V(.014f,.138f,.012f),green);
     f.Block(new V(.139f*s,.233f,-.139f),new V(.021f,.019f,.193f),g);
     f.Block(new V(.072f*s,.313f,-.239f),new V(.082f,.119f,.012f),cream);
    }
    f.PropPipe(new V(0,.254f,.235f),new V(0,.254f,.24f),.089f,.089f,ink,20);
    CarEll(f,new V(0,.262f,.246f),V.one*.054f,g,12);
    CarEll(f,new V(0,.262f,.272f),V.one*.042f,cream,12);
    christmasTrain=f.Finish("Clockwork locomotive",parkInterior,cottageMetal);
   }else wagons[i]=f.Finish("Gift wagon",parkInterior,cottageCloth);
  }
  var star=new Form();CarStar(star,V.zero,V.forward,V.up,.134f,g);CarStar(star,V.zero,V.back,V.up,.134f,g);
  stationStar=star.Finish("Loading point",parkInterior,parkEmissive);
  var flakes=new Form();var rng=new System.Random(2012);
  for(int i=0;i<190;i++){
   float x=(float)rng.NextDouble()*4.75f-2.375f,z=(float)rng.NextDouble()*4.35f-2.175f;
   float y=(float)rng.NextDouble()*2.5f;
   for(int j=0;j<2;j++)CarStar(flakes,new V(x,y+2.5f*j,z),Quaternion.Euler(0,i*48,0)*V.forward,V.up,.012f+.007f*(i%3),i%3==1?g:cream);
  }
  snowfall=flakes.Finish("Golden snow",parkInterior,parkEmissive);
  snowfall.gameObject.SetActive(false);PositionTrain();
 }
 readonly V trainHub=new(0,0,1.02f);
 readonly V loadingPoint=new(-.92f,0,.92f);
 void PositionTrain(){
  for(int i=-1;i<wagons.Length;i++){
   float a=(toyTrainAngle-(i+1)*45)*Deg2Rad;
   var part=i<0?christmasTrain:wagons[i];
   part.localPosition=trainHub+new V(.704f*Cos(a),.109f,.704f*Sin(a));
   part.localRotation=Quaternion.Euler(0,-a*Rad2Deg,0);
  }
 }
 Parcel NearbyGift(){
  Parcel found=null;float range=1.28f;
  foreach(var toy in toys){
   if(!toy.present||toy.wagon>=0||toy.moving)continue;
   float d=Flat(toy.model.position-hero.position).magnitude;
   if(d<range){range=d;found=toy;}
  }
  return found;
 }
 bool CanLoad=>Flat(parkInterior.InverseTransformPoint(hero.position)-loadingPoint).sqrMagnitude<.96f;
 void CottageAction(){
  if(!ChristmasNear||!Ready)return;
  if(loadedGifts==3){ResetCottage();return;}
  if(carried==null){
   carried=NearbyGift();
   if(carried==null){Talk("走近有丝带的礼盒，再拿起它");return;}
   cottageDirty=true;Cue(1);return;
  }
  if(CanLoad){
   carried.wagon=loadedGifts++;carried=null;Cue(7);
   if(loadedGifts==3){
    trainPlaying=true;SetTreeLights(true);snowfall.gameObject.SetActive(true);
    Talk("礼物装好啦！圣诞小火车出发");
   }
  }else{
   Toss(carried,hero.forward*.83f+V.up*.62f);carried=null;
  }
 }
 void Toss(Parcel item,V impulse){
  item.velocity=impulse;item.spin=new V(163,213+impulse.x*67,97);item.moving=true;cottageDirty=true;
 }
 void CottageCut(){
  if(!InParkHouse)return;
  var dir=Flat(hero.forward).normalized;
  V local=parkInterior.InverseTransformPoint(hero.position);
  bool touch=false;
  foreach(var obj in toys){
   if(obj.wagon>=0)continue;
   V delta=Flat(obj.model.localPosition-local);
   if(obj==carried){carried=null;Toss(obj,dir*4+V.up*3);touch=true;continue;}
   if(delta.sqrMagnitude>2.15f*2.15f||V.Dot(dir,delta.normalized)<.31f)continue;
   Toss(obj,(dir+delta.normalized)*1.8f+V.up*(2.3f+.72f*Sin(obj.home.z*17)));touch=true;
  }
  if(Flat(local-treeBase).magnitude<2.32f&&V.Dot(dir,treeBase-local)>0){treeShake=1;touch=true;}
  if(touch)Cue(7);
 }
 void HoldParcel(){
  if(carried==null||!InParkHouse)return;
  carried.model.SetPositionAndRotation(hero.TransformPoint(new V(0,.937f,.43f)),hero.rotation);
  if(!Ready||!galeHip)return;
  SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,hero.TransformPoint(new V(-.203f,.97f,.363f)),-hero.up);
  SolveGaleLimb(galeUpper,galeFore,galeHand,hero.TransformPoint(new V(.203f,.97f,.363f)),-hero.up);
 }
 void SetTreeLights(bool on){
  christmasLit=on;christmasTreeGlow.gameObject.SetActive(on);
  cottageOak.SetFloat("_Lit",on?1:0);cottageCloth.SetFloat("_Lit",on?1:0);
  cottageMetal.SetFloat("_Lit",on?1:0);cottageStone.SetFloat("_Lit",on?1:0);
 }
 void ResetCottage(){
  carried=null;loadedGifts=0;outsideSeconds=0;cottageDirty=false;treeShake=0;
  stationStar.gameObject.SetActive(false);treeBoughs.localRotation=Quaternion.identity;
  snowfall.gameObject.SetActive(false);SetTreeLights(true);
  trainPlaying=false;toyTrainAngle=0;PositionTrain();
  foreach(var p in toys){
   p.wagon=-1;p.moving=false;
   p.model.SetLocalPositionAndRotation(p.home,Quaternion.identity);p.model.localScale=V.one;
  }
 }
 static void AdvanceLoose(Parcel item,float dt){
  V p=item.model.localPosition;
  item.velocity.y-=9.81f*dt;p+=item.velocity*dt;
  item.model.Rotate(item.spin*dt,Space.Self);
  if(Abs(p.x)>2.73f){p.x=Sign(p.x)*2.73f;item.velocity.x*=-.48f;}
  if(Abs(p.z)>2.33f){p.z=Sign(p.z)*2.33f;item.velocity.z*=-.48f;}
  if(p.y>2.57f){p.y=2.57f;item.velocity.y=-Abs(item.velocity.y)*.55f;}
  if(p.y<item.bottom){
   p.y=item.bottom;item.velocity*=.58f;item.velocity.y*=-.56f;
   if(item.velocity.y<.47f){
    item.moving=false;
    item.model.localRotation=Quaternion.Euler(0,item.model.localEulerAngles.y,0);
   }
  }
  item.model.localPosition=p;
 }
 Transform cottageHandle;
 bool turningLatch,openingFromInside;
 float latchTime,doorAway,latchView,approachTime;
 V DoorStand(float side)=>parkInterior.position+new V(-3.08f+.55f*side,0,.49f-.17f*side);
 V latchStart;
 Quaternion latchFacing;
 bool DoorInReach {
  get {
   if(!parkNear||!InPark||ParkRiding||!cottageDoor||turningLatch||doorOpen>0||page!=0||
      !Ready||lift>.02f||carried!=null||inspect||hp<=0)return false;
   V p=hero.position-houseCenter;
   return Abs(p.x+3.08f)<1.46f&&Abs(p.z)<.95f;
  }
 }
 bool DoorBlocks(float x,float z){
  V p=new V(x,0,z)-houseCenter;
  if(Abs(p.z)>1.14f||Abs(p.x+3.08f)>2)return false;
  if(doorOpen<.98f||turningLatch)return Abs(p.x+3.08f)<.29f;
  // The open leaf rests against the inside wall on the hinge side.
  return p.x>=-3.37f&&p.x< -1.42f&&p.z<-.64f;
 }
 void TurnLatch(){
  if(!DoorInReach)return;
  openingFromInside=InParkHouse;
  latchView=orbit;latchStart=hero.position;latchFacing=hero.rotation;
  approachTime=Max(.32f,Flat(DoorStand(openingFromInside?1:-1)-latchStart).magnitude/2.15f);
  turningLatch=true;latchTime=.32f-approachTime;doorAway=0;
  Halt();velocity=V.zero;stick=Vector2.zero;drag=touchHeld=false;
  moveFinger=attackFinger=lookFinger=hotbarFinger=-1;
  jumpRequest=attackRequest=rollRequest=0;Play(Act.Idle,.12f);
 }
 void StepDoor(float dt){
  latchTime+=dt;
  float Phase(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,latchTime));
  float align=Phase(.32f-approachTime,.32f),grip=Phase(.16f,.5f)*(1-Phase(.79f,1.02f));
  float turn=Phase(.48f,.69f)*(1-Phase(.83f,1.04f));
  if(latchTime-dt<.64f&&latchTime>=.64f)Cue(1);
  doorOpen=Phase(.65f,1.43f);
  cottageHandle.localRotation=Quaternion.Euler(-34*turn,0,0);
  cottageDoor.localRotation=Quaternion.Euler(0,94*doorOpen,0);
  float side=openingFromInside?1:-1;
  orbit=LerpAngle(latchView,openingFromInside?-90:Lerp(76,90,Phase(.82f,1.43f)),Phase(0,.48f));
  V stand=DoorStand(side);
  stand.x+=openingFromInside?Phase(.68f,1.28f)*1.27f:Phase(.61f,.99f)*.215f;
  if(openingFromInside)stand.z+=Phase(.68f,1.18f)*.44f;
  else stand.z-=Phase(.87f,1.43f)*.38f;
  V target=V.Lerp(latchStart,stand,align),stride=Flat(target-hero.position);
  float pace=dt>0?stride.magnitude/dt:0;
  Quaternion facing=Quaternion.LookRotation(-side*V.right);
  if(align<1&&stride.sqrMagnitude>.00001f)
   facing=Quaternion.Slerp(Quaternion.LookRotation(stride),facing,SmoothStep(0,1,align));
  hero.SetPositionAndRotation(At(target.x,target.z),Quaternion.Slerp(latchFacing,facing,Min(1,align*3)));
  Act gait=pace>.34f?Act.Walk:Act.Idle;
  if(act!=gait)Play(gait,.105f);
  Sample(dt,gait==Act.Walk?Clamp(pace/1.53f,.55f,1.75f):1);
  if(galeHand&&grip>0){
   V wrist=cottageHandle.TransformPoint(new V(.205f*side,0,-.155f));
   SolveGaleLimb(galeUpper,galeFore,galeHand,V.Lerp(galeHand.position,wrist,grip),V.down+hero.right*.34f);
   galeHand.rotation=Quaternion.AngleAxis(-34*turn,cottageDoor.right)*galeHand.rotation;
  }
  if(latchTime>=1.43f){turningLatch=false;doorOpen=1;}
 }
 void DoorTick(float dt){
  if(turningLatch)return;
  if(DoorInReach&&Input.GetKeyDown(KeyCode.F)){TurnLatch();return;}
  if(doorOpen==0)return;
  // Keep the exit open throughout the visit. Only shut after the porch is clear.
  V p=hero.position-houseCenter;
  if(!InParkHouse&&(p.x< -5.32f||Abs(p.z)>3.2f||!InPark))doorAway+=dt;
  else if(doorOpen==1)doorAway=0;
  if(doorAway>1.25f){
   doorOpen=MoveTowards(doorOpen,0,dt*1.35f);
   cottageDoor.localRotation=Quaternion.Euler(0,94*SmoothStep(0,1,doorOpen),0);
  }
 }
 void CottageTick(float dt,bool near){
  bool inside=InParkHouse;
  if(!near&&!cottageDirty&&doorOpen==0)return;
  winterTime+=dt;
  DoorTick(dt);
  parkHouseLight.intensity=.69f+.11f*Sin(winterTime*9)+.043f*Sin(17*winterTime);
  if(inside){
   // Re-entry during the return animation must not leave half-loaded wagons.
   if(outsideSeconds>=5)ResetCottage();
   outsideSeconds=0;
   if(ChristmasNear&&!turningLatch&&!DoorInReach&&Input.GetKeyDown(KeyCode.F))CottageAction();
  }else{
   if(carried!=null){Toss(carried,V.up*.22f);carried=null;}
   if(cottageDirty)outsideSeconds+=dt;
  }
  bool restore=outsideSeconds>=5;
  if(restore&&outsideSeconds>=6.55f){ResetCottage();return;}
  treeShake=MoveTowards(treeShake,0,dt*.81f);
  treeBoughs.localRotation=Quaternion.Euler(0,0,treeShake*Sin(23*winterTime)*7);
  stationStar.gameObject.SetActive(carried!=null);
  stationStar.localPosition=loadingPoint+V.up*(.68f+.08f*Sin(winterTime*5));
  stationStar.localRotation=Quaternion.Euler(0,90*winterTime,0);
  if(trainPlaying){toyTrainAngle=Repeat(toyTrainAngle+dt*(loadedGifts==3?87:42),360);PositionTrain();}
  if(loadedGifts==3)snowfall.localPosition=V.down*Repeat(winterTime*.57f,2.5f);
  float blend=1-Exp(-3.8f*dt);
  foreach(var item in toys){
   if(restore){
    item.wagon=-1;item.moving=false;
    var m=item.model;
    m.localPosition=V.Lerp(m.localPosition,item.home,blend);
    m.localRotation=Quaternion.Slerp(m.localRotation,Quaternion.identity,blend);
    m.localScale=V.Lerp(m.localScale,V.one,blend);
   }else if(item.wagon>=0){
    var car=wagons[item.wagon];item.model.localScale=V.one*.68f;
    item.model.localPosition=car.localPosition+V.up*(.115f+item.bottom*.68f);
    item.model.localRotation=car.localRotation;
   }else if(item.moving)AdvanceLoose(item,dt);
  }
 }
 Rect ToyButton=>new Rect(W/2-204,8,164,60);
 Rect LightsButton=>new Rect(W/2+40,8,164,60);
 void CottageHud(){
  if(PortAction(ToyButton,trainPlaying?"火车 · 停止":"火车 · 启动")){trainPlaying=!trainPlaying;cottageDirty=true;}
  if(PortAction(LightsButton,christmasLit?"圣诞树 · 关灯":"圣诞树 · 点亮")){SetTreeLights(!christmasLit);cottageDirty=true;}
  string title=loadedGifts==3?"圣诞快车 · 礼物已送达":"圣诞快车    "+loadedGifts+" / 3";
  Box(new Rect(W/2-174,73,348,42),night,15);Text(title,W/2-174,94,21,cream,true,348);
  string action=loadedGifts==3?"再玩一次":carried!=null?CanLoad?"装上火车":"放下礼盒":NearbyGift()!=null?"拿起礼盒":null;
  if(action!=null&&PortAction(ParkBoardButton,(Handheld?"":"F  ")+action))CottageAction();
  string tip=carried!=null?"带到金星旁装车":loadedGifts==3?"挥剑可以打飞摆件":action==null?"找到礼盒，送上火车":"挥剑可以打飞摆件";
  Box(new Rect(W/2-141,Ht-137,282,38),night,14);Text(tip,W/2-141,Ht-118,18,cream,true,282);
 }
}
