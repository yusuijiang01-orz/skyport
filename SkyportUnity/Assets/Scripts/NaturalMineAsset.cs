using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;
using V4=UnityEngine.Vector4;

// Native resource loader: independent of FBX and optional glTF packages.
// Source geometry is converted offline into immutable binary mesh and terrain assets.
public partial class Pass {
 bool naturalMine;
 NaturalMineNav naturalNav;
 bool mineBackdropActive;Color minePreviousBackground;
 readonly List<Material> naturalMineMaterials=new();
 static string MineString(BinaryReader r){
  int n=r.ReadUInt16();if(n>512)throw new InvalidDataException("mesh string");
  return Encoding.UTF8.GetString(r.ReadBytes(n));
 }
 // Submit the exact mine shader pass to a private target, without depending
 // on scene-camera culling. This is only a GPU warmup, not a gameplay load.
 readonly List<Material> mineWarmPasses=new();
 void WarmMineDrawPasses(){
#if UNITY_WEBGL && !UNITY_EDITOR
  if(cam==null||InQuarry||mineWarmPasses.Count!=0)return;
  var timer=System.Diagnostics.Stopwatch.StartNew();
  RenderTexture target=null;Mesh sample=null;UnityEngine.Rendering.CommandBuffer commands=null;
  var previous=RenderTexture.active;
  try{
   target=new RenderTexture(96,96,24,RenderTextureFormat.ARGB32){name="Mine shader pass warmup"};
   if(!target.Create())throw new InvalidOperationException("mine warmup target");
   sample=new Mesh{name="Mine shader warmup mesh"};
   sample.vertices=new[]{new V(-.8f,-.8f,0),new V(-.8f,.8f,0),new V(.8f,.8f,0),new V(.8f,-.8f,0)};
   sample.normals=new[]{V.back,V.back,V.back,V.back};
   sample.tangents=new[]{new V4(1,0,0,1),new V4(1,0,0,1),new V4(1,0,0,1),new V4(1,0,0,1)};
   sample.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
   sample.colors=new[]{Color.white,Color.white,Color.white,Color.white};
   sample.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};sample.RecalculateBounds();
   commands=new UnityEngine.Rendering.CommandBuffer{name="Mine shader pass warmup"};
   commands.SetRenderTarget(target);
   commands.ClearRenderTarget(true,true,Color.black);
   var view=Matrix4x4.Translate(new V(0,0,-2));
   var projection=GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-1,1,-1,1,.1f,8),true);
   commands.SetViewProjectionMatrices(view,projection);
   foreach(string name in new[]{"NaturalMine/NaturalMineLit","MineBosses/MineBossLit","NaturalMine/GrottoLit","NaturalMine/GrottoAir"}){
    var shader=Resources.Load<Shader>(name);
    if(shader==null||!shader.isSupported)throw new InvalidOperationException(name);
    var mat=new Material(shader);mineWarmPasses.Add(mat);
    commands.DrawMesh(sample,Matrix4x4.identity,mat,0,0);
   }
   Graphics.ExecuteCommandBuffer(commands);
   Debug.Log("MINE_DRAW_WARM_SUBMITTED count="+mineWarmPasses.Count+" ms="+timer.ElapsedMilliseconds);
  }catch(Exception e){
   Debug.LogWarning("MINE_DRAW_WARM_FALLBACK "+e.GetType().Name+" "+e.Message);
   foreach(var mat in mineWarmPasses)if(mat!=null)Destroy(mat);mineWarmPasses.Clear();
  }finally{
   if(commands!=null)commands.Release();
   RenderTexture.active=previous;
   if(target!=null){target.Release();Destroy(target);}
   if(sample!=null)Destroy(sample);
  }
