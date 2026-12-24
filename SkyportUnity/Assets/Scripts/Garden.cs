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
 string Equipped(){
  var bag=life.items;
  var key=bag.hotbar.slots[bag.hotbar.selected];
  return bag.stacks.Find(x=>x.stackId==key)?.itemId??"";
 }
 bool InBed=>Abs(hero.position.x+8)<3&&Abs(hero.position.z+12)<3;
 bool AtPump=>V.Distance(hero.position,At(-9.45f,-15.75f))<1.65f;
 void CancelGarden(){locked=-1;swing=0;}
 string GardenVerb(int i){
  if(i==-2)return "装满水壶";
  var p=life.farm.plots[i];
  if(p.Status(FarmNow())==FarmStatus.Mature)return "割取 "+FarmName(p.cropId);
  if(p.dry)return "浇水";
  if(p.readyAtMs>0)return "生长中 "+Max(0,CeilToInt((p.readyAtMs-FarmNow())/1000f))+" 秒";
  return p.tilled?"播种 "+varietyNames[variety]:"翻土";
 }
 void BeginGarden(){
  if(locked!=-1||aim==-1||!Ready)return;
  locked=aim;started=hero.position;swing=0;intent=Equipped();
  lockedCycle=aim<0?0:life.farm.plots[aim].cycle;
 }
 void GardenTick(float dt){
  aim=-1;
  if(edge==null)return;
  var equipped=Equipped();
  for(int k=0;k<4;k++)if(equipped=="seed_"+varieties[k])variety=k;
  if(page==0&&!inspect&&walking==null){
   if(InBed)FarmAim.TryFindPlot(hero.position,hero.forward,centers,out aim);
   else if(AtPump&&Equipped()==ItemIds.WateringCan)aim=-2;
  }
  edge.gameObject.SetActive(aim>=0);
  if(aim>=0)edge.position=centers[aim]+V.up*.18f;
  if(Input.GetKeyDown(KeyCode.F))BeginGarden();
  if(locked!=-1){
   if(aim!=locked||V.Distance(hero.position,started)>.22f||!Ready||intent!=Equipped()||Input.GetKeyDown(KeyCode.Escape)){CancelGarden();return;}
   var prev=swing;swing+=dt;
   if(prev<.28f&&swing>=.28f){
    int id=locked;
    if(id<0||life.farm.plots[id].cycle==lockedCycle)CommitGarden(id,intent);
   }
   if(swing>=.56f)CancelGarden();
  }
  bool show=InBed&&Ready&&Equipped()==ItemIds.Hoe;
  implement.gameObject.SetActive(show);
  if(show){
   V tip=aim>=0?centers[aim]+V.up*.17f:hero.position+hero.forward;
   implement.rotation=Quaternion.LookRotation(V.Slerp(hero.forward+V.up*.35f,tip-implement.position,Sin(PI*swing/.56f)));
   implement.localScale=new V(1,1,Lerp(.86f,V.Distance(tip,implement.position),Sin(PI*swing/.56f)));
  }
 }
 bool GardenHUD(){
  if(!InBed&&aim!=-2)return false;
  if(aim==-1){Text("面对地块，靠近后使用工具",W/2-155,Ht-180,18,cream,true,310);return true;}
  if(Btn(W/2-115,Ht-208,230,56,locked!=-1?"操作中…":GardenVerb(aim),true))BeginGarden();
  return true;
 }
 void CommitGarden(int id,string tool){
  var bag=life.items;
  var hand=bag.stacks.Find(s=>s.itemId==tool);
  if(hand==null){Talk("请选择工具");return;}
  if(id==-2){
   if(tool!=ItemIds.WateringCan||!AtPump)return;
   hand.water=hand.capacity;Talk("水壶已装满");Persist();return;
  }
  var p=life.farm.plots[id];var now=FarmNow();
  if(p.Status(now)==FarmStatus.Mature){
   if(tool!=ItemIds.Hoe){Talk("选锄镰采收");return;}
   int k=System.Array.IndexOf(varieties,p.cropId);
   int n=FarmYield(p.cropId);
   if((k>0?life.produce[k-1]:life.stock[FarmStockIndex(p.cropId)])>9999-n){Talk("背包满了，请先卖货");return;}
   var r=life.farm.TryHarvest(id,now,p.cycle);if(!r.Success)return;
   if(k>0)life.produce[k-1]+=n;else life.stock[FarmStockIndex(r.cropId)]+=n;
   Talk("收获 "+FarmName(r.cropId)+" × "+n);
  }else if(p.dry){
   if(tool!=ItemIds.WateringCan){Talk("选择水壶浇水");return;}
   if(hand.water==0){Talk("水壶已空，去南门左侧水桶补水");return;}
   hand.water--;p.dry=false;p.readyAtMs=now+growSecs[System.Array.IndexOf(varieties,p.cropId)]*1000L;
   Talk("湿土 · 剩水 "+hand.water);
  }else if(p.readyAtMs!=0){Talk(GardenVerb(id));return;}
  else if(!p.tilled){
   if(tool!=ItemIds.Hoe){Talk("先选锄镰翻土");return;}
   p.tilled=true;Talk("已翻土，选择种子");
  }else{
   if(tool!="seed_"+varieties[variety]){Talk("在农场门口换种子，选种子槽播种");return;}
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
  int slot=System.Array.IndexOf(bag.hotbar.slots,seed.stackId);
  if(slot<0){
   slot=System.Array.FindIndex(bag.hotbar.slots,x=>string.IsNullOrEmpty(x)||bag.stacks.Exists(s=>s.stackId==x&&s.itemId.StartsWith("seed_")));
   if(slot<0)return;
   bag.TryBind(slot,seed.stackId);
  }
  bag.TrySelect(slot);variety=k;Persist();Talk("已选 "+varietyNames[k]);
 }
 void GardenShop(){
  float x=(W-610)/2,y=(Ht-528)/2;
  Text("南门入田 · 锄镰翻土 → 播种 → 浇水 → 锄镰采收",x+24,y+99,18,mint,false,564);
  for(int i=0;i<4;i++){
   int k=i;var stack=life.items.stacks.Find(s=>s.itemId=="seed_"+varieties[k]);
   float top=y+128+70*i;
   Text(varietyNames[i]+"  ×"+(stack?.count??0)+"    "+growSecs[i]+" 秒",x+24,top+25,18,cream);
   if(Btn(x+225,top,130,52,"选种",variety==i))ChooseSeed(i,false);
   if(Btn(x+365,top,220,52,"买 3 粒 · 2 金"))ChooseSeed(i,true);
  }
  Text("带水壶靠近南门左侧水桶可补水",x+26,y+427,17,cream);
  if(Btn(x+24,y+453,560,52,"前往田间入口",true)){page=0;Navigate(new Venue{id="bed",name="田间南门",x=-8,z=-14.6f});}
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
