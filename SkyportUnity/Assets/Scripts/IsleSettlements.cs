using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// All dimensions here use world metres. Workshops and their navigation footprints
// share the same origins. Leave both axial paths and the promenade free of trunks.
internal sealed partial class HarborVista {
 const byte Blade=27,Plaster=183,Glaze=196,RoofTile=208,Canal=226,Paper=238;
 static readonly Color inkWood=Hex(0x472927),chalk=Hex(0xefd9b4),basalt=Hex(0x59606a),brass=Hex(0xce9851);
 static readonly int[] garment={0x487ea1,0x588884,0xc55345,0x398984,0xbb5968,0x6996ae,0x367782,0x85a4be,0x626198,0xb3537b,0xb77440,0x69738e};
 static readonly int SealPower=Shader.PropertyToID("_SealPower");
 sealed class Workshop {
  public Transform details,rotor,seal,hat;
  public Renderer jewel;
  public bool lit;
  public V post,axis;
  public float rate,amplitude;
 }
 sealed class IslandActor {
  public int home=-1;
  public Transform body,head;
  public CapitalImportedActor actor;
  public Material tunic,hair;
 }
 // Each new vista starts with fresh references, including domain-reload-free play mode.
 static Workshop[] shops;
 static IslandActor[] islanders;
 static Transform villageRoot;
 Material workshopMaterial,groundContact;
 Form contact;
 int isle;
 float span;
 Color accent,trim;
 Workshop shop=>shops[isle];
 V Site(float u,float v)=>IsleWorld.Point(isle,span*u,span*v);
 static V Up(float h)=>V.up*h;
 static bool Woman(int i)=>i==2||i==4||i==6||i==7||i==9||i==11;

 // Only two skeletons are needed. Reuse each one when the player reaches another
 // island. The source FBX, artwork and native Idle/Talk clips are the harbor's.
 static IslandActor Resident(int sex){
  var actor=new IslandActor();
  actor.body=Node("群岛居民",villageRoot,V.zero);
  if(CapitalImportedActor.TryCreate(actor.body,sex,out actor.actor)){
   actor.actor.UseHarborLighting(true);
   foreach(var part in actor.actor.GetComponentsInChildren<SkinnedMeshRenderer>()){
    foreach(var m in part.sharedMaterials)if(m){
     if(m.name=="Capital NPC Peasant")actor.tunic=m;
     if(m.name.StartsWith("Capital NPC Hair",System.StringComparison.Ordinal))actor.hair=m;
    }
   }
   foreach(var joint in actor.actor.GetComponentsInChildren<Transform>()){
    if(joint.name=="head"&&joint.position.y>1.05f&&joint.position.y<2.1f){actor.head=joint;break;}
   }
  }else{
   // Keep the interaction legible even if an artist's replacement FBX lacks clips.
   var f=new Form();
   f.Pipe(Up(.14f),Up(.89f),.32f,.19f,Paint(indigo,Tile),12);
   f.Pipe(Up(.76f),Up(1.31f),.21f,.24f,Paint(jade,Tile),12);
   f.Pipe(Up(.87f),Up(.98f),.23f,.225f,Paint(gold,Metal),12);
   f.RoundProp(Up(1.51f),new V(.17f,.222f,.17f),Paint(Hex(0xe8ae86),Tile));
   f.RoundProp(new V(0,1.64f,-.035f),new V(.195f,.156f,.205f),Paint(inkWood,Wood));
   for(int s=-1;s<=1;s+=2){
    f.Pipe(new V(s*.21f,1.26f,0),new V(s*.29f,.94f,.15f),.095f,.13f,Paint(jade,Tile));
    f.RoundProp(new V(s*.12f,.09f,.055f),new V(.115f,.12f,.18f),Paint(indigo,Tile));
    f.RoundProp(new V(s*.065f,1.525f,.159f),V.one*.02f,Paint(inkWood,Wood),6);
   }
   Mesh(f,"岛民",actor.body,shops[0].jewel.sharedMaterial);
  }
  return actor;
 }
 static void AssignRole(IslandActor a,int id){
  var w=shops[id];
  if(a.home>=0){
   var old=shops[a.home].hat;
   old.SetParent(villageRoot,false);old.gameObject.SetActive(false);
  }
  a.home=id;a.body.name=IsleWorld.work[id].job+" · "+IsleWorld.work[id].keeper;
  a.body.localPosition=w.post;a.body.localRotation=Quaternion.LookRotation(V.back);
  if(a.actor)a.actor.RestHarborPose();
  if(a.tunic)a.tunic.SetColor("_Tint",Color.Lerp(Hex(garment[id]),Color.white,.25f));
  if(a.hair)a.hair.SetColor("_Tint",id==4||id==10?Hex(0xc6beb8):id%3==0?Hex(0x462c28):Hex(0x262128));
  var hat=w.hat;
  hat.SetParent(a.body,false);hat.localPosition=Up(1.71f);
  hat.localRotation=Quaternion.identity;hat.localScale=V.one;
  if(a.head){
   float top=Clamp(a.head.position.y-a.body.position.y+.175f,1.56f,1.93f);
   hat.localPosition=Up(top);
   hat.SetParent(a.head,true);
  }
  hat.gameObject.SetActive(true);
 }
 internal static void SpeakToIsland(int id){
  if(islanders==null)return;
  foreach(var a in islanders)if(a!=null&&a.home==id&&a.actor)a.actor.Speak();
 }
 internal static void LightSeal(int id,bool lit){
  if(shops==null||(uint)id>=shops.Length)return;
  var w=shops[id];if(w==null||!w.jewel||w.lit==lit)return;
  w.lit=lit;
  var props=new MaterialPropertyBlock();
  props.SetFloat(SealPower,lit?1:0);w.jewel.SetPropertyBlock(props);
 }
 internal static void NearbySettlements(V player,float time){
  if(!villageRoot||!villageRoot.gameObject.activeInHierarchy||shops==null)return;
  int nearest=-1;float best=32*32;
  for(int i=0;i<shops.Length;i++){
   var w=shops[i];if(w==null||!w.details)continue;
   float dist=(player-IsleWorld.Center(i)).sqrMagnitude;
   float limit=IsleWorld.Radius(i)+(w.details.gameObject.activeSelf?34:29);
   bool close=dist<limit*limit;
   if(w.details.gameObject.activeSelf!=close)w.details.gameObject.SetActive(close);
   if(!close)continue;
   if(w.rotor){
    float angle=w.amplitude==0?time*w.rate:w.amplitude*Sin(time*w.rate);
    w.rotor.localRotation=Quaternion.AngleAxis(angle,w.axis);
   }
   w.seal.localRotation=Quaternion.Euler(0,time*(w.lit?38:19),0);
   w.seal.localPosition=IsleWorld.Relic(i)+Up(1.16f+(w.lit?.25f:0)+Sin(time*2+i)*.08f);
   float d=(player-w.post).sqrMagnitude;
   if(d<best){best=d;nearest=i;}
  }
  for(int sex=0;sex<2;sex++){
   bool here=nearest>=0&&Woman(nearest)==(sex==1);
   var a=islanders[sex];
   if(!here){
    if(a!=null&&a.body&&a.body.gameObject.activeSelf)a.body.gameObject.SetActive(false);
    continue;
   }
   if(a==null||!a.body)a=islanders[sex]=Resident(sex);
   if(!a.body.gameObject.activeSelf)a.body.gameObject.SetActive(true);
   if(a.home!=nearest)AssignRole(a,nearest);
   V face=player-shops[nearest].post;face.y=0;
   if(best>22||face.sqrMagnitude<.025f)face=V.back;
   float dt=Min(.1f,Time.deltaTime);
   a.body.rotation=Quaternion.Slerp(a.body.rotation,Quaternion.LookRotation(face),1-Exp(-dt*6));
   if(a.actor)a.actor.SetMotion(false,dt);
  }
 }
 void Base(V p,float x,float y,float z,Color c,byte kind=Wood){
  solid.Block(p,new V(x,y,z),Paint(c,kind));
 }
 void Pin(V a,V b,float w,Color c,byte kind=Wood)=>solid.Beam(a,b,w,Paint(c,kind));
 void Rim(V p,float radius,float thick,Color c,byte tag=Metal,int n=16){
  Rod(p,p+Up(thick),radius,radius,c,tag,n);
 }
 void Shade(V p,float x,float z){
  // Conform the contact patch to the actual sky-island height surface.
  V center=IsleWorld.Center(isle);
  const int n=6;
  for(int j=0;j<=n;j++)for(int i=0;i<=n;i++){
   float u=(float)i/n,v=(float)j/n;
   V q=IsleWorld.Point(isle,p.x-center.x+(2*u-1)*x,p.z-center.z+(2*v-1)*z);
   int k=contact.Add(q+Up(.027f),Color.white,u,v);
   if(i>0&&j>0)contact.Join(k-n-2,k-1,k,k-n-1);
  }
 }
 void Foot(V p,float radius){
  IsleWorld.Block(isle,p,radius);
  Shade(p,radius*1.7f,radius*1.55f);
 }
 Transform MovingPart(string name,V where,Form surrounding,V axis,float speed,float amplitude=0){
  var node=Mesh(solid,name,shop.details,workshopMaterial);
  node.localPosition=where;solid=surrounding;
  shop.axis=axis;shop.rate=speed;shop.amplitude=amplitude;
  return shop.rotor=node;
 }

