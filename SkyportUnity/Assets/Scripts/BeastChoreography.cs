using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

// Authored weight shifts and four-paw IK on the existing crystal beast.
// The original guardian state owns all movement, damage and warning times.
public partial class Pass{
 struct BeastFrame{
  public V pelvis,chest,neck,head,foreL,foreR,hindL,hindR;public float jaw,tail;
  public BeastFrame(V p,V c,V n,V h,V fl,V fr,V hl,V hr,float j,float t){
   pelvis=p;chest=c;neck=n;head=h;foreL=fl;foreR=fr;hindL=hl;hindR=hr;jaw=j;tail=t;
  }
  public static BeastFrame Mix(BeastFrame a,BeastFrame b,float t)=>new BeastFrame(
   V.Lerp(a.pelvis,b.pelvis,t),V.Lerp(a.chest,b.chest,t),V.Lerp(a.neck,b.neck,t),V.Lerp(a.head,b.head,t),
   V.Lerp(a.foreL,b.foreL,t),V.Lerp(a.foreR,b.foreR,t),V.Lerp(a.hindL,b.hindL,t),V.Lerp(a.hindR,b.hindR,t),Lerp(a.jaw,b.jaw,t),Lerp(a.tail,b.tail,t));
 }
 static readonly V beastFL=new V(.539f,.290f,-.525f),beastFR=new V(-.539f,.290f,-.525f);
 static readonly V beastHL=new V(.476f,.332f,.770f),beastHR=new V(-.476f,.332f,.770f);
 static readonly BeastFrame beastNeutral=new BeastFrame(V.zero,V.zero,V.zero,V.zero,beastFL,beastFR,beastHL,beastHR,0,0);
 static readonly BeastFrame beastChargeLoad=new BeastFrame(new V(0,-.19f,.13f),new V(-8,0,0),new V(-16,0,0),new V(5,0,0),
  beastFL+new V(.06f,0,.15f),beastFR+new V(-.06f,0,.15f),beastHL+new V(.05f,0,-.18f),beastHR+new V(-.05f,0,-.18f),26,12);
 static readonly BeastFrame beastChargeBrake=new BeastFrame(new V(0,-.18f,-.12f),new V(-14,0,0),new V(-9,0,0),new V(14,0,0),
  beastFL+new V(.09f,0,-.24f),beastFR+new V(-.09f,0,-.24f),beastHL+new V(.06f,0,.13f),beastHR+new V(-.06f,0,.13f),16,18);
 static readonly BeastFrame beastStunned=new BeastFrame(new V(0,-.21f,0),new V(-9,0,0),new V(-18,0,0),new V(-16,0,0),
  beastFL+new V(.09f,0,-.05f),beastFR+new V(-.09f,0,-.05f),beastHL+new V(.07f,0,.07f),beastHR+new V(-.07f,0,.07f),18,8);
 // Left claw loads outward, while the other three paws support the mass.
 // The contact key crosses the chest; the right claw mirrors the sequence.
 static readonly BeastFrame beastSweepLoad=new BeastFrame(new V(-.07f,-.13f,.08f),new V(3,-20,8),new V(-2,13,-3),new V(5,7,0),
  new V(.93f,.75f,-.46f),beastFR+new V(-.05f,0,-.10f),beastHL+new V(.04f,0,.04f),beastHR+new V(-.06f,0,-.08f),15,-18);
 static readonly BeastFrame beastSweepDrive=new BeastFrame(new V(-.035f,-.11f,.015f),new V(-5,-7,4),new V(0,10,0),V.zero,
  new V(.70f,.72f,-.94f),beastFR+new V(-.05f,0,-.10f),beastHL+new V(.04f,0,.04f),beastHR+new V(-.06f,0,-.08f),10,-8);
 static readonly BeastFrame beastSweepHit=new BeastFrame(new V(.05f,-.15f,-.07f),new V(-9,27,-8),new V(-8,-10,4),new V(6,-9,0),
  new V(.04f,.50f,-1.0f),beastFR+new V(-.05f,0,-.10f),beastHL+new V(.04f,0,.04f),beastHR+new V(-.06f,0,-.08f),7,21);
 static readonly BeastFrame beastSweepFollow=new BeastFrame(new V(.06f,-.17f,-.025f),new V(-5,33,-9),new V(-6,-20,4),new V(5,-6,0),
  new V(.06f,.39f,-.83f),beastFR+new V(-.05f,0,-.10f),beastHL+new V(.04f,0,.04f),beastHR+new V(-.06f,0,-.08f),4,25);
 // A lifted chest and two raised forelimbs telegraph the area slam; the
 // forequarters then bear down onto the cave floor, not into the player mesh.
 static readonly BeastFrame beastSlamLoad=new BeastFrame(new V(0,-.09f,.16f),new V(32,0,0),new V(12,0,0),new V(-10,0,0),
  new V(.66f,1.05f,-.50f),new V(-.66f,1.05f,-.50f),beastHL+new V(.08f,0,-.09f),beastHR+new V(-.08f,0,-.09f),32,-15);
 static readonly BeastFrame beastSlamDrive=new BeastFrame(new V(0,-.04f,.03f),new V(7,0,0),new V(0,0,0),new V(-7,0,0),
  new V(.72f,.71f,-.92f),new V(-.72f,.71f,-.92f),beastHL+new V(.08f,0,-.09f),beastHR+new V(-.08f,0,-.09f),21,-4);
 static readonly BeastFrame beastSlamHit=new BeastFrame(new V(0,-.23f,-.10f),new V(-17,0,0),new V(-10,0,0),new V(4,0,0),
  new V(.77f,.290f,-.84f),new V(-.77f,.290f,-.84f),beastHL+new V(.08f,0,-.09f),beastHR+new V(-.08f,0,-.09f),12,19);
 static readonly BeastFrame beastSlamFollow=BeastFrame.Mix(beastSlamHit,beastStunned,.22f);
 static float BeastEase(float u)=>SmoothStep(0,1,Clamp01(u));
 static V BeastMirror(V v)=>new V(-v.x,v.y,v.z);
 static V BeastTurnMirror(V v)=>new V(v.x,-v.y,-v.z);
 static BeastFrame BeastMirror(BeastFrame f)=>new BeastFrame(BeastMirror(f.pelvis),BeastTurnMirror(f.chest),BeastTurnMirror(f.neck),BeastTurnMirror(f.head),
  BeastMirror(f.foreR),BeastMirror(f.foreL),BeastMirror(f.hindR),BeastMirror(f.hindL),f.jaw,-f.tail);
 static readonly BeastFrame leapCoil=new BeastFrame(new V(0,-.26f,.17f),new V(12,0,0),new V(-9,0,0),new V(8,0,0),
  beastFL+new V(.12f,0,-.12f),beastFR+new V(-.12f,0,-.12f),beastHL+V.back*.22f,beastHR+V.back*.22f,12,-18);
 static readonly BeastFrame leapReach=new BeastFrame(new V(0,.34f,-.06f),new V(8,0,0),new V(-14,0,0),new V(-4,0,0),
  beastFL+new V(.06f,.55f,-.45f),beastFR+new V(-.06f,.55f,-.45f),beastHL+new V(0,.22f,.22f),beastHR+new V(0,.22f,.22f),24,15);
 static readonly BeastFrame fallen=new BeastFrame(new V(.12f,-.43f,0),new V(-24,8,-21),new V(-16,6,-7),new V(12,-12,0),
  beastFL+new V(.20f,0,-.25f),beastFR+new V(-.27f,0,.02f),beastHL+V.right*.17f,beastHR+V.left*.12f,19,29);
 static V BeastTip(Mob boss,string side)=>boss.bossRig.joints["fore_"+side+"_paw"].TransformPoint(boss.bossRig.PawTipOffset(side));
 // Grounded paws have root yaw and no pitch. Project the authored contact
 // key before windup, using each model's own rest pose and claw length.
 static float BeastLandingReach(Mob b){
  var rig=b.bossRig;if(rig==null)return 1.12f;
  float z=beastSlamHit.foreL.z+rig.PawTipOffset("L").z;
  if(rig.quartz)z+=rig.rest["fore_L_paw"].z-beastFL.z;
  return -z;
 }
 partial void SampleGuardianContact(Mob b,Rules.Move move){
  if(b.bossRig==null)return;
  InitBeastPose(b);ApplyBeastFrame(b,BeastAfter(move,guardianClaw,0));
 }
 void BeastDefeat(Mob b,float u){
  if(u<.45f)ResetQuartzStance();
  var sag=BeastFrame.Mix(beastVisualFrame,beastStunned,BeastEase(u/.42f));
  ApplyBeastFrame(b,BeastFrame.Mix(sag,fallen,BeastEase((u-.38f)/.56f)));
  tint.SetFloat(deathFadeId,BeastEase((u-.72f)/.28f));b.surface.SetPropertyBlock(tint);
 }
 static BeastFrame BeastWarning(Rules.Move move,int claw,float u){
  if(move==Rules.Move.ChargeWarning)return BeastFrame.Mix(beastNeutral,beastChargeLoad,BeastEase(u/.80f));
  bool slam=move==Rules.Move.SlamWarning||move==Rules.Move.Pounce;
  var load=slam?beastSlamLoad:beastSweepLoad;var drive=slam?beastSlamDrive:beastSweepDrive;var hit=slam?beastSlamHit:beastSweepHit;
  BeastFrame f=u<.62f?BeastFrame.Mix(beastNeutral,load,BeastEase(u/.62f)):u<.82f?BeastFrame.Mix(load,drive,BeastEase((u-.62f)/.20f)):BeastFrame.Mix(drive,hit,BeastEase((u-.82f)/.18f));
  return !slam&&claw%2!=0?BeastMirror(f):f;
 }
 static BeastFrame BeastAfter(Rules.Move move,int claw,float u){
  bool slam=move==Rules.Move.SlamWarning||move==Rules.Move.Pounce;var hit=slam?beastSlamHit:beastSweepHit;var follow=slam?beastSlamFollow:beastSweepFollow;
  var f=u<.35f?BeastFrame.Mix(hit,follow,BeastEase(u/.35f)):BeastFrame.Mix(follow,beastNeutral,BeastEase((u-.35f)/.65f));
  return !slam&&claw%2!=0?BeastMirror(f):f;
 }
 // Distance, not wall-clock time, drives the charge run. Each paw has a
 // stance and elevated swing; paired legs are offset with a gather interval.
 static V BeastStride(V rest,float distance,float phase,bool front){
  float u=Repeat(distance/1.48f+phase,1f);
  // Half of the 1.48 m stride is planted. Cancel root travel in stance.
  float z=u<.50f?Lerp(-.37f,.37f,u/.50f):Lerp(.37f,-.37f,BeastEase((u-.50f)/.50f));
  float lift=u<.50f?0:Sin((u-.50f)*2*PI)*(front?.28f:.22f);
  return rest+new V(0,lift,z);
 }
 static BeastFrame BeastRun(float distance){
  float cycle=distance/1.48f*2*PI;
  return new BeastFrame(new V(0,-.10f+.07f*Sin(cycle),-.03f),new V(4-11*Sin(cycle),0,0),
   new V(-14+5*Sin(cycle),0,0),new V(-10,0,0),
   BeastStride(beastFL,distance,0,true),BeastStride(beastFR,distance,.18f,true),
   BeastStride(beastHL,distance,.55f,false),BeastStride(beastHR,distance,.73f,false),18,8*Sin(cycle));
 }
 // World-space paw contact for Quartz's ordinary turning. Only visual
 // stance is changed; attack target/damage/guardian state remain unchanged.
 static readonly string[] quartzPaws={"fore_L","fore_R","hind_L","hind_R"};
 readonly V[] quartzAnchor=new V[4],quartzStepFrom=new V[4],quartzDesired=new V[4],quartzDrawn=new V[4];
 readonly Quaternion[] quartzAnchorYaw=new Quaternion[4],quartzStepYaw=new Quaternion[4],quartzPoseYaw=new Quaternion[4];
 bool quartzStanceActive;
 int quartzStepPair=-1;
 float quartzStepTime;
 static int QuartzPair(int i)=>(i==0||i==3)?0:1;
 static float QuartzFlatDelta(V a,V b){V d=a-b;d.y=0;return d.magnitude;}
 void ResetQuartzStance(){quartzStanceActive=false;quartzStepPair=-1;quartzStepTime=0;}
 BeastFrame PlantQuartzTurn(Mob boss,Rules.Move before,float dt,BeastFrame f){
  var rig=boss.bossRig;var root=rig.root;
  if(!rig.quartz||!naturalMine||guardianMove!=Rules.Move.Wait||before!=Rules.Move.Wait||guardianImpact>0||boss.exposed||dt<=0||dt>.10f){ResetQuartzStance();return f;}
  V Foot(int i)=>i==0?f.foreL:i==1?f.foreR:i==2?f.hindL:f.hindR;
  V Legacy(int i)=>i==0?beastFL:i==1?beastFR:i==2?beastHL:beastHR;
  for(int i=0;i<4;i++)quartzDesired[i]=root.TransformPoint(rig.rest[quartzPaws[i]+"_paw"]+(Foot(i)-Legacy(i)));
  if(!quartzStanceActive){
   quartzStanceActive=true;
   for(int i=0;i<4;i++){quartzAnchor[i]=quartzDrawn[i]=quartzDesired[i];quartzAnchorYaw[i]=quartzPoseYaw[i]=root.rotation;}
  }
  if(quartzStepPair<0){
   float a=Max(QuartzFlatDelta(quartzAnchor[0],quartzDesired[0]),QuartzFlatDelta(quartzAnchor[3],quartzDesired[3]));
   float b=Max(QuartzFlatDelta(quartzAnchor[1],quartzDesired[1]),QuartzFlatDelta(quartzAnchor[2],quartzDesired[2]));
   if(Max(a,b)>.12f){
    quartzStepPair=a>=b?0:1;quartzStepTime=0;
    for(int i=0;i<4;i++)if(QuartzPair(i)==quartzStepPair){quartzStepFrom[i]=quartzDrawn[i];quartzStepYaw[i]=quartzPoseYaw[i];}
   }
  }
  if(quartzStepPair>=0)quartzStepTime+=dt;
  float u=Clamp01(quartzStepTime/.17f);
  // Two diagonal feet support the torso while the other pair lifts. Keep
  // the visual IK correction inside the collision envelope and leg reach.
  for(int i=0;i<4;i++){
   bool swing=quartzStepPair>=0&&QuartzPair(i)==quartzStepPair;
   V want=quartzDesired[i],p;float rise=0;
   if(swing){p=V.Lerp(quartzStepFrom[i],want,BeastEase(u));rise=Sin(u*PI)*.13f;quartzPoseYaw[i]=Quaternion.Slerp(quartzStepYaw[i],root.rotation,BeastEase(u));}
   else{V shift=quartzAnchor[i]-want;shift.y=0;p=want+V.ClampMagnitude(shift,.23f);quartzPoseYaw[i]=quartzAnchorYaw[i];}
   if(!MineContactPoint(p,out _)){p=want;rise=0;quartzPoseYaw[i]=root.rotation;quartzAnchor[i]=want;quartzAnchorYaw[i]=root.rotation;}
   quartzDrawn[i]=p;
   V from=root.InverseTransformPoint(want),to=root.InverseTransformPoint(p);
   V v=Foot(i)+new V(to.x-from.x,rise,to.z-from.z);
   if(i==0)f.foreL=v;else if(i==1)f.foreR=v;else if(i==2)f.hindL=v;else f.hindR=v;
   if(swing&&u>=1){quartzAnchor[i]=want;quartzAnchorYaw[i]=root.rotation;}
  }
  if(quartzStepPair>=0&&u>=1){quartzStepPair=-1;quartzStepTime=0;}
  return f;
 }
 Mob beastVisualOwner;V beastPelvisRest;
 BeastFrame beastVisualFrame=beastNeutral,beastRecoveryStart=beastNeutral,beastWarningStart=beastNeutral;
 bool beastBraking;
 float beastChargeTravel;
 V beastNeckFollow,beastHeadFollow;
 // Follow the chest in two stages. Keep the authored frame and the IK
 // contact key independent of the visual lag, including on skipped frames.
 BeastFrame BeastFollowThrough(BeastFrame pose,float dt){
  V neck=pose.chest+pose.neck;
  beastNeckFollow=V.Lerp(beastNeckFollow,neck,1-Exp(-32*dt));
  V drawnNeck=neck+V.ClampMagnitude(beastNeckFollow-neck,8);
  V head=drawnNeck+pose.head;
  beastHeadFollow=V.Lerp(beastHeadFollow,head,1-Exp(-24*dt));
  pose.neck=drawnNeck-pose.chest;
  pose.head+=V.ClampMagnitude(beastHeadFollow-head,9);
  return pose;
 }
 void InitBeastPose(Mob boss){
  if(beastVisualOwner==boss)return;
  beastVisualOwner=boss;beastPelvisRest=boss.bossRig.joints["pelvis"].localPosition;
  beastVisualFrame=beastRecoveryStart=beastWarningStart=beastNeutral;beastBraking=false;beastChargeTravel=0;ResetQuartzStance();ResetBeastEffects();
  beastNeckFollow=beastHeadFollow=V.zero;ResetBeastSteps();
 }
 void ApplyBeastFrame(Mob boss,BeastFrame f){
  var rig=boss.bossRig;var root=rig.root;var j=rig.joints;
  rig.Reset();j["pelvis"].localPosition=beastPelvisRest+f.pelvis;
  rig.Rotate("chest",f.chest.x,f.chest.y,f.chest.z);rig.Rotate("neck",f.neck.x,f.neck.y,f.neck.z);
  rig.Rotate("head",f.head.x,f.head.y,f.head.z);rig.Rotate("jaw",f.jaw);
  for(int k=1;k<=4;k++)rig.Rotate("tail_0"+k,Sin(time*2.1f-k*.6f)*3+f.tail*.25f,f.tail*(.35f+k*.13f),0);
  Leg("fore_L",f.foreL,true,1);Leg("fore_R",f.foreR,true,-1);
  Leg("hind_L",f.hindL,false,1);Leg("hind_R",f.hindR,false,-1);
  void Leg(string name,V target,bool front,int side){
   float baseY=front?.290f:.332f,air=Max(0,target.y-baseY);
   if(rig.quartz){
    var legacy=front?(side>0?beastFL:beastFR):(side>0?beastHL:beastHR);
    target=rig.rest[name+"_paw"]+(target-legacy);
    baseY=rig.PawSole(name+"_paw",baseY);
   }
   V p=root.TransformPoint(target);
   if(naturalMine&&MineContactPoint(p,out float floor))p.y+=Clamp(floor+baseY+air-p.y,-.28f,.28f);
   var paw=j[name+"_paw"];
   SolveGaleLimb(j[name+"_upper"],j[name+"_shin"],paw,p,root.TransformDirection(new V(.13f*side,0,-1)));
   // Orient the rigid claw independent of the folded shin, avoiding claws
   // sticking into the cave on grounded contact. Lifted claws open slightly.
   int i=front?(side>0?0:1):(side>0?2:3);Quaternion yaw=quartzStanceActive?quartzPoseYaw[i]:root.rotation;
   paw.rotation=yaw*Quaternion.Euler(-Min(24,air*28),side*Min(11,air*12),0);
  }
 }
 partial void GuardianNativePose(Mob boss,Rules.Move before,float dt,ref bool posed){
  if(boss.bossRig==null||!boss.bossRig.beast)return;InitBeastPose(boss);posed=true;
  float u=1-Clamp01(guardianTimer/Max(.01f,guardianDuration));BeastFrame f=beastNeutral;
  if(before==Rules.Move.ChargeWarning&&guardianMove==Rules.Move.Charge)beastChargeTravel=0;
  if(before==Rules.Move.Charge||guardianMove==Rules.Move.Charge)beastChargeTravel=Flat(boss.center-QuarryCenter-guardianFrom).magnitude;
  if(guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.SweepWarning||guardianMove==Rules.Move.SlamWarning){
   if(before!=guardianMove||guardianImpact>=.159f)beastWarningStart=beastVisualFrame;
   f=BeastFrame.Mix(beastWarningStart,BeastWarning(guardianMove,guardianClaw,u),BeastEase((guardianDuration-guardianTimer)/.18f));
  }
  else if(guardianMove==Rules.Move.Pounce){
   float fly=Clamp01(1-guardianTimer/.42f);
   if(fly<=0)f=BeastFrame.Mix(beastNeutral,leapCoil,BeastEase((guardianDuration-guardianTimer)/(guardianDuration-.42f)));
   else f=fly<.42f?BeastFrame.Mix(leapCoil,leapReach,BeastEase(fly/.42f)):BeastFrame.Mix(leapReach,beastSlamHit,BeastEase((fly-.42f)/.58f));
  }
  else if(guardianMove==Rules.Move.Shock)f=BeastFrame.Mix(beastSlamFollow,beastNeutral,BeastEase(u));
  else if(guardianMove==Rules.Move.Charge)f=BeastFrame.Mix(beastChargeLoad,BeastRun(beastChargeTravel),BeastEase(beastChargeTravel/.44f));
  else if(guardianMove==Rules.Move.Recovery){
   if(before!=Rules.Move.Recovery){beastRecoveryStart=beastVisualFrame;beastBraking=before==Rules.Move.Charge;}
   var rest=boss.exposed?beastStunned:beastNeutral;
   float elapsed=guardianDuration-guardianTimer;
   f=beastBraking?(elapsed<.13f?BeastFrame.Mix(beastRecoveryStart,beastChargeBrake,BeastEase(elapsed/.13f)):BeastFrame.Mix(beastChargeBrake,rest,BeastEase((elapsed-.13f)/.45f))):BeastFrame.Mix(beastRecoveryStart,rest,BeastEase(elapsed/.36f));
   if(boss.exposed&&guardianTimer<.42f)f=BeastFrame.Mix(f,beastNeutral,BeastEase(1-guardianTimer/.42f));
  }else if(guardianMove==Rules.Move.Wait&&before==Rules.Move.Recovery)f=beastVisualFrame;
  if(guardianImpact>0){
   float q=1-Clamp01(guardianImpact/.16f);
   f=BeastFrame.Mix(BeastAfter(guardianLastStrike,guardianLastClaw,q),f,BeastEase(q));
   if(q<.01f&&guardianMove==Rules.Move.Recovery)beastRecoveryStart=BeastAfter(guardianLastStrike,guardianLastClaw,.35f);
  }
  f=PlantQuartzTurn(boss,before,dt,f);beastVisualFrame=f;
  ApplyBeastFrame(boss,BeastFollowThrough(f,dt));
#if UNITY_EDITOR
  if(qaQuietBeast==boss){
   if(guardianWarn!=null)guardianWarn.GetComponent<Renderer>().enabled=false;
   return;
  }
#endif
  BeastSteps(boss,dt);PaintBeastEffects(boss,before,dt,u);
 }
}
