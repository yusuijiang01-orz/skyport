Shader "Skyport/NaturalMineContact" {
 SubShader {
  Tags {"Queue"="Transparent-30" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f { float4 pos:SV_POSITION; half2 p:TEXCOORD0; half opacity:TEXCOORD1; };
   v2f vert(appdata_full v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.p=v.texcoord.xy*2-1;o.opacity=v.color.a;return o; }
   half4 frag(v2f i):SV_Target { half t=saturate(1-dot(i.p,i.p));return half4(.014,.017,.023,i.opacity*t*t); }
   ENDCG
  }
 }
}
