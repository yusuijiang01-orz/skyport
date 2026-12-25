using System;

// The floor mesh, collision and navigation use exactly the same cells.
public static class QuarryRouteRules {
 public const int MinX=-10,MaxX=11,MinZ=-12,MaxZ=51;
 public const float EntryZ=-10.5f,SecondEntry=17.05f,ThirdEntry=40.75f;
 public const float GateOne=5.35f,GateTwo=28.35f;
 public const float CacheX=9,CacheZ=14;
 public static int Cell(float value)=>(int)Math.Floor(value+.5f);
 public static int CenterX(int stage)=>stage==2?5:stage==3?-4:0;
 public static int CenterZ(int stage)=>stage==2?23:stage==3?46:0;
 static bool Rect(int x,int z,int xa,int xb,int za,int zb)=>x>=xa&&x<=xb&&z>=za&&z<=zb;
 public static bool Floor(int x,int z){
  // Arrival ramp and first natural cavern with clipped corners.
  if(Rect(x,z,-2,2,-12,-5))return true;
  if(Rect(x,z,-5,5,-5,5)&&!(Math.Abs(x)==5&&Math.Abs(z)>3))return true;
  // Bent rail corridor, side office with supplies and a narrow bridge.
  if(Rect(x,z,-1,1,5,10)||Rect(x,z,-1,6,9,11)||Rect(x,z,4,6,10,17))return true;
  if(Rect(x,z,6,9,12,14)||Rect(x,z,8,10,13,15))return true;
  // Ore hall has lateral alcoves; exit traverses a second bend.
  if(Rect(x,z,0,10,17,28)&&!(Math.Abs(x-5)==5&&(z==17||z==28)))return true;
  if(Rect(x,z,4,6,28,33)||Rect(x,z,-5,6,32,34)||Rect(x,z,-5,-3,33,41))return true;
  // Final hall, wider than the mine entrance.
  return Rect(x,z,-9,1,40,51)&&!(Math.Abs(x+4)==5&&(z==40||z==51));
 }
 public static bool FloorAt(float x,float z)=>Floor(Cell(x),Cell(z));
 public static bool Walkable(float x,float z,int stage,bool clear){
  if(stage==1&&!clear&&z>GateOne||stage==2&&!clear&&z>GateTwo||stage==3&&z<ThirdEntry)return false;
  const float r=.23f;
  return FloorAt(x,z)&&FloorAt(x-r,z-r)&&FloorAt(x-r,z+r)&&FloorAt(x+r,z-r)&&FloorAt(x+r,z+r);
 }
 public static int ForwardStage(int stage,bool clear,float z){
  if(!clear)return stage;
  if(stage==1&&z>=SecondEntry)return 2;
  if(stage==2&&z>=ThirdEntry)return 3;
  return stage;
 }
 public static bool SteamHit(float x,float z)=>Math.Abs(x-5)<=1.35f&&Math.Abs(z-15.65f)<=.95f;
 public static bool AtCache(float x,float z)=>QuarryDuelRules.Disk(x,z,CacheX,CacheZ,1.55f);
}

// Shared eligibility for the real existing mine commission and its guide.
// No new currency or save fields: one original order per original clear.
public static class QuarryCommissionRules {
 public const int OreCost=4,CoinReward=18;
 public static bool Available(int clears,int orders,int ore)=>clears>0&&orders>=0&&orders<clears&&ore>=OreCost;
 public static bool Claim(int clears,ref int orders,ref int ore,ref float cash){
  if(!Available(clears,orders,ore)||float.IsNaN(cash)||float.IsInfinity(cash)||cash<0)return false;
  ore-=OreCost;orders++;cash+=CoinReward;return true;
 }
}
