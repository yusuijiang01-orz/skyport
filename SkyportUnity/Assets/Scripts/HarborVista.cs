using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Geometry uses world metres. A separate random stream keeps the town, NPCs and loot stable.
// One solid batch per district for frustum culling, one pooled mist mesh, no particle systems.
internal sealed partial class HarborVista {
 readonly Transform root;
 readonly Material stone,mist;
 readonly System.Random noise=new(17023);
 Form solid=new(),spray=new();
 const byte Leaves=0,Silk=46,Cliff=80,Wood=124,Metal=160,Tile=204,Light=255;
 static readonly Color gold=Hex(0xe2ac58),indigo=Hex(0x194155),jade=Hex(0x247677),
  cedar=Hex(0x81392c),amber=Hex(0xffbb5e),ivory=Hex(0xf2dec0),seaGlass=Hex(0x66edee);
 static Color Paint(Color c,byte layer){c.a=layer/255f;return c;}
 float Rand(float min,float max)=>Lerp(min,max,(float)noise.NextDouble());
 static V Dir(float a)=>new V(Sin(a),0,Cos(a));
 internal HarborVista(Transform parent,Material fallback){
  root=Node("潮汐群岛",parent,V.zero);
  var sh=Resources.Load<Shader>("SkyIsles");
  stone=sh&&sh.isSupported?new Material(sh):fallback;
  if(stone!=fallback)stone.SetTexture("_Canopy",Resources.Load<Texture2D>("Canopy"));
  var vapor=Resources.Load<Shader>("SkyMist");
  if(vapor&&vapor.isSupported)mist=new Material(vapor);
 }
 // Form applies its own baked color gradients, including alpha. Retag after those operations.
 void Tag(int start,byte kind){
  for(int i=start;i<solid.colors.Count;i++){var c=solid.colors[i];c.a=kind;solid.colors[i]=c;}
 }
 void Rod(V a,V b,float r,float end,Color color,byte kind=Wood,int sides=6){
  int first=solid.pts.Count;solid.Pipe(a,b,r,end,color,sides);Tag(first,kind);
 }
 void Orb(V center,V radius,Color color,byte kind,int detail=8){
  int first=solid.pts.Count;solid.RoundProp(center,radius,color,detail,.08f);Tag(first,kind);
 }
 static Transform Mesh(Form mesh,string name,Transform parent,Material material){
  var t=mesh.Finish(name,parent,material);
  var r=t.GetComponent<MeshRenderer>();r.receiveShadows=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  t.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);return t;
 }
 Transform Batch(string name){
  var t=Mesh(solid,name,root,stone);solid=new Form();return t;
 }
 void Halo(V pos,V tangent,float w,float h,Color color,byte layer){
  V x=tangent*w,y=V.up*h;
  spray.Quad(pos-x-y,pos-x+y,pos+x+y,pos+x-y,Paint(color,layer));
 }
 void Crown(V p,float r,Color c){
  for(int i=0;i<3;i++){
   V x=Dir(.21f+i*1.0472f)*r,y=V.up*r*Rand(.45f,.67f);
   solid.Quad(p-x-y,p-x+y,p+x+y,p+x-y,Paint(c,Leaves));
  }
 }
 void Pine(V p,float height,bool cherry){
  V lean=Dir(Rand(0,6.28f))*height*.22f;
  V elbow=p+lean+V.up*height*.43f;
  V high=p+lean*.56f+V.up*height*.88f;
  Rod(p-V.up*.25f,elbow,height*.071f,height*.043f,Hex(0x483934));
  Rod(elbow,high,height*.043f,height*.016f,Hex(0x483934));
  for(int i=0;i<6;i++){
   V tip=V.Lerp(elbow,high,i/5f)+Dir(i*2.4f+height)*(5-i)*height*.092f;
   if(i!=5)Rod(V.Lerp(elbow,high,i/6f),tip,.031f*height,.009f*height,Hex(0x483934),Wood,4);
   Color c=cherry?Color.Lerp(Hex(0xce5181),Hex(0xffc9d3),i*.2f):Color.Lerp(Hex(0x17534b),Hex(0x8dbc72),i*.2f);
   Crown(tip,height*Rand(.27f,.46f),c);
  }
 }
 // A tapering broken keel. Successive strata share their angular samples, so the
 // ravines in the lower stone can be traced back up to the vegetated rim.
 void Keel(V lip,float radius,float depth){
  const int sides=32;
  float seed=Rand(0,41);
  float[] height={-1,-.82f,-.69f,-.54f,-.49f,-.28f,-.09f,0,.014f};
  float[] widths={.024f,.22f,.39f,.43f,.59f,.88f,1,.95f,.55f};
  for(int j=0;j<height.Length;j++){
   int first=solid.pts.Count;
   for(int i=0;i<sides;i++){
    float a=i*2*PI/sides;
    float nose=Sin(3*a+seed)*.12f+Sin(7*a+9+seed)*.073f+Sin(13*a+seed)*.041f;
    float wr=widths[j]*(1+nose+Rand(-.045f,.045f));
    float h=height[j]*depth;
    if(j<7)h+=depth*(.05f*Sin(a*6+seed)+Rand(-.06f,.06f))*(1-j*.054f);
    var p=lip+Dir(a)*radius*wr+V.up*h+V.right*(.18f*h);
    Color col=j<6?Color.Lerp(Hex(0x323951),Hex(0x93918c),Rand(.18f,.75f)+nose):j==6?Hex(0x40655b):Hex(0x689755);
    solid.Add(p,Paint(col,Cliff));
   }
   if(j>0)for(int i=0;i<sides;i++){
    int u=first+i,v=first+(i+1)%sides;solid.Join(u-sides,v-sides,v,u);
   }
   if(j==0||j==height.Length-1)for(int i=1;i<sides-1;i++)solid.Tri(first,first+i,first+i+1);
  }
  for(int i=0;i<17;i++){
   V d=Dir(i*2.4f+seed);
   float size=radius*Rand(.07f,.21f);
   V p=lip+d*(radius*Rand(.64f,.93f));
   Orb(p-V.up*size*.42f,new V(size,size*.74f,size),Hex(0x487055),Cliff,6);
   Crown(p,size*1.57f,Color.Lerp(Hex(0x377353),Hex(0x98be61),Rand(0,1)));
   if(i%3==0){
    V tooth=p-d*radius*.18f-V.up*depth*.23f;
    Rod(tooth-V.up*depth*Rand(.12f,.53f),tooth+V.up*depth*.19f,.04f,radius*.13f,Hex(0x525567),Cliff,5);
   }
  }
  // Fractured columns point toward the suspension crystal, with trails of moss.
  for(int i=0;i<21;i++){
   float a=seed+i*2.4f;V d=Dir(a);
   float t=Rand(.11f,.67f),size=radius*Rand(.07f,.16f);
   V upper=lip+radius*d*(1.08f-t)+V.down*(t*.84f*depth);
   V lower=upper+V.down*depth*Rand(.18f,.49f)-d*Rand(.04f,.18f)*radius;
   Color basalt=Color.Lerp(Hex(0x3d4b60),Hex(0x75828b),Rand(0,1));
   Rod(lower,upper,.018f,size,basalt,Cliff,5);
   if(i%4==1)Rod(lower,lower+V.up*depth*.185f,.016f,size*.24f,seaGlass,Light,4);
   if(i%3!=0)continue;
   V trail=lip+d*radius*Rand(.91f,1.05f);
   for(int j=0;j<5;j++){
    V tip=trail+V.down*size*.46f+d*Rand(-.22f,.24f);
    Crown(tip,size*(1-.145f*j),j==3?Hex(0xd98aa1):Hex(0x62ac68));
    trail=tip;
   }
  }
  V heart=lip-V.up*depth*.96f-V.right*depth*.17f;
  Rod(heart,heart-V.up*radius*.24f,radius*.096f,0,seaGlass,Light,5);
  Hoop(heart,V.right,V.forward,radius*.164f,radius*.018f,gold,Metal,16);
  Halo(heart,Dir(seed),radius*.32f,radius*.31f,seaGlass,52);
 }
 void Cascade(V lip,float radius,float angle,float width,float baseY){
  V direction=Dir(angle),side=V.Cross(V.up,direction);
  V start=lip+direction*(radius*.83f)+V.up*.48f;
  float drop=start.y-baseY;
  for(int k=0;k<7;k++){
   float span=width*(k==0?1.46f:Rand(.18f,.72f));
   float drift=Rand(-.52f,1.87f),reach=Rand(.29f,.55f);
   V origin=start+side*(width*Rand(-1.12f,1.12f))+direction*Rand(-.5f,.4f);
   for(int j=0;j<=16;j++){
    float t=j/16f;
    V mid=origin+direction*((reach*radius+2)*t)+V.down*drop*t*t+side*(t*t*drift+.14f*Sin(k+t*8));
    V edge=(side+direction*Sin(k+t*PI)*.21f)*span*(1-.45f*Sin(t*PI)+t*t*.44f);
    int index=spray.Add(mid-edge,Hex(0x68becd),0,t*t);
    spray.Add(mid+edge,Hex(0xa8e8fb),1,t*t);
    if(j>0)spray.Join(index-2,index,index+1,index-1);
   }
  }
  V splash=start+direction*(.45f*radius+2)-V.up*drop;
  for(int j=0;j<7;j++){
   V place=splash+side*Rand(-width,width)*1.6f+direction*Rand(-width,width)+V.up*Rand(.4f,1.63f);
   Halo(place,Dir(angle+Rand(.86f,2.2f)),width*Rand(1.3f,2.8f),Rand(1.8f,3.8f),Hex(0xc9f8ff),170);
  }
 }
 void Hoop(V center,V axis,V up,float radius,float thickness,Color color,byte tag,int count=48){
  // A continuously swept hexagonal section, with no seams between tube segments.
  int start=solid.pts.Count;
  V normal=V.Cross(axis,up).normalized;
  for(int i=0;i<count;i++){
   float a=2*PI*i/count;V radial=axis*Cos(a)+up*Sin(a);
   for(int j=0;j<6;j++){
    float b=PI*j/3;
    solid.Add(center+radial*(radius+thickness*Cos(b))+normal*(thickness*Sin(b)),Paint(color,tag));
    int m=start+i*6+j,n=start+i*6+(j+1)%6;
    int step=i==count-1?6*(1-count):6;
    solid.Join(m,m+step,n+step,n);
   }
  }
 }
 void Armillary(V p,float radius,float angle){
  V axis=Dir(angle),up=V.up,front=V.Cross(axis,up);
  Hoop(p,axis,up,radius,radius*.037f,gold,Metal);
  Hoop(p,axis,up,radius*.9f,radius*.016f,seaGlass,Light);
  Hoop(p,axis,front*.79f+up*.613f,radius*.81f,radius*.035f,gold,Metal);
  Hoop(p,axis*.58f+front*.815f,up,radius*.67f,radius*.027f,gold,Metal);
  Orb(p,V.one*radius*.18f,amber,Light,10);
  Halo(p,axis,radius*.55f,radius*.55f,Hex(0xffd495),35);
  for(int j=0;j<16;j++){
   V d=axis*Sin(j*PI/8)+up*Cos(j*PI/8);
   Rod(p+d*radius*.95f,p+d*radius*(j%4==0?1.32f:1.11f),radius*.067f,.012f,gold,Metal,4);
  }
 }
 // Eight curved roof facets meet on the same raised corners. The light wells and
 // latticework read in silhouette at noon and as warm nave windows after sunset.
 void Pavilion(V foot,float size,int floors){
  float r=size;
  for(int tier=0;tier<floors;tier++){
   V roof=foot+V.up*r*.69f;
   Rod(foot,foot+V.up*r*.12f,r*.86f,r*.84f,ivory,Tile,8);
   Rod(foot+V.up*r*.12f,roof,r*.58f,r*.58f,cedar,Wood,8);
   for(int i=0;i<8;i++){
    float a=i*PI/4;
    V d=Dir(a),edge=Dir(a+PI/4);
    V x=foot+d*r*.70f;
    Rod(x,x+V.up*r*.73f,r*.05f,r*.039f,cedar);
    for(int s=0;s<3;s++){
     V w=foot+V.Lerp(d,edge,.22f+s*.28f)*r*.59f;
     Rod(w+V.up*r*.22f,w+V.up*r*.56f,r*.042f,r*.042f,amber,Light,4);
    }
    V Roof(float t,float k){
     float curl=Pow(Abs(t*2-1),3)*k*k;
     return roof+V.Lerp(d,edge,t)*(r*Lerp(.18f,1.32f,k))+V.up*r*(.54f*(1-k)*(1-k)+.22f*curl);
    }
    for(int u=0;u<4;u++){
     float q=u*.25f,next=q+.25f;
     for(int k=0;k<3;k++){
      float s=k/3f,h=(k+1)/3f;
      solid.Quad(Roof(q,s),Roof(q,h),Roof(next,h),Roof(next,s),Paint(Color.Lerp(indigo,jade,.16f*k+.06f*(u%2)),Tile));
      if(u==0)Rod(Roof(0,s),Roof(0,h),r*.018f,r*.025f,gold,Metal,4);
     }
     solid.Beam(Roof(q,1),Roof(next,1),r*.042f,Paint(gold,Metal));
    }
    if(i%2==0){
     V tip=Roof(0,1);
     Rod(tip,tip-V.up*r*.31f,r*.008f,r*.013f,gold,Metal,4);
     Orb(tip-V.up*r*.33f,new V(.048f,.102f,.048f)*r,amber,Light,6);
    }
   }
   foot+=V.up*r*.92f;r*=.80f;
  }
  Rod(foot,foot+V.up*r*1.36f,r*.23f,.022f,gold,Metal,8);
  Orb(foot+V.up*r,V.one*r*.11f,seaGlass,Light);
 }
 void Beacon(V p,float height){
  V top=p+V.up*height*.72f;
  Rod(p,top,height*.19f,height*.116f,ivory,Tile,12);
  for(int j=0;j<6;j++){
   V at=V.Lerp(p,top,j*.2f);float r=height*Lerp(.195f,.136f,j*.2f);
   Rod(at,at+V.up*height*.017f,r,r,indigo,Tile,12);
   Rod(at+V.up*height*.017f,at+V.up*height*.025f,r,r,gold,Metal,12);
  }
  Rod(top,top+V.up*.7f,height*.148f,height*.225f,indigo,Tile,12);
  V light=top+V.up*1.88f;
  Orb(light,new V(.098f,.104f,.098f)*height,amber,Light,12);
  Halo(light,V.forward,height*.46f,height*.41f,Hex(0xffb26a),58);
  for(int i=0;i<8;i++){
   V d=Dir(i*PI/4);
   Rod(p+d*height*.19f,top+d*height*.117f,.18f,.125f,cedar,Wood,6);
   Rod(top+d*height*.19f,top+d*height*.15f+V.up*3.6f,.103f,.071f,gold,Metal,6);
   Veil(top+d*height*.233f,V.Cross(V.up,d),height*Rand(.29f,.49f),.46f,i%2==0?cedar:jade);
  }
  Rod(top+V.up*3.44f,top+V.up*5.48f,height*.27f,height*.05f,jade,Tile,12);
  Rod(top+V.up*3.35f,top+V.up*3.51f,height*.278f,height*.278f,gold,Metal,12);
  Rod(top+V.up*5.24f,top+V.up*7.76f,.54f,.027f,gold,Metal);
  Orb(top+V.up*6.13f,V.one*.39f,seaGlass,Light,8);
 }
 void Isle(V p,float r,float depth,float yaw,int floors,bool fall,bool beacon=false){
  Keel(p,r,depth);
  V front=Dir(yaw),across=V.Cross(V.up,front);
  for(int i=0;i<7;i++){
   float a=i*2.4f;
   Pine(p+Dir(a)*Rand(.56f,.78f)*r,r*Rand(.16f,.36f),i%3==1);
  }
  if(fall)Cascade(p,r,yaw,r*.122f,2.67f);
  if(floors>0){
   Pavilion(p-across*r*.21f,r*.29f,floors);
   Pavilion(p+across*r*.43f,r*.144f,1);
  }
  if(beacon)Armillary(p+V.up*r*.58f-front*r*.28f, r*.57f,yaw+PI/2);
 }
 internal void Districts(){
  Isle(new V(115,18.5f,-23),17,10.7f,-1.76f,0,true);
  Beacon(new V(117,18.5f,-26),15.2f);
  Pavilion(new V(111,18.5f,-17),3.2f,1);
  Isle(new V(98,12,11),9,6,-2.1f,1,true);
  Isle(new V(131,23,-69),13,14,-1.46f,2,true);
  Isle(new V(132,33,31),7,8,-1.9f,0,false);
  Batch("白帆东岸 · 天衡阁");
  V garden=new V(30,21,-157);
  Isle(garden,21,12,.24f,0,true);
  Pine(garden-V.right,15.7f,true);
  Pine(garden+new V(4,0,-5),10.7f,true);
  Pine(garden+new V(-7,0,4),10.3f,true);
  Pavilion(garden+new V(10,0,5),4.2f,1);
  Cascade(garden,21,-.39f,1.59f,2.67f);
  Isle(new V(75,14,-118),10,8,-.38f,1,true);
  Isle(new V(-18,13,-109),14,9,.78f,2,true);
  Isle(new V(48,30,-128),4,5,0,0,false);
  Batch("南溟 · 双汐岛");
  // Keep both keels clear of the real south wall and the western watchtowers.
  Isle(new V(2,25,77),14.9f,8,PI,2,false,true);
  Isle(new V(-48,25,50),12,9,2.64f,2,false);
  Isle(new V(-83,18,-19),20,14,1.5f,3,false);
  Isle(new V(-62,27,-67),10,12,1.29f,1,false);
  Batch("北天 · 星槎行宫");
 }
 internal void Complete(){
  if(mist&&spray.pts.Count>0)Mesh(spray,"飞瀑与灯雾",root,mist);
 }
}
