#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

// Explicit offline test command only. Does not load or save player's profile.
// Uses the actual capital movement and mine entry/return; screenshots are
// genuine engine frames, not design renders.
public partial class Pass {
 [Serializable] class FullQAPaths { public FullQARoute[] routes; }
 [Serializable] class FullQARoute { public string name; public V[] points; }
 void CapitalQAAssert(bool ok,string what){if(!ok)throw new InvalidOperationException(what);}
 void WalkCapitalFull(V[] points,bool reverse=false){
  for(int j=0;j<points.Length;j++){
   V target=points[reverse?points.Length-1-j:j];
   V d=target-(hero.position-CapitalOrigin);d.y=0;
   int limit=Mathf.CeilToInt(d.magnitude/.23f)+8;
   for(int i=0;i<limit;i++){
    d=target-(hero.position-CapitalOrigin);d.y=0;
    if(d.magnitude<.06f)break;
    CapitalTravel(V.ClampMagnitude(d,.23f));
   }
   var q=hero.position-CapitalOrigin;
   if(Mathf.Abs(q.x-target.x)>.13f||Mathf.Abs(q.z-target.z)>.13f||Mathf.Abs(q.y-target.y)>.36f)throw new InvalidOperationException("Full city movement blocked at "+target+" actual="+q);
  }
 }
 IEnumerator CapitalFullDesktopQA(){
  var asset=Resources.Load<TextAsset>("GrandCapitalFull/QAPaths");
  string dir=Environment.GetEnvironmentVariable("SKYPORT_QA_OUTPUT");
  if(string.IsNullOrEmpty(dir))dir=System.IO.Path.Combine(Application.temporaryCachePath,"CapitalFullQA");
  Directory.CreateDirectory(dir);
  string failure=null;
  try{
   CapitalQAAssert(checking&&!shared&&asset!=null,"QA must be offline and isolated");
   var paths=JsonUtility.FromJson<FullQAPaths>(asset.text);
   CapitalQAAssert(paths?.routes!=null&&paths.routes.Length>=12,"QA path data absent");
   location=Place("dock");CapitalQAAssert(location!=null,"original dock missing");
   var old=location.point;hero.SetPositionAndRotation(old,Quaternion.identity);page=0;hp=100;
   float cash=state.cash;
   CapitalQAAssert(EnterCapital()&&capitalFullActive&&capitalMeshes.Count>=200,"complete author scene did not load");
   Debug.Log("FULL_CAPITAL_QA entry meshes="+capitalMeshes.Count+" coins="+cash);
   // Follow actual path to commercial arcade, guild and cathedral, taking
   // screenshots through original character-follow camera at each location.
   foreach(var name in new[]{"central plaza","merchant aisle","guild reception","cathedral interior","mine"}){
    var route=Array.Find(paths.routes,x=>x.name==name);
    CapitalQAAssert(route!=null,"missing route "+name);
    WalkCapitalFull(route.points);
    orbit=name=="guild reception"?0:name=="merchant aisle"?90:name=="cathedral interior"?180:0;
    hero.rotation=Quaternion.Euler(0,orbit,0);Follow();
    // Render actual camera, including scene and original character. No
    // imaginary scene shown; use actual hardware framebuffer capture.
    if(cam!=null){
     var previous=RenderTexture.active;var prior=cam.targetTexture;
     var rt=new RenderTexture(1600,900,24);rt.Create();
     cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
     var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
     File.WriteAllBytes(System.IO.Path.Combine(dir,name.Replace(' ','_')+".png"),tex.EncodeToPNG());
     RenderTexture.active=previous;cam.targetTexture=prior;Destroy(tex);rt.Release();Destroy(rt);
    }
    Debug.Log("FULL_CAPITAL_QA reached "+name+" at "+(hero.position-CapitalOrigin));
    if(name=="mine"){
     life.quarryReady=0;var before=hero.position;
     CapitalQAAssert(CapitalEnterMine()&&InQuarry&&naturalMine&&!capitalRoot.gameObject.activeSelf,"original mine entry failed");
     ExitQuarry("独立本机预览");
     CapitalQAAssert(CapitalExploring&&capitalRoot.gameObject.activeSelf&&V.Distance(hero.position,before)<.10f,"original mine return failed");
    }
    WalkCapitalFull(route.points,true);
   }
   CapitalQAAssert(state.cash==cash&&LeaveCapital()&&!capitalActive&&V.Distance(hero.position,old)<.1f,"original harbor return/cash invariant failed");
   Debug.Log("FULL_CAPITAL_QA_PASS all planned destinations plus original mine and harbor return; no save writes");
   File.WriteAllText(System.IO.Path.Combine(dir,"result.txt"),"PASS "+DateTime.UtcNow.ToString("O"));
  }catch(Exception e){failure=e.ToString();Debug.LogError("FULL_CAPITAL_QA_FAIL "+failure);File.WriteAllText(System.IO.Path.Combine(dir,"result.txt"),"FAIL "+failure);}
  yield return null;
  Application.Quit(failure==null?0:1);
 }
}
#endif
