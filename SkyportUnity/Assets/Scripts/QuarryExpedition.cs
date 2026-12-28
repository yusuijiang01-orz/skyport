using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 // Wedges and medicine belong to this expedition only.
 int bonusWedge,salve;
 const float PairSeconds=7f;
 float pairRemaining;
 bool pairStarted,pairWon,pairClosed,veinBroken,packedKit,kitSpent;
 Transform amberVein;
 static readonly V VeinOffset=new V(-1.6f,0,-2.6f);
 int MineWedges=>(pairWon?1:0)+(veinBroken?1:0);
 int PreparedCracks=>Min(2,bonusWedge+MineWedges-(!bridgeDown&&(packedKit||kitSpent)?1:0));

 bool bridgeDown;
 Transform westRail,eastRail,winch,spanDeck;
 bool ForkPending=>ContinuousMine&&naturalMine&&quarryStage==2&&!bridgeDown&&!veinBroken;
 bool WinchNear=>ForkPending&&Rules.Disk(MinePosition.x,MinePosition.z,-3.15f,4.35f,1.35f);
 bool OnMineSpan(float x,float z)=>bridgeDown&&naturalMine&&x>=-3.45f&&x<=2.45f&&Abs(z-4)<.76f;
 // Climb over the old timber rail, then descend to the ore hall.
 float SpanHeight(float x)=>x< -2.05f?Lerp(.36f,1.26f,(x+3.45f)/1.4f):Lerp(1.26f,.12f,(x+2.05f)/4.5f);
 void SetupMineFork(){
  if(westRail==null){
   westRail=MineGate(-2.6f,5.55f,2.4f);
   eastRail=MineGate(3.55f,2.62f,4);
   var brass=Hex(0xe4ac51);var steel=Hex(0x465b68);
   winch=LoadNaturalMineProp("winch",mineRouteRoot);
   if(winch==null){
   var f=new Form();
   f.Block(new V(0,.42f,0),new V(.39f,.84f,.36f),steel);
   f.Block(new V(0,.1f,0),new V(.65f,.2f,.58f),brass);
   for(int i=0;i<12;i++){
    V a=V.up*.91f+V.back*.24f;
    V rim=a+Quaternion.Euler(0,0,i*30)*V.up*.38f;
    f.Beam(rim,a+Quaternion.Euler(0,0,(i+1)*30)*V.up*.38f,.06f,brass);
    if(i%3==0)f.Beam(a,rim,.05f,steel);
   }
   f.RoundProp(new V(0,.91f,-.27f),V.one*.13f,Hex(0x64ffe1),8);
   winch=f.Finish("木桥转轮",mineRouteRoot,toon);
   }
   winch.localPosition=new V(-3.6f,MineFloor(-3.6f,4.35f),4.45f);
   spanDeck=LoadNaturalMineProp("bridge",mineRouteRoot);
   if(spanDeck==null){
   var deck=new Form();
   for(int i=0;i<20;i++){
    float x=-3.3f+i*.295f;
    deck.Block(new V(x,SpanHeight(x)-.075f,4),new V(.29f,.22f,1.72f),Hex(i%2==0?0xa26841:0x815437));
    for(int side=-1;side<=1;side+=2){
     V stake=new V(x,SpanHeight(x),4+side*.81f);
     if(i%4==0||i==19)deck.Beam(stake,stake+V.up*.62f,.095f,brass);
     if(i>0){
      V prev=new V(x-.295f,SpanHeight(x-.295f),stake.z);
      deck.Beam(prev+V.up*.51f,stake+V.up*.51f,.065f,steel);
      deck.Beam(prev-V.up*.22f,stake-V.up*.22f,.16f,steel);
     }
    }
   }
   spanDeck=deck.Finish("矿道木桥",mineRouteRoot,Below?oldOak:toon);
   }
  }
  spanDeck.gameObject.SetActive(bridgeDown);
  winch.gameObject.SetActive(ForkPending);
  if(ForkPending)eastRail.gameObject.SetActive(true);else OpenMineGate(eastRail);
  // Preserve the encounter slots used by the contact and animation systems.
  for(int i=0;i<quarryEnemies.Length;i++){
   var m=quarryEnemies[i];
   bool skipped=i==0||i==1&&bridgeDown;
   if(skipped)m.hp=0;
   m.obj.gameObject.SetActive(!ForkPending&&!skipped);
  }
 }
 void ResetExpedition(){
  bonusWedge=salve=0;
  bridgeDown=false;westRail=eastRail=winch=spanDeck=null;
  pairRemaining=0;
  pairStarted=pairWon=pairClosed=veinBroken=packedKit=kitSpent=false;
  amberVein=null;
 }
 void TrackCrawlerPair(float dt){
  if(pairClosed||pairWon||quarryEnemies==null||quarryEnemies.Length!=2)return;
  int alive=(quarryEnemies[0].hp>0?1:0)+(quarryEnemies[1].hp>0?1:0);
  if(alive==2)return;
  if(!pairStarted){pairStarted=true;pairRemaining=PairSeconds;}
  else pairRemaining=Max(0,pairRemaining-dt);
  if(alive==0&&pairRemaining>0){
   pairWon=true;
   Talk("双杀 · 取得破甲楔，深井前可改装急救包");
  }
 }

 void BuildAmberVein(){
  // Just inside the ore hall, right of the pit on the native floor.
  // A low breakable outcrop can be walked over to bait a locked drop.
  amberVein=LoadNaturalMineProp("amber",quarryRoot);
  if(amberVein!=null)Debug.Log("AMBER_NATIVE_PASS");
  if(amberVein==null){
  var f=new Form();
  for(int i=-1;i<=1;i++){
   V foot=new V(i*.31f,0,i==0?0:.14f);
   V tip=foot+new V(.16f*i,i==0?1.08f:.64f,0);
   f.PropPipe(foot,tip,.21f,.09f,Hex(0xeb8526),6);
   f.PropPipe(tip,tip+V.up*.19f,.105f,.008f,Hex(0xffeb85),6);
  }
  amberVein=f.Finish("琥珀矿簇",quarryRoot,toon);
  }
  V world=QuarryCenter+VeinOffset;
  amberVein.position=new V(world.x,MineGroundWorld(world),world.z);
 }
 bool RockOnVein=>Rules.Disk(rockTarget.x,rockTarget.z,VeinOffset.x,VeinOffset.z,Rules.RockRadius);
 void ExpeditionRockTick(float dt){
  if(bridgeDown)return;
  if(ForkPending&&rockTime<=0){
   if(MinePosition.x<1.1f||MinePosition.z<-.5f)return;
   if(Rules.Disk(TrialPosition.x,TrialPosition.z,VeinOffset.x,VeinOffset.z,1.1f))rockWait=0;
  }
  // Resolve only on the real fall, never when a clear cancels a tell.
  bool falling=page==0&&hp>0&&!QuarryClear&&rockTime>0;
  QuarryRockTick(dt);
  if(!falling||rockTime>0||hp<=0||veinBroken||amberVein==null||!RockOnVein)return;
  veinBroken=true;
  if(naturalMine)SetupMineFork();
  amberVein.gameObject.SetActive(false);
  Talk("落石击碎琥珀 · 破甲楔 +1");
 }
 bool PreparingMine=>depthHall==0&&!bridgeDown&&ContinuousMine&&quarryStage==2&&QuarryClear&&MineWedges>0;
 bool MineKitReady=>ContinuousMine&&quarryStage==3&&!QuarryClear&&(packedKit||salve>0);
 bool ExpeditionAction=>depthHall>0?DepthAction:WinchNear||PreparingMine||MineKitReady;
 string ExpeditionButton=>depthHall>0?DepthButton:WinchNear?"放下木桥 · F":PreparingMine?(packedKit?"换回破甲楔 · F":"一楔换急救 +20 · F"):"急救 +20 · F";
 void UseExpeditionAction(){
  if(depthHall>0){DepthUse(-1);return;}
  if(page!=0||hp<=0)return;
  if(WinchNear){
   bridgeDown=true;packedKit=true;ClearQuarryMarkers();SetupQuarryRock();
   if(amberVein!=null)amberVein.gameObject.SetActive(false);
   SetupMineFork();
   Talk("木桥已放下 · 获得深井急救包");return;
  }
  if(PreparingMine){packedKit=!packedKit;return;}
  if(!MineKitReady)return;
  if(hp>=100){Talk("生命已满 · 急救包保留");return;}
  int heal=Min(20,100-hp);
  hp+=heal;if(salve>0)salve--;else{packedKit=false;kitSpent=true;}
  Talk("急救包 · 生命 +"+heal);
 }
 void ApplyMinePreparation(){
  // Called once, after SetupQuarryDuel resets the armor. At least one
  // recovery finisher or a support collision is still required.
  guardianCracks=PreparedCracks;
 }
 string ExpeditionHint(){
  if(quarryStage==1){
   if(QuarryClear)return naturalMine?"左路放桥得补给 · 右路引落石取琥珀":"过桥时避开蒸汽";
   if(!pairStarted)return "首杀后 7 秒内击杀另一只虫";
   if(pairWon)return "双杀成功，取得破甲楔";
   return pairRemaining>0?CeilToInt(pairRemaining)+" 秒内击杀碎岩虫得楔":"击杀剩下的碎岩虫";
  }
  if(ForkPending){
   if(rockTime>0)return RockOnVein?"落石锁定琥珀 · 快闪开":"避开落石，再靠近琥珀";
   if(MinePosition.x< -1.5f)return "沿左桥避开蒸汽 · 操作转轮";
   if(MinePosition.x>1)return "走近琥珀引落石 · 破矿得双份";
   return "左路避开晶刺虫 · 右路引落石取琥珀";
  }
  if(bridgeDown&&MinePosition.x<2&&!QuarryClear)return "右转过木桥 · 击败守护者";
  if(QuarryClear){
   if(bridgeDown)return "沿矿道前往深井 · 急救包已带上";
   if(MineWedges==0)return "进深井后引巨兽撞柱";
   if(packedKit)return PreparedCracks==0?"带急救包进深井":"带急救包和一枚楔进深井";
   return "带 "+PreparedCracks+" 枚破甲楔进深井";
  }
  if(rockTime>0)return !veinBroken&&RockOnVein?"已瞄准琥珀，快闪开！":"快离开落石区！";
  if(veinBroken||bridgeDown){
   if(quarryEnemies.Length>2&&quarryEnemies[2].windup>0){
    var guard=quarryEnemies[2];
    return guard.dwarfAttack==2?"震地 · 跳起或闪避":guard.dwarfAttack==1?"盾击连招 · 闪避打断":"横锤 · 侧向闪避";
   }
   return "精准闪避让守护者失衡";
  }
  return naturalMine?"引落石砸碎右路琥珀":"引落石砸碎琥珀";
 }
}
