#if UNITY_STANDALONE
using UnityEngine;
using System;
public partial class Pass {
 void DeskQA(){
  try{
   void Check(bool ok,string message){if(!ok)throw new Exception(message);}
   state=new Save{cash=100,count=2};
   for(int i=0;i<3;i++)prices[i]=state.board.price[i]=BasePrice[i];
   Check(Funds==25,"default allocation");
   Submit(1,Funds,0);contract=1;Submit(1,10,0);
   Check(state.cash==65&&state.positions.Count==2,"two spot markets");
   spotMode=false;leverage=5;Submit(1,10,0);Submit(-1,10,0);
   Check(state.positions.Count==4&&state.cash==45&&total==100,"hedged balance");
   Submit(1,5,70);Check(state.cash==40&&state.orders.Count==1&&total==100,"reserve");
   Cancel(state.orders[0]);Check(state.cash==45&&state.orders.Count==0,"cancel");
   Submit(1,5,70);
   state=JsonUtility.FromJson<Save>(JsonUtility.ToJson(state));UpgradeWallet();
   prices[1]=state.board.price[1]=69;MatchOrders();
   Check(state.orders.Count==0&&state.positions.Count==5&&state.positions[0].entry==69,"limit reload");
   prices[1]=state.board.price[1]=63;MatchOrders();
   Check(state.positions.Count==4&&state.cash==40&&state.ruins==1,"isolated liquidation");
   var t=state.positions[3];prices[0]=125;Reduce(t,.5f);Check(state.cash==55.625f&&t.units==.125f,"reduce");Reduce(t,1);
   Check(state.cash==71.25f&&state.positions.Count==3,"sell rest");
   state=new Save{asset=2,amount=1,entry=140,direction=-1,margin=140};UpgradeWallet();UpgradeWallet();
   Check(state.positions.Count==1&&state.positions[0].side==-1&&total==140,"legacy migration");
   Debug.Log("DESK QA PASS");Application.Quit();
  }catch(Exception e){Debug.LogException(e);Application.Quit(1);}
 }
}
#endif
