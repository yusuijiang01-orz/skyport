using System;
using UnityEngine;
using static Form;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Stored fields are checkpoints. Reading the pen never advances a save.
[Serializable]
public class PigSave {
 [Serializable]
 public class Pig {
  public int id,kg,health,clean,water,food;
  public bool litterTaken;
  public long since;
  public string Name => (id%2==1?"桃桃":"栗子")+" · "+id;
  public string Stage => kg<30?"仔猪":kg<50?"育肥":"成猪";
  public int Hunger => 100-food*25;
  public int Price => kg*health/100;
  public bool Growing => food>0 && water>0 && kg<60;
  public Pig At(long now){
   var p=(Pig)MemberwiseClone();
   while(p.Growing && now-p.since>=15000){
    p.since+=15000;
    p.kg+=2;
    p.health=Math.Max(40,Math.Min(100,p.health+(p.clean>0?2:-6)));
    p.clean=Math.Max(0,p.clean-1);
    p.water--;p.food--;
   }
   return p;
  }
 }
 public const int Cost=12;
 public Pig[] slots={new Pig(),new Pig()};
 public int rev,slot;
 public long at;
 public string op="";
 public bool Valid => slots?.Length==2 && slots[0]!=null && slots[1]!=null;
 public string Apply(int index,string action,long now,ref int feed,ref int stock,ref float cash){
  if(!Valid || index<0 || index>1 || now<at || now<=0 || rev==int.MaxValue)return "牧场数据或时间异常";
  var p=slots[index].At(now);
  bool growing=p.Growing;
  if(action=="buy" || action=="legacy"){
   if(p.id!=0)return "此栏已有猪";
   if(action=="buy"){
    if(cash<Cost)return "金币不足";
    cash-=Cost;
   }else{
    if(stock<1)return "没有库存仔猪";
    stock--;
   }
   p=new Pig{id=rev+1,kg=12,health=80,clean=6};
  }else{
   if(p.id==0)return "请先入栏";
   switch(action){
    case "sack":
     if(feed!=0||p.kg>=60||p.food>0)return "还有余粮";
     if(cash<2)return "饲料需 2 金，也可用玉米加工";
     cash-=2;feed+=2;break;
    case "collect":
     if(p.kg<60||p.litterTaken)return "这一窝还不能领";
     if(stock>=9999)return "库存已满";
     p.litterTaken=true;stock++;break;
    case "feed":
     if(p.kg>=60 || p.food>0)return "已长足或仍有余粮";
     if(p.water==0)return "先给水槽加水";
     if(feed<1)return "饲料不足，请用玉米加工";
     feed--;p.food=4;break;
    case "water":
     if(p.water==6)return "水槽已满";
     p.water=6;break;
    case "clean":
     if(p.clean==6)return "围栏很干净";
     p.clean=6;break;
    case "sell":
     cash+=p.Price;p=new Pig();break;
    default:return "未知操作";
   }
  }
  if(!growing && p.Growing)p.since=now;
  slots[index]=p;op=action;slot=index;at=now;rev++;
  return "";
 }
}

