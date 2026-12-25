#if UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA
using UnityEngine;
using System;
using System.Runtime.InteropServices;
using V=UnityEngine.Vector3;

// The script does not exist in normal WebGL or production builds. It works
// only on exact loopback, explicit QA query, offline guest and checking=true;
// no writes via Persist. Stages are selected for inspection, not claimed as
// a human playthrough. The separate combat test calls actual game logic.
public partial class Pass {
 [DllImport("__Internal")] static extern int SkyportLocalQAAllowed();
 [Serializable] class FullWebPaths { public FullWebRoute[] routes; }
 [Serializable] class FullWebRoute { public string name; public V[] points; }
 void PreviewFullCityMobile(){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/QAPaths");PreviewAssert(asset!=null,"full city QA paths missing");
  var data=JsonUtility.FromJson<FullWebPaths>(asset.text);
  location=Place("dock");PreviewAssert(location!=null,"dock missing");
  V old=location.point;hero.SetPositionAndRotation(old,Quaternion.identity);float cash=state.cash;float originalFov=cam.fieldOfView;
  // A true midnight in the legacy clock reproduces the user's iPhone report.
  time=this.data.daySeconds*.5f;TownTime();
  PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")>.99f,"old harbour dusk not preserved");
  PreviewAssert(EnterCapital()&&capitalFullActive&&capitalMobileFull&&capitalFullManifest.allLandmarks==8&&Math.Abs(cam.fieldOfView-CapitalWideFov)<.01f&&sun.shadows!=LightShadows.None,"complete mobile city did not load");
  PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")==0&&RenderSettings.fogColor==Form.Hex(0x94bfd6),"capital entry kept legacy night tint");
  TownTime();PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")==0&&time==this.data.daySeconds*.5f,"capital frame tint or actual clock changed");
  // Actual movement via existing controller on baked, connected routes.
  foreach(string name in new[]{"merchant aisle","guild reception","cathedral interior","mine"}){
   var route=Array.Find(data.routes,r=>r.name==name);PreviewAssert(route!=null,"actual route missing "+name);
   PreviewWalkCapital(route.points);Follow();
   int expected=name=="merchant aisle"?6:name=="guild reception"?8:name=="cathedral interior"?7:2;
   PreviewAssert(capitalNearIndex==expected&&capitalNearMeshes.Count>0&&!capitalNearFailed[expected],"native detail group failed "+name);
   Debug.Log("FULL_MOBILE_REACHED "+name+" near="+capitalNearIndex);
   if(name=="mine"){
    life.quarryReady=0;V before=hero.position;
    PreviewAssert(CapitalEnterMine()&&InQuarry&&naturalMine&&Math.Abs(cam.fieldOfView-originalFov)<.01f&&sun.shadows==LightShadows.None,"continuous mine entrance or camera restore failed");
    PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")>.99f,"mine did not recover original clock tint");
    ExitQuarry("独立预览测试");
    PreviewAssert(CapitalExploring&&V.Distance(hero.position,before)<.10f&&Math.Abs(cam.fieldOfView-CapitalWideFov)<.01f&&sun.shadows!=LightShadows.None,"mine return or skyline camera restore failed");
    PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")==0,"mine return did not restore fixed daytime capital");
   }
   var back=(V[])route.points.Clone();Array.Reverse(back);PreviewWalkCapital(back);
  }
  PreviewAssert(state.cash==cash&&LeaveCapital()&&!capitalActive&&V.Distance(hero.position,old)<.10f&&Math.Abs(cam.fieldOfView-originalFov)<.01f&&sun.shadows==LightShadows.None,"old dock/coins/camera invariant failed");
  PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")>.99f&&RenderSettings.fogColor==Form.Hex(0x494e82),"harbour night not restored on leaving capital");
  PreviewAssert(EnterCapital()&&capitalMobileFull,"full city second entry failed");
  PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")==0,"second city entry kept tint");
  Debug.Log("CAPITAL_DAYLIGHT_TRANSITIONS_PASS harbour midnight, city daylight, mine, city and harbour return; clock intact");
  var plaza=Array.Find(data.routes,r=>r.name=="central plaza");PreviewWalkCapital(plaza.points);
  hero.rotation=Quaternion.identity;orbit=0;Follow();fade=0; // arrival toast has expired on this completed route
  var feet=cam.WorldToViewportPoint(hero.position+V.up*.10f);var shoulders=cam.WorldToViewportPoint(hero.position+V.up*1.35f);
  PreviewAssert(feet.z>0&&feet.x>.30f&&feet.x<.70f&&feet.y>.02f&&feet.y<.48f&&shoulders.y>feet.y&&shoulders.y<.7f,"city framing lost hero at central plaza "+feet+" "+shoulders);
  Debug.Log("CAPITAL_SKYLINE_FRAMING_PASS feet="+feet+" shoulders="+shoulders+" fov="+cam.fieldOfView);
  Debug.Log("FULL_MOBILE_QA_PASS eight landmarks, new detail groups, actual walkability, original mine and dock return");
 }
 static void PreviewAssert(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
 void PreviewWalkCapital(params V[] points){
  foreach(var target in points){
   int limit=Mathf.CeilToInt(Flat(CapitalOrigin+target-hero.position).magnitude/.32f)+60;
   for(int i=0;i<limit;i++){
    V d=Flat(CapitalOrigin+target-hero.position);if(d.magnitude<.06f)break;
    TravelBy(V.ClampMagnitude(d,.32f));
   }
   V p=hero.position-CapitalOrigin;
   PreviewAssert(Flat(p-target).magnitude<.14f&&Math.Abs(p.y-target.y)<.36f,"capital reachable path failed "+target);
  }
 }
 [UnityEngine.Scripting.Preserve]
 public void LocalPreviewQA(string scenario){
  if(!checking||shared||SkyportLocalQAAllowed()==0){Debug.LogWarning("SKYPORT_LOCAL_QA denied");return;}
  try{
   // This QA route starts with an actual GUI click and uses the original
   // collision-checked automatic walk, then another actual dock GUI click.
   if(scenario=="capital-guide-walk"){
    var dock=Place("dock");PreviewAssert(walking==dock&&capitalGuideRequested,"spawn main-city UI did not begin the dock route");
    for(int i=0;i<2000&&walking!=null;i++){var d=AutoDelta(.13f);if(walking!=null)AutoStep(d);}
    PreviewAssert(walking==null&&!capitalGuideRequested&&DockEntranceNear(dock)&&Destination(hero.position,dock),"auto guide did not reach actual dock");
    orbit=0;Follow();fade=0;Debug.Log("CAPITAL_GUIDE_DOCK_REACHED "+hero.position);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="capital-guide-arrived"){
    PreviewAssert(CapitalExploring&&capitalFullActive&&capitalMobileFull,"dock GUI click did not enter original capital");
    Debug.Log("CAPITAL_GUIDE_ACTUAL_ENTRY_PASS");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(InQuarry)ExitQuarry("独立预览测试");
   if(CapitalExploring)LeaveCapital();
   hp=100;lift=0;velocity=V.zero;orbit=0;page=0;inspect=false;hidden=false;freeze=0;Halt();ResetImpactVfx();
   Play(Act.Idle,0);Sample(0,1);
   if(scenario=="capital-guide-spawn"){
    hero.SetPositionAndRotation(At(0,-53),Quaternion.identity);orbit=0;Follow();fade=0;
    PreviewAssert(CapitalGuideVisible&&Inside&&Place("dock")!=null,"spawn guide not available");
   }else if(scenario=="full-capital"){PreviewFullCityMobile();
   }else if(scenario=="capital-dusk-legacy"||scenario=="capital-dusk-fixed"){
    location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);
    time=data.daySeconds*.5f;TownTime();
    PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")>.99f,"harbour dusk missing before entry");
    PreviewAssert(EnterCapital()&&capitalFullActive&&capitalMobileFull,"city entry failed");
    hero.rotation=Quaternion.identity;orbit=180;Follow();fade=0;TownTime();
    PreviewAssert(time==data.daySeconds*.5f&&Shader.GetGlobalFloat("_HarbourDusk")==0&&RenderSettings.fogColor==Form.Hex(0x94bfd6),"fixed daylight or original clock wrong");
    // QA-only reproduction of the exact old shader tint, no production code path.
    if(scenario=="capital-dusk-legacy")ApplyWorldDayTint(false);
    Debug.Log("CAPITAL_DUSK_FRAME "+scenario+" dusk="+Shader.GetGlobalFloat("_HarbourDusk")+" clock="+cycle);
   }else if(scenario=="merchant-shadow-off"||scenario=="merchant-shadow-on"||scenario=="merchant-baked"){
    var qa=Resources.Load<TextAsset>("GrandCapitalFull/QAPaths");PreviewAssert(qa!=null,"no city QA paths");
    var routes=JsonUtility.FromJson<FullWebPaths>(qa.text).routes;
    var route=Array.Find(routes,r=>r.name=="merchant aisle");PreviewAssert(route!=null,"no merchant route");
    location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);
    PreviewAssert(EnterCapital()&&capitalFullActive&&capitalMobileFull,"city entry failed");
    PreviewWalkCapital(route.points);Follow();fade=0;
    PreviewAssert(capitalNearIndex==6&&capitalNearRoot!=null&&capitalMerchantMaterial!=null&&capitalMerchantTotal>100000&&capitalMerchantMatched==capitalMerchantTotal&&capitalMerchantOccluded>=100000&&capitalMerchantBakedMaterial!=null&&capitalMerchantBakeTexture!=null,"merchant near geometry, source material, baked AO or baked lightmap missing");
    Debug.Log("CAPITAL_MERCHANT_SOURCE_PALETTE_PASS "+capitalMerchantMatched+" exact RGB matches, "+capitalMerchantPalette.Count+" palette entries, baked AO="+capitalMerchantOccluded);
    var renderers=capitalNearRoot.GetComponentsInChildren<MeshRenderer>();
    PreviewAssert(renderers.Length>0&&Array.TrueForAll(renderers,r=>r.receiveShadows&&r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.On),"merchant shadow caster/receiver not configured");
    // The 16:9 source-comparison frame uses the actual highest quality
    // preset, with the same geometry/angle and no post-processed screenshot.
    if(cam.aspect<1.9f)SetTier(2);
    bool useBake=scenario=="merchant-baked";
    // Shadow proof intentionally inspects the real-time fallback (no double
    // lighting of the already-baked Cycles lighting). Third shot is the
    // default actual runtime static-lighting material.
    capitalMerchantBakedMaterial.SetFloat("_BakedMerchant",useBake?1:0);
    bool enabled=scenario!="merchant-shadow-off";ApplyCapitalLighting(true,!enabled);
    if(useBake)Debug.Log("CAPITAL_MERCHANT_BAKED_RENDER_PASS "+capitalMerchantBakeTexture.width+"px source atlas");
    PreviewAssert(enabled?(sun.shadows!=LightShadows.None&&QualitySettings.shadows!=ShadowQuality.Disable):(sun.shadows==LightShadows.None&&QualitySettings.shadows==ShadowQuality.Disable),"shadow quality switch mismatch");
    // Actual comparison camera from the original authored walkable arcade detail
    // (6,-15.2,3.0) -> (-1.2,-2.0,4.8), Blender axes mapped to Unity.
    var merchant=CapitalOrigin+new V(-59,8.02f,14);
    cam.transform.position=merchant+new V(6,3,-15.2f);cam.transform.LookAt(merchant+new V(-1.2f,4.8f,-2));
    cam.fieldOfView=2*Mathf.Atan((36f/52)/cam.aspect)*Mathf.Rad2Deg;
    Debug.Log("CAPITAL_MERCHANT_SHADOW_CONTROL "+enabled+" renderers="+renderers.Length+" distance="+QualitySettings.shadowDistance+" aa="+QualitySettings.antiAliasing+" tier="+tier);
   }else if(scenario=="town"){
    PreviewAssert(compassLandmark&&marketLandmarks==5&&guildLandmark,"town asset fallback detected");
    hero.SetPositionAndRotation(At(.35f,-36.3f),Quaternion.identity);
    time=3;TownTime();Follow();
   }else if(scenario=="guild"){
    PreviewAssert(guildLandmark,"guild art fallback detected");
    hero.SetPositionAndRotation(At(0,-23f),Quaternion.Euler(0,-60,0));
    orbit=-60;time=3;TownTime();Follow();
   }else if(scenario=="capital"||scenario=="capital-mine"||scenario=="capital-rune"||scenario=="capital-angel"||scenario=="capital-academy"){
    location=Place("dock");PreviewAssert(location!=null,"dock missing");
    V old=location.point;hero.SetPositionAndRotation(old,Quaternion.identity);
    float oldCash=state.cash;
    PreviewAssert(EnterCapital()&&capitalMeshes.Count==61&&capitalRoot.gameObject.activeSelf,"capital resource entry failed");
    PreviewAssert(capitalNearIndex==0&&capitalNearMeshes.Count==8&&!capitalFarObjects[9].activeSelf,"gate close LOD did not load");
    if(scenario=="capital"){
     // Use the actual travel controller, not a direct teleport.
     PreviewWalkCapital(new V(0,0,-90),new V(0,0,-67),new V(0,0,-62),new V(0,8,-42),new V(0,8,0),new V(57.5f,8,0));
     PreviewAssert(CapitalNear(CapitalPortalFront,2)&&state.cash==oldCash,"capital route collected unexpected goods");
     orbit=90;hero.rotation=Quaternion.Euler(0,90,0);Follow();
     PreviewAssert(capitalNearIndex==1&&capitalNearMeshes.Count==8&&capitalGlowMaterial!=null&&!capitalFarObjects[17].activeSelf,"portal near geometry or original FX failed");
    }else if(scenario=="capital-academy"){
     PreviewWalkCapital(new V(0,0,-90),new V(0,0,-67),new V(0,0,-62),new V(0,8,-42),new V(0,8,0),new V(0,8,40),new V(0,22,72),new V(0,22,77),new V(-59,22,73.3f),new V(-81,22,73.3f),new V(-84,22,73),new V(-84,23.055f,78),new V(-84,23.055f,96));
     PreviewAssert(capitalNearIndex==5&&capitalNearMeshes.Count==11&&!capitalFarObjects[50].activeSelf&&state.cash==oldCash,"academy packed entry failed");
     PreviewWalkCapital(new V(-84,23.055f,78),new V(-84,22,73));orbit=0;hero.rotation=Quaternion.identity;Follow();
    }else if(scenario=="capital-angel"){
     PreviewWalkCapital(new V(0,0,-90),new V(0,0,-67),new V(0,0,-62),new V(0,8,-42),new V(0,8,0),new V(0,8,40),new V(0,22,72),new V(0,22,80.5f),new V(0,24.055f,88),new V(0,24.055f,99.5f));
     PreviewAssert(capitalNearIndex==4&&capitalNearMeshes.Count==12&&!capitalFarObjects[38].activeSelf&&state.cash==oldCash,"sanctuary packed entry failed");
     PreviewWalkCapital(new V(0,24.055f,88),new V(0,22,80.5f));orbit=0;hero.rotation=Quaternion.identity;Follow();
    }else if(scenario=="capital-rune"){
     PreviewWalkCapital(new V(0,0,-90),new V(0,0,-67),new V(-13,0,-62),new V(-57,8,-42),new V(-63,8,-22),new V(-105,8,-16),new V(-105,9.425f,-11),new V(-105,9.425f,-2));
     PreviewAssert(capitalNearIndex==3&&capitalNearMeshes.Count==7&&capitalGlowMaterial!=null&&!capitalFarObjects[32].activeSelf&&state.cash==oldCash,"rune tower near details, original FX or entry path failed");
     PreviewWalkCapital(new V(-105,9.425f,-11),new V(-105,8,-16));orbit=0;hero.rotation=Quaternion.identity;Follow();
    }else{
     PreviewWalkCapital(new V(0,0,-118),new V(-80,0,-118),new V(-80,0,-116));
     Follow();PreviewAssert(capitalNearIndex==2&&capitalNearMeshes.Count==8&&!capitalFarObjects[24].activeSelf,"mine close LOD did not load");
     life.quarryReady=0;V localReturn=hero.position;
     PreviewAssert(CapitalEnterMine()&&InQuarry&&naturalMine&&!capitalRoot.gameObject.activeSelf,"capital did not enter original continuous mine");
     ExitQuarry("已撤离采石场");
     PreviewAssert(CapitalExploring&&capitalRoot.gameObject.activeSelf&&V.Distance(hero.position,localReturn)<.05f&&state.cash==oldCash,"mine did not return to capital");
     PreviewAssert(LeaveCapital()&&!capitalActive&&capitalRoot==null&&V.Distance(hero.position,old)<.05f,"capital did not return to original dock");
     PreviewAssert(EnterCapital(),"capital second entry failed");
     PreviewWalkCapital(new V(0,0,-118),new V(-80,0,-118),new V(-80,0,-116));orbit=0;Follow();
    }
   }else if(scenario=="dwarf"||scenario=="beast"||scenario=="beast-impact"){
    life.quarryReady=0;trial=0;EnterQuarry();
    PreviewAssert(naturalMine&&InQuarry,"natural mine fallback detected");
    int stage=scenario=="dwarf"?2:3;LoadQuarryRoom(stage);
    if(firstGate!=null)firstGate.gameObject.SetActive(false);
    if(stage==3&&secondGate!=null)secondGate.gameObject.SetActive(false);
    var boss=quarryEnemies[stage==2?2:0];
    PreviewAssert(boss.bossRig!=null&&boss.bossRig.beast==(stage==3),"old Boss fallback detected");
    var skin=boss.bossRig.surface;
    PreviewAssert(skin!=null&&skin.sharedMesh!=null&&skin.enabled&&skin.gameObject.activeInHierarchy&&skin.bones.Length==(stage==3?22:16),"Boss skin or bone bindings invalid");
    V target=NaturalEncounterPoint(boss.center+V.back*(stage==2?2.1f:2.8f));
    hero.SetPositionAndRotation(target,Quaternion.identity);
    Play(Act.Guard,0);Sample(0,1);
    if(scenario=="beast-impact"){
     hero.SetPositionAndRotation(NaturalEncounterPoint(boss.center+V.back*1.10f),Quaternion.identity);
     Play(Act.Combo,0);current.t=7.5f/30f;Sample(0,1);
     impacts=1;swingId++;Sweep();
     PreviewAssert(boss.hp==boss.maxHp,"armored contact should block HP damage");
     Follow();TickImpactVfx(.04f);
     PreviewAssert(impactRenderer!=null&&impactRenderer.enabled,"armored contact FX did not emit");
    }else{
     if(stage==2){DwarfBegin(boss,1,0);DwarfThreat(boss,.25f);}
     else{GuardianTick(boss,.9f);GuardianTick(boss,.34f);}
     Follow();
    }
   }else if(scenario=="tide-skill"||scenario=="tide-trained"){
    // Actual engine test: set up an isolated mine victim, then route a real
    // skill request through the existing hero action/animation graph. This is
    // a controlled acceptance scene, not a claim of an ordinary playthrough.
    bool trained=scenario=="tide-trained";
    if(trained)PreviewAssert(life.tideRank==1&&life.weaponRank==1&&Math.Abs(state.cash-45)<.001f,"training purchase did not persist in guest state");
    else{life.weaponRank=0;life.tideRank=0;}
    life.quarryReady=0;RefreshWeaponVisual();trial=0;EnterQuarry();
    PreviewAssert(naturalMine&&InQuarry&&quarryEnemies.Length>=2,"mine unavailable for skill");
    var target=quarryEnemies[0];target.stun=4;target.cool=4;
    V victim=target.obj.position;bool placed=false;
    foreach(var axis in new[]{V.back,V.left,V.right,V.forward}){
     V p=NaturalEncounterPoint(victim+axis*2.65f);
     V delta=Flat(victim-p);float distance=delta.magnitude;
     if(distance>1.2f&&distance<3.6f&&TideWallLimit(p,delta.normalized,distance)>=distance-.15f){
      hero.SetPositionAndRotation(p,Quaternion.LookRotation(delta));placed=true;break;
     }
    }
    PreviewAssert(placed,"could not find actual unobstructed skill approach");
    Play(Act.Idle,0);Sample(0,1);int initial=target.hp;RequestTideSkill();
    Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(act==Act.TideSkill&&Math.Abs(tideCooldown-TideSkillRules.RankCooldown(life.tideRank))<.05f&&target.hp==initial,"skill action or independent cooldown failed");
    for(int n=0;n<90&&target.hp==initial;n++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(target.hp==Math.Max(0,initial-TideSkillRules.Damage(life.weaponRank,target.exposed,false))&&tideSkill.Released,"actual skill damage/time failed");
    PreviewAssert(tideRenderer!=null&&tideRenderer.enabled,"actual blade wave was not rendered");
    Follow();TickImpactVfx(.04f);freeze=.9f; // Hold the real contact frame for screenshot.
   }else if(scenario=="gear"){
    state.cash=100;life.weaponRank=0;life.tideRank=0;RefreshWeaponVisual();
    location=Place("gear");PreviewAssert(location!=null,"equipment store missing");
    hero.position=At(location.x+1.8f,location.z);page=5;Follow();
   }else if(scenario=="gear-check"){
    PreviewAssert(life.weaponRank==1&&Math.Abs(state.cash-80)<.001f,"actual UI upgrade did not charge price or equip weapon");
    PreviewAssert(renderedWeaponRank==1,"weapon geometry not applied");
    // Leave the upgraded screen open for screenshot.
    location=Place("gear");page=5;
   }else if(scenario=="training-check"){
    PreviewAssert(life.tideRank==1&&life.weaponRank==1&&Math.Abs(state.cash-45)<.001f,"skill training was not purchased through UI");
    location=Place("gear");page=5;
   }else if(scenario=="duel-test"){
    QuarryQA();
   }else throw new InvalidOperationException("unknown scenario");
   Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);
  }catch(Exception e){Debug.LogError("SKYPORT_LOCAL_QA_FAIL "+scenario+" "+e.Message);}
 }
}
#endif
