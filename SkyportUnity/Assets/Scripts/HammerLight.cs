using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 const int HammerRays=56;
 const float HammerAfterglow=1.28f;
 struct HammerArc {public Mob from,to;}
 struct HammerCrack {public V a,b,side;public float at,heat;public bool fork;}
 sealed class HammerBurst {
  public bool active,rain,cave;
  public int count;
  public float age,height;
  public V origin,verdict;
  public readonly HammerArc[] links=new HammerArc[HammerMax];
  public readonly float[] limits=new float[HammerRays];
  public readonly HammerCrack[] cracks=new HammerCrack[12*5+6];
  public int crackCount;
  public Color accent;
 }
 // Two slots let the final cracks cool while the next swing lands.
 readonly HammerBurst[] hammerBursts={new HammerBurst(),new HammerBurst()};
 int hammerSlot;
 static V HammerRadial(float angle)=>new V(Cos(angle),0,Sin(angle));
 void RetireHammer(HammerBurst fx){
  fx.active=false;fx.count=0;System.Array.Clear(fx.links,0,fx.links.Length);
 }
 void ClearHammerBursts(){
  foreach(var fx in hammerBursts)RetireHammer(fx);
  if(hammerDustRenderer)hammerDustRenderer.enabled=false;
 }
 HammerBurst StartHammerBurst(V point,bool rain){
  var fx=hammerBursts[hammerSlot];hammerSlot=1-hammerSlot;
  RetireHammer(fx);
  fx.active=true;fx.age=0;fx.origin=point;fx.rain=rain;
  fx.cave=InQuarry||Inside||InParkHouse;
  fx.accent=rain?new Color(.48f,.90f,1):fx.cave?new Color(.45f,.60f,1):new Color(1,.75f,.32f);
  fx.height=fx.cave?1.67f:6.4f;
  if(fx.cave&&Physics.Raycast(point+V.up*.08f,V.up,out var ceiling,fx.height,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
   fx.height=Max(.1f,ceiling.distance-.04f);
  for(int i=0;i<HammerRays;i++)fx.limits[i]=IaiLimit(point,HammerRadial(i*2*PI/HammerRays),HammerWave);
  TraceHammerCracks(fx);
  return fx;
 }
 void AgeHammerBursts(float dt){
  foreach(var fx in hammerBursts){
   if(!fx.active)continue;
   float before=fx.age;fx.age+=dt;
   if(before<.028f&&fx.age>=.028f&&fx.count>0)Cue(11);
   if(before<.125f&&fx.age>=.125f&&fx.count>=HammerThreshold){
    Cue(14);if(!ReducedWeaponFx)kick=Max(kick,.045f);
   }
   if(fx.age>=HammerAfterglow)RetireHammer(fx);
  }
 }
 void PaintHammerLight(){
  ClearHammerDust();
  if(CarryHammer&&hammer.gameObject.activeInHierarchy)HammerCoils();
  foreach(var fx in hammerBursts){
   if(!fx.active)continue;
   float a=fx.age;
   if(a<.53f){
    HammerPillar(fx,fx.origin,a,false);
    HammerRing(fx,a);
   }
   if(a<.59f)for(int k=0;k<fx.count;k++)HammerConduction(fx,k);
   if(fx.count>=HammerThreshold&&a>=.125f&&a<.73f)
    HammerPillar(fx,fx.verdict,a-.125f,true);
   HammerFissures(fx);
   if(a<.96f)HammerEjecta(fx);
  }
  UploadHammerDust();
 }
 void HammerCoils(){
  float t=act==Act.Hammer?current.t:0;
  float q=IaiEase(.04f,.48f,t)*(1-IaiEase(.55f,HammerContact,t));
  float clock=hammerClock;
  int lines=ReducedWeaponFx?1:2+FloorToInt(3*q);
  for(int j=0;j<lines;j++){
   V last=V.zero;
   for(int k=0;k<=15;k++){
    float u=k/15f;
    float phi=2.4f*j+clock*(2.7f+q*5)+u*5.3f+.17f*Sin(93*u+15*clock);
    float r=.204f+.022f*Sin(16*k+j+clock*24)+q*.034f;
    V p=hammer.TransformPoint(hammerEye+new V(Cos(phi)*r,(u-.5f)*.61f,Sin(phi)*r));
    if(k>0)IaiBeam(last,p,.014f+q*.008f,.012f+q*.009f,iaiBlue,.57f+q*.38f,.65f+q*.35f,.70f);
    last=p;
   }
  }
  if(q<=0)return;
  for(int j=0;j<(ReducedWeaponFx?4:15);j++){
   float phase=Repeat(t*2.7f+.617f*j,1),ang=j*2.4f+phase*1.23f;
   V d=new V(Cos(ang),.35f*Sin(j*51),Sin(ang));
   V p=hammer.TransformPoint(hammerEye+d*(.17f+.48f*(1-phase)*(1-phase)));
   IaiBeam(p,p+hammer.TransformDirection(d)*.067f,.017f,.002f,iaiSilver,q*Sin(PI*phase),.03f,.40f);
  }
 }
 void HammerBolt(V from,V to,float seed,float width,float energy,Color tint,bool chain){
  V axis=to-from;
  if(axis.sqrMagnitude<.0001f||energy<.006f)return;
  V lateral=V.Cross(axis,V.up).normalized;
  if(lateral.sqrMagnitude<.01f)lateral=V.right;
  V side=V.Cross(lateral,axis.normalized);
  float amp=Min(chain?.125f:.195f,axis.magnitude*.095f);
  int steps=chain?11:16;
  V last=from;
  for(int i=1;i<=steps;i++){
   float u=i/(float)steps;
   float shift=seed+Mathf.Floor(hammerClock*22)*.66f;
   V bend=lateral*Sin(i*17.85f+shift)+side*Sin(i*58.42f-shift);
   // A target link bends vertically so its footprint stays on the clear ray.
   if(chain)bend=V.up*Sin(i*36.45f+shift);
   V p=V.Lerp(from,to,u)+bend*(amp*Sin(PI*u));
   IaiBeam(last,p,width,width,tint,energy,energy,1);
   IaiBeam(last,p,width*3.4f,width*3.4f,iaiBlue,.27f*energy,.27f*energy,0);
   last=p;
  }
 }
 static V ArcTarget(Mob m)=>m.obj.position+V.up*(m.bossRig!=null?.95f:m.kind==0?.37f:.5f);
 void HammerConduction(HammerBurst fx,int k){
  float age=fx.age-.009f*k;
  if(age<0)return;
  var arc=fx.links[k];
  if(!arc.to.obj||!arc.to.obj.gameObject.activeInHierarchy)return;
  if(arc.from!=null&&(!arc.from.obj||!arc.from.obj.gameObject.activeInHierarchy))return;
  V a=arc.from==null?fx.origin:ArcTarget(arc.from),b=ArcTarget(arc.to);
  if(!IaiClear(a,b))return;
  float e=Pow(Clamp01(1-age/.52f),1.52f);
  HammerBolt(a,b,k*61.5f,.038f,e,iaiSilver,true);
 }
 void HammerPillar(HammerBurst fx,V center,float age,bool judgment){
  float fade=Pow(Clamp01(1-age/(judgment?.57f:.44f)),1.92f);
  float height=fx.height*(judgment?.84f:1);
  if(judgment&&fx.cave&&Physics.Raycast(center+V.up*.08f,V.up,out var hit,height,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
   height=Max(.1f,hit.distance-.045f);
  float grow=fx.cave?.17f+.83f*IaiEase(0,.084f,age):1;
  V top=center+V.up*(height*grow);
  float radius=judgment?.107f:.082f;
  HammerBolt(center,top,judgment?72:16,radius,fade,iaiSilver,false);
  IaiBeam(center,top,.31f*fade,.064f,iaiBlue,fade*.52f,fade*.12f,0);
  if(ReducedWeaponFx)return;
  for(int j=0;j<3;j++){
   V off=HammerRadial(2*PI*j/3+age*2);
   float span=IaiLimit(center,off,.33f+age*.62f);
   V lead=center+off*span;
   HammerBolt(lead,V.Lerp(top,center,.38f+.095f*j),j*2.5f,.026f,fade*.68f,fx.accent,false);
  }
 }
 void HammerRing(HammerBurst fx,float a){
  float radius=HammerWave*(1-Pow(1-Clamp01((a+.018f)/.47f),2.37f));
  float fade=Clamp01(1-a/.51f);
  V prev=HammerSurface(fx.origin+V.right*Min(radius,fx.limits[0]),.061f);
  bool open=fx.limits[0]>=radius;
  for(int i=1;i<=HammerRays;i++){
   float limit=fx.limits[i%HammerRays];
   V p=HammerSurface(fx.origin+HammerRadial(2*PI*i/HammerRays)*Min(limit,radius),.061f);
   if(limit>=radius&&open){
    IaiBeam(prev,p,.053f,.053f,fx.accent,fade,fade,.58f);
    IaiBeam(prev,p,.16f,.16f,iaiBlue,fade*.35f,fade*.35f,0);
   }
   open=limit>=radius;prev=p;
  }
 }
 // Trace terrain and walls once at impact, including the short side branches.
 void TraceHammerCracks(HammerBurst fx){
  fx.crackCount=0;
  for(int i=0;i<12;i++){
   float angle=i*2*PI/12+.11f*(i%3);
   V last=fx.origin;float span=1.16f+.37f*(i%4);
   for(int j=1;j<=5;j++){
    float u=j*.2f;
    float at=u*.109f-.026f;
    V dir=HammerRadial(angle+.135f*Sin(i*19+j*37));
    V p=HammerSurface(last+dir*(span*.2f),.031f);
    if(!IaiClear(last,p))break;
    float energy=1-.65f*u;
    V across=V.Cross(dir,V.up)*(.039f*(1-.74f*u));
    fx.cracks[fx.crackCount++]=new HammerCrack{a=last,b=p,side=across,at=at,heat=energy};
    if(j==3&&i%2==0){
     V b=HammerSurface(last+HammerRadial(angle+.77f)*.38f,.04f);
     if(IaiClear(last,b))fx.cracks[fx.crackCount++]=new HammerCrack{a=last,b=b,at=at,heat=energy,fork=true};
    }
    last=p;
   }
  }
 }
 void HammerFissures(HammerBurst fx){
  float fade=Pow(1-fx.age/HammerAfterglow,1.52f);
  for(int i=0;i<fx.crackCount;i++){
   var c=fx.cracks[i];if(fx.age<c.at)continue;
   float energy=c.heat*fade;
   if(c.fork){IaiBeam(c.a,c.b,.022f,.003f,iaiBlue,energy,.03f*fade,0);continue;}
   HammerQuad(c.a-c.side,c.a+c.side,c.b+c.side*.81f,c.b-c.side*.81f,new Color(.08f,.081f,.12f,fade*.91f));
   IaiBeam(c.a+V.up*.008f,c.b+V.up*.008f,.041f,.026f,fx.accent,energy,energy*.79f,.33f);
  }
 }
}
