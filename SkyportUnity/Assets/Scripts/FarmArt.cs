using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 readonly Transform[] farmPlants=new Transform[FarmState.PlotCount];
 readonly string[] farmPlantKinds=new string[FarmState.PlotCount];
 readonly bool[] farmPlantMature=new bool[FarmState.PlotCount];
 Transform[,] farmPrefabs;
 readonly Transform[] soil=new Transform[9],wet=new Transform[9];
 V FarmWorldPosition(int i)=>At(-9.7f+(i%3)*1.7f,-13.7f+(i/3)*1.7f);

 void FarmModel(Form f,string crop,bool mature){
  Color leaf=Hex(mature?0x51a94d:0x74c95b);
  if(crop=="wheat"||crop=="corn"||crop=="radish"){
   for(int j=-1;j<=1;j++){
    var b=V.right*j*.26f+V.forward*(j==0?.18f:-.14f);
    float h=!mature?.35f:crop=="corn"?1.23f:crop=="wheat"?.86f:.42f;
    f.Pipe(b,b+V.up*h,.028f,.015f,leaf,6);
    foreach(int side in new[]{-1,1})f.RoundProp(b+V.up*h*.6f+V.right*.11f*side,new V(.18f,.05f,.066f),leaf,8,0,Quaternion.Euler(0,0,side*40));
    if(mature)f.RoundProp(b+V.up*(crop=="radish"?.1f:h),crop=="wheat"?new V(.07f,.21f,.07f):new V(.13f,.2f,.13f),Hex(crop=="radish"?0xe54b64:0xffc540),10);
   }
  }else if(crop==FarmCrop.Pig){
   Color pink=Hex(mature?0xf4a493:0xffc0ad);float s=mature?1:.62f;
   f.Ball(new V(0,.31f*s,0),new V(.39f,.24f,.49f)*s,pink,12);
   f.Ball(new V(0,.42f*s,.36f*s),new V(.25f,.22f,.23f)*s,pink,12);
   f.Ball(new V(0,.39f*s,.57f*s),new V(.13f,.09f,.045f)*s,Hex(0xf17f7a),10);
   for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)f.Pipe(new V(x*.23f*s,.21f*s,z*.28f*s),new V(x*.23f*s,.045f,z*.28f*s),.057f*s,.052f*s,pink,6);
   f.Ball(new V(-.085f*s,.48f*s,.53f*s),V.one*.035f*s,Hex(0x342e3c),8);
   f.Ball(new V(.085f*s,.48f*s,.53f*s),V.one*.035f*s,Hex(0x342e3c),8);
  }else if(crop==FarmCrop.Fruit){
   float h=mature?1.15f:.48f;
   f.PropPipe(V.zero,V.up*h,.09f,.065f,Hex(0x825334),8);
   f.RoundProp(V.up*h,new V(mature?.47f:.24f,mature?.39f:.22f,mature?.43f:.24f),leaf,12);
   if(mature)foreach(int side in new[]{-1,1})f.RoundProp(new V(side*.25f,.83f,.12f),V.one*.12f,Hex(0xf2a33c),10);
  }else{
   f.PropPipe(V.zero,V.up*(mature?.55f:.33f),.043f,.037f,Hex(0x487b3c),7);
   foreach(int side in new[]{-1,1}){
    f.RoundProp(new V(side*.17f,.16f,.025f),new V(.25f,.095f,.16f),leaf,10,0,Quaternion.Euler(0,0,side*17));
   }
   if(mature){PumpkinFruit(f,new V(-.16f,.18f,.08f),.32f);PumpkinFruit(f,new V(.26f,.13f,-.21f),.21f);}
  }
 }

 void PumpkinFruit(Form f,V origin,float radius){
  const int segments=48,levels=20;int first=f.pts.Count;
  for(int y=0;y<=levels;y++)for(int x=0;x<segments;x++){
   float theta=Lerp(-PI*.5f,PI*.5f,y/(float)levels),phi=2*PI*x/segments;
   float rib=1+.085f*Cos(phi*10);float r=radius*Cos(theta)*rib;
   float subtle=.88f+.12f*Cos(phi*10);
   f.Add(origin+new V(r*Cos(phi),radius*.67f*Sin(theta),r*Sin(phi)),Hex(0xf5a02d)*subtle);
  }
  for(int y=0;y<levels;y++)for(int x=0;x<segments;x++){
   int a=first+y*segments+x,b=first+y*segments+(x+1)%segments;f.Join(a,a+segments,b+segments,b);
  }
  f.PropPipe(origin+V.up*radius*.61f,origin+new V(.03f,radius*.94f,-.03f),radius*.12f,radius*.08f,Hex(0x668040),10);
 }
 void FarmGroundAndFence(Material soilMaterial,Material woodMaterial){
  var path=new Form();const int nx=30,nz=28;
  for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
   float wx=-8+Lerp(-3.76f,3.76f,x/(float)nx),wz=-11.95f+Lerp(-3.43f,3.43f,z/(float)nz);
   float distance=Min(3.76f-Abs(wx+8),3.43f-Abs(wz+11.95f));
   float border=1-SmoothStep(0,1,(distance-.25f)/.45f);
   float n=PerlinNoise(wx*1.73f,wz*1.73f);
   var c=Color.Lerp(Hex(0xe3c9a3),Hex(0x6e8052),border*(.6f+.4f*n));c*=.92f+.16f*n;c.a=1;
   path.Add(new V(wx,quay+.102f,wz),c,wx*.86f,wz*.86f);
  }
  for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){int a=z*(nx+1)+x;path.Join(a,a+nx+1,a+nx+2,a+1);}
  path.Finish("Textured garden paths",transform,soilMaterial);
  var fence=new Form();Color oak=Hex(0xd1b18a),rail=Hex(0xbfa17b);
  void Post(float x,float z){
   V p=new V(x,quay,z);
   fence.Block(p+V.up*.43f,new V(.115f,.86f,.115f),oak);
   fence.Block(p+V.up*.874f,new V(.14f,.046f,.14f),rail);
   fence.Block(p+V.up*.929f,new V(.108f,.065f,.108f),oak,Quaternion.Euler(0,0,8));
  }
  for(int side=-1;side<=1;side+=2){
   for(int j=-3;j<=3;j++){
    if(side>0||Abs(j)>1)Post(-8+j,-12+side*3);
    if(Abs(j)<3)Post(-8+side*3,-12+j);
   }
   foreach(float y in new[]{.42f,.75f}){
    if(side<0){foreach(int s in new[]{-1,1})fence.Block(new V(-8+s*2.04f,quay+y,-15),new V(2.12f,.085f,.09f),rail);}
    else fence.Block(new V(-8,quay+y,-9),new V(6.2f,.085f,.09f),rail);
    fence.Block(new V(-8+side*3,quay+y,-12),new V(.09f,.085f,6.2f),rail);
   }
  }
  foreach(float side in new[]{-1.12f,1.12f})Post(-8+side,-15);
  fence.Finish("Weathered garden perimeter",transform,woodMaterial);
 }
 void GardenBarrel(Material woodMaterial){
  var wood=new Form();var iron=new Form();var waterSurface=new Form();const int n=24;
  V origin=At(-9.45f,-15.75f);float[] radii={.34f,.37f,.39f,.375f,.34f};float[] heights={0,.17f,.42f,.67f,.79f};
  for(int j=0;j<radii.Length;j++)for(int i=0;i<=n;i++){
   float a=2*PI*i/n;V p=origin+new V(Cos(a)*radii[j],heights[j],Sin(a)*radii[j]);
   wood.Add(p,Hex(i%3==0?0xc19b70:0xd2ae81),i/(float)n*3,heights[j]*1.25f);
  }
  for(int j=0;j<4;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i;wood.Join(a,a+n+1,a+n+2,a+1);}
  for(int i=0;i<n;i++){
   float a=2*PI*i/n,b=2*PI*(i+1)/n;V u=new V(Cos(a),0,Sin(a)),v=new V(Cos(b),0,Sin(b));
   wood.Quad(origin+u*.34f+V.up*.79f,origin+v*.34f+V.up*.79f,origin+v*.303f+V.up*.75f,origin+u*.303f+V.up*.75f,Hex(0xc29871));
   wood.Quad(origin+u*.303f+V.up*.75f,origin+v*.303f+V.up*.75f,origin+v*.303f+V.up*.59f,origin+u*.303f+V.up*.59f,Hex(0x76583c));
   foreach(var band in new[]{(.16f,.372f),(.67f,.378f)})iron.Quad(origin+u*band.Item2+V.up*(band.Item1-.032f),origin+u*band.Item2+V.up*(band.Item1+.032f),origin+v*band.Item2+V.up*(band.Item1+.032f),origin+v*band.Item2+V.up*(band.Item1-.032f),Hex(0x5d655f));
   int c=waterSurface.Add(origin+V.up*.724f,Hex(0x45848e)),d=waterSurface.Add(origin+u*.302f+V.up*.724f,Hex(0x7babb0)),e=waterSurface.Add(origin+v*.302f+V.up*.724f,Hex(0x7babb0));waterSurface.Tri(c,e,d);
  }
  wood.Finish("Open cedar water barrel",transform,woodMaterial);iron.Finish("Forged water barrel hoops",transform,earth);waterSurface.Finish("Refill water surface",transform,clearWater);
 }
 // One native mesh per visual bed state and one batched timber perimeter.
 // The old plot centres, elevation, aim and walkable footprint are unchanged.
 Material GardenSurface(string resource){
  var m=new Material(earth){name="Garden "+resource};m.SetFloat("_Mode",7);
  var tex=Resources.Load<Texture2D>(resource);if(tex!=null)m.mainTexture=tex;
  return m;
 }
 void SoilSurface(Form f,V origin,int plot,int state){
  const int nx=25,nz=20;const float half=.555f;
  int first=f.pts.Count;
  for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
   float a=Lerp(-half,half,x/(float)nx),b=Lerp(-half,half,z/(float)nz);
   float disturbance=PerlinNoise(a*5.4f+plot*3.11f,b*8.8f+19.2f);
   float rim=SmoothStep(0,1,Min(half-Abs(a),half-Abs(b))/.085f);
   float ridge=state==0?0f:Pow(.5f+.5f*Cos((a+.04f*Sin(b*6))*2*PI/.235f),1.5f)*.057f;
   float y=.124f+rim*(.018f+ridge+.018f*(disturbance-.5f));
   Color baseColor=state==2?Hex(0xa67a51):state==1?Hex(0xf6c38e):Hex(0xe1b47d);
   Color c=baseColor*(.90f+disturbance*.15f);c.a=1;
   f.Add(origin+new V(a,y,b),c,(a+.67f)*1.35f+plot*.19f,(b+.67f)*1.35f+plot*.23f);
  }
  for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){
   int at=first+z*(nx+1)+x;f.Join(at,at+nx+1,at+nx+2,at+1);
  }
 }
 // Tank overflow and worn earth under the two feeding lanes.
 void PaddockFloor(Material material){
  var ground=new Form();var straw=new Form();const int n=42;
  for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){
   float u=(float)x/n,v=(float)z/n,a=6.08f*(u-.5f),b=6.08f*(v-.5f);
   float noise=PerlinNoise(u*9+3,v*6+8);
   float track=Abs(Abs(a)-1.35f);
   float wear=1-SmoothStep(0,1,track*.8f+noise*.46f+Max(0,b-1.2f));
   Color dirt=Color.Lerp(Hex(0x978958),Hex(0xbe9263),Clamp01(wear*1.4f+noise*.3f));
   if(b< -1.75f)dirt=Color.Lerp(dirt,Hex(0x795638),noise*.82f);
   ground.Add(new V(8+a,quay+.107f+.017f*noise,-12+b),dirt*(.81f+noise*.4f),u*3.4f,v*3.4f);
   if(z<n&&x<n){
    int t=z*(n+1)+x;ground.Join(t,t+n+1,t+n+2,t+1);
   }
   if(x>0&&x<n&&z>0&&z<n&&((x*83+z*23)%13==0||b>1.6f&&noise>.46f)){
    float theta=Sin(x*2.11f+z*4.6f)*176;
    straw.Block(new V(8+a,quay+.128f,-12+b),new V(.08f+noise*.18f,.012f,.019f),Hex(noise>.55f?0xe5bf73:0xb29358),Quaternion.Euler(0,theta,0));
   }
  }
  ground.Finish("Worn earth",transform,material);straw.Finish("Loose straw",transform,toon);
 }
 void BuildFarmArt(){
  var timber=new Form();var compact=new Form();
  var woodMaterial=GardenSurface("wooden_planks");var soilMaterial=GardenSurface("NaturalMine/earth-detail-base");
  FarmGroundAndFence(soilMaterial,woodMaterial);PaddockFloor(soilMaterial);
  for(int i=0;i<FarmState.PlotCount;i++){
   V pos=FarmWorldPosition(i);SoilSurface(compact,pos,i,0);
   Color wood=Hex(0xc2a288);
   foreach(int side in new[]{-1,1}){
    timber.Block(pos+new V(side*.595f,.072f,0),new V(.084f,.144f,1.28f),wood);
    timber.Block(pos+new V(0,.072f,side*.595f),new V(1.106f,.144f,.084f),wood);
   }
   foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})timber.Block(pos+new V(sx*.593f,.077f,sz*.593f),new V(.102f,.154f,.102f),Hex(0x9d7d60));
  }
  timber.Finish("Weathered garden bed frames",transform,woodMaterial);
  compact.Finish("Nine textured garden beds",transform,soilMaterial);
  var border=new Form();
  for(int j=-1;j<=1;j+=2){
   border.Block(V.forward*j*.68f,new V(1.4f,.036f,.04f),mint);
   border.Block(V.right*j*.68f,new V(.04f,.036f,1.4f),mint);
  }
  edge=border.Finish("Active plot",transform,toon);edge.gameObject.SetActive(false);
  GardenBarrel(woodMaterial);
  for(int i=0;i<9;i++){
   centers[i]=FarmWorldPosition(i);
   foreach(bool moist in new[]{true,false}){
    var bed=new Form();
    SoilSurface(bed,V.zero,i,moist?2:1);
    var t=bed.Finish(moist?"Moist planted furrows":"Freshly tilled furrows",transform,soilMaterial);t.position=centers[i]+V.up*.004f;
    if(moist)wet[i]=t;else soil[i]=t;
   }
  }
  BuildFieldEffects();
  farmPrefabs=new Transform[6,2];
  string[] kinds={FarmCrop.Pumpkin,FarmCrop.Pig,FarmCrop.Fruit,"wheat","corn","radish"};
  for(int k=0;k<kinds.Length;k++)for(int stage=0;stage<2;stage++){
   var f=new Form();FarmModel(f,kinds[k],stage==1);
   Transform p=f.Finish("Garden crop · "+kinds[k]+" · "+stage,transform,toon);
   p.gameObject.SetActive(false);farmPrefabs[k,stage]=p;
  }
  RefreshFarmArt();
 }

 void RefreshFarmArt(){
  if(farmPrefabs==null||life?.farm?.plots==null||life.farm.plots.Length!=FarmState.PlotCount)return;
  long now=FarmNow();
  for(int i=0;i<FarmState.PlotCount;i++){
   FarmPlot plot=life.farm.plots[i];
   soil[i].gameObject.SetActive(plot!=null&&plot.tilled&&(plot.dry||plot.readyAtMs==0));
   wet[i].gameObject.SetActive(plot!=null&&plot.tilled&&!plot.dry&&plot.readyAtMs>0);
   if(plot==null||plot.Status(now)==FarmStatus.Idle||plot.Status(now)==FarmStatus.Invalid){
    sprouts[i].gameObject.SetActive(false);
    if(farmPlants[i]!=null)farmPlants[i].gameObject.SetActive(false);
    farmPlantKinds[i]="";continue;
   }
   bool ripe=plot.Status(now)==FarmStatus.Mature;
   if(farmPlants[i]!=null&&farmPlantKinds[i]==plot.cropId&&farmPlantMature[i]==ripe){
    farmPlants[i].gameObject.SetActive(true);
    ScaleCrop(i,plot,now,ripe);
    continue;
   }
   if(farmPlants[i]!=null)Destroy(farmPlants[i].gameObject);
   int kind=plot.cropId==FarmCrop.Pig?1:plot.cropId==FarmCrop.Fruit?2:plot.cropId=="wheat"?3:plot.cropId=="corn"?4:plot.cropId=="radish"?5:0;
   Transform plant=Instantiate(farmPrefabs[kind,ripe?1:0],transform);
   plant.gameObject.SetActive(true);plant.position=FarmWorldPosition(i)+V.up*.14f;
   farmPlants[i]=plant;farmPlantKinds[i]=plot.cropId;farmPlantMature[i]=ripe;ScaleCrop(i,plot,now,ripe);
  }
 }
}
