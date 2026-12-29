using System;
using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 [Serializable] public class FishSave {
  public int[] fish=new int[3];
  public long lastCatchMs;
  public int rodRank; // 0=starter, 1 and 2 are purchased upgrades
 }
 static readonly int[] FishPrices={3,5,8};
 static readonly int[] RodPrices={12,30};
 static bool UpgradeRod(FishSave bag,ref float cash){
  int r=bag.rodRank;
  if(r<0||r>=RodPrices.Length||cash<RodPrices[r])return false;
  cash-=RodPrices[r];bag.rodRank++;return true;
 }
 static readonly string[] FishNames={"沙丁鱼","海鲈","金枪鱼"};
 enum CastPhase { Idle, Charge, Flight, Wait, Bite, Reel, Landed, Lost }
 sealed class FishingCast {
  public CastPhase phase;
  public int species,rodRank;
  public int TargetSpecies=>power<.4f-.07f*rodRank?0:power<.78f-.10f*rodRank?1:2;
  public float elapsed,power,tension,progress;
  public string failure;
  float delay;
  public float Window=>1.55f-.22f*species;
  public void Cancel(){phase=CastPhase.Idle;}
  void Enter(CastPhase next){phase=next;elapsed=0;}
  void Lose(string why){failure=why;Enter(CastPhase.Lost);}
  public void Step(float dt,bool held,float waitSeconds){
   elapsed+=dt;
   switch(phase){
    case CastPhase.Idle:
     if(held){power=progress=tension=0;Enter(CastPhase.Charge);}
     break;
    case CastPhase.Charge:
     power=Math.Min(1,elapsed/1.5f);
     if(!held){
      species=TargetSpecies;
      delay=waitSeconds;Enter(CastPhase.Flight);
     }
     break;
    case CastPhase.Flight:
     if(held)Lose("抛竿时收线了");
     else if(elapsed>=.48f)Enter(CastPhase.Wait);
     break;
    case CastPhase.Wait:
     if(held)Lose("提竿太早了");
     else if(elapsed>=delay)Enter(CastPhase.Bite);
     break;
    case CastPhase.Bite:
     if(elapsed>=Window)Lose("错过了咬钩时机");
     else if(held){tension=.45f;Enter(CastPhase.Reel);}
     break;
    case CastPhase.Reel:
     float ease=1-.13f*rodRank;float pull=(float)Math.Sin(elapsed*(3+species))*.11f*ease;
     tension+=dt*((held?.42f+species*.13f:-.34f-species*.08f)*ease+pull);
     if(tension>=1)Lose("张力过高，断线了");
     else if(tension<=0)Lose("鱼线太松，鱼脱钩了");
     else if(held){
      progress+=dt*(1+.08f*rodRank)/(1.9f+species*.55f);
      if(progress>=1)Enter(CastPhase.Landed);
     }
     break;
   }
  }
  public bool Collect(FishSave bag,long now){
   if(phase!=CastPhase.Landed)return false;
   Cancel();
   if(bag.fish[species]>=9999||now-bag.lastCatchMs<4000)return false;
   bag.fish[species]++;bag.lastCatchMs=now;
   return true;
  }
 }
 static bool SellFish(FishSave bag,int index,ref float cash){
  if(index<0||index>=3||bag.fish[index]<=0||cash>9999999-FishPrices[index])return false;
  bag.fish[index]--;cash+=FishPrices[index];return true;
 }

 readonly FishingCast castLine=new FishingCast();
 Transform fishRod,fishFloat,fishCord;
 V fishOrigin,fishDirection,fishNear,fishFar;
 V fishAimNear,fishAimFar,fishAimRoot;
 int fishAimFrame=-1;
 bool fishAimValid;
 Texture2D fishGlyph;
 const int FishNone=-1,FishMouse=-2,FishKey=-3;
 int fishOwner=FishNone;
 const float FishCatchCooldown=.3f,FishCatchDisplay=2.4f;
 float fishCatchAt=-100f;
 int fishCatchSpecies=-1;
 readonly Texture2D[] fishCatchGlyphs=new Texture2D[3];
 static bool FishCatchLocked(float now,float caughtAt)=>now<caughtAt+FishCatchCooldown;
 bool FishCooling=>FishCatchLocked(Time.unscaledTime,fishCatchAt);
 bool FishingActive=>castLine.phase!=CastPhase.Idle;
 // Use the authored bay/stream surface bounds and reject the physical
 // pier and causeway planks, not just the narrower player navigation lane.
 static bool FishingWater(float x,float z,out float y){
  y=0;
  bool pier=x>=12.7f&&x<=25.15f&&Math.Abs(z+31)<=2.42f;
  bool deck=x>=24.5f&&x<=48.45f&&Math.Abs(z+31)<=2.42f||
   Math.Abs(x-TurnX)<=2.42f&&z>=TurnZ-2.42f&&z<=SouthRoad;
  if(pier||deck||Bridge(x,z))return false;
  if(x>=13.25f&&x<=109f&&z>=-112&&z<=8){
   y=2.73f;return true;
  }
  // Snowmelt: select only the submerged channel, not banks or bridge deck.
  if(z>=-5&&x>=-12.5f&&x<=12.5f&&Bank(x,z)<1.65f&&H(x,z)<.033f){
   y=.07f;return true;
  }
  return false;
 }
 static bool FindFishingAim(V root,V facing,out V near,out V far){
  near=far=V.zero;float best=float.PositiveInfinity;
  for(int i=0;i<16;i++){
   float angle=i*Mathf.PI/8;
   V dir=new V(Mathf.Sin(angle),0,Mathf.Cos(angle));
   for(float d=.6f;d<=2.65f;d+=.25f){
    V q=root+dir*d;
    if(!FishingWater(q.x,q.z,out float y)||Math.Abs(root.y-y)>2.1f)continue;
    // Start 35cm farther out so the floater and reel remain in water.
    V a=q+dir*.35f;
    if(!FishingWater(a.x,a.z,out y))continue;a.y=y;
    V b=a;
    for(float span=.25f;span<=4.5f;span+=.25f){
     V next=a+dir*span;
     if(!FishingWater(next.x,next.z,out float wy)||Math.Abs(wy-y)>.2f)break;
     next.y=wy;b=next;
    }
    if(V.Distance(a,b)<.75f)break;
    float cost=d-.18f*V.Dot(facing,dir)-.05f*V.Distance(a,b);
    if(cost<best){best=cost;near=a;far=b;}
    break;
   }
  }
  return best<float.PositiveInfinity;
 }
 bool AtFishingSpot {
  get {
   if(hero==null||page!=0||inspect||hidden||aboard||walletOpen||walking!=null||
    PrologueActive||InQuarry||CapitalExploring||Inside||!Ready||hp<=0)return false;
   if(!Safe&&ActiveEnemies!=null)foreach(var m in ActiveEnemies)
    if(m!=null&&m.obj&&m.obj.gameObject.activeInHierarchy&&m.hp>0&&m.down<=0&&(m.obj.position-hero.position).sqrMagnitude<25)return false;
   if(fishAimFrame!=Time.frameCount||(hero.position-fishAimRoot).sqrMagnitude>.00001f){
    fishAimFrame=Time.frameCount;fishAimRoot=hero.position;
    fishAimValid=FindFishingAim(hero.position,hero.forward,out fishAimNear,out fishAimFar);
   }
   return fishAimValid;
  }
 }
 Rect FishButton=>Handheld?new Rect(W-attackPos.x-92,Ht-attackPos.y-92,184,184):new Rect(W-308,Ht-59,92,38);
 Rect FishExit=>Handheld?new Rect(W-203,Ht-434,178,48):new Rect(W-207,Ht-114,178,43);
 void CancelFishing(){
  fishOwner=FishNone;castLine.Cancel();
  if(fishRod!=null){
   fishRod.gameObject.SetActive(false);
   fishFloat.gameObject.SetActive(false);
   fishCord.gameObject.SetActive(false);
  }
 }

 // Capture one press until release, even if the finger slides off the button.
 bool FishInput(out bool held){
  held=false;
  if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.X))return false;
  bool seen=false;
  for(int i=0;i<Input.touchCount;i++){
   Touch t=Input.GetTouch(i);
   if(t.phase==TouchPhase.Began){
    Vector2 pos=MapTouch(t.position);
    if(FishingActive&&FishExit.Contains(pos))return false;
    if(fishOwner==FishNone&&FishButton.Contains(pos))fishOwner=t.fingerId;
   }
   if(fishOwner!=t.fingerId)continue;
   if(lookFinger==fishOwner)lookFinger=-1;
   if(t.phase==TouchPhase.Canceled)return false;
   seen=true;held=t.phase!=TouchPhase.Ended;
  }
  if(fishOwner>=0&&!seen)return false;
  if(Input.touchCount==0&&Time.unscaledTime>=touchUntil&&Input.GetMouseButtonDown(0)){
   Vector2 pos=MapTouch(Input.mousePosition);
   if(FishingActive&&FishExit.Contains(pos))return false;
   if(fishOwner==FishNone&&FishButton.Contains(pos))fishOwner=FishMouse;
  }
  if(fishOwner==FishNone&&Input.GetKeyDown(KeyCode.F))fishOwner=FishKey;
  if(fishOwner==FishMouse)held=Input.GetMouseButton(0);
  if(fishOwner==FishKey)held=Input.GetKey(KeyCode.F);
  if(!held)fishOwner=FishNone;
  return true;
 }
 void FishingTick(float dt){
  if(!AtFishingSpot||FishingActive&&((hero.position-fishOrigin).sqrMagnitude>.25f||blade.gameObject.activeSelf)){
   if(FishingActive)CancelFishing();
   return;
  }
  // Discard presses during the lock; a held finger cannot start the next cast.
  if(FishCooling){
   fishOwner=FishNone;
#if SKYPORT_LOCAL_QA
   bool pressed=Input.GetKeyDown(KeyCode.F)||Input.GetMouseButtonDown(0);
   for(int t=0;t<Input.touchCount;t++)
    if(Input.GetTouch(t).phase==TouchPhase.Began&&FishButton.Contains(MapTouch(Input.GetTouch(t).position)))pressed=true;
   if(pressed)Debug.Log(System.FormattableString.Invariant($"FISH_CATCH cooldown-blocked age={Time.unscaledTime-fishCatchAt:F3}"));
#endif
   return;
  }
  if(!FishInput(out bool held)){
   if(FishingActive){CancelFishing();Talk("已收起鱼竿");}
   return;
  }
  if(!FishingActive){
   if(!held)return;
   if(blade.gameObject.activeSelf){fishOwner=FishNone;Talk("请先收起武器");return;}
   castLine.rodRank=Mathf.Clamp(life.fishing.rodRank,0,2);fishOrigin=hero.position;fishNear=fishAimNear;fishFar=fishAimFar;
   fishDirection=Flat(fishNear-fishOrigin).normalized;
   PrepareFishingGear();
  }
  hero.rotation=Quaternion.LookRotation(fishDirection);
  var previousPhase=castLine.phase;
  castLine.Step(dt,held,castLine.phase==CastPhase.Charge&&!held?UnityEngine.Random.Range(1.6f,3.8f):0);
  if(castLine.phase==CastPhase.Lost){
   Talk(castLine.failure);CancelFishing();return;
  }
  if(castLine.phase==CastPhase.Landed){
   int i=castLine.species;
   bool caught=castLine.Collect(life.fishing,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
   CancelFishing();
   if(caught){
    fishCatchSpecies=i;fishCatchAt=Time.unscaledTime;
    CatchFishGlyph(i);Persist();
#if SKYPORT_LOCAL_QA
    Debug.Log(System.FormattableString.Invariant($"FISH_CATCH collected species={i} quantity=1 total={life.fishing.fish[i]} time={fishCatchAt:F3}"));
#endif
   }
   else Talk("鱼篓已满或时间异常，已放生");
   return;
  }
  DrawFishingGear();
#if SKYPORT_LOCAL_QA
  if(previousPhase!=castLine.phase)
   Debug.Log(System.FormattableString.Invariant($"FISHING_SYNC phase={castLine.phase} origin={fishOrigin.x:F2},{fishOrigin.z:F2} near={fishNear.x:F2},{fishNear.z:F2} far={fishFar.x:F2},{fishFar.z:F2} direction={fishDirection.x:F3},{fishDirection.z:F3} float={fishFloat.position.x:F2},{fishFloat.position.z:F2} water={FishingWater(fishFloat.position.x,fishFloat.position.z,out _)} power={castLine.power:F3} tension={castLine.tension:F3} progress={castLine.progress:F3}"));
#endif
 }

 void PrepareFishingGear(){
  if(fishRod==null){
   var rod=new Form();
   rod.PropPipe(V.back*.28f,V.forward*.28f,.041f,.035f,Hex(0xa96737));
   rod.PropPipe(V.forward*.28f,V.forward*2.3f,.034f,.011f,Hex(0x24435b));
   for(int k=0;k<5;k++){
    V p=V.forward*(.28f+.49f*k);
    rod.PropPipe(p,p+V.forward*.055f,.039f-.005f*k,.039f-.005f*k,gold);
   }
   rod.RoundProp(new V(0,-.08f,.15f),new V(.055f,.09f,.09f),gold);
   fishRod=rod.Finish("Pier rod",transform,toon);
   var bob=new Form();
   Fit(bob,"Bobber",V.zero);
   fishFloat=bob.Finish("Bite float",transform,toon);
   var cord=new Form();
   cord.PropPipe(V.zero,V.forward,.008f,.008f,cream,5);
   fishCord=cord.Finish("Fishing line",transform,toon);
  }
  fishRod.gameObject.SetActive(true);
 }
 void DrawFishingGear(){
  var c=castLine;
  float flight=c.phase==CastPhase.Flight?Mathf.Clamp01(c.elapsed/.48f):1;
  bool outAtSea=c.phase!=CastPhase.Charge;
  float pitch=outAtSea?Mathf.Lerp(105,18,flight)+c.tension*38:32+73*c.power;
  fishRod.SetPositionAndRotation(blade.parent.position,Quaternion.LookRotation(fishDirection)*Quaternion.Euler(-pitch,0,0));
  fishFloat.gameObject.SetActive(outAtSea);fishCord.gameObject.SetActive(outAtSea);
  if(!outAtSea)return;
  V tip=fishRod.position+fishRod.forward*2.3f;
  float dip=c.phase==CastPhase.Bite?.31f:0;
  V target=V.Lerp(V.Lerp(fishNear,fishFar,.35f+.65f*c.power),fishNear,c.progress);
  V sway=V.Cross(V.up,fishDirection)*(.12f*Mathf.Sin(time*3));
  if(FishingWater(target.x+sway.x,target.z+sway.z,out _))target+=sway;
  target.y+=.043f*Mathf.Sin(time*5)-dip;
  V end=V.Lerp(tip,target,flight)+V.up*(6*flight*(1-flight));
  fishFloat.position=end;
  V line=end-tip;
  fishCord.SetPositionAndRotation(tip,line.sqrMagnitude>.00001f?Quaternion.LookRotation(line):Quaternion.identity);
  fishCord.localScale=new V(1,1,line.magnitude);
 }

 // Original actions use a white silhouette on a translucent disc.
 // Build one reusable, antialiased rod/hook icon in the same visual language.
 Texture2D FishGlyph(){
  if(fishGlyph)return fishGlyph;
  const int n=96;
  fishGlyph=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  var pixels=new Color32[n*n];
  float Segment(Vector2 p,Vector2 a,Vector2 b){
   var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));
  }
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   Vector2 q=new Vector2((x+.5f)/n,(y+.5f)/n);
   float rod=Segment(q,new Vector2(.21f,.22f),new Vector2(.66f,.82f))-.034f;
   float handle=Segment(q,new Vector2(.19f,.19f),new Vector2(.32f,.36f))-.059f;
   float line=Segment(q,new Vector2(.66f,.82f),new Vector2(.76f,.68f))-.012f;
   line=Mathf.Min(line,Segment(q,new Vector2(.76f,.68f),new Vector2(.76f,.36f))-.012f);
   float hook=Mathf.Abs(Vector2.Distance(q,new Vector2(.69f,.36f))-.07f)-.021f;
   if(q.y>.37f)hook=1;
   float edge=Mathf.Min(Mathf.Min(rod,handle),Mathf.Min(line,hook));
   byte alpha=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.5f-edge*n));
   pixels[y*n+x]=new Color32(245,250,244,alpha);
  }
  fishGlyph.SetPixels32(pixels);fishGlyph.Apply(false,true);return fishGlyph;
 }
 // Species-specific native reward glyphs.
 Texture2D CatchFishGlyph(int i){
  if(fishCatchGlyphs[i])return fishCatchGlyphs[i];
  const int n=96;
  var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  var pixels=new Color32[n*n];
  Color back=i==0?Hex(0x7298ad):i==1?Hex(0x687d62):Hex(0x385d83);
  Color belly=i==0?Hex(0xdce7e9):i==1?Hex(0xe2d8b1):Hex(0xa6c5d8);
  float width=i==0?.13f:i==1?.19f:.16f;
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   float u=(x+.5f)/n,v=(y+.5f)/n,dx=(u-.54f)/.34f,dy=(v-.5f)/width;
   float body=(1-Mathf.Sqrt(dx*dx+dy*dy))*width;
   float tail=Mathf.Min(Mathf.Min(u-.075f,.25f-u),(.055f+(.25f-u)*.88f)-Mathf.Abs(v-.5f));
   tail=Mathf.Min(tail,Mathf.Abs(v-.5f)-Mathf.Max(0,.105f-(u-.075f)*.85f));
   float dorsal=Mathf.Min(Mathf.Min(u-.39f,.64f-u),.5f+width+.095f-Mathf.Abs(u-.49f)*.78f-v);
   dorsal=Mathf.Min(dorsal,v-.5f);
   float fin=Mathf.Min(Mathf.Min(u-.42f,.61f-u),v-(.5f-width-.07f+Mathf.Abs(u-.48f)*.6f));
   fin=Mathf.Min(fin,.5f-v);
   float shape=Mathf.Max(body,Mathf.Max(tail,Mathf.Max(dorsal,fin)));
   Color c=Color.Lerp(belly,back,Mathf.Clamp01((v-.5f)/width*.8f+.43f));
   if(body<0)c=back;
   if(i==1&&body>0&&Mathf.Abs(v-.5f)<.085f&&Mathf.Sin(u*52)>.66f)c=Color.Lerp(c,back,.5f);
   if(i==2&&body>0&&Mathf.Abs(v-.5f)<.022f)c=Color.Lerp(c,Hex(0xe5c45d),.7f);
   if(body>0&&new Vector2(u-.77f,v-.54f).sqrMagnitude<.00065f)c=Hex(0x1b2834);
   if(body>0&&new Vector2(u-.773f,v-.547f).sqrMagnitude<.00010f)c=Color.white;
   c.a=Mathf.Clamp01(.5f+shape*n);pixels[y*n+x]=c;
  }
  tex.SetPixels32(pixels);tex.Apply(false,true);fishCatchGlyphs[i]=tex;return tex;
 }
 void DrawFishCatch(Rect a){
  float age=Time.unscaledTime-fishCatchAt;
  if(fishCatchSpecies<0||age>=FishCatchDisplay)return;
  float alpha=Mathf.Min(Mathf.Clamp01(age*15f),Mathf.Clamp01((FishCatchDisplay-age)*5f));
  float x=Mathf.Max(12,a.x-247),y=a.y-14-7*Mathf.SmoothStep(0,1,Mathf.Clamp01(age*6f));
  Rect card=new Rect(x,y,230,70);
  Box(card,new Color(.025f,.065f,.075f,.91f*alpha),11);
  Box(card,new Color(.75f,.65f,.46f,.78f*alpha),11,1);
  var old=GUI.color;GUI.color=new Color(1,1,1,alpha);
  GUI.DrawTexture(new Rect(x+8,y+5,60,60),CatchFishGlyph(fishCatchSpecies),ScaleMode.ScaleToFit);
  GUI.color=old;
  Text(FishNames[fishCatchSpecies]+" ×1",x+73,y+26,21,new Color(.98f,.91f,.73f,alpha),false,150);
  Text("已放入鱼篓",x+73,y+50,14,new Color(.7f,.87f,.81f,alpha),false,150);
 }
 bool DrawFishingControl(){
  if(!AtFishingSpot)return false;
  var c=castLine;Rect a=FishButton,b=FishExit;
  bool held=fishOwner!=FishNone;
  string label="钓鱼",hint=Handheld?"长按选择鱼种 · 松手抛竿":"长按 F 选择鱼种";
  float meter=0;
  switch(c.phase){
   case CastPhase.Charge:meter=c.power;label="抛竿";hint=FishNames[c.TargetSpecies]+" · 蓄力 "+(int)(100*meter)+"%";break;
   case CastPhase.Flight:case CastPhase.Wait:label="等鱼";hint="等待鱼咬钩";break;
   case CastPhase.Bite:label="提竿";hint="咬钩了！";meter=1-c.elapsed/c.Window;break;
   case CastPhase.Reel:label=held?"松手卸力":"按住收线";hint=FishNames[c.species]+"  收线 "+(int)(100*c.progress)+"%";meter=c.tension;break;
  }
  if(FishCooling){held=false;label="冷却";hint="收鱼成功";meter=0;}
  if(Handheld){
   float radius=92*.81f;var disc=new Rect(a.center.x-radius,a.center.y-radius,2*radius,2*radius);
   Color baseColor=FishCooling?new Color(.10f,.13f,.15f,.39f):c.phase==CastPhase.Bite?new Color(.7f,.30f,.11f,.80f):held?new Color(.19f,.39f,.39f,.85f):new Color(.10f,.15f,.18f,.49f);
   Box(disc,baseColor,radius);Box(disc,new Color(.9f,.92f,.88f,.45f),radius,1.4f);
   GUI.DrawTexture(new Rect(disc.center.x-radius*.65f,disc.center.y-radius*.65f,radius*1.3f,radius*1.3f),FishGlyph());
   Text(label,disc.x,disc.yMax-16,17,cream,true,disc.width);
   Rect status=new Rect(a.x-25,a.y-64,a.width+50,35);
   Box(status,new Color(.027f,.06f,.069f,.68f),12);Text(hint,status.x,status.center.y,16,cream,true,status.width);
   if(FishingActive){Box(new Rect(status.x,status.yMax+3,status.width,6),night,3);Box(new Rect(status.x,status.yMax+3,status.width*Mathf.Clamp01(meter),6),c.phase==CastPhase.Reel&&(meter<.22f||meter>.78f)?hot:mint,3);}
  }else{
   Box(a,held?enamel:new Color(.027f,.06f,.069f,.62f),5);Text("F",a.x+6,a.center.y,15,cream,true,35);Text(label,a.x+39,a.center.y,16,cream,true,51);
   Text(hint,a.x-100,a.y-39,16,cream,true,a.width+200);
   if(FishingActive){Box(new Rect(a.x,a.y-16,a.width,6),night,3);Box(new Rect(a.x,a.y-16,a.width*Mathf.Clamp01(meter),6),c.phase==CastPhase.Reel&&(meter<.22f||meter>.78f)?hot:mint,3);}
  }
  DrawFishCatch(a);
  if(FishingActive){TabSurface(b,"收竿",false,18);}
  else if(Btn(b.x,b.y,b.width,b.height,"鱼篓",false)){page=13;}
  return true;
 }
 void FishBasketPanel(){
  float w=640,h=460,x=(W-w)/2,y=(Ht-h)/2;
  Box(new Rect(0,0,W,Ht),new Color(.015f,.03f,.05f,.52f),0);
  Book(new Rect(x,y,w,h));Text("鱼篓",x+32,y+40,32,cream,false,350);
  if(Btn(x+w-81,y+14,60,54,"×")){page=0;return;}
  for(int i=0;i<3;i++){
   int n=life.fishing.fish[i];float row=y+90+i*76;
   GUI.DrawTexture(new Rect(x+28,row+2,68,56),CatchFishGlyph(i),ScaleMode.ScaleToFit);
   Text(FishNames[i]+"  ×"+n,x+104,row+30,23,cream,false,w-310);
   if(Btn(x+w-232,row,194,58,"出售  "+FishPrices[i]+" 金币",n>0)){
    if(SellFish(life.fishing,i,ref state.cash)){Talk("卖出 "+FishNames[i]+" +"+FishPrices[i]+" 金币");Persist();}
    else Talk("鱼篓没有可出售的鱼");
   }
  }
  int rank=Mathf.Clamp(life.fishing.rodRank,0,2);
  Box(new Rect(x+20,y+326,w-40,2),new Color(.75f,.65f,.46f,.55f),0);
  Text("鱼竿 "+(rank+1)+" 阶",x+32,y+351,21,cream,false,350);
  Text(rank==2?"最高阶 · 收线更稳定":"升级降低高价值鱼蓄力门槛 · 收线更稳定",x+32,y+380,15,mint,false,350);
  if(rank<2&&Btn(x+w-232,y+342,194,58,"升级 "+RodPrices[rank]+" 金币",state.cash>=RodPrices[rank])){
   if(UpgradeRod(life.fishing,ref state.cash)){Talk("鱼竿已升级至 "+(rank+2)+" 阶");Persist();}
   else Talk("金币不足");
  }else if(rank==2)Text("已满级",x+w-232,y+368,20,mint,true,194);
 }
}