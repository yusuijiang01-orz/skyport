using UnityEngine;
public partial class Pass {
 Texture2D touchActionAtlas,galeActionAtlas,undertowActionAtlas;
 void GaleTile(int i,float x,float y,float diameter){
  if(undertow){
   if(!undertowActionAtlas)undertowActionAtlas=Resources.Load<Texture2D>("UndertowActionAtlas");
   var spinTile=new Rect(x-diameter/2,y-diameter/2,diameter,diameter);
   if(undertowActionAtlas){GUI.DrawTextureWithTexCoords(spinTile,undertowActionAtlas,new Rect(i*.25f,0,.25f,1));return;}
   Box(spinTile,new Color(.07f,.11f,.13f,.6f),diameter/2);Glyph(6,x,y,diameter*.66f);return;
  }
  if(!galeActionAtlas)galeActionAtlas=Resources.Load<Texture2D>("GaleActionAtlas");
  var tile=new Rect(x-diameter/2,y-diameter/2,diameter,diameter);
  if(galeActionAtlas){GUI.DrawTextureWithTexCoords(tile,galeActionAtlas,new Rect(i*.25f,0,.25f,1));return;}
  Box(tile,new Color(.07f,.11f,.13f,.6f),diameter/2);Glyph(6,x,y,diameter*.66f);
 }
 void TouchTile(int i,float x,float y,float diameter){
  if(!touchActionAtlas)touchActionAtlas=Resources.Load<Texture2D>("TouchActionAtlas");
  var rect=new Rect(x-diameter/2,y-diameter/2,diameter,diameter);
  if(touchActionAtlas){GUI.DrawTextureWithTexCoords(rect,touchActionAtlas,new Rect(i%4/4f,(3-i/4)/4f,.25f,.25f));return;}
  // An unexpected missing resource must not remove the ability to play.
  float r=diameter/2;
  Box(rect,new Color(.07f,.11f,.13f,i%4==3?.34f:.6f),r);
  if(i>=12&&i<15)Glyph(6,x,y,diameter*.66f);else if(i%4<3)Glyph(6+i%4,x,y,diameter*.66f);
 }
}
