using UnityEngine;
using static Form;
using static UnityEngine.Mathf;

public partial class Pass {
 // Touch controls stay in the same safe-area coordinates used by Controls.
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern int HarborTouchDevice();
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern int HarborLowMemory();
#endif
 bool touchDevice;
 bool LowMemoryBoot {get{
#if UNITY_WEBGL && !UNITY_EDITOR
  return HarborLowMemory()!=0;
#else
  return false;
#endif
 }}
 void DetectDisplay(){
  touchDevice=Application.isMobilePlatform;
#if UNITY_WEBGL && !UNITY_EDITOR
  touchDevice|=HarborTouchDevice()!=0;
#endif
 }
 bool Handheld => touchDevice || Input.touchCount>0 || (touchUntil>0 && Time.unscaledTime<touchUntil+15);
 Rect LocalChart => Handheld ? new Rect(70,4,202,202) : new Rect(34,Ht-188,158,158);
 Texture2D veil;
 void FadeInk(Rect rect,float opacity){
  if(Event.current.type!=EventType.Repaint)return;
  if(!veil){
   veil=new Texture2D(128,32,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
   for(int j=0;j<32;j++)for(int i=0;i<128;i++)
    veil.SetPixel(i,j,new Color(1,1,1,(1-SmoothStep(0,1,i/127f))*SmoothStep(0,1,Min(j,31-j)/6f)));
   veil.Apply(false,true);
  }
  GUI.DrawTexture(rect,veil,ScaleMode.StretchToFill,true,0,new Color(.028f,.064f,.071f,opacity),0,0);
 }
 void QuestLine(string title,string detail){
  float x=Handheld?35:98, y=Handheld?219:43;
  FadeInk(new Rect(0,y-36,x+367,104),.78f);
  if(!Handheld)FaceMedallion(new Rect(24,26,61,61));
  if(Handheld)AtlasGem(x-15,y,6,brass);
  Box(new Rect(x,y+18,177,1),new Color(.92f,.8f,.52f,.72f),0);
  Text(title,x,y,Min(Handheld?25:22,273/Max(1,title.Length)),cream,false,280);
  Text(detail,x,y+35,Min(Handheld?19:17,292/Max(1,detail.Length)),Color.white,false,295);
 }
 void FaceMedallion(Rect r){
  Box(r,night,r.width/2);
  GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),portrait,ScaleMode.ScaleAndCrop,true,0,Color.white,0,r.width/2-3);
  Box(r,brass,r.width/2,1.35f);
  AtlasGem(r.center.x,r.yMax,4,cream);
 }
 void CompassTrack(float angle,float meters){
  float cx=W/2,y=37,span=Min(195,W*.155f);
  Box(new Rect(cx-span-12,y-3,span*2+24,8),new Color(.03f,.05f,.06f,.28f),4);
  Box(new Rect(cx-span,y,span*2,1.1f),cream,0);
  for(int i=0;i<24;i++){
   float dx=DeltaAngle(orbit,i*15f)*span/91;
   if(Abs(dx)>span)continue;
   if(i%6==0)Text(i==0?"N":i==6?"E":i==12?"S":"W",cx+dx-18,y-16,16,cream,true,36);
   float h=i%3==0?7:3;
   Box(new Rect(cx+dx-.65f,y-h,1.3f,h),cream,0);
  }
  AtlasGem(cx,y+1,4,night);
  float mark=cx+Clamp(angle/91,-1,1)*span;
  AtlasGem(mark,y,7,Hex(0xffdc89));
  Box(new Rect(mark-31,y+12,62,23),night,11);
  Text(RoundToInt(meters)+" m",mark-31,y+23,15,cream,true,62);
  if(GUI.Button(new Rect(cx-36,8,72,68),"",GUIStyle.none)){Cue(1);orbit=0;}
 }
 bool KeyAction(int symbol,bool held,float remaining){
  int column=symbol==TouchAttack?0:symbol==TouchRoll?1:2;
  string key=symbol==TouchAttack?"J":symbol==TouchRoll?"K":"空格";
  string verb=symbol==TouchAttack?"攻击":symbol==TouchRoll?"闪避":"跳跃";
  float x=W-308+column*96,y=Ht-59;
  var rect=new Rect(x,y,92,38);
  bool lit=held||TouchFlashing(symbol)||rect.Contains(Event.current.mousePosition);
  Box(rect,lit?enamel:new Color(.027f,.06f,.069f,.62f),5);
  Box(new Rect(x+6,y+6,35,26),lit?mint:brass,3,1);
  Text(key,x+6,y+19,15,cream,true,35);
  Text(remaining>0?remaining.ToString("0.0"):verb,x+41,y+19,16,cream,true,49);
  if(PressAndHoldWeapon&&symbol==TouchAttack)return false;
  if(!GUI.Button(rect,"",GUIStyle.none))return false;
  FlashTouch(symbol);Cue(1);return true;
 }
}
