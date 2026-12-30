Shader "Port/Winterlight" {
 Properties { _Fire("Flame",Float)=0 }
 SubShader {
  Tags{"Queue"="Transparent+5" "RenderType"="Transparent"}
  Cull Off ZWrite Off Blend One One
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Fire;
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half3 c:COLOR;};
   Out vert(appdata_full a){Out o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;o.c=a.color.rgb;return o;}
   float hash21(float2 k){
    float3 v=frac(k.xyx*.1031);
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
   }
   float noise2(float2 p){
    float2 i=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
   }
   half4 frag(Out i):SV_Target{
    float2 q=i.uv*2-1;
    float t=_Time.y;
    if(_Fire>.5){
     float y=i.uv.y,x=q.x;
     // Advect two scales of combustion noise at different velocities to break up
     // the plume. Sparks rise separately, slowing and fading above the logs.
     float2 p=float2(x*4.6,y*3.5-t*3.2);
     p.x+=y*(1.36*noise2(p*.63)-.68)+.14*sin(7*y-3.5*t);
     float curl=noise2(p*float2(1.3,.64));
     float tongues=noise2(p*float2(2.21,1.07)+curl);
     float ridges=noise2(p*float2(4.7,2.6)+float2(1.3*curl,-t));
     float fire=.33+.54*curl+.22*tongues+.095*ridges;
     float d=fire*(1-.77*x*x)-y*1.14;
     half3 c=float3(.85,.113,.008)*smoothstep(-.066,.05,d);
     c+=float3(.74,.42,.033)*smoothstep(.003,.24,d);
     c+=float3(.68,.59,.41)*smoothstep(.2,.54,d);
     c*=.78+.34*ridges;
     float2 ember=float2(x*11+sin(y*5-t*1.6)*.45,y*6-t*2.9);
     float2 emberPoint=frac(ember)-.5;
     float spark=saturate((hash21(floor(ember))-.91)*12)*exp(-dot(emberPoint*float2(82,43),emberPoint));
     c+=float3(1,.53,.1)*spark*(1-y)*3.1;
     return half4(c*smoothstep(0,.09,y)*saturate(6*(1-abs(x)))*saturate(20*(1-y)),1);
    }
    float r=dot(q,q);
    return half4(i.c*(.28*pow(saturate(1-r),4)+.81*exp(-42*r)),1);
   }
   ENDCG
  }
 }
}
