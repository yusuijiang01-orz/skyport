using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class WebForge {
 public static void Build(){
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
  PlayerSettings.WebGL.memorySize=512;
  PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
  var result=BuildPipeline.BuildPlayer(new[]{"Assets/Valley.unity"},"../站点/MioWeb",BuildTarget.WebGL,BuildOptions.None);
  if(result.summary.result!=BuildResult.Succeeded) throw new System.Exception("WebGL build failed: "+result.summary.result);
 }
}
