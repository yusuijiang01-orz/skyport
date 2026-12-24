using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using static Form;
using V=UnityEngine.Vector3;

public static class MioImport {
 const string dest="Assets/Resources/Mio/";
 const string source="Assets/Editor/MioSource/";
 static T Store<T>(T item,string path) where T:UnityEngine.Object{
  var old=AssetDatabase.LoadAssetAtPath<T>(dest+path);
  if(old==null){AssetDatabase.CreateAsset(item,dest+path);return item;}
  EditorUtility.CopySerialized(item,old);EditorUtility.SetDirty(old);return old;
 }
 public static void Convert(){
  if(!AssetDatabase.IsValidFolder("Assets/Resources/Mio"))AssetDatabase.CreateFolder("Assets/Resources","Mio");
  using var br=new BinaryReader(new BufferedStream(File.OpenRead(source+"MioRig.bytes"),65536));
  int I()=>br.ReadInt32();
  float F()=>br.ReadSingle();
  V Vec()=>new V(F(),F(),F());
  string Str(){var s="";char c;while((c=br.ReadChar())!=0)s+=c;return s;}
  var model=new GameObject("Mio").transform;
  var bones=new Transform[I()];
  var binds=new Matrix4x4[bones.Length];
  for(int i=0;i<bones.Length;i++){
   var n=Str();int p=I();
   var t=bones[i]=Node(n,p==-1?model:bones[p],Vec());
   t.localRotation=new Quaternion(F(),F(),F(),F());
   binds[i]=t.worldToLocalMatrix;
  }
  var mesh=new Mesh{name="Mio",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
  int count=I();V[] vertex=new V[count],normal=new V[count];Color32[] color=new Color32[count];
  Vector2[] uv=new Vector2[count];var weight=new BoneWeight[count];
  for(int i=0;i<count;i++){
   vertex[i]=Vec();normal[i]=Vec();uv[i]=new Vector2(F(),F());
   color[i]=new Color32(br.ReadByte(),br.ReadByte(),br.ReadByte(),255);
   weight[i]=new BoneWeight{
    boneIndex0=br.ReadByte(),weight0=F(),boneIndex1=br.ReadByte(),weight1=F(),
    boneIndex2=br.ReadByte(),weight2=F(),boneIndex3=br.ReadByte(),weight3=F()};
  }
  mesh.vertices=vertex;mesh.normals=normal;mesh.colors32=color;mesh.uv=uv;
  mesh.boneWeights=weight;mesh.bindposes=binds;mesh.subMeshCount=2;
  var mats=new Material[2];
  for(int j=0;j<2;j++){
   int[] tri=new int[I()];for(int i=0;i<tri.Length;i++)tri[i]=I();
   mesh.SetTriangles(tri,j);
   var mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Valley.shader"));
   mat.name=j==0?"Mio":"Knit";mat.SetFloat("_Mode",3);
   if(j==1)mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/MioKnit.png");
   mats[j]=Store(mat,mat.name+".mat");
  }
  var renderer=model.gameObject.AddComponent<SkinnedMeshRenderer>();
  renderer.bones=bones;renderer.rootBone=bones[0];renderer.sharedMaterials=mats;
  renderer.sharedMesh=Store(mesh,"Mio.asset");renderer.localBounds=new Bounds(V.up*.85f,V.one*4);
  model.gameObject.AddComponent<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;
  Transform hand=Array.Find(bones,t=>t.name=="Hand.R");
  V forward=Vec(),up=Vec();
  Transform grip=Node("Grip",hand,Vector3.up*.055f);
  grip.localRotation=Quaternion.LookRotation(forward,up);
  PrefabUtility.SaveAsPrefabAsset(model.gameObject,dest+"Mio.prefab");
  string[] paths=new string[I()];
  for(int i=0;i<paths.Length;i++)paths[i]=AnimationUtility.CalculateTransformPath(bones[I()],model);
  int clips=I();
  for(int a=0;a<clips;a++){
   string title=Str();int frames=I(),width=3+paths.Length*4;
   var clip=new AnimationClip{name=title,frameRate=30};
   var curves=new AnimationCurve[width];var bind=new EditorCurveBinding[width];
   for(int i=0;i<width;i++){
    curves[i]=new AnimationCurve();
    bind[i]=EditorCurveBinding.FloatCurve(i<3?paths[0]:paths[(i-3)/4],typeof(Transform),i<3?"m_LocalPosition."+"xyz"[i]:"m_LocalRotation."+"xyzw"[(i-3)%4]);
   }
   var distance=new AnimationCurve();
   var prev=new float[width];
   for(int frame=0;frame<frames;frame++){
    var r=Vec();distance.AddKey(frame/30f,r.z);
    for(int j=0;j<3;j++)curves[j].AddKey(frame/30f,F());
    for(int j=3;j<width;j+=4){
     var q=new Quaternion(F(),F(),F(),F());
     float dot=0;for(int k=0;k<4;k++)dot+=prev[j+k]*q[k];
     for(int k=0;k<4;k++)curves[j+k].AddKey(frame/30f,prev[j+k]=q[k]*(dot<0?-1:1));
    }
   }
   AnimationUtility.SetEditorCurves(clip,bind,curves);
   clip.EnsureQuaternionContinuity();
   var settings=AnimationUtility.GetAnimationClipSettings(clip);
   settings.loopTime=title=="Walk"||title=="Run"||title=="Sprint"||title=="Idle"||title=="Guard"||title=="Air";
   AnimationUtility.SetAnimationClipSettings(clip,settings);
   Store(clip,title+".anim");
   var motion=ScriptableObject.CreateInstance<Travel>();motion.name=title+"Travel";motion.z=distance;
   Store(motion,motion.name+".asset");
  }
  if(br.BaseStream.Position!=br.BaseStream.Length)throw new InvalidDataException();
  UnityEngine.Object.DestroyImmediate(model.gameObject);
  AssetDatabase.SaveAssets();
  Debug.Log($"Mio imported {count} vertices, {bones.Length} bones, {clips} clips.");
 }
}


