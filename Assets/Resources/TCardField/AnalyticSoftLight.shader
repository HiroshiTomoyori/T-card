Shader "TCard/UI/Analytic Soft Light"
{
 Properties { [PerRendererData] _MainTex("Texture",2D)="white"{} }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
   float4 frag(v2f i):SV_Target
   {
    float radius=length(i.uv);
    float falloff=exp(-radius*radius*5.4)*(1-smoothstep(.7,1,radius));
    return float4(i.color.rgb,i.color.a*falloff);
   }
   ENDCG
  }
 }
}
