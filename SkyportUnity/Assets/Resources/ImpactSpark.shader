Shader "Port/ImpactSpark" {
 SubShader {
  Tags {"Queue"="Transparent+15" "RenderType"="Transparent"}
  Cull Off
  ZWrite Off
  ZTest LEqual
  Blend SrcAlpha One
  Pass {
   CGPROGRAM
   #pragma target 2.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata {float4 vertex:POSITION;fixed4 color:COLOR;};
   struct v2f {float4 pos:SV_POSITION;fixed4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.color=v.color;return o;}
   fixed4 frag(v2f i):SV_Target{return i.color;}
   ENDCG
  }
 }
}
