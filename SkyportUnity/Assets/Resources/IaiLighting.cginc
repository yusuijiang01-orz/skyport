#ifndef SKYPORT_IAI_LIGHTING
#define SKYPORT_IAI_LIGHTING
// World-space light shared by Mio, enemies and the surrounding stone.
// Explicitly zeroed at rest and when the blade is unequipped.
float4 _IaiKey;
float _IaiShade;
half3 IaiBounce(float3 p,half3 n) {
 if(_IaiKey.w<=0)return 0;
 float3 d=_IaiKey.xyz-p;
 half f=saturate(1-dot(d,d)*.13);
 half diffuse=saturate(dot(n,d));
 return half3(1,.094,.174)*(.15+.62*diffuse)*f*f*_IaiKey.w;
}
half3 IaiMineLight(half3 color,float3 p,half3 n) {
 return color*(1-_IaiShade*half3(.70,.94,.86))+IaiBounce(p,n);
}
#endif
