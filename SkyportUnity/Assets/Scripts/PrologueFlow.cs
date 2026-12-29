using UnityEngine;
using System.Collections.Generic;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Intro-only motion is isolated from the economy, quest flags and normal
 // scene checkpoints. Only a genuinely new save gets introPending=true.
 enum PrologueStage { None, Shop, Voyage, Confrontation, Chase, Welcome }
 PrologueStage prologueStage;
 bool PrologueActive=>prologueStage!=PrologueStage.None;
 float prologueElapsed,prologueOldFov,prologueOldFar,prologueOldNear,prologueOldFogDensity;
 bool prologueOldFog,prologueOldCloud;
 Color prologueOldBackground;
 CameraClearFlags prologueOldClear;
 V prologueShipFrom,prologueEscapeStart;
 Transform prologueCreditorRoot;
 readonly List<V> prologueTrail=new();
 readonly Transform[] prologuePursuers=new Transform[2];
 sealed class DockActor {
  public CapitalImportedActor model;
  public Transform shoulder,elbow,hand,thigh,knee,foot,chest;
  public Mesh collar;
  public SkinnedMeshRenderer[] casters;
  public Local fallback;
  public bool spoke;
 }
 readonly DockActor[] dockActors=new DockActor[2];
 readonly V[] prologueThreatStarts=new V[2];
 V prologueBeatPosition;
 Transform prologueHead,prologueHandL;
 bool prologueInitialHit,prologueCurlReady,prologueBeatLogged,prologueRising;
 int prologueKicks;
 readonly int[] prologuePursuitIndex=new int[2];
 bool prologueCaught,prologueReplay,prologuePursuitReleased;
 int prologueCatchCount;
 float prologueGrace,prologueRetreatTime;
 readonly float[] prologueBlockedTime=new float[2];
 V prologueReturn;
 Quaternion prologueReturnFacing;float prologueReturnOrbit,prologueSavedTime;
 bool CanReplayPrologue=>!PrologueActive&&!state.prologuePending&&Safe&&!InQuarry&&!CapitalExploring&&roomLayout==null&&!aboard;
 const float ShopSeconds=19,VoyageSeconds=22;
 bool BeginPrologue(bool replay=false){
  if(PrologueActive||replay&&!CanReplayPrologue)return false;
  prologueReplay=replay;prologueReturn=hero.position;prologueReturnFacing=hero.rotation;prologueReturnOrbit=orbit;prologueSavedTime=time;
  try{
   BuildPrologueMaterials();
   prologueOldFov=cam.fieldOfView;prologueOldFar=cam.farClipPlane;prologueOldNear=cam.nearClipPlane;
   prologueOldFog=RenderSettings.fog;prologueOldFogDensity=RenderSettings.fogDensity;
   prologueOldBackground=cam.backgroundColor;prologueOldClear=cam.clearFlags;prologueOldCloud=legacyCloudline.enabled;
   Halt();page=0;inspect=false;autoFight=false;ClearCapitalMotion();fade=0;SafeControls();
   prologueStage=PrologueStage.Shop;prologueElapsed=0;
   prologueSet=PrologueSets.Shop(transform,PrologueShopOrigin,prologueShopMaterial,prologueGlowMaterial);
   hero.SetPositionAndRotation(PrologueShopOrigin+new V(-.20f,.02f,.44f),Quaternion.Euler(0,-40,0));
   Debug.Log("PROLOGUE_STAGE shop");
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Hex(0x242b37);cam.farClipPlane=60;cam.nearClipPlane=.04f;RenderSettings.fog=false;
   legacyCloudline.enabled=false;CameraShop(0);
   return true;
  }catch(System.Exception e){Debug.LogWarning("PROLOGUE_START_FAILED "+e.Message);FinishPrologue(false);return false;}
 }
 void RestorePrologueLens(){
  cam.fieldOfView=prologueOldFov;cam.farClipPlane=prologueOldFar;cam.nearClipPlane=prologueOldNear;
  cam.backgroundColor=prologueOldBackground;cam.clearFlags=prologueOldClear;
  RenderSettings.fog=prologueOldFog;RenderSettings.fogDensity=prologueOldFogDensity;legacyCloudline.enabled=prologueOldCloud;
 }
 void CameraShop(float t){
  float u=SmoothStep(0,1,Clamp01(t/13));
  V eye=V.Lerp(new V(2.82f,2.12f,-3.58f),new V(1.35f,1.72f,1.13f),u);
  V look=V.Lerp(new V(-.55f,1.32f,1.48f),new V(-.64f,1.08f,1.57f),u);
  if(t>13){
   float exit=SmoothStep(0,1,Clamp01((t-13)/5));
   eye=V.Lerp(eye,new V(2.9f,2.0f,1.3f),exit);
   look=V.Lerp(look,new V(.1f,1.2f,-3.8f),exit);
  }
  cam.transform.position=PrologueShopOrigin+eye;cam.transform.LookAt(PrologueShopOrigin+look);cam.fieldOfView=Lerp(57,44,u);
 }
 void BeginVoyage(){
  try{
   ClearPrologueSet();RestorePrologueLens();
   var dock=Place("dock");hero.SetPositionAndRotation(dock.point,Quaternion.identity);
   location=dock;orbit=0;page=0;
   if(!EnterCapital()||!capitalFullActive){BeginChase();return;}
   prologueShipFrom=CapitalOrigin+new V(3,37,-229);
   prologueSet=PrologueSets.CargoShip(transform,prologueShipFrom,prologueShipMaterial,prologueGlowMaterial,prologueClothMaterial);
   PrologueCloudBank(prologueSet,prologueShipFrom);
   prologueStage=PrologueStage.Voyage;prologueElapsed=0;fade=0;Debug.Log("PROLOGUE_STAGE voyage");
   CameraVoyage(0);
  }catch(System.Exception e){Debug.LogWarning("PROLOGUE_VOYAGE_FAILED "+e.Message);BeginChase();}
 }
 void CameraVoyage(float t){
  float u=SmoothStep(0,1,Clamp01(t/VoyageSeconds));
  V origin=prologueShipFrom+new V(0,.12f*Sin(t*1.5f),u*34);
  var delta=origin-prologueSet.position;prologueSet.position=origin;
  // Clouds float in world space; only the ship and passenger move together.
  foreach(Transform child in prologueSet)if(child.name.StartsWith("Moving cloudbank"))child.position-=delta*.97f;
  hero.SetPositionAndRotation(origin+new V(.35f,.25f,1.5f),Quaternion.identity);
  float camera=SmoothStep(0,1,Clamp01((t-3)/11));
  cam.transform.position=origin+V.Lerp(new V(20,10,-18),new V(3.7f,4.1f,-5.8f),camera);
  V focus=V.Lerp(origin+new V(0,3.5f,0),CapitalOrigin+new V(0,24,-35),camera);
  cam.transform.LookAt(focus);cam.fieldOfView=Lerp(49,54,camera);
 }
 // Soft folded collar with a brass clasp. Build in metres, then attach to the
 // animated chest with world scale preserved (the FBX bones are in cm).
 Mesh DockCollar(Transform root,Transform chest,Transform neck,bool lead){
  var f=new Form();
  Color cloth=Hex(lead?0x193d58:0x862f40),edge=Hex(lead?0x409c9e:0xcf6650);
  Color trim=Hex(0xe4b364);
  const int sides=28;
  float size=lead?1:.88f;
  void Fold(float x,float z,float h,float drop,Color color){
   int start=f.pts.Count;
   for(int k=0;k<sides;k++){
    float a=2*PI*k/sides,c=Cos(a),s=Sin(a);
    float dip=drop*Pow(Max(0,c),3);
    float ripple=.004f*Sin(5*a)+.007f*Sin(2*a+.4f);
    V v=new V(x*s*size,h-dip+ripple,z*c+.022f);
    int j=f.Add(v,color*(.94f+.06f*Sin(7*a)));
    if(start>0){int n=start+(k+1)%sides;f.Join(j-sides,n-sides,n,j);}
   }
  }
  Fold(.096f,.091f,.046f,.015f,cloth);
  Fold(.121f,.117f,.043f,.026f,edge);
  Fold(.139f,.128f,.014f,.047f,cloth);
  Fold(.158f,.143f,.002f,.048f,edge);
  Fold(.242f,.172f,-.055f,.095f,cloth);
  Fold(.259f,.182f,-.080f,.126f,cloth);
  Fold(.260f,.183f,-.089f,.126f,trim);
  Fold(.251f,.172f,-.102f,.126f,cloth);
  V pin=new V(.078f*size,-.085f,.174f);
  f.RoundProp(pin,new V(.042f,.046f,.016f),trim,12);
  f.RoundProp(pin+V.forward*.013f,new V(.029f,.032f,.009f),Hex(lead?0x14687b:0x692d40),12);
  f.Block(pin+V.forward*.022f,new V(.017f,.017f,.006f),trim,Quaternion.Euler(0,0,45));
  var collar=f.Finish(lead?"Tidewatch mantle":"Garnet mantle",root,toon);
  collar.position=neck.position;collar.SetParent(chest,true);
  return collar.GetComponent<MeshFilter>().sharedMesh;
 }
 void MakePrologueCreditor(int i,V p){
  var root=Node(i==0?"Dock collector":"Dock lookout",prologueCreditorRoot,V.zero);
  root.SetPositionAndRotation(p,Quaternion.Euler(0,-90,0));prologuePursuers[i]=root;
  var rig=dockActors[i]=new DockActor();
  if(!CapitalImportedActor.TryCreate(root,i,out var actor)){
   // Keep an actor in the scene even if the optional FBX bundle failed to load.
   rig.fallback=MakeHarborResident(i,root);return;
  }
  rig.model=actor;actor.UseHarborLighting(true);actor.DressForDock(i==0);
  actor.SetMotion(false,0,0);HarborFootShade(actor.transform);
  rig.casters=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
  var bones=actor.GetComponentsInChildren<Transform>(true);
  Transform Bone(string name)=>System.Array.Find(bones,b=>b.name==name);
  rig.chest=Bone("spine_03");var neck=Bone("neck_01");
  string side=i==0?"_r":"_l";
  rig.shoulder=Bone("upperarm"+side);rig.elbow=Bone("lowerarm"+side);rig.hand=Bone("hand"+side);
  rig.thigh=Bone("thigh"+side);rig.knee=Bone("calf"+side);rig.foot=Bone("foot"+side);
  if(neck&&rig.chest)rig.collar=DockCollar(root,rig.chest,neck,i==0);
 }
 void DockStride(int i,float distance,float dt){
  var actor=dockActors[i].model;
  if(actor)actor.SetMotion(distance>.0001f,dt,distance);
 }
 void DockGesture(int i,float weight){
  var rig=dockActors[i];var p=prologuePursuers[i];
  if(weight<=0||!rig.hand||!rig.shoulder)return;
  float side=i==0?1:-1;
  V reach=p.TransformDirection(new V(-.06f*side,i==0?-.08f:-.22f,i==0?.56f:.31f));
  V hand=V.Lerp(rig.hand.position,rig.shoulder.position+reach,weight);
  SolveGaleLimb(rig.shoulder,rig.elbow,rig.hand,hand,p.right*(side*.56f)-V.up);
 }
 void ClearPrologueCreditor(){
  if(prologueCreditorRoot!=null){
   prologueCreditorRoot.gameObject.SetActive(false);
   for(int i=0;i<dockActors.Length;i++){
    var rig=dockActors[i];if(rig==null)continue;
    if(rig.collar)Destroy(rig.collar);
    if(rig.fallback!=null)foreach(var f in rig.fallback.body.GetComponentsInChildren<MeshFilter>(true))Destroy(f.sharedMesh);
    if(rig.model)rig.model.Release();
    dockActors[i]=null;
   }
   Destroy(prologueCreditorRoot.gameObject);
  }
  prologueCreditorRoot=null;prologuePursuers[0]=prologuePursuers[1]=null;prologueTrail.Clear();
 }
 void BeginChase(){
  ClearPrologueSet();
  if(CapitalExploring)LeaveCapital();
  RestorePrologueLens();
  ClearCapitalMotion();Halt();page=0;fade=0;orbit=-90;
  prologueEscapeStart=At(13.5f,-31);
  if(!Free(prologueEscapeStart.x,prologueEscapeStart.z))prologueEscapeStart=At(9,-31);
  hero.SetPositionAndRotation(prologueEscapeStart,Quaternion.Euler(0,90,0));
  prologueStage=PrologueStage.Confrontation;prologueElapsed=0;prologueCaught=false;
  ResetProloguePursuit();ResetConfrontationPose();
  prologueThreatStarts[0]=prologuePursuers[0].position;prologueThreatStarts[1]=prologuePursuers[1].position;
  Debug.Log("PROLOGUE_STAGE confrontation");CameraConfrontation(0);TownTime();
 }
 void ResetProloguePursuit(){
  ClearPrologueCreditor();
  prologueCreditorRoot=Node("Prologue creditors",transform,V.zero);
  V p1=At(prologueEscapeStart.x+3.6f,prologueEscapeStart.z),p2=At(prologueEscapeStart.x+5.6f,prologueEscapeStart.z);
  if(!Free(p1.x,p1.z)||!ClearPath(p1,prologueEscapeStart))p1=At(prologueEscapeStart.x+1.0f,prologueEscapeStart.z);
  if(!Free(p2.x,p2.z)||!ClearPath(p2,p1))p2=p1+new V(.45f,0,.05f);
  MakePrologueCreditor(0,p1);MakePrologueCreditor(1,p2);
  prologuePursuitIndex[0]=prologuePursuitIndex[1]=0;
  prologueTrail.Add(prologueEscapeStart);
 }
 void PrologueMoveInput(){
  SafeControls();moveFinger=-1;
  if(Input.GetKeyDown(KeyCode.Space))RequestJump(.18f);
  if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.K))RequestRoll(.25f);
  if(Input.touchCount>0){
   touchUntil=Time.unscaledTime+.35f;
   int prior=prologueMoveFinger;bool has=false;
   for(int i=0;i<Input.touchCount;i++)if(Input.GetTouch(i).fingerId==prior&&Input.GetTouch(i).phase!=TouchPhase.Ended&&Input.GetTouch(i).phase!=TouchPhase.Canceled)has=true;
   if(!has)prior=-1;
   stick=Vector2.zero;drag=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);var local=MapTouch(t.position);
    if(t.phase==TouchPhase.Began){
     var d=new Vector2(Screen.width-padR-t.position.x,t.position.y-padB)/scale;
     if(Vector2.Distance(d,rollPos)<=72){RequestRoll(.25f);continue;}
     if(Vector2.Distance(d,jumpPos)<=72){RequestJump(.28f);continue;}
     if(prior<0&&local.x<W*.46f&&local.y>Ht*.42f){prior=t.fingerId;anchor=t.position;}
    }
    if(t.fingerId==prior){drag=true;stick=Vector2.ClampMagnitude((t.position-anchor)/(scale*74),1);}
   }
   moveFinger=prologueMoveFinger=prior;return;
  }
  prologueMoveFinger=-1;
  if(Time.unscaledTime<touchUntil){drag=false;stick=Vector2.zero;return;}
  if(Input.GetMouseButtonDown(0)&&Input.mousePosition.x<Screen.width*.46f&&Input.mousePosition.y<Screen.height*.6f){anchor=Input.mousePosition;drag=true;}
  if(!Input.GetMouseButton(0))drag=false;
  stick=drag?Vector2.ClampMagnitude(((Vector2)Input.mousePosition-anchor)/(scale*62),1):Vector2.zero;
 }
 int prologueMoveFinger=-1;
 void PrologueChaseFollow(){
  Follow();
  // Shorter over-the-shoulder camera follows the existing collision-checked
  // view ray; it does not let a rear pursuer's head fill the screen.
  V focus=hero.position+V.up*1.18f;
  cam.transform.position=V.Lerp(focus,cam.transform.position,.61f);
  cam.transform.LookAt(focus+View*V.forward*.5f);
 }
 void ReleaseProloguePursuit(string reason){
  if(prologuePursuitReleased)return;
  prologuePursuitReleased=true;prologueRetreatTime=0;
  Debug.Log("PROLOGUE_PURSUIT_RELEASED "+reason);
 }
 void AssistPrologueEscape(){
  if(prologueStage!=PrologueStage.Chase)return;
  ReleaseProloguePursuit("assist");
  var bread=Place("bread");
  if(bread!=null)Navigate(bread);
 }
 bool StepPrologueCreditor(Transform p,V goal,float speed,float dt,int i){
  V start=p.position;
  V d=Flat(goal-start);if(d.sqrMagnitude<.0144f){DockStride(i,0,dt);return true;}
  V step=V.ClampMagnitude(d,speed*dt);
  V next=p.position+step;
  // Follow the same collision predicate as the player, including axis
  // sliding when a sampled corner grazes a shop or the dock boundary.
  bool Move(V q){
   if(!Free(q.x,q.z)||!ClearPath(p.position,q))return false;
   p.position=At(q.x,q.z);return true;
  }
  bool moved=Move(next);
  if(!moved){
   if(Abs(step.x)>.001f)moved=Move(p.position+V.right*step.x);
   if(Abs(step.z)>.001f)moved=Move(p.position+V.forward*step.z)||moved;
  }
  if(moved){
   p.rotation=Quaternion.RotateTowards(p.rotation,Quaternion.LookRotation(d),240*dt);
  }
  DockStride(i,Flat(p.position-start).magnitude,dt);
  return moved;
 }
 void RetreatPrologueCreditors(float dt){
  if(prologueCreditorRoot==null)return;
  if(prologueTrail.Count==0){ClearPrologueCreditor();return;}
  prologueRetreatTime+=dt;
  for(int i=0;i<2;i++){
   var p=prologuePursuers[i];if(p==null)continue;
   int index=Clamp(prologuePursuitIndex[i],0,prologueTrail.Count-1);
   while(index>0&&(Flat(p.position)-Flat(prologueTrail[index])).sqrMagnitude<.045f)index--;
   prologuePursuitIndex[i]=index;
   if(index==0&&(Flat(p.position)-Flat(prologueTrail[0])).sqrMagnitude<.045f){
    V dock=At(prologueEscapeStart.x+4.0f+i*1.0f,prologueEscapeStart.z);
    StepPrologueCreditor(p,dock,2.7f,dt,i);
   }else StepPrologueCreditor(p,prologueTrail[index],2.7f,dt,i);
  }
  // Cleanup is guaranteed even if the return route is obstructed. These
  // cinematic agents must never remain indefinitely in the ordinary harbor.
  if(prologueRetreatTime>=5.0f)ClearPrologueCreditor();
 }
 void Pursuit(float dt){
  if(prologuePursuitReleased){RetreatPrologueCreditors(dt);return;}
  if(prologueElapsed>=25f){ReleaseProloguePursuit("timeout");return;}
  if(prologueTrail.Count==0){ReleaseProloguePursuit("lost_route");return;}
  if((Flat(hero.position)-Flat(prologueTrail[prologueTrail.Count-1])).sqrMagnitude>.11f*.11f)prologueTrail.Add(At(hero.position.x,hero.position.z));
  if(prologueGrace>0){
   prologueGrace=Max(0,prologueGrace-dt);
   for(int j=0;j<2;j++){
    var pursuer=prologuePursuers[j];if(!pursuer)continue;
    V offset=Flat(pursuer.position-hero.position);
    if(offset.magnitude<1.55f)StepPrologueCreditor(pursuer,pursuer.position+(offset.sqrMagnitude<.01f?V.right:offset.normalized),1.1f,dt,j);
    else pursuer.rotation=Quaternion.RotateTowards(pursuer.rotation,Quaternion.LookRotation(-offset),200*dt);
   }
   return;
  }
  for(int i=0;i<2;i++){
   if(prologueElapsed<2.8f+i*.65f)continue;
   var p=prologuePursuers[i];if(p==null){ReleaseProloguePursuit("lost_agent");return;}
   int index=prologuePursuitIndex[i];
   while(index<prologueTrail.Count-1&&(Flat(p.position)-Flat(prologueTrail[index])).sqrMagnitude<.025f)index++;
   prologuePursuitIndex[i]=index;
   // One creditor follows the trail. The other cuts visible corners on the
   // open quay, falling back to the recorded walkable route in narrow alleys.
   V goal=prologueTrail[index];
   if(i==1){
    for(int k=Min(index+29,prologueTrail.Count-1);k>index;k-=4){
     V point=prologueTrail[k];
     if(ClearPath(p.position,point)){goal=point;prologuePursuitIndex[i]=index=k;break;}
    }
    V dir=Flat(goal-p.position);
    if(dir.sqrMagnitude>.05f&&V.Distance(p.position,hero.position)>2.1f){
     V flank=goal+V.Cross(V.up,dir.normalized)*.78f;
     if(Free(flank.x,flank.z)&&ClearPath(p.position,flank))goal=flank;
    }
    if(V.Distance(p.position,prologuePursuers[0].position)<.84f&&V.Distance(goal,prologuePursuers[0].position)<.84f)continue;
   }
   bool moved=StepPrologueCreditor(p,goal,i==0?3.0f:2.7f,dt,i);
   if(!moved){
    prologueBlockedTime[i]+=dt;
    // Rejoin a nearby later breadcrumb only if the entire segment is
    // walkable; never teleport or walk through the pier/shops.
    for(int k=index+1;k<Min(prologueTrail.Count,index+12);k++){
     V q=prologueTrail[k];
     if(V.Distance(Flat(p.position),Flat(q))<=1.2f&&ClearPath(p.position,q)){
      prologuePursuitIndex[i]=k;prologueBlockedTime[i]=0;break;
     }
    }
    if(prologueBlockedTime[i]>=1.25f){ReleaseProloguePursuit("blocked_route");return;}
   }else prologueBlockedTime[i]=0;
   if(V.Distance(Flat(hero.position),Flat(p.position))<.85f&&!Flying&&act!=Act.Roll){
    // The opening already contains the scripted beating. Interactive
    // contact can only stagger briefly in place; never loop the beating
    // or reset player progress. The second contact ends the pursuit.
    prologueCaught=true;prologueCatchCount++;prologueGrace=5.5f;velocity=V.zero;
    Play(Act.Hurt,.07f);blade.gameObject.SetActive(false);
    Debug.Log("PROLOGUE_ESCAPE_CONTACT "+prologueCatchCount);
    if(prologueCatchCount>=2)ReleaseProloguePursuit("contact_limit");
    return;
   }
  }
 }
 // Scripted but real animation on the existing skinned hero. No weapon,
 // player health loss, inventory edits or gameplay damage in this scene.
 void ResetConfrontationPose(){
  prologueInitialHit=prologueCurlReady=prologueBeatLogged=prologueRising=false;prologueKicks=0;
  var bones=hero.GetComponentsInChildren<Transform>(true);
  prologueHead=System.Array.Find(bones,b=>b.name=="Head");
  prologueHandL=System.Array.Find(bones,b=>b.name=="Hand.L");
 }
 void CameraConfrontation(float t){
  // Stay on the same side of the dock throughout the exchange.
  float approach=SmoothStep(0,1,(t-.42f)/1.82f);
  float down=SmoothStep(0,1,(t-2.4f)/1.16f)*(1-SmoothStep(0,1,(t-6.8f)/1.45f));
  V eye=V.Lerp(new V(-.38f,1.75f,4.85f),new V(-1.28f,1.49f,3.16f),approach);
  V target=V.Lerp(new V(2.16f,1.02f,0),new V(.89f,1.02f,.06f),approach);
  cam.transform.position=prologueEscapeStart+V.Lerp(eye,new V(-1.86f,2.06f,3.40f),down);
  cam.transform.LookAt(prologueEscapeStart+V.Lerp(target,new V(.15f,.76f,0),down));
  cam.fieldOfView=Lerp(49,43,approach)+down*4;
 }
 void KickPose(int i,float phase,float dt){
  DockStride(i,0,dt);
  var p=prologuePursuers[i];var rig=dockActors[i];
  if(!rig.foot||!rig.thigh||phase>=1)return;
  // Lift the knee, extend, then plant the same foot. The supporting foot stays put.
  float liftKnee=SmoothStep(0,1,phase/.31f)*(1-SmoothStep(0,1,(phase-.60f)/.40f));
  float reach=SmoothStep(0,1,(phase-.23f)/.30f)*(1-SmoothStep(0,1,(phase-.54f)/.32f));
  V foot=rig.foot.position;
  V target=foot+V.up*(.31f*liftKnee-.14f*reach)+p.forward*(.72f*reach-.095f*liftKnee);
  Quaternion rest=rig.foot.rotation;
  SolveGaleLimb(rig.thigh,rig.knee,rig.foot,target,p.forward);
  rig.foot.rotation=Quaternion.AngleAxis(12*reach,p.right)*rest;
  if(rig.chest)rig.chest.rotation=Quaternion.AngleAxis(-9*reach,p.right)*rig.chest.rotation;
  DockGesture(i,.45f*liftKnee);
 }
 V DockMark(int i)=>i==0?new V(1.08f,0,-.29f):new V(1.93f,0,.43f);
 void ApproachBeat(float u,float dt){
  for(int i=0;i<2;i++){
   var p=prologuePursuers[i];V start=p.position;
   var dest=prologueBeatPosition+(i==0?new V(.94f,0,-.42f):new V(.81f,0,.63f));
   V q=V.Lerp(prologueEscapeStart+DockMark(i),dest,u);
   if(Free(q.x,q.z))p.position=At(q.x,q.z);
   p.rotation=Quaternion.LookRotation(Flat(prologueBeatPosition-p.position));
   DockStride(i,Flat(p.position-start).magnitude,dt);
   if(i==0)DockGesture(i,1-SmoothStep(0,1,u*3));
  }
 }
 void CurlVictim(float tremble){
  if(galeHip==null||galeSpine==null||galeChest==null||prologueHead==null||prologueHandL==null)return;
  V f=hero.forward,r=hero.right,up=V.up;
  // Fold the existing skeleton onto its side; solve both actual knees
  // and elbows, rather than turning an upright character into a plank.
  var roll=Quaternion.AngleAxis(95+2*tremble,f);
  galeHip.rotation=roll*galeHip.rotation;
  galeHip.position=hero.position+up*(.195f+.012f*tremble);
  galeSpine.rotation=Quaternion.AngleAxis(29,up)*galeSpine.rotation;
  galeChest.rotation=Quaternion.AngleAxis(20,up)*galeChest.rotation;
  V hip=galeHip.position;
  V fl=hip+r*.05f+f*.15f-up*.10f,fr=hip+r*.12f+f*.20f-up*.055f;
  SolveGaleLimb(galeThighL,galeShinL,galeFootL,fl,f);
  SolveGaleLimb(galeThighR,galeShinR,galeFootR,fr,f);
  V h=prologueHead.position;
  SolveGaleLimb(galeLeftUpper,galeLeftFore,prologueHandL,h+f*.11f+up*.025f,f+up*.15f);
  SolveGaleLimb(galeUpper,galeFore,galeHand,h+f*.10f+up*.11f,-r+up*.2f);
  blade.gameObject.SetActive(false);
 }
 void BeatVictim(float t,float dt){
  if(!prologueCurlReady){prologueCurlReady=true;Play(Act.Idle,0);}
  hero.position=prologueBeatPosition;hero.rotation=Quaternion.Euler(0,90,0);
  Sample(dt,1);
  // Alternating kicks, each with a distinct wind-up, contact and return.
  // This is non-graphic narrative animation, never live combat damage.
  float phase0=Repeat(t,.94f)/.42f,phase1=Repeat(t-.47f,.94f)/.42f;
  float a0=phase0<=1?Sin(phase0*PI):0,a1=t>.47f&&phase1<=1?Sin(phase1*PI):0;
  KickPose(0,phase0<=1?phase0:1,dt);KickPose(1,t>.47f&&phase1<=1?phase1:1,dt);
  CurlVictim(Max(a0,a1));
  int kicks=FloorToInt((t+.22f)/.47f);
  if(kicks>prologueKicks){prologueKicks=kicks;Cue(5);}
  if(!prologueBeatLogged){prologueBeatLogged=true;Debug.Log("PROLOGUE_BEAT unarmed curled defense");}
  CameraConfrontation(t+3.45f);
 }
 void StartEscape(){
  RestorePrologueLens();ClearCapitalMotion();Halt();page=0;orbit=-90;hero.SetPositionAndRotation(prologueEscapeStart,Quaternion.Euler(0,-90,0));
  ResetProloguePursuit();prologueCaught=false;prologueCatchCount=0;prologueGrace=0;prologuePursuitReleased=false;prologueRetreatTime=0;prologueBlockedTime[0]=prologueBlockedTime[1]=0;
  prologueStage=PrologueStage.Chase;prologueElapsed=0;Debug.Log("PROLOGUE_STAGE chase");PrologueChaseFollow();
 }
 void ConfrontationTick(float dt){
  float t=prologueElapsed;V origin=prologueEscapeStart;
  if(t<2.4f){
   hero.SetPositionAndRotation(origin,Quaternion.Euler(0,90,0));Sample(dt,1);
   for(int i=0;i<2;i++){
    var a=prologuePursuers[i];V start=a.position;
    float u=SmoothStep(0,1,(t-(i==0?.40f:.63f))/(i==0?1.40f:1.62f));
    a.position=V.Lerp(prologueThreatStarts[i],origin+DockMark(i),u);
    a.rotation=Quaternion.LookRotation(Flat(origin-a.position));
    var rig=dockActors[i];
    if(u>=1&&!rig.spoke&&rig.model&&i==0){rig.model.Speak();rig.spoke=true;}
    DockStride(i,Flat(a.position-start).magnitude,dt);
    DockGesture(i,SmoothStep(0,1,(t-1.73f)/.53f)*(i==0?1:.55f));
   }
   CameraConfrontation(t);return;
  }
  if(t<3.45f){
   if(!prologueInitialHit){prologueInitialHit=true;Play(Act.Fall,.055f);Cue(5);Debug.Log("PROLOGUE_HIT weapon_hidden");}
   float u=SmoothStep(0,1,(t-2.4f)/.8f);
   prologueBeatPosition=At(origin.x-.55f,origin.z);
   ApproachBeat(SmoothStep(0,1,(t-2.4f)/1.03f),dt);
   hero.position=V.Lerp(origin,prologueBeatPosition,u);hero.rotation=Quaternion.Euler(0,90,0);
   Sample(dt,1);blade.gameObject.SetActive(false);CameraConfrontation(t);return;
  }
  if(t<6.9f){BeatVictim(t-3.45f,dt);return;}
  if(!prologueRising){
   prologueRising=true;Play(Act.Rise,.1f);
  }
  for(int i=0;i<2;i++){
   var p=prologuePursuers[i];V start=p.position;
   var q=V.Lerp(start,prologueEscapeStart+DockMark(i),1-Exp(-dt*3));
   if(Free(q.x,q.z))p.position=At(q.x,q.z);
   p.rotation=Quaternion.LookRotation(Flat(prologueBeatPosition-p.position));
   DockStride(i,Flat(p.position-start).magnitude,dt);
  }
  Sample(dt,1);CameraConfrontation(t);
  if(t>=8.8f)StartEscape();
 }
 void PrologueTick(float dt,bool input=true,Vector2 qaAxis=default){
  if(!PrologueActive)return;if(input)SafeControls();prologueElapsed+=dt;
  switch(prologueStage){
   case PrologueStage.Shop:
    if(prologueElapsed>13){
     float u=SmoothStep(0,1,Clamp01((prologueElapsed-13)/5));hero.position=PrologueShopOrigin+V.Lerp(new V(-.20f,.02f,.44f),new V(.06f,.02f,-3.75f),u);hero.rotation=Quaternion.Euler(0,180,0);
     if(act!=Act.Walk)Play(Act.Walk,.16f);
    }
    Sample(dt,1);CameraShop(prologueElapsed);if(prologueElapsed>=ShopSeconds)BeginVoyage();break;
   case PrologueStage.Voyage:
    if(act!=Act.Idle)Play(Act.Idle,.11f);Sample(dt,1);CameraVoyage(prologueElapsed);
    if(prologueElapsed>=VoyageSeconds)BeginChase();break;
   case PrologueStage.Confrontation:
    ConfrontationTick(dt);break;
   case PrologueStage.Chase:
    if(input){PrologueMoveInput();Look();}
    time+=dt;Tick(dt,input?Axis():qaAxis,false,false);TownTime();PrologueChaseFollow();
    var bread=Place("bread");
    if(bread!=null&&Destination(hero.position,bread)){ClearPrologueCreditor();ClearCapitalMotion();prologueStage=PrologueStage.Welcome;prologueElapsed=0;Debug.Log("PROLOGUE_STAGE welcome");Follow();break;}
    Pursuit(dt);break;
   case PrologueStage.Welcome:
    if(act!=Act.Idle)Play(Act.Idle,.1f);Sample(dt,1);Follow();break;
  }
  if(input&&Input.GetKeyDown(KeyCode.Escape))FinishPrologue(true);
 }
 void FinishPrologue(bool complete){
  var old=prologueStage;
  ClearPrologueSet();ClearPrologueCreditor();
  if(CapitalExploring)LeaveCapital();
  if(old!=PrologueStage.None)RestorePrologueLens();
  prologueStage=PrologueStage.None;prologueElapsed=0;time=prologueSavedTime;ClearCapitalMotion();Halt();page=0;inspect=false;fade=0;
  if(prologueReplay){hero.SetPositionAndRotation(prologueReturn,prologueReturnFacing);orbit=prologueReturnOrbit;}
  else if(old==PrologueStage.Shop||old==PrologueStage.Voyage||old==PrologueStage.Confrontation||old==PrologueStage.Chase){
   // Skip always lands in an already walkable original harbor. It does
   // not award goods or money, complete a job, or create a new map.
   var dock=Place("dock");V spawn=At(9,-31);
   // Face the open water and the bridge, keeping the original safe arrival point.
   if(dock!=null&&Free(spawn.x,spawn.z)){orbit=90;hero.SetPositionAndRotation(spawn,Quaternion.Euler(0,orbit,0));}
   else{orbit=0;hero.SetPositionAndRotation(At(0,-53),Quaternion.identity);}
  }
  if(complete&&!prologueReplay){state.prologuePending=false;Persist();Debug.Log("PROLOGUE_STAGE complete "+(old==PrologueStage.Welcome?"story":"skip"));}
  if(complete&&prologueReplay)Debug.Log("PROLOGUE_REPLAY_RETURN");prologueReplay=false;
  TownTime();Follow();
 }
