Shader "Skyport/NaturalMineLit" {
 Properties{
  _MainTex("Albedo",2D)="white"{}
  _Tint("Tint",Color)=(1,1,1,1)
  _EmissionTint("Emission",Color)=(0,0,0,1)
  _CrystalMode("Crystal optical detail",Float)=0
  _GroundMode("Weathered mine floor",Float)=0
  _MineLampA("Support lamp A",Vector)=(0,0,0,0)
  _MineLampB("Support lamp B",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags{ "Queue"="Geometry" "RenderType"="Opaque" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 2.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_ST,_Tint,_EmissionTint,_MineLampA,_MineLampB;
   half _CrystalMode,_GroundMode;
   struct appdata{float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 light:COLOR;float distanceFog:TEXCOORD1;float3 world:TEXCOORD2;half3 normal:TEXCOORD3;};
   v2f vert(appdata v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);
    o.light=v.color.rgb;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.distanceFog=length(UnityObjectToViewPos(v.vertex));return o;
   }
   half Lamp(float4 lamp,float3 p,half3 n){
    float3 delta=lamp.xyz-p;float d2=dot(delta,delta);half fade=saturate(1-d2/14);
    half diffuse=.24+.76*max(0,dot(n,delta*rsqrt(max(d2,.08))));
    return lamp.w*fade*fade*diffuse*.85/(1+d2*.20);
   }
   fixed4 frag(v2f i):SV_Target{
    half3 albedo=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
    half3 n=normalize(i.normal);half warm=Lamp(_MineLampA,i.world,n)+Lamp(_MineLampB,i.world,n);
    half3 irradiance=max(i.light,half3(.12,.14,.19));
    // Only dirt receives this soft reflected-light lift. Keep original
    // vertex light variation, and avoid making stones blue or uniformly flat.
    if(_GroundMode>.5){
     half l=dot(irradiance,half3(.26,.48,.26));
     irradiance=lerp(irradiance,half3(l,l,l),.58);
     irradiance=max(irradiance,half3(.34,.35,.37));
     half damp=sin(i.world.x*1.28+sin(i.world.z*.82))*sin(i.world.z*1.63-i.world.x*.55);
     albedo*=.96+.12*damp;
    }
    half3 c=albedo*(irradiance+half3(1,.53,.23)*warm)+_EmissionTint.rgb;
    // Opaque, mobile-friendly approximation: existing facets remain real
    // geometry, while growth bands, internal density and view-dependent
    // reflections are continuous in world coordinates across material seams.
    // No transparent sorting, screen grabs, or extra lights/passes.
    if(_CrystalMode>.5){
     float3 p=i.world;half3 view=normalize(_WorldSpaceCameraPos.xyz-p);
     half face=saturate(dot(n,view));half edge=1-face;edge=edge*edge;
     half density=saturate(_Tint.b*.70+_Tint.g*.43);
     float phase=p.y*11.8+p.x*2.6-p.z*1.5;
     half band=sin(phase+sin(p.y*2.1+p.z*1.9)*.65)*.5+.5;
     half hair=1-abs(sin(p.x*26+p.z*19+p.y*1.7));hair=hair*hair*hair*hair;
     half veil=sin(p.y*3.4+p.x*4.2+p.z*2.2)*.5+.5;
     half internalGlow=(.28+.72*band)*(.35+.65*veil);
     half3 body=lerp(half3(.018,.054,.105),half3(.08,.40,.52),density);
     half3 pale=half3(.46,.83,.89);
     half3 h=normalize(view+normalize(half3(-.44,.84,.32)));
     half spec=saturate(dot(n,h));spec=spec*spec;spec=spec*spec;spec=spec*spec;spec=spec*spec;
     c=body*(.69+.66*internalGlow)+half3(.035,.24,.30)*internalGlow*density;
     c+=pale*(.30*edge+.22*hair*internalGlow+.67*spec)+half3(.22,.10,.025)*warm;
    }
    half fog=saturate((i.distanceFog-10)*.018);
    return fixed4(lerp(c,half3(.035,.08,.14),fog*.55),1);
   }
   ENDCG
  }
 }
 Fallback "Unlit/Texture"
}
