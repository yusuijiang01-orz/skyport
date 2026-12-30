using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 Mesh hammerDustMesh;
 MeshRenderer hammerDustRenderer;
 Material hammerDustMaterial;
 readonly List<V> hammerDustPos=new List<V>(900);
 readonly List<Color32> hammerDustTint=new List<Color32>(900);
 readonly List<Vector2> hammerDustUV=new List<Vector2>(900);
 readonly List<int> hammerDustIndices=new List<int>(1350);
 void BuildHammerDebris(){
  if(hammerDustRenderer)return;
  Transform root=Form.Node("WPN021 · chips and dust",transform,V.zero);
  root.SetPositionAndRotation(V.zero,Quaternion.identity);
  hammerDustMesh=new Mesh{name="WPN021 · impact debris"};hammerDustMesh.MarkDynamic();
  root.gameObject.AddComponent<MeshFilter>().sharedMesh=hammerDustMesh;
  hammerDustRenderer=root.gameObject.AddComponent<MeshRenderer>();
  hammerDustMaterial=new Material(Resources.Load<Shader>("HammerDust"));
  hammerDustRenderer.sharedMaterial=hammerDustMaterial;
  hammerDustRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  hammerDustRenderer.receiveShadows=false;hammerDustRenderer.enabled=false;
 }
 void ReleaseHammerDebris(){
  if(hammerDustMesh)Destroy(hammerDustMesh);
  if(hammerDustMaterial)Destroy(hammerDustMaterial);
 }
 void ClearHammerDust(){
  hammerDustPos.Clear();hammerDustTint.Clear();hammerDustUV.Clear();hammerDustIndices.Clear();
 }
 void HammerQuad(V a,V b,V c,V d,Color color,bool soft=false){
  int i=hammerDustPos.Count;
  hammerDustPos.Add(a);hammerDustPos.Add(b);hammerDustPos.Add(c);hammerDustPos.Add(d);
  float s=soft?1f:0;
  hammerDustUV.Add(new Vector2(-s,-s));hammerDustUV.Add(new Vector2(-s,s));
  hammerDustUV.Add(new Vector2(s,s));hammerDustUV.Add(new Vector2(s,-s));
  for(int j=0;j<4;j++)hammerDustTint.Add(color);
  hammerDustIndices.Add(i);hammerDustIndices.Add(i+1);hammerDustIndices.Add(i+2);
  hammerDustIndices.Add(i+2);hammerDustIndices.Add(i+3);hammerDustIndices.Add(i);
 }
 void UploadHammerDust(){
  hammerDustRenderer.enabled=hammerDustPos.Count>0;
  if(!hammerDustRenderer.enabled)return;
  hammerDustMesh.Clear();hammerDustMesh.SetVertices(hammerDustPos);
  hammerDustMesh.SetColors(hammerDustTint);hammerDustMesh.SetUVs(0,hammerDustUV);
  hammerDustMesh.SetTriangles(hammerDustIndices,0,true);
 }
 void HammerEjecta(HammerBurst fx){
  float age=fx.age;
  int count=ReducedWeaponFx?8:18;
  for(int i=0;i<count;i++){
   int lane=i*23%HammerRays;
   V dir=HammerRadial(lane*2*PI/HammerRays);
   float speed=1.52f+1.89f*Repeat(i*.618f,1),up=1.67f+.41f*(i%5);
   float dist=Min(fx.limits[lane],.092f+age*speed);
   V pos=fx.origin+dir*dist;
   float ground=HammerFloor(pos);
   pos.y+=up*age-4.905f*age*age;
   if(pos.y>ground+.01f&&dist<fx.limits[lane]&&age<.78f){
    float size=(.023f+.009f*(i%4))*(1-IaiEase(.39f,.78f,age));
    var q=Quaternion.Euler(151*i+age*426,i*23+age*721,i*62);
    V a=q*V.right*size,b=q*V.up*(size*.72f),c=q*V.forward*(size*1.16f);
    Color light=new Color(.55f,.57f,.62f,.94f),shade=new Color(.24f,.25f,.31f,.95f);
    V n=pos-a-b-c,s=pos+a-b-c,e=pos+a-b+c,w=pos-a-b+c;
    V u=pos-a*.54f+b-c*.62f,v=pos+a*.9f+b-c*.6f,r=pos+a*.56f+b+c*.74f,h=pos-a*.64f+b+c;
    HammerQuad(n,u,v,s,shade);HammerQuad(s,v,r,e,light);
    HammerQuad(w,e,r,h,shade);HammerQuad(n,w,h,u,light);
    HammerQuad(u,h,r,v,light);HammerQuad(n,s,e,w,shade);
   }
   float f=Clamp01((age-i%3*.017f)/.88f);
   if(f<=0||f>=1)continue;
   float distance=(1-(1-f)*(1-f))*speed*.57f;
   if(distance+.14f>fx.limits[lane])continue;
   V p=HammerSurface(fx.origin+dir*distance,.08f+f*.29f);
   V x=cam.transform.right*(.18f+f*.46f),y=cam.transform.up*(.09f+f*.29f);
   float opacity=IaiEase(0,.16f,f)*(1-f)*(ReducedWeaponFx?.13f:.26f);
   Color dust=fx.cave?new Color(.54f,.61f,.7f,opacity):new Color(.72f,.63f,.50f,opacity);
   HammerQuad(p-x-y,p-x+y,p+x+y,p+x-y,dust,true);
  }
 }
}
