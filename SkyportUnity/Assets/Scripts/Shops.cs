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
 void ShopRoom(){
  float x=(W-880)/2,y=(Ht-570)/2;
  Box(new Rect(0,0,W,Ht),night,0);Box(new Rect(x,y,880,570),Hex(0x112538),22);
  Text("海风商店  /  "+(store+1)+" 店",x+24,y+38,26,cream);
  Text(Coins(state.cash)+" 金",x+345,y+38,20,gold);
  for(int i=0;i<life.shops;i++)if(Btn(x+505+i*92,y+14,84,48,(i+1)+" 店",store==i))store=i;
  if(Btn(x+801,y+14,55,48,"×")){page=0;return;}
  var b=CurrentStore;long now=FarmNow();
  float t=b.next==0?0:Clamp01(1-(b.next-now)/12000f);
  Box(new Rect(x+24,y+82,490,306),Hex(0xe7bf91),12);
  for(int j=0;j<8;j++)Box(new Rect(x+25,y+175+j*29,488,2),Hex(0xc38d61),0);
  Box(new Rect(x+42,y+98,452,83),Hex(0x935c42),8);
  for(int j=0;j<Min(12,b.stock);j++){
   float u=x+53+j*36;
   Box(new Rect(u,y+120,29,35),gold,13);Box(new Rect(u+12,y+114,6,10),pine,2);
  }
  if(b.stock==0)Text("空货架",x+46,y+137,24,cream,true,444);
  void Cat(float cx,float cy,string label,Color color){
   Box(new Rect(cx-22,cy,44,48),color,13);
   foreach(int side in new[]{-1,1})Box(new Rect(cx+side*19-7,cy-43,14,28),cream,7);
   Box(new Rect(cx-29,cy-34,58,47),cream,23);
   foreach(int side in new[]{-1,1})Box(new Rect(cx+side*11-3,cy-16,6,8),night,3);
   Text(label,cx-66,cy+63,18,night,true,132);
  }
  if(b.staff)Cat(x+448,y+238,"店员",pine);
  Box(new Rect(x+383,y+270,118,55),Hex(0x895d44),8);
  if(b.open&&b.stock>0){
   float u=b.price>9?PingPong((float)((now%12000)/6000d),1)*.52f:t;
   Cat(x+86+265*u,y+302-Sin(u*PI)*69,locals[b.units%6],redRoof);
  }
  string hint=!b.open?"今日歇业":b.stock==0?"等待补货":b.price>9?"太贵了，顾客离开了":t<.55f?"进店选购":t<1?"走向收银台":b.staff?"店员结账":"等待收银";
  Text(hint,x+24,y+418,20,mint,true,490);
  if(Btn(x+538,y+84,312,52,b.open?"关店":"开始营业",b.open)){b.open=!b.open;ResetOrder(b);Persist();MerchantEvidence("open-toggle");}
  if(Btn(x+538,y+148,312,52,b.staff?"结束代班":"雇店员 · 每单 1 金",b.staff)){b.staff=!b.staff;ResetOrder(b);Persist();MerchantEvidence("staff-toggle");}
  if(Btn(x+538,y+212,312,52,"进货 3 份 · 9 金")&&b.stock<=9996&&Spend(9)){b.stock+=3;b.cost+=9;if(b.next==0)ResetOrder(b);Persist();MerchantEvidence("restock");}
  if(Btn(x+538,y+276,312,52,"上架自制面包 × 1")){
   if(life.bread<=0)Talk("去麦穗面包房加工面包");
   else if(b.stock<9999){life.bread--;b.stock++;if(b.next==0)ResetOrder(b);Persist();}
  }
  if(Btn(x+538,y+341,70,50,"−")&&b.price>3){b.price--;ResetOrder(b);Persist();}
  Text("售价 "+b.price,x+610,y+366,20,cream,true,166);
  if(Btn(x+780,y+341,70,50,"+")&&b.price<12){b.price++;ResetOrder(b);Persist();}
  if(Btn(x+538,y+405,312,54,"亲自收银",!b.staff&&t>=1)&&Serve(b,now,true)==0)Talk(hint);
  Text("货架 "+b.stock+"  ·  进货 "+b.cost+"  ·  营收 "+b.gross+"  ·  工资 "+b.wages+"  ·  净收入 "+(b.gross-b.cost-b.wages),x+26,y+487,19,cream,false,825);
  Text(receipt,x+26,y+533,18,gold,false,825);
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
