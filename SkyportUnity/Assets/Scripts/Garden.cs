using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 readonly string[] varieties={"pumpkin","wheat","corn","radish"};
 readonly string[] varietyNames={"南瓜","小麦","玉米","萝卜"};
 readonly int[] growSecs={60,65,90,75},pricesFarm={4,3,4,3};
 int variety,aim=-1,locked=-1;long lockedCycle;string intent;
 float swing;V started;
 readonly V[] centers=new V[9];
 Transform edge,implement;
 bool InBed=>Abs(hero.position.x+8)<3.18f&&Abs(hero.position.z+12)<3.23f;
 bool AtPump=>V.Distance(hero.position,At(-9.45f,-15.75f))<1.65f;
 ItemStack Can=>life.items.stacks.Find(s=>s.itemId==ItemIds.WateringCan);
 int SeedCount(int k)=>life.items.stacks.Find(s=>s.itemId=="seed_"+varieties[k])?.count??0;
 int SeedInBag(){
  if(SeedCount(variety)>0)return variety;
  for(int i=0;i<4;i++)if(SeedCount(i)>0)return i;
  return -1;
 }
 void CancelGarden(){locked=-1;swing=0;intent=null;}
 string ToolFor(int i){
  if(i==-2)return ItemIds.WateringCan;
  if(i<0)return "";
  var p=life.farm.plots[i];
  if(p.Status(FarmNow())==FarmStatus.Mature)return ItemIds.Hoe;
  if(p.dry)return ItemIds.WateringCan;
  return p.readyAtMs>0?"":!p.tilled?ItemIds.Hoe:"seed_"+varieties[variety];
 }
 string GardenVerb(int i){
  if(Can==null)return "缺少水壶";
  if(i==-2)return Can.water==Can.capacity?"水壶已满":"接满水";
  if(i<0)return "靠近田地";
  var p=life.farm.plots[i];
  if(p.Status(FarmNow())==FarmStatus.Mature)return "收获"+FarmName(p.cropId);
  if(p.dry)return Can.water<1?"水桶接水":"浇水";
  if(p.readyAtMs>0)return Max(1,CeilToInt((p.readyAtMs-FarmNow())/1000f))+" 秒";
  return !p.tilled?"翻土":SeedCount(variety)==0?"选种":"种"+varietyNames[variety];
 }
 void BeginGarden(){
  if(locked!=-1||aim==-1||!GardenContext||!Ready||Can==null)return;
  intent=ToolFor(aim);
  if(intent==""){Talk(FarmName(life.farm.plots[aim].cropId)+"还要 "+GardenVerb(aim)+"，可以先照看别的地。");return;}
  if(intent.StartsWith("seed_")&&SeedCount(variety)==0){OpenSeedShop();return;}
  if(aim==-2&&Can.water==Can.capacity){Talk("水壶已满，走进菜园即可种植");return;}
  locked=aim;started=hero.position;swing=0;
  lockedCycle=aim<0?0:life.farm.plots[aim].cycle;
  if(aim>=0) {
   V delta=Flat(centers[aim]-hero.position);
   if(delta.sqrMagnitude>.01f)hero.rotation=Quaternion.LookRotation(delta);
  }
 }
 void GardenTick(float dt){
  aim=-1;
  if(edge==null)return;
  if(GardenContext){
   if(InBed){
    if(!FarmAim.TryFindPlot(hero.position,hero.forward,centers,out aim)){
     // Permit side and rear beds when the player is on top of a row.
     float best=1.95f*1.95f;
     for(int j=0;j<centers.Length;j++){
      float dist=Flat(centers[j]-hero.position).sqrMagnitude;
      if(dist<best){best=dist;aim=j;}
     }
    }
    if(locked>=0)aim=locked;
    if(locked<0){int best=SeedInBag();if(best>=0)variety=best;}
   }else if(AtPump)aim=-2;
  }
  edge.gameObject.SetActive(aim>=0);
  if(aim>=0)edge.position=centers[aim]+V.up*.18f;
  if(locked!=-1){
   if(aim!=locked||V.Distance(hero.position,started)>.22f||!Ready||Input.GetKeyDown(KeyCode.Escape))CancelGarden();
   else{
    var prev=swing;swing+=dt;
    if(prev<.28f&&swing>=.28f){
     int id=locked;
     if(id<0||life.farm.plots[id].cycle==lockedCycle&&ToolFor(id)==intent)CommitGarden(id,intent);
    }
    if(swing>=.56f)CancelGarden();
   }
  }
  bool show=GardenContext&&aim>=0&&Ready&&(locked>=0?intent:ToolFor(aim))==ItemIds.Hoe;
  implement.gameObject.SetActive(show);
  if(show){
   V tip=centers[aim]+V.up*.17f;
   implement.rotation=Quaternion.LookRotation(V.Slerp(hero.forward+V.up*.35f,tip-implement.position,Sin(PI*swing/.56f)));
   implement.localScale=new V(1,1,Lerp(.86f,V.Distance(tip,implement.position),Sin(PI*swing/.56f)));
  }
  FieldMotion();
 }
 void FillCan(ItemStack can){
  can.water=can.capacity;SampleSound(52,1,46);Talk("从田边木桶接满 "+can.water+" 份水");Persist();
 }
 void CommitGarden(int id,string tool){
  var bag=life.items;
  var hand=bag.stacks.Find(s=>s.itemId==tool);
  if(hand==null){Talk("请选择工具");return;}
  if(id==-2){
   if(tool!=ItemIds.WateringCan||!AtPump)return;
   FillCan(hand);return;
  }
  var p=life.farm.plots[id];var now=FarmNow();
  if(p.Status(now)==FarmStatus.Mature){
   if(tool!=ItemIds.Hoe){Talk("选锄镰采收");return;}
   int k=System.Array.IndexOf(varieties,p.cropId);
   int n=FarmYield(p.cropId);
   if((k>0?life.produce[k-1]:life.stock[FarmStockIndex(p.cropId)])>9999-n){Talk("背包满了，请先卖货");return;}
   var r=life.farm.TryHarvest(id,now,p.cycle);if(!r.Success)return;
   if(k>0)life.produce[k-1]+=n;else life.stock[FarmStockIndex(r.cropId)]+=n;
   state.errands|=FirstCrop;Cue(7);Talk("收获 "+FarmName(r.cropId)+" × "+n+"，可出售或加工");
  }else if(p.dry){
   if(tool!=ItemIds.WateringCan){Talk("选择水壶浇水");return;}
   if(hand.water==0){FillCan(hand);return;}
   hand.water--;p.dry=false;p.readyAtMs=now+growSecs[System.Array.IndexOf(varieties,p.cropId)]*1000L;
   SampleSound(52,1,40);Talk(FarmName(p.cropId)+"已浇水，"+growSecs[System.Array.IndexOf(varieties,p.cropId)]+" 秒后收获");
  }else if(p.readyAtMs!=0){Talk(GardenVerb(id));return;}
  else if(!p.tilled){
   if(tool!=ItemIds.Hoe){Talk("先选锄镰翻土");return;}
   p.tilled=true;Cue(3);Talk("土已松开，点下方种子换品种");
  }else{
   if(tool!="seed_"+varieties[variety]){Talk("在下方选择种子");return;}
   if(bag.Validate()!=ItemError.None)return;
   var r=life.farm.TryPlant(id,varieties[variety],now,growSecs[variety]*1000L,p.cycle);
   if(!r.Success)return;
   bag.TryConsume(hand.stackId,1);p.dry=true;Talk("已播种，浇水后开始生长");
  }
  RefreshFarmArt();Persist();
 }
 void ChooseSeed(int k,bool buy){
  var bag=life.items;string name="seed_"+varieties[k];
  if(bag.Validate()!=ItemError.None)return;
  if(buy){
   if(state.cash<2){Talk("两金币可买三粒");return;}
   if(bag.TryAdd(new ItemStack{itemId=name,stackId=name,count=3})!=ItemError.None)return;
   state.cash-=2;
  }
  var seed=bag.stacks.Find(s=>s.itemId==name);
  if(seed==null){Talk("没有这种种子");return;}
  variety=k;if(buy)Persist();Talk("已选 "+varietyNames[k]+"，剩 "+seed.count+" 粒");
 }
 void OpenSeedShop(){location=Place("field");page=5;}
 void GardenShop(){
  float x=(W-610)/2,y=(Ht-528)/2;
  Text("靠近地块，按右下角依次翻土、播种、浇水、收获",x+24,y+99,18,mint,false,564);
  for(int i=0;i<4;i++){
   int k=i;var stack=life.items.stacks.Find(s=>s.itemId=="seed_"+varieties[k]);
   float top=y+128+70*i;
   Text(varietyNames[i]+"  ×"+(stack?.count??0)+"    "+growSecs[i]+" 秒",x+24,top+25,18,cream);
   if(Btn(x+225,top,130,52,"选种",variety==i))ChooseSeed(i,false);
   if(Btn(x+365,top,220,52,"买 3 粒 · 2 金"))ChooseSeed(i,true);
  }
  Text("水用完可原地接满。玉米可在猪栏磨成饲料。",x+26,y+427,17,cream);
  if(Btn(x+24,y+453,560,52,InBed?"返回菜园":"走进菜园",true)){page=0;if(!InBed)Navigate(BedGate());}
 }
#if UNITY_STANDALONE
 void GardenQA(){
  var original=state;
  try{
   state=new Save();life.farm=new FarmState();life.farm.TryMigrateLegacy(life.ready);state.cash=10;
   GrantStarterKit();
   for(int k=0;k<4;k++){
    ChooseSeed(k,k>0);CommitGarden(k,"hoe");CommitGarden(k,"seed_"+varieties[k]);
    var p=life.farm.plots[k];if(!p.dry||p.Status(p.readyAtMs+1)!=FarmStatus.Growing)throw new System.Exception("dry crop");
    CommitGarden(k,"watering_can");if(p.dry)throw new System.Exception("water");
    p.readyAtMs=FarmNow()-1;CommitGarden(k,"hoe");
    if((k==0?life.stock[0]:life.produce[k-1])!=3)throw new System.Exception("yield");
   }
   Debug.Log("Garden QA PASS");
  }finally{state=original;variety=0;}
 }
#endif
}
