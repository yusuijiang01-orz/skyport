using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using Q=UnityEngine.Quaternion;
using V=UnityEngine.Vector3;

public partial class Pass {
 Transform spearBody,spearHead;
 Material spearMetal;
 V spearFront;
 V SpearTip=>spearBody.TransformPoint(V.forward*SpearLength);
 void BuildSpear(){
  spearMetal=new Material(Resources.Load<Shader>("MoonwheelMetal"));
  using(var stream=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("WPN014Mesh").bytes)))
   spearBody=WeaponPart(stream,"WPN014 · 精钢长枪",spearMetal);
  spearHead=System.Array.Find(galeChest.GetComponentsInChildren<Transform>(),t=>t.name=="Head");
  if(!spearIcon)spearIcon=Resources.Load<Texture2D>(SpearId);
  BuildIaiLight();
 }
 void ReleaseSpear(){
  if(spearBody)Destroy(spearBody.GetComponent<MeshFilter>().sharedMesh);
  if(spearMetal)Destroy(spearMetal);
 }
 // Store stance feet in world space. Only a swinging foot follows the root.
 struct SpearFoot {
  public V plant;
  public int step;
 }
 SpearFoot spearL,spearR;
 void SpearLeg(bool left,ref SpearFoot foot,float t,float spin,float twist,float settle){
  Transform thigh=left?galeThighL:galeThighR,shin=left?galeShinL:galeShinR,ankle=left?galeFootL:galeFootR;
  float side=left?-1:1;
  V basePos=ankle.position;
  Q rest=ankle.rotation;
  V ground=hero.position;
  float y=basePos.y-ground.y;
  V landing=basePos;
  float phase=0,turn=spin;
  int step=0;
  for(int i=0;i<SpearBeats.Length;i++){
   var beat=SpearBeats[i];
   bool lead=left==(spearMove!=2&&i%2==0);
   float start=beat.Start-(lead?.052f:-.049f);
   float end=beat.peak+(lead?-.011f:.086f);
   if(beat.sweep){
    start=beat.peak+(left?-.182f:-.106f);
    end=beat.peak+(left?-.043f:.051f);
    if(spearMove==3){
     start=beat.peak+(left?-.16f:-.094f);
     end=beat.peak+(left?-.032f:.06f);
    }
   }
   if(t<start)break;
   step=i+1;
   phase=IaiEase(start,end,t);
   float fore=beat.sweep?(left?.105f:-.12f):lead?(beat.cut==3?.31f:.24f):-.16f;
   if(beat.sweep&&spearMove==3&&left)fore=-.024f;
   landing=ground+hero.right*(side*.153f)+hero.forward*fore;
   landing.y=HammerFloor(landing)+y;
  }
  if(Abs(foot.step)!=step)foot.step=step;
  if(phase>=1&&foot.step>0){foot.plant=landing;foot.step=-step;}
  V target=phase>=1?foot.plant:V.Lerp(foot.plant,landing,phase)+V.up*(Sin(PI*phase)*(spearMove==2?.19f:.135f));
  // Release a trailing foot when the root outruns its support polygon.
  // Preserve the vertical step arc, then replant under the moving hip.
  V trail=Flat(target-landing);
  float limit=step==0?.32f:.24f;
  if(trail.sqrMagnitude>limit*limit){
   V correction=V.ClampMagnitude(trail,limit)-trail;
   target+=correction;
   if(phase>=1||step==0)foot.plant+=correction;
  }
  if(spearPass.active){
   float pass=spearPass.progress;
   target=V.Lerp(target,landing,IaiEase(0,.25f,pass));
   target+=hero.forward*side*.15f*Sin(PI*pass)+V.up*.14f*Sin(PI*IaiEase(left?.5f:0,left?1:.5f,pass));
  }
  target=V.Lerp(target,basePos,settle)+V.up*(.036f*Sin(PI*settle));
  Q pivot=Q.AngleAxis(turn+twist*(left?.29f:.51f),V.up);
  SolveGaleLimb(thigh,shin,ankle,target,pivot*hero.TransformDirection(new V(side*.32f,0,1)));
  ankle.rotation=pivot*rest;
 }
 void PoseSpear(){
  if(!spearBody||!CanCarryWheel)return;
  bool active=act==Act.Spear;
  float t=active&&!spearHolding?SpearTime:-1;
  if(!active||spearHolding){
   spearL=new SpearFoot{plant=galeFootL.position};
   spearR=new SpearFoot{plant=galeFootR.position};
  }
  bool burst=spearMove==3;
  float settle=IaiEase(SpearEnd-(burst?.195f:.137f),SpearEnd,t);
  float load=active?IaiEase(0,.118f,current.t)*(1-settle):0;
  float coil=active?IaiEase(.035f,.35f,spearHolding?current.t:spearRelease)*(1-IaiEase(.015f,.15f,t)):0;
  float extend=0,drive=0,brake=0,arc=0,sweep=0,spin=0,weight=0,grade=0;
  if(active&&!spearHolding){
   foreach(var b in SpearBeats){
    float beat=t-b.peak;
    if(b.sweep){
     sweep=IaiEase(-.226f,-.103f,beat)*(1-IaiEase(.122f,burst?.305f:.289f,beat));
     arc=IaiEase(-.142f,.142f,beat);
     if(burst)spin=360*IaiEase(-.107f,.307f,beat);
    }else{
     float recovery=burst&&!b.finish?.105f:b.cut==3?.211f:.165f;
     float retract=1-IaiEase(.024f,recovery,beat);
     float thrust=IaiEase(-b.reach,.004f,beat)*retract;
     extend+=thrust;
     drive+=IaiEase(-b.reach-.037f,-.018f,beat)*retract;
     brake+=Sin(PI*IaiEase(0,.084f,beat));
     if(b.cut==3)weight+=thrust;
     if(burst)grade+=(b.cut==2?.095f:b.finish?0:-.047f)*thrust;
    }
   }
  }
  V up=V.up,f=hero.forward,r=hero.right;
  // A low entry shifts weight onto the outside leg. The rear shoulder
  // drives the counter-thrust while the guiding hand opens the line.
  float gather=active&&!spearHolding?Sin(PI*IaiEase(0,SpearBeats[0].peak,t)):0;
  float sweepLow=sweep*(1-IaiEase(.38f,.88f,arc));
  float thrustSide=burst?Sin(PI*(t-.05f)/.20f)*extend:0;
  float twist=load*29+coil*11-55*drive+10*brake+14*gather+13*thrustSide;
  float bladeYaw=Lerp(-36,-12,load)-coil*7+extend*10;
  if(sweep>0){
   float cutter=burst?Lerp(-119,119,arc):Lerp(-104,87,arc);
   float torso=burst?Lerp(-74,93,IaiEase(-.16f,.14f,t-.828f)):Lerp(-59,74,IaiEase(.047f,.354f,t));
   twist=Lerp(twist,torso-(burst?spin:0),sweep);
   bladeYaw=Lerp(bladeYaw,cutter-(burst?spin:0),sweep);
  }
  float breath=Sin(time*5)*.009f;
  float lean=9*load+15*coil+17*drive+10*weight-7*brake+16*sweepLow;
  float push=Sin(PI*arc)*sweep;
  float sink=load*.086f+coil*.088f+drive*.048f+weight*.042f+.057f*brake+.104f*sweepLow+.09f*gather;
  float roll=load*5-extend*8+push*19+thrustSide*12-weight*8;
  if(active&&spearPass.active&&!spearHolding){
   float transfer=Sin(PI*spearPass.progress);
   float catchStep=Sin(PI*IaiEase(.132f,.249f,t-SpearBeats[SpearBeats.Length-1].End));
   lean+=16*transfer+9*catchStep;
   twist-=29*transfer;
   bladeYaw-=43*transfer;
   sink+=.09f*transfer+.10f*catchStep;
  }
  if(active){
   Q pivot=Q.AngleAxis(spin,up);
   galeHip.position+=pivot*(f*(-.056f*load-.049f*coil+.217f*drive+.096f*weight-.075f*gather)+r*(.034f*load-.098f*drive+.121f*push+.048f*thrustSide))-up*(sink+breath*coil);
   galeHip.rotation=Q.AngleAxis(spin+twist*.47f,up)*galeHip.rotation;
   galeSpine.rotation=Q.AngleAxis(twist*.32f,up)*Q.AngleAxis(lean,pivot*r)*galeSpine.rotation;
   galeChest.rotation=Q.AngleAxis(twist*.21f,up)*Q.AngleAxis(roll,pivot*f)*galeChest.rotation;
   if(spearHead)spearHead.rotation=Q.AngleAxis(-twist*.7f+Sin(spin*Deg2Rad)*19,up)*Q.AngleAxis(-lean*.65f,pivot*r)*spearHead.rotation;
   if(!spearHolding){
    SpearLeg(true,ref spearL,t,spin,twist,settle);
    SpearLeg(false,ref spearR,t,spin,twist,settle);
   }
  }
  // Two palm sockets share one rigid haft. The leading hand guides the point
  // while the back hand feeds the handle through it on extension.
  float span=.331f+.046f*load-.112f*extend+.089f*sweep;
  float rear=.578f+.096f*load-.382f*extend-.181f*sweep;
  float reach=SpearLength-rear-span*.5f;
  float yaw=spin+bladeYaw;
  Q plane=Q.AngleAxis(spin+twist,up)*hero.rotation;
  V off=new V(.084f+.052f*load-.087f*extend,.175f-.089f*coil+.047f*extend+breath,.326f-.067f*load+.21f*extend);
  off=V.Lerp(off,new V(.012f,.17f+.093f*(arc-.5f),.417f),sweep);
  V mid=galeHip.position+plane*off;
  float aim=Asin(Clamp((hero.position.y+spearHeight+grade-mid.y)/reach,-.38f,.38f))*Rad2Deg;
  // Skim low into the sweep, then lift through the opposite shoulder.
  aim+=sweep*Lerp(-10,15,IaiEase(.17f,.87f,arc));
  float elevation=Lerp(28,Lerp(6-8*coil,aim,Max(extend,sweep)),load);
  if(act==Act.Roll||Down)elevation=71;
  Q basis=hero.rotation*Q.Euler(-elevation,yaw,18-31*sweep);
  Q palm=Q.Inverse(weaponGrip.localRotation);
  Q right=basis*palm,left=basis*Q.AngleAxis(180,V.forward)*palm;
  V half=basis*V.forward*(span*.5f);
  V wr=-half-right*weaponGrip.localPosition,wl=half-left*weaponGrip.localPosition;
  mid=IaiSeatPoint(mid,galeUpper.position-wr,IaiReach(galeUpper,galeFore,galeHand),
                       galeLeftUpper.position-wl,IaiReach(galeLeftUpper,galeLeftFore,galeLeftHand));
  SolveGaleLimb(galeUpper,galeFore,galeHand,mid+wr,plane*V.right-up*.6f);
  SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,mid+wl,plane*V.left-up*.68f);
  galeHand.rotation=right;galeLeftHand.rotation=left;
  spearFront=mid+half;
  spearBody.SetPositionAndRotation(mid-basis*V.forward*(rear+span*.5f),basis);
  spearMetal.SetFloat("_Light",BareSpear?0:(SpearCharge+.34f*extend)*(ReducedWeaponFx?.27f:1));
 }
}
