using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 Transform teaJunk,windJunk;
 // Two closed traffic circuits with tangent headings. No transforms are integrated
 // frame-by-frame, so the ships resume their own routes correctly after a save/load.
 void HarborTraffic(){
  if(!vistaRoot||!vistaRoot.gameObject.activeSelf||CapitalExploring)return;
  float a=time*.041f+1.34f,b=time*.063f-.39f;
  V sea=new V(36+Cos(a)*28,2.68f+.08f*Sin(time*1.31f),-98+Sin(a)*4);
  V wind=new V(83+Cos(b)*10,10.55f+.44f*Sin(time*.66f),-52+Sin(b)*29);
  teaJunk.SetPositionAndRotation(sea,Quaternion.LookRotation(new V(-28*Sin(a),0,4*Cos(a)))*Quaternion.Euler(1.1f*Sin(time),0,2*Cos(time*.83f)));
  windJunk.SetPositionAndRotation(wind,Quaternion.LookRotation(new V(-10*Sin(b),0,29*Cos(b)))*Quaternion.Euler(0,0,4*Sin(time*.82f)));
 }
}

internal sealed partial class HarborVista {
 // Both hulls are lofted from transverse frames, with split bamboo battens and
 // individually bowed panels. The sky courier carries outriggers and a keel lamp.
 internal Transform Junk(bool flying){
  V Frame(float u,int j){
   float beam=(1.42f-.148f*j)*(1-.969f*Pow(Abs(u),2.1f));
   return new V(beam,1.19f+u*u*.89f-.45f*j,u*(5.34f-j*.4f));
  }
  for(int k=0;k<14;k++){
   float a=k/7f-1,b=(k+1)/7f-1;
   V left=new V(-1,1,1);
   for(int s=-1;s<=1;s+=2){
    V Knot(float u,int j)=>s==1?Frame(u,j):V.Scale(Frame(u,j),left);
    for(int j=0;j<4;j++)
     solid.Quad(Knot(a,j),Knot(a,j+1),Knot(b,j+1),Knot(b,j),Paint(j==1?cedar:indigo,j==1?Wood:Tile));
    Rod(Knot(a,0),Knot(b,0),.08f,.08f,gold,Metal,4);
    if(k%3==0)Orb(Knot(a,1),V.one*.103f,amber,Light,6);
   }
   V l=Frame(a,0),r=Frame(b,0);
   solid.Quad(l,r,V.Scale(r,left),V.Scale(l,left),Paint(cedar,Wood));
   l=Frame(a,4);r=Frame(b,4);
   solid.Quad(l,r,V.Scale(r,left),V.Scale(l,left),Paint(indigo,Tile));
  }
  for(int i=0;i<2;i++){
   float h=i==0?7.15f:5.13f;
   V foot=new V(0,1.21f,i==0?.5f:-2.74f),high=foot+V.up*h;
   Rod(foot,high,.113f,.047f,cedar);
   Rod(high,Frame(i==0?1:-1,0),.024f,.024f,cedar,Tile,4);
   Orb(high,V.one*.132f,amber,Light,6);
   Veil(high+V.up*.04f,V.forward,.43f,.48f,cedar);
   V axis=new V(.78f,0,.626f);
   V Sail(float u,float v){
    float taper=1-.48f*Pow(v,3);
    return foot+V.up*(h*(.09f+.82f*v)+u*.54f)+axis*(h*.34f*u*taper)+V.forward*(.7f*(1-u*u));
   }
   for(int j=0;j<6;j++){
    float v=j/6f;
    for(int k=0;k<6;k++){
     float u=k/3f-1;
     V l=Sail(u,v),r=Sail(u+1/3f,v);
     solid.Quad(l,Sail(u,v+1/6f),Sail(u+1/3f,v+1/6f),r,Paint(k==0||j==5?gold:flying?jade:Hex(0xba492b),Tile));
     Rod(l,r,.023f,.023f,indigo,Tile,4);
    }
   }
  }
  if(flying){
   for(int s=-1;s<=1;s+=2){
    V spur=new V(4.61f*s,2.12f,-1.9f);
    for(int j=0;j<4;j++){
     V tip=spur+new V(-j*.53f*s,-j*.16f,-j*.59f);
     V basePoint=new V(s,.69f,2.62f-j*.89f);
     solid.Quad(basePoint,basePoint-V.forward*1.19f,tip-V.forward*.8f,tip,Paint(ivory,Tile));
     Rod(basePoint,tip,.103f,.029f,gold,Metal,5);
    }
   }
   Orb(V.down*.55f,new V(.48f,.73f,1.3f),seaGlass,Light);
  }
  return Batch(flying?"归云信使":"运茶船");
 }
}
