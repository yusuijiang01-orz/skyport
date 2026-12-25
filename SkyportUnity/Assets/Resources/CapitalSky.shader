Shader "Port/CapitalSky" {
 Properties {}
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct appdata { float4 vertex:POSITION; };
 struct v2f { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 float4 _CapitalSkySun,_CapitalSkyMoon;
 float _CapitalSkyNight,_CapitalSkyTwilight,_CapitalSkyClock;
 v2f vert(appdata v) {
  v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.dir=mul((float3x3)unity_ObjectToWorld,v.vertex.xyz);return o;
 }
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 fixed4 frag(v2f i):SV_Target {
  float3 d=normalize(i.dir);float y=d.y,up=saturate(y);
  float n=saturate(_CapitalSkyNight),tw=saturate(_CapitalSkyTwilight);
  float3 horizon=lerp(float3(.62,.83,.95),float3(.075,.13,.245),n);
  float3 zenith=lerp(float3(.095,.40,.79),float3(.012,.023,.075),n);
  float3 col=lerp(horizon,zenith,pow(up,.56));
  float sd=dot(d,normalize(_CapitalSkySun.xyz)),md=dot(d,normalize(_CapitalSkyMoon.xyz));
  // Twilight warms the actual solar side, not a camera-attached overlay.
  float horizonGlow=exp(-abs(y-.035)*7.5)*pow(saturate(sd),3);
  col+=float3(.60,.26,.075)*horizonGlow*tw;
  col+=float3(.14,.075,.028)*pow(saturate(sd),20)*(1-n);
  // Wrapped longitude makes the star grid continuous across world north.
  float2 uv=float2(atan2(d.z,d.x)/6.2831853+.5,asin(clamp(y,-1,1))/3.14159265+.5);
  float2 grid=uv*float2(320,160),cell=floor(grid);cell.x=fmod(cell.x+320,320);
  float seed=hash(cell);float2 shift=float2(hash(cell+19.7),hash(cell+43.8))*.52+.24;
  float star=(1-smoothstep(.018,.105,length(frac(grid)-shift)))*step(.965,seed);
  col+=star*float3(.70,.82,1)*n*smoothstep(.015,.20,up);
  // Soft procedural cloud layers evaluated in world directions; wind follows
  // the continuing game clock, never camera rotation. No repeated photo strip.
  float2 cloudP=d.xz/max(.15,y+.20)*2.4+float2(_CapitalSkyClock*.064,_CapitalSkyClock*.027);
  float f=.50*noise(cloudP)+.27*noise(cloudP*2.13+13.1)+.15*noise(cloudP*4.31-8.4)+.08*noise(cloudP*8.41+29.3);
  float cloud=smoothstep(.53,.72,f)*smoothstep(.015,.17,y)*.86;
  float cloudShade=smoothstep(.54,.81,f);float3 cloudCol=lerp(lerp(float3(.67,.78,.87),float3(.99,.98,.95),cloudShade),float3(.11,.16,.25),n);
  cloudCol=lerp(cloudCol,float3(.96,.57,.35),tw*horizonGlow*.55);
  col=lerp(col,cloudCol,cloud);
  // A 1.7-degree visible sun and a softly cratered moon are independent,
  // antipodal celestial bodies. They pass naturally below the horizon.
  float sunDisk=smoothstep(.99925,.99955,sd)*smoothstep(-.025,.005,_CapitalSkySun.y);
  float moonDisk=smoothstep(.99928,.99962,md)*smoothstep(-.025,.005,_CapitalSkyMoon.y);
  float sunHalo=pow(saturate(sd),85)*smoothstep(-.06,.035,_CapitalSkySun.y)*(1-cloud*.66);
  float moonHalo=pow(saturate(md),100)*smoothstep(-.06,.035,_CapitalSkyMoon.y)*(1-cloud*.7);
  col+=float3(.52,.32,.12)*sunHalo*(1-n*.7)+float3(.08,.12,.22)*moonHalo*n;
  float3 moonDir=normalize(_CapitalSkyMoon.xyz),side=normalize(cross(abs(moonDir.y)>.98?float3(0,0,1):float3(0,1,0),moonDir));
  float2 lunar=float2(dot(d,side),dot(d,cross(moonDir,side)))*78;
  float craters=.72+.28*noise(lunar*3.2+7.1);
  col=lerp(col,float3(1,.94,.72),sunDisk*(1-cloud*.74));
  col=lerp(col,float3(.88,.92,1)*craters,moonDisk*(1-cloud*.74));
  return fixed4(saturate(col),1);
 }
 ENDCG
 }
 }
 Fallback Off
}
