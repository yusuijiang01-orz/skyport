Shader "Port/CapitalSky" {
 Properties{_LunarAlbedo("LRO lunar surface",2D)="gray"{}}
 SubShader{Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct a{float4 vertex:POSITION;};struct v{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 float4 _CapitalSkySun,_CapitalSkyMoon;float _CapitalSkyNight,_CapitalSkyTwilight,_CapitalSkyClock;sampler2D _LunarAlbedo;
 v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.dir=mul((float3x3)unity_ObjectToWorld,i.vertex.xyz);return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+float2(1,1)),f.x),f.y);}
 float fbm(float2 p){return .51*noise(p)+.26*noise(p*2.03+12.7)+.15*noise(p*4.1-7.2)+.08*noise(p*8.17+21.4);}
 float angleTo(float3 d,float3 l){return atan2(length(cross(d,l)),dot(d,l));}
 float disk(float r,float theta){float aa=max(fwidth(theta)*.65,.00035);return 1-smoothstep(r-aa,r+aa,theta);}
 float4 frag(v i):SV_Target {
 float3 d=normalize(i.dir),sun=normalize(_CapitalSkySun.xyz),moon=normalize(_CapitalSkyMoon.xyz);float y=d.y,up=saturate(y),n=saturate(_CapitalSkyNight),tw=saturate(_CapitalSkyTwilight);float sd=dot(d,sun),md=dot(d,moon);
 // Horizon scattering approximated by a continuous altitude gradient, with a warm solar lobe.
 float haze=exp(-up*5.8),horizonSun=exp(-abs(y-.035)*5.9)*pow(saturate(sd),2.7);
 float3 day=lerp(float3(.208,.449,.689),float3(.811,.875,.926),haze);
 float3 night=lerp(float3(.025,.11,.255),float3(.11,.25,.42),haze);
 float3 col=lerp(day,night,n);
 col=lerp(col,float3(.91,.60,.37),saturate(tw*horizonSun*.72));col+=float3(.13,.10,.07)*pow(saturate(sd),7)*(1-n);
 // Fine, randomly bright stellar points in a world-space angular grid.
 float2 uv=float2(atan2(d.z,d.x)/6.2831853+.5,asin(clamp(y,-1,1))/3.14159265+.5);
 float2 grid=uv*float2(540,270),cell=floor(grid);cell.x=fmod(cell.x+540,540);float seed=hash(cell);float2 off=float2(hash(cell+19.7),hash(cell+43.8))*.66+.17;float rad=length(frac(grid)-off);
 float st=exp(-rad*rad/lerp(.00038,.0046,pow(hash(cell+93),5)))*step(.976,seed);
 col+=st*lerp(float3(.40,.58,1),float3(1,.82,.55),hash(cell+2.9))*n*n*smoothstep(.025,.26,up)*.54;
 // Solar disk uses plausible angular diameter (~0.8 degrees, enlarged slightly for gameplay legibility).
 float sa=angleTo(d,sun),sr=.0105,sunVisible=smoothstep(-.012,.005,sun.y);
 float sunDisc=disk(sr,sa)*sunVisible;float limb=sqrt(saturate(1-(sa/sr)*(sa/sr)));
 float warm=saturate(1-sun.y*2.6);
 col+=lerp(float3(.23,.29,.35),float3(.34,.16,.045),warm)*exp(-sa/.067)*sunVisible;
 col+=lerp(float3(.75,.77,.79),float3(.78,.48,.22),warm)*exp(-sa/.018)*sunVisible;
 float3 core=lerp(float3(.98,.99,1),float3(1,.78,.42),warm)*( .91+.09*limb);
 float3 sunSide=normalize(cross(abs(sun.y)>.98?float3(0,0,1):float3(0,1,0),sun));float3 sunNorth=cross(sun,sunSide);float sazim=atan2(dot(d,sunNorth),dot(d,sunSide));float rays=pow(abs(cos(sazim*7+.17)),24)*exp(-sa/.073)*smoothstep(.007,.022,sa)*(1-smoothstep(.12,.22,sa));float raySeed=hash(float2(floor((sazim+3.14159)*7/3.14159),17)); col=lerp(col,float3(1,.99,.96),saturate((exp(-sa/.052)*.53+exp(-sa/.017)*.74+rays*(.07+.10*raySeed))*sunVisible)); col=lerp(col,max(col,core),sunDisc);
 // Lunar sphere intersection, LRO albedo in longitude/latitude, actual solar incidence.
 float ma=angleTo(d,moon),mr=.019;float moonDisk=disk(mr,ma)*smoothstep(-.022,.008,moon.y);
 float3 side=normalize(cross(abs(moon.y)>.98?float3(0,0,1):float3(0,1,0),moon)),north=normalize(cross(moon,side));
 float2 p=float2(dot(d,side),dot(d,north))/sin(mr);float z=sqrt(saturate(1-dot(p,p)));
 float3 surface=normalize(side*p.x+north*p.y-moon*z);
 float illum=saturate(dot(surface,sun)),mu=saturate(z),moonPhase=saturate((1-dot(moon,sun))*.5);
 float2 lunarUV=float2(.5+atan2(p.x,max(.0001,z))/6.2831853,.5+asin(clamp(p.y,-1,1))/3.14159265);
 // Lommel-Seeliger-like lunar regolith response; a soft terminator and restrained earthshine.
 float3 albedo=tex2D(_LunarAlbedo,lunarUV).rgb;
 float light=illum/(illum+mu+.045);float edge=smoothstep(0,.075,illum);float nearFull=pow(moonPhase,12);float3 moonPart=albedo*(.035+2.3*light*edge);float3 moonFull=albedo*1.34+float3(.17,.20,.24);float3 moonCol=lerp(moonPart,moonFull,nearFull);
 moonCol=lerp(moonCol*.78,moonCol,n);moonCol=moonCol*float3(.94,.99,1.08);
 float moonGlow=exp(-ma/.105)*moonPhase*n*smoothstep(-.025,.025,moon.y);
 col+=float3(.105,.26,.45)*moonGlow+float3(.15,.29,.40)*exp(-ma/.034)*moonPhase*n;
 // During daylight the unlit part is not an opaque black sticker; its brightness blends with the atmosphere.
 moonCol=lerp(col*.78,moonCol,smoothstep(.012,.09,illum));float lunarOpacity=moonDisk*lerp(smoothstep(.015,.18,illum)*.88,1,n);
 col=lerp(col,moonCol,lunarOpacity);
 // Two wind-driven, independent cloud layers, composited in front of both astronomical bodies.
 float2 wind=float2(_CapitalSkyClock*.050,_CapitalSkyClock*.023);
 float2 low=d.xz/max(.16,y+.18)*2.6+wind;
 float f=fbm(low);
 float cl=smoothstep(.438,.65,f)*smoothstep(.008,.12,y)*.91;
 float lightEdge=smoothstep(.48,.75,fbm(low+sun.xz*.18));float3 dayCloud=lerp(float3(.60,.69,.78),float3(1.07,1.06,1.02),lightEdge);
 dayCloud=lerp(dayCloud,float3(.94,.58,.35),tw*horizonSun*.65);float3 nightCloud=lerp(float3(.055,.085,.145),float3(.15,.20,.28),moonGlow+lightEdge*.38);
 float3 sunCloudGlow=float3(.60,.60,.56)*exp(-sa/.052)*sunVisible*(1-n);float3 moonCloudGlow=float3(.13,.25,.37)*exp(-ma/.065)*moonPhase*n*(1-.78*moonDisk);float3 cloudFinal=saturate(lerp(dayCloud,nightCloud,n)+sunCloudGlow+moonCloudGlow);float moonThin=lerp(1,.78,n*exp(-ma/.040));col=lerp(col,cloudFinal,cl*moonThin);
 float2 hi=d.xz/max(.20,y+.22)*float2(8,3.6)+wind*.58+float2(13.4,27.6);
 float hif=.64*noise(hi)+.36*noise(hi*2.4+5.6);
 float cirrus=smoothstep(.63,.87,hif)*smoothstep(.16,.48,y)*.31;
 col=lerp(col,lerp(float3(.87,.91,.94),float3(.10,.14,.23),n),cirrus);
 return float4(saturate(col),1);
 }
 ENDCG}
 } Fallback Off
}




