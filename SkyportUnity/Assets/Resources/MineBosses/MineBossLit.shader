Shader "Skyport/MineBossLit" {
 Properties {
  _MainTex("Albedo",2D)="white"{}
  _Tint("Material color",Color)=(1,1,1,1)
  _EmissionTint("Crystal glow",Color)=(0,0,0,1)
  _Flash("Hit flash",Float)=0
  _DeathFade("Defeat dither",Float)=0
  _Broken("Crystal armor fractured",Float)=0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma target 2.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_ST,_Tint,_EmissionTint;
   float _Flash,_Broken,_DeathFade;
   struct a {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct v {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 view:TEXCOORD2;};
   v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=TRANSFORM_TEX(i.uv,_MainTex);o.n=UnityObjectToWorldNormal(i.normal);o.view=_WorldSpaceCameraPos.xyz-mul(unity_ObjectToWorld,i.vertex).xyz;return o;}
   fixed4 frag(v i):SV_Target{
    half3 n=normalize(i.n),view=normalize(i.view);
    half warm=saturate(dot(n,normalize(half3(-.48,.85,-.42))));
    half cold=saturate(dot(n,normalize(half3(.6,.25,.7))));
    half rim=pow(1-saturate(dot(n,view)),3);
    half3 c=tex2D(_MainTex,i.uv).rgb*_Tint.rgb*(half3(.30,.34,.43)+warm*half3(.80,.68,.50)+cold*half3(.19,.34,.48));
    c+=_EmissionTint.rgb*(1+_Broken*.65)+rim*half3(.065,.16,.22);c=lerp(c,half3(1,.93,.77),saturate(_Flash)*.72);
    // One short opaque screen-space dissolve, no blend sorting, texture,
    // extra pass or added particles. Living materials remain fully opaque.
    if(_DeathFade>0){float2 p=floor(i.pos.xy);float threshold=frac(dot(p,float2(.75487766,.56984029)));clip(threshold-_DeathFade);}
    return fixed4(c,1);
   }
   ENDCG
  }
 }
 Fallback "Unlit/Texture"
}
