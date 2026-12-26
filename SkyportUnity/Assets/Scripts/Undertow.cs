using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UndertowRules;

public partial class Pass {
 // Session loadout. Swapping at the shop never mutates a save or resets the slot.
 bool undertow;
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
  if(after<U.Start||after>=U.End+.12f){HideGaleFx();return;}
  var fx=EnsureSpectacle(ref galeSpectacle,"Second skill sweep");if(fx==null)return;
  fx.Begin();
  V prev=V.zero,oldWidth=V.zero;
  Color edge=Glow(.44f,.17f,1,0),old=edge;
  for(int i=0;i<=24;i++){
   float q=i/24f,t=Max(U.Start,after-(1-q)*.12f);
   V ray=Quaternion.AngleAxis(75-U.Turn(t),V.up)*galeDirection;
   V p=hero.position+ray*1.83f+V.up*(.67f+.38f*U.Turn(t)/360);
   V width=(ray*.17f+V.up*.065f)*q;
   Color core=Glow(.52f+.45f*q,.25f+.67f*q,1,q*Clamp01((U.End+.12f-after)/.12f));
   if(i>0)fx.Ribbon(prev,p,oldWidth,width,old,core,edge,edge);
   prev=p;oldWidth=width;old=core;
  }
  fx.End();
 }
}
