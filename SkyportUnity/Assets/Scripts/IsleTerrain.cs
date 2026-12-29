using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

internal sealed partial class HarborVista {
 const byte Moor=232;
 void Headland(int id){
  float r=IsleWorld.Radius(id);
  int spokes=64,rings=CeilToInt(r*1.33f);
  int peak=solid.Add(IsleWorld.Point(id,0,0),Paint(ivory,Moor),1);
  for(int j=1;j<=rings;j++){
   float t=(float)j/rings;
   int first=solid.pts.Count;
   for(int i=0;i<spokes;i++){
    float a=i*2*PI/spokes;
    V local=Dir(a)*r*t,p=IsleWorld.Point(id,local.x,local.z);
    // Each approach joins a continuous circular footpath, with shorter lanes
    // across the hilltop. Terrain height at the edge is the bridge datum.
    float lane=Min(Abs(t-.712f)*r,Min(Abs(local.x),Abs(local.z)));
    if(t>.60f)foreach(var link in IsleWorld.links){
     if(id!=link.from&&id!=link.to)continue;
     if(V.Dot(local,link.axis)*(id==link.from?1:-1)>0)lane=Min(lane,Abs(V.Dot(local,link.side)));
    }
    p.y-=SmoothStep(0,1,(t-.88f)/.12f)*1.22f;
    float path=1-SmoothStep(.0f,1,(lane-.68f)/1.04f);
    Color accent=id<4?Hex(0xa7ded7):id<8?Hex(0xf1b979):Hex(0xaeb5d3);
    int k=solid.Add(p,Paint(accent,Moor),path,0);
    int next=first+(i+1)%spokes;
    if(j==1)solid.Tri(peak,k,next);
    else solid.Join(k-spokes,k,next,next-spokes);
   }
  }
 }
 void Island(int id,float depth,float fall=99){
  float r=IsleWorld.Radius(id);
  V c=IsleWorld.Center(id);
  Keel(c-V.up*1.16f,r*1.04f,depth,id);
  Headland(id);
  IsleWorld.Block(id,IsleWorld.Npc(id),.53f);
  IsleWorld.Block(id,IsleWorld.Relic(id),.48f);
  if(fall<90)Cascade(c,r,fall,r*.115f,2.67f);
  if(id%4==0){
   V building=IsleWorld.Point(id,.32f*r,-.31f*r);
   if(id==0){Beacon(building-V.up*.46f,15.2f);IsleWorld.Block(id,building,3.04f);}
   if(id==4){
    Pine(building-V.up*.37f,15.7f,true);IsleWorld.Block(id,building,1.34f);
    Cascade(c,r,-.42f,1.65f,2.67f);
   }
   if(id==8){
    Pavilion(building-V.up*.64f,r*.205f,2);IsleWorld.Block(id,building,3.76f);
    Armillary(c+V.up*r*.54f+V.forward*r*.50f,r*.484f,PI*.5f);
   }
   Avenue(id);
   PierSignal(IsleWorld.Port(id),V.right);
   for(int s=-1;s<=1;s+=2)IsleWorld.Block(id,IsleWorld.Port(id)+V.right*s*2.09f,.29f);
  }
  Settlement(id);
  Batch("空域 · "+IsleWorld.Name(id));
 }
 void PierSignal(V p,V side){
  for(int s=-1;s<=1;s+=2){
   V foot=p+side*s*2.09f-V.up*.57f;
   Rod(foot,foot+V.up*4.9f,.181f,.093f,indigo,Tile,8);
   Rod(foot+V.up*4.72f,foot+V.up*5.63f,.138f,0,gold,Metal);
   Rod(foot+V.up*4.19f,foot+V.up*4.69f,.228f,.172f,seaGlass,Light,8);
   Veil(foot+V.up*4.16f,side,1.53f,.29f,jade);
   Halo(foot+V.up*4.44f,side,.84f,.91f,seaGlass,40);
  }
  Hoop(p+V.up*3.97f,side,V.up,.66f,.041f,gold,Metal,32);
  Orb(p+V.up*3.97f,V.one*.218f,seaGlass,Light);
 }
 void Suspension(IsleWorld.Crossing link){
  int spans=Max(3,CeilToInt(link.length/3.1f)),count=spans*6;
  for(int i=0;i<count;i++){
   V a=link.Deck(i/(float)count),b=link.Deck((i+1f)/count);
   V drop=V.up*.095f;
   solid.Beam(a-drop,b-drop,3.54f,Paint(Color.Lerp(Hex(0x91583c),Hex(0xc6ad80),Rand(.2f,.7f)),Wood),.183f);
   if(i%6!=0)continue;
   for(int s=-1;s<=1;s+=2){
    V edge=link.side*1.77f*s;
    V post=a+edge,next=link.Deck((i+6f)/count)+edge;
    Rod(post-V.up*.47f,post+V.up*1.11f,.10f,.086f,indigo,Tile);
    Rod(post+V.up,post+V.up*1.16f,.13f,.11f,gold,Metal);
    Rod(post+V.up*.93f,next+V.up*.93f,.055f,.055f,cedar,Wood,5);
    Rod(post+V.up*.39f,next+V.up*.39f,.037f,.037f,cedar,Wood,5);
    solid.Beam(post-V.up*.2f,next-V.up*.2f,.215f,Paint(indigo,Tile),.31f);
    if(i%24==0){
     Rod(post+V.up*1.16f,post+V.up*1.6f,.142f,.167f,amber,Light);
     Rod(post+V.up*1.6f,post+V.up*1.74f,.24f,.05f,jade,Tile);
     Veil(post-V.up*.12f,link.axis,.88f,.23f,link.to<4?jade:link.to<8?cedar:indigo);
    }
   }
  }
 }
 internal void BuildNetwork(){
  IsleWorld.Reset();
  Island(0,10.7f,-1.76f);Island(1,6,-2.1f);Island(2,13,-1.46f);Island(3,8);
  Island(4,12,.24f);Island(5,7,-.38f);Island(6,8,.78f);Island(7,6);
  Island(8,8);Island(9,9);Island(10,10);Island(11,10);
  foreach(var link in IsleWorld.links){
   Suspension(link);Batch("索桥 · "+IsleWorld.Name(link.from)+" — "+IsleWorld.Name(link.to));
  }
  PierSignal(IsleWorld.Port(-1),V.forward);Batch("白帆空港 · 乘船处");
 }
}
