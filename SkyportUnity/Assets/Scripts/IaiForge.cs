using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;

public partial class Pass {
 [Serializable] public sealed class IaiEquipment {
  public int version;
  public bool blueprint,owned,reduceEffects;
  public string equipped;
  public int intent;
  public void Restore(){
   if(version==0)version=1;
   if(version!=1)return;
   blueprint|=owned;
   if(!owned||equipped!=IaiId)equipped="";
   intent=owned?Clamp(intent,0,IntentMax):0;
  }
 }
 const string IaiId="WPN017",IaiLabel="居合太刀";
 const int IntentMax=15,IaiOre=6,IaiAmber=1,IaiGold=48;
 IaiEquipment Katana=>life.iai;
 bool HasIai=>Katana.version==1&&Katana.owned;
 bool UsingIai=>HasIai&&Katana.equipped==IaiId;
 bool QuietIai=>UsingIai&&Katana.reduceEffects;
 string EquippedName=>UsingIai?IaiLabel:WeaponProgression.Name(life.weaponRank);
 Texture2D iaiIcon;
 bool iaiSmithPage;
 // The body font includes the weapon glyphs on mobile and WebGL.
 bool IaiOption(float x,float y,float w,float h,string label,bool on=false){
  var rect=new Rect(x,y,w,h);
  TabSurface(rect,label,on,18,true);
  if(!GUI.Button(rect,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void IaiSmith(float x,float y){
  if(!iaiIcon)iaiIcon=Resources.Load<Texture2D>(IaiId);
  GUI.DrawTexture(new Rect(x+29,y+99,112,112),iaiIcon,ScaleMode.ScaleToFit);
  Text("居合太刀  ·  WPN017",x+166,y+117,21,gold,false,406);
  Text(HasIai?"已打造  ·  当前装备 "+EquippedName:Katana.blueprint?"已持有蓝图":"通关旧采石场后可免费领取蓝图",x+166,y+155,19,cream,false,410);
  Text(HasIai?"剑意 "+Katana.intent+" / 15  ·  换装保留剑意":
   $"矿石 {life.ore}/{IaiOre}  ·  琥珀 {life.amber}/{IaiAmber}  ·  {IaiGold} 金",x+166,y+190,19,mint,false,415);
  Text("轻点拔刀，命中得 1 剑意。长按 3 秒，摇杆瞄准月牙斩。",x+28,y+240,18,cream,false,555);
  Text("剑意满 15，点刹那或按 U。可在随身物品中换剑。",x+28,y+273,18,cream,false,555);
  string action=HasIai?"换上"+(UsingIai?WeaponProgression.Name(life.weaponRank):IaiLabel):
   Katana.blueprint?"打造居合太刀  ·  "+IaiGold+" 金":"领取居合太刀蓝图";
  if(IaiOption(x+25,y+307,560,69,action,true)){
   if(HasIai)SwitchIai();
   else ForgeIai();
  }
  if(IaiOption(x+25,y+395,335,68,"减少闪光与震动  ·  "+(Katana.reduceEffects?"开":"关"))){
   Katana.reduceEffects=!Katana.reduceEffects;Persist();
  }
  if(IaiOption(x+375,y+395,210,68,"返回铁匠铺"))iaiSmithPage=false;
 }
 void ForgeIai(){
  if(location==null||location.id!="smith"||Katana.version!=1||HasIai)return;
  if(!Katana.blueprint){
   if(life.quarryClears<1){Talk("先通关旧采石场，再来领取蓝图");return;}
   Katana.blueprint=true;Persist();Talk("已领取居合太刀蓝图");return;
  }
  if(life.ore<IaiOre||life.amber<IaiAmber){Talk("材料不足 · 旧采石场可获得矿石和琥珀");return;}
  if(float.IsNaN(state.cash)||float.IsInfinity(state.cash)||!Spend(IaiGold))return;
  life.ore-=IaiOre;life.amber-=IaiAmber;
  Katana.owned=true;Persist();Cue(11);Talk("已打造居合太刀 · 可换上使用");
 }
 void SwitchIai(){
  if(!HasIai)return;
  if(!Ready||tideSkill.WaveActive||iaiMoonLive||freeze>0||hp<=0||FishingActive||carried!=null){
   Talk("请在收招或放下货物后换装");return;
  }
  bool equip=!UsingIai;
  ResetIai();attackRequest=0;counterTime=0;stance=0;
  Katana.equipped=equip?IaiId:"";
  RefreshWeaponVisual();Persist();Talk("已装备 "+EquippedName);
 }
}
