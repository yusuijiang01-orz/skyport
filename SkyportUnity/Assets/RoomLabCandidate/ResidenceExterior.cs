using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static Form;

public partial class Pass {
 // The room mesh was authored under separate interior lamps. Keep its exact
 // door/window cutouts and re-surface only the outside-facing triangles with
 // the same scanned world-space village materials as the adjacent houses.
 void BuildResidenceExterior(){
  var facade=new Form();int[] coats=new int[4];float[] areas=new float[4];
  var plaster=Hex(0xffe3bc);var stone=Hex(0xa78972);var oak=Hex(0x693d28);var darkOak=Hex(0x442729);
  foreach(var filter in roomLabObject.GetComponentsInChildren<MeshFilter>(true)){
   var renderer=filter.GetComponent<MeshRenderer>();var mesh=filter.sharedMesh;
   if(!renderer||!renderer.enabled||!mesh||!mesh.isReadable)continue;
   string name=filter.gameObject.name;
   Color color;
   if(name=="Distressed lime plaster")color=plaster;
   else if(name=="Seaworn sandstone masonry")color=stone;
   else if(name=="Dark structural timber")color=darkOak;
   else if(name=="Fine grained old oak")color=oak;
   else continue;
   var v=mesh.vertices;var n=mesh.normals;var ids=mesh.triangles;
   if(n.Length!=v.Length)continue;
   for(int i=0;i+2<ids.Length;i+=3){
    int a=ids[i],b=ids[i+1],c=ids[i+2];V q=(v[a]+v[b]+v[c])/3f,normal=(n[a]+n[b]+n[c])/3f;
    V outward=V.zero;int side=-1;
    if(q.x< -2.99f&&normal.x< -.55f){outward=V.left;side=0;}
    else if(q.x>2.99f&&normal.x>.55f){outward=V.right;side=1;}
    else if(q.z< -2.45f&&normal.z< -.55f){outward=V.back;side=2;}
    else if(q.z>2.45f&&normal.z>.55f){outward=V.forward;side=3;}
    if(side<0)continue;
    // The old mesh is preserved for indoor lighting. The 6mm exterior
    // coating follows its triangles exactly, including genuine apertures.
    V offset=outward*.006f;
    int va=facade.Add(v[a]+offset,color),vb=facade.Add(v[b]+offset,color),vc=facade.Add(v[c]+offset,color);
    facade.Tri(va,vb,vc);
    if(name=="Distressed lime plaster"){coats[side]++;areas[side]+=V.Cross(v[b]-v[a],v[c]-v[a]).magnitude*.5f;}
   }
  }
  // Tangible exterior carpentry, stone base and door lintel. No geometry
  // spans the actual open doorway (-1.08 .. -.01, y<2.42), nor side windows.
  void B(V p,V size,Color color)=>facade.Block(p,size,color);
  float front=-2.69f,back=2.69f,xEdge=3.19f;
  // Side walls have a real window; only place corner/joint framing and base.
  foreach(int sign in new[]{-1,1}){
   B(new V(xEdge*sign,1.55f,-2.62f),new V(.12f,3.1f,.12f),darkOak);
   B(new V(xEdge*sign,1.55f,2.62f),new V(.12f,3.1f,.12f),darkOak);
   B(new V(xEdge*sign,.22f,0),new V(.085f,.44f,5.22f),stone);
   B(new V(xEdge*sign,2.99f,0),new V(.10f,.16f,5.2f),oak);

  }
  B(new V(-2.13f,.22f,front),new V(2.04f,.44f,.075f),stone);
  B(new V(1.57f,.22f,front),new V(3.12f,.44f,.075f),stone);
  B(new V(0,.22f,back),new V(6.30f,.44f,.075f),stone);
  B(new V(0,2.99f,front),new V(6.38f,.18f,.12f),darkOak);
  B(new V(0,2.99f,back),new V(6.38f,.18f,.12f),darkOak);
  // Narrow posts frame the actual entry rather than displacing the portal.
  B(new V(-1.16f,1.23f,front),new V(.13f,2.46f,.11f),oak);
  B(new V(.07f,1.23f,front),new V(.13f,2.46f,.11f),oak);
  B(new V(-.55f,2.55f,front),new V(1.42f,.18f,.14f),darkOak);
  B(new V(-2.22f,1.51f,front),new V(.11f,3.0f,.10f),oak);
  B(new V(1.61f,1.51f,front),new V(.11f,3.0f,.10f),oak);
  facade.Beam(new V(-3.06f,2.87f,front-.035f),new V(-2.25f,2.14f,front-.035f),.09f,oak,.08f);
  facade.Beam(new V(3.06f,2.87f,front-.035f),new V(1.65f,2.14f,front-.035f),.09f,oak,.08f);
  facade.Beam(new V(-1.17f,2.86f,front-.035f),new V(-1.92f,2.14f,front-.035f),.085f,oak,.08f);
  facade.Beam(new V(.10f,2.87f,front-.035f),new V(.91f,2.14f,front-.035f),.085f,oak,.08f);
  // Simple carved merchant's crest, distinctly part of the architecture.
  B(new V(1.61f,2.33f,front-.075f),new V(.55f,.60f,.06f),darkOak);
  facade.PropPipe(new V(1.61f,2.33f,front-.11f),new V(1.61f,2.33f,front-.15f),.20f,.19f,Hex(0xb78a52),16);
  facade.Block(new V(1.61f,2.33f,front-.16f),new V(.14f,.14f,.045f),Hex(0x187e78),Quaternion.Euler(0,0,45));
  AddResidenceExteriorPart(facade,"Tide loft exterior sandstone plaster",true);

  // A coherent gable roof replaces the stretched old flat-colour roof.
  // Each row overlaps the lower row, but all is one light-weight mesh.
  var roof=new Form();float ridge=4.36f,eave=3.17f,run=2.88f,pitch=Mathf.Atan2(ridge-eave,run)*Mathf.Rad2Deg;
  foreach(int s in new[]{-1,1}){
   V q0=new V(-3.40f,ridge,0),q1=new V(3.40f,ridge,0),q2=new V(3.40f,eave,s*run),q3=new V(-3.40f,eave,s*run);
   roof.Quad(q0,q1,q2,q3,Hex(0xad5139));
   var rot=Quaternion.Euler(s*pitch,0,0);
   float slope=Mathf.Sqrt(run*run+(ridge-eave)*(ridge-eave));
   int rows=9,columns=19;float dz=run/rows,dx=6.8f/columns;
   for(int row=0;row<rows;row++)for(int col=0;col<columns;col++){
    float z=(row+.5f)*dz,y=ridge-(ridge-eave)*z/run+.04f;
    float x=-3.4f+(col+.5f)*dx;Color color=(row*7+col*11)%5==0?Hex(0xad5139):Hex(0xb74632);
    roof.Block(new V(x,y,s*z),new V(dx*.985f,.075f,slope/rows*1.08f),color,rot);
   }
   roof.Block(new V(0,eave-.035f,s*run),new V(6.91f,.13f,.11f),oak);
  }
  foreach(int s in new[]{-1,1}){
   float x=s*3.19f;int a=roof.Add(new V(x,eave,-2.63f),plaster),b=roof.Add(new V(x,ridge,0),plaster),c=roof.Add(new V(x,eave,2.63f),plaster);
   if(s>0)roof.Tri(a,b,c);else roof.Tri(c,b,a);
   roof.Beam(new V(s*3.42f,eave,-run),new V(s*3.42f,ridge,0),.14f,darkOak);
   roof.Beam(new V(s*3.42f,ridge,0),new V(s*3.42f,eave,run),.14f,darkOak);
   roof.Beam(new V(s*3.235f,eave,0),new V(s*3.235f,ridge,0),.12f,oak);
  }
  for(int i=0;i<20;i++)roof.PropPipe(new V(-3.47f+i*.347f,ridge+.08f,0),new V(-3.47f+(i+1)*.347f,ridge+.08f,0),.13f,.13f,Hex(0xad5139),8);
  roomRoof=AddResidenceExteriorPart(roof,"Tide loft terracotta shingle roof",false);
  Debug.Log("RESIDENCE_FACADE_READY plaster="+string.Join(",",coats)+" area="+string.Join(",",areas)+" roofTriangles="+roof.indices.Count/3);
 }
 Transform AddResidenceExteriorPart(Form f,string name,bool shadow){
  var t=f.Finish(name,transform,earth);t.SetPositionAndRotation(RoomOrigin,RoomRotation);roomLabExtras.Add(t.gameObject);
  roomLabTrimmed.Add(t.GetComponent<MeshFilter>().sharedMesh);TryApplyVillageSurface(t,name);
  if(shadow)blocks.Add(t.GetComponent<Renderer>());
  return t;
 }
}
