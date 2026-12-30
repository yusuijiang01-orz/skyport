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
  // The left palm mirrors Mio's authored right-hand Grip across local X.
  Q q=weaponGrip.localRotation;
  iaiLeftGrip=new Q(q.x,-q.y,-q.z,q.w);
  iaiLeftPalm=V.Scale(weaponGrip.localPosition,new V(-1,1,1));
  iaiHead=System.Array.Find(galeChest.GetComponentsInChildren<Transform>(),b=>b.name=="Head");
  BuildIaiLight();BuildIaiCrests();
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
  ReleaseIaiCrests();ReleaseIaiLight();
 }
 static float IaiEase(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 Transform iaiHead;
 Q iaiLeftGrip;
 V iaiLeftPalm;
 static readonly V iaiCollar=IaiArc(.051f);
 // Keep the right foot ahead of the shifting pelvis. The rear foot absorbs
 // actual travel, not the requested distance if a pillar stopped the step.
 void IaiBodyPose(float t,float beat,float exit,float weight,bool flash,float bladeYaw){
  V l=galeFootL.position,r=galeFootR.position;
  Q left=galeFootL.rotation,right=galeFootR.rotation;
  V f=hero.forward,x=hero.right;
  float turn=IaiEase(-.115f,.003f,beat);
  float release=IaiEase(-.072f,.068f,beat);
  float check=IaiEase(.052f,.124f,exit);
  float unwind=IaiEase(.145f,.344f,exit);
  float recover=IaiEase(.264f,.49f,exit);
  float plant=IaiEase(-.134f,-.002f,beat);
  float collect=IaiEase(.041f,.259f,exit);
  float wind=IaiEase(0,.122f,t);
  float breathe=Sin(t*5.2f)*IaiCharge;
  float pullback=IaiEase(-.112f,.019f,beat)*(1-unwind);
  float drive=release*(1-unwind);
  float hips=(-14+38*turn-6*check-18*unwind)*weight;
  float twist=(-18+34*release-7*check-9*unwind)*weight;
  float rebound=Sin(PI*IaiEase(.002f,.116f,exit));
  float drop=(.118f+.034f*wind-.055f*release+.018f*check+.01f*breathe)*weight;
  float pitch=(17+7*wind-12*release+3*rebound+2*breathe)*weight;
  if(flash){
   float flurry=IaiEase(-.018f,.081f,beat)*(1-IaiEase(-.14f,0,exit));
   hips=Lerp(hips,bladeYaw*.14f,flurry);
   twist=Lerp(twist,bladeYaw*.32f,flurry);
   drop+=.024f*flurry*(1+Cos(37*t));
   pitch+=flurry*8;
   r+=f*.162f*weight+V.up*(.093f*Sin(PI*plant));
   l-=f*.165f*weight;
  }else{
   // Lift, move, plant, drag the trailing foot up only after the cut.
   float anchor=Min(.355f,iaiDash);
   r+=f*((.19f*plant+.032f*anchor)*(1-recover))+
      V.up*(.072f*Sin(PI*plant)+.024f*Sin(PI*recover));
   l-=f*anchor*(1-collect);
   l+=V.up*(.046f*Sin(PI*collect)*Clamp01(anchor/.25f));
  }
  r+=x*.057f*weight;l-=x*.041f*weight;
  galeHip.position+=f*(-.057f*weight+.131f*pullback-.018f*rebound)
                  +x*(-.033f*weight+.074f*drive)-V.up*drop;
  galeHip.rotation=Q.AngleAxis(hips,V.up)*galeHip.rotation;
  galeSpine.rotation=Q.AngleAxis(pitch*.69f,x)*Q.AngleAxis(twist*.35f,V.up)*galeSpine.rotation;
  galeChest.rotation=Q.AngleAxis(twist*.65f,V.up)*Q.AngleAxis(pitch*.31f,x)
                    *Q.AngleAxis((4-10*drive)*weight,f)*galeChest.rotation;
  if(iaiHead)iaiHead.rotation=Q.AngleAxis(-.78f*(hips+twist),V.up)
                   *Q.AngleAxis(-pitch*.72f,x)*iaiHead.rotation;
  SolveGaleLimb(galeThighL,galeShinL,galeFootL,l,f-x*.31f);
  SolveGaleLimb(galeThighR,galeShinR,galeFootR,r,f+x*.26f);
  galeFootL.rotation=Q.AngleAxis(-13*weight,V.up)*left;
  galeFootR.rotation=Q.AngleAxis(8*weight,V.up)*right;
 }
 // Each wrist describes a reachable ball for the same scabbard mouth.
 // Project into their intersection before moving either arm. The grip
 // cannot be corrected independently while the blade is still inside.
 static V IaiSeatPoint(V goal,V a,float ar,V b,float br){
  V p=a+V.ClampMagnitude(goal-a,ar);
  if((p-b).sqrMagnitude<=br*br)return p;
  p=b+V.ClampMagnitude(goal-b,br);
  if((p-a).sqrMagnitude<=ar*ar)return p;
  V axis=b-a;float d=axis.magnitude;
  if(d<.0001f)return a+V.ClampMagnitude(goal-a,Min(ar,br));
  axis/=d;
  float h=Clamp((d*d+ar*ar-br*br)/(2*d),-ar,ar);
  V mid=a+axis*h;
  return mid+V.ClampMagnitude(V.ProjectOnPlane(goal-mid,axis),Sqrt(Max(0,ar*ar-h*h)));
 }
 static float IaiReach(Transform upper,Transform elbow,Transform hand)=>
  V.Distance(upper.position,elbow.position)+V.Distance(elbow.position,hand.position)-.004f;
 // The saya is a child of the left palm throughout the draw and return.
 // Local Z=0 is the mouth, while the fingers grip the collar 51 mm behind it.
 void IaiMount(bool inHand,V mouth,Q sheath){
  if(inHand){
   if(iaiSaya.parent!=galeLeftHand)iaiSaya.SetParent(galeLeftHand,false);
   iaiSaya.localRotation=iaiLeftGrip;
   iaiSaya.localPosition=iaiLeftPalm-iaiLeftGrip*iaiCollar;
  }else{
   if(iaiSaya.parent!=hero)iaiSaya.SetParent(hero,false);
   iaiSaya.SetPositionAndRotation(mouth,sheath);
  }
 }
 void PoseIai(){
  if(!iaiSteel||!galeHip)return;
  bool action=act==Act.Iai,burst=action&&iaiMove==IaiMove.Flash;
  bool otherSkill=act==Act.AirStrike||act==Act.TideSkill||act==Act.GaleSkill||spinJump&&Flying;
  bool palm=action||!otherSkill&&!Down&&act!=Act.Roll&&!FishingActive&&!WorkingHere&&
            carried==null&&!ParkRiding&&!FerryAloft&&!PrologueActive&&!turningLatch;
  float t=action?current.t:0;
  float beat=action?t-iaiContact:-1;
  float exit=burst?t-IaiFinal:beat;
  float hold=Lerp(iaiGripStart,1,IaiEase(0,.062f,t))*(1-IaiEase(IaiSeat,IaiRecover,exit));
  float brace=IaiEase(0,.095f,t)*(1-IaiEase(.32f,IaiRecover,exit));
  float pull=IaiEase(-.139f,-.061f,beat)*(1-IaiEase(.254f,IaiSeat,exit));
  float free=IaiEase(-.061f,-.024f,beat)*(1-IaiEase(.158f,.254f,exit));
  float follow=IaiEase(-.046f,.057f,beat);
  float sweep=IaiEase(.09f,.229f,exit);
  // Let the point lag the fist on the cut, then come back across the
  // front of the body. It must line up with the mouth before insertion.
  float yaw=Lerp(Lerp(-68,97,follow),-62,sweep);
  float tilt=Lerp(Lerp(-12,14,follow),-7,sweep);
  if(burst){
   IaiStrokePose(t,out float strokeYaw,out float strokeTilt);
   yaw=Lerp(strokeYaw,-62,sweep);tilt=Lerp(strokeTilt,-7,sweep);
  }
  if(action)IaiBodyPose(t,beat,exit,brace,burst,yaw);

  float gait=Moving?Sin(2*PI*current.t/Max(.01f,current.length)):0;
  V rest=new V(-.177f,.077f+.009f*gait,.107f+.019f*gait);
  V ready=new V(-.134f,.181f,.137f+.013f*IaiCharge*Sin(5.2f*t));
  float settle=IaiEase(.014f,.097f,beat)*(1-IaiEase(.14f,.245f,exit));
  V backhand=new V(-.311f,.303f-.165f*settle,-.206f+.077f*settle);
  V socket=V.Lerp(V.Lerp(rest,ready,brace),backhand,pull);
  V mouth=galeHip.position+hero.TransformDirection(socket);
  float angle=Lerp(-166,-149,brace)+24*pull-16*settle;
  Q sheath=hero.rotation*Q.Euler(14+2.7f*gait-7*brace-4*pull,angle,-14-16*brace-40*pull+23*settle);
  float length=(IaiLength+.011f)*pull;
  Q track=sheath*Q.AngleAxis(-length/IaiRadius*Rad2Deg,V.right);
  V offset=sheath*IaiArc(-length)-track*V.forward*IaiGuard;
  if(palm){
   Q left=sheath*Q.Inverse(iaiLeftGrip);
   V leftOffset=sheath*iaiCollar-left*iaiLeftPalm;
   float leftLength=IaiReach(galeLeftUpper,galeLeftFore,galeLeftHand);
   V a=galeLeftUpper.position-leftOffset;
   if(hold>.001f&&free<1){
    V rightOffset=offset-track*Q.Inverse(weaponGrip.localRotation)*weaponGrip.localPosition;
    V b=galeUpper.position-rightOffset;
    float rightLength=IaiReach(galeUpper,galeFore,galeHand);
    V seated=IaiSeatPoint(mouth,a,leftLength,b,rightLength);
    mouth=V.Lerp(mouth,seated,hold*(1-free));
   }
   V target=a+V.ClampMagnitude(mouth-a,leftLength)+leftOffset;
   SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,target,-hero.right*.8f-V.up*.52f-hero.forward*.51f);
   galeLeftHand.rotation=left;
  }
  IaiMount(palm,mouth,sheath);
  V grip=iaiSaya.position+offset;
  Q bladeQ=track;
  if(action){
   float arc=yaw*Deg2Rad;
   float impact=Sin(PI*IaiEase(.001f,.095f,exit));
   V slash=new V(.119f+.312f*Sin(arc),.254f+.17f*Sin(tilt*Deg2Rad)+.047f*sweep,
                 .28f+.226f*Cos(arc)-.027f*impact);
   V cut=galeHip.position+hero.TransformDirection(slash);
   Q cutting=hero.rotation*Q.Euler(-tilt,yaw,-84+tilt*.37f+19*sweep);
   bladeQ=Q.Slerp(track,cutting,free);
   Q wrist=bladeQ*Q.Inverse(weaponGrip.localRotation);
   V target=V.Lerp(grip,cut,free)-wrist*weaponGrip.localPosition;
   V pole=hero.right*(.74f-.45f*follow)+hero.forward*(.08f-.37f*follow)-V.up*.72f;
   Q baseUpper=galeUpper.rotation,baseElbow=galeFore.localRotation,baseHand=galeHand.rotation;
   SolveGaleLimb(galeUpper,galeFore,galeHand,target,pole);
   galeUpper.rotation=Q.Slerp(baseUpper,galeUpper.rotation,hold);
   galeFore.localRotation=Q.Slerp(baseElbow,galeFore.localRotation,hold);
   galeHand.rotation=Q.Slerp(baseHand,wrist,hold);
   grip=V.Lerp(grip,weaponGrip.position,free);
  }else if(otherSkill){grip=weaponGrip.position;bladeQ=weaponGrip.rotation;}
  iaiSteel.SetPositionAndRotation(grip,bladeQ);
  float seat=IaiEase(IaiSeat-.069f,IaiSeat,exit)*(1-IaiEase(IaiSeat,IaiRecover,exit));
  float power=QuietIai?.32f:1;
  iaiLacquer.SetFloat("_Glow",power*(.095f+.033f*Sin(time*2.4f)+seat*.85f+IaiCharge*.51f));
  iaiMetal.SetFloat("_Glow",power*(.84f*free+.24f*IaiCharge));
 }
}
