using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 void CreateParkGarden(){
  float h=CapitalOrigin.y;var f=new Form();var green=new Form();var bulbs=new Form();
  Color stone=Hex(0xe4c8a6),wood=Hex(0xb27b54),trim=Hex(0x276a74),golden=Hex(0xe5b96d),leaf=Hex(0x47965d);
  foreach(V p0 in new[]{new V(49.8f,0,-25),new V(52.4f,0,-2),new V(54.1f,0,36.7f),new V(63.5f,0,39.3f),new V(79.5f,0,39.3f),new V(83.4f,0,-21.5f),new V(63.5f,0,-1.5f),new V(81.5f,0,8.6f)}){
   V p=p0+V.up*(h+ParkHill(p0.x,p0.z));
   if(!ParkWalkable(p.x,p.z))continue;
   f.PropPipe(p,p+V.up*.35f,.74f,.85f,stone,28);
   f.PropPipe(p+V.up*.35f,p+V.up*.43f,.9f,.9f,golden,28);
   f.RoundProp(p+V.up*.43f,new V(.83f,.08f,.83f),Hex(0x4f6341),20);
   for(int i=0;i<18;i++){float a=i*2*PI/18;V v=p+new V(Cos(a)*.51f,.46f,Sin(a)*.51f);
    green.RoundProp(v,new V(.28f,.34f,.28f),leaf*(.86f+.04f*(i%5)),12);
    green.RoundProp(v+V.up*.27f,V.one*.11f,i%3==0?Hex(0xec7171):i%3==1?Hex(0xffdf86):Hex(0xe0c3e6),14);
   }
   parkFeet.Add(Flat(p));
   V lamp=p+V.up*.50f;f.PropPipe(lamp,lamp+V.up*2.3f,.075f,.055f,trim,14);
   f.RoundProp(lamp+V.up*2.43f,new V(.29f,.14f,.29f),golden,16);
   bulbs.RoundProp(lamp+V.up*2.63f,new V(.18f,.22f,.18f),Hex(0xffc980),18);
   f.RoundProp(lamp+V.up*2.91f,new V(.26f,.15f,.26f),trim,20);
  }
  // Carved waterfront benches, flower beds, topped railings and brass posts.
  foreach(V p0 in new[]{new V(49.6f,0,30),new V(82.9f,0,36.6f),new V(53.1f,0,-11.4f)}){
   if(!ParkWalkable(p0.x,p0.z))continue;V p=p0+V.up*h;
   for(int k=0;k<4;k++)f.Block(p+new V(0,.52f,k*.12f-.20f),new V(1.96f,.075f,.11f),wood);
   for(int k=0;k<3;k++)f.Block(p+new V(0,.75f+k*.12f,-.24f),new V(1.94f,.094f,.10f),wood);
   foreach(float s in new[]{-.73f,.73f}){f.Block(p+new V(s,.23f,0),new V(.12f,.46f,.44f),trim);f.PropPipe(p+new V(s,.45f,-.24f),p+new V(s,1.1f,-.24f),.045f,.045f,trim,10);}
   parkFeet.Add(Flat(p));
  }
  f.Finish("Decorative promenade lanterns and planters",parkRoot,parkPaint);
  green.Finish("Seasonal flowers",parkRoot,parkPaint);bulbs.Finish("Garden lanterns",parkRoot,lamps);
 }
}
