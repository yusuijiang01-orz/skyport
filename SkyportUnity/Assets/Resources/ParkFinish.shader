Shader "Port/ParkFinish" {
 Properties {
  _MainTex("Surface",2D)="white"{}
  _Metallic("Metal",Range(0,1))=.12
  _Smoothness("Smoothness",Range(0,1))=.56
  _Grain("Fine surface",Range(0,1))=.03
  _Fill("Indirect",Range(0,2))=.28
  _WorldScale("World texture scale",Float)=0
  _House("Wood-selective finish",Float)=0
  _Ribbon("Tint",Color)=(1,1,1,1)
 }
 SubShader{
 Tags{"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 half4 _Ribbon;
 sampler2D _MainTex;half _Metallic,_Smoothness,_Grain,_Fill,_HarbourDusk,_WorldScale,_House;
 struct Input {float4 color:COLOR;float3 worldPos;float3 worldNormal;float2 uv_MainTex;};
 void surf(Input IN,inout SurfaceOutputStandard o){
  half g=frac(sin(dot(floor(IN.worldPos*120),float3(12.9898,78.233,19.19)))*43758.5453);
  float3 n=abs(IN.worldNormal);float2 plane=n.y>.65?IN.worldPos.xz:float2(n.x>n.z?IN.worldPos.z:IN.worldPos.x,IN.worldPos.y);
  half3 tex=tex2D(_MainTex,_WorldScale>0?plane*_WorldScale:IN.uv_MainTex).rgb;
  if(_House>.5){half wood=1-smoothstep(.50,.86,IN.color.r);tex=lerp(half3(1,1,1),tex*.92+.18,wood);}
  half3 color=IN.color.rgb*_Ribbon.rgb*tex*(1-_Grain*.5+_Grain*g);
  o.Albedo=color; o.Metallic=_Metallic; o.Smoothness=_Smoothness;
  o.Emission=color*_Fill*lerp(half3(1,.97,.90),half3(.24,.36,.62),_HarbourDusk);
 }
 ENDCG
 }
 FallBack "Diffuse"
}
