using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 Material anglingMat;
 Transform tackle,fishRod,fishFloat,handle;
 readonly Transform[] drops=new Transform[15];
 ElasticPole blank,leader;
 V waterHit,castFrom,floatAt,castDirection,rodTip,fishLip,spill,releasePoint;
 float dropAge,dropScale;
 bool bucketSplash;
 // Bending tube with a tapered blank, brass wrappings and a continuous leader.
 sealed class ElasticPole {
  const int Count=30,Sides=6;
  readonly Mesh mesh;
  readonly V[] points;
  readonly bool wire;
  public ElasticPole(Transform parent,Material mat,bool isWire){
   wire=isWire;
   Form f=new Form();
   for(int i=0;i<=Count;i++){
    Color tint=wire?Hex(0xf5ffec):i%6<1?Hex(0xfab441):i<9?Hex(0x9d3325):Hex(0x213d48);
    for(int j=0;j<Sides;j++){
     int a=f.Add(V.zero,tint);
     if(i==0)continue;
     int b=a-j+(j+1)%Sides;
     f.Join(a-Sides,b-Sides,b,a);
    }
   }
   var root=f.Finish(isWire?"Monofilament":"Carbon blank",parent,mat);
   mesh=root.GetComponent<MeshFilter>().sharedMesh;mesh.MarkDynamic();points=mesh.vertices;
   mesh.bounds=new Bounds(V.zero,V.one*40);
  }
  public V Bend(V a,V b,V deflection){
   V prev=a,mid=V.Lerp(a,b,.5f)+deflection;
   for(int i=0;i<=Count;i++){
    float u=i/(float)Count;
    V p=wire?V.Lerp(V.Lerp(a,mid,u),V.Lerp(mid,b,u),u):V.Lerp(a,b,u)+deflection*u*u*u;
    V z=(i==0?b-a:p-prev).normalized;
    V x=V.Cross(z,Abs(z.y)>.97f?V.forward:V.up).normalized,y=V.Cross(z,x);
    // Keep the leader visible against the water at mobile resolution.
    float r=wire?.00165f:Lerp(.0065f,.0019f,u)+(i%6==0?.0006f:0);
    for(int j=0;j<Sides;j++){
     float angle=j*PI*2/Sides;points[i*Sides+j]=p+r*(x*Cos(angle)+y*Sin(angle));
    }
    prev=p;
   }
   mesh.vertices=points;mesh.RecalculateBounds();mesh.RecalculateNormals();return prev;
  }
 }
 void PrepareFishingGear(){
  if(!tackle){
   anglingMat=new Material(toon);anglingMat.SetFloat("_CloseProp",1);
   tackle=Node("White Sail angling",transform,V.zero);
   var f=new Form();
   Color grip=Hex(0xbb793e),steel=Hex(0x273339);
   f.PropPipe(V.back*.265f,V.forward*.17f,.014f,.0115f,grip,12);
   for(int j=0;j<5;j++){
    V a=V.forward*(-.265f+.106f*j);
    float band=Lerp(.0146f,.0122f,j*.25f);
    f.PropPipe(a,a+V.forward*.006f,band,band,brass,12);
   }
   f.PropPipe(V.forward*.084f,new V(0,-.077f,.078f),.007f,.006f,steel);
   f.PropPipe(new V(0,-.075f,.043f),new V(0,-.075f,.109f),.030f,.030f,brass,12);
   f.PropPipe(new V(0,-.075f,.050f),new V(0,-.075f,.098f),.031f,.031f,steel,12);
   fishRod=f.Finish("Cork grip",tackle,anglingMat);
   var crankMesh=new Form();
   crankMesh.PropPipe(V.zero,V.left*.095f,.014f,.014f,brass);
   crankMesh.PropPipe(V.left*.095f,new V(-.095f,.068f,0),.014f,.012f,steel);
   crankMesh.PropPipe(new V(-.095f,.068f,0),new V(-.16f,.068f,0),.016f,.022f,grip);
   handle=crankMesh.Finish("Reel crank",fishRod,anglingMat);handle.localPosition=new V(0,-.076f,.068f);handle.localScale=V.one*.70f;
   blank=new ElasticPole(tackle,anglingMat,false);leader=new ElasticPole(tackle,anglingMat,true);
   var bob=new Form();
   bob.PropPipe(V.down*.11f,V.up*.245f,.012f,.015f,cream);
   bob.RoundProp(V.up*.034f,new V(.061f,.088f,.061f),cream);
   bob.RoundProp(V.up*.077f,new V(.064f,.061f,.064f),Hex(0xff3b14));
   bob.PropPipe(V.up*.162f,V.up*.26f,.022f,.019f,Hex(0xff5810));
   bob.PropPipe(V.up*.14f,V.up*.164f,.021f,.022f,steel);
   fishFloat=bob.Finish("Scarlet quill",tackle,anglingMat);fishFloat.localScale=V.one*.68f;
   Form spray=new Form();spray.RoundProp(V.zero,new V(.021f,.037f,.021f),Hex(0xd5fffe),6);
   for(int i=0;i<drops.Length;i++){
    drops[i]=i==0?spray.Finish("Spray",tackle,anglingMat):Instantiate(drops[0],tackle);
    drops[i].gameObject.SetActive(false);
   }
   for(int i=0;i<shoal.Length;i++)shoal[i]=new Swimmer(i,tackle,anglingMat);
   MakeBucket();
  }
  tackle.gameObject.SetActive(true);
  for(int i=0;i<tackle.childCount;i++){
   var child=tackle.GetChild(i);child.gameObject.SetActive(!bucketMenu||child==creel);
  }
  foreach(var fish in shoal)fish.body.gameObject.SetActive(false);
  foreach(var d in drops)d.gameObject.SetActive(false);
  // Keep the livewell and player on the planks even when casting from the edge.
  if(openBay)creel.position=new V(fishOrigin.x>19.65f?fishOrigin.x-1.02f:fishOrigin.x+1.02f,
   quay+.102f,Clamp(fishOrigin.z-.25f,-32.32f,-29.68f));
  else {
   V side=V.Cross(V.up,fishDirection);
   V spot=fishOrigin+side*.98f;
   if(FishingWater(spot.x,spot.z,out _)||!Free(spot.x,spot.z))spot=fishOrigin-side*.98f;
   creel.position=spot;
  }
  foreach(var fish in hooked)if(fish!=null)fish.body.gameObject.SetActive(false);
  dropAge=2;RefreshCreel();SwimInBucket();
  clearWater.SetVector("_Creel",new Vector4(creel.position.x,creel.position.z,2,TankSurface.y));
 }
 void Splash(float amount){spill=waterHit;dropScale=amount;dropAge=0;bucketSplash=false;}
 void BucketSpray(){spill=TankSurface;dropScale=.81f;dropAge=0;bucketSplash=true;}
 void SprayStep(float dt){
  dropAge+=dt;
  for(int i=0;i<drops.Length;i++){
   var d=drops[i];float t=dropAge*(1+.07f*(i%4));
   float height=t*((2.24f+.95f*Sin(i*3.22f))*dropScale-5.7f*t);
   bool visible=t<.94f&&height>0;
   if(d.gameObject.activeSelf!=visible)d.gameObject.SetActive(visible);
   if(!visible)continue;
   d.position=spill+new V(Sin(i*4.3f)*t*dropScale,height,Cos(i*4.3f)*t*dropScale);
   d.localScale=V.one*(.65f+.38f*Cos(i*12.1f))*dropScale;
  }
 }
 static float RodEase(float t,float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,t));
 void FishPose(float dt){
  var c=castLine;float t=c.elapsed;
  bool charge=c.phase==CastPhase.Charge,flight=c.phase==CastPhase.Flight,reel=c.phase==CastPhase.Reel;
  float back=charge?RodEase(fishClock,.04f,.39f):flight?1-RodEase(t,0,.25f):0;
  float throwOut=flight?RodEase(t,.025f,.224f)*(1-RodEase(t,.25f,.67f)):0;
  float snap=reel?RodEase(t,0,.14f)*(1-RodEase(t,.16f,.6f)):0;
  float lift=c.phase==CastPhase.Lift?RodEase(t,0,.50f):c.phase==CastPhase.Drop?1-RodEase(t,0,.6f):0;
  float pull=reel?.15f+.51f*c.tension+.22f*Sin(t*3.7f)+.1f*c.run:0;
  float strain=pull+snap*.57f+lift;
  float pitch=16+back*(82+21*c.power)-14*throwOut+strain*49+Sin(fishClock*2)*1.3f;
  V fw=castDirection,right=hero.right,up=V.up;
  if(galeSpine)galeSpine.rotation=Quaternion.AngleAxis(-strain*12+throwOut*16-back*8,right)*
    Quaternion.AngleAxis(20*back-throwOut*16+5*Sin(t*2)*pull,up)*galeSpine.rotation;
  V direction=Quaternion.AngleAxis(-pitch,right)*fw;
  V hand=galeUpper.position+fw*(.36f-.32f*back+.186f*throwOut-.094f*strain)+
   up*(-.195f+.49f*back+.18f*throwOut+.29f*strain)+right*(-.112f+.22f*back);
  SolveGaleLimb(galeUpper,galeFore,galeHand,hand,right-up*.87f-fw*.4f);
  galeHand.rotation=Quaternion.FromToRotation(weaponGrip.forward,direction)*galeHand.rotation;
  var orient=Quaternion.LookRotation(direction,V.Cross(direction,right));
  fishRod.SetPositionAndRotation(weaponGrip.position,orient);
  handle.localRotation=Quaternion.AngleAxis(crank*Rad2Deg,V.right);
  V knob=handle.TransformPoint(new V(-.153f,.068f,0));
  V support=V.Lerp(knob,fishRod.position-direction*.229f,Clamp01(back+throwOut));
  SolveGaleLimb(galeLeftUpper,galeLeftFore,galeLeftHand,support-fw*.06f,-right-up*.86f);
  var a=fishRod.position+direction*.16f;
  float bend=reel?.16f+c.tension*.53f+c.run*.22f:flight?.46f*Sin(t*17)*Exp(-t*3.4f):.06f+.16f*lift;
  rodTip=blank.Bend(a,a+direction*1.89f,(fw*Sin(pitch*Deg2Rad)-up*Cos(pitch*Deg2Rad))*bend+
    right*(reel?Sin(t*6.2f)*c.run*.18f:0));
 }
 void DrawFishingGear(float dt){
  var c=castLine;float t=c.elapsed;
  bool flight=c.phase==CastPhase.Flight,wind=c.phase==CastPhase.Charge;
  bool reel=c.phase==CastPhase.Reel,lift=c.phase==CastPhase.Lift,drop=c.phase==CastPhase.Drop;
  bool done=c.phase==CastPhase.Landed,lost=c.phase==CastPhase.Lost;
  castDirection=Quaternion.Euler(0,openBay?18*c.aim:0,0)*fishDirection;
  hero.rotation=Quaternion.LookRotation(castDirection);
  FishPose(dt);
  float run=reel?c.run:0;
  float sway=(.17f+run*1.34f)*Sin(t*1.36f)*(1-c.progress);
  V destination=V.Lerp(fishNear,fishFar,.12f+.88f*c.Reach);
  if(openBay){
   float dist=2.55f+5.5f*c.Reach;
   destination=new V(Clamp(fishOrigin.x+dist*castDirection.x+sway,14.2f,31),BayY,-33.17f-dist);
  }else{
   V offset=hero.right*(.15f*c.aim+sway*.24f);
   V aim=destination+offset;
   if(FishingWater(aim.x,aim.z,out float level)&&Abs(level-aim.y)<.2f)destination=aim;
  }
  waterHit=V.Lerp(destination,fishNear,c.progress);
  float tap=c.phase==CastPhase.Bite?.33f+.067f*Sin(t*21):c.Nibble*.135f;
  floatAt=waterHit+V.up*(.047f*Sin(time*4.1f)-tap);
  if(wind||flight&&c.Flight<=0)castFrom=rodTip+V.down*.50f;
  if(wind)floatAt=castFrom;
  if(flight)floatAt=V.Lerp(castFrom,waterHit,c.Flight)+V.up*((4.4f+c.power*3.4f)*c.Flight*(1-c.Flight));
  float height=lift?RodEase(t,0,.95f):0;
  V lip=rodTip-V.up*1.31f+hero.right*(Sin(t*5)*.14f);
  fishLip=V.Lerp(waterHit-V.up*.13f,lip,height);
  if(lift)releasePoint=fishLip;
  if(drop){
   V goal=c.species<9?TankSurface:creel.position+V.up*.88f;
   fishLip=V.Lerp(releasePoint,goal,RodEase(t,0,1.1f))+V.up*(.29f*Sin(PI*t/1.1f));
  }
  V end=lift||reel?fishLip:drop?V.Lerp(fishLip,rodTip-V.up*.51f,RodEase(t,.05f,.66f)):floatAt;
  if(done||lost)end=rodTip-V.up*.51f;
  leader.Bend(rodTip,end,V.down*(reel?.032f:flight?.56f:.17f)+hero.right*(Sin(fishClock*2)*.043f));
  fishFloat.position=reel||lift?V.Lerp(end,rodTip,.17f):end;
  fishFloat.rotation=Quaternion.AngleAxis(tap*107+run*23+4*Sin(time*3),V.forward);
  UpdateShoal();
  SprayStep(dt);SwimInBucket();
  bool wet=c.phase==CastPhase.Wait||c.phase==CastPhase.Bite||reel;
  clearWater.SetVector("_Shoal",new Vector4(waterHit.x,waterHit.z,wet?1:0,time));
  clearWater.SetVector("_FloatWake",new Vector4(waterHit.x,waterHit.z,wet?.34f+run+tap*2:0,bucketSplash?2:dropAge));
  clearWater.SetVector("_Creel",new Vector4(creel.position.x,creel.position.z,bucketSplash?dropAge:2,TankSurface.y));
 }
 void UpdateShoal(){
  var c=castLine;
  bool hunting=c.phase==CastPhase.Wait||c.phase==CastPhase.Bite;
  bool reel=c.phase==CastPhase.Reel,lift=c.phase==CastPhase.Lift,drop=c.phase==CastPhase.Drop;
  bool done=c.phase==CastPhase.Landed,lost=c.phase==CastPhase.Lost;
  int k=c.species;
  for(int j=0;j<shoal.Length;j++){
   var fish=shoal[j];
   float a=fishClock*(.46f+.041f*j)+j*2.65f;
   V p=waterHit+new V(Cos(a)*(1.45f+.25f*j),-.22f-.08f*j,1.21f*Sin(a));
   if(!hunting&&!reel||!FishingWater(p.x,p.z,out float waterY)||Abs(waterY-waterHit.y)>.2f){fish.body.gameObject.SetActive(false);continue;}
   if(waterY<1)p.y=waterY-.058f;
   fish.Pose(p,new V(-Sin(a)*2,0,1.21f*Cos(a)),V.up,.32f+.055f*j,fishClock+j,.72f);
  }
  if(done&&k<9){if(hooked[k]!=null)hooked[k].body.gameObject.SetActive(false);return;}
  if(!hunting&&!reel&&!lift&&!drop&&!lost&&!(done&&k>=9))return;
  var target=hooked[k]??=new Swimmer(k,tackle,anglingMat);
  V direction=V.forward,up=V.up,p0=fishLip;
  float t=c.elapsed;
  if(hunting){
   float approach=c.phase==CastPhase.Bite?0:1-RodEase(t,0,c.wait-.71f);
   p0=waterHit+new V(approach*1.18f,-.196f-.27f*approach-.10f*Sin(fishClock*3),-approach*1.53f);
   direction=new V(-.7f,.16f,1);
  }
  if(reel){direction=new V(.61f*Sin(t*4.2f),.24f,1);if(c.run>.9f&&dropAge>.91f)Splash(.6f);}
  if(lost){
   if(t>1||k>=9){target.body.gameObject.SetActive(false);return;}
   direction=new V(1,-.45f,-1);p0=waterHit+direction*t*3;
  }
  if(lift||drop||done){
   float v=lift?RodEase(t,0,.55f):1;
   direction=V.Lerp(V.forward,new V(.14f*Cos(t*8),1,.096f),v);
   up=V.Lerp(V.up,new V(.48f,0,-1),v);
   if(done)p0=creel.position+V.up*.88f;
  }
  if(hunting&&k>=9||done&&k<9){target.body.gameObject.SetActive(false);return;}
  if((hunting||reel)&&waterHit.y<1)p0.y=waterHit.y-.046f;
  float length=k>=9?k==9||k==12?.24f:.43f:c.cm*.01f;
  if(drop&&k<9){
   float turn=RodEase(t,.69f,1.07f);
   float angle=time*.67f;
   var facing=Quaternion.Slerp(Quaternion.LookRotation(direction,up),Quaternion.LookRotation(new V(-Sin(angle),0,Cos(angle)),V.up),turn);
   direction=facing*V.forward;up=facing*V.up;length=Lerp(length,CreelScale(k),turn);
  }
  target.Pose(p0,direction,up,Max(.18f,length),fishClock*(reel?1.75f:1),reel?1.21f:.80f);
 }
 void FishingCamera(){
  var c=castLine;var phase=c.phase;
  V r=hero.right,p=fishOrigin,f=hero.forward;
  float t=c.elapsed;
  V focus=p+V.up*1.21f+f*.91f,pos=p+r*2.59f-f*1.61f+V.up*1.89f;
  float fov=50;
  if(phase==CastPhase.Charge||phase==CastPhase.Flight){
   float high=phase==CastPhase.Charge?1:1-RodEase(t,0,.34f);
   pos+=(r*.58f-f*.28f+V.up*.1f)*high;focus+=V.up*.51f*high;
   fov+=5*high;
  }
  float close=phase==CastPhase.Flight?RodEase(t,.21f,c.FlightTime):
   phase==CastPhase.Wait||phase==CastPhase.Bite?1:phase==CastPhase.Reel?1-RodEase(t,0,.51f):0;
  if(phase==CastPhase.Reel){
   float pull=RodEase(t,0,.5f);
   focus=V.Lerp(focus,V.Lerp(p+V.up*.92f,waterHit,.41f),pull);
   pos+=pull*(r*1.47f-f*1.29f+V.up*.87f);
  }
  if(phase==CastPhase.Lift){
   float q=RodEase(t,.25f,.96f);
   pos=V.Lerp(pos,p+r*2.54f+f*2.04f+V.up*1.68f,q);
   focus=V.Lerp(focus,fishLip*.55f+(p+V.up*.91f)*.45f-V.up*.14f,q);
   fov=Lerp(50,43,q);
  }
  if(phase==CastPhase.Drop||phase==CastPhase.Landed){
   float v=phase==CastPhase.Landed?1:RodEase(t,0,.95f);
   V outside=(creel.position-p).normalized;
   pos=V.Lerp(p+r*2.54f+f*2.04f+V.up*1.68f,TankSurface+V.up*1.98f+outside*.54f-f*.46f,v);
   focus=V.Lerp(fishLip*.55f+(p+V.up*.91f)*.45f-V.up*.14f,TankSurface+V.up*(c.species>=9?.19f:0),v);
   fov=43;
  }
  if(bucketMenu){
   V outboard=creel.position-fishOrigin;outboard.y=0;outboard.Normalize();
   V camRight=V.Cross(V.up,-outboard);
   focus=TankSurface+camRight*.93f;
   pos=focus+V.up*2.58f+outboard*.68f;fov=44;
  }
  if(close>0){
   pos=V.Lerp(pos,waterHit+V.up*2.26f-f*2.48f+r*.88f,close);
   focus=V.Lerp(focus,waterHit-V.up*.025f,close);fov=Lerp(fov,37,close);
  }
  float blend=1-Exp(-Min(.08f,Time.deltaTime)*13f);
  cam.transform.position=V.Lerp(lastRodEye,pos,blend);
  lastRodEye=cam.transform.position;
  lastRodFocus=V.Lerp(lastRodFocus,focus,blend);
  cam.transform.LookAt(lastRodFocus);
  cam.fieldOfView=Lerp(cam.fieldOfView,fov,blend);
  if(fishShake>0)cam.transform.position+=V.up*(Sin(74*fishShake)*fishShake*.17f);
 }
 V lastRodEye,lastRodFocus;
}
