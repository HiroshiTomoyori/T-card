Shader "T-card/UI/Deck Alpha Edge"
{
 Properties { [PerRendererData] _MainTex("Card sprite",2D)="white"{} }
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
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _Shape,_SpriteUV;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float coverage(float2 uv)
   {
    float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
    return tex2D(_MainTex,lerp(_SpriteUV.xy,_SpriteUV.zw,saturate(uv))).a*inside;
   }
   float4 frag(v2f i):SV_Target
   {
    float2 uv=(i.uv-.5)*(_Shape.xy+2*_Shape.z)/max(1,_Shape.xy)+.5;
    float2 pixel=fwidth(uv);
    float2 width=max(_Shape.w/max(1,_Shape.xy),pixel*.95);
    float center=coverage(uv),dilated=center,eroded=center;
    [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++)
    {
     float a=coverage(uv+float2(x,y)*width*.7);
     dilated=max(dilated,a);eroded=min(eroded,a);
    }
    // Straddle the real silhouette so the subpixel white line cannot hide behind the face.
    float edge=saturate(dilated-eroded);
    return float4(1,1,1,edge*i.color.a);
   }
   ENDCG
  }
 }
}
