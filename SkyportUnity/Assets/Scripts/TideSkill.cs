using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rule=TideSkillRules;

public partial class Pass {
 // V1 is enabled only inside the original continuous mine, where collision
 // and two Boss armor rules are known. No new town damage or commodity rewards.
 readonly TideSkillState tideSkill=new();
 V tideDirection,tideOrigin;
 int tideCast;
 float tideCooldown=>tideSkill.CooldownLeft;
 void RequestTideSkill(){
  if(!MineFocused||page!=0)return;
  FlashTouch(TouchTideSkill);
  tideSkill.Request();
 }
 bool CanChainTide()=>Ready||Recovering&&current.t>.19f||
  act==Act.Combo&&Rule.ComboCanChain(current.t,impacts);
 bool BeginTide(V direction){
  if(!MineFocused||page!=0||!tideSkill.TryBegin(CanChainTide(),life.tideRank))return false;
  tideDirection=Flat(direction).sqrMagnitude>.1f?Flat(direction).normalized:Flat(hero.forward).normalized;
  if(tideDirection.sqrMagnitude<.01f)tideDirection=V.forward;
  hero.rotation=Quaternion.LookRotation(tideDirection);velocity=V.zero;
  attackRequest=0;chain=0;stance=3;Play(Act.TideSkill,.10f);
  Talk("潮刃 · 向前攻击");return true;
 }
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
  if(act==Act.TideSkill&&Rule.CrossedContact(animationBefore,current.t)){
   tideOrigin=hero.position;float limit=TideWallLimit(tideOrigin,tideDirection,Rule.RankRange(tideSkill.CastRank));
   if(tideSkill.TryRelease(animationBefore,current.t,limit)){
    tideCast++;releasedNow=true;
   }
  }
  // In a frame skipping the release instant, advance the wave only by the
  // remaining timeline slice, not by a full frame in addition to windup.
  float waveDt=releasedNow?Rule.FirstStep(current.t):dt;
  if(tideSkill.Advance(waveDt,out float before,out float after)){
   if(simulated)TideHit(before,after);
   PaintTideWave(after);
  }else if(!tideSkill.WaveActive)HideTideWave();
 }
 void TideHit(float before,float after){
  var right=V.Cross(V.up,tideDirection).normalized;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||m.lastSkill==tideCast)continue;
   var delta=m.obj.position-tideOrigin;
   if(!Rule.ContactAt(V.Dot(delta,tideDirection),V.Dot(delta,right),delta.y,before,after,tideSkill.Limit,(Rule.RankHalfWidth(tideSkill.CastRank)-Rule.HalfWidth)+(m.bossRig!=null&&m.bossRig.beast?.25f:0)))continue;
   // The broad wave may not reach through rock pillars or shut gates at its
   // edges. Check the direct horizontal route to this specific victim too.
   var ground=Flat(delta);float length=ground.magnitude;
   if(length>.15f&&TideWallLimit(tideOrigin,ground/length,length)<length-.15f)continue;
   m.lastSkill=tideCast;
   bool armor=QuarryGuardian(m)&&step==0;
   var contact=m.obj.position+V.up*(m.bossRig!=null?.95f:.52f);
   m.lastImpact=3;EmitImpact(m,3,armor,contact);
   if(armor){
    // A ranged skill is NOT a qualifying third melee strike. Keep the
    // original break-by-pillar/three-finisher mechanic intact.
    m.lastDamage=0;Talk("护甲挡住潮刃 · 引冲锋撞柱");
    continue;
   }
   int damage=Rule.Damage(life.weaponRank,m.exposed,false);
   m.lastDamage=Min(m.hp,damage);m.hp=Max(0,m.hp-damage);
   m.flash=.49f;Tint(m,1);kick=Max(kick,.045f);
   if(m.maxHp<=5&&m.windup<=0){
    m.stun=Max(m.stun,.40f);
    m.shove=V.ClampMagnitude(m.shove+tideDirection*.18f,.44f);
   }
   if(m.hp==0){
    if(m.warning!=null)m.warning.gameObject.SetActive(false);
    m.death=.68f;m.anchor=m.obj.position;m.shove=tideDirection*.84f;
   }
  }
 }
 // One pooled cyan swept crescent using the preexisting particle shader.
 // It follows the exact travelled distance, not a static decorative icon.
 const int TideSegments=16;
 readonly V[] tideVertices=new V[(TideSegments+1)*3];
 readonly Color32[] tideColors=new Color32[(TideSegments+1)*3];
 Transform tideRoot;Mesh tideMesh;Material tideMaterial;MeshRenderer tideRenderer;
 void SetupTideWave(){
  var shader=Resources.Load<Shader>("ImpactSpark");if(shader==null||!shader.isSupported)return;
  tideRoot=Node("Tide blade wave",transform,V.zero);tideRoot.position=V.zero;tideRoot.rotation=Quaternion.identity;
  tideMesh=new Mesh{name="Pooled tide wave"};tideMesh.MarkDynamic();
  var indices=new int[TideSegments*12];int n=0;
  for(int i=0;i<TideSegments;i++)for(int j=0;j<2;j++){
   int a=i*3+j,b=a+3;indices[n++]=a;indices[n++]=b;indices[n++]=b+1;indices[n++]=a;indices[n++]=b+1;indices[n++]=a+1;
  }
  tideMesh.vertices=tideVertices;tideMesh.colors32=tideColors;tideMesh.triangles=indices;
  tideRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=tideMesh;tideRenderer=tideRoot.gameObject.AddComponent<MeshRenderer>();
  tideMaterial=new Material(shader);tideRenderer.sharedMaterial=tideMaterial;
  tideRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;tideRenderer.receiveShadows=false;tideRenderer.enabled=false;
 }
 void PaintTideWave(float distance){
  if(tideMesh==null||!MineFocused)return;
  V right=V.Cross(V.up,tideDirection).normalized;
  for(int i=0;i<=TideSegments;i++){
   float u=2f*i/TideSegments-1,edge=1-u*u;
   for(int j=0;j<3;j++){
    float tail=j==0?-.24f:j==1?0:.085f;
    var world=tideOrigin+tideDirection*Max(0,distance+tail-.27f*u*u)+right*(u*Rule.RankHalfWidth(tideSkill.CastRank));
    if(ContinuousMine&&naturalMine)world.y=MineGroundWorld(world);else world.y=tideOrigin.y;
    world+=V.up*(.42f+.16f*edge);
    tideVertices[i*3+j]=tideRoot.InverseTransformPoint(world);
    Color color=j==1?new Color(.76f,1,1,.94f*edge):new Color(.12f,.7f,.9f,0);
    tideColors[i*3+j]=color;
   }
  }
  tideMesh.vertices=tideVertices;tideMesh.colors32=tideColors;tideMesh.RecalculateBounds();tideRenderer.enabled=true;
 }
 void HideTideWave(){if(tideRenderer!=null)tideRenderer.enabled=false;}
 void ResetTideSkill(bool resetCooldown){tideSkill.Cancel(resetCooldown);HideTideWave();}
 void ReleaseTideWave(){if(tideMesh!=null)Destroy(tideMesh);if(tideMaterial!=null)Destroy(tideMaterial);}
}
