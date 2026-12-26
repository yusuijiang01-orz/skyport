#ifndef SKYPORT_CAPITAL_LOCAL_LIGHTS
#define SKYPORT_CAPITAL_LOCAL_LIGHTS
float _CapitalLampNight;
#include "ReliefDistricts.cginc"
float4 _CapitalLampLights[4],_CapitalLampColors[4],_CapitalLampOrigin;
// Exact source fixtures, maximum four nearby contributions. Unshadowed
// approximate local diffuse fill, not additional baked GI or shadow maps.
float3 CapitalLocalFill(float3 world,float3 n) {
 if(_CapitalLampNight<.001)return 0;
 float3 sum=0;
 [unroll] for(int i=0;i<4;i++){
  float3 delta=_CapitalLampLights[i].xyz-world;
  float d2=dot(delta,delta);
  float falloff=saturate(1-d2*_CapitalLampColors[i].w);
  float ndl=.21+.79*saturate(dot(n,delta*rsqrt(max(.04,d2))));
  sum+=_CapitalLampColors[i].rgb*(_CapitalLampLights[i].w*falloff*falloff*ndl/(1+.08*d2));
 }
 return sum*_CapitalLampNight;
}
float3 CapitalSourceEmission(float3 color,float sourceEmission,float3 world) {
 if(_CapitalLampNight<.001)return 0;
 // All 704 original avenue lamp crystal triangles share this exact color
 // and the source anchors at x=+-9.6. Other crystal landmarks retain their
 // own existing palette; only these real fixtures get the avenue boost.
 float3 local=world-_CapitalLampOrigin.xyz;
 float match=1-step(.015,length(color-float3(78,185,220)/255));
 float cap=match*(1-step(.48,abs(abs(local.x)-9.6)));
 if((cap>.5 || (local.x<-45 && local.z>10 && local.z<18)) && !ReliefLit(local))return 0;
 float e=saturate(sourceEmission*1.6);
 return _CapitalLampNight*(color*e*.56+float3(.62,.91,1)*cap*.70);
}
#endif
