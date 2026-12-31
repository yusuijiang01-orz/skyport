using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 Mesh iaiCrestMesh;
 MeshRenderer iaiCrestRenderer;
 Material iaiCrestMaterial;
 // Two trajectories, four depth bands. All positions come from accepted
 // collision samples, including the inside of a partially blocked arc.
 readonly List<V> iaiCrestVertices=new List<V>(210);
 readonly List<Vector2> iaiCrestUV=new List<Vector2>(210);
 readonly List<Color32> iaiCrestColors=new List<Color32>(210);
 readonly List<int> iaiCrestIndices=new List<int>(960);
 void BuildIaiCrests(){
  var root=Form.Node("WPN017 · moonlight",transform,V.zero);
  root.SetPositionAndRotation(V.zero,Quaternion.identity);
  iaiCrestMesh=new Mesh{name="WPN017 · travelling edges"};iaiCrestMesh.MarkDynamic();
  root.gameObject.AddComponent<MeshFilter>().sharedMesh=iaiCrestMesh;
  iaiCrestRenderer=root.gameObject.AddComponent<MeshRenderer>();
  iaiCrestMaterial=new Material(Resources.Load<Shader>("IaiCrest"));
  iaiCrestRenderer.sharedMaterial=iaiCrestMaterial;
  iaiCrestRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  iaiCrestRenderer.receiveShadows=false;iaiCrestRenderer.enabled=false;
 }
 void ReleaseIaiCrests(){
  if(iaiCrestMesh)Destroy(iaiCrestMesh);
  if(iaiCrestMaterial)Destroy(iaiCrestMaterial);
 }
 void PaintIaiCrests(){
  if(!iaiCrestRenderer)return;
  iaiCrestVertices.Clear();iaiCrestUV.Clear();iaiCrestColors.Clear();iaiCrestIndices.Clear();
  PaintIaiMoon(iaiDrawWave);PaintIaiMoon(iaiFullWave);PaintIaiSweep();PaintIaiStorm();
  iaiCrestRenderer.enabled=iaiCrestIndices.Count!=0;
  if(!iaiCrestRenderer.enabled)return;
  iaiCrestMesh.Clear();
  iaiCrestMesh.SetVertices(iaiCrestVertices);iaiCrestMesh.SetColors(iaiCrestColors);
  iaiCrestMesh.SetUVs(0,iaiCrestUV);iaiCrestMesh.SetTriangles(iaiCrestIndices,0,true);
 }
 void PaintIaiMoon(IaiWave w){
  if(!w.live&&w.fade<=0)return;
  float fade=w.live?1:Clamp01(w.fade/w.FadeTime);
  float reach=w.full?1.32f:1;
  Color32 tint=new Color(1,1,1,fade*(QuietIai?.56f:.95f));
  V old=V.zero;
  float prev=0;
  for(int i=w.first;i<=w.last;i++){
   float side=(i-MoonMiddle)/(float)MoonMiddle;
   float width=Sqrt(Clamp01(1-side*side));
   V a=w.front[i];
   for(int j=0;j<=4;j++){
    float depth=j*.25f;
    V back=w.Trail(i,2*j);
    V p=V.Lerp(a,back,width);
    // Narrow horns and a lifting back edge keep the film visible edge-on.
    p.y+=width*depth*reach*.115f;
    int id=iaiCrestVertices.Count;
    iaiCrestVertices.Add(p);iaiCrestUV.Add(new Vector2(depth,side));iaiCrestColors.Add(tint);
    if(i==w.first||j==0)continue;
    iaiCrestIndices.Add(id-6);iaiCrestIndices.Add(id-5);iaiCrestIndices.Add(id-1);
    iaiCrestIndices.Add(id-1);iaiCrestIndices.Add(id-5);iaiCrestIndices.Add(id);
   }
   if(i>w.first){
    IaiBeam(old,a,.097f*prev*reach,.097f*width*reach,iaiPearl,prev*fade,width*fade,.78f);
    IaiBeam(old,a,.217f*prev*reach,.217f*width*reach,iaiRose,.64f*prev*fade,.64f*width*fade,0);
    if(!QuietIai&&i%2==0){
     V d=a-w.Trail(i,3);
     IaiBeam(a,a-d*(.6f+.35f*Cos(i*3.73f+w.age*29)),.016f,.003f,iaiSilver,.84f*width*fade,0,.34f);
    }
   }
   old=a;prev=width;
  }
 }

 struct IaiSpark {
  public V point,axis;
  public float age,life,size;
  public bool seat;
 }
 readonly IaiSpark[] iaiSparks=new IaiSpark[12];
 int iaiSparkIndex;
 void IaiGlint(V at,bool seat){
  iaiSparks[iaiSparkIndex]=new IaiSpark{point=at,axis=hero.right,life=seat?.139f:.095f,size=seat?.095f:.14f,seat=true};
  iaiSparkIndex=(iaiSparkIndex+1)%iaiSparks.Length;
 }
 void IaiBurstAt(V point,V forward,bool heavy){
  iaiImpactPoint=point;
  iaiSparks[iaiSparkIndex]=new IaiSpark{point=point,axis=V.Cross(V.up,forward),life=heavy?.224f:.17f,size=heavy?.395f:.275f};
  iaiSparkIndex=(iaiSparkIndex+1)%iaiSparks.Length;
 }
 void PaintIaiSparks(){
  foreach(var s in iaiSparks){
   if(s.life<=0||s.age>=s.life)continue;
   float u=s.age/s.life,alpha=(1-u)*(1-u);
   V p=s.point;
   V axis=(s.axis+V.up*.38f).normalized;
   float r=s.size*(.72f+.5f*Sin(PI*u));
   IaiBeam(p-axis*r,p+axis*r,.049f,.049f,iaiSilver,alpha,alpha,.65f);
   IaiBeam(p-V.up*r*.52f,p+V.up*r*.52f,.038f,.038f,iaiSilver,alpha,alpha,.31f);
   if(QuietIai||s.seat)continue;
   // Each splinter is born at the steel / capsule intersection. During
   // hit stop its short initial fan is held along with the blade.
   for(int k=0;k<(s.size>.3f?13:8);k++){
    float a=k*2.39996f;
    V v=s.axis*Cos(a)+V.up*Sin(a)+V.Cross(s.axis,V.up)*(.43f*Cos(a*3));
    float len=r*(.54f+.98f*Abs(Sin(k*4.2f))+1.46f*u);
    IaiBeam(p+v*(len*u),p+v*len,.043f*(1-u),.002f,k%4==2?iaiSilver:iaiPearl,alpha,.05f,.48f);
   }
  }
 }
}
