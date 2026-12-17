Shader "T-card/UI/Withered Flower Discard"
{
 Properties {
 [PerRendererData] _MainTex("UI texture",2D)="white"{}
 _ArtworkTex("Approved flower artwork",2D)="white"{}
 _CardTex("Latest discard",2D)="white"{}
 _CardUV("Card sprite UV",Vector)=(0,0,1,1)
 _HasCard("Has latest card",Float)=0
 _Size("Zone size",Vector)=(160,245,0,0)
 _MarkColor("Flower mark / ivory",Color)=(.9,.87176471,.79058824,1)
 _StencilComp("Stencil comparison",Float)=8
 _Stencil("Stencil ID",Float)=0
 _StencilOp("Stencil operation",Float)=0
 _StencilWriteMask("Stencil write mask",Float)=255
 _StencilReadMask("Stencil read mask",Float)=255
 _ColorMask("Color mask",Float)=15
 }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
 Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
 Blend One OneMinusSrcAlpha
 ColorMask [_ColorMask]
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
 #include "UnityCG.cginc"
 #include "UnityUI.cginc"
 sampler2D _ArtworkTex,_CardTex;
 float4 _CardUV,_Size,_ClipRect,_MarkColor;
 float _HasCard;
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float4 world:TEXCOORD1;};
 v2f vert(appdata v){v2f o;o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 float4 frag(v2f i):SV_Target
 {
  float2 size=_Size.xy;float radius=min(size.x,size.y)*.12;
  float2 q=abs((i.uv-.5)*size)-(size*.5-radius);
  float distance=length(max(q,0))+min(max(q.x,q.y),0)-radius;
  float aa=max(fwidth(distance),.001);float mask=1-smoothstep(-aa,aa,distance);
  float alpha=.72;float3 color=float3(.075,.075,.08)*alpha;
  if(_HasCard>.5)
  {
   // Latest sprite is already uniformly blurred in two cached GPU passes.
   float4 blurred=tex2D(_CardTex,i.uv);
   float cardAlpha=blurred.a*.52;
   color=blurred.rgb*.52*.72+color*(1-cardAlpha);alpha=cardAlpha+alpha*(1-cardAlpha);
  }
  // Read the approved bitmap's flat emblem only. The baked panel and frame are
  // deliberately excluded so the latest card can sit behind the flower.
  float2 source=lerp(float2(.114,.076),float2(.885,.925),i.uv);
  float4 art=tex2D(_ArtworkTex,source);
  #ifndef UNITY_COLORSPACE_GAMMA
  art.rgb=LinearToGammaSpace(art.rgb);
  #endif
  float luma=dot(art.rgb,float3(.2126,.7152,.0722));
  float chroma=max(art.r,max(art.g,art.b))-min(art.r,min(art.g,art.b));
  float emblem=smoothstep(.43,.54,luma)*(1-smoothstep(.035,.10,chroma));
  emblem*=step(.16,source.x)*step(source.x,.845)*step(.17,source.y)*step(source.y,.84);
  float ink=emblem*.95;
  color=_MarkColor.rgb*ink+color*(1-ink);alpha=ink+alpha*(1-ink);
  float border=(1-smoothstep(min(size.x,size.y)*.013,min(size.x,size.y)*.013+aa,-distance))*mask;
  float rim=border*.72;
  color=float3(.48,.44,.36)*rim+color*(1-rim);alpha=rim+alpha*(1-rim);
  #ifdef UNITY_UI_CLIP_RECT
  mask*=UnityGet2DClipping(i.world.xy,_ClipRect);
  #endif
  return float4(color*i.color.rgb,alpha)*mask*i.color.a;
 }
 ENDCG }
 }
}
