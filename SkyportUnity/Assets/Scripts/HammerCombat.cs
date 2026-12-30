using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 const float HammerDuration=.82f,HammerContact=.61f,HammerHold=.055f,HammerInterval=1.18f;
 const float HammerCore=1.16f,HammerWave=3.45f,HammerLink=4.15f,HammerVerdict=1.46f;
 const int HammerMax=8,HammerBranches=2,HammerThreshold=3;
 float hammerCooldown,hammerClock;
 bool hammerLanded;
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern int HarborThunderWeather();
#endif
 bool HammerRain(){
  if(InQuarry||Inside||InParkHouse)return false;
#if UNITY_WEBGL && !UNITY_EDITOR
  int weather=HarborThunderWeather();
  if(weather>=0)return weather==1;
#endif
  return Shader.GetGlobalFloat("_RainIntensity")>.01f;
 }
 float HammerFloor(V p){
  if(ContinuousMine)return MineGroundWorld(p);
  if(InQuarry)return QuarryCenter.y;
  if(CapitalExploring){
   V v=p-CapitalOrigin;
   if(capitalGrid!=null&&capitalGrid.TryHeight(v.x,v.z,out float y))return CapitalOrigin.y+y;
   return hero.position.y;
  }
  return Floor(p.x,p.z);
 }
 V HammerSurface(V p,float up=.023f){p.y=HammerFloor(p)+up;return p;}
 float HammerMoisture(Mob m,bool rain){
  if(rain||m.wetUntil>time)return 1;
  V p=m.obj.position;
  if(ContinuousMine){
   float z=p.z-MineOrigin.z;
   // The lower galleries use wetBed except the wooden gulf span.
   return Below&&wetBed&&z>=DeepCourse.Start&&z<281&&
    (z<DeepCourse.Gates[2]||z>DeepCourse.Gates[3])&&m.air<.16f?.55f:0;
  }
  if(InQuarry||CapitalExploring)return 0;
  if(FishingWater(p.x,p.z,out float waterline)&&p.y<=waterline+.21f)return 1;
  // The existing outdoor Dew swarm changes composition on toxic mutation.
  return m.kind==0&&!toxic?.65f:0;
 }
 bool HammerBoss(Mob m)=>QuarryGuardian(m)||m.bossRig!=null||m.maxHp>5&&(TrialBoss||depthHall==4);
 bool HammerArmored(Mob m)=>QuarryGuardian(m)&&step==0||
  m.maxHp>5&&TrialBoss&&step<(trial==7||trial==9?3:1);
 void CancelHammerSwing(){
  if(act==Act.Hammer)Play(Act.Idle,.075f);
  attackRequest=0;hammerLanded=false;attackFinger=-1;touchHeld=false;
 }
 void ResetWeaponMotion(){
  if(UsingSpear)ResetSpear();
  if(UsingPhoton)ResetPhoton();
  if(UsingWheel)ResetWheel();
  if(UsingHammer)CancelHammerSwing();
  ResetIai();ClearHammerBursts();
 }
 void BeginHammer(Vector2 axis,V direction,Mob target){
  if(!Ready||hammerCooldown>0||!CarryHammer||page!=0||inspect||bucketMenu||AtFishingSpot)return;
  bool counter=attackRequest>0&&CounterReady(axis);
  V aim=Flat(direction);
  if(counter)aim=Flat(counterTarget.obj.position-hero.position);
  else if(target!=null&&(aim.sqrMagnitude<.04f||autoFight&&attackRequest<=0))aim=Flat(target.obj.position-hero.position);
  if(aim.sqrMagnitude<.01f)aim=Flat(hero.forward);
  aim.Normalize();
  // The drum and both rims must fit on the player's side of a closed gate.
  if(IaiLimit(hero.position,aim,1.48f)<1.47f){
   if(attackRequest>0)Talk("前方空间不足 · 后退一步再砸");
   attackRequest=0;hammerCooldown=.18f;return;
  }
  if(walking!=null)Halt();
  hero.rotation=Quaternion.LookRotation(aim);velocity=V.zero;
  if(counter)counterTime=0;
  attackRequest=stance=0;chain=impacts=0;hammerCooldown=HammerInterval;
  hammerLanded=false;Play(Act.Hammer,.075f);
 }
 void TickHammer(float dt,float before,bool simulate){
  if(!simulate||page!=0||inspect)return;
  hammerClock+=dt;iaiDelta+=dt;
  AgeHammerBursts(dt);
  if(act!=Act.Hammer)return;
  float t=current.t;
  if(before<.095f&&t>=.095f)Cue(18);
  if(before<.457f&&t>=.457f)Cue(9);
  if(hammerLanded||before>=HammerContact||t<HammerContact)return;
  hammerLanded=true;
  V contact=HammerSurface(hammer.TransformPoint(hammerToe));
  if(!IaiClear(hero.position,contact)){Cue(11);return;}
  var burst=StartHammerBurst(contact,HammerRain());
  HammerResolve(burst);
  if(InParkHouse)CottageCut();
  Cue(12);freeze=Max(freeze,HammerHold);
  if(!ReducedWeaponFx)kick=Max(kick,.072f);
 }
 sealed class HammerVictim {
  public Mob mob;
  public V foot;
  public float distance,wet,damage;
  public bool core,hit,armor,linked,judged;
 }
 readonly List<HammerVictim> hammerPool=new List<HammerVictim>(12);
 readonly HammerVictim[] hammerQueue=new HammerVictim[HammerMax];
 readonly HashSet<Mob> hammerVisited=new HashSet<Mob>();
 int hammerCount;
 // Snapshot positions before applying any pushes, deaths, or boss transitions.
 // Fold the distinct damage components into one health mutation per victim.
 void HammerResolve(HammerBurst fx){
  hammerCount=0;hammerVisited.Clear();HammerVictim seed=null;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||!hammerVisited.Add(m))continue;
   V p=m.obj.position;float d=Flat(p-fx.origin).magnitude;
   if(d>HammerWave+HammerLink+IaiBody(m)||Abs(p.y-HammerFloor(p))>1.52f)continue;
   if(hammerCount==hammerPool.Count)hammerPool.Add(new HammerVictim());
   var v=hammerPool[hammerCount++];
   v.mob=m;v.foot=p;v.distance=d;v.armor=HammerArmored(m);
   v.linked=v.judged=false;v.damage=0;
   v.wet=v.armor?0:HammerMoisture(m,fx.rain);
   v.hit=d<=HammerWave+IaiBody(m)&&Abs(p.y-fx.origin.y)<1.78f&&IaiClear(fx.origin,p);
   v.core=v.hit&&d<=HammerCore+IaiBody(m);
   if(!v.hit||v.armor)continue;
   float falloff=Clamp(1-d/HammerWave,.2f,1);
   v.damage=(v.core?1.92f*(.88f+.28f*falloff):1.16f*(.72f+.38f*falloff))*(HammerBoss(m)?.80f:1);
   if(v.wet>0&&(seed==null||d<seed.distance))seed=v;
  }
  if(seed!=null)ForkHammer(fx,seed);
  for(int i=0;i<hammerCount;i++)ResolveHammerHit(fx,hammerPool[i]);
  for(int i=0;i<hammerCount;i++)hammerPool[i].mob=null;
  System.Array.Clear(hammerQueue,0,hammerQueue.Length);hammerVisited.Clear();
 }
 void HammerConnect(HammerBurst fx,HammerVictim parent,HammerVictim v){
  v.linked=true;
  v.damage+=.84f*(.82f+v.wet*.34f)*(HammerBoss(v.mob)?.72f:1);
  int k=fx.count++;
  hammerQueue[k]=v;
  fx.links[k]=new HammerArc{from=parent?.mob,to=v.mob};
 }
 void ForkHammer(HammerBurst fx,HammerVictim seed){
  // v160 counts the ground-to-first-wet-target arc as link one.
  HammerConnect(fx,null,seed);
  for(int q=0;q<fx.count&&fx.count<HammerMax;q++){
   var src=hammerQueue[q];
   for(int n=0;n<HammerBranches&&fx.count<HammerMax;n++){
    HammerVictim closest=null;float best=HammerLink*HammerLink;
    for(int j=0;j<hammerCount;j++){
     var v=hammerPool[j];
     if(v.linked||v.wet<=0)continue;
     float d=(src.foot-v.foot).sqrMagnitude;
     if(d>best||!IaiClear(src.foot,v.foot))continue;
     best=d;closest=v;
    }
    if(closest==null)break;
    HammerConnect(fx,src,closest);
   }
  }
  if(fx.count<HammerThreshold)return;
  // Anchor the extra strike on the last connected target inside the impact area.
  HammerVictim anchor=seed;
  for(int i=1;i<fx.count;i++)if(hammerQueue[i].hit)anchor=hammerQueue[i];
  fx.verdict=HammerSurface(anchor.foot);
  for(int i=0;i<hammerCount;i++){
   var v=hammerPool[i];
   if(v.armor||(v.foot-fx.verdict).magnitude>HammerVerdict+IaiBody(v.mob)||!IaiClear(fx.verdict,v.foot))continue;
   v.judged=true;v.damage+=1.08f*(HammerBoss(v.mob)?.68f:1);
  }
  Talk("雷霆判决 · "+fx.count+" 连");
 }
 void ResolveHammerHit(HammerBurst fx,HammerVictim v){
  Mob m=v.mob;
  V contact=v.foot+V.up*(m.bossRig!=null?.89f:.38f);
  if(v.armor){
   if(!v.hit)return;
   if(QuarryGuardian(m))GuardianArmoredHit(m,v.core?3:1,contact);
   else{
    if(trial==4&&v.core&&crabMove==CrabMove.Stuck&&++shellHits>=3)BreakShell(m);
    EmitImpact(m,2,true,contact);
   }
   return;
  }
  if(v.damage<=0)return;
  int damage=Max(1,RoundToInt(1.52f*v.damage))+(m.exposed&&v.core?1:0);
  m.lastDamage=Min(damage,m.hp);m.hp-=m.lastDamage;
  m.lastImpact=v.core||v.judged?3:1;m.flash=.49f;Tint(m,1);
  if(v.core||v.judged)EmitImpact(m,m.lastImpact,false,contact);
  if(QuarryGuardian(m))GuardianHealth(m);
  V dir=Flat(v.foot-(v.judged?fx.verdict:fx.origin)).normalized;
  if(dir.sqrMagnitude<.01f)dir=hero.forward;
  if(m.hp<=0){FinishSwordKill(m,dir);return;}
  if(HammerBoss(m))return;
  bool elite=m.maxHp>5||m.kind==2;
  float stun=v.core?.62f:v.hit?.34f:v.judged?.22f:.18f;
  if(elite)stun=Min(stun,v.hit?.18f:.07f);
  m.hammerStun=Max(m.hammerStun,stun);m.stun=Max(m.stun,stun);
  if(v.hit||v.judged){
   float push=(v.core?.45f:v.hit?.33f:.22f)*(elite?.58f:1);
   SkillPush(m,dir,IaiLimit(v.foot,dir,push));
  }
 }
}
