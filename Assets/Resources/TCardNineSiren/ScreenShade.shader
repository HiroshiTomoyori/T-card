Shader "T-card/UI/Siren Screen Shade"
{
 Properties{[PerRendererData] _MainTex("Sprite Texture",2D)="white"{} _ShadeColor("Dark pink",Color)=(.12,.008,.055,1) _Lowlight("Shade",Float)=.28 _Vignette("Edge shade",Float)=.4}
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass{
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _ShadeColor;float _Lowlight,_Vignette;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float4 frag(v2f i):SV_Target{float2 q=(i.uv-.5)*2;float edge=smoothstep(.20,1.18,length(q*float2(.85,1)));return float4(_ShadeColor.rgb,saturate(_Lowlight+_Vignette*edge)*i.color.a*_ShadeColor.a);}
   ENDCG
  }
 }
}
