using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pass {
 Texture2D quarryCover;
 bool quarryPassage,quarryPassageReady;
 float quarryPassageAlpha,quarryPassageStarted;
 void PrepareQuarryCover(){if(quarryCover==null)quarryCover=Resources.Load<Texture2D>("Quarry/QuarryCover");}
 void RequestQuarryEntry(){
  if(quarryPassage||InQuarry||!CanEnterQuarry||hp<=0)return;
  if(trial!=0||checking){EnterQuarry();return;}
  PrepareQuarryCover();
  quarryPassage=true;quarryPassageReady=false;quarryPassageAlpha=0;quarryPassageStarted=Time.unscaledTime;
  Halt();ResetCameraPinch();attackFinger=moveFinger=hotbarFinger=lookFinger=-1;drag=false;stick=Vector2.zero;touchHeld=false;
  StartCoroutine(QuarryPassage());
 }
 IEnumerator QuarryPassage(){
  // The first pass genuinely renders the cover before the synchronous
  // resource realization. No invented percentage or long minimum timer.
  float started=Time.unscaledTime;
  while(Time.unscaledTime-started<.16f){
   quarryPassageAlpha=SmoothStep(0,1,(Time.unscaledTime-started)/.16f);
   yield return null;
  }
  quarryPassageAlpha=1;
  yield return null;
  yield return null;
  QuarryPassageEvidence("cover-visible");
  try{
   if(CapitalExploring)ClearCapitalMotion();
   EnterQuarry();
   if(InQuarry)Follow();
  }catch(System.Exception e){
   Debug.LogWarning("QUARRY_PASSAGE_LOAD_FAILED "+e.GetType().Name+" "+e.Message);
   if(InQuarry)ExitQuarry("进入失败 · 请重试");
   else{page=0;Talk("进入失败 · 请重试");}
  }
  // Render the completed destination while the cover is still opaque.
  yield return null;
  yield return null;
  quarryPassageReady=InQuarry;
  QuarryPassageEvidence(InQuarry?"destination-ready":"destination-failed");
  started=Time.unscaledTime;
  while(Time.unscaledTime-started<.23f){
   quarryPassageAlpha=1-SmoothStep(0,1,(Time.unscaledTime-started)/.23f);
   yield return null;
  }
  quarryPassageAlpha=0;quarryPassage=false;quarryPassageReady=false;
  QuarryPassageEvidence("complete");
 }
 [System.Diagnostics.Conditional("SKYPORT_LOCAL_QA")]
 void QuarryPassageEvidence(string phase){
  Debug.Log(System.FormattableString.Invariant($"QUARRY_TRANSITION {phase} t={Time.unscaledTime-quarryPassageStarted:F3} cover={(quarryCover!=null?quarryCover.width:0)} alpha={quarryPassageAlpha:F3} inMine={InQuarry}"));
 }
 void DrawQuarryPassage(){
  float alpha=Clamp01(quarryPassageAlpha);
  if(Event.current.type!=EventType.Repaint)return;
  var oldMatrix=GUI.matrix;var oldColor=GUI.color;
  try{
   GUI.matrix=Matrix4x4.identity;
   var bounds=new Rect(0,0,Screen.width,Screen.height);
   GUI.color=new Color(1,1,1,alpha);
   GUI.DrawTexture(bounds,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.025f,.04f,.05f,alpha),0,0);
   if(quarryCover){
    float zoom=1+.028f*SmoothStep(0,1,Time.unscaledTime-quarryPassageStarted);
    var rect=new Rect(bounds.center.x-bounds.width*zoom/2,bounds.center.y-bounds.height*zoom/2,bounds.width*zoom,bounds.height*zoom);
    GUI.DrawTexture(rect,quarryCover,ScaleMode.ScaleAndCrop,true);
   }
   GUI.matrix=oldMatrix;GUI.color=new Color(1,1,1,alpha);
   // Minimal title and actual readiness text. No web-card panels or progress
   // percentage; the cinematic illustration remains the main feature.
   float x=Max(36,W*.065f),y=Max(65,Ht*.11f);
   Text("旧采石场",x,y,46,new Color(.97f,.91f,.80f),false,W-x-32);
   Box(new Rect(x,y+32,86,2),new Color(.80f,.68f,.47f,alpha),0);
   Text("青岩矿区",x,y+56,20,new Color(.77f,.85f,.86f),false,W-x-32);
   float age=Time.unscaledTime-quarryPassageStarted;
   // Small ambient motes follow deterministic trajectories over the artwork.
   // They are drawn only during the passage, with no particles/extra scene load.
   for(int i=0;i<14;i++){
    float fx=Repeat(.31f+i*.173f+age*.016f,1);
    float fy=Repeat(.36f+i*.093f-age*.024f,1);
    float twinkle=.21f+.21f*Sin(i*2.31f+age*2.4f);
    Box(new Rect(W*fx,Ht*fy,1.6f,1.6f),new Color(.66f,.87f,.88f,alpha*twinkle),1);
   }
   float width=Min(W*.42f,450),left=(W-width)/2,bottom=Ht-42;
   Box(new Rect(left,bottom,width,2),new Color(.63f,.58f,.47f,.38f*alpha),0);
   // An indeterminate traveling highlight, never a fictitious percentage.
   float span=width*.22f,progress=quarryPassageReady?1:PingPong(age*1.6f,1);
   if(quarryPassageReady)Box(new Rect(left,bottom,width,2),new Color(.89f,.73f,.45f,alpha),0);
   else Box(new Rect(left+progress*(width-span),bottom,span,2),new Color(.89f,.73f,.45f,alpha),0);
   Vector2 gem=new Vector2(W/2,bottom-42);
   var baseMatrix=GUI.matrix;
   GUIUtility.RotateAroundPivot(45+age*90,gem);
   Box(new Rect(gem.x-10,gem.y-10,20,20),new Color(.39f,.77f,.83f,alpha),2);
   Box(new Rect(gem.x-6,gem.y-6,12,12),new Color(.79f,.96f,.96f,.8f*alpha),1);
   GUI.matrix=baseMatrix;
   Text(quarryPassageReady?"矿道已就绪":"正在进入副本",W/2-160,bottom-18,18,new Color(.91f,.87f,.77f),true,320);
  }finally{GUI.matrix=oldMatrix;GUI.color=oldColor;}
 }
}