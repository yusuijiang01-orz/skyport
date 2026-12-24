Shader "Port/Horizon"{
Properties{_MainTex("Sky",2D)="white"{}}
SubShader{Tags{"Queue"="Background"} Pass{Cull Off ZWrite Off ZTest Always
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _HarbourDusk; sampler2D _MainTex;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base a){
 V o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;return o;}
 fixed4 frag(V i):SV_Target{return tex2D(_MainTex,i.uv)*lerp(float4(1,1,1,1),float4(.46,.38,.64,1),_HarbourDusk);}
 ENDCG
}}}
