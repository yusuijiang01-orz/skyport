using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Form;
using System.Collections;
using System.IO;
using System;
public partial class Pass:MonoBehaviour{
 Camera cam; float cool,hurt;
 Vector2 stick,anchor;bool drag;
 float time,signal=-1; int page;string message="";float fade;bool checking,inspect;
 [Serializable] public class Save{
  public System.Collections.Generic.List<ExitRow> exits=new();
  public int chapter,tracked,errands;
  public int isleLedger;
  public int count,ruins;public float cash,margin,amount,entry;public int asset,direction;
  public bool parcel,manor,boat,delivery,pledged,prologuePending;public float days,news=-1,peak;
  public Life life=new();public TravelCheckpoint checkpoint;
  public Board board=new();
  public System.Collections.Generic.List<Ticket> positions=new(),orders=new();
 }
 Save state=new();
 class Mob{public MineBossRig bossRig,crawlerRig,statueRig;public float crawlerGait,crawlerStrike;public bool crawlerLaunch,spinLift,slam,spitter,spitFlying;public Transform spitOrb;public V spitOrigin,spitDirection;public float spitTravel,spitLimit;public int dwarfAttack=-1,dwarfChain;public float dwarfDuration,dwarfImpact,dwarfGap;public Transform obj;public Renderer surface; public float stun,air,vy,death,wetUntil,hammerStun;public V shove,anchor,skillLag,liftOrigin;public int last,lastSkill,lastGale,lastDamage,lastImpact; public V center;public int hp=3,maxHp=3,kind,pattern; public float windup,recovery,radius;public bool exposed;public Transform warning;public V aim; public V baseScale=V.one;public float down,flash,cool=1;}
 Mob[] mobs=new Mob[8];
 int contract,leverage=1;
 bool toxic;
 string[] guilds={"翡翠药剂","黑铁矿业","苍穹航运"};
 float total=>Equity();
 float collateral=>state.pledged?((state.boat?120:0)+(state.manor?64:0)):0;
 void Start(){
  tint=new MaterialPropertyBlock();flashId=Shader.PropertyToID("_Flash");deathFadeId=Shader.PropertyToID("_DeathFade");
  Application.targetFrameRate=60;
  QualitySettings.vSyncCount=0;
  // 切到后台也继续跑行情：Windows/桌面端有效，WebGL 靠回来时的补算
  Application.runInBackground=true;
  checking=Array.IndexOf(Environment.GetCommandLineArgs(),"-valleyQA")>=0;
  probe=Array.IndexOf(Environment.GetCommandLineArgs(),"-marketQA")>=0;
  if(probe){MarketProbe();return;}
#if UNITY_STANDALONE
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-deskQA")>=0){checking=true;DeskQA();return;}
#endif
  LoadPatch();
  bool tour=Array.IndexOf(Environment.GetCommandLineArgs(),"-townQA")>=0;
  checking|=tour;
#if UNITY_STANDALONE && DEVELOPMENT_BUILD && !UNITY_EDITOR
  bool voyageTest=Array.IndexOf(Environment.GetCommandLineArgs(),"-islandWorldQA")>=0;
  bool parkTest=Array.IndexOf(Environment.GetCommandLineArgs(),"-parkQA")>=0;checking|=voyageTest||parkTest;
#endif
#if UNITY_STANDALONE
  bool celestialQA=Array.IndexOf(Environment.GetCommandLineArgs(),"-celestialQA")>=0;checking|=celestialQA;
#endif
#if UNITY_STANDALONE || UNITY_EDITOR
  bool fullCapitalQA=Array.IndexOf(Environment.GetCommandLineArgs(),"-capitalFullQA")>=0;checking|=fullCapitalQA;
#endif
#if UNITY_EDITOR
  bool fastPreview=SkyportLocalQAAllowed()!=0;checking|=fastPreview;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA
  checking|=SkyportLocalQAAllowed()!=0;
#endif
  if(!checking&&!PlayerPrefs.HasKey("valley1"))state.cash=data.startCash;
  LoadProfile();
  state.life??=new Life();
  life.iai??=new IaiEquipment();life.iai.Restore();
  if(life.ready==null||life.ready.Length!=3)life.ready=new long[3];
  if(life.stock==null||life.stock.Length!=3)life.stock=new int[3];
  life.branches??=new[]{new Branch(),new Branch(),new Branch()};
  life.items??=new ItemState();
  life.produce??=new int[3];life.pigs??=new PigSave();life.fishing??=new FishSave();life.fishing.Upgrade();
  if(life.items.Validate()!=ItemError.None)Debug.LogError("Item save validation failed: "+life.items.Validate());
  bool farmMigrated=life.farm==null;
  if(life.farm==null)life.farm=new FarmState();
  if(!life.farm.initialized){
   FarmError migration=life.farm.TryMigrateLegacy(life.ready);
   if(migration!=FarmError.None)Debug.LogError("Farm save migration failed: "+migration);
   else farmMigrated=true;
  }
  bool starterGranted=!checking&&GrantStarterKit();
  if(life.items.Validate()==ItemError.None) {
   var slots=life.items.hotbar.slots;
   for(int i=0;i<slots.Length;i++){
    var stack=life.items.stacks.Find(x=>x.stackId==slots[i]);
    if(stack!=null&&(ItemIds.IsTool(stack.itemId)||stack.itemId.StartsWith("seed_"))){slots[i]="";starterGranted=true;}
   }
  }
  state.chapter=Clamp(state.chapter,0,5);
  state.tracked=Clamp(state.tracked,0,4);
  if(HaveFish)state.errands|=CaughtFish;
  if(life.pigs.Valid)foreach(var pig in life.pigs.slots)if(pig.food>0||pig.kg>12)state.errands|=FedPig;
  if(life.produce[0]+life.produce[1]+life.produce[2]+life.stock[0]>0)state.errands|=FirstCrop;
  time=state.days;signal=state.news;
  if(farmMigrated||starterGranted||state.prologuePending)Persist();
  World();Hero();SetupUI();Swarm();
#if !UNITY_WEBGL || UNITY_EDITOR
  if(!checking)playerAudio=gameObject.AddComponent<HarborPlayback>();
#endif
  if(!checking){RoomLabPrepare();PrepareQuarryCover();}InitLight();MarketStart();
  // Harbor footprints are static after World; bake the exact same navigation grid before accepting input.
  if(!checking)BakeWalk();
  if(!checking&&LoadCapital())StartCapitalLife();
  hero.position=At(0,-53);if(!checking)RestoreTravelCheckpoint();ParkProximity();ParkDecorTick(0);TownTime();Follow();if(!checking&&!LowMemoryBoot){WarmCapitalRenderAtBoot();WarmMineDrawPasses();}else if(LowMemoryBoot)Debug.Log("LOW_MEMORY_FIRST_FRAME");
#if UNITY_STANDALONE && !UNITY_EDITOR
  if(!checking&&!Array.Exists(Environment.GetCommandLineArgs(),arg=>arg=="-panel"||arg=="-preview")){
   nativeTitle=true;PortPanorama();return;
  }
#endif
  if(!checking&&state.prologuePending)BeginPrologue();
#if UNITY_STANDALONE && DEVELOPMENT_BUILD && !UNITY_EDITOR
  if(voyageTest){StartCoroutine(IslandNativeQA());return;}if(parkTest){StartCoroutine(ParkNativeQA());return;}
#endif
#if UNITY_STANDALONE || UNITY_EDITOR
  if(fullCapitalQA){StartCoroutine(CapitalFullDesktopQA());return;}
#endif
#if UNITY_EDITOR
  if(fastPreview){Debug.Log("SKYPORT_FAST_PREVIEW_READY");return;}
#endif
#if UNITY_STANDALONE
  if(celestialQA){StartCoroutine(CelestialQA());return;}
  if(tour){StartCoroutine(TownQA());return;}
#endif
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-panel")>=0&&Array.IndexOf(Environment.GetCommandLineArgs(),"-preview")<0)page=1;
#if UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA
  if(SkyportLocalQAAllowed()!=0&&!shared){Debug.Log("SKYPORT_LOCAL_QA_READY");return;}
#endif
  if(checking)StartCoroutine(Shots());
  else if(Array.IndexOf(Environment.GetCommandLineArgs(),"-preview")>=0)StartCoroutine(Preview());
 }
 void Talk(string s){message=s;fade=2.7f;}
 void Persist(){
  if(nativeTitle||reliefPending||checking||probe||walletOpen||PrologueActive)return;state.days=time;state.news=signal;CaptureTravelCheckpoint();
  if(shared){PushSave();return;}
  SyncBoard();
  PlayerPrefs.SetString("valley1",JsonUtility.ToJson(state));PlayerPrefs.Save();
 }
 void OnApplicationQuit()=>Persist();
 void OnApplicationPause(bool paused){if(paused){ResetWeaponMotion();if(ParkRiding)LeaveParkRide();CancelGarden();CancelFishing();Persist();}else CatchUp(true);}
 void OnApplicationFocus(bool focus){if(focus)CatchUp(true);else {ResetWeaponMotion();if(ParkRiding)LeaveParkRide();CancelGarden();CancelFishing();}}
 void Swarm(){
  for(int i=0;i<mobs.Length;i++){
   V p=At(new float[]{.63f,-1.82f,1.8f,-.8f,1.4f,-1.8f,1,0}[i],new float[]{4.8f,7.56f,9.1f,19.3f,22.6f,27,32,38}[i]);
   var f=new Form();
   f.Loft(Hex(0x45edb4),(0,.26f,.26f,0),(.067f,.426f,.41f,0),(.22f,.456f,.448f,0),(.36f,.384f,.38f,0),(.51f,.275f,.27f,0),(.63f,.014f,.014f,0));
   for(int j=-1;j<=1;j+=2){
    f.Ball(new V(j*.143f,.29f,-.389f),new V(.032f,.068f,.024f),Hex(0x142a47));
    f.Ball(new V(j*.14f,.312f,-.408f),V.one*.013f,Color.white);
   }
   f.Ball(new V(-.13f,.451f,-.295f),new V(.055f,.029f,.055f),Color.white);
   f.Ball(new V(0,.51f,-.251f),V.one*.025f,Color.white);
   var obj=f.Finish("Dew • "+i,transform,toon);obj.position=p;
   mobs[i]=new Mob{center=p,obj=obj,surface=obj.GetComponent<Renderer>()};
  }
 }
 void Mutate(bool on){
  toxic=on;foreach(var m in mobs){
   var mesh=m.obj.GetComponent<MeshFilter>().sharedMesh;var cs=mesh.colors;
   for(int i=0;i<144;i++)cs[i]=on?Hex(0xde7dff):Hex(0x45edb4);
   mesh.colors=cs;
  }
 }
 void Reward(){
  if(signal<0)signal=time;
  state.count++;state.cash+=30;
  if(state.count==1){TriggerNews(0,1,.07f);Talk("金币 +30   ·   紫雾蔓延，药材需求将变动");}
  else{
   Talk(state.count<2?"委托完成    +30 金币":"委托完成    +30 金币");
   if(Rand01()<.34f)TriggerNews(Rand01()<.5f?0:1,Rand01()<.5f?1:-1,.03f);
  }
  Persist();
 }
 void Follow(){
  CheckNativeDwarfVisual();CheckBeastVisual();MineContactUpdate();
  V p=hero.position-V.up*lift*.68f;
  if(ContinuousMine){MineCamera();CombatCameraFeedback(.65f);return;}
  if(InQuarry){
   V focus=p+V.up*.74f;V lookOffset=CameraOrbitOffset(new V(0,2.61f,-4.9f));
   cam.transform.position=focus+View*lookOffset;cam.transform.LookAt(focus);
   CombatCameraFeedback(.65f);return;
  }
  if(CapitalExploring){CapitalCamera(p);return;}
  if(RoomLensNeeded())ParkHouseCamera(p);
  else{roomLensActive=false;if(RoomLabInside(p))RoomLabCamera(p);else HarbourCamera(p);}
  RoomLabObserve();
  if(inspect&&(!Inside||p.z> -55.1f)){

   cam.transform.position=p+new V(.035f,1.32f,-1.53f);
   cam.transform.rotation=Quaternion.Euler(2,0,0);
  }
  if(!roomLensActive)CombatCameraFeedback(1);
  if(aboard){
   if(velocity.sqrMagnitude>.01f||!life.yacht)aboard=false;
   else{
    cam.transform.position=new V(12,7.8f,-30);
    cam.transform.LookAt(cruiser.position+new V(4,1.41f,0));
   }
  }
  if(FishingActive||bucketMenu)FishingCamera();
  GroundShadows();
  ship.gameObject.SetActive(state.boat);flag.gameObject.SetActive(state.manor);
  ship.position=new V(-1,6.4f+Sin(time)*.27f,55);
 }
 V recoilAxis;
 float recoilLeft;
 void SkillRecoil(V direction,bool heavy){
  Cue(10);recoilAxis=direction*(heavy?.115f:.08f);recoilLeft=.16f;
 }
 void CombatCameraFeedback(float strength){
  if(ReducedWeaponFx)return;
  if(UsingIai&&iaiPunch>0){
   // A single short impulse across the cut, with a damped return.
   float t=1-iaiPunch/.138f;
   float scale=iaiPunchSize*(1-t)*(1-t);
   cam.transform.position+=scale*(cam.transform.right*(.033f*Cos(8*t))+
    cam.transform.up*(.016f*Sin(7*t))-cam.transform.forward*(.048f*Cos(5*t)));
  }
  if(MineFocused){
   // Keep feedback local to the impact, with no skill-driven dolly or orbit.
   if(recoilLeft>0){
    float u=1-recoilLeft/.16f;
    cam.transform.position+=(cam.transform.up*.016f-recoilAxis*.24f)*(Cos(9*u)*(1-u)*(1-u));
   }
   strength*=.32f;
  }
  cam.transform.position+=strength*(cam.transform.right*(kick*Sin(kick*93))+V.up*(kick*.55f*Cos(kick*124)));
 }
 void Update(){
  AudioTick();
  if(quarryPassage)return;
  if(nativeTitle){TitleInput();return;}
  if(reliefPending){ReceiveRelief();return;}
  if(checking||probe||walletOpen)return;
  float dt=Min(Time.deltaTime,.08f);if(PrologueActive){PrologueTick(dt);return;}
  if(UsingWheel&&(ParkRiding||FerryAloft||turningLatch)&&(WheelBusy||attackRequest>0||iaiLightActive))ResetWheel();
  if(ParkRiding){SafeControls();time+=dt;if(CoasterRiding)CoasterTick(dt);else OtherRideTick(dt);ParkDecorTick(dt);TownTime();Meter(dt);if(shared)ReadMarket();else MarketUpdate();return;}
  ParkProximity();ParkDecorTick(dt);
  if(turningLatch){SafeControls();time+=dt;StepDoor(dt);TownTime();Follow();return;}
  if(ParkCanBoard&&Input.GetKeyDown(KeyCode.F)){BoardCoaster();return;}if(OtherNear!=ParkRide.None&&Input.GetKeyDown(KeyCode.F)){BoardOther(OtherNear);return;}
  if(FerryAloft){
   float sailing=Min(Time.deltaTime,.08f);time+=sailing;fade-=sailing;
   SafeControls();FerryStep(sailing);TownTime();Meter(sailing);
   if(shared)ReadMarket();else MarketUpdate();
   return;
  }
  UpdateCityView();
  time+=dt;fade-=dt;Controls();Lists();Look();Meter(dt);if(shared)ReadMarket();else MarketUpdate();
  if(offlineFade>0f)offlineFade-=dt;
  if(Time.unscaledTime>=saveAt){saveAt=Time.unscaledTime+15f;Persist();}
  bool combatWasFrozen=freeze>0;iaiDelta=0;
  Tick(dt,FishingActive||bucketMenu?Vector2.zero:Axis(),page==0&&!WorkingHere&&!AtFishingSpot&&(touchHeld||iaiMouse||Input.GetKey(KeyCode.J)),true);
  TownTime();StoreTick();GardenTick(dt);FishingTick(dt);PigTick(dt);DayLife();if(!combatWasFrozen&&freeze<=0)QuarryTick(dt);Follow();
  if(UsesForgedWeapon)PaintIaiLight();
  TickImpactVfx(UsesForgedWeapon&&page==0?iaiDelta:dt);HousingTick(dt);
 }
 IEnumerator Preview(){
  yield return new WaitForSecondsRealtime(3f);
  yield return new WaitForEndOfFrame();
  Shot("Play");
  page=1;
  yield return new WaitForSecondsRealtime(1.2f);
  yield return new WaitForEndOfFrame();
  Shot("Panel");
 }
 void Shot(string name){
  var pic=ScreenCapture.CaptureScreenshotAsTexture();
  if(pic==null)return;
  File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),name+".png"),pic.EncodeToPNG());
  Destroy(pic);
 }
 void Purchase(int i){
  float cost=i==0?64:120;
  if(i==0?state.manor:state.boat)return;
  if(state.cash<cost)Talk("金币不足");

  else{state.cash-=cost;if(i==0)state.manor=true;else state.boat=true;Persist();Talk("购置成功");}
 }
}

