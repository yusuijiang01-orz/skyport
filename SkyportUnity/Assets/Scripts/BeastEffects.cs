using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

// Readable terrain-bound danger surfaces, plus localized physical claw and
// debris feedback. Pure visual effects, using the authoritative alert shape.
public partial class Pass{
 Material beastTelegraphMaterial;
 Spectacle beastSpectacle;
 readonly V[] beastTrace=new V[14];
 int beastTraceCount,beastFxClaw;
 Rules.Move beastFxMove;
 bool beastFxResolved,beastFxStarted;
 float beastFxAge;
 V beastFxL,beastFxR,beastFxCenter;
 void ResetBeastEffects(){
  beastFxResolved=beastFxStarted=false;beastTraceCount=0;beastFxAge=0;beastSpectacle?.Hide();
 }
 void CheckBeastVisual(){
  if(beastVisualOwner!=null&&(!QuarryDuel||beastVisualOwner.obj==null||beastVisualOwner.hp<=0)){
   beastVisualOwner=null;ResetBeastEffects();
  }
 }
 void ReleaseBeastVisual(){
  ResetBeastEffects();beastSpectacle?.Dispose();beastSpectacle=null;
  if(beastTelegraphMaterial!=null)Destroy(beastTelegraphMaterial);beastTelegraphMaterial=null;
 }
 partial void GuardianNativeTelegraph(Transform marker){
  if(marker==null||!naturalMine)return;
  if(beastTelegraphMaterial==null){var shader=Resources.Load<Shader>("BeastTelegraph");if(shader==null||!shader.isSupported)return;beastTelegraphMaterial=new Material(shader){name="Crystal beast translucent telegraph"};}
  var mesh=marker.GetComponent<MeshFilter>().sharedMesh;
  var v=mesh.vertices;var color=mesh.colors;
  if(v.Length!=color.Length)return;
  for(int i=0;i<v.Length;i++){
   V world=marker.TransformPoint(v[i]);
   if(MineContactPoint(world,out float height))world.y=height+.075f;
   v[i]=marker.InverseTransformPoint(world);
   // Preserve strong outer edge, but the inner zone leaves the original floor
   // texture readable instead of painting the corridor like a solid sticker.
   bool edge=color[i].r>.85f;
   color[i]=edge?new Color(1,.57f,.22f,.88f):new Color(.84f,.14f,.08f,.23f);
  }
  mesh.vertices=v;mesh.colors=color;mesh.RecalculateBounds();
  var renderer=marker.GetComponent<Renderer>();renderer.sharedMaterial=beastTelegraphMaterial;
 }
 void AppendBeastTrace(V p){
  if(beastTraceCount>0&&V.Distance(beastTrace[beastTraceCount-1],p)<.035f)return;
  if(beastTraceCount==beastTrace.Length){for(int i=1;i<beastTraceCount;i++)beastTrace[i-1]=beastTrace[i];beastTraceCount--;}
  beastTrace[beastTraceCount++]=p;
 }
 int pawLifted;
 V dustPoint;
 float dustAge;
 void ResetBeastSteps(){pawLifted=0;dustPoint=V.zero;dustAge=0;}
 void BeastSteps(Mob b,float dt){
  if(!naturalMine)return;
  dustAge+=dt;
  for(int i=0;i<4;i++){
   string key=quartzPaws[i]+"_paw";
   var rig=b.bossRig;var paw=rig.joints[key];
   if(!MineContactPoint(paw.position,out float floor))continue;
   float air=paw.position.y-rig.PawSole(key,i<2?.29f:.332f)-floor;
   int bit=1<<i;
   if(air>.085f)pawLifted|=bit;
   if(air>.045f||(pawLifted&bit)==0)continue;
   pawLifted&=~bit;
   if(guardianMove==Rules.Move.Charge||guardianMove==Rules.Move.Wait||guardianLastStrike==Rules.Move.Pounce&&guardianImpact>.15f){
    if(dustAge>.055f){
     SampleSound(3,6,54);dustAge=0;
     dustPoint=guardianMove==Rules.Move.Charge?paw.position:V.zero;
    }
   }
  }
 }
 void PaintBeastEffects(Mob boss,Rules.Move before,float dt,float u){
  if(!naturalMine)return;
  bool contact=guardianImpact>.159f&&(before==Rules.Move.SweepWarning||before==Rules.Move.SlamWarning||before==Rules.Move.Pounce);
  bool brake=before==Rules.Move.Charge&&guardianMove==Rules.Move.Recovery;
  if(contact||brake){
   beastFxMove=brake?Rules.Move.Charge:guardianLastStrike;beastFxClaw=guardianLastClaw;
   beastFxStarted=beastFxResolved=true;beastFxAge=0;beastFxCenter=boss.center;
   beastFxL=BeastTip(boss,"L");beastFxR=BeastTip(boss,"R");
   if(beastFxMove==Rules.Move.SweepWarning)AppendBeastTrace(beastFxClaw%2==0?beastFxL:beastFxR);
   else beastTraceCount=0;
  }else if(beastFxResolved){
   beastFxAge+=Max(0,dt);
   if(beastFxAge>.34f){ResetBeastEffects();}
  }
  bool winding=guardianMove==Rules.Move.SweepWarning&&u>=.68f&&guardianImpact<=0&&!beastFxResolved;
  if(winding){
   if(!beastFxStarted||beastFxClaw!=guardianClaw){
    ResetBeastEffects();beastFxStarted=true;beastFxMove=Rules.Move.SweepWarning;beastFxClaw=guardianClaw;
   }
   AppendBeastTrace(BeastTip(boss,guardianClaw%2==0?"L":"R"));
  }
  bool wave=guardianMove==Rules.Move.Shock;
  bool dust=guardianMove==Rules.Move.Charge&&dustAge<.2f&&dustPoint!=V.zero;
  if(!beastFxStarted&&!wave&&!dust){beastSpectacle?.Hide();return;}
  var fx=EnsureSpectacle(ref beastSpectacle,"Native beast claw and cave contact");if(fx==null)return;
  fx.Begin();
  if(wave){
   V center=QuarryCenter+impactSite;
   for(int i=0;i<32;i++){
    V a=SkillGround(center+Quaternion.Euler(0,i*11.25f,0)*V.forward*waveRadius,.10f);
    V b=SkillGround(center+Quaternion.Euler(0,(i+1)*11.25f,0)*V.forward*waveRadius,.10f);
    if(!SkillVisualWalkable(a)||!OpenStrike(impactSite,Flat(a-QuarryCenter)))continue;
    var ice=Glow(.32f,.85f,1,.86f);var clear=Glow(.2f,.55f,1,0);
    fx.Ribbon(a,b,V.up*.12f,V.up*.12f,ice,ice,clear,clear);
    if(i%2==0)fx.Diamond(a,cam.transform.right*.065f,V.up*(.14f+.13f*Sin(PI*waveRadius/Rules.ShockRange)),ice);
   }
  }
  if(dust)for(int i=0;i<5;i++){
   V p=SkillGround(dustPoint+Quaternion.Euler(0,i*72,0)*V.forward*(.09f+dustAge*1.6f),.05f+dustAge*.45f);
   if(SkillVisualWalkable(p))fx.Diamond(p,cam.transform.right*.135f,V.up*.065f,Glow(.72f,.56f,.43f,.46f*(1-dustAge*5)));
  }
  float fade=beastFxResolved?1-Clamp01(beastFxAge/.34f):1;
  Color edge=Glow(.2f,.67f,1,0);
  // Claw sweep streaks sample the bone in world space; no body aura and
  // no fixed semicircle detached from the actual attack.
  if(beastFxMove==Rules.Move.SweepWarning)for(int i=1;i<beastTraceCount;i++){
   V a=beastTrace[i-1],b=beastTrace[i];
   if(!SkillVisualWalkable(a)||!SkillVisualWalkable(b))continue;
   float w=i/(float)(beastTraceCount-1);
   V width=V.Cross((b-a).normalized,cam.transform.forward).normalized*(.08f+.10f*w);
   fx.Ribbon(a,b,width*.65f,width,Glow(.16f,.66f,1,.36f*w*fade),Glow(.63f,.93f,1,.82f*w*fade),edge,edge);
   fx.Ribbon(a,b,width*.16f,width*.18f,Glow(.72f,.95f,1,.60f*w*fade),Glow(.99f,1,1,.90f*w*fade),edge,edge);
  }
  // Only actual charge stop or completed ground slam emits cave debris.
  // Small local dust plumes stay on valid floor and within the strike zone.
  if(beastFxResolved&&(beastFxMove==Rules.Move.SlamWarning||beastFxMove==Rules.Move.Pounce||beastFxMove==Rules.Move.Charge)){
   float t=Clamp01(beastFxAge/.34f);
   for(int foot=0;foot<2;foot++){
    V anchor=foot==0?beastFxL:beastFxR;
    if(!MineContactPoint(anchor,out _))continue;
    for(int i=0;i<14;i++){
     float theta=i*2.399963f+foot*1.25f;
     V dir=new V(Cos(theta),0,Sin(theta));
     float radius=.13f+(.34f+.25f*(i%3))*EaseOut(t);
     V p=SkillGround(anchor+dir*radius,.08f+(.12f+.12f*(i%4))*Sin(t*PI));
     if(!SkillVisualWalkable(p)||Flat(p-beastFxCenter).magnitude>Rules.SlamRadius)continue;
     V tail=SkillGround(anchor+dir*(radius*.45f),.055f);
     fx.Ribbon(tail,p,cam.transform.up*.018f,cam.transform.up*.062f,Glow(.34f,.24f,.18f,.26f*fade),Glow(.76f,.57f,.38f,.66f*fade),Glow(.50f,.36f,.26f,0),Glow(.50f,.36f,.26f,0));
     if(i%3==0)fx.Diamond(p,cam.transform.right*.04f,cam.transform.up*.07f,Glow(.60f,.85f,.96f,.68f*fade));
    }
   }
  }
  fx.End();
 }
}
