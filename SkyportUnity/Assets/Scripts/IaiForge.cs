using System;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pass {
 // Keep the shipped life.iai key and its original v1 fields. Missing hammer
 // flags deserialize as false. One selection and one feedback preference.
 [Serializable] public sealed class IaiEquipment {
  public int version;
  public bool blueprint,owned,reduceEffects;
  public bool hammerBlueprint,hammerOwned;
  public string equipped;
  public int intent;
  public void Restore(){
   if(version==0)version=1;
   if(version!=1)return;
   blueprint|=owned;hammerBlueprint|=hammerOwned;
   if(!(owned&&equipped==IaiId||hammerOwned&&equipped==HammerId))equipped="";
   intent=owned?Clamp(intent,0,IntentMax):0;
  }
 }
 const string IaiId="WPN017",IaiLabel="居合太刀",HammerId="WPN021",HammerLabel="雷霆战锤";
 const int IntentMax=15;
 IaiEquipment Katana=>life.iai;
 bool HasIai=>Katana.version==1&&Katana.owned;
 bool HasHammer=>Katana.version==1&&Katana.hammerOwned;
 bool UsingIai=>HasIai&&Katana.equipped==IaiId;
 bool UsingHammer=>HasHammer&&Katana.equipped==HammerId;
 bool QuietIai=>UsingIai&&Katana.reduceEffects;
 bool ReducedWeaponFx=>(UsingIai||UsingHammer)&&Katana.reduceEffects;
 string WeaponLabel(string id)=>id==HammerId?HammerLabel:id==IaiId?IaiLabel:WeaponProgression.Name(life.weaponRank);
 string EquippedName=>UsingHammer?HammerLabel:UsingIai?IaiLabel:WeaponProgression.Name(life.weaponRank);
 string NextWeapon=>UsingHammer?"":!UsingIai&&HasIai?IaiId:HasHammer?HammerId:"";
 string SwitchLabel=>NextWeapon==""?"换回原剑":"换"+WeaponLabel(NextWeapon);
 Texture2D iaiIcon,hammerIcon;
 bool iaiSmithPage,smithHammer;
 readonly struct ForgePlan {
  public readonly string id;
  public readonly int clears,ore,amber,gold;
  public ForgePlan(string id,int clears,int ore,int amber,int gold){
   this.id=id;this.clears=clears;this.ore=ore;this.amber=amber;this.gold=gold;
  }
 }
 static readonly ForgePlan iaiPlan=new ForgePlan(IaiId,1,6,1,48);
 static readonly ForgePlan hammerPlan=new ForgePlan(HammerId,2,9,2,108);
 bool IaiOption(float x,float y,float w,float h,string label,bool on=false){
  var rect=new Rect(x,y,w,h);
  TabSurface(rect,label,on,18,true);
  if(!GUI.Button(rect,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void OpenForge(bool hammer){smithHammer=hammer;iaiSmithPage=true;}
 void IaiSmith(float x,float y){
  ForgePlan plan=smithHammer?hammerPlan:iaiPlan;
  bool made=smithHammer?HasHammer:HasIai,known=smithHammer?Katana.hammerBlueprint:Katana.blueprint;
  string name=WeaponLabel(plan.id);
  if(smithHammer&&!hammerIcon)hammerIcon=Resources.Load<Texture2D>(HammerId);
  if(!smithHammer&&!iaiIcon)iaiIcon=Resources.Load<Texture2D>(IaiId);
  GUI.DrawTexture(new Rect(x+29,y+99,112,112),smithHammer?hammerIcon:iaiIcon,ScaleMode.ScaleToFit);
  Text(name+"  ·  "+plan.id,x+166,y+117,21,gold,false,406);
  Text(made?"已打造  ·  当前装备 "+EquippedName:known?"已持有蓝图":
   $"旧采石场通关 {life.quarryClears}/{plan.clears} 次  ·  免费领取蓝图",x+166,y+155,19,cream,false,418);
  Text(made?(smithHammer?"重砸  ·  震荡击退  ·  雷霆判决":"剑意 "+Katana.intent+" / 15  ·  换装保留剑意"):
   $"矿石 {life.ore}/{plan.ore}  ·  琥珀 {life.amber}/{plan.amber}  ·  {plan.gold} 金",x+166,y+190,19,mint,false,415);
  Text(smithHammer?"双手重砸，中心伤害更高。潮湿敌人之间可传导雷电。":"轻点拔刀，命中得 1 剑意。长按 3 秒，摇杆瞄准月牙斩。",x+28,y+240,18,cream,false,555);
  Text(smithHammer?"最多连接 8 个目标，连到 3 个触发雷霆判决。":"剑意满 15，点刹那或按 U。可在随身物品中换剑。",x+28,y+273,18,cream,false,555);
  string swap=Katana.equipped==plan.id?"":plan.id;
  string action=made?"换上"+WeaponLabel(swap):known?"打造"+name+"  ·  "+plan.gold+" 金":"领取"+name+"蓝图";
  if(IaiOption(x+25,y+307,560,69,action,true)){
   if(made)EquipWeapon(swap);else ForgeWeapon(plan);
  }
  if(IaiOption(x+25,y+395,335,68,"减少闪光与震动  ·  "+(Katana.reduceEffects?"开":"关"))){
   Katana.reduceEffects=!Katana.reduceEffects;Persist();
  }
  if(IaiOption(x+375,y+395,210,68,"返回铁匠铺"))iaiSmithPage=false;
 }
 void ForgeWeapon(ForgePlan plan){
  if(location==null||location.id!="smith"||Katana.version!=1)return;
  bool hammer=plan.id==HammerId;
  if(!hammer&&plan.id!=IaiId||(hammer?HasHammer:HasIai))return;
  string label=WeaponLabel(plan.id);
  if(!(hammer?Katana.hammerBlueprint:Katana.blueprint)){
   if(life.quarryClears<plan.clears){Talk("再通关旧采石场 "+(plan.clears-life.quarryClears)+" 次可领蓝图");return;}
   if(hammer)Katana.hammerBlueprint=true;else Katana.blueprint=true;
   Persist();Talk("已领取"+label+"蓝图");return;
  }
  if(life.ore<plan.ore||life.amber<plan.amber){Talk("材料不足 · 旧采石场可获得矿石和琥珀");return;}
  if(float.IsNaN(state.cash)||float.IsInfinity(state.cash)||!Spend(plan.gold))return;
  life.ore-=plan.ore;life.amber-=plan.amber;
  if(hammer)Katana.hammerOwned=true;else Katana.owned=true;
  Persist();Cue(11);Talk("已打造"+label+" · 可换上使用");
 }
 void EquipWeapon(string id){
  if(Katana.version!=1||id==Katana.equipped||!(id==""||id==IaiId&&HasIai||id==HammerId&&HasHammer))return;
  if(!Ready||tideSkill.WaveActive||iaiMoonLive||freeze>0||hp<=0||FishingActive||carried!=null){
   Talk("请在收招或放下货物后换装");return;
  }
  ResetWeaponMotion();attackRequest=0;counterTime=0;stance=0;
  attackFinger=-1;touchHeld=false;
  Katana.equipped=id;
  RefreshWeaponVisual();Persist();Talk("已装备 "+EquippedName);
 }
}
