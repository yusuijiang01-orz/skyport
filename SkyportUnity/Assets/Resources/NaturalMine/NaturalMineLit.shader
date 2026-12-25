Shader "Skyport/NaturalMineLit" {
 Properties{
  _MainTex("Albedo",2D)="white"{}
  _Tint("Tint",Color)=(1,1,1,1)
  _EmissionTint("Emission",Color)=(0,0,0,1)
  _MineLampA("Support lamp A",Vector)=(0,0,0,0)
  _MineLampB("Support lamp B",Vector)=(0,0,0,0)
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
   float4 _MainTex_ST,_Tint,_EmissionTint,_MineLampA,_MineLampB;
   struct appdata{float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 light:COLOR;float distanceFog:TEXCOORD1;float3 world:TEXCOORD2;half3 normal:TEXCOORD3;};
   v2f vert(appdata v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);
    o.light=v.color.rgb;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.distanceFog=length(UnityObjectToViewPos(v.vertex));return o;
   }
   half Lamp(float4 lamp,float3 p,half3 n){
    float3 delta=lamp.xyz-p;float d2=dot(delta,delta);half fade=saturate(1-d2/14);
    half diffuse=.24+.76*max(0,dot(n,delta*rsqrt(max(d2,.08))));
    return lamp.w*fade*fade*diffuse*.85/(1+d2*.20);
   }
   fixed4 frag(v2f i):SV_Target{
    half3 albedo=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
    half3 n=normalize(i.normal);half warm=Lamp(_MineLampA,i.world,n)+Lamp(_MineLampB,i.world,n);
    half3 c=albedo*(max(i.light,half3(.12,.14,.19))+half3(1,.53,.23)*warm)+_EmissionTint.rgb;
    half fog=saturate((i.distanceFog-10)*.018);
    return fixed4(lerp(c,half3(.035,.08,.14),fog*.55),1);
   }
   ENDCG
  }
 }
 Fallback "Unlit/Texture"
}
