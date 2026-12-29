using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 // These fields are scoped to trial 0. Other trials, reward validation and
 // the shared economic system retain their existing code paths.
 Rules.Move guardianMove;
 float guardianTimer,guardianDuration;
 int guardianPattern,guardianCracks,guardianPillar=-1,guardianCombo,guardianClaw,guardianLastClaw;
 float guardianImpact;Rules.Move guardianLastStrike;
 bool guardianHit,guardianEnraged,quarryManualSaved,quarryOldAuto;
 V guardianFrom,guardianEnd,guardianDirection=V.back;
 Transform guardianLeft,guardianRight,guardianPlateLeft,guardianPlateRight,guardianCore;
 Transform guardianWarn,rockWarn,rockFall,rockDrop;
 V rockTarget;
 float rockWait,rockTime,rockFade;
 bool QuarryDuel=>InQuarry&&trial==0&&quarryStage==3;
 bool QuarryGuardian(Mob m)=>QuarryDuel&&m.maxHp>5;
 void QuarryArt(int stage){
  // Built into the existing chamber; all trim uses the project's Form
  // geometry and materials. No external art, or collision surprises.
  var f=new Form();
  Color dark=Hex(0x292f3a),copper=Hex(0x916143),iron=Hex(0x596571);
  for(int side=-1;side<=1;side+=2){
   for(int j=0;j<5;j++){
    float z=j*2.25f-4.9f;
    f.Block(new V(side*5.03f,.47f,z),new V(.65f,.94f,.74f),dark);
    f.Block(new V(side*5.02f,1.98f,z),new V(.25f,1.95f,.42f),copper);
    f.Beam(new V(side*5.02f,2.6f,z),new V(side*4.72f,2.16f,z),.21f,iron);
    for(int k=0;k<3;k++){
     float y=.18f+k*.14f;
     f.RoundProp(new V(side*(4.70f-k*.07f),y,z+.18f*k),new V(.24f,.32f+k*.09f,.23f),Hex(stage==3?0x5ac0bc:stage==2?0x70bfc0:0x738f8d),6,.28f,Quaternion.Euler(0,j*19,side*28));
    }
   }
   f.Block(new V(side*1.76f,.027f,-.6f),new V(.055f,.055f,9.4f),iron);
  }
  for(int i=0;i<15;i++)f.Block(new V(0,.025f,-5+i*.65f),new V(3.75f,.045f,.13f),Hex(0x584637));
  if(stage==2){
   for(int side=-1;side<=1;side+=2){
    for(int j=0;j<4;j++){
     float z=j*1.1f-2.2f;
     f.RoundProp(new V(side*4.54f,.24f,z),new V(.52f,.38f,.43f),Hex(0x536471),6,.30f,Quaternion.Euler(0,j*41,0));
     f.PropPipe(new V(side*4.62f,.25f,z+.15f),new V(side*4.53f,.86f,z+.05f),.13f,.025f,Hex(0x77dccc),6);
    }
   }
  }
  if(stage==3){
   f.Block(new V(0,.76f,5.14f),new V(3.35f,1.55f,.55f),dark);
   f.Block(new V(0,2.7f,5.12f),new V(3.7f,.32f,.62f),copper);
   for(int side=-1;side<=1;side+=2){
    f.Block(new V(side*1.7f,1.42f,5.12f),new V(.28f,2.8f,.65f),iron);
    f.RoundProp(new V(side*2.3f,1.15f,4.8f),new V(.31f,.75f,.31f),Hex(0x55d8bd),8,.1f);
   }
  }
  f.Finish("采石场 · 矿轨与岩层",quarryRoot,earth);
 }
 // The marker is composed of a dim, filled footprint and bright edge.
 // Rebuilt only at attack transitions, never every frame.
 Transform QuarryDisk(string name,V p,float radius,Color edge,Color fill){
  var f=new Form();
  for(int j=0;j<36;j++){
   V a=Quaternion.Euler(0,j*10,0)*V.forward,b=Quaternion.Euler(0,(j+1)*10,0)*V.forward;
   f.Quad(V.zero,a*.92f,b*.92f,V.zero,fill);
   f.Quad(a*.92f,a,b,b*.92f,edge);
  }
  // Sample the real floor under the same XZ disk used at contact.
  if(naturalMine)for(int i=0;i<f.pts.Count;i++){
   V v=f.pts[i];v.y=MineGroundWorld(QuarryCenter+p+v*radius)-QuarryCenter.y;f.pts[i]=v;
  }
  var t=f.Finish(name,quarryRoot,toon);t.localPosition=p+V.up*.075f;t.localScale=new V(radius,1,radius);
  var r=t.GetComponent<Renderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  return t;
 }
 void ClearMarker(ref Transform t){
  if(t==null)return;
  t.gameObject.SetActive(false);
  // Form.Finish creates a unique runtime mesh for these small markers.
  var filter=t.GetComponent<MeshFilter>();
  if(filter!=null&&filter.sharedMesh!=null){var mesh=filter.sharedMesh;filter.sharedMesh=null;Destroy(mesh);}
  Destroy(t.gameObject);t=null;
 }
 void ClearQuarryMarkers(){
  ClearMarker(ref guardianWarn);ClearMarker(ref rockWarn);ClearMarker(ref rockDrop);ClearMarker(ref rockFall);
 }
 partial void GuardianNativeTelegraph(Transform marker);
 void QuarryLine(V from,V to,float width){
  ClearMarker(ref guardianWarn);
  var f=new Form();
  V d=(to-from).normalized;if(d.sqrMagnitude<.01f)d=guardianDirection;
  V s=V.Cross(V.up,d)*width;
  Color fill=Hex(0x944137),edge=Hex(0xffbc64);
  if((to-from).sqrMagnitude>.001f){
   f.Quad(from-s,to-s,to+s,from+s,fill);
   f.Quad(from-s,to-s,to-s*.91f,from-s*.91f,edge);
   f.Quad(from+s*.91f,to+s*.91f,to+s,from+s,edge);
  }
  for(int i=0;i<2;i++){
   V c=i==0?from:to;
   V outward=i==0?-d:d;
   for(int j=0;j<18;j++){
    // Align the two semicircles to the locked direction, without a gap
    // between the circle and rectangle even for a diagonal charge.
    V a=Quaternion.Euler(0,-90+j*10,0)*outward*width,b=Quaternion.Euler(0,-90+(j+1)*10,0)*outward*width;
    f.Quad(c,c+a*.91f,c+b*.91f,c,fill);
    f.Quad(c+a*.91f,c+a,c+b,c+b*.91f,edge);
   }
  }
  if(naturalMine)for(int i=0;i<f.pts.Count;i++){
   V v=f.pts[i];v.y=MineGroundWorld(QuarryCenter+v)-QuarryCenter.y+.07f;f.pts[i]=v;
  }
  guardianWarn=f.Finish("守卫判定 · 冲锋轨迹",quarryRoot,toon);guardianWarn.localPosition=V.up*(naturalMine?0:.056f);
  guardianWarn.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  GuardianNativeTelegraph(guardianWarn);
 }
 void GuardianClaw(Transform root,int side,out Transform arm,out Transform plate){
  var f=new Form();
  f.Block(new V(0,-.21f,0),new V(.42f,.54f,.44f),Hex(0x51616d),Quaternion.Euler(side*8,0,side*6));
  f.Block(new V(0,-.52f,-.12f),new V(.51f,.30f,.54f),Hex(0x3b4858));
  f.Block(new V(0,-.51f,-.407f),new V(.30f,.12f,.05f),Hex(0xc58853));
  arm=f.Finish("守卫 · 活动石臂",root,toon);arm.localPosition=new V(side*.49f,.93f,0);
  var p=new Form();
  p.Block(new V(0,0,0),new V(.43f,.42f,.54f),Hex(0xab8657),Quaternion.Euler(0,0,side*13));
  p.Block(new V(0,.11f,-.29f),new V(.26f,.14f,.055f),Hex(0xffcc73));
  plate=p.Finish("护甲 · 肩甲",arm,toon);
 }
 Mob BuildGuardian(){
  var root=Node("矿晶巨兽",quarryRoot,new V(0,0,1.7f));
  if(naturalMine)root.position=NaturalEncounterPoint(root.position);
  var rig=LoadMineBoss(root,true);
  if(rig!=null){
   guardianLeft=guardianRight=guardianPlateLeft=guardianPlateRight=guardianCore=null;
   return new Mob{obj=root,surface=rig.surface,bossRig=rig,center=root.position,kind=2,hp=22,maxHp=22,cool=0};
  }
  Destroy(root.gameObject);
  var f=new Form();
  Color rock=Hex(0x506071),rim=Hex(0x8897a2),deep=Hex(0x2a3744);
  f.RoundProp(new V(0,.68f,0),new V(.50f,.49f,.37f),rock,8,.24f,Quaternion.Euler(0,0,4));
  f.Block(new V(0,.53f,-.31f),new V(.63f,.34f,.16f),deep);
  f.Block(new V(0,1.17f,-.01f),new V(.48f,.36f,.44f),deep);
  f.Block(new V(0,1.29f,-.25f),new V(.33f,.085f,.07f),Hex(0xffcc75));
  f.Block(new V(0,.94f,-.33f),new V(.56f,.15f,.10f),rim);
  for(int side=-1;side<=1;side+=2){
   f.Block(new V(side*.22f,.24f,0),new V(.34f,.48f,.43f),deep);
   f.Block(new V(side*.22f,.075f,-.1f),new V(.40f,.16f,.55f),rock);
   f.Block(new V(side*.39f,.57f,-.30f),new V(.13f,.39f,.12f),Hex(0xb78c5c));
  }
  var t=f.Finish("深井守卫",quarryRoot,toon);
  t.localPosition=new V(0,0,1.7f);if(naturalMine)t.position=NaturalEncounterPoint(t.position);t.localScale=V.one*1.42f;
  GuardianClaw(t,-1,out guardianLeft,out guardianPlateLeft);
  GuardianClaw(t,1,out guardianRight,out guardianPlateRight);
  var c=new Form();
  c.Block(V.zero,new V(.26f,.26f,.12f),Hex(0x81ede8),Quaternion.Euler(0,0,45));
  c.Block(new V(0,0,-.078f),new V(.11f,.11f,.025f),Hex(0xeaffd7),Quaternion.Euler(0,0,45));
  guardianCore=c.Finish("守卫 · 晶核",t,toon);guardianCore.localPosition=new V(0,.71f,-.35f);
  return new Mob{obj=t,surface=t.GetComponent<Renderer>(),center=t.position,kind=2,hp=22,maxHp=22,baseScale=t.localScale,cool=0};
 }
 void SetupQuarryDuel(){
  guardianMove=Rules.Move.Wait;guardianTimer=guardianDuration=.85f;guardianPattern=guardianCracks=0;
  guardianHit=guardianEnraged=false;guardianPillar=-1;guardianImpact=0;guardianCombo=guardianClaw=guardianLastClaw=0;guardianDirection=V.back;
  guardianWarn=null;step=1;guardianStage=1;
  rushCooldown=jumpCooldown=chainCooldown=waveCooldown=retreat=sideways=0;
  previousPlayer=Flat(TrialPosition);waveRadius=0;guardianWalk=V.zero;
  quarryEnemies=new[]{BuildGuardian()};
  for(int i=0;i<2;i++){
   nodes[i]=LoadNaturalMineProp("support",quarryRoot);
   if(nodes[i]==null){
   var f=new Form();
   f.Block(new V(0,.12f,0),new V(1.05f,.24f,1.05f),Hex(0x5e4d41));
   f.PropPipe(V.up*.25f,V.up*2.45f,.39f,.30f,Hex(0xd19a57),8);
   f.Block(V.up*1.23f,new V(.87f,.19f,.87f),Hex(0xffdf8a));
   f.Block(V.up*2.46f,new V(.96f,.20f,.96f),Hex(0x8f6949));
   nodes[i]=f.Finish("可撞毁的矿井支柱",quarryRoot,toon);
   }
   nodes[i].localPosition=new V((i==0?-1:1)*(naturalMine?2.7f:3),0,-1.25f);if(naturalMine)nodes[i].position=NaturalEncounterPoint(nodes[i].position);
  }
  UpdateMineSupportLighting();
  Talk("矿晶巨兽 · 留意爪尖与伏身方向");
 }
 void GuardianPhase(Rules.Move move,float duration){guardianMove=move;guardianTimer=guardianDuration=duration;}
 partial void GuardianNativePose(Mob boss,Rules.Move before,float dt,ref bool posed);
 void GuardianPose(Mob boss,Rules.Move before,float dt){
  float u=1-Clamp01(guardianTimer/Max(.01f,guardianDuration));
  if(guardianMove==Rules.Move.Wait){
   V facing=Flat(TrialPosition-(boss.center-QuarryCenter));
   if(facing.sqrMagnitude>.0001f)
    boss.obj.rotation=Quaternion.RotateTowards(boss.obj.rotation,Quaternion.LookRotation(-facing),dt*(boss.bossRig!=null&&boss.bossRig.quartz?110f:580f));
  }else if(before==Rules.Move.Wait){
   // Complete the last few degrees once. IK, warning and travel share this yaw.
   boss.obj.rotation=Quaternion.LookRotation(-guardianDirection);
  }
  if(boss.bossRig!=null){bool posed=false;GuardianNativePose(boss,before,dt,ref posed);if(!posed)boss.bossRig.BeastPose(guardianMove,u,guardianImpact,guardianLastStrike,guardianClaw,guardianLastClaw,time,boss.exposed);return;}
  float bend=guardianMove==Rules.Move.ChargeWarning?Lerp(0,-58,u):guardianMove==Rules.Move.SlamWarning?Lerp(0,-125,u):guardianMove==Rules.Move.SweepWarning?Lerp(0,-78,u):guardianMove==Rules.Move.Charge?-65:guardianMove==Rules.Move.Recovery?20:0;
  guardianLeft.localRotation=Quaternion.Euler(bend,0,guardianMove==Rules.Move.SweepWarning?-45:10);
  guardianRight.localRotation=Quaternion.Euler(bend,0,guardianMove==Rules.Move.SweepWarning?48:-10);
  guardianCore.localScale=V.one*(boss.exposed?1.32f+.11f*Sin(time*12):.82f);
 }
 void ExposeGuardian(Mob boss,bool pillar){
  if(step==0){
   step=1;if(boss.bossRig!=null)boss.bossRig.CrackArmor();if(guardianPlateLeft!=null)guardianPlateLeft.gameObject.SetActive(false);if(guardianPlateRight!=null)guardianPlateRight.gameObject.SetActive(false);
   Talk(pillar?"支柱崩裂 · 晶核暴露，抓紧连击":"护甲碎裂 · 攻击晶核");
  }else Talk("失衡 · 晶核暴露");
  ImpactSound(3);boss.exposed=true;counterTarget=boss;counterTime=.8f;
  GuardianPhase(Rules.Move.Recovery,Rules.ExposedTime(pillar));
 }
 // fallback: if a charge misses the supports, three deliberate combo
 // finishers against the stunned armor are an alternate route.
 bool GuardianArmoredHit(Mob boss,int impact,V? contact=null){
  if(step>0)return false;
  boss.lastDamage=0;boss.lastImpact=impact;EmitImpact(boss,impact,true,contact);
  if(guardianMove==Rules.Move.Recovery&&impact==3){
   guardianCracks++;boss.bossRig?.Fracture(.22f*guardianCracks);
   ImpactSound(3);
   boss.flash=.40f;boss.lastDamage=0;Tint(boss,.8f);kick=.04f;freeze=.04f;
   if(guardianCracks>=3)ExposeGuardian(boss,false);
   else Talk("护甲裂纹 "+guardianCracks+"/3 · 用风刃或连击第三段");
  }else{BladeSound(0,false,true);Talk("护甲挡住攻击 · 引冲锋撞柱");}
  return true;
 }
 void GuardianStrike(Mob boss,bool hit,int damage){
  if(guardianHit)return;
  if(!hit){if(guardianMove!=Rules.Move.Charge&&guardianMove!=Rules.Move.Shock)BladeSound(0,false,false);return;}
  guardianHit=true;
  if(DodgeWindow){
   counterTarget=boss;counterTime=.8f;boss.exposed=step>0;
   Talk(step>0?"精准闪避 · 攻击追击":"精准闪避 · 等待重击护甲");
  }else if(immune<=0&&!Flying){ImpactSound(2);Injure(true,damage);}
 }
 partial void SampleGuardianContact(Mob b,Rules.Move move);
 int guardianStage;
 float rushCooldown,jumpCooldown,chainCooldown,waveCooldown,retreat,sideways,waveRadius;
 V previousPlayer,impactSite;
 void GuardianHealth(Mob b){
  int stage=Rules.Stage(b.hp,b.maxHp);
  if(stage==guardianStage||b.hp<=0)return;
  guardianStage=stage;guardianEnraged=stage==3;
  if(stage==2){
   step=0;b.exposed=false;rushCooldown=0;
   if(guardianMove==Rules.Move.Recovery)guardianTimer=Min(guardianTimer,1.4f);
   b.bossRig?.Fracture(.22f*guardianCracks);
   Talk("晶甲凝结 · 借矿柱撞碎，或在硬直时重击");
  }else{
   step=1;b.bossRig?.CrackArmor();ImpactSound(3);
   Talk("晶甲崩裂 · 双拍后反击，避开晶浪");
  }
 }
 float GuardianLane(Mob b,V origin,V direction,float limit,out int pillar){
  pillar=-1;
  float d=Rules.RayLimit(origin.x,origin.z,direction.x,direction.z,limit);
  if(naturalMine){
   float radius=b.bossRig!=null&&b.bossRig.quartz?b.bossRig.footprintRadius:.48f;
   d=Rules.SafeTravel(d,t=>{
    V p=QuarryCenter-MineOrigin+origin+direction*t;
    return p.z>=MineThirdEntry+radius&&naturalNav.Surface(p.x,p.z,radius);
   });
  }
  for(int i=0;i<2;i++){
   if(nodes[i]==null||!nodes[i].gameObject.activeSelf)continue;
   V p=Flat(nodes[i].localPosition);
   if(V.Dot(p-origin,direction)<=0)continue;
   float entry=Rules.CircleEntry(origin.x,origin.z,direction.x,direction.z,p.x,p.z,d,Rules.PillarRadius);
   if(entry>=0){d=entry;pillar=i;}
  }
  return d;
 }
 void BeastPosition(Mob b,V local){
  b.center=QuarryCenter+local;if(naturalMine)b.center.y=MineGroundWorld(b.center);
  b.obj.position=b.center;
 }
 // ResolveQuartzContact pushes at the front of the torso. Anchor the
 // swept disk there so a standing player cannot be pushed clear first.
 V ChargeLead(Mob boss)=>boss.bossRig!=null&&boss.bossRig.quartz
  ?guardianDirection*(Rules.QuartzBodyZ-Rules.ChargeRadius):V.zero;
 void WarnClaw(){
  guardianEnd=guardianFrom+guardianDirection*Rules.SweepLength;
  QuarryLine(guardianFrom,guardianEnd,Rules.SweepRadius);
  GuardianPhase(Rules.Move.SweepWarning,Rules.SweepWarning(guardianEnraged));
  Talk(guardianClaw==0?"左爪横扫 · 侧闪":"右爪横扫 · 侧闪");
 }
 void GuardianBegin(Mob boss){
  guardianFrom=Flat(boss.center-QuarryCenter);
  V v=Flat(TrialPosition-guardianFrom);float range=v.magnitude;
  guardianDirection=range>.01f?v.normalized:-boss.obj.forward;
  if(V.Dot(-boss.obj.forward,guardianDirection)<.985f)return;
  guardianHit=false;guardianCombo=0;boss.exposed=false;
  float lane=GuardianLane(boss,guardianFrom,guardianDirection,8,out guardianPillar);
  bool lure=step==0&&guardianPillar>=0;
  bool far=range>3.35f;
  if(rushCooldown<=0&&(lure||lane>1.1f&&(range>4.6f||retreat>.65f||step==0&&range>2.2f))){
   // Keep the physical stop even if the shell hardens during the tell.
   guardianEnd=guardianFrom+guardianDirection*lane;
   V lead=ChargeLead(boss);
   QuarryLine(guardianFrom+lead,guardianEnd+lead,Rules.ChargeRadius);
   GuardianPhase(Rules.Move.ChargeWarning,Rules.ChargeWarning(guardianEnraged));
   rushCooldown=5.6f;Talk("冲撞锁定 · 横向闪避");return;
  }
  guardianPillar=-1;
  V reach=guardianDirection*BeastLandingReach(boss);
  if(guardianEnraged&&waveCooldown<=0&&range<4.3f&&(sideways>.5f||chainCooldown>0||far)&&OpenStrike(guardianFrom,guardianFrom+reach)){
   impactSite=guardianFrom+reach;
   guardianWarn=QuarryDisk("晶浪范围",impactSite,Rules.ShockRange,Hex(0xffbf65),Hex(0x944137));
   GuardianNativeTelegraph(guardianWarn);GuardianPhase(Rules.Move.SlamWarning,1.12f);
   waveCooldown=7;Talk("双爪震地 · 跳过晶浪");return;
  }
  if(range>2.55f&&jumpCooldown<=0&&lane>.68f){
   guardianEnd=guardianFrom+guardianDirection*Min(lane,Min(2.7f,range-1.35f));
   impactSite=guardianEnd+reach;
   guardianWarn=QuarryDisk("扑击落点",impactSite,Rules.LandingRadius,Hex(0xffbf65),Hex(0x944137));
   GuardianNativeTelegraph(guardianWarn);GuardianPhase(Rules.Move.Pounce,guardianEnraged?.90f:1.10f);
   jumpCooldown=4.5f;Talk("扑击 · 离开落点");return;
  }
  if(range>2.85f||lane<.25f&&range>1.65f){
   // Walk an open tangent when the direct corridor ends at a post.
   V walk=guardianDirection;
   if(lane<.45f){
    float best=0;
    for(int i=1;i<=4;i++)for(int sign=-1;sign<=1;sign+=2){
     V dir=Quaternion.AngleAxis(35*i*sign,V.up)*guardianDirection;
     float free=GuardianLane(boss,guardianFrom,dir,1.4f,out _);
     float score=free*(1+.4f*V.Dot(dir,guardianDirection));
     if(score>best){best=score;walk=dir;}
    }
    if(best<.18f)return;
   }
   guardianWalk=walk;guardianTimer=.24f;return;
  }
  guardianClaw=guardianPattern++%2;
  if(guardianEnraged&&chainCooldown<=0){guardianCombo=1;chainCooldown=5.2f;}
  WarnClaw();
 }
 V guardianWalk;
 bool OpenStrike(V a,V p){
  V d=p-a;float distance=d.magnitude;
  if(distance<.01f)return true;
  V dir=d.normalized;
  for(int i=0;i<2;i++)if(nodes[i]!=null&&nodes[i].gameObject.activeSelf){
   V q=nodes[i].localPosition;
   if(Rules.CircleEntry(a.x,a.z,dir.x,dir.z,q.x,q.z,distance,.46f)>=0)return false;
  }
  if(!naturalMine)return true;
  for(float t=.18f;t<distance;t+=.18f){
   V q=QuarryCenter-MineOrigin+a+dir*t;if(!naturalNav.Surface(q.x,q.z,.08f))return false;
  }
  return true;
 }
 void GuardianTick(Mob boss,float dt){
  if(boss.hp<=0){ClearMarker(ref guardianWarn);finished=boss.death<=0;return;}
  GuardianHealth(boss);
  var before=guardianMove;
  guardianTimer-=dt;guardianImpact=Max(0,guardianImpact-dt);
  rushCooldown-=dt;jumpCooldown-=dt;waveCooldown-=dt;chainCooldown-=dt;
  V p=Flat(TrialPosition),origin=Flat(boss.center-QuarryCenter);
  V last=previousPlayer,dir=(last-origin).normalized,delta=p-last;
  float blend=Min(1,dt*2.4f);
  retreat=Lerp(retreat,V.Dot(dir,delta)/Max(.001f,dt),blend);
  sideways=Lerp(sideways,Abs(V.Cross(dir,delta).y)/Max(.001f,dt),blend);
  previousPlayer=p;
  switch(guardianMove){
   case Rules.Move.Wait:
    if(guardianTimer<=0){guardianWalk=V.zero;GuardianBegin(boss);}
    else if(guardianWalk.sqrMagnitude>.1f){
     float stride=GuardianLane(boss,origin,guardianWalk,Min(.12f,dt*1.65f),out _);
     BeastPosition(boss,origin+guardianWalk*stride);
    }
    break;
   case Rules.Move.ChargeWarning:
    if(guardianTimer<=0)GuardianPhase(Rules.Move.Charge,1.1f);
    break;
   case Rules.Move.Charge:
    V next=V.MoveTowards(origin,guardianEnd,Rules.ChargeSpeed(guardianEnraged)*dt);
    V lead=ChargeLead(boss);
    V a=last-origin-lead,b=p-next-lead;
    float t=Rules.SegmentFraction(0,0,a.x,a.z,b.x,b.z);
    GuardianStrike(boss,V.Lerp(a,b,t).sqrMagnitude<=Rules.ChargeRadius*Rules.ChargeRadius&&
     OpenStrike(V.Lerp(origin,next,t),V.Lerp(last,p,t)),guardianEnraged?22:18);
    BeastPosition(boss,next);
    if((next-guardianEnd).sqrMagnitude<.0001f){
     ClearMarker(ref guardianWarn);
     if(step==0&&guardianPillar>=0&&nodes[guardianPillar]!=null&&nodes[guardianPillar].gameObject.activeSelf&&
        Flat(nodes[guardianPillar].localPosition-next).magnitude<=Rules.PillarRadius+.001f){
      nodes[guardianPillar].gameObject.SetActive(false);UpdateMineSupportLighting();ExposeGuardian(boss,true);
     }else GuardianPhase(Rules.Move.Recovery,step==0?2.35f:Rules.RecoveryTime(guardianEnraged));
    }
    break;
   case Rules.Move.Pounce:
    float jump=Clamp01(1-guardianTimer/.42f);
    BeastPosition(boss,V.Lerp(guardianFrom,guardianEnd,jump));
    goto case Rules.Move.SweepWarning;
   case Rules.Move.SweepWarning:
   case Rules.Move.SlamWarning:
    if(guardianTimer<=0){
     guardianLastStrike=before;guardianImpact=.16f;guardianLastClaw=guardianClaw;
     // Evaluate the same IK contact key even when a slow frame skips it.
     SampleGuardianContact(boss,before);
     bool sweep=before==Rules.Move.SweepWarning;
     V tip=sweep?guardianEnd:impactSite;
     if(boss.bossRig!=null){
      V l=Flat(BeastTip(boss,"L")-QuarryCenter),r=Flat(BeastTip(boss,"R")-QuarryCenter);
      tip=sweep?(guardianClaw==0?l:r):(l+r)*.5f;
     }
     ClearMarker(ref guardianWarn);
     if(before==Rules.Move.SlamWarning){
      impactSite=tip;waveRadius=0;ImpactSound(3);GuardianPhase(Rules.Move.Shock,Rules.ShockTime);
     }else{
      bool inside=sweep?Rules.Capsule(p.x,p.z,guardianFrom.x,guardianFrom.z,guardianEnd.x,guardianEnd.z,Rules.SweepRadius)
       :Rules.Disk(p.x,p.z,impactSite.x,impactSite.z,Rules.LandingRadius);
      GuardianStrike(boss,inside&&Flat(p-tip).magnitude<=(sweep?1.18f:Rules.LandingRadius)&&OpenStrike(Flat(boss.center-QuarryCenter),p),guardianEnraged?17:15);
      if(guardianCombo==1&&!boss.exposed&&V.Dot((p-origin).normalized,guardianDirection)>.65f){
       guardianCombo=2;guardianClaw=1-guardianClaw;guardianHit=false;WarnClaw();
      }else{guardianCombo=0;GuardianPhase(Rules.Move.Recovery,step==0?1.95f:Rules.RecoveryTime(guardianEnraged));}
     }
    }
    break;
   case Rules.Move.Shock:
    float radius=Rules.ShockRange*Clamp01(1-guardianTimer/Rules.ShockTime);
    float entry=Rules.WaveEntry(last.x-impactSite.x,last.z-impactSite.z,p.x-impactSite.x,p.z-impactSite.z,waveRadius,radius);
    GuardianStrike(boss,entry>=0&&OpenStrike(impactSite,V.Lerp(last,p,entry)),20);
    waveRadius=radius;
    if(guardianTimer<=0)GuardianPhase(Rules.Move.Recovery,1.55f);
    break;
   case Rules.Move.Recovery:
    if(guardianTimer<=0){
     // Only entering phase two creates armor. The damage bonus expires
     // independently, even if the player missed the whole stagger.
     boss.exposed=false;
     GuardianPhase(Rules.Move.Wait,guardianEnraged?.38f:.50f);
    }
    break;
  }
  GuardianPose(boss,before,dt);
 }
 void SetupQuarryRock(){
  rockWait=2.15f;rockTime=rockFade=0;rockWarn=rockFall=rockDrop=null;
 }
 void QuarryRockTick(float dt){
  if(page!=0)return;
  if(QuarryClear||hp<=0){ClearMarker(ref rockWarn);ClearMarker(ref rockDrop);ClearMarker(ref rockFall);rockTime=rockFade=0;return;}
  if(rockFade>0){rockFade-=dt;if(rockFade<=0)ClearMarker(ref rockFall);}
  if(rockTime>0){
   rockTime-=dt;
   if(rockTime<=.38f&&rockTime>0){
    if(rockDrop==null){
     var boulder=new Form();
     boulder.RoundProp(V.zero,new V(.55f,.57f,.57f),Hex(0x857268),8,.23f);
     rockDrop=boulder.Finish("坠落矿石",quarryRoot,toon);
    }
    float u=Clamp01(1-rockTime/.38f);
    rockDrop.localPosition=rockTarget+V.up*(Lerp(3.7f,.35f,u*u)+(naturalMine?MineGroundWorld(QuarryCenter+rockTarget)-QuarryCenter.y:0));
    rockDrop.localRotation=Quaternion.Euler(u*90,u*160,u*40);
   }
   if(rockTime<=0){
    ClearMarker(ref rockWarn);ClearMarker(ref rockDrop);
    V p=Flat(TrialPosition);
    if(Rules.Disk(p.x,p.z,rockTarget.x,rockTarget.z,Rules.RockRadius)){
     if(DodgeWindow)Talk("精准闪避 · 落石无伤");
     else if(immune<=0&&!Flying)Injure(true,12);
    }
    var f=new Form();
    for(int j=0;j<6;j++){
     float a=j*PI/3;
     f.RoundProp(new V(Cos(a)*.72f,.18f,Sin(a)*.72f),new V(.26f,.23f,.30f),Hex(0x917966),6,.2f,Quaternion.Euler(0,j*43,0));
    }
    rockFall=f.Finish("破碎落石",quarryRoot,earth);rockFall.localPosition=rockTarget+V.up*(naturalMine?MineGroundWorld(QuarryCenter+rockTarget)-QuarryCenter.y:0);rockFade=.9f;rockWait=Rules.RockCycle-Rules.RockWarning;
   }
   return;
  }
  V here=Flat(TrialPosition);
  if(Abs(here.x)>5.2f||here.z< -6.1f||here.z>5.5f)return;
  if((rockWait-=dt)>0)return;
  rockTarget=here;rockTime=Rules.RockWarning;
  ClearMarker(ref rockWarn);
  rockWarn=QuarryDisk("落石范围",rockTarget,Rules.RockRadius,Hex(0xffc56c),Hex(0x9c5340));
  Talk("头顶落石 · 离开标记，不要贪刀");
 }

}
