using System;
using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 // Cells 0..8 run left to right, from the door towards the windows.
 [Serializable] public class HousePiece {
  public int kind,cell,turn;
 }
 [Serializable] public class HousingSave {
  public bool open;
  public long lease;
  public HousePiece[] pieces=Array.Empty<HousePiece>();
  public bool Visible(bool owned,long end,long now)=>open&&(owned?lease==0:end>now&&lease==end);
  public bool Valid(){
   if(pieces==null||pieces.Length>3)return false;
   int cells=2,kinds=0; // reserve cell 1 for arrival
   foreach(var p in pieces){
    if(p==null||p.kind<0||p.kind>2||p.cell<0||p.cell>8||p.turn<0||p.turn>3||
       (cells&(1<<p.cell))!=0||(kinds&(1<<p.kind))!=0)return false;
    cells|=1<<p.cell;kinds|=1<<p.kind;
   }
   return true;
  }
  public HousePiece Find(int kind)=>Array.Find(pieces,p=>p.kind==kind);
  public bool PlacePiece(int kind,int cell,bool rotate=false){
   if(!Valid()||kind<0||kind>2||cell<0||cell>8||cell==1)return false;
   var p=Find(kind);
   if(rotate){
    if(p==null)return false;
    p.turn=(p.turn+1)%4;return true;
   }
   if(Array.Exists(pieces,q=>q.cell==cell))return false;
   if(p==null){
    p=new HousePiece{kind=kind};
    Array.Resize(ref pieces,pieces.Length+1);
    pieces[pieces.Length-1]=p;
   }
   p.cell=cell;return true;
  }
 }
 [Serializable] class HouseReply {
  public bool ok=false,failed=false;
  public HousePiece[] pieces=null;
 }
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern string HousingVisit(int mode);
#endif
 HousingSave roomLayout;
 Transform houseRoot,houseMark;
 readonly Transform[] fittings=new Transform[3];
 readonly string[] fittingNames={"床","桌椅","灯"};
 V houseReturn,roomPos;
 Quaternion houseFacing;
 float houseYaw,visitWait;
 int chosen;
 bool visiting,arranging;
 bool HasHome=>state.manor||life.rentEnd>Now;
 HousingSave MyHome {
  get {
   // Legacy saves can deserialize with the nested object or its array missing.
   if(life.house?.pieces==null)life.house=new HousingSave();
   return life.house;
  }
 }
 void HousingMenu(){
  float x=(W-610)/2+25,y=(Ht-528)/2;
  var h=MyHome;
  bool active=HasHome,visible=h.Visible(state.manor,life.rentEnd,Now);
  string label=state.manor?"已购置":active?"租期剩余 "+Seconds(life.rentEnd)+" 秒":"尚未入住";
  Text(label+"   ·   "+(visible?"已开放参观":"私密")+"   ·   家具随存档保留",x,y+101,18,cream,false,560);
  if(visitWait>0){
   if(Btn(x,y+160,560,62,"正在寻找开放住宅 · 取消"))CancelVisit();
   return;
  }
  bool Button(int row,int col,string s,bool on=false)=>Btn(x+col*286,y+135+row*75,274,62,s,on);
  if(active&&Button(0,0,"进入住宅",true)){EnterHousing(h,false);return;}
  if(active&&Button(0,1,"休息 · 恢复体力")){hp=100;Persist();Talk("体力已恢复");}
  if(!state.manor){
   if(Button(active?1:0,0,active?"续租一天 · "+data.rent+" 金":"租住一天 · "+data.rent+" 金")&&Spend(data.rent)){
    life.rentEnd=Math.Max(Now,life.rentEnd)+Ticks(data.daySeconds);
    h.open=false;Persist();Talk("租住成功 · 新租期默认私密");return;
   }
   if(Button(active?1:0,1,"买下别墅 · 64 金")){
    if(state.cash>=64)h.open=false;
    Purchase(0);return;
   }
  }else if(Button(1,1,"转售别墅 · 56 金")){
   if(state.positions==null||state.positions.Exists(t=>t.legacy>0)){Talk("请先结清旧抵押仓位");return;}
   h.open=false;state.manor=false;state.cash+=56;Persist();Talk("别墅已售出");return;
  }
  if(active&&Button(2,0,visible?"关闭参观":"开放参观",visible)){
   if(!shared&&!visible){Talk("请登录联网账号后开放");return;}
   h.open=!visible;h.lease=state.manor?0:life.rentEnd;
   Persist();Talk(h.open?"同步后可供他人只读参观":"同步后关闭参观");
  }
  if(Button(active?2:1,1,"随机参观 · 只读")){
#if UNITY_WEBGL && !UNITY_EDITOR
   if(shared){HousingVisit(1);visitWait=16;return;}
#endif
   Talk("请在网页中登录后参观");
  }
  Text("开放后仅展示家具布局，其他玩家不能改动。",x,y+403,17,mint,false,560);
  Text("租期结束后保留家具，续租可再入住。",x,y+444,17,cream,false,560);
 }
 void CancelVisit(){
#if UNITY_WEBGL && !UNITY_EDITOR
  HousingVisit(-1);
#endif
  visitWait=0;
 }
 void CheckVisit(float dt){
  if(page!=5||location?.id!="villa"||!shared){CancelVisit();return;}
  if((visitWait-=dt)<=0){CancelVisit();Talk("连接超时，请重试");return;}
#if UNITY_WEBGL && !UNITY_EDITOR
  string raw=HousingVisit(0);
  if(string.IsNullOrEmpty(raw))return;
  visitWait=0;
  HouseReply reply=null;
  try{reply=JsonUtility.FromJson<HouseReply>(raw);}catch(ArgumentException){}
  if(reply==null||reply.failed){Talk("无法连接，请稍后再试");return;}
  if(!reply.ok){Talk("暂时没有其他开放的住宅");return;}
  EnterHousing(new HousingSave{pieces=reply.pieces},true);
#endif
 }
 static V HouseCell(int n)=>new V((n%3-1)*2.65f,0,(n/3-1)*2.6f);
 void EnterHousing(HousingSave layout,bool guest){
  if(roomLayout!=null||(!guest&&!HasHome))return;
  if(!layout.Valid()){Talk("家具布局异常，未修改存档");return;}
  if(!houseRoot)BuildHousing();
  houseReturn=hero.position;houseFacing=hero.rotation;houseYaw=orbit;
  Halt();page=0;inspect=aboard=false;orbit=0;
  roomLayout=layout;visiting=guest;arranging=false;chosen=0;
  roomPos=HouseCell(1);hero.position=houseRoot.position+roomPos;hero.rotation=Quaternion.identity;
  houseRoot.gameObject.SetActive(true);ShowPieces();HouseCamera();
 }
 void LeaveHousing(){
  Halt();hero.position=houseReturn;hero.rotation=houseFacing;orbit=houseYaw;
  houseRoot.gameObject.SetActive(false);
  roomLayout=null;arranging=visiting=false;Follow();
 }
 void ShowPieces(){
  for(int i=0;i<3;i++){
   var p=roomLayout.Find(i);var obj=fittings[i];
   obj.gameObject.SetActive(p!=null);
   if(p==null)continue;
   obj.localPosition=HouseCell(p.cell);obj.localRotation=Quaternion.Euler(0,p.turn*90,0);
  }
  var selected=roomLayout.Find(chosen);
  houseMark.gameObject.SetActive(arranging&&selected!=null);
  if(selected!=null)houseMark.localPosition=HouseCell(selected.cell);
 }
 static bool TouchesPiece(V pos,int kind,int cell){
  V d=pos-HouseCell(cell);
  float extent=kind==2?.54f:1.14f;
  return Abs(d.x)<extent&&Abs(d.z)<extent;
 }
 bool RoomFree(V pos){
  foreach(var p in roomLayout.pieces)if(TouchesPiece(pos,p.kind,p.cell))return false;
  return true;
 }
 void HouseCamera(){
  orbit=0;
  cam.transform.position=houseRoot.position+new V(0,8.1f,-9.4f);
  cam.transform.LookAt(houseRoot.position+new V(0,.3f,.35f));
 }
 // Run after Tick and Follow. The annex is outside Free(), so integrate Mio's
 // existing velocity here, with sliding against the room and its furniture.
 void HousingTick(float dt){
  if(visitWait>0)CheckVisit(dt);
  if(roomLayout==null)return;
  if(!visiting&&!HasHome){LeaveHousing();Talk("租期结束，家具已保留");return;}
  if(walking!=null)Halt();
  if(!arranging&&page==0){
   V next=roomPos;next.x=Clamp(next.x+velocity.x*dt,-3.72f,3.72f);
   if(RoomFree(next))roomPos=next;
   next=roomPos;next.z=Clamp(next.z+velocity.z*dt,-3.6f,3.6f);
   if(RoomFree(next))roomPos=next;
  }
  hero.position=houseRoot.position+roomPos+V.up*lift;
  HouseCamera();
 }
 void EditHome(int cell,bool rotate=false){
  if(visiting||!arranging||!HasHome||roomLayout!=life.house)return;
  if(!rotate&&TouchesPiece(roomPos,chosen,cell)){Talk("请先移开角色");return;}
  if(!roomLayout.PlacePiece(chosen,cell,rotate)){Talk(rotate?"请先摆放家具":"这里已有家具");return;}
  ShowPieces();Persist();
 }
 bool HousingHUD(){
  if(roomLayout==null)return false;
  float x=W/2-264;
  Box(new Rect(x-8,12,544,arranging?146:75),night,12);
  Text(visiting?"邻居家 · 只读参观":state.manor?"海景别墅":"租住中 · "+Seconds(life.rentEnd)+" 秒",x+10,49,18,cream);
  if(Btn(x+397,21,128,55,"离开住宅")){LeaveHousing();return true;}
  if(visiting)return true;
  if(Btn(x+240,21,146,55,arranging?"完成布置":"布置家具",arranging)){
   arranging=!arranging;ShowPieces();
  }
  if(!arranging)return true;
  for(int i=0;i<3;i++){
   if(Btn(x+i*128,90,120,56,fittingNames[i]+(roomLayout.Find(i)==null?" · 待放":""),chosen==i)){
    chosen=i;ShowPieces();
   }
  }
  if(Btn(x+384,90,140,56,"旋转 90°"))EditHome(0,true);
  float left=W-302;
  Box(new Rect(left-8,102,286,223),night,12);
  Text("选格摆放或移动",left,126,17,mint,true,268);
  for(int n=0;n<9;n++){
   var p=Array.Find(roomLayout.pieces,a=>a.cell==n);
   float px=left+n%3*90,py=144+(2-n/3)*59;
   if(n==1){Text("入口",px,py+26,17,cream,true,84);continue;}
   if(Btn(px,py,84,53,p==null?"空位":fittingNames[p.kind],p?.kind==chosen))EditHome(n);
  }
  return true;
 }

 void BuildHousing(){
  houseRoot=Node("Sea glass suite",transform,At(200,-200));
  Color oak=Hex(0x875441),sand=Hex(0xf7dbab),blue=Hex(0x368394),tile=Hex(0x21536b),linen=Hex(0xfff1d6);
  var f=new Form();
  void B(float x,float y,float z,float w,float h,float d,Color c)=>f.Block(new V(x,y,z),new V(w,h,d),c);
  for(int i=0;i<20;i++)B(0,-.09f,-3.8f+i*.4f,8.2f,.18f,.393f,i%3==0?Hex(0xd99b69):Hex(0xe5ad78));
  B(0,1.6f,4,8.3f,3.2f,.16f,linen);
  B(0,.48f,3.89f,8.2f,.96f,.1f,blue);
  B(0,.98f,3.8f,8.2f,.12f,.27f,oak);
  for(int i=-1;i<=1;i++){
   float x=i*2.65f;
   B(x,2,3.85f,2.3f,1.94f,.1f,tile);
   B(x,2,3.77f,2.08f,1.74f,.08f,Hex(0x87d7eb));
   B(x,1.42f,3.71f,2.08f,.54f,.06f,blue);
   B(x,2,3.65f,.07f,1.74f,.08f,linen);
   B(x,2.2f,3.65f,2.08f,.068f,.08f,linen);
  }
  for(int s=-1;s<=1;s+=2){
   B(4.05f*s,.41f,0,.16f,.82f,8,tile);
   B(4.05f*s,.86f,0,.24f,.1f,8,sand);
   B(2.55f*s,.14f,-3.98f,3,.28f,.13f,oak);

  }
  f.Pipe(V.zero,V.up*.012f,1.7f,1.7f,sand,36);
  f.Pipe(V.zero,V.up*.016f,1.56f,1.56f,blue,36);
  B(0,.012f,-3.55f,1.84f,.024f,.7f,tile);
  f.Finish("Bay windows",houseRoot,toon);
  f=new Form();
  for(int i=0;i<4;i++){
   Quaternion r=Quaternion.Euler(0,i*90,0);
   f.Block(r*new V(0,.035f,1.16f),new V(2.36f,.03f,.05f),mint,r);
  }
  houseMark=f.Finish("Selected",houseRoot,toon);
  f=new Form();
  B(0,.24f,0,1.55f,.4f,2.13f,oak);
  B(0,.63f,1,1.6f,1,.14f,oak);
  B(0,.5f,0,1.49f,.23f,2,linen);
  B(0,.63f,-.31f,1.52f,.15f,1.41f,blue);
  B(0,.72f,-.76f,1.53f,.04f,.16f,sand);
  foreach(float x in new[]{-.36f,.36f})f.Ball(new V(x,.7f,.66f),new V(.35f,.13f,.24f),linen);
  fittings[0]=f.Finish("Bed",houseRoot,toon);
  f=new Form();
  f.Pipe(V.zero,V.up*.76f,.23f,.1f,oak);
  f.Pipe(V.up*.73f,V.up*.83f,.62f,.62f,sand,24);
  f.Pipe(V.up*.83f,V.up*1.08f,.11f,.07f,blue);
  f.Ball(V.up*1.13f,new V(.15f,.12f,.15f),hot);
  for(int s=-1;s<=1;s+=2){
   B(s*.82f,.44f,0,.48f,.1f,.58f,oak);
   B(s*1.04f,.7f,0,.08f,.64f,.58f,blue);
   for(int j=0;j<4;j++)B(s*.82f+(j%2-.5f)*.34f,.23f,(j/2-.5f)*.43f,.06f,.45f,.06f,oak);
  }
  fittings[1]=f.Finish("Bistro",houseRoot,toon);
  f=new Form();
  f.Pipe(V.zero,V.up*.12f,.33f,.22f,tile,16);
  f.Pipe(V.up*.1f,V.up*1.8f,.055f,.04f,oak);
  f.Beam(V.up*1.8f,new V(.4f,1.8f,0),.07f,oak);
  f.Pipe(new V(.4f,1.32f,0),new V(.4f,1.8f,0),.39f,.18f,Hex(0xffb447),16);
  f.Ball(new V(.4f,1.32f,0),V.one*.19f,linen);
  fittings[2]=f.Finish("Reading lamp",houseRoot,toon);
 }
}