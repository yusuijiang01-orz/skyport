#ifndef SKYPORT_HEADLAND_SURFACE
#define SKYPORT_HEADLAND_SURFACE
sampler2D _Flagstones,_PavingRelief,_WildPaving,_Lichen,_LichenRelief,_Oak,_OakRelief;
float _ScenicGrade;
float ScenicHash(float2 p) {
  float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
  h+=dot(h,h.yzx+33.33);
  return frac((h.x+h.y)*h.z);
}
// Open a feathered line of sight on the camera side only. Preserve the floor
// under the actor and the entire far side (including attack telegraphs).
float4 _SkyportSight;
void ClearSight(float3 world,float actor) {
  if(_SkyportSight.w<.5)return;
  float3 q=world-_SkyportSight.xyz;
  float3 eye=_WorldSpaceCameraPos.xyz-_SkyportSight.xyz;
  float2 axis=eye.xz;
  float inv=rsqrt(max(.001,dot(axis,axis)));
  float d=dot(q.xz,axis)*inv;
  float t=d*inv;
  if(d<.12 || t>1.08 || q.y<.045)return;
  float side=abs(dot(q.xz,float2(-axis.y,axis.x)))*inv;
  float height=q.y-eye.y*t;
  float width=lerp(1.28,.48,actor)+t*(1.05-actor);
  float edge=1-smoothstep(width,width+.40,side);
  float ground=smoothstep(-.18,.025,height)*smoothstep(.045,.20,q.y);
  float fade=edge*ground*smoothstep(.12,.31,d)*(1-smoothstep(2.25,2.95,height));
  if(fade>0){
    float noise=ScenicHash(floor((world.xz+world.y*float2(.37,.91))*167));
    clip(1.001-fade*lerp(1.02,.87,actor)-noise);
  }
}
// Fade only foreground characters. Keep the player's footprint and all combat targets.
float4 _HarborFocus;
void RevealWalker(float3 world) {
   if(_HarborFocus.w<.5)return;
   float2 axis=_WorldSpaceCameraPos.xz-_HarborFocus.xz;
   float len=max(.001,length(axis));
   float2 delta=world.xz-_HarborFocus.xz;
   float d=dot(delta,axis)/len;
   if(d<.64||d>len+.15)return;
   float lateral=abs(dot(delta,float2(axis.y,-axis.x)))/len;
   float fade=smoothstep(.64,1.02,d)*(1-smoothstep(.41,.82,lateral));
   float2 px=floor((world.xz+world.y*float2(.18,.97))*160);
   clip(1.001-fade*1.025-ScenicHash(px));
}
float Patina(float2 p) {
  float2 i=floor(p),a=frac(p);a=a*a*(3-2*a);
  return lerp(lerp(ScenicHash(i),ScenicHash(i+float2(1,0)),a.x),
              lerp(ScenicHash(i+float2(0,1)),ScenicHash(i+1),a.x),a.y);
}
float CloudCover(float3 w) {
  float2 p=w.xz*.093+float2(.012,.006)*_Time.y+w.y*float2(.045,.025);
  return .78+.22*smoothstep(.13,.72,Patina(p)+.35*Patina(p*2.7));
}
float3 OldPaving(float2 world, out float2 relief, out float wet) {
  float2 st=world*.333;
  float var=Patina(world*.248)+.24*Patina(world*1.17);
  st+=.019*float2(Patina(world*.58),Patina(world*.77+8.1));
  float3 tex=tex2D(_Flagstones,st).rgb;
  relief=tex2D(_PavingRelief,st).xy*2-1;
  float3 weather=tex2D(_Lichen,world*.36).rgb;
  wet=smoothstep(.69,.98,var);
  float crack=1-smoothstep(.24,.54,tex.r);
  float moss=saturate((var-.47)*1.53+crack*.53-.2);
  tex=lerp(tex,weather*float3(.71,.83,.60),moss*.67);
  return tex*lerp(float3(1.23,1.19,1.13),float3(.79,.82,.85),saturate(var-.12));
}
float3 Timber(float2 p,out float2 normal) {
   normal=tex2D(_OakRelief,p).xy*2-1;
   return tex2D(_Oak,p).rgb*float3(1.29,1.19,1.09);
}
#endif
