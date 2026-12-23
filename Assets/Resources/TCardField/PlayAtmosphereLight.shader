Shader "TCard/UI/Play Atmosphere Light"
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
   struct appdata{float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 shape:TEXCOORD1;};
   struct v2f{float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 shape:TEXCOORD1;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;o.uv=v.uv;o.shape=v.shape;return o;}
   float4 frag(v2f i):SV_Target{
    float radius=length(i.uv),falloff=saturate(1-radius);
    if(i.shape.x<1.5)falloff*=falloff;
    else if(i.shape.x>2.5){float d=(radius-i.shape.y)/max(.00001,i.shape.z);falloff=abs(d)<=3?exp(-d*d*.8):0;}
    return float4(i.color.rgb,i.color.a*falloff);
   }
   ENDCG
  }
 }
}
