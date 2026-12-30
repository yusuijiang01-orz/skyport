using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Sound follows the player's movement, not the framerate of the WebGL page.
// 1xxx and above pack a sample slot (800 ms each) and linear percent gain.
// 1xx selects environment / score, 20x is the current dialogue/menu mix.
public partial class Pass {
 readonly System.Random soundDice=new System.Random(48157);
 readonly int[] previousTake=new int[65];
 float dangerTo,listenAt;
 Vector3 lastFoot;
 int soundRoom=-1,mixState=-1,lastAudioPage;
 bool footReady;
 void SoundMessage(int value){
#if UNITY_WEBGL && !UNITY_EDITOR
  PortSound(value);
#else
  playerAudio?.Message(value);
#endif
 }
 void SampleSound(int start,int count,int level){
  int choice=count==1?0:(previousTake[start]+1+soundDice.Next(count-1))%count;
  previousTake[start]=choice;
  SoundMessage(1000+(start+choice)*100+level);
 }
 void Cue(int n){
  if(checking||probe)return;
  switch(n){
   case 1:SampleSound(0,3,26);break;
   case 3:SampleSound(9,3,47);break;
   case 4:SampleSound(12,2,32);break;
   case 5:SampleSound(14,3,65);break;
   case 6:SampleSound(17,2,49);break;
   case 7:SampleSound(19,1,38);break;
   case 9:SampleSound(20,2,64);break;
   case 10:SampleSound(25,4,70);break;
   case 11:SampleSound(22,3,51);break;
   case 12:SampleSound(29,2,85);break;
   case 13:SampleSound(25,4,67);break;
   case 14:SampleSound(29,2,82);break;
   case 17:SampleSound(41,3,32);break;
   case 18:SampleSound(44,1,20);break;
  }
  if(!PrologueActive&&(n==10||n==11||n==12||n==13||n==14))dangerTo=Time.unscaledTime+7;
 }
 // Five separate air passes and five material contacts, plus a shield clang.
 void BladeSound(int cut,bool flying,bool contact){
  if(checking||probe)return;
  int slot=cut==0?64:(contact?59:54)+(flying?3:0)+cut-1;
  SampleSound(slot,1,contact?(cut==3?77:61):(cut==3?51:39));
  if(contact)dangerTo=Time.unscaledTime+7;
 }
 void ImpactSound(int stage)=>Cue(stage>=3?14:13);
 void AudioTick(){
  if(checking||probe||!hero||data==null)return;
  int panel=walletOpen?99:page;
  if(panel!=lastAudioPage){if(panel!=0)Cue(17);lastAudioPage=panel;}
  int mix=PrologueActive?2:panel!=0?1:0;
  if(mixState!=mix){mixState=mix;SoundMessage(200+mix);}
  var p=hero.position;
  bool deck=OnCauseway||(!CapitalExploring&&!InQuarry&&p.x>12&&Abs(p.z+31)<2.2f);
  bool land=!CapitalExploring&&!InQuarry&&!deck;
  bool grove=land&&p.z> -6;
  float now=Time.unscaledTime;
  if(now>=listenAt){
   listenAt=now+.18f;
   bool night=cycle>.292f&&cycle<.708f;
   bool shore=land&&p.x>6;
   int bed=InQuarry?3:Inside?6:deck||shore?1:night?4:grove?2:5;
   int score=InQuarry||night||grove||Inside?3:deck||shore?1:2;
   if(nativeTitle){bed=1;score=1;}
   else if(PrologueActive){
    bool interior=prologueStage==PrologueStage.Shop;
    bed=interior?6:1;score=interior?3:prologueStage==PrologueStage.Chase?4:1;
   }else if(InParkHouse){
    bed=6;score=5;
   }else{
    if((InQuarry||grove)&&ActiveEnemies!=null){
     foreach(var m in ActiveEnemies){
      if(m==null||m.hp<=0||m.down>0||!m.obj||!m.obj.gameObject.activeInHierarchy)continue;
      if((m.obj.position-p).sqrMagnitude<26f){dangerTo=now+6.5f;break;}
     }
    }
    if(!InQuarry&&!grove)dangerTo=0;
    if(now<dangerTo)score=4;
   }
   int scene=100+bed*10+score;
   if(soundRoom!=scene){soundRoom=scene;SoundMessage(scene);}
  }
 }
 // Bare soles use the same surface on landing as on the next stride.
 // Cue 5 remains a body impact for the prologue.
 void BarefootContact(Act gait){
  if(checking||probe||!hero)return;
  var p=hero.position;
  bool deck=OnCauseway||(!CapitalExploring&&!InQuarry&&p.x>12&&Abs(p.z+31)<2.2f);
  bool wood=deck||InParkHouse||Inside||(PrologueActive&&prologueStage==PrologueStage.Shop);
  bool grass=!CapitalExploring&&!InQuarry&&!wood&&p.z>-6;
  int level=gait switch {Act.Walk=>28,Act.Sprint=>41,Act.Land=>58,_=>36};
  if(wood)SampleSound(31,5,RoundToInt(level*.92f));
  else if(grass)SampleSound(36,5,RoundToInt(level*.89f));
  else SampleSound(3,6,level);
 }
 // Locomotion clips share the authored left/right stance windows used by
 // MineFootPlant. Trigger at the midpoint of their heel-contact ramp, not
 // a wall-clock metronome. The animation's actual sampled phase is the clock.
 internal static bool FootContactCrossed(float phaseBefore,float phaseAdvance,float contact){
  if(phaseAdvance<=0)return false;
  float distance=Repeat(contact-phaseBefore,1);
  return distance>0.00001f&&distance<=Min(phaseAdvance,.999f)+.00001f;
 }
 void FootstepAfterPose(float dt,float phaseBefore,float phaseAdvance){
  if(!hero)return;
  var p=hero.position;
  float move=Flat(p-lastFoot).sqrMagnitude;
  lastFoot=p;
  bool walking=footReady&&!checking&&!probe&&!nativeTitle&&!walletOpen&&page==0&&Moving&&!Flying&&
   dt>0&&move>.0000005f&&move<2.25f&&current.weight>=.5f;
  footReady=true;
  if(!walking)return;
  // Walk: 0..0.525, Run: .032.. .190, Sprint: 0.. .235.
  // The opposite foot repeats exactly half a normalized cycle later.
  float left=act==Act.Walk?.018f:act==Act.Run?.0445f:.0125f;
  bool l=FootContactCrossed(phaseBefore,phaseAdvance,left),
       r=FootContactCrossed(phaseBefore,phaseAdvance,left+.5f);
  if(!l&&!r)return;
  // A delayed frame can cross two contacts. Play at most one sound instead
  // of bunching delayed steps; the most recent actual contact takes priority.
  BarefootContact(act);
#if UNITY_EDITOR || SKYPORT_LOCAL_QA
  bool right=r&&(!l||Repeat(left+.5f-phaseBefore,1)>Repeat(left-phaseBefore,1));
  Debug.Log(System.FormattableString.Invariant($"FOOTSTEP_SYNC {act} {(right?"R":"L")} phase={current.t/current.length:F4} from={phaseBefore:F4} advance={phaseAdvance:F4} contact={(left+(right?.5f:0)):F4} move={Sqrt(move):F4} weight={current.weight:F3} time={Time.realtimeSinceStartup:F4}"));
#endif
 }

#if !UNITY_WEBGL || UNITY_EDITOR
 HarborPlayback playerAudio;
#endif
}
