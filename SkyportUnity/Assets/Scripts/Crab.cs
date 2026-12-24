using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 enum CrabMove { Approach, Warning, Charge, Stuck, Sweep, Anchor }
 CrabMove crabMove;
 Mob counterTarget;
 float counterTime,crabTimer,crabDistance;
 int shellHits,planks,crabPattern;
 float repairTime;
 bool dockJourney,crabHit;
 V crabDirection;
 Transform anchorHead;
 void SetupCrab(Mob boss){
  crabMove=CrabMove.Approach;crabTimer=0;crabPattern=shellHits=0;
  anchorHead=null;
  var body=new Form();
  body.RoundProp(new V(0,.53f,0),new V(.86f,.47f,.72f),Hex(0x9a3e32),10);
  for(int side=-1;side<=1;side+=2){
   for(int j=-1;j<=1;j++){
    var hip=new V(.56f*side,.38f,.27f*j);
    var knee=hip+new V(.53f*side,.23f,.15f*j);
    body.Beam(hip,knee,.15f,Hex(0xb9583d));
    body.Beam(knee,knee+new V(.2f*side,-.58f,0),.12f,Hex(0x663134));
   }
   body.Block(new V(side*.29f,.97f,-.4f),new V(.15f,.21f,.15f),gold);
  }
  var shell=body.Finish("甲壳",boss.obj,toon);
  shell.localPosition=V.zero;
  boss.surface.enabled=false;
  boss.surface=shell.GetComponent<Renderer>();
  zone=Prop("冲锋轨迹",V.zero,Hex(0xff5438),new V(.24f,.035f,1));
  zone.gameObject.SetActive(false);
 }
 void BreakShell(Mob boss){
  step=1;
  boss.exposed=true;boss.recovery=3.2f;
  crabMove=CrabMove.Stuck;crabTimer=3.2f;
  boss.obj.localRotation=Quaternion.Euler(0,0,180);
  Talk("甲壳破裂 · 攻击腹部");
 }
 void CrabImpact(Mob boss,int damage){
  if(crabHit)return;
  crabHit=true;
  if(DodgeWindow){
   counterTarget=boss;counterTime=.8f;boss.exposed=true;
   Talk("精准闪避 · 按攻击追击");
  }else if(immune<=0&&!Flying)Injure(true,damage);
 }
 void CrabTick(Mob boss,float dt){
  V pos=boss.center-QuarryCenter;
  V delta=TrialPosition-pos;delta.y=0;
  crabTimer-=dt;
  if(crabMove==CrabMove.Stuck){
   if(crabTimer>0)return;
   boss.exposed=false;crabMove=CrabMove.Approach;crabTimer=.55f;
   return;
  }
  if(crabMove==CrabMove.Warning){
   if(crabTimer>0)return;
   zone.gameObject.SetActive(false);
   crabMove=CrabMove.Charge;crabDistance=0;
  }
  if(crabMove==CrabMove.Charge){
   float distance=Min(8-crabDistance,9*dt);
   V next=pos+crabDirection*distance;
   next.x=Clamp(next.x,-4.5f,4.5f);next.z=Clamp(next.z,-4.9f,4.9f);
   crabDistance+=distance;
   V path=next-pos;
   float at=Clamp01(V.Dot(delta,path)/Max(.0001f,path.sqrMagnitude));
   if((delta-path*at).magnitude<=1.18f)CrabImpact(boss,18);
   boss.center=QuarryCenter+next;boss.obj.position=boss.center;
   foreach(var pillar in nodes){
    if(pillar==null||!pillar.gameObject.activeSelf)continue;
    V offset=pillar.localPosition-pos;
    float along=Clamp01(V.Dot(offset,path)/Max(.0001f,path.sqrMagnitude));
    if((offset-path*along).magnitude>1.25f)continue;
    pillar.gameObject.SetActive(false);BreakShell(boss);return;
   }
   if(crabDistance>=8||path.magnitude<distance*.6f){
    crabMove=CrabMove.Stuck;crabTimer=1.4f;
    Talk("巨钳卡住 · 攻击钳子");
   }
   return;
  }
  if(crabMove==CrabMove.Anchor){
   float phase=Clamp01(1-crabTimer/2.2f);
   float radius=3.9f*Sin(phase*PI);
   anchorHead.localPosition=pos+Quaternion.Euler(0,phase*265,0)*crabDirection*radius;
   if(phase>.5f&&!anchorReturn){anchorReturn=true;crabHit=false;}
   if(phase>.15f&&V.Distance(TrialPosition,anchorHead.localPosition)<1.05f)CrabImpact(boss,14);
   if(crabTimer<=0){anchorHead.gameObject.SetActive(false);crabMove=CrabMove.Approach;crabTimer=.65f;}
   return;
  }
  if(crabMove==CrabMove.Sweep){
   if(crabTimer>0)return;
   zone.gameObject.SetActive(false);
   if(delta.magnitude<2.35f&&V.Dot(delta.normalized,crabDirection)>.05f)CrabImpact(boss,12);
   crabMove=CrabMove.Stuck;crabTimer=.85f;return;
  }
  if(crabTimer>0)return;
  boss.exposed=false;crabHit=false;
  crabDirection=delta.sqrMagnitude>.01f?delta.normalized:V.back;
  if(step>0&&boss.hp<=boss.maxHp/2&&crabPattern++%2==0){
   crabMove=CrabMove.Anchor;crabTimer=2.2f;anchorReturn=false;
   if(anchorHead==null)anchorHead=Prop("铁锚",pos,Hex(0xffa142),new V(.8f,.45f,.8f));
   anchorHead.gameObject.SetActive(true);Talk("拖锚 · 留意回程");return;
  }
  if(step==0&&(delta.magnitude>2.35f||crabPattern++%2==1)){
   crabMove=CrabMove.Warning;crabTimer=.85f;
   zone.localPosition=pos+crabDirection*4;
   zone.localRotation=Quaternion.LookRotation(crabDirection);
   zone.localScale=new V(1,1,8);zone.gameObject.SetActive(true);
   Talk("冲锋 · 引向船架");return;
  }
  if(delta.magnitude>2.1f){
   boss.center+=crabDirection*dt*1.65f;return;
  }
  crabMove=CrabMove.Sweep;crabTimer=.52f;
  zone.localPosition=pos+crabDirection;
  zone.localRotation=Quaternion.LookRotation(crabDirection);
  zone.localScale=new V(12,1,1.8f);zone.gameObject.SetActive(true);
  Talk("横扫 · 侧滚闪避");
 }
 void CrabPose(Mob boss){
  V forward=crabMove==CrabMove.Approach?hero.position-boss.center:crabDirection;
  forward.y=0;
  if(forward.sqrMagnitude<.01f)forward=V.back;
  bool overturned=step>0&&crabMove==CrabMove.Stuck&&crabTimer>1;
  boss.obj.rotation=Quaternion.LookRotation(forward)*Quaternion.Euler(0,0,overturned?180:0);
  if(overturned)boss.obj.position+=V.up*1.25f;
  for(int i=1;i<boss.obj.childCount;i++){
   var claw=boss.obj.GetChild(i);
   float side=i==1?-1:1;
   float angle=crabMove==CrabMove.Sweep?side*65:crabMove==CrabMove.Warning?side*25:0;
   claw.localRotation=Quaternion.Euler(0,angle,0);
   claw.localPosition=new V(side*.68f,.35f,crabMove==CrabMove.Warning?-.8f:-.46f);
  }
 }
 bool anchorReturn;
 void SetupReef(){
  quarryEnemies=System.Array.Empty<Mob>();finished=false;elapsed=0;
  var f=new Form();
  f.Block(new V(0,-.2f,-3),new V(14,.4f,20),Hex(0x277f9a));
  f.Block(new V(0,.03f,0),new V(10,.08f,12),Hex(0x178ba6));
  for(int i=0;i<8;i++)f.RoundProp(new V(i%2==0?-3.6f:3.6f,.16f,i-4),new V(1.1f,.4f,.95f),Hex(0x8b8871),8,.15f);
  for(int i=-2;i<=2;i++)f.Block(new V(0,.09f,i*.85f),new V(2.1f,.12f,.8f),Hex(0xbba67b));
  f.Block(new V(0,.1f,-4.2f),new V(8,.16f,3.5f),Hex(0xe2c084));
  f.Block(new V(0,.1f,4.2f),new V(7,.16f,3.5f),Hex(0xe2c084));
  f.PropPipe(new V(0,.17f,4),new V(0,1.3f,4),.31f,.18f,redRoof,8);
  f.PropPipe(new V(0,1.3f,4),new V(0,1.52f,4),.19f,.14f,gold,8);
  f.Finish("礁滩",quarryRoot,earth);
  zone=Prop("潮汐",new V(0,.14f,0),Hex(0x29aac4),new V(10,.04f,5.2f));
 }
 void ReefTick(float dt){
  elapsed+=dt;
  bool high=elapsed%12<5;
  zone.gameObject.SetActive(high);
  V pos=TrialPosition;
  if(Abs(pos.z)<2.65f&&(high||Abs(pos.x)>1.08f)){
   hero.position=QuarryCenter+new V(Clamp(pos.x,-1,1),lift,pos.z<0?-2.66f:2.66f);
  }
  if(Input.GetKeyDown(KeyCode.F))ReefAction();
 }
 void ReefAction(){
  if(TrialPosition.z>3.1f)Talk("旧浮标 · 刻着一艘折帆船");
  else if(TrialPosition.z< -3.1f)ExitQuarry("返回白帆码头");
 }
 void ReefHUD(){
  Text(zone.gameObject.activeSelf?"涨潮 · 等待水位下降":"退潮 · 沿石路前行",W/2-180,100,20,cream,true,360);
  if(Abs(TrialPosition.z)>3.1f&&Btn(W/2-140,Ht-208,280,56,TrialPosition.z>0?"查看旧浮标":"返回码头",true))ReefAction();
 }

}
