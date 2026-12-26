using UnityEditor;
using UnityEngine;

// Embedded clips have already been retargeted to each exact FBX skeleton.
// Keep Generic rather than retarget a second time or enable root motion.
public sealed class CapitalNpcImport : AssetPostprocessor {
 bool IsNpc=>assetPath.StartsWith("Assets/Resources/CapitalNPCs/",System.StringComparison.Ordinal)&&assetPath.EndsWith(".fbx",System.StringComparison.OrdinalIgnoreCase);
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
