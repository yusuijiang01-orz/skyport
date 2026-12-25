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
  bool walking=m.windup<=0&&m.recovery<=0&&m.stun<=0;
  float motion=walking?Clamp01(speed/1.5f):0;
  m.crawlerGait=(m.crawlerGait+distance*10f)%(2*PI);
  // Original logical y/bounds remain unchanged; cancel its decorative
  // placeholder bob only on the visible model, grounding the actual feet.
  r.root.localPosition=V.down*(m.stun>0?0:.17f*Pow(Max(bob,0),3));
  float u=1-Clamp01(m.windup/.78f);
  float load=m.windup>0?MineBossMotion.Load(u):0;
  float contact=m.windup>0?MineBossMotion.Contact(u):Clamp01(m.crawlerStrike/.18f);
  float recoil=m.flash>0?Clamp01((m.flash-.26f)/.23f):0;
  r.Rotate("chest",12*load-17*contact-8*recoil,0,Sin(m.crawlerGait)*2*motion);
  r.Rotate("head",22*load-28*contact-10*recoil,Sin(time*2)*2);
  for(int s=-1;s<=1;s+=2){
   string side=s<0?"L":"R";
   r.Rotate("jaw_"+side,5*load-7*contact,-s*(32*load-20*contact),0);
   for(int i=0;i<3;i++){
    float phase=m.crawlerGait+(i+(s>0?1:0))*PI;
    float swing=Sin(phase)*motion,raise=Max(0,Cos(phase))*motion;
    r.Rotate("leg_"+side+i+"_upper",0,swing*23,-s*(raise*14+(i==0?18*load-17*contact:3*load)));
    r.Rotate("leg_"+side+i+"_lower",swing*8,0,s*(raise*22+(i==0?15*load-11*contact:2*load)));
   }
  }
 }
}
