using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
public partial class Pass{
 Mob qaBeast;
 V qaBeastLoadL,qaBeastLoadR,qaBeastStart;
 int qaBeastPattern;
 float qaBeastMaxForeLift;
 V BeastPaw(Mob m,string side)=>m.bossRig.root.InverseTransformPoint(m.bossRig.joints["fore_"+side+"_paw"].position);
 V BeastClawTip(Mob m,string side)=>m.bossRig.root.InverseTransformPoint(m.bossRig.joints["fore_"+side+"_paw"].TransformPoint(m.bossRig.PawTipOffset(side)));
 float BeastSupportError(Mob m,string key,float sole){
  V p=m.bossRig.joints[key+"_paw"].position;
  PreviewAssert(MineContactPoint(p,out float floor),"native support paw outside terrain "+key);
  return Abs(p.y-floor-m.bossRig.PawSole(key+"_paw",sole));
 }
 void QuartzPoseWallCheck(Mob m,string phase){
  if(!Below||!m.bossRig.quartz)return;
  var skin=m.bossRig.surface;var baked=new Mesh();skin.BakeMesh(baked);
  int outside=0;var vertices=baked.vertices;
  foreach(var v in vertices){V p=skin.transform.TransformPoint(v)-MineOrigin;
   if(p.z<MineThirdEntry+.08f||!DeepCourse.Surface(p.x,p.z))outside++;
  }
  Destroy(baked);PreviewAssert(outside==0,"actual skinned Quartz vertices outside gallery "+phase+" n="+outside);
  Debug.Log("QUARTZ_SKIN_CLEAR phase="+phase+" vertices="+vertices.Length);
 }
#if UNITY_EDITOR
 const float BeastSampleStep=.0175f;
 Mob qaQuietBeast;
#endif
 void PrepareBeastArmorQA(Mob boss){
  boss.hp=boss.maxHp*7/10;GuardianHealth(boss);
  PreviewAssert(guardianStage==2&&step==0,"expected phase-two shell");
 }
 void BeastMotionFixture(int pattern,bool chain=false,bool quiet=false){
  if(InQuarry)ExitQuarry("Close previous isolated encounter");
  if(CapitalExploring)LeaveCapital();
  life.quarryReady=0;trial=0;hp=100;immune=0;hurt=0;freeze=0;lift=0;velocity=V.zero;orbit=0;Halt();
  EnterQuarry();LoadQuarryRoom(3);
  qaBeast=quarryEnemies[0];qaBeastPattern=pattern;
  PreviewAssert(naturalMine&&qaBeast.bossRig!=null&&qaBeast.bossRig.beast&&qaBeast.bossRig.quartz,"new Quartz native beast rig missing or fallback");
  PreviewAssert(qaBeast.bossRig.surface.bones.Length==18&&step==1,"Quartz skeleton or opening stage");
#if UNITY_EDITOR
  qaQuietBeast=quiet?qaBeast:null;
#endif
  if(pattern==-2)PrepareBeastArmorQA(qaBeast);
  if(pattern==1||chain){
   qaBeast.hp=qaBeast.maxHp/3;GuardianHealth(qaBeast);
   if(pattern==1)chainCooldown=10;
  }
  V aim=V.back;
  if(pattern==-2)aim=Flat(nodes[0].position-qaBeast.center).normalized;
  qaBeast.obj.rotation=Quaternion.LookRotation(-aim);
  float range=pattern==-1?5f:pattern==2?3.4f:pattern==1?2.4f:1.85f;
  V here=pattern==-2?nodes[0].position+aim*.70f:qaBeast.center+aim*range;
  hero.SetPositionAndRotation(NaturalEncounterPoint(here),Quaternion.identity);Play(Act.Guard,0);Sample(0,1);
  previousPlayer=Flat(TrialPosition);
  float dt=.05f;
#if UNITY_EDITOR
  if(quiet)dt=BeastSampleStep;
#endif
  for(int i=0;i<180&&guardianMove==Rules.Move.Wait;i++)GuardianTick(qaBeast,dt);
  qaBeastStart=qaBeast.center;qaBeastMaxForeLift=0;
  PreviewAssert(guardianMove==(pattern<0?Rules.Move.ChargeWarning:pattern==0?Rules.Move.SweepWarning:pattern==2?Rules.Move.Pounce:Rules.Move.SlamWarning),"unexpected actual move "+guardianMove);
  if(pattern<0)PreviewAssert(guardianPillar==(pattern==-2?0:-1),"wrong locked support");
  PreviewAssert(hp==100,"warning dealt damage");
  if(pattern<0){V endpoint=QuarryCenter-MineOrigin+guardianEnd;float radius=qaBeast.bossRig.footprintRadius;
   PreviewAssert(radius>1.5f&&endpoint.z>=MineThirdEntry+radius-.003f&&naturalNav.Surface(endpoint.x,endpoint.z,radius),"full Quartz charge endpoint outside cave");
   Debug.Log("QUARTZ_WALL_CLEARANCE endpoint="+endpoint+" radius="+radius);
  }
 }
 void BeastMotionCamera(){
  Follow();var m=qaBeast;V focus=m.center+V.up*.94f;
  // Search three unobstructed walkable view angles within the same room.
  V front=-m.obj.forward;
  bool found=false;
  foreach(float side in new[]{1.45f,-1.45f,0f}){
   V pos=m.center+front*3.9f+m.obj.right*side+V.up*2.0f;
   if(!MineContactPoint(pos,out _)||Below&&pos.z-MineOrigin.z<MineThirdEntry+.32f)continue;
   bool clear=true;
   for(int i=1;i<9;i++){
    V q=V.Lerp(focus,pos,i/9f);
    if(!MineContactPoint(q,out _)||Below&&q.z-MineOrigin.z<MineThirdEntry+.32f){clear=false;break;}
    for(int j=0;j<2;j++)if(nodes[j]!=null&&nodes[j].gameObject.activeSelf&&Flat(q-nodes[j].position).magnitude<.65f){clear=false;break;}
    if(!clear)break;
   }
   if(!clear)continue;
   cam.transform.position=pos;found=true;break;
  }
  if(found)cam.transform.LookAt(focus); // Otherwise keep the real gameplay camera from Follow.
  fade=0;
 }
 void PreviewQuartzTurn(){
  BeastMotionFixture(-1);
  ClearMarker(ref guardianWarn);
  guardianMove=Rules.Move.Wait;guardianTimer=guardianDuration=10;guardianImpact=0;qaBeast.exposed=false;
  qaBeast.obj.rotation=Quaternion.identity;beastVisualFrame=beastNeutral;ResetQuartzStance();
  var root=qaBeast.bossRig.root;var rawLast=new V[4];var solvedLast=new V[4];var groundedLast=new bool[4];
  float raw=0,solved=0,maxGap=0,turn=0;int samples=0,lifted=0;
  Quaternion last=root.rotation;
  for(int k=0;k<121;k++){
   float yaw=k*1.15f;
   hero.position=NaturalEncounterPoint(qaBeast.center+Quaternion.Euler(0,yaw,0)*V.back*2.7f);
   GuardianPose(qaBeast,Rules.Move.Wait,1f/60);
   turn+=Quaternion.Angle(last,root.rotation);last=root.rotation;
   PreviewAssert(quartzStanceActive,"Quartz turn plant did not activate");
   for(int i=0;i<4;i++){
    V actual=qaBeast.bossRig.joints[quartzPaws[i]+"_paw"].position;
    float gap=BeastSupportError(qaBeast,quartzPaws[i],i<2?.290f:.332f);
    bool grounded=quartzStepPair<0||QuartzPair(i)!=quartzStepPair;
    if(grounded){
     maxGap=Max(maxGap,gap);
     if(k>0&&groundedLast[i]){
      raw+=QuartzFlatDelta(rawLast[i],quartzDesired[i]);solved+=QuartzFlatDelta(solvedLast[i],actual);samples++;
     }
    }else if(gap>.045f)lifted++;
    groundedLast[i]=grounded;rawLast[i]=quartzDesired[i];solvedLast[i]=actual;
   }
   if(k%40==0)QuartzPoseWallCheck(qaBeast,"turn-"+k);
  }
  Debug.Log(System.FormattableString.Invariant($"QUARTZ_TURN_PLANT turn={turn:F2} samples={samples} rawSlip={raw:F3} solvedSlip={solved:F3} maxGap={maxGap:F3} liftFrames={lifted}"));
  PreviewAssert(turn>80&&samples>100&&lifted>12,"Quartz turn sample/visible alternating steps not exercised");
  PreviewAssert(raw>1&&solved<raw*.80f,"World-space planted paw slip not reduced");
  PreviewAssert(maxGap<.14f,"Grounded paw height error during turning");
  PreviewAssert(hp==100&&guardianMove==Rules.Move.Wait,"Visual turning changed original gameplay state");
  BeastMotionCamera();
 }
#if UNITY_EDITOR
 // SkyportFastPreview calls LocalPreviewQA once per PNG, in arbitrary order.
 // Advance the real fight to a pose or state transition, never a prior capture.
 void SampleBeastMotion(string move,int pattern,string phase){
  bool chain=move=="chain"||move=="combo";
  PreviewAssert(chain||move=="charge"||move=="support"||move=="sweep"||move=="slam"||move=="pounce","unknown beast sample "+move);
  BeastMotionFixture(pattern,chain,true);
  if(pattern==-2)hero.position=NaturalEncounterPoint(QuarryCenter+new V(4,0,4));
  if(chain)hero.position=NaturalEncounterPoint(qaBeast.center+V.back*4.5f);
  int frames=0;
  void Until(System.Func<bool> atPose){
   while(!atPose()){
    PreviewAssert(frames<240,"missed beast sample "+move+"-"+phase+" at "+guardianMove);
    GuardianTick(qaBeast,BeastSampleStep);frames++;
   }
  }
  bool Loaded()=>pattern==2?guardianTimer<=.42f:guardianTimer<=guardianDuration*.38f;
  void Contact(){
   if(pattern==-2){
    Until(()=>guardianMove==Rules.Move.Recovery);
    PreviewAssert(qaBeast.exposed&&step==1&&!nodes[0].gameObject.activeSelf&&nodes[1].gameObject.activeSelf&&hp==100,"support break missing");
   }else if(pattern==-1){
    Until(()=>guardianHit);
    PreviewAssert(hp==82&&beastChargeTravel>.5f,"charge missed the hero");
   }else{
    Until(()=>guardianImpact>0);
    PreviewAssert(hp==(chain||pattern==1?100:85),"unexpected paw contact damage "+hp);
    if(pattern==1)PreviewAssert(guardianMove==Rules.Move.Shock&&waveRadius==0,"missing shock launch");
    if(chain)PreviewAssert(guardianCombo==2&&guardianLastClaw==0&&guardianClaw==1,"missing first claw");
   }
  }
  if(phase=="load")Until(Loaded);
  else if(phase=="run"&&pattern<0)Until(()=>guardianMove==Rules.Move.Charge&&beastChargeTravel>=1.1f);
  else if(phase=="air"&&pattern==2)Until(()=>guardianMove==Rules.Move.Pounce&&guardianTimer<=.42f*.58f);
  else{
   Contact();
   if(chain&&phase!="contact"){
    Until(()=>guardianCombo==2&&Loaded());
    if(phase!="load2"){
     Until(()=>guardianMove==Rules.Move.Recovery);
     PreviewAssert(guardianLastClaw==1&&guardianImpact>0&&hp==100,"missing second claw");
    }
   }
   if(phase=="recover"){
    float elapsed=pattern==-2?.58f:pattern==-1?.14f:.21f;
    Until(()=>guardianMove==Rules.Move.Recovery&&guardianDuration-guardianTimer>=elapsed);
    PreviewAssert(hp==(pattern==-2||chain?100:pattern==-1?82:pattern==1?80:85),"unexpected recovery damage "+hp);
   }else if(phase=="wave"&&pattern==1){
    Until(()=>guardianMove==Rules.Move.Shock&&waveRadius>=Rules.ShockRange*.5f);
    PreviewAssert(hp==80,"wave contact missing");
   }else PreviewAssert(phase=="contact"||chain&&(phase=="load2"||phase=="contact2"),"unknown beast sample phase "+phase);
  }
  PreviewAssert(qaQuietBeast==qaBeast&&(guardianWarn==null||!guardianWarn.GetComponent<Renderer>().enabled)&&
   (beastSpectacle==null||!beastSpectacle.renderer.enabled),"sample effects still visible");
  QuartzPoseWallCheck(qaBeast,move+"-"+phase);BeastMotionCamera();
  Debug.Log("BEAST_NATIVE_SAMPLE "+move+" "+phase+" steps="+frames+" move="+guardianMove+" hp="+hp);
 }
#endif
 void PreviewBeastMotion(string scenario){
  if(scenario=="beast-motion-turn-measure"){PreviewQuartzTurn();return;}
  string[] parts=scenario.Split('-');string move=parts[2],phase=parts[3];
  int pattern=move=="charge"?-1:move=="support"?-2:move=="slam"?1:move=="pounce"?2:0;
  if(phase=="sample"){
#if UNITY_EDITOR
   PreviewAssert(parts.Length==5,"expected beast-motion-<move>-sample-<phase>");
   SampleBeastMotion(move,pattern,parts[4]);
#else
   PreviewAssert(false,"beast samples require the editor");
#endif
   return;
  }
  if(phase=="load"){
   BeastMotionFixture(pattern);
   GuardianTick(qaBeast,pattern==2?guardianDuration-.42f:guardianDuration*.62f);
   qaBeastLoadL=BeastPaw(qaBeast,"L");qaBeastLoadR=BeastPaw(qaBeast,"R");
   PreviewAssert(hp==100&&guardianTimer>0&&beastVisualOwner==qaBeast,"actual warning did not preserve damage/visual owner");
   PreviewAssert(guardianWarn.GetComponent<Renderer>().sharedMaterial==beastTelegraphMaterial&&guardianWarn.GetComponent<MeshFilter>().sharedMesh.colors[0].a<.5f,"actual translucent telegraph missing");
   if(pattern<0)PreviewAssert(beastVisualFrame.pelvis.y<-.08f,"charge did not compress");
   else if(pattern==0)PreviewAssert(qaBeastLoadL.y>.53f&&qaBeastLoadL.x>.65f&&qaBeastLoadR.y<.43f,"left claw load/stance absent "+qaBeastLoadL+" "+qaBeastLoadR);
   else if(pattern==2)PreviewAssert(beastVisualFrame.pelvis.y<-.20f,"pounce did not coil");
   else PreviewAssert(qaBeastLoadL.y>.74f&&qaBeastLoadR.y>.74f,"paired raised slam paws absent "+qaBeastLoadL+" "+qaBeastLoadR);
   float support=Max(BeastSupportError(qaBeast,"hind_L",.332f),BeastSupportError(qaBeast,"hind_R",.332f));
   if(pattern==0)support=Max(support,BeastSupportError(qaBeast,"fore_R",.290f));
   if(pattern<0)support=Max(support,Max(BeastSupportError(qaBeast,"fore_L",.290f),BeastSupportError(qaBeast,"fore_R",.290f)));
   PreviewAssert(support<.14f,"native support paws floating "+support);
   Debug.Log("BEAST_NATIVE_SUPPORT "+move+" maxHeightError="+support);
   Debug.Log("BEAST_NATIVE_LOAD "+move+" L="+qaBeastLoadL+" R="+qaBeastLoadR+" hp="+hp);
   QuartzPoseWallCheck(qaBeast,move+"-load");BeastMotionCamera();return;
  }
  if(phase=="legacy"){
   PreviewAssert(qaBeastPattern==pattern&&guardianTimer>0,"missing native comparison state");
   var rig=qaBeast.bossRig;rig.joints["pelvis"].localPosition=beastPelvisRest;
   rig.BeastPose(guardianMove,1-Clamp01(guardianTimer/guardianDuration),guardianImpact,guardianLastStrike,guardianClaw,guardianLastClaw,time,qaBeast.exposed);
   Debug.Log("BEAST_NATIVE_LEGACY "+move+" L="+BeastPaw(qaBeast,"L")+" R="+BeastPaw(qaBeast,"R")+" same state and camera");BeastMotionCamera();return;
  }
  if(phase=="contact"){
   PreviewAssert(qaBeastPattern==pattern&&guardianTimer>0,"missing beast load fixture");
   if(pattern<0){
    if(pattern==-2)hero.position=NaturalEncounterPoint(QuarryCenter+new V(4,0,4));
    GuardianTick(qaBeast,guardianTimer+.001f);
    for(int i=0;i<60&&guardianMove==Rules.Move.Charge;i++){
     GuardianTick(qaBeast,.022f);qaBeastMaxForeLift=Max(qaBeastMaxForeLift,Max(BeastPaw(qaBeast,"L").y,BeastPaw(qaBeast,"R").y));
     PreviewAssert(V.Dot(-qaBeast.obj.forward,guardianDirection)>.999f&&V.Cross(Flat(qaBeast.center-qaBeastStart),guardianDirection).magnitude<.01f,"charge changed heading");
     if(pattern==-1&&hp<100)break;
    }
    PreviewAssert(beastChargeTravel>.5f&&qaBeastMaxForeLift>.38f,"actual charge/gait missing "+beastChargeTravel+" "+qaBeastMaxForeLift);
    if(pattern==-1)PreviewAssert(hp==82,"charge actual damage mismatch "+hp);
    Debug.Log("BEAST_NATIVE_CHARGE "+move+" traveled="+beastChargeTravel+" foreLift="+qaBeastMaxForeLift+" hp="+hp);
   }else{
    for(int i=0;i<60&&guardianImpact<=0&&guardianTimer>0;i++)GuardianTick(qaBeast,Min(.021f,guardianTimer+.001f));
    var left=BeastPaw(qaBeast,"L");var right=BeastPaw(qaBeast,"R");
    PreviewAssert(hp==(pattern==1?100:85)&&guardianImpact>.15f,"actual contact timing/damage mismatch "+hp+" impact="+guardianImpact);
    if(pattern==0)PreviewAssert(left.x<qaBeastLoadL.x-.35f&&left.z<qaBeastLoadL.z-.13f,"claw did not sweep forward/across "+left);
    else{
     V contact=Flat((BeastTip(qaBeast,"L")+BeastTip(qaBeast,"R"))*.5f-QuarryCenter);
     PreviewAssert(V.Distance(contact,impactSite)<.06f,"paired contact outside warning center");
     PreviewAssert(Max(BeastSupportError(qaBeast,"fore_L",.29f),BeastSupportError(qaBeast,"fore_R",.29f))<.14f,"raised paws did not land");
     if(pattern==1)PreviewAssert(guardianMove==Rules.Move.Shock&&waveRadius==0&&left.y<qaBeastLoadL.y-.36f&&right.y<qaBeastLoadR.y-.36f,"slam must launch the wave");
     else PreviewAssert(Flat(qaBeast.center-qaBeastStart).magnitude>1,"pounce travel missing");
    }
    PreviewAssert(beastFxResolved&&beastSpectacle!=null&&beastSpectacle.renderer.enabled&&beastSpectacle.VertexCount>20,"actual strike visual missing");
    Debug.Log("BEAST_NATIVE_CONTACT "+move+" L="+left+" R="+right+" tipL="+BeastClawTip(qaBeast,"L")+" hp="+hp);
   }
   QuartzPoseWallCheck(qaBeast,move+"-contact");BeastMotionCamera();return;
  }
  if(phase=="recover"){
   int before=hp;
   if(pattern<0){
    for(int i=0;i<80&&guardianMove==Rules.Move.Charge;i++)GuardianTick(qaBeast,.025f);
    PreviewAssert(guardianMove==Rules.Move.Recovery&&hp==before,"charge recovery repeated damage or missing");
    if(pattern==-2)PreviewAssert(hp==100&&step==1&&qaBeast.exposed&&!nodes[0].gameObject.activeSelf&&nodes[1].gameObject.activeSelf,"support armor break regressed");
   }else if(pattern==1){
    for(int i=0;i<40&&guardianMove==Rules.Move.Shock;i++)GuardianTick(qaBeast,.02f);
    PreviewAssert(guardianMove==Rules.Move.Recovery&&hp==80&&guardianHit,"wave failed to deal its single hit");
   }else{
    GuardianTick(qaBeast,.09f);PreviewAssert(hp==before&&guardianImpact>0,"paw recovery repeated damage or missing");
   }
   Debug.Log("BEAST_NATIVE_RECOVERY "+move+" hp="+hp+" move="+guardianMove+" armor="+step);
   QuartzPoseWallCheck(qaBeast,move+"-recover");BeastMotionCamera();return;
  }
  if(phase=="mirror"){
   BeastMotionFixture(0,true);
   hero.position=NaturalEncounterPoint(qaBeast.center+V.back*4.5f);
   GuardianTick(qaBeast,guardianTimer+.001f);PreviewAssert(hp==100&&guardianClaw==1&&guardianCombo==2,"left dodge did not lead to opposite claw");
   GuardianTick(qaBeast,guardianDuration*.62f);
   V l=BeastPaw(qaBeast,"L"),r=BeastPaw(qaBeast,"R");
   PreviewAssert(r.x<-.65f&&r.y>.53f&&l.y<.43f,"right claw not distinct "+l+" "+r);
   GuardianTick(qaBeast,guardianTimer+.001f);
   PreviewAssert(guardianMove==Rules.Move.Recovery&&guardianCombo==0&&hp==100,"avoided double claw did not enter recovery");
   Debug.Log("BEAST_NATIVE_CHAIN_PASS left-right avoided hp="+hp);BeastMotionCamera();return;
  }
  // Editor-only: beast-motion-<move>-video-setup-nofx, then ordinary
  // video-step calls. Keep global time and the next fixture unchanged.
  if(phase=="video"){
   bool quiet=false;float dt=.035f;
#if UNITY_EDITOR
   quiet=parts.Length>5&&parts[5]=="nofx";
   if(qaQuietBeast!=null&&qaQuietBeast==qaBeast)dt=BeastSampleStep;
#endif
   if(parts[4]=="setup"){BeastMotionFixture(pattern,false,quiet);BeastMotionCamera();return;}
   PreviewAssert(qaBeast!=null&&qaBeastPattern==pattern,"missing beast video setup");
   var last=guardianMove;GuardianTick(qaBeast,dt);
   if(last!=guardianMove)Debug.Log("BEAST_NATIVE_VIDEO "+last+" -> "+guardianMove+" hp="+hp);
   BeastMotionCamera();return;
  }
 }
}
#endif
