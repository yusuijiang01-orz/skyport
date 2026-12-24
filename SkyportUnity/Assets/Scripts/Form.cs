using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
public class Form {
 public List<V> pts=new();public List<int> indices=new();public List<Color32> colors=new();public List<Vector2> uv=new();
 public static Transform Node(string name,Transform parent,V local){
  Transform t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=local;return t;
 }
 public static Color Hex(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
 public int Add(V p,Color c,float u=0,float v=0){
  int i=pts.Count;pts.Add(p);colors.Add(c);uv.Add(new Vector2(u,v));return i;
 }
 public void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
 public void Join(int a,int b,int c,int d){Tri(a,b,c);Tri(c,d,a);}
 public void Quad(V a,V b,V c,V d,Color col){int i=Add(a,col,0,0);Add(b,col,0,1);Add(c,col,1,1);Add(d,col,1,0);Join(i,i+1,i+2,i+3);}
 public void Block(V p,V size,Color c,Quaternion q=default){
  if(q==default)q=Quaternion.identity;
  V a=q*V.right*(size.x*.5f),b=q*V.up*(size.y*.5f),d=q*V.forward*(size.z*.5f);
  void Face(V k,V x,V y)=>Quad(p+k-x-y,p+k+x-y,p+k+x+y,p+k-x+y,c);
  Face(a,b,d);Face(-a,d,b);Face(b,d,a);Face(-b,a,d);Face(d,a,b);Face(-d,b,a);
 }
 public void Beam(V a,V b,float w,Color c,float depth=0){
  Block((a+b)*.5f,new V(w,depth>0?depth:w,V.Distance(a,b)),c,Quaternion.LookRotation(b-a,Abs((a-b).normalized.y)>.99?V.right:V.up));
 }
 public void Pipe(V a,V b,float ra,float rb,Color c,int n=8,bool capped=true,bool quadCaps=false){
  V d=(b-a).normalized,x=V.Cross(d,Abs(d.y)>.95?V.right:V.up).normalized,z=V.Cross(d,x);
  int u=pts.Count;
  for(int i=0;i<n;i++){
   float t=i*PI*2/n;V e=x*Cos(t)+z*Sin(t);
   Add(a+ra*e,c*.88f);Add(b+rb*e,c);
  }
  for(int i=0;i<n;i++){int l=u+i*2,r=u+(i+1)%n*2;Join(l,r,r+1,l+1);if(capped&&!quadCaps&&i>0&&i<n-1){Tri(u,r,l);Tri(u+1,l+1,r+1);}}
 }
 // Environment pipes retain quad sides and even-sided quad end caps.
 public void PropPipe(V a,V b,float ra,float rb,Color c,int n=8,bool capped=true){
  int first=pts.Count;
  Pipe(a,b,ra,rb,c,n,capped,n%2==0);
  if(!capped||n%2!=0)return;
  for(int i=1;i<n-1;i+=2){
   int j=first+2*i;
   Join(first,j+4,j+2,j);
   Join(first+1,j+1,j+3,j+5);
  }
 }
 // Truncated latitude rings with quad fans on both ends. Keep tiny octahedra cheap.
 public void RoundProp(V p,V scale,Color col,int n=12,float rough=0,Quaternion rot=default){
  if(n<=4){Ball(p,scale,col,4,rough,rot);return;}
  if(rot==default)rot=Quaternion.identity;
  int sides=n<=6?6:n<=10?8:10, levels=n<=8?3:5,first=pts.Count;
  for(int i=0;i<levels;i++){
   float a=(i/(levels-1f)-.5f)*2.34f;
   Ring(p+rot*new V(0,Sin(a)*scale.y,0),new V(Cos(a)*scale.x,0,Cos(a)*scale.z),
    col*(.84f+.16f*Sin(a)),sides,i>0,rot,rough);
  }
  int top=first+(levels-1)*sides;
  for(int j=1;j<sides-1;j+=2){
   Join(first,first+j+2,first+j+1,first+j);
   Join(top,top+j,top+j+1,top+j+2);
  }
 }
 public void Ball(V p,V scale,Color col,int n=12,float rough=0,Quaternion rot=default){
  if(rot==default)rot=Quaternion.identity;
  for(int i=0;i<=n/2;i++){
   float a=PI*2*i/n-PI*.5f;
   Ring(p+rot*new V(0,Sin(a)*scale.y,0),new V(Cos(a)*scale.x,0,Cos(a)*scale.z),col*(.84f+.16f*Sin(a)),n,false,rot,rough);
   if(i==0)continue;
   int start=pts.Count-n;
   for(int j=0;j<n;j++){
    int l=start+j,k=start+(j+1)%n;
    if(i>1)Tri(l-n,k-n,k);
    if(2*i<n)Tri(k,l,l-n);
   }
  }
 }
 public void Ring(V p,V radii,Color col,int n,bool link,Quaternion rot=default,float rough=0){
  if(rot==default)rot=Quaternion.identity;
  int u=pts.Count;
  for(int i=0;i<n;i++){
   float a=PI*2*i/n,r=1+rough*Sin(3*a+p.y*3)*Cos(5*a+p.z);
   Add(p+rot*new V(Sin(a)*radii.x*r,radii.y*Cos(a*10),Cos(a)*radii.z*r),col);
   if(link){int l=u+i,k=u+(i+1)%n;Join(l-n,k-n,k,l);}
  }
 }
 public void Loft(Color c,params (float y,float x,float z,float offset)[] rings){
  bool l=false;foreach(var r in rings){Ring(new V(0,r.y,r.offset),new V(r.x,0,r.z),c,24,l);l=true;}
 }
 public Transform Finish(string name,Transform parent,Material m){
  var t=Node(name,parent,V.zero);var f=t.gameObject.AddComponent<MeshFilter>();
  var mesh=new Mesh{name=name,indexFormat=pts.Count<65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32};
  mesh.SetVertices(pts);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  f.sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;return t;
 }
}
