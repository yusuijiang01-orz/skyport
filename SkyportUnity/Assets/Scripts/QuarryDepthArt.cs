using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 readonly Transform[] lowerBars=new Transform[5];
 readonly Transform[] vents=new Transform[3];
 static readonly int[] VentZ={159,183,209};
 static V BelowPoint(float x,float z,float up=0)=>new V(x,DeepCourse.Floor(z)+up,z);

 void OpenLowerMine(){
  naturalNav.LongRoute=true;
  foreach(var m in naturalMineMaterials)m.SetFloat("_PortalZ",MineOrigin.z+DeepCourse.Start+.04f);
  PrepareCave();
  var upper=new Grotto(this,0);upper.UpperGallery();upper.Bake();
  var frame=new Form();
  for(int hall=1;hall<=5;hall++){
   float from=hall==1?DeepCourse.Start:DeepCourse.Gates[hall-1],to=hall==5?281:DeepCourse.Gates[hall];
   var bed=new Form();var walls=new Form();
   bool gulf=hall==3;
   var view=new Grotto(this,hall);
   if(gulf)view.water.Block(new V(0,-15.08f,187),new V(35,.12f,86),Color.white);
   if(hall==5)view.Sanctuary();
   for(float z=from;z<to;z+=.5f){
    float next=z+.5f;
    float x=DeepCourse.Axis(z),xn=DeepCourse.Axis(next);
    float w=DeepCourse.Width(z),wn=DeepCourse.Width(next);
    if(gulf){
     view.Plank(z,(w+wn)*.5f);
    }else{
     for(int i=0;i<6;i++){
      float l=i/3f-1,r=l+1/3f;
      V a=BelowPoint(x+l*w,z),b=BelowPoint(xn+l*wn,next),c=BelowPoint(xn+r*wn,next),d=BelowPoint(x+r*w,z);
      float shade=.55f+.10f*Cos(z*1.1f+i*.8f);
      Color color=new Color(shade,shade,shade+.05f);
      int k=bed.Add(a,color,a.x*.26f,z*.26f);
      bed.Add(b,color,b.x*.26f,next*.26f);bed.Add(c,color,c.x*.26f,next*.26f);bed.Add(d,color,d.x*.26f,z*.26f);bed.Join(k,k+1,k+2,k+3);
     }
    }
    for(int side=-1;side<=1;side+=2){
     V Wall(float t,int j){
      float u=j/6f;
      float ripple=Sin(t*.69f+j*1.56f+side)*.58f+Cos(t*1.74f-j)*.22f;
      float extent=gulf?17:DeepCourse.Width(t)+1.2f;
      float rise=gulf?-20+u*40:-1+u*13;
      return BelowPoint(side*(extent+ripple+Sin(u*PI)*1.3f),t,rise);
     }
     for(int j=0;j<6;j++){
      var a=Wall(z,j);var b=Wall(next,j);var c=Wall(next,j+1);var d=Wall(z,j+1);
      float shade=.41f+.08f*Sin(z*1.38f+j)+.11f*Cos(z*.6f);
      Color col=new Color(shade*.79f,shade,shade*1.26f);
      int k=walls.Add(a,col,z*.21f,a.y*.21f);
      walls.Add(b,col,next*.21f,b.y*.21f);walls.Add(c,col,next*.21f,c.y*.21f);walls.Add(d,col,z*.21f,d.y*.21f);
      if(side<0)walls.Join(k,k+1,k+2,k+3);else walls.Join(k+3,k+2,k+1,k);
     }
     view.Bank(z,side,gulf);
    }
    if(z%16==15.5f||next>=to){
     view.Bake();
     if(next<to)view=new Grotto(this,1000+(int)next);
    }
   }
   if(!gulf)bed.Finish("Lower mine · worn stone",mineRouteRoot,wetBed);
   walls.Finish("Lower mine · fault walls",mineRouteRoot,rockFace);
   if(hall<5)lowerBars[hall]=MineGate(0,to,DeepCourse.Width(to)*2+.6f);
  }
  for(int z=14;z<75;z++){
   if((z>=23&&z<34)||(z>=39&&z<50)||(z>=55&&z<66))continue;
   frame.Block(BelowPoint(0,z,.025f),new V(1.82f,.06f,.22f),Hex(0x52382b));
   for(int s=-1;s<=1;s+=2)frame.Block(BelowPoint(s*.63f,z,.08f),new V(.102f,.12f,1.01f),Hex(0x666479));
  }
  // The siding takes the unloaded wagon clear of the main path.
  for(int z=67;z<72;z++){
   V a=BelowPoint(-2.55f*SmoothStep(0,1,(z-67)/5f),z,.09f);
   V b=BelowPoint(-2.55f*SmoothStep(0,1,(z-66)/5f),z+1,.09f);
   frame.Block(a-V.up*.06f,new V(1.82f,.06f,.22f),Hex(0x52382b));
   for(int s=-1;s<=1;s+=2)frame.Beam(a+V.right*s*.63f,b+V.right*s*.63f,.11f,Hex(0x8995ad));
  }
  frame.Finish("Lower mine · beams and rails",mineRouteRoot,oldOak);
  for(int i=0;i<3;i++){
   float z=VentZ[i];
   var grate=new Form();
   grate.Block(V.up*.036f,new V(3.9f,.082f,1.24f),Hex(0x612d1d));
   for(int k=-8;k<=8;k++){
    V p=new V(k*.22f,.08f,0);
    grate.Block(p,new V(.086f,.08f,1.25f),Hex(0x44424c));
   }
   new Grotto(this,900+i).Embers(i);
   grate.Finish("Vent grate",mineRouteRoot,oldOak).localPosition=BelowPoint(DeepCourse.Axis(z),z);
  }
 }
}
