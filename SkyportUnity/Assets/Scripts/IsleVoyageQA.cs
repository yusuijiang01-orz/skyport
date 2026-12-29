#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA) || (UNITY_STANDALONE && DEVELOPMENT_BUILD)
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 static void VoyageAssert(bool ok,string reason){
  if(!ok)throw new System.Exception(reason);
 }
 void QaMove(V target){
  V delta=Flat(target-hero.position);int n=Max(1,CeilToInt(delta.magnitude/.095f));
  for(int i=0;i<n;i++){
   V p=hero.position;TravelBy(delta/n);
   VoyageAssert(Free(hero.position.x,hero.position.z)&&Abs(hero.position.y-p.y)<.19f,"invalid ground step near "+p+" -> "+hero.position);
  }
  VoyageAssert(Flat(hero.position-target).sqrMagnitude<.001f,"blocked at "+hero.position+" en route to "+target);
 }
 // Test driver only. Discover a walkable route over the actual footprints, then
 // feed every step into the regular travel controller, including on the bridges.
 void QaIsleWalkTo(V target){
  V start=hero.position;
  int id=CurrentIsle;
  VoyageAssert(id>=0,"walk outside island "+start);
  V center=IsleWorld.Center(id);float limit=IsleWorld.Radius(id)*IsleWorld.Edge+.1f;
  const int n=181;const float size=.25f;
  // Center the search on the island, including trips between opposite landings.
  int ix=n/2+RoundToInt((start.x-center.x)/size),iz=n/2+RoundToInt((start.z-center.z)/size);
  int origin=ix+n*iz;
  V Cell(int index)=>start+new V((index%n-ix)*size,0,(index/n-iz)*size);
  int[] queue=new int[n*n],previous=new int[n*n];
  int head=0,tail=1,goal=-1;
  queue[0]=origin;previous[origin]=-1;
  while(head<tail){
   int index=queue[head++];V p=Cell(index);
   if(Flat(target-p).sqrMagnitude<.042f){goal=index;break;}
   void Visit(int next){
    if(previous[next]!=0)return;
    V b=Cell(next);
    if(Flat(b-center).sqrMagnitude>limit*limit||!Free(b.x,b.z)||!Free((p.x+b.x)*.5f,(p.z+b.z)*.5f))return;
    previous[next]=index+1;queue[tail++]=next;
   }
   if(index%n!=0)Visit(index-1);if(index%n<n-1)Visit(index+1);
   if(index>=n)Visit(index-n);if(index<previous.Length-n)Visit(index+n);
  }
  VoyageAssert(goal>=0,"no walkable approach on "+id+" from "+start+" to "+target);
  int count=0;
  while(goal!=origin){queue[count++]=goal;goal=previous[goal]-1;}
  while(count>0)QaMove(Cell(queue[--count]));
  QaMove(target);
 }
 void QaAcross(int destination){
  for(int hop=0;CurrentIsle!=destination&&hop<16;hop++){
   int start=CurrentIsle,next=FirstBridge(start,destination);
   VoyageAssert(next>=0&&next!=start,"missing crossing from "+start+" to "+destination);
   foreach(var link in IsleWorld.links){
    bool forward=link.from==start&&link.to==next;
    if(!forward&&(link.from!=next||link.to!=start))continue;
    QaIsleWalkTo(forward?link.start:link.end);
    QaMove(forward?link.end:link.start);
    break;
   }
   VoyageAssert(CurrentIsle==next,"missed destination "+next);
  }
 }
 void QaCheckpoint(){
  V p=hero.position;int ledger=state.isleLedger;
  CaptureTravelCheckpoint();
  var read=JsonUtility.FromJson<Save>(JsonUtility.ToJson(state));
  state.checkpoint=read.checkpoint;state.isleLedger=read.isleLedger;
  SetCheckpointPose(At(0,-53),0,0);
  VoyageAssert(RestoreTravelCheckpoint()&&V.Distance(p,hero.position)<.02f&&state.isleLedger==ledger,"island save round trip "+p);
 }
 void QaAnchor(){
  if(InQuarry)ExitQuarry("");
  if(CapitalExploring)LeaveCapital();
  ferryDuration=0;lift=0;time=0;orbit=90;page=0;cameraPitch=terrainLift=0;state.isleLedger=0;
  SetCheckpointPose(At(12,-31),90,90);QaMove(IsleWorld.Port(-1));
  skyFerry.gameObject.SetActive(true);skyFerry.SetPositionAndRotation(Berth(-1),Quaternion.Euler(0,90,0));
  fade=0;UpdateCityView();TownTime();Follow();
 }
 void QaArrive(int id){
  VoyageAssert(Depart(id),"cannot depart to "+id+" from "+hero.position);
  for(int i=0;i<220&&FerryAloft;i++)FerryStep(.06f);
  VoyageAssert(!FerryAloft&&CurrentIsle==id&&AtMooring,"cannot arrive at "+id);
  fade=0;TownTime();Follow();
 }
 void QaExpedition(){
  QaAnchor();
  float balance=state.cash;
  // Test quitting in mid-air. A save may never contain an airborne position.
  VoyageAssert(Depart(0),"first departure");FerryStep(ferryDuration*.45f);
  CaptureTravelCheckpoint();
  state.checkpoint=JsonUtility.FromJson<TravelCheckpoint>(JsonUtility.ToJson(state.checkpoint));
  ferryDuration=0;
  VoyageAssert(RestoreTravelCheckpoint()&&V.Distance(hero.position,IsleWorld.Port(-1))<.02f,"airborne quit stranded the player");
  for(int group=0;group<3;group++){
   int hub=group*4;QaArrive(hub);QaCheckpoint();
   for(int id=hub;id<hub+4;id++){
    QaAcross(id);
    QaIsleWalkTo(IsleWorld.Npc(id)-V.forward*1.4f);PreviewIslandTask(id);
    QaCheckpoint();
   }
   QaAcross(hub);QaIsleWalkTo(IsleWorld.Npc(hub)-V.forward*1.4f);PreviewIslandReport(hub);
   QaIsleWalkTo(IsleWorld.Port(hub));QaCheckpoint();
  }
  QaArrive(-1);QaCheckpoint();
  VoyageAssert(state.isleLedger==0x7ffffff&&state.cash==balance,"journey record or balance");
  // Test every span in both directions, including shortcuts and the land route.
  foreach(var link in IsleWorld.links){
   SetCheckpointPose(At(link.start.x,link.start.z),0,0);
   QaMove(link.end);QaCheckpoint();QaMove(link.start);
   V edge=link.Deck(.5f)+link.side*1.98f;
   VoyageAssert(!Free(edge.x,edge.z),"missing rail "+link.from+" / "+link.to);
  }
  var road=IsleWorld.links[0];
  QaMoveToTerrace(road);
  Debug.Log("ISLAND_EXPEDITION_PASS islands=12 crossings="+IsleWorld.links.Length+" double=true flightQuit=true ledger="+state.isleLedger+" cash="+balance);
 }
 void QaMoveToTerrace(IsleWorld.Crossing link){
  SetCheckpointPose(At(TurnX,BalconyZ),0,0);
  QaMove(link.start);QaMove(link.end);QaMove(link.start);
  QaMove(At(TurnX,BalconyZ));QaMove(At(TurnX,TurnZ));QaMove(IsleWorld.Port(-1));
  skyFerry.gameObject.SetActive(true);skyFerry.SetPositionAndRotation(Berth(-1),Quaternion.Euler(0,90,0));
  orbit=-90;fade=0;page=0;UpdateCityView();TownTime();Follow();
 }
 void PreviewVoyage(string scenario){
  if(scenario=="world-loop"){QaExpedition();return;}
  QaAnchor();
  if(scenario=="world-dock")return;
  if(scenario=="world-map"){OpenAtlas();return;}
  if(scenario=="world-flight"){
   VoyageAssert(Depart(0),"flight QA");FerryStep(ferryDuration*.44f);TownTime();return;
  }
  bool dark=scenario.EndsWith("-night",System.StringComparison.Ordinal);
  string view=dark?scenario.Substring(0,scenario.Length-6):scenario;
  if(int.TryParse(view.Substring(6),out int spot)&&spot>=0&&spot<12){
   QaArrive(spot/4*4);QaAcross(spot);
   QaIsleWalkTo(IsleWorld.Point(spot,0,-IsleWorld.Radius(spot)*.275f));
   orbit=spot%2==1?27:-33;hero.rotation=View;
   time=dark?data.daySeconds*.5f:0;TownTime();Follow();return;
  }
  scenario=view;
  int id=scenario=="world-north"?8:scenario=="world-south"?4:0;
  QaArrive(id);
  if(dark){time=data.daySeconds*.5f;TownTime();Follow();}
  if(scenario=="world-task"||scenario=="world-resident"){
   QaIsleWalkTo(IsleWorld.Npc(id)+new V(-1.24f,0,-1.25f));hero.rotation=Quaternion.Euler(0,45,0);TownTime();Follow();
   if(scenario=="world-task"){VoyageAssert(IslandJournalAction(true,id),"resident QA");Follow();}
  }else if(scenario=="world-bridge"){
   var link=IsleWorld.links[2];QaIsleWalkTo(link.start);QaMove(link.Deck(.45f));
   orbit=Quaternion.LookRotation(link.axis).eulerAngles.y;hero.rotation=View;TownTime();Follow();
  }else if(scenario!="world-north"&&scenario!="world-south"&&scenario!="world-east")throw new System.ArgumentException(scenario);
 }
#if UNITY_STANDALONE && DEVELOPMENT_BUILD && !UNITY_EDITOR
 System.Collections.IEnumerator IslandNativeQA(){
  string path=System.Environment.GetEnvironmentVariable("SKYPORT_QA_OUTPUT");
  if(string.IsNullOrWhiteSpace(path)){Debug.LogError("Missing SKYPORT_QA_OUTPUT");Application.Quit(1);yield break;}
  System.IO.Directory.CreateDirectory(path);
  yield return null;
  foreach(string scenario in new[]{"world-dock","world-flight","world-east","world-resident","world-task","world-bridge","world-south","world-north","world-map","world-loop"}){
   try{SafeControls();PreviewVoyage(scenario);}
   catch(System.Exception e){Debug.LogException(e);Application.Quit(1);yield break;}
   yield return null;yield return new WaitForEndOfFrame();
   var pic=ScreenCapture.CaptureScreenshotAsTexture();
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(path,scenario+".png"),pic.EncodeToPNG());
   Destroy(pic);
  }
  Debug.Log("ISLAND_WORLD_QA_PASS");Application.Quit(0);
 }
#endif
}
#endif
