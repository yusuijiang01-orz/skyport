Shader "Port/CapitalAuthor" {
 Properties { _Mode("Author material role",Float)=0 _CarvedLamp("Native lamp finish",Float)=0 _CivicPaving("Civic stone relief",Float)=1 _MasonryFinish("Authored limestone finish",Float)=1 _AuthoredMerchant("Original merchant material palette",Float)=0 _BakedMerchant("Original Cycles atlas",Float)=0 _MerchantBake("Author material and light bake",2D)="white"{} }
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
 #include "Headland/Surface.cginc"
 struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 material:TEXCOORD0; float2 detail:TEXCOORD1; float2 baked:TEXCOORD2; };
 struct v2f { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; fixed4 color:COLOR; UNITY_FOG_COORDS(2) SHADOW_COORDS(3) float4 appearance:TEXCOORD4; float2 baked:TEXCOORD5; };
 float _Mode,_AuthoredMerchant,_BakedMerchant,_CarvedLamp,_CivicPaving,_MasonryFinish; sampler2D _MerchantBake;
 float _CapitalSkyNight,_CapitalSkyTwilight;
 float3 WorldTint(){
  return lerp(float3(1,1,1),float3(.43,.50,.74),_CapitalSkyNight)*lerp(float3(1,1,1),float3(1,.86,.72),_CapitalSkyTwilight*.42);
 }

 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 // Only the two explicit original civic-paving palettes; calculate per vertex.
 // The other authored stone, roofs, lamps, vegetation and merchant bakes stay unchanged.
 float CivicPaver(float3 c) {
  float d=9;
  d=min(d,dot(c-float3(218,215,202)/255,c-float3(218,215,202)/255));
  d=min(d,dot(c-float3(212,212,208)/255,c-float3(212,212,208)/255));
  d=min(d,dot(c-float3(224,222,214)/255,c-float3(224,222,214)/255));
  d=min(d,dot(c-float3(202,205,209)/255,c-float3(202,205,209)/255));
  d=min(d,dot(c-float3(229,224,212)/255,c-float3(229,224,212)/255));
  d=min(d,dot(c-float3(201,206,207)/255,c-float3(201,206,207)/255));
  d=min(d,dot(c-float3(200,199,184)/255,c-float3(200,199,184)/255));
  d=min(d,dot(c-float3(183,189,185)/255,c-float3(183,189,185)/255));
  d=min(d,dot(c-float3(210,209,197)/255,c-float3(210,209,197)/255));
  d=min(d,dot(c-float3(181,188,185)/255,c-float3(181,188,185)/255));
  d=min(d,dot(c-float3(193,195,182)/255,c-float3(193,195,182)/255));
  return 1-step(.00012,d);
 }
 // Match actual shared and Cathedral limestone colors, not unrelated ground or glazing.
 // Vertex colors originate as 8-bit RGB; a single packed RGB comparison
 // avoids repeated vector distances across the city's static meshes.
 float AuthoredPaletteCode(float3 c){return dot(floor(saturate(c)*255+.5),float3(65536,256,1));}
 float AuthoredLimestone(float3 c){
  float id=AuthoredPaletteCode(c);
  return (id==14343643.0||id==13357781.0||id==15066588.0||id==13949403.0||id==14475746.0||id==14605777.0||id==15263193.0||id==13488072.0||id==13685969.0||id==15000281.0||id==14277072.0||id==15394010.0)?1:0;
 }
 // Actual cathedral and sanctuary stained-glass / recessed cobalt palettes.
 float AuthoredGlazing(float3 c){
  float id=AuthoredPaletteCode(c);
  return (id==1854081.0||id==3304094.0||id==4751008.0||id==3690616.0||id==4493215.0||id==11898696.0||id==7969973.0||id==3431296.0||id==4289436.0||id==5147829.0||id==2902896.0||id==6461365.0||id==1523302.0)?1:0;
 }
 // Large scale mineral tones, subdued fine pores. Filter the fine layers
 // on distant facades to avoid introducing new flickering lines.
 float3 LimestoneFinish(float3 world,float3 n,float3 color,float dist){
  float3 w=pow(abs(n),4);w/=max(.001,w.x+w.y+w.z);
  float2 yz=world.yz,xz=world.xz,xy=world.xy;
  float cloud=dot(w,float3(noise(yz*.74),noise(xz*.74),noise(xy*.74)));
  float bands=dot(w,float3(noise(yz*float2(.65,2.5)),noise(xz*1.25),noise(xy*float2(2.5,.65))));
  float pores=dot(w,float3(noise(yz*10.5),noise(xz*10.5),noise(xy*10.5)));
  float fine=(1-smoothstep(15,48,dist))*(1-smoothstep(.12,.55,length(fwidth(world))*10.5));
  float3 mineral=lerp(float3(.94,.93,.91),float3(1.045,1.035,1.005),cloud);
  return color*mineral*(.96+.08*bands)*(1+(pores-.5)*.085*fine);
 }
 // Material role in vertex output: for nonmerchant surfaces only, store the
 // exact palette classification in appearance.z (unused by that branch).
 // Surface relief is a derivative-filtered shader, no new triangles/texture.
 float3 CivicStoneFinish(float2 world,float3 color,float3 sun,float dist){
  float2 tile=world/float2(.78,.52);
  float row=floor(tile.y);tile.x+=fmod(row+1024,2)*.5;
  float2 cid=floor(tile),local=frac(tile)-.5;
  float2 q=abs(local)-float2(.435,.402);
  float sd=length(max(q,0))+min(max(q.x,q.y),0)-.028;
  float aa=max(.012,max(fwidth(tile.x),fwidth(tile.y))*.65);
  float face=1-smoothstep(-aa,aa,sd);
  float bevel=(1-smoothstep(.012,.070,-sd))*face;
  float edgeLight=.5+.5*dot(normalize(local+float2(.00001,0)),normalize(sun.xz+float2(.00001,0)));
  float random=hash(cid);
  float3 body=color*lerp(.91,1.045,random);
  body=lerp(body,body*float3(.91,.89,.85),smoothstep(.57,.96,random)*.19);
  float3 grout=color*float3(.67,.70,.69);
  float3 result=lerp(grout,body,face);
  result*=1+bevel*(edgeLight*.18-.09);
  // Avoid hard fine-line aliasing as the pavers recede.
  float keep=(1-smoothstep(22,64,dist))*(1-smoothstep(.14,.52,aa));
  return lerp(color,result,keep);
 }

 v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); o.color=v.color; o.appearance=float4(v.material,v.detail); if(_Mode==0&&_AuthoredMerchant<.5&&_CarvedLamp<.5){o.appearance.z=_CivicPaving>.5?CivicPaver(v.color.rgb)*step(.90,normalize(o.normal).y):0;o.appearance.x=_MasonryFinish>.5?AuthoredLimestone(v.color.rgb):0;o.appearance.y=_MasonryFinish>.5?AuthoredGlazing(v.color.rgb):0;} o.baked=v.baked; UNITY_TRANSFER_FOG(o,o.pos); TRANSFER_SHADOW(o); return o; }
 fixed4 frag(v2f i):SV_Target {
  ClearSight(i.world,0);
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
 float masonry=_Mode==0&&_AuthoredMerchant<.5&&_CarvedLamp<.5&&_MasonryFinish>.5?step(.88,i.appearance.x):0;
 // Stone in shadow should retain its warm, chalky albedo rather than blue steel.
 ambient=lerp(ambient,lerp(float3(.42,.435,.455),float3(.565,.565,.545),up),masonry);
 if(_AuthoredMerchant>.5){
  // Baked short-range actual geometry ambient occlusion, stored in an
  // otherwise unused alpha channel. Legacy far alpha=1 remains valid.
  ambient=lerp(float3(.48,.44,.38),float3(.71,.69,.65),up)*lerp(.55,1,saturate(i.color.a));
 }
 half visibility=SHADOW_ATTENUATION(i);
 float3 key=_AuthoredMerchant>.5?float3(.83,.76,.66):float3(.99,.83,.63);
 key=lerp(key,float3(.83,.77,.69),masonry);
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
 if(_Mode==0&&_AuthoredMerchant<.5&&_CarvedLamp<.5&&_MasonryFinish>.5&&i.appearance.y>.88){
  // Honor the existing leaded panes and original palette. Add restrained
  // sky-angle reflection and an interior warm/cool gradient, not neon glow.
  float3 view=normalize(_WorldSpaceCameraPos-i.world);
  float rim=pow(1-abs(dot(n,view)),3);
  float3 h=normalize(sun+view);float sheen=pow(saturate(dot(n,h)),42)*l*visibility;
  float variation=.85+.15*noise(i.world.xz*.45+i.world.y*.2);
  finish+=i.color.rgb*(.23+.16*rim)*variation+float3(.40,.57,.77)*(.09*rim+.20*sheen);
  detail=lerp(detail,1,.64);
 }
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
 float3 baseColor=i.color.rgb;
 if(masonry>.5){baseColor=LimestoneFinish(i.world,n,baseColor,distance(_WorldSpaceCameraPos,i.world));detail=lerp(detail,1,.48); }
 if(_Mode==0&&_AuthoredMerchant<.5&&_CarvedLamp<.5&&_CivicPaving>.5&&i.appearance.z>.75)baseColor=CivicStoneFinish(i.world.xz,baseColor,sun,distance(_WorldSpaceCameraPos,i.world));
 // Retain the limestone bond, inlaid gold and baked merchant lighting.
 if(_ScenicGrade>.5 && masonry>.5){
   float2 face=float2(abs(n.x)>abs(n.z)?i.world.z:i.world.x,i.world.y);
   float3 patina=tex2D(_Lichen,face*.196).rgb;
   float2 chisel=tex2D(_LichenRelief,face*.196).rg*2-1;
   float edge=saturate(.65-i.world.y*.108)*(.52+.48*Patina(face*.34));
   baseColor*=.935+.21*patina.g+.115*dot(chisel,float2(.54,.84));
   baseColor=lerp(baseColor,patina*float3(.79,.78,.7),edge*.36);
 }
 if(_ScenicGrade>.5&&_Mode==0&&_AuthoredMerchant<.5&&_CarvedLamp<.5&&_CivicPaving>.5&&i.appearance.z>.75){
   float2 xy=i.world.xz*.22;
   float2 slope=tex2D(_LichenRelief,xy).rg*2-1;
   float3 dust=tex2D(_Lichen,xy).rgb;
   float damp=smoothstep(.53,.92,Patina(i.world.xz*.28)+.063*Patina(xy*14));
   float3 toEye=normalize(_WorldSpaceCameraPos-i.world);
   float3 stoneNormal=normalize(n+float3(slope.x,0,slope.y)*.36);
   baseColor*=(.72+.49*dust.g+.21*dot(slope,sun.xz))*(1-.22*damp);
   finish+=visibility*float3(.83,.81,.7)*pow(saturate(dot(stoneNormal,normalize(toEye+sun))),35)*(.037+.22*damp);
   finish+=float3(.073,.112,.134)*damp*pow(1-saturate(dot(toEye,stoneNormal)),3);
   lit*=CloudCover(i.world);
 }
 fixed4 c=fixed4(baseColor*lit*detail+finish,1);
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