using System;using System.Collections;using System.IO;using UnityEngine;using V=UnityEngine.Vector3;
public partial class Pass{
#if UNITY_STANDALONE
 IEnumerator CelestialQA(){
  yield return new WaitForSecondsRealtime(.6f);
  string dir=System.IO.Path.GetDirectoryName(Application.dataPath);QualitySettings.antiAliasing=4;cam.allowMSAA=true;
  hero.position=Pier(0,-40);fade=0;
  string[] names={"DaySun","DuskSun","NightMoon","MoonDetail","MoonPhase"};
  float[] day={.08f,.232f,.63f,.63f,7.31f};
  for(int k=0;k<names.Length;k++){
   time=data.daySeconds*day[k];TownTime();UpdateCapitalSky();V body=k<2?capitalSunDir:capitalMoonDir;
   cam.transform.position=(k==1?Pier(14,-31):Pier(0,-40))+V.up*2.2f;
   cam.fieldOfView=k>=3?16f:58f;
   var aim=k>=3?body:new V(body.x,Mathf.Max(.12f,body.y*.53f),body.z).normalized;
   cam.transform.rotation=Quaternion.LookRotation(aim,V.up);
   yield return new WaitForEndOfFrame();
   var rt=new RenderTexture(1440,810,24,RenderTextureFormat.ARGB32){antiAliasing=4};rt.Create();cam.targetTexture=rt;cam.Render();var flat=RenderTexture.GetTemporary(1440,810,0,RenderTextureFormat.ARGB32);Graphics.Blit(rt,flat);RenderTexture.active=flat;var pic=new Texture2D(1440,810,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,1440,810),0,0);pic.Apply();File.WriteAllBytes(System.IO.Path.Combine(dir,names[k]+".png"),pic.EncodeToPNG());Destroy(pic);RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(flat);rt.Release();Destroy(rt);
   Debug.Log("CELESTIAL_QA "+names[k]+" sun="+capitalSunDir+" moon="+capitalMoonDir+" phase="+((1-V.Dot(capitalMoonDir,capitalSunDir))*.5f)+" night="+capitalNight+" fov="+cam.fieldOfView);
  }
  Debug.Log("CELESTIAL_QA_PASS");Application.Quit();
 }
#endif
}



