Shader "Skyport/NaturalMineLit" {
 Properties{
  _MainTex("Albedo",2D)="white"{}
  _Tint("Tint",Color)=(1,1,1,1)
  _EmissionTint("Emission",Color)=(0,0,0,1)
 }
 SubShader {
  Tags{ "Queue"="Geometry" "RenderType"="Opaque" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 2.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_ST,_Tint,_EmissionTint;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 light:COLOR;float distanceFog:TEXCOORD1;};
   v2f vert(appdata v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);
    o.light=v.color.rgb;o.distanceFog=length(UnityObjectToViewPos(v.vertex));return o;
   }
   fixed4 frag(v2f i):SV_Target{
    half3 albedo=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
    half3 c=albedo*max(i.light,half3(.12,.14,.19))+_EmissionTint.rgb;
    half fog=saturate((i.distanceFog-10)*.018);
    return fixed4(lerp(c,half3(.035,.08,.14),fog*.55),1);
   }
   ENDCG
  }
 }
 Fallback "Unlit/Texture"
}
