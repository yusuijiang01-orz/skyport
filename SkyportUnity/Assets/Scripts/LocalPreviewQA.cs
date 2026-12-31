#if UNITY_EDITOR || (UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA)
using UnityEngine;
using System;
using System.Runtime.InteropServices;
using V=UnityEngine.Vector3;

// The script does not exist in normal WebGL or production builds. It works
// only on exact loopback, explicit QA query, offline guest and checking=true;
// no writes via Persist. Stages are selected for inspection, not claimed as
// a human playthrough. The separate combat test calls actual game logic.
public partial class Pass {
 #if UNITY_EDITOR
 static int SkyportLocalQAAllowed()=>Array.IndexOf(Environment.GetCommandLineArgs(),"-skyportFastPreview")>=0?1:0;
 #else
 [DllImport("__Internal")] static extern int SkyportLocalQAAllowed();
 #endif
 [Serializable] class FullWebPaths { public FullWebRoute[] routes; }
 [Serializable] class FullWebRoute { public string name; public V[] points; }
 // Read-only captures for the controlled city transaction. The action itself
 // must be produced by the real Commerce button, never by this QA entrypoint.
 float qaCapitalCash;
 int qaCapitalFood;
 bool qaCapitalPurchasePending;
 Transform qaTreeLegacyRoot;
 readonly System.Collections.Generic.List<Mesh> qaTreeLegacyMeshes=new();
 void ClearQATreeLegacy(){
  if(qaTreeLegacyRoot!=null){qaTreeLegacyRoot.gameObject.SetActive(false);Destroy(qaTreeLegacyRoot.gameObject);}
  foreach(var m in qaTreeLegacyMeshes)Destroy(m);qaTreeLegacyMeshes.Clear();qaTreeLegacyRoot=null;
 }
 void PreviewTreeCompare(bool legacy){
  if(InQuarry)ExitQuarry("Tree QA");
  if(!CapitalExploring){location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);PreviewAssert(EnterCapital()&&capitalFullActive,"tree comparison city entry");}
  PreviewAssert(capitalTreeInfo!=null&&capitalTreeInfo.treeCount==143&&capitalTreeRemoved==118748&&capitalTreeChunkCount>10&&capitalTreeRoot!=null,"source tree replacement missing");
  ClearQATreeLegacy();capitalTreeRoot.gameObject.SetActive(!legacy);if(capitalGardenRoot!=null)capitalGardenRoot.gameObject.SetActive(true);if(capitalLampBodyRoot!=null)capitalLampBodyRoot.gameObject.SetActive(true);
  if(legacy){
   // Re-render only the exact original authored tree faces, no synthetic
   // comparison or alternate camera. No production code can invoke this.
   qaTreeLegacyRoot=Form.Node("QA original tree surfaces",capitalRoot,V.zero);
   foreach(var mask in capitalTreeInfo.parts){
    var q=Array.Find(capitalFullManifest.parts,x=>x.file==mask.baseFile);var part=GrandCapitalFullData.LoadPart(q);
    int[] old=part.Indices;part.Indices=new int[mask.removed.Length*3];int k=0;
    foreach(int f in mask.removed){int i=f*3;part.Indices[k++]=old[i];part.Indices[k++]=old[i+1];part.Indices[k++]=old[i+2];}
    BuildCapitalPart(part,qaTreeLegacyRoot,capitalMaterial,qaTreeLegacyMeshes);
   }
  }
  time=0;TownTime();fade=0;
  PreviewAssert(capitalGrid.TryHeight(9,-105,out float floor),"tree near player floor unavailable");
  hero.SetPositionAndRotation(CapitalOrigin+new V(9,floor,-105),Quaternion.Euler(0,90,0));orbit=90;Follow();
  cam.transform.position=CapitalOrigin+new V(5,3.2f,-113);cam.transform.LookAt(CapitalOrigin+new V(15,3.2f,-105));
  cam.fieldOfView=48;
  Debug.Log("CAPITAL_TREE_FRAME "+(legacy?"original":"replacement")+" anchors="+capitalTreeInfo.treeCount+" chunks="+capitalTreeChunkCount);
 }
 void PreviewGardenCompare(bool legacy){
  PreviewTreeCompare(false);
  PreviewAssert(capitalGardenInfo!=null&&capitalGardenInfo.flowerCount==520&&capitalGardenRemoved==21320&&capitalGardenRoot!=null,"exact source flower replacement missing");
  capitalGardenRoot.gameObject.SetActive(!legacy);
  if(legacy){
   qaTreeLegacyRoot=Form.Node("QA original gemstone borders",capitalRoot,V.zero);
   foreach(var mask in capitalGardenInfo.parts){
    var q=Array.Find(capitalFullManifest.parts,x=>x.file==mask.baseFile);
    var part=GrandCapitalFullData.LoadPart(q);int[] old=part.Indices;part.Indices=new int[mask.removed.Length*3];int k=0;
    foreach(int f in mask.removed){int i=f*3;part.Indices[k++]=old[i];part.Indices[k++]=old[i+1];part.Indices[k++]=old[i+2];}
    BuildCapitalPart(part,qaTreeLegacyRoot,capitalMaterial,qaTreeLegacyMeshes);
   }
  }
  cam.transform.position=CapitalOrigin+new V(11.2f,1.85f,-108.6f);cam.transform.LookAt(CapitalOrigin+new V(15,.85f,-105));cam.fieldOfView=48;
  Debug.Log("CAPITAL_GARDEN_FRAME "+(legacy?"original":"replacement")+" anchors="+capitalGardenInfo.flowerCount+" removed="+capitalGardenRemoved);
 }
 void PreviewLampBodyCompare(bool legacy){
  PreviewTreeCompare(false);
  PreviewAssert(capitalLampBodyInfo!=null&&capitalLampBodyInfo.lampCount==16&&capitalLampBodyRemoved==3008&&capitalLampBodyRoot!=null&&capitalLampFile!=null,"exact source lamp body replacement missing");
  foreach(var lamp in capitalLampBodyInfo.lamps){
   PreviewAssert(Array.Exists(capitalLampFile.lamps,p=>p.kind=="avenue"&&p.x==lamp.x&&p.y==lamp.y&&p.z==lamp.z),"original lamp light center changed");
  }
  capitalLampBodyRoot.gameObject.SetActive(!legacy);
  if(legacy){
   qaTreeLegacyRoot=Form.Node("QA original avenue lamp geometry",capitalRoot,V.zero);
   foreach(var mask in capitalLampBodyInfo.parts){
    var q=Array.Find(capitalFullManifest.parts,x=>x.file==mask.baseFile);var part=GrandCapitalFullData.LoadPart(q);
    int[] old=part.Indices;part.Indices=new int[mask.removed.Length*3];int k=0;
    foreach(int f in mask.removed){int i=f*3;part.Indices[k++]=old[i];part.Indices[k++]=old[i+1];part.Indices[k++]=old[i+2];}
    BuildCapitalPart(part,qaTreeLegacyRoot,capitalMaterial,qaTreeLegacyMeshes);
   }
  }
  cam.transform.position=CapitalOrigin+new V(14.6f,2.6f,-117.7f);cam.transform.LookAt(CapitalOrigin+new V(9.6f,2.4f,-113));cam.fieldOfView=44;
  Debug.Log("CAPITAL_LAMP_BODY_FRAME "+(legacy?"original":"replacement")+" centers="+capitalLampBodyInfo.lampCount+" removed="+capitalLampBodyRemoved);
 }
 void PreviewPavingCompare(bool legacy){
  PreviewTreeCompare(false);PreviewAssert(capitalMaterial!=null,"paving material not loaded");
  capitalMaterial.SetFloat("_CivicPaving",legacy?0:1);cam.nearClipPlane=legacy?capitalOldNear:CapitalNearPlane;
  cam.transform.position=CapitalOrigin+new V(5.8f,2.12f,-111.4f);cam.transform.LookAt(CapitalOrigin+new V(9.4f,.48f,-101));cam.fieldOfView=51;
  Debug.Log("CAPITAL_PAVING_FRAME "+(legacy?"original":"refined")+" near="+cam.nearClipPlane);
 }
 void PreviewMasonryCompare(bool legacy,bool cathedral=false){
  PreviewTreeCompare(false);PreviewAssert(capitalMaterial!=null,"masonry material not loaded");
  capitalMaterial.SetFloat("_MasonryFinish",legacy?0:1);capitalMaterial.SetFloat("_CivicPaving",1);cam.nearClipPlane=CapitalNearPlane;
  if(cathedral){
   PreviewAssert(capitalGrid.TryHeight(85,75,out float y),"cathedral approach unavailable");
   hero.SetPositionAndRotation(CapitalOrigin+new V(85,y,75),Quaternion.identity);orbit=0;CapitalUpdateNear();
   cam.transform.position=CapitalOrigin+new V(79.2f,y+4.1f,64.8f);cam.transform.LookAt(CapitalOrigin+new V(85,y+17.5f,88));cam.fieldOfView=68;
  } else {
   CapitalUpdateNear();cam.transform.position=CapitalOrigin+new V(7.8f,2.7f,-111.3f);cam.transform.LookAt(CapitalOrigin+new V(18.0f,4.8f,-89.0f));cam.fieldOfView=51;
  }
  Debug.Log("CAPITAL_MASONRY_FRAME "+(legacy?"original":"refined"));
 }
 System.Collections.IEnumerator PreviewEdgeBenchmark(string scenario){
  // Freeze world simulation and keep tier, resolution, lights and camera equal.
  PreviewMasonryCompare(false,true);SetTier(1);time=0;TownTime();fade=0;
  int mode=scenario.EndsWith("-msaa2",StringComparison.Ordinal)?2:scenario.EndsWith("-msaa4",StringComparison.Ordinal)?4:0;
  SetEdgeSamples(mode);
  for(int k=0;k<24;k++)yield return null;
  var frames=new System.Collections.Generic.List<double>();double t=Time.realtimeSinceStartupAsDouble,start=t;
  while(frames.Count<120&&Time.realtimeSinceStartupAsDouble-start<7){yield return null;double now=Time.realtimeSinceStartupAsDouble;frames.Add((now-t)*1000);t=now;}
  frames.Sort();PreviewAssert(frames.Count>=20,"insufficient actual render frames");
  Debug.Log(FormattableString.Invariant($"CAPITAL_EDGE_BENCH {scenario} samples={frames.Count} median_ms={frames[frames.Count/2]:F3} p95_ms={frames[Math.Min(frames.Count-1,(int)(frames.Count*.95))]:F3} aa={QualitySettings.antiAliasing} size={Screen.width}x{Screen.height}"));
  Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);
 }
 void PreviewEdgePolicy(){
  PreviewMasonryCompare(false,true);SetTier(1);
  PreviewAssert(QualitySettings.antiAliasing==2&&cam.allowMSAA,"balanced capital MSAA missing");
  for(int i=0;i<4;i++)EdgeSample(30,true);
  PreviewAssert(QualitySettings.antiAliasing==2,"premature edge fallback");
  EdgeSample(60,true);for(int i=0;i<4;i++)EdgeSample(30,true);
  PreviewAssert(QualitySettings.antiAliasing==2,"healthy frame did not reset edge fallback");
  EdgeSample(30,false);for(int i=0;i<4;i++)EdgeSample(30,true);
  PreviewAssert(QualitySettings.antiAliasing==2,"unfocused sample counted");
  EdgeSample(30,true);PreviewAssert(QualitySettings.antiAliasing==0&&!cam.allowMSAA,"sustained slow edge fallback missing");
  for(int i=0;i<12;i++)EdgeSample(60,true);
  PreviewAssert(QualitySettings.antiAliasing==0,"edge fallback oscillates");
  PreviewAssert(LeaveCapital()&&QualitySettings.antiAliasing==0&&!cam.allowMSAA,"map transition rearmed dropped AA");
  SetTier(2);PreviewAssert(QualitySettings.antiAliasing==4&&cam.allowMSAA,"high AA regressed");
  SetTier(0);PreviewAssert(QualitySettings.antiAliasing==0&&!cam.allowMSAA,"low AA regressed");
  SetTier(1);PreviewAssert(QualitySettings.antiAliasing==2&&cam.allowMSAA,"explicit tier reset failed");
  PreviewMasonryCompare(false,true);
  PreviewAssert(LeaveCapital()&&QualitySettings.antiAliasing==2&&cam.allowMSAA,"harbor AA not restored");
  Debug.Log("CAPITAL_EDGE_POLICY_PASS balanced2 high4 low0 fallback5 focus reset no oscillation harbor2");
 }
 #if UNITY_EDITOR
 public void PreviewEdgeSamples(int samples){
  PreviewAssert(checking&&!shared&&SkyportLocalQAAllowed()!=0,"edge comparison outside QA");
  SetEdgeSamples(samples); // Hold shadows, simulation and lighting constant.
 }
 #endif
 void PreviewCheckpointRestore(){
  if(InQuarry)ExitQuarry("location QA");if(CapitalExploring)LeaveCapital();
  var original=state.checkpoint;float before=state.cash;
  PreviewAssert(SafeHarborCheckpoint(0,-42,false),"harbor QA spot unavailable");
  SetCheckpointPose(At(0,-42),90,25);CaptureTravelCheckpoint();
  state.checkpoint=JsonUtility.FromJson<TravelCheckpoint>(JsonUtility.ToJson(state.checkpoint));SetCheckpointPose(At(0,-53),0,0);
  PreviewAssert(RestoreTravelCheckpoint()&&V.Distance(hero.position,At(0,-42))<.02f&&Math.Abs(orbit-25)<.1f,"harbor checkpoint restore");
  var harbor=hero.position;
  PreviewAssert(EnterCapital(),"capital bookmark fixture entry unavailable");PreviewAssert(capitalGrid.TryHeight(9,-105,out float height),"capital bookmark fixture floor unavailable");
  SetCheckpointPose(CapitalOrigin+new V(9,height,-105),180,40);CaptureTravelCheckpoint();
  var city=JsonUtility.FromJson<TravelCheckpoint>(JsonUtility.ToJson(state.checkpoint));
  PreviewAssert(LeaveCapital()&&V.Distance(hero.position,harbor)<.02f,"capital original return");
  SetCheckpointPose(At(0,-53),0,0);state.checkpoint=city;
  PreviewAssert(RestoreTravelCheckpoint()&&CapitalExploring&&V.Distance(hero.position,CapitalOrigin+new V(9,height,-105))<.02f&&Math.Abs(orbit-40)<.1f,"capital checkpoint restore");
  PreviewAssert(LeaveCapital()&&V.Distance(hero.position,harbor)<.02f&&state.cash==before,"capital checkpoint harbor return/economy");
  state.checkpoint=new TravelCheckpoint{scene=TravelCheckpoint.Harbor,x=900,z=900};PreviewAssert(!RestoreTravelCheckpoint(),"invalid outside location restored");
  state.checkpoint=new TravelCheckpoint{scene=TravelCheckpoint.Harbor,x=float.NaN,z=0};PreviewAssert(!RestoreTravelCheckpoint(),"non-finite location restored");
  state.checkpoint=original;Follow();
  Debug.Log("CHECKPOINT_RESTORE_EDITOR_PASS harbor capital exact, invalid rejected, economy unchanged");
 }
 void PreviewFullCityMobile(){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/QAPaths");PreviewAssert(asset!=null,"full city QA paths missing");
  var data=JsonUtility.FromJson<FullWebPaths>(asset.text);
  location=Place("dock");PreviewAssert(location!=null,"dock missing");
  V old=location.point;hero.SetPositionAndRotation(old,Quaternion.identity);float cash=state.cash;float originalFov=cam.fieldOfView;
  // A true midnight in the legacy clock reproduces the user's iPhone report.
  time=this.data.daySeconds*.5f;TownTime();
  PreviewAssert(Shader.GetGlobalFloat("_HarbourDusk")>.99f,"old harbour dusk not preserved");
  PreviewAssert(EnterCapital()&&capitalFullActive&&capitalMobileFull&&capitalFullManifest.allLandmarks==8&&Math.Abs(cam.fieldOfView-CapitalWideFov)<.01f&&sun.shadows!=LightShadows.None,"complete mobile city did not load");
  PreviewAssert(capitalSkyActive&&!legacyCloudline.enabled&&cam.clearFlags==CameraClearFlags.Skybox&&capitalNight>.99f&&Shader.GetGlobalFloat("_HarbourDusk")>.99f&&RenderSettings.fogColor==Form.Hex(0x253856),"capital synchronized night and world sky missing");
  PreviewAssert(capitalLampFile!=null&&capitalLampActiveCount>0&&Shader.GetGlobalFloat("_CapitalLampNight")>.99f,"capital night lamps missing");
  TownTime();PreviewAssert(capitalNight>.99f&&Shader.GetGlobalFloat("_HarbourDusk")>.99f&&time==this.data.daySeconds*.5f,"capital synchronized night or actual clock changed");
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
    PreviewAssert(!capitalSkyActive&&!legacyCloudline.enabled&&mineBackdropActive&&cam.clearFlags==CameraClearFlags.SolidColor&&Shader.GetGlobalFloat("_HarbourDusk")>.99f,"mine did not isolate underground backdrop");
    PreviewAssert(Shader.GetGlobalFloat("_CapitalLampNight")==0&&capitalLampActiveCount==0,"capital lamp spill leaked into mine");
    ExitQuarry("独立预览测试");
    PreviewAssert(CapitalExploring&&V.Distance(hero.position,before)<.10f&&Math.Abs(cam.fieldOfView-CapitalWideFov)<.01f&&sun.shadows!=LightShadows.None,"mine return or skyline camera restore failed");
    PreviewAssert(capitalSkyActive&&!mineBackdropActive&&!legacyCloudline.enabled&&capitalNight>.99f&&Shader.GetGlobalFloat("_HarbourDusk")>.99f,"mine return did not restore synchronized capital night");
   }
   var back=(V[])route.points.Clone();Array.Reverse(back);PreviewWalkCapital(back);
  }
  PreviewAssert(state.cash==cash&&LeaveCapital()&&!capitalActive&&V.Distance(hero.position,old)<.10f&&Math.Abs(cam.fieldOfView-originalFov)<.01f&&sun.shadows==LightShadows.None,"old dock/coins/camera invariant failed");
  PreviewAssert(!capitalSkyActive&&harborSkyActive&&!legacyCloudline.enabled&&cam.clearFlags==CameraClearFlags.Skybox&&Shader.GetGlobalFloat("_HarbourDusk")>.99f&&RenderSettings.fogColor==Form.Hex(0x253856),"harbour night not restored on leaving capital");
  PreviewAssert(EnterCapital()&&capitalMobileFull,"full city second entry failed");
  PreviewAssert(capitalSkyActive&&capitalNight>.99f,"second city entry lost synchronized night");
  time=0;TownTime();PreviewAssert(capitalNight==0&&Shader.GetGlobalFloat("_HarbourDusk")==0,"noon is not daylight");
  PreviewAssert(Shader.GetGlobalFloat("_CapitalLampNight")==0&&capitalLampActiveCount==0&&!capitalLampGlow.enabled,"capital noon lights remain on");
  Debug.Log("CAPITAL_LAMP_TRANSITIONS_PASS actual night, mine clear, daylight off");
  Debug.Log("CAPITAL_SKY_TRANSITIONS_PASS harbour and city midnight, mine, return, city noon; clock intact");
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
 Mob qaGaleTouchTarget;
 Mob PrepareGaleQA(int rank,bool armor=false){
  life.weaponRank=rank;life.tideRank=0;RefreshWeaponVisual();
  life.quarryReady=0;trial=0;EnterQuarry();immune=hurt=freeze=0;
  PreviewAssert(naturalMine&&InQuarry,"wind-step original mine missing");
  if(armor){LoadQuarryRoom(3);if(firstGate!=null)firstGate.gameObject.SetActive(false);if(secondGate!=null)secondGate.gameObject.SetActive(false);}
  var target=quarryEnemies[0];
  if(armor)PrepareBeastArmorQA(target);
  foreach(var m in quarryEnemies){m.cool=99;m.stun=4;}
  V victim=target.obj.position;bool placed=false;
  foreach(var axis in new[]{V.back,V.left,V.right,V.forward}){
   V p=NaturalEncounterPoint(victim+axis*2.55f);V d=Flat(victim-p);
   if(d.magnitude>1.6f&&d.magnitude<3.35f&&TideWallLimit(p,d.normalized,d.magnitude)>=d.magnitude-.15f){
    hero.SetPositionAndRotation(p,Quaternion.LookRotation(d));placed=true;break;
   }
  }
  PreviewAssert(placed,"wind-step clear approach missing");
  Play(Act.Guard,0);Sample(0,1);Follow();fade=0;
  return target;
 }
 void GaleQAContact(Mob target,bool armor){
  int initial=target.hp;var before=hero.position;
  PreviewAssert(galeSkill.Requested,"actual wind-step input not queued");
  Tick(1/60f,Vector2.zero,false,true);
  PreviewAssert(act==Act.GaleSkill&&galeCooldown>6.9f&&target.hp==initial,"active skill failed to start/no independent cooldown");
  for(int i=0;i<60&&target.lastGale!=galeCast;i++)Tick(1/60f,Vector2.zero,false,true);
  PreviewAssert(target.lastGale==galeCast&&galeSkill.Committed&&galeDistance>.20f&&galeDistance<=GaleSkillRules.MaxTravel+.001f,"actual swept wind-step did not resolve or travel");
  PreviewAssert(V.Distance(Flat(hero.position),Flat(before))<=GaleSkillRules.MaxTravel+.02f,"physical displacement exceeded cap");
  PreviewAssert(V.Dot(hero.forward,blade.forward)>.85f,"blade forward axis must align with actual thrust contact");
  Debug.Log("GALE_INDEPENDENT_POSE strike sword="+hero.InverseTransformDirection(blade.forward)+" leftFoot="+hero.InverseTransformPoint(galeFootL.position)+" rightFoot="+hero.InverseTransformPoint(galeFootR.position)+" distance="+galeDistance+" t="+current.t);
  if(armor){PreviewAssert(target.hp==initial&&target.lastDamage==0&&step==0&&Flat(target.obj.position-hero.position).magnitude>=1.70f,"wind-step bypassed armored Boss or entered its model");Debug.Log("GALE_ARMOR_PASS");}
  else{PreviewAssert(galeSpectacle!=null&&galeSpectacle.renderer.enabled&&galeSpectacle.VertexCount>100,"visible layered kinetic wind ribbon missing");PreviewAssert(target.hp==initial-3&&target.lastDamage==3&&galeRenderer!=null&&galeRenderer.enabled,"wind-step first weapon hit did not damage or render");Debug.Log("GALE_HIT_PASS damage=3 travel="+galeDistance);}
  Follow();TickImpactVfx(.04f);freeze=.9f;
  PreviewAssert(armor?(skillImpactSpectacle==null||!skillImpactSpectacle.renderer.enabled):(skillImpactSpectacle!=null&&skillImpactSpectacle.renderer.enabled),"actual gale hit-only elemental impact");
 }
 [UnityEngine.Scripting.Preserve]
