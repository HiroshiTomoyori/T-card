Shader "T-card/Opening Deck AE Baked"
{
 Properties{
  [PerRendererData] _MainTex("Card back",2D)="white"{}
  _MotionTex("AE vertex animation",2D)="black"{}
  _StencilComp("Stencil comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil operation",Float)=0
  _StencilWriteMask("Stencil write mask",Float)=255
  _StencilReadMask("Stencil read mask",Float)=255
  _ColorMask("Color mask",Float)=15
 }
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass{
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #include "UnityCG.cginc"
   #include "UnityUI.cginc"
   sampler2D _MainTex,_MotionTex;float4 _MotionSize,_Landing,_CardSize,_ArtworkUV,_ClipRect;float _Frame,_LeftEdge,_TopEdge;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct varyings{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;fixed4 color:COLOR;};
   float4 pose(float slot,float frame){return tex2Dlod(_MotionTex,float4((slot+.5)/_MotionSize.x,(frame+.5)/_MotionSize.y,0,0));}
   varyings vert(appdata v){varyings o;o.vertex=UnityObjectToClipPos(v.vertex);o.world=v.vertex.xy;o.uv=v.uv;o.color=v.color;return o;}
   float sdRound(float2 p,float2 b,float radius){float2 q=abs(p)-b+radius;return length(max(q,0))+min(max(q.x,q.y),0)-radius;}
   fixed4 frag(varyings i):SV_Target{
    float2 p=(i.uv-.5)*_CardSize.xy;float radius=min(_CardSize.x,_CardSize.y)*.055;
    float d=sdRound(p,_CardSize.xy*.5,radius);float aa=max(fwidth(d),.15);
    float inside=1-smoothstep(-aa,aa,d);float2 artUV=lerp(_ArtworkUV.xy,_ArtworkUV.zw,saturate(i.uv));
    fixed4 face=tex2D(_MainTex,artUV);float body=face.a*inside;
    float shadowDistance=sdRound(p-float2(.008,-.016)*_CardSize.x,_CardSize.xy*.5,radius);
    float shadow=exp(-max(0,shadowDistance)*max(1,shadowDistance)/(max(1,_CardSize.x*.035)*max(1,_CardSize.x*.035)))*.10*(1-inside);
    float rim=exp(-pow(d/max(aa,_CardSize.x*.003),2))*.04*(1-body);
    float alpha=body+rim*(1-body)+shadow*(1-body)*(1-rim);
    float3 rgb=(face.rgb*body+rim.xxx*(1-body))/max(alpha,.0001);
    alpha*=i.color.a;
    #ifdef UNITY_UI_CLIP_RECT
    alpha*=UnityGet2DClipping(i.world,_ClipRect);
    #endif
    return fixed4(rgb*i.color.rgb,alpha);
   }
   ENDCG
  }
 }
}
