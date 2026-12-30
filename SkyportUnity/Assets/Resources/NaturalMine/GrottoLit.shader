Shader "Skyport/GrottoLit" {
 Properties {
  _MainTex("Detail",2D)="white"{}
  _Mode("Surface family",Float)=0
  _MineLampA("West support",Vector)=(0,0,0,0)
  _MineLampB("East support",Vector)=(0,0,0,0)
  _Walker("Hero contact",Vector)=(0,0,0,0)
  _Guardian("Beast contact",Vector)=(0,0,0,0)
  _Flash("Impact",Float)=0
  _DeathFade("Dissolve",Float)=0
 }
 SubShader {
  Tags {"Queue"="Geometry" "RenderType"="Opaque"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "../Headland/Surface.cginc"
   sampler2D _MainTex;
   float _Mode,_Flash,_DeathFade;
   float4 _MineLampA,_MineLampB,_Walker,_Guardian;
   #include "../IaiLighting.cginc"
   struct a {float4 vertex:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct v {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 c:COLOR;float3 model:TEXCOORD3;};
   v vert(a i){
    v o;o.p=mul(unity_ObjectToWorld,i.vertex).xyz;o.model=i.vertex.xyz;
    o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.n=UnityObjectToWorldNormal(i.n);o.c=i.color;return o;
   }
   float hash(float2 q){
    float3 t=frac(q.xyx*float3(.1031,.103,.0973));
    t+=dot(t,t.yzx+33.33);return frac((t.x+t.y)*t.z);
   }
   float field(float2 p){
    float2 q=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash(q),hash(q+float2(1,0)),u.x),lerp(hash(q+float2(0,1)),hash(q+1),u.x),u.y);
   }
   half lamp(float4 l,float3 p){
    float3 d=l.xyz-p;return l.w*saturate(1-dot(d,d)/18);
   }
   float shade(float3 p,float4 source,float radius){
    float2 d=p.xz-source.xz;
    float2 axis=float2(.78,-.46)*radius;
    float t=saturate(dot(d,axis)/dot(axis,axis));
    float l=length(d-axis*t)/radius;
    return source.w*(1-smoothstep(.04,.9,l))*(1-.5*t)*saturate(1-abs(p.y-source.y));
   }
   fixed4 frag(v i):SV_Target{
    if(_Mode>.5&&_Mode<4.5)ClearSight(i.p,0);
    float3 p=i.p-float3(220,0,0);
    float3 view=_WorldSpaceCameraPos.xyz-i.p;
    float dist=length(view);view/=max(.001,dist);
    float3 n=normalize(i.n);if(dot(n,view)<0)n=-n;
    float3 L=normalize(float3(-.72,1,.42));
    float3 H=normalize(L+view);
    // Warm shafts break up the cool indirect light; retain warm pools on the breakable supports.
    float2 uv=p.xz+float2(.7,-.4)*p.y;
    float streak=field(uv*.38)+.28*field(uv*1.41);
    float sun=smoothstep(.35,.91,streak);
    float pool=lamp(_MineLampA,i.p)+lamp(_MineLampB,i.p);
    float stripe=saturate(1-abs(frac(p.z/8+.5)-.5)*4);
    float3 cold=float3(.31,.43,.50);
    float3 amber=float3(1,.74,.43);
    float3 key=lerp(float3(.29,.40,.48),float3(1.14,1.01,.75),sun);
    float3 c=i.c.rgb;
    if(_Mode<.5){
     // Wet stone: reconstruct local gradients in UV space. The low frequency basin
     // controls gloss independently from the high frequency seams.
     float2 tc=float2(.87*p.x+.49*p.z,-.49*p.x+.87*p.z)*.34;
     tc+=float2(.047,.031)*field(p.xz*.75);
     float3 al=tex2D(_MainTex,tc).rgb;
     if(_ScenicGrade>.5){
      float2 relief=tex2D(_LichenRelief,tc*.84).rg*2-1;
      n=normalize(n+float3(relief.x,0,relief.y)*.44);
      al*=.74+.61*tex2D(_Lichen,tc*.84).g;
     }
     float height=al.g;
     float2 bump=float2(tex2D(_MainTex,tc+float2(.0024,0)).g,tex2D(_MainTex,tc+float2(0,.0024)).g)-height;
     float wet=smoothstep(.58,.78,field(p.xz*.61)+.14*field(p.zx*2.7)-.26*(height-.36));
     n=normalize(n+float3(-bump.x,0,-bump.y)*lerp(2.4,.48,wet));
     float fres=pow(1-saturate(dot(n,view)),3);
     float3 refl=reflect(-view,n);
     float glaze=pow(saturate(dot(n,H)),lerp(18,88,wet));
     float reflection=field(refl.xz*4+p.xz*.08);
     c=al*(.8+.43*i.c.g)*(1-.24*wet)*(cold+key*saturate(dot(n,L))+.64*pool*amber);
     c+=wet*fres*(.08+.55*reflection)*float3(.35,.71,.83);
     c+=glaze*(.08+.68*wet)*key+pow(saturate(dot(refl,normalize(float3(.14,.37,1)))),34)*wet*float3(.34,.52,.57);
     c*=.65+.27*smoothstep(.18,.42,height);
     float edge=abs(p.x)/(p.z>233?6.6:p.z>76?10.3:6.25);
     c*=1-.56*smoothstep(.72,1.05,edge);
     // Analytic projected shadows for the two posts disappear when struck.
     float2 a=i.p.xz-_MineLampA.xz,b=i.p.xz-_MineLampB.xz;
     float2 d=float2(1.6,-.9);
     a-=d*saturate(dot(a,d)/dot(d,d));b-=d*saturate(dot(b,d)/dot(d,d));
     c*=1-.58*max(_MineLampA.w*(1-smoothstep(.25,.65,length(a))),_MineLampB.w*(1-smoothstep(.25,.65,length(b))));
    }else if(_Mode<1.5){
     float3 w=pow(abs(n),4);w/=max(.001,w.x+w.y+w.z);
     float3 q=i.model*.37;
     float3 al=tex2D(_MainTex,q.yz).rgb*w.x+tex2D(_MainTex,q.xz).rgb*w.y+tex2D(_MainTex,q.xy).rgb*w.z;
     float moss=smoothstep(.78,1.14,n.y*.48+al.g*.67+field(p.xz)*.4);
     c*=al*2.35*lerp(float3(.87,.97,1),float3(.60,.84,.34),moss);
     c*=cold+.13+key*(.14+.92*saturate(dot(n,L)))+.35*pool*amber;
     if(max(i.c.r,i.c.g)>.92)c=lerp(c,i.c.rgb*1.25,.78);
     c+=.09*pow(saturate(dot(n,H)),14)+.085*pow(1-saturate(dot(n,view)),3);
    }else if(_Mode<2.5){
     float3 q=i.model;
     float2 grain=abs(n.y)>.58?float2(q.x*.47,q.z*1.37):float2((q.x+q.z)*1.42,q.y*.46);
     float3 wood=tex2D(_MainTex,grain).rgb;
     float vein=field(grain*float2(11,65));
     c*=lerp(float3(.34,.32,.32),float3(1.74,1.63,1.51),saturate(wood.g*1.6+vein*.47));
     c*=cold+.13+key*(.12+.86*saturate(dot(n,L)))+.34*stripe*amber;
     c+=pow(saturate(dot(n,H)),18)*.07;
     c*=.64+.16*field(p.zx*.91);
     if(i.c.g>.98||i.c.r>.98&&i.c.g<.35)c=i.c.rgb;
     if(p.z>144&&p.z<230){
      float lateral=abs(p.x-8*sin((p.z-148)*.13089969));
      float side=smoothstep(1.05,2,lateral);
      c*=1-.34*side;
      float light=1-smoothstep(.16,2.4,length(float2(lateral-1.95,frac(p.z/9+.5)*9-4.5)));
      c+=amber*.23*light;
     }
    }else if(_Mode<3.5){
     float fres=pow(1-saturate(dot(n,view)),2);
     float facet=field(p.xy*7+p.z)*.32+.34*saturate(dot(n,L));
     float bands=pow(1-abs(sin(dot(p,float3(9,18,6))+field(p.xz*5))),8);
     c=c*(.37+facet+fres*.72)+float3(.58,.91,1)*(.34*fres+.18*bands)+.86*pow(saturate(dot(n,H)),24);
    }else if(_Mode<4.5){
     float4 herb=tex2D(_MainTex,i.uv);
     float sat=max(herb.g-herb.r,herb.b-herb.g);
     clip(min(herb.a-.59,sat-.085));
     herb.rgb=max(0,herb.rgb-min(herb.r,min(herb.g,herb.b))*.49);
     c*=herb.rgb*(cold+.11+key*.57+.25*stripe*amber);
    }else if(_Mode<5.5){
     float2 st=p.xz*1.6;
     float flow=field(st+_Time.y*.29)+field(st*float2(1.8,3.8)-_Time.y*.62);
     float detail=field(st*float2(2.4,8.7)+float2(0,_Time.y*1.4));
     float caustic=pow(saturate(flow*.43+detail*.32),9);
     float bank=smoothstep(7,15,abs(p.x)+field(st*.15)*1.9);
     float bridge=8*sin((p.z-148)*.13089969);
     float shadeDeck=1-smoothstep(0,3.7,abs(bridge+2-p.x)+flow*.48);
     c=lerp(float3(.018,.12,.17),float3(.08,.51,.51),.21*sun+.21*flow+.21*detail);
     c+=caustic*float3(.49,.72,.72);
     c*=1-.54*bank-.26*shadeDeck;
    }else{
     c*=1.28+.12*sin(p.x*8+_Time.y*4);
    }
    if(_Mode<2.5)c*=1-.65*max(shade(i.p,_Walker,.71),shade(i.p,_Guardian,1.74));
    if(_DeathFade>0)clip(frac(dot(floor(i.pos.xy),float2(.75488,.56984)))-_DeathFade);
    c=lerp(c,float3(1,.91,.72),.7*saturate(_Flash));
    c=IaiMineLight(c,i.p,n);
    float fog=1-exp2(-max(0,dist-4)*.041);
    float3 haze=lerp(float3(.075,.16,.21),float3(.29,.48,.51),sun*.44+.21);
    return fixed4(lerp(c,haze,fog),1);
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}
