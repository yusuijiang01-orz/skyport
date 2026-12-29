using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class HarborVista {
 // The relief map drives both the paths and the medallions set into them.
 // Short inlaid segments follow the incline instead of bridging over the grass.
 void Avenue(int id){
  float r=IsleWorld.Radius(id);
  bool tide=id<4,flower=id>=4&&id<8;
  Color enamel=tide?Hex(0x225164):flower?Hex(0x873d40):Hex(0x384374);
  Color gem=tide?seaGlass:flower?Hex(0xffbf96):Hex(0x9dcaff);
  V FloorAt(float x,float z)=>IsleWorld.Point(id,x,z)+V.up*.031f;
  V Badge(float a,float size)=>FloorAt(Sin(a)*size,Cos(a)*size);
  for(int i=0;i<48;i++){
   float a=i*PI/24,b=(i+1)*PI/24;
   solid.Quad(Badge(a,1.93f),Badge(a,2.14f),Badge(b,2.14f),Badge(b,1.93f),Paint(i%4==0?gold:enamel,Tile));
   if(i%4!=0)continue;
   float radius=flower?1.69f:i%12==0?1.84f:1.18f;
   V tip=Badge(a,radius);
   solid.Quad(Badge(a,.28f),Badge(a-.24f,.74f),tip,Badge(a+.24f,.74f),Paint(i%8==0?enamel:gold,Tile));
  }
  for(int s=-1;s<=1;s+=2){
   V side=s*V.right;
   V p=FloorAt(s*2.11f,r*.12f);
   IsleWorld.Block(id,p,.49f);
   Rod(p-V.up*.24f,p+V.up*.14f,.45f,.39f,Hex(0x717c78),Cliff,8);
   Rod(p+V.up*.12f,p+V.up*.28f,.36f,.32f,enamel,Tile,8);
   Rod(p+V.up*.28f,p+V.up*.33f,.33f,.33f,gold,Metal,8);
   if(tide){
    // Split brass feathers on the channel lights.
    for(int a=-1;a<=1;a+=2){
     V tail=p+V.up*.3f;
     for(int k=1;k<=7;k++){
      float u=k/7f;
      V q=p+V.up*(.30f+1.37f*u)+side*(Sin(u*PI)*a*.31f+u*u*.2f);
      Rod(tail,q,.068f,.063f,gold,Metal,5);tail=q;
     }
    }
    Orb(p+V.up*1.04f,new V(.216f,.35f,.218f),gem,Light);
    Halo(p+V.up*1.04f,V.right,.58f,.82f,gem,61);
    for(int j=0;j<4;j++){
     V rootPoint=p+V.up*1.44f+side*.21f;
     Rod(rootPoint,rootPoint+V.up*(1.19f-j*.156f)+side*(.23f+j*.23f),.088f,.01f,j%2==0?jade:gold,Tile);
    }
   }else if(flower){
    // A pair of trained flowering branches over the road into the courtyard.
    Pine(p+V.up*.27f,4.02f,true);
    for(int j=0;j<5;j++){
     V q=p+new V(Rand(-.57f,.57f),Rand(2.65f,3.24f),Rand(-.66f,.66f));
     Rod(q,q-V.up*.23f,.012f,.014f,cedar,Wood,4);
     Orb(q-V.up*.33f,new V(.1f,.167f,.1f),gem,Light,6);
    }
    for(int j=0;j<93;j++){
     float x=s*Rand(.01f,2.41f),z=Rand(-r*.34f,r*.19f);
     V q=FloorAt(x,z)+V.up*.018f;
     V d=Dir(Rand(0,6.28f))*Rand(.024f,.068f),e=V.Cross(V.up,d)*.58f;
     solid.Quad(q-d,q-e,q+d,q+e,Paint(Color.Lerp(gem,Hex(0xf45691),Rand(.08f,1)),Tile));
    }
   }else{
    Rod(p+V.up*.29f,p+V.up*1.3f,.198f,.118f,enamel,Tile,6);
    Rod(p+V.up*1.18f,p+V.up*1.26f,.225f,.23f,gold,Metal,8);
    V mid=p+V.up*1.94f;
    Hoop(mid,V.right,V.up,.563f,.034f,gold,Metal,28);
    Hoop(mid,V.forward,V.up,.453f,.021f,gold,Metal,24);
    Rod(mid-V.up*.35f,mid,.008f,.22f,gem,Light,5);
    Rod(mid,mid+V.up*.35f,.22f,.008f,gem,Light,5);
    Halo(mid,V.right,.95f,.95f,gem,58);
   }
  }
  // Sparse silk petals or fireflies. One mesh and a vertex phase, no per-frame CPU particles.
  for(int i=0;i<72;i++){
   V center=FloorAt(Rand(-5,5),Rand(-r*.36f,r*.33f));
   V u=Dir(Rand(0,6.28f))*Rand(.013f,.052f),v=V.up*Rand(.018f,.046f);
   float phase=Rand(0,1);
   var color=Paint(flower?Hex(0xffadb9):gem,216);
   int k=solid.Add(center-u,color,phase,0);
   solid.Add(center-v,color,phase,0);solid.Add(center+u,color,phase,0);solid.Add(center+v,color,phase,0);
   solid.Join(k,k+1,k+2,k+3);
  }
 }
}
