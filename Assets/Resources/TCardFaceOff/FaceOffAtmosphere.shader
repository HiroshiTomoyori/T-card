Shader "T-card/Face Off Atmosphere"
{
 Properties { [PerRendererData] _MainTex("Texture",2D)="white"{} _Progress("Progress",Float)=0 _Opacity("Opacity",Float)=1 _Center("Center",Float)=.5 _BandHeight("Band height",Float)=.06 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   float _Progress,_Opacity,_Center,_BandHeight,_Climax;
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float4 frag(v2f i):SV_Target
   {
    float x=(i.uv.x-.5)*2,y=(i.uv.y-_Center)/max(.001,_BandHeight);
    float dim=(.15+.67*exp(-pow(abs(y)*.85,4)))*_Opacity;
    float expand=smoothstep(.015,.25,_Progress)*(1-smoothstep(.75,1,_Progress));
    float ends=1-smoothstep(.68,.98,abs(x));
    float reveal=1-smoothstep(expand-.06,expand+.03,abs(x));
    float distance=abs(abs(y)-.92);
    float core=exp(-pow(distance/.006,2))*.52;
    float halo=exp(-pow(distance/.033,2))*.055;
    float radiance=(core+halo)*ends*reveal*_Opacity;
    float sweep=exp(-pow((x-(-1.2+_Progress*4))/.055,2))*.4;
    radiance*=1+sweep;
    float alpha=dim+radiance*(1-dim);
    float flare=_Climax*exp(-pow(x/1.2,4)-pow(y/.45,2))*exp(-pow((_Progress-.22)/.12,2))*.28;
    alpha=saturate(alpha+flare);
    float3 rgb=lerp(float3(.96,.935,.88),float3(1,.78,.35),_Climax)*(radiance+flare)/max(.001,alpha);
    return float4(rgb,alpha)*i.color;
   }
   ENDCG
  }
 }
}
