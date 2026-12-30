using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 static readonly string[] DeepNames={"","矿车分线","晶石供能厅","断层长桥","双生石像"};
 Transform cart,linkBeam,fieldWarn;
 readonly Transform[] powerLamps=new Transform[5],lampOff=new Transform[5];
 readonly Transform[] crates=new Transform[2];
 int junction,cartSide,powerMask,turns,ventHit;
 float cartZ,echoTime,twinTime;
 bool gotCache,balanced,linkBroken,diverted,chargingEcho;
 readonly Transform[] barricades=new Transform[3];
 V echoAt;
 bool DeepClear=>PackClear&&(depthHall==1?cartZ>=72:depthHall==2?powerMask==31:true);
 void BeginDepth(int hall,bool retry=false){
  ResetWeaponMotion();
  if(hall==5){depthHall=0;hp=Min(100,hp+32);LoadQuarryRoom(3);return;}
  if(!retry)hp=Min(100,hp+12);
  ResetTideSkill(false);ResetGaleSkill(false);ResetSkillSpectacleHits();ResetNativeDwarfVisual();ClearQuarryMarkers();
  DestroyMineObject(quarryRoot);depthHall=hall;counterTarget=null;counterTime=0;
  quarryRoot=Node(DeepNames[hall],mineRouteRoot,QuarryCenter-MineOrigin);
  quarryEnemies=System.Array.Empty<Mob>();
  fieldWarn=linkBeam=null;echoTime=0;rockTime=0;
  if(hall==1){
   cartZ=16;junction=0;cartSide=0;diverted=false;
   var f=new Form();
   f.Block(new V(0,.64f,0),new V(1.48f,.78f,1.9f),Hex(0x935833));
   for(int s=-1;s<=1;s+=2){
    f.Block(new V(0,.67f,s*.91f),new V(1.55f,.84f,.14f),Hex(0x374051));
    for(int j=-1;j<=1;j+=2){
     f.PropPipe(new V(.56f*s,.29f,.59f*j),new V(.8f*s,.29f,.59f*j),.28f,.28f,Hex(0x414c56),10);
     f.Block(new V(.73f*s,.66f,.69f*j),new V(.1f,.88f,.16f),Hex(0xe4ac51));
    }
    f.RoundProp(new V(.27f*s,1.02f,.24f*s),new V(.46f,.5f,.69f),Hex(0x5ca3bd),7);
   }
   cart=f.Finish("运矿车",quarryRoot,oldOak);
   cart.position=MineOrigin+BelowPoint(0,cartZ);
   DrawJunctions();
  }else if(hall==2){
   if(!retry){powerMask=bridgeDown?(31^3^14^24):(31^7^28);turns=0;}
   for(int i=0;i<5;i++){
    V p=MineOrigin+BelowPoint(DeepCourse.SwitchX[i],DeepCourse.SwitchZ[i]);
    var baseMesh=new Form();
    baseMesh.PropPipe(V.zero,V.up*.84f,.59f,.38f,Hex(0xa76b3a),8);
    baseMesh.PropPipe(V.up*.84f,V.up*.98f,.54f,.56f,Hex(0xf7c66c),8);
    baseMesh.Finish("水晶台",quarryRoot,rockFace).position=p;
    for(int on=0;on<2;on++){
     var f=new Form();var c=Hex(on==1?0x64ffca:0xd54d36);
     f.PropPipe(V.up,V.up*1.6f,.06f,.46f,c*.7f,6);
     f.PropPipe(V.up*1.6f,V.up*2.35f,.46f,.01f,c,6);
     var t=f.Finish("晶石 "+(i+1),quarryRoot,geode);t.position=p;
     if(on==1)powerLamps[i]=t;else lampOff[i]=t;
    }
   }
   PaintCircuit();
   quarryEnemies=new[]{CrystalSpitter(-3,-2),CrystalSpitter(3,2)};
   quarryEnemies[1].cool=2.3f;
  }else if(hall==3){
   ventHit=-1;
   if(!retry)gotCache=diverted;
   for(int i=0;i<2;i++){
    crates[i]=LoadNaturalMineProp("supply",quarryRoot);
    if(crates[i]==null){
     var f=new Form();f.Block(V.up*.42f,new V(.9f,.84f,.9f),Hex(0xb4813f));
     crates[i]=f.Finish("断层补给",quarryRoot,toon);
    }
    crates[i].position=MineOrigin+CachePoint(i);crates[i].gameObject.SetActive(!gotCache);
   }
  }else{
   linkBroken=balanced=false;twinTime=0;
   quarryEnemies=new[]{QuarryEnemy(2,-2.8f,0,true),QuarryEnemy(2,2.8f,0,true)};
   for(int i=0;i<2;i++){
    var m=quarryEnemies[i];m.obj.name=i==0?"岩盾":"雷锤";m.maxHp=18;m.hp=diverted?12:18;m.cool=.9f+i*1.2f;
   }
   var f=new Form();f.Block(V.zero,V.one,Hex(0x6cf8ed));linkBeam=f.Finish("双生连线",quarryRoot,toon);
  }
  Talk(DeepNames[hall]+" · "+DepthHint());
 }
 void DrawJunctions(){
  var f=new Form();
  for(int j=0;j<3;j++){
   int z=DeepCourse.Forks[j],open=DeepCourse.Lane(j,bridgeDown);
   for(int side=-1;side<=1;side+=2){
    for(int i=0;i<12;i++){
     V a=BelowPoint(side*TrackX(i),z+i,.11f),b=BelowPoint(side*TrackX(i+1),z+i+1,.11f);
     for(int s=-1;s<=1;s+=2)f.Beam(a+V.right*s*.63f,b+V.right*s*.63f,.12f,Hex(0x8897ab));
     f.Block(a-V.up*.06f,new V(1.8f,.08f,.18f),Hex(0x664737));
    }
    V p=BelowPoint(side*3,z+6);
    if(side!=open){
     var block=new Form();
     for(int k=-1;k<=1;k++)block.RoundProp(V.right*k*.51f,new V(.83f,1.5f+.31f*k,.82f),Hex(0x734546),7);
     barricades[j]=block.Finish("碎岩",quarryRoot,rockFace);
     barricades[j].position=MineOrigin+p;
    }
    f.Block(p+V.up*1.7f,new V(.6f,.42f,.6f),Hex(side==open?0x4effb7:0xff4821));
   }
  }
  f.Finish("矿道分线",quarryRoot,oldOak).position=MineOrigin;
 }
 static float TrackX(float d)=>3*Sin(Clamp01(d/12)*PI);
 int NearNode(){
  for(int i=0;i<5;i++)if(QuarryDuelRules.Disk(MinePosition.x,MinePosition.z,DeepCourse.SwitchX[i],DeepCourse.SwitchZ[i],2.15f))return i;
  return -1;
 }
 V CachePoint(int i){
  int z=i==0?174:198;
  return BelowPoint(DeepCourse.Axis(z)+(i==0?-3.8f:3.8f),z);
 }
 int NearCrate(){
  if(!gotCache)for(int i=0;i<2;i++)if(Flat(MinePosition-CachePoint(i)).magnitude<1.85f)return i;
  return -1;
 }
 bool DepthBlocked(float x,float z){
  if(depthHall==1&&cartZ>=72)return QuarryDuelRules.Disk(x,z,-2.55f,72,1.14f);
  if(depthHall==1){
   V p=cart.position-MineOrigin;
   if(Abs(x-p.x)<1.07f&&Abs(z-cartZ)<1.32f&&
      (Abs(x-p.x)<Abs(MinePosition.x-p.x)||Abs(z-cartZ)<Abs(MinePosition.z-cartZ)))return true;
   for(int i=0;i<3;i++)if(barricades[i].gameObject.activeSelf&&
    QuarryDuelRules.Disk(x,z,-DeepCourse.Lane(i,bridgeDown)*3,DeepCourse.Forks[i]+6,1.48f))return true;
  }
  if(depthHall==2)for(int i=0;i<5;i++)
   if(QuarryDuelRules.Disk(x,z,DeepCourse.SwitchX[i],DeepCourse.SwitchZ[i],.8f))return true;
  return false;
 }
 bool CartStopped=>junction<3&&cartSide==0&&cartZ>=DeepCourse.Forks[junction];
 bool AtCart=>Flat(hero.position-cart.position).magnitude<3;
 bool DepthAction=>depthHall==1?CartStopped&&AtCart:depthHall==2?powerMask!=31&&NearNode()>=0:depthHall==3?NearCrate()>=0:false;
 string DepthButton=>depthHall==1?"选轨":depthHall==2?"转动晶石 "+(NearNode()+1):NearCrate()==0?"取急救包 · 另一箱关闭":"取破甲楔 · 另一箱关闭";
 void DepthUse(int side){
  if(!DepthAction||hp<=0||page!=0)return;
  if(depthHall==1){
   if(side!=DeepCourse.Lane(junction,bridgeDown)){
    if(diverted){Talk("矿车无法再撞击 · 改走绿灯");return;}
    diverted=true;
    Talk("撞碎岩层 · 双生石像生命降低，断桥补给关闭");
   }
   cartSide=side;Cue(1);
  }else if(depthHall==2){
   powerMask=DeepCourse.Circuit(powerMask,NearNode());turns++;PaintCircuit();Cue(1);
  }else{
   if(NearCrate()==0)salve++;else if(PreparedCracks<2)bonusWedge=1;
   else {Talk("已有两枚楔 · 可去另一箱取急救包");return;}
   gotCache=true;
   foreach(var crate in crates)crate.gameObject.SetActive(false);
   Talk("已收下补给");
  }
 }
 void PaintCircuit(){
  for(int i=0;i<5;i++){
   bool on=(powerMask&(1<<i))!=0;
   powerLamps[i].gameObject.SetActive(on);lampOff[i].gameObject.SetActive(!on);
  }
 }
 string Bearing(V point){
  V d=Quaternion.Inverse(View)*Flat(point-MinePosition);
  return (Abs(d.x)>Abs(d.z)?d.x>0?"右":"左":d.z>0?"前":"后")+" "+CeilToInt(d.magnitude)+" 米";
 }
 string DepthHint(){
  if(DeepClear&&depthHall!=3)return "铁闸已开 · 沿矿道前进";
  if(depthHall==1)return CartStopped?(AtCart?(diverted?"绿灯通行 · 选左或右":"绿灯保留补给 · 红灯撞矿降低双生生命"):"回到矿车 · "+Bearing(cart.position-MineOrigin)):"护送矿车 · "+Bearing(cart.position-MineOrigin);
  if(depthHall==2){
   if(powerMask==31)return "供能已恢复 · 清理晶刺虫";
   if(turns>=4||Abs(MinePosition.z-112)>23){
    int plan=DeepCourse.Solution(powerMask);
    for(int i=0;i<5;i++)if((plan&(1<<i))!=0)return "转动 "+(i+1)+" 号 · "+Bearing(new V(DeepCourse.SwitchX[i],0,DeepCourse.SwitchZ[i]));
   }
   return "转动会改变本灯和左右两灯 · 全亮开闸";
  }
  if(depthHall==3)return gotCache?"跳过地火 · 前往双生石像":"跳过地火 · 左箱急救，右箱破甲";
  return balanced?"双生失衡 · 同时反击":linkBroken?"连线已断 · 闪开雷击": "同时压低两侧生命 · 打断连线";
 }
 void DepthTick(float dt){
  if(hp<=0||inspect)return;
  if(depthHall==0){BeginDepth(1);return;}
  if(depthHall==1&&cartZ<72&&!CartStopped&&Abs(MinePosition.z-cartZ)<7){
   float end=junction>=3?72:DeepCourse.Forks[junction]+(cartSide==0?0:12);
   cartZ=MoveTowards(cartZ,end,dt*4.4f);
   float x=cartSide==0?0:cartSide*TrackX(cartZ-DeepCourse.Forks[junction]);
   if(cartZ>67)x=-2.55f*SmoothStep(0,1,(cartZ-67)/5);
   cart.position=MineOrigin+BelowPoint(x,cartZ);
   if(cartSide!=0&&cartZ>=DeepCourse.Forks[junction]+4.4f&&cartSide!=DeepCourse.Lane(junction,bridgeDown)&&barricades[junction].gameObject.activeSelf){
    barricades[junction].gameObject.SetActive(false);kick=.14f;Cue(1);
   }
   if(cartSide!=0&&cartZ>=end){junction++;cartSide=0;}
  }
  if(depthHall==3){
   for(int i=0;i<3;i++){
    vents[i].localScale=new V(1,1+.32f*Sin(time*8+i),1);
    float d=MinePosition.z-VentZ[i];
    if(Abs(d)>2&&ventHit==i)ventHit=-1;
    if(Abs(d)<.62f&&ventHit!=i){
     ventHit=i;
     if(!Flying&&!DodgeWindow&&immune<=0)Injure(false,12);
    }
   }
  }
  if(depthHall==4)TwinTick(dt);
  if(DeepClear){
   lowerBars[depthHall].gameObject.SetActive(false);
   if(MinePosition.z>=DeepCourse.Gates[depthHall]+.25f)BeginDepth(depthHall+1);
  }
 }
 void DrawDepthHeading(float x,float y,float width){
  Text(DeepNames[depthHall],x,y+27,26,minePaper,true,width);
  Text(DepthHint(),x,y+60,20,minePaper,true,width);
  float mid=x+width/2;
  if(depthHall==2){
   for(int i=0;i<5;i++){
    float u=mid+(i-2)*62;
    Text((i+1).ToString(),u-20,y+89,18,minePaper,true,40);
    MineGauge(u-24,y+101,48,1,(powerMask&(1<<i))!=0?mint:hot,10);
   }
  }else if(depthHall==4){
   for(int i=0;i<2;i++)MineGauge(mid-160+166*i,y+88,154,quarryEnemies[i].hp/18f,i==0?mineBronze:mint,12);
  }else{
   float a=depthHall==1?(cartZ-16)/56:(MinePosition.z-144)/86;
   MineGauge(mid-148,y+89,296,a,mint,10);
  }
 }
 void StartDeepBoss(){
  var boss=quarryEnemies[0];
  CrownBeast(boss.bossRig);
  boss.hp=boss.maxHp=54;fieldWarn=null;echoTime=0;chargingEcho=false;
  // Give the player time to reach either support before aim locks.
  guardianDuration=guardianTimer=1.65f;
  SetupQuarryRock();
 }
 void DeepBossTick(float dt){
  var boss=quarryEnemies[0];
  foreach(var plate in mantle)if(plate!=null&&plate.gameObject.activeSelf!=(step==0&&boss.hp>0))plate.gameObject.SetActive(step==0&&boss.hp>0);
  if(boss.hp<=0||hp<=0){
   ClearMarker(ref fieldWarn);ClearMarker(ref rockWarn);ClearMarker(ref rockDrop);ClearMarker(ref rockFall);
   rockTime=echoTime=0;return;
  }
  if(boss.exposed){chargingEcho=false;echoTime=0;ClearMarker(ref fieldWarn);return;}
  if(guardianMove==QuarryDuelRules.Move.Charge)chargingEcho=true;
  if(echoTime>0){
   echoTime-=dt;
   if(echoTime<=0){
    float r=Flat(TrialPosition-echoAt).magnitude;
    if(r>=2&&r<=5&&!DodgeWindow&&!Flying&&immune<=0)Injure(false,12);
    ClearMarker(ref fieldWarn);kick=Max(kick,.065f);
   }
  }else if(chargingEcho&&guardianMove==QuarryDuelRules.Move.Recovery){
   chargingEcho=false;
   if(boss.hp*3>boss.maxHp*2)return;
   echoAt=guardianEnd;echoTime=1.15f;
   var f=new Form();
   V Edge(int i,float r){
    float a=i*PI/24;
    V v=echoAt+new V(Cos(a)*r,0,Sin(a)*r);
    v.y=MineGroundWorld(QuarryCenter+v)-QuarryCenter.y+.04f;return v;
   }
   for(int i=0;i<48;i++)f.Quad(Edge(i,2),Edge(i+1,2),Edge(i+1,5),Edge(i,5),Hex(i%2==0?0xab4126:0xd15222));
   fieldWarn=f.Finish("冲锋余震",quarryRoot,toon);
   Talk("冲锋后余震 · 靠近中心或跳起");
  }
 }
 void TwinTick(float dt){
  var a=quarryEnemies[0];var b=quarryEnemies[1];
  if(a.hp>0&&b.hp>0){
   // The two tells stay staggered, so one dodge does not immediately
   // force the player into a second hit during recovery.
   if(a.windup>0)b.cool=Max(b.cool,a.windup+.52f);
   if(b.windup>0)a.cool=Max(a.cool,b.windup+.52f);
   V d=a.obj.position-b.obj.position;
   linkBeam.position=(a.obj.position+b.obj.position)*.5f+V.up;
   if(d.sqrMagnitude>.001f)linkBeam.rotation=Quaternion.LookRotation(d);
   linkBeam.localScale=new V(.08f,.08f,d.magnitude);
   if(a.hp<=6&&b.hp<=6&&!balanced){
    balanced=true;linkBeam.gameObject.SetActive(false);
    foreach(var m in quarryEnemies){
     m.windup=0;m.exposed=true;m.recovery=4;
     if(m.warning!=null)m.warning.gameObject.SetActive(false);
    }
    Talk("双生失衡 · 同时反击");
   }
   return;
  }
  linkBeam.gameObject.SetActive(false);
  if(a.hp<=0&&b.hp<=0){ClearMarker(ref fieldWarn);return;}
  if(balanced)return;
  linkBroken=true;twinTime+=dt;
  if(twinTime>2.6f&&fieldWarn==null){
   echoAt=Flat(TrialPosition);fieldWarn=QuarryDisk("雷击",echoAt,1.9f,Hex(0xffcc88),Hex(0x97372b));
  }
  if(twinTime>=3.9f){
   if(Flat(TrialPosition-echoAt).magnitude<=1.9f&&!Flying&&!DodgeWindow&&immune<=0)Injure(false,9);
   ClearMarker(ref fieldWarn);twinTime=0;kick=.045f;
  }
 }
}
