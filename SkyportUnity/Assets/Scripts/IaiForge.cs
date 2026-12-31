using System;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pass {
 // Keep the shipped life.iai key and its original v1 fields. Missing weapon
 // flags deserialize as false. One selection and one feedback preference.
 [Serializable] public sealed class IaiEquipment {
  public int version;
  public bool blueprint,owned,reduceEffects,bareSpear,bareIai,softIai,customIaiFx;
  public bool hammerBlueprint,hammerOwned,wheelBlueprint,wheelOwned,photonOwned,photonBlueprint,spearOwned,spearBlueprint;
  public string equipped;
  public int intent;
  public void Restore(){
   if(version==0)version=1;
   if(version!=1)return;
   // Test inventory for both fresh profiles and existing saves. Keep the selected weapon.
   owned=hammerOwned=wheelOwned=photonOwned=photonBlueprint=spearOwned=spearBlueprint=true;
   blueprint|=owned;hammerBlueprint|=hammerOwned;wheelBlueprint|=wheelOwned;
   if(!(owned&&equipped==IaiId||hammerOwned&&equipped==HammerId||wheelOwned&&equipped==WheelId||spearOwned&&equipped==SpearId||photonOwned&&equipped==PhotonId))equipped="";
   intent=owned?Clamp(intent,0,IntentMax):0;
  }
 }
 const string IaiId="WPN017",IaiLabel="居合太刀",HammerId="WPN021",HammerLabel="雷霆战锤";
 const string WheelId="WPN020",WheelLabel="月轮刃";
 const string SpearId="WPN014",SpearLabel="精钢长枪";
 bool HasSpear=>Katana.version==1&&Katana.spearOwned;
 bool UsingSpear=>HasSpear&&Katana.equipped==SpearId;
 static readonly ForgePlan spearPlan=new ForgePlan(SpearId,1,6,1,48);
 Texture2D spearIcon;
 const string PhotonId="WPN006",PhotonLabel="光子拳套";
 bool HasPhoton=>Katana.version==1&&Katana.photonOwned;
 bool UsingPhoton=>HasPhoton&&Katana.equipped==PhotonId;
 static readonly ForgePlan photonPlan=new ForgePlan(PhotonId,1,6,1,48);
 Texture2D photonIcon;
 const int IntentMax=15;
 IaiEquipment Katana=>life.iai;
 bool HasIai=>Katana.version==1&&Katana.owned;
 bool HasHammer=>Katana.version==1&&Katana.hammerOwned;
 bool HasWheel=>Katana.version==1&&Katana.wheelOwned;
 bool UsingWheel=>HasWheel&&Katana.equipped==WheelId;
 bool UsesSwordSkills=>!UsingHammer&&!UsingWheel&&!UsingPhoton&&!UsingSpear;
 bool PressAndHoldWeapon=>UsingIai||UsingWheel||UsingPhoton||UsingSpear;
 bool UsesForgedWeapon=>UsingIai||UsingHammer||UsingWheel||UsingPhoton||UsingSpear;
 bool CanSwitchWeapon=>HasIai||HasHammer||HasWheel||HasPhoton||HasSpear;
 bool UsingIai=>HasIai&&Katana.equipped==IaiId;
 bool UsingHammer=>HasHammer&&Katana.equipped==HammerId;
 bool BareIai=>UsingIai&&Katana.bareIai;
 bool SoftIai=>Katana.customIaiFx?Katana.softIai:Katana.reduceEffects;
 bool QuietIai=>UsingIai&&(SoftIai||Katana.bareIai);
 bool ReducedWeaponFx=>UsingIai?QuietIai:BareSpear||UsesForgedWeapon&&Katana.reduceEffects;
 string WeaponLabel(string id)=>id==SpearId?SpearLabel:id==PhotonId?PhotonLabel:id==WheelId?WheelLabel:id==HammerId?HammerLabel:id==IaiId?IaiLabel:WeaponProgression.Name(life.weaponRank);
 string EquippedName=>WeaponLabel(UsesForgedWeapon?Katana.equipped:"");
 string NextWeapon{
  get{
   if(UsingSpear)return "";
   if(UsingPhoton)return HasSpear?SpearId:"";
   if(UsingWheel)return HasPhoton?PhotonId:HasSpear?SpearId:"";
   if(!UsesForgedWeapon&&HasIai)return IaiId;
   if(!UsingHammer&&HasHammer)return HammerId;
   return HasWheel?WheelId:HasPhoton?PhotonId:HasSpear?SpearId:"";
  }
 }
 string SwitchLabel=>NextWeapon==""?"换回原剑":"换"+WeaponLabel(NextWeapon);
 Texture2D iaiIcon,hammerIcon,wheelIcon;
 bool iaiSmithPage;
 ForgePlan smithPlan;
 readonly struct ForgePlan {
  public readonly string id;
  public readonly int clears,ore,amber,gold;
  public ForgePlan(string id,int clears,int ore,int amber,int gold){
   this.id=id;this.clears=clears;this.ore=ore;this.amber=amber;this.gold=gold;
  }
 }
 static readonly ForgePlan iaiPlan=new ForgePlan(IaiId,1,6,1,48);
 static readonly ForgePlan hammerPlan=new ForgePlan(HammerId,2,9,2,108);
 static readonly ForgePlan wheelPlan=new ForgePlan(WheelId,1,6,1,48);
 bool OwnsWeapon(string id)=>id==SpearId?HasSpear:id==IaiId?HasIai:id==HammerId?HasHammer:id==PhotonId?HasPhoton:id==WheelId&&HasWheel;
 bool HasBlueprint(string id)=>id==SpearId?Katana.spearBlueprint:id==IaiId?Katana.blueprint:id==HammerId?Katana.hammerBlueprint:id==PhotonId?Katana.photonBlueprint:id==WheelId&&Katana.wheelBlueprint;
 bool IaiOption(float x,float y,float w,float h,string label,bool on=false){
  var rect=new Rect(x,y,w,h);
  TabSurface(rect,label,on,18,true);
  if(!GUI.Button(rect,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void OpenForge(ForgePlan plan){smithPlan=plan;iaiSmithPage=true;}
 void IaiSmith(float x,float y){
  ForgePlan plan=smithPlan;bool spear=plan.id==SpearId,photon=plan.id==PhotonId;bool wheel=plan.id==WheelId,smithHammer=plan.id==HammerId;
  bool made=OwnsWeapon(plan.id),known=HasBlueprint(plan.id);
  string name=WeaponLabel(plan.id);
  if(smithHammer&&!hammerIcon)hammerIcon=Resources.Load<Texture2D>(HammerId);
  if(wheel&&!wheelIcon)wheelIcon=Resources.Load<Texture2D>(WheelId);
  if(spear&&!spearIcon)spearIcon=Resources.Load<Texture2D>(SpearId);
  if(photon&&!photonIcon)photonIcon=Resources.Load<Texture2D>(PhotonId);
  if(!spear&&!photon&&!wheel&&!smithHammer&&!iaiIcon)iaiIcon=Resources.Load<Texture2D>(IaiId);
  GUI.DrawTexture(new Rect(x+29,y+99,112,112),spear?spearIcon:photon?photonIcon:wheel?wheelIcon:smithHammer?hammerIcon:iaiIcon,ScaleMode.ScaleToFit);
  Text(name+"  ·  "+plan.id,x+166,y+117,21,gold,false,406);
  Text(made?"已拥有  ·  当前装备 "+EquippedName:known?"已持有蓝图":
   $"旧采石场通关 {life.quarryClears}/{plan.clears} 次  ·  免费领取蓝图",x+166,y+155,19,cream,false,418);
  Text(made?(spear?"斜步刺  ·  旋身扫  ·  破势重刺":photon?"左直拳  ·  右勾拳  ·  转身重拳":wheel?"投掷  ·  回收  ·  弦月回旋":smithHammer?"重砸  ·  震荡击退  ·  雷霆判决":"剑意 "+Katana.intent+" / 15  ·  换装保留剑意"):
   $"矿石 {life.ore}/{plan.ore}  ·  琥珀 {life.amber}/{plan.amber}  ·  {plan.gold} 金",x+166,y+190,19,mint,false,415);
  Text(spear?"连点三段，扫中拉近敌人，1.45 秒内重刺追加 2 伤害。":photon?"连续轻点出拳，第三拳命中时击退附近小型敌人。":wheel?"轻点掷出月轮刃，去程和回程各能切割同一目标一次。":smithHammer?"双手重砸，中心伤害更高。潮湿敌人之间可传导雷电。":"轻点拔刀，命中得 1 剑意。长按 3 秒，摇杆瞄准月牙斩。",x+28,y+240,18,cream,false,555);
  Text(spear?"长按瞄准，松开冲锋三刺、旋扫，蓄满增强贯空终击。":photon?"长按聚能，摇杆瞄准，松开踏步打出光子爆拳。":wheel?"长按后松开释放弦月回旋。移动可改变回收路线。":smithHammer?"最多连接 8 个目标，连到 3 个触发雷霆判决。":"剑意满 15，点刹那或按 U，闪至最近敌人身边追斩。",x+28,y+273,18,cream,false,555);
  string swap=Katana.equipped==plan.id?"":plan.id;
  string action=made?"换上"+WeaponLabel(swap):known?"打造"+name+"  ·  "+plan.gold+" 金":"领取"+name+"蓝图";
  if(IaiOption(x+25,y+307,560,69,action,true)){
   if(made)EquipWeapon(swap);else ForgeWeapon(plan);
  }
  if(plan.id==IaiId&&IaiOption(x+25,y+395,335,68,"太刀特效  ·  "+(Katana.bareIai?"关闭":SoftIai?"减弱":"完整"))){
   if(Katana.bareIai){Katana.bareIai=false;Katana.softIai=false;}
   else if(SoftIai)Katana.bareIai=true;
   else Katana.softIai=true;
   Katana.customIaiFx=true;
   Persist();
  }
  if(plan.id!=IaiId&&IaiOption(x+25,y+395,335,68,spear?"长枪特效  ·  "+(Katana.bareSpear?"关闭":"开启"):"减少闪光与震动  ·  "+(Katana.reduceEffects?"开":"关"))){
   if(spear)Katana.bareSpear=!Katana.bareSpear;else Katana.reduceEffects=!Katana.reduceEffects;
   Persist();
  }
  if(IaiOption(x+375,y+395,210,68,"返回铁匠铺"))iaiSmithPage=false;
 }
 void ForgeWeapon(ForgePlan plan){
  if(location==null||location.id!="smith"||Katana.version!=1)return;
  bool hammer=plan.id==HammerId,wheel=plan.id==WheelId;
  bool spear=plan.id==SpearId,photon=plan.id==PhotonId;
  if(!spear&&!photon&&!hammer&&!wheel&&plan.id!=IaiId||OwnsWeapon(plan.id))return;
  string label=WeaponLabel(plan.id);
  if(!HasBlueprint(plan.id)){
   if(life.quarryClears<plan.clears){Talk("再通关旧采石场 "+(plan.clears-life.quarryClears)+" 次可领蓝图");return;}
   if(spear)Katana.spearBlueprint=true;else if(photon)Katana.photonBlueprint=true;else if(wheel)Katana.wheelBlueprint=true;else if(hammer)Katana.hammerBlueprint=true;else Katana.blueprint=true;
   Persist();Talk("已领取"+label+"蓝图");return;
  }
  if(life.ore<plan.ore||life.amber<plan.amber){Talk("材料不足 · 旧采石场可获得矿石和琥珀");return;}
  if(float.IsNaN(state.cash)||float.IsInfinity(state.cash)||!Spend(plan.gold))return;
  life.ore-=plan.ore;life.amber-=plan.amber;
  if(spear)Katana.spearOwned=true;else if(photon)Katana.photonOwned=true;else if(wheel)Katana.wheelOwned=true;else if(hammer)Katana.hammerOwned=true;else Katana.owned=true;
  Persist();Cue(11);Talk("已打造"+label+" · 可换上使用");
 }
 void EquipWeapon(string id){
  if(Katana.version!=1||id==Katana.equipped||id!=""&&!OwnsWeapon(id))return;
  if(UsingWheel&&WheelBusy){Talk("月轮刃接回后可换装");return;}
  if(!Ready||tideSkill.WaveActive||iaiMoonLive||freeze>0||hp<=0||FishingActive||carried!=null){
   Talk("请在收招或放下货物后换装");return;
  }
  ResetWeaponMotion();attackRequest=0;counterTime=0;stance=0;
  attackFinger=-1;touchHeld=false;
  Katana.equipped=id;
  RefreshWeaponVisual();Persist();Talk("已装备 "+EquippedName);
 }
}
