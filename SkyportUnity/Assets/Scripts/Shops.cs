using UnityEngine;
using System;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 [Serializable] public class Branch {
  public int stock,price=7,gross,wages,cost,units;
  public bool open,staff;
  public long next;
 }
 readonly string[] locals={"桃子","米洛","松露","青禾","白露","阿布","森森","海星","小舟","麦麦"};
 int store;
 string receipt="每份进价 3 金 · 雇员每单工资 1 金";
 long storePoll;
 Branch CurrentStore=>life.branches[store];
 void ResetOrder(Branch b){b.next=b.open&&b.stock>0?FarmNow()+12000:0;}
 int Serve(Branch b,long now,bool manual){
  if(!b.open||b.stock<=0||b.next<=0||now<b.next||manual==b.staff||b.price>9)return 0;
  int n=manual?1:Min(b.stock,(int)Math.Min(240,1+(now-b.next)/12000));
  int income=n*b.price,wages=b.staff?n:0;
  if(state.cash+income-wages>9999999)return 0;
  b.stock-=n;b.gross+=income;b.units+=n;b.wages+=wages;state.cash+=income-wages;
  b.next=b.stock==0?0:now+12000;
  receipt=n+" 单 · 营收 "+income+" · 工资 "+wages+" · 到账 "+(income-wages);
  Persist();MerchantEvidence("orders-served");return n;
 }
 void StoreTick(){
  long now=FarmNow();if(storePoll>now)return;storePoll=now+500;
  for(int i=0;i<life.shops;i++){
   var b=life.branches[i];
   if(Serve(b,now,false)>0)Talk((i+1)+" 店 "+receipt);
  }
 }
 bool ShopButton(float x,float y,float w,float h,string title,bool active=false){
  var r=new Rect(x,y,w,h);
  Box(r,active?Hex(0x254c46):Hex(0x1a303b),5);
  Box(r,active?Hex(0xc9ae79):new Color(.75f,.70f,.57f,.34f),5,1.2f);
  if(active)Box(new Rect(x+1,y+7,3,h-14),gold,1);
  Text(title,x,y+h*.5f,19,active?cream:Hex(0xd9e2de),true,w);
  bool click=GUI.Button(r,"",GUIStyle.none);if(click)Cue(1);return click;
 }
 void ShopRoom(){
  float x=(W-880)/2,y=(Ht-570)/2;
  var frame=new Rect(x,y,880,570);
  Color line=new Color(.73f,.67f,.52f,.33f), muted=Hex(0x9bafaf), panel=Hex(0x142731);
  Box(new Rect(0,0,W,Ht),new Color(.015f,.03f,.04f,.45f),0);
  Box(new Rect(x+3,y+5,880,570),new Color(0,0,0,.36f),8);
  Box(frame,new Color(.048f,.10f,.135f,.97f),8);
  Box(frame,Hex(0x9f8b64),8,1.4f);
  Box(new Rect(x+24,y+9,832,2),Hex(0xc0a570),1);
  Text("海风商店  /  "+(store+1)+" 店",x+24,y+37,28,cream);
  Text("现金 "+Coins(state.cash)+" 金",x+325,y+37,20,gold,false,177);
  for(int i=0;i<life.shops;i++)if(ShopButton(x+505+i*92,y+14,84,48,(i+1)+" 店",store==i))store=i;
  if(ShopButton(x+801,y+14,55,48,"×")){page=0;return;}
  Box(new Rect(x+24,y+73,832,1),line,0);
  var b=CurrentStore;long now=FarmNow();
  float t=b.next==0?0:Clamp01(1-(b.next-now)/12000f);
  int opening=data.shop*(store+1),operating=b.gross-b.cost-b.wages,withOpening=operating-opening;
  bool sell=b.open&&b.stock>0&&b.price<=9;
  string hint=!b.open?"今日歇业":b.stock==0?"等待补货":b.price>9?"售价过高 · 顾客离开":t<.55f?"顾客进店":t<1?"顾客走向收银台":b.staff?"店员结账":"等待收银";
  // A real ledger, not a decorative cartoon storefront. All balances are
  // calculated from the already persisted shop counters and existing prices.
  Box(new Rect(x+24,y+86,490,372),panel,4);
  Box(new Rect(x+24,y+86,490,372),line,4,1);
  Text("营业账本",x+42,y+109,22,cream);
  Text(b.open?"营业中":"已关店",x+344,y+109,19,b.open?mint:muted,true,148);
  Box(new Rect(x+42,y+127,454,1),line,0);
  Text("货架库存",x+42,y+148,17,muted);
  Text(b.stock+" 份",x+42,y+177,30,gold);
  Text("成交 "+b.units+" 单",x+290,y+177,20,cream,true,190);
  Box(new Rect(x+42,y+197,454,1),line,0);
  void Row(float at,string title,int value,bool signed=false){
   Text(title,x+42,y+at,19,muted);
   string amount=(signed&&value>0?"+":"")+value+" 金";
   Text(amount,x+265,y+at,21,signed?(value<0?hot:mint):cream,true,225);
   Box(new Rect(x+42,y+at+18,454,1),line,0);
  }
  Row(223,"营业收入",b.gross);Row(260,"进货支出",-b.cost);
  Row(297,"店员工资",-b.wages);Row(334,"经营现金差额",operating,true);
  Row(371,"开店后差额",withOpening,true);
  Text(hint,x+42,y+413,18,b.price>9?hot:sell?mint:muted,false,454);
  Box(new Rect(x+42,y+432,454,7),Hex(0x263e46),1);
  if(sell)Box(new Rect(x+42,y+432,454*t,7),gold,1);
  if(ShopButton(x+538,y+84,312,52,b.open?"暂停营业":"开始营业",b.open)){b.open=!b.open;ResetOrder(b);Persist();MerchantEvidence("open-toggle");}
  if(ShopButton(x+538,y+148,312,52,b.staff?"结束代班":"雇店员 · 每单 1 金",b.staff)){b.staff=!b.staff;ResetOrder(b);Persist();MerchantEvidence("staff-toggle");}
  if(ShopButton(x+538,y+212,312,52,"进货 3 份 · 9 金",b.stock==0)&&b.stock<=9996&&Spend(9)){b.stock+=3;b.cost+=9;if(b.next==0)ResetOrder(b);Persist();MerchantEvidence("restock");}
  if(ShopButton(x+538,y+276,312,52,"上架自制面包 × 1")){
   if(life.bread<=0)Talk("去麦穗面包房加工面包");
   else if(b.stock<9999){life.bread--;b.stock++;if(b.next==0)ResetOrder(b);Persist();}
  }
  if(ShopButton(x+538,y+341,70,50,"−")&&b.price>3){b.price--;ResetOrder(b);Persist();}
  Text("售价 "+b.price,x+610,y+366,21,b.price>9?hot:cream,true,166);
  if(ShopButton(x+780,y+341,70,50,"+")&&b.price<12){b.price++;ResetOrder(b);Persist();}
  if(ShopButton(x+538,y+405,312,54,"亲自收银",!b.staff&&t>=1)&&Serve(b,now,true)==0)Talk(hint);
  Box(new Rect(x+24,y+474,832,1),line,0);
  Text("开店投入 "+opening+" 金 · 标准进货 3 金/份 · 自制商品成本未计",x+27,y+499,19,muted,false,826);
  Text(receipt,x+27,y+536,20,gold,false,life.amber>0?475:826);
  if(life.amber>0&&ShopButton(x+538,y+515,312,44,"琥珀 "+life.amber+" · 用 1 枚进货 3 份")&&b.stock<=9996){
   life.amber--;b.stock+=3;if(b.next==0)ResetOrder(b);Persist();
  }
 }
}
#if UNITY_STANDALONE
public partial class Pass {
 void ShopQA(){
  var prior=state;
  try{
   state=new Save();
   var first=life.branches[0];first.stock=4;first.open=first.staff=true;first.next=1000;
   if(Serve(first,25000,false)!=3||state.cash!=18||first.wages!=3||Serve(first,25000,false)!=0||life.branches[1].gross!=0)throw new System.Exception("branch payroll");
   first.open=false;if(Serve(first,40000,false)!=0)throw new System.Exception("closed store");
   first.open=true;first.price=10;if(Serve(first,40000,false)!=0)throw new System.Exception("price cap");
   first.price=8;first.staff=false;
   if(Serve(first,40000,true)!=1||first.stock!=0||state.cash!=26)throw new System.Exception("cashier");
   UnityEngine.Debug.Log("Shop QA PASS");
  }finally{state=prior;}
 }
}
#endif
