using System;
using UnityEngine;
using V=UnityEngine.Vector3;

// Optional fields in the existing save JSON; older profiles continue to spawn
// normally. The server still validates and stores the same economy payload.
[Serializable] public sealed class TravelCheckpoint {
 public const int Harbor=1,Capital=2;
 public int schema=1,scene;
 public float x,z,facing,view;
 public bool mineEntrance;
 public float returnX,returnZ,returnFacing,returnView;
 public static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
 public bool Valid=>schema==1&&(scene==Harbor||scene==Capital)&&Finite(x)&&Finite(z)&&Finite(facing)&&Finite(view)&&Math.Abs(facing)<=360&&Math.Abs(view)<=360;
}
public partial class Pass {
 bool SafeHarborCheckpoint(float x,float z,bool entrance){
  if(!TravelCheckpoint.Finite(x)||!TravelCheckpoint.Finite(z)||!Free(x,z))return false;
  if(z< -6||ParkSurface(x,z)||CausewayFloor(x,z)||IsleWorld.Surface(x,z,out _,out _))return true;
  if(!entrance)return false;
  var mine=Place("mine");return mine!=null&&(new V(x,0,z)-Flat(mine.point)).sqrMagnitude<=4.0f*4.0f;
 }
 static bool AbsOldMineCheckpoint(float x,float z)=>TravelCheckpoint.Finite(x)&&TravelCheckpoint.Finite(z)&&Math.Abs(x+6)<3.0f&&Math.Abs(z-4)<2.7f;
 static float CheckpointAngle(float a)=>TravelCheckpoint.Finite(a)?Mathf.Repeat(a,360):0;
 // An active dungeon/visitor/boat is never serialized as a resumable instance.
 // Only the entrance/return point is allowed, and actual walkability is rechecked.
 void CaptureTravelCheckpoint(){
  if(hero==null||FerryAloft||CoasterRiding)return;
  V p=hero.position;Quaternion facing=hero.rotation;float view=orbit;
  bool capital=capitalActive,entrance=false;
  if(InQuarry){p=quarryReturn;facing=quarryFacing;view=quarryYaw;entrance=!capital;}
  else if(roomLayout!=null){p=houseReturn;facing=houseFacing;view=houseYaw;capital=false;}
  else if(aboard)return;
  if(capital){
   var local=p-CapitalOrigin;
   if(capitalGrid==null||!capitalGrid.TryHeight(local.x,local.z,out _))return;
   var back=SafeHarborCheckpoint(capitalReturn.x,capitalReturn.z,false)?capitalReturn:At(0,-53);
   state.checkpoint=new TravelCheckpoint{scene=TravelCheckpoint.Capital,x=local.x,z=local.z,facing=CheckpointAngle(facing.eulerAngles.y),view=CheckpointAngle(view),
    returnX=back.x,returnZ=back.z,returnFacing=CheckpointAngle(capitalReturnFacing.eulerAngles.y),returnView=CheckpointAngle(capitalReturnYaw)};
  }else{
   if(!SafeHarborCheckpoint(p.x,p.z,entrance))return;
   state.checkpoint=new TravelCheckpoint{scene=TravelCheckpoint.Harbor,x=p.x,z=p.z,facing=CheckpointAngle(facing.eulerAngles.y),view=CheckpointAngle(view),mineEntrance=entrance};
  }
 }
 void SetCheckpointPose(V p,float facing,float view){
  lift=0;velocity=V.zero;orbit=CheckpointAngle(view);hero.SetPositionAndRotation(p,Quaternion.Euler(0,CheckpointAngle(facing),0));
 }
 bool RestoreTravelCheckpoint(){
  var c=state.checkpoint;if(c==null||!c.Valid)return false;
  if(c.scene==TravelCheckpoint.Harbor){
   if(!SafeHarborCheckpoint(c.x,c.z,c.mineEntrance)){
    if(!c.mineEntrance||AbsOldMineCheckpoint(c.x,c.z)==false||!SafeHarborCheckpoint(-6,2.3f,true))return false;
    SetCheckpointPose(At(-6,2.3f),c.facing,c.view);CheckpointEvidence("harbor-mine-apron",-6,2.3f);return true;
   }
   SetCheckpointPose(At(c.x,c.z),c.facing,c.view);
   CheckpointEvidence("harbor",c.x,c.z);return true;
  }
  bool back=SafeHarborCheckpoint(c.returnX,c.returnZ,false);
  if(back)SetCheckpointPose(At(c.returnX,c.returnZ),c.returnFacing,c.returnView);
  if(!EnterCapital())return false;
  if(capitalGrid==null||!capitalGrid.TryHeight(c.x,c.z,out float h)){
   CheckpointEvidence("capital-fallback",CapitalArrival.x,CapitalArrival.z);return true;
  }
  SetCheckpointPose(CapitalOrigin+new V(c.x,h,c.z),c.facing,c.view);
  CheckpointEvidence("capital",c.x,c.z);return true;
 }
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void CheckpointEvidence(string scene,float x,float z){
  Debug.Log(FormattableString.Invariant($"SKYPORT_CHECKPOINT_RESTORED {scene} {x:F3} {z:F3}"));
 }
}
