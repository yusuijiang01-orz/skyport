using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using System.Collections.Generic;
public partial class Pass {
 const float quay=3.64f;
 readonly List<Renderer> blocks=new();
 readonly List<Vector4> screens=new();
 readonly Dictionary<int,(Renderer house,Renderer windows)> shopScreens=new();
 readonly Color limestone=Hex(0xffe3bc), blueRoof=Hex(0x305672), redRoof=Hex(0xb74632), pine=Hex(0x187e78);
 Form town=new(), glow=new();
 Material lamps;
 Transform roomRoof; Renderer legacyResidence; int legacyHomeWallStart,legacyHomeWallCount,legacyHomeScreenStart,legacyHomeScreenCount; Material clearWater,sprayWater;
 static V Pier(float x,float z)=>new V(x,quay,z);
 void FenceBox(float x,float z,float a,float b,bool high=false){
  var r=new Vector4(x,z,a,b);walls.Add(r);if(high)screens.Add(r);
 }
 void Section(string name,V origin,float yaw=0){
  var t=town.Finish(name,transform,earth);t.SetPositionAndRotation(origin,Quaternion.Euler(0,yaw,0));
  blocks.Add(t.GetComponent<Renderer>());TryApplyVillageSurface(t,name);town=new();
 }
 void B(float x,float y,float z,float w,float h,float d,Color c)=>town.Block(new V(x,y,z),new V(w,h,d),c);
 void Cottage(float x,float z,float yaw,int style,bool tall=true){
  // Replace only the guild cottage. Keep its footprint, shadow renderer,
  // camera-cutaway behavior and authored interaction point unchanged.
  if(style==4&&!tall&&Abs(x+8)<.01f&&Abs(z+21)<.01f&&TryBuildGuildHall(Pier(x,z),yaw)){
   var house=blocks[blocks.Count-1];
   var lit=new Form();var rotation=Quaternion.Euler(0,yaw,0);
   for(int side=-1;side<=1;side+=2){
    V o=Pier(x,z)+rotation*new V(side*1.99f,1.83f,-2.61f);
    lit.Block(o,new V(.81f,1.04f,.016f),Hex(0xffcd82),rotation);
   }
   shopScreens.Add(screens.Count,(house,lit.Finish("Guild lit panes",transform,lamps).GetComponent<Renderer>()));
   FenceBox(x,z,3.74f,3.36f,true);
   // Keep the original seeded world draw sequence for later buildings.
   for(int i=0;i<24;i++)F(.87f,1.13f);
   return;
  }
  Color roof=style%2==0?redRoof:blueRoof,accent=style%3==0?pine:style%3==1?Hex(0xd34d38):Hex(0xe99929);
  float h=tall?5.25f:3.25f;
  B(0,h/2,0,6,h,4.8f,style%2==0?limestone:Hex(0xfff3de));
  B(0,.25f,0,6.2f,.5f,4.95f,Hex(0x858391));
  foreach(float y in new[]{.55f,2.86f,h-.06f})B(0,y,0,6.21f,.16f,5,brown);
  for(int s=-1;s<=1;s+=2){
   for(int j=-1;j<=1;j++){
    B(s*3, h/2,j*2.4f,.18f,h,.21f,beam);
    B(j*.97f,h/2,s*2.43f,.12f,h,.1f,brown);
   }
   if(s<0){
    Fit(town,"Market",V.up*h,1,style%2==0?0xb64132:0x345780);
    for(int i=0;i<13;i++)B(0,h+i*.15f,0,6,.16f,4.82f-i*.37f,limestone);
   }
   for(int j=0;j<12;j++)F(.87f,1.13f);
   town.Beam(new V(s*3.4f,h+2.1f,0),new V(s*3.4f,h-.19f,3.06f),.17f,beam);
   town.Beam(new V(s*3.4f,h+2.1f,0),new V(s*3.4f,h-.19f,-3.06f),.17f,beam);
   B(0,h-.22f,s*3,6.85f,.18f,.16f,beam);
   for(int k=0;k<(tall?2:1);k++){
    float y=k==0?1.66f:4.02f;
    for(int j=-1;j<=1;j++){
     float u=j*1.91f;
     if(j==0&&k==0){
      B(u,1.22f,s*2.51f,1.42f,2.47f,.15f,beam);
      B(u,1.18f,s*2.6f,1.21f,2.36f,.08f,accent);
      B(u,1.77f,s*2.66f,.78f,.82f,.05f,Hex(0x364960));
      town.RoundProp(new V(.44f,1,s*2.71f),V.one*.064f,gold,6);
      continue;
     }
     B(u,y,s*2.49f,1.3f,1.53f,.12f,brown);
     B(u,y,s*2.57f,1.13f,1.34f,.07f,Hex(0x52839a));
     B(u,y,s*2.62f,.066f,1.39f,.06f,limestone);
     B(u,y+.2f,s*2.62f,1.15f,.066f,.06f,limestone);
     B(u,y-.73f,s*2.68f,1.46f,.15f,.38f,beam);
     for(int a=-1;a<=1;a+=2)B(u+a*.78f,y,s*2.51f,.27f,1.31f,.12f,accent);
     if(k==1&&s<0)Flowers(new V(u,y-.63f,-2.81f),1.32f);
    }
   }
  }
  B(1.95f,h+1.6f,.65f,.63f,2.7f,.72f,Hex(0xbd7460));B(1.95f,h+2.91f,.65f,.8f,.19f,.86f,limestone);
  for(int i=-6;i<=6;i++){
   Color c=i%2==0?accent:ivory;
   town.Beam(new V(i*.41f,2.92f,-2.54f),new V(i*.41f,2.46f,-3.83f),.42f,c,.07f);
   B(i*.41f,2.37f,-3.82f,.42f,.23f,.08f,c);
   town.RoundProp(new V(i*.41f,2.26f,-3.82f),new V(.204f,.115f,.05f),c,8);
  }
  for(int s=-1;s<=1;s+=2){
   B(s*2.56f,1.25f,-3.75f,.085f,2.5f,.085f,brown);
   B(s*1.87f,.44f,-3.05f,1.38f,.85f,.72f,brown);
   B(s*1.87f,.86f,-3.05f,1.53f,.086f,.81f,limestone);
   for(int i=0;i<15;i++)town.RoundProp(new V(s*1.87f+(i%5-2)*.24f,.99f,-3.05f+(i/5-1)*.22f),V.one*.129f,s<0?Hex(0xff9133):Hex(0xdb3f32),6);
  }
  var glass=new Form();
  for(int j=-1;j<=1;j++){
   if(!tall&&j==0)continue;
   V o=Pier(x,z)+Quaternion.Euler(0,yaw,0)*new V(j*1.91f,tall?4.02f:1.66f,-2.61f);
   glass.Block(o,new V(1.1f,1.32f,.018f),Hex(0xffcd82),Quaternion.Euler(0,yaw,0));
  }
  Section("Gabled shop "+style,Pier(x,z),yaw);
  if(TryReplaceStreetHouse(style,blocks[blocks.Count-1])){var render=blocks[blocks.Count-1];shopScreens.Add(screens.Count,(render,render));FenceBox(x,z,3.74f,3.36f,true);return;}
  shopScreens.Add(screens.Count,(blocks[blocks.Count-1],glass.Finish("Lit panes",transform,lamps).GetComponent<Renderer>()));
  FenceBox(x,z,3.74f,3.36f,true);
 }
 void Flowers(V p,float w){
  Fit(town,"Planter",p,w);
  for(int j=0;j<10;j++){F(-.43f,.43f);F(.16f,.3f);F(-.15f,.15f);F(.067f,.11f);}
 }
 void Home(){
  legacyHomeWallStart=walls.Count;legacyHomeScreenStart=screens.Count;
  for(int i=0;i<24;i++)B(0,.003f,-3.8f+i*.327f,8,.045f,.324f,Hex(0xcb8650)*F(.83f,1.18f));
  B(0,.042f,-.3f,3.99f,.025f,4.7f,Hex(0xb44838));B(0,.06f,-.3f,3.72f,.015f,4.4f,gold);
  B(0,.071f,-.3f,3.6f,.013f,4.28f,pine);
  for(int s=-1;s<=1;s+=2){
   B(3.99f*s,1.9f,0,.16f,3.8f,8,limestone);
   B(2.83f*s,1.9f,3.9f,2.35f,3.8f,.17f,limestone);
   B(2.84f*s,1.81f,3.79f,1.68f,1.72f,.08f,Hex(0x97d6e5));
   for(int k=-1;k<=1;k++){
    B(2.84f*s+k*.84f,1.81f,3.72f,.096f,1.88f,.1f,brown);
    B(2.84f*s,1.81f+k*.86f,3.72f,1.8f,.095f,.09f,brown);
   }
   B(1.64f*s,1.84f,3.9f,.24f,3.72f,.33f,beam);
   for(int i=-4;i<=4;i+=2)B(3.85f*s,1.9f,i,.19f,3.8f,.19f,brown);
   B(3.81f*s,.45f,0,.13f,.91f,8,brown);
   Flowers(new V(2.82f*s,.86f,3.56f),1.65f);
   FenceBox(s*4,-53,.34f,4.23f,true);FenceBox(s*2.83f,-49.1f,1.43f,.39f,true);
  }
  for(int s=-1;s<=1;s+=2){
   for(int j=0;j<5;j++){
    B(s*(1.84f+j*.07f),1.87f,3.57f,.089f,2.39f,.13f,j%2==0?pine:Hex(0x359496));
   }
   B(s*2.84f,2.99f,3.6f,2.25f,.081f,.11f,beam);
   for(int j=0;j<12;j++)town.Block(new V(1.67f*s,.079f,-2.15f+.337f*j),new V(.13f,.009f,.13f),gold,Quaternion.Euler(0,45,0));
  }
  B(0,3.51f,3.9f,8,.62f,.35f,brown);
  B(0,1.9f,-4,8.1f,3.8f,.18f,limestone);
  B(0,.45f,-3.884f,8,.91f,.064f,brown);
  B(0,.92f,-3.845f,8,.082f,.09f,beam);
  B(0,3.54f,-3.87f,8,.23f,.18f,brown);
  foreach(int s in new[]{-1,1}) {
   B(s*2.25f,1.92f,-3.86f,.16f,3.84f,.12f,brown);
   B(s*1.53f,2.1f,-3.84f,.62f,1.66f,.048f,pine);
   town.Block(new V(s*1.53f,2.1f,-3.8f),new V(.32f,.32f,.04f),gold,Quaternion.Euler(0,0,45));
  }
  V dial=new V(0,2.45f,-3.86f);
  town.PropPipe(dial,dial+V.forward*.085f,.49f,.49f,beam,20);
  dial+=V.forward*.089f;
  town.PropPipe(dial,dial+V.forward*.012f,.426f,.426f,gold,20);
  dial+=V.forward*.02f;
  town.PropPipe(dial,dial+V.forward*.012f,.39f,.39f,ivory,20);
  dial+=V.forward*.02f;
  for(int j=0;j<12;j++)town.RoundProp(dial+Quaternion.Euler(0,0,j*30)*V.up*.33f,V.one*.022f,brown,6);
  town.Beam(dial,dial+new V(.19f,.12f,0),.044f,beam);
  town.Beam(dial,dial+new V(-.24f,.15f,0),.029f,beam);
  FenceBox(0,-57,4,.37f,true);
  B(-2.74f,.31f,.06f,1.99f,.56f,3.42f,beam);B(-2.74f,.68f,0,1.93f,.32f,3.34f,ivory);
  B(-2.74f,.83f,-.47f,1.99f,.23f,2.52f,Hex(0x3c89a4));
  town.RoundProp(new V(-2.74f,.94f,1.18f),new V(.78f,.18f,.4f),ivory);
  B(-2.74f,.74f,1.78f,2.07f,1.4f,.12f,brown);
  FenceBox(-2.74f,-53,1.26f,2.1f);
  Fit(town,"Desk",new V(3,0,.6f));
  for(int j=0;j<5;j++)B(3,1.1f+j*.092f,1.5f,.71f,.086f,.5f,j%2==0?redRoof:pine);
  B(2.85f,1.066f,.5f,.72f,.022f,.84f,ivory);
  town.PropPipe(new V(3.1f,1,-.36f),new V(3.1f,1.55f,-.36f),.065f,.046f,gold);
  town.PropPipe(new V(3.1f,1.45f,-.36f),new V(3.1f,1.86f,-.36f),.37f,.22f,gold,16);
  FenceBox(3,-52.4f,1.08f,1.82f);
  Section("Tide loft • room",Pier(0,-53));
  legacyResidence=blocks[blocks.Count-1];legacyHomeWallCount=walls.Count-legacyHomeWallStart;legacyHomeScreenCount=screens.Count-legacyHomeScreenStart;
  Fit(town,"RoofLoft",V.zero);
  Section("Tide loft • roof",Pier(0,-53));roomRoof=blocks[blocks.Count-1].transform;
 }

