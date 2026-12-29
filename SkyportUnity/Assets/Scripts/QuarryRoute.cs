using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using RouteRules=QuarryRouteRules;

public partial class Pass {
 static readonly V MineOrigin=new V(220,0,0);
 Transform mineRouteRoot,firstGate,secondGate,mineCache,mineSteamWarning,mineSteam;
 sealed class MineGateRise {public Transform gate;public V start;public float age,width;}
 readonly List<MineGateRise> mineGateRises=new();
 bool mineCacheUsed,mineSteamHit;
 float mineSteamClock;
 bool ContinuousMine=>InQuarry&&trial==0&&mineRouteRoot!=null;
 V MinePosition=>Flat(hero.position-MineOrigin);
 int depthHall;
 bool Below=>naturalMine&&naturalNav!=null&&naturalNav.LongRoute;
 V MineRoomCenter(int stage)=>Below&&(stage==3||depthHall>0)?MineOrigin+new V(0,0,stage==3?DeepCourse.Boss:DeepCourse.Centers[depthHall]):MineOrigin+new V(naturalMine?NaturalMineNav.CenterX(stage):RouteRules.CenterX(stage),0,naturalMine?NaturalMineNav.CenterZ(stage):RouteRules.CenterZ(stage));
 void BuildMineRoute(){
  mineRouteRoot=Node("旧采石场 · 连续矿井",transform,MineOrigin);
  depthHall=0;ResetExpedition();mineGateRises.Clear();
  mineCacheUsed=mineSteamHit=false;mineSteamClock=0;naturalMine=false;naturalNav=null;
  if(!TryBuildNaturalMine()){
  var f=new Form();
  var dirs=new[]{new Vector2Int(1,0),new Vector2Int(-1,0),new Vector2Int(0,1),new Vector2Int(0,-1)};
  for(int z=RouteRules.MinZ;z<=RouteRules.MaxZ;z++){
   for(int x=RouteRules.MinX;x<=RouteRules.MaxX;x++){
    if(!RouteRules.Floor(x,z))continue;
    bool bridge=z>=15&&z<=16&&x>=4&&x<=6;
    bool office=z>=12&&z<=15&&x>=7;
    bool deep=z>=40;
    int shade=(x*x+7*z*z+3*x*z)&3;
    Color floor=bridge?Hex(shade%2==0?0x956f4b:0x79583d):office?Hex(0x6c5341):deep?Hex(shade%2==0?0x465766:0x3d4b59):Hex(shade%2==0?0x505c67:0x45515d);
    f.Block(new V(x,-.10f,z),new V(1,.20f,1),floor);
    if(bridge){
     f.Block(new V(x,.025f,z-.42f),new V(1,.05f,.08f),Hex(0x433a35));
    }else if(shade==0){
     f.Block(new V(x-.27f,.006f,z+.16f),new V(.38f,.012f,.04f),Hex(0x323f4a),Quaternion.Euler(0,25+z%31,0));
    }
    foreach(var d in dirs){
     if(RouteRules.Floor(x+d.x,z+d.y))continue;
     V normal=new V(d.x,0,d.y),p=new V(x,0,z)+normal*.59f;
     // On the crossing, low rails show a chasm instead of wall.
     if(bridge&&d.x!=0){
      f.Block(p+V.up*.48f,new V(.15f,.96f,1),Hex(0x684935));
      f.Block(p+V.up*.92f,new V(.25f,.13f,1.04f),Hex(0xc28e5b));
      continue;
     }
     V footprint=d.x==0?new V(1.04f,1,.24f):new V(.24f,1,1.04f);
     float h=deep?3.4f:2.80f+(shade%2)*.33f;
     f.Block(p+V.up*h*.5f,new V(footprint.x,h,footprint.z),Hex(shade%2==0?0x323d48:0x394754));
     // Uneven slate strata sit just outside the collision line. The backing
     // remains solid, but rock silhouettes and facets break the tiled wall.
     float r=.65f+(shade%3)*.10f;
     V stone=p+normal*.27f+V.up*(.82f+shade*.12f);
     Color stoneColor=Hex(deep?(shade%2==0?0x465865:0x344653):(shade%2==0?0x4d5c65:0x394a55));
     f.RoundProp(stone,new V(d.x==0?r:.49f,1.03f+shade*.13f,d.x==0?.49f:r),stoneColor,8,.27f,Quaternion.Euler(0,shade*13-17,shade*6-9));
     V crown=p+normal*.27f+V.up*(h-.25f);
     f.RoundProp(crown,new V(d.x==0?.77f:.58f,.53f+shade*.12f,d.x==0?.58f:.77f),stoneColor,6,.27f,Quaternion.Euler(0,-shade*15,shade*7));
     if((z+2*x)%5==0){
      f.Block(p+V.up*.16f,new V(footprint.x+.16f,.32f,footprint.z+.16f),Hex(0x2b333d));
      if(d.x!=0){
       V lamp=p-normal*.21f+V.up*1.78f;
       f.PropPipe(lamp+V.down*.22f,lamp+V.up*.22f,.13f,.13f,Hex(0xffc36f),6);
       f.Block(lamp+V.up*.26f,new V(.32f,.09f,.33f),Hex(0x574b3c));
      }
     }
    }
   }
  }
  // A readable dark void beneath the narrow timber bridge.
  f.Block(new V(5,-.82f,15.5f),new V(10,.18f,3),Hex(0x173843));
  // Landmark arches, visually distinct silhouettes before each encounter.
  foreach(var a in new[]{new V(0,0,-5),new V(5,0,17),new V(-4,0,40)}){
   for(int sign=-1;sign<=1;sign+=2){
    f.Block(a+new V(sign*1.37f,1.4f,0),new V(.26f,2.8f,.42f),Hex(0x8e694b));
    f.Block(a+new V(sign*1.37f,2.05f,0),new V(.38f,.16f,.54f),Hex(0xd09e63));
   }
   f.Block(a+V.up*2.76f,new V(3.15f,.27f,.48f),Hex(0x8e694b));
  }
  // Broken-down wooden framing supports the narrow approach passages.
  foreach(var a in new[]{new V(0,0,-8),new V(0,0,7),new V(5,0,12),new V(5,0,30),new V(-4,0,37)}){
   for(int side=-1;side<=1;side+=2){
    f.Block(a+new V(side*1.42f,1.42f,0),new V(.22f,2.84f,.38f),Hex(0x745741));
    f.Beam(a+new V(side*1.39f,2.0f,0),a+new V(side*.83f,2.72f,0),.18f,Hex(0x97734d));
   }
   f.Block(a+V.up*2.81f,new V(3.1f,.28f,.43f),Hex(0x876648));
  }
  // Painted chevrons along the two bends orient players without a minimap.
  foreach(var waypoint in new[]{new V(0,0,-7),new V(0,0,7),new V(2,0,10),new V(5,0,12),new V(5,0,30),new V(0,0,33),new V(-4,0,37)}){
   V d=waypoint.z==10?V.right:waypoint.z==33?V.left:V.forward;
   V side=V.Cross(V.up,d);
   f.Beam(waypoint+V.up*.018f-side*.46f-d*.24f,waypoint+V.up*.018f+d*.27f,.055f,Hex(0xbf9b62));
   f.Beam(waypoint+V.up*.018f+side*.46f-d*.24f,waypoint+V.up*.018f+d*.27f,.055f,Hex(0xbf9b62));
  }
  // An old steam manifold makes the bridge a readable traversal obstacle.
  f.PropPipe(new V(3.65f,.24f,14.5f),new V(3.65f,.24f,16.35f),.19f,.19f,Hex(0x87674d),8);
  for(int i=0;i<3;i++)f.PropPipe(new V(3.65f+i*1.05f,.18f,15.5f),new V(3.65f+i*1.05f,.39f,15.5f),.17f,.23f,Hex(0x988369),8);
  // The abandoned scribe's office is a small optional detour.
  for(int i=0;i<2;i++)f.Block(new V(9.75f,.36f,13.5f+i),new V(.54f,.7f,.66f),Hex(0x9a6e43));
  f.Block(new V(8.2f,.36f,15),new V(.85f,.64f,.42f),Hex(0x7a533d));
  f.Finish("矿洞 · 路面、岩壁、木桥与岔路",mineRouteRoot,earth);
  // Preserve chamber props as route scenery across transitions.
  var oldRoot=quarryRoot;
  for(int i=1;i<=3;i++){
   quarryRoot=Node("第 "+i+" 区 · 固定场景",mineRouteRoot,MineRoomCenter(i)-MineOrigin);
   QuarryArt(i);
  }
  quarryRoot=oldRoot;
  }
  firstGate=naturalMine?MineGate(0,NaturalMineNav.GateOne+.12f,10):MineGate(0,5.45f);
  secondGate=naturalMine?MineGate(0,NaturalMineNav.GateTwo+.12f,10):MineGate(5,28.45f);
  mineCache=LoadNaturalMineProp("supply",mineRouteRoot);
  if(mineCache==null){
  var c=new Form();
  c.Block(new V(0,.34f,0),new V(.7f,.58f,.52f),Hex(0xb0804e));
  c.Block(new V(0,.65f,0),new V(.76f,.13f,.57f),Hex(0xe0b77b));
  c.Block(new V(0,.38f,-.28f),new V(.19f,.18f,.05f),Hex(0x63d5bc));
  mineCache=c.Finish("废弃矿工补给箱",mineRouteRoot,toon);
  }
  mineCache.localPosition=new V(MineCacheX,MineFloor(MineCacheX,MineCacheZ),MineCacheZ);
  var warn=new Form();
  warn.Block(V.zero,new V(2.7f,.035f,1.9f),Hex(0x9c4b38));
  for(int side=-1;side<=1;side+=2)warn.Block(new V(0,.02f,side*.92f),new V(2.7f,.04f,.07f),Hex(0xffc565));
  mineSteamWarning=warn.Finish("蒸汽喷发 · 危险区",mineRouteRoot,toon);
  float sx=naturalMine?NaturalMineNav.SteamX:5,sz=naturalMine?NaturalMineNav.SteamZ:15.65f;
  mineSteamWarning.localPosition=new V(sx,MineFloor(sx,sz)+.045f,sz);
  if(naturalMine)mineSteamWarning.localScale=new V(2.3f/2.7f,1,1.7f/1.9f);
  mineSteamWarning.gameObject.SetActive(false);
  var steam=new Form();
  for(int i=0;i<3;i++)steam.RoundProp(new V((i-1)*.85f,.82f,0),new V(.32f,.85f,.32f),Hex(0xb9dbe0),8,.22f);
  mineSteam=steam.Finish("蒸汽喷柱",mineRouteRoot,toon);
  mineSteam.localPosition=new V(sx,MineFloor(sx,sz),sz);mineSteam.gameObject.SetActive(false);
 }
 Transform MineGate(float x,float z,float width=3){
  // Native replacements retain the exact width, ground and route collision.
  string key=z>=DeepCourse.Start?null:Abs(width-10)<.01f?"gate-wide":Abs(width-2.4f)<.01f?"gate-west":Abs(width-4)<.01f?"gate-east":null;
  var native=key==null?null:LoadNaturalMineProp(key,mineRouteRoot);
  if(native!=null){native.localPosition=new V(x,MineFloor(x,z),z);Debug.Log("MINE_GATE_NATIVE_PASS "+key);return native;}
  var f=new Form();
  int bars=Max(7,CeilToInt(width/.42f));
  for(int i=0;i<bars;i++)f.Block(new V((i-(bars-1)*.5f)*width/bars,1.18f,0),new V(.10f,2.36f,.17f),Hex(0x61747a));
  f.Block(new V(0,.18f,0),new V(width,.18f,.18f),Hex(0x917452));
  f.Block(new V(0,2.17f,0),new V(width,.22f,.20f),Hex(0x917452));
  var t=f.Finish("矿道铁闸",mineRouteRoot,Below?oldOak:toon);t.localPosition=new V(x,MineFloor(x,z),z);return t;
 }
 // Route meshes are generated uniquely by Form.Finish; do not leak them on
 // repeated dungeon entries. Never call this on town/imported assets.
 void DestroyMineObject(Transform root){
  if(root==null)return;
  root.gameObject.SetActive(false);
  foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   if(skin.sharedMesh!=null){var mesh=skin.sharedMesh;skin.sharedMesh=null;Destroy(mesh);}
   foreach(var material in skin.sharedMaterials)if(material!=null)Destroy(material);
  }
  foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)){
   if(filter.sharedMesh==null)continue;
   var mesh=filter.sharedMesh;filter.sharedMesh=null;Destroy(mesh);
  }
  Destroy(root.gameObject);
 }
 void MineTravel(V delta){
  // Axis separation lets the player slide along rock edges; subdivision
  // prevents long root-motion or low-FPS steps jumping a gate or void.
  V p=hero.position-MineOrigin;
  float length=new V(delta.x,0,delta.z).magnitude;
  int n=Clamp(CeilToInt(length/.16f),1,128);
  V d=V.ClampMagnitude(Flat(delta),20)/n;
  bool clear=QuarryClear;
  Mob body=QuartzContactBoss();
  for(int i=0;i<n;i++){
   V nx=p+V.right*d.x;
   if(MineWalkable(nx.x,nx.z,clear)&&QuartzContactStep(body,p,nx))p.x=nx.x;
   V nz=p+V.forward*d.z;
   if(MineWalkable(nz.x,nz.z,clear)&&QuartzContactStep(body,p,nz))p.z=nz.z;
  }
  hero.position=MineOrigin+new V(p.x,MineFloor(p.x,p.z)+lift,p.z);
 }
 // Only the currently active native Quartz uses the measured contact body.
 Mob QuartzContactBoss(){
  if(!naturalMine||!QuarryDuel||quarryEnemies==null)return null;
  foreach(var m in quarryEnemies)if(m!=null&&m.hp>0&&m.bossRig!=null&&m.bossRig.quartz&&m.obj)return m;
  return null;
 }
 float QuartzContactMetric(Mob body,V local){
  V q=Flat(MineOrigin+local-body.center);
  V x=body.obj.rotation*V.right,z=body.obj.rotation*V.forward;
  return QuarryDuelRules.QuartzBodyMetric(V.Dot(q,x),V.Dot(q,z));
 }
 bool QuartzContactStep(Mob body,V before,V after)=>body==null||QuarryDuelRules.QuartzBodyStep(QuartzContactMetric(body,before),QuartzContactMetric(body,after));
 // A charging or turning boss can enter the player's footprint. Move the
 // player out with bounded world-safe steps, rather than teleporting or
 // changing damage. A wall/pillar can still block a candidate direction.
 void ResolveQuartzContact(float dt){
  Mob body=QuartzContactBoss();if(body==null||dt<=0)return;
  V p=hero.position-MineOrigin;float metric=QuartzContactMetric(body,p);if(metric>=1f)return;
  V dir=Flat(MineOrigin+p-body.center);if(dir.sqrMagnitude<.001f)dir=body.obj.rotation*V.right;
  dir=dir.normalized;float travel=Min(.14f,dt*6f);
  V best=p;float score=metric;
  for(int i=0;i<16;i++){
   V next=p+Quaternion.AngleAxis(i*22.5f,V.up)*dir*travel;
   float candidate=QuartzContactMetric(body,next);
   if(candidate<=score+.00001f||!MineWalkable(next.x,next.z,QuarryClear))continue;
   if(!MineWalkable((next.x+p.x)*.5f,(next.z+p.z)*.5f,QuarryClear))continue;
   best=next;score=candidate;
  }
  if(score>metric)hero.position=MineOrigin+new V(best.x,MineFloor(best.x,best.z)+lift,best.z);
 }
 bool MineWalkable(float x,float z,bool clear){
  if(Below&&quarryStage==2){
   if(depthHall>0&&DepthBlocked(x,z))return false;
   if(depthHall>0&&z<=(depthHall==1?DeepCourse.Start:DeepCourse.Gates[depthHall-1]))return false;
   if(depthHall>0&&!clear&&z>DeepCourse.Gates[depthHall]-.42f)return false;
  }
  if(naturalMine&&quarryStage==2){
   if(OnMineSpan(x,z))return true;
   if(!clear&&x<0&&z>5.28f&&z<5.85f)return false;
   if(ForkPending&&x>0&&z>2.36f&&z<2.8f)return false;
  }
  if(naturalMine?!naturalNav.Walkable(x,z,quarryStage,clear||depthHall>0):!RouteRules.Walkable(x,z,quarryStage,clear))return false;
  if(quarryStage==3&&nodes!=null)foreach(var pillar in nodes){
   if(pillar==null||!pillar.gameObject.activeSelf)continue;
   V p=pillar.position-MineOrigin;
   if(QuarryDuelRules.Disk(x,z,p.x,p.z,.74f))return false;
  }
  return true;
 }
 bool MineGateClosed(Transform gate)=>gate!=null&&gate.gameObject.activeSelf&&!mineGateRises.Exists(r=>r.gate==gate);
 void OpenMineGate(Transform gate){
  if(!MineGateClosed(gate))return;
  // Fallback maps keep the existing immediate visibility behavior; only
  // native gate geometry lifts. Navigation always uses QuarryClear, not mesh.
  if(!naturalMine||!gate.name.StartsWith("Native mine gate",System.StringComparison.Ordinal)){gate.gameObject.SetActive(false);return;}
  var rise=new MineGateRise{gate=gate,start=gate.localPosition,width=gate.name.EndsWith("wide")?10:gate.name.EndsWith("west")?2.4f:4};
  mineGateRises.Add(rise);Debug.Log("MINE_GATE_LIFT_START "+gate.name);
 }
 void TickMineGateRises(float dt){
  for(int i=mineGateRises.Count-1;i>=0;i--){
   var r=mineGateRises[i];if(r.gate==null||!r.gate.gameObject.activeSelf){mineGateRises.RemoveAt(i);continue;}
   r.age+=Clamp(dt,0,.08f);
   // The physical route unlocks immediately. If a player is already crossing,
   // raise the visible bottom edge beyond head height without delaying them.
   if(Abs(MinePosition.z-r.start.z)<.60f&&Abs(MinePosition.x-r.start.x)<r.width*.5f+.2f)r.age=Max(r.age,.19f);
   float u=Clamp01(r.age/.52f);float inv=1-u;float y=3.2f*(1-inv*inv*inv);
   r.gate.localPosition=r.start+V.up*y;
   if(u>=1){r.gate.gameObject.SetActive(false);mineGateRises.RemoveAt(i);Debug.Log("MINE_GATE_LIFT_END "+r.gate.name);}
  }
 }
 void MineRouteTick(float dt){
  if(Below&&quarryStage==2&&MinePosition.z>=DeepCourse.Start){TickMineGateRises(dt);DepthTick(dt);return;}
  if(quarryStage==1&&hp>0)TrackCrawlerPair(dt);
  bool clear=QuarryClear;
  if(quarryStage==1&&clear&&MineGateClosed(firstGate)){OpenMineGate(firstGate);Talk("矿道铁闸升起 · 沿矿轨向深处探索");}
  if(quarryStage==2&&clear&&MineGateClosed(secondGate)){if(westRail!=null)OpenMineGate(westRail);OpenMineGate(secondGate);Talk("第二道铁闸升起 · 前往深井");}
  TickMineGateRises(dt);
  if(MineForwardStage(quarryStage,clear,MinePosition.z)!=quarryStage)QuarryAdvance();
  MineBridgeTick(dt);
 }
 void MineBridgeTick(float dt){
  // The cycle starts when approaching. It pauses outside this area and
  // never follows the player; the displayed rectangle is the exact hit region.
  bool near=naturalMine?!bridgeDown&&quarryStage==2&&MinePosition.z>=.8f&&MinePosition.z<=9.0f:quarryStage==1&&QuarryClear&&MinePosition.z>=10&&MinePosition.z<=17.5f;
  if(!near){mineSteamWarning.gameObject.SetActive(false);mineSteam.gameObject.SetActive(false);return;}
  float before=mineSteamClock;
  mineSteamClock=Repeat(mineSteamClock+dt,5f);
  if(mineSteamClock<before)mineSteamHit=false;
  bool warn=mineSteamClock>=1.5f&&mineSteamClock<2.6f;
  bool hotNow=mineSteamClock>=2.6f&&mineSteamClock<3.7f;
  mineSteamWarning.gameObject.SetActive(warn||hotNow);
  mineSteam.gameObject.SetActive(hotNow);
  if(hotNow){
   mineSteam.localScale=new V(1,.7f+.3f*Sin((mineSteamClock-2.6f)*PI/1.1f),1);
   V p=MinePosition;
   if(!mineSteamHit&&(naturalMine?NaturalMineNav.SteamHit(p.x,p.z):RouteRules.SteamHit(p.x,p.z))){
    mineSteamHit=true;
    if(immune<=0&&!DodgeWindow&&!Flying)Injure(false,10);
   }
  }
 }
 bool MineCacheNear=>ContinuousMine&&!mineCacheUsed&&(naturalMine?NaturalMineNav.AtCache(MinePosition.x,MinePosition.z):RouteRules.AtCache(MinePosition.x,MinePosition.z));
 void MineCacheUse(){
  if(!MineCacheNear)return;
  if(hp>=100){Talk("矿工补给 · 生命充足，可以稍后回来");return;}
  hp=Min(100,hp+20);mineCacheUsed=true;
  if(mineCache!=null)mineCache.gameObject.SetActive(false);
  Talk("矿工的补给 · 生命恢复 20");
 }
 float pursuitView,mineBossCameraYaw,mineBossCameraGoal,mineBossCameraNext,mineBossManualUntil;
 static readonly float[] mineBossCameraAngles={0,-25,25,-48,48,-68,68};
 float MineCameraDistance(V back,float limit){
  for(float t=.3f;t<=limit;t+=.25f){
   V p=MinePosition+back*t;
   if(Below&&p.z>=144&&p.z<230&&Abs(p.x)<15)continue;
   if(naturalMine&&Below&&quarryStage==3&&!QuarryClear&&p.z<MineThirdEntry+.32f)return Max(.18f,t-.22f);
   // The walkable floor alone is wider than the authored rock at eye height.
   // In the upper mine keep an inward camera margin and never force a minimum
   // lens distance through a nearby wall; the view/control yaw is unchanged.
   bool upper=naturalMine&&p.z<DeepCourse.Start;
   if(naturalMine?!OnMineSpan(p.x,p.z)&&!naturalNav.Surface(p.x,p.z,upper?.80f:.05f):!RouteRules.FloorAt(p.x,p.z))
    return upper?Max(.35f,t-.35f):Max(1.45f,t-.2f);
  }
  return limit;
 }
 float MineBossCameraScore(V back,V toBoss,float angle){
  float d=MineCameraDistance(back,5.65f);
  // A body in the hero-to-camera corridor can cover the player even when
  // the eye is technically outside its mesh. Score that corridor, not HP.
  float along=V.Dot(back,toBoss),segment=Clamp(along,0,d);
  float clearance=(toBoss-back*segment).magnitude;
  float overlap=along>.15f?1-SmoothStep(0,1,Clamp01(clearance/1.4f)):0;
  float tooNear=1-Clamp01((toBoss-back*d).magnitude/2.0f);
  float lateral=Abs(V.Dot(V.Cross(V.up,back),toBoss));
  return d-6.5f*overlap-3f*tooNear+.40f*Min(lateral,2.4f)-Abs(angle)*.023f;
 }
 void MineCamera(){
  if(naturalMine)SetMineBackdrop(true);
  V focus=hero.position+V.up*.88f,back=View*V.back;
  // Existing pursuit shoulder move is kept. Assist never changes View,
  // attack direction or input; deliberate manual orbit takes priority.
  bool chase=naturalMine&&(SpinPursuit||spinJump&&Flying);
  pursuitView=MoveTowards(pursuitView,chase?1:0,Time.deltaTime*(chase?2.45f:3.2f));
  float arc=SmoothStep(0,1,pursuitView);
  back=Quaternion.AngleAxis(27*arc,V.up)*back;
  bool manual=lookFinger>=0||Input.GetMouseButton(1)||Input.GetKey(KeyCode.Q)||Input.GetKey(KeyCode.E)||Input.GetKeyDown(KeyCode.R)||cameraPinchedThisFrame;
  if(manual)mineBossManualUntil=Time.unscaledTime+1.25f;
  Mob boss=null;
  if(naturalMine&&quarryStage==3&&QuarryDuel&&quarryEnemies!=null)
   foreach(var m in quarryEnemies)if(m!=null&&m.hp>0&&m.maxHp>5&&m.obj){boss=m;break;}
  V toBoss=boss==null?V.zero:Flat(boss.center-hero.position);
  bool assist=boss!=null&&toBoss.sqrMagnitude<36&&Time.unscaledTime>=mineBossManualUntil&&!chase;
  if(!assist){mineBossCameraGoal=0;mineBossCameraNext=0;}
  else if(Time.unscaledTime>=mineBossCameraNext){
   mineBossCameraNext=Time.unscaledTime+.17f;
   float normal=MineBossCameraScore(back,toBoss,0);
   float best=MineBossCameraScore(Quaternion.AngleAxis(mineBossCameraGoal,V.up)*back,toBoss,mineBossCameraGoal);
   float goal=mineBossCameraGoal;
   foreach(float angle in mineBossCameraAngles){
    float score=MineBossCameraScore(Quaternion.AngleAxis(angle,V.up)*back,toBoss,angle);
    if(score>best+.35f){best=score;goal=angle;}
   }
   // Avoid swinging the camera just to gain a fraction of a metre.
   mineBossCameraGoal=best>normal+.65f?goal:0;
  }
  mineBossCameraYaw=MoveTowards(mineBossCameraYaw,mineBossCameraGoal,Time.unscaledDeltaTime*(manual?300:125));
  back=Quaternion.AngleAxis(mineBossCameraYaw,V.up)*back;
  float distance=MineCameraDistance(back,boss!=null&&(!Below||assist)?5.65f:4.8f);
  // The jump must not pull the eye into the low timber ceiling.
  float jumpLift=naturalMine?Mathf.Max(0,lift):0f;
  V eyeFocus=focus-V.up*(jumpLift*.88f);
  focus-=V.up*(jumpLift*.62f);
  float h=naturalMine?(distance<2.6f?1.85f:boss!=null&&(!Below||assist)?1.75f:1.45f):(distance<2.6f?2.65f:2.5f);float pitch=CameraGestureRules.ConfinedPitch(cameraPitch);
  h=Clamp(h+Tan(pitch*Deg2Rad)*distance,.42f,naturalMine?1.85f:3.3f);
  if(naturalMine&&MinePosition.z<DeepCourse.Start&&distance<2.75f)h=Min(h,1.12f);
  V eye=eyeFocus+back*distance;
  if(Below&&MinePosition.z>DeepCourse.Start){
   float z=eye.z-MineOrigin.z;
   if(z>=144&&z<230){
    // See the next bend over the parapet without changing control yaw.
    h=Clamp(h+1.18f,2.1f,3.35f);
   }else if(z>=DeepCourse.Start){
    float margin=DeepCourse.Width(z)-.83f;
    eye.x=MineOrigin.x+Clamp(eye.x-MineOrigin.x,-margin,margin);
    if(z>279.7f)eye.z=MineOrigin.z+279.7f;
    if(quarryStage==3&&!QuarryClear)eye.z=Max(eye.z,MineOrigin.z+MineThirdEntry+.32f);
    if(z>=230){
     float opening=SmoothStep(0,1,(MinePosition.z-256)/9)*(1-SmoothStep(0,1,(MinePosition.z-272)/4));
     h=Clamp(h+.95f-1.33f*opening,.83f,3.1f);
     focus+=V.up*(.38f*opening);
    }
   }
  }
  cam.transform.position=eye+V.up*h;
  V aim=focus+View*V.forward*(.52f*arc)-V.up*(pitch*.017f);
  if(assist)aim+=V.ClampMagnitude(toBoss*.24f,.85f)+V.up*.1f;
  cam.transform.LookAt(aim);
 }
 string MineRouteHint(){
  if(depthHall>0)return DepthHint();
  if(quarryStage<3)return ExpeditionHint();
  return QuarryClear?"守卫已击败 · 结算返回":"深井 · 击破矿晶巨兽";
 }
}
