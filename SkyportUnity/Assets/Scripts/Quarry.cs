using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 static readonly string[] QuarryRooms={"入口 · 碎岩虫","矿脉 · 落石区","深井 · 石像守卫"};
 Mob[] quarryEnemies=System.Array.Empty<Mob>();
 Transform quarryRoot;
 V quarryReturn;
 Quaternion quarryFacing;
 float quarryYaw,quarryHazard;
 int quarryStage;
 bool InQuarry=>quarryStage!=0;
 Mob[] ActiveEnemies=>InQuarry?quarryEnemies:mobs;
 V QuarryCenter=>new V(220,0,(quarryStage-1)*22);
 bool QuarryClear=>System.Array.TrueForAll(quarryEnemies,m=>m.hp<=0&&m.death<=0);
 bool CanEnterQuarry=>Now>=life.quarryReady;

 void EnterQuarry(){
  if(InQuarry||!CanEnterQuarry||hp<=0)return;
  quarryReturn=hero.position;quarryFacing=hero.rotation;quarryYaw=orbit;
  CancelGarden();CancelFishing();Halt();
  LoadQuarryRoom(1);
 }
 void LoadQuarryRoom(int stage){
  if(quarryRoot!=null){quarryRoot.gameObject.SetActive(false);Destroy(quarryRoot.gameObject);}
  quarryStage=stage;quarryHazard=0;
  quarryRoot=Node("Old quarry · "+stage,transform,QuarryCenter);
  var room=new Form();
  room.Block(new V(0,-.2f,-3.5f),new V(11,.4f,19),Hex(0x455264));
  room.Block(new V(0,2.4f,6),new V(11,4.8f,.45f),Hex(0x263343));
  for(int side=-1;side<=1;side+=2){
   room.Block(new V(side*5.45f,2.2f,-3.5f),new V(.4f,4.4f,19),Hex(0x354455));
   for(int i=0;i<5;i++){
    V p=new V(side*4.86f,0,i*2.4f-4.8f);
    room.PropPipe(p,p+V.up*1.75f,.24f,.16f,Hex(0x505d72),6);
    room.PropPipe(p+V.up*1.75f,p+V.up*2.08f,.19f,.12f,Hex(stage==2?0xff884d:0x62efcb),6);
   }
  }
  room.Block(new V(0,4.6f,-3.5f),new V(11,.3f,19),Hex(0x293241));
  for(int i=0;i<8;i++){
   V p=new V((i%4-1.5f)*2.8f,.006f,(i/4)*6-2);
   room.Quad(p+new V(-1,0,-2.55f),p+new V(-1,0,2.55f),p+new V(1,0,2.55f),p+new V(1,0,-2.55f),Hex(i%2==0?0x526071:0x4b5969));
  }
  room.Block(new V(0,1,5.45f),new V(2.5f,2,.28f),Hex(0xac8551));
  room.Finish("Quarry chamber",quarryRoot,earth);
  quarryEnemies=stage==1?new[]{QuarryEnemy(1,-1.2f,0),QuarryEnemy(1,1.2f,2)}
    :stage==2?new[]{QuarryEnemy(1,-1.6f,.3f),QuarryEnemy(1,1.6f,.3f),QuarryEnemy(2,0,2.8f)}
    :new[]{QuarryEnemy(2,0,1.9f,true),QuarryEnemy(1,2.5f,3.35f)};
  velocity=V.zero;lift=0;orbit=0;page=0;aboard=inspect=false;
  hero.SetPositionAndRotation(QuarryCenter+V.back*4.15f,Quaternion.identity);
  Play(Act.Idle,.1f);Talk(QuarryRooms[stage-1]);
 }
 Mob QuarryEnemy(int kind,float x,float z,bool elite=false){
  var f=new Form();
  Color rockColor=Hex(kind==1?0x526a70:elite?0x9c6947:0x66758c);
  Color crystal=Hex(kind==1?0x68eb98:elite?0xff723d:0x7de3f8);
  if(kind==1){
   f.RoundProp(new V(0,.24f,0),new V(.44f,.29f,.57f),rockColor,8);
   f.Block(new V(0,.36f,-.29f),new V(.35f,.22f,.37f),crystal);
   for(int s=-1;s<=1;s+=2)for(int i=-1;i<=1;i++)
    f.Beam(new V(s*.22f,.25f,.24f*i),new V(s*.53f,.025f,.28f*i+.14f),.095f,rockColor);
  }else{
   f.Block(V.up*.72f,new V(.69f,.65f,.45f),rockColor);
   f.Block(new V(0,.77f,-.236f),new V(.25f,.26f,.085f),crystal,Quaternion.Euler(0,0,45));
   f.Block(V.up*1.2f,new V(.41f,.3f,.43f),rockColor);
   f.Block(new V(0,1.23f,-.226f),new V(.28f,.067f,.048f),crystal);
   for(int s=-1;s<=1;s+=2){
    f.Block(new V(s*.47f,.72f,0),new V(.31f,.64f,.36f),rockColor);
    f.Block(new V(s*.17f,.21f,0),new V(.27f,.42f,.35f),rockColor);
   }
  }
  var obj=f.Finish(elite?"深井守卫":kind==1?"碎岩虫":"矿晶石像",quarryRoot,toon);
  obj.localPosition=new V(x,0,z);
  if(elite)obj.localScale=V.one*1.25f;
  int health=kind==1?3:elite?15:5;
  return new Mob{obj=obj,surface=obj.GetComponent<Renderer>(),center=obj.position,kind=kind,hp=health,maxHp=health,baseScale=obj.localScale,cool=.7f};
 }
 void QuarryAdvance(){
  if(!InQuarry||!QuarryClear||hp<=0)return;
  if(quarryStage<3){hp=Min(100,hp+25);LoadQuarryRoom(quarryStage+1);return;}
  if(!CanEnterQuarry)return;
  life.quarryClears++;life.ore+=8;state.cash+=12;
  life.quarryReady=Now+Ticks(30);
  ExitQuarry("通关 · 矿石 +8 · 金币 +12");
  Persist();
 }
 void ExitQuarry(string text){
  if(!InQuarry)return;
  quarryStage=0;quarryEnemies=System.Array.Empty<Mob>();
  quarryRoot.gameObject.SetActive(false);Destroy(quarryRoot.gameObject);quarryRoot=null;
  hero.SetPositionAndRotation(quarryReturn,quarryFacing);orbit=quarryYaw;
  velocity=V.zero;lift=0;page=0;Talk(text);
 }
 void QuarryHUD(){
  float w=W,h=Ht;
  Text(QuarryRooms[quarryStage-1]+"  "+quarryStage+"/3",w/2-170,97,22,cream,true,340);
  if(quarryStage==2&&!QuarryClear)Text("中央落石 · 留意提示，往两侧闪避",w/2-180,127,16,gold,true,360);
  if(Btn(w-208,100,178,48,"撤离 · 放弃本轮")){ExitQuarry("已撤离采石场");return;}
  if(quarryStage==3&&!QuarryClear){
   var boss=quarryEnemies[0];
   if(boss.hp>0)Text("深井守卫  "+boss.hp+" / "+boss.maxHp+"  "+(boss.exposed?"反击机会":boss.windup>0?"蓄力中":"攻防交替"),w/2-175,130,19,gold,true,350);
  }
  if(QuarryClear&&Btn(w/2-150,h-208,300,56,quarryStage==3?"结算并返回":"进入下一段",true))QuarryAdvance();
 }
 void QuarryTick(float dt){
  if(!InQuarry)return;
  if(page==0&&Input.GetKeyDown(KeyCode.F))QuarryAdvance();
  if(quarryStage!=2||QuarryClear||hp<=0)return;
  float before=quarryHazard;quarryHazard=(quarryHazard+dt)%6;
  if(before<4.4f&&quarryHazard>=4.4f)Talk("落石预警 · 中央通道");
  if(before<5.4f&&quarryHazard>=5.4f&&Abs(hero.position.x-QuarryCenter.x)<1.55f&&immune<=0)Injure(true);
 }
 bool QuarryCommission(){
  if(life.quarryOrders>=life.quarryClears||life.ore<4)return false;
  life.ore-=4;life.quarryOrders++;state.cash+=18;Persist();
  return true;
 }
}

