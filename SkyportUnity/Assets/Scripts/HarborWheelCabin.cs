using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 Transform wheelPassengerSeat, wheelDoorPort, wheelDoorStarboard;

 void SetWheelDoors(float open){
  float angle=24.5f*Clamp01(open);
  if(wheelDoorPort)wheelDoorPort.localRotation=Quaternion.Euler(0,angle,0);
  if(wheelDoorStarboard)wheelDoorStarboard.localRotation=Quaternion.Euler(0,-angle,0);
 }

 void BuildWheelCabins(Transform root,int count){
  wheelCabins=new Transform[Max(0,count)];
  wheelPassengerSeat=wheelDoorPort=wheelDoorStarboard=null;
  if(count<=0)return;
  const float deck=-3.85f,lip=-3.21f,header=-1.48f,gap=PI/8;
  Color blue=Hex(0x135866),ink=Hex(0x143245),foam=Hex(0xffedc7),gold=Hex(0xe7ae59),
   brass=Hex(0xa96531),light=Hex(0xffdb8a),red=Hex(0xb84236),wine=Hex(0x702738),
   wood=Hex(0x945433),teak=Hex(0xc88751),steel=Hex(0x395568);
  var hull=new Form();var metal=new Form();var glass=new Form();
  var glazing=new Material(Resources.Load<Shader>("ParkGlass")){name="Sea mist glazing"};
  glazing.SetColor("_Tint",new Color(.49f,.83f,.91f,.115f));
  Transform Part(Form shape,string label,Transform parent,Material finish){
   var t=shape.Finish(label,parent,finish);
   var renderer=t.GetComponent<MeshRenderer>();
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   t.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
   return t;
  }
  // Angles run from +X towards +Z. Each row shares vertices around the arc.
  V P(float a,float r,float y)=>new V(Cos(a)*r,y,Sin(a)*r);
  void Skin(Form f,float start,float sweep,int n,params (float y,float r,Color c)[] rows){
   bool loop=sweep==2*PI;
   int stride=loop?n:n+1,baseIndex=f.pts.Count;
   foreach(var row in rows){
    int first=f.pts.Count;
    for(int i=0;i<stride;i++)f.Add(P(start+sweep*i/n,row.r,row.y),row.c);
    if(first==baseIndex)continue;
    for(int i=0;i<n;i++){
     int a=first+i,b=first+(i+1)%stride;
     f.Join(a-stride,a,b,b-stride);
    }
   }
  }
  void Belt(Form f,float y,float r,float h,Color c){
   Skin(f,0,2*PI,32,(y-h,r-.035f,c),(y,r,c),(y+h,r-.035f,c));
  }
  void Rod(Form f,V a,V b,float r,Color c,int sides=6)=>f.Pipe(a,b,r,r,c,sides);

  // Rounded keel, rubbed brass strakes and a flush planked deck.
  Skin(hull,0,2*PI,32,(-4.17f,0f,ink),(-4.16f,.89f,ink),(-4.11f,1.34f,blue),
   (-4.02f,1.59f,blue),(-3.94f,1.72f,red),(deck,1.77f,ink),(deck,1.58f,wood));
  Belt(metal,-3.95f,1.755f,.032f,gold);
  const int boards=16;
  for(int i=0;i<boards;i++){
   float a=i*PI/boards,b=(i+1)*PI/boards;
   V p=P(a,1.58f,deck),q=P(b,1.58f,deck);
   hull.Quad(p,new V(p.x,deck,-p.z),new V(q.x,deck,-q.z),q,
    Color.Lerp(wood,teak,.48f+.21f*Cos(i*3.7f)));
  }
  // Clear the full boarding aperture from the threshold to the lintel.
  void Wall(Form f,params (float y,float r,Color c)[] rows)=>Skin(f,gap,2*PI-2*gap,28,rows);
  Wall(hull,(deck,1.57f,ink),(-3.75f,1.61f,blue),(-3.36f,1.65f,blue),
   (-3.31f,1.65f,foam),(lip,1.65f,foam),(lip,1.555f,wood),(deck,1.52f,wood));
  Wall(metal,(-3.74f,1.608f,brass),(-3.70f,1.633f,light),(-3.68f,1.612f,gold));
  Wall(metal,(lip-.035f,1.65f,brass),(lip,1.68f,gold),(lip+.03f,1.62f,light),(lip,1.55f,gold));
  Wall(glass,(lip,1.62f,foam),(-2.68f,1.666f,foam),(-2.05f,1.656f,foam),
   (-1.70f,1.605f,foam),(header,1.51f,foam));
  // Keep the middle of the seaward window free of mullions.
  for(int i=2;i<=30;i+=4){
   float a=i*PI/16;
   V p=P(a,1.62f,lip),r=P(a,1.656f,-2.05f),
    s=P(a,1.605f,-1.70f),t=P(a,1.51f,header);
   float w=i==2||i==30?.048f:.036f;
   CarTube(hull,u=>u<.5f?V.Lerp(p,r,u*2)+P(a,.026f*Sin(2*PI*u),0):
    V.Lerp(r,t,2*u-1)+P(a,.044f*Sin((2*u-1)*PI),0),w,foam,8,6);
   Rod(metal,p,p+V.up*.14f,w+.011f,gold);
   Rod(metal,s,t,w+.01f,brass);
   if(i==2||i==30)Rod(hull,P(a,1.59f,deck),p,.052f,ink);
  }
  // Enamel canopy, stepped cornice and warm recessed ceiling.
  Skin(hull,0,2*PI,32,(-1.30f,0f,foam),(-1.30f,1.23f,foam),(header,1.49f,wood),
   (header,1.77f,ink),(-1.39f,1.795f,foam),(-1.32f,1.76f,foam),(-1.22f,1.65f,red),
   (-1.08f,1.34f,red),(-.99f,.81f,wine),(-.97f,0f,ink));
  Belt(metal,-1.435f,1.818f,.036f,gold);
  Belt(metal,-1.30f,1.773f,.028f,light);
  hull.Pipe(V.up*-1.34f,V.up*-1.295f,.32f,.37f,gold,16);
  hull.Pipe(V.up*-1.35f,V.up*-1.335f,.265f,.27f,Hex(0xfff1b0),16);

  // Twin A-frames transfer the load to the X bearing at the local origin.
  Rod(metal,V.left*1.13f,V.right*1.13f,.108f,steel,12);
  foreach(int sign in new[]{-1,1}){
   V axis=V.right*sign;
   V hub=axis*.67f;
   foreach(int side in new[]{-1,1}){
    V foot=new V(sign*.67f,-1.055f,side*.69f);
    hull.Block(foot+V.up*.026f,new V(.35f,.13f,.32f),ink);
    Rod(metal,foot,hub,.083f,steel,8);
    Rod(metal,foot,V.Lerp(foot,hub,.18f),.108f,gold,8);
   }
   Rod(metal,axis*.53f,axis*.81f,.226f,ink,14);
   Rod(metal,axis*.81f,axis*.86f,.20f,gold,14);
   Rod(metal,axis*.86f,axis*.91f,.14f,brass,10);
   for(int j=0;j<6;j++){
    V bolt=axis*.86f+Quaternion.AngleAxis(60*j,V.right)*V.up*.168f;
    Rod(metal,bolt,bolt+axis*.024f,.026f,light);
   }
   // Brass anchor on a raised enamel roundel, visible from either quay.
   V outwards=V.forward*sign,c=outwards*1.65f+V.up*-3.51f;
   Rod(metal,c-outwards*.065f,c+outwards*.027f,.198f,gold,16);
   Rod(hull,c+outwards*.026f,c+outwards*.041f,.17f,ink,16);
   c+=outwards*.055f;
   Rod(metal,c-V.up*.112f,c+V.up*.079f,.016f,light);
   Rod(metal,c+V.up*.04f-V.right*.063f,c+V.up*.04f+V.right*.063f,.012f,light);
   CarTube(metal,u=>c+V.up*.106f+.026f*(V.right*Cos(2*PI*u)+V.up*Sin(2*PI*u)),.01f,light,8,4);
   CarTube(metal,u=>c+V.right*(u-.5f)*.23f+V.up*(.32f*(u-.5f)*(u-.5f)-.11f),.015f,light,8,5);
   foreach(int side in new[]{-1,1}){
    V tip=c+V.right*(side*.117f)-V.up*.016f;
    metal.Quad(tip,tip+V.right*(side*.008f)-V.up*.055f,tip-V.right*(side*.035f)-V.up*.04f,tip-V.right*(side*.048f)-V.up*.028f,light);
   }
  }

  // ParkSeat adds .76 at the hip, .38 at the ankle and 1.03 at the wrists.
  V seat=new V(.12f,deck-.22f,0);
  hull.Block(new V(.26f,deck+.155f,0),new V(.50f,.31f,1.8f),wood);
  hull.Block(new V(.26f,deck+.32f,0),new V(.64f,.055f,1.93f),ink);
  hull.Block(new V(.61f,deck+.68f,0),new V(.085f,.77f,1.91f),wood,Quaternion.Euler(0,0,-7));
  for(int i=-1;i<=1;i++){
   float z=.615f*i;
   CarEll(hull,new V(.235f,deck+.362f,z),new V(.36f,.104f,.377f),red,12,default,wine);
   CarEll(hull,new V(.52f,deck+.755f,z),new V(.114f,.39f,.365f),red,12,Quaternion.Euler(0,0,-8),wine);
   Rod(metal,new V(.395f,deck+.775f,z),new V(.42f,deck+.775f,z),.026f,gold);
  }
  V rail=seat+new V(-.46f,1.014f,0);
  Rod(metal,rail-V.forward*.90f,rail+V.forward*.90f,.029f,gold,8);
  foreach(int side in new[]{-1,1}){
   V end=rail+V.forward*(.89f*side);
   Rod(metal,end,new V(end.x,deck,end.z),.033f,steel);
   Rod(hull,rail+V.forward*(.19f*side),rail+V.forward*(.435f*side),.038f,wood,8);
   Rod(metal,end-V.up*.06f,end+V.up*.035f,.049f,gold);
  }

  // Each leaf follows a concentric track outside the bowed fixed glazing.
  void Leaf(Form frame,Form pane,int side){
   float a=side<0?-gap:0;
   Skin(frame,a,gap,3,(deck+.012f,1.729f,ink),(-3.73f,1.744f,blue),
    (-3.34f,1.744f,blue),(lip,1.744f,foam),(lip,1.705f,gold));
   Skin(pane,a,gap,3,(lip,1.73f,foam),(header,1.73f,foam));
   Skin(frame,a,gap,3,(header-.095f,1.742f,foam),(header-.012f,1.742f,gold));
   foreach(float edge in new[]{side*.014f,side*(gap-.012f)}){
    Rod(frame,P(edge,1.73f,deck+.025f),P(edge,1.73f,header-.012f),.026f,foam);
   }
   V handle=P(side*.061f,1.795f,-2.74f);
   Rod(frame,handle-V.up*.184f,handle+V.up*.184f,.021f,gold);
   foreach(float y in new[]{-.155f,.155f})
    Rod(frame,handle+V.up*y,P(side*.061f,1.72f,handle.y+y),.024f,brass);
  }
  Transform pivot=wheelCabins[0]=Node("Harbor cabin 01",root,V.zero);
  pivot.rotation=Quaternion.identity;
  Transform fittings=Part(metal,"Brass fittings and suspension",pivot,parkMetal);
  void Shell(Transform parent){
   Part(hull,"Mariner enamel and saloon",parent,parkPaint);
   Part(glass,"Panoramic glass",parent,glazing);
  }
  Shell(pivot);
  wheelPassengerSeat=Node("Sea view passenger",pivot,seat);
  wheelPassengerSeat.localRotation=Quaternion.Euler(0,-90,0);
  Transform Sliding(int side){
   var frame=new Form();var pane=new Form();
   Leaf(frame,pane,side);
   var door=Part(frame,"Sliding door "+side,pivot,parkPaint);
   Part(pane,"Door glass",door,glazing);
   return door;
  }
  wheelDoorPort=Sliding(-1);
  wheelDoorStarboard=Sliding(1);
  if(count<2)return;
  // Finish copies the lists. Bake both closed leaves into the fleet's two
  // existing surfaces, then clone the whole assembly with shared meshes.
  Leaf(hull,glass,-1);Leaf(hull,glass,1);
  Transform fleet=wheelCabins[1]=Node("Harbor cabin 02",root,V.zero);
  fleet.rotation=Quaternion.identity;
  Instantiate(fittings,fleet,false);
  Shell(fleet);
  for(int i=2;i<count;i++){
   wheelCabins[i]=Instantiate(fleet,root,false);
   wheelCabins[i].name="Harbor cabin "+(i+1).ToString("00");
  }
 }
}
