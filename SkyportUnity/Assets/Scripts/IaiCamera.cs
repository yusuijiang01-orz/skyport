using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 float iaiCameraLift;
 // Only the render pass sees the lens pulse. Input, pinch zoom, room
 // transitions and saved cameras always use the player's actual FOV.
 bool iaiLensActive;
 float iaiBaseFov;
 static readonly int iaiIrisId=Shader.PropertyToID("_IaiIris");
 float IaiIris(){
  if(iaiPunch<=0||QuietIai||!UsingIai||page!=0||inspect)return 0;
  float u=1-iaiPunch/iaiPunchTime;
  float squeeze=(.59f+.41f*IaiEase(0,.15f,u))*(1-IaiEase(.15f,.40f,u));
  float rebound=IaiEase(.27f,.51f,u)*(1-IaiEase(.51f,1,u));
  return iaiPunchSize*(squeeze-.39f*rebound);
 }
 void IaiLensIn(Camera c){
  if(c!=cam||iaiLensActive)return;
  float iris=IaiIris();
  if(Abs(iris)<.0001f)return;
  iaiBaseFov=c.fieldOfView;iaiLensActive=true;
  c.fieldOfView=iaiBaseFov*(1-.127f*iris);
  Shader.SetGlobalFloat(iaiIrisId,Max(0,iris));
 }
 void IaiLensOut(Camera c){
  if(!iaiLensActive||c!=cam)return;
  if(c)c.fieldOfView=iaiBaseFov;
  Shader.SetGlobalFloat(iaiIrisId,0);iaiLensActive=false;
 }
 void IaiCamera(){
  if(page!=0||inspect||FishingActive||bucketMenu)return;
  Transform lens=cam.transform;
  V offset=IaiFrameOffset();
  lens.position+=offset;
  if(act==Act.Iai&&iaiMove==IaiMove.Draw)lens.position+=V.up*(.54f*iaiRise);
  if(QuietIai)return;
  if(act==Act.Iai){
   float t=current.t;
   bool rush=iaiMove==IaiMove.Flash;
   float end=t-(rush?iaiFinish:iaiContact);
   float release=1-IaiEase(.068f,.39f,end);
   float push,side,roll;
   if(rush){
    float enter=IaiEase(IaiFlashStart,.254f,t);
    float dash=Sin(PI*IaiEase(.053f,.242f,t));
    float finish=IaiEase(-.179f,-.015f,end);
    float drift=IaiEase(.27f,1.114f,t);
    push=.23f*enter-.42f*dash+.23f*finish;
    side=enter*(1.12f+.52f*drift+.23f*finish)*iaiCameraSide;
    roll=enter*(-2.35f+3.87f*drift-4.1f*finish);
   }else{
    float power=iaiMove==IaiMove.Moon?1:.42f+.13f*iaiCut;
    float enter=IaiEase(0,.145f,t)*IaiEase(-.37f,-.023f,end);
    push=.62f*enter*power;
    side=.42f*power*enter*iaiCameraSide;
    roll=-1.56f*power*enter;
    if(iaiCut>0){
     float arc=Sin(PI*IaiEase(-.206f,.20f,end))*(iaiCut%2==0?1:-1);
     side+=.32f*arc;roll+=2.1f*arc;
     // Open a side view before the crossing so the rising shell cannot
     // cover the returning hand. Ease out during the final sweep.
     float orbitIn=iaiCut==1?IaiEase(-.15f,.14f,end):1;
     float orbitOut=iaiCut==4?1-IaiEase(-.26f,.09f,end):1;
     side+=.69f*iaiCameraSide*orbitIn*orbitOut;
     push+=.10f*orbitIn*orbitOut;
    }
   }
   // Shift the framing towards the duel without taking aim away from the player.
   float scale=release*(MineFocused?1:.55f);
   V pivot=hero.position+offset+V.up*.88f;
   Quaternion pan=Quaternion.AngleAxis(-side*14*scale,V.up);
   V eye=pivot+pan*(lens.position-pivot+lens.forward*(push*scale));
   if(!rush)eye+=V.ProjectOnPlane(iaiFacing,pan*lens.forward)*(.36f*Max(push,0)*scale);
   if(ContinuousMine&&naturalMine&&naturalNav.TryHeight(eye.x-MineOrigin.x,eye.z-MineOrigin.z,out float floor))
    eye.y=Max(eye.y,MineOrigin.y+floor+.52f);
   float tilt=rush?-.91f*iaiCameraLift*scale:0;
   lens.SetPositionAndRotation(eye,pan*lens.rotation*Quaternion.Euler(tilt,0,roll*scale));
  }
  // Meter runs on real time during hit stop. A single directional kick,
  // an opposing rebound and a softer settle, only on a confirmed contact.
  if(iaiPunch<=0)return;
  float u=1-iaiPunch/iaiPunchTime;
  float gain=iaiPunchSize*(1-u)*(1-u);
  V tangent=lens.right*Cos(iaiPunchAngle)+lens.up*Sin(iaiPunchAngle);
  lens.position+=gain*(tangent*(.068f*Cos(13*u))+lens.up*(.037f*Sin(16*u))-lens.forward*(.176f*Cos(7*u)));
  lens.rotation*=Quaternion.Euler(-.57f*gain*Sin(11*u),0,1.12f*gain*Cos(12*u));
 }
}
