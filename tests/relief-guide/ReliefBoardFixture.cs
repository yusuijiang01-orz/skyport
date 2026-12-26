// Compile the actual WebGL board and guide. Unity drawing and the network bridge
// are deliberately replaced with recording doubles; no renderer or server used.
using UnityEngine;
using System.Text.Json;
namespace UnityEngine {
 public struct Color {public Color(float r,float g,float b,float a=1){}}
 public struct Vector4 {public Vector4(float a,float b,float c,float d){}}
 public record struct Rect(float x,float y,float width,float height);
 public static class Mathf {
  public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
  public static int Min(int a,int b)=>Math.Min(a,b);
  public static int Max(int a,int b)=>Math.Max(a,b);
  public static int FloorToInt(float x)=>(int)Math.Floor(x);
 }
 public class GUIStyle {public static readonly GUIStyle none=new();}
 public static class GUI {
  public static Rect? Click;
  public static bool Button(Rect rect,string text,GUIStyle style){
   if(Click!=rect)return false;
   Click=null;return true;
  }
 }
 public static class JsonUtility {
  static readonly JsonSerializerOptions Options=new(){IncludeFields=true};
  public static string ToJson<T>(T value)=>JsonSerializer.Serialize(value,Options);
  public static T FromJson<T>(string text)=>JsonSerializer.Deserialize<T>(text,Options);
 }
}
public static class Form {public static Color Hex(int rgb)=>new();}
public static class CapitalLifeRules {public class Post{public bool Stationary;public float X,Z;}}
public partial class Pass {
 public class Wallet {public float cash;}
 public class Shop {public bool open;public int stock;}
 public class Life {public int ore,shops;public Shop[] branches=Array.Empty<Shop>();}
 Wallet state=new();Life life=new();
 bool shared=true,CapitalExploring=true,inspect,hidden,capitalLampSelected;
 int page;float W=1558,Ht=720;
 Color gold=new(),cream=new(),mint=new();
 readonly List<string> labels=new();
 string route,notice,wire;int persistCount;
 void Text(string s,float x,float y,int size,Color c,bool center=false,float w=340)=>labels.Add(s);
 void Box(Rect r,Color color,float radius,float border=0){}
 bool Btn(float x,float y,float w,float h,string title,bool on=false){labels.Add(title);return GUI.Button(new Rect(x,y,w,h),title,GUIStyle.none);}
 void Cue(int id){}
 void Talk(string msg)=>notice=msg;
 void CapitalGuideTo(string name,float x,float z){route=name;page=0;}
 string Place(string id)=>id;
 void Navigate(string id){route=id;page=0;}
 string Coins(float n)=>n.ToString();
 void Persist()=>persistCount++;
 void PortSend(int id,string raw){if(id!=10)throw new Exception("wrong bridge");wire=raw;}
 string PortRead(int id)=>null;
 static int checks;
 static void Need(bool b,string desc){checks++;if(!b)throw new Exception("relief board: "+desc);}
 void Has(string label)=>Need(labels.Contains(label),"missing label "+label+"; actual: "+string.Join(" | ",labels));
 void Open(string expected){
  labels.Clear();
  GUI.Click=ReliefNoticeRect;
  Need(ReliefNotice()&&page==10&&GUI.Click==null,"drawn card opens board");
  Has("港务委托 · "+relief.delivered+"/24");
  Has(expected+"  >");
 }
 void Main(string expected){
  labels.Clear();
  GUI.Click=new Rect((W-880)/2+36,(Ht-630)/2+382,808,86);
  ReliefBoard();
  Has(expected);
  Need(GUI.Click==null,"click matched main action");
 }
 void Sent(string action,int amount){
  var o=JsonUtility.FromJson<ReliefOrder>(wire);
  Need(o.action==action&&o.amount==amount&&o.round==relief.round&&o.at==relief.delivered&&o.zone==reliefTarget&&persistCount==1&&reliefPending,"bridge payload and single save");
 }
 static Pass New(float cash=5,int ore=0,int supply=24,int cargo=0,int eta=0,int delivered=0,int bonus=0){
  var p=new Pass();
  p.state.cash=cash;p.life.ore=ore;
  p.relief=new ReliefView{round=1,zones=delivered==24?new[]{6,6,6,6}:new[]{0,0,0,0},delivered=delivered,supply=supply,bonus=bonus,cargo=cargo,eta=eta};
  return p;
 }
 public static void VerifyReliefBoard(){
  var p=New();
  p.Open("前往码头接单");p.Main("前往码头接单");
  Need(p.route=="南门 · 白帆长桥"&&p.page==0&&p.wire==null,"fresh player directed to dock without purchase");
  p=New(17);p.Open("采购矿石");p.Main("采购 6 矿石  ·  15 金");p.Sent("ship",6);
  p=New(5,ore:3);p.Open("交付矿石");p.Main("交付 3 矿石  ·  +12 金");p.Sent("sell",3);
  p=New(5,cargo:6,eta:8);p.Open("货船运输中");p.Main("继续探索");Need(p.page==0&&p.wire==null,"waiting not blocking exploration");
  p=New(5,cargo:6);p.Open("货船已到港");p.Main("交付 6 矿石  ·  +24 金");p.Sent("direct",6);
  p=New(supply:0);p.Open("外港正在补货");p.Main("前往矿洞");Need(p.route=="mine"&&p.wire==null,"no stock offers mine");
  p=New(delivered:24,bonus:6);p.Open("领取分红");p.Main("领取 +6 金");p.Sent("claim",0);
  p=New(delivered:24);p.Open("全城复明");p.Main("开启下一轮");p.Sent("restart",0);
  p=New(17);p.reliefBlocked=true;p.Open("查看结算状态");p.Main("请等待");Need(p.wire==null&&p.persistCount==0,"blocked control cannot transact");
  p=New();p.inspect=true;Need(!p.ReliefNotice()&&!p.ReliefNoticeVisible,"inspect hides hit area");
  p.inspect=false;p.hidden=true;Need(!p.ReliefNotice()&&!p.ReliefNoticeVisible,"hidden HUD disables hit area");
  p.hidden=false;p.page=10;Need(!p.ReliefNotice()&&!p.ReliefNoticeVisible,"open panel disables card");
  p.page=0;p.CapitalExploring=false;Need(!p.ReliefNotice()&&!p.ReliefNoticeVisible,"outside capital disables card");
  Console.WriteLine($"PASS relief board: {checks} actual C# draw/route/bridge fixture assertions; Unity rendering pending.");
 }
}
