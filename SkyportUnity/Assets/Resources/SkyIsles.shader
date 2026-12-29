Shader "Port/SkyIsles" {
 Properties { _Canopy ("Sprigs",2D)="white"{} }
 SubShader { Tags { "RenderType"="Opaque" } Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Headland/Surface.cginc"
 float4 _CapitalSkySun, _CapitalSkyMoon;
 float _CapitalSkyNight, _CapitalSkyTwilight;
 sampler2D _Canopy,_Sward;
 struct f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; half4 col:COLOR; float2 uv:TEXCOORD2; };
 f vert(appdata_full v) {
    f o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    // Alpha codes in the color stream select the surface within a single draw.
    if(v.color.a<.1) p.x+=.086*v.texcoord.y*sin(_Time.y*1.6+p.x+p.z*.41);
    else if(v.color.a<.25) {
       float wind=_Time.y*2.3+p.x*.72+p.z*.29;
       p.xz+=v.texcoord.y*float2(.17*sin(wind),.11*cos(wind*.8));
    }
    if(v.color.a>.82&&v.color.a<.87){
       float phase=v.texcoord.x;
       float cycle=frac(phase+_Time.y*(.082+.052*phase));
       float gust=6.2831853*cycle+phase*18;
       p.x+=sin(gust)*.46+cycle*.79;
       p.z+=cos(gust*2)*.30;
       p.y+=4.1*(1-cycle);
    }
    o.p=p;o.pos=UnityWorldToClipPos(p);o.col=v.color;
    o.n=UnityObjectToWorldNormal(v.normal);o.uv=v.texcoord.xy;
    return o;
 }
 half4 frag(f i):SV_Target {
    half3 n=normalize(i.n);
    float3 eye=_WorldSpaceCameraPos.xyz-i.p;
    float distanceToEye=length(eye);
    half3 v=eye/max(distanceToEye,.01);
    half3 key=lerp(_CapitalSkySun.xyz,_CapitalSkyMoon.xyz,step(.64,_CapitalSkyNight));
    half3 baseColor=i.col.rgb;
    float kind=i.col.a;
    float spec=0;
    if(distanceToEye<6)ClearSight(i.p,0);
    if(kind<.1){
       half4 leaf=tex2D(_Canopy,i.uv);
       clip(leaf.a-.48);
       baseColor*=.44+leaf.g*.87;
       n=half3(0,1,0);
    }else if(kind<.25){
       // Silk vanes. A woven border and a radial gold feather motif.
       float2 t=i.uv;
       float seam=abs(t.x-.5);
       float trim=max(1-smoothstep(.015,.025,abs(seam-.39)),step(.46,seam));
       float chevron=abs(frac(seam*2.6+t.y*6)-.5);
       baseColor=lerp(baseColor,half3(1,.82,.45),saturate(trim+.42*(1-smoothstep(.01,.09,chevron))));
       n=faceforward(n,-v,n);
    }else if(kind<.42){
       float3 a=abs(n);
       float2 uv=a.y>.64 ? i.p.xz : float2(a.x>a.z?i.p.z:i.p.x,i.p.y*1.7);
       half3 rock=tex2D(_Lichen,uv*.128).rgb;
       float2 relief=tex2D(_LichenRelief,uv*.128).xy*2-1;
       baseColor*=.53+rock*1.08;
       n=normalize(n+float3(relief.x,.35*relief.y,relief.y)*.48);
    }else if(kind<.57){
       float2 uv=abs(n.y)>.65 ? i.p.xz : float2(abs(n.x)>abs(n.z)?i.p.z:i.p.x,i.p.y);
       baseColor*=.48+1.5*tex2D(_Oak,uv*float2(.36,.42)).rgb;
    }else if(kind<.72){
       spec=.7*pow(saturate(dot(reflect(-key,n),v)),15)+.32*pow(1-saturate(abs(dot(n,v))),2);
    }
    float horizon=saturate(.5+.5*n.y);
    half3 diffuse=lerp(half3(.42,.49,.58),half3(.72,.80,.87),horizon);
    float direct=saturate(dot(n,key));
    diffuse+=half3(.64,.53,.39)*direct;
    diffuse*=lerp(half3(1,1,1),half3(.32,.47,.73),_CapitalSkyNight);
    diffuse*=lerp(half3(1,1,1),half3(1,.79,.70),_CapitalSkyTwilight*.65);
    half3 c=baseColor*diffuse+spec*half3(1,.76,.41);
    if(kind>.87&&kind<.95){
       float2 ground=i.p.xz;
       half3 stone=tex2D(_Flagstones,ground*.31).rgb;
       half3 grass=tex2D(_Sward,ground*.26).rgb;
       float lane=smoothstep(.23,.84,i.uv.x+(.5-grass.r)*.38);
       half2 slope=tex2D(_PavingRelief,ground*.31).xy*2-1;
       float relief=1+lane*dot(slope,half2(-.4,.53));
       half3 meadow=baseColor.g>.82?half3(.56,.93,.78):(baseColor.r>.84?half3(.91,.88,.50):half3(.48,.75,.88));
       float cloud=.88+.12*tex2D(_Lichen,ground*.094+_Time.y*.009).r;
       c=lerp(grass*meadow,stone*baseColor*1.19,lane)*diffuse*relief*cloud;
    }
    if(kind>.82&&kind<.87)c=baseColor;
    if(kind>.95)c=baseColor*(1.02+.31*_CapitalSkyNight);
    // Retain the silhouette of the suspended districts across the whole bay.
    float d=max(0,distanceToEye-17)*.0056;
    float mist=.15*(1-smoothstep(1,13,i.p.y))*saturate(d*4);
    c=lerp(unity_FogColor.rgb,c,exp2(-1.4*d*d)*(1-mist));
    return half4(c,1);
 }
 ENDCG
 }
 }
 Fallback Off
}
