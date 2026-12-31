using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Screen-space effects do not require a second scene render or a
 // framebuffer copy on mobile. The quad only exists during a rush.
 MeshRenderer iaiWind;
 Material iaiWindMaterial;
 Mesh iaiWindMesh;
 static readonly int iaiPulseId=Shader.PropertyToID("_Pulse");
 static readonly Color iaiFire=new Color(1,.19f,.037f);
 static readonly Color iaiPlasma=new Color(.31f,.39f,1);
 struct StormHit {
  public V point,side,up;
  public float seconds,radius,angle;
  public int seed;
  public bool final;
 }
 StormHit iaiStorm;
 float iaiRushTime;
 void CreateIaiWind(){
  var n=Form.Node("WPN017 · wind",transform,V.zero);
  iaiWindMesh=new Mesh{name="WPN017 · edge veil"};
  iaiWindMesh.vertices=new[]{new V(-1,-1,0),new V(1,-1,0),new V(1,1,0),new V(-1,1,0)};
  iaiWindMesh.triangles=new[]{0,1,2,0,2,3};
  n.gameObject.AddComponent<MeshFilter>().sharedMesh=iaiWindMesh;
  iaiWind=n.gameObject.AddComponent<MeshRenderer>();
  iaiWindMaterial=new Material(Resources.Load<Shader>("IaiWind"));
  iaiWind.sharedMaterial=iaiWindMaterial;
  iaiWind.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  iaiWind.receiveShadows=false;
  iaiWind.allowOcclusionWhenDynamic=false;
 }
 void ClearIaiStorm(){
  iaiStorm=default;iaiRushTime=1;
  if(iaiWind)iaiWind.enabled=false;
 }
 void PaintIaiWind(){
  bool cross=iaiMove==IaiMove.Draw&&iaiBlinkAt>=0&&iaiRushTime<.19f;
  if(!UsingIai||QuietIai||page!=0||inspect||act!=Act.Iai||(!cross&&iaiMove!=IaiMove.Flash)){
   if(iaiWind)iaiWind.enabled=false;
   return;
  }
  float t=current.t;
  float release=cross?.68f*(1-IaiEase(.064f,.19f,iaiRushTime)):1-IaiEase(.034f,.34f,t-iaiFinish);
  float rush=(1-IaiEase(.033f,.19f,iaiRushTime))*release;
  if(release<=0){if(iaiWind)iaiWind.enabled=false;return;}
  if(!iaiWind)CreateIaiWind();
  iaiWind.enabled=true;
  iaiWind.transform.position=cam.transform.position+cam.transform.forward*(cam.nearClipPlane+1);
  float strike=iaiStorm.seconds>0?Clamp01(1-iaiStorm.seconds/.17f):0;
  float dusk=release*(.72f+.25f*rush+.1f*strike);
  iaiWindMaterial.SetVector(iaiPulseId,new Vector4(dusk,rush,iaiRushTime,strike));
 }
 void StartIaiStorm(V point,float angle,int beat,bool lethal){
  if(QuietIai)return;
  Transform eye=cam.transform;
  float distance=Max(2,V.Dot(point-eye.position,eye.forward));
  // One half-screen at the contact plane. Scale for the zoomed-in mine
  // and the wider overworld without enlarging the collision volume.
  float radius=Clamp(distance*Tan(cam.fieldOfView*.5f*Deg2Rad),1.6f,4.8f);
  iaiStorm=new StormHit{point=point,up=eye.up,side=eye.right,
   radius=radius,seed=beat+1,angle=angle,seconds=.0001f,final=beat==12||lethal};
 }
 void PaintIaiStorm(){
  if(QuietIai||page!=0||inspect||iaiStorm.seconds<=0)return;
  var s=iaiStorm;
  float u=s.seconds/(s.final?.325f:.204f);
  if(u>=1)return;
  float fade=1-IaiEase(.14f,1,u);
  V front=V.Cross(s.side,s.up);
  V center=s.point-front*.14f;
  // The first fork travels from the top of the view to the point of
  // contact, then the same channel lights up a second time.
  float discharge=(1-IaiEase(.11f,.64f,u))+.39f*Sin(PI*IaiEase(.33f,.68f,u));
  float reach=IaiEase(0,.110f,u);
  float thickness=s.final?.084f:.053f;
  float sign=s.seed%2==0?-1:1;
  V root=center+V.up*s.radius*2.05f+s.side*(sign*.36f*s.radius);
  V last=root;
  for(int j=1;j<=26&&discharge>.002f;j++){
   float q=j/26f;
   if(q>reach+.039f)break;
   float jag=Sin(1.13f*j+7*s.seed)*.082f+Cos(3.61f*j+3*s.seed)*.046f;
   float drift=Sin(q*12+s.seed)*.12f;
   V end=V.Lerp(root,center,q)+s.side*(s.radius*(drift+jag)*Min(1,6*(1-q)));
   float size=thickness*(1+.35f*Sin(j*45.2f))*(.67f+.5f*q);
   BoltSegment(last,end,size,discharge);
   if(j%5==0||j==23){
    V branch=last;
    float side=j%2==0?1:-1;
    for(int k=1;k<=7;k++){
     float f=k/7f;
     V b=branch+s.side*(s.radius*side*(.104f+.097f*Cos(j*17+k*2.7f)))
       -V.up*(s.radius*(.10f+.09f*Sin(k*2+j*4.3f)));
     BoltSegment(branch,b,size*(.57f-.48f*f),discharge*(1-.87f*f));
     branch=b;
    }
   }
   last=end;
  }
  if(discharge>.01f){
   IaiBeam(center,root,s.radius*.49f,s.radius*.22f,iaiPlasma,.44f*discharge,.03f,0);
   IaiBeam(center,center+V.up*s.radius*1.7f,.28f,.028f,iaiSilver,.72f*discharge,0,.35f);
  }
  // A broad, bowed wave grows out of the actual cut. Its inner surface
  // shares the steel's crest shader; the razor rim and its wake taper.
  float grow=1-Pow(1-u,3);
  float span=s.radius*(s.final?1.94f:1.51f)*(.63f+.47f*grow);
  V along=s.side*Cos(s.angle)+s.up*Sin(s.angle);
  V normal=s.up*Cos(s.angle)-s.side*Sin(s.angle);
  float width=s.radius*(s.final?.50f:.31f)*(.6f+.4f*grow);
  V prev=V.zero,tail=V.zero;
  float old=0;
  for(int j=0;j<=48;j++){
   float x=j/24f-1,curve=1-x*x;
   float alpha=fade*Clamp01(curve*2.3f);
   V p=center+along*(x*span)+normal*((grow*.14f-.34f*x*x)*s.radius)+front*(.72f*x*x-.26f);
   V inner=p-normal*(width*curve);
   int id=iaiCrestVertices.Count;
   Color32 color=new Color(1,.92f,.79f,alpha*.93f);
   iaiCrestVertices.Add(p);iaiCrestVertices.Add(inner);
   iaiCrestUV.Add(new Vector2(0,x));iaiCrestUV.Add(new Vector2(1,x));
   iaiCrestColors.Add(color);iaiCrestColors.Add(color);
   V thread=p+normal*(width*(.07f+.16f*curve));
   if(j>0){
    iaiCrestIndices.Add(id-2);iaiCrestIndices.Add(id-1);iaiCrestIndices.Add(id);
    iaiCrestIndices.Add(id);iaiCrestIndices.Add(id-1);iaiCrestIndices.Add(id+1);
    IaiBeam(prev,p,width*.32f,width*.32f,iaiFire,old,alpha,0);
    IaiBeam(prev,p,width*.11f,width*.11f,iaiPearl,old,alpha,.61f);
    IaiBeam(tail,thread,.017f,.017f,iaiPearl,old*.86f,alpha*.86f,.22f);
   }
   prev=p;old=alpha;tail=thread;
  }
  for(int i=0;i<22;i++){
   float angle=i*2.40f+s.seed;
   V dir=along*Cos(angle)+normal*Sin(angle)*.72f;
   float length=s.radius*(.48f+.64f*grow)*(.9f+.56f*Sin(23*i));
   V p=center+dir*length;
   IaiBeam(p-dir*(.32f*length*(1-u)),p,.004f,.033f,i%4==0?iaiSilver:iaiFire,.06f*fade,fade,.4f);
  }
 }
 void BoltSegment(V a,V b,float width,float energy){
  V extra=(b-a).normalized*width*.28f;
  IaiBeam(a-extra,b+extra,width*5,width*5,iaiPlasma,.33f*energy,.33f*energy,0);
  IaiBeam(a-extra,b+extra,width*2,width*2,iaiSilver,.84f*energy,.84f*energy,0);
  IaiBeam(a-extra,b+extra,width,width,Color.white,energy,energy,.27f);
 }
}
