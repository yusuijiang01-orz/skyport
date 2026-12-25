using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;

// Native capital resources and swept grid movement, independent of Unity.
// The binary grid was generated from exactly the bundled far-LOD geometry.
public sealed class GrandCapitalData {
 public const int PartCount=61,TriangleCount=285129;
 public sealed class Part {
  public float[] Positions,Normals;
  public byte[] Colors;
  public int[] Indices;
  public int Count=>Positions.Length/3;
 }
 public readonly Part[] Parts;
 public readonly GrandCapitalGrid Grid;
 GrandCapitalData(Part[] parts,GrandCapitalGrid grid){Parts=parts;Grid=grid;}
 static void Check(bool yes,string error){if(!yes)throw new InvalidDataException(error);}
 static byte[] Exact(BinaryReader r,int n){var b=r.ReadBytes(n);if(b.Length!=n)throw new EndOfStreamException();return b;}
 static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
 static Part ReadPart(byte[] bytes,bool full=false){
  using var r=new BinaryReader(new MemoryStream(bytes,false));
  Check(r.ReadUInt32()==0x31464b53,"capital SKF1");
  int nv=r.ReadInt32(),ni=r.ReadInt32();
  Check(nv>=3&&nv<65535&&ni>=3&&ni%3==0&&ni<=150000&&bytes.Length==12+28*nv+4*ni,"capital mesh size");
  var part=new Part{Positions=new float[3*nv],Normals=new float[3*nv],Colors=new byte[4*nv],Indices=new int[ni]};
  for(int i=0;i<nv;i++){
   float x=r.ReadSingle(),y=r.ReadSingle(),z=r.ReadSingle(),a=r.ReadSingle(),b=r.ReadSingle(),c=r.ReadSingle();
   Check(Finite(x)&&Finite(y)&&Finite(z)&&(full?(Math.Abs(x)<=3000&&Math.Abs(z)<=3000&&y>=-500&&y<=1000):(Math.Abs(x)<=142&&Math.Abs(z)<=136&&y>=-35&&y<=95)),"capital mesh envelope");
   float len=a*a+b*b+c*c;Check(Finite(len)&&len>=.89f&&len<=1.11f,"capital normal");
   int j=i*3;part.Positions[j]=x;part.Positions[j+1]=y;part.Positions[j+2]=z;
   part.Normals[j]=a;part.Normals[j+1]=b;part.Normals[j+2]=c;
   for(int k=0;k<4;k++)part.Colors[i*4+k]=r.ReadByte();
  }
  for(int i=0;i<ni;i++){int v=r.ReadInt32();Check(v>=0&&v<nv,"capital index");part.Indices[i]=v;}
  return part;
 }
 static MemoryStream Expand(byte[] compressed,int compressedLimit,int rawLimit){
  Check(compressed!=null&&compressed.Length>16&&compressed.Length<=compressedLimit,"capital packed size");
  // Bound expansion before allocating any geometry arrays.
  using var zipped=new GZipStream(new MemoryStream(compressed,false),CompressionMode.Decompress);
  var raw=new MemoryStream();byte[] buffer=new byte[32768];
  try{
   while(true){int n=zipped.Read(buffer,0,buffer.Length);if(n<=0)break;Check(raw.Length+n<=rawLimit,"capital expansion limit");raw.Write(buffer,0,n);}
   raw.Position=0;return raw;
  }catch{raw.Dispose();throw;}
 }
 public static Part ParseFullPart(byte[] compressed,int vertices,int triangles,int rawBytes){
  Check(vertices>=3&&vertices<65535&&triangles>=1&&triangles<=48000&&rawBytes==12+28*vertices+12*triangles,"capital full part manifest");
  using var raw=Expand(compressed,2300000,2300000);
  Check(raw.Length==rawBytes,"capital full part expanded length");
  var part=ReadPart(raw.ToArray(),true);
  Check(part.Count==vertices&&part.Indices.Length==triangles*3,"capital full part dimensions");
  return part;
 }
 public static Part[] ParseNear(byte[] compressed,int group){
  Check(group>=0&&group<6,"capital detail group");
  using var raw=Expand(compressed,group==4?1900000:1600000,8000000);
  using var reader=new BinaryReader(raw);
  Check(reader.ReadUInt32()==0x4c434b53&&reader.ReadInt32()==1&&reader.ReadInt32()==(group==5?11:group==4?12:group==3?7:8),"capital near header");
  var parts=new Part[group==5?11:group==4?12:group==3?7:8];int total=0;
  for(int i=0;i<parts.Length;i++){
   int n=reader.ReadInt32();Check(n>=12&&n<=2200000,"capital near part size");
   parts[i]=ReadPart(Exact(reader,n));total+=parts[i].Indices.Length/3;
  }
  int expected=group==0?69196:group==1?78140:group==2?66458:group==3?89092:group==4?137946:82402;
  Check(total==expected&&raw.Position==raw.Length,"capital near mesh manifest");
  return parts;
 }
 public static GrandCapitalData Parse(byte[] compressed){
  using var raw=Expand(compressed,6200000,24000000);
  using var reader=new BinaryReader(raw);
  Check(reader.ReadUInt32()==0x50434b53&&reader.ReadInt32()==1&&reader.ReadInt32()==PartCount,"capital bundle header");
  var parts=new Part[PartCount];int total=0;
  for(int i=0;i<parts.Length;i++){
   int n=reader.ReadInt32();Check(n>=12&&n<=2200000,"capital part size");
   parts[i]=ReadPart(Exact(reader,n));total+=parts[i].Indices.Length/3;
  }
  Check(total==TriangleCount,"capital triangle manifest");
  int gridLength=reader.ReadInt32();Check(gridLength==24+561*521*2,"capital grid size");
  var grid=GrandCapitalGrid.Parse(Exact(reader,gridLength));
  Check(raw.Position==raw.Length,"capital trailing data");
  return new GrandCapitalData(parts,grid);
 }
}
public sealed class GrandCapitalGrid {
 const short Missing=short.MinValue;
 readonly short[] cells;
 public readonly int Width,Depth;
 public readonly float X0,Z0,Step;
 public int OpenCount{get;private set;}
 GrandCapitalGrid(int nx,int nz,float x0,float z0,float step,short[] data){
  Width=nx;Depth=nz;X0=x0;Z0=z0;Step=step;cells=data;
  foreach(short h in data)if(h!=Missing)OpenCount++;
 }
 public static GrandCapitalGrid Parse(byte[] data){
  using var r=new BinaryReader(new MemoryStream(data,false));
  if(r.ReadUInt32()!=0x4e434b53)throw new InvalidDataException("capital grid magic");
  int x=r.ReadInt32(),z=r.ReadInt32();float x0=r.ReadSingle(),z0=r.ReadSingle(),step=r.ReadSingle();
  if(x!=561||z!=521||x0!=-140||z0!=-130||step!=.5f||data.Length!=24+2*x*z)throw new InvalidDataException("capital grid header");
  var h=new short[x*z];
  for(int i=0;i<h.Length;i++){
   var n=r.ReadInt16();if(n!=Missing&&(n< -15||n>2450))throw new InvalidDataException("capital ground height");h[i]=n;
  }
  var result=new GrandCapitalGrid(x,z,x0,z0,step,h);
  if(result.OpenCount<150000||!result.TryHeight(0,-112,out _))throw new InvalidDataException("capital grid incomplete");
  return result;
 }
 static float SafeStep(float x,float z)=>Math.Abs(x+105)<=1.25f&&z>=-14.3f&&z<=-10.7f?.43f:.34f;
 bool Cell(int x,int z,out float h){
  h=0;if(x<0||z<0||x>=Width||z>=Depth)return false;
  short v=cells[z*Width+x];if(v==Missing)return false;h=v*.01f;return true;
 }
 public bool TryHeight(float x,float z,out float h){
  h=0;if(float.IsNaN(x)||float.IsInfinity(x)||float.IsNaN(z)||float.IsInfinity(z))return false;
  float u=(x-X0)/Step,v=(z-Z0)/Step;
  if(u<0||v<0||u>Width-1||v>Depth-1)return false;
  int ix=(int)Math.Floor(u+.5f),iz=(int)Math.Floor(v+.5f);
  if(!Cell(ix,iz,out h))return false;
  // Continuous grades use bilinear height only if all four samples are
  // within one safe step. Never interpolate across blocked cells/cliff edges.
  int i=(int)Math.Floor(u),j=(int)Math.Floor(v);
  if(Cell(i,j,out float a)&&Cell(i+1,j,out float b)&&Cell(i,j+1,out float c)&&Cell(i+1,j+1,out float d)){
   float lo=Math.Min(Math.Min(a,b),Math.Min(c,d)),hi=Math.Max(Math.Max(a,b),Math.Max(c,d));
   if(hi-lo<=.32f){float tx=u-i,tz=v-j;h=(a+(b-a)*tx)*(1-tz)+(c+(d-c)*tx)*tz;}
  }
  return true;
 }
 public bool Move(ref float x,ref float z,float dx,float dz,out float height){
  height=0;if(!TryHeight(x,z,out height)||float.IsNaN(dx)||float.IsNaN(dz)||float.IsInfinity(dx)||float.IsInfinity(dz))return false;
  float length=(float)Math.Sqrt(dx*dx+dz*dz);if(length>8)return false;
  int n=Math.Max(1,(int)Math.Ceiling(length/.10f));float sx=dx/n,sz=dz/n;
  bool moved=false;
  for(int i=0;i<n;i++){
   bool corner=sx==0||sz==0||
    TryHeight(x+sx,z,out float xh)&&Math.Abs(xh-height)<=SafeStep(x+sx,z)&&TryHeight(x,z+sz,out float zh)&&Math.Abs(zh-height)<=SafeStep(x,z+sz);
   if(corner&&TryHeight(x+sx,z+sz,out float h)&&Math.Abs(h-height)<=SafeStep(x+sx,z+sz)){x+=sx;z+=sz;height=h;moved=true;continue;}
   if(sx!=0&&TryHeight(x+sx,z,out h)&&Math.Abs(h-height)<=SafeStep(x+sx,z)){x+=sx;height=h;moved=true;}
   if(sz!=0&&TryHeight(x,z+sz,out h)&&Math.Abs(h-height)<=SafeStep(x,z+sz)){z+=sz;height=h;moved=true;}
  }
  return moved;
 }
}

