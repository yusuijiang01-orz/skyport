using UnityEngine;using static UnityEngine.Mathf;using V=UnityEngine.Vector3;
public partial class Pass {
 int newStreetHouseCount;
 bool? streetArtReady;bool StreetArtReady(){if(!streetArtReady.HasValue)streetArtReady=Resources.Load<GameObject>("HarborStreet/House")!=null&&Resources.Load<Material>("HarborStreet/Road")!=null;return streetArtReady.Value;}
 bool StreetPatchTile(float x,float z)=>StreetArtReady()&&x>=-12&&x<=3&&z>=-17&&z<=5;
 bool TryReplaceStreetHouse(int style,Renderer original){
  if(style!=0&&style!=3)return false;
  var prefab=Resources.Load<GameObject>("HarborStreet/House");if(!prefab)return false;
  var mf=prefab.GetComponent<MeshFilter>();var mr=prefab.GetComponent<MeshRenderer>();if(!mf||!mf.sharedMesh||!mr)return false;
  var old=original.GetComponent<MeshFilter>();var previous=old.sharedMesh;old.sharedMesh=mf.sharedMesh;original.sharedMaterials=mr.sharedMaterials;villageSurfaces.Remove(original);
  if(style==3)original.transform.localScale=new V(.88f,.89f,.92f);
  original.name="Harbor PBR house "+style;newStreetHouseCount++;Debug.Log("HARBOR_STREET_HOUSE "+style+" submeshes="+mf.sharedMesh.subMeshCount);
  if(previous&&previous!=mf.sharedMesh)Destroy(previous);return true;
 }
 void BuildHarborStreetArt(){
  var road=Resources.Load<Material>("HarborStreet/Road");if(!road)return;
  var go=new GameObject("Harbor scanned stone street");go.transform.SetParent(transform,false);go.transform.position=Pier(0,-31);
  var mesh=new Mesh{name="Harbor UV road patch"};
  mesh.vertices=new[]{new V(-12.5f,.0175f,-17.5f),new V(-12.5f,.0175f,5.5f),new V(3.5f,.0175f,5.5f),new V(3.5f,.0175f,-17.5f)};
  mesh.normals=new[]{V.up,V.up,V.up,V.up};mesh.tangents=new[]{new Vector4(1,0,0,-1),new Vector4(1,0,0,-1),new Vector4(1,0,0,-1),new Vector4(1,0,0,-1)};
  mesh.uv=new[]{new Vector2(-12.5f/2.3f,-17.5f/2.3f),new Vector2(-12.5f/2.3f,5.5f/2.3f),new Vector2(3.5f/2.3f,5.5f/2.3f),new Vector2(3.5f/2.3f,-17.5f/2.3f)};
  mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=road;
  var props=Resources.Load<GameObject>("HarborStreet/Props");if(props){var inst=Instantiate(props,transform);inst.transform.SetPositionAndRotation(Pier(0,-42),Quaternion.identity);blocks.Add(inst.GetComponent<MeshRenderer>());FenceBox(-5.3f,-46.18f,.33f,.33f);FenceBox(-6.02f,-46.24f,.27f,.27f);FenceBox(-6.9f,-46.15f,.36f,.29f);}
  Debug.Log("HARBOR_STREET_ART houses="+newStreetHouseCount+" road="+(road!=null)+" props="+(props!=null));
 }
}

