using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Each crossing is committed in a single simulation step. The cut that
 // follows still has to intersect the victim, with its own damage ledger.
 static readonly float[] iaiWarps={.388f,.739f,1.19f};
 float iaiFinish,iaiPanStart,iaiNoTargetUntil;
 // Normal cuts keep the player's directional input. Flash has
 // its own omnidirectional acquisition and never travels without a target.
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
   if(ahead<.12f||ahead>=best||Abs(d.y-m.air)>1.55f||Abs(V.Dot(V.Cross(V.up,iaiFacing),d))>.74f)continue;
   if(!IaiClear(hero.position,m.obj.position))continue;
   best=ahead;iaiMark=m;iaiDuelCenter=hero.position+Flat(d);
  }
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
    // When already pressed against armour, moving away is legal.
    if((delta-closest).magnitude<GaleStop(m)&&V.Dot(delta,line)>0)return false;
   }
  }
  return true;
 }
 bool IaiLanding(Mob m,out V end){
  V start=hero.position;
  V toward=Flat(m.obj.position-start);
  float distance=toward.magnitude;
  V dir=distance>.001f?toward/distance:hero.forward;
  V center=start+toward;
  end=start;
  bool Valid(V p){
   if(Flat(p-start).sqrMagnitude>400||!CanIaiLand(start,p)||!IaiClear(p,center))return false;
   if(ContinuousMine)return Abs(MineGroundWorld(p)-start.y)<=.82f;
   return InQuarry||CapitalExploring||Abs(At(p.x,p.z).y-start.y)<=.82f;
  }
  if(m.bossRig==null&&m.statueRig==null){
   for(int j=0;j<3;j++){
    V p=center+dir*(1.32f-.17f*j);
    if(Valid(p)){end=p;return true;}
   }
  }
  // A pillar or another mob can block a straight return. Fan out on the
  // far side, applying the same clearance checks as the direct crossing.
  if(iaiMove==IaiMove.Draw&&m.bossRig==null&&m.statueRig==null){
   for(int j=1;j<=6;j++){
    float deg=((j+1)/2)*(j%2==0?-21:21);
    V p=center+Quaternion.AngleAxis(deg,V.up)*dir*1.27f;
    if(Valid(p)){end=p;return true;}
   }
  }
  // Already within blade reach. No need to push against a guardian or rock.
  if(distance>=GaleStop(m)&&distance<=2.26f)return true;
  float gap=GaleStop(m)+.15f;
  for(int i=0;i<7;i++){
   float angle=((i+1)/2)*(i%2==0?28:-28);
   V p=center-Quaternion.AngleAxis(angle,V.up)*dir*gap;
   if(Valid(p)){end=p;return true;}
  }
  return false;
 }
 bool FlashPath(Mob m){
  if(!IaiTarget(m))return false;
  V d=m.obj.position-hero.position;
  // MineTravel accepts a maximum 20 m displacement. Check the floor,
  // not the airborne hitbox, and never acquire through closed gates.
  return Abs(d.y-m.air)<1.55f&&Flat(d).sqrMagnitude<=22.26f*22.26f&&IaiClear(hero.position,m.obj.position);
 }
 Mob NearestFlashTarget(out V end){
  Mob found=null;float best=float.MaxValue;
  end=hero.position;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   float dist=Flat(m.obj.position-hero.position).sqrMagnitude;
   if(dist>=best||!FlashPath(m)||!IaiLanding(m,out V p))continue;
   found=m;best=dist;end=p;
  }
  return found;
 }
 void FaceFlashTarget(){
  V d=Flat(iaiMark.obj.position-hero.position);
  if(d.sqrMagnitude>.00001f)iaiFacing=d.normalized;
  hero.rotation=Quaternion.LookRotation(iaiFacing);
 }
 bool StartFlashAt(Mob mark,V end,float t){
  V from=hero.position;
  V center=from+Flat(mark.obj.position-from);
  if(!MoveIaiBlink(mark,end,iaiBeat,t))return false;
  iaiMark=mark;iaiPanStart=t;
  iaiJuggleTarget=mark.iaiFlight?mark:null;
  iaiStartPoint=V.Lerp(center,from,Clamp01(3.4f/Max(.01f,Flat(center-from).magnitude)));
  iaiDuelCenter=center;
  FaceFlashTarget();
  return true;
 }
 void StepIaiBlink(float before,float after){
  iaiCrossed=before==iaiBlinkAt;
  if(iaiFinish<IaiFinal||iaiBeat>=iaiBeats.Length)return;
  bool warp=false;
  for(int i=0;i<iaiWarps.Length;i++)
   if(before<iaiWarps[i]&&after>=iaiWarps[i])warp=true;
  bool contact=after>=iaiBeats[iaiBeat];
  bool live=IaiTarget(iaiMark)&&System.Array.IndexOf(ActiveEnemies,iaiMark)>=0;
  if(live&&!warp&&!contact){FaceFlashTarget();return;}
  if(!live||!FlashPath(iaiMark)||Flat(iaiMark.obj.position-hero.position).sqrMagnitude>2.65f*2.65f){
   Mob next=NearestFlashTarget(out V landing);
   if(next!=null&&StartFlashAt(next,landing,after))return;
   // Keep the last real follow-through and go straight to sheathing.
   // No unspent, scheduled slash may play against a dead target.
   iaiFinish=before;
   if(iaiBeat==0)iaiNoTargetUntil=time+1.15f;
   return;
  }
  if(warp&&IaiLanding(iaiMark,out V dest))MoveIaiBlink(iaiMark,dest,iaiBeat,after);
  FaceFlashTarget();
 }
 void CommitIaiBlink(int index,float after){
  if(!IaiTarget(iaiMark))return;
  V d=Flat(iaiMark.obj.position-hero.position);
  if(d.magnitude>3.76f||V.Dot(d,iaiFacing)<.08f||!IaiClear(hero.position,iaiMark.obj.position))return;
  if(IaiLanding(iaiMark,out V end)&&MoveIaiBlink(iaiMark,end,index,after))FaceFlashTarget();
 }
 bool MoveIaiBlink(Mob mark,V end,int index,float after){
  V start=hero.position;
  if(Flat(end-start).sqrMagnitude<.0001f)return true;
  bool behind=V.Dot(Flat(mark.obj.position-start),Flat(mark.obj.position-end))<0;
  V delta=Flat(end-start);
  // Reuse the map-specific gate, pillar, slope and sliding tests, rolling
  // the entire step back if the accepted destination differs.
  TravelBy(delta);
  V actual=hero.position;
  if(Flat(actual-end).sqrMagnitude>.0004f||Abs(start.y-actual.y)>.82f){
   hero.position=start;return false;
  }
  hero.position=start;
  IaiGhost(index%2);
  hero.position=actual;
  iaiDash+=Flat(actual-start).magnitude;
  if(behind)iaiBlinks++;
  iaiCrossed=true;points=0;
  iaiDashOrigin=start;iaiBlinkEnd=actual;iaiBlinkAt=after;iaiRushTime=0;
  if(!checking&&!probe)SampleSound(54+index%2,1,QuietIai?14:35);
  return true;
 }
 // Track a continuous point near the duel, not the discontinuous root.
 // This also keeps reduced-motion mode from jumping across the arena.
 V IaiFrameOffset(){
  if(!UsingIai||act!=Act.Iai)return V.zero;
  if(iaiMove!=IaiMove.Flash){
   return iaiMove==IaiMove.Draw?iaiFrameLag*(1-IaiEase(.28f,.46f,current.t-iaiContact)):V.zero;
  }
  float t=current.t;
  V center=V.Lerp(iaiStartPoint,iaiDuelCenter,IaiEase(0,.107f,t-iaiPanStart));
  return (center-hero.position)*(1-IaiEase(iaiFinish+.042f,iaiFinish+.391f,t));
 }
}
