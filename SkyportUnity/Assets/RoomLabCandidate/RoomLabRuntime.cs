using UnityEngine;using UnityEngine.Rendering;using System.Collections.Generic;using V=UnityEngine.Vector3;
public partial class Pass {
 bool roomLabActive,roomLabLite,roomLabOldForceRT;int roomLabOldBudget;RoomLabStage roomLabStage;const int RoomLayer=25;static readonly V RoomOrigin=new V(1000,0,1000);GameObject roomLabObject;int roomMode=3,labStickId=-1;Light roomLabKey;GameObject roomLabProbe;readonly List<Material> roomLabCachedMaterials=new();Vector2 labStickStart,labTouchAxis;
 void RoomLabLayer(Transform root){root.gameObject.layer=RoomLayer;foreach(Transform child in root)RoomLabLayer(child);}
 Light RoomLabLight(string n,LightType type,V position,V target,Color color,float power,float range,bool shadow=true){var go=new GameObject(n);go.transform.SetParent(transform,false);roomLabExtras.Add(go);go.layer=RoomLayer;go.transform.position=RoomOrigin+position;go.transform.rotation=Quaternion.LookRotation(target-position,V.up);var l=go.AddComponent<Light>();l.type=type;l.color=color;l.intensity=power;l.range=range;l.cullingMask=1<<RoomLayer;l.shadows=shadow?LightShadows.Soft:LightShadows.None;l.shadowBias=.035f;l.shadowNormalBias=.22f;l.shadowStrength=.91f;l.shadowResolution=LightShadowResolution.VeryHigh;return l;}
 V roomLabReturn;Quaternion roomLabReturnFacing;float roomLabOldYaw,roomLabOldPitch,roomLabOldFov,roomLabOldNear,roomLabOldFar;int roomLabMask,roomLabOldLights,roomLabOldAA,roomLabOldCascades;float roomLabOldShadowDistance,roomLabOldReflection;bool roomLabOldFog,roomLabOldHDR,roomLabOldMSAA,roomLabOldAuto;Color roomLabOldBackground,roomLabOldAmbient;CameraClearFlags roomLabOldClear;AmbientMode roomLabOldAmbientMode;SphericalHarmonicsL2 roomLabOldProbe;ShadowQuality roomLabOldShadows;ShadowResolution roomLabOldShadowRes;Light roomLabOldSun;RenderingPath roomLabOldPath;DepthTextureMode roomLabOldDepth;RoomLabPostEffect roomLabPost;readonly List<GameObject> roomLabExtras=new();readonly List<Material> roomLabOwnedMaterials=new();float roomLabRestUntil;readonly Dictionary<Light,bool> roomLabLightStates=new();readonly Dictionary<Renderer,Material[]> roomLabMaterials=new();readonly Dictionary<Transform,int> roomLabLayers=new();
 bool roomLabAttempted,roomLabExitLock;float roomLabReenterAfter;
 float roomLabSampleTime;int roomLabFrames,roomLabFast,roomLabSlow;
 bool RoomLabExitInputHeld(){if(!roomLabExitLock)return false;if(Input.touchCount>0||Input.GetMouseButton(0)||Mathf.Abs(Input.GetAxisRaw("Horizontal"))>.05f||Mathf.Abs(Input.GetAxisRaw("Vertical"))>.05f)return true;roomLabExitLock=false;roomLabReenterAfter=Time.unscaledTime+.20f;return false;}
 bool RoomLabPrepare(){
  if(roomLabObject)return true;
  if(!roomLabStage&&!roomLabAttempted){roomLabAttempted=true;roomLabStage=FindAnyObjectByType<RoomLabStage>();}
  if(!roomLabStage||!roomLabStage.roomPrefab)return false;
  roomLabLite=Application.platform==RuntimePlatform.WebGLPlayer||Application.isMobilePlatform;
  roomLabObject=Instantiate(roomLabStage.roomPrefab,transform,false);roomLabObject.transform.position=RoomOrigin;RoomLabLayer(roomLabObject.transform);
  var key=RoomLabLight("Lab sunlight",LightType.Directional,new V(5,6,-1),new V(-2,.5f,.4f),new Color(1,.83f,.65f),QualitySettings.activeColorSpace==ColorSpace.Linear?1.9f:1.55f,40);roomLabKey=key;var fill=RoomLabLight("Lab casement sky",LightType.Spot,new V(2.84f,1.95f,.46f),new V(-.6f,.7f,.5f),new Color(.86f,.91f,1),1.35f,9);fill.spotAngle=115;RoomLabLight("Lab amber lamp",LightType.Point,new V(-1.35f,1.49f,1.80f),new V(-1.35f,1.49f,1.3f),new Color(1,.52f,.20f),1,2.4f,false);RoomLabLight("Lab ceiling diffuse bounce",LightType.Point,new V(.15f,2.70f,-.15f),new V(.15f,.7f,-.15f),new Color(.95f,.89f,.78f),.38f,5.6f,false);RoomLabLight("Lab plaster wall bounce",LightType.Point,new V(-2.10f,1.90f,-.90f),new V(0,.8f,.55f),new Color(.84f,.90f,1),.30f,5,false);
  if(roomLabLite){key.renderMode=LightRenderMode.ForcePixel;key.shadows=LightShadows.Hard;key.shadowResolution=LightShadowResolution.Medium;fill.shadows=LightShadows.None;foreach(var go in roomLabExtras){var l=go.GetComponent<Light>();if(l&&l!=key){l.renderMode=LightRenderMode.ForceVertex;l.shadows=LightShadows.None;}}}
  foreach(var rend in roomLabObject.GetComponentsInChildren<MeshRenderer>(true)){var source=rend.sharedMaterial;if(!source)continue;string name=source.name;float gloss=name.Contains("jug_01")||name.Contains("ceramic_vase")?.60f:name.Contains("WoodenTable_01")?.67f:-1;if(gloss<0)continue;var mat=new Material(source);mat.SetFloat("_GlossMapScale",gloss);roomLabCachedMaterials.Add(mat);rend.sharedMaterial=mat;}
  roomLabObject.SetActive(false);foreach(var go in roomLabExtras)if(go)go.SetActive(false);
  Debug.Log("MERCHANT_ROOM_PREPARED cached-static="+roomLabCachedMaterials.Count+" lights="+roomLabExtras.Count);return true;
 }
 // Warm precisely the residential forward-render path before the first interactive frame.
 // No gameplay transition, save, input or main camera is touched. Restore all global lighting.
 void RoomLabWarmMobile(){
  if(!roomLabLite||!roomLabObject||!roomLabStage)return;
  float began=Time.realtimeSinceStartup;var lights=new Dictionary<Light,bool>();
  bool fog=RenderSettings.fog;var ambientMode=RenderSettings.ambientMode;var ambient=RenderSettings.ambientLight;var probe=RenderSettings.ambientProbe;var oldSun=RenderSettings.sun;float reflection=RenderSettings.reflectionIntensity;
  int pixels=QualitySettings.pixelLightCount,aa=QualitySettings.antiAliasing,cascades=QualitySettings.shadowCascades;var shadows=QualitySettings.shadows;var shadowRes=QualitySettings.shadowResolution;float shadowDistance=QualitySettings.shadowDistance;
  var oldRT=RenderTexture.active;GameObject warmObject=null;RenderTexture target=null;
  // The character uses the room-specific skin shader; warm the same skinned renderer variant as gameplay, not only static furniture.
  V oldHeroPosition=hero.position;Quaternion oldHeroRotation=hero.rotation;var warmLayers=new Dictionary<Transform,int>();var warmMaterials=new Dictionary<Renderer,Material[]>();var warmOwned=new List<Material>();
  try{
   foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None)){lights[l]=l.enabled;l.enabled=false;}
   roomLabObject.SetActive(true);foreach(var go in roomLabExtras)if(go)go.SetActive(true);
   foreach(var tr in hero.GetComponentsInChildren<Transform>(true))warmLayers[tr]=tr.gameObject.layer;
   RoomLabLayer(hero);hero.SetPositionAndRotation(RoomOrigin+new V(-.55f,0,-.65f),Quaternion.identity);
   if(roomLabStage.characterShader)foreach(var rend in hero.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    var mats=rend.sharedMaterials;warmMaterials[rend]=mats;var substitutes=(Material[])mats.Clone();
    for(int i=0;i<substitutes.Length;i++){var n=new Material(roomLabStage.characterShader);if(mats[i]&&mats[i].HasProperty("_MainTex"))n.SetTexture("_MainTex",mats[i].GetTexture("_MainTex"));substitutes[i]=n;warmOwned.Add(n);}rend.sharedMaterials=substitutes;
   }
   RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.49f,.51f,.53f);var sh=new SphericalHarmonicsL2();sh.AddAmbientLight(new Color(.25f,.26f,.28f));RenderSettings.ambientProbe=sh;RenderSettings.sun=roomLabKey;RenderSettings.reflectionIntensity=.35f;
   QualitySettings.pixelLightCount=1;QualitySettings.antiAliasing=0;QualitySettings.shadows=ShadowQuality.HardOnly;QualitySettings.shadowResolution=ShadowResolution.Medium;QualitySettings.shadowDistance=12;QualitySettings.shadowCascades=0;
   warmObject=new GameObject("Residence startup GPU warmup");var c=warmObject.AddComponent<Camera>();c.enabled=false;c.cullingMask=1<<RoomLayer;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.62f,.72f,.81f);c.allowHDR=false;c.allowMSAA=false;c.nearClipPlane=.04f;c.farClipPlane=35;c.renderingPath=RenderingPath.Forward;c.fieldOfView=48;
   var post=warmObject.AddComponent<RoomLabPostEffect>();post.sourceShader=roomLabStage.postShader;post.exposure=QualitySettings.activeColorSpace==ColorSpace.Linear?1.32f:1.42f;post.ao=0;post.SetLite(true);
   target=RenderTexture.GetTemporary(320,180,24,RenderTextureFormat.ARGB32);c.targetTexture=target;
   c.transform.position=RoomOrigin+new V(-.55f,1.67f,-2.18f);c.transform.LookAt(RoomOrigin+new V(-.55f,.95f,-.65f));c.Render();
   c.transform.position=RoomOrigin+new V(2.35f,1.8f,1.8f);c.transform.LookAt(RoomOrigin+new V(-1,.9f,-1));c.Render();c.targetTexture=null;
   Debug.Log("MERCHANT_ROOM_GPU_WARM startup-ms="+((Time.realtimeSinceStartup-began)*1000).ToString("F0"));
  }catch(System.Exception e){Debug.LogWarning("MERCHANT_ROOM_GPU_WARM_SKIPPED "+e.Message);}
  finally{
   if(warmObject){var c=warmObject.GetComponent<Camera>();if(c)c.targetTexture=null;warmObject.SetActive(false);Destroy(warmObject);}RenderTexture.active=oldRT;if(target)RenderTexture.ReleaseTemporary(target);
   roomLabObject.SetActive(false);foreach(var go in roomLabExtras)if(go)go.SetActive(false);foreach(var l in lights)if(l.Key)l.Key.enabled=l.Value;
   foreach(var a in warmMaterials)if(a.Key)a.Key.sharedMaterials=a.Value;foreach(var a in warmLayers)if(a.Key)a.Key.gameObject.layer=a.Value;foreach(var m in warmOwned)if(m)Destroy(m);hero.SetPositionAndRotation(oldHeroPosition,oldHeroRotation);
   RenderSettings.fog=fog;RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambient;RenderSettings.ambientProbe=probe;RenderSettings.sun=oldSun;RenderSettings.reflectionIntensity=reflection;
   QualitySettings.pixelLightCount=pixels;QualitySettings.antiAliasing=aa;QualitySettings.shadows=shadows;QualitySettings.shadowResolution=shadowRes;QualitySettings.shadowDistance=shadowDistance;QualitySettings.shadowCascades=cascades;
  }
 }
 bool RoomLabStart(){
  if(Time.unscaledTime<roomLabReenterAfter)return false;
  if(!RoomLabPrepare())return false;
  float transitionBegan=Time.realtimeSinceStartup;
  roomLabReturn=At(0,-48.15f);roomLabReturnFacing=Quaternion.identity;roomLabOldYaw=orbit;roomLabOldPitch=cameraPitch;roomLabOldAuto=autoFight;roomLabRestUntil=0;
  roomLabLite=Application.platform==RuntimePlatform.WebGLPlayer||Application.isMobilePlatform;roomLabOldBudget=pixelBudget;roomLabOldForceRT=cam.forceIntoRenderTexture;roomLabOldFov=cam.fieldOfView;roomLabOldNear=cam.nearClipPlane;roomLabOldFar=cam.farClipPlane;roomLabMask=cam.cullingMask;roomLabOldClear=cam.clearFlags;roomLabOldBackground=cam.backgroundColor;roomLabOldHDR=cam.allowHDR;roomLabOldMSAA=cam.allowMSAA;roomLabOldPath=cam.renderingPath;roomLabOldDepth=cam.depthTextureMode;
  roomLabOldFog=RenderSettings.fog;roomLabOldAmbientMode=RenderSettings.ambientMode;roomLabOldAmbient=RenderSettings.ambientLight;roomLabOldProbe=RenderSettings.ambientProbe;roomLabOldSun=RenderSettings.sun;roomLabOldReflection=RenderSettings.reflectionIntensity;roomLabOldLights=QualitySettings.pixelLightCount;roomLabOldAA=QualitySettings.antiAliasing;roomLabOldShadows=QualitySettings.shadows;roomLabOldShadowRes=QualitySettings.shadowResolution;roomLabOldShadowDistance=QualitySettings.shadowDistance;roomLabOldCascades=QualitySettings.shadowCascades;
  foreach(var tr in hero.GetComponentsInChildren<Transform>(true))roomLabLayers[tr]=tr.gameObject.layer;foreach(var rend in hero.GetComponentsInChildren<Renderer>(true))roomLabMaterials[rend]=rend.sharedMaterials;
  Halt();ClearCapitalMotion();page=0;inspect=aboard=false;autoFight=false;roomMode=3;roomLabActive=true;


  roomLabObject.SetActive(true);RoomLabLayer(hero);hero.position=RoomOrigin+new V(-.55f,0,-.65f);hero.rotation=Quaternion.identity;
  foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None)){roomLabLightStates[l]=l.enabled;l.enabled=false;}RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.40f,.42f,.45f);var sh=new SphericalHarmonicsL2();sh.AddAmbientLight(new Color(.25f,.26f,.28f));RenderSettings.ambientProbe=sh;RenderSettings.reflectionIntensity=.65f;QualitySettings.pixelLightCount=roomLabLite?1:8;QualitySettings.antiAliasing=roomLabLite?0:4;QualitySettings.shadows=roomLabLite?ShadowQuality.HardOnly:ShadowQuality.All;QualitySettings.shadowResolution=roomLabLite?ShadowResolution.Medium:ShadowResolution.VeryHigh;QualitySettings.shadowDistance=roomLabLite?12:30;QualitySettings.shadowCascades=roomLabLite?0:2;
  foreach(var go in roomLabExtras)if(go)go.SetActive(true);RenderSettings.sun=roomLabKey;
  if(roomLabLite){RenderSettings.ambientLight=new Color(.49f,.51f,.53f);RenderSettings.reflectionIntensity=.35f;}
  // Retain original animated rig, replace only preview skin lighting rather than brightening geometry indiscriminately.
  if(roomLabStage.characterShader)foreach(var rend in hero.GetComponentsInChildren<SkinnedMeshRenderer>(true)){var mats=rend.sharedMaterials;for(int i=0;i<mats.Length;i++){var n=new Material(roomLabStage.characterShader);if(mats[i]&&mats[i].HasProperty("_MainTex"))n.SetTexture("_MainTex",mats[i].GetTexture("_MainTex"));mats[i]=n;roomLabOwnedMaterials.Add(n);}rend.sharedMaterials=mats;}
  if(moving!=null)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,moving);cam.cullingMask=1<<RoomLayer;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.62f,.72f,.81f);cam.allowHDR=!roomLabLite;cam.allowMSAA=!roomLabLite;cam.forceIntoRenderTexture=!roomLabLite&&roomLabOldForceRT;cam.nearClipPlane=.04f;cam.farClipPlane=35;cam.renderingPath=RenderingPath.Forward;roomLabPost=cam.gameObject.AddComponent<RoomLabPostEffect>();roomLabPost.sourceShader=roomLabStage.postShader;roomLabPost.exposure=QualitySettings.activeColorSpace==ColorSpace.Linear?1.32f:1.42f;roomLabPost.ao=roomLabLite?0:.78f;roomLabPost.radius=.24f;roomLabPost.SetLite(roomLabLite);/* Preserve shared lens FOV. */
  if(!roomLabLite){var po=new GameObject("Lab reflection probe");roomLabProbe=po;po.transform.position=RoomOrigin+new V(0,1.55f,0);var rp=po.AddComponent<ReflectionProbe>();rp.mode=ReflectionProbeMode.Realtime;rp.refreshMode=ReflectionProbeRefreshMode.ViaScripting;rp.resolution=128;rp.size=new V(6,3.2f,5);rp.cullingMask=1<<RoomLayer;rp.clearFlags=ReflectionProbeClearFlags.SolidColor;rp.backgroundColor=new Color(.5f,.56f,.62f);rp.hdr=true;try{rp.RenderProbe();}catch{}}
  #if UNITY_WEBGL && !UNITY_EDITOR
  if(roomLabLite){roomLabSampleTime=0;roomLabFrames=roomLabFast=roomLabSlow=0;pixelBudget=Mathf.Min(roomLabOldBudget,840);MioResolution(pixelBudget);}
  #endif
  roomLabStage.ready=true;RoomLabCamera();Debug.Log("MERCHANT_ROOM_ENTER_CPU ms="+((Time.realtimeSinceStartup-transitionBegan)*1000).ToString("F0"));Debug.Log("MERCHANT_ROOM_ENTER actual-avatar=Mio actual-camera=Landscape camera color="+QualitySettings.activeColorSpace+" lite="+roomLabLite+" pixels="+pixelBudget+" yaw="+orbit+" pitch="+cameraPitch+" fov="+cam.fieldOfView);return true;
 }
 void RoomLabReleaseCache(){foreach(var m in roomLabOwnedMaterials)if(m)Destroy(m);roomLabOwnedMaterials.Clear();if(roomLabProbe)Destroy(roomLabProbe);foreach(var m in roomLabCachedMaterials)if(m)Destroy(m);roomLabCachedMaterials.Clear();if(roomLabObject)Destroy(roomLabObject);foreach(var go in roomLabExtras)if(go)Destroy(go);roomLabExtras.Clear();}
 bool RoomLabFree(V p){float x=p.x-RoomOrigin.x,z=p.z-RoomOrigin.z,r=.23f;if(x< -2.63f||x>2.63f||z< -3.30f||z>2.15f)return false;if(z< -2.15f&&(x< -1.08f||x>-.01f))return false;
  bool Box(float x0,float x1,float z0,float z1)=>x>x0-r&&x<x1+r&&z>z0-r&&z<z1+r;
  return !Box(.695f,1.665f,-1.178f,1.478f)&&!Box(-.05f,.29f,.075f,.425f)&&!Box(-2.161f,-1.199f,1.464f,2.096f)&&!Box(1.372f,2.488f,1.645f,2.254f)&&!Box(-2.726f,-2.094f,-.968f,-.332f)&&!Box(-2.788f,-1.913f,.047f,1.432f)&&!Box(-2.216f,-1.544f,-1.684f,-1.116f);}
 // Clamp the lens to physical walls, but allow it to follow through the real
 // open doorway. If the desired eye collides, choose a nearby clear side view,
 // never a lens inside Mio's head. Controls use requested orbit, not clipped eye.
 void RoomLabCamera(){
  var local=hero.position-RoomOrigin;var target=local+V.up*.95f;float wanted=orbit;V best=target+V.up;float score=float.NegativeInfinity;
  for(int i=0;i<13;i++){
   float shift=i==0?0:((i%2==1)?1:-1)*((i+1)/2)*15;float angle=wanted+shift;
   V p=target+Quaternion.Euler(0,angle,0)*CameraOrbitOffset(new V(0,.72f,-2.70f),true);
   p.x=Mathf.Clamp(p.x,-2.64f,2.64f);p.y=Mathf.Clamp(p.y,1.30f,2.75f);
   bool portal=local.x> -1.08f&&local.x<-.01f&&p.x> -1.10f&&p.x<.02f&&local.z< -1.25f;
   p.z=Mathf.Clamp(p.z,portal?-3.93f:-2.18f,2.18f);
   float distance=V.Distance(p,target);if(distance<1.6f)continue;float fit=distance-Mathf.Abs(shift)*.009f;
   if(fit>score){best=p;score=fit;}
  }
  if(float.IsNegativeInfinity(score)){best=new V(Mathf.Clamp(local.x,-2.5f,2.5f),2.68f,Mathf.Clamp(local.z-.65f,-2.1f,2.1f));}
  cam.transform.position=RoomOrigin+best;cam.transform.LookAt(RoomOrigin+target);
 }
 void RoomLabExit(){
  roomLabActive=false;roomLabExitLock=true;roomLabReenterAfter=Time.unscaledTime+1;roomLabStage.ready=false;ClearCapitalMotion();
  foreach(var a in roomLabLightStates)if(a.Key)a.Key.enabled=a.Value;roomLabLightStates.Clear();foreach(var a in roomLabLayers)if(a.Key)a.Key.gameObject.layer=a.Value;roomLabLayers.Clear();foreach(var a in roomLabMaterials)if(a.Key)a.Key.sharedMaterials=a.Value;roomLabMaterials.Clear();
  if(roomLabObject)roomLabObject.SetActive(false);foreach(var go in roomLabExtras)if(go)go.SetActive(false);if(roomLabProbe){roomLabProbe.SetActive(false);Destroy(roomLabProbe);roomLabProbe=null;}int released=roomLabOwnedMaterials.Count;foreach(var m in roomLabOwnedMaterials)if(m)Destroy(m);roomLabOwnedMaterials.Clear();Debug.Log("MERCHANT_ROOM_MATERIALS_RELEASED "+released);
  if(roomLabPost){roomLabPost.enabled=false;Destroy(roomLabPost);}cam.depthTextureMode=roomLabOldDepth;cam.cullingMask=roomLabMask;cam.clearFlags=roomLabOldClear;cam.backgroundColor=roomLabOldBackground;cam.allowHDR=roomLabOldHDR;cam.allowMSAA=roomLabOldMSAA;cam.forceIntoRenderTexture=roomLabOldForceRT;cam.renderingPath=roomLabOldPath;cam.nearClipPlane=roomLabOldNear;cam.farClipPlane=roomLabOldFar;/* Keep user zoom on exit. */if(moving!=null)cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,moving);
  RenderSettings.fog=roomLabOldFog;RenderSettings.ambientMode=roomLabOldAmbientMode;RenderSettings.ambientLight=roomLabOldAmbient;RenderSettings.ambientProbe=roomLabOldProbe;RenderSettings.sun=roomLabOldSun;RenderSettings.reflectionIntensity=roomLabOldReflection;QualitySettings.pixelLightCount=roomLabOldLights;QualitySettings.antiAliasing=roomLabOldAA;QualitySettings.shadows=roomLabOldShadows;QualitySettings.shadowResolution=roomLabOldShadowRes;QualitySettings.shadowDistance=roomLabOldShadowDistance;QualitySettings.shadowCascades=roomLabOldCascades;
  pixelBudget=roomLabOldBudget;
  #if UNITY_WEBGL && !UNITY_EDITOR
  MioResolution(pixelBudget);
  #endif
  autoFight=roomLabOldAuto;hero.SetPositionAndRotation(roomLabReturn,roomLabReturnFacing);labStickId=-1;ResetCameraPinch();TownTime();Follow();Persist();Debug.Log("MERCHANT_ROOM_EXIT harbor="+hero.position+" yaw="+orbit+" pitch="+cameraPitch+" fov="+cam.fieldOfView);
 }
 void RoomLabHUD(){
  float x=W*.5f-265;Box(new Rect(x,12,530,72),night,12);Text("商人住宅",x+8,31,23,cream,false,220);Text(Time.unscaledTime<roomLabRestUntil?"体力已恢复":"从敞开的门走出去",x+8,60,17,mint,false,250);if(Btn(x+278,23,118,48,"休息")){hp=100;roomLabRestUntil=Time.unscaledTime+2;Persist();Debug.Log("MERCHANT_ROOM_REST hp="+hp);}if(Btn(x+404,23,114,48,"出门")){RoomLabExit();return;}
  DrawTouchJoystick(new Vector2(128,Ht-117),96,labTouchAxis,labStickId>=0);
 }
 // Room tick bypasses the combat frame meter. Start at the proven light budget;
 // lift clarity only after sustained fast frames, and drop it before reducing resolution.
 void RoomLabAdaptive(){
 #if UNITY_WEBGL && !UNITY_EDITOR
  if(!roomLabLite||!Application.isFocused||Time.unscaledDeltaTime>1f){roomLabSampleTime=0;roomLabFrames=roomLabFast=roomLabSlow=0;return;}
  roomLabFrames++;roomLabSampleTime+=Time.unscaledDeltaTime;
  if(roomLabSampleTime<2f)return;
  float rate=roomLabFrames/roomLabSampleTime;roomLabSampleTime=0;roomLabFrames=0;
  roomLabSlow=rate<43?roomLabSlow+1:0;roomLabFast=rate>=56?roomLabFast+1:0;
  int old=pixelBudget;bool oldAA=roomLabPost&&roomLabPost.edgeAA;
  int max=Mathf.Min(roomLabOldBudget,tier==0?840:tier==1?1080:1200);
  if(roomLabSlow>=2){roomLabSlow=0;if(oldAA)roomLabPost.edgeAA=false;else pixelBudget=Mathf.Max(Mathf.Min(max,600),pixelBudget-120);}
  else if(roomLabFast>=3){roomLabFast=0;if(tier>0&&roomLabPost&&!oldAA)roomLabPost.edgeAA=true;else pixelBudget=Mathf.Min(max,pixelBudget+120);}
  if(old!=pixelBudget)MioResolution(pixelBudget);
  if(old!=pixelBudget||oldAA!=(roomLabPost&&roomLabPost.edgeAA))Debug.Log("MERCHANT_ROOM_ADAPT fps="+rate.ToString("F1")+" pixels="+pixelBudget+" edge="+(roomLabPost&&roomLabPost.edgeAA));
 #endif
 }
 void RoomLabTick(){float dt=Mathf.Min(Time.deltaTime,.065f);time+=dt;SafeControls();RoomLabAdaptive();
  if(Time.unscaledTime>=saveAt){saveAt=Time.unscaledTime+15;Persist();}if(shared)ReadMarket();else MarketUpdate();
  labTouchAxis=Vector2.zero;bool pinch=CameraPinchInput();
  if(Input.touchCount>0)touchUntil=Time.unscaledTime+.32f;
  if(!pinch){
   bool seen=false;
   foreach(var t in Input.touches){var q=MapTouch(t.position);
    if(t.phase==TouchPhase.Began&&labStickId<0&&q.y>Ht*.40f&&q.x<W*.46f){labStickId=moveFinger=t.fingerId;labStickStart=anchor=t.position;}
    if(t.fingerId!=labStickId)continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){labStickId=moveFinger=-1;continue;}
    seen=true;labTouchAxis=Vector2.ClampMagnitude((t.position-labStickStart)/(scale*74),1);
   }
   if(!seen)labStickId=moveFinger=-1;
  }else if(moveFinger<0)labStickId=-1;
  stick=labTouchAxis;drag=labStickId>=0;Look();
  var axis=Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"))+labTouchAxis,1);var forward=View*V.forward;var right=V.Cross(V.up,forward);var dir=(right*axis.x+forward*axis.y).normalized;
  var p=hero.position;var prev=p;V wish=axis.sqrMagnitude>.015f?dir*(1.55f*axis.magnitude):V.zero;velocity=V.MoveTowards(velocity,wish,dt*(wish==V.zero?18:11));var d=velocity*dt;if(RoomLabFree(p+new V(d.x,0,0)))p.x+=d.x;else velocity.x=0;if(RoomLabFree(p+new V(0,0,d.z)))p.z+=d.z;else velocity.z=0;hero.position=p;var moved=p-prev;float actual=dt>.0001f?moved.magnitude/dt:0;if(actual>.015f){Face(moved,dt);if(act!=Act.Walk)Play(Act.Walk,.10f);Sample(dt,Mathf.Clamp(actual*current.length/Mathf.Max(.1f,current.travel.Evaluate(current.length)),0,2.4f));}else{if(act!=Act.Idle)Play(Act.Idle,.09f);Sample(dt,1);}
  if(p.z-RoomOrigin.z< -3.02f){Debug.Log("MERCHANT_ROOM_DOOR_CROSSED local="+(p-RoomOrigin));RoomLabExit();return;}RoomLabCamera();roomLabStage.localPlayer=hero.position-RoomOrigin;roomLabStage.cameraMode=roomMode;
 }
}
