Shader "Skyport/MineBossLit" {
 Properties {
  _MainTex("Albedo",2D)="white"{}
  _Stone("Stone relief",2D)="gray"{}
  _MineDetail("Mineral finish",Float)=0
  _Tint("Material color",Color)=(1,1,1,1)
  _EmissionTint("Crystal glow",Color)=(0,0,0,1)
  _Flash("Hit flash",Float)=0
  _DeathFade("Defeat dither",Float)=0
  _Broken("Crystal armor fractured",Float)=0
  _RockRelief("Rock normal XY and roughness",2D)="gray"{}
  _RockDetail("Rock relief strength",Float)=0
  _CrystalOptics("Faceted crystal optics",Float)=0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
 #include "../Headland/Surface.cginc"
   #include "../IaiLighting.cginc"
   float4 _IaiDuel;
   sampler2D _MainTex,_Stone,_RockRelief;
   float _MineDetail;
   float4 _MainTex_ST,_Tint,_EmissionTint;
   float _Flash,_Broken,_DeathFade,_RockDetail,_CrystalOptics;
   struct a {float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;};
   struct v {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 view:TEXCOORD2;half4 tangent:TEXCOORD3;};
   v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=TRANSFORM_TEX(i.uv,_MainTex);o.n=UnityObjectToWorldNormal(i.normal);o.tangent=half4(mul((float3x3)unity_ObjectToWorld,i.tangent.xyz),i.tangent.w*unity_WorldTransformParams.w);o.view=_WorldSpaceCameraPos.xyz-mul(unity_ObjectToWorld,i.vertex).xyz;return o;}
   fixed4 frag(v i):SV_Target{
    // Keep the actual opponent solid when the hero crosses behind it.
    float3 world=_WorldSpaceCameraPos.xyz-i.view;
    float2 d=world.xz-_IaiDuel.xz;
    if(_IaiDuel.w<.5||dot(d,d)>2.56)ClearSight(world,1);
    half3 n=normalize(i.n),view=normalize(i.view);
    half3 rock=tex2D(_MainTex,i.uv).rgb;
    half rough=.78;
    if(_RockDetail>0){
     half3 texN=tex2D(_RockRelief,i.uv).rgb;
     rough=texN.b;
     half2 xy=(texN.rg*2-1)*_RockDetail;
     half3 tangent=i.tangent.xyz-n*dot(n,i.tangent.xyz);
     tangent*=rsqrt(max(.0001,dot(tangent,tangent)));
     half3 bitangent=cross(n,tangent)*i.tangent.w;
     n=normalize(n*sqrt(max(.08,1-dot(xy,xy)))+tangent*xy.x+bitangent*xy.y);
    }
    half3 warmDir=normalize(half3(-.48,.85,-.42)),coolDir=normalize(half3(.6,.25,.7));
    half warm=saturate(dot(n,warmDir)),cold=saturate(dot(n,coolDir));
    half rim=pow(1-saturate(dot(n,view)),3);
    half3 c;
    if(_MineDetail>0){
    c=rock*_Tint.rgb*(half3(.30,.34,.43)+warm*half3(.80,.68,.50)+cold*half3(.19,.34,.48));
    c+=_EmissionTint.rgb*(1+_Broken*.65)+rim*half3(.065,.16,.22);if(_MineDetail>0){
     half3 strata=tex2D(_Stone,i.uv*1.32).rgb;
     half vein=smoothstep(.22,.6,strata.g);
     half3 key=normalize(half3(-.72,1,.42));
     half polish=pow(saturate(dot(n,normalize(view+key))),25);
     half facet=saturate((_Tint.b-_Tint.r)*2.1+_EmissionTint.b*1.25);
     half3 base=c*(.74+.62*vein)+rim*half3(.19,.18,.12)+polish*half3(.64,.57,.40);
     half3 quartz=c*half3(.56,1.18,.92)+half3(.38,.82,.71)*(.52*rim+polish+.22*vein);
     base+=half3(.025,.073,.028)*vein*saturate(n.y);
     c=lerp(c,lerp(base,quartz,facet),_MineDetail);
    }
    c=lerp(c,half3(1,.93,.77),saturate(_Flash)*.72);
    }else{
    c=rock*_Tint.rgb*(half3(.30,.34,.43)+warm*half3(.80,.68,.50)+cold*half3(.19,.34,.48));
    if(_RockDetail>0){
     half h=saturate(dot(n,normalize(warmDir+view)));
     // Fine diffuse strata and subtle glints, not a gloss varnish.
     c+=half3(.22,.29,.37)*pow(h,lerp(10,34,1-rough))*(.08+.15*(1-rough))*_RockDetail;
     c*=.93+.13*rough;
    }
    if(_CrystalOptics>.5){
     half coolSpec=pow(saturate(dot(n,normalize(coolDir+view))),30);
     half warmSpec=pow(saturate(dot(n,normalize(warmDir+view))),50);
     // Opaque crystal facets: soft internal tint beneath a sharp light lobe.
     // Keeping opaque depth avoids transparent sorting and additional passes.
     c*=.81+.17*pow(saturate(dot(n,view)),.8);
     c+=_Tint.rgb*rim*.30+half3(.53,.81,1)*(.42*coolSpec+.22*warmSpec);
     c+=half3(.08,.22,.36)*rim*.5;
    }
    c+=_EmissionTint.rgb*(1+_Broken*.65)+rim*half3(.065,.16,.22);c=lerp(c,half3(1,.93,.77),saturate(_Flash)*.72);
    }
    if(_Broken>0 && _CrystalOptics>0){
     float2 uv=i.uv*6;
     float seam=abs(frac(uv.x+.24*abs(frac(uv.y*3)-.5)+uv.y*.35)-.5);
     half fissure=(1-smoothstep(.008,.036,seam))*smoothstep(0,.18,_Broken-frac(uv.y*.35));
     c=lerp(c,half3(1,.48,.16),fissure);
    }
    // One short opaque screen-space dissolve, no blend sorting, texture,
    // extra pass or added particles. Living materials remain fully opaque.
    if(_DeathFade>0){float2 p=floor(i.pos.xy);float threshold=frac(dot(p,float2(.75487766,.56984029)));clip(threshold-_DeathFade);}
    c+=IaiBounce(world,n)*.67;
    return fixed4(c,1);
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}