// A single close landmark replaces its far batch. Hysteresis keeps the
// avatar from repeatedly reloading when standing on a threshold.
public static class GrandCapitalDetail {
 public static readonly string[] Files={"GateNear","PortalNear","MineNear","RuneNear","SanctuaryNear","AcademyNear"};
 public static readonly int[] FarStart={9,17,24,32,38,50};
 public static readonly int[] FarCount={8,7,8,6,12,11};
 static readonly float[] X={0,68,-80,-105,0,-84},Z={-78,0,-101,0,99,91},Radius={70,55,55,55,65,55};
 static float Distance(int i,float x,float z)=>(float)Math.Sqrt((x-X[i])*(x-X[i])+(z-Z[i])*(z-Z[i]));
 public static int Select(float x,float z,int current){
  if(float.IsNaN(x)||float.IsNaN(z)||float.IsInfinity(x)||float.IsInfinity(z))return -1;
  int best=-1;float distance=float.MaxValue;
  for(int i=0;i<Files.Length;i++){float d=Distance(i,x,z);if(d<Radius[i]&&d<distance){distance=d;best=i;}}
  if(current>=0&&current<Files.Length){
   float d=Distance(current,x,z);
   if(d<=Radius[current]+12&&(best<0||d<=distance+8))return current;
  }
  return best;
 }
}
