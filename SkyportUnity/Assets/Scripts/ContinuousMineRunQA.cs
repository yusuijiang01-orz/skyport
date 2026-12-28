#if UNITY_EDITOR || (UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA)
using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using R=QuarryDuelRules;

// Deterministic continuous controller journey. Unlike isolated combat fixtures,
// only the initial offline loadout is set. After entering, every movement,
// damage, animation, gate, armor transition and payout is produced by game logic.
public partial class Pass {
 bool qaMineRunActive;
 float qaMineElapsed,qaMineDistance;
 bool qaMineArmorVerified;
 int qaMineLowestHp,qaMineStage,qaMineAttacks,qaMineRolls,qaMineTides,qaMineGales,qaMineUndertowHits;
 Vector2Int QAMineCell(V p)=>new Vector2Int(Mathf.RoundToInt((p.x-naturalNav.X0)/naturalNav.Pitch),Mathf.RoundToInt((p.z-naturalNav.Z0)/naturalNav.Pitch));
 V QAMinePoint(Vector2Int p)=>new V(naturalNav.X0+p.x*naturalNav.Pitch,0,naturalNav.Z0+p.y*naturalNav.Pitch);
 bool QAMineCellOK(Vector2Int p){var v=QAMinePoint(p);return p.x>=0&&p.y>=0&&p.x<naturalNav.Width&&p.y<naturalNav.Depth&&MineWalkable(v.x,v.z,QuarryClear);}
 // Use the actual navigation surface and current gate state; never move the
 // character directly. Replan when targets, gates or collision change.
 V QAMineWaypoint(V destination,float within){
  V origin=MinePosition;Vector2Int start=QAMineCell(origin);
  var queue=new Queue<Vector2Int>();var parent=new Dictionary<Vector2Int,Vector2Int>();
  queue.Enqueue(start);parent[start]=start;
  Vector2Int found=start;float best=V.Distance(origin,destination);
  var dirs=new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
  while(queue.Count>0){
   var at=queue.Dequeue();var point=QAMinePoint(at);float d=V.Distance(point,destination);
   if(d<best){best=d;found=at;}
   if(d<=within){found=at;break;}
   foreach(var dir in dirs){var next=at+dir;if(parent.ContainsKey(next)||!QAMineCellOK(next))continue;parent[next]=at;queue.Enqueue(next);}
  }
  if(found==start)return destination;
  var chain=new List<Vector2Int>();while(found!=start){chain.Add(found);found=parent[found];}
  // Look ahead only along a collision-valid straight segment. This prevents
  // the controller from oscillating at adjacent 20cm grid centers.
  for(int i=Math.Max(0,chain.Count-8);i<chain.Count;i++){
   var p=QAMinePoint(chain[i]);int count=Math.Max(1,Mathf.CeilToInt(V.Distance(origin,p)/.08f));bool safe=true;
   for(int j=1;j<=count;j++){var test=V.Lerp(origin,p,j/(float)count);if(!MineWalkable(test.x,test.z,QuarryClear)){safe=false;break;}}
   if(safe)return p;
  }
  return QAMinePoint(chain[chain.Count-1]);
 }
 Vector2 QAMineAxis(V local){var d=local-MinePosition;d.y=0;if(d.magnitude<.045f)return Vector2.zero;var v=Quaternion.Inverse(View)*d.normalized;float amount=d.magnitude<.55f?.5f:1f;return new Vector2(v.x,v.z)*amount;}
 void QAMineFrame(Vector2 axis,bool attack){
  const float dt=1f/40;V before=hero.position;int oldStage=quarryStage;int armorStep=step;bool combatFrozen=freeze>0;
  var timingAct=act;int timingImpacts=impacts;bool timingDodge=DodgeWindow;bool timingReady=Ready;
  int timingEnemyHp=0;foreach(var enemy in quarryEnemies)timingEnemyHp+=Math.Max(0,enemy.hp);
  int timingHeroHp=hp;bool timingRollRequested=rollRequest>0;
  Tick(dt,axis,attack,true);if(!combatFrozen&&freeze<=0)QuarryTick(dt);Follow();TickImpactVfx(dt);
  int afterEnemyHp=0;foreach(var enemy in quarryEnemies)afterEnemyHp+=Math.Max(0,enemy.hp);
  if(undertow&&act==Act.GaleSkill&&afterEnemyHp<timingEnemyHp&&oldStage==quarryStage)qaMineUndertowHits++;
  if(timingAct!=act||timingImpacts!=impacts||timingDodge!=DodgeWindow||timingReady!=Ready||combatFrozen!=(freeze>0)||timingEnemyHp!=afterEnemyHp||timingHeroHp!=hp||timingRollRequested){
   Debug.Log(FormattableString.Invariant($"COMBAT_TIMING stage={oldStage} t={qaMineElapsed+dt:F3} prev={timingAct} act={act} clip={current.t:F3} impact={impacts} attack={(attack?1:0)} rollRequest={(timingRollRequested?1:0)} dodge={(DodgeWindow?1:0)} ready={(Ready?1:0)} frozen={(freeze>0?1:0)} damage={timingEnemyHp-afterEnemyHp} playerDamage={timingHeroHp-hp}"));
  }
  qaMineElapsed+=dt;qaMineLowestHp=Math.Min(qaMineLowestHp,hp);
  if(InQuarry){float dist=V.Distance(Flat(hero.position),Flat(before));// Wind-step uses a 1.18x smoothstep. Check its actual displacement
   // budget at this clip time, while retaining the ordinary movement bound.
   float limit=.65f;
   if(act==Act.GaleSkill&&!undertow&&timingAct==act)
    limit=Mathf.Max(limit,GaleSkillRules.TravelAt(current.t)-GaleSkillRules.TravelAt(current.t-dt*1.18f)+.001f);
   PreviewAssert(dist<limit,"discontinuous movement "+dist+" limit="+limit+" act="+act);qaMineDistance+=dist;
   PreviewAssert(naturalNav.Surface(MinePosition.x,MinePosition.z),"controller left walkable cave floor at "+MinePosition+" from "+Flat(before-MineOrigin)+" stage="+quarryStage+" act="+act);}
  PreviewAssert(hp>0&&InQuarry,"mine run failed without payout; stage "+oldStage+" elapsed "+qaMineElapsed+" lowest "+qaMineLowestHp);
  if(oldStage==3&&armorStep==0&&step>0){qaMineArmorVerified=true;Debug.Log("MINE_CONTINUOUS_ARMOR cracks="+guardianCracks+" pillar="+guardianPillar+" hp="+hp);}
  if(oldStage!=quarryStage){Debug.Log("MINE_CONTINUOUS_STAGE "+oldStage+"->"+quarryStage+" hp="+hp+" local="+MinePosition+" elapsed="+qaMineElapsed+" distance="+qaMineDistance);}
 }
 void ContinuousMineRunQA(string scenario){
  if(scenario=="mine-run-entry"||scenario=="mine-run-spin-entry"){
   PreviewAssert(!qaMineRunActive,"mine journey already active");if(InQuarry)ExitQuarry("QA reset before entry");if(CapitalExploring)LeaveCapital();
   undertow=scenario=="mine-run-spin-entry";qaMineUndertowHits=0;state=new Save();state.cash=9;life.weaponRank=1;RefreshWeaponVisual();PreviewAssert(sword!=null&&sword==blade.GetComponent<Renderer>(),"weapon shadow caster not refreshed");hp=100;page=0;freeze=0;lift=0;velocity=V.zero;orbit=0;Halt();Play(Act.Idle,0);Sample(0,1);
   // Before entering the mine, follow the real harbor route to its authored
   // mine entrance; after settlement the player must stand at that real return point.
   var startMine=Place("mine");Navigate(startMine);
   for(int i=0;i<2200&&walking!=null;i++){var d=AutoDelta(.13f);if(walking!=null)AutoStep(d);}
   PreviewAssert(walking==null&&Destination(hero.position,startMine),"real mine entrance approach failed");
   EnterQuarry();PreviewAssert(InQuarry&&naturalMine&&quarryStage==1&&Array.TrueForAll(quarryEnemies,m=>m.crawlerRig!=null),"real continuous mine or crawler missing");
   qaMineRunActive=true;qaMineArmorVerified=false;PreviewAssert(mineBackdropActive&&!legacyCloudline.enabled,"underground wallpaper visible");qaMineElapsed=qaMineDistance=0;qaMineLowestHp=hp;qaMineStage=1;qaMineAttacks=qaMineRolls=qaMineTides=qaMineGales=0;Follow();fade=0;
   Debug.Log("MINE_CONTINUOUS_ENTRY local="+MinePosition+" rank="+life.weaponRank+" undertow="+undertow);return;
  }
  PreviewAssert(qaMineRunActive&&InQuarry,"mine journey missing");
  if(scenario=="mine-run-contacts-off"||scenario=="mine-run-contacts-on"){
   PreviewAssert(qaMineStage==1&&mineContacts!=null&&mineContacts.Length==6,"bounded cave contact pool missing");
   bool show=scenario.EndsWith("-on",StringComparison.Ordinal);
   if(show){
    MineContactUpdate();
    PreviewAssert(mineContacts[0].renderer.enabled&&mineContacts[3].renderer.enabled&&mineContacts[4].renderer.enabled&&mineContacts[1].renderer.enabled&&mineContacts[2].renderer.enabled,"hero or crawler contact missing");
    foreach(var patch in mineContacts)if(patch.renderer.enabled){
     PreviewAssert(patch.indices.Count<=216&&patch.indices.Count>0,"contact triangle budget");
     foreach(int i in patch.indices){
      V v=patch.root.position+patch.vertices[i];
      PreviewAssert(MineContactPoint(v,out float y)&&Mathf.Abs(v.y-y)<.055f&&v.y>y,"contact vertex must follow walkable floor");
     }
    }
    float grounded=mineContacts[0].opacity;V before=hero.position;
    hero.position=before+V.up*1.5f;MineContactUpdate();
    PreviewAssert(mineContacts[0].opacity<grounded*.26f&&!mineContacts[1].renderer.enabled&&!mineContacts[2].renderer.enabled,"jump must fade body shadow and release foot contact");
    hero.position=before;MineContactUpdate();
    PreviewAssert(Mathf.Abs(mineContacts[0].opacity-grounded)<.002f,"landing must restore original contact");
    Debug.Log("MINE_CONTACT_AIRBORNE_PASS ground="+grounded+" pool="+mineContacts.Length);
   }else ClearMineContacts();
   Debug.Log("MINE_CONTACT_FRAME "+scenario+" position="+MinePosition+" camera="+cam.transform.position);return;
  }
  if(scenario=="mine-run-ground-original"||scenario=="mine-run-ground-refined"){
   bool legacy=scenario.EndsWith("-original",StringComparison.Ordinal);
   var floor=naturalMineMaterials.Find(m=>m!=null&&m.mainTexture!=null&&(m.mainTexture.name=="earth-base"||m.mainTexture.name=="earth-detail-base"));
   PreviewAssert(floor!=null&&qaMineStage==1,"weathered floor missing");
   PreviewAssert(floor.GetFloat("_GroundMode")==(legacy?1:0),"ground material not in expected starting mode");
   floor.mainTexture=Resources.Load<Texture2D>(legacy?"NaturalMine/earth-base":"NaturalMine/earth-detail-base");
   PreviewAssert(floor.mainTexture!=null,"ground texture missing");
   floor.SetFloat("_GroundMode",legacy?0:1);
   Debug.Log("MINE_GROUND_FRAME "+scenario+" material="+floor.mainTexture.name+" position="+MinePosition+" camera="+cam.transform.position);return;
  }
  int goal=scenario=="mine-run-middle"?2:scenario=="mine-run-boss"?3:scenario=="mine-run-payout"?4:0;
  PreviewAssert(goal>0&&goal==qaMineStage+1,"invalid continuous checkpoint order");
  V waypoint=MinePosition;int replan=0;float since=qaMineElapsed;
  while(qaMineElapsed-since<(goal==4?150:950)&&quarryStage<goal){
   if(QuarryClear&&quarryStage==3){
    PreviewAssert(goal==4&&step>0&&qaMineArmorVerified,"armored boss not legitimately defeated");int old=life.quarryClears;int ore=life.ore;float cash=state.cash;
    QuarryAdvance();PreviewAssert(!InQuarry&&life.quarryClears==old+1&&life.ore==ore+8&&life.amber==2&&Mathf.Abs(state.cash-cash-12)<.001f&&life.weaponRank==1&&!CanEnterQuarry&&!mineBackdropActive&&harborSkyActive&&!legacyCloudline.enabled&&cam.clearFlags==CameraClearFlags.Skybox,"wrong payout or cooldown");
    PreviewAssert(CommissionJourney&&Destination(hero.position,Place("mine")),"actual returned player must see mine commission guide");Debug.Log("MINE_COMMISSION_GUIDE_READY");
    if(undertow){PreviewAssert(qaMineUndertowHits>0,"equipped Undertow never hit in continuous route");Debug.Log("MINE_CONTINUOUS_UNDERTOW_PASS hits="+qaMineUndertowHits+" casts="+qaMineGales);}
    qaMineRunActive=false;qaMineStage=4;Follow();PreviewAssert(!mineContactsVisible&&Array.TrueForAll(mineContacts,p=>!p.renderer.enabled),"mine shadows survived exit");fade=0;Debug.Log("MINE_CONTINUOUS_PAYOUT hp="+hp+" lowest="+qaMineLowestHp+" elapsed="+qaMineElapsed+" distance="+qaMineDistance+" cash="+state.cash+" ore="+life.ore+" attacks="+qaMineAttacks+" rolls="+qaMineRolls+" tide="+qaMineTides+" gale="+qaMineGales);return;
   }
   Mob enemy=null;float nearest=999;
   foreach(var m in quarryEnemies)if(m.hp>0){float dist=V.Distance(Flat(m.obj.position),Flat(hero.position));if(dist<nearest){nearest=dist;enemy=m;}}
   Vector2 axis=Vector2.zero;bool attack=false;
   if(depthHall==1){
    if(CartStopped&&AtCart)DepthUse(DeepCourse.Lane(junction,bridgeDown));
    axis=QAMineAxis(new V(0,0,DeepClear?78:cartZ-1));
   }else if(depthHall==3){
    float z=MinePosition.z;
    foreach(int vent in VentZ)if(z>vent-2&&z<vent-1.6f)RequestJump(.28f);
    axis=QAMineAxis(new V(DeepCourse.Axis(z+1),0,z+1));
   }else if(depthHall==2&&powerMask!=31&&(enemy==null||MinePosition.z<99)){
    int plan=DeepCourse.Solution(powerMask);
    for(int i=0;i<5;i++)if((plan&(1<<i))!=0){
     if(NearNode()==i)DepthUse(-1);
     else axis=QAMineAxis(new V(DeepCourse.SwitchX[i],0,DeepCourse.SwitchZ[i]));
     break;
    }
   }else if(depthHall>0&&DeepClear){
    axis=QAMineAxis(new V(0,0,DeepCourse.Gates[depthHall]+1));
   }else if(ForkPending){
    var dest=QuarryCenter+VeinOffset-MineOrigin;
    if(replan--<=0){waypoint=QAMineWaypoint(dest,.3f);replan=5;}
    axis=QAMineAxis(waypoint);
   }else if(enemy==null){
    if(QuarryClear){var dest=new V(0,0,(quarryStage==1?MineSecondEntry:Below?DeepCourse.Start:MineThirdEntry)+.35f);if(replan--<=0){waypoint=QAMineWaypoint(dest,.07f);replan=8;}axis=QAMineAxis(waypoint);}
   }else{
    V dest=Flat(enemy.obj.position-MineOrigin);V toward=dest-MinePosition;float facing=V.Dot(hero.forward,toward.normalized);
    bool beast=QuarryDuel;float range=beast?2.2f:1.75f;
    // Avoid locked timed hazards using ordinary dodge input; don't modify
    // cooldown or immunity. When possible walk away from the charge line.
    bool rock=rockTime>0&&rockTime<.31f&&V.Distance(Flat(rockTarget),Flat(TrialPosition))<1.65f;
    bool warning=enemy.windup>0&&enemy.windup<.26f&&V.Distance(Flat(enemy.aim),Flat(hero.position))<2f;
    if(beast&&(guardianMove==R.Move.ChargeWarning&&guardianTimer<.40f||guardianMove==R.Move.SlamWarning&&guardianTimer<.28f||guardianMove==R.Move.SweepWarning&&guardianTimer<.28f))warning=true;
    if((rock||warning)&&cool<=0&&act!=Act.Roll){
     V side=new V(-toward.z,0,toward.x).normalized;var a=MinePosition+side*2f;var b=MinePosition-side*2f;
     if(!MineWalkable(a.x,a.z,QuarryClear))a=MineWalkable(b.x,b.z,QuarryClear)?b:MinePosition-toward.normalized*2;
     axis=QAMineAxis(a);RequestRoll(.18f);qaMineRolls++;
    }else if((beast&&step==0&&guardianMove==R.Move.Recovery||!beast||step>0)&&nearest<3.5f&&facing>.76f&&Ready&&tideCooldown<=0&&(!beast||step>0)){
     RequestTideSkill();qaMineTides++;
    }else if((!beast||step>0)&&(undertow?nearest<1.85f&&nearest>.65f:nearest<3.25f&&nearest>1.3f)&&facing>.78f&&Ready&&galeCooldown<=0){
     RequestGaleSkill();qaMineGales++;
    }else if(nearest<=range&&facing>-.1f){attack=true;if(Ready)qaMineAttacks++;}
    else if(nearest<=range||depthHall>0||beast&&Below){axis=QAMineAxis(dest);}
    else {if(replan--<=0){waypoint=QAMineWaypoint(dest,range*.75f);replan=8;}axis=QAMineAxis(waypoint);}
   }
   if(ForkPending&&rockTime>0&&rockTime<.32f&&cool<=0&&act!=Act.Roll&&V.Distance(Flat(rockTarget),Flat(TrialPosition))<1.65f){
    axis=QAMineAxis(MinePosition+(TrialPosition.x>0?V.left:V.right)*2);RequestRoll(.18f);qaMineRolls++;
   }
   bool locked=ForkPending;
   QAMineFrame(axis,attack);
   if(locked&&!ForkPending){
    PreviewAssert(veinBroken&&!bridgeDown,"east encounter must start on impact");
    CheckBossContact(2);
   }
  }
  PreviewAssert(quarryStage==goal,"mine run checkpoint timed out stage="+quarryStage+" local="+MinePosition+" hp="+hp+" remaining="+string.Join(",",Array.ConvertAll(quarryEnemies,m=>m.hp))+" armor="+step+" cracks="+guardianCracks+" elapsed="+qaMineElapsed);
  if(goal==2){PreviewAssert(mineCache!=null&&mineCache.name=="Native mine supply"&&mineCache.GetComponentsInChildren<MeshRenderer>().Length>=6,"authored supply prop fallback");PreviewAssert(naturalMineMaterials.Exists(m=>m!=null&&m.mainTexture!=null&&m.mainTexture.name=="slate-detail-base"),"refined rock texture fallback");Debug.Log("MINE_NATIVE_SUPPLY_PASS");int crystals=naturalMineMaterials.FindAll(m=>m!=null&&m.GetFloat("_CrystalMode")>.5f).Count;PreviewAssert(crystals==5,"four cave facets and the siding crystal must use optical detail");Debug.Log("MINE_CRYSTAL_OPTICAL_PASS groups="+crystals);}
  if(goal==3){PreviewAssert(nodes[0].name=="Native mine support"&&nodes[1].name=="Native mine support"&&nodes[0].GetComponentsInChildren<MeshRenderer>().Length>=8,"authored support prop fallback");PreviewAssert(naturalMineMaterials[0].GetVector("_MineLampA").w==1&&naturalMineMaterials[0].GetVector("_MineLampB").w==1,"support lamp activation");Debug.Log("MINE_NATIVE_SUPPORT_PASS");}
  qaMineStage=goal;PreviewAssert(goal==2?quarryEnemies[2].bossRig!=null&&!quarryEnemies[2].bossRig.beast:quarryEnemies[0].bossRig!=null&&quarryEnemies[0].bossRig.beast,"real boss rig unavailable");Follow();fade=0;
  if(ForkPending)return;
  CheckBossContact(goal);
 }
 void CheckBossContact(int goal){
  var bossPatch=mineContacts[goal==2?5:3];
  PreviewAssert(bossPatch.renderer.enabled&&bossPatch.indices.Count>0&&bossPatch.mesh.bounds.size.z>(goal==2?1.1f:2.2f),"native boss ground contact missing stage="+goal+" enabled="+bossPatch.renderer.enabled+" triangles="+bossPatch.indices.Count/3+" bounds="+bossPatch.mesh.bounds.size+" origin="+bossPatch.root.position+" boss="+quarryEnemies[goal==2?2:0].obj.position+" hp="+quarryEnemies[goal==2?2:0].hp+" hero="+hero.position);
  Debug.Log("MINE_CONTACT_BOSS_PASS stage="+goal+" bounds="+bossPatch.mesh.bounds.size+" triangles="+bossPatch.indices.Count/3);
 }
}
#endif
