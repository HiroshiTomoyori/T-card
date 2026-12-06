Shader "T-card/UI/Hourglass Silhouette Glow"
{
 Properties { [PerRendererData] _MainTex("Hourglass",2D)="white"{} _Tint("Glow",Color)=(1,.96,.85,1) _Strength("Strength",Float)=.85 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha One
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _Shape,_Tint;float _Strength;
   struct a2v {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(a2v v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float silhouette(float2 uv){return tex2D(_MainTex,saturate(uv)).a*step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);}
   float4 frag(v2f i):SV_Target
   {
    float2 uv=(i.uv-.5)*(_Shape.xy+2*_Shape.z)/_Shape.xy+.5;
    float2 spacing=_Shape.w*.5/_Shape.xy;
    const float weights[5]={.0625,.25,.375,.25,.0625};
    float soft=0;
    [unroll]for(int y=0;y<5;y++) [unroll]for(int x=0;x<5;x++)
     soft+=silhouette(uv+float2(x-2,y-2)*spacing)*weights[x]*weights[y];
    // Only the exterior halo is added. Black sand and white chamber fills stay crisp.
    float alpha=max(0,soft-silhouette(uv))*_Strength*_Tint.a*i.color.a;
    return float4(_Tint.rgb,alpha);
   }
   ENDCG
  }
 }
}
