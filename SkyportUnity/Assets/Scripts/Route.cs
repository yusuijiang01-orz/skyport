using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Pass {
 // Sample the same walkable space as manual movement. No diagonals through wall corners.
 const int cols=153,rowsZ=401;
 const float cell=.25f;
 byte[] walkable;
 int[] parent,queue;
 readonly List<V> way=new();
 Venue walking;
 int waypoint;
 bool capitalGuideRequested;
 bool CapitalGuideVisible=>hero!=null&&page==0&&!InQuarry&&!CapitalExploring&&Safe&&!inspect&&walking==null&&roomLayout==null&&!DockEntranceNear(Place("dock"));
 bool DockEntranceNear(Venue dock)=>dock!=null&&(dock.point-hero.position).sqrMagnitude<2.72f*2.72f;
 void GuideCapital(){
  if(!CapitalGuideVisible)return;
  var dock=Place("dock");if(dock==null){Talk("主城路线暂不可用");return;}
  if(DockEntranceNear(dock)){ShowBridgeRoute();return;}
  Navigate(dock);
  if(walking==dock){capitalGuideRequested=true;Talk("沿码头向东走，过桥前往主城");if(checking)Debug.Log("CAPITAL_GUIDE_REQUEST");}
 }
 V Grid(int i)=>new V(i%cols*cell-13,0,i/cols*cell-57);
 static V Flat(V p)=>new V(p.x,0,p.z);
 bool ClearPath(V a,V b){
  // Intersect the entire segment with footprints, including narrow grazes at corners.
  V d=b-a;
  foreach(var w in walls){
   float lo=0,hi=1;
   bool Cross(float v,float length,float half){
    if(Abs(length)<.000001f)return Abs(v)<half;
    float l=(v-half)/length,h=(v+half)/length;
    lo=Max(lo,Min(l,h));hi=Min(hi,Max(l,h));return lo<hi;
   }
   if(Cross(w.x-a.x,d.x,w.z)&&Cross(w.y-a.z,d.z,w.w))return false;
  }
  int steps=Max(1,CeilToInt(V.Distance(a,b)/.085f));
  for(int j=1;j<=steps;j++){
   V p=V.Lerp(a,b,(float)j/steps);
   if(!Free(p.x,p.z))return false;
  }
  return true;
 }
 void BakeWalk(){
  if(walkable!=null)return;float began=Time.realtimeSinceStartup;
  int n=cols*rowsZ;
  walkable=new byte[n];parent=new int[n];queue=new int[n];
  for(int i=0;i<n;i++){
   V p=Grid(i);
   if(Free(p.x,p.z)&&Free(p.x+.03f,p.z+.03f)&&Free(p.x-.03f,p.z-.03f)&&Free(p.x+.03f,p.z-.03f)&&Free(p.x-.03f,p.z+.03f))walkable[i]=1;
  }
  Debug.Log("SKYPORT_NAV_BAKE cells="+n+" ms="+((Time.realtimeSinceStartup-began)*1000).ToString("F0"));
 }
 bool Destination(V p,Venue v){
  if(v.id=="bed"||v.id=="pen"||v.id=="line")return (Flat(p)-Flat(v.point)).sqrMagnitude<.14f;
  if(v.id=="home")return p.z< -50&&Abs(p.x)<1.25f;
  if(v.id=="gate")return p.z<=-6&&Abs(p.x)<1.3f;
  if(v.id=="mine"&&p.z>2.48f)return false; // approach the actual entrance from its open front
  if(p.z< -49&&Abs(p.x)<4)return false;
  V q=At(p.x,p.z);
  float r=(v.point-q).sqrMagnitude;
  if(r>5.6f)return false;
  foreach(var other in data.venues)
   if(other!=v&&other.id!="gate"&&other.id!="home"&&(other.point-q).sqrMagnitude<=r)return false;
  return true;
 }
 bool Plan(V from,Venue v){
  float planBegan=Time.realtimeSinceStartup;
  if(walkable==null)BakeWalk();
  System.Array.Clear(parent,0,parent.Length);
  way.Clear();waypoint=0;
  V end=Flat(v.point);from=Flat(from);
  int head=0,tail=0,goal=-1;
  float best=100;
  int sx=RoundToInt((from.x+13)/cell),sz=RoundToInt((from.z+57)/cell);
  for(int z=Max(0,sz-2);z<=Min(rowsZ-1,sz+2);z++)
   for(int x=Max(0,sx-2);x<=Min(cols-1,sx+2);x++){
    int i=z*cols+x;
    if(walkable[i]==0||!ClearPath(from,Grid(i)))continue;
    parent[i]=-1;queue[tail++]=i;
   }
  while(head<tail){
   int i=queue[head++];
   V g=Grid(i);float d=(g-end).sqrMagnitude;
   if(d<best&&d<5.61f&&Destination(g,v)){
    goal=i;best=d;if(d<.81f)break;
   }
   void Visit(int n){
    if(walkable[n]==0||parent[n]!=0)return;
    parent[n]=i+1;queue[tail++]=n;
   }
   if(i%cols!=0)Visit(i-1);
   if(i%cols<cols-1)Visit(i+1);
   if(i>=cols)Visit(i-cols);
   if(i<queue.Length-cols)Visit(i+cols);
  }
  if(goal<0)return false;
  int size=0;
  for(int i=goal;i>=0;i=parent[i]-1)queue[size++]=i;
  while(size>0){
   int j=0;while(j<size&&!ClearPath(from,Grid(queue[j])))j++;
   if(j==size)return false;
   from=Grid(queue[j]);way.Add(from);size=j;
  }
  Debug.Log("SKYPORT_NAV_PLAN destination="+v.id+" nodes="+tail+" waypoints="+way.Count+" ms="+((Time.realtimeSinceStartup-planBegan)*1000).ToString("F0"));
  return true;
 }
 void Navigate(Venue v){
  if(CurrentIsle>=0||FerryAloft){page=0;Talk("先乘航船回白帆码头，再导航");return;}
  if(InQuarry){Talk("请先离开采石场");return;}
  bridgeHint=false;
  if(CapitalGuideVenue(v))return;
  if(OnCauseway){page=0;Talk("沿原路走回码头后再导航");return;}
  page=0;aboard=inspect=false;velocity=V.zero;walking=pin=null;capitalGuideRequested=false;
  if(!Plan(hero.position,v)){Talk("暂时无法到达，请移到路面再试");return;}
  walking=pin=v;Talk("自动前往 "+v.name+" · 移动摇杆可中止");
 }
 void Halt(bool arrived=false){
  if(arrived&&walking!=null&&(walking.id=="bed"||walking.id=="pen"||walking.id=="line")){
   hero.rotation=Quaternion.Euler(0,walking.id=="line"?90:0,0);
  }
  if(arrived&&walking!=null){Talk(capitalGuideRequested?"已到码头 · 沿桥向东走":"已到达 "+walking.name);ProgressionEvidence("arrive-"+walking.id);}
  capitalGuideRequested=false;walking=pin=null;velocity=V.zero;
 }
 V AutoDelta(float maxStep){
  V p=Flat(hero.position);
  while(waypoint<way.Count&&(way[waypoint]-p).sqrMagnitude<.00001f)waypoint++;
  if(waypoint==way.Count){Halt(true);return V.zero;}
  return V.ClampMagnitude(way[waypoint]-p,maxStep);
 }
 void AutoStep(V delta){
  if(delta.sqrMagnitude==0)return;
  V target=Flat(hero.position)+delta;
  // The line was validated against Free. Advance both axes together around corners.
  if(!Free(target.x,target.z)){
   if(!Plan(hero.position,walking)){Halt();Talk("道路被挡住了");}
   return;
  }
  hero.position=At(target.x,target.z);
 }
#if UNITY_STANDALONE
 void RouteQA(){
  var orig=hero.position;hero.position=At(0,-53);
  int count=0;
  foreach(var v in data.venues){
   Navigate(v);
   for(int i=0;i<2000&&walking!=null;i++)AutoStep(AutoDelta(.13f));
   if(walking!=null||!Destination(hero.position,v))Debug.LogError("Failed route "+v.id+" "+hero.position);
   else count++;
  }
  Debug.Log("Route QA "+count+"/"+data.venues.Length);Halt();hero.position=orig;
 }
#endif
}

