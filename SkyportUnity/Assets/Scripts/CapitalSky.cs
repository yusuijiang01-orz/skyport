using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// An environment in world space, rather than the original photograph attached
// to the camera. The capital lighting follows the existing simulation clock.
// The current combined Cycles atlas is modulated in shader, not re-baked each frame.
public partial class Pass {
 Renderer legacyCloudline;
 Material capitalSkyMaterial,capitalMountainMaterial;
 Transform capitalAlpineRoot;
 bool capitalSkyActive,capitalSkyAttempted;
 Material capitalPreviousSkybox;
 CameraClearFlags capitalPreviousClear;
 V capitalSunDir,capitalMoonDir;
 float capitalNight,capitalTwilight;
 // The outdoor sky is shared throughout the world. The capital flag remains
 // specific to the capital for lamp/landmark logic and its existing callers.
 Transform harborAlpineRoot;
 Material harborMountainMaterial;
 bool harborSkyActive;
 bool WorldSkyActive=>capitalSkyActive||harborSkyActive;
 void SetCapitalSky(bool active){
  bool outdoor=!InQuarry&&!mineBackdropActive;
  if(vistaRoot!=null)vistaRoot.gameObject.SetActive(outdoor);
  if(!capitalSkyAttempted){capitalSkyAttempted=true;var sh=Resources.Load<Shader>("CapitalSky");if(sh!=null&&sh.isSupported)capitalSkyMaterial=new Material(sh);if(capitalSkyMaterial){var moonMap=Resources.Load<Texture2D>("Celestial/lunar-albedo");if(moonMap)capitalSkyMaterial.SetTexture("_LunarAlbedo",moonMap);}}
  if(capitalSkyMaterial==null){Debug.LogWarning("WORLD_SKY_FALLBACK");return;}
  if(!WorldSkyActive&&outdoor){capitalPreviousSkybox=RenderSettings.skybox;capitalPreviousClear=cam.clearFlags;}
  capitalSkyActive=active&&outdoor;harborSkyActive=!active&&outdoor;
  if(outdoor){RenderSettings.skybox=capitalSkyMaterial;cam.clearFlags=CameraClearFlags.Skybox;}
  else{RenderSettings.skybox=capitalPreviousSkybox;cam.clearFlags=CameraClearFlags.SolidColor;}
  if(legacyCloudline!=null)legacyCloudline.enabled=false;
  if(capitalSkyActive&&capitalRoot!=null&&capitalAlpineRoot!=capitalRoot){BuildCapitalAlpineRanges(capitalRoot);capitalAlpineRoot=capitalRoot;}
  if(harborSkyActive&&harborAlpineRoot==null){
   harborAlpineRoot=Node("Harbor world-space alpine ranges",transform,new V(0,-18,-20));
   harborAlpineRoot.localScale=V.one*.50f;BuildCapitalAlpineRanges(harborAlpineRoot,true);cam.farClipPlane=650;
  }
  if(harborAlpineRoot!=null)harborAlpineRoot.gameObject.SetActive(harborSkyActive);
 }
 // Noon coincides with the approved authored key light. The sun travels
 // along a tilted great circle; the moon advances relative to it across a lunar month.
 void UpdateCapitalSky(){
  float a=cycle*2*PI;
  V noon=new V(-.578f,.766f,-.280f).normalized;
  V east=V.Cross(V.up,noon).normalized;
  capitalSunDir=(noon*Cos(a)+east*Sin(a)).normalized;
  float phase=2*PI*Repeat(time/(Max(1,data.daySeconds)*29.53f),1);
  float ma=a+PI+phase;capitalMoonDir=(noon*Cos(ma)+east*Sin(ma)+V.up*(.035f*Sin(phase))).normalized;
  float daylight=SmoothStep(0,1,InverseLerp(-.16f,.15f,capitalSunDir.y));
  capitalNight=1-daylight;
  capitalTwilight=1-SmoothStep(0,1,InverseLerp(.02f,.32f,Abs(capitalSunDir.y)));
  Shader.SetGlobalVector("_CapitalSkySun",new Vector4(capitalSunDir.x,capitalSunDir.y,capitalSunDir.z,0));
  Shader.SetGlobalVector("_CapitalSkyMoon",new Vector4(capitalMoonDir.x,capitalMoonDir.y,capitalMoonDir.z,0));
  Shader.SetGlobalFloat("_CapitalSkyNight",capitalNight);Shader.SetGlobalFloat("_CapitalSkyTwilight",capitalTwilight);
  Shader.SetGlobalFloat("_CapitalSkyClock",time/60);
  Shader.SetGlobalFloat("_HarbourDusk",capitalNight);
  Color fog=Color.Lerp(Hex(0xb4c7d1),Hex(0x273953),capitalNight);
  RenderSettings.fogColor=Color.Lerp(fog,Hex(0xffbb89),capitalTwilight*.60f);
  // Thin the local street haze over open water. Match the capital's visibility
  // at the far abutment so its skyline is already visible during the crossing.
  if(harborSkyActive&&hero!=null&&!CapitalExploring){
   V p=hero.position;
   float marine=CurrentIsle>=0||FerryAloft?1:SmoothStep(0,1,(p.x-5)/36);
   RenderSettings.fogDensity=Lerp(.022f,Lerp(.0051f,.0019f,SmoothStep(0,1,(p.z+16)/67)),marine);
   if(otherRide==ParkRide.Drop)RenderSettings.fogDensity=Lerp(RenderSettings.fogDensity,.00115f,SmoothStep(0,1,dropHeight/220));
  }
  V moonKey=capitalMoonDir.y>.04f?capitalMoonDir:-capitalSunDir;
  V luminary=capitalNight>.65f?moonKey:capitalSunDir;
  sun.transform.rotation=Quaternion.LookRotation(-luminary,V.up);
  sun.color=Color.Lerp(Color.Lerp(Color.white,Hex(0xffc197),capitalTwilight*.8f),Hex(0xc1d4ff),capitalNight);
  float moonPhase=(1-V.Dot(capitalSunDir,capitalMoonDir))*.5f;
  sun.intensity=Lerp(1,Lerp(.16f,.28f,moonPhase*SmoothStep(0,1,InverseLerp(0,.18f,capitalMoonDir.y))),capitalNight);
  if(capitalSkyActive)UpdateCapitalLamps();else ClearCapitalLamps();
 }
 // Two bounded, continuous 3D alpine ranges, built around the actual city
 // coordinate system. They are non-playable scenery, no change to navigation.
 // Smooth ridges, erosion gullies and varied snowlines are deterministic.
 void BuildCapitalAlpineRanges(Transform parent,bool harbor=false){
  var shader=Resources.Load<Shader>("CapitalMountain");if(shader==null||!shader.isSupported)return;
  if(capitalMountainMaterial==null)capitalMountainMaterial=new Material(shader);
  if(harbor&&harborMountainMaterial==null){harborMountainMaterial=new Material(shader);harborMountainMaterial.SetFloat("_DistantFog",.0036f);}
  const int az=256,rad=25;
  for(int ring=0;ring<2;ring++){
   int count=(az+1)*(rad+1);var verts=new V[count];var cols=new Color[count];var ids=new int[az*rad*6];int k=0;
   float start=ring==0?232:480,end=ring==0?545:930,baseHeight=ring==0?92:177;
   for(int j=0;j<=rad;j++){
    float t=(float)j/rad,r=Lerp(start,end,t);
    for(int i=0;i<=az;i++){
     float a=2*PI*(i%az)/az,ax=Cos(a),azv=Sin(a);
     float x=ax*r,z=azv*r;
     float macro=.46f+.34f*PerlinNoise(ax*3.8f+ring*21.3f+8,azv*3.8f+13)+.25f*PerlinNoise(ax*11.8f+17,azv*11.8f+ring*79);
     float ridge=Pow(Clamp01(Sin(t*PI)),1.1f+.55f*PerlinNoise(ax*5+30,azv*5+34));
     float erode=Abs(PerlinNoise(x*.037f+19,z*.037f+31)-.5f)*2;
     float detail=PerlinNoise(x*.074f+7,z*.074f+25);
     float height=-20+ridge*(baseHeight*macro*(.70f+.45f*erode)+(detail-.5f)*22);
     int idx=j*(az+1)+i;verts[idx]=new V(x,height,z);
     float rock=PerlinNoise(x*.038f+44,z*.038f+9),gully=PerlinNoise(x*.09f+17,z*.09f+16);
     Color foot=Color.Lerp(Hex(0x496b68),Hex(0x6e8c8e),rock);
     Color stone=Color.Lerp(Hex(0x526a87),Hex(0x9eadbc),gully);
     float snow=SmoothStep(0,1,InverseLerp(baseHeight*.42f+rock*17,baseHeight*.69f+rock*12,height));
     Color c=Color.Lerp(foot,stone,SmoothStep(0,1,InverseLerp(18,baseHeight*.58f,height)));
     c=Color.Lerp(c,Color.Lerp(Hex(0xb6d1e9),Hex(0xf3f7fc),rock),snow);cols[idx]=c;
     if(j<rad&&i<az){int b=idx+az+1;ids[k++]=idx;ids[k++]=idx+1;ids[k++]=b;ids[k++]=idx+1;ids[k++]=b+1;ids[k++]=b;}
    }
   }
   var mesh=new Mesh{name="Skyport world alpine range "+ring};mesh.vertices=verts;mesh.colors=cols;mesh.triangles=ids;mesh.RecalculateNormals();mesh.RecalculateBounds();
   // Close the duplicated angular seam's normals without changing positions.
   var normals=mesh.normals;for(int j=0;j<=rad;j++){int l=j*(az+1),r=l+az;V n=(normals[l]+normals[r]).normalized;normals[l]=normals[r]=n;}mesh.normals=normals;
   Transform node=Node(mesh.name,parent,V.zero);node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   var mr=node.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=harbor?harborMountainMaterial:capitalMountainMaterial;mr.receiveShadows=false;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   if(!harbor)capitalMeshes.Add(mesh);mesh.UploadMeshData(true);
  }
  Debug.Log("CAPITAL_ALPINE_WORLD_READY "+(2*az*rad*2)+" triangles, 360 degrees, independent of camera");
 }
}

