Shader "T-card/Resource Charge Effects"
{
 Properties {
 [PerRendererData] _MainTex("Texture",2D)="white"{}
 _LowerFadeTex("AE high-resolution lower diffusion",2D)="white"{}
 _StencilComp("Stencil Comparison",Float)=8
 _Stencil("Stencil ID",Float)=0
 _StencilOp("Stencil Operation",Float)=0
 _StencilWriteMask("Stencil Write Mask",Float)=255
 _StencilReadMask("Stencil Read Mask",Float)=255
 _ColorMask("Color Mask",Float)=15
 }
 SubShader {
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
 Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _RectSize,_Panel,_Motion,_Shape,_Beam,_Timing,_Root,_Target,_BeamColor,_RootColor,_GlowColor,_WaveColor;
 float _TargetGlow,_TargetFill,_TargetCount;
 float4 _TargetPulse,_TargetColor;
 sampler2D _LowerFadeTex;float4 _Lower;
 struct a2v{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 v2f vert(a2v v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 float rounded(float2 p,float2 size,float radius){float2 q=abs(p)-size*.5+radius;return length(max(q,0))+min(max(q.x,q.y),0)-radius;}
 float4 ShadeResource(v2f i) {
  if(_Panel.w>.5){
   float2 p=(i.uv-.5)*_RectSize.xy;float d=rounded(p,_Panel.xy,min(_Panel.z,min(_Panel.x,_Panel.y)*.45));
   float entry=smoothstep(0,.08,_Motion.z),period=max(.15,_Target.x),ripple=0,rippleCore=0;
   float pulse=lerp(saturate(_TargetPulse.y),1,.5+.5*sin(_Motion.z*6.283185/max(.2,_TargetPulse.x)));
   float flash=pow(saturate(1-_Motion.z/max(.05,_TargetPulse.w)),2)*max(0,_TargetPulse.z);
   float gain=max(0,_TargetGlow)*pulse*2.1+flash;
   [unroll]for(int n=0;n<3;n++){
    if(n>=_TargetCount)continue;
    float phase=frac(_Motion.z/period+n/max(1,_TargetCount));
    // Expand promptly, then visibly ease into the fading outer ring.
    float travel=1-pow(1-phase,2.6);
    float spread=3+travel*_Target.w;
    float radius=length(_Panel.xy*.5)-_Panel.z*.3+spread;
    float rd=length(p)-radius;
    float env=pow(max(0,sin(phase*3.14159265)),1.25)*(1-phase);
    float direction=.75+.25*saturate(.5+(p.x-p.y)/max(1,_Panel.x));
    float width=max(.1,_Target.z),weight=env*_Target.y*direction;
    // A fine white crest sits inside a continuous, wider colored diffusion.
    float core=exp(-pow(rd/max(.55,width*.36),2));
    rippleCore+=core*weight;
    ripple+=(exp(-abs(rd)/width)+.28*exp(-abs(rd)/(width*2.2)))*weight;
   }
   float inside=1-smoothstep(-1.5,1.5,d);
   float border=exp(-abs(d)/max(.5,_Target.z))*(.8+.4*gain);
   float softEdge=exp(-abs(d)/max(4,_Target.z*4))*.28*gain;
   // A luminous inner shoulder dissolves into a wider, softer outer halo.
   float innerGlow=exp(-pow(max(0,-d)/28,2))*inside*gain;
   float glow=exp(-pow(max(0,d)/40,2))*gain*.70*(1-inside);
   float fill=inside*gain*saturate(_TargetFill);
   float alpha=saturate((border+ripple+rippleCore*.6+softEdge+innerGlow+glow+fill)*entry);
   float2 edge=(.5-abs(i.uv-.5))*_RectSize.xy;alpha*=smoothstep(0,8,min(edge.x,edge.y));
   float3 tint=lerp(_TargetColor.rgb,_WaveColor.rgb,saturate((ripple+border)*.55+flash*.35));
   tint=lerp(tint,lerp(_WaveColor.rgb,float3(1,1,1),.45),saturate(innerGlow*.65));
   float whiteCrest=saturate(1.65*rippleCore/max(.0001,ripple));
   tint=lerp(tint,float3(1,1,1),whiteCrest);
   return float4(tint,alpha*_TargetColor.a)*i.color;
  }
  // y=0 is the water surface. A shallow horizontal glow covers the base.
  float x=(i.uv.x-.5)*_RectSize.x,y=i.uv.y*_RectSize.y-_Lower.x;
  float age=_Motion.y,fade=smoothstep(0,.09,age)*pow(1-smoothstep(_Timing.x,1,age),max(.1,_Timing.y));
  float rise=smoothstep(0,max(.02,_Beam.w),age),u=max(0,y)/max(1,_Shape.y),tip=1-smoothstep(max(0,rise-.12),max(.001,rise),u);
  float width=max(.2,_Shape.x*.5*(1-u*.83)),sway=sin(u*3+_Motion.x*.2)*_Timing.z*_Shape.x*.1;
  float halo=exp(-pow((x-sway)/width,2)*lerp(3.5,1.4,saturate(_Beam.z)))*(.38+.25*_Beam.z);
  float inner=exp(-pow((x-sway)/max(.5,width*.5),2)*2.2)*.32;
  float core=_Beam.y<=0?0:exp(-pow(x/max(.25,_Beam.y*.5),2)*2)*.8;
  float filaments=exp(-pow((abs(x)-width*.16-sin(u*5+_Motion.x*.2)*_Timing.z*2)/.6,2))*_Timing.w;
  float base=1,top=pow(saturate(1-u),.7)*tip;
  float lowerDiffusion=exp(-pow(max(0,-y)/max(1,_Shape.w*.55),2)*2);
  float column=(halo+inner+core+filaments)*base*top*fade*_Beam.x*lowerDiffusion;
  float rootEnv=smoothstep(0,.05,age)*(1-smoothstep(.18,1+_Root.y,age));
  float pool=exp(-pow(x/max(1,_Shape.z*.5),2)*2-pow(y/max(1,_Shape.w*.5),2)*2)*rootEnv*_Root.x;
  float heart=exp(-pow(x/max(1,_Shape.z*.23),2)*2-pow(y/max(1,_Shape.w*.13),2)*2)*rootEnv*_Root.x;
  float alpha=saturate(column+pool*.62+heart*.46);
  // AE authored attenuation reaches zero below the water surface, rather than
  // ending the entire wide column on the same horizontal five-unit boundary.
  float lowerY=saturate((y+_Lower.x)/max(1,_Lower.x));
  float lowerMask=tex2D(_LowerFadeTex,float2(.5,lowerY*.75)).r;
  lowerMask=lerp(lowerY,lowerMask,_Lower.y);
  alpha*=smoothstep(0,1,lowerMask);
  float3 col=lerp(_BeamColor.rgb,float3(1,1,.96),saturate(core*fade+heart*.6));col=lerp(col,_RootColor.rgb,saturate(pool*.35));
  float2 edge=(.5-abs(i.uv-.5))*_RectSize.xy;alpha*=smoothstep(0,8,min(edge.x,edge.y));
  return float4(col,alpha)*i.color;
 }

   // Four subpixel samples retain fine liquid ripples, curved borders and light
   // filaments at the current screen resolution; no low-resolution UI texture.
   float4 frag(v2f i):SV_Target
   {
    float2 dx=ddx(i.uv)*.25,dy=ddy(i.uv)*.25;
    v2f a=i,b=i,c=i,d=i;
    a.uv+=dx+dy;b.uv+=dx-dy;c.uv+=-dx+dy;d.uv-=dx+dy;
    float4 sa=ShadeResource(a),sb=ShadeResource(b),sc=ShadeResource(c),sd=ShadeResource(d);
    float alpha=(sa.a+sb.a+sc.a+sd.a)*.25;
    float3 premul=(sa.rgb*sa.a+sb.rgb*sb.a+sc.rgb*sc.a+sd.rgb*sd.a)*.25;
    float dither=frac(sin(dot(i.pos.xy,float2(12.9898,78.233)))*43758.5453)-.5;
    float coverage=saturate(alpha+dither/255)*step(.00001,alpha);
    return float4(premul/max(alpha,.00001),coverage);
   }
   ENDCG
 }
 }
}