public partial class Pass {
 int pigSelection,pigConfirm;
 string pigHint="";
 Life pigOwner;
 PigSave Pen(){
  if(life==null)return null;
  if(pigOwner!=life){pigOwner=life;pigSelection=pigConfirm=0;pigHint="";}
  return life.pigs??(life.pigs=new PigSave());
 }
 void PigDo(string action){
  var save=Pen();
  pigConfirm=0;
  if(walletOpen){pigHint="请先关闭兑换窗口";return;}
  long now=FarmNow();int old=save.slots[pigSelection].At(now).Price;
  pigHint=save.Apply(pigSelection,action,now,ref life.feed,ref life.stock[1],ref state.cash);
  if(pigHint!="")return;
  if(action=="feed")state.errands|=FedPig;
  if(action=="collect")state.errands|=RaisedPig;
  pigHint=action=="collect"?"仔猪已入库，可放入空栏":action=="sack"?"买到两份饲料，点喂猪":
   action=="sell"?"已出售，收入 "+old+" 金":action=="feed"?"投喂成功，消耗 1 份玉米饲料":
   action=="clean"?"围栏已清理":action=="water"?"水槽已加满":"仔猪已入栏";
  Persist();
 }
 void PigMenu(){
  var save=Pen();
  float x=(W-510)/2,y=(Ht-528)/2+7;
  if(save==null||!save.Valid||life.stock==null||life.stock.Length<2){
   Text("牧场数据异常，请重新进入",x+22,y+100,18,hot);return;
  }
  Text("玉米饲料 "+life.feed+" 份     库存仔猪 "+life.stock[1]+" 只",x+22,y+81,18,mint);
  long now=FarmNow();
  for(int i=0;i<2;i++){
   var a=save.slots[i];
   if(Btn(x+20+i*240,y+99,230,52,(i+1)+" 栏  "+(a.id==0?"空闲":a.Name),pigSelection==i)){
    pigSelection=i;pigConfirm=0;pigHint="";
   }
  }
  var p=save.slots[pigSelection].At(now);
  if(p.id==0){
   Text("买入或从库存带入一只仔猪。",x+22,y+202,20,cream);
   Text("先加水再投喂，每份饲料可增重 8 公斤。",x+22,y+242,17,mint);
   if(Btn(x+20,y+300,230,58,"买入栏 · "+PigSave.Cost+" 金"))PigDo("buy");
   else if(Btn(x+260,y+300,230,58,"库存仔猪入栏"))PigDo("legacy");
  }else{
   Text(p.Stage+"   "+p.kg+" 公斤    健康 "+p.health+"    饥饿 "+p.Hunger,x+22,y+192,20,cream);
   Text("清洁 "+p.clean+"/6     水量 "+p.water+"/6     余粮 "+p.food+"/4",x+22,y+227,18,mint);
   string status=p.kg>=60?"已长足，可领一窝或出售":p.food==0?"饲料已耗尽，暂停增重":p.water==0?"缺水，暂停增重":
    "增重中 · "+((p.since+15999-now)/1000)+" 秒后 +2 公斤";
   Text(status+(p.clean==0?"  ·  脏污损害健康":""),x+22,y+264,17,gold);
   bool collect=p.kg>=60&&!p.litterTaken;
   if(Btn(x+20,y+286,150,53,collect?"领仔猪":life.feed==0?"买料 2 金":"投喂 1 份"))PigDo(collect?"collect":life.feed==0?"sack":"feed");
   else if(Btn(x+180,y+286,150,53,"加水"))PigDo("water");
   else if(Btn(x+340,y+286,150,53,"清理"))PigDo("clean");
   else if(Btn(x+20,y+354,470,53,(pigConfirm==p.id?"确认出售 ":"出售 ")+p.Name+" · "+p.Price+" 金")){
    if(pigConfirm==p.id)PigDo("sell");else{pigConfirm=p.id;pigHint=collect?"还可先领一只仔猪，卖出会放弃领取。":"再次点击确认，出售后不可撤回。";}
   }
  }
  Text(pigHint,x+22,y+484,17,Color.white,false,462);
 }

