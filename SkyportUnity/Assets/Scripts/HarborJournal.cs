using UnityEngine;
using static UnityEngine.Mathf;
using static Form;

public partial class Pass {
 // Story rewards use the normal delivery and quarry transactions.
 const int FirstCrop=1,FedPig=2,RaisedPig=4,CaughtFish=8,TradePractice=16,LessonSeen=32,UsedCrop=64,FishDinner=128;
 static readonly string[] LogTitles={"失踪的七号船","第一篮收成","牧场的第一窝","浮漂下的晚餐","见习交易员"};
 static readonly string[] StoryNames={"缝线里的秘密","被改掉的航次","倒刻的船印","井底的真相","归还清白","七号船归港"};
 static readonly string[] StoryPlaces={"dock","desk","smith","mine","dock"};
 static readonly string[] StoryHints={"找码头领班接面粉","去交易所查七号船","让铁匠认一认船印","通关旧采石场","把原账交给领班","打开日志，挑一段支线"};
 static readonly string[] Speakers={"领班  ·  阿岚","面包师  ·  麦穗","交易员  ·  林舟","铁匠  ·  老炉","领班  ·  阿岚"};
 static readonly string[] StoryLines={
  "七号船？昨晚就靠岸了。奇怪，货单上写着沉船。",
  "别拆线！这袋面粉里缝着半张货单。你看，七号船。",
  "这份沉船公告比开船还早了三天。有人提前抛了航运股。",
  "我只给一人打过反刻的印章。矿主，旧采石场的主人。",
  "井底这本原账，连矿主收货的手印都在。你没丢货。"};
 static readonly string[] StoryAnswers={
  "那袋面粉的封口新缝过。替我捎给麦穗，她认识船上的人。",
  "我哥是水手。他总把要紧的信藏在袋口。去交易所查航次。",
  "印章上的船头朝左，真印朝右。拿给红炉的铁匠看看。",
  "他把原账锁在深井。等巨兽冲过来，闪身引它撞上石柱。",
  "我会把账送到商会。先前来讨债的人，这回得去找矿主了。"};
 static readonly string[] AskLines={"这袋面粉有什么古怪？","你怎么知道有信？","你怎么认出假货单的？","原账还在吗？","那我的欠款呢？"};
 Local storyteller;
 int logView,conversation;
 bool asked;
 bool Done(int mask)=>(state.errands&mask)!=0;
 bool LogComplete(int i)=>i==0?state.chapter==5:Done(i switch{1=>UsedCrop,2=>RaisedPig,3=>FishDinner,_=>TradePractice});
 bool LogArea=>hero!=null&&!InQuarry&&!CapitalExploring&&!OnCauseway&&!PrologueActive&&!inspect&&!aboard&&!bridgeHint;
 bool LogOn=>LogArea&&page==0&&!state.delivery&&(state.tracked!=0||!state.parcel||state.chapter==0);
 Rect LogRect=>new Rect(Handheld?20:85,Handheld?197:17,318,79);
 bool LogHit(Vector2 p)=>LogOn&&(LogRect.Contains(p)||townGoalRect.Contains(p));
 string StoryTarget=>state.chapter==0&&state.parcel?"bread":state.chapter<5?StoryPlaces[state.chapter]:"";
 string TaskHint(int i){
  if(i==0)return state.chapter==0&&state.parcel?"把面粉交给麦穗":StoryHints[state.chapter];
  if(LogComplete(i))return "已完成，点此换一段旅程";
  if(i==1)return HaveCrop?"卖出农货，或留作加工":"去菜园收获一块地";
  if(i==2)return Done(FedPig)?"养到 60 公斤，领仔猪":"去牧场加水、喂猪";
  return i==3?(HaveFish?"去面包房烤鱼":"去白帆栈桥钓一条鲜鱼"):"练一次买入和卖出";
 }
 bool HaveCrop=>Done(FirstCrop)&&life.produce[0]+life.produce[1]+life.produce[2]+life.stock[0]>0;
 bool HaveFish=>MealFish(life.fishing)>=0;
 Venue TaskPlace(int i)=>i switch {
  1=>BedGate(),2=>PenGate(),3=>new Venue{id="line",name="白帆栈桥",x=20,z=-31},4=>Place("desk"),_=>Place(StoryTarget)
 };
 void OpenLog(){logView=state.tracked;page=13;}
 void FollowLog(int i){
  state.tracked=i;page=0;Persist();
  if(i==4){StartLesson();return;}
  if(i==1&&HaveCrop){Navigate(Place("shop"));return;}
  if(i==3&&HaveFish){Navigate(Place("bread"));return;}
  if(i==0&&state.chapter==5){OpenLog();return;}
  var v=TaskPlace(i);
  if(i==0&&DockEntranceNear(v)){
   if(state.chapter==3){location=Place("mine");page=9;}
   else StartConversation();
   return;
  }
  if(i==1&&GardenContext&&InBed||i==2&&PigContext||i==3&&AtFishingSpot)return;
  if(i==2&&life.pigs.Valid&&life.pigs.slots[0].id==0&&life.pigs.slots[1].id>0)pigSelection=1;
  Navigate(v);
 }
 void JournalHud(ref string title,ref string note){
  int i=state.tracked;
  if(walking==null){
   title=i==0?"主线 · "+StoryNames[state.chapter]:"支线 · "+LogTitles[i];
   note=TaskHint(i);
  }
  if(GardenContext){
   title=aim<0?"菜园 · 田边水桶":"菜园 · "+(aim+1)+" 号地";
   note=aim==-1?"靠近地块，自动换工具":GardenVerb(aim)+"    水 "+(Can?.water??0)+"/"+(Can?.capacity??0);
  }else if(PigContext){
   var p=Pen().slots[pigSelection].At(FarmNow());
   title=p.id==0?"牧场 · 空栏":p.Name+"   水 "+p.water+"   粮 "+p.food;
   note=CareStatus(p);
  }
  if(GUI.Button(LogRect,"",GUIStyle.none)){Cue(1);OpenLog();return;}
  if(walking!=null)return;
  if(WorkingHere||LogComplete(i)||i==0&&DockEntranceNear(TaskPlace(i))&&state.chapter!=3){
   if(PortAction(townGoalRect,GardenContext&&HaveCrop?"卖出收成  >":"任务日志  >")){
    if(GardenContext&&HaveCrop)Navigate(Place("shop"));else OpenLog();
   }
  }else if(PortAction(townGoalRect,i==4?"开始买卖练习":i==0&&DockEntranceNear(TaskPlace(i))?"继续剧情  >":"前往目标  >"))FollowLog(i);
 }
 void DrawJournal(){
  const float w=1040,h=620;float x=(W-w)/2,y=(Ht-h)/2;
  Box(new Rect(0,0,W,Ht),Wash(oldInk,.53f),0);Book(new Rect(x,y,w,h));
  Rose(x+46,y+49,20,true);Heading("航海日志",x+88,y+47,33,cream);
  Text("随身  "+Coins(state.cash)+" 金",x+694,y+48,21,paperGold,false,240);
  if(Btn(x+w-92,y+16,67,60,"×")){page=0;return;}
  BookRule(x+26,y+89,w-52,.57f);
  for(int i=0;i<5;i++){
   float yy=y+111+i*96;var r=new Rect(x+28,yy,310,87);
   if(i==logView){Box(r,Wash(brass,.14f),3);Box(new Rect(r.x,r.y,3,87),brass,0);}
   Text((i==0?"主线":"支线")+(LogComplete(i)?"   已完成":i==state.tracked?"   追踪中":""),x+51,yy+21,17,LogComplete(i)?mint:paperGold);
   Heading(LogTitles[i],x+50,yy+56,24,cream);
   if(GUI.Button(r,"",GUIStyle.none)){Cue(1);logView=i;}
  }
  Stroke(x+356,y+113,x+356,y+572,Wash(brass,.34f));
  float a=x+399;
  void Line(int j,string t)=>Text(t,a,y+231+j*48,22,j==3?mint:cream,false,588);
  Heading(logView==0?StoryNames[state.chapter]:LogTitles[logView],a,y+148,32,paperGold,false,586);
  BookRule(a,y+188,584,.32f);
  switch(logView){
   case 0:
    Line(0,"你替商会押运七号船。货没到，债却记在了你名下。");
    Line(1,state.chapter switch {0=>"追债人跟到了白帆码头。领班见过那艘失踪的船。",1=>"麦穗拆出半张货单，船明明到了，记录为何写着沉船？",2=>"沉船公告早了三天，货单上的船印也刻反了。",3=>"矿主伪造了货单。原账藏在旧采石场的深井里。",4=>"巨兽倒下，原账重见天日。拿回码头让阿岚作证。",_=>"商会撤掉了你的欠单。七号船又挂上了白帆。"});
    Line(2,state.chapter switch {0=>"送到面包房可得 "+data.deliveryPay+" 金。点下方按钮自动寻路。",1=>"在交易所核对航次即可，不用买股票。",2=>"到红炉铁匠铺询问船印，保留琥珀用于强化。",3=>"沿轨道深入。等巨兽冲锋，闪到石柱后再反击。",4=>"交还原账不消耗背包中的矿石。",_=>"你可以自由经营店铺，或从左边选一段支线。"});
    break;
   case 1:
    Line(0,"麦穗想试一炉新面包。到菜园收获，卖出或加工。");
    Line(1,HaveCrop?"杂货店收购全部农货。想留玉米喂猪，就先别卖。":"站到田边，亮框就是目标。先翻土，再点下方种子。");
    Line(2,HaveCrop?"小麦能磨粉，萝卜能炖菜，玉米可在猪栏磨料。":"同一个按钮播种、浇水、收获。缺水时可原地接水。");
    break;
   case 2:
    Line(0,"阿岚托你照顾猪栏。先让仔猪入栏，添水后再喂。");
    Line(1,"1 根玉米可磨 1 份饲料，也可以用 2 金买 2 份。");
    Line(2,"缺水或断粮会停长。清理围栏，长到 60 公斤领仔猪。");
    break;
   case 3:
    Line(0,"出海前，麦穗想吃一条烤鱼。先钓到一条鲜鱼。");
    Line(1,"按住蓄力，松开抛竿。等浮漂完全沉下，再按住收线。");
    Line(2,HaveFish?"先交掉手上的面粉。选鲜鱼装料，指针对准绿色出锅。":"张力高就松手，低就收线。留一条鲜鱼去面包房烤制。");
    break;
   case 4:
    Line(0,"林舟留下一本旧账，用过去的报价练一次买卖。");
    Line(1,"练习不花金币。进交易所后，先选公司，再填金额。");
    Line(2,shared?"联网交易用钻石。右上角可兑换，确认前查看费用。":"现货按当前价成交，在持仓里能看盈亏和卖出。");
    break;
  }
  Line(3,LogComplete(logView)?"已完成   ·   "+(logView switch{1=>"第一批货有了去处。麦穗替你留了下季的田。",2=>"阿岚把小猪托给你了。空栏可直接从库存领入。",3=>"烤鱼出炉了。麦穗把第一份留给晚归的水手。",4=>"林舟把账本合上。今后每笔买卖由你决定。",_=>"已记入航海日志。" }):"下一步   ·   "+TaskHint(logView));
  if(Btn(a,y+452,582,70,LogComplete(logView)?(logView==0?"返回城镇":"返回主线"):logView==4?"开始练习  ·  不消耗金币":"追踪并前往",true)){
   if(LogComplete(logView)){state.tracked=logView=0;Persist();page=0;}
   else FollowLog(logView);
   return;
  }
  if(Btn(a,y+538,282,55,"导览与行囊"))page=4;
  if(Btn(a+298,y+538,284,55,logView==1?"去面包房加工":logView==3?"去栈桥钓鱼":logView==2?"去菜园种玉米":"交易所")) {
   if(logView==1)Navigate(Place("bread"));else if(logView==3)Navigate(TaskPlace(3));else if(logView==2)Navigate(BedGate());else OpenDesk();
  }
 }
 void StartConversation(){
  if(state.chapter>=5||state.chapter==3||!DockEntranceNear(Place(StoryTarget)))return;
  conversation=state.chapter==0?(state.parcel?1:0):state.chapter==1?2:state.chapter==2?3:4;
  asked=false;page=15;
  storyteller=StoryTarget=="dock"&&people.Count>9?people[9]:people.Find(a=>a.place>=0&&a.place<data.venues.Length&&data.venues[a.place].id==StoryTarget);
  if(storyteller!=null&&storyteller.body.gameObject.activeSelf){
   if(storyteller.imported!=null)storyteller.imported.Speak();
   var facing=Flat(storyteller.body.position-hero.position);
   if(facing.sqrMagnitude>.02f)hero.rotation=Quaternion.LookRotation(facing);
  }
 }
 void DrawStoryTalk(){
  int i=conversation;
  float x=(W-962)/2,y=Ht-363;
  Box(new Rect(x,y,962,337),Wash(oldInk,.96f),9);
  BookRule(x+10,y+4,942,.75f);MarginMark(i==0||i==4?3:i==1?2:0,x+60,y+55,true);
  Heading(Speakers[i],x+101,y+53,30,paperGold);
  if(Btn(x+867,y+18,66,56,"×")){page=0;return;}
  Text(StoryLines[i],x+43,y+119,25,cream,false,874);
  Text(asked?StoryAnswers[i]:i switch{0=>"麦穗认得水手的针脚，替我把这袋面粉捎给她。",1=>"我哥把信藏在袋口。你得去交易所核对航次。",2=>"船印也不对。去红炉铁匠铺，问问老炉。",3=>"原账就在深井，小心守在那里的巨兽。",_=>"把账交给我。我替你去商会作证。"},x+43,y+177,23,asked?mint:quietInk,false,874);
  if(Btn(x+40,y+232,380,73,asked?"先去忙别的":AskLines[i])){
   if(asked)page=0;else asked=true;return;
  }
  string act=i switch{0=>"接下面粉，去面包房",1=>"交付面粉  +"+data.deliveryPay+" 金",2=>"记下假印，去铁匠铺",3=>"去旧采石场找原账",_=>"交还原账"};
  if(!Btn(x+440,y+232,480,73,act,true))return;
  if(state.chapter==5||state.chapter==3||!DockEntranceNear(Place(StoryTarget))){page=0;return;}
  page=0;state.tracked=0;
  if(i==0||i==1)TownJob();
  else{state.chapter=i==2?2:i==3?3:5;Persist();}
  if(i==0||i==2||i==3)Navigate(Place(StoryTarget));
  else if(i==4)Talk("七号船归港 · 商会已撤销欠单");
  else Talk("面粉已交付  +"+data.deliveryPay+" 金 · 去交易所查货单");
 }
}
