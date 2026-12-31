#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Invoked by the isolated SkyportFastPreview runner. Use the real mine,
 // rig, controls and damage ledger. Only the test target's health is raised.
 void PreviewIai(){
  PreviewAssert(checking&&!shared&&SkyportLocalQAAllowed()!=0,"Offline editor only");
  foreach(int hz in new[]{15,30,60,120}){
   CheckBareCuts(hz);
   CheckIaiCast(IaiMove.Draw,hz);
   CheckIaiCast(IaiMove.Draw,hz,follow:true);
   CheckIaiCast(IaiMove.Draw,hz,follow:true,repeat:true);
   CheckIaiCast(IaiMove.Draw,hz,follow:true,repeat:true,stock:true);
   CheckIaiCast(IaiMove.Moon,hz);
   CheckIaiCast(IaiMove.Flash,hz);
   CheckIaiCast(IaiMove.Flash,hz,follow:true);
  }
  CheckIaiCast(IaiMove.Draw,60,follow:true,ordinary:true);
  CheckIaiCast(IaiMove.Draw,60,follow:true,timed:true,stock:true);
  CheckIaiCast(IaiMove.Draw,60,follow:true,quiet:true);
  CheckIaiMiss();
  for(int cut=1;cut<5;cut++)CheckBareCuts(60,cut);
  CheckIaiCast(IaiMove.Flash,60,quiet:true);
  CheckFlashLock();
  CheckIaiCast(IaiMove.Flash,60,backward:true);
  CheckIaiCast(IaiMove.Flash,60,ordinary:true);
  CheckIaiCast(IaiMove.Moon,60,ordinary:true);
  CheckIaiCast(IaiMove.Flash,60,armor:true);
  CheckIaiCast(IaiMove.Draw,60,earlyRelease:true);
  // Cancel a charged windup with a menu, then switch weapons.
  Strike();Tick(.06f,Vector2.zero,true,true);
  PreviewAssert(act==Act.Iai&&iaiMove==IaiMove.Moon,"Charge unavailable");
  page=1;Tick(.016f,Vector2.zero,false,true);PaintIaiLight();page=0;
  PreviewAssert(!IaiBusy&&act!=Act.Iai,"Menu left an active cut");
  CheckIaiWall();
  EquipWeapon("");
  PreviewAssert(!UsingIai&&Shader.GetGlobalFloat(iaiShadeId)==0&&Shader.GetGlobalVector(iaiKeyId).w==0,"Residual katana light");
  Debug.Log("IAI_PASS 32 casts, lock, retarget, no-target, wall, cancel and unequip");
 }
 void CheckFlashLock(){
  if(InQuarry)ExitQuarry("Test lock");
  Katana.equipped=IaiId;Katana.reduceEffects=false;
  ResetIai();Play(Act.Idle,0);autoFight=false;page=0;
  Mob first=PrepareGaleQA(1);
  Mob[] all=quarryEnemies;
  V start=hero.position;
  quarryEnemies=System.Array.Empty<Mob>();
  Katana.intent=IntentMax;
  RequestFlash();Tick(.04f,Vector2.zero,false,true);
  PreviewAssert(act!=Act.Iai&&Katana.intent==IntentMax&&hero.position==start&&iaiFlashRequest<=0,"Empty cast");
  quarryEnemies=new[]{first};
  V p=first.obj.position;
  bool placed=false;
  for(int j=0;j<24;j++){
   V axis=Quaternion.AngleAxis(15*j,V.up)*V.forward;
   V from=NaturalEncounterPoint(p+axis*5.1f);
   if(Flat(from-p).magnitude<4.2f||!IaiClear(from,p))continue;
   hero.SetPositionAndRotation(from,Quaternion.LookRotation(axis));placed=true;break;
  }
  PreviewAssert(placed,"Long blink fixture");
  first.hp=1;first.stun=4;
  var other=all[1];other.stun=4;other.hp=100;
  V outward=Flat(p-hero.position).normalized;
  other.center=other.obj.position=NaturalEncounterPoint(p+outward*2.6f);
  quarryEnemies=new[]{other,first};
  RequestFlash();Tick(.016f,new Vector2(1,0),false,true);
  PreviewAssert(iaiMark==first&&Flat(hero.position-p).magnitude<2.4f&&iaiDash>2.5f,"Wrong nearest or no first-step teleport");
  for(int i=0;i<48&&other.hp==100;i++)Tick(.016f,Vector2.zero,false,true);
  PreviewAssert(first.hp==0&&other.hp<100&&iaiMark==other,"Lost second target");
  quarryEnemies=System.Array.Empty<Mob>();
  int seen=iaiBeat;
  for(int i=0;i<70;i++)Tick(.016f,Vector2.zero,false,true);
  PreviewAssert(iaiBeat==seen&&act==Act.Idle,"Attacked air after last kill");
  quarryEnemies=all;
  Debug.Log("IAI_LOCK_PASS far + backward + stick, no-target refund, retarget and stop");
 }
 void CheckIaiWall(){
  V p=hero.position;
  Mob target=quarryEnemies[0];
  for(int i=0;i<24;i++){
   V dir=Quaternion.AngleAxis(i*15,V.up)*V.forward;
   float reach=IaiLimit(p,dir,8);
   if(reach<2.6f||reach>=8)continue;
   V victim=NaturalEncounterPoint(p+dir*(reach-.41f));
   V start=NaturalEncounterPoint(victim-dir*2.11f);
   if(!IaiClear(start,victim)||IaiLimit(victim,dir,1.32f)>.74f)continue;
   target.obj.position=target.center=victim;hero.position=start;
   iaiFacing=dir;iaiBlinks=0;
   if(!IaiLanding(target,out V land))continue;
   PreviewAssert(StartFlashAt(target,land,0),"Wall approach failed");
   PreviewAssert(iaiBlinks==0&&V.Dot(victim-hero.position,dir)>.77f&&IaiClear(start,hero.position),"Blink passed through wall");
   ResetIai();return;
  }
  throw new System.InvalidOperationException("No blocked crossing found in entrance cave");
 }
 void CaptureBareCut(int cut,string phase,V focus,string prefix="cut",bool gameCamera=false){
  string dir=System.Environment.GetEnvironmentVariable("SKYPORT_FAST_OUTPUT");
  if(string.IsNullOrEmpty(dir))return;
  // Multiple simulation samples share one Editor frame. Bake now so
  // camera.Render cannot reuse the first pose's GPU skinning buffer.
  var skin=(SkinnedMeshRenderer)playerSkin;
  var baked=new Mesh();
  var proxy=new GameObject("Iai QA pose");
  proxy.transform.SetParent(skin.transform,false);
  skin.BakeMesh(baked);
  proxy.AddComponent<MeshFilter>().sharedMesh=baked;
  proxy.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
  bool enabledBefore=skin.enabled;
  var old=cam.targetTexture;var active=RenderTexture.active;
  V pos=cam.transform.position;var rot=cam.transform.rotation;
  int w=prefix.StartsWith("draw")?960:640;
  var rt=RenderTexture.GetTemporary(w,w*5/8,24);
  var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
  try{
   skin.enabled=false;
   cam.targetTexture=rt;
   if(!gameCamera){
    cam.transform.position=focus+new V(-1.50f,1.51f,-4.21f);
    cam.transform.LookAt(focus);
   }
   cam.Render();RenderTexture.active=rt;
   tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
   System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,$"{prefix}-{cut+1}-{phase}.png"),tex.EncodeToPNG());
  }finally{
   cam.targetTexture=old;RenderTexture.active=active;cam.transform.SetPositionAndRotation(pos,rot);
   skin.enabled=enabledBefore;proxy.SetActive(false);Destroy(proxy);Destroy(baked);
   RenderTexture.ReleaseTemporary(rt);Destroy(tex);
  }
 }
 void PreviewIaiOpening(){
  string take=System.Environment.GetEnvironmentVariable("IAI_TAKE");
  PreviewAssert(checking&&!shared&&SkyportLocalQAAllowed()!=0,"Offline editor only");
  CheckIaiOpening(60,take);
  foreach(int hz in new[]{15,30,120})CheckIaiOpening(hz,null);
  CheckIaiOpening(60,null,false);
  CheckIaiCast(IaiMove.Draw,60,earlyRelease:true);
 }
 void CheckIaiOpening(int hz,string take,bool bare=true){
  if(InQuarry)ExitQuarry("First cut");
  Katana.equipped=IaiId;Katana.bareIai=bare;Katana.reduceEffects=false;Katana.intent=0;
  page=0;inspect=hidden=autoFight=false;orbit=time=lift=freeze=cool=0;velocity=V.zero;hp=100;Halt();
  ResetIai();ResetImpactVfx();Play(Act.Idle,0);
  var m=PrepareGaleQA(1);
  foreach(var other in quarryEnemies){other.stun=12;other.cool=99;other.shove=V.zero;}
  V origin=NaturalEncounterPoint(m.obj.position+new V(-1.41f,0,-.63f));
  hero.SetPositionAndRotation(origin,Quaternion.LookRotation(Flat(m.obj.position-origin)));
  float dt=1f/hz;
  void Step(bool held){
   time+=dt;Meter(dt);Tick(dt,Vector2.zero,held,true);Follow();PaintIaiLight();TickImpactVfx(dt);
  }
  for(int i=0;i<hz/3;i++)Step(false);
  V focus=V.Lerp(hero.position,m.obj.position,.52f)+V.up*.88f;
  V eye=focus+new V(.60f,.41f,-3.56f);
  V Sole(Transform foot)=>foot.TransformPoint(mineSoleMarkers[1]);
  V from=Sole(galeFootL),land=V.zero;
  int prior=m.hp;bool struck=false;float slip=0,slide=0,turn=0,lens=0,fov=cam.fieldOfView;
  var rotation=cam.transform.rotation;
  var log=new System.Text.StringBuilder();
  for(int i=0;i<hz*6/5;i++){
   int f=i-hz/6;
   if(f==0)Strike();
   float clock=current.t;
   Step(f>=0&&f<hz/20);
   if(!struck&&m.hp<prior){
    struck=true;
    PreviewAssert(OpeningDraw&&m.iaiRecoilTime>0&&Abs(freeze+dt-(current.t-clock)-iaiStopsTime[0])<.001f,"Draw contact timing");
   }
   if(act==Act.Iai){
    IaiLensIn(cam);lens=Max(lens,Abs(cam.fieldOfView-fov));IaiLensOut(cam);
    turn=Max(turn,Quaternion.Angle(rotation,cam.transform.rotation));
    float beat=current.t-iaiContact;
    if(beat<.065f)slip=Max(slip,Flat(Sole(galeFootL)-from).magnitude);
    if(beat>=-.017f&&beat<.246f){
     if(land==V.zero)land=Sole(galeFootR);
     slide=Max(slide,Flat(Sole(galeFootR)-land).magnitude);
    }
   }
   if(!string.IsNullOrEmpty(take)){
    log.AppendLine($"{f} t={current.t:F3} hp={m.hp} freeze={freeze:F3} root={hero.position-origin:F3} L={Sole(galeFootL)-origin:F3} R={Sole(galeFootR)-origin:F3} hip={galeHip.position-origin:F3} tip={iaiSteel.TransformPoint(IaiTip)-origin:F3}");
    CaptureBareCut(0,i.ToString("D3"),focus,"drawPlay"+take,true);
    V original=cam.transform.position;var angle=cam.transform.rotation;
    cam.transform.position=eye;cam.transform.LookAt(focus);
    CaptureBareCut(0,i.ToString("D3"),focus,"draw"+take,true);
    cam.transform.position=focus+new V(2.18f,.97f,-2.73f);cam.transform.LookAt(focus-V.right*.28f);
    CaptureBareCut(0,i.ToString("D3"),focus,"drawAngle"+take,true);
    cam.transform.SetPositionAndRotation(original,angle);
   }
  }
  if(!string.IsNullOrEmpty(take))System.IO.File.WriteAllText(System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("SKYPORT_FAST_OUTPUT"),take+".txt"),log.ToString());
  Debug.Log($"DRAW_ONLY hz={hz} dmg={prior-m.hp} travel={Flat(hero.position-origin).magnitude:F3} rear={slip:F3} front={slide:F3} turn={turn:F2} lens={lens:F2} bare={bare}");
  PreviewAssert(struck&&prior-m.hp==1&&Katana.intent==1&&act==Act.Idle,"First draw");
  PreviewAssert(land!=V.zero&&slip<.01f&&slide<.01f,"Draw foot slid during support");
  PreviewAssert(Abs(Flat(hero.position-origin).magnitude-iaiStrides[0])<.005f,"Draw travel");
  PreviewAssert(turn<.05f&&lens==0,"Camera moved during opening draw");
 }
 float SupportHeight()=>Min(galeFootL.position.y-HammerFloor(galeFootL.position),galeFootR.position.y-HammerFloor(galeFootR.position));
 void CheckBareCuts(int hz,int count=5){
  if(InQuarry)ExitQuarry("Bare cuts");
  Katana.equipped=IaiId;Katana.bareIai=true;Katana.intent=0;
  page=0;inspect=hidden=autoFight=false;orbit=time=lift=freeze=cool=0;velocity=V.zero;hp=100;Halt();
  ResetIai();ResetImpactVfx();Play(Act.Idle,0);
  var target=PrepareGaleQA(1);
  foreach(var m in quarryEnemies){m.stun=12;m.cool=99;m.shove=V.zero;}
  V focus=target.obj.position+V.up*1.1f;
  hero.position=NaturalEncounterPoint(target.obj.position-hero.forward*1.42f);
  int hp0=target.hp,seen=0,queued=0,last=-1;
  float dt=1f/hz,path=0;
  V start=hero.position;
  bool windup=false;
  Strike();
  string recording=System.Environment.GetEnvironmentVariable("SPEAR_CAPTURE");
  for(int i=0;i<hz*4;i++){
   V from=hero.position;
   if(seen>queued&&current.t>=iaiContact+.069f){
    if(seen<count)Strike();
    else if(hz==60){Strike();rollRequest=.15f;}
    if(hz==60&&count==5)CaptureBareCut(seen-1,"c",focus);
    queued++;
   }
   float clock=current.t;
   time+=dt;Meter(dt);Tick(dt,Vector2.zero,false,true);Follow();PaintIaiLight();TickImpactVfx(dt);
   if(hz==60&&count==5&&i%2==0&&!string.IsNullOrEmpty(recording))
    CaptureBareCut(0,(i/2).ToString("D3"),V.zero,recording+"iai",true);
   PreviewAssert(!iaiLightActive&&!iaiCrestRenderer.enabled&&!impactRenderer.enabled&&iaiPunch==0&&iaiStorm.seconds==0,"Bare FX leak");
   if(queued==count&&hz==60){
    PreviewAssert(act==Act.Roll&&attackRequest<=0&&!iaiDrawWave.live,"Dodge lost to combo");
    Debug.Log($"IAI_CANCEL_PASS {count}");break;
   }
   if(act!=Act.Iai)break;
   PreviewAssert(SupportHeight()<.185f,"Both katana feet left the floor");
   if(last!=iaiCut){last=iaiCut;path=0;start=from;windup=false;}
   path+=Flat(hero.position-from).magnitude;
   if(!windup&&hz==60&&count==5&&current.t>=iaiContact-.136f){CaptureBareCut(last,"a",focus);windup=true;}
   if(target.hp==hp0-seen)continue;
   float net=Flat(hero.position-start).magnitude;
   float stop=freeze+dt-(current.t-clock);
   PreviewAssert(Abs(stop-iaiStopsTime[last])<.001f,"Contact stop timing");
   if(count==5)Debug.Log($"IAI_CUT {hz} #{last+1} path={path:F2} net={net:F2} stop={stop:F3} hp={target.hp} foot={SupportHeight():F2}");
   PreviewAssert(last==seen&&target.hp==hp0-seen-1&&target.iaiRecoilTime>0&&target.stun>0,"Wrong victim response");
   PreviewAssert(last==0?net>.18f&&net<.40f:net>(last==2?2f:last==3?.92f:.61f),"Insufficient displacement");
   PreviewAssert(hz<60||freeze>0,"Missing stop");
   if(hz==60&&count==5)CaptureBareCut(last,"b",focus);
   seen++;
  }
  PreviewAssert(seen==count&&Katana.intent==count,"Incomplete bare chain");
  Katana.bareIai=false;cool=rollRecovery=0;Play(Act.Idle,0);
 }
 void CheckIaiMiss(){
  if(InQuarry)ExitQuarry("Empty room");
  Katana.equipped=IaiId;Katana.reduceEffects=false;Katana.intent=0;
  ResetIai();Play(Act.Idle,0);PrepareGaleQA(1);
  var saved=quarryEnemies;quarryEnemies=System.Array.Empty<Mob>();
  try{
   const float dt=1f/60;
   int taps=0;
   for(int i=0;i<175;i++){
    if(taps<5&&i>=taps*19){Strike();taps++;}
    time+=dt;Meter(dt);Tick(dt,Vector2.zero,false,true);Follow();PaintIaiLight();
    PreviewAssert(iaiPunch==0&&iaiStorm.seconds==0&&freeze==0&&Katana.intent==0,"Miss triggered hit feedback");
   }
   PreviewAssert(iaiCut==4&&act==Act.Idle,"Miss did not complete all five cuts");
  }finally{quarryEnemies=saved;}
 }
 void CheckIaiCast(IaiMove move,int hz,bool quiet=false,bool backward=false,bool earlyRelease=false,bool ordinary=false,bool armor=false,bool follow=false,bool repeat=false,bool timed=false,bool stock=false){
  if(InQuarry)ExitQuarry("Next test");
  Katana.equipped=IaiId;Katana.reduceEffects=quiet;
  bool rush=move==IaiMove.Flash,full=move==IaiMove.Moon;
  Katana.intent=rush?IntentMax:0;
  page=0;inspect=hidden=autoFight=false;orbit=time=lift=freeze=0;velocity=V.zero;hp=100;Halt();
  ResetIai();ResetImpactVfx();Play(Act.Idle,0);
  var target=PrepareGaleQA(1,armor);
  if(stock)PreviewAssert(target.hp==16&&!target.Heavy,"Stock crawler health or class");
  else if(ordinary)target.hp=3; // Low-health kill regression.
  else if(!armor)target.hp=100;
  float[] travel=new float[5];
  if(rush&&ordinary)quarryEnemies=new[]{target};
  int initialHp=target.hp;
  foreach(var m in quarryEnemies){m.stun=12;m.cool=99;m.shove=V.zero;}
  if(stock||ordinary&&(rush||follow)){target.stun=0;target.cool=.7f;}
  if(!rush)hero.position=NaturalEncounterPoint(target.obj.position-hero.forward*1.42f);
  if(backward)hero.rotation=Quaternion.LookRotation(-hero.forward);
  orbit=hero.eulerAngles.y-32;
  Play(Act.Idle,0);Sample(0,1);Follow();
  var rotation=cam.transform.rotation;
  float yaw=orbit,fov=cam.fieldOfView,dt=1f/hz;
  if(rush)RequestFlash();else Strike();
  bool counted=false,wind=false,storm=false,flashSeen=false,tilted=false,released=false,stagger=false;
  float chase=0,flank=0,peak=0,maxTurn=0,low=fov,high=fov,maxStep=0;
  int inputs=0,passes=0,links=rush?5:ordinary?2:stock&&repeat?14:repeat?12:4;
  int frames=CeilToInt((full?4:stock?9f:repeat?7.5f:follow?6.6f:rush?2.8f:earlyRelease?1.7f:1.05f)*hz);
  for(int i=0;i<frames;i++){
   V from=hero.position;
   // Fixed time button presses independent of damage and contact timing.
   if(timed&&inputs<4&&time>=.27f+.35f*inputs){Strike();inputs++;}
   if(!timed&&follow&&inputs<links&&target.hp==(rush?83:initialHp-1)-inputs&&act==Act.Iai&&current.t>=(iaiMove==IaiMove.Flash?IaiFinal+.15f:iaiContact+.04f)){
    Strike();inputs++;
   }
   time+=dt;iaiDelta=0;Meter(dt);
   Tick(dt,Vector2.zero,full&&!released||earlyRelease&&time<.58f||timed&&time<.085f,true);
   if(full&&current.t>=IaiFull)released=true;
   Follow();PaintIaiLight();TickImpactVfx(iaiDelta);
   wind|=iaiWind&&iaiWind.enabled;storm|=iaiStorm.seconds>0;
   peak=Max(peak,target.air);
   if(act==Act.Iai&&iaiMove==IaiMove.Draw){
    travel[iaiCut]+=Flat(hero.position-from).magnitude;
    chase=Max(chase,SupportHeight());
    if(iaiCut==2&&iaiPass.active&&iaiPass.progress>=1&&!counted){
     PreviewAssert(V.Dot(Flat(hero.position-target.obj.position),iaiPass.axis)>.45f,"Did not cross target");
     passes++;counted=true;
    }
    if(iaiCut!=2)counted=false;
    if(iaiCut==3)flank+=Abs(V.Dot(hero.right,hero.position-from));
   }
   maxStep=Max(maxStep,Flat(hero.position-from).magnitude);
   if(iaiMove==IaiMove.Flash&&Flat(hero.position-from).magnitude>1.7f&&
      V.Dot(Flat(from-target.obj.position),Flat(hero.position-target.obj.position))<0)passes++;
   if(follow&&target.hp<(rush?100:initialHp-1)&&target.hp>(rush?78:initialHp-1-links))PreviewAssert(target.iaiFlight,"Air combo dropped at "+target.hp);
   IaiLensIn(cam);low=Min(low,cam.fieldOfView);high=Max(high,cam.fieldOfView);IaiLensOut(cam);
   stagger|=target.iaiFlight&&target.stun>0&&target.hp>0;
   PreviewAssert(orbit==yaw&&cam.fieldOfView==fov,"Player view changed");
   maxTurn=Max(maxTurn,Quaternion.Angle(cam.transform.rotation,rotation));
   tilted|=maxTurn>.35f;
   flashSeen|=iaiPunch>0;
   if(quiet)PreviewAssert(Shader.GetGlobalVector(iaiKeyId).w==0&&Shader.GetGlobalFloat(iaiShadeId)==0,"Reduced effects lit the mine");
  }
  string id=$"{move} {hz} Hz quiet={quiet} backward={backward} early={earlyRelease} ordinary={ordinary} armor={armor} link={inputs}";
  Debug.Log($"IAI_CAST {id} hp={target.hp} maxStep={maxStep:F3} crosses={passes} support={chase:F3} flank={flank:F3} peak={peak:F3} turn={maxTurn:F1} lens={low:F2}/{high:F2}");
  Debug.Log($"IAI_ROOT stock={stock} {travel[0]:F2}/{travel[1]:F2}/{travel[2]:F2}/{travel[3]:F2}/{travel[4]:F2}");
  if(follow&&!rush&&!ordinary)PreviewAssert(travel[0]>.18f&&travel[0]<.4f&&travel[1]>.64f&&travel[3]>1.05f&&travel[4]>.76f,"Stationary combo "+id);
  PreviewAssert(act==Act.Idle&&iaiMove==(follow?IaiMove.Draw:move)&&!iaiLightActive&&!iaiMoonLive&&freeze<=0,"Recovery "+id);
  PreviewAssert(wind==((rush||follow)&&!quiet)&&storm==((rush||follow&&!ordinary)&&!quiet&&!armor)&&(!iaiWind||!iaiWind.enabled)&&iaiStorm.seconds==0,"Storm visibility "+id);
  PreviewAssert(!rush||follow||iaiBeat==(ordinary?3:13),"Dropped beat "+id);
  PreviewAssert(target.hp==(armor?initialHp:ordinary?0:follow?(rush?78:initialHp-1-links):rush?83:full?96:99)&&Katana.intent==(follow?(rush?5:links+1):rush||full?0:1),"Damage or intent "+id);
  PreviewAssert(maxStep<=(rush||follow?5.1f:full?.691f:1.5f)&&maxStep>0,"Travel "+id);
  if(stock&&repeat)PreviewAssert(target.hp==1&&Katana.intent==IntentMax,"Could not fill intent on one crawler");
  if(follow&&!ordinary)PreviewAssert(chase<.185f&&flank>.26f,"Lost ground support or footwork "+id);
  if(follow)PreviewAssert(iaiCut==(ordinary||stock&&repeat?2:4)&&passes==(rush?5:stock&&repeat?4:repeat?3:1),"Missing combo "+id);
  else if(rush&&!armor)PreviewAssert(passes==(ordinary?2:4),"Wrong crossing count "+id);
  PreviewAssert(flashSeen&&(follow||rush||full)?low<fov&&high>fov:low==fov&&high==fov,"Iris pulse "+id);
  PreviewAssert(flashSeen==(!quiet&&!armor)&&(!rush||tilted!=quiet),"Camera feedback "+id);
  PreviewAssert(Quaternion.Angle(cam.transform.rotation,rotation)<.1f,"Camera did not return "+id);
  PreviewAssert(target.air==0&&!target.iaiFlight&&!target.crawlerLaunch,"Did not land "+id);
  if(ordinary&&(rush||follow))PreviewAssert(stagger&&target.down>0,"Missing launch or defeat "+id);
  PreviewAssert((peak>(ordinary?.4f:.70f))==((full||rush||follow)&&!armor),"Air trajectory "+id);
 }
}
#endif
