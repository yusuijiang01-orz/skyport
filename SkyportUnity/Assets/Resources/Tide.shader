Shader "Port/ClearTide" {
 Properties { _Spray("Fountain", Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Spray,_HarbourDusk;
   struct v2f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half4 c:COLOR; float2 stream:TEXCOORD1; };
   v2f vert(appdata_full v){
    v2f o;float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.stream=v.texcoord.xy;
    if(_Spray>.5 && v.texcoord.x>1.5){
     float seed=v.texcoord.y;
     float q=frac(v.texcoord.x+_Time.y*2.8+seed*.13);
     float a=seed*2.4;
     p.xz+=float2(sin(a),cos(a))*(.035+.16*q);
     p.y+=.54*q*(1-q);
    }
    if(_Spray<.5)p.y+=.034*sin(p.x*2+p.z+_Time.y*1.6)+.022*cos(p.z*2-_Time.y*1.2);
    o.pos=UnityWorldToClipPos(p);o.p=p;o.c=v.color;return o;
   }
   half4 frag(v2f i):SV_Target{
    float t=_Time.y;
    float2 st=i.p.xz;
    float wave=sin(st.y*18+sin(st.x*4+t)*1.6+t*1.8)+.7*sin(st.x*5-st.y*9-t*1.4);
    float sparkle=smoothstep(1.34,1.68,wave);
    float depth=saturate((st.x-13)*.066);
    half3 c=lerp(i.c.rgb,half3(.14,.66,.89),.15)+wave*.035+sparkle*.52;
    float alpha=lerp(.39,.94,depth)+sparkle*.29;
    if(_Spray>.5){
     float u=i.stream.x;
     float flow=u*34-t*18+i.stream.y*1.87;
     float glint=smoothstep(.16,.98,sin(flow)*.72+.28*sin(flow*2.3));
     c=lerp(half3(.36,.81,.98),half3(.95,1,1),glint*.74+smoothstep(.88,1.0,u)*.25);
     alpha=.48+.15*glint;
    }
    return half4(c*lerp(half3(1,1,1),half3(.56,.58,.84),_HarbourDusk),saturate(alpha));
   }
   ENDCG
  }
 }
}
