using System;
using System.IO;
using UnityEngine;

// Full authored city for the explicitly isolated desktop preview. The original
// six-landmark mobile/runtime bundle stays available and is not overwritten.
public static class GrandCapitalFullData {
 [Serializable] public sealed class MeshPart {
  public string file,role,group,sha256;
  public int vertices,triangles,rawBytes,packedBytes;
 }
 [Serializable] public sealed class NearGroup { public int index; public string name; public MeshPart[] parts; }
 [Serializable] public sealed class Manifest {
  public int schema,triangles,meshParts,openCells,allLandmarks;
  public string sourceSHA,gridSHA;
  public bool actualAuthorScene,desktopFullQuality,mobileCandidate,mobileUsesBaseline;
  public int legacyFarTriangles,totalSceneTriangles; public NearGroup[] nearGroups;
  public MeshPart[] parts;
 }
 public static Manifest LoadManifest() {
  var manifest=Resources.Load<TextAsset>("GrandCapitalFull/Manifest");
  if(manifest==null)return null;
  var m=JsonUtility.FromJson<Manifest>(manifest.text);
  if(m==null||m.schema!=1||!m.actualAuthorScene||(!m.desktopFullQuality&&!m.mobileCandidate)||m.allLandmarks!=8||m.parts==null||m.parts.Length!=m.meshParts||m.meshParts<1||m.meshParts>500||m.triangles<1000000||m.triangles>5000000||m.sourceSHA==null||m.sourceSHA.Length!=64)throw new InvalidDataException("full capital manifest");
  int total=0;
  for(int i=0;i<m.parts.Length;i++){
   var q=m.parts[i];
   if(q==null||q.file!="Part_"+i.ToString("D4")||q.vertices<3||q.vertices>=65535||q.triangles<1||q.triangles>48000||q.rawBytes!=12+28*q.vertices+12*q.triangles||q.packedBytes<1||q.packedBytes>q.rawBytes||q.sha256==null||q.sha256.Length!=64||q.role!="solid"&&q.role!="magic"&&q.role!="water"&&q.role!="backdrop")throw new InvalidDataException("full capital mesh manifest "+i);
   total+=q.triangles;
  }
  if(total!=m.triangles)throw new InvalidDataException("full capital triangle sum");
  if(m.mobileCandidate){
   if(!m.mobileUsesBaseline||m.nearGroups==null||m.nearGroups.Length!=3||m.legacyFarTriangles<=0||m.totalSceneTriangles!=m.triangles+m.legacyFarTriangles)throw new InvalidDataException("mobile capital manifest");
   for(int g=0;g<m.nearGroups.Length;g++){
    var n=m.nearGroups[g];if(n.index!=6+g||n.parts==null||n.parts.Length<1||n.parts.Length>40)throw new InvalidDataException("mobile detail group");
    for(int j=0;j<n.parts.Length;j++){
     var q=n.parts[j];
     if(q.file!="Near_"+n.index+"_"+j.ToString("D4")||q.vertices<3||q.vertices>=65535||q.triangles<1||q.triangles>48000||q.rawBytes!=12+28*q.vertices+12*q.triangles||q.packedBytes<1||q.packedBytes>q.rawBytes||q.sha256==null||q.sha256.Length!=64||q.role!="solid")throw new InvalidDataException("mobile detail part");
    }
   }
  }
  return m;
 }
 public static GrandCapitalGrid LoadGrid(Manifest m) {
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/ArtGrid");
  if(asset==null)throw new InvalidDataException("full capital nav resource");
  var g=GrandCapitalGrid.Parse(asset.bytes);
  if(g.OpenCount!=m.openCells)throw new InvalidDataException("full capital navigation manifest");
  return g;
 }
 public static GrandCapitalData.Part LoadPart(MeshPart meta){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/"+meta.file);
  if(asset==null)throw new InvalidDataException("full capital mesh missing: "+meta.file);
  // Resource content locally verified by SHA256 before import; header and
  // dimensions checked again here. Do not retain TextAsset after mesh upload.
  byte[] data=asset.bytes;
  if(data.Length!=meta.packedBytes)throw new InvalidDataException("full city packed length");
  var part=GrandCapitalData.ParseFullPart(data,meta.vertices,meta.triangles,meta.rawBytes);
  Resources.UnloadAsset(asset);
  return part;
 }
}
