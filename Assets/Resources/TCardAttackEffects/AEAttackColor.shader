Shader "T-card/UI/AE Attack Color"
{
 Properties
 {
  [PerRendererData] _MainTex("AE premultiplied emission",2D)="black"{}
  _NextTex("Next frame",2D)="black"{}
  _CentralGlowReduction("Central flare reduction",Range(0,1))=0
  _ContrastStrength("Contrast strength",Range(0,1))=.72
  _EmissionSharpness("Light falloff",Range(1,2))=1
  _FrameBlend("Frame interpolation",Range(0,1))=0
  _Crop("Source crop",Vector)=(0,0,1,1)
  _NextCrop("Next crop",Vector)=(0,0,1,1)
  _ShadowStep("Contour softness",Vector)=(.009375,.016667,0,0)
 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
  CGINCLUDE
  #include "UnityCG.cginc"
  struct appdata{float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
  struct v2f{float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
  sampler2D _MainTex,_NextTex;float4 _Crop,_NextCrop,_ShadowStep;float _FrameBlend,_ContrastStrength,_EmissionSharpness,_CentralGlowReduction;
  v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
  float4 cropped(sampler2D tex,float2 uv,float4 crop)
  {
   float2 local=(uv-crop.xy)/max(crop.zw,float2(.000001,.000001));
   float inside=step(0,local.x)*step(0,local.y)*step(local.x,1)*step(local.y,1)*step(.00001,crop.z);
   return tex2D(tex,saturate(local))*inside;
  }
  float4 emission(float2 uv){
   float4 light=lerp(cropped(_MainTex,uv,_Crop),cropped(_NextTex,uv,_NextCrop),_FrameBlend);
   float2 p=(uv-.5)*float2(1.777778,1);
   float across=dot(p,float2(.8660254,-.5));
   // A narrow bright core with a separate faint halo keeps the slash crisp.
   // Only the normal white-gold clip enables this treatment.
   float core=exp(-pow(across/.010,2));
   float halo=exp(-pow(across/.033,2));
   float3 sharpened=pow(saturate(light.rgb),1.18)*core*1.22+light.rgb*halo*.075;
   light.rgb=lerp(light.rgb,sharpened,_CentralGlowReduction);
   return light;
  }
  float luminance(float2 uv){float3 c=emission(uv).rgb;return max(c.r,max(c.g,c.b));}
  ENDCG
  // A soft, shape-following contour sits behind the original light, never a rectangular plate.
  Pass
  {
   Blend DstColor Zero
   ColorMask RGB
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment shadow
   fixed4 shadow(v2f i):SV_Target
   {
    float2 d=_ShadowStep.xy;
    float light=luminance(i.uv)*.28;
    light+=(luminance(i.uv+float2(d.x,0))+luminance(i.uv-float2(d.x,0))+luminance(i.uv+float2(0,d.y))+luminance(i.uv-float2(0,d.y)))*.12;
    light+=(luminance(i.uv+d)+luminance(i.uv-d)+luminance(i.uv+float2(d.x,-d.y))+luminance(i.uv+float2(-d.x,d.y)))*.06;
    float opacity=pow(saturate(light),.7)*_ContrastStrength*i.color.a;
    return float4(lerp(float3(1,1,1),float3(.12,.09,.16),opacity),1);
   }
   ENDCG
  }
  Pass
  {
   Blend One OneMinusSrcColor, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   fixed4 frag(v2f i):SV_Target{float4 s=emission(i.uv);
    return float4(pow(saturate(s.rgb),_EmissionSharpness)*i.color.rgb*i.color.a,s.a*i.color.a);}
   ENDCG
  }
 }
}
