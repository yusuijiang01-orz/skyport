using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 Mob iaiJuggleTarget;
 float IaiLiftHeight=>iaiJuggleTarget!=null&&iaiJuggleTarget.iaiFlight&&iaiJuggleTarget.hp>0?iaiJuggleTarget.air:0;

 // Ordinary opponents only. A committed attack, an existing launcher,
 // a projectile in flight or an armoured rig retains its own combat rules.
 bool IaiLaunch(Mob m,IaiMove move,bool heavy,V forward){
  if(move==IaiMove.Draw&&iaiDrawWave.cut!=1&&!m.iaiFlight||m.spitter||m.spinLift||m.statueRig!=null||m.bossRig!=null||
     m.maxHp>5||m.windup>0||m.crawlerStrike>0||m.crawlerLaunch&&!m.iaiFlight)return false;
  if(m.hp<=0&&m.crawlerRig==null)return false;
  bool moon=move==IaiMove.Moon;
  if(!m.iaiFlight){
   m.iaiFlight=m.crawlerLaunch=true;
   m.liftOrigin=m.obj.position;
   m.shove=m.skillLag=V.zero;
   m.vy=moon?5.05f:4.73f;
   m.air=m.iaiHang=0;
   m.iaiKnock=forward*(moon?.69f:.13f);
  }else if(m.hp>0){
   // A contact extends the chain, never a button press or a scheduled beat.
   // The longer return after a draw/finisher gives time to seat and redraw.
   bool link=heavy||move!=IaiMove.Flash;
   m.iaiHang=link?.43f:.105f;
   if(link)m.vy=Clamp(1.72f+(1-m.air)*2.9f,.24f,3.7f);
   else if(m.air>.57f||m.vy<=0)m.vy=Clamp(.76f+(1-m.air)*4.6f,-.65f,2.7f);
   if(heavy)m.iaiKnock=forward*.18f;
  }
  if(!IaiTarget(iaiJuggleTarget)||!iaiJuggleTarget.iaiFlight)iaiJuggleTarget=m;
  if(m.hp==0){
   // Do not keep a defeated target alive to finish the animation.
   // Its shell completes a shorter arc inside the normal defeat clock.
   m.iaiHang=0;
   m.vy=heavy?-UndertowRules.DropSpeed:Min(m.air>.65f?1.42f:3.47f,Max(1.05f,m.vy));
   m.iaiKnock=forward*(heavy?.48f:.72f);
  }
  m.stun=Max(m.stun,1.05f);
  return true;
 }
 // Both live and defeated crawlers follow the same trajectory. Never skip
 // the wall sweep, even on a lethal hit or if the player has changed weapons.
 void StepIaiFlight(Mob m,float dt){
  float hang=Min(m.iaiHang,dt);
  m.iaiHang-=hang;
  m.air+=m.vy*hang-2*hang*hang;
  m.vy-=4*hang;
  bool landed=UndertowRules.StepAir(ref m.air,ref m.vy,dt-hang);
  float distance=m.iaiKnock.magnitude;
  if(distance>.0001f){
   V dir=m.iaiKnock/distance;
   float stepLength=Min(distance,(m.vy<-6?5.4f:2.55f)*dt);
   float allowed=IaiLimit(m.liftOrigin,dir,stepLength);
   m.liftOrigin+=dir*allowed;
   m.iaiKnock=allowed<stepLength-.0001f?V.zero:m.iaiKnock-dir*allowed;
  }
  V ground=m.liftOrigin;
  if(m.kind==0)ground=At(ground.x,ground.z);
  else ground.y=ContinuousMine&&naturalMine?MineGroundWorld(ground):0;
  m.obj.position=ground+V.up*(.025f+m.air);
  if(!landed)return;
  m.iaiFlight=false;m.iaiHang=0;m.iaiKnock=V.zero;
  if(m.hp==0){m.anchor=m.obj.position;m.shove=V.zero;m.liftOrigin=V.zero;}
  else m.stun=Max(m.stun,.19f);
  if(ContinuousMine&&!ReducedWeaponFx)ShellImpact(m);
  else EmitImpact(m,1,false,ground+V.up*.08f);
 }
}
