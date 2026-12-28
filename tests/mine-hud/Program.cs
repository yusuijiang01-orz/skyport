// Drawing-contract tester and optional independent UI preview command recorder.
// This is deliberately not a Unity engine simulation, renderer, or gameplay test.
using UnityEngine;
using System.Text.Json;
using static Form;
using Rules=QuarryDuelRules;
using V=UnityEngine.Vector3;
public static class Form {public static Color Hex(int c)=>new Color((c>>16&255)/255f,(c>>8&255)/255f,(c&255)/255f,1);}
namespace UnityEngine {
 public struct Color {public static Color white=>new Color(1,1,1);public float r,g,b,a;public Color(float r,float g,float b,float a=1)=>(this.r,this.g,this.b,this.a)=(r,g,b,a);}
 public struct Vector2 {public float x,y;public Vector2(float x,float y)=>(this.x,this.y)=(x,y);}
 public struct Vector3 {public float x,y,z;public Vector3(float x,float y,float z)=>(this.x,this.y,this.z)=(x,y,z);public static Vector3 up=>new(0,1,0);public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);public static float Distance(Vector3 a,Vector3 b)=>MathF.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z));}
 public struct Rect {public float x,y,width,height;public Rect(float x,float y,float width,float height)=>(this.x,this.y,this.width,this.height)=(x,y,width,height);public Vector2 center=>new(x+width/2,y+height/2);}
 public static class Mathf {public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);public static float Clamp01(float x)=>Clamp(x,0,1);public static float Max(float a,float b)=>Math.Max(a,b);}
 public class GUIStyle {public static GUIStyle none=new();}
 public class Texture2D {public string resource;public static implicit operator bool(Texture2D t)=>t!=null;}
 public static class Resources {public static bool available=true;public static T Load<T>(string path) where T:class,new()=>available&&(path=="TouchActionAtlas"||path=="GaleActionAtlas")?Make<T>(path):null; public static T Make<T>(string path) where T:class,new(){var t=new T();if(t is Texture2D tex)tex.resource=path;return t;}}
 public static class GUI {public static bool Button(Rect r,string text,GUIStyle s)=>false;public static Action<Rect,Texture2D,Rect> onTexture;public static void DrawTextureWithTexCoords(Rect r,Texture2D t,Rect uv)=>onTexture?.Invoke(r,t,uv);}
 public static class Time {public static float unscaledTime=1;}
 public class Transform {public Vector3 position=new(0,0,0);public string name="碎岩虫";}
 public class Camera {public Vector3 WorldToScreenPoint(Vector3 p)=>new(710,330,3);}
}
public partial class Pass {
 bool undertow;
 bool MineFocused=>true;
 bool Handheld=true;
 void FaceMedallion(Rect r)=>Paint(Trim.Face,r);
 bool SpinPursuit=>false;
 bool Flying=>PursuitStrikeReady;
 Mob CrawlerPursuitTarget()=>null;
 enum Trim { Sword,Jump,Dash,Pad,Pearl,Face }
 void Paint(Trim id,Rect rect){if(id!=Trim.Face)throw new Exception("unexpected atlas paint in mine: "+id);commands.Add(new("face",rect.x,rect.y,rect.width,rect.height,0,0,new[]{1f,1f,1f,1f}));}
 void Emblem(Trim id,float x,float y,float size)=>throw new Exception("town artwork in mine HUD: "+id);
 record Cmd(string type,float x,float y,float w,float h,float radius,float border,float[] color,string text=null,int size=0,bool center=false,int glyph=-1);
 readonly System.Collections.Generic.List<Cmd> commands=new();
 float W,Ht;float scale=1,padL=0,padB=0,touchUntil=0,rollRequest=0,jumpRequest=0,cool=0,tideCooldown=0,galeCooldown=0;bool galeAvailable=false,drag=false,touchHeld=false,autoFight=false;
 Vector2 anchor=new(),stick=new();
 class Life {public int weaponRank=1,tideRank=0;} Life life=new();
 class Mob {public bool spinLift=false;public int hp=17,maxHp=22;public float windup=0,dwarfDuration=0,down=0;public bool exposed=false;public object bossRig=new();public Transform obj=new();}
 Mob[] quarryEnemies;Mob[] ActiveEnemies=>quarryEnemies;
 Transform hero=new();Camera cam=new();int hp=83,quarryStage,guardianCracks=1,step=0;bool QuarryDuel=>quarryStage==3;
 bool ForkPending,veinBroken;
 bool QuarryClear=false,MineCacheNear=false,guardianEnraged=false;bool MineInteractVisible=>MineCacheNear||QuarryClear&&quarryStage==3;
 Rules.Move guardianMove=Rules.Move.ChargeWarning;float guardianTimer=.67f,guardianDuration=1.22f;
 static readonly string[] QuarryRooms={"入口 · 碎岩虫","矿脉 · 落石区","深井 · 矿晶巨兽"};
 readonly Color cream=Hex(0xffefd0),mint=Hex(0x76efc2),hot=Hex(0xff936c),gold=Hex(0xffd999),night=new(.035f,.112f,.164f,.79f);
 MineHudLayout MineLayout=>new(W,Ht,galeAvailable);
 string MineRouteHint()=>quarryStage==1?"入口矿区 · 清理碎岩虫":"矿脉 · 清理敌人，闪避落石";
 bool Below;float echoTime,rockTime; int depthHall;void DepthUse(int side){}void DrawDepthHeading(float x,float y,float w){}
 bool ExpeditionAction=>depthHall==1;string ExpeditionButton=>"急救";void UseExpeditionAction(){}
 void Talk(string s){} void Cue(int n){} void ExitQuarry(string s){} void Strike(){} void RequestTideSkill(){FlashTouch(TouchTideSkill);} void RequestGaleSkill(){FlashTouch(TouchGaleSkill);} void MineCacheUse(){} void QuarryAdvance(){} void DamageLabels(){}
 bool counterCue;Vector2 Axis()=>stick;bool CounterReady(Vector2 axis)=>counterCue; bool PursuitJumpReady,PursuitStrikeReady;
 Vector2 MapTouch(V p)=>new(p.x,p.y);
 static float[] Col(Color c)=>new[]{c.r,c.g,c.b,c.a};
 void Box(Rect r,Color c,float radius=12,float border=0)=>commands.Add(new("box",r.x,r.y,r.width,r.height,radius,border,Col(c)));
 void Text(string s,float x,float y,int size,Color c,bool center=false,float w=340)=>commands.Add(new("text",x,y,w,size*1.6f,0,0,Col(c),s,size,center));
 void Glyph(int i,float x,float y,float d)=>commands.Add(new("glyph",x-d/2,y-d/2,d,d,0,0,new[]{1f,1f,1f,1f},glyph:i));
 Pass(float w,float h,int stage){W=w;Ht=h;quarryStage=stage;quarryEnemies=stage==3?new[]{new Mob()}:new[]{new Mob{bossRig=null,hp=3,maxHp=3,down=1},new Mob{bossRig=null,hp=3,maxHp=3,down=1},new Mob{hp=9,maxHp=10}};}
 void RecordTexture(Rect rect,Texture2D tex,Rect uv){
  if(tex==null||uv.width!=.25f)throw new Exception("invalid touch texture UV");
  int col=(int)Math.Round(uv.x*4);
  if(tex.resource=="GaleActionAtlas"){
   if(uv.height!=1||col<0||col>2)throw new Exception("invalid gale texture UV");
   commands.Add(new("touch-atlas",rect.x,rect.y,rect.width,rect.height,0,0,new[]{1f,1f,1f,1f},glyph:16+col));return;
  }
  if(uv.height!=.25f)throw new Exception("invalid original texture UV");
  int row=3-(int)Math.Round(uv.y*4);
  if(col<0||col>3||row<0||row>3)throw new Exception("invalid tile row");
  commands.Add(new("touch-atlas",rect.x,rect.y,rect.width,rect.height,0,0,new[]{1f,1f,1f,1f},glyph:row*4+col));
 }
 void Capture(){commands.Clear();GUI.onTexture=RecordTexture;DrawMineHUD();GUI.onTexture=null;}
 void ExpectTile(int index,MineHudLayout.Control control){var c=commands.Single(x=>x.type=="touch-atlas"&&x.glyph==index);if(Math.Abs(c.x+control.r-control.x)>.01f||Math.Abs(c.y+control.r-control.y)>.01f||Math.Abs(c.w-control.r*2)>.01f)throw new Exception("draw/hit circle diverged "+index);}
 static void Verify(Pass p){
  p.Capture();if(p.commands.Count<14)throw new Exception("incomplete draw");
  var texts=p.commands.Where(c=>c.type=="text").Select(c=>c.text).ToArray();
  foreach(var label in new[]{"生命","撤离","手动攻击",p.quarryStage==3?"矿晶巨兽":p.quarryStage==2?"矮人符文守护者":"旧采石场 · 入口"})if(!texts.Contains(label))throw new Exception("missing "+label);
  if(texts.Any(x=>new[]{"空","攻击","跳跃","翻滚"}.Contains(x)))throw new Exception("obsolete hotbar or action label leaked into HUD");
  if(p.commands.Any(c=>c.type=="glyph"))throw new Exception("legacy art used in ready state");
  var portrait=p.commands.Single(c=>c.type=="face");
  if(portrait.x!=10||portrait.y!=18||portrait.w!=78||portrait.h!=78)throw new Exception("mine portrait moved outside its medallion");
  p.ExpectTile(0,p.MineLayout.Attack);p.ExpectTile(1,p.MineLayout.Jump);p.ExpectTile(2,p.MineLayout.Roll);p.ExpectTile(3,p.MineLayout.Stick);p.ExpectTile(12,p.MineLayout.TideSkill);
  if(p.commands.Count(c=>c.type=="touch-atlas"&&c.glyph==7)!=1)throw new Exception("missing thumb sprite");
  foreach(var c in p.commands.Where(c=>c.type=="box"||c.type=="touch-atlas"))if(c.x<0||c.y<0||c.x+c.w>p.W+.01f||c.y+c.h>p.Ht+.01f||c.w<0||c.h<0)throw new Exception("off-screen draw region "+c);
 }
 static void VerifyTouchStates(){
  var p=new Pass(1558,720,1);Time.unscaledTime=1f; p.RequestJump(.28f);p.RequestRoll(.25f);p.FlashTouch(TouchAttack);p.RequestTideSkill();p.Capture();
  p.ExpectTile(4,p.MineLayout.Attack);p.ExpectTile(5,p.MineLayout.Jump);p.ExpectTile(6,p.MineLayout.Roll);p.ExpectTile(13,p.MineLayout.TideSkill);
  if(p.jumpRequest!=.28f||p.rollRequest!=.25f)throw new Exception("input buffer changed");
  Time.unscaledTime=1.14f;p.cool=.6f;p.tideCooldown=3.4f;p.Capture();p.ExpectTile(0,p.MineLayout.Attack);p.ExpectTile(1,p.MineLayout.Jump);p.ExpectTile(10,p.MineLayout.Roll);p.ExpectTile(14,p.MineLayout.TideSkill);
  if(!p.commands.Any(c=>c.type=="text"&&c.text==3.4f.ToString("0.0")))throw new Exception("missing active skill cooldown");
  if(!p.commands.Any(c=>c.type=="text"&&c.text==.6f.ToString("0.0")))throw new Exception("missing actual cooldown");
  p.cool=0;p.drag=true;p.anchor=new Vector2(112,108);p.stick=new Vector2(.5f,.25f);p.Capture();
  if(!p.commands.Any(c=>c.type=="touch-atlas"&&c.glyph==11))throw new Exception("missing active joystick thumb");
  Resources.available=false;p.touchActionAtlas=null;p.drag=false;p.Capture();
  if(p.commands.Count(c=>c.type=="glyph")!=4)throw new Exception("missing-resource fallback cannot render actions");
  Resources.available=true;Time.unscaledTime=1;
  Time.unscaledTime=2f;p.Handheld=false;p.Capture();
  if(p.commands.Any(c=>c.type=="touch-atlas"&&(c.glyph==3||c.glyph==7)))throw new Exception("idle joystick covers the desktop game");
  p.ExpectTile(0,p.MineLayout.Attack);
  p.drag=true;p.Capture();float r=p.MineLayout.Stick.r;
  p.ExpectTile(11,new MineHudLayout.Control(112+r*.5f*.63f,720-108-r*.25f*.63f,r*.77f*.5f));
  Time.unscaledTime=1f;
 }
 static void VerifyCounterCue(){
  var p=new Pass(1558,720,1);var a=p.MineLayout.Attack;
  foreach(bool ready in new[]{false,true,false}){
   p.counterCue=ready;p.Capture();
   int rims=p.commands.Count(c=>c.type=="box"&&c.border==4&&Math.Abs(c.x-(a.x-a.r+3))<.01f&&Math.Abs(c.y-(a.y-a.r+3))<.01f&&Math.Abs(c.w-(a.r-3)*2)<.01f);
   if(rims!=(ready?1:0))throw new Exception("counter cue does not mirror eligibility");
   p.ExpectTile(0,a);
   if(p.MineLayout.Hit(a.x,a.y)!=MineHudLayout.Action.Attack)throw new Exception("counter must retain attack touch target");
  }
 }
 static void VerifyPursuitCue(){
  foreach(var wh in new[]{(1180f,720f),(1558f,720f),(1180f,885f)}){
   var p=new Pass(wh.Item1,wh.Item2,1);
   foreach(int phase in new[]{0,1,2,0}){
    p.PursuitJumpReady=phase==1;p.PursuitStrikeReady=phase==2;p.Capture();
    var rings=p.commands.Where(c=>c.type=="box"&&c.border==4&&Math.Abs(c.color[0]-.36f)<.01f&&Math.Abs(c.color[2]-1f)<.01f).ToArray();
    if(rings.Length!=(phase==0?0:1))throw new Exception("pursuit cue state");
    if(phase==0)continue;
    var control=phase==1?p.MineLayout.Jump:p.MineLayout.Attack;var ring=rings[0];
    if(Math.Abs(ring.x-(control.x-control.r+3))>.01f||Math.Abs(ring.y-(control.y-control.r+3))>.01f||Math.Abs(ring.w-(control.r-3)*2)>.01f)throw new Exception("pursuit cue alignment");
    if(p.MineLayout.Hit(control.x,control.y)!=(phase==1?MineHudLayout.Action.Jump:MineHudLayout.Action.Attack))throw new Exception("pursuit changed input region");
   }
  }
 }
 static void VerifyTideRankPips(){
  var p=new Pass(1558,720,1);var skill=p.MineLayout.TideSkill;float y=skill.y+skill.r*.70f-4;
  foreach(int rank in new[]{0,1,2,3,-1}){
   p.life.tideRank=rank;p.Capture();int expected=TideSkillRules.Rank(rank);
   var pips=p.commands.Where(c=>c.type=="box"&&c.w==8&&c.h==8&&Math.Abs(c.y-y)<.01f&&Math.Abs(c.x+4-skill.x)<=12).ToArray();
   if(pips.Length!=expected)throw new Exception("wrong Tide rank pips "+rank);
   for(int i=0;i<expected;i++)if(Math.Abs(pips[i].x-(skill.x+(i-(expected-1)*.5f)*12-4))>.01f)throw new Exception("rank pip position");
  }
 }
 static void VerifyGale(){
  var p=new Pass(1558,720,1);Time.unscaledTime=1;p.Capture();
  if(p.commands.Any(c=>c.type=="touch-atlas"&&c.glyph>=16))throw new Exception("locked skill visible");
  p.galeAvailable=true;p.Capture();p.ExpectTile(16,p.MineLayout.GaleSkill);
  if(p.MineLayout.Hit(p.MineLayout.GaleSkill.x,p.MineLayout.GaleSkill.y)!=MineHudLayout.Action.GaleSkill)throw new Exception("gale touch mismatch");
  p.RequestGaleSkill();p.Capture();p.ExpectTile(17,p.MineLayout.GaleSkill);
  Time.unscaledTime=1.2f;p.galeCooldown=6.5f;p.Capture();p.ExpectTile(18,p.MineLayout.GaleSkill);
  if(!p.commands.Any(c=>c.type=="text"&&c.text==6.5f.ToString("0.0")))throw new Exception("gale cooldown absent");
  p.undertow=true;p.Capture();
  var slot=p.MineLayout.GaleSkill;
  if(!p.commands.Any(c=>c.type=="box"&&c.x==slot.x-slot.r&&c.y==slot.y-slot.r&&c.w==2*slot.r)
    ||p.commands.Any(c=>c.type=="touch-atlas"&&c.glyph>=16)
    ||!p.commands.Any(c=>c.type=="text"&&c.text==6.5f.ToString("0.0")))throw new Exception("spin replacement or shared cooldown absent");
  p.galeAvailable=false;p.Capture();if(p.commands.Any(c=>c.type=="touch-atlas"&&c.glyph>=16))throw new Exception("locked button persisted");Time.unscaledTime=1;
 }
 public static void Main(string[] args){
  if(args.Length==4){var p=new Pass(float.Parse(args[0],System.Globalization.CultureInfo.InvariantCulture),float.Parse(args[1],System.Globalization.CultureInfo.InvariantCulture),int.Parse(args[2]));Verify(p);System.IO.File.WriteAllText(args[3],JsonSerializer.Serialize(p.commands));}
  else{
   foreach(float width in new[]{1180f,1558f}){
    var mine=new Pass(width,720,2){Below=true,depthHall=1};
    mine.Capture();
    var left=mine.commands.Single(c=>c.text=="左轨 · F");
    var right=mine.commands.Single(c=>c.text=="右轨 · G");
    var b=mine.MineLayout.Interact;
    if(left.x<b.x||right.x+right.w>b.x+b.w||left.x+left.w>=right.x)
     throw new Exception("two mine cart actions must fit in the reserved region");
    if(mine.commands.Count(c=>c.type=="box"&&c.w==24&&c.h==3)!=7)
     throw new Exception("long course must have seven progress ticks");
    var boss=new Pass(width,720,3){Below=true,echoTime=.5f};
    boss.Capture();
    if(!boss.commands.Any(c=>c.text=="余震 · 靠近中心或跳起"))throw new Exception("shock warning");
    boss.rockTime=.7f;boss.Capture();
    if(!boss.commands.Any(c=>c.text=="落石锁定 · 离开红圈"))throw new Exception("rock warning");
   }
   Console.WriteLine("PASS cart actions, seven stages, quake and rock warning priority");
   var fork=new Pass(1558,720,2){ForkPending=true};fork.Capture();
   if(!fork.commands.Any(c=>c.text=="旧采石场 · 断桥")||fork.commands.Any(c=>c.text=="矮人符文守护者"))throw new Exception("fork HUD");
   VerifyTouchStates();VerifyGale();VerifyTideRankPips();VerifyCounterCue();VerifyPursuitCue();foreach(var wh in new[]{(1180f,720f),(1558f,720f),(1180f,885f)})foreach(int stage in new[]{1,2,3})Verify(new Pass(wh.Item1,wh.Item2,stage));Console.WriteLine("PASS actual MineHUD draw methods: three stages × three safe-area canvases; ready/pressed/cooldown/joystick/fallback and safe regions; headless drawing contract, not Unity renderer.");}
 }
}
