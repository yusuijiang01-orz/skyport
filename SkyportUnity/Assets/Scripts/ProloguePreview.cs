using UnityEngine;
using V=UnityEngine.Vector3;
using static Form;
public partial class Pass {
 Transform prologueSet;
 Material prologueShopMaterial,prologueShipMaterial,prologueGlowMaterial,prologueClothMaterial,prologueCloudMaterial;
 static readonly V PrologueShopOrigin=new V(1400,70,-800);
 void BuildPrologueMaterials(){
  if(prologueShopMaterial!=null)return;
  Shader shader=Resources.Load<Shader>("PrologueSurface");
  if(shader==null||!shader.isSupported)throw new System.InvalidOperationException("Prologue material unavailable");
  prologueShopMaterial=new Material(shader);
  prologueShopMaterial.SetFloat("_Interior",1);
  prologueShipMaterial=new Material(shader);
  prologueClothMaterial=new Material(shader);
  prologueClothMaterial.SetFloat("_Emission",.62f);
  prologueCloudMaterial=new Material(Resources.Load<Shader>("PrologueCloud"));
  prologueGlowMaterial=new Material(shader);
  prologueGlowMaterial.SetFloat("_Emission",1.4f);
 }
 void ClearPrologueSet(){
  if(prologueSet==null)return;
  prologueSet.gameObject.SetActive(false);
  foreach(var f in prologueSet.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh!=null)Destroy(f.sharedMesh);
  Destroy(prologueSet.gameObject);prologueSet=null;
 }
 void PrologueCloudBank(Transform parent,V origin){
  // World-space ellipsoids, not a camera-attached backdrop. Keep clouds
  // below the clipper and outside the central line of sight to the city.
  var r=new System.Random(20931);
  for(int i=0;i<27;i++){
   int sign=i%2==0?1:-1;
   float x=sign*(17+(float)r.NextDouble()*82),y=-22+(float)r.NextDouble()*12,z=-35+(float)r.NextDouble()*95;
   var f=new Form();
   for(int k=0;k<4;k++){
    float dx=(float)r.NextDouble()*22-11,dz=(float)r.NextDouble()*15-7;
    f.Ball(new V(dx,0,dz),new V(12+(float)r.NextDouble()*12,4+(float)r.NextDouble()*5,10+(float)r.NextDouble()*10),Color.white,18,.09f);
   }
   var q=f.Finish("Moving cloudbank "+i,parent,prologueCloudMaterial);
   q.localPosition=new V(x,y,z);var mr=q.GetComponent<Renderer>();mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
  }
 }
 // This preview exercises the actual assembled runtime meshes and original
 // hero. The actual narrative state machine is integrated only once the
 // new scene assets and camera composition have been visually accepted.
#if UNITY_EDITOR || (UNITY_WEBGL && !UNITY_EDITOR && SKYPORT_LOCAL_QA)
 void PreviewPrologue(string scenario){
  ClearPrologueSet();BuildPrologueMaterials();
  page=0;fade=0;lift=0;velocity=V.zero;Play(Act.Idle,0);Sample(0,1);
  if(scenario.StartsWith("prologue-shop",System.StringComparison.Ordinal)){
   if(InQuarry)ExitQuarry("prologue preview");
   if(CapitalExploring)LeaveCapital();
   prologueSet=PrologueSets.Shop(transform,PrologueShopOrigin,prologueShopMaterial,prologueGlowMaterial);
   hero.SetPositionAndRotation(PrologueShopOrigin+new V(-.2f,.02f,.44f),Quaternion.Euler(0,-40,0));
   cam.transform.position=PrologueShopOrigin+(scenario.EndsWith("detail")?new V(1.35f,1.72f,1.13f):new V(2.82f,2.12f,-3.58f));
   cam.transform.LookAt(PrologueShopOrigin+(scenario.EndsWith("detail")?new V(-.64f,1.08f,1.57f):new V(-.55f,1.32f,1.48f)));
   cam.fieldOfView=scenario.EndsWith("detail")?42:57;
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Hex(0x242b37);
   cam.farClipPlane=60;cam.nearClipPlane=.04f;RenderSettings.fog=false;
   legacyCloudline.enabled=false;
  }else{
   if(InQuarry)ExitQuarry("prologue preview");
   if(!CapitalExploring){location=Place("dock");hero.SetPositionAndRotation(location.point,Quaternion.identity);PreviewAssert(EnterCapital()&&capitalFullActive,"prologue actual capital missing");}
   time=0;TownTime();cam.farClipPlane=1100;RenderSettings.fog=true;RenderSettings.fogDensity=.0019f;
   var origin=CapitalOrigin+new V(3,37,-202);
   prologueSet=PrologueSets.CargoShip(transform,origin,prologueShipMaterial,prologueGlowMaterial,prologueClothMaterial);
   PrologueCloudBank(prologueSet,origin);
   hero.SetPositionAndRotation(origin+new V(.35f,.23f,1.5f),Quaternion.identity);
   if(scenario=="prologue-ship"){
    cam.transform.position=origin+new V(20f,10,-18f);
    cam.transform.LookAt(origin+new V(0,3.5f,0));cam.fieldOfView=49;
   }else{
    cam.transform.position=origin+new V(3.7f,4.1f,-5.8f);
    cam.transform.LookAt(CapitalOrigin+new V(0,24,-35));cam.fieldOfView=54;
   }
  }
  int triangles=0;var meshes=prologueSet.GetComponentsInChildren<MeshFilter>();
  foreach(var f in meshes)triangles+=(int)(f.sharedMesh.GetIndexCount(0)/3);
  PreviewAssert(meshes.Length>=2&&triangles>5000&&triangles<180000,"Prologue asset geometry budget "+triangles);
  Debug.Log("PROLOGUE_REAL_SET_PASS "+scenario+" meshes="+meshes.Length+" tris="+triangles);
 }
#endif
}
