using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

internal static partial class IsleWorld {
 internal enum Craft { Catch, Measure, Sort, Echo }
 internal sealed class Errand {
  internal readonly string place,keeper,job,mark,title,line,question,answer,ending;
  internal readonly Craft craft;
  internal Errand(string place,string keeper,string job,string mark,string title,Craft craft,string line,string question,string answer,string ending){
   this.place=place;this.keeper=keeper;this.job=job;this.mark=mark;this.title=title;this.craft=craft;
   this.line=line;this.question=question;this.answer=answer;this.ending=ending;
  }
 }
 internal static readonly Errand[] work={
  new("天衡阁","岑灯","引航员","灯","雾里的三束光",Craft.Catch,
   "七号船那夜进港，雾遮了整片海。帮我再试一次引航灯。","你看见船了？",
   "船帆没有。倒是灯下那只橘猫，叼着半截没吃完的鱼蹿上岸了。","三束灯光落在同一条航线上，照出了船底擦过的蓝漆。"),
  new("汲云台","阿沅","水工","水","给灯罩洗个脸",Craft.Measure,
   "灯罩结了盐壳，得用四升淡水冲。水桶的刻度叫海风磨平了。","上回是谁洗的？",
   "七号船的大副。他总把最后一瓢留给码头那盆蔫巴巴的葱。","盐壳掉了。灯罩下露出大副刻的字，『平安两趟』。"),
  new("听雨楼","燕儿","信使","信","被雨打湿的信",Craft.Sort,
   "邮袋进了水，收件人全糊了。拆不开信，就看信封上的小画吧。","谁在画信封？",
   "船上有个孩子，怕家里的爷爷不识字，每封信都画一遍回家的路。","三封信各有归处，最后一枚邮戳盖在七号船靠岸那天。"),
  new("候风礁","阿栖","看风人","风","风旗的口信",Craft.Echo,
   "礁石挡住了港口的灯。看一遍我的旗语，再照着给那边回个信。","这串旗语说什么？",
   "『人都齐了。』少一个人，我就整夜打着旗等他。","白帆码头也升起了旗。隔着云海，阿岚回了一声平安。"),
  new("双汐岛","桐婆","花匠","花","春天的三只篮子",Craft.Sort,
   "两道瀑布把花都打下来了。趁还新鲜，帮婆婆分好这一茬吧。","花也能捎上船？",
   "麦穗每年都来要。她哥跑船，想家了就闻一闻夹在账本里的花。","篮底压着一张褪了色的纸，写着麦穗家的老面包方子。"),
  new("晒盐亭","小舟","盐工","盐","等一阵干风",Craft.Catch,
   "盐还带着水汽，收早了要化。等风把盐粒吹白，咱们再下耙。","这批盐给谁？",
   "给面包房。麦穗说一撮就够，我每回都忍不住多装一勺。","盐粒碰着陶罐，沙沙作响。麦穗的盐罐又能满上一季。"),
  new("渔歌屿","秋水","渔娘","鱼","傍晚收网",Craft.Sort,
   "这一网什么都有。小的还给海，活的留给客人，剩下的晒起来。","船上爱吃什么？",
   "七号船的水手最馋烤鱼。若是你见到阿岚，记得问问她的手艺。","小鱼游回深水，一篮鲜鱼搭上了去白帆栈桥的渡船。"),
  new("雾心岩","露珠","引泉人","露","两升晨露",Craft.Measure,
   "这儿只接得住雾。今天要分两升露水，给麦穗发一小团面。","你怎么知道够了？",
   "她上回捎来的面包上，烫着两只小水壶。打开看，壶里还有糖。","晨露封进了陶瓶，瓶口系着一根新麦秆。"),
  new("星槎行宫","闻星","司历","星","星图上的缺口",Craft.Echo,
   "那夜天晴，我记了七号船经过的星位。试着把它们再连一遍。","为什么要记星位？",
   "纸会湿，墨会散。下次找不着路，抬头便能认出这几颗星。","最后一颗星亮起，连线弯成一道朝向白帆码头的弧。"),
  new("织霞院","锦","织娘","织","迎风穿梭",Craft.Catch,
   "一阵风撕开了帆脚，梭子得趁经线分开的时候过，才伤不到布。","这块帆好眼熟。",
   "认得这排歪针脚么？水手拿缝面粉袋的针补的，倒也牢靠。","新线穿过旧帆，绣出了一道远看也认得出的赤色船纹。"),
  new("归帆坞","石叔","船匠","船","船腹里的水",Craft.Measure,
   "试航前要给船模压舱。左舱得留五升水，少一升都容易打转。","真船也这样试？",
   "我最先做的就是七号船。它下水那天，连铁匠都丢下锤子跑来看。","船模在池心稳稳停下。石叔把新帆的尺寸记在船头。"),
  new("回声塔","小满","守钟人","钟","晚归的钟声",Craft.Echo,
   "对岸的钟声传过来，先远后近。倒着回一遍，船就知道路了。","半夜也敲吗？",
   "有一回夜里来了艘白帆船，阿岚站在码头，提着灯等到天亮。","钟声在两岸相遇。最远的一声，竟是码头的船笛。")
 };
 internal static string Name(int id)=>id<0?"白帆码头":work[id].place;

