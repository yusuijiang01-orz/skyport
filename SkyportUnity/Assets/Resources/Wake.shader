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
     half blade=saturate(i.uv.y),fresh=saturate(i.uv.x);
     half rim=1-smoothstep(.014,.05,abs(blade-.935));
     half filament=1-smoothstep(.004,.019,abs(blade-.72+.085*fresh));
     half veil=smoothstep(.18,.86,blade)*(1-smoothstep(.87,1,blade));
     half cut=pow(fresh,1.55)*(.24*veil+.85*rim+.24*filament);
     half3 hue=lerp(half3(.17,.74,.91),half3(1,.56,.17),_Wind);
     return half4(lerp(hue,half3(1,.99,.86),rim*.76),cut);
   }
   ENDCG
  }
 }
}
