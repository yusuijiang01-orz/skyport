using System;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

// 行情引擎：真实时钟驱动，离线照常演算。
public partial class Pass{
 // 每个行情跳的墙钟秒数。所有价格变化都按这个粒度推进，与帧率无关。
 const float TickStep=2f;
 // 离线最多补算 24 小时，避免放置一周后价格跑飞。
 const float OfflineLimit=24f*3600f;
 // 图上 30 分钟走势：180 个采样，每 10 秒一个。
 const int HistCount=180;
 // 图外 24 小时参考价：每小时一个。
 const int HourCount=24;

 static readonly float[] BasePrice={100f,80f,140f};
 // 每小时标准差（%）。原来正弦行情一小时内能走完 96%，这里压到 3% 上下。
 static readonly float[] VolHour={3.4f,2.6f,5.4f};
 // 均值回归半衰期（小时）：偏离公允价太远会被慢慢拉回。
 static readonly float[] RevertHours={6f,10f,4f};
 // 公允价每小时的小幅漂移，让长线也有趋势可做。
 static readonly float[] FairDrift={.0016f,-.0012f,.0008f};

 [Serializable] public class Board{
  public long clock;                 // 上次推演到的 UTC ticks
  public long rng=88172645463325252L; // 行情随机数状态，随存档走
  public long nextEvent,eventUntil;
  public float[] price=new float[3],fair=new float[3];
  public int eventAsset=-1;
  public float eventRate;
  public string hist="",hour="";
  public long histAt,hourAt;
 }

 float[] prices=new float[3];
 float[] hist=new float[3*HistCount];
 float[] hourBuf=new float[3*HourCount];
 string offlineNote="";
 float offlineFade;

 bool catching,probe,ready;
 float saveAt;

 static long Ticks(float seconds)=>(long)(seconds*TimeSpan.TicksPerSecond);

 void MarketStart(){
  if(shared){state.board=new Board();ReadMarket();return;}
  EnsureBoard();UpgradeWallet();
  // 演示/截图用：-backdate 6 把时钟拨回 6 小时，启动即触发一次离线补算
  var args=Environment.GetCommandLineArgs();
  int bi=Array.IndexOf(args,"-backdate");
  if(bi>=0&&args.Length>bi+1){
   float h=0f;
   if(float.TryParse(args[bi+1],out h)&&h>0f&&h<24f)state.board.clock-=Ticks(h*3600f);
  }
  Unpack(hist,state.board.hist);
  Unpack(hourBuf,state.board.hour);
  for(int i=0;i<3;i++)prices[i]=state.board.price[i];
  ready=true;
  CatchUp(false);
  state.peak=Max(state.peak,total);
 }

 void EnsureBoard(){
  var b=state.board;
  if(b==null)b=state.board=new Board();
  bool broken=b.clock<=0||b.price==null||b.price.Length<3||b.fair==null||b.fair.Length<3;
  for(int i=0;i<3&&!broken;i++)
   if(b.price[i]<=0f||b.fair[i]<=0f||float.IsNaN(b.price[i])||float.IsNaN(b.fair[i])
    ||b.price[i]<BasePrice[i]*.12f||b.price[i]>BasePrice[i]*5f)broken=true;
  if(!broken){
   // 时钟跑到未来（改系统时间/时区）时不能把行情冻住
   long tick=DateTime.UtcNow.Ticks;
   if(b.clock>tick)b.clock=tick;
   return;
  }
  long now=DateTime.UtcNow.Ticks;
  b.price=new float[3];b.fair=new float[3];
  for(int i=0;i<3;i++){b.price[i]=BasePrice[i];b.fair[i]=BasePrice[i];}
  // 老存档里有持仓时，从开仓价起步，别让换引擎的瞬间把人爆掉
  if(state.direction!=0&&state.asset>=0&&state.asset<3&&state.entry>1f)b.price[state.asset]=b.fair[state.asset]=state.entry;
  b.clock=now;b.rng=88172645463325252L^now;
  b.nextEvent=now+Ticks(1200f);b.eventUntil=now;b.eventAsset=-1;
  b.histAt=now;b.hourAt=now;b.hist="";b.hour="";
  for(int i=0;i<3;i++){
   for(int j=0;j<HistCount;j++)hist[i*HistCount+j]=b.price[i];
   for(int j=0;j<HourCount;j++)hourBuf[i*HourCount+j]=b.price[i];
  }
 }

 // ---------- 随机数：xorshift64，状态存进存档，离线补算是连续的 ----------
 float Rand01(){
  ulong s=(ulong)state.board.rng;
  s^=s<<13;s^=s>>7;s^=s<<17;
  state.board.rng=(long)s;
  return (float)((double)(s>>11)*(1.0/9007199254740992.0));
 }
 float Gauss(){
  float u=Max(Rand01(),1e-6f),v=Rand01();
  return Sqrt(-2f*Log(u))*Cos(6.2831853f*v);
 }

