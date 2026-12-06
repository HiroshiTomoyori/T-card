Shader "T-card/UI/Reverse Window Radiance" {
Properties { [PerRendererData] _MainTex("AE sequence",2D)="white"{} _Emission("Gold exposure",Float)=1.5 _Aura("Aura exposure",Float)=1.8 }
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex; float _Emission,_Aura;
struct v {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
struct f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
f vert(v i){f o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
float4 frag(f i):SV_Target {
float4 c=tex2D(_MainTex,i.uv);float gold=smoothstep(.08,.48,max(c.r,max(c.g,c.b)));
c.rgb*=lerp(1,_Emission,gold); c.a=lerp(c.a,1-pow(1-c.a,_Aura),gold);
return c*i.color;
}
ENDCG } } }
