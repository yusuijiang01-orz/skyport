using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pass {
 // Original touch language. Rows 0-2 hold attack/jump/roll states and
 // movement pad/thumb; row 3 holds the tide blade ready/pressed/cooling.
 const int TouchAttack=0,TouchJump=1,TouchRoll=2,TouchTideSkill=3,TouchGaleSkill=4;
 float touchAttackFlash,touchJumpFlash,touchRollFlash,touchSkillFlash,touchGaleFlash;
 void FlashTouch(int symbol){float end=Time.unscaledTime+.13f;if(symbol==TouchAttack)touchAttackFlash=end;else if(symbol==TouchJump)touchJumpFlash=end;else if(symbol==TouchRoll)touchRollFlash=end;else if(symbol==TouchTideSkill)touchSkillFlash=end;else if(symbol==TouchGaleSkill)touchGaleFlash=end;}
 void RequestJump(float buffer){jumpRequest=SpinPursuit?Max(buffer,.46f):buffer;FlashTouch(TouchJump);}
 void RequestRoll(float buffer){rollRequest=buffer;FlashTouch(TouchRoll);}
 bool TouchFlashing(int symbol)=>Time.unscaledTime<(symbol==TouchAttack?touchAttackFlash:symbol==TouchJump?touchJumpFlash:symbol==TouchRoll?touchRollFlash:symbol==TouchTideSkill?touchSkillFlash:touchGaleFlash);
 void DrawTouchAction(float x,float y,float radius,int symbol,bool held=false,float remaining=0){
  bool club=symbol==TouchAttack&&UsingHammer;
  bool spear=symbol==TouchAttack&&UsingSpear;
  bool photon=symbol==TouchAttack&&UsingPhoton;
  bool wheel=symbol==TouchAttack&&UsingWheel;
  if(club)remaining=hammerCooldown;
  bool pressed=held||TouchFlashing(symbol);bool cooling=remaining>0;
  if(!MineFocused)radius*=.81f;
  if(spear&&spearIcon||photon&&photonIcon||club&&hammerIcon||wheel&&wheelIcon){
   Box(new Rect(x-radius,y-radius,radius*2,radius*2),night,radius);
   Box(new Rect(x-radius,y-radius,radius*2,radius*2),pressed?mint:brass,radius,3);
   GUI.DrawTexture(new Rect(x-radius*.7f,y-radius*.7f,radius*1.4f,radius*1.4f),spear?spearIcon:photon?photonIcon:wheel?wheelIcon:hammerIcon,ScaleMode.ScaleToFit);
   if(spear)SpearCue(x,y,radius);
   if(photon)PhotonCue(x,y,radius);
   if(wheel)WheelCue(x,y,radius);
  }else if(symbol==TouchGaleSkill)GaleTile(pressed?1:cooling?2:0,x,y,radius*2);
  else TouchTile(symbol==TouchTideSkill?(pressed?13:cooling?14:12):(pressed?4:cooling?8:0)+symbol,x,y,radius*2);
  // Cooldown duration is real gameplay state, not a fake skill timer. The
  // original pictogram remains faintly visible, even while unavailable.
  if(cooling&&!pressed)Text(remaining.ToString("0.0"),x-radius,y,29,new Color(.96f,1,.95f,.98f),true,radius*2);
 }
 void DrawTouchJoystick(Vector2 center,float radius,Vector2 direction,bool moving){
  if(!Handheld&&!moving)return;
  if(!MineFocused)radius*=.85f;
  TouchTile(3,center.x,center.y,radius*2);
  TouchTile(moving?11:7,center.x+direction.x*radius*.63f,center.y-direction.y*radius*.63f,radius*.77f);
 }
}
