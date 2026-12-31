using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

public partial class Pass {
 Material oldOak;
 bool DepthBlocked(float x,float z)=>false;
 bool DepthAction=>false;string DepthButton=>"";
 void DepthUse(int side){} void DepthTick(float dt){} string DepthHint()=>"";
 float cameraPitch,orbit;
 int lookFinger=-1;bool cameraPinchedThisFrame,lookActive;
 bool CapitalExploring,capitalFullActive;
 void SetCapitalSky(bool on){}
 bool TryBuildGrocer(string name,V center,float yaw)=>false;
 bool TryBuildTradeCounter(int kind,string name,V center,float yaw)=>false;
 class Mob { public bool Heavy=>kind==2&&maxHp>5;
  public Transform obj,warning;public Renderer surface;public V center,baseScale,aim;public MineBossRig bossRig;public int pattern,dwarfAttack=-1,dwarfChain;public float dwarfDuration,dwarfImpact,dwarfGap,windup,radius,recovery;
  public int kind,hp,maxHp,lastDamage,lastImpact;public float cool,death,flash;public bool exposed;
 }
 bool SpinPursuit,spinJump;
 bool InQuarry=true,QuarryClear=false,DodgeWindow,Flying,finished,Down;
 int quarryStage=3,trial=0,step,page,hp=100;
 float W=1180, time, kick, freeze, counterTime, immune;
 Mob counterTarget;
 Mob[] quarryEnemies;
 V QuarryCenter=>MineRoomCenter(quarryStage);
 Transform transform=new();
 Camera cam=new();MeshRenderer legacyCloudline=new(){enabled=true};bool capitalSkyActive;
 Quaternion View=>Quaternion.Euler(0,0,0);
 float lift;
 void QuarryAdvance(){int next=MineForwardStage(quarryStage,QuarryClear,MinePosition.z);if(next!=quarryStage){quarryStage=next;QuarryClear=false;}}
 Transform quarryRoot,hero;
 Transform[] nodes=new Transform[4];
 V TrialPosition=>hero.position-QuarryCenter;
 readonly Material earth=new(),toon=new();
 readonly System.Collections.Generic.List<Renderer> blocks=new();
 readonly Color cream=new(),mint=new(),gold=new(),hot=new(),night=new();
 void Talk(string s){}
 Mob QuarryEnemy(int kind,float x,float z)=>new(){kind=kind,obj=new Transform(quarryRoot),center=QuarryCenter+new V(x,0,z),maxHp=5,hp=5};
 void Destroy(GameObject ob){}
 void Destroy(Mesh m){}
 void Destroy(Material m){}
 void Tint(Mob m,float f){}
 void EmitImpact(Mob m,int stage,bool armor,V? point=null){}
 void BladeSound(int cut,bool flying,bool contact){}
 void ImpactSound(int stage){}
 // Use the authored skeleton, poses, IK targets and tip offsets. Only rendering,
 // audio and Unity's transform math are doubled here.
 int deathFadeId=0;
 void ResetBeastSteps(){}
 readonly MaterialPropertyBlock tint=new();
 void BeastSteps(Mob b,float dt){}
 void PaintBeastEffects(Mob b,Rules.Move before,float dt,float u){}
 void ResetBeastEffects(){}
 bool MineContactPoint(V point,out float floor){
  floor=0;
  if(!naturalMine||!naturalNav.TryHeight(point.x-MineOrigin.x,point.z-MineOrigin.z,out floor))return false;
  floor+=MineOrigin.y;return true;
 }
 // Match the two-link reach limit in SolveGaleLimb. The controller sets
 // paw orientation independently of the knee's bend plane.
 static void SolveGaleLimb(Transform upper,Transform lower,Transform paw,V target,V pole){
  float a=V.Distance(upper.position,lower.position),b=V.Distance(lower.position,paw.position);
  V v=target-upper.position,d=v.normalized;
  float length=Math.Clamp(v.magnitude,Math.Abs(a-b)+.002f,a+b-.002f);
  float along=(a*a-b*b+length*length)/(2*length);
  V bend=(pole-d*V.Dot(pole,d)).normalized;
  V knee=upper.position+d*along+bend*MathF.Sqrt(Math.Max(0,a*a-along*along));
  upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,knee-upper.position)*upper.rotation;
  lower.rotation=Quaternion.FromToRotation(paw.position-lower.position,upper.position+d*length-lower.position)*lower.rotation;
 }
 void Injure(bool knock,int amount){hp-=amount;immune=.85f;}
 void Text(string s,float x,float y,int size,Color c,bool center,float width){}
 void Box(Rect r,Color c,float round){}
 static V Flat(V v)=>new(v.x,0,v.z);
 void Place(V local)=>hero.position=QuarryCenter+local;
 Pass(int stage=3){
  quarryStage=stage;quarryRoot=new Transform{position=QuarryCenter};
  hero=new Transform();Place(V.back*4);
 }
 void Frame(Mob b,float dt=.05f){time+=dt;immune=Math.Max(0,immune-dt);GuardianTick(b,dt);}
 void AdvanceTo(Mob b,Rules.Move want,int max=200){for(int i=0;i<max&&guardianMove!=want;i++)Frame(b);Assert(guardianMove==want,"reached "+want);}
 static int assertions;
 static void Assert(bool p,string s){assertions++;if(!p)throw new Exception("FAIL: "+s);}
 static void RouteTests(){
  // BFS through the real floor cells used by both collision and mesh.
  bool Reach(int stage,bool clear,int ax,int az,int bx,int bz){
   var seen=new System.Collections.Generic.HashSet<(int,int)>();
   var q=new System.Collections.Generic.Queue<(int,int)>();
   seen.Add((ax,az));q.Enqueue((ax,az));
   int[] dx={1,-1,0,0},dz={0,0,1,-1};
   while(q.Count>0){
    var p=q.Dequeue();
    if(p==(bx,bz))return true;
    for(int i=0;i<4;i++){
     var n=(p.Item1+dx[i],p.Item2+dz[i]);
     if(QuarryRouteRules.Walkable(n.Item1,n.Item2,stage,clear)&&seen.Add(n))q.Enqueue(n);
    }
   }
   return false;
  }
  Assert(Reach(1,false,0,-10,0,0),"arrival corridor reaches first encounter");
  Assert(!Reach(1,false,0,-10,5,23),"first combat gate cannot be bypassed");
  Assert(Reach(1,true,0,0,9,14),"optional office detour is reachable");
  Assert(Reach(1,true,0,0,5,23),"first opened gate reaches mine hall through bend");
  Assert(!Reach(2,false,5,23,-4,46),"second combat gate cannot be bypassed");
  Assert(Reach(2,true,5,23,-4,46),"second opened gate reaches boss through bend");
  Assert(!Reach(3,false,-4,46,5,23),"boss arena cannot be bypassed by retreating to corridor");
  Assert(!QuarryRouteRules.Walkable(3,8,1,true),"rock wall blocks shortcut");
  Assert(QuarryRouteRules.ForwardStage(1,false,18)==1&&QuarryRouteRules.ForwardStage(1,true,17.02f)==1,"stage does not change before entry");
  Assert(QuarryRouteRules.ForwardStage(1,true,17.1f)==2&&QuarryRouteRules.ForwardStage(2,true,40.8f)==3,"physical entrances trigger next encounter");
  Assert(QuarryRouteRules.SteamHit(5,15.65f)&&!QuarryRouteRules.SteamHit(6.36f,15.65f),"steam hit area matches marker");
  var p=new Pass(1);p.BuildMineRoute();p.hero.position=MineOrigin+new V(0,0,-10.5f);
  Assert(p.ContinuousMine&&p.mineRouteRoot!=null,"continuous environment initialized");
  p.MineTravel(V.forward*20);Assert(p.MinePosition.z<=QuarryRouteRules.GateOne+.001f,"large movement cannot tunnel through closed gate");
  p.QuarryClear=true;p.MineRouteTick(.05f);Assert(!p.firstGate.gameObject.activeSelf,"clear opens the physical gate");
  // Follow the actual L-shaped floor; no teleport or load button.
  p.MineTravel(new V(0,0,4.5f));p.MineTravel(V.right*5);p.MineTravel(V.forward*3.9f);
  Assert(p.MinePosition.x>4.5f&&p.MinePosition.z>12,"player can walk around the bend");
  p.hero.position=MineOrigin+new V(9,0,14);p.hp=50;p.MineCacheUse();
  Assert(p.hp==70&&p.mineCacheUsed&&!p.mineCache.gameObject.activeSelf,"optional cache heals only once");
  p.MineCacheUse();Assert(p.hp==70,"cache cannot repeat");
  p.hero.position=MineOrigin+new V(5,0,15.65f);p.MineBridgeTick(1.6f);
  Assert(p.mineSteamWarning.gameObject.activeSelf&&!p.mineSteam.gameObject.activeSelf&&p.hp==70,"steam has a warning before active hazard");
  p.MineBridgeTick(1.1f);Assert(p.hp==60&&p.mineSteam.gameObject.activeSelf,"steam damages in marked footprint");
  p.MineBridgeTick(.2f);Assert(p.hp==60,"steam damages only once per burst");
  p.hero.position=MineOrigin+new V(5,0,17.1f);V before=p.hero.position;
  p.MineRouteTick(.05f);Assert(p.quarryStage==2&&V.Distance(before,p.hero.position)==0,"crossing loads next stage without teleport");
 }
 static void NaturalTests(){
  Resources.NaturalEnabled=true;
  var p=new Pass(1);p.BuildMineRoute();
  Assert(p.naturalMine&&p.naturalNav!=null&&p.naturalMineMaterials.Count==24+6+8&&p.mineCache.name=="Native mine supply","native mesh, texture and nav resources parse");
  Assert(p.naturalMineMaterials.FindAll(m=>m.GetFloat("_CrystalMode")>.5f).Count==5,"all five active crystal material groups");
  var n=p.naturalNav;
  n.LongRoute=true;
  for(int j=123;j<=2790;j++){
   float z=j*.1f,x=DeepCourse.Axis(z);
   Assert(n.Surface(x,z),"continuous mine floor "+z);
   if(z>=13)Assert(!n.Surface(x+DeepCourse.Width(z)+.1f,z),"edge blocks walking "+z);
  }
  for(int i=1;i<5;i++){
   p.depthHall=i;p.quarryStage=2;
   float z=DeepCourse.Gates[i];
   Assert(!p.MineWalkable(0,z,false)&&p.MineWalkable(0,z,true),"deep gate "+i);
  }
  Assert(n.Walkable(0,275,3,false)&&!n.Walkable(0,269,3,false),"boss floor");
  foreach(int initial in new[]{31^3^14^24,31^7^28}){
   for(int flips=0;flips<32;flips++){
    int state=initial;
    for(int i=0;i<5;i++)if((flips&(1<<i))!=0)state=DeepCourse.Circuit(state,i);
    int solution=DeepCourse.Solution(state);
    Assert(solution>=0,"mistakes never softlock the five switches");
    for(int i=0;i<5;i++)if((solution&(1<<i))!=0)state=DeepCourse.Circuit(state,i);
    Assert(state==31,"solution restores all power");
   }
  }
  p.depthHall=0;p.quarryStage=1;n.LongRoute=false;
  bool Reach(float ax,float az,float bx,float bz,int stage,bool clear){
   (int,int) Cell(float x,float z)=>((int)Math.Round((x-n.X0)/n.Pitch),(int)Math.Round((z-n.Z0)/n.Pitch));
   var a=Cell(ax,az);var b=Cell(bx,bz);
   var seen=new System.Collections.Generic.HashSet<(int,int)>{a};
   var q=new System.Collections.Generic.Queue<(int,int)>();q.Enqueue(a);
   while(q.Count>0){
    var c=q.Dequeue();if(c==b)return true;
    foreach(var xy in new[]{(c.Item1+1,c.Item2),(c.Item1-1,c.Item2),(c.Item1,c.Item2+1),(c.Item1,c.Item2-1)}){
     if(n.Walkable(n.X0+xy.Item1*n.Pitch,n.Z0+xy.Item2*n.Pitch,stage,clear)&&seen.Add(xy))q.Enqueue(xy);
    }
   }
   return false;
  }
  V vein=VeinOffset+new V(NaturalMineNav.CenterX(2),0,NaturalMineNav.CenterZ(2));
  Assert(Reach(0,-2.5f,vein.x,vein.z,2,false),"ore can be reached with gate two shut");
  for(int i=0;i<=20;i++){
   Assert(n.Walkable(vein.x+i*.1f,vein.z,2,false),"straight dodge east from amber");
   Assert(n.Walkable(vein.x,vein.z-i*.1f,2,false),"straight retreat from amber");
  }
  p.quarryStage=2;p.quarryEnemies=new[]{p.QuarryEnemy(1,0,0),p.QuarryEnemy(1,1,1),p.QuarryEnemy(2,2,2)};
  p.SetupMineFork();
  Assert(p.winch.name=="Native mine winch"&&p.spanDeck.name=="Native mine bridge","fork props load native original assets");
  Assert(p.naturalMineMaterials.Count==24+6+8+7+8+10,"native props load bounded material groups");
  Assert(p.winch.gameObject.activeSelf&&!p.spanDeck.gameObject.activeSelf,"winch and deck are mutually exclusive");
  Assert(p.ForkPending&&!p.MineWalkable(0,4,false)&&!p.MineWalkable(3,2.5f,false),"closed span and east grille");
  p.hero.position=MineOrigin+new V(-3,0,4);
  p.UseExpeditionAction();
  Assert(p.packedKit&&p.PreparedCracks==0&&!p.ForkPending&&p.bridgeDown&&!p.veinBroken&&p.MineWalkable(0,4,false)&&p.MineWalkable(3,2.5f,false),"west opens span and return path");
  for(int i=-30;i<=30;i++)Assert(p.MineWalkable(i*.1f,4,false),"continuous bridge");
  Assert(p.quarryEnemies[1].hp==0&&p.quarryEnemies[2].hp>0,"bridge bypasses ranged guard only");
  Assert(!p.winch.gameObject.activeSelf&&p.spanDeck.gameObject.activeSelf,"lowered bridge is visible and winch hidden");
  p.bridgeDown=false;p.veinBroken=true;p.SetupMineFork();
  Assert(!p.MineWalkable(0,4,false)&&p.MineWalkable(3,2.5f,false),"east route");
  p.ResetExpedition();p.quarryStage=1;
  Assert(Reach(0,-13,0,-7,1,false),"entrance to first fight");
  Assert(!Reach(0,-13,4,4,1,false),"first gate physically blocks crossing");
  Assert(Reach(0,-13,-3.1f,4.1f,1,true),"actual bridge can be reached");
  Assert(Reach(0,-13,4,4,1,true),"right side path can be reached");
  Assert(Reach(4,4,0,12.8f,2,true),"natural rock pillar can be walked around");
  Assert(!Reach(4,4,0,17.5f,2,false),"second gate physically blocks crossing");
  Assert(Reach(4,4,0,17.5f,2,true),"deep guard arena connected");
  Assert(!Reach(0,17.5f,4,4,3,false),"boss arena has no backtrack escape");
  Assert(!n.Surface(.25f,4.4f),"actual pit void cannot be walked on");
  Assert(n.Surface(-3.1f,4.1f)&&n.TryHeight(-3.1f,4.1f,out float deck)&&deck>.20f,"actual bridge deck is above pit");
  p.hero.position=MineOrigin+new V(0,p.MineFloor(0,-13),-13);
  p.MineTravel(V.forward*20);
  Assert(p.MinePosition.z<=NaturalMineNav.GateOne,"root motion cannot tunnel through natural gate");
  p.QuarryClear=true;p.MineRouteTick(.05f);
  Assert(!p.MineGateClosed(p.firstGate)&&p.firstGate.gameObject.activeSelf&&p.mineGateRises.Exists(r=>r.gate==p.firstGate),"natural gate starts visible lift while route unlocks");
  Assert(p.MineWalkable(0,-3.2f,true),"visual lift never delays unlocked navigation");
  var riseCount=p.mineGateRises.Count;p.OpenMineGate(p.firstGate);Assert(p.mineGateRises.Count==riseCount,"no repeated lift");
  for(int i=0;i<8;i++)p.TickMineGateRises(.08f);
  Assert(!p.firstGate.gameObject.activeSelf&&!p.mineGateRises.Exists(r=>r.gate==p.firstGate),"gate clears visually and removes animation state");
  p.hero.position=MineOrigin+new V(0,p.MineFloor(0,-2.5f),-2.5f);V pos=p.hero.position;
  p.MineRouteTick(.05f);
  Assert(p.quarryStage==2&&V.Distance(p.hero.position,pos)==0,"natural stage transition preserves position");
  p.hero.position=MineOrigin+new V(NaturalMineNav.CacheX,p.MineFloor(NaturalMineNav.CacheX,NaturalMineNav.CacheZ),NaturalMineNav.CacheZ);
  p.hp=55;p.MineCacheUse();Assert(p.hp==75&&p.mineCacheUsed,"natural cache works");
  p.hero.position=MineOrigin+new V(NaturalMineNav.SteamX,p.MineFloor(NaturalMineNav.SteamX,NaturalMineNav.SteamZ),NaturalMineNav.SteamZ);
  p.MineBridgeTick(1.6f);Assert(p.mineSteamWarning.gameObject.activeSelf,"steam bridge warning activates on actual bridge");
  p.MineBridgeTick(1.1f);Assert(p.hp==65,"steam bridge damage uses same footprint");
  p.quarryStage=3;p.hero.position=MineOrigin+new V(0,p.MineFloor(0,17.5f),17.5f);
  p.quarryRoot=new Transform{position=p.QuarryCenter};p.SetupQuarryDuel();
  var boss=p.quarryEnemies[0];
  Assert(boss.bossRig!=null&&boss.bossRig.beast&&boss.bossRig.quartz&&boss.bossRig.joints.Count==18&&boss.bossRig.footprintRadius>1.5f,"final fight binds Quartz skin and actual body clearance");
  Assert(n.Surface(boss.center.x-MineOrigin.x,boss.center.z-MineOrigin.z,.4f),"guardian spawn is on real floor");
  p.hero.position=MineOrigin+new V(0,p.MineFloor(0,18),18);
  p.orbit=27;p.MineCamera();Assert(p.orbit==27,"player owns camera yaw");
  Input.rightMouse=true;p.mineTurnLeft=.2f;p.MineCamera();Assert(p.mineTurnLeft==0,"manual orbit immediately suppresses scripted turn");Input.rightMouse=false;
  boss.hp=15;
  boss.center=boss.obj.position;
  V d=Flat(p.nodes[0].position-boss.center).normalized;
  p.hero.position=p.nodes[0].position+d*.3f;
  p.AdvanceTo(boss,Rules.Move.ChargeWarning);
  Assert(p.guardianPillar==0,"natural arena supports reachable pillar break");
  p.Place(V.right*2+V.back*2);p.AdvanceTo(boss,Rules.Move.Recovery);
  Assert(p.step==1&&boss.exposed,"natural guardian charge and armor break work");
  Assert(p.nodes[0].name=="Native mine support"&&!p.nodes[0].gameObject.activeSelf&&p.naturalMineMaterials[0].GetVector("_MineLampA").w==0&&p.naturalMineMaterials[0].GetVector("_MineLampB").w==1,"authored support lamp matches actual break state");
  Resources.NaturalEnabled=false;
 }
 static void NativeBeastContacts(){
  Resources.NaturalEnabled=true;
  var follow=new Pass();var pose=beastNeutral;pose.chest.x=12;
  var f=follow.BeastFollowThrough(pose,1f/60);
  float neck=f.chest.x+f.neck.x,head=neck+f.head.x;
  Assert(head>0&&head<neck&&neck<f.chest.x,"chest leads neck and head");
  for(int i=0;i<30;i++)f=follow.BeastFollowThrough(pose,1f/60);
  Assert(Math.Abs(f.neck.x)+Math.Abs(f.head.x)<.01f,"neck and head settle");
  Assert(Math.Abs(BeastStride(beastFL,.60f,0,true).z-BeastStride(beastFL,.15f,0,true).z-.45f)<.001f,"stance cancels forward travel");
  var p=new Pass();p.BuildMineRoute();p.naturalNav.LongRoute=true;
  foreach(var move in new[]{Rules.Move.SweepWarning,Rules.Move.Pounce,Rules.Move.SlamWarning,Rules.Move.ChargeWarning}){
   p.quarryRoot=new Transform{position=p.QuarryCenter};p.SetupQuarryDuel();
   var b=p.quarryEnemies[0];var rig=b.bossRig;p.hp=100;p.immune=0;
   Assert(rig!=null&&rig.quartz&&rig.surface.bones.Length==18,"real Quartz skeleton");
   float range=move==Rules.Move.ChargeWarning?5:move==Rules.Move.Pounce?3.4f:1.85f;
   if(move==Rules.Move.SlamWarning){b.hp=7;p.chainCooldown=10;}
   V aim=Quaternion.Euler(0,8,0)*V.back;
   p.Place(b.center-p.QuarryCenter+aim*range);p.previousPlayer=Flat(p.TrialPosition);
   p.AdvanceTo(b,move);p.Frame(b,p.guardianDuration*.62f);
   Assert(V.Dot(-b.obj.forward,p.guardianDirection)>.99999f&&p.hp==100,"pose and locked heading "+move);
   V Paw(string side)=>rig.root.InverseTransformPoint(rig.joints["fore_"+side+"_paw"].position);
   V l=Paw("L"),r=Paw("R");
   V warning=p.impactSite,load=l;
   if(move==Rules.Move.SweepWarning)Assert(l.y>.53f&&r.y<.43f,"left forepaw loads on three supports");
   if(move==Rules.Move.SlamWarning)Assert(l.y>.74f&&r.y>.74f,"both paws raised");
   if(move==Rules.Move.Pounce){
    p.Frame(b,p.guardianTimer-.24f);
    Assert(Paw("L").y>.65f&&Paw("R").y>.65f&&p.hp==100,"paired reach before pounce damage");
   }
   p.Frame(b,p.guardianTimer+.001f);
   V tip=rig.root.InverseTransformPoint(BeastTip(b,"L"));
   l=Paw("L");r=Paw("R");
   if(move==Rules.Move.SweepWarning)
    Assert(l.x<load.x-.35f&&l.z<load.z-.13f&&tip.z<l.z-.25f&&p.hp==85,"actual paw and claw cross at contact");
   if(move==Rules.Move.Pounce||move==Rules.Move.SlamWarning){
    Assert(l.y<.4f&&r.y<.4f&&Math.Abs(tip.y)<.1f,"paired landing at floor");
    Assert(V.Distance(Flat((BeastTip(b,"L")+BeastTip(b,"R"))*.5f-p.QuarryCenter),warning)<.06f,"real claws match warning "+move);
   }
   if(move==Rules.Move.SlamWarning){
    V center=Flat((BeastTip(b,"L")+BeastTip(b,"R"))*.5f-p.QuarryCenter);
    Assert(p.hp==100&&p.guardianMove==Rules.Move.Shock&&V.Distance(center,p.impactSite)<.002f,"actual paired contact starts wave");
   }
   p.AdvanceTo(b,Rules.Move.Recovery);
   Assert(p.hp==(move==Rules.Move.ChargeWarning?82:move==Rules.Move.SlamWarning?80:85),"native contact "+move+" hp="+p.hp);
  }
  Resources.NaturalEnabled=false;
 }
 static void BeastCombo(){
  Resources.NaturalEnabled=true;
  var p=new Pass();p.SetupQuarryDuel();var m=p.quarryEnemies[0];
  Assert(m.bossRig!=null&&m.bossRig.quartz&&m.bossRig.surface.sharedMesh.boneWeights.Length==54581,"exact Quartz rigid mesh loaded");
  int stoneDetail=0,crystalOptics=0;
  foreach(var mat in m.bossRig.surface.sharedMaterials){
   if(mat.GetFloat("_RockDetail")>0){stoneDetail++;Assert(mat.mainTexture.name=="slate-detail-base","beast uses the existing scanned surface");}
   if(mat.GetFloat("_CrystalOptics")>0)crystalOptics++;
  }
  Assert(stoneDetail==5&&crystalOptics==5,"stone and crystal material modes are independently scoped");

  m.hp=7;p.guardianTimer=0;p.Place(m.center-p.QuarryCenter+V.back*1.75f);
  p.Frame(m);Assert(p.guardianMove==Rules.Move.SweepWarning&&p.guardianCombo==1&&p.hp==100,"first claw warns without damage");
  p.Frame(m,.65f);Assert(p.guardianCombo==2&&p.guardianMove==Rules.Move.SweepWarning&&p.hp==83,"claw strikes once and warns next");
  p.immune=0;p.Place(m.center-p.QuarryCenter+V.right*4);
  p.Frame(m,.75f);Assert(p.guardianCombo==0&&p.guardianMove==Rules.Move.Recovery&&p.hp==83,"second misses, bounded chain recovers");
  Resources.NaturalEnabled=false;
 }
 static void BossAssetsAndDwarf(){
  Resources.NaturalEnabled=true;
  var p=new Pass(2);
  var m=p.BuildDwarfElite();
  Assert(m.bossRig!=null&&!m.bossRig.beast&&m.bossRig.joints.Count==16&&m.hp==10,"elite binds original dwarf rig");
  Assert(m.bossRig.surface.sharedMesh.boneWeights.Length>10000&&m.bossRig.surface.sharedMesh.subMeshCount==13,"real dwarf geometry, rigid weights and material groups");
  Assert(MineBossMotion.Load(.75f)>.99f&&MineBossMotion.Contact(.75f)==0&&MineBossMotion.Load(1)==0&&MineBossMotion.Contact(1)==1,"pose peak and exact attack contact");
  p.hero.position=m.center+V.back;
  p.DwarfBegin(m,1,0);V aim=m.aim;
  p.DwarfThreat(m,.25f);Assert(p.hp==100&&V.Distance(aim,m.aim)==0&&m.windup>0,"shield windup locks and does no damage");
  p.DwarfThreat(m,.5f);Assert(p.hp==92&&m.dwarfGap>0&&m.dwarfChain==1,"shield resolves once, starts combo gap");
  p.DwarfThreat(m,.2f);Assert(m.dwarfChain==1&&m.windup>0,"second hit gets separate warning");
  p.immune=0;p.hero.position=m.center+V.back;p.DodgeWindow=true;
  p.DwarfThreat(m,.7f);Assert(p.hp==92&&m.exposed&&m.recovery>0&&m.dwarfAttack==-1,"dodge cancels remaining combo and opens counter");
  p.DodgeWindow=false;p.immune=0;p.DwarfBegin(m,2,0);
  p.hero.position=m.center+V.right*5;p.DwarfThreat(m,1.2f);Assert(p.hp==92,"rune slam can be avoided by leaving ring");
  Resources.NaturalEnabled=false;
 }
 static void FountainTests(){
  Resources.NaturalEnabled=true;
  var p=new Pass(1);
  Assert(p.TryBuildCompassFountain(new V(0,3.64f,-31))&&p.blocks.Count==1,"fountain binary decoded to one static renderer");
  for(int i=1;i<=5;i++)Assert(p.TryBuildMarketStall(i,"market",new V(0,3.64f,-31),90)&&p.blocks.Count==i+1,"market variant native resource decode "+i);
  Assert(!p.TryBuildMarketStall(0,"invalid",V.zero,0),"reject unsupported market kind");
  Assert(p.TryBuildGuildHall(new V(-8,3.64f,-21),-90)&&p.guildLandmark&&p.blocks.Count==7,"native guild facade decoded");
  Resources.NaturalEnabled=false;
  Assert(!p.TryBuildCompassFountain(new V(0,3.64f,-31))&&p.blocks.Count==7,"missing fountain resource keeps old path available");
 }
 static void ImpactTests(){
  Assert(MineBossMotion.CrawlerRecoil(.49f)>.99f&&MineBossMotion.CrawlerRecoil(.22f)==0,"recoil starts on real hit and decays");
  Assert(MineBossMotion.CrawlerCollapse(0)==0&&MineBossMotion.CrawlerCollapse(.58f)==1&&MineBossMotion.CrawlerFade(.58f)==0,"physical collapse before fade");
  Assert(MineBossMotion.CrawlerFade(.68f)==0&&MineBossMotion.CrawlerFade(1)==1,"late defeat dissolve only");
  Assert(ImpactProfiles.Count(1,false)<ImpactProfiles.Count(3,false)&&ImpactProfiles.Count(3,false)<=16,"impact count supports stronger final strike with bounded pool");
  Assert(ImpactProfiles.CameraKick(3,false)>ImpactProfiles.CameraKick(1,false)&&ImpactProfiles.CameraKick(1,true)<ImpactProfiles.CameraKick(1,false),"impact strength and armor feedback distinct");
  Assert(ImpactProfiles.Lifetime(3,false)<.35f&&ImpactProfiles.Lifetime(1,true)>.1f,"short contact effects not long clutter");
 }
 static void WeaponTests(){
  int orders=0,ore=8;float money=21;
  Assert(QuarryCommissionRules.Available(1,orders,ore),"real mine rewards make one commission available");
  Assert(QuarryCommissionRules.Claim(1,ref orders,ref ore,ref money)&&orders==1&&ore==4&&money==39,"four actual ore become original 18 gold");
  Assert(!QuarryCommissionRules.Claim(1,ref orders,ref ore,ref money)&&money==39&&ore==4,"repeat commission cannot duplicate payout");
  Assert(!QuarryCommissionRules.Available(2,1,3)&&QuarryCommissionRules.Available(2,1,4),"next clear and enough ore both required");
  Assert(WeaponProgression.NextCost(0)==20&&WeaponProgression.NextCost(3)==240&&WeaponProgression.NextCost(4)==0,"weapon price curve and cap");
  Assert(!WeaponProgression.CanUpgrade(0,19)&&WeaponProgression.CanUpgrade(0,20)&&!WeaponProgression.CanUpgrade(4,9999),"weapon purchase threshold");
  Assert(WeaponProgression.Damage(0,1,1)==1&&WeaponProgression.Damage(1,1,1)==1&&WeaponProgression.Damage(1,3,1)==2,"first rank rewards combo end");
  Assert(WeaponProgression.Damage(2,1,1)==2&&WeaponProgression.Damage(3,3,1)==3&&WeaponProgression.Damage(4,1,1)==3,"stronger weapons improve real hit damage");
  Assert(WeaponProgression.Damage(4,3,0)==0&&WeaponProgression.Damage(999,3,1)==1,"upgrade cannot turn blocked damage into hit");
  Assert(WeaponProgression.Damage(3,3,Rules.Damage(true,3))==5,"weapon bonus stacks after exposed core, not before armor check");
  int gearRank=0;float balance=5+2*12;
  Assert(WeaponProgression.TryUpgrade(ref gearRank,ref balance)&&gearRank==1&&balance==9,"two job wages fund first upgrade with nine coins remaining");
  Assert(!WeaponProgression.TryUpgrade(ref gearRank,ref balance)&&gearRank==1&&balance==9,"insufficient second upgrade is atomic");
  Assert(WeaponProgression.AmberCost(1)==40&&WeaponProgression.AmberShortfall(1,39)==1,"first quarry commission leaves one coin difference");
  Assert(WeaponProgression.AmberPlan(1,39,1,35)==WeaponProgression.AmberGuide.Train,"one amber retained when skill is affordable");
  Assert(WeaponProgression.AmberPlan(1,39,2,35)==WeaponProgression.AmberGuide.SellSpare,"two amber: one sale funds upgrade without sacrificing discount");
  Assert(WeaponProgression.AmberPlan(1,49,1,35)==WeaponProgression.AmberGuide.Upgrade,"sale proceeds fund actual discounted weapon");
  Assert(WeaponProgression.AmberPlan(1,20,1,35)==WeaponProgression.AmberGuide.Earn,"insufficient balance guides earnings instead of blind repeats");
  Assert(WeaponProgression.AmberPlan(4,100,2,35)==WeaponProgression.AmberGuide.None&&WeaponProgression.AmberPlan(1,float.NaN,2,35)==WeaponProgression.AmberGuide.None,"max rank and malformed state do not recommend amber spending");

  float endless=float.PositiveInfinity;Assert(!WeaponProgression.TryUpgrade(ref gearRank,ref endless)&&gearRank==1,"invalid balance never equips");
  Assert(UndertowRules.CanLift(1,false,.4f,false)&&UndertowRules.CanLift(1,false,0,false),"lift on early warning or idle");
  Assert(!UndertowRules.CanLift(0,false,0,false)&&!UndertowRules.CanLift(1,true,0,false)&&
   !UndertowRules.CanLift(1,false,.15f,false)&&!UndertowRules.CanLift(1,false,0,true),"no lethal, elite, committed or repeated launch");
  foreach(float dt in new[]{.08f,1f/30,1f/60,1f/120}){
   float y=0,vy=UndertowRules.LiftSpeed,peak=0,elapsed=0;
   while(elapsed<1.1f){
    elapsed+=dt;
    if(UndertowRules.StepAir(ref y,ref vy,dt))break;
    peak=Math.Max(peak,y);
   }
   Assert(peak>1.36f&&peak<1.40f&&elapsed>=.92f&&elapsed<=.925f+dt&&y==0&&vy==0,"frame-independent spin lift and landing");
   y=peak;vy=-UndertowRules.DropSpeed;
   for(int n=0;n<Math.Ceiling(.15f/dt);n++)UndertowRules.StepAir(ref y,ref vy,dt);
   Assert(y==0&&vy==0,"air strike drives shell to floor");
  }
  Assert(!GaleSkillRules.Unlocked(0)&&GaleSkillRules.Unlocked(1)&&!GaleSkillRules.Unlocked(99),"earned first sword unlocks wind-step");
  for(int a=-180;a<=180;a++){
   Assert(UndertowRules.Swept(.10f,.65f,a,2,0,0),"long frame sweep covers all bearings");
   bool hit=false;
   for(int frame=0;frame<60;frame++)hit|=UndertowRules.Swept(frame/60f,(frame+1)/60f,a,2,0,0);
   Assert(hit,"ordinary frame sweep covers all bearings");
  }
  Assert(!UndertowRules.Swept(0,.17f,75,1,0,0)&&!UndertowRules.Swept(.55f,.65f,75,1,0,0),"no load or recovery damage");
  Assert(UndertowRules.Swept(.18f,.34f,0,1,0,0)&&!UndertowRules.Swept(.18f,.34f,180,1,0,0),"front before rear");
  Assert(!UndertowRules.Swept(0,1,0,2.01f,0,0)&&!UndertowRules.Swept(0,1,0,1,1.1f,0),"range and height limits");
  Assert(UndertowRules.Damage(1,false,false)==2&&UndertowRules.Damage(4,false,false)==4&&UndertowRules.Damage(4,true,true)==0,"weapon progression and armor");
  var gale=new GaleSkillState();gale.Request(false);Assert(!gale.TryBegin(true,false),"locked input never casts");
  gale.Request(true);Assert(!gale.TryBegin(false,true)&&gale.Requested,"buffer survives ineligible action");
  Assert(gale.TryBegin(true,true)&&gale.CooldownLeft==GaleSkillRules.Cooldown,"independent cooldown");
  Assert(!gale.Commit(0,.17f)&&gale.Commit(.17f,.20f)&&!gale.Commit(.20f,.5f),"actual movement commit once");
  gale.Cancel(false);Assert(!gale.Casting&&gale.CooldownLeft>0,"interrupt cannot refund");
  gale.Cool(8);gale.Request(true);Assert(gale.TryBegin(true,true),"cooldown restoration");
  Assert(Math.Abs(GaleSkillRules.TravelAt(GaleSkillRules.End)-4.1f)<.001f,"full unobstructed dash");
  float previous=0;for(int f=0;f<90;f++){float next=GaleSkillRules.TravelAt(f/100f);Assert(next>=previous&&next<=GaleSkillRules.MaxTravel,"travel monotonic and bounded");previous=next;}
  Assert(GaleSkillRules.TravelAt(.17f)==0&&GaleSkillRules.ActiveWindow(.20f,.48f)&&!GaleSkillRules.ActiveWindow(0,.22f),"no premature dash or hit; long frame covers contact");
  Assert(GaleSkillRules.ContactAt(1.65f,.20f,0,.7f,.8f)&&!GaleSkillRules.ContactAt(2f,.2f,0,.7f,.8f)&&!GaleSkillRules.ContactAt(.65f,.9f,0,0,.1f)&&!GaleSkillRules.ContactAt(-.1f,0,0,0,0),"physical path plus blade reach only");
  Assert(GaleSkillRules.Damage(1,false,false)==3&&GaleSkillRules.Damage(4,false,true)==0,"weapon scaling and Boss armor remain authoritative");
  Assert(GaleSkillRules.ContactAt(1.9f,0,0,0,0,0,1.08f)&&!GaleSkillRules.ContactAt(2.2f,0,0,0,0,0,1.08f),"large Boss contact surface reaches armor without entering its body");
  foreach(var wh in new[]{(1180f,720f),(1558f,720f),(1180f,885f)}){
   var locked=new MineHudLayout(wh.Item1,wh.Item2);var open=new MineHudLayout(wh.Item1,wh.Item2,true);
   var c=open.GaleSkill;Assert(locked.Hit(c.x,c.y)==MineHudLayout.Action.None&&open.Hit(c.x,c.y)==MineHudLayout.Action.GaleSkill,"unlock-only touch circle");
   foreach(var other in new[]{open.Attack,open.Roll,open.Jump,open.TideSkill}){
    float dx=c.x-other.x,dy=c.y-other.y;
    Assert(dx*dx+dy*dy>(c.r+other.r)*(c.r+other.r),"independent skill touch circles not overlapping");
   }
  }
 }
 static void RulesTests(){
  Assert(Rules.Disk(1.45f,0,0,0,Rules.RockRadius),"radius edge included");
  Assert(!Rules.Disk(1.451f,0,0,0,Rules.RockRadius),"outside radius excluded");
  Assert(Rules.Capsule(0,1,0,0,3,0,1.1f),"capsule side included");
  Assert(!Rules.Capsule(1.5f,1.11f,0,0,3,0,1.1f),"capsule side excluded");
  Assert(Rules.Capsule(-1,0,0,0,3,0,1.1f),"capsule endpoint included");
  Assert(!Rules.Capsule(4.11f,0,0,0,3,0,1.1f),"capsule endpoint excluded");
  Assert(Rules.Capsule(0,0,0,0,0,0,1.1f),"zero charge is disk");
  float d=.70710678f,t=Rules.RayLimit(3,0,d,d);
  Assert(Math.Abs(3+d*t-Rules.ArenaX)<.001f&&d*t<Rules.ArenaZ,"ray stops without changing direction");
  Assert(Rules.RayLimit(0,0,1,0)==Rules.ArenaX,"axis-aligned bounds");
  Assert(Math.Abs(Rules.CircleEntry(0,0,1,0,3,0,8,1)-2)<.001f,"first contact");
  Assert(Rules.CircleEntry(0,0,1,0,3,2,8,1)<0,"pass outside support");
  Assert(Rules.CircleEntry(0,0,1,0,3,0,1,1)<0,"support past endpoint");
  Assert(Rules.CircleEntry(0,0,1,0,.5f,0,8,1)==0,"already inside support");
  Assert(Rules.ChargeWarning(true)<Rules.ChargeWarning(false)&&Rules.ChargeWarning(true)>.7f,"enrage bounded warning");
  Assert(Rules.SlamWarning(true)>.8f&&Rules.SweepWarning(true)>.6f,"readable enraged tells");
  Assert(Rules.Damage(false,3)==1&&Rules.Damage(true,1)==2&&Rules.Damage(true,3)==3,"combos reward exposed core");
 }
 static void PillarRoute(){
  var p=new Pass();p.SetupQuarryDuel();var b=p.quarryEnemies[0];
  Assert(p.step==1&&!p.GuardianArmoredHit(b,1)&&b.hp==22,"starts vulnerable");
  b.hp=15;p.GuardianHealth(b);Assert(p.GuardianArmoredHit(b,1),"shell blocks light hits");
  V dir=(p.nodes[0].localPosition-(b.center-p.QuarryCenter)).normalized;
  p.Place(p.nodes[0].localPosition+dir*.35f);
  p.AdvanceTo(b,Rules.Move.ChargeWarning);
  Assert(p.guardianPillar==0&&p.guardianWarn!=null,"support within locked route");
  Assert(Math.Abs(Flat(p.guardianEnd-p.nodes[0].localPosition).magnitude-Rules.PillarRadius)<.002f,"charge stops at first pillar surface");
  V start=b.center,end=p.guardianEnd;p.Place(new V(4,0,-4));p.Frame(b,.1f);
  Assert(V.Distance(start,b.center)==0&&V.Distance(end,p.guardianEnd)==0&&p.hp==100,"warning doesn't move or damage");
  p.AdvanceTo(b,Rules.Move.Charge);p.Frame(b);
  Assert(V.Distance(start,b.center)>.1f&&V.Distance(start,b.center)<1,"charge progresses over frames");
  p.AdvanceTo(b,Rules.Move.Recovery);
  Assert(p.step==1&&b.exposed&&!p.nodes[0].gameObject.activeSelf&&p.guardianWarn==null,"pillar opens core and removes warning");
  Assert(!p.GuardianArmoredHit(b,3)&&p.hp==100,"armor now permits damage, dodging outside is safe");
  Assert(p.guardianDuration==4,"four-second stagger");
  V close=b.center-p.QuarryCenter+V.back*1.72f;
  p.Place(close);p.AdvanceTo(b,Rules.Move.SweepWarning);
  Assert(!b.exposed&&p.step==1&&!p.GuardianArmoredHit(b,1),"stagger ends without regenerating phase-two armor");
  Assert(p.guardianPillar<0,"no new pillar target after breaking armor");
  p.DodgeWindow=true;p.AdvanceTo(b,Rules.Move.Recovery);
  Assert(p.hp==100&&b.exposed&&p.counterTarget==b&&p.counterTime>0,"precise dodge opens counter");
  p.DodgeWindow=false;p.Place(b.center-p.QuarryCenter+V.back);
  b.hp=7;p.chainCooldown=10;p.AdvanceTo(b,Rules.Move.SlamWarning);
  Assert(p.guardianEnraged&&p.guardianDuration>=Rules.SlamWarning(true),"35-percent HP enrage uses different tell duration");
  p.AdvanceTo(b,Rules.Move.Recovery);
  Assert(p.hp==80,"standing inside enrage slam takes expected damage");
  b.hp=0;b.death=.3f;p.Frame(b);Assert(!p.finished,"no clear before death completes");
  b.death=0;p.Frame(b);Assert(p.finished,"death completes encounter");
 }
 static void MissedChargeAndFallback(){
  var p=new Pass();p.SetupQuarryDuel();var b=p.quarryEnemies[0];
  b.hp=15;
  for(int i=0;i<3;i++){
   V pos=b.center-p.QuarryCenter; p.Place(new V(pos.x,0,-pos.z));
   p.AdvanceTo(b,Rules.Move.ChargeWarning);
   Assert(p.guardianPillar==-1,"charge down empty center misses supports");
   p.Place(new V(4,0,0));p.AdvanceTo(b,Rules.Move.Recovery);
   Assert(p.step==0&&p.hp==100,"missed charge doesn't damage off path");
   p.GuardianArmoredHit(b,2);Assert(p.guardianCracks==i,"non-finisher cannot chip armor");
   p.GuardianArmoredHit(b,3);Assert(p.guardianCracks==i+1,"finisher chips armor only during recovery");
  }
  Assert(p.step==1&&b.exposed,"three missed-charge finishers are alternate break path");
  p.AdvanceTo(b,Rules.Move.Wait);
  Assert(!b.exposed&&p.step==1&&!p.GuardianArmoredHit(b,1),"finisher route permanently breaks shell");
 }
 static void MovingContacts(){
  float cross=Rules.WaveEntry(2,0,-2,0,.7f,1.2f);
  Assert(cross>0&&cross<.5f,"crossing the full ring uses the first contact");
  Assert(Rules.WaveEntry(.1f,0,.2f,0,1,1.5f)<0,"behind the wave stays safe");
  Assert(Rules.WaveEntry(.1f,0,2,0,1,1.5f)>0,"exiting through the back edge contacts");
  Assert(Rules.WaveEntry(3.6f,0,3.5f,0,3,3.4f)<0,"wave stops at warning edge");
  var p=new Pass();p.SetupQuarryDuel();var b=p.quarryEnemies[0];
  b.hp=7;p.chainCooldown=10;p.Place(b.center-p.QuarryCenter+V.back*1.8f);
  p.previousPlayer=p.TrialPosition;p.AdvanceTo(b,Rules.Move.SlamWarning);
  p.Place(p.impactSite+V.back*2);p.AdvanceTo(b,Rules.Move.Shock);p.Frame(b,.18f);
  Assert(p.hp==100,"wave has not arrived");
  p.Place(p.impactSite+V.back*.6f);p.Frame(b,.08f);
  Assert(p.hp==80,"moving inward through expanding front between frames hits");
  p.immune=0;p.Place(p.impactSite+V.back*2);p.Frame(b,.05f);
  Assert(p.hp==80,"one wave cannot hit twice even without immunity");
  p=new Pass();p.SetupQuarryDuel();b=p.quarryEnemies[0];
  p.Place(b.center-p.QuarryCenter+V.back*5);p.AdvanceTo(b,Rules.Move.ChargeWarning);
  V start=b.center-p.QuarryCenter,locked=p.guardianDirection;
  p.Place(start+V.left*1.6f+V.back*.4f);p.AdvanceTo(b,Rules.Move.Charge);
  p.Place(start+V.right*1.6f+V.back*.4f);p.Frame(b,.10f);
  Assert(p.hp==82&&V.Dot(locked,-b.obj.forward)>.9999f,"charge detects a lateral crossing without retargeting");
  p.immune=0;p.Place(b.center-p.QuarryCenter);p.Frame(b);
  Assert(p.hp==82,"one charge impact even without immunity");
  foreach(bool harden in new[]{false,true}){
   p=new Pass();p.SetupQuarryDuel();b=p.quarryEnemies[0];
   V post=p.nodes[1].localPosition;
   V axis=Flat(post-(b.center-p.QuarryCenter)).normalized;
   p.Place(post+axis*.8f);p.AdvanceTo(b,Rules.Move.ChargeWarning);
   if(harden){b.hp=15;p.GuardianHealth(b);}
   p.AdvanceTo(b,Rules.Move.Recovery);
   Assert(p.hp==100&&p.nodes[0].gameObject.activeSelf,"support blocks charge damage behind it");
   Assert(p.nodes[1].gameObject.activeSelf!=harden&&b.exposed==harden,"shell state at physical contact governs pillar break");
  }
 }
 static void HitOnce(){
  var p=new Pass();p.SetupQuarryDuel();var b=p.quarryEnemies[0];
  p.Place(new V(0,0,-3.6f));
  p.AdvanceTo(b,Rules.Move.ChargeWarning);p.AdvanceTo(b,Rules.Move.Charge);
  p.AdvanceTo(b,Rules.Move.Recovery);
  Assert(p.hp==82,"charge can hit once across frames");
 }
 static void RockTests(){
  var p=new Pass(2);p.SetupQuarryRock();p.Place(new V(0,0,-3));
  p.QuarryRockTick(2.2f);V locked=p.rockTarget;
  Assert(p.rockWarn!=null&&p.rockTime>0,"rock tell is drawn before impact");
  p.page=1;p.QuarryRockTick(10);Assert(p.rockWarn!=null&&p.rockTime==Rules.RockWarning,"menu pauses tell rather than erasing it");
  p.page=0;p.Place(new V(3,0,-3));p.QuarryRockTick(.8f);
  Assert(p.rockDrop!=null&&p.hp==100,"visible rock falls before impact");p.QuarryRockTick(.3f);
  Assert(p.hp==100&&V.Distance(locked,p.rockTarget)==0&&p.rockWarn==null,"rock target locked and moving away avoids damage");
  p.QuarryRockTick(4.9f);p.QuarryRockTick(1.2f);Assert(p.hp==88,"standing in marker is punished");
 }
 static void MineHudTests(){
  foreach(var a in new (float w,float h,float left,float right,float top,float bottom)[]{(844,390,44,44,0,21),(667,375,0,0,0,0),(1280,720,0,0,0,0),(1024,768,0,0,0,0),(2400,1080,110,105,24,20)}){
   float scale=Math.Min((a.w-a.left-a.right)/1180,(a.h-a.top-a.bottom)/720);
   var l=new MineHudLayout((a.w-a.left-a.right)/scale,(a.h-a.top-a.bottom)/scale);
   var controls=new[]{l.Attack,l.Roll,l.Jump,l.TideSkill,l.Stick};
   for(int i=0;i<controls.Length;i++){
    var a1=controls[i];Assert(a1.x-a1.r>=0&&a1.x+a1.r<=l.width&&a1.y-a1.r>=0&&a1.y+a1.r<=l.height,"control circle lies inside safe area");
    Assert(a1.r*2*scale>=44,"mobile control diameter >=44 logical screen px");
    for(int j=i+1;j<controls.Length;j++){var b=controls[j];float dx=a1.x-b.x,dy=a1.y-b.y;Assert(dx*dx+dy*dy>(a1.r+b.r)*(a1.r+b.r),"touch circles do not overlap");}
   }
   foreach(var btn in new[]{l.Auto,l.Leave,l.Interact})Assert(btn.h*scale>=44&&btn.w*scale>=44,"touch button >=44 logical screen px");
   Assert(l.Hit(l.Attack.x,l.Attack.y)==MineHudLayout.Action.Attack,"attack circle dispatch");
   Assert(l.Hit(l.Roll.x,l.Roll.y)==MineHudLayout.Action.Roll,"roll circle dispatch");
   Assert(l.Hit(l.Jump.x,l.Jump.y)==MineHudLayout.Action.Jump,"jump circle dispatch");
   Assert(l.Hit(l.TideSkill.x,l.TideSkill.y)==MineHudLayout.Action.TideSkill&&l.BlocksWorld(l.TideSkill.x,l.TideSkill.y,false),"active skill dispatch blocks camera");
   Assert(l.Hit(l.Attack.x-l.Attack.r,l.Attack.y)==MineHudLayout.Action.Attack&&l.Hit(l.Attack.x-l.Attack.r-1,l.Attack.y)==MineHudLayout.Action.None,"exact circle boundary");
   Assert(l.CanMove(l.Stick.x,l.Stick.y,false),"joystick receives movement");
   Assert(!l.CanMove(l.Auto.x+10,l.Auto.y+10,false),"auto toggle cannot become joystick");
   Assert(!l.CanMove(l.Interact.x+10,l.Interact.y+10,true),"active interaction cannot become joystick");
   Assert(l.BlocksWorld(l.Attack.x,l.Attack.y,false)&&l.BlocksWorld(l.Roll.x,l.Roll.y,false)&&l.BlocksWorld(l.Jump.x,l.Jump.y,false),"action controls cannot become camera drag");
   Assert(l.BlocksWorld(l.Leave.x+10,l.Leave.y+10,false),"withdraw control blocked from camera");
   Assert(l.Status.x+l.Status.w<l.Heading.x&&l.Heading.x+l.Heading.w<l.Leave.x,"header, player HP and withdrawal do not overlap");
  }
 }
 static void BeastRates(){
  Assert(Rules.Stage(71,100)==1&&Rules.Stage(70,100)==2&&Rules.Stage(35,100)==2&&Rules.Stage(34,100)==3,"exact phase boundaries");
  Resources.NaturalEnabled=true;
  var p=new Pass();p.BuildMineRoute();p.naturalNav.LongRoute=true;
  foreach(int rate in new[]{15,30,60,120}){
   float dt=1f/rate;
   foreach(var move in new[]{Rules.Move.ChargeWarning,Rules.Move.SweepWarning,Rules.Move.Pounce,Rules.Move.SlamWarning}){
    p.quarryRoot=new Transform{position=p.QuarryCenter};p.hp=100;p.immune=0;
    p.SetupQuarryDuel();var m=p.quarryEnemies[0];m.maxHp=m.hp=54;
    Assert(m.bossRig!=null&&m.bossRig.quartz,"rate test requires real Quartz");
    float range=move==Rules.Move.ChargeWarning?5:move==Rules.Move.Pounce?3.4f:move==Rules.Move.SlamWarning?2.4f:1.85f;
    p.Place(m.center-p.QuarryCenter+V.back*range);
    p.previousPlayer=p.TrialPosition;
    if(move==Rules.Move.SlamWarning){m.hp=7;p.chainCooldown=10;}
    for(int i=0;i<rate*5&&p.guardianMove!=Rules.Move.Recovery;i++){
     p.Frame(m,dt);p.ResolveQuartzContact(dt);
     if(p.guardianMove==Rules.Move.Wait||p.guardianMove==move)Assert(p.hp==100,"no early damage "+move);
    }
    int expected=move==Rules.Move.ChargeWarning?82:move==Rules.Move.SlamWarning?80:85;
    Assert(p.guardianMove==Rules.Move.Recovery&&p.hp==expected,"one hit "+move+" at "+rate+" actual "+p.hp);
   }
  }
  Resources.NaturalEnabled=false;
  Console.WriteLine("PASS 15/30/60/120 Hz Quartz warning, contact, recovery");
 }
 public static void Main(string[] args){
  if(Array.IndexOf(args,"--beast")>=0){
   MineHudTests();ExpeditionTests();NaturalTests();NativeBeastContacts();BeastCombo();BeastRates();
   MovingContacts();PillarRoute();MissedChargeAndFallback();HitOnce();
   Console.WriteLine("PASS beast "+assertions+" assertions");return;
  }
  MineHudTests();Console.WriteLine("PASS mine touch geometry across five safe-area layouts");
  RouteTests();Console.WriteLine("PASS connected floor, gates, bend, optional cache, steam and walk-in stage progression");
  ExpeditionTests();Console.WriteLine("PASS crawler clock, amber impact, wedge trade, guardian armor and one-use kit");
  NaturalTests();Console.WriteLine("PASS actual mine binary asset import, bridge and right path, terrain heights, gates, hazard and guardian");
  BeastCombo();BossAssetsAndDwarf();Console.WriteLine("PASS original rig resource decode, contact curve, shield combo, dodge and rune slam");
  FountainTests();Console.WriteLine("PASS landmark native resource decode and missing-resource fallback");
  ImpactTests();WeaponTests();Console.WriteLine("PASS actual weapon damage progression, cost and cap");
  RulesTests();Console.WriteLine("PASS geometry, hit-shape, boundaries, timings and damage");
  // Exact fractional endpoint and swept full-body clearance at the final
  // gallery (including reverse toward its locked gate).
  Assert(Math.Abs(Rules.SafeTravel(.137f,t=>t<=.125f)-.125f)<.001f,"fractional endpoint must not tunnel");
  Assert(Rules.SafeTravel(3,t=>false)==0,"invalid body start cannot move");
  for(int angle=0;angle<360;angle+=5){
   double rad=angle*Math.PI/180;float dx=(float)Math.Cos(rad),dz=(float)Math.Sin(rad),radius=2.1f;
   bool Valid(float t){float x=dx*t,z=276.7f+dz*t;return z-radius>=270&&z+radius<=281&&Math.Abs(x)+radius<=6.3f;}
   float end=Rules.SafeTravel(8,Valid);
   Assert(Valid(end)&&end>=0&&end<=8,"full Quartz perimeter stops inside boss gallery");
   Assert(end==8||!Valid(end+.003f),"charge should use all available safe floor");
  }
  Console.WriteLine("PASS swept Quartz clearance, 72 directions including closed gate and fractional endpoint");
  Assert(Rules.QuartzBodyMetric(.08f,0)<1,"observed overlap must be inside body");
  Assert(!Rules.QuartzBodyStep(1.01f,.92f),"body must prevent incoming steps");
  Assert(Rules.QuartzBodyStep(.12f,.25f)&&!Rules.QuartzBodyStep(.25f,.12f),"existing overlap can escape, not deepen");
  Assert(Rules.QuartzBodyMetric(1.17f,0)>1&&Rules.QuartzBodyMetric(0,1.73f)>1,"measured body clearance");
  Assert(Rules.QuartzBodyMetric(0,2.12f)>1,"normal sword strike can stand outside body");
  PillarRoute();Console.WriteLine("PASS armor, locked charge, stagger, dodge-counter, enrage and clear");
  MissedChargeAndFallback(); Console.WriteLine("PASS missed charge / three-finisher alternate break");
  HitOnce();Console.WriteLine("PASS charge resolves player damage once");
  RockTests();Console.WriteLine("PASS target lock, pause, miss, and actual rock impact");
  Console.WriteLine(assertions+" assertions; headless encounter controller only, not Unity/WebGL playtest.");
 }
}
