using System;

// Wind-step is an unlocked close-range thrust, not a second ranged wave.
// The same normalized travel window drives physical movement and swept hits.
public static class GaleSkillRules {
 public const float Cooldown=7.0f,Buffer=.24f,Start=.18f,Contact=.23f,End=.44f,Duration=.87f,MaxTravel=4.1f,Reach=.96f,HalfWidth=.70f;
 public static bool Unlocked(int weaponRank)=>WeaponProgression.Rank(weaponRank)>=1;
 public static float Clamp(float x)=>Math.Max(0,Math.Min(1,x));
 public static float Smooth(float x){x=Clamp(x);return x*x*(3-2*x);}
 public static float TravelAt(float t)=>MaxTravel*Smooth((t-Start)/(End-Start));
 public static bool ActiveWindow(float before,float after)=>before<End&&after>=Contact;
 public static float Gather(float t)=>Smooth(t/Start)*(1-Smooth((t-Start)/.16f));
 public static float Extend(float t)=>Smooth((t-Start)/.11f)*(1-Smooth((t-End)/.31f));
 public static bool ContactAt(float along,float lateral,float vertical,float from,float to,float bonusWidth=0,float bonusReach=0)=>
  along>=Math.Max(0,from-.18f)&&along<=to+Reach+bonusReach&&Math.Abs(lateral)<=HalfWidth+bonusWidth&&Math.Abs(vertical)<=1.35f;
 public static int Damage(int rank,bool exposed,bool armor)=>armor?0:WeaponProgression.Damage(rank,3,exposed?3:2);
}
// Clockwise bearing is positive. The blade crosses the front first, then the back.
public static class UndertowRules {
 public const float Radius=2f,Start=GaleSkillRules.Start,End=.54f;
 // Hook the shell during preparation. The last part of a telegraphed
 // strike is committed and an airborne target cannot be launched again.
 public const float LiftSpeed=6f,DropSpeed=9f;
 public static bool CanLift(int hp,int maxHp,float windup,bool airborne)=>
  hp>0&&maxHp<=5&&!airborne&&(windup<=0||windup>.18f);
 public static bool StepAir(ref float height,ref float speed,float dt){
  height=Math.Max(0,height+speed*dt-6.5f*dt*dt);
  speed=height>0?speed-13*dt:0;
  return height==0;
 }
 public static float Turn(float t)=>360f*GaleSkillRules.Smooth((t-Start)/(End-Start));
 public static bool Swept(float before,float after,float bearing,float distance,float height,float bodyBonus){
  if(before>=End||after<Start||distance>Radius+bodyBonus||Math.Abs(height)>1.05f)return false;
  float phase=(75f-bearing+360f)%360f;
  float low=Turn(before)-10f,high=Turn(after)+10f;
  return phase>=low&&phase<=high||phase+360f<=high||phase-360f>=low;
 }
 public static int Damage(int rank,bool exposed,bool armor)=>armor?0:WeaponProgression.Damage(rank,1,exposed?3:2);
}

public sealed class GaleSkillState {
 public float CooldownLeft{get;private set;}
 public float RequestLeft{get;private set;}
 public bool Casting{get;private set;}
 public bool Committed{get;private set;}
 public bool Requested=>RequestLeft>0;
 public void Request(bool unlocked){if(unlocked&&CooldownLeft<=0)RequestLeft=GaleSkillRules.Buffer;}
 public void Cool(float dt)=>CooldownLeft=Math.Max(0,CooldownLeft-Math.Max(0,dt));
 public void Age(float dt)=>RequestLeft=Math.Max(0,RequestLeft-Math.Max(0,dt));
 public bool TryBegin(bool allowed,bool unlocked){
  if(!allowed||!unlocked||!Requested||CooldownLeft>0)return false;
  Casting=true;Committed=false;CooldownLeft=GaleSkillRules.Cooldown;RequestLeft=0;return true;
 }
 public bool Commit(float before,float after){
  if(!Casting||Committed||after<GaleSkillRules.Start)return false;
  Committed=true;return true;
 }
 public void Cancel(bool resetCooldown=false){Casting=Committed=false;RequestLeft=0;if(resetCooldown)CooldownLeft=0;}
}
