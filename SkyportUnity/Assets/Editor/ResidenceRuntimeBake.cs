using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class ResidenceRuntimeBake {
 const string Source="Assets/RoomLabCandidate/Generated/MerchantRoom.prefab";
 const string Target="Assets/RoomLabCandidate/Generated/MerchantRoomRuntime.prefab";
 const string Scene="Assets/Valley.unity";
 [MenuItem("Skyport/Bake physical residence prefab")]
 public static void Bake(){
  // Same fully-disjoint bounds predicate as RoomLabPrepare. Do not modify
  // retained geometry, material assignments, transforms, child order, or UVs.
  var root=PrefabUtility.LoadPrefabContents(Source);int removed=0;int triangles=0;
  try{
   var keep=new List<string>();
   foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)){
    var renderer=filter.GetComponent<MeshRenderer>();var mesh=filter.sharedMesh;
    if(!renderer||!mesh)continue;
    var b=mesh.bounds;
    bool outside=b.min.x>3.25f||b.max.x< -3.25f||b.min.z>2.75f||b.max.z< -4.03f;
    if(!outside){keep.Add(AssetDatabase.GetAssetPath(mesh));continue;}
    if(filter.GetComponent<Collider>()||filter.GetComponents<Component>().Any(c=>!(c is Transform)&&!(c is MeshFilter)&&!(c is MeshRenderer)))
     throw new Exception("Exterior mesh has non-rendering components: "+filter.name);
    for(int j=0;j<mesh.subMeshCount;j++)triangles+=(int)mesh.GetIndexCount(j)/3;
    UnityEngine.Object.DestroyImmediate(renderer);UnityEngine.Object.DestroyImmediate(filter);removed++;
   }
   if(removed<1||keep.Count<1)throw new Exception("Unexpected author layout");
   var saved=PrefabUtility.SaveAsPrefabAsset(root,Target);if(!saved)throw new Exception("Cannot save residence runtime prefab");
   var actual=saved.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&f.GetComponent<MeshRenderer>()).Select(f=>AssetDatabase.GetAssetPath(f.sharedMesh)).ToArray();
   if(!actual.SequenceEqual(keep))throw new Exception("Retained renderer asset order changed");
  }finally{PrefabUtility.UnloadPrefabContents(root);}
  AssetDatabase.ImportAsset(Target,ImportAssetOptions.ForceSynchronousImport);
  var src=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
  var dst=AssetDatabase.LoadAssetAtPath<GameObject>(Target);
  if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src,out string sg,out long si)||!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(dst,out string dg,out long di))throw new Exception("Prefab reference missing");
  string oldRef="roomPrefab: {fileID: "+si+", guid: "+sg+", type: 3}";
  string newRef="roomPrefab: {fileID: "+di+", guid: "+dg+", type: 3}";
  string text=File.ReadAllText(Scene);
  if(text.Contains(oldRef)){
   if(text.IndexOf(oldRef)!=text.LastIndexOf(oldRef))throw new Exception("Ambiguous scene prefab reference");
   File.WriteAllText(Scene,text.Replace(oldRef,newRef));AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceSynchronousImport);
  }else if(!text.Contains(newRef))throw new Exception("Unknown scene prefab reference; no write");
  var deps=new HashSet<string>(AssetDatabase.GetDependencies(Scene,true));
  if(deps.Contains(Source)||!deps.Contains(Target))throw new Exception("Scene dependencies did not switch");
  var dropped=AssetDatabase.GetDependencies(Source,true).Except(AssetDatabase.GetDependencies(Target,true)).Where(x=>!deps.Contains(x)&&x.StartsWith("Assets/RoomLabCandidate/")).ToArray();
  Debug.Log("RESIDENCE_RUNTIME_BAKE_PASS removed="+removed+" triangles="+triangles+" exclusiveDropped="+dropped.Length);
  foreach(var x in dropped)Debug.Log("RESIDENCE_RUNTIME_BAKE_DROP "+x);
 }
 public static void BuildQA(){try{Bake();CapitalFullMobileBuild.BuildQA();}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
