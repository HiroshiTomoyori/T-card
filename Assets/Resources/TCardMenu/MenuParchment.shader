Shader "T-card/UI/Menu Parchment"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Opacity("Maximum veil alpha",Range(0,.8))=.74
  _CenterOpacity("Center veil alpha",Range(0,.8))=.30
  _Blur("Gaussian radius",Float)=20
  _PaperBounds("Visible paper UV bounds",Vector)=(.009,.103,.951,.984)
  _AdaptiveTint("Background harmony",Color)=(1,1,1,1)
  _AdaptiveOpacity("Readability adjustment",Float)=0
  _BackdropTex("Menu background",2D)="white"{}
  _BackdropScreen("Background screen rectangle",Vector)=(0,0,1,1)
  _BackdropUV("Background sprite UV",Vector)=(0,0,1,1)
  _BackdropTint("Background tint",Color)=(1,1,1,1)
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
  [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip",Float)=0
 }
 SubShader
 {
  Tags{"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend One OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   sampler2D _MainTex, _BackdropTex;
   float4 _Color, _TextureSampleAdd, _ClipRect, _BackdropScreen, _BackdropUV, _BackdropTint;
   float _Blur, _Opacity, _CenterOpacity, _AdaptiveOpacity;
   float4 _AdaptiveTint, _PaperBounds;
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 grab:TEXCOORD1;float4 world:TEXCOORD2;};
   v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.grab=ComputeScreenPos(o.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
   float4 frag(v2f i):SV_Target
   {
    float4 paper=(tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;
    float edge=saturate(paper.a/(209.0/255.0));
    #ifdef UNITY_UI_CLIP_RECT
    edge*=UnityGet2DClipping(i.world.xy,_ClipRect);
    #endif
    clip(edge-.001);
    float2 screen=i.grab.xy/i.grab.w;
    float2 span=_BackdropUV.zw-_BackdropUV.xy;
    float2 uv=_BackdropUV.xy+saturate((screen-_BackdropScreen.xy)/max(_BackdropScreen.zw,.0001))*span;
    float2 pixel=span/max(_BackdropScreen.zw,.0001)/_ScreenParams.xy;
    float3 sharp=tex2D(_BackdropTex,uv).rgb*_BackdropTint.rgb;
    float3 back=0;
    const float weights[5]={.0625,.25,.375,.25,.0625};
    [unroll]for(int y=0;y<5;y++) [unroll]for(int x=0;x<5;x++)
     back+=tex2D(_BackdropTex,clamp(uv+float2(x-2,y-2)*pixel*_Blur*.65,_BackdropUV.xy,_BackdropUV.zw)).rgb*weights[x]*weights[y];
    back*=_BackdropTint.rgb;
    float2 paperUV=(i.uv-_PaperBounds.xy)/(_PaperBounds.zw-_PaperBounds.xy);
    float2 distance=abs(paperUV-.5)*2;
    float center=1-smoothstep(.12,1,max(distance.x,distance.y));
    float veil=lerp(min(.8,_Opacity),min(_CenterOpacity,min(.8,_Opacity)),center);
    // Premultiplied correction replaces sharp detail with Gaussian detail while
    // keeping the actual veil alpha at or below 0.8.
    // Neutralize the paper tint while retaining its very subtle surface texture.
    float luminance=dot(paper.rgb,float3(.2126,.7152,.0722));
    float3 neutralPaper=lerp(luminance.xxx,paper.rgb,.12);
    veil=clamp(veil+_AdaptiveOpacity*(1-center),0,.8);
    neutralPaper*= _AdaptiveTint.rgb;
    neutralPaper=lerp(neutralPaper,float3(1.0,.95,.72),.22);
    neutralPaper=lerp(neutralPaper,float3(1.0,.94,.58),.35);
    float3 glass=neutralPaper*veil+(back-sharp)*(1-veil);
    return float4(glass*edge,veil*edge);
   }
   ENDCG
  }
 }
}
