using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 struct IaiStroke {
  public V a,b;
  public bool final;
  public float life,age;
 }
 sealed class IaiEcho {
  public Mesh mesh;
  public MeshRenderer skin;
  public Material mat;
  public float remaining;
 }
 static readonly Color iaiBlue=new Color(.21f,.56f,1),iaiSilver=new Color(.57f,.82f,1);
 readonly IaiStroke[] iaiLines=new IaiStroke[5];
 readonly IaiEcho[] iaiEchoes=new IaiEcho[2];
 readonly List<V> iaiVertices=new List<V>(1400);
 readonly List<int> iaiIndices=new List<int>(2100);
 readonly List<Color32> iaiColours=new List<Color32>(1400);
 readonly List<Vector2> iaiUV=new List<Vector2>(1400);
 MeshRenderer iaiLightRenderer;
 Mesh iaiLightMesh;
 Material iaiLightMaterial;
 int iaiLineIndex;
 bool iaiLightActive;
 float iaiDelta;
 void BuildIaiLight(){
  if(iaiLightRenderer)return;
  var n=Form.Node("Weapon light",transform,V.zero);
  n.SetPositionAndRotation(V.zero,Quaternion.identity);
  iaiLightMesh=new Mesh{name="WPN017 · strokes and moon"};iaiLightMesh.MarkDynamic();
  n.gameObject.AddComponent<MeshFilter>().sharedMesh=iaiLightMesh;
  iaiLightRenderer=n.gameObject.AddComponent<MeshRenderer>();
  iaiLightMaterial=new Material(Resources.Load<Shader>("IaiLight"));
  iaiLightRenderer.sharedMaterial=iaiLightMaterial;
  iaiLightRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  iaiLightRenderer.receiveShadows=false;iaiLightRenderer.enabled=false;
 }
 void ClearIaiLight(){
  ClearIaiStorm();
  if(iaiLightRenderer)iaiLightRenderer.enabled=false;
  foreach(var e in iaiEchoes)if(e!=null){e.skin.enabled=false;e.remaining=0;}
  System.Array.Clear(iaiLines,0,iaiLines.Length);
  iaiLightActive=false;
  if(iaiCrestRenderer)iaiCrestRenderer.enabled=false;
  System.Array.Clear(iaiSparks,0,iaiSparks.Length);
 }
 void ReleaseIaiLight(){
  ClearIaiSweep();
  if(iaiWindMesh)Destroy(iaiWindMesh);
  if(iaiWindMaterial)Destroy(iaiWindMaterial);
  if(iaiLightMesh)Destroy(iaiLightMesh);
  if(iaiLightMaterial)Destroy(iaiLightMaterial);
  foreach(var e in iaiEchoes)if(e!=null){Destroy(e.mesh);Destroy(e.mat);}
 }
 void IaiGhost(int slot){
  if(QuietIai||!(playerSkin is SkinnedMeshRenderer source))return;
  var echo=iaiEchoes[slot];
  if(echo==null){
   var n=Form.Node("WPN017 · fading pose",transform,V.zero);
   echo=iaiEchoes[slot]=new IaiEcho{mesh=new Mesh{name="WPN017 · Mio pose"},mat=new Material(iaiLightMaterial)};
   n.gameObject.AddComponent<MeshFilter>().sharedMesh=echo.mesh;
   echo.skin=n.gameObject.AddComponent<MeshRenderer>();
   echo.skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;echo.skin.receiveShadows=false;
   var surfaces=new Material[source.sharedMesh.subMeshCount];
   for(int i=0;i<surfaces.Length;i++)surfaces[i]=echo.mat;
   echo.skin.sharedMaterials=surfaces;
  }
  source.BakeMesh(echo.mesh);
  echo.skin.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
  echo.skin.transform.localScale=source.transform.lossyScale;
  echo.remaining=.145f;echo.skin.enabled=true;
 }
 void IaiLine(V a,V b,bool heavy,float age){
  iaiLines[iaiLineIndex++%iaiLines.Length]=new IaiStroke{
   a=a,b=b,age=age,final=heavy,life=heavy?.31f:.206f
  };
 }
 // A screen-facing strip with independent endpoint radii and energy.
 void IaiBeam(V a,V b,float radiusA,float radiusB,Color tint,float alphaA,float alphaB,float core){
  V path=b-a;
  if(path.sqrMagnitude<.000001f)return;
  V width=V.Cross(path,cam.transform.position-(a+b)*.5f).normalized;
  if(width.sqrMagnitude<.01f)width=cam.transform.right;
  IaiStrip(a,b,width*radiusA,width*radiusB,tint,alphaA,alphaB,core);
 }
 // Curved strands share the same cross-section at every joint, so the
 // outside of a fast turn doesn't split into a fan of separate quads.
 void IaiStrip(V a,V b,V widthA,V widthB,Color tint,float alphaA,float alphaB,float core){
  int id=iaiVertices.Count;
  void Pair(V p,V width,float alpha){
   var c=tint;c.a=Clamp01(alpha*(ReducedWeaponFx?.43f:1));
   iaiVertices.Add(p-width);iaiVertices.Add(p+width);
   iaiColours.Add(c);iaiColours.Add(c);
   iaiUV.Add(new Vector2(-1,core));iaiUV.Add(new Vector2(1,core));
  }
  Pair(a,widthA,alphaA);Pair(b,widthB,alphaB);
  iaiIndices.Add(id);iaiIndices.Add(id+1);iaiIndices.Add(id+2);
  iaiIndices.Add(id+2);iaiIndices.Add(id+1);iaiIndices.Add(id+3);
 }
 void PaintIaiStroke(IaiStroke s){
  // Delay the crest along the cut. The sharp core dies first, leaving a
  // spreading translucent film and a fine displaced silver thread.
  float width=s.final?2.15f:1.3f;
  V perp=V.Cross((s.b-s.a).normalized,cam.transform.forward).normalized;
  V a=s.a;float prev=0,old=0;
  for(int j=1;j<=16;j++){
   float u=j/16f;
   float age=(s.age-u*.028f)/s.life;
   float fade=age<0?.48f:Pow(Clamp01(1-age),1.65f);
   float power=fade*Min(1,Sin(u*PI)*3);
   float open=IaiEase(0,.41f,age);
   V b=V.Lerp(s.a,s.b,u);
   IaiBeam(a,b,width*(.059f+.052f*old),width*(.059f+.052f*open),iaiPearl,prev*1.26f,power*1.26f,.76f);
   IaiBeam(a,b,width*(.137f+.18f*old),width*(.137f+.18f*open),iaiRose,prev*.72f,power*.72f,0);
   if(!QuietIai&&open>.01f){
    V offset=perp*(.067f*width);
    IaiBeam(a+offset*old,b+offset*open,.014f,.014f,s.final?iaiSilver:iaiPearl,prev*.72f,power*.72f,.15f);
   }
   prev=power;old=open;a=b;
  }
 }
 void PaintIaiEdge(){
  if(act!=Act.Iai||iaiMove==IaiMove.Flash&&iaiFinish<IaiFinal)return;
  float stroke=current.t-iaiContact;
  if(iaiMove==IaiMove.Flash){
   stroke=current.t-iaiBeats[iaiSwings[IaiSwing(current.t)]];
  }
  float energy=IaiEase(-.065f,-.015f,stroke)*(1-IaiEase(.023f,.128f,stroke));
  if(energy<=0)return;
  V a=edgeNow.Guard,b=edgeNow.tip;
  IaiBeam(a,b,.033f,.071f,iaiPearl,energy*.36f,energy,.82f);
  IaiBeam(a,b,.075f,.165f,iaiRose,energy*.22f,energy*.65f,0);
 }
 void PaintIaiCharge(float q){
  V hilt=iaiSteel.TransformPoint(V.forward*IaiGuard);
  float t=current.t;
  int count=QuietIai?8:26;
  for(int i=0;i<count;i++){
   float phase=Repeat(i*.618034f+t*(1.17f+.04f*(i%5)),1);
   float turn=i*2.4f+phase*2.55f;
   V radial=hero.right*Cos(turn)+V.up*Sin(turn);
   V route=radial+hero.forward*(.51f*Sin(1.6f*i));
   float r=(1-phase)*(1-phase)*(.27f+.48f*q);
   V p=hilt+route*r;
   float alpha=Sin(phase*PI)*(.32f+.62f*q);
   IaiBeam(p,p+route*(.013f+.057f*r),.015f,.002f,i%4==0?iaiSilver:iaiPearl,alpha,.04f,0);
  }
  IaiBeam(hilt-hero.right*.081f,hilt+hero.right*.081f,.072f,.072f,iaiRose,.17f+.55f*q,.17f+.55f*q,0);
  if(QuietIai)return;
  float glow=IaiEase(.16f,.89f,q);
  if(glow<=0)return;
  for(int i=0;i<3;i++){
   V a=hilt;
   float phase=Repeat(i/3f+t*1.7f,1);
   for(int j=1;j<=6;j++){
    float u=j/6f,angle=2*PI*phase+u*1.6f;
    V radial=hero.right*Cos(angle)+V.up*Sin(angle);
    V b=hilt+radial*(u*(.24f+.34f*q))+hero.forward*(.12f*Sin(j*7.1f+t*38)*u);
    float alpha=glow*(1-u*.81f);
    IaiBeam(a,b,.028f,.013f,i==1?iaiSilver:iaiPearl,alpha,alpha*.8f,.32f);
    IaiBeam(a,b,.073f,.045f,iaiRose,alpha*.7f,alpha*.48f,0);
    a=b;
   }
  }
 }
 void AdvanceIaiLight(float dt){
  iaiDelta+=dt;
  iaiDrawWave.fade=Max(0,iaiDrawWave.fade-dt);iaiFullWave.fade=Max(0,iaiFullWave.fade-dt);
  for(int i=0;i<iaiSparks.Length;i++){
   ref var spark=ref iaiSparks[i];
   if(spark.age<spark.life)spark.age+=dt;
  }
  for(int i=0;i<iaiLines.Length;i++){
   ref var s=ref iaiLines[i];
   if(s.life>0){s.age+=dt;if(s.age>s.life+.028f)s.life=0;}
  }
  foreach(var e in iaiEchoes){
   if(e==null||e.remaining<=0)continue;
   e.remaining=Max(0,e.remaining-dt);
   e.skin.enabled=e.remaining>0;
   e.mat.SetFloat("_Ghost",.175f*Pow(e.remaining/.145f,2));
  }
 }
 void PaintIaiLight(){
  if(!iaiLightRenderer||!cam)return;
  iaiVertices.Clear();iaiColours.Clear();iaiIndices.Clear();iaiUV.Clear();
  if(BareIai){
   ClearIaiLight();SetIaiLight(V.zero,0,0);Shader.SetGlobalVector(iaiDuelId,Vector4.zero);return;
  }
  PaintIaiWind();
  if(UsingHammer)PaintHammerLight();
  if(UsingWheel)PaintWheelLight();
  if(UsingSpear)PaintSpear();
  if(UsingPhoton)PaintPhoton();
  foreach(var s in iaiLines)if(s.life>0)PaintIaiStroke(s);
  if(UsingIai){PaintIaiCrests();PaintIaiEdge();PaintIaiSparks();PaintIaiRush();PaintIaiLighting();}
  if(IaiCharge>0)PaintIaiCharge(IaiCharge);
  iaiLightActive=iaiVertices.Count>0;
  iaiLightRenderer.enabled=iaiLightActive;
  if(!iaiLightActive)return;
  iaiLightMesh.Clear();
  iaiLightMesh.SetVertices(iaiVertices);iaiLightMesh.SetColors(iaiColours);iaiLightMesh.SetUVs(0,iaiUV);
  iaiLightMesh.SetTriangles(iaiIndices,0,true);
 }
}
