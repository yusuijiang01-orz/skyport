Shader "Port/WPN021/Storm forged metal" {
 Properties { _Charge("Rune energy",Range(0,1))=0 }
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
   float _Charge;
   struct InV {float4 p:POSITION;float3 n:NORMAL;fixed4 c:COLOR;};
   struct OutV {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 v:TEXCOORD1;float3 local:TEXCOORD2;fixed4 c:COLOR;float3 l:TEXCOORD4;UNITY_FOG_COORDS(3)};
   OutV vert(InV i){
    OutV o;o.p=UnityObjectToClipPos(i.p);o.n=UnityObjectToWorldNormal(i.n);
    o.v=WorldSpaceViewDir(i.p);o.l=WorldSpaceLightDir(i.p);o.local=i.p.xyz;o.c=i.c;UNITY_TRANSFER_FOG(o,o.p);return o;
   }
   fixed4 frag(OutV i):SV_Target {
    float3 n=normalize(i.n),v=normalize(i.v),r=reflect(-v,n);
    float metal=smoothstep(.29,.56,i.c.a),fine=smoothstep(.56,.86,i.c.a);
    float grain=sin(dot(i.local,float3(523,2217,355)))*sin(dot(i.local,float3(753,1179,152)));
    float rim=pow(1-saturate(dot(n,v)),3);
    float window=exp2(-abs(r.y-.35+.22*r.z+grain*.011)*(9+29*fine));
    float3 l=normalize(i.l+float3(.0001,.0001,0)),h=normalize(l+v);
    float nl=saturate(dot(n,l)),nv=max(.001,saturate(dot(n,v))),nh=saturate(dot(n,h));
    float rough=clamp(.78-metal*.29-fine*.22+grain*.036,.20,.9);
    float a2=rough*rough*rough*rough, denom=nh*nh*(a2-1)+1;
    float D=a2/(UNITY_PI*denom*denom);
    float k=(rough+1)*(rough+1)*.125;
    float G=nl*nv/((nl*(1-k)+k)*(nv*(1-k)+k));
    float3 f0=lerp(float3(.04,.04,.04),i.c.rgb,metal);
    float3 F=f0+(1-f0)*pow(1-saturate(dot(h,v)),5);
    float3 direct=((1-metal)*i.c.rgb/UNITY_PI+D*G*F/max(.001,4*nv*nl))*nl*_LightColor0.rgb;
    half4 reflection=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,rough*6);
    float3 env=DecodeHDR(reflection,unity_SpecCube0_HDR);
    float3 light=lerp(float3(.53,.75,1),float3(1,.92,.74),saturate(.5+.6*r.y));
    float3 base=i.c.rgb*(.78+.23*n.y+.13*n.x+.04*grain);
    float3 alloy=lerp(light,i.c.rgb,.43);
    base+=alloy*metal*(.08+.12*r.y+rim*.41+window*.6);
    base+=direct*.67+env*(f0+(1-f0)*rim)*(.48-.28*rough);
    float rune=smoothstep(.91,.94,i.c.a);
    float mask=saturate(1-length(i.local.yz-float2(0,.846))/.175);
    base+=float3(.09,.47,1)*mask*(.24+.73*_Charge);
    base=lerp(base,i.c.rgb*(1.24+.8*_Charge)+float3(.04,.15,.34),rune);
    fixed4 col=fixed4(base,1);UNITY_APPLY_FOG(i.fogCoord,col);return col;
   }
   ENDCG
  }
 }
}
