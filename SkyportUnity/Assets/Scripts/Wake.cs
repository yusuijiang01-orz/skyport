using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Pass{
 // Ribbons use the real blade's world-space path, including turns and root motion.
 const int samples=14,segments=4,rows=(samples-1)*segments+1;
 readonly V[] history=new V[2*samples],strip=new V[2*rows];
 readonly float[] age=new float[samples];
 readonly Vector2[] opacity=new Vector2[2*rows];
 Mesh wake;MeshRenderer glint;int points;
 void SetupWake(){
  var n=Form.Node("Sword wake",transform,V.zero);
  wake=new Mesh{name="Sword wake"};wake.MarkDynamic();
  var tris=new int[6*(rows-1)];
  for(int j=0;j<rows-1;j++){
   int t=j*6,u=j*2;
   tris[t]=u;tris[t+1]=u+1;tris[t+2]=u+2;
   tris[t+3]=u+2;tris[t+4]=u+1;tris[t+5]=u+3;
  }
  wake.vertices=strip;wake.triangles=tris;
  n.gameObject.AddComponent<MeshFilter>().sharedMesh=wake;
  glint=n.gameObject.AddComponent<MeshRenderer>();
  glint.sharedMaterial=new Material(Resources.Load<Shader>("Wake"));
  glint.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  glint.enabled=false;
 }
 void Wake(float dt){
  float t=current.t;
  bool combo=act==Act.Combo,air=act==Act.AirStrike;
  float at=combo?(t<.46f?FirstCut:t<1.07f?BackCut:LastCut):
   air?(t<.221f?AirStrikeContact:airReturn?TideSkillRules.AirRelease:ReverseAir):0;
  bool heavy=combo&&at==LastCut;
  bool slash=(combo||air&&(t<.221f||airFollow||airReturn))&&Abs(t-at)<(heavy?.118f:air?.075f:.092f)
   ||act==Act.TideSkill&&t>=.318f&&t<=.535f
   ||act==Act.GaleSkill&&!undertow&&t>=.177f&&t<=.418f
   ||act==Act.Iai&&IaiWakeActive;
  for(int i=0;i<points;i++)age[i]+=dt;
  while(points>0&&age[points-1]>.115f)points--;
  if(slash){
   // Don't connect the start of a return stroke to a fading old strip.
   if(points>0&&(age[0]>.048f||V.Distance(history[0],edgeNow.Guard)>.85f))points=0;
   glint.sharedMaterial.SetFloat("_Wind",act==Act.GaleSkill?1:heavy?.63f:air?.20f:0);
   points=Min(samples,points+1);
   for(int i=points-1;i>0;i--){
    age[i]=age[i-1];history[2*i]=history[2*i-2];history[2*i+1]=history[2*i-1];
   }
   age[0]=0;history[0]=edgeNow.Guard;history[1]=edgeNow.tip;
  }
  glint.enabled=points>1;
  if(!glint.enabled)return;
  V Curve(int i,int side,float u){
   V AtIndex(int k)=>history[Clamp(k,0,points-1)*2+side];
   V a=AtIndex(i-1),b=AtIndex(i),c=AtIndex(i+1),d=AtIndex(i+2);
   return b+.5f*u*(c-a+u*(2*a-5*b+4*c-d+u*(-a+3*b-3*c+d)));
  }
  for(int i=0;i<rows;i++){
   int j=Min(i/segments,points-2);
   float u=Clamp01((float)i/segments-j);
   V root=Curve(j,0,u),tip=Curve(j,1,u);
   float span=Lerp((history[2*j+1]-history[2*j]).magnitude,(history[2*j+3]-history[2*j+2]).magnitude,u);
   strip[i*2]=root;strip[i*2+1]=root+(tip-root).normalized*span;
   float alpha=Clamp01(1-Lerp(age[j],age[j+1],u)/.115f)*SmoothStep(0,1,points-1-j-u);
   opacity[i*2]=new Vector2(alpha,0);opacity[i*2+1]=new Vector2(alpha,1);
  }
  wake.vertices=strip;wake.uv=opacity;wake.RecalculateBounds();
 }
}
