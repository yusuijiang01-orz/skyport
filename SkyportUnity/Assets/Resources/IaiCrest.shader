Shader "Port/WPN017/Crescent" {
 SubShader {
  Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True"}
  ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input {float4 p:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
   struct Output {float4 p:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
   Output vert(Input i){
    Output o;o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.color=i.color;return o;
   }
   fixed4 frag(Output i):SV_Target {
    // Dark wine backing preserves the cutting edge against bright ground.
    half d=saturate(i.uv.x),side=abs(i.uv.y);
    half tip=1-smoothstep(.62,1,side);
    half edge=1-smoothstep(.012,.14,d);
    half fine=1-smoothstep(.002,.036,abs(d-.39+.15*side*side));
    half3 red=lerp(half3(.97,.037,.135),half3(.18,.009,.083),smoothstep(.06,.5,d));
    half3 col=lerp(red,half3(1,.86,.91),saturate(edge+.53*fine));
    half alpha=(1-d)*(.93+.07*fine)*tip;
    return half4(col*i.color.rgb,alpha*i.color.a);
   }
   ENDCG
  }
 }
}
