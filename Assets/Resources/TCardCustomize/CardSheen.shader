Shader "T-card/UI/Customize Card Sheen"
{
 Properties { [PerRendererData] _MainTex("Texture",2D)="white"{} _ArtworkTex("Card artwork",2D)="black"{} _ArtworkUV("Artwork bounds",Vector)=(0,0,1,1) _Phase("Reflection position",Range(0,1))=0 _Strength("Reflection opacity",Range(0,1))=0 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend One OneMinusSrcColor
  ColorMask RGB
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct input {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct output {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   sampler2D _ArtworkTex;float4 _ArtworkUV;float _Phase,_Strength;
   output vert(input v){output o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float4 frag(output i):SV_Target
   {
    float2 size=float2(300.0/460.0,1);float radius=size.x*.08;
    float2 q=abs((i.uv-.5)*size)-size*.5+radius;
    float distance=length(max(q,0))+min(max(q.x,q.y),0)-radius;
    float mask=1-smoothstep(-.001,.001,distance);
    float position=lerp(-.45,1.45,_Phase);
    float stripe=exp(-pow((i.uv.x+i.uv.y*.20-position)/.065,2));
    float2 artworkUV=lerp(_ArtworkUV.xy,_ArtworkUV.zw,i.uv);
    float3 ink=tex2D(_ArtworkTex,artworkUV).rgb;
    float3 reflection=lerp(ink,sqrt(saturate(ink)),.25)*mask*_Strength*stripe;
    return float4(reflection*i.color.rgb*i.color.a,0);
   }
   ENDCG
  }
 }
}
