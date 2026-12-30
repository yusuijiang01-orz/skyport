using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Carousel craftsmanship: continuous indexed forms, distinct enamel, timber and brass finishes.
 static V CarouselPolar(float a,float radius,float y)=>new V(Sin(a)*radius,y,Cos(a)*radius);
 static void CarProfile(Form f,int sides,System.Func<int,float,V> position,int rings,System.Func<int,float,Color> color){
  int start=f.pts.Count;
  for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){
   float a=2*PI*i/sides;f.Add(position(j,a),color(j,a),i/(float)sides,j/(float)(rings-1));
   if(j>0){int u=start+j*sides+i,v=start+j*sides+(i+1)%sides;f.Join(u-sides,v-sides,v,u);}
  }
 }
 static void CarLathe(Form f,Color c,int sides,params (float y,float r)[] profile){
  CarProfile(f,sides,(j,a)=>CarouselPolar(a,profile[j].r,profile[j].y),profile.Length,(j,a)=>c);
 }
 static void CarEll(Form f,V center,V size,Color c,int n=24,Quaternion q=default,Color? shade=null){
  if(q==default)q=Quaternion.identity;
  float extent=Max(size.x,Max(size.y,size.z));
  n=Min(n,extent>.5f?40:extent>.24f?20:extent>.12f?16:extent>.07f?12:8);
  int rings=n/2-1,first=f.pts.Count;
  CarProfile(f,n,(j,a)=>{
   float v=PI*((j+1f)/(rings+1f)-.5f);
   return center+q*new V(size.x*Cos(v)*Sin(a),size.y*Sin(v),size.z*Cos(v)*Cos(a));
  },rings,(j,a)=>shade.HasValue?Color.Lerp(shade.Value,c,SmoothStep(0,1,(j+1f)/(rings*.81f))):c);
  int bottom=f.Add(center-q*V.up*size.y,shade??c),top=f.Add(center+q*V.up*size.y,c),last=first+(rings-1)*n;
  for(int i=0;i<n;i++){int k=(i+1)%n;f.Tri(bottom,first+k,first+i);f.Tri(top,last+i,last+k);}
 }
 static void CarTube(Form f,System.Func<float,V> curve,float radius,Color color,int segments=20,int sides=8,float endRadius=-1){
  int first=f.pts.Count;V oldU=V.zero;
  for(int j=0;j<=segments;j++){
   float t=j/(float)segments;V p=curve(t),dir=(curve(Min(1,t+.001f))-curve(Max(0,t-.001f))).normalized;
   V u=j==0?V.Cross(dir,Abs(dir.y)>.92f?V.forward:V.up).normalized:(oldU-dir*V.Dot(oldU,dir)).normalized;
   if(u.sqrMagnitude<.01f)u=V.Cross(dir,V.right).normalized;oldU=u;V v=V.Cross(dir,u);
   float r=endRadius<0?radius:Lerp(radius,endRadius,t);
   for(int i=0;i<sides;i++){float a=i*2*PI/sides;f.Add(p+r*(u*Cos(a)+v*Sin(a)),color,t,i/(float)sides);}
   if(j>0)for(int i=0;i<sides;i++){int k=first+j*sides+i,l=first+j*sides+(i+1)%sides;f.Join(k-sides,l-sides,l,k);}
  }
 }
 static V CarBezier(V a,V b,V c,V d,float t){float u=1-t;return a*u*u*u+b*3*u*u*t+c*3*u*t*t+d*t*t*t;}
 // The same superellipse drives the undertray, raised rear wings, rolled lip and footwell.
 // The passenger's hips, heel targets and grips all stay in the original seat frame.
 static V CarHull(float a,float width,float nose,float tail,float y,float rise){
  float x=Sin(a),z=Cos(a),k=Pow(Pow(Abs(x),3.3f)+Pow(Abs(z),3.3f),-1f/3.3f);
  z*=k*(z>0?nose:tail);
  float bow=SmoothStep(0,1,(z-.25f)/.60f),back=SmoothStep(0,1,(-z-.055f)/.60f);
  return new V(width*x*k*(1-.145f*bow),y+rise*(.51f*back+.095f*bow),z);
 }
 static void CarStar(Form f,V center,V right,V up,float radius,Color c){
  V normal=V.Cross(right,up);
  int peak=f.Add(center+normal*(radius*.26f),c);
  for(int j=0;j<10;j++){
   float a=j*PI/5,r=j%2==0?radius:radius*.46f;
   f.Add(center+(right*Sin(a)+up*Cos(a))*r,j%2==0?c:Color.Lerp(c,Hex(0x9a4d1d),.32f));
  }
  for(int j=0;j<10;j++)f.Tri(peak,peak+1+(j+1)%10,peak+1+j);
 }
 static V CarouselGrip(float side)=>new V(.25f*side,1.09f,.21f);
 static void SeatShell(Form f,Form trim,Color body,Color accent,Color cushion,Color gold){
  Color cream=Hex(0xffe5ad),shadow=Color.Lerp(body,Hex(0x693722),.36f),lining=Color.Lerp(accent,Hex(0x301835),.48f);
  // Width, front/rear reach, sill height, and how far each section rises into the back.
  var sections=new (float w,float front,float rear,float y,float lift,Color tint)[]{
   (.04f,.08f,.06f,.269f,0,lining),(.45f,1.26f,.67f,.269f,0,lining),
   (.527f,1.366f,.724f,.288f,0,accent),(.564f,1.414f,.753f,.324f,0,accent),
   (.571f,1.427f,.757f,.355f,0,cream),(.567f,1.419f,.751f,.382f,0,cream),
   (.557f,1.395f,.741f,.398f,0,shadow),(.584f,1.283f,.761f,.45f,.10f,body),
   (.604f,1.128f,.772f,.538f,.44f,body),(.600f,.98f,.757f,.618f,.86f,body),
   (.577f,.915f,.742f,.653f,1,body),(.548f,.871f,.721f,.662f,1,cream),
   (.514f,.834f,.679f,.644f,.985f,cream),(.495f,.79f,.615f,.596f,.93f,accent),
   (.464f,.736f,.561f,.481f,.45f,lining),(.417f,.725f,.538f,.341f,.018f,lining),
   (.32f,.68f,.476f,.32f,0,lining),(.04f,.09f,.07f,.32f,0,lining)
  };
  int first=f.pts.Count;
  const int sides=48;
  CarProfile(f,sides,(j,a)=>{var s=sections[j];return CarHull(a,s.w,s.front,s.rear,s.y,s.lift);},sections.Length,(j,a)=>sections[j].tint);
  int end=first+sides*(sections.Length-1);
  for(int i=1;i<sides-1;i++){f.Tri(first,first+i+1,first+i);f.Tri(end,end+i,end+i+1);}
  CarTube(trim,t=>CarHull(2*PI*t,.574f,.913f,.744f,.653f,1),.022f,gold,48,7);
  CarTube(trim,t=>CarHull(2*PI*t,.573f,1.425f,.756f,.337f,0),.013f,gold,48,6);

  // Rounded seat pan and a sprung, channelled backrest with a contrasting welt.
  CarEll(f,new V(0,.471f,-.158f),new V(.485f,.143f,.392f),cushion,24);
  V Back(float a,float r,float d){
   float s=Sin(a),c=Cos(a),scale=r*Pow(Pow(Abs(s),3)+Pow(Abs(c),3),-1f/3);
   float x=-.44f*scale*s,y=.316f*scale*c;
   return new V(x,.844f+y,-.477f-.14f*y+.36f*x*x+d-.012f*Cos(9*PI*x)*r);
  }
  float[] radii={.01f,.72f,.97f,1,.97f,.78f,.38f,.012f};
  float[] depth={-.107f,-.096f,-.061f,0,.054f,.093f,.105f,.106f};
  CarProfile(f,24,(j,a)=>Back(a,radii[j],depth[j]),radii.Length,(j,a)=>j<3?lining:cushion);
  CarTube(f,t=>Back(2*PI*t,.951f,.061f),.013f,cream,36,6);

  // A sliding socket ties the shell to the spiral drive pole at local Z = -0.64.
  V axle=new V(0,0,-.64f);
  trim.PropPipe(axle+V.up*1.066f,axle+V.up*1.196f,.128f,.108f,gold,16);
  trim.PropPipe(axle+V.up*1.18f,axle+V.up*1.215f,.124f,.122f,gold,16);
  foreach(float side in new[]{-1f,1f}){
   V Side(float x,float y,float z)=>new V(side*x,y,z);
   // The high shoulders sweep into the low step-in beside the rider.
   CarTube(trim,t=>CarBezier(Side(.479f,.82f,-.605f),Side(.622f,.54f,-.445f),Side(.603f,.432f,.07f),Side(.561f,.51f,.616f),t),.017f,gold,16,6,.009f);
   V badge=Side(.587f,.606f,-.333f);
   CarEll(f,badge,new V(.046f,.138f,.138f),accent,16);
   CarTube(trim,t=>badge+Side(.018f,.141f*Sin(2*PI*t),.141f*Cos(2*PI*t)),.018f,gold,24,6);
   CarStar(trim,badge+Side(.044f,0,0),V.back*side,V.up,.107f,cream);
   CarEll(trim,Side(.53f,.673f,.336f),new V(.061f,.064f,.070f),gold,12);
   V grip=CarouselGrip(side),outward=V.right*side;
   CarTube(trim,t=>CarBezier(Side(.53f,.672f,.336f),Side(.528f,.924f,.29f),grip+outward*.217f,grip+outward*.084f,t),.031f,gold,12,8);
   f.PropPipe(grip-outward*.087f,grip+outward*.087f,.045f,.045f,lining,12);
  }
  trim.PropPipe(CarouselGrip(-1),CarouselGrip(1),.029f,.029f,gold,12);
 }
 // Local coordinates on the globe are expressed in radii. A relief offset follows
 // the surface normal, including at the ends of the smile and the sides of the eyes.
 const float CarHeadRadius=.535f;
 static readonly V carHeadCenter=new V(0,.81f,1.08f);
 static readonly Quaternion carFaceTilt=Quaternion.Euler(-8,0,0);
 static V CarFace(float x,float y,float height=0){
  return carHeadCenter+carFaceTilt*new V(x,y,Sqrt(Max(0,1-x*x-y*y)))*(CarHeadRadius+height);
 }
 static void CarBand(Form f,float width,System.Func<float,float> bottom,System.Func<float,float> top,float relief,Color c,int rows){
  const int columns=28;
  for(int j=0;j<=rows;j++)for(int i=0;i<=columns;i++){
   float x=Sin(PI*(i/(float)columns-.5f)),v=j/(float)rows;
   int k=f.Add(CarFace(x*width,Lerp(bottom(x),top(x),v),relief),c);
   if(i>0&&j>0)f.Join(k-columns-2,k-columns-1,k,k-1);
  }
 }
 static void CarTear(Form f,float side){
  // A tapered solid with its point buried in the eye crease and its bulb beyond the cheek.
  V Drop(float t,float angle){
   float r=.554f*t*Sqrt(1-t);
   V p=new V(side*(.622f+.405f*t),.158f-.695f*t,.81f-.426f*t);
   p+=r*new V(side*.865f*Cos(angle),.5f*Cos(angle),side*Sin(angle));
   return carHeadCenter+carFaceTilt*p*CarHeadRadius;
  }
  const int n=16,rings=11;
  float Level(int j)=>.5f-.5f*Cos(PI*(j+1)/(rings+1));
  int first=f.pts.Count;
  Color light=Hex(0x62eaff),water=Hex(0x079eea),baseBlue=Hex(0x155aca);
  CarProfile(f,n,(j,a)=>Drop(Level(j),a),rings,(j,a)=>
   Color.Lerp(Color.Lerp(light,water,Level(j)),baseBlue,Clamp01(Level(j)*.74f-.45f*Cos(a))));
  int tip=f.Add(Drop(0,0),light),baseIndex=f.Add(Drop(1,0),baseBlue),last=first+n*(rings-1);
  for(int i=0;i<n;i++){int k=(i+1)%n;f.Tri(tip,first+k,first+i);f.Tri(baseIndex,last+i,last+k);}
  CarTube(f,t=>Drop(.32f+.34f*t,side*(1.04f+.13f*Sin(t*PI))),.012f,Hex(0xe6ffff),9,6,.006f);
  CarEll(f,Drop(.765f,side*1.24f),V.one*.014f,Hex(0xc1faff),8);
 }
 static void CarLaugh(Form f,Color ink){
  // The open smile, tooth band and tongue share a sphere, with their own curved boundaries.
  CarBand(f,.625f,u=>-.046f-.72f*Pow(1-u*u,.74f),u=>-.016f-.082f*(1-u*u),.007f,Hex(0x47202a),10);
  CarBand(f,.562f,u=>-.087f-.228f*Pow(1-u*u,.67f),u=>-.065f-.070f*(1-u*u),.014f,Hex(0xfff9e9),4);
  CarBand(f,.34f,u=>-.565f-.154f*(1-u*u),u=>-.552f+.094f*(1-u*u),.015f,Hex(0xff6176),4);
  foreach(float s in new[]{-1f,1f}){
   V Eye(float t)=>CarFace(s*(.165f+.534f*t),.12f+.192f*Sin(t*PI)+.012f*t,.008f);
   CarTube(f,Eye,.035f,ink,18,10,.031f);
   CarEll(f,Eye(0),V.one*.035f,ink,10);
   CarTube(f,t=>CarFace(s*(.218f+.463f*t),.522f+.103f*Sin(t*PI)-.074f*t,.004f),.019f,Hex(0x8c4415),14,8,.009f);
   CarTear(f,s);
  }
 }
 static void CarHeart(Form f,float side){
  int first=f.pts.Count;
  const int n=32,rings=6;
  Color red=Hex(0xed1847);
  CarProfile(f,n,(j,a)=>{
   float r=1-j/(float)rings;
   float x=-.269f*Sin(a)*Sin(a)*Sin(a),y=.0173f*(13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a));
   return CarFace(side*.382f+r*x,.216f+r*y,.004f+.036f*(1-r*r));
  },rings,(j,a)=>Color.Lerp(Hex(0x9f1238),red,Min(1,j*.68f)));
  int center=f.Add(CarFace(side*.382f,.216f,.04f),red),last=first+n*(rings-1);
  for(int i=0;i<n;i++)f.Tri(center,last+i,last+(i+1)%n);
  CarTube(f,t=>CarFace(side*.382f-.18f+.087f*t,.303f+.062f*Sin(t*1.6f),.034f),.01f,Hex(0xffb6c9),8,6,.005f);
 }
 static void CarExpression(Form f,Form trim,int id,Color color,Color gold){
  Color ink=Hex(0x331f2c),pink=Hex(0xf78492),white=Hex(0xfff9ed),blue=Hex(0x204071);
  Color shade=Color.Lerp(color,id==5?Hex(0x25836b):id==6?Hex(0x91778c):Hex(0xdb5811),.48f);
  CarEll(f,carHeadCenter,V.one*CarHeadRadius,color,id==0?40:32,default,shade);
  if(id==0){CarLaugh(f,ink);return;}

  // Elliptical parts use the tangent frame at their contact point.
  void Spot(float x,float y,V size,Color tint,float lift=0,float roll=0){
   var p=CarFace(x,y,lift);
   var q=Quaternion.FromToRotation(V.forward,p-carHeadCenter)*Quaternion.Euler(0,0,roll);
   CarEll(f,p,size,tint,16,q);
  }
  foreach(float s in new[]{-1f,1f}){
   if(id==2)CarHeart(f,s);
   if(id==3){
    Spot(s*.373f,.182f,new V(.202f,.138f,.058f),ink,0,-s*8);
    Spot(s*.373f,.182f,new V(.167f,.104f,.04f),Hex(0x132855),.027f,-s*8);
    CarTube(f,t=>CarFace(s*.37f-.072f+.14f*t,.141f+.152f*t,.066f),.01f,Hex(0x8cdee8),6,6);
    CarTube(f,t=>CarFace(s*(.65f+.223f*t),.31f-.012f*t,.014f),.025f,ink,7,8);
   }
   if(id==4){
    V Ear(float t,float a,float r)=>carHeadCenter+new V(s*(.308f+.120f*t)+.181f*r*Sin(a),.26f+.362f*t,.014f+.13f*r*Cos(a));
    CarProfile(f,16,(j,a)=>Ear(j/6f,a,1-.98f*j/6f),7,(j,a)=>j>=2&&j<=5&&Cos(a)>.62f?pink:color);
    for(int w=0;w<2;w++)CarTube(f,t=>CarFace(s*(.45f+.37f*t),-.19f-w*.137f+(.063f-.12f*w)*t,.006f),.013f,ink,9,6,.006f);
    Spot(s*.148f,-.236f,new V(.103f,.077f,.044f),white);
   }
   if(id==5){
    V p=carHeadCenter+new V(s*.291f,.385f,.13f);
    CarEll(f,p,V.one*.192f,color,16);
    CarEll(f,p+new V(0,.017f,.098f),new V(.146f,.145f,.115f),white,16);
    CarEll(f,p+new V(-s*.022f,.023f,.199f),new V(.074f,.09f,.034f),ink,12);
    CarEll(f,p+new V(-s*.022f-.021f,.058f,.227f),V.one*.021f,white,8);
    Spot(s*.113f,.20f,new V(.014f,.024f,.014f),Hex(0x328152));
    Spot(s*.58f,-.045f,new V(.08f,.039f,.016f),pink);
   }
   if(id==6)CarEll(f,carHeadCenter+new V(s*.376f,.377f,0),new V(.18f,.177f,.133f),ink,16);
   if(id==4||id==6){
    if(id==6)Spot(s*.362f,.167f,new V(.133f,.164f,.042f),ink,.003f,-s*33);
    float d=id==4?.012f:.048f;
    Spot(s*.347f,.18f,new V(.059f,.08f,.032f),Hex(0x22172e),d);
    Spot(s*.347f-.043f,.231f,V.one*.018f,white,d+.026f);
   }
   if(id==7){
    CarEll(f,new V(s*.443f,.603f,.846f),new V(.112f,.283f,.216f),Hex(0xb93447),16,Quaternion.Euler(-22,0,s*20));
    Spot(s*.277f,.407f,new V(.049f,.075f,.028f),ink);
    Spot(s*.256f,.45f,V.one*.017f,white,.022f);
   }
  }
  if(id==3)CarTube(f,t=>CarFace(.242f*t-.121f,.205f+.023f*Sin(PI*t),.017f),.024f,ink,8,8);
  if(id==4||id==6){
   float h=id==4?-.135f:-.171f;
   Spot(0,h,new V(.066f,.042f,.038f),id==4?Hex(0xa74753):ink,.029f);
   foreach(float s in new[]{-1f,1f})CarTube(f,t=>CarFace(s*.228f*t,h-.103f-.087f*Sin(PI*t),id==4?.047f:.008f),.015f,ink,10,6);
  }else if(id==7){
   Spot(0,-.125f,new V(.234f,.234f,.081f),blue);
   CarTube(trim,t=>CarFace(.407f*Sin(2*PI*t),-.125f+.407f*Cos(2*PI*t),.033f),.031f,gold,28,8);
   CarTube(f,t=>CarFace(-.246f+.156f*t,-.096f+.173f*t,.075f),.02f,Hex(0x89e8ff),6,6);
   CarEll(f,CarFace(.105f,-.259f,.074f),V.one*.025f,white,8);
  }else if(id==2){
   CarBand(f,.415f,u=>-.195f-.366f*(1-u*u),u=>-.179f-.045f*(1-u*u),.009f,ink,6);
   CarBand(f,.235f,u=>-.428f-.094f*(1-u*u),u=>-.412f+.049f*(1-u*u),.018f,pink,3);
  }else CarTube(f,t=>CarFace(Lerp(-.422f,.422f,t),-.187f-.213f*Sin(PI*t),.006f),.026f,ink,20,8);
 }
 static void CarUnicorn(Form f,Form trim,Color coat,Color gold){
  Color pink=Hex(0xf786a9),sky=Hex(0x64cddd),ink=Hex(0x382440);
  // Loft the neck into the brow, then carry the mane down the back of the neck.
  var shape=new (float h,float z,float w,float d)[]{
   (.38f,1.025f,.25f,.255f),(.53f,1.005f,.35f,.316f),(.83f,.89f,.297f,.251f),
   (1.065f,.968f,.318f,.299f),(1.184f,1.006f,.30f,.269f),(1.267f,1,.223f,.199f),(1.31f,1,.01f,.01f)
  };
  CarProfile(f,24,(j,a)=>{var r=shape[j];return new V(Sin(a)*r.w,r.h,r.z+Cos(a)*r.d);},shape.Length,(j,a)=>coat);
  CarEll(f,new V(0,1.02f,1.132f),new V(.352f,.271f,.371f),coat,24,Quaternion.Euler(20,0,0));
  CarEll(f,new V(0,.914f,1.366f),new V(.293f,.175f,.214f),Hex(0xffb4be),20);
  V horn=new V(0,1.198f,1.18f),tip=new V(0,1.54f,1.30f);
  trim.PropPipe(horn,tip,.094f,.011f,gold,16);
  CarTube(trim,t=>V.Lerp(horn,tip,t)+.094f*(1-t)*new V(Sin(7*PI*t),0,Cos(7*PI*t)),.013f,Hex(0xffdc85),32,6,.006f);
  foreach(float s in new[]{-1f,1f}){
   Quaternion ear=Quaternion.Euler(-9,0,-s*23);
   CarEll(f,new V(s*.213f,1.25f,.923f),new V(.10f,.175f,.078f),coat,16,ear);
   CarEll(f,new V(s*.225f,1.275f,.965f),new V(.059f,.115f,.041f),pink,14,ear);
   CarEll(f,new V(s*.268f,1.093f,1.276f),new V(.061f,.084f,.059f),ink,12);
   CarEll(f,new V(s*.279f,1.121f,1.326f),V.one*.018f,Color.white,8);
   CarEll(f,new V(s*.119f,.964f,1.552f),new V(.031f,.024f,.016f),Hex(0xb45874),10);
  }
  for(int j=0;j<6;j++){
   float t=j/5f;
   CarEll(f,new V(-.161f-.103f*Sin(t*PI),1.28f-.602f*t,.818f-.125f*Sin(t*PI)),new V(.159f,.134f,.15f),Color.Lerp(pink,sky,t),14,Quaternion.Euler(0,0,-28));
  }
 }
 void CreateCarousel(){
  const int bays=16;
  float h=CapitalOrigin.y;var root=Node("Gilded storybook carousel",parkRoot,carouselCenter+V.up*h);
  Color red=Hex(0x832439),gold=Hex(0xba813c),paleGold=Hex(0xe4b768),ivory=Hex(0xe9d6b2),blue=Hex(0x205275),deepBlue=Hex(0x163a59),wood=Hex(0x805034),dark=Hex(0x4f2930);
  var enamelFinish=ParkFinish(.08f,.48f,.018f,.19f);var brassFinish=ParkFinish(.48f,.56f,.016f,.20f);var timberFinish=ParkFinish(.012f,.25f,.032f,.14f);
  var baseArt=new Form();var baseGold=new Form();
  CarLathe(baseArt,ivory,96,(0,4.79f),(.04f,4.9f),(.14f,4.90f),(.18f,4.83f),(.21f,4.78f),(.22f,.01f));
  CarLathe(baseGold,gold,96,(.045f,4.905f),(.075f,4.92f),(.105f,4.905f));
  CarLathe(baseGold,gold,96,(.173f,4.835f),(.195f,4.85f),(.212f,4.79f));
  baseArt.Finish("Ivory plinth",root,enamelFinish);baseGold.Finish("Bronze foundation mouldings",root,brassFinish);
  var plat=new Form();var edge=new Form();var floor=new Form();
  CarLathe(plat,red,96,(.22f,4.76f),(.26f,4.79f),(.41f,4.79f),(.46f,4.70f),(.47f,4.49f));
  CarLathe(edge,gold,96,(.245f,4.80f),(.272f,4.82f),(.30f,4.80f));
  CarLathe(edge,paleGold,96,(.414f,4.80f),(.443f,4.80f),(.466f,4.72f));
  // Radial parquet with a narrow dark seam and alternating grain-toned boards.
  CarLathe(floor,Hex(0x563621),96,(.479f,4.69f),(.479f,.001f));
  for(int i=0;i<96;i++){float a=i*2*PI/96,b=(i+1)*2*PI/96;float rr=4.69f;
   Color c=Color.Lerp(wood,Hex(0xb98150),.19f+.16f*Sin(i*2.41f)+.09f*Cos(i*.81f));
   floor.Quad(CarouselPolar(a+.002f,.02f,.48f),CarouselPolar(a+.002f,rr,.48f),CarouselPolar(b-.002f,rr,.48f),CarouselPolar(b-.002f,.02f,.48f),c);
  }
  for(int k=0;k<32;k++){float a=(k+.5f)*2*PI/32;Quaternion q=Quaternion.Euler(0,a*Rad2Deg,0);
   V P(float x,float y,float z)=>q*new V(x,y,z);
   CarTube(edge,t=>P(Lerp(-.33f,.33f,t),.355f+.047f*Sin(t*2*PI),4.797f),.015f,paleGold,10,6);
   CarEll(edge,P(0,.355f,4.81f),new V(.034f,.046f,.025f),gold,12,q);
  }
  carouselDeck=plat.Finish("Rotating lacquer platform",root,enamelFinish);edge.Finish("Gilded rim inlays",carouselDeck,brassFinish);floor.Finish("Radial walnut parquet",carouselDeck,timberFinish);
  // Central drum, richly framed blue panels and molded pilasters.
  var drum=new Form();var drumGold=new Form();var pole=new Form();var lampsArt=new Form();
  CarLathe(drum,ivory,72,(.48f,.91f),(.56f,1.00f),(.64f,1.00f),(.73f,.84f),(.86f,.78f),(3.86f,.78f),(4.01f,.91f),(4.16f,1.04f),(4.33f,1.23f),(4.61f,1.23f));
  foreach(float y in new[]{.58f,.79f,3.84f,4.08f,4.33f})CarLathe(drumGold,gold,64,(y-.04f,y<1?.94f:1.02f),(y,y<1?.99f:1.08f),(y+.035f,y<1?.94f:1.02f));
  for(int k=0;k<8;k++){float a=k*PI/4;Quaternion q=Quaternion.Euler(0,a*Rad2Deg,0);V P(float x,float y,float z)=>q*new V(x,y,z);
   CarEll(drum,P(0,2.28f,.77f),new V(.26f,1.18f,.085f),deepBlue,24,q);
   CarStar(drumGold,P(0,2.28f,.856f),q*V.right,V.up,.18f,paleGold);
   foreach(float sign in new[]{-1f,1f}){
    CarEll(drumGold,P(0,2.28f+.523f*sign,.845f),new V(.037f,.252f,.024f),gold,10,q);
    CarEll(lampsArt,P(0,2.28f+.838f*sign,.834f),V.one*.048f,Hex(0xffdc94),8,q);
   }
   CarTube(drumGold,t=>{float th=t*PI*2;return P(.29f*Sin(th),2.28f+1.20f*Cos(th),.855f);},.04f,gold,32,8);
   CarTube(drumGold,t=>P(.32f,.86f+2.96f*t,.65f),.052f,paleGold,8,10);
   CarTube(drumGold,t=>P(-.32f,.86f+2.96f*t,.65f),.052f,paleGold,8,10);
  }
  drum.Finish("Cream and sapphire center drum",carouselDeck,enamelFinish);drumGold.Finish("Carved center frames",carouselDeck,brassFinish);
  // Fixed-length brass drive poles on the rotating deck: seats slide independently.
  for(int i=0;i<8;i++){
   Quaternion q=Quaternion.Euler(0,i*45f,0);V center=q*V.forward*CarouselRadius+q*V.right*(-.64f);
   pole.PropPipe(center+V.up*.48f,center+V.up*4.48f,.066f,.066f,gold,16);
   pole.PropPipe(center+V.up*.48f,center+V.up*.52f,.169f,.126f,gold,16);
   pole.PropPipe(center+V.up*.52f,center+V.up*.68f,.127f,.073f,paleGold,16);
   CarEll(pole,center+V.up*4.38f,new V(.13f,.125f,.13f),paleGold,14);
   // Continuous helix, real brass fluting without disconnected rings.
   CarTube(pole,t=>center+new V(.07f*Sin(t*PI*42),.70f+t*3.52f,.07f*Cos(t*PI*42)),.011f,paleGold,168,6);
  }
  // Tie the posts into the overhead mechanism with solid structural connections.
  var beam=new Form();CarLathe(beam,dark,72,(4.435f,3.91f),(4.50f,3.91f),(4.50f,3.72f),(4.435f,3.72f),(4.435f,3.91f));
  for(int i=0;i<8;i++){Quaternion q=Quaternion.Euler(0,i*45f,0);V end=q*V.forward*CarouselRadius+q*V.right*(-.64f);beam.Beam(q*V.forward*.9f+V.up*4.47f,end+V.up*4.47f,.12f,dark,.18f);}
  beam.Finish("Canopy drive frame",carouselDeck,enamelFinish);
  pole.Finish("Spiral travelling brass poles",carouselDeck,brassFinish);
  // Curved sixteen-gore canopy: cream and burgundy enamel with shaped lower valance.
  var roof=new Form();var fascia=new Form();var roofGold=new Form();
  // A lined soffit sits above the rotating ring, closing the back of the marquee.
  CarLathe(roof,ivory,96,(4.55f,1.20f),(4.625f,2.38f),(4.56f,4.66f),(4.50f,4.815f));
  CarLathe(roofGold,gold,96,(4.52f,4.50f),(4.496f,4.575f),(4.55f,4.64f));
  for(int k=0;k<bays;k++){
   float mid=(k+.5f)*2*PI/bays,half=PI/bays;
   V P(float u,float r,float y)=>CarouselPolar(mid+u*half,r,y);
   int st=roof.pts.Count;const int rows=13,cols=11;
   for(int r=0;r<rows;r++)for(int c=0;c<cols;c++){
    float t=r/(rows-1f),u=Lerp(-1,1,c/(cols-1f));
    float rad=Lerp(.285f,4.79f,t),y=4.86f+1.34f*Pow(1-t,.78f)-.115f*Sin(PI*t);
    y+=.11f*Cos(u*PI*.5f)*Sin(t*PI);
    roof.Add(P(u,rad,y),k%2==0?red:ivory);
    if(r>0&&c>0){int i=st+r*cols+c;roof.Join(i-cols-1,i-1,i,i-cols);}
   }
   CarTube(roofGold,t=>P(-1,Lerp(.285f,4.79f,t),4.875f+1.34f*Pow(1-t,.78f)-.115f*Sin(PI*t)),.031f,gold,22,8);
   float Hem(float u)=>4.43f-.251f*Cos(u*PI*.5f);
   CarTube(roofGold,t=>P(-1,4.54f-3.32f*t,4.546f+.048f*Sin(PI*t)),.024f,gold,9,6);
   for(int j=0;j<=16;j++){
    float u=Lerp(-1,1,j/16f),y=Hem(u);
    int i=fascia.Add(P(u,4.79f,4.87f),ivory);
    fascia.Add(P(u,4.822f,y+.145f),ivory);
    fascia.Add(P(u,4.838f,y+.129f),red);
    fascia.Add(P(u,4.85f,y),red);
    if(j>0)for(int row=i;row<i+3;row++)fascia.Join(row-4,row-3,row+1,row);
   }
   CarTube(roofGold,t=>{float u=2*t-1;return P(u,4.855f,Hem(u));},.035f,gold,16,7);
   CarTube(roofGold,t=>{float u=2*t-1;return P(u,4.834f,Hem(u)+.143f);},.017f,paleGold,16,6);
   CarTube(roofGold,t=>P(Lerp(-1,1,t),4.84f,4.85f),.037f,paleGold,12,8);
   Quaternion q=Quaternion.Euler(0,mid*Rad2Deg,0);V F(float x,float y,float z)=>q*new V(x,y,z);
   // Deep raised cartouche, polished blue/red enamel jewel and scrolling crest.
   Color enamel=k%2==0?blue:red;
   CarEll(fascia,F(0,4.83f,4.92f),new V(.49f,.41f,.078f),enamel,28,q);
   CarTube(roofGold,t=>{float a=t*2*PI;return F(.53f*Sin(a),4.83f+.45f*Cos(a),4.985f);},.052f,gold,36,8);
   CarTube(roofGold,t=>{float a=t*2*PI;return F(.43f*Sin(a),4.83f+.35f*Cos(a),5.024f);},.019f,paleGold,32,6);
   foreach(float s in new[]{-1f,1f}){
    CarTube(roofGold,t=>{float a=t*PI*1.85f;float r=Lerp(.17f,.025f,t);return F(s*(.55f+r*Cos(a)),5.03f+r*Sin(a),4.86f);},.024f,gold,20,7,.010f);
    CarTube(roofGold,t=>CarBezier(F(s*.30f,5.12f,4.91f),F(s*.31f,5.37f,4.90f),F(s*.19f,5.31f,4.84f),F(0,5.42f,4.83f),t),.034f,paleGold,18,8,.016f);
    CarEll(roofGold,F(s*.39f,4.55f,4.96f),new V(.055f,.105f,.035f),gold,16,q*Quaternion.Euler(0,0,s*35));
   }
   CarEll(roofGold,F(0,5.40f,4.83f),new V(.095f,.17f,.065f),gold,18,q);
   foreach(float side in new[]{-1f,1f}){
    CarTube(roofGold,t=>CarBezier(F(side*.53f,4.80f,4.803f),F(side*.63f,4.59f,4.81f),F(side*.83f,4.68f,4.79f),F(side*.80f,4.81f,4.79f),t),.020f,gold,14,6,.011f);
    CarEll(roofGold,F(side*.77f,4.78f,4.80f),new V(.052f,.078f,.024f),paleGold,12,q*Quaternion.Euler(0,0,side*42));
   }
   if(k%2!=0)CarStar(roofGold,F(0,4.83f,5.004f),q*V.right,V.up,.24f,paleGold);
   else{
    // Faceted sapphire in a diamond bezel, alternating with the gold stars.
    V Jewel(int j,float r,float z)=>F(r*.25f*Sin(j*PI/2),4.83f+r*.294f*Cos(j*PI/2),z);
    int peak=fascia.Add(F(0,4.83f,5.115f),Hex(0x7ddaff));
    for(int j=0;j<4;j++){
     V a=Jewel(j,1,5.012f),b=Jewel(j+1,1,5.012f);
     roofGold.Quad(a,b,Jewel(j+1,.83f,5.034f),Jewel(j,.83f,5.034f),paleGold);
     Color facet=j%2==0?Hex(0x1166ad):Hex(0x194581);
     fascia.Tri(peak,fascia.Add(Jewel(j+1,.83f,5.034f),facet),fascia.Add(Jewel(j,.83f,5.034f),facet));
    }
   }
   for(int j=0;j<7;j++){float u=(j-3)/3.5f;CarEll(lampsArt,P(u,4.855f,Hem(u)+.078f),V.one*.039f,Hex(0xffdf98),8);}
  }
  CarLathe(roof,red,48,(6.17f,.31f),(6.24f,.24f),(6.35f,.20f));
  CarLathe(roofGold,gold,48,(6.28f,.23f),(6.35f,.28f),(6.42f,.29f),(6.50f,.23f),(6.57f,.20f),(6.65f,.30f),(6.76f,.34f),(6.93f,.26f),(7.14f,.055f),(7.56f,.006f));
  CarEll(roofGold,V.up*7.17f,V.one*.086f,paleGold,12);
  roof.Finish("Sculpted striped canopy",root,enamelFinish);fascia.Finish("Porcelain scallops and enamel medallions",root,enamelFinish);
  roofGold.Finish("Gilded baroque scrollwork",root,brassFinish);lampsArt.Finish("Warm marquee bulbs",root,lamps);
  // Only the vehicles need extra bounce under the canopy. Keep two shared finishes
  // and two meshes per car, with no per-frame lighting or geometry updates.
  var glaze=ParkFinish(.025f,.51f,.008f,.38f);
  var seatBrass=ParkFinish(.39f,.61f,.012f,.33f);
  carouselSeats=new Transform[carouselNames.Length];
  Color[] paint={Hex(0xffcf24),Hex(0xffefeb),Hex(0xffba36),Hex(0xffcd43),Hex(0xf9a652),Hex(0x96d759),Hex(0xfff5e8),Hex(0xed4b43)};
  Color[] accent={Hex(0x13889b),Hex(0x9864be),Hex(0xcf2750),Hex(0x1c507f),Hex(0xb34935),Hex(0x248579),Hex(0x38547c),Hex(0x1f5e99)};
  for(int i=0;i<carouselSeats.Length;i++){
   var f=new Form();var trim=new Form();
   SeatShell(f,trim,paint[i],accent[i],i==1?Hex(0xac608d):i==3||i==7?deepBlue:Hex(0x9d3348),paleGold);
   if(i==1)CarUnicorn(f,trim,paint[i],gold);
   else CarExpression(f,trim,i,paint[i],paleGold);
   carouselSeats[i]=f.Finish("Glazed chariot "+carouselNames[i],root,glaze);
   trim.Finish("Chariot brass restraints and piping",carouselSeats[i],seatBrass);
  }
  PositionCarousel(0);
 }
 void PositionCarousel(float t){
  float a=t*360;carouselDeck.localRotation=Quaternion.Euler(0,a,0);
  for(int i=0;i<carouselSeats.Length;i++){Quaternion rot=Quaternion.Euler(0,a+45*i,0);carouselSeats[i].localPosition=rot*V.forward*CarouselRadius+V.up*(.52f+.27f*Sin(t*4*PI+i*.84f));// Positive angular motion is tangential (+90 degrees), not radial. The seat, face and passenger share this heading.
   carouselSeats[i].localRotation=rot*Quaternion.Euler(0,90,0);}
 }
 static void AddSkyfallConsole(Form metal,Form light,Color frame,Color brass,Color red,Color ink){
  // Outer sill, angled towards the approach. Positive x reads right from the front.
  V origin=Quaternion.Euler(0,-54,0)*V.forward*2.36f;
  Quaternion face=Quaternion.Euler(0,-33,0);
  V P(float x,float y,float z)=>origin+face*new V(-x,y,z);
  void Plate(float y,float z,float w,float h,float d,Color c)=>
   metal.Block(P(0,y,z),new V(w,h,d),c,face);
  metal.PropPipe(P(0,.23f,0),P(0,1.38f,0),.061f,.049f,frame,12);
  foreach(float y in new[]{.4f,.665f,1.225f})
   metal.PropPipe(P(0,y,0),P(0,y+.041f,0),.078f,.078f,brass,12);

  // Enamel marquee with raised brass channels and warm seven-segment lenses.
  Plate(1.56f,0,.98f,.57f,.078f,frame);
  Plate(1.56f,.041f,.954f,.544f,.016f,brass);
  Plate(1.56f,.05f,.92f,.51f,.014f,ink);
  V normal=face*V.forward;
  foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1}){
   V bolt=P(.43f*s,1.56f+.222f*t,.057f);
   metal.PropPipe(bolt,bolt+normal*.012f,.015f,.015f,brass,6);
  }
  void Segment(float x,float y,bool vertical){
   V size=vertical?new V(.049f,.147f,.022f):new V(.163f,.049f,.022f);
   metal.Block(P(x,1.56f+y,.068f),size,brass,face);
   light.Block(P(x,1.56f+y,.086f),size-new V(.011f,.011f,.006f),Hex(0xffe5a2),face);
  }
  for(int i=-1;i<=1;i++){
   float x=i*.284f;
   Segment(x,0,false);
   Segment(x-.096f,.093f,true);
   Segment(x+.096f,.093f,true);
   Segment(x+.096f,-.093f,true);
   if(i==0){
    Segment(x,.186f,false);
    Segment(x,-.186f,false);
    Segment(x-.096f,-.093f,true);
   }
  }

  // Flanged instrument case, pressure dial and paired pilot lamps.
  Plate(.95f,0,.53f,.462f,.178f,red);
  Plate(.95f,.089f,.498f,.426f,.02f,brass);
  Plate(.95f,.1f,.472f,.4f,.016f,frame);
  V dial=P(-.08f,.993f,.108f);
  metal.PropPipe(dial,dial+normal*.027f,.137f,.129f,brass,24);
  light.PropPipe(dial+normal*.027f,dial+normal*.03f,.112f,.112f,Hex(0xffda92),24);
  V Hand(float a)=>face*new V(-Sin(a),Cos(a),0);
  for(int i=-6;i<=6;i++){
   V dir=Hand(i*20*Deg2Rad),at=dial+normal*.035f;
   metal.Beam(at+dir*(i%3==0?.073f:.086f),at+dir*.102f,.009f,i>3?red:ink);
  }
  V pivot=dial+normal*.043f;
  metal.Beam(pivot-Hand(.72f)*.024f,pivot+Hand(.72f)*.088f,.013f,red);
  metal.PropPipe(pivot-normal*.013f,pivot+normal*.012f,.017f,.017f,ink,10);
  foreach(int s in new[]{-1,1}){
   V lamp=P(.144f,.993f+s*.064f,.108f);
   metal.PropPipe(lamp,lamp+normal*.026f,.048f,.042f,brass,12);
   light.RoundProp(lamp+normal*.026f,new V(.032f,.032f,.019f),s>0?Hex(0x68f6ce):red,8,0,face);
  }
  for(int i=0;i<3;i++)Plate(.786f+i*.024f,.112f,.374f,.012f,.012f,ink);
 }
 void CreateDropTower(){
  var root=Node("Skyfall 484",parkRoot,dropCenter+V.up*CapitalOrigin.y);
  Color frame=Hex(0x264355),g=Hex(0xf3ac42),red=Hex(0xd63732),stone=Hex(0xc7b9a8),black=Hex(0x192231);
  var f=new Form();var bulbs=new Form();
  f.PropPipe(V.zero,V.up*.23f,2.65f,2.65f,stone,48);
  f.PropPipe(V.up*.23f,V.up*.38f,2.32f,2.32f,frame,48);
  f.PropPipe(V.up*.27f,V.up*.33f,2.34f,2.34f,g,48);
  // Inset brass direction marks on the boarding ring and a bolted steel sill.
  for(int i=0;i<48;i++){
   var q=Quaternion.Euler(0,i*7.5f,0);
   V rim=q*V.forward*2.48f;
   if(i%6==0){
    foreach(int s in new[]{-1,1})
     f.Beam(rim+V.up*.237f+q*new V(.116f*s,0,.071f),rim+V.up*.237f-q*V.forward*.074f,.04f,g,.015f);
   }else{
    f.PropPipe(rim+V.up*.23f,rim+V.up*.248f,.039f,.039f,frame,6);
    if(i%2==0)bulbs.RoundProp(rim+V.up*.25f,new V(.024f,.019f,.024f),g,6);
   }
  }
  for(int i=0;i<4;i++){
   float a=(45+i*90)*Deg2Rad;
   V p=new(Sin(a)*.72f,0,Cos(a)*.72f),q=Quaternion.Euler(0,90,0)*p;
   f.PropPipe(p,p+V.up*TowerHeight,.11f,.10f,frame,12);
   V guide=(p+q).normalized;
   f.Beam(guide*.69f,guide*.69f+V.up*TowerHeight,.115f,steelRide);
   // Flush altitude bands pass the rider on the way down.
   for(int mark=20;mark<484;mark+=20){
    V bandAt=guide*.59f+V.up*mark;
    bool major=mark%100==0;
    f.Block(bandAt,new V(1.02f,major?1.14f:.4f,.071f),major?red:g,Quaternion.LookRotation(guide));
    if(major)for(int d=0;d<mark/100;d++){
     V a0=bandAt+guide*.052f+V.up*(.21f*(d+.5f-mark/200f));
     bulbs.Beam(a0-p*.39f+q*.39f,a0+p*.39f-q*.39f,.056f,Hex(0xffe8ad));
    }
   }
   for(int j=0;j<121;j++){
    V h=V.up*(4*j),d=V.up*4;
    Color band=j%10==0?red:steelRide;
    f.Beam(p+h,q+h,.103f,band);
    f.Beam(p+h,q+h+d,.072f,band);
    f.Beam(q+h,p+h+d,.072f,frame);
    if(j%4==0)bulbs.RoundProp(p+h+V.up*.17f+p.normalized*.073f,V.one*.081f,g,6);
    if(j*4<TowerBrakeHeight){
     f.Block(h+V.up*2+guide*.8f,new V(.29f,3.8f,.072f),red,Quaternion.LookRotation(guide));
    }
   }
  }
  V top=V.up*TowerHeight;
  f.PropPipe(V.zero,top,.27f,.27f,frame,16);
  f.PropPipe(top-V.up*.94f,top,.82f,.82f,red,24);
  for(int i=0;i<4;i++){
   V p=top+Quaternion.Euler(0,i*90,0)*V.forward*.39f;
   f.PropPipe(p-V.right*.081f,p+V.right*.081f,.23f,.23f,g,16);
  }
  // Crown machinery stays inside the moving ring. Braided return cables
  // run past the winding drums, with a separate illuminated cap at the summit.
  foreach(int side in new[]{-1,1}){
   f.PropPipe(new V(.35f*side,0,0),top+V.right*(.35f*side),.026f,.026f,g,8);
   f.PropPipe(top+new V(.31f*side,-.44f,-.26f),top+new V(.31f*side,-.44f,.26f),.202f,.202f,frame,14);
  }
  AddSkyfallConsole(f,bulbs,frame,g,red,black);
  f.Finish("Truss, guide rails and magnetic brake fins",root,parkMetal);
  bulbs.Finish("Tower markers",root,parkEmissive);
  var beacon=new Form();CarEll(beacon,V.zero,new V(.24f,.18f,.24f),Hex(0xff3216),16);
  towerBeacon=beacon.Finish("Aviation light",root,parkEmissive);towerBeacon.localPosition=top+V.up*.16f;
  dropCab=Node("Circular gondola",root,V.up*.2f);
  var cab=new Form();towerBars=new Transform[8];
  foreach(float y in new[]{.11f,.29f,1.47f}){
   float radius=y>1?1.05f:1.99f;
   CarTube(cab,t=>new V(radius*Sin(t*2*PI),y,radius*Cos(t*2*PI)),.098f,y>.2f?red:frame,64,8);
  }
  var rimLight=new Form();
  for(int i=0;i<8;i++){
   Quaternion q=Quaternion.Euler(0,i*45,0);
   V p=q*V.forward*1.42f;
   V P(float x,float y,float z)=>p+q*new V(x,y,z);
   cab.Block(P(0,.21f,0),new V(1.08f,.235f,1.08f),frame,q);
   cab.Block(P(0,.215f,.544f),new V(.91f,.168f,.061f),black,q);
   for(int k=-2;k<=2;k++)rimLight.Block(P(k*.151f,.217f,.579f),new V(.115f,.052f,.022f),Hex(0xffb446),q);
   foreach(int s in new[]{-1,1}){
    cab.PropPipe(P(.424f*s,.218f,.561f),P(.424f*s,.218f,.599f),.029f,.029f,steelRide,8);
    cab.Beam(P(.308f*s,.36f,-.26f),P(.298f*s,1.415f,-.43f),.081f,steelRide);
    cab.PropPipe(P(.384f*s,.48f,-.23f),P(.384f*s,.78f,.03f),.049f,.049f,black,10);
    cab.PropPipe(P(.384f*s,.78f,.03f),P(.384f*s,.83f,.26f),.042f,.042f,g,10);
    cab.PropPipe(P(.286f*s,.347f,.334f),P(.286f*s,.347f,.579f),.026f,.026f,steelRide,8);
    cab.Block(P(.215f*s,.369f,.491f),new V(.191f,.034f,.224f),black,q);
    for(int groove=-2;groove<=2;groove++)
     cab.Block(P(.215f*s,.39f,.492f+.04f*groove),new V(.169f,.011f,.015f),steelRide,q);
    CarEll(cab,P(.297f*s,.94f,-.221f),new V(.074f,.342f,.122f),Hex(0x364456),14,q);
   }
   for(int seam=0;seam<3;seam++)
    cab.Beam(P(-.217f,.98f+seam*.112f,-.179f),P(.217f,.98f+seam*.112f,-.179f),.015f,Hex(0x475768));
   cab.Block(P(0,.4f,0),new V(.81f,.18f,.81f),red,q);
   cab.Block(P(0,.96f,-.405f),new V(.69f,1.26f,.18f),red,q);
   CarEll(cab,P(0,.57f,-.025f),new V(.405f,.137f,.38f),black,18,q);
   CarEll(cab,P(0,1.02f,-.304f),new V(.345f,.53f,.143f),black,18,q);
   CarEll(cab,P(0,1.46f,-.293f),new V(.267f,.23f,.13f),Hex(0x365e77),18,q);
   var restraint=new Form();
   foreach(int s in new[]{-1,1}){
    cab.PropPipe(P(s*.29f,1.37f,-.32f),P(s*.41f,1.37f,-.32f),.088f,.088f,g,12);
    CarTube(restraint,t=>CarBezier(new V(s*.286f,0,0),new V(s*.286f,.14f,.56f),new V(s*.31f,-.056f,.695f),new V(s*.31f,-.48f,.715f),t),.055f,g,18,10);
    restraint.PropPipe(new V(s*.31f,-.23f,.674f),new V(s*.31f,-.482f,.713f),.039f,.039f,black,10);
   }
   restraint.PropPipe(new V(-.31f,-.48f,.715f),new V(.31f,-.48f,.715f),.056f,.056f,g,12);
   restraint.Block(new V(0,-.48f,.715f),new V(.39f,.155f,.15f),black);
   var pivot=Node("Restraint hinge",dropCab,P(0,1.37f,-.32f));pivot.localRotation=q;
   towerBars[i]=restraint.Finish("Shoulder harness",pivot,parkPaint);
  }
  cab.Finish("Skyfall eight bucket seats",dropCab,parkPaint);
  rimLight.Finish("Gondola running lights",dropCab,parkEmissive);
  dropSeat=Node("Front seat",dropCab,V.forward*1.42f);
  LockTowerBars(0);
 }
 // Two trusses flank the suspended cabins. All dimensions are in metres.
 const int SkyCabins=24;
 const float WheelDuration=150,WheelDwell=2,WheelRamp=9;
 readonly Material[] wheelStrips=new Material[6];
 bool wheelPaused;
 bool wheelZoom;
 void CreateWheel(){
  var root=Node("Harbor Star",parkRoot,wheelCenter+V.up*CapitalOrigin.y);
  Color pearl=Hex(0xf0dfbd),navy=Hex(0x163953),jade=Hex(0x247584),gold=Hex(0xeeb158);
  var baseArt=new Form();var rim=new Form();var lampsByPhase=new Form[6];
  for(int i=0;i<6;i++)lampsByPhase[i]=new Form();
  V Hub(float x)=>new V(x,WheelAxle,0);
  V Ring(float x,float r,float a)=>new V(x,-Cos(a)*r,-Sin(a)*r);
  foreach(int side in new[]{-1,1}){
   float x=side*2.15f;
   foreach(int leg in new[]{-1,1}){
    V foot=new(side*3.67f,0,leg*4.48f),head=Hub(side*3.47f);
    baseArt.Block(foot+V.up*.42f,new V(1.95f,.84f,2.08f),Hex(0x9da7af));
    baseArt.PropPipe(foot+V.up*.84f,head,.78f,.39f,pearl,12);
    for(int k=0;k<16;k++){
     V p=V.Lerp(foot,head,k/16f),q=V.Lerp(foot,head,(k+1)/16f);
     baseArt.PropPipe(p,p+V.up*.37f,.86f-k*.025f,.86f-k*.025f,k%4==0?gold:jade,12);
     if(k<14)baseArt.Beam(p,new V(q.x,q.y,-q.z),.19f,navy);
    }
   }
   baseArt.PropPipe(Hub(2.74f*side),Hub(4.55f*side),1.94f,1.69f,navy,36);
   baseArt.PropPipe(Hub(4.55f*side),Hub(4.76f*side),1.57f,1.47f,gold,36);
   baseArt.PropPipe(Hub(4.76f*side),Hub(4.84f*side),1.29f,1.29f,jade,36);
   CarStar(baseArt,Hub(4.88f*side),V.back*side,V.up,1.06f,pearl);
   for(int i=0;i<192;i++){
    float a=i*PI/96,b=(i+1)*PI/96;
    V p=Ring(x,WheelRadius,a),q=Ring(x,WheelRadius,b);
    V inner=Ring(x,WheelRadius-2.66f,a),next=Ring(x,WheelRadius-2.66f,b);
    rim.PropPipe(p,q,.181f,.181f,pearl,8,false);
    rim.PropPipe(inner,next,.144f,.144f,jade,8,false);
    rim.Beam(i%2==0?p:inner,i%2==0?next:q,.118f,pearl);
    V outboard=V.right*(side*.185f);
    var lights=lampsByPhase[(i/2)%6];
    lights.Beam(p+outboard,q+outboard,.147f,Color.white);
    lights.Beam(inner+outboard,next+outboard,.089f,gold);
    if(i%4!=0)continue;
    rim.Beam(inner,p,.16f,gold);
    foreach(int sign in new[]{-1,1}){
     V axle=Ring(x,3.5f,a+sign*.34f);
     rim.PropPipe(axle,inner,.063f,.042f,steelRide,6,false);
     rim.PropPipe(inner,V.Lerp(inner,axle,.034f),.116f,.078f,gold,8);
    }
    rim.Beam(Ring(x,3.5f,a),Ring(x,3.5f,a+PI/24),.23f,pearl);
    rim.Beam(Ring(x,.85f,a),Ring(x,3.5f,a),.16f,jade);
    if(i%8==0){
     rim.PropPipe(p,p+V.right*(side*.35f),.48f,.38f,navy,14);
     lights.RoundProp(p+V.right*(side*.38f),V.one*.243f,Color.white,10);
     if(side==1)rim.PropPipe(p,Ring(-x,WheelRadius,a),.164f,.164f,gold,12);
    }
   }
  }
  rim.PropPipe(V.left*2.82f,V.right*2.82f,1.07f,1.07f,navy,32);
  // East boarding stair and illuminated gate, clear of the moving gondola.
  for(int i=0;i<4;i++){
   float h=.16f*(4-i);
   baseArt.Block(new V(2.15f+i*.35f,h*.5f,0),new V(.35f,h,2.54f),jade);
   baseArt.Block(new V(2.3f+i*.35f,h,0),new V(.05f,.025f,2.54f),gold);
  }
  foreach(int s in new[]{-1,1}){
   V post=new(2.82f,0,1.48f*s);
   baseArt.PropPipe(post,post+V.up*3.28f,.14f,.092f,navy,12);
   baseArt.PropPipe(post+V.up*2.72f,post+V.up*3.03f,.18f,.18f,gold,12);
   for(int j=0;j<4;j++){
    V p=new(2.15f+j*.35f,.63f-j*.16f,s*1.24f);
    baseArt.PropPipe(p,p+V.up,.04f,.04f,navy,8);
    if(j<3)baseArt.Beam(p+V.up,p+new V(.35f,.84f,0),.075f,gold);
   }
  }
  for(int j=0;j<24;j++){
   V Arch(int k)=>new(2.82f,3.2f+.61f*Sin(k*PI/24),1.48f*Cos(k*PI/24));
   baseArt.Beam(Arch(j),Arch(j+1),.175f,jade);
   baseArt.RoundProp(Arch(j)+V.right*.102f,V.one*.059f,gold,8);
  }
  baseArt.Finish("Pearl pylons and boarding arch",root,parkMetal);
  wheelRotor=rim.Finish("Tensioned twin rims",root,parkMetal);
  wheelRotor.localPosition=V.up*WheelAxle;
  for(int i=0;i<6;i++){
   wheelStrips[i]=ParkFinish(.12f,.47f,0,1);
   lampsByPhase[i].Finish("Edge lighting",wheelRotor,wheelStrips[i]);
  }
  BuildWheelCabins(root,SkyCabins);
  PositionWheel(0);SetWheelDoors(1);WheelLights();
 }
 void WheelLights(){
  for(int i=0;i<wheelStrips.Length;i++){
   float wave=.5f+.5f*Cos(time*1.51f-i*PI/3);
   wheelStrips[i].SetFloat("_Fill",Lerp(.08f,1.12f+wave*2.1f,capitalNight));
   wheelStrips[i].SetColor("_Ribbon",Color.Lerp(Hex(0x43cee8),Hex(0xffb560),wave*wave));
  }
 }
 void PositionWheel(float t){
  wheelRotor.localRotation=Quaternion.Euler(t*360,0,0);
  for(int i=0;i<wheelCabins.Length;i++){
   float a=(t+i/(float)wheelCabins.Length)*2*PI;
   wheelCabins[i].localPosition=new V(0,WheelAxle-WheelRadius*Cos(a),-WheelRadius*Sin(a));
  }
 }

 void WheelPose(){
  const float run=WheelDuration-2*WheelDwell;
  float t=Clamp(otherAge-WheelDwell,0,run),tail=run-t;
  float u=Min(t,tail);
  float d=u<WheelRamp?u*u/(2*WheelRamp):u-WheelRamp*.5f;
  float phase=d/(run-WheelRamp);
  if(t>tail)phase=1-phase;
  PositionWheel(phase);
  rideSpeedNow=wheelPaused?0:WheelRadius*2*PI*Clamp01(u/WheelRamp)/(run-WheelRamp);
  SetWheelDoors(1-SmoothStep(0,1,(Min(otherAge,WheelDuration-otherAge)-.25f)/1.4f));
  ParkSeat(wheelPassengerSeat,0,rideSpeedNow,0);
 }
 void WheelCamera(V eye){
  float altitude=wheelCabins[0].localPosition.y-4.5f;
  float high=SmoothStep(0,1,altitude/44);
  float fov=wheelZoom?34:coasterFirst?72:49;
  cam.fieldOfView=Lerp(cam.fieldOfView,fov,1-Exp(-Time.unscaledDeltaTime*7));
  if(coasterFirst){
   var aim=wheelPassengerSeat.rotation*Quaternion.Euler(Clamp(coasterPitch+high*19,-78,82),coasterYaw,0);
   cam.transform.SetPositionAndRotation(eye+wheelPassengerSeat.forward*.17f,aim);
  }else{
   V focus=wheelCabins[0].position-V.up*2.48f;
   float yaw=coasterYaw-90+23*Sin(otherAge*.092f);
   V pos=focus+Quaternion.Euler(Clamp(-12-high*12+coasterPitch,-67,62),yaw,0)*V.forward*(9+high*6);
   pos.y=Max(CapitalOrigin.y+1.2f,pos.y);
   cam.transform.position=pos;cam.transform.LookAt(focus);
  }
 }
 void PauseWheel(){
  if(otherAge>=WheelDwell&&otherAge<=WheelDuration-WheelDwell)wheelPaused=!wheelPaused;
 }
 void WheelHud(){
  int height=RoundToInt(wheelCabins[0].localPosition.y-3.85f);
  string label=wheelPaused?"暂停观景":height>=160?"云端观景":otherAge<WheelDuration/2?"上升":"下降";
  Box(new Rect(W/2-184,20,368,57),night,12);
  Text(label+"    "+height+" m",W/2-184,49,22,cream,true,368);
  if(otherAge>=WheelDwell&&otherAge<=WheelDuration-WheelDwell&&
     PortAction(new Rect(W/2-113,Ht-86,226,65),(Handheld?"":"空格  ")+(wheelPaused?"继续转动":"暂停观景")))PauseWheel();
  if(PortAction(new Rect(W-208,14,194,64),wheelZoom?"恢复视野":"望远镜"))wheelZoom=!wheelZoom;
  if(PortAction(new Rect(W-208,Ht-86,194,65),coasterFirst?"舱外全景":"舱内观景"))ToggleCoasterView();
  if(PortAction(new Rect(16,Ht-86,178,65),"返回站台"))LeaveOtherRide();
 }
}
