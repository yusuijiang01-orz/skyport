using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 static readonly string[] QuarryRooms={"入口 · 碎岩虫","矿脉 · 落石区","深井 · 矿晶巨兽"};
 Mob[] quarryEnemies=System.Array.Empty<Mob>();
 Transform quarryRoot;
 V quarryReturn;
 Quaternion quarryFacing;
 float quarryYaw,quarryPitch,quarryFov;
 int quarryStage;
 bool InQuarry=>quarryStage!=0;
 Mob[] ActiveEnemies=>InQuarry?(ForkPending?System.Array.Empty<Mob>():quarryEnemies):CapitalExploring?capitalEnemies:mobs;
 V QuarryCenter=>trial==0?MineRoomCenter(quarryStage):new V(220,0,(quarryStage-1)*22);
 bool QuarryClear=>trial!=0?finished:depthHall>0?DeepClear:!ForkPending&&PackClear;
 bool PackClear=>System.Array.TrueForAll(quarryEnemies,m=>m.hp<=0&&m.death<=0);
 bool CanEnterQuarry=>Now>=life.quarryReady;

 void EnterQuarry(){
  if(trial!=0){Talk("这条航线尚未开放");return;}
  EnterTrialRoom();
 }
 void EnterTrialRoom(){
  if(InQuarry||trial!=10&&!CanEnterQuarry||hp<=0)return;
  var entryTimer=System.Diagnostics.Stopwatch.StartNew();long routeMs=0,lowerMs=0;
  mineLeaveUntil=0;quarryReturn=hero.position;quarryFacing=hero.rotation;quarryYaw=orbit;quarryPitch=cameraPitch;quarryFov=cam.fieldOfView;
  CancelGarden();CancelFishing();Halt();
  if(trial==0){ResetTideSkill(true);ResetGaleSkill(true);quarryManualSaved=true;quarryOldAuto=autoFight;autoFight=false;BuildMineRoute();routeMs=entryTimer.ElapsedMilliseconds;if(naturalMine)OpenLowerMine();lowerMs=entryTimer.ElapsedMilliseconds-routeMs;}
  LoadQuarryRoom(1);
  ProgressionEvidence("mine-entered");
  MineTransitionEvidence("enter",routeMs,lowerMs,entryTimer.ElapsedMilliseconds);
  if(capitalActive)CapitalMineVisibility(true);
  if(naturalMine)SetMineBackdrop(true);else SetCapitalSky(false);
 }
 void LoadQuarryRoom(int stage){
  ResetWeaponMotion();
  bool walkIn=trial==0&&quarryStage>0;
  ResetTideSkill(false);ResetGaleSkill(false);ResetSkillSpectacleHits();ResetNativeDwarfVisual();ResetBeastEffects();if(act==Act.TideSkill||act==Act.GaleSkill||act==Act.CounterStep)Play(Act.Idle,.10f);
  if(quarryRoot!=null){if(trial==0){ClearQuarryMarkers();DestroyMineObject(quarryRoot);}else{quarryRoot.gameObject.SetActive(false);Destroy(quarryRoot.gameObject);}}
  quarryStage=stage;counterTarget=null;counterTime=0;
  quarryRoot=Node("Old quarry · "+stage,trial==0?mineRouteRoot:transform,trial==0?QuarryCenter-MineOrigin:QuarryCenter);
  if(trial!=0){
  var room=new Form();
  room.Block(new V(0,-.2f,-3.5f),new V(11,.4f,19),Hex(0x455264));
  room.Block(new V(0,2.4f,6),new V(11,4.8f,.45f),Hex(0x263343));
  for(int side=-1;side<=1;side+=2){
   room.Block(new V(side*5.45f,2.2f,-3.5f),new V(.4f,4.4f,19),Hex(0x354455));
   for(int i=0;i<5;i++){
    V p=new V(side*4.86f,0,i*2.4f-4.8f);
    room.PropPipe(p,p+V.up*1.75f,.24f,.16f,Hex(0x505d72),6);
    room.PropPipe(p+V.up*1.75f,p+V.up*2.08f,.19f,.12f,Hex(stage==2?0xff884d:0x62efcb),6);
   }
  }
  room.Block(new V(0,4.6f,-3.5f),new V(11,.3f,19),Hex(0x293241));
  for(int i=0;i<8;i++){
   V p=new V((i%4-1.5f)*2.8f,.006f,(i/4)*6-2);
   room.Quad(p+new V(-1,0,-2.55f),p+new V(-1,0,2.55f),p+new V(1,0,2.55f),p+new V(1,0,-2.55f),Hex(i%2==0?0x526071:0x4b5969));
  }
  room.Block(new V(0,1,5.45f),new V(2.5f,2,.28f),Hex(0xac8551));
  if(trial!=10)room.Finish("Quarry chamber",quarryRoot,earth);
  }else if(stage==2)SetupQuarryRock();
  if(trial==0&&stage<3)quarryEnemies=stage==1?new[]{QuarryEnemy(1,-1.2f,0),QuarryEnemy(1,1.2f,2)}
    :new[]{QuarryEnemy(1,-1.6f,.3f),CrystalSpitter(1.6f,.3f),BuildDwarfElite()};
  if(trial==10)SetupReef();else SetupTrial();
  if(trial==0&&stage==2){
   if(!veinBroken&&!bridgeDown)BuildAmberVein();
   if(naturalMine)SetupMineFork();
  }
  if(trial==0&&stage==3){ApplyMinePreparation();if(Below)StartDeepBoss();}
  page=0;aboard=inspect=false;
  if(!walkIn){
   velocity=V.zero;lift=0;orbit=cameraPitch=0;cam.fieldOfView=48;
   ResetCameraPinch();lookFinger=-1;
   hero.SetPositionAndRotation(trial==0?MineOrigin+new V(0,MineFloor(0,MineEntryZ),MineEntryZ):QuarryCenter+V.back*4.15f,Quaternion.identity);
   Play(Act.Idle,.1f);
  }
  Talk(trial==10?"潮落礁滩":trial==0?(stage==1?"旧采石场 · 沿矿轨走向入口矿区":stage==2?"左路放桥得补给 · 右路引落石取琥珀":"矿晶巨兽 · 引导冲锋撞柱"):trials[trial]);
 }
 Mob QuarryEnemy(int kind,float x,float z,bool elite=false,bool legacyCrawler=false,bool amberCrawler=false){
  int smallHealth=trial==0&&!amberCrawler?FieldMobHealth:3;
  if(kind==1&&trial==0&&!legacyCrawler){
   var actor=Node("碎岩虫",quarryRoot,new V(x,0,z));
   var crawler=LoadMineRig(actor,amberCrawler?"astra-suncrown":"astra-jade")??LoadMineRig(actor,"crawler");
   if(crawler!=null){
    if(ContinuousMine&&naturalMine)actor.position=NaturalEncounterPoint(actor.position);
    return new Mob{obj=actor,surface=crawler.surface,crawlerRig=crawler,center=actor.position,kind=kind,hp=smallHealth,maxHp=smallHealth,baseScale=V.one,cool=.7f};
   }
   actor.gameObject.SetActive(false);Destroy(actor.gameObject);
  }
  // Existing twins retain their linked-health/warning AI; only their visual
  // skeletons are replaced. Left is shield, right hammer, as in the original.
  if(kind==2&&depthHall==4&&elite){
   var actor=Node(x<0?"Tide Aegis":"Ember Forge",quarryRoot,new V(x,0,z));
   var statue=LoadMineRig(actor,x<0?"astra-tide":"astra-ember");
   if(statue!=null){
    if(ContinuousMine&&naturalMine)actor.position=NaturalEncounterPoint(actor.position);
    return new Mob{obj=actor,surface=statue.surface,statueRig=statue,center=actor.position,kind=kind,hp=15,maxHp=15,baseScale=V.one,cool=.7f};
   }
   actor.gameObject.SetActive(false);Destroy(actor.gameObject);
  }
  var f=new Form();
  Color rockColor=Hex(kind==1?0x526a70:elite?0x9c6947:0x66758c);
  Color crystal=Hex(kind==1?0x68eb98:elite?0xff723d:0x7de3f8);
  if(kind==1){
   f.RoundProp(new V(0,.24f,0),new V(.44f,.29f,.57f),rockColor,8);
   f.Block(new V(0,.36f,-.29f),new V(.35f,.22f,.37f),crystal);
   for(int s=-1;s<=1;s+=2)for(int i=-1;i<=1;i++)
    f.Beam(new V(s*.22f,.25f,.24f*i),new V(s*.53f,.025f,.28f*i+.14f),.095f,rockColor);
  }else{
   if(depthHall==4){
    rockColor=Hex(x<0?0x405561:0x593945);
    crystal=Hex(x<0?0x57f7de:0xffae49);
    var rim=Hex(0xb78a52);
    for(int i=-1;i<=1;i+=2){
     V pa=new V(i*.47f,.99f,0);
     f.RoundProp(pa,new V(.28f,.23f,.34f),rockColor,8,.27f);
     f.PropPipe(pa,pa+new V(i*.21f,.4f,.12f),.13f,.01f,crystal,6);
     f.Block(new V(i*.47f,.55f,-.04f),new V(.36f,.1f,.45f),rim);
     f.Block(new V(i*.18f,.12f,-.065f),new V(.32f,.21f,.49f),rockColor);
    }
    f.Block(V.up*.5f,new V(.71f,.12f,.47f),rim);
    f.PropPipe(V.up*1.29f,V.up*1.47f,.28f,.1f,rim,6);
    V grip=new V(.48f,.54f,-.27f);
    if(x<0){
     f.PropPipe(grip,grip+V.back*.13f,.48f,.39f,rim,8);
     f.PropPipe(grip+V.back*.13f,grip+V.back*.18f,.38f,.34f,rockColor,8);
     f.Block(grip+V.back*.19f,new V(.17f,.17f,.05f),crystal,Quaternion.Euler(0,0,45));
    }else{
     f.Beam(grip-V.up*.32f,grip+V.up*.69f,.08f,rim);
     f.Block(grip+V.up*.65f,new V(.35f,.34f,.65f),rockColor);
     f.Block(grip+V.up*.65f,new V(.38f,.37f,.12f),crystal);
    }
    SculptWarden(f,rockColor,crystal,rim);
   }else{
   f.Block(V.up*.72f,new V(.69f,.65f,.45f),rockColor);
   f.Block(new V(0,.77f,-.236f),new V(.25f,.26f,.085f),crystal,Quaternion.Euler(0,0,45));
   f.Block(V.up*1.2f,new V(.41f,.3f,.43f),rockColor);
   f.Block(new V(0,1.23f,-.226f),new V(.28f,.067f,.048f),crystal);
   for(int s=-1;s<=1;s+=2){
    f.Block(new V(s*.47f,.72f,0),new V(.31f,.64f,.36f),rockColor);
    f.Block(new V(s*.17f,.21f,0),new V(.27f,.42f,.35f),rockColor);
   }
   }
  }
  var obj=f.Finish(elite?"深井守卫":kind==1?"碎岩虫":"矿晶石像",quarryRoot,depthHall==4?rockFace:toon);
  obj.localPosition=new V(x,0,z);
  if(ContinuousMine&&naturalMine)obj.position=NaturalEncounterPoint(obj.position);
  if(elite)obj.localScale=V.one*1.25f;
  int health=kind==1?smallHealth:elite?15:5;
  return new Mob{obj=obj,surface=obj.GetComponent<Renderer>(),center=obj.position,kind=kind,hp=health,maxHp=health,baseScale=obj.localScale,cool=.7f};
 }
 void QuarryAdvance(){
  if(trial==0&&Below&&quarryStage==2)return;
  if(!InQuarry||trial==10||!QuarryClear||hp<=0)return;
  if(trial==0&&quarryStage<3){
   int next=MineForwardStage(quarryStage,true,MinePosition.z);
   if(next==quarryStage){Talk("铁闸已开启 · 步行进入下一段");return;}
   hp=Min(100,hp+25);LoadQuarryRoom(next);return;
  }
  if(trial==2&&dockJourney){
   trial=4;hp=Min(100,hp+25);LoadQuarryRoom(1);return;
  }
  if(!CanEnterQuarry)return;
  if(trial==4&&dockJourney)life.harborRescued=true;
  int amber=trial==0?(veinBroken?2:1):0;
  life.amber+=amber;
#if SKYPORT_LOCAL_QA
  if(!checking&&!shared)Debug.Log($"MINE_REWARD amber={life.amber} bridge={bridgeDown} vein={veinBroken} ore={life.ore+8} cash={state.cash+12}");
#endif
  if(trial==0&&state.chapter==3)state.chapter=4;
  life.quarryClears++;life.ore+=8;state.cash+=12;
  life.quarryReady=Now+Ticks(30);
  ExitQuarry(trial==0?"琥珀 +"+amber+" · 矿石 +8 · 金币 +12":"通关 · 矿石 +8 · 金币 +12");
  Persist();
 }
 void ExitQuarry(string text){
  if(!InQuarry)return;
  ResetWeaponMotion();
  ResetTideSkill(true);ResetGaleSkill(true);ResetSkillSpectacleHits();ResetNativeDwarfVisual();ResetBeastEffects();if(act==Act.TideSkill||act==Act.GaleSkill||act==Act.CounterStep)Play(Act.Idle,.10f);
  dockJourney=false;counterTarget=null;counterTime=0;
  if(quarryManualSaved){ClearQuarryMarkers();autoFight=quarryOldAuto;quarryManualSaved=false;}
  bool fromMine=trial==0;
  depthHall=0;trial=0;quarryStage=0;quarryEnemies=System.Array.Empty<Mob>();
  if(mineRouteRoot!=null){mineGateRises.Clear();DestroyMineObject(mineRouteRoot);mineRouteRoot=null;ReleaseNaturalMineMaterials();naturalMine=false;naturalNav=null;}
  else{quarryRoot.gameObject.SetActive(false);Destroy(quarryRoot.gameObject);}
  quarryRoot=null;
  ClearCapitalMotion();ResetCameraPinch();touchHeld=lookActive=false;mineTurnLeft=0;
  orbit=quarryYaw;cameraPitch=quarryPitch;cam.fieldOfView=quarryFov;
  if(fromMine&&!CapitalExploring){
   // The saved pose can include a jump. Always return to the walking surface.
   quarryReturn=Free(quarryReturn.x,quarryReturn.z)?At(quarryReturn.x,quarryReturn.z):At(-6,2.25f);
  }
  hero.SetPositionAndRotation(quarryReturn,quarryFacing);
  page=0;SetMineBackdrop(false);CapitalMineVisibility(false);SetCapitalSky(CapitalExploring&&capitalFullActive);Talk(text);
  Follow();
  MineTransitionEvidence("exit",0,0,0);
 }
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void MineTransitionEvidence(string phase,long route,long lower,long total){
  Debug.Log(System.FormattableString.Invariant($"MINE_TRANSITION_VIEW {phase} x={hero.position.x:F3} z={hero.position.z:F3} yaw={orbit:F3} pitch={cameraPitch:F3} fov={cam.fieldOfView:F3} route={route} lower={lower} total={total}"));
 }
 void QuarryHUD(){
  float w=W,h=Ht;
  if(trial==10){ReefHUD();return;}
  if(QuarryDuel)GuardianHUD();
  else if(trial!=0)TrialHUD();
  else Text(QuarryRooms[quarryStage-1]+"  "+quarryStage+"/3",w/2-170,97,22,cream,true,340);
  if(trial==0&&!QuarryClear&&quarryStage==1)Text("观察预警 · 精准闪避后反击",w/2-180,127,16,gold,true,360);
  if(trial==0&&quarryStage==2&&!QuarryClear)Text("矮人符文守护者 · 注意盾击连招和落石",w/2-180,127,16,gold,true,360);
  if(Btn(w-208,100,178,48,"撤离 · 放弃本轮")){ExitQuarry("已撤离采石场");return;}
  if(ContinuousMine&&quarryStage<3&&QuarryClear)Text(quarryStage==1&&(naturalMine?MinePosition.z>=-3:MinePosition.z>=10)?"侧路有矿工补给 · 留意木桥蒸汽":"铁闸已开启 · 沿矿道步行",w/2-190,157,17,mint,true,380);
  if(MineCacheNear&&Btn(w/2-136,h-208,272,56,"调查矿工补给 · F",true))MineCacheUse();
  if(QuarryClear&&(!ContinuousMine||quarryStage==3)&&Btn(w/2-150,h-208,300,56,trial==2&&dockJourney?"前往废弃船坞":"结算并返回",true))QuarryAdvance();
 }
 void RetryMineFight(){
  velocity=V.zero;lift=0;immune=2;
  if(depthHall>0){
   int h=depthHall;
   BeginDepth(h,true);
   hero.position=MineOrigin+BelowPoint(0,h==1?14:DeepCourse.Gates[h-1]+1);
   return;
  }
  if(QuarryClear)return;
  LoadQuarryRoom(quarryStage);
  V point=Below&&quarryStage==3?new V(0,0,DeepCourse.BossEntry+.6f):quarryStage==2&&naturalMine?(ForkPending?new V(0,0,-1.7f):bridgeDown?new V(-3,0,4):new V(2.5f,0,1.2f)):QuarryCenter-MineOrigin+V.back*2;
  hero.position=NaturalEncounterPoint(MineOrigin+point);
  Talk("重新挑战 · 保留矿道进度");
 }
