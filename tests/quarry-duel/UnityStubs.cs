// Narrow test doubles for compiling and exercising the encounter controller.
// These intentionally do not render, animate Unity rigs, simulate collisions,
// reproduce timing, or verify the real WebGL runtime.
using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using Q=System.Numerics.Quaternion;
using N=System.Numerics.Vector3;
namespace UnityEngine {
 public struct Vector3 {
  public float x,y,z;
  public Vector3(float X,float Y,float Z){x=X;y=Y;z=Z;}
  public static Vector3 zero=>new(0,0,0); public static Vector3 one=>new(1,1,1);
  public static Vector3 right=>new(1,0,0);public static Vector3 left=>new(-1,0,0); public static Vector3 up=>new(0,1,0);public static Vector3 down=>new(0,-1,0); public static Vector3 forward=>new(0,0,1); public static Vector3 back=>new(0,0,-1);
  public float sqrMagnitude=>x*x+y*y+z*z; public float magnitude=>(float)Math.Sqrt(sqrMagnitude);
  public Vector3 normalized=>magnitude<.000001f?zero:this*(1/magnitude);
  public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
  public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
  public static Vector3 operator-(Vector3 a)=>new(-a.x,-a.y,-a.z);
  public static Vector3 operator*(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);
  public static Vector3 operator*(float b,Vector3 a)=>a*b;
  public static Vector3 operator/(Vector3 a,float b)=>a*(1/b);
  public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
  public static Vector3 Cross(Vector3 a,Vector3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
  public static Vector3 MoveTowards(Vector3 a,Vector3 b,float max)=>(b-a).magnitude<=max?b:a+(b-a).normalized*max;
  public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
  public static Vector3 Min(Vector3 a,Vector3 b)=>new(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Min(a.z,b.z));
  public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t);
  public static Vector3 ClampMagnitude(Vector3 a,float max)=>a.magnitude>max?a.normalized*max:a;
 }
 public struct Vector4{public float x,y,z,w;public Vector4(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;}public static Vector4 zero=>new();}
 public struct Vector2{public Vector2(float x,float y){}}
 public struct Vector2Int {public int x,y;public Vector2Int(int x,int y){this.x=x;this.y=y;}}
 public struct Quaternion {
  readonly Q q;
  Quaternion(Q value){q=Q.Normalize(value);}
  public static Quaternion AngleAxis(float angle,V axis)=>new(Q.CreateFromAxisAngle(N.Normalize(new N(axis.x,axis.y,axis.z)),angle*Mathf.Deg2Rad));
  public static Quaternion identity=>new(Q.Identity);
  public static Quaternion Euler(float x,float y,float z)=>new(Q.CreateFromYawPitchRoll(y*Mathf.Deg2Rad,x*Mathf.Deg2Rad,z*Mathf.Deg2Rad));
  public static Quaternion LookRotation(V v)=>Euler(0,MathF.Atan2(v.x,v.z)*Mathf.Rad2Deg,0);
  public static Quaternion Inverse(Quaternion v)=>new(Q.Conjugate(v.q));
  public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>new(Q.Slerp(a.q,b.q,Mathf.Clamp01(t)));
  public static Quaternion RotateTowards(Quaternion a,Quaternion b,float d){
   float angle=2*MathF.Acos(Math.Min(1,Math.Abs(Q.Dot(a.q,b.q))))*Mathf.Rad2Deg;
   return angle<=d?b:Slerp(a,b,d/angle);
  }
  public static Quaternion FromToRotation(V from,V to){
   V a=from.normalized,b=to.normalized,c=V.Cross(a,b);float w=1+V.Dot(a,b);
   if(w<1e-6f)return AngleAxis(180,V.Cross(a,Math.Abs(a.y)<.9f?V.up:V.right));
   return new(new Q(c.x,c.y,c.z,w));
  }
  public static Quaternion operator*(Quaternion a,Quaternion b)=>new(a.q*b.q);
  public static V operator*(Quaternion q,V v){N n=N.Transform(new N(v.x,v.y,v.z),q.q);return new(n.X,n.Y,n.Z);}
 }
 public struct Color32{public Color32(byte r,byte g,byte b,byte a){} public static implicit operator Color32(Color c)=>new();}
 public struct Color{public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}public static Color black=>new(0,0,0);public static Color Lerp(Color a,Color b,float t)=>new(Mathf.Lerp(a.r,b.r,t),Mathf.Lerp(a.g,b.g,t),Mathf.Lerp(a.b,b.b,t),Mathf.Lerp(a.a,b.a,t));public static Color operator*(Color a,float t)=>new(a.r*t,a.g*t,a.b*t,a.a*t);}
 public struct Rect{public Rect(float x,float y,float w,float h){}}
 public class Shader {public bool isSupported=true;}
 public class Texture2D {public string name;}
 public class TextAsset {public byte[] bytes;}
 public struct Matrix4x4{public static Matrix4x4 operator*(Matrix4x4 a,Matrix4x4 b)=>new();}
 public struct BoneWeight{public int boneIndex0;public float weight0;}
 public struct Bounds{public Bounds(V center,V size){}}
 public enum SkinQuality{Bone1}
 public class Material{public void SetTexture(string name,Texture2D texture){}public string name;readonly System.Collections.Generic.Dictionary<string,float> values=new();public void SetFloat(string n,float v)=>values[n]=v;public float GetFloat(string n)=>values.TryGetValue(n,out var v)?v:0;public Material(){}public Material(Shader s){}public Texture2D mainTexture;public void SetColor(string n,Color c){} readonly System.Collections.Generic.Dictionary<string,Vector4> vec=new();public void SetVector(string n,Vector4 v)=>vec[n]=v;public Vector4 GetVector(string n)=>vec.TryGetValue(n,out var v)?v:Vector4.zero;}
 public static class Debug{public static void Log(string s)=>Console.WriteLine(s);public static void LogWarning(string s)=>Console.WriteLine(s);public static void LogError(string s)=>Console.WriteLine(s);}
 public static class Resources{
  public static bool NaturalEnabled;
  public static T Load<T>(string path) where T:class{
   if(!NaturalEnabled)return null;
   var root=System.IO.Path.Combine(Environment.CurrentDirectory,"SkyportUnity","Assets","Resources",path);
   if(typeof(T)==typeof(TextAsset)&&System.IO.File.Exists(root+".bytes"))return new TextAsset{bytes=System.IO.File.ReadAllBytes(root+".bytes")} as T;
   if(typeof(T)==typeof(Shader)&&System.IO.File.Exists(root+".shader"))return new Shader() as T;
   if(typeof(T)==typeof(Texture2D)&&System.IO.File.Exists(root+".png"))return new Texture2D{name=System.IO.Path.GetFileName(root)} as T;
   return null;
  }
 }
 public class Mesh{
  public void RecalculateTangents(){}
  public string name;public Rendering.IndexFormat indexFormat;public V[] vertices,normals;public Color[] colors;public Color32[] colors32;public Vector2[] uv;public int[] triangles;
  public BoneWeight[] boneWeights;public Matrix4x4[] bindposes;public int subMeshCount;
  public void SetTriangles(int[] indices,int submesh,bool bounds){}
  public void RecalculateBounds(){} public void MarkDynamic(){}public void RecalculateNormals(){}public void SetVertices(System.Collections.Generic.List<V> v)=>vertices=v.ToArray();public void SetUVs(int channel,System.Collections.Generic.List<Vector2> v)=>uv=v.ToArray();public void SetColors(System.Collections.Generic.List<Color> v)=>colors=v.ToArray();public void SetTriangles(System.Collections.Generic.List<int> v,int submesh)=>triangles=v.ToArray();
 }
 public class MeshFilter {public Mesh sharedMesh=new();}
 public static class Time{public static float deltaTime=.05f,unscaledDeltaTime=.05f,unscaledTime=0;}
 public enum KeyCode{Q,E,R}
 public static class Input{public static bool rightMouse;public static bool GetMouseButton(int n)=>n==1&&rightMouse;public static bool GetKey(KeyCode k)=>false;public static bool GetKeyDown(KeyCode k)=>false;}
 public static class Mathf {
  public static float Clamp(float x,float a,float b)=>System.Math.Clamp(x,a,b);
  public const float Rad2Deg=57.29578f;
  public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
  public static float LerpAngle(float a,float b,float t)=>a+MathF.IEEERemainder(b-a,360)*Clamp01(t);
  public const float Deg2Rad=0.017453293f; public static float Tan(float angle)=>System.MathF.Tan(angle);
  public const float PI=(float)Math.PI;
  public static float Max(float a,float b)=>Math.Max(a,b);public static float Min(float a,float b)=>Math.Min(a,b);
  public static float Abs(float a)=>Math.Abs(a);
  public static int Min(int a,int b)=>Math.Min(a,b);
  public static int Max(int a,int b)=>Math.Max(a,b);
  public static int Clamp(int a,int lo,int hi)=>Math.Clamp(a,lo,hi);
  public static int CeilToInt(float a)=>(int)Math.Ceiling(a);
  public static float Repeat(float a,float b)=>a-(float)Math.Floor(a/b)*b;
  public static float MoveTowards(float a,float b,float step)=>Math.Abs(b-a)<=step?b:a+Math.Sign(b-a)*step;
  public static float SmoothStep(float a,float b,float t){t=Clamp01(t);return Lerp(a,b,t*t*(3-2*t));}
  public static float Clamp01(float a)=>Math.Clamp(a,0,1);
  public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
  public static float Exp(float a)=>MathF.Exp(a);
  public static float Sin(float a)=>(float)Math.Sin(a);
  public static float Cos(float a)=>(float)Math.Cos(a);
 }
 public class GameObject {public bool activeSelf=true;public void SetActive(bool a)=>activeSelf=a;public T AddComponent<T>() where T:new()=>new T();}
 public enum CameraClearFlags {Skybox,SolidColor}
 public class Camera{public Transform transform=new();public Color backgroundColor;public CameraClearFlags clearFlags;}
 public class MaterialPropertyBlock{public void SetFloat(int id,float value){}}
 public class Renderer {public void SetPropertyBlock(MaterialPropertyBlock value){}public Rendering.ShadowCastingMode shadowCastingMode;public bool receiveShadows;}
 public class MeshRenderer:Renderer{public Material sharedMaterial;public bool enabled;}
 public class SkinnedMeshRenderer:Renderer{public Mesh sharedMesh;public Transform[] bones;public Transform rootBone;public Material[] sharedMaterials;public SkinQuality quality;public Bounds localBounds;public bool updateWhenOffscreen;}
 public class Transform {
  public static implicit operator bool(Transform t)=>t!=null;
  public V TransformPoint(V p)=>position+rotation*p;
  public V TransformDirection(V d)=>rotation*d;
  readonly Renderer renderer=new();
  readonly MeshFilter meshFilter=new();
  readonly Transform parent;
  public string name="";public Transform(Transform p=null){parent=p;}
  public Matrix4x4 worldToLocalMatrix,localToWorldMatrix;public V localPosition,localScale=V.one;
  public V position {get=>parent==null?localPosition:parent.TransformPoint(localPosition);set=>localPosition=parent==null?value:parent.InverseTransformPoint(value);}
  public Quaternion localRotation=Quaternion.identity;
  public Quaternion rotation {get=>parent==null?localRotation:parent.rotation*localRotation;set=>localRotation=parent==null?value:Quaternion.Inverse(parent.rotation)*value;}
  public V forward=>rotation*V.forward;public V InverseTransformPoint(V p)=>Quaternion.Inverse(rotation)*(p-position);
  public GameObject gameObject=new();
  public void LookAt(V pos){}
  public T GetComponent<T>() where T:class=>typeof(T)==typeof(MeshFilter)?meshFilter as T:renderer as T;
  public T[] GetComponentsInChildren<T>(bool includeInactive) where T:class=>GetComponent<T>() is T v?new[]{v}:Array.Empty<T>();
 }
 namespace Rendering{public enum ShadowCastingMode{Off}public enum IndexFormat{UInt16,UInt32}}
}
public class Form {
 public System.Collections.Generic.List<V> pts=new();
 public static Color Hex(int rgb)=>new();
 public static Transform Node(string name,Transform parent,V p)=>new(parent){name=name,localPosition=p};
 public void Quad(V a,V b,V c,V d,Color co){}
 public void Block(V p,V s,Color c,Quaternion q=default){}
 public void Beam(V a,V b,float w,Color c){}
 public void RoundProp(V p,V s,Color c,int n,float rough=0,Quaternion q=default){}
 public void PropPipe(V a,V b,float ra,float rb,Color c,int n){}
 public Transform Finish(string name,Transform parent,Material m)=>new(parent){name=name};
}
