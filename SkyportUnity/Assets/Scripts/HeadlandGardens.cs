using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using R=UnityEngine.Random;
using V=UnityEngine.Vector3;

public partial class Pass {
 static readonly Vector2[] villageHomes={new(-12,10.4f),new(9,23),new(-6.35f,24),new(6.4f,31),new(-7.2f,34),new(7,40)};
 // Keep cosmetic placement independent of the seeded game, NPCs and combat.
 void HeadlandPlanting(){
  var original=R.state;
  try{
   R.InitState(40417);
   // The crowns overlap across the lane while the trunks stay off the track.
   foreach(var t in new V[]{
    new(4.8f,8.7f,1.4f),new(-3.6f,9.2f,1.5f),new(5.8f,8.1f,8.2f),
    new(-6.3f,10.6f,9.1f),new(-9,9.8f,16.7f),new(5.4f,9,19.4f),
    new(-5.6f,9.8f,28.3f),new(6,10.6f,27.2f),new(5.1f,8.5f,35.4f),
    new(-4.5f,10.7f,38.8f),new(-6.7f,11.3f,42.1f),new(5.2f,9.2f,44.5f),
    new(-3.9f,8.1f,46.8f),new(4.8f,12.3f,48.1f),new(-6.1f,11.1f,52.7f)
   })Tree(t.x,t.z,t.y);
   for(int i=0;i<26;i++){
    float z=F(12,52),x=F(11.4f,16.5f)*(i%2==0?1:-1);
    if(Bank(x,z)>3.5f&&!(x>0&&z>36))Tree(x,z,F(7.8f,13.4f));
   }
   gardenDress=Node("Windward gardens",transform,V.zero);
   var foliage=new Material(plant);foliage.SetFloat("_Mode",8);
   var bed=new Form();
   void FinishBeds(string label){
    if(bed.pts.Count==0)return;
    var stand=bed.Finish(label,gardenDress,foliage).GetComponent<MeshRenderer>();
    stand.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    bed=new Form();
   }
   V Radial(float a)=>new V(Sin(a),0,Cos(a));
   Color green=Hex(0x567434),young=Hex(0x9eb94d),blue=Hex(0x7442be),
    violet=Hex(0xb05fce),white=Hex(0xfff2da),honey=Hex(0xe9a235);
   // A folded blade with a darker root, two lobes and a tapered tip.
   void Blade(V p,V d,float width,Color c,float flex){
    V u=V.Cross(V.up,d).normalized*width;
    V m=p+d*.41f+V.up*width*.43f;
    int k=bed.Add(p,c*.62f,0,flex*.55f);
    bed.Add(m-u,c*.93f,0,flex);bed.Add(p+d,c*1.09f,1,flex);
    bed.Add(m+u,c,1,flex);bed.Add(m+V.up*width*.48f,c*1.16f,.5f,flex);
    for(int j=0;j<4;j++)bed.Tri(k+j,k+(j+1)%4,k+4);
   }
   void Rosette(V root,float size,int count){
    float a=F(0,6);
    for(int i=0;i<count;i++){
     V d=Radial(a+2.4f*i);
     Blade(root,(d*F(.33f,1.11f)+V.up*F(.31f,1.33f))*size,size*F(.14f,.26f),
       Color.Lerp(green,young,F(0,.64f))*F(.64f,1.05f),.42f);
    }
   }
   void Flower(V root,float h,Color c,bool spike){
    V stem=V.up*h+Radial(F(0,6))*(h*.27f);
    var tip=root+stem;
    V s=V.right*.009f;
    bed.Quad(root-s,tip-s,tip+s,root+s,green*.8f);
    for(int j=0;j<4;j++)Blade(root+stem*(.1f+.11f*j),(Radial(j*2.4f)+V.up*.66f)*h*.22f,.033f,green,.52f);
    if(spike){
     for(int j=0;j<13;j++){
      V d=Radial(j*2.4f);float w=h*(.052f+.004f*j);
      V b=tip-stem*(j*.033f);
      var petal=c*F(.77f,1.31f);V a=V.Cross(d,V.up)*w*.58f;
      bed.Quad(b,b+a+d*w*.58f,b+d*w-V.up*w*.63f,b-a+d*w*.68f,petal);
      bed.Quad(b,b-V.up*.57f*w-a*.78f,b+d*w*.96f-V.up*w*.74f,b-V.up*.5f*w+a*.78f,petal*.87f);
     }
    }else{
     float size=F(.048f,.082f);
     for(int j=0;j<7;j++){
      var d=Radial(j*.8976f)*size;V t=V.Cross(d,V.up)*.35f;
      V edge=tip+V.up*size*.29f;
      bed.Quad(tip,edge+d*.69f+t,edge+d,edge+d*.68f-t,c*F(.86f,1.04f));
     }
     bed.Quad(tip-s*2,tip+V.forward*.024f,tip+s*2,tip-V.forward*.024f,honey);
    }
   }
   void Garland(V a,V axis,V outwards,int count){
    for(int j=0;j<count;j++){
     V start=a+axis*(.155f*j)+outwards*F(.01f,.1f);
     int length=R.Range(3,9)+(int)(3*Sin(j*.51f));
     for(int k=0;k<length;k++){
      float t=k/(float)length;
      V v=start-V.up*(k*.123f)+axis*(.083f*Sin(j+k*.78f));
      V growth=(axis*F(-.26f,.26f)+outwards*F(.08f,.24f)-V.up*.18f)*(1.28f-.59f*t);
      Blade(v,growth,.096f,Color.Lerp(green,young,F(0,.66f))*F(.65f,1.13f),.16f+.39f*t);
      Blade(v,growth-axis*.22f,.074f,green*F(.65f,1.3f),.15f+.4f*t);
      if(k==0||k==1)Blade(v,outwards*.28f+V.up*F(.07f,.24f),.117f,green*1.24f,.35f);
      if(k==1&&j%3==1){
       var color=Color.Lerp(blue,violet,R.value);
       for(int n=0;n<18;n++){
        V q=v+outwards*.236f-V.up*(n*.034f);
        Blade(q,(Radial(n*2.4f)-V.up*.81f)*(.12f-n*.0047f),.053f,color*F(.85f,1.18f),.53f);
       }
      }
     }
    }
   }
   for(int side=-1;side<=1;side+=2){
    foreach(float z in new[]{-46,-37,-25,-17,-10,-34,-28,-32,-30}){
     bool grove=z>=-34&&z<=-28;
     if(grove&&side>0&&(z==-32||z==-30))continue;
     V p=At((grove?5.86f:3.94f)*side,z)+V.up*.235f;
     float size=grove?.83f:.53f;
     for(int n=0;n<28;n++){
      V q=p+Radial(n*2.4f)*size*F(.32f,1);
      Rosette(q,F(.19f,.41f),6);
      if(n<20)Flower(q,F(.39f,grove?.98f:.76f),n%4==0?white:Color.Lerp(blue,violet,R.value),n%4!=0);
     }
    }
    FinishBeds("Quayside planters");
    Garland(At(side*3.13f,-6.58f)+V.up*3.38f,V.right*side,V.back,62);
    FinishBeds("North gate wisteria");
   }
   foreach(var hut in villageHomes){
    V p=At(hut.x,hut.y)-V.up*.22f;
    float sign=-Sign(hut.x);
    Garland(p+new V(3.13f*sign,3.34f,-2.48f),V.forward,V.right*sign,13);
    Garland(p+new V(3.13f*sign,3.34f,1.07f),V.forward,V.right*sign,10);
    Garland(p+new V(2.96f*sign,3.13f,-2.69f),V.left*sign,V.back,29);
    for(int n=0;n<49;n++){
     float u=F(-2.9f,2.9f);
     if(Abs(u)<1.05f)continue;
     V q=At(hut.x+sign*F(3.1f,3.62f),hut.y+u)-V.up*.034f;
     Rosette(q,F(.24f,.57f),7);
     Flower(q,F(.47f,1.2f),n%3==0?white:violet,n%3!=0);
    }
    FinishBeds("Gable vines and foxgloves");
   }
   for(int section=0;section<7;section++){
    for(int n=0;n<74;n++){
     float z=F(-4,4)+section*8,side=n%2==0?1:-1;
     float x=Track(z)+side*F(z>20?2.24f:1.5f,z>20?4.8f:6.6f);
     if(Bank(x,z)<2.48f)continue;
     V p=At(x,z)-V.up*.046f;
     Rosette(p,F(.25f,.54f),9);
     if(n%3==2||n%7==3)continue;
     for(int j=0;j<6;j++){
      V d=Radial(2.4f*j)*F(.06f,.54f);
      V q=At(x+d.x,z+d.z)-V.up*.034f;
      if(j<3)Rosette(q,.23f,5);
      bool tall=n%5<2;
      Flower(q,F(.36f,tall?.86f:.57f),tall?Color.Lerp(blue,violet,R.value):n%7==0?honey:white,tall);
     }
    }
    FinishBeds("Wildflower verge "+section);
   }
  }finally{R.state=original;}
 }
}
