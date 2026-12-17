Shader "T-card/UI/Rounded Card Surface Light"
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
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _CardRect;float _Radius;
   struct appdata{float4 vertex:POSITION;float4 color:COLOR;};
   struct v2f{float4 vertex:SV_POSITION;float2 local:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xy;o.color=v.color;return o;}
   float4 frag(v2f i):SV_Target
   {
    float radius=min(_Radius,min(_CardRect.z,_CardRect.w)*.5);
    float2 q=abs(i.local-_CardRect.xy)-_CardRect.zw*.5+radius;
    float d=length(max(q,0))+min(max(q.x,q.y),0)-radius;
    float aa=max(fwidth(d),.05);
    return float4(i.color.rgb,i.color.a*(1-smoothstep(-aa,0,d)));
   }
   ENDCG
  }
 }
}
