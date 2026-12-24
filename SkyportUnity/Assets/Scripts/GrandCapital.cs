using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// First walkable capital district, assembled from the existing original
// landmark geometry, not a new game or an overwrite of the starter harbor.
// Capital is loaded on demand and does not own currency or quest saves.
public partial class Pass {
 static readonly V CapitalOrigin=new V(820,0,-490);
 static readonly V CapitalArrival=new V(0,0,-112);
 static readonly V CapitalMineDoor=new V(-80,0,-116);
 static readonly V CapitalPortalFront=new V(57.5f,8,0);
 bool capitalActive;
 bool CapitalExploring=>capitalActive&&!InQuarry;
 Transform capitalRoot;
 Material capitalMaterial,capitalGlowMaterial;
 GrandCapitalGrid capitalGrid;
 readonly List<Mesh> capitalMeshes=new(),capitalNearMeshes=new();
 readonly List<GameObject> capitalFarObjects=new();
 readonly bool[] capitalNearFailed=new bool[GrandCapitalDetail.Files.Length];
 Transform capitalNearRoot;
 int capitalNearIndex=-1;
 readonly Mob[] capitalEnemies=System.Array.Empty<Mob>();
 V capitalReturn;
 Quaternion capitalReturnFacing;
 float capitalReturnYaw,capitalOldFar,capitalOldFog;
 bool capitalOldAuto;
 bool LoadCapital(){
  if(capitalRoot!=null&&capitalGrid!=null)return true;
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
 GameObject BuildCapitalPart(GrandCapitalData.Part part,Transform parent,Material material,List<Mesh> owned){
  int count=part.Count;var v=new V[count];var n=new V[count];var c=new Color32[count];
  for(int i=0;i<count;i++){
   int j=i*3,k=i*4;v[i]=new V(part.Positions[j],part.Positions[j+1],part.Positions[j+2]);
   n[i]=new V(part.Normals[j],part.Normals[j+1],part.Normals[j+2]);c[i]=new Color32(part.Colors[k],part.Colors[k+1],part.Colors[k+2],part.Colors[k+3]);
  }
  var mesh=new Mesh{name="Capital native "+owned.Count};owned.Add(mesh);
  mesh.vertices=v;mesh.normals=n;mesh.colors32=c;mesh.uv=new Vector2[count];mesh.triangles=part.Indices;mesh.RecalculateBounds();
  var obj=Node(mesh.name,parent,V.zero);
  obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
  var mr=obj.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=material;
  mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
  mesh.UploadMeshData(true);
  return obj.gameObject;
 }
 void SetCapitalFarVisible(int group,bool enabled){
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
  capitalNearMeshes.Clear();capitalNearRoot=null;capitalNearIndex=-1;
  if(capitalGlowMaterial!=null)Destroy(capitalGlowMaterial);capitalGlowMaterial=null;
 }
 bool LoadCapitalNear(int detail){
  if(detail<0||detail>=GrandCapitalDetail.Files.Length||capitalNearFailed[detail]||capitalRoot==null)return false;
  Transform root=null;
  try{
   var bytes=Resources.Load<TextAsset>("GrandCapital/"+GrandCapitalDetail.Files[detail]);
   if(bytes==null)throw new InvalidOperationException("near resource missing");
   var parts=GrandCapitalData.ParseNear(bytes.bytes,detail);
   root=Node("Capital close detail "+detail,capitalRoot,V.zero);root.gameObject.SetActive(false);
   if(detail==1||detail==3){
    var shader=Resources.Load<Shader>("ImpactSpark");
    if(shader!=null&&shader.isSupported)capitalGlowMaterial=new Material(shader);
    else Debug.LogWarning("CAPITAL_LANDMARK_FX_UNAVAILABLE");
   }
   for(int i=0;i<parts.Length;i++){
    bool effect=(detail==1&&i==7)||(detail==3&&i==6);
    // Preserve the architecture if transparency is unavailable; never show
    // opaque magic ribbons as stone or collide with the absent visual FX.
    if(effect&&capitalGlowMaterial==null)continue;
    BuildCapitalPart(parts[i],root,effect?capitalGlowMaterial:capitalMaterial,capitalNearMeshes);
   }
   capitalNearIndex=detail;capitalNearRoot=root;SetCapitalFarVisible(detail,false);root.gameObject.SetActive(true);
   Debug.Log("CAPITAL_NEAR_READY "+detail+" "+capitalNearMeshes.Count);return true;
  }catch(Exception e){
   if(root!=null)Destroy(root.gameObject);
   foreach(var m in capitalNearMeshes)if(m!=null)Destroy(m);
   capitalNearMeshes.Clear();if(capitalGlowMaterial!=null)Destroy(capitalGlowMaterial);capitalGlowMaterial=null;
   capitalNearFailed[detail]=true;Debug.LogWarning("CAPITAL_NEAR_FAILED "+detail+" "+e.Message);return false;
  }
 }
 void CapitalUpdateNear(){
  var p=hero.position-CapitalOrigin;int want=GrandCapitalDetail.Select(p.x,p.z,capitalNearIndex);
  if(want>=0&&capitalNearFailed[want])want=-1;
  if(want==capitalNearIndex)return;
  ReleaseCapitalNear();
  if(want>=0)LoadCapitalNear(want);
 }
 bool EnterCapital(){
  if(capitalActive||InQuarry||hp<=0||roomLayout!=null||visitWait>0||walletOpen||page!=0)return false;
  if(!LoadCapital()){Talk("主城资源异常，请稍后重试");return false;}
  if(!capitalGrid.TryHeight(CapitalArrival.x,CapitalArrival.z,out float y)){Talk("主城入口暂不可用");return false;}
  capitalReturn=hero.position;capitalReturnFacing=hero.rotation;capitalReturnYaw=orbit;
  capitalOldAuto=autoFight;capitalOldFar=cam.farClipPlane;capitalOldFog=RenderSettings.fogDensity;
  CancelGarden();CancelFishing();Halt();pin=null;aboard=false;autoFight=false;inspect=false;
  ClearCapitalMotion();capitalActive=true;capitalRoot.gameObject.SetActive(true);
  hero.SetPositionAndRotation(CapitalOrigin+new V(CapitalArrival.x,y,CapitalArrival.z),Quaternion.identity);
  orbit=0;cam.farClipPlane=320;RenderSettings.fogDensity=.009f;
  Follow();Talk("已抵达主城");return true;
 }
 void ClearCapitalMotion(){
  lift=0;velocity=V.zero;rollRequest=jumpRequest=attackRequest=0;chain=impacts=0;stance=0;rollRecovery=0;freeze=0;drag=false;stick=Vector2.zero;
  attackFinger=moveFinger=hotbarFinger=lookFinger=-1;
  ResetTideSkill(true);Play(Act.Idle,.06f);Sample(0,1);
 }
 bool LeaveCapital(){
  if(!CapitalExploring)return false;
  ClearCapitalMotion();capitalActive=false;
  hero.SetPositionAndRotation(capitalReturn,capitalReturnFacing);orbit=capitalReturnYaw;autoFight=capitalOldAuto;
  cam.farClipPlane=capitalOldFar;RenderSettings.fogDensity=capitalOldFog;
  ReleaseCapitalNear();
  if(capitalRoot!=null){capitalRoot.gameObject.SetActive(false);Destroy(capitalRoot.gameObject);}
  foreach(var m in capitalMeshes)if(m!=null)Destroy(m);
  capitalMeshes.Clear();capitalFarObjects.Clear();if(capitalMaterial!=null)Destroy(capitalMaterial);capitalMaterial=null;capitalRoot=null;capitalGrid=null;page=0;
  Follow();Talk("已返回白帆码头");return true;
 }
 void CapitalMineVisibility(bool insideMine){
  if(!capitalActive||capitalRoot==null)return;
  capitalRoot.gameObject.SetActive(!insideMine);
  cam.farClipPlane=insideMine?capitalOldFar:320;
  RenderSettings.fogDensity=insideMine?capitalOldFog:.009f;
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
  V focus=p+V.up*1.18f;
  V offset=View*new V(.50f,2.15f,-5.6f);float factor=1;
  // Keep the lens out of the conservatively blocked ground envelopes.
  // The player remains visible beside a building or on a narrow stair.
  for(float f=.24f;f<=1;f+=.08f){
   V q=focus+offset*f-CapitalOrigin;
   if(capitalGrid==null||!capitalGrid.TryHeight(q.x,q.z,out float y)||y>q.y-.3f){factor=Max(.24f,f-.10f);break;}
  }
  cam.transform.position=focus+offset*factor+V.up*(1-factor)*.8f;
  cam.transform.LookAt(focus+V.up*.14f);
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
  // Keep a small transparent district title, rather than the original
  // starter-town job card and its farm shortcuts.
  Box(new Rect(22,19,275,76),night,5);
  Text(CapitalDistrict(),35,42,23,cream,false,250);
  Text("金币 "+Coins(state.cash)+"  ·  生命 "+hp+"/100",35,71,18,gold,false,250);
  V local=hero.position-CapitalOrigin;
  Text("矿区 "+RoundToInt(Flat(CapitalMineDoor-local).magnitude)+" m   ·   传送门 "+RoundToInt(Flat(CapitalPortalFront-local).magnitude)+" m",w/2-230,29,19,cream,true,460);
  if(Btn(w-172,18,146,48,"资产")){page=2;return;}
  Vector2 center=drag?new Vector2(Clamp((anchor.x-padL)/scale,70,w-70),Clamp(h-(anchor.y-padB)/scale,70,h-70)):new Vector2(128,h-117);
  DrawTouchJoystick(center,66,stick,drag);
  if(Circle(w-rollPos.x,h-rollPos.y,66,TouchRoll,false,cool))RequestRoll(.25f);
  if(Circle(w-jumpPos.x,h-jumpPos.y,66,TouchJump))RequestJump(.28f);
  if(Circle(w-attackPos.x,h-attackPos.y,82,TouchAttack,touchHeld))Strike();
  if(CapitalNear(CapitalArrival,6)||CapitalNear(CapitalPortalFront,6)){
   if(Btn(w/2-145,h-208,290,56,"返回白帆码头",true))LeaveCapital();
  }else if(CapitalNear(CapitalMineDoor,5.5f)){
   if(Btn(w/2-145,h-208,290,56,CanEnterQuarry?"进入矿洞":"下一轮 "+Seconds(life.quarryReady)+" 秒",true)&&CanEnterQuarry)CapitalEnterMine();
  }
 }
}
