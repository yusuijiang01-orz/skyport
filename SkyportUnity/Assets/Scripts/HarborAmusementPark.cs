using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 // The park connects physically to the east side of the existing bridge.
 const float ParkGateZ=-20f, ParkWest=48.0f,ParkEast=85f,ParkSouth=-28f,ParkNorth=42f;
 const float WheelWest=33,WheelSouth=15,WheelNorth=27;
 static bool WheelPier(float x,float z)=>x>=WheelWest&&x<=ParkWest&&z>=WheelSouth&&z<=WheelNorth;
 static bool ParkSurface(float x,float z)=>WheelPier(x,z)|| (x>=ParkWest&&x<=ParkEast&&z>=ParkSouth&&z<=ParkNorth)||
  (x>=47.55f&&x<ParkWest&&Abs(z-ParkGateZ)<2.5f);
 static float ParkHeight(float x,float z)=>CapitalOrigin.y+ParkHill(x,z);
 static bool ParkWalkable(float x,float z){
  if(!ParkSurface(x,z))return false;
  if(x<ParkWest+.28f&&Abs(z-ParkGateZ)>2.15f){
   if(x<WheelWest+.32f||z<WheelSouth+.32f||z>WheelNorth-.32f)return false;
  }
  if(x>ParkEast-.30f||z<ParkSouth+.30f||z>ParkNorth-.30f)return false;
  // Track station is separate from the pedestrian platform; the rail support
  // feet and the other attraction footprints are kept outside walk lanes.
  if(x>54.64f&&x<57.7f&&z< -8.0f)return false;
  for(int i=0;i<parkFeet.Count;i++)if((new V(x,0,z)-parkFeet[i]).sqrMagnitude<.45f*.45f)return false;
  return !OtherParkObstacle(x,z);
 }
 bool InPark=>hero&&!InQuarry&&!CapitalExploring&&!FerryAloft&&ParkSurface(hero.position.x,hero.position.z);
 readonly V coasterBoard=new V(53.7f,0,-21.5f);
 Transform parkRoot,coasterRoot;
 Material parkPaint,parkMetal,parkWood,parkSnow,parkPaving,parkHouseMat,parkFoliage,parkEmissive;
 Material ParkFinish(float metal,float smooth,float grain,float fill){var m=new Material(Resources.Load<Shader>("ParkFinish"));m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Grain",grain);m.SetFloat("_Fill",fill);return m;}
 Transform[] coasterCars,coasterRestraints;
 static readonly System.Collections.Generic.List<V> parkFeet=new();
 float parkLastRumble;
 HarborCoasterPath coasterTrack;
 HarborCoasterMotion coasterMotion;
 bool CoasterRiding=>coasterMotion!=null;
 bool coasterFirst=true,coasterReduced,coasterStarted,parkNear,parkLoading;
 float coasterWait,coasterYaw,coasterPitch,coasterSavedYaw,coasterSavedPitch,coasterSavedFov;
 Quaternion coasterSavedRotation;
 Renderer[] coasterHideRenderers;
 bool[] coasterHideStates;
 bool[] carouselRenderOff;
 int coasterFinger=-1;
 AudioSource coasterWind,coasterClick;
 AudioClip coasterWindClip,coasterClackClip,latchClip,airBrakeClip;
 AudioSource rideMechanism;
 int lastCoasterJoint;
 Rect ParkBoardButton=>new Rect(W/2-168,Ht-210,336,68);
 bool ParkCanBoard=>parkNear&&InPark&&!ParkRiding&&page==0&&!inspect&&Ready&&lift<.02f&&!FishingActive&&!bucketMenu&&!PrologueActive&&hp>0&&Flat(hero.position-coasterBoard).sqrMagnitude<2.35f*2.35f;
 bool ParkHit(Vector2 p)=>ParkCanBoard&&ParkBoardButton.Contains(p)||OtherParkHit(p);
 void BuildPark(){
  parkRoot=Node("Starwish amusement harbor",transform,V.zero);parkPaint=ParkFinish(.12f,.68f,.025f,.38f);parkMetal=ParkFinish(.62f,.72f,.04f,.34f);parkWood=ParkFinish(.025f,.33f,.08f,.43f);parkSnow=ParkFinish(0,.30f,.055f,.28f);
  parkPaving=ParkFinish(.015f,.27f,.045f,.28f);parkPaving.mainTexture=Resources.Load<Texture2D>("stone_floor");parkPaving.SetFloat("_WorldScale",.35f);
  parkHouseMat=ParkFinish(.005f,.21f,.045f,.34f);parkHouseMat.mainTexture=Resources.Load<Texture2D>("wooden_planks");parkHouseMat.SetFloat("_WorldScale",.55f);parkHouseMat.SetFloat("_House",1);
  parkFoliage=ParkFinish(0,.12f,.07f,.27f);parkEmissive=ParkFinish(.02f,.38f,.02f,1.35f);
  if(!LowMemoryBoot){CreateParkCoaster();CreateOtherAttractions();parkNear=true;}
  parkRoot.gameObject.SetActive(false);
  if(LowMemoryBoot)Debug.Log("PARK_DEFERRED_BOOT");
 }
 // Delay visual generation until nearby. The deck and bridge use the same
 // coordinate system, and movement never loads another scene.
 void ParkProximity(){
  if(!hero||parkRoot==null)return;
  var p=hero.position;
  bool close=ParkRiding||!InQuarry&&!CapitalExploring&&(p.x-54)*(p.x-54)+(p.z+12)*(p.z+12)<62*62;
  if(close&&!parkNear&&!parkLoading&&(!LowMemoryBoot||InPark||p.x>=28f&&!PrologueActive)){
   if(LowMemoryBoot)StartCoroutine(BuildParkInStages());else{CreateParkCoaster();CreateOtherAttractions();parkNear=true;}
  }
  bool show=close&&parkNear;
  if(parkRoot.gameObject.activeSelf!=show)parkRoot.gameObject.SetActive(show);
 }
 // Keep the heaviest procedural meshes out of the first WebKit frame. The
 // navigable pier is defined analytically; its support collision list is ready
 // before the player reaches the rides. Each attraction gets a separate frame.
 IEnumerator BuildParkInStages(){
  parkLoading=true;
  yield return null;
  CreateParkCoaster();yield return null;
  CreateCarousel();yield return null;
  CreateDropTower();yield return null;
  CreateWheel();yield return null;
  CreateChristmasHouse();yield return null;
  CreateParkGarden();
  // These park meshes are never deformed at the vertex level; the animated
  // seats, toy train and props use transforms. Free their duplicate CPU data.
  int sealedMeshes=0;foreach(var filter in parkRoot.GetComponentsInChildren<MeshFilter>(true)){
   var mesh=filter.sharedMesh;if(mesh&&mesh.isReadable){mesh.UploadMeshData(true);sealedMeshes++;}
  }
  parkNear=true;parkLoading=false;
  Debug.Log("PARK_STAGED_READY gpuOnlyMeshes="+sealedMeshes);
 }
 void CreateParkCoaster(){
  parkFeet.Clear();float h=CapitalOrigin.y;
  Color stone=Hex(0xcdbda8),wood=Hex(0x8e664c),dark=Hex(0x243b45),golden=Hex(0xe4ad59),
   creamStone=Hex(0xdfc9a5),red=Hex(0xb93837),green=Hex(0x278c84),steel=Hex(0xc0ced3);
  var deck=new Form();
  // Stone seawall, wooden boardwalk access and alternating stone pavers.
  deck.Block(new V((ParkWest+ParkEast)*.5f,h-1.4f,(ParkSouth+ParkNorth)*.5f),new V(ParkEast-ParkWest,2.8f,ParkNorth-ParkSouth),stone);
  deck.Block(new V(48,h-.12f,ParkGateZ),new V(1.5f,.24f,4.5f),wood);
  for(int z=-27;z<42;z++)for(int x=49;x<85;x++){
   bool lane=x<53||x>80||Abs(z+20)<2||Abs(z-15)<2;
   deck.Block(new V(x+.5f,h+.014f,z+.5f),new V(.985f,.035f,.985f),lane?creamStone*(.93f+.04f*((x+z+81)%4)):Hex(0xd1c0a6)*(.9f+.04f*((x*3+z+81)%4)));
  }
  void Rail(V a,V b){
   deck.Beam(a+V.up*.88f,b+V.up*.88f,.12f,dark);
   deck.Beam(a+V.up*.42f,b+V.up*.42f,.08f,wood);
   int n=CeilToInt(V.Distance(a,b)/2.4f);
   for(int i=0;i<=n;i++){V p=V.Lerp(a,b,i/(float)n);deck.Block(p+V.up*.5f,new V(.16f,1,.16f),dark);deck.RoundProp(p+V.up*1.07f,V.one*.13f,golden,8);}
  }
  Rail(new V(ParkWest,h,ParkSouth),new V(ParkWest,h,ParkGateZ-2.5f));
  Rail(new V(ParkWest,h,ParkGateZ+2.5f),new V(ParkWest,h,WheelSouth));
  Rail(new V(ParkWest,h,WheelNorth),new V(ParkWest,h,ParkNorth));
  // Independent observation pier, flush with the promenade over the whole opening.
  float mx=(WheelWest+ParkWest)*.5f;
  deck.Block(new V(mx,h-.27f,wheelCenter.z),new V(ParkWest-WheelWest,.48f,WheelNorth-WheelSouth),dark);
  for(int i=0;i<40;i++)
   deck.Block(new V(mx,h-.02f,WheelSouth+(i+.5f)*.3f),new V(ParkWest-WheelWest,.062f,.293f),wood*(.89f+.045f*(i%4)));
  Rail(new V(WheelWest,h,WheelSouth),new V(WheelWest,h,WheelNorth));
  foreach(float z in new[]{WheelNorth,WheelSouth}){
   Rail(new V(WheelWest,h,z),new V(ParkWest,h,z));
   for(int i=0;i<5;i++){
    V post=new V(WheelWest+.35f+i*3.55f,h,z+Sign(wheelCenter.z-z)*.32f);
    deck.PropPipe(post-V.up*3.4f,post,.26f,.22f,dark,12);
    deck.PropPipe(post-V.up*.42f,post-V.up*.24f,.265f,.265f,golden,12);
   }
  }
  Rail(new V(ParkWest,h,ParkSouth),new V(54.7f,h,ParkSouth));
  Rail(new V(57.4f,h,ParkSouth),new V(ParkEast,h,ParkSouth));
  Rail(new V(ParkEast,h,ParkSouth),new V(ParkEast,h,ParkNorth));
  Rail(new V(ParkEast,h,ParkNorth),new V(ParkWest,h,ParkNorth));
  deck.Finish("Amusement pier masonry and paving",parkRoot,parkPaving);
  var architecture=new Form();var bulbs=new Form();
  // Carved timber entrance and lit finials, real ticket booths, station canopy.
  foreach(int s in new[]{-1,1}){
   V p=new V(50.1f,h,ParkGateZ+s*2.15f);
   architecture.PropPipe(p,p+V.up*4.35f,.22f,.15f,red,14);
   architecture.Block(p+V.up*.22f,new V(.62f,.45f,.62f),stone);
   architecture.RoundProp(p+V.up*4.48f,V.one*.33f,golden,12);
  }
  for(int i=0;i<24;i++){
   float a=PI*i/24,b=PI*(i+1)/24;
   V Q(float t)=>new V(50.1f,h+3.65f+2.14f*Sin(t),ParkGateZ+2.14f*Cos(t));
   architecture.Beam(Q(a),Q(b),.22f,golden);
   bulbs.RoundProp(Q(a)+V.left*.17f,V.one*.08f,Hex(0xffdf85),8);
  }
  // Boarding deck is on the west side of the front car; the train floor aligns
  // with the raised planks. No decorative mesh masks the rail contact.
  architecture.Block(new V(54.2f,h-.04f,-21.8f),new V(2.7f,.10f,12.2f),wood);
  architecture.Block(new V(53.6f,h+.07f,-21.5f),new V(2.6f,.14f,4.0f),creamStone);
  foreach(float z in new[]{-27f,-23f,-19f,-15f})foreach(float x in new[]{53f,58f}){
   architecture.PropPipe(new V(x,h,z),new V(x,h+4.0f,z),.14f,.12f,dark,12);
   architecture.RoundProp(new V(x,h+4.04f,z),V.one*.18f,golden,10);
  }
  for(int i=0;i<16;i++){
   float z=-28+i*.93f;
   architecture.Block(new V(55.4f,h+4.07f,z),new V(5.9f,.16f,.93f),i%2==0?red:creamStone);
   bulbs.RoundProp(new V(52.5f,h+3.90f,z),V.one*.08f,Hex(0xffcc70),8);
  }
  architecture.Block(new V(51.8f,h+1.9f,-25.4f),new V(1.35f,2.6f,1.65f),green);
  architecture.Block(new V(51.8f,h+3.25f,-25.4f),new V(1.8f,.18f,2.1f),golden);
  architecture.Finish("Starwish gate and roller coaster station",parkRoot,parkWood);
  bulbs.Finish("Park festoon lamps",parkRoot,lamps);
  coasterRoot=Node("Windrunner railway",parkRoot,V.zero);
  coasterTrack=new HarborCoasterPath(h);
  var rails=new Form();var supports=new Form();var ties=new Form();
  var path=coasterTrack;
  var center=path.Point(path.Pivot);
  float left=path.Pivot-7,right=path.Pivot+7;
  // Reuse profile vertices so a long coastal run stays inexpensive.
  void Run(float start,float end){
   int steps=CeilToInt((end-start)/.57f);
   for(int i=0;i<=steps;i++){
    float d=Lerp(start,end,i/(float)steps);
    V p=path.Point(d);Quaternion q=path.Frame(d);
    for(int side=-1;side<=1;side+=2){
     int ring=rails.pts.Count;
     for(int j=0;j<8;j++){
      float a=PI*.25f*j;
      rails.Add(p+q*new V(side*.57f+.071f*Cos(a),.071f*Sin(a),0),steel);
     }
     if(i>0)for(int j=0;j<8;j++){
      int u=ring+j,v=ring+(j+1)%8;
      rails.Join(u-16,v-16,v,u);
     }
    }
   }
  }
  Run(0,left);Run(right,path.Takeoff);Run(path.Landing,path.Length);
  for(float d=0;d<path.Length;d+=.9f){
   if(path.MovingRail(d)||path.Flying(d))continue;
   var p=path.Point(d);var rot=path.Frame(d);
   ties.Block(p-rot*V.up*.306f,new V(1.38f,.095f,.17f),dark,rot);
   foreach(int side in new[]{-1,1})ties.Beam(p+rot*new V(.34f*side,-.29f,0),p+rot*new V(.516f*side,-.047f,0),.062f,brushed);
   if(path.Chain(d))ties.Block(p-rot*V.up*.18f,new V(.19f,.11f,.55f),golden,rot);
  }
  var rocker=new Form();
  foreach(int sign in new[]{-1,1}){
   rocker.PropPipe(new V(-7,0,sign*.57f),new V(7,0,sign*.57f),.071f,.071f,steel,12);
   rocker.Beam(new V(-7,-.47f,sign*.58f),new V(7,-.47f,sign*.58f),.24f,red,.34f);
   rocker.PropPipe(new V(0,0,sign*.64f),new V(0,0,sign*1.32f),.24f,.24f,golden,16);
   V top=center+V.forward*(sign*1.28f);
   for(int leg=-1;leg<=1;leg+=2){
    V foot=new V(top.x+leg*4,h-1.6f,top.z+sign*3);
    supports.PropPipe(foot,top,.55f,.28f,dark,10);
    for(int j=1;j<9;j++){
     float u=j*.1f;
     V a=V.Lerp(foot,top,u),b=V.Lerp(foot,top,u+.1f);
     if(leg==1)supports.Beam(a,new V(2*top.x-b.x,b.y,b.z),.17f,red);
     else supports.Beam(a,new V(a.x,a.y,2*center.z-a.z),.17f,golden);
    }
   }
   supports.PropPipe(top,top+V.forward*sign*.25f,.58f,.52f,red,20);
  }
  for(int j=-8;j<=8;j++)rocker.Block(new V(j*.81f,-.31f,0),new V(.18f,.13f,1.46f),golden);
  coasterBridge=rocker.Finish("Summit balance rail",coasterRoot,parkMetal);
  coasterBridge.position=center;
  BuildBalanceDrive(coasterBridge);
  void Support(float d,bool lip=false){
   V p=path.Point(d);if(p.y<h+2.6f)return;
   V side=path.Frame(d)*V.right;
   V a=p+side*.67f-path.Frame(d)*V.up*.395f,b=p-side*.67f-path.Frame(d)*V.up*.395f;
   bool pier=ParkSurface(p.x,p.z);
   float floor=pier?h+.15f:h-1.7f;
   V feetA=new V(a.x,floor,a.z)+Flat(side).normalized*.48f;
   V feetB=new V(b.x,floor,b.z)-Flat(side).normalized*.48f;
   supports.PropPipe(feetA,a,.19f,.105f,dark,8);supports.PropPipe(feetB,b,.19f,.105f,dark,8);
   supports.Beam(a,b,.17f,golden);
   if(pier){parkFeet.Add(Flat(feetA));parkFeet.Add(Flat(feetB));}
   supports.Block(feetA-V.up*.10f,new V(.65f,.28f,.65f),stone);
   supports.Block(feetB-V.up*.10f,new V(.65f,.28f,.65f),stone);
   for(float y=floor+2;y<p.y-1.1f;y+=4.6f){
    float k=(y-floor)/(p.y-floor);
    supports.Beam(V.Lerp(feetA,a,k),V.Lerp(feetB,b,Min(1,k+3.6f/(p.y-floor))),.11f,dark);
   }
   if(!lip)return;
   // Paired striped beacons mark the actual rail ends, outside the swept car.
   foreach(int sign in new[]{-1,1}){
    V post=p+side*sign*1.78f;
    supports.Beam(p-V.up*.39f,post-V.up*.39f,.20f,golden);
    for(int j=0;j<7;j++)supports.PropPipe(post+V.up*(j*.36f-.39f),post+V.up*((j+1)*.36f-.39f),.099f,.099f,j%2==0?red:creamStone,10);
    supports.RoundProp(post+V.up*2.3f,V.one*.19f,golden,12);
   }
  }
  for(float d=4;d<path.Length;d+=8.4f){
   V high=path.Point(d);bool crossing=false;
   // Span the cottage and its porch instead of planting columns in the walls.
   if(Flat(high-houseCenter).sqrMagnitude<6.7f*6.7f)continue;
   for(float other=0;other<path.Length;other+=1.2f){
    V low=path.Point(other);
    if(low.y<high.y-4&&Flat(low-high).sqrMagnitude<12.25f){crossing=true;break;}
   }
   if(crossing)continue;
   if(Abs(d-path.Pivot)<9||d>=path.Takeoff-4&&d<=path.Landing+4)continue;
   Support(d);
  }
  float spanStart=path.CottageSpanStart,spanEnd=path.CottageSpanEnd;
  Support(spanStart);Support(spanEnd);
  for(int i=0;i<16;i++){
   float d=Lerp(spanStart,spanEnd,i/16f),e=Lerp(spanStart,spanEnd,(i+1)/16f);
   V Joint(float at,float depth)=>path.Point(at)-path.Frame(at)*V.up*depth;
   supports.Beam(Joint(d,1.07f),Joint(e,1.07f),.154f,dark);
   supports.Beam(Joint(d,i%2==0?.33f:1.07f),Joint(e,i%2==0?1.07f:.33f),.102f,golden);
  }
  Support(left-.35f);Support(right+.35f);Support(path.Takeoff,true);Support(path.Landing,true);
  rails.Finish("Seamless paired steel rails",coasterRoot,parkMetal);
  ties.Finish("Cross ties and lift chain",coasterRoot,parkMetal);
  supports.Finish("Braced steel supports",coasterRoot,parkMetal);
  BuildWindrunner();
 }
 Transform coasterBridge;
 readonly Transform[] coasterHeads=new Transform[CoachCount*2];
 readonly Quaternion[] coasterRest=new Quaternion[CoachCount*2];
 void SeatCoasterGuest(int i,int lane){
  int slot=i*2+(lane>0?1:0);
  var car=Node("Guest seat",coasterCars[i],new V(lane*RowOffset,SeatRise,0));
  if(!CapitalImportedActor.TryCreate(car,slot,out var guest))return;
  guest.UseHarborLighting(true);guest.DressForDock(lane==1);guest.SetMotion(false,0,0);
  var bones=guest.GetComponentsInChildren<Transform>(true);
  Transform Bone(string key)=>System.Array.Find(bones,b=>b.name==key);
  Transform hip=Bone("pelvis");
  V axis=Bone("thigh_r").position-Bone("thigh_l").position;
  guest.transform.rotation=Quaternion.FromToRotation(Flat(axis).normalized,car.right)*guest.transform.rotation;
  guest.transform.position+=car.TransformPoint(new V(0,.80f,-.17f))-hip.position;
  foreach(int side in new[]{-1,1}){
   string suffix=side<0?"_l":"_r";
   SolveGaleLimb(Bone("thigh"+suffix),Bone("calf"+suffix),Bone("foot"+suffix),car.TransformPoint(new V(side*.19f,.51f,.43f)),car.forward);
   SolveGaleLimb(Bone("upperarm"+suffix),Bone("lowerarm"+suffix),Bone("hand"+suffix),car.TransformPoint(new V(side*.25f,1f,.224f)),-car.up);
  }
  coasterHeads[slot]=Bone("neck_01");coasterRest[slot]=coasterHeads[slot].localRotation;
 }
 void SetCoasterCars(float distance,float speed){
  float tilt=coasterMotion?.Tilt??0;
  coasterBridge.localRotation=Quaternion.AngleAxis(tilt,V.forward);
  PoseBalanceDrive(tilt,coasterMotion?.Pumps??0);
  for(int i=0;i<coasterCars.Length;i++){
   float s=distance-i*2.2f;
   V p=coasterTrack.Point(s);Quaternion rot=coasterTrack.Frame(s);
   if(tilt!=0){
    V pivot=coasterBridge.position;
    p=pivot+coasterBridge.rotation*(p-pivot);rot=coasterBridge.rotation*rot;
   }
   coasterCars[i].SetPositionAndRotation(p,rot);
   if(i>0){
    var link=drawbars[i-1];
    V start=coasterCars[i].TransformPoint(new V(0,.405f,.78f));
    V end=coasterCars[i-1].TransformPoint(new V(0,.405f,-.78f));
    link.SetPositionAndRotation(start,Quaternion.LookRotation(end-start,rot*V.up));
    link.localScale=new V(1,1,V.Distance(start,end));
   }
   for(int slot=i*2;slot<i*2+2;slot++)if(coasterHeads[slot]){
    var neck=coasterHeads[slot];neck.localRotation=coasterRest[slot];
    float nod=Clamp(speed*.24f*Sin(s*.45f)+tilt*.4f,-10,10);
    neck.rotation=Quaternion.AngleAxis(nod,rot*V.right)*Quaternion.AngleAxis(12*Sin(s*.105f+slot*3),rot*V.up)*neck.rotation;
   }
  }
 }
 // Camera choices belong to the ride itself. Capture uses the same live controls.
 bool coasterDirector,directorCab;
 Quaternion trainHeading;
 bool hasHeading;
 int lastPumpBeat;
 float pumpMiss;
 float pumpFlash;
 Rect PumpButton=>new Rect(W/2-140,Ht-104,280,76);
 void CycleRideView(){
  if(!CoasterRiding){ToggleCoasterView();return;}
  // Cinematic -> front seat -> chase -> cinematic.
  bool wasDirector=coasterDirector;
  coasterDirector=!wasDirector&&!coasterFirst;
  directorCab=false;
  coasterFirst=wasDirector;
  coasterYaw=coasterPitch=0;coasterFinger=-1;
  CoasterVisibility();
 }
 void PumpBridge(){
  if(!CoasterRiding||!coasterMotion.Rocking)return;
  if(!coasterMotion.Pump()){
   if(pumpFlash<=0&&coasterMotion.RockTime<5.7f&&lastPumpBeat!=coasterMotion.NextBeat)pumpMiss=.31f;
   return;
  }
  lastPumpBeat=coasterMotion.NextBeat;pumpMiss=0;
  pumpFlash=.46f;
  coasterClick.pitch=1.04f+.18f*coasterMotion.Pumps;
  coasterClick.PlayOneShot(coasterClackClip,.56f);
  if(!coasterReduced)FishBuzz(2);
 }
 void BalanceHud(){
  var m=coasterMotion;
  bool launch=m.RockTime>3*HarborCoasterMotion.Beat+HarborCoasterMotion.Window;
  string label=launch?(m.Pumps==3?"满力弹射":"准备俯冲"):pumpFlash>0?"蓄力成功":pumpMiss>0?"瞄准中间的金区":m.CanPump?"现在按下":"光点进金区时蓄力";
  float x=W/2;
  Box(new Rect(x-193,93,386,82),night,12);
  Text(label+"   "+m.Pumps+" / 3",x-193,117,20,cream,true,386);
  Box(new Rect(x-166,143,332,9),enamel,4);
  for(int i=0;i<3;i++)Box(new Rect(x-53+i*37,163,32,5),i<m.Pumps?brass:enamel,2);
  if(launch){
   Box(new Rect(x-166,143,332*m.Pumps/3f,9),brass,4);
   return;
  }
  float r=155*Sin(PI*HarborCoasterMotion.Window/HarborCoasterMotion.Beat);
  Box(new Rect(x-r,141,r*2,13),brass,5);
  float u=155*Sin(PI*Max(.9f,m.RockTime)/HarborCoasterMotion.Beat);
  Box(new Rect(x+u-9,138,18,19),cream,9);
  // Charge on touch-down rather than release. The indicated beat remains
  // valid for the exact same simulation frame on touch, mouse and keyboard.
  Rect pad=PumpButton;
  bool ready=m.CanPump||pumpFlash>.2f;
  Box(pad,ready?brass:night,14);
  Text(Handheld?"蓄力":"空格  蓄力",pad.x,pad.center.y,24,ready?night:cream,true,pad.width);
 }
 void RideCamera(Transform seat,V eye,V tremor,float dt){
  var m=coasterMotion;
  float s=m.Distance,speed=Clamp01(m.Speed/24),power=coasterReduced?0:1;
  var input=Quaternion.Euler(coasterPitch,coasterYaw,0);
  // One cut into the descent, then a trackside pass over the gap. The
  // rider is hidden only during the inside shot, even in cinematic mode.
  bool cab=coasterDirector&&!m.Rocking&&s>coasterTrack.Stop&&s<coasterTrack.Takeoff-13;
  if(directorCab!=cab){directorCab=cab;CoasterVisibility();}
  if(coasterFirst||cab){
   // Look a little into a bend without cancelling the rail's roll or a manual glance.
   V ahead=Quaternion.Inverse(seat.rotation)*coasterTrack.Tangent(s+speed*4);
   float turn=m.Rocking?0:Clamp(Atan2(ahead.x,ahead.z)*Rad2Deg,-24,24)*.32f;
   float lean=m.Rocking?0:Clamp(-ahead.y*11,-6,6);
   float load=Clamp(m.Acceleration*.005f,-.047f,.047f)*power;
   if(cab)lean+=7*(1-speed);
   cam.fieldOfView=69+power*speed*9;
   cam.transform.SetPositionAndRotation(eye+tremor-seat.forward*load,
     seat.rotation*Quaternion.Euler(lean*power,turn*power,0)*input);
   return;
  }
  V mid=(coasterCars[1].position+coasterCars[2].position)*.5f;
  V rail=coasterTrack.Point(s+2)-coasterTrack.Point(s-8);
  var tangent=Quaternion.LookRotation(Flat(rail).normalized,V.up);
  trainHeading=!hasHeading||dt<=0?tangent:Quaternion.Slerp(trainHeading,tangent,1-Exp(-dt*9));
  hasHeading=true;
  var heading=trainHeading;
  V focus=mid+V.up*1.05f;
  V arm;
  float fov;
  if(!coasterDirector){
   // Follow from off the rear bogie so the train and the next bend share the frame.
   V back=coasterTrack.Point(s-12.7f)-mid;
   arm=back+heading*new V(-2.85f,3.12f+speed*.65f,0);
   focus+=heading*V.forward*2.12f;
   arm-=heading*V.forward*2.12f;
   fov=56+7*speed*power;
  }else{
   float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
   float summit=coasterTrack.Stop;
   float gap=coasterTrack.Takeoff;
   if(m.Rocking||s<=summit){
    // Drift from the prow to a broadside view of the fulcrum, level with the horizon.
    float climb=Ease(0,coasterTrack.LiftEnd,s);
    float swing=Ease(0,8.14f,m.RockTime);
    float exitStation=Ease(12,27,s);
    float angle=Lerp(5,Lerp(42,68,climb),exitStation)+swing*51;
    float radius=Lerp(8.2f,11.7f,climb)+2.5f*Sin(swing*PI);
    arm=heading*Quaternion.Euler(0,angle,0)*new V(0,Lerp(.46f,1.91f,exitStation)+climb*1.31f+swing*1.83f,radius);
    fov=43+climb*3;
   }else if(s<coasterTrack.Landing+14){
    // A slower travelling camera lets the whole train overtake it in the air.
    float u=Ease(gap-13,coasterTrack.Landing+14,s);
    arm=new V(Lerp(11,-10,u),3.1f+3.1f*Sin(PI*u),-16);
    fov=42;
   }else{
    float a=Ease(coasterTrack.Landing+14,coasterTrack.BrakeStart,s);
    float dock=Ease(coasterTrack.Length-108,coasterTrack.Length-36,s);
    float angle=Lerp(121+59*Sin(a*PI*5),46,dock);
    float radius=Lerp(11.3f+1.6f*Cos(a*PI*6),8.6f,dock);
    arm=heading*Quaternion.Euler(0,angle,0)*new V(0,Lerp(4.3f+1.83f*Sin(a*PI*7),2.32f,dock),radius);
    fov=48+speed*5*power;
   }
  }
  var rig=Quaternion.LookRotation(-arm,V.up);
  V orbitArm=rig*Quaternion.Euler(-coasterPitch,coasterYaw,0)*V.back*arm.magnitude;
  V lens=focus+orbitArm;
  lens.y=Max(lens.y,CapitalOrigin.y+1.7f);
  cam.fieldOfView=fov;
  cam.transform.SetPositionAndRotation(lens,Quaternion.LookRotation(focus-lens,V.up));
 }
 void ToggleCoasterView(){
  if(!ParkRiding)return;
  coasterDirector=directorCab=false;coasterFirst=!coasterFirst;CoasterVisibility();
 }
 void CoasterVisibility(){
  if(coasterHideRenderers==null)return;
  // Leave the skinned renderers bound when the carousel camera passes inside the
  // rider. Restore each previous override even when dismounting in first person.
  if(otherRide==ParkRide.Carousel&&carouselRenderOff==null){
   carouselRenderOff=new bool[coasterHideRenderers.Length];
   for(int i=0;i<carouselRenderOff.Length;i++)carouselRenderOff[i]=coasterHideRenderers[i].forceRenderingOff;
  }
  if(carouselRenderOff!=null){
   for(int i=0;i<carouselRenderOff.Length;i++)if(coasterHideRenderers[i])
    coasterHideRenderers[i].forceRenderingOff=carouselRenderOff[i]||coasterFirst;
   if(otherRide!=ParkRide.Carousel)carouselRenderOff=null;
   return;
  }
  for(int i=0;i<coasterHideRenderers.Length;i++)if(coasterHideRenderers[i])
   coasterHideRenderers[i].enabled=coasterHideStates[i]&&!coasterFirst&&!directorCab;
 }
 bool BoardCoaster(){
  if(!ParkCanBoard||coasterCars==null)return false;
  Halt();lift=0;drag=touchHeld=false;stick=Vector2.zero;moveFinger=attackFinger=lookFinger=hotbarFinger=-1;
  jumpRequest=rollRequest=attackRequest=0;ResetCameraPinch();Play(Act.Idle,0);
  coasterSavedYaw=orbit;coasterSavedPitch=cameraPitch;coasterSavedFov=cam.fieldOfView;coasterSavedRotation=hero.rotation;
  // Persist a valid station checkpoint before the rider leaves the ground.
  hero.position=At(coasterBoard.x,coasterBoard.z);Persist();
  directorCab=hasHeading=false;pumpMiss=0;lastPumpBeat=0;
  coasterMotion=new HarborCoasterMotion(coasterTrack);coasterDirector=true;coasterFirst=false;pumpFlash=0;coasterYaw=coasterPitch=0;coasterWait=1.5f;coasterStarted=false;coasterFinger=-1;
  coasterHideRenderers=hero.GetComponentsInChildren<Renderer>(true);
  coasterHideStates=new bool[coasterHideRenderers.Length];
  for(int i=0;i<coasterHideRenderers.Length;i++)coasterHideStates[i]=coasterHideRenderers[i].enabled;
  CoasterVisibility();PrepareCoasterSound();lastCoasterJoint=-1;cam.fieldOfView=69;coasterWind.Play();
  CoasterSeat(0);return true;
 }
 void CoasterSeat(float dt){
  ParkSeat(frontBucket,0,coasterMotion.Speed,coasterMotion.Distance,dt);
 }
 void ParkSeat(Transform car,float seatY,float v,float travel,float dt=0){
  V Seat(V p)=>car.TransformPoint(p+V.up*seatY);
  bool carousel=otherRide==ParkRide.Carousel;
  hero.SetPositionAndRotation(Seat(new V(0,.04f,0)),car.rotation);
  // BoardOther seeds the manual graph at age zero. The carousel has a fixed
  // seat pose, so a camera change must not resample standing idle over the IK.
  if(!carousel||otherAge==0)Sample(0,1);
  if(galeHip){
   float brace=0;
   if(otherRide==ParkRide.Drop){
    float braking=Clamp01((otherAge-TowerEntry)/TowerBrakeTime);
    brace=.046f*SmoothStep(0,1,(otherAge-TowerRelease)*1.7f)*(1-braking)-.052f*Sin(braking*PI);
   }
   galeHip.position=Seat(new V(0,.76f+brace,-.18f));
   SolveGaleLimb(galeThighL,galeShinL,galeFootL,Seat(new V(-.21f,.38f,.46f)),car.forward);
   SolveGaleLimb(galeThighR,galeShinR,galeFootR,Seat(new V(.21f,.38f,.46f)),car.forward);
   // Hand bones sit at the wrist, just behind and above the palm on the grip.
   V wrist=carousel?CarouselGrip(1)+new V(-.005f,.020f,-.047f):CoasterRiding?new V(.234f,1.012f,.159f):new V(.31f,1.03f,.43f);
   if(otherRide==ParkRide.Drop){
    V grip=car.InverseTransformPoint(towerBars[0].TransformPoint(new V(.31f,-.34f,.664f)));
    wrist=V.Lerp(new V(.29f,.91f,.16f),grip,SmoothStep(0,1,(otherAge-.32f)/.64f));
   }
   SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,Seat(new V(-wrist.x,wrist.y,wrist.z)),-car.up);
   SolveGaleLimb(galeUpper,galeFore,galeHand,Seat(wrist),-car.up);
  }
  var look=car.rotation*Quaternion.Euler(coasterPitch,coasterYaw,0);

  float j=coasterReduced?0:Min(.028f,.003f+v*.0009f);
  V tremor=car.up*j*Sin(travel*2*PI/.90f)+car.right*j*.38f*Sin(travel*4.3f);
  var eye=Seat(carousel?new V(0,1.46f,-.055f):new V(0,1.34f,.02f));
  if(CoasterRiding&&!coasterReduced){
   float s=coasterMotion.Distance;
   float impact=Exp(-Max(0,s-coasterTrack.Landing)*.37f);
   if(coasterTrack.Flying(s))tremor=V.zero;
   else if(s>=coasterTrack.Landing)tremor+=car.up*(.068f*impact*Sin((s-coasterTrack.Landing)*1.9f));
   else if(coasterTrack.Chain(s))tremor+=car.forward*.014f*Sin(s*2*PI/.62f);
   else tremor+=car.right*.016f*Sin(s*3.8f)*Abs(coasterTrack.Bank(s))/52;
  }
  if(otherRide==ParkRide.Wheel){WheelCamera(eye);return;}
  if(CoasterRiding){RideCamera(car,eye,tremor,dt);return;}
  if(otherRide==ParkRide.Drop){TowerCamera(car,eye,tremor);return;}
  if(coasterFirst){cam.transform.SetPositionAndRotation(eye+tremor,look);}
  else if(carousel){
   // Orbit the space between the rider and the prow. Local -X is outside the ride.
   V focus=Seat(new V(0,1.0f,.35f));
   cam.transform.position=focus+look*new V(-2.16f,.97f,2.45f)+tremor;
   cam.transform.LookAt(focus);
  }else{V pos=eye-look*V.forward*3.4f+car.up*1.10f;cam.transform.SetPositionAndRotation(pos+tremor,look);cam.transform.LookAt(eye+car.forward*.18f);}
 }
 float RideYaw(float angle)=>otherRide==ParkRide.Wheel?Repeat(angle+180,360)-180:Clamp(angle,-160,160);
 void CoasterInput(){
  if(Input.GetKeyDown(KeyCode.V))CycleRideView();
  if(Input.GetKeyDown(KeyCode.Space)){
   if(CoasterRiding)PumpBridge();
   else if(otherRide==ParkRide.Drop)ToggleTowerGaze();
   else if(otherRide==ParkRide.Wheel)PauseWheel();
  }
  if(Input.GetKeyDown(KeyCode.Escape)){LeaveParkRide();return;}
  bool swing=CoasterRiding&&coasterMotion.Rocking;
  if(Input.touchCount==0){
   Vector2 pointer=MapTouch(Input.mousePosition);
   if(swing&&Input.GetMouseButtonDown(0)&&PumpButton.Contains(pointer))PumpBridge();
   if(Input.GetMouseButton(1)||Input.GetMouseButton(0)&&pointer.y>105&&pointer.y<Ht-110){
    coasterYaw=RideYaw(coasterYaw+Input.GetAxis("Mouse X")*4);
    coasterPitch=Clamp(coasterPitch-Input.GetAxis("Mouse Y")*4,-65,65);
   }
   coasterFinger=-1;
  }else{
   bool active=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);var q=MapTouch(t.position);
    if(swing&&t.phase==TouchPhase.Began&&PumpButton.Contains(q)){PumpBridge();continue;}
    if(t.phase==TouchPhase.Began&&coasterFinger<0&&q.y>105&&q.y<Ht-110)coasterFinger=t.fingerId;
    if(t.fingerId!=coasterFinger)continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){coasterFinger=-1;continue;}
    active=true;
    if(t.phase==TouchPhase.Moved){coasterYaw=RideYaw(coasterYaw+t.deltaPosition.x/scale*.23f);coasterPitch=Clamp(coasterPitch-t.deltaPosition.y/scale*.20f,-65,65);}
   }
   if(!active)coasterFinger=-1;
  }
 }
 void CoasterTick(float dt){
  pumpMiss=Max(0,pumpMiss-dt);pumpFlash=Max(0,pumpFlash-dt);CoasterInput();if(!CoasterRiding)return;
  coasterWait-=dt;foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.Euler(-67*Clamp01(coasterWait/1.5f),0,0);
  if(coasterWait<=0){
   if(!coasterStarted)rideMechanism.PlayOneShot(latchClip,.55f);
   bool rocking=coasterMotion.Rocking;
   float previous=coasterMotion.Distance;
   coasterStarted=true;coasterMotion.Advance(dt);
   if(rocking!=coasterMotion.Rocking){
    rideMechanism.PlayOneShot(latchClip,.7f);
    if(rocking)rideMechanism.PlayOneShot(airBrakeClip,.37f+.11f*coasterMotion.Pumps);
    if(!coasterReduced)FishBuzz(2);
   }
   if(previous<coasterTrack.Landing&&coasterMotion.Distance>=coasterTrack.Landing)
    rideMechanism.PlayOneShot(latchClip,.58f);
  }
  SetCoasterCars(coasterMotion.Distance,coasterMotion.Speed);
  CoasterSeat(dt);
  float speed=coasterMotion.Speed;
  coasterWind.volume=coasterReduced?.03f:Clamp01(speed/25)*.17f;
  coasterWind.pitch=.72f+speed*.032f;
  float s=coasterMotion.Distance;
  bool chain=coasterTrack.Chain(s),flight=coasterTrack.Flying(s);
  int joint=FloorToInt(s/(chain?.62f:1.8f));
  if(!flight&&joint!=lastCoasterJoint&&speed>1.5f){lastCoasterJoint=joint;coasterClick.pitch=.76f+speed*.017f;coasterClick.PlayOneShot(coasterClackClip,.13f);}
  if(!coasterReduced&&!flight&&speed>1){
   bool impact=s>=coasterTrack.Landing&&s<coasterTrack.Landing+4;
   bool fast=speed>12&&(Abs(coasterMotion.Acceleration)>3.5f||Abs(coasterTrack.Bank(s))>30);
   if(Time.unscaledTime-parkLastRumble>(impact?.4f:chain?4:1.6f)&&(chain||fast||impact)){
    parkLastRumble=Time.unscaledTime;FishBuzz(chain?1:2);
   }
  }
  if(coasterMotion.Complete)LeaveCoaster();
 }
 void LeaveCoaster(){
  if(!CoasterRiding)return;
  coasterDirector=directorCab=false;coasterMotion=null;rideMechanism.Stop();coasterWind.Stop();coasterClick.Stop();foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.Euler(-67,0,0);
  coasterFirst=false;CoasterVisibility();coasterHideRenderers=null;coasterHideStates=null;
  SetCoasterCars(0,0);
  hero.SetPositionAndRotation(At(coasterBoard.x,coasterBoard.z),coasterSavedRotation);
  orbit=coasterSavedYaw;cameraPitch=coasterSavedPitch;cam.fieldOfView=coasterSavedFov;
  coasterFinger=-1;lift=0;velocity=V.zero;Play(Act.Idle,0);Sample(0,1);ResetCameraPinch();Follow();Persist();
 }
 void PrepareCoasterSound(){
  if(coasterWind)return;
  // Original procedural wind and rail-clack effects, no imported music.
  const int hz=22050;var noise=new System.Random(7714);
  var wind=new float[hz*2];float n=0;
  for(int i=0;i<wind.Length;i++){n=.92f*n+.08f*((float)noise.NextDouble()*2-1);wind[i]=n*.5f;}
  for(int i=0;i<512;i++){float t=i/512f;wind[i]*=t;wind[wind.Length-1-i]*=t;}
  coasterWindClip=AudioClip.Create("Original ride wind",wind.Length,1,hz,false);coasterWindClip.SetData(wind,0);
  var clack=new float[hz/12];
  for(int i=0;i<clack.Length;i++){float t=i/(float)hz;clack[i]=Exp(-54*t)*(.25f*Sin(t*2*PI*370)+.16f*((float)noise.NextDouble()*2-1));}
  coasterClackClip=AudioClip.Create("Original rail joint",clack.Length,1,hz,false);coasterClackClip.SetData(clack,0);
  coasterWind=gameObject.AddComponent<AudioSource>();coasterWind.playOnAwake=false;coasterWind.loop=true;coasterWind.clip=coasterWindClip;coasterWind.volume=0;
  coasterClick=gameObject.AddComponent<AudioSource>();coasterClick.playOnAwake=false;
  // Independent of wheel pitch. Two ratchet impacts, then the pressure dump.
  rideMechanism=gameObject.AddComponent<AudioSource>();rideMechanism.playOnAwake=false;
  AudioClip Effect(string name,float duration,System.Func<float,float> sample){
   var data=new float[CeilToInt(hz*duration)];
   for(int i=0;i<data.Length;i++)data[i]=sample(i/(float)hz)*Clamp01((data.Length-i)/240f);
   var clip=AudioClip.Create(name,data.Length,1,hz,false);clip.SetData(data,0);return clip;
  }
  float StrikePlate(float t){
   if(t<0)return 0;
   float grit=(float)noise.NextDouble()*2-1;
   return .41f*Exp(-21*t)*Sin(t*2*PI*(104-63*t))+.24f*Exp(-29*t)*Sin(t*2*PI*668)+grit*.31f*Exp(-83*t);
  }
  latchClip=Effect("Steel pawl",.45f,t=>StrikePlate(t)*.71f+StrikePlate(t-.095f));
  float low=0,body=0;
  airBrakeClip=Effect("Pressure relief",1.22f,t=>{
   float white=(float)noise.NextDouble()*2-1;
   low=Lerp(low,white,.055f);body=Lerp(body,white,.47f);
   return ((body-low)*.44f+low*.63f)*SmoothStep(0,1,t/.045f)*Exp(-3.2f*t);
  });
 }
 void ParkHud(){
  if(turningLatch)return;
  if(!InParkHouse)Box(new Rect(W/2-191,70,382,51),night,20);
  if(!InParkHouse)Text("星愿欢乐港",W/2-191,95,24,cream,true,382);
  BridgeControls();
  if(ParkCanBoard&&PortAction(ParkBoardButton,Handheld?"乘坐过山车":"F  乘坐过山车"))BoardCoaster();else OtherParkHud();
 }
 void CoasterHud(){
  Box(new Rect(W/2-208,22,416,60),night,8);
  string viewName=coasterDirector?"电影视角":coasterFirst?"第一人称":"第三人称";
  string stateText=!coasterStarted?"正在锁定压杆":coasterMotion.Rocking?"塔顶跷跷板":
   coasterTrack.Flying(coasterMotion.Distance)?"飞跃海面":RoundToInt(coasterMotion.Speed*3.6f)+" km/h";
  Text(viewName+"  ·  "+stateText,W/2-208,51,22,cream,true,416);
  Box(new Rect(W/2-180,73,360,3),enamel,1);Box(new Rect(W/2-180,73,360*Clamp01(coasterMotion.Distance/coasterTrack.Length),3),brass,1);
  if(coasterMotion.Rocking)BalanceHud();
  string next=coasterDirector?"第一人称":coasterFirst?"第三人称":"电影视角";
  if(PortAction(new Rect(W-208,Ht-86,194,65),(Handheld?"":"V  ")+next))CycleRideView();
  if(PortAction(new Rect(16,Ht-86,178,65),"返回站台"))LeaveCoaster();
  if(CoasterRiding&&PortAction(new Rect(W-208,14,194,64),coasterReduced?"轻震动":"减少震动"))coasterReduced=!coasterReduced;
 }
 #if UNITY_STANDALONE && DEVELOPMENT_BUILD && !UNITY_EDITOR
 void ParkEvidence(string name){
  string folder=System.Environment.GetEnvironmentVariable("SKYPORT_PARK_QA_OUT");if(string.IsNullOrEmpty(folder))return;
  bool video=name.StartsWith("winter-");
  if(video)folder=System.IO.Path.Combine(folder,"Reel");
  System.IO.Directory.CreateDirectory(folder);
  var old=cam.targetTexture;var prev=RenderTexture.active;
  var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
  try{cam.targetTexture=target;cam.Render();RenderTexture.active=target;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+(video?".jpg":".png")),video?tex.EncodeToJPG(94):tex.EncodeToPNG());Destroy(tex);
  }finally{cam.targetTexture=old;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(target);}
 }
 void CheckCarouselPose(Transform seat,string stage){
  if(!galeHip||!galeFootL||!galeFootR||!galeHand||!galeLeftHand)throw new System.Exception("carousel rider bones missing");
  V Local(Transform bone)=>seat.InverseTransformPoint(bone.position);
  V hip=Local(galeHip),left=Local(galeFootL),right=Local(galeFootR);
  V handL=Local(galeLeftHand),handR=Local(galeHand);
  float reach=Min(handL.z,handR.z);
  string hands=$"handL={handL.ToString("F3")} handR={handR.ToString("F3")}";
  if(V.Distance(hip,new V(0,.76f,-.18f))>.025f||Min(left.z,right.z)<.15f||reach<.12f)
   throw new System.Exception($"carousel pose {stage} hip={hip} feet={left},{right} reach={reach} {hands}");
  for(int i=0;i<coasterHideRenderers.Length;i++){
   var r=coasterHideRenderers[i];
   if(r&&(r.forceRenderingOff!=(carouselRenderOff[i]||coasterFirst)||r.enabled!=coasterHideStates[i]))
    throw new System.Exception("carousel visibility "+stage+" "+r.name);
  }
  Debug.Log($"PARK_CAROUSEL_POSE_PASS {stage} frame={Time.frameCount} hip={hip} feet={left},{right} reach={reach} {hands}");
 }
 IEnumerator ParkNativeChecks(){
   ParkProximity();if(!parkNear){CreateParkCoaster();parkNear=true;}
   hero.position=At(coasterBoard.x,coasterBoard.z);ParkProximity();
   if(!ParkCanBoard||!ParkWalkable(coasterBoard.x,coasterBoard.z)||!Free(47.65f,ParkGateZ)||!Free(48.4f,ParkGateZ))throw new System.Exception("Park access");
   const float gridStep=.25f;
   int nx=RoundToInt((ParkEast-WheelWest)/gridStep)+1,nz=279;var seen=new bool[nx*nz];var queue=new System.Collections.Generic.Queue<int>();
   int Cell(V v)=>Clamp(RoundToInt((v.x-WheelWest)/gridStep),0,nx-1)+Clamp(RoundToInt((v.z-ParkSouth)/gridStep),0,nz-1)*nx;
   int origin=Cell(new V(48.35f,0,ParkGateZ));seen[origin]=true;queue.Enqueue(origin);
   while(queue.Count>0){int n=queue.Dequeue();int cx=n%nx,cz=n/nx;
    foreach(var d in new[]{new Vector2Int(-1,0),new Vector2Int(1,0),new Vector2Int(0,-1),new Vector2Int(0,1)}){
     int x=cx+d.x,z=cz+d.y;if(x<0||x>=nx||z<0||z>=nz)continue;int k=x+z*nx;
     if(seen[k]||!Free(WheelWest+x*gridStep,ParkSouth+z*gridStep))continue;
     seen[k]=true;queue.Enqueue(k);
    }
   }
   foreach(V p in new[]{coasterBoard,carouselBoard,dropBoard,wheelBoard,new V(75,0,-1)})if(!seen[Cell(p)])throw new System.Exception("unreachable park venue "+p);
   // Swept volume of the wheel (including cabins and its axle) vs the full train path.
   float wheelGap=float.PositiveInfinity;
   for(float d=0;d<coasterTrack.Length;d+=.25f){
    V p=coasterTrack.Point(d)-wheelCenter-V.up*(CapitalOrigin.y+WheelAxle);
    float lateral=Max(0,Abs(p.x)-4.9f);
    float radial=Max(0,new Vector2(p.y,p.z).magnitude-WheelRadius-2.2f);
    wheelGap=Min(wheelGap,Sqrt(lateral*lateral+radial*radial)-2.6f);
   }
   if(wheelGap<6)throw new System.Exception("Wheel and rail clearance "+wheelGap);
   Debug.Log("PARK_WHEEL_CLEARANCE_PASS margin="+wheelGap);
   foreach(var foot in parkFeet)if(Flat(foot-houseCenter).sqrMagnitude<5.4f*5.4f)
    throw new System.Exception("Foot on cottage hill "+foot);
   int tris=0,verts=0;var meshes=parkRoot.GetComponentsInChildren<MeshFilter>(true);foreach(var m in meshes){verts+=m.sharedMesh.vertexCount;tris+=(int)m.sharedMesh.GetIndexCount(0)/3;}
   Debug.Log("PARK_ASSET_BUDGET meshes="+meshes.Length+" triangles="+tris+" vertices="+verts);
   Debug.Log("PARK_WALKABLE_PASS "+System.Array.FindAll(seen,b=>b).Length+" connected cells");
   Debug.Log("PARK_ROUTE_PASS length="+coasterTrack.Length+" lift="+coasterTrack.LiftEnd);
   for(float d=0;d<coasterTrack.Length;d+=.35f){
    V point=coasterTrack.Point(d);
    foreach(var link in IsleWorld.links)
     if(link.Locate(point,out float t)&&Abs(point.y-link.Deck(t).y)<4)
      throw new System.Exception("Bridge clearance "+point);
    for(int island=-1;island<IsleWorld.Count;island++)
     if(Flat(point-IsleWorld.Center(island)).magnitude<IsleWorld.Radius(island)+2)
      throw new System.Exception("Island clearance "+island+" "+point);
   }
   var motion=new HarborCoasterMotion(coasterTrack);float max=0;int count=0;
   float peakTilt=0,air=0,impactSpeed=0;
   while(!motion.Complete&&count++<120*365){
    motion.Advance(1f/120);max=Max(max,motion.Speed);
    peakTilt=Max(peakTilt,Abs(motion.Tilt));
    if(coasterTrack.Flying(motion.Distance)){air+=HarborCoasterMotion.Step;impactSpeed=motion.Speed;}
   }
   Debug.Log($"PARK_COASTER_METRICS seconds={motion.Age} peakKmH={max*3.6f} peakTilt={peakTilt} air={air} landing={impactSpeed}");
   if(!motion.Complete||max<12||motion.Age<60||motion.Age>360||peakTilt<15||Abs(air-1.3f)>.03f||motion.Speed!=0)
    throw new System.Exception("Coaster dynamics");
   if(!coasterHeads[2]||!coasterHeads[3]||!coasterHeads[5]||!coasterHeads[6])throw new System.Exception("Missing passengers");
   Debug.Log("PARK_MOTION_PASS seconds="+motion.Age+" maxKmH="+max*3.6f);
   TownTime();
   cam.fieldOfView=55;cam.transform.position=new V(23,CapitalOrigin.y+40,-62);cam.transform.LookAt(new V(65,CapitalOrigin.y+21,7));ParkEvidence("01-park-overview");cam.fieldOfView=48;
   cam.fieldOfView=54;cam.transform.position=new V(5,CapitalOrigin.y+37,-45);
   cam.transform.LookAt(new V(50,CapitalOrigin.y+21,17));ParkEvidence("18-wheel-pier");cam.fieldOfView=48;
   if(!BoardCoaster())throw new System.Exception("Board failed");
   CycleRideView();
   foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.identity;
   void Seek(float s){
    while(!coasterMotion.Complete&&coasterMotion.Distance<s&&coasterMotion.Age<360)coasterMotion.Advance(1f/60);
    SetCoasterCars(coasterMotion.Distance,coasterMotion.Speed);CoasterSeat(0);
   }
   void View(string title,V offset){
    cam.transform.position=coasterCars[1].position+offset;cam.transform.LookAt(coasterCars[1].position+V.up*.8f);
    ParkEvidence(title);
   }
   ToggleCoasterView();
   Seek(coasterTrack.Stop);yield return null;
   cam.fieldOfView=39;
   cam.transform.position=coasterCars[0].TransformPoint(new V(-4.45f,2.27f,4.43f));
   cam.transform.LookAt(coasterCars[0].TransformPoint(new V(0,.94f,-1.52f)));
   ParkEvidence("17-windrunner");
   cam.fieldOfView=69;
   for(int n=0;n<270;n++)coasterMotion.Advance(1f/60);
   SetCoasterCars(coasterMotion.Distance,0);CoasterSeat(0);
   if(Abs(coasterMotion.Tilt)<15||V.Distance((coasterCars[1].position+coasterCars[2].position)*.5f,coasterBridge.position)>1.56f)throw new System.Exception("Summit hinge");
   View("10-summit",new V(4,3,12));
   ToggleCoasterView();Seek(coasterTrack.Takeoff-3);
   cam.fieldOfView=69;CoasterSeat(0);ParkEvidence("11-approach");
   ToggleCoasterView();Seek((coasterTrack.Takeoff+coasterTrack.Landing)*.5f+3.3f);
   yield return null;
   View("12-airborne",new V(3,6,-17));
   cam.fieldOfView=49;
   View("13-guests",new V(5.7f,1.65f,4.3f));
   ToggleCoasterView();
   cam.fieldOfView=69;Seek(coasterTrack.Landing+10);CoasterSeat(0);
   foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.identity;ParkEvidence("02-coaster-first-person");
   var before=cam.transform.rotation;coasterYaw=65;CoasterSeat(0);
   if(Quaternion.Angle(before,cam.transform.rotation)<50)throw new System.Exception("Look");
   ToggleCoasterView();if(coasterFirst)throw new System.Exception("View toggle");
   coasterYaw=0;
   Seek(coasterTrack.Landing+182);yield return null;
   View("14-offshore",new V(13,8,7));
   Seek(coasterTrack.Length);coasterWait=0;CoasterTick(0);
   if(CoasterRiding||V.Distance(hero.position,At(coasterBoard.x,coasterBoard.z))>.08f)throw new System.Exception("Exit");
   yield return null;
   for(int i=0;i<CoachCount;i++)if(Quaternion.Angle(coasterCars[i].rotation,Quaternion.identity)>.2f)throw new System.Exception("Station train is tilted "+i+" "+coasterCars[i].eulerAngles.ToString("F4"));
   cam.fieldOfView=37;
   void TrainDetail(string name,V offset,V focus){
    cam.transform.position=coasterCars[0].TransformPoint(offset);
    cam.transform.LookAt(coasterCars[0].TransformPoint(focus));ParkEvidence(name);
   }
   TrainDetail("15-train",new V(3.2f,1.77f,4.28f),new V(0,1.05f,-1.54f));
   TrainDetail("16-bogie",new V(-2.64f,.58f,1.525f),new V(-.68f,.354f,.18f));
   cam.fieldOfView=48;
   if(!BoardCoaster())throw new System.Exception("Reboard");
   Seek(coasterTrack.Stop);coasterMotion.Advance(.25f);SetCoasterCars(coasterMotion.Distance,0);LeaveCoaster();
   if(CoasterRiding||Quaternion.Angle(coasterBridge.localRotation,Quaternion.identity)>.1f)throw new System.Exception("Summit reset");
   Debug.Log("PARK_TRAIN_PASS stations=4 guests=4 fullRide=true earlyExit=true");
   int tangentChecks=0;float tangentMin=1;
   foreach(float phase in new[]{0f,.031f,.125f,.37f,.72f,.999f,1f,2.84f,3f}){
    PositionCarousel(phase);V[] start=new V[8],forward=new V[8];
    for(int i=0;i<8;i++){start[i]=carouselSeats[i].position;forward[i]=Flat(carouselSeats[i].forward).normalized;}
    PositionCarousel(phase+.0005f);
    for(int i=0;i<8;i++){V direction=Flat(carouselSeats[i].position-start[i]).normalized;float dot=V.Dot(direction,forward[i]);
     tangentMin=Min(tangentMin,dot);if(dot<.999f)throw new System.Exception("Seat direction is not the forward tangent");tangentChecks++;}
   }
   PositionCarousel(0);Debug.Log("PARK_CAROUSEL_TANGENT_PASS checks="+tangentChecks+" minimumDot="+tangentMin);
   // Actual exterior and face-level evidence; the ride test below still checks mounted POV.
   cam.fieldOfView=46;cam.transform.position=new V(58.2f,CapitalOrigin.y+3.7f,12.4f);cam.transform.LookAt(carouselCenter+V.up*(CapitalOrigin.y+3.0f));ParkEvidence("05-carousel-exterior");
   carouselChoice=0;
   Transform chariot=carouselSeats[carouselChoice];
   cam.fieldOfView=48;
   // Give each change of pose and visibility its own skinning frame. Camera.Render
   // calls made in the same frame can otherwise reuse the stationary hero mesh.
   yield return null;
   foreach(var id in new[]{ParkRide.Carousel,ParkRide.Drop,ParkRide.Wheel}){
    V p=OtherBoard(id);hero.position=At(p.x,p.z);
    if(!Free(p.x,p.z)||OtherNear!=id)throw new System.Exception("ride station "+id);
    BoardOther(id);if(otherRide!=id)throw new System.Exception("boarding "+id);
    otherAge=id==ParkRide.Drop?TowerClimb+1:otherDuration*.5f;OtherPose(0);
    if(id==ParkRide.Drop&&Abs(dropHeight-TowerHeight)>.001f)throw new System.Exception("drop height");
    if(id==ParkRide.Wheel&&(Abs(wheelCabins[0].up.y-1)>.01f||wheelCabins[0].position.y<CapitalOrigin.y+50))throw new System.Exception("wheel upright top");
    if(id==ParkRide.Carousel){
     yield return null;
     CheckCarouselPose(chariot,"third");
     if(carouselSeats.Length!=8||V.Dot(hero.forward,carouselSeats[carouselChoice].forward)<.9999f)throw new System.Exception("mounted passenger tangent");
     Debug.Log("PARK_CAROUSEL_RIDER_TANGENT_PASS");
    }
    ParkEvidence("03-"+id);
    if(id==ParkRide.Carousel){
     ToggleCoasterView();OtherPose(0);
     yield return null;
     if(!coasterFirst||V.Dot(cam.transform.forward,chariot.forward)<.999f)throw new System.Exception("carousel first-person view");
     CheckCarouselPose(chariot,"first");
     ParkEvidence("08-carousel-first-person");
     ToggleCoasterView();OtherPose(0);
     yield return null;
     if(coasterFirst)throw new System.Exception("carousel third-person restore");
     CheckCarouselPose(chariot,"restored");
     ParkEvidence("09-carousel-third-person-restored");
    }
    LeaveOtherRide();if(ParkRiding||V.Distance(hero.position,At(p.x,p.z))>.08f)throw new System.Exception("dismount "+id);
    if(id==ParkRide.Carousel){
     // Dismount resets the deck to phase zero. Shoot the empty car only after all rider views.
     yield return null;
     cam.fieldOfView=34;cam.transform.position=chariot.TransformPoint(new V(-.66f,1.03f,3.52f));
     cam.transform.LookAt(chariot.TransformPoint(new V(0,.79f,1.06f)));ParkEvidence("06-carousel-chariot-detail");
     cam.fieldOfView=32;cam.transform.position=chariot.TransformPoint(new V(-2.40f,1.61f,2.75f));
     cam.transform.LookAt(chariot.TransformPoint(new V(0,.77f,.43f)));ParkEvidence("07-carousel-three-quarter");
     cam.fieldOfView=48;
    }
    Debug.Log("PARK_RIDE_PASS "+id);
   }
   // Move through the actual door using the standard movement controller.
   hero.position=At(71.3f,-1);hero.rotation=Quaternion.LookRotation(V.right);
   V roomOrigin=parkInterior.position;
   void HouseShot(string name,V eye,V target,float fov){
    cam.fieldOfView=fov;cam.transform.position=roomOrigin+eye;
    cam.transform.LookAt(roomOrigin+target);ParkEvidence(name);
   }
   // Optional walkthrough, recorded frame-by-frame from the live test scene.
   bool reel=System.Environment.GetEnvironmentVariable("SKYPORT_COTTAGE_REEL")=="1";
   int frame=0;
   System.Collections.IEnumerable Dolly(V from,V to,V aim,V end,float fov){
    if(!reel)yield break;
    int original=Time.captureFramerate;Time.captureFramerate=24;
    for(int i=0;i<90;i++){
     float t=SmoothStep(0,1,i/89f);
     ParkDecorTick(1/24f);
     if(carried!=null){Sample(1/24f,1);HoldParcel();}
     HouseShot("winter-"+(frame++).ToString("D04"),V.Lerp(from,to,t),V.Lerp(aim,end,t),fov);
     yield return null;
    }
    Time.captureFramerate=original;
   }
   ParkDecorTick(.1f);
   HouseShot("19-snow-hill",new V(-10.2f,3.04f,5.33f),new V(0,1.66f,0),49);
   foreach(var step in Dolly(new V(-11.1f,3.39f,5.23f),new V(-9.36f,2.09f,1.21f),new V(-1.3f,1.54f,0),new V(-2,1.94f,0),49))yield return step;
   hero.position=At(74.6f,-1);
   ParkDecorTick(.05f);
   if(doorOpen!=0||Free(75.9f,-1))throw new System.Exception("Closed door");
   TurnLatch();
   for(int i=0;i<60&&turningLatch;i++)StepDoor(.025f);
   hero.position=At(74.6f,-1);
   if(doorOpen<.99f||cottageDoor.forward.x<.97f)throw new System.Exception("Door did not open");
   for(int i=0;i<35;i++)TravelBy(V.right*.10f);
   if(!InParkHouse||hero.position.x<77.75f)throw new System.Exception("Cottage door passage");
   if(Free(75.86f,-2.5f))throw new System.Exception("Cottage wall collision");
   ParkDecorTick(.02f);
   V entry=hero.position;
   float beforeYaw=orbit;
   orbit=90;cam.fieldOfView=48;
   hero.position=At(76.44f,-1);Sample(.02f,1);ParkHouseCamera(hero.position);ParkEvidence("24-threshold");
   hero.position=entry;Sample(.02f,1);ParkHouseCamera(hero.position);ParkEvidence("25-in-play");
   orbit=beforeYaw;
   hero.position=At(76.46f,-2.15f);
   HouseShot("04-cottage-interior",new V(-2.245f,1.56f,.22f),new V(2.07f,1.39f,.17f),42);
   HouseShot("20-mantel",new V(-.17f,1.48f,-.52f),new V(2.55f,1.34f,-.59f),56);
   HouseShot("21-window",new V(1.13f,1.83f,-1.24f),new V(-1.22f,1.59f,2.3f),53);
   if(!cottageOak.shader.isSupported||!haloMat.shader.isSupported)throw new System.Exception("Cottage shader");
   foreach(var step in Dolly(new V(-2.6f,1.43f,.59f),new V(-1.98f,1.57f,-.13f),new V(2,1.37f,.32f),new V(2,1.34f,-.04f),44))yield return step;
   // Exercise the live input action, hand IK, wagon tracking and return timer.
   for(int trip=0;trip<3;trip++){
    V pickup=trip==0?new V(-1.64f,0,-1.12f):trip==1?new V(-1.95f,0,.97f):new V(1.27f,0,.51f);
    hero.position=roomOrigin+pickup;hero.rotation=Quaternion.LookRotation(V.left);
    CottageAction();
    if(carried==null)throw new System.Exception("Pick up "+trip);
    Sample(0,1);HoldParcel();
    if(trip==2){
     yield return null;
     HouseShot("22-carry",new V(-1.78f,1.46f,-1.22f),new V(1.21f,1.05f,.44f),49);
     foreach(var step in Dolly(new V(-1.99f,1.59f,-1.4f),new V(-1.46f,1.21f,-.95f),new V(1.21f,1.01f,.44f),new V(1.18f,1.16f,.42f),50))yield return step;
    }
    hero.position=roomOrigin+loadingPoint;CottageAction();ParkDecorTick(.03f);
    if(loadedGifts!=trip+1||carried!=null)throw new System.Exception("Load wagon");
   }
   if(!snowfall.gameObject.activeSelf||!trainPlaying)throw new System.Exception("Missing celebration");
   hero.position=At(76.5f,-2.2f);
   for(int j=0;j<27;j++)ParkDecorTick(.033f);
   HouseShot("23-gift-express",new V(-1.71f,1.12f,-.52f),new V(.22f,.44f,1.09f),49);
   foreach(var step in Dolly(new V(-1.82f,1.17f,-.5f),new V(-1.92f,.78f,.05f),new V(.22f,.44f,1.08f),new V(.11f,.43f,.97f),50))yield return step;
   foreach(var step in Dolly(new V(-1.43f,1.04f,.46f),new V(-2.65f,1.57f,.14f),new V(2.22f,1.11f,-.18f),new V(1.87f,1.31f,.13f),49))yield return step;
   hero.position=roomOrigin+new V(.51f,0,-.29f);hero.rotation=Quaternion.LookRotation(V.right);
   Play(Act.Combo,0);chain=1;impacts=0;current.t=FirstCut+.01f;TickCuts(true,FirstCut-.02f);
   int tossed=toys.FindAll(o=>o.moving).Count;
   if(tossed==0)throw new System.Exception("No prop hit");
   Play(Act.Idle,0);Sample(0,1);
   for(int i=0;i<12;i++)ParkDecorTick(.025f);
   hero.position=entry;
   for(int i=0;i<35;i++)TravelBy(V.left*.10f);
   if(InParkHouse)throw new System.Exception("Cottage exit");
   for(int i=0;i<98;i++)ParkDecorTick(.05f);
   if(!cottageDirty||loadedGifts!=3)throw new System.Exception("Early reset");
   for(int i=0;i<36;i++)ParkDecorTick(.05f);
   if(cottageDirty||loadedGifts!=0||toys.Exists(o=>o.model.localPosition!=o.home))throw new System.Exception("Toy restore");
   // The player can also return midway through automatic tidying.
   hero.position=roomOrigin+new V(-1.64f,0,-1.12f);CottageAction();
   hero.position=roomOrigin+loadingPoint;CottageAction();ParkDecorTick(.02f);
   if(loadedGifts!=1)throw new System.Exception("Gift replay");
   hero.position=At(74.6f,-1);
   for(int i=0;i<106;i++)ParkDecorTick(.05f);
   hero.position=entry;ParkDecorTick(.02f);
   if(cottageDirty||loadedGifts!=0||toys.Exists(o=>o.wagon>=0||o.model.localScale!=V.one))throw new System.Exception("Re-entry restore");
   Debug.Log("PARK_EXPRESS_PASS delivered=3 struck="+tossed+" props="+toys.Count+" restored=true");
   var audioCheck=gameObject.AddComponent<HarborPlayback>();
   audioCheck.Message(165);
   float end=Time.realtimeSinceStartup+12;bool heard=false;
   do{
    yield return null;
    heard=audioCheck.PlayingWinterSong();
   }while(!heard&&Time.realtimeSinceStartup<end);
   Debug.Log("PARK_PLAYBACK "+audioCheck.PlaybackState());
   if(!heard)throw new System.Exception("Cottage soundtrack not playing");
   audioCheck.Message(113);
   Debug.Log("PARK_MUSIC_PASS winter loop");
   cam.fieldOfView=48;
   Debug.Log("PARK_COTTAGE_PASS");
   Debug.Log("PARK_NATIVE_QA_PASS");
 }
 IEnumerator ParkNativeQA(){
  var checks=ParkNativeChecks();
  while(true){
   try{if(!checks.MoveNext())break;}
   catch(System.Exception ex){Debug.LogError(ex);Application.Quit(1);yield break;}
   yield return checks.Current;
  }
  string frames=System.Environment.GetEnvironmentVariable("SKYPORT_PARK_RIDE_CAPTURE");
  if(!string.IsNullOrEmpty(frames))yield return StartCoroutine(ParkRideCapture(frames));
  yield return null;Application.Quit(0);
 }
 IEnumerator ParkRideCapture(string folder){
  System.IO.Directory.CreateDirectory(folder);
  hero.position=At(coasterBoard.x,coasterBoard.z);if(!BoardCoaster()){Debug.LogError("Capture ride boarding failed");Application.Quit(1);yield break;}
  const int fps=30,w=960,h=540;var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
  var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);var old=cam.targetTexture;var oldActive=RenderTexture.active;
  int frame=0;float ride=0;cam.targetTexture=rt;
  bool showSummit=System.Environment.GetEnvironmentVariable("SKYPORT_WINDRUNNER_PREVIEW")=="1";
  if(showSummit){
   while(!coasterMotion.Rocking&&!coasterMotion.Complete&&coasterMotion.Age<360)coasterMotion.Advance(1f/fps);
  }else CycleRideView();
  while(CoasterRiding&&frame<fps*365){
   float t=frame/(float)fps+(showSummit?1.5f:0);coasterWait=Max(0,1.5f-t);
   foreach(var bar in coasterRestraints)bar.localRotation=Quaternion.Euler(-67*Clamp01(coasterWait/1.5f),0,0);
   if(t>=1.5f){coasterMotion.Advance(1f/fps);ride=coasterMotion.Age;}
   SetCoasterCars(coasterMotion.Distance,coasterMotion.Speed);
   // Record exactly the camera the player gets in the selected ride mode.
   CoasterSeat(1f/fps);
   cam.Render();RenderTexture.active=rt;
   pixels.ReadPixels(new Rect(0,0,w,h),0,0);pixels.Apply();
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"ride-"+frame.ToString("D05")+".jpg"),pixels.EncodeToJPG(88));frame++;
   if(coasterMotion.Complete||showSummit&&coasterMotion.Distance>=coasterTrack.Landing+16)break;
   yield return null;
  }
  bool pass=CoasterRiding&&(showSummit?coasterMotion.Distance>=coasterTrack.Landing+16:coasterMotion.Complete);
  cam.targetTexture=old;RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);Destroy(pixels);
  LeaveCoaster();Debug.Log("PARK_CAPTURE "+pass+" frames="+frame+" fps="+fps+" rideSeconds="+ride);
  if(!pass)Application.Quit(1);
 }
 #endif
}
