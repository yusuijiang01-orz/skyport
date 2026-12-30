using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Pass {
 Transform wheelBody;
 Material wheelMetal;
 // model.py uses +Z as the face normal. The wrapped chord is parallel to +Y.
 static readonly V wheelGrip=new V(-.086f,0,0);
 Q wheelPalm;
 V WheelSocket=>weaponGrip.position-wheelPalm*wheelGrip;
 bool CanCarryWheel=>!FishingActive&&!WorkingHere&&carried==null&&!ParkRiding&&!FerryAloft&&!PrologueActive&&!bucketMenu;
 bool CarryWheel=>UsingWheel&&CanCarryWheel&&wheelRecovering<=0;
 void BuildWheel(){
  wheelMetal=new Material(Resources.Load<Shader>("MoonwheelMetal"));
  using(var stream=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WPN020Mesh").bytes)))
   wheelBody=WeaponPart(stream,"WPN020 · 月轮刃",wheelMetal);
  if(!wheelIcon)wheelIcon=Resources.Load<Texture2D>(WheelId);
  BuildIaiLight();
 }
 void ReleaseWheel(){
  if(wheelBody)Destroy(wheelBody.GetComponent<MeshFilter>().sharedMesh);
  if(wheelMetal)Destroy(wheelMetal);
 }
 void SeatWheel(){
  if(wheelBody.parent!=hero)wheelBody.SetParent(hero,true);
  wheelBody.SetPositionAndRotation(WheelSocket,wheelPalm);
 }
 V wheelGripAdjustment;
 V ReachWheel(V wrist){
  // Bend the elbow when a wall covers the usual forward catch. Keep the
  // target on the approaching side, within reach of the actual shoulder.
  V grip=galeHip.position+hero.TransformDirection(wrist);
  V goal=grip-wheelPalm*wheelGrip;
  if(!wheelReturning)return grip+wheelGripAdjustment*IaiEase(0,.19f,wheelCatch);
  wheelGripAdjustment=V.zero;
  if(Flat(wheelBody.position-hero.position).sqrMagnitude>4.8f)return grip;
  if(IaiClear(WheelHome,goal)&&WheelLane(goal,goal))return grip;
  V incoming=Flat(wheelBody.position-hero.position).normalized;
  V atChest=galeHip.position+V.up*.12f;
  V candidate=atChest+.345f*incoming+hero.right*.085f;
  if(!WheelLane(candidate,candidate))candidate=atChest+.19f*incoming;
  wheelGripAdjustment=candidate-goal;
  return grip+wheelGripAdjustment;
 }
 // Sample after the ordinary gait. The free arm counter-rotates on the throw,
 // but is released to the locomotion graph while the actual blade is away.
 void PoseWheel(){
  if(!wheelBody||!CarryWheel||!galeHip)return;
  bool throwing=act==Act.Wheel;
  float t=throwing?current.t:0;
  float beat=t-wheelRelease;
  float load=IaiEase(0,.18f,t);
  float cast=throwing?IaiEase(-.155f,.025f,beat):0;
  float across=throwing?IaiEase(-.017f,.104f,beat):0;
  float ease=throwing?IaiEase(.085f,.207f,beat):0;
  float pose=load*(1-ease);
  float incoming=wheelReturning?1-IaiEase(.45f,2.42f,V.Distance(wheelBody.position,galeHand.position)):0;
  float caught=wheelCatch>0?IaiEase(0,.19f,wheelCatch):0;
  float take=Max(incoming,caught);
  float yieldArm=wheelCatch>0?Sin(PI*Clamp01(1-wheelCatch/WheelCatchTime)):0;
  V f=hero.forward,r=hero.right;
  if(throwing){
   V left=galeFootL.position,right=galeFootR.position;
   Q lRot=galeFootL.rotation,rRot=galeFootR.rotation;
   float advance=IaiEase(-.16f,-.022f,beat)*(1-ease);
   left+=f*(.106f*advance)+V.up*(.046f*Sin(PI*advance));
   right+=r*(.063f*pose);
   galeHip.position+=(f*Lerp(-.052f,.105f,cast)-V.up*(.072f+.033f*cast))*pose;
   float turn=(39-65*cast-17*across)*pose;
   galeSpine.rotation=Q.AngleAxis(turn*.64f,V.up)*Q.AngleAxis((6+13*cast)*pose,r)*galeSpine.rotation;
   galeChest.rotation=Q.AngleAxis(turn*.36f,V.up)*galeChest.rotation;
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,left,f-r*.25f);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,right,f+r*.35f);
   galeFootL.rotation=lRot;galeFootR.rotation=rRot;
   V counter=V.Lerp(new V(-.19f,.24f,.48f),new V(-.51f,.16f,-.20f),cast);
   SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,
    V.Lerp(galeLeftHand.position,galeHip.position+hero.TransformDirection(counter),pose),-r-V.up*.41f);
  }
  V ready=new V(.422f,-.045f,.116f);
  V wrist=V.Lerp(new V(.49f,.29f,-.348f),new V(.018f,.17f,.655f),cast);
  wrist+=V.right*(.319f*Sin(PI*cast));
  wrist=V.Lerp(wrist,new V(-.363f,.14f,.342f),across);
  wrist=V.Lerp(ready,wrist,pose);
  // Open the palm before arrival. Absorb the weight back towards the hip.
  V receive=new V(.275f+.105f*yieldArm,.147f-.124f*yieldArm,.487f-.212f*yieldArm);
  wrist=V.Lerp(wrist,receive,take);
  float bank=Lerp(-72,Lerp(-31,9,cast),pose);
  float yaw=Lerp(14,63-65*cast-48*across,pose);
  bank=Lerp(bank,-11-19*yieldArm,take);yaw=Lerp(yaw,7,take);
  wheelPalm=hero.rotation*Q.AngleAxis(yaw,V.up)*Q.AngleAxis(bank,V.forward)*Q.LookRotation(V.up,V.right);
  if(!wheelFlying||throwing||take>0){
   Q hand=wheelPalm*Q.FromToRotation(V.forward,V.up)*Q.Inverse(weaponGrip.localRotation);
   V goal=ReachWheel(wrist)-hand*weaponGrip.localPosition;
   float weight=wheelFlying?Max(pose,take):1;
   SolveGaleLimb(galeUpper,galeFore,galeHand,V.Lerp(galeHand.position,goal,weight),r*.77f-V.up*.69f-f*.18f);
   galeHand.rotation=Q.Slerp(galeHand.rotation,hand,weight);
  }
  if(!wheelFlying)SeatWheel();
  wheelMetal.SetFloat("_Light",(.09f+(wheelFlying?.42f+.48f*wheelPower:WheelCharge*.83f)+caught*.33f)*(ReducedWeaponFx?.38f:1));
 }
}
