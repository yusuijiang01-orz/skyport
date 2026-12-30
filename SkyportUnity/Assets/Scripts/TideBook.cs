using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 Texture2D journalArt,bookGrain;
 Font headingFont;
 int lastWindow;
 float windowStart;
 float WindowOpen=>SmoothStep(0,1,(Time.unscaledTime-windowStart)/.22f);
 static readonly Color oldInk=Hex(0x102426),paperGold=Hex(0xe9c995),quietInk=Hex(0xadc1bd);
 static Color Wash(Color c,float alpha){c.a=alpha;return c;}
 void BindJournal(){
  journalArt=Resources.Load<Texture2D>("Headland/HarborMorning");
  headingFont=Resources.Load<Font>("HarborMincho");
  if(!headingFont)headingFont=font;
  // A small repeating linen weave, generated once without touching the world seed.
  var points=new Color32[128*128];var jitter=new System.Random(372);
  for(int i=0;i<points.Length;i++){
   byte v=(byte)(218+jitter.Next(21)+(i%2)*5+(i/128%2)*6);
   points[i]=new Color32(v,v,v,255);
  }
  bookGrain=new Texture2D(128,128,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat};
  bookGrain.SetPixels32(points);bookGrain.Apply(true,true);
 }
 void Heading(string s,float x,float y,int size,Color c,bool center=false,float width=350){
  var previous=letters.font;letters.font=headingFont;
  Text(s,x,y,size,c,center,width);letters.font=previous;
 }
 void Stroke(float x,float y,float x2,float y2,Color c,float width=1){
  if(Event.current.type!=EventType.Repaint)return;
  float angle=Atan2(y2-y,x2-x)*Rad2Deg,len=Sqrt((x2-x)*(x2-x)+(y2-y)*(y2-y));
  var prev=GUI.matrix;
  GUI.matrix=prev*Matrix4x4.TRS(new V(x,y,0),Quaternion.Euler(0,0,angle),V.one);
  Box(new Rect(0,-width*.5f,len,width),c,0);GUI.matrix=prev;
 }
 void Rose(float cx,float cy,float r,bool swing=false){
  if(Event.current.type!=EventType.Repaint)return;
  Box(new Rect(cx-r,cy-r,2*r,2*r),Wash(brass,.78f),r,1.24f);
  Box(new Rect(cx-r*.86f,cy-r*.86f,1.72f*r,1.72f*r),Wash(brass,.42f),r,1);
  var old=GUI.matrix;
  float angle=swing?Sin(Time.unscaledTime*.91f)*12:0;
  for(int i=0;i<8;i++){
   GUI.matrix=old*Matrix4x4.TRS(new V(cx,cy,0),Quaternion.Euler(0,0,i*45+angle),V.one);
   float h=(i%2==0?1.29f:.74f)*r;
   Stroke(-r*.14f,-r*.15f,0,-h,brass,1.4f);Stroke(0,-h,.14f*r,-.15f*r,brass,1.4f);
   if(i%2==0)Stroke(0,0,0,-h,cream,r*.066f);
  }
  GUI.matrix=old;AtlasGem(cx,cy,r*.21f,cream);
 }
 void Linen(Rect rect,Color tint){
  if(Event.current.type!=EventType.Repaint)return;
  var c=GUI.color;GUI.color=tint;
  GUI.DrawTextureWithTexCoords(rect,bookGrain,new Rect(0,0,rect.width/103,rect.height/103));
  GUI.color=c;
 }
 void Book(Rect r){
  Box(new Rect(r.x-4,r.y+7,r.width+8,r.height),new Color(.012f,.027f,.032f,.5f),3);
  Linen(r,new Color(.064f,.133f,.14f,.985f));
  Box(r,Wash(brass,.55f),1,1);
  Box(new Rect(r.x+6,r.y+6,r.width-12,r.height-12),Wash(brass,.2f),1,1);
  for(int i=0;i<2;i++)for(int j=0;j<2;j++){
   float x=i==0?r.x+6:r.xMax-6,y=j==0?r.y+6:r.yMax-6;
   float a=i==0?1:-1,b=j==0?1:-1;
   Stroke(x,y,x+26*a,y,brass,1.3f);Stroke(x,y,x,y+26*b,brass,1.3f);
   Stroke(x,y+15*b,x+15*a,y,brass,1);AtlasGem(x,y,2,brass);
  }
 }
 void HarborPicture(Rect r,float shade){
  if(!journalArt||Event.current.type!=EventType.Repaint)return;
  float v=Clamp(r.height/r.width*1.777f,.15f,1);
  GUI.DrawTextureWithTexCoords(r,journalArt,new Rect(0,(1-v)*.56f,1,v));
  Box(r,new Color(.012f,.048f,.068f,shade),0);
 }
 void BookRule(float x,float y,float width,float opacity=.33f){
  Box(new Rect(x,y,width,1),Wash(brass,opacity),0);
 }
 void LedgerText(string text,float x,float y,int size,Color c,float width){
  size=ReadableSize(text,size,width);
  letters.fontSize=size;letters.alignment=TextAnchor.MiddleRight;
  letters.normal.textColor=c;GUI.Label(new Rect(x,y-size*.78f,width,size*1.56f),text,letters);
 }
 void ChapterTab(Rect r,string title,bool active,int size){
  bool over=r.Contains(Event.current.mousePosition);
  if(over)Box(r,Wash(brass,.07f),0);
  Heading(title,r.x,r.center.y-2,size,active?paperGold:over?cream:quietInk,true,r.width);
  BookRule(r.x+9,r.yMax-3,r.width-18,active?.82f:.17f);
  if(active)AtlasGem(r.center.x,r.yMax-3,4,brass);
 }
 bool Chapter(float x,float y,float w,float h,string title,bool on=false){
  Rect r=new Rect(x,y,w,h);
  ChapterTab(r,title,on,Min(20,FloorToInt((w-10)/Max(1,title.Length))));
  if(!GUI.Button(r,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void TabSurface(Rect r,string title,bool on,int size,bool bodyFont=false){
  bool over=r.Contains(Event.current.mousePosition);
  Box(r,over?Hex(0x365654):on?Hex(0x214744):Wash(Color.black,.14f),1);
  if(on||over){
   Box(r,Wash(brass,over?.95f:.73f),1,1.2f);
   if(r.width>=140)for(int i=0;i<2;i++){
    float a=i==0?r.x+10:r.xMax-10;
    AtlasGem(a,r.center.y,3.4f,brass);
   }
  }else BookRule(r.x,r.yMax-1,r.width,.39f);
  size=Min(size,Max(12,FloorToInt((r.width-(on?20:7))/Max(1,title.Length))));
  if(!bodyFont&&(on||r.height>49)&&title.Length<11)Heading(title,r.x,r.center.y,size,on?paperGold:cream,true,r.width);
  else Text(title,r.x,r.center.y,size,over?paperGold:cream,true,r.width);
 }
 bool ClosePage(Rect r){
  bool hover=r.Contains(Event.current.mousePosition);
  var p=r.center;
  if(hover)Box(new Rect(p.x-18,p.y-18,36,36),Wash(brass,.17f),18);
  for(int n=-1;n<=1;n+=2)Stroke(p.x-8,p.y-8*n,p.x+8,p.y+8*n,hover?cream:brass,2);
  if(!GUI.Button(r,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void PageTurn(){
  if(lastWindow!=page){lastWindow=page;windowStart=Time.unscaledTime;}
  if(page==0){PlayHUD();return;}
  var old=GUI.matrix;var tint=GUI.color;
  if(Event.current.type==EventType.Repaint){
   float v=1-WindowOpen;
   GUI.color=Wash(tint,1-.66f*v);
   GUI.matrix=old*Matrix4x4.Translate(page==6?V.right*(51*v):V.up*(16*v));
  }
  Panel();GUI.color=tint;GUI.matrix=old;
 }
 // Windows offline opening. The port stays live without advancing the save clock.
 bool nativeTitle;
 int titleChoice,requestedChoice=-1;
 Vector2 lastHover;
 void PortPanorama(){
  float t=Time.unscaledTime;
  cam.transform.position=new V(25.4f+4*Sin(t*.13f),5.25f+.44f*Sin(t*.28f),-38.7f+1.9f*Cos(t*.15f));
  cam.transform.LookAt(new V(12.7f,3.4f,-25.3f+1.8f*Sin(t*.13f)));
 }
 void TitleInput(){
  if(Input.GetKeyDown(KeyCode.DownArrow))titleChoice=(titleChoice+1)%3;
  if(Input.GetKeyDown(KeyCode.UpArrow))titleChoice=(titleChoice+2)%3;
  if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))requestedChoice=titleChoice;
  if(requestedChoice>=0){
   int pick=requestedChoice;requestedChoice=-1;Cue(1);
   if(pick==0){
    nativeTitle=false;TownTime();Follow();
    if(state.prologuePending)BeginPrologue();
    return;
   }
   if(pick==1)SetTier((tier+1)%3);
   if(pick==2)Application.Quit();
  }
  PortPanorama();
 }
 void DrawPortTitle(){
  float x=W*.073f,y=Ht*.5f;
  FadeInk(new Rect(0,-Ht*.33f,W*.55f,Ht*1.66f),.99f);
  Rose(x+140,y-228,26,true);
  Heading("浮空港",x-28,y-143,89,cream,true,338);
  BookRule(x+1,y-75,66,.65f);BookRule(x+213,y-75,66,.65f);
  Heading("S K Y P O R T",x+60,y-76,17,paperGold,true,160);
  for(int i=0;i<3;i++){
   var r=new Rect(x-6,y+10+i*64,313,61);
   if(Event.current.type==EventType.Repaint&&lastHover!=Event.current.mousePosition&&r.Contains(Event.current.mousePosition))titleChoice=i;
   bool selected=i==titleChoice;
   float cy=r.center.y;
   string name=i==0?(state.prologuePending?"开始游戏":"继续旅程"):i==1?"画质    "+tiers[tier]:"退出游戏";
   AtlasGem(x+18,cy,selected?7+Sin(Time.unscaledTime*3):3,selected?paperGold:Wash(cream,.6f));
   if(selected)Stroke(x,cy,x+39,cy,brass);
   Heading(name,x+(selected?56:46),cy,26,selected?paperGold:cream);
   if(GUI.Button(r,"",GUIStyle.none))requestedChoice=i;
  }
  if(Event.current.type==EventType.Repaint)lastHover=Event.current.mousePosition;
  Text("本地存档",x+49,y+242,16,quietInk);
 }
 void StoryLine(string line,bool welcome){
  float y=Ht-(welcome?88:62);
  var r=new Rect(W/2-403,Ht-126,806,1);
  BookRule(r.x,r.y,806,.42f);AtlasGem(W/2,r.y,4,brass);
  int mark=line.IndexOf('：');
  if(mark>0&&mark<6){
   Text(line.Substring(0,mark),W/2-125,y-36,18,paperGold,true,250);
   line=line.Substring(mark+1);
  }
  Heading(line,W/2-507,y,Min(30,930/Max(1,line.Length)),cream,true,1014);
 }
}
