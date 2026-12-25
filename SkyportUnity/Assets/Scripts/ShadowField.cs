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
   foreach(var b in blocks)if(b.transform!=roomRoof)cb.DrawRenderer(b,stamp,0,0);
   cb.DrawRenderer(buildings,stamp,0,0);
   cb.DrawRenderer(crowns,cutout,0,0);
   Graphics.ExecuteCommandBuffer(cb);
  }
  Shader.SetGlobalTexture("_Hills",fixedField);
 }
 void LateUpdate(){
  if(moving==null)return;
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
  foreach(var npc in people)if((npc.body.position-p).sqrMagnitude<size*size*.43f) moving.DrawRenderer(npc.skin,stamp,0,0);
  foreach(var m in mobs)if(m.down<=0&&(m.obj.position-p).sqrMagnitude<size*size*.43f) moving.DrawRenderer(m.surface,stamp,0,0);
  moving.SetGlobalTexture("_Actors",movingField);
  moving.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
 }
 void ReleaseFields(){
  if(moving==null)return;
  if(cam)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,moving);
  moving.Release();fixedField.Release();movingField.Release();
  Destroy(fixedField);Destroy(movingField);Destroy(stamp);Destroy(cutout);
 }
 void AdjustPixels(){
 #if UNITY_WEBGL && !UNITY_EDITOR
  CapitalEdgeMeter();
  if(tier!=0||Time.time<5||page!=0||!Application.isFocused)return;
  slow=fps<51?slow+1:0;
  fast=fps>=59?fast+1:0;
  if(slow>=3&&pixelBudget>720){pixelBudget-=60;slow=0;MioResolution(pixelBudget);}
  if(fast>=16&&pixelBudget<840){pixelBudget+=60;fast=0;MioResolution(pixelBudget);}
 #endif
 }
}
