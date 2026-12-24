using System;
using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 [Serializable] public class FishSave {
  public int[] fish=new int[3];
  public long lastCatchMs;
 }
 static readonly int[] FishPrices={3,5,8};
 static readonly string[] FishNames={"沙丁鱼","海鲈","金枪鱼"};
 enum CastPhase { Idle, Charge, Flight, Wait, Bite, Reel, Landed, Lost }
 sealed class FishingCast {
  public CastPhase phase;
  public int species;
  public float elapsed,power,tension,progress;
  public string failure;
  float delay;
  public float Window=>1.55f-.22f*species;
  public void Cancel(){phase=CastPhase.Idle;}
  void Enter(CastPhase next){phase=next;elapsed=0;}
  void Lose(string why){failure=why;Enter(CastPhase.Lost);}
  public void Step(float dt,bool held,float waitSeconds){
   elapsed+=dt;
   switch(phase){
    case CastPhase.Idle:
     if(held){power=progress=tension=0;Enter(CastPhase.Charge);}
     break;
    case CastPhase.Charge:
     power=Math.Min(1,elapsed/1.5f);
     if(!held){
      species=power<.4f?0:power<.78f?1:2;
      delay=waitSeconds;Enter(CastPhase.Flight);
     }
     break;
    case CastPhase.Flight:
     if(held)Lose("抛竿时收线了");
     else if(elapsed>=.48f)Enter(CastPhase.Wait);
     break;
    case CastPhase.Wait:
     if(held)Lose("提竿太早了");
     else if(elapsed>=delay)Enter(CastPhase.Bite);
     break;
    case CastPhase.Bite:
     if(elapsed>=Window)Lose("错过了咬钩时机");
     else if(held){tension=.45f;Enter(CastPhase.Reel);}
     break;
    case CastPhase.Reel:
     float pull=(float)Math.Sin(elapsed*(3+species))*.11f;
     tension+=dt*((held?.42f+species*.13f:-.34f-species*.08f)+pull);
     if(tension>=1)Lose("张力过高，断线了");
     else if(tension<=0)Lose("鱼线太松，鱼脱钩了");
     else if(held){
      progress+=dt/(1.9f+species*.55f);
      if(progress>=1)Enter(CastPhase.Landed);
     }
     break;
   }
  }
  public bool Collect(FishSave bag,long now){
   if(phase!=CastPhase.Landed)return false;
   Cancel();
   if(bag.fish[species]>=9999||now-bag.lastCatchMs<4000)return false;
   bag.fish[species]++;bag.lastCatchMs=now;
   return true;
  }
 }
 static bool SellFish(FishSave bag,int index,ref float cash){
  if(index<0||index>=3||bag.fish[index]<=0||cash>9999999-FishPrices[index])return false;
  bag.fish[index]--;cash+=FishPrices[index];return true;
 }

 readonly FishingCast castLine=new FishingCast();
 Transform fishRod,fishFloat,fishCord;
 float formerOrbit;
 V fishOrigin;
 const int FishNone=-1,FishMouse=-2,FishKey=-3;
 int fishOwner=FishNone;
 bool FishingActive=>castLine.phase!=CastPhase.Idle;
 bool AtFishingSpot=>page==0&&!inspect&&!hidden&&!aboard&&!walletOpen&&walking==null
  &&hero.position.x>=21.1f&&hero.position.x<=24.7f&&Math.Abs(hero.position.z+31)<1.9f
  &&Ready&&hp>0;
 Rect FishButton=>new Rect(Mathf.Max(W*.5f+72,W*.56f),Ht-216,150,72);
 Rect FishExit=>new Rect(FishButton.x,Ht-337,150,66);
 void CancelFishing(){
  if(FishingActive)orbit=formerOrbit;
  fishOwner=FishNone;castLine.Cancel();
  if(fishRod!=null){
   fishRod.gameObject.SetActive(false);
   fishFloat.gameObject.SetActive(false);
   fishCord.gameObject.SetActive(false);
  }
 }

 // Capture one press until release, even if the finger slides off the button.
 bool FishInput(out bool held){
  held=false;
  if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.X))return false;
  bool seen=false;
  for(int i=0;i<Input.touchCount;i++){
   Touch t=Input.GetTouch(i);
   if(t.phase==TouchPhase.Began){
    Vector2 pos=MapTouch(t.position);
    if(FishingActive&&FishExit.Contains(pos))return false;
    if(fishOwner==FishNone&&FishButton.Contains(pos))fishOwner=t.fingerId;
   }
   if(fishOwner!=t.fingerId)continue;
   if(lookFinger==fishOwner)lookFinger=-1;
   if(t.phase==TouchPhase.Canceled)return false;
   seen=true;held=t.phase!=TouchPhase.Ended;
  }
  if(fishOwner>=0&&!seen)return false;
  if(Input.touchCount==0&&Time.unscaledTime>=touchUntil&&Input.GetMouseButtonDown(0)){
   Vector2 pos=MapTouch(Input.mousePosition);
   if(FishingActive&&FishExit.Contains(pos))return false;
   if(fishOwner==FishNone&&FishButton.Contains(pos))fishOwner=FishMouse;
  }
  if(fishOwner==FishNone&&Input.GetKeyDown(KeyCode.F))fishOwner=FishKey;
  if(fishOwner==FishMouse)held=Input.GetMouseButton(0);
  if(fishOwner==FishKey)held=Input.GetKey(KeyCode.F);
  if(!held)fishOwner=FishNone;
  return true;
 }
 void FishingTick(float dt){
  if(!AtFishingSpot||FishingActive&&((hero.position-fishOrigin).sqrMagnitude>.25f||blade.gameObject.activeSelf)){
   if(FishingActive)CancelFishing();
   return;
  }
  if(!FishInput(out bool held)){
   if(FishingActive){CancelFishing();Talk("已收起鱼竿");}
   return;
  }
  if(!FishingActive){
   if(!held)return;
   if(blade.gameObject.activeSelf){fishOwner=FishNone;Talk("请先收起武器");return;}
   formerOrbit=orbit;fishOrigin=hero.position;
   PrepareFishingGear();
  }
  orbit=101;hero.rotation=Quaternion.Euler(0,90,0);
  castLine.Step(dt,held,castLine.phase==CastPhase.Charge&&!held?UnityEngine.Random.Range(1.6f,3.8f):0);
  if(castLine.phase==CastPhase.Lost){
   Talk(castLine.failure);CancelFishing();return;
  }
  if(castLine.phase==CastPhase.Landed){
   int i=castLine.species;
   bool caught=castLine.Collect(life.fishing,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
   orbit=formerOrbit;CancelFishing();
   if(caught){Talk(FishNames[i]+" +1 · 已放入鱼篓");Persist();}
   else Talk("鱼篓已满或时间异常，已放生");
   return;
  }
  DrawFishingGear();
 }

 void PrepareFishingGear(){
  if(fishRod==null){
   var rod=new Form();
   rod.Pipe(V.back*.28f,V.forward*.28f,.041f,.035f,Hex(0xa96737));
   rod.Pipe(V.forward*.28f,V.forward*2.3f,.034f,.011f,Hex(0x24435b));
   for(int k=0;k<5;k++){
    V p=V.forward*(.28f+.49f*k);
    rod.Pipe(p,p+V.forward*.055f,.039f-.005f*k,.039f-.005f*k,gold);
   }
   rod.Ball(new V(0,-.08f,.15f),new V(.055f,.09f,.09f),gold);
   fishRod=rod.Finish("Pier rod",transform,toon);
   var bob=new Form();
   bob.Ball(V.zero,new V(.13f,.16f,.13f),cream);
   bob.Ball(V.up*.09f,new V(.125f,.115f,.125f),Hex(0xff4134));
   bob.Pipe(V.up*.16f,V.up*.34f,.026f,.022f,gold);
   fishFloat=bob.Finish("Bite float",transform,toon);
   var cord=new Form();
   cord.Pipe(V.zero,V.forward,.008f,.008f,cream,5);
   fishCord=cord.Finish("Fishing line",transform,toon);
  }
  fishRod.gameObject.SetActive(true);
 }
 void DrawFishingGear(){
  var c=castLine;
  float flight=c.phase==CastPhase.Flight?Mathf.Clamp01(c.elapsed/.48f):1;
  bool outAtSea=c.phase!=CastPhase.Charge;
  float pitch=outAtSea?Mathf.Lerp(105,18,flight)+c.tension*38:32+73*c.power;
  fishRod.SetPositionAndRotation(blade.parent.position,Quaternion.Euler(-pitch,90,0));
  fishFloat.gameObject.SetActive(outAtSea);fishCord.gameObject.SetActive(outAtSea);
  if(!outAtSea)return;
  V tip=fishRod.position+fishRod.forward*2.3f;
  float dip=c.phase==CastPhase.Bite?.31f:0;
  V target=new V(Mathf.Lerp(27.6f+4*c.power,25.35f,c.progress),
   2.73f+.043f*Mathf.Sin(time*5)-dip,fishOrigin.z+.32f*Mathf.Sin(time*3));
  V end=V.Lerp(tip,target,flight)+V.up*(6*flight*(1-flight));
  fishFloat.position=end;
  V line=end-tip;
  fishCord.SetPositionAndRotation(tip,line.sqrMagnitude>.00001f?Quaternion.LookRotation(line):Quaternion.identity);
  fishCord.localScale=new V(1,1,line.magnitude);
 }

 bool FishingHUD(){
  if(!AtFishingSpot){
   if(!aboard&&hero.position.x>=8&&hero.position.x<21.1f&&Math.Abs(hero.position.z+31)<2.5f)
    Text("沿栈桥向东 · 尽头可钓鱼",W/2-148,Ht-286,18,cream,true,296);
   return false;
  }
  var c=castLine;
  Rect a=FishButton,b=FishExit;
  float x=a.x-298;
  string label="按住 F · 抛竿",hint="白帆钓点 · 按住蓄力，松手抛竿";
  float meter=0;
  if(!FishingActive){
   for(int i=0;i<3;i++){
    int n=life.fishing.fish[i];
    if(Btn(x+i*150,b.y,144,b.height,FishNames[i]+" ×"+n+" 卖 "+FishPrices[i],n>0)){
     if(SellFish(life.fishing,i,ref state.cash)){Talk("卖出 "+FishNames[i]+" +"+FishPrices[i]+" 金币");Persist();}
     else Talk(n==0?"鱼篓里没有这种鱼":"金币已达上限");
    }
   }
  }else{
   Box(b,night);Text("收竿 · X",b.x,b.center.y,20,cream,true,b.width);
   switch(c.phase){
    case CastPhase.Charge:
     meter=c.power;label="松手抛竿";
     hint="蓄力 "+(int)(100*meter)+"% · "+FishNames[meter<.4f?0:meter<.78f?1:2];break;
    case CastPhase.Flight:case CastPhase.Wait:
     label="提竿 · F";hint="等浮漂下沉再提竿";break;
    case CastPhase.Bite:
     label="立即提竿 F";hint="咬钩了！";meter=1-c.elapsed/c.Window;break;
    case CastPhase.Reel:
     label=fishOwner==FishNone?"按住收线 F":"松开卸力";
     hint=FishNames[c.species]+"  收线 "+(int)(100*c.progress)+"% · 张力 "+(int)(100*c.tension)+"%";
     meter=c.tension;break;
   }
  }
  Box(new Rect(x,a.y,290,a.height),night);
  Text(hint,x,a.y+24,16,cream,true,290);
  Box(new Rect(x+11,a.y+48,268,10),night,5);
  if(meter>.01f)Box(new Rect(x+11,a.y+48,268*meter,10),c.phase==CastPhase.Reel&&(meter<.22f||meter>.78f)?hot:mint,5);
  Box(a,c.phase==CastPhase.Bite?Hex(0xc74928):Hex(0x147974));
  Text(label,a.x,a.center.y,20,Color.white,true,a.width);
  return true;
 }
}
