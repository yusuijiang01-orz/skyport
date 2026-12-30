Shader "Port/WPN021/Dust" {
 SubShader {
  Tags { "Queue"="Transparent+9" "RenderType"="Transparent" }
  ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct InV {float4 p:POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
   struct OutV {float4 p:SV_POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
   OutV vert(InV i){OutV o;o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.c=i.c;return o;}
   fixed4 frag(OutV i):SV_Target{
    half falloff=saturate(1-dot(i.uv,i.uv));
    return fixed4(i.c.rgb,i.c.a*falloff*falloff);
   }
   ENDCG
  }
 }
}