#if UNITY_EDITOR
 void PreviewHarborPeople(string scene){
  PreviewAssert(grocerKeeper!=null&&grocerLOD!=null&&people.FindAll(p=>p.imported!=null).Count==5,"harbor resident fallback");
  var stall=grocerLOD.transform;
  var courier=people[3];
  var keeper=grocerKeeper;
  var shop=Place("shop");
  var originalPoint=shop.point;
  float wallet=state.cash;
  hero.position=At(-5,-36.3f);
  time=3;TownTime();
  void Advance(int frames){
   for(int i=0;i<frames;i++){time+=1/60f;TickHarborResidents(1/60f);}
  }
  void CameraAt(V location,V focus){
   cam.transform.position=stall.TransformPoint(location);
   cam.transform.LookAt(stall.TransformPoint(focus));
   cam.fieldOfView=40;
  }
  if(scene=="harbor-bread"){
   time=26;TickHarborResidents(0);Advance(103);
   var rider=people[1].body.position;
   hero.position=At(-2.1f,-46.2f);
   cam.transform.position=rider+new V(.76f,1.48f,-3.54f);
   cam.transform.LookAt(rider+V.up*.89f);
   cam.fieldOfView=40;return;
  }
  if(scene=="harbor-talk"){
   keeper.imported.Speak();Advance(41);
   CameraAt(new V(-1.15f,2.72f,-3.88f),new V(0,1.32f,0));
   return;
  }
  time=20;TickHarborResidents(0);Advance(101);
  hero.position=At(-1,-33);
  CameraAt(new V(3.21f,1.48f,-7.56f),new V(.6f,.92f,-5.58f));
  if(scene=="harbor-walk")return;
  foreach(var p in people)if(p.imported!=null){
   PreviewAssert(p.body.gameObject.activeSelf&&p.imported.VerifyAppearance()&&p.imported.VerifyWalkMotion(),"native harbor actor");
   int drawn=0;
   foreach(var r in p.casters)if(r.enabled)drawn+=r.sharedMesh.subMeshCount;
   Debug.Log("HARBOR_PARTS "+p.body.name+" draws="+drawn+" count="+p.casters.Length);
   PreviewAssert(drawn>=5&&drawn<=7,"invalid shadow silhouette");
  }
  Transform Bone(Local p,string name)=>Array.Find(p.casters[0].bones,b=>b!=null&&b.name==name)
   ??Array.Find(p.body.GetComponentsInChildren<Transform>(true),b=>b.name==name);
  var planter=courier.imported.transform.position;
  PreviewAssert(Mathf.Abs(planter.x+3.94f)<.73f&&planter.z>-36.05f,"visual courier intersects planter");
  time=24.12f;TickHarborResidents(0);Advance(28); // straight approach after the lamp
  var foot=Bone(courier,"foot_l");
  var other=Bone(courier,"foot_r");
  var before=foot.position;
  var from=courier.body.position;
  float slip=0,peak=0,drift=0;int samples=0;
  for(int frame=0;frame<78;frame++){
   var low=foot.position.y<other.position.y?foot:other;
   var last=low.position;Advance(1);
   if(last.y<quay+.14f&&Mathf.Abs(last.y-low.position.y)<.0015f){
    float speed=Flat(last-low.position).magnitude*60;
    drift+=(low.position.x-last.x)*60;samples++;slip+=speed;peak=Mathf.Max(peak,speed);
   }
  }
  Debug.Log("HARBOR_CONTACT samples="+samples+" meanSpeed="+slip/Mathf.Max(1,samples)+" peak="+peak+" signed="+drift/Mathf.Max(1,samples));
  Debug.Log("HARBOR_STEP foot="+(foot.position-before)+" root="+(courier.body.position-from));
  PreviewAssert(samples>=12&&slip/samples<.28f&&Mathf.Abs(drift/samples)<.1f,"courier stance drift");
  PreviewAssert(V.Distance(from,courier.body.position)>1.2f&&
   V.Distance(foot.position-before,courier.body.position-from)<.08f,"delivery gait did not match route");
  time=21;TickHarborResidents(0);Advance(28);
  courier.imported.Speak();var stop=courier.body.position;Advance(72);
  PreviewAssert(V.Distance(stop,courier.body.position)<.001f,"delivery moved during conversation");
  Advance(130);
  PreviewAssert(V.Distance(stop,courier.body.position)>.3f,"delivery did not resume");
  time=3;courier.pause=0;TickHarborResidents(0);Advance(30);
  var hand=Bone(keeper,"hand_l");var handStart=hand.position;
  float handDelta=0,clearance=100,ground=100,head=-100;
  var temp=new Mesh();
  try{
   for(int j=0;j<20;j++){
    if(j==5)keeper.imported.Speak();
    Advance(7);
    if(j>=5)handDelta=Mathf.Max(handDelta,V.Distance(handStart,hand.position));
    foreach(var p in new[]{keeper,courier})foreach(var part in p.imported.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
     if(!part.enabled||!part.gameObject.activeInHierarchy)continue;
     part.BakeMesh(temp);
     foreach(var v in temp.vertices){
      var q=stall.InverseTransformPoint(part.transform.TransformPoint(v));
      clearance=Mathf.Min(clearance,-.847f-q.z);
      ground=Mathf.Min(ground,q.y);
      head=Mathf.Max(head,q.y);
     }
    }
   }
  }finally{Destroy(temp);}
  Debug.Log("HARBOR_BOUNDS clearance="+clearance+" low="+ground+" high="+head+" talk="+handDelta);
  PreviewAssert(clearance>0&&ground>-.035f&&ground<.11f&&head>1.3f&&head<2.3f&&handDelta>.03f,"harbor pose bounds");
  time=data.daySeconds*.51f;TickHarborResidents(0);
  PreviewAssert(!keeper.body.gameObject.activeSelf&&!courier.body.gameObject.activeSelf,"harbor home schedule");
  time=3;hero.position=At(32,-5);TickHarborResidents(0);
  PreviewAssert(!keeper.body.gameObject.activeSelf,"harbor far cull");
  hero.position=originalPoint;TickHarborResidents(0);
  PreviewAssert(keeper.body.gameObject.activeSelf&&shop.point==originalPoint&&wallet==state.cash,"harbor wake or service");
  hero.position=At(.35f,-36.3f);
  CameraAt(new V(1.45f,1.6f,-5.05f),new V(0,1.05f,0));
 }
