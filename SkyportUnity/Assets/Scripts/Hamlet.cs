using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass{
 Color brown=Hex(0x693d28),beam=Hex(0x442729),tile=Hex(0x415060),gold=Hex(0xffc465);
 void Structures(){
  for(int i=0;i<34;i++){
   float z=9.44f+.276f*i;
   rock.Block(new V(0,.44f+(18.5f-z)*.065f-.064f,z),new V(F(3.51f,3.8f),.124f,.266f),brown*F(.87f,1.55f));
  }
  foreach(int d in new[]{-1,1}){
   for(int i=0;i<5;i++){
    V p=At(1.67f*d,9.55f+2.21f*i);
    rock.Block(p,new V(.136f,2,.136f),beam);
    rock.Block(p+V.up, new V(.195f,.09f,.195f),brown);
    if(i>0)rock.Beam(p+V.up*.75f,p+new V(0,.9f,-2.21f),.092f,brown);
   }
   for(int i=0;i<7;i++){
    float z=4+i*.83f;
    V p=At(d*(3.36f-.14f*i),z);
    rock.Block(p+V.up*.4f,new V(.1f,.92f,.1f),brown,Quaternion.Euler(0,0,F(-8,8)));
    if(i>0)foreach(float y in new[]{.34f,.67f})rock.Beam(p+V.up*y,p+new V(.14f*d,y+.08f,-.87f),.076f,brown);
   }
  }
  House(-12,10.4f);House(9,23);House(-6.35f,24);House(6.4f,31);House(-7.2f,34);House(7,40);
  for(int i=0;i<7;i++){
   V p=At((i%2==0?1:-1)*2.67f,new float[]{6,18.7f,24,29,34,37,42}[i]);
   rock.PropPipe(p,p+V.up*2.92f,.09f,.071f,brown);
   V top=p+V.up*2.74f;
   rock.Beam(top-V.right*.56f,top+V.right*.54f,.088f,beam);
   V l=top+new V(-.4f,-.42f,0);
   rock.PropPipe(top-V.right*.4f,l,.014f,.014f,beam);
   Lantern(l);
  }
  Form f=new();f.Pipe(V.zero,V.up*1.9f,.05f,.04f,brown);
  f.Block(new V(.62f,1.51f,0),new V(1.21f,.73f,.04f),Hex(0x1d7d98));
  f.Block(new V(.56f,1.51f,0),new V(.32f,.32f,.07f),gold,Quaternion.Euler(0,0,45));
  flag=f.Finish("House pennant",transform,toon);flag.position=At(6.4f,31)+V.up*4.9f;
  ship=Airship();Airship().position=new V(8.8f,10,50);
 }
 void Lantern(V p)=>Fit(rock,"Lantern",p);
 Transform Airship(){
  Form f=new();Fit(f,"Skyship",V.zero);
  return f.Finish("Skyship",transform,toon);
 }
 void House(float x,float z){
  V p=At(x,z)-V.up*.22f;
  walls.Add(new Vector4(x,z,3.34f,2.86f));
  rock.Block(p+V.up*1.44f,new V(5.9f,3.45f,4.94f),Hex(0xf5d8a9));
  rock.Block(p,new V(6.18f,1.16f,5.12f),Hex(0x635949));
  foreach(int s in new[]{-1,1}){
   for(int j=-3;j<=3;j++)rock.Block(p+new V(j*.97f,1.74f,s*2.49f),new V(.13f,3,.16f),beam);
   for(int j=-2;j<=2;j++)rock.Block(p+new V(s*2.95f,1.8f,j*1.17f),new V(.14f,3,.15f),beam);
   foreach(float y in new[]{.64f,2.68f,3.02f})rock.Block(p+V.up*y,new V(6.14f,.16f,5.16f),brown);
   if(s<0)Fit(rock,"Mountain",p);
   for(int n=0;n<42;n++){F(.83f,1.28f);F(.86f,1.12f);}
   for(int j=-1;j<=1;j++){
    V q=p+new V(j*1.94f,1.63f,s*2.59f);
    rock.Block(q,new V(1.47f,j==0?2.37f:1.29f,.11f),j==0?brown:Hex(0x4b3941));
    for(int i=-4;i<5;i++)rock.Block(q+new V(i*.16f,0,s*.073f),new V(.045f,j==0?2.34f:1.31f,.072f),beam);
   }
   V door=p+new V(s*3.05f,1.49f,0);
   rock.Block(door,new V(.14f,2.37f,1.92f),brown);
   Lantern(door+new V(s*.41f,.91f,1.21f));
   Lantern(p+new V(1.3f,2.46f,s*2.86f));
   for(int i=0;i<13;i++)rock.Block(p+new V(s*2.94f,3.12f+i*.142f,0),new V(.18f,.152f,5.42f-.409f*i),brown*F(.75f,1.26f));
  }
 }
}


