using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 float mineLeaveUntil;
 readonly Color mineInk=new Color(.045f,.057f,.063f,.82f),mineBronze=Hex(0xbca17b),minePaper=Hex(0xf6e6cc),mineHealth=Hex(0xc45d54),mineQuiet=Hex(0xa29d91);
 static Rect MineRect(MineHudLayout.Region b)=>new Rect(b.x,b.y,b.w,b.h);
 void MineLine(float x,float y,float w,Color c)=>Box(new Rect(x,y,w,1.3f),c,0);
 bool MineGuiButton(MineHudLayout.Region b,string label,bool selected=false){
  var target=MineRect(b);
  var r=new Rect(target.x,target.center.y-27,target.width,54);
  Box(r,selected?new Color(.19f,.16f,.11f,.92f):mineInk,5);
  MineLine(r.x+8,r.y+r.height-4,r.width-16,selected?minePaper:mineBronze);
  Text(label,r.x,r.center.y-1,22,minePaper,true,r.width);
  if(!GUI.Button(target,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void MineGauge(float x,float y,float width,float fraction,Color color,float height=9){
  Box(new Rect(x,y,width,height),new Color(.02f,.022f,.024f,.88f),1);
  float fill=(width-4)*Clamp01(fraction);
  if(fill>0)Box(new Rect(x+2,y+2,fill,height-4),color,1);
 }
 void MineRing(float x,float y,float radius,Color c,float border=1.5f){
  Box(new Rect(x-radius,y-radius,radius*2,radius*2),c,radius,border);
 }
 bool MineControl(MineHudLayout.Control b,int glyph,string label,bool pressed=false,bool cooling=false){
  var r=new Rect(b.x-b.r,b.y-b.r,b.r*2,b.r*2);
  Box(r,pressed?new Color(.35f,.26f,.12f,.8f):new Color(.045f,.055f,.058f,.58f),b.r);
  MineRing(b.x,b.y,b.r-1,pressed?minePaper:mineBronze,glyph==6?2.6f:1.6f);
  MineRing(b.x,b.y,b.r-7,new Color(.76f,.65f,.47f,.22f),1);
  if(cooling){Text(label,b.x-b.r,b.y,25,minePaper,true,b.r*2);}
  else{
   Glyph(glyph,b.x,b.y-6,b.r*1.17f);
   Text(label,b.x-b.r,b.y+b.r*.62f,20,minePaper,true,b.r*2);
  }
  // Touches are acquired once by Controls() using this same circle. Only mouse clicks dispatch here.
  bool clicked=GUI.Button(r,"",GUIStyle.none)&&Time.unscaledTime>=touchUntil;
  if(clicked)Cue(1);
  return clicked;
 }
 void DrawMineHUD(){
  var l=MineLayout;float w=l.width,h=l.height;
  var status=l.Status;
  Box(MineRect(status),mineInk,5);
  Text("生命",status.x+12,status.y+18,22,minePaper);
  Text(Clamp(hp,0,100)+" / 100",status.x+105,status.y+18,22,minePaper,true,114);
  MineGauge(status.x+12,status.y+36,status.w-24,hp/100f,hp<=25?hot:mineHealth,11);
  Text("武器 "+life.weaponRank+" 阶",status.x+12,status.y+59,20,minePaper);
  if(MineGuiButton(l.Auto,autoFight?"自动攻击":"手动攻击",!autoFight)&&Time.unscaledTime>=touchUntil)autoFight=!autoFight;
  bool leaveArmed=mineLeaveUntil>Time.unscaledTime;
  if(MineGuiButton(l.Leave,leaveArmed?"确认撤离":"撤离",leaveArmed)){
   if(leaveArmed){mineLeaveUntil=0;ExitQuarry("已撤离采石场");return;}
   mineLeaveUntil=Time.unscaledTime+3;Talk("再次点击撤离 · 放弃本轮");
  }

  var heading=l.Heading;
  // No large dialog-card: text shadows and a thin rail retain scene visibility.
  MineLine(heading.x+20,heading.y+6,heading.w-40,mineBronze);
  if(QuarryDuel){GuardianHUD();}
  else{
   Text(quarryStage==1?"旧采石场 · 入口":"旧采石场 · 矿脉",heading.x,heading.y+29,27,minePaper,true,heading.w);
   string progress=QuarryClear?MineRouteHint():quarryStage==1?"清理碎岩虫":MineRouteHint();
   if(quarryStage==2&&!QuarryClear&&quarryEnemies.Length>2&&quarryEnemies[2].hp>0){
    var elite=quarryEnemies[2];
    Text("矮人符文守护者",heading.x,heading.y+57,20,mineBronze,true,heading.w);
    MineGauge(w/2-162,heading.y+76,324,elite.hp/(float)elite.maxHp,mineHealth,11);
    Text("留意盾击连招与落石",heading.x,heading.y+101,19,minePaper,true,heading.w);
   }else Text(progress,heading.x,heading.y+68,22,minePaper,true,heading.w);
  }
  for(int i=1;i<=3;i++)Box(new Rect(w/2-44+(i-1)*32,heading.y+heading.h-7,24,3),i<=quarryStage?mineBronze:new Color(.67f,.66f,.64f,.26f),0);

  // Keep the middle of the screen free for the hero and enemy attack silhouettes.
  var fixedStick=l.Stick;
  Vector2 c=drag?new Vector2(Clamp((anchor.x-padL)/scale,66,W-66),Clamp(h-(anchor.y-padB)/scale,66,h-66)):new Vector2(fixedStick.x,fixedStick.y);
  float r=fixedStick.r;
  Box(new Rect(c.x-r,c.y-r,r*2,r*2),new Color(.045f,.055f,.058f,.32f),r);
  MineRing(c.x,c.y,r,mineBronze,1.6f);MineRing(c.x,c.y,r-7,new Color(.76f,.65f,.47f,.22f),1);
  Box(new Rect(c.x-22+stick.x*38,c.y-22-stick.y*38,44,44),new Color(.87f,.79f,.65f,.69f),22);
  if(MineControl(l.Roll,8,cool>0?cool.ToString("0.0"):"翻滚",false,cool>0))rollRequest=.25f;
  if(MineControl(l.Jump,7,"跳跃"))jumpRequest=.28f;
  if(MineControl(l.Attack,6,"攻击",touchHeld))Strike();

  DamageLabels();
  V p=hero.position;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||V.Distance(m.obj.position,p)>4.8f||QuarryDuel||m.bossRig!=null)continue;
   V a=cam.WorldToScreenPoint(m.obj.position+V.up*.95f);if(a.z<1)continue;
   Vector2 q=MapTouch(a);
   if(l.BlocksWorld(q.x,q.y,MineInteractVisible)||q.x<30||q.x>w-30||q.y<28||q.y>h-20)continue;
   Text(m.obj.name,q.x-52,q.y-17,15,minePaper,true,104);
   MineGauge(q.x-38,q.y,76,m.hp/(float)m.maxHp,mineHealth,8);
  }
  if(MineCacheNear&&MineGuiButton(l.Interact,"调查矿工补给",true))MineCacheUse();
  if(QuarryClear&&quarryStage==3&&MineGuiButton(l.Interact,"结算并返回",true))QuarryAdvance();
 }
 void GuardianHUD(){
  var boss=quarryEnemies[0];
  float w=W;
  string phase=step==0?"护甲 · "+guardianCracks+"/3 裂纹":guardianEnraged?"晶核过载":boss.exposed?"晶核暴露 · 输出窗口":"护甲已破";
  Text("矿晶巨兽",w/2-230,46,25,cream,true,460);
  Text(phase,w/2-230,72,17,cream,true,460);
  Box(new Rect(w/2-164,85,328,11),night,5);
  Box(new Rect(w/2-162,87,324f*boss.hp/boss.maxHp,7),boss.exposed?mint:hot,3);
  string hint=guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.Charge?"冲锋 · 横向离开红区":guardianMove==Rules.Move.SlamWarning?"震地 · 离开红圈":guardianMove==Rules.Move.SweepWarning?"横扫 · 侧滚":guardianMove==Rules.Move.Recovery?(step==0?"落空硬直 · 三段重击破甲":boss.exposed?"反击时机 · 第三击伤害更高":"硬直 · 抓紧输出"):"观察动作，不要贪刀";
  Text(hint,w/2-200,111,17,gold,true,400);
  if(guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.SlamWarning||guardianMove==Rules.Move.SweepWarning||guardianMove==Rules.Move.Recovery){
   float t=Clamp01(guardianTimer/Max(.01f,guardianDuration));
   Box(new Rect(w/2-94,124,188,6),night,3);
   Box(new Rect(w/2-92,125,184*t,4),guardianMove==Rules.Move.Recovery?mint:hot,2);
  }
 }
}
