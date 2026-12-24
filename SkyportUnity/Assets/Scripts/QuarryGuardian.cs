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
  var t=f.Finish(name,quarryRoot,toon);t.localPosition=p+V.up*(naturalMine?MineGroundWorld(QuarryCenter+p)-QuarryCenter.y+.115f:.055f);t.localScale=new V(radius,1,radius);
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
  guardianWarn=null;step=0;
  quarryEnemies=new[]{BuildGuardian()};
  for(int i=0;i<2;i++){
   var f=new Form();
   f.Block(new V(0,.12f,0),new V(1.05f,.24f,1.05f),Hex(0x5e4d41));
   f.PropPipe(V.up*.25f,V.up*2.45f,.39f,.30f,Hex(0xd19a57),8);
   f.Block(V.up*1.23f,new V(.87f,.19f,.87f),Hex(0xffdf8a));
   f.Block(V.up*2.46f,new V(.96f,.20f,.96f),Hex(0x8f6949));
   nodes[i]=f.Finish("可撞毁的矿井支柱",quarryRoot,toon);nodes[i].localPosition=new V((i==0?-1:1)*(naturalMine?2.7f:3),0,-1.25f);if(naturalMine)nodes[i].position=NaturalEncounterPoint(nodes[i].position);
  }
  Talk("矿晶巨兽 · 引冲锋撞柱，击破晶甲");
 }
 void GuardianPhase(Rules.Move move,float duration){guardianMove=move;guardianTimer=guardianDuration=duration;}
 void GuardianPose(Mob boss){
  float u=1-Clamp01(guardianTimer/Max(.01f,guardianDuration));
  V facing=guardianMove==Rules.Move.Wait||guardianMove==Rules.Move.Recovery?Flat(TrialPosition-(boss.center-QuarryCenter)):guardianDirection;
  if(facing.sqrMagnitude>.01f)boss.obj.rotation=Quaternion.RotateTowards(boss.obj.rotation,Quaternion.LookRotation(-facing),Time.deltaTime*430);
  if(boss.bossRig!=null){boss.bossRig.BeastPose(guardianMove,u,guardianImpact,guardianLastStrike,guardianClaw,guardianLastClaw,time,boss.exposed);return;}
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
  boss.exposed=true;counterTarget=boss;counterTime=.8f;
  GuardianPhase(Rules.Move.Recovery,Rules.ExposedTime(pillar));
 }
 // fallback: if a charge misses the supports, three deliberate combo
 // finishers against the stunned armor are an alternate route.
 bool GuardianArmoredHit(Mob boss,int impact){
  if(step>0)return false;
  boss.lastImpact=impact;EmitImpact(boss,impact,true);
  if(guardianMove==Rules.Move.Recovery&&impact==3){
   guardianCracks++;
#if UNITY_WEBGL && !UNITY_EDITOR
   MioHit(3);
#endif
   boss.flash=.40f;boss.lastDamage=0;Tint(boss,.8f);kick=.04f;freeze=.04f;
   if(guardianCracks>=3)ExposeGuardian(boss,false);
   else Talk("护甲裂纹 "+guardianCracks+"/3 · 再用连击第三段");
  }else Talk("护甲挡住攻击 · 引冲锋撞柱");
  return true;
 }
 void GuardianStrike(Mob boss,bool hit,int damage){
  if(!hit||guardianHit)return;
  guardianHit=true;
  if(DodgeWindow){
   counterTarget=boss;counterTime=.8f;boss.exposed=step>0;
   Talk(step>0?"精准闪避 · 攻击追击":"精准闪避 · 等待重击护甲");
  }else if(immune<=0&&!Flying){Injure(true,damage);}
 }
 void GuardianBegin(Mob boss){
  guardianFrom=Flat(boss.center-QuarryCenter);
  V v=Flat(TrialPosition-guardianFrom);
  guardianDirection=v.sqrMagnitude>.01f?v.normalized:V.back;
  guardianHit=false;guardianPillar=-1;guardianCombo=0;guardianClaw=0;boss.exposed=false;
  bool charge=step==0||guardianPattern%3==2||v.magnitude>3.5f;
  if(step>0)guardianPattern++;
  if(charge){
   float distance=Rules.RayLimit(guardianFrom.x,guardianFrom.z,guardianDirection.x,guardianDirection.z);
   if(naturalMine)for(float t=.14f;t<=distance;t+=.14f){
    V p=QuarryCenter-MineOrigin+guardianFrom+guardianDirection*t;
    if(!naturalNav.Surface(p.x,p.z,.48f)){distance=Max(0,t-.14f);break;}
   }
   for(int i=0;i<2;i++){
    if(nodes[i]==null||!nodes[i].gameObject.activeSelf)continue;
    V p=Flat(nodes[i].localPosition);
    float entry=Rules.CircleEntry(guardianFrom.x,guardianFrom.z,guardianDirection.x,guardianDirection.z,p.x,p.z,distance,Rules.PillarRadius);
    if(entry>=0){distance=entry;guardianPillar=i;}
   }
   guardianEnd=guardianFrom+guardianDirection*distance;
   QuarryLine(guardianFrom,guardianEnd,Rules.ChargeRadius);
   GuardianPhase(Rules.Move.ChargeWarning,Rules.ChargeWarning(guardianEnraged));
   Talk(step==0?"冲锋锁定 · 诱导撞柱，侧向闪避":"冲锋锁定 · 离开矿轨红区");
  }else if(guardianPattern%3==1){
   guardianEnd=guardianFrom+guardianDirection*Rules.SweepLength;
   QuarryLine(guardianFrom,guardianEnd,Rules.SweepRadius);
   guardianCombo=1;GuardianPhase(Rules.Move.SweepWarning,Rules.SweepWarning(guardianEnraged));
   Talk("左爪横扫 · 小心连招");
  }else{
   guardianWarn=QuarryDisk("震地判定",guardianFrom,Rules.SlamRadius,Hex(0xffbf65),Hex(0x944137));
   GuardianPhase(Rules.Move.SlamWarning,Rules.SlamWarning(guardianEnraged));
   Talk("震地 · 远离红圈或精准闪避");
  }
 }
 void GuardianTick(Mob boss,float dt){
  if(boss.hp<=0){ClearMarker(ref guardianWarn);finished=boss.death<=0;return;}
  if(!guardianEnraged&&boss.hp*5<=boss.maxHp*2){guardianEnraged=true;Talk("晶核过载 · 攻击加速，留意预警");}
  guardianTimer-=dt;guardianImpact=Max(0,guardianImpact-dt);
  V p=Flat(TrialPosition);
  switch(guardianMove){
   case Rules.Move.Wait:
    if(guardianTimer<=0)GuardianBegin(boss);
    break;
   case Rules.Move.ChargeWarning:
    if(guardianTimer<=0){GuardianPhase(Rules.Move.Charge,1.1f);}
    break;
   case Rules.Move.Charge:
    V from=Flat(boss.center-QuarryCenter);
    V next=V.MoveTowards(from,guardianEnd,Rules.ChargeSpeed(guardianEnraged)*dt);
    GuardianStrike(boss,Rules.Capsule(p.x,p.z,from.x,from.z,next.x,next.z,Rules.ChargeRadius),guardianEnraged?22:18);
    boss.center=QuarryCenter+next;if(naturalMine)boss.center.y=MineGroundWorld(boss.center);boss.obj.position=boss.center;
    if((next-guardianEnd).sqrMagnitude<.0001f){
     ClearMarker(ref guardianWarn);
     if(guardianPillar>=0&&nodes[guardianPillar].gameObject.activeSelf){
      nodes[guardianPillar].gameObject.SetActive(false);
      kick=.115f;freeze=.06f;ExposeGuardian(boss,true);
     }else{
      boss.exposed=step>0&&boss.exposed;
      if(boss.exposed)GuardianPhase(Rules.Move.Recovery,Rules.ExposedTime(false));
      else {GuardianPhase(Rules.Move.Recovery,step==0?2.65f:Rules.RecoveryTime(guardianEnraged));if(step==0)Talk("冲锋落空 · 三段重击可裂甲");}
     }
    }
    break;
   case Rules.Move.SweepWarning:
   case Rules.Move.SlamWarning:
    if(guardianTimer<=0){
     bool slam=guardianMove==Rules.Move.SlamWarning;
     GuardianStrike(boss,slam?Rules.Disk(p.x,p.z,guardianFrom.x,guardianFrom.z,Rules.SlamRadius):Rules.Capsule(p.x,p.z,guardianFrom.x,guardianFrom.z,guardianEnd.x,guardianEnd.z,Rules.SweepRadius),guardianEnraged?19:15);
     ClearMarker(ref guardianWarn);kick=Max(kick,.05f);
     guardianLastStrike=guardianMove;guardianImpact=.16f;guardianLastClaw=guardianClaw;
     if(!boss.exposed&&guardianCombo>0&&guardianCombo<3){
      guardianCombo++;guardianClaw=guardianCombo-1;guardianHit=false;
      guardianFrom=Flat(boss.center-QuarryCenter);
      V nextDir=Flat(TrialPosition-guardianFrom);if(nextDir.sqrMagnitude>.01f)guardianDirection=nextDir.normalized;
      if(guardianCombo==2){
       guardianEnd=guardianFrom+guardianDirection*Rules.SweepLength;
       QuarryLine(guardianFrom,guardianEnd,Rules.SweepRadius);
       GuardianPhase(Rules.Move.SweepWarning,guardianEnraged?.50f:.70f);Talk("右爪追击 · 再次闪避");
      }else{
       guardianWarn=QuarryDisk("连招终结 · 震地",guardianFrom,Rules.SlamRadius,Hex(0xffbf65),Hex(0x944137));
       GuardianPhase(Rules.Move.SlamWarning,guardianEnraged?.72f:1.02f);Talk("双爪震地 · 离开红圈");
      }
     }else {guardianCombo=0;GuardianPhase(Rules.Move.Recovery,boss.exposed?Rules.ExposedTime(false):Rules.RecoveryTime(guardianEnraged));}
    }
    break;
   case Rules.Move.Recovery:
    if(guardianTimer<=0){boss.exposed=false;GuardianPhase(Rules.Move.Wait,guardianEnraged?.24f:.45f);}
    break;
  }
  GuardianPose(boss);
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
 void GuardianHUD(){
  var boss=quarryEnemies[0];
  float w=W;
  string phase=step==0?"护甲 · "+guardianCracks+"/3 裂纹":guardianEnraged?"晶核过载":boss.exposed?"晶核暴露 · 输出窗口":"护甲已破";
  Text("矿晶巨兽 · "+phase,w/2-230,94,19,cream,true,460);
  Box(new Rect(w/2-164,112,328,11),night,5);
  Box(new Rect(w/2-162,114,324f*boss.hp/boss.maxHp,7),boss.exposed?mint:hot,3);
  string hint=guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.Charge?"冲锋 · 横向离开红区":guardianMove==Rules.Move.SlamWarning?"震地 · 离开红圈":guardianMove==Rules.Move.SweepWarning?"横扫 · 侧滚":guardianMove==Rules.Move.Recovery?(step==0?"落空硬直 · 三段重击破甲":boss.exposed?"反击时机 · 第三击伤害更高":"硬直 · 抓紧输出"):"观察动作，不要贪刀";
  Text(hint,w/2-200,139,17,gold,true,400);
  if(guardianMove==Rules.Move.ChargeWarning||guardianMove==Rules.Move.SlamWarning||guardianMove==Rules.Move.SweepWarning||guardianMove==Rules.Move.Recovery){
   float t=Clamp01(guardianTimer/Max(.01f,guardianDuration));
   Box(new Rect(w/2-94,157,188,6),night,3);
   Box(new Rect(w/2-92,158,184*t,4),guardianMove==Rules.Move.Recovery?mint:hot,2);
  }
 }
}
