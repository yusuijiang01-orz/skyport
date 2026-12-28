using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// First walkable capital district, assembled from the existing original
// landmark geometry, not a new game or an overwrite of the starter harbor.
// Capital is loaded on demand and does not own currency or quest saves.
public partial class Pass {
 static readonly V CapitalOrigin=new V(46,3.749f,180);
 static readonly V CapitalArrival=new V(0,0,-112);
 static readonly V CapitalMineDoor=new V(-80,0,-116);
 static readonly V CapitalPortalFront=new V(57.5f,8,0);
 bool capitalActive;
 bool CapitalExploring=>capitalActive&&!InQuarry;
 Transform capitalRoot;
 Material capitalMaterial,capitalGlowMaterial;
 Material capitalFullBackdrop,capitalFullWater,capitalFullMagic,capitalMerchantMaterial,capitalMerchantBakedMaterial;
 Texture2D capitalMerchantBakeTexture;string capitalMerchantSourceSHA;
 Dictionary<int,MerchantAppearance> capitalMerchantPalette;
 int capitalMerchantMatched,capitalMerchantTotal,capitalMerchantOccluded;
 bool capitalFullActive,capitalMobileFull;
 GrandCapitalFullData.Manifest capitalFullManifest;
 List<GameObject>[] capitalFullFarGroups;
 GrandCapitalGrid capitalGrid;
 readonly List<Mesh> capitalMeshes=new(),capitalNearMeshes=new();
 readonly List<GameObject> capitalFarObjects=new();
 readonly bool[] capitalNearFailed=new bool[9];
 Transform capitalNearRoot;
 int capitalNearIndex=-1;
 readonly Mob[] capitalEnemies=System.Array.Empty<Mob>();
 V capitalReturn;
 Quaternion capitalReturnFacing;
 const float CapitalWideFov=58f; const float CapitalNearPlane=.26f;
 float capitalReturnYaw,capitalOldFar,capitalOldFog,capitalOldFov,capitalOldNear;
 bool capitalOldAuto;
 [Serializable] sealed class MerchantAppearance {
  public int[] rgb;public float roughness,metallic,noise,emission;
 }
 [Serializable] sealed class MerchantPaletteFile {
  public int schema;public string sourceSHA;public MerchantAppearance[] entries;
 }
 void LoadMerchantPalette(Shader shader){
  var data=Resources.Load<TextAsset>("GrandCapitalFull/MerchantPalette");
  if(data==null)return;
  try{
   var source=JsonUtility.FromJson<MerchantPaletteFile>(data.text);
   if(source==null||source.schema!=1||source.sourceSHA==null||source.sourceSHA.Length!=64||source.entries==null||source.entries.Length<1||source.entries.Length>4096)throw new InvalidOperationException("merchant palette metadata");
   var map=new Dictionary<int,MerchantAppearance>();
   foreach(var p in source.entries){
    if(p==null||p.rgb==null||p.rgb.Length!=3||Array.Exists(p.rgb,x=>x<0||x>255)||!(p.roughness>=0&&p.roughness<=1&&p.metallic>=0&&p.metallic<=1&&p.noise>=0&&p.noise<=.6f&&p.emission>=0&&p.emission<=8))throw new InvalidOperationException("merchant palette value");
    map.Add((p.rgb[0]<<16)|(p.rgb[1]<<8)|p.rgb[2],p);
   }
   capitalMerchantPalette=map;capitalMerchantSourceSHA=source.sourceSHA;capitalMerchantMaterial=new Material(shader);capitalMerchantMaterial.SetFloat("_AuthoredMerchant",1);
   capitalMerchantMatched=capitalMerchantTotal=capitalMerchantOccluded=0;
  }catch(Exception e){capitalMerchantPalette=null;Debug.LogWarning("CAPITAL_MERCHANT_PALETTE_FALLBACK "+e.Message);}
  finally{Resources.UnloadAsset(data);}
 }
 [Serializable] sealed class MerchantBakePartMeta {
  public string baseFile,baseSHA,file,sha256;public int vertices,indices,rawBytes,packedBytes;
 }
 [Serializable] sealed class MerchantBakeFile {
  public int schema,resolution,triangles,vertices;public string sourceSHA,textureSHA;public MerchantBakePartMeta[] parts;
 }
 sealed class MerchantBakeMapping {
  public int[] sources,indices;public Vector2[] uv;
 }
 MerchantBakeMapping[] LoadMerchantBake(GrandCapitalData.Part[] geometry,GrandCapitalFullData.NearGroup group){
  const string folder="GrandCapitalFull/MerchantBake/";
  var manifest=Resources.Load<TextAsset>(folder+"Manifest");if(manifest==null||capitalMerchantMaterial==null)return null;
  try{
   var data=JsonUtility.FromJson<MerchantBakeFile>(manifest.text);
   if(data==null||data.schema!=1||data.sourceSHA!=capitalMerchantSourceSHA||data.textureSHA==null||data.textureSHA.Length!=64||data.parts==null||data.parts.Length!=geometry.Length||(data.resolution!=2048&&data.resolution!=4096))throw new InvalidDataException("merchant bake metadata");
   var mappings=new MerchantBakeMapping[geometry.Length];int totalTris=0,totalVertices=0;
   for(int i=0;i<geometry.Length;i++){
    var d=data.parts[i];var g=geometry[i];var original=group.parts[i];
    if(d==null||d.baseFile!=original.file||d.baseSHA!=original.sha256||d.file!="Part_"+i.ToString("D4")||d.vertices<3||d.vertices>=65535||d.indices!=g.Indices.Length||d.rawBytes!=12+6*d.vertices+2*d.indices||d.rawBytes>1000000||d.packedBytes<20||d.packedBytes>d.rawBytes)throw new InvalidDataException("merchant UV metadata "+i);
    var raw=Resources.Load<TextAsset>(folder+d.file);if(raw==null)throw new InvalidDataException("merchant UV missing "+i);
    try{
     var compressed=raw.bytes;if(compressed.Length!=d.packedBytes)throw new InvalidDataException("merchant UV compressed size");
     using var gz=new GZipStream(new MemoryStream(compressed,false),CompressionMode.Decompress);
     using var mem=new MemoryStream();var buffer=new byte[32768];int read;
     while((read=gz.Read(buffer,0,buffer.Length))>0){if(mem.Length+read>d.rawBytes)throw new InvalidDataException("merchant UV expansion limit");mem.Write(buffer,0,read);}
     if(mem.Length!=d.rawBytes)throw new InvalidDataException("merchant UV raw size");mem.Position=0;
     using var r=new BinaryReader(mem);if(r.ReadUInt32()!=0x314b424d||r.ReadInt32()!=d.vertices||r.ReadInt32()!=d.indices)throw new InvalidDataException("MBK1 header");
     var map=new MerchantBakeMapping{sources=new int[d.vertices],uv=new Vector2[d.vertices],indices=new int[d.indices]};
     for(int j=0;j<d.vertices;j++){int source=r.ReadUInt16();if(source>=g.Count)throw new InvalidDataException("merchant UV vertex");map.sources[j]=source;map.uv[j]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);}
     for(int j=0;j<d.indices;j++){int k=r.ReadUInt16();if(k>=d.vertices||map.sources[k]!=g.Indices[j])throw new InvalidDataException("merchant UV changed original triangle");map.indices[j]=k;}
     mappings[i]=map;totalVertices+=d.vertices;totalTris+=d.indices/3;
    }finally{Resources.UnloadAsset(raw);}
   }
   if(totalVertices!=data.vertices||totalTris!=data.triangles)throw new InvalidDataException("merchant UV totals");
   capitalMerchantBakeTexture=Resources.Load<Texture2D>(folder+"Lighting");
   if(capitalMerchantBakeTexture==null||capitalMerchantBakeTexture.width!=data.resolution||capitalMerchantBakeTexture.height!=data.resolution)throw new InvalidDataException("merchant baked lightmap resolution");
   capitalMerchantBakedMaterial=new Material(capitalMerchantMaterial);capitalMerchantBakedMaterial.SetTexture("_MerchantBake",capitalMerchantBakeTexture);capitalMerchantBakedMaterial.SetFloat("_BakedMerchant",1);
   Debug.Log("CAPITAL_MERCHANT_CYCLES_BAKE_READY "+totalTris+" triangles "+totalVertices+" vertices "+data.resolution+"px exact UV mapping");return mappings;
  }catch(Exception e){ReleaseMerchantBake();Debug.LogWarning("CAPITAL_MERCHANT_BAKE_FALLBACK "+e.Message);return null;}
  finally{Resources.UnloadAsset(manifest);}
 }
 void ReleaseMerchantBake(){
  if(capitalMerchantBakedMaterial!=null)Destroy(capitalMerchantBakedMaterial);
  if(capitalMerchantBakeTexture!=null)Resources.UnloadAsset(capitalMerchantBakeTexture);
  capitalMerchantBakedMaterial=null;capitalMerchantBakeTexture=null;
 }
 bool LoadCapitalFull(){
  var manifest=GrandCapitalFullData.LoadManifest();
  if(manifest==null)return false;
  Transform root=null;
  try{
   var shader=Resources.Load<Shader>("CapitalAuthor");
   if(shader==null||!shader.isSupported)throw new InvalidOperationException("full capital visual shader missing");
   capitalMaterial=new Material(shader);capitalMaterial.SetFloat("_Mode",0);LoadMerchantPalette(shader);
   capitalFullBackdrop=new Material(shader);capitalFullBackdrop.SetFloat("_Mode",1);
   capitalFullWater=new Material(shader);capitalFullWater.SetFloat("_Mode",2);
   var magicShader=Resources.Load<Shader>("ImpactSpark");
   capitalFullMagic=magicShader!=null&&magicShader.isSupported?new Material(magicShader):new Material(shader);
   capitalGrid=GrandCapitalFullData.LoadGrid(manifest);
   root=Node("Grand Capital · Complete authored city",transform,V.zero);root.position=CapitalOrigin;root.gameObject.SetActive(false);
   capitalFullManifest=manifest;capitalMobileFull=manifest.mobileCandidate;
   if(capitalMobileFull){
    capitalFullFarGroups=new List<GameObject>[9];for(int i=0;i<9;i++)capitalFullFarGroups[i]=new List<GameObject>();
    var baseAsset=Resources.Load<TextAsset>("GrandCapital/Capital");
    if(baseAsset==null)throw new InvalidOperationException("mobile original landmark assets absent");
    var legacy=GrandCapitalData.Parse(baseAsset.bytes);int count=0;
    for(int g=0;g<6;g++){
     if(g==4)continue; // source author's enlarged angel geometry is included instead
     int start=GrandCapitalDetail.FarStart[g],end=start+GrandCapitalDetail.FarCount[g];
     for(int i=start;i<end;i++){
      var p=legacy.Parts[i];count+=p.Indices.Length/3;
      var obj=BuildCapitalPart(p,root,capitalMaterial,capitalMeshes);
      capitalFarObjects.Add(obj);capitalFullFarGroups[g].Add(obj);
     }
    }
    Resources.UnloadAsset(baseAsset);
    if(count!=manifest.legacyFarTriangles)throw new InvalidOperationException("mobile original geometry sum mismatch");
   }
   Array.Clear(capitalNearFailed,0,capitalNearFailed.Length);
   LoadCapitalTrees(manifest,root);LoadCapitalGardens(manifest,root);LoadCapitalLampBodies(manifest,root);
   foreach(var part in manifest.parts){
    var data=FilterCapitalTrees(part,GrandCapitalFullData.LoadPart(part));
    var mat=part.role=="magic"?capitalFullMagic:part.role=="water"?capitalFullWater:part.role=="backdrop"?capitalFullBackdrop:part.group=="merchant"&&capitalMerchantMaterial!=null?capitalMerchantMaterial:capitalMaterial;
    var obj=BuildCapitalPart(data,root,mat,capitalMeshes);capitalFarObjects.Add(obj);
    if(capitalMobileFull){int g=part.group=="merchant"?6:part.group=="cathedral"?7:part.group=="guild"?8:-1;if(g>=0)capitalFullFarGroups[g].Add(obj);}
   }
   FinishCapitalTrees();FinishCapitalGardens();FinishCapitalLampBodies();
   capitalRoot=root;capitalFullActive=true;
   Debug.Log("CAPITAL_FULL_AUTHOR_READY "+manifest.allLandmarks+" landmarks "+(capitalMobileFull?manifest.totalSceneTriangles:manifest.triangles)+" triangles "+capitalMeshes.Count+" parts "+capitalGrid.OpenCount+" walkable cells");
   return true;
  }catch(Exception e){
   if(root!=null)Destroy(root.gameObject);
   foreach(var m in capitalMeshes)if(m!=null)Destroy(m);
   capitalMeshes.Clear();capitalFarObjects.Clear();ReleaseCapitalFullMaterials();
   if(capitalMaterial!=null)Destroy(capitalMaterial);capitalMaterial=null;capitalGrid=null;capitalRoot=null;
   Debug.LogError("CAPITAL_FULL_AUTHOR_FAILED "+e);return false;
  }
 }
 void ReleaseCapitalFullMaterials(){
  ReleaseCapitalTrees();ReleaseCapitalGardens();ReleaseCapitalLampBodies();
  ReleaseMerchantBake();
  if(capitalFullBackdrop!=null)Destroy(capitalFullBackdrop);
  if(capitalFullWater!=null)Destroy(capitalFullWater);
  if(capitalFullMagic!=null)Destroy(capitalFullMagic);
  if(capitalMerchantMaterial!=null)Destroy(capitalMerchantMaterial);
  capitalMerchantMaterial=null;capitalMerchantPalette=null;capitalMerchantSourceSHA=null;capitalMerchantMatched=capitalMerchantTotal=capitalMerchantOccluded=0;
  capitalFullBackdrop=capitalFullWater=capitalFullMagic=null;capitalFullActive=capitalMobileFull=false;capitalFullManifest=null;capitalFullFarGroups=null;
 }

 bool LoadCapital(){
  if(capitalRoot!=null&&capitalGrid!=null)return true;
  if(Resources.Load<TextAsset>("GrandCapitalFull/Manifest")!=null)return LoadCapitalFull();
  Transform root=null;
  try{
   var bytes=Resources.Load<TextAsset>("GrandCapital/Capital");
   if(bytes==null)throw new InvalidOperationException("capital resource missing");
   var data=GrandCapitalData.Parse(bytes.bytes);
   capitalMaterial=new Material(earth);capitalMaterial.SetFloat("_Mode",7);
   root=Node("Grand Capital",transform,V.zero);root.position=CapitalOrigin;root.gameObject.SetActive(false);
   foreach(var part in data.Parts)capitalFarObjects.Add(BuildCapitalPart(part,root,capitalMaterial,capitalMeshes));
   Array.Clear(capitalNearFailed,0,capitalNearFailed.Length);
   capitalGrid=data.Grid;capitalRoot=root;
   Debug.Log("CAPITAL_NATIVE_READY "+capitalMeshes.Count+" "+data.Grid.OpenCount);
   return true;
  }catch(Exception e){
   if(root!=null)Destroy(root.gameObject);
   foreach(var m in capitalMeshes)if(m!=null)Destroy(m);
   capitalMeshes.Clear();capitalFarObjects.Clear();if(capitalMaterial!=null)Destroy(capitalMaterial);capitalMaterial=null;capitalGrid=null;capitalRoot=null;
   Debug.LogWarning("Capital asset not loaded: "+e.Message);return false;
  }
 }
 GameObject BuildCapitalPart(GrandCapitalData.Part part,Transform parent,Material material,List<Mesh> owned,MerchantBakeMapping baked=null){
  int count=baked==null?part.Count:baked.sources.Length;var v=new V[count];var n=new V[count];var c=new Color32[count];
  for(int i=0;i<count;i++){
   int source=baked==null?i:baked.sources[i];int j=source*3,k=source*4;v[i]=new V(part.Positions[j],part.Positions[j+1],part.Positions[j+2]);
   n[i]=new V(part.Normals[j],part.Normals[j+1],part.Normals[j+2]);c[i]=new Color32(part.Colors[k],part.Colors[k+1],part.Colors[k+2],part.Colors[k+3]);
  }
  var mesh=new Mesh{name="Capital native "+owned.Count};owned.Add(mesh);
  mesh.vertices=v;mesh.normals=n;mesh.colors32=c;
  bool merchant=capitalMerchantMaterial!=null&&(material==capitalMerchantMaterial||material==capitalMerchantBakedMaterial);
  if(merchant&&capitalMerchantPalette!=null){
   // Existing SKF1 RGB palette has an exact 1:1 authored material lookup.
   // Use additional vertex UVs for roughness, metallic, noise and emission;
   // all mesh positions, normals, colors, triangles remain unchanged.
   var properties=new Vector2[count];var detail=new Vector2[count];int matched=0;
   for(int i=0;i<count;i++){
    int k=(baked==null?i:baked.sources[i])*4,key=(part.Colors[k]<<16)|(part.Colors[k+1]<<8)|part.Colors[k+2];
    if(part.Colors[k+3]<250)capitalMerchantOccluded++;
    if(capitalMerchantPalette.TryGetValue(key,out var appearance)){
     properties[i]=new Vector2(appearance.roughness,appearance.metallic);detail[i]=new Vector2(appearance.noise,appearance.emission);matched++;
    }else properties[i]=new Vector2(.65f,0);
   }
   mesh.uv=properties;mesh.uv2=detail;capitalMerchantMatched+=matched;capitalMerchantTotal+=count;
  }else mesh.uv=new Vector2[count];
  if(baked!=null)mesh.uv3=baked.uv;
  mesh.triangles=baked==null?part.Indices:baked.indices;mesh.RecalculateBounds();
  var obj=Node(mesh.name,parent,V.zero);
  obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
  var mr=obj.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=material;
  // Only the solid full-city geometry casts/receives real sunlight shadows.
  // Transparent magic, water and far mountain backdrop stay out of the pass.
  bool solidFull=capitalFullManifest!=null&&(material==capitalMaterial||merchant);
  mr.shadowCastingMode=solidFull?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=solidFull;
  mesh.UploadMeshData(true);
  return obj.gameObject;
 }
 void SetCapitalFarVisible(int group,bool enabled){
  if(capitalMobileFull){if(group>=0&&group<9&&capitalFullFarGroups!=null)foreach(var ob in capitalFullFarGroups[group])if(ob!=null)ob.SetActive(enabled);return;}
  if(group<0||group>=GrandCapitalDetail.Files.Length)return;
  for(int i=0;i<GrandCapitalDetail.FarCount[group];i++){
   int index=GrandCapitalDetail.FarStart[group]+i;
   if(index<capitalFarObjects.Count&&capitalFarObjects[index]!=null)capitalFarObjects[index].SetActive(enabled);
  }
 }
 void ReleaseCapitalNear(){
  SetCapitalFarVisible(capitalNearIndex,true);
  if(capitalNearRoot!=null){capitalNearRoot.gameObject.SetActive(false);Destroy(capitalNearRoot.gameObject);}
  foreach(var m in capitalNearMeshes)if(m!=null)Destroy(m);
  capitalNearMeshes.Clear();capitalNearRoot=null;capitalNearIndex=-1;ReleaseMerchantBake();
  if(capitalGlowMaterial!=null)Destroy(capitalGlowMaterial);capitalGlowMaterial=null;
 }
 bool LoadCapitalNear(int detail){
  if(detail<0||detail>=(capitalMobileFull?9:GrandCapitalDetail.Files.Length)||capitalNearFailed[detail]||capitalRoot==null)return false;
  Transform root=null;var nearTimer=System.Diagnostics.Stopwatch.StartNew();
  try{
   GrandCapitalData.Part[] parts;MerchantBakeMapping[] baked=null;
   if(capitalMobileFull&&detail>=6){
    var info=capitalFullManifest.nearGroups[detail-6];
    parts=new GrandCapitalData.Part[info.parts.Length];
    for(int i=0;i<parts.Length;i++)parts[i]=GrandCapitalFullData.LoadPart(info.parts[i]);
    if(detail==6)baked=LoadMerchantBake(parts,info);
   }else{
    var bytes=Resources.Load<TextAsset>("GrandCapital/"+GrandCapitalDetail.Files[detail]);
    if(bytes==null)throw new InvalidOperationException("near resource missing");
    parts=GrandCapitalData.ParseNear(bytes.bytes,detail);Resources.UnloadAsset(bytes);
   }
   long decoded=nearTimer.ElapsedMilliseconds;
   root=Node("Capital close detail "+detail,capitalRoot,V.zero);root.gameObject.SetActive(false);
   if(!capitalMobileFull&&(detail==1||detail==3)){
    var shader=Resources.Load<Shader>("ImpactSpark");
    if(shader!=null&&shader.isSupported)capitalGlowMaterial=new Material(shader);
    else Debug.LogWarning("CAPITAL_LANDMARK_FX_UNAVAILABLE");
   }
   for(int i=0;i<parts.Length;i++){
    bool effect=(detail==1&&i==7)||(detail==3&&i==6);
    // Preserve the architecture if transparency is unavailable; never show
    // opaque magic ribbons as stone or collide with the absent visual FX.
    if(effect&&(capitalMobileFull||capitalGlowMaterial==null))continue;
    BuildCapitalPart(parts[i],root,effect?capitalGlowMaterial:baked!=null?capitalMerchantBakedMaterial:detail==6&&capitalMerchantMaterial!=null?capitalMerchantMaterial:capitalMaterial,capitalNearMeshes,baked==null?null:baked[i]);
   }
   capitalNearIndex=detail;capitalNearRoot=root;SetCapitalFarVisible(detail,false);root.gameObject.SetActive(true);
   Debug.Log("CAPITAL_NEAR_READY "+detail+" "+capitalNearMeshes.Count);
   Debug.Log(System.FormattableString.Invariant($"CAPITAL_NEAR_CPU detail={detail} decode={decoded} instantiate={nearTimer.ElapsedMilliseconds-decoded} t={Time.realtimeSinceStartup:F3}"));return true;
  }catch(Exception e){
   if(root!=null)Destroy(root.gameObject);
   foreach(var m in capitalNearMeshes)if(m!=null)Destroy(m);
   capitalNearMeshes.Clear();ReleaseMerchantBake();if(capitalGlowMaterial!=null)Destroy(capitalGlowMaterial);capitalGlowMaterial=null;
   capitalNearFailed[detail]=true;Debug.LogWarning("CAPITAL_NEAR_FAILED "+detail+" "+e.Message);return false;
  }
 }
 static readonly float[] fullDetailX={0,68,-80,-105,0,-84,-59,85,104};
 static readonly float[] fullDetailZ={-78,0,-101,0,99,91,14,96,-28};
 static readonly float[] fullDetailRadius={36,34,34,32,0,35,30,38,29};
 int SelectMobileCityDetail(float x,float z,int current){
  int best=-1;float distance=float.MaxValue;
  for(int i=0;i<9;i++){
   if(i==4||capitalNearFailed[i])continue;
   float d=Sqrt((x-fullDetailX[i])*(x-fullDetailX[i])+(z-fullDetailZ[i])*(z-fullDetailZ[i]));
   if(d<fullDetailRadius[i]&&d<distance){distance=d;best=i;}
  }
  if(current>=0&&current<9&&current!=4&&!capitalNearFailed[current]){
   float d=Sqrt((x-fullDetailX[current])*(x-fullDetailX[current])+(z-fullDetailZ[current])*(z-fullDetailZ[current]));
   if(d<=fullDetailRadius[current]+7&&(best<0||d<=distance+5))return current;
  }
  return best;
 }
 void CapitalUpdateNear(){
  if(capitalFullActive&&!capitalMobileFull)return;
  var p=hero.position-CapitalOrigin;int want=capitalMobileFull?SelectMobileCityDetail(p.x,p.z,capitalNearIndex):GrandCapitalDetail.Select(p.x,p.z,capitalNearIndex);
  if(want>=0&&capitalNearFailed[want])want=-1;
  if(want==capitalNearIndex)return;
  ReleaseCapitalNear();
  if(want>=0)LoadCapitalNear(want);
 }
 bool EnterCapital(bool onFoot=false){
  if(capitalActive||InQuarry||hp<=0||roomLayout!=null||visitWait>0||walletOpen||page!=0)return false;
  var entryTimer=System.Diagnostics.Stopwatch.StartNew();
  if(!LoadCapital()){Talk("主城资源异常，请稍后重试");return false;}
  if(!capitalGrid.TryHeight(CapitalArrival.x,CapitalArrival.z,out float y)){Talk("主城入口暂不可用");return false;}
  capitalReturn=hero.position;capitalReturnFacing=hero.rotation;capitalReturnYaw=orbit;
  capitalOldAuto=autoFight;capitalOldFar=cam.farClipPlane;capitalOldNear=cam.nearClipPlane;capitalOldFov=cam.fieldOfView;capitalOldFog=RenderSettings.fogDensity;
  CancelGarden();CancelFishing();if(!onFoot)Halt();pin=null;aboard=false;autoFight=false;inspect=false;
  if(!onFoot)ClearCapitalMotion();
  capitalActive=true;capitalRoot.gameObject.SetActive(true);
  StartCapitalLife();
  if(!onFoot)hero.SetPositionAndRotation(CapitalOrigin+new V(CapitalArrival.x,y,CapitalArrival.z),Quaternion.identity);
  CapitalLifeTick();
  cam.farClipPlane=capitalFullActive?1100:320;cam.nearClipPlane=capitalFullActive?CapitalNearPlane:capitalOldNear;RenderSettings.fogDensity=capitalFullActive?.0019f:.009f;
  long beforeFollow=entryTimer.ElapsedMilliseconds;ApplyCapitalLighting(capitalFullActive);Follow();
  Debug.Log(System.FormattableString.Invariant($"CAPITAL_ENTER_CPU onFoot={onFoot} setup={beforeFollow} lightingFollow={entryTimer.ElapsedMilliseconds-beforeFollow} yaw={orbit:F2} pitch={cameraPitch:F2} fov={cam.fieldOfView:F2} t={Time.realtimeSinceStartup:F3}"));Talk("已抵达主城");return true;
 }
 // Browser shader links complete synchronously on first draw. Warm the exact
 // bridge and city lighting states on a private render target before input,
 // without touching the live camera, progression, or permanent light settings.
 void WarmCapitalRenderAtBoot(){
#if UNITY_WEBGL && !UNITY_EDITOR
  if(!capitalFullActive||capitalRoot==null||capitalActive||InQuarry||cam==null||sun==null)return;
  if(capitalRoot.gameObject.activeSelf)return;
  var timer=System.Diagnostics.Stopwatch.StartNew();
  GameObject obj=null;Camera preview=null;RenderTexture target=null;
  var oldShadow=QualitySettings.shadows;var oldRes=QualitySettings.shadowResolution;
  float oldDist=QualitySettings.shadowDistance;int oldCascades=QualitySettings.shadowCascades;
  var oldSunShadow=sun.shadows;float oldStrength=sun.shadowStrength;
  var restored=new List<(Transform body,V pos,Quaternion rot,bool active)>();
  var oldTarget=RenderTexture.active;
  try{
   obj=new GameObject("Startup capital shader warmup");preview=obj.AddComponent<Camera>();
   preview.CopyFrom(cam);preview.enabled=false;
   target=new RenderTexture(256,144,24,RenderTextureFormat.ARGB32){antiAliasing=Max(1,QualitySettings.antiAliasing),name="Startup capital shader warmup"};
   if(!target.Create())throw new InvalidOperationException("capital warmup target unsupported");
   preview.targetTexture=target;preview.aspect=16f/9f;
   capitalRoot.gameObject.SetActive(true);
   preview.transform.SetPositionAndRotation(new V(25.37f,CapitalOrigin.y+2.51f,-36.02f),Quaternion.Euler(15.36f,0,0));
   preview.Render();
   long bridge=timer.ElapsedMilliseconds;
   // Match EnterCapital lighting's shader/shadow variant but keep the
   // scene clock and actual skybox unchanged.
   bool shadow=tier>0;
   QualitySettings.shadows=shadow?(tier==2?ShadowQuality.All:ShadowQuality.HardOnly):ShadowQuality.Disable;
   QualitySettings.shadowResolution=shadow&&tier==2?ShadowResolution.High:ShadowResolution.Medium;
   QualitySettings.shadowDistance=shadow?(tier==2?52:36):22;
   QualitySettings.shadowCascades=shadow&&tier==2?2:0;
   sun.shadows=shadow?(tier==2?LightShadows.Soft:LightShadows.Hard):LightShadows.None;sun.shadowStrength=.80f;
   preview.farClipPlane=1100;preview.nearClipPlane=CapitalNearPlane;
   // Draw actual nearby resident materials and skinning variants once.
   foreach(var person in capitalPeople){
    var post=person.post;var body=person.actor.body;
    if(body==null||!capitalGrid.TryHeight(post.X,post.Z,out float h))continue;
    V local=new V(post.X,h,post.Z);
    if(Flat(local-new V(0,0,-121)).sqrMagnitude>40*40)continue;
    restored.Add((body,body.position,body.rotation,body.gameObject.activeSelf));
    body.SetPositionAndRotation(CapitalOrigin+local,Quaternion.identity);body.gameObject.SetActive(true);
   }
   preview.transform.SetPositionAndRotation(new V(TurnX+.37f,CapitalOrigin.y+2.51f,SouthRoad+7-5.02f),Quaternion.Euler(15.36f,0,0));
   preview.Render();
   Debug.Log(System.FormattableString.Invariant($"CAPITAL_RENDER_PREWARM_PASS bridge={bridge} city={timer.ElapsedMilliseconds-bridge} tier={tier} residents={restored.Count}"));
  }catch(Exception e){Debug.LogWarning("CAPITAL_RENDER_PREWARM_FALLBACK "+e.GetType().Name+" "+e.Message);}
  finally{
   foreach(var x in restored){x.body.gameObject.SetActive(false);x.body.SetPositionAndRotation(x.pos,x.rot);x.body.gameObject.SetActive(x.active);}
   capitalRoot.gameObject.SetActive(false);
   QualitySettings.shadows=oldShadow;QualitySettings.shadowResolution=oldRes;QualitySettings.shadowDistance=oldDist;QualitySettings.shadowCascades=oldCascades;sun.shadows=oldSunShadow;sun.shadowStrength=oldStrength;
   if(preview!=null)preview.targetTexture=null;
   RenderTexture.active=oldTarget;if(target!=null){target.Release();Destroy(target);}if(obj!=null)Destroy(obj);
  }
#endif
 }
 void ClearCapitalMotion(){
  lift=0;velocity=V.zero;rollRequest=jumpRequest=attackRequest=0;chain=impacts=0;stance=0;rollRecovery=0;freeze=0;drag=false;stick=Vector2.zero;
  attackFinger=moveFinger=hotbarFinger=lookFinger=-1;
  ResetTideSkill(true);ResetGaleSkill(true);Play(Act.Idle,.06f);Sample(0,1);
 }
 bool LeaveCapital(bool onFoot=false){
  if(!CapitalExploring)return false;
  if(!onFoot){
   ClearCapitalMotion();
   hero.SetPositionAndRotation(capitalReturn,capitalReturnFacing);
  }
  capitalActive=false;autoFight=capitalOldAuto;
  cam.farClipPlane=capitalOldFar;cam.nearClipPlane=capitalOldNear;RenderSettings.fogDensity=capitalOldFog;
  capitalServiceGuide=null;capitalGuideName=null;
  if(onFoot){
   foreach(var resident in capitalPeople)resident.actor.body.gameObject.SetActive(false);
  }else{
   ReleaseCapitalLife();ReleaseCapitalNear();ReleaseCityView();
  }
  page=0;
  ApplyCapitalLighting(false);Follow();
  Debug.Log(System.FormattableString.Invariant($"CAPITAL_EXIT_VIEW onFoot={onFoot} yaw={orbit:F2} pitch={cameraPitch:F2} fov={cam.fieldOfView:F2} t={Time.realtimeSinceStartup:F3}"));if(!onFoot)Talk("已返回白帆码头");return true;
 }
 void ReleaseCityView(){
  if(capitalRoot!=null){capitalRoot.gameObject.SetActive(false);Destroy(capitalRoot.gameObject);}
  foreach(var m in capitalMeshes)if(m!=null)Destroy(m);
  capitalMeshes.Clear();capitalFarObjects.Clear();ReleaseCapitalFullMaterials();if(capitalMaterial!=null)Destroy(capitalMaterial);capitalMaterial=null;capitalRoot=null;capitalGrid=null;
 }
 void CapitalMineVisibility(bool insideMine){
  if(!capitalActive||capitalRoot==null)return;
  capitalRoot.gameObject.SetActive(!insideMine);
  cam.farClipPlane=insideMine?capitalOldFar:(capitalFullActive?1100:320);cam.nearClipPlane=insideMine||!capitalFullActive?capitalOldNear:CapitalNearPlane;
  RenderSettings.fogDensity=insideMine?capitalOldFog:(capitalFullActive?.0019f:.009f);
  ApplyCapitalLighting(!insideMine&&capitalFullActive);
 }
 bool CapitalNear(V point,float radius){
  V local=hero.position-CapitalOrigin-point;local.y=0;
  return local.sqrMagnitude<=radius*radius;
 }
 bool CapitalEnterMine(){
  if(!CapitalExploring||!CapitalNear(CapitalMineDoor,5.5f)||!CanEnterQuarry||hp<=0)return false;
  ClearCapitalMotion();trial=0;EnterQuarry();return InQuarry;
 }
 void CapitalTravel(V delta){
  var p=hero.position-CapitalOrigin;float x=p.x,z=p.z;
  if(capitalGrid==null||!capitalGrid.TryHeight(x,z,out float h))return;
  capitalGrid.Move(ref x,ref z,delta.x,delta.z,out h);
  hero.position=CapitalOrigin+new V(x,h+lift,z);
 }
 string CapitalDistrict(){
  float z=hero.position.z-CapitalOrigin.z;
  return z< -62?"主城 · 下城":z<40?"主城 · 广场":"主城 · 上城";
 }
 void CapitalCamera(V p){
  CapitalUpdateNear();
  V focus=p+V.up*1.13f;
  V localOffset=CameraOrbitOffset(new V(.37f,1.38f,-5.02f));V offset=View*localOffset;float factor=1;
  // Keep the lens out of the conservatively blocked ground envelopes.
  // The player remains visible beside a building or on a narrow stair.
  for(float f=.24f;f<=1;f+=.08f){
   V q=focus+offset*f-CapitalOrigin;
   if(p.z<SouthRoad+6&&q.z< -128.5f)continue;
   if(p.z<SouthRoad+2&&Abs(p.x-TurnX)<2.2f)continue;
   if(capitalGrid==null||!capitalGrid.TryHeight(q.x,q.z,out float y)||y>q.y-.3f){factor=Max(.24f,f-.10f);break;}
  }
  cam.transform.position=focus+offset*factor+V.up*(1-factor)*.8f;
  cam.transform.rotation=View*Quaternion.Euler(Atan2(offset.y*factor+.8f*(1-factor),CameraBackDistance(localOffset)*factor)*Rad2Deg-1.4f,0,0);
  if(shade!=null&&shade.Length>0){
   for(int i=1;i<shade.Length;i++)shade[i].gameObject.SetActive(false);
   for(int i=0;i<bands.Length;i++)if(bands[i]!=null)bands[i].enabled=false;
   V local=hero.position-CapitalOrigin;
   if(capitalGrid.TryHeight(local.x,local.z,out float ground)){
    shade[0].gameObject.SetActive(true);
    shade[0].SetPositionAndRotation(CapitalOrigin+new V(local.x,ground+.045f,local.z),Quaternion.identity);
    float r=.52f*Clamp(1-lift*.43f,.24f,1);
    shade[0].localScale=new V(r,1,r*.82f);
   }
  }
 }
 void CapitalHUD(){
  float w=W,h=Ht;
  CompassHUD();if(inspect||page!=0)return;
  DrawHotbar();
  Paint(Trim.Quest,new Rect(2,189,346,100));
  Text(CapitalDistrict(),67,219,24,cream,false,224);
  Text("金币 "+Coins(state.cash)+"  ·  生命 "+hp+"/100",30,252,18,cream,false,246);
  if(ReliefNotice())return;
  CapitalServiceGuideHUD();
  Vector2 center=drag?new Vector2(Clamp((anchor.x-padL)/scale,70,w-70),Clamp(h-(anchor.y-padB)/scale,70,h-70)):new Vector2(128,h-117);
  DrawTouchJoystick(center,96,stick,drag);
  if(Circle(w-rollPos.x,h-rollPos.y,66,TouchRoll,false,cool))RequestRoll(.25f);
  if(Circle(w-jumpPos.x,h-jumpPos.y,66,TouchJump))RequestJump(.28f);
  if(Circle(w-attackPos.x,h-attackPos.y,92,TouchAttack,touchHeld))Strike();
  if(CapitalNear(CapitalArrival,19)){
   Box(new Rect(w/2-194,155,388,46),night,22);
   Text("向南过桥 · 返回白帆码头",w/2-194,178,21,cream,true,388);
   CapitalNearbyInteraction();
  }else if(CapitalNear(CapitalMineDoor,5.5f)){
   if(Btn(w/2-145,h-208,290,56,CanEnterQuarry?"进入矿洞":"下一轮 "+Seconds(life.quarryReady)+" 秒",true)&&CanEnterQuarry)CapitalEnterMine();
  }else CapitalNearbyInteraction();
 }
}
