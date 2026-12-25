Shader "Skyport/Prologue Surface" {
 Properties {
  _Interior ("Interior", Range(0,1))=0
  _Emission ("Prop glow", Range(0,3))=0
 }
 SubShader {
  Tags {"Queue"="Geometry" "RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows vertex:vert
  #pragma target 3.0
  struct Input {float4 color:COLOR;float3 localPos;float3 worldNormal;};
  half _Interior,_Emission;
  void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.localPos=v.vertex.xyz;}
  float grain(float2 q){return frac(sin(dot(q,float2(127.1,311.7)))*43758.5453);}
  void surf(Input IN,inout SurfaceOutputStandard o){
   float3 p=IN.localPos;
   half n=grain(floor(p.xz*58+p.y*17));
   half str=sin(p.z*70+sin(p.x*3+p.y*11)*.8)*.035;
   half3 col=IN.color.rgb*(.91+.13*n+str);
   float lamp=1/(1+2.2*dot(p-float3(-2.12,1.48,1.37),p-float3(-2.12,1.48,1.37)));
   float win=exp(-.24*dot(p-float3(0,2.2,4.5),p-float3(0,2.2,4.5)));
   half3 room=half3(.26,.22,.20)+half3(1.05,.56,.21)*lamp+half3(.25,.44,.62)*win;
   o.Albedo=col*lerp(1,.35,_Interior);
   o.Emission=col*(lerp(half3(.25,.31,.39),room,_Interior)+_Emission);
   o.Metallic=0;o.Smoothness=.18;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
