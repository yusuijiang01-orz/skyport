Shader "Port/WPN020/Moonwheel" {
 Properties { _Light("Edge radiance",Range(0,1))=0 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   float _Light;
   struct Input {
    float4 p:POSITION;
    float3 n:NORMAL;
    fixed4 c:COLOR;
   };
   struct Varyings {
    float4 p:SV_POSITION;
    float3 normal:TEXCOORD0;
    float3 view:TEXCOORD1;
    float3 local:TEXCOORD2;
    fixed4 c:COLOR;
    float3 light:TEXCOORD3;
    UNITY_FOG_COORDS(4)
   };
   Varyings vert(Input i){
    Varyings o;
    o.p=UnityObjectToClipPos(i.p);
    o.normal=UnityObjectToWorldNormal(i.n);
    o.view=WorldSpaceViewDir(i.p);
    o.light=WorldSpaceLightDir(i.p);
    o.local=i.p.xyz;
    o.c=i.c;
    UNITY_TRANSFER_FOG(o,o.p);
    return o;
   }
   fixed4 frag(Varyings i):SV_Target {
    float3 n=normalize(i.normal),v=normalize(i.view),r=reflect(-v,n);
    float3 l=normalize(i.light+float3(.0001,.0001,0)),h=normalize(v+l);
    float nv=max(.001,saturate(dot(n,v))),nl=saturate(dot(n,l)),nh=saturate(dot(n,h));
    float rim=pow(1-nv,4);
    float metal=smoothstep(.29,.63,i.c.a);
    float polish=smoothstep(.53,.88,i.c.a);
    float pearl=smoothstep(.91,.96,i.c.a);
    // Fine concentric tool marks fade at distance to prevent subpixel shimmer.
    float radial=length(i.local.xy);
    float grain=sin(radial*1700+i.local.z*56)*saturate(1-fwidth(radial)*470);
    float rough=clamp(.77-.29*metal-.265*polish+.026*grain,.19,.83);
    float a2=rough*rough*rough*rough;
    float denom=nh*nh*(a2-1)+1;
    float D=a2/(UNITY_PI*denom*denom);
    float k=(rough+1)*(rough+1)*.125;
    float G=nl*nv/((nl*(1-k)+k)*(nv*(1-k)+k));
    float3 F0=lerp(float3(.04,.04,.04),i.c.rgb,metal);
    float3 F=F0+(1-F0)*pow(1-saturate(dot(h,v)),5);
    float3 sun=((1-metal)*i.c.rgb/UNITY_PI+D*G*F/max(.001,4*nv*nl))*nl*_LightColor0.rgb;
    half4 probe=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,rough*6);
    float3 reflection=DecodeHDR(probe,unity_SpecCube0_HDR);
    float window=exp2(-abs(r.y-.24*r.x+.16*r.z-.35)*(8+19*polish));
    float3 sky=lerp(float3(.37,.53,.88),float3(.99,.95,.84),saturate(.42+.67*r.y));
    float3 base=i.c.rgb*(.76+.16*n.y+.08*n.x+.04*grain);
    base+=sun*.57+(reflection*.36+sky*(.08+window*.62+rim*.43))*(F0+(1-F0)*rim);
    float silver=polish*smoothstep(-.02,.08,i.c.b-i.c.r);
    float border=smoothstep(.278,.316,radial);
    base+=float3(.24,.55,1)*_Light*(.15*border+.57*silver+.05*rim);
    base+=float3(.46,.75,1)*pearl*(.46+_Light);
    fixed4 col=fixed4(base,1);
    UNITY_APPLY_FOG(i.fogCoord,col);
    return col;
   }
   ENDCG
  }
 }
}
