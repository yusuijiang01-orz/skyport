using UnityEngine;
using V=UnityEngine.Vector3;
public partial class Pass {
 [System.Serializable] class KitPart {public string key; public float[] v; public int[] q,c;}
 [System.Serializable] class KitFile {public KitPart[] parts;}
 static KitFile harborModels;
 static void Fit(Form f,string key,V p,float width=1,int tint=0,float height=1,float depth=1){
  if(harborModels==null){
   KitPart[] Load(string path)=>JsonUtility.FromJson<KitFile>(Resources.Load<TextAsset>(path).text).parts;
   var all=new System.Collections.Generic.List<KitPart>(Load("HarborKit"));
   all.AddRange(Load("HarborProps"));
   all.AddRange(Load("HarborFixtures"));
   harborModels=new KitFile{parts=all.ToArray()};
  }
  var m=System.Array.Find(harborModels.parts,x=>x.key==key);
  V Point(int i){int k=3*m.q[i];return p+new V(m.v[k]*width,m.v[k+1]*height,m.v[k+2]*depth);}
  for(int i=0;i<m.c.Length;i++){
   int j=i*4,c=m.c[i];
   if(tint!=0&&(c==0x405977||c==0x364b69||c==0x344762))
    f.Quad(Point(j),Point(j+1),Point(j+2),Point(j+3),Form.Hex(tint)*(c==0x405977?1f:.82f));
   else f.Quad(Point(j),Point(j+1),Point(j+2),Point(j+3),Form.Hex(c));
  }
 }
}
