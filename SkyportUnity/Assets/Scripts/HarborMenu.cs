using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
public partial class Pass {
 [Serializable] public class ExitRow{
  public int asset,side,lev;
  public bool spot;
  public float entry,price,stake,pnl,units;
  public string reason;
  public long at;
 }
 [Serializable] class Report{
  public int tab,asset;
  public float[] hist,hour;
  public List<ExitRow> exits;
  public string[] names;
 }
 int announced;
 bool unreadLoss;
 void LogExit(Ticket t,float f,float p,string reason,float pnl){
  state.exits??=new();
  long ticks=state.board.clock;
  state.exits.Insert(0,new ExitRow{asset=t.asset,side=t.side,spot=t.spot,lev=t.lev,entry=t.entry,price=p,stake=t.stake*f,pnl=pnl,units=t.units*f,
   at=((ticks>0?ticks:DateTime.UtcNow.Ticks)-621355968000000000L)/10000,reason=reason});
  if(state.exits.Count>100)state.exits.RemoveAt(100);
  if(reason=="liquidation")unreadLoss=true;
 }
 [UnityEngine.Scripting.Preserve] public void LossSeen(string id){
  if(shared&&int.TryParse(id,out int seen)&&seen==feed.lastLoss){PlayerPrefs.SetInt("loss"+feed.uid,seen);PlayerPrefs.Save();unreadLoss=false;}
  if(!shared)unreadLoss=false;
 }
 void OpenReport(int tab){
#if UNITY_WEBGL && !UNITY_EDITOR
  PortSend(2,JsonUtility.ToJson(new Report{asset=contract,tab=tab,names=new[]{guilds[0],guilds[1],guilds[2]},hist=hist,hour=hourBuf,exits=shared?null:state.exits}));
#endif
 }
 Texture2D glyphs;
 void Glyph(int i,float x,float y,float d){
  if(!glyphs)glyphs=Resources.Load<Texture2D>("HarborGlyphs");
  GUI.DrawTextureWithTexCoords(new Rect(x-d/2,y-d/2,d,d),glyphs,new Rect(i%3/3f,(2-i/3)/3f,1/3f,1/3f));
 }
 void Frame(float x,float y,float width){
  Box(new Rect(x+25,y+2,width-50,3),cream,2);
  Box(new Rect(x+24,y+66,width-48,1),new Color(1,.9f,.7f,.28f),0);
 }
 static readonly string[] menuNames={"交易所","导览 · 行囊","港城资产","排行榜","角色","设置"};
 void Drawer(){
  float y=(Ht-720)/2;
  Box(new Rect(0,0,W,Ht),new Color(.016f,.04f,.08f,.4f),0);
  if(GUI.Button(new Rect(0,0,W-630,Ht),"",GUIStyle.none))page=0;
  var previous=GUI.matrix;
  GUI.matrix=previous*Matrix4x4.Translate(new Vector3(W-630,0,0));
  Box(new Rect(0,0,630,Ht),Hex(0x102639),0);
  Box(new Rect(0,0,3,Ht),cream,0);
  Box(new Rect(0,y,627,214),Hex(0x1a4056),0);
  Box(new Rect(28,y+37,140,140),cream,70);
  GUI.DrawTexture(new Rect(32,y+41,132,132),portrait,ScaleMode.ScaleAndCrop,true,0,Color.white,0,66);
  Text(shared?"港民  "+feed.uid:"Mio  ·  游客",194,y+68,31,cream);
  Text(District(),195,y+112,20,Color.white);
  Text("HP  "+hp+" / 100",195,y+156,18,mint);
  Text(Coins(state.cash)+" 金",367,y+156,19,gold);
  if(Btn(539,y+22,64,60,"×"))page=0;
  Box(new Rect(0,y+211,627,3),cream,0);
  for(int i=0;i<6;i++){
   float u=28+i%3*194,v=y+242+i/3*168;
   var r=new Rect(u,v,180,154);
   Box(r,i==0?Hex(0x126663):Hex(0x254357),13);
   Box(r,new Color(.89f,.84f,.68f,.55f),13,1.5f);
   Glyph(i,u+90,v+57,92);
   Text(menuNames[i],u,v+122,22,cream,true,180);
   if(i==0&&unreadLoss)Box(new Rect(u+145,v+12,20,20),hot,10);
   if(!GUI.Button(r,"",GUIStyle.none))continue;
   Cue(1);
   if(i==4){inspect=true;page=0;}
   else if(i==5){
#if UNITY_WEBGL && !UNITY_EDITOR
    PortSend(3,"");
#else
    SetTier((tier+1)%3);
#endif
   }else page=i==0?1:i==1?4:i==2?2:3;
  }
  Box(new Rect(28,y+592,567,1),new Color(1,1,1,.24f),0);
  if(Btn(28,y+618,191,65,"画质   "+tiers[tier]+"   "+fps+" FPS"))SetTier((tier+1)%3);
  if(CanReplayPrologue&&Btn(226,y+618,167,65,"重看序章")){GUI.matrix=previous;BeginPrologue(true);return;}
  if(Btn(400,y+618,195,65,"返回游戏",true))page=0;
  GUI.matrix=previous;
 }
 Kinetic nativeScroll=new();
 void NativeHistory(){
  float x=W/2-420,y=Ht/2-311;
  Box(new Rect(x,y,840,622),Hex(0x112538),16);
  Text("历史仓位",x+24,y+39,26,cream);
  if(Btn(x+714,y+13,100,50,"返回"))page=1;
  state.exits??=new();unreadLoss=false;
  var r=new Rect(x+24,y+84,792,513);
  if(Event.current.type==EventType.Layout)nativeScroll.Poll(this,r,85,state.exits.Count,null,(i,q)=>{});
  GUI.BeginGroup(r);
  if(state.exits.Count==0)Text("暂无平仓记录",30,60,20,cream);
  for(int i=0;i<state.exits.Count;i++){
   var t=state.exits[i];float v=i*85-nativeScroll.offset;
   if(v< -85||v>513)continue;
   Text(guilds[t.asset]+"   "+(t.reason=="liquidation"?"强平":t.reason=="partial"?"部分平仓":"已平仓")+"    "+Gain(t.pnl),12,v+23,21,t.pnl<0?hot:mint);
   Text(DateTimeOffset.FromUnixTimeMilliseconds(t.at).LocalDateTime.ToString("MM-dd HH:mm:ss")+"     成本 "+Money(t.entry)+"    成交 "+Money(t.price),12,v+54,18,cream,false,755);
  }
  GUI.EndGroup();nativeScroll.Rail(this,r,state.exits.Count*85);
 }
}
