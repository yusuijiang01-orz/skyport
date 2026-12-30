using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
public partial class Pass {
 float padL,padR,padB,padT;
 Vector2 Origin=>new Vector2(padL,padT);
 Vector2 MapTouch(Vector2 q)=>(new Vector2(q.x,Screen.height-q.y)-Origin)/scale;
#if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")]static extern float HarborInset(int n);
 [System.Runtime.InteropServices.DllImport("__Internal")]static extern void HarborDesk(int id,float x,float y,float w,float h);
#endif
 int oldDesk=-2;Rect oldPlot;
 void SafeControls(){
#if UNITY_WEBGL && !UNITY_EDITOR
  padL=Screen.width*HarborInset(0);padR=Screen.width*HarborInset(1);
  padT=Screen.height*HarborInset(2);padB=Screen.height*HarborInset(3);
  int id=page==1&&shared&&!hidden?contract:-1;
  var plot=new Rect((padL+(W/2-532)*scale)/Screen.width,(padT+(Ht/2-135)*scale)/Screen.height,590*scale/Screen.width,166*scale/Screen.height);
  if(id!=oldDesk||plot!=oldPlot){
   HarborDesk(id,plot.x,plot.y,plot.width,plot.height);oldDesk=id;oldPlot=plot;
  }
#else
  var a=Screen.safeArea;
  padL=a.x;padR=Screen.width-a.xMax;padT=Screen.height-a.yMax;padB=a.y;
#endif
 }
 Texture2D island;
 const int Span=160;
 Color32[] tiles=new Color32[Span*Span];
 Vector2 mapPos=Vector2.one*999;
 static readonly Vector2[] houses={new(-8,-42),new(8,-42),new(-10,-31),new(-8,-21),new(8,-21),new(-10,-53),new(9.6f,-53),new(0,-53)};
 void BakeMap(Vector2 p){
  if(!island){island=new Texture2D(Span,Span,TextureFormat.RGBA32,false);island.wrapMode=TextureWrapMode.Clamp;}
  mapPos=p;
  bool archipelago=CurrentIsle>=0;
  Color32 forest=Hex(0x778475),shore=Hex(0xcfbf98),paving=Hex(0xe2d5b5),block=Hex(0x887665),ocean=Hex(0x47777b),lawn=Hex(0xa9ad8b),pool=Hex(0x599698),jetty=Hex(0x90795e);
  for(int j=0;j<Span;j++){
   float lane=Track(p.y+(j-79.5f)*.225f);
   for(int i=0;i<Span;i++){
   float dx=i-79.5f,dz=j-79.5f;
   int k=j*Span+i;
   if(dx*dx+dz*dz>6350){tiles[k]=default;continue;}
   float x=p.x+dx*.225f,z=p.y+dz*.225f,r=x*x+(z+31)*(z+31);
   var c=forest;
   if(z< -6&&z> -60&&x> -19){
    c=x>13?ocean:x>12?shore:lawn;
    if(x>13&&x<25&&Abs(z+31)<2)c=jetty;
    if(x<=12&&(Abs(x)<2||Abs(z+31)<2||Abs(z+47)<1||x>10||r<28))c=paving;
    if(r<6)c=pool;
    if(Abs(z+12)<3.5f&&Abs(Abs(x)-4)<3)c=x<0?shore:forest;
    if(x< -13&&Abs(Repeat(z+56,8)-3)<2.8f)c=block;
    foreach(var b in houses)if(Abs(b.x-x)<(b.x==0?4:3)&&Abs(b.y-z)<3)c=block;
   }else if(z>=-6&&x<PierEnd){
    c=Bank(x,z)<2.15f?ocean:Abs(x-lane)<(z>20?2.1f:1.4f)?paving:lawn;
    if(Bridge(x,z))c=jetty;
    foreach(var hut in villageHomes)if(Abs(x-hut.x)<3.11f&&Abs(z-hut.y)<2.66f)c=block;
   }else if(Abs(x)<1.5f)c=shore;
   if(x>=PierEnd){
    c=z>=SouthRoad-1.5f?paving:ocean;
    if(CausewayFloor(x,z))c=jetty;
    if(ParkSurface(x,z))c=ParkWalkable(x,z)?paving:block;
   }
   if(capitalGrid!=null&&z>=SouthRoad){
    float cx=x-CapitalOrigin.x,cz=z-CapitalOrigin.z;
    c=capitalGrid.TryHeight(cx,cz,out float elevation)?(Abs(cx)<5||Abs(cz)<4?paving:lawn):block;
   }
   if(archipelago)c=IsleWorld.Land(x,z)>=0?lawn:IsleWorld.Surface(x,z,out _,out _)?jetty:ocean;
   float f=(1-.27f*SmoothStep(0,1,Clamp01((dx*dx+dz*dz-3900)/2450f)))*(.962f+.065f*PerlinNoise(i*.16f,j*.16f));
   tiles[k]=new Color32((byte)(c.r*f),(byte)(c.g*f),(byte)(c.b*f),227);
  }
  }
  island.SetPixels32(tiles);island.Apply(false,false);
 }
 void CompassHUD(){
  if(inspect){if(Btn(W-185,26,157,56,"返回游戏"))inspect=false;return;}
  var menu=Handheld?new Rect(W-112,12,104,104):new Rect(W-82,22,54,54);
  var b=menu.center;
  float rad=Handheld?36:25;
  Box(new Rect(b.x-rad,b.y-rad,rad*2,rad*2),night,rad);
  Box(new Rect(b.x-rad,b.y-rad,rad*2,rad*2),brass,rad,1.15f);
  for(int n=-1;n<=1;n++)Box(new Rect(b.x-rad*.44f,b.y+n*rad*.24f-1,rad*(n==1?.6f:.88f),2.2f),cream,1);
  if(unreadLoss)Box(new Rect(b.x+rad*.52f,b.y-rad,13,13),hot,7);
  if(GUI.Button(menu,"",GUIStyle.none)){Cue(1);page=6;return;}
  Vector2 p=new Vector2(hero.position.x,hero.position.z);
  var map=LocalChart;var mid=map.center;
  float r=Handheld?82:72;
  if(Event.current.type==EventType.Repaint){
   if(!island||(mapPos-p).sqrMagnitude>.09f)BakeMap(p);
   void Disc(float d,Color color,float border=0)=>Box(new Rect(mid.x-d,mid.y-d,d*2,d*2),color,d,border);
   Disc(r+5,night);
   GUI.DrawTexture(new Rect(mid.x-r,mid.y-r,r*2,r*2),island);
   Disc(r+1,brass,1.6f);
   Disc(r-4,new Color(1,.94f,.8f,.48f),.9f);
   foreach(var v in data.venues){
    var delta=new Vector2(v.x-p.x,p.y-v.z)*(r/18f);
    bool target=pin==v;
    if(!target&&(delta.sqrMagnitude>(r-8)*(r-8)||delta.sqrMagnitude<126))continue;
    Vector2 m=mid+Vector2.ClampMagnitude(delta,r-8);
    if(target)AtlasGem(m.x,m.y,8,Hex(0xffbd50));
    else{
     Box(new Rect(m.x-5,m.y-5,10,10),enamel,5);
     Box(new Rect(m.x-2,m.y-2,4,4),cream,2);
    }
   }
   var old=GUI.matrix;
   GUI.matrix=old*Matrix4x4.TRS(new Vector3(mid.x,mid.y,0),Quaternion.Euler(0,0,orbit),Vector3.one);
   Box(new Rect(-10,-10,20,20),enamel,10);
   for(int i=0;i<8;i++)Box(new Rect(-1-i,-12+i*2,2+i*2,2.3f),cream,0);
   GUI.matrix=old;
   Box(new Rect(mid.x-11,mid.y-r-11,22,22),enamel,11);
   Text("N",mid.x-11,mid.y-r,15,cream,true,22);
   AtlasGem(mid.x,mid.y+r+1,4,cream);
   AtlasGem(mid.x-r-1,mid.y,3,cream);
   AtlasGem(mid.x+r+1,mid.y,3,cream);
   if(!Handheld){
    float y=mid.y-r-35;
    FadeInk(new Rect(0,y-17,239,35),.79f);
    AtlasGem(44,y,7,cream);
    Text(CapitalExploring?CapitalDistrict():District(),63,y,20,cream,false,250);
   }
  }
  if(GUI.Button(map,"",GUIStyle.none)){Cue(1);if(CurrentIsle>=0)OpenAtlas();else page=CapitalExploring?12:4;}
  var face=Handheld?new Rect(8,14,81,81):new Rect(24,26,61,61);
  if(Handheld||OnCauseway)FaceMedallion(face);
  if(GUI.Button(face,"",GUIStyle.none)){Cue(1);if(CapitalExploring)page=2;else inspect=true;}
 }
}
