using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Pass {
 // All times measured from release. A beat owns its step, pose peak, air sound
 // and contact ledger. Returning to guard never opens another damage window.
 readonly struct LanceBeat {
  public readonly float peak,reach,stride;
  public readonly int cut;
  public readonly bool sweep,finish;
  public LanceBeat(float t,float step,int sound,bool arc=false,bool beam=false){
   peak=t;stride=step;cut=sound;sweep=arc;finish=beam;
   reach=arc?.124f:beam?.144f:sound==3?.139f:.094f;
  }
  public float Start=>peak-reach;
  public float End=>peak+(sweep?.135f:.022f);
  public float Plant(float t)=>IaiEase(Start-.041f,peak-.011f,t);
 }
 static readonly LanceBeat[][] spearMoves={
  new[]{new LanceBeat(.173f,.32f,1)},
  new[]{new LanceBeat(.23f,0,2,true)},
  new[]{new LanceBeat(.262f,.53f,3)},
  new[]{new LanceBeat(.15f,.61f,1),new LanceBeat(.35f,.58f,2),new LanceBeat(.55f,.62f,1),
        new LanceBeat(.828f,0,2,true),new LanceBeat(1.322f,.52f,3,false,true)}
 };
 const float SpearThreshold=.265f,SpearFull=1.04f,SpearLength=2.15f;
 readonly HashSet<Mob> spearHits=new();
 bool spearHolding,spearBlocked;
 float spearRelease,spearPower,spearWindow,spearHeight;
 int spearMove,spearNext,spearHitIndex;
 V spearPreviousTip,spearPreviousHand,spearAxis,spearAim;
 Q spearTurn;
 LanceBeat[] SpearBeats=>spearMoves[spearMove];
 float SpearTime=>current.t-spearRelease;
 float SpearEnd=>spearMove==0?.394f:spearMove==1?.534f:spearMove==2?.59f:1.736f;
 float SpearCharge=>act==Act.Spear&&spearHolding?InverseLerp(.05f,SpearFull,current.t):0;
 void RequestSpear(){
  if(Flying||!CanCarryWheel)return;
  if(act!=Act.Spear)attackRequest=.21f;
  else if(!spearHolding&&SpearTime>=SpearEnd-.31f)attackRequest=SpearEnd-SpearTime+.12f;
 }
 void CancelSpearHold(){
  attackRequest=0;iaiMouse=false;
  if(act==Act.Spear&&spearHolding)Play(Act.Idle,.08f);
  spearHolding=false;
 }
 void ResetSpear(){
  CancelSpearHold();
  if(act==Act.Spear)Play(Act.Idle,.08f);
  spearWindow=0;spearHits.Clear();attackFinger=-1;touchHeld=false;
  ClearSpearLight();ClearIaiLight();
 }
 void PrepareSpear(float dt,bool held,V direction){
  spearWindow=Max(0,spearWindow-dt);
  if(act!=Act.Spear){spearHolding=false;return;}
  if(rollRequest>0&&cool<=0||spearHolding&&jumpRequest>0){
   attackRequest=spearWindow=0;spearHolding=false;Play(Act.Idle,.065f);return;
  }
  if(spearHolding){
   if(direction.sqrMagnitude>.035f)spearAim=Flat(direction).normalized;
   Face(spearAim,dt);
   if(!held)CommitSpear(current.t);
  }else if(SpearTime>=SpearEnd){
   spearNext=spearMove<2?spearMove+1:0;spearWindow=.43f;
   Play(Act.Guard,.09f);
  }
 }
 void BeginSpear(V direction,Mob target,bool held){
  if(!Ready||!CanCarryWheel||page!=0||inspect||AtFishingSpot||hp<=0)return;
  bool manual=attackRequest>0;
  if(!manual&&(!autoFight||target==null||safeJump>0||walking!=null||held))return;
  V aim=Flat(direction);
  if(target!=null&&(!manual||aim.sqrMagnitude<.035f))aim=Flat(target.obj.position-hero.position);
  spearAim=aim.sqrMagnitude>.001f?aim.normalized:hero.forward;
  if(walking!=null)Halt();
  velocity=V.zero;attackRequest=counterTime=0;stance=1.25f;chain=impacts=0;
  spearMove=spearWindow>0?spearNext:0;spearWindow=0;
  spearHolding=manual&&held;spearPower=spearRelease=0;spearHeight=.91f;
  spearBlocked=false;spearHitIndex=-1;spearHits.Clear();
  Play(Act.Spear,.068f);
  if(!spearHolding)CommitSpear(0);
 }
 void CommitSpear(float hold){
  spearRelease=hold;spearHolding=false;spearTurn=hero.rotation;
  if(hold>=SpearThreshold){spearMove=3;spearPower=InverseLerp(SpearThreshold,SpearFull,hold);}
  float best=float.MaxValue;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   V d=m.obj.position-hero.position;
   float z=V.Dot(d,spearAim);
   if(z<=0||z>=best||z>5||Abs(V.Dot(d,V.Cross(V.up,spearAim)))>IaiBody(m)+.22f||!IaiClear(hero.position,m.obj.position))continue;
   best=z;spearHeight=Clamp(WeaponBodyAxis(m,m.obj.position,hero.position.y+.91f).y-hero.position.y,.57f,1.09f);
  }
  spearPreviousTip=SpearTip;spearPreviousHand=spearFront;
 }
 void StepSpear(float before,float after){
  if(spearHolding)return;
  float t=after-spearRelease;
  if(t<.086f)hero.rotation=Q.Slerp(spearTurn,Q.LookRotation(spearAim),IaiEase(0,.065f,t));
  if(spearBlocked)return;
  foreach(var b in SpearBeats){
   float stride=b.stride*(b.Plant(t)-b.Plant(before-spearRelease));
   if(stride<=.00001f)continue;
   V start=hero.position;
   foreach(var m in ActiveEnemies){
    if(!IaiTarget(m))continue;
    V d=m.obj.position-start;float z=V.Dot(d,spearAim);
    if(z<=0||Abs(d.y)>1.45f||Abs(V.Dot(d,V.Cross(V.up,spearAim)))>IaiBody(m)+.25f)continue;
    stride=Min(stride,Max(0,z-Max(1.06f,GaleStop(m))));
   }
   if(stride<=0)continue;
   float limited=IaiLimit(start,spearAim,stride);
   if(limited>0)TravelBy(spearAim*limited);
   if(limited+.0001f<stride||V.Dot(hero.position-start,spearAim)+.001f<limited)spearBlocked=true;
  }
 }
 void TickSpear(float dt,float before,bool simulate){
  if(!simulate||page!=0||inspect)return;
  iaiDelta+=dt;AgeSpearLight(dt);
  if(act!=Act.Spear||hp<=0)return;
  if(spearHolding){
   if(before<SpearThreshold&&current.t>=SpearThreshold)Cue(18);
   return;
  }
  float t=SpearTime;
  V tip=SpearTip;
  for(int i=0;i<SpearBeats.Length;i++){
   var b=SpearBeats[i];
   if(t<b.Start||before-spearRelease>b.End)continue;
   if(spearHitIndex!=i){
    spearHits.Clear();spearHitIndex=i;spearTrailId++;
    BladeSound(b.cut,false,false);
   }
   spearAxis=b.sweep?(tip-spearPreviousTip).normalized:spearBody.forward;
   // Interpolate both ends of the exposed shaft, including between render frames.
   int slices=Clamp(CeilToInt((tip-spearPreviousTip).magnitude/.073f),1,16);
   for(int k=1;k<=slices;k++){
    float u=(float)k/slices;
    V a=V.Lerp(spearPreviousHand,spearFront,u),p=V.Lerp(spearPreviousTip,tip,u);
    TraceSpear(a,p,b,.058f);
   }
   AddSpearTrail(tip,b);
   if(b.finish&&before-spearRelease<b.peak&&t>=b.peak){
    float range=IaiLimit(tip,spearAim,4.4f+2.25f*spearPower);
    if(range>0&&IaiClear(hero.position,tip)){
     spearRayStart=tip;spearRayEnd=tip+spearAim*range;spearRayAge=0;
     Cue(9);TraceSpear(tip,spearRayEnd,b,.135f);
    }
   }
  }
  spearPreviousHand=spearFront;spearPreviousTip=tip;
 }
 void TraceSpear(V from,V to,LanceBeat beat,float radius){
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||spearHits.Contains(m)||!IaiContact(m,from,to,radius,out V point))continue;
   if(!IaiClear(hero.position,point)||!IaiClear(hero.position,m.obj.position)||!IaiClear(from,point))continue;
   // Resolve the entry surface instead of spawning sparks in the middle of a mob.
   V direction=(to-from).normalized;
   float gap=(WeaponBodyAxis(m,m.obj.position,point.y)-point).sqrMagnitude;
   point-=direction*Min(V.Distance(from,point),Sqrt(Max(0,IaiBody(m)*IaiBody(m)-gap)));
   bool armor=HammerArmored(m);
   if(spearHits.Count==0){
    BladeSound(armor?0:beat.cut,false,true);
    freeze=Max(freeze,beat.finish?.074f:beat.cut==3?.053f:beat.sweep?.031f:.023f);
    if(!ReducedWeaponFx)kick=Max(kick,beat.finish?.067f:beat.cut==3?.042f:.013f);
    SpearShock(point,beat);
   }
   spearHits.Add(m);
   if(armor){
    if(QuarryGuardian(m))GuardianArmoredHit(m,beat.cut,point);
    else{
     if(trial==4&&crabMove==CrabMove.Stuck&&++shellHits>=3)BreakShell(m);
     EmitImpact(m,beat.cut,true,point);
    }
    continue;
   }
   int damage=beat.finish?3+RoundToInt(2*spearPower):beat.cut==3?3:beat.sweep?2:1;
   m.lastDamage=Min(m.hp,damage+(m.exposed?1:0));m.hp-=m.lastDamage;
   m.lastImpact=beat.cut;m.flash=.49f;Tint(m,1);
   if(QuarryGuardian(m))GuardianHealth(m);
   EmitImpact(m,beat.cut,false,point);
   V dir=Flat(m.obj.position-hero.position).normalized;
   if(m.hp<=0)FinishSwordKill(m,dir);
   else if(!HammerBoss(m)&&m.statueRig==null){
    m.stun=Max(m.stun,beat.cut==3?.32f:.125f);
    if(beat.cut==3)SkillPush(m,dir,IaiLimit(m.obj.position,dir,beat.finish?.56f:.39f));
   }
  }
 }
}
