Shader "T-card/UI/Shadow Without Card Corner Fill"
{
 Properties { [PerRendererData] _MainTex("Texture",2D)="white"{} _ArtworkTex("Card face",2D)="white"{} }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _ArtworkTex;float4x4 _ArtworkWorldToLocal;float4 _ArtworkRect,_ArtworkUV;
   struct appdata{float4 vertex:POSITION;float4 color:COLOR;};
   struct v2f{float4 vertex:SV_POSITION;float4 color:COLOR;float2 faceUV:TEXCOORD0;};
   v2f vert(appdata v)
   {
    v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.color=v.color;
    float2 p=mul(_ArtworkWorldToLocal,mul(unity_ObjectToWorld,v.vertex)).xy;
    o.faceUV=(p-_ArtworkRect.xy)/max(.001,_ArtworkRect.zw);return o;
   }
   float4 frag(v2f i):SV_Target
   {
    float2 uv=i.faceUV;
    // Keep projection out of the entire face rectangle, including transparent
    // rounded corners. Alpha-only masking left the dark contact fringe visible.
    float2 fromFace=(abs(uv-.5)-.5)*_ArtworkRect.zw;
    float outside=max(fromFace.x,fromFace.y);
    float feather=max(fwidth(outside),.5);
    return float4(i.color.rgb,i.color.a*smoothstep(1,1+feather,outside));
   }
   ENDCG
  }
 }
}
