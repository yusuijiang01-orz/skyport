using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 void SeatShell(Form f,Color body,Color cushion){
  int n=32,start=f.pts.Count;float[] radii={.42f,.65f,.76f,.76f,.64f},heights={.15f,.24f,.49f,.79f,.79f};
  for(int ring=0;ring<5;ring++)for(int i=0;i<n;i++){
   float a=2*PI*i/n,rr=radii[ring],y=heights[ring]-Max(0,Cos(a))*.25f*(ring>=3?1:0);
   f.Add(new V(Sin(a)*rr,y,Cos(a)*rr),ring==4?cushion:body);
  }
  for(int ring=1;ring<5;ring++)for(int i=0;i<n;i++){
   int j=start+ring*n+i,k=start+ring*n+(i+1)%n;f.Join(j-n,k-n,k,j);
  }
  f.RoundProp(new V(0,.49f,-.03f),new V(.59f,.14f,.48f),cushion,24);
  f.RoundProp(new V(0,.79f,-.41f),new V(.57f,.34f,.16f),cushion,24);
  f.PropPipe(new V(-.49f,.93f,.30f),new V(.49f,.93f,.30f),.035f,.035f,Hex(0xdbac66),12);
 }
 void CreateCarousel(){
  float h=CapitalOrigin.y;var root=Node("Emoji carousel",parkRoot,carouselCenter+V.up*h);
  Color red=Hex(0xa7343b),g=Hex(0xdeaf65),creamStone=Hex(0xffe5ba),teal=Hex(0x347b81),dark=Hex(0x303a4b);
  var baseArt=new Form();baseArt.PropPipe(V.zero,V.up*.17f,4.9f,4.9f,Hex(0xc8b594),64);
  baseArt.PropPipe(V.up*.17f,V.up*.27f,4.78f,4.78f,g,64);baseArt.PropPipe(V.zero,V.up*4.87f,.36f,.24f,teal,32);
  for(int k=0;k<8;k++)baseArt.PropPipe(V.up*(.5f+k*.51f),V.up*(.58f+k*.51f),.52f,.52f,g,32);
  baseArt.Finish("Carousel carved base",root,parkPaint);
  var plat=new Form();plat.PropPipe(V.up*.27f,V.up*.45f,4.64f,4.64f,red,64);plat.PropPipe(V.up*.45f,V.up*.48f,4.44f,4.44f,creamStone,64);
  for(int i=0;i<64;i++){float a=2*PI*i/64;V r=new(Sin(a),0,Cos(a));plat.Block(r*4.57f+V.up*.39f,new V(.23f,.16f,.075f),i%2==0?g:teal,Quaternion.Euler(0,a*Rad2Deg,0));}
  carouselDeck=plat.Finish("Rotating platform",root,parkPaint);
  var roof=new Form();var bulbs=new Form();
  for(int i=0;i<48;i++){
   float a=i*2*PI/48,b=(i+1)*2*PI/48;V P(float t,float r,float y)=>new(Sin(t)*r,y,Cos(t)*r);Color c=(i/3)%2==0?red:creamStone;
   roof.Quad(P(a,.6f,5.7f),P(b,.6f,5.7f),P(b,3.5f,4.92f),P(a,3.5f,4.92f),c);
   roof.Quad(P(a,3.5f,4.92f),P(b,3.5f,4.92f),P(b,4.82f,4.48f),P(a,4.82f,4.48f),c);
   roof.PropPipe(P(a,4.82f,4.46f),P(b,4.82f,4.46f),.115f,.115f,g,8,false);bulbs.RoundProp(P(a,4.82f,4.35f),V.one*.095f,Hex(0xffdc83),10);
  }
  roof.RoundProp(V.up*5.78f,new V(.62f,.35f,.62f),g,24);roof.PropPipe(V.up*5.9f,V.up*6.63f,.16f,.04f,g,14);roof.Finish("Scalloped canopy",root,parkPaint);bulbs.Finish("Carousel rim bulbs",root,lamps);
  carouselSeats=new Transform[8];Color[] color={Hex(0xffbe29),Hex(0xf5f0fa),Hex(0xffb629),Hex(0xffc93d),Hex(0xef914f),Hex(0x78b759),Hex(0xf3eada),Hex(0xe34848)};
  Color ink=Hex(0x3a2639),pink=Hex(0xe96889),blue=Hex(0x51b8fa);
  for(int i=0;i<8;i++){
   var f=new Form();SeatShell(f,color[i],i==1?pink:teal);
   if(i==0){
    f.RoundProp(new V(0,.48f,.55f),new V(.62f,.42f,.30f),color[i],32);
    f.RoundProp(new V(0,.44f,.825f),new V(.37f,.20f,.10f),ink,20);f.RoundProp(new V(0,.50f,.903f),new V(.30f,.055f,.025f),Color.white,20);
    foreach(float s in new[]{-1f,1f}){
     f.Beam(new V(s*.09f,.67f,.805f),new V(s*.24f,.74f,.785f),.041f,ink);f.Beam(new V(s*.24f,.74f,.785f),new V(s*.39f,.67f,.745f),.041f,ink);
     f.RoundProp(new V(s*.49f,.48f,.76f),new V(.10f,.19f,.08f),blue,18,0,Quaternion.Euler(0,0,s*25));
    }
   }else if(i==1){
    f.RoundProp(new V(0,.8f,.64f),new V(.42f,.47f,.33f),Color.white,24);f.RoundProp(new V(0,.59f,.88f),new V(.29f,.19f,.16f),Hex(0xf5a6bf),20);
    f.PropPipe(new V(0,1.13f,.71f),new V(0,1.63f,.78f),.13f,.012f,g,20);
    for(int j=0;j<6;j++)f.RoundProp(new V(-.29f-j*.025f,.98f-j*.09f,.60f-j*.05f),new V(.15f,.23f,.14f),j%2==0?pink:blue,16);
    foreach(float s in new[]{-1f,1f}){f.PropPipe(new V(s*.24f,1.07f,.62f),new V(s*.34f,1.39f,.58f),.115f,.012f,Color.white,14);f.RoundProp(new V(s*.29f,.87f,.86f),V.one*.06f,ink,14);}
   }else{
    foreach(float s in new[]{-1f,1f}){
     if(i==2){f.RoundProp(new V(s*.22f,.76f,.68f),new V(.13f,.14f,.06f),pink,18);f.RoundProp(new V(s*.35f,.76f,.63f),new V(.13f,.14f,.06f),pink,18);f.Block(new V(s*.285f,.68f,.69f),new V(.18f,.18f,.07f),pink,Quaternion.Euler(0,0,45));}
     else if(i==3){f.RoundProp(new V(s*.25f,.73f,.70f),new V(.22f,.14f,.07f),ink,20);f.Beam(new V(s*.16f,.77f,.766f),new V(s*.32f,.82f,.74f),.026f,steelRide);}
     else if(i==4){f.PropPipe(new V(s*.48f,.80f,.24f),new V(s*.53f,1.22f,.28f),.19f,.01f,color[i],14);f.RoundProp(new V(s*.24f,.72f,.70f),new V(.07f,.095f,.045f),ink,18);}
     else if(i==5){f.RoundProp(new V(s*.49f,.93f,.37f),new V(.24f,.24f,.21f),color[i],24);f.RoundProp(new V(s*.49f,1,.53f),new V(.13f,.14f,.08f),Color.white,20);f.RoundProp(new V(s*.49f,1.02f,.60f),V.one*.055f,ink,14);}
     else if(i==6){f.RoundProp(new V(s*.53f,.96f,.20f),new V(.24f,.23f,.18f),ink,24);f.RoundProp(new V(s*.25f,.71f,.70f),new V(.17f,.15f,.055f),ink,18);f.RoundProp(new V(s*.25f,.73f,.75f),V.one*.036f,Color.white,12);}
     else {f.PropPipe(new V(s*.63f,.15f,0),new V(s*.63f,.8f,.12f),.13f,.07f,steelRide,16);f.RoundProp(new V(s*.26f,.62f,.69f),new V(.15f,.14f,.055f),blue,20);}
    }
    f.RoundProp(new V(0,.48f,.72f),new V(i==5?.35f:.24f,.065f,.04f),ink,18);
   }
   f.PropPipe(new V(0,.48f,-.58f),new V(0,4.0f,-.58f),.043f,.043f,g,12);
   carouselSeats[i]=f.Finish("Sculpted emoji "+carouselNames[i],root,parkPaint);
  }
  PositionCarousel(0);
 }
 void PositionCarousel(float t){
  float a=t*360;carouselDeck.localRotation=Quaternion.Euler(0,a,0);
  for(int i=0;i<carouselSeats.Length;i++){Quaternion rot=Quaternion.Euler(0,a+45*i,0);carouselSeats[i].localPosition=rot*V.forward*CarouselRadius+V.up*(.52f+.27f*Sin(t*4*PI+i*.84f));// Positive angular motion is tangential (+90 degrees), not radial. The seat, face and passenger share this heading.
   carouselSeats[i].localRotation=rot*Quaternion.Euler(0,90,0);}
 }
 void CreateDropTower(){
  var root=Node("Thirty metre drop tower",parkRoot,dropCenter+V.up*CapitalOrigin.y);Color frame=Hex(0x3d5861),g=Hex(0xddae62),red=Hex(0xad3b3c),stone=Hex(0xc7b9a8);
  var f=new Form();var bulbs=new Form();f.PropPipe(V.zero,V.up*.23f,2.65f,2.65f,stone,48);f.PropPipe(V.up*.23f,V.up*.38f,2.20f,2.20f,frame,36);
  for(int i=0;i<4;i++){float a=(45+i*90)*Deg2Rad;V p=new(Sin(a)*.72f,0,Cos(a)*.72f),q=Quaternion.Euler(0,90,0)*p;f.PropPipe(p,p+V.up*31.8f,.11f,.10f,frame,12);
   for(int j=0;j<15;j++){float y=j*2.0f;f.Beam(p+V.up*y,q+V.up*y,.075f,steelRide);f.Beam(p+V.up*y,q+V.up*(y+2),.075f,frame);if(j%2==0)bulbs.RoundProp(p+V.up*(y+.2f)+p.normalized*.16f,V.one*.073f,g,8);}}
  f.PropPipe(V.up*.5f,V.up*32,.28f,.28f,steelRide,24);f.PropPipe(V.up*31.8f,V.up*32.35f,1.35f,1.35f,red,36);f.PropPipe(V.up*32.35f,V.up*33.05f,1.35f,.30f,g,36);f.Finish("Steel drop car guides",root,parkMetal);bulbs.Finish("Tower safety lamps",root,lamps);
  var cab=new Form();cab.PropPipe(V.up*.05f,V.up*.27f,1.98f,1.98f,red,48);cab.PropPipe(V.up*.27f,V.up*.33f,1.84f,1.84f,steelRide,48);cab.PropPipe(V.up*.35f,V.up*1.6f,.68f,.68f,frame,24);
  for(int i=0;i<8;i++){Quaternion q=Quaternion.Euler(0,i*45,0);V p=q*V.forward*1.16f;
   cab.Block(p+V.up*.48f,new V(.66f,.20f,.70f),Hex(0x365e77),q);cab.Block(p+V.up*.89f-q*V.forward*.27f,new V(.66f,.81f,.18f),Hex(0x365e77),q);
   foreach(float s in new[]{-.31f,.31f})cab.PropPipe(p+q*new V(s,.67f,-.28f),p+q*new V(s,1.05f,.40f),.045f,.045f,g,12);
   cab.PropPipe(p+q*new V(-.31f,1.05f,.4f),p+q*new V(.31f,1.05f,.4f),.045f,.045f,g,12);}
  dropCab=cab.Finish("Circular gondola",root,parkPaint);dropCab.localPosition=V.up*.20f;dropSeat=Node("Front seat",dropCab,V.forward*1.16f);
 }
 void CreateWheel(){
  var root=Node("Giant observation wheel",parkRoot,wheelCenter+V.up*CapitalOrigin.y);Color steel=Hex(0x547987),g=Hex(0xdaa85c),white=Hex(0xdde5e0),dark=Hex(0x294552);
  var f=new Form();foreach(float x in new[]{-1.65f,1.65f})foreach(float z in new[]{-3.05f,3.05f}){V p=new(x,0,z);f.Block(p+V.up*.18f,new V(1.10f,.36f,1.1f),Hex(0xb5aea0));f.PropPipe(p+V.up*.35f,new V(x*.31f,WheelAxle,0),.31f,.18f,steel,18);}
  f.PropPipe(new V(-2.25f,WheelAxle,0),new V(2.25f,WheelAxle,0),.55f,.55f,dark,32);f.Block(new V(0,.23f,0),new V(3.9f,.46f,5.4f),dark);f.Finish("Wheel foundations",root,parkMetal);
  var rim=new Form();var lights=new Form();
  for(int j=0;j<144;j++){float a=j*2*PI/144,b=(j+1)*2*PI/144;V P(float t,float x,float r)=>new(x,Cos(t)*r,Sin(t)*r);
   foreach(float x in new[]{-.62f,.62f})rim.PropPipe(P(a,x,WheelRadius),P(b,x,WheelRadius),.104f,.104f,white,8,false);
   if(j%3==0){rim.Beam(P(a,-.62f,WheelRadius),P(a,.62f,WheelRadius),.08f,steel);lights.RoundProp(P(a,.76f,WheelRadius),V.one*.12f,j%6==0?g:Hex(0xa2e0e8),10);}
   if(j%9==0){foreach(float x in new[]{-.62f,.62f})rim.PropPipe(new V(x,0,0),P(a,x,WheelRadius),.066f,.066f,steel,10,false);rim.Beam(P(a,-.62f,WheelRadius),P(a,.62f,WheelRadius),.12f,g);}}
  rim.PropPipe(new V(-.9f,0,0),new V(.9f,0,0),.74f,.74f,g,32);wheelRotor=rim.Finish("Spoked steel wheel",root,parkMetal);wheelRotor.localPosition=V.up*WheelAxle;lights.Finish("Wheel lights",wheelRotor,lamps);
  wheelCabins=new Transform[16];
  for(int i=0;i<16;i++){var cab=new Form();Color paint=i%4==0?Hex(0xb5474c):i%4==1?Hex(0x317e90):i%4==2?Hex(0xc58c50):Hex(0x418c78);
   cab.RoundProp(new V(0,-1.58f,0),new V(.97f,.30f,.92f),paint,24);cab.RoundProp(new V(0,-.02f,0),new V(1.06f,.20f,1.02f),paint,24);
   cab.PropPipe(new V(-.88f,.11f,0),new V(.88f,.11f,0),.12f,.12f,g,14);
   foreach(float x in new[]{-.73f,.73f})foreach(float z in new[]{-.66f,.66f})cab.PropPipe(new V(x,-1.47f,z),new V(x,-.14f,z),.045f,.045f,white,12);
   foreach(float x in new[]{-.73f,.73f}){cab.Beam(new V(x,-.58f,-.66f),new V(x,-.58f,.66f),.04f,g);cab.Block(new V(x,-1.28f,0),new V(.055f,.55f,1.33f),paint);}
   foreach(float z in new[]{-.66f,.66f}){cab.Beam(new V(-.73f,-.58f,z),new V(.73f,-.58f,z),.045f,g);cab.Block(new V(0,-1.28f,z),new V(1.45f,.55f,.055f),paint);}
   cab.Block(new V(0,-1.14f,-.30f),new V(1.4f,.15f,.48f),Hex(0x335e72));cab.Block(new V(0,-.84f,-.55f),new V(1.4f,.70f,.12f),Hex(0x335e72));cab.PropPipe(new V(-.6f,-.67f,.43f),new V(.6f,-.67f,.43f),.035f,.035f,g,12);
   wheelCabins[i]=cab.Finish("Sea-view cabin "+(i+1),root,parkPaint);}
  PositionWheel(0);
 }
 void PositionWheel(float t){
  wheelRotor.localRotation=Quaternion.Euler(t*360,0,0);
  for(int i=0;i<wheelCabins.Length;i++){float a=(t+i/16f)*2*PI;wheelCabins[i].localPosition=new V(0,WheelAxle-WheelRadius*Cos(a),-WheelRadius*Sin(a));wheelCabins[i].localRotation=Quaternion.Euler(0,24,0);}
 }
}
