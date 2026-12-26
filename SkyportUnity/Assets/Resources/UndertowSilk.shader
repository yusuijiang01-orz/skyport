Shader "Port/UndertowSilk" {
 SubShader {
  Tags {"Queue"="Transparent+14" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest LEqual
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct InputData { float4 vertex:POSITION; float4 color:COLOR; };
   struct Data { float4 pos:SV_POSITION; float4 uv:COLOR; };
   Data vert(InputData i) {
    Data o; o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.color;return o;
   }
   fixed4 frag(Data i):SV_Target {
    float age=i.uv.r, x=i.uv.g;
    float roll=sin(12*age-5*x)+.45*sin(25*age+9*x);
    float thread=.5+.5*cos(25*x+2.6*roll+11*age);
    float erosion=age*age*(.6+.4*roll);
    float mask=smoothstep(.025,.58,x+.10*roll-erosion);
    float crest=smoothstep(.68,.99,x+.055*roll);
    float froth=smoothstep(.68,1,thread)*smoothstep(.12,.50,x);
    float3 tint=lerp(float3(.015,.13,.32),float3(.02,.78,.82),x);
    tint+=float3(.75,.24,.18)*crest+float3(.24,.19,.10)*froth;
    return fixed4(tint,i.uv.a*mask*(.63+.24*thread+.12*crest));
   }
   ENDCG
  }
 }
}
