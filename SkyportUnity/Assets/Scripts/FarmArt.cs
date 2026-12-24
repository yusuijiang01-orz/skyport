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
    foreach(int side in new[]{-1,1})f.Ball(b+V.up*h*.6f+V.right*.11f*side,new V(.18f,.05f,.066f),leaf,8,0,Quaternion.Euler(0,0,side*40));
    if(mature)f.Ball(b+V.up*(crop=="radish"?.1f:h),crop=="wheat"?new V(.07f,.21f,.07f):new V(.13f,.2f,.13f),Hex(crop=="radish"?0xe54b64:0xffc540),10);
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
   f.Pipe(V.zero,V.up*h,.09f,.065f,Hex(0x825334),8);
   f.Ball(V.up*h,new V(mature?.47f:.24f,mature?.39f:.22f,mature?.43f:.24f),leaf,12);
   if(mature)foreach(int side in new[]{-1,1})f.Ball(new V(side*.25f,.83f,.12f),V.one*.12f,Hex(0xf2a33c),10);
  }else{
   f.Pipe(V.zero,V.up*(mature?.55f:.33f),.043f,.037f,Hex(0x487b3c),7);
   foreach(int side in new[]{-1,1}){
    f.Ball(new V(side*.17f,.16f,.025f),new V(.25f,.095f,.16f),leaf,10,0,Quaternion.Euler(0,0,side*17));
   }
   if(mature)f.Ball(new V(0,.31f,.06f),new V(.34f,.29f,.33f),Hex(0xf39b37),12);
  }
 }

 void BuildFarmArt(){
  var ground=new Form();
  for(int i=0;i<FarmState.PlotCount;i++)ground.Block(FarmWorldPosition(i)+V.up*.07f,new V(1.28f,.14f,1.28f),Hex(0x70513a));
  ground.Finish("Nine garden beds",transform,earth);
  var border=new Form();
  for(int j=-1;j<=1;j+=2){
   border.Block(V.forward*j*.68f,new V(1.4f,.036f,.04f),mint);
   border.Block(V.right*j*.68f,new V(.04f,.036f,1.4f),mint);
  }
  edge=border.Finish("Active plot",transform,toon);edge.gameObject.SetActive(false);
  var barrel=new Form();barrel.Pipe(V.zero,V.up*.65f,.31f,.37f,brown,14);
  barrel.Pipe(V.up*.65f,V.up*.67f,.33f,.33f,Hex(0x53bfdf),14);
  barrel.Finish("Water barrel",transform,toon).position=At(-9.45f,-15.75f);
  for(int i=0;i<9;i++){
   centers[i]=FarmWorldPosition(i);
   foreach(bool moist in new[]{true,false}){
    var bed=new Form();
    for(int j=-2;j<=2;j++)bed.Block(V.right*j*.25f,new V(.229f,.06f,1.26f),Hex(moist?0x402e27:0xb27442));
    var t=bed.Finish("Furrows",transform,earth);t.position=centers[i]+V.up*.14f;
    if(moist)wet[i]=t;else soil[i]=t;
   }
  }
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
    if(farmPlants[i]!=null)farmPlants[i].gameObject.SetActive(false);
    farmPlantKinds[i]="";continue;
   }
   bool ripe=plot.Status(now)==FarmStatus.Mature;
   if(farmPlants[i]!=null&&farmPlantKinds[i]==plot.cropId&&farmPlantMature[i]==ripe){
    farmPlants[i].gameObject.SetActive(true);
    farmPlants[i].localScale=V.one*(ripe?1:plot.dry?.4f:Clamp(1-(plot.readyAtMs-now)/130000f,.5f,1));
    continue;
   }
   if(farmPlants[i]!=null)Destroy(farmPlants[i].gameObject);
   int kind=plot.cropId==FarmCrop.Pig?1:plot.cropId==FarmCrop.Fruit?2:plot.cropId=="wheat"?3:plot.cropId=="corn"?4:plot.cropId=="radish"?5:0;
   Transform plant=Instantiate(farmPrefabs[kind,ripe?1:0],transform);
   plant.gameObject.SetActive(true);plant.position=FarmWorldPosition(i)+V.up*.14f;
   farmPlants[i]=plant;farmPlantKinds[i]=plot.cropId;farmPlantMature[i]=ripe;
  }
 }
}
