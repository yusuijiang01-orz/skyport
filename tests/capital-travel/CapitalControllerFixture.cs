// Deliberately narrow doubles: loading and capital controller state are real,
// Unity rendering, animation, actual mine simulation and physics are not.
using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
namespace UnityEngine {
 public struct Vector3{
  public float x,y,z;
  public Vector3(float a,float b,float c){x=a;y=b;z=c;}
  public static Vector3 zero=>new(0,0,0);public static Vector3 up=>new(0,1,0);
  public float sqrMagnitude=>x*x+y*y+z*z;public float magnitude=>MathF.Sqrt(sqrMagnitude);
  public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
  public static Vector3 operator *(Vector3 a,float s)=>new(a.x*s,a.y*s,a.z*s);
  public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
 }
 public struct Vector2{
  public float x,y;public Vector2(float a,float b){x=a;y=b;}public static Vector2 zero=>new(0,0);
 }
 public struct Quaternion{public static Quaternion identity=>new();}
 public static class QuaternionMath{}
 public struct Color{}public struct Color32{public Color32(byte a,byte b,byte c,byte d){}}
 public struct Rect{public Rect(float x,float y,float w,float h){}}
 public class Shader{public bool isSupported=true;}
 public class Texture2D{public int width,height;}
 public class Material{public Material(){}public Material(Material m){}public Material(Shader s){}public void SetFloat(string s,float f){}public void SetTexture(string s,Texture2D tex){}}
 public class TextAsset{public byte[] bytes;public string text=>System.Text.Encoding.UTF8.GetString(bytes);} public static class JsonUtility{public static T FromJson<T>(string s)=>System.Text.Json.JsonSerializer.Deserialize<T>(s,new System.Text.Json.JsonSerializerOptions{IncludeFields=true});}
 public static class Resources{
  public static string Root;public static bool Fail,NoShader;
  public static T Load<T>(string path) where T:class{if(Fail||path=="GrandCapitalFull/Manifest")return null;if(typeof(T)==typeof(Shader))return new Shader{isSupported=!NoShader} as T;return new TextAsset{bytes=File.ReadAllBytes(Path.Combine(Root,"SkyportUnity/Assets/Resources",path+".bytes"))} as T;}
  public static void UnloadAsset(object a){}
 }
 public static class Debug{public static void Log(string s){} public static void LogWarning(string s)=>Console.WriteLine(s);public static void LogError(string s)=>Console.WriteLine(s);}
 public static class RenderSettings{public static float fogDensity=.022f;}
 public static class Mathf{
  public static float Max(float a,float b)=>Math.Max(a,b);public static float Sqrt(float a)=>MathF.Sqrt(a);
  public static float Clamp(float a,float b,float c)=>Math.Clamp(a,b,c);
  public static int RoundToInt(float a)=>(int)Math.Round(a);
 }
 public class Mesh{
  public string name;public V[] vertices,normals;public Color32[] colors32;public Vector2[] uv,uv2,uv3;public int[] triangles;public bool destroyed;public void RecalculateBounds(){}public void UploadMeshData(bool b){}
 }
 public class MeshFilter{public Mesh sharedMesh;}
 public class Renderer{public bool enabled=true;}
 public class MeshRenderer:Renderer{public Material sharedMaterial;public Rendering.ShadowCastingMode shadowCastingMode;public bool receiveShadows;}
 public class GameObject{public bool activeSelf=true;public bool destroyed;public void SetActive(bool a)=>activeSelf=a;public T AddComponent<T>() where T:new()=>new();}
 public class Transform{
  public GameObject gameObject=new();public V position,localScale;public Quaternion rotation;
  public void SetPositionAndRotation(V p,Quaternion q){position=p;rotation=q;}
  public void LookAt(V p){}
 }
 public class Camera{public Transform transform=new();public float farClipPlane=160,fieldOfView=48,nearClipPlane=.07f;}
 namespace Rendering{public enum ShadowCastingMode{Off,On}}
}
public static class Form{
 public static Transform Node(string name,Transform parent,V pos)=>new(){position=parent.position+pos};
}
// In the actual script View is used as a Unity Quaternion. A fixture
// orientation with identical no-op vector rotation suffices for camera tests.
public struct TestView {public static V operator*(TestView q,V v)=>v;}
public partial class Pass {
 Transform transform=new(),hero=new(){position=new V(15,0,-31)};
 Camera cam=new();Material earth=new();
 class Mob{}
 class Life{public int quarryReady;} Life life=new();
 bool CommissionAvailable=>false; // Fixture has no economy; actual HUD tested in Unity/WebGL.
 class Save{public float cash=55;} Save state=new();
 object roomLayout,pin;
 bool walletOpen,InQuarry,CanEnterQuarry=true,autoFight=true,inspect,aboard,drag,touchHeld;
 bool Ready=true;
 float visitWait,lift,orbit,rollRequest,jumpRequest,attackRequest,stance,rollRecovery,freeze,cool,touchUntil;
 V velocity;
 int chain,impacts,attackFinger,moveFinger,hotbarFinger,lookFinger,trial,page,hp=100;
 readonly float W=1558,Ht=720,scale=1,padL=0,padB=0;
 Vector2 stick,anchor,rollPos=new(335,104),jumpPos=new(113,319),attackPos=new(137,124);
 const int TouchRoll=1,TouchJump=2,TouchAttack=3;
 Color night,cream,gold,mint;
 TestView View=>new();
 Transform[] shade={new(),new()};Renderer[] bands={new()};
 enum Act{Idle}
 string message,Click;V mineReturn;
 int destroyed;
 void ApplyCapitalLighting(bool enabled,bool disableShadows=false){}
 void LoadCapitalTrees(GrandCapitalFullData.Manifest m,Transform t){}
 GrandCapitalData.Part FilterCapitalTrees(GrandCapitalFullData.MeshPart q,GrandCapitalData.Part p)=>p;
 void FinishCapitalTrees(){}
 void ReleaseCapitalTrees(){}
 // Rendering and source garden masks are validated independently in real Unity QA.
 void LoadCapitalGardens(GrandCapitalFullData.Manifest m,Transform t){}
 void FinishCapitalGardens(){}
 void ReleaseCapitalGardens(){}
 void LoadCapitalLampBodies(GrandCapitalFullData.Manifest m,Transform t){}
 void FinishCapitalLampBodies(){}
 void ReleaseCapitalLampBodies(){}
 void Talk(string s){message=s;}
 void CancelGarden(){}void CancelFishing(){}void Halt(){}void ResetTideSkill(bool b){}void ResetGaleSkill(bool b){}
 void Play(Act a,float t){}void Sample(float dt,float rate){}
 void EnterQuarry(){mineReturn=hero.position;InQuarry=true;CapitalMineVisibility(true);}
 void StubExitMine(){InQuarry=false;hero.position=mineReturn;CapitalMineVisibility(false);}
 void Follow(){if(CapitalExploring)CapitalCamera(hero.position);}
 void Destroy(GameObject o){o.destroyed=true;}
 void Destroy(Material m){}
 void Destroy(Mesh m){m.destroyed=true;destroyed++;}
 static V Flat(V v)=>new(v.x,0,v.z);
 string Coins(float v)=>v.ToString();
 int Seconds(int v)=>0;
 void Box(Rect r,Color c,float radius){}
 void Text(string s,float x,float y,int size,Color c,bool center=false,float w=340){}
 bool Btn(float x,float y,float w,float h,string title,bool on=false){if(Click==title){Click=null;return true;}return false;}
 void DrawTouchJoystick(Vector2 c,float r,Vector2 dir,bool active){}
 bool Circle(float x,float y,float r,int symbol,bool held=false,float remaining=0)=>false;
 void RequestRoll(float f){}void RequestJump(float f){}void Strike(){}
 static int checks;
 static void Verify(bool yes,string desc){checks++;if(!yes)throw new Exception("controller: "+desc);}
 void Walk(float x,float z){
  V target=CapitalOrigin+new V(x,0,z);
  for(int i=0;i<2400;i++){
   V d=Flat(target-hero.position);float len=d.magnitude;if(len<.07f)break;CapitalTravel(d*Math.Min(1,.32f/len));
  }
  Verify(Flat(target-hero.position).magnitude<.1f,"actual travel "+x+","+z);Follow();
 }
 public static int VerifyCapitalController(string root){
  Resources.Root=root;Resources.Fail=true;var p=new Pass();V old=p.hero.position;
  Verify(!p.EnterCapital()&&!p.capitalActive&&V.Distance(old,p.hero.position)<.001f,"missing resource does not move player");
  Resources.Fail=false;Verify(p.EnterCapital()&&p.CapitalExploring&&p.capitalMeshes.Count==61&&p.capitalRoot.gameObject.activeSelf,"load all 61 native mesh objects");
  Verify(!p.autoFight&&p.cam.farClipPlane==320&&p.cam.nearClipPlane==.07f&&p.cam.fieldOfView==48&&p.state.cash==55,"entry state/unchanged purse");
  Verify(p.capitalNearIndex==0&&p.capitalNearMeshes.Count==8&&!p.capitalFarObjects[9].activeSelf,"actual near gate replaces far batch");
  Verify(!p.CapitalEnterMine(),"reject dungeon away from entrance");
  p.Walk(0,-118);p.Walk(-80,-118);p.Walk(-80,-116);V returnPos=p.hero.position;
  Verify(p.capitalNearIndex==2&&p.capitalNearMeshes.Count==8&&p.capitalFarObjects[9].activeSelf&&!p.capitalFarObjects[24].activeSelf,"only mine near loaded and gate reverted far");
  p.Click="进入矿洞";p.CapitalHUD();
  Verify(p.InQuarry&&!p.CapitalExploring&&!p.capitalRoot.gameObject.activeSelf&&p.cam.farClipPlane==160&&p.cam.nearClipPlane==.07f&&p.cam.fieldOfView==48,"HUD enters existing mine interface and hides capital");
  p.StubExitMine();Verify(p.CapitalExploring&&p.capitalRoot.gameObject.activeSelf&&V.Distance(returnPos,p.hero.position)<.001f,"restore capital after mine interface");
  Verify(p.state.cash==55,"no capital reward or currency mutation");
  p.Walk(-80,-118);p.Walk(0,-118);p.Walk(0,-112);p.Click="返回白帆码头";p.CapitalHUD();
  Verify(!p.capitalActive&&p.capitalRoot==null&&p.capitalGrid==null&&p.destroyed>=40&&p.capitalNearMeshes.Count==0&&p.capitalFarObjects.Count==0&&V.Distance(old,p.hero.position)<.001f,"return via arrival and release all native meshes");
  Verify(p.autoFight&&p.cam.farClipPlane==160&&p.cam.nearClipPlane==.07f&&p.cam.fieldOfView==48&&Math.Abs(RenderSettings.fogDensity-.022f)<.0001f,"original camera settings restored");
  Verify(p.EnterCapital(),"re-entry loads fresh meshes");
  p.Walk(0,-67);p.Walk(0,-62);p.Walk(0,-42);p.Walk(0,-34);p.Walk(-57,-42);p.Walk(-63,-22);p.Walk(-105,-16);p.Walk(-105,-2);
  Verify(p.capitalNearIndex==3&&p.capitalNearMeshes.Count==7&&p.capitalGlowMaterial!=null&&!p.capitalFarObjects[32].activeSelf,"rune near geometry and separate FX");
  p.Walk(-105,-16);p.Walk(-63,-22);p.Walk(-57,-42);p.Walk(0,-34);p.Walk(0,0);p.Walk(0,40);p.Walk(0,72);p.Walk(0,80.5f);p.Walk(0,88);p.Walk(0,99.5f);
  Verify(p.capitalNearIndex==4&&p.capitalNearMeshes.Count==12&&p.capitalGlowMaterial==null&&!p.capitalFarObjects[38].activeSelf&&p.capitalFarObjects[32].activeSelf,"sanctuary actual entry and single close geometry");
  p.Walk(0,88);p.Walk(0,80.5f);p.Walk(0,77);p.Walk(-59,73.3f);p.Walk(-81,73.3f);p.Walk(-84,73);p.Walk(-84,78);p.Walk(-84,96);
  Verify(p.capitalNearIndex==5&&p.capitalNearMeshes.Count==11&&p.capitalGlowMaterial==null&&!p.capitalFarObjects[50].activeSelf&&p.capitalFarObjects[38].activeSelf&&p.state.cash==55,"academy entry and sanctuary far restored");
  p.Walk(-84,78);p.Walk(-84,73);p.Walk(-81,73.3f);p.Walk(-59,73.3f);p.Walk(0,77);
  Verify(p.capitalNearIndex==4&&p.capitalFarObjects[50].activeSelf,"academy exit and near range restored");
  p.Walk(0,72);p.Walk(0,40);p.Walk(0,0);p.Walk(57.5f,0);
  Verify(p.CapitalNear(CapitalPortalFront,2),"portal reached from actual grid movement");
  Verify(p.capitalNearIndex==1&&p.capitalNearMeshes.Count==8&&p.capitalGlowMaterial!=null&&!p.capitalFarObjects[17].activeSelf,"actual near portal and original effect loaded");
  p.Click="返回白帆码头";p.CapitalHUD();Verify(!p.capitalActive&&p.destroyed>=80&&p.capitalNearMeshes.Count==0,"portal returns to original dock");
  var fallback=new Pass();Verify(fallback.EnterCapital()&&fallback.capitalNearIndex==0,"fallback fixture gate loads");
  Resources.Fail=true;fallback.Walk(0,-118);fallback.Walk(-80,-118);fallback.Walk(-80,-116);
  Verify(fallback.capitalNearIndex==-1&&fallback.capitalNearFailed[2]&&fallback.capitalNearMeshes.Count==0&&fallback.capitalFarObjects[24].activeSelf,"missing near pack leaves verified far geometry");
  Resources.Fail=false;Verify(fallback.LeaveCapital(),"fallback still allows return to harbor");
  var fxFallback=new Pass();Verify(fxFallback.EnterCapital(),"FX fallback enters");
  Resources.NoShader=true;fxFallback.ReleaseCapitalNear();
  Verify(fxFallback.LoadCapitalNear(3)&&fxFallback.capitalNearIndex==3&&fxFallback.capitalNearMeshes.Count==6&&fxFallback.capitalGlowMaterial==null&&!fxFallback.capitalFarObjects[32].activeSelf,"unsupported transparent shader omits only rune effect, not architecture");
  Resources.NoShader=false;fxFallback.ReleaseCapitalNear();Verify(fxFallback.LoadCapitalNear(3)&&fxFallback.capitalNearMeshes.Count==7&&fxFallback.capitalGlowMaterial!=null,"FX restored when supported");
  Verify(fxFallback.LeaveCapital(),"FX fallback returns to harbor");
  return checks;
 }
}
