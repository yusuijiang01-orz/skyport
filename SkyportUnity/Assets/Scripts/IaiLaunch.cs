using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 Mob iaiJuggleTarget;
 // Ground cuts share a checked crossing with the spear follow-through.
 // Both endpoints are legal before takeoff. Never cut through a solid boss.
 struct GroundPass {
  public V start,end,axis;
  public float progress;
  public bool active;
 }
 GroundPass iaiPass,spearPass;
 bool PlanGroundPass(ref GroundPass pass,Mob mark,V facing,float gap){
  if(!IaiTarget(mark)||mark.Heavy||mark.bossRig!=null||mark.statueRig!=null)return false;
  V p=hero.position,d=Flat(mark.obj.position-p);
  if(d.magnitude>2.58f||V.Dot(d.normalized,facing)<.75f)return false;
  V axis=d.normalized;
  // Prefer an oblique exit if the target would hide the fighter from view.
  float lateral=V.Dot(axis,View*V.right);
  float side=V.Dot(V.Cross(V.up,axis),View*V.right)*lateral<0?-1:1;
  float angle=Abs(lateral)<.53f?side*33:0;
  for(int i=0;i<3;i++){
   V end=p+d+Quaternion.AngleAxis(i==0?angle:i==1?(angle==0?23:0):angle==0?-23:-angle,V.up)*axis*gap;
   if(!CanIaiLand(p,end)||!IaiClear(end,p+d)||Abs(HammerFloor(end)-p.y)>.42f)continue;
   pass=new GroundPass{active=true,start=p,end=end,axis=axis};
   return true;
  }
  return false;
 }
 void AdvanceGroundPass(ref GroundPass pass,float u,float turn,Mob mark){
  V start=hero.position;
  V delta=Flat(V.Lerp(pass.start,pass.end,u)-start);
  TravelBy(delta);
  if((Flat(hero.position-start)-delta).sqrMagnitude>.0004f||Abs(hero.position.y-start.y)>.40f){
   hero.position=start;pass.active=false;return;
  }
  pass.progress=u;
  V facing=IaiTarget(mark)?Flat(mark.obj.position-pass.end).normalized:-pass.axis;
  hero.rotation=Quaternion.Slerp(Quaternion.LookRotation(pass.axis),Quaternion.LookRotation(facing),turn);
 }
 bool StepIaiFlank(float before,float after){
  float beat=after-iaiContact;
  if(iaiCut==2&&iaiPass.active){
   if(iaiPass.progress<1){
    AdvanceGroundPass(ref iaiPass,IaiEase(-.164f,-.023f,beat),IaiEase(-.117f,-.023f,beat),iaiMark);
    iaiFacing=hero.forward;
   }
   return true;
  }
  if(iaiDashStopped||!IaiTarget(iaiMark))return false;
  if(iaiCut==2&&beat>=-.164f&&before<=Max(iaiLinkTime,iaiContact-.164f)&&
     PlanGroundPass(ref iaiPass,iaiMark,iaiFacing,1.32f)){
   iaiDashOrigin=hero.position;iaiBlinkEnd=iaiPass.end;iaiBlinkAt=after;iaiRushTime=0;
   iaiDashStopped=true;points=0;traceHead=traceCount=0;
   AdvanceGroundPass(ref iaiPass,IaiEase(-.164f,-.023f,beat),0,iaiMark);
   return true;
  }
  float span=iaiCut==0?.153f:iaiCut==4?.221f:.167f;
  float Arc(float t)=>IaiEase(-span,.006f,t-iaiContact);
  float step=Arc(after)-Arc(before);
  if(step<=0)return false;
  V start=hero.position,radial=Flat(start-iaiMark.obj.position);
  float radius=radial.magnitude;
  if(radius<.1f||radius>3.55f)return false;
  float degrees=iaiCut==0?41:iaiCut==1?-36:iaiCut==3?52:iaiCut==4?-45:31;
  float gap=Max(iaiCut==3?1.51f:1.29f,GaleStop(iaiMark)+.16f);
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
   m.vy=moon?5.05f:move==IaiMove.Draw?4.34f:4.73f;
   m.air=m.iaiHang=0;
   m.iaiKnock=forward*(moon?.69f:.13f);
  }else if(m.hp>0){
   // A contact extends the chain, never a button press or a scheduled beat.
   // The longer return after a draw/finisher gives time to seat and redraw.
   bool link=heavy||move!=IaiMove.Flash;
   m.iaiHang=link?.43f:.105f;
   if(move==IaiMove.Draw)m.vy=Clamp(.91f+(.66f-m.air)*3.2f,-.7f,2.8f);
   else if(link)m.vy=Clamp(1.72f+(1-m.air)*2.9f,.24f,3.7f);
   else if(m.air>.57f||m.vy<=0)m.vy=Clamp(.76f+(1-m.air)*4.6f,-.65f,2.7f);
   if(move==IaiMove.Draw){
    // Each follow-up changes the flight path, without increasing the height cap.
    int cut=iaiDrawWave.cut;
    V tangent=V.Cross(V.up,forward)*(cut%2==0?1:-1);
    m.iaiKnock=(forward*.54f+tangent).normalized*(cut==4?.34f:cut==3?.19f:.235f);
   }else if(heavy)m.iaiKnock=forward*.18f;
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
