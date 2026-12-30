using UnityEngine;
using System;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass{
 Texture2D portrait;Font font;
 Color night=new Color(.03f,.073f,.081f,.79f),cream=Hex(0xfff1d7),mint=Hex(0xaddaca),hot=Hex(0xff936c);
 GUIStyle letters;
 float scale=>Min((Screen.width-padL-padR)/1180f,(Screen.height-padT-padB)/720f);
 float W=>(Screen.width-padL-padR)/scale;
 float Ht=>(Screen.height-padT-padB)/scale;
 bool hidden;

 // Brass compass fittings shared by the town HUD and both travel guides.
 static readonly Color brass=Hex(0xdec08c),enamel=Hex(0x20383c);
 void AtlasGem(float x,float y,float size,Color core){
  var old=GUI.matrix;
  GUI.matrix=old*Matrix4x4.TRS(new V(x,y,0),Quaternion.Euler(0,0,45),V.one);
  Box(new Rect(-size,-size,size*2,size*2),brass,1);
  Box(new Rect(-size*.59f,-size*.59f,size*1.18f,size*1.18f),core,1);
  GUI.matrix=old;
 }
 // Coordinates are measured in the 1536 x 1024 artwork, from the top left.
 enum Trim { Sword,Jump,Dash,Menu,Map,Face,Quest,Action,Pad,Pearl,Hoe,Water,Seed,Compass,Slot,Active,Empty,Anchor,Star,Jewel }
 Texture2D portEnamel;
 static readonly Rect[] trimUV={
  Crop(24,15,244,244),Crop(278,15,240,244),Crop(526,15,239,244),
  Crop(775,15,236,244),Crop(1020,15,240,244),Crop(1270,15,245,244),
  Crop(32,270,704,225),Crop(777,309,740,154),
  Crop(22,508,244,243),Crop(324,567,135,136),
  Crop(532,529,200,198),Crop(767,528,238,197),Crop(1057,526,187,198),
  Crop(1282,515,226,228),Crop(35,774,217,215),Crop(285,774,218,215),
  Crop(535,774,218,215),Crop(806,786,177,200),Crop(1038,775,210,213),Crop(1323,788,145,184)
 };
 static Rect Crop(float x,float y,float w,float h)=>new Rect(x/1536,(1024-y-h)/1024,w/1536,h/1024);
 void Paint(Trim id,Rect rect){
  if(Event.current.type==EventType.Repaint)GUI.DrawTextureWithTexCoords(rect,portEnamel,trimUV[(int)id]);
 }
 void Emblem(Trim id,float x,float y,float size)=>Paint(id,new Rect(x-size/2,y-size/2,size,size));
 bool PortAction(Rect r,string label){
  bool focus=r.Contains(Event.current.mousePosition);
  Rect plate=new Rect(r.x+4,r.y+6,r.width-8,r.height-12);
  if(!Handheld&&r.width>260)plate=new Rect(r.center.x-120,r.center.y-21,240,42);
  Linen(plate,focus?Hex(0x315550):new Color(.032f,.085f,.086f,.92f));
  BookRule(plate.x,plate.y,plate.width,.87f);
  BookRule(plate.x,plate.yMax,plate.width,.64f);
  float px=plate.x+19+(focus?3:0);
  Stroke(px-4,plate.center.y-5,px+1,plate.center.y,paperGold,1.65f);
  Stroke(px+1,plate.center.y,px-4,plate.center.y+5,paperGold,1.65f);
  int size=Min(Handheld?22:19,FloorToInt((plate.width-32)/Max(1,label.Length)));
  Text(label,plate.x+9,plate.center.y,Max(14,size),cream,true,plate.width-12);
  if(!GUI.Button(r,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void AtlasPanel(Rect r,float radius){
  Book(r);
 }
 void AtlasGuide(float x,float y,string title){
  Book(new Rect(x,y,1044,638));
  Rose(x+53,y+41,18,true);Heading(title,x+89,y+41,34,cream,false,450);
  BookRule(x+32,y+76,980,.65f);
 }
 void SetupUI(){
  DetectDisplay();
  portEnamel=Resources.Load<Texture2D>("PortEnamel");
  portrait=Resources.Load<Texture2D>("MioPortrait");
#if UNITY_WEBGL && !UNITY_EDITOR
  font=Resources.Load<Font>("NotoSansCJKsc");
#else
  font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"},20);
#endif
  BindJournal();
 }
 Rect autoRect=>Handheld?new Rect(28,(LogOn||CommissionJourney)&&!Safe?342:295,158,64):new Rect(96,(LogOn||CommissionJourney)&&!Safe?155:106,134,41);
 Rect townGoalRect=>Handheld?new Rect(35,277,278,57):new Rect(95,99,230,51);
  bool DockContext=>hero!=null&&!PrologueActive&&!InQuarry&&!CapitalExploring&&Safe&&!inspect&&!Inside&&!aboard&&walking==null&&DockEntranceNear(Place("dock"));
  Rect DockTalkRect=>new Rect(W/2-145,Ht-229,290,64);
  bool DeliveryAtDestination=>state.parcel&&DockEntranceNear(Place("bread"));
  bool GardenContext=>hero!=null&&page==0&&!PrologueActive&&!InQuarry&&!CapitalExploring&&Safe&&!inspect&&!Inside&&!aboard&&walking==null&&!OnCauseway&&(InBed||AtPump);
  bool GardenSaleGuide=>GardenContext&&Merchandise()>0;
  bool TownGoalVisible=>LogOn?walking==null:GardenContext?GardenSaleGuide:!bridgeHint&&!DockContext&&!InQuarry&&!CapitalExploring&&page==0&&(DeliveryRouteVisible&&!DeliveryAtDestination||!state.parcel&&!state.delivery&&(JourneyChoices||MerchantGuideVisible||CapitalGuideVisible));
  bool MerchantGuideVisible=>hero!=null&&page==0&&!PrologueActive&&!InQuarry&&!CapitalExploring&&Safe&&!inspect&&!Inside&&!aboard&&walking==null&&pin==null&&!state.parcel&&!state.delivery;
  int MerchantOpeningCapital=>data.shop+9;
  string MerchantGuideLabel=>life.shops>0?"经营商铺  >":state.cash>=MerchantOpeningCapital?"开店 · 第一批进货  >":"开店资金  "+Coins(state.cash)+" / "+MerchantOpeningCapital+" 金";
  void GuideMerchant()=>Navigate(Place(life.shops>0||state.cash>=MerchantOpeningCapital?"shop":"dock"));
 bool DeliveryRouteVisible=>hero!=null&&page==0&&!InQuarry&&!CapitalExploring&&Safe&&!inspect&&walking==null&&state.parcel&&!state.delivery;
 bool GrowthAffordable=>WeaponProgression.CanUpgrade(life.weaponRank,state.cash)||TideSkillRules.TrainingCost(life.tideRank)>0&&state.cash>=TideSkillRules.TrainingCost(life.tideRank);
 WeaponProgression.AmberGuide AmberTownGuide=>CommissionJourney||!JourneyChoices?WeaponProgression.AmberGuide.None:WeaponProgression.AmberPlan(life.weaponRank,state.cash,life.amber,TideSkillRules.TrainingCost(life.tideRank));
 string AmberTownHint(WeaponProgression.AmberGuide plan){
  int cost=WeaponProgression.AmberCost(life.weaponRank),missing=WeaponProgression.AmberShortfall(life.weaponRank,state.cash);
  switch(plan){
   case WeaponProgression.AmberGuide.Upgrade:return "1琥珀 + "+cost+"金强化";
   case WeaponProgression.AmberGuide.SellSpare:return "卖多余琥珀，保留1枚";
   case WeaponProgression.AmberGuide.Train:return "学技能 "+TideSkillRules.TrainingCost(life.tideRank)+"金，强化差"+missing+"金";
   case WeaponProgression.AmberGuide.Earn:return "保留琥珀，强化差"+missing+"金";
   default:return "";
  }
 }
 bool CommissionAvailable=>QuarryCommissionRules.Available(life.quarryClears,life.quarryOrders,life.ore);
 bool CommissionJourney=>hero!=null&&page==0&&!InQuarry&&!CapitalExploring&&!inspect&&walking==null&&pin==null&&!state.parcel&&!state.delivery&&CommissionAvailable;
 bool JourneyChoices=>CommissionJourney||hero!=null&&page==0&&!InQuarry&&!CapitalExploring&&Safe&&!inspect&&walking==null&&pin==null&&!state.parcel&&!state.delivery&&life.quarryClears<2&&life.weaponRank<2;
 bool touchHeld;
 int attackFinger=-1;
 int moveFinger=-1;float touchUntil;
 bool MineFocused=>InQuarry&&trial==0;
 MineHudLayout MineLayout=>new MineHudLayout(W,Ht,GaleUnlocked);
 bool MineInteractVisible=>MineCacheNear||ExpeditionAction||QuarryClear&&quarryStage==3;
 readonly Vector2 attackPos=new Vector2(114,132),jumpPos=new Vector2(111,315),rollPos=new Vector2(295,109);
 void Controls(){
  SafeControls();
  if(FishingActive||bucketMenu){
   if(Input.touchCount>0)touchUntil=Time.unscaledTime+.32f;
   drag=touchHeld=false;stick=Vector2.zero;moveFinger=attackFinger=-1;ResetCameraPinch();return;
  }
  VoyageInput();
  if(CameraPinchInput()){touchUntil=Time.unscaledTime+.32f;drag=false;stick=Vector2.zero;touchHeld=false;return;}
  if(MineFocused)hotbarFinger=-1;else HotbarInput();
  if(page!=5)iaiSmithPage=false;
  if(page!=1)keypad=0;
  touchHeld=false;
  if(page!=4&&Input.GetKeyDown(KeyCode.Tab)){if(page==1||page==14)page=0;else OpenDesk();}
  if(Input.GetKeyDown(KeyCode.M)&&LogArea){if(page==13)page=0;else if(page==0)OpenLog();}
  if(Input.GetKeyDown(KeyCode.Escape)){page=0;inspect=false;}
  if(page==6){
   if(Input.GetKeyDown(KeyCode.DownArrow))drawerChoice=(drawerChoice+1)%6;
   if(Input.GetKeyDown(KeyCode.UpArrow))drawerChoice=drawerChoice<1?5:drawerChoice-1;
   if(Input.GetKeyDown(KeyCode.Return)&&drawerChoice>=0)drawerConfirm=true;
  }else{drawerChoice=-1;drawerConfirm=false;}
  if(Input.GetKeyDown(KeyCode.F2))hidden=!hidden;
  if(!InQuarry&&!CapitalExploring&&Input.GetKeyDown(KeyCode.Q)&&page==0)inspect=!inspect;
  if(page==0){
   if(Input.GetKeyDown(KeyCode.Space))RequestJump(.16f);
   if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.K))RequestRoll(.18f);
   if(WorkingHere&&(Input.GetKeyDown(KeyCode.J)||Input.GetKeyDown(KeyCode.F)))WorkNow();
   else if(Input.GetKeyDown(KeyCode.J)&&!AtFishingSpot){FlashTouch(TouchAttack);Strike();}
   if(Input.GetKeyDown(KeyCode.L)&&MineFocused)RequestTideSkill();
   if(Input.GetKeyDown(KeyCode.I)&&MineFocused)RequestGaleSkill();
   if(!CapitalExploring&&Input.GetKeyDown(KeyCode.F6))Injure(false);
   if(!CapitalExploring&&Input.GetKeyDown(KeyCode.F7))Injure(true);
   if(Input.GetKeyDown(KeyCode.F4)){autoFight=!autoFight;Talk(autoFight?"自动攻击已开启":"手动攻击");}
  }
  IaiPointer();
  if(Input.touchCount>0){
   touchUntil=Time.unscaledTime+.32f;drag=false;
   bool owner=false;
   for(int i=0;i<Input.touchCount;i++)if(Input.GetTouch(i).fingerId==moveFinger)owner=true;
   if(!owner||page!=0||inspect)moveFinger=-1;
   stick=Vector2.zero;
   for(int i=0;i<Input.touchCount&&page==0&&!inspect;i++){
    var t=Input.GetTouch(i);
    if(!MineFocused)SlotPointer(t.fingerId,t.position,t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended,t.phase==TouchPhase.Canceled);
    if(t.fingerId==hotbarFinger)continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){
     if(t.fingerId==moveFinger)moveFinger=-1;
     if(t.fingerId==attackFinger){attackFinger=-1;if(t.phase==TouchPhase.Canceled)CancelIaiHold();}
     if(t.fingerId==hotbarFinger)hotbarFinger=-1;
     continue;
    }
    var pos=t.position;
    if(t.phase==TouchPhase.Began){
     if(IaiControls&&IaiButton.Contains(MapTouch(pos))){RequestFlash();continue;}
     if(MineFocused){
      var q=MapTouch(pos);var layout=MineLayout;
      if(layout.Auto.Contains(q.x,q.y)){autoFight=!autoFight;continue;}
      var hit=layout.Hit(q.x,q.y);
      if(hit==MineHudLayout.Action.Attack){if(PressAndHoldWeapon&&attackFinger>=0)continue;ManualTrace("touch-attack");attackFinger=t.fingerId;FlashTouch(TouchAttack);Strike();}
      else if(hit==MineHudLayout.Action.Roll){ManualTrace("touch-roll");RequestRoll(.25f);}
      else if(hit==MineHudLayout.Action.Jump){ManualTrace("touch-jump");RequestJump(.28f);}
      else if(hit==MineHudLayout.Action.TideSkill){ManualTrace("touch-tide");RequestTideSkill();}
      else if(hit==MineHudLayout.Action.GaleSkill){ManualTrace("touch-gale");RequestGaleSkill();}
      else if(moveFinger<0&&layout.CanMove(q.x,q.y,MineInteractVisible)){moveFinger=t.fingerId;anchor=pos;}
     }else{
     if(ParkHit(MapTouch(pos))||AtlasHit(MapTouch(pos))||WorkHit(MapTouch(pos))||LogHit(MapTouch(pos))||AtFishingSpot&&FishTouch(MapTouch(pos)))continue;
     int slot=HotbarHit(pos);
     if(slot!=-1){if(slot==-2){life.items.hotbar.collapsed=!life.items.hotbar.collapsed;Persist();}continue;}
     var local=MapTouch(pos);
     if(local.x<0||local.x>W||local.y<0||local.y>Ht||local.y<278&&local.x<350||TownGoalVisible&&townGoalRect.Contains(local)||ReliefNoticeVisible&&ReliefNoticeRect.Contains(local)||DockContext&&DockTalkRect.Contains(local))continue;
     if((!Safe||InQuarry)&&autoRect.Contains(MapTouch(pos))){autoFight=!autoFight;continue;}
     if(moveFinger<0&&pos.x<Screen.width*.46f&&pos.y<Screen.height*.6f){moveFinger=t.fingerId;anchor=pos;}
     else{
      var d=new Vector2(Screen.width-padR-pos.x,pos.y-padB)/scale;
      if(Vector2.Distance(d,attackPos)<=92&&!WorkingHere){if(PressAndHoldWeapon&&attackFinger>=0)continue;attackFinger=t.fingerId;FlashTouch(TouchAttack);Strike();}
      else if(Vector2.Distance(d,jumpPos)<=72)RequestJump(.28f);
      else if(Vector2.Distance(d,rollPos)<=72)RequestRoll(.25f);
     }
     }
    }
    if(t.fingerId==hotbarFinger)continue;
    if(t.fingerId==attackFinger)touchHeld=true;
    if(t.fingerId==moveFinger){drag=true;stick=Vector2.ClampMagnitude((pos-anchor)/(scale*74),1);}
   }
   return;
  }
  moveFinger=attackFinger=-1;if(hotbarFinger>=0)hotbarFinger=-1;
  if(Time.unscaledTime<touchUntil){drag=false;stick=Vector2.zero;return;}
  var mouseLocal=MapTouch(Input.mousePosition);
  if(Input.GetMouseButtonDown(0)&&(ParkHit(mouseLocal)||AtlasHit(mouseLocal))){drag=false;stick=Vector2.zero;return;}
  if(Input.GetMouseButtonDown(0)&&page==0&&!WorkHit(mouseLocal)&&!LogHit(mouseLocal)&&!(AtFishingSpot&&FishTouch(mouseLocal))&&(MineFocused?MineLayout.CanMove(mouseLocal.x,mouseLocal.y,MineInteractVisible):Input.mousePosition.x<Screen.width*.55f&&Input.mousePosition.y<Screen.height*.68f&&!LocalChart.Contains(mouseLocal)&&HotbarHit(Input.mousePosition)==-1&&!HotbarRect.Contains(mouseLocal)&&(!TownGoalVisible||!townGoalRect.Contains(mouseLocal))&&(!ReliefNoticeVisible||!ReliefNoticeRect.Contains(mouseLocal))&&(!DockContext||!DockTalkRect.Contains(mouseLocal)))){
   anchor=Input.mousePosition;drag=true;
  }
  if(!Input.GetMouseButton(0)||page!=0)drag=false;
  stick=drag?Vector2.ClampMagnitude(((Vector2)Input.mousePosition-anchor)/(scale*62),1):Vector2.zero;
 }
 void Box(Rect rect,Color c,float radius=12,float border=0){
  // A modal veil must reach the physical edge even when the control area is inset.
  if(rect.x==0&&rect.y==0&&radius==0&&rect.width==W&&rect.height==Ht){
   rect=new Rect(-padL/scale-52,-padT/scale-17,Screen.width/scale+104,Screen.height/scale+34);
  }
  GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,border,radius);
 }
 int ReadableSize(string s,int size,float width){
  if(!touchDevice||size<15||size>=32||string.IsNullOrEmpty(s))return size;
  float units=0;
  foreach(char c in s)units+=c==' '?.32f:c<128?.64f:1.02f;
  int desired=RoundToInt(size*(size<=20?1.23f:1.13f));
  return Max(size,Min(desired,FloorToInt((width-4)/units)));
 }
 void Text(string s,float x,float y,int size,Color col,bool center=false,float w=340){
  var previousFont=letters.font;
  if(size>=22&&headingFont)letters.font=headingFont;
  size=ReadableSize(s,size,w);
  letters.fontSize=size;letters.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
  var r=new Rect(x,y-size*.8f,w,size*1.6f);
  letters.normal.textColor=new Color(0,0,0,.46f);GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),s,letters);
  letters.normal.textColor=col;GUI.Label(r,s,letters);letters.font=previousFont;
 }
 bool Btn(float x,float y,float w,float h,string title,bool on=false){
  Rect r=new Rect(x,y,w,h);
  if(title=="×")return ClosePage(r);
  TabSurface(r,title,on,18);
  bool click=GUI.Button(r,"",GUIStyle.none);if(click)Cue(1);return click;
 }
 bool Circle(float x,float y,float r,int symbol,bool held=false,float remaining=0){
  if(!Handheld&&symbol<=TouchRoll)return KeyAction(symbol,held,remaining);
  var rect=new Rect(x-r,y-r,r*2,r*2);
  DrawTouchAction(x,y,r,symbol,held,remaining);
  if(PressAndHoldWeapon&&symbol==TouchAttack)return false;
  bool clicked=GUI.Button(rect,"",GUIStyle.none)&&Time.unscaledTime>=touchUntil;
  if(clicked){FlashTouch(symbol);Cue(1);}
  return clicked;
 }
 void OnGUI(){
  if(hidden||cam==null||portrait==null||walletOpen)return;
  GUI.matrix=Matrix4x4.TRS(Origin,Quaternion.identity,new V(scale,scale,1));
  letters??=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(0,0,0,0),wordWrap=false};
  if(quarryPassage){DrawQuarryPassage();return;}
  if(nativeTitle){DrawPortTitle();return;}
  if(PrologueActive){DrawPrologue();return;}if(hurt>0)Box(new Rect(0,0,W,Ht),new Color(1,.18f,.06f,hurt*.32f),0);
  if(FishingActive||bucketMenu){FishingHUD();return;}
  if(CoasterRiding){CoasterHud();return;}if(otherRide!=ParkRide.None){OtherRideHud();return;}if(FerryAloft){VoyageBar();return;}
  if(page==RouteBook){VoyageMap();return;}
  if(page==IslePage){IslandJournalHUD();return;}
  PageTurn();
  if(page==0)OfflineBanner();
  if(fade>0&&(page==0||!checking)){
   float y=page==0?(CapitalExploring?14:!InQuarry?124:MineFocused?Ht-56:Ht-262):14;
   Box(new Rect(W/2-210,y,420,42),night,21);Text(message,W/2-210,y+21,18,cream,true,420);
  }
 }
 void PlayHUD(){
  float w=W,h=Ht;
  if(MineFocused){DrawMineHUD();return;}
  if(CapitalExploring){CapitalHUD();return;}
  if(!InQuarry)CompassHUD();if(inspect||page!=0)return;
  VoyageActions();
  if(CurrentIsle>=0){IslandJournalHUD();BridgeControls();return;}
  if(InPark){ParkHud();return;}if(OnCauseway){CausewayHUD();return;}
  if(Handheld||InQuarry)Text(District(),w/2-140,h-37,21,cream,true,280);
  if(hp<100||!Safe||InQuarry){
   float y=Handheld||InQuarry?h-14:89;
   float x=Handheld||InQuarry?w/2-146:98;
   float len=Handheld||InQuarry?292:204;
   Box(new Rect(x,y,len,8),night,4);
   Box(new Rect(x+2,y+2,Clamp01(hp*.01f)*(len-4),4),hp<25?hot:mint,2);
  }
  string title=state.delivery?"药箱委托":state.boat?"晨曦号已升空":state.count==0?"山径初遇":state.count<2?"紫雾蔓延":"商会风声";
  string note=state.delivery?"过桥，交给左侧的药店":state.boat?"沿村道前往天空港":state.count==0?(autoFight?"靠近史莱姆，自动挥剑":"按 J 或点攻击，连按三段"):state.count<2?"再完成一次委托，解锁杠杆":toxic?"毒史莱姆出现，留意药价":"查看交易所，购置飞空艇";
  if(InQuarry){title=trial==10?"潮落礁滩":trials[trial];note=trial==10?"退潮后沿礁石走向浮标":trial==0?MineRouteHint():TrialBoss?"破甲后攻击核心":"按目标提示行动";}
  if(!InQuarry&&Safe){
   title=capitalGuideRequested?"前往主城 · 白帆码头":pin!=null?"前往 "+pin.name:Inside?"潮声公寓 · 早安":state.delivery?"药箱委托":state.parcel?"送货 · "+data.deliveryPay+" 金币":"白帆码头正在招工";
   note=walking!=null?"自动行走 · 移动摇杆中止":pin!=null?"跟随金色标记，点罗盘朝北":Inside?"向前走出门，右侧滑动转向":state.delivery?"出北门，过桥去左侧药店":state.parcel?"去广场南边的麦穗面包房":"喷泉右转，找猫咪领班";
  }
  var amberGuide=AmberTownGuide;
  if(JourneyChoices&&!DockContext){
   title=CommissionJourney?"矿洞战利品":life.weaponRank>0?"试剑旅程":"冒险与生活";
   int price=WeaponProgression.NextCost(life.weaponRank);
   note=CommissionJourney?"交4矿石，领取18金币":GrowthAffordable?"用收入强化装备，再入矿洞":life.weaponRank>0?"去矿洞检验新武器":"码头接单，赚取金币";
   if(amberGuide!=WeaponProgression.AmberGuide.None){title="琥珀与装备";note=AmberTownHint(amberGuide);}

  }
  if(DeliveryAtDestination&&!DockContext){title="送货 · "+data.deliveryPay+" 金币";note="与店员交付面粉";}
  if(bridgeHint&&!InQuarry){title="白帆长桥 · 主城";note="沿码头向东走，到桥头向北";}
  else if(DockContext){title=state.parcel?"送货 · "+data.deliveryPay+" 金币":"码头委托";note=state.parcel?"将面粉送到面包房":"与领班交谈，领取工作";}
  if(GardenContext){
   title="农场经营";note=GardenSaleGuide?"收成价值 "+Merchandise()+" 金":aim==-2?"补水后可继续灌溉":aim>=0?GardenVerb(aim):"面向地块，种植或收获";
  }
  if(LogOn)JournalHud(ref title,ref note);
  bool goal=!LogOn&&TownGoalVisible;
  QuestLine(title,note);
  if(goal){
   var r=townGoalRect;
   if(GardenSaleGuide){if(PortAction(r,"出售收成  >"))Navigate(Place("shop"));}
   else if(DeliveryRouteVisible&&!DeliveryAtDestination){if(PortAction(r,"前往面包房  >"))Navigate(Place("bread"));}
   else if(JourneyChoices){
    var plan=amberGuide;
    if(plan!=WeaponProgression.AmberGuide.None){
     string label=plan==WeaponProgression.AmberGuide.Upgrade?"琥珀强化":plan==WeaponProgression.AmberGuide.SellSpare?"出售多余琥珀":plan==WeaponProgression.AmberGuide.Train?"装备与技能":"码头筹资";
     string target=plan==WeaponProgression.AmberGuide.SellSpare?"shop":plan==WeaponProgression.AmberGuide.Earn?"dock":"gear";
     if(PortAction(r,label))Navigate(Place(target));
    }else{
    bool ready=GrowthAffordable;
    if(PortAction(r,CommissionJourney?"铁匠委托":ready?"装备成长":life.weaponRank>0?"矿洞冒险":"码头接单"))Navigate(Place(CommissionJourney?"smith":ready?"gear":life.weaponRank>0?"mine":"dock"));
    }
   }
   else if(MerchantGuideVisible){if(PortAction(r,MerchantGuideLabel))GuideMerchant();}
   else if(CapitalGuideVisible){if(PortAction(r,"主城路线  >"))GuideCapital();}
  }
  Vector2 center=drag?new Vector2(Clamp((anchor.x-padL)/scale,70,W-70),Clamp(h-(anchor.y-padB)/scale,70,h-70)):new Vector2(128,h-117);
  DrawTouchJoystick(center,96,stick,drag);
  if(Circle(w-rollPos.x,h-rollPos.y,66,TouchRoll,false,cool))RequestRoll(.25f);
  if(Circle(w-jumpPos.x,h-jumpPos.y,66,TouchJump))RequestJump(.28f);
  if(!DrawWorkControl()&&!DrawFishingControl()&&Circle(w-attackPos.x,h-attackPos.y,92,TouchAttack,touchHeld||iaiMouse))Strike();
  IaiMeter();

  if((!Safe||InQuarry)&&Btn(autoRect.x,autoRect.y,autoRect.width,autoRect.height,autoFight?"自动攻击":"手动攻击",!autoFight)&&Time.unscaledTime>=touchUntil)autoFight=!autoFight;

  DamageLabels();

  V p=hero.position;
  TownHUD(w,h);
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||V.Distance(m.obj.position,p)>4.8f)continue;
   V a=cam.WorldToScreenPoint(m.obj.position+V.up*.95f);
   if(a.z<1)continue;
   float x=MapTouch(a).x-42,y=MapTouch(a).y;
   Text(InQuarry?m.obj.name:toxic?"毒史莱姆":"史莱姆",x,y-17,15,Color.white,true,84);
   Box(new Rect(x+5,y,74,6),night,3);Box(new Rect(x+6,y+1,72f*m.hp/m.maxHp,4),hot,2);
  }
  DrawHotbar();
 }
 void Panel(){
  if(page==13){DrawJournal();return;}
  if(page==14){DrawTradeLesson();return;}
  if(page==15){DrawStoryTalk();return;}
  if(page==12){CapitalGuideMenu();return;}
  if(page==11){DockServices();return;}
  if(page==10){ReliefBoard();return;}
  if(page==9){TrialMenu();return;}
  if(page==8){ShopRoom();return;}
  if(page==6){Drawer();return;}
  if(page==7){NativeHistory();return;}
  if(page==1){Desk();return;}
  if(page==4){Almanac();return;}
  if(page==5){Commerce();return;}
  float x=W-524,y=(Ht-600)/2;
  Box(new Rect(0,0,W,Ht),new Color(.02f,.04f,.09f,.25f),0);
  Book(new Rect(x,y,498,600));
  Frame(x,y,498);Heading(page==2?"港城资产":shared?"全服交易榜":"本地财富榜",x+26,y+42,26,cream);
  Text(Coins(state.cash)+" 金",x+293,y+43,18,gold);
  if(Btn(x+434,y+19,43,43,"×")){page=0;return;}
  if(page==2){
   for(int i=0;i<2;i++){
    bool owned=i==0?state.manor:state.boat;int cost=i==0?64:120;
    float t=y+126+i*108;
    MarginMark(i==0?2:3,x+50,t+14);
    Heading(i==0?"海景宅邸":"晨曦号飞空艇",x+94,t,22,cream);
    Text(cost+" 金币",x+94,t+34,16,quietInk);
    BookRule(x+30,t+69,432,.2f);
    if(Btn(x+322,t-9,144,55,owned?"已拥有":"购买",!owned)&&!owned){
     Purchase(i);
    }
   }
   if(shared){if(Btn(x+28,y+326,437,56,"金币兑换钻石  ·  双向兑换",true))Wallet();}
   else Text("逐仓资金独立，新增仓位不抵押房产",x+28,y+365,17,cream);
   Text("交易所内可查看所有持仓和挂单",x+28,y+411,17,cream);
   Text("最高净值  "+state.peak.ToString("0.00"),x+28,y+470,21,Color.white);
   Text("完成委托  "+state.count+(shared?"   ·   强平记录见交易所":"      强平  "+state.ruins),x+28,y+520,18,cream);
  }else{
   if(shared){GlobalRanks(x,y);return;}
   var list=new System.Collections.Generic.List<(string n,float v)>{("Mio  ·  你",total),("银鸥船长",110),("夜莺",82),("老铁匠",54)};
   list.Sort((a,b)=>b.v.CompareTo(a.v));
   for(int i=0;i<4;i++){
    Heading("0"+(i+1),x+36,y+125+i*91,25,i==0?paperGold:quietInk);
    Text(list[i].n,x+116,y+125+i*91,21,cream);
    BookRule(x+30,y+167+i*91,432,.22f);
    Text(list[i].v.ToString("0.##")+" 金",x+329,y+125+i*91,19,cream);
   }
   Text("离线演练   /   其余旅人为模拟居民",x+28,y+531,16,cream);
  }
 }

 // 30 分钟真实成交走势，不再是函数画出来的假曲线
 void Chart(float x,float y,float w,float h,int a){
  Box(new Rect(x,y,w,h),Hex(0x081521),6);
  float min=1e9f,max=-1e9f;
  for(int j=0;j<HistCount;j++){
   float v=hist[a*HistCount+j];min=Min(min,v);max=Max(max,v);
  }
  min=Min(min,prices[a]);max=Max(max,prices[a]);
  float pad=Max((max-min)*.16f,.6f);min-=pad;max+=pad;
  float Y(float v)=>y+h-9-(h-18)*(v-min)/Max(.01f,max-min);
  for(int g=1;g<4;g++)Box(new Rect(x,y+h*g/4,w,1),new Color(.12f,.26f,.34f,.5f),0);
  float step=w/(HistCount-1);
  Color c=prices[a]>=hist[a*HistCount]?mint:hot;
  for(int j=0;j<HistCount-1;j++){
   float y0=Y(hist[a*HistCount+j]),y1=Y(hist[a*HistCount+j+1]);
   Box(new Rect(x+j*step,Min(y0,y1),step+.8f,Max(1,Abs(y1-y0))),new Color(c.r,c.g,c.b,.72f),0);
  }
  float last=Y(prices[a]);
  Box(new Rect(x+2,last,w-4,1),new Color(cream.r,cream.g,cream.b,.5f),0);
  Text(max.ToString("0.0"),x+w-49,y+11,11,cream,true,40);
  Text(min.ToString("0.0"),x+w-49,y+h-14,11,cream,true,40);
  Text("30分前",x+6,y+h-4,10,new Color(1,1,1,.5f));
  Text("现在",x+w-38,y+h-4,10,new Color(1,1,1,.5f));
 }

 string NewsLine(){
  var b=state.board;
  if(b==null)return "";
  if(b.eventAsset>=0){
   int left=(int)Max(0,(b.eventUntil-b.clock)/TimeSpan.TicksPerMinute);
   return guilds[b.eventAsset]+(b.eventRate>0?" 利多":b.eventRate<0?" 利空":" 异动")+"   ·   剩余 "+left+" 分";
  }
  int next=(int)Max(0,(b.nextEvent-b.clock)/TimeSpan.TicksPerMinute);
  return "下一条商会风声   约 "+next/60+" 小时 "+(next%60)+" 分";
 }

 // 常驻行情条：不打开交易所也能看到价格在动
 void Ticker(){
  float x=W-358f,y=76f;
  Box(new Rect(x,y,218,74),new Color(.024f,.068f,.104f,.55f),8);
  Box(new Rect(x,y,3,74),gold,1);
  for(int i=0;i<3;i++){
   float p=prices[i],r=hourBuf[i*HourCount];
   float d=(p/Max(r,.01f)-1f)*100f;
   Text(guilds[i],x+9,y+15+i*22,13,Color.white);
   Text(p.ToString("0.0"),x+94,y+15+i*22,13,cream);
   Text((d>=0?"+":"")+d.ToString("0.0")+"%",x+140,y+15+i*22,12,d>=0?mint:hot);
  }
 }

 // 离线结算报告
 void OfflineBanner(){
  if(offlineFade<=0f)return;
  var parts=offlineNote.Split('\n');
  float w=600,by=14,h=18+parts.Length*25;
  float bx=Max(122,Min(W/2-w/2,W-358-w-12));
  Box(new Rect(bx,by,w,h),new Color(.024f,.068f,.104f,.94f),12);
  Box(new Rect(bx,by,w,h),cream,12,1.2f);
  for(int i=0;i<parts.Length;i++)Text(parts[i],bx+18,by+17+i*25,14,i==0?cream:Color.white,false,w-36);
 }
}
