Shader "Port/HarborStreetPBR" {
 Properties{_BaseMap("Source albedo",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _BumpRaw("Normal RGB",2D)="bump"{} _NormalScale("Normal strength",Float)=1 _HasNormal("Normal enabled",Float)=0 _MetalRough("Metal R / smooth A",2D)="black"{} _HasMask("Mask enabled",Float)=0 _RoughMap("Roughness",2D)="white"{} _SeparateRough("Separate roughness",Float)=0 _Metal("Metallic",Range(0,1))=0 _Smooth("Smoothness",Range(0,1))=.2}
 SubShader{Tags{"RenderType"="Opaque" "Queue"="Geometry"} Cull Back
 Pass{Tags{"LightMode"="ForwardBase"} CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Headland/Surface.cginc"
 #include "Lighting.cginc"
 sampler2D _BaseMap,_BumpRaw,_MetalRough,_RoughMap,_Hills,_Actors;float4 _Tint,_HillsRect,_NearRect,_SunOffset;float _NormalScale,_HasNormal,_HasMask,_SeparateRough,_Metal,_Smooth,_HarbourDusk;
 struct a{float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;};
 struct v{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;UNITY_FOG_COORDS(4)};
 v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;o.n=UnityObjectToWorldNormal(i.normal);o.t=float4(UnityObjectToWorldDir(i.tangent.xyz),i.tangent.w*unity_WorldTransformParams.w);o.uv=i.uv;UNITY_TRANSFER_FOG(o,o.pos);return o;}
 half vis(sampler2D field,float2 uv,float2 texel,float h){half z=0;[unroll]for(int y=-1;y<=1;y++){[unroll]for(int x=-1;x<=1;x++){half wt=(x==0?2:1)*(y==0?2:1);z+=saturate((tex2D(field,uv+float2(x,y)*texel*1.05).r-h)*90)*wt;}}return z/16;}
 float4 frag(v i):SV_Target{
  ClearSight(i.w,0);
 float3 base=tex2D(_BaseMap,i.uv).rgb*_Tint.rgb;float3 n=normalize(i.n);float3 t=normalize(i.t.xyz-n*dot(n,i.t.xyz)),b=cross(n,t)*i.t.w;
 if(_HasNormal>.5){float3 q=tex2D(_BumpRaw,i.uv).rgb*2-1;n=normalize(n*max(.1,q.z)+(t*q.x+b*q.y)*_NormalScale);}
 float smooth=_Smooth,metal=_Metal;if(_HasMask>.5){float4 m=tex2D(_MetalRough,i.uv);smooth=m.a;metal=m.r;}if(_SeparateRough>.5)smooth=1-tex2D(_RoughMap,i.uv).r;
 float3 w=i.w;float2 sun=w.xz+w.y*_SunOffset.xy;float2 uv=(sun-_HillsRect.xy)*_HillsRect.zw+.5;float h=(w.y+2.09)*.0625;
 half shade=vis(_Hills,uv,float2(1./1536,1./2048),h+.0035);shade*=saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*28);
 float2 nuv=(sun-_NearRect.xy)*_NearRect.zw;float fade=saturate((.5-max(abs(nuv.x),abs(nuv.y)))*12);if(fade>0)shade=max(shade,vis(_Actors,nuv+.5,float2(.00390625,.00390625),h-.002)*fade);
 float3 ld=normalize(_WorldSpaceLightPos0.xyz),vd=normalize(_WorldSpaceCameraPos-w),hd=normalize(ld+vd);float diffuse=saturate(dot(n,ld)),sky=saturate(n.y*.5+.5);
 float3 ambient=lerp(float3(.40,.43,.48),float3(.57,.62,.68),sky);float3 direct=float3(.67,.63,.56)*diffuse*(1-.68*shade);
 float spec=pow(saturate(dot(n,hd)),lerp(7,88,smooth))*smooth*smooth*.22*(1-shade);float3 tinted=base*(ambient+direct)+spec*lerp(float3(1,1,1),base,metal);
 float4 o=float4(saturate(tinted*lerp(float3(1,1,1),float3(.46,.51,.77),_HarbourDusk)),1);UNITY_APPLY_FOG(i.fogCoord,o);return o;
 }
 ENDCG}
 } Fallback "Port/Valley"
}

