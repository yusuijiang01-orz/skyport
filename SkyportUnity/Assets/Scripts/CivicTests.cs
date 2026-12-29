#if UNITY_STANDALONE
using UnityEngine;
public partial class Pass {
 void CivicQA(){
  QuarryQA();
  FarmModelTests.RunAll();
  HousingQA();ShopQA();GardenQA();FishingQA();PigQA();
  FarmAimTests.RunAll();
  ItemsTests.RunAll();
  void Check(bool ok,string name){if(!ok)Debug.LogError("Civic failed "+name);}
  var farmSave=new Save{life=new Life()};farmSave.life.farm=new FarmState();
  Check(farmSave.life.farm.TryMigrateLegacy(farmSave.life.ready)==FarmError.None,"farm save migration");
  long farmNow=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
  FarmResult farmPlant=farmSave.life.farm.TryPlant(4,FarmCrop.Wheat,farmNow,60000,0);
  var farmReload=UnityEngine.JsonUtility.FromJson<Save>(UnityEngine.JsonUtility.ToJson(farmSave));
  Check(farmReload?.life?.farm?.plots?.Length==9&&farmReload.life.farm.plots[4].cycle==farmPlant.cycle&&farmReload.life.farm.plots[4].readyAtMs==farmPlant.readyAtMs,"farm JSON roundtrip");
  var inventorySave=new Save{life=new Life()};
  inventorySave.life.items.TryAdd(new ItemStack{itemId=ItemIds.Hoe,stackId="qa-hoe",count=1,durability=6,maxDurability=10});
  inventorySave.life.items.TryBind(0,"qa-hoe");inventorySave.life.items.TrySelect(0);
  var inventoryReload=UnityEngine.JsonUtility.FromJson<Save>(UnityEngine.JsonUtility.ToJson(inventorySave));
  Check(inventoryReload?.life?.items?.Validate()==ItemError.None&&inventoryReload.life.items.hotbar.slots[0]=="qa-hoe"&&inventoryReload.life.items.stacks[0].durability==6,"item and hotbar JSON roundtrip");
  Save originalState=state;bool wasChecking=checking;state=new Save();
  bool granted=GrantStarterKit();bool replay=GrantStarterKit();
  Check(granted&&!replay&&life.starterClaimed&&life.itemSchema==1&&life.items.stacks.Count==6&&SeedCount(1)==3&&SeedCount(2)==3&&SeedCount(3)==3&&!HasShortcuts&&
   life.items.stacks[0].itemId==ItemIds.Hoe&&life.items.stacks[1].itemId==ItemIds.WateringCan&&
   life.items.stacks[2].itemId==ItemIds.SeedPumpkin&&life.items.stacks[2].count==3&&life.items.Validate()==ItemError.None,
   "starter kit is granted once");
  state=originalState;checking=wasChecking;
  orbit=0;
  BeginLook(7,new Vector2(W*.5f,Ht*.5f));
  Check(lookFinger==-1,"center ignored");
  Vector2 q=new Vector2(W*.64f,Ht*.5f);
  BeginLook(8,q);MoveLook(q+Vector2.right*6);
  Check(lookFinger==8&&orbit==0,"look dead zone");
  MoveLook(q+Vector2.right*116);
  Check(Mathf.Abs(orbit-21)<.001f,"swipe");
  orbit=0;lookFinger=-1;
  life.ready=new long[3];life.stock=new int[3];life.farm=new FarmState();
  Check(life.farm.TryMigrateLegacy(life.ready)==FarmError.None,"new farm init");
  state.cash=100;Harvest(0);Check(life.farm.plots[0].Status(FarmNow())==FarmStatus.Growing,"legacy venue plants shared farm");
  life.farm.plots[0].readyAtMs=FarmNow()-1;Harvest(0);
  Check(life.stock[0]==3&&life.farm.plots[0].Status(FarmNow())==FarmStatus.Idle&&life.ready[0]==0,"legacy venue harvests shared farm once");
  life.shops=1;Consign(true);life.nextSale=Now-1;float money=state.cash;
  Retail();Check(state.cash>money&&life.inventory==3*data.sale[0]-3,"store");
  life.gear=1;ListGear();life.auctionEnd=Now-1;money=state.cash;Auction();Auction();
  Check(life.gear==0&&life.auctionEnd==0&&state.cash-money==life.bid,"one auction payout");
  life.yacht=true;DayLife();Check(cruiser.gameObject.activeSelf,"boat");
  foreach(var v in data.venues){
   bool near=false;
   for(int j=-4;j<=4;j++)for(int k=-4;k<=4;k++){
    float x=v.x+j*.4f,z=v.z+k*.4f;
    if(!Free(x,z))continue;
    bool closest=true;
    foreach(var other in data.venues)if(other!=v&&(other.point-At(x,z)).sqrMagnitude<(v.point-At(x,z)).sqrMagnitude)closest=false;
    near|=closest;
   }
   Check(near,v.id);
  }
  RouteQA();
  Debug.Log("Civic QA finished");
 }
}
#endif

