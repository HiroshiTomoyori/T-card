Shader "T-card/UI/Raise Violet Emission"
{
 Properties { [PerRendererData] _MainTex("Emitted light",2D)="black"{} }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend One One
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct Output {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   sampler2D _MainTex;
   Output vert(Input v){Output o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;return o;}
   float4 frag(Output i):SV_Target{return float4(tex2D(_MainTex,i.uv).rgb*i.color.rgb*i.color.a,0);}
   ENDCG
  }
 }
}
