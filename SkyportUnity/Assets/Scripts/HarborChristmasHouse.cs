using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 void CreateChristmasHouse(){
  float h=CapitalOrigin.y;Color snow=Hex(0xe4efef),wood=Hex(0x906344),beam=Hex(0x624333),plaster=Hex(0x492d22),red=Hex(0xb8383d),green=Hex(0x275e43),g=Hex(0xd9ab52),creamStone=Hex(0xffe2b3);
  var root=Node("Christmas hill cottage",parkRoot,houseCenter+V.up*h);
  var hill=new Form();const int n=64,rings=12;
  for(int j=0;j<=rings;j++)for(int i=0;i<n;i++){
   float a=i*2*PI/n,r=6f*j/rings,x=r*Cos(a),z=r*Sin(a);
   hill.Add(new V(x,ParkHill(x+houseCenter.x,z+houseCenter.z)+.02f,z),Color.Lerp(snow,Hex(0xb3c4bf),j/(float)rings*.45f));
  }
  for(int j=1;j<=rings;j++)for(int i=0;i<n;i++){int k=j*n+i,l=j*n+(i+1)%n;hill.Join(k-n,l-n,l,k);}
  hill.Finish("Walkable snowy hill",root,parkSnow);
  var house=Node("Walk-in cottage",root,V.up*HousePlateau);parkInterior=Node("Nearby interior ornaments",house,V.zero);var f=new Form();var roof=new Form();var bulbs=new Form();
  f.Block(new V(0,-.035f,0),new V(6.4f,.1f,5.5f),beam);
  SetUpHearth(house);
  var boards=new Form();
  for(int j=0;j<19;j++)boards.Block(new V(0,.024f,-2.52f+j*.28f),new V(6.13f,.042f,.273f),wood*(.91f+.045f*(j%4)));
  boards.Finish("Oiled floor planks",house,cottageOak);
  foreach(int s in new[]{-1,1})f.Block(new V(-3.14f,1.44f,s*1.82f),new V(.19f,2.88f,1.84f),plaster);
  // Stop the hinge jamb behind the pivot so the inside stile can swing past 90 degrees.
  f.Block(new V(-3.222f,1.45f,-.91f),new V(.156f,2.90f,.16f),beam);
  f.Block(new V(-3.18f,1.45f,.91f),new V(.24f,2.90f,.16f),beam);
  DressCottageEntry(f);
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
  f.Block(new V(2.58f,4.17f,-.67f),new V(.61f,1.81f,.65f),Hex(0x995a50));f.Block(new V(2.58f,5.04f,-.67f),new V(.83f,.18f,.86f),snow);
  DressPorch(f,bulbs,roof);
  roof.Finish("Overlapping snow roof tiles",house,parkSnow);
  // The wreath and hardware move with the leaf, clear of the entrance.
  var door=new Form();
  door.Block(new V(0,1.26f,.82f),new V(.115f,2.51f,1.64f),green);
  for(int i=0;i<7;i++)door.Block(new V(-.06f,1.26f,.12f+i*.231f),new V(.025f,2.43f,.218f),Hex(0x286750));
  foreach(float y in new[]{.16f,1.12f,2.4f})door.Block(new V(-.095f,y,.82f),new V(.06f,.12f,1.63f),beam);
  var fittings=new Form();
  DressHollyLeaf(door,fittings,g);
  var hardware=new Form();
  foreach(int s in new[]{-1,1}){
   hardware.PropPipe(V.zero,V.right*(s*.179f),.046f,.036f,g,14);
   hardware.PropPipe(V.right*(s*.174f),new V(s*.174f,0,-.219f),.032f,.025f,g,14);
   CarEll(hardware,new V(s*.174f,0,-.215f),V.one*.038f,g,12);
  }
  for(int i=0;i<40;i++){
   float a=i*2*PI/40;V p=new(-.161f,1.81f+.36f*Sin(a),.82f+.36f*Cos(a));
   door.RoundProp(p,new V(.068f,.116f,.112f),green*(.8f+.15f*(i%4)),8);
   if(i%3==0)CarEll(door,p+V.left*.071f,V.one*.046f,i%2==0?red:g,10);
  }
  foreach(int s in new[]{-1,1}){
   door.RoundProp(new V(-.311f,2.155f,.82f+s*.117f),new V(.049f,.101f,.134f),red,10,0,Quaternion.Euler(s*-22,0,0));
   door.Block(new V(-.314f,2.018f,.82f+s*.091f),new V(.048f,.278f,.082f),red,Quaternion.Euler(s*-28,0,0));
  }
  door.RoundProp(new V(-.36f,2.14f,.82f),V.one*.061f,g,10);
  cottageDoor=door.Finish("Holly door",house,parkWood);cottageDoor.localPosition=new V(-3.08f,0,-.82f);
  fittings.Finish("Holly door brasswork",cottageDoor,parkMetal);
  cottageHandle=hardware.Finish("Brass lever",cottageDoor,parkMetal);
  cottageHandle.localPosition=new V(0,1.12f,1.46f);
  for(int i=0;i<11;i++){
   float d=5.95f-i*.185f,y=ParkHill(houseCenter.x-d+.08f,houseCenter.z);
   hillStep(f,new V(-d,y-HousePlateau,0),i);
  }
  foreach(float s in new[]{-1,1}){
   V post=new(-3.5f,0,s*1.23f);
   f.PropPipe(post,post+V.up*2.94f,.089f,.085f,beam,12);
   f.Beam(post+V.up*2.3f,post+new V(.36f,2.9f,0),.094f,wood);
   f.Block(post+V.up*1.83f,new V(.31f,.1f,.31f),beam);
   bulbs.Block(post+V.up*2,new V(.237f,.29f,.237f),creamStone);
   f.PropPipe(post+V.up*2.14f,post+V.up*2.3f,.23f,.04f,green,8);
  }
  void hillStep(Form art,V p,int i){
   art.Block(p-V.up*.061f,new V(.204f,.275f,2.06f),Hex(0x78503a)*(1+i%2*.09f));
   foreach(int s in new[]{-1,1})art.Block(p+new V(0,.08f,s*1.06f),new V(.21f,.155f,.166f),snow);
  }
  var outsideFir=new Form();
  foreach(int s in new[]{-1,1}){
   V p=new(s*3.76f,ParkHill(houseCenter.x+s*3.76f,houseCenter.z+3.6f),3.6f);
   FirBranches(outsideFir,p,s<0?1.08f:1.34f,true);
   V bank=new(s*3.48f,ParkHill(houseCenter.x+s*3.48f,houseCenter.z-3.94f),-3.94f);
   FirBranches(outsideFir,bank,s<0?1.41f:1.12f,true);
  }
  outsideFir.Finish("Frosted spruce",root,parkFoliage);
  f.Finish("Cottage timber and plaster",house,parkHouseMat);bulbs.Finish("Eave lanterns",house,parkEmissive);
  BuildWinterRoom();
  CreateCottageFinery(house);
  CreateGiftExpress();
  parkInterior.gameObject.SetActive(false);
 }
 static void DressHollyLeaf(Form leaf,Form metal,Color gold){
  Color oak=Hex(0x895232),edge=Hex(0xb27a46),bronze=Hex(0x805024),dark=Hex(0x392319);
  foreach(int s in new[]{-1,1}){
   float z=.82f+s*.725f;
   leaf.Block(new V(-.089f,1.28f,z),new V(.043f,2.42f,.16f),oak);
   leaf.Block(new V(-.111f,1.28f,.82f+s*.657f),new V(.012f,2.4f,.018f),edge);
   leaf.Block(new V(.064f,1.28f,z),new V(.02f,2.43f,.148f),oak);
   // Two pairs of raised panels. Only the face and four sloping edges are visible.
   foreach(float y in new[]{.64f,1.76f}){
    V p=new(.056f,y,.82f+s*.347f),u=V.up*(y<1?.378f:.54f),v=V.forward*.285f;
    V q=p+V.right*.022f,a=u-V.up*.042f,b=v-V.forward*.042f;
    leaf.Quad(q-a-b,q+a-b,q+a+b,q-a+b,Hex(0x316653));
    leaf.Quad(p-u-v,p+u-v,q+a-b,q-a-b,edge);
    leaf.Quad(p+u-v,p+u+v,q+a+b,q+a-b,edge);
    leaf.Quad(p+u+v,p-u+v,q-a+b,q+a+b,edge);
    leaf.Quad(p-u+v,p-u-v,q-a-b,q-a+b,edge);
   }
   // The escutcheon stays on the leaf while the spindle turns independently.
   V axis=V.right*s,pivot=new(0,1.12f,1.46f);
   float depth=s<0?.127f:.093f;
   V face=pivot+axis*depth;
   metal.Block(pivot+axis*((depth+.054f)*.5f)-V.up*.062f,new V(depth-.054f,.392f,.16f),bronze);
   metal.PropPipe(face-axis*.009f,face+axis*.004f,.099f,.084f,gold,12);
   metal.PropPipe(face+axis*.003f,face+axis*.008f,.064f,.054f,bronze,12);
   V key=face-V.up*.15f;
   metal.PropPipe(key-axis*.002f,key+axis*.005f,.048f,.04f,gold,8);
   metal.PropPipe(key+axis*.004f,key+axis*.008f,.016f,.016f,dark,8);
   metal.Block(key+axis*.006f-V.up*.017f,new V(.005f,.027f,.015f),dark);
   foreach(float y in new[]{-.227f,.111f}){
    V pin=face+V.up*y;
    metal.PropPipe(pin-axis*.002f,pin+axis*.005f,.011f,.008f,gold,6);
   }
  }
  leaf.Block(new V(.066f,1.28f,.82f),new V(.024f,2.36f,.085f),oak);
  foreach(float y in new[]{.16f,1.12f,2.4f})
   leaf.Block(new V(.07f,y,.82f),new V(.034f,.151f,1.51f),oak);
  foreach(float y in new[]{.39f,1.38f,2.17f}){
   V pin=V.up*y;
   metal.PropPipe(pin-V.up*.103f,pin+V.up*.103f,.033f,.033f,bronze,8);
   foreach(int s in new[]{-1,1})
    metal.PropPipe(pin+V.up*(s*.083f),pin+V.up*(s*.106f),.038f,.035f,gold,8);
   metal.Block(pin-V.forward*.007f,new V(.117f,.113f,.021f),bronze);
   metal.Block(pin+new V(.064f,0,.026f),new V(.018f,.092f,.064f),gold);
   metal.Block(pin+new V(.074f,0,.141f),new V(.021f,.096f,.19f),gold);
   foreach(float z in new[]{.078f,.195f})
    metal.PropPipe(pin+new V(.083f,0,z),pin+new V(.09f,0,z),.012f,.009f,bronze,6);
  }
 }
 static void DressCottageEntry(Form wall){
  Color oak=Hex(0x915438),walnut=Hex(0x543022),pine=Hex(0x25534b),trim=Hex(0xc08a53);
  foreach(int s in new[]{-1,1}){
   for(int j=0;j<6;j++)
    wall.Block(new V(-3.034f,1.285f+j*.29f,s*1.79f),new V(.046f,.284f,1.62f),pine*(.94f+.05f*(j%3)));
   for(int j=0;j<3;j++)
    wall.Block(new V(-3.021f,.586f,s*(1.278f+j*.521f)),new V(.063f,.85f,.504f),walnut);
   foreach(float y in new[]{.137f,1.024f,1.121f,2.815f})
    wall.Block(new V(-2.996f,y,s*1.78f),new V(.104f,.083f,1.56f),oak);
   float jamb=s<0?1.024f:.925f;
   wall.Block(new V(-3.001f,1.32f,s*jamb),new V(.129f,2.55f,.18f),walnut);
   wall.Block(new V(-2.931f,1.33f,s*jamb),new V(.026f,2.42f,.105f),oak);
   wall.Block(new V(-2.916f,1.34f,s*(jamb+.034f)),new V(.014f,2.38f,.016f),trim);
   wall.Block(new V(-2.966f,.163f,s*jamb),new V(.148f,.238f,.194f),oak);
  }
  wall.Block(new V(-3.033f,2.632f,0),new V(.183f,.208f,2.284f),walnut);
  wall.Block(new V(-2.941f,2.638f,0),new V(.067f,.109f,2.31f),oak);
  wall.Block(new V(-2.945f,2.719f,0),new V(.113f,.049f,2.39f),trim);
 }
 // Weatherboards, deep window reveals and a projecting verge cast relief even at park distance.
 static void DressPorch(Form timber,Form lights,Form snowdrifts){
  Color dark=Hex(0x46261e),oak=Hex(0x89412b),ivory=Hex(0xf0d29b),ice=Hex(0xd5e6f4),pine=Hex(0x184232),gold=Hex(0xffaa33);
  timber.Block(new V(-3.237f,2.633f,0),new V(.239f,.214f,2.1f),dark);
  timber.Block(new V(-3.354f,2.68f,0),new V(.082f,.067f,2.38f),ivory);
  // A recessed, backlit round window in the attic.
  V hub=new(-3.235f,3.33f,0);
  timber.PropPipe(hub,hub+V.left*.078f,.453f,.429f,dark,36);
  lights.PropPipe(hub+V.left*.075f,hub+V.left*.081f,.357f,.357f,Hex(0xf89732),36);
  CarTube(timber,t=>hub+new V(-.084f,.374f*Sin(t*PI*2),.374f*Cos(t*PI*2)),.033f,ivory,36);
  foreach(V axis in new[]{V.forward,V.up})timber.Beam(hub+V.left*.102f-axis*.37f,hub+V.left*.102f+axis*.37f,.054f,dark);
  for(int j=0;j<12;j++){
   float y=.12f+.24f*j;
   Color board=oak*(.87f+.059f*(j*7%5));
   timber.Block(new V(3.266f,y,0),new V(.066f,.231f,5.52f),board);
   foreach(int s in new[]{-1,1}){
    timber.Block(new V(-3.253f,y,s*1.857f),new V(.071f,.233f,1.783f),board);
    if(j<4||j>9)timber.Block(new V(0,y,s*2.869f),new V(6.36f,.232f,.071f),board);
    else foreach(float x in new[]{-2.796f,0,2.796f})timber.Block(new V(x,y,s*2.869f),new V(x==0?1.375f:.72f,.232f,.071f),board);
   }
  }
  foreach(int s in new[]{-1,1}){
   timber.Block(new V(-3.31f,1.45f,2.72f*s),new V(.21f,2.9f,.186f),dark);
   timber.Block(new V(-3.319f,1.47f,1.01f*s),new V(.122f,2.94f,.177f),dark);
   timber.Block(new V(-3.311f,.217f,s*1.84f),new V(.163f,.164f,1.83f),dark);
   timber.Beam(new V(-3.35f,2.74f,s*1.86f),new V(-3.35f,1.83f,s*2.73f),.118f,dark);
   timber.Beam(new V(-3.646f,4.16f,0),new V(-3.646f,2.63f,3.06f*s),.142f,dark,.177f);
   timber.Beam(new V(-3.723f,4.22f,0),new V(-3.723f,2.69f,3.06f*s),.04f,ivory,.047f);
   for(int k=0;k<13;k++){
    float z=.19f+.227f*k;
    V p=new(-3.665f,4.048f-z*.5f,s*z);
    timber.PropPipe(p,p-V.up*.08f,.019f,.023f,pine,6);
    lights.RoundProp(p-V.up*.104f,new V(.042f,.062f,.042f),k%2==0?gold:Hex(0xff6735),8);
   }
   for(int k=0;k<4;k++){
    V foot=new(-3.5f+.123f*(k<2?-1:1),1.85f,s*1.23f+.123f*(k%2==0?-1:1));
    timber.Beam(foot,foot+V.up*.31f,.025f,dark);
   }
   // Two evergreen swags with clusters of winter berries, tied to the door frame.
   for(int i=0;i<=24;i++){
    float t=i/24f;
    V p=new(-3.415f,2.59f-.39f*Sin(t*PI),s*(1.01f+1.69f*t));
    timber.RoundProp(p,new V(.091f,.105f,.104f),pine*(1+.16f*(i%3)),8);
    for(int k=0;k<4;k++){
     V q=p+new V(-.044f,.089f*Sin(i*2+k*1.56f),.056f*Cos(i*2+k*1.56f));
     timber.PropPipe(q,q+new V(-.075f,.08f*Sin(k*4+i),.127f*s),.052f,.003f,Hex(0x296044)*(1+.2f*(k%2)),6);
    }
    if(i%4==0)CarEll(timber,p+V.left*.135f,V.one*.061f,i%8==0?Hex(0xd81c29):gold,10);
   }
   foreach(float x in new[]{-1.61f,1.61f}){
    foreach(float off in new[]{-.874f,.874f})timber.Block(new V(x+off,1.69f,2.875f*s),new V(.143f,1.66f,.178f),dark);
    timber.Block(new V(x,2.491f,2.913f*s),new V(2.06f,.125f,.182f),dark);
    timber.Block(new V(x,.931f,2.905f*s),new V(2.02f,.133f,.275f),dark);
    snowdrifts.RoundProp(new V(x,1.015f,2.97f*s),new V(.95f,.063f,.137f),ice,10);
   }
   // The handrail follows the same grade as the walkable hill.
   V Step(float d)=>new(-d,ParkHill(houseCenter.x-d+.08f,houseCenter.z)-HousePlateau,s*1.09f);
   V prev=Step(5.95f);
   foreach(float d in new[]{5.95f,5.58f,5.21f,4.84f,4.47f,4.10f,3.6f}){
    V p=Step(d);
    timber.Block(p+V.up*.345f,new V(.108f,.918f,.108f),dark);
    timber.Block(p+V.up*.789f,new V(.158f,.098f,.158f),oak);
    snowdrifts.RoundProp(p+V.up*.85f,new V(.124f,.062f,.123f),ice,8);
    if(p!=prev){
     timber.Beam(prev+V.up*.71f,p+V.up*.71f,.102f,oak);
     timber.Beam(prev+V.up*.276f,p+V.up*.276f,.061f,dark);
    }
    prev=p;
   }
   for(int i=0;i<9;i++){
    V p=new(-3.36f-.058f*Sin(i),.046f,s*(1.28f+.166f*i));
    snowdrifts.RoundProp(p,new V(.32f,.19f+.092f*Sin(i*2),.316f),ice,10,.06f);
   }
  }
 }
 Material cottageOak,cottageCloth,cottageMetal,cottageStone,haloMat;
 Transform cottageDoor,hearthFlames,treeBoughs;
 readonly V treeBase=new(2.03f,0,1.43f);
 void SetUpHearth(Transform house){
  Material Surface(float grain,float gloss,string texture=null){
   var m=new Material(Resources.Load<Shader>("Hearth"));
   if(texture!=null)m.mainTexture=Resources.Load<Texture2D>(texture);
   m.SetVector("_Origin",house.position);m.SetFloat("_Grain",grain);m.SetFloat("_Gilt",gloss);return m;
  }
  cottageOak=Surface(.92f,.06f,"wooden_planks");cottageStone=Surface(.79f,0,"stone_floor");
  cottageCloth=Surface(0,.035f);cottageMetal=Surface(0,.82f);
  haloMat=new Material(Resources.Load<Shader>("Winterlight"));
 }
 static void Bloom(Form f,V p,float r,Color color){
  V U=V.up*r,R=V.forward*r;
  f.Quad(p-R-U,p-R+U,p+R+U,p+R-U,color);
 }
 // Drooping whorls with layered, forked sprays and sunlit tips.
 static void FirBranches(Form f,V origin,float size,bool frost){
  var rng=new System.Random(408);
  float R()=>(float)rng.NextDouble();
  V P(V v)=>origin+v*size;
  f.PropPipe(origin,P(V.up*2.51f),.103f,.018f,Hex(0x583120),12);
  for(int j=0;j<16;j++){
   float y=.42f+.136f*j,r=.989f-j*.057f;
   int count=17-j/2;
   for(int k=0;k<count;k++){
    float a=2*PI*(k+.45f*R())/count+j*2.4f;
    V radial=new(Cos(a),0,Sin(a)),side=new(-Sin(a),0,Cos(a));
    V start=V.up*(y+.12f),tip=V.up*(y-.09f*R())+radial*(r*(.83f+.18f*R()));
    Color c=Color.Lerp(Hex(0x174435),Hex(0x428150),R());
    for(int blade=-3;blade<=3;blade++){
     float u=Abs(blade)/3f;
     V p=V.Lerp(start,tip,.14f+.12f*(3-Abs(blade)));
     V q=V.Lerp(start,tip,1-u*.22f)+side*(blade*(.018f+.033f*r))+V.up*(.09f*R()-.08f*u);
     V w=side*(.024f+.068f*r),peak=V.Lerp(p,q,.63f)+V.up*.063f;
     Color col=frost&&R()<.5f?Hex(0xe6f1f5):c*(.76f+.42f*R());
     int m=f.Add(P(p),c*.35f);
     f.Add(P(peak-w-V.up*.063f),c*.7f);f.Add(P(peak),col);f.Add(P(peak+w-V.up*.063f),c*.65f);f.Add(P(q),col);
     f.Tri(m,m+1,m+2);f.Tri(m,m+2,m+3);f.Tri(m+1,m+4,m+2);f.Tri(m+2,m+4,m+3);
     if(frost&&blade==0&&R()<.7f)
      CarEll(f,P(peak+V.up*.037f),new V(.19f*r+.029f,.069f,.12f*r+.045f)*size,Hex(0xf4fbff),10,Quaternion.Euler(0,-a*Rad2Deg,-13));
     if(!frost)for(int i=0;i<7;i++){
      V b=V.Lerp(peak,q,i/7f);
      V edge=b+side*((i%2==0?1:-1)*(.045f-.004f*i))+radial*.083f+V.up*(.044f*R());
      int l=f.Add(P(b),c*.68f);f.Add(P(b+radial*.044f),col);f.Add(P(edge),col*1.16f);f.Tri(l,l+1,l+2);
     }
    }
   }
  }
 }
 void TrimSpruce(){
  var fir=new Form();var baubles=new Form();var lights=new Form();var bloom=new Form();
  treeBoughs=Node("Norway spruce",parkInterior,treeBase);
  FirBranches(fir,V.zero,1,false);
  V Spiral(float t,float phase=0){
   float a=t*PI*12+phase,r=1.037f-.926f*t;
   return new V(Cos(a)*r,.46f+2*t+.047f*Sin(a*3),Sin(a)*r);
  }
  CarTube(baubles,t=>Spiral(t),.009f,Hex(0xdba148),264,5);
  for(int i=0;i<96;i++){
   V q=Spiral(i/96f);
   CarEll(lights,q,V.one*.023f,Hex(0xffcb66),8);
   Bloom(bloom,q+V.left*.02f,.135f,Hex(0xffad39));
   if(i%2==0){
    V ball=Spiral(i/96f,1.46f)-V.up*.058f;
    float r=.044f+.025f*Abs(Sin(i*3.4f));
    baubles.PropPipe(ball+V.up*(r+.02f),ball*.91f+V.up*(r+.134f+ball.y*.09f),.005f,.004f,Hex(0xb59245),6);
    CarEll(baubles,ball,V.one*r,i%6==0?Hex(0xffcb58):i%6==2?Hex(0xd92330):Hex(0xfff1ce),14);
    baubles.PropPipe(ball+V.up*r,ball+V.up*(r+.024f),.02f,.015f,Hex(0xd5aa4c),8);
   }
  }
  V top=V.up*2.64f;
  CarStar(baubles,top,V.forward,V.up,.265f,Hex(0xffb62b));
  CarStar(baubles,top,V.back,V.up,.265f,Hex(0xffb62b));
  CarStar(lights,top+V.left*.065f,V.forward,V.up,.151f,Hex(0xffcc70));
  Bloom(bloom,top+V.left*.09f,.38f,Hex(0xffb742));
  fir.Finish("Fir sprays",treeBoughs,cottageCloth);
  baubles.Finish("Gold beads and blown glass",treeBoughs,cottageMetal);
  christmasTreeGlow=lights.Finish("Fairy lights",treeBoughs,parkEmissive);
  bloom.Finish("Warm halos",christmasTreeGlow,haloMat);
 }
 void BuildWinterRoom(){
  var wood=new Form();var cloth=new Form();var brassArt=new Form();var light=new Form();var halo=new Form();
  Color oak=Hex(0x915438),walnut=Hex(0x543022),pine=Hex(0x25534b),rim=Hex(0xda9a46),wine=Hex(0xac1932),cream=Hex(0xffdda2);
  for(int j=0;j<5;j++){
   float y=3.02f+.19f*j;
   wood.Block(new V(3.016f,y,0),new V(.061f,.193f,4.86f-.76f*j),pine*(.89f+.06f*(j%2)));
  }
  // Interior wall panels, beams and a recessed timber ceiling.
  wood.Block(new V(3.036f,1.49f,0),new V(.044f,2.98f,5.32f),Hex(0x301d15));
  foreach(int s in new[]{-1,1}){
   for(int j=0;j<10;j++){
    float y=.16f+j*.297f;
    if(s==1)wood.Block(new V(3.012f,y,0),new V(.057f,.288f,5.35f),j<4?walnut:pine*(1+.05f*(j%3)));
    foreach(float x in new[]{-2.72f,0,2.72f})wood.Block(new V(x,y,2.613f*s),new V(x==0?1.45f:.76f,.2971f,.052f),oak*(.91f+.04f*(j%3)));
   }
   foreach(float y in new[]{.146f,1.02f,1.12f,2.81f}){
    wood.Block(new V(2.961f,y,0),new V(.131f,.068f,5.3f),oak);
    wood.Block(new V(0,y,s*2.57f),new V(6.02f,.078f,.15f),oak);
   }
   for(int j=0;j<10;j++)wood.Block(new V(-2.8f+j*.618f,.59f,s*2.58f),new V(.58f,.83f,.082f),walnut);
   foreach(float x in new[]{-1.61f,1.61f}){
    wood.Block(new V(x,1.005f,s*2.50f),new V(1.97f,.107f,.32f),walnut);
    foreach(float u in new[]{-.866f,0,.866f})wood.Block(new V(x+u,1.72f,2.59f*s),new V(.095f,1.51f,.128f),walnut);
    foreach(float y in new[]{1.65f,2.4f})wood.Block(new V(x,y,2.59f*s),new V(1.78f,.084f,.132f),walnut);
    brassArt.PropPipe(new V(x-1.09f,2.58f,2.4f*s),new V(x+1.09f,2.58f,2.4f*s),.021f,.021f,rim,12);
    foreach(float sign in new[]{-1,1}){
     V Pleat(float u,float t){
      float width=.25f+.42f*(1-Sin(t*PI*.86f));
      return new V(x+sign*(1.05f-width*u),2.57f-t*1.79f,(2.395f+.071f*Cos(u*25.13f)-.06f*t)*s);
     }
     for(int j=0;j<12;j++)for(int k=0;k<28;k++){
      float a=k/28f,b=(k+1)/28f,c=j/12f,d=(j+1)/12f;
      cloth.Quad(Pleat(a,c),Pleat(a,d),Pleat(b,d),Pleat(b,c),k==27||j==7?rim:wine*(.72f+.28f*Sin(a*25.13f)));
     }
    }
   }
   wood.Block(new V(0,3.11f,s*1.42f),new V(6.3f,.125f,3.2f),oak,Quaternion.Euler(s*26,0,0));
  }
  for(int j=0;j<5;j++)wood.Block(new V(-2.85f+1.42f*j,2.89f,0),new V(.175f,.188f,5.5f),walnut);
  // Woven diamond carpet with individually fringed ends.
  cloth.Block(new V(.02f,.056f,-.52f),new V(3.23f,.018f,1.78f),Hex(0x81152a));
  for(int s=-1;s<=1;s+=2){
   foreach(float d in new[]{.68f,.807f})cloth.Block(new V(.02f,.069f,-.52f+s*d),new V(3.08f,.009f,.023f),cream);
   for(int k=0;k<43;k++)cloth.Block(new V(.02f+s*1.64f,.06f,k*.04f-1.36f),new V(.108f,.011f,.017f),cream);
  }
  for(int i=-4;i<=4;i++)for(int j=-2;j<=2;j++){
   V p=new(i*.337f,.075f,j*.264f-.52f);
   for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)cloth.Beam(p+V.right*(.147f*s),p+V.forward*(.115f*k),.014f,(i+j)%2==0?rim:cream);
  }
  BuildHearth(wood,cloth,brassArt,light,halo);
  TrimSpruce();
  wood.Finish("Panelled winter room",parkInterior,cottageOak);
  cloth.Finish("Velvet drapery and woven carpet",parkInterior,cottageCloth);
  brassArt.Finish("Brass inlays",parkInterior,cottageMetal);
  light.Finish("Flame tips",parkInterior,parkEmissive);
  halo.Finish("Soft pools of light",parkInterior,haloMat);
 }
 void BuildHearth(Form wood,Form cloth,Form metal,Form light,Form bloom){
  var stone=new Form();
  Color coal=Hex(0x221817),slate=Hex(0x745649),g=Hex(0xecaf53),wax=Hex(0xffedc5),berry=Hex(0xb52128);
  V P(float x,float y,float z)=>new(x,y,z-.67f);
  stone.Block(P(2.51f,.111f,0),new V(.988f,.15f,2.29f),slate);
  stone.Block(P(2.915f,.78f,0),new V(.104f,1.36f,2.08f),coal);
  stone.Block(P(2.678f,1.303f,0),new V(.565f,.325f,2.08f),slate);
  for(int j=0;j<5;j++)foreach(float s in new[]{-1,1}){
   for(int i=0;i<2;i++){
    float width=(j+i)%2==0?.196f:.294f;
    float z=i==0?.544f+width*.5f:1.052f-width*.5f;
    stone.Block(P(2.67f,.283f+j*.195f,s*z),new V(.611f+.02f*Sin(j*6+i),.184f,width),Hex(0xae7255)*(.86f+.2f*Cos(8*i+4*j)));
   }
  }
  // Individual wedge stones surround the curved recess and dark firebox.
  for(int j=0;j<15;j++){
   float a=j*PI/15+.008f,b=(j+1)*PI/15-.008f;
   V A(float t,float r,float depth)=>P(depth,.662f+r*.78f*Sin(t),r*Cos(t));
   float x=j==7?2.265f:2.31f;
   Color c=j==7?Hex(0xe0b57c):Hex(0xd9a276)*(.91f+.085f*Sin(j*4));
   stone.Quad(A(a,.548f,x),A(a,.829f,x),A(b,.829f,x),A(b,.548f,x),c);
   stone.Quad(A(a,.548f,x),A(b,.548f,x),A(b,.548f,2.92f),A(a,.548f,2.92f),slate);
   stone.Quad(A(a,.829f,x),A(b,.829f,x),A(b,.829f,2.65f),A(a,.829f,2.65f),c*.7f);
   stone.Quad(A(a,.548f,x),A(a,.829f,x),A(a,.829f,2.72f),A(a,.548f,2.72f),slate);
  }
  stone.Finish("Sandstone voussoirs",parkInterior,cottageStone);
  for(int j=0;j<3;j++){
   V a=P(2.416f+.045f*j,.254f+.063f*j,-.432f+.051f*j),b=P(2.442f+.024f*j,.311f+.024f*j,.391f);
   if(j==1){a.y+=.082f;b.y-=.062f;}
   wood.PropPipe(a,b,.066f,.061f,Hex(0x351f19),12);
   for(int k=0;k<6;k++){
    float u=.15f*k+.046f*j;
    V o=new(-.057f,.029f*Cos(k*5+j),0);
    light.Beam(V.Lerp(a,b,u)+o,V.Lerp(a,b,u+.073f)+o+V.up*.011f,.009f,Hex(0xff541d));
   }
  }
  for(int i=0;i<7;i++){
   float u=(i-3)*.129f;
   metal.PropPipe(P(2.32f,.185f,u),P(2.34f,.371f,u),.018f,.014f,coal,10);
   CarEll(metal,P(2.34f,.375f,u),V.one*.023f,Hex(0x684027),8);
   CarEll(metal,P(2.295f,.267f,u),V.one*.012f,g,8);
  }
  metal.Beam(P(2.32f,.267f,-.46f),P(2.32f,.267f,.46f),.04f,coal);
  var fire=new Form();
  fire.Quad(P(2.535f,.208f,-.539f),P(2.535f,1.092f,-.539f),P(2.535f,1.092f,.539f),P(2.535f,.208f,.539f),Color.white);
  var flameMat=new Material(haloMat);flameMat.SetFloat("_Fire",1);
  hearthFlames=fire.Finish("Dancing fire",parkInterior,flameMat);
  Bloom(bloom,P(2.23f,.47f,0),.81f,Hex(0xc64917));
  for(int j=0;j<9;j++)Bloom(bloom,P(2.345f,.241f+.019f*Sin(j*12),.098f*(j-4)),.103f,Hex(0xff5d0e));
  for(int i=0;i<3;i++)wood.Block(P(2.57f,1.403f+i*.079f,0),new V(.72f+i*.066f,.082f,2.21f+.097f*i),i==1?Hex(0x603422):Hex(0x95522b));
  // A winding clock above the chimney breast, with actual raised hour divisions.
  V hub=P(2.81f,2.33f,0);
  foreach(float r in new[]{.431f,.395f,.36f,.326f}){
   metal.PropPipe(hub,hub+V.left*(.52f-r),r,r,r>.42f||r<.34f?coal:g,48);
  }
  cloth.PropPipe(hub+V.left*.196f,hub+V.left*.201f,.304f,.304f,Hex(0x241923),48);
  CarTube(metal,t=>hub+new V(-.206f,.235f*Sin(t*2*PI),.235f*Cos(t*2*PI)),.003f,g,48,4);
  for(int i=0;i<60;i++){
   float a=i*PI/30;V d=new(0,Cos(a),Sin(a));bool hour=i%5==0;
   metal.Beam(hub+V.left*.207f+d*(hour?.258f:.29f),hub+V.left*.207f+d*.309f,hour?.018f:.006f,hour?wax:g);
   if(i%15==0)CarEll(metal,hub+V.left*.208f+d*.22f,V.one*.012f,g,8);
  }
  metal.Beam(hub+V.left*.21f,hub+new V(-.21f,.131f,.169f),.022f,g);
  metal.Beam(hub+V.left*.21f,hub+new V(-.21f,.245f,-.112f),.014f,wax);
  CarEll(metal,hub+V.left*.219f,V.one*.035f,g,10);
  for(int j=0;j<4;j++){
   float z=(j<2?-1:1)*(.64f+.21f*(j%2)),y=1.903f+j%2*.129f;
   metal.PropPipe(P(2.54f,1.6f,z),P(2.54f,1.69f,z),.099f,.054f,g,18);
   cloth.PropPipe(P(2.54f,1.68f,z),P(2.54f,y,z),.054f,.054f,wax,18);
   CarEll(light,P(2.54f,y+.065f,z),new V(.024f,.063f,.024f),Hex(0xffac3a),10);
   Bloom(bloom,P(2.5f,y+.065f,z),.26f,Hex(0xffb136));
   var sock=new Form();Color wool=j%2==0?berry:Hex(0x17654b);
   CarTube(sock,t=>CarBezier(V.zero,new V(0,-.29f,0),new V(0,-.41f,-.055f),new V(0,-.39f,.161f),t),.086f,wool,20,12,.07f);
   CarEll(sock,new V(0,-.39f,.154f),new V(.073f,.072f,.071f),wax,14);
   for(int k=0;k<12;k++){
    float a=k*PI/6;
    CarEll(sock,new V(.079f*Sin(a),-.024f,.09f*Cos(a)),V.one*.036f,wax,8);
   }
   CarEll(sock,new V(0,-.022f,0),new V(.104f,.068f,.119f),wax,16);
   CarStar(sock,new V(-.087f,-.184f,.002f),V.forward,V.up,.054f,wax);
   for(int band=0;band<2;band++){
    float bandY=band==0?-.11f:-.26f;
    sock.PropPipe(new V(0,bandY-.008f,-.003f),new V(0,bandY+.008f,-.003f),.086f,.086f,wax,16);
    for(int k=0;k<12;k++){
     float a=k*PI/6;
     CarEll(sock,new V(.084f*Sin(a),bandY+(band==0?-.024f:.024f),.084f*Cos(a)),V.one*.0085f,wax,6);
    }
   }
   for(int k=0;k<5;k++)CarEll(sock,new V(-.057f,-.358f-.018f*k,.015f),new V(.027f,.023f,.045f),wool*.84f,8);
   metal.PropPipe(P(2.08f,1.38f,(j-1.5f)*.545f),P(2.11f,1.52f,(j-1.5f)*.545f),.014f,.014f,g,8);
   Loose(sock,"Stocking",P(2.078f,1.38f,(j-1.5f)*.545f),false,cottageCloth);
  }
  for(int i=0;i<86;i++){
   float a=i/85f;V q=P(2.12f,1.56f-.10f*Sin(a*PI*3),Lerp(-1.15f,1.15f,a));
   for(int j=0;j<5;j++){
    V d=new(-.11f+.05f*Sin(i+j),Cos(i*7+j)*.122f,.138f*Sin(j+4));
    V v=V.Cross(d,V.left).normalized*.031f;
    int m=cloth.Add(q,Hex(0x153728));cloth.Add(q+d*.62f+v,Hex(0x31734a));cloth.Add(q+d,Hex(0x63a052));cloth.Add(q+d*.62f-v,Hex(0x165333));cloth.Join(m,m+1,m+2,m+3);
   }
   if(i%6==0){CarEll(metal,q+V.left*.114f,V.one*.042f,i%12==0?berry:g,12);Bloom(bloom,q+V.left*.164f,.107f,g);}
  }
 }
}
