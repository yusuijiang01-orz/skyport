using UnityEngine;
using static UnityEngine.Mathf;

public partial class Pass {
 bool IaiControls=>UsingIai&&page==0&&!inspect&&!WorkingHere&&!FishingActive&&!AtFishingSpot&&
  !bucketMenu&&(InQuarry||!Safe&&!CapitalExploring);
 Rect IaiButton=>MineFocused||Handheld?new Rect(W-193,Ht-478,162,68):new Rect(W-306,Ht-132,164,56);
 void IaiMeter(){
  if(!IaiControls)return;
  Rect r=IaiButton;
  bool full=Katana.intent==IntentMax;
  float charge=IaiCharge;
  string label=full&&time<iaiNoTargetUntil?"无可达目标":charge>0?"月牙斩  "+(3-current.t).ToString("0.0"):
   full?(Handheld?"刹那  15/15":"U  刹那  15/15"):"剑意  "+Katana.intent+"/15";
  Box(r,full?enamel:night,10);
  Box(r,full?brass:new Color(.41f,.77f,.94f,.56f),10,1.7f);
  Text(label,r.x,r.center.y-4,19,full?cream:mint,true,r.width);
  float width=(r.width-26)*(charge>0?charge:Katana.intent/(float)IntentMax);
  if(width>0)Box(new Rect(r.x+13,r.yMax-12,width,4),charge>0?Color.white:full?brass:mint,2);
  if(full&&GUI.Button(r,"",GUIStyle.none)&&Time.unscaledTime>=touchUntil)RequestFlash();
 }
 void IaiPointer(){
  if(!PressAndHoldWeapon)return;
  if(!Input.GetMouseButton(0)||page!=0||inspect||Input.touchCount>0)iaiMouse=false;
  if(page!=0||inspect||WorkingHere||AtFishingSpot||bucketMenu)return;
  if(Input.GetKeyDown(KeyCode.U)&&IaiControls)RequestFlash();
  if(!Input.GetMouseButtonDown(0)||Time.unscaledTime<touchUntil||Input.touchCount>0)return;
  Vector2 p=MapTouch(Input.mousePosition);
  bool attack=MineFocused?MineLayout.Attack.Contains(p.x,p.y):
   Handheld?Vector2.Distance(p,new Vector2(W,Ht)-attackPos)<=92:
    new Rect(W-308,Ht-59,92,38).Contains(p);
  if(attack){iaiMouse=true;FlashTouch(TouchAttack);Strike();}
 }
 void CancelIaiHold(){
  if(UsingSpear){CancelSpearHold();return;}
  if(UsingPhoton){CancelPhotonHold();return;}
  if(UsingWheel){CancelWheelWindup();return;}
  if(!PressAndHoldWeapon)return;
  attackRequest=0;iaiQueuedHold=false;
  if(act==Act.Iai&&iaiMove==IaiMove.Moon&&current.t<IaiFull)Play(Act.Idle,.075f);
 }
}
