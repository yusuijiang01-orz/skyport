Shader "Port/SunStamp" {
 Properties { _MainTex("Silhouette",2D)="white"{} }
 SubShader { Pass {
 Cull Off ZTest Always ZWrite Off Blend One One BlendOp Max
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _SunOffset, _CastRect;
 sampler2D _MainTex;
 struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float height:TEXCOORD1;};
 Out vert(appdata_base v){
  float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
  float2 xy=(w.xz+w.y*_SunOffset.xy-_CastRect.xy)*_CastRect.zw*2;
  #if UNITY_UV_STARTS_AT_TOP
  xy.y=-xy.y;
  #endif
  Out o;o.pos=float4(xy,.5,1);o.uv=v.texcoord.xy;o.height=(w.y+2)*.0625;return o;
 }
 fixed4 frag(Out i):SV_Target{clip(tex2D(_MainTex,i.uv).a-.53);return saturate(i.height);}
 ENDCG
 } }
}
