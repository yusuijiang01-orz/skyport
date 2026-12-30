using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Each crossing is committed in a single simulation step. The cut that
 // follows still has to intersect the victim, with its own damage ledger.
 static readonly float[] iaiWarps={.156f,.388f,.739f,1.19f};
 Mob iaiMark;
 V iaiStartPoint,iaiDuelCenter,iaiBlinkEnd;
 float iaiBlinkAt;
 int iaiBlinks;
 bool iaiCrossed;
 void PlanIaiBlink(){
  iaiStartPoint=iaiDuelCenter=hero.position;
  iaiBlinks=0;iaiBlinkAt=-1;iaiMark=null;
  float best=3.46f;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   V d=m.obj.position-hero.position;
   float ahead=V.Dot(iaiFacing,d);
   if(ahead<.12f||ahead>=best||Abs(d.y)>1.55f||Abs(V.Dot(V.Cross(V.up,iaiFacing),d))>.74f)continue;
   if(!IaiClear(hero.position,m.obj.position))continue;
   best=ahead;iaiMark=m;iaiDuelCenter=hero.position+Flat(d);
  }
  if(iaiMark==null)iaiDuelCenter+=iaiFacing*(IaiLimit(hero.position,iaiFacing,3.15f)*.58f);
 }
 bool CanIaiLand(V from,V to){
  if(!IaiClear(from,to))return false;
  V line=Flat(to-from);
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||Abs(m.obj.position.y-from.y)>1.65f)continue;
   V delta=Flat(m.obj.position-from);
   if((delta-line).sqrMagnitude<Pow(GaleStop(m)+.05f,2))return false;
   // A solid guardian cannot be crossed to reach another enemy.
   if(m.bossRig!=null||m.statueRig!=null){
    V closest=line*Clamp01(V.Dot(delta,line)/Max(.001f,line.sqrMagnitude));
    if((delta-closest).magnitude<GaleStop(m))return false;
   }
  }
  return true;
 }
 void StepIaiBlink(float before,float after){
  iaiCrossed=false;
  int index=0;
  while(index<iaiWarps.Length&&before>=iaiWarps[index])index++;
  if(index==iaiWarps.Length||after<iaiWarps[index])return;
  CommitIaiBlink(index,after);
 }
 void CommitIaiBlink(int index,float after){
  V start=hero.position;
  bool marked=IaiTarget(iaiMark);
  if(index>0&&(!marked||iaiBlinks==0))return;
  V toward=marked?Flat(iaiMark.obj.position-start):iaiFacing;
  if(marked&&(toward.magnitude>3.76f||V.Dot(toward,iaiFacing)<.08f))return;
  V dir=toward.normalized;
  V center=marked?start+toward:start;
  V end=start;
  bool behind=false;
  if(marked&&iaiMark.bossRig==null&&iaiMark.statueRig==null){
   for(int j=0;j<3;j++){
    V candidate=center+dir*(1.32f-.17f*j);
    if(!CanIaiLand(start,candidate))continue;
    end=candidate;behind=true;break;
   }
  }
  if(!behind){
   // A wall at the back of the target permits an approach, never a partial crossing.
   if(index!=0)return;
   float distance=marked?Min(3.15f,toward.magnitude-GaleStop(iaiMark)-.14f):3.15f;
   distance=IaiLimit(start,dir,distance);
   if(distance<.06f)return;
   end=start+dir*distance;
   if(!CanIaiLand(start,end))return;
  }
  V delta=Flat(end-start);
  // Reuse the map-specific gate, pillar, slope and sliding tests, rolling
  // the entire step back if the accepted destination differs.
  TravelBy(delta);
  V actual=hero.position;
  if(Flat(actual-end).sqrMagnitude>.0004f||Abs(start.y-actual.y)>.82f){
   hero.position=start;return;
  }
  hero.position=start;
  IaiGhost(index%2);
  hero.position=actual;
  iaiFacing=behind?-dir:dir;
  hero.rotation=Quaternion.LookRotation(iaiFacing);
  iaiDash+=Flat(actual-start).magnitude;
  if(behind)iaiBlinks++;
  iaiCrossed=true;points=0;
  iaiDashOrigin=start;iaiBlinkEnd=actual;iaiBlinkAt=after;
  if(!checking&&!probe)SampleSound(54+index%2,1,QuietIai?14:35);
 }
 // Track a continuous point near the duel, not the discontinuous root.
 // This also keeps reduced-motion mode from jumping across the arena.
 V IaiFrameOffset(){
  if(!UsingIai||act!=Act.Iai)return V.zero;
  if(iaiMove!=IaiMove.Flash){
   if(iaiCut<2||iaiBlinkAt<0)return V.zero;
   return (iaiDashOrigin-iaiBlinkEnd)*(1-IaiEase(0,.31f,current.t-iaiBlinkAt));
  }
  float t=current.t;
  V center=V.Lerp(iaiStartPoint,iaiDuelCenter,IaiEase(.008f,.226f,t));
  return (center-hero.position)*(1-IaiEase(IaiFinal+.042f,IaiFinal+.391f,t));
 }
}
