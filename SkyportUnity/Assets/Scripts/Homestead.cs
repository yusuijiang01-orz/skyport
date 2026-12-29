using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 Venue BedGate()=>new Venue{id="bed",name="菜园南门",x=-8,z=-14.62f};
 Venue PenGate()=>new Venue{id="pen",name="猪栏水槽",x=7.9f,z=-15.85f};
 bool PigContext=>hero!=null&&page==0&&!PrologueActive&&!InQuarry&&!CapitalExploring&&!OnCauseway&&!inspect&&!aboard&&walking==null&&
  ((hero.position.x>3.25f&&hero.position.x<12.1f&&Abs(hero.position.z+12)<4.65f)||DockEntranceNear(Place("pig")));
 bool WorkingHere=>GardenContext||PigContext;
 float nextCare,confirmUntil;
 int buySlot=-1;
 Rect WorkStrip=>new Rect(W/2-245,Ht-144,490,84);
 bool WorkHit(Vector2 p)=>WorkingHere&&(FishButton.Contains(p)||WorkStrip.Contains(p));
 void WorkNow(){
  if(!WorkingHere||Time.unscaledTime<nextCare||!Ready)return;
  nextCare=Time.unscaledTime+.26f;
  if(GardenContext){BeginGarden();return;}
  var pig=Pen().slots[pigSelection].At(FarmNow());
  string action=CareAction(pig);
  if(action=="buy"&&!BuyConfirmed){
   buySlot=pigSelection;confirmUntil=Time.unscaledTime+4;Talk("仔猪 12 金，再点一次确认入栏");return;
  }
  buySlot=-1;
  if(action=="mill"){
   if(HaveCrop)state.errands|=UsedCrop;
   life.produce[1]--;life.feed++;Talk("磨碎一根玉米，得到一份饲料");Cue(3);Persist();return;
  }
  if(action=="manage"){OpenPen();return;}
  PigDo(action);Talk(pigHint);
  if(action=="water")SampleSound(52,1,50);
  else Cue(action=="collect"?7:3);
 }
 void OpenPen(){location=Place("pig");page=5;pigConfirm=0;buySlot=-1;pigHint="";}
 bool BuyConfirmed=>buySlot==pigSelection&&Time.unscaledTime<confirmUntil;
 string CareAction(PigSave.Pig p){
  if(p.id==0)return life.stock[1]>0?"legacy":"buy";
  if(p.kg>=60)return p.litterTaken?"manage":"collect";
  if(p.water==0)return "water";
  if(p.clean<=1)return "clean";
  if(p.food==0)return life.feed>0?"feed":life.produce[1]>0?"mill":"sack";
  return p.water<p.food?"water":p.clean<4?"clean":"manage";
 }
 string CareLabel(PigSave.Pig p)=>CareAction(p) switch {
  "buy"=>BuyConfirmed?"确认 12 金":"购仔猪 12 金","legacy"=>"仔猪入栏","collect"=>"领仔猪",
  "water"=>"水桶加水","clean"=>"清理","feed"=>"喂猪","mill"=>"玉米磨料","sack"=>"买料 2 金",_=>"查看猪栏"
 };
 string CareStatus(PigSave.Pig p){
  if(p.id==0)return life.stock[1]>0?"库存仔猪可直接入栏":"买入后先给水槽加水";
  if(p.kg>=60)return p.litterTaken?"仔猪已入库，可出售成猪":"这一窝可以领仔猪了";
  if(p.water==0)return "水槽空了，点加水";
  if(p.clean<=1)return "清理围栏，保护健康";
  if(p.food==0)return life.feed>0?"投喂一份，能长 8 公斤":life.produce[1]>0?"可用一根玉米磨料":"2 金买两份饲料";
  return Max(1,(int)((p.since+15999-FarmNow())/1000))+" 秒后增重 2 公斤";
 }
 bool DrawWorkControl(){
  if(!WorkingHere)return false;
  var r=WorkStrip;string label;
  Box(r,Wash(oldInk,.91f),9);
  if(GardenContext){
   label=locked!=-1?"劳作中":GardenVerb(aim);
   for(int k=0;k<4;k++){
    int count=SeedCount(k);float x=r.x+4+k*97;
    bool on=k==variety&&count>0;
    var rect=new Rect(x,r.y+4,94,76);
    if(on){Box(rect,enamel,6);Box(rect,brass,6,2);}
    Text(varietyNames[k],x,r.y+25,22,on?paperGold:cream,true,94);
    Text(count>0?"× "+count:"补种",x,r.y+57,19,count>0?mint:quietInk,true,94);
    if(GUI.Button(rect,"",GUIStyle.none)&&locked<0){
     if(count==0)OpenSeedShop();else{variety=k;Cue(1);Talk(varietyNames[k]+"  ·  "+growSecs[k]+" 秒   "+(k==2?"可磨成饲料":k==1?"可磨成面粉":k==3?"可做炖菜":"可卖给杂货店"));}
    }
   }
   if(Btn(r.x+394,r.y+6,90,72,"买种"))OpenSeedShop();
  }else{
   var save=Pen();var pig=save.slots[pigSelection].At(FarmNow());
   label=CareLabel(pig);
   for(int i=0;i<2;i++){
    var a=save.slots[i].At(FarmNow());
    if(Btn(r.x+6+i*145,r.y+6,140,72,(i+1)+" 栏  "+(a.id==0?"空":a.kg+" 公斤"),i==pigSelection)){
     pigSelection=i;buySlot=-1;
    }
   }
   if(Btn(r.x+298,r.y+6,186,72,"猪栏管理"))OpenPen();
  }
  var btn=FishButton;
  Box(btn,Wash(oldInk,.95f),btn.height*.46f);
  Box(btn,brass,btn.height*.46f,2);
  Heading(label,btn.x,btn.center.y-(Handheld?0:10),Handheld?26:23,cream,true,btn.width);
  if(!Handheld)Text("F  /  J",btn.x,btn.center.y+19,16,paperGold,true,btn.width);
  if(GUI.Button(btn,"",GUIStyle.none))WorkNow();
  return true;
 }
 void ScaleCrop(int i,FarmPlot p,long now,bool ripe){
  int k=System.Array.IndexOf(varieties,p.cropId);
  float growth=Clamp01(1-(p.readyAtMs-now)/((k<0?60:growSecs[k])*1000f));
  bool seed=k>=0&&p.tilled&&(p.dry||growth<.09f);
  sprouts[i].gameObject.SetActive(seed);
  if(seed)sprouts[i].localScale=k==0?V.one:k==1?new V(.67f,1,.8f):k==2?new V(.87f,1,.61f):new V(.48f,1,.45f);
  farmPlants[i].gameObject.SetActive(!seed);
  farmPlants[i].localScale=V.one*(ripe?1:Lerp(.17f,1f,SmoothStep(0,1,growth)));
 }
 readonly Transform[] sprouts=new Transform[9],waterDrops=new Transform[14];
 Transform gardenCan;
 void BuildFieldEffects(){
  for(int i=0;i<centers.Length;i++){
   var f=new Form();
   for(int j=0;j<7;j++){
    var p=new V(.32f*Sin(j*2.4f),.192f,(j-3)*.127f);
    f.RoundProp(p,new V(.044f,.024f,.068f),Hex(0xe4be77),8);
   }
   sprouts[i]=f.Finish("Sown rows",transform,toon);sprouts[i].position=centers[i];sprouts[i].gameObject.SetActive(false);
  }
  for(int i=0;i<waterDrops.Length;i++){
   var f=new Form();f.Ball(V.zero,new V(.014f,.027f,.014f),Hex(0xa9e8fa),6);
   waterDrops[i]=f.Finish("Water droplet",transform,toon);waterDrops[i].gameObject.SetActive(false);
  }
 }
 void FieldMotion(){
  bool pouring=locked>=0&&intent==ItemIds.WateringCan&&Can!=null&&Can.water>0;
  bool held=GardenContext&&aim>=0&&(locked>=0?intent:ToolFor(aim))==ItemIds.WateringCan;
  if(!held&&gardenCan==null)return;
  if(!gardenCan){
   var f=new Form();Color tin=Hex(0x649399);
   f.PropPipe(new V(0,-.29f,0),new V(0,-.05f,0),.155f,.123f,tin,14);
   f.PropPipe(new V(0,-.225f,.1f),new V(0,.045f,.405f),.049f,.026f,tin);
   f.PropPipe(new V(0,.045f,.405f),new V(0,.091f,.46f),.027f,.072f,brass);
   for(int j=-1;j<=1;j+=2)f.PropPipe(new V(j*.1f,-.075f,0),new V(0,.025f,0),.017f,.017f,brass);
   gardenCan=f.Finish("Tin watering can",weaponGrip,toon);
  }
  gardenCan.gameObject.SetActive(held);
  if(held)gardenCan.rotation=Quaternion.LookRotation(hero.forward)*Quaternion.Euler(12+47*Sin(PI*swing/.56f),0,0);
  for(int i=0;i<waterDrops.Length;i++){
   waterDrops[i].gameObject.SetActive(pouring);
   if(!pouring)continue;
   float t=Repeat(swing*2.6f+i*.217f,1);
   V start=gardenCan.TransformPoint(0,.091f,.46f);
   V end=centers[locked]+new V(Sin(i*2.1f)*.28f,.17f,Cos(i)*.28f);
   waterDrops[i].position=V.Lerp(start,end,t)+V.up*(.24f*t*(1-t));
  }
 }
}
