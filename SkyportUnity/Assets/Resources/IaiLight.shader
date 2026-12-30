Shader "Port/WPN017/Threads" {
 Properties { _Ghost ("Silhouette opacity",Float)=-1 }
 SubShader {
  Tags {"Queue"="Transparent+12" "RenderType"="Transparent"}
  ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha One
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Ghost;
   struct Input { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
   struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
   Output vert(Input i){
    Output o;
    o.pos=UnityObjectToClipPos(i.p);
    o.uv=i.uv;
    o.c=i.c;
    if(_Ghost>=0){
     float3 n=UnityObjectToWorldNormal(i.n);
     float rim=1-abs(dot(n,normalize(WorldSpaceViewDir(i.p))));
     o.c=float4(.33,.69,.95,_Ghost*(.18+.82*rim*rim));
     o.uv=0;
    }
    return o;
   }
   fixed4 frag(Output i):SV_Target{
    half side=saturate(abs(i.uv.x));
    half falloff=(1-side)*(1-side);
    half wire=1-smoothstep(.0,.20,side);
    half core=i.uv.y;
    return half4(lerp(i.c.rgb,half3(.92,.985,1),wire*core),
                 i.c.a*lerp(falloff,.27*falloff+.73*wire,core));
   }
   ENDCG
  }
 }
}
