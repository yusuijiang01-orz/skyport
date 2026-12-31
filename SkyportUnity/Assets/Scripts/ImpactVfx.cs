using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 // Pooled, single dynamic mesh. No GameObjects, materials, or arrays are
 // allocated on attack events. Spark motion follows the actual blade path.
 const int ImpactCapacity=64;
 struct ImpactSpark {
  public V point,velocity;public float age,life,size;public Color color;
 }
 readonly ImpactSpark[] impactSparks=new ImpactSpark[ImpactCapacity];
 readonly V[] impactVertices=new V[ImpactCapacity*4];
 readonly Color32[] impactColors=new Color32[ImpactCapacity*4];
 int impactCursor,impactSequence;
 Transform impactRoot;
 Mesh impactMesh;Material impactMaterial;MeshRenderer impactRenderer;
 void SetupImpactVfx(){
  var shader=Resources.Load<Shader>("ImpactSpark");
  if(shader==null||!shader.isSupported)return;
  impactRoot=Node("Contact sparks",transform,V.zero);impactRoot.position=V.zero;impactRoot.rotation=Quaternion.identity;
  impactMesh=new Mesh{name="Pooled impact sparks"};impactMesh.MarkDynamic();
  var tris=new int[ImpactCapacity*6];
  for(int i=0;i<ImpactCapacity;i++){int u=i*4,t=i*6;tris[t]=u;tris[t+1]=u+1;tris[t+2]=u+2;tris[t+3]=u;tris[t+4]=u+2;tris[t+5]=u+3;}
  impactMesh.vertices=impactVertices;impactMesh.colors32=impactColors;impactMesh.triangles=tris;
  impactRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=impactMesh;
  impactRenderer=impactRoot.gameObject.AddComponent<MeshRenderer>();impactMaterial=new Material(shader);impactRenderer.sharedMaterial=impactMaterial;
  impactRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;impactRenderer.receiveShadows=false;impactRenderer.enabled=false;
 }
 static float ImpactRandom(ref uint state){state=unchecked(state*1664525+1013904223);return (state>>8)*(1f/16777216f);}
 void EmitImpact(Mob m,int stage,bool armor,V? contactOverride=null,bool tide=false){
  if(BareIai||BareSpear||impactMesh==null||blade==null)return;
  // Closest point on the real sampled sword blade to the target's torso.
  V anchor=m.obj.position+V.up*(m.bossRig!=null?1.02f:m.kind==1?.32f:.70f);
  V a=blade.TransformPoint(V.forward*.14f),b=blade.TransformPoint(V.forward*1.04f),line=b-a;
  V contact=contactOverride??(a+line*Clamp01(V.Dot(anchor-a,line)/Max(.001f,line.sqrMagnitude)));
  V forward=Flat(m.obj.position-hero.position).normalized;if(forward.sqrMagnitude<.01f)forward=hero.forward;
  V right=V.Cross(V.up,forward);
  int amount=ImpactProfiles.Count(stage,armor);float lifetime=ImpactProfiles.Lifetime(stage,armor),spread=ImpactProfiles.Spread(stage,armor);
  if(ReducedWeaponFx)amount=Max(2,amount/4);
  V sweep=UsingSpear?spearAxis:UsingPhoton?photonAxis:tide?tideDirection:edgeNow.tip-edgeBefore.tip;
  V tangent=sweep.sqrMagnitude>.0001f?sweep.normalized:forward;
  uint seed=unchecked((uint)(++impactSequence*747796405+swingId*2891336453L));
  for(int i=0;i<amount;i++){
   float u=ImpactRandom(ref seed),v=ImpactRandom(ref seed),w=ImpactRandom(ref seed);
   V scatter=right*((u-.5f)*1.45f)+V.up*(.18f+v*.92f)+forward*(.15f+w*.45f);
   V direction=(scatter+tangent*(i%4==0?-.63f:1.18f)).normalized;
   Color color=armor?(i%3==0?Hex(0xe9ffff):Hex(0x75dcec)):tide?(i%3==0?Hex(0xecffff):Hex(0x55e5fa)):stage==3?(i%3==0?Color.white:Hex(0xffc065)):(i%3==0?Color.white:Hex(0xffe5a5));
   impactSparks[impactCursor]=new ImpactSpark{point=contact,velocity=direction*(spread*(.7f+w*.7f)),age=0,life=lifetime*(.7f+v*.5f),size=stage==3?.018f:.012f,color=color};
   impactCursor=(impactCursor+1)%ImpactCapacity;
  }
  if(!OpeningDraw)kick=Max(kick,ImpactProfiles.CameraKick(stage,armor)*.4f);
 }
 void TickImpactVfx(float dt){
  if(impactMesh==null||cam==null)return;
  TickSkillSpectacleHits(dt);
  bool visible=false;V min=new V(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity),max=-min;
  V view=cam.transform.forward;
  for(int i=0;i<ImpactCapacity;i++){
   var spark=impactSparks[i];int k=i*4;
   if(spark.life<=0||spark.age>=spark.life){
    for(int j=0;j<4;j++){impactColors[k+j]=new Color32(0,0,0,0);impactVertices[k+j]=V.zero;}
    continue;
   }
   spark.age+=dt;spark.point+=spark.velocity*dt;spark.velocity+=V.down*(8.5f*dt);impactSparks[i]=spark;
   float f=Clamp01(1-spark.age/spark.life),length=(.07f+.13f*Clamp01(spark.velocity.magnitude/5))*f;
   V along=spark.velocity-view*V.Dot(spark.velocity,view);if(along.sqrMagnitude<.001f)along=cam.transform.up;
   along=along.normalized*length;V side=V.Cross(view,along).normalized*(spark.size*f);
   V center=impactRoot.InverseTransformPoint(spark.point);
   // Narrow tapered streak with a transparent trailing edge, instead of
   // a solid rectangular burst hiding the target silhouette.
   impactVertices[k]=center-along-side*.28f;impactVertices[k+1]=center-along+side*.28f;impactVertices[k+2]=center+along*.55f+side;impactVertices[k+3]=center+along*.55f-side;
   Color tail=spark.color;tail.a=f*f*.08f;Color tip=spark.color;tip.a=f*f*.72f;
   impactColors[k]=tail;impactColors[k+1]=tail;impactColors[k+2]=tip;impactColors[k+3]=tip;
   for(int j=0;j<4;j++){min=V.Min(min,impactVertices[k+j]);max=V.Max(max,impactVertices[k+j]);}
   visible|=f>0;
  }
  impactRenderer.enabled=visible;
  if(!visible)return;
  impactMesh.vertices=impactVertices;impactMesh.colors32=impactColors;
  var bounds=new Bounds();bounds.SetMinMax(min,max);bounds.Expand(.15f);impactMesh.bounds=bounds;
 }
 void ResetImpactVfx(){ResetSkillSpectacleHits();System.Array.Clear(impactSparks,0,impactSparks.Length);if(impactRenderer!=null)impactRenderer.enabled=false;}
 void ReleaseImpactVfx(){ReleaseSkillSpectacleHits();if(impactMesh!=null)Destroy(impactMesh);if(impactMaterial!=null)Destroy(impactMaterial);}
}
