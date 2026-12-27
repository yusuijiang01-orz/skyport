using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

// Local projected contact occlusion for the continuous cave only. The
// harbor's directional shadows and camera are unchanged.
public partial class Pass {
 const int MineContactGrid=7, MineContactEnemyLimit=3;
 sealed class MineContactPatch {
  public Transform root;
  public Mesh mesh;
  public MeshRenderer renderer;
  public float opacity;
  public readonly V[] vertices=new V[MineContactGrid*MineContactGrid];
  public readonly Color32[] colors=new Color32[MineContactGrid*MineContactGrid];
  public readonly bool[] valid=new bool[MineContactGrid*MineContactGrid];
  public readonly List<int> indices=new(6*(MineContactGrid-1)*(MineContactGrid-1));
  public void Hide(){renderer.enabled=false;opacity=0;}
 }
 MineContactPatch[] mineContacts;
 bool mineContactsVisible;
 void InitMineContacts(){
  if(mineContacts!=null)return;
  var shader=Resources.Load<Shader>("NaturalMine/ContactOcclusion");
  if(shader==null||!shader.isSupported)return;
  var material=new Material(shader);
  mineContacts=new MineContactPatch[3+MineContactEnemyLimit];
  var uv=new Vector2[MineContactGrid*MineContactGrid];
  for(int z=0;z<MineContactGrid;z++)for(int x=0;x<MineContactGrid;x++)
   uv[z*MineContactGrid+x]=new Vector2(x/(MineContactGrid-1f),z/(MineContactGrid-1f));
  for(int k=0;k<mineContacts.Length;k++){
   var patch=new MineContactPatch();
   patch.root=Node("Mine projected contact "+k,transform,V.zero);
   patch.mesh=new Mesh{name="Mine contact patch "+k};patch.mesh.MarkDynamic();
   patch.mesh.vertices=patch.vertices;patch.mesh.uv=uv;
   patch.root.gameObject.AddComponent<MeshFilter>().sharedMesh=patch.mesh;
   patch.renderer=patch.root.gameObject.AddComponent<MeshRenderer>();patch.renderer.sharedMaterial=material;
   patch.renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   patch.renderer.receiveShadows=false;
   patch.renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
   patch.renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   patch.Hide();mineContacts[k]=patch;
  }
 }
 bool MineContactPoint(V p,out float height){
  if(OnMineSpan(p.x-MineOrigin.x,p.z-MineOrigin.z)){height=MineGroundWorld(p);return true;}
  bool valid=naturalNav.TryHeight(p.x-MineOrigin.x,p.z-MineOrigin.z,out height);
  height+=MineOrigin.y;return valid;
 }
 void ClearMineContacts(){
  if(!mineContactsVisible||mineContacts==null)return;
  foreach(var patch in mineContacts)patch.Hide();
  mineContactsVisible=false;
 }
 void ProjectMineContact(MineContactPatch patch,V center,V direction,float rx,float rz,float alpha,float offset=.035f){
  if(alpha<=.012f||!MineContactPoint(center,out float baseY)){patch.Hide();return;}
  V origin=new V(center.x,baseY,center.z);
  V forward=Flat(direction).normalized;if(forward.sqrMagnitude<.01f)forward=V.forward;
  V right=V.Cross(V.up,forward);
  byte opacityByte=(byte)RoundToInt(Clamp01(alpha)*255);
  patch.root.position=origin;
  for(int z=0;z<MineContactGrid;z++)for(int x=0;x<MineContactGrid;x++){
   int i=z*MineContactGrid+x;
   V p=origin+right*((x/(MineContactGrid-1f)*2-1)*rx)+forward*((z/(MineContactGrid-1f)*2-1)*rz);
   bool valid=MineContactPoint(p,out float h)&&Abs(h-baseY)<.70f;
   patch.valid[i]=valid;
   patch.vertices[i]=new V(p.x-origin.x,valid?h-baseY+offset:0,p.z-origin.z);
   patch.colors[i]=new Color32(255,255,255,valid?opacityByte:(byte)0);
  }
  patch.indices.Clear();
  void Tri(int a,int b,int c){
   if(!patch.valid[a]||!patch.valid[b]||!patch.valid[c])return;
   float lo=Min(patch.vertices[a].y,Min(patch.vertices[b].y,patch.vertices[c].y));
   float hi=Max(patch.vertices[a].y,Max(patch.vertices[b].y,patch.vertices[c].y));
   if(hi-lo>.28f)return;
   patch.indices.Add(a);patch.indices.Add(b);patch.indices.Add(c);
  }
  for(int z=0;z<MineContactGrid-1;z++)for(int x=0;x<MineContactGrid-1;x++){
   int i=z*MineContactGrid+x;Tri(i,i+MineContactGrid,i+MineContactGrid+1);Tri(i,i+MineContactGrid+1,i+1);
  }
  patch.mesh.SetVertices(patch.vertices);patch.mesh.SetColors(patch.colors);patch.mesh.SetTriangles(patch.indices,0);patch.mesh.RecalculateBounds();
  patch.renderer.enabled=patch.indices.Count>0;patch.opacity=patch.renderer.enabled?alpha:0;
 }
 void BodyMineContact(MineContactPatch patch,V p,V direction,float rx,float rz,float alpha){
  if(!MineContactPoint(p,out float y)){patch.Hide();return;}
  float airborne=Max(0,p.y-y);
  float spread=1+.36f*Clamp01(airborne);
  ProjectMineContact(patch,p,direction,rx*spread,rz*spread,alpha*(1-.79f*Clamp01(airborne/1.4f)));
 }
 void FootMineContact(MineContactPatch patch,Transform foot){
  if(foot==null||!MineContactPoint(foot.position,out float y)){patch.Hide();return;}
  float h=Max(0,foot.position.y-y-.075f);
  V center=foot.position+Flat(hero.forward)*.075f;
  ProjectMineContact(patch,center,hero.forward,.19f,.29f,.68f*(1-Clamp01(h/.32f)),.047f);
 }
 void MineContactUpdate(){
  if(!ContinuousMine||!naturalMine){ClearMineContacts();return;}
  InitMineContacts();if(mineContacts==null)return;
  mineContactsVisible=true;
  BodyMineContact(mineContacts[0],hero.position,hero.forward,.65f,.77f,.51f);
  FootMineContact(mineContacts[1],galeFootL);FootMineContact(mineContacts[2],galeFootR);
  for(int i=0;i<MineContactEnemyLimit;i++){
   var patch=mineContacts[3+i];
   Mob mob=i<quarryEnemies.Length?quarryEnemies[i]:null;
   if(mob==null||mob.obj==null||!mob.obj.gameObject.activeInHierarchy||mob.hp<=0&&mob.death<=0||(mob.obj.position-hero.position).sqrMagnitude>400){patch.Hide();continue;}
   bool beast=mob.bossRig!=null&&mob.bossRig.beast, dwarf=mob.bossRig!=null&&!beast;
   float rx=beast?1.64f:dwarf?.84f:.72f,rz=beast?2.08f:dwarf?.90f:.86f;
   float alpha=.65f*(mob.hp>0?1:Clamp01(mob.death*4));
   BodyMineContact(patch,mob.obj.position,mob.obj.forward,rx,rz,alpha);
  }
 }
}
