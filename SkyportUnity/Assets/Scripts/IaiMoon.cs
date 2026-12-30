using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 const int MoonSteps=24,MoonMiddle=MoonSteps/2;
 const float MoonRange=10.8f,MoonSpeed=13.5f;
 readonly HashSet<Mob> iaiMoonHits=new HashSet<Mob>();
 readonly V[] moonFront=new V[MoonSteps+1],moonBefore=new V[MoonSteps+1];
 V moonOrigin,moonForward,moonRight;
 float moonDistance,moonFade;
 bool iaiMoonLive;
 int moonLeft,moonRightEnd;
 void LaunchMoon(){
  Cue(9);moonOrigin=hero.position;moonForward=iaiFacing;moonRight=V.Cross(V.up,moonForward);
  iaiMoonHits.Clear();iaiMoonLive=true;moonFade=moonDistance=0;
  moonLeft=0;moonRightEnd=MoonSteps;
  for(int i=0;i<=MoonSteps;i++)moonFront[i]=MoonPoint(i,0);
 }
 V MoonPoint(int i,float travel){
  float u=(i-MoonMiddle)/(float)MoonMiddle;
  float width=IaiEase(0,1.28f,travel);
  float along=travel-.81f*u*u*width;
  V p=moonOrigin+moonForward*along+moonRight*(1.22f*width*u);
  if(ContinuousMine)p.y=MineGroundWorld(p);
  else if(!InQuarry&&!CapitalExploring)p.y=At(p.x,p.z).y;
  p.y+=.66f+.16f*Sin(PI*travel/MoonRange)+.39f*width*u;
  return p;
 }
 // The simulation and renderer share these exact samples. Stop each wing at
 // its first obstruction, and retire the entire cutting edge on a central hit.
 void AdvanceMoon(float dt){
  float delta=Min(MoonRange-moonDistance,dt*MoonSpeed);
  float limit=IaiLimit(moonFront[MoonMiddle],moonForward,delta);
  moonDistance+=limit;
  for(int i=moonLeft;i<=moonRightEnd;i++){
   moonBefore[i]=moonFront[i];moonFront[i]=MoonPoint(i,moonDistance);
  }
  for(int j=1;j<=MoonMiddle;j++){
   int l=MoonMiddle-j,r=MoonMiddle+j;
   if(l>=moonLeft&&(!IaiClear(moonBefore[l],moonFront[l])||!IaiClear(moonFront[l+1],moonFront[l])))moonLeft=l+1;
   if(r<=moonRightEnd&&(!IaiClear(moonBefore[r],moonFront[r])||!IaiClear(moonFront[r-1],moonFront[r])))moonRightEnd=r-1;
  }
  bool impact=false;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||iaiMoonHits.Contains(m))continue;
   V d=m.obj.position-moonOrigin;
   float along=V.Dot(d,moonForward);
   if(along<0||along>moonDistance+1||along<moonDistance-2.4f||Abs(V.Dot(d,moonRight))>2.3f)continue;
   if(!IaiClear(moonOrigin,m.obj.position))continue;
   for(int i=moonLeft;i<=moonRightEnd;i++){
    // Sweep the moving ribs as well as the live crest to cover slow frames.
    if(!IaiContact(m,moonBefore[i],moonFront[i],.073f,out var at)&&
       (i==moonLeft||!IaiContact(m,moonFront[i-1],moonFront[i],.073f,out at)))continue;
    iaiMoonHits.Add(m);
    impact|=IaiHit(m,at,moonForward,IaiMove.Moon,false);
    if(m.hp==0)FinishSwordKill(m,moonForward);
    break;
   }
  }
  if(impact)IaiImpact(3,.041f);
  if(limit<delta-.0001f||moonDistance>=MoonRange-.0001f){
   iaiMoonLive=false;moonFade=.115f;iaiMoonHits.Clear();
  }
 }
}
