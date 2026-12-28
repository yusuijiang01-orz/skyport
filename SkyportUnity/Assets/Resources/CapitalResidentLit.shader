Shader "Port/CapitalResidentLit" {
 Properties { _HarborResident("Harbor lighting",Float)=0 _HarborArtisan("Counter lantern bounce",Float)=0  _MainTex("Original albedo",2D)="white"{} _NormalTex("Original normal RGB",2D)="bump"{} _Tint("Resident color",Color)=(1,1,1,1) }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "CapitalLocalLights.cginc"
   #include "Headland/Surface.cginc"
   sampler2D _MainTex,_NormalTex;
   float4 _MainTex_ST,_Tint;
   float4 _CapitalSkySun,_CapitalSkyMoon;
   float _HarborResident,_HarborArtisan,_HarbourDusk;
   float4 _SunOffset;
   float _CapitalSkyNight,_CapitalSkyTwilight;
   struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;};
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;half3 n:TEXCOORD2;half3 t:TEXCOORD3;half3 b:TEXCOORD4;UNITY_FOG_COORDS(5)};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.t=UnityObjectToWorldDir(v.tangent.xyz);o.b=cross(o.n,o.t)*v.tangent.w*unity_WorldTransformParams.w;UNITY_TRANSFER_FOG(o,o.pos);return o;}
   fixed4 frag(v2f i):SV_Target{
    RevealWalker(i.world);
    half3 albedo=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
    half3 normal=tex2D(_NormalTex,i.uv).rgb*2-1;
    // Use authored normal detail, preserving the original art's soft silhouette.
    half3 n=normalize(i.n+(.42*normal.x)*i.t+(.42*normal.y)*i.b);
    half night=saturate(_CapitalSkyNight);half3 light=normalize(lerp(_CapitalSkySun.xyz,_CapitalSkyMoon.xyz,step(.65,night)));
    if(_HarborResident>.5){
     light=normalize(half3(-_SunOffset.x,1,-_SunOffset.y));
     night=saturate(_HarbourDusk);
    }
    half ndl=saturate(dot(n,light));half sky=saturate(n.y*.5+.5);
    half3 ambient=lerp(half3(.52,.56,.63),half3(.68,.73,.80),sky);
    ambient*=lerp(half3(1,1,1),half3(.53,.60,.82),night);
    half3 key=lerp(half3(.67,.55,.42),half3(.12,.19,.30),night)*ndl;
    key=lerp(key,key*half3(1,.76,.53),_CapitalSkyTwilight*.55);
    half3 fill;
    if(_HarborResident>.5){
     key=half3(.68,.57,.39)*ndl*(1-.84*night);
     fill=half3(.11,.084,.057)*(1-night)*saturate(n.y+.65);
     // Warm low-intensity counter bounce at dusk; no extra dynamic light.
     fill+=half3(.20,.135,.075)*night*_HarborArtisan*(.55+.45*saturate(n.y+.25));
    }else fill=CapitalLocalFill(i.world,n);
    fixed4 result=fixed4(albedo*(ambient+key+fill),1);UNITY_APPLY_FOG(i.fogCoord,result);return result;
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}
