// Actual TideSkill runtime methods + pure state tested with explicit stubs.
// No Unity rendering, animation engine, or real terrain is claimed.
using UnityEngine;
using V=UnityEngine.Vector3;
using Rule=TideSkillRules;
public partial class Pass {
 enum Act { Idle,Combo,TideSkill,Hurt,Recover1,GaleSkill,AirStrike }
 bool UsesSwordSkills=>true;
 float time;
 (V tip,V guard) edgeBefore,edgeNow;
 static float InverseLerp(float a,float b,float t)=>a==b?0:Mathf.Clamp01((t-a)/(b-a));
 void GuardianHealth(Mob m){}
 bool airStrikeHit;float airTime,lift;
 class FrameData { public float t; }
 FrameData current=new();Act act=Act.Idle;bool Ready=>act==Act.Idle;bool Recovering=>act==Act.Recover1;
 bool MineFocused=true,ContinuousMine=true,naturalMine=true,QuarryClear=false;
 int page,chain,impacts,step;float attackRequest,stance,kick;
 V velocity;
 static readonly V MineOrigin=new(220,0,0);readonly Transform transform=new();Transform hero=new(){position=MineOrigin};readonly Transform blade=new(){position=MineOrigin+V.up};
 float wall=99;
 class Boss {public bool beast=true;}
 class Mob { public bool Heavy=>guardian;public Transform obj;public int hp,maxHp,lastSkill,lastImpact,lastDamage;public bool guardian,exposed,crawlerLaunch;public Boss bossRig;public float wetUntil,down,flash,windup,stun,death;public V shove,anchor;public Transform warning;}
 Mob[] ActiveEnemies=Array.Empty<Mob>();
 class Life {public int weaponRank,tideRank;}
 Life life=new();
 int seenHit,seenArmor,flashes,recoils,blocks;
 float freeze;
 void Cue(int id){if(id==11)blocks++;}
 void SkillRecoil(V direction,bool heavy){recoils++;}
 void SkillPush(Mob m,V dir,float amount){m.shove=dir*amount;}
 const int TouchTideSkill=3;
 void FlashTouch(int s){flashes++;}
 // Renderer-only hooks are verified by real Unity QA, not Unity stubs.
 void PaintTideSpectacleCharge(float t){} void PaintTideSpectacleWave(float t,float strength=1){}
 void HideTideSpectacle(){} void ReleaseTideSpectacle(){}
 void HideTideGroundWake(){} void ReleaseTideGroundWake(){} void PaintTideGroundWake(float d,float f){}
 void EmitSkillSpectacleHit(V p,V direction,bool tide){}
 void Play(Act a,float blend){act=a;current.t=0;}
 void Talk(string s){}
 void ManualTrace(string s,int value=0){}
 void Destroy(Material m){} void Destroy(Mesh m){}
 static V Flat(V v)=>new(v.x,0,v.z);
 float MineGroundWorld(V p)=>0;
 bool MineWalkable(float x,float z,bool clear)=>z<wall;
 bool QuarryGuardian(Mob m)=>m.guardian;
 void Tint(Mob m,float a){}
 void EmitImpact(Mob m,int s,bool armor,V? pos=null,bool tide=false){Assert(pos.HasValue,"remote FX uses actual contact");if(armor)seenArmor++;else seenHit++;}
 Mob Create(float x,float z,bool guardian=false,int hp=8,bool exposed=false,float height=0)=>new(){obj=new Transform(){position=MineOrigin+new V(x,height,z)},hp=hp,maxHp=hp,guardian=guardian,bossRig=guardian?new Boss():null,exposed=exposed};
 static int checks;
 static void Assert(bool yes,string message){checks++;if(!yes)throw new Exception("FAIL "+message);}
 void Step(float before,float after,float dt){current.t=after;UpdateTide(dt,before,true);}
 void Cast(){RequestTideSkill();Assert(BeginTide(V.forward),"manual input starts actual skill");Assert(act==Act.TideSkill&&tideCooldown==Rule.RankCooldown(life.tideRank),"actual skill state and cooldown");}
 static void Pure(){
  var s=new TideSkillState();
  Assert(!s.TryBegin(true)&&!s.TryRelease(0,.9f,4.6f),"idle never casts/releases");
  s.Request();Assert(!s.TryBegin(false)&&s.Requested,"buffer survives until eligible");
  s.AgeRequest(.30f);Assert(!s.Requested,"expired input never triggers");
  s.Request();Assert(s.TryBegin(true)&&s.Casting,"ready accepts intent");
  Assert(!s.TryRelease(0,.40f,4.6f),"no premature launch");
  s.InterruptWindup();Assert(!s.TryRelease(.40f,.60f,4.6f)&&s.CooldownLeft>0,"hit interruption consumes cooldown without wave");
  s.Cool(6);s.Request();Assert(s.TryBegin(true),"cooldown really resets");
  Assert(s.TryRelease(.35f,.72f,3.1f),"large frame crossing fires once");
  Assert(!s.TryRelease(.35f,.72f,3.1f),"same release cannot launch twice");
  Assert(s.Advance(.5f,out var a,out var b)&&a==0&&b==3.1f&&!s.WaveActive,"sweep covers skipped frames and stops at first barrier");
  Assert(!s.Advance(.1f,out a,out b),"ended wave cannot hit again");
  Assert(Rule.ContactAt(2.6f,.5f,0,0,3.1f,3.1f),"swept hit valid");
  Assert(!Rule.ContactAt(-.05f,0,0,0,3.1f,3.1f)&&!Rule.ContactAt(3.2f,0,0,0,3.1f,3.1f)&&!Rule.ContactAt(1,1.1f,0,0,3.1f,3.1f)&&!Rule.ContactAt(1,0,2,0,3.1f,3.1f),"range, side, behind and height reject");
  Assert(Rule.RankRange(0)==6.4f&&Math.Abs(Rule.RankRange(1)-7f)<.001f&&Math.Abs(Rule.RankRange(2)-7.6f)<.001f,"ranged projectile reach and training");
  Assert(Rule.ContactAt(6.62f,.2f,0,6.1f,6.4f,6.4f,0,.3f)&&!Rule.ContactAt(7.0f,0,0,6.1f,6.4f,6.4f,0,.3f),"actual body-edge contact not an unlimited hit");
  foreach(float dt in new[]{.08f,1f/24,1f/30,1f/60,1f/120}){
   float t=0,time=0,travel=0;int crosses=0;
   while(t<Rule.Duration){
    float next=t+Rule.PoseStep(t,dt);
    float step=Rule.TravelAt(next)-Rule.TravelAt(t);
    Assert(step>=0&&travel+step<=Rule.Stride+.0001f,"no backwards drift or stride overshoot");
    travel+=step;time+=dt;
    if(Rule.CrossedContact(t,next)){
     crosses++;
     Assert(Math.Abs(time-Rule.FirstStep(next)-Rule.Contact/1.65f)<.0001f,"frame split at actual release");
     Assert(Math.Abs(travel-Rule.Stride)<.0001f,"plant at release");
    }
    t=next;
   }
   Assert(crosses==1&&time<.81f,"single release and recovery");
  }
  Assert(!Rule.CanFollow(.8f,false)&&!Rule.CanFollow(.59f,true)&&Rule.CanFollow(.60f,true),"manual follow requires committed strike");
  Assert(!Rule.ComboCanChain(7f/30,1)&&Rule.ComboCanChain(12f/30,1)&&!Rule.ComboCanChain(21f/30,2)&&Rule.ComboCanChain(26f/30,2)&&Rule.ComboCanChain(54f/30,3),"only committed melee recovery can chain");
  Assert(!Rule.HasEcho(0)&&Rule.HasEcho(1)&&Rule.HasEcho(2)&&Rule.EchoTrail(2)>Rule.EchoTrail(1),"training visual echo is distinct");
  Assert(Rule.Damage(4,true,true)==0&&Rule.Damage(0,false,false)==2&&Rule.Damage(4,true,false)>Rule.Damage(0,true,false),"armor lock and actual weapon progression");
 }
 static void AirReturns(){
  Assert(!Rule.CanReturn(.119f,.35f)&&!Rule.CanReturn(.23f,.39f)&&!Rule.CanReturn(.14f,.74f),"reject early, recovered and late landing inputs");
  foreach(float dt in new[]{1/120f,1/60f,1/30f,.08f}){
   var p=new Pass{act=Act.AirStrike,airTime=.25f,lift=1.1f};
   p.SetupTideWave();p.hero.position+=V.up*p.lift;
   var close=p.Create(.85f,0,height:1.4f);var far=p.Create(6.55f,0);
   var rear=p.Create(-1,0);var side=p.Create(3,1.6f);var high=p.Create(4,0,height:2);
   var armor=p.Create(2,0,true);
   p.ActiveEnemies=new[]{close,far,rear,side,high,armor};
   p.RequestTideSkill();
   Assert(!p.BeginTide(V.right)&&p.tideCooldown==0,"buffer while downstroke is pending");
   while(p.current.t<Rule.AirContact){
    p.current.t+=dt;p.airTime+=dt;p.tideSkill.AgeRequest(dt);
   }
   p.airStrikeHit=true;
   float start=p.current.t;
   Assert(p.BeginTide(V.right)&&p.ReturningBlade&&p.current.t==start&&p.tideCooldown==Rule.Cooldown,"same clip, buffered button, one cooldown");
   while(!p.tideSkill.Released&&p.current.t<.5f){
    float before=p.current.t;p.Step(before,before+dt,dt);
    if(p.current.t<Rule.AirRelease)Assert(p.seenHit==0&&p.tideRenderer.enabled,"gather only until reverse cut");
   }
   Assert(p.tideSkill.Released&&Math.Abs(p.tideSkill.Distance-(p.current.t-Rule.AirRelease)*Rule.WaveSpeed)<.0001f,"subframe release");
   Assert(p.tideRenderer.enabled&&p.tideVertices[12*8+2].y>1.2f,"crest starts up at blade");
   p.act=Act.Idle;p.hero.position+=V.forward*9;
   p.RequestTideSkill();Assert(!p.BeginTide(V.forward),"no second cast after landing");
   for(int i=0;i<80&&p.tideSkill.WaveActive;i++){
    Assert(p.tideRenderer.enabled,"visible until final sweep");
    p.Step(0,0,dt);
    if(p.tideSkill.Distance<6.1f)Assert(far.hp==8,"no early hit");
   }
   Assert(close.hp==6&&far.hp==6&&p.seenHit==2&&p.freeze==0,"air and far targets hit once without arresting player");
   Assert(armor.hp==8&&p.seenArmor==1&&rear.hp==8&&side.hp==8&&high.hp==8,"armor, direction, width and terrain-relative height");
   Assert(p.tideRenderer.enabled&&p.tideVertices[12*8+2].x>MineOrigin.x+6,"crest remains at terminal contact");
   p.Step(0,0,.5f);Assert(!p.tideRenderer.enabled&&p.seenHit==2,"no lingering damage");
  }
  var cancel=new Pass{act=Act.AirStrike,airStrikeHit=true,airTime=.39f};
  cancel.SetupTideWave();cancel.current.t=.14f;cancel.RequestTideSkill();
  Assert(cancel.BeginTide(V.forward),"air windup");
  cancel.Step(.14f,.20f,.06f);cancel.page=1;cancel.Step(.20f,.24f,.04f);
  Assert(!cancel.tideRenderer.enabled&&!cancel.tideSkill.Casting&&!cancel.tideSkill.WaveActive&&cancel.tideCooldown>0,"menu cancels air charge, keeps cooldown");
  var w=new Pass{act=Act.AirStrike,airStrikeHit=true,airTime=.37f,wall=2.1f};
  w.SetupTideWave();w.current.t=.12f;var blocked=w.Create(0,2.22f);
  w.ActiveEnemies=new[]{blocked};w.RequestTideSkill();Assert(w.BeginTide(V.forward),"air cast toward wall");
  w.Step(.25f,.33f,.08f);w.Step(.33f,.50f,.17f);
  Assert(blocked.hp==8&&w.tideSkill.Limit<=2.1f,"wall denies overlapping body behind it");
 }
 public static void Main(){
  Pure();
  var p=new Pass();Resources.NaturalEnabled=true;p.SetupTideWave();Assert(p.tideMesh!=null&&p.tideMesh.triangles.Length==864,"pooled wave mesh created");var a=p.Create(0,.7f);var b=p.Create(.5f,3.5f);var sid=p.Create(1.4f,.7f);var behind=p.Create(0,-1);var high=p.Create(0,.7f,height:2);
  var guardian=p.Create(0,1.0f,true,12);
  p.ActiveEnemies=new[]{a,b,sid,behind,high,guardian};
  p.Cast();p.Step(0,.30f,.30f);Assert(a.hp==8&&p.seenHit==0&&p.tideRenderer.enabled,"blade charge visible but no damage in windup");
  p.Step(.30f,.52f,.22f);Assert(a.hp==6&&guardian.hp==12&&p.seenArmor==1,"actual target hit and armored Boss blocked");
  Assert(p.tideRenderer.enabled&&p.tideMesh.vertices.Length==200,"actual wave mesh populated at contact");
  Assert(sid.hp==8&&behind.hp==8&&high.hp==8&&b.hp==8,"out of lane and distant target not yet hit");
  p.Step(.52f,.90f,.38f);Assert(a.hp==6&&b.hp==6&&guardian.hp==12&&p.seenHit==2,"no double hit and wave advances to second target");
  Assert(p.recoils==1&&p.blocks==1&&p.freeze==.055f,"one stop per multi-target wave, separate armor sound");
  var guard=new Pass();guard.ActiveEnemies=new[]{guard.Create(0,1,true)};guard.Cast();guard.Step(0,.8f,.8f);
  Assert(guard.recoils==0&&guard.freeze==0&&guard.blocks==1,"armor never confirms damage");
  var late=new Pass();late.ActiveEnemies=new[]{late.Create(0,4)};late.Cast();late.Step(0,.48f,.48f);
  late.act=Act.Combo;late.Step(0,.32f,.32f);
  Assert(late.recoils==1&&late.freeze==0,"detached wave cannot stop another action");
  p.RequestTideSkill();p.act=Act.Idle;Assert(!p.BeginTide(V.forward),"cannot spam skill on cooldown");
  p.ResetTideSkill(false);Assert(!p.tideRenderer.enabled,"stage transition hides wave");Assert(p.tideCooldown>0,"stage transition preserves cooldown");
  p.ResetTideSkill(true);Assert(p.tideCooldown==0&&!p.tideSkill.WaveActive,"exit resets ephemeral state");
  var launchDeath=new Pass();launchDeath.SetupTideWave();var launched=launchDeath.Create(0,.75f,false,1);launched.crawlerLaunch=true;
  launchDeath.ActiveEnemies=new[]{launched};launchDeath.Cast();launchDeath.Step(0,.9f,.9f);
  Assert(launched.hp==0&&launched.death>0&&!launched.crawlerLaunch,"tide defeat clears airborne launch state");
  var interrupted=new Pass();interrupted.SetupTideWave();var untouched=interrupted.Create(0,.7f);
  interrupted.ActiveEnemies=new[]{untouched};interrupted.Cast();interrupted.Step(0,.3f,.3f);
  interrupted.tideSkill.InterruptWindup();interrupted.act=Act.Hurt;interrupted.Step(.3f,.8f,.5f);
  Assert(untouched.hp==8&&!interrupted.tideRenderer.enabled&&!interrupted.tideSkill.Released,"interrupted gathering never releases wave");
  var assist=new Pass();assist.SetupTideWave();
  var diagonal=assist.Create(-1.2f,5.5f);var rear=assist.Create(0,-.8f);assist.ActiveEnemies=new[]{diagonal,rear};
  assist.RequestTideSkill();Assert(assist.BeginTide(V.zero),"ordinary stationary button can launch a aimed wave");
  Assert(V.Dot(assist.tideDirection,new V(-1.2f,0,5.5f).normalized)>.999f,"neutral input selects visible forward target");
  assist.Step(0,1.02f,1.02f);Assert(diagonal.hp==6&&rear.hp==8&&assist.tideCrestLeft>0&&assist.tideRenderer.enabled&&!assist.tideSkill.WaveActive,"ordinary start-distance hit and non-damaging terminal crest");
  assist.Step(1.02f,1.06f,.04f);Assert(diagonal.hp==6&&assist.tideRenderer.enabled,"terminal visual lingers without a second hit");
  assist.Step(1.06f,1.36f,.30f);Assert(!assist.tideRenderer.enabled,"terminal crest dissolves");
  var manual=new Pass();manual.SetupTideWave();var side=manual.Create(-1.7f,5.5f);manual.ActiveEnemies=new[]{side};manual.Cast();manual.Step(0,1.10f,1.10f);
  Assert(V.Dot(manual.tideDirection,V.forward)>.999f&&side.hp==8,"explicit joystick remains authoritative, a genuine miss remains a miss");
  Assert(manual.recoils==0&&manual.freeze==0&&manual.blocks==0,"miss has no contact feedback");
  var blockedAim=new Pass{wall=3f};var behindWall=blockedAim.Create(-1.5f,5.5f);blockedAim.ActiveEnemies=new[]{behindWall};
  blockedAim.RequestTideSkill();Assert(blockedAim.BeginTide(V.zero)&&V.Dot(blockedAim.tideDirection,V.forward)>.999f,"neutral targeting cannot select through walls");
  var q=new Pass{wall=1.4f};var close=q.Create(0,.75f);var blocked=q.Create(0,2f);q.ActiveEnemies=new[]{close,blocked};q.Cast();q.Step(0,.90f,.90f);
  Assert(close.hp==6&&blocked.hp==8,"actual wave stops at gate/wall");
  var z=new Pass{MineFocused=false};z.RequestTideSkill();Assert(!z.BeginTide(V.forward)&&z.flashes==0,"no action or UI state change in town");
  var e=new Pass();e.life.weaponRank=2;e.step=1;var exposed=e.Create(0,.7f,true,10,true);e.ActiveEnemies=new[]{exposed};e.Cast();e.Step(0,.8f,.8f);Assert(exposed.hp==10-Rule.Damage(2,true,false),"exposed boss receives rank-scaled skill damage");
  var m=new Pass();m.Cast();m.page=1;m.UpdateTide(.8f,0,true);Assert(!m.tideSkill.WaveActive&&!m.tideSkill.Requested,"menus cannot emit wave");
  var trained=new Pass();float purse=125;int rank=0;
  float poor=34;Assert(!Rule.TryTrain(ref rank,ref poor)&&rank==0,"insufficient funds do not change rank");
  Assert(Rule.TryTrain(ref rank,ref purse)&&rank==1&&purse==90,"first paid skill tier");
  Assert(Rule.TryTrain(ref rank,ref purse)&&rank==2&&purse==0,"second paid skill tier");
  Assert(!Rule.TryTrain(ref rank,ref purse)&&rank==2&&purse==0,"no purchase past cap");
  trained.life.tideRank=rank;trained.SetupTideWave();
  var far=trained.Create(0,7.25f);var wide=trained.Create(1.10f,1.1f);var armored=trained.Create(0,1f,true,12);
  trained.ActiveEnemies=new[]{far,wide,armored};trained.Cast();
  Assert(trained.tideCooldown==4f&&trained.tideSkill.CastRank==2,"training changes actual cooldown");
  trained.life.tideRank=0; // a cast must retain the rank with which it started
  trained.Step(0,1.10f,1.10f);
  Assert(far.hp==6&&wide.hp==6&&armored.hp==12,"trained reach and width are real; armor remains locked");
  Assert(trained.tideSkill.Limit>7.5f&&Math.Abs(trained.tideMesh.vertices[0].x-MineOrigin.x+Rule.RankHalfWidth(2))<.001f,"rendered width and logical reach agree");
  var blockedTrained=new Pass{wall=4.5f};blockedTrained.life.tideRank=2;var beyondWall=blockedTrained.Create(0,5.5f);
  blockedTrained.ActiveEnemies=new[]{beyondWall};blockedTrained.Cast();blockedTrained.Step(0,1f,1f);
  Assert(beyondWall.hp==8&&blockedTrained.tideSkill.Limit<4.6f,"training cannot ignore walls");
  AirReturns();
  Resources.NaturalEnabled=false;
  Console.WriteLine($"PASS {checks} active-skill rules/controller assertions, engine-independent stub fixture.");
 }
}
