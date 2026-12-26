using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UndertowRules;

public partial class Pass {
 // Session loadout. Swapping at the shop never mutates a save or resets the slot.
 bool undertow;
 const int UndertowTrailCapacity=40;
 readonly V[] undertowTrail=new V[UndertowTrailCapacity];
 readonly V[] undertowWidths=new V[UndertowTrailCapacity];
 readonly float[] undertowTrailTimes=new float[UndertowTrailCapacity];
 readonly bool[] undertowTrailValid=new bool[UndertowTrailCapacity];
 int undertowTrailCount,undertowTrailCast=-1,undertowClippedSamples,undertowVisibleSegments;

 static readonly SkillPoseFrame[] undertowFrames={
  new SkillPoseFrame(0,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero),
  // Rear heel takes the load, front hand sights the cut. The pelvis leads the shoulders.
  new SkillPoseFrame(.065f,12,28,.08f,-.035f,7,new V(.60f,-.32f,-.18f),new V(-.38f,-.38f,.57f),new V(109,-24,12),new V(-.07f,.065f,.12f),new V(.07f,0,-.12f)),
  new SkillPoseFrame(.137f,30,54,.225f,-.08f,15,new V(.61f,-.45f,-.43f),new V(-.08f,-.08f,.86f),new V(139,-22,28),new V(-.15f,0,.21f),new V(.16f,0,-.16f)),
  new SkillPoseFrame(U.Start,25,18,.19f,.045f,11,new V(.94f,-.31f,.16f),new V(-.33f,-.05f,.73f),new V(75,-17,18),new V(-.15f,0,.21f),new V(.16f,.04f,-.17f)),
  new SkillPoseFrame(.245f,16,-7,.12f,.09f,-4,new V(.94f,-.22f,.27f),new V(-.57f,-.26f,-.34f),new V(75,-7,0),new V(-.06f,0,.09f),new V(.18f,.12f,-.16f)),
  new SkillPoseFrame(.325f,9,-16,.075f,.045f,-12,new V(.96f,-.19f,.24f),new V(-.63f,-.25f,-.54f),new V(75,4,-14),new V(.04f,0,.03f),new V(.21f,.19f,-.04f)),
  new SkillPoseFrame(.395f,6,-21,.055f,0,-10,new V(.96f,-.11f,.23f),new V(-.51f,-.15f,-.46f),new V(75,12,-17),new V(-.025f,.04f,-.04f),new V(.14f,.06f,.13f)),
  new SkillPoseFrame(.48f,18,-29,.16f,.075f,-5,new V(.94f,-.26f,.27f),new V(-.32f,-.22f,.28f),new V(75,-4,-5),new V(-.17f,.13f,-.18f),new V(.14f,0,.16f)),
  new SkillPoseFrame(U.End,29,-37,.235f,.11f,-13,new V(.89f,-.32f,.31f),new V(-.24f,-.21f,.54f),new V(75,-16,2),new V(-.20f,0,-.18f),new V(.14f,0,.16f)),
  new SkillPoseFrame(.615f,25,-52,.19f,.10f,-14,new V(-.33f,-.45f,.65f),new V(-.53f,-.28f,.24f),new V(-48,-11,-24),new V(-.20f,0,-.18f),new V(.14f,0,.16f)),
  new SkillPoseFrame(.71f,12,-24,.10f,.03f,-6,new V(-.14f,-.32f,.58f),new V(-.36f,-.23f,.43f),new V(-30,42,-12),new V(-.08f,.07f,-.04f),new V(.10f,0,.09f)),
  new SkillPoseFrame(.87f,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero)
 };
 static float SpinEase(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
 void PoseUndertow(float t,float weight){
  if(weight<.001f||galeHip==null)return;
  ApplySkillPose(undertowFrames,t,weight,.055f,.71f,.16f);
  float turn=U.Turn(t);
  galeHip.RotateAround(hero.position,hero.up,Mathf.DeltaAngle(0,-turn)*weight);
  // Drive first from the rear leg, pivot on the lead sole, then brake on the other foot.
  // The extra pelvic lead is unwound at the spine so the blade retains its attack bearing.
  float lead=weight*(-16*SpinEase(t,.12f,.19f)+16*SpinEase(t,.24f,.33f)+12*SpinEase(t,.39f,.50f)-12*SpinEase(t,.55f,.68f));
  galeHip.rotation=Quaternion.AngleAxis(lead,hero.up)*galeHip.rotation;
  galeSpine.rotation=Quaternion.AngleAxis(-lead,hero.up)*galeSpine.rotation;
  float transfer=SpinEase(t,.12f,.22f)-SpinEase(t,.36f,.48f);
  galeHip.position+=weight*hero.right*(.06f*SpinEase(t,0,.12f)-.115f*transfer+.04f*SpinEase(t,.44f,.54f))*(1-SpinEase(t,.59f,.78f));
  if(!naturalMine||act!=Act.GaleSkill)return;
  void Support(Transform thigh,Transform shin,Transform foot,bool left){
   if(foot==null)return;
   float plant=left?SpinEase(t,.07f,.13f)*(1-SpinEase(t,.34f,.4f))+SpinEase(t,.49f,.54f)*(1-SpinEase(t,.61f,.70f)):
    1-SpinEase(t,.14f,.20f)+SpinEase(t,.37f,.44f)*(1-SpinEase(t,.69f,.83f));
   if(plant<=0||!MineSoleSupport(foot,V.zero,out _,out float gap))return;
   Quaternion rot=foot.rotation;
   V target=foot.position-hero.up*Clamp(gap,-.12f,.16f)*plant*weight;
   SolveGaleLimb(thigh,shin,foot,target,Quaternion.AngleAxis(-turn,hero.up)*hero.forward);
   foot.rotation=rot;
  }
  Support(galeThighL,galeShinL,galeFootL,true);
  Support(galeThighR,galeShinR,galeFootR,false);
 }
 void UpdateUndertow(float before,float after,bool simulate){
  if(undertowTrailCast!=galeCast){
   undertowTrailCast=galeCast;undertowTrailCount=undertowClippedSamples=undertowVisibleSegments=spinContacts=0;
  }
  if(galeSkill.Commit(before,after))Cue(9);
  if(simulate&&before<U.End&&after>=U.Start){
   foreach(var m in ActiveEnemies){
    if(m.hp<=0||m.down>0||m.lastGale==galeCast)continue;
    V delta=m.obj.position-hero.position,line=Flat(delta);
    float distance=line.magnitude,bearing=V.SignedAngle(galeDirection,line,V.up);
    if(!U.Swept(before,after,bearing,distance,delta.y,GaleStop(m)-.80f))continue;
    if(distance>.15f&&TideWallLimit(hero.position,line/distance,distance)<distance-.15f)continue;
    ResolveSecondSkill(m,distance>.01f?line/distance:galeDirection);
    if(m.lastDamage>0&&spinContacts<spinBursts.Length)
     spinBursts[spinContacts++]=new SpinBurst{p=m.obj.position+V.up*(m.bossRig!=null?.95f:.53f),t=after,n=line.normalized};
   }
  }
  if(after<U.Start){PaintSpinLoad(after);return;}
  if(after>=.84f){HideGaleFx();return;}
  // The ribbon comes from the rendered sword's actual world-space positions,
  // not a body orbit or a hypothetical full-radius ring through cave walls.
  if(before<U.End&&blade!=null)SampleUndertowTrail(after);
  PaintUndertowTrail(after);
 }
 bool UndertowVisualReach(V p){
  V delta=Flat(p-hero.position);float d=delta.magnitude;
  return SkillVisualWalkable(p)&&(d<.10f||TideWallLimit(hero.position,delta/d,d)>=d-.065f);
 }
 void SampleUndertowTrail(float t){
  V p=blade.TransformPoint(new V(0,0,1.04f)),inner=blade.TransformPoint(new V(0,0,.32f));
  V radial=Flat(p-hero.position);float d=radial.magnitude;bool valid=d>.08f;
  if(valid){
   V dir=radial/d;float limit=TideWallLimit(hero.position,dir,d);
   if(limit<d-.02f){undertowClippedSamples++;p-=dir*(d-limit);}
   valid=limit>.10f&&SkillVisualWalkable(p);
  }
  V w=(p-inner)*.20f+V.up*.055f;
  if(valid){
   for(int k=0;k<4&&(!UndertowVisualReach(p-w)||!UndertowVisualReach(p+w));k++)w*=.50f;
   valid=UndertowVisualReach(p-w)&&UndertowVisualReach(p+w);
  }
  if(undertowTrailCount>0&&valid&&undertowTrailValid[undertowTrailCount-1]&&V.Distance(p,undertowTrail[undertowTrailCount-1])<.025f)return;
  if(undertowTrailCount>=UndertowTrailCapacity){
   for(int i=1;i<UndertowTrailCapacity;i++){
    undertowTrail[i-1]=undertowTrail[i];undertowWidths[i-1]=undertowWidths[i];undertowTrailTimes[i-1]=undertowTrailTimes[i];undertowTrailValid[i-1]=undertowTrailValid[i];
   }
   undertowTrailCount--;
  }
  int n=undertowTrailCount++;undertowTrail[n]=p;undertowWidths[n]=w;undertowTrailTimes[n]=Min(t,U.End);undertowTrailValid[n]=valid;
 }
 }
