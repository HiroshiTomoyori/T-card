Shader "T-card/UI/Card Face Fit"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
  _OpaqueFace("Solid draw surface",Float)=0
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True"}
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   sampler2D _MainTex;float4 _TextureSampleAdd,_FaceRect,_FaceUV,_ClipRect;float _Radius,_OpaqueFace;
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float4 face:TEXCOORD1;float4 ratio:TEXCOORD2;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 local:TEXCOORD0;float2 face:TEXCOORD1;float ratio:TEXCOORD2;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.local=v.vertex.xy;o.face=v.face.xy;o.ratio=v.ratio.x;return o;}
   float4 frag(v2f i):SV_Target
   {
    float2 size=float2(1,max(i.ratio,.001)),uv=i.face,p=(uv-.5)*size;
    float4 c=tex2D(_MainTex,lerp(_FaceUV.xy,_FaceUV.zw,uv))+_TextureSampleAdd;
    c.rgb=lerp(c.rgb,lerp(float3(1,1,1),c.rgb,c.a),saturate(_OpaqueFace));
    c.a=lerp(c.a,1,saturate(_OpaqueFace));
    c*=i.color;
    float radius=size.x*_Radius;float2 q=abs(p)-size*.5+radius;
    float d=length(max(q,0))+min(max(q.x,q.y),0)-radius;
    c.a*=1-smoothstep(-max(fwidth(d),.0005),0,d);
    #ifdef UNITY_UI_CLIP_RECT
    c.a*=UnityGet2DClipping(i.local,_ClipRect);
    #endif
    return c;
   }
   ENDCG
  }
 }
}
