using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
public partial class Pass {
 Material villagePbr;readonly List<Renderer> villageSurfaces=new();int villageTexturedVertices;
 void TryApplyVillageSurface(Transform t,string name){
  bool ground=name=="Promenade",house=name.StartsWith("Gabled shop")||name.StartsWith("Tide loft");
  bool street=name=="North gate and alleys"||name=="Pumpkins and piglets"; if(!ground&&!house&&!street)return;
  if(!villagePbr){var sh=Resources.Load<Shader>("VillageSurface");var color=Resources.Load<Texture2D>("VillageSurface/color");var surf=Resources.Load<Texture2D>("VillageSurface/surface");if(!sh||!sh.isSupported||!color||!surf)return;villagePbr=new Material(sh);villagePbr.SetTexture("_VillageColor",color);villagePbr.SetTexture("_VillageSurface",surf);villagePbr.SetTexture("_LinenColor",Resources.Load<Texture2D>("VillageSurface/linen-color"));villagePbr.SetTexture("_LinenSurface",Resources.Load<Texture2D>("VillageSurface/linen-surface"));Debug.Log("VILLAGE_MATERIAL_ATLAS "+color.width+"x"+color.height+" surface="+surf.width+"x"+surf.height);}
  var mesh=t.GetComponent<MeshFilter>().sharedMesh;var pts=mesh.vertices;var cols=mesh.colors32;var data=new List<Vector2>(pts.Length);int count=0;
  for(int i=0;i<pts.Length;i++){
   var p=pts[i];var c=cols[i];int code=(c.r<<16)|(c.g<<8)|c.b,k=0;
   if(ground){if(code==0xc1aa8c||p.y>=-.02f&&p.y<=.021f&&c.r>145&&c.g>130&&c.b>95)k=1;else if(p.x>12.8f&&c.r>c.g*1.25f&&c.b<c.r*.72f)k=4;}
   else {if(code==0xffe3bc||code==0xfff3de)k=street?3:2;else if(code==0x858391||code==0xa78972||code==0xbd7460)k=3;else if(code==0x693d28||code==0x442729||code==0x673f32||code==0x392839)k=4;}
   if(k==0&&!ground){if(code==0x187e78||code==0xd34d38||code==0xe99929||code==0x255375)k=5;else if(code==0xad5139||code==0xe98950||code==0x305672||code==0xb74632||code==0xb64132||code==0x345780||code==0x364b69||code==0x344762||code==0x405977)k=7;}
   data.Add(new Vector2(k,0));if(k!=0)count++;

  }
  // Cloth is assigned per actual author quad, never by blended vertex position.
  if(street||house){var ids=mesh.triangles;for(int j=0;j+5<ids.Length;j+=6){int a=ids[j],b=ids[j+1],c=ids[j+2],d=ids[j+4];if(ids[j+3]!=c||ids[j+5]!=a)continue;V p=(pts[a]+pts[b]+pts[c]+pts[d])*.25f;var col=cols[a];int code=(col.r<<16)|(col.g<<8)|col.b;bool banner=street&&p.y>2.4f&&Mathf.Abs(p.x)<3.96f&&(Mathf.Abs(p.z+46)<.07f||Mathf.Abs(p.z+36)<.07f||Mathf.Abs(p.z+26)<.07f)&&(code==0xb74632||code==0xffc465||code==0x187e78);bool canopy=house&&p.z< -2.68f&&p.y>2.18f&&p.y<3.15f&&(code==0x187e78||code==0xd34d38||code==0xe99929||code==0xfff7e8);if(banner||canopy){foreach(int i in new[]{a,b,c,d})data[i]=new Vector2(6,0);}}}
  if(count==0)return;mesh.SetUVs(1,data);var mr=t.GetComponent<MeshRenderer>();mr.sharedMaterial=villagePbr;villageSurfaces.Add(mr);villageTexturedVertices+=count;
  Debug.Log("VILLAGE_MATERIAL_SURFACE "+name+" detail="+count+"/"+pts.Length);
 }
#if UNITY_EDITOR
 void PreviewVillageSurface(bool enable){foreach(var r in villageSurfaces)r.sharedMaterial=enable?villagePbr:earth;PreviewAssert(villagePbr&&villageSurfaces.Count>=5&&villageTexturedVertices>300,"actual village PBR material assignment missing");}
#endif
}
