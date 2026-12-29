using System;

public static class PigTests {
 public static void RunAll(){
  void Check(bool ok,string name){if(!ok)throw new Exception("Pig QA "+name);}
  var s=new PigSave();
  int stock=1,feed=2;
  float cash=12;
  long t=1700000000000L;
  bool Act(int i,string op)=>s.Apply(i,op,t,ref feed,ref stock,ref cash)=="";
  Check(Act(0,"buy")&&cash==0&&!Act(1,"buy"),"cost");
  Check(Act(1,"legacy")&&stock==0&&!Act(0,"legacy"),"legacy");
  var other=s.slots[1];
  Check(s.slots[0].id!=other.id && !Act(0,"feed")&&feed==2,"dry");
  Check(Act(0,"water")&&Act(0,"feed")&&!Act(0,"feed")&&feed==1,"consume once");
  Check(s.slots[0].At(t+14999).kg==12 && s.slots[0].At(t+15000).kg==14,"first tick");
  t+=86400000;
  var p=s.slots[0].At(t);
  Check(p.kg==20&&p.health==88&&p.water==2&&p.Hunger==100&&p.Price==17,"offline");
  Check(s.slots[0].kg==12&&s.slots[0].At(t).kg==20,"read only");
  Check(Act(0,"feed")&&feed==0,"second ration");
  t+=90000;
  p=s.slots[0].At(t);
  Check(p.kg==24&&p.food==2&&p.water==0&&!p.Growing,"water pause");
  Check(Act(0,"water")&&s.slots[0].since==t,"resume");
  t+=30000;
  Check(Act(0,"clean")&&s.slots[0].health==80&&s.slots[0].clean==6,"dirty penalty");
  int rev=s.rev;
  Check(!Act(0,"feed")&&s.rev==rev&&feed==0,"empty bag");
  Check(Act(0,"sell")&&!Act(0,"sell")&&cash==22,"replay");
  Check(other==s.slots[1]&&other.kg==12&&other.water==0,"isolation");
  Check(!Act(0,"legacy")&&Act(0,"buy")&&s.slots[0].id>other.id,"replacement");
  feed=6;
  for(int i=0;i<6;i++){
   if(s.slots[0].At(t).water<6)Check(Act(0,"water"),"refill");
   if(s.slots[0].At(t).clean<6)Check(Act(0,"clean"),"wash");
   Check(Act(0,"feed"),"meal");
   t+=60000;
  }
  feed=1;
  Check(s.slots[0].At(t).Price==60&&!Act(0,"feed")&&feed==1,"adult cap");
  int n=stock;Check(Act(0,"collect")&&stock==n+1&&!Act(0,"collect"),"one litter");
  s=new PigSave();cash=15;feed=0;
  Check(Act(0,"buy")&&Act(0,"sack")&&cash==1&&feed==2&&!Act(0,"sack"),"feed sack");
 }
}

#if UNITY_STANDALONE
public partial class Pass {
 void PigQA(){
  PigTests.RunAll();
  var a=new PigSave();
  float cash=12;int stock=0,feed=0;
  a.Apply(1,"buy",1700000000000L,ref feed,ref stock,ref cash);
  var b=UnityEngine.JsonUtility.FromJson<PigSave>(UnityEngine.JsonUtility.ToJson(a));
  if(!b.Valid||b.slots[1].id!=1||b.at!=a.at)throw new Exception("Pig QA save");
  UnityEngine.Debug.Log("Pig QA PASS");
 }
}
#endif
