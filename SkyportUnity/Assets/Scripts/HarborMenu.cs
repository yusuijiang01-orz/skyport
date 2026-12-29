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
 // Six pen drawings sized for the margin of the harbour journal.
 void MarginMark(int id,float x,float y,bool lit=false){
  if(Event.current.type!=EventType.Repaint)return;
  Color c=lit?cream:paperGold;
  void Line(float x1,float y1,float x2,float y2,float px=1.65f)=>Stroke(x+x1,y+y1,x+x2,y+y2,c,px);
  void Ring(float a,float b,float r)=>Box(new Rect(x+a-r,y+b-r,r*2,r*2),c,r,1.6f);
  void Diamond(float a,float b,float r)=>AtlasGem(x+a,y+b,r,c);
  if(id==0){ // merchant scales
   Diamond(0,-15,2.8f);Line(0,-12,0,12);Line(-14,-8,14,-12);
   Line(-9,15,9,15,2);Line(0,8,-5,15);Line(0,8,5,15);
   for(int n=-1;n<=1;n+=2){
    int a=11*n,b=-10-2*n;
    Line(a,b,a-6,b+13,1.2f);Line(a,b,a+6,b+13,1.2f);
    Line(a-7,b+13,a+7,b+13);Line(a-7,b+13,a,b+17);Line(a+7,b+13,a,b+17);
   }
  }else if(id==1){Rose(x,y,14);}
  else if(id==2){ // lighthouse
   Line(-16,14,16,14,2);Line(-8,14,-4,-5);Line(8,14,4,-5);
   Line(-8,-5,8,-5);Line(-5,-5,-5,-11);Line(5,-5,5,-11);Line(-7,-11,7,-11);
   Line(-8,-11,0,-17);Line(8,-11,0,-17);Line(-6,7,5,2);Line(-6,2,5,-3);
   Line(-16,-9,-9,-8);Line(16,-9,9,-8);Line(0,-10,0,-6,2.7f);
  }else if(id==3){ // harbour pennant
   Line(-10,17,-10,-14,2);Diamond(-10,-16,2.1f);
   Line(-9,-12,1,-15);Line(1,-15,14,-11);Line(14,-11,8,-4);Line(8,-4,14,3);Line(14,3,1,0);Line(1,0,-9,3);
   Diamond(0,-7,2.6f);Line(-15,17,-5,17);
  }else if(id==4){ // coat and collar
   for(int n=-1;n<=1;n+=2){
    Line(n*6,-16,n*16,-10);Line(n*16,-10,n*11,0);Line(n*11,0,n*8,-3);
    Line(n*8,-3,n*10,14);Line(n*10,14,n*2,17);Line(n*6,-16,0,-6);
    Line(n*9,-13,0,-1);Line(n*10,9,0,11);
   }
   Line(0,-3,0,17);Diamond(0,1,2.2f);
  }else{ // eight-spoke wheel
   Ring(0,0,12);Ring(0,0,4.3f);
   for(int i=0;i<8;i++){
    float a=i*PI/4,u=Cos(a),v=Sin(a);
    Line(u*4,v*4,u*17,v*17,1.4f);Line(u*14,v*14,u*18,v*18,2.5f);
   }
  }
 }
 int drawerChoice=-1;
 Vector2 lastDrawerMouse;
 bool drawerConfirm;
 void Frame(float x,float y,float width){
  BookRule(x+25,y+7,width-50,.4f);
  Box(new Rect(x+24,y+66,width-48,1),new Color(1,.9f,.7f,.28f),0);
 }
 static readonly string[] menuNames={"交易所","导览 · 行囊","港城资产","排行榜","角色","设置"};
 static readonly string[] menuNotes={"买卖与持仓","地点与物资","房产与商铺","港民名次","查看装束","声音与画面"};
 void Drawer(){
  const float width=508;
  float y=(Ht-720)/2;
  Box(new Rect(0,0,W,Ht),new Color(.016f,.04f,.06f,.33f),0);
  if(GUI.Button(new Rect(0,0,W-width,Ht),"",GUIStyle.none))page=0;
  var previous=GUI.matrix;
  GUI.matrix=previous*Matrix4x4.Translate(new Vector3(W-width,0,0));
  float full=width+padR/scale,pad=padT/scale;
  Linen(new Rect(0,-pad,full,Screen.height/scale),Wash(oldInk,.99f));
  HarborPicture(new Rect(0,y-pad,full,167+pad),.52f);
  FadeInk(new Rect(0,y-pad,full,167+pad),.9f);
  Box(new Rect(0,-pad,2,Screen.height/scale),brass,0);
  BookRule(0,y+167,full,.83f);
  FaceMedallion(new Rect(32,y+39,91,91));
  Heading(shared?"港民  "+feed.uid:"Mio   游客",149,y+48,32,cream,false,282);
  Text(District(),151,y+90,19,cream,false,300);
  Text("体力   "+hp+" / 100",151,y+128,17,Color.white);
  Text(Coins(state.cash)+" 金",312,y+128,19,paperGold);
  if(ClosePage(new Rect(438,y+10,60,58)))page=0;
  bool pointerMoved=Event.current.type==EventType.Repaint&&lastDrawerMouse!=Event.current.mousePosition;
  if(pointerMoved){lastDrawerMouse=Event.current.mousePosition;drawerChoice=-1;}
  for(int i=0;i<6;i++){
   float top=y+180+i*67;
   var r=new Rect(26,top,width-52,66);
   if(pointerMoved&&r.Contains(Event.current.mousePosition))drawerChoice=i;
   bool selected=drawerChoice==i;
   if(selected){
    Box(r,Wash(brass,.112f),0);
    Box(new Rect(r.x,top+12,2,42),brass,0);
   }
   MarginMark(i,62,top+33,selected);
   Heading(menuNames[i],109+(selected?4:0),top+33,26,selected?paperGold:cream,false,176);
   string note=menuNotes[i];
#if !UNITY_WEBGL || UNITY_EDITOR
   if(i==5)note="切换画质";
#endif
   LedgerText(note,267,top+33,18,selected?paperGold:quietInk,162);
   float end=454+(selected?4:0);
   Stroke(end,top+27,end+6,top+33,brass,1.4f);
   Stroke(end+6,top+33,end,top+39,brass,1.4f);
   BookRule(32,top+66,width-64,.19f);
   if(i==0&&unreadLoss)AtlasGem(221,top+33,6,hot);
   if(!GUI.Button(r,"",GUIStyle.none)&&!(drawerConfirm&&selected))continue;
   drawerConfirm=false;Cue(1);
   if(i==4){inspect=true;page=0;}
   else if(i==5){
#if UNITY_WEBGL && !UNITY_EDITOR
    PortSend(3,"");
#else
    SetTier((tier+1)%3);
#endif
   }else if(i==0)OpenDesk();else page=i==1?4:i==2?2:3;
  }
  if(Btn(32,y+602,211,44,"画质   "+tiers[tier]+(fps>0?"    "+fps+" FPS":"")))SetTier((tier+1)%3);
  if(CanReplayPrologue&&Btn(256,y+602,220,44,"重看序章")){GUI.matrix=previous;BeginPrologue(true);return;}
  if(LogArea&&Btn(32,y+657,211,50,"任务日志",true)){GUI.matrix=previous;OpenLog();return;}
  if(Btn(LogArea?256:32,y+657,LogArea?220:444,50,"返回游戏"))page=0;
  GUI.matrix=previous;
 }
 Kinetic nativeScroll=new();
 void NativeHistory(){
  float x=W/2-420,y=Ht/2-311;
  Book(new Rect(x,y,840,622));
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
