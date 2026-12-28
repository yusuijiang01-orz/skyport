using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Pose the two original paired-statue behaviors on their independently authored skeletons.
 // No extra damage/hitbox or target changes: generic Threat owns the committed impact clock.
 void PoseAstraStatue(Mob m,V prior,float dt,float bob){
  var r=m.statueRig;r.Reset();
  r.root.localPosition=V.down*(m.stun>0?0:.17f*Pow(Max(bob,0),3));
  r.root.localRotation=Quaternion.identity;
  V delta=m.obj.position-prior;delta.y=0;
  float speed=dt>.0001f?delta.magnitude/dt:0;
  bool walking=m.windup<=0&&m.recovery<=0&&m.stun<=0;
  m.crawlerGait=(m.crawlerGait+delta.magnitude*7.8f)%(2*PI);
  float gait=walking?Sin(m.crawlerGait)*Clamp01(speed/.94f):0;
  r.Rotate("thigh.R",gait*20);r.Rotate("thigh.L",-gait*20);
  r.Rotate("shin.R",Max(0,-gait)*16);r.Rotate("shin.L",Max(0,gait)*16);
  r.Rotate("upper_arm.R",gait*6);r.Rotate("upper_arm.L",-gait*6);
  bool shield=r.key=="astra-tide";
  float dur=m.radius>2.3f?1.25f:.9f;
  float u=1-Clamp01(m.windup/dur);
  float load=m.windup>0?MineBossMotion.Load(u):0;
  float hit=m.windup>0?MineBossMotion.Contact(u):Clamp01(m.crawlerStrike/.18f);
  float recoil=MineBossMotion.CrawlerRecoil(m.flash);
  r.Rotate("chest",shield?10*load-18*hit:13*load-31*hit,shield?20*load-28*hit:-24*load+42*hit,3*gait);
  r.Rotate("head",-8*load+8*hit+8*recoil);
  if(shield){
   r.Rotate("upper_arm.L",50*load+35*hit,-8*load,-18*load);
   r.Rotate("forearm.L",22*load-12*hit);r.Rotate("upper_arm.R",12*load-16*hit);
  }else{
   r.Rotate("upper_arm.R",-48*load+92*hit,-25*load+35*hit,-16*load);
   r.Rotate("forearm.R",34*load-26*hit);r.Rotate("upper_arm.L",18*load);
  }
  r.Rotate("pelvis",7*recoil,10*recoil);
 }
 void PoseAstraStatueDefeat(Mob m,float u){
  var r=m.statueRig;r.Reset();float sink=MineBossMotion.Smooth(Clamp01(u/.7f));
  m.obj.position=m.anchor+V.ClampMagnitude(Flat(m.shove),.25f)*sink-V.up*m.air*sink;
  m.obj.localScale=m.baseScale;r.root.localPosition=V.down*.24f*sink;
  r.root.localRotation=Quaternion.Euler(20*sink,0,12*sink);
  r.Rotate("chest",32*sink);r.Rotate("head",-14*sink);
  r.Rotate("thigh.R",-35*sink);r.Rotate("thigh.L",-35*sink);
  r.Rotate("shin.R",55*sink);r.Rotate("shin.L",55*sink);
  tint.SetFloat(flashId,0);tint.SetFloat(deathFadeId,MineBossMotion.CrawlerFade(u));m.surface.SetPropertyBlock(tint);
 }
}
