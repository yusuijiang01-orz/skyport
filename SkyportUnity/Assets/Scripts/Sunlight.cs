using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;
public partial class Pass{
 Light sun;
 readonly Renderer[] bands=new Renderer[7];
 readonly string[] tiers={"流畅","均衡","高清"};
 int tier;
 Transform[] shade;
 #if UNITY_WEBGL && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern void MioResolution(int width);
 #endif
 void SetTier(int value){
  tier=Clamp(value,0,2);
  ApplyCapitalLighting(CapitalExploring&&capitalFullActive);
  pixelBudget=tier==0?840:tier==1?1080:1440;
  slow=fast=0;
  #if UNITY_WEBGL && !UNITY_EDITOR
  MioResolution(pixelBudget);
  #endif
  if(!checking)PlayerPrefs.SetInt("mioVisual",tier);
 }
 // Balance/high enable bounded local real shadows in the capital; the original
 // harbor and mine retain their existing inexpensive shadow-field renderer.
 // The low tier retains the geometry and directional lighting without shadow maps.
 // The full city is currently authored under fixed, daytime lighting
 // (including the original Cycles combined atlas). Do not let the legacy
 // harbour shader's dusk multiplier affect only the hero, sky and fog.
 // The underlying clock, economy, NPC routine and harbour/mine cycle continue.
 // Reapply at transitions as well as each normal frame to avoid a blue flash.
 void ApplyWorldDayTint(bool fixedDaylight){
  float dusk=fixedDaylight?0:SmoothStep(0,1,(-Cos(cycle*PI*2)-.1f)*1.6f);
  Shader.SetGlobalFloat("_HarbourDusk",dusk);
  RenderSettings.fogColor=Color.Lerp(Hex(0x94bfd6),Hex(0x494e82),dusk);
 }
 void ApplyCapitalLighting(bool fullCity,bool disableShadows=false){
  ApplyWorldDayTint(fullCity);
  // Match the author merchant studio sun Euler (0.51,-0.50,-0.41),
  // converted from Blender's -Z forward to Unity X,Z,Y coordinates.
  sun.transform.rotation=fullCity?Quaternion.LookRotation(new V(.578f,-.766f,.280f)):Quaternion.Euler(41,119,0);
  bool shadows=fullCity&&tier>0&&!disableShadows;
  QualitySettings.shadows=shadows?(tier==2?ShadowQuality.All:ShadowQuality.HardOnly):ShadowQuality.Disable;
  QualitySettings.shadowResolution=shadows&&tier==2?ShadowResolution.High:ShadowResolution.Medium;
  QualitySettings.shadowDistance=shadows?(tier==2?52:36):22;
  QualitySettings.shadowCascades=shadows&&tier==2?2:0;
  QualitySettings.antiAliasing=fullCity&&tier==2?4:0;
  sun.shadows=shadows?(tier==2?LightShadows.Soft:LightShadows.Hard):LightShadows.None;
  sun.shadowStrength=fullCity?.80f:.73f;
 }
 void InitLight(){
  CreateSunMaps();
  SetTier(checking?1:PlayerPrefs.GetInt("mioVisual",1));
  var material=new Material(Resources.Load<Shader>("Contact"));
  var f=new Form();
  f.Quad(new V(-1,0,-1),new V(-1,0,1),new V(1,0,1),new V(1,0,-1),Color.white);
  shade=new Transform[mobs.Length+1];
  shade[0]=f.Finish("Ground contact",transform,material);
  shade[0].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  for(int i=1;i<shade.Length;i++)shade[i]=Instantiate(shade[0],transform);
 }
 void GroundShadows(){
  for(int i=0;i<bands.Length;i++){
   float z=i*8-2-hero.position.z;
   bands[i].enabled=z>=-9&&z<12+tier*9;
  }
  for(int i=0;i<shade.Length;i++){
   Mob m=i==0?null:mobs[i-1];
   V pos=m==null?hero.position:m.obj.position;
   bool visible=m==null||m.down<=0&&(pos-hero.position).sqrMagnitude<225;
   if(shade[i].gameObject.activeSelf!=visible)shade[i].gameObject.SetActive(visible);
   if(!visible)continue;
   var g=At(pos.x,pos.z);
   float radius=(m==null?.52f:.62f)*Clamp(1-(pos.y-g.y)*.43f,.24f,1);
   if(m!=null&&m.death>0)radius*=Clamp01(m.death*4);
   V dx=At(pos.x+.2f,pos.z)-At(pos.x-.2f,pos.z);
   V dz=At(pos.x,pos.z+.2f)-At(pos.x,pos.z-.2f);
   shade[i].SetPositionAndRotation(g+V.up*.038f,Quaternion.LookRotation(dz,V.Cross(dz,dx)));
   shade[i].localScale=new V(radius,1,radius*.82f);
  }
 }
}
