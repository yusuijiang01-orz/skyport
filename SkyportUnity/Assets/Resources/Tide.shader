Shader "Port/ClearTide" {
 Properties { _Spray("Fountain", Float)=0 _Offshore("Deep water", Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off Cull Off
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "Headland/Surface.cginc"
   float _Spray,_HarbourDusk,_Offshore;
   float4 _Shoal,_FloatWake,_Creel;
   float4 _CapitalSkySun;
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
    if(_Creel.w>0.5 && i.p.y>_Creel.w-.12 && distance(st,_Creel.xy)<.72){
     float d=length(st-_Creel.xy);
     float2 eddy=tex2D(_LichenRelief,st*.68+float2(-.021,.064)*t).gr*2-1;
     float ripple=sin(46*d-t*4+wave*.41)*saturate(1-_Creel.z*.79)+.8*eddy.x;
     c=lerp(half3(.04,.34,.33),half3(.64,.9,.91),.44+.14*ripple+.22*eddy.y);
     c+=half3(.56,.61,.55)*smoothstep(.43,.79,eddy.x+eddy.y);
     c+=.52*(1-smoothstep(.01,.035,abs(d-_Creel.z*.83)));
     alpha=.38+.10*eddy.y;
    }else if(_Spray<.5 && (st.x>12.6||_Offshore>.5)) {
     depth=max(depth,smoothstep(63,103,-st.y));
     float2 swell=tex2D(_LichenRelief,st*.084+float2(.019,.044)*t).rg*2-1;
     float2 chop=tex2D(_LichenRelief,st.yx*float2(.22,.15)+float2(-.057,.019)*t+swell*.044).gr*2-1;
     float3 v=normalize(_WorldSpaceCameraPos-i.p);
     float3 n=normalize(float3((swell.x+chop.x)*.32,1,(swell.y+chop.y)*.25));
     float3 ray=reflect(-v,n);
     float fresnel=pow(1-saturate(dot(v,n)),3.4);
     float3 sky=lerp(float3(.77,.831,.86),float3(.237,.458,.63),saturate(ray.y*1.65));
     float3 water=lerp(float3(.108,.465,.427),float3(.045,.176,.243),smoothstep(0,1,depth));
     float gloss=pow(saturate(dot(ray,_CapitalSkySun.xyz)),110);
     float crest=smoothstep(.39,.56,swell.y+chop.x*.58);
     float pier=abs(st.y+31)-2.14;
     float coast=_Offshore>.5?20:min(st.x-13,st.x<25?max(pier,0):20);
     float foam=saturate(1-coast*2.4)*smoothstep(.25,.67,Patina(st*3.4+t*.48));
     c=lerp(water,sky,.09+fresnel*.77)+half3(1,.84,.69)*gloss*2.5+foam*.48+crest*.185;
     c*=1-.47*saturate(1-max(0,pier)*1.48)*saturate(26-st.x);
     c+=half3(.07,.092,.08)*sin(st.x*2.+swell.y*10+st.y*1.4)*(1-depth);
     float horizon=smoothstep(54,180,length(_WorldSpaceCameraPos.xz-st));
     c=lerp(c,unity_FogColor.rgb,horizon*.78);
     if(_Offshore>.5)c=lerp(c,unity_FogColor.rgb,smoothstep(183,278,length(_WorldSpaceCameraPos.xz-st)));
     alpha=.86+.14*fresnel;
     if(_Shoal.z>0 && i.p.y<3.25){
      float d=distance(st,_Shoal.xy);
      float pool=1-smoothstep(1.,4.4,d);
      c=lerp(c,half3(.06,.48,.51)+.08*crest+.04*chop.x,pool*.68);
      alpha=lerp(alpha,.42,pool);
      float wavefront=abs(frac(d*2.75-_Time.y*1.38+.154*chop.y)-.5);
      float rings=(1-smoothstep(.015,.06,wavefront))*(1-smoothstep(.04,.88,d))*(.6+.36*swell.x);
      rings+=(1-smoothstep(.53,1.1,_FloatWake.w))*(1-smoothstep(.006,.027,abs(d+.034*swell.x-_FloatWake.w*1.28)));
      c+=half3(.54,.83,.85)*rings*_FloatWake.z;
      alpha=saturate(alpha+.36*rings);
     }
    }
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
