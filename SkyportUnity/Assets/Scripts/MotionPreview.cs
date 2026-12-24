using UnityEngine;
using System.IO;
using System.Collections;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class Pass{
 IEnumerator Shots(){
  Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
  string folder=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../Motion/Frames"));
  Directory.CreateDirectory(folder);
  hidden=true;
  foreach(var m in mobs)m.obj.gameObject.SetActive(false);
  var rt=RenderTexture.GetTemporary(1152,648,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,4);
  var pic=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
  hero.position=At(.36f,3);hero.forward=V.back;
  for(int tick=0;tick<1120;tick++){
   float n=tick*.5f;
   Vector2 axis=Vector2.zero;
   if(n>=51&&n<108)axis=Vector2.up*.43f;
   if(n>=108&&n<174)axis=Vector2.up;
   if(n==127)jumpRequest=.2f;
   if(n==180)rollRequest=.2f;
   if(n==214){hero.position=At(.12f,4);hero.forward=new V(.85f,0,-.53f);}
   if(n==228||n==234||n==247)Strike();
   if(n==312)Injure(false);
   if(n==343)Injure(true);
   if(n==450){
    AssertSequence();
    hero.position=At(.28f,3.22f);hero.forward=V.forward;
    time=0;hp=100;
    foreach(var m in mobs)m.obj.gameObject.SetActive(true);
   }
   time+=1/60f;Tick(1/60f,axis,false,n>=450);
   var p=hero.position-V.up*lift;
   float pan=SmoothStep(0,1,(n-44)/30f);
   V view=n<214?V.Lerp(new V(.25f,1.44f,-SmoothStep(1.62f,2.9f,n/50f)),new V(2.41f,2.06f,-2.36f),pan):new V(.48f,1.76f,-3.04f);
   if(n>=124&&n<214)view.x=Lerp(view.x,.86f,SmoothStep(0,1,(n-124)/47f));
   cam.transform.position=p+view+V.up*(lift*.36f);
   cam.transform.LookAt(p+V.up*((n<51?SmoothStep(1.27f,.87f,n/50f):.87f)+lift*.55f)+V.right*(n>=214?.21f:0));
   if(n>=450){
    cam.transform.position=p+new V(2.8f,1.85f,-1.78f);
    cam.transform.LookAt(p+V.forward*.55f+V.up*.83f);
   }
   yield return null;
   cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   pic.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pic.Apply();
   RenderTexture.active=null;cam.targetTexture=null;
   File.WriteAllBytes(System.IO.Path.Combine(folder,tick.ToString("D4")+".jpg"),pic.EncodeToJPG(93));
   if(n%15==0)Debug.Log($"Motion {n}: {act} {current.t} {hero.position}");
  }
  RenderTexture.ReleaseTemporary(rt);Destroy(pic);
  if(state.count==0){Debug.LogError("QA failed live target");Application.Quit(1);yield break;}
  Debug.Log("PASS live target");
  foreach(var m in mobs){m.down=0;m.hp=3;m.cool=1;}
  Play(Act.Idle,0);
  foreach(var m in mobs)m.obj.gameObject.SetActive(true);
  try{CheckLoop();}catch(System.Exception ex){Debug.LogException(ex);Application.Quit(1);yield break;}
  Application.Quit();
 }
 void AssertSequence(){
  if(!(Ready&&hp==86&&impacts==3))throw new System.Exception("QA failed combo, hurt and knockdown recovery");
  Debug.Log("PASS combo, hurt and knockdown recovery");
 }
 void CheckLoop(){
  void Check(bool ok,string title){if(!ok)throw new System.Exception("QA failed "+title);Debug.Log("PASS "+title);}
  void Steps(int n,bool enemy=false){for(int i=0;i<n;i++){time+=1/60f;Tick(1/60f,Vector2.zero,false,enemy);}}

  Strike();Steps(32);Check(act==Act.Recover1&&impacts==1,"single sword");
  Steps(60);Strike();Steps(10);Strike();
  for(int i=0;i<60&&act==Act.Combo;i++)Steps(1);
  Check(act==Act.Recover2&&impacts==2,"double sword");
  Steps(60);Strike();Steps(10);rollRequest=.15f;Steps(1);Check(act==Act.Roll,"roll cancel");Steps(60);
  jumpRequest=.15f;Steps(25);Check(Flying&&lift>1,"jump apex");
  Steps(80);Check(Ready&&lift==0,"land");
  hp=1;Injure(false);Steps(60);Check(act==Act.Fall&&hp==0,"defeat");
  Steps(210);Check(Ready&&hp==100,"respawn");
  state=new Save();EnsureBoard();for(int i=0;i<3;i++)prices[i]=state.board.price[i];
  time=0;signal=-1;hero.position=At(.55f,3.7f);hero.forward=V.forward;page=0;contract=0;
  Submit(1,state.cash,0);Check(state.positions.Count==0,"zero gold");
  Steps(130,true);Check(state.count==1&&state.cash==30,"slime reward");
  spotMode=false;leverage=5;Submit(1,state.cash,0);Check(state.positions.Count==0,"bank lock");
  Reward();Submit(1,state.cash,0);
  TriggerNews(state.asset,1,.30f);
  for(int i=0;i<450;i++)Advance(TickStep);
  for(int i=0;i<3;i++)prices[i]=state.board.price[i];
  Reduce(state.positions[0],1);
  Check(state.cash>=120&&state.positions.Count==0,"trading profit");
  Purchase(1);Check(state.boat,"airship bought");
  Submit(-1,state.cash*.5f,0);
  TriggerNews(state.asset,1,.30f);
  for(int i=0;i<600&&state.positions.Count!=0;i++){
   Advance(TickStep);
   if(state.positions.Count!=0)MatchOrders();
  }
  Check(state.ruins==1&&state.boat&&state.cash>0&&state.count==2,"isolated liquidation");
  Steps(60);
  for(int i=0;i<530;i++)Tick(.016f,Vector2.up,false,false);
  Check(hero.position.z>37,"walk to port");
 }
}

