using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 Transform cruiser;
 readonly Transform[] displays=new Transform[3];
 void StallScreen(V q){
  // Use the same cutaway as shop facades, including the grocer's far LOD.
  var close=blocks[blocks.Count-1];
  var far=close;
  if(grocerLOD&&close.transform.parent==grocerLOD.transform)
   far=grocerLOD.GetLODs()[1].renderers[0];
  shopScreens.Add(screens.Count,(close,far));
  FenceBox(q.x,q.z,.87f,1.61f,true);
 }
 void StreetDetails(){
  foreach(var v in data.venues){
   if(v.stall==0)continue;
   Color c=v.stall==1?redRoof:v.stall==2?pine:v.stall==3?blueRoof:v.stall==4?brown:teal;
   float s=Sign(v.x);
   V q=Pier(v.x+s*1.34f,v.z);
   if(TryBuildMarketStall(v.stall,v.name,q,s*90)){StallScreen(q);continue;}
   B(0,.45f,0,2.66f,.9f,1.07f,brown);
   for(int i=-6;i<=6;i++)B(i*.2f,.51f,-.56f,.17f,.78f,.07f,c);
   B(0,.96f,0,2.88f,.12f,1.21f,limestone);
   for(int i=-1;i<=1;i+=2){
    B(1.27f*i,1.36f,.19f,.116f,2.72f,.116f,beam);
    town.Beam(new V(1.27f*i,1.99f,.19f),new V(1.27f*i,2.3f,-.76f),.079f,brown);
    town.RoundProp(new V(1.23f*i,1.94f,-.39f),new V(.14f,.24f,.14f),gold,8);
   }
   for(int i=-5;i<=5;i++){
    Color tint=i%3==0?limestone:c;
    town.Beam(new V(i*.279f,2.67f,.58f),new V(i*.279f,2.34f,-.94f),.28f,tint,.065f);
    B(i*.279f,2.26f,-.94f,.281f,.18f,.06f,tint);
   }
   for(int i=-3;i<=3;i++){
    V a=new V(i*.285f,1.02f,-.16f);
    if(v.stall==1){town.PropPipe(a,a+V.up*.29f,.1f,.086f,pine);town.PropPipe(a+V.up*.29f,a+V.up*.48f,.046f,.046f,gold);}
    else if(v.stall>=4){town.PropPipe(a,a+V.up*.69f,.054f,.01f,silver,4);town.Block(a+V.up*.16f,new V(.23f,.05f,.05f),gold);}
    else town.RoundProp(a+V.up*.14f,new V(.14f,.17f,.13f),i%2==0?gold:redRoof,8);
   }
   Section(v.name,q,s*90);StallScreen(q);
  }
  for(int i=0;i<4;i++){
   float x=-14.3f-(i%2)*2,z=-8-i*1.92f;
   Tree(x,z,4.22f);
   for(int k=0;k<21;k++)town.RoundProp(Pier(x+F(-1.14f,1.14f),z+F(-.87f,.87f))+V.up*F(1.89f,3),V.one*.146f,Hex(0xff9e29),6);
  }
  // The winged compass above the two basins.
  if(!compassLandmark){
   V o=Pier(0,-31);
   town.PropPipe(o+V.up*2.54f,o+V.up*3.39f,.24f,.11f,gold,12);
   town.RoundProp(o+V.up*3.49f,V.one*.186f,gold);
   foreach(int s in new[]{-1,1})for(int j=0;j<7;j++){
    V at=o+new V(s*(.34f+j*.047f),3.19f+j*.059f,0);
    town.RoundProp(at,new V(.53f-j*.022f,.085f,.132f),j%2==0?gold:limestone,8,0,Quaternion.Euler(0,0,s*(16+j*6)));
   }
  }
  // Balcony with an arched colonnade on the villa's sea-facing facade.
  B(6.73f,3.1f,-53,1.6f,.23f,6.95f,limestone);
  for(int i=-3;i<=3;i++){
   B(6.08f,3.51f,-53+i,.112f,.93f,.112f,ivory);
   if(i%3==0)town.PropPipe(Pier(6.08f,-53+i),Pier(6.08f,-53+i)+V.up*3,.14f,.11f,ivory);
  }
  B(6.08f,3.99f,-53,.154f,.096f,6.4f,gold);
  Section("Gilded wings",V.zero);
  // Small fishing skiff with an outboard, two oars and baskets.
  Fit(town,"Skiff",V.zero);
  for(int j=-1;j<=1;j+=2){
   town.PropPipe(new V(.28f*j,.41f,0),new V(1.64f*j,.13f,-1.21f),.038f,.051f,brown);
   town.PropPipe(new V(.25f*j,.31f,1),new V(.25f*j,.73f,1),.18f,.26f,gold,10);
  }
  Section("Fishing skiff",new V(15,2.68f,-46),22);
  V cave=At(-7.4f,4);
  for(int i=0;i<11;i++){
   float a=PI*i/10;
   town.RoundProp(cave+new V(Cos(a)*1.92f,Sin(a)*2.68f,0),new V(.79f,.77f,1.28f),Hex(0x707986)*F(.77f,1.16f),8,.19f);
  }
  town.RoundProp(cave+V.forward*.41f,new V(1.68f,2.39f,.21f),Hex(0x192633),12);
  foreach(int s in new[]{-1,1}){
   V p=cave+new V(1.21f*s,0,-.74f);
   town.Beam(p-V.up,p+V.up*2.22f,.21f,brown);
   town.RoundProp(p+V.up*1.45f-V.forward*.16f,V.one*.172f,gold);
  }
  town.Block(cave+new V(0,2.11f,-.77f),new V(3.21f,.25f,.35f),brown);
  for(int i=0;i<6;i++){
   V p=At(5.7f+i%3*1.55f,7+i/3*1.72f);
   int h=i==1?4:7;
   for(int j=0;j<h;j++)F(.7f,.97f);
   Fit(town,"Column",p-V.up*.46f,height:h*.44f);
   town.Block(p+V.up*(h*.44f-.45f),new V(.95f,.22f,.95f),limestone);
   FenceBox(p.x,p.z,.49f,.49f);
  }
  Section("Old quarry",V.zero);
  FenceBox(-7.4f,4,2.82f,1.43f,true); // match the solid quarry facade; keep players and lens outside
  // Tapered hull, teak deck, wraparound glazing, sun deck and bow rail.
  for(int j=0;j<15;j++){
   float t=j/14f,r=1.36f*Sqrt(Max(.004f,1-Pow(t,3)));
   if(j==0)Fit(town,"Hull",V.zero);
   foreach(int s in new[]{-1,1}){
    V a=new V(s*r,.98f+t*t*.2f,j*.57f);
    town.PropPipe(a,a+V.up*.52f,.024f,.024f,silver,5);
    if(j>0)town.Beam(a+V.up*.52f,new V(s*1.36f*Sqrt(1-Pow((j-1)/14f,3)),1.5f+t*t*.2f,(j-1)*.57f),.045f,ivory);
   }
  }
  B(0,1.36f,3,2.2f,.78f,4.5f,ivory);
  B(0,1.94f,3,2.13f,.52f,3.77f,Hex(0x214e6b));
  B(0,2.27f,2.9f,2.46f,.136f,4.4f,ivory);
  B(0,2.58f,2.55f,1.61f,.54f,1.85f,blueRoof);
  B(0,2.94f,2.36f,1.99f,.128f,2.48f,ivory);
  for(int i=-1;i<=1;i++)B(0,2,3+i,2.18f,.64f,.105f,ivory);
  cruiser=town.Finish("Evening Star",transform,earth);town=new();
  for(int i=0;i<3;i++){
   V p=i==0?Pier(-4.85f,-12):i==1?Pier(4.85f,-12):Pier(-13,-11);
   town.PropPipe(p,p+V.up*1.6f,.044f,.044f,brown);
   town.Block(p+V.up*1.58f,new V(.43f,.43f,.061f),gold,Quaternion.Euler(0,0,45));
   displays[i]=town.Finish("Harvest",transform,toon);town=new();
  }
 }
 void DayLife(){
  cruiser.gameObject.SetActive(life.yacht);
  cruiser.position=new V(16.8f,2.57f+.056f*Sin(time),-36.4f);cruiser.rotation=Quaternion.Euler(0,90,0);
  RefreshFarmArt();
  for(int i=0;i<3;i++)displays[i].gameObject.SetActive(life.farm.plots[i].Status(FarmNow())==FarmStatus.Mature);
  Retail();Auction();RefreshOwnedShopSign();
 }
 bool Shopkeeper(Local actor,int i,float u,ref V pos,ref V facing,ref float step){
  // Shift workers stay by their counter. Walkers pause to look at nearby stalls.
  if(i>=10){
   var v=data.venues[actor.place];
   // Taller artisan models stand at the far end of their counter, away
   // from the normal player approach. Keep the venue/navigation unchanged.
   bool artisan=actor.imported!=null&&(v.stall==4||v.stall==5);
   pos=v.point+new V(Sign(v.x)*.51f,0,artisan?-1.07f:.85f);
   facing=new V(-Sign(v.x),0,0);step=0;return false;
  }else if(i==1||i==3){
   // Deliver purchases at the grocer and the bakery, away from the central fountain.
   V counter=Place(i==1?"bread":"shop").point;
   float route=time+actor.phase-actor.pause;
   float f=PingPong(route,14);
   float walk=Clamp01((f-1)/6);
   V start=Pier(-2.1f,counter.z);
   pos=V.Lerp(start,counter,walk);
   facing=(Repeat(route,28)>21?V.right:V.left);
   step=f>1&&f<7?Sin(time*9):0;
   return f>1&&f<7;
  }else if(i<8&&(u<2||u>10)){
   facing=V.right*Sign(pos.x);step=0;
  }
  return actor.from!=actor.to&&u>2&&u<10;
 }
}

