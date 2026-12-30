using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Pass {
 Transform iaiSteel,iaiSaya;
 MeshRenderer iaiSayaRenderer;
 Material iaiMetal,iaiLacquer;
 const float IaiRadius=4.55f,IaiGuard=.10f,IaiLength=.715f;
 static V IaiArc(float s)=>new V(0,IaiRadius*(Cos(s/IaiRadius)-1),IaiRadius*Sin(s/IaiRadius));
 static V IaiTip=>V.forward*IaiGuard+IaiArc(IaiLength);
 void BuildIai(){
  iaiMetal=new Material(Resources.Load<Shader>("IaiMetal"));
  iaiLacquer=new Material(iaiMetal);
  using(var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WPN017Mesh").bytes))){
   iaiSteel=WeaponPart(r,"WPN017 · Katana",iaiMetal);
   iaiSaya=WeaponPart(r,"WPN017 · Saya",iaiLacquer);
  }
  iaiSayaRenderer=iaiSaya.GetComponent<MeshRenderer>();
  BuildIaiLight();
 }
 Transform WeaponPart(BinaryReader r,string label,Material surface){
  var part=Form.Node(label,hero,V.zero);
  int count=r.ReadInt32(),size=r.ReadInt32();
  V[] p=new V[count],n=new V[count];
  var col=new Color32[count];var faces=new int[size];
  V Point()=>new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  for(int i=0;i<count;i++){
   p[i]=Point();n[i]=Point();col[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
  }
  for(int i=0;i<size;i++)faces[i]=r.ReadUInt16();
  var mesh=new Mesh{name=label,vertices=p,normals=n,colors32=col};
  mesh.SetIndices(faces,MeshTopology.Quads,0);
  part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
  part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
  return part;
 }
 void ReleaseIai(){
  if(iaiSteel)Destroy(iaiSteel.GetComponent<MeshFilter>().sharedMesh);
  if(iaiSaya)Destroy(iaiSaya.GetComponent<MeshFilter>().sharedMesh);
  if(iaiMetal)Destroy(iaiMetal);
  if(iaiLacquer)Destroy(iaiLacquer);
  ReleaseIaiLight();
 }
 static float IaiEase(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 void IaiLegs(float sink,float twist,float lean){
  V l=galeFootL.position,r=galeFootR.position;
  Q left=galeFootL.rotation,right=galeFootR.rotation;
  if(iaiMove==IaiMove.Flash){
   float t=current.t;
   float open=IaiEase(.04f,.21f,t)*(1-IaiEase(IaiFinal+.15f,IaiFinal+.49f,t));
   float land=IaiEase(.09f,.23f,t);
   l+=hero.forward*(open*.165f)+V.up*(.085f*Sin(PI*land));
   r-=hero.forward*(open*.156f);
  }
  galeHip.position+=hero.forward*(sink*.26f)-V.up*sink;
  galeSpine.rotation=Q.AngleAxis(twist*.68f,V.up)*Q.AngleAxis(lean,hero.right)*galeSpine.rotation;
  galeChest.rotation=Q.AngleAxis(twist*.32f,V.up)*galeChest.rotation;
  SolveGaleLimb(galeThighL,galeShinL,galeFootL,l,hero.forward-hero.right*.32f);
  SolveGaleLimb(galeThighR,galeShinR,galeFootR,r,hero.forward+hero.right*.18f);
  galeFootL.rotation=left;galeFootR.rotation=right;
 }
 void PoseIai(){
  if(!iaiSteel||!galeHip)return;
  bool action=act==Act.Iai,burst=action&&iaiMove==IaiMove.Flash;
  float t=action?current.t:0,stroke=t-iaiContact;
  float exit=burst?t-IaiFinal:stroke;
  float reach=action?IaiEase(0,.106f,t)*(1-IaiEase(.443f,.569f,exit)):0;
  float draw=action?IaiEase(-.155f,-.056f,stroke)*(1-IaiEase(.279f,.448f,exit)):0;
  float free=action?IaiEase(-.056f,-.006f,stroke)*(1-IaiEase(.188f,.279f,exit)):0;
  float follow=IaiEase(-.045f,.078f,stroke)*(1-IaiEase(.133f,.245f,exit));
  float tilt=0,yaw=0;
  if(action){
   float rise=IaiEase(-.026f,.066f,stroke);
   yaw=Lerp(-42,99,follow);tilt=Lerp(-8,9,follow);
   if(burst){
    IaiStrokePose(t,out yaw,out tilt);
    rise=.55f+.35f*Sin(21*t);
   }
   float sink=reach*(.152f-.065f*rise+.009f*Sin(t*6));
   IaiLegs(sink,reach*Lerp(-32,Clamp(yaw*.29f,-26,32),free),reach*(burst?21:14-rise*5));
  }
  // Keep the mouth and guard coincident in the rest pose. During koiguchi
  // the left arm pulls the saya back as the right arm advances along its arc.
  V hip=galeHip.position;
  V rest=new V(-.197f,.055f,.063f);
  V ready=new V(-.143f,.164f,.112f);
  V pulled=new V(-.285f,.184f,-.272f);
  V socket=V.Lerp(V.Lerp(rest,ready,reach),pulled,draw);
  V back=V.Slerp(new V(-.18f,-.29f,-1).normalized,new V(-.672f,-.18f,-.72f).normalized,Max(draw,reach*.45f));
  V mouth=hip+hero.TransformDirection(socket);
  Q sheath=hero.rotation*Q.LookRotation(back,V.up);
  iaiSaya.SetPositionAndRotation(mouth,sheath);
  float length=draw*(IaiLength+.018f);
  Q bladeQ=sheath*Q.AngleAxis(-length/IaiRadius*Rad2Deg,V.right);
  V grip=mouth+sheath*IaiArc(-length)-bladeQ*V.forward*IaiGuard;
  if(action){
   float angle=yaw*Deg2Rad;
   V slash=hip+hero.TransformDirection(new V(.112f+.26f*Sin(angle),.262f+.162f*Sin(tilt*Deg2Rad),.38f+.093f*Cos(angle)));
   // Approach the clear tip from the left on both extraction and return.
   Q cut=hero.rotation*Q.Euler(-tilt,yaw,-79+tilt*.43f);
   grip=V.Lerp(grip,slash,free);
   bladeQ=Q.Slerp(bladeQ,cut,free);
   V leftTarget=mouth+sheath*V.forward*.046f;
   SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,V.Lerp(galeLeftHand.position,leftTarget,reach),-hero.right-V.up*.5f);
   galeLeftHand.rotation=Q.Slerp(galeLeftHand.rotation,Q.FromToRotation(galeLeftHand.up,sheath*V.back)*galeLeftHand.rotation,reach);
   Q wrist=bladeQ*Q.Inverse(weaponGrip.localRotation);
   V wristTarget=grip-wrist*weaponGrip.localPosition;
   SolveGaleLimb(galeUpper,galeFore,galeHand,V.Lerp(galeHand.position,wristTarget,reach),hero.right*.48f-V.up);
   galeHand.rotation=Q.Slerp(galeHand.rotation,wrist,reach);
   // Once clear, the real palm drives both the steel and the sampled edge.
   grip=V.Lerp(grip,weaponGrip.position,free);
  }else if(act==Act.AirStrike||act==Act.TideSkill||act==Act.GaleSkill||spinJump&&Flying){
   grip=weaponGrip.position;bladeQ=weaponGrip.rotation;
  }
  iaiSteel.SetPositionAndRotation(grip,bladeQ);
  float seat=action?IaiEase(.34f,.442f,exit)*(1-IaiEase(.442f,.56f,exit)):0;
  float glow=.09f+.035f*Sin(time*2.4f)+seat*.88f+IaiCharge*.42f;
  iaiLacquer.SetFloat("_Glow",glow*(QuietIai?.32f:1));
 }
}
