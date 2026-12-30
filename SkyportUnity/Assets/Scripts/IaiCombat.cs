using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 enum IaiMove { Draw, Moon, Flash }
 const float IaiFull=3f,IaiFinal=1.30f,IaiTap=.202f,IaiSeat=.41f,IaiRecover=.515f;
 static readonly float[] iaiBeats={.214f,.298f,.382f,.466f,.55f,.634f,.718f,.802f,.886f,.97f,1.054f,1.138f,IaiFinal};
 static readonly float[] iaiAngles={24,-49,74,-9,42,-65,7,-32,60,-17,35,-77,-38};
 IaiMove iaiMove;
 float iaiContact,iaiFlashRequest,iaiDash,iaiGripStart;
 int iaiBeat;
 bool iaiDashStopped,iaiMouse,iaiQueuedHold;
 V iaiFacing;
 Quaternion iaiTurnStart;
 float IaiEnd=>(iaiMove==IaiMove.Flash?IaiFinal:iaiContact)+IaiRecover;
 float NextIaiContact=>iaiMove==IaiMove.Flash&&iaiBeat<iaiBeats.Length?iaiBeats[iaiBeat]:iaiContact;
 bool IaiBusy=>act==Act.Iai||iaiMoonLive||iaiFlashRequest>0||iaiMouse||attackRequest>0||iaiLightActive;
 float IaiCharge=>act==Act.Iai&&iaiMove==IaiMove.Moon&&current.t<IaiFull?Clamp01((current.t-.14f)/(IaiFull-.14f)):0;
 bool IaiWakeActive=>!QuietIai&&(iaiMove!=IaiMove.Flash?Abs(current.t-iaiContact)<.075f:
  Abs(current.t-iaiBeats[0])<.073f||Abs(current.t-IaiFinal)<.074f);
 void ResetIai(){
  if(act==Act.Iai)Play(Act.Idle,.08f);
  if(iaiSteel&&UsingIai){
   attackRequest=0;attackFinger=-1;touchHeld=false;points=0;if(glint)glint.enabled=false;
  }
  iaiMouse=iaiQueuedHold=false;iaiFlashRequest=iaiPunch=iaiGripStart=0;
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
  if(!held){iaiMove=IaiMove.Draw;iaiContact=Clamp(t+.142f,IaiTap,IaiFull);}
 }
 void BeginIai(Vector2 axis,V direction,Mob target,bool held){
  if(page!=0||inspect||FishingActive||bucketMenu||WorkingHere||!Ready&&!SkillFollowReady())return;
  bool flash=iaiFlashRequest>0&&Katana.intent>=IntentMax;
  bool manual=attackRequest>0||iaiQueuedHold&&held;
  if(!flash&&!manual&&(!autoFight||target==null||safeJump>0||held||walking!=null))return;
  iaiQueuedHold=false;
  if(walking!=null)Halt();
  bool counter=!flash&&manual&&CounterReady(axis);
  V aim=Flat(direction);
  if(counter){aim=Flat(counterTarget.obj.position-hero.position);counterTime=0;}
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
  iaiTurnStart=hero.rotation;
  velocity=V.zero;chain=impacts=0;stance=0;attackRequest=iaiFlashRequest=0;
  iaiBeat=0;iaiDash=0;iaiDashStopped=false;
  iaiMove=flash?IaiMove.Flash:held&&manual&&!counter?IaiMove.Moon:IaiMove.Draw;
  iaiContact=flash?iaiBeats[0]:iaiMove==IaiMove.Moon?IaiFull:IaiTap;
  if(flash){
   Katana.intent=0;immune=Max(immune,.32f);Persist();
  }
  Play(Act.Iai,.085f);
 }
 static void IaiStrokePose(float t,out float yaw,out float tilt){
  int k=0;
  while(k<iaiBeats.Length-1&&t>iaiBeats[k]+.039f)k++;
  float u=IaiEase(iaiBeats[k]-(k==12?.092f:.043f),iaiBeats[k]+(k==12?.067f:.039f),t);
  float sign=k%2==0?1:-1;
  yaw=sign*Lerp(-63,k==12?107:63,u);
  float from=k==0?-12:-Sin(iaiAngles[k-1]*Deg2Rad)*sign*42;
  tilt=Lerp(from,Sin(iaiAngles[k]*Deg2Rad)*sign*42,u);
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
 void StepIaiDash(float before,float after){
  bool flash=iaiMove==IaiMove.Flash;
  float turnTime=flash?.056f:.086f;
  if(before<turnTime)hero.rotation=Quaternion.Slerp(iaiTurnStart,Quaternion.LookRotation(iaiFacing),IaiEase(0,turnTime,after));
  if(iaiDashStopped)return;
  float stride=flash?2.35f:iaiMove==IaiMove.Moon?.43f:.32f;
  float launch=flash?.056f:iaiContact-.115f,plant=flash?.245f:iaiContact+.03f;
  float delta=stride*(IaiEase(launch,plant,after)-IaiEase(launch,plant,before));
  if(delta<=0)return;
  V start=hero.position;
  float allowed=IaiLimit(start,iaiFacing,delta);
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   V d=m.obj.position-start;float along=V.Dot(iaiFacing,d);
   if(along<=0||Abs(d.y)>1.5f||Abs(V.Dot(hero.right,d))>TideTargetRadius(m)+.34f)continue;
   allowed=Min(allowed,Max(0,along-GaleStop(m)));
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
 float iaiPunch,iaiPunchSize;
 void TickIai(float dt,float before,bool simulate){
  if(page!=0||inspect||!simulate||FishingActive||bucketMenu)return;
  AdvanceIaiLight(dt);
  float shortStep=dt,longStep=dt;
  if(act==Act.Iai){
   float t=current.t;
   bool flash=iaiMove==IaiMove.Flash;
   if(flash&&iaiDash>.045f){
    if(before<.119f&&t>=.119f)IaiGhost(0);
    if(before<.184f&&t>=.184f)IaiGhost(1);
   }
   if(iaiMove==IaiMove.Moon&&before<.31f&&t>=.31f)Cue(18);
   if(before<iaiContact-.126f&&t>=iaiContact-.126f&&!checking&&!probe)
    SampleSound(64,1,QuietIai?11:22);
   if(before<iaiContact-.059f&&t>=iaiContact-.059f){
    BladeSound(iaiMove==IaiMove.Moon?3:2,false,false);
    IaiGlint(iaiSaya.position,false);
   }
   if(flash){
    while(iaiBeat<iaiBeats.Length&&t>=iaiBeats[iaiBeat]){
     IaiCross(iaiBeat,t-iaiBeats[iaiBeat]);iaiBeat++;
    }
   }else if(before<iaiContact&&t>=iaiContact){
    bool full=iaiMove==IaiMove.Moon;
    if(full){LaunchMoon(iaiFullWave);longStep=t-iaiContact;}
    else{LaunchMoon(iaiDrawWave);shortStep=t-iaiContact;}
    if(InParkHouse)CottageCut();
   }
   float seat=(flash?IaiFinal:iaiContact)+IaiSeat;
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
  float reach=IaiLimit(origin,iaiFacing,2.65f);
  float focus=Min(reach,1.28f),best=3f;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   V d=m.obj.position-origin;float f=V.Dot(iaiFacing,d);
   if(f<0||f>reach||f>=best||Abs(d.y)>1.4f||Abs(V.Dot(hero.right,d))>1.05f||!IaiClear(origin,m.obj.position))continue;
   best=focus=f;
  }
  V mid=origin+iaiFacing*focus+V.up*(.79f+.085f*Sin(index*5));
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
  bool hit=false;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||!IaiContact(m,a,b,heavy?.40f:.23f,out var contact)||!IaiClear(origin,m.obj.position))continue;
   hit|=IaiHit(m,contact,iaiFacing,IaiMove.Flash,heavy);
   if(m.hp==0)FinishSwordKill(m,iaiFacing);
  }
  if(hit&&(heavy||index==0||index==6))IaiImpact(heavy?3:1,heavy?.082f:.012f);
 }
 void IaiImpact(int stage,float hold){
  BladeSound(stage,false,true);
  if(hold>=.04f&&!checking&&!probe)SampleSound(25,4,stage==3?51:38);
  if(!QuietIai&&hold>=.04f){
   iaiPunch=.138f;iaiPunchSize=stage==3?1:.72f;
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
  if(TrialBoss&&m.maxHp>5&&step<(trial==7||trial==9?3:1)){
   if(trial==4&&crabMove==CrabMove.Stuck&&move==IaiMove.Draw&&++shellHits>=3)BreakShell(m);
   EmitImpact(m,stage,true,point);return false;
  }
  int power=heavy?5:move==IaiMove.Moon?4:1;
  if(m.exposed&&(move!=IaiMove.Flash||heavy))power++;
  m.lastImpact=stage;m.lastDamage=Min(power,m.hp);m.hp-=m.lastDamage;
  if(QuarryGuardian(m))GuardianHealth(m);
  bool accent=move!=IaiMove.Flash||heavy||iaiBeat%3==0;
  if(accent){
   EmitImpact(m,stage,false,point);
   IaiBurstAt(point,direction,stage==3);
   m.flash=.49f;Tint(m,1);
  }
  if(m.kind==0)m.cool=1.05f;
  if(m.windup<=0&&m.maxHp<=5&&m.bossRig==null){
   m.stun=Max(m.stun,move==IaiMove.Flash?.22f:.39f);
   if(move!=IaiMove.Flash||heavy){
    V push=(direction+V.Cross(V.up,direction)*(move==IaiMove.Draw?.41f:0)).normalized;
    SkillPush(m,push,IaiLimit(m.obj.position,push,stage==3?.36f:.235f));
   }
  }
  return m.lastDamage>0;
 }
}
