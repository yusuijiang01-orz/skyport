using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass{
 Transform hero,blade,weaponGrip;
 int renderedWeaponRank=-1;
 Color ivory=Hex(0xfff7e8),silver=Hex(0xe7e6f3),slate=Hex(0x20203b),teal=Hex(0x226484),skin=Hex(0xffd4c5);
 enum Act{Idle,Walk,Run,Sprint,Jump,Air,Land,Roll,Hurt,Fall,Rise,Knock,Guard,Combo,Recover1,Recover2,TideSkill,GaleSkill,CounterStep,AirStrike,Iai,Hammer,Wheel,Photon,Spear}
 class TrackData{
  public AnimationClipPlayable handle;
  public AnimationCurve travel;
  public float length,t,weight,from,offset;
  public bool loop;
 }
 PlayableGraph rig;
 AnimationMixerPlayable mixer;
 TrackData[] clips;
 Act act;
 TrackData current=>clips[(int)act];
 float blend,fadeTime,lift;
 bool Moving=>act==Act.Walk||act==Act.Run||act==Act.Sprint;
 bool Ready=>Moving||act==Act.Idle||act==Act.Guard;
 bool Recovering=>act==Act.Recover1||act==Act.Recover2;
 bool Flying=>act==Act.Jump||act==Act.Air||act==Act.AirStrike;
 bool Down=>act==Act.Knock||act==Act.Fall||act==Act.Rise;
 void Hero(){
  hero=Node("Mio",transform,V.zero);
  var model=Instantiate(Resources.Load<GameObject>("Mio/Mio"),hero,false);
  var animator=model.GetComponent<Animator>();
  animator.applyRootMotion=false;
  rig=PlayableGraph.Create("Mio");
  rig.SetTimeUpdateMode(DirectorUpdateMode.Manual);
  clips=new TrackData[System.Enum.GetNames(typeof(Act)).Length];
  mixer=AnimationMixerPlayable.Create(rig,clips.Length);
  AnimationPlayableOutput.Create(rig,"Mio",animator).SetSourcePlayable(mixer);
  for(int i=0;i<clips.Length;i++){
   bool tide=(Act)i==Act.TideSkill,gale=(Act)i==Act.GaleSkill,counter=(Act)i==Act.CounterStep,airStrike=(Act)i==Act.AirStrike;
   bool iai=(Act)i==Act.Iai||(Act)i==Act.Spear,smash=(Act)i==Act.Hammer,wheel=(Act)i==Act.Wheel||(Act)i==Act.Photon;
   string path="Mio/"+(iai?Act.Idle:tide||gale||smash||wheel?Act.Guard:counter?Act.Run:airStrike?Act.Air:(Act)i);
   var asset=Resources.Load<AnimationClip>(path);
   var p=AnimationClipPlayable.Create(rig,asset);
   p.SetSpeed(0);
   clips[i]=new TrackData{handle=p,length=tide?TideSkillRules.Duration:gale?GaleSkillRules.Duration:counter?CounterStepDuration:airStrike?.54f:asset.length,offset=tide||gale?.10f:counter?.12f:airStrike?.18f:0,travel=Resources.Load<Travel>(tide?"Mio/ComboTravel":path+"Travel").z,loop=!tide&&!gale&&!counter&&!airStrike&&asset.isLooping};
   if(iai||smash||wheel){clips[i].length=wheel||(Act)i==Act.Spear?86400:smash?HammerDuration:6;clips[i].loop=false;clips[i].offset=.10f;}
   rig.Connect(p,0,mixer,i);
  }
  clips[0].weight=1;
  var hand=System.Array.Find(model.GetComponentsInChildren<Transform>(),t=>t.name=="Grip");
  var all=model.GetComponentsInChildren<Transform>();
  for(int j=0;j<locks.Length;j++){
   var bone=System.Array.Find(all,t=>t.name=="Mantle.0"+(j+1));
   locks[j]=new Strand{bone=bone,rest=bone.localRotation};
  }
  weaponGrip=hand;SetupGalePose(all);
  RefreshWeaponVisual();
  var hoe=new Form();
  hoe.Pipe(V.back*.15f,V.forward,.028f,.024f,brown);
  hoe.Block(V.forward*.97f+V.left*.095f,new V(.27f,.035f,.14f),Hex(0xbad1cf));
  implement=hoe.Finish("Garden hoe",hand,toon);implement.gameObject.SetActive(false);
  SetupWake();SetupImpactVfx();SetupTideWave();SetupGaleFx();
  rig.Play();Play(Act.Idle,0);Sample(0,1);
 }
 Transform rankBlade;
 void RefreshWeaponVisual(){
  if(!weaponGrip)return;
  int rank=WeaponProgression.Rank(life.weaponRank);
  if(rank!=renderedWeaponRank||!rankBlade){
   blade=rankBlade;BuildRankBlade(rank);rankBlade=blade;
  }
  if(UsingIai&&!iaiSteel)BuildIai();
  if(UsingHammer&&!hammer)BuildHammer();
  if(UsingSpear&&!spearBody)BuildSpear();
  if(spearBody){
   spearBody.gameObject.SetActive(UsingSpear&&CanCarryWheel);
   if(UsingSpear)PoseSpear();
  }
  if(UsingPhoton&&!photonMetal)BuildPhoton();
  ShowPhoton();
  if(UsingWheel&&!wheelBody)BuildWheel();
  rankBlade.gameObject.SetActive(!UsesForgedWeapon&&BladeVisible);
  if(wheelBody){
   wheelBody.gameObject.SetActive(CarryWheel);
   if(UsingWheel)PoseWheel();
  }
  if(hammer){
   hammer.gameObject.SetActive(CarryHammer);
   if(UsingHammer)PoseHammer();
  }
  if(iaiSteel){
   iaiSteel.gameObject.SetActive(UsingIai);iaiSaya.gameObject.SetActive(UsingIai);
   if(UsingIai)PoseIai();
  }
  blade=UsingSpear?spearBody:UsingWheel?wheelBody:UsingHammer?hammer:UsingIai?iaiSteel:rankBlade;
  sword=blade.GetComponent<Renderer>();
 }
 void BuildRankBlade(int rank){
  if(blade!=null){
   blade.gameObject.SetActive(false);
   var f=blade.GetComponent<MeshFilter>();if(f!=null&&f.sharedMesh!=null){var old=f.sharedMesh;f.sharedMesh=null;Destroy(old);}
   Destroy(blade.gameObject);
  }
  // Fixed virtual sword reach across ranks: ornament and material change, not
  // misleading extra reach. Wake samples always follow this actual blade.
  var model=new Form();
  Color metal=rank==0?Hex(0xd2f4ff):rank==1?Hex(0xf2c180):rank==2?Hex(0xc6d4e1):rank==3?Hex(0x78deea):Hex(0x7dbcf7);
  Color rim=rank==4?Hex(0xe0ffff):rank==3?Hex(0xb7ffe8):Color.white;
  Color guard=rank==0?gold:rank==1?Hex(0xb7783f):rank==2?Hex(0xc1a16b):rank==3?Hex(0x57aabf):Hex(0xd4c2fa);
  model.Pipe(V.back*.15f,V.forward*.11f,.017f,.018f,slate);
  model.Pipe(V.back*.18f,V.back*.14f,.019f,.028f,guard);
  if(rank<2)model.Pipe(new V(0,-.12f,.12f),new V(0,.12f,.12f),.019f,.019f,guard);
  else for(int side=-1;side<=1;side+=2){
   model.Pipe(new V(0,0,.12f),new V(0,side*.095f,.115f),.025f,.019f,guard);
   model.Pipe(new V(0,side*.095f,.115f),new V(0,side*.15f,.19f),.019f,.005f,rim);
  }
  model.Ball(V.forward*.12f,new V(.035f,.051f,.055f),rank>=3?rim:teal);
  float width=.041f+rank*.0045f;
  model.Pipe(V.forward*.14f,V.forward*.93f,width,.023f,metal,4);
  model.Pipe(V.forward*.93f,V.forward*1.04f,.023f,0,rim,4);
  if(rank>0)for(int i=0;i<3;i++){
   float z=.22f+i*.17f;
   for(int side=-1;side<=1;side+=2)
    model.Ball(new V(side*.011f,0,z),new V(.007f,.012f,.028f),rank>=3?rim:guard);
  }
  if(rank==4)model.Ball(V.forward*.23f,new V(.05f,.055f,.096f),rim);
  blade=model.Finish(WeaponProgression.Name(rank),weaponGrip,toon);
  // The old mesh renderer is destroyed on upgrade; update the shadow caster
  // immediately so LateUpdate never uses a stale destroyed renderer.
  sword=blade.GetComponent<Renderer>();
  renderedWeaponRank=rank;
  blade.gameObject.SetActive(!UsesForgedWeapon&&BladeVisible);
 }
 bool bladeInRoll,bladeInJump;
 bool BladeVisible=>UsingSpear?CanCarryWheel:UsingPhoton?false:UsingWheel?CarryWheel:UsingHammer?CarryHammer:UsingIai||bladeInRoll&&act==Act.Roll||bladeInJump&&(Flying||act==Act.Land)||
  act==Act.Guard||act==Act.Combo||act==Act.TideSkill||act==Act.GaleSkill||
  act==Act.CounterStep||act==Act.AirStrike||Recovering||spinJump&&Flying||
  airStrikeUsed&&MineFocused&&(act==Act.Air||act==Act.Land);
 class Strand{
  public Transform bone;public Quaternion rest;
  public V offset,speed;
 }
 readonly Strand[] locks=new Strand[4];
 V lastHead;
 void FollowHair(float dt){
  // Damped secondary motion from the head's velocity, in character space.
  V head=locks[0].bone.position;
  var wind=dt>0?hero.InverseTransformDirection(V.ClampMagnitude((lastHead-head)/dt,7)):V.zero;
  lastHead=head;
  var goal=new V(Clamp(-wind.z*1.45f,-1.2f,10),0,wind.x*1.3f);
  if(Down||act==Act.Roll)goal=V.zero;
  for(int j=0;j<locks.Length;j++){
   var b=locks[j];
   float s=Min(dt,.034f);
   b.speed+=(goal-b.offset)*230*s;
   b.speed*=Exp(-14*s);
   b.offset+=s*b.speed;
   var q=b.bone.parent.rotation*b.rest;
   b.bone.rotation=hero.rotation*Quaternion.Euler(b.offset)*Quaternion.Inverse(hero.rotation)*q;
   goal=b.offset*.92f;
  }
 }
 void OnDestroy(){ReleaseSpear();ReleasePhoton();ReleaseWheel();ReleaseHammer();ReleaseIai();if(veil)Destroy(veil);if(anglingMat)Destroy(anglingMat);if(bookGrain)Destroy(bookGrain);if(island)Destroy(island);RoomLabReleaseCache();ReleaseBeastVisual();ReleaseNativeDwarfVisual();ReleaseImpactVfx();ReleaseTideWave();ReleaseGaleFx();ReleaseFields();if(rig.IsValid())rig.Destroy();}
 // Read-only QA instrumentation for normal-query offline touch play. This
 // call is compiled away in formal builds and never changes controller state.
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void ManualTrace(string step,int value=0){
  if(shared||checking||!MineFocused)return;
  Debug.Log(System.FormattableString.Invariant($"MANUAL_COMBAT event={step} value={value} real={Time.realtimeSinceStartupAsDouble:F3} frame={Time.frameCount} action={act} clip={current.t:F3} chain={chain} impact={impacts} auto={(autoFight?1:0)} hp={hp}"));
 }
 void Play(Act next,float duration){
  ManualTrace("play-"+next);
  if(next==Act.Roll)bladeInRoll=BladeVisible;
  if(next==Act.Jump)bladeInJump=BladeVisible;
  if(next==Act.Jump){airReturn=airFollow=false;impacts=0;}
  if(act==Act.GaleSkill&&next!=Act.GaleSkill)ResetGaleSkill(false);
  if(next==Act.Jump)Cue(4);
  if(next==Act.Land)BarefootContact(next);
  if(next==Act.Roll)Cue(6);
  if(next==Act.Roll||next==Act.Hurt||next==Act.Fall||next==Act.Knock||next==Act.Idle){
   points=0;if(glint)glint.enabled=false;
  }
  float phase=Moving?current.t/current.length:0;
  foreach(var c in clips)c.from=c.weight;
  act=next;blend=0;fadeTime=duration;
  current.t=Moving?phase*current.length:0;
 }
 // Retain time on outgoing clips so an interrupted crossfade stays continuous.
 void Sample(float dt,float rate){
  float footBefore=Moving?current.t/Max(.01f,current.length):0;
  float footAdvance=Moving?dt*rate/Max(.01f,current.length):0;
  blend=fadeTime>0?Min(1,blend+dt/fadeTime):1;
  float k=SmoothStep(0,1,blend);
  for(int i=0;i<clips.Length;i++){
   var c=clips[i];bool active=i==(int)act;
   c.weight=Lerp(c.from,active?1:0,k);
   mixer.SetInputWeight(i,c.weight);
   if(c.weight<=0&&!active)continue;
   c.t+=dt*(active?rate:1);
   if(c.loop)c.t%=c.length;else c.t=Min(c.t,c.length);
   c.handle.SetTime((i==(int)Act.TideSkill||i==(int)Act.GaleSkill||i==(int)Act.Hammer||i==(int)Act.Wheel||i==(int)Act.Photon)?c.offset:(i==(int)Act.Iai||i==(int)Act.Spear)?c.offset+c.t*.78f:i==(int)Act.CounterStep?c.offset+2.7f*c.t:c.offset+c.t);
  }
  rig.Evaluate(0);
  var tidePose=clips[(int)Act.TideSkill];PoseTide(tidePose.t,tidePose.weight);var galePose=clips[(int)Act.GaleSkill];PoseGale(galePose.t,galePose.weight);var counterPose=clips[(int)Act.CounterStep];PoseCounterStep(counterPose.t,counterPose.weight);var airPose=clips[(int)Act.AirStrike];PoseAirStrike(airPose.t,airPose.weight);GroundHeroFeet(dt);CarryBladeInRoll();FootstepAfterPose(dt,footBefore,footAdvance);
  if(UsingIai)PoseIai();
  if(UsingSpear)PoseSpear();
  if(UsingPhoton)PosePhoton();
  FollowHair(dt);
  if(UsingHammer&&blade==hammer)PoseHammer();
  if(UsingWheel&&blade==wheelBody)PoseWheel();
  blade.gameObject.SetActive(BladeVisible);
 }
 Vector2 Axis(){
  if(page!=0)return Vector2.zero;
  var input=Vector2.ClampMagnitude(stick+new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),1);
  return Input.GetKey(KeyCode.LeftControl)?input*.43f:input;
 }
 bool Free(float x,float z){
  if(IsleWorld.Surface(x,z,out int islandId,out _))return IsleWorld.Open(islandId,x,z);
  if(ParkSurface(x,z))return !DoorBlocks(x,z)&&ParkWalkable(x,z);if(CausewayFloor(x,z))return true;
  if(z< -5){if(z< -56.55f||x< -12.2f||x>12.36f&&(Abs(z+31)>1.85f||x>24.65f))return false;}
  else if(Abs(x)>11||z>43||(!Bridge(x,z)&&Bank(x,z)<2.45f))return false;
  if(roomLabObject&&!RoomLabWalkable(x,z))return false;
  foreach(var a in walls)if(Abs(a.x-x)<a.z&&Abs(a.y-z)<a.w)return false;
  return true;
 }
 void TravelBy(V delta){
  V p=hero.position;
  if(ContinuousMine){MineTravel(delta);return;}
  if(InQuarry){
   V center=QuarryCenter;
   hero.position=new V(Clamp(p.x+delta.x,center.x-4.65f,center.x+4.65f),lift,Clamp(p.z+delta.z,center.z-5.1f,center.z+5.1f));
   return;
  }
  if(CapitalExploring){
   if(!WalkOutOfCity(p,delta))CapitalTravel(delta);
   return;
  }
  if(WalkIntoCity(p,delta))return;
  // Keep wall sliding, but don't skip a corner during rolls or a slow frame.
  int steps=Max(1,CeilToInt(Flat(delta).magnitude/.14f));
  delta/=steps;
  for(int step=0;step<steps;step++){
   if(Free(p.x+delta.x,p.z))p.x+=delta.x;
   if(Free(p.x,p.z+delta.z))p.z+=delta.z;
  }
  hero.position=At(p.x,p.z)+V.up*lift;
 }
 void Face(V direction,float dt){
  direction.y=0;
  if(direction.sqrMagnitude>.0001f)hero.rotation=Quaternion.RotateTowards(hero.rotation,Quaternion.LookRotation(direction),dt*(rollRecovery>0?330:690));
 }
 bool DodgeWindow=>act==Act.Roll&&current.t>=.06f&&current.t<=.46f;
 // One predicate drives actual counter acquisition and the manual HUD cue.
 bool CounterReady(Vector2 axis){
  if(page!=0||Down||Flying||act==Act.Hurt||act==Act.Combo||act==Act.CounterStep||axis.magnitude>=.3f||
     counterTime<=0||counterTarget==null||counterTarget.hp<=0||counterTarget.down>0)return false;
  V toward=counterTarget.obj.position-hero.position;
    float distance=Flat(toward).magnitude;
  if(Abs(toward.y)>1.55f||distance>=3.5f)return false;
  // Do not advertise a counter through a closed mine gate or solid rock.
  return !ContinuousMine||distance<=.20f||TideWallLimit(hero.position,Flat(toward)/distance,distance-.10f)>=distance-.20f;
 }
 const float CounterStepDuration=.18f;
 V counterDirection,counterOrigin;float counterLimit;int counterChain;
 static float CounterProgress(float t)=>SmoothStep(0,1,Clamp01(t/CounterStepDuration));
 void BeginCounter(Vector2 axis){
  V toward=Flat(counterTarget.obj.position-hero.position);
  counterDirection=toward.sqrMagnitude>.0001f?toward.normalized:hero.forward;
  counterOrigin=hero.position;counterLimit=Clamp(toward.magnitude-1,0,1.8f);
  hero.rotation=Quaternion.LookRotation(counterDirection);velocity=V.zero;rollRecovery=0;counterTime=0;attackRequest=0;counterChain=1;stance=4;impacts=0;
  ManualTrace("counter-consumed");
  if(counterLimit>.04f)Play(Act.CounterStep,.065f);
  else{Play(Act.Combo,.065f);chain=counterChain;}
 }
 // Run supplies a real half-stride; the sword arm is separately authored as a
 // drawn-back preparation rather than the run's ordinary swinging hand.
 void PoseCounterStep(float t,float weight){
  if(weight<.001f||galeUpper==null||galeFore==null||galeHand==null||galeSpine==null)return;
  float amount=Clamp01(weight*SmoothStep(0,1,Clamp01(t/.055f)));
  V forward=hero.forward,right=hero.right,up=hero.up;
  galeSpine.rotation=Quaternion.AngleAxis(12*amount,right)*galeSpine.rotation;
  V shoulder=galeUpper.position;float reach=V.Distance(shoulder,galeFore.position)+V.Distance(galeFore.position,galeHand.position);
  V pull=shoulder-forward*reach*.25f+right*reach*.56f-up*reach*.55f;
  SolveGaleLimb(galeUpper,galeFore,galeHand,V.Lerp(galeHand.position,pull,amount),right-up*.45f);
  if(weaponGrip!=null){
   V bladeDir=(-forward+right*.40f+up*.18f).normalized;
   var orient=Quaternion.FromToRotation(weaponGrip.forward,bladeDir)*galeHand.rotation;
   galeHand.rotation=Quaternion.Slerp(galeHand.rotation,orient,amount);
  }
 }
 Mob CrawlerPursuitTarget(){
  if(!MineFocused||page!=0||autoFight)return null;
  Mob best=null;float limit=1.95f;
  foreach(var m in ActiveEnemies){
   if(!m.crawlerLaunch||m.hp<=0||m.down>0)continue;
   V toward=m.obj.position-hero.position;float dist=Flat(toward).magnitude;
   if(Abs(toward.y)>1.55f||dist>limit||dist>.01f&&V.Dot(hero.forward,Flat(toward)/dist)<.09f)continue;
   if(ContinuousMine&&dist>.20f&&TideWallLimit(hero.position,Flat(toward)/dist,dist-.1f)<dist-.20f)continue;
   best=m;limit=dist;
  }
  return best;
 }
 bool SpinPursuit=>act==Act.GaleSkill&&undertow&&CrawlerPursuitTarget()?.spinLift==true;
 bool PursuitJumpReady=>SpinPursuit||(act==Act.Combo&&impacts>0&&impacts<3||Recovering)&&CrawlerPursuitTarget()!=null;
 bool PursuitStrikeReady=>Flying&&!airStrikeUsed&&airTime<=.59f&&CrawlerPursuitTarget()!=null;
 const float AirStrikeDuration=.30f,AirStrikeContact=TideSkillRules.AirContact;
 bool airStrikeUsed,airStrikeHit,spinJump;
 void PoseAirStrike(float t,float weight){
  float raise=spinJump&&Flying&&!airStrikeUsed?SpinEase(airTime,0,.13f):0;
  if(weight+raise<.001f||galeUpper==null||galeFore==null||galeHand==null||galeSpine==null)return;
  if(raise>0)t=0;
  if(raise>0){CutArms(new V(.69f,.12f,.2f),new V(-.51f,-.21f,.46f),new V(94,26,-16),raise);return;}
  AirCuts(t,weight);
 }
 int hp=100,hits,chain,impacts;
 float rollRequest,jumpRequest,attackRequest,freeze,immune,stance,airTime;
 bool autoFight=true;
 V velocity,rollDir; float rollRecovery;
 bool SkillFollowReady()=>act==Act.TideSkill&&TideSkillRules.CanFollow(current.t,tideSkill.Released)||
  act==Act.GaleSkill&&current.t>=(undertow?.62f:.53f);
 // Consume only this frame's stride. Keep the wave origin in front of the
 // caster but behind the nearest body, including a moving guardian.
 void StepIntoCut(float stride){
  V side=V.Cross(V.up,tideDirection);
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0)continue;
   V d=m.obj.position-hero.position;float z=V.Dot(d,tideDirection);
   if(z<=0||Abs(d.y)>1.55f||Abs(V.Dot(d,side))>.48f+TideTargetRadius(m))continue;
   stride=Min(stride,Max(0,z-GaleStop(m)));
  }
  if(stride>0)TravelBy(tideDirection*TideWallLimit(hero.position,tideDirection,stride));
 }
 void Strike(){
  if(UsingSpear){RequestSpear();return;}
  if(UsingPhoton){RequestPhoton();return;}
  if(UsingWheel){if(!Flying&&!WheelBusy)attackRequest=.23f;return;}
  if(UsingHammer){if(!Flying&&act!=Act.Hammer)attackRequest=.24f;return;}
  if(UsingIai&&!Flying){
   iaiQueuedHold=true;
   if(act!=Act.Iai)attackRequest=.21f;
   else if(iaiMove==IaiMove.Draw&&current.t>=iaiContact-.045f&&current.t<=iaiContact+.274f)
    attackRequest=.15f;
   else if(current.t>IaiEnd-.27f||
           iaiMove!=IaiMove.Draw&&IaiLiftHeight>0&&current.t>=(iaiMove==IaiMove.Flash?iaiFinish:iaiContact)-.075f)
    attackRequest=IaiEnd-current.t+.13f;
   return;
  }
  if(Flying&&MineFocused){
   if(act==Act.AirStrike&&!airReturn&&!airFollow&&current.t<=.26f&&airTime+ReverseAir-current.t<.79f)
    attackRequest=.23f;
   else if(!airStrikeUsed&&airTime<=.59f)attackRequest=.23f;
   else if(airTime>.715f)attackRequest=.33f;
   return;
  }
  if(act==Act.Combo)chain=Min(3,chain+1);
  else if(act==Act.CounterStep)counterChain=Min(3,counterChain+1);
  else attackRequest=.23f;
 }
 void Injure(bool knock,int damage=7){
  if(Down||Flying||DodgeWindow)return;
  hp=Max(0,hp-damage);hurt=.4f;immune=.85f;freeze=.045f;inspect=false;
  velocity=V.zero;
  // After the invulnerable dash, incoming hits still cost health. A surviving
  // cast finishes its committed crossings. Death always interrupts the pose.
  if(hp>0&&act==Act.Iai&&iaiMove==IaiMove.Flash&&current.t<=iaiFinish)return;
  if(act==Act.TideSkill&&tideSkill.Casting){tideSkill.InterruptWindup();HideTideWave();}
  Play(hp==0?Act.Fall:knock?Act.Knock:Act.Hurt,.075f);
 }
 void Tick(float dt,Vector2 axis,bool attackHeld,bool simulate){
  // Keep the same elapsed time on slow frames. A fast edge can change
  // direction twice inside one WebGL frame, so sample the actual rig in steps.
  bool armed=UsingSpear&&(act==Act.Spear||attackRequest>0)||UsingPhoton||UsingWheel&&(WheelBusy||attackRequest>0)||UsingHammer||act==Act.GaleSkill||act==Act.TideSkill||act==Act.AirStrike||UsingIai&&(act==Act.Iai||attackRequest>0||iaiFlashRequest>0||iaiMoonLive);
  if(UsingSpear&&(page!=0||inspect||!CanCarryWheel)&&(act==Act.Spear||attackRequest>0||iaiLightActive))ResetSpear();
  if(UsingPhoton&&(page!=0||inspect||!CanCarryWheel)&&(act==Act.Photon||attackRequest>0||iaiLightActive))ResetPhoton();
  if(UsingWheel&&(page!=0||inspect||!CanCarryWheel)&&(WheelBusy||attackRequest>0||iaiLightActive))ResetWheel();
  if(UsingIai&&(page!=0||inspect||FishingActive||bucketMenu)&&IaiBusy)ResetIai();
  if(UsingHammer&&(page!=0||inspect||FishingActive||bucketMenu)&&(act==Act.Hammer||attackRequest>0))CancelHammerSwing();
  int n=armed&&UsingSpear?Clamp(CeilToInt(dt*100),1,10):armed?Clamp(CeilToInt(dt*55),1,5):1;
  for(int j=0;j<n;j++){
   float slice=dt/n;
   if(act==Act.Iai&&freeze<=0){
    float until=NextIaiContact-current.t;
    if(until>.00001f&&until<slice){
     MotionStep(until,axis,attackHeld,simulate);slice-=until;
    }
   }
   if(act==Act.Photon&&!photonHolding&&freeze<=0&&current.t<photonBeat&&current.t+slice>photonBeat){
    float first=photonBeat-current.t;
    MotionStep(first,axis,attackHeld,simulate);slice-=first;
   }
   if(act==Act.Wheel&&!wheelHeld&&current.t<wheelRelease&&freeze<=0&&current.t+slice>wheelRelease){
    float first=wheelRelease-current.t;
    MotionStep(first,axis,attackHeld,simulate);slice-=first;
   }
   if(act==Act.Hammer&&current.t<HammerContact&&freeze<=0&&current.t+slice>HammerContact){
    float first=HammerContact-current.t;
    MotionStep(first,axis,attackHeld,simulate);slice-=first;
   }
   MotionStep(slice,axis,attackHeld,simulate);
  }
 }
 void MotionStep(float dt,Vector2 axis,bool attackHeld,bool simulate){
  hammerCooldown=Max(0,hammerCooldown-dt);
  tideSkill.Cool(dt);galeSkill.Cool(dt);if(page!=0&&act==Act.TideSkill){ResetTideSkill(false);Play(Act.Idle,.08f);}
  if(page!=0&&(act==Act.GaleSkill||act==Act.CounterStep))Play(Act.Idle,.08f);
  if((page!=0||!MineFocused)&&act==Act.AirStrike)Play(Act.Air,.08f);
  rollRecovery=Max(0,rollRecovery-dt);cool-=dt;hurt-=dt;immune-=dt;stance-=dt;
  if(axis.magnitude>.1f||page!=0||rollRequest>0||jumpRequest>0||attackRequest>0||attackHeld||tideSkill.Requested||galeSkill.Requested)inspect=false;
  if(walking!=null&&(axis.magnitude>.1f||jumpRequest>0||attackRequest>0||attackHeld||rollRequest>0||tideSkill.Requested||galeSkill.Requested||Down))Halt();
  if(freeze>0){
   if(act==Act.Combo){freeze-=dt;return;}
   float paused=Min(dt,freeze);freeze-=paused;dt-=paused;
   // During a normal cut only the attacker and confirmed victims stop.
   if(simulate&&act==Act.Iai&&iaiMove==IaiMove.Draw&&iaiDrawWave.hit)
    Enemies(paused,true);
   if(dt<.00001f)return;
  }
  edgeBefore=new SwordSample(blade,UsingIai);
  var target=simulate?Enemies(dt):null;
  if(rollRecovery>0||walking!=null)target=null;
  safeJump-=dt;
  bool pressing=(attackHeld&&(act!=Act.Combo||current.t>.16f))||autoFight&&target!=null&&safeJump<=0;
  V direction=View*new V(axis.x,0,axis.y);
  float t=current.t;
  if(act==Act.CounterStep&&t>=current.length){
   Play(Act.Combo,.065f);chain=counterChain;impacts=0;attackRequest=0;stance=4;
   t=0;
  }
  if((act==Act.TideSkill||act==Act.GaleSkill)&&t>=current.length)Play(Act.Guard,.11f);
  if(act==Act.Combo){
   if(pressing)chain=3;
   if(chain==1&&t>=13f/30)Play(Act.Recover1,.09f);
   else if(chain==2&&t>=29f/30)Play(Act.Recover2,.09f);
   else if(t>=2.33f||(t>=1.94f&&axis.magnitude>.1f))Play(Act.Guard,.16f);
  }
  if(Recovering&&(current.t>.68f||current.t>.19f&&axis.magnitude>.1f))Play(Act.Guard,.13f);
  if(act==Act.Knock&&t>=current.length)Play(Act.Rise,.16f);
  if(act==Act.Fall&&t>=current.length){
   hp=100;
   if(InQuarry&&trial==4&&dockJourney){LoadQuarryRoom(1);Talk("船坞重试 · 货船已安全");}
   else if(ContinuousMine&&quarryStage>=2)RetryMineFight();
   else if(InQuarry)ExitQuarry("挑战失败 · 已撤回入口");
   else if(CapitalExploring||OnCauseway||CurrentIsle>=0)Talk("原地休整");
   else{hero.position=At(0,-53);orbit=0;Talk("已回到公寓休整");}
   Play(Act.Rise,.2f);
  }
  if((act==Act.Rise||act==Act.Hurt)&&current.t>=current.length-.06f||act==Act.Roll&&t>=1.18f||act==Act.Land&&t>=(airStrikeUsed&&MineFocused?(attackRequest>0?.105f:.18f):axis.magnitude>.1f?.32f:.77f))Play(Act.Idle,.14f);
  if(UsingIai)PrepareIai(dt,attackHeld,direction);
  if(UsingSpear)PrepareSpear(dt,attackHeld,direction);
  if(UsingPhoton)PreparePhoton(dt,attackHeld,direction);
  if(UsingWheel)PrepareWheel(dt,attackHeld,direction);
  if(act==Act.Hammer&&current.t>=HammerDuration)Play(Act.Idle,.095f);
  if(!UsesForgedWeapon&&attackRequest>0&&CounterReady(axis))BeginCounter(axis);
  if(rollRequest>0&&cool<=0&&(Ready||Recovering||act==Act.Combo||act==Act.Land||act==Act.TideSkill&&tideSkill.Released||act==Act.GaleSkill&&t>=(undertow?UndertowRules.End:GaleSkillRules.End))){
   // Commit the movement at takeoff. A small joystick release must not reverse the roll.
   V requested=direction.magnitude>.32f?direction.normalized:velocity.sqrMagnitude>1?velocity.normalized:hero.forward;
   rollDir=requested.normalized;
   rollRecovery=1.04f;attackRequest=jumpRequest=0;
   Play(Act.Roll,.14f);cool=.85f;rollRequest=0;velocity=V.zero;
  }else if(jumpRequest>0&&(Ready||Recovering||act==Act.Combo||t>=UndertowRules.End&&SpinPursuit)){
   spinJump=SpinPursuit;
   Play(Act.Jump,.105f);safeJump=.58f;airTime=0;jumpRequest=0;airStrikeUsed=false;airStrikeHit=false;
  }else if(UsingSpear){
   BeginSpear(direction,target,attackHeld);
  }else if(UsingPhoton){
   BeginPhoton(direction,target,attackHeld);
  }else if(UsingWheel){
   BeginWheel(direction,target,attackHeld);
  }else if(UsingHammer){
   if(attackRequest>0||pressing)BeginHammer(axis,direction,target);
  }else if(BeginGale(direction)){
   // Committed close-range thrust with its own cooldown and movement.
  }else if(BeginTide(direction)){
   // Independent active skill consumed its own buffer and cooldown.
  }else if(UsingIai){
   BeginIai(axis,direction,target,attackHeld);
  }else if((Ready||Recovering&&current.t>.25f)&&(attackRequest>0||pressing)||
           (attackRequest>0||attackHeld)&&SkillFollowReady()){
   Play(Act.Combo,.083f);chain=autoFight&&target!=null?3:1;attackRequest=0;stance=4;impacts=0;velocity=V.zero;
  }
  if(UsesSwordSkills&&Flying&&MineFocused&&page==0&&!airStrikeUsed&&attackRequest>0&&airTime>=.16f&&airTime<=.59f){
   airStrikeUsed=true;airStrikeHit=false;impacts=0;attackRequest=0;stance=3;
   Play(Act.AirStrike,.055f);
  }
  if(act==Act.AirStrike){
   if(!airReturn&&!airFollow&&attackRequest>0&&current.t>=.105f&&current.t<=.26f&&airTime+ReverseAir-current.t<.79f){
    airFollow=true;attackRequest=0;
   }
   if(current.t>=(airReturn?TideSkillRules.AirEnd:airFollow?.54f:AirStrikeDuration))Play(Act.Air,.085f);
  }
  attackRequest-=dt;jumpRequest-=dt;rollRequest-=dt;tideSkill.AgeRequest(dt);galeSkill.Age(dt);
  if(Flying){
   airTime+=dt;
   if(airTime>.34f&&act==Act.Jump)Play(Act.Air,.12f);
   float u=Clamp01((airTime-.13f)/.73f);lift=4.6f*u*(1-u);
   if(u>=1){
    if(airStrikeUsed){ManualTrace("air-land",RoundToInt(airTime*1000));}
    Play(Act.Land,.105f);lift=0;
   }
  }
  V step=V.zero;
  if(walking!=null&&Ready&&page==0){
   step=AutoDelta(4.1f*dt);
   direction=step.normalized;
   axis=new Vector2(direction.x,direction.z);
  }
  float speed=axis.magnitude<=.1f?0:axis.magnitude<.6f?1.13f:4.85f;
  if(step!=V.zero)speed=4.1f;
  float rate=1;
  if(Ready){
   var next=speed==0?(stance>0?Act.Guard:Act.Idle):speed<2?Act.Walk:Act.Run;
   if(act!=next)Play(next,.15f);
   if(Moving)rate=speed*current.length/Max(.1f,current.travel.Evaluate(current.length));
  }
  if(inspect)Face(V.back,dt);
  else if(act==Act.Roll){hero.rotation=Quaternion.RotateTowards(hero.rotation,Quaternion.LookRotation(rollDir),dt*380);rate=1.53f;}
  else if(ReturningBlade){
   // Even a full joystick reversal can finish before release.
   hero.rotation=Quaternion.Slerp(hero.rotation,Quaternion.LookRotation(tideDirection),
    dt/Max(.001f,TideSkillRules.AirRelease-current.t));
  }
  else if(act==Act.TideSkill){Face(tideDirection,dt);rate=1f;}
  else if(act==Act.GaleSkill){Face(galeDirection,dt);rate=1f;}
  else if(act==Act.CounterStep){Face(counterDirection,dt);rate=1f;}
  else if(act==Act.Combo){
   float frame=30*current.t;
   rate=Min(Abs(frame-7.5f),Min(Abs(frame-21.5f),Abs(frame-48)))<1.3f?.82f:1.14f;
   // Shorten only the committed three-hit bridge, after impact two's active
   // window and before the finisher's contact. Root curve and hit frames stay
   // authored; easing protects the visible anticipation and heavy hit-stop.
   if(chain==3&&frame>26&&frame<44){
    float bridge=SmoothStep(0,1,Clamp01((frame-26)/3f))*SmoothStep(0,1,Clamp01((44-frame)/4f));
    rate+=.94f*bridge;
   }
   if(target!=null&&current.t<1.64f)Face(target.obj.position-hero.position,dt);
  }else if(Ready||Flying)Face(direction,dt);
  V locomotionStart=hero.position;
  if(Ready||Flying||act==Act.Land){
   var aim=direction.normalized*speed;
   if(act==Act.Land)aim*=.36f;
   velocity=V.MoveTowards(velocity,aim,(Flying?11:32)*dt);
   if(walking!=null){velocity=V.zero;AutoStep(step);}else TravelBy(velocity*dt);
  }
  // In the natural mine, advance the locomotion animation by the
  // distance the controller actually moved (acceleration and rock contact).
  // Combat and airborne timings remain exactly authored.
  if(Moving&&(ContinuousMine&&naturalMine||roomLabObject&&RoomLabInside(hero.position))&&dt>.0001f){
   float actualSpeed=Flat(hero.position-locomotionStart).magnitude/dt;
   rate=Clamp(actualSpeed*current.length/Max(.1f,current.travel.Evaluate(current.length)),.12f,Max(.12f,rate*1.15f));
  }
  float before=current.t;
  if(act==Act.TideSkill&&dt>0)rate=TideSkillRules.PoseStep(before,dt)/dt;
  if(act==Act.GaleSkill&&!undertow)rate=1.18f;
  if(act==Act.TideSkill){
   float next=before+rate*dt;
   float stride=TideSkillRules.TravelAt(next)-TideSkillRules.TravelAt(before);
   if(stride>0)StepIntoCut(stride);
   if(TideSkillRules.CrossedContact(before,next))ManualTrace("tide-step-cm",RoundToInt(100*Flat(hero.position-tideStart).magnitude));
  }
  if(act==Act.Iai)StepIaiDash(before,before+dt);
  if(act==Act.Spear)StepSpear(before,before+dt);
  if(act==Act.Photon)StepPhoton(before,before+dt);
  Sample(dt,rate);
  if(act==Act.CounterStep){
   // Consume only this frame's travel. Blocked distance cannot accumulate and
   // be released later as a teleport. Existing MineTravel owns collision.
   float travel=counterLimit*(CounterProgress(current.t)-CounterProgress(before));
   if(travel>0)TravelBy(counterDirection*travel);
  }
  if(act==Act.Roll||act==Act.Combo||act==Act.Knock||act==Act.Fall||Recovering){
   float from=current.offset+before,to=current.offset+current.t;
   float dz=current.travel.Evaluate(to)-current.travel.Evaluate(from);
   if(act==Act.Combo&&target!=null&&dz>0)dz=Min(dz,Max(0,V.Distance(target.obj.position,hero.position)-1.05f));
   TravelBy(act==Act.Roll?rollDir*Max(0,dz):hero.forward*dz);
  }
  UpdateGale(before,current.t,simulate);
  SampleEdge(before);
  if(UsingIai)TickIai(dt,before,simulate);
  if(UsingHammer)TickHammer(dt,before,simulate);
  if(UsingSpear)TickSpear(dt,before,simulate);
  if(UsingPhoton)TickPhoton(dt,before,simulate);
  if(UsingWheel)TickWheel(dt,before,simulate);
  Wake(dt);UpdateTide(dt,before,simulate);
  TickCuts(simulate,before);
  if(carried!=null)HoldParcel();
 }
}