 // Each tool has one input path for keyboard, touch and local playtests.
 // Only accepted jobs, solved seals and delivered reports survive a save.
 internal sealed class Workshop {
  internal readonly int id,round;
  internal readonly Craft craft;
  internal int step,a,b;
  internal bool missed;
  internal int CapacityA=>id==7?4:id==10?7:5;
  internal int CapacityB=>id==10?4:3;
  internal int Required=>id==7?2:id==10?5:4;
  internal int Length=>craft==Craft.Echo?(id==3?3:4):3;
  internal Workshop(int id,int round){
   this.id=id;this.round=round;craft=work[id].craft;
  }
  internal float Target=>.24f+.13f*((round+id+step*3)%5);
  internal float Sweep(float elapsed)=>PingPong(elapsed*(.57f+.08f*step),1);
  internal int Symbol(int n)=>(id+round+n+((round+n)/2)%2)%3;
  internal int Answer=>craft==Craft.Sort?(step+(round+id)%3)%3:Symbol(id==11?Length-1-step:step);
  internal bool Try(int action,float pointer){
   missed=false;
   switch(craft){
    case Craft.Measure:
     int amt;
     switch(action){
      case 0:a=a==CapacityA?0:CapacityA;break;
      case 1:b=b==CapacityB?0:CapacityB;break;
      case 2:amt=Min(a,CapacityB-b);a-=amt;b+=amt;missed=amt==0;break;
      case 3:amt=Min(b,CapacityA-a);b-=amt;a+=amt;missed=amt==0;break;
     }
     return a==Required;
    case Craft.Catch:
     if(action!=0||Abs(pointer-Target)>.135f){missed=true;return false;}
     break;
    default:
     if(action!=Answer){missed=true;if(craft==Craft.Echo)step=0;return false;}
     break;
   }
   return ++step==Length;
  }
 }
}

