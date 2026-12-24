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
   BuildAt(path);
   EditorApplication.Exit(0);
  }catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
 }
 static void BuildAt(string path){
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
  PlayerSettings.WebGL.memorySize=512;
  PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
  var result=BuildPipeline.BuildPlayer(new[]{"Assets/Valley.unity"},path,BuildTarget.WebGL,BuildOptions.None);
  if(result.summary.result!=BuildResult.Succeeded) throw new System.Exception("WebGL build failed: "+result.summary.result);
 }
}
