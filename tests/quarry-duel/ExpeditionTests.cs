using UnityEngine;
using V=UnityEngine.Vector3;

public partial class Pass {
 static void ExpeditionTests(){
  var p=new Pass(1);
  p.BuildMineRoute();
  p.quarryEnemies=new[]{p.QuarryEnemy(1,0,0),p.QuarryEnemy(1,1,0)};
  p.MineRouteTick(20);
  Assert(!p.pairStarted,"approach is untimed");
  p.quarryEnemies[0].hp=0;p.MineRouteTick(.05f);
  p.MineRouteTick(7.1f);p.quarryEnemies[1].hp=0;p.MineRouteTick(.05f);
  Assert(p.MineWedges==0,"late kill gives no wedge");
  p.ResetExpedition();p.MineRouteTick(.05f);
  Assert(p.MineWedges==1,"same swing double kill counts");
  p.ResetExpedition();p.quarryEnemies[1].hp=1;p.MineRouteTick(.05f);
  p.quarryEnemies[1].hp=0;p.MineRouteTick(6.9f);p.MineRouteTick(.05f);
  Assert(p.MineWedges==1&&!p.ExpeditionAction,"fast pair counted once and cannot be traded yet");

  p.quarryStage=2;p.quarryRoot=new Transform{position=p.QuarryCenter};
  p.BuildAmberVein();p.SetupQuarryRock();
  V at=p.amberVein.position-MineOrigin;
  Assert(QuarryRouteRules.Walkable(at.x,at.z,2,false),"fallback outcrop on floor");
  p.Place(V.right*3);p.ExpeditionRockTick(2.2f);
  p.Place(VeinOffset);p.ExpeditionRockTick(1.1f);
  Assert(!p.veinBroken,"standing at the vein after a distant lock cannot mine it");
  p.ExpeditionRockTick(4.9f);
  Assert(p.RockOnVein&&p.rockTime>0,"drop locked on amber");
  p.page=1;p.ExpeditionRockTick(10);p.page=0;
  Assert(!p.veinBroken,"pause prevents harvesting");
  p.QuarryClear=true;p.ExpeditionRockTick(1.1f);
  Assert(!p.veinBroken,"canceled tell gives no wedge");
  p.QuarryClear=false;p.ExpeditionRockTick(4.9f);
  p.Place(VeinOffset+V.right*2);p.ExpeditionRockTick(1.1f);
  Assert(p.hp==100&&p.MineWedges==2&&!p.amberVein.gameObject.activeSelf,"dodge mines without damage");
  p.Place(VeinOffset);p.ExpeditionRockTick(4.9f);p.ExpeditionRockTick(1.1f);
  Assert(p.hp==88&&p.MineWedges==2,"second impact still hurts and cannot farm");
  p.UseExpeditionAction();Assert(!p.packedKit,"must clear hall first");
  p.QuarryClear=true;p.UseExpeditionAction();
  Assert(p.packedKit&&p.PreparedCracks==1,"trade exactly one crack");
  p.UseExpeditionAction();Assert(!p.packedKit&&p.PreparedCracks==2,"packing is reversible");

  p.quarryStage=3;p.QuarryClear=false;p.SetupQuarryDuel();p.ApplyMinePreparation();
  var boss=p.quarryEnemies[0];boss.hp=15;p.GuardianHealth(boss);
  Assert(p.guardianCracks==2&&p.step==0&&!p.MineKitReady,"preparation alone cannot expose");
  p.GuardianArmoredHit(boss,3);Assert(p.step==0,"attacks outside recovery still blocked");
  p.guardianMove=QuarryDuelRules.Move.Recovery;p.GuardianArmoredHit(boss,3);
  Assert(p.step==1&&boss.exposed,"two wedges need one recovery finisher");

  p.quarryStage=2;p.QuarryClear=true;p.UseExpeditionAction();
  p.quarryStage=3;p.QuarryClear=false;p.SetupQuarryDuel();p.ApplyMinePreparation();
  p.hp=100;p.UseExpeditionAction();
  Assert(p.MineKitReady&&p.guardianCracks==1,"full health keeps kit");
  p.hp=0;p.UseExpeditionAction();Assert(p.hp==0,"kit never revives");
  p.hp=65;p.UseExpeditionAction();p.UseExpeditionAction();
  Assert(p.hp==85&&!p.MineKitReady&&p.guardianCracks==1,"single heal never refunds boss crack");
  p.ApplyMinePreparation();Assert(p.guardianCracks==1,"retry cannot refund a consumed kit crack");
  p.pairClosed=true;p.pairWon=false;p.quarryEnemies=new[]{p.QuarryEnemy(1,0,0),p.QuarryEnemy(1,1,0)};p.quarryEnemies[0].hp=p.quarryEnemies[1].hp=0;p.TrackCrawlerPair(.05f);Assert(!p.pairWon,"later relay packs do not award opening double kill");
  p.BuildMineRoute();Assert(!p.packedKit&&p.MineWedges==0&&!p.pairStarted,"new expedition clears run state");
 }
}
