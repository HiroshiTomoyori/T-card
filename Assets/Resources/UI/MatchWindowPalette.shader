Shader "Hidden/T-card/Match Window Palette"
{
 Properties {_MainTex("Source",2D)="white"{} _Tint("Background tint",Color)=(1,1,1,1) _SourceUV("Visible source UV",Vector)=(0,0,1,1)}
 SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _MainTex_TexelSize,_SourceUV,_Tint;
 ENDCG
 Pass {CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment sampleBackground
 float4 sampleBackground(v2f_img i):SV_Target
 {
  float3 color=tex2D(_MainTex,lerp(_SourceUV.xy,_SourceUV.zw,i.uv)).rgb*_Tint.rgb;
  float3 perceived=color;
  #ifndef UNITY_COLORSPACE_GAMMA
  perceived=LinearToGammaSpace(perceived);
  #endif
  float value=max(perceived.r,max(perceived.g,perceived.b));
  float minimum=min(perceived.r,min(perceived.g,perceived.b));
  float saturation=(value-minimum)/max(value,.0001);
  // Joint saturation/brightness score: reject black, gray and white highlights.
  float score=saturation*value*value;
  if(saturation<.2||value<.3)return float4(1,1,1,0);
  return float4(color,score);
 }
 ENDCG}
 Pass {CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment strongestColor
 #pragma target 3.0
 float4 strongestColor(v2f_img i):SV_Target
 {
  float4 best=float4(1,1,1,0);
  // Each output texel reduces 4 x 4 inputs: 64 -> 16 -> 4 -> 1.
  [unroll]for(int y=0;y<4;y++)[unroll]for(int x=0;x<4;x++)
  {
   float2 offset=(float2(x,y)-1.5)*abs(_MainTex_TexelSize.xy);
   float4 c=tex2D(_MainTex,i.uv+offset);
   if(c.a>best.a)best=c;
  }
  return best;
 }
 ENDCG}
 }
}
