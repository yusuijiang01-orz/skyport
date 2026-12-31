using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 static readonly Color iaiRose=new Color(1,.105f,.235f),iaiPearl=new Color(1,.69f,.76f);
 struct BladeTrace {
  public V tip,inner;
  public float t,weight;
  public int swing;
 }
 // Sampling is driven by combat steps, never the number of paint calls.
 readonly BladeTrace[] iaiTrace=new BladeTrace[48];
 int traceHead,traceCount;
 V iaiDashOrigin;
 V iaiImpactPoint;
 static readonly int iaiKeyId=Shader.PropertyToID("_IaiKey"),iaiShadeId=Shader.PropertyToID("_IaiShade");
 static readonly int iaiDuelId=Shader.PropertyToID("_IaiDuel");
 static void SetIaiLight(V center,float power,float shade){
  Shader.SetGlobalVector(iaiKeyId,new Vector4(center.x,center.y,center.z,power));
  Shader.SetGlobalFloat(iaiShadeId,shade);
 }
 void PaintIaiLighting(){
  bool duel=act==Act.Iai&&(iaiMove==IaiMove.Flash||iaiCut>=2)&&iaiMark!=null&&iaiMark.obj&&page==0;
  if(duel){
   V p=iaiMark.obj.position;
   Shader.SetGlobalVector(iaiDuelId,new Vector4(p.x,p.y,p.z,1));
  }else Shader.SetGlobalVector(iaiDuelId,Vector4.zero);
  if(QuietIai||page!=0||inspect){SetIaiLight(V.zero,0,0);return;}
  float shade=0,power=0;
  V center=edgeNow.tip;
  if(act==Act.Iai){
   float t=current.t;
   bool rush=iaiMove==IaiMove.Flash;
   float dt=t-(rush?iaiBeats[iaiSwings[IaiSwing(t)]]:iaiContact);
   float edge=IaiEase(-.074f,-.012f,dt)*(1-IaiEase(.006f,.12f,dt));
   power=rush&&iaiFinish<IaiFinal?0:.42f*edge+.23f*IaiCharge;
   if(IaiCharge>0)center=iaiSaya.position;
   if(rush){
    float last=t-iaiFinish;
    shade=IaiEase(.09f,.191f,t)*(.44f+.28f*IaiEase(-.156f,-.024f,last))*(1-IaiEase(0,.275f,last));
   }else shade=.18f*IaiCharge+.11f*edge;
  }
  if(iaiPunch>0){
   float u=1-iaiPunch/iaiPunchTime;
   float light=iaiPunchSize*(1-u)*(1-u);
   center=V.Lerp(center,iaiImpactPoint,Clamp01(light*4));
   power+=1.58f*light;
   if(iaiPunchSize>.9f)PaintIaiBreak(iaiImpactPoint,u);
  }
  SetIaiLight(center,power,shade);
 }
 // The shock front expands in real time while steel, sparks and victims hold.
 void PaintIaiBreak(V p,float u){
  float fade=1-IaiEase(.058f,.94f,u),grow=1-(1-u)*(1-u);
  V center=p+V.up*.08f;
  V side=cam.transform.right;
  for(int i=-1;i<=1;i+=2){
   V end=center+side*(i*(1.65f+grow*1.85f));
   IaiBeam(center,end,.095f,.003f,iaiPearl,fade,0,.5f);
   IaiBeam(center,end,.45f,.012f,iaiRose,fade*.89f,0,0);
  }
  // The central column collapses into a horizontal shock in the first 80 ms.
  float core=1-IaiEase(.033f,.4f,u);
  V high=center+V.up*(2.15f-.81f*grow)-side*.28f;
  IaiBeam(center,high,.178f,.006f,iaiPearl,core,0,.55f);
  IaiBeam(center,high,.61f,.048f,iaiRose,.89f*core,0,0);
  V prev=V.zero,normal=V.zero;
  float old=0;
  for(int j=0;j<=40;j++){
   float a=2*PI*j/40;
   float energy=fade*(.63f+.37f*Cos(3*a+4*grow));
   V radial=side*Cos(a)+cam.transform.up*Sin(a);
   V rim=center+radial*(.37f+1.46f*grow);
   if(j>0){
    IaiStrip(prev,rim,normal*.129f,radial*.129f,iaiRose,old*.69f,energy*.69f,0);
    IaiStrip(prev,rim,normal*.031f,radial*.031f,iaiPearl,old*.84f,energy*.84f,.43f);
   }
   prev=rim;old=energy;normal=radial;
  }
  // Jagged filaments, anchored to the actual contact.
  for(int i=0;i<9;i++){
   float a=i*(2*PI/9)+.24f;
   V dir=hero.right*Cos(a)+iaiFacing*Sin(a);
   V v=dir+V.up*(.36f+.58f*Cos(i*4.17f));
   V start=center+v*.09f;
   for(int j=1;j<=5;j++){
    float k=j*.2f;
    V b=center+v*(k*(1.17f+2.1f*grow))+
        V.up*(.14f*Sin(i*43+j*21))+side*(.14f*Cos(i*17+j*37));
    float energy=(1-k*.86f)*fade;
    IaiBeam(start,b,.059f,.033f,i%4==0?iaiSilver:iaiPearl,energy,energy,.32f);
    IaiBeam(start,b,.137f,.093f,iaiRose,energy*.68f,energy*.52f,0);
    start=b;
   }
  }
 }
 void ClearIaiSweep(){
  ClearIaiStorm();iaiMark=null;iaiCameraLift=iaiRise=iaiPursuitTime=iaiLandingWeight=0;
  Shader.SetGlobalVector(iaiDuelId,Vector4.zero);
  traceHead=traceCount=0;
  SetIaiLight(V.zero,0,0);
 }
 void RecordIaiSweep(float before,float t){
  if(before==0)iaiDashOrigin=hero.position;
  bool rush=iaiMove==IaiMove.Flash;
  int k=rush?IaiSwing(t):iaiCut;
  float beat=rush?iaiBeats[iaiSwings[k]]:iaiContact;
  bool wide=rush?k==6:iaiMove==IaiMove.Moon||k==4;
  float start=beat-(rush&&k!=0?.055f:.037f),end=beat+(wide?.076f:.062f);
  if(t<start||before>=end||t<=before)return;
  V v0=edgeBefore.tip-edgeBefore.Guard,v1=edgeNow.tip-edgeNow.Guard;
  int steps=Clamp(CeilToInt(V.Angle(v0,v1)/10f),1,8);
  for(int j=1;j<=steps;j++){
   float u=j/(float)steps,at=Lerp(before,t,u);
   if(at<start||at>end)continue;
   V guard=V.Lerp(edgeBefore.Guard,edgeNow.Guard,u),ray=V.Slerp(v0,v1,u);
   float edge=IaiEase(start,start+.024f,at)*(1-IaiEase(end-.023f,end,at));
   float boost=wide?.78f:rush?.54f:k==0?.42f:.64f;
   V tip=guard+ray*(1+boost*(.78f+.22f*edge));
   tip.y=Max(tip.y,hero.position.y+.045f);
   iaiTrace[traceHead]=new BladeTrace{inner=guard+ray*.24f,tip=tip,t=at,weight=edge,swing=k};
   traceHead=(traceHead+1)%iaiTrace.Length;
   traceCount=Min(traceCount+1,iaiTrace.Length);
  }
 }
 // A tapered translucent ribbon below the hot rim. Adjacent turns never
 // share indices, even if a low frame rate covers more than one swing.
 void PaintIaiSweep(){
  if(act!=Act.Iai||traceCount<2)return;
  bool rush=iaiMove==IaiMove.Flash;
  BladeTrace last=default;
  V normal=V.zero;
  float prior=0;
  for(int i=traceCount;i>0;i--){
   int index=(traceHead+iaiTrace.Length-i)%iaiTrace.Length;
   BladeTrace sample=iaiTrace[index],next=iaiTrace[(index+1)%iaiTrace.Length];
   bool wide=rush?sample.swing==6:iaiMove==IaiMove.Moon||sample.swing==4;
   float age=(current.t-sample.t)/(wide?.208f:rush?.123f:.137f);
   if(age>=1)continue;
   float q=sample.weight*(1-age*age);
   if(i==1&&current.t>sample.t+.009f)q=0;
   V rim=sample.tip;
   bool connected=last.t>0&&last.swing==sample.swing;
   V tangent=(i>1&&next.swing==sample.swing?next.tip:rim)-(connected?last.tip:rim);
   V across=V.Cross(tangent,cam.transform.position-rim).normalized;
   if(connected&&V.Dot(across,normal)<0)across=-across;
   float width=(wide?.84f:.64f)*(.4f+.6f*q);
   int id=iaiCrestVertices.Count;
   Color32 tint=new Color(1,1,1,q*(QuietIai?.24f:.88f));
   iaiCrestVertices.Add(rim);iaiCrestVertices.Add(V.Lerp(rim,sample.inner,width));
   iaiCrestUV.Add(new Vector2(0,0));iaiCrestUV.Add(new Vector2(1,0));
   iaiCrestColors.Add(tint);iaiCrestColors.Add(tint);
   if(connected){
    iaiCrestIndices.Add(id-2);iaiCrestIndices.Add(id-1);iaiCrestIndices.Add(id);
    iaiCrestIndices.Add(id);iaiCrestIndices.Add(id-1);iaiCrestIndices.Add(id+1);
    float size=wide?1.34f:1;
    V w0=normal*size,w1=across*size;
    IaiStrip(last.tip,rim,w0*.25f,w1*.25f,iaiRose,prior*.84f,q*.84f,0);
    IaiStrip(last.tip,rim,w0*.084f,w1*.084f,iaiPearl,prior,q,.68f);
    if(!QuietIai){
     V Thread(BladeTrace s)=>V.LerpUnclamped(s.inner,s.tip,1.09f+.04f*Sin(42*s.t));
     IaiStrip(Thread(last),Thread(sample),normal*.014f,across*.014f,wide?iaiSilver:iaiPearl,prior*.84f,q*.84f,.22f);
    }
   }
   last=sample;prior=q;normal=across;
  }
 }
 void PaintIaiRush(){
  if(act!=Act.Iai||QuietIai)return;
  bool flash=iaiMove==IaiMove.Flash;
  float t=current.t,beat=t-iaiContact;
  if(iaiBlinkAt>=0&&t-iaiBlinkAt<.169f){
   float fade=1-IaiEase(.012f,.169f,t-iaiBlinkAt);
   V route=Flat(iaiBlinkEnd-iaiDashOrigin).normalized;
   for(int k=0;k<5;k++){
    V offset=V.up*(.34f+.124f*k+IaiLiftHeight*.56f)+hero.right*(k%2==0?-.23f:.19f);
    V a=iaiDashOrigin+offset-route*(.065f*k);
    V b=iaiBlinkEnd+offset*.85f;
    IaiBeam(a,b,.008f,.048f,k==1?iaiSilver:iaiPearl,.32f*fade,.94f*fade,.45f);
    IaiBeam(a,b,.019f,.145f,iaiRose,.21f*fade,.58f*fade,0);
   }
  }
  // A thin anticipation line at the mouth precedes the bright cutting edge.
  float line=IaiEase(-.145f,-.082f,beat)*(1-IaiEase(-.06f,-.007f,beat));
  if(line<=0||iaiCut>0)return;
  V p=iaiSaya.position;
  float size=flash?2.06f:iaiMove==IaiMove.Moon?2.34f:.78f;
  for(int k=-1;k<=1;k+=2){
   V end=p+cam.transform.right*(size*k);
   IaiBeam(p,end,.022f,.005f,iaiPearl,line,0,.39f);
   IaiBeam(p,end,.094f,.019f,iaiRose,line*.81f,0,0);
  }
 }
}