#if UNITY_EDITOR || (UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA)
 void PreviewPrologueFlow(string scenario){
  float cash=state.cash;int count=state.count,ore=life.ore;bool parcel=state.parcel;bool pending=state.prologuePending;
  if(scenario=="prologue-flow-shop"){
   PreviewAssert(!PrologueActive&&BeginPrologue()&&prologueStage==PrologueStage.Shop,"actual intro shop entry");
   for(int i=0;i<150;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Shop&&hero.position.y>60,"story shop frame");
  }else if(scenario=="prologue-flow-voyage"){
   for(int i=0;i<600&&prologueStage==PrologueStage.Shop;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Voyage&&CapitalExploring,"shop to actual city voyage");
   for(int i=0;i<240;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Voyage,"actual voyage camera");
  }else if(scenario=="prologue-flow-confrontation"){
   for(int i=0;i<600&&prologueStage==PrologueStage.Voyage;i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Confrontation,"port confrontation not reached");
   for(int i=0;i<30;i++)PrologueTick(.05f,false);
   PreviewAssert(!blade.gameObject.activeSelf,"new merchant has a weapon before creditors");
  }else if(scenario=="prologue-flow-beaten"){
   if(prologueStage==PrologueStage.Voyage){for(int i=0;i<600&&prologueStage==PrologueStage.Voyage;i++)PrologueTick(.06f,false);}
   for(int i=0;i<120&&prologueElapsed<4.65f;i++)PrologueTick(.05f,false);
   PreviewAssert(prologueStage==PrologueStage.Confrontation&&prologueInitialHit&&prologueCurlReady&&prologueKicks>=2&&!blade.gameObject.activeSelf&&hp==100,"unarmed fall and kick animation not executed");
   PreviewAssert(galeHip.position.y-hero.position.y<.30f&&prologueHead.position.y-hero.position.y<.35f&&V.Distance(galeHand.position,prologueHead.position)<.30f,"victim curl pose invalid");
   Debug.Log(System.FormattableString.Invariant($"PROLOGUE_CURL_AND_KICKS_PASS contacts={prologueKicks} hip={galeHip.position.y-hero.position.y:F3} head={prologueHead.position.y-hero.position.y:F3} chest={galeChest.position.y-hero.position.y:F3}"));
  }else if(scenario=="prologue-flow-chase"){
   for(int i=0;i<600&&(prologueStage==PrologueStage.Voyage||prologueStage==PrologueStage.Confrontation);i++)PrologueTick(.06f,false);
   PreviewAssert(prologueStage==PrologueStage.Chase&&!CapitalExploring&&prologuePursuers[0]!=null&&Free(hero.position.x,hero.position.z),"actual port chase entry");
   PreviewAssert(Plan(hero.position,Place("bread")),"safe route to merchant blocked");
   Debug.Log("PROLOGUE_CHASE_ROUTE_READY "+way.Count+" waypoints from "+hero.position+" via "+string.Join(" / ",way));
  }else if(scenario=="prologue-flow-welcome"){
   PreviewAssert(prologueStage==PrologueStage.Chase&&Plan(hero.position,Place("bread")),"chase route missing");
   var route=way.ToArray();int idx=0;
   for(int k=0;k<1800&&prologueStage==PrologueStage.Chase;k++){
    if(idx<route.Length&&V.Distance(Flat(hero.position),Flat(route[idx]))<.32f)idx++;
    V q=idx<route.Length?Quaternion.Inverse(View)*Flat(route[idx]-hero.position):V.zero;
    PrologueTick(.04f,false,new Vector2(q.x,q.z).normalized);
    PreviewAssert(!prologueCaught,"controlled route caught; revisiting chase design");
   }
   PreviewAssert(prologueStage==PrologueStage.Welcome&&Destination(hero.position,Place("bread")),"real movement to merchant failed entry "+hero.position);
  }else if(scenario=="prologue-flow-finished"){
   PreviewAssert(prologueStage==PrologueStage.Welcome,"merchant story not reached");
   FinishPrologue(true);PreviewAssert(!PrologueActive&&!CapitalExploring&&prologueSet==null&&prologueCreditorRoot==null&&Destination(hero.position,Place("bread")),"intro cleanup or normal harbour return");
   Debug.Log("PROLOGUE_FLOW_PASS timed shop and voyage, actual movement, no payout, normal harbor");
  }else if(scenario=="prologue-flow-skip"){
   PreviewAssert(!PrologueActive&&BeginPrologue(),"restart skip fixture");
   FinishPrologue(true);PreviewAssert(!PrologueActive&&Free(hero.position.x,hero.position.z)&&DockEntranceNear(Place("dock")),"skip must go to original safe harbor");
   Debug.Log("PROLOGUE_SKIP_PASS safe port, no payouts");
  }else if(scenario=="prologue-flow-caught"){
   PreviewAssert(BeginPrologue(),"contact fixture start");
   BeginVoyage();BeginChase();StartEscape();
   V original=hero.position;
   for(int i=0;i<500&&prologueCatchCount==0&&!prologuePursuitReleased;i++)PrologueTick(.05f,false);
   PreviewAssert(prologueStage==PrologueStage.Chase&&prologueCatchCount==1&&prologueGrace>4.9f&&V.Distance(original,hero.position)<.15f&&!blade.gameObject.activeSelf,"contact still restarts or repeats cinematic");
   for(int i=0;i<65;i++)PrologueTick(.05f,false);
   PreviewAssert(prologueCatchCount==1&&prologueStage==PrologueStage.Chase,"grace did not prevent repeated contact");
   Debug.Log("PROLOGUE_ESCAPE_GRACE_PASS");
  }else if(scenario=="prologue-flow-caught-recovered"){
   for(int i=0;i<300&&!prologuePursuitReleased;i++)PrologueTick(.05f,false);
   PreviewAssert(prologueStage==PrologueStage.Chase&&prologuePursuitReleased&&prologueCatchCount<=2,"pursuit never releases");
   for(int i=0;i<130;i++)PrologueTick(.05f,false);
   PreviewAssert(prologueCreditorRoot==null&&prologueCatchCount<=2,"pursuer left permanently stuck");
   AssistPrologueEscape();
   for(int i=0;i<2000&&prologueStage==PrologueStage.Chase;i++)PrologueTick(.04f,false);
   PreviewAssert(prologueStage==PrologueStage.Welcome&&Destination(hero.position,Place("bread")),"assisted recovery cannot reach merchant");
   FinishPrologue(true);Debug.Log("PROLOGUE_RELEASE_AND_ASSIST_PASS");
  }else if(scenario=="prologue-flow-blocked"){
   PreviewAssert(BeginPrologue(),"blocked fixture start");
   BeginVoyage();BeginChase();StartEscape();
   // An unreachable coordinate represents a failed path/blocked pier
   // without mutating real town collision geometry. Bounded fallback.
   prologueTrail.Clear();prologueTrail.Add(new V(900,0,900));
   for(int i=0;i<2;i++){prologuePursuitIndex[i]=0;prologueBlockedTime[i]=0;}
   // A deterministic fully blocked current breadcrumb is checked by the
   // same live pursuit code; place an agent inside a blocked footprint.
   prologuePursuers[0].position=new V(900,0,895);
   prologueElapsed=4f;Pursuit(1.3f);
   PreviewAssert(prologuePursuitReleased,"blocked pier route did not disengage");
   for(int i=0;i<120;i++)PrologueTick(.05f,false);
   PreviewAssert(prologueCreditorRoot==null,"blocked agent not cleaned up");
   FinishPrologue(true);Debug.Log("PROLOGUE_BLOCKED_ROUTE_PASS");
  }else if(scenario=="prologue-flow-replay"){
   var back=hero.position;float view=orbit;state.prologuePending=false;PreviewAssert(CanReplayPrologue&&BeginPrologue(true),"old profile replay not available");FinishPrologue(true);PreviewAssert(!PrologueActive&&V.Distance(hero.position,back)<.02f&&Mathf.Abs(orbit-view)<.01f,"replay changed prior location");Debug.Log("PROLOGUE_REPLAY_PASS original location and balance");
  }
  PreviewAssert(cash==state.cash&&ore==life.ore&&parcel==state.parcel&&count==state.count,"intro minted or spent economy assets");
 }
