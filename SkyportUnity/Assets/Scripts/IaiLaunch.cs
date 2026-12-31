using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 Mob iaiJuggleTarget;
 // Leave the navigation capsule on the floor. Raise both the rig and its
 // sampled weapon edge, without entering the free-jump attack state.
 float iaiRise,iaiPursuitTime,iaiLandingWeight;
 void StepIaiPursuit(float before,float after){
  float dt=after-before;
  iaiPursuitTime=Max(0,iaiPursuitTime-dt);
  float height=iaiPursuitTime>0?Clamp(IaiLiftHeight-.19f,0,1.15f):0;
  height*=1-IaiEase(.16f,.34f,after-iaiContact);
  iaiRise=MoveTowards(iaiRise,height,dt*(height>iaiRise?5.8f:7.6f));
  if(after<=iaiContact+.16f)iaiLandingWeight=IaiEase(0,.53f,iaiRise);
 }
 // Step outside, reverse into the launcher, sweep wide after passing through.
 bool StepIaiFlank(float before,float after){
  if(!IaiTarget(iaiMark))return false;
  bool cross=iaiCut==2||iaiCut==4;
  if(iaiDashStopped&&!cross)return false;
  // Peel off the line before crossing. Brake on a short arc on the far side.
  if(cross&&!iaiDashStopped&&after>=iaiContact-.102f)return false;
  float span=iaiCut==0?.144f:.16f;
  float Arc(float t)=>cross?
   (iaiDashStopped?IaiEase(-.099f,.018f,t-iaiContact):IaiEase(-.163f,-.104f,t-iaiContact)):
   IaiEase(-span,.024f,t-iaiContact);
  float step=Arc(after)-Arc(before);
  if(step<=0)return false;
  V start=hero.position,radial=Flat(start-iaiMark.obj.position);
  float radius=radial.magnitude;
  if(radius<.1f||radius>3.55f)return false;
  float degrees=iaiCut==0?76:iaiCut==1?-96:iaiCut==3?123:
   (iaiCut==2?1:-1)*(iaiDashStopped?29:-18);
  float gap=Max(1.34f,GaleStop(iaiMark)+.16f);
  if(cross&&!iaiDashStopped)gap=Min(1.84f,radius+.34f);
  else if(iaiCut==3)gap+=.13f;
  float length=Lerp(radius,gap,step/Max(.001f,1-Arc(before)));
  // Shorten the arc near walls before falling back to the straight step.
  for(int i=0;i<4;i++){
   float angle=degrees*iaiCameraSide*step*(i==3?0:1f/(1<<i));
   V delta=Quaternion.AngleAxis(angle,V.up)*radial.normalized*length-radial;
   if(!CanIaiLand(start,start+delta)||!IaiClear(start+delta,iaiMark.obj.position))continue;
   TravelBy(delta);
   if((Flat(hero.position-start)-delta).sqrMagnitude>.0004f||Abs(hero.position.y-start.y)>.4f){hero.position=start;continue;}
   iaiDash+=delta.magnitude;FaceFlashTarget();return true;
  }
  return false;
 }
 float IaiLiftHeight=>iaiJuggleTarget!=null&&iaiJuggleTarget.iaiFlight&&iaiJuggleTarget.hp>0?iaiJuggleTarget.air:0;

 // Ordinary opponents only. A committed attack, an existing launcher,
 // a projectile in flight or an armoured rig retains its own combat rules.
 bool IaiLaunch(Mob m,IaiMove move,bool heavy,V forward){
  if(move==IaiMove.Draw&&iaiDrawWave.cut!=1&&!m.iaiFlight||m.spitter||m.spinLift||m.statueRig!=null||m.bossRig!=null||
     m.Heavy||m.windup>0||m.crawlerStrike>0||m.crawlerLaunch&&!m.iaiFlight)return false;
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
   if(move==IaiMove.Draw){
    // Each follow-up changes the flight path, without increasing the height cap.
    int cut=iaiDrawWave.cut;
    V tangent=V.Cross(V.up,forward)*(cut%2==0?1:-1);
    m.iaiKnock=(forward*.54f+tangent).normalized*(cut==4?.34f:cut==3?.19f:.235f);
   }else if(heavy)m.iaiKnock=forward*.18f;
  }
  if(!IaiTarget(iaiJuggleTarget)||!iaiJuggleTarget.iaiFlight)iaiJuggleTarget=m;
  if(move==IaiMove.Draw&&act==Act.Iai&&iaiMove==move&&iaiCut>0&&m.hp>0&&
     m==iaiJuggleTarget&&Flat(m.obj.position-hero.position).sqrMagnitude<4.84f)iaiPursuitTime=.45f;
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