public partial class Pass {
 const int IslePage=92;
 static readonly string[] IslandCoast={"白帆东岸","南溟","北天"};
 static readonly string[] Dispatch={"夜航灯录","麦穗的食谱","七号船星图"};
 static readonly string[] Verdict={
  "旗语和邮戳都对上了。七号船那晚有人接应，灯一直亮到天明。",
  "鲜鱼、露水、花和盐。麦穗盼着的，是够一家人分的那顿晚餐。",
  "沿着钟声把星图展开。旧帆和新帆走的，都是同一条回家的路。"
 };
 enum IslePageKind { Chart, Talk, Work, Solved, Dispatch }
 IslePageKind islePane;
 IsleWorld.Workshop bench;
 int isleFocus=-1,isleView,litLedger=-1,roundNumber;
 bool isleAsked;
 float jobStart;
 Rect IsleTitleRect=>new(W/2-219,16,438,86);
 Rect IsleActRect=>new(W/2-170,Ht-225,340,72);
 bool IsleAccepted(int id)=>(state.isleLedger&(1<<id))!=0;
 bool IslandFinished(int id)=>id>=0&&id<IsleWorld.Count&&(state.isleLedger&(1<<(12+id)))!=0;
 bool Delivered(int group)=>(state.isleLedger&(1<<(24+group)))!=0;
 bool VoyageComplete=>(state.isleLedger&(7<<24))==(7<<24);
 int IslandProgress(int group){
  int n=0;for(int i=group*4;i<group*4+4;i++)if(IslandFinished(i))n++;return n;
 }
 bool CanDeliver(int id)=>id%4==0&&!Delivered(id/4)&&IslandProgress(id/4)==4;
 bool IsleNear(bool npc,int id){
  if(id<0||id!=CurrentIsle||!hero)return false;
  return Flat(hero.position-(npc?IsleWorld.Npc(id):IsleWorld.Relic(id))).sqrMagnitude<=2.3f*2.3f;
 }
 bool IslandJournalNearby=>IsleNear(true,CurrentIsle)||IsleNear(false,CurrentIsle);
 bool IslandJournalHit(Vector2 q)=>page==IslePage||CurrentIsle>=0&&(IsleTitleRect.Contains(q)||IslandJournalNearby&&IsleActRect.Contains(q));
 void IsleShow(IslePageKind pane,int id){
  page=IslePage;islePane=pane;isleView=id;isleAsked=false;
  drag=false;stick=Vector2.zero;moveFinger=lookFinger=-1;lookActive=false;ResetCameraPinch();
 }
 void MarkIsland(int bit){
  if((state.isleLedger&bit)==bit)return;
  state.isleLedger|=bit;Persist();
 }
 void RestoreSeals(){
  if(litLedger==state.isleLedger)return;
  litLedger=state.isleLedger;
  for(int i=0;i<IsleWorld.Count;i++)HarborVista.LightSeal(i,IslandFinished(i));
 }
 bool IslandJournalAction(bool npc,int id){
  if(page!=0||!IsleNear(npc,id))return false;
  V face=Flat((npc?IsleWorld.Npc(id):IsleWorld.Relic(id))-hero.position);
  if(face.sqrMagnitude>.01f)hero.rotation=Quaternion.LookRotation(face);
  if(npc){
   HarborVista.SpeakToIsland(id);IsleShow(IslePageKind.Talk,id);
  }else if(!IsleAccepted(id)){
   Talk("先找"+IsleWorld.work[id].keeper+"问问"+IsleWorld.work[id].mark+"印的来历");
   isleFocus=id;
  }else{
   bench=new IsleWorld.Workshop(id,FloorToInt(time/Max(1,data.daySeconds))+roundNumber++);
   IsleShow(IslePageKind.Work,id);jobStart=Time.unscaledTime;
  }
  return true;
 }
 void IsleAgree(){
  int id=isleView;
  if(!IsleNear(true,id)){page=0;return;}
  if(CanDeliver(id)){
   MarkIsland(1<<(24+id/4));isleFocus=-1;
   IsleShow(IslePageKind.Dispatch,id);Cue(7);return;
  }
  if(!IslandFinished(id)){MarkIsland(1<<id);isleFocus=id;}
  else if(isleFocus==id)isleFocus=-1;
  page=0;
 }
 void WorkChoice(int action,float pointer){
  if(!IsleNear(false,isleView)){page=0;return;}
  if(!bench.Try(action,pointer)){
   if(bench.craft==IsleWorld.Craft.Catch)jobStart=Time.unscaledTime;
   return;
  }
  MarkIsland(1<<(12+isleView));RestoreSeals();isleFocus=-1;Cue(7);
  IsleShow(IslePageKind.Solved,isleView);
 }
 void IslandJournalInput(){
  if(page!=0||CurrentIsle<0)return;
  if(Input.GetKeyDown(KeyCode.G)){
   if(!IslandJournalAction(IsleNear(true,CurrentIsle),CurrentIsle))Talk("靠近岛上的居民或发光的印记");
  }
 }
 // Route over the same physical bridges that carry the player. A distant target
 // points at the first crossing, not through the clouds straight to its island.
 readonly int[] isleQueue=new int[IsleWorld.Count],isleLink=new int[IsleWorld.Count];
 int IslandGoal(int here){
  if(isleFocus>=0)return isleFocus;
  if(!IslandFinished(here))return here;
  for(int n=0;n<3;n++){
   int group=(here/4+n)%3;
   for(int i=0;i<4;i++){int id=4*group+i;if(!IslandFinished(id))return id;}
   if(!Delivered(group))return group*4;
  }
  return here/4*4;
 }
 int FirstBridge(int here,int goal){
  for(int i=0;i<isleLink.Length;i++)isleLink[i]=-1;
  isleQueue[0]=goal;isleLink[goal]=goal;
  int count=1;
  for(int j=0;j<count;j++){
   int id=isleQueue[j];
   for(int k=0;k<IsleWorld.links.Length;k++){
    var link=IsleWorld.links[k];int next=link.from==id?link.to:link.to==id?link.from:-1;
    if(next<0||isleLink[next]!=-1)continue;
    isleLink[next]=id;isleQueue[count++]=next;if(next==here)return id;
   }
  }
  return here;
 }
 V GuidePoint(int here,int goal,out string label){
  if(goal==here){
   var task=IsleWorld.work[here];
   if(VoyageComplete&&isleFocus<0){label="前往飞舟码头";return IsleWorld.Port(here);}
   if(!IsleAccepted(here)||CanDeliver(here)){
    label=CanDeliver(here)?"向"+task.keeper+"交付四印":"寻找"+task.job+" · "+task.keeper;
    return IsleWorld.Npc(here);
   }
   label=task.title+" · "+task.mark+"印";return IsleWorld.Relic(here);
  }
  int next=FirstBridge(here,goal);
  label=next==goal?"过桥去"+IsleWorld.Name(next):"经"+IsleWorld.Name(next)+"去"+IsleWorld.Name(goal);
  foreach(var link in IsleWorld.links){
   bool reverse=link.to==here&&link.from==next;
   if(!reverse&&(link.from!=here||link.to!=next))continue;
   V p=reverse?link.end:link.start;
   if(link.Locate(hero.position,out _)||Flat(p-hero.position).sqrMagnitude<5)return reverse?link.start:link.end;
   return p;
  }
  return IsleWorld.Center(next);
 }
 void IslandJournalHUD(){
  int here=CurrentIsle;
  if(here<0){if(page==IslePage)page=0;return;}
  RestoreSeals();
  if(page==IslePage){
   if(islePane==IslePageKind.Chart)IsleChart();
   else if(islePane==IslePageKind.Work)IsleWork();
   else IsleDialogue();
   return;
  }
  if(page!=0)return;
  int goal=IslandGoal(here);
  var target=GuidePoint(here,goal,out string label);
  var r=IsleTitleRect;var mid=r.center;
  Box(r,Wash(oldInk,.91f),8);BookRule(r.x+12,r.y+1,r.width-24,.57f);
  float x=r.x+44;
  Rose(x,mid.y,22);
  V d=cam.transform.InverseTransformDirection(Flat(target-hero.position));
  var dir=new Vector2(d.x,-d.z).normalized;
  Stroke(x,mid.y,x+dir.x*23,mid.y+dir.y*23,paperGold,3);
  AtlasGem(x+dir.x*23,mid.y+dir.y*23,4,hot);
  float distance=Flat(target-hero.position).magnitude;
  string subtitle=VoyageComplete?"十二岛引航员":"群岛手记  ·  "+IslandCoast[here/4]+"  "+IslandProgress(here/4)+"/4";
  Text(subtitle,r.x+88,mid.y-17,17,paperGold,false,288);
  Text(label+"  "+CeilToInt(distance)+" 米",r.x+88,mid.y+16,21,cream,false,332);
  Text("查看",r.xMax-69,mid.y-17,16,mint,true,52);
  if(GUI.Button(r,"",GUIStyle.none)){Cue(1);IsleShow(IslePageKind.Chart,goal);return;}
  if(distance>2.3f){
   V screen=cam.WorldToScreenPoint(target+V.up*(goal==here?2.7f:1.25f));
   var q=MapTouch(screen);
   if(screen.z>0&&q.x>95&&q.x<W-95&&q.y>148&&q.y<Ht-242){
    float y=q.y+Sin(Time.unscaledTime*3)*4;
    AtlasGem(q.x,y,9,oldInk);AtlasGem(q.x,y,5,paperGold);
   }
  }
  if(!IslandJournalNearby)return;
  bool npc=IsleNear(true,here);var task=IsleWorld.work[here];
  string action=npc?(CanDeliver(here)?"交付四印":"交谈")+" · "+task.keeper:
   !IsleAccepted(here)?"追踪 · "+task.keeper:(IslandFinished(here)?"重玩 · ":"")+task.title;
  if(PortAction(IsleActRect,(Handheld?"":"G   ")+action))IslandJournalAction(npc,here);
 }

