// Pure encounter geometry/timing. No dependency on Unity; used by the runtime and tests.
using System;

public static class QuarryDuelRules {
 public enum Move { Wait, ChargeWarning, Charge, SweepWarning, SlamWarning, Recovery, Pounce, Shock }
 public const float ChargeRadius=1.1f, SweepRadius=1.05f, SweepLength=2.45f, SlamRadius=2.35f, RockRadius=1.45f;
 public const float PillarRadius=1.12f, ArenaX=4.55f, ArenaZ=4.85f;
 public static float ChargeWarning(bool enraged)=>enraged?.84f:1.15f;
 public static float SweepWarning(bool enraged)=>enraged?.62f:.82f;
 public static float SlamWarning(bool enraged)=>enraged?.90f:1.18f;
 public static float ChargeSpeed(bool enraged)=>enraged?10.0f:8.1f;
 public static float RecoveryTime(bool enraged)=>enraged?1.05f:1.35f;
 public static float ExposedTime(bool pillar)=>pillar?4f:2.2f;
 public static int Stage(int hp,int max)=>hp*100>70*max?1:hp*100>=35*max?2:3;
 public const float ShockRange=3.4f, ShockTime=.52f, LandingRadius=1.42f;
 // First intersection of the moving player with the expanding band. Both
 // positions are relative to the impact. The outer edge stops at the tell.
 public static float WaveEntry(float ax,float az,float bx,float bz,float previous,float current){
  const float width=.26f;
  float dx=bx-ax,dz=bz-az,speed=current-previous;
  float Gap(float t,bool inner){
   float x=ax+dx*t,z=az+dz*t,r=previous+speed*t;
   float edge=inner?Math.Max(0,r-width):Math.Min(ShockRange,r+width);
   return x*x+z*z-edge*edge;
  }
  bool behind=Gap(0,true)<0;
  if(!behind&&Gap(0,false)<=0)return 0;
  float hi=1;
  if(behind){
   if(Gap(1,true)<0)return -1;
  }else{
   // Minimize squared distance minus squared outer radius on each
   // side of the cap. This also catches a full crossing in one frame.
   float cap=speed>0?Math.Max(0,Math.Min(1,(ShockRange-width-previous)/speed)):1;
   float a=dx*dx+dz*dz-speed*speed;
   hi=a>0?Math.Max(0,Math.Min(cap,((previous+width)*speed-ax*dx-az*dz)/a)):cap;
   if(Gap(hi,false)>0){
    hi=Math.Max(cap,SegmentFraction(0,0,ax,az,bx,bz));
    if(Gap(hi,false)>0)return -1;
   }
  }
  float lo=0;
  for(int i=0;i<12;i++){
   float mid=(lo+hi)*.5f;
   if(behind?Gap(mid,true)<0:Gap(mid,false)>0)lo=mid;else hi=mid;
  }
  return hi;
 }
 public const float RockWarning=1.05f;
 public const float RockCycle=4.9f;
 public static bool Disk(float px,float pz,float cx,float cz,float radius) {
  float x=px-cx,z=pz-cz; return x*x+z*z<=radius*radius;
 }
 // Rest chassis spans x +/-0.97 m and z -1.50/+1.42 m. The contact
 // ellipse approximates the solid torso/legs, not the larger swing radius.
 public const float QuartzBodyX=1.16f, QuartzBodyZ=1.72f;
 public static float QuartzBodyMetric(float x,float z)=>x*x/(QuartzBodyX*QuartzBodyX)+z*z/(QuartzBodyZ*QuartzBodyZ);
 public static bool QuartzBodyStep(float from,float to)=>to>=1f||from<1f&&to>from+.00001f;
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
 // Return the last safe point of a swept path, including a fractional final
 // step. A full body-footprint predicate is supplied by the actual cave.
 public static float SafeTravel(float max,Func<float,bool> safe){
  if(max<=0||!safe(0))return 0;
  float last=0;
  for(float t=Math.Min(.12f,max);;t=Math.Min(t+.12f,max)){
   if(!safe(t)){float lo=last,hi=t;for(int i=0;i<7;i++){float m=(lo+hi)*.5f;if(safe(m))lo=m;else hi=m;}return lo;}
   last=t;if(t>=max)return max;
  }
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
