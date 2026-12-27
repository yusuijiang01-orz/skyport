#if UNITY_EDITOR || (UNITY_WEBGL && SKYPORT_LOCAL_QA)
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass {
 Mob qaDwarfMotion;
 V qaDwarfLoad,qaDwarfAim;
 int qaDwarfAttack,qaDwarfMode;
 void DwarfMotionFixture(int attack){
  if(InQuarry)ExitQuarry("Controlled native dwarf fixture");
  if(CapitalExploring)LeaveCapital();
  life.quarryReady=0;trial=0;hp=100;immune=0;hurt=0;freeze=0;lift=0;velocity=V.zero;orbit=0;Halt();
  EnterQuarry();veinBroken=true;LoadQuarryRoom(2);
  PreviewAssert(naturalMine&&quarryEnemies.Length==3&&quarryEnemies[2].bossRig!=null,"native dwarf missing");
  foreach(var e in quarryEnemies){e.cool=99;e.stun=9;}
  qaDwarfMotion=quarryEnemies[2];qaDwarfAttack=attack;qaDwarfMode=DwarfVisualMode(attack,0);
  hero.SetPositionAndRotation(NaturalEncounterPoint(qaDwarfMotion.center+V.back*1.30f),Quaternion.identity);
  Play(Act.Guard,0);Sample(0,1);
  DwarfBegin(qaDwarfMotion,attack,0);qaDwarfAim=qaDwarfMotion.aim;
 }
 void DwarfMotionCamera(){
  Follow();var m=qaDwarfMotion;
  cam.transform.position=m.obj.position-m.obj.forward*3.75f+m.obj.right*.75f+V.up*2.12f;
  PreviewAssert(MineContactPoint(cam.transform.position,out _),"controlled camera outside the cave floor");
  cam.transform.LookAt(m.obj.position+V.up*1.35f);fade=0;
 }
 void PreviewDwarfMotion(string scenario){
  var parts=scenario.Split('-');
  int attack=parts[2]=="shield"?1:parts[2]=="slam"?2:0;
  string phase=parts[3];
  if(phase=="load"){
   DwarfMotionFixture(attack);DwarfThreat(qaDwarfMotion,qaDwarfMotion.dwarfDuration*.60f);
   qaDwarfLoad=qaDwarfMotion.bossRig.root.InverseTransformPoint(DwarfWeaponPoint(qaDwarfMotion.bossRig,qaDwarfMode));
   PreviewAssert(hp==100&&qaDwarfMotion.windup>0&&!dwarfResolved&&V.Distance(qaDwarfMotion.aim,qaDwarfAim)<.01f,"dwarf windup damaged or moved locked target");
   Debug.Log("DWARF_MOTION_LOAD mode="+qaDwarfMode+" point="+qaDwarfLoad+" hp="+hp);
   DwarfMotionCamera();
   if(qaDwarfMode==2){var screen=cam.WorldToViewportPoint(DwarfWeaponPoint(qaDwarfMotion.bossRig,qaDwarfMode));PreviewAssert(screen.z>0&&screen.y>.12f&&screen.y<.88f,"raised hammer not fully framed "+screen);}
   return;
  }
  if(phase=="chain"){
   DwarfMotionFixture(1);
   hero.position=NaturalEncounterPoint(qaDwarfMotion.center+V.back*4.2f);
   PreviewAssert(Flat(hero.position-qaDwarfMotion.center).magnitude>3.7f,"chain miss control location");
   for(int i=0;i<3;i++){
    PreviewAssert(qaDwarfMotion.dwarfAttack==1&&qaDwarfMotion.dwarfChain==i&&qaDwarfMotion.windup>0,"actual chained warning missing "+i);
    DwarfThreat(qaDwarfMotion,qaDwarfMotion.windup+.001f);
    PreviewAssert(dwarfVisualMode==i&&dwarfResolved&&hp==100,"chained visual mode or missed strike changed HP "+i);
    if(i<2)DwarfThreat(qaDwarfMotion,.181f);
   }
   PreviewAssert(qaDwarfMotion.dwarfAttack==-1&&qaDwarfMotion.recovery>0,"chain final recovery absent");
   Debug.Log("DWARF_MOTION_CHAIN_PASS 0->1->2 missed hp="+hp);DwarfMotionCamera();return;
  }
  if(phase=="video"){
   if(parts[4]=="setup"){DwarfMotionFixture(attack);DwarfMotionCamera();return;}
   bool prior=dwarfResolved;DwarfThreat(qaDwarfMotion,.04f);
   if(!prior&&dwarfResolved){PreviewAssert(hp==100-MineBossMotion.DwarfDamage(attack,0),"video contact damage");Debug.Log("DWARF_MOTION_VIDEO_CONTACT mode="+qaDwarfMode+" hp="+hp);}
   DwarfMotionCamera();return;
  }
  if(phase=="contact"){
   PreviewAssert(qaDwarfAttack==attack&&qaDwarfMotion.windup>0,"dwarf load fixture missing");
   for(int i=0;i<80&&qaDwarfMotion.windup>0;i++)DwarfThreat(qaDwarfMotion,Min(.025f,qaDwarfMotion.windup+.001f));
   V point=qaDwarfMotion.bossRig.root.InverseTransformPoint(DwarfWeaponPoint(qaDwarfMotion.bossRig,qaDwarfMode));
   PreviewAssert(dwarfResolved&&dwarfSpectacle!=null&&dwarfSpectacle.renderer.enabled&&dwarfSpectacle.VertexCount>50&&
     hp==100-MineBossMotion.DwarfDamage(attack,0)&&V.Distance(qaDwarfAim,qaDwarfMotion.aim)<.01f,"dwarf actual resolved strike/damage/FX mismatch");
   if(qaDwarfMode==0)PreviewAssert(point.z<-.55f&&point.z<qaDwarfLoad.z-.12f,"shield did not thrust forward load="+qaDwarfLoad+" hit="+point);
   if(qaDwarfMode==1)PreviewAssert(qaDwarfLoad.x<-.85f&&point.x>qaDwarfLoad.x+.70f&&point.z<-.40f,"hammer sweep did not cross torso load="+qaDwarfLoad+" hit="+point);
   if(qaDwarfMode==2)PreviewAssert(qaDwarfLoad.y>1.85f&&point.y<.40f&&point.z<-.50f,"hammer did not lift and strike floor load="+qaDwarfLoad+" hit="+point);
   Debug.Log("DWARF_MOTION_CONTACT mode="+qaDwarfMode+" load="+qaDwarfLoad+" point="+point+" hp="+hp+" vertices="+dwarfSpectacle.VertexCount);
   DwarfMotionCamera();return;
  }
  if(phase=="recover"){
   int before=hp;DwarfThreat(qaDwarfMotion,.085f);
   PreviewAssert(hp==before&&dwarfResolved&&dwarfVisualAge>.08f,"dwarf recovery repeated damage or vanished");
   Debug.Log("DWARF_MOTION_RECOVERY mode="+qaDwarfMode+" hp="+hp+" u="+dwarfVisualAge/dwarfVisualDuration);
   DwarfMotionCamera();return;
  }
 }
}
#endif