 // ---------- 单跳：对数空间 OU 过程 + 事件冲击 ----------
 void Advance(float dt){
  var b=state.board;long now=b.clock;
  for(int i=0;i<3;i++){
   float k=.6931472f/(RevertHours[i]*3600f);
   float sig=VolHour[i]*.01f*Sqrt(dt/3600f);
   float x=Log(Max(b.price[i],.01f)/Max(b.fair[i],.01f));
   x+=-k*x*dt+sig*Gauss()+FairDrift[i]*(dt/3600f);
   if(b.eventAsset==i&&now<b.eventUntil)x+=b.eventRate*dt;
   x=Clamp(x,-1.1f,1.1f);
   b.price[i]=b.fair[i]*Exp(x);
   b.fair[i]*=Exp(FairDrift[i]*.6f*(dt/3600f)+.0012f*Sqrt(dt/3600f)*Gauss());
   b.fair[i]=Clamp(b.fair[i],BasePrice[i]*.55f,BasePrice[i]*2.4f);
  }
  b.clock=now+Ticks(dt);
  if(b.eventAsset>=0&&b.clock>=b.eventUntil)b.eventAsset=-1;
  if(b.eventAsset<0&&b.clock>=b.nextEvent){
   int a=Clamp((int)(Rand01()*3f),0,2);
   float dur=900f+Rand01()*900f;
   float mag=(.04f+Rand01()*.06f)*(Rand01()<.5f?-1f:1f);
   b.eventAsset=a;b.eventRate=mag/dur;b.eventUntil=b.clock+Ticks(dur);
   b.nextEvent=b.eventUntil+Ticks(5400f+Rand01()*7200f);
   if(!catching&&!probe)News(a,mag);
  }
 }

 void News(int asset,float mag){
  string who=guilds[asset];
  Talk(mag>0?(asset==0?"紫雾蔓延，翡翠缺货，药价上行":who+"传出利多，行情走高"):(asset==0?"药圃丰产，翡翠滞销，药价回落":who+"传出利空，行情走低"));
 }

 // 手工情报：打怪/配送带来的确定性事件，让玩法能影响行情
 void TriggerNews(int asset,int dir,float mag){
  if(shared)return;
  var b=state.board;
  float dur=900f;
  b.eventAsset=asset;b.eventRate=dir*mag/dur;b.eventUntil=b.clock+Ticks(dur);
  if(b.nextEvent<b.eventUntil)b.nextEvent=b.eventUntil+Ticks(3600f);
  News(asset,dir);
 }

 void Sample(){
  var b=state.board;
  if(b.clock-b.histAt>=Ticks(10f)){
   for(int i=0;i<3;i++){
    for(int j=0;j<HistCount-1;j++)hist[i*HistCount+j]=hist[i*HistCount+j+1];
    hist[i*HistCount+HistCount-1]=b.price[i];
   }
   b.histAt=b.clock;
  }
  if(b.clock-b.hourAt>=Ticks(3600f)){
   for(int i=0;i<3;i++){
    for(int j=0;j<HourCount-1;j++)hourBuf[i*HourCount+j]=hourBuf[i*HourCount+j+1];
    hourBuf[i*HourCount+HourCount-1]=b.price[i];
   }
   b.hourAt=b.clock;
  }
 }

 // ---------- 强平：逐跳用该跳价格判，而不是每帧一次 ----------
 // ---------- 离线/后台补算 ----------
 void CatchUp(bool announce){
  if(!ready)return;   // Start 之前系统会先发一次焦点事件，这时行情还没装载
  var b=state.board;
  long now=DateTime.UtcNow.Ticks;
  long gap=now-b.clock;
  if(gap<=Ticks(TickStep*3))return;
  float sec=Min((float)(gap/(double)TimeSpan.TicksPerSecond),OfflineLimit);
  int steps=(int)(sec/TickStep);
  float[] start={prices[0],prices[1],prices[2]};
  int pending=state.orders.Count;
  bool blown=false;
  catching=true;
  // 时钟被拨回（离线/演示）时，采样指针也要跟着回退，否则这半小时的线画不出来
  if(b.histAt>b.clock)b.histAt=b.clock;
  if(b.hourAt>b.clock)b.hourAt=b.clock;
  Debug.Log($"MARKET gap={(gap/(double)TimeSpan.TicksPerSecond):0}s steps={steps} p0={b.price[0]:0.00}");
  for(int i=0;i<steps;i++){
   Advance(TickStep);Sample();
   if(MatchOrders())blown=true;
  }
  catching=false;
  b.clock=now;
  Debug.Log($"MARKET done p0={b.price[0]:0.00} p1={b.price[1]:0.00} p2={b.price[2]:0.00} fair0={b.fair[0]:0.00}");
  for(int i=0;i<3;i++)prices[i]=b.price[i];
  if(sec<300f)return;   // 五分钟以内不弹报告，避免每次切换窗口都刷屏
  int mins=(int)(sec/60f);
  string span=mins>=90?mins/60+" 小时 "+mins%60+" 分":mins+" 分钟";
  string body="";
  for(int i=0;i<3;i++){
   float d=(b.price[i]/start[i]-1f)*100f;
   body+=guilds[i]+" "+(d>=0?"+":"")+d.ToString("0.0")+"%   ";
  }
  string pos=blown?"离线期间有逐仓合约被强平":"";
  if(state.orders.Count<pending)pos+="  限价成交 "+(pending-state.orders.Count)+" 笔";
  offlineNote="离线 "+span+"  ·  补算 "+steps+" 跳\n"+body.TrimEnd()+(pos!=""?"\n"+pos:"");
  offlineFade=9f;
  if(blown){page=0;state.peak=Max(state.peak,total);}
 }

