using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Artists may replace the two CC0 models without altering the NPC schedule,
// interaction, player wallet, or world coordinates. Existing procedural
// residents remain a visible fallback if an imported Avatar/clip is missing.
public sealed class CapitalImportedActor : MonoBehaviour {
 PlayableGraph graph;
 AnimationMixerPlayable mixer;
 AnimationClipPlayable[] motions;
 AnimationClip[] clips;
 float clock,walkWeight,talkWeight,speaking;
 readonly List<Material> appearanceMaterials=new();
 public Renderer FirstRenderer{get;private set;}
 public static bool TryCreate(Transform parent,int variant,out CapitalImportedActor actor){
  actor=null;
  string key=variant%2==0?"CapitalNPCs/NPC_Male":"CapitalNPCs/NPC_Female";
  var prefab=Resources.Load<GameObject>(key);
  if(prefab==null)return false;
  var files=Resources.LoadAll<AnimationClip>(key);
  AnimationClip Find(string suffix)=>Array.Find(files,c=>c!=null&&c.length>.1f&&c.name.EndsWith(suffix,StringComparison.OrdinalIgnoreCase));
  var selected=new[]{Find("Idle"),Find("Walk"),Find("Talk")};
  if(Array.Exists(selected,c=>c==null))return false;
  var holder=new GameObject("Imported capital resident");
  holder.transform.SetParent(parent,false);
  // Actual Unity FBX import retains the centimeter armature hierarchy.
  // Native walk bone excursion before correction measured 63–64 world units
  // instead of the source 0.63–0.64 m; scale the entire holder uniformly.
  holder.transform.localScale=Vector3.one*.01f;
  try{
   var model=Instantiate(prefab,holder.transform,false);
   var animator=model.GetComponentInChildren<Animator>(true);
   var renderers=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
   if(animator==null||animator.avatar==null||!animator.avatar.isValid||renderers.Length==0){
    Destroy(holder);return false;
   }
   animator.applyRootMotion=false;animator.runtimeAnimatorController=null;
   animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
   foreach(var r in renderers){
    r.updateWhenOffscreen=false;
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=true;
   }
   actor=holder.AddComponent<CapitalImportedActor>();actor.FirstRenderer=renderers[0];actor.clips=selected;
   actor.clock=variant*.43f;actor.ApplyAppearance(renderers,variant);actor.Build(animator);
   return true;
  }catch(Exception e){
   Debug.LogWarning("CAPITAL_IMPORTED_ACTOR_FALLBACK "+key+" "+e.GetType().Name+": "+e.Message);
   Destroy(holder);actor=null;return false;
  }
 }
 // Embedded FBX connections omit several original base-color maps. Unity
 // standard materials also receive a black scene ambient by design. Use the
 // exact CC0 albedo/normal maps and the city's existing sun/moon/lamp system.
 static string AppearanceRole(string name){
  if(name.StartsWith("MI_Hair_1",StringComparison.Ordinal))return "Hair1";
  if(name.StartsWith("MI_Hair_2",StringComparison.Ordinal))return "Hair2";
  if(name.StartsWith("MI_Eyes",StringComparison.Ordinal))return "Eye";
  if(name.StartsWith("MI_Peasant",StringComparison.Ordinal))return "Peasant";
  if(name.StartsWith("MI_Superhero_Female",StringComparison.Ordinal))return "Female";
  if(name.StartsWith("MI_Superhero_Male",StringComparison.Ordinal))return "Male";
  if(name.StartsWith("MI_Regular_Male",StringComparison.Ordinal))return "RegularMale";
  throw new InvalidOperationException("Unknown capital NPC material: "+name);
 }
 void ApplyAppearance(SkinnedMeshRenderer[] renderers,int variant){
  var shader=Resources.Load<Shader>("CapitalResidentLit");
  if(shader==null||!shader.isSupported)throw new InvalidOperationException("Capital resident lighting shader unavailable");
  var materials=new Dictionary<string,Material>();
  foreach(var renderer in renderers){
   var slots=renderer.sharedMaterials;
   for(int i=0;i<slots.Length;i++){
    string role=AppearanceRole(slots[i]!=null?slots[i].name:"");
    if(!materials.TryGetValue(role,out var mat)){
     var albedo=Resources.Load<Texture2D>("CapitalNPCs/Appearance/C_"+role);
     var normal=Resources.Load<Texture2D>("CapitalNPCs/Appearance/N_"+role);
     if(albedo==null||normal==null||Mathf.Max(albedo.width,albedo.height)>512||Mathf.Max(normal.width,normal.height)>512)
      throw new InvalidOperationException("Capital resident source textures unavailable: "+role);
     mat=new Material(shader);mat.name="Capital NPC "+role;mat.mainTexture=albedo;mat.SetTexture("_NormalTex",normal);
     if(role.StartsWith("Hair",StringComparison.Ordinal)){
      var brown=new Color(.53f,.36f,.25f,1);var dark=new Color(.26f,.24f,.22f,1);var auburn=new Color(.67f,.42f,.29f,1);
      mat.SetColor("_Tint",variant%3==0?brown:variant%3==1?dark:auburn);
     }
     appearanceMaterials.Add(mat);materials.Add(role,mat);
    }
    slots[i]=mat;
   }
   renderer.sharedMaterials=slots;
  }
 }
#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
 public bool VerifyAppearance(){
  var renderers=GetComponentsInChildren<SkinnedMeshRenderer>(true);
  foreach(var r in renderers)foreach(var m in r.sharedMaterials){
   if(m==null||m.shader==null||m.shader.name!="Port/CapitalResidentLit"||m.mainTexture==null||m.GetTexture("_NormalTex")==null)return false;
  }
  Debug.Log("CAPITAL_IMPORTED_APPEARANCE_PASS "+name+" materials="+appearanceMaterials.Count+" skinned="+renderers.Length);
  return renderers.Length>0&&appearanceMaterials.Count>0;
 }
#endif
 void Build(Animator animator){
  graph=PlayableGraph.Create("Capital NPC "+GetEntityId());
  graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
  mixer=AnimationMixerPlayable.Create(graph,3);
  motions=new AnimationClipPlayable[3];
  for(int i=0;i<motions.Length;i++){
   motions[i]=AnimationClipPlayable.Create(graph,clips[i]);
   motions[i].SetApplyFootIK(false);
   motions[i].SetSpeed(0);
   graph.Connect(motions[i],0,mixer,i);mixer.SetInputWeight(i,i==0?1:0);
  }
  var output=AnimationPlayableOutput.Create(graph,"Capital resident",animator);output.SetSourcePlayable(mixer);
  graph.Play();graph.Evaluate(0);
 }
 float gait;
 bool harbor;
 public bool Speaking=>speaking>0;
 public void RestHarborPose(){
  speaking=0;walkWeight=0;talkWeight=0;
 }
 public void UseHarborLighting(bool artisan=false){
  harbor=true;
  foreach(var m in appearanceMaterials){m.SetFloat("_HarborResident",1);m.SetFloat("_HarborArtisan",artisan?1:0);}
 }
 public void SetMotion(bool walking,float dt,float travel=-1){
  if(!graph.IsValid())return;
  dt=Mathf.Clamp(dt,0,.10f);clock+=dt;speaking=Mathf.Max(0,speaking-dt);
  talkWeight=Mathf.MoveTowards(talkWeight,speaking>0?1:0,dt*7);
  walkWeight=Mathf.MoveTowards(walkWeight,walking&&speaking<=0?1:0,dt*7);
  float walk=walkWeight*(1-talkWeight);mixer.SetInputWeight(0,1-walk-talkWeight);mixer.SetInputWeight(1,walk);mixer.SetInputWeight(2,talkWeight);
  // The CC0 gait travels about 0.635 m per half-cycle. Only harbor
  // couriers pass distance. Capital schedules keep their original time base.
  if(travel>=0)gait=Mathf.Repeat(gait+travel/1.27f,1);
  for(int i=0;i<motions.Length;i++)
   motions[i].SetTime(i==1&&travel>=0?gait*clips[i].length:Mathf.Repeat(clock,clips[i].length));
  graph.Evaluate(0);
 }
 // Called only by controlled mobile QA. Inspect two *native Animator*
 // bone poses through the exact runtime graph, then restore normal state.
 #if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
 public bool VerifyWalkMotion(){
  if(!graph.IsValid())return false;
  Transform foot=Array.Find(GetComponentsInChildren<Transform>(true),b=>b.name.Equals("foot_l",StringComparison.OrdinalIgnoreCase));
  if(foot==null)return false;
  float oldClock=clock,oldWalk=walkWeight,oldTalk=talkWeight,oldSpeaking=speaking;
  try{
   mixer.SetInputWeight(0,0);mixer.SetInputWeight(1,1);mixer.SetInputWeight(2,0);
   motions[1].SetTime(0);graph.Evaluate(0);Vector3 first=foot.position;
   motions[1].SetTime(clips[1].length*.5f);graph.Evaluate(0);Vector3 second=foot.position;
   float excursion=Vector3.Distance(first,second);
   Debug.Log("CAPITAL_IMPORTED_WALK_NATIVE "+name+" joint_delta="+excursion);
   return excursion>.10f&&excursion<1.4f;
  }finally{
   clock=oldClock;walkWeight=oldWalk;talkWeight=oldTalk;speaking=oldSpeaking;
   SetMotion(false,0,harbor?0:-1);
  }
 }
 #endif
 public void DressForDock(bool lead){
  // The actor owns these material instances. Skin and eyes keep the source maps.
  foreach(var m in appearanceMaterials){
   if(m.name=="Capital NPC Peasant")m.SetColor("_Tint",lead?new Color(.54f,.76f,.98f):new Color(.97f,.61f,.58f));
   if(m.name.StartsWith("Capital NPC Hair",StringComparison.Ordinal))
    m.SetColor("_Tint",lead?new Color(.27f,.22f,.21f):new Color(.65f,.34f,.22f));
  }
 }
 public void Speak(){speaking=2.8f;}
 public void Release(){if(graph.IsValid())graph.Destroy();foreach(var m in appearanceMaterials)if(m!=null)Destroy(m);appearanceMaterials.Clear();}
 void OnDestroy()=>Release();
}
