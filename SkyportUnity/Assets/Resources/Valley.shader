Shader "Port/Valley" {
Properties { _Flash("Impact",Float)=0  _MainTex("Albedo",2D)="white"{} _Mode("Style",Float)=0 }
SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 CGPROGRAM
 #pragma surface surf Sunlit vertex:vert noshadow noforwardadd nolightmap noambient novertexlights
 #pragma target 3.0
 #include "CapitalLocalLights.cginc"
 sampler2D _QuayStone,_QuayWood;
 sampler2D _MainTex, _Hills, _Actors;
 float4 _HillsRect,_NearRect,_SunOffset;

 half visibility(sampler2D field,float2 uv,float2 texel,float height){
  // Compare before averaging so a high branch doesn't bleed through roofs.
  float2 d=texel*.45;
  half4 heights=half4(tex2D(field,uv+d).r,tex2D(field,uv-d).r,tex2D(field,uv+float2(d.x,-d.y)).r,tex2D(field,uv+float2(-d.x,d.y)).r);
  return dot(saturate((heights-height)*90),half4(.25,.25,.25,.25));
 }
 float _Mode, _Flash, _HarbourDusk;
 struct Input {float2 uv_MainTex;float4 color:COLOR;float3 worldPos;float3 worldNormal;};
 void vert(inout appdata_full v){
  if(_Mode==1) v.vertex.x+=v.texcoord.y*.067*(sin(_Time.y*2.9+v.vertex.x+v.vertex.z*.67)+.45*sin(_Time.y*5+v.vertex.z*2.4));
  if(_Mode==2) v.vertex.x+=.045*sin(_Time.y*1.8+v.vertex.x+v.vertex.z);
 }
 half4 LightingSunlit(SurfaceOutput s,half3 lightDir,half3 viewDir,half atten){
  half l=saturate(dot(s.Normal,lightDir));
  half shade=s.Gloss;
  if(_Mode==2) l=.72;
  if(_Mode==1) l=.42+.48*saturate(s.Albedo.g);
  if(_Mode==3) l=.19+.53*smoothstep(.14,.38,l)+.23*smoothstep(.7,.96,l);
  half sky=saturate(s.Normal.y*.5+.5);
  half3 ambient=lerp(half3(.33,.345,.415),half3(.48,.56,.69),sky);
  half3 lit=ambient+half3(.79,.635,.395)*l*(1-.88*shade);
  half edge=1-saturate(dot(s.Normal,viewDir));
  half rim=edge*edge*edge;
  if(_Mode==3)lit=lerp(lit,half3(1,.987,1),.38)+half3(.36,.3,.21)*rim*(1-.74*shade);
  if(_Mode==4)lit=lerp(half3(1,.99,.97),half3(.49,.64,.8),shade);
  if(_Mode==5)lit=half3(.98,.96,.97)+l*.045;
  lit*=lerp(half3(1,1,1),half3(.46,.51,.77),_HarbourDusk);
  if(_Mode==6)lit=lerp(half3(.46,.62,.78),half3(1.6,1.25,1),_HarbourDusk);
  return half4(s.Albedo*lit+_Flash*half3(1,.83,.48),1);
 }
 float hash(float2 p){return frac(52.982*frac(dot(p,float2(.06711,.005837))));}
 float noise(float2 p){
  float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
  return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
 }
 void surf(Input IN,inout SurfaceOutput o){
  fixed4 tex=tex2D(_MainTex,IN.uv_MainTex);
  if(_Mode==2)clip(tex.a-.46);
  o.Albedo=IN.color.rgb*tex.rgb;
  if(_Mode==3)o.Emission=o.Albedo*CapitalLocalFill(IN.worldPos,normalize(IN.worldNormal));
  float3 w=IN.worldPos;
  float2 sun=w.xz+w.y*_SunOffset.xy;
  float2 uv=(sun-_HillsRect.xy)*_HillsRect.zw+.5;
  float h=(w.y+2.09)*.0625;
  half shade=visibility(_Hills,uv,float2(1./1536,1./2048),h);
  shade*=saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*28);
  if(_Mode==2)shade*=.52;
  float2 nearUV=(sun-_NearRect.xy)*_NearRect.zw;
  float fade=saturate((.5-max(abs(nearUV.x),abs(nearUV.y)))*12);
  if(_Mode!=3 && fade>0){
   half actor=visibility(_Actors,nearUV+.5,float2(.00390625,.00390625),h-.002);
   shade=max(shade,actor*fade);
  }
  o.Gloss=shade;
  if(_Mode==0||_Mode==7){
   if(_Mode==0&&w.z< -5 && w.y>3.63 && w.y<3.75){
    half3 stone=tex2D(_QuayStone,w.xz*.235).rgb;
    half3 wood=tex2D(_QuayWood,w.zx*float2(.24,.54)).rgb;
    half planks=step(12.8,w.x)+step(w.z,-49)*step(abs(w.x),4);
    o.Albedo*=.56+.77*lerp(stone,wood,saturate(planks));
   }
   float2 st=(IN.worldPos.xz+IN.worldPos.y*float2(.18,1.18));
   float m=noise(st*3.4)*.42+.125+noise(st*.62)*.12;
   if(_Mode==7)o.Albedo*=.88+m*.30;
   else o.Albedo*=lerp(.645+m,.883+m*.36,saturate((-w.z-5)*.5));
  }
  if(_Mode==4){
   float2 p=IN.worldPos.xz;
   float ripple=sin(p.y*30+sin(p.x*2+_Time.y*1.78)*1.3+_Time.y*2.4);
   o.Albedo*=half3(.75,.91,1)+.07*sin(p.x*1.7+p.y*.7);
   o.Albedo+=.36*smoothstep(.91,1,ripple)*smoothstep(.43,.96,sin(p.x*3.8+p.y*23+_Time.y*1.35));
  }
 }
 ENDCG
}
Fallback "Diffuse"
}
