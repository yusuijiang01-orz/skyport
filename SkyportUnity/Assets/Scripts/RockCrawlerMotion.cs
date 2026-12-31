using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Actual rigid skeleton driven by the original encounter's velocity and
 // committed threat clock; no additional damage, pursuit, or reward rules.
 void PoseCrawler(Mob m,V previous,float dt,float bob){
  var r=m.crawlerRig;r.Reset();
  V delta=m.obj.position-previous;delta.y=0;
  float distance=delta.magnitude,speed=dt>.0001f?distance/dt:0;
  bool walking=m.windup<=0&&m.recovery<=0&&m.stun<=0&&!m.crawlerLaunch;
  float motion=walking?Clamp01(speed/1.5f):0;
  m.crawlerGait=(m.crawlerGait+distance*10f)%(2*PI);
  // Original logical y/bounds remain unchanged; cancel its decorative
  // placeholder bob only on the visible model, grounding the actual feet.
  r.root.localPosition=V.down*(m.stun>0?0:.17f*Pow(Max(bob,0),3));
  float u=1-Clamp01(m.windup/(m.spitter?SpitWindup:.78f));
  float load=m.windup>0?MineBossMotion.Load(u):0;
  float contact=m.windup>0?MineBossMotion.Contact(u):Clamp01(m.crawlerStrike/.18f);
  float recoil=MineBossMotion.CrawlerRecoil(m.flash);
  float strength=m.lastImpact==3?1.25f:m.lastImpact==2?1.08f:.82f;
  float tilt=(m.lastImpact==2?-1:1)*recoil*strength;
  r.root.localPosition+=V.forward*(-.08f*recoil*strength)+V.up*(.045f*recoil);
  float airborne=m.crawlerLaunch?Clamp01(m.air/.45f):0;
  float tumble=m.spinLift?airborne:m.iaiFlight?airborne*Clamp(m.vy*.28f,-1.4f,1):0;
  r.root.localRotation=Quaternion.Euler(-18*airborne-32*tumble,0,14*airborne+23*tumble);
  if(m.iaiRecoilTime>0){
   float elapsed=1-m.iaiRecoilTime/.21f;
   float kick=Cos(elapsed*5)*(1-elapsed)*(1-elapsed);
   r.root.rotation=Quaternion.AngleAxis(kick*m.iaiTorque.magnitude,m.iaiTorque)*r.root.rotation;
  }
  r.Rotate("chest",12*load-17*contact-17*recoil*strength-20*airborne,0,Sin(m.crawlerGait)*2*motion+11*tilt);
  r.Rotate("head",(m.spitter?-28:22)*load-28*contact-18*recoil*strength,Sin(time*2)*2+9*tilt);
  for(int s=-1;s<=1;s+=2){
   string side=s<0?"L":"R";
   r.Rotate("jaw_"+side,5*load-7*contact-10*recoil,-s*(32*load-20*contact+24*recoil),0);
   for(int i=0;i<3;i++){
    float phase=m.crawlerGait+(i+(s>0?1:0))*PI;
    float swing=Sin(phase)*motion,raise=Max(0,Cos(phase))*motion;
    r.Rotate("leg_"+side+i+"_upper",0,swing*23,-s*(raise*14+(i==0?18*load-17*contact:3*load)+recoil*(10+i*4)+airborne*17));
    r.Rotate("leg_"+side+i+"_lower",swing*8,0,s*(raise*22+(i==0?15*load-11*contact:2*load)+recoil*(14+i*3)+airborne*22));
   }
  }
 }
 // Rigid shell retains its real volume. Six articulated feet tuck into the
 // body, chest slumps and jaw opens; final quarter uses a short opaque dither.
 void PoseCrawlerDefeat(Mob m,float u){
  var r=m.crawlerRig;r.Reset();float collapse=MineBossMotion.CrawlerCollapse(u);
  float f=MineBossMotion.CrawlerFade(u),side=m.lastImpact==2?-1:1;
  V shift=V.ClampMagnitude(Flat(m.shove),.32f)*collapse;
  if(m.iaiFlight){
   collapse=0;
  }else if(m.slam){
   // The defeat clock continues; the shell drops onto the actual floor
   // before the legs fold. A lethal hit cannot become another live target.
   float elapsed=u*.68f;
   float height=Max(0,m.air-UndertowRules.DropSpeed*elapsed-6.5f*elapsed*elapsed);
   m.obj.position=m.anchor-V.up*(m.air-height);
   if(height<=0&&m.spinLift){m.spinLift=false;ShellImpact(m);}
   collapse=MineBossMotion.Smooth((elapsed-.12f)/.22f);
  }else m.obj.position=m.anchor+shift+V.down*(m.air*collapse);
  m.obj.localScale=m.baseScale;
  r.root.localPosition=V.down*(.11f*collapse);r.root.localRotation=Quaternion.Euler(7*collapse,0,side*12*collapse);
  if(m.slam&&m.spinLift)r.root.localRotation=Quaternion.Euler(-38,0,32);
  if(m.iaiFlight)r.root.localRotation=Quaternion.Euler(Clamp(-10*m.vy,-38,35),0,36*Clamp01(m.air/.5f));
  r.Rotate("chest",-26*collapse,0,side*7*collapse);r.Rotate("head",38*collapse,side*12*collapse,side*9*collapse);
  for(int s=-1;s<=1;s+=2){string name=s<0?"L":"R";r.Rotate("jaw_"+name,13*collapse,-s*29*collapse,0);
   for(int i=0;i<3;i++){r.Rotate("leg_"+name+i+"_upper",0,-s*(14+i*7)*collapse,s*(24+i*4)*collapse);r.Rotate("leg_"+name+i+"_lower",0,0,-s*(49+i*3)*collapse);}
  }
  // Property block is reused for every renderer; Tint resets fade before
  // drawing living targets, so an unrelated enemy never dissolves.
  tint.SetFloat(flashId,0);tint.SetFloat(deathFadeId,f);m.surface.SetPropertyBlock(tint);
 }
}
