Shader "Port/GrocerPBR" {
 Properties {
  _MainTex("Albedo",2D)="white"{}
  _Surface("Tangent XY, roughness",2D)="gray"{}
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Surface,_Hills,_Actors;
   float4 _SunOffset,_HillsRect,_NearRect;
   half _HarbourDusk;
   struct Vertex {float4 vertex:POSITION; float3 normal:NORMAL; float4 tangent:TANGENT;
                  float2 uv:TEXCOORD0; float4 rect:TEXCOORD1; half4 factor:COLOR;};
   struct Pixel {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 rect:TEXCOORD1;
                 float3 w:TEXCOORD2; half3 n:TEXCOORD3; half4 t:TEXCOORD4; half4 factor:COLOR;
                 UNITY_FOG_COORDS(5)};
   Pixel vert(Vertex v){
    Pixel o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.t=half4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
    o.uv=v.uv;o.rect=v.rect;o.factor=v.factor;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(Pixel i):SV_Target {
    // Cap derivatives to the padded tile border, including across UV repeats.
    float2 uv=i.rect.xy+frac(i.uv)*i.rect.z;
    float2 dx=clamp(ddx(i.uv)*i.rect.z,-.008,.008);
    float2 dy=clamp(ddy(i.uv)*i.rect.z,-.008,.008);
    half3 base=i.factor.rgb;
    #ifdef UNITY_COLORSPACE_GAMMA
     base=LinearToGammaSpace(base);
    #endif
    half rough=i.rect.w;
    half3 n=normalize(i.n);
    if(i.rect.z>0){
     half3 detail=tex2Dgrad(_Surface,uv,dx,dy).rgb;
     half2 xy=(detail.rg*2-1)*i.rect.w;
     half3 t=normalize(i.t.xyz);
     n=normalize(n*sqrt(max(.001,1-dot(xy,xy)))+t*xy.x+cross(n,t)*i.t.w*xy.y);
     half3 scan=tex2Dgrad(_MainTex,uv,dx,dy).rgb;
     // Calibrate the deep brown source to the pier's warm oak in gamma space.
     if(i.rect.x<.1 && i.rect.y<.1){
      #ifdef UNITY_COLORSPACE_GAMMA
       scan=scan*half3(2.37,2.11,1.78);
      #else
       scan=scan*half3(6.64,5.17,3.56);
      #endif
     }
     base*=scan;
     rough=detail.b;
    }
    // Match the pier's static and moving sun maps and dusk cycle.
    float2 projected=i.w.xz+i.w.y*_SunOffset.xy;
    float2 fixedUV=(projected-_HillsRect.xy)*_HillsRect.zw+.5;
    float2 movingUV=(projected-_NearRect.xy)*_NearRect.zw;
    float height=(i.w.y+2.09)*.0625;
    half shade=saturate((tex2D(_Hills,fixedUV).r-height)*90);
    half fade=saturate((.5-max(abs(movingUV.x),abs(movingUV.y)))*12);
    shade=max(shade,fade*saturate((tex2D(_Actors,movingUV+.5).r-height+.002)*90));
    half3 l=normalize(_WorldSpaceLightPos0.xyz);
    half3 v=normalize(_WorldSpaceCameraPos-i.w);
    half3 h=normalize(l+v);
    half nl=saturate(dot(n,l)),nv=saturate(dot(n,v)),nh=saturate(dot(n,h));
    half metal=i.factor.a;
    float a=max(.08,rough*rough),a2=a*a;
    float d=nh*nh*(a2-1)+1;
    float k=(rough+1)*(rough+1)*.125;
    float vis=.25/max(.001,(nv*(1-k)+k)*(nl*(1-k)+k));
    half3 f0=lerp(half3(.04,.04,.04),base,metal);
    half3 fresnel=f0+(1-f0)*pow(1-saturate(dot(h,v)),5);
    half3 spec=min(.68,fresnel*(a2*vis/(UNITY_PI*d*d)));
    half3 sky=lerp(half3(.33,.345,.415),half3(.48,.56,.69),saturate(.5+.5*n.y));
    // Open street bounce fills the awning shade. The fruit sits just above
    // the counter, where the reflected sky is strongest.
    half3 local=mul(unity_WorldToObject,float4(i.w,1)).xyz;
    half counter=saturate(1-abs(local.y-1.15)*1.9);
    half bounce=(.15+.23*counter)*(.62+.38*saturate(n.y+.45));
    sky+=half3(1,.86,.67)*bounce;
    half3 direct=half3(.79,.635,.395)*nl*(1-.88*shade);
    half4 result=half4(base*sky+direct*(base*(1-.5*metal)+spec),1);
    half3 reflected=reflect(-v,n);
    half skyGloss=pow(saturate(dot(reflected,normalize(half3(.68,.70,.21)))),lerp(44,7,rough));
    result.rgb+=half3(.16,.18,.21)*skyGloss*(1-rough)*(.4+.6*counter);
    result.rgb*=lerp(half3(1,1,1),half3(.46,.51,.77),_HarbourDusk);
    UNITY_APPLY_FOG(i.fogCoord,result);
    return result;
   }
   ENDCG
  }
 }
}
