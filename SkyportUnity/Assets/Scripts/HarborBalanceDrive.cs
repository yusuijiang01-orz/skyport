using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 readonly Transform[] balanceBarrels=new Transform[2],balanceRods=new Transform[2];
 readonly GameObject[] balanceLamps=new GameObject[3];
 int balanceLit;
 float balanceAngle;

 // The second tower brace is 20% down the 44.6 m legs.
 static V BalanceFoot(int side)=>new V(side*3.05f,-8.92f,0);
 static V BalanceEye(int side)=>new V(side*3.7f,-.98f,0);

 void BuildBalanceDrive(Transform pivot){
  var mount=Node("Balance hydraulic frame",pivot.parent,pivot.localPosition);
  var frame=new Form();var rocker=new Form();
  var barrel=new Form();var rod=new Form();
  Color dark=Hex(0x243b45),red=Hex(0xb93837),gold=Hex(0xe4ad59),chrome=Hex(0xdcebf0);
  void HingePin(Form body,V pin){
   body.PropPipe(pin-V.forward*.23f,pin+V.forward*.23f,.235f,.235f,dark,12);
   body.PropPipe(pin-V.forward*.26f,pin+V.forward*.26f,.135f,.135f,gold,12);
   body.PropPipe(pin-V.forward*.28f,pin+V.forward*.28f,.074f,.074f,chrome,6);
  }
  for(int s=-1;s<=1;s+=2){
   V axis=V.forward*s;
   // Stationary bronze races and a keyed rotating hub on the existing red cap.
   frame.PropPipe(axis*1.51f,axis*1.60f,.51f,.48f,gold,24);
   frame.PropPipe(axis*1.60f,axis*1.63f,.435f,.435f,dark,24);
   rocker.PropPipe(axis*1.62f,axis*1.69f,.26f,.23f,chrome,16);
   rocker.PropPipe(axis*1.69f,axis*1.73f,.14f,.14f,gold,6);
   rocker.Block(axis*1.70f+V.down*.18f,new V(.055f,.09f,.024f),red);
   for(int j=0;j<5;j++){
    V p=axis*1.63f+Quaternion.AngleAxis(j*42-84,V.forward)*V.down*.355f;
    frame.PropPipe(p,p+axis*.04f,.04f,.04f,chrome,6);
   }

   V foot=BalanceFoot(s),eye=BalanceEye(s);
   frame.Block(foot+V.down*.36f,new V(.54f,.34f,4.04f),dark);
   for(int lane=-1;lane<=1;lane+=2){
    V end=foot+V.down*.36f+V.forward*(lane*1.88f);
    frame.Beam(end,new V(0,-9.28f,lane*1.88f),.32f,red);
    frame.Beam(end,new V(s*1.2f,-13.38f,lane*2.18f),.24f,dark);
    V offset=V.forward*(lane*.58f);
    rocker.Block(eye+offset+V.up*.33f,new V(.56f,.50f,.32f),red);
    frame.Block(foot+offset+V.down*.19f,new V(.46f,.30f,.38f),gold);
    HingePin(frame,foot+offset);
    HingePin(rocker,eye+offset);
   }

   // Both lanes share one mesh per moving part. Pin spacing is 6.1–10.2 m
   // over ±33 degrees, leaving the chrome rod inside its gland at full travel.
   V bore=axis*.58f;
   void Sleeve(float a,float b,float radius,Color tint){
    barrel.PropPipe(bore+V.up*a,bore+V.up*b,radius,radius,tint,12);
   }
   Sleeve(.12f,5.4f,.185f,red);
   Sleeve(.25f,.54f,.225f,dark);
   Sleeve(.54f,.65f,.20f,gold);
   Sleeve(5.02f,5.15f,.20f,gold);
   Sleeve(5.15f,5.46f,.225f,dark);
   Sleeve(5.46f,5.56f,.16f,gold);
   V line=bore+axis*.235f;
   barrel.PropPipe(line+V.up*.4f,line+V.up*5.3f,.032f,.032f,chrome,6);
   foreach(float y in new[]{.4f,5.3f})
    barrel.PropPipe(bore+V.up*y,line+V.up*y,.061f,.061f,gold,8);
   rod.PropPipe(bore-V.up*5.08f,bore-V.up*.15f,.105f,.105f,chrome,12);
   rod.PropPipe(bore-V.up*.36f,bore-V.up*.15f,.13f,.165f,gold,12);
  }
  for(int i=0;i<3;i++){
   var lit=new Form();
   for(int s=-1;s<=1;s+=2){
    Quaternion q=Quaternion.AngleAxis((1-i)*s*49,V.forward);
    V p=q*V.up*.354f+V.forward*(s*1.64f);
    frame.Block(p,new V(.236f,.128f,.045f),Hex(0x155052),q);
    lit.Block(p+V.forward*(s*.027f),new V(.20f,.092f,.024f),Hex(0xffdf85),q);
   }
   balanceLamps[i]=lit.Finish("Pump indicator "+(i+1),mount,parkEmissive).gameObject;
  }
  frame.Finish("Bearing races and outrigger truss",mount,parkMetal);
  rocker.Finish("Axle caps and ram clevises",pivot,parkMetal);
  balanceBarrels[0]=barrel.Finish("Twin hydraulic cylinders",mount,parkMetal);
  balanceRods[0]=rod.Finish("Twin piston rods",mount,parkMetal);
  balanceBarrels[1]=UnityEngine.Object.Instantiate(balanceBarrels[0],mount,false);
  balanceRods[1]=UnityEngine.Object.Instantiate(balanceRods[0],mount,false);
  balanceLit=-1;balanceAngle=float.NaN;
  PoseBalanceDrive(0,0);
 }

 void PoseBalanceDrive(float tilt,int pumps){
  if(!balanceBarrels[0])return;
  if(balanceAngle!=tilt){
   balanceAngle=tilt;
   Quaternion swing=Quaternion.AngleAxis(tilt,V.forward);
   for(int i=0;i<2;i++){
    int side=i*2-1;
    V foot=BalanceFoot(side),eye=swing*BalanceEye(side);
    Quaternion aim=Quaternion.FromToRotation(V.up,eye-foot);
    balanceBarrels[i].localPosition=foot;
    balanceRods[i].localPosition=eye;
    balanceBarrels[i].localRotation=balanceRods[i].localRotation=aim;
   }
  }
  if(balanceLit==pumps)return;
  balanceLit=pumps;
  for(int i=0;i<3;i++)balanceLamps[i].SetActive(i<pumps);
 }
}
