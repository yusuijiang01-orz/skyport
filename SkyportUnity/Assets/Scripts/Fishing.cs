using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Keep the bag compatible with the existing cooking, selling and server save rules.
 [Serializable] public class FishSave {
  public int[] fish=new int[CatchCount];
  public int released,rodRank;
  public void Upgrade(){
   if(fish==null)fish=new int[CatchCount];
   if(fish.Length<CatchCount)Array.Resize(ref fish,CatchCount);
  }
  public long lastCatchMs;
 }
 static readonly int[] RodPrices={12,30};
 static bool UpgradeRod(FishSave bag,ref float cash){
  int r=bag.rodRank;
  if(r<0||r>=RodPrices.Length||cash<RodPrices[r])return false;
  cash-=RodPrices[r];bag.rodRank++;return true;
 }
 const int CatchCount=13,EdibleFish=6;
 static readonly int[] FishPrices={3,5,8,4,7,10,6,0,12,48,0,0,24};
 static readonly string[] FishNames={"沙丁鱼","海鲈","金枪鱼","小丑鱼","红鲷","蓝鲭","螃蟹","海龟","水史莱姆","金戒指","臭鞋子","破罐头","珍珠"};
 static readonly int[,] Shoals={
  {28,10,0,14,5,0,13,6,6,1,10,6,1},
  {8,20,4,11,14,7,8,6,7,2,5,5,3},
  {0,10,24,4,13,17,3,5,8,4,4,4,4}
 };
 static int PickCatch(float power,float roll){
  int band=power<.38f?0:power<.76f?1:2;
  int ticket=Clamp((int)(100*roll),0,99);
  for(int i=0;i<CatchCount;i++){ticket-=Shoals[band,i];if(ticket<0)return i;}
  return 0;
 }
 static readonly int[] Shortest={14,31,59,11,25,22,11,27,19,2,24,10,1};
 static readonly int[] Longest={29,76,125,18,72,53,26,64,40,2,34,14,3};
 static readonly float[] Resistance={.04f,.34f,.83f,.08f,.53f,.61f,.24f,.59f,.68f,.07f,.14f,.06f,.1f};
 static int MealFish(FishSave bag)=>Array.FindIndex(bag.fish,0,Min(EdibleFish,bag.fish.Length),n=>n>0);
 enum CastPhase { Idle, Charge, Flight, Wait, Bite, Reel, Lift, Drop, Landed, Lost }
 sealed class FishingCast {
  public CastPhase phase;
  public int species,cm,rodRank;
  public float Reach=>Clamp01(power+.10f*rodRank);
  public int TargetSpecies=>Reach<.38f?0:Reach<.76f?1:2;
  public float elapsed,power,tension,progress,kg,aim,run,stamina,wait,tempo,size;
  public string failure;
  public bool winding;
  public float Window=>1.68f-.63f*Resistance[species]-.14f*size;
  public float FlightTime=>.76f+.24f*power;
  public float Flight=>Clamp01((elapsed-.19f)/(FlightTime-.19f));
  public float Nibble=>phase==CastPhase.Wait?Max(Peak(wait-elapsed-.82f,.17f),Peak(wait-elapsed-.41f,.13f)) : 0;
  static float Peak(float x,float width)=>Max(0,1-Abs(x)/width);
  public void Cancel(){phase=CastPhase.Idle;winding=false;}
  void Enter(CastPhase next){phase=next;elapsed=0;}
  void Lose(string why){failure=why;winding=false;Enter(CastPhase.Lost);}
  public void Step(float dt,bool held,float waitSeconds,float roll=.5f,float length=.5f){
   elapsed+=dt;
   switch(phase){
    case CastPhase.Idle:
     if(held){
      collected=false;
      power=progress=tension=run=aim=0;stamina=1;failure=null;winding=false;
      Enter(CastPhase.Charge);
     }
     break;
    case CastPhase.Charge:
     power=Min(1,elapsed/1.52f);
     if(!held){
      // Longer casts reach deeper feeding lanes. Adjacent species occasionally cross over.
      species=PickCatch(Reach,roll);
      size=Clamp01(length);
      float len=Lerp(Shortest[species],Longest[species],size);
      cm=RoundToInt(len);
      kg=len*len*len*(species==0?.000009f:species==2?.000019f:.000013f);
      tempo=roll*6.28f;
      wait=waitSeconds;Enter(CastPhase.Flight);
     }
     break;
    case CastPhase.Flight:
     if(elapsed>=FlightTime)Enter(CastPhase.Wait);
     break;
    case CastPhase.Wait:
     if(held)Lose("提早了，鱼还在试饵");
     else if(elapsed>=wait)Enter(CastPhase.Bite);
     break;
    case CastPhase.Bite:
     if(elapsed>=Window)Lose("鱼吐出了饵");
     else if(held){tension=.41f;Enter(CastPhase.Reel);}
     break;
    case CastPhase.Reel:
     // Every run takes line. Fish tire under steady load. Letting go bleeds
     // tension, but the same burst that tightens the line can delay a slack loss.
     float strength=Resistance[species]+.34f*size;
     float wave=Sin(elapsed*(2.14f+1.1f*strength)+tempo)+.48f*Sin(elapsed*4.36f-tempo);
     run=species>=9?0:SmoothStep(0,1,Clamp01((wave+.05f)*1.25f))*stamina*Min(1,elapsed*1.6f);
     winding=held&&elapsed>.25f;
     float load=run*(.32f+.42f*strength);
     tension+=dt*(1-.13f*rodRank)*((held?.28f+.17f*strength:-.47f-.14f*strength)+load);
     if(tension>=1){tension=1;Lose("拉力太大，鱼线断了");break;}
     if(tension<=0){tension=0;Lose("鱼线松了，鱼已脱钩");break;}
     float control=1-.58f*Clamp01(Abs(tension-.51f)/.43f);
     stamina=Max(.12f,stamina-dt*(.042f+.09f*control+.085f*run)/(1+strength));
     float gain=winding?(control*.61f+.39f)*(1-.65f*run):0;
     progress=Clamp01(progress+dt*(gain*(1+.08f*rodRank)/(1.8f+2.65f*strength)-run*strength*.115f));
     if(progress>=1){winding=false;Enter(CastPhase.Lift);}
     break;
    case CastPhase.Lift:
     if(elapsed>=2.35f)Enter(CastPhase.Drop);
     break;
    case CastPhase.Drop:
     if(elapsed>=1.10f)Enter(CastPhase.Landed);
     break;
   }
  }
  public bool Collect(FishSave bag,long now){
   if(phase!=CastPhase.Landed||collected)return false;
   collected=true;
   if(bag.fish[species]>=9999||now-bag.lastCatchMs<4000)return false;
   bag.fish[species]++;bag.lastCatchMs=now;return true;
  }
  bool collected;
 }
 static bool SellFish(FishSave bag,int index,ref float cash){
  if(index<0||index>=bag.fish.Length||index>=CatchCount||FishPrices[index]==0||bag.fish[index]<=0||cash>9999999-FishPrices[index])return false;
  bag.fish[index]--;cash+=FishPrices[index];return true;
 }
 readonly FishingCast castLine=new FishingCast();
 const int FishNone=-1,FishMouse=-2,FishKey=-3;
 const float BayY=2.67f;
 int fishOwner=FishNone;
 bool FishingActive=>castLine.phase!=CastPhase.Idle;
 V fishAimNear,fishAimFar,fishAimRoot,fishNear,fishFar,fishDirection;
 int fishAimFrame=-1;
 bool fishAimValid,openBay;
 float fishCatchAt=-100;
 static bool FishCatchLocked(float now,float caughtAt)=>now<caughtAt+.30f;
 // Use the authored bay/stream surface bounds and reject the physical
 // pier and causeway planks, not just the narrower player navigation lane.
 static bool FishingWater(float x,float z,out float y){
  y=0;
  bool pier=x>=12.7f&&x<=25.15f&&Math.Abs(z+31)<=2.42f;
  bool deck=x>=24.5f&&x<=48.45f&&Math.Abs(z+31)<=2.42f||
   Math.Abs(x-TurnX)<=2.42f&&z>=TurnZ-2.42f&&z<=SouthRoad;
  if(ParkSurface(x,z)||pier||deck||Bridge(x,z))return false;
  if(x>=13.25f&&x<=109f&&z>=-112&&z<=8){
   y=2.73f;return true;
  }
  // Snowmelt: select only the submerged channel, not banks or bridge deck.
  if(z>=-5&&x>=-12.5f&&x<=12.5f&&Bank(x,z)<1.65f&&H(x,z)<.033f){
   y=.07f;return true;
  }
  return false;
 }
 static bool FindFishingAim(V root,V facing,out V near,out V far){
  near=far=V.zero;if(ParkSurface(root.x,root.z))return false;
  float best=float.PositiveInfinity;
  for(int i=0;i<16;i++){
   float angle=i*Mathf.PI/8;
   V dir=new V(Mathf.Sin(angle),0,Mathf.Cos(angle));
   for(float d=.6f;d<=2.65f;d+=.25f){
    V q=root+dir*d;
    if(!FishingWater(q.x,q.z,out float y)||Math.Abs(root.y-y)>2.1f)continue;
    // Start 35cm farther out so the floater and reel remain in water.
    V a=q+dir*.35f;
    if(!FishingWater(a.x,a.z,out y))continue;a.y=y;
    V b=a;
    for(float span=.25f;span<=4.5f;span+=.25f){
     V next=a+dir*span;
     if(!FishingWater(next.x,next.z,out float wy)||Math.Abs(wy-y)>.2f)break;
     next.y=wy;b=next;
    }
    if(V.Distance(a,b)<.75f)break;
    float cost=d-.18f*V.Dot(facing,dir)-.05f*V.Distance(a,b);
    if(cost<best){best=cost;near=a;far=b;}
    break;
   }
  }
  return best<float.PositiveInfinity;
 }
 bool AtFishingSpot {
  get {
   if(hero==null||InPark||ParkRiding||page!=0||inspect||hidden||WorkingHere||aboard||walletOpen||walking!=null||
    PrologueActive||InQuarry||CapitalExploring||Inside||!Ready||hp<=0)return false;
   if(!Safe&&ActiveEnemies!=null)foreach(var m in ActiveEnemies)
    if(m!=null&&m.obj&&m.obj.gameObject.activeInHierarchy&&m.hp>0&&m.down<=0&&(m.obj.position-hero.position).sqrMagnitude<25)return false;
   if(FishingActive||bucketMenu)return true;
   if(CurrentIsle>=0||FerryAloft)return false;
   if(fishAimFrame!=Time.frameCount||(hero.position-fishAimRoot).sqrMagnitude>.00001f){
    fishAimFrame=Time.frameCount;fishAimRoot=hero.position;
    fishAimValid=FindFishingAim(hero.position,hero.forward,out fishAimNear,out fishAimFar);
   }
   return fishAimValid;
  }
 }
 Rect FishButton=>Handheld?new Rect(W-attackPos.x-89,Ht-attackPos.y-57,178,114):new Rect(W-238,Ht-154,204,86);
 Rect FishExit=>new Rect(W-182,25,148,65);
 Rect FishMarket=>new Rect(W-211,112,177,63);
 bool bucketMenu;
 bool FishTouch(Vector2 q)=>bucketMenu||FishButton.Contains(q)||(FishingActive?FishExit.Contains(q):FishMarket.Contains(q));
 bool HasCatch=>Array.Exists(life.fishing.fish,n=>n>0);
 V fishOrigin;
 Quaternion startFacing;
 float formerOrbit,formerFov,fishTouchX,fishClock,fishPulse,crank,clickClock,fishShake;
 bool prize,record,tense,buttonReleased;
 int bestCm;
 readonly System.Random fishDice=new System.Random();
 void CancelFishing(){
  if(FishingActive||bucketMenu){
   orbit=formerOrbit;cam.fieldOfView=formerFov;hero.rotation=startFacing;
   if(tackle)tackle.gameObject.SetActive(false);
   clearWater.SetVector("_FloatWake",Vector4.zero);
   clearWater.SetVector("_Shoal",Vector4.zero);
   clearWater.SetVector("_Creel",Vector4.zero);
   FishBuzz(0);
  }
  bucketMenu=false;fishOwner=FishNone;castLine.Cancel();
 }

 // One finger controls casting and retrieval even if it slides off the button.
 bool FishInput(out bool held){
  held=false;
  if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.X))return false;
  bool seen=false;
  float x=fishTouchX;
  for(int i=0;i<Input.touchCount;i++){
   Touch t=Input.GetTouch(i);
   Vector2 pos=MapTouch(t.position);
   if(t.phase==TouchPhase.Began){
    if(FishingActive&&FishExit.Contains(pos))return false;
    if(fishOwner==FishNone&&FishButton.Contains(pos)){fishOwner=t.fingerId;fishTouchX=pos.x;}
   }
   if(fishOwner!=t.fingerId)continue;
   if(lookFinger==fishOwner)lookFinger=-1;
   if(t.phase==TouchPhase.Canceled)return false;
   x=pos.x;seen=true;held=t.phase!=TouchPhase.Ended;
  }
  if(fishOwner>=0&&!seen)return false;
  if(Input.touchCount==0&&Time.unscaledTime>=touchUntil&&Input.GetMouseButtonDown(0)){
   Vector2 pos=MapTouch(Input.mousePosition);
   if(FishingActive&&FishExit.Contains(pos))return false;
   if(fishOwner==FishNone&&FishButton.Contains(pos)){fishOwner=FishMouse;fishTouchX=pos.x;}
  }
  if(fishOwner==FishNone&&Input.GetKeyDown(KeyCode.F))fishOwner=FishKey;
  if(fishOwner==FishMouse){held=Input.GetMouseButton(0);x=MapTouch(Input.mousePosition).x;}
  if(fishOwner==FishKey)held=Input.GetKey(KeyCode.F);
  if(castLine.phase==CastPhase.Charge){
   castLine.aim=Clamp(fishOwner==FishKey?castLine.aim+Input.GetAxisRaw("Horizontal")*Time.deltaTime*2:(x-fishTouchX)/148,-1,1);
  }
  if(!held)fishOwner=FishNone;
  return true;
 }
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern void PortRumble(int pattern);
#endif
 void FishBuzz(int pattern){
#if UNITY_WEBGL && !UNITY_EDITOR
  PortRumble(pattern);
#elif UNITY_ANDROID || UNITY_IOS
  if(pattern==2||pattern==4)UnityEngine.Handheld.Vibrate();
#endif
 }
 void BeginAnglingView(){
  castLine.rodRank=Clamp(life.fishing.rodRank,0,2);
  fishNear=fishAimNear;fishFar=fishAimFar;
  V root=hero.position;
  openBay=root.x>=14.65f&&root.x<PierEnd&&Abs(root.z+31)<1.89f;
  if(openBay){
   fishNear=new V(root.x,BayY,Min(-33.68f,root.z-2.53f));
   fishFar=new V(root.x,BayY,-41.22f);
  }else if(fishNear.y>2){fishNear.y=fishFar.y=BayY;}
  fishDirection=Flat(fishFar-root).normalized;
  formerOrbit=orbit;formerFov=cam.fieldOfView;startFacing=hero.rotation;fishOrigin=hero.position;
  prize=record=false;velocity=V.zero;
  moveFinger=attackFinger=lookFinger=-1;drag=false;stick=Vector2.zero;touchHeld=false;
  lastRodEye=cam.transform.position;lastRodFocus=lastRodEye+cam.transform.forward*3;
  PrepareFishingGear();
 }
 void FishingTick(float dt){
  if(!AtFishingSpot){
   if(FishingActive||bucketMenu)CancelFishing();
   return;
  }
  if(bucketMenu){
   if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.X)){CancelFishing();return;}
   SwimInBucket();
   return;
  }
  if(!FishingActive&&FishCatchLocked(Time.unscaledTime,fishCatchAt)){fishOwner=FishNone;return;}
  if(!FishInput(out bool held)){
   if(FishingActive){CancelFishing();Talk("已收起鱼竿");}
   return;
  }
  var c=castLine;
  if(!FishingActive){
   if(!held)return;
    if(UsingSpear?act==Act.Spear:UsingPhoton?act==Act.Photon:UsingWheel?WheelBusy:UsingHammer?act==Act.Hammer:UsingIai?IaiBusy:blade.gameObject.activeSelf){fishOwner=FishNone;Talk("请先收起武器");return;}
   BeginAnglingView();
   fishClock=crank=clickClock=fishPulse=fishShake=0;
   tense=buttonReleased=false;
  }
  if(c.phase==CastPhase.Landed&&c.species<9&&c.elapsed<.55f&&c.elapsed+dt>=.55f){SampleSound(53,1,33);if(prize)Cue(18);}
  if(c.phase==CastPhase.Landed||c.phase==CastPhase.Lost){
   if(!held)buttonReleased=true;
   if(c.elapsed>.42f&&held&&buttonReleased){
    c.Cancel();fishClock=crank=clickClock=fishPulse=fishShake=0;
    prize=record=tense=buttonReleased=false;PrepareFishingGear();
   }
  }
  fishClock+=dt;fishPulse=Max(0,fishPulse-dt);fishShake=Max(0,fishShake-dt);
  var before=c.phase;
  if(before==CastPhase.Charge&&!held)
   c.Step(dt,false,2.1f+2.3f*(float)fishDice.NextDouble(),(float)fishDice.NextDouble(),(float)fishDice.NextDouble());
  else c.Step(dt,held,0);
  if(c.phase!=before)FishingEvent(c);
  if(c.phase==CastPhase.Reel){
   if(c.winding){
    crank+=dt*(10-4*c.run);clickClock-=dt;
    if(clickClock<=0){clickClock=.31f;SampleSound(48,2,22);}
   }
   if((c.tension>.77f||c.tension<.21f)&&!tense){FishBuzz(3);tense=true;}
   if(c.tension>.26f&&c.tension<.72f)tense=false;
  }
  if(c.Nibble>.72f&&fishPulse<=0){fishPulse=.27f;SampleSound(47,1,26);FishBuzz(1);}
  DrawFishingGear(dt);
 }
 void FishingEvent(FishingCast c){
  switch(c.phase){
   case CastPhase.Flight: SampleSound(45,1,57);break;
   case CastPhase.Wait: Splash(1);SampleSound(46,1,66);break;
   case CastPhase.Bite: Splash(.63f);SampleSound(47,1,68);FishBuzz(2);break;
   case CastPhase.Reel: fishShake=.21f;SampleSound(45,1,40);FishBuzz(1);break;
   case CastPhase.Lift: Splash(1.45f);SampleSound(50,1,72);FishBuzz(4);break;
   case CastPhase.Lost: SampleSound(51,1,48);FishBuzz(5);break;
   case CastPhase.Landed:
    if(c.species<9){SampleSound(52,1,74);BucketSpray();}else SampleSound(c.species==9||c.species==12?19:0,1,55);
    FishBuzz(1);
    fishCatchAt=Time.unscaledTime;
    prize=c.Collect(life.fishing,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    if(prize){
     string key="WhiteSail.best."+c.species;
     int old=PlayerPrefs.GetInt(key,0);
     record=c.species<EdibleFish&&c.cm>old;bestCm=Max(old,c.cm);
     if(record){PlayerPrefs.SetInt(key,bestCm);PlayerPrefs.Save();}
     if(c.species<EdibleFish)state.errands|=CaughtFish;
     RefreshCreel();Persist();
    }
    break;
  }
 }
}
