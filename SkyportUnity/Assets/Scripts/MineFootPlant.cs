using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Visual terrain conforming only. The existing MineTravel owns collisions
// and vertical player root, the existing action clips own combat timing.
public partial class Pass {
 readonly MineFootLock[] mineFootLocks={new MineFootLock(),new MineFootLock()};
 sealed class MineFootLock {
  public bool planted,released;
  public int marker;
  public V anchor;
  public void Reset(){planted=released=false;}
 }
 struct MineFootPlan {
  public bool valid,locked;
  public Transform thigh,shin,foot;
  public Quaternion rotation;
  public V target,anchor;
  public int marker;
  public float weight,vertical,rawHorizontal,rawClearance;
 }
 // Three actual low vertices sampled from the heavily foot-weighted original
 // model (heel, middle and toe), expressed in the two mirrored bone frames.
 static readonly V[] mineSoleMarkers={new V(0,.0576f,.0775f),new V(0,.0884f,.0541f),new V(0,.1464f,.0103f)};
 Act mineFootAction;
 V mineFootLastRoot;
 Quaternion mineFootLastRotation;
 bool mineFootHistory;
#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
 bool qaMineFootDisabled,qaMineFootMeasure;
 int qaFootContactCount,qaFootAnchorCount;
 float qaFootRawSlip,qaFootSolvedSlip,qaFootRawClearance,qaFootSolvedClearance;
#endif
 void ResetMineFootLocks(){
  foreach(var state in mineFootLocks)state.Reset();
  mineFootHistory=false;
 }
 float MineStanceWeight(bool right){
  if(!Ready||current.weight<.65f)return 0;
  float cross=SmoothStep(0,1,Clamp01((current.weight-.65f)/.30f));
  if(!Moving)return cross;
  float phase=Repeat(current.t/Max(.01f,current.length)-(right?.5f:0),1);
  float start=act==Act.Walk?0:act==Act.Run?.032f:0;
  float end=act==Act.Walk?.525f:act==Act.Run?.190f:.235f;
  float edge=act==Act.Walk?.036f:.025f;
  // Preserve the airborne part of the authored run cycle and heel-to-toe
  // transitions, instead of dragging both feet through every frame.
  return cross*SmoothStep(0,1,Clamp01((phase-start)/edge))*SmoothStep(0,1,Clamp01((end-phase)/edge));
 }
 bool MineSoleSupport(Transform foot,V offset,out int marker,out float clearance){
  marker=-1;clearance=float.PositiveInfinity;
  for(int i=0;i<mineSoleMarkers.Length;i++){
   V p=foot.TransformPoint(mineSoleMarkers[i])+offset;
   if(!MineContactPoint(p,out float ground))continue;
   float gap=p.y-ground;
   if(gap<clearance){clearance=gap;marker=i;}
  }
  return marker>=0;
 }
 MineFootPlan PlanMineFoot(int index,Transform thigh,Transform shin,Transform foot,float dt){
  var state=mineFootLocks[index];float weight=MineStanceWeight(index==1);
  if(weight<.09f||thigh==null||shin==null||foot==null){state.Reset();return default;}
  if(!MineSoleSupport(foot,V.zero,out int support,out float rawGap)||Abs(rawGap)>.28f){state.Reset();return default;}
  V shift=V.zero;
  float rawHorizontal=0;
  // Lock one actual sole point through the stable stance. Never keep an
  // anchor on a moving/swing foot, through a teleport, or beyond leg reach.
  if(Moving&&dt>0&&weight>.30f&&!state.planted&&!state.released){
   state.planted=true;state.marker=support;state.anchor=foot.TransformPoint(mineSoleMarkers[support]);
  }
  if(!Moving){state.Reset();}
  if(state.planted){
   V delta=Flat(state.anchor-foot.TransformPoint(mineSoleMarkers[state.marker]));
   rawHorizontal=delta.magnitude;
   if(rawHorizontal>.36f){state.planted=false;state.released=true;}
   else shift=V.ClampMagnitude(delta,.24f)*weight;
  }
  if(!MineSoleSupport(foot,shift,out _,out float gap)){state.Reset();return default;}
  float vertical=Clamp(.006f-gap,-.21f,.21f)*weight;
  return new MineFootPlan{valid=true,locked=state.planted,thigh=thigh,shin=shin,foot=foot,rotation=foot.rotation,
   target=foot.position+shift+V.up*vertical,anchor=state.anchor,marker=state.marker,weight=weight,
   vertical=vertical,rawHorizontal=rawHorizontal,rawClearance=rawGap};
 }
 void SolveMineFoot(MineFootPlan plan){
  if(!plan.valid)return;
  SolveGaleLimb(plan.thigh,plan.shin,plan.foot,plan.target,hero.forward);
  plan.foot.rotation=plan.rotation;
#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
  if(qaMineFootMeasure&&plan.weight>.88f){
   if(MineSoleSupport(plan.foot,V.zero,out _,out float gap)){
    qaFootContactCount++;qaFootRawClearance+=Abs(plan.rawClearance-.006f);qaFootSolvedClearance+=Abs(gap-.006f);
   }
   if(plan.locked){
    qaFootAnchorCount++;qaFootRawSlip+=plan.rawHorizontal;
    qaFootSolvedSlip+=Flat(plan.anchor-plan.foot.TransformPoint(mineSoleMarkers[plan.marker])).magnitude;
   }
  }
#endif
 }
 void GroundHeroFeet(float dt){
#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
  if(qaMineFootDisabled){ResetMineFootLocks();return;}
#endif
  if(!ContinuousMine||!naturalMine||!Ready||lift>.025f||galeHip==null){ResetMineFootLocks();return;}
  if(!mineFootHistory||dt<=0||mineFootAction!=act||(hero.position-mineFootLastRoot).sqrMagnitude>.36f||
     Quaternion.Angle(hero.rotation,mineFootLastRotation)>48)ResetMineFootLocks();
  mineFootHistory=true;mineFootAction=act;mineFootLastRoot=hero.position;mineFootLastRotation=hero.rotation;
  var left=PlanMineFoot(0,galeThighL,galeShinL,galeFootL,dt);
  var right=PlanMineFoot(1,galeThighR,galeShinR,galeFootR,dt);
  // A small weighted pelvis adjustment prevents an overextended hip on
  // uneven ground while retaining the authored bob and combat body poses.
  float weight=left.weight+right.weight;
  if(weight>.1f)galeHip.position+=V.up*Clamp((left.vertical+right.vertical)/weight*.22f,-.055f,.055f);
  SolveMineFoot(left);SolveMineFoot(right);
 }
#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
 void MineFootFixture(){
  if(InQuarry)ExitQuarry("Controlled foot fixture");
  if(CapitalExploring)LeaveCapital();
  life.quarryReady=0;trial=0;hp=100;freeze=0;lift=0;velocity=V.zero;orbit=0;autoFight=false;Halt();
  rollRequest=jumpRequest=attackRequest=0;
  EnterQuarry();PreviewAssert(naturalMine&&InQuarry,"foot fixture mine unavailable");
  LoadQuarryRoom(2);
  foreach(var m in quarryEnemies){m.cool=99;m.stun=10;}
 }
 void MineFootPoseAt(V local){
  hero.SetPositionAndRotation(NaturalEncounterPoint(MineOrigin+local),Quaternion.identity);
  velocity=V.zero;lift=0;freeze=0;stance=0;Halt();ResetMineFootLocks();Play(Act.Idle,0);Sample(0,1);
 }
 void PreviewMineFeet(string scenario){
  if(scenario=="mine-feet-measure"){
   MineFootFixture();
   qaMineFootDisabled=false;
   qaFootContactCount=qaFootAnchorCount=0;qaFootRawSlip=qaFootSolvedSlip=qaFootRawClearance=qaFootSolvedClearance=0;
   qaMineFootMeasure=true;float walked=0,ran=0;
   void Loop(bool run){
    MineFootPoseAt(new V(3.4f,0,5.2f));
    int span=run?24:42;float size=run?.95f:.45f;
    for(int i=0;i<span*4;i++){
     int side=i/span;Vector2 axis=side==0?new Vector2(0,size):side==1?new Vector2(size,0):side==2?new Vector2(0,-size):new Vector2(-size,0);
     V before=hero.position;Tick(1f/40,axis,false,false);
     float move=Flat(hero.position-before).magnitude;if(run)ran+=move;else walked+=move;
     PreviewAssert(naturalNav.Surface(MinePosition.x,MinePosition.z)&&move<.25f,"foot IK changed original controller travel");
    }
   }
   Loop(false);Loop(true);qaMineFootMeasure=false;
   Debug.Log(System.FormattableString.Invariant($"MINE_FOOT_MEASURE samples={qaFootContactCount} anchors={qaFootAnchorCount} rawSlip={qaFootRawSlip:F4} solvedSlip={qaFootSolvedSlip:F4} rawGap={qaFootRawClearance:F4} solvedGap={qaFootSolvedClearance:F4} walk={walked:F3} run={ran:F3}"));
   PreviewAssert(qaFootContactCount>25&&qaFootAnchorCount>20&&walked>3&&ran>4,"actual locomotion plant sample coverage");
   PreviewAssert(qaFootRawSlip>.15f&&qaFootSolvedSlip<qaFootRawSlip*.65f,"plant must measurably reduce world contact slip");
   PreviewAssert(qaFootRawClearance>.2f&&qaFootSolvedClearance<qaFootRawClearance*.75f,"terrain foot clearance did not improve");
   Follow();fade=0;return;
  }
  bool show=scenario=="mine-feet-preview-on";
  if(!show){
   MineFootFixture();
   qaMineFootDisabled=true;MineFootPoseAt(new V(4,0,6.2f));stance=3;Play(Act.Guard,0);current.t=.30f;
  }else PreviewAssert(InQuarry&&quarryStage==2&&qaMineFootDisabled,"foot comparison fixture missing");
  qaMineFootDisabled=!show;Sample(0,1);Follow();fade=0;
  float a=0,b=0;PreviewAssert(MineSoleSupport(galeFootL,V.zero,out _,out a)&&MineSoleSupport(galeFootR,V.zero,out _,out b),"slope sole not on navigation");
  Debug.Log(System.FormattableString.Invariant($"MINE_FOOT_PREVIEW {scenario} leftGap={a:F4} rightGap={b:F4} position={hero.position} camera={cam.transform.position}"));
 }
#endif
}
