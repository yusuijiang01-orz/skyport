Shader "Hidden/Headland/Film" {
 Properties { _MainTex("Scene",2D)="white"{} }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex, _BloomTex, _CanopyAir, _Hills;
 float4 _HillsRect,_SunOffset,_RayRight,_RayUp,_RayFront,_Eye,_ToSun;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _MainTex_TexelSize, _BloomTex_TexelSize;
 float4 _Atmosphere, _LightOnScreen;
 float _IaiIris;
 float lum(half3 c){return dot(c,half3(.2126,.7152,.0722));}
 half3 box4(sampler2D tex,float2 p,float2 d){
    return .25*(tex2D(tex,p-d).rgb+tex2D(tex,p+d).rgb+tex2D(tex,p+float2(d.x,-d.y)).rgb+tex2D(tex,p+float2(-d.x,d.y)).rgb);
 }
 half4 isolate(v2f_img i):SV_Target {
     half3 c=box4(_MainTex,i.uv,_MainTex_TexelSize.xy);
     half peak=max(c.r,max(c.g,c.b));
     return half4(c*smoothstep(.41,.99,lerp(lum(c),peak,.44)),1);
 }
 half4 soften(v2f_img i):SV_Target {
     float2 d=_MainTex_TexelSize.xy;
     return half4(box4(_MainTex,i.uv,d*.81)*.56+box4(_MainTex,i.uv,d*2.45)*.28+
               box4(_MainTex,i.uv,d*4.25)*.16,1);
 }
 float depthAt(float2 uv){ return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv)); }
 // Opposite taps cancel the slope of a continuous wall or ground plane.
 float valley(float2 uv, float2 delta,float z,float bias) {
     float2 gap=z-float2(depthAt(uv+delta),depthAt(uv-delta));
     float2 f=saturate(1-abs(gap)*1.55);
     float2 h=clamp(gap,-.14,.24)*f*f;
     return saturate((h.x+h.y-bias)*12);
 }
 // Short single-scattering integration in the actual projected shadow field.
 // Bound the trace to the visible surface and keep it at quarter resolution.
 half4 airLight(v2f_img i):SV_Target {
    float2 uv=i.uv,screen=i.uv;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
    screen.y=1-uv.y;
    #endif
    float2 r=screen*2-1;
    float3 ray=_RayFront.xyz+_RayRight.xyz*r.x+_RayUp.xyz*r.y;
    float z=min(depthAt(uv),30.0);
    float phase=.74+1.37*pow(saturate(dot(normalize(ray),_ToSun.xyz)),4);
    float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711,.005837))));
    float path=0;
    [unroll] for(int s=0;s<16;s++){
      float d=(s+jitter)*(z/16);
      float3 w=_Eye.xyz+d*ray;
      float2 st=(w.xz+w.y*_SunOffset.xy-_HillsRect.xy)*_HillsRect.zw+.5;
      float h=tex2Dlod(_Hills,float4(st,0,0)).r*16-2.09;
      float light=smoothstep(-.14,.2,w.y-h);
      float mist=1-smoothstep(2.1,9.3,w.y);
      path+=light*mist*smoothstep(.2,2.4,d);
    }
    path*=phase*(z/16)*.037*(1-_Atmosphere.y);
    return half4(path,path,path,1);
 }
 half4 finish(v2f_img i):SV_Target {
     float2 p=i.uv,uv=p;
     #if UNITY_UV_STARTS_AT_TOP
     if (_MainTex_TexelSize.y<0) uv.y=1-uv.y;
     #endif
     float2 pix=abs(_MainTex_TexelSize.xy);
     half3 c=tex2D(_MainTex,p).rgb;
     half3 glow=tex2D(_BloomTex,p).rgb*.41+box4(_BloomTex,p,_BloomTex_TexelSize.xy*1.54)*.59;
     half mine=_Atmosphere.x, night=_Atmosphere.y, dusk=_Atmosphere.z, room=_LightOnScreen.w;
     // Broad, indirect skylight between surfaces. Restrict to a local contact
     // radius and fade with distance to keep thin far-away detail stable.
     float z=0;
     if (_Atmosphere.w>.5) {
       z=depthAt(uv);
       float2 stepXY=pix*clamp(.091*abs(UNITY_MATRIX_P._m11)/(max(1.1,z)*pix.y),2.8,32);
       float bias=.006+.0016*min(z,18);
       float ao=valley(uv,stepXY*float2(.37,.03),z,bias)+valley(uv,stepXY*float2(-.04,.38),z,bias)
               +valley(uv,stepXY*float2(.74,.66),z,bias)+valley(uv,stepXY*float2(.71,-.76),z,bias);
       c*=1-.119*ao*(1-smoothstep(9,27,z));
       // Local edge acuity, without an unsharp silhouette halo.
       half3 soft=box4(_MainTex,p,pix*.95);
       c+=clamp(c-soft,-.044,.044)*.48;
     }
     float2 ss=(uv-.5)*float2(_ScreenParams.x/_ScreenParams.y,1);
     float2 sun=(_LightOnScreen.xy-uv)*float2(_ScreenParams.x/_ScreenParams.y,1);
     float scatter=_LightOnScreen.z*exp2(-dot(sun,sun)*2.55)*(1-night);
     float outdoor=(1-mine)*(1-room);
     half y=lum(c);
     // Muted greens, warm shoulder and a blue-grey toe in the display gamma of this build.
     half leaf=saturate((c.g-max(c.b,c.r))*4);
     c=lerp(y.xxx,c, .94-.14*leaf);
     c+=leaf*half3(.024,-.014,.009);
     c=(c-.4)*1.065+.4;
     c+=half3(.009,.022,.034)*(1-smoothstep(.02,.36,y));
     c*=lerp(half3(1.024,1.002,.961),half3(.964,1.013,1.035),max(mine,night));
     c*=lerp(half3(1,1,1),half3(1.08,1,.91),outdoor*dusk);
     half3 sky=lerp(half3(.73,.802,.835),half3(.98,.68,.46),dusk);
     sky=lerp(sky,half3(.13,.205,.34),night);
     float air=smoothstep(4,37,z)*(1-smoothstep(110,420,z));
     c=lerp(c,lerp(sky,half3(.24,.36,.42),mine),air*(.162+scatter*.17));
     half airLightFactor=tex2D(_CanopyAir,p).r;
     c+=airLightFactor*half3(.39,.334,.225)*(1-saturate(c*.94));
     c+=glow*(.178+mine*.12+night*.13+scatter*.31);
     c+=scatter*half3(.12,.09,.065)*(.3+.7*y);
     c*=1-.125*smoothstep(.27,1.14,dot(ss,ss));
     if(_IaiIris>0){
       float2 radius=(uv-.5)*float2(1.24,1);
       half edge=smoothstep(.31-.18*_IaiIris,.55,dot(radius,radius));
       c*=1-.47*_IaiIris*edge;
     }
     half3 over=max(c-.743,0);
     c=min(c,.743)+over/(1+over*1.51);
     return half4(saturate(c),1);
 }
 ENDCG
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment isolate
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment soften
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment finish
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert_img
 #pragma fragment airLight
 ENDCG
 }
 }
 Fallback Off
}
