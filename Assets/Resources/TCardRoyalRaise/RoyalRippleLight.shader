Shader "TCard/UI/Royal Ripple Light"
{
 Properties
 {
  [PerRendererData] _MainTex("AE ripple",2D)="white"{}
  _CoreColor("Luminous core",Color)=(1,.96,1,1)
  _GlowColor("Violet bloom",Color)=(.68,.28,1,1)
  _StencilComp("Stencil comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil operation",Float)=0
  _StencilWriteMask("Stencil write mask",Float)=255
  _StencilReadMask("Stencil read mask",Float)=255
  _ColorMask("Color mask",Float)=15
 }
 SubShader
 {
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   sampler2D _MainTex;float4 _CoreColor,_GlowColor;
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float4 frag(v2f i):SV_Target
   {
    // Compress only the radial band; retain the AE gradient and its peak light.
    float2 offset=i.uv-.5;
    float distanceFromCenter=length(offset);
    const float sourceRadius=360.0/1024.0;
    float sampleRadius=max(0,sourceRadius+(distanceFromCenter-sourceRadius)*3.20);
    float2 sampleUV=.5+offset/max(distanceFromCenter,.0001)*sampleRadius;
    float mask=tex2D(_MainTex,sampleUV).a;
    // Keep the luminous lavender-white core and a smooth, delicate violet feather.
    float core=pow(mask,.78);
    float3 light=lerp(_GlowColor.rgb,_CoreColor.rgb,core);
    float opacity=1-exp(-mask*2.8);
    return float4(light*i.color.rgb,opacity*i.color.a);
   }
   ENDCG
  }
 }
}
