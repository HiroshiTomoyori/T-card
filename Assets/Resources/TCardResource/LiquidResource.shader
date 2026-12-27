Shader "T-card/Liquid Resource"
{
 Properties
 {
  [PerRendererData] _MainTex("Texture",2D)="white"{}
  _SuitTex("Suit light atlas",2D)="black"{}
  _StencilComp("Stencil Comparison",Float)=8
  _Stencil("Stencil ID",Float)=0
  _StencilOp("Stencil Operation",Float)=0
  _StencilWriteMask("Stencil Write Mask",Float)=255
  _StencilReadMask("Stencil Read Mask",Float)=255
  _ColorMask("Color Mask",Float)=15
 }
 SubShader
 {
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha ColorMask [_ColorMask]
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4 _RectSize,_Panel,_Motion,_Waves,_DryColor,_LiquidColor,_DepthColor,_WaveColor,_BeamColor,_Wave2Color,_GlowColor,_Light;
   sampler2D _SuitTex;float4 _Suits,_SuitLight,_SuitColor;
   float _PaletteGradient;float4 _SurfaceImpact;
   float _BottomGradient;float4 _BottomColor;
   struct a2v{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(a2v v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   float roundBox(float2 p,float2 halfSize,float radius)
   {float2 q=abs(p)-halfSize+radius;return length(max(q,0))+min(max(q.x,q.y),0)-radius;}
   float noise(float t,float seed){float n=floor(t),f=frac(t);f=f*f*(3-2*f);return lerp(frac(sin(n*127.1+seed*311.7)*43758.5453),frac(sin((n+1)*127.1+seed*311.7)*43758.5453),f);}
   float4 ShadeResource(v2f i)
   {
    float time=_Motion.x;
    if(_Waves.w>.5)
    {
     float age=_Motion.w;
     float rise=saturate(age/.23);
     float env=smoothstep(0,.065,age)*(1-smoothstep(.25,1,age));
     float x=(i.uv.x-.5)*2,y=i.uv.y;
     float radius=.95*(1-y*.67);
     float halo=exp(-pow(x/max(.02,radius),2)*2.4);
     float core=exp(-pow(x/.12,2)*2);
     float heightFade=pow(saturate(1-y/max(.001,rise)),1.3);
     float glow=(halo*.62+core)*heightFade*env;
     float3 col=lerp(_BeamColor.rgb,float3(1,1,.94),saturate(core+halo*.12));
     [unroll]for(int n=0;n<10;n++)
     {
      float yy=frac(age*(1.1+n*.055)+n*.137);
      float xx=sin(n*6.7)*.75;
      float spark=exp(-pow((x-xx)/.018,2)-pow((y-yy)/.032,2))*env*(1-yy);
      glow+=spark*.8;
     }
     return float4(col,saturate(glow))*i.color;
    }
    float2 p=(i.uv-.5)*_RectSize.xy;
    float2 size=max(_Panel.xy,float2(1,1));
    float d=roundBox(p,size*.5,min(_Panel.z,min(size.x,size.y)*.45));
    float aa=max(fwidth(d),.65);
    float body=1-smoothstep(-aa,aa,d);
    float aura=exp(-max(0,d)/max(1,_Light.w*.34))*_Panel.w*.65;
    float2 orbit=p/(size*.5+float2(min(22,_Light.w*.35),min(26,_Light.w*.4)));
    float ang=atan2(orbit.y,orbit.x);
    float orbitRadius=length(orbit);
    float ring=exp(-pow((orbitRadius-1.04-.08*sin(ang*2+time*.6))/.09,2));
    aura+=ring*_Panel.w*.17*(.6+.4*sin(ang+time*.45));
    float2 bounds=(.5-abs(i.uv-.5))*_RectSize.xy;
    float edgeFade=smoothstep(0,max(18,_Light.w*.75),min(bounds.x,bounds.y));
    float grain=(frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453)-.5)/255;
    aura=max(0,aura+grain)*edgeFade;
    float2 uv=p/size+.5;
    float ripple=_Motion.z;
    float amp=_Waves.x/size.y;
    float phase=time*_Waves.y;
    float wave=.06+.85*saturate(_Motion.y)+amp*(sin(uv.x*6.283+phase*1.4)*.65+sin(uv.x*10.2-phase*.92)*.35);
    // A central impact sends a rounded crest toward both walls. The weaker
    // returning crest and low-frequency slosh settle independently of idle time.
    float impactAge=max(0,_SurfaceImpact.x),duration=max(.1,_SurfaceImpact.z);
    float waterTime=impactAge*(1.2/duration),distance=abs(uv.x-.5);
    float front=waterTime*.86;
    float outgoing=exp(-pow((distance-front)/.115,2))-.62*exp(-pow((distance-front+.155)/.145,2));
    float returning=exp(-pow((distance-(1-front))/.15,2))-.50*exp(-pow((distance-(1-front)+.17)/.18,2));
    float settle=exp(-2.5*waterTime)*smoothstep(0,.045,waterTime)*(1-smoothstep(1.4,2.2,waterTime));
    float slosh=cos(uv.x*6.283)*sin(waterTime*7.4)*.24;
    float displacement=(outgoing+returning*.34*smoothstep(.35,.55,waterTime)+slosh)*settle;
    wave+=(_Waves.z/size.y)*_SurfaceImpact.y*displacement;
    float fill=1-smoothstep(wave-.004,wave+.004,uv.y);
    float depth=saturate((wave-uv.y)*1.8);
    float flickerTime=time*_Light.z;
    float energy=lerp(.55,.12+.66*noise(flickerTime*.80,2),saturate(_Light.y));
    float3 liquid=lerp(_LiquidColor.rgb,_DepthColor.rgb,depth*.20);
    // Overlapping standing waves breathe across the entire body of water.
    // Temporal modulation changes brightness locally rather than translating a light blob.
    float radiance=.48+.18*sin(uv.x*12+uv.y*5)*(2*noise(flickerTime*.7,14)-1)
                         +.16*sin(uv.y*14-uv.x*4)*(2*noise(flickerTime*.57,29)-1)
                         +.12*sin(uv.x*8-uv.y*11)*(2*noise(flickerTime*.83,47)-1)
                         +.10*sin(flickerTime*1.3);
    radiance=saturate(radiance);
    float3 pastel=lerp(_LiquidColor.rgb,_DryColor.rgb,smoothstep(.08,.92,uv.y));
    liquid=lerp(liquid,pastel,_PaletteGradient);
    // Anchor lavender to the upper vessel: it emerges as the liquid approaches full.
    float bottom=.88*pow(smoothstep(.43,.92,uv.y),1.65);
    // Blend only the two palette colors, without a white or pink intermediate.
    float3 custard=lerp(_LiquidColor.rgb,_BottomColor.rgb,bottom);
    liquid=lerp(liquid,custard,_BottomGradient);
    float3 lightColor=lerp(_LiquidColor.rgb,liquid,_BottomGradient);
    liquid=lerp(liquid,lerp(lightColor,float3(1,1,1),.56),(.025+.55*radiance)*_Light.x);
    liquid+=lightColor*radiance*.22*_Light.x;
    liquid*=1-(.07+.27*(1-noise(flickerTime*.60,32)))*depth*saturate(_Light.y);
    float vesselGradient=saturate(uv.y*.72+(1-uv.x)*.28);
    float grey=dot(_DryColor.rgb,float3(.2126,.7152,.0722));
    float3 dry=lerp(grey.xxx,_DryColor.rgb,lerp(.60,1.12,vesselGradient))*lerp(.63,1.16,vesselGradient);
    dry=lerp(dry,float3(1,1,1),pow(vesselGradient,3)*.045);
    dry=lerp(dry,pastel*lerp(.94,1.04,vesselGradient),_PaletteGradient);
    float3 col=lerp(dry,liquid,fill);
    float stripe=exp(-abs(uv.y-wave)*size.y/1.3);
    float wave2=wave-.026+.022*sin(uv.x*7.2-phase*.6);
    float stripe2=exp(-abs(uv.y-wave2)*size.y/1.0);
    float soft1=exp(-abs(uv.y-wave)*size.y/10);
    float soft2=exp(-abs(uv.y-wave2)*size.y/9);
    col+=(_WaveColor.rgb*soft1+_Wave2Color.rgb*soft2)*.22*_Light.x;
    col=lerp(col,_WaveColor.rgb+stripe*.4,saturate(stripe*.9));
    col=lerp(col,_Wave2Color.rgb+stripe2*.3,saturate(stripe2*.85));
    [unroll]for(int n=0;n<8;n++)
    {
        if(n>=_Suits.x)continue;
        float st=time*_Suits.w,slot=frac(.075+n*.173+st*(.013+fmod(n,3)*.002));
        float sx=(slot-.5)*size.x+sin(st*.57+n)*size.x*.0114;
        float phaseSuit=.5+.5*sin(st*.29+n*2.13);
        float top=(wave-.5)*size.y,depthPixels=max(0,wave*size.y);
        float sy=top-size.x*.0657-max(size.x*.0228,depthPixels-size.x*.12)*phaseSuit+sin(st*.8+n*.7)*size.x*.0086;
        float glyphWidth=max(.1,size.x*.32*(.95+fmod(n,3)*.15)*_Suits.y);
        float2 local=(p-float2(sx,sy))/glyphWidth+.5;
        local.x-=(3.8*sin((1-local.y)*112*.085+st*1.27+n)+1.5*sin((1-local.y)*112*.14-st*.82+n))*_Suits.z/112;
        if(any(local<0)||any(local>1))continue;
        float2 atlasUV=float2((local.x+fmod(n,4))*.25,local.y);
        float4 glyph=tex2D(_SuitTex,atlasUV);
        float birth=smoothstep(0,.025,slot)*(1-smoothstep(.975,1,slot))*smoothstep(n*.08,n*.08+1,time);
        float opacity=(.64+.36*noise(st*.58,n+83))*_SuitLight.x*fill*min(1,depthPixels/max(1,size.x*.126))*birth;
        col=lerp(col,_SuitColor.rgb,glyph.a*opacity);
        col+=_SuitColor.rgb*glyph.a*opacity*_SuitLight.y*.2;
    }
    float border=exp(-abs(d+1.4)/1.25)*body;
    col=lerp(col,float3(1,1,.94),border*.6);
    float3 auraColor=_GlowColor.rgb*(.94+.06*sin(ang+time*.4));
    float alpha=body+aura*(1-body);
    float3 result=lerp(auraColor,col,body);
    return float4(result,saturate(alpha))*i.color;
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
