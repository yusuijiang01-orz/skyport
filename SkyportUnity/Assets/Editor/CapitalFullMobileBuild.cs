using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;
using System.IO;
public static class CapitalFullMobileBuild {
 public static void BuildQA(){Build(true);}
 public static void BuildRelease(){Build(false);}
 static void Build(bool qa){
  try{
   const string merchantBake="Assets/Resources/GrandCapitalFull/MerchantBake/Lighting.png";
   var imageImporter=AssetImporter.GetAtPath(merchantBake) as TextureImporter;
   if(imageImporter!=null){
    // Preserve actual authored atlas resolution, isolated UV chart edges and
    // mipmaps. Avoid a full uncompressed texture in the mobile data bundle.
    bool change=imageImporter.maxTextureSize!=4096||imageImporter.wrapMode!=TextureWrapMode.Clamp||imageImporter.filterMode!=FilterMode.Trilinear||!imageImporter.mipmapEnabled||imageImporter.textureCompression!=TextureImporterCompression.CompressedHQ||imageImporter.alphaSource!=TextureImporterAlphaSource.None;
    if(change){imageImporter.maxTextureSize=4096;imageImporter.wrapMode=TextureWrapMode.Clamp;imageImporter.filterMode=FilterMode.Trilinear;imageImporter.mipmapEnabled=true;imageImporter.textureCompression=TextureImporterCompression.CompressedHQ;imageImporter.alphaSource=TextureImporterAlphaSource.None;imageImporter.SaveAndReimport();}
   }
   var m=GrandCapitalFullData.LoadManifest();
   if(m==null||!m.mobileCandidate||m.allLandmarks!=8)throw new Exception("mobile author assets absent");
   var grid=GrandCapitalFullData.LoadGrid(m);int tris=0,near=0;
   foreach(var q in m.parts)tris+=GrandCapitalFullData.LoadPart(q).Indices.Length/3;
   foreach(var g in m.nearGroups)foreach(var q in g.parts)near+=GrandCapitalFullData.LoadPart(q).Indices.Length/3;
   if(tris!=m.triangles||!grid.TryHeight(0,-112,out _))throw new Exception("mobile author mesh/nav import mismatch");
   Debug.Log("FULL_CAPITAL_MOBILE_IMPORT_PASS "+m.allLandmarks+" landmarks "+m.totalSceneTriangles+" base triangles, "+near+" optional detail triangles");
   if(!qa){PlayerSettings.companyName="Skyport";PlayerSettings.productName="Skyport Valley";}
   PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
   PlayerSettings.WebGL.memorySize=512;
   PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
   PlayerSettings.colorSpace=ColorSpace.Gamma;
   var root=Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName;
   var tag=qa?Environment.GetEnvironmentVariable("SKYPORT_QA_TAG"):null;
   if(!string.IsNullOrEmpty(tag)&&!System.Text.RegularExpressions.Regex.IsMatch(tag,"^[a-zA-Z0-9_-]{1,48}$"))throw new Exception("Invalid local QA tag");
   var path=Path.Combine(root,qa?"MobilePreviewQA"+(string.IsNullOrEmpty(tag)?"":"-"+tag):"MobileRelease","MioWeb");Directory.CreateDirectory(Path.GetDirectoryName(path));
   var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Valley.unity"},locationPathName=path,target=BuildTarget.WebGL,options=BuildOptions.None,extraScriptingDefines=qa?new[]{"SKYPORT_LOCAL_QA"}:Array.Empty<string>()});
   if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Mobile WebGL build failed: "+result.summary.result);
   Debug.Log("FULL_CAPITAL_WEBGL_BUILD_PASS "+(qa?"QA ":"RELEASE ")+path);
   EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
}