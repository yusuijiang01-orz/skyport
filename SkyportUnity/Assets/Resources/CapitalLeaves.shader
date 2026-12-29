Shader "Port/CapitalLeaves" {
 Properties { _MainTex("Original harbor canopy",2D)="white"{} }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
 Cull Off ZWrite On
 Pass {
 Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Headland/Surface.cginc"
 #include "CapitalLocalLights.cginc"
 sampler2D _MainTex;
 float4 _CapitalSkySun,_CapitalSkyMoon;
 float _CapitalSkyNight,_CapitalSkyTwilight;
 struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;fixed4 color:COLOR;UNITY_FOG_COORDS(2) float3 world:TEXCOORD3;};
 v2f vert(appdata v){v2f o;float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;v.vertex.x+=.045*sin(_Time.y*2.1+w.x*.63+w.z*.29)*v.uv.y;v.vertex.z+=.025*sin(_Time.y*1.7+w.z*.51)*v.uv.y;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.world=w;o.n=UnityObjectToWorldNormal(v.normal);o.color=v.color;UNITY_TRANSFER_FOG(o,o.pos);return o;}
 fixed4 frag(v2f i):SV_Target {
  ClearSight(i.world,0);
  fixed4 leaf=tex2D(_MainTex,i.uv);clip(leaf.a-.46);
  float3 l=normalize(lerp(_CapitalSkySun.xyz,_CapitalSkyMoon.xyz,step(.65,_CapitalSkyNight)));
  half facing=abs(dot(normalize(i.n),l));
  float3 light=lerp(float3(.60,.72,.72),float3(1.12,1.02,.76),smoothstep(.13,.91,facing));
  float3 tint=lerp(float3(1,1,1),float3(.43,.50,.74),_CapitalSkyNight)*lerp(float3(1,1,1),float3(1,.86,.72),_CapitalSkyTwilight*.42);
  fixed4 c=fixed4(leaf.rgb*i.color.rgb*(light*tint+CapitalLocalFill(i.world,normalize(i.n))),1);UNITY_APPLY_FOG(i.fogCoord,c);return c;
 }
 ENDCG
 }
 Pass {
 Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"}
 ZWrite On ZTest LEqual Cull Off
 CGPROGRAM
 #pragma vertex vertShadow
 #pragma fragment fragShadow
 #pragma multi_compile_shadowcaster
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct shadowout {V2F_SHADOW_CASTER;float2 uv:TEXCOORD1;};
 shadowout vertShadow(appdata_base v){shadowout o;o.uv=v.texcoord.xy;TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);return o;}
 float4 fragShadow(shadowout i):SV_Target{clip(tex2D(_MainTex,i.uv).a-.46);SHADOW_CASTER_FRAGMENT(i)}
 ENDCG
 }
 }
 Fallback Off
}
