Shader "Port/WPN017/Polished steel" {
 Properties { _Glow ("Saya glint",Range(0,1))=0 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #pragma multi_compile_fog
   struct V { float4 p:POSITION; float3 n:NORMAL; fixed4 c:COLOR; };
   struct F { float4 p:SV_POSITION; float3 n:TEXCOORD0; float3 eye:TEXCOORD1; float3 model:TEXCOORD2; fixed4 c:COLOR; UNITY_FOG_COORDS(3) };
   float _Glow;
   F vert(V i) {
    F o;
    o.p=UnityObjectToClipPos(i.p);
    o.n=UnityObjectToWorldNormal(i.n);
    o.eye=WorldSpaceViewDir(i.p);
    o.model=i.p.xyz;
    o.c=i.c;
    UNITY_TRANSFER_FOG(o,o.p);
    return o;
   }
   fixed4 frag(F i):SV_Target {
    float3 n=normalize(i.n), v=normalize(i.eye), r=reflect(-v,n);
    float metal=smoothstep(.55,.8,i.c.a), gloss=smoothstep(.28,.58,i.c.a);
    float edge=pow(1-saturate(dot(v,n)),3);
    float cloud=exp2(-35*abs(r.y-.33-.17*r.x));
    float sun=pow(saturate(dot(r,normalize(float3(-.37,.72,.57)))),58);
    float grain=sin(dot(i.model,float3(345,2960,77)))*sin(2300*i.model.y);
    float sky=.75+.19*n.y+.16*dot(n,normalize(float3(-.48,.65,.58)));
    float3 albedo=i.c.rgb*(sky+metal*(.19*r.y+.12)+.026*grain);
    float3 spec=lerp(float3(.75,.88,1),i.c.rgb,.58*metal);
    float3 tint=albedo+spec*(.12+.88*gloss)*(.34*cloud+.59*sun+edge*.24);
    float gleam=saturate(1-abs(i.model.z-(1-_Glow)*.83)*6);
    tint+=_Glow*float3(1,.17,.24)*(.09+edge*.30+gleam*gleam*.35)*gloss;
    fixed4 col=fixed4(tint,1);
    UNITY_APPLY_FOG(i.fogCoord,col);
    return col;
   }
   ENDCG
  }
 }
}