#if SKYPORT_LOCAL_QA
 float traceAt;
 // Observation only. Input, Update, movement and settlement use the normal guest path.
 void MineTrace(){
  if(checking||shared||Time.unscaledTime<traceAt)return;
  traceAt=Time.unscaledTime+.09f;
  V p=MinePosition;
  string targets="";
  foreach(var m in ActiveEnemies)if(m.hp>0){
   V q=m.obj.position-MineOrigin;
   targets+=System.FormattableString.Invariant($" {q.x:F2},{q.z:F2},{m.hp},{m.windup:F2}");
  }
  Debug.Log(System.FormattableString.Invariant($"MINE_WALK {quarryStage} {p.x:F2} {p.z:F2} {hp} {act} {bridgeDown} {veinBroken} {QuarryClear} {rockTime:F2} {guardianMove} {guardianTimer:F2} {step} {guardianCracks} {orbit:F1} {tideCooldown:F1} {galeCooldown:F1} {depthHall} {cartZ:F2} {junction} {cartSide} {powerMask} {gotCache}{targets}"));
 }
#endif
 void QuarryTick(float dt){
  counterTime=Max(0,counterTime-dt);
  if(!InQuarry)return;
  if(trial==10){ReefTick(dt);return;}
  if(page==0&&depthHall==1&&Input.GetKeyDown(KeyCode.G))DepthUse(1);
  if(page==0&&Input.GetKeyDown(KeyCode.F)){
   if(MineCacheNear)MineCacheUse();
   else if(ExpeditionAction)UseExpeditionAction();
   else if(QuarryClear)QuarryAdvance();else InteractTrial();
  }
  if(!InQuarry)return;
  if(ContinuousMine&&page==0){
#if SKYPORT_LOCAL_QA
   MineTrace();
#endif
   MineRouteTick(dt);GrottoShadows();
  }
  if(trial!=0||quarryStage==3){TrialTick(dt);if(trial==0&&Below&&page==0)DeepBossTick(dt);return;}
  if(quarryStage==2&&depthHall==0)ExpeditionRockTick(dt);
 }
 bool QuarryCommission(){
  if(!QuarryCommissionRules.Claim(life.quarryClears,ref life.quarryOrders,ref life.ore,ref state.cash))return false;
  Persist();
  return true;
 }
}

