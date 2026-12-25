using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Exact native authored stems, not invented tree positions. Keeps all original
// planter, shrub, terrain and collision geometry; only original tree faces
// receive the detail replacement. The existing texture is the harbor's actual
// foliage canopy, not polygon spheres.
public partial class Pass {
 [Serializable] sealed class TreeAnchor {public float x,y,z,height;public string kind;}
 [Serializable] sealed class TreePartMask {public string baseFile,baseSHA;public int originalTriangles;public int[] removed;}
 [Serializable] sealed class CapitalTreeFile {public int schema,treeCount,removedTriangles;public string sourceSHA;public TreeAnchor[] trees;public TreePartMask[] parts;}
 CapitalTreeFile capitalTreeInfo;
 Dictionary<string,TreePartMask> capitalTreeMasks;
 Transform capitalTreeRoot;
 Material capitalTreeLeaves;
 int capitalTreeChunkCount,capitalTreeRemoved;
 void LoadCapitalTrees(GrandCapitalFullData.Manifest manifest,Transform parent){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/CapitalTreeReplacement");
  if(asset==null)return;
  int firstMesh=capitalMeshes.Count;Transform root=null;
  try{
   var info=JsonUtility.FromJson<CapitalTreeFile>(asset.text);
   var shader=Resources.Load<Shader>("CapitalLeaves");var canopy=Resources.Load<Texture2D>("Canopy");
   if(info==null||info.schema!=1||info.sourceSHA!=manifest.sourceSHA||info.treeCount!=143||info.trees==null||info.trees.Length!=info.treeCount||info.parts==null||info.parts.Length!=23||info.removedTriangles!=118748||shader==null||!shader.isSupported||canopy==null)throw new InvalidOperationException("tree replacement metadata");
   var masks=new Dictionary<string,TreePartMask>();int faces=0;
   foreach(var m in info.parts){
    var part=Array.Find(manifest.parts,p=>p.file==m.baseFile);
    if(part==null||part.group!="terrain and civic art"||part.sha256!=m.baseSHA||part.triangles!=m.originalTriangles||m.removed==null||m.removed.Length>=part.triangles)throw new InvalidOperationException("tree source mismatch");
    int last=-1;foreach(int f in m.removed){if(f<=last||f>=part.triangles)throw new InvalidOperationException("tree index mask");last=f;}
    masks.Add(m.baseFile,m);faces+=m.removed.Length;
   }
   if(faces!=info.removedTriangles)throw new InvalidOperationException("tree source count");
   var chunks=new Dictionary<Vector2Int,List<TreeAnchor>>();
   foreach(var t in info.trees){
    if(float.IsNaN(t.x)||float.IsNaN(t.y)||float.IsNaN(t.z)||float.IsNaN(t.height)||Abs(t.x)>150||Abs(t.z)>139||t.y< -5||t.y>30||t.height<2.5f||t.height>10.2f||(t.kind!="court"&&t.kind!="ledge"))throw new InvalidOperationException("tree anchor bounds");
    var key=new Vector2Int(FloorToInt(t.x/32),FloorToInt(t.z/32));if(!chunks.TryGetValue(key,out var list))chunks[key]=list=new List<TreeAnchor>();list.Add(t);
   }
   root=Node("Detailed capital deciduous trees - actual source anchors",parent,V.zero);
   capitalTreeLeaves=new Material(shader);capitalTreeLeaves.mainTexture=canopy;
   foreach(var kv in chunks){
    var chunk=Node("Foliage LOD "+kv.Key,root,new V(kv.Key.x*32+16,0,kv.Key.y*32+16));
    var nearBark=new Form();var nearLeaves=new Form();var farBark=new Form();var farLeaves=new Form();
    foreach(var t in kv.Value){
     V p=new V(t.x,t.y,t.z)-chunk.localPosition;
     DrawCapitalTree(nearBark,nearLeaves,p,t.height,t.x,t.z,t.kind=="court"?.22f:.36f,false);
     DrawCapitalTree(farBark,farLeaves,p,t.height,t.x,t.z,t.kind=="court"?.22f:.36f,true);
    }
    var near=MakeTreePair(chunk,nearBark,nearLeaves,"Detailed",true);
    var far=MakeTreePair(chunk,farBark,farLeaves,"Distance",false);
    var lod=chunk.gameObject.AddComponent<LODGroup>();
    lod.SetLODs(new LOD[]{new LOD(.19f,near),new LOD(.014f,far)});lod.fadeMode=LODFadeMode.None;lod.RecalculateBounds();
   }
   capitalTreeInfo=info;capitalTreeMasks=masks;capitalTreeRoot=root;capitalTreeChunkCount=chunks.Count;capitalTreeRemoved=0;
   Debug.Log("CAPITAL_TREE_REPLACEMENT_READY "+info.treeCount+" exact trunks, "+chunks.Count+" LOD batches, "+info.removedTriangles+" original tree triangles only");
  }catch(Exception ex){
   if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
   for(int i=capitalMeshes.Count-1;i>=firstMesh;i--){Destroy(capitalMeshes[i]);capitalMeshes.RemoveAt(i);}
   ReleaseCapitalTrees();
   Debug.LogWarning("CAPITAL_TREE_REPLACEMENT_FALLBACK "+ex.Message);
  }finally{Resources.UnloadAsset(asset);}
 }
 GrandCapitalData.Part FilterCapitalTrees(GrandCapitalFullData.MeshPart q,GrandCapitalData.Part part){
  TreePartMask tm=null,gm=null,lm=null;
  if(capitalTreeMasks!=null)capitalTreeMasks.TryGetValue(q.file,out tm);
  if(capitalGardenMasks!=null)capitalGardenMasks.TryGetValue(q.file,out gm);
  if(capitalLampBodyMasks!=null)capitalLampBodyMasks.TryGetValue(q.file,out lm);
  if(tm==null&&gm==null&&lm==null)return part;
  int original=part.Indices.Length/3;
  if((tm!=null&&original!=tm.originalTriangles)||(gm!=null&&original!=gm.originalTriangles)||(lm!=null&&original!=lm.originalTriangles))throw new InvalidOperationException("landscape source index contract");
  int[] trees=tm!=null?tm.removed:Array.Empty<int>(),flowers=gm!=null?gm.removed:Array.Empty<int>(),lamps=lm!=null?lm.removed:Array.Empty<int>();
  int[] filtered=new int[part.Indices.Length-(trees.Length+flowers.Length+lamps.Length)*3];int k=0,r=0,g=0,l=0;
  for(int f=0;f<original;f++){
   if(r<trees.Length&&trees[r]==f){r++;continue;}
   if(g<flowers.Length&&flowers[g]==f){g++;continue;}
   if(l<lamps.Length&&lamps[l]==f){l++;continue;}
   int at=f*3;filtered[k++]=part.Indices[at];filtered[k++]=part.Indices[at+1];filtered[k++]=part.Indices[at+2];
  }
  if(k!=filtered.Length||r!=trees.Length||g!=flowers.Length||l!=lamps.Length)throw new InvalidOperationException("landscape exact filter");
  // A compact, exact remap removes the no-longer-referenced old tree verts.
  var remap=new int[part.Count];Array.Fill(remap,-1);int used=0;
  foreach(int v in filtered)if(remap[v]<0)remap[v]=used++;
  var pos=new float[used*3];var norm=new float[used*3];var colors=new byte[used*4];
  for(int i=0;i<remap.Length;i++)if(remap[i]>=0){int n=remap[i];Array.Copy(part.Positions,i*3,pos,n*3,3);Array.Copy(part.Normals,i*3,norm,n*3,3);Array.Copy(part.Colors,i*4,colors,n*4,4);}
  for(int i=0;i<filtered.Length;i++)filtered[i]=remap[filtered[i]];
  part.Positions=pos;part.Normals=norm;part.Colors=colors;part.Indices=filtered;capitalTreeRemoved+=r;capitalGardenRemoved+=g;capitalLampBodyRemoved+=l;return part;
 }
 void FinishCapitalTrees(){if(capitalTreeInfo!=null){if(capitalTreeRemoved!=capitalTreeInfo.removedTriangles)throw new InvalidOperationException("tree exact total");Debug.Log("CAPITAL_TREE_MASK_PASS "+capitalTreeRemoved+" original tree triangles replaced");}}
 void ReleaseCapitalTrees(){
  capitalTreeInfo=null;capitalTreeMasks=null;capitalTreeRoot=null;capitalTreeChunkCount=capitalTreeRemoved=0;
  if(capitalTreeLeaves!=null)Destroy(capitalTreeLeaves);capitalTreeLeaves=null;
 }
 Renderer[] MakeTreePair(Transform chunk,Form bark,Form leaves,string label,bool near){
  var a=bark.Finish(label+" bark",chunk,capitalMaterial);
  var b=leaves.Finish(label+" canopy",chunk,capitalTreeLeaves);
  var rs=new Renderer[]{a.GetComponent<MeshRenderer>(),b.GetComponent<MeshRenderer>()};
  foreach(var x in rs){x.shadowCastingMode=near?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;x.receiveShadows=near;var mesh=x.GetComponent<MeshFilter>().sharedMesh;capitalMeshes.Add(mesh);mesh.UploadMeshData(true);}
  return rs;
 }
 static void DrawCapitalTree(Form bark,Form leaves,V p,float h,float x,float z,float trunkRadius,bool far){
  var rand=new System.Random(unchecked(RoundToInt(x*100)*92821+RoundToInt(z*100)*68917));
  float F(float a,float b)=>Lerp(a,b,(float)rand.NextDouble());
  Color wood=Color.Lerp(Hex(0x68412d),Hex(0x866953),F(.05f,.45f));
  Color tint=Color.Lerp(Hex(0x66b6a3),Hex(0xc1e396),F(0,1));
  V bend=p+new V(F(-.09f,.09f)*h,h*.48f,F(-.065f,.065f)*h),top=p+new V(F(-.10f,.10f)*h,h*.86f,F(-.09f,.09f)*h);
  bark.PropPipe(p,bend,Min(h*.045f,trunkRadius),Min(h*.028f,trunkRadius*.65f),wood,far?5:8);
  bark.PropPipe(bend,top,Min(h*.028f,trunkRadius*.65f),h*.010f,wood,far?5:7,false);
  int branches=far?4:8;
  for(int i=0;i<branches;i++){
   float a=i*2.399963f+F(-.27f,.27f);V d=new V(Sin(a),0,Cos(a));
   V origin=V.Lerp(bend,top,F(.02f,.55f)),tip=p+(d*F(.16f,.27f)+V.up*F(.59f,.85f))*h;
   V mid=V.Lerp(origin,tip,.52f)+V.up*h*.055f;
   bark.PropPipe(origin,mid,h*.021f,h*.012f,wood,far?4:6,false);
   bark.PropPipe(mid,tip,h*.012f,h*.0045f,wood,far?3:5,false);
   AddCapitalCrown(leaves,tip,h*F(.18f,.32f),tint*F(.82f,1.12f),far?2:3,a);
   if(!far){
    V twig=tip+d*h*.075f+V.up*h*.075f;
    bark.PropPipe(mid,twig,h*.008f,h*.0028f,wood,4,false);
    AddCapitalCrown(leaves,twig,h*F(.13f,.21f),tint*F(.87f,1.18f),2,a+.65f);
   }
  }
  AddCapitalCrown(leaves,top,h*(far?.32f:.36f),tint*1.10f,far?2:4,F(0,PI));
 }
 static void AddCapitalCrown(Form leaves,V p,float r,Color c,int planes,float angle){
  for(int i=0;i<planes;i++){
   float a=angle+i*PI/planes;V side=new V(Cos(a),0,Sin(a))*r,up=V.up*r*.69f;
   leaves.Quad(p-side-up,p-side+up,p+side+up,p+side-up,c);
  }
 }
}
