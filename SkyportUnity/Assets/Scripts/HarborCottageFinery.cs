using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 Light parkHouseLight;
 void CreateCottageFinery(Transform house){
  Color red=Hex(0xb53642),green=Hex(0x27634c),gold=Hex(0xf0c96d),wood=Hex(0x956444),white=Hex(0xffe9d0),ink=Hex(0x3a2e2b);
  var objects=new Form();var glass=new Form();
  var decor=new Form();Color beam=ink,g=gold,creamStone=white;
  // Seating, woven rug, painted cabinet and sculpted seasonal figurines.
  decor.Block(new V(.12f,.29f,-2.08f),new V(2.20f,.46f,.92f),wood);
  for(int i=0;i<3;i++){
   CarEll(decor,new V(-.59f+i*.71f,.55f,-2.03f),new V(.387f,.16f,.396f),red,24);
   var pillow=new Form();CarEll(pillow,V.zero,new V(.244f,.208f,.14f),i==1?green:creamStone,20);
   CarStar(pillow,new V(0,0,.14f),V.right,V.up,.097f,g);
   Loose(pillow,"Velvet cushion",new V(-.59f+i*.71f,.895f,-2.202f),false,cottageCloth);
  }
  decor.RoundProp(new V(.12f,.85f,-2.42f),new V(1.1f,.36f,.18f),red,24);
  decor.Block(new V(-1.51f,.57f,2.15f),new V(2.0f,1.12f,.71f),wood);decor.Block(new V(-1.51f,1.17f,2.15f),new V(2.1f,.10f,.80f),beam);
  for(int i=0;i<5;i++){float x=-2.20f+i*.34f;decor.Block(new V(x,.64f,1.78f),new V(.31f,.82f,.08f),wood*1.11f);decor.RoundProp(new V(x,.68f,1.72f),V.one*.055f,g,14);
   if(i<3){decor.PropPipe(new V(x,1.22f,2.07f),new V(x,1.30f,2.07f),.13f,.13f,g,20);}
   else {decor.PropPipe(new V(x,1.22f,2.11f),new V(x,1.50f,2.11f),.11f,.11f,i==3?red:green,16);decor.RoundProp(new V(x,1.57f,2.11f),V.one*.12f,creamStone,20);decor.PropPipe(new V(x,1.62f,2.11f),new V(x,1.77f,2.11f),.13f,.075f,red,16);}
  }
  decor.Finish("Cabinet and sofa",parkInterior,cottageOak);
  var glassMat=new Material(Resources.Load<Shader>("ParkGlass"));glassMat.SetColor("_Tint",new Color(.68f,.85f,.93f,.085f));
  foreach(int s in new[]{-1,1})foreach(float x in new[]{-1.61f,1.61f})
   glass.Block(new V(x,1.65f,s*2.74f),new V(1.63f,1.46f,.012f),Color.white);
  glass.Finish("Clear cottage window glazing",house,glassMat);
  var domeMat=new Material(glassMat);domeMat.SetColor("_Tint",new Color(.78f,.91f,.96f,.22f));
  for(int i=0;i<3;i++){
   var globe=new Form();var domes=new Form();float x=-2.20f+i*.34f;V p=new(x,1.30f,2.07f);
   globe.PropPipe(p,p+V.up*.045f,.115f,.115f,white,24);
   if(i==0){
    globe.RoundProp(p+V.up*.08f,V.one*.055f,white,18);globe.RoundProp(p+V.up*.16f,V.one*.042f,white,18);globe.PropPipe(p+V.up*.18f,p+V.up*.215f,.047f,.037f,ink,12);
   }else if(i==1){
    for(int k=0;k<3;k++)globe.PropPipe(p+V.up*(.04f+k*.05f),p+V.up*(.12f+k*.05f),.077f-.018f*k,.006f,green,12);
   }else{
    globe.Block(p+V.up*.10f,new V(.105f,.105f,.08f),wood);globe.Block(p+V.up*.16f,new V(.13f,.045f,.10f),red,Quaternion.Euler(0,0,20));
   }
   domes.Ball(p+V.up*.115f,V.one*.145f,Color.white,32);
   var pivot=Loose(globe,"Snow globe",V.zero,false,cottageCloth);
   domes.Finish("Glass",pivot,domeMat).localPosition=-pivot.localPosition;
  }
  // Narrow wall shelf sits above the cabinet without blocking the room.
  objects.Block(new V(-1.55f,1.88f,2.45f),new V(2.35f,.08f,.45f),wood);
  foreach(float x in new[]{-2.51f,-.59f})objects.Beam(new V(x,1.54f,2.62f),new V(x,1.84f,2.28f),.065f,wood);
  // Gingerbread figures, white icing on a carved wooden tray.
  objects.RoundProp(new V(-2.25f,1.96f,2.38f),new V(.36f,.035f,.19f),gold,24);
  for(int i=0;i<3;i++){
   V p=new(-2.47f+i*.21f,2.09f,2.35f);Color biscuit=Hex(0xc58046);
   objects.RoundProp(p,new V(.057f,.076f,.025f),biscuit,20);objects.RoundProp(p+V.up*.09f,new V(.048f,.048f,.027f),biscuit,20);
   foreach(float side in new[]{-1f,1f}){objects.Beam(p+new V(side*.034f,.02f,0),p+new V(side*.072f,-.014f,0),.037f,biscuit);objects.Beam(p+new V(side*.023f,-.041f,0),p+new V(side*.038f,-.098f,0),.04f,biscuit);objects.RoundProp(p+new V(side*.015f,.093f,-.024f),V.one*.009f,white,12);}
   objects.RoundProp(p+new V(0,.01f,-.025f),V.one*.012f,white,12);
  }
  // Hand painted nutcracker: boots, buttons, epaulettes, face, hair and hat.
  var soldier=new Form();
  V n0=new(-1.52f,1.94f,2.36f);
  foreach(float s in new[]{-1f,1f}){
   soldier.Block(n0+new V(s*.043f,.052f,0),new V(.073f,.11f,.075f),ink);
   soldier.PropPipe(n0+new V(s*.047f,.10f,0),n0+new V(s*.047f,.20f,0),.033f,.033f,white,12);
   soldier.PropPipe(n0+new V(s*.11f,.19f,0),n0+new V(s*.11f,.34f,0),.029f,.029f,red,12);
   soldier.RoundProp(n0+new V(s*.112f,.33f,0),new V(.05f,.024f,.04f),gold,16);
  }
  soldier.Block(n0+V.up*.275f,new V(.15f,.17f,.093f),red);
  for(int i=0;i<3;i++)soldier.RoundProp(n0+new V(0,.22f+i*.045f,-.05f),V.one*.013f,gold,12);
  soldier.RoundProp(n0+V.up*.398f,new V(.079f,.079f,.067f),white,24);soldier.PropPipe(n0+V.up*.465f,n0+V.up*.58f,.085f,.071f,ink,20);
  soldier.PropPipe(n0+V.up*.47f,n0+V.up*.49f,.087f,.087f,gold,20);
  foreach(float s in new[]{-1f,1f})soldier.RoundProp(n0+new V(s*.026f,.410f,-.062f),V.one*.012f,ink,12);
  soldier.RoundProp(n0+new V(0,.379f,-.06f),new V(.048f,.022f,.016f),ink,18);
  Loose(soldier,"Nutcracker",V.zero,false,cottageCloth);
  // Candy cane, two brass bells, miniature snowman, books and gift blocks.
  var stickArt=new Form();
  V cane=new(-.90f,2.04f,2.38f);
  for(int i=0;i<12;i++){float a=i*PI/12,b=(i+1)*PI/12;V C(float t)=>cane+new V(.13f*Cos(t),.17f+.13f*Sin(t),0);stickArt.PropPipe(C(a),C(b),.025f,.025f,i%2==0?red:white,12,false);}
  for(int i=0;i<7;i++)stickArt.PropPipe(cane+new V(.13f,i*.025f,0),cane+new V(.13f,(i+1)*.025f,0),.025f,.025f,i%2==0?red:white,12);
  Loose(stickArt,"Candy cane",V.zero,false,cottageCloth);
  foreach(float x in new[]{-.72f,-.45f}){V p=new(x,1.97f,2.39f);objects.PropPipe(p,p+V.up*.105f,.085f,.042f,gold,24);objects.RoundProp(p+V.up*.13f,V.one*.035f,gold,16);}
  var snowman=new Form();
  V sm=new(.71f,.19f,2.05f);snowman.RoundProp(sm,V.one*.12f,white,24);snowman.RoundProp(sm+V.up*.17f,V.one*.086f,white,24);snowman.PropPipe(sm+V.up*.24f,sm+V.up*.32f,.09f,.065f,ink,20);
  snowman.PropPipe(sm+new V(0,.17f,-.07f),sm+new V(0,.165f,-.125f),.019f,.003f,Hex(0xf49b45),12);
  Loose(snowman,"Snowman",V.zero,false,cottageCloth);
  for(int i=0;i<5;i++)objects.Block(new V(.65f+i*.12f,.07f,2.36f),new V(.10f,.14f+i*.018f,.28f),i%2==0?red:green);
  objects.Finish("Handcrafted seasonal ornaments",parkInterior,cottageCloth);
  parkHouseLight=Node("Warm cottage glow",parkInterior,new V(1.86f,1.24f,-.55f)).gameObject.AddComponent<Light>();
  parkHouseLight.type=LightType.Point;parkHouseLight.range=4.3f;parkHouseLight.color=new Color(1,.73f,.45f);parkHouseLight.intensity=.7f;parkHouseLight.shadows=LightShadows.None;parkHouseLight.enabled=false;
 }
}
