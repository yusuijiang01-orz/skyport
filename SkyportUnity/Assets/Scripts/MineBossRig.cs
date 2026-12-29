using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
using Rules=QuarryDuelRules;

// Native rigid-skin conversion of the Blender originals. Bone head pivots
// retain the authored hierarchy; unit-weight vertices remain rigid armor.
public partial class Pass {
 sealed class MineBossRig {
  public Transform root;
  public SkinnedMeshRenderer surface;
  public bool beast,quartz; public string key; public bool Astra=>key!=null&&key.StartsWith("astra-",StringComparison.Ordinal);
  public float footprintRadius;
  public readonly Dictionary<string,V> rest=new();
  public readonly Dictionary<string,V> partMin=new();
  public V PawTipOffset(string side){
   if(!quartz)return new V(0,-.197f,-.447f);
   string name="fore_"+side+"_paw";var d=partMin[name]-rest[name];return new V(0,d.y,d.z);
  }
  public float PawSole(string name,float legacy)=>quartz?rest[name].y-partMin[name].y:legacy;
  public readonly Dictionary<string,Transform> joints=new();
  public void Rotate(string name,float x=0,float y=0,float z=0){
   if(joints.TryGetValue(name,out var t))t.localRotation=Quaternion.Euler(x,y,z);
  }
  public void Reset(){foreach(var t in joints.Values)t.localRotation=Quaternion.identity;}
  public void CrackArmor()=>Fracture(1);
  public void Fracture(float amount){foreach(var m in surface.sharedMaterials)m.SetFloat("_Broken",amount);}
  public void BeastPose(Rules.Move move,float u,float impact,Rules.Move last,int claw,int lastClaw,float t,bool exposed){
   Reset();
   float gait=move==Rules.Move.Charge?Sin(t*24):Sin(t*3)*.14f;
   Rotate("fore_L_upper",gait*31);Rotate("fore_R_upper",-gait*31);
   Rotate("hind_R_upper",gait*27);Rotate("hind_L_upper",-gait*27);
   Rotate("fore_L_shin",Max(0,-gait)*24);Rotate("fore_R_shin",Max(0,gait)*24);
   Rotate("hind_L_shin",Max(0,gait)*20);Rotate("hind_R_shin",Max(0,-gait)*20);
   for(int k=1;k<=4;k++)Rotate("tail_0"+k,0,Sin(t*2-k*.7f)*9);
   Rotate("head",Sin(t*2)*2);
   float load=MineBossMotion.Load(u),strike=MineBossMotion.Contact(u);
   if(move==Rules.Move.ChargeWarning){
    Rotate("chest",-11*load);Rotate("neck",-18*load);Rotate("head",7*load);
    Rotate("fore_L_upper",18*load);Rotate("fore_R_upper",18*load);
    Rotate("jaw",18*load);
   }else if(move==Rules.Move.Charge){
    Rotate("neck",-15);Rotate("head",-12);Rotate("jaw",12);
   }else if(move==Rules.Move.SweepWarning){
    string s=claw%2==0?"L":"R";float sign=claw%2==0?1:-1;
    Rotate("chest",4*load,sign*(13*load-24*strike));
    Rotate("fore_"+s+"_upper",66*load-28*strike,sign*(-18*load+26*strike),sign*(24*load-9*strike));
    Rotate("fore_"+s+"_shin",22*load-10*strike);Rotate("head",5*load,-sign*12*load);Rotate("jaw",9*load);
   }else if(move==Rules.Move.SlamWarning){
    Rotate("chest",18*load-24*strike);Rotate("head",19*load-17*strike);Rotate("jaw",31*load);
    Rotate("fore_L_upper",63*load-32*strike);Rotate("fore_R_upper",63*load-32*strike);
    Rotate("fore_L_shin",24*load);Rotate("fore_R_shin",24*load);
   }else if(move==Rules.Move.Recovery){
    Rotate("neck",exposed?-21:-8);Rotate("head",exposed?-25:-10);Rotate("jaw",exposed?25:8);
    Rotate("chest",exposed?-9:-4);
   }
   if(impact>0&&last!=Rules.Move.Charge){
    float q=Clamp01(impact/.16f);
    if(last==Rules.Move.SweepWarning){
     string s=lastClaw%2==0?"L":"R";
     Rotate("fore_"+s+"_upper",-28*q,0,(lastClaw%2==0?1:-1)*-12*q);Rotate("neck",-8*q);
    }else{Rotate("chest",-19*q);Rotate("fore_L_upper",-22*q);Rotate("fore_R_upper",-22*q);Rotate("head",-12*q);}
   }
  }
  public void DwarfPose(int attack,int chain,float u,float impact,float t,bool moving,bool exposed){
   Reset();
   float gait=moving?Sin(t*9)*24:Sin(t*2)*1.4f;
   Rotate("thigh.L",gait);Rotate("thigh.R",-gait);
   Rotate("shin.L",Max(0,-gait)*.55f);Rotate("shin.R",Max(0,gait)*.55f);
   Rotate("upper_arm.L",moving?-gait*.5f:5);Rotate("upper_arm.R",moving?gait*.5f:6);
   Rotate("head",Sin(t*2)*1.5f);
   float a=MineBossMotion.Load(u),b=MineBossMotion.Contact(u);
   if(attack>=0){
    bool shield=attack==1&&chain==0;
    if(shield){
     Rotate("chest",8*a,15*a-12*b);Rotate("upper_arm.L",73*a+18*b,8*a,-13*a);
     Rotate("forearm.L",35*a-9*b);Rotate("upper_arm.R",13*a);
    }else if(attack==2||attack==1&&chain==2){
     Rotate("chest",12*a-16*b);Rotate("upper_arm.R",145*a+25*b,0,-10*a);
     Rotate("forearm.R",31*a-15*b);Rotate("upper_arm.L",35*a);
    }else{
     Rotate("chest",5*a,28*a-35*b);Rotate("upper_arm.R",97*a+30*b,26*a-34*b,-29*a+20*b);
     Rotate("forearm.R",40*a-28*b);Rotate("upper_arm.L",24*a);
    }
   }
   if(impact>0){float q=Clamp01(impact/.16f);Rotate("chest",-10*q,-18*q);Rotate("upper_arm.R",48*q,0,14*q);}
   else if(exposed&&attack<0){Rotate("chest",-9);Rotate("head",-16);Rotate("upper_arm.R",12);}
  }
 }
 static V RigVector(BinaryReader r)=>new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 MineBossRig LoadMineBoss(Transform parent,bool beast){
  // Keep original asset as a fallback while new Quartz is validated.
  if(!beast)return LoadMineRig(parent,"astra-hearthguard")??LoadMineRig(parent,"dwarf");
  var rig=LoadMineRig(parent,"quartz");
  if(rig==null){Debug.LogWarning("QUARTZ_RIG_FALLBACK_ORIGINAL");return LoadMineRig(parent,"beast");}
  Debug.Log("QUARTZ_RIG_READY 18 bones 19318 triangles");return rig;
 }
 MineBossRig LoadMineRig(Transform parent,string key){
  bool quartz=key=="quartz",beast=key=="beast"||quartz,astra=key.StartsWith("astra-",StringComparison.Ordinal),crawler=key=="crawler"||key=="astra-jade"||key=="astra-suncrown";
  var raw=Resources.Load<TextAsset>("MineBosses/"+key);
  var shader=Resources.Load<Shader>("MineBosses/MineBossLit");
  if(raw==null||shader==null||!shader.isSupported){Debug.LogError("Missing MineBosses/"+key+" resource/shader");return null;}
  Transform model=null;Mesh mesh=null;var mats=new List<Material>();
  try{
   using var r=new BinaryReader(new MemoryStream(raw.bytes,false));
   if(r.ReadUInt32()!=0x31424b53)throw new InvalidDataException("SKB1");
   int nb=r.ReadInt32(),nm=r.ReadInt32(),nv=r.ReadInt32(),nt=r.ReadInt32();
   int expectedBones=quartz?18:crawler?(astra?30:17):beast?22:16;
   int expectedTriangles=quartz?19318:crawler?8486:beast?18302:17972;
   switch(key){
    case "astra-ember":expectedBones=17;expectedTriangles=21204;break;
    case "astra-tide":expectedBones=17;expectedTriangles=23176;break;
    case "astra-jade":expectedTriangles=20086;break;
    case "astra-suncrown":expectedTriangles=21122;break;
    case "astra-hearthguard":expectedBones=18;expectedTriangles=30404;break;
   }
   if(nb!=expectedBones||nm<1||nm>16||nv<3||nv>65535||nt!=expectedTriangles)throw new InvalidDataException("boss counts");
   model=Node(crawler?"Rock crawler · original rig":beast?"矿晶巨兽 · Blender 原模":"矮人符文守护者 · Blender 原模",parent,V.zero);
   var rig=new MineBossRig{root=model,beast=beast,quartz=quartz,key=key};
   var bone=new Transform[nb];var head=new V[nb];var binds=new Matrix4x4[nb];
   for(int i=0;i<nb;i++){
    string name=MineString(r);int p=r.ReadInt32();head[i]=RigVector(r);
    if(p>=i||p < -1||rig.joints.ContainsKey(name))throw new InvalidDataException("bone hierarchy");
    bone[i]=Node(name,p<0?model:bone[p],head[i]-(p<0?V.zero:head[p]));rig.joints.Add(name,bone[i]);rig.rest.Add(name,head[i]);
    binds[i]=bone[i].worldToLocalMatrix*model.localToWorldMatrix;
   }
   for(int i=0;i<nm;i++){
    string name=MineString(r),tex=MineString(r);
    V c=RigVector(r),e=RigVector(r);
    var mat=new Material(shader){name=name};mats.Add(mat);
    if(Below&&!astra){
     mat.SetTexture("_Stone",Resources.Load<Texture2D>("NaturalMine/GrottoStone"));
     mat.SetFloat("_MineDetail",beast?1:.54f);
    }
    mat.SetColor("_Tint",new Color(c.x,c.y,c.z,1));
    mat.SetColor("_EmissionTint",new Color(e.x,e.y,e.z,1));
    if(tex.Length>0){var image=Resources.Load<Texture2D>("MineBosses/"+tex);if(image==null)throw new InvalidDataException("missing "+tex);mat.mainTexture=image;}
    // Reuse the authored scanned strata and matched packed normal/roughness
    // already resident in this mine. No additional texture download or rig.
    if(!Below&&beast&&tex=="beast-slate-base"){
     var rock=Resources.Load<Texture2D>("NaturalMine/slate-detail-base");
     var relief=Resources.Load<Texture2D>("NaturalMine/slate-relief");
     if(rock!=null&&relief!=null){
      mat.mainTexture=rock;mat.SetTexture("_RockRelief",relief);
      mat.SetFloat("_RockDetail",name.Contains("horn")||name.Contains("claws")?.42f:.72f);
     }
    }
    if((!Below&&beast&&name.Contains("Crystal")&&!name.Contains("armor"))||(astra&&(name.Contains("Topaz")||name.Contains("Jade"))))mat.SetFloat("_CrystalOptics",1);

   }
   var vertices=new V[nv];var normals=new V[nv];var uv=new Vector2[nv];var weights=new BoneWeight[nv];
   var minPart=new V[nb];for(int i=0;i<nb;i++)minPart[i]=V.one*float.PositiveInfinity;
   for(int i=0;i<nv;i++){
    vertices[i]=RigVector(r);normals[i]=RigVector(r);uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
    int index=r.ReadUInt16();if(index>=nb)throw new InvalidDataException("bone index");
    weights[i]=new BoneWeight{boneIndex0=index,weight0=1};
    minPart[index]=V.Min(minPart[index],vertices[i]);
   }
   for(int i=0;i<nb;i++)if(!float.IsInfinity(minPart[i].y))rig.partMin.Add(bone[i].name,minPart[i]);
   if(quartz)foreach(string prefix in new[]{"fore_L","fore_R","hind_L","hind_R"}){
    if(!rig.partMin.ContainsKey(prefix+"_paw")||!rig.joints.ContainsKey(prefix+"_upper")||!rig.joints.ContainsKey(prefix+"_shin"))throw new InvalidDataException("Quartz limb binding");
   }
   mesh=new Mesh{name=key+" native rigid skin"};
   mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.boneWeights=weights;mesh.bindposes=binds;mesh.subMeshCount=nm;
   int total=0;
   for(int j=0;j<nm;j++){
    int n=r.ReadInt32();if(n<3||n%3!=0||n>nt*3-total)throw new InvalidDataException("triangle count");
    var indices=new int[n];for(int i=0;i<n;i++){indices[i]=r.ReadInt32();if(indices[i]<0||indices[i]>=nv)throw new InvalidDataException("vertex index");}
    mesh.SetTriangles(indices,j,false);total+=n;
   }
   if(total!=nt*3||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("bad mesh length");
   mesh.RecalculateBounds();
   // Actual rest geometry, not the small character capsule. Reserve an
   // additional 35cm for the animated paw swing and torso sway.
   if(quartz){float radius2=0;foreach(var v in vertices)radius2=Max(radius2,v.x*v.x+v.z*v.z);rig.footprintRadius=(float)Math.Sqrt(radius2)+.35f;}
   if(beast)mesh.RecalculateTangents();
   var skin=model.gameObject.AddComponent<SkinnedMeshRenderer>();
   skin.sharedMesh=mesh;skin.bones=bone;skin.rootBone=model;skin.sharedMaterials=mats.ToArray();
   skin.quality=SkinQuality.Bone1;
   skin.localBounds=crawler?new Bounds(V.up*.4f,new V(2.4f,1.8f,2.4f)):new Bounds(V.up*1.15f,new V(5.0f,4.0f,5.5f));
   skin.updateWhenOffscreen=false;skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.receiveShadows=false;
   rig.surface=skin;if(astra)Debug.Log("ASTRA_NATIVE_READY "+key+" "+nb+" bones "+nt+" triangles "+nv+" vertices");return rig;
  }catch(Exception e){
   Debug.LogError("Mine boss "+key+" could not load: "+e.Message);
   if(mesh!=null)Destroy(mesh);foreach(var mat in mats)Destroy(mat);
   if(model!=null){model.gameObject.SetActive(false);Destroy(model.gameObject);}
   return null;
  }
 }
}
