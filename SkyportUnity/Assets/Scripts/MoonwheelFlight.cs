using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Pass {
 V wheelOrigin,wheelForward,wheelRight;
 Q wheelLaunchRotation;
 float wheelAge,wheelTurnTime,wheelSpin,wheelOutTime,wheelReturnTime,wheelDockSpin;
 bool wheelRetracing;
 // Stack of accepted positions back to the throw, then the player's route
 // away from it. Only used if direct pursuit runs into a corner.
 readonly List<V> wheelPath=new List<V>(384),wheelHomes=new List<V>(80);
 int wheelHomeIndex;
 const float WheelDiagonal=MoonwheelRadius*.707107f;
 static readonly V[] wheelRim={
  V.right*MoonwheelRadius,V.left*MoonwheelRadius,V.back*MoonwheelRadius,V.forward*MoonwheelRadius,
  new V(WheelDiagonal,0,WheelDiagonal),new V(WheelDiagonal,0,-WheelDiagonal),
  new V(-WheelDiagonal,0,WheelDiagonal),new V(-WheelDiagonal,0,-WheelDiagonal)
 };
 bool WheelLane(V from,V to){
  // Use the same navigation query for the hub and rim. The final sub-step
  // can be shorter than IaiClear's tolerance, but must still test its end.
  V delta=Flat(to-from);
  float distance=delta.magnitude;
  if(distance<.0001f){distance=.01f;delta=V.forward*distance;from=to-delta;}
  V unit=delta/distance;
  if(IaiLimit(from,unit,distance)<distance-.00001f)return false;
  foreach(V offset in wheelRim)if(IaiLimit(from+offset,unit,distance)<distance-.00001f)return false;
  return true;
 }
 V WheelHome=>hero.position+V.up*.74f;
 void LaunchWheel(){
  wheelOutHits.Clear();wheelInHits.Clear();
  wheelGripAdjustment=V.zero;
  wheelOrigin=WheelSocket;wheelForward=hero.forward;wheelRight=hero.right;
  if(!IaiClear(WheelHome,wheelOrigin)||!WheelLane(wheelOrigin,wheelOrigin+wheelForward*.045f)){
   Cue(11);wheelCatch=WheelCatchTime;return;
  }
  wheelLaunchRotation=wheelPalm;
  wheelFlying=true;wheelReturning=wheelRetracing=false;
  wheelAge=wheelSpin=0;wheelDockSpin=-1;wheelOutTime=.393f+.117f*wheelPower;
  wheelBody.SetParent(transform,true);
  wheelPath.Clear();wheelHomes.Clear();wheelHomeIndex=0;
  wheelHomes.Add(WheelHome);wheelPath.Add(wheelOrigin);
  WheelTrace(wheelOrigin,wheelForward,wheelClock-(current.t-wheelRelease));
  BladeSound(wheelPower>0?2:1,true,false);
 }
 V OutboundPoint(float t){
  float p=Clamp01(t/wheelOutTime);
  // Ease into the far turn without losing the quick snap out of the hand.
  float u=p+.17f*p*(1-p);
  float side=Sin(PI*u);
  V to=wheelOrigin+wheelForward*((6.1f+2.2f*wheelPower)*u)
       -wheelRight*(side*(.54f+1.67f*wheelPower*side));
  to.y=Lerp(wheelOrigin.y,HammerFloor(to)+.655f,IaiEase(0,.32f,u))+.092f*side;
  return to;
 }
 void TurnWheel(){
  wheelReturning=true;wheelTurnTime=wheelAge;
  wheelReturnTime=Max(.12f,V.Distance(wheelBody.position,WheelSocket)/16f);
  BladeSound(1,true,false);
 }
 void RecallWheel(){
  // No valid route remains. Let the last ribbon fade on the obstructed
  // side, hide the mesh during recovery, and only then show it at the grip.
  wheelFlying=wheelReturning=false;wheelCatch=WheelCatchTime;
  wheelGripAdjustment=V.zero;wheelRecovering=.135f;wheelBody.gameObject.SetActive(false);
  wheelOutHits.Clear();wheelInHits.Clear();
 }
 void CatchWheel(){
  wheelFlying=wheelReturning=false;
  wheelCatch=WheelCatchTime;SeatWheel();
  wheelOutHits.Clear();wheelInHits.Clear();
  if(!checking&&!probe)SampleSound(64,1,ReducedWeaponFx?10:22);
 }
 // Reduce the visible spin continuously to the next whole revolution,
 // then present the grip in the live hand's orientation at contact.
 void OrientWheel(V p,float dt){
  float remain=wheelReturning?V.Distance(p,WheelSocket):10;
  float align=1-IaiEase(.04f,1.18f,remain);
  wheelSpin+=dt*(1290+450*wheelPower);
  if(align>0&&wheelDockSpin<0)wheelDockSpin=Ceil((wheelSpin+25)/360)*360;
  if(align<=0)wheelDockSpin=-1;
  float spin=align>0?Lerp(wheelSpin,wheelDockSpin,align):wheelSpin;
  float roll=wheelReturning?IaiEase(0,.095f,wheelAge-wheelTurnTime):0;
  float bank=Sin(wheelAge*12)*9+3-12*roll;
  Q flat=Q.LookRotation(V.up,wheelRight)*Q.AngleAxis(bank,V.right);
  Q plane=Q.Slerp(wheelLaunchRotation,flat,IaiEase(0,.083f,wheelAge));
  wheelBody.rotation=Q.Slerp(plane,wheelPalm,align)*Q.AngleAxis(spin,V.forward);
 }
 // Use the actual player position at every simulation step. Aim beyond the
 // far side of the arc first and close the lateral offset at the palm.
 V InboundPoint(V p,float travel){
  V home=WheelSocket;
  float u=Clamp01((wheelAge-wheelTurnTime)/wheelReturnTime);
  float width=(.315f+1.65f*wheelPower)*Min(1,wheelReturnTime/.31f);
  V target=home+wheelRight*(width*(Sin(PI*u)+PI*(1-u)*Cos(PI*u)));
  return V.MoveTowards(p,target,travel);
 }
 V RetraceWheel(V p,float travel){
  // Never skip a blind corner. As soon as a full straight corridor is open
  // the blade may cut the corner and follow the player again.
  while(wheelPath.Count>0||wheelHomeIndex<wheelHomes.Count){
   int last=wheelPath.Count-1;
   V goal=last>=0?wheelPath[last]:wheelHomes[wheelHomeIndex];
   if((goal-p).sqrMagnitude>.000001f)return V.MoveTowards(p,goal,travel);
   if(last>=0)wheelPath.RemoveAt(last);else wheelHomeIndex++;
  }
  return V.MoveTowards(p,WheelSocket,travel);
 }
 void FlyWheel(float dt){
  if((wheelHomes[wheelHomes.Count-1]-WheelHome).sqrMagnitude>.01f)wheelHomes.Add(WheelHome);
  if(wheelRetracing&&WheelLane(wheelBody.position,WheelSocket)){
   wheelRetracing=false;wheelTurnTime=wheelAge-wheelReturnTime;
   if(wheelPath.Count==0)wheelPath.Add(wheelBody.position);
  }
  while(dt>.000001f&&wheelFlying){
   float slice=Min(.004f,dt);
   if(!wheelReturning)slice=Min(slice,wheelOutTime-wheelAge);
   wheelAge+=slice;dt-=slice;
   V previous=wheelBody.position;
   float stride=18.8f*slice;
   V next;
   if(!wheelReturning)next=OutboundPoint(wheelAge);
   else if(wheelRetracing)next=RetraceWheel(previous,stride);
   else next=InboundPoint(previous,stride);
   if(!WheelLane(previous,next)){
    if(!wheelReturning){TurnWheel();continue;}
    if(!wheelRetracing){
     next=V.MoveTowards(previous,WheelSocket,stride);
     if(!WheelLane(previous,next)){wheelRetracing=true;continue;}
    }else{
     // The route itself was closed after departure. No cuts or trail are
     // emitted across a discontinuity, including forced scene changes.
     if(wheelAge>2.35f){RecallWheel();return;}
     continue;
    }
   }
   if(!wheelRetracing&&(wheelPath[wheelPath.Count-1]-next).sqrMagnitude>.0004f)wheelPath.Add(next);
   wheelBody.position=next;
   OrientWheel(next,slice);
   if((next-previous).sqrMagnitude>.0000001f){
    WheelTrace(next,next-previous,wheelClock-dt);
    WheelCuts(previous,next);
   }
   if(!wheelReturning){
    if(wheelAge>=wheelOutTime-.000001f)TurnWheel();
   }else if((WheelSocket-next).sqrMagnitude<.000001f){
    CatchWheel();return;
   }
   if(wheelAge>2.35f){RecallWheel();return;}
  }
 }
}
