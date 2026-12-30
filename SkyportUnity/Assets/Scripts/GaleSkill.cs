using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using G=GaleSkillRules;
public partial class Pass {
 readonly GaleSkillState galeSkill=new();
 bool galeStruck,galeBlocked;
 bool GaleUnlocked=>G.Unlocked(life.weaponRank);
 float galeCooldown=>galeSkill.CooldownLeft;
 V galeOrigin,galeDirection;float galeDistance,galeLimit;int galeCast;
 Transform galeHip,galeSpine,galeChest,galeUpper,galeFore,galeHand,galeLeftUpper,galeLeftFore,galeLeftHand,galeThighL,galeThighR,galeShinL,galeShinR,galeFootL,galeFootR;
 void SetupGalePose(Transform[] all){
  Transform Bone(string name)=>System.Array.Find(all,b=>b.name==name);
  galeHip=Bone("Hips");galeSpine=Bone("Spine");galeChest=Bone("Chest");
  galeUpper=Bone("UpperArm.R");galeFore=Bone("Forearm.R");galeHand=Bone("Hand.R");
  galeLeftUpper=Bone("UpperArm.L");galeLeftFore=Bone("Forearm.L");galeLeftHand=Bone("Hand.L");
  galeThighL=Bone("Thigh.L");galeThighR=Bone("Thigh.R");galeShinL=Bone("Shin.L");galeShinR=Bone("Shin.R");galeFootL=Bone("Foot.L");galeFootR=Bone("Foot.R");
 }
 // Independent thrust sequence: compression, rear-foot push, actual dash,
 // stretched sword arm and braking stride, then settled guard.
 // Root motion/contact remain entirely owned by UpdateGale.
 static readonly SkillPoseFrame[] galeFrames={
  new SkillPoseFrame(0,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero),
  new SkillPoseFrame(.075f,19,-13,.09f,-.04f,4,new V(.62f,-.46f,-.24f),new V(-.20f,-.12f,.74f),new V(142,-14,-12),new V(-.11f,.05f,.16f),new V(.08f,0,-.15f)),
  new SkillPoseFrame(.16f,26,-25,.20f,-.095f,8,new V(.60f,-.42f,-.41f),new V(-.15f,-.10f,.80f),new V(154,-11,-16),new V(-.11f,0,.22f),new V(.11f,0,-.26f)),
  new SkillPoseFrame(.205f,34,8,.22f,.08f,-2,new V(.14f,-.20f,.90f),new V(-.29f,-.32f,-.46f),new V(18,4,8),new V(-.10f,.11f,.36f),new V(.10f,.04f,-.27f)),
  new SkillPoseFrame(G.Contact,39,18,.20f,.14f,-6,new V(.06f,-.12f,.97f),new V(-.40f,-.31f,-.49f),new V(2,4,12),new V(-.10f,.16f,.35f),new V(.10f,.06f,-.30f)),
  new SkillPoseFrame(.34f,36,19,.14f,.15f,-7,new V(.06f,-.15f,.97f),new V(-.34f,-.34f,-.55f),new V(1,4,10),new V(-.11f,0,.29f),new V(.10f,.14f,-.20f)),
  new SkillPoseFrame(G.End,21,14,.18f,.09f,-3,new V(.10f,-.24f,.91f),new V(-.28f,-.34f,-.33f),new V(3,-3,10),new V(-.11f,0,.26f),new V(.11f,0,.10f)),
  new SkillPoseFrame(.58f,10,6,.07f,.02f,0,new V(.26f,-.43f,.66f),new V(-.29f,-.29f,.06f),new V(17,11,3),new V(-.07f,0,.08f),new V(.06f,0,.05f)),
  new SkillPoseFrame(G.Duration,0,0,0,0,0,new V(.30f,-.48f,.54f),new V(-.28f,-.27f,.51f),new V(26,26,0),V.zero,V.zero)
 };
 void PoseGale(float time,float weight){
  if(undertow)PoseUndertow(time,weight);
  else ApplySkillPose(galeFrames,time,weight,.065f,.59f,.28f);
 }
 // Re-solve the actual rigid segment lengths against a stable elbow/knee plane.
 static void SolveGaleLimb(Transform upper,Transform lower,Transform endBone,V target,V pole){
  if(upper==null||lower==null||endBone==null)return;
  V root=upper.position;
  float a=V.Distance(root,lower.position),b=V.Distance(lower.position,endBone.position);
  if(a<.025f||b<.025f)return;
  V dir=target-root;if(dir.sqrMagnitude<.0001f)return;
  float d=Clamp(dir.magnitude,Abs(a-b)+.002f,a+b-.002f);dir=dir.normalized;
  pole=(pole-dir*V.Dot(pole,dir)).normalized;
  if(pole.sqrMagnitude<.01f)pole=V.Cross(dir,V.up).normalized;
  if(pole.sqrMagnitude<.01f)pole=V.Cross(dir,V.right).normalized;
  float along=(a*a-b*b+d*d)/(2*d),height=Sqrt(Max(0,a*a-along*along));
  V elbow=root+dir*along+pole*height;
  upper.rotation=Quaternion.FromToRotation(lower.position-root,elbow-root)*upper.rotation;
  lower.rotation=Quaternion.FromToRotation(endBone.position-lower.position,root+dir*d-lower.position)*lower.rotation;
 }
 float GaleStop(Mob m)=>m.bossRig!=null?(m.bossRig.beast?1.88f:1.12f):.80f;
 void RequestGaleSkill(){
  if(!UsesSwordSkills||!MineFocused||page!=0||!GaleUnlocked)return;
  FlashTouch(TouchGaleSkill);galeSkill.Request(true);
 }
 bool BeginGale(V direction){
  bool available=Ready||Recovering&&current.t>.19f||act==Act.Combo&&TideSkillRules.ComboCanChain(current.t,impacts)||act==Act.TideSkill&&TideSkillRules.CanFollow(current.t,tideSkill.Released);
  if(!MineFocused||page!=0||!galeSkill.TryBegin(available,GaleUnlocked))return false;
  galeDirection=Flat(direction).sqrMagnitude>.1f?Flat(direction).normalized:Flat(hero.forward).normalized;
  if(galeDirection.sqrMagnitude<.01f)galeDirection=V.forward;
  galeOrigin=hero.position;galeDistance=0;galeLimit=0;galeCast++;galeStruck=galeBlocked=false;
  hero.rotation=Quaternion.LookRotation(galeDirection);velocity=V.zero;attackRequest=0;chain=0;stance=3;
  Play(Act.GaleSkill,.075f);ProgressionEvidence(undertow?"undertow-cast":"gale-cast");return true;
 }
 void UpdateGale(float before,float after,bool simulate){
  if(act!=Act.GaleSkill||!MineFocused||page!=0||!galeSkill.Casting){HideGaleFx();return;}
  if(undertow){SampleEdge(before);UpdateUndertow(before,after,simulate);return;}
  if(galeSkill.Commit(before,after)){
   Cue(9);galeOrigin=hero.position;galeDistance=0;galeLimit=TideWallLimit(galeOrigin,galeDirection,G.MaxTravel);
  }
  if(!galeSkill.Committed){if(galeRenderer!=null)galeRenderer.enabled=false;PaintGaleSpectacleCharge(after);return;}
  float desired=Min(galeLimit,G.TravelAt(after));
  if(desired>galeDistance){
   // Recheck the live lane: a moving enemy may enter after takeoff.
   V side=V.Cross(V.up,galeDirection);
   foreach(var m in ActiveEnemies){
    if(m.hp<=0||m.down>0)continue;
    V d=m.obj.position-hero.position;float ahead=V.Dot(d,galeDirection);
    if(ahead<=0||Abs(d.y)>1.35f||Abs(V.Dot(d,side))>G.HalfWidth+(m.bossRig!=null&&m.bossRig.beast?.18f:0))continue;
    galeLimit=Min(galeLimit,galeDistance+Max(0,ahead-GaleStop(m)));
   }
   TravelBy(galeDirection*Max(0,Min(desired,galeLimit)-galeDistance));
   galeDistance=Clamp(V.Dot(Flat(hero.position-galeOrigin),galeDirection),0,galeLimit);
  }
  if(before<G.End&&after>=G.End)ManualTrace("gale-step-cm",RoundToInt(galeDistance*100));
  SampleEdge(before);
  if(simulate&&G.ActiveWindow(before,after))GaleHit();
  if(after>=G.Start&&after<G.End+.19f){PaintGaleFx(after);if(galeDistance>.025f)PaintGaleSpectacleDash(after);}else HideGaleFx();
 }
 void GaleHit(){
  V right=V.Cross(V.up,galeDirection).normalized;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||m.lastGale==galeCast)continue;
   V d=m.obj.position-galeOrigin;
   float radius=m.bossRig!=null&&m.bossRig.beast?.91f:.54f;
   if(V.Dot(d,galeDirection)<0||Abs(V.Dot(d,right))>G.HalfWidth+radius||!EdgeContact(m,G.Contact,G.End,out V hit))continue;
   // Direct target visibility prevents narrow side hits across closed gates.
   V line=Flat(m.obj.position-hero.position);float distance=line.magnitude;
   if(distance>.15f&&TideWallLimit(hero.position,line/distance,distance)<distance-.15f)continue;
   ResolveSecondSkill(m,galeDirection,hit);
  }
 }
 void ResolveSecondSkill(Mob m,V direction,V hit){
   m.lastGale=galeCast;bool armor=QuarryGuardian(m)&&step==0;
   if(armor&&!undertow&&guardianMove==QuarryDuelRules.Move.Recovery){
    GuardianArmoredHit(m,3,hit);return;
   }
   m.lastImpact=3;EmitImpact(m,3,armor,hit);
   if(armor){if(!galeBlocked){galeBlocked=true;Cue(11);}m.lastDamage=0;Talk(undertow?"护甲挡住回旋":"护甲挡住风刃");return;}
   int damage=undertow?UndertowRules.Damage(life.weaponRank,m.exposed,false):G.Damage(life.weaponRank,m.exposed,false);m.lastDamage=Min(m.hp,damage);m.hp=Max(0,m.hp-damage);if(QuarryGuardian(m))GuardianHealth(m);
   if(m.lastDamage>0){EmitSkillSpectacleHit(hit,direction,false);ManualTrace(undertow?"undertow-damage":"gale-damage",m.lastDamage);}
   bool liftShell=undertow&&m.crawlerRig!=null&&m.bossRig==null&&!m.spitter&&
    UndertowRules.CanLift(m.hp,m.maxHp,m.windup,m.crawlerLaunch||m.air>0);
   if(liftShell){
    m.windup=0;m.crawlerStrike=0;
    if(m.warning!=null)m.warning.gameObject.SetActive(false);
    m.crawlerLaunch=m.spinLift=true;m.vy=UndertowRules.LiftSpeed;
    m.air=Clamp(m.obj.position.y-MineGroundWorld(m.obj.position)-.025f,0,.12f);
    m.stun=Max(m.stun,1.04f);
    // Hold the real horizontal contact point. No magnetic pull into range.
    m.liftOrigin=m.obj.position;m.shove=m.skillLag=V.zero;
    ManualTrace("spin-launch",m.hp);
   }
   if(!galeStruck&&m.lastDamage>0){
    galeStruck=true;SkillRecoil(direction,false);
    freeze=Max(freeze,liftShell?.072f:undertow?.032f:.048f);
   }
   m.flash=.49f;Tint(m,1);kick=Max(kick,.065f);
   if(!liftShell&&m.maxHp<=5&&m.windup<=0){m.stun=Max(m.stun,.52f);SkillPush(m,direction,undertow?.44f:.35f);}
   if(m.hp==0){if(m.warning!=null)m.warning.gameObject.SetActive(false);m.crawlerLaunch=false;m.death=.68f;m.anchor=m.obj.position;m.shove=direction*.84f;}
 }
 // A reusable, three-ribbon warm kinetic trail; actual position is bounded
 // by the collision-checked dash. No impact effects are emitted on a miss.
 Transform galeFx;Mesh galeMesh;MeshRenderer galeRenderer;Material galeMaterial;
 readonly V[] galeVerts=new V[30];readonly Color32[] galeColors=new Color32[30];
 void SetupGaleFx(){
  var shader=Resources.Load<Shader>("ImpactSpark");if(shader==null||!shader.isSupported)return;
  galeFx=Node("Gale motion trail",transform,V.zero);galeFx.position=V.zero;
  galeMesh=new Mesh{name="Pooled gale ribbons"};galeMesh.MarkDynamic();
  var indices=new int[72];int k=0;
  for(int j=0;j<3;j++)for(int i=0;i<4;i++){int a=j*10+i*2;indices[k++]=a;indices[k++]=a+2;indices[k++]=a+1;indices[k++]=a+1;indices[k++]=a+2;indices[k++]=a+3;}
  galeMesh.vertices=galeVerts;galeMesh.colors32=galeColors;galeMesh.triangles=indices;
  galeFx.gameObject.AddComponent<MeshFilter>().sharedMesh=galeMesh;galeRenderer=galeFx.gameObject.AddComponent<MeshRenderer>();
  galeMaterial=new Material(shader);galeRenderer.sharedMaterial=galeMaterial;galeRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;galeRenderer.receiveShadows=false;galeRenderer.enabled=false;
 }
 void PaintGaleFx(float t){
  if(galeMesh==null||galeDistance<.025f){HideGaleFx();return;}
  V right=V.Cross(V.up,galeDirection).normalized;float alpha=Clamp01((G.End+.13f-t)/.15f);
  for(int j=0;j<3;j++)for(int i=0;i<5;i++){
   float u=i/4f,tail=Sin(u*PI),side=(j-1)*(.24f+.14f*(1-u));
   float along=Max(0,galeDistance-(1-u)*Min(1.7f,galeDistance));var p=galeOrigin+galeDirection*along+right*side;
   p.y=MineGroundWorld(p)+.42f+j*.14f;
   for(int q=0;q<2;q++){int k=j*10+i*2+q;galeVerts[k]=galeFx.InverseTransformPoint(p+V.up*((q==0?-1:1)*(.012f+.036f*tail)));galeColors[k]=new Color(1,.78f+.18f*u,.43f+.48f*u,alpha*tail*(j==1?.93f:.66f));}
  }
  galeMesh.vertices=galeVerts;galeMesh.colors32=galeColors;galeMesh.RecalculateBounds();galeRenderer.enabled=true;
 }
 void HideGaleFx(){if(galeRenderer!=null)galeRenderer.enabled=false;HideGaleSpectacle();spinSheet?.Hide();}
 void ResetGaleSkill(bool resetCooldown){galeSkill.Cancel(resetCooldown);HideGaleFx();}
 void ReleaseGaleFx(){ReleaseGaleSpectacle();spinSheet?.Dispose();if(galeMesh!=null)Destroy(galeMesh);if(galeMaterial!=null)Destroy(galeMaterial);}
}
