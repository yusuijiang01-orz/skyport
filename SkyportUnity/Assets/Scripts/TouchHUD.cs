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
  bool pressed=held||TouchFlashing(symbol);bool cooling=remaining>0;
  if(!MineFocused&&symbol<=TouchRoll){
   float d=radius*(pressed?1.84f:2.08f);
   Box(new Rect(x-d*.434f,y-d*.41f,d*.868f,d*.868f),new Color(0,0,0,.4f),d/2);
   Emblem(symbol==TouchAttack?Trim.Sword:symbol==TouchJump?Trim.Jump:Trim.Dash,x,y,d);
   if(cooling&&!pressed){
    Box(new Rect(x-d*.384f,y-d*.384f,d*.768f,d*.768f),new Color(.01f,.06f,.1f,.77f),d/2);
    Text(remaining.ToString("0.0"),x-radius,y,29,cream,true,radius*2);
   }
   return;
  }
  if(symbol==TouchGaleSkill)GaleTile(pressed?1:cooling?2:0,x,y,radius*2);
  else TouchTile(symbol==TouchTideSkill?(pressed?13:cooling?14:12):(pressed?4:cooling?8:0)+symbol,x,y,radius*2);
  // Cooldown duration is real gameplay state, not a fake skill timer. The
  // original pictogram remains faintly visible, even while unavailable.
  if(cooling&&!pressed)Text(remaining.ToString("0.0"),x-radius,y,29,new Color(.96f,1,.95f,.98f),true,radius*2);
 }
 void DrawTouchJoystick(Vector2 center,float radius,Vector2 direction,bool moving){
  if(!MineFocused){
   float x=center.x,y=center.y,r=radius*.87f;
   Box(new Rect(x-r,y-r,2*r,2*r),new Color(.015f,.075f,.13f,.44f),r);
   Box(new Rect(x-r+9,y-r+9,2*r-18,2*r-18),new Color(.99f,.87f,.62f,.6f),r-9,1.5f);
   Emblem(Trim.Pad,x,y,radius*2);
   Emblem(Trim.Pearl,x+direction.x*radius*.58f,y-direction.y*radius*.58f,radius*.66f);
   return;
  }
  TouchTile(3,center.x,center.y,radius*2);
  TouchTile(moving?11:7,center.x+direction.x*radius*.63f,center.y-direction.y*radius*.63f,radius*.77f);
 }
}
