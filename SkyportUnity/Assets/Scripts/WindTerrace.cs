using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 const float BalconyZ=-74,LandingRadius=6.35f,RampStart=TurnZ-2.15f,RampEnd=BalconyZ+7.1f,Rise=8.4f;
 static bool OnBalcony(float x,float z){
  float dx=x-TurnX,dz=z-BalconyZ;
  return dx*dx+dz*dz<=LandingRadius*LandingRadius;
 }
 static bool SouthSpur(float x,float z)=>z<TurnZ-HalfLane&&
  (z>=BalconyZ&&Abs(x-TurnX)<=HalfLane||OnBalcony(x,z));
 static float DeckHeight(float z)=>CapitalOrigin.y+Rise*SmoothStep(0,1,(RampStart-z)/(RampStart-RampEnd));
 void BuildSpur(HarborVista art){
  art.Terrace(TurnX,RampStart,BalconyZ,DeckHeight);
 }
}

// The same profile drives the mesh and the player's foot height. The last few
// planks tuck underneath the platform's stone collar to avoid a visible crack.
internal sealed partial class HarborVista {
 internal void QuayLamp(V p,V rail){
  V c=p+V.up*1.29f,along=rail.normalized;
  Rod(c-V.up*.28f,c+V.up*.24f,.143f,.172f,amber,Light,8);
  Rod(c+V.up*.22f,c+V.up*.36f,.244f,.09f,indigo,Tile,8);
  Rod(c+V.up*.21f,c+V.up*.25f,.245f,.247f,gold,Metal,8);
  Rod(c+V.up*.34f,c+V.up*.45f,.078f,.025f,gold,Metal,6);
  for(int j=0;j<4;j++){
   V d=Dir(j*PI*.5f+.39f);
   Rod(c-V.up*.29f+d*.143f,c+V.up*.23f+d*.168f,.014f,.012f,cedar,Tile,4);
  }
  Halo(c,along,.76f,.85f,amber,55);
  Halo(c,V.Cross(V.up,along),.76f,.85f,amber,55);
  V across=V.Cross(V.up,along)*1.98f;
  V q=p+V.up*.014f;
  along*=2.4f;
  spray.Quad(q-along-across,q+along-across,q+along+across,q-along+across,Paint(Hex(0xfab45f),21));
 }
 internal void EndQuayBatch()=>Batch("白帆引航灯");
 void Lantern(V basePoint,V side,float h){
  var hook=basePoint+V.up*h;
  Rod(basePoint-V.up*.36f,hook,.105f,.068f,indigo,Tile,8);
  for(int k=0;k<3;k++){
   V ring=basePoint+V.up*(k==0?.08f:k==1?.91f:h);
   Rod(ring,ring+V.up*.065f,.13f,.13f,gold,Metal,8);
  }
  Rod(hook,hook+side*.61f+V.up*.16f,.06f,.04f,gold,Metal);
  Rod(hook+side*.56f+V.up*.16f,hook+side*.56f-V.up*.17f,.016f,.016f,gold,Metal);
  V p=hook+side*.56f-V.up*.33f;
  Rod(p-V.up*.22f,p+V.up*.22f,.14f,.184f,amber,Light,8);
  for(int k=-1;k<=1;k+=2){
   V q=p+V.up*.21f*k;
   Rod(q,q+V.up*.11f*k,.235f,.093f,indigo,Tile,8);
   Rod(q,q+V.up*.022f*k,.244f,.241f,gold,Metal,8);
  }
  Rod(p-V.up*.30f,p-V.up*.53f,.017f,.049f,cedar,Tile);
  Halo(p,side,.68f,.76f,amber,55);
  Halo(p,V.Cross(V.up,side),.68f,.76f,amber,55);
 }
 void Veil(V top,V side,float h,float w,Color c){
  V outwards=V.Cross(V.up,side);
  for(int i=0;i<=10;i++){
   float u=i*.1f;
   V mid=top-V.up*h*u+outwards*Sin(u*PI*1.66f)*u*.19f+side*u*u*.18f;
   V edge=side*w*(1-.33f*u);
   int j=solid.Add(mid-edge,Paint(c,Silk),0,u);
   solid.Add(mid+edge-V.up*.19f*u,Paint(c,Silk),1,u);
   if(i>0)solid.Join(j-2,j,j+1,j-1);
  }
 }
 void Baluster(V a,V b){
  V l=V.up*.94f;
  solid.Beam(a+l,b+l,.117f,Paint(indigo,Tile));
  solid.Beam(a+l+V.up*.065f,b+l+V.up*.065f,.095f,Paint(gold,Metal),.024f);
  V mid=V.Lerp(a,b,.5f);
  for(int s=0;s<2;s++){
   V x=s==0?a:b;
   Rod(x+V.up*.68f,mid+V.up*.31f,.032f,.028f,gold,Metal,5);
  }
  Rod(mid+V.up*.29f,mid+V.up*.84f,.061f,.018f,indigo,Tile);
  Rod(a+V.up*.24f,b+V.up*.24f,.056f,.056f,indigo,Tile);
 }
 internal void Terrace(float x,float start,float z,System.Func<float,float> elevation){
  const float radius=6.93f,rail=2.15f;
  const int spans=12,steps=spans*8;
  V origin=new V(x,elevation(z),z);
  V Point(float t)=>new V(x,elevation(t),t);
  float end=z+Sqrt(radius*radius-rail*rail);
  V Deck(float i)=>Point(Lerp(start,end,i/steps));
  for(int i=0;i<steps;i++){
   V a=Deck(i),b=Deck(i+1);
   V down=V.down*.115f;
   solid.Beam(a+down,b+down,4.28f,Paint(Color.Lerp(Hex(0x99694b),Hex(0xe5ac79),Rand(0,1)),Wood),.22f);
   for(int s=-1;s<=1;s+=2){
    V side=V.right*s;
    V trim=side*1.76f+V.up*.004f;
    solid.Beam(a+trim,b+trim,.086f,Paint(gold,Metal),.014f);
    if(i%8!=0)continue;
    V from=a+side*rail,to=Deck(i+8)+side*rail;
    Baluster(from,to);
    solid.Beam(from-V.up*.25f,to-V.up*.25f,.26f,Paint(indigo,Tile),.52f);
    Rod(from-V.up*.83f,from+V.up*1.06f,.116f,.103f,indigo,Tile,8);
    Rod(from+V.up*.98f,from+V.up*1.11f,.17f,.16f,gold,Metal,8);
    if(i%24==8){
     Lantern(from,side,3.2f);
     Veil(from+side*.5f+V.up*1.98f,side,1.33f,.21f,s<0?jade:cedar);
    }
    if(i%24==0){
     Rod(from-V.up*.52f,from-V.up*1.38f,.29f,.052f,gold,Metal,6);
     Orb(from-V.up*1.38f,V.one*.14f,seaGlass,Light);
    }
   }
  }
  // A split fan of suspension cables below the walkable lip.
  foreach(int s in new[]{-1,1}){
   V edge=V.right*rail*s;
   V Tip(int k)=>Deck(8*k)+edge;
   for(int i=0;i<spans;i++){
    V Droop(int k)=>Tip(k)-V.up*(.58f+1.91f*Sin(k*PI/spans));
    Rod(Droop(i),Droop(i+1),.079f,.079f,indigo,Tile,6);
    Rod(Tip(i),Droop(i),.031f,.038f,gold,Metal,6);
   }
  }
  // The circular deck is intentionally outside the upper edge of the ramp.
  Keel(origin-V.up*.88f,6.51f,6.46f);
  Rod(origin-V.up*1.09f,origin-V.up*.33f,radius*.86f,radius+.076f,indigo,Tile,60);
  Rod(origin-V.up*.35f,origin-V.up*.27f,radius+.12f,radius+.16f,gold,Metal,60);
  Rod(origin-V.up*.27f,origin,radius+.09f,radius+.09f,Hex(0x9e9487),Cliff,60);
  // Wind rose with alternating polished metal and dark enamel lozenges.
  V palm=origin+V.up*.012f;
  for(int j=0;j<24;j++){
   float angle=PI*j/12;V d=Dir(angle),side=V.Cross(V.up,d);
   float r=j%6==0?5.7f:j%3==0?4.7f:3.4f;
   V a=palm+d*.96f,b=palm+d*2.08f-side*.25f,c=palm+d*r,e=palm+d*2.08f+side*.25f;
   solid.Quad(a,b,c,e,Paint(indigo,Tile));
   solid.Quad(a+V.up*.008f,b+V.up*.008f,c+V.up*.008f,V.Lerp(a,c,.5f)+V.up*.008f,Paint(gold,Metal));
  }
  foreach(float r in new[]{.78f,.93f,3.74f,5.9f,6.12f})
   Hoop(origin+V.up*.014f,V.right,V.forward,r,.022f,gold,Metal,96);
  const int arc=36;
  float gap=Asin(rail/radius);
  V Rim(int j)=>Dir(Lerp(gap,PI*2-gap,(float)j/arc));
  for(int i=0;i<=arc;i++){
   V side=Rim(i),a=origin+side*radius;
   var walk=IsleWorld.links[0];
   bool south=V.Dot(side,walk.axis)>.9f;
   if(south&&Abs(V.Dot(side,walk.side))*radius<1.74f)continue;
   if(i<arc&&(!south||V.Dot(Rim(i+1),walk.axis)<.96f))Baluster(a,origin+Rim(i+1)*radius);
   Rod(a-V.up*.46f,a+V.up*1.07f,.103f,.086f,indigo,Tile,8);
   Rod(a+V.up,a+V.up*1.12f,.146f,.155f,gold,Metal,8);
   if(i%6==0&&i!=18)Lantern(a,side,2.87f);
   if(i==6||i==29){
    Pine(a+side*.32f-V.up*.41f,5.69f,true);
    Orb(a-V.up*.21f,new V(.86f,.82f,.89f),Hex(0x538563),Cliff);
   }
  }
  // The narrow deck covers the chord left between the inscribed polygon and the planks.
  solid.Block(new V(x,origin.y-.141f,end-.33f),new V(4.28f,.26f,.76f),Paint(indigo,Tile));
  Batch("登云栈道 · 听风台");
 }
}
