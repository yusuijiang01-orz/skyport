using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
public partial class Pass {
 [Serializable] class Ranking {public int id;public float value;}
 [Serializable] class Feed {
  public ReliefView relief;
  public int uid,online,rank,lastLoss;
  public float cash,volume,turnover;
  public float[] price,hist,hour;
  public Ranking[] ranks;
  public List<Ticket> positions,orders;
 }
 [Serializable] class Request {
  public string op;
  public int id,asset,side,lev;
  public bool spot,all;
  public float stake,limit,fraction;
 }
 Feed feed;
 bool shared,walletOpen;
 string Coins(float v)=>shared?RoundToInt(v).ToString():Money(v);
 string Balance(float v)=>shared?v.ToString("F4",System.Globalization.CultureInfo.InvariantCulture):Money(v);
 string Currency=>shared?" 钻石":" 金";
 void Wallet(){
#if UNITY_WEBGL && !UNITY_EDITOR
  if(!shared||walletOpen)return;
  Persist();walletOpen=true;PortSend(4,"");
#endif
 }
 [UnityEngine.Scripting.Preserve] public void WalletDone(string amount){
  if(!walletOpen)return;
  if(int.TryParse(amount,out int n)&&n>=0)state.cash=n;
  walletOpen=false;
 }
 float steps,waves;
 float Available=>shared?feed.cash:state.cash;
#if UNITY_WEBGL && !UNITY_EDITOR
 [DllImport("__Internal")] static extern string PortRead(int kind);
 [DllImport("__Internal")] static extern void PortSend(int kind,string raw);
 [DllImport("__Internal")] static extern void PortSound(int n);
#endif
 void Cue(int n){
#if UNITY_WEBGL && !UNITY_EDITOR
  PortSound(n);
#endif
 }
 void AudioTick(float dt){
  if(Moving&&!Flying){
   steps-=dt;
   if(steps<=0){Cue(2);steps=act==Act.Walk?.42f:.28f;}
  }
  if(hero.position.x>8||Vector3.Distance(hero.position,Pier(0,-31))<6){
   waves-=dt;if(waves<=0){waves=1.15f;Cue(8);}
  }
 }
 void SendTrade(Request r){
#if UNITY_WEBGL && !UNITY_EDITOR
  PortSend(1,JsonUtility.ToJson(r));
#endif
 }
 [UnityEngine.Scripting.Preserve] public void CloudFlush(){Persist();}
 void LoadProfile(){
#if UNITY_WEBGL && !UNITY_EDITOR
  string json=PortRead(0);
  if(!string.IsNullOrEmpty(json)){
   shared=true;
   if(json!="-")state=JsonUtility.FromJson<Save>(json);
   else {state.cash=data.startCash;state.prologuePending=true;}
   return;
  }
#endif
  if(!checking){bool fresh=!PlayerPrefs.HasKey("valley1");state=JsonUtility.FromJson<Save>(PlayerPrefs.GetString("valley1",JsonUtility.ToJson(state)));if(fresh)state.prologuePending=true;}
 }
 void PushSave(){
#if UNITY_WEBGL && !UNITY_EDITOR
  // Trading balances and positions are loaded exclusively from the shared market.
  var ps=state.positions;var os=state.orders;var board=state.board;
  try{
   state.positions=null;state.orders=null;state.board=null;
   PortSend(0,JsonUtility.ToJson(state));
  }finally{state.positions=ps;state.orders=os;state.board=board;}
#endif
 }
 void ReadMarket(){
#if UNITY_WEBGL && !UNITY_EDITOR
  string json=PortRead(1),msg=PortRead(2);
  if(!string.IsNullOrEmpty(msg)){Talk(msg);Cue(7);}
  if(string.IsNullOrEmpty(json))return;
  feed=JsonUtility.FromJson<Feed>(json);
  if(feed.relief!=null)SetRelief(feed.relief);
  unreadLoss=feed.lastLoss>PlayerPrefs.GetInt("loss"+feed.uid);
  if(unreadLoss&&announced!=feed.lastLoss){announced=feed.lastLoss;Talk("发生强平，请查看交易所历史仓位");}
  prices=feed.price;hist=feed.hist;hourBuf=feed.hour;
  state.board.price=prices;state.positions=feed.positions;state.orders=feed.orders;
#endif
 }
 void GlobalRanks(float x,float y){
  Text("全服交易净值    ·    我的排名 "+feed.rank,x+27,y+107,19,mint);
  for(int i=0;i<feed.ranks.Length;i++){
   var r=feed.ranks[i];float top=y+137+i*63;
   Box(new Rect(x+23,top,452,54),r.id==feed.uid?Hex(0x126e69):Hex(0x1c3948),10);
   Text((i+1).ToString("00"),x+39,top+27,19,i<3?gold:cream);
   Text("港民 "+r.id+(r.id==feed.uid?"  ·  你":""),x+105,top+27,18,Color.white);
   Text(Balance(r.value),x+322,top+27,20,mint);
  }
  Text("按钻石净值排名  ·  不计入城镇房产",x+30,y+551,17,cream);
 }
 void Symbol(float x,float y,float radius,string name){
  void Line(float a,float b,float c,float d,float thickness=3){
   var matrix=GUI.matrix;var p=new Vector2(x+a,y+b);
   GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(p.x,p.y,0),Quaternion.Euler(0,0,Atan2(d-b,c-a)*Rad2Deg),Vector3.one);
   Box(new Rect(0,-thickness/2,Vector2.Distance(p,new Vector2(x+c,y+d)),thickness),Color.white,thickness/2);
   GUI.matrix=matrix;
  }
  if(name=="资产"){
   for(int i=0;i<3;i++)Box(new Rect(x-14,y-3+i*7,20,6),gold,3);
   Box(new Rect(x+1,y-15,16,16),gold,8);Box(new Rect(x+5,y-11,8,8),night,4,1.5f);
  }else if(name=="排行"){
   Line(-12,10,-12,-4,6);Line(0,10,0,-13,6);Line(12,10,12,1,6);Line(-17,13,17,13);
  }else if(name=="导览 · 行囊"){
   Box(new Rect(x-13,y-13,26,26),mint,13,2);
   Line(-7,8,7,-8,5);Line(1,-7,7,-8);Line(7,-8,6,-2);
  }else if(name=="攻击"){
   Line(-19,19,17,-17,7);Line(-20,1,-1,20,4);Line(14,-17,22,-22,4);Line(-17,19,-23,24,5);
  }else if(name=="跳跃"){
   Line(-15,2,0,-14,4);Line(0,-14,15,2,4);Line(0,-11,0,16,4);Line(-14,20,14,20);
  }else if(name=="翻滚"){
   for(int i=0;i<14;i++){
    float a=i*.338f+.14f;Line(17*Cos(a),17*Sin(a),17*Cos(a+.35f),17*Sin(a+.35f),4);
   }
   Line(-4,-24,6,-17);Line(6,-17,-4,-9);
  }else{Line(-15,9,-7,0);Line(-7,0,0,5);Line(0,5,15,-10);Line(4,-10,15,-10);Line(15,-10,15,1);}
 }
}

