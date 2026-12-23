#ifndef TCARD_IVORY_RIPPLE
#define TCARD_IVORY_RIPPLE
sampler2D _IvoryVioletRippleAtlas;
float4 IvoryRipple(float2 uv,float phase)
{
 if(phase<0||phase>=1||any(uv<0)||any(uv>1))return 0;
 float frame=min(50,floor(phase*51));float2 cell=float2(fmod(frame,8),7-floor(frame/8));
 uv=clamp(uv,.001,.999);float4 s=tex2D(_IvoryVioletRippleAtlas,(cell+uv)/8);
 float3 rgb=s.rgb;
 #ifndef UNITY_COLORSPACE_GAMMA
 rgb=LinearToGammaSpace(rgb);
 #endif
 rgb=saturate(rgb/max(s.a,.0001));
 #ifndef UNITY_COLORSPACE_GAMMA
 rgb=GammaToLinearSpace(rgb);
 #endif
 return float4(max(rgb.r,max(rgb.g,rgb.b)).xxx*s.a,s.a);
}
#endif