#endif
 void DrawPrologue(){
  float w=W,h=Ht;
  if(prologueStage==PrologueStage.Chase){
   Box(new Rect(20,17,350,100),new Color(.03f,.04f,.06f,.78f),8);
   Text("白帆码头",35,38,24,cream);Text(prologuePursuitReleased?"追兵走了，去面包房":prologueGrace>0?"趁他们退开，往前跑！":"往面包房跑，跟着金色箭头",35,67,18,Color.white);
   Text(Handheld?"摇杆移动  ·  跳跃 / 闪避":"WASD 移动  ·  空格跳跃  ·  K 闪避",35,92,14,cream);
   if((prologueCaught||prologuePursuitReleased||prologueElapsed>=4f)&&Btn(20,125,216,46,"带我去面包房",true))AssistPrologueEscape();
   var bread=Place("bread");
   if(bread!=null){
    V relative=Quaternion.Inverse(View)*(bread.point-hero.position);
    float angle=Atan2(relative.x,relative.z)*Rad2Deg;
    var prev=GUI.matrix;GUI.matrix=prev*Matrix4x4.TRS(new V(w/2,70,0),Quaternion.Euler(0,0,angle),V.one);
    Box(new Rect(-4,-27,8,22),gold,2);GUI.matrix=prev;
    Text(RoundToInt(V.Distance(bread.point,hero.position))+" m",w/2-68,105,18,cream,true,136);
   }
   Vector2 center=drag?new Vector2(Clamp((anchor.x-padL)/scale,70,w-70),Clamp(h-(anchor.y-padB)/scale,70,h-70)):new Vector2(128,h-117);
   DrawTouchJoystick(center,66,stick,drag);
   if(Circle(w-rollPos.x,h-rollPos.y,66,TouchRoll,false,cool))RequestRoll(.25f);
   if(Circle(w-jumpPos.x,h-jumpPos.y,66,TouchJump))RequestJump(.28f);
  }else{
   float fullW=Screen.width/scale,fullX=-padL/scale;
   Box(new Rect(fullX,-padT/scale,fullW,padT/scale+58),Hex(0x081516),0);
   Box(new Rect(fullX,h-126,fullW,126+padB/scale),new Color(.027f,.062f,.067f,.965f),0);
   string chapter=prologueStage==PrologueStage.Shop?"旧日商铺":prologueStage==PrologueStage.Voyage?"海上航线":"白帆码头";
   Rose(43,29,14,true);Text("序  章",73,29,17,paperGold,false,93);
   Stroke(144,20,144,38,Wash(brass,.6f));Heading(chapter,165,29,22,cream);

   string line=prologueStage==PrologueStage.Shop?(prologueElapsed<6?"七号船失踪了。商会要我独自赔偿整船货。":prologueElapsed<13?"门外有人喊，七号船的货款今天到期。":"可我昨夜收到了水手的信，船还在。"):prologueStage==PrologueStage.Voyage?(prologueElapsed<10?"信上只写了四个字，白帆码头。":"只要找到原账，我就能证明货物没有丢。"):"麦穗说，等他们走了，去找码头领班阿岚。";
   if(prologueStage==PrologueStage.Confrontation)line=prologueElapsed<2.4f?"追债人喊道，别让她带着信上岸！":prologueElapsed<6.9f?"同伙低声说，拿到信就走，别惊动领班。":"麦穗在招手，快进面包房！";
   StoryLine(line,prologueStage==PrologueStage.Welcome);
   if(prologueStage==PrologueStage.Welcome){
    Text("浮空港",w/2-210,h*.36f,58,cream,true,420);
    if(Btn(w/2-110,h-53,220,40,"开始旅程",true))FinishPrologue(true);
   }else if((prologueStage==PrologueStage.Shop||prologueStage==PrologueStage.Voyage)&&Btn(w-128,h-56,104,38,"继续")){if(prologueStage==PrologueStage.Shop)BeginVoyage();else BeginChase();}
  }
  if(Btn(w-110,12,98,39,"跳过"))FinishPrologue(true);
 }
}
