using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Authored independent pose targets on the native dwarf's actual rigid
// armature. No hitboxes, warning duration, damage, armor or AI changes.
public partial class Pass {
 struct DwarfFrame {
  public V pelvis,chest,head,right,left,hammer;public float spread,lead;
  public DwarfFrame(V pelvis,V chest,V head,V right,V left,V hammer,float spread,float lead){
   this.pelvis=pelvis;this.chest=chest;this.head=head;this.right=right;this.left=left;this.hammer=hammer;this.spread=spread;this.lead=lead;
  }
  public static DwarfFrame Blend(DwarfFrame a,DwarfFrame b,float k)=>new DwarfFrame(
   V.Lerp(a.pelvis,b.pelvis,k),V.Lerp(a.chest,b.chest,k),V.Lerp(a.head,b.head,k),
   V.Lerp(a.right,b.right,k),V.Lerp(a.left,b.left,k),V.Lerp(a.hammer,b.hammer,k),
   Lerp(a.spread,b.spread,k),Lerp(a.lead,b.lead,k));
 }
 // Head centers measured on the original native SKB1 meshes (rig local).
 static readonly V dwarfHammerMarker=new V(-.158f,-.579f,-.164f);
 static readonly V dwarfShieldMarker=new V(.151f,-.107f,-.444f);
 static readonly DwarfFrame dwarfNeutral=new DwarfFrame(V.zero,V.zero,V.zero,
  new V(-.744f,.845f,-.085f),new V(.744f,.845f,-.085f),dwarfHammerMarker,0,0);
 static readonly float[] dwarfKeys={0,.25f,.60f,.78f,1};
 // Shield: shield shoulder winds back, leading leg takes the weight, the
 // shield advances while the hammer stays back as a counterweight.
 static readonly DwarfFrame[] dwarfShieldFrames={
  dwarfNeutral,
  new DwarfFrame(new V(.035f,-.06f,.045f),new V(7,-12,-3),new V(-5,9,0),new V(-.72f,.87f,.06f),new V(.70f,1.05f,-.18f),new V(-.30f,-.92f,.14f),.055f,-.09f),
  new DwarfFrame(new V(.065f,-.12f,.08f),new V(13,-29,-7),new V(-8,21,2),new V(-.77f,.90f,.19f),new V(.62f,1.16f,-.23f),new V(-.48f,-.86f,.16f),.08f,-.14f),
  new DwarfFrame(new V(.035f,-.13f,-.035f),new V(-7,-6,-4),new V(3,5,0),new V(-.66f,.91f,.10f),new V(.50f,1.20f,-.46f),new V(-.42f,-.89f,.13f),.10f,-.16f),
  new DwarfFrame(new V(.04f,-.13f,-.17f),new V(-19,16,6),new V(7,-13,-3),new V(-.52f,.89f,.02f),new V(.32f,1.22f,-.74f),new V(-.40f,-.90f,.12f),.10f,-.19f)
 };
 // Hammer sweep: rotate through the hips and chest, wind the head behind
 // the shoulder, then carry it across the front as one continuous arc.
 static readonly DwarfFrame[] dwarfSweepFrames={
  dwarfNeutral,
  new DwarfFrame(new V(-.04f,-.075f,.025f),new V(6,-22,3),new V(-4,17,-3),new V(-.83f,1.05f,.13f),new V(.56f,1.04f,-.17f),new V(-.85f,-.22f,.35f),.06f,.10f),
  new DwarfFrame(new V(-.09f,-.115f,.10f),new V(9,-38,7),new V(-6,30,-4),new V(-.92f,1.20f,.31f),new V(.50f,1.10f,-.20f),new V(-.80f,.20f,.52f),.10f,.16f),
  new DwarfFrame(new V(-.035f,-.15f,-.015f),new V(-9,-7,2),new V(5,8,-2),new V(-.72f,1.11f,-.39f),new V(.55f,.98f,-.28f),new V(-.64f,.10f,-.76f),.10f,.18f),
  new DwarfFrame(new V(.07f,-.13f,-.14f),new V(-16,37,-9),new V(7,-28,5),new V(-.04f,1.12f,-.69f),new V(.58f,.96f,.05f),new V(.81f,-.08f,-.59f),.10f,.18f)
 };
 // Rune slam: lift the hammer above the helmet, then visibly compress the
 // whole body to land the original hammer head near the cave floor.
 static readonly DwarfFrame[] dwarfSlamFrames={
  dwarfNeutral,
  new DwarfFrame(new V(-.03f,-.06f,.04f),new V(9,-9,2),new V(-5,7,0),new V(-.64f,1.40f,-.04f),new V(.58f,1.04f,-.17f),new V(-.32f,.78f,-.25f),.06f,.055f),
  new DwarfFrame(new V(-.025f,-.085f,.08f),new V(14,-13,4),new V(-8,10,0),new V(-.51f,1.88f,.12f),new V(.58f,1.15f,-.18f),new V(-.06f,.96f,.23f),.10f,.07f),
  new DwarfFrame(new V(-.02f,-.13f,-.045f),new V(-13,-4,0),new V(6,3,0),new V(-.41f,1.34f,-.48f),new V(.54f,1.14f,-.30f),new V(-.06f,.42f,-.90f),.11f,.08f),
  new DwarfFrame(new V(-.025f,-.20f,-.15f),new V(-25,3,1),new V(12,-2,0),new V(-.33f,.77f,-.60f),new V(.48f,.98f,-.36f),new V(-.03f,-.93f,-.37f),.12f,.08f)
 };
 static readonly DwarfFrame dwarfShieldFollow=new DwarfFrame(new V(.06f,-.15f,-.12f),new V(-16,19,7),new V(5,-17,0),new V(-.61f,.89f,.04f),new V(.36f,1.12f,-.61f),new V(-.38f,-.92f,.12f),.10f,-.16f);
 static readonly DwarfFrame dwarfSweepFollow=new DwarfFrame(new V(.09f,-.14f,-.10f),new V(-14,43,-10),new V(7,-33,5),new V(.04f,.94f,-.48f),new V(.61f,.94f,.06f),new V(.89f,-.35f,-.18f),.10f,.16f);
 static readonly DwarfFrame dwarfSlamFollow=new DwarfFrame(new V(-.03f,-.22f,-.12f),new V(-23,4,1),new V(12,-2,0),new V(-.34f,.74f,-.54f),new V(.50f,.91f,-.33f),new V(-.04f,-.96f,-.26f),.12f,.07f);

