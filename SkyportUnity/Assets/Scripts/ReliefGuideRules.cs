// Shared presentation-only decision for the capital HUD and its task board.
// All settlement amounts and server actions remain in PortRelief.
public static class ReliefGuideRules {
 public enum Step { Busy, Bonus, Transit, Arrival, Done, Deliver, Buy, Refill, Earn }
 public static Step Resolve(bool pending,bool blocked,int delivered,int bonus,int cargo,int eta,int sell,bool canBuy,int supply){
  if(pending||blocked)return Step.Busy;
  if(delivered==24&&bonus>0)return Step.Bonus;
  if(cargo>0&&eta>0)return Step.Transit;
  if(cargo>0)return Step.Arrival;
  if(delivered==24)return Step.Done;
  if(sell>0)return Step.Deliver;
  if(canBuy)return Step.Buy;
  if(supply==0)return Step.Refill;
  return Step.Earn;
 }
 public static string Label(Step step){
  switch(step){
   case Step.Busy:return "查看结算状态";
   case Step.Bonus:return "领取分红";
   case Step.Transit:return "货船运输中";
   case Step.Arrival:return "货船已到港";
   case Step.Done:return "全城复明";
   case Step.Deliver:return "交付矿石";
   case Step.Buy:return "采购矿石";
   case Step.Refill:return "外港正在补货";
   default:return "前往码头接单";
  }
 }
}