#if UNITY_STANDALONE || (UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA)
public partial class Pass {
 void QuarryQA(){
  var original=state;
  var position=hero.position;
  var rotation=hero.rotation;
  int oldHp=hp;
  void Check(bool condition,string message){
   if(!condition)throw new System.InvalidOperationException("Quarry QA: "+message);
  }
  try{
   state=new Save();
   hp=100;
   EnterQuarry();
   Check(InQuarry&&quarryEnemies.Length==2&&mineRouteRoot!=null,"enter");
   Check(Abs(MinePosition.z-MineEntryZ)<.01f,"physical mine entrance");
   var attacker=quarryEnemies[0];
   hero.position=attacker.obj.position+V.back;
   attacker.cool=0;
   Threat(attacker,.01f);
   Check(attacker.windup>0,"telegraph starts");
   swingId++;impacts=1;Sweep();
   Check(attacker.windup>0,"attack survives a hit");
   Threat(attacker,1.3f);
   Check(hp==93,"standing in danger takes damage");
   hp=100;immune=0;Play(Act.Idle,.1f);
   attacker.recovery=attacker.cool=0;
   Threat(attacker,.01f);
   Play(Act.Roll,.1f);current.t=.2f;
   Threat(attacker,1.3f);
   Check(hp==100&&attacker.exposed,"rolling through strike opens counter");
   Play(Act.Idle,.1f);
   swingId++;impacts=1;Sweep();
   Check(attacker.hp==0,"counter deals double damage");
   TravelBy(V.right*500);
   Check(MineWalkable(MinePosition.x,MinePosition.z,false),"mine route bounds");
   QuarryAdvance();
   Check(quarryStage==1,"cannot skip live enemies");
   ExitQuarry("测试撤离");
   Check(life.ore==0&&state.cash==0,"withdraw grants no reward");
   for(int run=0;run<2;run++){
    EnterQuarry();
    for(int stage=1;stage<=3;stage++){
     Check(quarryStage==stage,"stage order");
     if(stage==2){
      if(naturalMine){
       Check(ForkPending&&!QuarryClear,"fork blocks the hall");
       if(run==0){
        hero.position=MineOrigin+new V(-3,0,4);
        UseExpeditionAction();
        Check(bridgeDown&&MineWalkable(0,4,false)&&!veinBroken,"winch spans the pit");
       }else{
        hero.position=QuarryCenter+VeinOffset;
        ExpeditionRockTick(2.3f);hero.position=QuarryCenter+V.back*4;
        ExpeditionRockTick(1.2f);
        Check(veinBroken&&!bridgeDown&&!MineWalkable(0,4,false),"amber opens east gate only");
       }
       SetupQuarryRock();
      }
      Check(quarryEnemies[2].bossRig!=null&&!quarryEnemies[2].bossRig.beast,"real dwarf skin loaded");
      hero.position=QuarryCenter+V.back*3;QuarryRockTick(2.2f);
      Check(rockWarn!=null&&rockTime>0,"falling rock warning");
      V locked=rockTarget;hero.position=QuarryCenter+V.right*4;int before=hp;
      QuarryRockTick(1.1f);Check(rockTarget==locked&&hp==before&&rockWarn==null,"rockfall locks point and misses outside warning");
     }
     foreach(var m in quarryEnemies){
      if(m.hp<=0)continue;
      if(stage==3){
       Check(QuarryDuel&&step==1&&m.bossRig!=null&&m.bossRig.beast,"guardian begins unarmored with real beast skin");
       hero.SetPositionAndRotation(m.obj.position+V.back,Quaternion.identity);
       swingId++;impacts=1;Sweep();Check(m.hp<m.maxHp,"opening permits damage");m.hp=m.maxHp*7/10;GuardianHealth(m);
       V dir=(nodes[0].position-m.center).normalized;
       hero.position=nodes[0].position+dir*.25f;
       for(int n=0;n<60&&guardianMove==Rules.Move.Wait;n++)GuardianTick(m,.05f);Check(guardianMove==Rules.Move.ChargeWarning,"charge telegraph");
       V locked=guardianEnd;
       hero.position=QuarryCenter+V.right*4+V.back*4;
       GuardianTick(m,1.2f);Check(guardianMove==Rules.Move.Charge&&guardianEnd==locked,"charge locks target");
       V start=m.center;GuardianTick(m,.05f);
       Check(V.Distance(m.center,start)<1,"charge moves across frames instead of teleport");
       for(int frame=0;frame<45&&step==0;frame++)GuardianTick(m,.05f);
       Check(step==1&&m.exposed&&!nodes[0].gameObject.activeSelf,"pillar collision exposes core");
       if(naturalMine){Check(naturalMineMaterials[0].GetVector("_MineLampA").w==0&&naturalMineMaterials[0].GetVector("_MineLampB").w==1,"broken support lamp extinguishes only itself");Debug.Log("MINE_SUPPORT_LAMP_BREAK_PASS");}
      }
      hero.SetPositionAndRotation(m.obj.position+V.back,Quaternion.identity);
      for(int hit=0;hit<m.maxHp&&m.hp>0;hit++){swingId++;impacts=1;Sweep();}
      Check(m.death>0,"real combat enters death state");
     }
     Enemies(.75f);
     Check(QuarryClear,"clear after death animation");
     if(stage<3){
      V before=hero.position;QuarryAdvance();
      Check(quarryStage==stage&&hero.position==before,"cleared room cannot teleport to next section");
      float entryX=naturalMine?0:stage==1?5:-4;float entryZ=(stage==1?MineSecondEntry:Below?DeepCourse.Start:MineThirdEntry)+.03f;
      hero.position=MineOrigin+new V(entryX,MineFloor(entryX,entryZ),entryZ);
      V atEntry=hero.position;MineRouteTick(.05f);
      if(stage==2&&Below){
       Check(depthHall==1&&hero.position==atEntry,"cart reached without teleport");
       // Isolate the duel fixture. Full traversal belongs to the guest run.
       hero.position=atEntry=MineOrigin+BelowPoint(0,DeepCourse.BossEntry+.3f);BeginDepth(5);
      }
      Check(quarryStage==stage+1&&hero.position==atEntry,"walking threshold loads next encounter without moving player");
     }else QuarryAdvance();
    }
    Check(!InQuarry&&life.quarryClears==run+1&&life.ore==8+4*run&&state.cash==12+30*run,"completion payout");
    Check(!CanEnterQuarry,"cooldown");
    Check(QuarryCommission()&&!QuarryCommission(),"one commission per clear");
    life.quarryReady=0;
   }
   Check(life.kills==0&&life.ore==8&&state.cash==60,"no wild kill payouts");
   for(int id=1;id<10;id++){
    trial=id;hp=100;immune=0;life.quarryReady=0;
    EnterQuarry();Check(!InQuarry,"closed trial "+id);
    EnterTrialRoom();
    Check(!QuarryClear,"initial objective "+id);
    void Go(V pos){hero.SetPositionAndRotation(QuarryCenter+pos,Quaternion.identity);}
    void Use(int slot){Go(nodes[slot].localPosition);InteractTrial();}
    if(id==1){Use(2);Go(V.back*4);TrialTick(.1f);}
    if(id==2||id==8){
     if(id==8){Go(V.left*2);InteractTrial();}
     for(int i=0;i<120&&!finished;i++){Go(vehicle.localPosition);TrialTick(.1f);}
    }
    if(id==3||id==6){
     if(id==6){Use(1);Check(step==0,"wrong mechanism");}
     Use(0);Use(2);Use(1);Use(3);
    }
    if(id==5){
     Play(Act.Roll,.1f);Go(V.forward*4.5f);TrialTick(.1f);Play(Act.Idle,.1f);
    }
    if(TrialBoss){
     var boss=quarryEnemies[0];
     Go(boss.obj.localPosition+V.back);
     swingId++;Sweep();Check(boss.hp==boss.maxHp,"armor lock "+id);
     if(id==4){
      Go(nodes[0].localPosition);TrialTick(.1f);Go(V.back*4);
      for(int frame=0;frame<45&&step==0;frame++)TrialTick(.05f);
      Check(step==1,"charge hits pillar");
     }else{Use(0);Use(1);Use(2);}
     Go(boss.obj.localPosition+V.back);
     for(int i=0;i<boss.maxHp&&boss.hp>0;i++){swingId++;Sweep();}
     Enemies(.75f);TrialTick(.1f);
    }
    Check(QuarryClear,"objective "+id);
    int previous=life.quarryClears;
    QuarryAdvance();Check(!InQuarry&&life.quarryClears==previous+1,"payout "+id);
   }
   life.quarryReady=0;trial=2;dockJourney=true;hp=100;
   EnterTrialRoom();
   for(int i=0;i<120&&!finished;i++){
    hero.position=vehicle.position;TrialTick(.1f);
   }
   Check(finished,"ship reaches dock");
   QuarryAdvance();Check(trial==4&&InQuarry,"ship leads to crab");
   var crab=quarryEnemies[0];
   hero.position=nodes[0].position;
   TrialTick(.05f);hero.position=QuarryCenter+V.back*4;
   for(int i=0;i<45&&step==0;i++)TrialTick(.05f);
   Check(step==1,"shipyard armor");
   hero.SetPositionAndRotation(crab.obj.position+V.back,Quaternion.identity);
   for(int i=0;i<crab.maxHp&&crab.hp>0;i++){swingId++;Sweep();}
   Enemies(.75f);TrialTick(.1f);QuarryAdvance();
   Check(life.harborRescued&&!InQuarry,"harbor unlock");
   var loaded=JsonUtility.FromJson<Save>(JsonUtility.ToJson(state));
   Check(loaded.life.harborRescued,"harbor persists");
   trial=10;EnterTrialRoom();Check(InQuarry,"reef during cooldown");
   hero.position=QuarryCenter;ReefTick(.2f);
   Check(Abs(TrialPosition.z)>2.5f,"high tide blocks the path");
   hero.position=QuarryCenter;ReefTick(5.1f);
   Check(Abs(TrialPosition.z)<.1f,"low tide opens the path");
   hero.position=QuarryCenter+V.back*4;ReefAction();
   Check(!InQuarry,"return to harbor");
   Debug.Log("DOCK QA PASS ship, crab, unlock, save, tide and return");
   Debug.Log("TRIALS QA PASS public quarry only; closed room fixtures verified");
   Debug.Log("QUARRY QA PASS two runs, combat, bounds, withdrawal and commissions");
  } finally{
   if(InQuarry)ExitQuarry("测试结束");
   hero.SetPositionAndRotation(position,rotation);
   state=original;hp=oldHp;
  }
 }
}
#endif
