using System;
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
   actor.clock=variant*.43f;actor.Build(animator);
   return true;
  }catch(Exception e){
   Debug.LogWarning("CAPITAL_IMPORTED_ACTOR_FALLBACK "+key+" "+e.GetType().Name);
   Destroy(holder);actor=null;return false;
  }
 }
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
 public void SetMotion(bool walking,float dt){
  if(!graph.IsValid())return;
  dt=Mathf.Clamp(dt,0,.10f);clock+=dt;speaking=Mathf.Max(0,speaking-dt);
  talkWeight=Mathf.MoveTowards(talkWeight,speaking>0?1:0,dt*7);
  walkWeight=Mathf.MoveTowards(walkWeight,walking&&speaking<=0?1:0,dt*7);
  float walk=walkWeight*(1-talkWeight);mixer.SetInputWeight(0,1-walk-talkWeight);mixer.SetInputWeight(1,walk);mixer.SetInputWeight(2,talkWeight);
  for(int i=0;i<motions.Length;i++)motions[i].SetTime(Mathf.Repeat(clock,clips[i].length));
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
   SetMotion(false,0);
  }
 }
 #endif
 public void Speak(){speaking=2.8f;}
 public void Release(){if(graph.IsValid())graph.Destroy();}
 void OnDestroy()=>Release();
}
