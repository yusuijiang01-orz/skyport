using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass{
 // A committed strike keeps its target even when the attacker is hit.
 void Threat(Mob m,float dt){
  if(m.bossRig!=null&&!m.bossRig.beast){DwarfThreat(m,dt);return;}
  // A non-committed crawler cannot start an attack in a real launch arc.
  if(m.spitter){SpitterThreat(m,dt);return;}
  if(m.crawlerLaunch)return;
  bool boss=m.Heavy;
  float reach=boss?2.45f:m.kind==2?1.85f:1.36f;
  V delta=hero.position-m.obj.position;delta.y=0;
  if(m.windup>0){
   m.windup-=dt;
   if(m.windup>0)return;
   if(m.crawlerRig!=null)ManualTrace("crawler-contact");
   m.warning.gameObject.SetActive(false);
   if(m.crawlerRig!=null||m.statueRig!=null)m.crawlerStrike=.18f;
   V offset=hero.position-m.aim;offset.y=0;
   bool hit=offset.sqrMagnitude<=m.radius*m.radius;
   if(hit&&DodgeWindow){
    m.recovery=boss?2.2f:1.35f;
    m.exposed=true;counterTarget=m;counterTime=.8f;if(m.crawlerRig!=null)ManualTrace("crawler-perfect-dodge");Talk("完美闪避 · 反击伤害翻倍");
   }else{
    m.recovery=boss?1.15f:.84f;
    if(hit&&immune<=0&&!Down&&!Flying){
     Injure(boss||m.kind==2,boss?18:m.kind==2?12:7);
    }
   }
   return;
  }
  m.recovery=Max(0,m.recovery-dt);
  if(m.recovery>0)return;
  m.exposed=false;
  m.cool=Max(0,m.cool-dt);
  if(m.cool>0||delta.magnitude>(boss?5.8f:reach+1.4f))return;
  bool slam=boss&&m.pattern++%2==0&&delta.magnitude<3.2f;
  m.radius=slam?2.35f:reach;
  m.aim=slam?m.obj.position:hero.position;
  m.aim.y=ContinuousMine&&naturalMine?MineGroundWorld(m.aim)+.065f:m.obj.position.y+.035f;
  m.windup=slam?1.25f:boss?.9f:m.kind==2?1.05f:.78f;
  if(m.crawlerRig!=null)ManualTrace("crawler-tell");
  m.cool=boss?.28f:.6f;
  if(m.warning==null){
   var ring=new Form();
   for(int j=0;j<24;j++){
    V a=Quaternion.Euler(0,j*15,0)*V.forward,b=Quaternion.Euler(0,(j+1)*15,0)*V.forward;
    ring.Quad(a*.86f,a,b,b*.86f,Form.Hex(0xff4639));
   }
   m.warning=ring.Finish("Attack warning",m.obj.parent,toon);
   m.warning.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  m.warning.position=m.aim;
  m.warning.localScale=V.one*m.radius;
  m.warning.gameObject.SetActive(true);
  if(boss)Talk(slam?"守卫震地 · 离开红圈":"守卫重击 · 翻滚反击");
 }
 int swingId,fps,frameCount;
 float kick,safeJump,fpsTime;
 MaterialPropertyBlock tint;
 int flashId,deathFadeId;
 void SkillPush(Mob m,V direction,float amount){
  if(m.bossRig!=null||m.hp<=0)return;
  V next=V.ClampMagnitude(m.shove+direction*amount,.46f);
  m.skillLag+=next-m.shove;m.shove=next;
 }
 void Meter(float dt){
  if(iaiRushTime<1)iaiRushTime+=dt;
  if(iaiStorm.seconds>0){
   iaiStorm.seconds+=dt;
   if(iaiStorm.seconds>=.325f)iaiStorm=default;
  }
  recoilLeft=Max(0,recoilLeft-dt);iaiPunch=Max(0,iaiPunch-dt);
  kick=MoveTowards(kick,0,dt*.5f);
  frameCount++;fpsTime+=Time.unscaledDeltaTime;
  if(fpsTime>=.7f){fps=RoundToInt(frameCount/fpsTime);fpsTime=0;frameCount=0;AdjustPixels();}
 }
 void Tint(Mob m,float amount){
  if(BareIai||BareSpear)amount=0;
  if(ReducedWeaponFx)amount*=.22f;
  tint.SetFloat(flashId,m.crawlerRig!=null?amount*.60f:amount);tint.SetFloat(deathFadeId,0);m.surface.SetPropertyBlock(tint);
 }
 Mob Enemies(float dt,bool iaiPause=false){
  Mob best=null;float score=100;
  var enemies=ActiveEnemies;
  for(int i=0;i<enemies.Length;i++){
   var m=enemies[i];
   if(iaiPause&&iaiDrawWave.victims.Contains(m))continue;
   if(m.spearOpening>0)m.spearOpening=m.hp<=0?0:Max(0,m.spearOpening-dt);
   if(m.iaiRecoilTime>0)m.iaiRecoilTime=Max(0,m.iaiRecoilTime-dt);
   if(m.spitter&&m.hp<=0)StopSpit(m);
   if(m.kind!=0&&m.hp<=0&&m.death<=0)continue;
   if(m.down>0){
    m.down-=dt;
    if(m.down<=0){
     m.hp=m.maxHp;m.cool=1;m.hammerStun=m.wetUntil=0;m.shove=m.skillLag=V.zero;m.air=m.vy=m.stun=m.flash=0;m.crawlerLaunch=false;
     m.obj.localScale=V.one;Tint(m,0);m.obj.gameObject.SetActive(true);
    }else continue;
   }
   if(m.flash>0){
    m.flash=Max(0,m.flash-dt);Tint(m,Clamp01((m.flash-.34f)*10));
   }
   if(m.death>0){
    m.death=Max(0,m.death-dt);
    float u=1-m.death/.68f;
    if(QuarryGuardian(m)&&m.bossRig!=null){
     BeastDefeat(m,u);
     if(m.death<=0){m.obj.gameObject.SetActive(false);m.down=15;}
     continue;
    }
    if(m.statueRig!=null){PoseAstraStatueDefeat(m,u);if(m.death<=0){m.obj.gameObject.SetActive(false);m.down=15;}continue;}
    if(m.crawlerRig!=null){
     if(m.iaiFlight)StepIaiFlight(m,dt);
     PoseCrawlerDefeat(m,u);
     if(m.death<=0){m.obj.gameObject.SetActive(false);m.down=15;}
     continue;
    }
    m.obj.position=m.anchor+m.shove*u+V.up*(3.65f*u*(1-u)-u*m.air);
    float size=1-SmoothStep(0,1,(u-.42f)/.52f);
    m.obj.localScale=new V(size*(1+.32f*Sin(u*PI)),size*(1-.39f*Sin(u*PI)),size);
    m.obj.Rotate(0,0,dt*290);
    if(m.death<=0){m.obj.gameObject.SetActive(false);m.down=15;}
    continue;
   }
   V prior=m.obj.position;
   m.crawlerStrike=Max(0,m.crawlerStrike-dt);
   m.stun=Max(0,m.stun-dt);m.hammerStun=Max(0,m.hammerStun-dt);
   if(m.iaiFlight)StepIaiFlight(m,dt);
   else if(m.spinLift){
    if(UndertowRules.StepAir(ref m.air,ref m.vy,dt)){
     m.spinLift=false;
     if(m.slam)ShellImpact(m);
     else ManualTrace("spin-land");
    }
   }else{
    m.vy-=dt*13;
    m.air=Max(0,m.air+m.vy*dt);
   }
   if(m.air<=0){m.vy=0;if(m.crawlerLaunch){m.crawlerLaunch=false;m.recovery=Max(m.recovery,.18f);}}
   float bob=Sin(time*3+i*2);
   if(m.stun<=0)m.shove=V.MoveTowards(m.shove,V.zero,dt*.87f);
   if(m.kind==0&&m.stun<=0){
    V pursuit=hero.position-m.center;pursuit.y=0;
    if(pursuit.magnitude<4.6f&&pursuit.magnitude>1.1f&&page==0&&!inspect)
     m.shove=V.MoveTowards(m.shove,V.ClampMagnitude(pursuit,1.65f),dt*2.4f);
   }
   if(m.kind!=0&&m.windup<=0&&m.recovery<=0&&!m.spitFlying&&m.dwarfGap<=0&&!(trial==4&&m.Heavy)&&!QuarryGuardian(m)){
    V chase=hero.position-m.center;chase.y=0;
    if(chase.magnitude>(m.spitter?4.1f:1.02f)&&chase.magnitude<7.8f&&m.stun<=0){
     V next=V.MoveTowards(m.center,hero.position-V.up*lift,dt*(m.kind==1?1.76f:.94f));
     if(ContinuousMine){
      V c=QuarryCenter;next=new V(Clamp(next.x,c.x-4.25f,c.x+4.25f),0,Clamp(next.z,c.z-4.55f,c.z+4.55f));
      if(!naturalMine||naturalNav.Surface(next.x-MineOrigin.x,next.z-MineOrigin.z,.28f))m.center=new V(next.x,naturalMine?MineGroundWorld(next):0,next.z);
     }else m.center=next;
    }
   }
   V q=(trial==4&&m.Heavy||QuarryGuardian(m)||m.bossRig!=null)?m.center:m.center+(m.spitter?V.zero:new V(.36f*bob,0,Cos(time*1.9f+i)*.27f))+m.shove;
   if(m.spinLift||m.iaiFlight)q=m.liftOrigin;
   else if(m.liftOrigin!=V.zero){
    // Ease back into the idle sway instead of snapping sideways on landing.
    V resting=Flat(q);
    q=V.MoveTowards(Flat(m.liftOrigin),resting,dt*2.7f);
    m.liftOrigin=q==resting?V.zero:q;
   }
   if(m.skillLag.sqrMagnitude>0){
    m.skillLag=V.MoveTowards(m.skillLag,V.zero,dt*3.6f);
    q-=m.skillLag;
   }
   if(ContinuousMine&&naturalMine&&!naturalNav.Surface(q.x-MineOrigin.x,q.z-MineOrigin.z,.16f))q=m.center;
   m.obj.position=(m.kind==0?At(q.x,q.z):new V(q.x,ContinuousMine&&naturalMine?MineGroundWorld(q):0,q.z))+V.up*(.025f+(m.stun>0?m.air:m.bossRig!=null?0:.17f*Pow(Max(bob,0),3)));
   float squash=m.flash>0?.53f*Exp(-8*(.49f-m.flash))*Cos(29*(.49f-m.flash)):0;
   m.obj.localScale=m.bossRig!=null||m.crawlerRig!=null||m.statueRig!=null?m.baseScale:V.Scale(m.baseScale,new V(1+squash*.68f,1-squash+(m.stun>0?0:.16f*bob),1+squash*.68f));
   V d=m.obj.position-hero.position;d.y=0;
   float dist=d.magnitude;
   if(trial==4&&m.Heavy)CrabPose(m);
   else if(!QuarryGuardian(m)&&dist>.01f&&(m.bossRig==null||m.windup<=0&&m.dwarfGap<=0&&!DwarfVisualCommitted(m))){
    // Freeze the real crawler facing during its committed warning; the
    // original target and damage circle remain authoritative.
    if(m.crawlerRig==null||m.windup<=0&&m.crawlerStrike<=0)m.obj.rotation=Quaternion.LookRotation(d)*Quaternion.Euler(m.crawlerRig!=null||m.statueRig!=null?0:-squash*60,0,m.crawlerRig!=null||m.statueRig!=null?0:squash*27);
   }
   if(m.crawlerRig!=null&&(page!=0||inspect)){PoseCrawler(m,prior,dt,bob);continue;}
   if(m.statueRig!=null&&(page!=0||inspect)){PoseAstraStatue(m,prior,dt,bob);continue;}
   if(page!=0||inspect)continue;
   float facing=V.Dot(hero.forward,d.normalized);
   float rank=dist-.48f*facing-(m.stun>0?.45f:0);
   if(dist<(act==Act.Combo?2.65f:1.95f)&&rank<score){score=rank;best=m;}
   if(m.kind!=0&&!(trial==4&&InQuarry&&m.Heavy)&&!QuarryGuardian(m)){
    if(m.hammerStun<=0||m.spitFlying)Threat(m,dt);
   }
   else if(m.kind==0&&dist<1.13f&&m.stun<=0&&!Down&&!Flying&&act!=Act.Roll&&immune<=0&&(m.cool-=dt)<0){
    m.cool=1.48f;Injure(++hits%3==0);
   }
   if(m.crawlerRig!=null)PoseCrawler(m,prior,dt,bob);
   if(m.statueRig!=null)PoseAstraStatue(m,prior,dt,bob);
  }
  return best;
 }
 void Sweep(bool aerial=false,bool traced=false){
  bool sounded=false;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||m.last==swingId)continue;
   V d=m.obj.position-hero.position;
   if(Abs(d.y)>1.55f)continue;
   d.y=0;
   float range=(aerial?1.95f:impacts==3?2.34f:2.12f)+(m.bossRig!=null&&m.bossRig.beast?.32f:0);
   if(d.sqrMagnitude>range*range||d.sqrMagnitude>.01f&&V.Dot(hero.forward,d.normalized)<(impacts==3?.35f:.09f))continue;
   V? contact=null;
   if(traced){
    float at=ContactTime(impacts,aerial);
    if(!EdgeContact(m,at-.021f,at+.075f,out var hit))continue;
    contact=hit;
   }
   if((traced||aerial)&&ContinuousMine&&d.magnitude>.20f&&TideWallLimit(hero.position,d.normalized,d.magnitude-.1f)<d.magnitude-.20f)continue;
   if(trial==4&&m.Heavy&&step==0&&crabMove==CrabMove.Stuck){
    m.last=swingId;
    if(++shellHits>=3)BreakShell(m);
    else Talk("钳甲裂纹 · "+shellHits+"/3");
    continue;
   }
   if(QuarryGuardian(m)&&step==0){m.last=swingId;GuardianArmoredHit(m,impacts,contact);continue;}
   if(m.Heavy&&TrialBoss&&step<(trial==7||trial==9?3:1)){
    m.last=swingId;EmitImpact(m,impacts,true,contact);Talk(trial==7||trial==9?"先解除场地装置":"引守卫撞柱破甲");
    continue;
   }
   if(trial==7&&m.Heavy&&impacts==3&&m.windup>0){
    m.windup=0;m.recovery=1.6f;m.warning.gameObject.SetActive(false);Talk("已打断喷雾");
   }
   bool pursuit=aerial&&m.crawlerLaunch&&m.air>.10f;
   m.last=swingId;m.lastImpact=impacts;EmitImpact(m,impacts,false,contact);
   if(!sounded&&!(pursuit&&m.spinLift)){BladeSound(impacts,aerial,true);sounded=true;}
   m.flash=.49f;if(m.kind==0)m.cool=1.05f;
   m.stun=impacts==1?.46f:.83f;
   m.shove=V.ClampMagnitude(m.shove+d.normalized*.22f,.44f);
   m.vy=pursuit?(impacts==1&&!m.spinLift?1.46f:-3.4f):aerial?1.75f:impacts==1?1.75f:4.95f;
   if(m.kind!=0&&(m.windup>0||m.Heavy)){
    m.stun=m.vy=0;m.shove=V.zero;
   }
   Tint(m,1);
   if(aerial)kick=.013f;
   else{kick=impacts==3?.067f:.036f;freeze=impacts==3?.082f:.042f;}
   int baseDamage=QuarryGuardian(m)?QuarryDuelRules.Damage(m.exposed,impacts):m.exposed?2:1;
   int damage=WeaponProgression.Damage(life.weaponRank,impacts,baseDamage);
   m.lastDamage=Min(m.hp,damage);m.hp=Max(0,m.hp-damage);if(QuarryGuardian(m))GuardianHealth(m);ManualTrace(aerial?"air-damage":"melee-damage",m.lastDamage);
   // Preserve ordinary second-hit impulse. A successful exposed first-hit
   // counter offers the same launch opportunity without adding damage.
   // Native surviving crawlers only, never interrupt a committed attack.
   if(!aerial&&(impacts==2||impacts==1&&m.exposed)&&m.crawlerRig!=null&&m.bossRig==null&&m.hp>0&&m.windup<=0&&m.vy>0&&!m.crawlerLaunch){
    m.crawlerLaunch=true;m.vy=4.95f;m.stun=Max(m.stun,.83f);ManualTrace("crawler-launch",m.lastDamage);
   }
   if(pursuit){
    ManualTrace("air-pursuit-damage",m.lastDamage);
    if(m.spinLift){
     m.slam=true;m.vy=-UndertowRules.DropSpeed;
     m.lastImpact=3; // Keep the aerial return window moving through the spike.
     SkillRecoil(d.normalized,true);
     EmitSkillSpectacleHit(m.obj.position+V.up*.34f,d.normalized,false);
     ManualTrace("spin-spike",RoundToInt(100*m.air));
    }
   }
   if(m.hp==0)FinishSwordKill(m,d.normalized);
  }
 }
 void FinishSwordKill(Mob m,V direction){
  if(m.death>0)return;
  if(m.iaiFlight&&m.crawlerRig==null){m.iaiFlight=false;m.iaiKnock=m.liftOrigin=V.zero;}
  if(m.warning!=null)m.warning.gameObject.SetActive(false);
  m.crawlerLaunch=false;m.death=.68f;m.anchor=m.obj.position;m.shove=m.slam?V.zero:direction*.84f;
  if(m.kind!=0)return;
  life.ore++;if(++life.kills%2==0)life.gear++;Reward();Talk("讨伐 +30 金 · 矿石 +1"+(life.kills%2==0?" · 装备 +1":""));
 }
 void DamageLabels(){
  foreach(var m in ActiveEnemies){
   if(m.flash<=0&&m.death<=0)continue;
   bool killed=m.death>0;
   float t=killed?1-m.death/.68f:1-m.flash/.49f;
   V a=cam.WorldToScreenPoint(m.obj.position+V.up*(m.bossRig!=null?1.18f:m.kind==1?.48f:.58f));
   if(a.z<=0)continue;
   float x=MapTouch(a).x,y=MapTouch(a).y;
   Color c=killed?cream:m.lastDamage==0?Form.Hex(0x96efff):m.lastImpact==3?gold:mint;c.a=1-t*t;
   Text(killed?"击破":m.lastDamage==0?"裂甲":"-"+m.lastDamage,x-65,y-94-t*76,killed?34:m.lastImpact==3?35:29,c,true,130);
   if(ReducedWeaponFx)continue;
   for(int i=0;i<(killed?16:9);i++){
    float theta=i*2.4f,r=(27+118*t)*(1+.22f*Sin(i*5)),s=(killed?14:9)*(1-t);
    Box(new Rect(x+r*Cos(theta),y+r*Sin(theta)+46*t*t,s,s),i%2==0?c:new Color(1,1,.82f,c.a),s*.5f);
   }
  }
 }
}
