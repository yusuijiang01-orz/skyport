using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 struct WheelSample {public V p,side;public float at;}
 struct WheelFleck {public V start,velocity;public float at,life;public bool silver;}
 const int WheelSamples=56;
 readonly WheelSample[] wheelTrail=new WheelSample[WheelSamples];
 readonly WheelFleck[] wheelFlecks=new WheelFleck[42];
 static readonly Color starGold=new Color(1,.744f,.28f);
 int wheelHead,wheelCount,wheelFleck;
 float nextWheelStar;
 void ClearWheelLight(){
  wheelCount=wheelHead=wheelFleck=0;nextWheelStar=0;
  System.Array.Clear(wheelFlecks,0,wheelFlecks.Length);
 }
 void WheelCue(float x,float y,float radius){
  if(!wheelHeld||act!=Act.Wheel||current.t<.11f)return;
  float w=radius*1.22f;
  Box(new Rect(x-w*.5f-2,y+radius*.52f-2,w+4,10),night,5);
  Box(new Rect(x-w*.5f,y+radius*.52f,w*WheelCharge,6),current.t>=WheelThreshold?brass:mint,3);
 }
 void WheelSpark(V p,V speed,float at,float life,bool white){
  wheelFlecks[wheelFleck]=new WheelFleck{start=p,velocity=speed,at=at,life=life,silver=white};
  wheelFleck=(wheelFleck+1)%wheelFlecks.Length;
 }
 void WheelTrace(V p,V tangent,float at){
  V side=V.Cross(V.up,tangent).normalized;
  if(wheelCount>0){
   V old=wheelTrail[wheelHead].side;
   if(V.Dot(old,side)<0)side=-side;
   side=V.Lerp(old,side,.54f).normalized;
  }
  wheelHead=(wheelHead+1)%WheelSamples;
  wheelTrail[wheelHead]=new WheelSample{p=p,side=side,at=at};
  wheelCount=Min(wheelCount+1,WheelSamples);
  if(at<nextWheelStar)return;
  nextWheelStar=at+(ReducedWeaponFx?.103f:wheelPower>0?.023f:.042f);
  float a=wheelFleck*2.39996f;
  WheelSpark(p+side*(.22f*Cos(a)),side*(Sin(a)*.67f)+V.up*(.54f+.44f*Cos(a)),at,.26f,false);
 }
 void WheelShards(V contact,V direction){
  int n=ReducedWeaponFx?3:wheelPower>0?9:6;
  V side=V.Cross(V.up,direction);
  for(int i=0;i<n;i++){
   float a=(i+wheelFleck)*2.39996f;
   WheelSpark(contact,direction*(.36f+Cos(a)*1.35f)+V.up*(.7f+1.82f*Sin(a))+side*Sin(a)*1.76f,
    wheelClock,.123f+.034f*(i%4),i%3!=0);
  }
 }
 // A continuous strip in the actual flight plane. Only its light widens
 // with age. The centreline is never interpolated across skipped samples.
 void WheelRibbon(float offset,float radius,Color color,float energy,float core){
  int first=iaiVertices.Count;
  float life=ReducedWeaponFx?.096f:.144f+.054f*wheelPower;
  for(int k=0;k<wheelCount;k++){
   var s=wheelTrail[(wheelHead+WheelSamples-k)%WheelSamples];
   float t=Max(0,wheelClock-s.at)/life;
   if(t>=1)break;
   float fade=(1-t)*(1-t);
   float half=radius*(.62f+.38f*IaiEase(0,.32f,t))*(1-.8f*t);
   V mid=s.p+s.side*(offset*(1-t*t));
   int id=iaiVertices.Count;
   color.a=Clamp01(fade*energy*(ReducedWeaponFx?.42f:1));
   iaiVertices.Add(mid-s.side*half);iaiVertices.Add(mid+s.side*half);
   iaiColours.Add(color);iaiColours.Add(color);
   iaiUV.Add(new Vector2(-1,core));iaiUV.Add(new Vector2(1,core));
   if(id==first)continue;
   iaiIndices.Add(id-2);iaiIndices.Add(id-1);iaiIndices.Add(id);
   iaiIndices.Add(id);iaiIndices.Add(id-1);iaiIndices.Add(id+1);
  }
 }
 void PaintWheelLight(){
  if(!wheelBody||!CanCarryWheel)return;
  if(wheelCount>0&&wheelClock-wheelTrail[wheelHead].at>.21f)wheelCount=0;
  if(wheelCount>1){
   WheelRibbon(0,.269f,iaiBlue,.61f,0);
   WheelRibbon(.172f,.049f,iaiSilver,.96f,.88f);
   if(!ReducedWeaponFx){
    WheelRibbon(-.191f,.029f,iaiSilver,.71f,.52f);
    if(wheelPower>0)WheelRibbon(-.225f,.012f,starGold,.68f,.18f);
   }
  }
  V center=wheelBody.position;
  float q=WheelCharge;
  if(wheelRecovering<=0&&(q>0||wheelFlying||wheelCatch>0)){
   float energy=wheelFlying?.69f:q+wheelCatch*2.3f;
   V x=wheelBody.right,y=wheelBody.up;
   // Edge light follows the wide crescent, leaving the aperture dark.
   V prior=center+(.316f*Cos(1.64f))*x+(.316f*Sin(1.64f))*y;
   for(int j=1;j<=11;j++){
    float angle=1.64f+.273f*j;
    V p=center+.316f*(Cos(angle)*x+Sin(angle)*y);
    float w=Sin(PI*j/12);
    IaiBeam(prior,p,.043f,.043f,iaiSilver,energy*w,energy*w,.58f);
    prior=p;
   }
   if(q>0){
    for(int i=0;i<(ReducedWeaponFx?3:9);i++){
     float t=Repeat(wheelClock*1.95f+i*.618f,1);
     float angle=i*2.4f+1.02f*t+wheelClock;
     V radial=x*Cos(angle)+y*Sin(angle),tangent=y*Cos(angle)-x*Sin(angle);
     V p=center+radial*(.212f+.33f*(1-t));
     IaiBeam(p,p+(radial-tangent)*.053f,.015f,.002f,i%3==0?starGold:iaiSilver,q*Sin(PI*t),0,.43f);
    }
   }
  }
  V up=cam.transform.up,right=cam.transform.right;
  foreach(var s in wheelFlecks){
   float age=wheelClock-s.at;
   if(age<0||age>=s.life)continue;
   float u=age/s.life;
   V p=s.start+s.velocity*age-V.up*(3.35f*age*age);
   if(s.silver){
    IaiBeam(p,p-s.velocity*.027f,.006f,.023f,iaiSilver,1-u,.21f*(1-u),1);
   }else{
    float k=(1-u)*(.58f+.42f*Sin(PI*u)),r=.043f*k;
    IaiBeam(p-up*r,p+up*r,.009f,.009f,starGold,k,k,.24f);
    IaiBeam(p-right*r*.64f,p+right*r*.64f,.008f,.008f,starGold,k,k,.15f);
   }
  }
 }
}
