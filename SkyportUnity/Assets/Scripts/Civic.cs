using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using System;
public partial class Pass {
 [Serializable] public class Venue {
  public string id,name;
  public float x,z;
  public int stall;
  public V point=>At(x,z);
 }
 [Serializable] public class Patch {
  public int schema,revision,deliveryPay,breakfast,rent,yacht,shop,startCash,daySeconds,stockInterval;
  public int[] growth,cost,sale;
  public Venue[] venues;
  public bool Valid(){
   if(schema!=1||revision<1||daySeconds<120||stockInterval<5||deliveryPay<=0||breakfast<=0||rent<=0||shop<=0||yacht<=0||startCash<0)return false;
   if(growth?.Length!=3||cost?.Length!=3||sale?.Length!=3||venues==null)return false;
   for(int i=0;i<3;i++)if(growth[i]<5||cost[i]<1||sale[i]<1)return false;
   var seen=new System.Collections.Generic.HashSet<string>();
   foreach(var v in venues)if(v==null||!seen.Add(v.id)||string.IsNullOrEmpty(v.name)||Abs(v.x)>25||v.z< -57||v.z>43)return false;
   foreach(string id in "home rent villa bread meal bar shop bank dock yacht auction smith gear guild desk field pig fruit gate mine ruin".Split(' '))if(!seen.Contains(id))return false;
   return true;
  }
 }
 [Serializable] public class Life {
  public long[] ready=new long[3];
  public int[] stock=new int[3];
  public FarmState farm;
  public ItemState items=new ItemState();
  public Branch[] branches={new Branch(),new Branch(),new Branch()};
  public HousingSave house=new HousingSave();
  public int itemSchema;
  public int[] produce=new int[3];
  public int feed,flour,bread,dishes;
  public PigSave pigs=new PigSave();
  public FishSave fishing=new FishSave();
  public bool starterClaimed;
  public int ore,gear,food,kills,shops,inventory,sold;
  public int amber;
  public int weaponRank; // original sword progression, separate from sellable gear
  public IaiEquipment iai=new IaiEquipment();
  public int tideRank; // permanent active skill training, old saves default to zero
  public bool yacht;
  public bool harborRescued;
  public int quarryClears,quarryOrders;
  public long quarryReady;
  public long rentEnd,nextSale,nextMine,nextRuin,auctionEnd,shiftEnd;
  public int bid,offers;
  public int yachtValue;
 }
 Patch data;Life life=>state.life;
 Venue pin,location;
 float cycle=>Repeat(time/data.daySeconds,1);
 static long Now=>DateTime.UtcNow.Ticks;
 readonly string[] crops={"南瓜","仔猪","柑橘"};
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern string HarbourPatch();
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern void OpenListings();
#endif
 void LoadPatch(){
  data=JsonUtility.FromJson<Patch>(Resources.Load<TextAsset>("TownDefault").text);
#if UNITY_WEBGL && !UNITY_EDITOR
  try{
   string json=HarbourPatch();
   if(!string.IsNullOrEmpty(json)){
    var next=JsonUtility.FromJson<Patch>(json);
    if(next!=null&&next.Valid()&&next.revision>=data.revision)data=next;
   }
  }catch(Exception e){Debug.LogWarning("Patch fallback "+e.Message);}
#endif
  if(!data.Valid())throw new Exception("Invalid town defaults");
  Debug.Log("TOWN REV "+data.revision);
 }
 Venue Place(string id)=>Array.Find(data.venues,v=>v.id==id);
 bool Spend(int coins){
  if(state.cash<coins){Talk("金币不足，白帆码头可以接单");return false;}
  state.cash-=coins;return true;
 }
 void Harvest(int index){
  if(life.farm==null||life.farm.plots==null||life.farm.plots.Length!=FarmState.PlotCount){Talk("农场存档尚未准备好，请重新进入场景");return;}
  FarmPlot plot=life.farm.plots[index];long now=FarmNow();FarmStatus status=plot.Status(now);
  if(status==FarmStatus.Idle){
   if(!Spend(FarmSlotCost(index==0?FarmCrop.Pumpkin:index==1?FarmCrop.Pig:FarmCrop.Fruit)))return;
   FarmResult planted=life.farm.TryPlant(index,index==0?FarmCrop.Pumpkin:index==1?FarmCrop.Pig:FarmCrop.Fruit,now,FarmSlotDuration(index==0?FarmCrop.Pumpkin:index==1?FarmCrop.Pig:FarmCrop.Fruit),plot.cycle);
   if(!planted.Success){state.cash+=FarmSlotCost(index==0?FarmCrop.Pumpkin:index==1?FarmCrop.Pig:FarmCrop.Fruit);Talk(FarmErrorText(planted.error));return;}
   Talk(crops[index]+" · 已开始生产");
  }else if(status==FarmStatus.Mature){
   FarmResult harvested=life.farm.TryHarvest(index,now,plot.cycle);
   if(!harvested.Success){Talk(FarmErrorText(harvested.error));return;}
   int n=FarmYield(harvested.cropId);life.stock[FarmStockIndex(harvested.cropId)]+=n;
   Talk("收获 "+crops[index]+" × "+n+"，可到杂货店出售");
  }else{Talk(status==FarmStatus.Growing?"还需 "+Seconds(DateTimeOffset.FromUnixTimeMilliseconds(plot.readyAtMs).UtcDateTime.Ticks)+" 秒":FarmErrorText(FarmError.InvalidState));return;}
  RefreshFarmArt();Persist();
 }
 static int Seconds(long when)=>Max(0,CeilToInt((when-Now)/(float)TimeSpan.TicksPerSecond));
 int ProduceValue()=>life.produce[0]*3+life.produce[1]*4+life.produce[2]*3;
 int Merchandise()=>ProduceValue()+life.stock[0]*data.sale[0]+life.stock[1]*data.sale[1]+life.stock[2]*data.sale[2];
 void Consign(bool retail){
  int value=Merchandise();
  if(value==0){Talk("先去农场、牧场或果园收获");return;}
  if(HaveCrop)state.errands|=UsedCrop;
  Array.Clear(life.stock,0,3);Array.Clear(life.produce,0,3);
  if(retail){
   if(life.inventory==0)life.nextSale=Now+Ticks(data.stockInterval);
   life.inventory+=value;Talk("已上架，顾客会陆续购买");
  }else{state.cash+=value;Talk("农货售出  +"+value+" 金");}
  Persist();
 }
 void Auction(){
  if(life.auctionEnd<=0)return;
  int round=Clamp((30-Seconds(life.auctionEnd))/6,0,5);
  while(life.offers<round){
   life.offers++;
   int offer=RoundToInt(prices[1]*(.083f+.009f*life.offers));
   life.bid=Max(life.bid,offer);
  }
  if(Now<life.auctionEnd)return;
  state.cash+=life.bid;life.auctionEnd=0;
  Talk("拍卖成交  +"+life.bid+" 金");Persist();
 }
 void ListGear(){
  if(life.gear<1){Talk("先收集装备");return;}
  if(life.auctionEnd>0)return;
  life.gear--;life.auctionEnd=Now+Ticks(30);life.offers=0;life.bid=6;Persist();
 }
 void Retail(){
  if(life.shops<=0||life.inventory<=0||life.nextSale>Now)return;
  long interval=Ticks(data.stockInterval);
  int batches=(int)Math.Min(1+(Now-life.nextSale)/interval,86400/data.stockInterval);
  int value=Min(life.inventory,batches*life.shops*3);
  float gain=shared?(life.sold+value)*3/2-life.sold*3/2:value*1.5f;
  life.inventory-=value;life.sold+=value;state.cash+=gain;
  life.nextSale=Now+interval-(Now-life.nextSale)%interval;
  Talk("店铺营业  +"+Coins(gain)+" 金");Persist();
 }
 // Only isolated QA builds emit evidence markers; shared accounts are excluded.
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void ProgressionEvidence(string step){
  if(!shared)Debug.Log("PROGRESSION_QA "+step+" cash="+Coins(state.cash)+" jobs="+state.count+" parcel="+state.parcel+" weapon="+life.weaponRank+" tide="+life.tideRank);
 }
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
  void MerchantEvidence(string step){
   if(!shared){var b=life.branches[0];Debug.Log("MERCHANT_QA "+step+" cash="+Coins(state.cash)+" shops="+life.shops+" stock="+b.stock+" gross="+b.gross+" wages="+b.wages+" cost="+b.cost+" open="+b.open+" staff="+b.staff+" weapon="+life.weaponRank);}
  }
  void SellAmber(){
  if(life.amber<=0)return;
  life.amber--;state.cash+=WeaponProgression.AmberSaleValue;Persist();Talk("琥珀售出 · +10 金");ProgressionEvidence("amber-sold");
 }
 void Commerce(){

  float x=(W-610)/2,y=(Ht-528)/2;
  Box(new Rect(0,0,W,Ht),new Color(0,.04f,.07f,.48f),0);
  Book(new Rect(x,y,610,528));Frame(x,y,610);
  Text(location.name,x+26,y+45,27,cream);
  Text("现金 "+Coins(state.cash),x+315,y+45,19,gold);
  if(Btn(x+524,y+18,60,51,"×")){iaiSmithPage=false;page=0;return;}
  void Info(string s)=>Text(s,x+27,y+106,18,Color.white);
  bool Do(int row,string label)=>Btn(x+25,y+144+row*84,560,70,label,row==0);
  void Finish(string s){Talk(s);Persist();}
  switch(location.id){

   case "bread":Workshop();break;
   case "field":GardenShop();break;
   case "pig":PigMenu();break;
   case "fruit":
    int k=location.id=="pig"?1:2;
    FarmPlot penPlot=life.farm.plots[k];
    if(penPlot.cropId!=""&&penPlot.cropId!="fruit"){Info("请先采收三号田的作物");break;}FarmStatus penStatus=penPlot.Status(FarmNow());
    Info("生产需 "+data.growth[k]+" 秒    ·    收购单价 "+data.sale[k]+" 金");
    if(Do(0,penStatus==FarmStatus.Idle?(k==1?"饲养":"照料")+crops[k]+"  ·  "+FarmSlotCost(k==1?FarmCrop.Pig:FarmCrop.Fruit)+" 金":penStatus==FarmStatus.Mature?"收获 "+crops[k]:penStatus==FarmStatus.Growing?"生长中  "+Seconds(DateTimeOffset.FromUnixTimeMilliseconds(penPlot.readyAtMs).UtcDateTime.Ticks)+" 秒":"地块数据异常"))Harvest(k);
    if(Do(1,"指引到杂货店")){pin=Place("shop");page=0;}break;
   case "shop":
    Info(life.shops==0?"开店 "+data.shop+" 金 · 第一批进货 9 金":"农货价值 "+Merchandise()+" 金   ·   已开 "+life.shops+" 家店");
    if(life.amber>0&&Btn(x+25,y+473,560,46,"琥珀 "+life.amber+" · 出售 1 枚 +10 金",true)){SellAmber();return;}
    if(Do(0,"卖出全部农货（含库存仔猪）  +"+Merchandise()+" 金"))Consign(false);
    int cost=data.shop*(life.shops+1);
    if(Do(1,life.shops==3?"已开满三家店":(life.shops==0?"开店":"开分店")+"  ·  "+cost+" 金")&&life.shops<3&&Spend(cost)){life.shops++;Finish("店铺已开张");MerchantEvidence("shop-opened");}
    if(life.shops>0&&Do(2,"进入商店 · 补货与经营")){store=0;page=8;}
    if(life.shops>0&&Do(3,"旧货架 · 上架全部农货"))Consign(true);break;
   case "rent":
    Info("租期内可以在小屋免费恢复体力");
    if(Do(0,"租住一天  ·  "+data.rent+" 金")&&Spend(data.rent)){life.rentEnd=Math.Max(Now,life.rentEnd)+Ticks(data.daySeconds);Finish("小屋已租下");}
    if(life.rentEnd>Now&&Do(1,"在小屋休息")){hp=100;Finish("体力已恢复");}break;
   case "villa":HousingMenu();break;
   case "yacht":
    Info("白帆码头  ·  专属泊位");
    if(!life.yacht&&Do(0,"购买游艇  ·  "+data.yacht+" 金")&&Spend(data.yacht)){life.yacht=true;life.yachtValue=data.yacht;Finish("游艇已停靠在栈桥旁");}
    if(life.yacht&&Do(1,"登船观景")){page=0;aboard=true;orbit=90;Talk("移动即可返回栈桥");}break;
   case "mine":
    Info("旧采石场 · 通关得矿石、琥珀及 12 金");
    if(Do(0,CanEnterQuarry?"查看旧采石场":"下一轮 "+Seconds(life.quarryReady)+" 秒")&&CanEnterQuarry)page=9;
    if(Do(1,"前往铁匠铺 · 加工与委托"))Navigate(Place("smith"));
    break;
   case "ruin":
    Info("搜寻旧港守卫遗留的装备");
    if(Do(0,life.nextRuin>Now?"等待 "+Seconds(life.nextRuin)+" 秒":"搜寻遗迹")&&Now>=life.nextRuin){
     life.nextRuin=Now+Ticks(120);life.gear++;Finish("装备 +1");
    }break;
   case "auction":
#if UNITY_WEBGL && !UNITY_EDITOR
    if(shared&&Btn(x+25,y+380,560,56,"玩家寄售 · 农货与装备",true)){Persist();OpenListings();}
#endif
    Info("模拟商户竞拍  ·  每轮 30 秒    装备 "+life.gear);
    if(life.auctionEnd>0){
     Text("最高出价 "+life.bid+" 金     已报价 "+life.offers+" 次",x+30,y+200,22,mint);
     Text("结束倒计时 "+Seconds(life.auctionEnd)+" 秒，自动结算",x+30,y+282,19,cream);
    }else if(Do(0,"寄拍一件装备  ·  保底 6 金"))ListGear();
    break;
   case "gear":
    int rank=WeaponProgression.Rank(life.weaponRank),price=WeaponProgression.NextCost(rank);
    int skill=TideSkillRules.Rank(life.tideRank),tuition=TideSkillRules.TrainingCost(life.tideRank);
    int normal=WeaponProgression.Damage(rank,1,1),heavy=WeaponProgression.Damage(rank,3,1),wave=TideSkillRules.Damage(rank,false,false);
    int next=Min(rank+1,WeaponProgression.MaxRank);
    Text(WeaponProgression.Name(rank)+" "+rank+" 阶  ·  普攻 "+normal+"  ·  终结 "+heavy+"  ·  潮刃 "+wave+(GaleUnlocked?"  ·  回旋刃 "+UndertowRules.Damage(rank,false,false):""),x+27,y+91,18,cream,false,555);
    string preview=price==0?"武器已满阶":"下阶伤害  "+normal+"→"+WeaponProgression.Damage(next,1,1)+"  ·  "+heavy+"→"+WeaponProgression.Damage(next,3,1)+"  ·  "+wave+"→"+TideSkillRules.Damage(next,false,false);
    if(GaleUnlocked&&price>0)preview+="  ·  "+UndertowRules.Damage(rank,false,false)+"→"+UndertowRules.Damage(next,false,false);
    Text(preview,x+27,y+117,18,mint,false,555);
    if(life.amber>0&&price>0&&Btn(x+25,y+473,560,46,"琥珀 "+life.amber+" · 用 1 枚升阶，另付 "+WeaponProgression.AmberCost(rank)+" 金",true)&&Spend(WeaponProgression.AmberCost(rank))){
     life.amber--;life.weaponRank=rank+1;RefreshWeaponVisual();Finish("琥珀强化 · "+WeaponProgression.Name(rank+1));ProgressionEvidence("amber-upgraded");return;
    }
    if(Do(0,price==0?"武器已满阶":WeaponProgression.Name(rank+1)+"  ·  "+price+(rank==0?" 金 · 解锁风刃":" 金 · 升阶"))&&price>0){
     if(WeaponProgression.TryUpgrade(ref life.weaponRank,ref state.cash)){
      RefreshWeaponVisual();Finish((UsesForgedWeapon?"已强化 ":"已装备 ")+WeaponProgression.Name(life.weaponRank)+" · 攻击强化");ProgressionEvidence("weapon-upgraded");
     }else Talk("还需 "+Coins(Max(0,price-state.cash))+" 金 · 码头或农场可赚钱");
    }
    if(Do(1,tuition==0?"潮刃已满阶":"潮刃 "+skill+"→"+(skill+1)+" 阶  ·  "+tuition+" 金  ·  "+TideSkillRules.RankCooldown(skill).ToString("0.0")+"→"+TideSkillRules.RankCooldown(skill+1).ToString("0.0")+" 秒  ·  "+TideSkillRules.RankRange(skill).ToString("0.0")+"→"+TideSkillRules.RankRange(skill+1).ToString("0.0")+" m")&&tuition>0){
     if(TideSkillRules.TryTrain(ref life.tideRank,ref state.cash)){Finish("潮刃升阶 · 冷却与范围强化");ProgressionEvidence("skill-trained");}
     else Talk("金币不足，白帆码头可以接单");
    }
    if(Do(2,"出售一件装备货物  +8 金")){if(life.gear>0){life.gear--;state.cash+=8;Finish("装备货物已售出");}else Talk("没有装备货物 · 你的武器不会出售");}
    if(GaleUnlocked&&Btn(x+25,y+396,250,70,undertow?"击飞回旋 · 换突进":"突进 · 换击飞回旋",false)){
     undertow=!undertow;
     Talk(undertow?"回旋刃 · 击飞后跳跃追击 · 7 秒":"风刃突进 · 向前突刺 · 7 秒");
    }
    if(GaleUnlocked?Btn(x+285,y+396,300,70,"前往矿洞 · 试剑",false):Do(3,"前往矿洞 · 试剑"))Navigate(Place("mine"));
    break;
   case "smith":
    if(iaiSmithPage){IaiSmith(x,y);return;}
    Text("矿 "+life.ore+"  ·  货 "+life.gear,x+26,y+106,16,cream,false,136);
    if(IaiOption(x+166,y+78,81,56,IaiLabel,true)){OpenForge(iaiPlan);return;}
    if(IaiOption(x+251,y+78,81,56,HammerLabel,true)){OpenForge(hammerPlan);return;}
    if(IaiOption(x+421,y+78,81,56,PhotonLabel,true)){OpenForge(photonPlan);return;}
    if(IaiOption(x+506,y+78,81,56,SpearLabel,true)){OpenForge(spearPlan);return;}
    if(IaiOption(x+336,y+78,81,56,WheelLabel,true)){OpenForge(wheelPlan);return;}
    if(CapitalExploring&&relief!=null){
     if(ReliefLit(2)){
      if(Btn(x+25,y+473,560,46,"广场复明 · 免费休整体力",true)){hp=100;Talk("体力已恢复");}
     }else if(Btn(x+25,y+473,560,46,"矿灾急购 · 每份 "+(relief.delivered<12?4:3)+" 金 · 查看救援",true))page=10;
    }
    int bid=8;
    if(Do(0,"出售一件装备  +"+bid+" 金")){if(life.gear>0){life.gear--;state.cash+=bid;Finish("装备已售出");}else Talk("去遗迹或野外收集装备");}
    if(Do(1,"出售一块矿石  +2 金")){if(life.ore>0){life.ore--;state.cash+=2;Finish("矿石已售出");}else Talk("没有矿石");}
    if(location.id=="smith"&&Do(2,"三块矿石锻造一件装备")){if(life.ore>=3){life.ore-=3;life.gear++;Finish("锻造成功");}else Talk("矿石不足");}
    if(location.id=="smith"&&Do(3,CommissionAvailable?"矿业委托 · 交 4 矿石得 18 金":life.quarryOrders>=life.quarryClears?"委托已交付 · 继续探索":"矿业委托 · 矿石不足")){
     if(QuarryCommission()){Talk("采石场委托完成 · +18 金");ProgressionEvidence("mine-commission");}
     else {ProgressionEvidence("mine-commission-denied");Talk(life.quarryOrders>=life.quarryClears?"先通关旧采石场":"还需要 4 块矿石");}
    }
    break;
   default:
    Info("打包后可在导览页使用  ·  食物 "+life.food+" 份");
    if(Do(0,"购买一份食物  ·  "+data.breakfast+" 金")&&Spend(data.breakfast)){life.food++;Finish("已放入行囊");}
    if(location.id=="bar"&&Do(2,life.shiftEnd==0?"酒馆帮工  ·  30 秒后回来领 5 金":Seconds(life.shiftEnd)>0?"帮工中  "+Seconds(life.shiftEnd)+" 秒":"领取 5 金工资")){
     if(life.shiftEnd==0){life.shiftEnd=Now+Ticks(30);Finish("领到帮工任务");}
     else if(life.shiftEnd<=Now){life.shiftEnd=0;state.cash+=5;state.count++;Finish("帮工完成  +5 金");}
    }
    if(Do(1,"就餐恢复体力  ·  "+data.breakfast+" 金")){if(hp==100)Talk("体力充足");else if(Spend(data.breakfast)){hp=Min(100,hp+45);Finish("用餐完毕");}}break;
  }
 }
 bool aboard;
}