#if UNITY_STANDALONE
public partial class Pass {
 void QuarryQA(){
  var original=state;
  var position=hero.position;
  var rotation=hero.rotation;
  int oldHp=hp;
  void Check(bool condition,string message){
   if(!condition)throw new System.InvalidOperationException("Quarry QA: "+message);
  }
  try{
   state=new Save();
   hp=100;
   EnterQuarry();
   Check(InQuarry&&quarryEnemies.Length==2,"enter");
   var attacker=quarryEnemies[0];
   hero.position=attacker.obj.position+V.back;
   attacker.cool=0;
   Threat(attacker,.01f);
   Check(attacker.windup>0,"telegraph starts");
   swingId++;impacts=1;Sweep();
   Check(attacker.windup>0,"attack survives a hit");
   Threat(attacker,1.3f);
   Check(hp==93,"standing in danger takes damage");
   hp=100;immune=0;Play(Act.Idle,.1f);
   attacker.recovery=attacker.cool=0;
   Threat(attacker,.01f);
   Play(Act.Roll,.1f);
   Threat(attacker,1.3f);
   Check(hp==100&&attacker.exposed,"rolling through strike opens counter");
   Play(Act.Idle,.1f);
   swingId++;impacts=1;Sweep();
   Check(attacker.hp==0,"counter deals double damage");
   TravelBy(V.right*500);
   Check(Abs(hero.position.x-QuarryCenter.x)<=4.651f,"arena bounds");
   QuarryAdvance();
   Check(quarryStage==1,"cannot skip live enemies");
   ExitQuarry("测试撤离");
   Check(life.ore==0&&state.cash==0,"withdraw grants no reward");
   for(int run=0;run<2;run++){
    EnterQuarry();
    for(int stage=1;stage<=3;stage++){
     Check(quarryStage==stage,"stage order");
     foreach(var m in quarryEnemies){
      hero.SetPositionAndRotation(m.obj.position+V.back,Quaternion.identity);
      for(int hit=0;hit<m.maxHp&&m.hp>0;hit++){swingId++;impacts=1;Sweep();}
      Check(m.death>0,"real combat enters death state");
     }
     Enemies(.75f);
     Check(QuarryClear,"clear after death animation");
     QuarryAdvance();
    }
    Check(!InQuarry&&life.quarryClears==run+1&&life.ore==8+4*run&&state.cash==12+30*run,"completion payout");
    Check(!CanEnterQuarry,"cooldown");
    Check(QuarryCommission()&&!QuarryCommission(),"one commission per clear");
    life.quarryReady=0;
   }
   Check(life.kills==0&&life.ore==8&&state.cash==60,"no wild kill payouts");
   Debug.Log("QUARRY QA PASS two runs, combat, bounds, withdrawal and commissions");
  } finally{
   if(InQuarry)ExitQuarry("测试结束");
   hero.SetPositionAndRotation(position,rotation);
   state=original;hp=oldHp;
  }
 }
}
#endif
