using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 const int CoachCount=4;
 const float RowOffset=.465f,SeatRise=.145f;
 Transform frontBucket;
 readonly Transform[] drawbars=new Transform[CoachCount-1];
 static readonly Color enamelViolet=Hex(0x6335eb),violetEdge=Hex(0xab8bff),chassis=Hex(0x242138),
  brightAlloy=Hex(0xbac9de),tyre=Hex(0x181926),brushed=Hex(0x75869b),apricot=Hex(0xff8522),
  restraintFoam=Hex(0xffcf58);

 // A deck, two moulded side sills and a separate aluminium surround. The U
 // opening is cut into the surface itself. All strips share its tangent.
 static void CoachSide(Form shell,Form metal,int sign){
  V P(float x,float y,float z)=>new V(sign*x,y,z);
  V Outline(float t){
   float z=.89f*Sin(2*PI*t),c=Cos(2*PI*t);
   float end=SmoothStep(0,1,InverseLerp(.22f,.53f,Abs(z-.065f)));
   float top=1.102f-.401f*(1-end);
   float shape=Pow(Abs(c),.47f);
   return P(1,.759f+shape*(c>=0?top-.759f:-.349f),z);
  }
  V Edge(float t,float scale,float x){
   V p=Outline(t);return P(x,.759f+(p.y-.759f)*scale,p.z*scale);
  }
  const int n=80;
  for(int i=0;i<n;i++){
   float a=i/(float)n,b=(i+1f)/n;
   void Band(Form f,float r,float x,float s,float y,Color color)=>
    f.Quad(Edge(a,r,x),Edge(b,r,x),Edge(b,s,y),Edge(a,s,y),color);
   Band(metal,1,.944f,1,1.003f,brushed);
   Band(metal,1,1.003f,.976f,1.022f,brightAlloy);
   Band(metal,.976f,1.022f,.89f,1.022f,brightAlloy);
   Band(shell,.89f,1.022f,.84f,1.039f,violetEdge);
   Band(shell,.84f,1.039f,.79f,1.042f,enamelViolet);
   // Join upper and lower halves vertically to retain the concave door cutout.
   if(i<40){
    float u=(i-20f)/n,v=u+1f/n;
    foreach(float x in new[]{.944f,1.042f}){
     float r=x<1?1:.79f;
     shell.Quad(Edge(u,r,x),Edge(v,r,x),Edge(.5f-v,r,x),Edge(.5f-u,r,x),enamelViolet);
    }
   }
   if(i%4==2){
    V p=Edge(a,.935f,1.023f);
    metal.PropPipe(p,p+V.right*(sign*.016f),.021f,.017f,brushed,8);
   }
  }
 }
 static void CoachWheels(Form f,Form hardware,int side,float z){
  V P(float x,float y,float d=0)=>new V(x*side,y,z+d);
  // Load wheels above the running rail, lateral guides and paired upstops.
  foreach(float d in new[]{-.149f,.149f}){
   void Wheel(float y,float radius){
    f.PropPipe(P(.506f,y,d),P(.663f,y,d),radius,radius,tyre,18);
    hardware.PropPipe(P(.664f,y,d),P(.695f,y,d),radius*.7f,radius*.64f,brushed,14);
    hardware.PropPipe(P(.69f,y,d),P(.853f,y,d),.044f,.038f,brightAlloy,10);
    hardware.PropPipe(P(.847f,y,d),P(.867f,y,d),.048f,.041f,chassis,8);
   }
   Wheel(.211f,.14f);Wheel(-.161f,.09f);
   f.PropPipe(P(.741f,-.055f,d),P(.741f,.055f,d),.099f,.099f,tyre,14);
   hardware.PropPipe(P(.839f,-.163f,d),P(.839f,.218f,d),.036f,.036f,chassis,10);
   hardware.Beam(P(.84f,.23f,d),P(.776f,.458f,d),.084f,brushed);
  }
  hardware.PropPipe(P(.84f,.214f,-.19f),P(.84f,.214f,.19f),.039f,.039f,brushed,10);
  for(int j=0;j<20;j++){
   V Arch(float x,float t)=>P(x,.222f+.166f*Sin(t),.32f*Cos(t));
   float a=j*PI/20,b=(j+1)*PI/20;
   hardware.Quad(Arch(.48f,a),Arch(.89f,a),Arch(.89f,b),Arch(.48f,b),brightAlloy);
  }
 }
 static void BucketSeat(Form shell,Form metal,Form bar,float x){
  V P(float a,float y,float z)=>new V(x+a,y,z);
  // Lobed upholstery profile, with a narrowed neck and rounded head pad.
  (float y,float w,float z,float r)[] profile={
   (.68f,.26f,-.38f,.065f),(.75f,.346f,-.383f,.115f),(.85f,.358f,-.391f,.144f),
   (1.16f,.346f,-.449f,.135f),(1.32f,.358f,-.469f,.131f),(1.415f,.321f,-.478f,.121f),
   (1.47f,.206f,-.492f,.106f),(1.55f,.183f,-.50f,.107f),(1.74f,.187f,-.511f,.118f),
   (1.821f,.145f,-.512f,.093f),(1.858f,.083f,-.513f,.066f),(1.87f,.001f,-.514f,.001f)};
  CarProfile(shell,28,(j,a)=>{
   var b=profile[j];float s=Sin(a);
   return P(b.w*s,b.y,b.z+Cos(a)*b.r+.082f*s*s*Clamp01((1.56f-b.y)*6));
  },profile.Length,(j,a)=>Cos(a)<-.25f?Hex(0xbb4216):apricot);
  CarEll(shell,P(0,.704f,-.056f),new V(.37f,.107f,.405f),apricot,24);
  CarEll(shell,P(0,1.654f,-.409f),new V(.158f,.175f,.047f),Hex(0xffab3b),20);
  metal.PropPipe(P(0,.47f,-.651f),P(0,1.59f,-.651f),.088f,.064f,brushed,16);
  metal.PropPipe(P(-.39f,1.53f,-.57f),P(.39f,1.53f,-.57f),.046f,.046f,brightAlloy,12);
  // Restraint geometry is local to the transverse hinge behind the shoulders.
  foreach(int sign in new[]{-1,1}){
   V Q(float a,float b,float c)=>P(sign*a,b,c);
   bar.PropPipe(Q(.24f,0,0),Q(.357f,0,0),.087f,.087f,brushed,16);
   CarTube(bar,t=>CarBezier(Q(.28f,0,0),Q(.297f,.124f,.638f),Q(.248f,-.155f,.756f),Q(.232f,-.454f,.756f),t),.059f,restraintFoam,24,10,.065f);
   CarTube(bar,t=>CarBezier(Q(.258f,-.13f,.64f),Q(.266f,-.165f,.91f),Q(.228f,-.383f,.91f),Q(.232f,-.409f,.761f),t),.018f,brightAlloy,16,7);
  }
  bar.PropPipe(P(-.233f,-.45f,.757f),P(.233f,-.45f,.757f),.065f,.065f,restraintFoam,16);
  CarEll(bar,P(0,-.451f,.785f),new V(.087f,.079f,.062f),chassis,14);
 }
 static void CoachNose(Form f,Form metal,Form lights){
  float Square(float a)=>Sign(a)*Pow(Abs(a),.49f);
  float[] widths={-.964f,-.954f,-.916f,-.846f,-.70f,-.39f,0,.39f,.70f,.846f,.916f,.954f,.964f};
  CarProfile(f,36,(j,a)=>{
   float x=widths[j],u=Abs(x);
   float r=j==0||j==12?.01f:u>.95f?.8f:u>.91f?.95f:1;
   return new V(x,.766f+.34f*r*Square(Sin(a)),.767f+.27f*r*Square(Cos(a))-.062f*x*x);
  },widths.Length,(j,a)=>j<2||j>10?brushed:enamelViolet);
  foreach(int s in new[]{-1,1}){
   V p=new V(.644f*s,.88f,1.003f);
   metal.PropPipe(p-V.forward*.033f,p+V.forward*.034f,.135f,.131f,brightAlloy,28);
   f.PropPipe(p+V.forward*.034f,p+V.forward*.045f,.107f,.10f,chassis,24);
   CarEll(lights,p+V.forward*.042f,new V(.088f,.088f,.036f),Hex(0xe0b76a),20);
   CarTube(metal,t=>CarBezier(new V(s*.52f,.49f,1),new V(s*.52f,.48f,1.25f),new V(s*.46f,.825f,1.193f),new V(s*.26f,.828f,1.193f),t),.026f,brightAlloy,20,10);
   CarEll(metal,new V(s*.918f,.563f,1.047f),V.one*.057f,brushed,12);
  }
  metal.PropPipe(new V(-.26f,.828f,1.193f),new V(.26f,.828f,1.193f),.026f,.026f,brightAlloy,12);
  metal.Block(new V(0,.56f,1.006f),new V(1.94f,.096f,.092f),brightAlloy);
  metal.Block(new V(0,.897f,1.026f),new V(.838f,.175f,.047f),brushed);
  for(int j=0;j<4;j++)metal.Block(new V(0,.84f+j*.036f,1.057f),new V(.78f,.015f,.027f),brightAlloy);
  CarStar(metal,new V(0,.895f,1.082f),V.right,V.up,.097f,restraintFoam);
 }
 void BuildWindrunner(){
  var paint=ParkFinish(.14f,.63f,.008f,.33f);
  var alloy=ParkFinish(.45f,.58f,.01f,.34f);
  coasterCars=new Transform[CoachCount];coasterRestraints=new Transform[CoachCount];
  for(int i=0;i<CoachCount;i++){
   var car=coasterCars[i]=Node("Windrunner "+(i+1),coasterRoot,V.zero);
   var shell=new Form();var metal=new Form();var bar=new Form();
   shell.Block(new V(0,.449f,0),new V(1.94f,.157f,1.73f),chassis);
   shell.Block(new V(0,.55f,-.15f),new V(1.78f,.177f,1.03f),enamelViolet);
   shell.Block(new V(0,.74f,-.78f),new V(1.9f,.536f,.132f),enamelViolet);
   metal.PropPipe(new V(-.92f,1,-.78f),new V(.92f,1,-.78f),.039f,.039f,brightAlloy,12);
   foreach(int s in new[]{-1,1}){
    CoachSide(shell,metal,s);BucketSeat(shell,metal,bar,RowOffset*s);
    CoachWheels(shell,metal,s,-.51f);CoachWheels(shell,metal,s,.51f);
   }
   if(i==0){
    frontBucket=Node("Front passenger",car,new V(-RowOffset,SeatRise,0));
    var lights=new Form();CoachNose(shell,metal,lights);lights.Finish("Twin lamps",car,parkEmissive);
   }else{
    shell.Block(new V(0,.63f,.788f),new V(1.89f,.36f,.18f),enamelViolet);
    metal.PropPipe(new V(-.94f,.81f,.79f),new V(.94f,.81f,.79f),.03f,.03f,brightAlloy,12);
    var link=new Form();link.PropPipe(V.zero,V.forward,.082f,.082f,brushed,10);
    drawbars[i-1]=link.Finish("Articulated drawbar",coasterRoot,alloy);
   }
   shell.Finish("Violet body and orange buckets",car,paint);
   metal.Finish("Riveted surround and wheel carriers",car,alloy);
   coasterRestraints[i]=bar.Finish("Over-shoulder restraints",car,paint);
   coasterRestraints[i].localPosition=new V(0,1.53f,-.57f);
   coasterRestraints[i].localRotation=Quaternion.Euler(-67,0,0);
  }
  SeatCoasterGuest(1,-1);SeatCoasterGuest(1,1);SeatCoasterGuest(2,1);SeatCoasterGuest(3,-1);
  SetCoasterCars(0,0);
 }
}