#endif
 }
 bool TryBuildNaturalMine(){
  var raw=Resources.Load<TextAsset>("NaturalMine/mine-mesh");
  var nav=Resources.Load<TextAsset>("NaturalMine/mine-nav");
  var shader=Resources.Load<Shader>("NaturalMine/NaturalMineLit");
  if(raw==null||nav==null||shader==null||!shader.isSupported){Debug.LogWarning("Natural mine resource or shader unavailable; use existing route");return false;}
  Transform model=null;
  try{
   var map=NaturalMineNav.Parse(nav.bytes);
   model=Node("Natural Mine · native asset",mineRouteRoot,V.zero);
   LoadNaturalMineMesh(raw,model,shader);
   naturalNav=map;naturalMine=true;
   BuildMineRockEnclosure(model,shader,map);
   var siding=LoadNaturalMineProp("siding",model);
   if(siding!=null){
    var lamp=siding.TransformPoint(new V(-3.329f,1.160f,-9.116f));
    foreach(var material in naturalMineMaterials)
     material.SetVector("_WagonLamp",new V4(lamp.x,lamp.y,lamp.z,1));
   }
   return true;
  }catch(Exception e){
   Debug.LogWarning("Natural mine unavailable; use existing route: "+e.Message);
   if(model!=null)DestroyMineObject(model);
   ReleaseNaturalMineMaterials();naturalMine=false;naturalNav=null;return false;
  }
 }
 // Shared native static mesh reader: the authored terrain and the small removable
 // props use the same bounded, texture-aware format, with individually owned meshes.
 void LoadNaturalMineMesh(TextAsset raw,Transform model,Shader shader){
   using var r=new BinaryReader(new MemoryStream(raw.bytes,false));
   if(r.ReadUInt32()!=0x314d4b53)throw new InvalidDataException("SKM1");
   int count=r.ReadInt32();if(count<1||count>64)throw new InvalidDataException("mesh group count");
   for(int j=0;j<count;j++){
    string name=MineString(r),texture=MineString(r);
    Color tintColor=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
    Color emission=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
    int nv=r.ReadInt32(),ni=r.ReadInt32();
    if(nv<3||nv>250000||ni<3||ni>750000||ni%3!=0)throw new InvalidDataException("mesh dimensions");
    var verts=new V[nv];var normals=new V[nv];var uv=new Vector2[nv];var baked=new Color[nv];
    for(int i=0;i<nv;i++){
     verts[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     normals[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
     baked[i]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
     // Keep the crystal light readable without turning the entire rock surface
     // into saturated cobalt. Retain the authored local irradiance and shadows.
     if(texture=="slate"){float l=baked[i].r*.26f+baked[i].g*.48f+baked[i].b*.26f;baked[i]=Color.Lerp(baked[i],new Color(l,l,l,1),.38f)*.91f;}
    }
    // Soil has split vertices per triangle. Average only coincident normals
    // before tangent generation so wet highlights cross the original seams.
    if(texture=="earth"){
     var sum=new Dictionary<V,V>();
     for(int i=0;i<nv;i++){
      sum.TryGetValue(verts[i],out var previous);
      sum[verts[i]]=previous+normals[i];
     }
     for(int i=0;i<nv;i++){
      V smooth=sum[verts[i]];
      if(smooth.sqrMagnitude>.001f)normals[i]=smooth.normalized;
     }
    }
    var indices=new int[ni];for(int i=0;i<ni;i++){
     int at=r.ReadInt32();if(at<0||at>=nv)throw new InvalidDataException("mesh index");indices[i]=at;
    }
    var t=Node(name,model,V.zero);var filter=t.gameObject.AddComponent<MeshFilter>();
    var mesh=new Mesh{name=name,indexFormat=nv>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
    mesh.vertices=verts;mesh.normals=normals;mesh.uv=uv;mesh.colors=baked;mesh.triangles=indices;mesh.RecalculateBounds();
    filter.sharedMesh=mesh;
    var mat=new Material(shader);naturalMineMaterials.Add(mat);
    mat.SetColor("_Tint",tintColor);mat.SetColor("_EmissionTint",emission);
    if(name=="Rail_worn"||name=="Iron_oxidized"||texture=="iron")mat.SetFloat("_MetalMode",1);
    mat.SetFloat("_CrystalMode",name.StartsWith("Crystal_cyan_facet_",StringComparison.Ordinal)?1:name.StartsWith("Crystal_amber_facet_",StringComparison.Ordinal)?2:0);
    if(!string.IsNullOrEmpty(texture)){
     var refined=texture=="slate"?Resources.Load<Texture2D>("NaturalMine/slate-detail-base"):texture=="earth"?Resources.Load<Texture2D>("NaturalMine/earth-detail-base"):null;
     var tex=refined!=null?refined:Resources.Load<Texture2D>("NaturalMine/"+texture+"-base");
     if(tex==null)throw new InvalidDataException("mine texture missing: "+texture);
     mat.mainTexture=tex;
     if(refined!=null){
      var relief=Resources.Load<Texture2D>("NaturalMine/"+texture+"-relief");
      if(relief!=null){
       mesh.RecalculateTangents();
       mat.SetTexture("_Relief",relief);
       mat.SetFloat("_ReliefScale",texture=="earth" ? .42f : .86f);
      }
     }
     if(texture=="earth"&&refined!=null)mat.SetFloat("_GroundMode",1);
    }
    var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   }
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("trailing mesh bytes");
 }
 Transform LoadNaturalMineProp(string resource,Transform parent){
  if(!naturalMine)return null;
  var raw=Resources.Load<TextAsset>("NaturalMine/"+resource+"-prop");
  var shader=Resources.Load<Shader>("NaturalMine/NaturalMineLit");
  if(raw==null||shader==null||!shader.isSupported)return null;
  var root=Node("Native mine "+resource,parent,V.zero);int old=naturalMineMaterials.Count;
  try{LoadNaturalMineMesh(raw,root,shader);return root;}
  catch(Exception e){Debug.LogWarning("Mine prop unavailable: "+resource+" "+e.Message);DestroyMineObject(root);
   for(int i=naturalMineMaterials.Count-1;i>=old;i--){Destroy(naturalMineMaterials[i]);naturalMineMaterials.RemoveAt(i);}return null;}
 }
 // Two bounded warm pools from the emissive glass fitted to the breakable
 // timber posts. No realtime shadow maps or lights; the same existing shader
 // receives a small surface-normal aware contribution and it stops on break.
 void UpdateMineSupportLighting(){
  V4 Lamp(int i){
   if(!naturalMine||quarryStage!=3||nodes==null||nodes.Length<=i||nodes[i]==null||!nodes[i].gameObject.activeSelf||!nodes[i].name.StartsWith("Native mine support"))return V4.zero;
   var p=nodes[i].position+V.up*1.86f;return new V4(p.x,p.y,p.z,1);
  }
  var a=Lamp(0);var b=Lamp(1);
  foreach(var m in naturalMineMaterials){if(m==null)continue;m.SetVector("_MineLampA",a);m.SetVector("_MineLampB",b);}
 }
 // The authored cave is open at its far mesh boundaries. From normal low
 // camera angles the old camera-attached mountain wallpaper leaked through
 // as daylight. Extend the same textured slate behind the playable boundary;
 // these irregular surfaces never enter the navigation grid.
 void BuildMineRockEnclosure(Transform parent,Shader shader,NaturalMineNav map){
  var material=new Material(shader);naturalMineMaterials.Add(material);material.mainTexture=Resources.Load<Texture2D>("NaturalMine/slate-detail-base")??Resources.Load<Texture2D>("NaturalMine/slate-base");
  material.SetColor("_Tint",new Color(.68f,.74f,.85f));material.SetColor("_EmissionTint",Color.black);
  float xmin=map.X0-1.45f,xmax=map.X0+(map.Width-1)*map.Pitch+1.45f,zmin=map.Z0-1.45f,zmax=map.Z0+(map.Depth-1)*map.Pitch+1.45f;
  var verts=new List<V>();var uv=new List<Vector2>();var colors=new List<Color>();var ids=new List<int>();
  void Panel(V a,V b,V outward,int seed){
   const int cols=24,rows=12;int offset=verts.Count;
   for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
    float u=i/(float)cols,v=j/(float)rows;float k=Mathf.Sin((i+seed)*12.71f+j*18.97f),l=Mathf.Cos((i-seed)*9.43f-j*6.28f);
    float strata=.68f+.64f*Mathf.Sin(u*Mathf.PI*5+v*Mathf.PI*1.3f)*Mathf.Sin(u*Mathf.PI*5+v*Mathf.PI*1.3f);
    var p=V.Lerp(a,b,u)+V.up*(-1.3f+12.7f*v)+outward*(strata+.18f*k+.22f*l);
    verts.Add(p);uv.Add(new Vector2(V.Distance(a,b)*u*.21f,3.1f*v));float c=.38f+.20f*(k*.5f+.5f)+.14f*(l*.5f+.5f);colors.Add(new Color(c*.78f,c*.91f,c));
   }
   for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
    int x=offset+j*(cols+1)+i,y=x+cols+1;
    ids.Add(x);ids.Add(y);ids.Add(x+1);ids.Add(x+1);ids.Add(y);ids.Add(y+1);
   }
  }
  Panel(new V(xmin,0,zmax),new V(xmax,0,zmax),V.forward,71);Panel(new V(xmax,0,zmin),new V(xmin,0,zmin),V.back,11);
  Panel(new V(xmin,0,zmin),new V(xmin,0,zmax),V.left,37);Panel(new V(xmax,0,zmax),new V(xmax,0,zmin),V.right,23);
  var t=Node("Deep slate · cave boundary",parent,V.zero);var mesh=new Mesh{name="Deep slate cave boundary"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(ids,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
 }
 void SetMineBackdrop(bool inside){
  if(inside){
   if(!mineBackdropActive){minePreviousBackground=cam.backgroundColor;mineBackdropActive=true;}
   SetCapitalSky(false);
   if(legacyCloudline!=null)legacyCloudline.enabled=false;
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.043f,.068f,1);
  }else if(mineBackdropActive){
   mineBackdropActive=false;cam.backgroundColor=minePreviousBackground;
   SetCapitalSky(CapitalExploring&&capitalFullActive);
  }
 }
 void ReleaseNaturalMineMaterials(){foreach(var m in naturalMineMaterials)if(m!=null)Destroy(m);naturalMineMaterials.Clear();}
 float MineFloor(float localX,float localZ)=>Below&&localZ>=DeepCourse.Start?DeepCourse.Floor(localZ):OnMineSpan(localX,localZ)?SpanHeight(localX):naturalMine&&naturalNav.TryHeight(localX,localZ,out float y)?y:0;
 float MineGroundWorld(V world)=>MineOrigin.y+MineFloor(world.x-MineOrigin.x,world.z-MineOrigin.z);
 float MineEntryZ=>naturalMine?NaturalMineNav.EntryZ:QuarryRouteRules.EntryZ;
 float MineSecondEntry=>naturalMine?NaturalMineNav.SecondEntry:QuarryRouteRules.SecondEntry;
 float MineThirdEntry=>naturalMine&&naturalNav.LongRoute?DeepCourse.BossEntry:naturalMine?NaturalMineNav.ThirdEntry:QuarryRouteRules.ThirdEntry;
 float MineCacheX=>naturalMine?NaturalMineNav.CacheX:QuarryRouteRules.CacheX;
 float MineCacheZ=>naturalMine?NaturalMineNav.CacheZ:QuarryRouteRules.CacheZ;
 int MineForwardStage(int stage,bool clear,float z)=>naturalMine?NaturalMineNav.ForwardStage(stage,clear,z):QuarryRouteRules.ForwardStage(stage,clear,z);
 V NaturalEncounterPoint(V p){
  if(!naturalMine)return p;
  V local=p-MineOrigin;
  if(naturalNav.Surface(local.x,local.z,.35f))return new V(p.x,MineGroundWorld(p),p.z);
  for(int ring=1;ring<=15;ring++){
   for(int j=0;j<16;j++){
    float a=j*Mathf.PI/8;
    float x=local.x+ring*.20f*Mathf.Cos(a),z=local.z+ring*.20f*Mathf.Sin(a);
    if(naturalNav.Surface(x,z,.35f))return MineOrigin+new V(x,MineFloor(x,z),z);
   }
  }
  return p;
 }
}
