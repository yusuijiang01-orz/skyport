using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
class Program {
 static int checks;
 static void Assert(bool ok,string msg){checks++;if(!ok)throw new Exception(msg);}
 static string Root(){
  var d=new DirectoryInfo(Directory.GetCurrentDirectory());
  while(d!=null&&!Directory.Exists(Path.Combine(d.FullName,"SkyportUnity")))d=d.Parent;
  return d?.FullName??throw new Exception("project root");
 }
 static void Walk(GrandCapitalGrid g,(float x,float z,float h)[] p){
  float x=p[0].x,z=p[0].z;
  Assert(g.TryHeight(x,z,out float y)&&Math.Abs(y-p[0].h)<.35f,"start height");
  for(int i=1;i<p.Length;i++){
   float length=MathF.Sqrt(MathF.Pow(p[i].x-x,2)+MathF.Pow(p[i].z-z,2));
   int limit=Math.Max(1,(int)Math.Ceiling(length/.32f))+60;
   for(int j=0;j<limit;j++){
    float dx=p[i].x-x,dz=p[i].z-z,l=MathF.Sqrt(dx*dx+dz*dz);if(l<.06f)break;
    float f=Math.Min(.32f,l)/l,old=y;
    g.Move(ref x,ref z,dx*f,dz*f,out y);
    Assert(Math.Abs(y-old)<=.55f,"max step across substeps");
   }
   Assert(Math.Abs(x-p[i].x)<.09f&&Math.Abs(z-p[i].z)<.09f,$"path {i} blocked: {x},{z} vs {p[i].x},{p[i].z}");
   Assert(Math.Abs(y-p[i].h)<.34f,"destination height");
  }
 }
 static void Reject(byte[] b){
  try{GrandCapitalData.Parse(b);throw new Exception("invalid bundle accepted");}
  catch(InvalidDataException){checks++;}
  catch(EndOfStreamException){checks++;}
 }
 static void Main(){
  string root=Root();var raw=File.ReadAllBytes(Path.Combine(root,"SkyportUnity/Assets/Resources/GrandCapital/Capital.bytes"));
  var pack=GrandCapitalData.Parse(raw);Assert(pack.Parts.Length==61,"mesh parts");Assert(pack.Parts.Sum(p=>p.Indices.Length/3)==285129,"actual native triangle count");
  for(int i=0;i<6;i++){
   var near=GrandCapitalData.ParseNear(File.ReadAllBytes(Path.Combine(root,"SkyportUnity/Assets/Resources/GrandCapital",GrandCapitalDetail.Files[i]+".bytes")),i);
   Assert(near.Length==(i==5?11:i==4?12:i==3?7:8)&&near.Sum(x=>x.Indices.Length/3)==(i==0?69196:i==1?78140:i==2?66458:i==3?89092:i==4?137946:82402),"actual near/FX mesh bundle");
  }
  Assert(GrandCapitalDetail.Select(0,-112,-1)==0&&GrandCapitalDetail.Select(-80,-116,0)==2&&GrandCapitalDetail.Select(57.5f,0,0)==1&&GrandCapitalDetail.Select(0,77,1)==4,"near detail selection");
  Assert(GrandCapitalDetail.Select(-105,-16,0)==3&&GrandCapitalDetail.Select(-105,0,-1)==3,"rune detail selection");
  Assert(GrandCapitalDetail.Select(0,-151,0)==0&&GrandCapitalDetail.Select(0,-151,-1)==-1,"hysteresis prevents threshold churn");
  Assert(GrandCapitalDetail.Select(-84,73,4)==5&&GrandCapitalDetail.Select(-84,96,-1)==5,"academy close selection");
  var g=pack.Grid;using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Art/Town/GrandCapital/Terrain/runtime-bundle.json")));Assert(g.OpenCount==manifest.RootElement.GetProperty("grid").GetProperty("open_cells").GetInt32(),"actual mesh grid count");
  foreach(var route in manifest.RootElement.GetProperty("grid").GetProperty("route_waypoints_x_z_h").EnumerateObject()){
   var points=route.Value.EnumerateArray().Select(a=>(a[0].GetSingle(),a[1].GetSingle(),a[2].GetSingle())).ToArray();
   Walk(g,points);
  }
  float x=0,z=-78;g.Move(ref x,ref z,6,0,out _);Assert(x<4.8f,"gate wall stops player");
  x=-80;z=-101;g.Move(ref x,ref z,6,0,out _);Assert(x< -76.9f,"mine wall stops player");
  x=0;z=-128;g.Move(ref x,ref z,0,-6,out _);Assert(z>=-129.8f,"cliff boundary");
  x=57.5f;z=0;g.Move(ref x,ref z,6,0,out _);Assert(x<59,"portal solid footprint stops player");
  Assert(g.TryHeight(0,99.5f,out float templeH)&&Math.Abs(templeH-24.055f)<.14f&&!g.TryHeight(20,99,out _),"sanctuary chamber and blocked wall");
  Assert(g.TryHeight(-84,96,out float academyH)&&Math.Abs(academyH-23.055f)<.14f&&!g.TryHeight(-80,90,out _),"academy reading hall and blocked masonry");
  Assert(!g.TryHeight(-100,0,out _)&&!g.TryHeight(-118,0,out _),"tower shell and raised edge block passage");
  Assert(!g.TryHeight(138,-52,out _)&&!g.TryHeight(200,0,out _)&&!g.TryHeight(float.NaN,0,out _),"unwalkable and invalid coordinates");
  var city=GrandCapitalGrid.Parse(File.ReadAllBytes(Path.Combine(root,"SkyportUnity/Assets/Resources/GrandCapitalFull/ArtGrid.bytes")));
  foreach(float lane in new[]{-1.85f,0f,1.85f}){
   float cx=lane,cz=-128.5f;
   Assert(city.TryHeight(cx,cz,out float road)&&Math.Abs(road)<.34f,"bridge joins south road "+road);
   for(int i=0;i<66;i++)city.Move(ref cx,ref cz,0,.25f,out _);
   Assert(Math.Abs(cz+112)<.01f,"walk from bridge to gate");
   for(int i=0;i<66;i++)city.Move(ref cx,ref cz,0,-.25f,out _);
   Assert(Math.Abs(cz+128.5f)<.01f,"walk from gate to bridge");
  }
  Assert(CapitalLifeRules.Posts.Length==18&&CapitalLifeRules.Posts.Count(p=>p.Service)==6,"capital population and functional posts");
  foreach(var post in CapitalLifeRules.Posts){
   Assert(CapitalLifeRules.SafePost(city,post),"actor path "+post.Person);
   var path=CapitalLifeRules.FindGuide(city,0,-112,post.X,post.Z);
   Assert(path!=null&&path.Count>0,"arrival reachable "+post.Person);
   float px=0,pz=-112;foreach(var point in path){
    city.Move(ref px,ref pz,point.x-px,point.z-pz,out _);
    Assert(Math.Abs(point.x-px)<.09f&&Math.Abs(point.z-pz)<.09f,"guide uses actual capital walker "+post.Person);
   }
  }
  Assert(CapitalLifeRules.Near(1,2,8,2,3,8,.0f)==false&&!CapitalLifeRules.Near(1,2,8,1,2,22),"city interaction cannot cross terraces");
  Assert(CapitalLifeRules.Near(1,2,8,2,2,8),"city nearby");
  Reject(new byte[18]);Reject(raw[..100]);
  using var inzip=new GZipStream(new MemoryStream(raw),CompressionMode.Decompress);
  using var mem=new MemoryStream();inzip.CopyTo(mem);var bytes=mem.ToArray();bytes[8]=0;
  using var bad=new MemoryStream();using(var gz=new GZipStream(bad,CompressionLevel.Fastest,true))gz.Write(bytes);
  Reject(bad.ToArray());
  int controller=Pass.VerifyCapitalController(root);Console.WriteLine($"PASS {checks+controller} headless packed mesh, collision grid, all routes and stair movement assertions; actual Unity pending.");
 }
}
