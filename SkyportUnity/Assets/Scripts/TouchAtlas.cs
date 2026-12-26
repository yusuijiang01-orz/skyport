using UnityEngine;
public partial class Pass {
 Texture2D touchActionAtlas,galeActionAtlas;
 void GaleTile(int i,float x,float y,float diameter){
  if(undertow){
   float r=diameter*.5f;
   Box(new Rect(x-r,y-r,diameter,diameter),new Color(.10f,.06f,.21f,.83f),r);
   // Two offset, tapered crescents leave the cooldown numerals legible.
   for(int j=0;j<2;j++){
    float d=r*(j==0?.81f:.58f);
    Color ink=i==2?new Color(.52f,.41f,.72f,.45f):i==1?Color.white:j==0?new Color(.77f,.60f,1):new Color(.52f,.94f,1);
    float a=x-d,b=y-d;
    Box(new Rect(a,b,2*d,2*d),ink,d);
    float shift=(j==0?1:-1)*r*.095f;
    Box(new Rect(a+shift,b+shift,2*d,2*d),new Color(.10f,.06f,.21f,1),d);
   }
   return;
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
