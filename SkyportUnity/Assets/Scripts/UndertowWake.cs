using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using U=UndertowRules;

public partial class Pass {
 struct SpinBurst {public V p,n;public float t;}
 readonly SpinBurst[] spinBursts=new SpinBurst[8];
 int spinContacts;
 Spectacle spinSheet;
 // No random-state consumption. Scatter is stable even during hit stop.
 static float SpinSeed(int i)=>Repeat(i*.618034f+.137f,1);
 void PaintSpinLoad(float t){
  var fx=EnsureSpectacle(ref galeSpectacle,"Spin edge and spray");
  if(fx==null||blade==null)return;
  fx.Begin();
  float q=SpinEase(t,.022f,.167f);
  V tip=blade.TransformPoint(V.forward*(.16f+.88f*q)),basePoint=blade.TransformPoint(V.forward*.14f);
  Color clear=Glow(0,.5f,.87f,0);
  if(UndertowVisualReach(tip)){
   fx.Ribbon(basePoint,tip,cam.transform.up*.012f,cam.transform.up*(.025f+.045f*q),Glow(.15f,.6f,1,q*.32f),Glow(.7f,1,1,q),clear,clear);
   for(int i=0;i<12;i++){
    float a=i*2.4f+q*2,dist=(1-q)*(.25f+.42f*SpinSeed(i));
    V dir=cam.transform.right*Cos(a)+cam.transform.up*Sin(a);
    V p=tip+dir*dist-blade.forward*(.32f*SpinSeed(i+4));
    if(UndertowVisualReach(p))fx.Diamond(p,dir*.072f,V.Cross(cam.transform.forward,dir)*.014f,Glow(.36f,.94f,1,q));
   }
   float flash=SpinEase(t,.11f,.165f);
   fx.Diamond(tip,cam.transform.right*.18f*flash,cam.transform.up*.038f,Glow(1,.84f,.45f,flash));
  }
  fx.End();
 }
 // Reconstruct a short curved section using the measured tip and neighbouring velocities.
 V SpinPoint(int i,float u){
  V a=undertowTrail[i-1],b=undertowTrail[i];
  V prev=i>1&&undertowTrailValid[i-2]?undertowTrail[i-2]:2*a-b;
  V next=i+1<undertowTrailCount&&undertowTrailValid[i+1]?undertowTrail[i+1]:2*b-a;
  return V.Lerp(a,b,u)+.5f*u*(1-u)*((2*a-prev-b)*(1-u)+(2*b-next-a)*u);
 }
 void PaintUndertowTrail(float t){
  var fx=EnsureSpectacle(ref galeSpectacle,"Spin edge and spray");if(fx==null)return;
  if(spinSheet==null){
   var shader=Resources.Load<Shader>("UndertowSilk");
   if(shader!=null&&shader.isSupported)spinSheet=new Spectacle("Undertow cut surface",transform,shader);
  }
  fx.Begin(2800);spinSheet?.Begin();undertowVisibleSegments=0;
  Color clear=Glow(.03f,.46f,.72f,0);
  // Reuse the sampled centerline for the broad cut, razor edge, rolling lip and floor wake.
  for(int i=1;i<undertowTrailCount;i++){
   if(!undertowTrailValid[i-1]||!undertowTrailValid[i])continue;
   float age=t-undertowTrailTimes[i];if(age>.34f)continue;
   float speed=V.Distance(undertowTrail[i],undertowTrail[i-1])/Max(.001f,undertowTrailTimes[i]-undertowTrailTimes[i-1]);
   int steps=Clamp(CeilToInt(V.Distance(undertowTrail[i],undertowTrail[i-1])/.18f),1,8);
   V prev=V.zero,oldSpan=V.zero,oldLip=V.zero,oldGround=V.zero;
   float oldGain=0,oldAge=0,oldFoam=0;
   bool connected=false;
   for(int j=0;j<=steps;j++){
    float u=j/(float)steps;
    float life=Clamp01((t-Lerp(undertowTrailTimes[i-1],undertowTrailTimes[i],u))/.31f);
    float gain=(1-SpinEase(life,.04f,1))*(.58f+.42f*Clamp01(speed/31));
    V p=SpinPoint(i,u);
    V span=V.Lerp(undertowWidths[i-1],undertowWidths[i],u);
    V dir=Flat(span).normalized;
    // Curl grows out of the actual cut, crests, then breaks into separated wisps.
    float phase=(t-life*.31f-U.Start)/(U.End-U.Start);
    float crest=Sin(phase*PI),curl=Sin(life*PI);
    float wave=phase*11-life*5;
    float foam=curl*SmoothStep(.06f,1,Clamp01(.45f+.55f*Sin(wave+.5f)));
    V lip=p+dir*(curl*(.12f+.21f*Cos(wave)))+V.up*(curl*(.25f+.36f*Sin(wave))-.20f*life);
    V ground=SkillGround(p-dir*(.13f+.18f*Sin(wave)),.032f);
    V inner=p-span*(3.8f+.75f*crest-1.45f*life)+V.up*(curl*.22f*Sin(wave));
    if(!UndertowVisualReach(p)||!UndertowVisualReach(inner)||!UndertowVisualReach(lip)||!UndertowVisualReach(ground)){
     connected=false;continue;
    }
    V half=(p-inner)*.5f;
    if(connected&&gain>.001f){
     spinSheet?.SpinSurface(prev-2*oldSpan,prev,p-2*half,p,oldAge,life,oldGain,gain);
     fx.Ribbon(prev,p,oldSpan*.16f+V.up*.024f,half*.16f+V.up*.024f,Glow(.58f,1,1,oldGain),Glow(.75f,1,1,gain),clear,clear);
     V fold=V.up*(.045f+.14f*foam)+dir*.045f;
     fx.Ribbon(oldLip,lip,fold,fold,Glow(.26f,.78f,1,oldGain*oldFoam),Glow(.29f,.90f,1,gain*foam),clear,clear);
     fx.Ribbon(oldGround,ground,Flat(oldSpan)*.86f,Flat(half)*.86f,Glow(.12f,.69f,.77f,.21f*oldGain),Glow(.12f,.69f,.77f,.21f*gain),clear,clear);
     undertowVisibleSegments++;
    }
    prev=p;oldSpan=half;oldFoam=foam;oldAge=life;oldGain=gain;oldLip=lip;oldGround=ground;connected=true;
   }
  }
  // Deterministic blade-born flecks and rock dust. Emit at fixed clip intervals, not once per frame.
  int index=1;
  for(int k=0;k<32;k++){
   float birth=U.Start+k*.01125f;
   while(index<undertowTrailCount&&undertowTrailTimes[index]<birth)index++;
   if(index>=undertowTrailCount)break;
   if(birth<undertowTrailTimes[index-1]||!undertowTrailValid[index]||!undertowTrailValid[index-1])continue;
   float age=t-birth,r=SpinSeed(k),q=age/(.18f+.17f*r);
   if(q<=0||q>=1)continue;
   V root=SpinPoint(index,InverseLerp(undertowTrailTimes[index-1],undertowTrailTimes[index],birth));
   V tangent=(undertowTrail[index]-undertowTrail[index-1]).normalized;
   V d=Flat(root-hero.position).normalized;
   V p=root+(tangent*(.64f+.48f*r)+d*.37f)*q+V.up*(q*(r*1.48f-.28f)-.68f*q*q);
   if(UndertowVisualReach(p)){
    V axis=(tangent+V.up*(r-q)).normalized;
    V cross=V.Cross(cam.transform.forward,axis).normalized;
    float scale=(1-q*q)*(.55f+r);
    if(k%4==0){
     // A tumbling copper shaving catches one warm face, then rolls edge-on.
     V wing=Quaternion.AngleAxis(720*q+90*k,axis)*cross*.048f*scale;
     fx.Ribbon(p-axis*.09f*scale,p+axis*.045f*scale,wing*.15f,wing,Glow(1,.39f,.08f,1-q),Glow(1,.86f,.37f,1-q),clear,clear);
    }else fx.Diamond(p,axis*(.14f-.10f*q),cross*.033f*scale,Glow(.44f+.55f*r,1,1,1-q*q));
   }
   V dust=SkillGround(root+d*(q*.38f-.19f),.035f+.14f*Sin(q*PI)*r);
   if(UndertowVisualReach(dust))fx.Diamond(dust,cam.transform.right*(.11f+q*.13f),cam.transform.up*(.04f+.14f*q),Glow(.88f,.65f,.39f,(1-q)*.32f));
  }
  for(int i=0;i<spinContacts;i++)PaintSpinContact(fx,spinBursts[i],t);
  spinSheet?.End();fx.End();
 }
 void PaintSpinContact(Spectacle fx,SpinBurst hit,float t){
  float q=(t-hit.t)/.27f;if(q<0||q>=1)return;
  V side=V.Cross(V.up,hit.n);
  float flash=1-SpinEase(q,0,.42f);
  fx.Diamond(hit.p,cam.transform.right*.64f*flash,cam.transform.up*.24f*flash,Glow(1,.84f,.51f,flash));
  for(int i=0;i<14;i++){
   float f=SpinSeed(i),a=i*2.4f;
   V dir=(side*Cos(a)+V.up*(Sin(a)+.45f)+hit.n*(f-.25f)).normalized;
   V p=hit.p+dir*(.09f+(.4f+.68f*f)*q)-V.up*.44f*q*q;
   if(!UndertowVisualReach(p))continue;
   fx.Diamond(p,dir*(.17f-.12f*q),V.Cross(dir,cam.transform.forward).normalized*.033f,Glow(1,.78f-.45f*q,.24f,1-q*q));
  }
 }
}