 // Hipped and gabled roofs. Every slope has a raised rib, a curved fascia and
 // clinker courses. Keep texture coordinates continuous through all four hips.
 void Eaves(V p,float width,float depth,float height){
  for(int face=0;face<4;face++){
   V d=Dir(face*PI*.5f),side=V.Cross(V.up,d);
   bool end=face%2!=0;
   float run=end?width:depth,half=end?depth:width;
   float ridge=width*.49f;
   V Roof(float u,float v){
    float kick=u*u*u*u*v*v;
    V high=p+Up(height)+(end?d:side*u)*ridge;
    V lip=p+d*run+side*half*u;
    return V.Lerp(high,lip,v)+Up(height*(.35f*kick-.84f*v*(1-v)));
   }
   for(int j=0;j<=5;j++)for(int i=0;i<=12;i++){
    float u=i/6f-1,v=j*.2f;
    int k=solid.Add(Roof(u,v),Paint(Color.Lerp(indigo,trim,v*.8f),RoofTile),i*half*.36f,v*depth*2.8f);
    if(i>0&&j>0)solid.Join(k-14,k-1,k,k-13);
    if(j==5&&i>0){
     V a=Roof(u-1f/6,1),b=Roof(u,1);
     solid.Quad(a,b,b-Up(.17f),a-Up(.17f),Paint(cedar,Wood));
     Rod(a,b,.046f,.046f,brass,Metal,4);
    }
    if(i==0&&j>0)Rod(Roof(u,v-.2f),Roof(u,v),.085f,.083f,brass,Metal,6);
   }
   V tip=Roof(-1,1),edge=(d-side).normalized;
   Rod(tip,tip+edge*.27f+Up(.31f),.125f,.021f,gold,Metal);
   Rod(tip,tip-Up(.42f),.017f,.013f,gold,Metal,4);
   Rod(tip-Up(.42f),tip-Up(.54f),.049f,.115f,gold,Metal,8);
   Rod(tip-Up(.48f),tip-Up(.69f),.02f,.037f,accent,Glaze,5);
  }
  V peak=p+Up(height),reach=V.right*width*.51f;
  Rod(peak-reach,peak+reach,.12f,.12f,gold,Metal,8);
  for(int s=-1;s<=1;s+=2){
   V a=peak+reach*s;
   Rod(a,a+new V(s*.22f,.41f,0),.15f,.018f,gold,Metal);
   Orb(a+Up(.22f),V.one*.12f,seaGlass,Light,6);
  }
 }
 void Globe(V p,float r){
  Rod(p+Up(r*1.45f),p+Up(r*2.25f),.018f,.018f,inkWood,Wood,4);
  Orb(p,new V(r,r*1.64f,r),amber,Light,10);
  for(int s=-1;s<=1;s+=2)Rim(p+Up(r*s*1.21f-.04f),r*.81f,.08f,brass);
  Rod(p-Up(r*1.34f),p-Up(r*2.44f),.022f,.056f,cedar,Glaze,5);
  Halo(p,V.right,r*4.8f,r*4.8f,amber,60);
  Halo(p,V.forward,r*4.8f,r*4.8f,amber,60);
 }
 void Hall(V origin,float half,int floors,bool open){
  float z=half*.76f;
  Foot(origin,half*.91f);
  for(int s=-1;s<=1;s+=2)IsleWorld.Block(isle,origin+V.right*(s*half*.59f),half*.69f);
  V p=origin+Up(.45f);
  Base(p-Up(.78f),2*half,1.54f,z*2,basalt,Cliff);
  Base(p-Up(.14f),2*half+.18f,.29f,z*2+.19f,chalk,Cliff);
  Base(p-Up(.018f),2*half+.23f,.09f,z*2+.23f,inkWood);
  for(int level=0;level<floors;level++){
   float h=level==0?2.89f:2.39f;
   if(!open){
    Base(p+Up(h*.51f),half*1.68f,h,z*1.58f,chalk,Plaster);
    for(int j=0;j<4;j++){
     V d=Dir(j*PI*.5f),t=V.Cross(V.up,d);
     float a=j%2==0?half*.84f:z*.79f;
     V front=p+d*((j%2==0?z*.79f:half*.84f)+.018f);
     void Panel(float left,float right,float bottom,float top,Color c,byte tag,float offset=0){
      V u=front+t*(left*a)+d*offset,v=front+t*(right*a)+d*offset;
      solid.Quad(u+Up(bottom),u+Up(top),v+Up(top),v+Up(bottom),Paint(c,tag));
     }
     Panel(-1,1,0,.48f,inkWood,Wood);
     Panel(-1,1,h-.47f,h,inkWood,Wood);
     for(int s=-1;s<=1;s+=2){
      Panel(.37f*s,.91f*s,.63f,h-.62f,inkWood,Wood,.02f);
      Panel(.41f*s,.87f*s,.71f,h-.71f,amber,Paper,.031f);
      V post=front+t*(s*a*.31f);
      Pin(post,post+Up(h),.11f,cedar);
      Panel(.02f*s,.29f*s,.01f,h-.48f,cedar,Wood,.021f);
      Panel(.044f*s,.261f*s,.85f,h-.65f,accent,Paper,.035f);
      if(j==2){
       Orb(front+t*(s*.10f)+d*.081f+Up(.87f),V.one*.049f,gold,Metal,6);
       Veil(front+t*(s*a*.72f)+d*.19f+Up(h-.22f),t,.66f,.24f,accent);
      }
     }
     Pin(front-t*a+Up(.53f),front+t*a+Up(.53f),.094f,cedar);
    }
   }
   for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
    V q=p+new V(s*half*.94f,0,k*z*.94f);
    Rod(q,q+Up(h+.23f),.139f,.105f,cedar,Wood,8);
    Rim(q,.19f,.28f,basalt,Cliff,8);
    Rim(q+Up(.28f),.164f,.063f,brass,Metal,8);
    Base(q+Up(h-.08f),.41f,.27f,.31f,inkWood);
    Base(q+Up(h+.086f),.57f,.092f,.45f,gold,Metal);
    Pin(q+Up(h-.64f),q+new V(-s*.52f,h,0),.08f,inkWood);
    if(k<0)Globe(q+new V(-s*.33f,h-.63f,-.22f),.204f);
   }
   Base(p+Up(h+.015f),2*half+.24f,.22f,2*z+.27f,inkWood);
   Eaves(p+Up(h+.14f),half+.64f,z+.65f,half*.50f+.54f);
   p+=Up(h+.93f);half*=.77f;z*=.77f;
  }
 }
 void Hat(){
  var scene=solid;solid=new Form();
  if(isle==1||isle==3||isle==5||isle==6||isle==10){
   Rod(Up(-.015f),Up(.183f),.359f,.074f,Hex(0xc99a58),Wood,16);
   Rim(Up(-.023f),.36f,.024f,accent,Glaze);
   Rim(Up(.119f),.18f,.033f,accent,Glaze);
   for(int i=0;i<12;i++)Rod(Dir(i*PI/6)*.36f,Up(.204f),.009f,.004f,brass,Metal,4);
  }else if(isle==0||isle==8){
   Rod(Up(-.05f),Up(.17f),.18f,.146f,indigo,Glaze,12);
   Rim(Up(.016f),.181f,.041f,brass);
   Orb(Up(.178f),V.one*.058f,isle==0?amber:seaGlass,Light,8);
   if(isle==8)Base(Up(.157f),.43f,.033f,.42f,inkWood);
  }else{
   V bun=new V(.107f,.062f,-.084f);
   Orb(bun,new V(.115f,.118f,.107f),isle==4?Hex(0xc6beb8):inkWood,Glaze,10);
   Rod(bun+new V(-.145f,-.068f,0),bun+new V(.16f,.085f,0),.009f,.018f,brass,Metal);
   for(int i=0;i<5;i++){
    float a=i*2*PI/5;
    Orb(bun+new V(.108f+.043f*Cos(a),.053f+.043f*Sin(a),.087f),V.one*.036f,accent,Glaze,6);
   }
   Orb(bun+new V(.108f,.053f,.113f),V.one*.027f,gold,Metal,6);
  }
  shop.hat=Mesh(solid,"冠饰",villageRoot,workshopMaterial);
  shop.hat.gameObject.SetActive(false);
  solid=scene;
 }
 void Insignia(){
  V p=IsleWorld.Relic(isle);
  Shade(p,.98f,.92f);
  Rod(p-Up(.32f),p+Up(.17f),.48f,.43f,basalt,Cliff,8);
  Rim(p+Up(.16f),.448f,.054f,brass,Metal,8);
  Rod(p+Up(.21f),p+Up(.56f),.31f,.23f,indigo,Glaze,8);
  Rim(p+Up(.54f),.294f,.075f,brass,Metal,8);
  Rim(p+Up(.6f),.23f,.05f,seaGlass,Light,8);
  // Gilded petals around the base leave the centre clear for the moving gem.
  for(int i=0;i<8;i++){
   V d=Dir(i*PI/4);
   Rod(p+Up(.45f)+d*.17f,p+Up(.8f)+d*.42f,.09f,.012f,gold,Metal,5);
  }
  Form scene=solid;solid=new Form();
  int sides=4+isle%4;
  for(int s=-1;s<=1;s+=2)
   Rod(V.zero,Up(.36f*s),.19f,0,isle<4?seaGlass:isle<8?Hex(0xff96a5):Hex(0xa6acff),Light,sides);
  Hoop(V.zero,V.right,V.up,.413f,.024f,brass,Metal,24);
  for(int i=0;i<sides;i++){
   V ray=Quaternion.AngleAxis(i*360f/sides,V.forward)*V.up;
   Rod(ray*.42f,ray*.52f,.046f,.004f,gold,Metal,4);
  }
  shop.seal=Mesh(solid,IsleWorld.work[isle].mark+"印",shop.details,workshopMaterial);
  shop.seal.localPosition=p+Up(1.16f);
  shop.jewel=shop.seal.GetComponent<Renderer>();solid=scene;
  Halo(p+Up(1.21f),V.forward,.9f,.96f,seaGlass,42);
  Halo(p+Up(1.21f),V.right,.9f,.96f,seaGlass,42);
 }

 void Pot(V p,float r,Color body,bool open=true){
  Rod(p-Up(.15f*r),p+Up(r*.89f),r*.61f,r,body,Glaze,12);
  Rod(p+Up(r*.89f),p+Up(r*1.68f),r,r*.51f,body,Glaze,12);
  Rim(p+Up(r*.74f),r*.99f,r*.13f,brass,Metal,12);
  Rim(p+Up(r*1.68f),r*.61f,r*.17f,chalk,Glaze,12);
  Rim(p+Up(r*1.84f),r*.49f,r*.03f,open?inkWood:cedar,Glaze,12);
 }
 void Meadow(V p,float r,int n,Color flower){
  Color grass=isle<4?Hex(0x58a775):isle<8?Hex(0x91b44d):Hex(0x699475);
  V center=IsleWorld.Center(isle);
  for(int i=0;i<n;i++){
   V offset=p-center+Dir(i*2.39996f)*r*Sqrt((i+.37f)/n);
   V q=IsleWorld.Point(isle,offset.x,offset.z)-Up(.064f);
   float h=.34f+.28f*Sin(i*5.8f+isle)+.22f;
   for(int j=0;j<5;j++){
    V d=Dir(i+j*2.4f),side=V.Cross(V.up,d);
    V top=q+Up(h*(.85f-.08f*j))+d*(h*.48f);
    V waist=V.Lerp(q,top,.5f)+Up(.067f)-d*.067f;
    Color c=Paint(Color.Lerp(grass,chalk,.12f*j),Blade);
    int k=solid.Add(q-side*.018f,c,0,0);
    solid.Add(waist-side*.051f,c,0,.47f);solid.Add(top,c,.5f,1);
    solid.Add(waist+side*.051f,c,1,.47f);solid.Add(q+side*.018f,c,1,0);
    solid.Tri(k,k+1,k+3);solid.Tri(k+1,k+2,k+3);solid.Tri(k,k+3,k+4);
   }
   if(i%3!=0)continue;
   V bud=q+Up(h);
   Rod(q,bud,.013f,.008f,grass,Glaze,4);
   for(int j=0;j<5;j++){
    V d=Dir(j*PI*.4f+i),side=V.Cross(V.up,d)*.053f;
    V tip=bud+d*.126f+Up(.069f);
    solid.Quad(bud,tip-side-Up(.046f),tip+d*.022f,tip+side-Up(.046f),Paint(flower,Glaze));
   }
   Orb(bud+Up(.025f),V.one*.042f,amber,Glaze,4);
  }
 }
 void WaterWheel(V p,bool wind){
  Foot(p,1.38f);
  V axle=p+Up(wind?3.64f:1.66f);
  if(wind){
   Rod(p-Up(.51f),axle,.46f,.134f,cedar,Wood,8);
   for(int s=-1;s<=1;s+=2)Rod(p+new V(s*.91f,-.31f,0),axle-Up(1.21f),.12f,.08f,inkWood);
   Rod(axle,axle+Up(1.85f),.082f,.034f,brass,Metal);
   Veil(axle+Up(1.85f),V.right,1.03f,.29f,accent);
  }else{
   Base(p-Up(.21f),2.97f,.89f,1.69f,basalt,Cliff);
   Base(p+Up(.24f),2.77f,.03f,1.45f,jade,Canal);
   for(int s=-1;s<=1;s+=2)Pin(p+new V(s*.82f,.16f,.11f),axle,.16f,inkWood);
  }
  Rod(axle+V.forward*.31f,axle+V.back*.95f,.13f,.12f,brass,Metal);
  Form scene=solid;solid=new Form();
  for(int j=0;j<(wind?6:12);j++){
   float a=j*PI/(wind?3:6);
   V dir=new V(Cos(a),Sin(a),0),side=new V(-dir.y,dir.x,0);
   V tip=dir*(wind?1.7f:1.29f);
   Pin(V.zero,tip,.082f,cedar);
   if(wind){
    solid.Quad(dir*.42f,tip,tip+side*.55f+V.forward*.18f,dir*.45f+side*.11f,Paint(j%2==0?chalk:accent,Glaze));
    Pin(tip,tip+side*.55f+V.forward*.18f,.046f,brass,Metal);
   }else{
    V edge=V.forward*.23f;
    solid.Quad(tip-edge,tip+edge,tip+edge+dir*.15f,tip-edge+dir*.15f,Paint(brass,Metal));
    Pin(tip-edge,tip+edge,.14f,cedar);
   }
  }
  if(!wind)for(int s=-1;s<=1;s+=2)Hoop(V.forward*(s*.19f),V.right,V.up,1.21f,.081f,inkWood,Wood,24);
  Rod(V.back*.36f,V.forward*.26f,.19f,.15f,brass,Metal,10);
  MovingPart(wind?"测风叶":"汲云轮",axle+V.back*.49f,scene,V.forward,wind?-69:17);
 }
 void Racks(V p,int kind){
  // 0 navigation signals, 1 drying mail, 2 fishing nets, 3 silk warp.
  float width=Min(span*.106f,2.15f);
  Foot(p,width+.2f);
  V cross=p+Up(2.42f),x=V.right*width;
  for(int s=-1;s<=1;s+=2){
   V q=p+s*x;
   Rod(q-Up(.53f),q+Up(2.74f),.092f,.061f,cedar);
   Rim(q+Up(2.5f),.107f,.09f,brass,Metal,8);
   Orb(q+Up(2.77f),V.one*.113f,amber,Light,6);
  }
  Rod(cross-x*1.12f,cross+x*1.12f,.07f,.07f,inkWood);
  if(kind==0||kind==3){
   for(int j=0;j<5;j++){
    V start=cross+x*(j-2)*.395f;
    Veil(start,V.right,kind==0?.67f+.51f*(j%3):1.81f,width*.173f,j%3==0?accent:j%3==1?jade:Hex(0xeac574));
   }
   if(kind==3){
    V beam=p+Up(.74f)+V.back*.76f;
    Rod(beam-x,beam+x,.12f,.12f,inkWood);
    for(int j=-1;j<=1;j+=2)Pin(p+x*j-Up(.18f),beam+x*j,.111f,cedar);
    for(int i=0;i<31;i++){
     V offset=x*(i/15f-1);
     Rod(cross+offset,beam+offset,.012f,.012f,i%6==0?accent:chalk,Glaze,4);
    }
    Rod(beam-x*.43f+Up(.32f),beam+x*.43f+Up(.06f),.064f,.048f,brass,Metal);
   }
   return;
  }
  if(kind==2){
   V Net(int i,int j){
    float t=i/12f;
    return cross+x*(t*2-1)-Up(.51f*Sin(t*PI)+j*.245f)+V.forward*(Sin(j*.5f)*.17f);
   }
   for(int j=0;j<7;j++)for(int i=0;i<=12;i++){
    V point=Net(i,j);
    if(i<12)Rod(point,Net(i+1,j),.013f,.013f,chalk,Glaze,4);
    if(j<6)Rod(point,Net(i,j+1),.011f,.011f,chalk,Glaze,4);
    if(i%3==1&&j==0)Orb(point,new V(.094f,.117f,.088f),cedar,Wood,6);
    if(i%3==1&&j==6){
     Orb(point-Up(.18f),new V(.091f,.217f,.054f),Hex(0x92cfd8),Metal,8);
     Rod(point,point+Up(.12f),.017f,.111f,indigo,Glaze,4);
     Orb(point+new V(.018f,-.26f,-.059f),V.one*.017f,inkWood,Glaze,4);
    }
   }
  }else{
   for(int j=0;j<3;j++){
    V line=cross-Up(.28f+.59f*j);
    Rod(line-x,line+x,.013f,.013f,inkWood,Wood,4);
    for(int i=-2;i<=2;i++){
     V mid=line+x*(i*.35f)-Up(.177f);
     Base(mid,.4f,.311f,.024f,chalk,Plaster);
     V a=mid+new V(-.2f,.155f,-.02f),b=mid+new V(.2f,.155f,-.02f);
     Rod(a,mid,.007f,.007f,inkWood,Wood,4);Rod(b,mid,.007f,.007f,inkWood,Wood,4);
     Orb(mid+V.back*.032f,V.one*.039f,cedar,Glaze,6);
    }
   }
  }
 }
 void Spring(V p,bool salt){
  float r=salt?1.41f:.94f;
  Foot(p,r);
  Rod(p-Up(.52f),p+Up(.33f),r*.86f,r,basalt,Cliff,12);
  Rim(p+Up(.32f),r,.083f,chalk,Cliff,12);
  Rim(p+Up(.41f),r*.9f,.013f,Hex(0x48a7b1),Canal,24);
  if(salt){
   for(int i=-1;i<=1;i++){
    V q=p+new V(i*.57f,.425f,Sin(i*5)*.47f);
    Rod(q,q+Up(i==0?.64f:.36f),i==0?.61f:.39f,.042f,Hex(0xe7f5fa),Plaster,8);
   }
   V handle=p+new V(.89f,.36f,-.43f);
   Pin(handle,handle+new V(-.65f,1.61f,0),.057f,cedar);
   Base(handle,.46f,.14f,.08f,inkWood);
  }else{
   V top=p+Up(1.68f);
   Rod(p+Up(.42f),top,.24f,.084f,Hex(0x487b74),Glaze,8);
   for(int i=0;i<8;i++){
    V d=Dir(i*PI/4),side=V.Cross(V.up,d)*.15f;
    V tip=top+d*.49f+Up(.17f);
    solid.Quad(top,tip-side,tip+d*.17f,tip+side,Paint(jade,Glaze));
    V last=tip;
    for(int j=1;j<7;j++){
     float u=j/6f;
     V next=tip+d*(.27f*u)-Up(1.44f*u*u);
     Rod(last,next,.032f,.013f,seaGlass,Canal,5);last=next;
    }
   }
   Orb(top+Up(.32f),new V(.158f,.218f,.158f),seaGlass,Light,10);
   Halo(top+Up(.32f),V.right,.83f,1,seaGlass,32);
  }
 }
 void SkyReader(V p){
  Foot(p,1.61f);
  V axis=new V(.8f,.6f,0),pivot=p+Up(1.58f);
  for(int i=0;i<3;i++)Rod(p+Dir(i*2*PI/3)*.84f-Up(.34f),pivot,.065f,.108f,inkWood);
  Orb(pivot,V.one*.252f,gold,Metal,8);
  for(int i=0;i<5;i++){
   V q=pivot+axis*((i-2)*.57f);
   float r=.083f+.038f*i;
   Rod(q,q+axis*.57f,r,r,indigo,Glaze,12);
   Rod(q,q+axis*.085f,r+.029f,r+.029f,brass,Metal,12);
  }
  Rod(pivot+axis*1.68f,pivot+axis*1.76f,.24f,.226f,seaGlass,Light,12);
  Hoop(pivot,V.right,V.up,.79f,.033f,gold,Metal,24);
 }
 void Boatyard(V p){
  Foot(p,2.86f);
  V Point(float u,float t,int s){
   float depth=1-u*u;
   return p+new V(u*2.85f,.54f+t*1.18f+u*u*.54f,s*(.083f+.94f*depth*Pow(t,.52f)));
  }
  for(int s=-1;s<=1;s+=2)for(int i=0;i<=12;i++){
   float u=i/6f-1;
   for(int j=0;j<4;j++){
    float a=j*.25f,b=a+.25f;
    V q=Point(u,a,s),end=Point(u,b,s);
    Pin(q,end,.078f,inkWood);
    if(i<12&&(j<2||s==1)){
     solid.Quad(q,end,Point(u+1f/6,b,s),Point(u+1f/6,a,s),Paint(j%2==0?cedar:Hex(0xb1794a),Wood));
    }
   }
   if(i<12)Pin(Point(u,1,s),Point(u+1f/6,1,s),.111f,brass,Metal);
   if(i==3||i==9)Pin(Point(u,.35f,s),p+new V(2.85f*u,-.63f,1.21f*s),.156f,inkWood);
  }
  V top=p+Up(5.95f);
  Rod(p+Up(.39f),top,.136f,.061f,cedar);
  Rod(top-V.right*1.83f,top+V.right*1.79f,.067f,.067f,inkWood);
  Rod(Point(1,1,1),top,.025f,.025f,chalk,Glaze,4);
  Rod(Point(-1,1,1),top,.025f,.025f,chalk,Glaze,4);
  Veil(top+V.right*.93f,V.right,2.46f,.64f,chalk);
 }
 void Bell(V p){
  Form scene=solid;solid=new Form();
  Rod(V.zero,Up(-.43f),.11f,.56f,brass,Metal,16);
  Rod(Up(-.43f),Up(-1.56f),.56f,.65f,Hex(0x426d66),Metal,16);
  Rod(Up(-1.56f),Up(-1.98f),.65f,.89f,brass,Metal,16);
  for(int j=0;j<4;j++)Rim(Up(-.49f-j*.36f),.59f+.03f*j,.072f,brass,Metal);
  for(int i=0;i<12;i++)for(int j=0;j<3;j++)Orb(Dir(i*PI/6)*(.57f+.03f*j)-Up(.64f+.36f*j),V.one*.065f,gold,Metal,6);
  Orb(Up(-2.08f),V.one*.139f,inkWood,Wood,8);
  MovingPart("报时铜钟",p+Up(3.41f),scene,V.forward,1.63f,6.5f);
 }

 void Goods(V p,int count){
  Foot(p,Min(1.21f,span*.109f));
  for(int i=0;i<count;i++){
   V offset=p-IsleWorld.Center(isle)+Dir(i*2.4f)*(.31f+.136f*i);
   V q=IsleWorld.Point(isle,offset.x,offset.z);
   if(isle==0||isle==2||isle==3||isle==10){
    float r=i%2==0?.29f:.344f;
    Base(q+Up(r-.048f),2*r,2*r+.14f,2*r,Hex(0xbe824d));
    for(int s=-1;s<=1;s+=2){
     Base(q+Up(r)+V.right*(r*s*.73f),.044f,r*2+.083f,2*r+.037f,inkWood);
     Base(q+Up(r)+V.forward*(r*s*.73f),2*r+.031f,r*2+.083f,.044f,inkWood);
    }
   }else if(isle==6||isle==4){
    Rod(q-Up(.05f),q+Up(.49f),.216f,.324f,Hex(0xcc955b),Wood,12);
    for(int j=0;j<4;j++)Rim(q+Up(.097f+.13f*j),.258f+.023f*j,.025f,inkWood,Wood,12);
    Rim(q+Up(.49f),.28f,.02f,inkWood,Glaze,12);
    for(int k=0;k<6;k++)Orb(q+Up(.553f)+Dir(k*2.4f)*.16f,new V(.087f,.084f,.128f),isle==6?Hex(0x8abac0):k%2==0?accent:chalk,Glaze,6);
   }else Pot(q,.31f+.038f*(i%3),i%2==0?jade:accent,i%2==0);
  }
 }
 // Keep the trees outside the circular promenade. A gap in the canopy marks
 // each bridge. At a junction the same tree can be rejected by either bridge.
 void Grove(){
  int count=RoundToInt(span*.62f);
  for(int i=0;i<count;i++){
   float a=(i+.28f*Sin(i*6.7f+isle))*2*PI/count+.91f*isle;
   V d=Dir(a),offset=d*(span*.831f);
   if(Min(Abs(offset.x),Abs(offset.z))<2.52f)continue;
   bool crossing=false;
   foreach(var link in IsleWorld.links){
    if(link.from!=isle&&link.to!=isle)continue;
    if(V.Dot(link.axis,offset)*(link.from==isle?1:-1)>0&&Abs(V.Dot(link.side,offset))<3.48f){
     crossing=true;break;
    }
   }
   if(crossing)continue;
   V p=IsleWorld.Point(isle,offset.x,offset.z);
   float h=Min(span*.36f,5.66f)*(1+.27f*Sin(a*4+isle));
   bool blossom=isle==4||isle==7||isle==9||isle==11&&i%2==0;
   if(isle==5||i%3==2){
    // Coastal rocks sit below eye level. Their branches lean toward the sea.
    Orb(p-Up(.28f),new V(1.24f,.72f,.98f),basalt,Cliff,8);
    Crown(p+d*.44f+Up(.46f),1.26f,Hex(0x6ea564));
    if(isle==5&&i%2==0)continue;
   }else{
    Pine(p-Up(.11f),h,blossom);
    if(span>17&&i%3==1)Pine(p+d*.55f+V.Cross(V.up,d)*.85f-Up(.21f),.65f*h,blossom);
   }
   Foot(p,Min(.53f,span*.039f));
  }
 }
 void Festoon(){
  // The high festoon frames the NPC from the port and the bridge. Use two
  // different catenary heights so the wind flags do not overlap the lanterns.
  if(span<14)return;
  float x=Max(2.33f,span*.169f);
  V post=shop.post+V.forward*1.84f;
  float h=4.35f+(isle%3)*.27f;
  for(int s=-1;s<=1;s+=2){
   V p=IsleWorld.Point(isle,s*x,span*.37f+1.84f);
   V top=post+V.right*x*s+Up(h);
   Foot(p,.31f);
   Rod(p-Up(.32f),top,.092f,.061f,inkWood,Wood,8);
   Rim(p,.17f,.34f,basalt,Cliff,8);Rim(p+Up(.34f),.18f,.06f,gold,Metal,8);
   Rod(top,top+Up(.46f),.114f,.009f,gold,Metal);
   var arm=V.right*s*.48f;
   Pin(top-arm,top+arm,.084f,cedar);
   Veil(top+arm-Up(.06f),V.right,1.58f,.29f,accent);
  }
  V Knot(int i){
   float t=i/12f;
   return post+new V(x*(2*t-1),h-.87f*Sin(PI*t),.2f*Sin(PI*t));
  }
  for(int j=0;j<12;j++){
   V a=Knot(j),b=Knot(j+1);
   Rod(a,b,.022f,.022f,inkWood,Wood,4);
   if(j%4==2)Globe(a-Up(.39f),.184f);
   else if(j%2==1)Veil(a,V.right,.58f,.155f,(j+isle)%4<2?jade:cedar);
  }
 }
 void Awning(V p){
  if(span<15)return;
  float width=span*.085f;
  V peak=p+Up(3.41f);
  Foot(p,width+.24f);
  for(int i=-1;i<=1;i+=2){
   V leg=p+V.right*(i*width);
   Rod(leg-Up(.62f),leg+Up(3.74f),.094f,.068f,inkWood);
   Rod(leg+Up(3.65f),leg+Up(4.19f),.116f,.008f,brass,Metal);
   for(int s=-1;s<=1;s+=2){
    V tip=leg+new V(i*.22f,2.61f,s*1.39f);
    Pin(leg+Up(3.46f),tip,.073f,cedar);
    Pin(leg+Up(1.83f),tip,.053f,inkWood);
    if(s>0)Globe(tip-Up(.38f),.156f);
   }
  }
  for(int s=-1;s<=1;s+=2){
   V Fold(float t,float u){
    float x=t*2-1;
    return peak+new V(x*(width+.22f*u),-.8f*u-.28f*Sin(u*PI)-.21f*(1-x*x),1.39f*s*u);
   }
   for(int j=0;j<8;j++){
    float t=j/8f;
    Color fabric=j%2==0?accent:chalk;
    for(int k=0;k<4;k++){
     float u=k*.25f;
     solid.Quad(Fold(t,u),Fold(t+.125f,u),Fold(t+.125f,u+.25f),Fold(t,u+.25f),Paint(fabric,Glaze));
    }
    V a=Fold(t,1),b=Fold(t+.125f,1);
    Rod(a,b,.043f,.043f,brass,Metal,4);
    solid.Quad(a,b,b-Up(.19f),a-Up(.19f),Paint(fabric,Silk));
   }
  }
 }
 void Roadside(){
  if(span<12)return;
  for(int s=-1;s<=1;s+=2){
   // Plant in the bevels of the crossroads, clear of the central paving.
   V p=IsleWorld.Point(isle,s*2.46f,2.43f);
   Meadow(p,.94f,14,isle<4?Hex(0xf9bc51):isle<8?Hex(0xff9aaf):Hex(0xb09de7));
   V q=IsleWorld.Point(isle,s*2.58f,-span*.27f);
   Meadow(q,.95f,14,s<0?chalk:Hex(0xffa565));
   if(span>=18&&isle%4!=0){
    V stone=IsleWorld.Point(isle,s*2.97f,-span*.25f);
    Orb(stone-Up(.21f),new V(.76f,.51f,.62f),Hex(0x7b8275),Cliff,8);
    Shade(stone,.91f,.77f);
    V lamp=IsleWorld.Point(isle,s*2.52f,span*.38f);
    Rod(lamp-Up(.15f),lamp+Up(.68f),.163f,.123f,basalt,Cliff,8);
    Rim(lamp+Up(.65f),.24f,.1f,brass,Metal,8);
    Rod(lamp+Up(.75f),lamp+Up(1.16f),.159f,.17f,amber,Light,8);
    Rod(lamp+Up(1.16f),lamp+Up(1.36f),.27f,.039f,indigo,Glaze,8);
    Foot(lamp,.27f);
    Halo(lamp+Up(.91f),V.right,.72f,.84f,amber,50);
   }
  }
 }
 void PilotLane(){
  // Blue-painted signal masts approach a rope-lined quay. The light sits at
  // shoulder height so it can guide the player even with a fully lowered camera.
  for(int s=-1;s<=1;s+=2){
   V last=V.zero;
   for(int i=0;i<4;i++){
    V p=IsleWorld.Point(isle,s*(2.12f+.17f*Sin(i)),i*1.84f-7.77f);
    Foot(p,.27f);
    Rod(p-Up(.24f),p+Up(.92f),.153f,.121f,inkWood,Wood,8);
    Rim(p+Up(.62f),.159f,.063f,brass,Metal,8);
    Rim(p+Up(.89f),.148f,.087f,brass,Metal,8);
    if(i>0){
     V a=(last+p)*.5f-Up(.21f);
     for(int j=0;j<2;j++){
      V u=Up(.55f+j*.26f);
      Rod(last+u,a+u,.042f,.042f,chalk,Wood,5);
      Rod(a+u,p+u,.042f,.042f,chalk,Wood,5);
     }
    }
    if(i%2==0){
     Rod(p+Up(.96f),p+Up(1.32f),.121f,.169f,amber,Light,8);
     Rod(p+Up(1.32f),p+Up(1.54f),.214f,.034f,indigo,Metal,8);
     Halo(p+Up(1.13f),V.right,.81f,.87f,amber,48);
    }
    last=p;
   }
   V mast=IsleWorld.Point(isle,s*3.72f,3.49f);
   Foot(mast,.53f);
   Rod(mast-Up(.31f),mast+Up(4.91f),.141f,.059f,cedar,Wood,8);
   Rod(mast+Up(4.86f),mast+Up(5.36f),.114f,.019f,brass,Metal);
   V pole=mast+Up(4.67f);
   Pin(pole-V.right,pole+V.right,.081f,inkWood);
   Veil(pole,V.right,2.91f,.53f,s<0?jade:accent);
   Globe(pole-V.right*.84f*s-Up(.45f),.182f);
   for(int i=0;i<3;i++)Hoop(mast+Up(.18f+i*.091f),V.right,V.forward,.43f-i*.073f,.065f,chalk,Wood,14);
  }
 }
 void CherryWalk(V teaHouse){
  // A tea shelter with a circular window and a pair of spreading fruit trees.
  Hall(teaHouse,2.91f,1,true);
  V screen=teaHouse+Up(1.97f);
  Hoop(screen,V.right,V.up,1.21f,.12f,cedar,Wood,28);
  Hoop(screen,V.right,V.up,1.08f,.025f,gold,Metal,28);
  for(int j=-3;j<=3;j++){
   V mid=screen+V.right*(j*.26f),dy=Up(Sqrt(1.16f-j*j*.0676f));
   Pin(mid-dy,mid+dy,.033f,cedar);
  }
  for(int s=-1;s<=1;s+=2){
   V p=IsleWorld.Point(isle,s*4.52f,s>0?3.91f:-4.47f);
   Foot(p,.78f);
   V elbow=p+new V(.48f*s,2,.17f);
   V crown=elbow+new V(-1.72f*s,1.81f,.54f);
   Rod(p-Up(.42f),elbow,.56f,.364f,inkWood,Wood,9);
   Rod(elbow,crown,.37f,.172f,inkWood,Wood,9);
   for(int j=0;j<10;j++){
    V foot=V.Lerp(elbow,crown,.27f+.072f*j);
    V tip=foot+Dir(j*2.4f)*2.18f+Up(1.01f+.176f*j);
    V joint=V.Lerp(foot,tip,.52f)-Up(.22f);
    Rod(foot,joint,.164f,.099f,inkWood);
    Rod(joint,tip,.101f,.029f,inkWood);
    Crown(tip,1.72f+j*.052f,Color.Lerp(Hex(0xc94773),Hex(0xffcad9),j*.11f));
    Crown(tip+Up(.35f),1.49f,Hex(0xffb7cd));
    if(j%4==1)Globe(tip-Up(.98f),.18f);
   }
   Meadow(p,1.79f,31,Hex(0xff9bbb));
   for(int i=0;i<4;i++){
    V q=IsleWorld.Point(isle,s*(2.21f+.22f*Cos(i*3.1f)),i*1.66f-7.82f);
    Meadow(q,.84f,12,i%2==0?Hex(0xee76a4):chalk);
   }
  }
  for(int i=0;i<116;i++){
   float x=Sin(i*1.4f)*2.1f+Cos(i*.231f),z=-8.72f+i*.13f+.46f*Sin(i*1.34f);
   V q=IsleWorld.Point(isle,x,z)+Up(.031f);
   V d=Dir(i)*.097f,t=V.Cross(V.up,d)*.56f;
   solid.Quad(q-d,q-t+Up(.022f),q+d,q+t,Paint(i%3==0?Hex(0xf582a8):Hex(0xffc0d4),Glaze));
  }
 }
 void Observatory(V p){
  // A split brass dome over a blue ceramic drum. The copper meridians open
  // toward the anchorage to reveal the objective lens through the roof slit.
  float r=2.59f;
  Foot(p,r+.19f);
  Rod(p-Up(1.19f),p+Up(.56f),r*1.05f,r,basalt,Cliff,20);
  Rod(p+Up(.53f),p+Up(3.34f),r*.86f,r*.86f,indigo,Glaze,20);
  for(int i=0;i<3;i++)Rim(p+Up(.52f+1.34f*i),r,.139f,gold,Metal,20);
  V dome=p+Up(3.51f);
  for(int i=0;i<20;i++){
   float a=i*PI*.1f;
   V d=Dir(a),q=p+d*r*.895f;
   Rod(q+Up(.58f),q+Up(3.42f),.101f,.083f,brass,Metal);
   V arc=p+Dir(a+PI*.05f)*r*.85f;
   Rod(arc+Up(.94f),arc+Up(2.94f),.174f,.146f,amber,Paper,8);
   V Meridian(float t,float angle)=>dome+(Dir(angle)*Cos(t)+V.up*Sin(t))*r;
   if(i==9||i==10)continue;
   for(int j=0;j<6;j++){
    float t=j*PI/12f,b=t+PI/12;
    V l=Meridian(t,a),u=Meridian(b,a);
    solid.Quad(l,u,Meridian(b,a+.1f*PI),Meridian(t,a+.1f*PI),Paint(i%2==0?trim:indigo,Glaze));
    Rod(l,u,.053f,.044f,brass,Metal,5);
   }
  }
  V start=dome+Up(.69f),axis=new V(0,.25f,-.968f);
  Rod(start,start+axis*3.44f,.37f,.54f,indigo,Glaze,16);
  for(int i=0;i<3;i++){
   V a=start+axis*(2.55f+i*.43f);
   Rod(a,a+axis*.126f,.566f,.566f,gold,Metal,16);
  }
  Rod(start+axis*3.56f,start+axis*3.60f,.492f,.49f,seaGlass,Light,16);
  Halo(start+axis*3.69f,V.right,1.34f,1.22f,seaGlass,56);
  V finial=dome+Up(r);
  Rod(finial,finial+Up(1.21f),.37f,.043f,gold,Metal,10);
  Hoop(finial+Up(1.27f),V.right,V.up,.48f,.052f,gold,Metal,24);
  Orb(finial+Up(1.27f),V.one*.16f,seaGlass,Light,8);
 }
 void StarPath(){
  for(int s=-1;s<=1;s+=2){
   for(int j=0;j<3;j++){
    V p=IsleWorld.Point(isle,s*2.18f,-6.2f+1.97f*j);
    Foot(p,.36f);
    float h=1.64f-j*.39f;
    Rod(p-Up(.16f),p+Up(h),.264f,.105f,indigo,Glaze,8);
    Rim(p+Up(.23f),.248f,.08f,brass,Metal,8);
    Rim(p+Up(h),.195f,.08f,brass,Metal,8);
    V star=p+Up(h+.45f);
    Hoop(star,V.right,V.up,.352f,.046f,gold,Metal,16);
    for(int k=-1;k<=1;k+=2)Rod(star,star+Up(.25f*k),.159f,.005f,seaGlass,Light,5);
    Halo(star,V.right,.83f,.89f,seaGlass,35);
   }
   for(int j=0;j<=24;j++){
    V p=IsleWorld.Point(isle,s*1.02f,j*.5f-8)+Up(.039f);
    V q=IsleWorld.Point(isle,s*1.02f,j*.5f-7.5f)+Up(.039f);
    Rod(p,q,.029f,.029f,brass,Metal,4);
    if(j%3==0)Orb(p,new V(.148f,.049f,.148f),seaGlass,Light,6);
   }
  }
 }
 void Worksite(V p,V back){
  switch(isle){
   case 0:Racks(p,0);break;
   case 1:WaterWheel(p,false);break;
   case 2:Racks(p,1);break;
   case 3:WaterWheel(p,true);Racks(back,0);return;
   case 4:
    Meadow(p,2.52f,72,Hex(0xf38db2));
    for(int i=0;i<5;i++)Meadow(p+Dir(i*PI*.4f)*1.66f,.65f,12,i%2==0?chalk:Hex(0xa883d6));
    break;
   case 5:Spring(p,true);break;
   case 6:Racks(p,2);break;
   case 7:Spring(p,false);break;
   case 8:SkyReader(p);break;
   case 9:Racks(p,3);break;
   case 10:Boatyard(p);break;
   case 11:Racks(p,0);Bell(Site(-.34f,.33f));break;
  }
  Goods(back,span<13?3:5);
 }
 internal void Settlement(int id){
  if(id==0){
   villageRoot=Node("十二岛工坊",root,V.zero);
   islanders=new IslandActor[2];shops=new Workshop[IsleWorld.Count];
   var sh=Resources.Load<Shader>("IsleWorkshop");
   workshopMaterial=sh&&sh.isSupported?new Material(sh):stone;
   if(workshopMaterial!=stone)workshopMaterial.SetTexture("_Canopy",Resources.Load<Texture2D>("Canopy"));
   var shade=Resources.Load<Shader>("Contact");
   if(shade&&shade.isSupported)groundContact=new Material(shade);
  }
  isle=id;span=IsleWorld.Radius(id);
  accent=Hex(garment[id]);trim=id<4?Hex(0x247b77):id<8?Hex(0x9e4a3c):Hex(0x465785);
  shops[id]=new Workshop{details=Node(IsleWorld.Name(id)+" · 作坊近景",villageRoot,V.zero),post=IsleWorld.Npc(id)};
  contact=new Form();
  Form terrain=solid;solid=new Form();
  V hall=Site(-.34f,.33f),yard=Site(.33f,.33f),store=Site(-.34f,-.33f),garden=Site(.34f,-.33f);
  float size=Min(3.22f,span*.132f);
  if(id==4)CherryWalk(hall);
  else if(id==8)Observatory(hall);
  else if(id==7){
   Pine(hall,4.32f,true);Foot(hall,.57f);
  }else{
   Hall(hall,size,id==0||id==2||id==11?2:1,id==3||id==5||id==10||id==11);
  }
  if(id%4!=0){
   float height=Min(8.61f,span*.45f);
   Pine(garden-Up(.18f),height,id>=4&&id<8||id==9);Foot(garden,.18f+height*.072f);
  }
  Grove();Awning(store);
  if(id!=8&&id!=4)Festoon();
  Mesh(solid,IsleWorld.Name(id)+" · "+IsleWorld.work[id].job+"居所",villageRoot,workshopMaterial);
  solid=new Form();
  Insignia();Hat();Worksite(yard,store);Roadside();
  if(id==0)PilotLane();
  if(id==8)StarPath();
  Shade(shop.post,.48f,.43f);
  Color bloom=id<4?Hex(0xffc15c):id<8?Hex(0xff9eb2):Hex(0xb79dea);
  Meadow(hall+V.back*(size*.88f+.42f),size*.62f,15,bloom);
  if(id%4!=0)Meadow(garden,span*.125f,21,bloom);
  Meadow(store+V.forward*.74f,Min(1.74f,span*.085f),15,bloom);
  Mesh(solid,IsleWorld.Name(id)+" · "+IsleWorld.work[id].title,shop.details,workshopMaterial);
  if(groundContact)Mesh(contact,"檐下与足底阴影",shop.details,groundContact);
  shop.details.gameObject.SetActive(false);
  solid=terrain;contact=null;
 }
}
