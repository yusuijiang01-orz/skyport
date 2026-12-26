Shader "Port/Wake" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  ZWrite Off Cull Off Blend SrcAlpha One
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half _Wind;
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   Out vert(appdata_base v){
     Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
   }
   half4 frag(Out i):SV_Target{
     half a=i.uv.y;
     half edge=smoothstep(.91,.955,a);
     half fade=pow(saturate(i.uv.x),1.35)*smoothstep(0,.55,a)*(1-smoothstep(.96,1,a));
     return half4(lerp(lerp(half3(.14,.95,1),half3(1,.56,.11),_Wind),half3(1,1,.9),edge),fade*(.45+.55*edge));
   }
   ENDCG
  }
 }
}
