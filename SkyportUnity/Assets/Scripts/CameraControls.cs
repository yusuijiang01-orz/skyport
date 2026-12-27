using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 float cameraPitch;
 int pinchFingerA=-1,pinchFingerB=-1;
 float pinchSpan;
 bool cameraPinchedThisFrame;
 void ResetCameraPinch(){pinchFingerA=pinchFingerB=-1;pinchSpan=0;}
 bool CameraFreeTouch(Touch t,bool allowIdleMove=false){
  if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled||(t.fingerId==moveFinger&&!allowIdleMove)||t.fingerId==attackFinger||t.fingerId==hotbarFinger)return false;
  var q=MapTouch(t.position);
  // Allow the center of the image for a two-finger pinch, but never claim the
  // joystick, skill buttons, hotbar, map, or interaction prompts.
  if(q.x<W*.22f||q.x>W*.83f||q.y<Ht*.18f||q.y>Ht*.74f)return false;
  if(MineFocused)return !MineLayout.BlocksWorld(q.x,q.y,MineInteractVisible);
  if(HotbarRect.Contains(q)||TownGoalVisible&&townGoalRect.Contains(q)||ReliefNoticeVisible&&ReliefNoticeRect.Contains(q)||DockContext&&DockTalkRect.Contains(q))return false;
  if(AtFishingSpot&&(FishButton.Contains(q)||FishExit.Contains(q)))return false;
  var d=new Vector2(W-q.x,Ht-q.y);
  if(Vector2.Distance(d,attackPos)<102||Vector2.Distance(d,rollPos)<82||Vector2.Distance(d,jumpPos)<82)return false;
  return true;
 }
 void ZoomCamera(float ratio){if(cam!=null){float old=cam.fieldOfView;cam.fieldOfView=CameraGestureRules.PinchFov(old,ratio);if(Abs(cam.fieldOfView-old)>.01f)CameraGestureTrace("zoom",old);}}
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void CameraGestureTrace(string kind,float old=0){if(!checking)Debug.Log("CAMERA_TOUCH_"+kind+" fov="+cam.fieldOfView.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" pitch="+cameraPitch.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" yaw="+orbit.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" old="+old.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));}
 // Called before Controls claims touches. An established movement or attack
 // finger always keeps ownership, so normal two-finger combat is unaffected.
 bool CameraPinchInput(){
  cameraPinchedThisFrame=false;
  if(page!=0||inspect||walletOpen){ResetCameraPinch();return false;}
  int count=Input.touchCount;
  if(pinchFingerA>=0){
   bool a=false,b=false;Vector2 p=default,q=default;
   for(int i=0;i<count;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)continue;if(t.fingerId==pinchFingerA){a=true;p=t.position;}if(t.fingerId==pinchFingerB){b=true;q=t.position;}}
   cameraPinchedThisFrame=true;lookFinger=-1;
   if(!a||!b){ResetCameraPinch();return true;}
   float span=Vector2.Distance(p,q);
   if(span>scale*18&&pinchSpan>scale*18)ZoomCamera(span/pinchSpan);
   pinchSpan=span;return true;
  }
  if(count!=2||attackFinger>=0||hotbarFinger>=0)return false;
  var first=Input.GetTouch(0);var second=Input.GetTouch(1);
    // Browsers often report the two touch-start events in adjacent frames.
  // A stationary central-world first finger may have acquired the dynamic
  // joystick on frame one; hand it off only before genuine locomotion.
  bool idleA=moveFinger==first.fingerId&&Vector2.Distance(first.position,anchor)<scale*28&&stick.magnitude<.25f;
  bool idleB=moveFinger==second.fingerId&&Vector2.Distance(second.position,anchor)<scale*28&&stick.magnitude<.25f;
  if(moveFinger>=0&&!idleA&&!idleB)return false;
  if(!CameraFreeTouch(first,idleA)||!CameraFreeTouch(second,idleB))return false;
  float initial=Vector2.Distance(first.position,second.position);if(initial<scale*18)return false;
  if(idleA||idleB){moveFinger=-1;drag=false;stick=Vector2.zero;}pinchFingerA=first.fingerId;pinchFingerB=second.fingerId;pinchSpan=initial;lookFinger=-1;lookActive=false;cameraPinchedThisFrame=true;CameraGestureTrace("pinch-begin");return true;
 }
 V CameraOrbitOffset(V local,bool confined=false){float pitch=confined?CameraGestureRules.ConfinedPitch(cameraPitch):cameraPitch;return Quaternion.Euler(pitch,0,0)*local;}
 float CameraBackDistance(V local)=>Max(.15f,Abs(local.z));
#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
 void PreviewCameraGesture(string scenario){
  if(InQuarry)ExitQuarry("");if(CapitalExploring)LeaveCapital();V point=scenario.EndsWith("inside")?At(0,-53):At(.55f,-41);PreviewAssert(Free(point.x,point.z),"camera test player must occupy traversable floor");hero.position=point;orbit=0;cameraPitch=0;lookFinger=-1;cam.fieldOfView=48;Follow();var before=cam.transform.position;
  // Preserve the established horizontal gesture's exact dead zone and rate.
  var q=new Vector2(W*.64f,Ht*.5f);BeginLook(87,q);MoveLook(q+Vector2.right*6);PreviewAssert(orbit==0&&cameraPitch==0,"look dead zone regression");MoveLook(q+Vector2.right*116);PreviewAssert(Abs(orbit-21)<.01f&&cameraPitch==0,"horizontal drag regression");lookFinger=-1;orbit=0;
  BeginLook(88,q);MoveLook(q+Vector2.up*116);PreviewAssert(cameraPitch< -15&&Abs(orbit)<.01f,"vertical swipe ignored or yaw changed");lookFinger=-1;Follow();PreviewAssert(cam.transform.position.y<before.y-.05f,"upward view did not move actual camera");
  ZoomCamera(1.35f);PreviewAssert(cam.fieldOfView<40&&cam.fieldOfView>=CameraGestureRules.MinFov,"spread did not narrow actual fov");float zoomIn=cam.fieldOfView;ZoomCamera(.75f);PreviewAssert(cam.fieldOfView>zoomIn&&cam.fieldOfView<=CameraGestureRules.MaxFov,"pinch in did not widen actual fov");
  if(scenario.EndsWith("down")){cameraPitch=22;cam.fieldOfView=48;Follow();PreviewAssert(cam.transform.position.y>before.y,"downward view did not raise actual camera");}
  if(scenario.EndsWith("inside"))PreviewAssert(cam.transform.position.y>=quay+.45f&&cam.transform.position.y<=quay+3.45f,"indoor camera exceeded floor/ceiling");
  if(scenario.EndsWith("zoom")){cameraPitch=0;cam.fieldOfView=CameraGestureRules.PinchFov(48,1.7f);Follow();}
  fade=0;Debug.Log("CAMERA_GESTURE_REAL_PASS "+scenario+" pitch="+cameraPitch+" fov="+cam.fieldOfView+" yaw="+orbit+" camera="+cam.transform.position);
 }
#endif
}
