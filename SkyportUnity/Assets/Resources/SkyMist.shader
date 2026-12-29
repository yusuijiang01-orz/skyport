Shader "Port/SkyMist" {
 SubShader { Tags { "Queue"="Transparent+8" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Headland/Surface.cginc"
 float _CapitalSkyNight,_CapitalSkyTwilight;
 struct f { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float3 p:TEXCOORD1; half4 col:COLOR; };
 f vert(appdata_full v){
    f o;
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.pos=UnityWorldToClipPos(o.p);o.col=v.color;
    o.uv=float3(v.texcoord.xy,v.color.a);
    return o;
 }
 half4 frag(f i):SV_Target {
    float t=_Time.y;
    float2 uv=i.uv.xy;
    half3 c=i.col.rgb;
    float alpha;
    float d=distance(_WorldSpaceCameraPos,i.p);
    if(i.uv.z>.86){
       // A sheet of fast water, with narrow jets and a slower white rim.
       float2 f=float2(uv.x*4+i.p.x*.14,uv.y*2.3-t*.91+i.p.z*.087);
       float2 flow=tex2D(_Lichen,f*float2(.87,.26)).rg;
       float grit=tex2D(_Lichen,f*float2(1.6,.4)+flow*.15).g;
       float shape=1-smoothstep(.12,.48,abs(uv.x-.5)+.48*(flow.x-.48));
       float filaments=saturate(.5+1.25*(grit-.42)+flow.y-.45);
       alpha=shape*(.19+filaments*.54)*(1-smoothstep(.48,1,uv.y));
       c=lerp(c,half3(.91,.99,1),filaments*.78+uv.y*.21);
    }else{
       float2 p=2*uv-1;
       float rim=saturate(1-dot(p,p));
       if(i.uv.z>.45){
          float billow=tex2D(_Lichen,uv*1.4+float2(-t*.022,t*.034)).r;
          float mist=tex2D(_LichenRelief,uv.yx*1.8+float2(t*.012,t*.03)).g;
          alpha=rim*rim*saturate(billow+mist-.25)*.65;
       }else{
          alpha=rim*rim*rim*(.06+.5*_CapitalSkyNight)*(1+.06*sin(2.7*t+i.p.x));
       }
    }
    c*=lerp(half3(1,1,1),half3(.50,.69,.95),_CapitalSkyNight*step(.45,i.uv.z));
    c=lerp(c,unity_FogColor.rgb,.57*saturate(d/174));
    return half4(c,alpha);
 }
 ENDCG
 }
 }
 Fallback Off
}
