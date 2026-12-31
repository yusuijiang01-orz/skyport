using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public partial class Pass {
 const int MoonSteps=20,MoonMiddle=MoonSteps/2,MoonRibs=MoonSteps+1,MoonRows=10;
 // The end of a charged crescent can coexist with the next quick draw.
 // Each owns a contact ledger shared by its steel edge and travelling wave.
 sealed class IaiWave {
  public readonly bool full;
  public readonly V[] front=new V[MoonRibs],prior=new V[MoonRibs],wake=new V[MoonRibs*MoonRows];
  public readonly HashSet<Mob> victims=new HashSet<Mob>();
  public V origin,forward,right;
  public float travel,fade,age,lastRow,elevation;
  public int cut;
  public int first,last,row,rows;
  public bool live,hit;
  public float Range=>full?10.8f:3.35f;
  public float FadeTime=>full?.19f:.143f;
  public IaiWave(bool charged){full=charged;}
  public void Clear(){
   live=hit=false;victims.Clear();fade=age=travel=lastRow=elevation=0;
   first=0;last=MoonSteps;row=rows=0;
  }
  public void Record(){
   if(rows>0&&travel-lastRow<(full?.101f:.065f))return;
   row=(row+1)%MoonRows;rows=Min(MoonRows,rows+1);lastRow=travel;
   System.Array.Copy(front,0,wake,row*MoonRibs,MoonRibs);
  }
  public V Trail(int i,int back){
   if(back==0||rows==0)return front[i];
   int k=(row+MoonRows-Min(back,rows-1))%MoonRows;
   return wake[k*MoonRibs+i];
  }
 }
 readonly IaiWave iaiDrawWave=new IaiWave(false),iaiFullWave=new IaiWave(true);
 bool iaiMoonLive=>iaiDrawWave.live||iaiFullWave.live;
 void LaunchMoon(IaiWave w){
  w.Clear();w.cut=w.full?0:iaiCut;w.origin=hero.position;w.forward=iaiFacing;w.right=V.Cross(V.up,w.forward);w.live=true;
  if(w.full)Cue(9);
  w.elevation=Clamp(IaiLiftHeight-.25f,0,.91f);
  for(int i=0;i<MoonRibs;i++)w.front[i]=w.origin+V.up*(.74f+w.elevation);
  w.Record();
  // A narrow seam appears at the instant the tip passes forward. Its
  // luminous width blooms into the moving crest; only the crest deals ranged damage.
  float reach=IaiLimit(w.origin,w.forward,w.full?3.5f:w.Range);
  V a=w.origin+V.up*(.73f+w.elevation);
  if(reach>.08f)IaiLine(a,a+w.forward*reach+V.up*.14f,w.full,0);
 }
 V MoonPoint(IaiWave w,int i){
  float u=(i-MoonMiddle)/(float)MoonMiddle;
  float width=IaiEase(0,w.full?1.46f:1.15f,w.travel);
  float along=w.travel-(w.full?.87f:.42f)*u*u*width;
  V p=w.origin+w.forward*along+w.right*((w.full?1.51f:.855f)*width*u);
  if(ContinuousMine)p.y=MineGroundWorld(p);
  else if(!InQuarry&&!CapitalExploring)p.y=At(p.x,p.z).y;
  p.y+=.74f+w.elevation+(w.full?.118f:.041f)*Sin(PI*w.travel/w.Range)+(w.full?.391f:iaiSlopes[w.cut])*width*u;
  return p;
 }
 void MoonContact(IaiWave w,Mob m,V at){
  if(!w.victims.Add(m))return;
  if(!IaiHit(m,at,w.forward,w.full?IaiMove.Moon:IaiMove.Draw,false))return;
  if(!w.hit){
   w.hit=true;
   // One short discharge at the confirmed return cut, never on a miss.
   if(!w.full&&w.cut==4)StartIaiStorm(at,.12f,4,false);
   if(!w.full)Katana.intent=Min(IntentMax,Katana.intent+1);
   IaiImpact(w.full||w.cut==4?3:2,w.full?.081f:m.hp==0?.128f:iaiStopsTime[w.cut],w.full?.33f:Atan(iaiSlopes[w.cut]*2));
  }
  if(m.hp==0)FinishSwordKill(m,w.forward);
 }
 void CutWithSteel(IaiWave w){
  if(act!=Act.Iai||iaiMove!=(w.full?IaiMove.Moon:IaiMove.Draw)||current.t>iaiContact+.068f)return;
  foreach(var m in ActiveEnemies){
   if(!IaiTarget(m)||w.victims.Contains(m)||V.Dot(m.obj.position-w.origin,w.forward)<0)continue;
   if(!EdgeContact(m,iaiContact-.021f,iaiContact+.057f,out var point))continue;
   if(IaiClear(w.origin,point)&&IaiClear(w.origin,m.obj.position))MoonContact(w,m,point);
  }
 }
 void AdvanceMoon(IaiWave w,float dt){
  CutWithSteel(w);
  // Sweep the initial hand-to-tip reach on the contact frame itself.
  float step=Min(w.Range-w.travel,(w.travel==0?.99f:0)+dt*(w.full?13.5f:15.2f));
  w.age+=dt;
  while(step>.00001f&&w.live){
   float span=Min(.13f,step);step-=span;
   float limit=IaiLimit(w.front[MoonMiddle],w.forward,span);
   w.travel+=limit;
   for(int i=w.first;i<=w.last;i++){
    w.prior[i]=w.front[i];w.front[i]=MoonPoint(w,i);
   }
   // Clip from the centre out. Never bridge a gap across rock or a mine gate.
   for(int j=1;j<=MoonMiddle;j++){
    int l=MoonMiddle-j,r=MoonMiddle+j;
    if(l>=w.first&&(!IaiClear(w.prior[l],w.front[l])||!IaiClear(w.front[l+1],w.front[l])))w.first=l+1;
    if(r<=w.last&&(!IaiClear(w.prior[r],w.front[r])||!IaiClear(w.front[r-1],w.front[r])))w.last=r-1;
   }
   w.Record();
   foreach(var m in ActiveEnemies){
    if(!IaiTarget(m)||w.victims.Contains(m))continue;
    V d=m.obj.position-w.origin;float along=V.Dot(d,w.forward);
    if(along<0||along>w.travel+1||along<w.travel-2||Abs(V.Dot(d,w.right))>2.52f)continue;
    for(int i=w.first;i<=w.last;i++){
     if(!IaiContact(m,w.prior[i],w.front[i],.07f,out var at)&&
        (i==w.first||!IaiContact(m,w.front[i-1],w.front[i],.07f,out at)))continue;
     if(IaiClear(w.origin,m.obj.position)&&IaiClear(at,m.obj.position))MoonContact(w,m,at);
     break;
    }
   }
   if(limit<span-.0001f||w.travel>=w.Range-.0001f){
    w.live=false;w.fade=w.FadeTime;
   }
  }
 }
}
