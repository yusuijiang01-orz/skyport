using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Original avenue crystal faces and original merchant emissive glass. Positions
// are exported from whole connected source components and CI-verified, not
// manually guessed light coordinates. Bounded per-pixel fill + one glow batch.
public partial class Pass {
 [Serializable] sealed class LampAnchor {public float x,y,z;public string kind;}
 [Serializable] sealed class LampFile {public int schema,avenueTriangles,merchantTriangles;public string sourceSHA;public LampAnchor[] lamps;}
 LampFile capitalLampFile;
 bool capitalLampAttempted,capitalLampSelected;
 Transform capitalLampParent;
 Renderer capitalLampGlow;
 Material capitalLampGlowMaterial;
 V capitalLampLast;
 readonly Vector4[] capitalLampLights=new Vector4[4],capitalLampColors=new Vector4[4];
 readonly float[] capitalLampDist=new float[4];
 int capitalLampActiveCount;
 void UpdateCapitalLamps(){
  if(!capitalLampAttempted){
   capitalLampAttempted=true;var a=Resources.Load<TextAsset>("GrandCapitalFull/CapitalLamps");
   try{
    if(a!=null){
     var f=JsonUtility.FromJson<LampFile>(a.text);
     if(f!=null&&f.schema==1&&f.lamps!=null&&f.lamps.Length==19&&f.avenueTriangles==704&&f.merchantTriangles==468&&capitalFullManifest!=null&&f.sourceSHA==capitalFullManifest.sourceSHA){
      int avenue=0,merchant=0;
      foreach(var l in f.lamps){
       if(l==null||float.IsNaN(l.x)||float.IsNaN(l.y)||float.IsNaN(l.z)||Abs(l.x)>150||Abs(l.z)>140||l.y<3||l.y>30)throw new InvalidOperationException("lamp anchor envelope");
       if(l.kind=="avenue")avenue++;else if(l.kind=="merchant")merchant++;else throw new InvalidOperationException("lamp kind");
      }
      if(avenue==16&&merchant==3)capitalLampFile=f;
     }
    }
   }catch(Exception e){Debug.LogWarning("CAPITAL_LAMP_FALLBACK "+e.Message);}
   finally{if(a!=null)Resources.UnloadAsset(a);}
   if(capitalLampFile!=null)Debug.Log("CAPITAL_LAMPS_READY 16 exact avenue crystals and 3 original merchant warm lamps");
  }
  if(capitalLampFile==null||capitalRoot==null){ClearCapitalLamps();return;}
  if(capitalLampParent!=capitalRoot){BuildCapitalLampGlow();capitalLampParent=capitalRoot;capitalLampSelected=false;}
  Shader.SetGlobalVector("_CapitalLampOrigin",new Vector4(CapitalOrigin.x,CapitalOrigin.y,CapitalOrigin.z,0));
  float brightness=relief==null?capitalNight:Max(.38f,capitalNight);
  Shader.SetGlobalFloat("_CapitalLampNight",brightness);
  Shader.SetGlobalFloat("_ReliefDistricts",ReliefDistricts);
  if(capitalLampGlow!=null)capitalLampGlow.enabled=brightness>.002f;
  if(brightness<.002f){capitalLampActiveCount=0;capitalLampSelected=false;return;}
  V player=hero.position;
  if(capitalLampSelected&&(player-capitalLampLast).sqrMagnitude<2.25f)return;
  capitalLampLast=player;capitalLampSelected=true;capitalLampActiveCount=0;
  for(int i=0;i<4;i++){capitalLampDist[i]=float.PositiveInfinity;capitalLampLights[i]=Vector4.zero;capitalLampColors[i]=Vector4.zero;}
  foreach(var l in capitalLampFile.lamps){
   if(ReliefZone(l.x,l.z)>ReliefDistricts)continue;
   V w=CapitalOrigin+new V(l.x,l.y,l.z);float d=(w-player).sqrMagnitude;
   if(d>32*32||d>=capitalLampDist[3])continue;
   int i=3;while(i>0&&d<capitalLampDist[i-1]){capitalLampDist[i]=capitalLampDist[i-1];capitalLampLights[i]=capitalLampLights[i-1];capitalLampColors[i]=capitalLampColors[i-1];i--;}
   bool warm=l.kind=="merchant";
   capitalLampDist[i]=d;capitalLampLights[i]=new Vector4(w.x,w.y,w.z,warm?2.2f:2.3f);
   capitalLampColors[i]=warm?new Vector4(1,.73f,.37f,1f/(8.5f*8.5f)):new Vector4(.66f,.85f,1,1f/(10.75f*10.75f));
  }
  for(int i=0;i<4;i++)if(capitalLampLights[i].w>0)capitalLampActiveCount++;
  Shader.SetGlobalVectorArray("_CapitalLampLights",capitalLampLights);Shader.SetGlobalVectorArray("_CapitalLampColors",capitalLampColors);
 }
 void ClearCapitalLamps(){
  Shader.SetGlobalFloat("_CapitalLampNight",0);
  capitalLampActiveCount=0;capitalLampSelected=false;
  if(capitalLampGlow!=null)capitalLampGlow.enabled=false;
 }
 void BuildCapitalLampGlow(){
  var shader=Resources.Load<Shader>("CapitalLampGlow");if(shader==null||!shader.isSupported)return;
  if(capitalLampGlowMaterial==null)capitalLampGlowMaterial=new Material(shader);
  var a=capitalLampFile.lamps;var pos=new V[a.Length*4];var uv=new Vector2[pos.Length];var color=new Color[pos.Length];var indices=new int[a.Length*6];
  for(int i=0;i<a.Length;i++){
   int k=i*4;var v=new V(a[i].x,a[i].y,a[i].z);
   Color c=a[i].kind=="merchant"?new Color(1,.70f,.28f,0):new Color(.57f,.85f,1,1);
   for(int j=0;j<4;j++){pos[k+j]=v;color[k+j]=c;}
   uv[k]=new Vector2(0,0);uv[k+1]=new Vector2(0,1);uv[k+2]=new Vector2(1,1);uv[k+3]=new Vector2(1,0);
   int t=i*6;indices[t]=k;indices[t+1]=k+1;indices[t+2]=k+2;indices[t+3]=k;indices[t+4]=k+2;indices[t+5]=k+3;
  }
  var mesh=new Mesh{name="Original capital lamp halo centers"};mesh.vertices=pos;mesh.uv=uv;mesh.colors=color;mesh.triangles=indices;mesh.RecalculateBounds();
  Bounds bounds=mesh.bounds;bounds.Expand(4);mesh.bounds=bounds;capitalMeshes.Add(mesh);mesh.UploadMeshData(true);
  Transform ob=Form.Node("Actual capital fixture glows",capitalRoot,V.zero);ob.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
  var mr=ob.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=capitalLampGlowMaterial;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;mr.enabled=false;capitalLampGlow=mr;
 }
}
