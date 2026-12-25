using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Hidden Editor Play Mode, not a standalone/WebGL player build. Same actual
// game and local controlled QA scene selection; no PlayerPrefs load or write.
[InitializeOnLoad]
public static class SkyportFastPreview {
 const string Active="SkyportFastPreviewActive";
 static bool ready,done;
 static double holdUntil,captureAfter;
 static string outputDir,pendingScene;static string[] previewScenes;static int sceneIndex;
 static string marker,error;
 static SkyportFastPreview(){
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-skyportFastPreview")<0)return;
  Application.logMessageReceived+=OnLog;
  EditorApplication.update+=Tick;
 }
 #if UNITY_EDITOR_WIN
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint id);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
 static extern bool GetUserObjectInformationW(IntPtr handle,int index,System.Text.StringBuilder value,uint bytes,out uint needed);
 static void VerifyDesktop(){
  string expected=Environment.GetEnvironmentVariable("SKYPORT_EXPECTED_DESKTOP");
  if(string.IsNullOrEmpty(expected))return;
  var actual=new System.Text.StringBuilder(256);
  if(!GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,actual,512,out _ )||actual.ToString()!=expected)
   throw new InvalidOperationException("Unity's own main thread is not on the expected isolated desktop");
  Debug.Log("SKYPORT_FAST_EDITOR_DESKTOP "+actual);
 }
 #endif
 public static void Run(){
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-skyportFastPreview")<0)throw new InvalidOperationException("Explicit fast-preview flag required");
 #if UNITY_EDITOR_WIN
  VerifyDesktop();
 #endif
  SessionState.SetBool(Active,true);
  SessionState.SetString(Active+"Start",DateTime.UtcNow.ToString("O"));
  EditorSceneManager.OpenScene("Assets/Valley.unity");
  EditorApplication.isPlaying=true;
 }
 static void OnLog(string condition,string stack,LogType type){
  if(condition=="SKYPORT_FAST_PREVIEW_READY")ready=true;
  if(condition.StartsWith("SKYPORT_LOCAL_QA_OK ",StringComparison.Ordinal))marker=condition;
  if(condition.StartsWith("SKYPORT_LOCAL_QA_FAIL ",StringComparison.Ordinal))error=condition;
 }
 static void Tick(){
  if(!SessionState.GetBool(Active,false))return;
  if(holdUntil>0){
   if(EditorApplication.timeSinceStartup>=holdUntil)Finish(0,"SKYPORT_FAST_PREVIEW_HOLD_DONE");
   return;
  }
  if(done)return;
  if(DateTime.TryParse(SessionState.GetString(Active+"Start",""),out var start)&&DateTime.UtcNow-start.ToUniversalTime()>TimeSpan.FromSeconds(150)){Finish(1,"Editor preview timed out");return;}
  if(!ready||!EditorApplication.isPlaying)return;
  try{
   if(previewScenes==null){
    if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)throw new Exception("No actual graphics device");
    outputDir=Environment.GetEnvironmentVariable("SKYPORT_FAST_OUTPUT");
    if(string.IsNullOrWhiteSpace(outputDir))throw new Exception("Preview output is required");
    Directory.CreateDirectory(outputDir);
    previewScenes=(Environment.GetEnvironmentVariable("SKYPORT_FAST_SCENES")??"merchant-baked,crawler-detail,tide-skill").Split(',').Select(x=>x.Trim()).ToArray();
   }
   if(pendingScene==null&&sceneIndex<previewScenes.Length){
    string name=previewScenes[sceneIndex];
    if(!System.Text.RegularExpressions.Regex.IsMatch(name,"^[a-z0-9-]{1,48}$"))throw new Exception("Invalid scene name");
    var game=UnityEngine.Object.FindFirstObjectByType<Pass>();if(game==null)throw new Exception("Actual game object absent");
    marker=error=null;game.LocalPreviewQA(name);
    if(error!=null||marker!="SKYPORT_LOCAL_QA_OK "+name)throw new Exception("Actual scene validation failed: "+name+" "+error);
    pendingScene=name;
    // Yield actual editor frames before camera capture so skinned animation
    // matrices and render resources have one real render/update to settle.
    captureAfter=EditorApplication.timeSinceStartup+.35;return;
   }
   if(pendingScene!=null){
    if(EditorApplication.timeSinceStartup<captureAfter)return;
    var cam=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name=="Landscape camera");
    if(cam==null)throw new Exception("Actual Landscape camera unavailable");
    RenderFrame(cam,Path.Combine(outputDir,pendingScene+".png"));
    Debug.Log("SKYPORT_FAST_FRAME "+pendingScene);pendingScene=null;sceneIndex++;return;
   }
   File.WriteAllText(Path.Combine(outputDir,"result.txt"),"PASS "+DateTime.UtcNow.ToString("O"));
   Debug.Log("SKYPORT_FAST_PREVIEW_PASS "+outputDir);
   if(int.TryParse(Environment.GetEnvironmentVariable("SKYPORT_FAST_HOLD_SECONDS"),out int seconds)&&seconds>0){
    holdUntil=EditorApplication.timeSinceStartup+Math.Min(seconds,120);
   }else Finish(0,"SKYPORT_FAST_PREVIEW_DONE");
  }catch(Exception e){Finish(1,e.ToString());}
 }
 static void RenderFrame(Camera cam,string path){
  var old=cam.targetTexture;var active=RenderTexture.active;
  var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();
  var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
  try{
   cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
   File.WriteAllBytes(path,tex.EncodeToPNG());
  }finally{
   cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
  }
 }
 static void Finish(int code,string description){
  done=true;SessionState.SetBool(Active,false);
  if(code==0)Debug.Log(description);else Debug.LogError(description);
  EditorApplication.Exit(code);
 }
}
