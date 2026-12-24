using System;
using System.IO;
public sealed class NaturalMineNav {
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
  if(stage==1&&!clear&&z>GateOne||stage==2&&!clear&&z>GateTwo||stage==3&&z<ThirdEntry)return false;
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
