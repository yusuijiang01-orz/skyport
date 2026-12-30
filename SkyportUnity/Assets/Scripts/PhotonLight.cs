using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 V photonOrigin,photonAxis,photonRight;
 bool photonFlash;
 int photonBurst;
 float photonAge,photonScale;
 void PhotonCue(float x,float y,float radius){
  if(PhotonCharge<=0)return;
  float w=radius*1.26f;
  Box(new Rect(x-w*.5f-2,y+radius*.51f-2,w+4,10),night,5);
  Box(new Rect(x-w*.5f,y+radius*.51f,w*PhotonCharge,6),current.t>=PhotonThreshold?brass:mint,3);
 }
 void PhotonImpact(V point){
  photonOrigin=point;photonAxis=hero.forward;photonRight=hero.right;
  photonBurst=photonStage;photonAge=0;photonFlash=true;
  photonScale=PhotonBlast?.61f+.24f*photonPower:photonStage==3?.54f:.136f;
  freeze=Max(freeze,PhotonBlast?.084f:photonStage==3?.064f:photonStage==2?.043f:.031f);
  if(!ReducedWeaponFx)kick=Max(kick,PhotonBlast?.072f:photonStage==3?.043f:.013f);
  Cue(photonStage>=3?12:10);
 }
 static readonly Color photonCyan=new Color(.08f,.84f,1);
 void PaintPhoton(){
  ClearHammerDust();
  if(hammerDustRenderer.enabled)hammerDustRenderer.enabled=false;
  if(!photonShown)return;
  float q=PhotonEnergy;
  if(q>0){
   // Stagger the wrist channels so the brightest part travels toward the lens.
   V core=galeHand.TransformPoint(new V(-.041f,.022f,0));
   V cuff=galeHand.position+(galeFore.position-galeHand.position)*.52f;
   if(!ReducedWeaponFx){
    // Two broken arcs tighten around the actual dorsal lens as the fist closes.
    V Arc(float angle)=>core+(galeHand.up*Cos(angle)+galeHand.forward*Sin(angle))*(.069f-.042f*q);
    for(int j=0;j<2;j++)for(int k=0;k<9;k++){
     float a=j*PI+current.t*7+k*.23f;
     IaiBeam(Arc(a),Arc(a+.23f),.002f,.003f,photonCyan,q*k/9,q*(k+1)/9,.62f);
    }
   }
   for(int i=0;i<(ReducedWeaponFx?3:9);i++){
    float p=Repeat(current.t*2.3f+i*.382f,1);
    V Strand(float u){
     float a=i*2.4f+u*3.3f;
     return V.Lerp(cuff,core,u)+(galeHand.right*Cos(a)+galeHand.forward*Sin(a))*(1-u)*(.075f+.076f*q);
    }
    float light=q*Sin(PI*p);
    IaiBeam(Strand(Max(0,p-.21f)),Strand(p),.001f,.005f,photonCyan,0,light,.6f);
   }
  }
  if(!photonFlash)return;
  float age=photonAge;
  V Radial(float angle)=>photonRight*Cos(angle)+V.up*Sin(angle);
  int layers=photonBurst==4&&!ReducedWeaponFx?2:1;
  for(int j=0;j<layers;j++){
   float t=(age-j*.047f)/(photonBurst<=2?.096f:.235f);
   if(t<0||t>=1)continue;
   float radius=photonScale*(.13f+.87f*(1-Pow(1-t,3)))*(1-j*.28f);
   V center=photonOrigin+photonAxis*(radius*.26f-j*.069f);
   float width=(.007f+.036f*photonScale)*(1-t),alpha=(1-t)*.87f;
   for(int k=0;k<32;k++){
    V a=center+Radial(k*PI/16)*radius,b=center+Radial((k+1)*PI/16)*radius;
    IaiBeam(a,b,width,width,j==0?iaiBlue:photonCyan,alpha,alpha,.38f);
    if(!ReducedWeaponFx&&j==0)IaiBeam(a,b,width*.24f,width*.24f,Color.white,alpha,alpha,.86f);
   }
  }
  if(photonBurst<3)return;
  for(int i=0;i<(ReducedWeaponFx?5:19);i++){
   float t=Clamp01((age-.006f*(i%5))/(.17f+.017f*(i%6)));
   if(t<=0||t>=1)continue;
   V ray=Radial(i*2.4f)-photonAxis*(.13f+.14f*(i%4));
   V end=photonOrigin+ray*(photonScale*(.42f+.14f*(i%6))*(1-(1-t)*(1-t)));
   IaiBeam(end-ray*(.18f*(1-t)),end,.002f,.009f,photonCyan,0,1-t,.72f);
  }
  if(photonBurst!=4||ReducedWeaponFx)return;
  for(int i=0;i<12;i++){
   float t=age-.014f*(i%4);
   if(t<=0)continue;
   V ray=Radial(i*2.4f);
   V center=photonOrigin+(ray*(.87f+.26f*(i%4))-photonAxis*(.53f+.24f*(i%3)))*t+V.up*t*(1.52f-5.9f*t);
   float size=(.013f+.004f*(i%4))*(1-IaiEase(.28f,.58f,t));
   V a=Radial(i+t*21)*size,b=Radial(i+t*21+PI*.5f)*size*.57f,c=photonAxis*(size*.72f);
   HammerQuad(center-a-b,center-a+b,center+a+b,center+a-b,Form.Hex(0x6a7e95));
   HammerQuad(center-a+b,center-a-c,center+a-c,center+a+b,Form.Hex(0x394763));
   HammerQuad(center-a-c,center-a-b,center+a-b,center+a-c,Form.Hex(0x263244));
  }
  UploadHammerDust();
 }
}
