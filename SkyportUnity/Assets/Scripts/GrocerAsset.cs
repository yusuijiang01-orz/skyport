using static Form;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
using V4=UnityEngine.Vector4;

public partial class Pass {
 const string GrocerPath="TownLandmarks/grocer-";
 LODGroup grocerLOD;
 Mesh grocerNear,grocerFar;
 Material grocerMaterial;

 static float GrocerNumber(BinaryReader r,float min,float max){
  float value=r.ReadSingle();
  if(!(value>=min&&value<=max))throw new InvalidDataException("SGP1 range");
  return value;
 }
 // Slot order follows the approved GLBs. All slots share a padded atlas and
 // a single submesh, including the silhouette drawn by ShadowField.BakeSun.
 static readonly int[] GrocerTiles={0,0,0,-1,-1,-1,-1,3,4,5,1,2};
 static V4 GrocerRect(int tile,float strength,float roughness){
  if(tile<0)return new V4(0,0,0,roughness);
  int x=tile==1||tile==3||tile==5?512:tile==4?768:0;
  int y=tile<2?0:tile==5?768:512;
  return new V4((x+16)/1024f,(y+16)/1024f,(tile<3?480:224)/1024f,strength);
 }
 static Mesh ReadGrocer(byte[] bytes,bool near){
  int triangles=near?13338:6134;
  using var r=new BinaryReader(new MemoryStream(bytes,false));
  if(r.ReadUInt32()!=0x31504753||r.ReadInt32()!=12||r.ReadInt32()!=triangles)
   throw new InvalidDataException("SGP1 header");
  var positions=new List<V>();var normals=new List<V>();var tangents=new List<V4>();
  var uv=new List<Vector2>();var rects=new List<V4>();var colors=new List<Color>();
  var indices=new List<int>(triangles*3);
  for(int slot=0;slot<12;slot++){
   int start=positions.Count,n=r.ReadInt32(),count=r.ReadInt32(),tile=r.ReadInt32();
   if(tile!=GrocerTiles[slot]||n<3||n>65535-start||count<3||count%3!=0||count>triangles*3-indices.Count)
    throw new InvalidDataException("SGP1 slot");
   float Unit()=>GrocerNumber(r,0,1);
   var factor=new Color(Unit(),Unit(),Unit(),Unit());
   // Three oak slots share a scan but retain darker recesses and polished trim.
   if(tile==0)factor*=slot==0?.53f:slot==1?.78f:1f;
   float roughness=Unit(),strength=Unit();
   var rect=GrocerRect(tile,strength,roughness);
   var lo=Vector2.one*64;var hi=-lo;
   for(int i=0;i<n;i++){
    var p=new V(GrocerNumber(r,-1.61f,1.61f),GrocerNumber(r,-.005f,2.75f),GrocerNumber(r,-.87f,.87f));
    var normal=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    var tangent=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    float sign=r.ReadSingle();
    if(!(Math.Abs(normal.sqrMagnitude-1)<.01f&&Math.Abs(tangent.sqrMagnitude-1)<.01f&&
         Math.Abs(V.Dot(normal,tangent))<.01f&&Math.Abs(sign)==1))
     throw new InvalidDataException("SGP1 tangent frame");
    var st=new Vector2(GrocerNumber(r,-64,64),GrocerNumber(r,-64,64));
    lo=Vector2.Min(lo,st);hi=Vector2.Max(hi,st);
    positions.Add(p);normals.Add(normal);tangents.Add(new V4(tangent.x,tangent.y,tangent.z,sign));
    uv.Add(st);rects.Add(rect);colors.Add(factor);
   }
   if(tile>=0&&(hi.x-lo.x<.00001f||hi.y-lo.y<.00001f))throw new InvalidDataException("SGP1 missing UV");
   for(int i=0;i<count;i++){
    int k=r.ReadUInt16();if(k>=n)throw new InvalidDataException("SGP1 index");
    indices.Add(start+k);
   }
  }
  if(r.BaseStream.Position!=bytes.Length||indices.Count!=triangles*3)throw new InvalidDataException("SGP1 length");
  var mesh=new Mesh{name=near?"Grocer near":"Grocer far"};
  try{
   mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetTangents(tangents);
   mesh.SetUVs(0,uv);mesh.SetUVs(1,rects);mesh.SetColors(colors);
   mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
   return mesh;
  }catch{Destroy(mesh);throw;}
 }
 bool TryBuildGrocer(string label,V center,float yaw){
  if(grocerLOD!=null)return false;
  var near=Resources.Load<TextAsset>(GrocerPath+"near");
  var far=Resources.Load<TextAsset>(GrocerPath+"far");
  var shader=Resources.Load<Shader>(GrocerPath+"pbr");
  var albedo=Resources.Load<Texture2D>(GrocerPath+"albedo");
  var surface=Resources.Load<Texture2D>(GrocerPath+"surface");
  if(!near||!far||!shader||!shader.isSupported||!albedo||!surface)return false;
  Transform root=null;
  try{
   grocerNear=ReadGrocer(near.bytes,true);grocerFar=ReadGrocer(far.bytes,false);
   grocerMaterial=new Material(shader){mainTexture=albedo};
   grocerMaterial.SetTexture("_Surface",surface);
   root=Node(label+" · 新市集摊位",transform,V.zero);
   root.SetPositionAndRotation(center,Quaternion.Euler(0,yaw,0));
   MeshRenderer Level(Mesh mesh){
    var obj=Node(mesh.name,root,V.zero).gameObject;
    obj.AddComponent<MeshFilter>().sharedMesh=mesh;
    var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=grocerMaterial;
    return renderer;
   }
   var close=Level(grocerNear);var distant=Level(grocerFar);
   grocerLOD=root.gameObject.AddComponent<LODGroup>();
   grocerLOD.SetLODs(new[]{new LOD(.24f,new Renderer[]{close}),new LOD(0,new Renderer[]{distant})});
   grocerLOD.RecalculateBounds();
   root.gameObject.AddComponent<GrocerAsset>().Own(grocerNear,grocerFar,grocerMaterial);
   blocks.Add(close);BuildOwnedShopSign(root);
   return true;
  }catch(Exception e){
   if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
   grocerLOD=null;ReleaseGrocer();
   Debug.LogWarning("Grocer uses SKF1: "+e.Message);return false;
  }
 }
 void ReleaseGrocer(){
  if(grocerNear)Destroy(grocerNear);
  if(grocerFar)Destroy(grocerFar);
  if(grocerMaterial)Destroy(grocerMaterial);
 }
}

// Lifetime follows this stall, including when the town scene is unloaded.
public sealed class GrocerAsset:MonoBehaviour {
 Mesh nearMesh,farMesh;
 Material surface;
 public void Own(Mesh close,Mesh distant,Material shared){
  nearMesh=close;farMesh=distant;surface=shared;
 }
 void OnDestroy(){
  if(nearMesh)Destroy(nearMesh);
  if(farMesh)Destroy(farMesh);
  if(surface)Destroy(surface);
 }
}
