using System;
using System.IO;
public sealed class NaturalMineNav {
 public bool LongRoute;
 public const float EntryZ=-13.0f,GateOne=-3.6f,GateTwo=12.0f,SecondEntry=-2.6f,ThirdEntry=12.8f;
 public const float CacheX=-2.6f,CacheZ=-2.1f,SteamX=-3.1f,SteamZ=4.1f;
 public const short Void=short.MinValue;
 readonly short[] heights;
 public readonly int Width,Depth;
 public readonly float X0,Z0,Pitch;
 NaturalMineNav(float x,float z,float pitch,int w,int h,short[] data){X0=x;Z0=z;Pitch=pitch;Width=w;Depth=h;heights=data;}
 public static NaturalMineNav Parse(byte[] bytes){
  using var r=new BinaryReader(new MemoryStream(bytes,false));
  if(r.ReadUInt32()!=0x314e4b53)throw new InvalidDataException("SKN1");
  float x=r.ReadSingle(),z=r.ReadSingle(),pitch=r.ReadSingle();
  int w=r.ReadInt32(),h=r.ReadInt32();
  if(w<3||h<3||w>512||h>512||pitch<=0||pitch>.5f||bytes.Length!=24+2*w*h)throw new InvalidDataException("natural mine nav dimensions");
  var data=new short[w*h];for(int i=0;i<data.Length;i++)data[i]=r.ReadInt16();
  return new NaturalMineNav(x,z,pitch,w,h,data);
 }
 short At(int x,int z)=>x>=0&&x<Width&&z>=0&&z<Depth?heights[z*Width+x]:Void;
 public bool TryHeight(float x,float z,out float y){
  if(LongRoute&&z>=DeepCourse.Start){
   y=DeepCourse.Floor(z);
   return DeepCourse.Surface(x,z);
  }
  float u=(x-X0)/Pitch,v=(z-Z0)/Pitch;
  int i=(int)Math.Floor(u+.5f),j=(int)Math.Floor(v+.5f);
  short h=At(i,j);if(h==Void){y=0;return false;}
  int a=(int)Math.Floor(u),b=(int)Math.Floor(v);
  short h00=At(a,b),h10=At(a+1,b),h01=At(a,b+1),h11=At(a+1,b+1);
  if(h00==Void||h10==Void||h01==Void||h11==Void){y=h*.001f;return true;}
  float tx=u-a,tz=v-b;y=((h00+(h10-h00)*tx)*(1-tz)+(h01+(h11-h01)*tx)*tz)*.001f;
  return true;
 }
 public bool Surface(float x,float z,float radius=.23f){
  if(!TryHeight(x,z,out float center))return false;
  for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
   if(!TryHeight(x+i*radius,z+j*radius,out float h)||Math.Abs(h-center)>.48f)return false;
  return true;
 }
 public bool Walkable(float x,float z,int stage,bool clear,float radius=.23f){
  if(stage==1&&!clear&&z>GateOne||stage==2&&!clear&&z>GateTwo||stage==3&&z<(LongRoute?DeepCourse.BossEntry:ThirdEntry))return false;
  return Surface(x,z,radius);
 }
 public static int ForwardStage(int stage,bool clear,float z){
  if(!clear)return stage;
  if(stage==1&&z>=SecondEntry)return 2;
  if(stage==2&&z>=ThirdEntry)return 3;
  return stage;
 }
 public static float CenterX(int stage)=>stage==2?4:0;
 public static float CenterZ(int stage)=>stage==2?3.8f:stage==3?17.5f:-7;
 public static bool AtCache(float x,float z)=>QuarryDuelRules.Disk(x,z,CacheX,CacheZ,1.55f);
 public static bool SteamHit(float x,float z)=>Math.Abs(x-SteamX)<=1.15f&&Math.Abs(z-SteamZ)<=.85f;
}

// One world-space course drives terrain, contact shadows, camera probes,
// walking and the scripted route tests. The original upper mine is unchanged.
public static class DeepCourse {
 public const float Start=12.5f,BossEntry=270,Boss=275;
 public static readonly int[] Gates={0,76,144,230,270};
 public static readonly int[] Centers={0,44,112,187,250};
 public static readonly int[] Forks={22,38,54};
 public static readonly int[] SwitchX={-7,7,-7,7,0};
 public static readonly int[] SwitchZ={94,100,111,118,129};
 public static int Lane(int fork,bool west)=>((fork==1)^west)?1:-1;
 public static int Circuit(int lamps,int node)=>lamps^((7<<node>>1)&31);
 public static int Solution(int lamps){
  for(int m=0;m<32;m++){
   int state=lamps;
   for(int i=0;i<5;i++)if((m&(1<<i))!=0)state=Circuit(state,i);
   if(state==31)return m;
  }
  return -1;
 }
 public static float Axis(float z){
  if(z<148||z>220)return 0;
  return (float)(8*Math.Sin((z-148)*Math.PI/24));
 }
 static float Ramp(float v)=>Math.Min(1,Math.Max(0,v));
 public static float Floor(float z){
  if(z<78)return .08f;
  if(z<144)return .08f-4*Ramp((z-78)/12);
  if(z<230)return -3.92f-7*Ramp((z-144)/30)+4*Ramp((z-188)/30);
  return -6.92f;
 }
 public static float Width(float z){
  if(z<76)return 2.25f+4*Ramp((z-13)/6)*Ramp((76-z)/6);
  if(z<144)return 2.25f+8*Ramp((z-77)/13)*Ramp((144-z)/12);
  if(z<230)return 1.95f+3.4f*Math.Max(Ramp(1-Math.Abs(z-174)/6),Ramp(1-Math.Abs(z-198)/6));
  if(z<260)return 2.4f+5*Ramp((z-230)/10);
  // A wide, flat threshold keeps the support pillars and the camera
  // inside the same gallery as the beast, including on a missed charge.
  return 7.4f-1.1f*Ramp((z-260)/5);
 }
 public static bool Surface(float x,float z)=>z<=281&&Math.Abs(x-Axis(z))<=Width(z);
}
