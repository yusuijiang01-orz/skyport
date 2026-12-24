using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public partial class Pass{
 #if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern void MioHit(int stage);
 #endif
 int swingId,fps,frameCount;
 float kick,safeJump,fpsTime;
 MaterialPropertyBlock tint;
 int flashId;
 void Meter(float dt){
  kick=MoveTowards(kick,0,dt*.5f);
  frameCount++;fpsTime+=Time.unscaledDeltaTime;
  if(fpsTime>=.7f){fps=RoundToInt(frameCount/fpsTime);fpsTime=0;frameCount=0;AdjustPixels();}
 }
 void Tint(Mob m,float amount){
  tint.SetFloat(flashId,amount);m.surface.SetPropertyBlock(tint);
 }
 Mob Enemies(float dt){
  Mob best=null;float score=100;
  var enemies=ActiveEnemies;
  for(int i=0;i<enemies.Length;i++){
   var m=enemies[i];
   if(m.kind!=0&&m.hp<=0&&m.death<=0)continue;
   if(m.down>0){
    m.down-=dt;
    if(m.down<=0){
     m.hp=3;m.cool=1;m.shove=V.zero;m.air=m.vy=m.stun=m.flash=0;
     m.obj.localScale=V.one;Tint(m,0);m.obj.gameObject.SetActive(true);
    }else continue;
   }
   if(m.flash>0){
    m.flash=Max(0,m.flash-dt);Tint(m,Clamp01((m.flash-.34f)*10));
   }
   if(m.death>0){
    m.death=Max(0,m.death-dt);
    float u=1-m.death/.68f;
    m.obj.position=m.anchor+m.shove*u+V.up*(3.65f*u*(1-u)-u*m.air);
    float size=1-SmoothStep(0,1,(u-.42f)/.52f);
    m.obj.localScale=new V(size*(1+.32f*Sin(u*PI)),size*(1-.39f*Sin(u*PI)),size);
    m.obj.Rotate(0,0,dt*290);
    if(m.death<=0){m.obj.gameObject.SetActive(false);m.down=15;}
    continue;
   }
   m.stun=Max(0,m.stun-dt);
   m.vy-=dt*13;
   m.air=Max(0,m.air+m.vy*dt);
   if(m.air<=0)m.vy=0;
   float bob=Sin(time*3+i*2);
   if(m.stun<=0)m.shove=V.MoveTowards(m.shove,V.zero,dt*.87f);
   if(m.kind!=0){
    V chase=hero.position-m.center;chase.y=0;
    if(chase.magnitude is >1.02f and <7.8f&&m.stun<=0)
     m.center=V.MoveTowards(m.center,hero.position-V.up*lift,dt*(m.kind==1?1.76f:.94f));
   }
   V q=m.center+new V(.36f*bob,0,Cos(time*1.9f+i)*.27f)+m.shove;
   m.obj.position=(m.kind==0?At(q.x,q.z):new V(q.x,0,q.z))+V.up*(.025f+(m.stun>0?m.air:.17f*Pow(Max(bob,0),3)));
   float squash=m.flash>0?.53f*Exp(-8*(.49f-m.flash))*Cos(29*(.49f-m.flash)):0;
   m.obj.localScale=V.Scale(m.baseScale,new V(1+squash*.68f,1-squash+(m.stun>0?0:.16f*bob),1+squash*.68f));
   V d=m.obj.position-hero.position;d.y=0;
   float dist=d.magnitude;
   if(dist>.01f)m.obj.rotation=Quaternion.LookRotation(d)*Quaternion.Euler(-squash*60,0,squash*27);
   if(page!=0||inspect)continue;
   float facing=V.Dot(hero.forward,d.normalized);
   float rank=dist-.48f*facing-(m.stun>0?.45f:0);
   if(dist<(act==Act.Combo?2.65f:1.95f)&&rank<score){score=rank;best=m;}
   if(dist<(m.kind==2?1.55f:1.13f)&&m.stun<=0&&!Down&&!Flying&&act!=Act.Roll&&immune<=0&&(m.cool-=dt)<0){
    m.cool=m.kind==2?2.15f:1.48f;Injure(m.kind==2||++hits%3==0);
   }
  }
  return best;
 }
 void Sweep(){
  bool sounded=false;
  foreach(var m in ActiveEnemies){
   if(m.hp<=0||m.down>0||m.last==swingId)continue;
   V d=m.obj.position-hero.position;
   if(Abs(d.y)>1.55f)continue;
   d.y=0;
   float range=impacts==3?2.34f:2.12f;
   if(d.sqrMagnitude>range*range||d.sqrMagnitude>.01f&&V.Dot(hero.forward,d.normalized)<(impacts==3?.35f:.09f))continue;
   m.last=swingId;
   #if UNITY_WEBGL && !UNITY_EDITOR
   if(!sounded){MioHit(m.hp==1?3:impacts);sounded=true;}
   #endif
   m.flash=.49f;m.cool=1.05f;
   m.stun=impacts==1?.46f:.83f;
   m.shove=V.ClampMagnitude(m.shove+d.normalized*.22f,.44f);
   m.vy=impacts==1?1.75f:4.95f;
   Tint(m,1);
   kick=impacts==3?.067f:.036f;freeze=impacts==3?.082f:.042f;
   if(--m.hp==0){
    m.death=.68f;m.anchor=m.obj.position;m.shove=d.normalized*.84f;
    if(m.kind!=0)continue;
    life.ore++;if(++life.kills%2==0)life.gear++;Reward();Talk("讨伐 +30 金 · 矿石 +1"+(life.kills%2==0?" · 装备 +1":""));
   }
  }
 }
 void DamageLabels(){
  foreach(var m in ActiveEnemies){
   if(m.flash<=0&&m.death<=0)continue;
   bool killed=m.death>0;
   float t=killed?1-m.death/.68f:1-m.flash/.49f;
   V a=cam.WorldToScreenPoint(m.obj.position+V.up*.35f);
   if(a.z<=0)continue;
   float x=MapTouch(a).x,y=MapTouch(a).y;
   Color c=killed?cream:mint;c.a=1-t*t;
   Text(killed?"击破":"-1",x-65,y-94-t*76,killed?34:31,c,true,130);
   for(int i=0;i<(killed?16:9);i++){
    float theta=i*2.4f,r=(27+118*t)*(1+.22f*Sin(i*5)),s=(killed?14:9)*(1-t);
    Box(new Rect(x+r*Cos(theta),y+r*Sin(theta)+46*t*t,s,s),i%2==0?c:new Color(1,1,.82f,c.a),s*.5f);
   }
  }
 }
}
