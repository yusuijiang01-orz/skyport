using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Pass {
 Material photonMetal;
 readonly Transform[] photonParts=new Transform[32];
 readonly Transform[] photonBones=new Transform[32];
 Transform photonHead;
 bool photonShown;
 void BuildPhoton(){
  photonMetal=new Material(Resources.Load<Shader>("MoonwheelMetal"));
  photonIcon=Resources.Load<Texture2D>(PhotonId);
  BuildIaiLight();BuildHammerDebris();
  var bones=galeChest.GetComponentsInChildren<Transform>(true);
  photonHead=System.Array.Find(bones,x=>x.name=="Head");
  using(var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WPN006Mesh").bytes))){
   for(int i=0;i<32;i++){
    string bone=reader.ReadString();
    photonBones[i]=System.Array.Find(bones,x=>x.name==bone);
    var part=photonParts[i]=WeaponPart(reader,"Photon "+bone,photonMetal);
    part.SetParent(photonBones[i],false);
    part.localPosition=V.zero;part.localRotation=Q.identity;
    part.gameObject.SetActive(false);
   }
  }
 }
 void ShowPhoton(){
  bool visible=UsingPhoton&&CanCarryWheel;
  if(!photonMetal||photonShown==visible)return;
  photonShown=visible;
  foreach(var p in photonParts)p.gameObject.SetActive(visible);
 }
 void ReleasePhoton(){
  foreach(var p in photonParts)if(p)Destroy(p.GetComponent<MeshFilter>().sharedMesh);
  if(photonMetal)Destroy(photonMetal);
 }
 // The four proximal finger plates on the attacking hand, ordered index to little.
 V PhotonKnuckle(int i){
  bool left=photonStage==1||photonStage==3;
  return photonBones[(left?2:18)+i*3].TransformPoint(new V(left?.007f:-.007f,.011f,0));
 }
 void PhotonArm(int side,V goal,V pole,float weight,float closure,float roll){
  bool left=side<0;
  Transform upper=left?galeLeftUpper:galeUpper,fore=left?galeLeftFore:galeFore,hand=left?galeLeftHand:galeHand;
  SolveGaleLimb(upper,fore,hand,V.Lerp(hand.position,goal,weight),pole);
  V axis=(hand.position-fore.position).normalized;
  V thumb=V.ProjectOnPlane(-hero.right*side,axis);
  if(thumb.sqrMagnitude<.05f)thumb=V.ProjectOnPlane(V.up,axis);
  Q wrist=Q.AngleAxis(side*roll,axis)*Q.LookRotation(thumb,axis);
  hand.rotation=Q.Slerp(hand.rotation,wrist,weight);
  for(int i=0;i<14;i++){
   var joint=photonBones[(left?2:18)+i];
   float bend=i%3==0?69+8*closure:i%3==1?88+9*closure:65+10*closure;
   Q grip=i==12?Q.Euler(6,-10*side,-25*side):i==13?Q.Euler(-42,44*side,-37*side):
    Q.Euler(3-i/3,0,-side*bend);
   joint.localRotation=Q.Slerp(joint.localRotation,grip,weight);
  }
 }
 void PosePhoton(){
  ShowPhoton();
  if(!photonShown)return;
  bool active=act==Act.Photon;
  float weight=Clamp01(clips[(int)Act.Photon].weight+clips[(int)Act.Guard].weight);
  float q=PhotonEnergy;
  photonMetal.SetFloat("_Light",(ReducedWeaponFx?.28f:1)*(.12f+.84f*q+(photonFlash?.45f*Exp(-photonAge*18):0)));
  if(weight<=.0001f)return;
  float t=active?current.t:0;
  float beat=active?t-photonBeat:-1;
  bool spin=active&&!photonHolding&&photonStage==3,hook=active&&!photonHolding&&photonStage==2;
  bool blast=active&&!photonHolding&&PhotonBlast;
  int side=hook||blast?1:-1;
  float settle=active?IaiEase(.038f,PhotonRecovery,beat):1;
  // Keep the two-hand guard neutral until the input resolves into a tap or a hold.
  float commit=active&&!photonHolding?IaiEase(0,.067f,t-photonRelease):0;
  float load=commit*(1-settle);
  float coil=active?(photonHolding?IaiEase(.06f,.31f,t):IaiEase(.06f,.31f,photonRelease)*(1-IaiEase(blast?-.12f:-.18f,0,beat))):0;
  float plant=PhotonPlant(beat),drive=IaiEase(-.112f,-.009f,beat);
  float punch=IaiEase(hook?-.14f:-.092f,.012f,beat);
  float brake=Sin(PI*IaiEase(0,.109f,beat));
  float extension=punch*(1-settle);
  float unwind=IaiEase(.015f,PhotonRecovery,beat);
  float pivot=spin?IaiEase(-.365f,-.017f,beat):0;
  float spinYaw=-360*pivot;
  float yaw=(side*(18*load-58*drive*(1-unwind))+21*coil-6*side*brake)*weight;
  V f=hero.forward,r=hero.right,u=V.up;
  V lf=galeFootL.position,rf=galeFootR.position;
  Q lr=galeFootL.rotation,rr=galeFootR.rotation;
  float step=Sin(PI*plant),catchUp=IaiEase(-.024f,PhotonRecovery*.86f,beat);
  float breath=.009f*Sin(6*t)*coil+.005f*Sin(4*time);
  float recoil=photonLanded&&active?Sin(PI*IaiEase(0,.106f,photonAge)):0;
  float lean=(6*load+9*extension+4*coil-4*brake)*weight;
  galeHip.position+=weight*(f*(.081f*extension-.045f*load-.052f*coil-.035f*brake-.018f*recoil)
    +r*side*(.04f*load-.072f*extension)-u*(.053f*load+.052f*coil+.031f*brake+breath+(photonHeight<.74f?.081f*extension:0)));
  galeHip.rotation=Q.AngleAxis(spinYaw+yaw*.47f,u)*galeHip.rotation;
  galeSpine.rotation=Q.AngleAxis(yaw*.29f,u)*Q.AngleAxis(lean,r)*galeSpine.rotation;
  galeChest.rotation=Q.AngleAxis(yaw*.24f,u)*Q.AngleAxis(side*(5*load-9*extension),f)*galeChest.rotation;
  if(photonHead)photonHead.rotation=Q.AngleAxis(-yaw*.72f+24*Sin(2*PI*pivot),u)*Q.AngleAxis(-lean*.68f,r)*photonHead.rotation;
  Q pivotRot=Q.AngleAxis(spinYaw,u);
  V hip=galeHip.position;
  V SpinFoot(V p)=>hero.position+pivotRot*(p-hero.position);
  // Plant the lead foot before the shoulder arrives and catch the back foot up after contact.
  float lead=.105f*plant*(1-settle);
  float trail=Min(.28f,photonTravel)*(1-catchUp)*load;
  lf=SpinFoot(lf)+f*lead+u*(.061f*step);

  rf=SpinFoot(rf)-f*trail+u*(.054f*Sin(PI*catchUp)+.075f*Sin(PI*pivot));
  SolveGaleLimb(galeThighL,galeShinL,galeFootL,lf,pivotRot*(f-r*.34f));
  SolveGaleLimb(galeThighR,galeShinR,galeFootR,rf,pivotRot*(f+r*.38f));
  galeFootL.rotation=Q.AngleAxis(spinYaw+yaw*.38f,u)*lr;
  galeFootR.rotation=Q.AngleAxis(spinYaw+yaw*.78f,u)*Q.AngleAxis(18*extension,r)*rr;
  for(int s=-1;s<=1;s+=2){
   bool hit=s==side;
   V guard=new V(.143f*s,.286f+breath,s<0?.246f:.185f);
   V chamber=new V(.251f*s,.175f,hook?.153f:.066f);
   V local=V.Lerp(guard,chamber,hit?load*.66f:0);
   if(s==1)local=V.Lerp(local,new V(.239f,.119f,-.072f),coil);
   if(!hit)local+=new V(.028f*s,.036f,-.075f)*extension;
   if(hit){
    float height=hero.position.y+photonHeight-hip.y;
    V apex=new V(hook?-.096f:.027f*s,height,hook?.494f:.694f);
    local=V.Lerp(local,apex,extension);
    local.x+=s*(hook?.282f:spin?.178f:.032f)*Sin(PI*punch)*(1-settle);
    local.y-=hook?.107f*Sin(PI*punch):0;
    local.z-=.057f*brake+.032f*recoil;
   }
   V pole=pivotRot*(r*s*(.57f+(hit&&hook?extension:0))-u*(hit&&hook?1-.86f*extension:1)-f*.21f);
   PhotonArm(s,hip+pivotRot*hero.TransformDirection(local),pole,weight,Max(q,extension),hit?Lerp(62,hook?54:7,extension):62);
  }
 }
}
