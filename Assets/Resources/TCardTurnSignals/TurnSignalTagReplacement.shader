Shader "T-card/UI/Turn Signal Dynamic Tag"
{
 Properties{[PerRendererData] _MainTex("AE frame",2D)="white"{}}
 SubShader
 {
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_TexelSize;
   struct a2v{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(a2v v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float4 frag(v2f i):SV_Target
   {
    float2 p=float2(i.uv.x,1-i.uv.y)*_MainTex_TexelSize.zw;
    float4 frame=tex2D(_MainTex,i.uv);
    // Reuse the same frame's adjacent plate: it preserves its animated opacity
    // and removes only the baked T / CARD, leaving rules and main lettering intact.
    if(p.x>=1520&&p.x<=1780&&p.y>=42&&p.y<=104)
        frame=tex2D(_MainTex,float2(1470*_MainTex_TexelSize.x,i.uv.y));
    return frame*i.color;
   }
   ENDCG
  }
 }
}
