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
  Camera.onPreCull+=IaiLensIn;Camera.onPostRender+=IaiLensOut;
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
  IaiLensOut(cam);Camera.onPreCull-=IaiLensIn;Camera.onPostRender-=IaiLensOut;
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
 bool OpeningDraw=>act==Act.Iai&&iaiMove==IaiMove.Draw&&iaiCut==0;
 V drawOrigin,drawLeft,drawRight;
 Q drawLeftRot,drawRightRot,drawFacing;
 float drawReach;
 void CaptureDrawStance(){
  drawOrigin=hero.position;drawFacing=hero.rotation;
  drawLeft=galeFootL.position;drawRight=galeFootR.position;
  drawLeftRot=galeFootL.rotation;drawRightRot=galeFootR.rotation;
 }
 // Keep the supporting left foot planted until the right heel has landed.
 // Move one foot at a time and derive the final plant from the accepted step.
 void DrawFootwork(float beat,ref V l,ref V r,ref Q left,ref Q right){
  float step=IaiEase(-.142f,-.019f,beat);
  float collect=IaiEase(.079f,.259f,beat);
  float recover=IaiEase(.28f,.496f,beat);
  V normalL=galeFootL.position,normalR=galeFootR.position;
  Q normalLRot=galeFootL.rotation,normalRRot=galeFootR.rotation;
  V travel=iaiDashStopped?hero.position:drawOrigin+iaiFacing*drawReach;
  V lead=travel+iaiFacing*.23f+V.Cross(V.up,iaiFacing)*.126f;
  lead.y=HammerFloor(lead)+drawRight.y-drawOrigin.y;
  float pivot=IaiEase(-.14f,-.025f,beat);
  Q rotation=hero.rotation*Q.Inverse(drawFacing);
  Q plant=Q.Slerp(drawRightRot,rotation*drawRightRot,pivot);
  V raised=V.Lerp(drawRight,lead,step)+V.up*(.088f*Sin(PI*step));
  l=V.Lerp(drawLeft,normalL,collect)+V.up*(.063f*Sin(PI*collect));
  r=V.Lerp(raised,normalR,recover)+V.up*(.087f*Sin(PI*recover));
  left=Q.Slerp(drawLeftRot,normalLRot,collect);
  right=Q.Slerp(plant,normalRRot,recover);
  right=Q.AngleAxis(12*Sin(2*PI*step)+8*Sin(2*PI*recover),hero.right)*right;
 }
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
  float hips=(-20+51*turn-8*check-23*unwind)*weight;
  float twist=(-24+50*release-10*check-16*unwind)*weight;
  float rebound=Sin(PI*IaiEase(.002f,.116f,exit));
  float loaded=iaiMove==IaiMove.Moon?IaiEase(-.41f,-.12f,beat)*(1-release):0;
  float drop=(.139f+.047f*wind-.089f*release+.033f*check+.01f*breathe+.065f*loaded)*weight;
  float pitch=(22+9*wind-20*release+5*rebound+2*breathe+8*loaded)*weight;
  float lean=0;
  if(iaiCut>0){
   // Blend from the preceding follow-through into a distinct load and release.
   float gather=IaiEase(iaiLinkTime,iaiContact-.103f,t);
   float span=iaiCut==4?.104f:iaiCut==3?.061f:.083f;
   float pelvis=IaiEase(-span-.047f,span-.036f,beat);
   float shoulder=IaiEase(-span-.019f,span-.009f,beat);
   float body=(1-unwind)*weight;
   Vector4 a=Vector4.Lerp(iaiRelease[iaiPreviousCut],iaiLoad[iaiCut],gather);
   Vector4 b=iaiRelease[iaiCut];
   hips=Lerp(a.x,b.x,pelvis)*body;
   twist=Lerp(a.y,b.y,shoulder)*body;
   pitch=(Lerp(a.z,b.z,shoulder)+7*rebound)*body;
   drop=Lerp(a.w,b.w,pelvis)*body;
   drive=(.5f+.5f*Clamp(bladeYaw/105,-1,1))*body;
   pullback=0;
   float step=IaiEase(iaiLinkTime,iaiContact+.021f,t);
   float leg=Lerp(iaiLead[iaiPreviousCut],iaiLead[iaiCut],step)*body;
   lean=(.067f+.095f*Sin(PI*pelvis))*body;
   // Transfer weight through a single supporting leg. The blade reaches
   // a raised opponent, never the whole skeleton.
   float plantStep=IaiEase(-.162f,-.024f,beat);
   float dragStep=IaiEase(.004f,.113f,beat);
   float lift=Sin(PI*plantStep)*body;
   float drag=Sin(PI*dragStep)*body;
   bool rightLead=iaiLead[iaiCut]>0;
   r+=f*leg+V.up*(rightLead?.115f*lift:.05f*drag);
   l-=f*leg-V.up*(rightLead?.05f*drag:.115f*lift);
   float shift=(rightLead?1:-1)*body;
   galeHip.position+=x*(shift*Lerp(-.052f,.067f,pelvis));
   // Load the outside leg, then let the chest follow the hips through contact.
   float load=Sin(PI*step)*body;
   float burst=Sin(PI*IaiEase(-span,.111f,beat))*body;
   if(iaiCut==1){drop+=.076f*load;pitch-=5*pelvis*body;lean+=.09f*burst;}
   if(iaiCut==2){pitch+=18*load;lean+=.082f*load;}
   if(iaiCut==3){hips-=19*burst;lean-=.107f*burst;}
   if(iaiCut==4){drop+=.084f*load;lean+=.092f*burst;pitch+=12*burst;}
   float bank=Lerp(iaiBank[iaiPreviousCut],iaiBank[iaiCut],shoulder)*body;
   galeChest.rotation=Q.AngleAxis(bank,f)*galeChest.rotation;
   float catchStep=Sin(PI*IaiEase(.004f,.157f,exit))*body;
   drop+=.065f*catchStep;
   pitch+=8*catchStep;
   hips+=shift*9*catchStep;
   twist-=shift*11*Sin(PI*IaiEase(.038f,.207f,exit))*body;
  }else if(flash){
   float slide=IaiEase(.031f,.10f,t)*(1-IaiEase(.177f,.305f,t));
   float flurry=IaiEase(-.103f,-.027f,beat)*(1-IaiEase(.082f,.222f,exit));
   float finish=IaiEase(-.155f,-.055f,exit)*(1-IaiEase(.091f,.242f,exit));
   float brake=Sin(PI*IaiEase(.171f,.291f,t));
   // Hips initiate each turn. The arm trails the torso by 18 ms.
   IaiStrokePose(Min(t+.018f,iaiFinish+.044f),out float lead,out _);
   hips=Lerp(hips,lead*.265f,flurry);
   twist=Lerp(twist,bladeYaw*.30f,flurry);
   drop+=.079f*slide+.034f*brake+flurry*(.063f-.045f*Abs(bladeYaw)/110)+.043f*finish;
   pitch+=12*slide+flurry*(7-10*finish+23*IaiEase(-.038f,.046f,exit));
   lean=(.114f*slide+.047f*brake+.066f*finish)*weight;
   float step=IaiEase(.044f,.194f,t);
   r+=f*((.247f*step+.068f*finish)*(1-recover))+V.up*(.10f*Sin(PI*step));
   l-=f*((.216f*step+.083f*slide)*(1-collect));
   l+=V.up*(.049f*Sin(PI*collect));
  }else if(!OpeningDraw){
   // Lift, move, plant, drag the trailing foot up only after the cut.
   float anchor=Min(.382f,iaiDash);
   r+=f*((.238f*plant+.032f*anchor)*(1-recover))+
      V.up*(.072f*Sin(PI*plant)+.024f*Sin(PI*recover));
   l-=f*anchor*(1-collect);
   l+=V.up*(.046f*Sin(PI*collect)*Clamp01(anchor/.25f));
  }
  if(OpeningDraw){
   float load=IaiEase(0,.087f,t)*(1-IaiEase(-.116f,-.012f,beat));
   float send=IaiEase(-.118f,-.011f,beat)*(1-IaiEase(.082f,.273f,exit));
   float catchStep=Sin(PI*IaiEase(-.024f,.118f,beat));
   float relax=1-IaiEase(.109f,.365f,exit);
   hips=(-18+44*IaiEase(-.124f,.008f,beat)-6*check)*relax*weight;
   twist=(-23+44*IaiEase(-.079f,.064f,beat)-6*check)*relax*weight;
   drop=(.096f+.073f*load+.032f*send+.042f*catchStep)*weight;
   pitch=(10+15*load+8*send+4*catchStep)*weight;
   // Stay above the lead leg while the other foot is in transit.
   float support=IaiEase(.048f,.204f,beat)*(1-IaiEase(.277f,.477f,beat));
   lean=-.014f*load+.071f*send+.146f*support;
   pullback*=.39f;
   // Transfer weight onto the stepping foot, then over the supporting leg.
   float across=IaiEase(-.112f,.018f,beat)-IaiEase(.169f,.322f,beat);
   float shiftLeft=Sin(PI*IaiEase(.237f,.494f,beat));
   galeHip.position+=x*(.07f*across-.044f*load-.058f*shiftLeft);
   drive=across;
   galeChest.rotation=Q.AngleAxis((6*load-5*across)*weight,f)*galeChest.rotation;
  }
  r+=x*.09f*weight;l-=x*.079f*weight;
  float footTurn=weight;
  if(OpeningDraw)DrawFootwork(beat,ref l,ref r,ref left,ref right);
  else if(iaiMove==IaiMove.Moon&&t<.18f){
   // A tap and a hold share their first frames until the button is released.
   float blend=IaiEase(.095f,.18f,t);
   l=V.Lerp(drawLeft,l,blend);r=V.Lerp(drawRight,r,blend);
   left=Q.Slerp(drawLeftRot,left,blend);right=Q.Slerp(drawRightRot,right,blend);
   footTurn*=blend;
  }
  galeHip.position+=f*(-.075f*weight+.162f*pullback-.033f*rebound+lean)
                  +x*(-.033f*weight+.074f*drive)-V.up*drop;
  galeHip.rotation=Q.AngleAxis(hips,V.up)*galeHip.rotation;
  galeSpine.rotation=Q.AngleAxis(pitch*.69f,x)*Q.AngleAxis(twist*.35f,V.up)*galeSpine.rotation;
  galeChest.rotation=Q.AngleAxis(twist*.65f,V.up)*Q.AngleAxis(pitch*.31f,x)
                    *Q.AngleAxis((4-10*drive)*weight,f)*galeChest.rotation;
  if(iaiHead)iaiHead.rotation=Q.AngleAxis(-.78f*(hips+twist),V.up)
                   *Q.AngleAxis(-pitch*.72f,x)*iaiHead.rotation;
  if(iaiMove==IaiMove.Draw&&!OpeningDraw){
   // Keep the trailing knee bent instead of reaching back with a locked leg.
   l+=V.ClampMagnitude(Flat(l-galeThighL.position),.38f)-Flat(l-galeThighL.position);
   r+=V.ClampMagnitude(Flat(r-galeThighR.position),.38f)-Flat(r-galeThighR.position);
  }
  SolveGaleLimb(galeThighL,galeShinL,galeFootL,l,f-x*.31f);
  SolveGaleLimb(galeThighR,galeShinR,galeFootR,r,f+x*.26f);
  galeFootL.rotation=OpeningDraw?left:Q.AngleAxis(-13*footTurn,V.up)*left;
  galeFootR.rotation=OpeningDraw?right:Q.AngleAxis(8*footTurn,V.up)*right;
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
 // Attack 1 ends at the start of the return cut. The four links each
 // have a separate chamber, contact and follow-through (yaw, elevation).
 // Hip yaw, thoracic twist, forward pitch and crouch in metres.
 static readonly Vector4[] iaiLoad={Vector4.zero,new Vector4(39,32,37,.272f),
  new Vector4(-38,-34,-17,.042f),new Vector4(32,44,29,.18f),new Vector4(-56,-42,21,.217f)};
 static readonly Vector4[] iaiRelease={new Vector4(26,20,11,.102f),new Vector4(-26,-32,-13,.025f),
  new Vector4(37,29,38,.21f),new Vector4(-33,-40,4,.071f),new Vector4(52,37,24,.183f)};
 static readonly float[] iaiLead={.25f,-.24f,.289f,-.206f,.32f};
 static readonly float[] iaiBank={0,-14,17,-18,11};
 static readonly float[] iaiGaps={0,.284f,.338f,.251f,.412f};
 static readonly float[] iaiStrides={.385f,1.31f,1.94f,1.06f,2.18f};
 static readonly float[] iaiStopsTime={.042f,.068f,.05f,.034f,.112f};
 static readonly float[] iaiSlopes={.196f,-.78f,-.58f,.32f,.04f};
 static readonly Vector2[] iaiWindups={new Vector2(-82,-14),new Vector2(78,-37),
  new Vector2(-61,68),new Vector2(115,-12),new Vector2(-135,8)};
 static readonly Vector2[] iaiEnds={new Vector2(112,17),new Vector2(-72,58),
  new Vector2(96,-32),new Vector2(-105,29),new Vector2(143,5)};
 void PoseIai(){
  if(!iaiSteel||!galeHip)return;
  bool action=act==Act.Iai,burst=action&&iaiMove==IaiMove.Flash;
  bool otherSkill=act==Act.AirStrike||act==Act.TideSkill||act==Act.GaleSkill||spinJump&&Flying;
  bool palm=action||!otherSkill&&!Down&&act!=Act.Roll&&!FishingActive&&!WorkingHere&&
            carried==null&&!ParkRiding&&!FerryAloft&&!PrologueActive&&!turningLatch;
  float t=action?current.t:0;
  float beat=action?t-iaiContact:-1;
  float exit=burst?t-iaiFinish:beat;
  float hold=Lerp(iaiGripStart,1,IaiEase(0,.062f,t))*(1-IaiEase(IaiSeat,IaiRecover,exit));
  float brace=IaiEase(0,.095f,t)*(1-IaiEase(.32f,IaiRecover,exit));
  float pull=IaiEase(-.139f,-.061f,beat)*(1-IaiEase(.254f,IaiSeat,exit));
  float free=IaiEase(-.061f,-.024f,beat)*(1-IaiEase(.158f,.254f,exit));
  float follow=IaiEase(-.055f,.055f,beat);
  float sweep=IaiEase(.196f,.254f,exit);
  // Let the point lag the fist on the cut, then come back across the
  // front of the body. It must line up with the mouth before insertion.
  bool charged=iaiMove==IaiMove.Moon;
  float swing=beat<0?Lerp(charged?-94:-82,0,2*follow):Lerp(0,charged?128:112,2*follow-1);
  if(OpeningDraw){
   // The hip opens first. The edge accelerates through centre and decays
   // into a long follow-through instead of snapping back to the sheath.
   float u=Clamp01((beat+.078f)/.078f);
   float v=Clamp01(beat/.108f);
   swing=beat<0?Lerp(-82,0,u*u):Lerp(0,112,1-(1-v)*(1-v));
   sweep=IaiEase(.121f,.284f,exit);
   follow=IaiEase(-.073f,.073f,beat)*(1-sweep);
   free=IaiEase(-.076f,-.035f,beat)*(1-IaiEase(.218f,.292f,exit));
  }
  float yaw=Lerp(swing,-62,sweep);
  float tilt=Lerp(Lerp(charged?-24:-14,charged?28:17,follow),-7,sweep);
  if(OpeningDraw)tilt=Lerp(Lerp(-15,12,IaiEase(-.03f,.085f,beat)),-7,sweep);
  if(action&&iaiCut>0){
   pull=1-IaiEase(.254f,IaiSeat,exit);
   free=1-IaiEase(.196f,.254f,exit);
   float span=iaiCut==4?.083f:iaiCut==3?.049f:.065f;
   Vector2 wind=Vector2.Lerp(iaiEnds[iaiPreviousCut],iaiWindups[iaiCut],IaiEase(iaiLinkTime,iaiContact-span,t));
   Vector2 contact=new Vector2(0,iaiCut==1?-9:iaiCut==2?9:0);
   Vector2 blade=beat<0?Vector2.Lerp(wind,contact,2*IaiEase(-span,span,beat)):
     Vector2.Lerp(contact,iaiEnds[iaiCut],2*IaiEase(-span,span,beat)-1);
   yaw=Lerp(blade.x,-62,sweep);tilt=Lerp(blade.y,-7,sweep);
   follow=InverseLerp(-85,95,yaw);
  }
  if(!burst&&action)tilt+=Clamp01(IaiLiftHeight)*25*(1-sweep);
  if(burst){
   IaiStrokePose(Min(t,iaiFinish+.044f),out float strokeYaw,out float strokeTilt);
   strokeTilt+=Clamp01(IaiLiftHeight)*27*(1-IaiEase(0,.063f,exit));
   yaw=Lerp(strokeYaw,-62,sweep);tilt=Lerp(strokeTilt,-7,sweep);
   follow=InverseLerp(-85,95,yaw);
  }
  if(action)IaiBodyPose(t,beat,exit,brace,burst,yaw);

  float gait=Moving?Sin(2*PI*current.t/Max(.01f,current.length)):0;
  V rest=new V(-.177f,.077f+.009f*gait,.107f+.019f*gait);
  V ready=new V(-.134f,.181f,.137f+.013f*IaiCharge*Sin(5.2f*t));
  float settle=(iaiCut>0?1:IaiEase(.014f,.097f,beat))*(1-IaiEase(.196f,.254f,exit));
  V backhand=new V(-.311f,.303f-.165f*settle,-.206f+.077f*settle);
  if(OpeningDraw)backhand=V.Lerp(backhand,new V(-.225f,.114f,-.143f),free);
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
   V slash=new V(.094f+.408f*Sin(arc),.248f+.261f*Sin(tilt*Deg2Rad)+.047f*sweep,
                 .274f+.313f*Cos(arc)-.046f*impact);
   if(OpeningDraw){
    // The hand precedes the point. Fold the elbow and roll the edge down
    // on the way back to the scabbard, keeping the return inside the cut.
    float fold=Sin(PI*sweep);
    float hand=arc+.26f*Sin(PI*follow);
    slash=new V(.104f+.375f*Sin(hand),.231f+.188f*Sin(tilt*Deg2Rad)-.098f*fold,
                .302f+.275f*Cos(hand)-.029f*impact-.186f*fold);
    tilt-=26*fold;
   }
   V cut=galeHip.position+hero.TransformDirection(slash);
   Q cutting=hero.rotation*Q.Euler(-tilt,yaw,-84+tilt*.37f+19*sweep);
   bladeQ=Q.Slerp(track,cutting,free);
   Q wrist=bladeQ*Q.Inverse(weaponGrip.localRotation);
   V target=V.Lerp(grip,cut,free)-wrist*weaponGrip.localPosition;
   V pole=hero.right*(.74f-.45f*follow)+hero.forward*(.08f-.37f*follow)-V.up*.72f;
   if(OpeningDraw){
    float extension=IaiReach(galeUpper,galeFore,galeHand);
    float bend=.046f-.037f*Sin(PI*follow);
    target=V.Lerp(target,galeUpper.position+V.ClampMagnitude(target-galeUpper.position,extension-bend),free);
    pole=hero.right*(.64f-.33f*follow)-hero.forward*(.22f+.24f*follow)-V.up*.87f;
   }
   Q baseUpper=galeUpper.rotation,baseElbow=galeFore.localRotation,baseHand=galeHand.rotation;
   SolveGaleLimb(galeUpper,galeFore,galeHand,target,pole);
   galeUpper.rotation=Q.Slerp(baseUpper,galeUpper.rotation,hold);
   galeFore.localRotation=Q.Slerp(baseElbow,galeFore.localRotation,hold);
   galeHand.rotation=Q.Slerp(baseHand,wrist,hold);
   grip=V.Lerp(grip,weaponGrip.position,free);
  }else if(otherSkill){grip=weaponGrip.position;bladeQ=weaponGrip.rotation;}
  iaiSteel.SetPositionAndRotation(grip,bladeQ);
  float seat=IaiEase(IaiSeat-.069f,IaiSeat,exit)*(1-IaiEase(IaiSeat,IaiRecover,exit));
  float power=BareIai?0:QuietIai?.32f:1;
  iaiLacquer.SetFloat("_Glow",power*(.095f+.033f*Sin(time*2.4f)+seat*.85f+IaiCharge*.51f));
  iaiMetal.SetFloat("_Glow",power*(.84f*free+.24f*IaiCharge));
 }
}
