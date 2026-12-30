using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using R=UnityEngine.Random;
using System.Collections.Generic;
public partial class Pass{
 Material earth,plant,tree,toon,water;
 Form rock=new(),leaf=new(),land=new(),flora=new();
 List<Vector4> walls=new();
 Transform ship,flag;
 static float F(float a,float b)=>R.Range(a,b);
 static float Stream(float x)=>14+2*Sin(x*.19f);
 static float Track(float z)=>1.2f*Sin(z*.24f)+.4f;
 static float Bank(float x,float z)=>Abs(z-Stream(x));
 static float H(float x,float z){
  if(z<=-5)return quay;
  float h=PerlinNoise(x*.066f+4,z*.056f+13);
  float f=SmoothStep(0,1,Clamp01((Abs(x)-4)/16));
  float slope=Clamp01((16-z)*.067f);
  float surface=Lerp(quay,-.026f+.19f*h+1.61f*slope+1.94f*SmoothStep(0,1,(10-z)/13)+f*(5*h+1.44f)+
  4*SmoothStep(0,1,(z-36)/23)*h-.98f*(1-SmoothStep(0,1,(Bank(x,z)-1.55f)/1.73f)),(z+5)/3);
  // Sink the outer meadow below the south plaza before the two meshes meet.
  surface=Lerp(surface,2.28f,SmoothStep(0,1,(x-29)/7));
  return Lerp(surface,CapitalOrigin.y-1.6f,SmoothStep(0,1,(z-38)/11)*SmoothStep(0,1,(x-12)/10));
 }
 static bool Bridge(float x,float z)=>Abs(x)<1.82f&&z>9.5f&&z<18.5f;
 static float Floor(float x,float z)=>IsleWorld.Surface(x,z,out _,out float h)?h:ParkSurface(x,z)?ParkHeight(x,z):CausewayFloor(x,z)?DeckHeight(z):z< -5?quay+TownFloor(x,z):Bridge(x,z)?Max(.44f+(18.5f-z)*.065f,H(x,z)):H(x,z);
 static float TownFloor(float x,float z){
  if(Abs(z+31)<2.22f&&x>12.29f)return SmoothStep(.018f,.109f,(x-12.29f)/.53f);
  // Match the native residence oak floor and ease over its door threshold.
  if(z< -49.3f&&z> -54.6f&&x> -3.50f&&x<2.40f)return Lerp(.018f,.04f,SmoothStep(0,1,(-49.3f-z)/.25f));
  return .018f;
 }
 static V At(float x,float z)=>new V(x,Floor(x,z),z);
 static float Path(float x,float z)=>Abs(x-Track(z))+.61f*(PerlinNoise(x*2+12,z*2)-.5f);
 void World(){
  R.InitState(1803);
  QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.Medium;
  QualitySettings.shadowCascades=0;QualitySettings.shadowDistance=22;
  sun=Node("Juniper sun",transform,V.zero).gameObject.AddComponent<Light>();
  sun.type=LightType.Directional;sun.shadows=LightShadows.Hard;sun.shadowStrength=.73f;sun.shadowBias=.025f;sun.shadowNormalBias=.24f;
  sun.transform.rotation=Quaternion.Euler(41,119,0);
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.black;
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
  RenderSettings.fogDensity=.022f;RenderSettings.fogColor=Hex(0x94bfd6);
  Material Make(int n){
   var s=new Material(Resources.Load<Shader>("Valley"));s.SetFloat("_Mode",n);return s;
  }
  earth=Make(0);plant=Make(1);tree=Make(2);toon=Make(3);water=Make(4);tree.mainTexture=Resources.Load<Texture2D>("Canopy");
  cam=Node("Landscape camera",transform,V.zero).gameObject.AddComponent<Camera>();
  cam.nearClipPlane=.07f;cam.farClipPlane=160;cam.fieldOfView=48;cam.clearFlags=CameraClearFlags.SolidColor;
  var horizon=new Material(Resources.Load<Shader>("Horizon"));horizon.mainTexture=Resources.Load<Texture2D>("Alpine");
  var sky=new Form();
  // Cover the wider capital lens and modern ultra-wide phone viewports. UVs
  // extrapolate the original mapping, preserving normal harbor composition.
  const float skyX=152,skyY=50;
  float skyUL=.39f-.60f*skyX/114,skyUR=.39f+.60f*skyX/114;
  float skyVB=.0465f-.6065f*skyY/38,skyVT=.0465f+.6065f*skyY/38;
  sky.Quad(new V(-skyX,-skyY,78),new V(-skyX,skyY,78),new V(skyX,skyY,78),new V(skyX,-skyY,78),Color.white);
  sky.uv[0]=new Vector2(skyUL,skyVB);sky.uv[1]=new Vector2(skyUL,skyVT);sky.uv[2]=new Vector2(skyUR,skyVT);sky.uv[3]=new Vector2(skyUR,skyVB);
  var sr=sky.Finish("Cloudline",cam.transform,horizon).GetComponent<MeshRenderer>();sr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;legacyCloudline=sr;
  horizon.mainTexture.wrapMode=TextureWrapMode.Clamp;
  Ground();
  Structures();
  Vegetation();
  Tree(-4.22f,6.65f,6.2f);Tree(-5.15f,19.85f,5.6f);
  Harbour();BuildPark();
  HeadlandPlanting();
  buildings=rock.Finish("Rocks and timber",transform,earth).GetComponent<Renderer>();
  crowns=leaf.Finish("Sunlit foliage",transform,tree).GetComponent<Renderer>();rock=leaf=land=null;
 }
 void Ground(){
  const int nx=180,nz=220;
  // Preserve the original random sequence and full detail along the playable route.
  int stride=0;
  for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
   float grain=F(.91f,1.06f);
   if(Abs(i-90)>30&&i%4!=0)continue;
   if((j<24||j>152)&&j%4!=0)continue;
   if(j==0)stride++;
   float x=(i-nx/2)*.4f,z=j*.4f-14,b=Bank(x,z);
   float p=Path(x,z),h=H(x,z);
   Color turf=Color.Lerp(Hex(0x437527),Hex(0xadc73b),PerlinNoise(x*.48f+2,z*.48f+6));
   Color trail=Color.Lerp(Hex(0xb18b5a),Hex(0xf3d69d),PerlinNoise(x*1.1f+5,z*1.1f));
   float width=z>20?2.2f:1.29f;
   Color c=Color.Lerp(turf,trail,SmoothStep(0,1,(width+.21f-p)*2.6f));
   c=Color.Lerp(Hex(0x615c46),c,SmoothStep(0,1,(b-1.45f)*.83f));
   if(z< -5)h-=3;
   int k=land.Add(new V(x,h,z),c*grain);
   if(i*j>0)land.Join(k-stride-1,k-1,k,k-stride);
  }
  var groundMaterial=new Material(earth);groundMaterial.SetFloat("_Pasture",1);
  land.Finish("Windward meadows",transform,groundMaterial).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  Form stream=new();
  for(int i=0;i<=100;i++){
   float x=i*.75f-37.5f;
   for(int j=0;j<=8;j++){
    float z=Stream(x)+(j-4)*.82f;
    int k=stream.Add(new V(x,.033f,z),Color.Lerp(Hex(0x239bc5),Hex(0x98efdf),Abs(j-4)*.28f));
    if(i*j>0)stream.Join(k-10,k-9,k,k-1);
   }
  }
  stream.Finish("Snowmelt",transform,water);
  for(int i=0;i<290;i++){
   float x=F(-28,28),z=Stream(x)+(R.value>.5?1:-1)*F(1.84f,2.94f);
   if(Bridge(x,z))continue;
   Stone(At(x,z),F(.1f,.62f));
  }
  for(int i=0;i<300;i++){
   float z=F(-4,39),x=Track(z)+F(-1.62f,1.62f);
   if(Bridge(x,z))continue;
   float r=F(.016f,.087f);
   rock.Ball(At(x,z),new V(r,.017f,r*.59f),Hex(0xbca07b)*F(.68f,1.2f),4);
  }
 }
 void Stone(V p,float r){
  rock.RoundProp(p,new V(r,r*F(.44f,.97f),r*.84f),Hex(0xaaa89f)*F(.72f,1.2f),r<.42f?4:8,.19f,Quaternion.Euler(F(-17,19),F(0,180),F(-22,23)));
 }
 void Crown(V p,float r,Color c){
  for(int i=0;i<3;i++){
   float a=i*1.04f+.13f;
   V v=new V(Cos(a),0,Sin(a));v*=r;V u=V.up*r*F(.41f,.6f);
   leaf.Quad(p-v-u,p-v+u,p+v+u,p+v-u,c);
  }
 }
 void Tree(float x,float z,float h){
  V p=At(x,z)-V.up*.18f;
  Color bark=Hex(0x68412d),tint=Color.Lerp(Hex(0x66b6a3),Hex(0xc1e396),R.value);
  V end=p+new V(.12f,h*.76f,0);
  rock.PropPipe(p,end,.058f*h,.02f*h,bark,Abs(x)>13?5:8);
  for(int i=0;i<7;i++){
   float a=i*2.4f;
   V d=new V(Sin(a),0,Cos(a));
   V tip=p+(d*F(.16f,.29f)+V.up*F(.58f,.9f))*h;
   rock.PropPipe(V.Lerp(p,end,F(.37f,.72f)),tip,h*.021f,h*.009f,bark,Abs(x)>13?3:5,false);
   Crown(tip,h*F(.22f,.385f),tint*F(.77f,1.28f));
   if(z<35&&Abs(x)<16)rock.PropPipe(p+V.up*.81f,p+d*h*.14f,.22f,.044f,bark,4,false);
  }
  Crown(end+V.up*h*.16f,h*.39f,tint*1.17f);
  if(Abs(x)<16)walls.Add(new Vector4(x,z,h*.055f+.23f,h*.055f+.23f));
 }
 void Vegetation(){
  Tree(-10.35f,2.7f,6.1f);Tree(8.9f,4.7f,6);Tree(-10,17.9f,5);Tree(12,19.5f,6);
  for(int i=0;i<89;i++){
   float x=F(14,32)*(i%2*2-1),z=F(-5,62);
   if(x>29||x>15&&z>40)continue;
   if(Bank(x,z)>3.4f)Tree(x,z,F(3.3f,6.7f));
  }
  for(int i=0;i<25;i++)Tree(F(-27,12),F(48,68),F(2.5f,4.7f));
  for(int i=0;i<205;i++){
   float x=F(3.1f,23)*(i%2*2-1),z=F(-5,52);
   if((z<8&&x< -4&&x> -10)||Bank(x,z)<3.3f||z>18&&Abs(x)<10)continue;
   if(i%3==0)Crown(At(x,z),F(.62f,1.77f),Hex(0xb5e68e));
   else Stone(At(x,z),F(.26f,1.48f));
  }
  var sections=new Form[7];for(int j=0;j<7;j++)sections[j]=new Form();
  for(int i=0;i<24500;i++){
   float x=F(-15,15),z=F(-6,46);
   if(Bank(x,z)<2.47f||Path(x,z)<(z>20?2.1f:1.25f)+F(-.13f,.28f))continue;
   V p=At(x,z)-V.up*.03f;
   flora=sections[Clamp((int)((z+6)/8),0,6)];
   float h=(.09f+.29f*PerlinNoise(x*.96f+9,z*.89f))*F(.57f,1.6f);
   float tint=PerlinNoise(x*.47f+1,z*.47f+7);
   Color baseC=Color.Lerp(Hex(0x316329),Hex(0x95b626),tint);
   for(int j=0;j<4;j++){
    float a=F(0,6.28f);V u=new V(Sin(a),0,Cos(a));
    V root=p+u*.066f;
    V side=V.Cross(u,V.up)*F(.013f,.023f);
    float reach=F(.6f,1.15f),shade=F(.18f,.8f);
    if(j>=(Abs(x)>9?1:Abs(x)>5?2:4))continue;
    int k=flora.Add(root-side,baseC*.63f);
    flora.Add(root+side,baseC*.67f);
    flora.Add(root+u*h*.47f+V.up*h*reach,Color.Lerp(baseC,Hex(0xe2ea52),shade),.5f,1);
    flora.Tri(k,k+1,k+2);
   }
   if(i%27==0){
    V tip=p+V.up*(h+.117f);Color col=i%5==0?Hex(0x9189ff):i%3==0?Hex(0xffc427):Color.white;
    rock.PropPipe(p,tip,.009f,.005f,baseC,3);
    for(int j=0;j<5;j++){
     V d=new V(Sin(j*1.257f),.46f,Cos(j*1.257f))*.062f;
     V s=V.Cross(d,V.up)*.38f;
     rock.Quad(tip,tip+d*.67f+s,tip+d,tip+d*.67f-s,col);
    }
    rock.Ball(tip,V.one*.017f,Hex(0xffbd2a),4);
   }
  }
  for(int i=0;i<7;i++){
   bands[i]=sections[i].Finish("Meadow "+i,transform,plant).GetComponent<Renderer>();
   bands[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  flora=null;
 }
}

