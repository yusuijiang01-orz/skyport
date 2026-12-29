using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // The guard clip supplies the bind orientation, fingers and breathing. Author
 // the cut in body space and solve the feet independently in world space.
 readonly struct CutKey {
  public readonly float time;
  public readonly V torso,shift,hand,off,edge;
  public CutKey(float t,V body,V hips,V swordArm,V freeArm,V bladeAngles){
   time=t;torso=body;shift=hips;hand=swordArm;off=freeArm;edge=bladeAngles;
  }
 }
 // Yaw/pitch/bank in degrees, hip shift in metres, shoulder offsets in
 // arm lengths, blade azimuth/elevation/roll. The middle keys are pass-throughs.
 static readonly CutKey[] cuts={
  new(0,       new(0,0,0),      new(0,0,0),           new(.34f,-.58f,.34f),  new(-.3f,-.4f,.44f),  new(53,21,0)),
  // Draw behind the right shoulder, pass the guard, finish low on the left.
  new(.115f,   new(27,-9,7),    new(-.064f,-.08f,-.06f),new(.75f,.13f,-.23f),new(-.21f,-.26f,.76f),new(130,30,-22)),
  new(.178f,   new(16,3,4),     new(-.04f,-.07f,.012f),new(.73f,-.04f,.45f),new(-.43f,-.18f,.44f),new(92,18,-17)),
  new(7f/30,   new(-26,17,-6),  new(.04f,-.11f,.07f),new(-.21f,-.37f,.88f),new(-.54f,-.32f,-.36f),new(-8,-17,16)),
  new(.323f,   new(-57,21,-12), new(.07f,-.13f,.052f),new(-.68f,-.54f,.41f),new(-.66f,-.11f,-.49f),new(-101,-29,39)),
  new(.433f,   new(-45,12,-7),  new(.067f,-.072f,0),new(-.69f,-.44f,.32f),new(-.44f,-.38f,-.33f),new(-121,-10,63)),
  // Lower the centre of mass before the rising backhand.
  new(.562f,   new(-51,22,-9),  new(.056f,-.155f,-.062f),new(-.62f,-.53f,.36f),new(-.50f,-.08f,-.36f),new(-113,-19,79)),
  new(.638f,   new(-31,24,-6),  new(.02f,-.16f,.024f),new(-.54f,-.56f,.55f),new(-.6f,-.09f,-.39f),new(-82,-22,65)),
  new(21f/30,  new(5,13,5),     new(-.047f,-.096f,.069f),new(-.14f,-.47f,.83f),new(-.51f,-.29f,-.31f),new(-9,-12,18)),
  new(.795f,   new(46,-9,13),   new(-.06f,-.024f,.045f),new(.74f,.24f,.48f),new(-.43f,-.39f,.30f),new(87,34,-15)),
  new(.964f,   new(40,-6,5),    new(-.045f,-.042f,-.02f),new(.62f,.42f,.14f),new(-.26f,-.19f,.57f),new(121,52,-31)),
  // Transfer onto the lead leg, chamber above the shoulder, drive down and brake.
  new(1.19f,   new(23,6,8),     new(-.063f,-.145f,-.06f),new(.7f,.20f,-.25f),new(-.19f,-.21f,.77f),new(128,37,-33)),
  new(1.395f,  new(37,-15,5),   new(-.047f,-.026f,-.058f),new(.49f,.69f,-.06f),new(-.26f,.06f,.72f),new(116,72,-16)),
  new(1.502f,  new(11,-2,2),    new(.015f,-.04f,.011f),new(.36f,.62f,.57f),new(-.52f,-.05f,.31f),new(58,57,-9)),
  new(47f/30,  new(-23,23,-8),  new(.065f,-.14f,.093f),new(-.21f,-.24f,.91f),new(-.55f,-.33f,-.43f),new(-6,-6,12)),
  new(1.664f,  new(-52,31,-13), new(.068f,-.176f,.086f),new(-.53f,-.65f,.48f),new(-.64f,.05f,-.52f),new(-78,-19,32)),
  new(1.85f,   new(-47,22,-8),  new(.043f,-.122f,.05f),new(-.58f,-.57f,.36f),new(-.58f,-.13f,-.41f),new(-114,-18,49)),
  new(2.064f,  new(-18,6,-2),   new(.008f,-.058f,-.01f),new(-.28f,-.48f,.64f),new(-.34f,-.42f,.11f),new(-39,7,27)),
  new(2.32f,   new(0,0,0),      new(0,0,0),           new(.34f,-.58f,.34f),new(-.3f,-.4f,.44f),new(53,21,0))
 };
 // Time-aware Hermite interpolation keeps the sword moving through a strike.
 static CutKey CutAt(float time){
  int k=0;while(k<cuts.Length-2&&time>cuts[k+1].time)k++;
  var p=cuts[Max(0,k-1)];var a=cuts[k];var b=cuts[k+1];var q=cuts[Min(cuts.Length-1,k+2)];
  float dt=b.time-a.time,u=Clamp01((time-a.time)/dt);
  float l=dt/(b.time-p.time),r=dt/(q.time-a.time);
  V Curve(V x,V y,V z,V w)=>V.Lerp(y,z,u*u*(3-2*u))+u*(1-u)*((1-u)*l*(z-x)-u*r*(w-y));
  return new CutKey(time,Curve(p.torso,a.torso,b.torso,q.torso),Curve(p.shift,a.shift,b.shift,q.shift),
   Curve(p.hand,a.hand,b.hand,q.hand),Curve(p.off,a.off,b.off,q.off),Curve(p.edge,a.edge,b.edge,q.edge));
 }
 static float CutTravel(float t)=>.46f*SpinEase(t,.047f,.234f)+.19f*SpinEase(t,.47f,.71f)+.56f*SpinEase(t,1.15f,1.58f);
 struct Plant {public V from,point;public Quaternion rotation;public int step;}
 Plant leftPlant,rightPlant;
 void StartCuts(){
  leftPlant=new Plant{point=galeFootL.position,rotation=galeFootL.rotation};
  rightPlant=new Plant{point=galeFootR.position,rotation=galeFootR.rotation};
 }
 void AdvanceCut(float from,float to){
  float step=CutTravel(to)-CutTravel(from);if(step<=0)return;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0)continue;
   V delta=m.obj.position-hero.position;float along=V.Dot(delta,hero.forward);
   if(along<=0||Abs(delta.y)>1.55f||Abs(V.Dot(delta,hero.right))>.44f+TideTargetRadius(m))continue;
   step=Min(step,Max(0,along-Max(1.13f,GaleStop(m))));
  }
  if(step>0)TravelBy(hero.forward*step);
 }
 void CutFoot(ref Plant foot,bool left,float t,float weight){
  Transform thigh=left?galeThighL:galeThighR,shin=left?galeShinL:galeShinR,ankle=left?galeFootL:galeFootR;
  // Each leg changes anchors only on its own swing. The opposite leg carries the body.
  int step=left?(t>=1.59f?2:t>=.366f?1:0):(t>=1.92f?3:t>=1.06f?2:t>=.012f?1:0);
  float liftFoot=0;
  if(step>0&&act==Act.Combo){
   if(step!=foot.step){foot.from=foot.point;foot.step=step;}
   float u=left?(step==1?SpinEase(t,.366f,.629f):SpinEase(t,1.59f,1.88f)):
    step==1?SpinEase(t,.012f,.205f):step==2?SpinEase(t,1.06f,1.53f):SpinEase(t,1.92f,2.23f);
   float room=Clamp01((V.Dot(hero.position-rightPlant.point,hero.forward)+.20f)*5);
   float z=left?(step==1?Lerp(-.15f,.19f,room):.15f):(step==3?-.23f:step==2?.29f:.19f);
   V goal=hero.TransformPoint(new V(left?-.175f:.172f,.095f,z));
   if(u<1||foot.from!=V.zero){
    foot.point=V.Lerp(foot.from,goal,u);liftFoot=Sin(u*PI)*(step==2?.154f:.097f);
    if(u>=1)foot.from=V.zero;
   }
   if(foot.from!=V.zero)foot.rotation=Quaternion.Slerp(foot.rotation,ankle.rotation,u);
  }
  V target=foot.point;
  if(ContinuousMine&&naturalMine&&MineContactPoint(target,out float floor))target.y=floor+.098f;
  else target.y=hero.position.y+.098f;
  if(naturalMine&&MineSoleSupport(ankle,target-ankle.position,out _,out float gap))target.y+=Clamp(.005f-gap,-.065f,.065f);
  target.y+=liftFoot;
  SolveGaleLimb(thigh,shin,ankle,V.Lerp(ankle.position,target,weight),hero.forward+hero.right*(left?-.18f:.18f));
  ankle.rotation=Quaternion.Slerp(ankle.rotation,foot.rotation,weight);
 }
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
 void PoseCuts(float t,float weight){
  if(weight<.001f||galeHip==null)return;
  weight*=SpinEase(t,0,.09f)*(1-SpinEase(t,2.07f,2.325f));
  if(weight<.001f)return;
  V rest=hero.InverseTransformDirection(weaponGrip.forward);
  CutKey key=CutAt(t);float lead=CutAt(t+.043f).torso.x*.50f;
  V up=hero.up;
  galeHip.position+=hero.TransformDirection(key.shift)*weight;
  galeHip.rotation=Quaternion.AngleAxis(lead*weight,up)*galeHip.rotation;
  galeSpine.rotation=Quaternion.AngleAxis(key.torso.y*weight,hero.right)*Quaternion.AngleAxis(key.torso.z*weight,hero.forward)*galeSpine.rotation;
  galeChest.rotation=Quaternion.AngleAxis((key.torso.x-lead)*weight,up)*galeChest.rotation;
  CutFoot(ref leftPlant,true,t,weight);CutFoot(ref rightPlant,false,t,weight);
  CutArms(key.hand,key.off,key.edge,weight);
  // Blend the sword in the guard's frame. Blending a world correction after
  // solving the elbow can take a different arc as the arm straightens.
  if(Recovering){
   float yaw=Lerp(Atan2(rest.x,rest.z)*Rad2Deg,key.edge.x,weight);
   float pitch=Lerp(Asin(Clamp(rest.y,-1,1))*Rad2Deg,key.edge.y,weight);
   DirectBlade(hero.rotation*Quaternion.Euler(-pitch,yaw,0)*V.forward);
  }
 }
 void DirectBlade(V direction){
  galeHand.rotation=Quaternion.FromToRotation(weaponGrip.forward,direction)*galeHand.rotation;
 }
 void CarryBladeInRoll(){
  if(act!=Act.Roll||!BladeVisible||!galeHand)return;
  // The unarmed roll clip turns the palm under the body. Carry steel
  // outside the rolling shoulder until the hand is clear on the way up.
  float t=current.t,carry=SpinEase(t,.185f,.38f)*(1-SpinEase(t,.665f,.865f));
  if(carry>0)DirectBlade(V.Slerp(weaponGrip.forward,(hero.right-.35f*hero.forward+.07f*hero.up).normalized,carry));
 }
 // Cache the exact edge from the last evaluated pose, not an aim vector.
 readonly struct SwordSample {
  public readonly V grip,tip;
  public SwordSample(Transform sword){grip=sword.position;tip=sword.TransformPoint(V.forward*1.04f);}
  public V Guard=>V.Lerp(grip,tip,.14f/1.04f);
 }
 SwordSample edgeBefore,edgeNow;
 float edgeTime0,edgeTime1;
 void SampleEdge(float before){
  edgeNow=new SwordSample(blade);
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
  bool aerial=act==Act.AirStrike;
  if(!aerial&&act!=Act.Combo)return;
  int total=aerial?(airFollow?2:1):chain;
  for(int i=1;i<=total;i++){
   float at=ContactTime(i,aerial);
   float rush=at-(aerial?.065f:i==3?.122f:.085f);
   if(before<rush&&current.t>=rush)BladeSound(i,aerial,false);
   if(before>=at+.075f||current.t<at-.021f)continue;
   if(impacts<i){impacts=i;swingId++;ManualTrace(aerial?"air-contact":"contact",i);}
   if(aerial&&current.t>=at)airStrikeHit=true;
   if(simulate)Sweep(aerial,true);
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
