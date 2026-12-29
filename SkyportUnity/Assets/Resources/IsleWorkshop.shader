Shader "Port/IsleWorkshop" {
 Properties { _Canopy("Leaves",2D)="white"{} _SealPower("Restored seal",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque"} Cull Off
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "Headland/Surface.cginc"
 sampler2D _Canopy;
 float4 _CapitalSkySun,_CapitalSkyMoon;
 float _CapitalSkyNight,_CapitalSkyTwilight,_SealPower;
 struct v2f {float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;half4 col:COLOR;float2 uv:TEXCOORD2;};
 v2f vert(appdata_full v) {
    v2f o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float phase=_Time.y*1.8+dot(p.xz,float2(.58,.32));
    float2 uv=v.texcoord.xy;
    if(v.color.a<.25){
       float flutter=v.color.a<.15?.075:.16;
       p.xz+=uv.y*flutter*float2(sin(phase),.6*cos(phase*1.4));
    }
    o.pos=UnityWorldToClipPos(p);o.p=p;o.uv=uv;o.col=v.color;
    o.n=UnityObjectToWorldNormal(v.normal);return o;
 }
 half4 frag(v2f i):SV_Target{
    float3 eye=_WorldSpaceCameraPos.xyz-i.p;
    float dist=length(eye);
    if(dist<6)ClearSight(i.p,0);
    half3 v=eye/max(dist,.01);
    half3 key=lerp(_CapitalSkySun.xyz,_CapitalSkyMoon.xyz,step(.64,_CapitalSkyNight));
    half3 n=normalize(i.n);
    n=faceforward(n,-v,n);
    float2 t=i.uv;
    float tag=i.col.a*255;
    half3 c=i.col.rgb;
    half3 spec=0;
    float sheen=0;
    float2 uv=abs(n.y)>.69?i.p.xz:float2(abs(n.x)>abs(n.z)?i.p.z:i.p.x,i.p.y);
    half night=_CapitalSkyNight;
    if(tag<12){
       half4 sampleLeaf=tex2D(_Canopy,t);
       clip(sampleLeaf.a-.48);
       c*=.4+sampleLeaf.g*.96;n=half3(0,1,0);
    }else if(tag<35){
       c*=.62+.55*t.y+.14*abs(t.x-.5);
       n=normalize(n+float3(0,1.37,0));
    }else if(tag<65){
       float d=abs(t.x-.5);
       float border=step(.466,d)+1-smoothstep(.008,.021,abs(.402-d));
       float seam=1-smoothstep(.0,.074,abs(frac(t.y*6+d*2)-.5));
       c=lerp(c,half3(1,.81,.45),saturate(border+.32*seam));
    }else if(tag<98){
       c*=.48+tex2D(_Lichen,uv*.45).rgb*1.07;
    }else if(tag<143){
       float2 grain=uv*float2(.55,.35);
       c*=.5+tex2D(_Oak,grain).rgb*1.47;
       float2 bumps=tex2D(_OakRelief,grain).rg*2-1;
       n=normalize(n+float3(bumps.x,bumps.y,bumps.x)*.31);
    }else if(tag<176){
       sheen=.88;
       c*=.89+.2*saturate(n.y+.4);
    }else if(tag<190){
       c*=.82+tex2D(_Lichen,uv*.46).g*.33;
    }else if(tag<202){
       sheen=.48;
    }else if(tag<217){
       // Raised half-round ribs, a shaded overlap below each course and a
       // wet glazed crest. Suppress subpixel detail at oblique views.
       float2 cell=frac(t);
       float band=sin(6.28318*t.x);
       float amount=1-smoothstep(.08,.52,max(fwidth(t.x),fwidth(t.y)));
       float rise=cos(6.28318*t.x);
       float seam=smoothstep(.0,.13,cell.y);
       c*=1+amount*(.14*rise+.18*seam-.26);
       n=normalize(n+float3(band,.35*(1-seam),band)*.21*amount);
       sheen=.34+.24*rise*amount;
    }else if(tag<232){
       float tick=_Time.y*.027;
       float2 ripples=tex2D(_LichenRelief,i.p.xz*.33+tick).rg+tex2D(_OakRelief,i.p.zx*.62-tick).rg-1;
       n=normalize(half3(ripples.x,.72,ripples.y));
       c=lerp(c,half3(.62,.89,1),.47*pow(1-saturate(dot(n,v)),2));
       sheen=.88;
    }else if(tag<246){
       // Mulberry paper behind recessed lattice, progressively lit at dusk.
       float2 xy=t*float2(4,6);
       float2 frame=abs(frac(xy)-.5);
       float bar=smoothstep(.418,.47,max(frame.x,frame.y));
       float ornament=step(.47,abs(frac((xy.x+xy.y)*.5)-.5))*(1-step(.17,t.y));
       float cut=saturate(bar+ornament);
       c=lerp(c*half3(.93,.94,1),half3(.21,.105,.09),cut);
       spec+=c*(.17+.94*night)*(1-cut);
    }
    half3 direct=lerp(half3(.68,.54,.4),half3(.19,.24,.36),night)*saturate(dot(n,key));
    half3 fill=lerp(half3(.4,.42,.5),half3(.75,.83,.91),saturate(n.y*.5+.5));
    fill*=lerp(half3(1,1,1),half3(.42,.54,.76),night);
    direct*=lerp(half3(1,1,1),half3(1,.68,.48),_CapitalSkyTwilight*.7);
    float reflection=pow(saturate(dot(reflect(-key,n),v)),24);
    float rim=pow(1-saturate(dot(v,n)),3);
    spec+=sheen*(reflection*half3(1,.81,.56)+rim*half3(.19,.25,.34));
    c=c*(direct+fill)+spec;
    if(tag>246)c=i.col.rgb*(1+.27*night);
    c=lerp(c,half3(1,.81,.3)*(1.21+.27*sin(_Time.y*3)),_SealPower);
    float fog=max(0,dist-17)*.0056;
    return half4(lerp(unity_FogColor.rgb,c,exp2(-1.4*fog*fog)),1);
 }
 ENDCG
 }
 }
 Fallback Off
}
