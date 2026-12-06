Shader "TCard/UI/HourglassTint" {
Properties { _MainTex("Texture",2D)="white"{} _Pulse("Warning",Range(0,1))=0 _Warning("Warning red",Color)=(.74,0,0,1) _Charcoal("Charcoal",Color)=(.2,.2,.195,1) _WhiteOpacity("White opacity",Range(0,1))=1 }
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" } Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
sampler2D _MainTex;float _Pulse;fixed4 _Warning;fixed4 _Charcoal;float _WhiteOpacity;
v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
fixed4 frag(v2f i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv);
    // AE premultiplies these PNGs in gamma space, before Unity's sRGB decode.
#ifndef UNITY_COLORSPACE_GAMMA
    c.rgb=LinearToGammaSpace(c.rgb);
#endif
    c.rgb/=max(c.a,.0001);
    float t=saturate((c.r-.265)/.645);
    c.rgb=lerp(lerp(_Charcoal.rgb,c.rgb,t),lerp(_Warning.rgb,float3(1,.78,.72),t),_Pulse);
    c.a=lerp(c.a,saturate(c.a*5)*_WhiteOpacity,t);
#ifndef UNITY_COLORSPACE_GAMMA
    c.rgb=GammaToLinearSpace(c.rgb);
#endif
    return c*i.color;
}

ENDCG } } }
