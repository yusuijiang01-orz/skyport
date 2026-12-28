using System;
using System.IO;
using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 bool compassLandmark,guildLandmark;int marketLandmarks;
 // Original Blender geometry, one static mesh and the existing Valley
 // lighting/day-night material. No plugin or per-frame geometry generation.
 bool TryBuildCompassFountain(V center)=>TryBuildTownLandmark("compass-fountain","罗盘广场 · 航海罗盘喷泉",center,0,1.99f,1.99f,3.68f,1.99f);
 bool TryBuildGuildHall(V center,float yaw){
  guildLandmark=TryBuildTownLandmark("guild-hall","冒险者公会 · 新公会外观",center,yaw,3.4f,3.2f,5.6f,0);
  return guildLandmark;
 }
 bool TryBuildMarketStall(int kind,string name,V center,float yaw){
  if(kind<1||kind>5)return false;
  if(kind==2&&TryBuildGrocer(name,center,yaw)){marketLandmarks++;return true;}
  if((kind==4||kind==5)&&TryBuildTradeCounter(kind,name,center,yaw)){marketLandmarks++;return true;}
  bool built=TryBuildTownLandmark("market-"+kind,name+" · 新市集摊位",center,yaw,1.61f,.87f,2.75f,0);if(built)marketLandmarks++;return built;
 }
 bool TryBuildTownLandmark(string key,string name,V center,float yaw,float halfWidth,float halfDepth,float height,float radius){
  var raw=Resources.Load<TextAsset>("TownLandmarks/"+key);
  if(raw==null){Debug.LogWarning("Town landmark "+key+" absent; use original");return false;}
  Mesh mesh=null;Transform model=null;
  try{
   using var r=new BinaryReader(new MemoryStream(raw.bytes,false));
   if(r.ReadUInt32()!=0x31464b53)throw new InvalidDataException("SKF1");
   int nv=r.ReadInt32(),ni=r.ReadInt32();
   if(nv<3||nv>65535||ni<3||ni%3!=0||ni>90000)throw new InvalidDataException("fountain mesh size");
   var vert=new V[nv];var norm=new V[nv];var color=new Color32[nv];var uv=new Vector2[nv];
   for(int i=0;i<nv;i++){
    var p=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    var n=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    if(float.IsNaN(p.sqrMagnitude)||float.IsInfinity(p.sqrMagnitude)||Math.Abs(p.x)>halfWidth||Math.Abs(p.z)>halfDepth||(radius>0&&p.x*p.x+p.z*p.z>radius*radius)||p.y<-.005f||p.y>height||float.IsNaN(n.sqrMagnitude)||n.sqrMagnitude<.9f||n.sqrMagnitude>1.1f)
     throw new InvalidDataException("town landmark collision envelope or normal");
    vert[i]=p;norm[i]=n;color[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
   }
   var tris=new int[ni];for(int i=0;i<ni;i++){int j=r.ReadInt32();if(j<0||j>=nv)throw new InvalidDataException("fountain indices");tris[i]=j;}
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("fountain extra data");
   mesh=new Mesh{name=key+" native"};mesh.vertices=vert;mesh.normals=norm;mesh.colors32=color;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateBounds();
   model=Node(name,transform,V.zero);model.position=center;model.rotation=Quaternion.Euler(0,yaw,0);
   var filter=model.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
   var renderer=model.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=earth;blocks.Add(renderer);
   return true;
  }catch(Exception e){
   Debug.LogWarning("Town landmark "+key+" fallback: "+e.Message);
   if(model!=null)Destroy(model.gameObject);if(mesh!=null)Destroy(mesh);return false;
  }
 }
}
