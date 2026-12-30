using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 const float PhotonThreshold=.235f,PhotonFull=.94f;
 bool photonHolding,photonLanded;
 int photonStage,photonNext;
 float photonRelease,photonBeat,photonPower,photonWindow,photonTravel,photonStride,photonHeight;
 readonly V[] photonLast=new V[4];
 bool PhotonBlast=>photonStage==4;
 float PhotonCharge=>act==Act.Photon&&photonHolding?InverseLerp(.075f,PhotonFull,current.t):0;
 float PhotonEnergy=>act!=Act.Photon?0:photonHolding?PhotonCharge:
  PhotonBlast&&!photonLanded?Lerp(.42f,1,photonPower)*(1-IaiEase(-.065f,.005f,current.t-photonBeat)):0;
 float PhotonRecovery=>photonStage==1?.174f:photonStage==2?.215f:PhotonBlast?.39f:.32f;

 void RequestPhoton(){
  if(Flying||!CanCarryWheel||photonHolding&&act==Act.Photon)return;
  if(act!=Act.Photon)attackRequest=.21f;
  else if(current.t>=photonBeat-.065f)attackRequest=photonBeat+PhotonRecovery-current.t+.11f;
 }
 void CancelPhotonHold(){
  attackRequest=0;iaiMouse=false;
  if(act==Act.Photon&&photonHolding)Play(Act.Idle,.085f);
  photonHolding=false;
 }
 void ResetPhoton(){
  CancelPhotonHold();
  if(act==Act.Photon)Play(Act.Idle,.09f);
  photonWindow=photonAge=0;photonNext=1;photonFlash=false;
  attackFinger=-1;touchHeld=false;ClearIaiLight();
  if(hammerDustRenderer)hammerDustRenderer.enabled=false;
 }
 void PreparePhoton(float dt,bool held,V direction){
  photonWindow=Max(0,photonWindow-dt);
  if(act!=Act.Photon){photonHolding=false;return;}
  if(photonHolding){
   if(rollRequest>0||jumpRequest>0){CancelPhotonHold();return;}
   if(direction.sqrMagnitude>.025f)Face(direction,dt);
   if(!held)CommitPhoton(current.t);
   return;
  }
  if(current.t>=photonBeat+PhotonRecovery){
   photonNext=photonStage>=3?1:photonStage+1;
   photonWindow=.37f;
   Play(Act.Guard,.08f);
  }
 }
 void BeginPhoton(V direction,Mob target,bool held){
  if(!Ready||!CanCarryWheel||page!=0||inspect||AtFishingSpot||hp<=0)return;
  bool manual=attackRequest>0;
  if(!manual&&(!autoFight||target==null||safeJump>0||walking!=null||held))return;
  V aim=Flat(direction);
  if(target!=null&&(!manual||aim.sqrMagnitude<.035f))aim=Flat(target.obj.position-hero.position);
  if(aim.sqrMagnitude>.001f)hero.rotation=Quaternion.LookRotation(aim);
  if(walking!=null)Halt();
  velocity=V.zero;attackRequest=counterTime=0;stance=1.2f;chain=impacts=0;
  photonStage=photonWindow>0?photonNext:1;photonWindow=0;
  photonHolding=manual&&held;photonLanded=false;photonPower=photonTravel=0;
  photonBeat=float.PositiveInfinity;
  Play(Act.Photon,.065f);
  if(!photonHolding)CommitPhoton(0);
 }
 void CommitPhoton(float t){
  photonHolding=false;
  if(t>=PhotonThreshold){
   photonStage=4;photonPower=InverseLerp(PhotonThreshold,PhotonFull,t);
  }
  photonRelease=t;
  photonBeat=t+(PhotonBlast?.182f:photonStage==3?.39f:photonStage==2?.183f:.127f);
  photonStride=PhotonBlast?.55f+.35f*photonPower:photonStage==3?.31f:photonStage==2?.115f:.28f;
  photonHeight=.91f;
  float best=float.PositiveInfinity;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m))continue;
   V d=m.obj.position-hero.position;
   float z=V.Dot(d,hero.forward);
   if(z<0||z>photonStride+IaiBody(m)+.8f||Abs(V.Dot(d,hero.right))>IaiBody(m)+.12f||!IaiClear(hero.position,m.obj.position))continue;
   float gap=z-IaiBody(m);
   photonStride=Min(photonStride,Max(0,gap-.38f));
   if(gap>=best)continue;
   best=gap;
   photonHeight=Clamp(WeaponBodyAxis(m,m.obj.position,hero.position.y+.92f).y-hero.position.y,.57f,1.14f);
  }
  for(int i=0;i<4;i++)photonLast[i]=PhotonKnuckle(i);
 }
 float PhotonPlant(float beat)=>IaiEase(PhotonBlast?-.18f:photonStage==3?-.24f:-.125f,-.018f,beat);
 void StepPhoton(float before,float after){
  if(photonHolding)return;
  float stride=photonStride*(PhotonPlant(after-photonBeat)-PhotonPlant(before-photonBeat));
  if(stride<=0)return;
  V start=hero.position;
  TravelBy(hero.forward*IaiLimit(start,hero.forward,stride));
  photonTravel+=Flat(hero.position-start).magnitude;
 }
 void TickPhoton(float dt,float before,bool simulate){
  if(!simulate||page!=0||inspect)return;
  iaiDelta+=dt;
  if(photonFlash&&(photonAge+=dt)>.58f)photonFlash=false;
  if(act!=Act.Photon||hp<=0)return;
  if(photonHolding){
   if(before<PhotonThreshold&&current.t>=PhotonThreshold)Cue(18);
   return;
  }
  float beat=current.t-photonBeat;
  if(before<photonBeat-.094f&&beat>=-.094f)Cue(9);
  if(photonLanded||beat>.065f)return;
  Mob first=null;V contact=V.zero;
  float earliest=2;
  for(int i=0;i<4;i++){
   V a=photonLast[i],b=PhotonKnuckle(i);
   photonLast[i]=b;
   if(beat<-.088f||V.Dot(b-a,hero.forward)<-.001f&&photonStage!=2)continue;
   foreach(var m in ActiveEnemies){
    if(!IaiTarget(m)||V.Dot(m.obj.position-hero.position,hero.forward)<=0||
       !IaiContact(m,a,b,.014f,out V near)||!IaiClear(hero.position,m.obj.position)||!IaiClear(hero.position,near))continue;
    float lo=0,hi=Clamp01(V.Dot(near-a,b-a)/Max(.00000001f,(b-a).sqrMagnitude));
    for(int j=0;j<6;j++){
     float mid=(lo+hi)*.5f;
     V p=V.Lerp(a,b,mid);
     if(V.Distance(p,WeaponBodyAxis(m,m.obj.position,p.y))<=IaiBody(m)+.014f)hi=mid;
     else lo=mid;
    }
    if(hi>=earliest)continue;
    earliest=hi;first=m;
    V fist=V.Lerp(a,b,hi),axis=WeaponBodyAxis(m,m.obj.position,fist.y);
    contact=fist+(axis-fist).normalized*.014f;
   }
  }
  if(first==null)return;
  photonLanded=true;
  PhotonImpact(contact);
  PhotonDamage(first,contact,PhotonBlast?3+RoundToInt(3*photonPower):photonStage==3?2:1);
  if(photonStage!=3)return;
  foreach(var m in ActiveEnemies){
   if(m==first||!IaiTarget(m))continue;
   V axis=WeaponBodyAxis(m,m.obj.position,contact.y),d=axis-contact;
   float gap=d.magnitude-IaiBody(m);
   if(gap>.54f||V.Dot(d,hero.forward)<-.08f||!IaiClear(contact,axis))continue;
   PhotonDamage(m,contact+d.normalized*Max(0,gap),1);
  }
 }
 void PhotonDamage(Mob m,V at,int damage){
  int stage=Min(3,photonStage);
  if(HammerArmored(m)){
   if(QuarryGuardian(m))GuardianArmoredHit(m,stage,at);
   else{
    if(trial==4&&crabMove==CrabMove.Stuck&&++shellHits>=3)BreakShell(m);
    EmitImpact(m,stage,true,at);
   }
   return;
  }
  m.lastDamage=Min(m.hp,damage+(m.exposed?1:0));m.hp-=m.lastDamage;
  m.lastImpact=stage;m.flash=.49f;Tint(m,1);
  if(QuarryGuardian(m))GuardianHealth(m);
  EmitImpact(m,stage,false,at);
  V dir=Flat(m.obj.position-hero.position).normalized;
  if(m.hp<=0){FinishSwordKill(m,dir);return;}
  if(HammerBoss(m)||m.statueRig!=null)return;
  m.stun=Max(m.stun,stage==3?.32f:.115f);
  if(stage==3)SkillPush(m,dir,IaiLimit(m.obj.position,dir,PhotonBlast?.46f:.38f));
 }
}
