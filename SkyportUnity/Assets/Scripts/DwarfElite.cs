using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 partial void DwarfNativeBegin(Mob m);
 partial void DwarfNativePose(Mob m,int contactAttack,int contactChain,float dt,bool moving,ref bool posed);
 Mob BuildDwarfElite(){
  var root=Node("矮人符文守护者",quarryRoot,new V(0,0,2.8f));
  if(naturalMine)root.position=NaturalEncounterPoint(root.position);
  var rig=LoadMineBoss(root,false);
  if(rig==null){Destroy(root.gameObject);return QuarryEnemy(2,0,2.8f);}
  return new Mob{obj=root,surface=rig.surface,bossRig=rig,center=root.position,kind=2,hp=10,maxHp=10,cool=.85f};
 }
 void DwarfBegin(Mob m,int attack,int chain){
  m.dwarfAttack=attack;m.dwarfChain=chain;
  m.windup=m.dwarfDuration=MineBossMotion.DwarfWarning(attack,chain);
  m.radius=MineBossMotion.DwarfRadius(attack,chain);m.exposed=false;
  V from=Flat(m.center-QuarryCenter),toward=Flat(hero.position-m.center);
  V dir=toward.sqrMagnitude>.001f?toward.normalized:V.back;
  // Hammer and shield attacks only cover a reachable, locked front point.
  V local=attack==2?from:from+dir*Min(toward.magnitude,chain==0&&attack==1?1.15f:1.55f);
  m.aim=QuarryCenter+local;
  m.obj.rotation=Quaternion.LookRotation(-dir);
  ClearMarker(ref m.warning);
  m.warning=QuarryDisk("矮人 · "+(attack==2?"符文震地":attack==1&&chain==0?"盾击":"采掘锤"),local,m.radius,Hex(0xffc476),Hex(0x944137));
  Talk(attack==2?"符文震地 · 远离光圈":attack==1?(chain==0?"盾击连招 · 留意第二击":chain==1?"第二段 · 横锤扫击":"第三段 · 蓄力重锤"):"采掘锤横扫 · 向侧面闪避");
  DwarfNativeBegin(m);
 }
 void DwarfThreat(Mob m,float dt){
  int contactAttack=-1,contactChain=0;
  m.dwarfImpact=Max(0,m.dwarfImpact-dt);
  if(m.windup>0){
   m.windup=Max(0,m.windup-dt);
   if(m.windup<=0){
    bool hit=Flat(hero.position-m.aim).sqrMagnitude<=m.radius*m.radius;
    bool dodged=hit&&DodgeWindow;
    ClearMarker(ref m.warning);
    m.dwarfImpact=.16f;contactAttack=m.dwarfAttack;contactChain=m.dwarfChain;
    if(dodged){counterTarget=m;counterTime=.8f;Talk("精确闪避 · 守护者失衡");}
    else if(hit&&immune<=0&&!Down&&!Flying){Injure(true,MineBossMotion.DwarfDamage(m.dwarfAttack,m.dwarfChain));}
    int next=MineBossMotion.DwarfNext(m.dwarfAttack,m.dwarfChain,dodged);
    if(next>=0){m.dwarfGap=.18f;m.dwarfChain=next;}
    else{
     m.exposed=dodged;m.dwarfAttack=-1;
     m.recovery=dodged?1.9f:1.15f;m.cool=.35f;
    }
   }
  }else if(m.dwarfGap>0){
   m.dwarfGap=Max(0,m.dwarfGap-dt);
   if(m.dwarfGap==0)DwarfBegin(m,m.dwarfAttack,m.dwarfChain);
  }else if(m.recovery>0){
   m.recovery=Max(0,m.recovery-dt);if(m.recovery==0)m.exposed=false;
  }else{
   m.cool=Max(0,m.cool-dt);
   if(m.cool<=0&&Flat(hero.position-m.center).magnitude<=3.05f)
    DwarfBegin(m,m.pattern++%3,0);
  }
  float gap=Flat(hero.position-m.center).magnitude;bool moving=m.windup<=0&&m.recovery<=0&&m.dwarfGap<=0&&gap>1.1f&&gap<7.8f;
  bool posed=false;DwarfNativePose(m,contactAttack,contactChain,dt,moving,ref posed);
  if(!posed)m.bossRig.DwarfPose(m.windup>0?m.dwarfAttack:-1,m.dwarfChain,1-Clamp01(m.windup/Max(.01f,m.dwarfDuration)),m.dwarfImpact,time,moving,m.exposed);
 }
}
