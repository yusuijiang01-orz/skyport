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
  ChapterTab(box,name,on,22);
  if(!GUI.Button(box,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void Almanac(){
  float x=W/2-522,y=Ht/2-319;
  Box(new Rect(0,0,W,Ht),new Color(.015f,.03f,.05f,.52f),0);
  AtlasGuide(x,y,guideBag?"行囊":"海滨镇导览");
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
  Box(input,Wash(Color.black,.16f),1);
  BookRule(input.x,input.yMax,input.width,.45f);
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
   var row=new Rect(0,top,area.width-10,73);
   bool over=row.Contains(Event.current.mousePosition);
   if(on||over)Box(row,Wash(brass,on?.16f:.08f),0);
   BookRule(1,top+74,row.width,.24f);
   if(v.id=="dock")Emblem(Trim.Anchor,35,top+36,43);
   else Box(new Rect(29,top+30,12,12),on?cream:brass,6,on?4:1.4f);
   Text(v.id=="dock"?"白帆码头 · 主城步行路线":v.name,75,top+36,22,cream,false,536);
   LedgerText(RoundToInt(V.Distance(hero.position,v.point))+" m",635,top+36,18,quietInk,138);
   Heading(on?"行走中":"前往",793,top+36,20,paperGold,true,143);
   for(int d=-4;d<=4;d++)Box(new Rect(932-Abs(d),top+36+d,2,1),brass,0);
  }
  GUI.EndGroup();guideScroll.Rail(this,area,matches.Count*76);
  Text("选择地点，自动前往",x+35,y+610,21,reliefMuted);
  if(Btn(x+795,y+580,210,47,"停止导航")){Halt();page=0;}
 }
 void GuideInventory(float x,float y){
  const float col=433;
  void Pair(float left,float top,string name,string value){
   Text(name,left,top,19,quietInk,false,160);
   LedgerText(value,left+156,top,20,cream,col-156);
   BookRule(left,top+24,col,.17f);
  }
  float a=x+46,b=x+566;
  Stroke(x+521,y+109,x+521,y+583,Wash(brass,.29f));
  AtlasGem(x+521,y+346,5,brass);
  Emblem(Trim.Sword,a+23,y+134,53);
  Heading("随身物品",a+62,y+134,27,paperGold);
  LedgerText(Coins(state.cash)+" 金",a+202,y+134,23,paperGold,230);
  if(CanSwitchWeapon){
   float slot=439f/(1+(HasIai?1:0)+(HasHammer?1:0)+(HasWheel?1:0)+(HasPhoton?1:0)+(HasSpear?1:0));
   float left=a;
   void WeaponButton(string id,string label){
    if(IaiOption(left,y+173,slot-4,55,slot<80&&label.Length==4?label.Substring(2):label,Katana.equipped==id))EquipWeapon(id);
    left+=slot;
   }
   WeaponButton("","原剑");
   if(HasIai)WeaponButton(IaiId,IaiLabel);
   if(HasHammer)WeaponButton(HammerId,HammerLabel);
   if(HasPhoton)WeaponButton(PhotonId,PhotonLabel);
   if(HasWheel)WeaponButton(WheelId,WheelLabel);
   if(HasSpear)WeaponButton(SpearId,SpearLabel);
  }else Pair(a,y+201,"武器",EquippedName);
  Pair(a,y+253,"矿石",life.ore.ToString());
  Pair(a,y+305,"琥珀",life.amber.ToString());
  Pair(a,y+357,"装备货物",life.gear.ToString());
  Pair(a,y+409,"食物",life.food.ToString());
  Pair(a,y+461,"面包",life.bread.ToString());
  Text("体力  "+hp+" / 100",a,y+551,18,quietInk);
  if(Btn(a+179,y+522,254,56,"进食    体力 +45",true)){
   if(life.food<=0)Talk("请先到餐厅购买食物");else if(hp>=100)Talk("体力充足");else{life.food--;hp=Min(100,hp+45);Persist();}
  }
  Emblem(Trim.Seed,b+23,y+134,54);Heading("经营物资",b+62,y+134,27,paperGold);
  Pair(b,y+201,"货物","南瓜 "+life.stock[0]+"    仔猪 "+life.stock[1]+"    柑橘 "+life.stock[2]);
  Pair(b,y+253,"农产","麦 "+life.produce[0]+"    玉米 "+life.produce[1]+"    萝卜 "+life.produce[2]);
  Pair(b,y+305,"商铺 / 饲料",life.shops+" 家     "+life.feed+" 份");
  Pair(b,y+357,"待售货值",life.inventory+" 金");
  Pair(b,y+409,"累计营业额",Money(life.sold*1.5f)+" 金");
  Text("种子   瓜 "+SeedCount(0)+"    麦 "+SeedCount(1)+"    玉米 "+SeedCount(2)+"    萝卜 "+SeedCount(3),b,y+469,19,mint,false,442);
  Text(life.rentEnd>Now?"租期剩余 "+Seconds(life.rentEnd)+" 秒":"潮声公寓可免费休息",b,y+551,19,quietInk,false,col);
 }
 void LedgerButton(float x,float y,float w,string label){
  Box(new Rect(x,y,w,60),night,17);Text(label,x,y+30,18,cream,true,w);
 }
}
