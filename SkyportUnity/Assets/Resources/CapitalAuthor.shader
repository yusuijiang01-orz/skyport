Shader "Port/CapitalAuthor" {
 Properties { _Mode("Author material role",Float)=0 _CarvedLamp("Native lamp finish",Float)=0 _AuthoredMerchant("Original merchant material palette",Float)=0 _BakedMerchant("Original Cycles atlas",Float)=0 _MerchantBake("Author material and light bake",2D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 Pass {
 Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_fwdbase
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "CapitalLocalLights.cginc"
 struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 material:TEXCOORD0; float2 detail:TEXCOORD1; float2 baked:TEXCOORD2; };
 struct v2f { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; fixed4 color:COLOR; UNITY_FOG_COORDS(2) SHADOW_COORDS(3) float4 appearance:TEXCOORD4; float2 baked:TEXCOORD5; };
 float _Mode,_AuthoredMerchant,_BakedMerchant,_CarvedLamp; sampler2D _MerchantBake;
 float _CapitalSkyNight,_CapitalSkyTwilight;
 float3 WorldTint(){
  return lerp(float3(1,1,1),float3(.43,.50,.74),_CapitalSkyNight)*lerp(float3(1,1,1),float3(1,.86,.72),_CapitalSkyTwilight*.42);
 }
 v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); o.color=v.color; o.appearance=float4(v.material,v.detail); o.baked=v.baked; UNITY_TRANSFER_FOG(o,o.pos); TRANSFER_SHADOW(o); return o; }
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 fixed4 frag(v2f i):SV_Target {
 // Static combined lightmap is already display-mapped and physically lit.
 // A uniform texture branch avoids running the expensive procedural fallback
 // on normally baked pixels, and prevents duplicate direct lighting.
 if(_BakedMerchant>.5){
  fixed3 baked=tex2D(_MerchantBake,i.baked).rgb;
  if(max(baked.r,max(baked.g,baked.b))>.015){fixed4 bakedColor=fixed4(baked*WorldTint()+i.color.rgb*CapitalLocalFill(i.world,normalize(i.normal))+CapitalSourceEmission(i.color.rgb,i.appearance.w,i.world),1);UNITY_APPLY_FOG(i.fogCoord,bakedColor);return bakedColor;}
 }
 float3 n=normalize(i.normal); float up=saturate(n.y*.5+.5);
 float3 sun=normalize(_WorldSpaceLightPos0.xyz); float l=saturate(dot(n,sun));
 float3 ambient=lerp(float3(.25,.31,.39),float3(.43,.51,.59),up);
 if(_AuthoredMerchant>.5){
  // Baked short-range actual geometry ambient occlusion, stored in an
  // otherwise unused alpha channel. Legacy far alpha=1 remains valid.
  ambient=lerp(float3(.48,.44,.38),float3(.71,.69,.65),up)*lerp(.55,1,saturate(i.color.a));
 }
 half visibility=SHADOW_ATTENUATION(i);
 float3 key=_AuthoredMerchant>.5?float3(.83,.76,.66):float3(.99,.83,.63);
 float3 lit=ambient+key*l*lerp(.13,1,visibility);
 // Preserve vertex palette, add subtle scale-appropriate stone/wood grain.
 // No claim that authored PBR textures or metallic maps are yet exported.
 float2 surface=i.world.xz+i.world.y*float2(.17,.47);
 float detail=.89+.14*noise(surface*3.1)+.045*noise(surface*13.0);
 // Distance-filtered, world-aligned fine stone/soil breakup. Keep the
 // actual authored paving blocks, inlays and palette instead of new decals.
 if(_Mode==0&&_AuthoredMerchant<.5){
  float3 b=i.color.rgb;
  float neutrality=1-smoothstep(.09,.28,max(b.r,max(b.g,b.b))-min(b.r,min(b.g,b.b)));
  float stoneWeight=neutrality*smoothstep(.28,.55,dot(b,float3(.299,.587,.114)));
  float grassWeight=smoothstep(.02,.11,b.g-b.r)*smoothstep(.06,.23,b.g-b.b);
  float nearDetail=1-smoothstep(17,50,distance(_WorldSpaceCameraPos,i.world));
  float2 grainP=abs(n.y)>.65?i.world.xz:(abs(n.x)>abs(n.z)?i.world.zy:i.world.xy);
  float fine=noise(grainP*8.0),mottled=noise(grainP*1.3);
  detail*=1+nearDetail*stoneWeight*((fine-.5)*.15+(mottled-.5)*.12);
  detail*=1+grassWeight*((noise(grainP*10.5)-.5)*.28+(mottled-.5)*.15);
 }
 float3 finish=0;
 if(_AuthoredMerchant>.5){
  // Source-authored material properties exported by palette (not heuristic colors).
  // Blender procedural noise is approximated in world space; tone-map direct
  // sunlight below instead of clipping the white limestone to pure white.
  float rough=clamp(i.appearance.x,.12,1),metal=saturate(i.appearance.y);
  // Triplanar grain avoids diagonal smearing on vertical walls. Original
  // Blender variation amplitude is LINEAR; its gamma-display contrast is lower.
  float3 weight=pow(abs(n),4);weight/=max(.0001,weight.x+weight.y+weight.z);
  float grain=dot(weight,float3(noise(i.world.yz*4.5),noise(i.world.xz*4.5),noise(i.world.xy*4.5)));
  detail=1+(grain-.5)*.55*clamp(i.appearance.z,0,.6);
  float3 eye=normalize(_WorldSpaceCameraPos-i.world),h=normalize(sun+eye);
  float gloss=pow(saturate(dot(n,h)),lerp(92,7,rough));
  float3 f0=lerp(float3(.045,.045,.045),i.color.rgb,metal);
  finish=f0*gloss*l*visibility*(1.4-.65*rough)+i.color.rgb*metal*lerp(.14,.32,up);
  finish+=i.color.rgb*clamp(i.appearance.w,0,8)*.16;
  lit*=1-.20*metal;
 }
 if(_CarvedLamp>.5){
  // The lamp mesh has exact fixture-specific colors: only brass/bronze and
  // azure crystal get view-dependent highlights. Stone remains diffuse.
  float3 base=i.color.rgb,view=normalize(_WorldSpaceCameraPos-i.world),h=normalize(sun+view);
  float brass=saturate(1-length(base-float3(196,161,91)/255)*8);
  brass=max(brass,saturate(1-length(base-float3(229,200,137)/255)*8));
  brass=max(brass,saturate(1-length(base-float3(152,114,67)/255)*8));
  float glass=1-step(.022,length(base-float3(78,185,220)/255));
  float spec=pow(saturate(dot(n,h)),26)*l*visibility;
  float rim=pow(1-saturate(dot(n,view)),3);
  finish+=brass*(float3(.95,.70,.31)*(.07+.58*spec)+base*.14*rim);
  finish+=glass*(float3(.62,.87,1)*(.12+.52*spec+.28*rim));
  detail=lerp(detail,1,glass);
 }
 // Gentle highlight rolloff, avoiding an overexposed square on mobile.
 lit/=1+.95*max(0,max(lit.r,max(lit.g,lit.b))-1);
 if(_Mode==1){detail=1;lit=lerp(float3(.58,.65,.73),float3(.90,.94,1),up); }
 if(_Mode==2){detail=.89+.16*sin(i.world.x*12+i.world.z*9+_Time.y*2);lit=float3(.78,.93,1.05);}
 fixed4 c=fixed4(i.color.rgb*lit*detail+finish,1);
 if(_BakedMerchant>.5){
  // The 4K atlas contains actual Blender material response, direct and
  // indirect light from the four author lights + world, already display-mapped.
  // Do not double-light it. Near-black unused chart texels retain the real-time
  // shading fallback rather than drawing unbaked holes.
  fixed3 baked=tex2D(_MerchantBake,i.baked).rgb;
  c.rgb=lerp(c.rgb,baked,smoothstep(.002,.015,max(baked.r,max(baked.g,baked.b))));
 }
 c.rgb=c.rgb*WorldTint()+i.color.rgb*CapitalLocalFill(i.world,n)+CapitalSourceEmission(i.color.rgb,i.appearance.w,i.world);
 UNITY_APPLY_FOG(i.fogCoord,c); return c;
 }
 ENDCG
 }
 Pass {
 Name "ShadowCaster"
 Tags { "LightMode"="ShadowCaster" }
 ZWrite On ZTest LEqual Cull Off
 CGPROGRAM
 #pragma vertex shadowVert
 #pragma fragment shadowFrag
 #pragma multi_compile_shadowcaster
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct shadowOut { V2F_SHADOW_CASTER; };
 shadowOut shadowVert(appdata_base v) { shadowOut o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o); return o; }
 float4 shadowFrag(shadowOut i):SV_Target { SHADOW_CASTER_FRAGMENT(i) }
 ENDCG
 }
 }
 FallBack "Diffuse"
}