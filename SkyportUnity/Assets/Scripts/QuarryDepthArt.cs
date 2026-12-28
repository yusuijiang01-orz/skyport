using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 readonly Transform[] lowerBars=new Transform[5];
 readonly Transform[] vents=new Transform[3];
 static readonly int[] VentZ={159,183,209};
 static V BelowPoint(float x,float z,float up=0)=>new V(x,DeepCourse.Floor(z)+up,z);

 Material DepthSurface(string texture,int tint){
  var m=new Material(naturalMineMaterials[0].shader);
  m.mainTexture=Resources.Load<Texture2D>("NaturalMine/"+texture+"-detail-base")??Resources.Load<Texture2D>("NaturalMine/"+texture+"-base");
  m.SetColor("_Tint",Hex(tint));naturalMineMaterials.Add(m);return m;
 }
 void OpenLowerMine(){
  naturalNav.LongRoute=true;
  foreach(var m in naturalMineMaterials)m.SetFloat("_PortalZ",MineOrigin.z+DeepCourse.Start+.04f);
  var slate=DepthSurface("slate",0xc0cef1);
  var dirt=DepthSurface("earth",0xe4c6a9);
  var frame=new Form();
  for(int hall=1;hall<=5;hall++){
   float from=hall==1?DeepCourse.Start:DeepCourse.Gates[hall-1],to=hall==5?281:DeepCourse.Gates[hall];
   var bed=new Form();var walls=new Form();
   bool gulf=hall==3;
   Color light=Hex(hall==1?0xffab49:hall==2?0x43fada:hall==3?0x81dfff:hall==4?0xf66c44:0x5caaff);
   Color metal=Hex(0x485260),timber=Hex(0x7d5236);
   for(float z=from;z<to;z+=.5f){
    float next=z+.5f;
    float x=DeepCourse.Axis(z),xn=DeepCourse.Axis(next);
    float w=DeepCourse.Width(z),wn=DeepCourse.Width(next);
    if(gulf){
     var a=BelowPoint(x,z,-.11f);var b=BelowPoint(xn,next,-.11f);
     var center=(a+b)*.5f;
     frame.Block(center,new V(w+wn,.22f,.49f),Hex(((int)(2*z))%2==0?0x805536:0x664230));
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
      float shade=.26f+.08f*Sin(z*1.38f+j)+.11f*Cos(z*.6f);
      Color col=new Color(shade*.79f,shade,shade*1.26f);
      int k=walls.Add(a,col,z*.21f,a.y*.21f);
      walls.Add(b,col,next*.21f,b.y*.21f);walls.Add(c,col,next*.21f,c.y*.21f);walls.Add(d,col,z*.21f,d.y*.21f);
      if(side<0)walls.Join(k,k+1,k+2,k+3);else walls.Join(k+3,k+2,k+1,k);
     }
     V edge=BelowPoint(x+w*side,z);
     if(gulf){
      V end=BelowPoint(xn+wn*side,next);
      frame.Beam(edge-V.up*.22f,end-V.up*.22f,.25f,metal);
      frame.Beam(edge+V.up*.7f,end+V.up*.7f,.06f,Hex(0xc49360));
      if(z%2==0)frame.Beam(edge-V.up*.38f,edge+V.up*.86f,.13f,timber);
     }
     if(z%4==0){
      float scale=gulf?3.5f:1;
      V basePos=gulf?BelowPoint(x+side*(w+3.6f),z,-12):edge-V.up*.48f;
      walls.RoundProp(basePos,new V(.85f*scale,2.1f*scale,1.4f*scale),Hex(0x596887),7,.3f);
      for(int j=-1;j<=1;j++){
       V tip=basePos+new V(j*.32f,1.8f+.83f*Cos(z+j),.27f*j)*scale;
       frame.PropPipe(basePos,tip,.21f*scale,.08f*scale,light*.55f,5);
       frame.PropPipe(tip,tip+V.up*.46f*scale,.09f*scale,.005f,light,5);
      }
     }
     if(z%8==0){
      V post=edge+V.right*side*.17f;
      frame.Beam(post,post+V.up*(gulf?1.6f:5),.31f,timber);
      V lamp=post+V.up*1.48f-V.right*side*.16f;
      frame.Block(lamp,new V(.31f,.52f,.31f),light);
      for(int j=-1;j<=1;j+=2)frame.Block(lamp+V.up*j*.29f,new V(.4f,.09f,.4f),metal);
      if(!gulf){
       frame.Beam(post+V.up*3,post+V.up*4.82f-V.right*side*1.3f,.21f,timber);
       if(side==1)frame.Block(BelowPoint(x,z,5),new V(2*w+1,.32f,.33f),timber);
      }
     }
    }
   }
   if(!gulf)bed.Finish("Lower mine · worn stone",mineRouteRoot,dirt);
   walls.Finish("Lower mine · fault walls",mineRouteRoot,slate);
   if(hall<5)lowerBars[hall]=MineGate(0,to,DeepCourse.Width(to)*2+.6f);
  }
  // Strong silhouette against the far void and an uninterrupted rail route.
  for(int i=-5;i<=5;i++)frame.RoundProp(BelowPoint(i*1.5f,283.5f,1),new V(1.7f,6,1.75f),Hex(0x243145),8,.29f);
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
  for(int k=-4;k<=4;k++){
   V foot=BelowPoint(k*1.48f,281.6f,-.5f);
   V crown=foot+new V(.52f*Sin(k*7),3.7f+1.6f*Cos(k*4),-.32f);
   frame.PropPipe(foot,crown,.77f,.41f,Hex(0x235579),6);
   frame.PropPipe(crown,crown+V.up*1.25f,.41f,.006f,Hex(0x59d9f6),6);
  }
  frame.Finish("Lower mine · beams and rails",mineRouteRoot,toon);
  for(int i=0;i<3;i++){
   float z=VentZ[i];var f=new Form();
   f.Block(V.up*.045f,new V(3.9f,.09f,1.24f),Hex(0x7f322d));
   for(int k=-4;k<=4;k++){
    V p=new V(k*.43f,.12f,0);
    f.PropPipe(p,p+V.up*.23f,.19f,.12f,Hex(0xf65e2c),6);
    f.PropPipe(p+V.up*.23f,p+V.up*(.43f+.15f*Cos(k*4)),.112f,.002f,Hex(0xffcb74),6);
   }
   vents[i]=f.Finish("断层蒸汽",mineRouteRoot,toon);
   vents[i].localPosition=BelowPoint(DeepCourse.Axis(z),z);
  }
 }
}
