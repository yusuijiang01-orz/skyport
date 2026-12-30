using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
public partial class Pass{
 Renderer buildings, crowns, playerSkin, sword;
 Material stamp, cutout;
 RenderTexture fixedField, movingField;
 CommandBuffer moving;
 Vector4 slope;
 int pixelBudget=840, slow,fast;
 static RenderTexture Field(int w,int h){
  var fmt=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8)?RenderTextureFormat.R8:RenderTextureFormat.ARGB32;
  var rt=new RenderTexture(w,h,0,fmt,RenderTextureReadWrite.Linear){
   wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point,antiAliasing=1};
  rt.Create();return rt;
 }
 void CreateSunMaps(){
  var ray=sun.transform.forward;
  slope=new Vector4(-ray.x/ray.y,-ray.z/ray.y,0,0);
  Shader.SetGlobalVector("_SunOffset",slope);
  stamp=new Material(Resources.Load<Shader>("SunStamp"));
  cutout=new Material(stamp);cutout.mainTexture=tree.mainTexture;
  fixedField=Field(1536,2048);
  movingField=Field(256,256);
  playerSkin=hero.GetComponentInChildren<SkinnedMeshRenderer>();
  sword=blade.GetComponent<Renderer>();
  moving=new CommandBuffer{name="Mio and nearby creatures"};
  cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,moving);
  BakeSun();
 }
 // Orthographic projection along sunlight. Max blending stores the highest
 // occluder along each ray. The fixed map is independent of the camera.
 void BakeSun(){
  if(!fixedField.IsCreated())fixedField.Create();
  var field=new Vector4(0,-4,1f/64,1f/128);
  Shader.SetGlobalVector("_HillsRect",field);
  using(var cb=new CommandBuffer()){
   cb.SetRenderTarget(fixedField);
   cb.ClearRenderTarget(false,true,Color.clear);
   cb.SetGlobalVector("_CastRect",field);
   foreach(var b in blocks)if(b&&b.transform!=roomRoof){var f=b.GetComponent<MeshFilter>();int count=f&&f.sharedMesh?f.sharedMesh.subMeshCount:1;for(int sub=0;sub<count;sub++)cb.DrawRenderer(b,stamp,sub,0);}
   cb.DrawRenderer(buildings,stamp,0,0);
   cb.DrawRenderer(crowns,cutout,0,0);
   Graphics.ExecuteCommandBuffer(cb);
  }
  Shader.SetGlobalTexture("_Hills",fixedField);
 }
 void LateUpdate(){
  if(moving==null)return;
  LightScenery();
  // Track the actual sun/moon with a bounded projection near the horizon.
  // Refresh the large static atlas only when its projected movement is visible.
  if(!InQuarry&&!CapitalExploring&&WorldSkyActive){
   V ray=sun.transform.forward;
   float vertical=Mathf.Max(.41f,-ray.y);
   var next=new Vector4(ray.x/vertical,ray.z/vertical,0,0);
   if((slope-next).sqrMagnitude>(tier==2?.00065f:.0064f)){
    slope=next;Shader.SetGlobalVector("_SunOffset",slope);BakeSun();
   }
  }
  if(!fixedField.IsCreated())BakeSun();
  if(!movingField.IsCreated())movingField.Create();
  V p=hero.position;
  float size=tier==0?8:12;
  float snap=movingField.width/size;
  var rect=new Vector4(Mathf.Round((p.x+slope.x*p.y)*snap)/snap,Mathf.Round((p.z+slope.y*p.y)*snap)/snap,1/size,1/size);
  moving.Clear();
  moving.SetRenderTarget(movingField);
  moving.ClearRenderTarget(false,true,Color.clear);
  moving.SetGlobalVector("_CastRect",rect);
  moving.SetGlobalVector("_NearRect",rect);
  moving.DrawRenderer(playerSkin,stamp,0,0);
  moving.DrawRenderer(playerSkin,stamp,1,0);
  if(sword!=null&&sword.gameObject.activeSelf)moving.DrawRenderer(sword,stamp,0,0);
  if(iaiSayaRenderer&&iaiSaya.gameObject.activeInHierarchy)moving.DrawRenderer(iaiSayaRenderer,stamp,0,0);
  foreach(var npc in people){
   if(!npc.body.gameObject.activeInHierarchy||(npc.body.position-p).sqrMagnitude>=size*size*.43f)continue;
   if(npc.imported==null){moving.DrawRenderer(npc.skin,stamp,0,0);continue;}
   // The first FBX renderer may only contain eyebrows. Stamp the nearby
   // body, clothing and hair without drawing separate tiny facial features.
   foreach(var part in npc.casters){
    if(!part.enabled||!part.gameObject.activeInHierarchy)continue;
    for(int sub=0;sub<part.sharedMesh.subMeshCount;sub++)moving.DrawRenderer(part,stamp,sub,0);
   }
  }
  if(prologueCreditorRoot){
   foreach(var rig in dockActors)if(rig?.casters!=null)
    foreach(var part in rig.casters)if(part&&part.enabled&&part.sharedMesh)
     for(int sub=0;sub<part.sharedMesh.subMeshCount;sub++)moving.DrawRenderer(part,stamp,sub,0);
  }
  foreach(var m in mobs)if(m.down<=0&&(m.obj.position-p).sqrMagnitude<size*size*.43f) moving.DrawRenderer(m.surface,stamp,0,0);
  moving.SetGlobalTexture("_Actors",movingField);
  moving.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
  MineHeroVisibility();
 }
 CommandBuffer mineHeroReveal;
 Material mineHeroRevealMaterial;
 void MineHeroVisibility(){
  // Only the final chamber needs this pass, and only when the crystal
  // beast is close enough to cover the avatar. No other scenes pay for it.
  bool nearby=false;
  if(naturalMine&&QuarryDuel&&quarryEnemies!=null&&hp>0)
   foreach(var m in quarryEnemies)if(m!=null&&m.hp>0&&m.maxHp>5&&V.Distance(m.center,hero.position)<3.1f){nearby=true;break;}
  if(mineHeroReveal!=null)mineHeroReveal.Clear();
  if(!nearby||!playerSkin||!playerSkin.enabled||!cam)return;
  if(mineHeroReveal==null){
   var shader=Resources.Load<Shader>("NaturalMine/HeroOcclusion");
   if(!shader||!shader.isSupported)return;
   mineHeroRevealMaterial=new Material(shader);
   mineHeroReveal=new CommandBuffer{name="Close guardian player readability"};
   cam.AddCommandBuffer(CameraEvent.AfterForwardOpaque,mineHeroReveal);
  }
  // Same player rig as the existing shadow stamp; no duplicate animation.
  var mf=playerSkin as SkinnedMeshRenderer;
  int count=mf&&mf.sharedMesh?mf.sharedMesh.subMeshCount:1;
  for(int i=0;i<count;i++)mineHeroReveal.DrawRenderer(playerSkin,mineHeroRevealMaterial,i,0);
  for(int i=0;i<count;i++)mineHeroReveal.DrawRenderer(playerSkin,mineHeroRevealMaterial,i,1);
 }

 // The canopy already occludes the direct sun. Keep a soft foot contact
 // in shade too, with one shared two-triangle patch for these three actors.
 Mesh harborFootMesh;
 Material harborFootMaterial;
 void HarborFootShade(Transform actor){
  if(!harborFootMaterial){
   var shader=Resources.Load<Shader>("NaturalMine/ContactOcclusion");
   if(!shader||!shader.isSupported)return;
   harborFootMaterial=new Material(shader);
   var tint=new Color32(0,0,0,118);
   harborFootMesh=new Mesh{name="Harbor foot contact",
    vertices=new[]{new V(-.5f,.008f,-.55f),new V(.5f,.008f,-.55f),new V(.5f,.008f,.55f),new V(-.5f,.008f,.55f)},
    uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},
    colors32=new[]{tint,tint,tint,tint},triangles=new[]{0,2,1,0,3,2}};
  }
  var patch=Form.Node("Foot contact",actor,V.zero);
  patch.localScale=V.one/actor.localScale.x;
  patch.gameObject.AddComponent<MeshFilter>().sharedMesh=harborFootMesh;
  var surface=patch.gameObject.AddComponent<MeshRenderer>();
  surface.sharedMaterial=harborFootMaterial;
  surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;
 }
 void ReleaseFields(){
  if(mineHeroReveal!=null){
   if(cam)cam.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque,mineHeroReveal);
   mineHeroReveal.Release();mineHeroReveal=null;
  }
  if(mineHeroRevealMaterial)Destroy(mineHeroRevealMaterial);
  if(harborFootMesh)Destroy(harborFootMesh);
  if(harborFootMaterial)Destroy(harborFootMaterial);
  if(moving==null)return;
  if(cam)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,moving);
  moving.Release();fixedField.Release();movingField.Release();
  Destroy(fixedField);Destroy(movingField);Destroy(stamp);Destroy(cutout);
 }
 void AdjustPixels(){
 #if UNITY_WEBGL && !UNITY_EDITOR
  EdgeMeter();
  if(tier!=0||Time.time<5||page!=0||!Application.isFocused)return;
  slow=fps<51?slow+1:0;
  fast=fps>=59?fast+1:0;
  if(slow>=3&&pixelBudget>720){pixelBudget-=60;slow=0;MioResolution(pixelBudget);}
  if(fast>=16&&pixelBudget<840){pixelBudget+=60;fast=0;MioResolution(pixelBudget);}
 #endif
 }
}
