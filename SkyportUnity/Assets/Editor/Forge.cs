using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class Forge {
 public static void Build(){
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  new GameObject("Skyport • Mountain Pass").AddComponent<Pass>();
  string file="Assets/Valley.unity";
  EditorSceneManager.SaveScene(scene,file);
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(file,true)};
  PlayerSettings.companyName="Skyport";
  PlayerSettings.productName="Skyport Valley";
  PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
  PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  PlayerSettings.colorSpace=ColorSpace.Gamma;
  PlayerSettings.usePlayerLog=true;
  foreach(string name in new[]{"Canopy","MioPortrait","Alpine"}){
   var m=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+name+".png");
   m.maxTextureSize=name=="Alpine"?2048:name=="MioPortrait"?512:1024;
   m.alphaIsTransparency=name=="Canopy";m.mipmapEnabled=name!="MioPortrait";
   m.SaveAndReimport();
  }
  var result=BuildPipeline.BuildPlayer(new[]{file},System.IO.Path.Combine(System.IO.Path.GetFullPath("../Build"),"Skyport.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(result.summary.result!=BuildResult.Succeeded) throw new System.Exception("Build failed");
 }
}