 Mob dwarfVisualOwner;
 V dwarfPelvisRest,dwarfImpactPoint,dwarfVisualAim;
 int dwarfVisualMode=-1;
 float dwarfVisualAge,dwarfVisualDuration,dwarfVisualRadius;
 bool dwarfResolved;
 readonly V[] dwarfTrail=new V[14];
 int dwarfTrailCount;
 Spectacle dwarfSpectacle;
 static int DwarfVisualMode(int attack,int chain)=>attack==1&&chain==0?0:attack==2||attack==1&&chain==2?2:1;
 static DwarfFrame[] DwarfFrames(int mode)=>mode==0?dwarfShieldFrames:mode==2?dwarfSlamFrames:dwarfSweepFrames;
 static DwarfFrame DwarfKey(int mode,float u){
  var poses=DwarfFrames(mode);int k=0;
  while(k<dwarfKeys.Length-2&&u>dwarfKeys[k+1])k++;
  return DwarfFrame.Blend(poses[k],poses[k+1],SmoothStep(0,1,Clamp01((u-dwarfKeys[k])/(dwarfKeys[k+1]-dwarfKeys[k]))));
 }
 static DwarfFrame DwarfFollow(int mode,float u){
  var contact=DwarfFrames(mode)[4];var follow=mode==0?dwarfShieldFollow:mode==2?dwarfSlamFollow:dwarfSweepFollow;
  return u<.30f?DwarfFrame.Blend(contact,follow,SmoothStep(0,1,u/.30f)):DwarfFrame.Blend(follow,dwarfNeutral,SmoothStep(0,1,(u-.30f)/.70f));
 }
 static V AstraHammerMarker(MineBossRig rig)=>rig.Astra?new V(-.120373f,-.738247f,-.048322f):dwarfHammerMarker;
 static V AstraShieldMarker(MineBossRig rig)=>rig.Astra?new V(.263357f,-.257715f,-.598646f):dwarfShieldMarker;
 static V DwarfWeaponPoint(MineBossRig rig,int mode)=>mode==0?(rig.Astra?rig.joints["shield"].TransformPoint(AstraShieldMarker(rig)-(rig.rest["shield"]-rig.rest["forearm.L"])):rig.joints["forearm.L"].TransformPoint(dwarfShieldMarker)):rig.joints["hand.R"].TransformPoint(AstraHammerMarker(rig));
 void InitDwarfVisual(Mob m){
  if(dwarfVisualOwner==m)return;
  dwarfVisualOwner=m;dwarfPelvisRest=m.bossRig.joints["pelvis"].localPosition;
  dwarfVisualMode=-1;dwarfResolved=false;dwarfTrailCount=0;dwarfSpectacle?.Hide();
 }
 partial void DwarfNativeBegin(Mob m){
  InitDwarfVisual(m);dwarfVisualMode=DwarfVisualMode(m.dwarfAttack,m.dwarfChain);
  dwarfResolved=false;dwarfTrailCount=0;dwarfSpectacle?.Hide();
 }
 bool DwarfVisualCommitted(Mob m)=>m==dwarfVisualOwner&&dwarfResolved&&dwarfVisualAge<dwarfVisualDuration;
 void ResetNativeDwarfVisual(){dwarfVisualOwner=null;dwarfVisualMode=-1;dwarfResolved=false;dwarfTrailCount=0;dwarfSpectacle?.Hide();}
 void ReleaseNativeDwarfVisual(){ResetNativeDwarfVisual();dwarfSpectacle?.Dispose();dwarfSpectacle=null;}
 void CheckNativeDwarfVisual(){if(dwarfVisualOwner!=null&&(!InQuarry||dwarfVisualOwner.hp<=0||dwarfVisualOwner.obj==null))ResetNativeDwarfVisual();}
 void ApplyDwarfFrame(Mob m,DwarfFrame f){
  var rig=m.bossRig;var root=rig.root;var j=rig.joints;
  rig.Reset();j["pelvis"].localPosition=dwarfPelvisRest+f.pelvis;
  rig.Rotate("chest",f.chest.x,f.chest.y,f.chest.z);rig.Rotate("head",f.head.x,f.head.y,f.head.z);
  // Legs are solved to wide, weighted support points; the deployed actor
  // root and collision remain fixed throughout the warning/impact.
  for(int side=-1;side<=1;side+=2){
   string suffix=side<0?".R":".L";var foot=j["foot"+suffix];
   V footRest=rig.Astra?rig.rest["foot"+suffix]:new V(side*.23f,.164f,.027f);
   V p=root.TransformPoint(footRest+new V(side*f.spread,0,side*f.lead));
   if(ContinuousMine&&naturalMine&&MineContactPoint(p,out float y))p.y+=Clamp(y+footRest.y-p.y,-.15f,.15f);
   SolveGaleLimb(j["thigh"+suffix],j["shin"+suffix],foot,p,-root.forward);foot.rotation=root.rotation;
  }
  var right=j["hand.R"];var left=j["hand.L"];var shield=j["forearm.L"];
  V rightTarget=rig.Astra?rig.rest["hand.R"]+.84f*(f.right-dwarfNeutral.right):f.right;
  V leftTarget=rig.Astra?rig.rest["hand.L"]+.84f*(f.left-dwarfNeutral.left):f.left;
  SolveGaleLimb(j["upper_arm.R"],j["forearm.R"],right,root.TransformPoint(rightTarget),root.TransformDirection(new V(-1,-.25f,.16f)));
  SolveGaleLimb(j["upper_arm.L"],shield,left,root.TransformPoint(leftTarget),root.TransformDirection(new V(1,-.12f,.14f)));
  V wanted=root.TransformDirection(f.hammer.normalized);
  if(wanted.sqrMagnitude>.01f)right.rotation=Quaternion.FromToRotation(right.TransformDirection(AstraHammerMarker(rig).normalized),wanted)*right.rotation;
  // Twist only around the shield forearm's existing axis, so the arm/hand
  // connection stays intact while the real shield surface faces the player.
  V axis=(left.position-shield.position).normalized;
  V from=V.ProjectOnPlane(shield.TransformDirection(V.back),axis);
  V to=V.ProjectOnPlane(root.TransformDirection(new V(.10f,0,-1)),axis);
  if(from.sqrMagnitude>.001f&&to.sqrMagnitude>.001f)shield.rotation=Quaternion.AngleAxis(Clamp(V.SignedAngle(from,to,axis),-75,75),axis)*shield.rotation;
 }
 partial void DwarfNativePose(Mob m,int contactAttack,int contactChain,float dt,bool moving,ref bool posed){
  if(m.bossRig==null||m.bossRig.beast)return;InitDwarfVisual(m);posed=true;
  if(contactAttack>=0){
   dwarfVisualMode=DwarfVisualMode(contactAttack,contactChain);dwarfResolved=true;dwarfVisualAge=0;
   dwarfVisualDuration=m.dwarfGap>0?.18f:.44f;dwarfVisualAim=m.aim;dwarfVisualRadius=m.radius;
   ApplyDwarfFrame(m,DwarfKey(dwarfVisualMode,1));dwarfImpactPoint=DwarfWeaponPoint(m.bossRig,dwarfVisualMode);
   AppendDwarfTrail(dwarfImpactPoint);PaintDwarfStrike(m);return;
  }
  if(m.windup>0){
   dwarfVisualMode=DwarfVisualMode(m.dwarfAttack,m.dwarfChain);
   float u=1-Clamp01(m.windup/Max(.01f,m.dwarfDuration));
   ApplyDwarfFrame(m,DwarfKey(dwarfVisualMode,u));
   if(u>=.63f){AppendDwarfTrail(DwarfWeaponPoint(m.bossRig,dwarfVisualMode));PaintDwarfStrike(m);}
   else dwarfSpectacle?.Hide();
   return;
  }
  if(dwarfResolved&&dwarfVisualMode>=0){
   dwarfVisualAge=Min(dwarfVisualDuration,dwarfVisualAge+dt);
   if(dwarfVisualAge<dwarfVisualDuration){
    ApplyDwarfFrame(m,DwarfFollow(dwarfVisualMode,dwarfVisualAge/dwarfVisualDuration));PaintDwarfStrike(m);return;
   }
   dwarfResolved=false;dwarfTrailCount=0;dwarfSpectacle?.Hide();
  }
  m.bossRig.joints["pelvis"].localPosition=dwarfPelvisRest;
  m.bossRig.DwarfPose(-1,m.dwarfChain,0,0,time,moving,m.exposed);
 }
 void AppendDwarfTrail(V p){
  if(dwarfTrailCount>0&&V.Distance(dwarfTrail[dwarfTrailCount-1],p)<.035f)return;
  if(dwarfTrailCount>=dwarfTrail.Length){for(int i=1;i<dwarfTrail.Length;i++)dwarfTrail[i-1]=dwarfTrail[i];dwarfTrailCount--;}
  dwarfTrail[dwarfTrailCount++]=p;
 }
 void PaintDwarfStrike(Mob m){
  var fx=EnsureSpectacle(ref dwarfSpectacle,"Dwarf native weapon arc and impact");if(fx==null)return;fx.Begin();
  float fade=dwarfResolved?1-Clamp01(dwarfVisualAge/Max(.01f,dwarfVisualDuration)):1;
  Color edge=Glow(1,.34f,.07f,0),gold=Glow(1,.76f,.30f,.90f*fade),white=Glow(1,.97f,.66f,.96f*fade);
  for(int i=1;i<dwarfTrailCount;i++){
   V a=dwarfTrail[i-1],b=dwarfTrail[i],d=(b-a).normalized;float u=i/(float)Max(1,dwarfTrailCount-1);
   V w=V.Cross(d,cam.transform.forward).normalized*(.065f+.12f*u);
   fx.Ribbon(a,b,w*.68f,w,Glow(1,.58f,.18f,.52f*fade*u),gold,edge,edge);
   fx.Ribbon(a,b,w*.12f,w*.18f,Glow(1,.90f,.52f,.48f*fade*u),white,edge,edge);
  }
  if(dwarfResolved){
   float u=Clamp01(dwarfVisualAge/Max(.01f,dwarfVisualDuration));V origin=dwarfImpactPoint;
   // Only the resolved attack emits an impact. The ground ring for the
   // slam uses the authoritative locked AoE center/radius, not extra damage.
   if(dwarfVisualMode==2){
    float radius=Min(dwarfVisualRadius,.25f+dwarfVisualRadius*SmoothStep(0,1,u));
    for(int i=0;i<32;i++){
     float a=i*2*PI/32,b=(i+1)*2*PI/32;V da=new V(Cos(a),0,Sin(a)),db=new V(Cos(b),0,Sin(b));
     V pa=SkillGround(dwarfVisualAim+da*radius,.075f),pb=SkillGround(dwarfVisualAim+db*radius,.075f);
     if(SkillVisualWalkable(pa)&&SkillVisualWalkable(pb))fx.Ribbon(pa,pb,da*.10f,db*.10f,gold,gold,edge,edge);
    }
   }
   for(int i=0;i<12;i++){
    float a=i*2.39996f;V d=(new V(Cos(a),.35f+.35f*(i%3),Sin(a))).normalized;
    if(dwarfVisualMode==0)d=(d-m.obj.forward*.75f).normalized;
    float span=.18f+(.36f+.1f*(i%4))*EaseOut(u);V p=origin+d*span;
    if(dwarfVisualMode==2)p.y=Max(p.y,MineGroundWorld(p)+.055f);
    V tail=origin+d*(span*.23f);fx.Ribbon(tail,p,cam.transform.up*.015f,cam.transform.up*.055f,Glow(1,.62f,.16f,.26f*fade),white,edge,edge);
    fx.Diamond(p,cam.transform.right*.035f,cam.transform.up*.065f,gold);
   }
  }
  fx.End();
 }
}
