using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Stage-two ranged role, using the original native crawler skin and rig.
// A committed straight lane and actual swept crystal travel, not an instant
// damage circle. One projectile at a time, bounded by the existing cave nav.
public partial class Pass {
 const float SpitWindup=1.05f,SpitRange=6.2f,SpitWidth=.48f,SpitSpeed=7.4f;
 Mob CrystalSpitter(float x,float z){
  var m=QuarryEnemy(1,x,z,amberCrawler:true);if(m.crawlerRig==null||!naturalMine)return m;
  m.spitter=true;m.obj.name="晶刺虫";
  foreach(var mat in m.crawlerRig.surface.sharedMaterials){
   if(mat.name.StartsWith("Jade mineral")){
    var old=mat.GetColor("_Tint");float v=old.g;
    mat.SetColor("_Tint",new Color(Min(1,v*1.36f),v*.54f,v*.19f,1));
    mat.SetColor("_EmissionTint",new Color(.15f,.045f,.008f,1));
   }else if(mat.name=="Amber-green eyes"){
    mat.SetColor("_Tint",new Color(1,.54f,.15f,1));mat.SetColor("_EmissionTint",new Color(.20f,.065f,.01f,1));
   }else if(mat.name.StartsWith("Weathered jade"))mat.SetColor("_Tint",new Color(.93f,.76f,.61f,1));
  }
  var f=new Form();
  // Long faceted amber spear; smaller facets flare toward the tail.
  f.PropPipe(V.back*.34f,V.zero,.018f,.13f,Hex(0xe69b32),6);
  f.PropPipe(V.zero,V.forward*.38f,.13f,.005f,Hex(0xffe8a0),6);
  f.PropPipe(V.back*.30f,V.back*.68f,.045f,.005f,Hex(0xff6d24),5);
  m.spitOrb=f.Finish("Crystal spitter shard",quarryRoot,toon);m.spitOrb.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  m.spitOrb.gameObject.SetActive(false);return m;
 }
 void StopSpit(Mob m){
  m.spitFlying=false;m.windup=0;
  if(m.warning!=null)m.warning.gameObject.SetActive(false);
  if(m.spitOrb!=null)m.spitOrb.gameObject.SetActive(false);
 }
 V SpitGround(V p,float height){p.y=MineGroundWorld(p)+height;return p;}
 void DrawSpitWarning(Mob m){
  if(m.warning!=null)DestroyMineObject(m.warning);
  var f=new Form();V side=V.Cross(V.up,m.spitDirection)*SpitWidth;
  int segments=Max(1,CeilToInt(m.spitLimit/.38f));
  V Point(float t,float s)=>quarryRoot.InverseTransformPoint(SpitGround(m.spitOrigin+m.spitDirection*t+side*s,.065f));
  for(int i=0;i<segments;i++){
   float a=m.spitLimit*i/segments,b=m.spitLimit*(i+1)/segments;
   f.Quad(Point(a,-1),Point(b,-1),Point(b,1),Point(a,1),new Color(.78f,.19f,.07f,.20f));
   f.Quad(Point(a,-1),Point(b,-1),Point(b,-.86f),Point(a,-.86f),new Color(1,.53f,.17f,.75f));
   f.Quad(Point(a,.86f),Point(b,.86f),Point(b,1),Point(a,1),new Color(1,.53f,.17f,.75f));
  }
  // Direction chevrons communicate the locked firing line, not a target circle.
  for(float t=.6f;t<m.spitLimit-.28f;t+=.9f){
   f.Quad(Point(t-.16f,-.45f),Point(t+.14f,0),Point(t+.26f,0),Point(t-.03f,-.45f),new Color(1,.71f,.27f,.56f));
   f.Quad(Point(t-.16f,.45f),Point(t-.03f,.45f),Point(t+.26f,0),Point(t+.14f,0),new Color(1,.71f,.27f,.56f));
  }
  m.warning=f.Finish("Crystal spitter locked lane",quarryRoot,impactMaterial!=null?impactMaterial:toon);m.warning.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
 // Shared horizontal swept lane predicate, also used by the actual course QA.
 bool SpitLaneAt(Mob m,V point,float before,float after){
  V d=Flat(point-m.spitOrigin);float along=V.Dot(d,m.spitDirection);
  return along>=before-.18f&&along<=after+.18f&&Abs(V.Dot(d,V.Cross(V.up,m.spitDirection)))<=SpitWidth;
 }
 void SpitterThreat(Mob m,float dt){
  if(m.hp<=0){StopSpit(m);return;}
  if(m.spitFlying){
   float before=m.spitTravel,next=Min(m.spitLimit,before+SpitSpeed*dt);
   // A wall cannot become penetrable while the projectile is in flight.
   next=Min(next,TideWallLimit(m.spitOrigin,m.spitDirection,next));
   if(next<before-.001f){StopSpit(m);m.recovery=.90f;return;}
   m.spitTravel=next;m.spitOrb.position=SpitGround(m.spitOrigin+m.spitDirection*next,.50f);
   V beside=Flat(hero.position-m.spitOrb.position);float sideDistance=beside.magnitude;
   bool sideClear=sideDistance<=.15f||TideWallLimit(m.spitOrb.position,beside/sideDistance,sideDistance)>=sideDistance-.12f;
   if(sideClear&&SpitLaneAt(m,hero.position,before,next)&&Abs(hero.position.y+.35f-SpitGround(hero.position,.50f).y)<.65f){
    if(DodgeWindow){m.exposed=true;counterTarget=m;counterTime=.8f;m.recovery=1.35f;}
    else{if(immune<=0&&!Down&&!Flying)Injure(false,8);m.recovery=.90f;}
    StopSpit(m);return;
   }
   if(next>=m.spitLimit-.001f||next<=before+.0001f){StopSpit(m);m.recovery=.90f;}
   return;
  }
  if(m.windup>0){
   m.windup=Max(0,m.windup-dt);if(m.windup>0)return;
   m.crawlerStrike=.18f;m.spitTravel=0;m.spitFlying=true;
   if(m.warning!=null)m.warning.gameObject.SetActive(false);
   m.spitOrb.position=SpitGround(m.spitOrigin,.50f);m.spitOrb.rotation=Quaternion.LookRotation(m.spitDirection);m.spitOrb.gameObject.SetActive(true);
   return;
  }
  if(m.crawlerLaunch)return;
  m.recovery=Max(0,m.recovery-dt);if(m.recovery>0)return;m.exposed=false;
  m.cool=Max(0,m.cool-dt);if(m.cool>0||m.stun>0)return;
  V delta=Flat(hero.position-m.obj.position);float dist=delta.magnitude;
  if(dist<.25f||dist>SpitRange)return;
  V direction=delta/dist;float limit=TideWallLimit(m.obj.position,direction,SpitRange);
  if(limit<dist-.15f)return; // no targeting through a closed gate or rock
  m.spitOrigin=m.obj.position;m.spitDirection=direction;m.spitLimit=limit;m.aim=hero.position;m.windup=SpitWindup;m.cool=.72f;
  m.obj.rotation=Quaternion.LookRotation(direction);DrawSpitWarning(m);
 }
}
