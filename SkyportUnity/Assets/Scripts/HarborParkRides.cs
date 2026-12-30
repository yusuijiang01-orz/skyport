using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Carousel craftsmanship: continuous indexed forms, distinct enamel, timber and brass finishes.
 static V CarouselPolar(float a,float radius,float y)=>new V(Sin(a)*radius,y,Cos(a)*radius);
 static void CarProfile(Form f,int sides,System.Func<int,float,V> position,int rings,System.Func<int,float,Color> color){
  int start=f.pts.Count;
  for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){
   float a=2*PI*i/sides;f.Add(position(j,a),color(j,a),i/(float)sides,j/(float)(rings-1));
   if(j>0){int u=start+j*sides+i,v=start+j*sides+(i+1)%sides;f.Join(u-sides,v-sides,v,u);}
  }
 }
 static void CarLathe(Form f,Color c,int sides,params (float y,float r)[] profile){
  CarProfile(f,sides,(j,a)=>CarouselPolar(a,profile[j].r,profile[j].y),profile.Length,(j,a)=>c);
 }
 static void CarEll(Form f,V center,V size,Color c,int n=24,Quaternion q=default){
  if(q==default)q=Quaternion.identity;
  float extent=Max(size.x,Max(size.y,size.z));n=Min(n,extent>.5f?28:extent>.24f?24:extent>.12f?18:12);int rings=n/2+1;
  CarProfile(f,n,(j,a)=>{
   float v=Lerp(-PI*.5f+.008f,PI*.5f-.008f,j/(float)(rings-1));
   return center+q*new V(size.x*Cos(v)*Sin(a),size.y*Sin(v),size.z*Cos(v)*Cos(a));
  },rings,(j,a)=>c);
 }
 static void CarTube(Form f,System.Func<float,V> curve,float radius,Color color,int segments=20,int sides=8,float endRadius=-1){
  int first=f.pts.Count;V oldU=V.zero;
  for(int j=0;j<=segments;j++){
   float t=j/(float)segments;V p=curve(t),dir=(curve(Min(1,t+.001f))-curve(Max(0,t-.001f))).normalized;
   V u=j==0?V.Cross(dir,Abs(dir.y)>.92f?V.forward:V.up).normalized:(oldU-dir*V.Dot(oldU,dir)).normalized;
   if(u.sqrMagnitude<.01f)u=V.Cross(dir,V.right).normalized;oldU=u;V v=V.Cross(dir,u);
   float r=endRadius<0?radius:Lerp(radius,endRadius,t);
   for(int i=0;i<sides;i++){float a=i*2*PI/sides;f.Add(p+r*(u*Cos(a)+v*Sin(a)),color,t,i/(float)sides);}
   if(j>0)for(int i=0;i<sides;i++){int k=first+j*sides+i,l=first+j*sides+(i+1)%sides;f.Join(k-sides,l-sides,l,k);}
  }
 }
 static V CarBezier(V a,V b,V c,V d,float t){float u=1-t;return a*u*u*u+b*3*u*u*t+c*3*u*t*t+d*t*t*t;}
 void SeatShell(Form f,Form trim,Color body,Color cushion,Color gold){
  // A deep, double-walled cast-enamel chariot with an open foot well, not a solid ball.
  float[] rs={.01f,.40f,.57f,.72f,.76f,.75f,.69f,.59f,.48f,.01f};
  float[] ys={.20f,.20f,.27f,.43f,.70f,.78f,.76f,.57f,.38f,.38f};
  CarProfile(f,40,(j,a)=>{
   float rear=Max(0,-Cos(a)),front=Max(0,Cos(a));float lip=(j>=3&&j<=7)?(.13f*rear-.16f*front):0;
   return new V(Sin(a)*rs[j],ys[j]+lip,Cos(a)*rs[j]*1.06f);
  },rs.Length,(j,a)=>j>=7?Hex(0x63343b):body);
  CarEll(f,new V(0,.48f,-.12f),new V(.52f,.105f,.42f),cushion,28);
  CarEll(f,new V(0,.80f,-.48f),new V(.53f,.36f,.13f),cushion,28);
  // Upholstery welting and curved safety bar use actual contact geometry.
  CarTube(trim,t=>{float a=t*2*PI;return new V(Sin(a)*.755f,.78f+.13f*Max(0,-Cos(a))-.16f*Max(0,Cos(a)),Cos(a)*.797f);},.032f,gold,48,8);
  foreach(float side in new[]{-1f,1f}){
   CarTube(trim,t=>CarBezier(new V(side*.48f,.75f,-.30f),new V(side*.55f,1.0f,-.05f),new V(side*.47f,1.02f,.43f),new V(side*.31f,1.03f,.43f),t),.034f,gold,14,10);
   CarEll(trim,new V(side*.55f,.49f,0),new V(.065f,.12f,.12f),gold,16);
   CarTube(trim,t=>{float a=t*PI*2;return new V(side*.543f,.49f+Sin(a)*.105f,Cos(a)*.11f);},.014f,gold,18,6);
  }
  CarTube(trim,t=>new V(Lerp(-.31f,.31f,t),1.03f,.43f),.035f,gold,4,12);
 }
 void CreateCarousel(){
  const int bays=16;
  float h=CapitalOrigin.y;var root=Node("Gilded storybook carousel",parkRoot,carouselCenter+V.up*h);
  Color red=Hex(0x832439),gold=Hex(0xba813c),paleGold=Hex(0xe4b768),ivory=Hex(0xe9d6b2),blue=Hex(0x205275),deepBlue=Hex(0x163a59),wood=Hex(0x805034),dark=Hex(0x4f2930);
  var enamelFinish=ParkFinish(.08f,.48f,.018f,.19f);var brassFinish=ParkFinish(.48f,.56f,.016f,.20f);var timberFinish=ParkFinish(.012f,.25f,.032f,.14f);
  var baseArt=new Form();var baseGold=new Form();
  CarLathe(baseArt,ivory,96,(0,4.79f),(.04f,4.9f),(.14f,4.90f),(.18f,4.83f),(.21f,4.78f),(.22f,.01f));
  CarLathe(baseGold,gold,96,(.045f,4.905f),(.075f,4.92f),(.105f,4.905f));
  CarLathe(baseGold,gold,96,(.173f,4.835f),(.195f,4.85f),(.212f,4.79f));
  baseArt.Finish("Ivory plinth",root,enamelFinish);baseGold.Finish("Bronze foundation mouldings",root,brassFinish);
  var plat=new Form();var edge=new Form();var floor=new Form();
  CarLathe(plat,red,96,(.22f,4.76f),(.26f,4.79f),(.41f,4.79f),(.46f,4.70f),(.47f,4.49f));
  CarLathe(edge,gold,96,(.245f,4.80f),(.272f,4.82f),(.30f,4.80f));
  CarLathe(edge,paleGold,96,(.414f,4.80f),(.443f,4.80f),(.466f,4.72f));
  // Radial parquet with a narrow dark seam and alternating grain-toned boards.
  CarLathe(floor,Hex(0x563621),96,(.479f,4.69f),(.479f,.001f));
  for(int i=0;i<96;i++){float a=i*2*PI/96,b=(i+1)*2*PI/96;float rr=4.69f;
   Color c=Color.Lerp(wood,Hex(0xb98150),.19f+.16f*Sin(i*2.41f)+.09f*Cos(i*.81f));
   floor.Quad(CarouselPolar(a+.002f,.02f,.48f),CarouselPolar(a+.002f,rr,.48f),CarouselPolar(b-.002f,rr,.48f),CarouselPolar(b-.002f,.02f,.48f),c);
  }
  for(int k=0;k<32;k++){float a=(k+.5f)*2*PI/32;Quaternion q=Quaternion.Euler(0,a*Rad2Deg,0);
   V P(float x,float y,float z)=>q*new V(x,y,z);
   CarTube(edge,t=>P(Lerp(-.33f,.33f,t),.355f+.047f*Sin(t*2*PI),4.797f),.015f,paleGold,10,6);
   CarEll(edge,P(0,.355f,4.81f),new V(.034f,.046f,.025f),gold,12,q);
  }
  carouselDeck=plat.Finish("Rotating lacquer platform",root,enamelFinish);edge.Finish("Gilded rim inlays",carouselDeck,brassFinish);floor.Finish("Radial walnut parquet",carouselDeck,timberFinish);
  // Central drum, richly framed blue panels and molded pilasters.
  var drum=new Form();var drumGold=new Form();var pole=new Form();var lampsArt=new Form();
  CarLathe(drum,ivory,72,(.48f,.91f),(.56f,1.00f),(.64f,1.00f),(.73f,.84f),(.86f,.78f),(3.86f,.78f),(4.01f,.91f),(4.16f,1.04f),(4.33f,1.23f),(4.61f,1.23f));
  foreach(float y in new[]{.58f,.79f,3.84f,4.08f,4.33f})CarLathe(drumGold,gold,64,(y-.04f,y<1?.94f:1.02f),(y,y<1?.99f:1.08f),(y+.035f,y<1?.94f:1.02f));
  for(int k=0;k<8;k++){float a=k*PI/4;Quaternion q=Quaternion.Euler(0,a*Rad2Deg,0);V P(float x,float y,float z)=>q*new V(x,y,z);
   CarEll(drum,P(0,2.28f,.77f),new V(.26f,1.18f,.085f),deepBlue,24,q);
   CarTube(drumGold,t=>{float th=t*PI*2;return P(.29f*Sin(th),2.28f+1.20f*Cos(th),.855f);},.04f,gold,32,8);
   CarTube(drumGold,t=>P(.32f,.86f+2.96f*t,.65f),.052f,paleGold,8,10);
   CarTube(drumGold,t=>P(-.32f,.86f+2.96f*t,.65f),.052f,paleGold,8,10);
  }
  drum.Finish("Cream and sapphire center drum",carouselDeck,enamelFinish);drumGold.Finish("Carved center frames",carouselDeck,brassFinish);
  // Fixed-length brass drive poles on the rotating deck: seats slide independently.
  for(int i=0;i<8;i++){
   Quaternion q=Quaternion.Euler(0,i*45f,0);V center=q*V.forward*CarouselRadius+q*V.right*(-.64f);
   pole.PropPipe(center+V.up*.51f,center+V.up*4.48f,.066f,.066f,gold,18);
   for(int j=0;j<2;j++){float y=j==0?.58f:4.38f;CarEll(pole,center+V.up*y,new V(.13f,.125f,.13f),paleGold,16);}
   // Continuous helix, real brass fluting without disconnected rings.
   CarTube(pole,t=>center+new V(.07f*Sin(t*PI*42),.70f+t*3.52f,.07f*Cos(t*PI*42)),.011f,paleGold,168,6);
  }
  // Tie the posts into the overhead mechanism with solid structural connections.
  var beam=new Form();CarLathe(beam,dark,72,(4.435f,3.91f),(4.50f,3.91f),(4.50f,3.72f),(4.435f,3.72f),(4.435f,3.91f));
  for(int i=0;i<8;i++){Quaternion q=Quaternion.Euler(0,i*45f,0);V end=q*V.forward*CarouselRadius+q*V.right*(-.64f);beam.Beam(q*V.forward*.9f+V.up*4.47f,end+V.up*4.47f,.12f,dark,.18f);}
  beam.Finish("Canopy drive frame",carouselDeck,enamelFinish);
  pole.Finish("Spiral travelling brass poles",carouselDeck,brassFinish);
  // Curved sixteen-gore canopy: cream and burgundy enamel with shaped lower valance.
  var roof=new Form();var fascia=new Form();var roofGold=new Form();
  for(int k=0;k<bays;k++){
   float mid=(k+.5f)*2*PI/bays,half=PI/bays;
   V P(float u,float r,float y)=>CarouselPolar(mid+u*half,r,y);
   int st=roof.pts.Count;const int rows=13,cols=11;
   for(int r=0;r<rows;r++)for(int c=0;c<cols;c++){
    float t=r/(rows-1f),u=Lerp(-1,1,c/(cols-1f));
    float rad=Lerp(.285f,4.79f,t),y=4.86f+1.34f*Pow(1-t,.78f)-.115f*Sin(PI*t);
    y+=.11f*Cos(u*PI*.5f)*Sin(t*PI);
    roof.Add(P(u,rad,y),k%2==0?red:ivory);
    if(r>0&&c>0){int i=st+r*cols+c;roof.Join(i-cols-1,i-1,i,i-cols);}
   }
   CarTube(roofGold,t=>P(-1,Lerp(.285f,4.79f,t),4.875f+1.34f*Pow(1-t,.78f)-.115f*Sin(PI*t)),.031f,gold,22,8);
   int f0=fascia.pts.Count;
   for(int j=0;j<=16;j++){float u=Lerp(-1,1,j/16f),scallop=Cos(u*PI*.5f);
    Color c=ivory;fascia.Add(P(u,4.79f,4.87f),c);fascia.Add(P(u,4.83f,4.45f-.23f*scallop),c);
    if(j>0){int i=f0+j*2;fascia.Join(i-2,i-1,i+1,i);}
   }
   CarTube(roofGold,t=>{float u=Lerp(-1,1,t);return P(u,4.865f,4.45f-.23f*Cos(u*PI*.5f));},.045f,gold,20,9);
   CarTube(roofGold,t=>P(Lerp(-1,1,t),4.84f,4.85f),.037f,paleGold,12,8);
   Quaternion q=Quaternion.Euler(0,mid*Rad2Deg,0);V F(float x,float y,float z)=>q*new V(x,y,z);
   // Deep raised cartouche, polished blue/red enamel jewel and scrolling crest.
   Color enamel=k%2==0?blue:red;
   CarEll(fascia,F(0,4.83f,4.92f),new V(.49f,.41f,.078f),enamel,28,q);
   CarTube(roofGold,t=>{float a=t*2*PI;return F(.53f*Sin(a),4.83f+.45f*Cos(a),4.985f);},.052f,gold,36,8);
   CarTube(roofGold,t=>{float a=t*2*PI;return F(.43f*Sin(a),4.83f+.35f*Cos(a),5.024f);},.019f,paleGold,32,6);
   foreach(float s in new[]{-1f,1f}){
    CarTube(roofGold,t=>{float a=t*PI*1.85f;float r=Lerp(.17f,.025f,t);return F(s*(.55f+r*Cos(a)),5.03f+r*Sin(a),4.86f);},.024f,gold,20,7,.010f);
    CarTube(roofGold,t=>CarBezier(F(s*.30f,5.12f,4.91f),F(s*.31f,5.37f,4.90f),F(s*.19f,5.31f,4.84f),F(0,5.42f,4.83f),t),.034f,paleGold,18,8,.016f);
    CarEll(roofGold,F(s*.39f,4.55f,4.96f),new V(.055f,.105f,.035f),gold,16,q*Quaternion.Euler(0,0,s*35));
   }
   CarEll(roofGold,F(0,5.40f,4.83f),new V(.095f,.17f,.065f),gold,18,q);
   foreach(float side in new[]{-1f,1f}){
    CarTube(roofGold,t=>CarBezier(F(side*.53f,4.80f,4.803f),F(side*.63f,4.59f,4.81f),F(side*.83f,4.68f,4.79f),F(side*.80f,4.81f,4.79f),t),.020f,gold,14,6,.011f);
    CarEll(roofGold,F(side*.77f,4.78f,4.80f),new V(.052f,.078f,.024f),paleGold,12,q*Quaternion.Euler(0,0,side*42));
   }
   // Raised five-point heraldic stars, offset from the enamel rather than flat decals.
   int p0=roofGold.Add(F(0,4.83f,5.037f),paleGold);
   for(int i=0;i<10;i++){float a=i*PI/5;float r=i%2==0?.235f:.105f;roofGold.Add(F(r*Sin(a),4.83f+r*Cos(a),5.004f),paleGold);}
   for(int i=0;i<10;i++)roofGold.Tri(p0,p0+1+(i+1)%10,p0+1+i);
   for(int j=0;j<4;j++){float u=Lerp(-.79f,.79f,j/3f);CarEll(lampsArt,P(u,4.76f,4.37f-.16f*Cos(u*PI*.5f)),V.one*.043f,Hex(0xffcf80),12);}
  }
  CarLathe(roof,red,48,(6.17f,.31f),(6.24f,.24f),(6.35f,.20f));
  CarLathe(roofGold,gold,48,(6.28f,.23f),(6.35f,.28f),(6.42f,.29f),(6.50f,.23f),(6.57f,.20f),(6.65f,.28f),(6.76f,.32f),(6.91f,.24f),(7.06f,.04f),(7.35f,.006f));
  roof.Finish("Sculpted striped canopy",root,enamelFinish);fascia.Finish("Porcelain scallops and enamel medallions",root,enamelFinish);
  roofGold.Finish("Gilded baroque scrollwork",root,brassFinish);lampsArt.Finish("Warm marquee bulbs",root,lamps);
  carouselSeats=new Transform[8];
  Color[] color={Hex(0xfab535),Hex(0xf6e8e4),Hex(0xf6bd47),Hex(0xf7c454),Hex(0xe69a56),Hex(0x7bad62),Hex(0xf4ead8),Hex(0xb84946)};
  Color ink=Hex(0x38283a),pink=Hex(0xf1869c),sky=Hex(0x68b9d9),leather=Hex(0x7d3041);
  for(int i=0;i<8;i++){
   var f=new Form();var trim=new Form();SeatShell(f,trim,color[i],i==1?Hex(0x9d6487):leather,gold);
   if(i==1){
    // Unicorn has a continuous head/neck silhouette, sculpted mane and horn.
    CarEll(f,new V(0,.68f,.60f),new V(.32f,.45f,.29f),color[i],28,Quaternion.Euler(-19,0,0));
    CarEll(f,new V(0,.85f,.79f),new V(.32f,.30f,.40f),color[i],28,Quaternion.Euler(15,0,0));
    CarEll(f,new V(0,.72f,1.00f),new V(.27f,.15f,.20f),Hex(0xf1a7b8),24);
    f.PropPipe(new V(0,1.09f,.91f),new V(0,1.49f,1.03f),.094f,.012f,gold,24);
    CarTube(trim,t=>new V(.09f*(1-t)*Sin(8*PI*t),1.10f+.38f*t,.91f+.12f*t+.09f*(1-t)*Cos(8*PI*t)),.014f,paleGold,36,7,.007f);
    foreach(float side in new[]{-1f,1f}){
     CarEll(f,new V(side*.22f,1.11f,.62f),new V(.105f,.22f,.09f),color[i],22,Quaternion.Euler(0,0,-side*23));
     CarEll(f,new V(side*.26f,1.14f,.65f),new V(.064f,.14f,.045f),pink,18);
     CarEll(f,new V(side*.26f,.94f,.89f),new V(.062f,.082f,.061f),ink,20);
     CarEll(f,new V(side*.28f,.96f,.935f),V.one*.021f,Color.white,12);
    }
    for(int j=0;j<8;j++){float t=j/7f;CarEll(f,new V(-.24f-.07f*Sin(t*PI),1.12f-.61f*t,.54f-.04f*t),new V(.14f,.17f,.17f),Color.Lerp(pink,sky,t),20,Quaternion.Euler(0,0,-25));}
   }else{
    // A sculpted emoji medallion, with 3-D relief features on a smooth glazed front.
    CarEll(f,new V(0,.59f,.60f),new V(.59f,.50f,.28f),color[i],36);
    if(i==4||i==6)foreach(float side in new[]{-1f,1f}){
     if(i==4){CarEll(f,new V(side*.43f,.98f,.62f),new V(.15f,.22f,.13f),color[i],24,Quaternion.Euler(0,0,-side*25));CarEll(f,new V(side*.44f,1.01f,.69f),new V(.085f,.13f,.055f),pink,18);}
     else CarEll(f,new V(side*.44f,.98f,.56f),new V(.18f,.18f,.14f),ink,24);
    }
    foreach(float side in new[]{-1f,1f}){
     if(i==0){CarTube(f,t=>new V(side*(.13f+.28f*t),.77f+.10f*Sin(PI*t),.84f-.045f*t),.035f,ink,16,8,.032f);
      CarEll(f,new V(side*.51f,.56f,.75f),new V(.095f,.19f,.065f),sky,24,Quaternion.Euler(0,0,-side*28));}
     else if(i==2){CarEll(f,new V(side*.23f,.80f,.85f),new V(.12f,.10f,.048f),pink,20);CarEll(f,new V(side*.36f,.80f,.81f),new V(.12f,.10f,.048f),pink,20);CarEll(f,new V(side*.295f,.72f,.841f),new V(.096f,.15f,.047f),pink,20,Quaternion.Euler(0,0,45));}
     else if(i==3){CarEll(f,new V(side*.265f,.79f,.84f),new V(.205f,.125f,.065f),ink,24);CarTube(f,t=>new V(side*(.16f+.14f*t),.83f+.04f*t,.901f-.02f*t),.016f,sky,10,8);}
     else if(i==5){CarEll(f,new V(side*.39f,.94f,.65f),new V(.22f,.22f,.18f),color[i],24);CarEll(f,new V(side*.39f,.97f,.77f),new V(.14f,.145f,.08f),ivory,24);CarEll(f,new V(side*.39f,.98f,.844f),new V(.055f,.077f,.027f),ink,18);}
     else if(i==6){CarEll(f,new V(side*.245f,.78f,.84f),new V(.15f,.15f,.07f),ink,24);CarEll(f,new V(side*.26f,.81f,.905f),.032f*V.one,ivory,14);}
     else {CarEll(f,new V(side*.247f,.79f,.845f),new V(.064f,.087f,.037f),ink,22);CarEll(f,new V(side*.23f,.82f,.88f),V.one*.024f,ivory,14);}
    }
    if(i==0){CarEll(f,new V(0,.48f,.866f),new V(.32f,.20f,.046f),ink,32);CarEll(f,new V(0,.54f,.907f),new V(.249f,.047f,.017f),ivory,24);CarEll(f,new V(0,.40f,.901f),new V(.128f,.047f,.015f),pink,20);}
    else if(i==7){CarEll(f,new V(0,.61f,.91f),new V(.22f,.22f,.055f),deepBlue,24);CarTube(trim,t=>{float a=t*2*PI;return new V(.235f*Sin(a),.61f+.235f*Cos(a),.956f);},.032f,gold,28,8);
     foreach(float side in new[]{-1f,1f})CarEll(f,new V(side*.67f,.39f,.22f),new V(.14f,.31f,.22f),red,22,Quaternion.Euler(0,0,side*12));}
    else CarTube(f,t=>new V(Lerp(-.235f,.235f,t),.52f-.09f*Sin(PI*t),.888f-.036f*Abs(2*t-1)),.027f,ink,20,8);
   }
   carouselSeats[i]=f.Finish("Glazed chariot "+carouselNames[i],root,enamelFinish);trim.Finish("Chariot brass restraints and piping",carouselSeats[i],brassFinish);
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
