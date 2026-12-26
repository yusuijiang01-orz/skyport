using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Original city architecture stays unchanged. NPCs and services belong to
// the full authored city and reuse the exact same wallet, inventory and menus
// as the starter harbor. No new persistent data or reward path.
public partial class Pass {
 sealed class CapitalPerson {
  public CapitalLifeRules.Post post;
  public float routeTime=-1;
  public Local actor;public CapitalImportedActor imported;
 }
 readonly List<CapitalPerson> capitalPeople=new();
 readonly List<Mesh> capitalLifeMeshes=new();
 List<(float x,float z)> capitalServiceGuide;
 int capitalGuideWaypoint;
 string capitalGuideName;
 float capitalGuideX,capitalGuideZ;
 Local MakeCapitalResident(CapitalLifeRules.Post post,Transform parent){
  if(post.Species==0)return MakeHarborResident(post.Look,parent);
  bool dwarf=post.Species==2;
  var f=new Form();Color skin=dwarf?Hex(0xbe9265):post.Look%2==0?Hex(0xe1bb93):Hex(0xa87956);
  Color hair=dwarf?Hex(0x8d5937):post.Look%2==0?Hex(0x43332c):Hex(0x73604b);
  Color coat=post.Look%3==0?pine:post.Look%3==1?redRoof:blueRoof;
  float neck=dwarf?1.05f:1.27f,head=neck+.23f,hip=dwarf?.48f:.66f;
  float width=dwarf?.31f:.25f;
  f.Loft(coat,(hip-.12f,width*.90f,.17f,0),(hip+.06f,width,.19f,0),(neck-.20f,width*.96f,.19f,0),(neck-.05f,.14f,.13f,0));
  f.Pipe(V.up*(neck-.06f),V.up*(neck+.10f),.09f,.10f,skin,8);
  f.Ball(V.up*head,new V(.215f,.255f,.19f),skin,12);
  f.Ball(new V(0,head+.14f,-.04f),new V(.222f,.17f,.194f),hair,12);
  f.Ball(new V(0,head-.018f,.183f),new V(.044f,.055f,.06f),skin,8);
  for(int s=-1;s<=1;s+=2){
   f.Ball(new V(s*.207f,head-.025f,-.005f),new V(.048f,.073f,.046f),skin,8);
   f.Ball(new V(s*.081f,head+.025f,.174f),new V(.027f,.030f,.018f),slate,8);
   V a=new V(s*width,neck-.22f,0),b=new V(s*(width+.11f),hip+.09f,.015f);
   f.Pipe(a,b,.102f,.073f,coat,8);f.Ball(b,new V(.075f,.095f,.064f),skin,8);
  }
  if(dwarf){
   f.Ball(new V(0,head-.12f,.135f),new V(.178f,.18f,.12f),hair,10);
   f.Pipe(new V(0,head-.12f,.17f),new V(0,head-.32f,.16f),.11f,.035f,hair,8);
   f.Block(new V(0,hip+.20f,.195f),new V(.36f,.46f,.055f),brown);
   if(post.Id=="smith"){f.Block(new V(.38f,hip+.12f,.13f),new V(.25f,.10f,.12f),slate);f.Pipe(new V(.38f,hip-.16f,.13f),new V(.38f,hip+.15f,.13f),.026f,.026f,brown,6);}
  }else{
   f.Block(new V(0,hip+.07f,.18f),new V(.09f,.075f,.036f),gold);
   if(post.Look%2==0)f.Pipe(V.up*(head+.19f),V.up*(head+.32f),.27f,.16f,coat,12);
  }
  f.Pipe(V.up*(hip+.07f),V.up*(hip+.13f),width*1.03f,width,brown,12);
  Transform t=f.Finish(post.Person,parent,toon);
  Transform Foot(float side){
   var boot=new Form();
   boot.Pipe(V.zero,V.down*(hip-.16f),.087f,.075f,slate,8);
   boot.Ball(new V(0,-hip+.10f,.065f),new V(.10f,.10f,.17f),beam,8);
   Transform leg=boot.Finish("Boot",t,toon);leg.localPosition=new V(side*.13f,hip,0);return leg;
  }
  return new Local{body=t,skin=t.GetComponent<Renderer>(),left=Foot(-1),right=Foot(1)};
 }
 void StartCapitalLife(){
  if(!capitalFullActive||capitalRoot==null||capitalPeople.Count>0)return;
  Transform root=Node("Capital residents and shopkeepers",capitalRoot,V.zero);
  int count=0,importedCount=0;
  foreach(var post in CapitalLifeRules.Posts){
   if(!CapitalLifeRules.SafePost(capitalGrid,post)||post.Service&&Place(post.Id)==null){Debug.LogWarning("CAPITAL_POPULATION_REJECT "+post.Person);continue;}
   Local actor;CapitalImportedActor imported=null;
   if(post.Species==1&&CapitalImportedActor.TryCreate(root,post.Look,out imported)){
    actor=new Local{body=imported.transform,skin=imported.FirstRenderer};importedCount++;
   }else{
    actor=MakeCapitalResident(post,root);
    // Never destroy imported shared asset meshes when leaving the city.
    foreach(var part in actor.body.GetComponentsInChildren<MeshFilter>(true))if(part.sharedMesh!=null)capitalLifeMeshes.Add(part.sharedMesh);
   }
   actor.body.name=post.Person;
   capitalPeople.Add(new CapitalPerson{post=post,actor=actor,imported=imported});count++;
  }
  Debug.Log("CAPITAL_POPULATION_READY "+count+" / "+CapitalLifeRules.Posts.Length+" residents, shared harbor commerce");
  Debug.Log("CAPITAL_IMPORTED_RESIDENTS_READY "+importedCount);
 }
 void ReleaseCapitalLife(){
  foreach(var p in capitalPeople){if(p.imported!=null)p.imported.Release();if(p.actor.body!=null)p.actor.body.gameObject.SetActive(false);}
  foreach(var mesh in capitalLifeMeshes)if(mesh!=null)Destroy(mesh);
  capitalLifeMeshes.Clear();capitalPeople.Clear();capitalServiceGuide=null;capitalGuideName=null;
 }
 void CapitalLifeTick(){
  if(!CapitalExploring||capitalGrid==null||capitalPeople.Count==0)return;
  V heroLocal=hero.position-CapitalOrigin;
  for(int i=0;i<capitalPeople.Count;i++){
   var c=capitalPeople[i];var p=c.post;var a=c.actor;
   float dx=p.ToX-p.X,dz=p.ToZ-p.Z,length=Sqrt(dx*dx+dz*dz);
   // Freeze and resume at the same point on the authored walkable segment.
   if(c.routeTime<0)c.routeTime=time*1.12f+i*2.27f;
   bool waiting=ReliefWaiting(p);
   if(!waiting)c.routeTime+=Time.deltaTime*1.12f;
   float d=Repeat(c.routeTime,Max(1,length*2+2.2f));
   float progress=p.Stationary?0:Clamp01((PingPong(d, length+1.1f)-.55f)/Max(.1f,length));
   float x=Lerp(p.X,p.ToX,progress),z=Lerp(p.Z,p.ToZ,progress);
   bool valid=capitalGrid.TryHeight(x,z,out float h);
   bool close=valid&&Flat(heroLocal-new V(x,0,z)).sqrMagnitude<40*40&&Abs(heroLocal.y-h)<8;
   if(a.body.gameObject.activeSelf!=close)a.body.gameObject.SetActive(close);
   if(!close)continue;
   float step=waiting||p.Stationary||progress<=0||progress>=1?0:Sin((time+i*.78f)*8);
   a.body.position=CapitalOrigin+new V(x,h+.015f+(c.imported==null?.02f*(1-Abs(step)):0),z);
   V facing=p.Stationary?V.back:new V(dx,0,dz)*(d<length+1.1f?1:-1);
   if(facing.sqrMagnitude<.1f)facing=V.back;
   a.body.rotation=Quaternion.Slerp(a.body.rotation,Quaternion.LookRotation(facing)*Quaternion.Euler(0,0,c.imported==null?step*3:0),.2f);
   if(c.imported!=null)c.imported.SetMotion(!waiting&&!p.Stationary&&progress>0&&progress<1,Time.deltaTime);
   else{a.left.localRotation=Quaternion.Euler(step*27,0,0);a.right.localRotation=Quaternion.Euler(-step*27,0,0);}
  }
 }
 CapitalPerson NearbyCapitalPerson(){
  CapitalPerson best=null;float distance=float.PositiveInfinity;V current=hero.position;
  foreach(var p in capitalPeople){
   V q=p.actor.body.position;
   if(!p.actor.body.gameObject.activeSelf||!CapitalLifeRules.Near(current.x,current.z,current.y,q.x,q.z,q.y))continue;
   float d=Flat(q-current).sqrMagnitude;
   if(best==null||p.post.Service&&!best.post.Service||p.post.Service==best.post.Service&&d<distance){best=p;distance=d;}
  }
  return best;
 }
 void CapitalGuideTo(string name,float x,float z){
  if(!CapitalExploring)return;
  if(!capitalFullActive){page=0;Talk("请返回白帆码头办理");return;}
  V local=hero.position-CapitalOrigin;
  capitalServiceGuide=CapitalLifeRules.FindGuide(capitalGrid,local.x,local.z,x,z);
  if(capitalServiceGuide==null){capitalGuideName=null;Talk("暂未找到可通行路线，请沿大道再试");return;}
  capitalGuideWaypoint=0;capitalGuideName=name;capitalGuideX=x;capitalGuideZ=z;page=0;Talk("沿指引前往 "+name);
 }
 bool CapitalGuideVenue(Venue venue){
  if(!CapitalExploring)return false;
  if(venue==null)return true;
  if(venue.id=="mine"){CapitalGuideTo("矿区入口",CapitalMineDoor.x,CapitalMineDoor.z);return true;}
  foreach(var p in capitalPeople)if(p.post.Id==venue.id){CapitalGuideTo(p.post.Name,p.post.X,p.post.Z);return true;}
  page=0;Talk("这项服务仍在白帆港，请从城门或传送门返回");return true;
 }
 void CapitalServiceGuideHUD(){
  if(!capitalFullActive||capitalPeople.Count==0)return;
  float w=W,h=Ht;V local=hero.position-CapitalOrigin;
  if(Btn(w-172,79,146,43,capitalGuideName==null?"王城导览":"取消指引",capitalGuideName!=null)){
   if(capitalGuideName==null){page=12;return;}
   else{capitalGuideName=null;capitalServiceGuide=null;}
  }
  if(capitalGuideName==null||capitalServiceGuide==null)return;
  while(capitalGuideWaypoint<capitalServiceGuide.Count){
   var point=capitalServiceGuide[capitalGuideWaypoint];
   if(Flat(new V(point.x,0,point.z)-local).sqrMagnitude>2.25f)break;
   capitalGuideWaypoint++;
  }
  float dist=Flat(new V(capitalGuideX,0,capitalGuideZ)-local).magnitude;
  if(dist<2.5f){capitalGuideName=null;capitalServiceGuide=null;return;}
  if(capitalGuideWaypoint>=capitalServiceGuide.Count){capitalGuideName=null;capitalServiceGuide=null;return;}
  var next=capitalServiceGuide[capitalGuideWaypoint];V delta=Quaternion.Inverse(View)*Flat(new V(next.x,0,next.z)-local);
  float angle=Atan2(delta.x,delta.z)*Rad2Deg;
  var old=GUI.matrix;var center=new Vector2(w/2,105);
  GUI.matrix=old*Matrix4x4.TRS(new V(center.x,center.y,0),Quaternion.Euler(0,0,angle),V.one);
  Box(new Rect(-4,-26,8,16),gold,3);GUI.matrix=old;
  Text(capitalGuideName+"  "+RoundToInt(dist)+" m",w/2-185,132,17,gold,true,370);
 }
 bool CapitalDestination(float x,float y,float w,string name,float gx,float gz){
  var box=new Rect(x,y,w,64);Box(box,w>500?Hex(0x105459):enamel,13);
  Box(box,w>500?brass:new Color(.43f,.7f,.73f,.45f),13,1.8f);
  AtlasGem(x+25,y+32,7,w>500?cream:mint);
  Text(name,x+48,y+32,23,cream,false,w-148);
  V local=hero.position-CapitalOrigin;
  Text(RoundToInt(Flat(new V(gx,0,gz)-local).magnitude)+" m",x+w-90,y+32,18,reliefMuted,true,78);
  if(!GUI.Button(box,"",GUIStyle.none))return false;
  Cue(1);return true;
 }
 void CapitalGuideMenu(){
  float x=(W-1044)/2,y=(Ht-638)/2;
  Box(new Rect(0,0,W,Ht),new Color(.015f,.03f,.05f,.52f),0);
  AtlasGuide(x,y,"王城导览");
  Text("选择地点，沿指引前往",x+35,y+96,24,reliefMuted,false,930);
  if(Btn(x+963,y+14,58,50,"×")){page=0;return;}
  V local=hero.position-CapitalOrigin;
  V back=Flat(CapitalArrival-local).sqrMagnitude<Flat(CapitalPortalFront-local).sqrMagnitude?CapitalArrival:CapitalPortalFront;
  if(CapitalDestination(x+35,y+132,974,"矿区入口",CapitalMineDoor.x,CapitalMineDoor.z)){CapitalGuideTo("矿区入口",CapitalMineDoor.x,CapitalMineDoor.z);return;}
  if(CapitalDestination(x+35,y+206,480,"商贸街",-71,5.5f)){CapitalGuideTo("王城商贸街",-71,5.5f);return;}
  if(CapitalDestination(x+529,y+206,480,"返回白帆码头",back.x,back.z)){if(CapitalNear(back,6)){page=0;LeaveCapital();}else CapitalGuideTo("返回白帆码头",back.x,back.z);return;}
  Text(CommissionAvailable?"商铺 · 矿业委托可找铁匠":"商铺",x+35,y+307,21,reliefMuted,false,974);
  int i=0;
  foreach(var person in capitalPeople){
   var p=person.post;if(!p.Service)continue;
   float u=x+35+(i%2)*494,v=y+334+(i/2)*74;i++;
   string label=p.Name.Replace(" · 王城店","");
   if(CapitalDestination(u,v,480,label,p.X,p.Z)){CapitalGuideTo(p.Name,p.X,p.Z);return;}
  }
 }
 void CapitalNearbyInteraction(){
  var found=NearbyCapitalPerson();if(found==null)return;
  var p=found.post;float w=W,h=Ht;
  Text(p.Person+(p.Service?" · "+p.Name:""),w/2-200,h-221,20,cream,true,400);
  if(!Btn(w/2-145,h-208,290,56,p.Service?"进入 "+p.Name:"交谈",true))return;
  if(found.imported!=null)found.imported.Speak();
  if(p.Service){
   var venue=Place(p.Id);if(venue==null)return;
   location=venue;page=5;ProgressionEvidence("open-capital-"+p.Id);return;
  }
  Talk(ReliefWaiting(p)?"矿灾断了能源供应，等矿石运到、街灯亮了我再出发。":p.Line);
 }
}
