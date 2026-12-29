using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
public partial class Pass {
 int recipe=-1,grade;
 float loaded;
 readonly string[] recipes={"小麦 → 面粉","面粉 → 面包","玉米 → 饲料","萝卜 → 炖菜","鲜鱼 → 烤鱼"};
 int Ingredient(int k)=>k==0?life.produce[0]:k==1?life.flour:k==2?life.produce[1]:k==3?life.produce[2]:MealFish(life.fishing)>=0?1:0;
 void TakeProduct(){
  int k=recipe;if(k<0||grade==0||Ingredient(k)<1){Talk("原料不足");return;}
  if((k==0||k==2||k==3)&&HaveCrop)state.errands|=UsedCrop;
  if(k==4)state.errands|=FishDinner;
  if(k==0){life.produce[0]--;life.flour++;}
  if(k==1){life.flour--;life.bread+=grade;}
  if(k==2){life.produce[1]--;life.feed+=grade;}
  if(k==3){life.produce[2]--;life.dishes+=grade;}
  if(k==4){life.fishing.fish[MealFish(life.fishing)]--;life.dishes+=grade;}
  recipe=-1;grade=0;Persist();Talk("加工完成，成品已入库");
 }
 void Workshop(){
  float x=W/2-305,y=Ht/2-264;
  Text("麦 "+life.produce[0]+"   面粉 "+life.flour+"   玉米 "+life.produce[1]+"   萝卜 "+life.produce[2]+"   饲料 "+life.feed,x+26,y+92,18,cream,false,554);
  if(recipe<0){
   for(int k=0;k<5;k++)if(Btn(x+25,y+120+62*k,560,52,recipes[k]+"    ·    装料",Ingredient(k)>0)){
    if(Ingredient(k)==0){Talk("原料不足");return;}
    recipe=k;loaded=Time.unscaledTime;grade=0;
   }
   int price=life.bread*5+life.dishes*6;
   if(Btn(x+25,y+442,560,58,"卖面包 "+life.bread+" 与料理 "+life.dishes+"    +"+price+" 金",price>0)&&price>0){
    life.bread=life.dishes=0;state.cash+=price;Persist();
   }
  }else{
   float t=PingPong((Time.unscaledTime-loaded)*.75f,1);
   Text(recipes[recipe],x+25,y+160,24,cream,true,560);
   if(grade==0){
    Box(new Rect(x+55,y+220,500,20),night);Box(new Rect(x+255,y+220,100,20),mint);
    Box(new Rect(x+50+500*t,y+205,10,50),gold);
    if(Btn(x+25,y+292,560,64,"指针对准绿色区域时出锅",true))grade=Abs(t-.5f)<=.1f?2:1;
   }else if(Btn(x+25,y+292,560,64,(grade==2?"优质":"普通")+"  ·  领取成品 ×"+(recipe==0?1:grade),true))TakeProduct();
   if(Btn(x+25,y+400,560,48,"退回原料")){recipe=-1;grade=0;}
  }
 }
}
