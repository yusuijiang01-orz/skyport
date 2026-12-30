using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Pass {
 Transform hammer;
 Material hammerMetal;
 static readonly V hammerEye=new V(0,0,.846f);
 // Lowest lip of the leading drum, measured from the rear grip in model.py.
 static readonly V hammerToe=new V(0,-.32f,1.01f);
 bool CarryHammer=>UsingHammer&&!FishingActive&&!WorkingHere&&carried==null&&!ParkRiding&&!FerryAloft&&!PrologueActive;
 void BuildHammer(){
  hammerMetal=new Material(Resources.Load<Shader>("HammerMetal"));
  using(var source=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WPN021Mesh").bytes)))
   hammer=WeaponPart(source,"WPN021 · Thunder",hammerMetal);
  if(!hammerIcon)hammerIcon=Resources.Load<Texture2D>(HammerId);
  BuildIaiLight();BuildHammerDebris();
 }
 void ReleaseHammer(){
  if(hammer)Destroy(hammer.GetComponent<MeshFilter>().sharedMesh);
  if(hammerMetal)Destroy(hammerMetal);
  ReleaseHammerDebris();
 }
 // A closed two-hand grip. Project the common haft midpoint into the reach of
 // both wrists, then solve elbows. Neither hand pulls the other off the handle.
 static V HammerGripLimit(Transform upper,Transform fore,Transform hand,V wristOffset,V mid){
  float length=V.Distance(upper.position,fore.position)+V.Distance(fore.position,hand.position)-.003f;
  return upper.position+V.ClampMagnitude(mid+wristOffset-upper.position,length)-wristOffset;
 }
 void PoseHammer(){
  if(!hammer||!CarryHammer||!galeHip)return;
  bool swing=act==Act.Hammer;
  float t=swing?current.t:0;
  float load=IaiEase(0,.165f,t);
  float raise=IaiEase(.10f,.405f,t);
  float drop=IaiEase(.425f,HammerContact,t);
  float drive=drop*drop;
  float recover=IaiEase(.653f,HammerDuration,t);
  float brace=load*(1-recover);
  float liftPose=raise*(1-drop);
  float seated=IaiEase(.545f,.61f,t)*(1-IaiEase(.645f,.765f,t));
  if(swing){
   V left=galeFootL.position,right=galeFootR.position;
   Q lRot=galeFootL.rotation,rRot=galeFootR.rotation;
   float stride=IaiEase(.22f,.55f,t)*(1-recover);
   left+=hero.forward*(.124f*stride)+V.up*(Sin(PI*IaiEase(.22f,.55f,t))*.063f);
   right-=hero.forward*(.074f*brace);
   float sink=(.072f*load-.048f*liftPose+.145f*drop)*(1-recover);
   galeHip.position+=hero.forward*((-.055f*liftPose+.105f*drop)*(1-recover))-V.up*sink;
   float pitch=(10*load-34*liftPose+39*drop)*(1-recover);
   float turn=(-14*load-9*liftPose+25*drop)*(1-recover);
   galeSpine.rotation=Q.AngleAxis(turn,V.up)*Q.AngleAxis(.67f*pitch,hero.right)*galeSpine.rotation;
   galeChest.rotation=Q.AngleAxis(.33f*pitch,hero.right)*galeChest.rotation;
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,left,hero.forward-hero.right*.25f);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,right,hero.forward+hero.right*.24f);
   galeFootL.rotation=lRot;galeFootR.rotation=rRot;
  }
  V hold=new V(.015f,.135f,.305f);
  V mid=V.Lerp(hold,new V(.10f,.095f,.34f),load);
  mid=V.Lerp(mid,new V(.045f,.652f,.109f),raise);
  // The hands lead the head. A short braking interval preserves the ground contact.
  mid=V.Lerp(mid,new V(-.014f,.125f,.501f),IaiEase(.397f,.592f,t));
  mid=V.Lerp(mid,hold,recover);
  mid=galeHip.position+hero.TransformDirection(mid);
  float elevation=Lerp(Lerp(35,19,load),123,raise);
  elevation=Lerp(Lerp(elevation,-29,drive),35,recover);
  float yaw=Lerp(Lerp(-51,-5,load),0,drop);
  yaw=Lerp(yaw,-51,recover);
  float span=Lerp(.265f,.18f,brace);
  Q palm=Q.Inverse(weaponGrip.localRotation);
  Q basis=hero.rotation*Q.Euler(-elevation,yaw,0);
  V rightWrist=V.zero,leftWrist=V.zero;
  Q rotR=Q.identity,rotL=Q.identity;
  for(int pass=0;pass<4;pass++){
   if(seated>0){
    V tip=mid+basis*(hammerToe-V.forward*(span*.5f));
    float rise=mid.y-HammerFloor(tip)-.007f;
    float reach=hammerToe.z-span*.5f;
    float target=Atan2(-hammerToe.y,reach)-Asin(Clamp(rise/Sqrt(reach*reach+hammerToe.y*hammerToe.y),-.98f,.98f));
    basis=hero.rotation*Q.Euler(-Lerp(elevation,Clamp(target*Rad2Deg,-58,-4),seated),yaw,0);
   }
   rotR=basis*palm;
   rotL=basis*Q.AngleAxis(180,V.forward)*palm;
   V separation=basis*V.forward*(span*.5f);
   rightWrist=-separation-rotR*weaponGrip.localPosition;
   leftWrist=separation-rotL*weaponGrip.localPosition;
   mid=HammerGripLimit(galeUpper,galeFore,galeHand,rightWrist,mid);
   mid=HammerGripLimit(galeLeftUpper,galeLeftFore,galeLeftHand,leftWrist,mid);
  }
  SolveGaleLimb(galeUpper,galeFore,galeHand,mid+rightWrist,hero.right-V.up*.48f);
  SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,mid+leftWrist,-hero.right-V.up*.48f);
  galeHand.rotation=rotR;galeLeftHand.rotation=rotL;
  hammer.SetPositionAndRotation(mid-basis*V.forward*(span*.5f),basis);
  hammerMetal.SetFloat("_Charge",(.1f+.82f*raise*(1-recover))*(ReducedWeaponFx?.29f:1));
 }
}
