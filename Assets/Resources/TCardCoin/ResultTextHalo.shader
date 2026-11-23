Shader "T-card/Result Text Soft Halo"
{
 Properties
 {
  [PerRendererData] _MainTex("Font Atlas",2D)="white"{}
  _FaceColor("Face",Color)=(1,1,1,1)
  _FaceDilate("Weight",Range(-1,1))=0
  _OutlineWidth("Padding",Range(0,1))=.6
  _OutlineSoftness("Feather",Range(0,1))=1
  _GradientScale("Gradient Scale",Float)=13
  _TextureWidth("Texture Width",Float)=1024
  _TextureHeight("Texture Height",Float)=1024
  _WeightNormal("Weight Normal",Float)=0
  _WeightBold("Weight Bold",Float)=.5
  _ScaleRatioA("Ratio A",Float)=1
  _ScaleRatioB("Ratio B",Float)=1
  _ScaleRatioC("Ratio C",Float)=1
  _HaloBlurPixels("Halo Blur",Float)=8
  _HaloSoftness("Halo Falloff",Range(.1,1))=.9
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
 }
 SubShader
 {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   struct Input { float4 vertex:POSITION;float4 color:COLOR;float4 uv:TEXCOORD0;float2 boundsMax:TEXCOORD1; };
   struct Output { float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;float4 bounds:TEXCOORD2; };
   sampler2D _MainTex;
   float4 _ClipRect;
   float _HaloBlurPixels,_HaloSoftness,_FaceDilate;
   Output vert(Input i){Output o;o.local=i.vertex;o.vertex=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv.xy;o.bounds=float4(i.uv.zw,i.boundsMax);return o;}
   float4 frag(Output i):SV_Target
   {
    float2 dx=ddx(i.uv),dy=ddy(i.uv);
    float sdf=tex2D(_MainTex,i.uv).a;
    float aa=max(.006,fwidth(sdf));
    float threshold=.5-_FaceDilate*.16;
    float radius=max(.5,_HaloBlurPixels)*(.6+.4*_HaloSoftness);
    float sum=0,weights=0;
    // Gaussian convolution of the actual glyph silhouette, not a hard stroke.
    [unroll] for(int y=-2;y<=2;y++) [unroll] for(int x=-2;x<=2;x++)
    {
     float weight=exp(-.65*(x*x+y*y));
     float2 uv=i.uv+(dx*x+dy*y)*radius*.5;
     float inside=step(i.bounds.x,uv.x)*step(i.bounds.y,uv.y)*step(uv.x,i.bounds.z)*step(uv.y,i.bounds.w);
     float a=tex2D(_MainTex,uv).a*inside;
     sum+=smoothstep(threshold-aa,threshold+aa,a)*weight;weights+=weight;
    }
    float2 quad=(i.uv-i.bounds.xy)/max(float2(.00001,.00001),i.bounds.zw-i.bounds.xy);
    float2 edge=min(quad,1-quad);
    // Fade the expanded glyph quad to zero too, so the large blur never
    // exposes a rectangular atlas/mesh boundary on a dark background.
    float feather=smoothstep(0,.24,edge.x)*smoothstep(0,.24,edge.y);
    float2 centered=(quad-.5)*2;
    float ambient=exp(-(.9*centered.x*centered.x+1.7*centered.y*centered.y));
    float alpha=saturate(.3*sum/weights+.8*ambient)*i.color.a*feather;
    #ifdef UNITY_UI_CLIP_RECT
    alpha*=UnityGet2DClipping(i.local.xy,_ClipRect);
    #endif
    return float4(i.color.rgb,alpha);
   }
   ENDCG
  }
 }
}
