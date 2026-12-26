Shader "Port/CapitalLampGlow" {
 SubShader {
 Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Cull Off ZWrite Off ZTest LEqual Blend One One
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _CapitalLampNight;
 float4 _CapitalLampOrigin;
 #include "ReliefDistricts.cginc"
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float crest:TEXCOORD1;};
 v2f vert(appdata v){
  v2f o;float3 center=mul(unity_ObjectToWorld,v.vertex).xyz;float2 q=v.uv*2-1;
  float radius=lerp(.95,1.16,v.color.a);
  float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
  o.pos=UnityWorldToClipPos(center+(right*q.x+up*q.y)*radius);
  o.uv=q;o.color=v.color;if(!ReliefLit(center-_CapitalLampOrigin.xyz))o.color.rgb=0;o.crest=distance(_WorldSpaceCameraPos,center);return o;
 }
 fixed4 frag(v2f i):SV_Target {
  float d=dot(i.uv,i.uv);
  float halo=exp(-d*8.8)*(1-smoothstep(.54,1,d));
  float fade=1-smoothstep(40,90,i.crest);
  return fixed4(i.color.rgb*halo*.30*_CapitalLampNight*fade,0);
 }
 ENDCG
 }
 }
 Fallback Off
}
