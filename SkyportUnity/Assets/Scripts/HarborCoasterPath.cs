using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

// Arc-length sampled periodic Catmull-Rom. No transform animation or uniform-speed fake.
internal sealed class HarborCoasterPath {
 internal readonly V[] nodes={
 new(56,1,-21),new(56,1,-12),new(56,4,0),new(56,17,13),
 new(57,30,25),new(63,27,32),new(74,9,34),new(82,5,26),
 new(81,8,15),new(75,16,8),new(70,15,0),new(73,10,-8),
 new(82,5,-14),new(81,5,-22),new(73,11,-24),new(65,17,-15),
 new(65,11,-4),new(61,6,3),new(60,5,-9),new(61,4,-22),
 new(59,1,-26),new(56,1,-26)};
 const int Sub=32;
 readonly V[] points;
 readonly float[] distances;
 internal float Length=>distances[distances.Length-1];
 internal float LiftEnd=>distances[4*Sub];
 internal float BrakeStart=>distances[19*Sub];
 internal HarborCoasterPath(float baseHeight){
  points=new V[nodes.Length*Sub+1];distances=new float[points.Length];
  for(int i=0;i<points.Length;i++){
   int n=(i/Sub)%nodes.Length;float t=(i%Sub)/(float)Sub;
   V a=nodes[(n+nodes.Length-1)%nodes.Length],b=nodes[n],c=nodes[(n+1)%nodes.Length],d=nodes[(n+2)%nodes.Length];
   points[i]=.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)+V.up*baseHeight;
   if(i>0)distances[i]=distances[i-1]+V.Distance(points[i-1],points[i]);
  }
 }
 internal V Point(float s){
  s=Mathf.Repeat(s,Length);int i=Array.BinarySearch(distances,s);
  if(i>=0)return points[i];i=~i;return V.Lerp(points[i-1],points[i],Mathf.InverseLerp(distances[i-1],distances[i],s));
 }
 internal V Tangent(float s)=>(Point(s+.24f)-Point(s-.24f)).normalized;
 internal float Bank(float s,float speed){
  var a=Tangent(s-1.5f);var b=Tangent(s+1.5f);
  float curvature=V.Cross(a,b).y/3;
  return Mathf.Clamp(-Mathf.Atan(speed*speed*curvature/9.81f)*Mathf.Rad2Deg,-42,42);
 }
 internal Quaternion Frame(float s,float speed=10)=>Quaternion.LookRotation(Tangent(s),V.up)*Quaternion.Euler(0,0,Bank(s,speed));
}
internal sealed class HarborCoasterMotion {
 internal const float Step=1f/120;
 readonly HarborCoasterPath route;
 internal float Distance,Speed,Age,Acceleration;
 float accumulator;
 internal bool Complete;
 internal HarborCoasterMotion(HarborCoasterPath path){route=path;Speed=0;}
 internal void Advance(float dt){
  accumulator+=Mathf.Clamp(dt,0,.25f);
  while(accumulator>=Step&&!Complete){accumulator-=Step;Tick();}
 }
 void Tick(){
  Age+=Step;
  float slope=route.Tangent(Distance).y;
  float acc=-9.81f*slope-.0055f*Speed*Speed-.10f;
  // Chain lift maintains a low uphill speed, without making the descent uniform.
  if(Distance<route.LiftEnd)acc=Mathf.Clamp((1.9f-Speed)*1.6f,-3.5f,2.2f);
  if(Distance>route.BrakeStart){
   float remain=route.Length-Distance;
   float target=Mathf.Min(8.2f,Mathf.Sqrt(Mathf.Max(0,2*2.3f*remain)));
   acc=Mathf.Clamp((target-Speed)*2.4f,-5.5f,1.8f);
  }
  // Low-speed safety drive is active only if a valley loses too much energy.
  if(Distance>=route.LiftEnd&&Distance<=route.BrakeStart&&Speed<2.0f)acc=Mathf.Max(acc,1.6f);
  float old=Speed;Speed=Mathf.Clamp(Speed+acc*Step,0,27);Acceleration=(Speed-old)/Step;
  Distance+=(Speed+old)*.5f*Step;
  if(Distance>=route.Length-.045f&&Distance>route.BrakeStart){
   Distance=route.Length;Speed=0;Complete=true;
  }
 }
}