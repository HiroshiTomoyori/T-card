Shader "Hidden/T-card/Menu Backdrop Sample"
{
 Properties {
 _BackdropTex("Background",2D)="white"{}
 _BackdropScreen("Screen bounds",Vector)=(0,0,1,1)
 _BackdropUV("Sprite bounds",Vector)=(0,0,1,1)
 _BackdropTint("Tint",Color)=(1,1,1,1)
 _SampleScreen("Panel bounds",Vector)=(0,0,1,1)
 }
 SubShader { Cull Off ZWrite Off ZTest Always Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _BackdropTex;
 float4 _BackdropScreen,_BackdropUV,_BackdropTint,_SampleScreen;
 float4 frag(v2f_img i):SV_Target {
  float2 uv=lerp(_BackdropUV.xy,_BackdropUV.zw,i.uv);
  float3 color=tex2D(_BackdropTex,uv).rgb*_BackdropTint.rgb;
  // Quantize perceived colors, not linear-light values that over-weight blacks.
  #ifndef UNITY_COLORSPACE_GAMMA
  color=LinearToGammaSpace(color);
  #endif
  return float4(color,1);
 }
 ENDCG
 } }
}
