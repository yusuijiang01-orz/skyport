Shader "Skyport/GrottoAir" {
 Properties {
  _MineLampA("West support",Vector)=(0,0,0,0)
  _MineLampB("East support",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Blend SrcAlpha One
  ZWrite Off Cull Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;float3 world:TEXCOORD1;};
   v vert(appdata_full a){
    v o;o.world=mul(unity_ObjectToWorld,a.vertex).xyz;o.uv=a.texcoord.xy;o.c=a.color;
    if(o.uv.x>=6&&o.uv.x<8)o.world+=float3(.24*sin(_Time.y*.62+o.world.z),.27*cos(_Time.y*.48+o.world.x),0);
    o.pos=UnityWorldToClipPos(o.world);return o;
   }
   fixed4 frag(v i):SV_Target{
    float2 q=i.uv;float t=_Time.y;
    float dist=distance(_WorldSpaceCameraPos,i.world);
    float a=smoothstep(.95,3,dist)*(1-smoothstep(18,44,dist));
    if(q.x<1.5){
     float u=q.x*2-1;
     a*=pow(saturate(1-u*u),3)*sin(q.y*3.14159)*(.65+.16*sin(47*q.x)+.13*sin(68*q.x+t*.27));
    }else if(q.x<3.5){
     float s=q.x-2;
     float f=sin(s*145+sin(q.y*16+t*6)+cos(s*32))*.19+sin(s*59+sin(q.y*6+t*3))*.22;
     a*=sin(s*3.14159)*(.52+f*.75+.11*sin(q.y*53+t*8+s*24));
    }else if(q.x>=8){
     float f=sin(q.y*13-t*5+i.world.x*4)*.11+sin(t*3+i.world.x*16)*.08;
     float u=abs(q.x-8.5+f*q.y);
     float plume=saturate(1-q.y-1.94*u+.08*cos(q.y*24+t*8));
     a*=plume*plume*2.7;
     i.c.rgb=lerp(float3(1,.17,.025),float3(1,.8,.14),plume*plume);
    }else{
     float2 p=float2(frac(q.x),q.y)*2-1;
     a*=pow(saturate(1-dot(p,p)),3);
     if(q.x>=6)a*=.6+.4*sin(i.world.z*8+t*2);
    }
    return fixed4(i.c.rgb,a*i.c.a);
   }
   ENDCG
  }
 }
}