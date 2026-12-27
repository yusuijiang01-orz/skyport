Shader "Hidden/RoomLabFilmAO" {Properties{_MainTex("Source",2D)="white"{} _Exposure("Exposure",Float)=1 _AO("AO",Float)=.65 _Radius("Radius",Float)=.20 _EdgeAA("Edge AA",Float)=0} SubShader{Cull Off ZWrite Off ZTest Always Pass{CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex,_CameraDepthNormalsTexture;float4 _MainTex_TexelSize;float _Exposure,_AO,_Radius;
float3 ViewPos(float2 uv,float depth){float4 p=mul(unity_CameraInvProjection,float4(uv*2-1,1,1));float3 ray=p.xyz/max(abs(p.w),1e-4);return ray*(depth/max(.0001,-ray.z));}
float3 ACES(float3 c){return saturate((c*(2.51*c+.03))/(c*(2.43*c+.59)+.14));}
float4 frag(v2f_img i):SV_Target{
 float2 uv=i.uv;float2 duv=uv;
 #if UNITY_UV_STARTS_AT_TOP
 if(_MainTex_TexelSize.y<0)duv.y=1-duv.y;
 #endif
 float depth;float3 normal;DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,duv),depth,normal);float eye=depth*_ProjectionParams.z;float ao=1;
 if(depth>.0001&&depth<.999){
  float3 center=ViewPos(duv,eye);float2 sr=float2(abs(UNITY_MATRIX_P._m00),abs(UNITY_MATRIX_P._m11))*.5*_Radius/max(.18,eye);float occ=0;
  [unroll] for(int k=0;k<12;k++){
   float a=6.2831853*(k+.5)/12;float r=(k%3==0?.46:(k%3==1?.76:1.0));float2 q=duv+float2(cos(a),sin(a))*sr*r;
   if(all(q>=0)&&all(q<=1)){float sd;float3 sn;DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,q),sd,sn);float3 d=ViewPos(q,sd*_ProjectionParams.z)-center;float dist=length(d);occ+=saturate((dot(normal,d/max(.0001,dist))-.085)*1.6)*(1-smoothstep(_Radius*.55,_Radius,dist));}
  }ao=clamp(1-occ*_AO/4.0,.48,1);
 }
 float3 col=tex2D(_MainTex,uv).rgb;
 #ifdef UNITY_COLORSPACE_GAMMA
 col=GammaToLinearSpace(col);
 #endif
 col=ACES(max(col,0)*ao*_Exposure);float lum=dot(col,float3(.2126,.7152,.0722));col=saturate(lerp(lum.xxx,col,1.10));
 #ifdef UNITY_COLORSPACE_GAMMA
 col=LinearToGammaSpace(col);
 #endif
 return float4(col,1);
}
ENDCG}
 // Browser/mobile: one color sample with filmic exposure, no depth texture or AO taps.
 Pass{CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment fragLite
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _MainTex_TexelSize;float _Exposure,_EdgeAA;
 float Luma(float3 c){return dot(c,float3(.299,.587,.114));}
 float3 EdgeAA(float2 uv,float3 center){
  float2 d=abs(_MainTex_TexelSize.xy);
  float l= Luma(center);
  float nw=Luma(tex2D(_MainTex,uv+d*float2(-1,-1)).rgb),ne=Luma(tex2D(_MainTex,uv+d*float2(1,-1)).rgb);
  float sw=Luma(tex2D(_MainTex,uv+d*float2(-1,1)).rgb),se=Luma(tex2D(_MainTex,uv+d*float2(1,1)).rgb);
  float lo=min(l,min(min(nw,ne),min(sw,se))),hi=max(l,max(max(nw,ne),max(sw,se)));
  if(hi-lo<max(.045,hi*.16))return center;
  float2 dir=float2(-(nw+ne-sw-se),nw+sw-ne-se);
  float reduce=max((nw+ne+sw+se)*.03125,.0078125);
  dir=clamp(dir/(min(abs(dir.x),abs(dir.y))+reduce),-4,4)*d;
  float3 a=.5*(tex2D(_MainTex,uv+dir*(-.1667)).rgb+tex2D(_MainTex,uv+dir*.1667).rgb);
  return lerp(center,a,.82);
 }
 float4 fragLite(v2f_img i):SV_Target{
  float3 col=tex2D(_MainTex,i.uv).rgb;
  if(_EdgeAA>.5)col=EdgeAA(i.uv,col);
  #ifdef UNITY_COLORSPACE_GAMMA
  col=GammaToLinearSpace(col);
  #endif
  col=max(col,0)*_Exposure;
  col=saturate((col*(2.51*col+.03))/(col*(2.43*col+.59)+.14));
  float lum=dot(col,float3(.2126,.7152,.0722));col=saturate(lerp(lum.xxx,col,1.10));
  #ifdef UNITY_COLORSPACE_GAMMA
  col=LinearToGammaSpace(col);
  #endif
  return float4(col,1);
 }
 ENDCG}
} Fallback Off}
