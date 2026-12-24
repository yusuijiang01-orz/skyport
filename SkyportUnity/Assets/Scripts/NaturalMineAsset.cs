using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;

// Native resource loader: independent of FBX and optional glTF packages.
// Source geometry is converted offline into immutable binary mesh and terrain assets.
public partial class Pass {
 bool naturalMine;
 NaturalMineNav naturalNav;
 readonly List<Material> naturalMineMaterials=new();
 static string MineString(BinaryReader r){
  int n=r.ReadUInt16();if(n>512)throw new InvalidDataException("mesh string");
  return Encoding.UTF8.GetString(r.ReadBytes(n));
 }
 bool TryBuildNaturalMine(){
  var raw=Resources.Load<TextAsset>("NaturalMine/mine-mesh");
  var nav=Resources.Load<TextAsset>("NaturalMine/mine-nav");
  var shader=Resources.Load<Shader>("NaturalMine/NaturalMineLit");
  if(raw==null||nav==null||shader==null||!shader.isSupported){Debug.LogWarning("Natural mine resource or shader unavailable; use existing route");return false;}
  Transform model=null;
  try{
   var map=NaturalMineNav.Parse(nav.bytes);
   model=Node("Natural Mine · native asset",mineRouteRoot,V.zero);
   using var r=new BinaryReader(new MemoryStream(raw.bytes,false));
   if(r.ReadUInt32()!=0x314d4b53)throw new InvalidDataException("SKM1");
   int count=r.ReadInt32();if(count<1||count>64)throw new InvalidDataException("mesh group count");
   for(int j=0;j<count;j++){
    string name=MineString(r),texture=MineString(r);
    Color tintColor=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
    Color emission=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
    int nv=r.ReadInt32(),ni=r.ReadInt32();
    if(nv<3||nv>250000||ni<3||ni>750000||ni%3!=0)throw new InvalidDataException("mesh dimensions");
    var verts=new V[nv];var normals=new V[nv];var uv=new Vector2[nv];var baked=new Color[nv];
    for(int i=0;i<nv;i++){
     verts[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     normals[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
     baked[i]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
    }
    var indices=new int[ni];for(int i=0;i<ni;i++){
     int at=r.ReadInt32();if(at<0||at>=nv)throw new InvalidDataException("mesh index");indices[i]=at;
    }
    var t=Node(name,model,V.zero);var filter=t.gameObject.AddComponent<MeshFilter>();
    var mesh=new Mesh{name=name,indexFormat=nv>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
    mesh.vertices=verts;mesh.normals=normals;mesh.uv=uv;mesh.colors=baked;mesh.triangles=indices;mesh.RecalculateBounds();
    filter.sharedMesh=mesh;
    var mat=new Material(shader);naturalMineMaterials.Add(mat);
    mat.SetColor("_Tint",tintColor);mat.SetColor("_EmissionTint",emission);
    if(!string.IsNullOrEmpty(texture)){
     var tex=Resources.Load<Texture2D>("NaturalMine/"+texture+"-base");
     if(tex==null)throw new InvalidDataException("mine texture missing: "+texture);
     mat.mainTexture=tex;
    }
    var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   }
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("trailing mesh bytes");
   naturalNav=map;naturalMine=true;
   return true;
  }catch(Exception e){
   Debug.LogWarning("Natural mine unavailable; use existing route: "+e.Message);
   if(model!=null)DestroyMineObject(model);
   ReleaseNaturalMineMaterials();naturalMine=false;naturalNav=null;return false;
  }
 }
 void ReleaseNaturalMineMaterials(){foreach(var m in naturalMineMaterials)if(m!=null)Destroy(m);naturalMineMaterials.Clear();}
 float MineFloor(float localX,float localZ)=>naturalMine&&naturalNav.TryHeight(localX,localZ,out float y)?y:0;
 float MineGroundWorld(V world)=>MineOrigin.y+MineFloor(world.x-MineOrigin.x,world.z-MineOrigin.z);
 float MineEntryZ=>naturalMine?NaturalMineNav.EntryZ:QuarryRouteRules.EntryZ;
 float MineSecondEntry=>naturalMine?NaturalMineNav.SecondEntry:QuarryRouteRules.SecondEntry;
 float MineThirdEntry=>naturalMine?NaturalMineNav.ThirdEntry:QuarryRouteRules.ThirdEntry;
 float MineCacheX=>naturalMine?NaturalMineNav.CacheX:QuarryRouteRules.CacheX;
 float MineCacheZ=>naturalMine?NaturalMineNav.CacheZ:QuarryRouteRules.CacheZ;
 int MineForwardStage(int stage,bool clear,float z)=>naturalMine?NaturalMineNav.ForwardStage(stage,clear,z):QuarryRouteRules.ForwardStage(stage,clear,z);
 V NaturalEncounterPoint(V p){
  if(!naturalMine)return p;
  V local=p-MineOrigin;
  if(naturalNav.Surface(local.x,local.z,.35f))return new V(p.x,MineGroundWorld(p),p.z);
  for(int ring=1;ring<=15;ring++){
   for(int j=0;j<16;j++){
    float a=j*Mathf.PI/8;
    float x=local.x+ring*.20f*Mathf.Cos(a),z=local.z+ring*.20f*Mathf.Sin(a);
    if(naturalNav.Surface(x,z,.35f))return MineOrigin+new V(x,MineFloor(x,z),z);
   }
  }
  return p;
 }
}
