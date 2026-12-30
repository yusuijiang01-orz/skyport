using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 void CutArms(V hand,V off,V angles,float weight){
  V right=hero.right,up=hero.up;
  void Arm(Transform a,Transform b,Transform c,V v,V pole){
   float length=V.Distance(a.position,b.position)+V.Distance(b.position,c.position);
   V end=a.position+hero.TransformDirection(V.ClampMagnitude(v,.975f))*length;
   SolveGaleLimb(a,b,c,V.Lerp(c.position,end,weight),pole);
  }
  Arm(galeUpper,galeFore,galeHand,hand,right*.74f-up);
  Arm(galeLeftUpper,galeLeftFore,galeLeftHand,off,-right*.77f-up);
  V dir=hero.rotation*Quaternion.Euler(-angles.y,angles.x,0)*V.forward;
  Quaternion orient=Quaternion.AngleAxis(angles.z,dir)*Quaternion.FromToRotation(weaponGrip.forward,dir);
  galeHand.rotation=Quaternion.Slerp(Quaternion.identity,orient,weight)*galeHand.rotation;
 }
 void DirectBlade(V direction){
  galeHand.rotation=Quaternion.FromToRotation(weaponGrip.forward,direction)*galeHand.rotation;
 }
 void CarryBladeInRoll(){
  if(UsingIai||UsingHammer||act!=Act.Roll||!BladeVisible||!galeHand)return;
  // The unarmed roll clip turns the palm under the body. Carry steel
  // outside the rolling shoulder until the hand is clear on the way up.
  float t=current.t,carry=SpinEase(t,.185f,.38f)*(1-SpinEase(t,.665f,.865f));
  if(carry>0)DirectBlade(V.Slerp(weaponGrip.forward,(hero.right-.35f*hero.forward+.07f*hero.up).normalized,carry));
 }
 // Cache the exact edge from the last evaluated pose, not an aim vector.
 readonly struct SwordSample {
  public readonly V grip,tip;
  public SwordSample(Transform sword,bool iai=false){
   grip=sword.position;tip=sword.TransformPoint(iai?IaiTip:V.forward*1.04f);
   Guard=iai?sword.TransformPoint(V.forward*IaiGuard):V.Lerp(grip,tip,.14f/1.04f);
  }
  public V Guard{get;}
 }
 SwordSample edgeBefore,edgeNow;
 float edgeTime0,edgeTime1;
 void SampleEdge(float before){
  edgeNow=new SwordSample(blade,UsingIai);
  edgeTime0=before;edgeTime1=current.t;
 }
 // Subdivide ruled surface between the two rendered segments. Local capsule
 // centres follow the actual model including stagger, launch and landing.
 bool EdgeContact(Mob m,float open,float close,out V contact){
  contact=default;
  if(edgeTime1<open||edgeTime0>close||edgeTime1<=edgeTime0)return false;
  float start=InverseLerp(edgeTime0,edgeTime1,open),end=InverseLerp(edgeTime0,edgeTime1,close);
  V center=m.obj.position;
  bool beast=m.bossRig!=null&&m.bossRig.beast;
  float radius=beast?.91f:m.bossRig!=null?.54f:m.crawlerRig!=null?.48f:.42f;
  float low=center.y+radius*.78f;
  float high=center.y+(beast?1.68f:m.bossRig!=null?1.48f:m.crawlerRig!=null?.57f:m.kind==1?.59f:1.02f);
  int steps=Clamp(CeilToInt((end-start)*Max((edgeNow.tip-edgeBefore.tip).magnitude,(edgeNow.grip-edgeBefore.grip).magnitude)/.085f),1,36);
  for(int i=0;i<=steps;i++){
   float u=Lerp(start,end,(float)i/steps);
   V a=V.Lerp(edgeBefore.Guard,edgeNow.Guard,u);
   V ray=V.Lerp(edgeBefore.tip,edgeNow.tip,u)-a;
   V delta=center-a;
   float along=Clamp01(V.Dot(Flat(delta),Flat(ray))/Max(.00001f,Flat(ray).sqrMagnitude));
   float y=a.y+along*ray.y;
   delta.y=Clamp(y,low,high)-a.y;
   if(y<low||y>high)along=Clamp01(V.Dot(delta,ray)/Max(.00001f,ray.sqrMagnitude));
   contact=a+ray*along;
   if((ray*along-delta).sqrMagnitude<=radius*radius)return true;
  }
  return false;
 }
 const float FirstCut=7f/30,BackCut=21f/30,LastCut=47f/30;
 const float ReverseAir=.377f;
 bool airFollow;
 float ContactTime(int index,bool aerial)=>aerial?(index==1?AirStrikeContact:ReverseAir):
  index==1?FirstCut:index==2?BackCut:LastCut;
 void TickCuts(bool simulate,float before){
  if(act==Act.Combo){
   int next=impacts+1;
   if(next<=chain&&next<=3){
    float rush=ContactTime(next,false)-(next==3?.122f:.085f);
    if(before<rush&&current.t>=rush)BladeSound(next,false,false);
   }
   if(impacts<3&&current.t>=(impacts==0?7:impacts==1?21:47)/30f){impacts++;swingId++;ManualTrace("contact",impacts);if(simulate&&InParkHouse)CottageCut();}
   if(simulate&&impacts>0&&current.t<=(impacts==1?11:impacts==2?25:52)/30f)Sweep();
   return;
  }
  if(act!=Act.AirStrike)return;
  int total=airFollow?2:1;
  for(int i=1;i<=total;i++){
   float at=ContactTime(i,true);
   float rush=at-.065f;
   if(before<rush&&current.t>=rush)BladeSound(i,true,false);
   if(before>=at+.075f||current.t<at-.021f)continue;
   if(impacts<i){impacts=i;swingId++;ManualTrace("air-contact",i);}
   if(current.t>=at)airStrikeHit=true;
   if(simulate)Sweep(true,true);
  }
 }
 // A second explicit tap crosses back from the first follow-through.
 // Air time remains owned by the jump. The tide input takes the same exit.
 void AirCuts(float t,float weight){
  if(weight<.001f||galeHip==null)return;
  float end=airReturn?TideSkillRules.AirEnd:airFollow?.54f:AirStrikeDuration;
  float mix=weight*SpinEase(t,0,.065f)*(1-SpinEase(t,end-.113f,end));
  if(spinJump&&act==Act.AirStrike&&t<.055f)mix=1;
  if(mix<=.001f)return;
  float down=SpinEase(t,.055f,.185f);
  float pivot=airReturn?TideSkillRules.AirRelease:ReverseAir;
  float up=airReturn||airFollow?SpinEase(t,pivot-.088f,pivot+.088f):0;
  float cross=down-up,drive=Sin(PI*down)+Sin(PI*up);
  float twist=Lerp(28,-42,cross);
  float lead=Lerp(16,-21,SpinEase(t,.032f,.153f))+35*up;
  galeHip.rotation=Quaternion.AngleAxis(lead*mix,hero.up)*galeHip.rotation;
  galeSpine.rotation=Quaternion.AngleAxis((7+24*drive)*mix,hero.right)*galeSpine.rotation;
  galeChest.rotation=Quaternion.AngleAxis((twist-lead)*mix,hero.up)*galeChest.rotation;
  galeThighL.rotation=Quaternion.AngleAxis((-27+18*cross)*mix,hero.right)*galeThighL.rotation;
  galeShinL.rotation=Quaternion.AngleAxis(32*mix,hero.right)*galeShinL.rotation;
  V hand=new V(.69f-1.32f*cross-.17f*drive,.12f-.51f*cross-.51f*drive,.20f+.18f*cross+.39f*drive);
  V off=new V(-.51f,-.21f+.14f*drive,.46f-.93f*cross);
  V angles=new V(94-191*cross-6*drive,26-47*cross-43*drive+up*19,-16+47*cross);
  if(airReturn)angles.y+=32*Sin(PI*up);
  CutArms(hand,off,angles,mix);
 }
}
