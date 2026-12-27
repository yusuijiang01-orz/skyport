Shader "Port/RoomLabCharacter" {Properties{_MainTex("Albedo",2D)="white"{} _Tint("Tint",Color)=(.88,.88,.88,1) _Smoothness("Smoothness",Range(0,1))=.22} SubShader{Tags{"RenderType"="Opaque" "Queue"="Geometry"} Cull Off CGPROGRAM
#pragma surface surf Standard fullforwardshadows addshadow
#pragma target 3.0
sampler2D _MainTex;half4 _Tint;half _Smoothness;struct Input {float2 uv_MainTex;float4 color:COLOR;};
void surf(Input a,inout SurfaceOutputStandard o){half3 c=a.color.rgb;
#ifndef UNITY_COLORSPACE_GAMMA
c=GammaToLinearSpace(c);
#endif
 o.Albedo=c*tex2D(_MainTex,a.uv_MainTex).rgb*_Tint.rgb;o.Metallic=0;o.Smoothness=_Smoothness;o.Occlusion=1;o.Alpha=1;}
ENDCG} Fallback "Diffuse"}
