using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
public static class RoomPerfMeshImport {
 public static void Import(){
  try{
   string root=Environment.GetEnvironmentVariable("SKYPORT_ROOM_LOD");
   if(string.IsNullOrWhiteSpace(root)||!Directory.Exists(root))throw new Exception("SKYPORT_ROOM_LOD must identify the verified simplification output.");
   int before=0,after=0,changed=0;
   foreach(int group in new[]{13,15,16,18,21,23,24,29,30,31,32}){
    var path=$"Assets/RoomLabCandidate/Generated/group_{group:D2}.asset";
    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if(!mesh||mesh.subMeshCount!=1)throw new Exception("Missing single-submesh asset "+path);
    var originalBounds=mesh.bounds;int old=(int)mesh.GetIndexCount(0)/3;
    using var reader=new BinaryReader(File.OpenRead(Path.Combine(root,$"mesh_{group:D2}.bytes")));
    if(new string(reader.ReadChars(4))!="RLM1")throw new Exception("Unexpected format");
    int nv=reader.ReadInt32(),ni=reader.ReadInt32();
    if(nv<=0||ni<=0||ni%3!=0||reader.BaseStream.Length!=12L+32L*nv+4L*ni||ni/3>=old)throw new Exception("Invalid mesh "+path);
    var v=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ix=new int[ni];
    for(int i=0;i<nv;i++){v[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());n[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());if(!float.IsFinite(v[i].x)||!float.IsFinite(v[i].y)||!float.IsFinite(v[i].z)||!float.IsFinite(n[i].x)||!float.IsFinite(n[i].y)||!float.IsFinite(n[i].z)||!float.IsFinite(uv[i].x)||!float.IsFinite(uv[i].y))throw new Exception("Non-finite vertex");}
    for(int i=0;i<ni;i++){ix[i]=reader.ReadInt32();if(ix[i]<0||ix[i]>=nv)throw new Exception("Index out of bounds");}
    mesh.Clear(false);mesh.indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16;mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.SetIndices(ix,MeshTopology.Triangles,0,false);
    mesh.RecalculateTangents();mesh.bounds=originalBounds;EditorUtility.SetDirty(mesh);
    before+=old;after+=ni/3;changed++;Debug.Log($"ROOM_PERF_MESH group={group} old={old} new={ni/3} vertices={nv}");
   }
   AssetDatabase.SaveAssets();Debug.Log($"ROOM_PERF_IMPORT_PASS changed={changed} old={before} new={after}");
   EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
}
