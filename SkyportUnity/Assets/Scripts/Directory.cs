using UnityEngine;
using System.Collections.Generic;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 class Kinetic {
  public float offset;
  float momentum,downTime;
  Vector2 last,origin;
  bool held,dragged;
  int finger;
  object first;
  public void Reset(){offset=momentum=0;held=false;}
  public void Stop(){held=false;momentum=0;}
  public void Poll(Pass game,Rect area,float rowHeight,int count,object top,System.Action<int,float> click){
   float dt=Clamp(Time.unscaledDeltaTime,.001f,.08f);
   float limit=Max(0,count*rowHeight-area.height);
   bool down=false,up=false,active=false;
   Vector2 q=Input.mousePosition;
   if(Input.touchCount>0){
    for(int i=0;i<Input.touchCount;i++){
     var t=Input.GetTouch(i);
     if(held?t.fingerId!=finger:t.phase!=TouchPhase.Began)continue;
     if(t.phase==TouchPhase.Canceled){Stop();return;}
     q=t.position;finger=t.fingerId;active=true;
     down=t.phase==TouchPhase.Began;up=t.phase==TouchPhase.Ended;break;
    }
   }else{
    down=Input.GetMouseButtonDown(0);up=Input.GetMouseButtonUp(0);active=Input.GetMouseButton(0)||up;
    if(!held&&area.Contains(game.MapTouch(q)))
     momentum=Clamp(momentum-Input.mouseScrollDelta.y*880,-2700,2700);
   }
   q=game.MapTouch(q)-area.position;
   bool inside=q.x>=0&&q.y>=0&&q.x<area.width&&q.y<area.height;
   if(down&&inside){
    held=true;dragged=Abs(momentum)>65;momentum=0;
    first=top;last=origin=q;downTime=Time.unscaledTime;
   }
   if(held&&!active)Stop();
   if(held){
    if((q-origin).sqrMagnitude>81)dragged=true;
    if(dragged){
     float motion=last.y-q.y;
     offset+=motion;
     momentum=Lerp(momentum,Clamp(motion/dt,-3200,3200),motion==0?.12f:.51f);
     last=q;
    }
    if(up){
     held=false;
     int row=FloorToInt((q.y+offset)/rowHeight);
     if(!dragged&&inside&&first==top&&row<count&&row==FloorToInt((origin.y+offset)/rowHeight)&&Time.unscaledTime-downTime<.75f)
      {game.listClickY=q.y;click(row,q.x);}
    }
   }else{
    offset+=momentum*dt;momentum*=Exp(-7.7f*dt);
    if(Abs(momentum)<4)momentum=0;
   }
   if(offset<0||offset>limit){offset=Clamp(offset,0,limit);momentum=0;}
  }
  public void Rail(Pass g,Rect area,float content){
   if(content<=area.height)return;
   float length=Max(32,area.height*area.height/content);
   g.Box(new Rect(area.xMax+5,area.y+(area.height-length)*offset/(content-area.height),5,length),g.gold,3);
  }
 }
 Kinetic guideScroll=new(),bookScroll=new();
 string query="";
 List<Venue> matches=new();
 int previousPage;
 bool guideBag;
 int guideCategory;
 static readonly string[] guideCategoryNames={"常用","生活","贸易","冒险"};
 static readonly string[][] guideGroups={
  new[]{"dock","bread","mine","smith","gear","guild"},
  new[]{"home","rent","villa","bread","meal","bar","field","pig","fruit"},
  new[]{"shop","bank","auction","desk","yacht"},
  new[]{"gate","mine","ruin","guild","smith","gear"}
 };
 Rect GuideArea=>new Rect(W/2-487,Ht/2-96,968,354);
 Rect LedgerArea=>new Rect(W/2-533,Ht/2+102,592,211);
 static readonly Dictionary<string,string> labels=new(){
  {"home","休息 出生 家 chaoshenggongyu csgy"},{"rent","租房 haifengxiaowu hfxw"},{"villa","购房 haijingbieshu hjbs"},
  {"bread","面粉 交货 maisuimianbaofang msmbf"},{"meal","食物 haiyancanting hyct"},{"bar","工作 打工 dengta jiuguan dtjg"},
  {"shop","开店 卖货 gangkouzahuodian gkzhd"},{"bank","资产 gangwanyinhang gwyh"},{"dock","接单 送货 工作 打工 主城 航线 matoulingban mtlb zhucheng"},
  {"yacht","买船 youtingbowei ytbw"},{"auction","寄拍 haiyunpaimaihang hypmh"},{"smith","锻造 honglutiejiangpu hltjp"},
  {"gear","装备 lierenzhuangbeidian lrzbd"},{"guild","委托 maoxianzhegonghui mxzgh"},{"desk","股票 合约 zhengquanjiaoyisuo zqjys"},
  {"field","种植 nangua nongchang ngnc"},{"pig","养猪 xiaozhumuchang xzmc"},{"fruit","采摘 ganjuguoyuan gjgy"},
  {"gate","出城 beimen bm"},{"mine","采矿 qingyankuangdong qykd"},{"ruin","探索 chaoxiyiji cxyj"}
 };
 void Filter(string value){
  query=value;matches.Clear();guideScroll.Reset();
  string s=query.Trim().ToLowerInvariant().Replace(" ","");
  if(s.Length==0){foreach(string id in guideGroups[guideCategory]){var venue=Place(id);if(venue!=null)matches.Add(venue);}return;}
  foreach(var v in data.venues){
   labels.TryGetValue(v.id,out var hint);
   if((v.name+v.id+hint).ToLowerInvariant().Replace(" ","").Contains(s))matches.Add(v);
  }
 }
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern string GuideInput(float x,float y,float width,float height);
#endif
 void Lists(){
  if(page!=previousPage){
   guideScroll.Stop();bookScroll.Stop();
   if(page==4){guideBag=false;guideCategory=0;Filter("");}
#if UNITY_WEBGL && !UNITY_EDITOR
   if(previousPage==4)GuideInput(0,0,0,0);
#endif
   previousPage=page;
  }
  if(page==4&&!guideBag){
#if UNITY_WEBGL && !UNITY_EDITOR
   string next=GuideInput((padL+(GuideArea.x+2)*scale)/Screen.width,(padT+(GuideArea.y-72)*scale)/Screen.height,(GuideArea.width-5)*scale/Screen.width,56*scale/Screen.height);
   if(next!=null&&next!=query)Filter(next);
#endif
   guideScroll.Poll(this,GuideArea,76,matches.Count,matches.Count>0?matches[0]:null,(row,x)=>Navigate(matches[row]));
  }else if(page==1){
   var list=book==0?state.positions:state.orders;
   bookScroll.Poll(this,LedgerArea,106,list.Count,list.Count>0?list[0]:null,(row,x)=>{
    var t=list[row];
    float y=(bookScroll.offset+listClickY)%106;
    if(y<18||y>79)return;
    if(book==1){if(x>=432&&x<576)Cancel(t);}
    else if(x>=348&&x<455&&t.legacy==0)Reduce(t,.5f);
    else if(x>=462&&x<577)Reduce(t,1);
   });
  }
 }
 float listClickY;
 void ResetGuideInput(){
#if UNITY_WEBGL && !UNITY_EDITOR
  GuideInput(0,0,0,0);
#endif
  Filter("");
 }
 bool GuideTab(float x,float y,float w,string name,bool on){
  var box=new Rect(x,y,w,53);
  Box(box,on?Hex(0xC4A161):Hex(0x203745),8);
  Text(name,x,y+26,23,on?Hex(0x132A31):cream,true,w);
  if(!GUI.Button(box,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void Almanac(){
  float x=W/2-522,y=Ht/2-319;
  Box(new Rect(0,0,W,Ht),new Color(.015f,.03f,.05f,.52f),0);
  Box(new Rect(x,y,1044,638),reliefInk,15);Box(new Rect(x,y,1044,638),reliefEdge,15,1.3f);
  Text("海滨镇",x+35,y+42,34,cream,false,280);
  if(GuideTab(x+600,y+15,145,"地点",!guideBag)&&guideBag){guideBag=false;guideCategory=0;ResetGuideInput();}
  if(GuideTab(x+755,y+15,145,"行囊",guideBag)&&!guideBag){guideBag=true;guideScroll.Stop();ResetGuideInput();}
  if(Btn(x+963,y+14,58,50,"×")){page=0;return;}
  if(guideBag){GuideInventory(x,y);return;}
  for(int i=0;i<guideCategoryNames.Length;i++){
   if(GuideTab(x+35+i*244,y+81,232,guideCategoryNames[i],query.Length==0&&guideCategory==i)){
    guideCategory=i;ResetGuideInput();
   }
  }
  var area=GuideArea;
  Rect input=new Rect(area.x,area.y-72,area.width,56);
  Box(input,Hex(0x081929),10);
#if !UNITY_WEBGL || UNITY_EDITOR
  var style=new GUIStyle(letters){fontSize=22,alignment=TextAnchor.MiddleLeft};
  style.normal.textColor=Color.white;style.padding=new RectOffset(14,10,0,0);
  string next=GUI.TextField(input,query,36,style);
  if(next!=query)Filter(next);
  if(query.Length==0)Text("搜索地点、工作或拼音",input.x+15,input.center.y,18,cream);
#endif
  GUI.BeginGroup(area);
  if(matches.Count==0)Text("没有匹配地点，请换个关键词",30,60,22,cream);
  for(int i=FloorToInt(guideScroll.offset/76);i<matches.Count;i++){
   float top=i*76-guideScroll.offset;if(top>=area.height)break;
   var v=matches[i];bool on=walking==v;
   Box(new Rect(0,top,area.width,68),on?Hex(0x185551):Hex(0x18303D),9);
   if(v.id=="dock")Box(new Rect(0,top+7,4,54),gold,2);
   Text(v.id=="dock"?"白帆码头 · 主城航线":v.name,22,top+34,25,cream,false,610);
   Text(RoundToInt(V.Distance(hero.position,v.point))+" m",680,top+34,21,reliefMuted,false,110);
   Text(on?"行走中":"前往  >",798,top+34,22,gold,true,156);
  }
  GUI.EndGroup();guideScroll.Rail(this,area,matches.Count*76);
  Text("选择地点，自动前往",x+35,y+610,21,reliefMuted);
  if(Btn(x+795,y+580,210,47,"停止导航")){Halt();page=0;}
 }
 void GuideInventory(float x,float y){
  Text("金币",x+42,y+116,24,reliefMuted);
  Text(Coins(state.cash)+" 金",x+42,y+159,40,gold);
  Text("武器  "+WeaponProgression.Name(life.weaponRank),x+42,y+226,24,cream);
  Text("矿石 "+life.ore+"    装备货物 "+life.gear,x+42,y+278,23,cream,false,540);
  Text("食物 "+life.food+"    面包 "+life.bread,x+42,y+322,23,cream,false,540);
  if(Btn(x+42,y+357,310,65,"食用一份  +45")){
   if(life.food<=0)Talk("请先到餐厅购买食物");else if(hp>=100)Talk("体力充足");else{life.food--;hp=Min(100,hp+45);Persist();}
  }
  Box(new Rect(x+540,y+105,2,426),reliefEdge,1);
  Text("经营物资",x+570,y+116,25,reliefMuted);
  Text("南瓜 "+life.stock[0]+"    仔猪 "+life.stock[1]+"    柑橘 "+life.stock[2],x+570,y+174,22,cream,false,440);
  Text("麦 "+life.produce[0]+"    玉米 "+life.produce[1]+"    萝卜 "+life.produce[2],x+570,y+225,22,cream,false,440);
  Text("店铺 "+life.shops+"     待售货值 "+life.inventory+" 金",x+570,y+287,22,cream,false,440);
  Text("累计营业额  "+Money(life.sold*1.5f)+" 金",x+570,y+340,22,cream,false,440);
  Text(life.rentEnd>Now?"租期剩余 "+Seconds(life.rentEnd)+" 秒":"潮声公寓可免费休息",x+570,y+392,20,reliefMuted,false,440);
 }
 void LedgerButton(float x,float y,float w,string label){
  Box(new Rect(x,y,w,60),night,17);Text(label,x,y+30,18,cream,true,w);
 }
}
