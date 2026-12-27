Shader "T-card/UI/Siren Mist"
{
 Properties { [PerRendererData] _MainTex("AE frames",2D)="black"{} _Brightness("Light",Float)=1.65 _ShadowStrength("Separation",Float)=.62 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Pass {
   Blend One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_TexelSize,_FrameUV;float _Brightness,_ShadowStrength;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float alphaAt(float2 uv){return tex2D(_MainTex,clamp(uv,_FrameUV.xy,_FrameUV.zw)).a;}
   float4 frag(v2f i):SV_Target{
    float4 c=tex2D(_MainTex,i.uv);float2 d=_MainTex_TexelSize.xy*3;float shade=0;
    shade+=alphaAt(i.uv+float2(d.x,0));shade+=alphaAt(i.uv-float2(d.x,0));shade+=alphaAt(i.uv+float2(0,d.y));shade+=alphaAt(i.uv-float2(0,d.y));
    shade+=alphaAt(i.uv+d);shade+=alphaAt(i.uv-d);shade+=alphaAt(i.uv+float2(d.x,-d.y));shade+=alphaAt(i.uv+float2(-d.x,d.y));
    shade=saturate(shade*.125*2.4)*_ShadowStrength*i.color.a;
    float alpha=saturate(c.a*_Brightness*i.color.a);float3 rgb=c.rgb*_Brightness*i.color.rgb*i.color.a;
    return float4(rgb,alpha+shade*(1-alpha));
   }
   ENDCG
  }
 }
}
