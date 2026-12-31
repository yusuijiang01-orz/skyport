using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 enum IaiMove { Draw, Moon, Flash }
 const float IaiFlashStart=.134f,IaiFull=3f,IaiFinal=1.30f,IaiTap=.202f,IaiSeat=.41f,IaiRecover=.515f;
 // Seven weight transfers. The other contacts are delayed cuts left by the blade.
 static readonly float[] iaiBeats={.270f,.355f,.416f,.474f,.636f,.712f,.773f,.837f,.916f,.980f,1.046f,1.112f,IaiFinal};
 static readonly float[] iaiAngles={24,31,-46,-12,-52,52,38,6,68,46,-36,16,-39};
 static readonly int[] iaiSwings={0,3,4,7,9,11,12};
 static bool IaiAccent(int index)=>index==0||index==4||index==7||index==12;
 IaiMove iaiMove;
 float iaiContact,iaiFlashRequest,iaiDash,iaiGripStart,iaiCameraSide;
 int iaiBeat,iaiCut,iaiPreviousCut;
 float iaiLinkTime;
 bool iaiDashStopped,iaiMouse,iaiQueuedHold;
 V iaiFacing;
 Quaternion iaiTurnStart;
 float IaiEnd=>(iaiMove==IaiMove.Flash?iaiFinish:iaiContact)+IaiRecover;
 float NextIaiContact=>iaiMove==IaiMove.Flash&&iaiBeat<iaiBeats.Length?iaiBeats[iaiBeat]:iaiContact;
 bool IaiBusy=>act==Act.Iai||iaiMoonLive||iaiFlashRequest>0||iaiMouse||attackRequest>0||iaiLightActive;
 float IaiCharge=>act==Act.Iai&&iaiMove==IaiMove.Moon&&current.t<IaiFull?Clamp01((current.t-.14f)/(IaiFull-.14f)):0;
 bool IaiWakeActive=>!QuietIai&&(iaiMove!=IaiMove.Flash?Abs(current.t-iaiContact)<.075f:
  Abs(current.t-iaiBeats[0])<.073f||Abs(current.t-iaiFinish)<.074f);
 void ResetIai(){
  if(act==Act.Iai)Play(Act.Idle,.08f);
  if(iaiSteel&&UsingIai){
   attackRequest=0;attackFinger=-1;touchHeld=false;points=0;if(glint)glint.enabled=false;
  }
  iaiMouse=iaiQueuedHold=false;iaiFlashRequest=iaiPunch=iaiGripStart=0;
  iaiJuggleTarget=null;ClearIaiSweep();
  iaiDrawWave.Clear();iaiFullWave.Clear();ClearIaiLight();
 }
 void RequestFlash(){
  if(!UsingIai||page!=0||inspect||Katana.intent!=IntentMax)return;
  // The button becomes live on the fifteenth contact, before the blade seats.
  iaiFlashRequest=.22f+(act==Act.Iai&&iaiMove==IaiMove.Draw?Max(0,IaiEnd-current.t):0);
 }
 void PrepareIai(float dt,bool held,V direction){
  if(!held||Down||act==Act.Hurt)iaiQueuedHold=false;
  iaiFlashRequest=Max(0,iaiFlashRequest-dt);
  if(act!=Act.Iai){iaiGripStart=0;return;}
  float t=current.t;
  if(iaiMove==IaiMove.Draw&&t>=iaiContact+.068f&&rollRequest>0&&cool<=0){
   ResetIai();velocity=iaiFrameLag=V.zero;return;
  }
  if(iaiMove==IaiMove.Draw&&iaiFlashRequest<=0&&t>=iaiContact+.085f&&t<=iaiContact+.274f&&
     (attackRequest>0||autoFight&&iaiDrawWave.hit&&!held)){
   // The blade stays free. Each input consumes exactly one buffer slot.
   iaiPreviousCut=iaiCut;
   if(iaiCut==4){
    // Rebase the clip clock at the end of each repeat. Do not replay
    // the draw or leave traces dated in the future.
    current.t=t=IaiTap+(t-iaiContact);iaiContact=IaiTap;
    traceHead=traceCount=0;iaiBlinkAt=-1;iaiCut=0;
   }
   iaiLinkTime=t;
   iaiCut++;iaiContact+=Max(iaiGaps[iaiCut],t-iaiContact+.16f);
   attackRequest=0;iaiQueuedHold=iaiDashStopped=false;
   PlanIaiBlink();
   return;
  }
  bool link=attackRequest>0||iaiFlashRequest>0;
  if(t>=IaiEnd||t>=IaiEnd-.045f&&(jumpRequest>0||rollRequest>0||direction.sqrMagnitude>.04f||link)){
   // Preserve the current grip when the next press is already queued.
   // Do not drop the elbow to the idle pose for one frame between cuts.
   iaiGripStart=link?1-IaiEase(IaiEnd-.10f,IaiEnd,t):0;
   Play(Act.Idle,.085f);return;
  }
  if(iaiMove!=IaiMove.Moon||t>=IaiFull)return;
  if(rollRequest>0&&cool<=0||jumpRequest>0){
   Play(Act.Idle,.06f);attackRequest=0;iaiQueuedHold=false;return;
  }
  if(direction.sqrMagnitude>.04f){
   if(t<.086f)iaiFacing=Flat(direction).normalized;
   else{Face(direction,dt);iaiFacing=Flat(hero.forward).normalized;}
  }
  // A release before the three-second contact is always a plain draw.
  if(!held){
   if(t>.095f)CaptureDrawStance();
   iaiMove=IaiMove.Draw;iaiContact=Clamp(t+.142f,IaiTap,IaiFull);PlanIaiBlink();
  }
 }
 void BeginIai(Vector2 axis,V direction,Mob target,bool held){
  if(page!=0||inspect||FishingActive||bucketMenu||WorkingHere||!Ready&&!SkillFollowReady())return;
  bool flash=iaiFlashRequest>0&&Katana.intent>=IntentMax;
  bool manual=attackRequest>0||iaiQueuedHold&&held;
  if(!flash&&!manual&&(!autoFight||target==null||safeJump>0||held||walking!=null))return;
  V landing=hero.position;
  Mob lockOn=flash?NearestFlashTarget(out landing):null;
  if(flash&&lockOn==null){
   iaiFlashRequest=0;iaiNoTargetUntil=time+1.15f;return;
  }
  iaiQueuedHold=false;
  if(walking!=null)Halt();
  bool counter=!flash&&manual&&CounterReady(axis);
  V aim=Flat(direction);
  if(flash)aim=Flat(lockOn.obj.position-hero.position);
  else if(counter){aim=Flat(counterTarget.obj.position-hero.position);counterTime=0;}
  else if((aim.sqrMagnitude<.04f||!manual&&!flash)&&target!=null&&
          (!manual||V.Dot(target.obj.position-hero.position,hero.forward)>0)&&IaiClear(hero.position,target.obj.position))
   aim=Flat(target.obj.position-hero.position);
  else if(manual&&aim.sqrMagnitude<.04f){
   // Help neutral taps find a visible target in front at the new reach.
   // Any deliberate stick input always wins.
   float best=3.54f;
   foreach(var m in ActiveEnemies){
    if(!IaiTarget(m))continue;
    V d=m.obj.position-hero.position;
    if(Abs(d.y)>1.4f)continue;
    d.y=0;float length=d.magnitude;
    if(length>=best||V.Dot(d,hero.forward)<.862f*length||!IaiClear(hero.position,m.obj.position))continue;
    best=length;aim=d;
   }
  }
  iaiFacing=aim.sqrMagnitude>.001f?aim.normalized:Flat(hero.forward).normalized;
  if(iaiFacing.sqrMagnitude<.01f)iaiFacing=V.forward;
  if(!IaiTarget(iaiJuggleTarget)||!iaiJuggleTarget.iaiFlight||
     V.Dot(Flat(iaiJuggleTarget.obj.position-hero.position).normalized,iaiFacing)<.85f)iaiJuggleTarget=null;
  iaiTurnStart=hero.rotation;
  if(!flash)CaptureDrawStance();
  iaiCameraSide=V.Dot(iaiFacing,View*V.right)<-.08f?-1:1;
  velocity=V.zero;chain=impacts=0;stance=0;attackRequest=iaiFlashRequest=0;
  iaiCut=iaiBeat=0;iaiBlinkAt=-1;iaiCrossed=false;iaiDash=0;iaiDashStopped=false;ClearIaiSweep();
  iaiMove=flash?IaiMove.Flash:held&&manual&&!counter?IaiMove.Moon:IaiMove.Draw;
  iaiContact=flash?iaiBeats[0]:iaiMove==IaiMove.Moon?IaiFull:IaiTap;
  if(flash){
   iaiBlinks=0;iaiFinish=IaiFinal;
   if(!StartFlashAt(lockOn,landing,IaiFlashStart)){iaiNoTargetUntil=time+1.15f;return;}
   iaiNoTargetUntil=0;
   immune=Max(immune,.32f);
  }
  else{iaiFrameLag=V.zero;if(iaiMove==IaiMove.Draw)PlanIaiBlink();}
  Play(Act.Iai,.085f);
  if(flash)current.t=IaiFlashStart;
 }
 static int IaiSwing(float t){
  int k=0;
  while(k+1<iaiSwings.Length&&t>(iaiBeats[iaiSwings[k]]+iaiBeats[iaiSwings[k+1]])*.5f)k++;
  return k;
 }
 // Match both endpoints at each reversal. The tip crosses forward on the
 // actual contact, even when the two halves have different amplitudes.
 static readonly float[] iaiStops={-85,108,-81,101,-86,93,-91,124};
 static readonly float[] iaiHeights={-18,24,34,-28,-23,30,39,-31};
 static void IaiStrokePose(float t,out float yaw,out float tilt){
  int k=IaiSwing(t);
  float dt=t-iaiBeats[iaiSwings[k]];
  float span=k==6?.076f:k<=2?.063f:.055f;
  float u=IaiEase(-span,span,dt);
  float sign=k%2==0?1:-1;
  yaw=dt<0?Lerp(iaiStops[k],0,2*u):Lerp(0,iaiStops[k+1],2*u-1);
  // The arm comes through the centre of the body before lifting again.
  tilt=Lerp(iaiHeights[k],iaiHeights[k+1],u)-
       (.5f*(iaiHeights[k]+iaiHeights[k+1])+sign*2)*4*u*(1-u);
 }
 // Walk the same occupancy data as TravelBy, including mine gates and standing columns.
 float IaiLimit(V from,V direction,float distance){
  if(distance<=0)return 0;
  if(ContinuousMine)return TideWallLimit(from,direction,distance);
  int steps=Max(1,CeilToInt(distance/.085f));
  float previous=0;
  for(int i=1;i<=steps;i++){
   float s=distance*i/steps;V p=from+direction*s;
   if(InQuarry){
    V d=p-QuarryCenter;if(Abs(d.x)>4.65f||Abs(d.z)>5.1f)break;
   }else if(CapitalExploring){
    V q=p-CapitalOrigin;if(capitalGrid==null||!capitalGrid.TryHeight(q.x,q.z,out _))break;
   }else if(!Free(p.x,p.z))break;
   previous=s;
  }
  return previous;
 }
 bool IaiClear(V from,V to){
  V d=Flat(to-from);float distance=d.magnitude;
  return distance<.01f||IaiLimit(from,d/distance,distance)>=distance-.005f;
 }
 V iaiFrameLag;
 void StepIaiDash(float before,float after){
  V from=hero.position;
  MoveIaiRoot(before,after);
  if(iaiMove!=IaiMove.Draw)return;
  if(iaiCut==0){
   // Let a single step happen inside the frame. Catch up once, after contact.
   iaiFrameLag=(drawOrigin-hero.position)*(1-IaiEase(.083f,.44f,after-iaiContact));
   return;
  }
  // Let the fighter travel across the frame. A crossing retains the old
  // camera origin for one step, then settles towards the centre of combat.
  V focus=IaiTarget(iaiMark)?V.ClampMagnitude(Flat(iaiMark.obj.position-hero.position)*.45f,.81f):V.zero;
  iaiFrameLag=V.Lerp(iaiFrameLag+from-hero.position,focus,1-Exp(-11*(after-before)));
 }
 void MoveIaiRoot(float before,float after){
  bool flash=iaiMove==IaiMove.Flash;
  float turnTime=flash?.056f:.086f;
  if(before<turnTime)hero.rotation=Quaternion.Slerp(iaiTurnStart,Quaternion.LookRotation(iaiFacing),IaiEase(0,turnTime,after));
  if(flash){
   iaiCameraLift=MoveTowards(iaiCameraLift,IaiLiftHeight,(after-before)*4.7f);
   StepIaiBlink(before,after);return;
  }
  iaiCrossed=false;
  if(iaiMove==IaiMove.Draw&&iaiCut>0){
   if(StepIaiFlank(before,after))return;
  }
  if(iaiDashStopped)return;
  float Step(float a,float b)=>IaiEase(a,b,after)-IaiEase(a,b,before);
  float delta=OpeningDraw?drawReach*Step(iaiContact-.135f,iaiContact-.022f):
   (iaiMove==IaiMove.Moon?.69f:iaiStrides[iaiCut])*Step(iaiContact-.104f,iaiContact+.019f);
  if(delta<=0)return;
  V start=hero.position;
  float allowed=IaiLimit(start,iaiFacing,delta);
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   V d=m.obj.position-start;float along=V.Dot(iaiFacing,d);
   if(along<=0||Abs(d.y)>1.5f||Abs(V.Dot(hero.right,d))>TideTargetRadius(m)+.34f)continue;
   // Small enemies sway by up to .36 m even in stun. Leave space for
   // the next sway and for the extended lead leg on a low landing.
   float gap=GaleStop(m)+(m.bossRig==null?.16f:0);
   allowed=Min(allowed,Max(0,along-gap));
  }
  // Stop at first contact. Do not bank blocked travel for the next step.
  for(float s=0;s<allowed;s+=.075f){
   float length=Min(.075f,allowed-s);
   V p=hero.position;TravelBy(iaiFacing*length);
   if((Flat(hero.position-p)-iaiFacing*length).sqrMagnitude>.000004f){
    hero.position=p;iaiDashStopped=true;break;
   }
  }
  iaiDash+=Flat(hero.position-start).magnitude;
  if(allowed<delta-.001f)iaiDashStopped=true;
 }
 static bool IaiTarget(Mob m)=>m!=null&&m.hp>0&&m.down<=0&&m.death<=0&&m.obj&&m.obj.gameObject.activeInHierarchy;
 static float IaiBody(Mob m)=>m.bossRig!=null?(m.bossRig.beast?.86f:.51f):m.crawlerRig!=null?.42f:.375f;
 static V WeaponBodyAxis(Mob m,V center,float height){
  float low=center.y+(m.bossRig!=null?.52f:.29f);
  float high=center.y+(m.bossRig!=null?1.54f:m.crawlerRig!=null||m.kind==0?.59f:1.02f);
  center.y=Clamp(height,low,high);
  return center;
 }
 // Closest approach to an upright enemy capsule, in world metres.
 static bool IaiContact(Mob m,V a,V b,float thickness,out V point){
  V center=m.obj.position,ab=b-a;
  float s=Clamp01(V.Dot(Flat(center-a),Flat(ab))/Max(.000001f,Flat(ab).sqrMagnitude));
  center=WeaponBodyAxis(m,center,a.y+s*ab.y);
  s=Clamp01(V.Dot(center-a,ab)/Max(.000001f,ab.sqrMagnitude));
  point=a+ab*s;
  float r=IaiBody(m)+thickness;
  return (point-center).sqrMagnitude<=r*r;
 }
 float iaiPunch,iaiPunchSize,iaiPunchTime,iaiPunchAngle;
 void TickIai(float dt,float before,bool simulate){
  if(page!=0||inspect||!simulate||FishingActive||bucketMenu)return;
  AdvanceIaiLight(dt);
  float shortStep=dt,longStep=dt;
  if(act==Act.Iai){
   float t=current.t;
   bool flash=iaiMove==IaiMove.Flash;
   bool sliding=iaiMove==IaiMove.Draw&&iaiPass.active&&iaiPass.progress<1;
   if(!sliding&&!iaiCrossed&&(!flash||iaiFinish==IaiFinal))RecordIaiSweep(before,t);
   if(iaiMove==IaiMove.Moon&&before<.31f&&t>=.31f)Cue(18);
   if(iaiCut==0&&(!flash||iaiFinish==IaiFinal)&&before<iaiContact-.126f&&t>=iaiContact-.126f&&!checking&&!probe)
    SampleSound(64,1,QuietIai?11:22);
   if((!flash||iaiFinish==IaiFinal)&&before<iaiContact-.059f&&t>=iaiContact-.059f){
    BladeSound(iaiMove==IaiMove.Moon||iaiCut==4?3:iaiCut==3?1:2,false,false);
    IaiGlint(iaiCut==0?iaiSaya.position:iaiSteel.TransformPoint(IaiTip),false);
   }
   if(flash){
    while(iaiFinish==IaiFinal&&iaiBeat<iaiBeats.Length&&t>=iaiBeats[iaiBeat]){
     if(iaiBeat==0){Katana.intent=0;Persist();}
     IaiCross(iaiBeat,t-iaiBeats[iaiBeat]);iaiBeat++;
    }
   }else if(before<iaiContact&&t>=iaiContact){
    bool full=iaiMove==IaiMove.Moon;
    if(full){LaunchMoon(iaiFullWave);longStep=t-iaiContact;}
    else{LaunchMoon(iaiDrawWave);shortStep=t-iaiContact;}
    if(InParkHouse)CottageCut();
   }
   float seat=(flash?iaiFinish:iaiContact)+IaiSeat;
   if(before<seat&&t>=seat){
    IaiGlint(iaiSaya.position,true);
    if(!checking&&!probe)SampleSound(64,1,QuietIai?15:31);
   }
  }
  if(iaiDrawWave.live)AdvanceMoon(iaiDrawWave,shortStep);
  if(iaiFullWave.live)AdvanceMoon(iaiFullWave,longStep);
 }
 void IaiCross(int index,float age){
  bool heavy=index==12;
  V origin=hero.position;
  // Center the real damage segment on the selected capsule, including
  // elevation changes, rather than guessing the height of a nearby mob.
  V body=iaiMark.obj.position;
  V mid=WeaponBodyAxis(iaiMark,body,body.y+(iaiMark.bossRig!=null?.96f:.52f)+.085f*Sin(index*5));
  float angle=iaiAngles[index]*Deg2Rad;
  V axis=(hero.right*Cos(angle)+V.up*Sin(angle)+iaiFacing*(index%2==0?.28f:-.28f)).normalized;
  float extent=heavy?1.95f:1.45f;
  V End(float sign){
   V offset=axis*(sign*extent);float distance=Flat(offset).magnitude;
   return mid+offset*(IaiLimit(mid,Flat(offset).normalized,distance)/Max(.001f,distance));
  }
  V a=End(-1),b=End(1);if(index%2!=0)(a,b)=(b,a);
  IaiLine(a,b,heavy,age);
  if(heavy)BladeSound(3,false,false);
  else if(!checking&&!probe)SampleSound(54+index%2,1,19);
  bool hit=false,kill=false;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||!IaiContact(m,a,b,heavy?.40f:.23f,out var contact)||!IaiClear(origin,m.obj.position))continue;
   hit|=IaiHit(m,contact,iaiFacing,IaiMove.Flash,heavy);
   if(m.hp==0){kill=true;FinishSwordKill(m,iaiFacing);}
  }
  if(hit&&(IaiAccent(index)||kill)){
   StartIaiStorm(iaiImpactPoint,angle,index,kill);
   IaiImpact(heavy?3:1,heavy?.103f:kill?.061f:index==0?.046f:.028f,angle);
  }
 }
 void IaiImpact(int stage,float hold,float angle=.19f){
  BladeSound(stage,false,true);
  if((hold>=.04f||iaiMove==IaiMove.Draw)&&!checking&&!probe)SampleSound(25,4,stage==3?51:38);
  if(!QuietIai){
   iaiPunchTime=stage==3?.226f:stage==2?.143f:.105f;
   iaiPunch=iaiPunchTime;iaiPunchAngle=angle;
   iaiPunchSize=hold>.09f?1:stage==3?.78f:stage==2?.42f:hold>.04f?.55f:.31f;
  }
  freeze=Max(freeze,hold);
 }
 bool IaiHit(Mob m,V point,V direction,IaiMove move,bool heavy){
  int stage=heavy||move==IaiMove.Moon?3:1;
  if(QuarryGuardian(m)&&step==0){
   // Only the final committed melee contact can crack recovery armor.
   if(move!=IaiMove.Flash||heavy||iaiBeat==0)GuardianArmoredHit(m,heavy?3:1,point);
   return false;
  }
  if(TrialBoss&&m.Heavy&&step<(trial==7||trial==9?3:1)){
   if(trial==4&&crabMove==CrabMove.Stuck&&move==IaiMove.Draw&&++shellHits>=3)BreakShell(m);
   EmitImpact(m,stage,true,point);return false;
  }
  int power=heavy?5:move==IaiMove.Moon?4:1;
  if(m.exposed&&(move!=IaiMove.Flash||heavy))power++;
  m.lastImpact=stage;m.lastDamage=Min(power,m.hp);m.hp-=m.lastDamage;
  if(QuarryGuardian(m))GuardianHealth(m);
  bool accent=move!=IaiMove.Flash||IaiAccent(iaiBeat)||m.hp==0;
  if(accent){
   EmitImpact(m,stage,false,point);
   IaiBurstAt(point,direction,stage==3);
   m.flash=.49f;Tint(m,1);
   if(m.crawlerRig!=null&&move==IaiMove.Draw){
    // Cache in world space. A crossing must not reverse a prior impulse.
    int cut=iaiDrawWave.cut;
    float yaw=cut%2==0?1:-1;
    V axis=V.Cross(V.up,direction);
    m.iaiTorque=direction*(yaw*(cut==4?32:18))+V.up*(yaw*14)+axis*(cut==1?-29:cut==2?23:-7);
    m.iaiRecoilTime=.21f;
   }
  }
  if(m.kind==0)m.cool=1.05f;
  if(m.windup<=0&&!m.Heavy&&m.bossRig==null){
   m.stun=Max(m.stun,move==IaiMove.Flash?.22f:.39f);
   if(!IaiLaunch(m,move,heavy,direction)&&(move!=IaiMove.Flash||heavy)){
    // On the short draw let the torso twist absorb the cut before the feet give.
    bool opening=move==IaiMove.Draw&&iaiDrawWave.cut==0;
    float side=opening?.28f:move==IaiMove.Draw?.79f:0;
    V push=(direction+V.Cross(V.up,direction)*side).normalized;
    float distance=opening?.18f:stage==3?.36f:move==IaiMove.Draw?.34f:.235f;
    SkillPush(m,push,IaiLimit(m.obj.position,push,distance));
   }
  }
  return m.lastDamage>0;
 }
}
