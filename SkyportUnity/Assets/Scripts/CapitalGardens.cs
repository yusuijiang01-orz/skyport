using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Replace only the 520 source-authored gemstone-like border blooms. Leaves,
// stalks and petals are real geometry in the existing non-walkable planter
// volume; no route, terrain, collision, economy or saved-state mutation.
public partial class Pass {
 [Serializable] sealed class GardenFlower {public float x,y,z,radius;public int color;}
 [Serializable] sealed class CapitalGardenFile {public int schema,flowerCount,removedTriangles;public string sourceSHA;public GardenFlower[] flowers;public TreePartMask[] parts;}
 CapitalGardenFile capitalGardenInfo;
 Dictionary<string,TreePartMask> capitalGardenMasks;
 Transform capitalGardenRoot;
 int capitalGardenRemoved;
 void LoadCapitalGardens(GrandCapitalFullData.Manifest manifest,Transform parent){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/CapitalGardenReplacement");if(asset==null)return;
  int firstMesh=capitalMeshes.Count;Transform root=null;
  try {
   var info=JsonUtility.FromJson<CapitalGardenFile>(asset.text);
   if(info==null||info.schema!=1||info.sourceSHA!=manifest.sourceSHA||info.flowerCount!=520||info.flowers==null||info.flowers.Length!=520||info.parts==null||info.parts.Length!=5||info.removedTriangles!=21320)throw new InvalidOperationException("garden replacement metadata");
   var masks=new Dictionary<string,TreePartMask>();int count=0;
   foreach(var m in info.parts){
    var part=Array.Find(manifest.parts,p=>p.file==m.baseFile);
    if(part==null||part.group!="terrain and civic art"||part.sha256!=m.baseSHA||part.triangles!=m.originalTriangles||m.removed==null||m.removed.Length>=part.triangles)throw new InvalidOperationException("garden source mismatch");
    HashSet<int> old=null;if(capitalTreeMasks!=null&&capitalTreeMasks.TryGetValue(m.baseFile,out var tm))old=new HashSet<int>(tm.removed);
    int last=-1;foreach(int f in m.removed){if(f<=last||f>=part.triangles||(old!=null&&old.Contains(f)))throw new InvalidOperationException("garden source mask overlap");last=f;}
    count+=m.removed.Length;masks.Add(m.baseFile,m);
   }
   if(count!=info.removedTriangles)throw new InvalidOperationException("garden face count");
   var chunks=new Dictionary<Vector2Int,List<GardenFlower>>();
   foreach(var f in info.flowers){
    if(float.IsNaN(f.x)||float.IsNaN(f.y)||float.IsNaN(f.z)||Abs(f.x)>150||Abs(f.z)>139||f.y<0||f.y>25||(f.radius!=.25f&&f.radius!=.39f)||f.color<0||f.color>3)throw new InvalidOperationException("garden plant anchor");
    var key=new Vector2Int(FloorToInt(f.x/24),FloorToInt(f.z/24));
    if(!chunks.TryGetValue(key,out var list))chunks.Add(key,list=new List<GardenFlower>());list.Add(f);
   }
   root=Node("Living flower borders - exact source anchors",parent,V.zero);
   int nearTriangles=0,farTriangles=0;
   foreach(var kv in chunks){
    var chunk=Node("Garden bed LOD "+kv.Key,root,new V(kv.Key.x*24+12,0,kv.Key.y*24+12));
    var near=new Form();var far=new Form();
    foreach(var f in kv.Value){
     V p=new V(f.x,f.y+.01f,f.z)-chunk.localPosition;
     DrawBorderPlant(near,p,f,false);DrawBorderPlant(far,p,f,true);
    }
    nearTriangles+=near.indices.Count/3;farTriangles+=far.indices.Count/3;
    var a=FinishGardenMesh(near,chunk,"Modeled foliage and flowers",true);var b=FinishGardenMesh(far,chunk,"Distant bloom silhouettes",false);
    var lod=chunk.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.15f,new Renderer[]{a}),new LOD(.012f,new Renderer[]{b})});lod.RecalculateBounds();
   }
   capitalGardenInfo=info;capitalGardenMasks=masks;capitalGardenRoot=root;capitalGardenRemoved=0;
   Debug.Log("CAPITAL_LIVING_BORDERS_READY "+info.flowerCount+" source plants, "+chunks.Count+" LOD chunks, near "+nearTriangles+" far "+farTriangles+" triangles, no collision");
  }catch(Exception ex){
   if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
   for(int i=capitalMeshes.Count-1;i>=firstMesh;i--){Destroy(capitalMeshes[i]);capitalMeshes.RemoveAt(i);}
   ReleaseCapitalGardens();Debug.LogWarning("CAPITAL_LIVING_BORDERS_FALLBACK "+ex.Message);
  }finally{Resources.UnloadAsset(asset);}
 }
 Renderer FinishGardenMesh(Form form,Transform parent,string title,bool near){
  var t=form.Finish(title,parent,capitalMaterial);
  var renderer=t.GetComponent<MeshRenderer>();
  renderer.receiveShadows=near;renderer.shadowCastingMode=near?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
  var mesh=t.GetComponent<MeshFilter>().sharedMesh;capitalMeshes.Add(mesh);mesh.UploadMeshData(true);return renderer;
 }
 void FinishCapitalGardens(){if(capitalGardenInfo!=null){
  if(capitalGardenRemoved!=capitalGardenInfo.removedTriangles)throw new InvalidOperationException("garden exact total");
  Debug.Log("CAPITAL_LIVING_BORDERS_MASK_PASS "+capitalGardenRemoved+" source border triangles");
 }}
 void ReleaseCapitalGardens(){capitalGardenInfo=null;capitalGardenMasks=null;capitalGardenRoot=null;capitalGardenRemoved=0;}
 static readonly Color[] BorderBloomColors={Hex(0xd56755),Hex(0xf1c75a),Hex(0xb18ac8),Hex(0xf1ddaf)};
 static void DrawBorderPlant(Form mesh,V p,GardenFlower f,bool far){
  var rng=new System.Random(unchecked(RoundToInt(f.x*1000)*92821+RoundToInt(f.z*1000)*68917));
  float F(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
  Color foliage=Color.Lerp(Hex(0x375d31),Hex(0x76984b),F(.15f,.85f));
  Color petal=BorderBloomColors[f.color];float r=f.radius*1.65f; // Within the original 0.55m / 0.81m planter border clearance.
  int leaves=far?5:12;
  for(int k=0;k<leaves;k++){
   float a=k*2.399963f+F(-.3f,.3f);V d=new V(Sin(a),0,Cos(a)),side=new V(d.z,0,-d.x);
   V start=p+d*r*.09f+V.up*.016f,mid=p+d*r*F(.45f,.58f)+V.up*r*F(.26f,.60f),tip=p+d*r*F(.83f,.96f)+V.up*r*F(.23f,.72f);
   V width=side*r*F(.12f,.19f),ridge=mid+V.up*r*.09f;
   int q=mesh.Add(start,foliage*.86f);mesh.Add(mid-width,foliage);mesh.Add(ridge,foliage*1.09f);mesh.Add(mid+width,foliage*.91f);mesh.Add(tip,foliage*1.08f);
   mesh.Tri(q,q+1,q+2);mesh.Tri(q,q+2,q+3);mesh.Tri(q+1,q+4,q+2);mesh.Tri(q+2,q+4,q+3);
  }
  int stems=far?3:6;
  for(int k=0;k<stems;k++){
   float a=k*2.399963f+F(-.34f,.34f);V d=new V(Cos(a),0,Sin(a));
   V start=p+d*r*F(.07f,.22f),head=p+d*r*F(.18f,.65f)+V.up*r*F(.72f,1.22f);
   mesh.PropPipe(start,head,r*.022f,r*.013f,foliage,4,false);
   float rr=r*F(.25f,.36f);
   V normal=(V.up+d*.43f).normalized,u=V.Cross(normal,V.forward).normalized,v=V.Cross(normal,u);
   Color high=Color.Lerp(petal,Hex(0xfff3d1),F(.02f,.20f));
   int petals=far?4:5;
   for(int j=0;j<petals;j++){
    float b=(j/(float)petals)*2*PI+a;V axis=u*Cos(b)+v*Sin(b),lateral=-u*Sin(b)+v*Cos(b);
    V center=head+axis*rr*.25f,tip=head+axis*rr+normal*rr*.15f,edge=axis*rr*.57f;
    if(far)mesh.Quad(center,head+edge-lateral*rr*.30f,tip,head+edge+lateral*rr*.30f,high);
    else {
     // Rounded petal tip and a shallow cupped central ridge give each
     // blossom a real, readable silhouette instead of flat diamond cards.
     int pet=mesh.Add(head+axis*rr*.54f+normal*rr*.035f,high*1.10f);
     mesh.Add(center,petal*.89f);
     mesh.Add(head+axis*rr*.49f-lateral*rr*.29f,high);
     mesh.Add(head+axis*rr*.82f-lateral*rr*.25f+normal*rr*.07f,high);
     mesh.Add(tip,high*1.06f);
     mesh.Add(head+axis*rr*.82f+lateral*rr*.25f+normal*rr*.07f,high);
     mesh.Add(head+axis*rr*.49f+lateral*rr*.29f,high);
     for(int t=0;t<6;t++)mesh.Tri(pet,pet+1+t,pet+1+(t+1)%6);
    }
   }
   // A small pollen disk, not a floating faceted stone.
   mesh.Quad(head-u*rr*.22f-v*rr*.22f+normal*rr*.08f,head-u*rr*.22f+v*rr*.22f+normal*rr*.08f,head+u*rr*.22f+v*rr*.22f+normal*rr*.08f,head+u*rr*.22f-v*rr*.22f+normal*rr*.08f,Hex(0xe6b352));
  }
 }
}
