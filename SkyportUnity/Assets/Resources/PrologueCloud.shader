Shader "Skyport/Prologue Cloud" {
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct a {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;};
 struct v {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;};
 v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.world=mul(unity_ObjectToWorld,i.vertex).xyz;o.normal=UnityObjectToWorldNormal(i.normal);o.color=i.color;return o;}
 fixed4 frag(v i):SV_Target{
 float3 N=normalize(i.normal);float rim=saturate(dot(N,normalize(_WorldSpaceCameraPos-i.world)));
 float key=saturate(dot(N,normalize(float3(-.56,.78,-.26)))*.55+.45);
 float3 col=lerp(float3(.65,.77,.87),float3(.97,.96,.90),key);
 return fixed4(col, pow(rim,1.55)*i.color.a*.55);
 }
 ENDCG
 }
 }
}
