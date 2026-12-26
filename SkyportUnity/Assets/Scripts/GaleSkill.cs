using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using G=GaleSkillRules;
public partial class Pass {
 readonly GaleSkillState galeSkill=new();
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
 // Authored skeletal thrust on a static guard reference, not a retimed
 // normal attack. Pose is evaluated afresh after the actual rig sampling.
 void PoseGale(float time,float weight){
  if(weight<.001f||galeUpper==null||galeFore==null||galeHand==null||galeHip==null)return;
  float load=G.Gather(time)*weight,thrust=G.Extend(time)*weight;
  V forward=hero.forward,right=hero.right,up=hero.up;
  void Turn(Transform b,V axis,float deg){if(b!=null)b.rotation=Quaternion.AngleAxis(deg,axis)*b.rotation;}
  V footL=galeFootL!=null?galeFootL.position:V.zero,footR=galeFootR!=null?galeFootR.position:V.zero;
  Quaternion ankleL=galeFootL!=null?galeFootL.rotation:Quaternion.identity,ankleR=galeFootR!=null?galeFootR.rotation:Quaternion.identity;
  galeHip.position+=up*(-.17f*load-.13f*thrust)+forward*(.09f*thrust);
  Turn(galeSpine,right,23*load+31*thrust);Turn(galeChest,up,-24*load+19*thrust);
  // Crouch, planted rear foot and advancing front foot; actual leg IK
  // prevents the hips from floating above the original standing pose.
  if(galeFootL!=null&&galeFootR!=null){
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,footL+forward*(.32f*thrust+.05f*load)-right*.065f*(load+thrust),forward);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,footR-forward*(.30f*thrust+.12f*load)+right*.065f*(load+thrust),forward);
   galeFootL.rotation=ankleL;galeFootR.rotation=ankleR;
  }
  Turn(galeLeftUpper,up,-19*load-25*thrust);Turn(galeLeftFore,right,15*load-18*thrust);
  // Analytic two-bone elbow solve. Hand reaches forward on the actual
  // assembled character; blade direction is locked to the hand.
  float amount=Clamp01(load+thrust);if(amount<.001f)return;
  V shoulder=galeUpper.position;
  float a=V.Distance(shoulder,galeFore.position),b=V.Distance(galeFore.position,galeHand.position);
  if(a<.025f||b<.025f)return;
  V pull=shoulder-forward*(a+b)*.31f+right*(a+b)*.52f-up*(a+b)*.10f;
  V push=shoulder+forward*(a+b)*.94f+right*(a+b)*.10f-up*(a+b)*.10f;
  V wanted=V.Lerp(galeHand.position,V.Lerp(pull,push,thrust/(load+thrust)),amount);
  SolveGaleLimb(galeUpper,galeFore,galeHand,wanted,right*.72f-up*.85f);
  if(weaponGrip!=null){
   V bladeDir=V.Lerp(-forward+right*.58f-up*.25f,forward+up*.08f,thrust/(load+thrust)).normalized;
   var orient=Quaternion.FromToRotation(weaponGrip.forward,bladeDir)*galeHand.rotation;
   galeHand.rotation=Quaternion.Slerp(galeHand.rotation,orient,amount);
  }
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
  if(!MineFocused||page!=0||!GaleUnlocked)return;
  FlashTouch(TouchGaleSkill);galeSkill.Request(true);
 }
 bool BeginGale(V direction){
  bool available=Ready||Recovering&&current.t>.19f||act==Act.Combo&&TideSkillRules.ComboCanChain(current.t,impacts)||act==Act.TideSkill&&tideSkill.Released&&current.t>.70f;
  if(!MineFocused||page!=0||!galeSkill.TryBegin(available,GaleUnlocked))return false;
  galeDirection=Flat(direction).sqrMagnitude>.1f?Flat(direction).normalized:Flat(hero.forward).normalized;
  if(galeDirection.sqrMagnitude<.01f)galeDirection=V.forward;
  galeOrigin=hero.position;galeDistance=0;galeLimit=0;galeCast++;
  hero.rotation=Quaternion.LookRotation(galeDirection);velocity=V.zero;attackRequest=0;chain=0;stance=3;
  Play(Act.GaleSkill,.075f);Talk("风刃突进 · 近战突进");ProgressionEvidence("gale-cast");return true;
 }
 void UpdateGale(float before,float after,bool simulate){
  if(act!=Act.GaleSkill||!MineFocused||page!=0||!galeSkill.Casting){HideGaleFx();return;}
  if(galeSkill.Commit(before,after)){
   galeOrigin=hero.position;galeDistance=0;galeLimit=TideWallLimit(galeOrigin,galeDirection,G.MaxTravel);
   var right=V.Cross(V.up,galeDirection).normalized;
   // Stop at the actual first reachable foe rather than teleporting through.
   foreach(var m in ActiveEnemies){
    if(m.hp<=0||m.down>0)continue;
    V q=m.obj.position-galeOrigin;float along=V.Dot(q,galeDirection);
    if(along>0&&along<=galeLimit+GaleStop(m)+.16f&&Abs(V.Dot(q,right))<G.HalfWidth+(m.bossRig!=null&&m.bossRig.beast?.18f:0)&&Abs(q.y)<1.35f)
     galeLimit=Min(galeLimit,Max(0,along-GaleStop(m)));
   }
  }
  if(!galeSkill.Committed){if(galeRenderer!=null)galeRenderer.enabled=false;PaintGaleSpectacleCharge(after);return;}
  float start=galeDistance;
  float desired=Min(galeLimit,G.TravelAt(after));
  if(desired>galeDistance){
   TravelBy(galeDirection*(desired-galeDistance));
   galeDistance=Clamp(V.Dot(Flat(hero.position-galeOrigin),galeDirection),0,galeLimit);
  }
  if(simulate&&G.ActiveWindow(before,after))GaleHit(start,galeDistance);
  if(after>=G.Start&&after<G.End+.19f){PaintGaleFx(after);if(galeDistance>.025f)PaintGaleSpectacleDash(after);}else HideGaleFx();
 }
 void GaleHit(float from,float to){
  V right=V.Cross(V.up,galeDirection).normalized;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||m.lastGale==galeCast)continue;
   V d=m.obj.position-galeOrigin;
   if(!G.ContactAt(V.Dot(d,galeDirection),V.Dot(d,right),d.y,from,to,m.bossRig!=null&&m.bossRig.beast?.18f:0,GaleStop(m)-.80f))continue;
   // Direct target visibility prevents narrow side hits across closed gates.
   V line=Flat(m.obj.position-hero.position);float distance=line.magnitude;
   if(distance>.15f&&TideWallLimit(hero.position,line/distance,distance)<distance-.15f)continue;
   m.lastGale=galeCast;bool armor=QuarryGuardian(m)&&step==0;
   m.lastImpact=3;EmitImpact(m,3,armor);
   if(armor){m.lastDamage=0;Talk("护甲挡住风刃");continue;}
   int damage=G.Damage(life.weaponRank,m.exposed,false);m.lastDamage=Min(m.hp,damage);m.hp=Max(0,m.hp-damage);
   if(m.lastDamage>0)EmitSkillSpectacleHit(m.obj.position+V.up*(m.bossRig!=null?.95f:.52f),galeDirection,false);
   m.flash=.49f;Tint(m,1);kick=Max(kick,.065f);freeze=Max(freeze,.045f);
   if(m.maxHp<=5&&m.windup<=0){m.stun=Max(m.stun,.52f);m.shove=V.ClampMagnitude(m.shove+galeDirection*.22f,.44f);}
   if(m.hp==0){if(m.warning!=null)m.warning.gameObject.SetActive(false);m.crawlerLaunch=false;m.death=.68f;m.anchor=m.obj.position;m.shove=galeDirection*.84f;}
  }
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
 void HideGaleFx(){if(galeRenderer!=null)galeRenderer.enabled=false;HideGaleSpectacle();}
 void ResetGaleSkill(bool resetCooldown){galeSkill.Cancel(resetCooldown);HideGaleFx();}
 void ReleaseGaleFx(){ReleaseGaleSpectacle();if(galeMesh!=null)Destroy(galeMesh);if(galeMaterial!=null)Destroy(galeMaterial);}
}
