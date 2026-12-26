using System;

// Pure logical coordinates in the safe-area 1180 x 720+ reference canvas.
// Touch routing and painting consume the same circles and rectangles.
public readonly struct MineHudLayout {
 public enum Action { None, Attack, Roll, Jump, TideSkill, GaleSkill }
 public readonly struct Region {
  public readonly float x,y,w,h;
  public Region(float x,float y,float w,float h){this.x=x;this.y=y;this.w=w;this.h=h;}
  public bool Contains(float px,float py)=>px>=x&&px<=x+w&&py>=y&&py<=y+h;
 }
 public readonly struct Control {
  public readonly float x,y,r;
  public Control(float x,float y,float r){this.x=x;this.y=y;this.r=r;}
  public bool Contains(float px,float py)=>(px-x)*(px-x)+(py-y)*(py-y)<=r*r;
 }
 public readonly float width,height;public readonly bool galeUnlocked;
 public MineHudLayout(float width,float height,bool galeUnlocked=false){this.width=width;this.height=height;this.galeUnlocked=galeUnlocked;}
 public Region Status=>new Region(104,22,234,72);
 public Region Auto=>new Region(24,100,154,88);
 public Region Leave=>new Region(width-174,12,150,88);
 public Region Interact=>new Region(width/2-135,height-182,270,88);
 public Region Heading=>new Region(width/2-235,18,470,126);
 public Control Attack=>new Control(width-114,height-132,92);
 public Control Roll=>new Control(width-295,height-109,66);
 public Control Jump=>new Control(width-111,height-315,66);
 public Control TideSkill=>new Control(width-295,height-254,50);
 public Control GaleSkill=>new Control(width-295,height-393,50);
 public Control Stick=>new Control(128,height-117,96);
 public Action Hit(float x,float y)=>Attack.Contains(x,y)?Action.Attack:Roll.Contains(x,y)?Action.Roll:Jump.Contains(x,y)?Action.Jump:TideSkill.Contains(x,y)?Action.TideSkill:galeUnlocked&&GaleSkill.Contains(x,y)?Action.GaleSkill:Action.None;
 public bool BlocksWorld(float x,float y,bool interact)=>Status.Contains(x,y)||Auto.Contains(x,y)||Leave.Contains(x,y)||Heading.Contains(x,y)||(interact&&Interact.Contains(x,y))||Hit(x,y)!=Action.None;
 public bool CanMove(float x,float y,bool interact)=>x>=0&&y>=height*.41f&&x<width*.46f&&y<=height&&!BlocksWorld(x,y,interact);
}
