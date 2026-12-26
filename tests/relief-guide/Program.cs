using Rules=ReliefGuideRules;
using Step=ReliefGuideRules.Step;
int count=0;
void Check(Step expected,bool pending=false,bool blocked=false,int delivered=0,int bonus=0,int cargo=0,int eta=0,int sell=0,bool canBuy=false,int supply=24){
 var actual=Rules.Resolve(pending,blocked,delivered,bonus,cargo,eta,sell,canBuy,supply);
 if(actual!=expected)throw new Exception($"Expected {expected}, got {actual}");
 count++;
}
Check(Step.Earn); // ordinary new player with 5 gold, no ore
Check(Step.Buy,canBuy:true); // after a first dock delivery
Check(Step.Deliver,sell:6,canBuy:true);
Check(Step.Transit,cargo:6,eta:20,sell:6,canBuy:true);
Check(Step.Arrival,cargo:6,eta:0,sell:6);
Check(Step.Refill,supply:0);
Check(Step.Deliver,sell:3,supply:0);
Check(Step.Bonus,delivered:24,bonus:6,cargo:6,eta:20);
Check(Step.Transit,delivered:24,cargo:6,eta:20);
Check(Step.Arrival,delivered:24,cargo:6);
Check(Step.Done,delivered:24);
Check(Step.Busy,pending:true,delivered:24,bonus:6);
Check(Step.Busy,blocked:true,canBuy:true);
if(Rules.Label(Step.Earn)!="前往码头接单"||Rules.Label(Step.Buy)!="采购矿石")throw new Exception("misleading HUD label");
foreach(Step step in Enum.GetValues<Step>())if(string.IsNullOrEmpty(Rules.Label(step))||Rules.Label(step).Length>8)throw new Exception($"invalid HUD label: {step}");
Console.WriteLine($"PASS relief guide: {count} state-priority fixtures and all labels");

Pass.VerifyReliefBoard();
