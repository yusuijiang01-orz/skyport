using System;
using System.Collections.Generic;

// Coordinates use the *full authored city* collision grid, not a new map.
// The five shop points match the five original market stall placements.
public static class CapitalLifeRules {
 public sealed class Post {
  public readonly string Id,Name,Person,Line;
  public readonly float X,Z,ToX,ToZ;
  public readonly int Species,Look;
  public Post(string id,string name,string person,string line,float x,float z,float tx,float tz,int species=0,int look=0){
   Id=id;Name=name;Person=person;Line=line;X=x;Z=z;ToX=tx;ToZ=tz;Species=species;Look=look;
  }
  public bool Stationary=>X==ToX&&Z==ToZ;
  public bool Service=>!string.IsNullOrEmpty(Id);
 }
 // Keep the actual shops grouped in the authored Royal Merchant Arcade.
 // Extra mine agent is outside the existing mine entrance, not inside a wall.
 public static readonly Post[] Posts={
  new("bar","灯塔酒馆 · 王城店","米娅","走累了？歇一会，也可以在我这儿帮工。",-71,5.5f,-71,5.5f,0,1),
  new("shop","王城杂货店","里昂","南瓜、柑橘和农货都可以在这里出手。",-63.35f,12.25f,-63.35f,12.25f,1,2),
  new("auction","海运拍卖行","瑟琳","货物从各地送来，装备也可以寄拍。",-59,12.25f,-59,12.25f,0,3),
  new("smith","红炉铁匠铺 · 王城店","布洛克","别把矿石丢掉，我可以收购、锻造和结算矿业委托。",-54.65f,12.25f,-54.65f,12.25f,2,4),
  new("gear","猎人装备店 · 王城店","伊芙","武器和潮刃训练都能在这办理。",-47.7f,5.5f,-47.7f,5.5f,1,5),
  new("smith","矿区铁匠","格伦","矿洞就在前面，矿业委托和锻造也可找我。",-73.5f,-117,-73.5f,-117,2,7),
  new("","","港务引导员","欢迎来到王城。沿大道穿过城门，中央广场西边就是商贸街。",-3,-107,-3,-107,0,6),
  new("","","港口商旅","我刚从白帆码头过来，打算去王城看看市场。",-7,-112,-7,-105,1,7),
  new("","","送货员","今天的货物要送进商贸街。",4,-110,4,-99,0,0),
  new("","","矿区工人","旧采石场可不好闯，我得准备好装备。",-80,-117,-78.5f,-117,2,8),
  new("","","守城巡逻","城门开着，沿大道就能到中央广场。",-1,-90,-1,-83,1,0),
  new("","","商人","听说中央广场西边开了几家新店。",1,-74,1,-67,0,2),
  new("","","花园访客","王城的花园适合休息，西边有商铺。",-5,-34,-5,-25,1,3),
  new("","","冒险者","我准备先升级武器，然后去矿区。",5,-34,5,-25,2,4),
  new("","","采购员","这趟进货可不能空手而归。",-26,0,-37,0,0,5),
  new("","","旅人","我在看哪家店的货物更合适。",-76,5.5f,-68,5.5f,0,6),
  new("","","行商","去猎人装备店看看新货。",-50,5.5f,-41,5.5f,1,7),
  new("","","公会访客","冒险者行会就在东南侧。",88,-40,101,-40,0,8)
 };
 static bool Sample(GrandCapitalGrid grid,float x,float z,out float height){
  if(!grid.TryHeight(x,z,out height))return false;
  // NPC body footprint, not just a mathematical point.
  return grid.TryHeight(x+.35f,z,out var a)&&Math.Abs(a-height)<.32f&&
   grid.TryHeight(x-.35f,z,out var b)&&Math.Abs(b-height)<.32f&&
   grid.TryHeight(x,z+.35f,out var c)&&Math.Abs(c-height)<.32f&&
   grid.TryHeight(x,z-.35f,out var d)&&Math.Abs(d-height)<.32f;
 }
 public static bool SafePost(GrandCapitalGrid grid,Post p){
  if(grid==null||p==null)return false;
  float dx=p.ToX-p.X,dz=p.ToZ-p.Z;
  int n=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dz*dz)/.15));
  float prev=0;
  for(int i=0;i<=n;i++){
   float t=(float)i/n;
   if(!Sample(grid,p.X+dx*t,p.Z+dz*t,out float y)||(i>0&&Math.Abs(y-prev)>.32f))return false;
   prev=y;
  }
  return true;
 }
 public static bool Near(float x,float z,float y,float px,float pz,float py,float radius=2.8f){
  float dx=px-x,dz=pz-z;return dx*dx+dz*dz<=radius*radius&&Math.Abs(y-py)<1.2f;
 }
 // Search only four-connected cells with the same conservative height limits
 // used by the native capital walker. Waypoints are not movement/teleports.
 public static List<(float x,float z)> FindGuide(GrandCapitalGrid g,float sx,float sz,float gx,float gz){
  if(g==null||!g.TryHeight(sx,sz,out _)||!g.TryHeight(gx,gz,out _))return null;
  int w=g.Width,d=g.Depth,n=w*d;
  int Ix(float v,float root)=> (int)Math.Floor((v-root)/g.Step+.5f);
  int start=Ix(sz,g.Z0)*w+Ix(sx,g.X0),goal=Ix(gz,g.Z0)*w+Ix(gx,g.X0);
  if(start<0||start>=n||goal<0||goal>=n)return null;
  var parent=new int[n];var queue=new int[n];int head=0,tail=0;
  parent[start]=-1;queue[tail++]=start;
  while(head<tail&&parent[goal]==0){
   int i=queue[head++],ix=i%w,iz=i/w;
   float x=g.X0+ix*g.Step,z=g.Z0+iz*g.Step;
   if(!g.TryHeight(x,z,out float y))continue;
   void Visit(int j){
    if(parent[j]!=0)return;
    float nx=g.X0+(j%w)*g.Step,nz=g.Z0+(j/w)*g.Step;
    if(!g.TryHeight(nx,nz,out float h)||Math.Abs(y-h)>.34f||
       !g.TryHeight((x+nx)*.5f,(z+nz)*.5f,out float mid)||Math.Abs(y-mid)>.34f||Math.Abs(h-mid)>.34f)return;
    parent[j]=i+1;queue[tail++]=j;
   }
   if(ix>0)Visit(i-1);if(ix<w-1)Visit(i+1);if(iz>0)Visit(i-w);if(iz<d-1)Visit(i+w);
  }
  if(parent[goal]==0)return null;
  var path=new List<(float,float)>();int at=goal;
  while(at!=start){path.Add((g.X0+(at%w)*g.Step,g.Z0+(at/w)*g.Step));at=parent[at]-1;}
  path.Reverse();return path;
 }
}
