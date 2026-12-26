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
  Color32 forest=Hex(0x477963),shore=Hex(0xe6c289),paving=Hex(0xfce1ad),block=Hex(0xb9805b),ocean=Hex(0x387f98),lawn=Hex(0x93b171),pool=Hex(0x50abbd),jetty=Hex(0xb58c65);
  for(int j=0;j<Span;j++)for(int i=0;i<Span;i++){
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
   }else if(Abs(x)<1.5f)c=shore;
   tiles[k]=c;
  }
  island.SetPixels32(tiles);island.Apply(false,false);
 }
 void CompassHUD(){
  if(inspect){if(Btn(W-185,26,157,56,"返回游戏"))inspect=false;return;}
  var menu=new Rect(W-118,20,94,94);
  Box(menu,night,47);AtlasRing(menu.center.x,menu.center.y,47);
  for(int i=0;i<4;i++){
   var prev=GUI.matrix;
   GUI.matrix=prev*Matrix4x4.TRS(new Vector3(menu.center.x,menu.center.y,0),Quaternion.Euler(0,0,45+90*i),Vector3.one);
   Box(new Rect(-10,-28,20,20),i==0?gold:Color.white,4);GUI.matrix=prev;
  }
  if(unreadLoss)Box(new Rect(W-46,20,21,21),hot,11);
  if(GUI.Button(menu,"",GUIStyle.none)){Cue(1);page=6;return;}
  Vector2 p=new Vector2(hero.position.x,hero.position.z);
  var map=new Rect(94,20,174,174);
  if(Event.current.type==EventType.Repaint){
   if(!island||(mapPos-p).sqrMagnitude>.09f)BakeMap(p);
   Box(map,night,87);GUI.DrawTexture(new Rect(99,25,164,164),island);
   AtlasRing(181,107,87);
   foreach(var v in data.venues){
    var delta=new Vector2(v.x-p.x,p.y-v.z)*4.55f;
    bool target=pin==v;
    if(!target&&(delta.sqrMagnitude>5150||delta.sqrMagnitude<175))continue;
    Vector2 m=map.center+Vector2.ClampMagnitude(delta,72);
    float d=target?9:5;
    Box(new Rect(m.x-d,m.y-d,d*2,d*2),night,d);
    Box(new Rect(m.x-d+1.7f,m.y-d+1.7f,d*2-3.4f,d*2-3.4f),target?gold:Color.white,d);
   }
   var old=GUI.matrix;
   GUI.matrix=old*Matrix4x4.TRS(new Vector3(181,107,0),Quaternion.Euler(0,0,orbit),Vector3.one);
   Box(new Rect(-14,-14,28,28),Hex(0x143853),14);
   for(int i=0;i<10;i++)Box(new Rect(-1-i,-17+i*2,2+i*2,2.3f),mint,0);
   GUI.matrix=old;
   Box(new Rect(165,7,32,29),night,15);Text("N",165,21,17,cream,true,32);
  }
  if(GUI.Button(map,"",GUIStyle.none)){Cue(1);page=4;}
  var face=new Rect(16,20,85,85);
  GUI.DrawTexture(face,portrait,ScaleMode.ScaleAndCrop,true,0,Color.white,0,43);AtlasRing(face.center.x,face.center.y,43,false,false);
  if(GUI.Button(face,"",GUIStyle.none)){Cue(1);inspect=true;}
 }
}
