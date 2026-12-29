using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Local origin is the lip. The model swims along +Z and pivots there on the hook.
 static Form CatchMesh(int kind){
  var f=new Form();
  Color ivory=Hex(0xfff6d9),eye=Hex(0x091627),sunny=Hex(0xffbb30),reed=Hex(0x477656),red=Hex(0xe05d38);
  void Oval(float x,float y,float z,float a,float b,float c,Color col)=>f.RoundProp(new V(x,y,z),new V(a,b,c),col,12);
  void Stem(V a,V b,float w,Color col)=>f.PropPipe(a,b,w,w*.76f,col);
  if(kind<6){
   Color top=Hex(new[]{0x214b78,0x3b634c,0x123056,0xe9540c,0xb5222f,0x0a777e}[kind]);
   Color side=Hex(new[]{0xb4ecec,0xd6d69b,0x668fad,0xff9225,0xff9074,0x7eebec}[kind]);
   Color fin=kind==2?sunny:kind==3?Hex(0x241c18):Color.Lerp(top,side,.30f);
   float h=new[]{.105f,.147f,.134f,.195f,.195f,.102f}[kind];
   const int n=18,m=28;
   for(int j=0;j<=m;j++){
    float u=j/(float)m;
    float profile=.109f+.91f*Pow(Max(0,Sin(PI*Pow(u,.81f))),.83f);
    float r=profile*h;
    for(int k=0;k<n;k++){
     float a=k*PI*2/n,up=Sin(a);
     Color c=Color.Lerp(Color.Lerp(ivory,side,Clamp01(up*2+.91f)),top,SmoothStep(0,1,Clamp01(.04f+up*1.32f)));
     if(kind==3){
      float d=Min(Abs(u-.26f),Min(Abs(u-.53f),Abs(u-.84f)));
      c=d<.059f?ivory:d<.094f?eye:side;
     }else if(kind==5&&up>.22f&&Sin(49*u+up*3)>.22f)c=eye;
     else if(k==0||k==n/2)c=Color.Lerp(c,ivory,.45f);
     int a0=f.Add(new V(Cos(a)*r*.58f,up*r,-.814f*u),c*(1+.05f*Sin(j*2+k*4)));
     if(j>0){int i=a0-k+(k+1)%n;f.Join(a0-n,a0,i,i-n);}
    }
   }
   Oval(0,0,-.015f,.029f,.021f,.027f,fin);
   void Fluke(V a,V b,V c,V d,Color tint){
    f.Quad(a,b,c,d,tint);f.Quad(d,c,b,a,tint);
    Stem(a,b,.005f,tint*1.2f);Stem(a,c,.003f,tint*1.16f);
   }
   for(int s=-1;s<=1;s+=2){
    Fluke(new V(0,.019f*s,-.76f),new V(0,.166f*s,-1),new V(0,.015f*s,-.884f),new V(0,0,-.805f),fin);
    float x=s*h*.373f;
    Oval(x,.024f,-.098f,.018f,.028f,.029f,sunny);
    Oval(x+.009f*s,.025f,-.093f,.014f,.021f,.021f,eye);
    Oval(x+.019f*s,.033f,-.085f,.004f,.007f,.006f,ivory);
    Fluke(new V(s*h*.55f,0,-.24f),new V(s*.15f,-.071f,-.47f),new V(s*.10f,-.07f,-.38f),new V(s*h*.4f,-.04f,-.25f),fin);
    Stem(new V(s*h*.46f,h*.28f,-.152f),new V(s*h*.53f,-h*.22f,-.189f),.0065f,fin);
    if(kind==0||kind==4)for(int i=0;i<6;i++)
     Oval(s*h*(.556f-i*.009f),.028f,-.26f-i*.049f,.006f,.007f,.008f,kind==0?top:ivory);
   }
   Fluke(new V(0,h*.82f,-.18f),new V(0,h+.073f,-.36f),new V(0,h+.022f,-.44f),new V(0,h*.51f,-.58f),fin);
   if(kind==2)for(int i=0;i<5;i++)for(int s=-1;s<=1;s+=2)
    Oval(0,s*(.064f-.009f*i),-.62f-.038f*i,.008f,.019f,.018f,sunny);
  }else if(kind==6||kind==7||kind==8){
   bool crab=kind==6,turtle=kind==7;
   Color shell=crab?red:turtle?reed:Hex(0x24cacc);
   Oval(0,0,-.44f,crab?.32f:.303f,crab?.122f:turtle?.19f:.318f,turtle?.398f:.303f,shell);
   if(turtle){
    Oval(0,.027f,-.125f,.126f,.114f,.156f,Hex(0xa0b967));
    for(int i=0;i<7;i++)Oval(.16f*Cos(i*1.0472f),.146f,-.47f+.24f*Sin(i*1.0472f),.083f,.03f,.108f,Hex(0x91a343));
    Oval(0,.178f,-.46f,.105f,.033f,.139f,Hex(0xb0bf5a));
   }
   if(kind==8){Oval(0,-.19f,-.45f,.39f,.148f,.37f,shell);Oval(-.114f,.164f,-.225f,.069f,.041f,.04f,ivory);}
   for(int s=-1;s<=1;s+=2){
    Oval(s*.094f,.066f,turtle?-.047f:-.143f,.037f,.056f,.038f,eye);
    Oval(s*.092f,.087f,turtle?-.013f:-.115f,.014f,.015f,.014f,ivory);
    if(crab){
     for(int i=0;i<4;i++){
      V knee=new V(s*(.44f-.021f*i),.02f,-.29f-.14f*i);
      Stem(new V(s*.12f,0,-.45f),knee,.046f,red);Stem(knee,knee+new V(s*.072f,-.16f,-.04f),.03f,sunny);
     }
     Stem(new V(s*.18f,0,-.42f),new V(s*.312f,.041f,-.127f),.056f,red);
     Oval(s*.32f,.04f,-.15f,.113f,.083f,.119f,red);
     for(int j=-1;j<=1;j+=2)Stem(new V(s*.32f+j*.05f,.04f,-.133f),new V(s*.32f+j*.039f,.087f,.014f),.037f,sunny);
    }else if(turtle){
     Oval(s*.314f,-.041f,-.31f,.15f,.053f,.125f,reed);
     Oval(s*.22f,-.064f,-.755f,.105f,.043f,.153f,reed);
    }
   }
  }else if(kind==9){
   V Point(float a)=>new V(.32f*Sin(a),.32f*Cos(a),-.42f);
   for(int j=0;j<36;j++)Stem(Point(j*PI/18),Point((j+1)*PI/18),.068f,sunny);
   Oval(0,.351f,-.42f,.18f,.152f,.153f,Hex(0x21ddb6));
   Oval(.053f,.43f,-.31f,.05f,.04f,.03f,ivory);
  }else if(kind==10){
   Oval(0,0,-.48f,.194f,.145f,.469f,Hex(0x88503c));
   Oval(0,-.09f,-.48f,.21f,.088f,.48f,Hex(0x2c2121));
   Oval(0,.166f,-.24f,.19f,.225f,.192f,Hex(0x994b25));
   Oval(0,.34f,-.24f,.147f,.061f,.149f,eye);
   for(int j=0;j<4;j++)Stem(new V(-.1f,.17f-.012f*j,-.4f-j*.064f),new V(.1f,.17f-.012f*j,-.45f-j*.064f),.017f,ivory);
  }else if(kind==11){
   Stem(V.back*.12f,V.back*.81f,.29f,Hex(0x9d5745));
   f.PropPipe(V.back*.214f,V.back*.73f,.296f,.268f,Hex(0x5c9197),14);
   Stem(V.back*.1f,V.back*.16f,.325f,ivory);
   Oval(.154f,.17f,-.047f,.276f,.06f,.244f,Hex(0x948577));
  }else{
   Oval(0,0,-.4f,.31f,.31f,.31f,Hex(0xf7dcf0));
   Oval(.125f,.135f,-.17f,.094f,.079f,.073f,Color.white);
  }
  return f;
 }

 sealed class Swimmer {
  public Transform body;
  public int kind;
  Mesh mesh;
  V[] rest,bent;
  public Swimmer(int i,Transform parent,Material material){
   kind=i;body=CatchMesh(i).Finish(FishNames[i],parent,material);
   mesh=body.GetComponent<MeshFilter>().sharedMesh;
   rest=mesh.vertices;bent=new V[rest.Length];mesh.MarkDynamic();
   mesh.bounds=new Bounds(V.back*.5f,V.one*1.7f);body.gameObject.SetActive(false);
  }
  public void Pose(V mouth,V dir,V up,float length,float t,float beat){
   if(!body.gameObject.activeSelf)body.gameObject.SetActive(true);
   body.SetPositionAndRotation(mouth,Quaternion.LookRotation(dir,up));
   body.localScale=V.one*length;
   if(kind>=9)return;
   if(kind==8){float s=Sin(t*6)*.10f;body.localScale=length*new V(1-s,1+s,1-s);return;}
   for(int j=0;j<rest.Length;j++){
    V p=rest[j];float k=Max(0,-p.z-.14f);
    if(kind<6)p.x+=k*k*.29f*beat*Sin(10*t-5*k);
    else p.y+=Max(0,Abs(p.x)-.2f)*.36f*beat*Sin(7*t+p.z*8);
    bent[j]=p;
   }
   mesh.vertices=bent;
  }
 }

 Transform creel;
 readonly Swimmer[] residents=new Swimmer[8];
 readonly Swimmer[] hooked=new Swimmer[CatchCount];
 readonly Swimmer[] shoal=new Swimmer[6];
 readonly int[] residentsKind=new int[8];
 int residentsCount;
 V TankSurface=>creel.position+V.up*.532f;
 void MakeBucket(){
  creel=Node("Quayside livewell",tackle,V.zero);
  Form oak=new Form(),water=new Form();
  const int n=32;
  V P(int i,float h)=>Quaternion.Euler(0,i*360f/n,0)*new V(0,h,.55f+h*.11f);
  for(int j=0;j<n;j++){
   Color timber=Color.Lerp(Hex(0x6c3520),Hex(0xcc8e4e),.5f+.34f*Sin(j*31.27f));
   V a=P(j,0),b=P(j+1,0),d=P(j,.61f),e=P(j+1,.61f);
   oak.Quad(a,b,e,d,timber);
   oak.PropPipe(a,d,.006f,.006f,Hex(0x432718));
   oak.PropPipe(d,e,.025f,.025f,Hex(0xf3c27d));
   foreach(float h in new[]{.09f,.461f}){
    V x=P(j,h),y=P(j+1,h);
    oak.PropPipe(x,y,.028f,.028f,Hex(0x374449));
    if(j%3==0)oak.RoundProp(x,new V(.036f,.032f,.037f),brass,6);
   }
   V o=V.up*.031f;
   oak.Tri(oak.Add(o,timber*.42f),oak.Add(P(j,.031f),timber*.51f),oak.Add(P(j+1,.031f),timber*.51f));
   int q=water.Add(V.up*.53f,Hex(0x249dae));
   water.Add(P(j,.53f),Hex(0x249dae));water.Add(P(j+1,.53f),Hex(0x249dae));water.Tri(q,q+1,q+2);
  }
  oak.Finish("Staves, hoops and rivets",creel,anglingMat);
  water.Finish("Bucket water",creel,clearWater);
  for(int j=0;j<residents.Length;j++)residentsKind[j]=-1;
 }
 void RefreshCreel(){
  // Draw at most eight swimmers, always representing the latest catch first.
  int[] numbers=(int[])life.fishing.fish.Clone();
  int lead=prize&&castLine.species<9?castLine.species:0;
  residentsCount=0;
  for(int pass=0;pass<residents.Length&&residentsCount<residents.Length;pass++){
   for(int j=0;j<9&&residentsCount<residents.Length;j++){
    int k=(lead+j)%9;
    if(numbers[k]--<=0)continue;
    int i=residentsCount++;
    if(residentsKind[i]==k)continue;
    if(residents[i]!=null){
     Destroy(residents[i].body.GetComponent<MeshFilter>().sharedMesh);Destroy(residents[i].body.gameObject);
    }
    residentsKind[i]=k;residents[i]=new Swimmer(k,creel,anglingMat);
   }
  }
  for(int i=residentsCount;i<residents.Length;i++)if(residents[i]!=null)residents[i].body.gameObject.SetActive(false);
 }
 static float CreelScale(int k)=>k<6?Lerp(.21f,.43f,InverseLerp(12,85,Longest[k])):.27f;
 void SwimInBucket(){
  for(int j=0;j<residentsCount;j++){
   var fish=residents[j];
   float t=time*(.67f+.064f*(j%3))+j*6.28f/residentsCount;
   float radius=.292f-.112f*(j%2)+.036f*Sin(time*1.56f+j);
   V tangent=new V(-Sin(t),0,Cos(t));
   float length=CreelScale(fish.kind);
   float entry=prize&&j==0&&castLine.phase==CastPhase.Landed?RodEase(castLine.elapsed,0,.76f):1;
   radius*=entry;
   V p=TankSurface+new V(radius*Cos(t),-.108f-.043f*(j%4)+.02f*Sin(3*t),radius*Sin(t));
   if(fish.kind==6)p.y=creel.position.y+.106f;
   fish.Pose(p+tangent*length*.43f*entry,tangent,V.up,length,time+j,1.12f-.54f*entry);
  }
 }
}
