Shader "Port/Valley" {
Properties { _CloseProp("Keep close props",Float)=0 _Flash("Impact",Float)=0  _MainTex("Albedo",2D)="white"{} _Mode("Style",Float)=0 _Pasture("Meadow",Float)=0 }
SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 CGPROGRAM
 #pragma surface surf Sunlit vertex:vert addshadow noshadow noforwardadd nolightmap noambient novertexlights
 #pragma target 3.0
 #include "CapitalLocalLights.cginc"
 #include "Headland/Surface.cginc"
 sampler2D _Sward,_Verge,_Bark,_BarkRelief;
 float _Pasture;
 sampler2D _QuayStone,_QuayWood;
 sampler2D _MainTex, _Hills, _Actors;
 float4 _HillsRect,_NearRect,_SunOffset;

 half visibility(sampler2D field,float2 uv,float2 texel,float height){
  // Compare before averaging so a high branch doesn't bleed through roofs.
  float2 d=texel*.45;
  half4 heights=half4(tex2D(field,uv+d).r,tex2D(field,uv-d).r,tex2D(field,uv+float2(d.x,-d.y)).r,tex2D(field,uv+float2(-d.x,d.y)).r);
  return dot(saturate((heights-height)*90),half4(.25,.25,.25,.25));
 }
 float _Mode, _Flash, _HarbourDusk, _CloseProp;
 #include "IaiLighting.cginc"
 struct Input {float2 uv_MainTex;float4 color:COLOR;float3 worldPos;float3 worldNormal;};
 void vert(inout appdata_full v){
  if(_Mode==1||_Mode==8){
    float wind=sin(_Time.y*1.9+v.vertex.x*.9+v.vertex.z*.65)+.32*sin(_Time.y*3+v.vertex.z*2.3);
    v.vertex.x+=v.texcoord.y*(_Mode==8?.019:.055)*wind;
    v.vertex.z+=v.texcoord.y*.021*wind;
  }
  if(_Mode==2) v.vertex.x+=.045*sin(_Time.y*1.8+v.vertex.x+v.vertex.z);
 }
 half4 LightingSunlit(SurfaceOutput s,half3 lightDir,half3 viewDir,half atten){
  half l=saturate(dot(s.Normal,lightDir));
  half shade=s.Gloss;
  if(_Mode==2) l=.72;
  if(_Mode==1) l=.42+.48*saturate(s.Albedo.g);
  if(_Mode==3) l=.125+.88*smoothstep(-.06,.98,l);
  half sky=saturate(s.Normal.y*.5+.5);
  half3 ambient=lerp(half3(.32,.345,.4),half3(.49,.556,.645),sky);
  half3 lit=ambient+half3(.957,.796,.563)*l*(1-.92*shade)*_LightColor0.rgb;
  if(_Mode==1 || _Mode==2 || _Mode==8){
    half transmit=pow(saturate(dot(viewDir,-lightDir)),3);
    lit=half3(.41,.463,.485)+half3(.79,.694,.47)*(1-.82*shade)*(.85+transmit*.39);
    if(_Mode==8) lit=half3(.49,.53,.565)+half3(.72,.64,.58)*(.68+.36*abs(dot(s.Normal,lightDir))+.49*transmit)*(1-.81*shade);
  }
  half edge=1-saturate(dot(s.Normal,viewDir));
  half rim=edge*edge*edge;
  if(_Mode==3){
   half shine=pow(saturate(dot(normalize(viewDir+lightDir),s.Normal)),26);
   half gel=saturate((s.Albedo.g-s.Albedo.r-.27)*4);
   lit=lerp(lit,half3(1,.987,1),.18)+half3(.49,.41,.27)*rim*(1-.64*shade);
   lit+=half3(.9,.94,1)*shine*(.091+.56*gel)*(1-.8*shade);
   lit+=half3(.4,.35,.48)*rim*gel;
  }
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
  if(_Pasture<.5&&(_Mode<2.5||_Mode==6||_Mode==7||_Mode==8))ClearSight(IN.worldPos,0);
  fixed4 tex=tex2D(_MainTex,IN.uv_MainTex);
  if(_Mode==2){
    // Cut close canopy cards out of the camera corridor, including backfaces.
    clip(tex.a-.49);
    float dist=distance(_WorldSpaceCameraPos,IN.worldPos);
    clip(dist-2.22-hash(floor(IN.worldPos.xz*91+IN.worldPos.y*87))*.83);
  }
  o.Albedo=IN.color.rgb*tex.rgb;
  if(_Mode==3&&_CloseProp<.5)RevealWalker(IN.worldPos);
  if(_Mode==3){
   float3 n=normalize(IN.worldNormal);
   o.Emission=o.Albedo*CapitalLocalFill(IN.worldPos,n);
   o.Emission+=IaiBounce(IN.worldPos,n);
  }else o.Albedo*=1-.63*_IaiShade;
  float3 w=IN.worldPos;
  // Only hide the nearby tree parts directly between the chase camera and player.
  if(_Mode==0 && w.z < -5.01 && w.y>4.14 && w.x>3.3 && w.x<15.4)
    clip(distance(_WorldSpaceCameraPos,w)-2.58);
  if(_Mode==8)clip(distance(_WorldSpaceCameraPos,w)-1.45);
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
  if(_Mode==2){
    float y=dot(o.Albedo,half3(.24,.66,.10));
    o.Albedo=lerp(o.Albedo,y*half3(.94,1,.65),.46)*half3(1.025,.836,.91);
    shade*=.78;
  }
  if(_Mode==1)o.Albedo=lerp(o.Albedo,half3(.44,.49,.20),.27)*half3(1.07,.87,1.19);
  if(_Mode!=3 && _Mode!=6)shade=max(shade,1-CloudCover(w));
  o.Gloss=shade;
  if(_Mode==0||_Mode==7){
   if(_Pasture>.5){
    float2 ground=w.xz;
    float3 turf=tex2D(_Sward,ground*.24).rgb;
    float3 track=tex2D(_WildPaving,ground*.273).rgb;
    float3 dirt=tex2D(_Verge,ground*.4).rgb;
    float var=Patina(ground*.92)+.41*Patina(ground*3.7);
    float sand=smoothstep(-.07,.065,o.Albedo.r-o.Albedo.g+var*.107-.06);
    float wetEdge=1-smoothstep(.07,.52,w.y);
    float3 grass=turf*half3(.79,1.035,.55)*(.67+.51*o.Albedo.g);
    float3 road=lerp(track*half3(1.21,1.13,1.05),dirt,smoothstep(.61,1.27,var));
    o.Albedo=lerp(grass,road,sand)*(1-.25*wetEdge);
    float2 b=tex2D(_PavingRelief,ground*.273).xy*2-1;
    o.Albedo*=1+.52*dot(b,float2(-.63,.69))*sand;
   }else if(_Mode==0 && w.z>=-5){
    float3 nn=abs(IN.worldNormal);
    float2 plane=nn.y>.58?w.xz:float2(nn.x>nn.z?w.z:w.x,w.y);
    float3 src=o.Albedo;
    float lum=dot(src,float3(.3,.61,.09));
    float timber=smoothstep(.014,.095,src.r-src.g)*(1-smoothstep(.50,.74,lum));
    float2 barkUV=plane*float2(.54,.29);
    float3 bark=tex2D(_Bark,barkUV).rgb;
    float3 stone=tex2D(_Lichen,plane*.275).rgb;
    float2 slope=tex2D(_LichenRelief,plane*.275).xy*2-1;
    float2 treeSlope=tex2D(_BarkRelief,barkUV).xy*2-1;
    float3 wood=lerp(src*.83,bark*float3(.98,.82,.69)*(.47+1.7*lum),.78);
    if(abs(w.x)<1.9 && w.z>9.22 && w.z<18.83){
      float2 grain;
      wood=Timber(w.xz*float2(.56,.34),grain);
      treeSlope=grain;
    }
    float mask=(1-smoothstep(.025,.21,max(abs(src.r-src.g),abs(src.g-src.b))));
    float3 rock=lerp(src*(.67+.65*stone.r),stone*(.78+.6*lum),mask*.67);
    o.Albedo=lerp(rock,wood,timber)*(1+.57*dot(lerp(slope,treeSlope,timber),float2(-.5,.66)));
   }else if(_Mode==0&&w.z< -5 && w.y>3.63 && w.y<3.75){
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
  if(_Mode==0 && w.x>50 && w.z<4){
   float2 uvRock=(w.xz+w.y*float2(.13,1.04))*.26;
   float3 aged=tex2D(_Lichen,uvRock).rgb;
   o.Albedo=lerp(o.Albedo,aged*.76,.48);
   o.Albedo*=.69+.31*smoothstep(2.65,3.86,w.y);
  }
  if(_Mode==9 && o.Albedo.r<.81 && w.z<50){
   float2 plane=w.z> -28.85?w.xz:w.zx;
   float2 relief;
   float3 plank=Timber((IN.worldNormal.y>.6?plane:float2(w.x+w.z,w.y))*float2(.36,.38),relief);
   o.Albedo=plank*(.62+.62*o.Albedo.r)*(1+.47*dot(relief,float2(-.75,.52)));
  }
  if(_Mode==4){
   float2 p=IN.worldPos.xz;
   float ripple=sin(p.y*30+sin(p.x*2+_Time.y*1.78)*1.3+_Time.y*2.4);
   o.Albedo=lerp(half3(.09,.253,.26),half3(.34,.59,.57),saturate(o.Albedo.r*1.2))+.035*sin(p.x*1.7+p.y*.7);
   float2 rapid=tex2D(_LichenRelief,p*float2(.22,.37)+float2(.075,-.015)*_Time.y).rg*2-1;
   float2 second=tex2D(_LichenRelief,p.yx*float2(.43,.17)+float2(.013,.11)*_Time.y+rapid*.058).gr*2-1;
   float3 v=normalize(_WorldSpaceCameraPos-w);
   float3 n=normalize(float3(.27*(rapid.x+second.x),1,.36*(rapid.y+second.y)));
   float rim=pow(1-saturate(dot(n,v)),3);
   float3 ray=reflect(-v,n);
   float3 reflected=lerp(float3(.14,.226,.183),float3(.63,.79,.88),smoothstep(-.2,.58,ray.y+rapid.y*.33));
   float3 sediment=tex2D(_Lichen,p*.31+rapid*.028).rgb;
   float3 water=lerp(float3(.04,.241,.226),sediment*float3(.36,.744,.72),.64);
   float light=pow(saturate(dot(ray,_WorldSpaceLightPos0.xyz)),82);
   o.Albedo=lerp(water,reflected,.11+.7*rim)*(.96-.44*shade)+light*.88;
   o.Albedo+=.18*smoothstep(.42,.57,rapid.x+second.y*.44)*(1-shade);
  }
 }
 ENDCG
}
Fallback "Diffuse"
}
