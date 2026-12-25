using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;
using System.IO;

public static class CapitalFullLocalBuild {
 public static void Build(){
  try{
   var mf=GrandCapitalFullData.LoadManifest();
   if(mf==null)throw new Exception("Complete city manifest not imported");
   var grid=GrandCapitalFullData.LoadGrid(mf);int triangles=0;
   foreach(var chunk in mf.parts){var part=GrandCapitalFullData.LoadPart(chunk);triangles+=part.Indices.Length/3;}
   if(triangles!=mf.triangles||!grid.TryHeight(0,-112,out _))throw new Exception("Native city import validation mismatch");
   Debug.Log("FULL_CAPITAL_ASSET_IMPORT_PASS "+mf.allLandmarks+" landmarks "+triangles+" triangles "+grid.OpenCount+" open cells");
   // Isolate PlayerPrefs for the offline local preview executable so it
   // cannot load or overwrite the actual Skyport player's saves.
   PlayerSettings.companyName="SkyportCapitalPreview";
   PlayerSettings.productName="Skyport Complete Capital Local Preview";
   PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
   PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
   PlayerSettings.colorSpace=ColorSpace.Gamma;PlayerSettings.usePlayerLog=true;
   var root=Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName;
   var path=Path.Combine(root,"LocalPreviewBuild","SkyportCapitalPreview.exe");
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Valley.unity"},locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
   if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Windows local preview build failed: "+result.summary.result);
   Debug.Log("FULL_CAPITAL_WINDOWS_BUILD_PASS "+path);
   EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
}
