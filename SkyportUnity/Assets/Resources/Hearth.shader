Shader "Port/Hearth" {
 Properties {
  _MainTex("Detail",2D)="white"{}
  _Origin("Room",Vector)=(0,0,0,0)
  _Grain("Grain",Range(0,1))=0
  _Gilt("Gloss",Range(0,1))=0
  _Lit("Tree",Float)=1
 }
 SubShader {
  Tags{"Queue"="Geometry" "RenderType"="Opaque"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float3 _Origin;
   half _Grain,_Gilt,_Lit;
   struct Out {float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; half3 c:COLOR;};
   Out vert(appdata_full a){
    Out o;o.pos=UnityObjectToClipPos(a.vertex);o.p=mul(unity_ObjectToWorld,a.vertex).xyz-_Origin;
    o.n=UnityObjectToWorldNormal(a.normal);o.c=a.color.rgb;return o;
   }
   float sq(float3 a){return dot(a,a);}
   float lamp(float3 n,float3 delta,float width){
    return (.34+.66*saturate(dot(n,normalize(delta))))/(1+sq(delta)*width);
   }
   half4 frag(Out i):SV_Target{
    float3 p=i.p,v=normalize(_WorldSpaceCameraPos.xyz-_Origin-p);
    float3 n=normalize(i.n); if(dot(n,v)<0)n=-n;
    float2 uv=abs(n.y)>.6?p.xz:float2(abs(n.x)>.6?p.z:p.x,p.y);
    half3 albedo=i.c*lerp(1.0,.48+tex2D(_MainTex,uv*.58).rgb*1.18,_Grain);
    float t=_Time.y;
    float3 fire=float3(2.1,.48,-.67)-p;
    float3 candles=float3(2,1.94,-.67)-p;
    float3 tree=float3(1.54,1.43,1.12)-p;
    float3 lantern=float3(-.42,2.57,.08)-p;
    float3 moon=float3(0,1.85,p.z>0?2.73:-2.73)-p;
    float fl=1+.085*sin(9*t)+.055*sin(15*t+.36)+.061*sin(4*t);
    float3 light=float3(.31,.31,.36)*(.88+.20*n.y)
     +float3(.48,.68,1.04)*lamp(n,moon,1.25)
     +float3(1,.47,.15)*lamp(n,fire,3.55)*fl*1.8
     +float3(1,.64,.31)*lamp(n,candles,2.6)*1.22
     +float3(1,.7,.36)*lamp(n,tree,1.8)*_Lit
     +float3(1,.82,.62)*lamp(n,lantern,.42)*1.28;
    float wall=min(3.05-abs(p.x),2.64-abs(p.z));
    float ao=.64+.36*saturate((wall+min(.24,p.y))/.37);
    if(p.y<.18){
     float2 q=p.xz-float2(2.1,1.41);
     ao*=.48+.52*smoothstep(.52,1.12,length(q));
     ao*=.56+.44*smoothstep(-.14,.36,max(1.97-p.x,abs(p.z+.67)-1.05));
     ao*=.6+.4*saturate((wall-.06)*3);
    }
    float3 r=reflect(-v,n);
    half glint=pow(saturate(dot(r,normalize(lantern))),38)+pow(saturate(dot(r,normalize(moon))),28);
    glint+=pow(saturate(dot(r,normalize(candles))),20);
    return half4(ao*light*albedo+_Gilt*(glint*.8+.3*pow(1-saturate(dot(n,v)),3))*float3(1,.9,.68),1);
   }
   ENDCG
  }
 }
}
