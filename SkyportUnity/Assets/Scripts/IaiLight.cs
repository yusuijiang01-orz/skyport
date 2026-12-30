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
  if(iaiLightRenderer)iaiLightRenderer.enabled=false;
  foreach(var e in iaiEchoes)if(e!=null){e.skin.enabled=false;e.remaining=0;}
  System.Array.Clear(iaiLines,0,iaiLines.Length);
  iaiLightActive=false;moonFade=0;
 }
 void ReleaseIaiLight(){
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
   a=a,b=b,age=age,final=heavy,life=heavy?.294f:.178f
  };
 }
 // A screen-facing strip with independent endpoint radii and energy.
 void IaiBeam(V a,V b,float radiusA,float radiusB,Color tint,float alphaA,float alphaB,float core){
  V path=b-a;
  if(path.sqrMagnitude<.000001f)return;
  V width=V.Cross(path,cam.transform.position-(a+b)*.5f).normalized;
  if(width.sqrMagnitude<.01f)width=cam.transform.right;
  int id=iaiVertices.Count;
  void Pair(V p,float radius,float alpha){
   var c=tint;c.a=Clamp01(alpha*(ReducedWeaponFx?.43f:1));
   iaiVertices.Add(p-width*radius);iaiVertices.Add(p+width*radius);
   iaiColours.Add(c);iaiColours.Add(c);
   iaiUV.Add(new Vector2(-1,core));iaiUV.Add(new Vector2(1,core));
  }
  Pair(a,radiusA,alphaA);Pair(b,radiusB,alphaB);
  iaiIndices.Add(id);iaiIndices.Add(id+1);iaiIndices.Add(id+2);
  iaiIndices.Add(id+2);iaiIndices.Add(id+1);iaiIndices.Add(id+3);
 }
 void PaintIaiStroke(IaiStroke s){
  // Delay the crest along the cut. The sharp core dies first, leaving a
  // spreading translucent film and a fine displaced silver thread.
  float width=s.final?1.65f:1;
  V perp=V.Cross((s.b-s.a).normalized,cam.transform.forward).normalized;
  V a=s.a;float prev=0,old=0;
  for(int j=1;j<=16;j++){
   float u=j/16f;
   float age=(s.age-u*.028f)/s.life;
   float fade=age<0?.48f:Pow(Clamp01(1-age),1.65f);
   float power=fade*Min(1,Sin(u*PI)*3);
   float open=IaiEase(0,.41f,age);
   V b=V.Lerp(s.a,s.b,u);
   IaiBeam(a,b,width*(.020f+.072f*old),width*(.020f+.072f*open),iaiSilver,prev*1.26f,power*1.26f,1);
   IaiBeam(a,b,width*(.055f+.23f*old),width*(.055f+.23f*open),iaiBlue,prev*.38f,power*.38f,0);
   if(!QuietIai&&open>.01f){
    V offset=perp*(.067f*width);
    IaiBeam(a+offset*old,b+offset*open,.009f,.009f,iaiSilver,prev*.47f,power*.47f,.15f);
   }
   prev=power;old=open;a=b;
  }
 }
 void PaintIaiMoon(){
  float power=iaiMoonLive?1:Clamp01(moonFade/.115f);
  for(int i=moonLeft;i<moonRightEnd;i++){
   float start=Sin(PI*i/MoonSteps),end=Sin(PI*(i+1)/MoonSteps);
   V a=moonFront[i],b=moonFront[i+1];
   float left=power*Sqrt(Max(0,start)),right=power*Sqrt(Max(0,end));
   IaiBeam(a,b,.047f*start,.047f*end,iaiSilver,left,right,1);
   IaiBeam(a,b,.18f*start,.18f*end,iaiBlue,left*.55f,right*.55f,0);
   // Tail recedes along flight, with the narrow tips leading the fade.
   float back=Min(.32f,moonDistance*.21f);
   for(int j=1;j<4;j++){
    V offset=-moonForward*(back*j/3);
    float k=.51f-j*.115f;
    IaiBeam(a+offset*start,b+offset*end,.083f*start,.083f*end,iaiBlue,left*k,right*k,.12f);
   }
  }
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
   IaiBeam(p,p+route*(.013f+.057f*r),.015f,.002f,iaiSilver,alpha,.04f,0);
  }
  IaiBeam(hilt-hero.right*.081f,hilt+hero.right*.081f,.072f,.072f,iaiBlue,.17f+.55f*q,.17f+.55f*q,0);
 }
 void AdvanceIaiLight(float dt){
  iaiDelta+=dt;moonFade=Max(0,moonFade-dt);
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
  if(UsingHammer)PaintHammerLight();
  if(UsingWheel)PaintWheelLight();
  foreach(var s in iaiLines)if(s.life>0)PaintIaiStroke(s);
  if(iaiMoonLive||moonFade>0)PaintIaiMoon();
  if(IaiCharge>0)PaintIaiCharge(IaiCharge);
  iaiLightActive=iaiVertices.Count>0;
  iaiLightRenderer.enabled=iaiLightActive;
  if(!iaiLightActive)return;
  iaiLightMesh.Clear();
  iaiLightMesh.SetVertices(iaiVertices);iaiLightMesh.SetColors(iaiColours);iaiLightMesh.SetUVs(0,iaiUV);
  iaiLightMesh.SetTriangles(iaiIndices,0,true);
 }
}