 Transform sail,spout;
 Transform vistaRoot;
 void BuildVista(HarborVista vista){
  vista.BuildNetwork();
  BuildSpur(vista);
  teaJunk=vista.Junk(false);windJunk=vista.Junk(true);BuildFerry();
  HarborTraffic();
  vista.Complete();
  // Continue the original bay out to the mountain foothills. Keep its mesh
  // boundaries exactly aligned with the original water at x=109 and z=-112.
  var horizon=new Form();
  void Basin(float x,float z,float dx,float dz,int nx,int nz){
   for(int i=0;i<=nx;i++)for(int j=0;j<=nz;j++){
    int k=horizon.Add(new V(x+i*dx,2.67f,z+j*dz),Hex(0x176aa5));
    if(i*j>0)horizon.Join(k-nz-2,k-nz-1,k,k-1);
   }
  }
  Basin(109,-112,6,5,19,24);
  Basin(109,8,6,69,19,1);
  Basin(13,-211,4,9,24,11);
  Basin(109,-211,6,9,19,11);
  Basin(-107,-211,6,9,20,11);
  Basin(-107,-112,6,5,20,10);
  // Close the view from above the mast. Extend on every exposed edge with a
  // denser near border, then a coarse skirt beyond the mountain foothills.
  Basin(-107,-427,6,18,55,12);
  Basin(-419,-427,12,18,26,28);
  Basin(223,-427,12,18,26,28);
  Basin(-107,-62,6,139f/14,10,14);
  Basin(-47,-62,6,48f/6,10,6);
  Basin(-419,77,18,18,53,22);
  var openSea=new Material(clearWater);openSea.SetFloat("_Offshore",1);
  horizon.Finish("Southern sound",vistaRoot,openSea);
 }
 void Coast(HarborVista vista){
  var sea=new Form();
  for(int i=0;i<=24;i++){
   float x=13+i*4;
   for(int j=0;j<=24;j++){
    float z=-112+j*5;
    int k=sea.Add(new V(x,2.67f,z),Color.Lerp(Hex(0x49e1d2),Hex(0x0955a5),Clamp01(i*.12f+F(-.08f,.09f))));
    if(i*j>0)sea.Join(k-26,k-25,k,k-1);
   }
  }
  sea.Finish("Turquoise bay",transform,clearWater);
  for(int i=0;i<=16;i++){
   float x=13+5*i;
   for(int j=0;j<=23;j++){
    int k=town.Add(new V(x,1.53f-Min(6,i*.86f)+F(-.18f,.18f),-110+5*j),Color.Lerp(Hex(0xb7dbba),Hex(0x105086),Clamp01(i*.25f)));
    if(i*j>0)town.Join(k-25,k-24,k,k-1);
   }
  }
  for(int i=0;i<90;i++){
   V p=new V(F(13.5f,24),F(1.37f,1.91f),F(-48,-20));
   town.RoundProp(p,new V(.61f,.47f,.54f),Hex(0x538587)*F(.8f,1.4f),6,.2f);
  }
  Section("Shallows",V.zero);
  B(-3,-.791f,0,32,1.58f,58,Hex(0xc1aa8c));
  for(int i=0;i<28;i++)for(int j=0;j<15;j++){
   float x=-16+j*2,z=-27+i*2;
   if(Abs(x)>3&&Abs(z)>4&&Abs(z+16)>1&&x<10)continue;
   for(int k=0;k<4;k++){
    V p=new V(x+k%2,.017f,z+k/2),a=V.right*.492f,b=V.forward*.492f;
    var tint=Hex(0xffe5bf)*F(.79f,1.04f);if(!StreetPatchTile(p.x,p.z))town.Quad(p-a-b,p-a+b,p+a+b,p+a-b,tint);
   }
  }
  for(int i=-28;i<=28;i++){
   B(12.8f,.06f,i,.51f,.23f,.975f,limestone);
   if(Abs(i)>2&&i%3==0){
    B(12.78f,.57f,i,.19f,1.07f,.19f,beam);
    B(12.78f,1.13f,i,.23f,.1f,.23f,gold);
    if(i<27&&i!=-3)B(12.78f,.9f,i+1.5f,.095f,.085f,3,brown);
   }
  }
  for(int j=0;j<39;j++)B(13+j*.31f,.02f,0,.302f,.13f,4.28f,brown*F(1.2f,2));
  for(int s=-1;s<=1;s+=2)for(int j=0;j<5;j++){
   V q=new V(13.4f+j*2.74f,0,s*2.12f);
   town.PropPipe(q-V.up*1.4f,q+V.up*.69f,.16f,.15f,brown);
   town.PropPipe(q+V.up*.46f,q+V.up*.59f,.17f,.17f,limestone);
  }
  Section("Promenade",Pier(0,-31));
  BuildCauseway(vista);
  for(int i=0;i<6;i++){
   float r=i==0?1.47f:1;
   Fit(town,"Lateen",V.zero,tint:i%2==0?0xb64132:0x49724c);
   sail=town.Finish("Lateen",transform,earth);town=new();
   sail.position=new V(new float[]{21,17,26,38,54,32}[i],2.54f,new float[]{-50,-24,-18,-40,-52,-11}[i]);
   sail.localScale=V.one*r;sail.Rotate(0,12+i*13,0);
  }
  Fit(town,"Beacon",new V(17,2.5f,-12));
  for(int i=0;i<16;i++){
   float z=F(-86,1),x=F(54,74),r=F(3,8);if(z+r>ParkSouth-1&&x+r>ParkWest&&x-r<ParkEast)z-=84;
   town.RoundProp(new V(x,1,z),new V(r,r*.59f,r),Hex(0x637e8a),10,.37f);
   for(int j=-2;j<=2;j++){
    float top=1+r*(.49f-.072f*Abs(j));
    town.RoundProp(new V(x+j*r*.28f,top,z),new V(r*.41f,r*.19f,r*.67f),Hex(0x458c65)*F(.81f,1.17f),8,.2f);
    for(int a=0;a<4;a++){
     V root=new V(x+j*r*.28f,top+r*.1f,z+r*F(-.58f,.58f));
     float h=F(.64f,1.8f);
     town.RoundProp(root,new V(1.32f,h,1.13f),Hex(0x384d39)*F(.82f,1.3f),6,.32f);
     // The existing rock mass supports a broken tree line seen from the jetty.
     // Crown placement must not advance the town simulation's random stream.
     var sequence=UnityEngine.Random.state;
     Crown(root+V.up*h*.78f,1.55f+h*.63f,Hex(0x6f9673));
     if(a%2==0)Crown(root+V.up*(h+1.28f),1.04f+h*.7f,Hex(0x8ba37a));
     UnityEngine.Random.state=sequence;
    }
   }
  }
  glow.PropPipe(new V(17,9.5f,-12),new V(17,10.64f,-12),.845f,.845f,gold,16);
  Section("Beacon",V.zero);
 }
 void Plaza(){
  V o=Pier(0,-31);
  for(int j=0;j<36;j++){
   float a=j*PI/18;
   town.Block(new V(3.54f*Sin(a),.027f,3.54f*Cos(a)),new V(.6f,.034f,.22f),pine,Quaternion.Euler(0,j*10,0));
  }
  compassLandmark=TryBuildCompassFountain(o);
  void Bowl(float y,float r){
   if(!compassLandmark)Fit(town,"Basin",V.up*y,width:r,depth:r);
   float radius=compassLandmark?(y<1?1.70f:.83f):r*.99f;
   var pool=new Form();
   for(int j=0;j<36;j++){
    V Edge(int n)=>Quaternion.Euler(0,n*10,0)*V.forward*radius;
    if(j%2==0)pool.Quad(V.zero,Edge(j),Edge(j+1),Edge(j+2),Hex(0x76efff));
   }
   pool.Finish("Basin",transform,clearWater).position=o+V.up*(y+.487f);
  }
  Bowl(.04f,1.86f);Bowl(1.28f,.96f);
  if(!compassLandmark){
   town.PropPipe(V.up*.4f,V.up*2.09f,.41f,.16f,limestone,18);
   town.Block(V.up*2.42f,new V(.49f,.49f,.49f),gold,Quaternion.Euler(45,0,45));
  }
  Section("Compass fountain",o);FenceBox(0,-31,1.99f,1.99f,true);
  // Each jet is one continuous tube. Only the small splashes at its foot recycle.
  const int segments=16,sides=6;
  for(int i=0;i<8;i++){
   V d=Quaternion.Euler(0,i*45,0)*V.forward;
   V tangent=V.Cross(V.up,d);
   int start=town.pts.Count;
   for(int j=0;j<=segments;j++){
    float u=j/(float)segments;
    V center=d*(.77f+u*.82f)+V.up*(1.744f+u*1.64f-2.93f*u*u);
    V axis=d*.82f+V.up*(1.64f-5.86f*u);
    V normal=V.Cross(axis,tangent).normalized;
    float radius=.048f*Sqrt(1.7f/Max(1,axis.magnitude));
    for(int k=0;k<sides;k++){
     float a=k*2*PI/sides;
     V point=center+radius*(Cos(a)*normal+Sin(a)*tangent);
     town.Add(point,ivory,u,i);
    }
    if(j==0)continue;
    for(int k=0;k<sides;k++){
     int m=start+j*sides+k,n=start+j*sides+(k+1)%sides;
     town.Join(m-sides,n-sides,n,m);
    }
   }
   for(int j=0;j<9;j++){
    int first=town.pts.Count;
    town.RoundProp(d*1.59f+V.up*.524f,new V(.019f,.027f,.019f),ivory,4);
    for(int k=first;k<town.pts.Count;k++)town.uv[k]=new Vector2(2+j/9f,i*9+j);
   }
  }
  spout=town.Finish("Spray",transform,sprayWater);spout.position=o;town=new();
  for(int s=-1;s<=1;s+=2){
   foreach(float z in new[]{-46,-37,-25,-17,-10}){
    V p=new V(3.94f*s,0,z);
    Fit(town,"Lamp",p);
    glow.PropPipe(p+V.up*(quay+2.94f),p+V.up*(quay+3.49f),.273f,.358f,Hex(0xffdf89),8);
    Flowers(p+V.up*.18f,1.2f);
    FenceBox(p.x,z,.73f,.55f);
   }
   for(int j=0;j<4;j++){
    if(s>0&&(j==1||j==2))continue;
    float z=-34+j*2;
    Tree(s*5.86f,z,4.3f+Sin(j));
    Flowers(new V(s*5.9f,.19f,z),1.95f);
   }
   for(int j=0;j<2;j++){
    float z=-33+j*4;
    Fit(town,"Bench",new V(s*4.91f,0,z));
    FenceBox(s*4.91f,z,1.11f,.63f);
   }
   B(s*10,1.58f,-6,14,3.2f,.74f,Hex(0xa78972));B(s*10,3.25f,-6,14,.26f,.94f,blueRoof);

   FenceBox(s*10,-6,7.73f,.72f,true);
  }
  for(int s=-1;s<=1;s+=2){
   for(int i=0;i<6;i++){
    B(s*(3+i*1.9f),1.6f,-6.44f,.22f,3.2f,.23f,brown);
    Flowers(new V(s*(3.8f+i*1.9f),.22f,-6.87f),1.83f);
   }
   B(s*5,2.32f,-6.49f,.96f,1.56f,.05f,pine);
   town.Block(new V(s*5,2.38f,-6.53f),new V(.47f,.47f,.05f),gold,Quaternion.Euler(0,0,45));
   Tree(s*8,-7.1f,5.41f);
  }
  Fit(town,"Gate",new V(0,0,-6));
  // Keep the doorway-to-fountain camera corridor clear of hanging cloth.
  for(int i=1;i<3;i++){
   float z=-46+i*10;
   V Line(float t)=>new V(t*7.88f-3.94f,3.62f-.77f*Sin(PI*t),z);
   for(int j=0;j<20;j++){
    V p=Line(j*.05f),q=Line((j+1)*.05f);
    town.Beam(p,q,.023f,beam);
    town.Quad(p,q,V.Lerp(p,q,.54f)-V.up*.42f,V.Lerp(p,q,.46f)-V.up*.42f,j%3==0?redRoof:j%3==1?gold:pine);
   }
  }
  Section("North gate and alleys",V.zero+V.up*quay);
 }

