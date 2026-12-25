using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Original lamp envelopes and original 16 emissive crystal centers are kept.
// Render only: no navigation or collider changes and no new dynamic lights.
public partial class Pass {
 [Serializable] sealed class CapitalLampBodyFile {public int schema,lampCount,removedTriangles;public string sourceSHA;public LampAnchor[] lamps;public TreePartMask[] parts;}
 CapitalLampBodyFile capitalLampBodyInfo;
 Dictionary<string,TreePartMask> capitalLampBodyMasks;
 Transform capitalLampBodyRoot;Material capitalLampBodyMaterial;
 int capitalLampBodyRemoved;
 void LoadCapitalLampBodies(GrandCapitalFullData.Manifest manifest,Transform parent){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/CapitalLampBodyReplacement");if(asset==null)return;
  int firstMesh=capitalMeshes.Count;Transform root=null;
  try{
   var info=JsonUtility.FromJson<CapitalLampBodyFile>(asset.text);
   if(info==null||info.schema!=1||info.sourceSHA!=manifest.sourceSHA||info.lampCount!=16||info.lamps==null||info.lamps.Length!=16||info.parts==null||info.parts.Length!=1||info.removedTriangles!=3008)throw new InvalidOperationException("lamp body source metadata");
   var masks=new Dictionary<string,TreePartMask>();int total=0;
   foreach(var m in info.parts){
    var part=Array.Find(manifest.parts,p=>p.file==m.baseFile);
    if(part==null||part.group!="terrain and civic art"||part.sha256!=m.baseSHA||part.triangles!=m.originalTriangles||m.removed==null||m.removed.Length>=part.triangles)throw new InvalidOperationException("lamp body source mismatch");
    HashSet<int> old=new HashSet<int>();
    if(capitalTreeMasks!=null&&capitalTreeMasks.TryGetValue(m.baseFile,out var tm))old.UnionWith(tm.removed);
    if(capitalGardenMasks!=null&&capitalGardenMasks.TryGetValue(m.baseFile,out var gm))old.UnionWith(gm.removed);
    int last=-1;foreach(int f in m.removed){if(f<=last||f>=part.triangles||old.Contains(f))throw new InvalidOperationException("lamp source mask");last=f;}
    total+=m.removed.Length;masks.Add(m.baseFile,m);
   }
   if(total!=3008)throw new InvalidOperationException("lamp body face count");
   var used=new HashSet<Vector2>();root=Node("Carved royal crystal lanterns - exact avenue anchors",parent,V.zero);
   var form=new Form();
   foreach(var l in info.lamps){
    if(l==null||l.kind!="avenue"||float.IsNaN(l.x)||float.IsNaN(l.z)||Abs(Abs(l.x)-9.6f)>.0002f||!(l.y==4.06f||l.y==12.06f||l.y==26.06f)||Abs(l.z)>140||!used.Add(new Vector2(l.x,l.z)))throw new InvalidOperationException("lamp body anchor envelope");
    DrawCarvedLamp(form,new V(l.x,l.y-4.06f,l.z));
   }
   // 16 fixtures in one native mesh, no extra light or material pass.
   capitalLampBodyMaterial=new Material(capitalMaterial);capitalLampBodyMaterial.SetFloat("_CarvedLamp",1);
   var node=form.Finish("Native carved stone and gilt lantern bodies",root,capitalLampBodyMaterial);var mesh=node.GetComponent<MeshFilter>().sharedMesh;
   var rr=node.GetComponent<MeshRenderer>();rr.receiveShadows=true;rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
   capitalMeshes.Add(mesh);mesh.UploadMeshData(true);
   capitalLampBodyInfo=info;capitalLampBodyMasks=masks;capitalLampBodyRoot=root;capitalLampBodyRemoved=0;
   Debug.Log("CAPITAL_CARVED_LAMPS_READY "+info.lampCount+" exact original centers, "+(form.indices.Count/3)+" triangles, one mesh");
  }catch(Exception ex){
   if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
   for(int i=capitalMeshes.Count-1;i>=firstMesh;i--){Destroy(capitalMeshes[i]);capitalMeshes.RemoveAt(i);}
   ReleaseCapitalLampBodies();Debug.LogWarning("CAPITAL_CARVED_LAMPS_FALLBACK "+ex.Message);
  }finally{Resources.UnloadAsset(asset);}
 }
 void FinishCapitalLampBodies(){if(capitalLampBodyInfo!=null){if(capitalLampBodyRemoved!=3008)throw new InvalidOperationException("lamp exact total");Debug.Log("CAPITAL_CARVED_LAMPS_MASK_PASS "+capitalLampBodyRemoved);}}
 void ReleaseCapitalLampBodies(){if(capitalLampBodyMaterial!=null)Destroy(capitalLampBodyMaterial);capitalLampBodyMaterial=null;capitalLampBodyInfo=null;capitalLampBodyMasks=null;capitalLampBodyRoot=null;capitalLampBodyRemoved=0;}
 // Profile in source metre envelope. Radius .56 m and height 4.72 m
 // exactly match the old footprint; relief is carved out of the profile.
 static void LampProfile(Form m,V p,Color c,int sides,params Vector2[] profile) {
  int begin=m.pts.Count;
  for(int k=0;k<profile.Length;k++){
   var t=profile[k];
   for(int j=0;j<sides;j++){float a=2*PI*j/sides; m.Add(p+new V(Cos(a)*t.y,t.x,Sin(a)*t.y),c);}
   if(k==0)continue;
   for(int j=0;j<sides;j++){int a=begin+(k-1)*sides+j,b=begin+(k-1)*sides+(j+1)%sides;m.Join(a,a+sides,b+sides,b);}
  }
  for(int j=1;j<sides-1;j++){m.Tri(begin,begin+j+1,begin+j);int a=begin+(profile.Length-1)*sides;m.Tri(a,a+j,a+j+1);}
 }
 static Vector2 LP(float y,float r)=>new Vector2(y,r);
 static void DrawCarvedLamp(Form m,V p){
  Color ivory=Hex(0xdad3c0),pale=Hex(0xf0ede2),joint=Hex(0x78786f),navy=Hex(0x25435c),bronze=Hex(0x987243),gold=Hex(0xc4a15b),edge=Hex(0xe5c889);
  LampProfile(m,p,joint,12,LP(0,.55f),LP(.065f,.55f),LP(.085f,.52f));
  LampProfile(m,p,ivory,12,LP(.076f,.515f),LP(.15f,.515f),LP(.19f,.465f),LP(.23f,.465f),LP(.27f,.395f));
  LampProfile(m,p,pale,12,LP(.265f,.39f),LP(.36f,.39f),LP(.40f,.33f),LP(.51f,.29f),LP(.55f,.29f));
  LampProfile(m,p,bronze,16,LP(.55f,.292f),LP(.585f,.292f),LP(.60f,.276f));
  // Slender fluted limestone pedestal; six recesses in the ring silhouette.
  int n=24;int start=m.pts.Count;
  foreach(float y in new[]{.60f,.68f,1.05f,1.9f,2.85f,3.26f,3.35f}){
   float t=(y-.60f)/2.75f;float r=Lerp(.24f,.16f,t);
   for(int i=0;i<n;i++){float a=2*PI*i/n,flute=.84f+.16f*Cos(a*6);m.Add(p+new V(Cos(a)*r*flute,y,Sin(a)*r*flute),Color.Lerp(ivory,pale,(flute-.84f)/.16f));}
   int k=m.pts.Count-n;if(k==start)continue;
   for(int i=0;i<n;i++){int a=k-n+i,b=k-n+(i+1)%n;m.Join(a,a+n,b+n,b);}
  }
  // Layered brass capital and dark enamel collar under the glass.
  LampProfile(m,p,ivory,16,LP(3.30f,.16f),LP(3.36f,.19f),LP(3.44f,.22f),LP(3.49f,.26f),LP(3.54f,.26f));
  LampProfile(m,p,gold,16,LP(3.54f,.265f),LP(3.59f,.285f),LP(3.63f,.285f));
  LampProfile(m,p,navy,12,LP(3.63f,.285f),LP(3.68f,.33f),LP(3.73f,.33f));
  // Retain the exact source crystal color for existing emissive night shader.
  LampProfile(m,p,Hex(0x4eb9dc),8,LP(3.73f,.27f),LP(3.83f,.302f),LP(4.18f,.302f),LP(4.36f,.245f),LP(4.39f,.12f));
  // Eight gilt frame ribs frame the faceted crystal without obscuring it.
  for(int i=0;i<8;i++){
   float a=i*PI/4;V d=new V(Cos(a),0,Sin(a));
   V lo=p+d*.31f+V.up*3.73f,mid=p+d*.335f+V.up*4.02f,hi=p+d*.265f+V.up*4.39f;
   m.PropPipe(lo,mid,.024f,.022f,bronze,6,false);m.PropPipe(mid,hi,.022f,.019f,gold,6,false);
   // Small decorative bent bracket under the lantern rim.
   V stem=p+d*.19f+V.up*3.43f,tip=p+d*.317f+V.up*3.65f;
   m.PropPipe(stem,tip,.022f,.026f,bronze,6,false);
  }
  LampProfile(m,p,gold,16,LP(4.38f,.30f),LP(4.415f,.32f),LP(4.45f,.32f));
  LampProfile(m,p,navy,16,LP(4.445f,.325f),LP(4.49f,.29f),LP(4.56f,.235f),LP(4.60f,.14f),LP(4.64f,.075f));
  LampProfile(m,p,edge,12,LP(4.45f,.34f),LP(4.475f,.34f),LP(4.485f,.315f));
  LampProfile(m,p,gold,10,LP(4.62f,.09f),LP(4.65f,.065f),LP(4.70f,.045f),LP(4.72f,.012f));
 }
}
