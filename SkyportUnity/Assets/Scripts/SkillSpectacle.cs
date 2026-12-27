using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// One bounded reusable mesh per skill, no scene-wide fullscreen overlay,
// post-processing requirement, textures, light objects or particle allocations.
public partial class Pass {
 sealed class Spectacle {
  readonly Transform root; readonly Mesh mesh; readonly Material material;
  public readonly MeshRenderer renderer;
  readonly List<V> verts=new List<V>(1200);
  readonly List<Color32> colors=new List<Color32>(1200);
  readonly List<int> indices=new List<int>(3000);
  public int VertexCount=>verts.Count;
  public Spectacle(string name,Transform parent,Shader shader){
   root=Form.Node(name,parent,V.zero);root.position=V.zero;root.rotation=Quaternion.identity;
   mesh=new Mesh{name=name};mesh.MarkDynamic();
   root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   renderer=root.gameObject.AddComponent<MeshRenderer>();
   material=new Material(shader);renderer.sharedMaterial=material;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;
  }
  int vertexLimit=1120;
  public void Begin(int budget=1120){
   // Opt into a larger pool only for the overlapping spin surface, spray and dust.
   vertexLimit=budget;
   if(verts.Capacity<budget){
    verts.Capacity=colors.Capacity=budget+6;
    indices.Capacity=(budget+6)*3;
   }
   verts.Clear();colors.Clear();indices.Clear();
  }
  void Put(V p,Color color){verts.Add(root.InverseTransformPoint(p));colors.Add(color);}
  void Face(int a,int b,int c,int d){indices.Add(a);indices.Add(b);indices.Add(c);indices.Add(a);indices.Add(c);indices.Add(d);}
  public void Ribbon(V a,V b,V widthA,V widthB,Color coreA,Color coreB,Color edgeA,Color edgeB){
   if(verts.Count>vertexLimit)return;int k=verts.Count;
   Put(a-widthA,edgeA);Put(a,coreA);Put(a+widthA,edgeA);
   Put(b-widthB,edgeB);Put(b,coreB);Put(b+widthB,edgeB);
   Face(k,k+3,k+4,k+1);Face(k+1,k+4,k+5,k+2);
  }
  // A one-sided cross-section keeps the leading edge distinct from the torn interior.
  public void SpinSurface(V innerA,V outerA,V innerB,V outerB,float ageA,float ageB,float gainA,float gainB){
   if(verts.Count>vertexLimit)return;
   int k=verts.Count;
   Put(innerA,new Color(ageA,0,0,gainA));Put(outerA,new Color(ageA,1,0,gainA));
   Put(innerB,new Color(ageB,0,0,gainB));Put(outerB,new Color(ageB,1,0,gainB));
   Face(k,k+2,k+3,k+1);
  }
  public void Diamond(V p,V right,V up,Color color){
   if(verts.Count>vertexLimit)return;int k=verts.Count;Color edge=color;edge.a=0;
   Put(p,color);Put(p+up,edge);Put(p+right,edge);Put(p-up,edge);Put(p-right,edge);
   for(int i=0;i<4;i++){indices.Add(k);indices.Add(k+1+i);indices.Add(k+1+(i+1)%4);}
  }
  public void End(){mesh.Clear(false);mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();renderer.enabled=indices.Count>0;}
  public void Hide(){renderer.enabled=false;}
  public void Dispose(){UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(material);UnityEngine.Object.Destroy(root.gameObject);}
 }
 Spectacle tideSpectacle,galeSpectacle,tideGroundWake;
 static Color Glow(float r,float g,float b,float a)=>new Color(r,g,b,Clamp01(a));
 Spectacle EnsureSpectacle(ref Spectacle fx,string name){
  if(fx==null){var shader=Resources.Load<Shader>("ImpactSpark");if(shader!=null&&shader.isSupported)fx=new Spectacle(name,transform,shader);}
  return fx;
 }
 V SkillGround(V p,float h){p.y=MineGroundWorld(p)+h;return p;}
 bool SkillVisualWalkable(V p){var local=p-MineOrigin;return MineWalkable(local.x,local.z,QuarryClear);}
 void PaintTideSpectacleCharge(float t){
  var fx=EnsureSpectacle(ref tideSpectacle,"Tide gathering and spray");if(fx==null||blade==null)return;fx.Begin();
  // Power converges along the raised weapon, not around the character's torso.
  float q=Clamp01(t/TideSkillRules.Contact),gain=SmoothStep(0,1,q);
  Color edge=Glow(.08f,.43f,1,0);
  for(int j=0;j<2;j++){
   V prev=V.zero,oldWidth=V.zero;float old=0;
   for(int i=0;i<=24;i++){
    float u=i/24f,a=u*PI*4.2f-q*PI*3+PI*j,r=(.08f+.12f*(1-q))*Sin(u*PI)+.04f;
    V p=blade.TransformPoint(new V(Cos(a)*r,Sin(a)*r,.16f+.88f*u));
    V w=cam.transform.up*(.035f+.045f*Sin(u*PI));float alpha=Sin(u*PI)*gain;
    if(i>0)fx.Ribbon(prev,p,oldWidth,w,Glow(.45f,.90f,1,old*.83f),Glow(.45f,.90f,1,alpha*.83f),edge,edge);
    prev=p;oldWidth=w;old=alpha;
   }
  }
  // Pull streaks toward the raised cutting edge, converging before the step.
  for(int i=0;i<8;i++){
   float phase=Clamp01(q*1.65f-i*.082f);
   float a=i*2.39996f+phase*.75f;
   V end=blade.TransformPoint(V.forward*(.32f+.08f*i));
   V ray=(hero.right*Cos(a)+hero.up*Sin(a)-hero.forward*.48f).normalized;
   V head=end+ray*(.82f*(1-phase)),tail=head+ray*(.26f*Sin(PI*phase));
   V w=V.Cross(ray,cam.transform.forward)*.026f;
   if(phase>0&&phase<1&&SkillVisualWalkable(tail))
    fx.Ribbon(tail,head,w*.1f,w,edge,Glow(.38f,.9f,1,Sin(PI*phase)*.88f),edge,edge);
  }
  for(int i=0;i<9;i++){
   float u=(i+1)/10f,a=i*2.39996f-q*6;float r=.13f*Sin(u*PI);
   V p=blade.TransformPoint(new V(Cos(a)*r,Sin(a)*r,.25f+.78f*u));
   fx.Diamond(p,cam.transform.right*.04f,cam.transform.up*.07f,Glow(.66f,.97f,1,gain*.70f));
  }
  fx.End();
 }
 void PaintTideSpectacleWave(float d,float strength=1){
  var fx=EnsureSpectacle(ref tideSpectacle,"Tide gathering and spray");if(fx==null)return;fx.Begin();
  V side=V.Cross(V.up,tideDirection).normalized;
  float half=TideSkillRules.RankHalfWidth(tideSkill.CastRank),fade=Clamp01(d*6)*strength;
  Color azure=Glow(.07f,.52f,1,.74f*fade),white=Glow(.68f,.98f,1,.96f*fade),edge=Glow(.05f,.32f,.93f,0);
  // A breaker's leading edge: three curved, tilted ribbons with bright
  // narrow foam cores, broader blue mist edges and separate spray diamonds.
  for(int ring=0;ring<3;ring++){
   V prev=V.zero,lastW=V.zero;float lastAlpha=0;
   for(int i=0;i<=28;i++){
    float u=2f*i/28f-1,arch=Max(0,1-u*u);
    float along=Max(0,Min(tideSkill.Limit,d-(.28f+.28f*ring)-.64f*u*u));
    float s=u*half*(.98f-.10f*ring);
    float h=ring==0?.80f+.28f*u+.17f*arch:ring==1?.49f+.22f*u+.09f*arch:.07f+.13f*arch;
    V p=SkillGround(tideOrigin+tideDirection*along+side*s,h+CrestHeight(along));
    V w=ring==2?tideDirection*(.08f+.12f*arch):(V.up*.16f+tideDirection*.25f)*arch;
    float a=Sin(i*PI/28)*fade;
    if(i>0&&SkillVisualWalkable(p)&&SkillVisualWalkable(prev)){
     Color c=ring==0?white:azure;fx.Ribbon(prev,p,lastW,w,Glow(c.r,c.g,c.b,lastAlpha*(ring==2?.69f:.88f)),Glow(c.r,c.g,c.b,a*(ring==2?.69f:.88f)),edge,edge);
     if(ring<2)fx.Ribbon(prev,p,lastW*.18f,w*.18f,Glow(.8f,1,1,lastAlpha*.90f),Glow(.8f,1,1,a*.90f),edge,edge);
    }
    prev=p;lastW=w;lastAlpha=a;
   }
  }
  for(int i=0;i<26;i++){
   float u=Sin(i*2.39996f)*(.88f+.10f*Sin(i*4));
   float trail=.08f+(i%7)*.17f;float along=Clamp(d-trail-.24f*u*u,0,tideSkill.Limit);
   if(along<.04f)continue;
   float h=.23f+(1-u*u)*(.22f+.18f*(i%5))+.14f*Sin(d*4+i);
   V p=SkillGround(tideOrigin+tideDirection*along+side*(u*half),h+CrestHeight(along));
   if(!SkillVisualWalkable(p))continue;
   float sz=.035f+.026f*(i%3);
   fx.Diamond(p,cam.transform.right*sz,cam.transform.up*(sz*1.7f),Glow(.36f,.90f,1,fade*(.55f+.09f*(i%4))));
  }
  fx.End();
 }
 // Ground-facing world-space wake on the actually traversed projectile lane.
 // It dissolves after the damage window closes. Never follows the caster.
 void PaintTideGroundWake(float distance,float fade){
  var fx=EnsureSpectacle(ref tideGroundWake,"Travelling spell water wake");if(fx==null)return;fx.Begin();
  float span=Min(distance,tideSkill.Limit),half=TideSkillRules.RankHalfWidth(tideSkill.CastRank);
  V right=V.Cross(V.up,tideDirection).normalized;
  Color edge=Glow(.06f,.34f,.95f,0);float strength=Clamp01(fade)*Clamp01(span*1.8f);
  if(span>.035f){
   for(int stream=0;stream<5;stream++){
    V prev=V.zero,oldW=V.zero;float old=0;
    for(int i=0;i<=20;i++){
     float u=i/20f,along=span*u;
     float curve=Sin(u*PI*3+distance*3+stream*.90f)*.10f;
     float across=(stream-2)*half*.36f+curve*Sin(u*PI);
     V p=SkillGround(tideOrigin+tideDirection*along+right*across,.065f+.018f*Sin(u*PI*5+stream));
     V w=right*(.05f+.17f*Sin(u*PI)*(stream%2==0?1:.65f));
     float ripple=.45f+.55f*Sin(u*PI*4-distance*2+stream)*Sin(u*PI*4-distance*2+stream);
     float a=Sin(u*PI)*strength*ripple*(stream==2?.52f:.68f);
     if(i>0&&SkillVisualWalkable(p)&&SkillVisualWalkable(prev)){
      fx.Ribbon(prev,p,oldW,w,Glow(.12f,.58f,1,old),Glow(.12f,.58f,1,a),edge,edge);
      if(stream%2==0)fx.Ribbon(prev,p,oldW*.16f,w*.16f,Glow(.55f,.94f,1,old*.70f),Glow(.55f,.94f,1,a*.70f),edge,edge);
     }
     prev=p;oldW=w;old=a;
    }
   }
   for(int i=0;i<18;i++){
    float u=(i+.5f)/18f,along=span*u,across=Sin(i*2.39996f)*half*.83f;
    V p=SkillGround(tideOrigin+tideDirection*along+right*across,.10f+.17f*Sin(u*PI)*fade);
    if(SkillVisualWalkable(p))fx.Diamond(p,cam.transform.right*.045f,cam.transform.up*.07f,Glow(.35f,.86f,1,strength*Sin(u*PI)*.62f));
   }
  }
  fx.End();
 }
 void HideTideGroundWake(){tideGroundWake?.Hide();}
 void ReleaseTideGroundWake(){tideGroundWake?.Dispose();tideGroundWake=null;}
 void HideTideSpectacle(){tideSpectacle?.Hide();}
 void ReleaseTideSpectacle(){tideSpectacle?.Dispose();tideSpectacle=null;}
 void PaintGaleSpectacleCharge(float t){
  var fx=EnsureSpectacle(ref galeSpectacle,"Gale compressed wind");if(fx==null||blade==null)return;fx.Begin();
  // Wind contracts along the actual drawn-back blade, never around the torso.
  float q=Clamp01(t/GaleSkillRules.Start),gain=SmoothStep(0,1,q);
  Color edge=Glow(1,.48f,.17f,0);
  for(int j=0;j<2;j++){
   V prev=V.zero,oldW=V.zero;float old=0;
   for(int i=0;i<=18;i++){
    float u=i/18f,phase=u*PI*2.3f+PI*j-q*PI*1.4f,r=(.085f+.05f*(1-q))*Sin(u*PI)+.025f;
    V p=blade.TransformPoint(new V(Cos(phase)*r,Sin(phase)*r,.14f+.84f*u));
    V w=cam.transform.up*(.025f+.025f*Sin(u*PI));float a=Sin(u*PI)*gain;
    if(i>0)fx.Ribbon(prev,p,oldW,w,Glow(1,.78f,.40f,old*.80f),Glow(1,.93f,.69f,a*.85f),edge,edge);
    prev=p;oldW=w;old=a;
   }
  }
  for(int j=0;j<8;j++){
   V p=blade.TransformPoint(new V(Sin(j*2.399f)*.12f,Cos(j*2.399f)*.07f,.22f+.1f*j));
   fx.Diamond(p,cam.transform.right*.025f,cam.transform.up*.06f,Glow(1,.86f,.51f,gain*.75f));
  }
  fx.End();
 }
 void PaintGaleSpectacleDash(float t){
  var fx=EnsureSpectacle(ref galeSpectacle,"Gale compressed wind");if(fx==null)return;fx.Begin();
  float span=Min(GaleSkillRules.MaxTravel,galeDistance),f=Clamp01((GaleSkillRules.End+.19f-t)/.25f),gain=Clamp01(galeDistance*8);
  V side=V.Cross(V.up,galeDirection).normalized;
  Color edge=Glow(1,.44f,.12f,0);
  // Converging wind streaks follow the physical track instead of a vertical
  // glowing corkscrew around Mio. They remain anchored to galeOrigin.
  for(int j=0;j<6;j++){
   V prev=V.zero,oldW=V.zero;float old=0;
   for(int i=0;i<=17;i++){
    float u=i/17f,along=span*u,wing=((j%3)-1)*(.59f-.34f*u);
    float h=j<3?.08f+.08f*Sin(u*PI):.26f+.43f*u;
    V p=SkillGround(galeOrigin+galeDirection*along+side*(wing+Sin(u*PI*2+t*15+j)*.045f),h);
    V w=j<3?side*(.07f+.12f*Sin(u*PI)):V.up*(.05f+.075f*Sin(u*PI));
    float a=Sin(u*PI)*gain*f*(j<3?.78f:.87f);
    if(i>0&&SkillVisualWalkable(p)&&SkillVisualWalkable(prev)){
     fx.Ribbon(prev,p,oldW,w,Glow(1,.52f,.19f,old*.65f),Glow(1,.72f,.32f,a*.72f),edge,edge);
     if(j==0||j==2||j==4)fx.Ribbon(prev,p,oldW*.18f,w*.18f,Glow(1,1,.74f,old),Glow(1,1,.74f,a),edge,edge);
    }
    prev=p;oldW=w;old=a;
   }
  }
  // Small propelled ground fragments along actual traversed path.
  for(int j=0;j<16;j++){
   float u=(j+.5f)/16f,along=span*u,wing=Sin(j*2.39996f)*.65f;
   V p=SkillGround(galeOrigin+galeDirection*along+side*wing,.08f+.32f*(j%4)/3f);
   V tail=p-galeDirection*Min(.37f,along);
   if(SkillVisualWalkable(p)&&SkillVisualWalkable(tail)){
    float a=Sin(u*PI)*f*gain;
    fx.Ribbon(tail,p,V.up*.012f,V.up*.045f,Glow(1,.75f,.36f,0),Glow(1,.94f,.65f,a*.85f),edge,edge);
    fx.Diamond(p,cam.transform.right*.025f,cam.transform.up*.05f,Glow(1,.87f,.53f,a*.74f));
   }
  }
  fx.End();
 }
 void HideGaleSpectacle(){galeSpectacle?.Hide();}
 void ReleaseGaleSpectacle(){galeSpectacle?.Dispose();galeSpectacle=null;}
 // Real contact only: short-lived directional splash/burst at victim position.
 // Fixed slots allow simultaneous hits but cap visual work. No gameplay state.
 struct SkillContactFx {public V point,dir;public float age;public bool tide,active,ground;}
 readonly SkillContactFx[] skillContacts=new SkillContactFx[4];
 int skillContactCursor;Spectacle skillImpactSpectacle;
 void EmitSkillSpectacleHit(V point,V dir,bool tide){
  skillContacts[skillContactCursor]=new SkillContactFx{point=point,dir=dir,tide=tide,age=0,active=true};
  skillContactCursor=(skillContactCursor+1)%skillContacts.Length;
 }
 void ShellImpact(Mob m){
  V ground=SkillGround(m.obj.position,.06f);
  skillContacts[skillContactCursor]=new SkillContactFx{point=ground,ground=true,active=true};
  skillContactCursor=(skillContactCursor+1)%skillContacts.Length;
  kick=Max(kick,.092f);Cue(12);ManualTrace("spin-ground");
  if(m.hp>0)m.slam=false;
 }
 void PaintShellImpact(Spectacle fx,V center,float u){
  float radius=.14f+1.23f*EaseOut(u),fade=(1-u)*(1-u);
  Color core=Glow(1,.73f,.29f,fade),edge=Glow(.94f,.38f,.06f,0);
  V prev=V.zero,width=V.zero;
  for(int i=0;i<=24;i++){
   float a=PI*i/12;
   V ray=new V(Cos(a),0,Sin(a));
   V p=SkillGround(center+ray*radius,.055f);
   V w=ray*(.04f+.13f*fade);
   if(i>0&&SkillVisualWalkable(p)&&SkillVisualWalkable(prev))
    fx.Ribbon(prev,p,width,w,core,core,edge,edge);
   if(i%2==0&&i<24){
    V chip=center+ray*radius*(.54f+.12f*(i%5))+V.up*(u*(1-u)*(1.2f+.38f*(i%7)));
    if(SkillVisualWalkable(chip))fx.Diamond(chip,cam.transform.right*.075f,cam.transform.up*.13f,core);
   }
   prev=p;width=w;
  }
 }
 void TickSkillSpectacleHits(float dt){
  bool active=false;foreach(var v in skillContacts)active|=v.active;
  if(!active){skillImpactSpectacle?.Hide();return;}
  var fx=EnsureSpectacle(ref skillImpactSpectacle,"Actual elemental contact");if(fx==null)return;
  fx.Begin();
  for(int j=0;j<skillContacts.Length;j++){
   var s=skillContacts[j];if(!s.active)continue;
   s.age+=dt;float u=Clamp01(s.age/.40f);if(u>=1){s.active=false;skillContacts[j]=s;continue;}skillContacts[j]=s;
   if(s.ground){PaintShellImpact(fx,s.point,u);continue;}
   float fade=(1-u)*(1-u),growth=.12f+.75f*EaseOut(u);
   V right=V.Cross(V.up,s.dir).normalized;
   Color core=s.tide?Glow(.64f,.98f,1,.90f*fade):Glow(1,.91f,.49f,.92f*fade);
   Color edge=core;edge.a=0;
   // A narrow cut at the victim before the spreading ring. Its bearing
   // follows the real attack direction, never the centre of the screen.
   if(u<.36f){
    float flash=1-u/.36f;
    V axis=(right+(s.tide?.46f:-.28f)*V.up).normalized;
    V across=V.Cross(axis,s.dir).normalized*(.08f*flash);
    V tip=axis*(.48f+1.05f*EaseOut(u/.36f));
    Color hot=Glow(1,.99f,.87f,flash);
    for(int sign=-1;sign<=1;sign+=2){
     V far=s.point+tip*sign;
     if(SkillVisualWalkable(far))fx.Ribbon(s.point,far,across,across*.02f,hot,edge,edge,edge);
    }
    fx.Diamond(s.point,cam.transform.right*.33f,cam.transform.up*.42f,hot);
   }
   for(int i=0;i<9;i++){
    float a=i*(PI*2/9)+j*.7f;
    V dir=(right*Cos(a)+V.up*(.2f+.62f*Sin(a))+s.dir*(.25f+.38f*Cos(i*2.1f))).normalized;
    V p=s.point+dir*growth,tail=s.point+dir*(growth*.27f);
    if(!SkillVisualWalkable(p))continue;
    fx.Ribbon(tail,p,cam.transform.up*.025f,cam.transform.up*(.06f+.045f*(i%2)),Glow(core.r,core.g,core.b,.15f*fade),core,edge,edge);
    fx.Diamond(p,cam.transform.right*.065f,cam.transform.up*.12f,core);
   }
   // Expanding tilted contact ring, unlike the yellow physical melee sparks.
   for(int i=0;i<20;i++){
    float a=i*PI*2/20,b=(i+1)*PI*2/20;
    V pa=s.point+(right*Cos(a)+V.up*.65f*Sin(a))*growth;
    V pb=s.point+(right*Cos(b)+V.up*.65f*Sin(b))*growth;
    if(SkillVisualWalkable(pa)&&SkillVisualWalkable(pb))
     fx.Ribbon(pa,pb,V.up*.07f,V.up*.07f,Glow(core.r,core.g,core.b,.50f*fade),Glow(core.r,core.g,core.b,.50f*fade),edge,edge);
   }
  }
  fx.End();
 }
 static float EaseOut(float x)=>1-(1-x)*(1-x);
 void ResetSkillSpectacleHits(){spinJump=false;pursuitView=recoilLeft=0;System.Array.Clear(skillContacts,0,skillContacts.Length);skillImpactSpectacle?.Hide();}
 void ReleaseSkillSpectacleHits(){skillImpactSpectacle?.Dispose();skillImpactSpectacle=null;}

}
