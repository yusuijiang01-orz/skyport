using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Authored full-body key poses on the actual hero skeleton, not the Combo
// animation. Plant the lead foot as the physical stride reaches contact.
public partial class Pass {
 struct SkillPoseFrame {
  public float t,spinePitch,torsoYaw,hipDrop,hipForward,lean;
  public V rightHand,leftHand,sword,footL,footR;
  public SkillPoseFrame(float t,float pitch,float yaw,float drop,float shift,float lean,V rh,V lh,V sword,V fl,V fr){
   this.t=t;spinePitch=pitch;torsoYaw=yaw;hipDrop=drop;hipForward=shift;this.lean=lean;rightHand=rh;leftHand=lh;this.sword=sword;footL=fl;footR=fr;
  }
 }
 // Hand targets measured relative to shoulder in combined character axes
 // (right, up, forward), as a fraction of the real two-bone limb length.
 // Sword stores (yaw in degrees, elevation in degrees, roll in degrees).
 static readonly SkillPoseFrame[] tideFrames={
  new SkillPoseFrame(0,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero),
  new SkillPoseFrame(.16f,-9,24,.095f,-.06f,8,new V(.71f,.31f,-.16f),new V(-.30f,-.14f,.62f),new V(104,67,-17),new V(-.10f,.07f,.15f),new V(.08f,0,-.20f)),
  new SkillPoseFrame(.31f,-17,46,.19f,-.095f,12,new V(.70f,.43f,-.21f),new V(-.33f,-.10f,.69f),new V(132,54,-20),new V(-.14f,.15f,.34f),new V(.09f,0,-.36f)),
  new SkillPoseFrame(.39f,10,9,.12f,.075f,5,new V(.53f,.08f,.68f),new V(-.40f,-.20f,.42f),new V(34,18,10),new V(-.15f,.035f,.31f),new V(.08f,.12f,-.26f)),
  new SkillPoseFrame(TideSkillRules.Contact,23,-34,.17f,.12f,-9,new V(-.19f,-.31f,.90f),new V(-.42f,-.26f,-.25f),new V(-6,-12,21),new V(-.14f,0,.20f),new V(.09f,.10f,-.10f)),
  new SkillPoseFrame(.503f,27,-51,.13f,.12f,-9,new V(-.55f,-.40f,.47f),new V(-.40f,-.38f,-.30f),new V(-98,-27,24),new V(-.12f,0,.12f),new V(.07f,0,.04f)),
  new SkillPoseFrame(.73f,9,-19,.075f,.025f,-3,new V(-.25f,-.57f,.54f),new V(-.38f,-.30f,.08f),new V(-52,-14,10),new V(-.07f,0,.03f),new V(.06f,0,.02f)),
  new SkillPoseFrame(.96f,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero),
  new SkillPoseFrame(TideSkillRules.Duration,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero)
 };
 void PoseTide(float time,float weight)=>ApplySkillPose(tideFrames,time,weight,.12f,.81f,.29f);
 void ApplySkillPose(SkillPoseFrame[] frames,float time,float weight,float easeIn,float easeOutStart,float easeOutLength){
  if(weight<.001f||galeHip==null||galeUpper==null||galeFore==null||galeHand==null||galeSpine==null)return;
  int k=0;while(k<frames.Length-2&&time>frames[k+1].t)k++;
  var a=frames[k];var b=frames[k+1];float s=SmoothStep(0,1,Clamp01((time-a.t)/(b.t-a.t)));
  // Ease at clip boundaries and fade naturally during interrupts.
  float amount=weight*SmoothStep(0,1,Clamp01(time/easeIn))*SmoothStep(1,0,Clamp01((time-easeOutStart)/easeOutLength));
  if(amount<.001f)return;
  V forward=hero.forward,right=hero.right,up=hero.up;
  V Space(V v)=>right*v.x+up*v.y+forward*v.z;
  void Turn(Transform tr,V axis,float degrees){if(tr!=null)tr.rotation=Quaternion.AngleAxis(degrees*amount,axis)*tr.rotation;}
  V footL=galeFootL!=null?galeFootL.position:V.zero,footR=galeFootR!=null?galeFootR.position:V.zero;
  Quaternion rotL=galeFootL!=null?galeFootL.rotation:Quaternion.identity,rotR=galeFootR!=null?galeFootR.rotation:Quaternion.identity;
  galeHip.position+=amount*(-up*Lerp(a.hipDrop,b.hipDrop,s)+forward*Lerp(a.hipForward,b.hipForward,s));
  float lead=undertow&&frames==undertowFrames?0:Clamp(b.torsoYaw-a.torsoYaw,-40,40)*.28f*Sin(PI*s);
  Turn(galeHip,up,Lerp(a.torsoYaw,b.torsoYaw,s)*.29f+lead);
  Turn(galeSpine,right,Lerp(a.spinePitch,b.spinePitch,s));
  Turn(galeSpine,forward,Lerp(a.lean,b.lean,s));
  Turn(galeChest,up,Lerp(a.torsoYaw,b.torsoYaw,s)*.71f-lead);
  if(galeFootL!=null&&galeFootR!=null){
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,footL+Space(V.Lerp(a.footL,b.footL,s))*amount,forward);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,footR+Space(V.Lerp(a.footR,b.footR,s))*amount,forward);
   galeFootL.rotation=rotL;galeFootR.rotation=rotR;
  }
  void Arm(Transform shoulder,Transform elbow,Transform hand,V target,V pole){
   if(shoulder==null||elbow==null||hand==null)return;
   float reach=V.Distance(shoulder.position,elbow.position)+V.Distance(elbow.position,hand.position);
   SolveGaleLimb(shoulder,elbow,hand,V.Lerp(hand.position,shoulder.position+Space(target)*reach,amount),pole);
  }
  Arm(galeUpper,galeFore,galeHand,V.Lerp(a.rightHand,b.rightHand,s),right-up*.40f);
  Arm(galeLeftUpper,galeLeftFore,galeLeftHand,V.Lerp(a.leftHand,b.leftHand,s),-right-up*.55f);
  if(weaponGrip!=null){
   V angles=V.Lerp(a.sword,b.sword,s);float az=angles.x*Deg2Rad,el=angles.y*Deg2Rad;
   V direction=Space(new V(Sin(az)*Cos(el),Sin(el),Cos(az)*Cos(el))).normalized;
   var desired=Quaternion.AngleAxis(angles.z,direction)*Quaternion.FromToRotation(weaponGrip.forward,direction)*galeHand.rotation;
   galeHand.rotation=Quaternion.Slerp(galeHand.rotation,desired,amount);
  }
 }
}
