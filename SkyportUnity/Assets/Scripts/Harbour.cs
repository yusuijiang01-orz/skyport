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
 Transform roomRoof; Material clearWater,sprayWater;
 static V Pier(float x,float z)=>new V(x,quay,z);
 void FenceBox(float x,float z,float a,float b,bool high=false){
  var r=new Vector4(x,z,a,b);walls.Add(r);if(high)screens.Add(r);
 }
 void Section(string name,V origin,float yaw=0){
  var t=town.Finish(name,transform,earth);t.SetPositionAndRotation(origin,Quaternion.Euler(0,yaw,0));
  blocks.Add(t.GetComponent<Renderer>());town=new();
 }
 void B(float x,float y,float z,float w,float h,float d,Color c)=>town.Block(new V(x,y,z),new V(w,h,d),c);
 void Cottage(float x,float z,float yaw,int style,bool tall=true){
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
   for(int i=0;i<13;i++){
    float y=h+i*.15f;
    B(0,y,0,6,.16f,4.82f-i*.37f,limestone);
   }
   for(int j=0;j<12;j++){
    float t=j/12f;
    town.Beam(new V(-3.42f,h+2.09f-t*2.28f,s*t*3.02f),new V(3.42f,h+2.09f-t*2.28f,s*t*3.02f),.39f,roof*F(.87f,1.13f),.13f);
   }
   for(int j=-17;j<=17;j++)town.Beam(new V(j*.197f,h+2.22f,0),new V(j*.197f,h-.06f,s*3.04f),.06f,roof*1.24f);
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
      town.Ball(new V(.44f,1,s*2.71f),V.one*.064f,gold,6);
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
   town.Ball(new V(i*.41f,2.26f,-3.82f),new V(.204f,.115f,.05f),c,8);
  }
  for(int s=-1;s<=1;s+=2){
   B(s*2.56f,1.25f,-3.75f,.085f,2.5f,.085f,brown);
   B(s*1.87f,.44f,-3.05f,1.38f,.85f,.72f,brown);
   B(s*1.87f,.86f,-3.05f,1.53f,.086f,.81f,limestone);
   for(int i=0;i<15;i++)town.Ball(new V(s*1.87f+(i%5-2)*.24f,.99f,-3.05f+(i/5-1)*.22f),V.one*.129f,s<0?Hex(0xff9133):Hex(0xdb3f32),6);
  }
  var glass=new Form();
  for(int j=-1;j<=1;j++){
   if(!tall&&j==0)continue;
   V o=Pier(x,z)+Quaternion.Euler(0,yaw,0)*new V(j*1.91f,tall?4.02f:1.66f,-2.61f);
   glass.Block(o,new V(1.1f,1.32f,.018f),Hex(0xffcd82),Quaternion.Euler(0,yaw,0));
  }
  Section("Gabled shop "+style,Pier(x,z),yaw);
  shopScreens.Add(screens.Count,(blocks[blocks.Count-1],glass.Finish("Lit panes",transform,lamps).GetComponent<Renderer>()));
  FenceBox(x,z,3.74f,3.36f,true);
 }
 void Flowers(V p,float w){
  town.Block(p,new V(w,.25f,.36f),Hex(0xbd5b40));
  for(int j=0;j<10;j++){
   V q=p+new V(F(-.43f,.43f)*w,F(.16f,.3f),F(-.15f,.15f));
   town.Ball(q,new V(.18f,.15f,.15f),Hex(0x508239),6);
   town.Ball(q+V.up*.12f,V.one*F(.067f,.11f),j%2==0?Hex(0xff5276):ivory,6);
  }
 }
 void Home(){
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
  town.Pipe(dial,dial+V.forward*.085f,.49f,.49f,beam,32);
  dial+=V.forward*.089f;
  town.Pipe(dial,dial+V.forward*.012f,.426f,.426f,gold,32);
  dial+=V.forward*.02f;
  town.Pipe(dial,dial+V.forward*.012f,.39f,.39f,ivory,32);
  dial+=V.forward*.02f;
  for(int j=0;j<12;j++)town.Ball(dial+Quaternion.Euler(0,0,j*30)*V.up*.33f,V.one*.022f,brown,6);
  town.Beam(dial,dial+new V(.19f,.12f,0),.044f,beam);
  town.Beam(dial,dial+new V(-.24f,.15f,0),.029f,beam);
  FenceBox(0,-57,4,.37f,true);
  B(-2.74f,.31f,.06f,1.99f,.56f,3.42f,beam);B(-2.74f,.68f,0,1.93f,.32f,3.34f,ivory);
  B(-2.74f,.83f,-.47f,1.99f,.23f,2.52f,Hex(0x3c89a4));
  town.Ball(new V(-2.74f,.94f,1.18f),new V(.78f,.18f,.4f),ivory);
  B(-2.74f,.74f,1.78f,2.07f,1.4f,.12f,brown);
  FenceBox(-2.74f,-53,1.26f,2.1f);
  B(3,.47f,.6f,1.47f,.94f,2.76f,brown);B(3,.99f,.6f,1.55f,.12f,2.92f,Hex(0xd39756));
  for(int j=0;j<5;j++)B(3,1.1f+j*.092f,1.5f,.71f,.086f,.5f,j%2==0?redRoof:pine);
  B(2.85f,1.066f,.5f,.72f,.022f,.84f,ivory);
  town.Pipe(new V(3.1f,1,-.36f),new V(3.1f,1.55f,-.36f),.065f,.046f,gold);
  town.Pipe(new V(3.1f,1.45f,-.36f),new V(3.1f,1.86f,-.36f),.37f,.22f,gold,16);
  FenceBox(3,-52.4f,1.08f,1.82f);
  Section("Tide loft • room",Pier(0,-53));
  for(int s=-1;s<=1;s+=2)town.Beam(new V(0,5.8f,0),new V(0,3.67f,4.53f*s),8.75f,redRoof,.26f);
  Section("Tide loft • roof",Pier(0,-53));roomRoof=blocks[blocks.Count-1].transform;
 }

 Transform sail,spout;
 void Coast(){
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
   town.Ball(p,new V(.61f,.47f,.54f),Hex(0x538587)*F(.8f,1.4f),6,.2f);
  }
  Section("Shallows",V.zero);
  B(-3,-.791f,0,32,1.58f,58,Hex(0xc1aa8c));
  for(int i=0;i<28;i++)for(int j=0;j<15;j++){
   float x=-16+j*2,z=-27+i*2;
   if(Abs(x)>3&&Abs(z)>4&&Abs(z+16)>1&&x<10)continue;
   for(int k=0;k<4;k++)B(x+(k%2)*1f,.001f,z+(k/2)*1f,.984f,.032f,.984f,Hex(0xffe5bf)*F(.79f,1.04f));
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
   town.Pipe(q-V.up*1.4f,q+V.up*.69f,.16f,.15f,brown);
   town.Pipe(q+V.up*.46f,q+V.up*.59f,.17f,.17f,limestone);
  }
  Section("Promenade",Pier(0,-31));
  for(int i=0;i<6;i++){
   float r=i==0?1.47f:1;
   town.Pipe(V.zero,V.up*.42f,.84f,1.07f,blueRoof,16);
   town.Pipe(V.up*.42f,V.up*.48f,1.09f,1.09f,ivory,16);
   town.Pipe(V.up*.48f,V.up*4,.046f,.032f,brown);
   for(int s=-1;s<=1;s+=2){
    V a=new V(0,.71f,.07f*s),b=new V(0,.71f,1.6f*s),c=new V(0,s<0?3.91f:3.33f,.07f*s);
    town.Quad(a,b,c,c,s<0?ivory:i%2==0?redRoof:pine);
   }
   for(int j=0;j<town.pts.Count;j++)town.pts[j]=V.Scale(town.pts[j],new V(1,1,1.94f));
   sail=town.Finish("Lateen",transform,earth);town=new();
   sail.position=new V(new float[]{21,17,26,40,48,32}[i],2.54f,new float[]{-43,-24,-18,-40,-52,-11}[i]);
   sail.localScale=V.one*r;sail.Rotate(0,12+i*13,0);
  }
  for(int i=0;i<6;i++){
   V p=new V(17,2.5f,-12);
   town.Pipe(p+V.up*(i*1.1f),p+V.up*((i+1)*1.1f),1.45f-.1f*i,1.35f-.1f*i,i%2==0?ivory:redRoof,18);
  }
  for(int i=0;i<16;i++){
   float z=F(-86,1),x=F(54,74),r=F(3,8);
   town.Ball(new V(x,1,z),new V(r,r*.59f,r),Hex(0x637e8a),10,.37f);
   for(int j=-2;j<=2;j++){
    float top=1+r*(.49f-.072f*Abs(j));
    town.Ball(new V(x+j*r*.28f,top,z),new V(r*.41f,r*.19f,r*.67f),Hex(0x458c65)*F(.81f,1.17f),8,.2f);
    for(int a=0;a<4;a++){
     V root=new V(x+j*r*.28f,top+r*.1f,z+r*F(-.58f,.58f));
     town.Ball(root,new V(1.32f,F(.64f,1.8f),1.13f),Hex(0x265e53)*F(.82f,1.3f),6,.32f);
    }
   }
  }
  town.Pipe(new V(17,9,-12),new V(17,9.32f,-12),1.49f,1.49f,blueRoof,20);
  glow.Pipe(new V(17,9.3f,-12),new V(17,10.64f,-12),.81f,.81f,gold,12);
  town.Pipe(new V(17,10.63f,-12),new V(17,11.84f,-12),1.41f,.06f,redRoof,16);
  Section("Beacon",V.zero);
 }
 void Plaza(){
  V o=Pier(0,-31);
  for(int j=0;j<36;j++){
   float a=j*PI/18;
   town.Block(new V(3.54f*Sin(a),.027f,3.54f*Cos(a)),new V(.6f,.034f,.22f),pine,Quaternion.Euler(0,j*10,0));
  }
  void Bowl(float y,float r){
   town.Pipe(V.up*y,V.up*(y+.32f),r*.84f,r,limestone,28);
   town.Pipe(V.up*(y+.32f),V.up*(y+.41f),r,r,gold,28);
   town.Pipe(V.up*(y+.41f),V.up*(y+.43f),r*.93f,r*.93f,Hex(0x2daab7),28);
   var pool=new Form();
   for(int j=0;j<36;j++){
    V Edge(int n)=>Quaternion.Euler(0,n*10,0)*V.forward*(r*.99f);
    pool.Quad(V.zero,Edge(j),Edge(j+1),V.zero,Hex(0x76efff));
   }
   pool.Finish("Basin",transform,clearWater).position=o+V.up*(y+.487f);
  }
  Bowl(.04f,1.86f);Bowl(1.28f,.96f);
  town.Pipe(V.up*.4f,V.up*2.09f,.41f,.16f,limestone,18);
  town.Block(V.up*2.42f,new V(.49f,.49f,.49f),gold,Quaternion.Euler(45,0,45));
  Section("Compass fountain",o);FenceBox(0,-31,1.99f,1.99f,true);
  // Each jet is one continuous tube. Only the small splashes at its foot recycle.
  const int segments=28,sides=7;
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
    town.Ball(d*1.59f+V.up*.524f,new V(.019f,.027f,.019f),ivory,4);
    for(int k=first;k<town.pts.Count;k++)town.uv[k]=new Vector2(2+j/9f,i*9+j);
   }
  }
  spout=town.Finish("Spray",transform,sprayWater);spout.position=o;town=new();
  for(int s=-1;s<=1;s+=2){
   foreach(float z in new[]{-46,-37,-25,-17,-10}){
    V p=new V(3.94f*s,0,z);
    town.Pipe(p,p+V.up*3,.104f,.066f,slate);
    town.Pipe(p,p+V.up*.51f,.185f,.124f,slate);
    town.Pipe(p+V.up*2.95f,p+V.up*3.48f,.26f,.34f,gold);
    town.Pipe(p+V.up*3.48f,p+V.up*3.81f,.45f,.035f,blueRoof);
    glow.Pipe(p+V.up*(quay+2.94f),p+V.up*(quay+3.49f),.273f,.358f,Hex(0xffdf89),8);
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
    for(int k=0;k<4;k++)B(s*4.91f,.47f,z-.29f+k*.19f,1.79f,.1f,.17f,brown);
    B(s*4.91f,.89f,z+.39f,1.79f,.42f,.089f,brown);
    for(int a=-1;a<=1;a+=2)B(s*4.91f+a*.69f,.47f,z+.28f,.11f,.96f,.14f,slate);
    FenceBox(s*4.91f,z,1.11f,.63f);
   }
   B(s*10,1.58f,-6,14,3.2f,.74f,Hex(0xa78972));B(s*10,3.25f,-6,14,.26f,.94f,blueRoof);
   B(s*2.78f,2.53f,-6,.56f,5.06f,.76f,redRoof);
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
  B(0,4.06f,-6,6.8f,.53f,1.04f,brown);B(0,4.77f,-6,7.78f,.32f,1.89f,blueRoof);
  for(int i=0;i<3;i++){
   float z=-46+i*10;
   V Line(float t)=>new V(t*7.88f-3.94f,3.62f-.77f*Sin(PI*t),z);
   for(int j=0;j<20;j++){
    V p=Line(j*.05f),q=Line((j+1)*.05f);
    town.Beam(p,q,.023f,beam);
    town.Quad(p,q,(p+q)/2-V.up*.42f,p,j%3==0?redRoof:j%3==1?gold:pine);
   }
  }
  Section("North gate and alleys",V.zero+V.up*quay);
 }

 void Acres(){
  for(int k=0;k<2;k++){
   float x=k==0?-8:8;
   B(x,.04f,-11.95f,7.52f,.12f,6.86f,Hex(0x86a83a));
   for(int s=-1;s<=1;s+=2)for(int j=-3;j<=3;j++){
    if(!(k==0&&s<0&&Abs(j)<=1))B(x+j,.47f,-12+s*3,.105f,.94f,.105f,limestone);
    B(x+3*s,.47f,-12+j,.105f,.94f,.105f,limestone);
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
    foreach(float side in new[]{-1.12f,1.12f})B(x+side,.47f,-15,.105f,.94f,.105f,limestone);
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
  Coast();Home();Plaza();Acres();
  Cottage(-8,-42,-90,0);Cottage(8,-42,90,1,false);
  Cottage(-10,-31,-90,3);Cottage(-8,-21,-90,4,false);Cottage(8,-21,90,5);
  Cottage(-10,-53,-90,2);Cottage(9.6f,-53,90,6);
  for(int j=0;j<6;j++)Cottage(-16,-53+j*8,-90,7+j,j%3!=0);
  for(int j=0;j<14;j++)Tree(-18,-56+j*3.65f,F(5,8));
  for(int j=0;j<5;j++)Tree(13.4f,-54+j*4.6f,F(4,6));

  glow.Finish("Lanterns",transform,lamps);
  flag.position=Pier(9.6f,-53)+V.up*7.6f;
  StreetDetails();Residents();
 }
 class Local {public int place;public string line;public V home;public Transform body,left,right;public Renderer skin; public V from,to;public float phase;}
 readonly List<Local> people=new();
 void Residents(){
  int[] keepers=Array.FindAll(Array.ConvertAll(data.venues,v=>Array.IndexOf(data.venues,v)),n=>data.venues[n].stall!=0);
  string[] lines={"面包房在喷泉南边，我正要买早餐。","杂货店收南瓜，卖掉就能付房租。","我要去铁匠铺，三块矿石能换一件装备。","我住在南街，天黑就回家。","码头正招人，把面粉送到面包房就有工钱。"};
  for(int i=0;i<10+keepers.Length;i++){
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
   Transform t=f.Finish("Port courier",transform,toon);
   Transform Foot(float side){
    var boot=new Form();
    boot.Ball(new V(0,-.18f,.034f),new V(.115f,.14f,.17f),beam,8);
    boot.Pipe(V.zero,V.down*.19f,.079f,.09f,slate,6);
    var leg=boot.Finish("Boot",t,toon);
    leg.localPosition=new V(side*.14f,.31f,0);
    return leg;
   }
   float x=(i%2==0?1:-1)*(2.32f+.13f*(i%4)),z=-46+i*3.6f;
   V a=Pier(x,z),b=Pier(x,z+8);
   if(i==8){a=Pier(9,-30);b=Pier(20,-30);}
   if(i==9){a=Pier(9,-32);b=Pier(9,-32);}
   int post=i<10?0:keepers[i-10];
   if(i>=10)a=b=data.venues[post].point;
   people.Add(new Local{place=post,line=locals[i%10]+" · "+lines[i%lines.Length],home=Pier(x,-47.7f+.15f*(i%4)),body=t,skin=t.GetComponent<Renderer>(),left=Foot(-1),right=Foot(1),from=a,to=b,phase=i*3});
  }
 }
 void TownTime(){
  int index=-1;
  foreach(var p in people){
   index++;
   float u=PingPong(time+p.phase,12);
   float walk=Clamp01((u-2)/8);
   float step=Sin((time+p.phase)*9)*(u>2&&u<10?1:0);
   V pos=V.Lerp(p.from,p.to,walk);
   V d=u>2&&u<10?(p.to-p.from)*(Repeat(time+p.phase,24)>12?-1:1):V.left*Sign(pos.x);
   Shopkeeper(p,index,u,ref pos,ref d,ref step);
   float homeward=SmoothStep(0,1,Clamp01((.22f-Abs(cycle-.51f)-.004f*(index%4))/.091f));
   if(index<8&&homeward>0){
    pos=V.Lerp(pos,p.home,homeward);
    d=cycle<.51f?V.back:V.forward;
    step=Sin(time*8);
   }
   bool asleep=index!=9&&homeward>.998f&&index!=8;
   bool close=!asleep&&(pos-hero.position).sqrMagnitude<625;
   if(p.body.gameObject.activeSelf!=close)p.body.gameObject.SetActive(close);
   if(!close)continue;
   if(p.from==p.to)step=0;
   p.left.localRotation=Quaternion.Euler(step*32,0,0);
   p.right.localRotation=Quaternion.Euler(-step*32,0,0);
   p.body.position=pos+V.up*(.024f+.031f*(1-Abs(step)));
   if(d.sqrMagnitude<.01f)d=V.left;
   p.body.rotation=Quaternion.Slerp(p.body.rotation,Quaternion.LookRotation(d)*Quaternion.Euler(0,0,step*5),.16f);
  }
  float dusk=SmoothStep(0,1,(-Cos(cycle*PI*2)-.1f)*1.6f);
  Shader.SetGlobalFloat("_HarbourDusk",dusk);
  RenderSettings.fogColor=Color.Lerp(Hex(0x94bfd6),Hex(0x494e82),dusk);
  sail.position=new V(32,2.54f+.13f*Sin(time),-5-PingPong(time,42));
  spout.Rotate(0,Time.deltaTime*14,0);

 }
}




