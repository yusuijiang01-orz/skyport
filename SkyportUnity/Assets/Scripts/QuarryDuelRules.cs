// Pure encounter geometry/timing. No dependency on Unity; used by the runtime and tests.
using System;

public static class QuarryDuelRules {
 public enum Move { Wait, ChargeWarning, Charge, SweepWarning, SlamWarning, Recovery }
 public const float ChargeRadius=1.1f, SweepRadius=1.05f, SweepLength=2.45f, SlamRadius=2.35f, RockRadius=1.45f;
 public const float PillarRadius=1.12f, ArenaX=4.55f, ArenaZ=4.85f;
 public static float ChargeWarning(bool enraged)=>enraged?.84f:1.15f;
 public static float SweepWarning(bool enraged)=>enraged?.62f:.82f;
 public static float SlamWarning(bool enraged)=>enraged?.90f:1.18f;
 public static float ChargeSpeed(bool enraged)=>enraged?10.0f:8.1f;
 public static float RecoveryTime(bool enraged)=>enraged?1.05f:1.35f;
 public static float ExposedTime(bool pillar)=>pillar?3.25f:1.7f;
 public const float RockWarning=1.05f;
 public const float RockCycle=4.9f;
 public static bool Disk(float px,float pz,float cx,float cz,float radius) {
  float x=px-cx,z=pz-cz; return x*x+z*z<=radius*radius;
 }
 public static float SegmentFraction(float px,float pz,float ax,float az,float bx,float bz) {
  float dx=bx-ax,dz=bz-az,len=dx*dx+dz*dz;
  if(len<.000001f)return 0;
  return Math.Max(0,Math.Min(1,((px-ax)*dx+(pz-az)*dz)/len));
 }
 public static bool Capsule(float px,float pz,float ax,float az,float bx,float bz,float radius) {
  float t=SegmentFraction(px,pz,ax,az,bx,bz);
  return Disk(px,pz,ax+(bx-ax)*t,az+(bz-az)*t,radius);
 }
 // Unit direction; stop at the first arena edge rather than bending the path
 // by independently clamping the destination coordinates.
 public static float RayLimit(float x,float z,float dx,float dz,float max=8) {
  float t=max;
  if(dx>.0001f)t=Math.Min(t,(ArenaX-x)/dx);
  if(dx<-.0001f)t=Math.Min(t,(-ArenaX-x)/dx);
  if(dz>.0001f)t=Math.Min(t,(ArenaZ-z)/dz);
  if(dz<-.0001f)t=Math.Min(t,(-ArenaZ-z)/dz);
  return Math.Max(0,t);
 }
 // Earliest entry into a support's collision circle, or -1. Unlike
 // closest-point checks this also chooses the first of multiple supports.
 public static float CircleEntry(float ax,float az,float dx,float dz,float cx,float cz,float distance,float radius) {
  float x=ax-cx,z=az-cz;
  float c=x*x+z*z-radius*radius;
  if(c<=0)return 0;
  float b=x*dx+z*dz,disc=b*b-c;
  if(disc<0)return -1;
  float t=-b-(float)Math.Sqrt(disc);
  return t>=0&&t<=distance?t:-1;
 }
 public static int Damage(bool exposed, int impact) => exposed?(impact==3?3:2):1;
}

// Two gates, three encounters per gate. Each relay needs three distinct
// activations. Once lit, players can leave the ring to fight or dodge.
public sealed class QuarryRelay {
 public const int Packs=5, PerGate=3*Packs, Lights=3, Seconds=12;
 public int Pack {get;private set;}=-1;
 public int Light {get;private set;}
 public float Charge {get;private set;}
 public bool Active=>Pack>=0&&Pack<PerGate;
 public bool Done=>Pack==PerGate;
 public bool Lit=>Charge>0;
 public float Hold {get;private set;}
 public bool Heal(float dt,bool inside){
  if(!Lit||!inside||Hold>=3)return false;
  Hold+=dt;return Hold>=3;
 }
 public void Offset(out float x,out float z){
  int i=(Light+Pack/Packs)%3;
  x=(i==0?-1.5f:i==1?1.5f:0)*(Pack%2==0?1:-1);
  z=i==2?2:0;
 }
 public bool Ready=>Light==Lights;
 public void Reset(){Pack=-1;Retry();}
 public void Retry(){Light=0;Charge=Hold=0;}
 public void Next(){if(!Done){Pack++;Retry();}}
 public bool Tick(float dt,bool inside,bool clear){
  if(!Active||Ready||dt<=0||!Lit&&!inside)return false;
  Charge=Math.Min(Seconds,Charge+dt*(clear?1.15f:1f));
  if(Charge<Seconds)return false;
  Light++;Charge=Hold=0;return true;
 }
}
