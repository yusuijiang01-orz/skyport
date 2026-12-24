// Drawing-contract tester and optional independent UI preview command recorder.
// This is deliberately not a Unity engine simulation, renderer, or gameplay test.
using UnityEngine;
using System.Text.Json;
using static Form;
using Rules=QuarryDuelRules;
using V=UnityEngine.Vector3;
public static class Form {public static Color Hex(int c)=>new Color((c>>16&255)/255f,(c>>8&255)/255f,(c&255)/255f,1);}
namespace UnityEngine {
 public struct Color {public float r,g,b,a;public Color(float r,float g,float b,float a=1)=>(this.r,this.g,this.b,this.a)=(r,g,b,a);}
 public struct Vector2 {public float x,y;public Vector2(float x,float y)=>(this.x,this.y)=(x,y);}
 public struct Vector3 {public float x,y,z;public Vector3(float x,float y,float z)=>(this.x,this.y,this.z)=(x,y,z);public static Vector3 up=>new(0,1,0);public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);public static float Distance(Vector3 a,Vector3 b)=>MathF.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)+(a.z-b.z)*(a.z-b.z));}
 public struct Rect {public float x,y,width,height;public Rect(float x,float y,float width,float height)=>(this.x,this.y,this.width,this.height)=(x,y,width,height);public Vector2 center=>new(x+width/2,y+height/2);}
 public static class Mathf {public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);public static float Clamp01(float x)=>Clamp(x,0,1);public static float Max(float a,float b)=>Math.Max(a,b);}
 public class GUIStyle {public static GUIStyle none=new();}
 public static class GUI {public static bool Button(Rect r,string text,GUIStyle s)=>false;}
 public static class Time {public static float unscaledTime=1;}
 public class Transform {public Vector3 position=new(0,0,0);public string name="碎岩虫";}
 public class Camera {public Vector3 WorldToScreenPoint(Vector3 p)=>new(710,330,3);}
}
public partial class Pass {
 record Cmd(string type,float x,float y,float w,float h,float radius,float border,float[] color,string text=null,int size=0,bool center=false,int glyph=-1);
 readonly System.Collections.Generic.List<Cmd> commands=new();
 float W,Ht;float scale=1,padL=0,padB=0,touchUntil=0,rollRequest=0,jumpRequest=0,cool=0;bool drag=false,touchHeld=false,autoFight=false;
 Vector2 anchor=new(),stick=new();
 class Life {public int weaponRank=1;} Life life=new();
 class Mob {public int hp=17,maxHp=22;public float down=0;public bool exposed=false;public object bossRig=new();public Transform obj=new();}
 Mob[] quarryEnemies;Mob[] ActiveEnemies=>quarryEnemies;
 Transform hero=new();Camera cam=new();int hp=83,quarryStage,guardianCracks=1,step=0;bool QuarryDuel=>quarryStage==3;
 bool QuarryClear=false,MineCacheNear=false,guardianEnraged=false;bool MineInteractVisible=>MineCacheNear||QuarryClear&&quarryStage==3;
 Rules.Move guardianMove=Rules.Move.ChargeWarning;float guardianTimer=.67f,guardianDuration=1.22f;
 static readonly string[] QuarryRooms={"入口 · 碎岩虫","矿脉 · 落石区","深井 · 矿晶巨兽"};
 readonly Color cream=Hex(0xffefd0),mint=Hex(0x76efc2),hot=Hex(0xff936c),gold=Hex(0xffd999),night=new(.035f,.112f,.164f,.79f);
 MineHudLayout MineLayout=>new(W,Ht);
 string MineRouteHint()=>quarryStage==1?"入口矿区 · 清理碎岩虫":"矿脉 · 清理敌人，闪避落石";
 void Talk(string s){} void Cue(int n){} void ExitQuarry(string s){} void Strike(){} void MineCacheUse(){} void QuarryAdvance(){} void DamageLabels(){}
 Vector2 MapTouch(V p)=>new(p.x,p.y);
 static float[] Col(Color c)=>new[]{c.r,c.g,c.b,c.a};
 void Box(Rect r,Color c,float radius=12,float border=0)=>commands.Add(new("box",r.x,r.y,r.width,r.height,radius,border,Col(c)));
 void Text(string s,float x,float y,int size,Color c,bool center=false,float w=340)=>commands.Add(new("text",x,y,w,size*1.6f,0,0,Col(c),s,size,center));
 void Glyph(int i,float x,float y,float d)=>commands.Add(new("glyph",x-d/2,y-d/2,d,d,0,0,new[]{1f,1f,1f,1f},glyph:i));
 Pass(float w,float h,int stage){W=w;Ht=h;quarryStage=stage;quarryEnemies=stage==3?new[]{new Mob()}:new[]{new Mob{bossRig=null,hp=3,maxHp=3,down=1},new Mob{bossRig=null,hp=3,maxHp=3,down=1},new Mob{hp=9,maxHp=10}};}
 static void Verify(Pass p){p.DrawMineHUD();if(p.commands.Count<24)throw new Exception("incomplete draw");var texts=p.commands.Where(c=>c.type=="text").Select(c=>c.text).ToArray();foreach(var label in new[]{"生命","攻击","跳跃","翻滚","撤离","手动攻击",p.quarryStage==3?"矿晶巨兽":p.quarryStage==2?"矮人符文守护者":"旧采石场 · 入口"})if(!texts.Contains(label))throw new Exception("missing "+label);if(texts.Contains("空"))throw new Exception("farm item leaked into mine HUD");foreach(var c in p.commands.Where(c=>c.type=="box"||c.type=="glyph"))if(c.x<0||c.y<0||c.x+c.w>p.W+.01f||c.y+c.h>p.Ht+.01f||c.w<0||c.h<0)throw new Exception("off-screen draw region "+c);}
 public static void Main(string[] args){
  if(args.Length==4){var p=new Pass(float.Parse(args[0],System.Globalization.CultureInfo.InvariantCulture),float.Parse(args[1],System.Globalization.CultureInfo.InvariantCulture),int.Parse(args[2]));Verify(p);System.IO.File.WriteAllText(args[3],JsonSerializer.Serialize(p.commands));}
  else{foreach(var wh in new[]{(1180f,720f),(1558f,720f),(1180f,885f)})foreach(int stage in new[]{1,2,3})Verify(new Pass(wh.Item1,wh.Item2,stage));Console.WriteLine("PASS actual MineHUD draw methods: three stages × three safe-area canvases; headless drawing contract, not Unity renderer.");}
 }
}
