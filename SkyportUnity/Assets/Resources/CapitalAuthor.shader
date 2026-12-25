Shader "Port/CapitalAuthor" {
 Properties { _Mode("Author material role",Float)=0 }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
 struct v2f { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; fixed4 color:COLOR; UNITY_FOG_COORDS(2) };
 float _Mode;
 v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.normal=UnityObjectToWorldNormal(v.normal); o.color=v.color; UNITY_TRANSFER_FOG(o,o.pos); return o; }
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 fixed4 frag(v2f i):SV_Target {
 float3 n=normalize(i.normal); float up=saturate(n.y*.5+.5);
 float3 sun=normalize(float3(-.40,.82,-.42)); float l=saturate(dot(n,sun));
 float3 ambient=lerp(float3(.36,.40,.47),float3(.49,.55,.64),up);
 float3 lit=ambient+float3(.48,.44,.36)*l;
 float detail=.89+.13*noise((i.world.xz+i.world.y*float2(.17,.47))*3.1);
 if(_Mode==1)detail=1;
 if(_Mode==2){detail=.89+.16*sin(i.world.x*12+i.world.z*9+_Time.y*2);lit=float3(.78,.93,1.05);}
 fixed4 c=fixed4(i.color.rgb*lit*detail,1);
 UNITY_APPLY_FOG(i.fogCoord,c); return c;
 }
 ENDCG
 }
 }
 FallBack "Diffuse"
}