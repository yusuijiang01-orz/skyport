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
  FishingCast Start(int kind){
   var c=new FishingCast();
   c.Step(.02f,true,0);
   c.Step(.25f+.55f*kind,false,1.6f);
   Check(c.species==kind&&c.phase==CastPhase.Flight,"cast distance");
   c.Step(.5f,false,0);
   Check(c.phase==CastPhase.Wait,"float");
   return c;
  }
  FishingCast Hook(int kind){
   var c=Start(kind);
   c.Step(1.61f,false,0);
   Check(c.phase==CastPhase.Bite,"bite");
   c.Step(.1f,true,0);
   Check(c.phase==CastPhase.Reel,"hook");
   return c;
  }
  var bag=new FishSave();
  float cash=0;
  for(int i=0;i<3;i++){
   var c=Hook(i);
   bool hold=true;
   for(int frame=0;frame<600&&c.phase==CastPhase.Reel;frame++){
    if(c.tension>.73f)hold=false;
    if(c.tension<.35f)hold=true;
    c.Step(.02f,hold,0);
   }
   long now=10000+5000*i;
   Check(c.Collect(bag,now)&&!c.Collect(bag,now+5000)&&bag.fish[i]==1,"single reward");
   Check(SellFish(bag,i,ref cash)&&!SellFish(bag,i,ref cash),"sale");
   foreach(bool held in new[]{true,false}){
    var lost=Hook(i);
    for(int n=0;n<100;n++)lost.Step(.05f,held,0);
    Check(lost.phase==CastPhase.Lost&&!lost.Collect(bag,now+5000),"line failure");
   }
  }
  Check(cash==16,"prices");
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
