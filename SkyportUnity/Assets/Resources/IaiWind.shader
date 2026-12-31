Shader "Port/WPN017/Storm edge" {
 Properties { _Pulse ("Dark, rush, seconds, strike",Vector)=(0,0,0,0) }
 SubShader {
  Tags { "Queue"="Overlay-10" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
  ZWrite Off ZTest Always Cull Off Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Pulse;
   struct Output {float4 pos:SV_POSITION; float2 xy:TEXCOORD0;};
   Output vert(float4 v:POSITION){
    Output o;
    o.xy=v.xy;
    o.pos=float4(v.x,v.y*_ProjectionParams.x,.1,1);
    return o;
   }
   float hash(float k){
    k=frac(k*.1031); k*=k+33.33;
    return frac(k*(k+k));
   }
   // Spear-shaped streaks race outwards. Each spoke has a different
   // speed, length, starting point and thickness. Keep the center open.
   float wind(float a,float r,float count,float t,float thin){
    float sector=a*count;
    float n=hash(floor(sector)+12);
    float h=hash(floor(sector)+79);
    float phase=frac(t*(2.9+2.4*h)+n);
    float q=r-(.36+.32*h+phase*.93);
    float taper=saturate(1-abs(q)/(.18+.45*n));
    float w=(.03+.29*h*h)*thin*taper;
    float d=abs(frac(sector)-.5+.17*(1-r)*(h-.5));
    float pixel=max(.009,count*.00044);
    float mask=saturate((w-d)/pixel+.45);
    return mask*taper*taper*(.24+.76*n)*smoothstep(0,.18,phase)*(1-smoothstep(.8,1,phase));
   }
   half4 frag(Output i):SV_Target{
    float2 p=i.xy;
    float r=length(p);
    float rim=smoothstep(.38,1.18,r);
    float angle=atan2(p.y,p.x+.00001)*.15915494+.5;
    half dusk=_Pulse.x*(.10+.61*rim);
    half3 light=half3(.032,.006,.026)*dusk;
    if(_Pulse.y>.001 && r>.34){
     float a=angle+.005*r*r;
     float fine=wind(a,r,137,_Pulse.z,.65);
     float broad=wind(a+.14,r,51,_Pulse.z*.87,1.32);
     float white=wind(a-.09,r,116,_Pulse.z*1.17,.43);
     float k=smoothstep(.45,1.04,r)*_Pulse.y;
     light+=k*(fine*half3(.71,.42,.37)+broad*half3(1,.098,.044)+white*half3(.61,.70,.81));
     light+=k*rim*half3(.14,.009,.007);
    }
    light+=_Pulse.w*rim*half3(.115,.016,.028);
    return half4(light,dusk);
   }
   ENDCG
  }
 }
}