 // Two reusable rigs in the existing fenced yard centred at (8,-12).
 class PigRig {
  public Transform root,body,head,grain,water,dirt,young;
  public Transform[] legs=new Transform[4];
  public int id;
  public PigSave.Pig source,view;
 }
 readonly PigRig[] pigRigs=new PigRig[2];
 PigRig BuildPig(int i){
  var r=new PigRig();
  var yard=Node("Pig pen "+i,transform,new V(6.65f+i*2.7f,quay+.1f,-12));
  var f=new Form();
  for(int j=0;j<2;j++)Fit(f,"Trough",new V(j*.92f,.09f,-2.28f));
  f.Finish("Troughs",yard,toon);
  f=new Form();f.RoundProp(new V(0,.21f,-2.28f),new V(.38f,.11f,.21f),gold);
  r.grain=f.Finish("Corn",yard,toon);
  f=new Form();f.Block(new V(.92f,0,-2.28f),new V(.75f,.04f,.42f),Hex(0x53ceee));
  r.water=f.Finish("Water",yard,toon);
  f=new Form();f.RoundProp(new V(.4f,.01f,.5f),new V(.67f,.02f,.49f),Hex(0x765239));
  r.dirt=f.Finish("Mud",yard,toon);
  f=new Form();FarmModel(f,FarmCrop.Pig,false);
  r.young=f.Finish("Piglet awaiting collection",yard,toon);
  r.root=Node("Pig",yard,V.zero);
  Color skin=Hex(i==0?0xffb49f:0xf7ceab),rose=Hex(0xe97677);
  f=new Form();f.Ball(V.zero,new V(.46f,.43f,.68f),skin,16);
  f.Ball(new V(0,.12f,-.67f),V.one*.09f,rose,8);
  r.body=f.Finish("Body",r.root,toon);
  f=new Form();f.Ball(V.zero,V.one*.35f,skin);
  f.Ball(new V(0,-.08f,.32f),new V(.19f,.12f,.09f),rose);
  for(int s=-1;s<=1;s+=2){
   f.Pipe(new V(.2f*s,.21f,0),new V(.31f*s,.47f,.04f),.14f,.015f,rose,6);
   f.Ball(new V(.17f*s,.05f,.3f),V.one*.046f,slate,8);
   f.Ball(new V(.072f*s,-.08f,.402f),V.one*.029f,slate,6);
  }
  r.head=f.Finish("Head",r.body,toon);r.head.localPosition=new V(0,.04f,.55f);
  for(int j=0;j<4;j++){
   f=new Form();f.Pipe(V.zero,V.down*.34f,.12f,.083f,skin);
   f.Pipe(V.down*.32f,V.down*.39f,.084f,.082f,slate);
   r.legs[j]=f.Finish("Leg",r.root,toon);
   r.legs[j].localPosition=new V(j%2==0?-.23f:.23f,.39f,j<2?-.34f:.34f);
  }
  return r;
 }
 void PigTick(float dt){
  var save=Pen();
  if(page==0)pigConfirm=0;
  if(save==null||!save.Valid||toon==null)return;
  long now=FarmNow();
  for(int i=0;i<2;i++){
   var r=pigRigs[i]??(pigRigs[i]=BuildPig(i));
   var a=save.slots[i];
   if(r.source!=a||now<r.view.since||(r.view.Growing && now-r.view.since>=15000)){
    r.source=a;r.view=a.At(now);
   }
   var p=r.view;
   r.young.gameObject.SetActive(p.kg>=60&&!p.litterTaken);
   if(r.young.gameObject.activeSelf){
    r.young.localPosition=new V(.74f,.035f+.019f*Sin(time*9),-.45f+.7f*Sin(time*.8f));
    r.young.localRotation=Quaternion.Euler(0,90-90*Cos(time*.8f),0);
   }
   r.root.gameObject.SetActive(p.id!=0);
   r.grain.gameObject.SetActive(p.food>0);
   r.dirt.gameObject.SetActive(p.id!=0 && p.clean<=2);
   r.water.gameObject.SetActive(p.water>0);
   r.water.localPosition=V.up*(.17f+.012f*p.water);
   if(r.id!=p.id){r.id=p.id;r.root.localPosition=V.forward;}
   if(p.id==0)continue;
   float t=Time.time+i*7,phase=Repeat(t,18),size=.69f+(p.kg-12)*.008f;
   bool meal=p.Growing && now-p.since<8500;
   bool rest=!meal && phase>12;
   var target=meal?new V(0,0,-2.12f+.87f*size):new V(.43f*Sin(t*.68f),0,.46f+1.12f*Cos(t*.5f));
   V dir=target-r.root.localPosition;
   bool walk=!rest && dir.sqrMagnitude>.0025f;
   if(walk)r.root.localPosition=V.MoveTowards(r.root.localPosition,target,dt*(meal?1.45f:.75f));
   if(walk||meal)r.root.localRotation=Quaternion.RotateTowards(r.root.localRotation,Quaternion.LookRotation(walk?dir:V.back),dt*235);
   bool chew=meal&&!walk;
   r.root.localScale=V.one*size;
   r.body.localPosition=V.up*((rest?.435f:.59f)+.018f*Sin(t*(walk?14:3)));
   r.head.localRotation=Quaternion.Euler(chew?39+8*Sin(t*9):rest?22:5,0,0);
   for(int j=0;j<4;j++)r.legs[j].localRotation=Quaternion.Euler(rest?65:walk?26*Sin(t*7)*(j==0||j==3?1:-1):0,0,0);
  }
 }
}