 // ---------- 在线推进 ----------
 void MarketUpdate(){
  if(!ready)return;
  var b=state.board;
  long now=DateTime.UtcNow.Ticks;
  long gap=now-b.clock;
  if(gap<Ticks(TickStep))return;
  if(gap>Ticks(25f)){CatchUp(true);return;}
  int guard=0;
  while(now-b.clock>=Ticks(TickStep)&&guard++<8){
   Advance(TickStep);Sample();
   MatchOrders();
  }
  if(now-b.clock>Ticks(TickStep*8))b.clock=now;
  for(int i=0;i<3;i++)prices[i]=b.price[i];
  bool hot=b.eventAsset==0&&b.eventRate>0;
  if(hot!=toxic)Mutate(hot);
  state.peak=Max(state.peak,total);
 }

 // ---------- 存档编解码：价格按分存成 ushort，Base64 ----------
 static string Pack(float[] v){
  var bytes=new byte[v.Length*2];
  for(int i=0;i<v.Length;i++){
   int q=Clamp(RoundToInt(v[i]*100f),1,65535);
   bytes[i*2]=(byte)q;bytes[i*2+1]=(byte)(q>>8);
  }
  return Convert.ToBase64String(bytes);
 }

 void Unpack(float[] dst,string data){
  int per=dst.Length/3;
  if(!string.IsNullOrEmpty(data)){
   try{
    var bytes=Convert.FromBase64String(data);
    for(int i=0;i<dst.Length&&i*2+1<bytes.Length;i++){
     int q=bytes[i*2]|bytes[i*2+1]<<8;
     if(q>0)dst[i]=q*.01f;
    }
   }catch(Exception){}
  }
  for(int i=0;i<3;i++)for(int j=0;j<per;j++)if(dst[i*per+j]<=0f)dst[i*per+j]=state.board.price[i];
 }

 void SyncBoard(){
  var b=state.board;
  if(b==null)return;
  b.hist=Pack(hist);b.hour=Pack(hourBuf);
 }

 // ---------- 命令行自检：伪造 72 小时离线，打印分布 ----------
 void MarketProbe(){
  probe=true;
  var b=state.board=new Board();
  long now=DateTime.UtcNow.Ticks;
  long span=Ticks(72f*3600f);
  b.price=new float[3];b.fair=new float[3];
  for(int i=0;i<3;i++)b.price[i]=b.fair[i]=BasePrice[i];
  b.clock=now-span;b.rng=88172645463325252L^now;b.nextEvent=b.clock;b.eventUntil=b.clock;
  b.histAt=b.clock;b.hourAt=b.clock;
  for(int i=0;i<3;i++)for(int j=0;j<HistCount;j++)hist[i*HistCount+j]=BasePrice[i];
  for(int i=0;i<3;i++)for(int j=0;j<HourCount;j++)hourBuf[i*HourCount+j]=BasePrice[i];
  int steps=(int)(72f*3600f/TickStep);
  float[] lo={1e9f,1e9f,1e9f},hi={0,0,0};
  float[] h1={0,0,0};
  for(int i=0;i<steps;i++){
   Advance(TickStep);
   for(int a=0;a<3;a++){
    lo[a]=Min(lo[a],b.price[a]);hi[a]=Max(hi[a],b.price[a]);
    if(i==(int)(3600f/TickStep))h1[a]=b.price[a];
   }
  }
  for(int a=0;a<3;a++){
   float day=(b.price[a]/BasePrice[a]-1f)*100f;
   Debug.Log($"MARKETQA {guilds[a]} base={BasePrice[a]:0.00} 1h={h1[a]:0.00} 72h={b.price[a]:0.00} ({day:+0.0;-0.0}%) min={lo[a]:0.00} max={hi[a]:0.00} fair={b.fair[a]:0.00}");
  }
  Debug.Log("MARKETQA done steps="+steps);
  Application.Quit();
 }
}

