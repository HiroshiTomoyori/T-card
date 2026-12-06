Shader "T-card/UI/Menu Suit"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Saturation("Saturation",Float)=1
  _AlphaGain("Ink opacity",Float)=1
  _Cutoff("Silhouette cutoff",Float)=0.001
  _UseSilhouette("Use silhouette color",Float)=0
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
  [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Alpha Clip",Float)=0
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True"}
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   sampler2D _MainTex;
   float4 _Color, _TextureSampleAdd, _ClipRect;
   float _Saturation, _AlphaGain, _Cutoff, _UseSilhouette;
   struct input {float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0;};
   struct output {float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 local:TEXCOORD1;};
   output vert(input v) {output o;o.local=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color*_Color;o.uv=v.uv;return o;}
   float4 frag(output i):SV_Target {
    float4 c=(tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;
    float grey=dot(c.rgb,float3(.2126,.7152,.0722));
    c.rgb=saturate(lerp(grey.xxx,c.rgb,_Saturation));
    if(_UseSilhouette>.5)c.rgb=i.color.rgb;
    c.a=saturate(c.a*_AlphaGain);
    clip(c.a-_Cutoff);
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    #ifdef UNITY_UI_ALPHACLIP
    clip(c.a-.001);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