#endif
 void PreviewTerraceWalk(){
  if(InQuarry)ExitQuarry("");
  if(CapitalExploring)LeaveCapital();
  velocity=V.zero;lift=0;page=0;time=0;cameraPitch=0;cam.fieldOfView=48;
  V start=At(12,TurnZ);
  hero.SetPositionAndRotation(start,Quaternion.Euler(0,90,0));
  // Use the same sub-stepped wall sliding, floor sampling and city trigger as normal movement.
  void Walk(V step,int count){
   for(int i=0;i<count;i++){
    V before=hero.position;
    TravelBy(step);V at=hero.position;
    PreviewAssert(Free(at.x,at.z)&&Mathf.Abs(at.y-before.y)<.06f&&!CapitalExploring,"unsafe step at "+at);
   }
   UpdateCityView();
  }
  void Require(V p){
   PreviewAssert(V.Distance(hero.position,p)<.025f,"terrace walk expected "+p+" actual "+hero.position);
  }
  Walk(V.right*.125f,272);Require(At(TurnX,TurnZ));
  Walk(V.back*.125f,144);Require(At(TurnX,-49));
  Walk(V.right*.125f,24);Require(At(TurnX+1.75f,-49));
  Walk(V.left*.125f,28);Require(At(TurnX-1.75f,-49));
  Walk(V.right*.125f,14);Walk(V.back*.125f,200);Require(At(TurnX,BalconyZ));
  PreviewAssert(Mathf.Abs(hero.position.y-CapitalOrigin.y-Rise)<.002f&&Safe&&OnCauseway,"incorrect summit or safety state");
  var previous=state.checkpoint;CaptureTravelCheckpoint();
  PreviewAssert(state.checkpoint!=previous&&state.checkpoint.scene==TravelCheckpoint.Harbor,"missing terrace checkpoint");
  Walk(V.back*.125f,80);Require(At(TurnX,BalconyZ-6.25f));
  PreviewAssert(RestoreTravelCheckpoint(),"unrestorable terrace checkpoint");
  Require(At(TurnX,BalconyZ));state.checkpoint=previous;
  Walk(V.forward*.125f,344);Require(At(TurnX,TurnZ));
  Walk(V.left*.125f,272);Require(start);
  orbit=90;fade=0;TownTime();Follow();Debug.Log("WIND_TERRACE_WALK_PASS return="+hero.position+" rise="+Rise);
 }
 // Use the player's actual camera, walkable coordinates and bridge streaming path.
 void PreviewArchipelago(string scenario){
  if(InQuarry)ExitQuarry("");
  if(CapitalExploring)LeaveCapital();
  V point=At(0,-45);orbit=0;cameraPitch=0;
  switch(scenario){
   case "isles-walk":PreviewTerraceWalk();return;
   case "isles-ramp":point=At(TurnX,-50);orbit=180;cameraPitch=-12;break;
   case "isles-terrace":case "isles-terrace-night":point=At(TurnX,BalconyZ);orbit=180;break;
   case "isles-return":point=At(TurnX,BalconyZ);orbit=0;break;
   case "isles-street":case "isles-street-night":break;
   case "isles-dock":case "isles-dock-night":point=At(12,-31);orbit=90;break;
   case "isles-bridge":point=At(46,-26);break;
   case "isles-east":point=At(46,-26);orbit=64;cameraPitch=-9;break;
   case "isles-south":point=At(46,-31);orbit=180;break;
   case "isles-plaza":point=At(2.7f,-34.8f);orbit=56;break;
   case "isles-meadow":point=At(.35f,8);break;
   default:throw new ArgumentException(scenario);
  }
  PreviewAssert(Free(point.x,point.z),"island view must be walkable");
  time=scenario.EndsWith("-night",StringComparison.Ordinal)?data.daySeconds*.5f:0;
  hero.SetPositionAndRotation(point,View);cam.fieldOfView=48;page=0;fade=0;terrainLift=0;
  UpdateCityView();TownTime();Follow();
 }
#if UNITY_EDITOR
 void CheckSpearView(bool automatic,bool charge){
  if(InQuarry)ExitQuarry("Spear live camera");
  page=0;inspect=false;time=orbit=freeze=safeJump=rollRecovery=0;hp=100;Halt();
  Katana.equipped=SpearId;Katana.bareSpear=true;
  ResetSpear();ResetImpactVfx();Play(Act.Idle,0);
  Mob target=PrepareGaleQA(1);
  autoFight=automatic;
  hero.position=NaturalEncounterPoint(target.obj.position-hero.forward*1.46f);
  V start=hero.position;
  float minX=1,maxX=0,maxTravel=0;bool crossed=false;
  int hits=0,prior=target.hp;
  const float dt=1f/60;
  string recording=System.Environment.GetEnvironmentVariable("SPEAR_CAPTURE");
  for(int i=0;i<(charge?207:156);i++){
   int tap=i<22?i:i<51?i-22:i-51;
   if(!automatic&&(charge?i==0:tap==0))Strike();
   time+=dt;Meter(dt);Tick(dt,Vector2.zero,!automatic&&(charge?i<68:tap<5),true);
   Follow();PaintIaiLight();TickImpactVfx(dt);
   crossed|=spearPass.active&&spearPass.progress>=1;
   V screen=cam.WorldToViewportPoint(hero.position+V.up*.85f);
   minX=Mathf.Min(minX,screen.x);maxX=Mathf.Max(maxX,screen.x);
   maxTravel=Mathf.Max(maxTravel,Flat(hero.position-start).magnitude);
   if(target.hp<prior){hits++;prior=target.hp;}
   if(automatic&&hits>=3)autoFight=false;
   if(!automatic&&i%2==0&&!string.IsNullOrEmpty(recording))
    CaptureBareCut(0,(i/2).ToString("D3"),V.zero,recording+(charge?"rush":"tap"),true);
  }
  autoFight=false;
  Debug.Log($"SPEAR_VIEW auto={automatic} charge={charge} hits={hits} hp={prior} screen={maxX-minX:F3} distance={maxTravel:F2}");
  PreviewAssert(hits==(charge?5:3)&&crossed&&maxX-minX>.14f&&minX>.035f&&maxX<.965f,"Spear follow view or pass failed");
 }
 void PreviewSpear(){
  CheckSpearView(false,false);CheckSpearView(true,false);CheckSpearView(false,true);
  foreach(int hz in new[]{15,30,60,120}){
   CheckSpear(hz,false,true);CheckSpear(hz,true,true);
  }
  CheckSpear(60,false,false);CheckSpear(60,true,false);
  CheckSpear(60,false,false,true);CheckSpear(60,true,false,true);
  CheckSpear(60,true,true,cancel:true);
  CheckSpear(60,false,true,armor:true);
  EquipWeapon("");
 }
 void CheckSpear(int hz,bool burst,bool bare,bool miss=false,bool cancel=false,bool armor=false){
  if(InQuarry)ExitQuarry("Lance test");
  page=0;autoFight=inspect=false;time=orbit=freeze=0;hp=100;Halt();
  Katana.equipped=SpearId;Katana.bareSpear=bare;
  ResetSpear();ResetImpactVfx();Play(Act.Idle,0);
  Mob target=PrepareGaleQA(1,armor);
  var saved=quarryEnemies;
  quarryEnemies=miss?System.Array.Empty<Mob>():new[]{target};
  V focus=target.obj.position+V.up*.87f;
  hero.position=NaturalEncounterPoint(target.obj.position-hero.forward*1.46f);
  int seen=0,queued=0,prior=target.hp,initial=target.hp;
  float dt=1f/hz;V start=hero.position;
  bool fx=false,shot=false,blocked=false,dodged=false;
  Strike();
  for(int i=0;i<hz*4;i++){
   if(!burst&&act==Act.Spear&&queued<2&&queued==spearMove&&SpearTime>=SpearEnd-.13f){Strike();queued++;}
   if(cancel&&!dodged&&time>.42f){cool=0;rollRequest=.15f;dodged=true;}
   time+=dt;Meter(dt);Tick(dt,Vector2.zero,burst&&time<1.15f,true);Follow();PaintIaiLight();TickImpactVfx(dt);
   if(cancel&&dodged){PreviewAssert(act==Act.Roll&&!spearHolding&&target.hp==initial,"Spear dodge");break;}
   if(armor&&spearHits.Contains(target)){blocked=true;break;}
   fx|=iaiLightActive||impactRenderer.enabled;
   if(miss)PreviewAssert(freeze==0&&spearShockAge>=1,"False spear hit");
   if(act!=Act.Spear||spearHolding)continue;
   if(!cancel&&!armor&&!shot&&bare&&hz==60&&SpearTime>.027f&&seen==0){CaptureBareCut(0,"start",focus,burst?"rush":"lance");shot=true;}
   if(target.hp==prior)continue;
   float net=Flat(hero.position-start).magnitude;
   Debug.Log($"SPEAR_HIT {hz} burst={burst} bare={bare} move={spearMove} beat={spearHitIndex} net={net:F2} dmg={prior-target.hp} hp={target.hp}");
   PreviewAssert((burst?spearHitIndex:spearMove)==seen&&net>.15f&&target.iaiRecoilTime>0,"Missing step or thrust");
   if(hz==60&&bare)CaptureBareCut(seen,"hit",focus,burst?"rush":"lance");
   prior=target.hp;start=hero.position;seen++;
  }
  quarryEnemies=saved;
  Debug.Log($"SPEAR_END {hz} burst={burst} miss={miss} hits={seen} hp={prior} fx={fx}");
  if(cancel){PreviewAssert(dodged,"Missing cancel");return;}
  if(armor){PreviewAssert(blocked&&target.hp==initial&&target.spearOpening<=0,"Spear armor");ResetSpear();return;}
  PreviewAssert(seen==(miss?0:burst?5:3)&&prior==(miss?16:burst?4:8)&&fx!=bare&&act!=Act.Spear,"Spear chain");
 }