 // Chart coordinates are schematic. Every drawn connection is an actual walking bridge.
 static readonly Vector2[] IsleNodes={
  new(248,177),new(103,74),new(334,306),new(396,52),
  new(212,308),new(404,146),new(102,60),new(214,174),
  new(398,52),new(242,130),new(90,222),new(283,304)
 };
 void IsleChart(){
  const float w=1040,h=620;float x=(W-w)/2,y=(Ht-h)/2;
  int group=isleView/4;
  Box(new Rect(0,0,W,Ht),Wash(oldInk,.54f),0);Book(new Rect(x,y,w,h));
  Rose(x+54,y+48,22,true);Heading("群岛手记",x+96,y+47,32,cream);
  Text(VoyageComplete?"称号 · 十二岛引航员":"七号船的归途  ·  集齐四印，回主岛交付",x+401,y+47,20,paperGold,false,512);
  if(Btn(x+w-91,y+16,66,62,"×")){page=0;return;}
  for(int i=0;i<3;i++){
   string title=IslandCoast[i]+"    "+(Delivered(i)?"已交付":IslandProgress(i)+" / 4");
   if(Chapter(x+21+332*i,y+93,330,61,title,i==group)){isleView=i*4;return;}
  }
  Vector2 origin=new(x+26,y+181);
  Box(new Rect(origin.x,origin.y,492,366),Wash(Color.black,.18f),2);
  for(int i=1;i<8;i++)Stroke(origin.x+60*i,origin.y,origin.x+60*i,origin.y+366,Wash(mint,.07f));
  for(int i=1;i<6;i++)BookRule(origin.x,origin.y+60*i,492,.07f);
  foreach(var link in IsleWorld.links){
   if(link.from<0||link.from/4!=group||link.to/4!=group)continue;
   Vector2 u=origin+IsleNodes[link.from],v=origin+IsleNodes[link.to];
   Stroke(u.x,u.y,v.x,v.y,Wash(brass,.57f),2.7f);
  }
  for(int i=group*4;i<group*4+4;i++){
   Vector2 p=origin+IsleNodes[i];var rect=new Rect(p.x-73,p.y-39,146,78);
   bool selected=i==isleView;bool lit=IslandFinished(i);
   Box(rect,selected?Hex(0x295150):oldInk,6);Box(rect,selected?paperGold:Wash(brass,.5f),6,selected?2:1);
   Heading(IsleWorld.Name(i),rect.x,p.y-14,21,cream,true,146);
   string caption=(i==CurrentIsle?"所在 · ":i%4==0?"主岛 · ":"")+(CanDeliver(i)?"待交付":lit?"已点亮":IsleAccepted(i)?"已接取":"未接取");
   Text(caption,rect.x,p.y+17,16,lit?mint:paperGold,true,146);
   if(GUI.Button(rect,"",GUIStyle.none)){isleView=i;Cue(1);return;}
  }
  Text("连线为步行桥，主岛可搭乘飞舟",x+23,y+577,18,quietInk,true,496);
  float a=x+551;var task=IsleWorld.work[isleView];
  Text(IsleWorld.Name(isleView)+"   /   "+task.job+" · "+task.keeper,a,y+206,21,quietInk,false,447);
  Heading(task.title,a,y+259,30,paperGold,false,447);BookRule(a,y+300,447);
  string instruction=CanDeliver(isleView)?"四印齐了，找"+task.keeper+"交付。":
   IslandFinished(isleView)?"已点亮，可在"+task.mark+"印处再试一次。":
   IsleAccepted(isleView)?"靠近岛西侧的"+task.mark+"印，开始活动。":"先到岛中央偏北处找"+task.keeper+"。";
  Text(instruction,a,y+339,21,cream,false,448);
  bool done=Delivered(group);
  if(done){
   if(Chapter(a,y+365,446,50,"重读 · "+Dispatch[group],true)){IsleShow(IslePageKind.Dispatch,group*4);return;}
  }else Text("集齐四印可收录 · "+Dispatch[group],a,y+389,20,quietInk,false,446);
  Text(isleView==CurrentIsle?"你正在这座岛上。":"步行先过桥到"+IsleWorld.Name(FirstBridge(CurrentIsle,isleView)),a,y+440,19,quietInk,false,441);
  if(Btn(a,y+479,446,66,CanDeliver(isleView)?"追踪交付":IslandFinished(isleView)?"追踪活动":"追踪委托",true)){isleFocus=isleView;page=0;return;}
  if(Chapter(a,y+547,446,54,"恢复自动引导")){isleFocus=-1;page=0;}
 }
 string HarborLetter(int group){
  if(group==0)return state.chapter>=5?"阿岚已经替你撤了欠单。她托我把这份灯录留给你。":
   state.parcel?"你手里这袋面粉是要送到麦穗家吧？替我向她问好。":"回白帆码头找阿岚。她认得那晚打出的每一种旗语。";
  if(group==1)return Done(FishDinner)?"麦穗说你烤的鱼很香。下回在面包房试试她的面包吧。":
   Done(FirstCrop)?"你在菜园种过地吧？面包房也能把小麦磨成面粉。":"想试试这顿晚餐？白帆栈桥能钓鱼，面包房能烤鱼。";
  return state.chapter>=5?"七号船又挂起白帆。下回出海，记得带上这张星图。":"这张星图留着认路。七号船的疑团，还得回港查明。";
 }
 void IsleDialogue(){
  int id=isleView,group=id/4;var task=IsleWorld.work[id];
  bool solved=islePane==IslePageKind.Solved,reported=islePane==IslePageKind.Dispatch;
  bool report=CanDeliver(id),complete=IslandFinished(id);
  float x=(W-980)/2,y=Ht-371;
  Book(new Rect(x,y,980,344));
  string headline=reported?Dispatch[group]+" · 已收录":solved?task.mark+"印 · 已点亮":task.job+" · "+task.keeper;
  Rose(x+57,y+53,19,true);Heading(headline,x+99,y+53,29,paperGold,false,475);
  Text(IslandCoast[group]+"    "+IslandProgress(group)+" / 4",x+622,y+53,20,quietInk,true,229);
  if(Btn(x+884,y+19,70,61,"×")){page=0;return;}
  BookRule(x+40,y+95,900);
  string first=reported?Verdict[group]:solved?task.ending:report?"你把四枚印记都带回来了。来，看看它们拼出的故事。":complete?task.ending:task.line;
  string second=reported?HarborLetter(group):
   solved?IslandProgress(group)==4&&!Delivered(group)?"四印齐了，回"+IsleWorld.Name(group*4)+"找"+IsleWorld.work[group*4].keeper+"交付。":"继续探索群岛，随时可以回来再试一次。":
   isleAsked?task.answer:report||complete?HarborLetter(group):"往岛的西边走，靠近发光的"+task.mark+"印，帮我办件事吧。";
  Text(first,x+44,y+137,23,cream,false,894);Text(second,x+44,y+193,22,mint,false,894);
  if(solved||reported){
   if(Btn(x+41,y+244,372,70,"打开手记")){IsleShow(IslePageKind.Chart,reported?id:IslandGoal(CurrentIsle));return;}
   if(Btn(x+434,y+244,500,70,reported&&VoyageComplete?"十二岛引航员 · 继续探索":"继续探索",true)||IsleKey(KeyCode.Return))page=0;
  }else{
   if(Btn(x+41,y+244,372,70,isleAsked?"再听一遍":task.question)){
    isleAsked=!isleAsked;HarborVista.SpeakToIsland(id);return;
   }
   if(Btn(x+434,y+244,500,70,report?"交付四印 · "+Dispatch[group]:complete?"告别":(IsleAccepted(id)?"继续 · ":"接取 · ")+task.title,true)||IsleKey(KeyCode.Return))IsleAgree();
  }
 }

