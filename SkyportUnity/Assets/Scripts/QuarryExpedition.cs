using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 // Only the two optional feats yield wedges. Neither writes to inventory.
 const float PairSeconds=7f;
 float pairRemaining;
 bool pairStarted,pairWon,pairClosed,veinBroken,packedKit,kitSpent;
 Transform amberVein;
 static readonly V VeinOffset=new V(-1.6f,0,-2.6f);
 int MineWedges=>(pairWon?1:0)+(veinBroken?1:0);
 int PreparedCracks=>MineWedges-(packedKit||kitSpent?1:0);

 void ResetExpedition(){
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
  var f=new Form();
  for(int i=-1;i<=1;i++){
   V foot=new V(i*.31f,0,i==0?0:.14f);
   V tip=foot+new V(.16f*i,i==0?1.08f:.64f,0);
   f.PropPipe(foot,tip,.21f,.09f,Hex(0xeb8526),6);
   f.PropPipe(tip,tip+V.up*.19f,.105f,.008f,Hex(0xffeb85),6);
  }
  amberVein=f.Finish("琥珀矿簇",quarryRoot,toon);
  V world=QuarryCenter+VeinOffset;
  amberVein.position=new V(world.x,MineGroundWorld(world),world.z);
 }
 bool RockOnVein=>Rules.Disk(rockTarget.x,rockTarget.z,VeinOffset.x,VeinOffset.z,Rules.RockRadius);
 void ExpeditionRockTick(float dt){
  // Resolve only on the real fall, never when a clear cancels a tell.
  bool falling=page==0&&hp>0&&!QuarryClear&&rockTime>0;
  QuarryRockTick(dt);
  if(!falling||rockTime>0||hp<=0||veinBroken||amberVein==null||!RockOnVein)return;
  veinBroken=true;
  amberVein.gameObject.SetActive(false);
  Talk("落石击碎琥珀 · 破甲楔 +1");
 }
 bool PreparingMine=>ContinuousMine&&quarryStage==2&&QuarryClear&&MineWedges>0;
 bool MineKitReady=>ContinuousMine&&quarryStage==3&&!QuarryClear&&packedKit;
 bool ExpeditionAction=>PreparingMine||MineKitReady;
 string ExpeditionButton=>PreparingMine?(packedKit?"换回破甲楔 · F":"一楔换急救 +20 · F"):"急救 +20 · F";
 void UseExpeditionAction(){
  if(page!=0||hp<=0)return;
  if(PreparingMine){packedKit=!packedKit;return;}
  if(!MineKitReady)return;
  if(hp>=100){Talk("生命已满 · 急救包保留");return;}
  int heal=Min(20,100-hp);
  hp+=heal;packedKit=false;kitSpent=true;
  Talk("急救包 · 生命 +"+heal);
 }
 void ApplyMinePreparation(){
  // Called once, after SetupQuarryDuel resets the armor. At least one
  // recovery finisher or a support collision is still required.
  guardianCracks=PreparedCracks;
 }
 string ExpeditionHint(){
  if(quarryStage==1){
   if(QuarryClear)return naturalMine?"走右路找琥珀，左侧有补给":"过桥时避开蒸汽";
   if(!pairStarted)return "首杀后 7 秒内击杀另一只虫";
   if(pairWon)return "双杀成功，取得破甲楔";
   return pairRemaining>0?CeilToInt(pairRemaining)+" 秒内击杀碎岩虫得楔":"击杀剩下的碎岩虫";
  }
  if(QuarryClear){
   if(MineWedges==0)return "进深井后引巨兽撞柱";
   if(packedKit)return PreparedCracks==0?"带急救包进深井":"带急救包和一枚楔进深井";
   return "带 "+PreparedCracks+" 枚破甲楔进深井";
  }
  if(rockTime>0)return !veinBroken&&RockOnVein?"已瞄准琥珀，快闪开！":"快离开落石区！";
  if(veinBroken)return "躲开盾击，清理敌人";
  return naturalMine?"引落石砸碎右路琥珀":"引落石砸碎琥珀";
 }
}
