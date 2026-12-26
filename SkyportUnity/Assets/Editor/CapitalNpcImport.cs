using UnityEditor;
using UnityEngine;

// Embedded clips have already been retargeted to each exact FBX skeleton.
// Keep Generic rather than retarget a second time or enable root motion.
public sealed class CapitalNpcImport : AssetPostprocessor {
 bool IsNpc=>assetPath.StartsWith("Assets/Resources/CapitalNPCs/",System.StringComparison.Ordinal)&&assetPath.EndsWith(".fbx",System.StringComparison.OrdinalIgnoreCase);
 void OnPreprocessTexture(){
  if(!assetPath.StartsWith("Assets/Resources/CapitalNPCs/Appearance/",System.StringComparison.Ordinal)||!assetPath.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase))return;
  var t=(TextureImporter)assetImporter;
  t.textureType=TextureImporterType.Default;t.textureShape=TextureImporterShape.Texture2D;
  // RGB normal channels are sampled explicitly, so they must remain linear.
  t.sRGBTexture=!System.IO.Path.GetFileName(assetPath).StartsWith("N_",System.StringComparison.Ordinal);
  t.maxTextureSize=512;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.wrapMode=TextureWrapMode.Clamp;
  t.textureCompression=TextureImporterCompression.CompressedHQ;
 }
 void OnPreprocessModel(){
  if(!IsNpc)return;
  var m=(ModelImporter)assetImporter;
  m.animationType=ModelImporterAnimationType.Generic;
  m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
  m.importAnimation=true;m.importCameras=false;m.importLights=false;m.isReadable=false;
  m.optimizeGameObjects=false;
  m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
  m.materialLocation=ModelImporterMaterialLocation.InPrefab;
 }
 void OnPreprocessAnimation(){
  if(!IsNpc)return;
  var m=(ModelImporter)assetImporter;
  var clips=m.defaultClipAnimations;
  if(clips==null||clips.Length==0)return;
  foreach(var c in clips){
   if(c.name.EndsWith("Idle",System.StringComparison.OrdinalIgnoreCase)||
      c.name.EndsWith("Walk",System.StringComparison.OrdinalIgnoreCase)||
      c.name.EndsWith("Talk",System.StringComparison.OrdinalIgnoreCase)){
    c.loopTime=true;c.loopPose=true;
   }
  }
  m.clipAnimations=clips;
 }
}
