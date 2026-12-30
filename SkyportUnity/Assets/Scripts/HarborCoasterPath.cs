using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

// One distance coordinate for track geometry, bogies, lift chains and capture.
internal sealed class HarborCoasterPath {
 readonly V[] nodes={
  new(56,1,-21),new(56,1,-12),new(56,4,0),new(56,18,16),
  new(56,34,34),new(58,41,48),new(65,43,58),new(74,43,61),
  new(80,43,61),new(87,43,61),new(94,43,61),new(101,43,61),
  new(109,39,61),new(120,19,61),new(130,10,61),new(138,12,61),
  new(164,12,61),new(172,10,61),new(192,15,58),new(211,19,46),
  new(217,13,25),new(208,6,8),new(201,7,-7),new(202,17,-28),
  new(213,34,-48),new(229,42,-59),new(250,43,-59),new(270,38,-48),
  new(281,13,-26),new(280,6,-6),new(268,13,11),new(250,19,8),
  new(243,11,-11),new(234,6,-22),new(223,8,-16),new(219,29,5),
  new(201,48,33),new(174,51,40),new(138,38,49),new(96,21,46),
  new(78,13,13),new(83,8,-14),new(77,10,-25),new(66,14,-24),
  new(64,9,-12),new(65,6,-3),new(60,5,2),new(60,4,-10),
  new(61,4,-22),new(62,3,-30),new(59,1.6f,-34),new(56,1,-31),new(56,1,-28)};
 const int Sub=48;
 internal const float Gap=26,Launch=20,Gravity=9.81f;
 internal static readonly float LipSpeed=Sqrt(Launch*Launch+Pow(Gravity*Gap/(2*Launch),2));
 readonly V[] points;
 readonly float[] distances;
 float At(int i)=>distances[i*Sub];
 internal float Length=>distances[distances.Length-1];
 internal float LiftEnd=>At(8);
 internal float Pivot=>At(9);
 internal float Stop=>Pivot+3.3f;
 internal float Takeoff=>At(15);
 internal float Landing=>At(16);
 internal float BrakeStart=>At(47);
 internal float CottageSpanStart=>At(40)+6.5f;
 internal float CottageSpanEnd=>At(41)-5;
 internal bool Chain(float s)=>s<LiftEnd||s>=At(22)&&s<At(26)||s>=At(34)&&s<At(37);
 internal bool Flying(float s)=>s>Takeoff&&s<Landing;
 internal bool MovingRail(float s)=>s>=At(8)&&s<=At(10);
 internal HarborCoasterPath(float baseHeight){
  points=new V[nodes.Length*Sub+1];distances=new float[points.Length];
  for(int i=0;i<points.Length;i++){
   int n=(i/Sub)%nodes.Length;float t=(i%Sub)/(float)Sub;
   V a=nodes[(n+nodes.Length-1)%nodes.Length],b=nodes[n],c=nodes[(n+1)%nodes.Length],d=nodes[(n+2)%nodes.Length];
   V m=(c-a)*.5f,k=(d-b)*.5f;
   // Match both lips to the ballistic tangent, including the approach and runout.
   float grade=Gravity*Gap/(2*Launch*Launch);
   if(n==14)k=new V(8,8*grade,0);
   if(n==16)m=new V(8,-8*grade,0);
   // Hold the entire train level through the station, including the lead bogie.
   if(n==0)k.y=0;
   if(n==1)m.y=0;
   if(n==51)m=new V(0,0,3);
   if(n==50)k=new V(0,0,3);
   V p=b+(c-b)*t*t*(3-2*t)+t*(1-t)*((1-t)*m-t*k);
   if(n==15)p=b+V.right*(Gap*t)+V.up*(grade*Gap*t*(1-t));
   points[i]=p+V.up*baseHeight;
   if(i>0)distances[i]=distances[i-1]+V.Distance(points[i-1],points[i]);
  }
 }
 internal V Point(float s){
  s=Repeat(s,Length);int i=Array.BinarySearch(distances,s);
  if(i>=0)return points[i];i=~i;return V.Lerp(points[i-1],points[i],Mathf.InverseLerp(distances[i-1],distances[i],s));
 }
 internal V Tangent(float s)=>(Point(s+.32f)-Point(s-.32f)).normalized;
 internal float Bank(float s){
  float curvature=V.Cross(Tangent(s-2.6f),Tangent(s+2.6f)).y/5.2f;
  float design=Lerp(8,16,SmoothStep(0,1,InverseLerp(At(11),At(13),s))*
   (1-SmoothStep(0,1,InverseLerp(At(39),At(42),s))));
  if(s>At(46))design=Lerp(8,0,SmoothStep(0,1,InverseLerp(At(46),At(51),s)));
  return Clamp(-Atan(design*design*curvature/Gravity)*Rad2Deg,-52,52);
 }
 internal Quaternion Frame(float s)=>Quaternion.LookRotation(Tangent(s),V.up)*Quaternion.Euler(0,0,Bank(Repeat(s,Length)));
}
internal sealed class HarborCoasterMotion {
 internal const float Step=1f/120;
 readonly HarborCoasterPath route;
 internal float Distance,Speed,Age,Acceleration,Tilt;
 internal bool Complete,Rocking;
 float accumulator,hold,charge;
 internal const float Beat=1.8f,Window=.31f;
 internal float RockTime=>hold;
 internal int Pumps{get;private set;}
 int attempted;
 internal int NextBeat=>Clamp(FloorToInt(hold/Beat+.5f),1,3);
 internal float BeatError=>hold-NextBeat*Beat;
 internal bool CanPump=>Rocking&&NextBeat>attempted&&Abs(BeatError)<=Window;
 internal bool Pump(){
  if(!CanPump)return false;
  attempted=NextBeat;Pumps++;return true;
 }
 // A locked train first swings with the rail, then the brake eases enough
 // for a short gravity slide. Leave room for both bogies on the 14 m span.
 void Rock(){
  hold+=Step;
  charge=MoveTowards(charge,Pumps,Step*2.7f);
  float phase=Min(hold,3.5f*Beat)*PI/Beat;
  float reset=SmoothStep(0,1,InverseLerp(6.94f,8.14f,hold));
  float amplitude=16+9*SmoothStep(0,1,hold/6.3f)+charge*2.55f;
  Tilt=amplitude*Sin(phase)*(1-reset);
  float old=Distance;
  Distance=route.Stop-1.55f*Sin(Max(0,phase-.42f))*SmoothStep(0,1,hold/3.5f)*(1-reset);
  Speed=Abs(Distance-old)/Step;Acceleration=0;
  if(hold>=8.14f){
   Distance=route.Stop;Tilt=Speed=0;Rocking=false;released=true;
  }
 }
 bool released;
 internal HarborCoasterMotion(HarborCoasterPath path){route=path;}
 internal void Advance(float dt){
  accumulator+=Clamp(dt,0,.25f);
  while(accumulator>=Step&&!Complete){accumulator-=Step;Tick();}
 }
 void Tick(){
  Age+=Step;
  if(Rocking){Rock();return;}
  float old=Speed,slope=route.Tangent(Distance).y;
  float acc=-HarborCoasterPath.Gravity*slope-.0032f*Speed*Speed-.10f;
  if(route.Chain(Distance)){
   float pull=Distance<route.LiftEnd?4.8f:6.5f;
   acc=Clamp((pull-Speed)*1.8f,-3.8f,2.45f);
  }else if(!released)acc=Clamp((Min(4.8f,Sqrt(2.4f*Max(0,route.Stop-Distance)))-Speed)*3,-3,2);
  else if(Distance<route.Pivot+15)acc=3.6f+2.65f*Pumps;
  else if(Distance>route.BrakeStart){
   float remain=route.Length-Distance;
   float target=Min(5.1f,Sqrt(Max(0,2*1.15f*remain)))*Clamp01(remain/1.4f);
   acc=Clamp((target-Speed)*3,-5.5f,1.8f);
  }else if(Speed<4)acc=Max(acc,1.8f);
  // Powered take-off trims the train to the horizontal launch velocity.
  if(Distance>=route.Takeoff-10&&Distance<route.Takeoff)
   acc=Clamp((HarborCoasterPath.LipSpeed-Speed)*8,-9,9);
  Speed=Clamp(Speed+acc*Step,0,29);
  if(route.Flying(Distance))Speed=HarborCoasterPath.Launch/Sqrt(1-slope*slope);
  Distance+=(Speed+old)*.5f*Step;
  if(!released&&Distance>=route.Stop){Distance=route.Stop;Speed=0;Rocking=true;}
  if(Distance>=route.Length-.04f){Distance=route.Length;Speed=0;Complete=true;}
  Acceleration=(Speed-old)/Step;
 }
}
