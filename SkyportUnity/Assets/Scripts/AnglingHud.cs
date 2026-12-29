using UnityEngine;
using static UnityEngine.Mathf;
using static Form;

public partial class Pass {
 // IMGUI draws status only. The rod button is tracked in Update by finger id.
 void RodAction(Rect a,string title,bool hotNow=false){
  bool down=fishOwner!=FishNone;
  Color ink=hotNow?Hex(0xb54723):down?Hex(0x226860):oldInk;
  Box(a,Wash(ink,.94f),a.height*.5f);
  Box(a,hotNow?cream:brass,a.height*.5f,2);
  float u=a.x+38,v=a.center.y;
  Box(new Rect(u-19,v-19,38,38),paperGold,19,2);
  Box(new Rect(u-9,v-9,18,18),paperGold,9,2);
  float z=crank+1.1f;
  Stroke(u,v,u+21*Cos(z),v+21*Sin(z),cream,3);
  AtlasGem(u+21*Cos(z),v+21*Sin(z),4,cream);
  Text(title,a.x+62,v,22,cream,true,a.width-74);
 }
 bool FishOption(Rect r,string text,bool bright=false){
  Box(r,bright?Wash(paperGold,.98f):Wash(oldInk,.88f),9);
  Box(r,Wash(brass,.62f),9,1.3f);
  Text(text,r.x,r.center.y,19,bright?oldInk:cream,true,r.width);
  return GUI.Button(r,"",GUIStyle.none);
 }
 void FishStock(){
  float x=W-696,y=Ht*.5f-308;
  Book(new Rect(x,y,668,616));
  Heading("鱼桶   /   我的渔获",x+27,y+46,25,paperGold);
  if(FishOption(new Rect(x+512,y+18,128,55),"返回")){CancelFishing();Cue(1);return;}
  Text("鲜鱼可在工坊烤制。点右侧按件出售、放生或丢弃。",x+28,y+96,17,quietInk,false,601);
  int rank=Clamp(life.fishing.rodRank,0,2);
  var upgrade=new Rect(x+343,y+533,293,57);
  if(rank<2){
   if(FishOption(upgrade,"鱼竿 "+(rank+1)+" 阶   ·   升级 "+RodPrices[rank]+" 金",state.cash>=RodPrices[rank])){
    if(UpgradeRod(life.fishing,ref state.cash)){Cue(7);Persist();}
    else{Cue(1);Talk("金币不足");}
   }
  }else Text("鱼竿 3 阶   ·   已满级",upgrade.x,upgrade.center.y,20,paperGold,true,upgrade.width);
  for(int i=0;i<CatchCount;i++){
   float u=x+25+i/7*318,v=y+133+i%7*67;
   int count=life.fishing.fish[i];
   Color tint=count==0?quietInk:i==9||i==12?paperGold:cream;
   Text(FishNames[i],u,v+24,18,tint,false,109);
   Text("× "+count,u+106,v+24,16,tint,false,66);
   string verb=SellLabel(i);
   var r=new Rect(u+171,v,131,52);
   if(count>0){
    if(FishOption(r,verb)){TradeCatch(i);return;}
   }else Text(verb,r.x,r.center.y,18,Wash(quietInk,.62f),true,r.width);
   Stroke(u,v+60,u+302,v+60,Wash(brass,.26f));
  }
 }
 static string SellLabel(int i)=>FishPrices[i]>0?"卖出  +"+FishPrices[i]+" 金":i==7?"放生":"丢弃";
 void TradeCatch(int i){
  var bag=life.fishing;
  if(bag.fish[i]<=0)return;
  if(FishPrices[i]>0){
   if(!SellFish(bag,i,ref state.cash)){Talk("金币已达上限");return;}
   Cue(7);Talk(FishNames[i]+"  +"+FishPrices[i]+" 金币");
  }else{
   bag.fish[i]--;bag.released++;
   if(i==7)SampleSound(46,1,48);else Cue(1);
   Talk((i==7?"已放生":"已丢弃")+FishNames[i]);
  }
  if(FishingActive)CancelFishing();else if(bucketMenu)RefreshCreel();
  Persist();
 }
 bool DrawFishingControl()=>AtFishingSpot&&FishingHUD();
 bool FishingHUD(){
  if(bucketMenu){FishStock();
   if(fade>0){Box(new Rect(41,Ht-130,340,62),night,14);Text(message,41,Ht-99,19,cream,true,340);}
   return true;}
  if(!AtFishingSpot)return false;
   var c=castLine;
  Rect a=FishButton,b=FishExit;
  if(!FishingActive){
   if(FishOption(FishMarket,HasCatch?"查看渔获":"我的鱼桶")){bucketMenu=true;BeginAnglingView();Cue(17);}
   RodAction(a,Handheld?"按住抛竿":"按住 F 抛竿");return true;
  }
  Box(b,Wash(oldInk,.82f),34);
  Text(Handheld?"收竿":"收竿   X",b.x,b.center.y,20,cream,true,b.width);
  float x=44,y=Ht-177;
  bool landed=c.phase==CastPhase.Landed,lost=c.phase==CastPhase.Lost;
  if(landed||lost){
   float top=Ht*.5f-118;
   var r=new Rect(x,top,366,254);
   Box(r,Wash(oldInk,.92f),12);
   Stroke(x+24,top+12,x+342,top+12,brass,2);
   int k=c.species;
   string title=lost?"脱钩":FishNames[k];
   if(lost)title=c.tension>=1?"断线":c.failure.Contains("提早")?"空竿":"脱钩";
   Heading(title,x+28,top+53,32,paperGold);
   string desc=k<6?c.cm+" 厘米   "+(c.kg<1?RoundToInt(c.kg*1000)+" 克":c.kg.ToString("0.00")+" 千克"):k<9?"活物   ·   "+c.cm+" 厘米":k==9||k==12?"罕见的海中宝物":"海里的旧物";
   Text(lost?c.failure:desc,x+28,top+100,20,cream,false,320);
   string line=!prize?"未能放入，已放回":k<6?(record?"本机新纪录":"本机最长 "+bestCm+" 厘米")+"  ·  可烤制":k==7?"海龟可以放回大海":k<9?"已放入鱼桶":"已收入渔获";
   Text(lost?"观察浮漂，张力保持在青色区":line,x+28,top+139,17,mint,false,321);
   if(prize&&FishOption(new Rect(x+24,top+178,316,56),SellLabel(k),FishPrices[k]>0))TradeCatch(k);
   RodAction(a,Handheld?"再抛一竿":"再抛 F");return true;
  }
  if(c.phase==CastPhase.Lift||c.phase==CastPhase.Drop){
   if(c.phase==CastPhase.Lift&&c.elapsed>.76f){
    Box(new Rect(40,Ht-132,274,86),night,8);
    Heading(FishNames[c.species],64,Ht-90,27,paperGold);
   }
   return true;
  }
  bool charge=c.phase==CastPhase.Charge,reel=c.phase==CastPhase.Reel,bite=c.phase==CastPhase.Bite;
  float v=reel?c.tension:charge?c.Reach:bite?1-c.elapsed/c.Window:0;
  string label=charge?"松手抛竿":reel?c.tension>.73f?"松手卸力":"按住收线":bite?"立即提竿":"等咬钩";
  string hint=charge?(openBay?(Handheld?"左右滑动瞄准":"A / D 调整方向"):"松手抛竿"):reel?c.tension>.76f?"松手卸力":c.tension<.23f?"快收紧鱼线":c.run>.62f?"鱼在冲刺":"稳住张力":bite?"浮漂沉了，提竿！":c.phase==CastPhase.Flight?"鱼线放出":c.Nibble>.1f?"试饵，先别动":"等浮漂完全下沉";
  string caption=reel?"剩余 "+(Vector3.Distance(waterHit,fishNear)).ToString("0.0")+" 米":charge?c.Reach<.38f?"浅滩":c.Reach<.76f?"湾口":"深水":waterHit.y<1?"溪流":openBay?"白帆栈桥":"海湾";
  Box(new Rect(x,y,469,120),Wash(oldInk,.88f),12);
  Heading(hint,x+24,y+37,23,bite?paperGold:cream,false,263);
  Text(caption,x+287,y+37,18,paperGold,true,163);
  if(charge||reel||bite){
   var bar=new Rect(x+26,y+79,417,13);
   Box(bar,Wash(cream,.23f),7);
   if(reel){
    Box(new Rect(bar.x,bar.y,bar.width*.16f,13),Hex(0x6095b6),6);
    Box(new Rect(bar.x+.22f*bar.width,bar.y,bar.width*.52f,13),Hex(0x66d4c0),6);
    Box(new Rect(bar.x+.80f*bar.width,bar.y,bar.width*.20f,13),hot,6);
   }else{
    if(v>.01f)Box(new Rect(bar.x,bar.y,bar.width*v,13),bite?hot:paperGold,7);
    if(charge)for(int j=1;j<3;j++)Stroke(bar.x+bar.width*.38f*j,y+70,bar.x+bar.width*.38f*j,y+102,cream,2);
   }
   float nx=bar.x+bar.width*v;
   Stroke(nx,y+68,nx,y+103,cream,4);AtlasGem(nx,y+68,6,cream);
  }else Text("看红色漂尖，试饵时不要拉竿",x+25,y+84,18,mint,false,420);
  RodAction(a,label,bite);
  if(!Handheld)Text("F",a.center.x-25,a.y-21,20,cream,true,50);
  return true;
 }
}
