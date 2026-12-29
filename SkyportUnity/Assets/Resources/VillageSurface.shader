Shader "Port/VillageSurface" {
 Properties { _VillageColor("Color atlas",2D)="white"{} _VillageSurface("Normal and roughness atlas",2D)="bump"{} _LinenColor("Linen color",2D)="white"{} _LinenSurface("Linen normal and roughness",2D)="bump"{} }
 SubShader { Tags { "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
 Pass { Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "Headland/Surface.cginc"
 sampler2D _VillageColor,_VillageSurface,_LinenColor,_LinenSurface,_Hills,_Actors;
 float4 _HillsRect,_NearRect,_SunOffset;
 float _HarbourDusk;
 struct a {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 detail:TEXCOORD1;};
 struct v {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 color:COLOR;float k:TEXCOORD2;UNITY_FOG_COORDS(3)};
 v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;o.n=UnityObjectToWorldNormal(i.normal);o.color=i.color;o.k=i.detail.x;UNITY_TRANSFER_FOG(o,o.pos);return o;}
 half visibility(sampler2D field,float2 uv,float2 texel,float height){half value=0;[unroll]for(int y=-1;y<=1;y++){[unroll]for(int x=-1;x<=1;x++){float2 q=uv+float2(x,y)*texel*1.05;half weight=(x==0?2:1)*(y==0?2:1);value+=saturate((tex2D(field,q).r-height)*90)*weight;}}return value/16;}
 float2 atlasUV(float2 p,float k){float2 q=float2(fmod(k-1,2),floor((k-1)*.5));return q*.5+(frac(p)*1000+12)/2048;}
 float4 frag(v i):SV_Target {
  ClearSight(i.w,0);
  float3 n=normalize(i.n),base=i.color.rgb;float k=floor(i.k+.5),rough=.88;
  float wet=0;
  if(k==1 && n.y>.72) {
   float2 bump;
   base=OldPaving(i.w.xz,bump,wet);
   n=normalize(n+float3(bump.x,0,bump.y)*.82);
   rough=lerp(.79,.31,wet);
  } else if(k==4) {
   float2 bump;
   float2 xy=abs(n.y)>.62?i.w.zx:float2(i.w.y,i.w.x+i.w.z);
   base=Timber(xy*float2(.36,.38),bump);
   n=normalize(n+float3(bump.y,0,bump.x)*.67);
   rough=.62;
  } else if(k>.5){
   float3 absn=abs(n),t,b;float2 p;
   if(absn.y>=absn.x&&absn.y>=absn.z){p=i.w.xz;t=float3(1,0,0);b=float3(0,0,1);}else if(absn.x>=absn.z){p=i.w.zy;t=float3(0,0,1);b=float3(0,1,0);}else{p=i.w.xy;t=float3(1,0,0);b=float3(0,1,0);}
   // Meter-scaled physical materials; grain follows the world, never the camera.
   float scale=k<1.5?.52:k<2.5?.42:k<3.5?.61:k<5.5?.85:k<6.5?3.8:1.6;float atlasK=k==5?4:k==7?3:min(4,k);
   p*=scale;float2 u=atlasUV(p,atlasK);float2 dx=ddx(p)*(1000.0/2048),dy=ddy(p)*(1000.0/2048);
   float3 tex=tex2Dgrad(_VillageColor,u,dx,dy).rgb;float4 surf=tex2Dgrad(_VillageSurface,u,dx,dy);if(k==6){tex=tex2D(_LinenColor,p).rgb;surf=tex2D(_LinenSurface,p);}rough=surf.a;
   float3 bump=surf.rgb*2-1;float strength=k<1.5?.92:k<2.5?.72:k<3.5?.78:k<5.5?.60:k<6.5?.23:.27;
   n=normalize(n+(t*bump.x+b*bump.y)*strength);
   float luminance=dot(base,float3(.2126,.7152,.0722));
   if(k<1.5)base=tex*lerp(.88,1.10,luminance)*float3(1.04,1,.94);
   else if(k<2.5)base=tex*lerp(1,1.18,luminance);
   else if(k<3.5)base=tex*float3(.86,.88,.90);
   else if(k<4.5)base=tex*lerp(.68,.94,luminance)*float3(1.04,.91,.78);else{float v=dot(tex,float3(.2126,.7152,.0722));base*=k==5?lerp(.68,1.16,v):k==6?lerp(.82,1.13,v):lerp(.75,1.19,v);}
  }
  float3 w=i.w;float2 sun=w.xz+w.y*_SunOffset.xy;float2 uv=(sun-_HillsRect.xy)*_HillsRect.zw+.5;float h=(w.y+2.09)*.0625;
  half shade=visibility(_Hills,uv,float2(1./1536,1./2048),h);shade*=saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*28);
  float2 nearUV=(sun-_NearRect.xy)*_NearRect.zw;float fade=saturate((.5-max(abs(nearUV.x),abs(nearUV.y)))*12);
  if(fade>0)shade=max(shade,visibility(_Actors,nearUV+.5,float2(.00390625,.00390625),h-.002)*fade);
  float3 ld=normalize(_WorldSpaceLightPos0.xyz),vd=normalize(_WorldSpaceCameraPos-w),hd=normalize(ld+vd);float diffuse=saturate(dot(n,ld)),sky=saturate(n.y*.5+.5);
  float3 ambient=lerp(float3(.32,.329,.36),float3(.485,.548,.622),sky);
  float damp=1-smoothstep(3.60,4.27,w.y);
  base*=1-.24*damp*(1-abs(n.y));
  if(k==7)base=lerp(base,tex2D(_Lichen,w.xz*.33).rgb,.46*smoothstep(.36,.83,Patina(w.xz*.55)));
  if(k==6)base=lerp(base,dot(base,float3(.3,.59,.11)).xxx,.195);
  float3 direct=float3(1.02,.844,.637)*diffuse*(1-.94*shade)*CloudCover(w)*_LightColor0.rgb;
  float spec=pow(saturate(dot(n,hd)),lerp(88,7,rough))*pow(1-rough,2)*.38*(1-shade);
  float3 lit=(base*(ambient+direct)+spec+wet*float3(.1,.16,.2)*pow(1-saturate(dot(n,vd)),4))*lerp(float3(1,1,1),float3(.46,.51,.77),_HarbourDusk);
  float4 o=float4(saturate(lit),1);UNITY_APPLY_FOG(i.fogCoord,o);return o;
 }
 ENDCG
 }
 }
 Fallback "Port/Valley"
}
