using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using V4=UnityEngine.Vector4;

public partial class Pass {
 Transform[] tradeCounterRoots=new Transform[2];
 // One batched static renderer per counter, reusing the exact existing
 // grocer atlas, normal/roughness and harbor shadow/day-night shader.
 static Mesh ReadTradeMesh(TextAsset raw,string key){
   using var r=new BinaryReader(new MemoryStream(raw.bytes,false));
   if(r.ReadUInt32()!=0x31505453)throw new InvalidDataException("STP1 header");
   int nv=r.ReadInt32(),ni=r.ReadInt32();
   if(nv<3||nv>65535||ni<3||ni%3!=0||ni>51000||r.BaseStream.Length!=12L+nv*76L+ni*4L)throw new InvalidDataException("STP1 dimensions");
   var pos=new List<V>(nv);var normal=new List<V>(nv);var tangent=new List<V4>(nv);
   var uv=new List<Vector2>(nv);var rect=new List<V4>(nv);var factor=new List<Color>(nv);
   for(int i=0;i<nv;i++){
    var p=new V(GrocerNumber(r,-1.61f,1.61f),GrocerNumber(r,-.005f,2.75f),GrocerNumber(r,-.87f,.87f));
    var n=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    var t=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());float sign=r.ReadSingle();
    if(!(Math.Abs(n.sqrMagnitude-1)<.014f&&Math.Abs(t.sqrMagnitude-1)<.014f&&Math.Abs(V.Dot(n,t))<.014f&&Math.Abs(sign)==1))throw new InvalidDataException("STP1 tangent");
    var st=new Vector2(GrocerNumber(r,-64,64),GrocerNumber(r,-64,64));
    int tile=r.ReadInt32();if(tile< -1||tile>2)throw new InvalidDataException("STP1 atlas");
    float strength=GrocerNumber(r,0,1),rough=GrocerNumber(r,0,1);
    var c=new Color(GrocerNumber(r,0,1),GrocerNumber(r,0,1),GrocerNumber(r,0,1),GrocerNumber(r,0,1));
    pos.Add(p);normal.Add(n);tangent.Add(new V4(t.x,t.y,t.z,sign));uv.Add(st);rect.Add(GrocerRect(tile,strength,rough));factor.Add(c);
   }
   var ix=new int[ni];
   for(int i=0;i<ni;i++){ix[i]=r.ReadInt32();if(ix[i]<0||ix[i]>=nv)throw new InvalidDataException("STP1 index");}
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("STP1 trailing bytes");
   var mesh=new Mesh{name=key};mesh.SetVertices(pos);mesh.SetNormals(normal);mesh.SetTangents(tangent);mesh.SetUVs(0,uv);mesh.SetUVs(1,rect);mesh.SetColors(factor);mesh.SetTriangles(ix,0);mesh.RecalculateBounds();
   return mesh;
 }
 bool TryBuildTradeCounter(int kind,string label,V center,float yaw){
  if(kind!=4&&kind!=5)return false;
  string key=kind==4?"smith":"gear";
  var raw=Resources.Load<TextAsset>("TownLandmarks/trade-"+key);
  var shader=Resources.Load<Shader>(GrocerPath+"pbr");
  var albedo=Resources.Load<Texture2D>(GrocerPath+"albedo");
  var surface=Resources.Load<Texture2D>(GrocerPath+"surface");
  if(!raw||!shader||!shader.isSupported||!albedo||!surface)return false;
  Transform root=null;Mesh mesh=null;Material material=null;
  try{
   mesh=ReadTradeMesh(raw,"Trade counter "+key);
   material=new Material(shader){mainTexture=albedo};material.SetTexture("_Surface",surface);
   root=Form.Node(label+" · detailed counter",transform,V.zero);root.SetPositionAndRotation(center,Quaternion.Euler(0,yaw,0));
   root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   var renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
   root.gameObject.AddComponent<GrocerAsset>().Own(mesh,null,material);
   blocks.Add(renderer);tradeCounterRoots[kind-4]=root;
   Debug.Log("TRADE_STALL_NATIVE_PASS "+key+" tris="+(mesh.GetIndexCount(0)/3)+" atlas shared");
   return true;
  }catch(Exception e){
   if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
   if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);
   Debug.LogWarning("Trade counter fallback "+key+": "+e.Message);return false;
  }
 }
}
