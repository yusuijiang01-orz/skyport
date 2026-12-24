using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass {
 static readonly string[] trials={"旧采石场","潮汐洞窟","白帆码头","灯笼村夜巡","废弃船坞","风桥试炼","旧港遗迹","毒雾林地","商队突围","天空港断塔"};
 int trial,step, cargo,route;
 float elapsed,clock, hazard;
 bool finished,carrying;
 Transform[] nodes;
 Transform vehicle,zone;
 V target;
 bool TrialBoss=>trial==4||trial==7||trial==9||trial==0&&quarryStage==3;
 V TrialPosition=>hero.position-QuarryCenter;
 void TrialMenu(){
  float x=(W-720)/2,y=(Ht-510)/2;
  Box(new Rect(x,y,720,510),night,18);
  Text("挑战副本 · "+(CanEnterQuarry?"可进入":"结算冷却 "+Seconds(life.quarryReady)+" 秒"),x+24,y+40,24,cream);
  if(Btn(x+630,y+14,60,48,"×")){page=5;return;}
  for(int i=0;i<10;i++){
   if(Btn(x+20+i%2*345,y+80+i/2*82,336,66,(i+1)+" · "+trials[i],i==0)&&CanEnterQuarry){
    trial=i;EnterQuarry();return;
   }
  }
 }
 Transform Prop(string name,V position,Color color,V size){
  var f=new Form();f.Block(V.up*size.y*.5f,size,color);
  var obj=f.Finish(name,quarryRoot,toon);obj.localPosition=position;return obj;
 }
 void SetupTrial(){
  step=route=0;elapsed=clock=hazard=0;finished=carrying=false;
  nodes=new Transform[4];vehicle=zone=null;
  if(trial==0&&quarryStage!=3)return;
  quarryEnemies=System.Array.Empty<Mob>();
  if(TrialBoss){
   var boss=QuarryEnemy(2,0,1.6f,true);
   boss.obj.name=trial==4?"铁锚巨蟹":trial==7?"雾母":trial==9?"风暴巨像":"深井守卫";
   quarryEnemies=new[]{boss};
   if(trial==4){
    SetupCrab(boss);
    var deck=new Form();
    for(int i=0;i<19;i++)deck.Block(new V(0,.02f,-5.4f+i*.6f),new V(10,.05f,.58f),Hex(i%2==0?0x785339:0x886243));
    for(int side=-1;side<=1;side+=2){
     deck.Block(new V(side*4.72f,.46f,0),new V(.19f,.87f,11),brown);
     for(int j=0;j<5;j++)deck.Block(new V(side*4.72f,.8f,j*2.4f-4.8f),new V(.24f,1.6f,.26f),gold);
    }
    deck.Finish("船坞木板",quarryRoot,earth);
    for(int i=-1;i<=1;i+=2){
     var claw=Prop("巨钳",V.zero,Hex(0xc85838),new V(.62f,.52f,.9f));
     claw.SetParent(boss.obj,false);claw.localPosition=new V(i*.6f,.23f,-.37f);
    }
   }
   if(trial==7||trial==9){
    for(int i=0;i<3;i++)nodes[i]=Prop(trial==7?"毒囊":"供能装置",new V((i-1)*3,0,i==1?3:-1),Hex(trial==7?0xb666c9:0x66d8ff),new V(.65f,1,.65f));
   }else{
    for(int i=0;i<2;i++)nodes[i]=Prop(trial==4?"船架":"支柱",new V(i==0?-3:3,0,-1),gold,new V(.72f,2.4f,.72f));
   }
  }else if(trial==1){
   zone=Prop("潮水",new V(0,.02f,0),Hex(0x278cbe),new V(10,.04f,5));
   for(int i=0;i<2;i++)nodes[i]=Prop("高台",new V(i==0?-3:3,0,0),cream,new V(2,.18f,2));
   nodes[2]=Prop("矿晶",V.forward*4,mint,new V(.48f,.82f,.48f));
  }else if(trial==2||trial==8){
   cargo=100;vehicle=Prop("货物",V.back*3,Hex(0xba783c),new V(1.65f,.85f,1.5f));
   if(trial==2){
    var deck=new Form();
    for(int j=0;j<20;j++)deck.Block(new V(0,.02f,j*.58f-5.5f),new V(5,.045f,.55f),Hex(j%2==0?0x966342:0x84583d));
    for(int side=-1;side<=1;side+=2){
     deck.Block(new V(side*3.85f,.02f,0),new V(2.65f,.04f,12),Hex(0x168ca4));
     deck.Block(new V(side*2.55f,.35f,0),new V(.12f,.7f,12),brown);
    }
    deck.Finish("货船甲板",quarryRoot,earth);
    var boat=new Form();Fit(boat,"Skiff",V.zero);
    var hull=boat.Finish("救援船",vehicle,toon);hull.localPosition=V.down*.15f;hull.localScale=new V(1.65f,1,1.25f);
    planks=2;repairTime=0;
   }
   if(trial==2)quarryEnemies=new[]{QuarryEnemy(1,-2,0),QuarryEnemy(1,2,2)};
  }else if(trial==3||trial==6){
   for(int i=0;i<3;i++)nodes[i]=Prop("机关",new V((i-1)*3,0,i==1?2:-1),Hex(0x8c7158),new V(.5f,1.45f,.5f));
   nodes[3]=Prop(trial==3?"幻影":"宝箱",V.forward*4,Hex(0x6f97cf),new V(.8f,.85f,.8f));
   if(trial==3){
    for(int i=-1;i<=1;i++){
     var person=Prop("村民",new V(i*2,0,4),Hex(0x6f97cf),new V(.8f,.85f,.8f));
     if(i==0)person.gameObject.SetActive(false);
     var head=Prop("头",V.zero,cream,new V(.53f,.48f,.53f));
     head.SetParent(i==0?nodes[3]:person,false);head.localPosition=V.up*.85f;
    }
   }else zone=Prop("水道",V.forward*2.9f,Hex(0x267eaa),new V(10,.09f,1.4f));
  }else if(trial==5){
   cargo=3;
   for(int i=0;i<3;i++)nodes[i]=Prop("风障",new V(0,0,i*2-2),Hex(0x64cce6),new V(9,.48f,.28f));
  }
 }
 bool NearProp(Transform obj)=>obj!=null&&obj.gameObject.activeSelf&&V.Distance(TrialPosition,obj.localPosition)<1.65f;
 void InteractTrial(){
  if(finished||!InQuarry)return;
  if(trial==1&&elapsed%9<=5&&NearProp(nodes[2])){carrying=true;nodes[2].gameObject.SetActive(false);}
  if(trial==2&&NearProp(vehicle)&&planks>0&&cargo<100)repairTime=1.1f;
  if(trial==8&&route==0){
   route=TrialPosition.x<0?1:2;clock=0;
   vehicle.localPosition+=V.right*(route==1?-2:2);
   Talk(route==1?"工人修路 · 保护货车":"护卫守货 · 清理路障");return;
  }
  if(trial==3||trial==6||trial==7||trial==9){
   for(int i=0;i<3;i++)if(NearProp(nodes[i])){
    if(trial==6&&i!=new[]{0,2,1}[step]){Talk("按左、右、中顺序转动");return;}
    nodes[i].gameObject.SetActive(false);step++;
    if(trial==3){
     Prop("灯火",nodes[i].localPosition,gold,new V(.52f,1.6f,.52f));
     if(step==3)Prop("幻影标记",nodes[3].localPosition+V.up*1.4f,Hex(0xa653dc),new V(.46f,.32f,.46f));
    }
    if(trial==6){zone.localScale=new V(1-step*.24f,1,1);if(step==3)zone.gameObject.SetActive(false);}

    return;
   }
   if(step==3&&NearProp(nodes[3]))finished=true;
  }
 }
 void TrialTick(float dt){
  if(finished||page!=0||hp<=0)return;
  elapsed+=dt;clock+=dt;
  if(TrialBoss){BossTick(dt);return;}
  if(trial==6&&step<3&&TrialPosition.z>2.5f){
   hero.position=QuarryCenter+new V(TrialPosition.x,lift,2.5f);
  }
  if(trial==1){
   bool high=elapsed%9>5;
   zone.localScale=new V(1,high?4:1,1);
   if(high&&Abs(TrialPosition.z)<2.5f&&!NearProp(nodes[0])&&!NearProp(nodes[1])&&immune<=0)Injure(false,14);
   finished=carrying&&TrialPosition.z< -3.8f;
  }else if(trial==2||trial==8){
   if(trial==8&&route==0)return;
   hazard=Max(0,hazard-dt);
   if(trial==2&&repairTime>0){
    if(!NearProp(vehicle)||hurt>0)repairTime=0;
    else if((repairTime-=dt)<=0){planks--;cargo=Min(100,cargo+30);Talk("修补完成 · 木板剩余 "+planks);}
   }
   V p=vehicle.localPosition;
   if(V.Distance(TrialPosition,p)<3)p.z=Min(4,p.z+dt*(route==1?1.1f:.72f));
   vehicle.localPosition=p;
   if(trial==2)vehicle.localRotation=Quaternion.Euler((100-cargo)*.12f,0,0);
   if(clock>=3){
    clock=0;
    if(trial==2){
     foreach(var m in quarryEnemies)if(m.hp>0&&V.Distance(m.obj.position,vehicle.position)<3)cargo-=12;
    }else if(route==1&&V.Distance(TrialPosition,p)>1.8f||route==2&&Abs(TrialPosition.x)<1.2f)cargo-=15;
   }
   if(cargo<=0){ExitQuarry("货物损毁 · 挑战失败");return;}
   finished=p.z>=4;
  }else if(trial==5){
   if(elapsed>25){ExitQuarry("超时 · 挑战失败");return;}
   for(int i=0;i<3;i++)if(nodes[i].gameObject.activeSelf&&TrialPosition.z>=i*2-2){
    if(!Flying&&act!=Act.Roll)cargo--;
    nodes[i].gameObject.SetActive(false);
   }
   if(cargo==0){ExitQuarry("货物破损");return;}
   finished=TrialPosition.z>4;
  }
 }
 void BossTick(float dt){
  var boss=quarryEnemies[0];
  if(boss.hp<=0){finished=boss.death<=0;return;}
  if(trial==4){CrabTick(boss,dt);return;}
  if(trial==9&&step==3&&boss.hp<=boss.maxHp/2){
   if(vehicle==null)vehicle=Prop("旋风",V.zero,Hex(0x93cbef),new V(.7f,1.65f,.7f));
   vehicle.localPosition=new V(3.6f*Sin(elapsed*1.7f),0,3.6f*Cos(elapsed*1.7f));
   if(NearProp(vehicle)&&immune<=0)Injure(false,12);
  }
  if(trial==9&&hazard>0){
   hazard-=dt;
   if(hazard<=0){
    zone.gameObject.SetActive(false);
    if(Abs(TrialPosition.x-target.x)<1.25f&&Abs(TrialPosition.z-target.z)<1.25f&&immune<=0)Injure(true,22);
   }
  }
  if(trial==0||trial==4){
   if(trial==0&&step>0&&clock>=4.5f&&hazard<=0){
    clock=0;hazard=1.15f;target=TrialPosition;target.y=0;
    zone.localRotation=Quaternion.identity;zone.localPosition=target;
    zone.localScale=new V(14,1,2.5f);zone.gameObject.SetActive(true);
    Talk("震地落石 · 离开红色区域");
   }
   if(trial==0&&step>0&&hazard>0){
    hazard-=dt;
    if(hazard<=0){
     zone.gameObject.SetActive(false);
     if(V.Distance(TrialPosition,target)<1.3f&&immune<=0)Injure(true,18);
    }
    return;
   }
   if(clock>=3&&hazard<=0&&step==0){
    target=TrialPosition;target.y=0;hazard=1.2f;clock=0;boss.recovery=1.3f;
    if(zone==null)zone=Prop("冲锋方向",V.zero,Hex(0xff5637),new V(.18f,.045f,1));
    V line=target-boss.obj.localPosition;
    if(line.sqrMagnitude<.01f)line=V.back;
    zone.localPosition=boss.obj.localPosition+line.normalized*3.8f;
    zone.localRotation=Quaternion.LookRotation(line);
    zone.localScale=new V(1,1,7.6f);zone.gameObject.SetActive(true);
    Talk(trial==4?"冲锋预警 · 引向船架":"冲锋预警 · 引向金色支柱");
   }
   if(hazard>0){
    hazard-=dt;
    if(hazard<=0){
     zone.gameObject.SetActive(false);
     V from=boss.obj.localPosition;
     V dir=(target-from).normalized;
     if(dir.sqrMagnitude<.01f)dir=V.back;
     V end=from+dir*8;
     end.x=Clamp(end.x,-4.6f,4.6f);end.z=Clamp(end.z,-5,5);
     foreach(var pillar in nodes)if(pillar!=null&&pillar.gameObject.activeSelf&&V.Distance(pillar.localPosition,from+dir*Clamp(V.Dot(pillar.localPosition-from,dir),0,8))<1.45f){
      pillar.gameObject.SetActive(false);step++;end=pillar.localPosition;
      boss.recovery=3;boss.exposed=true;Talk("护甲破裂 · 攻击核心");break;
     }
     boss.center=QuarryCenter+end;boss.obj.position=boss.center;
     if(V.Distance(TrialPosition,from+dir*Clamp(V.Dot(TrialPosition-from,dir),0,V.Distance(from,end)))<1.3f&&immune<=0)Injure(true,18);
    }
   }
  }else if(clock>=4){
   clock=0;
   if(trial==7&&step<3){
    var list=new System.Collections.Generic.List<Mob>(quarryEnemies);
    if(list.Count<5)list.Add(QuarryEnemy(1,2,-2));
    quarryEnemies=list.ToArray();
   }
   if(trial==9&&step==3){
    target=TrialPosition;target.y=0;hazard=1.1f;
    if(zone==null)zone=Prop("雷击",target,Hex(0xe4c641),new V(2.5f,.04f,2.5f));
    zone.localPosition=target;zone.gameObject.SetActive(true);
    Talk("雷击 · 离开黄色区域");
   }
   if(trial==7&&step==3&&boss.warning!=null){boss.warning.gameObject.SetActive(true);boss.windup=1.35f;boss.aim=hero.position;boss.radius=2.6f;boss.warning.position=boss.aim;boss.warning.localScale=V.one*boss.radius;Talk("毒雾喷发 · 重击打断");}
  }
 }
 void TrialHUD(){
  string hint=trial==1?(carrying?"带矿晶返回入口":"退潮取晶 · 涨潮上高台"):trial==2?"船体 "+cargo+" · 木板 "+planks+(repairTime>0?" · 修理中":""):trial==3?"点亮三灯 · 找出幻影 "+step+"/3":trial==5?"跳跃或翻滚过障碍 · "+CeilToInt(25-elapsed)+" 秒":trial==6?"机关顺序 左、右、中 · 找宝箱":trial==8?(route==0?"左路修路 · 右路守货":"护送货物 · "+cargo):trial==7?"清除毒囊 · "+step+"/3":trial==9?"关闭供能装置 · "+step+"/3":"引冲锋撞柱 · 攻击核心";
  if(trial==4)hint=step==0?"引向船架或攻击卡住的钳子":"破甲 · 留意铁锚回程";
  Text(trials[trial]+" · "+hint,W/2-290,100,18,cream,true,580);
  if(TrialBoss)Text(quarryEnemies[0].obj.name+"  "+quarryEnemies[0].hp+" / "+quarryEnemies[0].maxHp,W/2-160,130,20,gold,true,320);
  if(!finished&&(trial==1||trial==2||trial==3||trial==6||trial==7||trial==8||trial==9)&&Btn(W/2-125,Ht-208,250,56,"互动 · F",true))InteractTrial();
 }
}
