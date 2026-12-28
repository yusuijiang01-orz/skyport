using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class WebForge {
 public static void Build(){BuildAt("../站点/MioWeb");}
 // GitHub Actions builds only to the checkout's artifact folder.
 // It must not overwrite the original developer's live-deployment directory.
 public static void BuildCI(){
  try{
   var project=System.IO.Directory.GetParent(Application.dataPath).FullName;
   var root=System.IO.Directory.GetParent(project).FullName;
   var path=System.IO.Path.Combine(root,"build","WebGL","MioWeb");
   System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
   BuildAt(path,true);
   EditorApplication.Exit(0);
  }catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
 }
 // Public staging build: never define the local QA bypass.
 public static void BuildCloudCandidate(){
  try{
   var project=System.IO.Directory.GetParent(Application.dataPath).FullName;
   var root=System.IO.Directory.GetParent(project).FullName;
   var path=System.IO.Path.Combine(root,"build","WebGL","MioWeb");
   System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
   BuildAt(path,false);
   EditorApplication.Exit(0);
  }catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
 }
 static void BuildAt(string path,bool localQa=false){
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
  PlayerSettings.WebGL.memorySize=512;
  PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
  var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
   scenes=new[]{"Assets/Valley.unity"},locationPathName=path,target=BuildTarget.WebGL,options=BuildOptions.None,
   extraScriptingDefines=localQa?new[]{"SKYPORT_LOCAL_QA"}:System.Array.Empty<string>()
  });
  if(result.summary.result!=BuildResult.Succeeded) throw new System.Exception("WebGL build failed: "+result.summary.result);
 }
}