 void Acres(){
  for(int k=0;k<2;k++){
   float x=k==0?-8:8;
   B(x,.04f,-11.95f,7.52f,.12f,6.86f,Hex(k==0?0xb49a73:0x81724b));
   if(k==1)for(int s=-1;s<=1;s+=2)for(int j=-3;j<=3;j++){
    if(!(k==0&&s<0&&Abs(j)<=1))B(x+j,.47f,-12+s*3,.105f,.94f,.105f,limestone);
    if(Abs(j)<3)B(x+3*s,.47f,-12+j,.105f,.94f,.105f,limestone);
    if(j==0)foreach(float y in new[]{.42f,.75f}){
     if(k==0&&s<0){
      B(x-2.04f,y,-12+s*3,2.12f,.085f,.09f,limestone);
      B(x+2.04f,y,-12+s*3,2.12f,.085f,.09f,limestone);
     }else B(x,y,-12+s*3,6.2f,.085f,.09f,limestone);
     B(x+s*3,y,-12,.09f,.085f,6.2f,limestone);
    }
   }
   if(k==0){
    // Keep the crop beds enclosed while leaving a clear 1.8 m walking gate.
    // The visual fence is now batched in FarmArt; these original blockers remain unchanged.
    walls.Add(new Vector4(x-3.33f,-12,.12f,3.34f));
    walls.Add(new Vector4(x+3.33f,-12,.12f,3.34f));
    walls.Add(new Vector4(x,-8.66f,3.33f,.12f));
    walls.Add(new Vector4(x-2.32f,-15.34f,1.01f,.12f));
    walls.Add(new Vector4(x+2.32f,-15.34f,1.01f,.12f));
   }else FenceBox(x,-12,3.33f,3.34f);
  }
  Section("Pumpkins and piglets",V.up*quay);
  BuildFarmArt();
 }
 void Harbour(){
  lamps=new Material(earth);lamps.SetFloat("_Mode",6);
  clearWater=new Material(Resources.Load<Shader>("Tide"));sprayWater=new Material(clearWater);sprayWater.SetFloat("_Spray",1);
  Shader.SetGlobalTexture("_QuayStone",Resources.Load<Texture2D>("stone_floor"));
  Shader.SetGlobalTexture("_QuayWood",Resources.Load<Texture2D>("wooden_planks"));
  vistaRoot=Node("Harbor skyline",transform,V.zero);
  var vista=new HarborVista(vistaRoot,earth);
  Coast(vista);Home();Plaza();Acres();
  Cottage(-8,-42,-90,0);Cottage(8,-42,90,1,false);
  Cottage(-10,-31,-90,3);Cottage(-8,-21,-90,4,false);Cottage(8,-21,90,5);
  Cottage(-10,-53,-90,2);Cottage(9.6f,-53,90,6);
  for(int j=0;j<6;j++)Cottage(-16,-53+j*8,-90,7+j,j%3!=0);
  for(int j=0;j<14;j++)Tree(-18,-56+j*3.65f,F(5,8));
  for(int j=0;j<5;j++)Tree(13.4f,-54+j*4.6f,F(4,6));

  glow.Finish("Lanterns",transform,lamps);
  flag.position=Pier(9.6f,-53)+V.up*7.6f;
  StreetDetails();BuildHarborStreetArt();Residents();BuildVista(vista);
 }
 class Local {public int place;public string line;public V home;public Transform body,left,right;public Renderer skin; public V from,to;public float phase;
  public CapitalImportedActor imported;
  public SkinnedMeshRenderer[] casters;
  public bool positioned;
  public float pause;
 }
 readonly List<Local> people=new();
 // Keep the original cat and its separate boots for all remaining residents and fallback.
 Local MakeHarborResident(int i,Transform parent){
  var f=new Form();Color fur=i%3==0?Hex(0xe58a41):i%3==1?ivory:Hex(0x897977);
   Color coat=i%3==0?pine:i%3==1?redRoof:blueRoof;
   f.Ball(V.up*.48f,new V(.31f,.42f,.27f),coat);
   f.Ball(V.up*.99f,new V(.39f,.356f,.341f),fur);
   for(int s=-1;s<=1;s+=2){
    f.Pipe(new V(s*.224f,1.16f,0),new V(s*.3f,1.52f,0),.171f,.013f,fur,6);
    f.Ball(new V(s*.135f,1,.309f),new V(.04f,.064f,.035f),slate,8);
    f.Ball(new V(s*.075f,.91f,.31f),new V(.096f,.068f,.055f),ivory,8);
    f.Ball(new V(s*.317f,.55f,0),new V(.091f,.19f,.12f),fur,8);
    
   }
   f.Ball(new V(0,.94f,.368f),V.one*.037f,brown,6);
   f.Ball(V.up*.721f,new V(.32f,.078f,.29f),gold);
   f.Block(new V(0,.49f,-.27f),new V(.41f,.43f,.21f),brown);
   f.Block(new V(0,.54f,-.392f),new V(.098f,.087f,.045f),gold);
   if(i%2==0)f.Pipe(V.up*1.28f,V.up*1.42f,.48f,.23f,coat,14);
   Transform t=f.Finish("Port courier",parent,toon);
  Transform Foot(float side){
    var boot=new Form();
    boot.Ball(new V(0,-.18f,.034f),new V(.115f,.14f,.17f),beam,8);
    boot.Pipe(V.zero,V.down*.19f,.079f,.09f,slate,6);
    var leg=boot.Finish("Boot",t,toon);
    leg.localPosition=new V(side*.14f,.31f,0);
    return leg;
   }
  return new Local{body=t,skin=t.GetComponent<Renderer>(),left=Foot(-1),right=Foot(1)};
 }
 Local grocerKeeper;
 Local MarketResident(int i,int post){
  bool grocer=i>=10&&data.venues[post].stall==2;
  bool artisan=i>=10&&(data.venues[post].stall==4||data.venues[post].stall==5);
  bool keeper=grocer||artisan;
  if(!keeper&&i!=1&&i!=3)return MakeHarborResident(i,transform);
  string role=grocer?"Harbor grocer":artisan?(data.venues[post].stall==4?"Harbor smith":"Harbor outfitter"):"Market courier "+i;
  var anchor=Node(role,transform,V.zero);
  int variant=grocer?0:artisan?(data.venues[post].stall==4?4:5):i==3?1:2;
  if(!CapitalImportedActor.TryCreate(anchor,variant,out var actor)){
   Destroy(anchor.gameObject);return MakeHarborResident(i,transform);
  }
  actor.UseHarborLighting(artisan);
  if(artisan)Debug.Log("HARBOR_ARTISAN_NATIVE "+role);
  HarborFootShade(actor.transform);
  // Keep the original interaction anchor. Only the visible keeper steps out
  // from the counter, leaving room for the delivery stop and hand gestures.
  if(keeper)actor.transform.localPosition=V.forward*(artisan?.78f:.69f);
  var parts=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
  var local=new Local{body=anchor,imported=actor,casters=Array.FindAll(parts,r=>
   r.sharedMesh!=null&&!r.name.StartsWith("Eye",StringComparison.OrdinalIgnoreCase))};
  if(grocer)grocerKeeper=local;
  return local;
 }
 void Residents(){
  int[] keepers=Array.FindAll(Array.ConvertAll(data.venues,v=>Array.IndexOf(data.venues,v)),n=>data.venues[n].stall!=0);
  string[] lines={"面包房在喷泉南边，我正要买早餐。","杂货店收南瓜，卖掉就能付房租。","我要去铁匠铺，三块矿石能换一件装备。","我住在南街，天黑就回家。","码头正招人，把面粉送到面包房就有工钱。"};
  for(int i=0;i<10+keepers.Length;i++){
   int post=i<10?0:keepers[i-10];
   var actor=MarketResident(i,post);
   float x=(i%2==0?1:-1)*(2.32f+.13f*(i%4)),z=-46+i*3.6f;
   V a=Pier(x,z),b=Pier(x,z+8);
   if(i==8){a=Pier(9,-30);b=Pier(20,-30);}
   if(i==9){a=Pier(9,-32);b=Pier(9,-32);}
   if(i>=10)a=b=data.venues[post].point;
   actor.place=post;actor.line=locals[i%10]+" · "+lines[i%lines.Length];actor.home=Pier(x,-47.7f+.15f*(i%4));actor.from=a;actor.to=b;actor.phase=i*3;people.Add(actor);
  }
 }
 void TownTime(){
  HarborTraffic();
  TickHarborResidents(Min(Time.deltaTime,.08f));
  CapitalLifeTick();
  ApplyWorldDayTint(CapitalExploring&&capitalFullActive);
  HarborVista.NearbySettlements(hero.position,time);
  sail.position=new V(32,2.54f+.13f*Sin(time),-5-PingPong(time,17));
  spout.Rotate(0,Time.deltaTime*14,0);
 }
 void TickHarborResidents(float dt){
  int index=-1;
  foreach(var p in people){
   index++;
   float u=PingPong(time+p.phase,12);
   float walk=Clamp01((u-2)/8);
   float step=Sin((time+p.phase)*9)*(u>2&&u<10?1:0);
   V pos=V.Lerp(p.from,p.to,walk);
   V d=u>2&&u<10?(p.to-p.from)*(Repeat(time+p.phase,24)>12?-1:1):V.left*Sign(pos.x);
   bool speaking=p.imported!=null&&p.imported.Speaking;
   if(speaking&&index<10)p.pause+=dt;
   bool walking=Shopkeeper(p,index,u,ref pos,ref d,ref step);
   float homeward=SmoothStep(0,1,Clamp01((.22f-Abs(cycle-.51f)-.004f*(index%4))/.091f));
   if(index<8&&homeward>0){
    pos=V.Lerp(pos,p.home,homeward);
    d=cycle<.51f?V.back:V.forward;
    step=Sin(time*8);
   }
   bool asleep=index!=9&&homeward>.998f&&index!=8;
   bool close=!asleep&&(pos-hero.position).sqrMagnitude<625;
   if(p.body.gameObject.activeSelf!=close)p.body.gameObject.SetActive(close);
   if(!close){
    if(p.positioned&&p.imported!=null)p.imported.RestHarborPose();
    p.positioned=false;continue;
   }
   bool inTalk=page==15&&p==storyteller;
   if(inTalk)d=Flat(hero.position-pos);
   if(p.imported!=null){
    pos.y=Floor(pos.x,pos.z);
    // Keep the original interaction anchor and delivery clock. The visible
    // courier skirts the planter at (-3.94,-37) and rejoins before the stall.
    V visual=pos;
    if(index==3&&Abs(Place("shop").z+37)<.55f){
     float enter=SmoothStep(0,1,(-pos.x-2.1f)/1.07f);
     float leave=SmoothStep(0,1,(6.27f+pos.x)/1.42f);
     visual.z+=.89f*enter*leave*(1-homeward);
    }
    V delta=Flat(visual-(index<10?p.imported.transform.position:p.body.position));
    bool continuous=p.positioned&&delta.sqrMagnitude<.25f;
    if(continuous&&delta.sqrMagnitude>.000001f&&(homeward>0||walking)){d=delta;walking=true;}
    if(inTalk||speaking&&index<10&&homeward==0)d=Flat(hero.position-pos);
    if(d.sqrMagnitude<.0001f)d=V.left;
    var target=Quaternion.LookRotation(d);
    p.body.SetPositionAndRotation(pos,continuous?Quaternion.RotateTowards(p.body.rotation,target,dt*550):target);
    if(index<10)p.imported.transform.position=visual;
    p.imported.SetMotion(walking&&!speaking,dt,continuous&&walking&&!speaking?delta.magnitude:0);
    p.positioned=true;
    continue;
   }
   if(p.from==p.to)step=0;
   p.left.localRotation=Quaternion.Euler(step*32,0,0);
   p.right.localRotation=Quaternion.Euler(-step*32,0,0);
   p.body.position=pos+V.up*(.024f+.031f*(1-Abs(step)));
   if(d.sqrMagnitude<.01f)d=V.left;
   p.body.rotation=Quaternion.Slerp(p.body.rotation,Quaternion.LookRotation(d)*Quaternion.Euler(0,0,step*5),.16f);
  }
 }
}
