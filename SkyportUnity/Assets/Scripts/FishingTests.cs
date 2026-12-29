#if UNITY_STANDALONE
public partial class Pass {
 void FishingQA(){
  CheckFishingRules();
  var save=new Save{life=new Life{fishing=new FishSave{fish=new[]{1,2,3},lastCatchMs=1800000000000L}}};
  var copy=UnityEngine.JsonUtility.FromJson<Save>(UnityEngine.JsonUtility.ToJson(save));
  if(copy.life.fishing.fish[2]!=3||copy.life.fishing.lastCatchMs!=1800000000000L)
   throw new System.Exception("Fishing JSON round trip");
  UnityEngine.Debug.Log("FISHING QA PASS");
 }
 static void CheckFishingRules(){
  void Check(bool ok,string why){if(!ok)throw new System.Exception("Fishing: "+why);}
  var legacy=new FishSave{fish=new[]{2,3,4}};
  legacy.Upgrade();
  Check(legacy.fish.Length==CatchCount&&legacy.fish[2]==4&&legacy.fish[3]==0,"upgrade");
  var bag=new FishSave();
  float cash=0;
  bool[] found=new bool[CatchCount];
  for(int lane=0;lane<3;lane++){
   int total=0;
   for(int i=0;i<CatchCount;i++)total+=Shoals[lane,i];
   Check(total==100,"weights");
   for(int index=0;index<100;index++){
    float roll=(index+.5f)/100;
    var c=new FishingCast();
    c.Step(.01f,true,0);c.Step(.25f+.55f*lane,false,2.3f,roll,1);
    int k=c.species;found[k]=true;
    c.Step(1.1f,false,0);c.Step(2.31f,false,0);
    Check(c.phase==CastPhase.Bite&&c.cm==Longest[k],"size and bite");
    c.Step(.22f,true,0);bool hold=true;
    for(int n=0;n<1200&&c.phase==CastPhase.Reel;n++){
     if(c.tension>.69f)hold=false;
     if(c.tension<.32f)hold=true;
     c.Step(.03f,hold,0);
    }
    Check(c.phase==CastPhase.Lift&&!c.Collect(bag,10000),"lift "+k);
    c.Step(2.4f,false,0);Check(c.phase==CastPhase.Drop,"release");
    c.Step(1.2f,false,0);
    long now=bag.lastCatchMs+5000;
    Check(c.Collect(bag,now)&&!c.Collect(bag,now+5000)&&bag.fish[k]==1,"one award");
    Check((MealFish(bag)>=0)==(k<EdibleFish),"recipe");
    float old=cash;
    if(FishPrices[k]>0)Check(SellFish(bag,k,ref cash)&&!SellFish(bag,k,ref cash)&&cash==old+FishPrices[k],"sale");
    else{Check(!SellFish(bag,k,ref cash),"no sale");bag.fish[k]--;}
   }
  }
  Check(System.Array.TrueForAll(found,v=>v),"reachable");
  FishingCast Start(int kind){
   var c=new FishingCast();
   c.Step(.02f,true,0);c.Step(.25f+.55f*kind,false,1.6f,.15f);
   Check(c.species==kind&&c.phase==CastPhase.Flight,"cast distance");
   c.Step(1.1f,false,0);Check(c.phase==CastPhase.Wait,"float");return c;
  }
  FishingCast Hook(int kind){
   var c=Start(kind);c.Step(1.61f,false,0);c.Step(.1f,true,0);
   Check(c.phase==CastPhase.Reel,"hook");return c;
  }
  foreach(bool held in new[]{true,false}){
   var lost=Hook(2);
   for(int n=0;n<140;n++)lost.Step(.05f,held,0);
   Check(lost.phase==CastPhase.Lost&&!lost.Collect(bag,50000),"line failure");
  }
  cash=16;
  Check(UpgradeRod(bag,ref cash)&&cash==4&&bag.rodRank==1&&!UpgradeRod(bag,ref cash),"rod purchase");
  cash=30;Check(UpgradeRod(bag,ref cash)&&cash==0&&bag.rodRank==2&&!UpgradeRod(bag,ref cash),"rod cap");
  var target=new FishingCast{rodRank=2,power=.6f};Check(target.TargetSpecies==2,"upgraded target fish");
  Check(FishCatchLocked(10f,10f)&&FishCatchLocked(10.299f,10f)&&!FishCatchLocked(10.3f,10f),"0.3 second catch lock");
  var early=Start(0);early.Step(.1f,true,0);
  Check(early.phase==CastPhase.Lost,"early hook");
  var late=Start(2);late.Step(2,false,0);late.Step(late.Window,true,0);
  Check(late.phase==CastPhase.Lost,"missed hook");
  foreach(var c in new[]{Start(0),Hook(1),Hook(2)}){
   c.Cancel();c.Cancel();c.Step(20,false,0);
   Check(c.phase==CastPhase.Idle&&!c.Collect(bag,50000),"cancel or suspend");
  }
 }
}
#endif
