using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rule=TideSkillRules;

public partial class Pass {
 // V1 is enabled only inside the original continuous mine, where collision
 // and two Boss armor rules are known. No new town damage or commodity rewards.
 readonly TideSkillState tideSkill=new();
 V tideDirection,tideOrigin,tideStart;
 bool tideStruck,tideBlocked,airReturn;
 float tideLift;
 bool ReturningBlade=>airReturn&&act==Act.AirStrike;
 float CrestHeight(float along)=>Rule.CrestLift(tideLift,along);
 int tideCast;float tideWakeLeft,tideCrestLeft;
 float tideCooldown=>tideSkill.CooldownLeft;
 void RequestTideSkill(){
  if(!UsesSwordSkills||!MineFocused||page!=0)return;
  FlashTouch(TouchTideSkill);
  tideSkill.Request();
 }
 bool CanChainTide()=>Ready||Recovering&&current.t>.19f||
  act==Act.Combo&&Rule.ComboCanChain(current.t,impacts)||act==Act.GaleSkill&&current.t>.56f;
 bool BeginTide(V direction){
  bool returning=act==Act.AirStrike&&airStrikeHit&&Rule.CanReturn(current.t,airTime);
  if(!MineFocused||page!=0||!tideSkill.TryBegin(returning||CanChainTide(),life.tideRank))return false;
  airReturn=returning;tideLift=0;
  tideWakeLeft=tideCrestLeft=0;HideTideGroundWake();
  V input=Flat(direction);
  tideDirection=input.sqrMagnitude>.1f?input.normalized:NeutralTideAim();
  if(tideDirection.sqrMagnitude<.01f)tideDirection=V.forward;
  attackRequest=0;chain=0;stance=3;
  if(returning){
   // Keep momentum and the sampled downstroke. Turn into the reverse cut.
   ManualTrace("air-tide-link");
  }else{
   hero.rotation=Quaternion.LookRotation(tideDirection);velocity=V.zero;
   Play(Act.TideSkill,.10f);
  }
  tideStart=hero.position;tideStruck=tideBlocked=false;return true;
 }
 // The neutral mobile skill button uses a modest aim cone, not a global
 // auto-lock. An intentional joystick direction stays authoritative.
 V NeutralTideAim(){
  V facing=Flat(hero.forward).normalized;if(facing.sqrMagnitude<.01f)facing=V.forward;
  V best=facing;float score=float.MaxValue;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0)continue;
   V delta=m.obj.position-hero.position,flat=Flat(delta);float distance=flat.magnitude;
   if(distance<.12f||distance>Rule.RankRange(tideSkill.CastRank)+TideTargetRadius(m)||Abs(delta.y)>1.55f)continue;
   V direction=flat/distance;float alignment=V.Dot(facing,direction);if(alignment<.70f)continue;
   if(TideWallLimit(hero.position,direction,distance)<distance-.15f)continue;
   float choice=distance*.35f+(1-alignment)*8f;
   if(choice<score){score=choice;best=direction;}
  }
  return best;
 }
 float TideTargetRadius(Mob m)=>m.bossRig!=null?(m.bossRig.beast?.55f:.40f):.30f;
 float TideWallLimit(V origin,V direction,float max){
  V local=origin-MineOrigin;
  float last=0;
  for(float r=.10f;r<=max+.1001f;r+=.10f){
   float t=Min(r,max);
   if(!MineWalkable(local.x+direction.x*t,local.z+direction.z*t,QuarryClear))break;
   last=t;if(t>=max)break;
  }
  return last;
 }
 void UpdateTide(float dt,float animationBefore,bool simulated){
  if(!MineFocused||page!=0){if(tideSkill.Requested||tideSkill.Casting||tideSkill.WaveActive)ResetTideSkill(false);HideTideWave();return;}
  bool releasedNow=false;
  float contact=airReturn?Rule.AirRelease:Rule.Contact;
  if(airReturn&&tideSkill.Casting&&!ReturningBlade){tideSkill.InterruptWindup();HideTideWave();}
  if(tideSkill.Casting&&(ReturningBlade||act==Act.TideSkill)&&animationBefore<contact&&current.t>=contact){
   tideLift=airReturn?lift:0;
   tideOrigin=hero.position-V.up*tideLift;
   float limit=TideWallLimit(tideOrigin,tideDirection,Rule.RankRange(tideSkill.CastRank));
   if(tideSkill.TryRelease(animationBefore,current.t,limit,contact)){
    Cue(9);tideCast++;releasedNow=true;ManualTrace("tide-release",(int)(limit*100+.5f));
   }
  }
  // In a frame skipping the release instant, advance the wave only by the
  // remaining timeline slice, not by a full frame in addition to windup.
  float waveDt=releasedNow?current.t-contact:dt;
  if(releasedNow){
   // The crest starts on the blade. Sweep through the contact span once,
   // retaining the original range and wall limit measured from the player.
   V tip=V.Lerp(edgeBefore.tip,edgeNow.tip,InverseLerp(animationBefore,current.t,contact));
   float reach=Clamp(V.Dot(tip-tideOrigin,tideDirection),0,tideSkill.Limit);
   waveDt+=reach/Rule.WaveSpeed;
  }
  if(tideSkill.Advance(waveDt,out float before,out float after)){
   if(simulated)TideHit(before,after);
   PaintTideWave(after);tideWakeLeft=.42f;PaintTideGroundWake(after,1);
   if(!tideSkill.WaveActive){tideCrestLeft=Rule.TerminalFade;ManualTrace("tide-end",(int)(after*100+.5f));}
  }else if(releasedNow&&tideSkill.WaveActive)PaintTideWave(0);
  else if(tideSkill.Casting&&ReturningBlade)PaintTideCharge(Rule.Contact*Clamp01((current.t-Rule.AirContact)/(Rule.AirRelease-Rule.AirContact)));
  else if(tideSkill.Casting&&act==Act.TideSkill)PaintTideCharge(current.t);
  else if(!tideSkill.WaveActive&&tideWakeLeft>0){
   // Only the water trail remains; skill distance and damage no longer advance.
   tideCrestLeft=Max(0,tideCrestLeft-dt);
   if(tideCrestLeft>0)PaintTideWave(tideSkill.Distance,tideCrestLeft/Rule.TerminalFade);
   else{if(tideRenderer!=null)tideRenderer.enabled=false;HideTideSpectacle();}
   tideWakeLeft=Max(0,tideWakeLeft-dt);
   if(tideWakeLeft>0)PaintTideGroundWake(tideSkill.Distance,tideWakeLeft/.42f);else HideTideGroundWake();
  }else if(!tideSkill.WaveActive)HideTideWave();
 }
 void TideHit(float before,float after){
  var right=V.Cross(V.up,tideDirection).normalized;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||m.lastSkill==tideCast)continue;
   var delta=m.obj.position-tideOrigin;
   float along=V.Dot(delta,tideDirection);
   float sample=Min(after,Max(before,along));
   V center=tideOrigin+tideDirection*sample;
   float floor=ContinuousMine&&naturalMine?MineGroundWorld(center):tideOrigin.y;
   if(!Rule.ContactAt(along,V.Dot(delta,right),m.obj.position.y-floor-CrestHeight(sample),before,after,tideSkill.Limit,(Rule.RankHalfWidth(tideSkill.CastRank)-Rule.HalfWidth)+(m.bossRig!=null&&m.bossRig.beast?.25f:0),TideTargetRadius(m)))continue;
   // The broad wave may not reach through rock pillars or shut gates at its
   // edges. Check the direct horizontal route to this specific victim too.
   var ground=Flat(delta);float length=ground.magnitude;
   if(length>.15f&&TideWallLimit(tideOrigin,ground/length,length)<length-.15f)continue;
   m.lastSkill=tideCast;
   bool armor=QuarryGuardian(m)&&step==0;
   var contact=m.obj.position+V.up*(m.bossRig!=null?.95f:.52f);
   m.lastImpact=3;EmitImpact(m,3,armor,contact,true);
   if(armor){
    // A ranged skill is NOT a qualifying third melee strike. Keep the
    // original break-by-pillar/three-finisher mechanic intact.
    if(!tideBlocked){tideBlocked=true;Cue(11);}
    m.lastDamage=0;Talk("护甲挡住潮刃 · 引冲锋撞柱");
    continue;
   }
   int damage=Rule.Damage(life.weaponRank,m.exposed,false);
   m.lastDamage=Min(m.hp,damage);m.hp=Max(0,m.hp-damage);if(QuarryGuardian(m))GuardianHealth(m);
   if(m.lastDamage>0){m.wetUntil=time+6f;EmitSkillSpectacleHit(contact,tideDirection,true);ManualTrace("tide-damage",m.lastDamage);}
   if(!tideStruck&&m.lastDamage>0){
    tideStruck=true;
    // A distant wave can land during a dodge or another action. Never
    // stall that action, or chain stops across a line of enemies.
    if(act==Act.TideSkill)freeze=Max(freeze,.055f);
    SkillRecoil(tideDirection,true);
   }
   m.flash=.49f;Tint(m,1);kick=Max(kick,.058f);
   if(m.maxHp<=5&&m.windup<=0){
    m.stun=Max(m.stun,.40f);
    SkillPush(m,tideDirection,.40f);
   }
   if(m.hp==0){
    if(m.warning!=null)m.warning.gameObject.SetActive(false);
    m.crawlerLaunch=false;m.death=.68f;m.anchor=m.obj.position;m.shove=tideDirection*.84f;
   }
  }
 }
 // One pooled cyan swept crescent and blade-bound gathering ribbon using the preexisting particle shader.
 // It follows the exact travelled distance, not a static decorative icon.
 const int TideSegments=24,TidePrimary=5,TideEcho=3,TideBands=TidePrimary+TideEcho;
 readonly V[] tideVertices=new V[(TideSegments+1)*TideBands];
 readonly Color32[] tideColors=new Color32[(TideSegments+1)*TideBands];
 Transform tideRoot;Mesh tideMesh;Material tideMaterial;MeshRenderer tideRenderer;
 void SetupTideWave(){
  var shader=Resources.Load<Shader>("ImpactSpark");if(shader==null||!shader.isSupported)return;
  tideRoot=Node("Tide blade wave",transform,V.zero);tideRoot.position=V.zero;tideRoot.rotation=Quaternion.identity;
  tideMesh=new Mesh{name="Pooled tide wave"};tideMesh.MarkDynamic();
  var indices=new int[TideSegments*(TideBands-2)*6];int n=0;
  for(int i=0;i<TideSegments;i++)for(int j=0;j<TideBands-1;j++){
   if(j==TidePrimary-1)continue; // disconnected strips, still one pooled draw
   int a=i*TideBands+j,b=a+TideBands;indices[n++]=a;indices[n++]=b;indices[n++]=b+1;indices[n++]=a;indices[n++]=b+1;indices[n++]=a+1;
  }
  tideMesh.vertices=tideVertices;tideMesh.colors32=tideColors;tideMesh.triangles=indices;
  tideRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=tideMesh;tideRenderer=tideRoot.gameObject.AddComponent<MeshRenderer>();
  tideMaterial=new Material(shader);tideRenderer.sharedMaterial=tideMaterial;
  tideRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;tideRenderer.receiveShadows=false;tideRenderer.enabled=false;
 }
 void CommitTideSurface(){
  tideMesh.vertices=tideVertices;tideMesh.colors32=tideColors;tideMesh.RecalculateBounds();tideRenderer.enabled=true;
 }
 // Energy gathers on the REAL blade and is canceled on interruption.
 // The same mesh is repurposed for the travelling wave at release.
 void PaintTideCharge(float t){
  if(tideMesh==null||blade==null)return;
  float q=Clamp01(t/Rule.Contact);
  float strength=q*q*(3-2*q);
  for(int i=0;i<=TideSegments;i++){
   float u=(float)i/TideSegments;
   float angle=u*PI*3.6f-q*PI*2;
   float taper=Sin(u*PI);
   for(int j=0;j<TidePrimary;j++){
    float v=(j-2)*.5f;
    float radius=(.08f+.16f*(1-q)+.035f*v)*taper+.035f;
    V local=new V(Cos(angle)*radius,Sin(angle)*radius,.18f+.82f*u);
    tideVertices[i*TideBands+j]=tideRoot.InverseTransformPoint(blade.position+blade.rotation*local);
    float alpha=(j==0||j==4?0:j==2?.90f:.40f)*taper*strength;
    tideColors[i*TideBands+j]=j==2?new Color(.83f,1,1,alpha):new Color(.10f,.78f,1,alpha);
   }
   for(int j=0;j<TideEcho;j++){
    float angle2=angle+PI*.88f,rad=(.12f+.11f*(1-q)+.024f*(j-1))*taper+.035f;
    V local=new V(Cos(angle2)*rad,Sin(angle2)*rad,.18f+.82f*u);
    tideVertices[i*TideBands+TidePrimary+j]=tideRoot.InverseTransformPoint(blade.position+blade.rotation*local);
    float a=Rule.HasEcho(tideSkill.CastRank)&&j==1?.64f*taper*strength:0;
    tideColors[i*TideBands+TidePrimary+j]=new Color(.66f,1,.95f,a);
   }
  }
  CommitTideSurface();PaintTideSpectacleCharge(t);
 }
 void PaintTideWave(float distance,float strength=1){
  if(tideMesh==null||!MineFocused)return;
  V right=V.Cross(V.up,tideDirection).normalized;
  for(int i=0;i<=TideSegments;i++){
   float u=2f*i/TideSegments-1,edge=1-u*u;
   // Raised central blade, tapering wings and broad luminous body.
   // Every point is bounded by actual collision-limited forward range.
   for(int j=0;j<TidePrimary;j++){
    float offset=j==0?-.83f:j==1?-.36f:j==2?-.09f:j==3?0:.035f;
    float along=Min(tideSkill.Limit,Max(0,distance+(offset-.33f*u*u)*(.6f+.4f*edge)));
    var world=tideOrigin+tideDirection*along+right*(u*Rule.RankHalfWidth(tideSkill.CastRank));
    if(ContinuousMine&&naturalMine)world.y=MineGroundWorld(world);else world.y=tideOrigin.y;
    float height=j==0?-.16f:j==1?-.10f:j==2?.08f:j==3?.19f:.23f;
    // Tilt the sword-wave instead of drawing a vertical luminous shield.
    world+=V.up*(CrestHeight(along)+.73f+.28f*u+.10f*edge+height*edge);
    tideVertices[i*TideBands+j]=tideRoot.InverseTransformPoint(world);
    float fade=Sin((i/(float)TideSegments)*PI)*(.45f+.55f*Clamp01(distance*9))*strength;
    Color color=j==0||j==4?new Color(.1f,.7f,1,0):j==2?new Color(.84f,1,1,.97f*fade):j==1?new Color(.06f,.65f,1,.42f*fade):new Color(.17f,.86f,1,.66f*fade);
    if(Rule.HasEcho(tideSkill.CastRank)&&j==2)color=new Color(.56f,1,.98f,.86f*fade);
    tideColors[i*TideBands+j]=color;
   }
   // Trained blade carries a second low crest within the very same collision
   // range. It is a travelling visual ridge only; TideHit still resolves once.
   bool echo=Rule.HasEcho(tideSkill.CastRank);
   float width=Rule.RankHalfWidth(tideSkill.CastRank),trail=Rule.EchoTrail(tideSkill.CastRank);
   for(int j=0;j<TideEcho;j++){
    float off=trail+(2-j)*.12f+.27f*u*u;
    float along=Min(tideSkill.Limit,Max(0,distance-off));
    V world=tideOrigin+tideDirection*along+right*(u*width*.93f);
    world.y=ContinuousMine&&naturalMine?MineGroundWorld(world):tideOrigin.y;
    world+=V.up*(CrestHeight(along)+.12f+edge*(j==0?.40f:j==1?.69f:.81f));
    tideVertices[i*TideBands+TidePrimary+j]=tideRoot.InverseTransformPoint(world);
    float alpha=echo&&j==1?(.70f+.08f*(tideSkill.CastRank-1))*Clamp01((distance-trail)*8)*(.25f+.75f*edge)*strength:0;
    tideColors[i*TideBands+TidePrimary+j]=new Color(.49f,1,.92f,alpha);
   }
  }
  CommitTideSurface();PaintTideSpectacleWave(distance,strength);
 }
 void HideTideWave(){if(tideRenderer!=null)tideRenderer.enabled=false;HideTideSpectacle();HideTideGroundWake();tideWakeLeft=tideCrestLeft=0;}
 void ResetTideSkill(bool resetCooldown){airReturn=false;tideLift=0;tideSkill.Cancel(resetCooldown);HideTideWave();}
 void ReleaseTideWave(){ReleaseTideSpectacle();ReleaseTideGroundWake();if(tideMesh!=null)Destroy(tideMesh);if(tideMaterial!=null)Destroy(tideMaterial);}
}
