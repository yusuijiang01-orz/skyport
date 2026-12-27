using System;

// Pose timestamps are authored clip seconds. Projectiles and cooldowns use game seconds.
public static class TideSkillRules {
 public const float Cooldown=5.5f, Buffer=.24f, Stride=1.15f,
  Contact=13f/30f, Duration=1.10f, WaveSpeed=16f, WaveRange=6.4f, HalfWidth=.92f, TerminalFade=.18f;
 // The return cut stays on the jump clock. Reserve a full capped frame
 // before landing so a slow frame cannot eat a committed release.
 public const float AirContact=.12f, AirRelease=.32f, AirEnd=.51f, Landing=.86f;
 public static bool CanReturn(float t,float airTime)=>
  t>=AirContact&&t<=.225f&&airTime+(AirRelease-t)+.08f<Landing;
 public static float CrestLift(float lift,float distance){
  float u=Math.Max(0,Math.Min(1,distance/2.25f));
  return lift*(1-u*u*(3-2*u));
 }
 public const int MaxRank=2;
 public static int Rank(int rank)=>rank>=0&&rank<=MaxRank?rank:0;
 public static float RankCooldown(int rank)=>Rank(rank)==2?4f:Rank(rank)==1?4.7f:Cooldown;
 public static float RankRange(int rank)=>WaveRange+.6f*Rank(rank);
 public static float RankHalfWidth(int rank)=>HalfWidth+.12f*Rank(rank);
 // Visual-only crest: these offsets are never damage or separate projectiles.
 public static bool HasEcho(int rank)=>Rank(rank)>0;
 public static float EchoTrail(int rank)=>Rank(rank)==2?.98f:.80f;
 public static int TrainingCost(int rank)=>rank==0?35:rank==1?90:0;
 public static bool TryTrain(ref int rank,ref float coins){
  int cost=TrainingCost(rank);
  if(cost<=0||!(coins>=cost)||float.IsInfinity(coins))return false;
  coins-=cost;rank++;return true;
 }
 public static bool ComboCanChain(float animationTime,int impacts){
  float frame=animationTime*30f;
  return impacts==1&&frame>=11f&&frame<20f||impacts==2&&frame>=25f&&frame<46f||
         impacts==3&&frame>=52f;
 }
 // Faster anticipation, then 1:1 through the release so FirstStep remains
 // exact for the capped 80 ms frame. Accelerate only the return to guard.
 public static float PoseStep(float t,float dt){
  float wind=Math.Min(dt,Math.Max(0,Contact-t)/1.65f);
  float settle=Math.Min(dt-wind,Math.Max(0,.55f-t-1.65f*wind));
  return wind*1.65f+settle+(dt-wind-settle)*1.6f;
 }
 public static float TravelAt(float t){
  float u=Math.Max(0,Math.Min(1,(t-.205f)/(Contact-.205f)));
  return Stride*u*u*(3-2*u);
 }
 public static bool CanFollow(float t,bool released)=>released&&t>=.60f;
 public static bool CrossedContact(float before,float after)=>before<Contact&&after>=Contact;
 public static float FirstStep(float after)=>Math.Max(0,after-Contact);
 // A swept forward wave. Evaluate world-space projection and vertical distance
 // against both ends of this frame's sweep; never hit targets behind the caster.
 public static bool ContactAt(float along,float lateral,float vertical,float from,float to,float limit,float bonusWidth=0,float targetRadius=0){
  float radius=Math.Max(0,Math.Min(.75f,targetRadius));
  return limit>0&&along>=0&&along-radius<=limit&&Math.Abs(lateral)<=HalfWidth+bonusWidth+radius&&
         Math.Abs(vertical)<=1.55f&&along+radius>=Math.Max(0,from-.15f)&&along-radius<=to+.15f;
 }
 public static int BaseDamage(bool exposed)=>exposed?3:2;
 public static int Damage(int rank,bool exposed,bool armored)=>armored?0:WeaponProgression.Damage(rank,3,BaseDamage(exposed));
}
public sealed class TideSkillState {
 public int CastRank{get;private set;}
 public float CooldownLeft{get;private set;}
 public float RequestLeft{get;private set;}
 public float Distance{get;private set;}
 public float Limit{get;private set;}
 public bool Casting{get;private set;}
 public bool Released{get;private set;}
 public bool WaveActive{get;private set;}
 public bool Requested=>RequestLeft>0;
 public void Request(){if(CooldownLeft<=0)RequestLeft=TideSkillRules.Buffer;}
 public void Cool(float dt)=>CooldownLeft=Math.Max(0,CooldownLeft-Math.Max(0,dt));
 public void AgeRequest(float dt)=>RequestLeft=Math.Max(0,RequestLeft-Math.Max(0,dt));
 public bool TryBegin(bool allowed,int rank=0){
  if(!allowed||!Requested||CooldownLeft>0)return false;
  CastRank=TideSkillRules.Rank(rank);CooldownLeft=TideSkillRules.RankCooldown(CastRank);RequestLeft=0;Casting=true;Released=false;WaveActive=false;Distance=Limit=0;return true;
 }
 public bool TryRelease(float before,float after,float limit,float contact=TideSkillRules.Contact){
  if(!Casting||Released||before>=contact||after<contact)return false;
  Casting=false;Released=true;Limit=Math.Max(0,Math.Min(limit,TideSkillRules.RankRange(CastRank)));Distance=0;WaveActive=Limit>0;return true;
 }
 public bool Advance(float dt,out float before,out float after){
  before=Distance;after=Distance;
  if(!WaveActive||dt<=0)return false;
  after=Distance=Math.Min(Limit,Distance+TideSkillRules.WaveSpeed*dt);
  if(Distance>=Limit)WaveActive=false;
  return after>before;
 }
 public void InterruptWindup(){if(Casting){Casting=false;RequestLeft=0;}}
 public void Cancel(bool resetCooldown=false){
  RequestLeft=0;Casting=false;WaveActive=false;Released=false;Distance=Limit=0;
  if(resetCooldown)CooldownLeft=0;
 }
}
