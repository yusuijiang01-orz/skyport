Shader "Hidden/Skyport/HeroOcclusion" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  // Mark only the player's actually visible pixels. Hidden skin cannot
  // tint itself over the visible body, even with multiple mesh materials.
  Pass {
   ColorMask 0 ZWrite Off ZTest LEqual Cull Back Offset -1,-1
   Stencil { Ref 32 ReadMask 32 WriteMask 32 Comp Always Pass Replace }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 vert(appdata_base v):SV_POSITION {return UnityObjectToClipPos(v.vertex);}
   fixed4 frag():SV_Target {return 0;}
   ENDCG
  }
  // Behind the opaque scene, reveal the silhouette, not a solid ghost
  // covering the beast. One blend per pixel even across mesh subparts.
  Pass {
   Cull Back ZWrite Off ZTest Greater Blend SrcAlpha OneMinusSrcAlpha
   Stencil { Ref 32 ReadMask 32 WriteMask 32 Comp NotEqual Pass Replace }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION; half3 n:TEXCOORD0; float3 eye:TEXCOORD1;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);o.eye=WorldSpaceViewDir(v.vertex);return o;}
   fixed4 frag(v2f i):SV_Target {
    half rim=pow(1-saturate(abs(dot(normalize(i.n),normalize(i.eye)))),1.5);
    return fixed4(lerp(half3(.74,.45,.19),half3(1,.94,.70),rim),lerp(.44,.88,rim));
   }
   ENDCG
  }
 }
 Fallback Off
}
