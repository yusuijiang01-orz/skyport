using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 void CreateChristmasHouse(){
  float h=CapitalOrigin.y;Color snow=Hex(0xe4efef),wood=Hex(0x906344),beam=Hex(0x624333),plaster=Hex(0xe1ba97),red=Hex(0xb8383d),green=Hex(0x275e43),g=Hex(0xd9ab52),creamStone=Hex(0xffe2b3);
  var root=Node("Christmas hill cottage",parkRoot,houseCenter+V.up*h);
  var hill=new Form();const int n=64,rings=12;
  for(int j=0;j<=rings;j++)for(int i=0;i<n;i++){
   float a=i*2*PI/n,r=6f*j/rings,x=r*Cos(a),z=r*Sin(a);
   hill.Add(new V(x,ParkHill(x+houseCenter.x,z+houseCenter.z)+.02f,z),Color.Lerp(snow,Hex(0xb3c4bf),j/(float)rings*.45f));
  }
  for(int j=1;j<=rings;j++)for(int i=0;i<n;i++){int k=j*n+i,l=j*n+(i+1)%n;hill.Join(k-n,l-n,l,k);}
  hill.Finish("Walkable snowy hill",root,parkSnow);
  var house=Node("Walk-in cottage",root,V.up*HousePlateau);parkInterior=Node("Nearby interior ornaments",house,V.zero);var f=new Form();var decor=new Form();var roof=new Form();var bulbs=new Form();
  f.Block(new V(0,-.035f,0),new V(6.4f,.1f,5.5f),beam);
  for(int j=0;j<19;j++)f.Block(new V(0,.024f,-2.52f+j*.28f),new V(6.13f,.042f,.273f),wood*(.91f+.045f*(j%4)));
  foreach(int s in new[]{-1,1}){f.Block(new V(-3.14f,1.44f,s*1.82f),new V(.19f,2.88f,1.84f),plaster);f.Block(new V(-3.18f,1.45f,s*.91f),new V(.24f,2.90f,.16f),beam);}
  f.Block(new V(-3.14f,2.79f,0),new V(.18f,.35f,1.82f),beam);
  f.Block(new V(3.14f,1.44f,0),new V(.22f,2.88f,5.49f),plaster);
  foreach(int s in new[]{-1,1}){
   f.Block(new V(0,.45f,s*2.74f),new V(6.35f,.90f,.21f),plaster);f.Block(new V(0,2.60f,s*2.74f),new V(6.35f,.56f,.21f),plaster);
   foreach(float x in new[]{-2.79f,0,2.79f})f.Block(new V(x,1.65f,s*2.74f),new V(x==0?1.3f:.76f,1.62f,.21f),plaster);
   foreach(float x in new[]{-1.61f,1.61f}){
    foreach(float d in new[]{-.87f,.87f})f.Block(new V(x+d,1.64f,s*2.72f),new V(.115f,1.65f,.16f),beam);
    foreach(float y in new[]{.90f,1.65f,2.42f})f.Block(new V(x,y,s*2.72f),new V(1.75f,.10f,.20f),beam);
    f.Block(new V(x,1.65f,s*2.72f),new V(.075f,1.5f,.10f),beam);
   }
  }
  foreach(float x in new[]{-3.17f,3.17f})foreach(float z in new[]{-2.77f,2.77f})f.Block(new V(x,1.47f,z),new V(.23f,2.94f,.23f),beam);
  // Gables and individually overlapped snow-covered roof tiles.
  for(int i=0;i<14;i++){float z=-2.6f+i*.4f;float y=4.26f-Abs(z)*.5f;foreach(float x in new[]{-3.14f,3.14f})f.Block(new V(x,(y+2.85f)*.5f,z),new V(.19f,y-2.85f,.39f),wood);}
  foreach(int side in new[]{-1,1}){
   for(int j=0;j<17;j++){float x=-3.46f+j*.432f;for(int i=0;i<9;i++){
    float z=side*(.17f+i*.35f),y=4.26f-Abs(z)*.50f;
    roof.Block(new V(x,y,z),new V(.44f,.10f,.46f),i%3==0?red:Hex(0x983e3d),Quaternion.Euler(side*26,0,0));
    roof.Block(new V(x,y+.092f,z),new V(.436f,.087f,.42f),snow,Quaternion.Euler(side*26,0,0));
   }}
   for(int i=0;i<14;i++)bulbs.RoundProp(new V(-3.37f+i*.51f,2.75f,side*2.91f),V.one*.066f,i%3==0?Hex(0xffad63):creamStone,10);
  }
  roof.Beam(new V(-3.6f,4.29f,0),new V(3.6f,4.29f,0),.22f,snow);
  f.Block(new V(2.15f,3.75f,-1.2f),new V(.61f,2.65f,.65f),Hex(0x995a50));f.Block(new V(2.15f,5.04f,-1.2f),new V(.83f,.18f,.86f),snow);
  roof.Finish("Overlapping snow roof tiles",house,parkSnow);
  // Door placed open inward, aperture remains genuinely walkable.
  var door=new Form();door.Block(new V(0,1.26f,.71f),new V(.14f,2.50f,1.38f),green);for(int i=0;i<5;i++)door.Block(new V(-.075f,1.26f,.15f+i*.28f),new V(.035f,2.40f,.055f),g);door.RoundProp(new V(-.16f,1.20f,1.26f),V.one*.08f,g,14);
  var doorT=door.Finish("Open cottage door",house,parkWood);doorT.localPosition=new V(-3.08f,0,-.77f);doorT.localRotation=Quaternion.Euler(0,-85,0);
  for(int i=0;i<32;i++){float a=i*2*PI/32;f.RoundProp(new V(-3.27f,2.27f+.34f*Sin(a),.34f*Cos(a)),new V(.09f,.13f,.13f),green,12);if(i%3==0)f.RoundProp(new V(-3.35f,2.27f+.34f*Sin(a),.34f*Cos(a)),V.one*.055f,red,12);}
  void Gift(V p,V size,Color c,Color ribbon){
   decor.Block(p+V.up*size.y*.5f,size,c);decor.Block(p+V.up*(size.y+.015f),new V(size.x+.05f,.07f,size.z+.05f),c*1.12f);
   decor.Block(p+V.up*(size.y*.53f),new V(.065f,size.y+.035f,size.z+.018f),ribbon);decor.Block(p+V.up*(size.y*.53f),new V(size.x+.018f,size.y+.035f,.065f),ribbon);
   V bow=p+V.up*(size.y+.085f);foreach(int sign in new[]{-1,1})for(int k=0;k<12;k++){
    float a=k*2*PI/12,b=(k+1)*2*PI/12;
    V Q(float t)=>bow+new V(sign*(.075f+.075f*Cos(t)),.035f*Sin(t),.02f*Sin(t));
    decor.PropPipe(Q(a),Q(b),.021f,.021f,ribbon,8,false);
   }
  }
  V tr=new(2.15f,0,1.47f);var needles=new Form();needles.PropPipe(tr,tr+V.up*2.30f,.10f,.065f,beam,16);
  // Layered evergreen branches, individual bladelets and sparse gold baubles.
  // The silhouette is formed by thousands of small real needle facets instead of glossy cones.
  var random=new System.Random(4179);
  for(int layer=0;layer<11;layer++){
   float yy=.24f+layer*.183f,r=.96f-layer*.077f;
   int arms=layer<6?16:12;
   for(int i=0;i<arms;i++){float a=(i+.5f*(layer%2))*2*PI/arms;
    V radial=new(Cos(a),0,Sin(a)),side=V.Cross(V.up,radial),baseP=tr+V.up*yy;
    V tip=baseP+radial*r+V.up*(.15f+.05f*(float)random.NextDouble());
    needles.PropPipe(baseP,tip,.026f,.006f,Hex(0x5d5034),6);
    for(int j=1;j<8;j++){float t=j/8f;V q=V.Lerp(baseP,tip,t);
     for(int k=0;k<4;k++){float sz=.13f*(1-t*.6f)*(k<2?1.2f:1);
      V dir=radial*.55f+side*(k%2==0?-1:1)*.76f+V.up*(k<2?.28f:-.15f);
      Color c=Color.Lerp(Hex(0x22563c),Hex(0x64864b),(float)random.NextDouble());
      V end=q+dir*sz*1.55f;needles.PropPipe(q,end,.011f,.002f,c,5,false);needles.Quad(q-side*.014f,q+side*.014f,end+side*.004f,end-side*.004f,c);
      needles.Quad(q-V.up*.012f,q+V.up*.012f,end+V.up*.003f,end-V.up*.003f,c*.94f);
     }
    }
    if(i%4==0){V b=tip-V.up*.07f;decor.Beam(tip+V.up*.035f,b,.015f,g);decor.RoundProp(b,V.one*.059f,(i/4+layer)%2==0?red:g,20);bulbs.RoundProp(b+V.up*.06f,V.one*.026f,creamStone,10);}
   }
  }
  needles.Finish("Layered fir tree branches",parkInterior,parkFoliage);
  for(int i=0;i<5;i++){float a=i*2*PI/5;V q=tr+V.up*2.33f;decor.Beam(q,q+new V(Sin(a)*.20f,Cos(a)*.20f,0),.095f,g);}
  for(int i=0;i<8;i++){float a=i*2*PI/8;V q=tr+new V(Cos(a)*.75f,0,Sin(a)*.75f);Gift(q,new V(.33f+.04f*(i%3),.26f+.05f*(i%2),.33f),i%2==0?red:Hex(0x3b8c83),g);}
  // Fireplace with brick joints, wooden mantel, glowing logs, candles and stockings.
  for(int j=0;j<10;j++)for(int i=0;i<6;i++)if(j>=5||i<2||i>3)decor.Block(new V(2.89f,.15f+j*.14f,-1.40f+(i+.5f)*.29f),new V(.34f,.134f,.278f),Hex(0x9c6551)*(1+.04f*((i+j)%4)));
  decor.Block(new V(2.73f,1.57f,-.53f),new V(.62f,.16f,2.0f),wood);
  for(int i=0;i<4;i++){float z=-1.24f+i*.45f;decor.Block(new V(2.54f,1.29f,z),new V(.14f,.30f,.19f),red);decor.RoundProp(new V(2.46f,1.14f,z),new V(.15f,.105f,.10f),red,16);decor.Block(new V(2.54f,1.45f,z),new V(.15f,.075f,.21f),snow);}
  for(int i=0;i<3;i++){float z=-1.12f+i*.50f;decor.PropPipe(new V(2.75f,1.67f,z),new V(2.75f,1.9f,z),.054f,.054f,creamStone,12);bulbs.RoundProp(new V(2.75f,1.93f,z),new V(.035f,.071f,.035f),Hex(0xffad49),12);}
  decor.Beam(new V(2.74f,.18f,-.83f),new V(2.74f,.18f,-.32f),.15f,wood);for(int i=0;i<5;i++){float z=-.92f+i*.145f;bulbs.PropPipe(new V(2.72f,.19f,z),new V(2.69f,.58f+.07f*(i%2),z+.035f),.11f,.012f,Hex(0xff7435),12);bulbs.PropPipe(new V(2.61f,.19f,z),new V(2.62f,.47f,z),.065f,.006f,Hex(0xffdc70),12);}
  // Seating, woven rug, painted cabinet and sculpted seasonal figurines.
  decor.Block(new V(.12f,.29f,-2.08f),new V(2.20f,.46f,.92f),wood);
  for(int i=0;i<3;i++)decor.RoundProp(new V(-.59f+i*.71f,.55f,-2.03f),new V(.36f,.16f,.39f),red,20);
  decor.RoundProp(new V(.12f,.85f,-2.42f),new V(1.1f,.36f,.18f),red,24);
  decor.Block(new V(0,.047f,-.36f),new V(2.62f,.025f,1.55f),red);for(int i=0;i<10;i++)decor.Block(new V(-1.14f+i*.25f,.065f,-.36f),new V(.10f,.012f,1.40f),i%2==0?g:green);
  decor.Block(new V(-1.51f,.57f,2.15f),new V(2.0f,1.12f,.71f),wood);decor.Block(new V(-1.51f,1.17f,2.15f),new V(2.1f,.10f,.80f),beam);
  for(int i=0;i<5;i++){float x=-2.20f+i*.34f;decor.Block(new V(x,.64f,1.78f),new V(.31f,.82f,.08f),wood*1.11f);decor.RoundProp(new V(x,.68f,1.72f),V.one*.055f,g,14);
   if(i<3){decor.PropPipe(new V(x,1.22f,2.07f),new V(x,1.30f,2.07f),.13f,.13f,g,20);}
   else {decor.PropPipe(new V(x,1.22f,2.11f),new V(x,1.50f,2.11f),.11f,.11f,i==3?red:green,16);decor.RoundProp(new V(x,1.57f,2.11f),V.one*.12f,creamStone,20);decor.PropPipe(new V(x,1.62f,2.11f),new V(x,1.77f,2.11f),.13f,.075f,red,16);}
  }
  var toy=new Form();toy.Block(new V(0,.16f,0),new V(.38f,.18f,.70f),red);toy.Block(new V(0,.34f,-.19f),new V(.32f,.24f,.28f),green);toy.PropPipe(new V(0,.21f,.02f),new V(0,.21f,.37f),.13f,.13f,g,20);
  foreach(float x in new[]{-.21f,.21f})foreach(float z in new[]{-.25f,.24f})toy.PropPipe(new V(x-.03f,.10f,z),new V(x+.03f,.10f,z),.08f,.08f,beam,16);
  christmasTrain=toy.Finish("Toy train",parkInterior,parkPaint);christmasTrain.localPosition=new V(-.8f,.04f,.52f);
  for(int i=0;i<40;i++){float a=i*2*PI/40,b=(i+1)*2*PI/40;foreach(float r in new[]{.62f,.78f})decor.Beam(new V(Cos(a)*r,.035f,1.05f+Sin(a)*r),new V(Cos(b)*r,.035f,1.05f+Sin(b)*r),.025f,beam);}
  foreach(int s in new[]{-1,1}){V p=new(s*3.86f,ParkHill(houseCenter.x+s*3.86f,houseCenter.z+3.5f),3.5f);var pineArt=new Form();pineArt.PropPipe(p,p+V.up*2.4f,.12f,.08f,wood,16);
   for(int j=0;j<6;j++){float r=.84f-j*.115f;pineArt.PropPipe(p+V.up*(.30f+j*.36f),p+V.up*(1.10f+j*.36f),r,.02f,green,20);pineArt.PropPipe(p+V.up*(.49f+j*.36f),p+V.up*(1.10f+j*.36f),r*.72f,.02f,snow,20);}pineArt.Finish("Snow pine",root,earth);}
  f.Finish("Cottage timber and plaster",house,parkHouseMat);decor.Finish("Christmas ornaments and furniture",parkInterior,parkPaint);christmasTreeGlow=bulbs.Finish("Christmas warm lights",house,parkEmissive);CreateCottageFinery(house);parkInterior.gameObject.SetActive(false);
 }
}
