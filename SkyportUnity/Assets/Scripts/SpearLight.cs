using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 struct SpearMark {
  public V point;
  public float life;
  public int beat;
 }
 readonly SpearMark[] spearTrail=new SpearMark[20];
 int spearCursor,spearTrailId;
 V spearRayStart,spearRayEnd,spearShockOrigin,spearShockDir;
 float spearRayAge=1,spearShockAge=1,spearShockScale;
 static readonly Color lunarSteel=new Color(.22f,.92f,1),meteorGold=new Color(1,.73f,.29f);
 void SpearCue(float x,float y,float r){
  if(SpearCharge<=0)return;
  float w=r*1.26f;
  Box(new Rect(x-w*.5f-2,y+r*.51f-2,w+4,10),night,5);
  Box(new Rect(x-w*.5f,y+r*.51f,w*SpearCharge,6),current.t>=SpearThreshold?brass:mint,3);
 }
 void ClearSpearLight(){
  spearRayAge=spearShockAge=1;
  System.Array.Clear(spearTrail,0,spearTrail.Length);
 }
 void AgeSpearLight(float dt){
  spearRayAge+=dt;spearShockAge+=dt;
  for(int i=0;i<spearTrail.Length;i++)spearTrail[i].life-=dt;
 }
 void AddSpearTrail(V tip,LanceBeat beat){
  if(!IaiClear(hero.position,tip)){spearTrailId++;return;}
  spearTrail[spearCursor]=new SpearMark{point=tip,life=beat.sweep?.146f:.11f,beat=spearTrailId};
  spearCursor=(spearCursor+1)%spearTrail.Length;
 }
 void SpearShock(V point,LanceBeat beat){
  spearShockOrigin=HammerSurface(point,.042f);spearShockAge=0;
  spearShockDir=Flat(spearAxis).normalized;
  spearShockScale=beat.finish?1.43f:beat.sweep?.97f:beat.cut==3?1.12f:.67f;
 }
 void SpearSpiral(V start,V end,float radius,float phase,float energy,Color tint){
  V axis=(end-start).normalized;
  V x=V.Cross(V.up,axis).normalized,y=V.Cross(axis,x);
  V last=start;
  for(int i=1;i<=22;i++){
   float k=i/22f,a=phase+k*PI*3.42f;
   V next=V.Lerp(start,end,k)+(x*Cos(a)+y*Sin(a))*(radius*Sin(k*PI));
   IaiBeam(last,next,.026f,.021f,tint,energy*(1-k*.6f),energy*(1-k*.6f),.16f);
   last=next;
  }
 }
 bool BareSpear=>UsingSpear&&Katana.bareSpear;
 void SpearCamera(){
  if(act!=Act.Spear||spearHolding||!UsingSpear)return;
  cam.transform.position+=spearLag;
  if(ReducedWeaponFx||spearShockAge>=.16f)return;
  float u=spearShockAge/.16f;
  cam.transform.position-=spearShockDir*(.085f*spearShockScale*Cos(8*u)*(1-u)*(1-u));
 }
 void PaintSpear(){
  if(BareSpear)return;
  if(!spearBody||!spearBody.gameObject.activeSelf)return;
  float q=SpearCharge;
  V tip=SpearTip,f=hero.forward,r=hero.right;
  if(q>0){
   float clock=current.t;
   V shaft=spearBody.forward;
   SpearSpiral(tip-shaft*1.57f,tip,.06f+.07f*q,-clock*17,.77f*q,lunarSteel);
   for(int i=0;i<6;i++){
    float k=Repeat(clock*1.94f+i*.173f,1);
    V p=tip-shaft*((1-k)*1.55f)+spearBody.right*Sin(i*2.7f)*.042f;
    IaiBeam(p-shaft*.27f,p,.009f,.034f,lunarSteel,0,.83f*q,.42f);
    V foot=hero.position+r*(i%2==0?1:-1)*(.16f+.43f*k);
    V a=HammerSurface(foot-f*(.17f+.76f*k),.04f+.12f*k*k);
    IaiBeam(a,a+f*.29f,.056f,.009f,iaiSilver,.44f*q*Sin(k*PI),0,.05f);
   }
   IaiBeam(tip-r*.21f,tip+r*.21f,.022f,.022f,Color.white,.76f*q,.76f*q,.35f);
   IaiBeam(tip-V.up*.14f,tip+V.up*.14f,.066f,.066f,lunarSteel,q,q,.12f);
  }
  for(int i=0;i<spearTrail.Length;i++){
   var a=spearTrail[i];var b=spearTrail[(i+1)%spearTrail.Length];
   if(a.life<=0||b.life<=a.life||a.beat!=b.beat)continue;
   float u=Clamp01(a.life*8),v=Clamp01(b.life*8);
   IaiBeam(a.point,b.point,.092f*u,.092f*v,lunarSteel,u*.7f,v*.7f,.14f);
   IaiBeam(a.point,b.point,.028f*u,.028f*v,Color.white,u,v,.53f);
  }
  if(act==Act.Spear&&!spearHolding&&spearMove==3&&SpearTime<.63f&&IaiClear(hero.position,tip)){
   float u=Sin(PI*Clamp01(SpearTime/.63f));
   SpearSpiral(spearFront,tip,.23f,SpearTime*-25,u*.86f,iaiSilver);
  }
  if(spearRayAge<.255f){
   float u=1-IaiEase(.033f,.255f,spearRayAge);
   IaiBeam(spearRayStart,spearRayEnd,.255f*u,.182f*u,meteorGold,.95f*u,.83f*u,.21f);
   IaiBeam(spearRayStart,spearRayEnd,.078f*u,.037f*u,Color.white,u,u,.66f);
   SpearSpiral(spearRayStart,spearRayEnd,.26f+1.2f*spearRayAge,-spearRayAge*24,u,meteorGold);
  }
  if(spearShockAge>=.276f)return;
  float age=spearShockAge/.276f,fade=1-age;
  float radius=spearShockScale*(1-fade*fade);
  V last=spearShockOrigin;
  for(int i=0;i<=20;i++){
   V dir=Quaternion.AngleAxis(-114+i*11.4f,V.up)*spearShockDir;
   V p=HammerSurface(spearShockOrigin+dir*IaiLimit(spearShockOrigin,dir,radius),.043f);
   if(i>0)IaiBeam(last,p,.046f*fade,.046f*fade,spearShockScale>1?meteorGold:lunarSteel,.8f*fade,.8f*fade,.28f);
   last=p;
  }
 }
}
