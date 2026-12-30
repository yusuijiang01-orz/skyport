using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 const float WheelTap=.295f,WheelThreshold=.32f,WheelFull=1.1f,WheelCatchTime=.238f;
 const float MoonwheelRadius=.318f;
 bool wheelHeld,wheelReleased,wheelFlying,wheelReturning;
 float wheelRelease,wheelPower,wheelCatch,wheelClock,wheelHitSound,wheelRecovering;
 bool WheelBusy=>act==Act.Wheel||wheelFlying||wheelCatch>0;
 float WheelCharge=>act!=Act.Wheel||wheelReleased?0:
  wheelHeld?Clamp01((current.t-.1f)/(WheelFull-.1f)):wheelPower;
 readonly HashSet<Mob> wheelOutHits=new HashSet<Mob>(),wheelInHits=new HashSet<Mob>();
 void CancelWheelWindup(){
  attackRequest=0;wheelHeld=false;iaiMouse=false;
  if(act==Act.Wheel&&!wheelReleased)Play(Act.Idle,.08f);
 }
 void ResetWheel(){
  if(act==Act.Wheel)Play(Act.Idle,.08f);
  wheelFlying=wheelReturning=wheelReleased=wheelHeld=iaiMouse=touchHeld=false;
  attackRequest=wheelCatch=wheelPower=wheelHitSound=wheelRecovering=0;attackFinger=-1;
  wheelOutHits.Clear();wheelInHits.Clear();
  wheelGripAdjustment=V.zero;ClearWheelLight();ClearIaiLight();
  if(wheelBody&&weaponGrip)SeatWheel();
 }
 void BeginWheel(V direction,Mob target,bool held){
  if(WheelBusy||!Ready||!CarryWheel||page!=0||inspect||AtFishingSpot||hp<=0)return;
  bool manual=attackRequest>0;
  if(!manual&&(!autoFight||target==null||safeJump>0||walking!=null||held))return;
  V aim=Flat(direction);
  if(target!=null&&(!manual||aim.sqrMagnitude<.035f))aim=Flat(target.obj.position-hero.position);
  if(aim.sqrMagnitude>.001f)hero.rotation=Quaternion.LookRotation(aim);
  if(walking!=null)Halt();
  velocity=V.zero;attackRequest=counterTime=stance=0;chain=impacts=0;
  wheelHeld=manual&&held;wheelReleased=false;wheelPower=0;
  wheelRelease=wheelHeld?float.PositiveInfinity:WheelTap;
  Play(Act.Wheel,.078f);
 }
 void PrepareWheel(float dt,bool held,V direction){
  if(act!=Act.Wheel)return;
  float t=current.t;
  if(wheelReleased){
   if(t>=wheelRelease+.207f)Play(Act.Idle,.085f);
   return;
  }
  if(rollRequest>0||jumpRequest>0){CancelWheelWindup();return;}
  if(!wheelHeld)return;
  if(direction.sqrMagnitude>.025f)Face(direction,dt);
  if(held)return;
  wheelHeld=false;
  // No auto-release at full charge. The committed forward swing locks aim.
  wheelPower=t<WheelThreshold?0:Lerp(.48f,1,InverseLerp(WheelThreshold,WheelFull,t));
  wheelRelease=Max(WheelTap,t+.155f);
 }
 void TickWheel(float dt,float before,bool simulate){
  if(!simulate||page!=0||inspect)return;
  wheelClock+=dt;iaiDelta+=dt;
  wheelHitSound=Max(0,wheelHitSound-dt);
  wheelRecovering=Max(0,wheelRecovering-dt);
  wheelCatch=Max(0,wheelCatch-dt);
  if(hp<=0){if(WheelBusy)ResetWheel();return;}
  if(act==Act.Wheel&&!wheelReleased){
   if(wheelHeld&&before<WheelThreshold&&current.t>=WheelThreshold)Cue(18);
   if(current.t<wheelRelease)return;
   wheelReleased=true;
   LaunchWheel();
   dt=current.t-wheelRelease;
  }
  if(wheelFlying&&dt>0)FlyWheel(dt);
 }
 // Test the tilted cutting rim against the enemy's upright capsule, so
 // an airborne return cannot cut a short enemy underneath the blade.
 static bool WheelEdge(Mob m,V foot,V hub,V plane,V tangent,out V contact){
  V axis=WeaponBodyAxis(m,foot,hub.y);
  V radial=V.ProjectOnPlane(axis-hub,plane);
  if(radial.sqrMagnitude<.000001f)radial=V.ProjectOnPlane(tangent,plane);
  contact=hub+radial.normalized*MoonwheelRadius;
  float body=IaiBody(m);
  return (contact-WeaponBodyAxis(m,foot,contact.y)).sqrMagnitude<=body*body;
 }
 // Reject distant capsules with the shared swept test, then resolve the
 // first actual rim contact within the accepted segment for hit sparks.
 void WheelCuts(V a,V b){
  var visited=wheelReturning?wheelInHits:wheelOutHits;
  V move=b-a,plane=wheelBody.forward;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||visited.Contains(m)||!IaiContact(m,a,b,MoonwheelRadius,out var near))continue;
   V center=m.obj.position;
   if(!WheelEdge(m,center,a,plane,move,out V point)){
    if(!WheelEdge(m,center,near,plane,move,out point)){
     if(!WheelEdge(m,center,b,plane,move,out point))continue;
     near=b;
    }
    V low=a;
    for(int i=0;i<4;i++){
     V mid=(low+near)*.5f;
     if(WheelEdge(m,center,mid,plane,move,out var at)){near=mid;point=at;}
     else low=mid;
    }
   }else near=a;
   if(!IaiClear(near,center)||!IaiClear(near,point))continue;
   visited.Add(m);
   WheelContact(m,point,Flat(move).normalized);
  }
 }
 void WheelContact(Mob m,V point,V direction){
  bool arc=wheelPower>0;
  int stage=arc?2:1;
  WheelShards(point,direction);
  if(HammerArmored(m)){
   if(QuarryGuardian(m))GuardianArmoredHit(m,1,point);
   else{
    if(trial==4&&crabMove==CrabMove.Stuck&&++shellHits>=3)BreakShell(m);
    EmitImpact(m,stage,true,point);
   }
   return;
  }
  int damage=(arc?(wheelPower>=1?3:2):1)+(m.exposed?1:0);
  m.lastDamage=Min(damage,m.hp);m.hp-=m.lastDamage;
  m.lastImpact=stage;m.flash=.49f;Tint(m,1);
  if(QuarryGuardian(m))GuardianHealth(m);
  EmitImpact(m,stage,false,point);
  if(wheelHitSound<=0){
   BladeSound(stage,true,true);wheelHitSound=.062f;
   if(!ReducedWeaponFx)kick=Max(kick,arc?.022f:.011f);
  }
  if(m.hp==0)FinishSwordKill(m,direction);
  else if(!HammerBoss(m)&&m.windup<=0)m.stun=Max(m.stun,arc?.165f:.082f);
 }
}
