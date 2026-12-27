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
 float quarryYaw;
 int quarryStage;
 bool InQuarry=>quarryStage!=0;
 Mob[] ActiveEnemies=>InQuarry?quarryEnemies:CapitalExploring?capitalEnemies:mobs;
 V QuarryCenter=>trial==0?MineRoomCenter(quarryStage):new V(220,0,(quarryStage-1)*22);
 readonly QuarryRelay relay=new QuarryRelay();
 bool QuarryClear=>trial!=0?finished:(quarryStage==3||relay.Done)&&PackClear;
 bool PackClear=>System.Array.TrueForAll(quarryEnemies,m=>m.hp<=0&&m.death<=0);
 bool CanEnterQuarry=>Now>=life.quarryReady;

 void EnterQuarry(){
  if(InQuarry||trial!=10&&!CanEnterQuarry||hp<=0)return;
  mineLeaveUntil=0;quarryReturn=hero.position;quarryFacing=hero.rotation;quarryYaw=orbit;
  CancelGarden();CancelFishing();Halt();
  if(trial==0){ResetTideSkill(true);ResetGaleSkill(true);quarryManualSaved=true;quarryOldAuto=autoFight;autoFight=false;BuildMineRoute();}
  LoadQuarryRoom(1);
  ProgressionEvidence("mine-entered");
  if(capitalActive)CapitalMineVisibility(true);
  if(naturalMine)SetMineBackdrop(true);else SetCapitalSky(false);
 }
 void LoadQuarryRoom(int stage){
  bool walkIn=trial==0&&quarryStage>0;
  ResetTideSkill(false);ResetGaleSkill(false);ResetSkillSpectacleHits();ResetNativeDwarfVisual();ResetBeastEffects();if(act==Act.TideSkill||act==Act.GaleSkill||act==Act.CounterStep)Play(Act.Idle,.10f);
  if(quarryRoot!=null){if(trial==0){ClearQuarryMarkers();DestroyMineObject(quarryRoot);}else{quarryRoot.gameObject.SetActive(false);Destroy(quarryRoot.gameObject);}}
  relay.Reset();relayRing=null;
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
  if(trial==0&&stage==2&&!veinBroken)BuildAmberVein();
  if(trial==0&&stage==3)ApplyMinePreparation();
  page=0;aboard=inspect=false;
  if(!walkIn){
   velocity=V.zero;lift=0;orbit=0;
   hero.SetPositionAndRotation(trial==0?MineOrigin+new V(0,MineFloor(0,MineEntryZ),MineEntryZ):QuarryCenter+V.back*4.15f,Quaternion.identity);
   Play(Act.Idle,.1f);
  }
  Talk(trial==10?"潮落礁滩":trial==0?(stage==1?"旧采石场 · 沿矿轨走向入口矿区":stage==2?"矿脉 · 矮人符文守护者，留意落石":"矿晶巨兽 · 引导冲锋撞柱"):trials[trial]);
 }
 Mob QuarryEnemy(int kind,float x,float z,bool elite=false,bool legacyCrawler=false){
  if(kind==1&&trial==0&&!legacyCrawler){
   var actor=Node("碎岩虫",quarryRoot,new V(x,0,z));
   var crawler=LoadMineRig(actor,"crawler");
   if(crawler!=null){
    if(ContinuousMine&&naturalMine)actor.position=NaturalEncounterPoint(actor.position);
    return new Mob{obj=actor,surface=crawler.surface,crawlerRig=crawler,center=actor.position,kind=kind,hp=3,maxHp=3,baseScale=V.one,cool=.7f};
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
   f.Block(V.up*.72f,new V(.69f,.65f,.45f),rockColor);
   f.Block(new V(0,.77f,-.236f),new V(.25f,.26f,.085f),crystal,Quaternion.Euler(0,0,45));
   f.Block(V.up*1.2f,new V(.41f,.3f,.43f),rockColor);
   f.Block(new V(0,1.23f,-.226f),new V(.28f,.067f,.048f),crystal);
   for(int s=-1;s<=1;s+=2){
    f.Block(new V(s*.47f,.72f,0),new V(.31f,.64f,.36f),rockColor);
    f.Block(new V(s*.17f,.21f,0),new V(.27f,.42f,.35f),rockColor);
   }
  }
  var obj=f.Finish(elite?"深井守卫":kind==1?"碎岩虫":"矿晶石像",quarryRoot,toon);
  obj.localPosition=new V(x,0,z);
  if(ContinuousMine&&naturalMine)obj.position=NaturalEncounterPoint(obj.position);
  if(elite)obj.localScale=V.one*1.25f;
  int health=kind==1?3:elite?15:5;
  return new Mob{obj=obj,surface=obj.GetComponent<Renderer>(),center=obj.position,kind=kind,hp=health,maxHp=health,baseScale=obj.localScale,cool=.7f};
 }
 void QuarryAdvance(){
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
  life.quarryClears++;life.ore+=8;state.cash+=12;
  life.quarryReady=Now+Ticks(30);
  ExitQuarry(trial==0?"矿石 +8 · 金币 +12 · 铁匠委托 4 矿换 18 金":"通关 · 矿石 +8 · 金币 +12");
  Persist();
 }
 void ExitQuarry(string text){
  if(!InQuarry)return;
  ResetTideSkill(true);ResetGaleSkill(true);ResetSkillSpectacleHits();ResetNativeDwarfVisual();ResetBeastEffects();if(act==Act.TideSkill||act==Act.GaleSkill||act==Act.CounterStep)Play(Act.Idle,.10f);
  dockJourney=false;counterTarget=null;counterTime=0;
  if(quarryManualSaved){ClearQuarryMarkers();autoFight=quarryOldAuto;quarryManualSaved=false;}
  relay.Reset();relayRing=null;trial=0;quarryStage=0;quarryEnemies=System.Array.Empty<Mob>();
  if(mineRouteRoot!=null){DestroyMineObject(mineRouteRoot);mineRouteRoot=null;ReleaseNaturalMineMaterials();naturalMine=false;naturalNav=null;}
  else{quarryRoot.gameObject.SetActive(false);Destroy(quarryRoot.gameObject);}
  quarryRoot=null;
  hero.SetPositionAndRotation(quarryReturn,quarryFacing);orbit=quarryYaw;
  velocity=V.zero;lift=0;page=0;SetMineBackdrop(false);CapitalMineVisibility(false);SetCapitalSky(CapitalExploring&&capitalFullActive);Talk(text);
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
 Transform relayRing;
 int RelayPhase=>(quarryStage-1)*3+relay.Pack/QuarryRelay.Packs;
 static readonly string[] relayNames={"守住矿轨","晶刺交火","落石突围","双线守卫","矿脉反击","深井前线"};
 // Alternate the path and flank at each checkpoint. Keep the three positions
 // on the encounter floor, away from both the gate and the bridge.
 int RelaySide=>relay.Pack%2==0?1:-1;
 void PlaceRelay(){
  ClearMarker(ref relayRing);
  if(relay.Ready)return;
  relay.Offset(out float x,out float z);
  V p=new V(x,0,z);
  relayRing=QuarryDisk("矿轨能量",p,1.28f,Hex(0x87ffef),Hex(0x167b85));
 }
 bool AtRelay=>relayRing!=null&&Flat(hero.position-relayRing.position).sqrMagnitude<=1.28f*1.28f;
 string RelayHint(){
  if(relay.Ready)return "清理剩余敌人";
  if(!relay.Lit&&relayRing!=null){
   V d=Quaternion.Inverse(View)*Flat(relayRing.position-hero.position);
   string dir=Abs(d.x)>Abs(d.z)?(d.x>0?"右":"左"):(d.z>0?"前":"后");
   return "进入青色光圈 · "+dir+CeilToInt(d.magnitude)+" 米";
  }
  string hint=quarryStage==2&&!veinBroken&&rockTime>0?ExpeditionHint():relay.Hold<3&&hp<100?"圈内停留可恢复":PackClear?"清场加速":RelayPhase>=4?"引落石击破矿虫":RelayPhase>=2?"注意落石":"可离开光圈反击";
  return hint+"  "+CeilToInt(QuarryRelay.Seconds-relay.Charge)+" 秒";
 }
 void StartRelayPack(){
  if(quarryStage==1&&!pairClosed){TrackCrawlerPair(0);pairClosed=true;}
  ResetNativeDwarfVisual();ClearQuarryMarkers();DestroyMineObject(quarryRoot);
  quarryRoot=Node("守住矿轨",mineRouteRoot,QuarryCenter-MineOrigin);
  counterTarget=null;counterTime=0;relayRing=null;
  SetupQuarryRock();
  amberVein=null;
  if(quarryStage==2&&!veinBroken)BuildAmberVein();
  int phase=RelayPhase,side=RelaySide;
  Mob left=phase==3||phase==5?CrystalSpitter(-1.5f*side,.6f):QuarryEnemy(1,-1.5f*side,.6f);
  Mob right=phase==0||phase==2?QuarryEnemy(1,1.5f*side,.6f):CrystalSpitter(1.5f*side,.6f);
  quarryEnemies=phase==4||phase==5||relay.Pack%QuarryRelay.Packs==QuarryRelay.Packs-1
   ?new[]{left,right,QuarryEnemy(1,0,-1.7f)}:new[]{left,right};
  for(int j=0;j<quarryEnemies.Length;j++)quarryEnemies[j].cool=1.3f+j*.52f;
  PlaceRelay();
  if(relay.Pack%QuarryRelay.Packs==0)Talk(relayNames[phase]+(phase>=4?" · 引落石击破矿虫":" · 进入青色光圈"));
 }
 void RelayTick(float dt){
  if(relay.Done)return;
  bool clear=PackClear;
  if(!relay.Active||relay.Ready){
   if(!clear)return;
   relay.Next();hp=Min(100,hp+14);
   if(!relay.Done)StartRelayPack();
   return;
  }
  if(relay.Heal(dt,AtRelay)){
   int gain=Min(6,100-hp);hp+=gain;ClearMarker(ref relayRing);
   if(gain>0)Talk("光圈恢复 · 生命 +"+gain);
  }
  if(relay.Tick(dt,AtRelay,clear)){
   PlaceRelay();Cue(1);
   // Reinforce only a cleared arena. Slower parties never accumulate extra
   // waves. Keep defeated rigs under this pack's root until its checkpoint.
   if(clear&&!relay.Ready){
    float x=RelaySide*(relay.Light==1?1.5f:-1.5f);
    Mob guard=(RelayPhase+relay.Light)%2==0?CrystalSpitter(x,1):QuarryEnemy(1,x,1);
    guard.cool=1.35f;
    quarryEnemies=new[]{guard};
   }
  }
 }
 // Deep seams allow the same locked rockfall that threatens the hero to
 // break a crawler. The player still has to dodge the impact.
 partial void RelayRockImpact(V center){
  if(!relay.Active||RelayPhase<4)return;
  foreach(var m in quarryEnemies){
   if(m.hp<=0||m.kind!=1||m.air>.1f)continue;
   V p=Flat(m.obj.position-QuarryCenter);
   if(!Rules.Disk(p.x,p.z,center.x,center.z,Rules.RockRadius))continue;
   StopSpit(m);
   m.lastDamage=m.hp;m.hp=0;m.death=.68f;m.anchor=m.obj.position;
   m.shove=V.zero;m.crawlerLaunch=false;
   Talk("落石击破矿虫");
  }
 }
 void RetryMineFight(){
  velocity=V.zero;lift=0;immune=2;
  if(relay.Done)return;
  if(relay.Active){relay.Retry();StartRelayPack();}
  else LoadQuarryRoom(quarryStage);
  hero.position=NaturalEncounterPoint(QuarryCenter+V.back*2);
  Talk("原地重试 · 已保留本轮进度");
 }
 void QuarryTick(float dt){
  counterTime=Max(0,counterTime-dt);
  if(!InQuarry)return;
  if(trial==10){ReefTick(dt);return;}
  if(page==0&&Input.GetKeyDown(KeyCode.F)){
   if(MineCacheNear)MineCacheUse();
   else if(ExpeditionAction)UseExpeditionAction();
   else if(QuarryClear)QuarryAdvance();else InteractTrial();
  }
  if(!InQuarry)return;
  if(ContinuousMine&&page==0){
   if(quarryStage<3&&hp>0&&!inspect)RelayTick(dt);
   MineRouteTick(dt);
  }
  if(trial!=0||quarryStage==3){TrialTick(dt);return;}
  if(quarryStage==2)ExpeditionRockTick(dt);
  else if(relay.Active&&RelayPhase==2)QuarryRockTick(dt);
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
      Check(quarryEnemies[2].bossRig!=null&&!quarryEnemies[2].bossRig.beast,"real dwarf skin loaded");
      hero.position=QuarryCenter+V.back*3;QuarryRockTick(2.2f);
      Check(rockWarn!=null&&rockTime>0,"falling rock warning");
      V locked=rockTarget;hero.position=QuarryCenter+V.right*4;int before=hp;
      QuarryRockTick(1.1f);Check(rockTarget==locked&&hp==before&&rockWarn==null,"rockfall locks point and misses outside warning");
     }
     foreach(var m in quarryEnemies){
      if(stage==3){
       Check(QuarryDuel&&step==0&&m.bossRig!=null&&m.bossRig.beast,"guardian begins armored with real beast skin");
       hero.SetPositionAndRotation(m.obj.position+V.back,Quaternion.identity);
       swingId++;impacts=1;Sweep();Check(m.hp==m.maxHp,"armor blocks damage");
       V dir=(nodes[0].position-m.center).normalized;
       hero.position=nodes[0].position+dir*.25f;
       GuardianTick(m,.9f);Check(guardianMove==Rules.Move.ChargeWarning,"charge telegraph");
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
     if(stage<3){
      Check(!QuarryClear&&PackClear,"opening pack alone cannot open gate");
      RelayTick(.01f);
      for(int pack=0;pack<QuarryRelay.PerGate;pack++){
       Check(relay.Active&&relay.Pack==pack&&!QuarryClear,"relay checkpoint");
       if(pack==5){
        hero.position=relayRing.position;RelayTick(1);
        Check(relay.Lit,"activate before retry");
        RetryMineFight();
        Check(relay.Pack==pack&&!relay.Lit&&relayRing!=null,"retry checkpoint");
        var target=quarryEnemies[0];
        RelayRockImpact(Flat(target.obj.position-QuarryCenter));
        Check((target.hp==0)==(stage==2),"deep rockfall can hit guards");
       }
       for(int light=0;light<3;light++){
        hero.position=relayRing.position;
        Check(MineWalkable(MinePosition.x,MinePosition.z,false),"accessible relay "+stage+" "+MinePosition);
        RelayTick(QuarryRelay.Seconds);
       }
       Check(relay.Ready&&!QuarryClear,"live guards block gate");
       foreach(var guard in quarryEnemies){guard.hp=0;guard.death=0;}
       RelayTick(.01f);
      }
     }
     Check(QuarryClear,"clear after death animation");
     if(stage<3){
      V before=hero.position;QuarryAdvance();
      Check(quarryStage==stage&&hero.position==before,"cleared room cannot teleport to next section");
      float entryX=naturalMine?0:stage==1?5:-4;float entryZ=(stage==1?MineSecondEntry:MineThirdEntry)+.03f;
      hero.position=MineOrigin+new V(entryX,MineFloor(entryX,entryZ),entryZ);
      V atEntry=hero.position;MineRouteTick(.05f);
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
    EnterQuarry();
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
   EnterQuarry();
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
   trial=10;EnterQuarry();Check(InQuarry,"reef during cooldown");
   hero.position=QuarryCenter;ReefTick(.2f);
   Check(Abs(TrialPosition.z)>2.5f,"high tide blocks the path");
   hero.position=QuarryCenter;ReefTick(5.1f);
   Check(Abs(TrialPosition.z)<.1f,"low tide opens the path");
   hero.position=QuarryCenter+V.back*4;ReefAction();
   Check(!InQuarry,"return to harbor");
   Debug.Log("DOCK QA PASS ship, crab, unlock, save, tide and return");
   Debug.Log("TRIALS QA PASS 10/10");
   Debug.Log("QUARRY QA PASS two runs, combat, bounds, withdrawal and commissions");
  } finally{
   if(InQuarry)ExitQuarry("测试结束");
   hero.SetPositionAndRotation(position,rotation);
   state=original;hp=oldHp;
  }
 }
}
#endif