 static readonly string[][] ParcelClues={
  new[]{"信封上沾着面粉","信封上画着一柄铁锤","信封上画着价格曲线"},
  new[]{"带芽的嫩枝","落下的花瓣","熟透的樱果"},
  new[]{"还没长大的鱼苗","活蹦乱跳的银鱼","晒到半干的鱼片"}
 };
 static readonly string[][] ParcelBins={
  new[]{"麦穗面包房","红炉铁匠铺","交易所"},
  new[]{"插枝育苗","压花入册","熬制果酱"},
  new[]{"放归海里","养进活水篓","送去晾晒"}
 };
 static readonly string[][] EchoKeys={
  new[]{"东风","西风","北风"},new[]{"北斗","织女","牵牛"},new[]{"低钟","中钟","高钟"}
 };
 static bool IsleKey(KeyCode key){
  var e=Event.current;
  if(e.type!=EventType.KeyDown||e.keyCode!=key)return false;
  e.Use();return true;
 }
 void IsleWork(){
  int id=bench.id;var task=IsleWorld.work[id];
  float x=W/2-456,y=Ht/2-228;
  Box(new Rect(0,0,W,Ht),Wash(oldInk,.41f),0);Book(new Rect(x,y,912,456));
  Rose(x+54,y+52,20,true);Heading(task.title,x+93,y+50,30,cream,false,441);
  Text(task.place+" · "+task.mark+"印",x+560,y+50,20,paperGold,true,226);
  if(Btn(x+819,y+17,72,66,"×")){page=0;return;}
  BookRule(x+38,y+94,836);
  void Line(string s,float yy,int size,Color c)=>Text(s,x+39,y+yy,size,c,true,834);
  bool Key(int n,int count,string title,bool active=false){
   float w=840f/count;
   string hint=Handheld?"":count==1?"空格    ":(n+1)+"    ";
   return Btn(x+41+w*n,y+329,w-10,84,hint+title,active)||IsleKey(count==1?KeyCode.Space:KeyCode.Alpha1+n);
  }
  float elapsed=Max(0,Time.unscaledTime-jobStart);
  if(task.craft==IsleWorld.Craft.Measure){
   Line("让左边恰好剩下 "+bench.Required+" 升水。倒水时，倒满或倒空才会停。",139,22,cream);
   void Vessel(float left,int units,int cap,bool target){
    var r=new Rect(left,y+189,356,58);
    Box(r,Wash(Color.black,.24f),4);
    if(units>0)Box(new Rect(left,r.y,r.width*units/cap,r.height),Hex(0x337878),4);
    for(int i=1;i<cap;i++)Box(new Rect(left+r.width*i/cap,r.y,2,58),Wash(brass,.37f),0);
    if(target)AtlasGem(left+r.width*bench.Required/cap,r.y-3,7,paperGold);
    Text((target?"左":"右")+"    "+units+" / "+cap+" 升",left,r.center.y,23,cream,true,356);
   }
   Vessel(x+74,bench.a,bench.CapacityA,true);Vessel(x+482,bench.b,bench.CapacityB,false);
   Line(bench.missed?"一边空了或另一边满了，换个方向试试。":"水源充足，可以随时重新装满。",286,19,bench.missed?hot:quietInk);
   if(Key(0,4,bench.a==bench.CapacityA?"倒空左边":"装满左边"))WorkChoice(0,0);
   else if(Key(1,4,bench.b==bench.CapacityB?"倒空右边":"装满右边"))WorkChoice(1,0);
   else if(Key(2,4,"左倒入右",true))WorkChoice(2,0);
   else if(Key(3,4,"右倒入左",true))WorkChoice(3,0);
   return;
  }
  if(task.craft==IsleWorld.Craft.Catch){
   Line("金色指针进入青色区域时按下按钮。连续试三次，失手可以重来。",139,22,cream);
   float p=bench.Sweep(elapsed),t=bench.Target;
   Box(new Rect(x+86,y+197,740,36),Wash(Color.black,.33f),5);
   Box(new Rect(x+86+740*(t-.135f),y+197,740*.27f,36),Hex(0x378875),5);
   Stroke(x+86+740*t,y+192,x+86+740*t,y+239,mint,2);
   float px=x+86+740*p;
   Box(new Rect(px-3,y+184,6,62),paperGold,2);AtlasGem(px,y+215,8,cream);
   Line((bench.missed?"慢一点，再来一次    ·    ":"已完成    ")+bench.step+" / 3",285,22,bench.missed?hot:mint);
   if(Key(0,1,id==0?"点亮引航灯":id==5?"收盐":"穿梭",true))WorkChoice(0,p);
   return;
  }
  if(task.craft==IsleWorld.Craft.Sort){
   int list=id==2?0:id==4?1:2;
   Line("第 "+(bench.step+1)+" / 3 件    ·    "+(id==2?"把信送到哪里？":id==4?"这一篮怎么处理？":"这一网怎么分？"),139,22,cream);
   Heading(ParcelClues[list][bench.Answer],x+50,y+211,30,paperGold,true,812);
   Line(bench.missed?"再仔细看看，试试另一个去处。":"从下方挑一个合适的去处。",281,20,bench.missed?hot:mint);
   for(int i=0;i<3;i++)if(Key(i,3,ParcelBins[list][i],true)){WorkChoice(i,0);return;}
   return;
  }
  string[] keys=EchoKeys[id==3?0:id==8?1:2];
  bool showing=elapsed<bench.Length*.82f+.55f;
  Line(showing?"记住依次亮起的标记。":id==11?"从最后一个开始，倒着重复刚才的顺序。":"按照刚才亮起的顺序，依次点选。",139,23,cream);
  for(int i=0;i<bench.Length;i++){
   float cx=x+456+(i-.5f*(bench.Length-1))*155;
   bool flash=showing&&FloorToInt((elapsed-.35f)/.82f)==i;
   bool marked=!showing&&(id==11?i>=bench.Length-bench.step:i<bench.step);
   Box(new Rect(cx-65,y+181,130,69),flash?Hex(0x846139):marked?Hex(0x236055):Wash(Color.black,.26f),5);
   if(flash||marked)Heading(keys[bench.Symbol(i)],cx-65,y+215,24,cream,true,130);
   else AtlasGem(cx,y+215,7,oldInk);
  }
  Text(bench.missed?"顺序错了，从头再试。":"已回应  "+bench.step+" / "+bench.Length,x+257,y+288,20,bench.missed?hot:mint,false,339);
  if(Chapter(x+577,y+252,191,68,"再看一次")){bench.step=0;bench.missed=false;jobStart=Time.unscaledTime;return;}
  for(int i=0;i<3;i++)if(Key(i,3,keys[i],!showing)&&!showing){WorkChoice(i,0);return;}
 }

#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA) || (UNITY_STANDALONE && DEVELOPMENT_BUILD)
 void PreviewIslandTask(int id){
  if(!IslandJournalAction(true,id))throw new System.Exception("Missing keeper at "+id);
  IsleAgree();
  if(!IsleAccepted(id))throw new System.Exception("Island errand was not saved at "+id);
  QaIsleWalkTo(IsleWorld.Relic(id)+V.right*1.28f);
  if(!IslandJournalAction(false,id)||islePane!=IslePageKind.Work)throw new System.Exception("Missing seal at "+id);
  // Exercise failures before the solution. No real-time waiting in the editor.
  switch(bench.craft){
   case IsleWorld.Craft.Measure:
    WorkChoice(2,0);
    if(!bench.missed)throw new System.Exception("Empty jug poured");
    int[] moves=id==10?new[]{1,3,1,3,0,3,1,3}:new[]{0,2,1,2,0,2};
    foreach(int action in moves)WorkChoice(action,0);
    break;
   case IsleWorld.Craft.Catch:
    WorkChoice(0,0);
    if(!bench.missed)throw new System.Exception("Missed timing awarded");
    for(int i=0;i<3;i++)WorkChoice(0,bench.Sweep(bench.Target/(.57f+.08f*i)));
    break;
   default:
    WorkChoice((bench.Answer+1)%3,0);
    if(!bench.missed)throw new System.Exception("Wrong destination or echo awarded");
    for(int i=0;i<bench.Length;i++)WorkChoice(bench.Answer,0);
    break;
  }
  if(!IslandFinished(id)||islePane!=IslePageKind.Solved)throw new System.Exception("Unsolved seal at "+id);
  page=0;
 }
 void PreviewIslandReport(int id){
  if(!CanDeliver(id)||!IslandJournalAction(true,id))throw new System.Exception("No dispatch at "+id);
  IsleAgree();
  if(!Delivered(id/4)||CanDeliver(id))throw new System.Exception("Duplicate delivery at "+id);
  if(JsonUtility.FromJson<Save>(JsonUtility.ToJson(state)).isleLedger!=state.isleLedger)
   throw new System.Exception("Island journal did not survive save/load");
  page=0;
 }
#endif
}
