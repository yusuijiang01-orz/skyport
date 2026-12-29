using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// The world, travel controller, chart, path markers and saves share these measurements.
// Positions use the same metre grid as the harbor, including the original Wind Terrace.
internal static partial class IsleWorld {
 internal const int Count=12;
 internal const float Edge=.87f,HalfWidth=1.54f;
 static readonly V[] sites={
  new(115,18.5f,-23),new(98,16.6f,11),new(131,23,-69),new(132,22.2f,31),
  new(30,21,-157),new(75,14,-118),new(-18,15,-109),new(39,18.8f,-121),
  new(2,28,77),new(-48,25,50),new(-83,27,-19),new(-62,27,-67)};
 static readonly float[] sizes={23,13,16,11,24,14,18,9,20,15,22,14};
 internal static V Center(int id)=>id<0?new V(46,12.149f,-74):sites[id];
 internal static float Radius(int id)=>id<0?6.35f/Edge:sizes[id];
 internal static V Point(int id,float x,float z){
  V p=Center(id);p.x+=x;p.z+=z;
  if(id>=0)p.y+=Relief(id,x,z);
  return p;
 }
 // A raised crown, gently inclined streets and a level perimeter for bridge landings.
 static float Relief(int id,float x,float z){
  float r=sizes[id],u=x/r,v=z/r,d=Sqrt(u*u+v*v);
  float h=(1-SmoothStep(0,1,(d-.09f)/.69f));
  return h*Min(2.15f,r*.102f)*(.85f+.22f*Sin(3*u+id)*Cos(4*v)+.08f*Sin(7*v+u));
 }
 internal static V Npc(int id)=>Point(id,0,.37f*Radius(id));
 internal static V Relic(int id)=>Point(id,-.42f*Radius(id),0);
 internal static V Port(int id)=>id<0?new V(22,3.749f,-31):Point(id,0,-.4f*Radius(id));
 internal readonly struct Crossing {
  internal readonly int from,to;
  internal readonly V start,end,axis,side;
  internal readonly float length,sag;
  internal Crossing(int a,int b){
   from=a;to=b;V d=Center(b)-Center(a);d.y=0;axis=d.normalized;side=V.Cross(V.up,axis);
   start=Center(a)+axis*Radius(a)*(Edge-.035f);
   end=Center(b)-axis*Radius(b)*(Edge-.035f);
   length=V.Dot(axis,end-start);sag=Min(1.83f,length*.038f);
  }
  internal V Deck(float t){
   float q=Clamp01((t*length-.93f)/(length-1.86f));
   var p=V.Lerp(start,end,t);
   p.y=Lerp(start.y,end.y,q)-sag*Sin(q*PI)+.032f;
   return p;
  }
  internal bool Locate(V p,out float t){
   V d=p-start;t=V.Dot(d,axis)/length;
   return t>=0&&t<=1&&Abs(V.Dot(d,side))<=HalfWidth;
  }
 }
 // A continuous outer circuit and shorter cross-valley routes. The southern
 // causeway is a full walking alternative to boarding the airship.
 internal static readonly Crossing[] links={
  new(-1,5),new(0,1),new(0,2),new(0,3),new(1,3),new(2,5),
  new(4,5),new(4,6),new(4,7),new(5,7),new(6,7),new(6,11),
  new(8,9),new(9,10),new(10,11),new(9,11)};
 struct Obstacle {internal int id;internal V position;internal float radius;}
 static readonly List<Obstacle> objects=new();
 internal static void Reset()=>objects.Clear();
 internal static void Block(int id,V worldCenter,float radius){
  objects.Add(new Obstacle{id=id,position=worldCenter,radius=radius});
 }
 internal static bool Open(int id,float x,float z){
  for(int j=0;j<objects.Count;j++){
   var item=objects[j];if(item.id!=id)continue;
   float dx=x-item.position.x,dz=z-item.position.z;
   if(dx*dx+dz*dz<item.radius*item.radius)return false;
  }
  return true;
 }
 internal static int Land(float x,float z){
  if(x>-35&&x<66&&z>-76&&z<54)return -1;
  for(int id=0;id<Count;id++){
   V p=sites[id];float a=x-p.x,b=z-p.z,r=sizes[id]*Edge;
   if(a*a+b*b<=r*r)return id;
  }
  return -1;
 }
 internal static bool Surface(float x,float z,out int id,out float height){
  id=-1;height=0;
  if(x>-35&&x<66&&z>=-77&&z<54)return false;
  V probe=new V(x,0,z);
  foreach(var link in links)if(link.Locate(probe,out float t)){
   id=t<.5f?link.from:link.to;if(id<0)id=link.to;
   height=link.Deck(t).y;return true;
  }
  id=Land(x,z);if(id<0)return false;
  V p=sites[id];height=p.y+Relief(id,x-p.x,z-p.z);return true;
 }
}
