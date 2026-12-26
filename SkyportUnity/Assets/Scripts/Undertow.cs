using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UndertowRules;

public partial class Pass {
 // Session loadout. Swapping at the shop never mutates a save or resets the slot.
 bool undertow;
 const int UndertowTrailCapacity=18;
 readonly V[] undertowTrail=new V[UndertowTrailCapacity];
 readonly V[] undertowWidths=new V[UndertowTrailCapacity];
 readonly float[] undertowTrailTimes=new float[UndertowTrailCapacity];
 readonly bool[] undertowTrailValid=new bool[UndertowTrailCapacity];
 int undertowTrailCount,undertowTrailCast=-1,undertowClippedSamples,undertowVisibleSegments;

 static readonly SkillPoseFrame[] undertowFrames={
  new SkillPoseFrame(0,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero),
  new SkillPoseFrame(.10f,21,46,.14f,-.04f,12,new V(.46f,-.51f,-.36f),new V(-.18f,-.15f,.72f),new V(121,-27,12),new V(-.11f,.06f,.13f),new V(.12f,0,-.12f)),
  new SkillPoseFrame(U.Start,17,26,.19f,0,9,new V(.89f,-.23f,.26f),new V(-.22f,-.16f,.62f),new V(75,-9,5),new V(-.11f,0,.14f),new V(.13f,0,-.09f)),
  new SkillPoseFrame(.29f,11,-8,.09f,.03f,-5,new V(.92f,-.21f,.28f),new V(-.57f,-.32f,-.41f),new V(75,-4,0),new V(-.03f,0,.08f),new V(.17f,.13f,-.12f)),
  new SkillPoseFrame(.37f,7,-16,.065f,0,-9,new V(.94f,-.17f,.24f),new V(-.61f,-.24f,-.38f),new V(75,0,-5),new V(-.01f,0,0),new V(.15f,.18f,.09f)),
  new SkillPoseFrame(.46f,12,-23,.11f,.02f,-6,new V(.93f,-.19f,.26f),new V(-.41f,-.28f,-.39f),new V(75,4,-7),new V(-.11f,.09f,-.07f),new V(.12f,0,.14f)),
  new SkillPoseFrame(U.End,22,-31,.18f,.06f,-11,new V(.88f,-.18f,.31f),new V(-.19f,-.34f,.45f),new V(75,7,-8),new V(-.17f,0,-.13f),new V(.14f,0,.16f)),
  new SkillPoseFrame(.64f,17,-41,.13f,.03f,-5,new V(-.29f,-.34f,.68f),new V(-.50f,-.29f,.28f),new V(-42,13,-14),new V(-.12f,0,-.09f),new V(.12f,0,.11f)),
  new SkillPoseFrame(.87f,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero)
 };
 void PoseUndertow(float t,float weight){
  if(weight<.001f||galeHip==null)return;
  ApplySkillPose(undertowFrames,t,weight,.07f,.67f,.20f);
  // Rotate the sampled skeleton only. Keep controller heading and camera stable.
  float yaw=-U.Turn(t);
  if(yaw< -180)yaw+=360;
  galeHip.RotateAround(hero.position,hero.up,yaw*weight);
 }
 void UpdateUndertow(float before,float after,bool simulate){
  galeSkill.Commit(before,after);
  if(simulate&&before<U.End&&after>=U.Start){
   foreach(var m in ActiveEnemies){
    if(m.hp<=0||m.down>0||m.lastGale==galeCast)continue;
    V delta=m.obj.position-hero.position,line=Flat(delta);
    float distance=line.magnitude,bearing=V.SignedAngle(galeDirection,line,V.up);
    if(!U.Swept(before,after,bearing,distance,delta.y,GaleStop(m)-.80f))continue;
    if(distance>.15f&&TideWallLimit(hero.position,line/distance,distance)<distance-.15f)continue;
    ResolveSecondSkill(m,distance>.01f?line/distance:galeDirection);
   }
  }
  if(undertowTrailCast!=galeCast){
   undertowTrailCast=galeCast;undertowTrailCount=undertowClippedSamples=undertowVisibleSegments=0;
  }
  if(after<U.Start||after>=U.End+.18f){HideGaleFx();return;}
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
 void PaintUndertowTrail(float t){
  var fx=EnsureSpectacle(ref galeSpectacle,"Second skill actual sword arc");if(fx==null)return;
  fx.Begin();undertowVisibleSegments=0;
  Color edge=Glow(.34f,.20f,.86f,0);
  for(int i=1;i<undertowTrailCount;i++){
   if(!undertowTrailValid[i-1]||!undertowTrailValid[i])continue;
   V a=undertowTrail[i-1],b=undertowTrail[i],w1=undertowWidths[i-1],w2=undertowWidths[i];
   V mid=(a+b)*.5f,wm=(w1+w2)*.5f;
   if(!UndertowVisualReach(mid)||!UndertowVisualReach(mid-wm)||!UndertowVisualReach(mid+wm))continue;
   float aa=Clamp01(1-(t-undertowTrailTimes[i-1])/.205f),ab=Clamp01(1-(t-undertowTrailTimes[i])/.205f);
   if(ab<=0)continue;
   fx.Ribbon(a,b,w1,w2,Glow(.59f,.31f,1,.77f*aa),Glow(.78f,.54f,1,.85f*ab),edge,edge);
   fx.Ribbon(a,b,w1*.25f,w2*.25f,Glow(.82f,.80f,1,aa),Glow(.97f,.95f,1,ab),edge,edge);
   undertowVisibleSegments++;
  }
  fx.End();

 }
}
