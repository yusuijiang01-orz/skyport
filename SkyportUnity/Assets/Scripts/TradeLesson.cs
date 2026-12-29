using UnityEngine;
using static Form;
using static UnityEngine.Mathf;

public partial class Pass {
 int lessonStep,lessonPrice;
 void OpenDesk(){
  keypad=0;
  if(!Done(LessonSeen)&&state.positions.Count==0&&state.orders.Count==0)StartLesson();
  else page=1;
 }
 void StartLesson(){
  lessonStep=0;lessonPrice=10;page=14;bookScroll.Stop();keypad=0;
 }
 void EndLesson(){
  state.errands|=LessonSeen;page=1;
  spotMode=true;limitMode=false;portion=0;budget=-1;book=0;keypad=0;bookScroll.Reset();
  Persist();
 }
 void LessonAction(){
  if(lessonStep==0){lessonStep=1;lessonPrice=8;}
  else if(lessonStep==1){lessonStep=2;lessonPrice=11;}
  else if(lessonStep==2){lessonStep=3;state.errands|=TradePractice|LessonSeen;Persist();}
  else EndLesson();
 }
 void DrawTradeLesson(){
  float x=(W-1032)/2,y=(Ht-598)/2;
  Box(new Rect(0,0,W,Ht),Wash(oldInk,.57f),0);Book(new Rect(x,y,1032,598));
  MarginMark(0,x+57,y+48,true);Heading("第一笔交易",x+102,y+47,32,cream);
  Text("练习账本   ·   不动用你的金币",x+414,y+48,21,mint,false,402);
  if(Btn(x+833,y+20,164,57,"跳过练习")){EndLesson();return;}
  BookRule(x+32,y+94,968,.62f);
  int step=lessonStep;
  string[] stages={"选好公司，再买入","价格下跌时","卖出结算","练习完成"};
  Heading((step+1)+" / 4    "+stages[step],x+48,y+148,28,paperGold,false,475);
  float l=x+49;
  Text("苍穹航运  ·  示例股价",l,y+216,21,quietInk);
  Text(lessonPrice+" 金 / 份",x+349,y+215,25,cream,false,185);
  var line=new Rect(l,y+250,420,123);
  Box(line,Wash(enamel,.88f),5);
  for(int j=1;j<=3;j++)BookRule(l,line.y+j*30,420,.14f);
  int[] v={8,9,8,9,10,9,8,10,11};
  int end=step==0?4:step==1?6:8;
  for(int j=1;j<=end;j++){
   float xx=l+22+(j-1)*47,yy=line.y+102;
   Stroke(xx,yy-(v[j-1]-8)*27,xx+47,yy-(v[j]-8)*27,v[j]<v[j-1]?hot:mint,3);
  }
  AtlasGem(l+22+end*47,line.y+102-(lessonPrice-8)*27,6,paperGold);
  Text("可用   "+(step==0?40:step==3?41:30)+" 金",l,y+418,23,cream);
  Text(step==0||step==3?"持仓   0 份":"持仓   1 份",l+221,y+418,23,cream);
  Text(step==0?"准备投入 10 金":step==1?"浮动亏损  2 金":step==2?"浮动盈利  1 金":"已实现盈利  1 金",l,y+473,23,step==1?hot:mint);
  Stroke(x+506,y+123,x+506,y+547,Wash(brass,.38f));
  float a=x+546;
  void Line(int i,string s)=>Text(s,a,y+163+i*49,22,i==0?paperGold:cream,false,448);
  if(step==0){
   Line(0,"林舟把旧账推到你面前。");Line(1,"先选航运，选现货，再选市价。");
   Line(2,"单价 10 金，拿 10 金正好买一份。");Line(3,"市价会立刻成交，也可以买零点几份。");
  }else if(step==1){
   Line(0,"船晚到了，股价从 10 跌到 8。");Line(1,"手里的股份只值 8 金，账面亏 2 金。");
   Line(2,"现货可以继续持有，也可以卖掉。");Line(3,"价格可能继续跌，盈利没有保证。");
  }else if(step==2){
   Line(0,"船靠岸了，这一份现在值 11 金。");Line(1,"持仓里能看成本、份数和当前盈亏。");
   Line(2,"点卖 50% 可以留一半。");Line(3,"这次卖出全部，看看金币怎样变化。");
  }else{
   Line(0,"30 金余款加上卖出的 11 金。");Line(1,"限价单要等报价合适，可在挂单撤单。");
   Line(2,"合约带杠杆，亏损过大可能被强平。");
   Line(3,shared?"联网用钻石，先到右上角兑换。":"游客用金币交易，可用 "+Coins(Available)+" 金。");
  }
  Text("示例行情与正式账户相互独立",a,y+392,19,quietInk,false,434);
  if(Btn(a,y+452,438,81,step switch{0=>"市价买入   ·   10 练习金",1=>"看看下一笔报价",2=>"卖 100%   ·   收回 11 练习金",_=>"进入交易所   ·   现货"},true))LessonAction();
  if(Btn(l,y+514,420,55,"回到城镇"))page=0;
 }
}
