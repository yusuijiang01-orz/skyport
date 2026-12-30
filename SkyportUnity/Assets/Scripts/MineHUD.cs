using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 float mineLeaveUntil;
 readonly Color mineInk=new Color(.04f,.096f,.106f,.82f),mineBronze=Hex(0xdcbc85),minePaper=Hex(0xf6e6cc),mineHealth=Hex(0xc45d54),mineQuiet=Hex(0xa29d91);
 static Rect MineRect(MineHudLayout.Region b)=>new Rect(b.x,b.y,b.w,b.h);
 void MineLine(float x,float y,float w,Color c)=>Box(new Rect(x,y,w,1.3f),c,0);
 bool MineGuiButton(MineHudLayout.Region b,string label,bool selected=false){
  var target=MineRect(b);
  var r=new Rect(target.x,target.center.y-27,target.width,54);
  Box(r,selected?new Color(.10f,.24f,.23f,.93f):mineInk,2);
  MineLine(r.x,r.y,r.width,mineBronze);
  MineLine(r.x,r.y+r.height-1,r.width,selected?minePaper:mineBronze);
  Text(label,r.x,r.center.y-1,22,minePaper,true,r.width);
  if(!GUI.Button(target,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void MineGauge(float x,float y,float width,float fraction,Color color,float height=9){
  Box(new Rect(x,y,width,height),new Color(.02f,.022f,.024f,.88f),1);
  float fill=(width-4)*Clamp01(fraction);
  if(fill>0)Box(new Rect(x+2,y+2,fill,height-4),color,1);
 }
 bool MineControl(MineHudLayout.Control b,int symbol,bool held=false,float remaining=0){
  var r=new Rect(b.x-b.r,b.y-b.r,b.r*2,b.r*2);
  DrawTouchAction(b.x,b.y,b.r,symbol,held,remaining);
  if(PressAndHoldWeapon&&symbol==TouchAttack)return false;
  // Touch acquisition uses the exact same hit circles in Controls(); this
  // GUI button is the desktop mouse path only.
  bool clicked=GUI.Button(r,"",GUIStyle.none)&&Time.unscaledTime>=touchUntil;
  if(clicked){FlashTouch(symbol);Cue(1);}
  return clicked;
 }
 void DrawMineHUD(){
  var l=MineLayout;float w=l.width,h=l.height;
  var status=l.Status;
  FaceMedallion(new Rect(10,18,78,78));
  Box(MineRect(status),night,3);
  Text("生命",status.x+12,status.y+18,22,minePaper);
  Text(Clamp(hp,0,100)+" / 100",status.x+105,status.y+18,22,minePaper,true,114);
  MineGauge(status.x+12,status.y+36,status.w-24,hp/100f,hp<=25?hot:mineHealth,11);
  Text(UsesForgedWeapon?EquippedName:"武器 "+life.weaponRank+" 阶",status.x+12,status.y+59,20,minePaper);
  if(CanSwitchWeapon){
   var swap=new Rect(l.Auto.x+l.Auto.w+7,l.Auto.y,153,l.Auto.h);
   Box(new Rect(swap.x,swap.center.y-27,swap.width,54),mineInk,3);
   Text(SwitchLabel,swap.x,swap.center.y,19,mineBronze,true,swap.width);
   if(GUI.Button(swap,"",GUIStyle.none))EquipWeapon(NextWeapon);
  }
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
  else if(depthHall>0)DrawDepthHeading(heading.x,heading.y,heading.w);
  else{
   Text(quarryStage==1?"旧采石场 · 入口":ForkPending?"旧采石场 · 断桥":"旧采石场 · 矿脉",heading.x,heading.y+29,27,minePaper,true,heading.w);
   string progress=MineRouteHint();
   if(quarryStage==2&&!ForkPending&&!QuarryClear&&quarryEnemies.Length>2&&quarryEnemies[2].hp>0){
    var elite=quarryEnemies[2];
    Text("矮人符文守护者",heading.x,heading.y+57,20,mineBronze,true,heading.w);
    MineGauge(w/2-162,heading.y+76,324,elite.hp/(float)elite.maxHp,mineHealth,11);
    if(elite.windup>0)MineGauge(w/2-162,heading.y+88,324,elite.windup/Max(.01f,elite.dwarfDuration),mineBronze,6);
    Text(progress,heading.x,heading.y+105,19,minePaper,true,heading.w);
   }else Text(progress,heading.x,heading.y+68,22,minePaper,true,heading.w);
  }
  if(mineTurnLeft<=0&&!ForkPending&&!QuarryClear&&depthHall==0&&quarryStage>=2){
   int index=quarryStage==3?0:2;
   if(index<quarryEnemies.Length&&quarryEnemies[index] is Mob target&&target.hp>0&&target.obj&&target.obj.gameObject.activeInHierarchy){
    V screen=cam.WorldToViewportPoint(target.center+V.up*.7f);
    if(screen.z<=0||screen.x<.06f||screen.x>.94f||screen.y<.06f||screen.y>.94f){
     var refocus=new MineHudLayout.Region(l.Leave.x,106,l.Leave.w,74);
     if(MineGuiButton(refocus,"转向首领"))FrameMineEnemy(target);
    }
   }
  }
  int sections=Below?7:3;
  int progressIndex=quarryStage==3?sections:quarryStage+depthHall;
  for(int i=1;i<=sections;i++)Box(new Rect(w/2-(sections*16-4)+(i-1)*32,heading.y+heading.h-7,24,3),i<=progressIndex?mineBronze:new Color(.67f,.66f,.64f,.26f),0);

  // Keep the middle of the screen free for the hero and enemy attack silhouettes.
  var fixedStick=l.Stick;
  Vector2 c=drag?new Vector2(Clamp((anchor.x-padL)/scale,66,W-66),Clamp(h-(anchor.y-padB)/scale,66,h-66)):new Vector2(fixedStick.x,fixedStick.y);
  DrawTouchJoystick(c,fixedStick.r,stick,drag);
  if(MineControl(l.Roll,TouchRoll,false,cool))RequestRoll(.25f);
  if(MineControl(l.Jump,TouchJump))RequestJump(.28f);
  if(MineControl(l.Attack,TouchAttack,touchHeld||iaiMouse))Strike();
  IaiMeter();
  // A transient gold rim on the existing attack button, not a new hit region.
  if(!UsingSpear&&!UsingPhoton&&!UsingWheel&&CounterReady(Axis())){
   var a=l.Attack;float r=a.r-3;
   Box(new Rect(a.x-r,a.y-r,r*2,r*2),new Color(1f,.76f,.36f,.96f),r,4);
  }
  // Cyan is a launch follow-up, distinct from the gold perfect-dodge cue.
  if(!UsingSpear&&!UsingPhoton&&!UsingWheel&&(PursuitJumpReady||PursuitStrikeReady)){
   bool jump=PursuitJumpReady;
   var a=jump?l.Jump:l.Attack;float r=a.r-3;
   if(SpinPursuit||Flying&&CrawlerPursuitTarget()?.spinLift==true)
    Text(jump?"击飞 · 跳跃":"追击 · 攻击",a.x-76,a.y-r-15,17,mint,true,152);
   Box(new Rect(a.x-r,a.y-r,r*2,r*2),new Color(.36f,.90f,1f,.96f),r,4);
  }
  if(UsesSwordSkills&&MineControl(l.TideSkill,TouchTideSkill,false,tideCooldown))RequestTideSkill();
  int tideRank=!UsesSwordSkills?0:TideSkillRules.Rank(life.tideRank);
  for(int i=0;i<tideRank;i++){
   float px=l.TideSkill.x+(i-(tideRank-1)*.5f)*12;
   Box(new Rect(px-4,l.TideSkill.y+l.TideSkill.r*.70f-4,8,8),mineHealth,4);
  }
  if(UsesSwordSkills&&l.galeUnlocked&&MineControl(l.GaleSkill,TouchGaleSkill,false,galeCooldown))RequestGaleSkill();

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
  if(MineCacheNear){
   if(MineGuiButton(l.Interact,"补给 +20 · F",true))MineCacheUse();
  }else if(ExpeditionAction){
   if(depthHall==1){
    var b=l.Interact;
    if(MineGuiButton(new MineHudLayout.Region(b.x,b.y,132,b.h),"左轨 · F",true))DepthUse(-1);
    if(MineGuiButton(new MineHudLayout.Region(b.x+138,b.y,132,b.h),"右轨 · G",true))DepthUse(1);
   }else if(MineGuiButton(l.Interact,ExpeditionButton,true))UseExpeditionAction();
  }else if(QuarryClear&&quarryStage==3&&MineGuiButton(l.Interact,"结算并返回 · F",true))QuarryAdvance();
 }
 void GuardianHUD(){
  var boss=quarryEnemies[0];
  float w=W;
  string phase=guardianStage==1?"1 · 试探":step==0?"2 · 晶甲 "+guardianCracks+"/3 裂纹":guardianEnraged?"3 · 碎甲狂袭":boss.exposed?"晶核暴露 · 输出窗口":"护甲已破";
  Text("矿晶巨兽",w/2-230,46,25,cream,true,460);
  Text(phase,w/2-230,72,17,cream,true,460);
  Box(new Rect(w/2-164,85,328,11),night,5);
  Box(new Rect(w/2-162,87,324f*boss.hp/boss.maxHp,7),boss.exposed?mint:hot,3);
  string hint=guardianMove==Rules.Move.Pounce?"扑击 · 离开落点":guardianMove==Rules.Move.Shock?"晶浪 · 跳起":guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.Charge?"冲锋 · 横向离开红区":guardianMove==Rules.Move.SlamWarning?"震地 · 离开红圈":guardianMove==Rules.Move.SweepWarning?"横扫 · 侧滚":guardianMove==Rules.Move.Recovery?(step==0?"硬直 · 风刃或第三刀裂甲":boss.exposed?"反击时机 · 第三击伤害更高":"硬直 · 抓紧输出"):"观察动作，不要贪刀";
  if(echoTime>0)hint="余震 · 靠近中心或跳起";
  if(rockTime>0)hint="落石锁定 · 离开红圈";
  if(QuarryClear)hint=veinBroken?"琥珀 ×2 · 可强化武器或进货":"琥珀 ×1 · 可强化武器或进货";
  else if(step==0&&guardianMove==Rules.Move.Wait)hint="引巨兽撞柱，锁定后侧闪";
  Text(hint,w/2-200,111,17,gold,true,400);
  if(guardianMove==Rules.Move.Pounce||guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.SlamWarning||guardianMove==Rules.Move.SweepWarning||guardianMove==Rules.Move.Recovery){
   float t=Clamp01(guardianTimer/Max(.01f,guardianDuration));
   Box(new Rect(w/2-94,124,188,6),night,3);
   Box(new Rect(w/2-92,125,184*t,4),guardianMove==Rules.Move.Recovery?mint:hot,2);
  }
 }
}
