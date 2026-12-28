Shader "Port/CapitalMountain" {
 Properties { _DistantFog ("Distant fog density override", Float) = 0 }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _CapitalSkySun,_CapitalSkyMoon;
 float _CapitalSkyNight,_CapitalSkyTwilight,_DistantFog;
 struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;fixed4 color:COLOR;};
 struct v2f {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;fixed4 color:COLOR;UNITY_FOG_COORDS(2)};
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.color=v.color;UNITY_TRANSFER_FOG(o,o.pos);return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 fixed4 frag(v2f i):SV_Target {
  float3 n=normalize(i.normal),sun=normalize(lerp(_CapitalSkySun.xyz,_CapitalSkyMoon.xyz,step(.65,_CapitalSkyNight)));
  float lit=.65+.35*saturate(dot(n,sun));
  float grain=.90+.19*noise(i.world.xz*.34+i.world.y*.11)+.06*noise(i.world.xz*1.2+i.world.y*.36);
  float3 day=i.color.rgb*lit*grain;
  float mist=saturate(.31-i.world.y*.003);
  day=lerp(day*float3(.86,.93,.99),float3(.70,.79,.84),mist+.13);
  float3 tint=lerp(float3(1,1,1),float3(.43,.52,.79),_CapitalSkyNight)*lerp(float3(1,1,1),float3(1,.83,.69),_CapitalSkyTwilight*.34);
  float4 col=float4(day*tint,1);if(_DistantFog>0){float d=distance(i.world,_WorldSpaceCameraPos);col.rgb=lerp(unity_FogColor.rgb,col.rgb,exp(-d*d*_DistantFog*_DistantFog));}else{UNITY_APPLY_FOG(i.fogCoord,col);}return col;
 }
 ENDCG
 }
 }
 Fallback Off
}
