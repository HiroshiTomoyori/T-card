Shader "Hidden/T-card/Discard Card Gaussian"
{
 Properties {_MainTex("Source",2D)="white"{} _SourceUV("Sprite rectangle",Vector)=(0,0,1,1) _Extract("Extract sprite",Float)=0 _Direction("Blur step",Vector)=(0,0,0,0)}
 SubShader {Cull Off ZWrite Off ZTest Always Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _SourceUV,_Direction;float _Extract;
 float4 frag(v2f_img i):SV_Target
 {
  if(_Extract>.5)
  {
   float4 c=tex2D(_MainTex,lerp(_SourceUV.xy,_SourceUV.zw,i.uv));
   return float4(c.rgb*c.a,c.a);
  }
  // A dense, normalized separable Gaussian over the entire card. Sampling
  // premultiplied pixels prevents transparent corners from turning black.
  float4 sum=0;float total=0;
  [unroll]for(int n=-6;n<=6;n++)
  {
   float weight=exp(-.5*n*n/6.25);
   sum+=tex2D(_MainTex,saturate(i.uv+_Direction.xy*n))*weight;total+=weight;
  }
  return sum/total;
 }
 ENDCG
 } }
}