#endif
 public void LocalPreviewQA(string scenario){
  if(!checking||shared||SkyportLocalQAAllowed()==0){Debug.LogWarning("SKYPORT_LOCAL_QA denied");return;}
  try{
#if UNITY_EDITOR
   if(scenario=="iai-opening"){PreviewIaiOpening();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario=="spear-combat"){PreviewSpear();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario=="katana-combat"){PreviewIai();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
#endif
   if(scenario.StartsWith("world-",StringComparison.Ordinal)){PreviewVoyage(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("isles-",StringComparison.Ordinal)){PreviewArchipelago(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("camera-gesture-",StringComparison.Ordinal)){PreviewCameraGesture(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("prologue-flow-",StringComparison.Ordinal)){PreviewPrologueFlow(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("prologue-",StringComparison.Ordinal)){PreviewPrologue(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario=="mine-commission-walk-smith"||scenario=="mine-commission-walk-gear"){
    // checking mode intentionally freezes Update. Real GUI must first have
    // selected the authored destination; then tick the original collision-checked
    // walking path, never teleport or grant resources in this test.
    string id=scenario.EndsWith("smith",StringComparison.Ordinal)?"smith":"gear";var venue=Place(id);
    PreviewAssert(walking==venue&&pin==venue,"actual commission/gear GUI did not start original route "+id);
    for(int i=0;i<2400&&walking!=null;i++){var d=AutoDelta(.13f);if(walking!=null)AutoStep(d);}
    PreviewAssert(walking==null&&Destination(hero.position,venue),"commission route not reachable "+id);
    Follow();fade=0;Debug.Log("MINE_COMMERCIAL_ROUTE_PASS "+id);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="tide-range-base"||scenario=="tide-range-earned"||scenario=="tide-echo-preview"){
    bool earned=scenario=="tide-range-earned",trained=scenario!="tide-range-base";
    if(earned)PreviewAssert(life.tideRank==1&&life.weaponRank==1&&life.quarryOrders==1&&life.ore==4&&Mathf.Abs(state.cash-4)<.001f,"must use the same actually earned skill rank");
    else{life.tideRank=trained?1:0;life.weaponRank=1;}
    if(InQuarry)ExitQuarry("Close previous isolated encounter");
    // QA only: immediately open a controlled real mine encounter without
    // waiting the normal 30-second repeat cooldown. No economy change.
    life.quarryReady=0;trial=0;time=0;hp=100;freeze=0;lift=0;velocity=V.zero;RefreshWeaponVisual();EnterQuarry();
    PreviewAssert(naturalMine&&InQuarry&&quarryEnemies.Length==2,"trained range real mine missing");
    foreach(var m in quarryEnemies){m.stun=8;m.cool=99;m.shove=V.zero;m.air=0;m.vy=0;}
    Enemies(.001f);Mob far=null;V start=V.zero,dir=V.zero;
    float advance=TideSkillRules.TravelAt(TideSkillRules.Contact);
    foreach(var victim in quarryEnemies){
     for(int i=0;i<48&&far==null;i++){
      float a=i*Mathf.PI/24;var v=new V(Mathf.Cos(a),0,Mathf.Sin(a));
      var p=NaturalEncounterPoint(victim.obj.position+v*(TideSkillRules.RankRange(0)+.49f+advance));var delta=Flat(victim.obj.position-p);float d=delta.magnitude;
      if(d<TideSkillRules.RankRange(0)+.43f+advance||d>TideSkillRules.RankRange(1)-.025f+advance)continue;
      var direction=delta.normalized;var origin=p+direction*advance;float d2=Flat(victim.obj.position-origin).magnitude;
      if(d2>TideSkillRules.RankRange(0)+.40f&&d2<TideSkillRules.RankRange(1)-.025f&&TideWallLimit(p,direction,d)>=d-.05f&&TideWallLimit(origin,direction,TideSkillRules.RankRange(1))>=d2){far=victim;start=p;dir=direction;}
     }
     if(far!=null)break;
    }
    PreviewAssert(far!=null,"could not find original cave open lane at trained-only reach, advance="+advance);
    hero.SetPositionAndRotation(start,Quaternion.LookRotation(dir));Play(Act.Idle,0);Sample(0,1);int initial=far.hp;RequestTideSkill();
    Tick(1/60f,new Vector2(dir.x,dir.z),false,true);PreviewAssert(act==Act.TideSkill&&tideSkill.CastRank==(trained?1:0)&&Mathf.Abs(tideCooldown-(trained?4.7f:5.5f))<.05f,"actual selected rank cooldown mismatch");
    for(int n=0;n<85&&!tideSkill.Released;n++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(tideSkill.Released,"actual range test wave did not release");
    float along=V.Dot(Flat(far.obj.position-tideOrigin),tideDirection);
    PreviewAssert(along>TideSkillRules.RankRange(0)+.30f&&along<TideSkillRules.RankRange(1),"actual live measured target not beyond baseline range: "+along);
    for(int n=0;n<70&&tideSkill.WaveActive&&far.hp==initial;n++)Tick(1/60f,Vector2.zero,false,true);
    int echoIndex=(TideSegments/2)*TideBands+TidePrimary+1;
    PreviewAssert(tideRenderer.enabled&&tideMesh.vertexCount==(TideSegments+1)*TideBands,"rank visual strips must render on pooled mesh");
    if(trained){PreviewAssert(initial==FieldMobHealth&&far.hp==initial-3&&far.lastDamage==3&&far.lastSkill==tideCast&&tideColors[echoIndex].a>0,"trained-only hit and echo crest missing");Debug.Log("TIDE_EARNED_RANGE_PASS "+scenario+" distance="+along+" damage=3 cooldown=4.7");}
    else{PreviewAssert(far.hp==initial&&tideColors[echoIndex].a==0,"baseline must miss at extended range, no echo");Debug.Log("TIDE_BASE_RANGE_MISS_PASS distance="+along);}
    Follow();TickImpactVfx(.04f);freeze=.9f;Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="tide-earned-exit"){
    PreviewAssert(InQuarry&&life.tideRank==1&&life.ore==4&&Mathf.Abs(state.cash-4)<.001f,"controlled cast changed earned economy");
    ExitQuarry("Controlled range fixture complete");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="mine-commission-growth-verified"){
    // Pure assertion after actual WebGL guide, navigation, commerce taps and training.
    PreviewAssert(!InQuarry&&life.quarryClears==1&&life.quarryOrders==1&&life.ore==4&&life.weaponRank==1&&life.tideRank==1&&Mathf.Abs(state.cash-4)<.001f,"commission/training cannot invent or duplicate rewards");
    PreviewAssert(Mathf.Abs(TideSkillRules.RankCooldown(life.tideRank)-4.7f)<.001f&&Mathf.Abs(TideSkillRules.RankRange(life.tideRank)-7.0f)<.001f,"original trained combat profile incorrect");
    Debug.Log("MINE_COMMERCIAL_LOOP_PASS ore=4 cash=4 skill=1 cooldown=4.7 range=7.0");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="mine-prop-break"){
    // Separate controlled encounter; does not purport to be the continuous run.
    PreviewAssert(!InQuarry&&!qaMineRunActive,"finish continuous mine before support-break fixture");
    life.quarryReady=0;trial=0;hp=100;EnterQuarry();LoadQuarryRoom(3);
    PreviewAssert(naturalMine&&nodes[0].name=="Native mine support","support break fixture failed to load");
    var boss=quarryEnemies[0];V d=Flat(nodes[0].position-boss.center).normalized;
    PrepareBeastArmorQA(boss);hero.position=nodes[0].position+d*.70f;
    for(int i=0;i<60&&guardianMove==QuarryDuelRules.Move.Wait;i++)GuardianTick(boss,.05f);
    PreviewAssert(guardianPillar==0&&guardianMove==QuarryDuelRules.Move.ChargeWarning,"actual pillar charge target");
    hero.position=QuarryCenter+V.right*4+V.back*4;GuardianTick(boss,1.2f);
    for(int tick=0;tick<45&&step==0;tick++)GuardianTick(boss,.05f);
    PreviewAssert(step==1&&boss.exposed&&!nodes[0].gameObject.activeSelf,"actual pillar break failed");
    PreviewAssert(naturalMineMaterials[0].GetVector("_MineLampA").w==0&&naturalMineMaterials[0].GetVector("_MineLampB").w==1,"broken light must extinguish only itself");
    Follow();fade=0;Debug.Log("MINE_SUPPORT_LAMP_BREAK_PASS controlled actual charge");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="mine-prop-supply"||scenario=="mine-prop-support"){
    bool support=scenario=="mine-prop-support";PreviewAssert(InQuarry&&naturalMine&&quarryStage==(support?3:2),"mine prop closeup stage");
    var prop=support?nodes[0]:mineCache;PreviewAssert(prop!=null&&prop.gameObject.activeSelf&&prop.name.StartsWith("Native mine"),"mine prop closeup fallback");
    V p=prop.position;cam.transform.position=p+(support?new V(1.48f,1.50f,-3.7f):new V(.83f,.88f,-1.35f));cam.transform.LookAt(p+V.up*(support?1.35f:.37f));
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario.StartsWith("beast-motion-",StringComparison.Ordinal)){PreviewBeastMotion(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("dwarf-motion-",StringComparison.Ordinal)){PreviewDwarfMotion(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("mine-feet-",StringComparison.Ordinal)){PreviewMineFeet(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("mine-run-",StringComparison.Ordinal)){
    ContinuousMineRunQA(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="spitter-dodge-confirm"){
    var m=quarryEnemies[1];PreviewAssert(m.spitter&&m.spitFlying&&rollRequest>0,"real roll GUI did not queue during shard flight");
    for(int i=0;i<24&&m.spitFlying;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(hp==100&&!m.spitFlying&&!m.spitOrb.gameObject.activeSelf,"real shard dodge damaged player");
    PreviewAssert(m.exposed&&counterTarget==m&&counterTime>0,"perfect dodge did not expose ranged enemy");
    Follow();Debug.Log("SPITTER_DODGE_GUI_PASS hp="+hp);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario.StartsWith("spitter-",StringComparison.Ordinal)){
    if(InQuarry)ExitQuarry("Close previous isolated encounter");life.quarryReady=0;trial=0;time=0;hp=100;freeze=0;hurt=0;immune=0;lift=0;velocity=V.zero;EnterQuarry();veinBroken=true;LoadQuarryRoom(2);
    PreviewAssert(naturalMine&&quarryEnemies.Length==3&&quarryEnemies[1].spitter&&quarryEnemies[1].crawlerRig!=null&&quarryEnemies[2].bossRig!=null,"stage-two ranged native rig missing");
    var m=quarryEnemies[1];foreach(var other in quarryEnemies){other.cool=99;other.recovery=3;}
    if(scenario=="spitter-wall"){
     float gate=NaturalMineNav.GateTwo;m.obj.position=m.center=MineOrigin+new V(0,MineFloor(0,gate-.8f),gate-.8f);
     hero.position=MineOrigin+new V(0,MineFloor(0,gate+.8f),gate+.8f);m.cool=0;m.recovery=0;
     SpitterThreat(m,.001f);PreviewAssert(m.windup==0&&!m.spitFlying&&hp==100,"spitter targeted through shut gate");
     // The same real gate also clips an already committed shot from its near side.
     m.obj.position=m.center=MineOrigin+new V(0,MineFloor(0,gate-2.8f),gate-2.8f);
     hero.position=MineOrigin+new V(0,MineFloor(0,gate-.6f),gate-.6f);
     SpitterThreat(m,.001f);PreviewAssert(m.windup>0&&m.spitLimit<2.86f&&m.spitLimit>1.8f,"committed shot limit does not match gate "+m.spitLimit);
     hero.position=MineOrigin+new V(0,MineFloor(0,gate+.8f),gate+.8f);
     SpitterThreat(m,1.1f);for(int i=0;i<40&&m.spitFlying;i++)SpitterThreat(m,.025f);
     PreviewAssert(hp==100&&!m.spitFlying&&m.spitTravel<=m.spitLimit+.001f,"actual projectile crossed closed gate");
     Debug.Log("SPITTER_WALL_PASS travel="+m.spitTravel+" limit="+m.spitLimit);Follow();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
    }
    V start=m.obj.position,spot=V.zero,side=V.zero;bool found=false;
    for(int i=0;i<48&&!found;i++){
     V d=Quaternion.Euler(0,i*7.5f,0)*V.forward,p=SpitGround(start+d*3.2f,0),s=V.Cross(V.up,d);
     var local=p-MineOrigin;var off=p+s*1.0f-MineOrigin;
     if(MineWalkable(local.x,local.z,false)&&MineWalkable(off.x,off.z,false)&&TideWallLimit(start,d,3.2f)>3.15f){spot=p;side=s;found=true;}
    }
    PreviewAssert(found,"no real clear stage-two lane fixture");hero.SetPositionAndRotation(spot,Quaternion.LookRotation(Flat(start-spot)));Play(Act.Guard,0);Sample(0,1);m.cool=0;m.recovery=0;
    SpitterThreat(m,.001f);PreviewAssert(m.windup>1.04f&&!m.spitFlying&&m.warning.gameObject.activeSelf&&hp==100,"real telegraph did not precede flight");
    V locked=m.spitDirection;float limit=m.spitLimit;SpitterThreat(m,.62f);PoseCrawler(m,start,.025f,0);
    PreviewAssert(m.windup>0&&!m.spitOrb.gameObject.activeSelf&&hp==100,"projectile fired during telegraph");
    if(scenario=="spitter-warning"){Follow();fade=0;Debug.Log("SPITTER_TELL_PASS range="+limit);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
    if(scenario=="spitter-side")hero.position=SpitGround(spot+side*1.0f,0);
    SpitterThreat(m,.45f);PreviewAssert(m.spitFlying&&m.spitOrb.gameObject.activeSelf&&hp==100&&V.Distance(locked,m.spitDirection)<.001f,"committed shot retargeted or skipped the actual projectile");
    for(int i=0;i<50&&m.spitFlying&&m.spitTravel<(scenario=="spitter-dodge-setup"?2.05f:1.1f);i++)SpitterThreat(m,.025f);
    PreviewAssert(m.spitFlying&&hp==100&&m.spitTravel>.9f,"early or absent projectile travel");
    if(scenario=="spitter-cancel"){
     m.hp=0;m.death=.68f;m.anchor=m.obj.position;Enemies(.025f);PreviewAssert(!m.spitFlying&&!m.spitOrb.gameObject.activeSelf&&hp==100,"defeated spitter leaked shot");
     Debug.Log("SPITTER_CANCEL_PASS");Follow();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
    }
    if(scenario=="spitter-flight"||scenario=="spitter-dodge-setup"){
     Follow();fade=0;Debug.Log("SPITTER_FLIGHT_PASS travel="+m.spitTravel);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
    }
    for(int i=0;i<50&&m.spitFlying;i++)SpitterThreat(m,.025f);
    PreviewAssert(!m.spitFlying&&!m.spitOrb.gameObject.activeSelf&&m.recovery>0,"ranged shot did not expire");
    PreviewAssert(hp==(scenario=="spitter-hit"?92:100),"unexpected lane damage hp="+hp);
    Debug.Log("SPITTER_RESOLVE_PASS "+scenario+" hp="+hp);Follow();fade=0;Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-pursuit-first"){
    var m=quarryEnemies[0];PreviewAssert(attackRequest>0&&m.hp==3,"real first tap was not queued");
    for(int i=0;i<25&&m.hp==3;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(act==Act.Combo&&impacts==1&&m.hp==2&&!m.crawlerLaunch,"ordinary first strike failed");
    Follow();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-pursuit-launch"){
    var m=quarryEnemies[0];PreviewAssert(chain==2&&m.hp==2,"real second tap was not queued");
    for(int i=0;i<35&&m.hp==2;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(m.hp==1&&m.crawlerLaunch&&m.vy>4.9f&&impacts==2,"second tap did not launch hp="+m.hp+" vy="+m.vy);
    for(int i=0;i<8&&m.air<.30f;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(m.air>=.30f&&m.windup<=0&&PursuitJumpReady,"real enemy arc or jump cue missing air="+m.air);
    float oldCool=m.cool;m.cool=0;Threat(m,.01f);PreviewAssert(m.windup<=0,"airborne crawler started attack");m.cool=oldCool;
    var old=m.obj.position;var oldHero=hero.position;hero.position=oldHero+V.back*8;PreviewAssert(!PursuitJumpReady,"out-of-range jump cue");hero.position=oldHero;
    float gate=NaturalMineNav.GateOne;hero.position=MineOrigin+new V(0,MineFloor(0,gate-.30f),gate-.30f);m.obj.position=MineOrigin+new V(0,MineFloor(0,gate+1.0f)+.4f,gate+1.0f);
    PreviewAssert(!PursuitJumpReady,"closed gate jump cue");hero.position=oldHero;m.obj.position=old;
    Follow();Debug.Log("CRAWLER_LAUNCH_PASS enemyLift="+m.air+" hp="+m.hp);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-pursuit-jump"){
    var m=quarryEnemies[0];PreviewAssert(jumpRequest>0&&PursuitJumpReady,"real jump tap or launch cue missing");
    for(int i=0;i<10;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(Flying&&lift>.5f&&m.air>.35f&&m.hp==1&&PursuitStrikeReady,"jump chase did not retain target air="+m.air+" lift="+lift);
    Follow();Debug.Log("CRAWLER_PURSUIT_JUMP_PASS enemyLift="+m.air+" heroLift="+lift);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-pursuit-contact"){
    var m=quarryEnemies[0];PreviewAssert(attackRequest>0&&PursuitStrikeReady,"real air strike tap or pursuit cue missing");
    float beforeAir=m.air;for(int i=0;i<8&&!airStrikeHit;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(Flying&&lift>.8f&&airStrikeHit&&m.hp==0&&m.lastDamage==1&&m.death>0&&m.vy<0&&m.air>.10f,"pursuit contact failed hp="+m.hp+" enemyAir="+m.air+" vy="+m.vy);
    Follow();TickImpactVfx(.025f);Debug.Log("CRAWLER_PURSUIT_GUI_PASS damage=1 enemyLift="+m.air+" heroLift="+lift+" priorLift="+beforeAir);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-pursuit-land"){
    var m=quarryEnemies[0];while(Flying&&airTime<1f){Strike();Tick(.025f,Vector2.zero,false,true);}
    PreviewAssert(act==Act.Land&&lift==0&&airTime>=.86f&&airTime<.89f&&m.hp==0&&!m.crawlerLaunch,"pursuit landing or damage changed");
    for(int i=0;i<30;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(!m.obj.gameObject.activeSelf&&m.hp==0,"defeat did not finish");
    Follow();Debug.Log("CRAWLER_PURSUIT_LAND_PASS airTime="+airTime);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-air-rise"){
    var m=quarryEnemies[0];PreviewAssert(jumpRequest>0&&m.hp==3,"real jump GUI did not queue");
    for(int i=0;i<10;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(Flying&&lift>.50f&&airTime>.24f&&m.hp==3,"actual jump rise");
    Follow();fade=0;Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-air-swing"){
    var m=quarryEnemies[0];PreviewAssert(attackRequest>0&&Flying,"real attack GUI did not queue in air");
    for(int i=0;i<4;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(act==Act.AirStrike&&airStrikeUsed&&!airStrikeHit&&m.hp==3&&lift>.8f,"aerial windup must precede damage");
    Follow();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-air-contact"){
    var m=quarryEnemies[0];PreviewAssert(act==Act.AirStrike&&m.hp==3,"aerial fixture lost");
    Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(act==Act.AirStrike&&airStrikeHit&&m.hp==2&&m.lastDamage==1&&hp==100&&lift>.85f&&freeze<=0&&glint.enabled,"actual airborne strike failed hp="+m.hp+" lift="+lift+" dist="+Flat(m.obj.position-hero.position).magnitude+" facing="+V.Dot(hero.forward,Flat(m.obj.position-hero.position).normalized));
    PreviewAssert(weaponGrip.forward.y<-.60f,"blade not directed toward grounded target at contact "+weaponGrip.forward.y);
    Follow();TickImpactVfx(.025f);
    Debug.Log("CRAWLER_AIR_GUI_PASS damage=1 lift="+lift+" airTime="+airTime+" bladeY="+weaponGrip.forward.y);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-air-land"){
    var m=quarryEnemies[0];
    while(Flying&&airTime<1f){Strike();Tick(.025f,Vector2.zero,false,true);}
    PreviewAssert(act==Act.Land&&lift==0&&airTime>=.86f&&airTime<.89f&&m.hp==2,"air spam or landing duration changed "+airTime+" hp="+m.hp);
    Follow();Debug.Log("CRAWLER_AIR_LAND_PASS airTime="+airTime);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-counter-step"){
    var m=quarryEnemies[0];
    PreviewAssert(attackRequest>0&&counterTarget==m&&CounterReady(Vector2.zero),"actual attack GUI did not queue counter");
    V start=hero.position;freeze=0;Tick(.025f,Vector2.zero,false,true);
    float first=Flat(hero.position-start).magnitude;
    PreviewAssert(act==Act.CounterStep&&counterTime==0&&!CounterReady(Vector2.zero)&&first>0&&first<.18f&&m.hp==3,"counter first frame must step, not teleport or deal damage: "+first);
    float previous=first;
    for(int i=0;i<3;i++){
     Tick(.025f,Vector2.zero,false,true);
     float now=Flat(hero.position-start).magnitude;
     PreviewAssert(now>previous&&now-previous<.45f&&m.hp==3,"counter approach must be continuous before sword contact");previous=now;
    }
    PreviewAssert(act==Act.CounterStep&&previous<counterLimit&&previous>.25f,"counter has no intermediate pose");
    Debug.Log("CRAWLER_COUNTER_STEP_PASS first="+first+" mid="+previous+" limit="+counterLimit);
    Follow();freeze=.9f;Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="crawler-counter-confirm"){
    var m=quarryEnemies[0];
    PreviewAssert(act==Act.CounterStep&&counterTime==0&&m.hp==3,"counter approach fixture unavailable");
    V start=counterOrigin;freeze=0;
    for(int i=0;i<35&&m.hp==3;i++)Tick(.025f,Vector2.zero,false,true);
    PreviewAssert(m.hp==1&&m.lastDamage==2&&hp==100&&m.crawlerLaunch&&PursuitJumpReady,"counter melee did not deal actual exposed damage and launch hp="+m.hp+" damage="+m.lastDamage);
    Debug.Log("CRAWLER_COUNTER_GUI_PASS damage=2 hp=100 travel="+Flat(hero.position-start).magnitude);
    Follow();TickImpactVfx(.04f);freeze=.9f;Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="gale-spin-confirm"){
    var target=qaGaleTouchTarget;
    PreviewAssert(undertow&&target!=null&&galeSkill.Requested,"spin GUI missing");
    int initial=target.hp;
    for(int i=0;i<45&&(i==0||act==Act.GaleSkill&&current.t<.36f);i++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(initial-target.hp==2&&galeCooldown>6&&galeDistance==0,"GUI spin failed hp="+target.hp+" cooldown="+galeCooldown+" travel="+galeDistance);
    PreviewAssert(target.spinLift&&target.air>.2f&&PursuitJumpReady,"spin did not lift a reachable crawler");
    qaGaleTouchTarget=null;Follow();Debug.Log("UNDERTOW_GUI_PASS");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="spin-jump-confirm"){
    PreviewAssert(jumpRequest>0,"missing jump input");
    for(int n=0;n<40&&(!Flying||airTime<.20f);n++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(Flying&&blade.gameObject.activeSelf&&PursuitStrikeReady,"spin launch follow-up lost");
    Follow();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="spin-slam-confirm"){
    var target=quarryEnemies[0];
    PreviewAssert(attackRequest>0,"missing air attack input");
    for(int n=0;n<30&&!target.slam;n++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(target.slam&&target.hp==0&&target.spinLift&&target.vy<0,"missing aerial slam");
    for(int n=0;n<22&&target.spinLift;n++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(!target.spinLift&&target.death>0&&Mathf.Abs(target.obj.position.y-MineGroundWorld(target.obj.position))<.08f,"ground impact did not reach mine floor");
    Follow();TickImpactVfx(.075f);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="gale-touch-confirm"){
    PreviewAssert(qaGaleTouchTarget!=null&&MineFocused&&galeSkill.Requested,"actual skill GUI action did not reach input buffer");
    GaleQAContact(qaGaleTouchTarget,false);qaGaleTouchTarget=null;
    Debug.Log("GALE_ACTUAL_GUI_PASS");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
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
    PreviewAssert(capitalPeople.Count==CapitalLifeRules.Posts.Length&&capitalPeople.FindAll(p=>p.actor.body.gameObject.activeSelf).Count>=3,"actual arrival residents missing");
    PreviewAssert(capitalPeople.FindAll(p=>p.imported!=null).Count==capitalPeople.FindAll(p=>p.post.Species==1).Count,"imported CC0 NPCs failed; procedural fallback is not art acceptance");
    var animatedResident=capitalPeople.Find(p=>p.imported!=null&&p.actor.body.gameObject.activeSelf);
    PreviewAssert(animatedResident!=null&&animatedResident.imported.VerifyWalkMotion(),"actual native NPC walk bone motion failed");
    Debug.Log("CAPITAL_GUIDE_ACTUAL_ENTRY_PASS");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario.StartsWith("capital-life-visit-",StringComparison.Ordinal)){
    PreviewAssert(CapitalExploring&&capitalFullActive&&page==0,"city population QA needs original city");
    string service=scenario.Substring("capital-life-visit-".Length);
    var keeper=capitalPeople.Find(actor=>actor.post.Id==service);
    PreviewAssert(keeper!=null,"actual keeper missing "+service);
    var post=keeper.post;V p=hero.position-CapitalOrigin;V target=V.zero;System.Collections.Generic.List<(float x,float z)> path=null;
    foreach(var offset in new V[]{new V(0,0,-1.5f),new V(-1.5f,0,0),new V(1.5f,0,0),new V(0,0,1.5f)}){
     float x=post.X+offset.x,z=post.Z+offset.z;
     if(!capitalGrid.TryHeight(x,z,out float yy))continue;
     var candidate=CapitalLifeRules.FindGuide(capitalGrid,p.x,p.z,x,z);
     if(candidate==null)continue;
     target=new V(x,yy,z);path=candidate;break;
    }
    PreviewAssert(path!=null,"keeper approach unreachable "+service);
    foreach(var point in path){PreviewAssert(capitalGrid.TryHeight(point.x,point.z,out float ground),"guide sample");PreviewWalkCapital(new V(point.x,ground,point.z));}
    PreviewWalkCapital(target);
    float yaw=Mathf.Atan2(post.X-target.x,post.Z-target.z)*Mathf.Rad2Deg;hero.rotation=Quaternion.Euler(0,yaw,0);orbit=yaw;
    time=3;TownTime();Follow();fade=0;
    PreviewAssert(NearbyCapitalPerson()==keeper,"actual city service nearest "+service);
    Debug.Log("CAPITAL_POPULATION_VISIT "+service+" at "+target);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario.StartsWith("capital-life-actor-frame-",StringComparison.Ordinal)){
    var id=scenario.Substring("capital-life-actor-frame-".Length);
    var keeper=capitalPeople.Find(actor=>actor.post.Id==id);
    PreviewAssert(CapitalExploring&&keeper!=null&&keeper.imported!=null&&keeper.actor.body.gameObject.activeSelf,"imported keeper not active "+id);
    var body=keeper.actor.body;
    foreach(var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
     var mesh=new Mesh();r.BakeMesh(mesh);
     var vertices=mesh.vertices;V low=V.one*float.PositiveInfinity,high=V.one*float.NegativeInfinity;
     foreach(var v in vertices){var w=r.transform.TransformPoint(v)-body.position;low=V.Min(low,w);high=V.Max(high,w);}
     Debug.Log("CAPITAL_IMPORTED_GEOMETRY "+id+" mesh="+r.name+" vertices="+vertices.Length+" localScale="+r.transform.lossyScale+" min="+low+" max="+high+" material="+r.sharedMaterial?.name);
     Destroy(mesh);
    }
    PreviewAssert(keeper.imported.VerifyWalkMotion(),"native character scale or walk motion invalid "+id);
    PreviewAssert(keeper.imported.VerifyAppearance(),"native character material or source texture missing "+id);
    V p=body.position;cam.transform.position=p+new V(2.4f,1.45f,-2.8f);cam.transform.LookAt(p+V.up*.95f);cam.fieldOfView=36;
    Debug.Log("CAPITAL_IMPORTED_FRAME "+id+" at="+p);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="capital-life-food-before"){
    PreviewAssert(CapitalExploring&&page==5&&location==Place("bar")&&!qaCapitalPurchasePending,"open actual royal-city tavern before buying");
    qaCapitalCash=state.cash;qaCapitalFood=life.food;qaCapitalPurchasePending=true;
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="capital-life-food-after"){
    PreviewAssert(CapitalExploring&&page==5&&location==Place("bar")&&qaCapitalPurchasePending,"city tavern transaction was not started");
    bool affordable=qaCapitalCash>=data.breakfast;
    float expected=qaCapitalCash-(affordable?data.breakfast:0);
    PreviewAssert(Math.Abs(state.cash-expected)<.001f&&life.food==qaCapitalFood+(affordable?1:0),"actual food action did not conserve purse and inventory");
    qaCapitalPurchasePending=false;
    Debug.Log(affordable?"CAPITAL_POPULATION_PURCHASE_PASS food=1 paid="+data.breakfast+" balance="+Coins(state.cash):"CAPITAL_POPULATION_PURCHASE_DENIED cash="+Coins(state.cash)+" food="+life.food);
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   // Controlled QA starts at 0 by design; a separate explicit, nonpersistent
   // fixture covers the successful purchase after the zero-cash rejection.
   // This command is unavailable to a normal or shared guest.
   if(scenario=="capital-life-food-fund-fixture"){
    PreviewAssert(CapitalExploring&&page==5&&location==Place("bar")&&!qaCapitalPurchasePending&&state.cash<data.breakfast&&data.startCash>=data.breakfast,"invalid isolated starter-purse fixture");
    state.cash=data.startCash;
    Debug.Log("CAPITAL_POPULATION_FIXTURE_START_CASH "+Coins(state.cash));
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario.StartsWith("capital-life-confirm-",StringComparison.Ordinal)){
    string service=scenario.Substring("capital-life-confirm-".Length);
    PreviewAssert(CapitalExploring&&page==5&&location==Place(service),"normal GUI did not open shared commerce "+service);
    Debug.Log("CAPITAL_POPULATION_COMMERCE_PASS "+service);page=0;fade=0;Follow();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="capital-tree-original"||scenario=="capital-tree-refined"){
    PreviewTreeCompare(scenario=="capital-tree-original");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="capital-garden-original"||scenario=="capital-garden-refined"){PreviewGardenCompare(scenario=="capital-garden-original");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario=="capital-lampbody-original"||scenario=="capital-lampbody-refined"){PreviewLampBodyCompare(scenario=="capital-lampbody-original");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario=="capital-paving-original"||scenario=="capital-paving-refined"){PreviewPavingCompare(scenario=="capital-paving-original");Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("capital-masonry-",StringComparison.Ordinal)){PreviewMasonryCompare(scenario.EndsWith("-original",StringComparison.Ordinal),scenario.Contains("cathedral"));Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario=="capital-edge-policy"){PreviewEdgePolicy();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(scenario.StartsWith("capital-edge-",StringComparison.Ordinal)){StartCoroutine(PreviewEdgeBenchmark(scenario));return;}
   if(scenario=="checkpoint-restore"){PreviewCheckpointRestore();Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(qaTreeLegacyRoot!=null)ClearQATreeLegacy();
   if(CapitalExploring&&capitalMaterial!=null){capitalMaterial.SetFloat("_CivicPaving",1);capitalMaterial.SetFloat("_MasonryFinish",1);if(capitalFullActive)cam.nearClipPlane=CapitalNearPlane;}
   if(capitalTreeRoot!=null)capitalTreeRoot.gameObject.SetActive(true);if(capitalGardenRoot!=null)capitalGardenRoot.gameObject.SetActive(true);if(capitalLampBodyRoot!=null)capitalLampBodyRoot.gameObject.SetActive(true);
   if(scenario.StartsWith("capital-lamps-",StringComparison.Ordinal)){
    if(InQuarry)ExitQuarry("Lamp QA");
    if(!CapitalExploring){location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);PreviewAssert(EnterCapital()&&capitalFullActive,"capital lamp entry failed");}
    bool warm=scenario.Contains("merchant"),enabled=scenario.EndsWith("-on",StringComparison.Ordinal);
    if(warm){
     var routes=JsonUtility.FromJson<FullWebPaths>(Resources.Load<TextAsset>("GrandCapitalFull/QAPaths").text).routes;
     var route=Array.Find(routes,r=>r.name=="merchant aisle");
     var target=route.points[route.points.Length-1];hero.SetPositionAndRotation(CapitalOrigin+target,Quaternion.identity);
    }else{
     PreviewAssert(capitalGrid.TryHeight(7.8f,-104,out float y),"lamp comparison floor unavailable");
     hero.SetPositionAndRotation(CapitalOrigin+new V(7.8f,y,-104),Quaternion.identity);
    }
    time=data.daySeconds*.5f;capitalLampSelected=false;TownTime();fade=0;orbit=0;Follow();cam.fieldOfView=CapitalWideFov;
    PreviewAssert(capitalLampFile!=null&&capitalLampFile.lamps.Length==19&&capitalLampActiveCount>0&&capitalLampActiveCount<=4&&capitalLampGlow!=null&&Shader.GetGlobalFloat("_CapitalLampNight")>.99f,"actual night lamp activation failed");
    if(warm){
     PreviewAssert(capitalNearIndex==6&&capitalMerchantBakedMaterial!=null,"actual merchant near bake missing at night");
     var merchant=CapitalOrigin+new V(-59,8.02f,14);
     cam.transform.position=merchant+new V(6,3,-15.2f);cam.transform.LookAt(merchant+new V(-1.2f,4.8f,-2));
     cam.fieldOfView=2*Mathf.Atan((36f/52)/cam.aspect)*Mathf.Rad2Deg;
    }else{
     cam.transform.position=CapitalOrigin+new V(1,3.3f,-112);
     cam.transform.LookAt(CapitalOrigin+new V(9.6f,2.6f,-101));
    }
    if(!enabled){Shader.SetGlobalFloat("_CapitalLampNight",0);capitalLampGlow.enabled=false;}
    PreviewAssert(Shader.GetGlobalFloat("_CapitalLampNight")== (enabled?1:0)&&capitalLampGlow.enabled==enabled,"same time lamp control");
    Debug.Log("CAPITAL_LAMP_FRAME "+scenario+" actual night, "+capitalLampActiveCount+" bounded local fixtures");
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario.StartsWith("capital-sky-",StringComparison.Ordinal)){
    if(InQuarry)ExitQuarry("Sky QA");
    if(!CapitalExploring){location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);PreviewAssert(EnterCapital()&&capitalFullActive,"capital sky entry failed");}
    PreviewAssert(capitalSkyActive&&cam.clearFlags==CameraClearFlags.Skybox&&!legacyCloudline.enabled&&capitalAlpineRoot==capitalRoot,"world sky or alpine geometry missing");
    PreviewAssert(capitalGrid.TryHeight(0,-104,out float sy),"sky comparison floor unavailable");
    hero.SetPositionAndRotation(CapitalOrigin+new V(0,sy,-104),Quaternion.identity);
    bool night=scenario=="capital-sky-night"||scenario=="capital-sky-moon";
    float phase=scenario=="capital-sky-sun"?.82f:scenario=="capital-sky-moon"?.32f:night?.5f:0;
    time=data.daySeconds*phase;TownTime();fade=0;orbit=scenario=="capital-sky-west"?270:90;
    cam.fieldOfView=CapitalWideFov;Follow();PreviewAssert(Math.Abs(cycle-phase)<.0001f&&V.Dot(capitalSunDir,capitalMoonDir)<-.999f,"celestial direction or clock mismatch");
    PreviewAssert(night?capitalNight>.98f:capitalNight<.15f,"night/day environment state mismatch");
    if(scenario=="capital-sky-sun"||scenario=="capital-sky-moon"){
     var d=scenario=="capital-sky-sun"?capitalSunDir:capitalMoonDir;var flat=new V(d.x,0,d.z);
     orbit=Mathf.Atan2(flat.x,flat.z)*Mathf.Rad2Deg;Follow();cam.transform.LookAt(cam.transform.position+d);
     PreviewAssert(d.y>.1f&&V.Dot(cam.transform.forward,d)>.999f,"celestial disk not in actual camera");
    }
    Debug.Log("CAPITAL_SKY_FRAME "+scenario+" clock="+cycle+" night="+capitalNight+" sunY="+capitalSunDir.y+" moonY="+capitalMoonDir.y);
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(InQuarry)ExitQuarry("独立预览测试");
   if(CapitalExploring)LeaveCapital();
   hp=100;lift=0;velocity=V.zero;orbit=0;page=0;inspect=false;hidden=false;freeze=0;Halt();ResetImpactVfx();
   Play(Act.Idle,0);Sample(0,1);
#if UNITY_EDITOR
   if(scenario.StartsWith("village-",StringComparison.Ordinal)){
    bool lane=scenario.Contains("lane"),wall=scenario.Contains("wall"),east=scenario.Contains("east"),angle=scenario.Contains("angle"),old=scenario.EndsWith("-old"),near=scenario.Contains("near");
    V start=lane?Pier(-6.15f,-36.25f):wall?Pier(-3.65f,-41.5f):east?Pier(3.65f,-41.5f):angle?Pier(-1.5f,-37.3f):Pier(0,near?-36.8f:-43.5f);
    orbit=lane||wall?-90:east?90:angle?28:0;cameraPitch=east||angle?-12:0;time=0;fade=0;hero.SetPositionAndRotation(start,View);TownTime();Follow();
    PreviewAssert(Free(start.x,start.z),"village camera player not on walkable ground");PreviewVillageSurface(!old);
    Debug.Log("VILLAGE_NATIVE_TEST "+scenario+" player="+start+" materialGroups="+villageSurfaces.Count);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
   if(scenario=="harbor-people-check"||scenario=="harbor-talk"||scenario=="harbor-walk"||scenario=="harbor-bread"){PreviewHarborPeople(scenario);Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;}
   if(grocerLOD!=null){
    var previous=transform.Find("Grocer SKF1 QA");
    if(previous!=null)previous.gameObject.SetActive(false);
    grocerLOD.gameObject.SetActive(true);grocerLOD.ForceLOD(-1);
   }
   if(scenario=="grocer-original"||scenario=="grocer-near"||scenario=="grocer-far"||
      scenario=="grocer-counter-original"||scenario=="grocer-counter"){
    PreviewAssert(grocerLOD!=null&&marketLandmarks==5&&grocerLOD.lodCount==2,"grocer fallback or LOD failure");
    if(scenario=="grocer-near"){
     void Reject(byte[] bytes){
      try{var invalid=ReadGrocer(bytes,true);Destroy(invalid);}
      catch(System.IO.InvalidDataException){return;}
      throw new InvalidOperationException("invalid SGP1 accepted");
     }
     var broken=Resources.Load<TextAsset>(GrocerPath+"near").bytes;
     broken[0]=0;Reject(broken);
     broken[0]=(byte)'S';
     int vertices=BitConverter.ToInt32(broken,12);
     for(int k=0;k<vertices;k++)Array.Clear(broken,48+48*k+40,8);
     Reject(broken);
     Debug.Log("GROCER_INVALID_HEADER_AND_UV_REJECTED");
    }
    var stand=grocerLOD.transform;
    PreviewAssert(stand.GetComponentsInChildren<Collider>(true).Length==0,"unexpected stall collider");
    PreviewAssert(grocerNear.vertexCount==13589&&grocerFar.vertexCount==8379,"unexpected SGP1 geometry");
    var old=transform.Find("Grocer SKF1 QA");
    bool legacy=scenario.EndsWith("-original",StringComparison.Ordinal);
    if(legacy&&old==null){
     PreviewAssert(TryBuildTownLandmark("market-2","Grocer SKF1 QA",stand.position,stand.eulerAngles.y,1.61f,.87f,2.75f,0),"missing SKF1 fallback");
     old=transform.Find("Grocer SKF1 QA");
    }
    if(old!=null)old.gameObject.SetActive(legacy);
    stand.gameObject.SetActive(!legacy);
    grocerLOD.ForceLOD(scenario=="grocer-far"?1:-1);
    time=3;TownTime();fade=0;
    hero.SetPositionAndRotation(At(.35f,-36.3f),Quaternion.identity);
    bool counterView=scenario.StartsWith("grocer-counter",StringComparison.Ordinal);
    cam.transform.position=stand.TransformPoint(counterView?new V(-1.15f,2.72f,-3.88f):new V(1.65f,1.76f,-4.3f));
    cam.transform.LookAt(stand.TransformPoint(new V(0,1.32f,0)));
    cam.fieldOfView=40;
    Debug.Log("GROCER_EDITOR_PASS "+scenario+" "+stand.position+" "+grocerMaterial.shader.name);
    Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);return;
   }
#endif
   if(scenario=="capital-guide-spawn"){
    hero.SetPositionAndRotation(At(0,-53),Quaternion.identity);orbit=0;Follow();fade=0;
    PreviewAssert(CapitalGuideVisible&&Inside&&Place("dock")!=null,"spawn guide not available");
   }else if(scenario=="full-capital"){PreviewFullCityMobile();
   }else if(scenario=="merchant-shadow-off"||scenario=="merchant-shadow-on"||scenario=="merchant-baked"){
    var qa=Resources.Load<TextAsset>("GrandCapitalFull/QAPaths");PreviewAssert(qa!=null,"no city QA paths");
    var routes=JsonUtility.FromJson<FullWebPaths>(qa.text).routes;
    var route=Array.Find(routes,r=>r.name=="merchant aisle");PreviewAssert(route!=null,"no merchant route");
    location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);
    PreviewAssert(EnterCapital()&&capitalFullActive&&capitalMobileFull,"city entry failed");
    time=0;TownTime();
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
   }else if(scenario.StartsWith("gale-",StringComparison.Ordinal)){
    if(scenario=="gale-spin-setup")PreviewAssert(undertow,"shop selection missing");
    undertow=scenario.StartsWith("gale-spin-",StringComparison.Ordinal);
    bool armor=scenario=="gale-armor"||scenario=="gale-spin-armor";var target=PrepareGaleQA(scenario=="gale-locked"?0:1,armor);
    if(scenario=="gale-spin-setup"){
     target.hp=3; // Wounded target for the lethal slam sequence.
     qaGaleTouchTarget=target;target.obj.position=target.center=NaturalEncounterPoint(hero.position+hero.forward*1.45f);
    }else if(scenario=="gale-spin-wall"||scenario=="gale-spin-interrupt"){
     bool wall=scenario=="gale-spin-wall";
     if(wall){
      float z=NaturalMineNav.GateOne-.30f;
      hero.SetPositionAndRotation(MineOrigin+new V(0,MineFloor(0,z),z),Quaternion.identity);
      PreviewAssert(TideWallLimit(hero.position,V.forward,2)<.42f,"gate not locked");
     }
     target.obj.position=target.center=hero.position+hero.forward*1.35f;
     int initial=target.hp;
     RequestGaleSkill();
     for(int i=0;i<65;i++){
      Tick(1/60f,Vector2.zero,false,true);
      if(i==6&&!wall)Injure(false,7);
     }
     PreviewAssert(target.hp==initial&&target.lastGale!=galeCast&&galeCooldown>5&&!galeSkill.Casting,"blocked spin or interruption failed");
     // The gate approach may still contain a second, reachable crawler.
     int legitimate=0;
     foreach(var other in quarryEnemies)
      if(other!=target&&other.lastGale==galeCast&&other.lastDamage>0)legitimate++;
     PreviewAssert(spinContacts==legitimate&&(wall||legitimate==0),"burst count differs from actual nearby hits");
     PreviewAssert(spinSheet==null||!spinSheet.renderer.enabled,"spin sheet survived interruption or recovery");
     Debug.Log("UNDERTOW_BLOCKED_TARGET_PASS otherHits="+legitimate+" sprays="+spinContacts);
     if(wall){PreviewAssert(undertowClippedSamples>0,"spin weapon trail did not clip against the locked gate");Debug.Log("UNDERTOW_VISUAL_GATE_CLIP samples="+undertowClippedSamples);}
     Debug.Log("UNDERTOW_BLOCKED_PASS "+scenario);
    }else if(undertow){
     V f=hero.forward;
     if(!armor)target.obj.position=target.center=NaturalEncounterPoint(hero.position+f*1.45f);
     var rear=armor?null:quarryEnemies[1];
     if(rear!=null)rear.obj.position=rear.center=NaturalEncounterPoint(hero.position-f*1.30f);
     int startHp=target.hp,rearHp=rear==null?0:rear.hp,cracks=guardianCracks;
     V origin=hero.position;
     int peak=0;
     RequestGaleSkill();
     for(int n=0;n<100;n++){
      Tick(1/60f,Vector2.zero,false,true);
      if(act!=Act.GaleSkill)break;
      if(galeSpectacle!=null)peak=Mathf.Max(peak,galeSpectacle.VertexCount);
      if(current.t<.17f)PreviewAssert(target.hp==startHp,"premature spin");
      if(current.t>.35f&&current.t<.375f){
       PreviewAssert(galeSpectacle!=null&&galeSpectacle.renderer.enabled&&V.Dot(blade.forward,hero.right)<-.5f,"spin rig or arc missing");
       PreviewAssert(spinSheet!=null&&spinSheet.renderer.enabled&&spinSheet.VertexCount>0,"procedural cut surface missing");
       PreviewAssert(spinContacts==(armor?0:1),"wrong number of contact sprays before rear crossing");
       PreviewAssert(undertowVisibleSegments>=2&&undertowTrailCount>=3,"actual sampled sword trail missing");Debug.Log("UNDERTOW_ACTUAL_BLADE_TRAIL segments="+undertowVisibleSegments+" samples="+undertowTrailCount+" sword="+hero.InverseTransformDirection(blade.forward));
       if(!armor)PreviewAssert(target.hp<startHp&&rear.hp==rearHp,"sweep did not cross front before rear");
       if(scenario=="gale-spin-pose")break;
      }
     }
     if(scenario!="gale-spin-pose"){
      PreviewAssert(!spinSheet.renderer.enabled&&!galeSpectacle.renderer.enabled,"spin visuals survived recovery");
      PreviewAssert(spinContacts==(armor?0:2),"damage spray count");
      PreviewAssert(peak<2800,"spin spray budget exhausted");
      Debug.Log("UNDERTOW_WAKE_PASS bursts="+spinContacts+" recovery="+act+" peak="+peak);
     }
     PreviewAssert(galeCooldown>5&&Flat(hero.position-origin).magnitude<.12f,"spin travel or cooldown");
     if(armor)PreviewAssert(target.lastGale==galeCast&&target.hp==startHp&&guardianCracks==cracks,"spin armor");
     else if(scenario!="gale-spin-pose")PreviewAssert(startHp-target.hp==2&&rearHp-rear.hp==2&&act!=Act.GaleSkill,"spin rear damage or recovery");
     RequestGaleSkill();
     PreviewAssert(!galeSkill.Requested,"spin accepted a cooldown recast");
     Debug.Log("UNDERTOW_PASS "+scenario+" front="+(startHp-target.hp)+" rear="+(rear==null?0:rearHp-rear.hp)+" t="+current.t);
    }else if(scenario=="gale-touch-setup"){qaGaleTouchTarget=target;}
    else if(scenario=="gale-locked"){
     RequestGaleSkill();Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(act!=Act.GaleSkill&&galeCooldown==0&&!galeSkill.Requested&&!MineLayout.galeUnlocked,"locked skill visible or castable");Debug.Log("GALE_LOCKED_PASS");
    }else if(scenario=="gale-windup"||scenario=="gale-interrupted"){
     V begin=hero.position;int initial=target.hp;RequestGaleSkill();Tick(1/60f,Vector2.zero,false,true);
     while(current.t<.13f&&act==Act.GaleSkill)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(act==Act.GaleSkill&&!galeSkill.Committed&&target.hp==initial&&V.Distance(hero.position,begin)<.01f&&galeHip!=null&&galeHand!=null,"real wind-step load pose or pre-contact movement failed");
     PreviewAssert(V.Dot(hero.forward,blade.forward)<-.5f,"drawn-back blade must precede dash");
     Debug.Log("GALE_INDEPENDENT_POSE load sword="+hero.InverseTransformDirection(blade.forward)+" leftFoot="+hero.InverseTransformPoint(galeFootL.position)+" rightFoot="+hero.InverseTransformPoint(galeFootR.position));
     if(scenario=="gale-interrupted"){Injure(false,7);for(int i=0;i<45;i++)Tick(1/60f,Vector2.zero,false,true);
      PreviewAssert((galeSpectacle==null||!galeSpectacle.renderer.enabled)&&target.hp==initial&&galeCooldown>0&&V.Distance(Flat(hero.position),Flat(begin))<.02f,"interrupted wind-step moved or hit");Debug.Log("GALE_INTERRUPTION_PASS");}
     else{PreviewAssert(galeSpectacle!=null&&galeSpectacle.renderer.enabled&&galeSpectacle.VertexCount>100,"visible pooled wind gathering missing");Debug.Log("GALE_WINDUP_PASS");}
     Follow();freeze=.9f;
    }else if(scenario=="gale-wall"||scenario=="gale-miss"){
     if(scenario=="gale-wall"){
      float z=NaturalMineNav.GateOne-.30f;V p=MineOrigin+new V(0,MineFloor(0,z),z);
      PreviewAssert(MineWalkable(0,z,false)&&TideWallLimit(p,V.forward,GaleSkillRules.MaxTravel)<.42f,"real locked gate wall test location unavailable");
      hero.SetPositionAndRotation(p,Quaternion.identity);
     }else{
      V away=Flat(hero.position-target.obj.position).normalized;
      hero.rotation=Quaternion.LookRotation(away);
     }
     V begin=hero.position;int initial=target.hp;RequestGaleSkill();Tick(1/60f,Vector2.zero,false,true);
     for(int i=0;i<55&&act==Act.GaleSkill;i++)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(target.hp==initial&&target.lastGale!=galeCast,"miss or gate cast hit behind/through obstruction");
     if(scenario=="gale-wall")PreviewAssert(hero.position.z-MineOrigin.z<=NaturalMineNav.GateOne+.015f&&Flat(hero.position-begin).magnitude<.45f,"wind-step crossed locked gate");
     Debug.Log("GALE_NO_HIT_PASS "+scenario);Follow();freeze=.9f;
    }else if(scenario=="gale-chain"){
     // Real independent transitions, not a renamed ordinary combo clip.
     RequestGaleSkill();Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(act==Act.GaleSkill,"first independent skill didn't start");
     for(int n=0;n<90&&act==Act.GaleSkill&&current.t<.58f;n++)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(act==Act.GaleSkill&&current.t>=.56f&&galeCooldown>0,"actual wind-step recovery not reached");
     RequestTideSkill();Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(act==Act.TideSkill&&tideCooldown>5.4f&&galeCooldown>0&&!galeSkill.Casting,"tide cannot chain from wind-step recovery or cooldown shared");
     Debug.Log("GALE_TIDE_CHAIN_PASS");Follow();freeze=.9f;
    }else if(scenario=="gale-pose-recover"){
     RequestGaleSkill();int initial=target.hp;
     for(int n=0;n<65&&(n==0||act==Act.GaleSkill&&current.t<.53f);n++)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(act==Act.GaleSkill&&current.t>=.53f&&galeSkill.Committed&&galeDistance>.20f&&target.hp<initial&&galeSpectacle!=null&&galeSpectacle.renderer.enabled,"real braking pose and world wake missing");
     Debug.Log("GALE_WORLD_WAKE travel="+galeDistance+" t="+current.t+" activeDamage="+GaleSkillRules.ActiveWindow(current.t,current.t)+" sword="+hero.InverseTransformDirection(blade.forward));
     Follow();TickImpactVfx(.12f);freeze=.9f;
    }else if(scenario=="gale-strike"||scenario=="gale-side"||armor){
     RequestGaleSkill();GaleQAContact(target,armor);
     if(scenario=="gale-side"){
      var p=hero.position;cam.transform.position=p+new V(-2.5f,1.4f,-2.2f);cam.transform.LookAt(p+V.up*.73f+hero.forward*.38f);
     }
    }else throw new InvalidOperationException("unknown wind-step scenario");
   }else if(scenario.StartsWith("crawler-",StringComparison.Ordinal)){
    life.quarryReady=0;trial=0;EnterQuarry();time=0;immune=0;hurt=0;
    PreviewAssert(naturalMine&&InQuarry&&quarryEnemies.Length==2,"crawler original room unavailable");
    var target=quarryEnemies[0];
    PreviewAssert(target.crawlerRig!=null&&target.bossRig==null&&target.hp==FieldMobHealth&&!target.Heavy&&target.kind==1,"crawler model missing or incorrectly classified as Boss");
    var skin=target.crawlerRig.surface;
    PreviewAssert(skin!=null&&skin.sharedMesh!=null&&target.crawlerRig.key=="astra-jade"&&skin.bones.Length==30&&skin.sharedMesh.vertexCount==40380,"actual crawler native skin invalid");
    if(scenario=="crawler-legacy"){
     DestroyMineObject(target.obj);target=QuarryEnemy(1,-1.2f,0,false,true);quarryEnemies[0]=target;
     PreviewAssert(target.crawlerRig==null&&target.hp==FieldMobHealth,"original comparison mesh not present");
    }
    // Preserve the three-HP wounded fixture for the original sword's kill checks.
    if(scenario.StartsWith("crawler-air-")||scenario.StartsWith("crawler-pursuit-")||scenario=="crawler-launch-expiry"||
       scenario=="crawler-hit-react"||scenario=="crawler-collapse"||scenario=="crawler-fade"||scenario=="crawler-dodge")target.hp=3;
    V p=target.obj.position;V approach=NaturalEncounterPoint(p+new V(.65f,0,-1.85f));
    V away=Flat(p-approach);hero.SetPositionAndRotation(approach,Quaternion.LookRotation(away));
    target.obj.rotation=Quaternion.LookRotation(away);
    Play(Act.Guard,0);Sample(0,1);
    target.cool=99;
    if(scenario=="crawler-air-setup"||scenario=="crawler-air-miss"||scenario=="crawler-air-wall"||scenario=="crawler-pursuit-setup"||scenario=="crawler-launch-expiry"){
     life.weaponRank=1;RefreshWeaponVisual();autoFight=false;attackRequest=0;rollRequest=0;jumpRequest=0;
     foreach(var other in quarryEnemies){other.cool=99;other.recovery=3;}
     if(scenario=="crawler-air-wall"){
      float z=NaturalMineNav.GateOne;hero.SetPositionAndRotation(MineOrigin+new V(0,MineFloor(0,z-.30f),z-.30f),Quaternion.identity);
      target.center=target.obj.position=MineOrigin+new V(0,MineFloor(0,z+1.0f),z+1.0f);
     }else{
      // Start in the tighter aerial melee reach; the original counter fixture
      // is deliberately outside this range. Negative facing test uses same spot.
      V near=NaturalEncounterPoint(p+new V(.35f,0,-1.23f));
      V facing=Flat(p-near);
      hero.SetPositionAndRotation(near,Quaternion.LookRotation(scenario=="crawler-air-miss"?-facing:facing));
     }
     if(scenario=="crawler-launch-expiry"){
      // The real second strike does not interrupt an already committed tell.
      int old=swingId;impacts=2;swingId++;target.windup=.55f;Sweep();
      PreviewAssert(!target.crawlerLaunch&&target.windup>.54f,"committed strike was interrupted");
      target.windup=0;target.cool=99;target.recovery=0;target.hp=3;target.last=old;
      swingId++;Sweep();PreviewAssert(target.crawlerLaunch&&target.hp==2,"uncommitted second strike did not launch");
      for(int i=0;i<40;i++)Enemies(.025f);
      PreviewAssert(!target.crawlerLaunch&&target.air==0&&target.hp==2,"launch did not expire on landing");
      Debug.Log("CRAWLER_LAUNCH_EXPIRY_PASS");
     }else if(scenario!="crawler-air-setup"&&scenario!="crawler-pursuit-setup"){
      RequestJump(.23f);for(int i=0;i<10;i++)Tick(.025f,Vector2.zero,false,true);
      Strike();for(int i=0;i<8;i++)Tick(.025f,Vector2.zero,false,true);
      PreviewAssert(airStrikeHit&&target.hp==3&&target.last!=swingId,"aerial miss/wall damaged target");
      Debug.Log("CRAWLER_AIR_NO_HIT_PASS "+scenario);
     }
    }else if(scenario=="crawler-gait"){
     var r=target.crawlerRig;r.Reset();var joint=r.joints["leg_L0_upper"];
     var original=joint.localRotation;PoseCrawler(target,p-V.right*.10f,.06f,0);
     PreviewAssert(Quaternion.Angle(original,joint.localRotation)>3,"actual limb did not articulate");
     Debug.Log("CRAWLER_GAIT_PASS six independent articulated pairs");
    }else if(scenario=="crawler-hit-react"||scenario=="crawler-collapse"||scenario=="crawler-fade"){
     life.weaponRank=1;RefreshWeaponVisual();
     foreach(var other in quarryEnemies)other.cool=99;
     Play(Act.Combo,0);current.t=7.5f/30f;Sample(0,1);
     impacts=1;swingId++;Sweep();
     PreviewAssert(target.hp==2&&target.lastDamage==1&&target.flash>.48f,"real first hit should land one original damage");
     var r=target.crawlerRig;var chest=r.joints["chest"];PoseCrawler(target,p,.01f,0);
     PreviewAssert(Quaternion.Angle(Quaternion.identity,chest.localRotation)>12,"actual torso recoil missing");
     if(scenario!="crawler-hit-react"){
      impacts=3;swingId++;Sweep();PreviewAssert(target.hp==0&&target.death>.67f&&target.lastDamage==2,"original finisher damage/death timing");
      Quaternion yaw=target.obj.rotation;float dt=scenario=="crawler-fade"?.56f:.36f;
      Enemies(dt);TickImpactVfx(dt);
      PreviewAssert(target.death>0&&target.obj.gameObject.activeSelf&&Quaternion.Angle(yaw,target.obj.rotation)<.1f&&V.Distance(target.obj.localScale,target.baseScale)<.001f,"collapsed real crawler must retain volume/no cartoon spin");
      PreviewAssert(Quaternion.Angle(Quaternion.identity,r.joints["leg_L0_lower"].localRotation)>26,"articulated defeat leg fold missing");
      var block=new MaterialPropertyBlock();r.surface.GetPropertyBlock(block);float fadeValue=block.GetFloat(deathFadeId);
      PreviewAssert(scenario=="crawler-fade"?fadeValue>.2f:fadeValue<.001f,"late fade stage incorrect");
      Debug.Log("CRAWLER_DEFEAT_POSE_PASS "+scenario+" fade="+fadeValue);
     }else Debug.Log("CRAWLER_RECOIL_PASS original hp=2");
     Follow();TickImpactVfx(.04f);freeze=.9f;
    }else if(scenario=="crawler-windup"||scenario=="crawler-strike"||scenario=="crawler-dodge"){
     target.cool=0;Threat(target,.01f);
     PreviewAssert(target.windup>.77f&&target.warning!=null&&target.warning.gameObject.activeSelf&&hp==100,"crawler warning must precede damage");
     V committed=target.aim;Threat(target,.52f);PoseCrawler(target,p,.01f,0);
     var r=target.crawlerRig;
     PreviewAssert(target.windup>0&&hp==100&&Quaternion.Angle(Quaternion.identity,r.joints["jaw_L"].localRotation)>15,"jaw warning pose or damage timing failed");
     if(scenario!="crawler-windup"){
      if(scenario=="crawler-dodge"){Play(Act.Roll,0);current.t=.20f;Sample(0,1);}
      Threat(target,.28f);PoseCrawler(target,p,.01f,0);
      PreviewAssert(target.windup<=0&&target.crawlerStrike>.17f&&!target.warning.gameObject.activeSelf&&V.Distance(target.aim,committed)<.001f,"actual committed strike didn't resolve");
      if(scenario=="crawler-dodge"){
       PreviewAssert(hp==100&&target.exposed&&counterTarget==target&&CounterReady(Vector2.zero),"existing perfect dodge and counter window broken");
       PreviewAssert(!CounterReady(Vector2.right),"moving input must not advertise counter");
       var prior=hero.position;hero.position=prior+V.back*8;
       PreviewAssert(!CounterReady(Vector2.zero),"out-of-range target advertised counter");hero.position=prior;
       float remaining=counterTime;counterTime=0;
       PreviewAssert(!CounterReady(Vector2.zero),"expired window advertised counter");counterTime=remaining;
       float gate=NaturalMineNav.GateOne;V oldTarget=target.obj.position;
       hero.position=MineOrigin+new V(0,MineFloor(0,gate-.30f),gate-.30f);
       target.obj.position=MineOrigin+new V(0,MineFloor(0,gate+1.1f),gate+1.1f);
       PreviewAssert(!CounterReady(Vector2.zero),"closed gate must not advertise counter");
       hero.position=prior;target.obj.position=oldTarget;
       life.weaponRank=1;RefreshWeaponVisual();autoFight=false;attackRequest=0;rollRequest=0;jumpRequest=0;
       foreach(var other in quarryEnemies)other.cool=99;
       Debug.Log("CRAWLER_COUNTER_READY_PASS range axis expiry");
      }
      else PreviewAssert(hp==93&&target.recovery>.8f,"normal crawler strike must deal original seven HP; hp="+hp+" recovery="+target.recovery+" immune="+immune);
      Debug.Log("CRAWLER_CONTACT_PASS "+scenario+" hp="+hp);
     }
    }else if(target.crawlerRig!=null)PoseCrawler(target,p,.01f,0);
    Follow();fade=0;
    if(scenario=="crawler-detail"){cam.transform.position=p+new V(-1.46f,1.2f,-1.8f);cam.transform.LookAt(p+V.up*.40f);}
    if(scenario=="crawler-legacy"||scenario=="crawler-idle"||scenario=="crawler-gait"||scenario=="crawler-hit-react"||scenario=="crawler-collapse"||scenario=="crawler-fade"){
     // A controlled in-engine matching close-up, not a Blender render.
     cam.transform.position=p+new V(1.75f,1.45f,-2.45f);cam.transform.LookAt(p+V.up*.40f);
    }
    Debug.Log("CRAWLER_NATIVE_FRAME "+scenario);
   }else if(scenario=="dwarf"||scenario=="beast"||scenario=="beast-impact"||scenario=="beast-air-armor"){
    life.quarryReady=0;trial=0;EnterQuarry();
    PreviewAssert(naturalMine&&InQuarry,"natural mine fallback detected");
    int stage=scenario=="dwarf"?2:3;LoadQuarryRoom(stage);
    if(firstGate!=null)firstGate.gameObject.SetActive(false);
    if(stage==3&&secondGate!=null)secondGate.gameObject.SetActive(false);
    var boss=quarryEnemies[stage==2?2:0];
    PreviewAssert(boss.bossRig!=null&&boss.bossRig.beast==(stage==3),"old Boss fallback detected");
    var skin=boss.bossRig.surface;
    PreviewAssert(skin!=null&&skin.sharedMesh!=null&&skin.enabled&&skin.gameObject.activeInHierarchy&&skin.bones.Length==(stage==3?18:16)&&(stage!=3||boss.bossRig.quartz),"Boss skin or bone bindings invalid");
    V target=NaturalEncounterPoint(boss.center+V.back*(stage==2?2.1f:2.8f));
    hero.SetPositionAndRotation(target,Quaternion.identity);
    Play(Act.Guard,0);Sample(0,1);
    if(scenario=="beast-air-armor"||scenario=="beast-impact")PrepareBeastArmorQA(boss);
    int armorHp=boss.hp;
    if(scenario=="beast-air-armor"){
     hero.SetPositionAndRotation(NaturalEncounterPoint(boss.center+V.back*1.35f),Quaternion.identity);autoFight=false;life.weaponRank=1;RefreshWeaponVisual();
     RequestJump(.23f);for(int i=0;i<10;i++)Tick(.025f,Vector2.zero,false,true);
     Strike();for(int i=0;i<8;i++)Tick(.025f,Vector2.zero,false,true);
     PreviewAssert(airStrikeHit&&boss.last==swingId&&boss.hp==armorHp&&step==0&&guardianCracks==0,"aerial strike bypassed armor or failed to contact");Follow();TickImpactVfx(.025f);
     Debug.Log("AIR_ARMOR_PASS");
    }else if(scenario=="beast-impact"){
     hero.SetPositionAndRotation(NaturalEncounterPoint(boss.center+V.back*1.10f),Quaternion.identity);
     Play(Act.Combo,0);current.t=7.5f/30f;Sample(0,1);
     impacts=1;swingId++;Sweep();
     PreviewAssert(boss.hp==armorHp&&boss.last==swingId&&boss.lastDamage==0,"armored contact should block HP damage");
     Follow();TickImpactVfx(.04f);
     PreviewAssert(impactRenderer!=null&&impactRenderer.enabled,"armored contact FX did not emit");
    }else{
     if(stage==2){DwarfBegin(boss,1,0);DwarfThreat(boss,.25f);}
     else{GuardianTick(boss,.9f);GuardianTick(boss,.34f);}
     Follow();
    }
   }else if(scenario=="tide-skill"||scenario=="tide-trained"||scenario=="tide-charge"||scenario=="tide-interrupted"||scenario=="tide-upgraded"||scenario=="tide-pose-contact"||scenario=="tide-pose-wave"||scenario=="tide-pose-recover"){
    // Actual engine test: set up an isolated mine victim, then route a real
    // skill request through the existing hero action/animation graph. This is
    // a controlled acceptance scene, not a claim of an ordinary playthrough.
    bool trained=scenario=="tide-trained";
    if(trained)PreviewAssert(life.tideRank==1&&life.weaponRank==1&&Math.Abs(state.cash-45)<.001f,"training purchase did not persist in guest state");
    else if(scenario=="tide-upgraded")PreviewAssert(life.tideRank==0&&life.weaponRank==1&&Math.Abs(state.cash-(data.startCash+2*data.deliveryPay-20))<.001f,"actual rank-one purchase not retained before cast");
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
    for(int n=0;n<40&&current.t<.32f;n++)Tick(1/60f,Vector2.zero,false,true);
    PreviewAssert(tideSpectacle!=null&&tideSpectacle.renderer.enabled&&tideSpectacle.VertexCount>100,"visible layered tide gathering missing");PreviewAssert(act==Act.TideSkill&&tideSkill.Casting&&!tideSkill.Released&&target.hp==initial&&tideRenderer!=null&&tideRenderer.enabled,"actual blade-bound charge must precede damage");
    PreviewAssert(V.Dot(hero.up,blade.forward)>.55f&&V.Dot(hero.right,blade.forward)>.20f,"authored high-right gathering sword direction");
    Debug.Log("TIDE_INDEPENDENT_POSE charge sword="+hero.InverseTransformDirection(blade.forward)+" leftFoot="+hero.InverseTransformPoint(galeFootL.position)+" rightFoot="+hero.InverseTransformPoint(galeFootR.position));
    if(scenario=="tide-pose-contact"||scenario=="tide-pose-wave"||scenario=="tide-pose-recover"){
     for(int n=0;n<45&&current.t<TideSkillRules.Contact;n++)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(tideSkill.Released&&V.Dot(hero.right,blade.forward)<-.55f,"actual leftward blade release must coincide with real travelling wave");
     Debug.Log("TIDE_INDEPENDENT_POSE release sword="+hero.InverseTransformDirection(blade.forward)+" t="+current.t+" position="+hero.position);
     if(scenario=="tide-pose-wave"||scenario=="tide-pose-recover"){
      float aimTime=scenario=="tide-pose-wave"?.65f:.82f;
      for(int n=0;n<40&&current.t<aimTime;n++)Tick(1/60f,Vector2.zero,false,true);
      PreviewAssert(act==Act.TideSkill&&current.t>=aimTime&&tideSkill.Distance>1.5f&&tideGroundWake!=null&&tideGroundWake.renderer.enabled&&tideGroundWake.VertexCount>100,"detached traversed wake missing");
      Debug.Log("TIDE_WORLD_WAKE "+scenario+" actualDistance="+tideSkill.Distance+" visualTail="+tideWakeLeft+" activeDamage="+tideSkill.WaveActive+" heroDistance="+V.Distance(hero.position,tideOrigin));
     }
    }else if(scenario=="tide-interrupted"){
     Injure(false,7);
     PreviewAssert((tideSpectacle==null||!tideSpectacle.renderer.enabled)&&!tideRenderer.enabled&&!tideSkill.Casting&&!tideSkill.Released,"interrupted charge cleanup failed");
     for(int n=0;n<50;n++)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(target.hp==initial&&!tideSkill.WaveActive&&!tideRenderer.enabled&&tideCooldown>0,"interruption must not launch or refund the wave");
     Debug.Log("TIDE_CHARGE_INTERRUPTION_PASS");
    }else if(scenario!="tide-charge"){
     for(int n=0;n<90&&target.hp==initial;n++)Tick(1/60f,Vector2.zero,false,true);
     PreviewAssert(target.hp==Math.Max(0,initial-TideSkillRules.Damage(life.weaponRank,target.exposed,false))&&tideSkill.Released,"actual skill damage/time failed");
     PreviewAssert(tideSpectacle!=null&&tideSpectacle.renderer.enabled&&tideSpectacle.VertexCount>100,"visible layered tide crest missing");PreviewAssert(tideRenderer!=null&&tideRenderer.enabled,"actual blade wave was not rendered");
     if(scenario=="tide-upgraded"){
      PreviewAssert(initial==FieldMobHealth&&target.hp==initial-3&&target.lastDamage==3,"upgraded wave damage");
      Debug.Log( $"PROGRESSION_COMBAT_UPGRADED_PASS initial={initial} remaining={target.hp} damage=3");
     }else if(scenario=="tide-skill"){
      PreviewAssert(initial==FieldMobHealth&&target.hp==initial-2&&target.lastDamage==2,"baseline wave damage");
      Debug.Log( $"PROGRESSION_COMBAT_BASE_PASS initial={initial} remaining={target.hp} damage=2");
     }
    }
    Follow();TickImpactVfx(.04f);freeze=.9f; // Hold the real requested frame for screenshot.
    if(scenario!="tide-pose-contact"&&scenario!="tide-pose-wave"&&scenario!="tide-pose-recover")PreviewAssert(scenario=="tide-charge"||scenario=="tide-interrupted"?(skillImpactSpectacle==null||!skillImpactSpectacle.renderer.enabled):(skillImpactSpectacle!=null&&skillImpactSpectacle.renderer.enabled),"actual tide hit-only elemental impact");
   }else if(scenario=="progression-gear"){
    // Deterministic isolated gear fixture; normal guest income is separately
    // tested without invoking this QA command, through actual town actions.
    state.cash=data.startCash+2*data.deliveryPay;life.weaponRank=0;life.tideRank=0;RefreshWeaponVisual();
    location=Place("gear");hero.position=At(location.x+1.8f,location.z);page=5;Follow();
   }else if(scenario=="progression-gear-check"){
    PreviewAssert(life.weaponRank==1&&renderedWeaponRank==1&&Math.Abs(state.cash-(data.startCash+2*data.deliveryPay-20))<.001f,"actual UI purchase not exact");
    location=Place("gear");page=5;Debug.Log("PROGRESSION_GEAR_UI_PASS");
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
#if UNITY_EDITOR
    throw new InvalidOperationException("duel-test is reserved for the actual WebGL acceptance build");
#else
    QuarryQA();
#endif
   }else throw new InvalidOperationException("unknown scenario");
   Debug.Log("SKYPORT_LOCAL_QA_OK "+scenario);
  }catch(Exception e){Debug.LogError("SKYPORT_LOCAL_QA_FAIL "+scenario+" "+e.Message);}
 }
}
#endif
