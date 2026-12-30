Shader "Skyport/NaturalMineLit" {
 Properties{
  _MainTex("Albedo",2D)="white"{}
  _Relief("Normal XY and roughness",2D)="gray"{}
  _ReliefScale("Surface relief",Float)=0
  _WagonLamp("Ore wagon lamp",Vector)=(0,0,0,0)
  _Tint("Tint",Color)=(1,1,1,1)
  _EmissionTint("Emission",Color)=(0,0,0,1)
  _CrystalMode("Crystal optical detail",Float)=0
  _MetalMode("Worn iron",Float)=0
  _PortalZ("North cut",Float)=10000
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
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "../Headland/Surface.cginc"
   #include "../IaiLighting.cginc"
   sampler2D _MainTex,_Relief;
   float4 _MainTex_ST,_Tint,_EmissionTint,_MineLampA,_MineLampB,_WagonLamp;
   float _PortalZ;
   half _MetalMode,_ReliefScale,_CrystalMode,_GroundMode;
   struct appdata{float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 light:COLOR;float distanceFog:TEXCOORD1;float3 world:TEXCOORD2;half3 normal:TEXCOORD3;half4 tangent:TEXCOORD4;};
   v2f vert(appdata v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);
    o.tangent=half4(mul((float3x3)unity_ObjectToWorld,v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
    o.light=v.color.rgb;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.distanceFog=length(UnityObjectToViewPos(v.vertex));return o;
   }
   half Lamp(float4 lamp,float3 p,half3 n){
    float3 delta=lamp.xyz-p;float d2=dot(delta,delta);half fade=saturate(1-d2/14);
    half diffuse=.24+.76*max(0,dot(n,delta*rsqrt(max(d2,.08))));
    return lamp.w*fade*fade*diffuse*.85/(1+d2*.20);
   }
   fixed4 frag(v2f i):SV_Target{
    if(_GroundMode<.5)ClearSight(i.world,0);
    clip(_PortalZ-i.world.z);
    half3 albedo=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
    half3 n=normalize(i.normal);
    half3 viewDir=normalize(_WorldSpaceCameraPos.xyz-i.world);
    half rough=.72;
    half film=0;
    if(_ReliefScale>0){
     half3 sampleN=tex2D(_Relief,i.uv).rgb;
     rough=sampleN.b;
     // Second scale follows the strata across individual soil triangles.
     if(_GroundMode>.5){
      half basin=tex2D(_Relief,i.uv*.29+float2(.31,.14)).b;
      film=1-smoothstep(.44,.68,basin*.76+rough*.24);
     }
     half2 xy=(sampleN.rg*2-1)*_ReliefScale*(1-.67*film);
     half3 t=i.tangent.xyz;
     half3 b=cross(n,t)*i.tangent.w;
     n=normalize(n*sqrt(max(.08,1-dot(xy,xy)))+xy.x*t+xy.y*b);
    }
    if(_GroundMode>.5 && _ScenicGrade>.5){
     float2 uv=i.world.xz*.245;
     float3 rock=tex2D(_Lichen,uv).rgb;
     float2 slope=tex2D(_LichenRelief,uv).rg*2-1;
     float basin=Patina(i.world.xz*.43)+.26*Patina(i.world.xz*2.2);
     half water=smoothstep(.67,.91,basin+.25*(.46-rock.g));
     film=max(film,water);
     half stone=dot(rock,half3(.32,.51,.17));
     albedo=lerp(albedo,stone*half3(.73,.68,.60),.46);
     albedo*=.69+.64*stone;
     n=normalize(n+half3(slope.x,0,slope.y)*lerp(.84,.16,water));
     rough=lerp(rough,.21,water);
    }
    half wagon=Lamp(_WagonLamp,i.world,n);
    half warm=Lamp(_MineLampA,i.world,n)+Lamp(_MineLampB,i.world,n)+wagon*1.45;
    half3 irradiance=max(i.light,half3(.12,.14,.19));
    // Only dirt receives this soft reflected-light lift. Keep original
    // vertex light variation, and avoid making stones blue or uniformly flat.
    if(_GroundMode>.5){
     half l=dot(irradiance,half3(.26,.48,.26));
     irradiance=lerp(irradiance,half3(l,l,l),.58);
     irradiance=max(irradiance,half3(.34,.35,.37));
     float2 wagonFoot=(i.world.xz-_WagonLamp.xz+float2(.486,-.396))*float2(1.7,1.3);
     half contact=saturate(1-dot(wagonFoot,wagonFoot))*_WagonLamp.w;
     albedo*=(1-.21*film)*(1-.68*contact);
    }
    half3 keyDir=normalize(half3(.46,.71,-.49));
    if(_ReliefScale>0){
     irradiance*=.81+.52*saturate(dot(n,keyDir))+.19*(.6-rough);
    }
    half3 c=albedo*(irradiance+half3(1,.53,.23)*warm)+_EmissionTint.rgb;
    if(_ReliefScale>0){
     half grazing=1-saturate(dot(n,viewDir));
     half sheen=.04+.30*film+.09*(1-rough);
     half specular=pow(saturate(dot(n,normalize(viewDir+keyDir))),24);
     c+=half3(.36,.66,.86)*sheen*(specular+.54*grazing*grazing);
     float3 d=_WagonLamp.xyz-i.world;
     half3 hLamp=normalize(viewDir+d*rsqrt(max(.001,dot(d,d))));
     c+=half3(1,.52,.17)*wagon*pow(saturate(dot(n,hLamp)),32)*(.32+film);
    }
    if(_GroundMode>.5 && _ScenicGrade>.5){
     half3 reflection=reflect(-viewDir,n);
     float ripple=Patina(reflection.xz*6+i.world.xz*.064);
     half edge=pow(1-saturate(dot(viewDir,n)),2);
     c+=half3(.2,.49,.63)*film*(.37+.63*ripple)*edge*.69;
     c+=half3(1,.48,.19)*warm*(.093+film*.44)*edge;
    }
    if(_MetalMode>.5){
     half grazing=1-saturate(dot(n,viewDir));
     half polish=pow(saturate(dot(n,normalize(viewDir+keyDir))),38);
     c+=half3(.42,.64,.76)*(.11*grazing*grazing+.26*polish);
    }
    // Opaque, mobile-friendly approximation: existing facets remain real
    // geometry, while growth bands, internal density and view-dependent
    // reflections are continuous in world coordinates across material seams.
    // No transparent sorting, screen grabs, or extra lights/passes.
    if(_CrystalMode>.5){
     float3 p=i.world;half3 view=viewDir;
     half face=saturate(dot(n,view));half edge=1-face;edge=edge*edge;
     bool amber=_CrystalMode>1.5;
     half density=amber?saturate(_Tint.r*.42+_Tint.g*.69):saturate(_Tint.b*.70+_Tint.g*.43);
     float phase=p.y*11.8+p.x*2.6-p.z*1.5;
     half band=sin(phase+sin(p.y*2.1+p.z*1.9)*.65)*.5+.5;
     half hair=1-abs(sin(p.x*26+p.z*19+p.y*1.7));hair=hair*hair*hair*hair;
     half veil=sin(p.y*3.4+p.x*4.2+p.z*2.2)*.5+.5;
     half internalGlow=(.28+.72*band)*(.35+.65*veil);
     half3 body=amber?lerp(half3(.10,.028,.006),half3(.61,.26,.034),density):lerp(half3(.018,.054,.105),half3(.08,.40,.52),density);
     half3 pale=amber?half3(1,.77,.39):half3(.46,.83,.89);
     half3 h=normalize(view+normalize(half3(-.44,.84,.32)));
     half spec=saturate(dot(n,h));spec=spec*spec;spec=spec*spec;spec=spec*spec;spec=spec*spec;
     c=body*(.69+.66*internalGlow)+(amber?half3(.27,.085,.008):half3(.035,.24,.30))*internalGlow*density;
     half split=pow(saturate(dot(n,normalize(view+half3(.81,.47,-.35)))),48);
     c+=(amber?half3(1,.85,.49):half3(.55,.92,1))*split*(.46+.35*band);
     c+=pale*(.30*edge+.22*hair*internalGlow+.67*spec)+half3(.22,.10,.025)*warm;
    }
    half fog=saturate((i.distanceFog-5)*.041);
    c=IaiMineLight(c,i.world,n);
    return fixed4(lerp(c,half3(.069,.143,.181),fog*.66),1);
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}
