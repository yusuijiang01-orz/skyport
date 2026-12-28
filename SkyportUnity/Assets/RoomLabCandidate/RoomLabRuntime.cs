using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Same real coordinates, camera, controls, daylight and player everywhere.
 // Door centre local (-.55, -2.4) maps to world (0, -49.4).
 static readonly V RoomOrigin=new V(-.55f,quay+.04f,-51.8f);
 static readonly Quaternion RoomRotation=Quaternion.Euler(0,180,0);
 const int RoomLayer=25;
 RoomLabStage roomLabStage;GameObject roomLabObject;bool roomLabWasInside;
 readonly List<Mesh> roomLabTrimmed=new();readonly List<Material> roomLabCachedMaterials=new();
 readonly List<GameObject> roomLabExtras=new();
 V RoomLocal(V p)=>RoomRotation*(p-RoomOrigin);
 V RoomWorld(V p)=>RoomOrigin+RoomRotation*p;
 bool RoomLabInside(V p){
  if(!roomLabObject||InQuarry||CapitalExploring||roomLayout!=null)return false;
  var q=RoomLocal(p);return Mathf.Abs(q.x)<2.64f&&q.z> -2.25f&&q.z<2.16f&&Mathf.Abs(q.y)<3.4f;
 }
 bool RoomLabWalkable(float x,float z){
  V q=RoomLocal(new V(x,quay,z));float u=q.x,v=q.z;
  // Beyond the actual house exterior, use ordinary harbor navigation.
  if(Mathf.Abs(u)>3.18f||v>2.78f||v< -2.8f)return true;
  // The doorway is the only crossing through the front wall.
  if(v< -2.15f)return u>=-1.08f&&u<=-.01f;
  if(Mathf.Abs(u)>2.63f||v>2.15f)return false;
  const float r=.23f;
  bool Box(float x0,float x1,float z0,float z1)=>u>x0-r&&u<x1+r&&v>z0-r&&v<z1+r;
  return !Box(.695f,1.665f,-1.178f,1.478f)&&!Box(-.05f,.29f,.075f,.425f)&&!Box(-2.161f,-1.199f,1.464f,2.096f)&&!Box(1.372f,2.488f,1.645f,2.254f)&&!Box(-2.726f,-2.094f,-.968f,-.332f)&&!Box(-2.788f,-1.913f,.047f,1.432f)&&!Box(-2.216f,-1.544f,-1.684f,-1.116f);
 }
 bool RoomLabPrepare(){
  if(roomLabObject)return true;
  roomLabStage=FindAnyObjectByType<RoomLabStage>();if(!roomLabStage||!roomLabStage.roomPrefab)return false;
  roomLabObject=Instantiate(roomLabStage.roomPrefab,transform,false);
  roomLabObject.transform.SetPositionAndRotation(RoomOrigin,RoomRotation);
  // The independent authoring set included a fake exterior street at x=3..11.
  // Remove that geometry and keep actual harbor streets. Mixed meshes retain
  // only triangles belonging to the physical residence, including the porch.
  int trimmed=0,removed=0;
  foreach(var filter in roomLabObject.GetComponentsInChildren<MeshFilter>(true)){
   var renderer=filter.GetComponent<MeshRenderer>();var source=filter.sharedMesh;if(!renderer||!source)continue;
   var b=source.bounds;
   bool OnHouse(V v)=>v.x>=-3.25f&&v.x<=3.25f&&v.z>=-4.03f&&v.z<=2.75f;
   if(!OnHouse(b.min)||!OnHouse(b.max)){
    if(b.min.x>3.25f||b.max.x< -3.25f||b.min.z>2.75f||b.max.z< -4.03f){renderer.enabled=false;removed++;continue;}
    if(!source.isReadable){Debug.LogError("RESIDENCE_UNREADABLE_MIXED_MESH "+source.name);renderer.enabled=false;continue;}
    var vertices=source.vertices;var mesh=Instantiate(source);bool keep=false;Bounds kept=default;
    for(int j=0;j<source.subMeshCount;j++){
     var tri=source.GetTriangles(j);var list=new List<int>(tri.Length);
     for(int i=0;i+2<tri.Length;i+=3){
      if(!OnHouse(vertices[tri[i]])||!OnHouse(vertices[tri[i+1]])||!OnHouse(vertices[tri[i+2]]))continue;
      for(int k=0;k<3;k++){var id=tri[i+k];list.Add(id);if(!keep){kept=new Bounds(vertices[id],V.zero);keep=true;}else kept.Encapsulate(vertices[id]);}
     }
     mesh.SetTriangles(list,j,false);
    }
    if(!keep){Destroy(mesh);renderer.enabled=false;removed++;continue;}
    mesh.bounds=kept;filter.sharedMesh=mesh;roomLabTrimmed.Add(mesh);trimmed++;
   }
   renderer.gameObject.layer=RoomLayer;
   var mat=renderer.sharedMaterial;if(mat){string n=mat.name;float g=n.Contains("jug_01")||n.Contains("ceramic_vase")?.60f:n.Contains("WoodenTable_01")?.67f:-1;if(g>=0){var m=new Material(mat);m.SetFloat("_GlossMapScale",g);roomLabCachedMaterials.Add(m);renderer.sharedMaterial=m;}}
  }
  // Only remove the old home's own collision entries. Shop screen dictionary
  // indices are maintained by rebuilding from the original ordered entries.
  if(legacyResidence){legacyResidence.enabled=false;blocks.Remove(legacyResidence);}
  if(roomRoof){var r=roomRoof.GetComponent<Renderer>();if(r){r.enabled=false;blocks.Remove(r);}}
  if(legacyHomeWallCount>0)walls.RemoveRange(legacyHomeWallStart,legacyHomeWallCount);
  if(legacyHomeScreenCount>0){
   var pairs=new Dictionary<int,(Renderer house,Renderer windows)>(shopScreens);shopScreens.Clear();
   foreach(var pair in pairs)if(pair.Key<legacyHomeScreenStart||pair.Key>=legacyHomeScreenStart+legacyHomeScreenCount)shopScreens.Add(pair.Key<legacyHomeScreenStart?pair.Key:pair.Key-legacyHomeScreenCount,pair.Value);
   screens.RemoveRange(legacyHomeScreenStart,legacyHomeScreenCount);
  }
  // Feed the same outdoor collision-aware camera with the new facade walls.
  screens.Add(new Vector4(-3.39f,-51.8f,.18f,2.48f));
  screens.Add(new Vector4(2.29f,-51.8f,.18f,2.48f));
  screens.Add(new Vector4(-.55f,-54.25f,2.95f,.18f));
  screens.Add(new Vector4(-1.93f,-49.35f,1.39f,.18f));
  screens.Add(new Vector4(1.44f,-49.35f,.89f,.18f));
  // A small permanent roof sits on the actual authored house. Reuse the
  // original roof model at the correct dimensions instead of an open shell.
  if(roomRoof){
   var rf=roomRoof.GetComponent<MeshFilter>();var rr=roomRoof.GetComponent<Renderer>();
   if(rf&&rf.sharedMesh&&rr){var b=rf.sharedMesh.bounds;float sx=6.45f/Mathf.Max(.1f,b.size.x),sz=5.58f/Mathf.Max(.1f,b.size.z);roomRoof.localScale=new V(sx,1,sz);roomRoof.SetPositionAndRotation(RoomOrigin+new V(-b.center.x*sx,3.14f-b.min.y,-b.center.z*sz),Quaternion.identity);rr.enabled=true;}
  }
  // Interior accent lighting is confined to the model, never disables the
  // real sky, the outdoor sun, NPCs or the character's original materials.
  void Accent(string name,V local,V target,Color color,float power,float radius){
   var o=new GameObject(name);o.transform.SetParent(transform,false);o.transform.position=RoomWorld(local);o.transform.rotation=Quaternion.LookRotation(RoomWorld(target)-o.transform.position);o.layer=RoomLayer;
   var l=o.AddComponent<Light>();l.type=LightType.Spot;l.range=radius;l.spotAngle=115;l.color=color;l.intensity=power;l.cullingMask=1<<RoomLayer;l.renderMode=LightRenderMode.ForceVertex;l.shadows=LightShadows.None;roomLabExtras.Add(o);
  }
  Accent("Residence window fill",new V(2.65f,2.1f,.45f),new V(-.6f,.7f,.5f),new Color(.91f,.94f,1),1.25f,7);
  Accent("Residence lamp light",new V(-1.35f,2.55f,1.80f),new V(-.5f,0,.25f),new Color(1,.74f,.46f),.95f,5);
  cam.cullingMask|=1<<RoomLayer;
  Debug.Log("MERCHANT_ROOM_CONNECTED world="+RoomOrigin+" removed-author-exterior="+removed+" trimmed="+trimmed);
  return true;
 }
 // The outdoor camera's requested yaw, pitch, FOV and shoulder offset are
 // preserved. Collision may shorten its ray, but never flips the view.
 void RoomLabCamera(V p){
  V focus=p+V.up*1.13f;V desired=View*CameraOrbitOffset(new V(.37f,1.38f,-5.02f),true);
  V a=RoomLocal(focus),d=RoomRotation*desired;float limit=1;
  void Clip(float value,float v,float min,float max){if(v>.0001f)limit=Mathf.Min(limit,(max-value)/v);else if(v<-.0001f)limit=Mathf.Min(limit,(min-value)/v);}
  Clip(a.x,d.x,-2.64f,2.64f);Clip(a.y,d.y,.45f,2.75f);
  // Only the real open doorway permits the camera to look from the street.
  bool throughDoor=false;
  if(d.z<-.0001f){float t=(-2.18f-a.z)/d.z;float x=a.x+d.x*t;float y=a.y+d.y*t;throughDoor=t>=0&&x>=-1.08f&&x<=-.01f&&y<2.42f;}
  if(!throughDoor||d.z>=0)Clip(a.z,d.z,-2.18f,2.18f);
  limit=Mathf.Clamp(limit-.025f,.035f,1);V eye=focus+desired*limit;
  if(limit<.32f)eye.y=Mathf.Min(RoomOrigin.y+2.68f,eye.y+Mathf.Lerp(.85f,0,limit/.32f));
  cam.transform.position=eye;float distance=new Vector2(eye.x-focus.x,eye.z-focus.z).magnitude;cam.transform.rotation=View*Quaternion.Euler(Mathf.Atan2(eye.y-focus.y,Mathf.Max(.05f,distance))*Mathf.Rad2Deg,0,0);
  lensDistance=limit;lensVelocity=0;
 }
 void RoomLabObserve(){
  if(!roomLabObject)return;bool inside=RoomLabInside(hero.position);
  if(inside!=roomLabWasInside){roomLabWasInside=inside;Debug.Log("MERCHANT_ROOM_"+(inside?"ENTER":"EXIT")+" continuous world="+hero.position+" yaw="+orbit+" pitch="+cameraPitch+" fov="+cam.fieldOfView);}
  if(roomLabStage){roomLabStage.ready=inside;roomLabStage.localPlayer=RoomLocal(hero.position);}
 }
 void RoomLabReleaseCache(){foreach(var m in roomLabCachedMaterials)if(m)Destroy(m);foreach(var m in roomLabTrimmed)if(m)Destroy(m);foreach(var o in roomLabExtras)if(o)Destroy(o);if(roomLabObject)Destroy(roomLabObject);}
}
