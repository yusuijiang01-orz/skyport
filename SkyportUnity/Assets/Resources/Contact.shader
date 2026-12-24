Shader "Port/Contact" {
 SubShader{
 Tags{"Queue"="Transparent-20" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f{float4 pos:SV_POSITION;half2 uv:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2-1;return o;}
 half4 frag(v2f i):SV_Target{half t=saturate(1-dot(i.uv,i.uv));return half4(.085,.08,.16,.54*t*t);}
 ENDCG
 }
 }
}
