using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Form;

// The original prologue sets, built with real, reusable mesh geometry. No
// save or economy effects, and no changes to the existing harbor layout.
public static class PrologueSets {
 static Color Oak=Hex(0x765039),Dark=Hex(0x382b28),Trim=Hex(0xa87a4c),Stone=Hex(0x8c877b),Paper=Hex(0xc7b896),Brass=Hex(0xb08b48),Teal=Hex(0x34596a);
 static void Box(Form f,float x,float y,float z,float w,float h,float d,Color color)=>f.Block(new V(x,y,z),new V(w,h,d),color);
 static float Grain(int i)=>.82f+.18f*Sin(i*11.713f+1.3f)+.10f*Cos(i*7.98f);
 static void Chest(Form f,V p,float w,float h,float d,bool open=false){
  f.Block(p+V.up*h*.5f,new V(w,h,d),Oak);
  for(int side=-1;side<=1;side+=2){
   f.Block(p+new V(side*(w*.5f-.04f),h*.5f,0),new V(.09f,h+.04f,d+.04f),Dark);
   f.Block(p+new V(0,h*.5f,side*d*.5f),new V(w+.03f,.09f,.05f),Trim);
   f.Block(p+new V(0,h-.08f,side*d*.5f),new V(w+.02f,.11f,.06f),Dark);
  }
  if(open)f.Block(p+new V(0,h+.20f,d*.46f),new V(w,.10f,d),Oak,Quaternion.Euler(-58,0,0));
  else f.Block(p+V.up*(h+.045f),new V(w+.05f,.10f,d+.05f),Trim);
  f.Block(p+new V(0,h-.07f,-d*.52f),new V(.17f,.17f,.065f),Brass);
  f.Block(p+new V(0,h-.06f,-d*.56f),new V(.04f,.07f,.014f),Dark);
 }
 static void Barrel(Form f,V p,float r,float h){
  const int n=14;var skin=Hex(0x8c6748);
  for(int i=0;i<n;i++){
   float a=i*2*PI/n,b=(i+1)*2*PI/n;
   V Pos(float t,float y,float radius)=>p+new V(Sin(t)*radius,y,Cos(t)*radius);
   for(int j=0;j<4;j++){
    float y=j*h/4,y1=(j+1)*h/4,r0=r*(.85f+.15f*Sin(j*PI/4)),r1=r*(.85f+.15f*Sin((j+1)*PI/4));
    f.Quad(Pos(a+.012f,y,r0),Pos(b-.012f,y,r0),Pos(b-.012f,y1,r1),Pos(a+.012f,y1,r1),skin*Grain(i+8));
   }
  }
  f.PropPipe(p+V.up*(h*.09f),p+V.up*(h*.17f),r*.91f,r*.96f,Dark,14);
  f.PropPipe(p+V.up*(h*.77f),p+V.up*(h*.85f),r*.98f,r*.91f,Dark,14);
  f.PropPipe(p+V.up*(h-.05f),p+V.up*h,r*.85f,r*.85f,Trim,14);
 }
 static void Shelf(Form f,float x,float z,float w,float h){
  for(int s=-1;s<=1;s+=2)Box(f,x+s*w*.5f,h*.5f,z,.13f,h,.49f,Dark);
  for(int j=0;j<4;j++){
   float y=.15f+j*(h-.15f)/3;
   Box(f,x,y,z,w+.12f,.095f,.57f,Oak);
   Box(f,x,y-.08f,z-.29f,w+.12f,.055f,.07f,Trim);
  }
  for(int j=0;j<6;j++)Box(f,x-w*.5f+.17f+j*w/6,h*.5f,z+.25f,w/6-.025f,h,.055f,Oak*Grain(j+8)*.66f);
 }
 static void Ledger(Form f,V p){
  f.Block(p,new V(.61f,.04f,.43f),Hex(0x492e29),Quaternion.Euler(0,16,0));
  for(int side=-1;side<=1;side+=2){
   var baseP=p+new V(side*.142f,.027f,0);
   f.Block(baseP,new V(.286f,.021f,.39f),Paper,Quaternion.Euler(0,0,side*6));
   for(int j=0;j<8;j++)f.Block(baseP+new V(side*.006f,.023f,-.15f+j*.043f),new V(.21f-(j%3)*.045f,.002f,.007f),Dark*.9f,Quaternion.Euler(0,0,side*6));
  }
 }
 static void Coin(Form f,V p,float r){
  f.PropPipe(p,p+V.up*.025f,r,r,Brass,14);
  f.PropPipe(p+V.up*.026f,p+V.up*.032f,r*.76f,r*.76f,Hex(0xd4aa55),12);
 }
 static void Lamp(Form shell,Form glow,V p){
  shell.PropPipe(p,p+V.up*.12f,.15f,.11f,Dark,12);
  shell.PropPipe(p+V.up*.12f,p+V.up*.18f,.10f,.08f,Brass,10);
  glow.PropPipe(p+V.up*.18f,p+V.up*.37f,.078f,.062f,Hex(0xffc66b),12);
  for(int i=0;i<4;i++){
   float a=i*PI*.5f;V q=new V(Cos(a)*.088f,0,Sin(a)*.088f);
   shell.Beam(p+q+V.up*.16f,p+q+V.up*.39f,.021f,Dark);
  }
  shell.PropPipe(p+V.up*.38f,p+V.up*.45f,.115f,.055f,Dark,12);
  shell.PropPipe(p+V.up*.45f,p+V.up*.49f,.045f,.034f,Brass,8);
 }
 public static Transform Shop(Transform parent,V position,Material material,Material emissive){
  var root=Node("Prologue · Bankrupt merchant shop",parent,position);
  var f=new Form();var g=new Form();
  // A long room with hand-laid flooring, whitewashed masonry, exposed
  // timber beams and one deliberately empty wall of shelves.
  for(int j=0;j<39;j++){
   float z=-4.68f+j*.246f;
   Box(f,0,-.04f,z,8.45f,.13f,.238f,Oak*Grain(j));
   for(int k=0;k<3;k++)f.PropPipe(new V(-3.6f+3.25f*k,.033f,z-.075f),new V(-3.6f+3.25f*k,.034f,z-.075f),.019f,.019f,Dark,6);
  }
  for(int side=-1;side<=1;side+=2){
   Box(f,side*4.15f,1.95f,0,.23f,3.9f,9.65f,Stone*.77f);
   Box(f,side*4.00f,.42f,0,.10f,.8f,9.55f,Dark);
   Box(f,side*4.00f,.88f,0,.15f,.11f,9.55f,Trim);
   for(int j=-2;j<=2;j++)Box(f,side*3.96f,1.98f,j*1.92f,.17f,3.78f,.19f,Dark);
  }
  // Framing braces, wainscot panel mouldings and pegged timber joinery.
  for(int s=-1;s<=1;s+=2){
   for(int j=-2;j<2;j++){
    float z=j*1.92f;
    f.Beam(new V(s*3.95f,1.02f,z+.1f),new V(s*3.95f,1.81f,z+.88f),.12f,Dark);
    f.Beam(new V(s*3.95f,3.65f,z+.1f),new V(s*3.95f,2.93f,z+.82f),.11f,Dark);
    for(int k=0;k<4;k++)Box(f,s*3.94f,.46f,z+.25f+k*.42f,.04f,.56f,.052f,Trim*.69f);
   }
  }
  // Back wall actual doorway & window: separate masonry spans leave the
  // opening rather than painting a window onto a block.
  Box(f,-2.85f,1.93f,4.7f,2.65f,3.86f,.24f,Stone);
  Box(f,2.76f,1.93f,4.7f,2.85f,3.86f,.24f,Stone);
  Box(f,0,3.53f,4.7f,2.85f,.66f,.24f,Stone);
  Box(f,0,.79f,4.62f,2.62f,1.58f,.22f,Stone*.86f);
  Box(f,0,1.56f,4.43f,2.86f,.14f,.46f,Trim);
  for(int i=-2;i<=2;i++)Box(f,i*.59f,2.54f,4.53f,.10f,1.91f,.13f,Dark);
  Box(f,0,2.54f,4.53f,2.63f,.10f,.13f,Dark);
  Box(f,0,2.54f,4.83f,2.55f,1.85f,.06f,Hex(0x96b4bd));
  for(int side=-1;side<=1;side+=2){
   Box(f,side*1.39f,2.53f,4.46f,.14f,2.06f,.23f,Dark);
   Box(f,side*1.72f,2.36f,4.4f,.42f,1.8f,.11f,Teal*.75f);
  }
  // Outward shuttered door with heavy iron fittings, separate lintel.
  Box(f,0,1.42f,-4.73f,2.0f,2.85f,.15f,Oak*.82f);
  for(int i=0;i<8;i++)Box(f,-.84f+i*.24f,1.41f,-4.63f,.219f,2.79f,.06f,Oak*Grain(i+29));
  foreach(float y in new[]{.62f,2.22f})Box(f,0,y,-4.56f,1.94f,.13f,.07f,Dark);
  Box(f,-1.12f,1.48f,-4.65f,.22f,2.95f,.27f,Dark);
  Box(f,1.12f,1.48f,-4.65f,.22f,2.95f,.27f,Dark);
  Box(f,0,2.98f,-4.65f,2.46f,.22f,.27f,Dark);
  Box(f,-2.66f,1.93f,-4.7f,2.9f,3.86f,.24f,Stone);
  Box(f,2.66f,1.93f,-4.7f,2.9f,3.86f,.24f,Stone);
  Box(f,0,3.5f,-4.7f,2.9f,.68f,.24f,Stone);
  f.PropPipe(new V(.74f,1.42f,-4.53f),new V(.74f,1.42f,-4.44f),.086f,.075f,Brass,12);
  for(int j=-2;j<=2;j++)Box(f,0,3.78f,j*1.92f,8.32f,.23f,.24f,Dark);
  for(int j=0;j<31;j++)Box(f,0,3.98f,-4.62f+j*.306f,8.24f,.12f,.3f,Dark*Grain(j));
  Shelf(f,-2.66f,4.28f,2.1f,3.15f);Shelf(f,2.68f,4.28f,2.1f,3.15f);
  // Largely bare shelves, deliberately leave only three objects.
  Chest(f,new V(-3.16f,.23f,4.05f),.75f,.48f,.45f,true);
  f.PropPipe(new V(-2.45f,1.29f,4.08f),new V(-2.45f,1.76f,4.08f),.11f,.065f,Teal,12);
  f.PropPipe(new V(3.13f,.23f,4.08f),new V(3.13f,.56f,4.08f),.10f,.09f,Brass,12);
  // Real desk: frame, drawer fronts, brass handles, carved trim, open
  // ledger, scattered coins, rolled charts and a sealing stamp.
  var desk=new V(-1.08f,0,1.65f);
  foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})f.Block(desk+new V(side*1.05f,.49f,end*.48f),new V(.13f,.98f,.14f),Dark);
  f.Block(desk+V.up*.98f,new V(2.52f,.12f,1.23f),Trim);
  f.Block(desk+new V(0,.82f,-.56f),new V(2.32f,.2f,.13f),Oak);
  for(int j=-1;j<=1;j++){
   f.Block(desk+new V(j*.73f,.82f,-.649f),new V(.68f,.145f,.045f),Trim);
   f.PropPipe(desk+new V(j*.73f,.82f,-.68f),desk+new V(j*.73f,.82f,-.76f),.032f,.027f,Brass,10);
  }
  Ledger(f,desk+new V(.12f,1.06f,-.15f));
  for(int j=0;j<4;j++)Coin(f,desk+new V(.75f+j*.13f,1.051f,.24f+(j%2)*.125f),.062f);
  f.Block(desk+new V(-.70f,1.058f,.20f),new V(.52f,.022f,.35f),Paper,Quaternion.Euler(0,-19,0));
  for(int j=0;j<5;j++)f.Block(desk+new V(-.69f,1.073f,.08f+j*.055f),new V(.38f,.004f,.009f),Dark*.85f,Quaternion.Euler(0,-19,0));
  f.PropPipe(desk+new V(-.88f,1.081f,.14f),desk+new V(-.89f,1.081f,.51f),.053f,.045f,Paper,10);
  f.PropPipe(desk+new V(.49f,1.05f,-.37f),desk+new V(.49f,1.23f,-.37f),.064f,.035f,Dark,10);
  Lamp(f,g,desk+new V(-1.04f,1.04f,-.28f));
  // Chair, worn carpet, travel chest, barrels and cloth sacks.
  Box(f,-1.08f,.46f,2.72f,.57f,.10f,.56f,Oak);
  for(int s=-1;s<=1;s+=2){Box(f,-1.08f+s*.24f,.27f,2.92f,.09f,.54f,.09f,Dark);Box(f,-1.08f+s*.24f,.27f,2.48f,.09f,.54f,.09f,Dark);Box(f,-1.08f+s*.24f,1.02f,2.92f,.09f,1.07f,.09f,Dark);}
  Box(f,-1.08f,1.39f,2.92f,.61f,.16f,.10f,Trim);
  Box(f,-1.08f,.027f,.1f,3.3f,.022f,3.6f,Hex(0x483f3c));
  for(int s=-1;s<=1;s+=2){Box(f,-1.08f+s*1.58f,.042f,.1f,.06f,.013f,3.51f,Brass*.64f);Box(f,-1.08f,.042f,.1f+s*1.73f,3.16f,.013f,.055f,Brass*.64f);}
  Chest(f,new V(3.08f,0,.9f),1.22f,.64f,.67f,true);
  Barrel(f,new V(3.52f,0,2.08f),.39f,.92f);
  Barrel(f,new V(2.77f,0,2.52f),.30f,.71f);
  f.RoundProp(new V(2.89f,.30f,-.7f),new V(.5f,.35f,.39f),Hex(0x85735b),12,.11f);
  f.RoundProp(new V(3.3f,.24f,-.29f),new V(.43f,.29f,.37f),Hex(0xa28c69),12,.13f);
  // A frayed travel cloak draped over a packing crate, rolled navigation
  // charts, a broken chair leg and a rack with two vacant hooks.
  Chest(f,new V(3.08f,0,-3.27f),1.12f,.57f,.75f);
  for(int j=0;j<12;j++){
   float x=2.58f+j*.086f,y=.64f-.05f*Sin(j*1.1f);
   f.Quad(new V(x,y,-3.6f),new V(x+.087f,y,-3.6f),new V(x+.087f,.22f+.09f*Sin(j*.75f),-2.91f),new V(x,.21f+.09f*Sin(j*.75f),-2.91f),Teal*Grain(j+40));
  }
  for(int j=0;j<3;j++)f.PropPipe(new V(2.59f+j*.18f,.72f,-3.38f),new V(2.56f+j*.18f,.75f,-2.97f),.055f,.046f,Paper*Grain(j+1),12);
  Box(f,-3.67f,2.68f,-2.2f,.10f,.17f,1.15f,Dark);
  for(int i=0;i<3;i++){
   V a=new V(-3.59f,2.57f,-2.62f+i*.38f);
   f.Beam(a,a+new V(.17f,-.05f,0),.035f,Brass);
   f.Beam(a+new V(.17f,-.05f,0),a+new V(.18f,.065f,0),.035f,Brass);
  }
  f.Beam(new V(1.9f,.07f,1.19f),new V(2.42f,.10f,1.61f),.10f,Oak);
  // Fallen shop sign: broken corner, inset brass frame and trade emblem.
  var angle=Quaternion.Euler(-14,0,21);var sign=new V(2.59f,.59f,-1.83f);
  f.Block(sign,new V(1.74f,.62f,.11f),Dark,angle);
  f.Block(sign+new V(0,0,-.07f),new V(1.60f,.51f,.05f),Teal,angle);
  f.Block(sign+new V(0,0,-.11f),new V(.27f,.27f,.02f),Brass,Quaternion.Euler(0,0,45));
  f.Beam(sign+new V(-.59f,-.13f,-.12f),sign+new V(.56f,.18f,-.12f),.035f,Brass);
  f.Finish("Merchant shop detail",root,material);
  g.Finish("Lamp filament",root,emissive);
  return root;
 }
 // Tapered clipper hull. Transverse slices preserve a rounded keel,
 // fine plank bands, rising bow and open deck. Not a rectangular raft.
 static V Hull(float t,float a){
  float width=2.55f*Pow(Max(.008f,Sin(PI*(.05f+.93f*t))),.66f);
  float rise=.45f*t*t+.30f*Pow(1-t,4);
  return new V(width*Sin(a),rise-1.62f*Cos(a),-7.2f+t*15.1f);
 }
 public static Transform CargoShip(Transform parent,V position,Material material,Material emissive,Material cloth){
  var root=Node("Prologue · Windbound cargo airship",parent,position);
  var f=new Form();var canvas=new Form();var lit=new Form();
  const int slices=46,bands=18;
  for(int j=0;j<slices;j++){
   float a=j/(float)slices,b=(j+1f)/slices;
   for(int k=0;k<bands;k++){
    float u=-PI/2+(k+.025f)*PI/bands,v=-PI/2+(k+.975f)*PI/bands;
    Color c=Color.Lerp(Oak,Dark,(1-Cos(u))*.16f)*Grain(k+3)*(.93f+.07f*Sin(j*2.02f));
    f.Quad(Hull(a,u),Hull(b,u),Hull(b,v),Hull(a,v),c);
   }
  }
  // Deck planks following the taper, staggered ends and proud caulking.
  for(int j=0;j<66;j++){
   float a=(j+.5f)/66,zz=-7.2f+a*15.1f,w=Abs(Hull(a,PI/2).x),y=Hull(a,PI/2).y;
   Box(f,0,y+.045f,zz,w*2-.10f,.10f,.221f,Trim*Grain(j+30));
   for(int k=-1;k<=1;k++)if(Abs(k*w*.62f)<w-.1f)Box(f,k*w*.62f,y+.102f,zz,.025f,.009f,.21f,Dark);
  }
  for(int s=-1;s<=1;s+=2){
   for(int j=0;j<slices;j++){
    float a=j/(float)slices,b=(j+1f)/slices;
    foreach(float angle in new[]{1.48f,.92f})f.Beam(Hull(a,s*angle)+V.up*.04f,Hull(b,s*angle)+V.up*.04f,.09f,angle>1.1f?Trim:Brass*.68f);
    if(j%3==0){V p=Hull(a,s*PI/2)+V.up*.12f;f.PropPipe(p,p+V.up*.79f,.048f,.045f,Oak,8);f.RoundProp(p+V.up*.82f,V.one*.07f,Brass,8);}
    f.Beam(Hull(a,s*PI/2)+V.up*.85f,Hull(b,s*PI/2)+V.up*.85f,.063f,Trim,.105f);
   }
  }
  // Aft cabin, recessed window grid, shingled barrel roof.
  Box(f,0,.72f,-4.91f,2.65f,1.18f,2.28f,Oak);
  for(int i=-2;i<=2;i++){
   Box(f,i*.49f,.94f,-3.75f,.40f,.57f,.07f,Dark);
   Box(f,i*.49f,.94f,-3.70f,.32f,.49f,.03f,Hex(0x64838a));
   Box(f,i*.49f,.94f,-3.67f,.035f,.49f,.025f,Trim);
  }
  for(int j=0;j<22;j++){
   float a=-PI/2+PI*j/22,b=-PI/2+PI*(j+1)/22;
   V A(float t,float z)=>new V(1.48f*Sin(t),1.31f+.40f*Cos(t),z);
   for(int k=0;k<8;k++){
    float z=-6.19f+k*.31f;f.Quad(A(a,z),A(b,z),A(b,z+.306f),A(a,z+.306f),Teal*Grain(j+k*2));
   }
  }
  // Cargo inventory and tied crates, barrels, sacks.
  for(int j=0;j<4;j++)foreach(int s in new[]{-1,1}){
   float z=-2.4f+j*1.08f;
   Chest(f,new V(s*1.37f,.17f,z),.87f,.57f,.87f);
   f.Beam(new V(s*1.37f-.28f,.76f,z-.42f),new V(s*1.37f-.28f,.76f,z+.42f),.04f,Dark);
   f.Beam(new V(s*1.37f+.28f,.76f,z-.42f),new V(s*1.37f+.28f,.76f,z+.42f),.04f,Dark);
  }
  Barrel(f,new V(-1.1f,.28f,3.8f),.35f,.78f);
  Barrel(f,new V(1.21f,.4f,4.25f),.32f,.68f);
  // Two tapered masts, rigging, curved hand-sewn canvas.
  foreach(float mz in new[]{-2.3f,3.0f}){
   float mh=mz<0?8.0f:6.8f,w=mz<0?5.4f:4.7f;
   f.PropPipe(new V(0,.15f,mz),new V(0,mh,mz),.14f,.07f,Oak,14);
   f.PropPipe(new V(-w*.56f,mh-.40f,mz),new V(w*.56f,mh-.40f,mz),.066f,.066f,Dark,12);
   f.PropPipe(new V(-w*.43f,mh-3.9f,mz+.32f),new V(w*.43f,mh-3.9f,mz+.32f),.053f,.053f,Oak,10);
   V Sail(float u,float t){
    float x=(u-.5f)*w*Lerp(1,.77f,t);
    return new V(x,mh-.4f-t*3.5f-.38f*Sin(u*PI)*t,mz+.07f+1.06f*Sin(u*PI)*Sin(t*PI)+.10f*Sin(u*PI*6)*Sin(t*PI));
   }
   for(int i=0;i<28;i++)for(int j=0;j<22;j++){
    float u=i/28f,v=(i+1)/28f,t=j/22f,b=(j+1)/22f;
    Color col=Hex(0xd6c4a1)*(.86f+.09f*Sin(i*.61f)+.10f*Cos(j*.17f));
    if(i==0||i==27||j==0||j==21)col=Brass*.82f;
    canvas.Quad(Sail(u,t),Sail(u,b),Sail(v,b),Sail(v,t),col);
   }
   for(int i=0;i<=7;i++)for(int j=0;j<22;j++)f.Beam(Sail(i/7f,j/22f)+new V(0,0,-.023f),Sail(i/7f,(j+1)/22f)+new V(0,0,-.023f),.018f,Hex(0xa68f70));
   for(int s=-1;s<=1;s+=2){
    f.Beam(new V(s*2.23f,.55f,mz-1.3f),new V(0,mh-.15f,mz),.032f,Dark);
    f.Beam(new V(s*w*.56f,mh-.4f,mz),new V(s*1.67f,.48f,mz+2f),.025f,Dark);
   }
   f.Block(new V(.42f,mh-.10f,mz),new V(.83f,.31f,.055f),Teal);
  }
  // Twin original brass-bound levitation pods, cyan crystal cages.
  for(int s=-1;s<=1;s+=2){
   V p=new V(s*2.16f,-.68f,.15f);
   f.PropPipe(p+V.back*1.9f,p+V.forward*1.9f,.42f,.42f,Dark,20);
   for(int j=-2;j<=2;j++)f.PropPipe(p+V.forward*(j*.70f-.06f),p+V.forward*(j*.70f+.06f),.51f,.51f,Brass,20);
   lit.RoundProp(p+V.forward*2.0f,new V(.27f,.27f,.55f),Hex(0x67cde4),12);
   lit.RoundProp(p+V.back*2.0f,new V(.25f,.25f,.45f),Hex(0x89e4f5),12);
   f.PropPipe(p+V.forward*1.82f,p+V.forward*2.04f,.44f,.34f,Brass,16);
  }
  // Wheel and compass at the captain's aft platform.
  V wheel=new V(0,2.15f,-4.88f);
  f.PropPipe(wheel-V.up*.52f,wheel+V.up*.14f,.08f,.07f,Dark,10);
  for(int j=0;j<16;j++){
   float a=j*PI/8,b=(j+1)*PI/8;
   V A(float t)=>wheel+new V(.38f*Cos(t),.38f*Sin(t),0);
   f.Beam(A(a),A(b),.055f,Trim);
   if(j%2==0)f.Beam(wheel,A(a)*1f,.037f,Brass);
  }
  Lamp(f,lit,new V(0,.40f,6.7f));
  f.Finish("Cargo clipper hull and fitted deck",root,material);
  canvas.Finish("Curved woven canvas",root,cloth);
  lit.Finish("Cargo clipper beacon and crystal engines",root,emissive);
  return root;
 }
}
